using System.Collections;
using UnityEngine;

// 타이틀(Ready)과 게임 중 배경음악을 바꾼다. 곡이 바뀔 때만 잠깐 줄였다가 새 곡을 키운다.
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip titleClip;
    [SerializeField] private AudioClip gameClip;
    [Tooltip("곡이 바뀔 때 줄이고 키우는 시간 (초, 각각)")]
    [SerializeField] private float fadeTime = 0.8f;

    private float volume;
    private Coroutine fade;

    private void Awake()
    {
        if (source == null || titleClip == null || gameClip == null)
            Debug.LogError("MusicPlayer: 인스펙터 참조가 비어 있습니다.", this);
        volume = source.volume;
    }

    private void OnEnable()
    {
        GameRoot.Instance.OnStateChanged += Apply;
        Apply(GameRoot.Instance.State);
    }

    private void OnDisable()
    {
        if (GameRoot.Instance != null) GameRoot.Instance.OnStateChanged -= Apply;
    }

    private void Apply(GameState state)
    {
        AudioClip clip = state == GameState.Ready ? titleClip : gameClip;
        if (source.clip == clip && source.isPlaying) return;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeTo(clip));
    }

    // 일시정지(timeScale 0)와 상관없이 흐르게 unscaled 시간을 쓴다.
    private IEnumerator FadeTo(AudioClip clip)
    {
        if (source.isPlaying)
            for (float v = source.volume; v > 0f; v -= volume / fadeTime * Time.unscaledDeltaTime)
            {
                source.volume = v;
                yield return null;
            }
        source.clip = clip;
        source.Play();
        for (float v = 0f; v < volume; v += volume / fadeTime * Time.unscaledDeltaTime)
        {
            source.volume = v;
            yield return null;
        }
        source.volume = volume;
        fade = null;
    }
}
