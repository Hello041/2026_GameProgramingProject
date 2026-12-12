using UnityEngine;

// 룸 끝(2D 카메라 경계 밖)의 Interaction 트리거. PlayerInteractionSensor 조회로 닿으면 도착 룸 체크포인트로 순간이동한다(GameRoot).
public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room destination;
    [Tooltip("도착 체크포인트. 비우면 도착 룸의 첫 체크포인트 (앞 룸으로 돌아갈 때는 그 룸 오른쪽 입구를 넣는다)")]
    [SerializeField] private Checkpoint arrival;
    [Tooltip("넘어가는 방향: +1 = +X, -1 = -X. 도착 룸에서 카메라가 반대쪽에서 밀려 들어온다")]
    [SerializeField] private int direction = 1;
    [Tooltip("켜면 닿기만 해서는 안 넘어가고 E를 눌러야 한다 (허브 스테이지 입구: 2D로 지나가다 들어가지 않게)")]
    [SerializeField] private bool requiresPress;
    [Tooltip("허브 입구 잠금: 깬 단계 수(RunStats.ClearedSections)가 이 값보다 작으면 못 들어간다. 0 = 잠금 없음")]
    [SerializeField] private int requiredCleared;
    [Tooltip("잠겨 있는 동안 켜 둘 겉모습 (자물쇠, 콜라이더 없음)")]
    [SerializeField] private GameObject lockedVisual;

    public Checkpoint Arrival => arrival != null ? arrival : destination.Checkpoint;
    public float Direction => Mathf.Sign(direction);
    public bool RequiresPress => requiresPress;
    public Room Destination => destination;
    public bool Locked => RunStats.ClearedSections < requiredCleared;

    private void Awake()
    {
        if (destination == null) Debug.LogError("RoomExit: 도착 룸이 비어 있습니다.", this);
    }

    // 진행은 스테이지를 깨는 순간 바뀌므로 매 프레임 맞춘다(입구 몇 개뿐).
    private void Update()
    {
        if (lockedVisual != null) lockedVisual.SetActive(Locked);
    }

    public void Reach()
    {
        if (!Locked) GameRoot.Instance.TravelThrough(this);
    }
}
