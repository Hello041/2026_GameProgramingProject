using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 플레이어가 튜토리얼 안내 구역 안에 있으면 그 구역의 줄을 보여 준다. 줄·아이콘 칸은 씬에 미리 놓아 두고 채우기만 한다.
public class TutorialHintPanel : MonoBehaviour
{
    [Serializable]
    private struct Row
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image[] keys;
        [SerializeField] private TMP_Text label;

        public GameObject Root => root;
        public Image[] Keys => keys;
        public TMP_Text Label => label;
    }

    [SerializeField] private PlayerController player;
    [Tooltip("켜고 끌 안내 상자")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Row[] rows;

    private TutorialHint shown;

    private void Awake()
    {
        if (player == null || panel == null || rows == null || rows.Length == 0) Debug.LogError("TutorialHintPanel: 참조가 비어 있습니다.", this);
        panel.SetActive(false);
    }

    private void Update()
    {
        TutorialHint hint = GameRoot.Instance.State == GameState.Playing ? player.Hint : null;
        if (hint == shown) return;
        shown = hint;
        panel.SetActive(hint != null);
        if (hint == null) return;

        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < hint.Lines.Length;
            rows[i].Root.SetActive(used);
            if (!used) continue;
            TutorialHint.Line line = hint.Lines[i];
            rows[i].Label.text = line.Label;
            for (int k = 0; k < rows[i].Keys.Length; k++)
            {
                bool hasKey = k < line.Keys.Length;
                rows[i].Keys[k].gameObject.SetActive(hasKey);
                if (hasKey) rows[i].Keys[k].sprite = line.Keys[k];
            }
        }
    }
}
