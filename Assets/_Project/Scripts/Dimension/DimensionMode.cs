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

    // 이벤트를 보내지 않는다. 플레이어·카메라는 각자의 OnReset에서 2D로 돌아간다.
    public void OnReset(ResetScope scope)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = null;
        IsSwitching = false;
        Current = Dimension.Mode2D;
    }
}
