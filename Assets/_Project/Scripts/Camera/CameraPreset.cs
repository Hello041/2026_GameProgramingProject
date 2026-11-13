using UnityEngine;

[CreateAssetMenu(menuName = "Game/Camera Preset")]
public class CameraPreset : ScriptableObject
{
    [Header("렌즈")]
    [SerializeField] private bool orthographic = true;
    [SerializeField] private float orthographicSize = 6f;
    [SerializeField] private float fieldOfView = 35f;

    [Header("배치")]
    [SerializeField] private Vector3 rotation;
    [Tooltip("추적점에서 카메라 뒤쪽(-forward)으로 떨어진 거리")]
    [SerializeField] private float distance = 20f;
    [Tooltip("추적 대상 기준 오프셋. 2D는 (0, 1, 0)")]
    [SerializeField] private Vector3 offset = new(0f, 1f, 0f);

    [Header("도트 스타일")]
    [Tooltip("평상시 픽셀 크기(px). 2D 6, 3D 1(픽셀화 없음)")]
    [SerializeField] private float pixelSize = 6f;

    [Header("추적")]
    [SerializeField] private float followSmoothTime = 0.15f;
    [Tooltip("추적 높이에서 이 범위 안의 세로 움직임은 따라가지 않는다. 0이면 데드존 없음")]
    [SerializeField] private float verticalDeadZone;

    public bool Orthographic => orthographic;
    public float OrthographicSize => orthographicSize;
    public float PixelSize => pixelSize;
    public float FollowSmoothTime => followSmoothTime;
    public float VerticalDeadZone => verticalDeadZone;
    public Quaternion Rotation => Quaternion.Euler(rotation);

    public Vector3 PositionFor(Vector3 followPoint) =>
        followPoint + offset - Rotation * Vector3.forward * distance;

    public void ApplyLens(Camera cam)
    {
        cam.orthographic = orthographic;
        cam.orthographicSize = orthographicSize;
        cam.fieldOfView = fieldOfView;
    }
}
