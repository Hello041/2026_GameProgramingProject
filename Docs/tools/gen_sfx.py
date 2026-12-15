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

# --- 12-15 추가 (위 소리는 rng 순서가 같아 그대로) ---

# 스위치 켜짐: 짧은 딸깍 + 위로 두 음 0.2초
def blip(fr, sec):
    tt = t(sec)
    return (np.sin(2 * np.pi * fr * tt) + 0.3 * np.sin(4 * np.pi * fr * tt)) * np.exp(-tt * 18)

click = lowpass(rng.standard_normal(int(SR * 0.012)), 3) * np.linspace(1, 0, int(SR * 0.012))
save("SFX_SwitchOn", np.concatenate([click, blip(660, 0.07), blip(990, 0.14)]), 0.5)
# 스위치 꺼짐: 딸깍 + 아래로 두 음
save("SFX_SwitchOff", np.concatenate([click, blip(740, 0.07), blip(494, 0.14)]), 0.45)

# 허브 입구 선택: 반짝이며 올라가는 벨 아르페지오 + 위에 퍼지는 화음 0.9초
tt = t(0.9)
x = np.zeros(tt.size)
for i, fr in enumerate((523.3, 659.3, 784.0, 1046.5, 1318.5)):
    s = int(SR * 0.06 * i)
    seg = tt[: tt.size - s]
    x[s:] += (np.sin(2 * np.pi * fr * seg) + 0.4 * np.sin(2 * np.pi * fr * 2.01 * seg)) * np.exp(-seg * 6)
x += 0.35 * sum(np.sin(2 * np.pi * fr * tt) for fr in (523.3, 784.0, 1046.5)) * np.clip(tt / 0.2, 0, 1) * np.exp(-tt * 3.5)
save("SFX_StageEnter", x, 0.55)
print("ok2")

# --- 12-15 나머지 효과음 ---

# 점프: 작게 올라가는 부드러운 음 0.1초 (홀드 연속 점프로 자주 나므로 조용하게)
tt = t(0.1)
x = np.sin(2 * np.pi * np.cumsum(np.geomspace(330, 620, tt.size)) / SR) * env(tt.size, 0.004, 0.7)
save("SFX_Jump", x, 0.3)

# 착지: 짧고 둔탁한 톡 0.09초
tt = t(0.09)
x = np.sin(2 * np.pi * np.geomspace(160, 70, tt.size) * tt) + 0.5 * lowpass(rng.standard_normal(tt.size), 8)
save("SFX_Land", x * np.exp(-tt * 45), 0.45)

# 룸 이동: 옆으로 스치는 바람 0.4초 (잡음 대역을 위로 쓸어 올림)
tt = t(0.4)
noise = rng.standard_normal(tt.size)
x = sum(lowpass(noise, k) * w for k, w in ((40, 1.0), (12, 0.6), (5, 0.3)))
x *= np.sin(np.pi * np.clip(tt / 0.4, 0, 1)) ** 1.5
save("SFX_RoomTravel", x, 0.4)

# 클리어: 8비트 팡파르 1.1초 (도-미-솔-도 뒤에 화음 길게)
notes = [(523.3, 0.1), (659.3, 0.1), (784.0, 0.1), (1046.5, 0.12)]
x = np.concatenate([square(fr, t(d)) * env(int(SR * d), 0.003, 0.25) for fr, d in notes])
tt = t(0.7)
chord = sum(square(fr, tt) for fr in (523.3, 659.3, 784.0)) / 3 + 0.5 * np.sin(2 * np.pi * 1046.5 * tt)
save("SFX_Clear", np.concatenate([x, chord * np.exp(-tt * 3.2)]), 0.45)

# 이동 오브젝트 출발: 낮게 갈리는 소리 0.45초
tt = t(0.45)
x = (square(55, tt) * 0.3 + lowpass(rng.standard_normal(tt.size), 30) * 2) * (1 + 0.4 * np.sin(2 * np.pi * 22 * tt))
save("SFX_MoverMove", lowpass(x, 6) * env(tt.size, 0.05, 0.5), 0.4)

# UI 버튼: 짧은 틱 0.05초
tt = t(0.05)
save("SFX_UIClick", (np.sin(2 * np.pi * 1200 * tt) + 0.4 * square(2400, tt)) * np.exp(-tt * 90), 0.4)
print("ok3")
