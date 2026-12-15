using System.Collections.Generic;
using UnityEngine;

// 모드 전환 때 OnTriggerEnter/Exit이 누락될 수 있어 트리거 이벤트 대신 매 물리 프레임 직접 조회한다.
public class PlayerInteractionSensor : MonoBehaviour
{
    [SerializeField] private CapsuleCollider body;
    [Tooltip("2D 몸의 가운데 상자. Z 길이를 여기서 읽는다")]
    [SerializeField] private BoxCollider body2D;
    [SerializeField] private LayerMask interactionMask;

    private readonly Collider[] hits = new Collider[16];
    private readonly List<PuzzleSwitch> touchedSwitches = new();
    private readonly List<PuzzleSwitch> insideSwitches = new();
    private bool forgetSwitches = true;

    public Ladder Ladder { get; private set; }
    public DimensionAltar Altar { get; private set; }
    public JumpPad JumpPad { get; private set; }
    // E를 눌러야 들어가는 입구 (허브 스테이지 입구)
    public RoomExit Entrance { get; private set; }
    public TutorialHint Hint { get; private set; }
    // 자물쇠 앞에 서 있는 잠긴 입구
    public RoomExit LockedEntrance { get; private set; }

    private void Awake()
    {
        if (body == null || body2D == null) Debug.LogError("PlayerInteractionSensor: 몸 콜라이더가 비어 있습니다.", this);
    }

    // PlayerController.FixedUpdate에서 Rigidbody 위치로 호출한다.
    public void Scan(Vector3 position, Dimension mode, bool grounded)
    {
        Vector3 center = position + body.center;
        int count;
        if (mode == Dimension.Mode2D)
        {
            // 2D에서는 Z로 긴 상자로 조회해, 다른 깊이의 트리거도 화면상 겹치면 잡는다.
            var halfExtents = new Vector3(body.radius, body.height * 0.5f, body2D.size.z * 0.5f);
            count = Physics.OverlapBoxNonAlloc(center, halfExtents, hits, Quaternion.identity,
                interactionMask, QueryTriggerInteraction.Collide);
        }
        else
        {
            Vector3 half = Vector3.up * (body.height * 0.5f - body.radius);
            count = Physics.OverlapCapsuleNonAlloc(center + half, center - half, body.radius,
                hits, interactionMask, QueryTriggerInteraction.Collide);
        }

        Ladder = null;
        Altar = null;
        JumpPad = null;
        Entrance = null;
        Hint = null;
        LockedEntrance = null;
        touchedSwitches.Clear();
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out Ladder ladder))
            {
                if (mode == Dimension.Mode2D) Ladder = ladder;
            }
            else if (hits[i].TryGetComponent(out DimensionAltar altar)) Altar = altar;
            else if (hits[i].TryGetComponent(out JumpPad pad)) JumpPad = pad;
            else if (hits[i].TryGetComponent(out PuzzleSwitch puzzleSwitch)) touchedSwitches.Add(puzzleSwitch);
            else if (hits[i].TryGetComponent(out ExitPortal portal)) portal.Reach();
            else if (hits[i].TryGetComponent(out RoomExit exit))
            {
                if (exit.RequiresPress) Entrance = exit;
                else exit.Reach();
            }
            else if (hits[i].TryGetComponent(out Checkpoint checkpoint)) checkpoint.Pass();
            else if (hits[i].TryGetComponent(out TutorialHint hint)) Hint = hint;
            else if (hits[i].TryGetComponent(out LockedEntranceNotice notice)) LockedEntrance = notice.Entrance;
        }

        UpdateSwitches(grounded);
    }

    // 몸이 바뀌거나 위치가 리셋되어 생긴 겹침은 누름이 아니다. 다음 조회에서 겹친 스위치를 "이미 안에 있음"으로 둔다.
    public void ForgetSwitches() => forgetSwitches = true;

    private void UpdateSwitches(bool grounded)
    {
        bool forget = forgetSwitches;
        forgetSwitches = false;

        // 공중에서는 안에 있음을 갱신하지 않는다. 제자리 점프로 얇은 트리거를 벗어났다 내려와도 다시 누르지 않게(압력판도 눌린 채).
        if (!forget && !grounded) return;

        foreach (PuzzleSwitch puzzleSwitch in insideSwitches)
            if (!touchedSwitches.Contains(puzzleSwitch)) puzzleSwitch.PlayerLeft();
        foreach (PuzzleSwitch puzzleSwitch in touchedSwitches)
            if (!insideSwitches.Contains(puzzleSwitch)) puzzleSwitch.PlayerEntered(!forget);
        insideSwitches.Clear();
        insideSwitches.AddRange(touchedSwitches);
    }
}
