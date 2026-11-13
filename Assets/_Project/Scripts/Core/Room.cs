using UnityEngine;

// 룸 부모 오브젝트에 붙인다. 리셋 단위이며, 퍼즐 오브젝트는 자기 부모 중 가장 가까운 Room에 속한다.
public class Room : MonoBehaviour
{
    [Tooltip("진행 순서. 체크포인트를 지날 때는 더 뒤 순서일 때만 현재 룸이 바뀐다")]
    [SerializeField] private int order;
    [SerializeField] private Checkpoint checkpoint;
    [Tooltip("이 룸의 가장 낮은 바닥보다 충분히 아래인 높이 (월드 Y)")]
    [SerializeField] private float fallHeight = -10f;
    [Tooltip("룸 출구로 들어올 때 체크포인트 앞 이 거리(m)에서 걸어 나오기 시작한다. 방향은 이전 룸 출구 방향과 같다")]
    [SerializeField] private float entranceWalkDistance = 2f;
    [Tooltip("2D 카메라가 비출 수 있는 범위 (월드 좌표, X·Y만 사용). 크기 0이면 제한 없음")]
    [SerializeField] private Bounds cameraBounds;

    public int Order => order;
    public Checkpoint Checkpoint => checkpoint;
    public float FallHeight => fallHeight;
    public float EntranceWalkDistance => entranceWalkDistance;
    public bool HasCameraBounds => cameraBounds.size.x > 0f && cameraBounds.size.y > 0f;
    public Bounds CameraBounds => cameraBounds;

    private void Awake()
    {
        if (checkpoint == null) Debug.LogError("Room: 체크포인트가 비어 있습니다.", this);
    }

    private void OnDrawGizmos()
    {
        if (!HasCameraBounds) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(cameraBounds.center, cameraBounds.size);
    }
}
