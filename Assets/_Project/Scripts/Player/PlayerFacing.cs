using UnityEngine;

// 겉모습(Visual)만 바라보는 방향으로 돌린다. 물리·판정은 건드리지 않고, 플레이어 상태를 LateUpdate에서 읽는다.
public class PlayerFacing : MonoBehaviour, IResettable
{
    [SerializeField] private Transform visual;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerGrab grab;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private DimensionTransitionConfig transition;

    // 3D에서 이 속도(m/s)보다 느리면 멈춘 것으로 보고 방향을 유지한다.
    private const float MinTurnSpeed = 0.1f;

    // 2D에서 바라보는 쪽: +1 = +X, -1 = -X
    private float side2D = 1f;
    // 3D→2D: 격자가 화면을 다 덮을 때까지 지금 방향을 유지한다(몸이 휙 도는 모습을 가림).
    private float holdUntil;

    private void Awake()
    {
        if (visual == null || player == null || grab == null || dimensionMode == null || config == null || transition == null)
            Debug.LogError("PlayerFacing: 인스펙터 참조가 비어 있습니다.", this);
        Face(Vector3.right);
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    // 2D→3D는 그대로 둔다. 3D→2D는 바라보는 방향의 X 부호로, 거의 정면이면 전환 전 2D 방향.
    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        if (mode != Dimension.Mode2D) return;
        float x = visual.forward.x;
        if (Mathf.Abs(x) >= config.FacingSideThreshold) side2D = Mathf.Sign(x);
        holdUntil = Time.time + transition.BlendStart;
    }

    private void LateUpdate()
    {
        if (Time.time < holdUntil) return;

        if (player.IsWalking)
        {
            Vector3 walk = player.WalkDirection;
            if (walk.x != 0f) side2D = Mathf.Sign(walk.x);
            Face(Vector3.right * side2D);
        }
        else if (player.IsClimbing) Face(Vector3.forward); // 화면 안쪽을 봐 등을 보인다
        else if (player.IsGrabbing) Face(grab.GrabDirection);
        else if (player.Mode == Dimension.Mode2D)
        {
            float x = player.MoveInput.x;
            if (x != 0f) side2D = Mathf.Sign(x);
            Face(Vector3.right * side2D);
        }
        else
        {
            Vector3 velocity = player.Velocity;
            velocity.y = 0f;
            if (velocity.magnitude > MinTurnSpeed)
                visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.LookRotation(velocity),
                    config.FacingTurnSpeed * Time.deltaTime);
        }
    }

    private void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction != Vector3.zero) visual.rotation = Quaternion.LookRotation(direction);
    }

    public void OnReset(ResetScope scope)
    {
        side2D = 1f;
        holdUntil = 0f;
        Face(Vector3.right);
    }
}
