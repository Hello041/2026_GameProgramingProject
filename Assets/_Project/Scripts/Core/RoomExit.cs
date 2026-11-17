using UnityEngine;

// 룸 끝(2D 카메라 경계 밖)의 Interaction 트리거. PlayerInteractionSensor 조회로 닿으면 도착 룸 체크포인트로 순간이동한다(GameRoot).
public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room destination;
    [Tooltip("넘어가는 방향: +1 = +X, -1 = -X. 도착 룸에서 카메라가 반대쪽에서 밀려 들어온다")]
    [SerializeField] private int direction = 1;

    public Room Destination => destination;
    public float Direction => Mathf.Sign(direction);

    private void Awake()
    {
        if (destination == null) Debug.LogError("RoomExit: 도착 룸이 비어 있습니다.", this);
    }

    public void Reach() => GameRoot.Instance.TravelThrough(this);
}
