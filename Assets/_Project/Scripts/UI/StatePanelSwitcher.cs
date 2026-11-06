using UnityEngine;

public class StatePanelSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject readyPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject pausePanel;

    private void Awake()
    {
        if (readyPanel == null || hudPanel == null || resultPanel == null || pausePanel == null)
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
        pausePanel.SetActive(state == GameState.Paused);
    }
}
