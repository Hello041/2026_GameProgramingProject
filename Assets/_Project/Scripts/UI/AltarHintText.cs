using TMPro;
using UnityEngine;

// 조작 안내 문구: 제단 위에서는 전환 안내, 허브 입구에서는 들어가기 안내, 블록 옆에서는 잡기·밀기 안내. 3D→2D 전환이 겹침으로 막히면 잠시 경고 문구를 띄운다.
[DefaultExecutionOrder(100)]
public class AltarHintText : MonoBehaviour, IResettable
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text text;
    [Tooltip("문구 배경 말풍선 (text의 부모). 문구가 없으면 숨김")]
    [SerializeField] private CanvasGroup bubble;
    [SerializeField] private string switchHint = "<color=#B8DB8C>[E]</color> 차원 전환";
    [Tooltip("{0} = 스테이지 번호")]
    [SerializeField] private string enterHint = "스테이지 {0}\n<color=#B8DB8C>[E]</color> 들어가기";
    [Tooltip("{0} = 스테이지 번호, {1} = 먼저 깰 곳")]
    [SerializeField] private string lockedHint = "스테이지 {0} 잠김\n<color=#B8DB8C>{1}</color> 클리어 후 열립니다";
    [SerializeField] private string blockedHint = "공간이 막혀 있어 2D로 돌아갈 수 없습니다";
    [SerializeField] private string grabHint = "<color=#B8DB8C>[F]</color> 블록 잡기";
    [SerializeField] private string pushHint = "<color=#B8DB8C>[F]</color> 누른 채 방향키로 밀기";
    [Tooltip("막힘 안내를 보여 주는 시간 (초)")]
    [SerializeField] private float blockedHintDuration = 1.5f;
    [Tooltip("문구를 띄울 카메라 (Screen Space - Overlay 캔버스 기준)")]
    [SerializeField] private Camera viewCamera;
    [Tooltip("플레이어 중심에서 문구까지 높이 (m)")]
    [SerializeField] private float headOffset = 1.6f;

    [SerializeField] private AudioSource sfx;
    [SerializeField] private AudioClip blockedClip;

    private float blockedUntil = float.NegativeInfinity;

    private void Awake()
    {
        if (player == null || text == null || bubble == null || viewCamera == null || sfx == null || blockedClip == null) Debug.LogError("AltarHintText: 참조가 비어 있습니다.", this);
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

    private void HandleSwitchBlocked()
    {
        blockedUntil = Time.time + blockedHintDuration;
        sfx.PlayOneShot(blockedClip);
    }

    private void Update()
    {
        if (Time.time < blockedUntil) text.text = blockedHint;
        else if (player.CanUseAltar) text.text = switchHint;
        else if (player.CanEnter) text.text = string.Format(enterHint, player.Entrance.Destination.Section - 1);
        else if (player.IsGrabbing) text.text = pushHint;
        else if (player.CanGrab) text.text = grabHint;
        else if (player.LockedEntrance != null)
        {
            int stage = player.LockedEntrance.Destination.Section - 1;
            text.text = string.Format(lockedHint, stage, stage == 1 ? "튜토리얼" : "스테이지 " + (stage - 1));
        }
        else text.text = string.Empty;
        bubble.alpha = text.text.Length > 0 ? 1f : 0f;
    }

    // 카메라(CameraController.LateUpdate)가 움직인 뒤의 화면 위치로 맞춘다.
    private void LateUpdate()
    {
        bubble.transform.position = viewCamera.WorldToScreenPoint(player.transform.position + Vector3.up * headOffset);
    }

    public void OnReset(ResetScope scope) => blockedUntil = float.NegativeInfinity;
}
