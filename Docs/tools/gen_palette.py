# 2D 팔레트(24색) 만들기: 각 룸 2D 캡처(p*.png, 팔레트·픽셀화 끔)를 한 폴더에 두고 실행. python -I gen_palette.py <캡처 폴더> Assets/_Project/Textures/T_Palette2D.png
import sys, glob, numpy as np
from PIL import Image
d = sys.argv[1]
ims = [np.asarray(Image.open(f).convert("RGB"), dtype=np.float32) / 255 for f in sorted(glob.glob(d + "/p*.png"))]
px = np.concatenate([im.reshape(-1, 3) for im in ims])
g = np.sqrt(px)

def km(x, k, it=40, seed=1):
    rng = np.random.default_rng(seed); c = x[rng.choice(len(x), k, replace=False)]
    for _ in range(it):
        lab = np.argmin(((x[:, None] - c[None]) ** 2).sum(-1), 1)
        c = np.array([x[lab == i].mean(0) if (lab == i).any() else c[i] for i in range(k)])
    return c

# 18색: 전체(4픽셀마다 하나), 6색: 지형·숲·하늘과 동떨어진 선명한 색(빨강 이동·노랑 압력판·청록 유령·파랑 문)
base = km(g[::4], 18)
dist = np.min(((g[:, None] - base[None]) ** 2).sum(-1), 1)
sat = px.max(1) - px.min(1)
vivid = g[(sat > 0.4) & (dist > 0.01)]
print("vivid pixels", len(vivid))
c = np.vstack([base, km(vivid, 6)])
pal = c ** 2
pal = pal[np.argsort(pal @ [0.3, 0.59, 0.11])]
Image.fromarray((pal[None] * 255 + 0.5).astype(np.uint8)).save(sys.argv[2])
gp = np.sqrt(pal)
lab = np.concatenate([np.argmin(((g[i:i+200000, None] - gp[None]) ** 2).sum(-1), 1) for i in range(0, len(g), 200000)])
qi = pal[lab]; off = 0; outs = []
for im in ims:
    n = im.shape[0] * im.shape[1]; outs.append(qi[off:off+n].reshape(im.shape)); off += n
Image.fromarray((np.vstack([np.hstack(outs[i:i+4]) for i in range(0, 12, 4)]) * 255).astype(np.uint8)).save(d + "/sheet_q.png")
print((pal * 255).astype(int).tolist())
