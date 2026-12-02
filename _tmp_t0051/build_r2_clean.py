# -*- coding: utf-8 -*-
"""R2 (чистая сборка): gen_r1_final.py -> gen_r2f.py.

S1: без плоских краевых заливок — текстура до x=0/2047, средний тон краёв = 74.0 у всех плиток.
B1: без замкнутых контуров — только открытые пунктирные швы (прямые, разнесены >=300 px).
B2: 1 крупный (90–130) + 2 средних (45–70) + 2–3 мелких (18–30), все вне y=110..210,
    тень #240C0C α 35 % (1.35×/0.22–0.30×), 6 уровней серого в пределах палитры, мягкий край,
    осыпь у дальней полосы до общей доли серого 4.2 %.
"""
import io, os
d = os.path.dirname(__file__)
src = io.open(os.path.join(d, "gen_r1_final.py"), encoding="utf-8").read()

# ---------------- A) камень: рельеф + 6 уровней серого (в палитре) + мягкий край
a0 = src.index("def stone_sprite(")
a1 = src.index("# ------------------------------------------------------------------ сборка")
src = src[:a0] + '''def stone_sprite(mask_img, target_w, squash=0.90):
    """Камень: силуэт -> рельеф (эрозия) -> 6 уровней серого (#6C6C6C..#9C9C9C) с мягким краем."""
    m = mask_img.filter(ImageFilter.GaussianBlur(0.8)).point(lambda v: 255 if v > 110 else 0)
    bb = m.getbbox()
    if bb: m = m.crop(bb)
    tw = max(18, int(target_w)); th = max(12, int(m.height*tw/max(1, m.width)*squash))
    m = m.resize((tw, th), Image.LANCZOS).point(lambda v: 255 if v > 120 else 0)
    arr = (np.asarray(m) > 127)
    h = np.zeros(arr.shape, np.float32)
    cur = m
    for k in range(1, 40):
        cur = cur.filter(ImageFilter.MinFilter(3))
        c = np.asarray(cur) > 127
        if not c.any(): break
        h[c] = k
    if h.max() > 0: h /= h.max()
    yy = np.linspace(0, 1, th, dtype=np.float32)[:, None]
    lum = 156.0 - 52.0*yy + 32.0*h
    lum = np.asarray(Image.fromarray(np.clip(lum, 0, 255).astype(np.uint8), "L")
                     .filter(ImageFilter.GaussianBlur(0.9))).astype(np.float32)
    GLEV = np.array([110.0, 118.0, 126.0, 134.0, 143.0, 152.0])
    idx = np.abs(lum[..., None] - GLEV[None, None, :]).argmin(-1)
    rgb = ramp(GRAY, np.clip(GLEV[idx], 108.0, 156.0))
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8),
                                        (arr*255).astype(np.uint8)]), "RGBA")
    edge = Image.fromarray((arr*255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
    soft = ImageChops.subtract(sprite.getchannel("A"), edge).point(lambda v: 255 if v > 60 else 0)
    sprite.paste(Image.new("RGBA", sprite.size, HEX['sd'] + (150,)), (0, 0), soft)
    return sprite

''' + src[a1:]

# ---------------- B1) края: только средний тон, текстура остаётся
b0 = src.index("    # --- краевые зоны 32 px: нейтральный тон (в поле luma, до квантования)")
b1 = src.index("    canvas = arr_img(quantise(np.clip(L, 44, 104))).convert(\"RGBA\")")
src = src[:b0] + '''    # --- S1: края не заливаются; средний тон краёв приводится к 74.0 (одинаково у всех плиток)
    wgt = np.linspace(1.0, 0.0, 48, dtype=np.float32)
    L[:, :48] += (74.0 - L[:, :5].mean())*wgt[None, :]
    L[:, -48:] += (74.0 - L[:, -5:].mean())*wgt[::-1][None, :]
    med_std = float(np.median(L.std(axis=0)[48:-48]))
    for x0, x1 in ((0, 32), (W-32, W)):
        seg = L[:, x0:x1]
        sd = float(seg.std(axis=0).mean())
        if sd < med_std*0.9:
            mu = seg.mean(axis=1, keepdims=True)
            L[:, x0:x1] = mu + np.clip(med_std/max(sd, 1e-6), 1.0, 2.2)*(seg-mu)
''' + src[b1:]

# ---------------- B2) камни + осыпь (адаптивно до 4.2 % серого)
c0 = src.index("    mids = {\"A\": [120, 114, 108, 100, 92, 84],")
c1 = src.index("    # --- контур #0C0C0C 2-3 px: замкнутые кольца вокруг 12 комьев")
src = src[:c0] + '''    def add_stone(target_w, band, cx):
        spr = stone_sprite(stones_lib[0], target_w, rnd.uniform(0.50, 0.62))
        if rnd.random() < 0.5: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
        sw, sh = spr.size
        cx = max(sw//2 + 16, min(W - sw//2 - 16, cx))
        if band == "upper":
            cy = rnd.randint(Y_FAR + 5 + sh//2, max(Y_FAR + 6 + sh//2, 108 - sh//2))
        else:
            cy = rnd.randint(max(212 + sh//2, Y_FAR + 5 + sh//2), Y_LIP - 6 - sh//2)
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.52-ry, cx+rx, cy+sh*0.52+ry],
                                    fill=HEX['shadow'] + (int(0.35*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.5, ry*0.55))))
        canvas.alpha_composite(spr, (int(cx-sw/2), int(cy-sh/2)))

    zones = [int(W*rnd.uniform(0.08, 0.24)), int(W*rnd.uniform(0.30, 0.46)),
             int(W*rnd.uniform(0.52, 0.68)), int(W*rnd.uniform(0.72, 0.92))]
    rnd.shuffle(zones)
    add_stone(rnd.randint(90, 130), rnd.choice(["upper", "lower"]), zones[0])
    add_stone(rnd.randint(45, 70), "upper", zones[1])
    add_stone(rnd.randint(45, 70), "lower", zones[2])
    for _ in range(rnd.randint(2, 3)):
        add_stone(rnd.randint(18, 30), rnd.choice(["upper", "lower"]), zones[3] + rnd.randint(-40, 40))

    def gray_share():
        a2 = np.asarray(canvas.convert("RGB")).astype(np.float32)[Y_FAR:Y_LIP]
        ach = (np.abs(a2[..., 0]-a2[..., 1]) <= 9) & (np.abs(a2[..., 1]-a2[..., 2]) <= 9) & (a2[..., 1] > 70)
        return float(ach.mean())

    scree = load("Assets/Art/Level01/Decorations/Pebbles_02.png")
    added = 0
    while gray_share() < 0.042 and added < 900:
        added += 1
        sc = rnd.uniform(0.20, 0.36)
        pw = max(4, int(scree.width*sc)); ph = max(3, int(scree.height*sc))
        al = scree.getchannel("A").resize((pw, ph), Image.LANCZOS)
        g = Image.new("RGBA", (pw, ph), (0x84, 0x84, 0x84, 255))
        g.paste(Image.new("RGBA", (pw, ph), (0x6C, 0x6C, 0x6C, 255)), (0, max(1, ph//3)))
        peb = Image.new("RGBA", (pw, ph), (0, 0, 0, 0)); peb.paste(g, (0, 0), al)
        px = rnd.randint(6, W-pw-6)
        py = rnd.randint(Y_FAR+2, 96) if rnd.random() < 0.75 else rnd.randint(215, Y_LIP-10)
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([px-2, py+ph-2, px+pw+2, py+ph+2], fill=HEX['shadow'] + (70,))
        canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(1.6)))
        canvas.alpha_composite(peb, (px, py))

''' + src[c1:]

# ---------------- B1) швы: открытые пунктирные штрихи
e0 = src.index("    # --- контур #0C0C0C 2-3 px: замкнутые кольца вокруг 12 комьев")
e1 = src.index("    # --- кромка: корка -> поправка тона -> 9 пучков травы")
src = src[:e0] + '''    # --- B1: ОТКРЫТЫЕ пунктирные швы между комьями (петля невозможна)
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(5.0))).astype(np.float32) - 96.0
    od = ImageDraw.Draw(canvas)
    used_x = []
    strokes = 0
    for _ in range(300):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+12, Y_LIP-12)
        if detail[sy, sx] > -2.0: continue
        if any(abs(sx-ux) < 300 for ux in used_x): continue
        ang = rnd.uniform(-0.35, 0.35)*(1 if rnd.random() < 0.5 else -1)
        ln = rnd.uniform(120, 220)
        ex = sx + math.cos(ang)*ln; ey = sy + math.sin(ang)*ln*0.45
        if ex < 12 or ex > W-12 or ey < Y_FAR+8 or ey > Y_LIP-8: continue
        pts = []
        for i in range(5):
            t = i/4.0
            pts.append((sx + (ex-sx)*t + rnd.uniform(-4, 4),
                        sy + (ey-sy)*t + rnd.uniform(-3, 3) + 6*math.sin(math.pi*t)))
        od.line(pts[:2], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[2:3], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[3:], fill=HEX['outline'] + (255,), width=2)
        used_x.append(sx); strokes += 1
        if strokes >= 9: break

''' + src[e1:]

# ---------------- убрать финальную заливку краёв и вернуть canvas
f0 = src.index("    # --- крайние 8 px: одинаковый нейтральный тон у всех вариантов (шов <=5)")
f1 = src.index("    return arr_img(a).convert(\"RGBA\")", f0)
src = src[:f0] + src[f1:]
src = src.replace("    return arr_img(a).convert(\"RGBA\")", "    return canvas.convert(\"RGBA\")")
src = src.replace("    a = rgb_arr(canvas)\n    nrnd = random.Random(4242)\n", "")
src = src.replace('R1_Plane_', 'R2_Plane_').replace('R1_prev_', 'R2_prev_')
io.open(os.path.join(d, "gen_r2f.py"), "w", encoding="utf-8").write(src)
print("built gen_r2f.py")
