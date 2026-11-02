using UnityEngine;

// DimensionMode, CameraController, DimensionFX가 같은 에셋을 참조해 타이밍을 맞춘다.
// 0 ~ blendStart: 격자 채우기, blendEnd ~ duration: 풀어내기
[CreateAssetMenu(menuName = "Game/Dimension Transition Config")]
public class DimensionTransitionConfig : ScriptableObject
{
    [SerializeField] private float duration = 0.7f;
    [SerializeField] private float blendStart = 0.15f;
    [SerializeField] private float projectionSwitch = 0.35f;
    [SerializeField] private float blendEnd = 0.55f;

    [Header("도트 격자 연출")]
    [Tooltip("전환 중 격자 셀 크기(px)")]
    [SerializeField] private float gridPixelSize = 40f;
    [Tooltip("전환 중 격자선 진하기 (0 ~ 1)")]
    [SerializeField, Range(0f, 1f)] private float gridLineAlpha = 0.5f;

    public float Duration => duration;
    public float BlendStart => blendStart;
    public float ProjectionSwitch => projectionSwitch;
    public float BlendEnd => blendEnd;
    public float GridPixelSize => gridPixelSize;
    public float GridLineAlpha => gridLineAlpha;
}
