using System.Collections.Generic;
using UnityEngine;

public class RunStats : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("씬의 모든 룸. 순서가 가장 앞인 룸이 시작 룸이다")]
    [SerializeField] private Room[] rooms;
    [Tooltip("허브 룸. 이 룸의 체크포인트(도착 지점)는 튜토리얼에서 넘어올 때 서는 자리일 뿐, 리스폰은 언제나 허브 중앙이다")]
    [SerializeField] private Room hub;
    [Tooltip("허브 중앙 체크포인트. 허브의 모든 리스폰·복귀·시작 위치")]
    [SerializeField] private Checkpoint hubCenter;
    [Tooltip("최종 스테이지 구간 (Room.section). 깨면 최종 결과를 보여 준다")]
    [SerializeField] private int finalSection = 4;

    private const string ClearedKey = "ClearedStages";
    private const string BestTimeKey = "BestTime";

    // 현재 스테이지 시간. 스테이지에 들어갈 때 0으로 돌린다.
    public float ElapsedTime { get; private set; }
    public int DimensionSwitchCount { get; private set; }
    public int FallCount { get; private set; }
    // 리스폰 위치. 마지막으로 지났거나 룸 출구로 도착한 체크포인트 (순서 비교 없음: 룸을 양방향으로 오간다)
    public Checkpoint CurrentCheckpoint { get; private set; }
    public Room CurrentRoom => CurrentCheckpoint.Room;
    // 플레이어가 리셋 때 서는 자리. 낙하하면 밟아 본 제단일 수 있고, 그 밖에는 현재 체크포인트다.
    public Vector3 RespawnPosition => fallRespawn ?? CurrentCheckpoint.transform.position;
    // 룸이 순간이동으로 떨어져 있어 현재 룸 높이만 쓴다.
    public float FallHeight => CurrentRoom.FallHeight;
    public int FinalSection => finalSection;
    public Checkpoint HubCenter => hubCenter;

    // 진행 저장: 깬 구간 수 (명세 2.2). 스테이지 최고 기록은 구간별로 저장하고 0이면 기록 없음.
    public static int ClearedSections => PlayerPrefs.GetInt(ClearedKey, 0);
    public static float BestTime(int section) => PlayerPrefs.GetFloat(BestTimeKey + section, 0f);
    public float TotalBestTime
    {
        get
        {
            float total = 0f;
            for (int s = 2; s <= finalSection; s++) total += BestTime(s);
            return total;
        }
    }


    private Vector3? fallRespawn;
    // 현재 룸에서 밟아 본 제단. 안 가 본 제단으로 살아나 퍼즐을 건너뛰지 않게 한다.
    private readonly List<DimensionAltar> visitedAltars = new();
    private Room startRoom;
    private readonly List<Checkpoint> checkpoints = new();

    private void Awake()
    {
        if (dimensionMode == null || rooms == null || rooms.Length == 0 || hub == null || hubCenter == null)
            Debug.LogError("RunStats: DimensionMode, 룸 목록, 허브 또는 허브 중앙 체크포인트가 비어 있습니다.", this);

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
        if (GameRoot.Instance.State == GameState.Playing && CurrentRoom.IsStage)
            ElapsedTime += Time.deltaTime;
    }

    public void AddDimensionSwitch() => DimensionSwitchCount++;

    public void AddFall() => FallCount++;

    // [게임 시작] 위치: 처음 = 시작 룸의 체크포인트(튜토리얼이 없으면 허브 도착 지점), 그 뒤 = 허브 중앙.
    // [튜토리얼]은 진행과 관계없이 시작 룸에서 시작한다.
    public void MoveToStart(bool tutorial)
    {
        CurrentCheckpoint = tutorial || ClearedSections == 0 ? startRoom.Checkpoint : hubCenter;
        ForgetAltars();
    }

    public void StartStage()
    {
        ElapsedTime = 0f;
        DimensionSwitchCount = 0;
        FallCount = 0;
    }

    // 깬 단계가 저장값 바로 다음일 때만 1 올린다(다시 깨도 그대로). 스테이지는 최고 기록을 남긴다.
    public void ClearSection(int section)
    {
        if (ClearedSections == section - 1) PlayerPrefs.SetInt(ClearedKey, section);
        float best = BestTime(section);
        if (section >= 2 && (best == 0f || ElapsedTime < best)) PlayerPrefs.SetFloat(BestTimeKey + section, ElapsedTime);
        PlayerPrefs.Save();
    }

    // [새로 하기]·디버그 F4. 해상도 등 Unity 설정도 PlayerPrefs에 있어 DeleteAll 대신 우리 키만 지운다.
    public void ClearProgress()
    {
        PlayerPrefs.DeleteKey(ClearedKey);
        for (int s = 2; s <= finalSection; s++) PlayerPrefs.DeleteKey(BestTimeKey + s);
        PlayerPrefs.Save();
    }

    // 체크포인트 통과와 룸 출구 도착이 함께 쓴다. 허브 도착 지점은 튜토리얼에서 넘어올 때 걸어 들어가는 자리로만 쓰고,
    // 리스폰은 허브 중앙으로 한다(사용자 결정 2026-12-10).
    public void PassCheckpoint(Checkpoint checkpoint)
    {
        Room from = CurrentRoom;
        CurrentCheckpoint = checkpoint == hub.Checkpoint ? hubCenter : checkpoint;
        fallRespawn = null;
        if (CurrentRoom != from) visitedAltars.Clear();
    }

    // 허브는 언제나 광장 중앙에서 살아나므로 기억하지 않는다.
    public void VisitAltar(DimensionAltar altar)
    {
        if (altar.Room == CurrentRoom && CurrentRoom != hub && !visitedAltars.Contains(altar)) visitedAltars.Add(altar);
    }

    // 낙하: 마지막으로 서 있던 곳(from)에서 가장 가까운 밟아 본 제단 또는 현재 체크포인트. 2D에서는 화면상 거리로 잰다.
    public void ChooseFallRespawn(PlayerController player, Vector3 from)
    {
        fallRespawn = null;
        float nearest = Distance(CurrentCheckpoint.transform.position);
        foreach (DimensionAltar altar in visitedAltars)
        {
            float distance = Distance(altar.RespawnPosition);
            if (distance >= nearest || !player.FitsIn2D(altar.RespawnPosition)) continue;
            nearest = distance;
            fallRespawn = altar.RespawnPosition;
        }

        float Distance(Vector3 to)
        {
            Vector3 offset = to - from;
            if (player.Mode == Dimension.Mode2D) offset.z = 0f;
            return offset.magnitude;
        }
    }

    // 룸 다시 시작: 퍼즐이 처음으로 돌아가므로 잠긴 문 너머 제단을 잊는다.
    public void ForgetAltars()
    {
        fallRespawn = null;
        visitedAltars.Clear();
    }

    public bool IsInCheckpointSafeZone(Bounds bounds)
    {
        foreach (Checkpoint checkpoint in checkpoints)
            if (checkpoint.OverlapsSafeZone(bounds)) return true;
        return false;
    }

    public void OnReset(ResetScope scope)
    {
        // 체크포인트는 GameRoot가 리셋 전에 정한다(플레이어 OnReset이 읽으므로 순서에 기대지 않는다).
        if (scope == ResetScope.Full) StartStage();
    }
}
