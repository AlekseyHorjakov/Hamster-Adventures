# -*- coding: utf-8 -*-
"""Патч gen_floor9 -> gen_floor10: уже промоина, утоптанное пятно через сглаживание+затемнение."""
import io, os
p9 = os.path.join(os.path.dirname(__file__), "gen_floor9.py")
src = io.open(p9, encoding="utf-8").read()

src = src.replace(
    "half = (6 + 26*math.sin(math.pi*t)**0.8) * (1 + rnd.uniform(-0.12, 0.12))",
    "half = (4 + 17*math.sin(math.pi*t)**0.75) * (1 + rnd.uniform(-0.14, 0.14))")

old = """    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), m)
    # верхняя кромка — тень (контур), нижняя — свет (губа промоины)"""
new = """    canvas.paste(Image.new("RGBA", canvas.size, C['shd']+(255,)), (0, 0), m)
    d0 = ImageDraw.Draw(canvas)
    for _ in range(7):
        ex = cx-170+rnd.randint(0, 340); ey = cy+rnd.randint(-6, 8)
        rr = rnd.randint(7, 15)
        d0.ellipse([ex-rr, ey-rr*0.6, ex+rr, ey+rr*0.6], fill=C['dark']+(255,))
    # верхняя кромка — тень (контур), нижняя — свет (губа промоины)"""
assert old in src
src = src.replace(old, new)

c0 = src.index("    w = np.asarray(m).astype(np.float32)/255.0")
c1 = src.index("    # короткие трещины")
newC = """    w = np.asarray(m).astype(np.float32)/255.0            # мягкий край: сдвиг без шва
    a = rgb_arr(canvas)
    smooth = a.copy()
    for s_key, d_key in (('dark', 'mid'), ('light', 'base'), ('sl', 'sm')):   # убираем контраст комков
        smooth[np.all(np.abs(a-col(s_key)) < 1e-3, -1)] = col(d_key)
    inner = np.asarray(m.filter(ImageFilter.MinFilter(41))).astype(np.float32)/255.0
    dark = smooth.copy()
    for s_key, d_key in (('base', 'mid'), ('mid', 'dark')):
        dark[np.all(np.abs(smooth-col(s_key)) < 1e-3, -1)] = col(d_key)
    a = a*(1-w[..., None]) + smooth*w[..., None]
    a = a*(1-inner[..., None]) + dark*inner[..., None]
    canvas.paste(arr_img(a), (0, 0))
"""
src = src[:c0] + newC + src[c1:]
io.open(os.path.join(os.path.dirname(__file__), "gen_floor10.py"), "w", encoding="utf-8").write(src)
print("patched -> gen_floor10.py")
