using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

// F1 = 즉시 클리어, F2 = 즉시 재시작, Tab = 제단 없이 현재 Z에서 차원 전환 (개발 빌드 전용)
public class DebugKeys : MonoBehaviour
{
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private Transform player;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.f1Key.wasPressedThisFrame) GameRoot.Instance.ClearGame();
        if (keyboard.f2Key.wasPressedThisFrame) GameRoot.Instance.RestartGame();

        // TODO(14주차): 삭제
        if (keyboard.tabKey.wasPressedThisFrame && GameRoot.Instance.State == GameState.Playing)
            dimensionMode.RequestSwitch(player.position.z);
    }
#endif
}
