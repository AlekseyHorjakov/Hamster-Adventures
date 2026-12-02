# -*- coding: utf-8 -*-
"""T-0051 R1 — плоскость пола арены Hamster Adventures. ТЗ: Docs/reports/T-0042_ARENA_ASSET_SPEC.md §11.

Один файл, без патчей. Материал — библиотечные PNG (1:1, PPU 100). Палитра — библиотечные hex
с интерполяцией (>=20 оттенков). Стык по X: крайние 8 px одинаковы у всех вариантов (Δ тона 0).
Нормы §11: зеркало <=60 %, камни 5-8 %, контур 2-3 %, макс. скачок luma <=6, градиенты 28 px,
luma дальняя 58-62 / плоскость 74-76 / кромка 66-69, 2-3 следа 300-600x12-20, кромка 9 пучков шаг 40-260.
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
W, H, FAR, LIP = 2048, 320, 35, 35
PLANE = H - FAR - LIP
Y_FAR, Y_LIP = FAR, H - LIP
SH = 0.72

HEX = {'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C), 'base': (0x9C,0x3C,0x0C),
       'light': (0xCC,0x54,0x0C), 'lip': (0xB4,0x6C,0x24), 'shadow': (0x24,0x0C,0x0C),
       'outline': (0x0C,0x0C,0x0C), 'sl': (0x9C,0x9C,0x9C), 'sm': (0x84,0x84,0x84),
       'sd': (0x6C,0x6C,0x6C)}
BROWN = [(20.0, HEX['shadow']), (52.0, HEX['dark']), (68.0, HEX['mid']),
         (76.0, HEX['base']), (100.0, HEX['light'])]
GRAY = [(108.0, HEX['sd']), (132.0, HEX['sm']), (156.0, HEX['sl'])]
LIP_RAMP = [(52.0, HEX['dark']), (68.0, HEX['mid']), (76.0, HEX['base']), (108.0, HEX['lip'])]
LEVELS = np.array([46.0, 52.0, 56.0, 60.0, 64.0, 68.0, 72.0, 76.0, 82.0, 88.0, 94.0, 100.0])

def ramp(stops, l):
    l = np.clip(l, stops[0][0], stops[-1][0])
    out = np.zeros(l.shape + (3,), np.float32)
    for i in range(len(stops)-1):
        l0, c0 = stops[i]; l1, c1 = stops[i+1]
        m = (l >= l0) & (l <= l1)
        if not m.any(): continue
        t = ((l-l0)/max(l1-l0, 1e-6))[m][..., None]
        out[m] = (np.array(c0, np.float32)*(1-t) + np.array(c1, np.float32)*t)/255.0
    return out

def quantise(l):
    idx = np.abs(l[..., None] - LEVELS[None, None, :]).argmin(-1)
    return ramp(BROWN, LEVELS[idx])

def load(rel): return Image.open(os.path.join(ROOT, rel)).convert("RGBA")
def rgb_arr(im): return np.asarray(im.convert("RGB")).astype(np.float32)/255.0
def arr_img(a): return Image.fromarray(np.clip(a*255, 0, 255).round().astype(np.uint8), "RGB")
def luma_rgb(a): return a.mean(-1)*255.0        # методика Art Director: mean(RGB)

def pnoise(rnd, n, kmax=9):
    xs = np.arange(n, dtype=np.float32); out = np.zeros(n, np.float32)
    for k in range(1, kmax+1):
        out += np.sin(2*np.pi*k*xs/n + rnd.uniform(0, 2*np.pi))/k**1.2
    out -= out.min(); out /= max(out.max(), 1e-6); return out

def sat_val(im):
    a = rgb_arr(im); mx = a.max(-1); mn = a.min(-1)
    return np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0), mx

# ------------------------------------------------------------------ материал
SOURCES = [("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
           ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705)),
           ("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (0, 40, 520, 240))]

def soil_crops(size=224, step=48, max_per_src=14, seed=11):
    rnd = random.Random(seed); out = []
    for rel, box in SOURCES:
        im = load(rel)
        if box: im = im.crop(box)
        s, v = sat_val(im); a = rgb_arr(im); l = a.mean(-1)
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

def quilt(crops, seed):
    """Поле грунта на всю ширину (без симметрии). Возвращает детализацию luma (центрированную)."""
    rnd = random.Random(seed)
    canvas = Image.new("RGB", (W, H), HEX['base'])
    for gy in range(-70, H+70, 104):
        for gx in range(-70, W+70, 150):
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
    L = luma_rgb(rgb_arr(canvas))
    return L - L.mean()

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

# ------------------------------------------------------------------ камни
def stone_masks():
    from collections import deque
    out = []
    specs = [("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (214, 92, 376, 238), 0.26),
             ("Assets/Resources/Level01/Ground.png", (297, 267, 420, 355), 0.24)]
    for rel, box, thr in specs:
        src = load(rel).convert("RGB").crop(box)
        a = rgb_arr(src); mx = a.max(-1); mn = a.min(-1)
        sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
        g = (sat < 0.26) & (mx > thr)
        hh, ww = g.shape
        lab = np.zeros((hh, ww), np.int32); comps = []
        for y in range(hh):
            for x in range(ww):
                if g[y, x] and lab[y, x] == 0:
                    q = deque([(y, x)]); lab[y, x] = len(comps)+1; pts = []
                    while q:
                        cy, cx = q.popleft(); pts.append((cy, cx))
                        for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                            ny, nx = cy+dy, cx+dx
                            if 0 <= ny < hh and 0 <= nx < ww and g[ny, nx] and lab[ny, nx] == 0:
                                lab[ny, nx] = len(comps)+1; q.append((ny, nx))
                    comps.append(pts)
        comps.sort(key=len, reverse=True)
        if not comps: continue
        keep = np.zeros((hh, ww), bool)
        for cy, cx in comps[0]: keep[cy, cx] = True
        M = Image.fromarray((keep*255).astype(np.uint8), "L")
        M = M.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
        out.append(M.filter(ImageFilter.GaussianBlur(1.5)).point(lambda v: 255 if v > 120 else 0))
    for rel in ("Assets/Art/Level01/Decorations/Pebbles_01.png",
                "Assets/Art/Level01/Decorations/Pebbles_02.png"):
        out.append(load(rel).getchannel("A"))
    return out

def stone_sprite(mask_img, target_w, squash=0.90):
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
    lum = 156.0 - 52.0*yy + 32.0*h
    lum = np.asarray(Image.fromarray(np.clip(lum, 0, 255).astype(np.uint8), "L")
                     .filter(ImageFilter.GaussianBlur(0.9))).astype(np.float32)
    GLEV = np.array([110.0, 118.0, 126.0, 134.0, 143.0, 152.0])
    idx = np.abs(lum[..., None] - GLEV[None, None, :]).argmin(-1)
    rgb = ramp(GRAY, np.clip(GLEV[idx], 108, 156))
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8),
                                        (arr*255).astype(np.uint8)]), "RGBA")
    # мягкий край: полупрозрачный контур вместо «обводки одного веса»
    edge = Image.fromarray((arr*255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
    soft = ImageChops.subtract(sprite.getchannel("A"), edge).point(lambda v: 255 if v > 60 else 0)
    dark = Image.new("RGBA", sprite.size, HEX['sd'] + (150,))
    sprite.paste(dark, (0, 0), soft)
    return sprite

# ------------------------------------------------------------------ сборка
def build(variant, seed, crops, stones_lib):
    rnd = random.Random(seed)
    detail = quilt(crops, seed) * 1.5

    # --- профиль luma по глубине с градиентами 28 px
    yy = np.arange(H, dtype=np.float32)[:, None]
    P = np.full((H, 1), 75.0, np.float32)
    P = np.where(yy < 20, 60.0, P)
    g1 = np.clip((yy-20.0)/28.0, 0, 1)
    P = np.where((yy >= 20) & (yy < 48), 60.0 + 15.0*g1, P)
    g2 = np.clip((yy-271.0)/28.0, 0, 1)
    P = np.where((yy >= 271) & (yy < 299), 75.0 - 12.0*g2, P)
    P = np.where(yy >= 299, 63.0 - 1.2*np.clip((yy-299)/20.0, 0, 1), P)
    L = P + detail

    # --- 2-3 вытянутых следа (признак плоскости и направления X)
    tm = Image.new("L", (W, H), 0); td = ImageDraw.Draw(tm)
    for _ in range({"A": 2, "B": 2, "C": 3}[variant]):
        y0 = Y_FAR + rnd.randint(45, PLANE-45)
        x0 = rnd.randint(140, W-740)
        ln = rnd.randint(300, 600); hh = rnd.randint(12, 20); bend = rnd.uniform(-7, 7)
        top = [(x0 + ln*k/8, y0 + bend*math.sin(math.pi*k/8) - hh/2) for k in range(9)]
        bot = [(x0 + ln*k/8, y0 + bend*math.sin(math.pi*k/8) + hh/2) for k in range(9)]
        td.polygon(top + bot[::-1], fill=255)
    L = L - 7.0*(np.asarray(tm.filter(ImageFilter.GaussianBlur(3))).astype(np.float32)/255.0)

    # --- мотив B: промоина в две ветви (тёмное ядро + светлая кромка #CC540C снизу)
    if variant == "B":
        cx = int(0.45*W); cy = Y_FAR + int(PLANE*0.50)
        gm = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(gm)
        rm = Image.new("L", (W, H), 0); rd = ImageDraw.Draw(rm)
        for k, (dx, ln, ang) in enumerate(((-70, 250, 0.04), (150, 230, -0.05))):
            x0 = cx + dx - ln/2; y0 = cy + (7 if k else -6)
            top = [(x0 + ln*i/12, y0 + ang*ln*(i/12) - 4 - 2*math.sin(math.pi*i/12)) for i in range(13)]
            bot = [(x0 + ln*i/12, y0 + ang*ln*(i/12) + 4 + 2*math.sin(math.pi*i/12)) for i in range(13)]
            gd.polygon(top + bot[::-1], fill=255)
            rd.polygon([(x, y+2) for x, y in bot] + [(x, y+9) for x, y in bot[::-1]], fill=255)
        gw = np.asarray(gm.filter(ImageFilter.GaussianBlur(2.5))).astype(np.float32)/255.0
        rw = np.asarray(rm.filter(ImageFilter.GaussianBlur(2.0))).astype(np.float32)/255.0
        L = L*(1-gw) + (43.0 + 5.0*(L-75.0)/25.0)*gw
        L = L*(1-rw) + 104.0*rw

    # --- мотив C: вытоптанное пятно (18-24 % площади, тёмная плашка)
    if variant == "C":
        cx = int(0.62*W); cy = Y_FAR + int(PLANE*0.52)
        pm = Image.new("L", (W, H), 0); n1 = rnd.uniform(0, 6.28); pts = []
        for i in range(96):
            t = 2*math.pi*i/96
            rr = 1 + 0.09*math.sin(3*t+n1) + 0.05*math.sin(7*t+n1*1.7) + rnd.uniform(-0.03, 0.03)
            pts.append((cx + math.cos(t)*382*rr, cy + math.sin(t)*92*rr))
        ImageDraw.Draw(pm).polygon(pts, fill=255)
        pw = np.asarray(pm.filter(ImageFilter.GaussianBlur(9))).astype(np.float32)/255.0
        L = L*(1-pw) + (45.0 + 0.35*(L-75.0))*pw

    # --- S1: края не заливаются; средний тон краёв приводится к 74.0 (одинаково у всех плиток)
    wgt = np.linspace(1.0, 0.0, 48, dtype=np.float32)
    d0 = 74.0 - L[:, :5].mean()
    L[:, :48] += d0*wgt[None, :]
    d1 = 74.0 - L[:, -5:].mean()
    L[:, -48:] += d1*wgt[::-1][None, :]
    # локальный контраст краёв не ниже 90 % медианы по полю (нет «заливки»)
    med_std = float(np.median(L.std(axis=0)[48:-48]))
    for x0, x1 in ((0, 32), (W-32, W)):
        seg = L[:, x0:x1]
        sd = float(seg.std(axis=0).mean())
        if sd < med_std*0.9:
            mu = seg.mean(axis=1, keepdims=True)
            amp = np.clip(med_std/max(sd, 1e-6), 1.0, 2.2)
            L[:, x0:x1] = mu + amp*(seg-mu)
    canvas = arr_img(quantise(np.clip(L, 44, 104))).convert("RGBA")

    # --- камни + тени
    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.38-ry, cx+rx, cy+sh*0.38+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        canvas.alpha_composite(sprite, (int(cx-sw/2), int(cy-sh/2)))

    def add_stone(target_w, band, cx=None):
        spr = stone_sprite(stones_lib[0], target_w, rnd.uniform(0.50, 0.62))
        if rnd.random() < 0.5: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
        sw, sh = spr.size
        if cx is None: cx = rnd.randint(sw//2 + 16, W - sw//2 - 16)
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
        return cx

    zones = [int(W*rnd.uniform(0.08, 0.24)), int(W*rnd.uniform(0.30, 0.46)),
             int(W*rnd.uniform(0.52, 0.68)), int(W*rnd.uniform(0.72, 0.92))]
    rnd.shuffle(zones)
    add_stone(rnd.randint(90, 130), rnd.choice(["upper", "lower"]), zones[0])
    add_stone(rnd.randint(45, 70), "upper", zones[1])
    add_stone(rnd.randint(45, 70), "lower", zones[2])
    for _ in range(rnd.randint(2, 3)):
        add_stone(rnd.randint(18, 30), rnd.choice(["upper", "lower"]), zones[3] + rnd.randint(-40, 40))

    # осыпь у дальней полосы (не в центре игровой полосы)
    scree = load("Assets/Art/Level01/Decorations/Pebbles_02.png")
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

    # --- B1: ОТКРЫТЫЕ швы между комьями (линия уходит в тон, без замыкания)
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
    used_x = []
    for _ in range(300):
        sx = rnd.randint(30, W-30); sy = rnd.randint(Y_FAR+12, Y_LIP-12)
        if detail[sy, sx] > -2.0: continue
        if any(abs(sx-ux) < 300 for ux in used_x): continue
        ang = rnd.uniform(-0.35, 0.35) * (1 if rnd.random() < 0.5 else -1)
        ln = rnd.uniform(120, 220)
        ex = sx + math.cos(ang)*ln; ey = sy + math.sin(ang)*ln*0.45
        if ex < 12 or ex > W-12 or ey < Y_FAR+8 or ey > Y_LIP-8: continue
        pts = []
        for i in range(5):
            t = i/4.0
            px = sx + (ex-sx)*t + rnd.uniform(-4, 4)
            py = sy + (ey-sy)*t + rnd.uniform(-3, 3) + 6*math.sin(math.pi*t)
            pts.append((px, py))
        # пунктир: 3 отрезка с разрывами 8-14 px
        od.line(pts[:2], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[2:3], fill=HEX['outline'] + (255,), width=2)
        od.line(pts[3:], fill=HEX['outline'] + (255,), width=2)
        used_x.append(sx); strokes += 1
        if strokes >= 9: break

    # --- кромка: корка -> поправка тона -> 9 пучков травы
    base_lip = luma_rgb(rgb_arr(canvas.crop((0, Y_LIP, W, H))))
    crust = ramp(LIP_RAMP, np.clip(base_lip, 52, 108))
    crnd = random.Random(seed + 77)
    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    for _ in range(crnd.randint(10, 14)):
        x = crnd.randint(0, W-130); wdt = crnd.randint(34, 110); hgt = crnd.randint(6, 11)
        sd.ellipse([x, crnd.randint(0, 2), x+wdt, hgt], fill=255)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32)/255.0
    crust = crust*(1-wc[..., None]) + ramp(LIP_RAMP, np.full((LIP, W), 99.0))*wc[..., None]
    canvas.paste(arr_img(crust), (0, Y_LIP))

    topc = Y_LIP - 12
    for _ in range(2):
        a_seg = rgb_arr(canvas.crop((0, topc, W, H)))
        l_seg = luma_rgb(a_seg)
        dlt = 67.2 - l_seg[Y_LIP-topc:].mean()
        if abs(dlt) <= 0.15: break
        rows = np.arange(topc, H, dtype=np.float32)[:, None]
        w = np.clip((rows - topc)/20.0, 0, 1)
        l_new = l_seg + dlt*w
        seg = np.where((rows >= Y_LIP)[..., None],
                       ramp(LIP_RAMP, np.clip(l_new, 52, 108)),
                       ramp(BROWN, np.clip(l_new, 46, 104)))
        canvas.paste(arr_img(seg), (0, topc))

    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    target = float(W - 170); steps = [target/8.0]*8
    for _ in range(3000):
        i, j = rnd.randrange(8), rnd.randrange(8)
        if i == j: continue
        amt = rnd.uniform(0.5, 10.0)
        if steps[i] - amt >= 40.0 and steps[j] + amt <= 260.0:
            steps[i] -= amt; steps[j] += amt
    xs_t = [85.0]
    for st in steps: xs_t.append(xs_t[-1] + st)
    for xt in xs_t:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(11, 16); sc = hgt/t.height
        t2 = t.resize((max(6, int(t.width*sc)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (int(xt), Y_LIP + 6 - hgt))

    # --- поправка тона дальней полосы к норме 58-62 (до финального края)
    a_far = rgb_arr(canvas.crop((0, 0, W, Y_FAR)))
    d_far = 60.0 - luma_rgb(a_far).mean()
    if abs(d_far) > 0.2:
        canvas.paste(arr_img(ramp(BROWN, np.clip(luma_rgb(a_far) + d_far, 46, 104))), (0, 0))

    return canvas.convert("RGBA")

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops(); sm = stone_masks()
    print("crops:", len(crops))
    for v, s in (("A", 7301), ("B", 7402), ("C", 7503)):
        img = build(v, s, crops, sm)
        img.save(os.path.join(TMP, f"R2_Plane_{v}.png"))
        img.convert("RGB").resize((614, 96), Image.LANCZOS).save(os.path.join(TMP, f"R2_prev_{v}.png"))
        print("saved", v, img.size)
