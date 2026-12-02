# -*- coding: utf-8 -*-
"""T-0051 floor generator v2.
Плоскость пола арены: комки грунта (деформированный Worley + световые кромки),
материал — библиотечные PNG (GroundFill_Tile / Ground / Ground_Tile / Pebbles / Grass_Tuft),
палитра — только библиотечная, стык по X периодичен (periodic noise + wrap в X).
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP  = os.path.join(ROOT, "_tmp_t0051")
W, H  = 2048, 320
FAR   = 35
LIP   = 35
PLANE = H - FAR - LIP
Y_FAR = FAR
Y_LIP = H - LIP
EDGE  = 32

C = {
 'base':  (0x9C,0x3C,0x0C), 'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C),
 'light': (0xCC,0x54,0x0C), 'lip':  (0xB4,0x6C,0x24), 'out': (0x0C,0x0C,0x0C),
 'shd':   (0x24,0x0C,0x0C), 'sl':   (0x9C,0x9C,0x9C), 'sm':  (0x84,0x84,0x84),
 'sd':    (0x6C,0x6C,0x6C), 'gl':   (0xB4,0xCC,0x0C), 'gd':  (0x6C,0x84,0x0C),
}
PAL = list(C.values())

def load(rel):
    return Image.open(os.path.join(ROOT, rel)).convert("RGBA")

def rgb_arr(im):
    return np.asarray(im.convert("RGB")).astype(np.float32) / 255.0

def arr_img(a):
    return Image.fromarray(np.clip(a * 255.0, 0, 255).round().astype(np.uint8), "RGB")

def pnoise(rnd, n=W, kmax=9, amp=1.0):
    xs = np.arange(n, dtype=np.float32)
    out = np.zeros(n, dtype=np.float32)
    for k in range(1, kmax + 1):
        out += (amp / k ** 1.2) * np.sin(2 * np.pi * k * xs / n + rnd.uniform(0, 2 * np.pi))
    out -= out.min(); out /= max(out.max(), 1e-6)
    return out

# ------------------------------------------------------------------ поле комков
def cell_field(rnd, spacing, jitter, warp, seam_w, rim_w):
    xs = np.arange(W, dtype=np.float32)
    ys = np.arange(H, dtype=np.float32)
    wx = (pnoise(rnd, W, kmax=4) - 0.5) * 2.0 * warp
    wy = ((pnoise(rnd, W, kmax=5) - 0.5) * 2.0 * warp)[None, :] * 0.85 \
         + (np.sin(ys[:, None] / H * math.pi * 2 * 1.5 + rnd.uniform(0, 6)) * warp * 0.30)
    X = (xs[None, :] + wx[None, :]) % W
    Y = ys[:, None] + wy
    nx = int(round(W / spacing)); ny = int(round(H / spacing)) + 1
    seeds = [((i + rnd.uniform(-jitter, jitter)) * spacing % W,
              (j + rnd.uniform(-jitter, jitter)) * spacing) for j in range(ny) for i in range(nx)]
    d1 = np.full((H, W), 1e9, np.float32); d2 = np.full((H, W), 1e9, np.float32)
    idx = np.zeros((H, W), np.int32)
    for si, (sx, sy) in enumerate(seeds):
        dx = np.abs(X - sx); dx = np.minimum(dx, W - dx)
        d = np.sqrt(dx * dx + (Y - sy) ** 2).astype(np.float32)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        d1 = np.where(closer, d, d1)
        idx = np.where(closer, si, idx)
    SX = np.array([s[0] for s in seeds], np.float32); SY = np.array([s[1] for s in seeds], np.float32)
    dxr = (X - SX[idx] + W / 2) % W - W / 2
    dyr = Y - SY[idx]
    seam = (d2 - d1) < seam_w
    rimL = ((d2 - d1) < rim_w) & (dyr < 0)     # верхняя кромка комка — свет
    rimD = ((d2 - d1) < rim_w) & (dyr >= 0)    # нижняя — тень
    return d1, dxr, dyr, seam, rimL, rimD

def libnoise(W_, H_, seed=7):
    rnd = random.Random(seed)
    acc = np.zeros((H_, W_), np.float32)
    srcs = [("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", None),
            ("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
            ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705))]
    for rel, box in srcs:
        im = load(rel)
        if box: im = im.crop(box)
        im = im.convert("RGB").resize((W_, H_), Image.LANCZOS)
        a = rgb_arr(im)
        mx = a.max(-1); mn = a.min(-1)
        sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
        luma = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
        acc += np.where(sat >= 0.16, luma, 0.33)
    acc /= len(srcs)
    lo, hi = np.quantile(acc, 0.03), np.quantile(acc, 0.97)
    return np.clip((acc - lo) / max(hi - lo, 1e-6), 0, 1)

def build_plane_rgb(seed, spacing=112, jitter=0.45, warp=26, seam_w=4.4, rim=7.5):
    rnd = random.Random(seed)
    d1, dxr, dyr, seam, rimL, rimD = cell_field(rnd, spacing, jitter, warp, seam_w, rim)
    # второй, мелкий слой комков — «крошка», только мягкая модуляция тона
    d1s, dxrs, dyrs, seams, rimLs, rimDs = cell_field(random.Random(seed * 7 + 3), 46, 0.55, 14, 2.2, 4.0)
    r = spacing * 0.60
    u = (dxr * 0.72 + dyr * 0.98) / (2 * r)              # свет с верхнего левого
    shade = 0.55 - 0.42 * np.clip(u, -1, 1)
    nz = libnoise(W, H, seed)
    fld = 0.55 * shade + 0.45 * (0.28 + 0.62 * nz)
    fld += (0.06 * (pnoise(rnd, W, kmax=23)[None, :] - 0.5))
    fld += (0.05 * (pnoise(rnd, W, kmax=13)[None, :] - 0.5))
    out = np.zeros((H, W, 3), np.float32)
    t1, t2, t3 = 0.30, 0.56, 0.895                        # доли: dark/mid/base/light
    out[:] = np.array(C['base'], np.float32) / 255
    out[fld < t2] = np.array(C['mid'], np.float32) / 255
    out[fld < t1] = np.array(C['dark'], np.float32) / 255
    out[fld > t3] = np.array(C['light'], np.float32) / 255
    # световые кромки комков (тонкая полоса), тень по нижней кромке
    out[rimL] = np.array(C['light'], np.float32) / 255
    out[rimD & (fld < t2)] = np.array(C['dark'], np.float32) / 255
    out[rimD & ~(fld < t2)] = np.array(C['mid'], np.float32) / 255
    # швы
    out[seam] = np.array(C['dark'], np.float32) / 255
    # мелкая крошка: разрываем швы, чтобы не выглядели гравировкой
    out[seams & ~seam] = np.array(C['mid'], np.float32) / 255
    return out

# ------------------------------------------------------------------ мотивы
def cut_stone(bbox, scale=1.0, squash=0.86):
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png").convert("RGB")
    sub = fill.crop(bbox)
    a = np.asarray(sub).astype(np.float32) / 255.0
    mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    gray = ((sat < 0.22) & (mx > 0.28)).astype(np.uint8) * 255
    m = Image.fromarray(gray, "L").filter(ImageFilter.MaxFilter(11))
    m = m.filter(ImageFilter.GaussianBlur(1.2)).point(lambda v: 255 if v > 128 else 0)
    base = Image.new("RGBA", sub.size, (0, 0, 0, 0))
    base.paste(sub.convert("RGBA"), (0, 0), m)
    bb = base.getbbox()
    if bb: base = base.crop(bb)
    nw = max(8, int(base.width * scale)); nh = max(8, int(base.height * scale * squash))
    return base.resize((nw, nh), Image.LANCZOS)

def contact_shadow(canvas, cx, cy, rx, ry, alpha=100, blur=None):
    lay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(lay).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=C['shd'] + (alpha,))
    canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(blur or max(2.5, ry * 0.4))))

def blob(rnd, cx, cy, rx, ry, n=20, jitter=0.20):
    return [(cx + math.cos(2 * math.pi * i / n) * rx * (1 + rnd.uniform(-jitter, jitter)),
             cy + math.sin(2 * math.pi * i / n) * ry * (1 + rnd.uniform(-jitter, jitter)))
            for i in range(n)]

def draw_poly(canvas, pts, fill, outline=None, ow=3):
    if outline:
        m = Image.new("L", canvas.size, 0)
        ImageDraw.Draw(m).polygon(pts, fill=255)
        m = m.filter(ImageFilter.MaxFilter(ow * 2 + 1))
        canvas.paste(Image.new("RGBA", canvas.size, outline + (255,)), (0, 0), m)
    m = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, fill + (255,)), (0, 0), m)

def root_branch(d, rnd, x, y, ang, length, width, depth):
    if depth <= 0 or length < 9: return
    n = max(4, int(length / 7))
    pts = [(x, y)]; cx, cy, ca = x, y, ang
    for _ in range(n):
        ca += rnd.uniform(-0.22, 0.22)
        cx += math.cos(ca) * length / n
        cy += math.sin(ca) * length / n * 0.55
        pts.append((cx, cy))
    d.line(pts, fill=C['out'] + (255,), width=width + 4, joint="curve")
    d.line(pts, fill=C['dark'] + (255,), width=width, joint="curve")
    if rnd.random() < 0.85:
        root_branch(d, rnd, pts[-1][0], pts[-1][1], ang + rnd.uniform(0.25, 0.75),
                    length * 0.55, max(3, width - 3), depth - 1)
    if rnd.random() < 0.55:
        root_branch(d, rnd, cx, cy, ang - rnd.uniform(0.25, 0.7),
                    length * 0.5, max(3, width - 3), depth - 1)

def motif_A(canvas, rnd):
    cx = int(0.15 * W); cy = Y_FAR + int(PLANE * 0.55)
    st = cut_stone((248, 92, 432, 222), 1.22, 0.80)
    contact_shadow(canvas, cx + 10, cy + int(st.height * 0.42), int(st.width * 0.58),
                   int(st.height * 0.26), 105)
    canvas.alpha_composite(st, (cx - st.width // 2, cy - st.height // 2))
    d = ImageDraw.Draw(canvas)
    # трещины, расходящиеся от камня
    for ang, ln in ((-0.10, 130), (0.42, 105), (3.02, 95), (-0.62, 80)):
        x0 = cx + math.cos(ang) * (st.width * 0.48); y0 = cy + math.sin(ang) * (st.height * 0.42)
        x1 = x0 + math.cos(ang) * ln; y1 = y0 + math.sin(ang) * ln * 0.5
        d.line([(x0, y0), ((x0 + x1) / 2, (y0 + y1) / 2 - 4), (x1, y1)],
               fill=C['out'] + (255,), width=5, joint="curve")
        d.line([(x0, y0), ((x0 + x1) / 2, (y0 + y1) / 2 - 4), (x1, y1)],
               fill=C['dark'] + (255,), width=2, joint="curve")
    return cx

def motif_B(canvas, rnd):
    cx = int(0.45 * W); cy = Y_FAR + int(PLANE * 0.50)
    # приподнятый ком земли, из-под которого лезут корни
    draw_poly(canvas, blob(rnd, cx - 30, cy - 10, 96, 34), C['mid'], C['dark'], 3)
    draw_poly(canvas, blob(rnd, cx - 52, cy - 22, 54, 18), C['base'], None)
    d = ImageDraw.Draw(canvas)
    for (ox, oy, ang, ln, wd) in ((-96, 6, 0.10, 150, 10), (-20, 24, 0.55, 120, 8),
                                  (36, -8, -0.28, 140, 9), (120, 18, 0.18, 110, 7)):
        root_branch(d, rnd, cx + ox, cy + oy, ang, ln, wd, 3)
    contact_shadow(canvas, cx - 10, cy + 34, 160, 20, 70)
    return cx

def motif_C(canvas, rnd):
    cx = int(0.75 * W); cy = Y_FAR + int(PLANE * 0.52)
    p = blob(rnd, cx, cy, 208, 54, n=30, jitter=0.13)
    draw_poly(canvas, p, C['mid'], C['dark'], 3)
    draw_poly(canvas, blob(rnd, cx - 8, cy - 6, 168, 38, n=28, jitter=0.16), C['base'], None)
    d = ImageDraw.Draw(canvas)
    for _ in range(9):                     # следы/трещины утоптанного
        x0 = cx - 150 + rnd.randint(0, 300); y0 = cy - 26 + rnd.randint(0, 52)
        d.line([(x0, y0), (x0 + rnd.randint(-46, 46), y0 + rnd.randint(-8, 12))],
               fill=C['dark'] + (255,), width=4)
    for _ in range(5):                     # мелкие камни, вдавленные в грунт
        x0 = cx - 130 + rnd.randint(0, 260); y0 = cy - 16 + rnd.randint(0, 32)
        r = rnd.randint(6, 11)
        m = Image.new("L", canvas.size, 0)
        ImageDraw.Draw(m).ellipse([x0 - r, y0 - r * 0.68, x0 + r, y0 + r * 0.68], fill=255)
        canvas.paste(Image.new("RGBA", canvas.size, C['sd'] + (255,)), (0, 0), m)
        m2 = Image.new("L", canvas.size, 0)
        ImageDraw.Draw(m2).ellipse([x0 - r * 0.6, y0 - r * 0.5, x0 + r * 0.5, y0 - r * 0.05], fill=255)
        canvas.paste(Image.new("RGBA", canvas.size, C['sm'] + (255,)), (0, 0), m2)
    return cx

def scatter_pebbles(canvas, rnd, avoid_x, n=7):
    peb = [load("Assets/Art/Level01/Decorations/Pebbles_01.png"),
           load("Assets/Art/Level01/Decorations/Pebbles_02.png")]
    placed = []
    for _ in range(n):
        for _try in range(50):
            x = rnd.randint(120, W - 200); y = rnd.randint(Y_FAR + 26, Y_LIP - 30)
            if abs(x - avoid_x) > 200 and all(abs(x - px) > 150 or abs(y - py) > 46 for px, py in placed):
                break
        p = rnd.choice(peb); s = rnd.uniform(0.6, 0.95)
        p = p.resize((int(p.width * s), int(p.height * s)), Image.LANCZOS)
        contact_shadow(canvas, x + p.width / 2 + 2, y + p.height * 0.92,
                       p.width * 0.5, p.height * 0.28, 85, 3)
        canvas.alpha_composite(p, (x, y))
        placed.append((x, y))

# ------------------------------------------------------------------ полосы
def apply_far_strip(canvas, rnd):
    a = np.asarray(canvas.convert("RGB")).astype(np.int32)
    strip = a[:Y_FAR].copy()
    m_base = np.all(strip == np.array(C['base'], np.int32), -1)
    m_light = np.all(strip == np.array(C['light'], np.int32), -1)
    m_mid = np.all(strip == np.array(C['mid'], np.int32), -1)
    strip[m_base] = C['mid']; strip[m_light] = C['base']; strip[m_mid] = C['dark']
    ramp = np.linspace(1.0, 0.90, Y_FAR, dtype=np.float32)[:, None, None]
    strip = (strip * ramp)
    # граница с игровой плоскостью: периодическая неровность ±3 px + мягкий переход
    n = pnoise(rnd, W, kmax=9)
    bnd = (Y_FAR - 3 + (n * 7).astype(np.int32))
    out = a.astype(np.float32)
    for x in range(W):
        y0 = bnd[x]; y0 = int(np.clip(y0, Y_FAR - 8, Y_FAR + 4))
        out[:y0, x] = 0.55 * out[:y0, x] + 0.45 * strip[0, x]
        # 5-px сглаживание на самой границе
        for k in range(5):
            if y0 + k < H:
                w = 0.75 - 0.15 * k
                out[y0 + k, x] = (1 - w) * out[y0 + k, x] + w * strip[min(k, Y_FAR - 1), x]
    canvas.paste(arr_img(out / 255.0), (0, 0))

def apply_lip(canvas, rnd):
    ground = load("Assets/Resources/Level01/Ground.png")
    lip = Image.new("RGBA", (W, LIP), (0, 0, 0, 0))
    # разрез грунта 1:1 из библиотеки (нижняя часть Ground.png, перекрашу в палитру)
    soil = ground.crop((0, 400, 2172, 530)).resize((W, 54), Image.LANCZOS)
    soil = soil.crop((0, 20, W, 54)).resize((W, LIP), Image.LANCZOS)
    lip.paste(soil, (0, 0))
    # затемнение и уплощение тона
    a = np.asarray(lip.convert("RGB")).astype(np.float32) / 255.0
    luma = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
    out = np.full_like(a, np.array(C['dark'], np.float32) / 255)
    out[luma > 0.40] = np.array(C['mid'], np.float32) / 255
    out[luma > 0.52] = np.array(C['lip'], np.float32) / 255   # светлые фасетки склона
    out[luma < 0.16] = np.array(C['out'], np.float32) / 255
    lip.paste(arr_img(out), (0, 0))
    d = ImageDraw.Draw(lip)
    # верхний контур кромки — толстый тёмный, с периодической неровностью
    n = pnoise(rnd, W, kmax=13)
    ys = (2 + n * 4)
    for x in range(W):
        d.line([(x, 0), (x, int(2 + ys[x]))], fill=C['out'] + (255,))
    d.line([(0, 0), (W, 0)], fill=C['out'] + (255,), width=2)
    # травяные пучки из библиотеки, слегка нависают над кромкой
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    x = 120
    while x < W - 120:
        t = tufts[rnd.randint(0, 2)]; s = rnd.uniform(0.62, 0.88)
        t2 = t.resize((max(6, int(t.width * s)), max(6, int(t.height * s))), Image.LANCZOS)
        lip.alpha_composite(t2, (x, 1 - int(t2.height * 0.55)))
        x += rnd.randint(150, 265)
    canvas.paste(lip, (0, Y_LIP))

def edge_neutral(canvas):
    a = np.asarray(canvas.convert("RGB")).astype(np.float32)
    mean = a[:, :EDGE].reshape(-1, 3).mean(0)
    tgt = np.array(C['base'], np.float32) * 0.88 + mean * 0.12
    for x0, x1, ramp in ((0, EDGE, np.linspace(1.0, 0.0, EDGE)), (W - EDGE, W, np.linspace(0.0, 1.0, EDGE))):
        r = ramp[None, :, None]
        a[:, x0:x1] = a[:, x0:x1] * (1 - r * 0.55) + tgt * (r * 0.55)
    canvas.paste(arr_img(a / 255.0), (0, 0))

def snap(im):
    a = np.asarray(im.convert("RGB")).astype(np.int16)
    pal = np.array(PAL, np.int16)
    flat = a.reshape(-1, 3)
    d = ((flat[:, None, :] - pal[None, :, :]) ** 2).sum(-1)
    out = pal[d.argmin(1)].reshape(a.shape).astype(np.uint8)
    res = Image.fromarray(out, "RGB").convert("RGBA")
    res.putalpha(im.getchannel("A"))
    return res

def build(variant, seed):
    rnd = random.Random(seed)
    rgb = build_plane_rgb(seed)
    canvas = Image.fromarray((rgb * 255).round().astype(np.uint8), "RGB").convert("RGBA")
    # мелкое зерно (ломает «плоскую заливку»)
    g = (np.random.RandomState(seed).rand(H, W) > 0.90)
    canvas.paste(Image.new("RGBA", canvas.size, C['mid'] + (255,)), (0, 0),
                 Image.fromarray((g * 255).astype(np.uint8), "L"))
    cx = {"A": motif_A, "B": motif_B, "C": motif_C}[variant](canvas, rnd)
    scatter_pebbles(canvas, rnd, cx)
    apply_far_strip(canvas, rnd)
    apply_lip(canvas, rnd)
    edge_neutral(canvas)
    return snap(canvas)

def build_far_shadow(seed):
    rnd = random.Random(seed)
    h = 128
    ys = np.arange(h, dtype=np.float32)[:, None]
    n = pnoise(rnd, W, kmax=13)[None, :]
    n2 = pnoise(rnd, W, kmax=5)[None, :]
    base = np.clip(1.0 - ys / (h - 1), 0, 1) ** 1.25
    alpha = base * (0.72 + 0.28 * (0.6 * n + 0.4 * n2))
    alpha = np.where(base < 0.08 + 0.14 * n, alpha * 0.30, alpha)
    alpha = np.clip(alpha, 0, 1) * 0.45
    a8 = (alpha * 255).astype(np.uint8)
    im = Image.fromarray(np.dstack([np.full((h, W), C['shd'][0], np.uint8),
                                    np.full((h, W), C['shd'][1], np.uint8),
                                    np.full((h, W), C['shd'][2], np.uint8), a8]), "RGBA")
    d = ImageDraw.Draw(im)
    for _ in range(320):                       # мелкий сор у кромки
        x = rnd.randint(0, W - 1); y = rnd.randint(0, 40); r = rnd.randint(1, 4)
        d.ellipse([x, y, x + r, y + max(1, r - 1)], fill=C['shd'] + (rnd.randint(110, 215),))
    return im.filter(ImageFilter.GaussianBlur(0.4))

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    for v, s in (("A", 5101), ("B", 5202), ("C", 5303)):
        img = build(v, s)
        img.save(os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png")); print("saved", v, img.size)
    fs = build_far_shadow(5404)
    fs.save(os.path.join(TMP, "ArenaFloor_FarShadow_draft.png")); print("saved FarShadow", fs.size)
