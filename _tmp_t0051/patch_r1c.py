# -*- coding: utf-8 -*-
"""Патч gen_r1b -> gen_r1c: контур по отдельным комьям, мягкая тень, корка пятнами."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r1b.py")
s = io.open(p, encoding="utf-8").read()

i0 = s.index("    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True")
i1 = s.index("    # --- кромка: корка")
new = '''    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    clods = (detail > 2.0) & plane
    lab = label_mask(clods)
    sizes = np.bincount(lab.ravel())
    order = [i for i in np.argsort(sizes)[::-1] if i != 0 and 1500 < sizes[i] < 20000][:10]
    for pid in order:
        m = Image.fromarray(((lab == pid)*255).astype(np.uint8), "L")
        m = m.filter(ImageFilter.GaussianBlur(1.0)).point(lambda v: 255 if v > 128 else 0)
        ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(7)))
        ring = ring.filter(ImageFilter.GaussianBlur(0.7)).point(lambda v: 255 if v > 90 else 0)
        canvas.paste(Image.new("RGBA", (W, H), HEX['outline'] + (255,)), (0, 0), ring)

'''
s = s[:i0] + new + s[i1:]

s = s.replace("fill=HEX['shadow'] + (int(0.35*255),))", "fill=HEX['shadow'] + (int(0.30*255),))")
s = s.replace("canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(2.0)))",
              "canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))")

j0 = s.index("    ln_ = pnoise(rnd, W, kmax=17)")
j1 = s.index("    tufts = [load")
newcr = '''    ln_ = pnoise(rnd, W, kmax=17); ln2 = pnoise(rnd, W, kmax=7); ln3 = pnoise(rnd, W, kmax=31)
    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    x = rnd.randint(0, 90)
    while x < W - 40:
        wdt = rnd.randint(26, 90); hgt = rnd.randint(4, 9)
        sd.ellipse([x, rnd.randint(0, 3), x + wdt, hgt], fill=255)
        x += rnd.randint(90, 240)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.5))).astype(np.float32)/255.0
    bright = ramp_lip(np.full((LIP, W), 92.0))
    crust = crust*(1-wc[..., None]) + bright*wc[..., None]
'''
s = s[:j0] + newcr + s[j1:]
io.open(os.path.join(d, "gen_r1c.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1c.py")
