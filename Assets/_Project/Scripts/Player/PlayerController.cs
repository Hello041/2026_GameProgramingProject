using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour, IResettable
{
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private PlayerBody playerBody;
    [SerializeField] private PlayerGrab grab;
    [SerializeField] private PlayerInteractionSensor sensor;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference interactAction;
    [Tooltip("3D 이동 방향 기준. 이 카메라의 Yaw만 반영한다")]
    [SerializeField] private Transform viewCamera;
    [Tooltip("3D에서만 켜는 발밑 그림자 (Decal Projector)")]
    [SerializeField] private GameObject footShadow;

    public Dimension Mode { get; private set; } = Dimension.Mode2D;
    public bool IsGrounded { get; private set; }
    // 접지 판정에 걸린 World 콜라이더. 승강 발판이 태운 플레이어를 알아보는 데 쓴다.
    public Collider GroundCollider { get; private set; }
    public bool IsClimbing { get; private set; }
    public bool IsGrabbing => grab.IsGrabbing;
    // 손 닿는 곳에 잡을 수 있는 블록이 있음. HUD 안내도 이 값을 쓴다.
    public bool CanGrab => grab.CanGrab;
    public bool LastJumpUsedCoyote { get; private set; }
    public bool LastJumpUsedBuffer { get; private set; }
    public Vector3 Position => rb.position;
    // 마지막으로 땅에 서 있던 위치. 낙하 리스폰 자리를 고를 때 쓴다.
    public Vector3 LastGroundPosition { get; private set; }
    public Rigidbody Body => rb;
    public Vector3 Velocity => rb.isKinematic ? Vector3.zero : rb.linearVelocity;
    public Vector2 MoveInput => moveInput;
    public float BodyRadius => playerBody.Radius;
    public float StandingY(Vector3 point) => playerBody.StandingY(point, Mode);
    // 룸 이동 연출로 걷는 중 (kinematic, 입력 없음)
    public bool IsWalking { get; private set; }
    // 허브 입구를 고른 뒤 들어가기 전까지 제자리 고정 (kinematic, 입력 없음, 걷는 모습 없음)
    public bool IsHeld { get; private set; }
    public Vector3 WalkDirection => walkTarget - rb.position;

    // 제단 위에서 E를 누를 수 있는 상태. HUD 안내도 이 값을 쓴다.
    public bool CanUseAltar =>
        sensor.Altar != null && IsGrounded && !IsClimbing
        && GameRoot.Instance.State == GameState.Playing && !dimensionMode.IsTransitioning;

    public RoomExit Entrance => sensor.Entrance;
    public RoomExit LockedEntrance => sensor.LockedEntrance;
    public TutorialHint Hint => sensor.Hint;
    // 허브 입구 위에서 E로 들어갈 수 있는 상태 (제단이 겹치면 제단이 먼저).
    public bool CanEnter =>
        sensor.Entrance != null && !sensor.Entrance.Locked && sensor.Altar == null && IsGrounded && !IsClimbing
        && GameRoot.Instance.State == GameState.Playing && !dimensionMode.IsTransitioning;

    public event Action Jumped;
    // 3D→2D 전환이 겹침 검사에 막혔을 때
    public event Action SwitchBlocked;

    private Vector2 moveInput;
    private float jumpPressedTime = float.NegativeInfinity;
    private bool jumpPressedInAir;
    private float lastGroundedTime = float.NegativeInfinity;
    private bool isTransitioning;
    private Vector3 walkTarget;
    private float walkStartTime;
    // 승강 발판이 이번 물리 프레임에 넘긴 속도와, 지난 프레임에 더해 둔 속도
    private Vector3 platformVelocity;
    private Vector3 appliedPlatformVelocity;

    private void Awake()
    {
        if (config == null || rb == null || playerBody == null || grab == null || sensor == null || dimensionMode == null
            || moveAction == null || jumpAction == null || interactAction == null
            || viewCamera == null || footShadow == null)
            Debug.LogError("PlayerController: 인스펙터 참조가 비어 있습니다.", this);

        rb.useGravity = false;
        rb.constraints = PlayerBody.ConstraintsFor(Dimension.Mode2D);
        playerBody.SetBody(Dimension.Mode2D);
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
        dimensionMode.OnTransitionEnded += HandleTransitionEnded;
        dimensionMode.OnResetCoverStarted += HandleResetTransition;
        dimensionMode.OnResetReleaseStarted += HandleResetTransition;
        UpdateFrozen();
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        dimensionMode.OnTransitionEnded -= HandleTransitionEnded;
        dimensionMode.OnResetCoverStarted -= HandleResetTransition;
        dimensionMode.OnResetReleaseStarted -= HandleResetTransition;
        if (GameRoot.Instance == null) return;
        GameRoot.Instance.Unregister(this);
        GameRoot.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void Update()
    {
        if (GameRoot.Instance.State == GameState.Paused) return;

        if (rb.isKinematic)
        {
            moveInput = Vector2.zero;
            grab.ReadInput(false);
            return;
        }

        moveInput = moveAction.action.ReadValue<Vector2>();
        grab.ReadInput(true);
        if (jumpAction.action.WasPressedThisFrame())
        {
            jumpPressedTime = Time.time;
            jumpPressedInAir = !IsGrounded;
        }
        // 누르고 있으면 착지할 때마다 다시 뛴다. 사다리에서는 눌렀을 때만 뛰어내린다.
        else if (jumpAction.action.IsPressed() && IsGrounded && !IsClimbing)
        {
            jumpPressedTime = Time.time;
            jumpPressedInAir = false;
        }

        if (interactAction.action.WasPressedThisFrame())
        {
            if (CanUseAltar) RequestSwitch(sensor.Altar.CenterZ);
            else if (CanEnter) sensor.Entrance.Reach();
        }
    }

    // position(Rigidbody 위치)에 2D 몸으로 섰을 때 World·2D 전용 발판과 겹치지 않는지
    public bool FitsIn2D(Vector3 position) =>
        playerBody.IsClearIn2D(position) && !GhostPlatform.AnyTwoDOnlyOverlaps(playerBody.Body2DBounds(position));

    // 제단 E와 디버그 Tab이 함께 쓴다. 3D→2D는 겹침 검사를 통과해야 전환한다.
    public void RequestSwitch(float targetZ)
    {
        if (dimensionMode.IsTransitioning) return;
        if (Mode == Dimension.Mode3D && !FitsIn2D(new Vector3(rb.position.x, rb.position.y, targetZ)))
        {
            SwitchBlocked?.Invoke();
            return;
        }
        dimensionMode.RequestSwitch(targetZ);
    }

    private void FixedUpdate()
    {
        if (IsWalking)
        {
            Walk();
            return;
        }
        if (rb.isKinematic) return;

        if (rb.position.y < GameRoot.Instance.Stats.FallHeight)
        {
            GameRoot.Instance.HandleFall();
            return;
        }

        // 지난 프레임에 더한 발판 속도를 빼고, 플레이어 자신의 속도로 접지·이동을 계산한다.
        rb.linearVelocity -= appliedPlatformVelocity;
        appliedPlatformVelocity = Vector3.zero;

        GroundCollider = playerBody.FindGround(Mode);
        IsGrounded = GroundCollider != null;
        if (IsGrounded)
        {
            lastGroundedTime = Time.time;
            LastGroundPosition = rb.position;
        }
        sensor.Scan(rb.position, Mode, IsGrounded);
        if (IsGrounded && sensor.Altar != null) GameRoot.Instance.Stats.VisitAltar(sensor.Altar);
        // 출구 포탈·룸 출구에 닿아 이번 조회에서 고정되었다.
        if (rb.isKinematic) return;

        if (!IsClimbing && CanStartClimb())
        {
            IsClimbing = true;
            // Space를 누르고 있던 동안 갱신된 점프 입력이 뛰어내리기로 처리되지 않게 한다.
            jumpPressedTime = float.NegativeInfinity;
        }

        grab.UpdateGrab();
        if (IsGrabbing) GrabMove();
        else if (IsClimbing) Climb();
        else Move();

        if (!IsClimbing && platformVelocity != Vector3.zero)
        {
            rb.linearVelocity += platformVelocity;
            appliedPlatformVelocity = platformVelocity;
        }
        platformVelocity = Vector3.zero;
    }

    // 룸 출구 연출: 충돌을 무시하고(kinematic) 이동 속도로 target까지 걷는다. 끝나면 고정을 푼다.
    public void WalkTo(Vector3 target)
    {
        walkTarget = target;
        walkStartTime = 0f;
        IsWalking = true;
        UpdateFrozen();
    }

    // 리셋 직후 도착 룸 입구 앞(화면 밖)에 놓고 delay초 기다렸다가 체크포인트까지 걷는다. 기다리는 동안도 고정·입력 차단.
    // 카메라가 같은 프레임에 transform을 읽으므로 함께 옮긴다.
    public void PlaceAndWalk(Vector3 from, Vector3 to, float delay)
    {
        rb.position = from;
        transform.position = from;
        WalkTo(to);
        walkStartTime = Time.time + delay;
    }

    private void Walk()
    {
        if (Time.time < walkStartTime) return;
        Vector3 next = Vector3.MoveTowards(rb.position, walkTarget, config.MoveSpeed * Time.fixedDeltaTime);
        rb.MovePosition(next);
        if (next != walkTarget) return;
        IsWalking = false;
        UpdateFrozen();
    }

    // 밀어내는 이동 오브젝트가 묻는다: 이만큼 옮겨도 World에 막히지 않는지. 2D에서는 Z로 밀리지 않는다.
    public bool CanBePushed(Vector3 delta, Collider pusher)
    {
        if (rb.isKinematic) return false;
        if (Mode == Dimension.Mode2D) delta.z = 0f;
        return playerBody.CanMove(delta, pusher);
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
        Vector3 direction = MoveDirection();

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

        // 점프대가 일반 점프보다 먼저다(Space를 누르고 있어도 점프대 높이로).
        if (IsGrounded && sensor.JumpPad != null && velocity.y <= 0f) Launch(ref velocity, sensor.JumpPad.Height);
        else TryJump(ref velocity);
        ApplyGravity(ref velocity);
        rb.linearVelocity = velocity;
    }

    // 상승 중력으로 height에 닿는 속도. 코요테·버퍼가 남아 공중에서 한 번 더 뛰지 않게 지운다.
    private void Launch(ref Vector3 velocity, float height)
    {
        velocity.y = Mathf.Sqrt(2f * config.RiseGravity * height);
        LastJumpUsedCoyote = false;
        LastJumpUsedBuffer = false;
        jumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        Jumped?.Invoke();
    }

    private Vector3 MoveDirection() =>
        Mode == Dimension.Mode2D
            ? new Vector3(moveInput.x, 0f, 0f)
            : Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f)
              * Vector3.ClampMagnitude(new Vector3(moveInput.x, 0f, moveInput.y), 1f);

    private void ApplyGravity(ref Vector3 velocity)
    {
        // 서 있으면 중력 대신 바닥 위 groundHover까지만 내려간다. 몸이 바닥에 닿으면 덩어리 이음새 모서리에 걸려 튄다.
        if (IsGrounded && velocity.y <= 0f)
        {
            float above = playerBody.GroundGap - config.GroundHover;
            // 바닥에 붙어 있으면(리스폰 직후 등) 띄울 만큼 바로 올린다(3 cm라 보이지 않음).
            if (above < 0f) rb.position += Vector3.up * -above;
            velocity.y = -Mathf.Max(0f, above) / Time.fixedDeltaTime;
            return;
        }
        float gravity = velocity.y > 0f ? config.RiseGravity : config.FallGravity;
        velocity.y -= gravity * Time.fixedDeltaTime;
    }

    // 잡은 동안은 스스로 걷지 않고 점프도 하지 않는다.
    private void GrabMove()
    {
        Vector3 velocity = rb.linearVelocity;
        Vector3 pull = grab.Pull(MoveDirection());
        velocity.x = pull.x;
        velocity.z = pull.z;
        ApplyGravity(ref velocity);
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

        // 위 발판에서 ↓로 사다리에 붙는 동작은 없다. 아래로는 공중에서만 붙는다.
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

        // 꼭대기에서는 멈추고, ←/→로 옆 발판에 걸어 나간다. 사다리 트리거를 벗어나면 위에서 오르기가 끝난다.
        float vy = moveInput.y * config.ClimbSpeed;
        vy = Mathf.Min(vy, (ladder.TopY - rb.position.y) / Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(moveInput.x * config.ClimbSpeed, vy, 0f);
    }

    private void HandleStateChanged(GameState state) => UpdateFrozen();

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        isTransitioning = true;
        IsClimbing = false;
        UpdateFrozen();

        Mode = mode;
        sensor.ForgetSwitches();
        rb.constraints = PlayerBody.ConstraintsFor(mode);
        Vector3 position = rb.position;
        if (position.z != targetZ) rb.position = new Vector3(position.x, position.y, targetZ);
        // 2D→3D는 Z 재배치 뒤에 몸을 바꾼다. 3D→2D 겹침 검사는 RequestSwitch에서 이미 통과했다.
        playerBody.SetBody(mode);
        footShadow.SetActive(mode == Dimension.Mode3D);
    }

    private void HandleResetTransition()
    {
        isTransitioning = true;
        UpdateFrozen();
    }

    private void HandleTransitionEnded(Dimension mode)
    {
        isTransitioning = false;
        UpdateFrozen();
    }

    // 입력만 막으면 결과 화면 중에도 중력으로 떨어지므로 Playing이 아니거나 전환 중이면 물리를 멈춘다.
    // 일시정지는 timeScale로 멈추므로 제외한다. 얼리면 속도를 잃어 재개할 때 점프가 끊긴다.
    private void UpdateFrozen()
    {
        GameState state = GameRoot.Instance.State;
        bool frozen = (state != GameState.Playing && state != GameState.Paused) || isTransitioning || IsWalking || IsHeld;
        if (frozen == rb.isKinematic) return;

        if (frozen)
        {
            grab.Release();
            rb.linearVelocity = Vector3.zero;
            // 고정된 동안은 승강 발판에 타지 않는다(발판이 고정된 몸을 뚫고 지나가지 않고 대기하게).
            GroundCollider = null;
            platformVelocity = Vector3.zero;
            appliedPlatformVelocity = Vector3.zero;
        }
        rb.isKinematic = frozen;
        // kinematic MovePosition(룸 이동 걷기)으로 생긴 속도가 풀리는 순간 남아 미끄러지지 않게 한다.
        if (!frozen) rb.linearVelocity = Vector3.zero;
    }

    public void Hold()
    {
        IsHeld = true;
        UpdateFrozen();
    }

    public void OnReset(ResetScope scope)
    {
        isTransitioning = false;
        IsWalking = false;
        IsHeld = false;
        IsClimbing = false;
        IsGrounded = false;
        GroundCollider = null;
        grab.Release();
        platformVelocity = Vector3.zero;
        appliedPlatformVelocity = Vector3.zero;
        Mode = Dimension.Mode2D;
        sensor.ForgetSwitches();
        jumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        moveInput = Vector2.zero;

        if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.constraints = PlayerBody.ConstraintsFor(Dimension.Mode2D);
        // 카메라가 같은 프레임에 transform 위치를 읽으므로 transform도 함께 옮긴다.
        Vector3 position = GameRoot.Instance.Stats.RespawnPosition;
        LastGroundPosition = position;
        rb.position = position;
        transform.position = position;
        playerBody.SetBody(Dimension.Mode2D);
        footShadow.SetActive(false);
        UpdateFrozen();
    }
}
