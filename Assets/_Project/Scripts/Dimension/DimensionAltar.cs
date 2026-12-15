using UnityEngine;

// Interaction 레이어 트리거(윗면 바로 위)에 붙인다. 위에 설 수 있는 World 콜라이더는 자식에 둔다.
// 전환할 때 플레이어 Z를 이 제단의 중심 Z로 맞춘다.
public class DimensionAltar : MonoBehaviour
{
    [Tooltip("낙하 리스폰 때 플레이어 중심을 제단 위치에서 띄우는 높이 (m)")]
    [SerializeField] private float respawnHeight = 1f;

    public float CenterZ => transform.position.z;
    public Vector3 RespawnPosition => transform.position + Vector3.up * respawnHeight;
    public Room Room { get; private set; }

    private void Awake() => Room = GetComponentInParent<Room>();
}
