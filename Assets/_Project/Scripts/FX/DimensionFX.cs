using System.Collections;
using UnityEngine;

// 도트 격자 풀스크린 셰이더(Game/PixelGrid)의 전역 값을 차원 전환에 맞춰 바꾼다.
// 채우기(0 ~ blendStart): 플레이어 중심 원형 파동으로 큰 격자가 퍼짐
// 유지(~ blendEnd): 화면 전체가 큰 격자. 이 사이에 카메라가 보간되고 투영이 바뀐다
// 풀어내기(~ duration): 같은 순서로 목표 스타일 크기로 돌아감
public class DimensionFX : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private DimensionTransitionConfig transition;
    [SerializeField] private CameraPreset preset2D;
    [SerializeField] private CameraPreset preset3D;
    [SerializeField] private Camera cam;
    [Tooltip("파동 중심 (플레이어)")]
    [SerializeField] private Transform waveTarget;

    private static readonly int PixelSizeId = Shader.PropertyToID("_PixelSize");
    private static readonly int GridLineAlphaId = Shader.PropertyToID("_GridLineAlpha");
    private static readonly int OuterPixelSizeId = Shader.PropertyToID("_OuterPixelSize");
    private static readonly int OuterGridLineAlphaId = Shader.PropertyToID("_OuterGridLineAlpha");
    private static readonly int WaveRadiusId = Shader.PropertyToID("_WaveRadius");
    private static readonly int WaveCenterId = Shader.PropertyToID("_WaveCenter");
    private static readonly int PaletteBlendId = Shader.PropertyToID("_PaletteBlend");

    private Coroutine fxRoutine;
    private float currentPixelSize;

    private void Awake()
    {
        if (dimensionMode == null || transition == null || preset2D == null || preset3D == null
            || cam == null || waveTarget == null)
            Debug.LogError("DimensionFX: 인스펙터 참조가 비어 있습니다.", this);

        Shader.SetGlobalFloat(PaletteBlendId, 0f);
        ApplyStyle(preset2D.PixelSize);
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
        // 전역 값은 플레이 모드가 끝나도 남으므로, 에디터 화면이 픽셀화된 채 남지 않게 끈다.
        ApplyStyle(1f);
    }

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        if (fxRoutine != null) StopCoroutine(fxRoutine);
        float to = (mode == Dimension.Mode2D ? preset2D : preset3D).PixelSize;
        fxRoutine = StartCoroutine(Play(currentPixelSize, to));
    }

    private IEnumerator Play(float from, float to)
    {
        float grid = transition.GridPixelSize;
        float alpha = transition.GridLineAlpha;
        float fillEnd = transition.BlendStart;
        float releaseStart = transition.BlendEnd;
        float time = 0f;

        // CameraController.Transition과 같은 순서로 시간을 더해 투영 전환 시점과 맞춘다.
        while (time < transition.Duration)
        {
            time += Time.deltaTime;
            float maxRadius = new Vector2(cam.pixelWidth, cam.pixelHeight).magnitude;
            Shader.SetGlobalVector(WaveCenterId, cam.WorldToViewportPoint(waveTarget.position));

            if (time < releaseStart)
            {
                SetLayers(grid, alpha, from, 0f);
                Shader.SetGlobalFloat(WaveRadiusId, maxRadius * Mathf.Clamp01(time / fillEnd));
            }
            else
            {
                SetLayers(to, 0f, grid, alpha);
                float k = Mathf.InverseLerp(releaseStart, transition.Duration, time);
                Shader.SetGlobalFloat(WaveRadiusId, maxRadius * k);
            }

            yield return null;
        }

        ApplyStyle(to);
        fxRoutine = null;
    }

    private static void SetLayers(float innerSize, float innerAlpha, float outerSize, float outerAlpha)
    {
        Shader.SetGlobalFloat(PixelSizeId, innerSize);
        Shader.SetGlobalFloat(GridLineAlphaId, innerAlpha);
        Shader.SetGlobalFloat(OuterPixelSizeId, outerSize);
        Shader.SetGlobalFloat(OuterGridLineAlphaId, outerAlpha);
    }

    private void ApplyStyle(float pixelSize)
    {
        currentPixelSize = pixelSize;
        SetLayers(pixelSize, 0f, pixelSize, 0f);
        Shader.SetGlobalFloat(WaveRadiusId, 0f);
    }

    public void OnReset(ResetScope scope)
    {
        if (fxRoutine != null) StopCoroutine(fxRoutine);
        fxRoutine = null;
        ApplyStyle(preset2D.PixelSize);
    }
}
