using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

// F1 = 즉시 클리어, F2 = 즉시 재시작, F4 = 진행·기록 초기화(다음 [게임 시작]부터 튜토리얼), F5 = 허브 입구 전부 열기(깬 단계 = 마지막 스테이지 직전), Tab = 제단 없이 현재 Z에서 차원 전환, 3D→2D는 겹침 검사 (개발 빌드 전용)
public class DebugKeys : MonoBehaviour
{
    [SerializeField] private PlayerController player;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.f1Key.wasPressedThisFrame) GameRoot.Instance.ClearGame();
        if (keyboard.f2Key.wasPressedThisFrame) GameRoot.Instance.RestartGame();
        if (keyboard.f4Key.wasPressedThisFrame)
        {
            GameRoot.Instance.Stats.ClearProgress();
            Debug.Log("DebugKeys: 진행·기록 초기화");
        }
        if (keyboard.f5Key.wasPressedThisFrame)
        {
            PlayerPrefs.SetInt("ClearedStages", Mathf.Max(RunStats.ClearedSections, GameRoot.Instance.Stats.FinalSection - 1));
            Debug.Log("DebugKeys: 허브 입구 전부 열기");
        }

        // TODO(14주차): 삭제
        if (keyboard.tabKey.wasPressedThisFrame && GameRoot.Instance.State == GameState.Playing)
            player.RequestSwitch(player.Position.z);
    }
#endif
}
