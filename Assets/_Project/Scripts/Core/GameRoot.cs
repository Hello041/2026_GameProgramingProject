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
    Paused
}

// 다른 오브젝트가 OnEnable에서 등록하기 전에 Instance가 준비되어 있어야 한다.
[DefaultExecutionOrder(-100)]
public class GameRoot : MonoBehaviour
{
    public static GameRoot Instance { get; private set; }

    [SerializeField] private RunStats runStats;
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("룸 다시 시작 (R, Hold 0.5초)")]
    [SerializeField] private InputActionReference roomResetAction;
    [Tooltip("일시정지 (ESC)")]
    [SerializeField] private InputActionReference pauseAction;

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
        if (runStats == null || dimensionMode == null || roomResetAction == null || pauseAction == null)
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
            roomResetPressAccepted = State == GameState.Playing && !dimensionMode.IsTransitioning;
        if (roomResetAction.action.WasPerformedThisFrame() && CanRoomReset) RespawnToCheckpoint(true);

        if (pauseAction.action.WasPressedThisFrame())
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else ResumeGame();
        }
    }

    // R 길게 누르기를 받는 상태. 게이지 표시도 이 값을 쓴다.
    public bool CanRoomReset =>
        roomResetPressAccepted && State == GameState.Playing && !dimensionMode.IsTransitioning;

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
        SetState(GameState.Playing);
    }

    public void ClearGame()
    {
        if (State != GameState.Playing) return;
        SetState(GameState.Result);
    }

    public void RestartGame()
    {
        ResetAll(ResetScope.Full);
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
        ResetAll(ResetScope.Full);
        SetState(GameState.Ready);
    }

    // 낙하 횟수는 판정하는 순간에 올린다.
    public void HandleFall()
    {
        runStats.AddFall();
        RespawnToCheckpoint(false);
    }

    private void RespawnToCheckpoint(bool resetRoomObjects)
    {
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

    // 퍼즐 오브젝트의 OnReset이 묻는다: Respawn은 그대로, Room은 현재 룸 소속만, Full은 전부.
    public bool ShouldResetPuzzle(Room room, ResetScope scope) =>
        scope == ResetScope.Full || (scope == ResetScope.Room && room == runStats.CurrentRoom);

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
