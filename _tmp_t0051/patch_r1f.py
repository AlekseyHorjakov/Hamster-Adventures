# -*- coding: utf-8 -*-
"""Патч gen_r1e -> gen_r1f (чистая версия): камни — 3 тона серого + блик + контур, bbox с полями."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1e.py"), encoding="utf-8").read()

s = s.replace("(228, 106, 362, 224), 0.26", "(214, 92, 376, 238), 0.26")
s = s.replace("(313, 283, 404, 339), 0.24", "(297, 267, 420, 355), 0.24")

i0 = s.index("def stone_sprite(")
i1 = s.index("# ---------------------------------------------------------------- сборка")
new = '''def stone_sprite(mask_img, target_w, squash=0.95):
    """Силуэт камня -> 3 тона серого + блик + контур #0C0C0C (1-3 px в зависимости от размера)."""
    m = mask_img.filter(ImageFilter.GaussianBlur(0.8)).point(lambda v: 255 if v > 110 else 0)
    bb = m.getbbox()
    if bb: m = m.crop(bb)
    tw = max(14, int(target_w)); th = max(10, int(m.height*tw/max(1, m.width)*squash))
    m = m.resize((tw, th), Image.LANCZOS).point(lambda v: 255 if v > 120 else 0)
    arr = (np.asarray(m) > 127)
    rel = np.zeros(arr.shape, np.float32)
    for x in range(tw):
        col = np.where(arr[:, x])[0]
        if col.size == 0: continue
        y0, y1 = col.min(), col.max()
        span = max(1, y1 - y0)
        rel[y0:y1+1, x] = (np.arange(y0, y1+1) - y0)/span
    rgb = np.zeros((th, tw, 3), np.float32); rgb[:] = np.array(HEX['sm'], np.float32)/255.0
    rgb[rel < 0.30] = np.array(HEX['sl'], np.float32)/255.0
    rgb[rel > 0.74] = np.array(HEX['sd'], np.float32)/255.0
    spec = Image.new("L", (tw, th), 0)
    ImageDraw.Draw(spec).ellipse([tw*0.28, th*0.08, tw*0.60, th*0.32], fill=255)
    specm = np.asarray(spec.filter(ImageFilter.GaussianBlur(max(1.0, tw*0.05)))) > 110
    rgb[specm & arr] = np.array(HEX['sl'], np.float32)/255.0
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8),
                                        (arr*255).astype(np.uint8)]), "RGBA")
    k = 3 if tw >= 60 else (2 if tw >= 30 else 1)
    pad = k + 1
    out = Image.new("RGBA", (tw + 2*pad, th + 2*pad), (0, 0, 0, 0))
    out.alpha_composite(sprite, (pad, pad))
    big = m.filter(ImageFilter.MaxFilter(k*2 + 1))
    dil = Image.new("L", out.size, 0); dil.paste(big, (pad, pad))
    cur = out.getchannel("A")
    ring = ImageChops.subtract(dil, cur).point(lambda v: 255 if v > 90 else 0)
    out.paste(Image.new("RGBA", out.size, HEX['outline'] + (255,)), (0, 0), ring)
    out.putalpha(ImageChops.lighter(cur, ring))
    return out

'''
s = s[:i0] + new + s[i1:]

i0 = s.index("    def place_stone(sprite, cx, cy):")
i1 = s.index("    mids = {")
new_place = '''    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.38-ry, cx+rx, cy+sh*0.38+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        canvas.alpha_composite(sprite, (int(cx - sw/2), int(cy - sh/2)))

'''
s = s[:i0] + new_place + s[i1:]
io.open(os.path.join(d, "gen_r1f.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1f.py")
