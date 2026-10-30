using UnityEngine;
using UnityEngine.Serialization;

// 충돌 콜라이더 없이 Interaction 레이어 트리거만 둔다. 트리거 윗변은 위 발판보다 약간 위까지 올린다.
public class Ladder : MonoBehaviour
{
    [Tooltip("오를 수 있는 최고 높이(플레이어 중심). 위 발판에 섰을 때 높이보다 약간 위로 두어, 옆으로 걸어 나가며 올라서게 한다")]
    [FormerlySerializedAs("topExit")]
    [SerializeField] private Transform climbTop;

    public float TopY => climbTop.position.y;

    private void Awake()
    {
        if (climbTop == null) Debug.LogError("Ladder: 꼭대기 위치가 비어 있습니다.", this);
    }
}
