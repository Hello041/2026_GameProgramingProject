using UnityEngine;

// 대상 오브젝트(World 레이어 BoxCollider + isKinematic Rigidbody)에 붙인다. 씬에 놓인 위치가 A 위치다.
// 승강 발판이 태운 플레이어에게 이동량을 넘기므로 PlayerController보다 먼저 FixedUpdate를 돈다.
[DefaultExecutionOrder(-10)]
public class TriggeredMover : MonoBehaviour, IResettable
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private BoxCollider box;
    [Tooltip("B 위치 (월드 좌표)")]
    [SerializeField] private Vector3 positionB;
    [Tooltip("A ↔ B 이동 시간 (초)")]
    [SerializeField] private float moveDuration = 1f;
    [Tooltip("승강 발판: 위에 서 있는 플레이어를 태우고 함께 움직인다")]
    [SerializeField] private bool isLift;
    [Tooltip("경로의 플레이어를 기다리지 않고 밀어낸다. 밀려날 곳이 막혀 있으면 그때만 대기한다")]
    [SerializeField] private bool pushesPlayer;
    [Tooltip("경로에 있으면 대기하는 대상. Player 레이어")]
    [SerializeField] private LayerMask blockerMask;
    [Tooltip("밀 수 있는 블록을 찾을 레이어. World 레이어 (kinematic끼리는 부딪히지 않아 뚫고 지나가지 않게)")]
    [SerializeField] private LayerMask blockMask;
    [Tooltip("대상 윗면 위로 '위에 있음'을 검사하는 높이 (m)")]
    [SerializeField] private float topCheckHeight = 0.1f;
    [SerializeField] private AudioSource sfx;
    [Tooltip("출발할 때 (문·계단·발판이 움직이기 시작함)")]
    [SerializeField] private AudioClip moveClip;

    // 옆에 닿아 있기만 한 플레이어를 경로로 보지 않도록 검사 상자를 줄이는 두께
    private const float Skin = 0.02f;

    public bool IsBusy { get; private set; }

    private readonly Collider[] hits = new Collider[16];
    private Room room;
    private Vector3 positionA;
    private Vector3 boundsOffset;
    private Vector3 halfSize;
    private Vector3 from;
    private Vector3 to;
    private float elapsed;
    // 이번 이동에 걸리는 시간. 압력판으로 도중에 방향을 바꾸면 남은 거리만큼 짧아진다.
    private float duration;
    private bool started;
    private bool atB;
    // 이번 물리 프레임에 함께 옮길 플레이어 (승강 발판에 탄 플레이어, 또는 밀어내는 플레이어)
    private PlayerController carried;

    private void Awake()
    {
        if (rb == null || box == null || sfx == null || moveClip == null) Debug.LogError("TriggeredMover: 인스펙터 참조가 비어 있습니다.", this);
        positionA = rb.position;
        boundsOffset = box.bounds.center - rb.position;
        halfSize = box.bounds.extents;
        room = GetComponentInParent<Room>();
        if (room == null) Debug.LogWarning("TriggeredMover: Room 부모가 없어 룸 다시 시작에서 빠집니다.", this);
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    public void Toggle()
    {
        if (IsBusy) return;
        MoveTo(!atB);
    }

    // 압력판: 이동·대기 중이어도 그 자리에서 목표만 바꾼다. 출발 전처럼 경로가 비기를 다시 기다린다.
    public void MoveTo(bool toB)
    {
        if (toB == atB) return;
        atB = toB;
        from = rb.position;
        to = atB ? positionB : positionA;
        float full = Vector3.Distance(positionA, positionB);
        duration = full > 0f ? moveDuration * Vector3.Distance(from, to) / full : 0f;
        elapsed = 0f;
        started = false;
        IsBusy = true;
    }

    private void FixedUpdate()
    {
        if (!IsBusy) return;

        // 출발 전에는 경로 전체가 비어야 하고, 이동 중에는 다음 위치만 본다. 막히면 그 자리에서 기다린다.
        if (!started)
        {
            if (!pushesPlayer && IsBlocked(from, to)) return;
            started = true;
            sfx.PlayOneShot(moveClip);
        }

        float nextElapsed = Mathf.Min(elapsed + Time.fixedDeltaTime, duration);
        Vector3 next = duration > 0f ? Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, nextElapsed / duration)) : to;
        if (IsBlocked(rb.position, next)) return;

        elapsed = nextElapsed;
        if (carried != null) carried.Carry(next - rb.position);
        rb.MovePosition(next);
        if (elapsed >= duration) IsBusy = false;
    }

    // a ~ b 위치의 콜라이더를 덮는 상자 + 윗면 위 topCheckHeight.
    // 승강 발판이 태운 플레이어, 밀어낼 수 있는 플레이어는 대기 대상에서 빼고 carried에 둔다.
    private bool IsBlocked(Vector3 a, Vector3 b)
    {
        Vector3 min = Vector3.Min(a, b) + boundsOffset - halfSize + Vector3.one * Skin;
        Vector3 max = Vector3.Max(a, b) + boundsOffset + halfSize - Vector3.one * Skin;
        max.y += topCheckHeight + Skin;

        carried = null;
        Vector3 center = (min + max) * 0.5f;
        Vector3 half = (max - min) * 0.5f;

        int blockCount = Physics.OverlapBoxNonAlloc(center, half, hits, Quaternion.identity, blockMask,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < blockCount; i++)
        {
            Rigidbody other = hits[i].attachedRigidbody;
            if (other != null && other.TryGetComponent(out PushableBlock _)) return true;
        }

        int count = Physics.OverlapBoxNonAlloc(center, half, hits, Quaternion.identity, blockerMask,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Rigidbody body = hits[i].attachedRigidbody;
            // 2D 몸은 콜라이더가 3개라 같은 플레이어가 여러 번 잡힌다.
            if (carried != null && body == carried.Body) continue;
            if (body != null && body.TryGetComponent(out PlayerController player)
                && ((isLift && player.GroundCollider == box) || (pushesPlayer && player.CanBePushed(b - a, box))))
            {
                carried = player;
                continue;
            }
            return true;
        }
        return false;
    }

    public void OnReset(ResetScope scope)
    {
        if (GameRoot.Instance.ShouldResetPuzzle(room, scope)) SnapToA();
    }

    // 차원 연동 오브젝트는 낙하 리스폰에서도 A로 돌아간다.
    public void SnapToA()
    {
        IsBusy = false;
        started = false;
        atB = false;
        carried = null;
        rb.position = positionA;
        transform.position = positionA;
    }
}
