# -*- coding: utf-8 -*-
"""Патч gen_floor_FINAL: (1) кромка без сплошной светлой линии, (2) FarShadow alpha <= 45 %."""
import io, os
d = os.path.dirname(__file__)
src = io.open(os.path.join(d, "gen_floor_FINAL.py"), encoding="utf-8").read()

# ---- (1) корка кромки: рваные пятна, а не сплошная светлая линия
old = """    # светлая корка сверху (12 px) — «наша земля» на кромке
    crust = crust_src.crop((0, 0, HW, 60)).resize((HW, 12), Image.LANCZOS)
    la = rgb_arr(crust); ll = lum(crust)
    co = np.zeros((12, HW, 3), np.float32); co[:] = col('lip')
    co[ll > 0.46] = col('base')
    co[ll < 0.28] = col('mid')
    co[ll < 0.18] = col('dark')
    lip.paste(arr_img(co), (0, 0))"""
new = """    # светлая корка сверху — рваными пятнами (без сплошной светлой линии)
    crust = crust_src.crop((0, 0, HW, 60)).resize((HW, 12), Image.LANCZOS)
    la = rgb_arr(crust); ll = lum(crust)
    co = np.zeros((12, HW, 3), np.float32); co[:] = col('mid')
    co[ll > 0.50] = col('lip')
    co[ll > 0.60] = col('lip')
    co[ll < 0.26] = col('dark')
    # рваный верх корки: местами сразу тёмный срез
    rn = pnoise(rnd, HW, kmax=21)
    for x in range(HW):
        hh = int(1 + rn[x]*5)
        co[:hh, x] = col('dark') if rn[x] < 0.45 else col('mid')
    lip.paste(arr_img(co), (0, 0))"""
assert old in src
src = src.replace(old, new)

# верх кромки: не рисуем сплошную светлую полосу
old2 = """    # верхняя граница корки: разрыв «травяной» неровностью
    for x in range(HW):
        h = int(0 + n2[x]*2)
        d.line([(x, 0), (x, h)], fill=C['lip'] + (255,))"""
new2 = """    # верхняя граница корки: пятна «сухой земли» вместо сплошной линии
    for x in range(HW):
        if n2[x] > 0.55:
            d.line([(x, 0), (x, int(n2[x]*3))], fill=C['lip'] + (255,))"""
assert old2 in src
src = src.replace(old2, new2)

# ---- (2) FarShadow: alpha строго <= 45 %
old3 = """    alpha = np.clip(alpha, 0, 1)*0.45
    a8 = (alpha*255).astype(np.uint8)"""
new3 = """    alpha = np.clip(alpha, 0, 1)*0.45                      # предел 45 % по ТЗ
    a8 = (alpha*255).astype(np.uint8)"""
assert old3 in src
src = src.replace(old3, new3)

old4 = """    d = ImageDraw.Draw(im)
    for _ in range(300):
        x = rnd.randint(0, W-1); y = rnd.randint(0, 42); r = rnd.randint(1, 4)
        d.ellipse([x, y, x+r, y+max(1, r-1)], fill=C['shd'] + (rnd.randint(110, 215),))
    return im.filter(ImageFilter.GaussianBlur(0.4))"""
new4 = """    # мелкий сор у кромки: уплотнения альфы, но не выше 45 %
    arr = np.asarray(im).copy()
    lim = int(0.45*255)
    for _ in range(320):
        x = rnd.randint(0, W-1); y = rnd.randint(0, 42); r = rnd.randint(1, 4)
        v = rnd.randint(int(0.30*255), lim)
        arr[y:y+max(1, r-1)+1, x:x+r+1, 3] = np.maximum(arr[y:y+max(1, r-1)+1, x:x+r+1, 3], v)
    im = Image.fromarray(arr, "RGBA")
    im = im.filter(ImageFilter.GaussianBlur(0.4))
    arr = np.asarray(im).copy()
    arr[..., 3] = np.minimum(arr[..., 3], lim)             # гарантия предела 45 %
    return Image.fromarray(arr, "RGBA")"""
assert old4 in src
src = src.replace(old4, new4)

io.open(os.path.join(d, "gen_floor_FINAL2.py"), "w", encoding="utf-8").write(src)
print("patched -> gen_floor_FINAL2.py")
