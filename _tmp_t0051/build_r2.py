# -*- coding: utf-8 -*-
"""R2: собирает gen_r2.py из gen_r1_final.py.
 S1 — убрать 24-px заливку, выровнять только средний тон краёв (текстура до x=0/2047);
 B1 — убрать замкнутые кольца, оставить ОТКРЫТЫЕ швы-линии по впадинам;
 B2 — камни: 1 крупный + 2 средних + 2-3 мелких, все вне y=110..210, мягкое 6-уровневое
      шейдинг-затенение, контактная тень #240C0C α 35 % (1.35× / 0.22-0.30×), осыпь у дальней полосы.
"""
import io, os
d = os.path.dirname(__file__)
src = io.open(os.path.join(d, "gen_r1_final.py"), encoding="utf-8").read()

# ---------- A) новый stone_sprite: рельеф (эрозия) -> мягкая шкала из 6 серых
a0 = src.index("def stone_sprite(")
a1 = src.index("# ------------------------------------------------------------------ сборка")
new_stone = '''def stone_sprite(mask_img, target_w, squash=0.90):
    """Камень: силуэт -> рельеф (итеративная эрозия) -> 6 уровней серого с мягкими переходами."""
    m = mask_img.filter(ImageFilter.GaussianBlur(0.8)).point(lambda v: 255 if v > 110 else 0)
    bb = m.getbbox()
    if bb: m = m.crop(bb)
    tw = max(18, int(target_w)); th = max(12, int(m.height*tw/max(1, m.width)*squash))
    m = m.resize((tw, th), Image.LANCZOS)
    m = m.point(lambda v: 255 if v > 120 else 0)
    arr = (np.asarray(m) > 127)
    # рельеф: сколько эрозий выдерживает пиксель (0..depth)
    h = np.zeros(arr.shape, np.float32)
    cur = m
    for k in range(1, 40):
        cur = cur.filter(ImageFilter.MinFilter(3))
        c = np.asarray(cur) > 127
        if not c.any(): break
        h[c] = k
    if h.max() > 0: h /= h.max()
    yy = np.linspace(0, 1, th, dtype=np.float32)[:, None]
    # свет сверху-слева + общий рельеф
    lum = 150.0 - 34.0*yy + 30.0*h
    lum = np.asarray(Image.fromarray(np.clip(lum, 0, 255).astype(np.uint8), "L")
                     .filter(ImageFilter.GaussianBlur(0.9))).astype(np.float32)
    GLEV = np.array([104.0, 114.0, 124.0, 134.0, 145.0, 157.0])
    idx = np.abs(lum[..., None] - GLEV[None, None, :]).argmin(-1)
    rgb = ramp(GRAY + [(168.0, (0xAC, 0xAC, 0xAC))], GLEV[idx])
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8),
                                        (arr*255).astype(np.uint8)]), "RGBA")
    # мягкий край: полупрозрачный контур вместо «обводки одного веса»
    edge = Image.fromarray((arr*255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
    soft = ImageChops.subtract(sprite.getchannel("A"), edge).point(lambda v: 255 if v > 60 else 0)
    dark = Image.new("RGBA", sprite.size, HEX['sd'] + (150,))
    sprite.paste(dark, (0, 0), soft)
    return sprite

'''
src = src[:a0] + new_stone + src[a1:]

# ---------- B) края: вместо заливки — выравнивание ТОЛЬКО среднего тона (текстура остаётся)
b0 = src.index("    # --- краевые зоны 32 px: нейтральный тон (в поле luma, до квантования)")
b1 = src.index("    canvas = arr_img(quantise(np.clip(L, 44, 104))).convert(\"RGBA\")")
new_edge = '''    # --- S1: края не заливаются; выравниваем только средний тон 5-px полос (текстура до x=0/2047)
    lm = L[:, :5].mean(); rm = L[:, -5:].mean()
    dlt = (lm - rm)/2.0
    rampw = np.linspace(1.0, 0.0, 48, dtype=np.float32)
    L[:, :48] -= dlt*rampw[None, :]
    L[:, -48:] += dlt*rampw[::-1][None, :]
    # точечная правка: локальный контраст краёв не ниже медианы по полю
    med_std = float(np.median(L.std(axis=0)[48:-48]))
    for x0, x1 in ((0, 32), (W-32, W)):
        seg = L[:, x0:x1]
        sd = float(seg.std(axis=0).mean())
        if sd < med_std*0.9:
            mu, sg = seg.mean(axis=1, keepdims=True), seg.std(axis=1, keepdims=True)+1e-6
            amp = np.clip(med_std/max(sd, 1e-6), 1.0, 2.2)
            L[:, x0:x1] = mu + amp*(seg-mu)
'''
src = src[:b0] + new_edge + src[b1:]

# ---------- C) убрать финальную заливку краёв (24 px) целиком
c0 = src.index("    # --- крайние 8 px: одинаковый нейтральный тон у всех вариантов (шов <=5)")
c1 = src.index("    return arr_img(a).convert(\"RGBA\")", c0)
src = src[:c0] + src[c1:]
src = src.replace("    a = rgb_arr(canvas)\n    nrnd = random.Random(4242)\n", "")

# ---------- D) камни: 1 крупный + 2 средних + 2-3 мелких, вне y=110..210, тень под каждым
d0 = src.index("    mids = {\"A\": [120, 114, 108, 100, 92, 84],")
d1 = src.index("    # --- контур #0C0C0C 2-3 px: замкнутые кольца вокруг 12 комьев")
new_place = '''    def add_stone(target_w, band):
        """band: 'upper' (y 36..108), 'lower' (y 212..284) — центр камня и его габарит вне 110..210."""
        spr = stone_sprite(stones_lib[0], target_w, rnd.uniform(0.86, 0.96))
        if rnd.random() < 0.5: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
        sw, sh = spr.size
        for _ in range(120):
            cx = rnd.randint(80, W-80)
            if band == "upper": cy = rnd.randint(Y_FAR+6, max(Y_FAR+8, 108-sh//2))
            else: cy = rnd.randint(212+sh//2, Y_LIP-8)
            if cy - sh//2 >= 110 and cy + sh//2 <= 210:      # запретная полоса
                continue
            break
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.40-ry, cx+rx, cy+sh*0.40+ry],
                                    fill=HEX['shadow'] + (int(0.35*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.5, ry*0.55))))
        canvas.alpha_composite(spr, (int(cx-sw/2), int(cy-sh/2)))

    add_stone(rnd.randint(90, 130), rnd.choice(["upper", "lower"]))
    add_stone(rnd.randint(45, 70), "upper")
    add_stone(rnd.randint(45, 70), "lower")
    for _ in range(rnd.randint(2, 3)):
        add_stone(rnd.randint(18, 30), rnd.choice(["upper", "lower"]))

    # осыпь у дальней полосы (не в центре игровой полосы)
    scree = load("Assets/Art/Level01/Decorations/Pebbles_02.png")
    for _ in range(rnd.randint(46, 60)):
        s = rnd.uniform(0.16, 0.32)
        p = scree.resize((max(4, int(scree.width*s)), max(3, int(scree.height*s))), Image.LANCZOS)
        px = rnd.randint(6, W-20); py = rnd.randint(Y_FAR+2, 96)
        canvas.alpha_composite(p, (px, py))

'''
src = src[:d0] + new_place + src[d1:]

# ---------- E) вместо замкнутых колец — ОТКРЫТЫЕ швы по впадинам рельефа
e0 = src.index("    # --- контур #0C0C0C 2-3 px: замкнутые кольца вокруг 12 комьев")
e1 = src.index("    # --- кромка: корка -> поправка тона -> 9 пучков травы")
new_seam = '''    # --- B1: ОТКРЫТЫЕ швы между комьями (линия уходит в тон, без замыкания)
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(5.0))).astype(np.float32) - 96.0
    gy, gx = np.gradient(blur)
    od = ImageDraw.Draw(canvas)
    def walk(x, y, steps):
        pts = [(x, y)]
        for i in range(steps):
            xi, yi = int(x), int(y)
            if not (0 <= yi < H and 0 <= xi < W): break
            nx, ny = -gy[yi, xi], gx[yi, xi]
            nn = math.hypot(nx, ny) or 1.0
            nx, ny = nx/nn*7.0, ny/nn*5.0
            if i == 0 and rnd.random() < 0.5: nx, ny = -nx, -ny
            # спуск к впадине
            dx_dn = -gx[yi, xi]*0.5; dy_dn = -gy[yi, xi]*0.5
            x += nx + dx_dn; y += ny + dy_dn
            if y < Y_FAR+2 or y > Y_LIP-2: break
            pts.append((x, y))
            if i > 8 and math.hypot(x-pts[0][0], y-pts[0][1]) < 14: break   # не замыкаем
        return pts
    strokes = 0
    for _ in range(22):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+8, Y_LIP-8)
        pts = walk(sx, sy, rnd.randint(22, 40))
        if len(pts) < 8: continue
        od.line(pts, fill=HEX['outline'] + (255,), width=rnd.choice([2, 3]), joint="curve")
        strokes += 1

'''
src = src[:e0] + new_seam + src[e1:]
io.open(os.path.join(d, "gen_r2.py"), "w", encoding="utf-8").write(src)
print("built gen_r2.py")
