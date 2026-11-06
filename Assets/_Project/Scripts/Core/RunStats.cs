using UnityEngine;

public class RunStats : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("씬의 모든 룸. 순서가 가장 앞인 룸이 시작 룸이다")]
    [SerializeField] private Room[] rooms;

    public float ElapsedTime { get; private set; }
    public int DimensionSwitchCount { get; private set; }
    public int FallCount { get; private set; }
    public Room CurrentRoom { get; private set; }
    // 현재 룸과 순서가 그보다 앞인 룸들 중 가장 낮은 낙하 높이. 이전 룸 바닥에 서 있어도 낙하로 보지 않게 한다.
    public float FallHeight { get; private set; }

    private Room startRoom;

    private void Awake()
    {
        if (dimensionMode == null || rooms == null || rooms.Length == 0)
            Debug.LogError("RunStats: DimensionMode 또는 룸 목록이 비어 있습니다.", this);

        startRoom = rooms[0];
        foreach (Room room in rooms)
            if (room.Order < startRoom.Order) startRoom = room;
        SetCurrentRoom(startRoom);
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

    // 제단 E·디버그 Tab 모두 전환이 실제로 시작될 때 센다.
    private void HandleSwitchStarted(Dimension mode, float targetZ) => AddDimensionSwitch();

    private void Update()
    {
        if (GameRoot.Instance.State == GameState.Playing)
            ElapsedTime += Time.deltaTime;
    }

    public void AddDimensionSwitch() => DimensionSwitchCount++;

    public void AddFall() => FallCount++;

    public void EnterRoom(Room room)
    {
        if (room.Order > CurrentRoom.Order) SetCurrentRoom(room);
    }

    public bool IsInCheckpointSafeZone(Bounds bounds)
    {
        foreach (Room room in rooms)
            if (room.Checkpoint.OverlapsSafeZone(bounds)) return true;
        return false;
    }

    private void SetCurrentRoom(Room current)
    {
        CurrentRoom = current;
        FallHeight = current.FallHeight;
        foreach (Room room in rooms)
            if (room.Order < current.Order) FallHeight = Mathf.Min(FallHeight, room.FallHeight);
    }

    public void OnReset(ResetScope scope)
    {
        if (scope != ResetScope.Full) return;
        ElapsedTime = 0f;
        DimensionSwitchCount = 0;
        FallCount = 0;
        SetCurrentRoom(startRoom);
    }
}
