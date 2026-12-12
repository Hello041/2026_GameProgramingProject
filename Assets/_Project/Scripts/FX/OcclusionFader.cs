using System.Collections.Generic;
using UnityEngine;

// 3D에서 카메라와 플레이어 사이의 World 오브젝트를 디더로 반투명하게 한다(명세 3.6). 2D에서는 전부 되돌린다.
// 렌더러마다 MaterialPropertyBlock으로 WorldLit의 _DitherFade를 넣는다(그 렌더러만 SRP 배칭에서 빠짐).
public class OcclusionFader : MonoBehaviour
{
    private static readonly int DitherFadeId = Shader.PropertyToID("_DitherFade");

    [SerializeField] private Camera cam;
    [SerializeField] private Transform target;
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private LayerMask occluderMask;
    [Tooltip("가릴 때 디더로 버릴 비율 (0 ~ 1)")]
    [SerializeField] private float fadeAmount = 0.7f;
    [Tooltip("페이드 시간 (초)")]
    [SerializeField] private float fadeTime = 0.15f;

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private readonly Dictionary<Renderer, float> faded = new();
    private readonly HashSet<Renderer> blocking = new();
    private readonly List<Renderer> keys = new();
    private readonly List<Renderer> childRenderers = new();
    private MaterialPropertyBlock block;

    private void Awake()
    {
        if (cam == null || target == null || dimensionMode == null)
            Debug.LogError("OcclusionFader: 인스펙터 참조가 비어 있습니다.", this);
        block = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        blocking.Clear();
        if (dimensionMode.Current == Dimension.Mode3D && !dimensionMode.IsTransitioning) FindBlocking();

        foreach (Renderer r in blocking)
            if (!faded.ContainsKey(r)) faded[r] = 0f;

        keys.Clear();
        keys.AddRange(faded.Keys);
        float step = Time.deltaTime * fadeAmount / fadeTime;
        foreach (Renderer r in keys)
        {
            float value = Mathf.MoveTowards(faded[r], blocking.Contains(r) ? fadeAmount : 0f, step);
            Apply(r, value);
            if (value <= 0f) faded.Remove(r);
            else faded[r] = value;
        }
    }

    private void FindBlocking()
    {
        Vector3 from = cam.transform.position;
        Vector3 to = target.position;
        int count = Physics.RaycastNonAlloc(from, (to - from).normalized, hits, Vector3.Distance(from, to),
            occluderMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            hits[i].collider.GetComponentsInChildren(childRenderers);
            blocking.UnionWith(childRenderers);
        }
    }

    private void Apply(Renderer r, float value)
    {
        if (r == null) return;
        r.GetPropertyBlock(block);
        block.SetFloat(DitherFadeId, value);
        r.SetPropertyBlock(block);
        // 다 돌아오면 블록을 비워 SRP 배칭으로 돌려보낸다.
        if (value <= 0f) r.SetPropertyBlock(null);
    }
}
