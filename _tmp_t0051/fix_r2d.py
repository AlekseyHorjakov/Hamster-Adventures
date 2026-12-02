# -*- coding: utf-8 -*-
"""Правки R2 (d): камни в пределах палитры (<= #9C9C9C), осыпь умеренная и тёмная,
швы — прямые пунктирные штрихи (петли физически невозможны)."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r2.py")
s = io.open(p, encoding="utf-8").read()

# камни: серые в пределах библиотеки (#6C6C6C..#9C9C9C), 6 уровней
s = s.replace("    lum = 150.0 - 34.0*yy + 30.0*h",
              "    lum = 148.0 - 40.0*yy + 26.0*h")
s = s.replace("    GLEV = np.array([104.0, 114.0, 124.0, 134.0, 145.0, 157.0])",
              "    GLEV = np.array([100.0, 108.0, 116.0, 124.0, 133.0, 143.0])")
s = s.replace("    rgb = ramp(GRAY + [(168.0, (0xAC, 0xAC, 0xAC))], GLEV[idx])",
              "    rgb = ramp(GRAY, np.clip(GLEV[idx], 108, 156))")

# осыпь: меньше и темнее
s = s.replace("    for _ in range(rnd.randint(420, 500)):\n        sc = rnd.uniform(0.24, 0.52)",
              "    for _ in range(rnd.randint(170, 200)):\n        sc = rnd.uniform(0.20, 0.36)")
s = s.replace("        g = Image.new(\"RGBA\", (pw, ph), (0x84, 0x84, 0x84, 255))\n        g.paste(Image.new(\"RGBA\", (pw, ph), (0x6C, 0x6C, 0x6C, 255)), (0, ph//2))",
              "        g = Image.new(\"RGBA\", (pw, ph), (0x84, 0x84, 0x84, 255))\n        g.paste(Image.new(\"RGBA\", (pw, ph), (0x6C, 0x6C, 0x6C, 255)), (0, max(1, ph//3)))")

# швы: прямые пунктирные штрихи длиной 120-220 px с изломом по перпендикуляру
old = s[s.index("    strokes = 0\n    used_x = []"):s.index("    # --- кромка: корка -> поправка тона -> 9 пучков травы")]
new = '''    strokes = 0
    used_x = []
    for _ in range(300):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+12, Y_LIP-12)
        if detail[sy, sx] > -2.0: continue
        if any(abs(sx-ux) < 300 for ux in used_x): continue
        ang = rnd.uniform(-0.35, 0.35) * (1 if rnd.random() < 0.5 else -1)
        ln = rnd.uniform(120, 220)
        ex = sx + math.cos(ang)*ln; ey = sy + math.sin(ang)*ln*0.45
        if ex < 12 or ex > W-12 or ey < Y_FAR+8 or ey > Y_LIP-8: continue
        pts = []
        for i in range(5):
            t = i/4.0
            px = sx + (ex-sx)*t + rnd.uniform(-4, 4)
            py = sy + (ey-sy)*t + rnd.uniform(-3, 3) + 6*math.sin(math.pi*t)
            pts.append((px, py))
        # пунктир: 3 отрезка с разрывами 8-14 px
        od.line(pts[:2], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[2:3], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[3:], fill=HEX['outline'] + (255,), width=2)
        used_x.append(sx); strokes += 1
        if strokes >= 9: break

'''
s = s.replace(old, new)
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
