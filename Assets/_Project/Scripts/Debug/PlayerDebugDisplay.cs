using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

// 왼쪽 위 수치 표시 (F3로 켜고 끔). 점프 실측 높이·수평 거리로 이동 수치를 조정한다.
public class PlayerDebugDisplay : MonoBehaviour
{
    [SerializeField] private PlayerController player;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool visible = true;
    private bool measuring;
    private float jumpTime;
    private Vector3 jumpStart;
    private float jumpPeakY;
    private float lastHeight;
    private float lastDistance;
    private GUIStyle style;

    private void OnEnable() => player.Jumped += HandleJumped;
    private void OnDisable() => player.Jumped -= HandleJumped;

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) visible = !visible;
    }

    private void HandleJumped()
    {
        measuring = true;
        jumpTime = Time.time;
        jumpStart = player.Position;
        jumpPeakY = jumpStart.y;
    }

    private void FixedUpdate()
    {
        if (!measuring) return;

        Vector3 p = player.Position;
        jumpPeakY = Mathf.Max(jumpPeakY, p.y);
        if (Time.time > jumpTime && (player.IsGrounded || player.IsClimbing))
        {
            measuring = false;
            lastHeight = jumpPeakY - jumpStart.y;
            lastDistance = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(jumpStart.x, 0f, jumpStart.z));
        }
    }

    private void OnGUI()
    {
        if (!visible) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 18 };

        Vector3 v = player.Velocity;
        GUI.Label(new Rect(10f, 10f, 600f, 200f),
            $"모드 {player.Mode}   접지 {player.IsGrounded}   사다리 {player.IsClimbing}\n" +
            $"속도 ({v.x:0.00}, {v.y:0.00}, {v.z:0.00})\n" +
            $"마지막 점프  높이 {lastHeight:0.00} m   수평 {lastDistance:0.00} m\n" +
            $"코요테 {player.LastJumpUsedCoyote}   입력 버퍼 {player.LastJumpUsedBuffer}", style);
    }
#endif
}
