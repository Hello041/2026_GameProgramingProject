using UnityEngine;
using UnityEngine.Rendering.Universal;

// 플레이어 발끝(이 오브젝트 위치)에서 아래로 첫 World 표면까지만 데칼을 투영한다.
// 켜고 끄기는 PlayerController가 이 오브젝트를 SetActive로 한다(3D에서만 켬).
public class FootShadow : MonoBehaviour
{
    [SerializeField] private DecalProjector decal;
    [Tooltip("World 레이어")]
    [SerializeField] private LayerMask groundMask;
    [Tooltip("이 거리 안에 표면이 없으면 그림자를 숨긴다 (m)")]
    [SerializeField] private float maxDistance = 10f;
    [Tooltip("첫 표면 아래로 더 투영하는 깊이 (m). 아래 발판까지 닿지 않게 짧게 둔다. 레이 시작점도 발끝에서 이만큼 위로 올려, 발이 표면에 살짝 묻혀도 그 표면을 찾게 한다")]
    [SerializeField] private float surfaceDepth = 0.5f;

    private void Awake()
    {
        if (decal == null) Debug.LogError("FootShadow: 인스펙터 참조가 비어 있습니다.", this);
    }

    private void LateUpdate()
    {
        Vector3 origin = transform.position + Vector3.up * surfaceDepth;
        bool found = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxDistance + surfaceDepth,
            groundMask, QueryTriggerInteraction.Ignore);
        decal.enabled = found;
        if (!found) return;

        // 상자는 발끝에서 시작해 표면 아래 surfaceDepth까지. 발끝 위로는 넓히지 않아 몸에 찍히지 않는다.
        float length = hit.distance;
        decal.size = new Vector3(decal.size.x, decal.size.y, length);
        decal.pivot = new Vector3(decal.pivot.x, decal.pivot.y, length * 0.5f);
    }
}
