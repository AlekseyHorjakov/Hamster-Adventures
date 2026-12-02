# -*- coding: utf-8 -*-
"""Патч gen_r1c -> gen_r1d: контур по СГЛАЖЕННЫМ комьям (компактные замкнутые кольца)."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1c.py"), encoding="utf-8").read()

old_start = s.index("    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True")
old_end = s.index("    # --- кромка: корка")
new = '''    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(8.0))).astype(np.float32) - 96.0
    thr = np.percentile(blur[plane], 62)
    clods = (blur > thr) & plane
    lab = label_mask(clods)
    sizes = np.bincount(lab.ravel())
    cand = [i for i in np.argsort(sizes)[::-1] if i != 0 and 2500 < sizes[i] < 30000]
    for pid in cand[:10]:
        m = Image.fromarray(((lab == pid)*255).astype(np.uint8), "L")
        m = m.filter(ImageFilter.GaussianBlur(1.4)).point(lambda v: 255 if v > 128 else 0)
        ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(7)))
        ring = ring.filter(ImageFilter.GaussianBlur(0.8)).point(lambda v: 255 if v > 90 else 0)
        canvas.paste(Image.new("RGBA", (W, H), HEX['outline'] + (255,)), (0, 0), ring)

'''
s = s[:old_start] + new + s[old_end:]
io.open(os.path.join(d, "gen_r1d.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1d.py")
