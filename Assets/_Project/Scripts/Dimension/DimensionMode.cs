using System;
using System.Collections;
using UnityEngine;

public enum Dimension
{
    Mode2D,
    Mode3D
}

public class DimensionMode : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionTransitionConfig transition;

    public Dimension Current { get; private set; } = Dimension.Mode2D;
    public bool IsTransitioning { get; private set; }

    // 새 모드, 플레이어를 옮길 Z
    public event Action<Dimension, float> OnSwitchStarted;
    public event Action<Dimension> OnTransitionEnded;
    // 3D에서의 낙하·룸 다시 시작 연출. 전환 횟수에 들어가지 않도록 전환 이벤트와 나눈다.
    public event Action OnResetCoverStarted;
    public event Action OnResetReleaseStarted;

    public float ResetCoverTime => transition.BlendStart;
    // 덮기·풀기 파동 방향. 0 = 플레이어 중심(리셋), ±1 = 화면 ±X 끝부터 쓸기(룸 이동)
    public float CoverDirection { get; private set; }

    private Coroutine transitionRoutine;

    private void Awake()
    {
        if (transition == null) Debug.LogError("DimensionMode: 전환 설정이 비어 있습니다.", this);
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    public void RequestSwitch(float targetZ)
    {
        if (IsTransitioning) return;
        transitionRoutine = StartCoroutine(Switch(targetZ));
    }

    private IEnumerator Switch(float targetZ)
    {
        IsTransitioning = true;
        Current = Current == Dimension.Mode2D ? Dimension.Mode3D : Dimension.Mode2D;
        OnSwitchStarted?.Invoke(Current, targetZ);

        yield return new WaitForSeconds(transition.Duration);

        IsTransitioning = false;
        transitionRoutine = null;
        OnTransitionEnded?.Invoke(Current);
    }

    public void StartResetCover(float direction = 0f)
    {
        IsTransitioning = true;
        CoverDirection = direction;
        OnResetCoverStarted?.Invoke();
    }

    // 리셋 직후(모드는 이미 2D) 부른다. 화면을 덮은 뒤의 나머지 시간만큼 입력을 막는다.
    public void StartResetRelease(float direction = 0f)
    {
        IsTransitioning = true;
        CoverDirection = direction;
        OnResetReleaseStarted?.Invoke();
        transitionRoutine = StartCoroutine(EndResetRelease());
    }

    private IEnumerator EndResetRelease()
    {
        yield return new WaitForSeconds(transition.Duration - transition.BlendStart);
        IsTransitioning = false;
        transitionRoutine = null;
        OnTransitionEnded?.Invoke(Current);
    }

    // 이벤트를 보내지 않는다. 플레이어·카메라는 각자의 OnReset에서 2D로 돌아간다.
    public void OnReset(ResetScope scope)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = null;
        IsTransitioning = false;
        Current = Dimension.Mode2D;
    }
}
