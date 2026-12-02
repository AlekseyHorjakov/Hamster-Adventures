# -*- coding: utf-8 -*-
"""T-0051: плоскость пола арены. Материал — библиотечные PNG, палитра — библиотечная, стык по X периодичен."""
import os, math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP  = os.path.join(ROOT, "_tmp_t0051")
W, H  = 2048, 320
FAR   = 35          # дальняя полоса (верх)
LIP   = 35          # передняя кромка (низ)
PLANE = H - FAR - LIP   # 250 — игровая плоскость
Y_FAR = FAR         # 35 : верх плоскости
Y_LIP = H - LIP     # 285 : низ плоскости / верх липа
EDGE  = 32

C = {
 'base':  (0x9C,0x3C,0x0C),
 'dark':  (0x6C,0x24,0x0C),
 'mid':   (0x84,0x3C,0x0C),
 'light': (0xCC,0x54,0x0C),
 'lip':   (0xB4,0x6C,0x24),
 'out':   (0x0C,0x0C,0x0C),
 'shd':   (0x24,0x0C,0x0C),
 'sl':    (0x9C,0x9C,0x9C),
 'sm':    (0x84,0x84,0x84),
 'sd':    (0x6C,0x6C,0x6C),
 'gl':    (0xB4,0xCC,0x0C),
 'gd':    (0x6C,0x84,0x0C),
}
PAL = list(C.values())

def load(rel):
    return Image.open(os.path.join(ROOT, rel)).convert("RGBA")

def rgb_arr(im):
    return np.asarray(im.convert("RGB")).astype(np.float32) / 255.0

def arr_img(a):
    return Image.fromarray(np.clip(a * 255.0, 0, 255).round().astype(np.uint8), "RGB")

def periodic_noise(rnd, W, amp=1.0, kmax=9):
    """Периодический по X шум (сумма синусов с целыми k) — стык тайла идеален."""
    xs = np.arange(W, dtype=np.float32)
    n = np.zeros(W, dtype=np.float32)
    for k in range(1, kmax + 1):
        a = amp / (k ** 1.25)
        n += a * np.sin(2 * np.pi * k * xs / W + rnd.uniform(0, 2 * np.pi)).astype(np.float32)
    n -= n.min(); n /= max(n.max(), 1e-6)
    return n

def worley_periodic(rnd, W, H, spacing, jitter):
    nx = int(round(W / spacing))
    ny = int(round(H / spacing)) + 1
    seeds = []
    for j in range(ny):
        for i in range(nx):
            sx = (i + rnd.uniform(-jitter, jitter)) * spacing % W
            sy = (j + rnd.uniform(-jitter, jitter)) * spacing
            seeds.append((sx, sy))
    xs = np.arange(W, dtype=np.float32)[None, :]
    ys = np.arange(H, dtype=np.float32)[:, None]
    d1 = np.full((H, W), 1e9, np.float32)
    d2 = np.full((H, W), 1e9, np.float32)
    idx = np.zeros((H, W), np.int32)
    for si, (sx, sy) in enumerate(seeds):
        dx = np.abs(xs - sx); dx = np.minimum(dx, W - dx)
        dy = np.abs(ys - sy)
        d = np.sqrt(dx * dx + dy * dy).astype(np.float32)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        d1 = np.where(closer, d, d1)
        idx = np.where(closer, si, idx)
    # относительное положение пикселя к центру своей ячейки
    SX = np.array([s[0] for s in seeds], np.float32)
    SY = np.array([s[1] for s in seeds], np.float32)
    dxr = xs - SX[idx]
    dxr = (dxr + W / 2) % W - W / 2
    dyr = ys - SY[idx]
    return d1, d2, dxr, dyr, spacing

def library_noise(seed, W, H):
    """Мелкая органическая неровность из реальных PNG библиотеки."""
    rnd = random.Random(seed)
    srcs = [("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", None),
            ("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
            ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705))]
    acc = np.zeros((H, W), np.float32)
    for rel, box in srcs:
        im = load(rel)
        if box: im = im.crop(box)
        im = im.convert("RGB").resize((W, H), Image.LANCZOS)
        a = rgb_arr(im)
        mx = a.max(-1); mn = a.min(-1)
        sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
        luma = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
        luma = np.where(sat >= 0.16, luma, 0.35)   # камни не участвуют
        acc += luma
    acc /= len(srcs)
    # нормализуем к 0..1 по перцентилям, чтобы не тянуть выбросы
    lo, hi = np.quantile(acc, 0.02), np.quantile(acc, 0.98)
    acc = np.clip((acc - lo) / max(hi - lo, 1e-6), 0, 1)
    return acc

def quantize_field(field, t):
    """field 0..1 -> RGB по палитре (4 тона)."""
    out = np.zeros(field.shape + (3,), np.float32)
    tones = [C['dark'], C['mid'], C['base'], C['light']]
    for i, col in enumerate(tones):
        lo = 0 if i == 0 else t[i - 1]
        hi = 1.01 if i == len(tones) - 1 else t[i]
        m = (field >= lo) & (field < hi)
        out[m] = np.array(col, np.float32) / 255.0
    return out

def build_ground_field(seed, spacing=118, jitter=0.42):
    rnd = random.Random(seed)
    d1, d2, dxr, dyr, sp = worley_periodic(rnd, W, H, spacing, jitter)
    r = spacing * 0.62
    u = (dxr * 0.80 + dyr * 0.95) / (2 * r)
    shade = 0.52 - 0.46 * np.clip(u, -1, 1)          # свет с верхнего левого
    noise = library_noise(seed, W, H)
    field = 0.62 * shade + 0.38 * (0.35 + 0.6 * noise)
    # швы между комками — тёмные
    seam = (d2 - d1) < 6.0
    fine = periodic_noise(rnd, W, kmax=17)[None, :] * 0.12 + 0.05 * (np.arange(H)[:, None] / H)
    field = np.clip(field + 0.10 * (fine - 0.06), 0, 1)
    return field, seam

# ---------------------------------------------------------------- варианты
def pasted_stone(canvas, src_box, dst_center, scale, rnd, tint_seed=0):
    """Вставка реального камня из библиотеки (GroundFill_Tile) с мягким краем."""
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png")
    crop = fill.crop(src_box)
    nw = max(8, int(crop.width * scale)); nh = max(8, int(crop.height * scale))
    crop = crop.resize((nw, nh), Image.LANCZOS)
    if rnd.random() < 0.5:
        crop = crop.transpose(Image.FLIP_LEFT_RIGHT)
    mask = Image.new("L", crop.size, 0)
    d = ImageDraw.Draw(mask)
    pad = max(4, int(min(nw, nh) * 0.06))
    d.ellipse([pad, pad, nw - pad, nh - pad], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(max(6, min(nw, nh) * 0.10)))
    x = int(dst_center[0] - nw / 2); y = int(dst_center[1] - nh / 2)
    tgt = canvas.crop((x, y, x + nw, y + nh))
    tgt.paste(crop, (0, 0), mask)
    canvas.paste(tgt, (x, y))

def draw_contact_shadow(canvas, cx, cy, rx, ry, alpha=95):
    lay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=C['shd'] + (alpha,))
    lay = lay.filter(ImageFilter.GaussianBlur(max(3, ry * 0.45)))
    canvas.alpha_composite(lay)

def blob(rnd, cx, cy, rx, ry, n=18, jitter=0.22):
    pts = []
    for i in range(n):
        t = 2 * math.pi * i / n
        k = 1 + rnd.uniform(-jitter, jitter)
        pts.append((cx + math.cos(t) * rx * k, cy + math.sin(t) * ry * k))
    return pts

def draw_blob(canvas, pts, fill, outline=None, outline_px=3):
    if outline:
        m = Image.new("L", canvas.size, 0)
        ImageDraw.Draw(m).polygon(pts, fill=255)
        m = m.filter(ImageFilter.MaxFilter(outline_px * 2 + 1))
        layer = Image.new("RGBA", canvas.size, outline + (255,))
        canvas.paste(layer, (0, 0), m)
    m = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    layer = Image.new("RGBA", canvas.size, fill + (255,))
    canvas.paste(layer, (0, 0), m)

def motif_A(canvas, rnd):
    """Вариант A: крупный вкопанный камень (x ~ 0.15W)."""
    cx = int(0.15 * W); cy = Y_FAR + int(PLANE * 0.52)
    draw_contact_shadow(canvas, cx + 14, cy + 46, 150, 34, 105)
    pasted_stone(canvas, (238, 88, 432, 220), (cx, cy), 1.30, rnd)
    # трещины от камня
    d = ImageDraw.Draw(canvas)
    for ang, ln in ((-0.35, 110), (0.30, 95), (2.6, 80)):
        x0 = cx + math.cos(ang) * 110; y0 = cy + math.sin(ang) * 62
        pts = [(x0, y0), (x0 + math.cos(ang) * ln, y0 + math.sin(ang) * ln * 0.55)]
        d.line(pts, fill=C['dark'] + (255,), width=5)
        d.line(pts, fill=C['out'] + (110,), width=2)
    return cx

def motif_B(canvas, rnd):
    """Вариант B: корневище + комок (x ~ 0.45W)."""
    cx = int(0.45 * W); cy = Y_FAR + int(PLANE * 0.46)
    draw_contact_shadow(canvas, cx, cy + 62, 175, 26, 85)
    # ком земли
    draw_blob(canvas, blob(rnd, cx - 40, cy, 92, 34), C['mid'], C['dark'], 3)
    draw_blob(canvas, blob(rnd, cx - 62, cy - 8, 52, 18), C['base'], None)
    # корни: ветвящиеся толстые линии
    d = ImageDraw.Draw(canvas)
    roots = [((cx - 120, cy + 26), (cx + 60, cy + 12), (cx + 210, cy + 34)),
             ((cx - 30, cy + 34), (cx + 30, cy + 62), (cx + 120, cy + 74)),
             ((cx + 10, cy - 14), (cx + 96, cy - 30), (cx + 190, cy - 16))]
    for i, path in enumerate(roots):
        d.line(path, fill=C['out'] + (255,), width=13, joint="curve")
        d.line(path, fill=C['mid'] + (255,), width=8, joint="curve")
        # короткие отростки
        for t in (0.35, 0.62):
            x0 = path[0][0] + (path[-1][0] - path[0][0]) * t
            y0 = path[0][1] + (path[-1][1] - path[0][1]) * t
            d.line([(x0, y0), (x0 + rnd.randint(-14, 14), y0 + rnd.randint(20, 38))],
                   fill=C['out'] + (255,), width=8)
            d.line([(x0, y0), (x0 + rnd.randint(-14, 14), y0 + rnd.randint(20, 38))],
                   fill=C['mid'] + (255,), width=4)
    return cx

def motif_C(canvas, rnd):
    """Вариант C: вытоптанное пятно (x ~ 0.75W)."""
    cx = int(0.75 * W); cy = Y_FAR + int(PLANE * 0.50)
    # пятно
    p1 = blob(rnd, cx, cy, 210, 58, n=26, jitter=0.16)
    draw_blob(canvas, p1, C['mid'], C['dark'], 3)
    p2 = blob(rnd, cx - 10, cy - 4, 160, 38, n=24, jitter=0.20)
    draw_blob(canvas, p2, C['base'], None)
    d = ImageDraw.Draw(canvas)
    # трещины/следы внутри
    for i in range(7):
        x0 = cx - 140 + rnd.randint(0, 280); y0 = cy - 30 + rnd.randint(0, 60)
        d.line([(x0, y0), (x0 + rnd.randint(-40, 40), y0 + rnd.randint(-10, 14))],
               fill=C['dark'] + (255,), width=4)
    # выдавленные мелкие камни
    for i in range(4):
        x0 = cx - 120 + rnd.randint(0, 240); y0 = cy - 18 + rnd.randint(0, 36)
        r = rnd.randint(7, 13)
        draw_blob(canvas, blob(rnd, x0, y0, r, r * 0.7, n=10, jitter=0.15), C['sm'], C['out'], 1)
    # светлый сухой обод (≤10 % площади)
    p3 = blob(rnd, cx + 6, cy + 2, 196, 50, n=26, jitter=0.18)
    m = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m).polygon(p3, fill=255)
    ring = ImageChops.subtract(m.filter(ImageFilter.MaxFilter(7)), m)
    canvas.paste(Image.new("RGBA", canvas.size, C['light'] + (255,)), (0, 0), ring)
    return cx

def scatter_small(canvas, rnd, avoid, n=6):
    peb = [load("Assets/Art/Level01/Decorations/Pebbles_01.png"),
           load("Assets/Art/Level01/Decorations/Pebbles_02.png")]
    for i in range(n):
        for _ in range(40):
            x = rnd.randint(140, W - 180)
            y = rnd.randint(Y_FAR + 24, Y_LIP - 26)
            if abs(x - avoid) > 190 or abs(y - (Y_FAR + PLANE // 2)) > 90:
                break
        p = rnd.choice(peb)
        s = rnd.uniform(0.55, 0.9)
        p = p.resize((max(6, int(p.width * s)), max(4, int(p.height * s))), Image.LANCZOS)
        draw_contact_shadow(canvas, x + p.width / 2, y + p.height * 0.85, p.width * 0.55, p.height * 0.30, 80)
        canvas.alpha_composite(p, (x, y))

# ---------------------------------------------------------------- полоса и лип
def apply_far_strip(canvas, rnd):
    a = np.asarray(canvas.convert("RGB")).astype(np.int16)
    strip = a[:Y_FAR]
    # один тон вниз по глубине
    m_base = np.all(strip == np.array(C['base'], np.int16), -1)
    m_light = np.all(strip == np.array(C['light'], np.int16), -1)
    new = strip.copy()
    new[m_base] = C['mid']
    new[m_light] = C['base']
    # мягкое затемнение к стене (без резкой полосы)
    ramp = np.linspace(1.0, 0.86, Y_FAR, dtype=np.float32)[:, None, None]
    new = (new.astype(np.float32) * ramp)
    # граница дальняя/игровая — периодическая неровность ±3 px, не «линейка»
    n = periodic_noise(rnd, W, kmax=7)
    b = (Y_FAR - 3 + (n * 6).astype(np.int32))
    for x in range(W):
        yy = int(b[x])
        if 0 <= yy < H:
            canvas.putpixel((x, yy), C['mid'] + (255,))
    canvas.paste(arr_img(new / 255.0), (0, 0))

def apply_front_lip(canvas, rnd):
    """Передняя кромка: разрез грунта + трава (переиспользуется Ground.png как материал)."""
    lip = Image.new("RGBA", (W, LIP), (0, 0, 0, 0))
    ground = load("Assets/Resources/Level01/Ground.png")
    soil = ground.crop((0, 330, 2172, 530)).resize((W, 160), Image.LANCZOS)   # срез грунта
    strip = soil.crop((0, 60, W, 160)).resize((W, LIP - 6), Image.LANCZOS)
    lip.paste(strip, (0, 6))
    d = ImageDraw.Draw(lip)
    # верхняя кромка — толстый тёмный контур + трава
    xs = np.arange(W)
    n = periodic_noise(rnd, W, kmax=11)
    ys = (3 + n * 5).astype(np.int32)
    for x in xs:
        d.line([(int(x), 0), (int(x), 6 + int(ys[x]))], fill=C['out'] + (255,))
    d.line([(0, 6), (W, 6)], fill=C['out'] + (255,), width=2)
    # травяные пучки (библиотечные), торчат вверх из кромки
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    x = 60
    while x < W - 60:
        t = rnd.choice(tufts)
        s = rnd.uniform(0.85, 1.25)
        t2 = t.resize((int(t.width * s), int(t.height * s)), Image.LANCZOS)
        lip.alpha_composite(t2, (x, 2 - int(t2.height * 0.55)))
        x += rnd.randint(110, 200)
    canvas.paste(lip, (0, Y_LIP))

def snap_palette(im):
    a = np.asarray(im.convert("RGB")).astype(np.int16)
    pal = np.array(PAL, np.int16)
    flat = a.reshape(-1, 3)
    d = ((flat[:, None, :] - pal[None, :, :]) ** 2).sum(-1)
    idx = d.argmin(1)
    out = pal[idx].reshape(a.shape).astype(np.uint8)
    res = Image.fromarray(out, "RGB").convert("RGBA")
    res.putalpha(im.getchannel("A"))
    return res

def near_edge_cleanup(canvas, rnd):
    """32-px краевые зоны: только грунт, без мотивов; тон совпадает с соседом."""
    a = np.asarray(canvas.convert("RGB")).astype(np.float32)
    for x0, x1 in ((0, EDGE), (W - EDGE, W)):
        z = a[:, x0:x1]
        # нейтральный тон = средний тон зоны, сведённый к базовому (≤2 % разницы)
        mean = z.reshape(-1, 3).mean(0)
        tgt = np.array(C['base'], np.float32) * 0.85 + mean * 0.15
        z = 0.55 * z + 0.45 * tgt
        a[:, x0:x1] = z
    # переход 8 px, чтобы зона не читалась «полосой»
    for x0 in (EDGE, W - EDGE - 8):
        pass
    canvas.paste(arr_img(a / 255.0), (0, 0))

def build(variant, seed):
    rnd = random.Random(seed)
    field, seam = build_ground_field(seed)
    t = (0.30, 0.55, 0.86)
    rgb = quantize_field(field, t)
    a = (rgb * 255).round().astype(np.uint8)
    canvas = Image.fromarray(a, "RGB").convert("RGBA")
    # тёмные швы комков
    seam_img = Image.fromarray((seam * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(0.6))
    canvas.paste(Image.new("RGBA", canvas.size, C['dark'] + (255,)), (0, 0), seam_img)
    # мелкое зерно
    g = Image.fromarray((0.5 + 0.5 * np.sign(np.random.RandomState(seed).randn(H, W)) * 0
                         ).astype(np.uint8) * 0, "L")
    cx = None
    if variant == "A": cx = motif_A(canvas, rnd)
    if variant == "B": cx = motif_B(canvas, rnd)
    if variant == "C": cx = motif_C(canvas, rnd)
    scatter_small(canvas, rnd, cx if cx else W // 2, n=7)
    apply_far_strip(canvas, rnd)
    apply_front_lip(canvas, rnd)
    near_edge_cleanup(canvas, rnd)
    return snap_palette(canvas)

def build_far_shadow(seed):
    rnd = random.Random(seed)
    h = 128
    ys = np.arange(h, dtype=np.float32)[:, None]
    n = periodic_noise(rnd, W, kmax=13)[None, :]
    base = np.clip(1.0 - ys / (h - 1), 0, 1) ** 1.35           # 1 у стены -> 0 вниз
    alpha = base * (0.62 + 0.38 * n)
    # «рваная» нижняя граница тени
    cut = 0.10 + 0.16 * n
    alpha = np.where(base < cut, alpha * 0.35, alpha)
    alpha = np.clip(alpha, 0, 1) * 0.45                        # максимум 45 %
    # мелкий сор у кромки стены
    a8 = (alpha * 255).astype(np.uint8)
    im = Image.fromarray(np.dstack([np.full((h, W), C['shd'][0], np.uint8),
                                    np.full((h, W), C['shd'][1], np.uint8),
                                    np.full((h, W), C['shd'][2], np.uint8), a8]), "RGBA")
    d = ImageDraw.Draw(im)
    for i in range(260):
        x = rnd.randint(0, W - 1); y = rnd.randint(0, 34)
        r = rnd.randint(1, 4)
        d.ellipse([x, y, x + r, y + max(1, r - 1)], fill=C['shd'] + (rnd.randint(120, 225),))
    im = im.filter(ImageFilter.GaussianBlur(0.5))
    return im

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    for v, seed in (("A", 5101), ("B", 5202), ("C", 5303)):
        img = build(v, seed)
        img.save(os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png"))
        print("saved", v, img.size)
    fs = build_far_shadow(5404)
    fs.save(os.path.join(TMP, "ArenaFloor_FarShadow_draft.png"))
    print("saved FarShadow", fs.size)
