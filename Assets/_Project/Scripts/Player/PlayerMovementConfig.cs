using UnityEngine;

[CreateAssetMenu(menuName = "Game/Player Movement Config")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("이동")]
    [SerializeField] private float moveSpeed = 5f;
    [Tooltip("접지 상태에서 입력이 없을 때 수평 감속 (m/s²)")]
    [SerializeField] private float groundDeceleration = 60f;

    [Header("점프")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float timeToApex = 0.4f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;
    [Tooltip("0.1초를 넘기지 않는다 (명세 2.3)")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("접지 판정")]
    [Tooltip("캡슐 바닥 아래로 검사하는 거리")]
    [SerializeField] private float groundCheckDistance = 0.08f;
    [Tooltip("3D→2D 겹침 검사 모양을 2D 몸보다 줄이는 두께. 발밑 윗면·옆면 접촉은 겹침으로 보지 않는다")]
    [SerializeField] private float overlapCheckInset = 0.05f;

    [Header("사다리")]
    [SerializeField] private float climbSpeed = 3f;

    public float MoveSpeed => moveSpeed;
    public float GroundDeceleration => groundDeceleration;
    public float CoyoteTime => coyoteTime;
    public float JumpBufferTime => jumpBufferTime;
    public float GroundCheckDistance => groundCheckDistance;
    public float OverlapCheckInset => overlapCheckInset;
    public float ClimbSpeed => climbSpeed;

    public float RiseGravity => 2f * jumpHeight / (timeToApex * timeToApex);
    public float FallGravity => RiseGravity * fallGravityMultiplier;
    public float JumpSpeed => 2f * jumpHeight / timeToApex;
}
