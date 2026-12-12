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
    [SerializeField] private AudioSource sfx;
    [Tooltip("채우기 시작: 디지털 압축")]
    [SerializeField] private AudioClip fillClip;
    [Tooltip("풀어내기 시작: 2D는 8비트, 3D는 넓게 퍼지는 음")]
    [SerializeField] private AudioClip release2DClip;
    [SerializeField] private AudioClip release3DClip;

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
            || cam == null || waveTarget == null || sfx == null || fillClip == null || release2DClip == null || release3DClip == null)
            Debug.LogError("DimensionFX: 인스펙터 참조가 비어 있습니다.", this);

        ApplyStyle(preset2D.PixelSize);
        Shader.SetGlobalFloat(PaletteBlendId, 1f);
    }

    private void OnEnable()
    {
        GameRoot.Instance.Register(this);
        dimensionMode.OnSwitchStarted += HandleSwitchStarted;
        dimensionMode.OnResetCoverStarted += HandleResetCover;
        dimensionMode.OnResetReleaseStarted += HandleResetRelease;
    }

    private void OnDisable()
    {
        dimensionMode.OnSwitchStarted -= HandleSwitchStarted;
        dimensionMode.OnResetCoverStarted -= HandleResetCover;
        dimensionMode.OnResetReleaseStarted -= HandleResetRelease;
        if (GameRoot.Instance != null) GameRoot.Instance.Unregister(this);
        // 전역 값은 플레이 모드가 끝나도 남으므로, 에디터 화면이 픽셀화된 채 남지 않게 끈다.
        ApplyStyle(1f);
        Shader.SetGlobalFloat(PaletteBlendId, 0f);
    }

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        if (fxRoutine != null) StopCoroutine(fxRoutine);
        float to = (mode == Dimension.Mode2D ? preset2D : preset3D).PixelSize;
        fxRoutine = StartCoroutine(Play(currentPixelSize, to, mode == Dimension.Mode2D, 0f));
    }

    // 채우기가 끝나는 순간 GameRoot의 리셋(OnReset)이 이 코루틴을 멈춘다.
    private void HandleResetCover()
    {
        if (fxRoutine != null) StopCoroutine(fxRoutine);
        fxRoutine = StartCoroutine(Play(currentPixelSize, preset2D.PixelSize, true, 0f));
    }

    // 리셋 직후 같은 프레임에 불려, 화면이 다 덮인 시점부터 이어서 재생한다.
    private void HandleResetRelease()
    {
        if (fxRoutine != null) StopCoroutine(fxRoutine);
        fxRoutine = StartCoroutine(Play(preset2D.PixelSize, preset2D.PixelSize, true, transition.BlendStart));
    }

    // to2D: 풀어내기부터 2D 팔레트(24색)를 켤지
    private IEnumerator Play(float from, float to, bool to2D, float startTime)
    {
        // 타이틀의 자동 전환(TitleDimensionLoop)은 소리 없이 보여 준다.
        bool quiet = GameRoot.Instance.State == GameState.Ready;
        if (startTime <= 0f && !quiet) sfx.PlayOneShot(fillClip);
        bool released = false;
        float grid = transition.GridPixelSize;
        float alpha = transition.GridLineAlpha;
        float fillEnd = transition.BlendStart;
        float releaseStart = transition.BlendEnd;
        float time = startTime;

        // CameraController.Transition과 같은 순서로 시간을 더해 투영 전환 시점과 맞춘다.
        while (time < transition.Duration)
        {
            time += Time.deltaTime;
            Vector3 center = cam.WorldToViewportPoint(waveTarget.position);
            float maxRadius = FarthestCornerDistance(center) + Mathf.Max(grid, from, to);
            Shader.SetGlobalVector(WaveCenterId, center);

            if (time < releaseStart)
            {
                SetLayers(grid, alpha, from, 0f);
                Shader.SetGlobalFloat(WaveRadiusId, maxRadius * Mathf.Clamp01(time / fillEnd));
            }
            else
            {
                if (!released)
                {
                    released = true;
                    if (!quiet) sfx.PlayOneShot(to2D ? release2DClip : release3DClip);
                    Shader.SetGlobalFloat(PaletteBlendId, to2D ? 1f : 0f);
                }
                SetLayers(to, 0f, grid, alpha);
                float k = Mathf.InverseLerp(releaseStart, transition.Duration, time);
                Shader.SetGlobalFloat(WaveRadiusId, maxRadius * k);
            }

            yield return null;
        }

        ApplyStyle(to);
        fxRoutine = null;
    }

    // 파동이 화면을 다 덮는 순간과 채우기 끝을 맞추기 위한 값. 셰이더가 셀 중심으로 판정하므로 호출부에서 셀 한 칸을 더한다.
    private float FarthestCornerDistance(Vector2 viewportCenter)
    {
        float x = Mathf.Max(viewportCenter.x, 1f - viewportCenter.x) * cam.pixelWidth;
        float y = Mathf.Max(viewportCenter.y, 1f - viewportCenter.y) * cam.pixelHeight;
        return new Vector2(x, y).magnitude;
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
        Shader.SetGlobalFloat(PaletteBlendId, 1f);
    }
}
