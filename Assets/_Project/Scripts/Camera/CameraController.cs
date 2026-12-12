using System.Collections;
using UnityEngine;

// Cinemachine은 직교↔원근 전환을 지원하지 않아 직접 전환한다. 투영 행렬은 대입하지 않는다.
public class CameraController : MonoBehaviour, IResettable
{
    [SerializeField] private Camera cam;
    [SerializeField] private Transform target;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private DimensionTransitionConfig transition;
    [SerializeField] private CameraPreset preset2D;
    [SerializeField] private CameraPreset preset3D;
    [Tooltip("타이틀 화면 3D 시점(원근). 씬에서 이 오브젝트의 위치·회전으로 장면을 정한다")]
    [SerializeField] private Transform titleView;
    [Tooltip("타이틀 화면 2D 시점(직교). 타이틀은 2D·3D를 번갈아 보여 준다(TitleDimensionLoop)")]
    [SerializeField] private Transform titleView2D;

    private CameraPreset current;
    private Vector3 followPoint;
    private Vector3 followVelocity;
    // 따라가는 실제 위치. 2D에서는 화면에 이 값을 도트 격자 단위로 맞춰 둔다(지형 도트가 떨리지 않게).
    private Vector3 smoothPosition;
    private Coroutine transitionRoutine;
    private bool snapPending = true;
    // 룸 이동 슬라이드: 시작 오프셋과 경과 시간
    private Vector3 slideOffset;
    private float slideTime = float.PositiveInfinity;

    private void Awake()
    {
        if (cam == null || target == null || dimensionMode == null || transition == null
            || preset2D == null || preset3D == null || titleView == null || titleView2D == null)
            Debug.LogError("CameraController: 인스펙터 참조가 비어 있습니다.", this);

        current = preset2D;
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    private void LateUpdate()
    {
        // 타이틀 배경. 게임을 시작하면 전체 리셋(OnReset)이 플레이어 자리로 다시 붙인다.
        if (GameRoot.Instance.State == GameState.Ready)
        {
            if (transitionRoutine != null) return;
            current.ApplyLens(cam);
            Transform view = TitleView(current);
            // 타이틀 시점은 애니메이션으로 천천히 움직인다. 2D는 도트가 떨리지 않게 격자에 맞춘다.
            transform.SetPositionAndRotation(SnapToDots(view.position), view.rotation);
            return;
        }

        // 리셋 순서상 플레이어가 아직 옮겨지지 않았을 수 있어, 스냅은 다음 LateUpdate에서 한다.
        if (snapPending)
        {
            snapPending = false;
            followPoint = target.position;
            followVelocity = Vector3.zero;
            current.ApplyLens(cam);
            smoothPosition = TargetPosition(current) + SlideOffset();
            transform.SetPositionAndRotation(SnapToDots(smoothPosition), current.Rotation);
            return;
        }

        if (transitionRoutine != null) return;

        UpdateFollowPoint(current);
        if (slideTime < transition.RoomSlideTime)
        {
            slideTime += Time.deltaTime;
            smoothPosition = TargetPosition(current) + SlideOffset();
        }
        else
        {
            smoothPosition = Vector3.SmoothDamp(smoothPosition, TargetPosition(current),
                ref followVelocity, current.FollowSmoothTime);
        }
        transform.position = SnapToDots(smoothPosition);
    }

    // 2D 직교에서만: 도트 한 칸(화면 픽셀 PixelSize개)의 월드 크기 단위로 X·Y를 맞춘다.
    private Vector3 SnapToDots(Vector3 position)
    {
        if (!current.Orthographic) return position;
        float dot = current.OrthographicSize * 2f * current.PixelSize / cam.pixelHeight;
        return new Vector3(Mathf.Round(position.x / dot) * dot, Mathf.Round(position.y / dot) * dot, position.z);
    }

    // 룸 출구 순간이동 직후(리셋 뒤) 부른다. 넘어온 쪽으로 한 화면 떨어진 곳에서 시작해 제자리로 밀려 들어온다.
    public void SlideIn(float direction)
    {
        slideOffset = Vector3.left * (direction * preset2D.OrthographicSize * 2f * cam.aspect);
        slideTime = 0f;
    }

    public float SlideTime => transition.RoomSlideTime;

    private Vector3 SlideOffset() =>
        slideOffset * (1f - Mathf.SmoothStep(0f, 1f, slideTime / transition.RoomSlideTime));

    // 2D는 화면이 현재 룸 경계 밖을 비추지 않게 제한한다. 경계가 화면보다 작은 축은 경계 중앙에 고정. 3D는 제한 없음.
    private Vector3 TargetPosition(CameraPreset preset)
    {
        Vector3 position = preset.PositionFor(followPoint);
        Room room = GameRoot.Instance.Stats.CurrentRoom;
        if (preset != preset2D || !room.HasCameraBounds) return position;

        Bounds bounds = room.CameraBounds;
        float halfHeight = preset.OrthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        position.x = ClampAxis(position.x, bounds.min.x, bounds.max.x, halfWidth);
        position.y = ClampAxis(position.y, bounds.min.y, bounds.max.y, halfHeight);
        return position;
    }

    private static float ClampAxis(float value, float min, float max, float halfView) =>
        max - min <= halfView * 2f ? (min + max) * 0.5f : Mathf.Clamp(value, min + halfView, max - halfView);

    private void UpdateFollowPoint(CameraPreset preset)
    {
        Vector3 t = target.position;
        float dy = t.y - followPoint.y;
        float deadZone = preset.VerticalDeadZone;
        float y = Mathf.Abs(dy) > deadZone ? t.y - Mathf.Sign(dy) * deadZone : followPoint.y;
        followPoint = new Vector3(t.x, y, t.z);
    }

    private Transform TitleView(CameraPreset preset) => preset == preset2D ? titleView2D : titleView;

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(Transition(mode == Dimension.Mode2D ? preset2D : preset3D));
    }

    // blendStart 전과 blendEnd 후는 도트 격자 채우기·풀어내기 구간이라 카메라가 정지해 있다.
    private IEnumerator Transition(CameraPreset to)
    {
        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;
        bool projectionSwitched = false;
        float time = 0f;

        while (time < transition.Duration)
        {
            time += Time.deltaTime;
            UpdateFollowPoint(to);

            if (!projectionSwitched && time >= transition.ProjectionSwitch)
            {
                to.ApplyLens(cam);
                projectionSwitched = true;
            }

            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(transition.BlendStart, transition.BlendEnd, time));
            bool title = GameRoot.Instance.State == GameState.Ready;
            transform.SetPositionAndRotation(
                Vector3.Lerp(fromPosition, title ? TitleView(to).position : TargetPosition(to), k),
                Quaternion.Slerp(fromRotation, title ? TitleView(to).rotation : to.Rotation, k));
            yield return null;
        }

        current = to;
        smoothPosition = transform.position;
        followVelocity = Vector3.zero;
        transitionRoutine = null;
    }

    public void OnReset(ResetScope scope)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = null;
        current = preset2D;
        snapPending = true;
        slideTime = float.PositiveInfinity;
    }
}
