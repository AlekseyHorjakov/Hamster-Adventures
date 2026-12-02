# -*- coding: utf-8 -*-
"""T-0051 R1 — плоскость пола арены (после вердикта Art Director, §11 T-0042).

Отличия от итерации 1:
 - поле 2048 строится ЦЕЛИКОМ (без оси симметрии), доля зеркала <= 60 %;
 - тона задаются непрерывным полем luma + LUT-градиент по библиотечным hex (20+ оттенков, D7);
 - градиенты 24-32 px на обеих границах полос, luma: дальняя 58-62 / плоскость 74-76 / кромка 66-69;
 - камни 5-8 % серого (2 средних + 7-9 мелких) с тенью #240C0C alpha 35 % (1.35x / 0.22-0.3x);
 - контур #0C0C0C 2-3 % по 8-12 крупнейшим комьям и по всем камням (2-3 px);
 - 2-3 вытянутых следа 300-600x12-20 px как признак плоскости;
 - кромка: 7-9 пучков, шаг 40-260 px, >=3 силуэта + flipX, корка #B46C24 <= 25 % столбцов;
 - мотивы: A — камни, B — промоина (тёмное ядро + светлая кромка снизу), C — вытоптанное пятно.
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
W, H = 2048, 320
FAR, LIP = 35, 35
PLANE = H - FAR - LIP          # 250
Y_FAR, Y_LIP = FAR, H - LIP    # 35 / 285
SH = 0.72                      # вертикальное сжатие материала (перспектива)

# ---------------------------------------------------------------- палитра и градиент
HEX = {
 'dark': (0x6C, 0x24, 0x0C), 'mid': (0x84, 0x3C, 0x0C), 'base': (0x9C, 0x3C, 0x0C),
 'light': (0xCC, 0x54, 0x0C), 'lip': (0xB4, 0x6C, 0x24), 'shadow': (0x24, 0x0C, 0x0C),
 'outline': (0x0C, 0x0C, 0x0C), 'sl': (0x9C, 0x9C, 0x9C), 'sm': (0x84, 0x84, 0x84),
 'sd': (0x6C, 0x6C, 0x6C), 'gl': (0xB4, 0xCC, 0x0C), 'gd': (0x6C, 0x84, 0x0C)}
# коричневая шкала: luma (mean RGB) -> цвет (интерполяция библиотечных hex)
BROWN = [(20.0, HEX['shadow']), (52.0, HEX['dark']), (68.0, HEX['mid']),
         (76.0, HEX['base']), (100.0, HEX['light'])]
GRAY = [(108.0, HEX['sd']), (132.0, HEX['sm']), (156.0, HEX['sl'])]
LIP_RAMP = [(52.0, HEX['dark']), (68.0, HEX['mid']), (76.0, HEX['base']), (108.0, HEX['lip'])]

def _ramp(stops, l):
    l = np.clip(l, stops[0][0], stops[-1][0])
    out = np.zeros(l.shape + (3,), np.float32)
    for i in range(len(stops)-1):
        l0, c0 = stops[i]; l1, c1 = stops[i+1]
        m = (l >= l0) & (l <= l1)
        t = ((l - l0) / max(l1-l0, 1e-6))[m][..., None]
        out[m] = (np.array(c0, np.float32)*(1-t) + np.array(c1, np.float32)*t) / 255.0
    return out

def ramp_brown(l): return _ramp(BROWN, l)
def ramp_gray(l): return _ramp(GRAY, l)
def ramp_lip(l): return _ramp(LIP_RAMP, l)

def load(rel): return Image.open(os.path.join(ROOT, rel)).convert("RGBA")
def rgb_arr(im): return np.asarray(im.convert("RGB")).astype(np.float32)/255.0
def arr_img(a): return Image.fromarray(np.clip(a*255, 0, 255).round().astype(np.uint8), "RGB")
def luma_rgb(a): return a.mean(-1)*255.0          # luma по методике Art Director (mean RGB)

def pnoise(rnd, n, kmax=9):
    xs = np.arange(n, dtype=np.float32); out = np.zeros(n, np.float32)
    for k in range(1, kmax+1):
        out += np.sin(2*np.pi*k*xs/n + rnd.uniform(0, 2*np.pi)) / k**1.2
    out -= out.min(); out /= max(out.max(), 1e-6); return out

def sat_val(im):
    a = rgb_arr(im); mx = a.max(-1); mn = a.min(-1)
    return np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0), mx

# ---------------------------------------------------------------- материал
SOURCES = [("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
           ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705)),
           ("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (0, 40, 520, 240))]

def soil_crops(size=224, step=48, max_per_src=14, seed=11):
    rnd = random.Random(seed); out = []
    for rel, box in SOURCES:
        im = load(rel)
        if box: im = im.crop(box)
        s, v = sat_val(im)
        a = rgb_arr(im); l = a.mean(-1)
        gray = (s < 0.20) & (v > 0.25); green = a[..., 1] > a[..., 0]; root = l > 0.56
        cands = []
        for y in range(0, im.height-size+1, step):
            for x in range(0, im.width-size+1, step):
                sl = np.s_[y:y+size, x:x+size]
                if gray[sl].mean() < 0.008 and root[sl].mean() < 0.002 and green[sl].mean() < 0.001 \
                   and 0.030 < l[sl].std() < 0.115:
                    cands.append((x, y))
        rnd.shuffle(cands)
        for x, y in cands[:max_per_src]:
            out.append(im.crop((x, y, x+size, y+size)))
    rnd.shuffle(out)
    return out

def quilt(crops, seed, w=W, h=H, sx=150, sy=104):
    """Поле грунта на ВСЮ ширину, без симметрии. Возвращает luma-поле (0..255)."""
    rnd = random.Random(seed)
    canvas = Image.new("RGB", (w, h), HEX['base'])
    for gy in range(-70, h+70, sy):
        for gx in range(-70, w+70, sx):
            c = rnd.choice(crops)
            c = c.resize((c.width, max(8, int(c.height*SH))), Image.LANCZOS)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_LEFT_RIGHT)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_TOP_BOTTOM)
            px = gx + rnd.randint(-36, 36); py = gy + rnd.randint(-28, 28)
            m = Image.new("L", c.size, 0)
            ImageDraw.Draw(m).rectangle([40, 32, c.width-40, c.height-32], fill=255)
            m = m.filter(ImageFilter.GaussianBlur(38))
            tmp = canvas.crop((px, py, px+c.width, py+c.height))
            canvas.paste(Image.composite(c.convert("RGB"), tmp, m), (px, py))
    a = rgb_arr(canvas)
    L = luma_rgb(a)
    # контраст структуры: к локальному среднему
    mean = L.mean()
    L = mean + (L - mean) * 1.45
    return L

# ---------------------------------------------------------------- компоненты (RLE union-find)
def label_mask(mask):
    h, w = mask.shape
    parent = {}
    def find(a):
        r = a
        while parent[r] != r: r = parent[r]
        while parent[a] != r: parent[a], a = r, parent[a]
        return r
    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb: parent[max(ra, rb)] = min(ra, rb)
    labels = np.zeros((h, w), np.int32); nxt = 1; prev = []
    for y in range(h):
        row = mask[y]; runs = []; x = 0
        while x < w:
            if row[x]:
                x0 = x
                while x < w and row[x]: x += 1
                runs.append((x0, x))
            else:
                x += 1
        cur = []
        for x0, x1 in runs:
            my = None
            for py0, py1, pid in prev:
                if x0 < py1 and py0 < x1:
                    if my is None: my = find(pid)
                    else: union(my, pid)
            if my is None:
                my = nxt; parent[my] = my; nxt += 1
            cur.append((x0, x1, my)); labels[y, x0:x1] = my
        prev = cur
    lut = np.zeros(nxt, np.int32)
    for i in range(1, nxt): lut[i] = find(i)
    return lut[labels]

# ---------------------------------------------------------------- камни из библиотеки
def stone_sprites():
    """Силуэты камней: (средние из GroundFill_Tile/Ground.png, мелкие из Pebbles_01/02)."""
    from collections import deque
    out = []
    # средний камень: силуэт из GroundFill_Tile
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png").convert("RGB")
    sub = fill.crop((228, 106, 362, 224))
    a = rgb_arr(sub); mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
    g = (sat < 0.26) & (mx > 0.26)
    h, w = g.shape
        # BFS по маске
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
    M = M.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    M = M.filter(ImageFilter.GaussianBlur(1.8)).point(lambda v: 255 if v > 120 else 0)
    out.append(M)
    # второй средний — тот же силуэт, отражённый + срезанный иначе (другой bbox)
    sub2 = fill.crop((36, 40, 150, 168))
    a2 = rgb_arr(sub2); mx2 = a2.max(-1); mn2 = a2.min(-1)
    sat2 = np.where(mx2 > 0, (mx2-mn2)/np.maximum(mx2, 1e-6), 0)
    g2 = (sat2 < 0.24) & (mx2 > 0.30)
    M2 = Image.fromarray((g2*255).astype(np.uint8), "L").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))
    bb = M2.getbbox()
    out.append(M2.crop(bb) if bb else M)
    # мелкие камни — из библиотечных пebbles (альфа)
    for rel in ("Assets/Art/Level01/Decorations/Pebbles_01.png",
                "Assets/Art/Level01/Decorations/Pebbles_02.png"):
        p = load(rel)
        out.append(p.getchannel("A"))
    return out

def stone_sprite(mask_img, target_w, squash=0.95):
    """Маска камня -> RGBA с серой шкалой (3 тона) и контуром #0C0C0C 2-3 px."""
    m = mask_img.filter(ImageFilter.GaussianBlur(0.6)).point(lambda v: 255 if v > 110 else 0)
    bb = m.getbbox()
    if bb: m = m.crop(bb)
    tw = max(12, int(target_w)); th = max(8, int(m.height * tw / max(1, m.width) * squash))
    m = m.resize((tw, th), Image.LANCZOS).point(lambda v: 255 if v > 120 else 0)
    inner = m.filter(ImageFilter.MinFilter(5))
    ring = ImageChops.subtract(m, inner).point(lambda v: 255 if v > 100 else 0).filter(ImageFilter.GaussianBlur(0.8))
    ring = ring.point(lambda v: 255 if v > 80 else 0)
    arr = np.asarray(m).astype(np.float32)/255.0
    yy = np.linspace(0, 1, th)[:, None]
    l = 150.0 - 26.0*yy + 10.0*np.sin(np.linspace(0, 6.2, tw))[None, :]   # свет сверху
    rgb = ramp_gray(l)
    rgb[arr < 0.5] = 1.0
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8), (arr*255).astype(np.uint8)]), "RGBA")
    sprite.paste(Image.new("RGBA", (tw, th), HEX['outline'] + (255,)), (0, 0), ring)
    return sprite

# ---------------------------------------------------------------- сборка
def build(variant, seed, crops, stones_lib):
    rnd = random.Random(seed)
    # ---- 1. поле luma: база + профиль полос
    L0 = quilt(crops, seed)
    detail = L0 - L0.mean()
    yy = np.arange(H, dtype=np.float32)[:, None]
    # профиль целевой luma по строкам (плоскость 75; дальняя 60; кромка 67)
    P = np.full((H, 1), 75.0, np.float32)
    g1 = np.clip((yy - 20.0) / 28.0, 0, 1)          # дальняя -> плоскость, градиент 28 px (y 20..48)
    P = np.where(yy < 20, 60.0, P)
    P = np.where((yy >= 20) & (yy < 48), 60.0 + 15.0*g1, P)
    g2 = np.clip((yy - 271.0) / 28.0, 0, 1)         # плоскость -> кромка, градиент 28 px (y 271..299)
    P = np.where((yy >= 271) & (yy < 299), 75.0 - 8.0*g2, P)
    P = np.where(yy >= 299, 67.0 - 1.0*np.clip((yy-299)/20.0, 0, 1), P)
    L = P + 0.62*detail
    L = np.clip(L, 24, 104)
    img = arr_img(ramp_brown(L)).convert("RGBA")
    canvas = img
    lmask = np.asarray(canvas.getchannel("A")) > 0

    def luma_of(im):
        return luma_rgb(rgb_arr(im))

    # ---- 2. камни (5-8 % серого) + тени
    def place_stone(sprite, cx, cy, shadow=True):
        nonlocal canvas
        sw, sh = sprite.size
        x = int(cx - sw/2); y = int(cy - sh/2)
        if shadow:
            lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            rx = sw*1.35/2; ry = max(2, sh*(rnd.uniform(0.22, 0.30))/2)
            ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.34-ry, cx+rx, cy+sh*0.34+ry],
                                        fill=HEX['shadow'] + (int(0.35*255),))
            canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(2.2)))
        canvas.alpha_composite(sprite, (x, y))

    mid_stones = [(108, 0), (86, 1)] if variant == "A" else [(96, 0), (74, 1)]
    if variant == "A":
        mid_stones = [(112, 0), (104, 1)]
    xs_mid = {"A": (0.16, 0.52), "B": (0.24, 0.63), "C": (0.33, 0.58)}[variant]
    for (tw, si), fx in zip(mid_stones, xs_mid):
        spr = stone_sprite(stones_lib[si], tw, 0.92)
        cy = Y_FAR + int(PLANE * rnd.uniform(0.40, 0.66))
        place_stone(spr, int(fx*W), cy)
    small_n = 9 if variant == "A" else 8
    for i in range(small_n):
        si = 2 + (i % 2)
        tw = rnd.randint(13, 28)
        spr = stone_sprite(stones_lib[si], tw, 0.95)
        # не на оси симметрии: пары x и 2048-x не совпадают
        cx = int(rnd.uniform(70, W-70))
        cy = Y_FAR + int(PLANE * rnd.uniform(0.10, 0.90))
        place_stone(spr, cx, cy)

    # ---- 3. вытянутые следы (признак плоскости и направления X)
    d = ImageDraw.Draw(canvas)
    n_tracks = 2 if variant != "C" else 3
    for i in range(n_tracks):
        y0 = Y_FAR + rnd.randint(40, PLANE-40)
        x0 = rnd.randint(140, W-720)
        ln = rnd.randint(300, 600); hh = rnd.randint(12, 20)
        bend = rnd.uniform(-8, 8)
        col = HEX['mid'] if rnd.random() < 0.5 else HEX['dark']
        pts_top = [(x0 + k*ln/8, y0 + bend*math.sin(math.pi*k/8) - hh/2) for k in range(9)]
        pts_bot = [(x0 + k*ln/8, y0 + bend*math.sin(math.pi*k/8) + hh/2) for k in range(9)]
        d.polygon(pts_top + pts_bot[::-1], fill=col + (255,))
        d.line(pts_top, fill=HEX['dark']+(255,), width=2, joint="curve")

    # ---- 4. мотив варианта
    if variant == "B":
        # промоина: две ветви, тёмное ядро + светлая кромка #CC540C снизу, глубина 6-10 px
        cx = int(0.45*W); cy = Y_FAR + int(PLANE*0.50)
        for k, (dx, ln, ang) in enumerate(((-60, 250, 0.05), (150, 210, -0.06))):
            x0 = cx + dx - ln/2; y0 = cy + (6 if k else -4)
            top = [(x0 + ln*i/12, y0 + ang*ln*(i/12) - 3 - 2*math.sin(math.pi*i/12)) for i in range(13)]
            bot = [(x0 + ln*i/12, y0 + ang*ln*(i/12) + 3 + 2*math.sin(math.pi*i/12)) for i in range(13)]
            d.polygon(top + bot[::-1], fill=HEX['dark'] + (255,))
            d.line([(x, y-1) for x, y in top], fill=HEX['shadow'] + (255,), width=3, joint="curve")
            d.line([(x, y+1) for x, y in bot], fill=HEX['light'] + (255,), width=3, joint="curve")
    if variant == "C":
        # вытоптанное пятно: 18-24 % площади плоскости, luma 68-71, контур из 3-5 дуг
        cx = int(0.62*W); cy = Y_FAR + int(PLANE*0.52)
        pm = Image.new("L", (W, H), 0)
        n1 = rnd.uniform(0, 6.28)
        pts = []
        for i in range(96):
            t = 2*math.pi*i/96
            rr = 1 + 0.10*math.sin(3*t+n1) + 0.05*math.sin(7*t+n1*1.7) + rnd.uniform(-0.03, 0.03)
            pts.append((cx + math.cos(t)*330*rr, cy + math.sin(t)*72*rr))
        ImageDraw.Draw(pm).polygon(pts, fill=255)
        pm = pm.filter(ImageFilter.GaussianBlur(10))
        w = np.asarray(pm).astype(np.float32)/255.0
        a = rgb_arr(canvas); l = luma_rgb(a)
        # тональный сдвиг: luma -> 69 (с сохранением структуры на 30 %)
        l_new = l*(1-w) + (69.0 + 0.30*(l-75.0))*w
        canvas = arr_img(ramp_brown(np.clip(l_new, 24, 104))).convert("RGBA")
        d = ImageDraw.Draw(canvas)
        for k in range(4):                        # 3-5 дуг контура
            r0 = 0.55 + 0.13*k; y0 = cy - 60 + 34*k
            arc = [(cx + math.cos(math.pi*(0.15+0.7*i/10))*330*r0,
                    y0 + math.sin(math.pi*(0.15+0.7*i/10))*26) for i in range(11)]
            d.line(arc, fill=HEX['dark']+(255,), width=4, joint="curve")

    # ---- 5. контур #0C0C0C: 8-12 крупнейших комьев + камни (2-3 px)
    a = rgb_arr(canvas); l = luma_rgb(a)
    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    bright = (l > np.percentile(l[plane], 58)) & plane
    lab = label_mask(bright)
    sizes = np.bincount(lab.ravel())
    order = np.argsort(sizes)[::-1]
    picks = [i for i in order if i != 0][:11]
    for pid in picks:
        if sizes[pid] < 1200: continue
        m = Image.fromarray(((lab == pid)*255).astype(np.uint8), "L")
        m = m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1.2)).point(lambda v: 255 if v > 128 else 0)
        ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(7)))
        ring = ring.point(lambda v: 255 if v > 120 else 0).filter(ImageFilter.GaussianBlur(0.7)).point(lambda v: 255 if v > 60 else 0)
        canvas.paste(Image.new("RGBA", (W, H), HEX['outline']+(255,)), (0, 0), ring)

    # ---- 6. кромка: корка #B46C24 <=25 % столбцов + 7-9 пучков травы
    lip = canvas.crop((0, Y_LIP, W, H)).convert("RGBA")
    la = rgb_arr(lip); ll = luma_rgb(la)
    crust = np.zeros((LIP, W, 3), np.float32); crust[:] = ramp_lip(np.clip(ll, 52, 108))
    lmaskc = np.zeros((LIP, W), np.float32)
    ln_ = pnoise(rnd, W, kmax=17); ln2 = pnoise(rnd, W, kmax=5)
    for x in range(W):
        top = 3 + ln_[x]*6
        rows = np.arange(LIP)[:, None][:, 0]
        prof = np.clip((top - rows)/4.0, 0, 1) * (0.55 + 0.45*ln2[x])
        lmaskc[:, x] = prof * (1.0 if ln2[x] > 0.62 else 0.0)
    crust = crust*(1-lmaskc[..., None]) + ramp_lip(np.full((LIP, W), 96.0)) * lmaskc[..., None]
    canvas.paste(arr_img(crust), (0, Y_LIP))
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    d = ImageDraw.Draw(canvas)
    x = rnd.randint(20, 60); placed = 0
    while x < W-80 and placed < 9:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(8, 18)
        s = hgt / t.height
        t2 = t.resize((max(5, int(t.width*s)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (x, Y_LIP + 2 - int(hgt*0.45)))
        placed += 1
        x += rnd.randint(40, 260)

    # ---- 7. краевые зоны 32 px нейтральны (без зеркала)
    a = rgb_arr(canvas); l = luma_rgb(a)
    tgt = 75.0
    for x0, x1, ramp in ((0, 32, np.linspace(1.0, 0.0, 32)), (W-32, W, np.linspace(0.0, 1.0, 32))):
        wgt = ramp[None, :]
        sl = l[:, x0:x1]
        rowmean = sl.mean(axis=1, keepdims=True)
        l2 = sl*(1-wgt*0.72) + (tgt + 0.35*(sl - rowmean))*(wgt*0.72)
        a[:, x0:x1] = ramp_brown(np.clip(l2, 24, 104))
    canvas = arr_img(a).convert("RGBA")
    return canvas

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops()
    print("crops:", len(crops))
    sib = stone_sprites()
    for v, s in (("A", 7301), ("B", 7402), ("C", 7503)):
        img = build(v, s, crops, sib)
        img.save(os.path.join(TMP, f"R1_Plane_{v}.png"))
        prev = img.convert("RGB").resize((614, 96), Image.LANCZOS)
        prev.save(os.path.join(TMP, f"R1_prev_{v}.png"))
        print("saved", v, img.size)
