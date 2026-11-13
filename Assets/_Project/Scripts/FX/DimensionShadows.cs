using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 2D에서는 조명 그림자·SSAO·월드 셰이더 음영(_LightingBlend)을 끄고 3D에서는 켠다.
// 투영이 바뀌는 시점(격자에 덮인 동안)에 바꾼다.
public class DimensionShadows : MonoBehaviour, IResettable
{
    [SerializeField] private DimensionMode dimensionMode;
    [SerializeField] private DimensionTransitionConfig transition;
    [SerializeField] private Light mainLight;
    [Tooltip("PC_Renderer의 ScreenSpaceAmbientOcclusion 기능")]
    [SerializeField] private ScriptableRendererFeature ssao;

    private static readonly int LightingBlendId = Shader.PropertyToID("_LightingBlend");

    private LightShadows shadows3D;
    private bool ssaoWasActive;
    private Coroutine switchRoutine;

    private void Awake()
    {
        if (dimensionMode == null || transition == null || mainLight == null || ssao == null)
            Debug.LogError("DimensionShadows: 인스펙터 참조가 비어 있습니다.", this);

        shadows3D = mainLight.shadows == LightShadows.None ? LightShadows.Soft : mainLight.shadows;
        ssaoWasActive = ssao.isActive;
        Apply(Dimension.Mode2D);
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
        // 렌더러 기능은 에셋 값이라 플레이 모드가 끝나도 남는다. 에셋이 바뀐 채 저장되지 않게 되돌린다.
        ssao.SetActive(ssaoWasActive);
    }

    private void HandleSwitchStarted(Dimension mode, float targetZ)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = StartCoroutine(SwitchAtProjection(mode));
    }

    private IEnumerator SwitchAtProjection(Dimension mode)
    {
        // CameraController.Transition과 같은 순서로 시간을 더해 투영 전환 프레임과 맞춘다.
        float time = Time.deltaTime;
        while (time < transition.ProjectionSwitch)
        {
            yield return null;
            time += Time.deltaTime;
        }
        Apply(mode);
        switchRoutine = null;
    }

    private void Apply(Dimension mode)
    {
        bool on = mode == Dimension.Mode3D;
        mainLight.shadows = on ? shadows3D : LightShadows.None;
        ssao.SetActive(on);
        Shader.SetGlobalFloat(LightingBlendId, on ? 1f : 0f);
    }

    public void OnReset(ResetScope scope)
    {
        if (switchRoutine != null) StopCoroutine(switchRoutine);
        switchRoutine = null;
        Apply(Dimension.Mode2D);
    }
}
