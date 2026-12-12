using UnityEngine;

public class StatePanelSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject readyPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject finalResultPanel;
    [SerializeField] private GameObject pausePanel;
    [Tooltip("일시정지 [허브로] 버튼: 스테이지 안에서만 보임")]
    [SerializeField] private GameObject pauseHubButton;
    [Tooltip("타이틀 [게임 시작] 버튼: 저장된 진행이 없을 때만 보임")]
    [SerializeField] private GameObject startButton;
    [Tooltip("타이틀 [이어하기]·[새로 하기]·[튜토리얼] 묶음: 튜토리얼을 깬 뒤에만 보임")]
    [SerializeField] private GameObject savedGameButtons;

    private void Awake()
    {
        if (readyPanel == null || hudPanel == null || resultPanel == null || finalResultPanel == null || pausePanel == null || pauseHubButton == null || startButton == null || savedGameButtons == null)
            Debug.LogError("StatePanelSwitcher: 패널 참조가 비어 있습니다.", this);
    }

    private void OnEnable()
    {
        GameRoot.Instance.OnStateChanged += Apply;
        Apply(GameRoot.Instance.State);
    }

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.OnStateChanged -= Apply;
    }

    private void Apply(GameState state)
    {
        readyPanel.SetActive(state == GameState.Ready);
        hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
        resultPanel.SetActive(state == GameState.Result);
        finalResultPanel.SetActive(state == GameState.FinalResult);
        pausePanel.SetActive(state == GameState.Paused);
        if (state == GameState.Ready)
        {
            bool saved = RunStats.ClearedSections >= 1;
            startButton.SetActive(!saved);
            savedGameButtons.SetActive(saved);
        }
        if (state == GameState.Paused) pauseHubButton.SetActive(GameRoot.Instance.Stats.CurrentRoom.IsStage);
    }
}
