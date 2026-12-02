# -*- coding: utf-8 -*-
"""T-0051 R1 (v2) — плоскость пола арены. ТЗ: Docs/reports/T-0042_ARENA_ASSET_SPEC.md §11.

Ключевые отличия от итерации 1:
 - поле 2048 целиком, без оси симметрии (доля зеркала <= 60 %);
 - тональная шкала: luma-поле -> 14 градаций -> интерполяция библиотечных hex (20+ оттенков, D7);
 - градиенты 28 px на обеих границах полос; luma: дальняя 58-62 / плоскость 74-76 / кромка 66-69;
 - камни 5-8 % серого + тени #240C0C alpha 35 % (w 1.35x, h 0.22-0.30x);
 - контур #0C0C0C 2-3 % по тёмным швам 8-12 крупнейших комьев и по всем камням (2-3 px);
 - 2-3 вытянутых следа 300-600x12-20 px (#843C0C/#6C240C) как признак плоскости;
 - кромка: 7-9 пучков, шаг 40-260 px, >=3 силуэта + flipX, высота 8-16 px, корка #B46C24 ~20 % столбцов;
 - мотивы: A — камни, B — промоина (тёмное ядро + светлая кромка #CC540C снизу), C — вытоптанное пятно.
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
W, H = 2048, 320
FAR, LIP = 35, 35
PLANE = H - FAR - LIP
Y_FAR, Y_LIP = FAR, H - LIP
SH = 0.72

HEX = {'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C), 'base': (0x9C,0x3C,0x0C),
       'light': (0xCC,0x54,0x0C), 'lip': (0xB4,0x6C,0x24), 'shadow': (0x24,0x0C,0x0C),
       'outline': (0x0C,0x0C,0x0C), 'sl': (0x9C,0x9C,0x9C), 'sm': (0x84,0x84,0x84),
       'sd': (0x6C,0x6C,0x6C), 'gl': (0xB4,0xCC,0x0C), 'gd': (0x6C,0x84,0x0C)}
BROWN = [(20.0, HEX['shadow']), (52.0, HEX['dark']), (68.0, HEX['mid']),
         (76.0, HEX['base']), (100.0, HEX['light'])]
GRAY = [(108.0, HEX['sd']), (132.0, HEX['sm']), (156.0, HEX['sl'])]
LIP_RAMP = [(52.0, HEX['dark']), (68.0, HEX['mid']), (76.0, HEX['base']), (108.0, HEX['lip'])]
# 14 градаций коричневой шкалы (плоские заливки + интерполяция -> 20+ оттенков в кадре)
LEVELS = np.array([46.0, 52.0, 56.0, 60.0, 64.0, 68.0, 72.0, 76.0, 82.0, 88.0, 94.0, 100.0])

def _ramp(stops, l):
    l = np.clip(l, stops[0][0], stops[-1][0])
    out = np.zeros(l.shape + (3,), np.float32)
    for i in range(len(stops)-1):
        l0, c0 = stops[i]; l1, c1 = stops[i+1]
        m = (l >= l0) & (l <= l1)
        if not m.any(): continue
        t = ((l - l0) / max(l1-l0, 1e-6))[m][..., None]
        out[m] = (np.array(c0, np.float32)*(1-t) + np.array(c1, np.float32)*t)/255.0
    return out

def ramp_brown(l): return _ramp(BROWN, l)
def ramp_gray(l): return _ramp(GRAY, l)
def ramp_lip(l): return _ramp(LIP_RAMP, l)

def quantise_brown(l):
    idx = np.abs(l[..., None] - LEVELS[None, None, :]).argmin(-1)
    return ramp_brown(LEVELS[idx])

def load(rel): return Image.open(os.path.join(ROOT, rel)).convert("RGBA")
def rgb_arr(im): return np.asarray(im.convert("RGB")).astype(np.float32)/255.0
def arr_img(a): return Image.fromarray(np.clip(a*255, 0, 255).round().astype(np.uint8), "RGB")
def luma_rgb(a): return a.mean(-1)*255.0

def pnoise(rnd, n, kmax=9):
    xs = np.arange(n, dtype=np.float32); out = np.zeros(n, np.float32)
    for k in range(1, kmax+1):
        out += np.sin(2*np.pi*k*xs/n + rnd.uniform(0, 2*np.pi))/k**1.2
    out -= out.min(); out /= max(out.max(), 1e-6); return out

def sat_val(im):
    a = rgb_arr(im); mx = a.max(-1); mn = a.min(-1)
    return np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0), mx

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

def quilt(crops, seed, w=W, h=H, sx=150, sy=104):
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

# ---------------------------------------------------------------- камни
def stone_masks():
    """Силуэты камней из библиотеки: 2 средних + 2 мелких (Pebbles)."""
    from collections import deque
    out = []
    specs = [("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (214, 92, 376, 238), 0.26),
             ("Assets/Resources/Level01/Ground.png", (297, 267, 420, 355), 0.24)]
    for rel, box, mx_thr in specs:
        src = load(rel).convert("RGB").crop(box)
        a = rgb_arr(src)
        mx = a.max(-1); mn = a.min(-1)
        sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
        g = (sat < 0.26) & (mx > mx_thr)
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

def stone_sprite(mask_img, target_w, squash=0.95):
    """Силуэт камня -> 3 тона серого + блик + контур #0C0C0C (1-3 px в зависимости от размера)."""
    m = mask_img.filter(ImageFilter.GaussianBlur(0.8)).point(lambda v: 255 if v > 110 else 0)
    bb = m.getbbox()
    if bb: m = m.crop(bb)
    tw = max(14, int(target_w)); th = max(10, int(m.height*tw/max(1, m.width)*squash))
    m = m.resize((tw, th), Image.LANCZOS).point(lambda v: 255 if v > 120 else 0)
    arr = (np.asarray(m) > 127)
    rel = np.zeros(arr.shape, np.float32)
    for x in range(tw):
        col = np.where(arr[:, x])[0]
        if col.size == 0: continue
        y0, y1 = col.min(), col.max()
        span = max(1, y1 - y0)
        rel[y0:y1+1, x] = (np.arange(y0, y1+1) - y0)/span
    rgb = np.zeros((th, tw, 3), np.float32); rgb[:] = np.array(HEX['sm'], np.float32)/255.0
    rgb[rel < 0.30] = np.array(HEX['sl'], np.float32)/255.0
    rgb[rel > 0.74] = np.array(HEX['sd'], np.float32)/255.0
    spec = Image.new("L", (tw, th), 0)
    ImageDraw.Draw(spec).ellipse([tw*0.28, th*0.08, tw*0.60, th*0.32], fill=255)
    specm = np.asarray(spec.filter(ImageFilter.GaussianBlur(max(1.0, tw*0.05)))) > 110
    rgb[specm & arr] = np.array(HEX['sl'], np.float32)/255.0
    sprite = Image.fromarray(np.dstack([(rgb*255).round().astype(np.uint8),
                                        (arr*255).astype(np.uint8)]), "RGBA")
    k = 3 if tw >= 60 else (2 if tw >= 30 else 1)
    pad = k + 1
    out = Image.new("RGBA", (tw + 2*pad, th + 2*pad), (0, 0, 0, 0))
    out.alpha_composite(sprite, (pad, pad))
    big = m.filter(ImageFilter.MaxFilter(k*2 + 1))
    dil = Image.new("L", out.size, 0); dil.paste(big, (pad, pad))
    cur = out.getchannel("A")
    ring = ImageChops.subtract(dil, cur).point(lambda v: 255 if v > 90 else 0)
    out.paste(Image.new("RGBA", out.size, HEX['outline'] + (255,)), (0, 0), ring)
    out.putalpha(ImageChops.lighter(cur, ring))
    return out

# ---------------------------------------------------------------- сборка
def build(variant, seed, crops, stones_lib):
    rnd = random.Random(seed)
    detail = quilt(crops, seed)
    detail = detail * 1.5                                          # амплитуда структуры ~ +-30 luma

    yy = np.arange(H, dtype=np.float32)[:, None]
    P = np.full((H, 1), 75.0, np.float32)
    g1 = np.clip((yy - 20.0)/28.0, 0, 1)
    P = np.where(yy < 20, 60.0, P)
    P = np.where((yy >= 20) & (yy < 48), 60.0 + 15.0*g1, P)
    g2 = np.clip((yy - 271.0)/28.0, 0, 1)
    P = np.where((yy >= 271) & (yy < 299), 75.0 - 12.0*g2, P)
    P = np.where(yy >= 299, 63.0 - 1.2*np.clip((yy-299)/20.0, 0, 1), P)
    L = P + detail

    # --- следы (признак плоскости): мягкий сдвиг luma в вытянутых полосах
    d = ImageDraw.Draw(Image.new("L", (8, 8)))
    track_mask = Image.new("L", (W, H), 0)
    td = ImageDraw.Draw(track_mask)
    n_tracks = {"A": 2, "B": 2, "C": 3}[variant]
    for i in range(n_tracks):
        y0 = Y_FAR + rnd.randint(45, PLANE-45)
        x0 = rnd.randint(140, W-740)
        ln = rnd.randint(300, 600); hh = rnd.randint(12, 20)
        bend = rnd.uniform(-7, 7)
        top = [(x0 + ln*k/8, y0 + bend*math.sin(math.pi*k/8) - hh/2) for k in range(9)]
        bot = [(x0 + ln*k/8, y0 + bend*math.sin(math.pi*k/8) + hh/2) for k in range(9)]
        td.polygon(top + bot[::-1], fill=255)
    tm = np.asarray(track_mask.filter(ImageFilter.GaussianBlur(3))).astype(np.float32)/255.0
    L = L - 7.0*tm

    # --- мотив B: промоина (тёмное ядро + светлая кромка снизу)
    if variant == "B":
        cx = int(0.45*W); cy = Y_FAR + int(PLANE*0.50)
        gm = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(gm)
        rim = Image.new("L", (W, H), 0); rd = ImageDraw.Draw(rim)
        for k, (dx, ln, ang) in enumerate(((-70, 250, 0.04), (150, 230, -0.05))):
            x0 = cx + dx - ln/2; y0 = cy + (7 if k else -6)
            top = [(x0 + ln*i/12, y0 + ang*ln*(i/12) - 4 - 2*math.sin(math.pi*i/12)) for i in range(13)]
            bot = [(x0 + ln*i/12, y0 + ang*ln*(i/12) + 4 + 2*math.sin(math.pi*i/12)) for i in range(13)]
            gd.polygon(top + bot[::-1], fill=255)
            rd.polygon([(x, y+2) for x, y in bot] + [(x, y+7) for x, y in bot[::-1]], fill=255)
        gw = np.asarray(gm.filter(ImageFilter.GaussianBlur(2.5))).astype(np.float32)/255.0
        rw = np.asarray(rim.filter(ImageFilter.GaussianBlur(2.0))).astype(np.float32)/255.0
        L = L*(1-gw) + (46.0 + 5.0*(L-75.0)/25.0)*gw
        L = L*(1-rw) + (101.0)*rw

    # --- мотив C: вытоптанное пятно 18-24 % площади, luma 68-71, 3-5 дуг #6C240C
    if variant == "C":
        cx = int(0.62*W); cy = Y_FAR + int(PLANE*0.52)
        pm = Image.new("L", (W, H), 0)
        n1 = rnd.uniform(0, 6.28); pts = []
        for i in range(96):
            t = 2*math.pi*i/96
            rr = 1 + 0.09*math.sin(3*t+n1) + 0.05*math.sin(7*t+n1*1.7) + rnd.uniform(-0.03, 0.03)
            pts.append((cx + math.cos(t)*382*rr, cy + math.sin(t)*92*rr))
        ImageDraw.Draw(pm).polygon(pts, fill=255)
        pw = np.asarray(pm.filter(ImageFilter.GaussianBlur(9))).astype(np.float32)/255.0
        L = L*(1-pw) + (50.0 + 0.35*(L-75.0))*pw

    # --- краевые зоны 32 px: нейтральный тон, без зеркала
    for x0, x1, ramp in ((0, 32, np.linspace(1.0, 0.0, 32)), (W-32, W, np.linspace(0.0, 1.0, 32))):
        wgt = ramp[None, :]
        sl = L[:, x0:x1]; rowmean = sl.mean(axis=1, keepdims=True)
        L[:, x0:x1] = sl*(1-wgt*0.70) + (75.0 + 0.40*(sl-rowmean))*(wgt*0.70)

    canvas = arr_img(quantise_brown(np.clip(L, 44, 104))).convert("RGBA")

    # --- камни + тени
    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.38-ry, cx+rx, cy+sh*0.38+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        canvas.alpha_composite(sprite, (int(cx - sw/2), int(cy - sh/2)))

    mids = {"A": [120, 114, 108, 100, 92, 84],
            "B": [116, 110, 104, 96, 88, 80, 72],
            "C": [110, 104, 98, 92, 84, 76, 68, 60]}[variant]
    xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92),
           "B": (0.10, 0.26, 0.42, 0.58, 0.72, 0.86, 0.95),
           "C": (0.08, 0.22, 0.36, 0.50, 0.63, 0.76, 0.88, 0.96)}[variant]
    for i, tw in enumerate(mids):
        place_stone(stone_sprite(stones_lib[i % 2], tw, 0.86),
                    int(xsf[i]*W), Y_FAR + int(PLANE*rnd.uniform(0.30, 0.72)))
    for i in range(9):
        tw = rnd.randint(13, 28)
        place_stone(stone_sprite(stones_lib[2 + (i % 2)], tw, 0.95),
                    int(rnd.uniform(70, W-70)), Y_FAR + int(PLANE*rnd.uniform(0.08, 0.92)))

    # --- контур #0C0C0C: тёмные швы 8-12 крупнейших комьев + камни
    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    # локальные максимумы сглаженного поля = центры комьев
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(7.0))).astype(np.float32) - 96.0
    bimg = Image.fromarray(np.clip(blur*4 + 128, 0, 255).astype(np.uint8), "L")
    mx = np.asarray(bimg.filter(ImageFilter.MaxFilter(41))) == np.asarray(bimg)
    cand = np.argwhere(mx & plane & (blur > np.percentile(blur[plane], 72)))
    rnd.shuffle(cand.tolist())
    picks = []
    for cy, cx in cand:
        if all((cy-py)**2 + (cx-px)**2 > 210**2 for py, px in picks):
            picks.append((int(cy), int(cx)))
        if len(picks) >= 12: break
    od = ImageDraw.Draw(canvas)
    for (cy, cx) in picks:
        rx = rnd.uniform(34, 54); ry = rnd.uniform(20, 32)
        pts = []
        for i in range(22):
            t = 2*math.pi*i/22
            k = 1 + rnd.uniform(-0.16, 0.16)
            pts.append((cx + math.cos(t)*rx*k, cy + math.sin(t)*ry*k))
        pts.append(pts[0])
        od.line(pts, fill=HEX['outline'] + (255,), width=4, joint="curve")

    # --- кромка: корка (светлая сухая земля) -> поправка тона -> 9 пучков травы
    base_lip = luma_rgb(rgb_arr(canvas.crop((0, Y_LIP, W, H))))
    crust = ramp_lip(np.clip(base_lip, 52, 108))
    crnd = random.Random(seed + 77)
    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    for _ in range(crnd.randint(10, 14)):
        x = crnd.randint(0, W - 130)
        wdt = crnd.randint(34, 110); hgt = crnd.randint(6, 11)
        sd.ellipse([x, crnd.randint(0, 2), x + wdt, hgt], fill=255)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32)/255.0
    bright = ramp_lip(np.full((LIP, W), 99.0))
    crust = crust*(1-wc[..., None]) + bright*wc[..., None]
    canvas.paste(arr_img(crust), (0, Y_LIP))

    # поправка luma кромки к норме 66-69 (до травы, чтобы не стереть пучки)
    a_lip = rgb_arr(canvas.crop((0, Y_LIP, W, H)))
    dlt = 67.2 - luma_rgb(a_lip).mean()
    if abs(dlt) > 0.2:
        l_new = np.clip(luma_rgb(a_lip) + dlt, 52, 108)
        l_new = l_new*(1 - 0.5*np.exp(-np.arange(LIP, dtype=np.float32)[:, None]/3.0)) + \
                luma_rgb(a_lip)*(0.5*np.exp(-np.arange(LIP, dtype=np.float32)[:, None]/3.0))
        canvas.paste(arr_img(ramp_lip(l_new)), (0, Y_LIP))

    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    target = float(W - 170)
    steps = [236.0]*8
    for _ in range(400):
        steps = [rnd.uniform(40.0, 260.0) for _ in range(8)]
        diff = target - sum(steps)
        steps = [min(260.0, max(40.0, st + diff/8.0)) for st in steps]
        diff = target - sum(steps)
        steps[0] = min(260.0, max(40.0, steps[0] + diff))
        if abs(target - sum(steps)) < 1.0: break
    xs_t = [85.0]
    for st in steps: xs_t.append(xs_t[-1] + st)
    for xt in xs_t:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(10, 16)
        sc = hgt/t.height
        t2 = t.resize((max(5, int(t.width*sc)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (int(xt), Y_LIP + 2 - int(hgt*0.45)))

    # --- краевые зоны 32 px: нейтральный тон, без зеркала
    for x0, x1, ramp in ((0, 32, np.linspace(1.0, 0.0, 32)), (W-32, W, np.linspace(0.0, 1.0, 32))):
        wgt = ramp[None, :]
        sl = L[:, x0:x1]; rowmean = sl.mean(axis=1, keepdims=True)
        L[:, x0:x1] = sl*(1-wgt*0.70) + (75.0 + 0.40*(sl-rowmean))*(wgt*0.70)

    canvas = arr_img(quantise_brown(np.clip(L, 44, 104))).convert("RGBA")

    # --- камни + тени
    def place_stone(sprite, cx, cy):
        nonlocal canvas
        sw, sh = sprite.size
        lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        rx = sw*1.35/2.0; ry = max(2.0, sh*rnd.uniform(0.22, 0.30)/2.0)
        ImageDraw.Draw(lay).ellipse([cx-rx, cy+sh*0.38-ry, cx+rx, cy+sh*0.38+ry],
                                    fill=HEX['shadow'] + (int(0.30*255),))
        canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(3.2)))
        canvas.alpha_composite(sprite, (int(cx - sw/2), int(cy - sh/2)))

    mids = {"A": [120, 114, 108, 100, 92, 84],
            "B": [116, 110, 104, 96, 88, 80, 72],
            "C": [110, 104, 98, 92, 84, 76, 68, 60]}[variant]
    xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92),
           "B": (0.10, 0.26, 0.42, 0.58, 0.72, 0.86, 0.95),
           "C": (0.08, 0.22, 0.36, 0.50, 0.63, 0.76, 0.88, 0.96)}[variant]
    for i, tw in enumerate(mids):
        place_stone(stone_sprite(stones_lib[i % 2], tw, 0.86),
                    int(xsf[i]*W), Y_FAR + int(PLANE*rnd.uniform(0.30, 0.72)))
    for i in range(9):
        tw = rnd.randint(13, 28)
        place_stone(stone_sprite(stones_lib[2 + (i % 2)], tw, 0.95),
                    int(rnd.uniform(70, W-70)), Y_FAR + int(PLANE*rnd.uniform(0.08, 0.92)))

    # --- контур #0C0C0C: тёмные швы 8-12 крупнейших комьев + камни
    plane = np.zeros((H, W), bool); plane[Y_FAR:Y_LIP] = True
    # локальные максимумы сглаженного поля = центры комьев
    dimg = Image.fromarray(np.clip(detail + 96.0, 0, 255).astype(np.uint8), "L")
    blur = np.asarray(dimg.filter(ImageFilter.GaussianBlur(7.0))).astype(np.float32) - 96.0
    bimg = Image.fromarray(np.clip(blur*4 + 128, 0, 255).astype(np.uint8), "L")
    mx = np.asarray(bimg.filter(ImageFilter.MaxFilter(41))) == np.asarray(bimg)
    cand = np.argwhere(mx & plane & (blur > np.percentile(blur[plane], 72)))
    rnd.shuffle(cand.tolist())
    picks = []
    for cy, cx in cand:
        if all((cy-py)**2 + (cx-px)**2 > 210**2 for py, px in picks):
            picks.append((int(cy), int(cx)))
        if len(picks) >= 12: break
    od = ImageDraw.Draw(canvas)
    for (cy, cx) in picks:
        rx = rnd.uniform(34, 54); ry = rnd.uniform(20, 32)
        pts = []
        for i in range(22):
            t = 2*math.pi*i/22
            k = 1 + rnd.uniform(-0.16, 0.16)
            pts.append((cx + math.cos(t)*rx*k, cy + math.sin(t)*ry*k))
        pts.append(pts[0])
        od.line(pts, fill=HEX['outline'] + (255,), width=4, joint="curve")

    # --- кромка: корка (светлая сухая земля) + 9 пучков травы + поправка тона
    base_lip = luma_rgb(rgb_arr(canvas.crop((0, Y_LIP, W, H))))
    crust = ramp_lip(np.clip(base_lip, 52, 108))
    crnd = random.Random(seed + 77)
    spot = Image.new("L", (W, LIP), 0); sd = ImageDraw.Draw(spot)
    for _ in range(crnd.randint(10, 14)):
        x = crnd.randint(0, W - 130)
        wdt = crnd.randint(34, 110); hgt = crnd.randint(6, 11)
        sd.ellipse([x, crnd.randint(0, 2), x + wdt, hgt], fill=255)
    wc = np.asarray(spot.filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32)/255.0
    bright = ramp_lip(np.full((LIP, W), 99.0))
    crust = crust*(1-wc[..., None]) + bright*wc[..., None]
    canvas.paste(arr_img(crust), (0, Y_LIP))

    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    target = float(W - 170)
    for _ in range(400):
        steps = [rnd.uniform(40.0, 260.0) for _ in range(8)]
        diff = target - sum(steps)
        steps = [min(260.0, max(40.0, st + diff/8.0)) for st in steps]
        diff = target - sum(steps)
        steps[0] = min(260.0, max(40.0, steps[0] + diff))
        if abs(target - sum(steps)) < 1.0: break
    xs_t = [85.0]
    for st in steps: xs_t.append(xs_t[-1] + st)
    for xt in xs_t:
        t = tufts[rnd.randint(0, 2)]
        hgt = rnd.randint(10, 16)
        sc = hgt/t.height
        t2 = t.resize((max(5, int(t.width*sc)), hgt), Image.LANCZOS)
        if rnd.random() < 0.5: t2 = t2.transpose(Image.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(t2, (int(xt), Y_LIP + 2 - int(hgt*0.45)))

    # поправка luma кромки к норме 66-69
    a_lip = rgb_arr(canvas.crop((0, Y_LIP, W, H)))
    dlt = 67.2 - luma_rgb(a_lip).mean()
    if abs(dlt) > 0.3:
        canvas.paste(arr_img(ramp_lip(np.clip(luma_rgb(a_lip) + dlt, 52, 108))), (0, Y_LIP))

    # --- краевые зоны 32 px: нейтральный тон; крайние 8 px идентичны у всех вариантов (шов <=5)
    a = rgb_arr(canvas); l = luma_rgb(a)
    nrnd = random.Random(4242)
    edge_noise = np.array([nrnd.uniform(-1.2, 1.2) for _ in range(8)], np.float32)
    for x0, x1, ramp in ((0, 32, np.linspace(1.0, 0.0, 32)), (W-32, W, np.linspace(0.0, 1.0, 32))):
        wgt = ramp[None, :]
        sl = l[:, x0:x1]; rowmean = sl.mean(axis=1, keepdims=True)
        l2 = sl*(1-wgt*0.72) + (75.0 + 0.40*(sl-rowmean))*(wgt*0.72)
        a[:, x0:x1] = ramp_brown(np.clip(l2, 46, 104))
    for x0 in (0, W-8):
        for i in range(8):
            col = 74.5 + edge_noise[i] + 0.8*np.sin(np.arange(H)/9.0 + i)
            a[:, x0+i] = ramp_brown(np.clip(col[:, None], 46, 104))[:, 0, :]
    return arr_img(a).convert("RGBA")


if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops()
    print("crops:", len(crops))
    sm = stone_masks()
    for v, s in (("A", 7301), ("B", 7402), ("C", 7503)):
        img = build(v, s, crops, sm)
        img.save(os.path.join(TMP, f"R1_Plane_{v}.png"))
        img.convert("RGB").resize((614, 96), Image.LANCZOS).save(os.path.join(TMP, f"R1_prev_{v}.png"))
        print("saved", v, img.size)
