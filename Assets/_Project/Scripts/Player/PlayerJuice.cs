using UnityEngine;

// 점프·착지 손맛: 스프라이트를 늘이고 눌렀다가 되돌리고, 발밑에 먼지를 낸다(걷는 동안은 조금씩). 겉모습만 바꾸고 판정은 건드리지 않는다.
// 스프라이트 피벗이 발밑이라 크기만 바꿔도 발이 바닥에 붙어 있다.
public class PlayerJuice : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform sprite;
    [Tooltip("발밑 먼지 (World 시뮬레이션 공간, 자동 재생 끔)")]
    [SerializeField] private ParticleSystem dust;
    [SerializeField] private AudioSource sfx;
    [SerializeField] private AudioClip jumpClip;
    [Tooltip("minLandSpeed 이상으로 떨어져 내릴 때만")]
    [SerializeField] private AudioClip landClip;
    [Tooltip("점프 순간 크기 배율 (가로, 세로)")]
    [SerializeField] private Vector2 jumpStretch = new Vector2(0.8f, 1.25f);
    [Tooltip("착지 순간 크기 배율 (가로, 세로)")]
    [SerializeField] private Vector2 landSquash = new Vector2(1.3f, 0.75f);
    [Tooltip("이 속도(m/s)보다 빠르게 떨어져야 착지 연출. 낮은 단차는 조용히")]
    [SerializeField] private float minLandSpeed = 6f;
    [Tooltip("원래 크기로 돌아가는 빠르기 (클수록 빨리)")]
    [SerializeField] private float recoverSpeed = 14f;
    [SerializeField] private int jumpDustCount = 16;
    [SerializeField] private int landDustCount = 16;
    [Tooltip("걷는 동안 먼지 한 알씩 내는 간격 (초)")]
    [SerializeField] private float runDustInterval = 0.08f;
    [Tooltip("이 속도(m/s)보다 빨라야 걷기 먼지")]
    [SerializeField] private float minRunSpeed = 2f;

    private Vector3 baseScale;
    private Vector2 scale = Vector2.one;
    private bool wasGrounded = true;
    private float fallSpeed;
    private float runDustTimer;

    private void Awake()
    {
        if (player == null || sprite == null || dust == null || sfx == null || jumpClip == null || landClip == null) Debug.LogError("PlayerJuice: 인스펙터 참조가 비어 있습니다.", this);
        baseScale = sprite.localScale;
    }

    private void OnEnable() => player.Jumped += HandleJumped;
    private void OnDisable() => player.Jumped -= HandleJumped;

    private void HandleJumped()
    {
        scale = jumpStretch;
        dust.Emit(jumpDustCount);
        sfx.PlayOneShot(jumpClip);
    }

    private void Update()
    {
        bool grounded = player.IsGrounded;
        if (!grounded) fallSpeed = Mathf.Max(fallSpeed, -player.Velocity.y);
        else
        {
            if (!wasGrounded && fallSpeed >= minLandSpeed)
            {
                scale = landSquash;
                dust.Emit(landDustCount);
                sfx.PlayOneShot(landClip);
            }
            fallSpeed = 0f;
        }
        wasGrounded = grounded;

        Vector3 velocity = player.Velocity;
        bool running = grounded && new Vector2(velocity.x, velocity.z).magnitude >= minRunSpeed;
        runDustTimer = running ? runDustTimer - Time.deltaTime : 0f;
        if (running && runDustTimer <= 0f)
        {
            dust.Emit(1);
            runDustTimer = runDustInterval;
        }

        scale = Vector2.Lerp(scale, Vector2.one, 1f - Mathf.Exp(-recoverSpeed * Time.deltaTime));
        sprite.localScale = new Vector3(baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z);
    }
}
