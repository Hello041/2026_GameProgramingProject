using UnityEngine;

// 3D 몸·2D 몸 콜라이더와, 그 모양으로 하는 판정(접지, 3D→2D 겹침, 블록 찾기, 밀려도 되는지).
public class PlayerBody : MonoBehaviour
{
    [SerializeField] private PlayerMovementConfig config;
    [SerializeField] private Rigidbody rb;
    [Tooltip("3D 몸")]
    [SerializeField] private CapsuleCollider body;
    [Tooltip("2D 몸의 가운데 상자. 같은 오브젝트에 Z로 누운 캡슐 2개가 함께 있고, 이 오브젝트를 켜고 끈다. Z 길이는 상자에서 읽는다")]
    [SerializeField] private BoxCollider body2D;
    [Tooltip("World 레이어. 접지 판정과 3D→2D 겹침 검사에 쓴다")]
    [SerializeField] private LayerMask groundMask;

    private readonly Collider[] blockHits = new Collider[8];

    public float Radius => body.radius;

    // point 아래 World 윗면에 섰을 때의 Rigidbody Y. 아래에 아무것도 없으면 point.y 그대로.
    // 2D는 2D 몸처럼 Z 전체에서 가장 가까운 윗면을 본다(다른 깊이 발판 위에 서 있을 때 그 아래 바닥을 재지 않게).
    public float StandingY(Vector3 point, Dimension mode)
    {
        // 서 있는 윗면에 딱 붙은 출발점은 검사에서 빠지므로 조금 위에서 쏜다.
        point += Vector3.up * body.radius;
        RaycastHit hit;
        bool found;
        if (mode == Dimension.Mode2D)
        {
            Vector3 along = Vector3.forward * body2D.size.z * 0.5f;
            found = Physics.CapsuleCast(point - along, point + along, 0.01f, Vector3.down, out hit, Mathf.Infinity,
                groundMask, QueryTriggerInteraction.Ignore);
        }
        else
        {
            found = Physics.Raycast(point, Vector3.down, out hit, Mathf.Infinity, groundMask, QueryTriggerInteraction.Ignore);
        }
        return found ? hit.point.y + body.height * 0.5f - body.center.y : point.y - body.radius;
    }

    // 가는 방향 바로 앞에 maxStep 이하로 높은 윗면이 있으면 그만큼 올라설 높이, 없으면 0.
    public float StepRise(Vector3 position, Vector3 direction, Dimension mode, float maxStep)
    {
        Vector3 front = position + direction.normalized * (body.radius + 0.05f);
        float rise = StandingY(front, mode) - position.y;
        return rise > 0.03f && rise <= maxStep ? rise : 0f;
    }

    private void Awake()
    {
        if (config == null || rb == null || body == null || body2D == null)
            Debug.LogError("PlayerBody: 인스펙터 참조가 비어 있습니다.", this);
    }

    public void SetBody(Dimension mode)
    {
        body2D.gameObject.SetActive(mode == Dimension.Mode2D);
        body.enabled = mode == Dimension.Mode3D;
    }

    public static RigidbodyConstraints ConstraintsFor(Dimension mode) =>
        mode == Dimension.Mode2D
            ? RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation
            : RigidbodyConstraints.FreezeRotation;

    // 발밑 World 콜라이더. 없으면 null.
    public Collider FindGround(Dimension mode)
    {
        // 올라가는 중에는 발판 모서리를 스쳐도 접지로 보지 않는다(점프 직후 재점프 방지).
        if (rb.linearVelocity.y > 0.01f) return null;

        float castRadius = body.radius * 0.9f;
        Vector3 bottomSphere = rb.position + body.center + Vector3.down * (body.height * 0.5f - body.radius);
        Vector3 origin = bottomSphere + Vector3.up * 0.05f;
        float distance = 0.05f + (body.radius - castRadius) + config.GroundCheckDistance;

        RaycastHit hit;
        bool found;
        if (mode == Dimension.Mode2D)
        {
            // 2D 몸 아래쪽 누운 캡슐과 같은 모양으로 검사해, 다른 깊이의 발판 위에서도 접지로 본다.
            Vector3 along = Vector3.forward * (body2D.size.z * 0.5f - castRadius);
            found = Physics.CapsuleCast(origin - along, origin + along, castRadius, Vector3.down, out hit,
                distance, groundMask, QueryTriggerInteraction.Ignore);
        }
        else
        {
            found = Physics.SphereCast(origin, castRadius, Vector3.down, out hit, distance, groundMask,
                QueryTriggerInteraction.Ignore);
        }

        return found ? hit.collider : null;
    }

    // 2D 몸(누운 캡슐 2개 + 가운데 상자)보다 약간 작은 모양으로 World와의 겹침을 본다.
    public bool CanSwitchTo2D(float targetZ)
    {
        Vector3 center = rb.position + body.center;
        center.z = targetZ;
        float inset = config.OverlapCheckInset;
        float radius = body.radius - inset;
        float circleOffset = body.height * 0.5f - body.radius;
        float halfLength = body2D.size.z * 0.5f - inset;
        Vector3 along = Vector3.forward * (halfLength - radius);
        Vector3 lower = center + Vector3.down * circleOffset;
        Vector3 upper = center + Vector3.up * circleOffset;

        return !Physics.CheckCapsule(lower - along, lower + along, radius, groundMask, QueryTriggerInteraction.Ignore)
            && !Physics.CheckCapsule(upper - along, upper + along, radius, groundMask, QueryTriggerInteraction.Ignore)
            && !Physics.CheckBox(center, new Vector3(radius, circleOffset, halfLength), Quaternion.identity,
                groundMask, QueryTriggerInteraction.Ignore);
    }

    // targetZ로 돌아갔을 때 2D 몸이 차지할 경계 상자 (겹침 여유만큼 줄임). 2D 전용 유령 발판 검사용.
    public Bounds Body2DBounds(float targetZ)
    {
        Vector3 center = rb.position + body.center;
        center.z = targetZ;
        float inset = config.OverlapCheckInset * 2f;
        return new Bounds(center, new Vector3(body.radius * 2f - inset, body.height - inset, body2D.size.z - inset));
    }

    // 3D 몸 둘레(손 닿는 거리)의 밀 수 있는 블록
    public PushableBlock FindBlock(Collider ground)
    {
        Vector3 center = rb.position + body.center;
        Vector3 half = Vector3.up * (body.height * 0.5f - body.radius);
        int count = Physics.OverlapCapsuleNonAlloc(center + half, center - half, body.radius + config.GrabReach,
            blockHits, groundMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            // 블록 위에 서 있을 때는 잡지 않는다.
            if (blockHits[i] != ground && blockHits[i].TryGetComponent(out PushableBlock block)) return block;
        }
        return null;
    }

    // 이만큼 옮겨도 pusher 말고 다른 World에 막히지 않는지
    public bool CanMove(Vector3 delta, Collider pusher)
    {
        float distance = delta.magnitude;
        if (distance <= 0f) return false;

        foreach (RaycastHit hit in rb.SweepTestAll(delta / distance, distance, QueryTriggerInteraction.Ignore))
            if (hit.collider != pusher && (groundMask.value & (1 << hit.collider.gameObject.layer)) != 0)
                return false;
        return true;
    }
}
