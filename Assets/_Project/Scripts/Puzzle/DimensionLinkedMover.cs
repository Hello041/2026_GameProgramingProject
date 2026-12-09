using UnityEngine;

// 같은 오브젝트의 TriggeredMover(스위치에 연결하지 않음)를 지금 차원에 맞춰 움직인다: 2D = A, 3D = B.
// 토글이 아니라 목표라 전환을 빠르게 반복해도 어긋나지 않는다.
public class DimensionLinkedMover : MonoBehaviour, IResettable
{
    [SerializeField] private TriggeredMover mover;
    [SerializeField] private DimensionMode dimensionMode;

    private void Awake()
    {
        if (mover == null || dimensionMode == null) Debug.LogError("DimensionLinkedMover: 인스펙터 참조가 비어 있습니다.", this);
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

    // 전환 시작에 목표를 받아, 격자가 풀린 뒤에도 움직이는 모습이 보인다.
    private void HandleSwitchStarted(Dimension mode, float targetZ) => mover.MoveTo(mode == Dimension.Mode3D);

    // 모든 리셋은 2D로 돌아오므로(낙하 리스폰 포함) 퍼즐 리셋 범위와 관계없이 A로 옮긴다.
    public void OnReset(ResetScope scope) => mover.SnapToA();
}
