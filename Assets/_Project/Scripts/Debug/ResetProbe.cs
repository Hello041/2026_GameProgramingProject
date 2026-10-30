using UnityEngine;

// 리셋 검증용: Playing 동안 위로 떠오르며 회전하고 색이 바뀐다. 다시하기 후 처음 모습으로 돌아와야 한다.
public class ResetProbe : MonoBehaviour, IResettable
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private float riseSpeed = 0.5f;
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private float hueSpeed = 0.2f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Color initialColor;
    private Material material;

    private void Awake()
    {
        if (targetRenderer == null) Debug.LogError("ResetProbe: Renderer 참조가 비어 있습니다.", this);
        material = targetRenderer.material;
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialColor = material.color;
    }

    private void OnEnable() => GameRoot.Instance.Register(this);

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
    }

    private void OnDestroy() => Destroy(material);

    private void Update()
    {
        if (GameRoot.Instance.State != GameState.Playing) return;

        transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        Color.RGBToHSV(material.color, out float h, out _, out _);
        material.color = Color.HSVToRGB(Mathf.Repeat(h + hueSpeed * Time.deltaTime, 1f), 1f, 1f);
    }

    public void OnReset(ResetScope scope)
    {
        transform.SetPositionAndRotation(initialPosition, initialRotation);
        material.color = initialColor;
    }
#else
    public void OnReset(ResetScope scope) { }
#endif
}
