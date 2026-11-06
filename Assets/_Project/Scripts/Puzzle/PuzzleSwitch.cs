using UnityEngine;

// Interaction 레이어 트리거(바닥 윗면 바로 위의 얇은 상자)에 붙인다. 위에 서는 것은 아래 바닥이다.
// 누름 판정은 PlayerInteractionSensor가 한다(들어오는 순간 한 번).
public class PuzzleSwitch : MonoBehaviour, IResettable
{
    [SerializeField] private TriggeredMover[] movers;
    [Tooltip("콜라이더 없는 판 모양 겉모습")]
    [SerializeField] private Renderer visual;
    [Tooltip("A 상태(안 눌림) 머티리얼")]
    [SerializeField] private Material materialA;
    [Tooltip("B 상태(눌림) 머티리얼. A보다 밝게")]
    [SerializeField] private Material materialB;

    private Room room;
    private bool isB;

    private void Awake()
    {
        if (movers == null || movers.Length == 0 || visual == null || materialA == null || materialB == null)
            Debug.LogError("PuzzleSwitch: 인스펙터 참조가 비어 있습니다.", this);
        room = GetComponentInParent<Room>();
        if (room == null) Debug.LogWarning("PuzzleSwitch: Room 부모가 없어 룸 다시 시작에서 빠집니다.", this);
        ShowState();
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    public void Press()
    {
        // 하나라도 움직이거나 대기 중이면 누름 전체를 무시해 연결된 오브젝트끼리 A/B가 어긋나지 않게 한다.
        foreach (TriggeredMover mover in movers)
            if (mover.IsBusy) return;

        isB = !isB;
        foreach (TriggeredMover mover in movers) mover.Toggle();
        ShowState();
    }

    private void ShowState() => visual.sharedMaterial = isB ? materialB : materialA;

    public void OnReset(ResetScope scope)
    {
        if (!GameRoot.Instance.ShouldResetPuzzle(room, scope)) return;
        isB = false;
        ShowState();
    }
}
