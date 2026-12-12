using System;
using UnityEngine;

// 튜토리얼 안내 구역 (Interaction 트리거). 플레이어가 안에 있는 동안 TutorialHintPanel이 키 아이콘과 문구를 띄운다.
public class TutorialHint : MonoBehaviour
{
    [Serializable]
    public struct Line
    {
        [Tooltip("키 아이콘 (Art/Kenney/InputPrompts)")]
        [SerializeField] private Sprite[] keys;
        [SerializeField] private string label;

        public Sprite[] Keys => keys;
        public string Label => label;
    }

    [SerializeField] private Line[] lines;

    public Line[] Lines => lines;
}
