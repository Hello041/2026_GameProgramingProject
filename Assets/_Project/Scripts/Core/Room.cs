using UnityEngine;

// 룸 부모 오브젝트에 붙인다. 리셋 단위이며, 퍼즐 오브젝트는 자기 부모 중 가장 가까운 Room에 속한다.
public class Room : MonoBehaviour
{
    [Tooltip("진행 순서. 현재 룸은 더 뒤 순서의 체크포인트를 지날 때만 바뀐다")]
    [SerializeField] private int order;
    [SerializeField] private Checkpoint checkpoint;
    [Tooltip("이 룸의 가장 낮은 바닥보다 충분히 아래인 높이 (월드 Y)")]
    [SerializeField] private float fallHeight = -10f;

    public int Order => order;
    public Checkpoint Checkpoint => checkpoint;
    public float FallHeight => fallHeight;

    private void Awake()
    {
        if (checkpoint == null) Debug.LogError("Room: 체크포인트가 비어 있습니다.", this);
    }
}
