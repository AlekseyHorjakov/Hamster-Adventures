# -*- coding: utf-8 -*-
"""Замер hex по пикселям готовых PNG T-0051 (не «на глаз»)."""
import os, sys, json
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
PAL = {
 '9C3C0C (база)': (0x9C, 0x3C, 0x0C), '6C240C (тёмн.)': (0x6C, 0x24, 0x0C),
 '843C0C (сред.)': (0x84, 0x3C, 0x0C), 'CC540C (светл.)': (0xCC, 0x54, 0x0C),
 'B46C24 (лип)': (0xB4, 0x6C, 0x24), '0C0C0C (контур)': (0x0C, 0x0C, 0x0C),
 '240C0C (тень)': (0x24, 0x0C, 0x0C), '9C9C9C (камень)': (0x9C, 0x9C, 0x9C),
 '848484 (камень)': (0x84, 0x84, 0x84), '6C6C6C (камень)': (0x6C, 0x6C, 0x6C),
 'B4CC0C (трава)': (0xB4, 0xCC, 0x0C), '6C840C (трава)': (0x6C, 0x84, 0x0C),
}
FAR, LIP = 35, 35

def band_report(path, y0, y1, label):
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im)[y0:y1, :, :]
    rgb = a[..., :3].astype(np.int32)
    alpha = a[..., 3]
    n = rgb.shape[0]*rgb.shape[1]
    print(f"  [{label}] y={y0}..{y1-1} ({y1-y0} px), прозрачных {int((alpha < 250).sum())}")
    rows = []
    for name, c in PAL.items():
        m = np.all(np.abs(rgb - np.array(c, np.int32)) <= 1, -1)
        cnt = int(m.sum())
        if cnt: rows.append((cnt/n*100.0, name, cnt))
    rows.sort(reverse=True)
    for pct, name, cnt in rows:
        print(f"    {pct:6.2f} %  #{name}   ({cnt} px)")
    other = n - sum(r[2] for r in rows)
    if other: print(f"    {other/n*100:6.2f} %  НЕ ИЗ ПАЛИТРЫ ({other} px)")
    return rows

def check(path):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    print(f"\n=== {os.path.basename(path)}  {w}x{h} ===")
    band_report(path, 0, FAR, "дальняя полоса")
    band_report(path, FAR, h-LIP, "игровая плоскость")
    band_report(path, h-LIP, h, "передняя кромка")
    band_report(path, 0, h, "вся плитка")
    a = np.asarray(im.convert("RGB")).astype(np.float32)
    col0 = a[:, 0].mean(0); colL = a[:, -1].mean(0)
    print("  шов X: средний RGB первой колонки", np.round(col0, 1),
          "| последней", np.round(colL, 1), "| Δ", np.round(np.abs(col0-colL), 1))

def seam(paths, out):
    ims = [Image.open(p).convert("RGBA") for p in paths]
    W = sum(i.width for i in ims); Hh = max(i.height for i in ims)
    canvas = Image.new("RGBA", (W, Hh))
    x = 0
    for i in ims:
        canvas.paste(i, (x, 0)); x += i.width
    canvas.convert("RGB").save(out)
    a = np.asarray(canvas.convert("RGB")).astype(np.float32)
    print(f"\n=== seam test {W}x{Hh} -> {out} ===")
    W1 = ims[0].width
    for k in range(1, len(ims)):
        x = k*W1
        d = np.abs(a[:, x-1]-a[:, x]).mean()
        print(f"  стык на x={x}: средняя разница соседних колонок {d:.2f} (0-255)")
    for k in range(len(ims)-1):
        seg = a[:, k*W1:(k+1)*W1]
        print(f"  плитка {k+1}: средний RGB", np.round(seg.reshape(-1, 3).mean(0), 1))

if __name__ == "__main__":
    TMP = os.path.join(ROOT, "_tmp_t0051")
    for v in ("A", "B", "C"):
        check(os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png"))
    fs = os.path.join(TMP, "ArenaFloor_FarShadow_draft.png")
    im = Image.open(fs).convert("RGBA"); ar = np.asarray(im)
    al = ar[..., 3]
    print(f"\n=== {os.path.basename(fs)} {im.size} ===")
    print("  alpha max %d (%.0f%%), средняя %.1f, alpha=0 %d%%" % (al.max(), al.max()/255*100,
          al.mean(), int((al == 0).mean()*100)))
    print("  цвет RGB:", np.unique(ar[al > 0][:, :3], axis=0)[:4].tolist())
    for y0, y1 in ((0, 20), (20, 60), (60, 128)):
        print(f"  средняя альфа y={y0}..{y1-1}: {al[y0:y1].mean():.1f} ({al[y0:y1].mean()/255*100:.0f}%)")
    seam([os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png") for v in ("A", "B", "C")],
         os.path.join(TMP, "_seam_draft.png"))
