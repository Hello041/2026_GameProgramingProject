using UnityEngine;
using UnityEngine.InputSystem;

// 3D에서 땅에 서 있으면 몸 둘레의 밀 수 있는 블록을 찾아 두고(HUD 안내), F를 누르고 있는 동안 잡는다.
// 밀기 판단과 이동은 블록이 한다. 호출 순서는 PlayerController가 정한다.
public class PlayerGrab : MonoBehaviour
{
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerBody playerBody;
    [Tooltip("블록 잡기 (F)")]
    [SerializeField] private InputActionReference grabAction;

    private PushableBlock grabbedBlock;
    private PushableBlock grabCandidate;
    private Vector3 grabDirection;
    private bool grabHeld;

    public bool IsGrabbing => grabbedBlock != null;
    public bool CanGrab => grabCandidate != null && !IsGrabbing;
    // 몸에서 잡은 블록 쪽 수평 방향
    public Vector3 GrabDirection => grabDirection;

    private void Awake()
    {
        if (config == null || player == null || playerBody == null || grabAction == null)
            Debug.LogError("PlayerGrab: 인스펙터 참조가 비어 있습니다.", this);
    }

    private void OnEnable() => grabAction.action.Enable();

    public void ReadInput(bool enabled) => grabHeld = enabled && grabAction.action.IsPressed();

    public void UpdateGrab()
    {
        bool canHold = player.Mode == Dimension.Mode3D && player.IsGrounded;
        grabCandidate = canHold && !IsGrabbing ? playerBody.FindBlock(player.GroundCollider) : null;

        if (!canHold || !grabHeld) ReleaseBlock();
        else if (!IsGrabbing && grabCandidate != null)
        {
            grabbedBlock = grabCandidate;
            grabDirection = grabCandidate.Grab(player);
            grabCandidate = null;
        }
    }

    // 고정·리셋 때: 잡은 블록을 놓고 후보와 입력을 비운다.
    public void Release()
    {
        ReleaseBlock();
        grabCandidate = null;
        grabHeld = false;
    }

    private void ReleaseBlock()
    {
        if (!IsGrabbing) return;
        grabbedBlock.Release(player);
        grabbedBlock = null;
    }

    // 입력이 잡은 면 쪽(블록 쪽)을 향하면 민다(밀기만, 당기기 없음). 돌려주는 값은 면 정면 위치로 끌어당기는 수평 속도로,
    // 대각선으로 밀어도 옆으로 미끄러져 떨어지지 않게 한다. 블록이 움직이는 동안에는 블록이 Carry로 이동량을 넘긴다.
    public Vector3 Pull(Vector3 moveDirection)
    {
        if (Vector3.Dot(moveDirection, grabDirection) > config.GrabPushMinDot) grabbedBlock.Push();

        Vector3 toPoint = grabbedBlock.GrabPoint(playerBody.Radius + config.GrabGap) - player.Position;
        return Vector3.ClampMagnitude(new Vector3(toPoint.x, 0f, toPoint.z) * config.GrabAlignRate, config.MoveSpeed);
    }
}
