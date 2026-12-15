using UnityEngine;

[CreateAssetMenu(menuName = "Game/Player Movement Config")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("이동")]
    [SerializeField] private float moveSpeed = 6f;
    [Tooltip("접지 상태에서 입력이 없을 때 수평 감속 (m/s²)")]
    [SerializeField] private float groundDeceleration = 60f;

    [Header("점프")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float timeToApex = 0.33f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;
    [Tooltip("0.1초를 넘기지 않는다 (명세 2.3)")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("접지 판정")]
    [Tooltip("서 있을 때 몸을 바닥에서 띄우는 높이. 바닥 덩어리 이음새 모서리에 닿아 튀지 않게 (물리 contactOffset 0.01보다 크게)")]
    [SerializeField] private float groundHover = 0.03f;
    [Tooltip("캡슐 바닥 아래로 검사하는 거리")]
    [SerializeField] private float groundCheckDistance = 0.08f;
    [Tooltip("3D→2D 겹침 검사 모양을 2D 몸보다 줄이는 두께. 발밑 윗면·옆면 접촉은 겹침으로 보지 않는다")]
    [SerializeField] private float overlapCheckInset = 0.05f;

    [Header("사다리")]
    [SerializeField] private float climbSpeed = 4f;

    [Header("바라보는 방향 (겉모습만)")]
    [Tooltip("3D에서 이동 방향으로 도는 속도 (도/초)")]
    [SerializeField] private float facingTurnSpeed = 720f;
    [Tooltip("3D→2D: 바라보는 방향의 X 성분이 이보다 작으면(거의 정면) 전환 전 2D 방향을 쓴다")]
    [SerializeField] private float facingSideThreshold = 0.2f;

    [Header("블록 밀기 (3D, F로 잡고 블록 쪽으로 입력하면 민다)")]
    [Tooltip("잡은 채 이 시간 동안 계속 밀면 블록이 한 칸 움직인다 (초). 0.15 ~ 0.3에서 조정")]
    [SerializeField] private float pushDelay = 0.2f;
    [Tooltip("몸 둘레에서 잡을 블록을 찾는 거리 (m)")]
    [SerializeField] private float grabReach = 0.15f;
    [Tooltip("잡은 동안 블록 면과 몸 사이 간격 (m)")]
    [SerializeField] private float grabGap = 0.02f;
    [Tooltip("잡은 동안 면 정면 위치로 끌어당기는 세기 (1/초). 클수록 빨리 붙는다")]
    [SerializeField] private float grabAlignRate = 10f;
    [Tooltip("입력과 미는 방향의 내적이 이 값보다 크면 민다. 0에 가까울수록 대각선 입력도 받는다")]
    [SerializeField] private float grabPushMinDot = 0.3f;

    public float MoveSpeed => moveSpeed;
    public float GroundDeceleration => groundDeceleration;
    public float CoyoteTime => coyoteTime;
    public float JumpBufferTime => jumpBufferTime;
    public float GroundCheckDistance => groundCheckDistance;
    public float GroundHover => groundHover;
    public float OverlapCheckInset => overlapCheckInset;
    public float ClimbSpeed => climbSpeed;
    public float FacingTurnSpeed => facingTurnSpeed;
    public float FacingSideThreshold => facingSideThreshold;
    public float PushDelay => pushDelay;
    public float GrabReach => grabReach;
    public float GrabGap => grabGap;
    public float GrabAlignRate => grabAlignRate;
    public float GrabPushMinDot => grabPushMinDot;

    public float RiseGravity => 2f * jumpHeight / (timeToApex * timeToApex);
    public float FallGravity => RiseGravity * fallGravityMultiplier;
    public float JumpSpeed => 2f * jumpHeight / timeToApex;
}
