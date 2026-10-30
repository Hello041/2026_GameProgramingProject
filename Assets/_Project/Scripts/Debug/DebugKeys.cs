using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

// F1 = 즉시 클리어, F2 = 즉시 재시작 (개발 빌드 전용)
public class DebugKeys : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.f1Key.wasPressedThisFrame) GameRoot.Instance.ClearGame();
        if (keyboard.f2Key.wasPressedThisFrame) GameRoot.Instance.RestartGame();
    }
#endif
}
