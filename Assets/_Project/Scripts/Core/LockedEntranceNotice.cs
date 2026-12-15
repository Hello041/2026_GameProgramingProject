using UnityEngine;

// 잠긴 허브 입구의 자물쇠 앞 안내 구역 (Interaction 트리거). 잠긴 동안만 켜지는 RoomExit.lockedVisual의 자식으로 둔다.
public class LockedEntranceNotice : MonoBehaviour
{
    [SerializeField] private RoomExit entrance;

    public RoomExit Entrance => entrance;

    private void Awake()
    {
        if (entrance == null) Debug.LogError("LockedEntranceNotice: 입구가 비어 있습니다.", this);
    }
}
