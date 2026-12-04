using UnityEngine;

// TerrainChunk 공통 값: 9-slice로 늘릴 블록 메시, Z 두께, 윗면 장식.
[CreateAssetMenu(menuName = "Game/Terrain Chunk Tiles")]
public class TerrainChunkTiles : ScriptableObject
{
    [Tooltip("덩어리 Z 두께 (명세 2.3 발판·벽 콜라이더 Z 두께)")]
    [SerializeField] private float depth = 2f;
    [Tooltip("늘릴 블록 메시 (Read/Write 켬). 피벗은 바닥 가운데")]
    [SerializeField] private Mesh blockMesh;
    [Tooltip("원본 메시에서 |X|·|Z|가 이 값보다 바깥인 정점은 가장자리 거리를 유지(둥근 모서리)하고 안쪽만 늘린다")]
    [SerializeField] private float edgeKeep = 0.7f;
    [Tooltip("원본 메시 위쪽에서 크기를 유지할 높이(잔디 테두리)")]
    [SerializeField] private float rimHeight = 0.25f;
    [Tooltip("잔디 테두리를 위아래로 늘리는 배율 (1 = 원래 두께). 바꾸면 덩어리마다 '다시 채우기'")]
    [SerializeField, Min(1f)] private float rimStretch = 1f;
    [Tooltip("원본 메시 아래쪽에서 크기를 유지할 높이(아래 테두리). 0이면 없음")]
    [SerializeField, Min(0f)] private float bottomKeep;
    [Tooltip("윗면 장식 (콜라이더 없음, 높이 0.2 m 이하만)")]
    [SerializeField] private GameObject[] topDecorations;
    [Tooltip("윗면 1 m 칸마다 장식이 놓일 확률")]
    [SerializeField, Range(0f, 1f)] private float decorationChance = 0.25f;

    public float Depth => depth;
    public Mesh BlockMesh => blockMesh;
    public float EdgeKeep => edgeKeep;
    public float RimHeight => rimHeight;
    public float RimStretch => rimStretch;
    public float BottomKeep => bottomKeep;
    public GameObject[] TopDecorations => topDecorations;
    public float DecorationChance => decorationChance;
}
