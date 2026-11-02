using UnityEngine;

public class RunStats : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;

    public float ElapsedTime { get; private set; }
    public int DimensionSwitchCount { get; private set; }
    public int FallCount { get; private set; }

    private void Awake()
    {
        if (dimensionMode == null) Debug.LogError("RunStats: DimensionMode가 비어 있습니다.", this);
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
