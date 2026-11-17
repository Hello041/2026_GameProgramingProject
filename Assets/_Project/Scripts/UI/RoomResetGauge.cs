using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// R을 누르고 있는 동안 원형 게이지(Image Type Filled, Radial)를 Hold 진행도만큼 채운다.
// 카메라가 룸 경계에서 멈추면 플레이어가 화면 중앙에 있지 않으므로 플레이어 위치를 따라간다(Screen Space Overlay 캔버스 기준).
public class RoomResetGauge : MonoBehaviour
{
    [SerializeField] private InputActionReference roomResetAction;
    [SerializeField] private Image gauge;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private Transform target;
    [Tooltip("게이지를 띄울 위치: 플레이어 위치에서 이만큼 (월드 m)")]
    [SerializeField] private Vector3 worldOffset = new(0f, 1f, 0f);

    private void Awake()
    {
        if (roomResetAction == null || gauge == null || viewCamera == null || target == null)
            Debug.LogError("RoomResetGauge: 참조가 비어 있습니다.", this);
    }

    private void Update()
    {
        InputAction action = roomResetAction.action;
        // Hold가 다 차면 Performed로 넘어가므로, 뗄 때까지 계속 누르고 있어도 게이지가 남지 않는다.
        bool holding = action.phase == InputActionPhase.Started && GameRoot.Instance.CanRoomReset;
        gauge.enabled = holding;
        if (!holding) return;
        gauge.fillAmount = action.GetTimeoutCompletionPercentage();
        gauge.rectTransform.position = viewCamera.WorldToScreenPoint(target.position + worldOffset);
    }
}
