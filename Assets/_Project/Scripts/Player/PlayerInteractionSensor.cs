using UnityEngine;

// 모드 전환 때 OnTriggerEnter/Exit이 누락될 수 있어 트리거 이벤트 대신 매 물리 프레임 직접 조회한다.
public class PlayerInteractionSensor : MonoBehaviour
{
    [SerializeField] private CapsuleCollider body;
    [Tooltip("2D 몸의 가운데 상자. Z 길이를 여기서 읽는다")]
    [SerializeField] private BoxCollider body2D;
    [SerializeField] private LayerMask interactionMask;

    private readonly Collider[] hits = new Collider[8];

    public Ladder Ladder { get; private set; }
    public DimensionAltar Altar { get; private set; }

    private void Awake()
    {
        if (body == null || body2D == null) Debug.LogError("PlayerInteractionSensor: 몸 콜라이더가 비어 있습니다.", this);
    }

    // PlayerController.FixedUpdate에서 Rigidbody 위치로 호출한다.
    public void Scan(Vector3 position, Dimension mode)
    {
        Vector3 center = position + body.center;
        int count;
        if (mode == Dimension.Mode2D)
        {
            // 2D에서는 Z로 긴 상자로 조회해, 다른 깊이의 트리거도 화면상 겹치면 잡는다.
            var halfExtents = new Vector3(body.radius, body.height * 0.5f, body2D.size.z * 0.5f);
            count = Physics.OverlapBoxNonAlloc(center, halfExtents, hits, Quaternion.identity,
                interactionMask, QueryTriggerInteraction.Collide);
        }
        else
        {
            Vector3 half = Vector3.up * (body.height * 0.5f - body.radius);
            count = Physics.OverlapCapsuleNonAlloc(center + half, center - half, body.radius,
                hits, interactionMask, QueryTriggerInteraction.Collide);
        }

        Ladder = null;
        Altar = null;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out Ladder ladder))
            {
                if (mode == Dimension.Mode2D) Ladder = ladder;
            }
            else if (hits[i].TryGetComponent(out DimensionAltar altar)) Altar = altar;
            else if (hits[i].TryGetComponent(out ExitPortal portal)) portal.Reach();
        }
    }
}
