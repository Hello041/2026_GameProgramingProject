"""효과음 합성 (외부 에셋 없음). 실행: python -I gen_sfx.py <출력 폴더>"""
import sys, wave
import numpy as np

SR = 44100
out = sys.argv[1]
rng = np.random.default_rng(7)


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack=0.005, release=0.6):
    x = np.linspace(0, 1, n)
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    r = np.clip((1 - x) / release, 0, 1)
    return a * r


def square(freq, tt):
    return np.sign(np.sin(2 * np.pi * np.cumsum(np.broadcast_to(freq, tt.shape)) / SR))


def lowpass(x, k):
    return np.convolve(x, np.ones(k) / k, mode="same")


def save(name, x, gain=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    pcm = (x * 32767).astype(np.int16)
    with wave.open(f"{out}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())


# 채우기: 내려가는 스윕을 비트·샘플레이트 깎기("디지털 압축") 0.3초
tt = t(0.3)
f = np.geomspace(1400, 180, tt.size)
x = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.3 * rng.standard_normal(tt.size)
hold = np.repeat(x[::12], 12)[: tt.size]            # 샘플레이트 깎기
crush = np.round(hold * 6) / 6                      # 비트 깎기
save("SFX_DimFill", crush * env(tt.size, 0.01, 0.4), 0.55)

# 풀어내기 3D: 넓게 퍼지는 화음 + 부드러운 바람 0.6초
tt = t(0.6)
chord = sum(np.sin(2 * np.pi * fr * tt) for fr in (220, 277.2, 329.6, 440))
air = lowpass(rng.standard_normal(tt.size), 40)
x = chord * 0.25 + air * 2.0
e = np.clip(tt / 0.12, 0, 1) * np.exp(-tt * 5)
save("SFX_DimRelease3D", x * e, 0.5)

# 풀어내기 2D: 8비트 상승 아르페지오 0.18초
notes = [523.3, 659.3, 784.0, 1046.5]
x = np.concatenate([square(fr, t(0.045)) * env(int(SR * 0.045), 0.002, 0.3) for fr in notes])
save("SFX_DimRelease2D", x, 0.4)

# 막힘 경고: 낮은 사각파 두 번 0.28초
x = np.concatenate([square(110, t(0.1)) * env(int(SR * 0.1), 0.002, 0.2), np.zeros(int(SR * 0.06)),
                    square(98, t(0.12)) * env(int(SR * 0.12), 0.002, 0.3)])
save("SFX_Blocked", x, 0.45)

# 블록 긁힘: 저역 잡음 + 떨림 0.25초 (블록 이동 시간과 같음)
tt = t(0.25)
x = lowpass(rng.standard_normal(tt.size), 25) * (1 + 0.6 * np.sin(2 * np.pi * 38 * tt))
save("SFX_BlockScrape", x * env(tt.size, 0.02, 0.5), 0.6)

# 블록 멈춤: 짧은 둔탁한 쿵 0.12초
tt = t(0.12)
x = np.sin(2 * np.pi * np.geomspace(120, 55, tt.size) * tt) + 0.3 * lowpass(rng.standard_normal(tt.size), 12)
save("SFX_BlockStop", x * np.exp(-tt * 35), 0.7)
print("ok")
