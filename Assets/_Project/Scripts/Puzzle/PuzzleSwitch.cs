using UnityEngine;

// Interaction 레이어 트리거(바닥 윗면 바로 위의 얇은 상자)에 붙인다. 위에 서는 것은 아래 바닥이다.
// 플레이어 판정은 PlayerInteractionSensor가 알려 주고, 밀 수 있는 블록은 여기서 직접 조회한다(실제 크기로만).
// 토글: 들어오는 순간 한 번 A ↔ B. 압력판: 플레이어나 블록이 위에 있는 동안 B, 비면 A.
public class PuzzleSwitch : MonoBehaviour, IResettable
{
    private enum Mode { Toggle, PressurePlate }

    [SerializeField] private Mode mode;
    [SerializeField] private TriggeredMover[] movers;
    [Tooltip("이 스위치의 트리거. 밀 수 있는 블록이 겹치는지 볼 범위")]
    [SerializeField] private BoxCollider trigger;
    [Tooltip("밀 수 있는 블록을 찾을 레이어 (World)")]
    [SerializeField] private LayerMask blockMask;
    [Tooltip("콜라이더 없는 판 모양 겉모습")]
    [SerializeField] private Renderer visual;
    [Tooltip("A 상태(안 눌림) 머티리얼")]
    [SerializeField] private Material materialA;
    [Tooltip("B 상태(눌림) 머티리얼. A보다 밝게")]
    [SerializeField] private Material materialB;
    [Tooltip("압력판: 눌린 동안 겉모습이 내려가는 깊이 (m)")]
    [SerializeField] private float pressDepth = 0.08f;
    [Tooltip("토글: 밟은 순간 겉모습이 눌렸다 올라오는 시간 (초)")]
    [SerializeField] private float toggleDipTime = 0.25f;
    [Tooltip("블록이 판 밖으로 나와도 되는 여유 (m). 블록 바닥이 판 안에 다 들어와야 눌린다")]
    [SerializeField] private float blockFitTolerance = 0.15f;
    [SerializeField] private AudioSource sfx;
    [Tooltip("B로 바뀔 때 (켜짐·눌림)")]
    [SerializeField] private AudioClip onClip;
    [Tooltip("A로 돌아갈 때 (꺼짐·뗌)")]
    [SerializeField] private AudioClip offClip;

    private readonly Collider[] hits = new Collider[8];
    private Room room;
    private Vector3 visualRest;
    private bool isB;
    private float dipLeft;
    private bool playerOn;
    private bool blockOn;
    // 리셋 직후 이미 올라가 있던 블록은 토글 누름으로 치지 않는다.
    private bool forgetBlock = true;

    private void Awake()
    {
        if (movers == null || movers.Length == 0 || trigger == null || visual == null || materialA == null || materialB == null
            || sfx == null || onClip == null || offClip == null)
            Debug.LogError("PuzzleSwitch: 인스펙터 참조가 비어 있습니다.", this);
        room = GetComponentInParent<Room>();
        if (room == null) Debug.LogWarning("PuzzleSwitch: Room 부모가 없어 룸 다시 시작에서 빠집니다.", this);
        visualRest = visual.transform.localPosition;
        ShowState();
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    // 센서: 플레이어가 새로 올라옴. counts가 false면 리셋·전환으로 생긴 겹침이라 토글은 누르지 않는다.
    public void PlayerEntered(bool counts)
    {
        playerOn = true;
        if (mode == Mode.Toggle && counts) Press();
    }

    public void PlayerLeft() => playerOn = false;

    private void FixedUpdate()
    {
        bool wasBlockOn = blockOn;
        blockOn = HasBlockOn();
        if (forgetBlock)
        {
            forgetBlock = false;
            wasBlockOn = blockOn;
        }

        if (mode == Mode.Toggle)
        {
            if (blockOn && !wasBlockOn) Press();
            return;
        }

        bool pressed = playerOn || blockOn;
        if (pressed == isB) return;
        isB = pressed;
        foreach (TriggeredMover mover in movers) mover.MoveTo(isB);
        ShowState();
        PlayClick();
    }

    private bool HasBlockOn()
    {
        Bounds bounds = trigger.bounds;
        int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, hits, Quaternion.identity, blockMask,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Rigidbody body = hits[i].attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PushableBlock _)) continue;
            Bounds block = hits[i].bounds;
            if (block.min.x >= bounds.min.x - blockFitTolerance && block.max.x <= bounds.max.x + blockFitTolerance &&
                block.min.z >= bounds.min.z - blockFitTolerance && block.max.z <= bounds.max.z + blockFitTolerance) return true;
        }
        return false;
    }

    private void Press()
    {
        // 하나라도 움직이거나 대기 중이면 누름 전체를 무시해 연결된 오브젝트끼리 A/B가 어긋나지 않게 한다.
        foreach (TriggeredMover mover in movers)
            if (mover.IsBusy) return;

        isB = !isB;
        foreach (TriggeredMover mover in movers) mover.Toggle();
        dipLeft = toggleDipTime;
        ShowState();
        PlayClick();
    }

    // 토글 눌림 반응(원칙 12): 바로 눌렸다가 천천히 올라온다.
    private void Update()
    {
        if (dipLeft <= 0f) return;
        dipLeft = Mathf.Max(0f, dipLeft - Time.deltaTime);
        float t = dipLeft / toggleDipTime;
        visual.transform.localPosition = visualRest + Vector3.down * (pressDepth * t * t);
    }

    private void PlayClick() => sfx.PlayOneShot(isB ? onClip : offClip);

    private void ShowState()
    {
        visual.sharedMaterial = isB ? materialB : materialA;
        bool lowered = mode == Mode.PressurePlate && isB;
        visual.transform.localPosition = visualRest + (lowered ? Vector3.down * pressDepth : Vector3.zero);
    }

    public void OnReset(ResetScope scope)
    {
        if (!GameRoot.Instance.ShouldResetPuzzle(room, scope)) return;
        isB = false;
        playerOn = false;
        forgetBlock = true;
        dipLeft = 0f;
        ShowState();
    }
}
