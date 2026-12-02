# -*- coding: utf-8 -*-
"""Правки R2: швы по тёмным крестовинам (меньше и короче), осыпь тёмно-серая с тенями,
тень камня вынесена ниже силуэта (видно под кромкой)."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r2.py")
s = io.open(p, encoding="utf-8").read()

# --- швы: старт на тёмной впадине, спуск к темноте, меньше штрихов
old = s[s.index("    strokes = 0\n    for _ in range(22):"):s.index("    # --- кромка: корка -> поправка тона -> 9 пучков травы")]
new = '''    strokes = 0
    for _ in range(60):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+10, Y_LIP-10)
        if detail[sy, sx] > -2.0: continue                    # старт только на тёмном шве
        pts = walk(sx, sy, rnd.randint(14, 26))
        if len(pts) < 10: continue
        xs_p = [p[0] for p in pts]; ys_p = [p[1] for p in pts]
        if max(xs_p) - min(xs_p) < 40 and max(ys_p) - min(ys_p) < 18: continue
        od.line(pts, fill=HEX['outline'] + (255,), width=2, joint="curve")
        strokes += 1
        if strokes >= 12: break

'''
s = s.replace(old, new)

# --- тень камня: центр ниже, чтобы эллипс выступал под силуэтом
s = s.replace("ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.40-ry, cx+rx, cy+sh*0.40+ry],",
              "ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.52-ry, cx+rx, cy+sh*0.52+ry],")

# --- осыпь: тёмно-серый гравий с микротенью вместо светлых «чипсов»
old_sc = s[s.index("    scree = load(\"Assets/Art/Level01/Decorations/Pebbles_02.png\")"):s.index("    # --- B1: ОТКРЫТЫЕ швы")]
new_sc = '''    scree = load("Assets/Art/Level01/Decorations/Pebbles_02.png")
    for _ in range(rnd.randint(46, 60)):
        sc = rnd.uniform(0.16, 0.32)
        pw = max(4, int(scree.width*sc)); ph = max(3, int(scree.height*sc))
        al = scree.getchannel("A").resize((pw, ph), Image.LANCZOS)
        g = Image.new("RGBA", (pw, ph), (0x84, 0x84, 0x84, 255))
        g.paste(Image.new("RGBA", (pw, ph), (0x6C, 0x6C, 0x6C, 255)), (0, ph//2))
        peb = Image.new("RGBA", (pw, ph), (0, 0, 0, 0)); peb.paste(g, (0, 0), al)
        px = rnd.randint(6, W-pw-6); py = rnd.randint(Y_FAR+2, 96)
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([px-2, py+ph-2, px+pw+2, py+ph+2], fill=HEX['shadow'] + (70,))
        canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(1.6)))
        canvas.alpha_composite(peb, (px, py))

'''
s = s.replace(old_sc, new_sc)
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
