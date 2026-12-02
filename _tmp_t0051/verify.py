# -*- coding: utf-8 -*-
"""T-0051: проверка готовых PNG — hex-замер по полосам, стык A+B+C, толщина шва."""
import os, io, sys
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
ARENA = os.path.join(ROOT, "Assets", "Art", "Level01", "Arena")
EV = os.path.join(ROOT, "Docs", "Evidence", "T-0051")
os.makedirs(EV, exist_ok=True)
OUT = io.StringIO()

PAL = {'#9C3C0C base': (0x9C,0x3C,0x0C), '#6C240C dark': (0x6C,0x24,0x0C),
       '#843C0C mid': (0x84,0x3C,0x0C), '#CC540C light': (0xCC,0x54,0x0C),
       '#B46C24 lip': (0xB4,0x6C,0x24), '#0C0C0C outline': (0x0C,0x0C,0x0C),
       '#240C0C shadow': (0x24,0x0C,0x0C), '#9C9C9C stone': (0x9C,0x9C,0x9C),
       '#848484 stone': (0x84,0x84,0x84), '#6C6C6C stone': (0x6C,0x6C,0x6C),
       '#B4CC0C grass': (0xB4,0xCC,0x0C), '#6C840C grass': (0x6C,0x84,0x0C)}
FAR, LIP = 35, 35

def say(*a):
    s = " ".join(str(x) for x in a)
    print(s); OUT.write(s + "\n")

def bands(path):
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    a = np.asarray(im)
    rgb = a[..., :3].astype(np.int32); al = a[..., 3]
    say(f"\n=== {os.path.basename(path)}  {w}x{h}  sha256={( __import__('hashlib').sha256(open(path,'rb').read()).hexdigest())[:16]}")
    say(f"  прозрачных пикселей: {int((al<250).sum())} из {w*h} ({100-(al<250).mean()*100:.1f}% непрозрачных)")
    shares = {}
    for label, y0, y1 in (("far strip (дальняя полоса)", 0, FAR),
                          ("game plane (игровая плоскость)", FAR, h-LIP),
                          ("front lip (передняя кромка)", h-LIP, h),
                          ("вся плитка", 0, h)):
        seg = rgb[y0:y1]; n = seg.shape[0]*seg.shape[1]
        rows = []
        for name, c in PAL.items():
            m = np.all(np.abs(seg-np.array(c, np.int32)) <= 1, -1)
            if m.any(): rows.append((m.sum()/n*100, name, int(m.sum())))
        rows.sort(reverse=True)
        say(f"  [{label}] y={y0}..{y1-1}")
        for pct, name, cnt in rows:
            say(f"    {pct:6.2f}%  {name}  ({cnt} px)")
        other = n - sum(r[2] for r in rows)
        say(f"    {other/n*100:6.2f}%  НЕ ИЗ ПАЛИТРЫ  ({other} px)")
        shares[label] = rows
    # тон по глубине: средняя яркость трёх полос
    for label, y0, y1 in (("far 0..34", 0, 35), ("plane 35..284", 35, 285), ("lip 285..319", 285, 320)):
        seg = rgb[y0:y1].astype(np.float32)
        l = (0.299*seg[..., 0] + 0.587*seg[..., 1] + 0.114*seg[..., 2]).mean()
        say(f"  средняя luma [{label}] = {l:.1f}")
    c0 = rgb[:, 0].astype(np.float32).mean(0); cl = rgb[:, -1].astype(np.float32).mean(0)
    say(f"  крайние колонки: x=0 RGB {np.round(c0,1).tolist()}  x=W-1 RGB {np.round(cl,1).tolist()}"
        f"  Δ={float(np.abs(c0-cl).max()):.1f}")
    return shares

def seam(paths, out_path):
    ims = [Image.open(p).convert("RGB") for p in paths]
    W = sum(i.width for i in ims); H = max(i.height for i in ims)
    canvas = Image.new("RGB", (W, H))
    x = 0
    for i in ims:
        canvas.paste(i, (x, 0)); x += i.width
    canvas.save(out_path)
    a = np.asarray(canvas).astype(np.float32)
    say(f"\n=== SEAM TEST {W}x{H} -> {out_path}")
    W1 = ims[0].width
    for k in range(1, len(ims)):
        x = k*W1
        d = np.abs(a[:, x-1]-a[:, x]).mean()
        dn = np.abs(a[:, x-4:x+4].mean(1) - a[:, x-10:x-5].mean(1)).mean()
        say(f"  стык x={x}: |левая-правая колонка| = {d:.2f} (0-255), "
            f"разница среднего тона 5-px полос по обе стороны = {dn:.2f}")
    for k, im in enumerate(ims):
        seg = a[:, k*W1:(k+1)*W1]
        say(f"  плитка {k+1} {os.path.basename(paths[k])}: средний RGB {np.round(seg.reshape(-1,3).mean(0),1).tolist()}")
    # вертикальные швы внутри каждой плитки (заметные линии)
    say("  проверка «полос» внутри плиток: макс. скачок средней luma между соседними строками")
    for k, im in enumerate(ims):
        seg = a[:, k*W1:(k+1)*W1]
        rows = (0.299*seg[..., 0]+0.587*seg[..., 1]+0.114*seg[..., 2]).mean(1)
        d = np.abs(np.diff(rows))
        i = int(np.argmax(d))
        say(f"    плитка {k+1}: макс {d[i]:.2f} на y={i}->{i+1} (средняя luma строк {rows[i]:.1f} -> {rows[i+1]:.1f})")

def far_shadow(path):
    im = Image.open(path).convert("RGBA"); a = np.asarray(im); al = a[..., 3]
    say(f"\n=== {os.path.basename(path)}  {im.size}")
    say(f"  alpha max={al.max()} ({al.max()/255*100:.0f}%)  средняя={al.mean():.1f}  полностью прозрачных={100*(al==0).mean():.1f}%")
    cols = np.unique(a[al > 0][:, :3], axis=0)
    say(f"  уникальных RGB (alpha>0): {len(cols)}, первые: {cols[:3].tolist()}")
    for y0, y1 in ((0, 16), (16, 48), (48, 96), (96, 128)):
        say(f"  alpha y={y0}..{y1-1}: средняя {al[y0:y1].mean():.1f} ({al[y0:y1].mean()/255*100:.0f}%)")

if __name__ == "__main__":
    files = [os.path.join(ARENA, f"ArenaFloor_Plane_{v}.png") for v in "ABC"]
    for f in files: bands(f)
    far_shadow(os.path.join(ARENA, "ArenaFloor_FarShadow.png"))
    seam(files, os.path.join(EV, "floor_seam_test.png"))
    # игровой масштаб: 1 unit = 30 px -> плитка 2048 px = 20.48 unit = 614 px
    canvas = Image.open(os.path.join(EV, "floor_seam_test.png"))
    canvas.resize((614*3, 96), Image.LANCZOS).save(os.path.join(EV, "floor_game_scale_preview.png"))
    say("\n  игровой масштаб (0.3x): Docs/Evidence/T-0051/floor_game_scale_preview.png")
    io.open(os.path.join(EV, "T-0051_measure.txt"), "w", encoding="utf-8").write(OUT.getvalue())
    print("\nmeasure -> Docs/Evidence/T-0051/T-0051_measure.txt")
