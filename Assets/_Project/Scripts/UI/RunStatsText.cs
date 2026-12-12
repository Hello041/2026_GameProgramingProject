using TMPro;
using UnityEngine;

// 텍스트 하나에 기록 하나를 표시한다. 결과 화면 시간·횟수, 최종 결과의 스테이지별 최고 기록·총합에 각각 붙인다.
public class RunStatsText : MonoBehaviour
{
    private enum Stat { ElapsedTime, DimensionSwitchCount, FallCount, BestTime, TotalBestTime }

    [SerializeField] private RunStats runStats;
    [SerializeField] private TMP_Text text;
    [SerializeField] private Stat stat;
    [Tooltip("BestTime일 때 구간 (Room.section: 2 S1, 3 S2, 4 S3)")]
    [SerializeField] private int section = 2;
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
                return FormatTime(runStats.ElapsedTime);
            case Stat.BestTime:
                float best = RunStats.BestTime(section);
                return best > 0f ? FormatTime(best) : "--:--.--";
            case Stat.TotalBestTime:
                return FormatTime(runStats.TotalBestTime);
            case Stat.DimensionSwitchCount:
                return runStats.DimensionSwitchCount.ToString();
            default:
                return runStats.FallCount.ToString();
        }
    }

    private static string FormatTime(float t) => $"{(int)(t / 60f):00}:{t % 60f:00.00}";
}
