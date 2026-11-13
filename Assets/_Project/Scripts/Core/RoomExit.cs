using UnityEngine;

// 룸 끝의 Interaction 트리거. PlayerInteractionSensor 조회로 닿으면 도착 룸 입구로 순간이동한다(GameRoot).
public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room destination;
    [Tooltip("걸어 들어가는 방향: +1 = +X, -1 = -X. 도착 룸에서도 같은 방향으로 걸어 나온다")]
    [SerializeField] private int direction = 1;
    [Tooltip("닿은 뒤 출구 너머로 걸어 들어가는 거리 (m). 이 범위는 충돌 오브젝트 없이 비운다")]
    [SerializeField] private float walkDistance = 1.5f;

    public Room Destination => destination;
    public float Direction => Mathf.Sign(direction);
    public float WalkDistance => walkDistance;

    private void Awake()
    {
        if (destination == null) Debug.LogError("RoomExit: 도착 룸이 비어 있습니다.", this);
    }

    public void Reach() => GameRoot.Instance.TravelThrough(this);
}
