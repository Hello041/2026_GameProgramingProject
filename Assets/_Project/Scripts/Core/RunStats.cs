using UnityEngine;

public class RunStats : MonoBehaviour, IResettable
{
    public float ElapsedTime { get; private set; }
    public int DimensionSwitchCount { get; private set; }
    public int FallCount { get; private set; }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    private void Update()
    {
        if (GameRoot.Instance.State == GameState.Playing)
            ElapsedTime += Time.deltaTime;
    }

    // TODO(7주차): 차원 전환 완료 시 호출
    public void AddDimensionSwitch() => DimensionSwitchCount++;

    // TODO(6주차 이후): 낙하 리스폰 시 호출
    public void AddFall() => FallCount++;

    public void OnReset(ResetScope scope)
    {
        if (scope != ResetScope.Full) return;
        ElapsedTime = 0f;
        DimensionSwitchCount = 0;
        FallCount = 0;
    }
}
