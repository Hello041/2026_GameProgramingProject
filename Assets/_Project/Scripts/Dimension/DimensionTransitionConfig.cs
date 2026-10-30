using UnityEngine;

// DimensionMode, CameraController, (7주차) 도트 연출이 같은 에셋을 참조해 타이밍을 맞춘다.
[CreateAssetMenu(menuName = "Game/Dimension Transition Config")]
public class DimensionTransitionConfig : ScriptableObject
{
    [SerializeField] private float duration = 0.7f;
    [SerializeField] private float blendStart = 0.15f;
    [SerializeField] private float projectionSwitch = 0.35f;
    [SerializeField] private float blendEnd = 0.55f;

    public float Duration => duration;
    public float BlendStart => blendStart;
    public float ProjectionSwitch => projectionSwitch;
    public float BlendEnd => blendEnd;
}
