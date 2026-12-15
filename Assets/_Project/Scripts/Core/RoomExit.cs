using System.Collections;
using UnityEngine;

// 룸 끝(2D 카메라 경계 밖)의 Interaction 트리거. PlayerInteractionSensor 조회로 닿으면 도착 룸 체크포인트로 순간이동한다(GameRoot).
public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room destination;
    [Tooltip("도착 체크포인트. 비우면 도착 룸의 첫 체크포인트 (앞 룸으로 돌아갈 때는 그 룸 오른쪽 입구를 넣는다)")]
    [SerializeField] private Checkpoint arrival;
    [Tooltip("넘어가는 방향: +1 = +X, -1 = -X. 도착 룸에서 카메라가 반대쪽에서 밀려 들어온다")]
    [SerializeField] private int direction = 1;
    [Tooltip("켜면 닿기만 해서는 안 넘어가고 E를 눌러야 한다 (허브 스테이지 입구: 2D로 지나가다 들어가지 않게)")]
    [SerializeField] private bool requiresPress;
    [Tooltip("허브 입구 잠금: 깬 단계 수(RunStats.ClearedSections)가 이 값보다 작으면 못 들어간다. 0 = 잠금 없음")]
    [SerializeField] private int requiredCleared;
    [Tooltip("잠겨 있는 동안 켜 둘 겉모습 (자물쇠, 콜라이더 없음)")]
    [SerializeField] private GameObject lockedVisual;
    [Tooltip("잠겨 있는 동안 꺼 둘 입구로 가는 길(부두·테라스)과 입구 겉모습. 이동 오브젝트는 넣지 않는다(꺼진 동안 리셋을 못 받음)")]
    [SerializeField] private GameObject[] unlockedPath;
    [Header("허브 입구를 고른 연출 (requiresPress만)")]
    [SerializeField] private AudioSource sfx;
    [SerializeField] private AudioClip selectClip;
    [Tooltip("고른 순간 한꺼번에 뿜을 빛 조각")]
    [SerializeField] private ParticleSystem sparkles;
    [SerializeField] private int burstCount = 40;
    [Tooltip("깃발 겉모습. 고른 동안 커졌다 돌아온다")]
    [SerializeField] private Transform model;
    [SerializeField] private float popScale = 1.3f;

    private Vector3 modelRest;

    public Checkpoint Arrival => arrival != null ? arrival : destination.Checkpoint;
    public float Direction => Mathf.Sign(direction);
    public bool RequiresPress => requiresPress;
    public Room Destination => destination;
    public bool Locked => RunStats.ClearedSections < requiredCleared;

    private void Awake()
    {
        if (destination == null) Debug.LogError("RoomExit: 도착 룸이 비어 있습니다.", this);
        if (requiresPress && (sfx == null || selectClip == null || sparkles == null || model == null))
            Debug.LogError("RoomExit: 허브 입구 연출 참조가 비어 있습니다.", this);
        if (model != null) modelRest = model.localScale;
    }

    // 진행은 스테이지를 깨는 순간 바뀌므로 매 프레임 맞춘다(입구 몇 개뿐).
    private void Update()
    {
        if (lockedVisual != null) lockedVisual.SetActive(Locked);
        foreach (GameObject path in unlockedPath) path.SetActive(!Locked);
    }

    public void Reach()
    {
        if (Locked) return;
        if (requiresPress) GameRoot.Instance.EnterStage(this);
        else GameRoot.Instance.TravelThrough(this);
    }

    public void PlaySelected(float duration)
    {
        sfx.PlayOneShot(selectClip);
        sparkles.Emit(burstCount);
        StartCoroutine(Pop(duration));
    }

    private IEnumerator Pop(float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            model.localScale = modelRest * Mathf.Lerp(1f, popScale, Mathf.Sin(t / duration * Mathf.PI));
            yield return null;
        }
        model.localScale = modelRest;
    }
}
