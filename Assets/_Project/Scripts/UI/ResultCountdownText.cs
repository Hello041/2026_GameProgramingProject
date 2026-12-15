using TMPro;
using UnityEngine;

// 결과 화면 아래 "N초 후 허브로" 안내. 결과 패널이 켜질 때부터 GameRoot의 결과 표시 시간을 센다.
public class ResultCountdownText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [Tooltip("{0} 자리에 남은 초가 들어간다")]
    [SerializeField] private string format = "{0}초 후 광장으로 돌아갑니다";

    private float endTime;

    private void Awake()
    {
        if (text == null) Debug.LogError("ResultCountdownText: 참조가 비어 있습니다.", this);
    }

    private void OnEnable() => endTime = Time.time + GameRoot.Instance.ResultShowTime;

    private void Update()
    {
        text.text = string.Format(format, Mathf.Max(1, Mathf.CeilToInt(endTime - Time.time)));
    }
}
