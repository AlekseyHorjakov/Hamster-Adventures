# -*- coding: utf-8 -*-
"""Патч gen_r1g -> gen_r1h: камни крупнее (5-6 %), трава по всей ширине, корка стабильна, кромка 66-69."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1g.py"), encoding="utf-8").read()

# --- камни крупнее (суммарно 5-8 % серого)
s = s.replace('mids = {"A": [112, 104, 88, 78, 70], "B": [104, 96, 84, 74, 66], "C": [96, 88, 80, 72, 64]}[variant]',
              'mids = {"A": [118, 112, 106, 98, 90], "B": [112, 106, 100, 92, 84], "C": [104, 98, 92, 84, 76]}[variant]')

# --- трава: 7-9 пучков, распределены по всей ширине, случайный шаг
old_t = """    x = rnd.randint(15, 55); placed = 0
    while x < W-70 and placed < 9:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(10, 16)
        s = hgt/t.height
        t2 = t.resize((max(5, int(t.width*s)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (x, Y_LIP + 2 - int(hgt*0.45)))
        placed += 1
        x += rnd.randint(40, 260)"""
new_t = """    n_t = rnd.randint(7, 9)
    steps = [rnd.randint(40, 260) for _ in range(n_t - 1)]
    span = sum(steps)
    pos = []; cur = 0.0
    for st in steps:
        pos.append(cur); cur += st
    scale = (W - 160) / max(1.0, span)
    xs_t = [90 + p*scale for p in pos]
    xs_t.append(W - 70)
    for xt in xs_t:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(10, 16)
        sc = hgt/t.height
        t2 = t.resize((max(5, int(t.width*sc)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (int(xt), Y_LIP + 2 - int(hgt*0.45)))"""
assert old_t in s; s = s.replace(old_t, new_t)

# --- корка: стабильное число пятен на свой ГПСЧ, ярче -> кромка 66-69
old_c = """    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    x = rnd.randint(0, 90)
    while x < W - 40:
        wdt = rnd.randint(26, 90); hgt = rnd.randint(4, 9)
        sd.ellipse([x, rnd.randint(0, 3), x + wdt, hgt], fill=255)
        x += rnd.randint(90, 240)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.5))).astype(np.float32)/255.0
    bright = ramp_lip(np.full((LIP, W), 92.0))"""
new_c = """    crnd = random.Random(seed + 77)
    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    for _ in range(crnd.randint(9, 13)):
        x = crnd.randint(0, W - 120)
        wdt = crnd.randint(30, 100); hgt = crnd.randint(5, 10)
        sd.ellipse([x, crnd.randint(0, 3), x + wdt, hgt], fill=255)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32)/255.0
    bright = ramp_lip(np.full((LIP, W), 99.0))"""
assert old_c in s; s = s.replace(old_c, new_c)
io.open(os.path.join(d, "gen_r1h.py"), "w", encoding="utf-8").write(s)

# --- фикс замера: зелень по колонкам
p2 = os.path.join(d, "measure_r1.py")
m = io.open(p2, encoding="utf-8").read()
m = m.replace("    green = (greenm := (greenm if False else ((lip[...,1] > lip[...,0] + 12)))).mean(1)\n    cols = np.where(green > 0.0)[0]",
              "    gmask = (lip[..., 1] > lip[..., 0] + 12)\n    cols = np.where(gmask.any(0))[0]")
io.open(p2, "w", encoding="utf-8").write(m)
print("patched -> gen_r1h.py + measure_r1.py")
