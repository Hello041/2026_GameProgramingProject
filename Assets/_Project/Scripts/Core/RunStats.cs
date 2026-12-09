using System.Collections.Generic;
using UnityEngine;

public class RunStats : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("씬의 모든 룸. 순서가 가장 앞인 룸이 시작 룸이다")]
    [SerializeField] private Room[] rooms;

    public float ElapsedTime { get; private set; }
    public int DimensionSwitchCount { get; private set; }
    public int FallCount { get; private set; }
    // 리스폰 위치. 마지막으로 지났거나 룸 출구로 도착한 체크포인트 (순서 비교 없음: 룸을 양방향으로 오간다)
    public Checkpoint CurrentCheckpoint { get; private set; }
    public Room CurrentRoom => CurrentCheckpoint.Room;
    // 룸이 순간이동으로 떨어져 있어 현재 룸 높이만 쓴다.
    public float FallHeight => CurrentRoom.FallHeight;

    private Room startRoom;
    private readonly List<Checkpoint> checkpoints = new();

    private void Awake()
    {
        if (dimensionMode == null || rooms == null || rooms.Length == 0)
            Debug.LogError("RunStats: DimensionMode 또는 룸 목록이 비어 있습니다.", this);

        startRoom = rooms[0];
        foreach (Room room in rooms)
        {
            if (room.Order < startRoom.Order) startRoom = room;
            checkpoints.AddRange(room.GetComponentsInChildren<Checkpoint>(true));
        }
        CurrentCheckpoint = startRoom.Checkpoint;
        WarnUnlistedRooms();
    }

    // 룸을 추가하다 목록에 빠뜨리면 리셋·안전 구역에서 빠지므로 알린다.
    private void WarnUnlistedRooms()
    {
        foreach (Room room in FindObjectsByType<Room>(FindObjectsSortMode.None))
            if (System.Array.IndexOf(rooms, room) < 0)
                Debug.LogWarning($"RunStats: 룸 목록에 없는 활성 룸 '{room.name}'이 있습니다.", room);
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

    // 체크포인트 통과와 룸 출구 도착이 함께 쓴다.
    public void PassCheckpoint(Checkpoint checkpoint) => CurrentCheckpoint = checkpoint;

    public bool IsInCheckpointSafeZone(Bounds bounds)
    {
        foreach (Checkpoint checkpoint in checkpoints)
            if (checkpoint.OverlapsSafeZone(bounds)) return true;
        return false;
    }

    public void OnReset(ResetScope scope)
    {
        if (scope != ResetScope.Full) return;
        ElapsedTime = 0f;
        DimensionSwitchCount = 0;
        FallCount = 0;
        CurrentCheckpoint = startRoom.Checkpoint;
    }
}
