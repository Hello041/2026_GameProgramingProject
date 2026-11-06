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
    public bool IsSwitching { get; private set; }

    // 새 모드, 플레이어를 옮길 Z
    public event Action<Dimension, float> OnSwitchStarted;
    public event Action<Dimension> OnSwitchEnded;
    // 3D에서의 낙하·룸 다시 시작 연출. 전환 횟수에 들어가지 않도록 전환 이벤트와 나눈다.
    public event Action OnResetCoverStarted;
    public event Action OnResetReleaseStarted;

    public float ResetCoverTime => transition.BlendStart;

    private Coroutine switchRoutine;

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
        if (IsSwitching) return;
        switchRoutine = StartCoroutine(Switch(targetZ));
    }

    private IEnumerator Switch(float targetZ)
    {
        IsSwitching = true;
        Current = Current == Dimension.Mode2D ? Dimension.Mode3D : Dimension.Mode2D;
        OnSwitchStarted?.Invoke(Current, targetZ);

        yield return new WaitForSeconds(transition.Duration);

        IsSwitching = false;
        switchRoutine = null;
        OnSwitchEnded?.Invoke(Current);
    }

    public void StartResetCover()
    {
        IsSwitching = true;
        OnResetCoverStarted?.Invoke();
    }

    // 리셋 직후(모드는 이미 2D) 부른다. 화면을 덮은 뒤의 나머지 시간만큼 입력을 막는다.
    public void StartResetRelease()
    {
        IsSwitching = true;
        OnResetReleaseStarted?.Invoke();
        switchRoutine = StartCoroutine(EndResetRelease());
    }

    private IEnumerator EndResetRelease()
    {
        yield return new WaitForSeconds(transition.Duration - transition.BlendStart);
        IsSwitching = false;
        switchRoutine = null;
        OnSwitchEnded?.Invoke(Current);
    }

    // 이벤트를 보내지 않는다. 플레이어·카메라는 각자의 OnReset에서 2D로 돌아간다.
    public void OnReset(ResetScope scope)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = null;
        IsSwitching = false;
        Current = Dimension.Mode2D;
    }
}
