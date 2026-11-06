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
    private bool leftGround;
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
        leftGround = false;
        jumpStart = player.Position;
        jumpPeakY = jumpStart.y;
    }

    private void FixedUpdate()
    {
        if (!measuring) return;

        Vector3 p = player.Position;
        jumpPeakY = Mathf.Max(jumpPeakY, p.y);
        // 실행 순서에 따라 점프 직후 프레임에는 점프 전 접지 값이 남아 있으므로, 공중을 한 번 확인한 뒤에만 착지로 본다.
        bool landed = player.IsGrounded || player.IsClimbing;
        if (!landed) leftGround = true;
        else if (leftGround)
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
        RunStats stats = GameRoot.Instance.Stats;
        GUI.Label(new Rect(10f, 10f, 600f, 200f),
            $"모드 {player.Mode}   접지 {player.IsGrounded}   사다리 {player.IsClimbing}\n" +
            $"속도 ({v.x:0.00}, {v.y:0.00}, {v.z:0.00})\n" +
            $"마지막 점프  높이 {lastHeight:0.00} m   수평 {lastDistance:0.00} m\n" +
            $"코요테 {player.LastJumpUsedCoyote}   입력 버퍼 {player.LastJumpUsedBuffer}\n" +
            $"현재 룸 {stats.CurrentRoom.name}   낙하 높이 {stats.FallHeight:0.0}   낙하 {stats.FallCount}", style);
    }
#endif
}
