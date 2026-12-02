# -*- coding: utf-8 -*-
"""Правки R2 (b): камни площе (0.50–0.62) и вписаны в полосы y=36..108 / 212..284,
швы — 8 штук далеко друг от друга (без пересечений -> без замкнутых петель)."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r2.py")
s = io.open(p, encoding="utf-8").read()

# камни: плоские, с гарантией не залезать в запретную полосу и в дальнюю/кромку
old = s[s.index("    def add_stone(target_w, band):"):s.index("    # осыпь у дальней полосы")]
new = '''    def add_stone(target_w, band, cx=None):
        spr = stone_sprite(stones_lib[0], target_w, rnd.uniform(0.50, 0.62))
        if rnd.random() < 0.5: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
        sw, sh = spr.size
        if cx is None: cx = rnd.randint(sw//2 + 16, W - sw//2 - 16)
        if band == "upper":
            cy = rnd.randint(Y_FAR + 5 + sh//2, max(Y_FAR + 6 + sh//2, 108 - sh//2))
        else:
            cy = rnd.randint(max(212 + sh//2, Y_FAR + 5 + sh//2), Y_LIP - 6 - sh//2)
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.52-ry, cx+rx, cy+sh*0.52+ry],
                                    fill=HEX['shadow'] + (int(0.35*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.5, ry*0.55))))
        canvas.alpha_composite(spr, (int(cx-sw/2), int(cy-sh/2)))
        return cx

    zones = [int(W*rnd.uniform(0.08, 0.24)), int(W*rnd.uniform(0.30, 0.46)),
             int(W*rnd.uniform(0.52, 0.68)), int(W*rnd.uniform(0.72, 0.92))]
    rnd.shuffle(zones)
    add_stone(rnd.randint(90, 130), rnd.choice(["upper", "lower"]), zones[0])
    add_stone(rnd.randint(45, 70), "upper", zones[1])
    add_stone(rnd.randint(45, 70), "lower", zones[2])
    for _ in range(rnd.randint(2, 3)):
        add_stone(rnd.randint(18, 30), rnd.choice(["upper", "lower"]), zones[3] + rnd.randint(-40, 40))

'''
s = s.replace(old, new)

# швы: 8 штук, разнесены по X, короче -> нет пересечений и петель
old_s = s[s.index("    strokes = 0\n    for _ in range(60):"):s.index("    # --- кромка: корка -> поправка тона -> 9 пучков травы")]
new_s = '''    strokes = 0
    used_x = []
    for _ in range(200):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+12, Y_LIP-12)
        if detail[sy, sx] > -2.0: continue
        if any(abs(sx-ux) < 240 for ux in used_x): continue
        pts = walk(sx, sy, rnd.randint(12, 20))
        if len(pts) < 8: continue
        xs_p = [q[0] for q in pts]; ys_p = [q[1] for q in pts]
        if max(xs_p) - min(xs_p) < 45: continue
        if max(xs_p) > W-8 or min(xs_p) < 8: continue
        od.line(pts, fill=HEX['outline'] + (255,), width=2, joint="curve")
        used_x.append(sx); strokes += 1
        if strokes >= 8: break

'''
s = s.replace(old_s, new_s)
io.open(p, "w", encoding="utf-8").write(s)

# --- замер: серое по ахроматичности (не по точным hex) + уровни по бинам luma
p2 = os.path.join(d, "measure_r2.py")
m = io.open(p2, encoding="utf-8").read()
old_m = m[m.index("    # B2: серое"):m.index("    # тень")]
new_m = '''    # B2: серое = ахроматичные пиксели (|R-G|,|G-B| малы)
    plane = a[FAR:H-LIP]
    ach = (np.abs(plane[..., 0]-plane[..., 1]) <= 9) & (np.abs(plane[..., 1]-plane[..., 2]) <= 9) \\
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
'''
m = m[:m.index("    # B2: серое")] + new_m + m[m.index("    # тень"):]
io.open(p2, "w", encoding="utf-8").write(m)
print("ok")
