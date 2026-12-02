# -*- coding: utf-8 -*-
"""Патч gen_floor10 -> gen_floor11: чище камень (A), промоина в две ветви (B)."""
import io, os
d = os.path.dirname(__file__)
src = io.open(os.path.join(d, "gen_floor10.py"), encoding="utf-8").read()

# --- A: сгладить силуэт камня перед контуром
src = src.replace(
    "    M = M.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))   # закрыть дырки",
    "    M = M.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))   # закрыть дырки\n"
    "    M = M.filter(ImageFilter.GaussianBlur(2.0)).point(lambda v: 255 if v > 120 else 0)")
src = src.replace(
    "    st = boulder_sprite(1.15, 0.80)",
    "    st = boulder_sprite(1.05, 0.80)")

# --- B: две ветви промоины с комом между ними
b0 = src.index("def motif_B(")
b1 = src.index("def motif_C(")
newB = '''def _gully(canvas, rnd, cx, cy, length, maxw, tilt=0.0):
    n = 40
    top, bot = [], []
    for i in range(n+1):
        t = i/n
        x = cx - length/2 + length*t
        half = (2 + maxw*math.sin(math.pi*t)**0.7) * (1 + rnd.uniform(-0.15, 0.15))
        bend = tilt*math.sin(2*math.pi*t)
        top.append((x, cy + bend - half*0.5))
        bot.append((x, cy + bend + half*0.5))
        if t == 0: pass
    m = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m).polygon(top + bot[::-1], fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), m)
    # тёмное дно
    m2 = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m2).polygon([(x, y+3) for x, y in top] + [(x, y-2) for x, y in bot[::-1]], fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['shd']+(255,)), (0, 0), m2.filter(ImageFilter.GaussianBlur(2.5)))
    dd = ImageDraw.Draw(canvas)
    dd.line(top, fill=C['out']+(255,), width=3, joint="curve")
    dd.line([(x, y+1) for x, y in bot], fill=C['mid']+(255,), width=2, joint="curve")

def motif_B(canvas, rnd):
    """Промоина в грунте (x ~ 0.45W): две ветви, между ними ком."""
    cx, cy = int(0.45*W), Y_FAR + int(PLANE*0.50)
    _gully(canvas, rnd, cx-70, cy+2, 220, 15, tilt=6)
    _gully(canvas, rnd, cx+110, cy-4, 190, 12, tilt=-5)
    # ком земли между ветвями (разрыв трещины)
    m = Image.new("L", canvas.size, 0)
    pts = [(cx+22+math.cos(2*math.pi*i/20)*40*(1+rnd.uniform(-0.16, 0.16)),
            cy+math.sin(2*math.pi*i/20)*18*(1+rnd.uniform(-0.16, 0.16))) for i in range(20)]
    ImageDraw.Draw(m).polygon(pts, fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['base']+(255,)), (0, 0), m)
    ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(5)))
    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), ring)
    # камни у кромки
    for ox, oy, s in ((-215, -34, 0.8), (40, 34, 0.55)):
        p = load("Assets/Art/Level01/Decorations/Pebbles_01.png")
        p = p.resize((int(p.width*s), int(p.height*s)), Image.LANCZOS)
        contact_shadow(canvas, cx+ox, cy+oy+int(p.height*0.7), p.width*0.5, p.height*0.24, 85)
        canvas.alpha_composite(p, (cx+ox-int(p.width/2), cy+oy-int(p.height/2)))
    return cx

'''
src = src[:b0] + newB + src[b1:]
io.open(os.path.join(d, "gen_floor11.py"), "w", encoding="utf-8").write(src)
print("patched -> gen_floor11.py")
