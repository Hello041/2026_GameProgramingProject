using UnityEngine;

// Room의 자식. 렌더러 없는 Interaction 레이어 트리거이고, 오브젝트 위치가 곧 리스폰 위치(플레이어 중심)다.
// 통과 판정은 PlayerInteractionSensor 조회 결과로 한다(공중 포함).
public class Checkpoint : MonoBehaviour
{
    [Tooltip("씬 뷰 기즈모에 범위를 표시할 트리거")]
    [SerializeField] private BoxCollider trigger;
    [Tooltip("안전 구역: 중심 X에서 좌우 거리 (m)")]
    [SerializeField] private float safeHalfWidth = 1.5f;
    [Tooltip("안전 구역: 바닥에서 위로 높이 (m)")]
    [SerializeField] private float safeHeight = 2.5f;
    [Tooltip("리스폰 위치에서 아래 바닥 윗면까지 거리 (m). 안전 구역 바닥을 정한다")]
    [SerializeField] private float heightAboveFloor = 1f;

    public Room Room { get; private set; }

    private void Awake()
    {
        Room = GetComponentInParent<Room>();
        if (Room == null || trigger == null) Debug.LogError("Checkpoint: Room 부모 또는 트리거가 없습니다.", this);
    }

    public void Pass() => GameRoot.Instance.Stats.PassCheckpoint(this);

    // Z는 보지 않는다(Z 전체).
    public bool OverlapsSafeZone(Bounds bounds)
    {
        Vector3 center = transform.position;
        float floor = center.y - heightAboveFloor;
        return bounds.max.x > center.x - safeHalfWidth && bounds.min.x < center.x + safeHalfWidth
            && bounds.max.y > floor && bounds.min.y < floor + safeHeight;
    }

    private void OnDrawGizmos()
    {
        Vector3 center = transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(center, 0.25f);

        if (trigger != null)
        {
            Gizmos.DrawWireCube(transform.TransformPoint(trigger.center), Vector3.Scale(trigger.size, transform.lossyScale));
        }

        Gizmos.color = Color.yellow;
        float depth = trigger != null ? trigger.size.z : 0f;
        Gizmos.DrawWireCube(new Vector3(center.x, center.y - heightAboveFloor + safeHeight * 0.5f, center.z),
            new Vector3(safeHalfWidth * 2f, safeHeight, depth));
    }
}
