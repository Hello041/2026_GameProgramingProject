using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState
{
    Ready,
    Playing,
    Result,
    FinalResult,
    Paused
}

// 다른 오브젝트가 OnEnable에서 등록하기 전에 Instance가 준비되어 있어야 한다.
[DefaultExecutionOrder(-100)]
public class GameRoot : MonoBehaviour
{
    public static GameRoot Instance { get; private set; }

    [SerializeField] private RunStats runStats;
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("룸 출구로 넘어갈 때 밀어 넣을 카메라")]
    [SerializeField] private CameraController cameraController;
    [Tooltip("룸 출구로 넘어간 뒤 걸어 들어오게 할 플레이어")]
    [SerializeField] private PlayerController player;
    [Tooltip("룸 다시 시작 (R, Hold 0.5초)")]
    [SerializeField] private InputActionReference roomResetAction;
    [Tooltip("일시정지 (ESC)")]
    [SerializeField] private InputActionReference pauseAction;
    [Tooltip("스테이지 결과를 보여 준 뒤 허브로 자동 이동하기까지 시간 (초)")]
    [SerializeField] private float resultShowTime = 2f;
    [Tooltip("허브 입구를 고른 뒤 들어가기까지 멈춰 연출을 보여 주는 시간 (초)")]
    [SerializeField] private float stageEnterDelay = 0.6f;
    [Tooltip("스테이지에 들어갈 때 화면을 덮고 배너를 띄우는 연출")]
    [SerializeField] private StageIntro stageIntro;
    [SerializeField] private AudioSource sfx;
    [Tooltip("룸 출구로 넘어갈 때")]
    [SerializeField] private AudioClip travelClip;
    [Tooltip("출구 포탈에 닿아 스테이지를 깼을 때")]
    [SerializeField] private AudioClip clearClip;

    public float ResultShowTime => resultShowTime;

    public RunStats Stats => runStats;
    public GameState State { get; private set; } = GameState.Ready;
    public event Action<GameState> OnStateChanged;

    private readonly List<IResettable> resettables = new();
    private Coroutine resetRoutine;
    private bool roomResetPressAccepted;

    private void Awake()
    {
        if (Instance != null)
        {
            Debug.LogError("GameRoot가 씬에 두 개 이상 있습니다.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (runStats == null || dimensionMode == null || cameraController == null || player == null || roomResetAction == null || pauseAction == null || sfx == null || travelClip == null || clearClip == null || stageIntro == null)
            Debug.LogError("GameRoot: 인스펙터 참조가 비어 있습니다.", this);
    }

    private void OnEnable()
    {
        roomResetAction.action.Enable();
        pauseAction.action.Enable();
    }

    private void Update()
    {
        // 막혀 있는 동안 누르기 시작한 R은 떼고 다시 눌러야 한다.
        if (roomResetAction.action.WasPressedThisFrame())
            roomResetPressAccepted = State == GameState.Playing && !dimensionMode.IsTransitioning && !player.IsWalking && !player.IsHeld;
        if (roomResetAction.action.WasPerformedThisFrame() && CanRoomReset) RespawnToCheckpoint(true);

        if (pauseAction.action.WasPressedThisFrame())
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else ResumeGame();
        }
    }

    // R 길게 누르기를 받는 상태. 게이지 표시도 이 값을 쓴다.
    public bool CanRoomReset =>
        roomResetPressAccepted && State == GameState.Playing && !dimensionMode.IsTransitioning && !player.IsWalking && !player.IsHeld;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Register(IResettable resettable)
    {
        if (!resettables.Contains(resettable)) resettables.Add(resettable);
    }

    public void Unregister(IResettable resettable)
    {
        resettables.Remove(resettable);
    }

    public void StartGame()
    {
        if (State != GameState.Ready) return;
        FullReset();
        SetState(GameState.Playing);
    }

    // 타이틀 [새로 하기] (확인 창 [예]): 진행·기록을 지우고 튜토리얼부터 시작한다.
    public void NewGame()
    {
        if (State != GameState.Ready) return;
        runStats.ClearProgress();
        StartGame();
    }

    // 타이틀 [튜토리얼]: 진행과 관계없이 튜토리얼 첫 룸에서 시작한다. 진행 저장은 그대로(다시 깨도 안 바뀜).
    public void StartTutorial()
    {
        if (State != GameState.Ready) return;
        FullReset(true);
        SetState(GameState.Playing);
    }

    // 스테이지 마지막 포탈. 클리어를 저장하고 결과를 잠깐 보여 준 뒤 허브로 간다. 최종 스테이지는 버튼으로 넘어간다.
    public void ClearGame()
    {
        if (State != GameState.Playing) return;
        int section = runStats.CurrentRoom.Section;
        runStats.ClearSection(section);
        sfx.PlayOneShot(clearClip);
        if (section == runStats.FinalSection)
        {
            SetState(GameState.FinalResult);
            return;
        }
        SetState(GameState.Result);
        StartCoroutine(ReturnToHubAfterResult());
    }

    private IEnumerator ReturnToHubAfterResult()
    {
        yield return new WaitForSeconds(resultShowTime);
        ReturnToHub();
    }

    // 결과 화면 → 허브 중앙에 2D로 선다. 허브·스테이지 퍼즐은 그대로 (최종 결과의 [계속] 버튼, 스테이지 안 일시정지 [허브로]도 쓴다).
    // 일시정지에서 오면 그 스테이지 기록은 저장하지 않고 버린다(다시 들어가면 스테이지 리셋·타이머 0).
    public void ReturnToHub()
    {
        bool fromPause = State == GameState.Paused && runStats.CurrentRoom.IsStage;
        if (!fromPause && State != GameState.Result && State != GameState.FinalResult) return;
        runStats.PassCheckpoint(runStats.HubCenter);
        ResetAll(ResetScope.Respawn);
        SetState(GameState.Playing);
    }

    // 타이틀 [종료]. 진행은 스테이지를 깰 때 이미 저장된다.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void RestartGame()
    {
        FullReset();
        SetState(GameState.Playing);
    }

    // 일시정지 메뉴 [계속하기]
    public void ResumeGame()
    {
        if (State == GameState.Paused) SetState(GameState.Playing);
    }

    // 일시정지 메뉴 [룸 다시 시작]. 길게 누르기 없이 바로 실행하고, 전환 연출 중이면 연출을 끊는다.
    public void RestartRoom()
    {
        if (State != GameState.Paused) return;
        SetState(GameState.Playing);
        RespawnToCheckpoint(true);
    }

    public void ReturnToTitle()
    {
        FullReset();
        SetState(GameState.Ready);
    }

    // 시작 위치를 진행 저장으로 정한 뒤 전부 초기화한다.
    private void FullReset(bool tutorial = false)
    {
        runStats.MoveToStart(tutorial);
        ResetAll(ResetScope.Full);
    }

    // 낙하 횟수는 판정하는 순간에 올린다.
    public void HandleFall()
    {
        runStats.AddFall();
        runStats.ChooseFallRespawn(player, player.LastGroundPosition);
        RespawnToCheckpoint(false);
    }

    private void RespawnToCheckpoint(bool resetRoomObjects)
    {
        if (resetRoomObjects) runStats.ForgetAltars();
        ResetScope scope = resetRoomObjects ? ResetScope.Room : ResetScope.Respawn;
        if (dimensionMode.Current == Dimension.Mode3D && !dimensionMode.IsTransitioning)
            resetRoutine = StartCoroutine(ResetUnderCover(scope));
        else
            ResetAll(scope);
    }

    // 3D에서는 격자가 화면을 다 덮은 순간에 리셋해, 순간이동과 시점 변화가 보이지 않게 한다.
    private IEnumerator ResetUnderCover(ResetScope scope)
    {
        dimensionMode.StartResetCover();
        yield return new WaitForSeconds(dimensionMode.ResetCoverTime);
        resetRoutine = null;
        ResetAll(scope);
        dimensionMode.StartResetRelease();
    }

    // 룸 출구에 닿음(2D 화면 밖). 낙하 리스폰과 같은 리셋으로 2D·도착 룸에 옮기고(퍼즐 유지),
    // 카메라가 넘어온 쪽에서 먼저 밀려 들어온 뒤 플레이어가 화면 밖에서 도착 체크포인트까지 뒤따라 걷는다.
    // 허브 입구 E: 그 자리에 멈춰 고른 연출(소리·빛·깃발)을 보여 주고, 화면을 덮은 사이 스테이지 첫 체크포인트에 바로 세운 뒤
    // 밝히며 "Stage N" 배너를 띄운다. 룸 출구와 달리 걸어 들어오지 않는다.
    public void EnterStage(RoomExit exit)
    {
        if (State != GameState.Playing || dimensionMode.IsTransitioning || player.IsWalking || player.IsHeld) return;
        StartCoroutine(EnterStageRoutine(exit));
    }

    private IEnumerator EnterStageRoutine(RoomExit exit)
    {
        // 제자리 고정·입력 차단. 스테이지 리셋(OnReset)에서 풀린다. 일시정지 중에는 시간이 멈춰 같이 기다린다.
        player.Hold();
        exit.PlaySelected(stageEnterDelay);
        yield return new WaitForSeconds(stageEnterDelay);
        yield return stageIntro.FadeOut();
        if (State != GameState.Playing) yield break; // 덮는 중에 메인으로 나감 (다음 시작의 전체 리셋이 고정을 푼다)

        Checkpoint arrival = exit.Arrival;
        runStats.PassCheckpoint(arrival);
        ResetAll(ResetScope.Stage);
        runStats.StartStage();
        stageIntro.Play(arrival.Room.Section - 1);
    }

    public void TravelThrough(RoomExit exit)
    {
        if (State != GameState.Playing || dimensionMode.IsTransitioning || player.IsWalking) return;
        Checkpoint arrival = exit.Arrival;
        Room room = arrival.Room;
        // 출구 바닥 위로 뛰어 있던 높이. 리셋으로 옮겨지기 전에 잰다.
        Vector3 exitPos = player.Position;
        float jumpHeight = Mathf.Max(0f, exitPos.y - player.StandingY(exitPos));
        // 구간이 바뀔 때: 튜토리얼을 나가면 클리어 저장, 스테이지에 들어가면 그 스테이지 퍼즐·타이머 초기화.
        Room fromRoom = runStats.CurrentRoom;
        bool enteringStage = room.IsStage && room.Section != fromRoom.Section;
        if (fromRoom.Section == 1 && room.Section != 1) runStats.ClearSection(1);
        runStats.PassCheckpoint(arrival);
        sfx.PlayOneShot(travelClip);
        ResetAll(enteringStage ? ResetScope.Stage : ResetScope.Respawn);
        if (enteringStage) runStats.StartStage();
        cameraController.SlideIn(exit.Direction);
        if (!room.HasCameraBounds) return;

        // 넘어온 쪽 카메라 경계 바로 밖(2D 화면 밖)에서 출발한다. 걷는 길이는 체크포인트 위치로 정한다.
        // 출구·입구 바닥 높이가 달라도 도착 룸 바닥 기준으로, 출구에서 뛰어 있던 높이만큼만 더해 걸어 들어온다.
        Vector3 to = arrival.transform.position;
        to.y = player.StandingY(to) + jumpHeight;
        Bounds bounds = room.CameraBounds;
        float edge = exit.Direction > 0f ? bounds.min.x : bounds.max.x;
        Vector3 from = new(edge - exit.Direction * player.BodyRadius, to.y, to.z);
        // 카메라가 다 밀려 들어온 뒤에 걷기 시작해, 카메라가 먼저 가고 플레이어가 뒤따르게 한다.
        player.PlaceAndWalk(from, to, cameraController.SlideTime);
    }

    // 퍼즐 오브젝트의 OnReset이 묻는다: Respawn은 그대로, Room은 현재 룸 소속만, Stage는 현재 구간 전체, Full은 전부.
    public bool ShouldResetPuzzle(Room room, ResetScope scope) =>
        scope == ResetScope.Full
        || (scope == ResetScope.Room && room == runStats.CurrentRoom)
        || (scope == ResetScope.Stage && room.Section == runStats.CurrentRoom.Section);

    private void ResetAll(ResetScope scope)
    {
        // 덮는 연출 중에 전체 재시작이 들어오면 예약된 리셋을 취소한다.
        if (resetRoutine != null) StopCoroutine(resetRoutine);
        resetRoutine = null;

        // 리셋 중 오브젝트가 꺼지며 등록 해제되어도 순회가 깨지지 않게 복사본으로 돈다.
        foreach (var resettable in resettables.ToArray())
            resettable.OnReset(scope);
    }

    private void SetState(GameState state)
    {
        State = state;
        Time.timeScale = state == GameState.Paused ? 0f : 1f;
        OnStateChanged?.Invoke(state);
    }
}
