# -*- coding: utf-8 -*-
"""T-0051 R1: замеры по ТЗ §11 (D1-D7 + приёмка R1). Методика luma = mean(RGB) (как у Art Director)."""
import os, io, sys
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
EV = os.path.join(ROOT, "Docs", "Evidence", "T-0051")
FAR, LIP = 35, 35
HEXGRAY = [(0x9C,0x9C,0x9C), (0x84,0x84,0x84), (0x6C,0x6C,0x6C)]
OUT = io.StringIO()

def say(*a):
    s = " ".join(str(x) for x in a); print(s); OUT.write(s + "\n")

def luma(a): return a.mean(-1)

def analyse(path):
    im = Image.open(path).convert("RGB")
    a = np.asarray(im).astype(np.float32)
    H, W, _ = a.shape
    L = luma(a)
    say(f"\n=== {os.path.basename(path)}  {W}x{H}")
    # --- luma по полосам
    say(f"  luma дальняя (0..34)      = {L[0:FAR].mean():.1f}   норма 58–62")
    say(f"  luma плоскость (35..284)  = {L[FAR:H-LIP].mean():.1f}   норма 74–76")
    say(f"  luma кромка (285..319)    = {L[H-LIP:H].mean():.1f}   норма 66–69")
    rows = L.mean(1)
    d = np.abs(np.diff(rows))
    i = int(d.argmax())
    say(f"  макс. скачок luma между строками = {d[i]:.2f} на y={i}->{i+1}  (норма <=6)")
    # --- зеркало (допуск 2)
    mir = np.abs(L - L[:, ::-1]) <= 2.0
    say(f"  доля зеркала x<->2047-x (допуск 2) = {mir.mean()*100:.1f} %   (норма <= 60)")
    # --- камни (серое) и контур
    plane = a[FAR:H-LIP]
    gray = np.zeros(plane.shape[:2], bool)
    for c in HEXGRAY:
        gray |= (np.abs(plane - np.array(c, np.float32)) <= 6.0).all(-1)
    say(f"  камни (серое) в плоскости = {gray.mean()*100:.2f} %   (норма 5–8)")
    out = (np.abs(plane - np.array([0x0C,0x0C,0x0C], np.float32)) <= 4.0).all(-1)
    say(f"  контур #0C0C0C в плоскости = {out.mean()*100:.2f} %   (норма 2–3)")
    # --- палитра
    hexes = {'#9C3C0C': (0x9C,0x3C,0x0C), '#6C240C': (0x6C,0x24,0x0C), '#843C0C': (0x84,0x3C,0x0C),
             '#CC540C': (0xCC,0x54,0x0C), '#B46C24': (0xB4,0x6C,0x24), '#0C0C0C': (0x0C,0x0C,0x0C)}
    shares = {}
    for name, c in hexes.items():
        m = (np.abs(plane - np.array(c, np.float32)) <= 1.5).all(-1)
        shares[name] = m.mean()*100
        say(f"  {name} в плоскости = {m.mean()*100:5.2f} %")
    ncol = len(np.unique(np.asarray(Image.open(path).convert("RGB")).reshape(-1, 3), axis=0))
    say(f"  уникальных цветов в файле = {ncol}   (норма >= 20)")
    # --- краевые зоны
    e0 = L[:, :32].mean(); e1 = L[:, -32:].mean()
    say(f"  краевые зоны: luma x=0..31 = {e0:.1f}, x=2016..2047 = {e1:.1f}, Δ = {abs(e0-e1):.2f}  (норма <=2)")
    # --- кромка: пучки травы (зелень) и яркая корка
    lip = a[H-LIP:H]
    gmask = (lip[..., 1] > lip[..., 0] + 12)
    cols = np.where(gmask.any(0))[0]
    groups = []
    if cols.size:
        st = cols[0]; prev = cols[0]
        for c in cols[1:]:
            if c - prev > 6:
                groups.append((st, prev)); st = c
            prev = c
        groups.append((st, prev))
    say(f"  пучков травы на кромке = {len(groups)}  (норма 7–9)")
    if len(groups) > 1:
        centers = [ (g[0]+g[1])//2 for g in groups ]
        steps = np.diff(centers)
        say(f"    шаг: min {steps.min()}, max {steps.max()}, медиана {int(np.median(steps))}  (норма 40–260)")
    bright = (np.abs(lip - np.array([0xB4,0x6C,0x24], np.float32)) <= 10).all(-1).any(0)
    say(f"    столбцов с коркой #B46C24 = {bright.mean()*100:.1f} %  (норма <=25)")
    return L[FAR:H-LIP].mean(), shares, ncol

def seam(paths, out):
    ims = [Image.open(p).convert("RGB") for p in paths]
    W = sum(i.width for i in ims); H = max(i.height for i in ims)
    c = Image.new("RGB", (W, H)); x = 0
    for i in ims: c.paste(i, (x, 0)); x += i.width
    c.save(out)
    a = np.asarray(c).astype(np.float32)
    say(f"\n=== SEAM TEST {W}x{H} -> {out}")
    W1 = ims[0].width
    for k in range(1, len(ims)):
        x = k*W1
        l = np.abs(a[:, x-1].mean(-1) - a[:, x].mean(-1)).mean()
        b1 = a[:, x-5:x].mean((0, 1)); b2 = a[:, x:x+5].mean((0, 1))
        say(f"  стык x={x}: |соседние колонки| = {l:.2f}, Δ среднего тона 5-px полос = {np.abs(b1-b2).max():.2f}  (норма <=5)")

if __name__ == "__main__":
    names = [f"R1_Plane_{v}.png" for v in "ABC"]
    res = {}
    for n in names:
        res[n] = analyse(os.path.join(TMP, n))
    say("\n=== различимость вариантов (luma плоскости)")
    for n, (l, s, _) in res.items():
        say(f"  {n}: {l:.1f}")
    ls = [res[n][0] for n in names]
    say(f"  A-B {abs(ls[0]-ls[1]):.2f}, A-C {abs(ls[0]-ls[2]):.2f}, B-C {abs(ls[1]-ls[2]):.2f} (C должен отличаться >=4)")
    seam([os.path.join(TMP, n) for n in names], os.path.join(TMP, "_R1_seam.png"))
    io.open(os.path.join(TMP, "_R1_measure.txt"), "w", encoding="utf-8").write(OUT.getvalue())
    print("\nsaved _tmp_t0051/_R1_measure.txt")
