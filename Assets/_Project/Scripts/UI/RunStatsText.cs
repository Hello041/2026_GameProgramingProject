using TMPro;
using UnityEngine;

// 텍스트 하나에 기록 하나를 표시한다. HUD 시간, 결과 화면 시간·횟수에 각각 붙인다.
public class RunStatsText : MonoBehaviour
{
    private enum Stat { ElapsedTime, DimensionSwitchCount, FallCount }

    [SerializeField] private RunStats runStats;
    [SerializeField] private TMP_Text text;
    [SerializeField] private Stat stat;
    [Tooltip("{0} 자리에 값이 들어간다. 예: \"전환 횟수  {0}\"")]
    [SerializeField] private string format = "{0}";

    private void Awake()
    {
        if (runStats == null || text == null)
            Debug.LogError("RunStatsText: 참조가 비어 있습니다.", this);
    }

    private void Update()
    {
        text.text = string.Format(format, GetValue());
    }

    private string GetValue()
    {
        switch (stat)
        {
            case Stat.ElapsedTime:
                float t = runStats.ElapsedTime;
                return $"{(int)(t / 60f):00}:{t % 60f:00.00}";
            case Stat.DimensionSwitchCount:
                return runStats.DimensionSwitchCount.ToString();
            default:
                return runStats.FallCount.ToString();
        }
    }
}
