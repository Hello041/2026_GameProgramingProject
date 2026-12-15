using UnityEngine;

// World 레이어 BoxCollider(2 × 1.5 × 2) + isKinematic Rigidbody인 루트(스케일 1)에 붙인다. 겉모습은 콜라이더 없는 자식 Visual.
// 3D에서 플레이어가 옆면을 잡고(F) 그 면 쪽으로 입력하는 동안 PlayerController가 매 물리 프레임 Push를 부른다.
// 밀기가 끊긴 것을 알아채고 잡은 플레이어에게 이동량을 넘기려고 PlayerController보다 먼저 FixedUpdate를 돈다.
[DefaultExecutionOrder(-10)]
public class PushableBlock : MonoBehaviour, IResettable
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private BoxCollider box;
    [Tooltip("콜라이더 없는 겉모습. 대기·실패 때 이것만 흔든다")]
    [SerializeField] private Transform visual;
    [Tooltip("밀기 대기 시간")]
    [SerializeField] private PlayerMovementConfig config;
    [Tooltip("목표 위치가 비어 있는지 볼 레이어 (World, Player)")]
    [SerializeField] private LayerMask obstacleMask;
    [Tooltip("아래 바닥으로 볼 레이어 (World)")]
    [SerializeField] private LayerMask floorMask;

    [Header("이동")]
    [SerializeField] private float stepX = 1f;
    [SerializeField] private float stepZ = 1f;
    [SerializeField] private float moveTimeX = 0.25f;
    [SerializeField] private float moveTimeZ = 0.25f;

    [Header("겉모습")]
    [Tooltip("대기 시간이 찰 때까지 미는 방향으로 기울어지는 거리 (m)")]
    [SerializeField] private float leanDistance = 0.08f;
    [SerializeField] private float shakeAmplitude = 0.03f;
    [SerializeField] private float shakeFrequency = 50f;
    [Tooltip("밀 수 없을 때 떨리는 시간 (초)")]
    [SerializeField] private float failShakeTime = 0.25f;
    [Tooltip("아래 바닥 검사 거리 (m)")]
    [SerializeField] private float floorCheckDistance = 0.15f;
    [Tooltip("멈출 때 흔들림 시간 (초)")]
    [SerializeField] private float stopShakeTime = 0.12f;
    [SerializeField] private AudioSource sfx;
    [Tooltip("밀려 움직이기 시작할 때: 마찰·긁힘")]
    [SerializeField] private AudioClip scrapeClip;
    [SerializeField] private AudioClip stopClip;
    [Tooltip("못 미는 방향으로 밀었을 때 (떨림과 함께)")]
    [SerializeField] private AudioClip failClip;
    [Tooltip("움직이는 동안 바닥에서 이는 먼지")]
    [SerializeField] private ParticleSystem dust;

    // 옆에 닿아 있기만 한 콜라이더를 막힘으로 보지 않도록 검사 상자를 줄이는 두께
    private const float Skin = 0.02f;

    private readonly Collider[] hits = new Collider[8];
    private Room room;
    private Vector3 startPosition;
    private Vector3 boundsOffset;
    private Vector3 halfSize;

    private bool pushedThisStep;
    private Vector3 pushDirection;
    private float pushTime;
    private float failShakeLeft;

    private PlayerController grabber;
    private bool isMoving;
    private Vector3 moveFrom;
    private Vector3 moveTo;
    private float moveDuration;
    private float moveElapsed;

    private void Awake()
    {
        if (rb == null || box == null || visual == null || config == null || sfx == null || scrapeClip == null || stopClip == null || failClip == null || dust == null)
            Debug.LogError("PushableBlock: 인스펙터 참조가 비어 있습니다.", this);
        startPosition = rb.position;
        boundsOffset = box.bounds.center - rb.position;
        halfSize = box.bounds.extents;
        room = GetComponentInParent<Room>();
        if (room == null) Debug.LogWarning("PushableBlock: Room 부모가 없어 룸 다시 시작에서 빠집니다.", this);
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    // 잡는 순간 한 번 부른다. 입력 방향이 아니라 닿아 있는 면으로 미는 방향(플레이어 → 블록)을 정해 돌려준다.
    public Vector3 Grab(PlayerController player)
    {
        grabber = player;
        Vector3 offset = player.Position - (rb.position + boundsOffset);
        pushDirection = Mathf.Abs(offset.x) / halfSize.x > Mathf.Abs(offset.z) / halfSize.z
            ? new Vector3(-Mathf.Sign(offset.x), 0f, 0f)
            : new Vector3(0f, 0f, -Mathf.Sign(offset.z));
        pushTime = 0f;
        return pushDirection;
    }

    public void Release(PlayerController player)
    {
        if (grabber == player) grabber = null;
    }

    // 잡은 면 정면에서 distance만큼 떨어진 수평 위치 (y는 쓰지 않는다)
    public Vector3 GrabPoint(float distance)
    {
        Vector3 center = rb.position + boundsOffset;
        return center - pushDirection * (Vector3.Scale(halfSize, pushDirection).magnitude + distance);
    }

    // 잡은 플레이어가 미는 방향으로 입력하는 동안 매 물리 프레임 부른다.
    public void Push()
    {
        if (isMoving) return;
        pushedThisStep = true;
        pushTime += Time.fixedDeltaTime;
        if (pushTime < config.PushDelay) return;

        pushTime = 0f;
        if (!TryMove(pushDirection))
        {
            failShakeLeft = failShakeTime;
            sfx.PlayOneShot(failClip);
        }
    }

    private void FixedUpdate()
    {
        if (isMoving)
        {
            moveElapsed = Mathf.Min(moveElapsed + Time.fixedDeltaTime, moveDuration);
            float t = moveElapsed / moveDuration;
            float easeOut = 1f - (1f - t) * (1f - t);
            Vector3 next = Vector3.Lerp(moveFrom, moveTo, easeOut);
            if (grabber != null) grabber.Carry(next - rb.position);
            rb.MovePosition(next);
            if (moveElapsed >= moveDuration)
            {
                isMoving = false;
                failShakeLeft = stopShakeTime;
                sfx.PlayOneShot(stopClip);
            }
        }

        // 지난 물리 프레임에 아무도 밀지 않았으면 대기 시간을 처음부터 센다.
        if (!pushedThisStep) pushTime = 0f;
        pushedThisStep = false;
        failShakeLeft = Mathf.Max(0f, failShakeLeft - Time.fixedDeltaTime);
    }

    private void Update()
    {
        float shake = Mathf.Sin(Time.time * shakeFrequency) * shakeAmplitude;
        Vector3 offset = Vector3.zero;
        if (failShakeLeft > 0f) offset = pushDirection * shake;
        else if (pushTime > 0f) offset = pushDirection * (leanDistance * pushTime / config.PushDelay + shake);
        visual.localPosition = offset;
    }

    private bool TryMove(Vector3 direction)
    {
        bool alongX = direction.x != 0f;
        Vector3 target = rb.position + direction * (alongX ? stepX : stepZ);
        if (!IsEmpty(target) || !HasFloor(target) || InCheckpointSafeZone(target)) return false;

        moveFrom = rb.position;
        moveTo = target;
        moveDuration = alongX ? moveTimeX : moveTimeZ;
        moveElapsed = 0f;
        isMoving = true;
        sfx.PlayOneShot(scrapeClip);
        dust.Play();
        return true;
    }

    private bool InCheckpointSafeZone(Vector3 position) =>
        GameRoot.Instance.Stats.IsInCheckpointSafeZone(
            new Bounds(position + boundsOffset, (halfSize - Vector3.one * Skin) * 2f));

    private bool IsEmpty(Vector3 position)
    {
        int count = Physics.OverlapBoxNonAlloc(position + boundsOffset, halfSize - Vector3.one * Skin, hits,
            Quaternion.identity, obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (hits[i] != box) return false;
        return true;
    }

    // 밑면 네 모서리 모두 바로 아래에 바닥이 있어야 한다(가장자리에 걸친 채 멈추지 않게). Z로 밀 때 사이 틈은 보지 않는다.
    private bool HasFloor(Vector3 position)
    {
        Vector3 bottom = position + boundsOffset + Vector3.down * halfSize.y;
        float inX = halfSize.x - Skin;
        float inZ = halfSize.z - Skin;
        return HasFloorAt(bottom + new Vector3(inX, 0f, inZ)) && HasFloorAt(bottom + new Vector3(-inX, 0f, inZ))
            && HasFloorAt(bottom + new Vector3(inX, 0f, -inZ)) && HasFloorAt(bottom + new Vector3(-inX, 0f, -inZ));
    }

    // 시작점이 블록 콜라이더 안이면 레이가 자기 자신에 맞지 않는다.
    private bool HasFloorAt(Vector3 point) =>
        Physics.Raycast(point + Vector3.up * Skin, Vector3.down, floorCheckDistance + Skin, floorMask,
            QueryTriggerInteraction.Ignore);

    public void OnReset(ResetScope scope)
    {
        if (GameRoot.Instance.ShouldResetPuzzle(room, scope)) ReturnToStart();
    }

    // 룸 리셋, 그리고 밑의 유령 발판이 사라질 때(GhostPlatform) 처음 자리로 돌아간다.
    public void ReturnToStart()
    {
        isMoving = false;
        grabber = null;
        pushTime = 0f;
        failShakeLeft = 0f;
        pushedThisStep = false;
        rb.position = startPosition;
        transform.position = startPosition;
        visual.localPosition = Vector3.zero;
    }

    // 유령 발판이 사라져 돌아왔을 때: 시작 자리에 먼지로 짧게 표시한다.
    public void ReturnToStartWithMark()
    {
        ReturnToStart();
        dust.Play();
    }
}
