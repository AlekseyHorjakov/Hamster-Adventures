# -*- coding: utf-8 -*-
"""R2-замеры: S1 (std краёв, Δ тона краёв), B1 (замкнутые кольца), B2 (камни, доминант серого,
тени), нормы luma и стык."""
import os, io
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
FAR, LIP = 35, 35
GRAYS = [(0x9C,0x9C,0x9C),(0x84,0x84,0x84),(0x6C,0x6C,0x6C),(0xAC,0xAC,0xAC)]
OUT = io.StringIO()
def say(*a):
    s = " ".join(str(x) for x in a); print(s); OUT.write(s+"\n")
def luma(a): return a.mean(-1)

def components(mask):
    """RLE-union-find: метки компонент."""
    h, w = mask.shape
    parent = {}
    def find(a):
        r = a
        while parent[r] != r: r = parent[r]
        while parent[a] != r: parent[a], a = r, parent[a]
        return r
    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb: parent[max(ra, rb)] = min(ra, rb)
    labels = np.zeros((h, w), np.int32); nxt = 1; prev = []
    for y in range(h):
        row = mask[y]; runs = []; x = 0
        while x < w:
            if row[x]:
                x0 = x
                while x < w and row[x]: x += 1
                runs.append((x0, x))
            else: x += 1
        cur = []
        for x0, x1 in runs:
            my = None
            for py0, py1, pid in prev:
                if x0 < py1 and py0 < x1:
                    if my is None: my = find(pid)
                    else: union(my, pid)
            if my is None:
                my = nxt; parent[my] = my; nxt += 1
            cur.append((x0, x1, my)); labels[y, x0:x1] = my
        prev = cur
    lut = np.zeros(nxt, np.int32)
    for i in range(1, nxt): lut[i] = find(i)
    return lut[labels]

def analyse(path):
    im = Image.open(path).convert("RGB")
    a = np.asarray(im).astype(np.float32)
    H, W, _ = a.shape
    L = luma(a)
    say(f"\n=== {os.path.basename(path)} {W}x{H}")
    # S1: текстурность краёв
    stdL = L.std(axis=0)
    say(f"  S1 std по столбцам: 0..31 = {stdL[:32].mean():.2f} (мин {stdL[:32].min():.2f}), "
        f"2016..2047 = {stdL[-32:].mean():.2f} (мин {stdL[-32:].min():.2f}); медиана по полю = {np.median(stdL):.2f}"
        f"  -> норма >=8")
    l5 = L[:, :5].mean(); r5 = L[:, -5:].mean()
    say(f"  S1 Δ среднего тона краевых 5-px полос = {abs(l5-r5):.2f}  (норма <=5); luma лев {l5:.1f}, прав {r5:.1f}")
    # B1: замкнутые кольца (#0C0C0C)
    dark = (np.abs(a - np.array([0x0C,0x0C,0x0C], np.float32)) <= 6).all(-1)
    lab = components(dark)
    sizes = np.bincount(lab.ravel())
    rings = 0; checked = 0
    for pid in range(1, len(sizes)):
        if sizes[pid] < 120: continue
        m = (lab == pid)
        ys, xs = np.where(m)
        h0, h1 = ys.min(), ys.max(); w0, w1 = xs.min(), xs.max()
        sub = m[h0:h1+1, w0:w1+1]
        # «внутренность»: заливка прямоугольника минус компонента
        inner = np.zeros_like(sub); inner[1:-1, 1:-1] = True
        holes = inner & ~sub
        if holes.sum() < 200: continue
        checked += 1
        lab_h = components(holes)
        hs = np.bincount(lab_h.ravel())
        grew = False
        for hp in range(1, len(hs)):
            if hs[hp] < 200: continue
            hm = (lab_h == hp)
            if hm.sum() < 200: continue
            inside_l = L[h0:h1+1, w0:w1+1][hm].mean()
            # фон рядом (внешняя рамка компоненты)
            pad = 14
            y0 = max(0, h0-pad); y1 = min(H, h1+pad+1); x0 = max(0, w0-pad); x1 = min(W, w1+pad+1)
            ctx = L[y0:y1, x0:x1]
            ctx_m = np.ones_like(ctx, bool)
            ctx_m[(h0-y0):(h1-y0+1), (w0-x0):(w1-x0+1)] = False
            outside_l = ctx[ctx_m].mean()
            if abs(inside_l - outside_l) <= 2.0: grew = True
        if grew: rings += 1
    say(f"  B1 замкнутых колец с внутренностью = фон(±2): {rings} из {checked} проверенных компонент (норма 0)")
    # B2: серое = ахроматичные пиксели (|R-G|,|G-B| малы)
    plane = a[FAR:H-LIP]
    ach = (np.abs(plane[..., 0]-plane[..., 1]) <= 9) & (np.abs(plane[..., 1]-plane[..., 2]) <= 9) \
          & (plane[..., 1] > 70)
    say(f"  B2 серое (ахроматичное) в плоскости = {ach.mean()*100:.2f} %  (норма 3.5–5.5)")
    gl = luma(plane)[ach]
    if gl.size:
        bins = np.histogram(gl, bins=np.arange(60, 200, 12))[0]
        bins = bins/bins.sum()*100
        say(f"  B2 доли уровней серого (бины luma 12): {[round(x,1) for x in bins if x>0]}")
        say(f"  B2 доминант уровня = {bins.max():.1f} % (норма <=45); уровней >2 % = {int((bins>2).sum())} (норма >=5)")
    band = ach[110-FAR:210-FAR]
    say(f"  B2 серое в полосе y=110..210 = {band.mean()*100:.3f} %  (должно быть ~0)")
    # тень
    sh = ((np.abs(plane - np.array([0x24,0x0C,0x0C], np.float32)) <= 26).all(-1))
    say(f"  B2 пикселей контактной тени (#240C0C ±26) в плоскости = {sh.mean()*100:.2f} %")
    # luma и профиль
    say(f"  luma дальняя = {L[:FAR].mean():.1f} (58–62), плоскость = {L[FAR:H-LIP].mean():.1f} (74–76), "
        f"кромка = {L[H-LIP:].mean():.1f} (66–69)")
    rows = L.mean(1); d = np.abs(np.diff(rows)); i = int(d.argmax())
    say(f"  макс. скачок luma между строками = {d[i]:.2f} на y={i}->{i+1} (норма <=6)")
    mir = (np.abs(L - L[:, ::-1]) <= 2).mean()*100
    say(f"  зеркало = {mir:.1f} % (норма <=60)")
    return L[FAR:H-LIP].mean()

if __name__ == "__main__":
    ims = [os.path.join(TMP, f"R2f_Plane_{v}.png") for v in "ABC"]
    ls = [analyse(p) for p in ims]
    say(f"\n=== различимость: A {ls[0]:.1f}, B {ls[1]:.1f}, C {ls[2]:.1f} -> A-C {abs(ls[0]-ls[2]):.2f}, B-C {abs(ls[1]-ls[2]):.2f} (>=4)")
    arrs = [np.asarray(Image.open(p).convert("RGB")).astype(np.float32) for p in ims]
    W = sum(x.shape[1] for x in arrs)
    cat = np.concatenate(arrs, axis=1)
    for k in (1, 2):
        x = k*2048
        b1 = cat[:, x-5:x].mean((0, 1)); b2 = cat[:, x:x+5].mean((0, 1))
        say(f"  стык x={x}: Δ среднего тона 5-px полос = {np.abs(b1-b2).max():.2f} (норма <=5)")
    Image.fromarray(cat.astype(np.uint8)).save(os.path.join(TMP, "_R2f_seam.png"))
    io.open(os.path.join(TMP, "_R2f_measure.txt"), "w", encoding="utf-8").write(OUT.getvalue())
    print("\nsaved _tmp_t0051/_R2f_measure.txt")
