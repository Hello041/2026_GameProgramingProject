using UnityEngine;

// 장식 숲(룸마다 Background·Abyss)은 수가 많아 지금 룸 것만 켠다. 룸 사이는 멀어서 다른 룸 장식은 어차피 안 보인다.
public class RoomDecorCulling : MonoBehaviour
{
    [SerializeField] private RunStats runStats;
    [Tooltip("룸 자식 장식 묶음 (Background, Abyss)")]
    [SerializeField] private GameObject[] decorRoots;

    private Room[] owners;
    private Room shown;

    private void Awake()
    {
        if (runStats == null || decorRoots == null) Debug.LogError("RoomDecorCulling: 참조가 비어 있습니다.", this);
        owners = new Room[decorRoots.Length];
        for (int i = 0; i < decorRoots.Length; i++) owners[i] = decorRoots[i].GetComponentInParent<Room>(true);
    }

    private void LateUpdate()
    {
        if (runStats.CurrentRoom == shown) return;
        shown = runStats.CurrentRoom;
        for (int i = 0; i < decorRoots.Length; i++) decorRoots[i].SetActive(owners[i] == shown);
    }
}
