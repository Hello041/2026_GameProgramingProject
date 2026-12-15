using System.Collections;
using TMPro;
using UnityEngine;

// 허브 입구 → 스테이지: 화면을 어둡게 덮었다가(GameRoot가 그 사이 스테이지로 옮김) 밝히며 "Stage N" 배너를 잠깐 띄운다.
public class StageIntro : MonoBehaviour
{
    [Tooltip("화면 전체를 덮는 검은 판 (레이캐스트 끔)")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private CanvasGroup banner;
    [SerializeField] private TMP_Text bannerText;
    [Tooltip("{0} 자리에 스테이지 번호")]
    [SerializeField] private string bannerFormat = "Stage {0}";
    [Tooltip("어두워지는·밝아지는 시간 (초, 각각)")]
    [SerializeField] private float fadeTime = 0.3f;
    [Tooltip("배너가 다 보인 채 머무는 시간 (초)")]
    [SerializeField] private float bannerHold = 1.2f;
    [Tooltip("배너가 나타나고 사라지는 시간 (초, 각각)")]
    [SerializeField] private float bannerFadeTime = 0.25f;

    public float FadeTime => fadeTime;

    private void Awake()
    {
        if (fade == null || banner == null || bannerText == null)
            Debug.LogError("StageIntro: 인스펙터 참조가 비어 있습니다.", this);
        fade.alpha = 0f;
        banner.alpha = 0f;
    }

    // 덮는 중에 일시정지 → [메인으로]로 나가면 검은 판이 남지 않게 지운다.
    private void OnEnable() => GameRoot.Instance.OnStateChanged += HandleStateChanged;

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(GameState state)
    {
        if (state != GameState.Ready) return;
        StopAllCoroutines();
        fade.alpha = 0f;
        banner.alpha = 0f;
    }

    // 이 컴포넌트에서 돌려야 메인으로 나갈 때 StopAllCoroutines로 함께 멈춘다.
    public Coroutine FadeOut() => StartCoroutine(Tween(fade, 1f, fadeTime));

    // 밝히면서 배너를 띄운다. 기다리지 않아도 된다(플레이어는 바로 움직일 수 있음).
    public void Play(int stage)
    {
        StopAllCoroutines();
        bannerText.text = string.Format(bannerFormat, stage);
        StartCoroutine(Tween(fade, 0f, fadeTime));
        StartCoroutine(ShowBanner());
    }

    private IEnumerator ShowBanner()
    {
        yield return Tween(banner, 1f, bannerFadeTime);
        yield return new WaitForSeconds(bannerHold);
        yield return Tween(banner, 0f, bannerFadeTime);
    }

    private static IEnumerator Tween(CanvasGroup group, float target, float time)
    {
        float start = group.alpha;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        group.alpha = target;
    }
}
