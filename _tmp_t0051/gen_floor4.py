# -*- coding: utf-8 -*-
"""T-0051 v4 — плоскость пола арены Hamster Adventures.

Материал: реальные библиотечные PNG (Resources/Level01/Ground.png, ModularSlices/Ground_Tile.png,
GroundFill_Tile.png, Decorations/Pebbles_01/02, Plants/Grass_Tuft_01..03), 1:1 по PPU 100,
вертикальное сжатие 0.72 (перспектива «плоскость, а не разрез»), квантование в библиотечную палитру.
Стык по X: база строится на W/2 и зеркалится -> периодичность и непрерывность на шве.
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP  = os.path.join(ROOT, "_tmp_t0051")
W, H, FAR, LIP = 2048, 320, 35, 35
HW = W // 2
PLANE = H - FAR - LIP
Y_FAR, Y_LIP = FAR, H - LIP

C = {'base': (0x9C,0x3C,0x0C), 'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C),
     'light': (0xCC,0x54,0x0C), 'lip': (0xB4,0x6C,0x24), 'out': (0x0C,0x0C,0x0C),
     'shd': (0x24,0x0C,0x0C), 'sl': (0x9C,0x9C,0x9C), 'sm': (0x84,0x84,0x84),
     'sd': (0x6C,0x6C,0x6C), 'gl': (0xB4,0xCC,0x0C), 'gd': (0x6C,0x84,0x0C)}
PAL = list(C.values())
SH = 0.72  # вертикальное сжатие материала (перспектива)

def load(rel): return Image.open(os.path.join(ROOT, rel)).convert("RGBA")
def rgb_arr(im): return np.asarray(im.convert("RGB")).astype(np.float32) / 255.0
def arr_img(a): return Image.fromarray(np.clip(a*255, 0, 255).round().astype(np.uint8), "RGB")
def col(k): return np.array(C[k], np.float32)/255.0

def pnoise(rnd, n, kmax=9):
    xs = np.arange(n, dtype=np.float32); out = np.zeros(n, np.float32)
    for k in range(1, kmax+1):
        out += np.sin(2*np.pi*k*xs/n + rnd.uniform(0, 2*np.pi)) / k**1.2
    out -= out.min(); out /= max(out.max(), 1e-6); return out

def sat_val(im):
    a = rgb_arr(im); mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
    return sat, mx

def lum(im):
    a = rgb_arr(im); return 0.299*a[..., 0] + 0.587*a[..., 1] + 0.114*a[..., 2]

# ---------------------------------------------------------------- материал грунта
SOURCES = [("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
           ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705)),
           ("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (0, 40, 520, 240))]

def soil_crops(size=224, step=48, max_per_src=12, seed=11):
    """Кропы чистого грунта: без камней, корней, травы (1:1, PPU 100)."""
    rnd = random.Random(seed); out = []
    for rel, box in SOURCES:
        im = load(rel)
        if box: im = im.crop(box)
        s, v = sat_val(im); l = lum(im); a = rgb_arr(im)
        gray = (s < 0.20) & (v > 0.25)
        green = a[..., 1] > a[..., 0]
        root = l > 0.56
        cands = []
        for y in range(0, im.height-size+1, step):
            for x in range(0, im.width-size+1, step):
                sl = np.s_[y:y+size, x:x+size]
                gf = gray[sl].mean(); rf = root[sl].mean(); grf = green[sl].mean()
                std = l[sl].std()
                if gf < 0.008 and rf < 0.002 and grf < 0.001 and 0.030 < std < 0.115:
                    cands.append((gf+rf+grf, x, y))
        rnd.shuffle(cands)
        for _, x, y in cands[:max_per_src]:
            out.append(im.crop((x, y, x+size, y+size)))
    rnd.shuffle(out)
    return out

def quilt(crops, seed, w, h, sx=152, sy=104):
    rnd = random.Random(seed)
    canvas = Image.new("RGBA", (w, h), C['base'] + (255,))
    for gy in range(-60, h+60, sy):
        for gx in range(-60, w+60, sx):
            c = rnd.choice(crops)
            c = c.resize((c.width, max(8, int(c.height*SH))), Image.LANCZOS)   # плоская перспектива
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_LEFT_RIGHT)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_TOP_BOTTOM)
            px = gx + rnd.randint(-34, 34); py = gy + rnd.randint(-26, 26)
            m = Image.new("L", c.size, 0)
            ImageDraw.Draw(m).rectangle([42, 34, c.width-42, c.height-34], fill=255)
            m = m.filter(ImageFilter.GaussianBlur(40))
            tmp = canvas.crop((px, py, px+c.width, py+c.height))
            canvas.paste(Image.composite(c, tmp, m), (px, py))
    return canvas

def palettize(im, q_dark=0.135, q_mid=0.375, q_light=0.945):
    a = rgb_arr(im); s, v = sat_val(im); l = lum(im)
    gray = s < 0.16; br = ~gray
    t1, t2, t3 = np.quantile(l[br], [q_dark, q_mid, q_light])
    out = np.zeros_like(a); out[:] = col('base')
    out[br & (l < t2)] = col('mid')
    out[br & (l < t1)] = col('dark')
    out[br & (l > t3)] = col('light')
    out[gray & (l < 0.47)] = col('sd')
    out[gray & (l >= 0.47) & (l < 0.64)] = col('sm')
    out[gray & (l >= 0.64)] = col('sl')
    img = arr_img(out).convert("RGBA")
    return img, (t1, t2, t3)

def mirror_join(half):
    full = Image.new("RGBA", (W, half.height))
    full.paste(half, (0, 0))
    full.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (HW, 0))
    return full

# ---------------------------------------------------------------- мотивы
def contact_shadow(canvas, cx, cy, rx, ry, alpha=95):
    lay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(lay).ellipse([cx-rx, cy-ry, cx+rx, cy+ry], fill=C['shd'] + (alpha,))
    canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.0, ry*0.45))))

def cut_boulder(scale=1.15, squash=0.82):
    """Камень из библиотеки: маска закрыта по дыркам, включает контур, срез по bbox."""
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png").convert("RGB")
    box = (250, 92, 436, 224)
    sub = fill.crop(box)
    a = np.asarray(sub).astype(np.float32)/255.0
    mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
    g = ((sat < 0.24) & (mx > 0.26)).astype(np.uint8)*255
    m = Image.fromarray(g, "L")
    m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))   # закрыть дырки
    m = m.filter(ImageFilter.MaxFilter(13))                                   # втянуть тёмный контур
    m = m.filter(ImageFilter.MinFilter(5))
    # только крупнейшая компонента
    arr = np.asarray(m) > 127
    lab = np.zeros(arr.shape, np.int32); cur = 0; best = (0, 0)
    from collections import deque
    for y in range(arr.shape[0]):
        for x in range(arr.shape[1]):
            if arr[y, x] and lab[y, x] == 0:
                cur += 1; q = deque([(y, x)]); lab[y, x] = cur; n = 0
                while q:
                    cy, cx = q.popleft(); n += 1
                    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                        ny, nx = cy+dy, cx+dx
                        if 0 <= ny < arr.shape[0] and 0 <= nx < arr.shape[1] and arr[ny, nx] and lab[ny, nx] == 0:
                            lab[ny, nx] = cur; q.append((ny, nx))
                if n > best[0]: best = (n, cur)
    keep = (lab == best[1])
    alpha = Image.fromarray((keep*255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(0.7))
    alpha = alpha.point(lambda x: 255 if x > 120 else 0)
    stone = Image.new("RGBA", sub.size, (0, 0, 0, 0))
    stone.paste(sub.convert("RGBA"), (0, 0), alpha)
    bb = stone.getbbox(); stone = stone.crop(bb)
    return stone.resize((max(8, int(stone.width*scale)), max(8, int(stone.height*scale*squash))), Image.LANCZOS)

def motif_A(canvas, rnd):
    cx, cy = int(0.15*W), Y_FAR + int(PLANE*0.58)
    st = cut_boulder(1.25, 0.78)
    contact_shadow(canvas, cx+8, cy+int(st.height*0.40), int(st.width*0.60), int(st.height*0.30), 110)
    canvas.alpha_composite(st, (cx-st.width//2, cy-st.height//2))
    return cx

def root_branch(d, rnd, x, y, ang, length, width, depth):
    if depth <= 0 or length < 9: return
    n = max(4, int(length/7)); pts = [(x, y)]; cx, cy, ca = x, y, ang
    for _ in range(n):
        ca += rnd.uniform(-0.20, 0.20)
        cx += math.cos(ca)*length/n; cy += math.sin(ca)*length/n*0.42
        pts.append((cx, cy))
    d.line(pts, fill=C['out']+(255,), width=width+3, joint="curve")
    d.line(pts, fill=C['dark']+(255,), width=width, joint="curve")
    hl = [(px-1, py-1) for px, py in pts]
    d.line(hl, fill=C['mid']+(255,), width=max(1, width//3), joint="curve")
    if rnd.random() < 0.85:
        root_branch(d, rnd, pts[-1][0], pts[-1][1], ang+rnd.uniform(0.25, 0.7), length*0.55, max(3, width-3), depth-1)
    if rnd.random() < 0.5:
        root_branch(d, rnd, cx, cy, ang-rnd.uniform(0.25, 0.65), length*0.5, max(3, width-3), depth-1)

def motif_B(canvas, rnd):
    cx, cy = int(0.45*W), Y_FAR + int(PLANE*0.48)
    d = ImageDraw.Draw(canvas)
    for ox, oy, ang, ln, wd in ((-84, 30, 0.10, 132, 9), (-14, 44, 0.50, 108, 8),
                                (46, 20, -0.24, 124, 8), (116, 34, 0.16, 96, 7)):
        root_branch(d, rnd, cx+ox, cy+oy, ang, ln, wd, 3)
    return cx

def motif_C(canvas, rnd):
    cx, cy = int(0.75*W), Y_FAR + int(PLANE*0.52)
    m = Image.new("L", canvas.size, 0)
    pts = [(cx + math.cos(2*math.pi*i/30)*205*(1+rnd.uniform(-0.09, 0.09)),
            cy + math.sin(2*math.pi*i/30)*52*(1+rnd.uniform(-0.11, 0.11))) for i in range(30)]
    ImageDraw.Draw(m).polygon(pts, fill=255)
    m = m.filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 110 else 0)
    canvas.paste(Image.new("RGBA", canvas.size, C['mid'] + (255,)), (0, 0), m)
    inner = m.filter(ImageFilter.MinFilter(31))
    canvas.paste(Image.new("RGBA", canvas.size, C['base'] + (255,)), (0, 0), inner)
    ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(9)))
    canvas.paste(Image.new("RGBA", canvas.size, C['dark'] + (255,)), (0, 0), ring)
    d = ImageDraw.Draw(canvas)
    for _ in range(8):
        x0 = cx-150+rnd.randint(0, 300); y0 = cy-24+rnd.randint(0, 48)
        d.line([(x0, y0), (x0+rnd.randint(-44, 44), y0+rnd.randint(-8, 10))],
               fill=C['dark']+(255,), width=4)
    return cx

def scatter_pebbles(canvas, rnd, avoid_x, n=7):
    peb = [load("Assets/Art/Level01/Decorations/Pebbles_01.png"),
           load("Assets/Art/Level01/Decorations/Pebbles_02.png")]
    placed = []
    for _ in range(n):
        for _t in range(80):
            x = rnd.randint(110, W-190); y = rnd.randint(Y_FAR+26, Y_LIP-26)
            if abs(x-avoid_x) > 210 and all(abs(x-px) > 160 or abs(y-py) > 44 for px, py in placed): break
        p = rnd.choice(peb); s = rnd.uniform(0.55, 0.9)
        p = p.resize((max(8, int(p.width*s)), max(6, int(p.height*s))), Image.LANCZOS)
        contact_shadow(canvas, x+p.width/2+2, y+p.height*0.92, p.width*0.48, p.height*0.24, 80)
        canvas.alpha_composite(p, (x, y)); placed.append((x, y))

# ---------------------------------------------------------------- полосы
def apply_far_strip(canvas, rnd):
    a = rgb_arr(canvas)
    strip = a[:Y_FAR].copy()
    for src, dst in (('base', 'mid'), ('light', 'base'), ('mid', 'dark'), ('sl', 'sm'), ('sm', 'sd')):
        m = np.all(np.abs(strip - col(src)) < 1e-3, -1)
        strip[m] = col(dst)
    ramp = np.linspace(1.0, 0.91, Y_FAR, np.float32)[:, None, None]
    strip = strip*ramp
    out = a.copy()
    # мягкий переход 10 px (без «линейки»), периодическая неровность ±3 px
    n = pnoise(rnd, W, kmax=9)
    rows = Y_FAR + 12
    w = np.zeros((rows, 1, 1), np.float32)
    for x in range(W):
        b = int(np.clip(Y_FAR-3+n[x]*7, Y_FAR-7, Y_FAR+2))
        for y in range(rows):
            if y < b: w[y, 0, 0] = max(w[y, 0, 0], 1.0)
    xx = np.zeros((rows, W, 1), np.float32)
    for x in range(W):
        b = int(np.clip(Y_FAR-3+n[x]*7, Y_FAR-7, Y_FAR+2))
        xx[:b, x, 0] = 1.0
        for k in range(10):
            if b+k < rows:
                xx[b+k, x, 0] = max(xx[b+k, x, 0], 1.0-0.1*(k+1))
    out[:rows] = out[:rows]*(1-xx) + np.concatenate([strip, strip[-12:]], 0)*xx
    canvas.paste(arr_img(out), (0, 0))

def build_lip_half(rnd, seed):
    """Передняя кромка 35 px: разрез грунта + трава. Строится на половине и зеркалится."""
    rnd = random.Random(seed)
    ground = load("Assets/Resources/Level01/Ground.png")
    soil = ground.crop((0, 380, 1086, 530))                      # 1086x150, 1:1
    soil = soil.resize((HW, 78), Image.LANCZOS).crop((0, 0, HW, LIP))
    lip = Image.new("RGBA", (HW, LIP), C['dark'] + (255,))
    lip.paste(soil, (0, 0))
    a = rgb_arr(lip); l = lum(lip)
    out = np.zeros_like(a); out[:] = col('dark')
    out[l > 0.33] = col('mid')
    out[l > 0.44] = col('base')
    out[l > 0.56] = col('lip')
    out[l < 0.14] = col('out')
    lip.paste(arr_img(out), (0, 0))
    d = ImageDraw.Draw(lip)
    n = pnoise(rnd, HW, kmax=11)
    ys = (1 + n*4).astype(int)
    for x in range(HW):
        d.line([(x, 0), (x, int(1+ys[x]))], fill=C['out'] + (255,))
    d.line([(0, 1), (HW, 1)], fill=C['out'] + (255,), width=1)
    # тень под кромкой
    lay = Image.new("RGBA", (HW, LIP), (0, 0, 0, 0))
    ImageDraw.Draw(lay).rectangle([0, 2, HW, 7], fill=C['shd'] + (110,))
    lip.alpha_composite(lay.filter(ImageFilter.GaussianBlur(2.5)))
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    x = 90
    while x < HW-70:
        t = tufts[rnd.randint(0, 2)]; s = rnd.uniform(0.55, 0.8)
        t2 = t.resize((max(6, int(t.width*s)), max(6, int(t.height*s))), Image.LANCZOS)
        lip.alpha_composite(t2, (x, 2-int(t2.height*0.55)))
        x += rnd.randint(150, 250)
    return lip

def snap(im):
    a = np.asarray(im.convert("RGB")).astype(np.int32)
    pal = np.array(PAL, np.int32); flat = a.reshape(-1, 3)
    d = ((flat[:, None, :]-pal[None, :, :])**2).sum(-1)
    out = pal[d.argmin(1)].reshape(a.shape).astype(np.uint8)
    res = Image.fromarray(out, "RGB").convert("RGBA")
    res.putalpha(im.getchannel("A"))
    return res

def build(variant, seed, crops, lip_half):
    rnd = random.Random(seed)
    half = quilt(crops, seed, HW, H)
    half, thr = palettize(half)
    canvas = mirror_join(half)
    cx = {"A": motif_A, "B": motif_B, "C": motif_C}[variant](canvas, rnd)
    scatter_pebbles(canvas, rnd, cx)
    apply_far_strip(canvas, rnd)
    lip = Image.new("RGBA", (W, LIP))
    lip.paste(lip_half, (0, 0)); lip.paste(lip_half.transpose(Image.FLIP_LEFT_RIGHT), (HW, 0))
    canvas.paste(lip, (0, Y_LIP))
    return snap(canvas), thr

def build_far_shadow(seed):
    rnd = random.Random(seed); h = 128
    ys = np.arange(h, dtype=np.float32)[:, None]
    n = pnoise(rnd, W, kmax=13)[None, :]; n2 = pnoise(rnd, W, kmax=5)[None, :]
    base = np.clip(1.0 - ys/(h-1), 0, 1)**1.25
    alpha = base*(0.74 + 0.26*(0.6*n + 0.4*n2))
    alpha = np.where(base < 0.08 + 0.14*n, alpha*0.28, alpha)
    alpha = np.clip(alpha, 0, 1)*0.45
    a8 = (alpha*255).astype(np.uint8)
    im = Image.fromarray(np.dstack([np.full((h, W), C['shd'][0], np.uint8),
                                    np.full((h, W), C['shd'][1], np.uint8),
                                    np.full((h, W), C['shd'][2], np.uint8), a8]), "RGBA")
    d = ImageDraw.Draw(im)
    for _ in range(300):
        x = rnd.randint(0, W-1); y = rnd.randint(0, 42); r = rnd.randint(1, 4)
        d.ellipse([x, y, x+r, y+max(1, r-1)], fill=C['shd'] + (rnd.randint(110, 215),))
    return im.filter(ImageFilter.GaussianBlur(0.4))

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops()
    print("crops:", len(crops))
    lip_half = build_lip_half(random.Random(900), 900)
    for v, s in (("A", 5101), ("B", 5202), ("C", 5303)):
        img, thr = build(v, s, crops, lip_half)
        img.save(os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png"))
        print("saved", v, img.size)
    build_far_shadow(5404).save(os.path.join(TMP, "ArenaFloor_FarShadow_draft.png"))
    print("saved FarShadow")
