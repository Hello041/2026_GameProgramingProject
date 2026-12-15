"""잔잔한 배경음악 합성 (외부 에셋 없음, 끊김 없이 반복). 실행: python -I gen_bgm.py <출력 폴더>
게임 BGM_Calm, 타이틀 BGM_Title.
부드러운 패드 화음 4마디 진행 + 오음계 벨 선율, 70 BPM, 8마디(약 27초) 반복."""
import sys, wave
import numpy as np

SR = 32000
out = sys.argv[1]


def hz(m):
    return 440 * 2 ** ((m - 69) / 12)


def make(name, BPM, bars, chords, scale, seed, bell_chance):
    rng = np.random.default_rng(seed)
    beat = 60 / BPM
    length = int(SR * beat * 4 * bars)
    tt = np.arange(length) / SR


    mix = np.zeros(length)
    bar = int(SR * beat * 4)
    for i, ch in enumerate(chords):
        for m in ch:
            f = hz(m + 12)
            # 마디 전체를 감싸는 느린 엔벨로프. 다음 마디와 겹치게 길게 두고, 끝은 처음으로 감는다(반복 이음새 없음)
            n = int(bar * 1.6)
            seg = np.arange(n) / SR
            e = np.sin(np.pi * np.arange(n) / n) ** 2
            tone = np.sin(2 * np.pi * f * seg) + 0.25 * np.sin(2 * np.pi * f * 1.003 * seg) + 0.12 * np.sin(2 * np.pi * f * 2 * seg)
            idx = (i * bar - int(bar * 0.3) + np.arange(n)) % length
            np.add.at(mix, idx, tone * e * 0.12)

    # 오음계 벨 선율: 박마다 가끔, 화음 음에서 고름
    for b in range(bars * 4):
        if rng.random() < bell_chance:
            m = scale[rng.integers(len(scale))]
            n = int(SR * 2.5)
            seg = np.arange(n) / SR
            bell = (np.sin(2 * np.pi * hz(m) * seg) + 0.3 * np.sin(2 * np.pi * hz(m) * 3.01 * seg)) * np.exp(-seg * 2.2)
            start = int(SR * beat * b + SR * beat * 0.5 * rng.integers(2))
            np.add.at(mix, (start + np.arange(n)) % length, bell * 0.09 * np.minimum(1, seg / 0.01))

    # 낮은 베이스: 마디 첫 박 근음
    for i, ch in enumerate(chords):
        n = int(bar * 1.0)
        seg = np.arange(n) / SR
        np.add.at(mix, (i * bar + np.arange(n)) % length, np.sin(2 * np.pi * hz(ch[0]) * seg) * np.exp(-seg * 0.8) * 0.18 * np.minimum(1, seg / 0.05))

    # 부드럽게: 간단한 저역 통과 + 짧은 메아리(원형으로 감아 이음새 없음)
    k = 6
    mix = np.convolve(np.concatenate([mix[-k:], mix]), np.ones(k) / k, mode="valid")[:length]
    d = int(SR * beat * 0.75)
    mix = mix + 0.3 * np.roll(mix, d) + 0.12 * np.roll(mix, 2 * d)

    mix = mix / np.max(np.abs(mix)) * 0.6
    with wave.open(f"{out}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
    print(name, length / SR)


# 게임: Cmaj7 - Am7 - Fmaj7 - G6 (두 번), 70 BPM
make("BGM_Calm", 70, 8, [[48, 55, 59, 64], [45, 52, 55, 60], [41, 48, 52, 57], [43, 50, 55, 59]] * 2,
     [72, 74, 76, 79, 81, 84], 3, 0.45)
# 타이틀: 더 느리고 넓게, 신비한 느낌. Dm9 - B♭maj7 - Fmaj7 - C6sus (두 번), 56 BPM, 벨은 높고 드물게
make("BGM_Title", 56, 8, [[50, 57, 64, 65], [46, 53, 57, 62], [41, 48, 52, 57], [48, 55, 57, 62]] * 2,
     [74, 77, 79, 81, 84, 86], 11, 0.3)
