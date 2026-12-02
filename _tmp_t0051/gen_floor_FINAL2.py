# -*- coding: utf-8 -*-
"""T-0051 v6 — финальная сборка плиток пола арены (после визуальной итерации 2).

База: библиотечный грунт (Ground.png / Ground_Tile.png / GroundFill_Tile.png), 1:1 PPU 100,
вертикальное сжатие 0.72 (плоскость, а не разрез), квантование в библиотечную палитру.
Стык по X: база строится на W/2 и зеркалится -> периодичность и непрерывный шов.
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
SH = 0.72

C = {'base': (0x9C,0x3C,0x0C), 'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C),
     'light': (0xCC,0x54,0x0C), 'lip': (0xB4,0x6C,0x24), 'out': (0x0C,0x0C,0x0C),
     'shd': (0x24,0x0C,0x0C), 'sl': (0x9C,0x9C,0x9C), 'sm': (0x84,0x84,0x84),
     'sd': (0x6C,0x6C,0x6C), 'gl': (0xB4,0xCC,0x0C), 'gd': (0x6C,0x84,0x0C)}
PAL = list(C.values())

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
    return np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0), mx

def lum(im):
    a = rgb_arr(im); return 0.299*a[..., 0] + 0.587*a[..., 1] + 0.114*a[..., 2]

SOURCES = [("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
           ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705)),
           ("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (0, 40, 520, 240))]

def soil_crops(size=224, step=48, max_per_src=12, seed=11):
    rnd = random.Random(seed); out = []
    for rel, box in SOURCES:
        im = load(rel)
        if box: im = im.crop(box)
        s, v = sat_val(im); l = lum(im); a = rgb_arr(im)
        gray = (s < 0.20) & (v > 0.25); green = a[..., 1] > a[..., 0]; root = l > 0.56
        cands = []
        for y in range(0, im.height-size+1, step):
            for x in range(0, im.width-size+1, step):
                sl = np.s_[y:y+size, x:x+size]
                if gray[sl].mean() < 0.008 and root[sl].mean() < 0.002 and green[sl].mean() < 0.001 \
                   and 0.030 < l[sl].std() < 0.115:
                    cands.append((gray[sl].mean()+root[sl].mean()+green[sl].mean(), x, y))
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
            c = c.resize((c.width, max(8, int(c.height*SH))), Image.LANCZOS)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_LEFT_RIGHT)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_TOP_BOTTOM)
            px = gx + rnd.randint(-34, 34); py = gy + rnd.randint(-26, 26)
            m = Image.new("L", c.size, 0)
            ImageDraw.Draw(m).rectangle([42, 34, c.width-42, c.height-34], fill=255)
            m = m.filter(ImageFilter.GaussianBlur(40))
            tmp = canvas.crop((px, py, px+c.width, py+c.height))
            canvas.paste(Image.composite(c, tmp, m), (px, py))
    return canvas

def palettize(im, q_dark=0.085, q_mid=0.300, q_light=0.945):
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
    return arr_img(out).convert("RGBA"), (t1, t2, t3)

def mirror_join(half):
    full = Image.new("RGBA", (W, half.height))
    full.paste(half, (0, 0)); full.paste(half.transpose(Image.FLIP_LEFT_RIGHT), (HW, 0))
    return full

def contact_shadow(canvas, cx, cy, rx, ry, alpha=95):
    lay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(lay).ellipse([cx-rx, cy-ry, cx+rx, cy+ry], fill=C['shd'] + (alpha,))
    canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.0, ry*0.45))))

# ---------------------------------------------------------------- камень (спрайт из библиотеки)
def boulder_sprite(scale=1.15, squash=0.80):
    """Силуэт камня из GroundFill_Tile -> 3 тона серого + контур 0C0C0C (стиль библиотеки)."""
    from collections import deque
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png").convert("RGB")
    sub = fill.crop((228, 106, 362, 224))
    a = np.asarray(sub).astype(np.float32)/255.0
    mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
    g = (sat < 0.26) & (mx > 0.26)
    h, w = g.shape
    lab = np.zeros((h, w), np.int32); comps = []
    for y in range(h):
        for x in range(w):
            if g[y, x] and lab[y, x] == 0:
                q = deque([(y, x)]); lab[y, x] = len(comps)+1; pts = []
                while q:
                    cy, cx = q.popleft(); pts.append((cy, cx))
                    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                        ny, nx = cy+dy, cx+dx
                        if 0 <= ny < h and 0 <= nx < w and g[ny, nx] and lab[ny, nx] == 0:
                            lab[ny, nx] = len(comps)+1; q.append((ny, nx))
                comps.append(pts)
    comps.sort(key=len, reverse=True)
    keep = np.zeros((h, w), bool)
    for cy, cx in comps[0]: keep[cy, cx] = True
    M = Image.fromarray((keep*255).astype(np.uint8), "L")
    M = M.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))   # закрыть дырки
    M = M.filter(ImageFilter.GaussianBlur(2.0)).point(lambda v: 255 if v > 120 else 0)
    m = np.asarray(M) > 127
    l = 0.299*a[..., 0] + 0.587*a[..., 1] + 0.114*a[..., 2]
    vals = l[m]
    t1, t2 = np.quantile(vals, [0.35, 0.72])
    rgb = np.zeros((h, w, 3), np.float32)
    rgb[:] = col('sm')
    rgb[m & (l < t1)] = col('sd')
    rgb[m & (l > t2)] = col('sl')
    alpha = (m*255).astype(np.uint8)
    ring = ImageChops.subtract(M.filter(ImageFilter.MaxFilter(7)), M).filter(ImageFilter.GaussianBlur(1.2))
    ring = ring.point(lambda v: 255 if v > 100 else 0)
    rgb[np.asarray(ring) > 120] = col('out')
    alpha[np.asarray(ring) > 120] = 255
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8), alpha]), "RGBA")
    bb = sprite.getbbox(); sprite = sprite.crop(bb)
    return sprite.resize((max(8, int(sprite.width*scale)), max(8, int(sprite.height*scale*squash))), Image.LANCZOS)

def motif_A(canvas, rnd):
    cx, cy = int(0.15*W), Y_FAR + int(PLANE*0.58)
    st = boulder_sprite(1.05, 0.80)
    emb = Image.new('L', canvas.size, 0)
    ImageDraw.Draw(emb).ellipse([cx-int(st.width*0.62), cy+int(st.height*0.06),
                                 cx+int(st.width*0.62), cy+int(st.height*0.54)], fill=255)
    canvas.paste(Image.new('RGBA', canvas.size, C['mid']+(255,)), (0, 0), emb.filter(ImageFilter.GaussianBlur(18)))
    contact_shadow(canvas, cx+6, cy+int(st.height*0.46), int(st.width*0.56), int(st.height*0.24), 125)
    canvas.alpha_composite(st, (cx-st.width//2, cy-st.height//2))
    return cx
def _gully(canvas, rnd, cx, cy, length, maxw, tilt=0.0):
    n = 40
    top, bot = [], []
    for i in range(n+1):
        t = i/n
        x = cx - length/2 + length*t
        half = (2 + maxw*math.sin(math.pi*t)**0.7) * (1 + rnd.uniform(-0.15, 0.15))
        bend = tilt*math.sin(2*math.pi*t)
        top.append((x, cy + bend - half*0.5))
        bot.append((x, cy + bend + half*0.5))
        if t == 0: pass
    m = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m).polygon(top + bot[::-1], fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), m)
    # тёмное дно
    m2 = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(m2).polygon([(x, y+3) for x, y in top] + [(x, y-2) for x, y in bot[::-1]], fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['shd']+(255,)), (0, 0), m2.filter(ImageFilter.GaussianBlur(2.5)))
    dd = ImageDraw.Draw(canvas)
    dd.line(top, fill=C['out']+(255,), width=2, joint="curve")
    dd.line([(x, y+1) for x, y in bot], fill=C['mid']+(255,), width=2, joint="curve")

def motif_B(canvas, rnd):
    """Промоина в грунте (x ~ 0.45W): две ветви, между ними ком."""
    cx, cy = int(0.45*W), Y_FAR + int(PLANE*0.50)
    _gully(canvas, rnd, cx-70, cy+2, 230, 8, tilt=6)
    _gully(canvas, rnd, cx+120, cy-4, 200, 6, tilt=-5)
    # ком земли между ветвями (разрыв трещины)
    m = Image.new("L", canvas.size, 0)
    pts = [(cx+22+math.cos(2*math.pi*i/20)*40*(1+rnd.uniform(-0.16, 0.16)),
            cy+math.sin(2*math.pi*i/20)*18*(1+rnd.uniform(-0.16, 0.16))) for i in range(20)]
    ImageDraw.Draw(m).polygon(pts, fill=255)
    canvas.paste(Image.new("RGBA", canvas.size, C['base']+(255,)), (0, 0), m)
    ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(5)))
    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), ring)
    # камни у кромки
    for ox, oy, s in ((-215, -34, 0.8), (40, 34, 0.55)):
        p = load("Assets/Art/Level01/Decorations/Pebbles_01.png")
        p = p.resize((int(p.width*s), int(p.height*s)), Image.LANCZOS)
        contact_shadow(canvas, cx+ox, cy+oy+int(p.height*0.7), p.width*0.5, p.height*0.24, 85)
        canvas.alpha_composite(p, (cx+ox-int(p.width/2), cy+oy-int(p.height/2)))
    return cx

def motif_C(canvas, rnd):
    """Вытоптанный участок (x ~ 0.75W): только тоновый сдвиг + короткие трещины, без замкнутого контура."""
    cx, cy = int(0.75*W), Y_FAR + int(PLANE*0.52)
    m = Image.new("L", canvas.size, 0)
    n1 = rnd.random()*6.28
    pts = []
    for i in range(72):
        t = 2*math.pi*i/72
        rr = 1 + 0.11*math.sin(3*t+n1) + 0.06*math.sin(7*t+n1*1.7) + rnd.uniform(-0.045, 0.045)
        pts.append((cx+math.cos(t)*218*rr, cy+math.sin(t)*58*rr))
    ImageDraw.Draw(m).polygon(pts, fill=255)
    m = m.filter(ImageFilter.GaussianBlur(6))
    w = np.asarray(m).astype(np.float32)/255.0            # мягкий край: сдвиг без шва
    a = rgb_arr(canvas)
    smooth = a.copy()
    for s_key, d_key in (('dark', 'mid'), ('light', 'base'), ('sl', 'sm')):   # убираем контраст комков
        smooth[np.all(np.abs(a-col(s_key)) < 1e-3, -1)] = col(d_key)
    inner = np.asarray(m.filter(ImageFilter.MinFilter(41))).astype(np.float32)/255.0
    dark = smooth.copy()
    for s_key, d_key in (('base', 'mid'), ('mid', 'dark')):
        dark[np.all(np.abs(smooth-col(s_key)) < 1e-3, -1)] = col(d_key)
    a = a*(1-w[..., None]) + smooth*w[..., None]
    a = a*(1-inner[..., None]) + dark*inner[..., None]
    canvas.paste(arr_img(a), (0, 0))
    # короткие трещины (следы ботинок/копыт)
    d = ImageDraw.Draw(canvas)
    for _ in range(10):
        x0 = cx-160+rnd.randint(0, 320); y0 = cy-32+rnd.randint(0, 64)
        d.line([(x0, y0), (x0+rnd.randint(-34, 34), y0+rnd.randint(-5, 7))], fill=C['dark']+(255,), width=3)
    return cx
def scatter_pebbles(canvas, rnd, avoid_x, n=6):
    peb = [load("Assets/Art/Level01/Decorations/Pebbles_01.png"),
           load("Assets/Art/Level01/Decorations/Pebbles_02.png")]
    placed = []
    for _ in range(n):
        for _t in range(90):
            x = rnd.randint(110, W-190); y = rnd.randint(Y_FAR+26, Y_LIP-26)
            if abs(x-avoid_x) > 220 and all(abs(x-px) > 170 or abs(y-py) > 46 for px, py in placed): break
        p = rnd.choice(peb); s = rnd.uniform(0.42, 0.68)
        p = p.resize((max(6, int(p.width*s)), max(4, int(p.height*s))), Image.LANCZOS)
        contact_shadow(canvas, x+p.width/2+1, y+p.height*0.95, p.width*0.46, p.height*0.22, 75)
        canvas.alpha_composite(p, (x, y)); placed.append((x, y))

# ---------------------------------------------------------------- дальняя полоса
def apply_far_strip(canvas, rnd):
    """Две тоновые ступени по глубине: #843C0C у плоскости -> #6C240C у стены."""
    a = rgb_arr(canvas)
    src = a[:Y_FAR].copy()
    strip = src.copy()
    for s_key, d_key in (('base', 'mid'), ('light', 'base'), ('mid', 'dark'), ('sl', 'sm'), ('sm', 'sd')):
        strip[np.all(np.abs(src - col(s_key)) < 1e-3, -1)] = col(d_key)
    # верхняя треть (у стены) — ещё на ступень темнее
    top = src[:14].copy()
    for s_key, d_key in (('base', 'dark'), ('light', 'mid'), ('mid', 'dark'), ('sl', 'sd'), ('sm', 'sd')):
        top[np.all(np.abs(src[:14] - col(s_key)) < 1e-3, -1)] = col(d_key)
    strip[:14] = 0.5*strip[:14] + 0.5*top
    out = a.copy()
    rows = Y_FAR + 18
    xx = np.zeros((rows, W, 1), np.float32)
    n = pnoise(rnd, W, kmax=9)
    for x in range(W):
        b = int(np.clip(Y_FAR-3+n[x]*7, Y_FAR-7, Y_FAR+2))
        xx[:b, x, 0] = 1.0
        for k in range(18):
            if b+k < rows:
                xx[b+k, x, 0] = max(xx[b+k, x, 0], 1.0-0.058*(k+1))
    out[:rows] = out[:rows]*(1-xx) + np.concatenate([strip, strip[-1:].repeat(18, 0)], 0)*xx
    canvas.paste(arr_img(out), (0, 0))

# ---------------------------------------------------------------- передняя кромка
def build_lip_half(seed):
    """Кромка 35 px: светлая сухая корка (B46C24) + тёмный срез снизу + трава. Ниже Y0."""
    rnd = random.Random(seed)
    ground = load("Assets/Resources/Level01/Ground.png")
    # материал корки — верхняя часть грунта панорамы (1:1, PPU 100), сжатая по Y
    crust_src = ground.crop((0, 205, 1086, 330)).resize((HW, int(125*0.62)), Image.LANCZOS)
    cut_src = ground.crop((0, 380, 1086, 530)).resize((HW, int(150*0.7)), Image.LANCZOS)
    lip = Image.new("RGBA", (HW, LIP), C['dark'] + (255,))
    lip.paste(cut_src.crop((0, 0, HW, LIP)), (0, 0))
    a = rgb_arr(lip); l = lum(lip)
    out = np.zeros((LIP, HW, 3), np.float32); out[:] = col('dark')
    out[l > 0.33] = col('mid')
    out[l > 0.50] = col('lip')
    out[l < 0.13] = col('out')
    lip.paste(arr_img(out), (0, 0))
    # светлая корка сверху — рваными пятнами (без сплошной светлой линии)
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
    lip.paste(arr_img(co), (0, 0))
    d = ImageDraw.Draw(lip)
    # контур между коркой и срезом — неровный
    n = pnoise(rnd, HW, kmax=13); n2 = pnoise(rnd, HW, kmax=29)
    for x in range(HW):
        h = int(10 + n[x]*4 + n2[x]*1.5)
        d.line([(x, h-1), (x, h+1)], fill=C['out'] + (255,))
    # верхняя граница корки: пятна «сухой земли» вместо сплошной линии
    for x in range(HW):
        if n2[x] > 0.55:
            d.line([(x, 0), (x, int(n2[x]*3))], fill=C['lip'] + (255,))
    lay = Image.new("RGBA", (HW, LIP), (0, 0, 0, 0))
    ImageDraw.Draw(lay).rectangle([0, 11, HW, 17], fill=C['shd'] + (110,))
    lip.alpha_composite(lay.filter(ImageFilter.GaussianBlur(2.5)))
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    x = 80
    while x < HW-60:
        t = tufts[rnd.randint(0, 2)]; s = rnd.uniform(0.55, 0.8)
        t2 = t.resize((max(6, int(t.width*s)), max(6, int(t.height*s))), Image.LANCZOS)
        lip.alpha_composite(t2, (x, 1-int(t2.height*0.45)))
        x += rnd.randint(130, 230)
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
    half, thr = palettize(quilt(crops, seed, HW, H))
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
    alpha = np.clip(alpha, 0, 1)*0.45                      # предел 45 % по ТЗ
    a8 = (alpha*255).astype(np.uint8)
    im = Image.fromarray(np.dstack([np.full((h, W), C['shd'][0], np.uint8),
                                    np.full((h, W), C['shd'][1], np.uint8),
                                    np.full((h, W), C['shd'][2], np.uint8), a8]), "RGBA")
    # мелкий сор у кромки: уплотнения альфы, но не выше 45 %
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
    return Image.fromarray(arr, "RGBA")

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops()
    print("crops:", len(crops))
    lip_half = build_lip_half(900)
    for v, s in (("A", 5101), ("B", 5202), ("C", 5303)):
        img, thr = build(v, s, crops, lip_half)
        p = os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png")
        img.save(p)
        im = img.convert("RGB"); im.resize((614, 96), Image.LANCZOS).save(os.path.join(TMP, f"_prev_{v}.png"))
        print("saved", v, img.size)
    build_far_shadow(5404).save(os.path.join(TMP, "ArenaFloor_FarShadow_draft.png"))
    print("saved FarShadow")
