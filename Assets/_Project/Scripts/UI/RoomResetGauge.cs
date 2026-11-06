using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// R을 누르고 있는 동안 원형 게이지(Image Type Filled, Radial)를 Hold 진행도만큼 채운다.
public class RoomResetGauge : MonoBehaviour
{
    [SerializeField] private InputActionReference roomResetAction;
    [SerializeField] private Image gauge;

    private void Awake()
    {
        if (roomResetAction == null || gauge == null) Debug.LogError("RoomResetGauge: 참조가 비어 있습니다.", this);
    }

    private void Update()
    {
        InputAction action = roomResetAction.action;
        // Hold가 다 차면 Performed로 넘어가므로, 뗄 때까지 계속 누르고 있어도 게이지가 남지 않는다.
        bool holding = action.phase == InputActionPhase.Started && GameRoot.Instance.CanRoomReset;
        gauge.enabled = holding;
        if (holding) gauge.fillAmount = action.GetTimeoutCompletionPercentage();
    }
}
