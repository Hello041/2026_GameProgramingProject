using UnityEngine;

// 타이틀 화면에서 일정 시간마다 2D ↔ 3D를 실제 전환 연출로 바꿔 게임 규칙을 보여 준다.
// 게임을 시작하면 전체 리셋이 차원·카메라·플레이어를 2D로 되돌린다.
public class TitleDimensionLoop : MonoBehaviour
{
    [SerializeField] private DimensionMode dimensionMode;
    [Tooltip("2D·3D 각각을 보여 주는 시간 (초)")]
    [SerializeField] private float holdTime = 5f;

    private float timer;

    private void Awake()
    {
        if (dimensionMode == null) Debug.LogError("TitleDimensionLoop: DimensionMode가 비어 있습니다.", this);
    }

    private void Update()
    {
        if (GameRoot.Instance.State != GameState.Ready || dimensionMode.IsTransitioning)
        {
            timer = 0f;
            return;
        }
        timer += Time.deltaTime;
        if (timer < holdTime) return;
        timer = 0f;
        dimensionMode.RequestSwitch(0f);
    }
}
