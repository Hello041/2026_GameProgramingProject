using UnityEngine;

// 모드 전환 때 OnTriggerEnter/Exit이 누락될 수 있어 트리거 이벤트 대신 매 물리 프레임 직접 조회한다.
public class PlayerInteractionSensor : MonoBehaviour
{
    [SerializeField] private CapsuleCollider body;
    [SerializeField] private LayerMask interactionMask;

    private readonly Collider[] hits = new Collider[8];

    public Ladder Ladder { get; private set; }

    private void Awake()
    {
        if (body == null) Debug.LogError("PlayerInteractionSensor: 몸 콜라이더가 비어 있습니다.", this);
    }

    // PlayerController.FixedUpdate에서 Rigidbody 위치로 호출한다.
    public void Scan(Vector3 position)
    {
        // TODO(7주차): 2D에서는 Z로 긴 2D 몸 모양으로 조회
        Vector3 center = position + body.center;
        Vector3 half = Vector3.up * (body.height * 0.5f - body.radius);
        int count = Physics.OverlapCapsuleNonAlloc(center + half, center - half, body.radius,
            hits, interactionMask, QueryTriggerInteraction.Collide);

        Ladder = null;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out Ladder ladder)) Ladder = ladder;
            else if (hits[i].TryGetComponent(out ExitPortal portal)) portal.Reach();
        }
    }
}
