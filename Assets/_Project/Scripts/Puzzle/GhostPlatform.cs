using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 한 차원에만 있는 발판(명세 2.1-6). 있는 차원에서는 꽉 찬 겉모습 + 충돌, 없는 차원에서는 외곽선만 보이고 통과된다.
// 충돌은 전환 시작 순간, 겉모습은 투영이 바뀌는 시점(격자에 덮인 동안)에 바꾼다.
// 사라지는 순간 위에 있던 밀 수 있는 블록은 처음 자리로 돌아간다(명세 2.1-6 블록 되돌리기).
public class GhostPlatform : MonoBehaviour, IResettable
{
    [SerializeField] private Dimension presentIn = Dimension.Mode3D;
    [SerializeField] private Collider body;
    [Tooltip("있는 차원에서 보이는 꽉 찬 겉모습")]
    [SerializeField] private GameObject filled;
    [Tooltip("없는 차원에서 보이는 외곽선 (Game/GhostOutline)")]
    [SerializeField] private GameObject outline;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private DimensionTransitionConfig transition;

    [Tooltip("사라질 때 위 블록을 찾는 높이 (m)")]
    [SerializeField] private float blockCheckHeight = 0.5f;

    // 3D에서 꺼져 있는 2D 전용 발판은 물리 검사에 안 잡혀, 3D→2D 겹침 검사가 이 목록의 경계 상자로 따로 본다.
    private static readonly List<GhostPlatform> twoDOnly = new();
    private readonly Collider[] hits = new Collider[8];
    private Bounds bodyBounds;
    private Coroutine showRoutine;

    private void Awake()
    {
        if (body == null || filled == null || outline == null || dimensionMode == null || transition == null)
            Debug.LogError("GhostPlatform: 인스펙터 참조가 비어 있습니다.", this);
        body.enabled = true;
        bodyBounds = body.bounds;
        Apply(Dimension.Mode2D, true);
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
        if (presentIn == Dimension.Mode2D) twoDOnly.Add(this);
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        twoDOnly.Remove(this);
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    public static bool AnyTwoDOnlyOverlaps(Bounds body2D)
    {
        foreach (GhostPlatform ghost in twoDOnly)
            if (ghost.bodyBounds.Intersects(body2D)) return true;
        return false;
    }

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        body.enabled = mode == presentIn;
        if (showRoutine != null) StopCoroutine(showRoutine);
        showRoutine = StartCoroutine(ShowAtProjection(mode));
    }

    private IEnumerator ShowAtProjection(Dimension mode)
    {
        yield return new WaitForSeconds(transition.ProjectionSwitch);
        Apply(mode, false);
        if (mode != presentIn) ReturnBlocksOnTop();
        showRoutine = null;
    }

    private void Apply(Dimension mode, bool withCollider)
    {
        bool present = mode == presentIn;
        if (withCollider) body.enabled = present;
        filled.SetActive(present);
        outline.SetActive(!present);
    }

    private void ReturnBlocksOnTop()
    {
        Vector3 center = bodyBounds.center + Vector3.up * (bodyBounds.extents.y + blockCheckHeight * 0.5f);
        Vector3 half = new(bodyBounds.extents.x, blockCheckHeight * 0.5f, bodyBounds.extents.z);
        int count = Physics.OverlapBoxNonAlloc(center, half, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (hits[i].TryGetComponent(out PushableBlock block)) block.ReturnToStartWithMark();
    }

    // 모든 리셋은 2D로 돌아온다.
    public void OnReset(ResetScope scope)
    {
        if (showRoutine != null) StopCoroutine(showRoutine);
        showRoutine = null;
        Apply(Dimension.Mode2D, true);
    }
}
