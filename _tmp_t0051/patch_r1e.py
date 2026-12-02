# -*- coding: utf-8 -*-
"""Патч gen_r1d -> gen_r1e: контур — замкнутые кольца вокруг 8-12 комьев (по локальным максимумам)
плюс гарантированный контур 2-3 px по всем камням."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1d.py"), encoding="utf-8").read()

i0 = s.index("    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True")
i1 = s.index("    # --- кромка: корка")
new = '''    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    # локальные максимумы сглаженного поля = центры комьев
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(7.0))).astype(np.float32) - 96.0
    bimg = Image.fromarray(np.clip(blur*4 + 128, 0, 255).astype(np.uint8), "L")
    mx = np.asarray(bimg.filter(ImageFilter.MaxFilter(41))) == np.asarray(bimg)
    cand = np.argwhere(mx & plane & (blur > np.percentile(blur[plane], 72)))
    rnd.shuffle(cand.tolist())
    picks = []
    for cy, cx in cand:
        if all((cy-py)**2 + (cx-px)**2 > 210**2 for py, px in picks):
            picks.append((int(cy), int(cx)))
        if len(picks) >= 11: break
    od = ImageDraw.Draw(canvas)
    for (cy, cx) in picks:
        rx = rnd.uniform(34, 54); ry = rnd.uniform(20, 32)
        pts = []
        for i in range(22):
            t = 2*math.pi*i/22
            k = 1 + rnd.uniform(-0.16, 0.16)
            pts.append((cx + math.cos(t)*rx*k, cy + math.sin(t)*ry*k))
        pts.append(pts[0])
        od.line(pts, fill=HEX['outline'] + (255,), width=3, joint="curve")

'''
s = s[:i0] + new + s[i1:]

# контур по камням: гарантированный ring из альфы спрайта (dilate - mask)
old_place = """    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.36-ry, cx+rx, cy+sh*0.36+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        canvas.alpha_composite(sprite, (int(cx-sw/2), int(cy-sh/2)))"""
new_place = """    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.36-ry, cx+rx, cy+sh*0.36+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        x = int(cx - sw/2); y = int(cy - sh/2)
        canvas.alpha_composite(sprite, (x, y))
        # контур камня 2-3 px (dilate - mask)
        am = sprite.getchannel("A")
        big = am.filter(ImageFilter.MaxFilter(5))
        ring = ImageChops.subtract(big, am.point(lambda v: 255 if v > 160 else 0))
        ring = ring.point(lambda v: 255 if v > 90 else 0)
        canvas.paste(Image.new("RGBA", (sw, sh), HEX['outline'] + (255,)), (x, y), ring)"""
assert old_place in s
s = s.replace(old_place, new_place)
io.open(os.path.join(d, "gen_r1e.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1e.py")
