using UnityEngine;

// 룸 부모 오브젝트에 붙인다. 리셋 단위이며, 퍼즐 오브젝트는 자기 부모 중 가장 가까운 Room에 속한다.
public class Room : MonoBehaviour
{
    [Tooltip("진행 순서. 가장 앞이 시작 룸이다")]
    [SerializeField] private int order;
    [Tooltip("구간 = 진행 저장 단계: 0 허브, 1 튜토리얼, 2 S1, 3 S2, 4 S3, 5 S4")]
    [SerializeField] private int section;
    [Tooltip("첫 체크포인트 (시작 룸·도착 체크포인트를 비운 출구가 쓴다). 다른 입구의 체크포인트는 룸 자식으로 두기만 한다")]
    [SerializeField] private Checkpoint checkpoint;
    [Tooltip("이 룸의 가장 낮은 바닥보다 충분히 아래인 높이 (월드 Y)")]
    [SerializeField] private float fallHeight = -10f;
    [Tooltip("2D 카메라가 비출 수 있는 범위 (월드 좌표, X·Y만 사용). 크기 0이면 제한 없음")]
    [SerializeField] private Bounds cameraBounds;

    public int Order => order;
    public int Section => section;
    public bool IsStage => section >= 2;
    public Checkpoint Checkpoint => checkpoint;
    public float FallHeight => fallHeight;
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
