using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour, IResettable
{
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private Rigidbody rb;
    [Tooltip("3D 몸")]
    [SerializeField] private CapsuleCollider body;
    [Tooltip("2D 몸의 가운데 상자. 같은 오브젝트에 Z로 누운 캡슐 2개가 함께 있고, 이 오브젝트를 켜고 끈다. Z 길이는 상자에서 읽는다")]
    [SerializeField] private BoxCollider body2D;
    [SerializeField] private PlayerInteractionSensor sensor;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference interactAction;
    [Tooltip("3D 이동 방향 기준. 이 카메라의 Yaw만 반영한다")]
    [SerializeField] private Transform viewCamera;
    [Tooltip("World 레이어. 접지 판정과 3D→2D 겹침 검사에 쓴다")]
    [SerializeField] private LayerMask groundMask;
    [Tooltip("3D에서만 켜는 발밑 그림자 (Decal Projector)")]
    [SerializeField] private GameObject footShadow;

    public Dimension Mode { get; private set; } = Dimension.Mode2D;
    public bool IsGrounded { get; private set; }
    // 접지 판정에 걸린 World 콜라이더. 승강 발판이 태운 플레이어를 알아보는 데 쓴다.
    public Collider GroundCollider { get; private set; }
    public bool IsClimbing { get; private set; }
    public bool LastJumpUsedCoyote { get; private set; }
    public bool LastJumpUsedBuffer { get; private set; }
    public Vector3 Position => rb.position;
    public Rigidbody Body => rb;
    public Vector3 Velocity => rb.isKinematic ? Vector3.zero : rb.linearVelocity;

    // 제단 위에서 E를 누를 수 있는 상태. HUD 안내도 이 값을 쓴다.
    public bool CanUseAltar =>
        sensor.Altar != null && IsGrounded && !IsClimbing
        && GameRoot.Instance.State == GameState.Playing && !dimensionMode.IsSwitching;

    public event Action Jumped;
    // 3D→2D 전환이 겹침 검사에 막혔을 때
    public event Action SwitchBlocked;

    private Vector3 startPosition;
    private Vector2 moveInput;
    private float jumpPressedTime = float.NegativeInfinity;
    private bool jumpPressedInAir;
    private float lastGroundedTime = float.NegativeInfinity;
    private bool isSwitching;
    // 승강 발판이 이번 물리 프레임에 넘긴 속도와, 지난 프레임에 더해 둔 속도
    private Vector3 platformVelocity;
    private Vector3 appliedPlatformVelocity;

    private void Awake()
    {
        if (config == null || rb == null || body == null || body2D == null || sensor == null || dimensionMode == null
            || moveAction == null || jumpAction == null || interactAction == null || viewCamera == null || footShadow == null)
            Debug.LogError("PlayerController: 인스펙터 참조가 비어 있습니다.", this);

        startPosition = rb.position;
        rb.useGravity = false;
        rb.constraints = ConstraintsFor(Dimension.Mode2D);
        SetBody(Dimension.Mode2D);
        footShadow.SetActive(false);
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
        interactAction.action.Enable();
        GameRoot.Instance.Register(this);
        GameRoot.Instance.OnStateChanged += HandleStateChanged;
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
        dimensionMode.OnSwitchEnded += HandleSwitchEnded;
        UpdateFrozen();
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        dimensionMode.OnSwitchEnded -= HandleSwitchEnded;
        if (GameRoot.Instance == null) return;
        GameRoot.Instance.Unregister(this);
        GameRoot.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void Update()
    {
        if (rb.isKinematic)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = moveAction.action.ReadValue<Vector2>();
        if (jumpAction.action.WasPressedThisFrame())
        {
            jumpPressedTime = Time.time;
            jumpPressedInAir = !IsGrounded;
        }

        if (interactAction.action.WasPressedThisFrame() && CanUseAltar)
            RequestSwitch(sensor.Altar.CenterZ);
    }

    // 제단 E와 디버그 Tab이 함께 쓴다. 3D→2D는 겹침 검사를 통과해야 전환한다.
    public void RequestSwitch(float targetZ)
    {
        if (dimensionMode.IsSwitching) return;
        if (Mode == Dimension.Mode3D && !CanSwitchTo2D(targetZ))
        {
            SwitchBlocked?.Invoke();
            return;
        }
        dimensionMode.RequestSwitch(targetZ);
    }

    private void FixedUpdate()
    {
        if (rb.isKinematic) return;

        // 지난 프레임에 더한 발판 속도를 빼고, 플레이어 자신의 속도로 접지·이동을 계산한다.
        rb.linearVelocity -= appliedPlatformVelocity;
        appliedPlatformVelocity = Vector3.zero;

        IsGrounded = CheckGround();
        if (IsGrounded) lastGroundedTime = Time.time;
        sensor.Scan(rb.position, Mode, IsGrounded);

        if (!IsClimbing && CanStartClimb()) IsClimbing = true;

        if (IsClimbing) Climb();
        else Move();

        if (!IsClimbing && platformVelocity != Vector3.zero)
        {
            rb.linearVelocity += platformVelocity;
            appliedPlatformVelocity = platformVelocity;
        }
        platformVelocity = Vector3.zero;
    }

    // 밀어내는 이동 오브젝트가 묻는다: 이만큼 옮겨도 World에 막히지 않는지. 2D에서는 Z로 밀리지 않는다.
    public bool CanBePushed(Vector3 delta, Collider pusher)
    {
        if (rb.isKinematic) return false;
        if (Mode == Dimension.Mode2D) delta.z = 0f;
        float distance = delta.magnitude;
        if (distance <= 0f) return false;

        foreach (RaycastHit hit in rb.SweepTestAll(delta / distance, distance, QueryTriggerInteraction.Ignore))
            if (hit.collider != pusher && (groundMask.value & (1 << hit.collider.gameObject.layer)) != 0)
                return false;
        return true;
    }

    // 승강 발판·밀어내는 이동 오브젝트가 자기 FixedUpdate(플레이어보다 먼저)에서 이번 프레임 이동량을 넘긴다.
    // 위치를 직접 옮기지 않고 속도로 더해, 발판과 같은 물리 단계에서 함께 움직이게 한다(떨림·끼임 방지).
    public void Carry(Vector3 delta)
    {
        if (Mode == Dimension.Mode2D) delta.z = 0f;
        platformVelocity = delta / Time.fixedDeltaTime;
    }

    private void Move()
    {
        Vector3 velocity = rb.linearVelocity;
        Vector3 direction = Mode == Dimension.Mode2D
            ? new Vector3(moveInput.x, 0f, 0f)
            : Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f)
              * Vector3.ClampMagnitude(new Vector3(moveInput.x, 0f, moveInput.y), 1f);

        if (direction != Vector3.zero)
        {
            velocity.x = direction.x * config.MoveSpeed;
            velocity.z = direction.z * config.MoveSpeed;
        }
        else if (IsGrounded)
        {
            // 무마찰 머티리얼이라 직접 멈추지 않으면 착지 후 미끄러진다.
            float step = config.GroundDeceleration * Time.fixedDeltaTime;
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, step);
            velocity.z = Mathf.MoveTowards(velocity.z, 0f, step);
        }

        TryJump(ref velocity);

        float gravity = velocity.y > 0f ? config.RiseGravity : config.FallGravity;
        velocity.y -= gravity * Time.fixedDeltaTime;
        rb.linearVelocity = velocity;
    }

    private void TryJump(ref Vector3 velocity)
    {
        bool buffered = Time.time - jumpPressedTime <= config.JumpBufferTime;
        bool canJump = Time.time - lastGroundedTime <= config.CoyoteTime;
        if (!buffered || !canJump) return;

        LastJumpUsedCoyote = !IsGrounded;
        LastJumpUsedBuffer = jumpPressedInAir;
        velocity.y = config.JumpSpeed;
        jumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        Jumped?.Invoke();
    }

    private bool CanStartClimb()
    {
        Ladder ladder = sensor.Ladder;
        if (Mode != Dimension.Mode2D || ladder == null) return false;

        // 위 발판에서 S로 사다리에 붙는 동작은 없다. 아래로는 공중에서만 붙는다.
        return (moveInput.y > 0f && rb.position.y < ladder.TopY)
            || (moveInput.y < 0f && !IsGrounded);
    }

    private void Climb()
    {
        Ladder ladder = sensor.Ladder;
        if (ladder == null)
        {
            IsClimbing = false;
            Move();
            return;
        }

        if (Time.time - jumpPressedTime <= config.JumpBufferTime)
        {
            IsClimbing = false;
            jumpPressedTime = float.NegativeInfinity;
            float direction = moveInput.x == 0f ? 0f : Mathf.Sign(moveInput.x);
            rb.linearVelocity = new Vector3(direction * config.MoveSpeed, config.JumpSpeed, 0f);
            Jumped?.Invoke();
            return;
        }

        if (moveInput.y < 0f && IsGrounded)
        {
            IsClimbing = false;
            rb.linearVelocity = Vector3.zero;
            return;
        }

        // 꼭대기에서는 멈추고, A/D로 옆 발판에 걸어 나간다. 사다리 트리거를 벗어나면 위에서 오르기가 끝난다.
        float vy = moveInput.y * config.ClimbSpeed;
        vy = Mathf.Min(vy, (ladder.TopY - rb.position.y) / Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(moveInput.x * config.ClimbSpeed, vy, 0f);
    }

    private bool CheckGround()
    {
        GroundCollider = null;
        // 올라가는 중에는 발판 모서리를 스쳐도 접지로 보지 않는다(점프 직후 재점프 방지).
        if (rb.linearVelocity.y > 0.01f) return false;

        float castRadius = body.radius * 0.9f;
        Vector3 bottomSphere = rb.position + body.center + Vector3.down * (body.height * 0.5f - body.radius);
        Vector3 origin = bottomSphere + Vector3.up * 0.05f;
        float distance = 0.05f + (body.radius - castRadius) + config.GroundCheckDistance;

        RaycastHit hit;
        bool found;
        if (Mode == Dimension.Mode2D)
        {
            // 2D 몸 아래쪽 누운 캡슐과 같은 모양으로 검사해, 다른 깊이의 발판 위에서도 접지로 본다.
            Vector3 along = Vector3.forward * (body2D.size.z * 0.5f - castRadius);
            found = Physics.CapsuleCast(origin - along, origin + along, castRadius, Vector3.down, out hit,
                distance, groundMask, QueryTriggerInteraction.Ignore);
        }
        else
        {
            found = Physics.SphereCast(origin, castRadius, Vector3.down, out hit, distance, groundMask,
                QueryTriggerInteraction.Ignore);
        }

        if (found) GroundCollider = hit.collider;
        return found;
    }

    // 2D 몸(누운 캡슐 2개 + 가운데 상자)보다 약간 작은 모양으로 World와의 겹침을 본다.
    private bool CanSwitchTo2D(float targetZ)
    {
        Vector3 center = rb.position + body.center;
        center.z = targetZ;
        float inset = config.OverlapCheckInset;
        float radius = body.radius - inset;
        float circleOffset = body.height * 0.5f - body.radius;
        float halfLength = body2D.size.z * 0.5f - inset;
        Vector3 along = Vector3.forward * (halfLength - radius);
        Vector3 lower = center + Vector3.down * circleOffset;
        Vector3 upper = center + Vector3.up * circleOffset;

        return !Physics.CheckCapsule(lower - along, lower + along, radius, groundMask, QueryTriggerInteraction.Ignore)
            && !Physics.CheckCapsule(upper - along, upper + along, radius, groundMask, QueryTriggerInteraction.Ignore)
            && !Physics.CheckBox(center, new Vector3(radius, circleOffset, halfLength), Quaternion.identity,
                groundMask, QueryTriggerInteraction.Ignore);
    }

    private void HandleStateChanged(GameState state) => UpdateFrozen();

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        isSwitching = true;
        IsClimbing = false;
        UpdateFrozen();

        Mode = mode;
        sensor.ForgetSwitches();
        rb.constraints = ConstraintsFor(mode);
        Vector3 position = rb.position;
        if (position.z != targetZ) rb.position = new Vector3(position.x, position.y, targetZ);
        // 2D→3D는 Z 재배치 뒤에 몸을 바꾼다. 3D→2D 겹침 검사는 RequestSwitch에서 이미 통과했다.
        SetBody(mode);
        footShadow.SetActive(mode == Dimension.Mode3D);
    }

    private void HandleSwitchEnded(Dimension mode)
    {
        isSwitching = false;
        UpdateFrozen();
    }

    // 입력만 막으면 결과 화면 중에도 중력으로 떨어지므로 Playing이 아니거나 전환 중이면 물리를 멈춘다.
    private void UpdateFrozen()
    {
        bool frozen = GameRoot.Instance.State != GameState.Playing || isSwitching;
        if (frozen == rb.isKinematic) return;

        if (frozen)
        {
            rb.linearVelocity = Vector3.zero;
            // 고정된 동안은 승강 발판에 타지 않는다(발판이 고정된 몸을 뚫고 지나가지 않고 대기하게).
            GroundCollider = null;
            platformVelocity = Vector3.zero;
            appliedPlatformVelocity = Vector3.zero;
        }
        rb.isKinematic = frozen;
    }

    private void SetBody(Dimension mode)
    {
        body2D.gameObject.SetActive(mode == Dimension.Mode2D);
        body.enabled = mode == Dimension.Mode3D;
    }

    private static RigidbodyConstraints ConstraintsFor(Dimension mode) =>
        mode == Dimension.Mode2D
            ? RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation
            : RigidbodyConstraints.FreezeRotation;

    public void OnReset(ResetScope scope)
    {
        isSwitching = false;
        IsClimbing = false;
        IsGrounded = false;
        GroundCollider = null;
        platformVelocity = Vector3.zero;
        appliedPlatformVelocity = Vector3.zero;
        Mode = Dimension.Mode2D;
        sensor.ForgetSwitches();
        jumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        moveInput = Vector2.zero;

        if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.constraints = ConstraintsFor(Dimension.Mode2D);
        // 카메라가 같은 프레임에 transform 위치를 읽으므로 transform도 함께 옮긴다.
        rb.position = startPosition;
        transform.position = startPosition;
        SetBody(Dimension.Mode2D);
        footShadow.SetActive(false);
        UpdateFrozen();
    }
}
