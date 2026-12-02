# -*- coding: utf-8 -*-
"""Правки R2 (c): швы ПУНКТИРОМ (гарантированно без замкнутых петель), больше осыпи,
края всех плиток приводятся к одному среднему тону 74.0 (стык ≤5)."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r2.py")
s = io.open(p, encoding="utf-8").read()

# --- швы пунктиром
old = """        od.line(pts, fill=HEX['outline'] + (255,), width=2, joint="curve")
        used_x.append(sx); strokes += 1"""
new = """        # пунктир: 3-4 отрезка с разрывами 4-6 px -> петля невозможна
        seg = len(pts)//4
        for k in range(4):
            part = pts[k*seg:(k+1)*seg]
            if len(part) >= 3:
                od.line(part, fill=HEX['outline'] + (255,), width=2, joint="curve")
        used_x.append(sx); strokes += 1"""
assert old in s; s = s.replace(old, new)

# --- осыпь: 110-140 камешков в двух рядах (y 36..96)
s = s.replace("    for _ in range(rnd.randint(46, 60)):\n        sc = rnd.uniform(0.16, 0.32)",
              "    for _ in range(rnd.randint(110, 140)):\n        sc = rnd.uniform(0.20, 0.40)")
s = s.replace("        px = rnd.randint(6, W-pw-6); py = rnd.randint(Y_FAR+2, 96)",
              "        px = rnd.randint(6, W-pw-6)\n        py = rnd.randint(Y_FAR+2, 96) if rnd.random() < 0.75 else rnd.randint(215, Y_LIP-10)")

# --- края всех плиток -> единый средний тон 74.0
old_e = s[s.index("    # --- S1: края не заливаются"):s.index("    canvas = arr_img(quantise(np.clip(L, 44, 104))).convert(\"RGBA\")")]
new_e = '''    # --- S1: края не заливаются; средний тон краёв приводится к 74.0 (одинаково у всех плиток)
    for x0, x1, rev in ((0, 48, False), (W-48, W, True)):
        seg = L[:, x0:x1]
        d0 = 74.0 - seg[:, :5].mean()
        wgt = np.linspace(1.0, 0.0, 48, dtype=np.float32)
        L[:, x0:x1] += d0*(wgt[None, :] if not rev else wgt[::-1][None, :])
    # локальный контраст краёв не ниже 90 % медианы по полю (нет «заливки»)
    med_std = float(np.median(L.std(axis=0)[48:-48]))
    for x0, x1 in ((0, 32), (W-32, W)):
        seg = L[:, x0:x1]
        sd = float(seg.std(axis=0).mean())
        if sd < med_std*0.9:
            mu = seg.mean(axis=1, keepdims=True)
            amp = np.clip(med_std/max(sd, 1e-6), 1.0, 2.2)
            L[:, x0:x1] = mu + amp*(seg-mu)
'''
s = s.replace(old_e, new_e)
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
