using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// 배치용 큰 지형 덩어리. 피벗 = 윗면 왼쪽 끝(Z 가운데).
// 폭·높이를 바꾸면 에디터에서 BoxCollider와 겉모습(Body)을 같은 크기로 맞추고 윗면 장식을 다시 놓는다.
// Body는 Kenney 블록 메시 하나를 9-slice로 늘린 것: 둥근 모서리는 원래 크기, 잔디 테두리는 rimStretch배 두께, 가운데만 늘어나 이음이 없다.
// 늘린 메시는 크기별로 Art/Generated에 에셋으로 저장해 같은 크기끼리 같이 쓴다.
// 결과는 씬에 그대로 저장되고, 코드는 에디터에서만 돈다(빌드·플레이에서는 아무것도 하지 않음).
[ExecuteAlways]
public class TerrainChunk : MonoBehaviour
{
    [SerializeField, Min(1)] private int width = 8;
    [SerializeField, Min(1)] private int height = 4;
    [Tooltip("Z 두께 (m). 0이면 설정 기본값(명세 2.3의 2 m). 허브 광장처럼 깊이로 넓은 바닥에만 쓴다")]
    [SerializeField, Min(0)] private int depth;
    [Tooltip("켜면 높이 대신 소속 룸 카메라 경계 아래 끝까지 채운다(덩어리를 위아래로 옮기면 따라 바뀜)")]
    [SerializeField] private bool fillToRoomBottom;
    [Tooltip("겉모습만 아래로 더 늘리는 깊이 (m). 콜라이더는 그대로. 아래에 길·리프트가 없는 덩어리를 절벽처럼 보이게 할 때만")]
    [SerializeField, Min(0)] private int visualSkirt;
    [SerializeField] private bool topDecoration = true;
    [Tooltip("장식 배치를 바꾼다. 같으면 다시 채워도 같은 배치")]
    [SerializeField] private int seed;
    [SerializeField] private TerrainChunkTiles tiles;
    [SerializeField] private BoxCollider box;
    [SerializeField] private MeshFilter body;
    [SerializeField] private Transform decorations;
    [SerializeField, HideInInspector] private string builtKey;

#if UNITY_EDITOR
    private const string MeshFolder = "Assets/_Project/Art/Generated";

    private void OnValidate()
    {
        // OnValidate 안에서는 오브젝트를 만들거나 지울 수 없어 한 프레임 미룬다.
        EditorApplication.delayCall += () => { if (this != null) Rebuild(false); };
    }

    // 편집 모드에서 값이 바뀌었는지 매번 본다(같으면 키 비교만). MCP처럼 OnValidate 없이 값을 바꿔도 다시 채워지게.
    private void Update()
    {
        if (!Application.isPlaying) Rebuild(false);
    }

    [ContextMenu("다시 채우기")]
    private void ForceRebuild() => Rebuild(true);

    private int EffectiveHeight()
    {
        if (!fillToRoomBottom) return height;
        Room room = GetComponentInParent<Room>();
        if (room == null || !room.HasCameraBounds) return height;
        return Mathf.Max(1, Mathf.CeilToInt(transform.position.y - room.CameraBounds.min.y));
    }

    private void Rebuild(bool force)
    {
        if (Application.isPlaying || PrefabUtility.IsPartOfPrefabAsset(this)) return;
        if (tiles == null || tiles.BlockMesh == null || box == null || body == null || decorations == null) return;

        int h = EffectiveHeight();
        float d = depth > 0 ? depth : tiles.Depth;
        string key = $"{width}x{h}x{d}|{visualSkirt}|{topDecoration}|{seed}|{tiles.name}";
        if (!force && key == builtKey) return;
        if (!CanClearDecorations()) return;

        builtKey = key;
        box.size = new Vector3(width, h, d);
        box.center = new Vector3(width * 0.5f, -h * 0.5f, 0f);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = Vector3.one;
        body.sharedMesh = SlicedMesh(width, h + visualSkirt, d);

        for (int i = decorations.childCount - 1; i >= 0; i--) DestroyImmediate(decorations.GetChild(i).gameObject);
        if (topDecoration && tiles.TopDecorations.Length > 0)
        {
            var rng = new System.Random(seed);
            for (int x = 0; x < width; x++)
            {
                if (rng.NextDouble() >= tiles.DecorationChance) continue;
                GameObject model = tiles.TopDecorations[rng.Next(tiles.TopDecorations.Length)];
                var deco = (GameObject)PrefabUtility.InstantiatePrefab(model, decorations);
                deco.transform.localPosition = new Vector3(x + 0.5f, 0f, (float)(rng.NextDouble() - 0.5) * (d - 1f));
                deco.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
            }
        }

        EditorUtility.SetDirty(this);
        EditorUtility.SetDirty(box);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    // 원본 블록(바닥 가운데 피벗)을 피벗 = 윗면 왼쪽 끝인 w × h × d 상자로 늘린다.
    // 가장자리 정점은 가장자리까지의 거리를, 윗줄(잔디) 정점은 윗면까지의 거리 × rimStretch를 유지한다.
    // 같은 크기 에셋이 있으면 정점만 다시 써서 참조(씬·프리팹)를 유지한다.
    private Mesh SlicedMesh(int w, int h, float d)
    {
        Mesh src = tiles.BlockMesh;
        string path = $"{MeshFolder}/Chunk_{src.name}_{w}x{h}x{d}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

        Bounds b = src.bounds;
        float keep = tiles.EdgeKeep;
        float rimY = b.max.y - tiles.RimHeight;
        float stretch = tiles.RimStretch;
        float rimBottom = Mathf.Min(tiles.RimHeight * stretch, h * 0.5f);
        stretch = rimBottom / tiles.RimHeight;
        float bottomKeep = Mathf.Min(tiles.BottomKeep, h * 0.5f);
        float bottomTop = b.min.y + tiles.BottomKeep;
        Vector3[] v = src.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i];
            float x = p.x > keep ? w - (b.max.x - p.x) : p.x < -keep ? p.x - b.min.x : (p.x - b.min.x) / b.size.x * w;
            float z = p.z > keep ? d / 2f - (b.max.z - p.z) : p.z < -keep ? -d / 2f + (p.z - b.min.z) : p.z / b.extents.z * d / 2f;
            float y = p.y >= rimY - 0.001f ? (p.y - b.max.y) * stretch
                : bottomKeep > 0f && p.y <= bottomTop + 0.001f ? -h + (p.y - b.min.y) * bottomKeep / tiles.BottomKeep
                : -h + bottomKeep + (p.y - bottomTop) / (rimY - bottomTop) * (h - rimBottom - bottomKeep);
            v[i] = new Vector3(x, y, z);
        }
        if (mesh == null)
        {
            mesh = Instantiate(src);
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.vertices = v;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // 프리팹에 저장된 장식은 인스턴스에서 지울 수 없다. 그럴 때만 이 덩어리를 풀어서 쓴다.
    private bool CanClearDecorations()
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(gameObject)) return true;
        bool savedInPrefab = false;
        foreach (Transform child in decorations)
            if (!PrefabUtility.IsAddedGameObjectOverride(child.gameObject)) savedInPrefab = true;
        if (!savedInPrefab) return true;
        if (PrefabUtility.GetOutermostPrefabInstanceRoot(gameObject) != gameObject)
        {
            Debug.LogWarning("TerrainChunk: 다른 프리팹 인스턴스 안에서는 다시 채울 수 없습니다.", this);
            return false;
        }
        PrefabUtility.UnpackPrefabInstance(gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        return true;
    }
#endif
}
