using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameState
{
    Ready,
    Playing,
    Result
    // TODO(11주차): Paused
}

// 다른 오브젝트가 OnEnable에서 등록하기 전에 Instance가 준비되어 있어야 한다.
[DefaultExecutionOrder(-100)]
public class GameRoot : MonoBehaviour
{
    public static GameRoot Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Ready;
    public event Action<GameState> OnStateChanged;

    private readonly List<IResettable> resettables = new();

    private void Awake()
    {
        if (Instance != null)
        {
            Debug.LogError("GameRoot가 씬에 두 개 이상 있습니다.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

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

    public void ReturnToTitle()
    {
        ResetAll(ResetScope.Full);
        SetState(GameState.Ready);
    }

    private void ResetAll(ResetScope scope)
    {
        // 리셋 중 오브젝트가 꺼지며 등록 해제되어도 순회가 깨지지 않게 복사본으로 돈다.
        foreach (var resettable in resettables.ToArray())
            resettable.OnReset(scope);
    }

    private void SetState(GameState state)
    {
        State = state;
        OnStateChanged?.Invoke(state);
    }
}
