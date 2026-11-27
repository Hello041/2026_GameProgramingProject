using UnityEngine;

// 플레이어 상태를 Animator 파라미터로 넘긴다. 읽기만 하고 물리·판정은 건드리지 않는다.
public class PlayerAnimatorParams : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private Animator animator;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int VelocityYId = Animator.StringToHash("VelocityY");
    private static readonly int ClimbingId = Animator.StringToHash("Climbing");
    private static readonly int ClimbStateId = Animator.StringToHash("Owlet_Climb");

    private void Awake()
    {
        if (player == null || config == null || animator == null)
            Debug.LogError("PlayerAnimatorParams: 인스펙터 참조가 비어 있습니다.", this);
    }

    private void Update()
    {
        // 연출 중(전환·룸 이동)엔 kinematic이라 Velocity가 0이다. 걸어 들어오는 중만 걷는 속도로 보이게 한다.
        Vector3 velocity = player.Velocity;
        float speed = player.IsWalking ? config.MoveSpeed : new Vector2(velocity.x, velocity.z).magnitude;

        animator.SetFloat(SpeedId, speed);
        animator.SetBool(GroundedId, player.IsGrounded || player.IsWalking);
        animator.SetFloat(VelocityYId, velocity.y);
        animator.SetBool(ClimbingId, player.IsClimbing);
        // 사다리에 매달려 멈춰 있으면 오르기 클립 첫 프레임(등)에 세운다.
        bool hanging = player.IsClimbing && velocity.sqrMagnitude < 0.01f;
        if (hanging) animator.Play(ClimbStateId, 0, 0f);
        animator.speed = hanging ? 0f : 1f;
    }
}
