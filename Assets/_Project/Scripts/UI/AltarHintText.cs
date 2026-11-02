using TMPro;
using UnityEngine;

// 제단 위에서는 전환 안내, 3D→2D 전환이 겹침으로 막히면 잠시 경고 문구를 띄운다.
public class AltarHintText : MonoBehaviour, IResettable
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text text;
    [SerializeField] private string switchHint = "[E] 차원 전환";
    [SerializeField] private string blockedHint = "공간이 막혀 있어 2D로 돌아갈 수 없습니다";
    [Tooltip("막힘 안내를 보여 주는 시간 (초)")]
    [SerializeField] private float blockedHintDuration = 1.5f;

    private float blockedUntil = float.NegativeInfinity;

    private void Awake()
    {
        if (player == null || text == null) Debug.LogError("AltarHintText: 참조가 비어 있습니다.", this);
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        player.SwitchBlocked += HandleSwitchBlocked;
    }

    private void OnDisable()
    {
        player.SwitchBlocked -= HandleSwitchBlocked;
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    // TODO(13주차): 막힘 경고음
    private void HandleSwitchBlocked() => blockedUntil = Time.time + blockedHintDuration;

    private void Update()
    {
        if (Time.time < blockedUntil) text.text = blockedHint;
        else text.text = player.CanUseAltar ? switchHint : string.Empty;
    }

    public void OnReset(ResetScope scope) => blockedUntil = float.NegativeInfinity;
}
