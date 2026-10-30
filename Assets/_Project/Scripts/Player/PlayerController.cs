using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour, IResettable
{
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private CapsuleCollider body;
    [SerializeField] private PlayerInteractionSensor sensor;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [Tooltip("3D 이동 방향 기준. 이 카메라의 Yaw만 반영한다")]
    [SerializeField] private Transform viewCamera;
    [SerializeField] private LayerMask groundMask;
    [Tooltip("3D에서만 켜는 발밑 그림자 (Decal Projector)")]
    [SerializeField] private GameObject footShadow;

    public Dimension Mode { get; private set; } = Dimension.Mode2D;
    public bool IsGrounded { get; private set; }
    public bool IsClimbing { get; private set; }
    public bool LastJumpUsedCoyote { get; private set; }
    public bool LastJumpUsedBuffer { get; private set; }
    public Vector3 Position => rb.position;
    public Vector3 Velocity => rb.isKinematic ? Vector3.zero : rb.linearVelocity;

    public event Action Jumped;

    private Vector3 startPosition;
    private Vector2 moveInput;
    private float jumpPressedTime = float.NegativeInfinity;
    private bool jumpPressedInAir;
    private float lastGroundedTime = float.NegativeInfinity;
    private bool isSwitching;

    private void Awake()
    {
        if (config == null || rb == null || body == null || sensor == null || dimensionMode == null
            || moveAction == null || jumpAction == null || viewCamera == null || footShadow == null)
            Debug.LogError("PlayerController: 인스펙터 참조가 비어 있습니다.", this);

        startPosition = rb.position;
        rb.useGravity = false;
        rb.constraints = ConstraintsFor(Dimension.Mode2D);
        footShadow.SetActive(false);
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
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
    }

    private void FixedUpdate()
    {
        if (rb.isKinematic) return;

        sensor.Scan(rb.position);
        IsGrounded = CheckGround();
        if (IsGrounded) lastGroundedTime = Time.time;

        if (!IsClimbing && CanStartClimb()) IsClimbing = true;

        if (IsClimbing) Climb();
        else Move();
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
        // 올라가는 중에는 발판 모서리를 스쳐도 접지로 보지 않는다(점프 직후 재점프 방지).
        if (rb.linearVelocity.y > 0.01f) return false;

        float castRadius = body.radius * 0.9f;
        Vector3 bottomSphere = rb.position + body.center + Vector3.down * (body.height * 0.5f - body.radius);
        Vector3 origin = bottomSphere + Vector3.up * 0.05f;
        float distance = 0.05f + (body.radius - castRadius) + config.GroundCheckDistance;
        return Physics.SphereCast(origin, castRadius, Vector3.down, out _, distance, groundMask,
            QueryTriggerInteraction.Ignore);
    }

    private void HandleStateChanged(GameState state) => UpdateFrozen();

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        isSwitching = true;
        IsClimbing = false;
        UpdateFrozen();

        Mode = mode;
        rb.constraints = ConstraintsFor(mode);
        Vector3 position = rb.position;
        if (position.z != targetZ) rb.position = new Vector3(position.x, position.y, targetZ);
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

        if (frozen) rb.linearVelocity = Vector3.zero;
        rb.isKinematic = frozen;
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
        Mode = Dimension.Mode2D;
        jumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        moveInput = Vector2.zero;

        if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.constraints = ConstraintsFor(Dimension.Mode2D);
        // 카메라가 같은 프레임에 transform 위치를 읽으므로 transform도 함께 옮긴다.
        rb.position = startPosition;
        transform.position = startPosition;
        footShadow.SetActive(false);
        UpdateFrozen();
    }
}
