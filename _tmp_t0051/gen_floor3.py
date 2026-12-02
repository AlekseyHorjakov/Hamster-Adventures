# -*- coding: utf-8 -*-
"""T-0051 v3: база пола — «квилт» из реальных библиотечных кропов грунта (1:1, PPU 100),
без крупных камней, с квантованием в библиотечную палитру. Мотивы — из библиотеки.
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP  = os.path.join(ROOT, "_tmp_t0051")
W, H, FAR, LIP = 2048, 320, 35, 35
PLANE = H - FAR - LIP
Y_FAR, Y_LIP, EDGE = FAR, H - LIP, 32

C = {'base': (0x9C,0x3C,0x0C), 'dark': (0x6C,0x24,0x0C), 'mid': (0x84,0x3C,0x0C),
     'light': (0xCC,0x54,0x0C), 'lip': (0xB4,0x6C,0x24), 'out': (0x0C,0x0C,0x0C),
     'shd': (0x24,0x0C,0x0C), 'sl': (0x9C,0x9C,0x9C), 'sm': (0x84,0x84,0x84),
     'sd': (0x6C,0x6C,0x6C), 'gl': (0xB4,0xCC,0x0C), 'gd': (0x6C,0x84,0x0C)}
PAL = list(C.values())

def load(rel): return Image.open(os.path.join(ROOT, rel)).convert("RGBA")
def rgb_arr(im): return np.asarray(im.convert("RGB")).astype(np.float32) / 255.0
def arr_img(a): return Image.fromarray(np.clip(a*255, 0, 255).round().astype(np.uint8), "RGB")

def pnoise(rnd, n=W, kmax=9, amp=1.0):
    xs = np.arange(n, dtype=np.float32); out = np.zeros(n, np.float32)
    for k in range(1, kmax+1):
        out += (amp / k**1.2) * np.sin(2*np.pi*k*xs/n + rnd.uniform(0, 2*np.pi))
    out -= out.min(); out /= max(out.max(), 1e-6); return out

def sat_val(im):
    a = rgb_arr(im); mx = a.max(-1); mn = a.min(-1)
    sat = np.where(mx > 0, (mx-mn)/np.maximum(mx, 1e-6), 0)
    return sat, mx

def gray_mask(im):
    s, v = sat_val(im)
    return (s < 0.20) & (v > 0.25)

# ---------------------------------------------------------- источники грунта
SOURCES = [("Assets/Resources/Level01/Ground.png", (0, 205, 2172, 530)),
           ("Assets/Art/Level01/ModularSlices/Ground_Tile.png", (0, 300, 1400, 705)),
           ("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png", (0, 40, 520, 240))]

def soil_crops(size=224, step=56, max_per_src=14, seed=11):
    """Кропы грунта без крупных камней (1:1, PPU 100)."""
    rnd = random.Random(seed); out = []
    for rel, box in SOURCES:
        im = load(rel)
        if box: im = im.crop(box)
        g = gray_mask(im).astype(np.float32)
        lum = 0.299*rgb_arr(im)[...,0] + 0.587*rgb_arr(im)[...,1] + 0.114*rgb_arr(im)[...,2]
        cands = []
        for y in range(0, im.height-size+1, step):
            for x in range(0, im.width-size+1, step):
                gf = g[y:y+size, x:x+size].mean()
                std = lum[y:y+size, x:x+size].std()
                blk = lum[y:y+size, x:x+size]
                roots = (blk > 0.55).mean()
                green = (rgb_arr(im)[y:y+size, x:x+size, 1] > rgb_arr(im)[y:y+size, x:x+size, 0]).mean()
                if gf < 0.010 and 0.030 < std < 0.13 and roots < 0.004 and green < 0.002:
                    cands.append((gf, x, y, std))
        cands.sort()
        rnd.shuffle(cands)
        take = cands[:max_per_src]
        for gf, x, y, std in take:
            out.append(im.crop((x, y, x+size, y+size)))
    return out

def quilt(crops, seed, spacing=168):
    rnd = random.Random(seed)
    canvas = Image.new("RGBA", (W, H), C['base'] + (255,))
    xs = list(range(-60, W+60, spacing)); ys = list(range(-40, H+40, spacing))
    for gy in ys:
        for gx in xs:
            c = rnd.choice(crops)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_LEFT_RIGHT)
            if rnd.random() < 0.5: c = c.transpose(Image.FLIP_TOP_BOTTOM)
            px = gx + rnd.randint(-34, 34); py = gy + rnd.randint(-30, 30)
            m = Image.new("L", c.size, 0)
            ImageDraw.Draw(m).rectangle([44, 44, c.width-44, c.height-44], fill=255)
            m = m.filter(ImageFilter.GaussianBlur(42))
            tmp = canvas.crop((px, py, px+c.width, py+c.height))
            tmp = Image.composite(c, tmp, m)
            canvas.paste(tmp, (px, py))
    return canvas

def palettize(im, dark_q=0.13, mid_q=0.36, light_q=0.93, gray_q=(0.45, 0.63)):
    a = rgb_arr(im)
    s, v = sat_val(im)
    luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
    gray = s < 0.16
    br = ~gray
    vals = luma[br]
    t1, t2, t3 = np.quantile(vals, [dark_q, mid_q, light_q])
    out = np.zeros_like(a)
    out[:] = np.array(C['base'], np.float32)/255
    out[br & (luma < t2)] = np.array(C['mid'], np.float32)/255
    out[br & (luma < t1)] = np.array(C['dark'], np.float32)/255
    out[br & (luma > t3)] = np.array(C['light'], np.float32)/255
    out[gray & (luma < gray_q[0])] = np.array(C['sd'], np.float32)/255
    out[gray & (luma >= gray_q[0]) & (luma < gray_q[1])] = np.array(C['sm'], np.float32)/255
    out[gray & (luma >= gray_q[1])] = np.array(C['sl'], np.float32)/255
    return out, (t1, t2, t3)

# ---------------------------------------------------------- мотивы
def feather_paste(canvas, patch, pos, blur=10):
    m = Image.new("L", patch.size, 0)
    pad = max(6, int(min(patch.size)*0.10))
    ImageDraw.Draw(m).rectangle([pad, pad, patch.width-pad, patch.height-pad], fill=255)
    m = m.filter(ImageFilter.GaussianBlur(blur))
    tmp = canvas.crop((pos[0], pos[1], pos[0]+patch.width, pos[1]+patch.height))
    canvas.paste(Image.composite(patch, tmp, m), pos)

def contact_shadow(canvas, cx, cy, rx, ry, alpha=95):
    lay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(lay).ellipse([cx-rx, cy-ry, cx+rx, cy+ry], fill=C['shd'] + (alpha,))
    canvas.alpha_composite(lay.filter(ImageFilter.GaussianBlur(max(2.5, ry*0.5))))

def big_gray_blobs(rel, box, min_area=4000):
    im = load(rel)
    if box: im = im.crop(box)
    g = Image.fromarray((gray_mask(im)*255).astype(np.uint8), "L")
    a = np.asarray(g) > 127
    lab = np.zeros(a.shape, np.int32); cur = 0; res = []
    from collections import deque
    for y in range(a.shape[0]):
        for x in range(a.shape[1]):
            if a[y, x] and lab[y, x] == 0:
                cur += 1; q = deque([(y, x)]); lab[y, x] = cur
                ys, xs = [], []
                while q:
                    cy, cx = q.popleft(); ys.append(cy); xs.append(cx)
                    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                        ny, nx = cy+dy, cx+dx
                        if 0 <= ny < a.shape[0] and 0 <= nx < a.shape[1] and a[ny, nx] and lab[ny, nx] == 0:
                            lab[ny, nx] = cur; q.append((ny, nx))
                if len(ys) > min_area:
                    res.append((len(ys), min(xs), min(ys), max(xs), max(ys)))
    res.sort(reverse=True)
    return im, res

def motif_A(canvas, rnd):
    """Крупный вкопанный валун: патч из библиотеки (камень + грунт), 1:1, сплющен по Y."""
    cx = int(0.15*W); cy = Y_FAR + int(PLANE*0.56)
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png")
    patch = fill.crop((236, 86, 438, 226))          # камень + окружающий грунт
    patch = patch.resize((int(patch.width*1.15), int(patch.height*0.92)), Image.LANCZOS)
    contact_shadow(canvas, cx+6, cy+int(patch.height*0.40), int(patch.width*0.55), 26, 92)
    feather_paste(canvas, patch, (cx-patch.width//2, cy-patch.height//2), blur=14)
    d = ImageDraw.Draw(canvas)
    for ang, ln in ((-0.06, 150), (0.34, 110), (3.10, 100)):
        x0 = cx + math.cos(ang)*(patch.width*0.46); y0 = cy + math.sin(ang)*(patch.height*0.36)
        x1 = x0 + math.cos(ang)*ln; y1 = y0 + math.sin(ang)*ln*0.45
        d.line([(x0, y0), ((x0+x1)/2, (y0+y1)/2-5), (x1, y1)], fill=C['out']+(255,), width=5, joint="curve")
        d.line([(x0, y0), ((x0+x1)/2, (y0+y1)/2-5), (x1, y1)], fill=C['dark']+(255,), width=2, joint="curve")
    return cx

def root_branch(d, rnd, x, y, ang, length, width, depth):
    if depth <= 0 or length < 9: return
    n = max(4, int(length/7)); pts = [(x, y)]; cx, cy, ca = x, y, ang
    for _ in range(n):
        ca += rnd.uniform(-0.22, 0.22)
        cx += math.cos(ca)*length/n; cy += math.sin(ca)*length/n*0.5
        pts.append((cx, cy))
    d.line(pts, fill=C['out']+(255,), width=width+4, joint="curve")
    d.line(pts, fill=C['dark']+(255,), width=width, joint="curve")
    if rnd.random() < 0.85:
        root_branch(d, rnd, pts[-1][0], pts[-1][1], ang+rnd.uniform(0.25, 0.75), length*0.55, max(3, width-3), depth-1)
    if rnd.random() < 0.55:
        root_branch(d, rnd, cx, cy, ang-rnd.uniform(0.25, 0.7), length*0.5, max(3, width-3), depth-1)

def motif_B(canvas, rnd):
    cx = int(0.45*W); cy = Y_FAR + int(PLANE*0.50)
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png")
    mound = fill.crop((60, 120, 300, 232))
    mound = mound.resize((int(mound.width*1.0), int(mound.height*0.75)), Image.LANCZOS)
    contact_shadow(canvas, cx-20, cy+42, 150, 22, 80)
    feather_paste(canvas, mound, (cx-170, cy-70), blur=16)
    d = ImageDraw.Draw(canvas)
    for ox, oy, ang, ln, wd in ((-92, 26, 0.12, 140, 9), (-16, 40, 0.55, 115, 8),
                                (40, 12, -0.26, 130, 9), (118, 30, 0.16, 100, 7)):
        root_branch(d, rnd, cx+ox, cy+oy, ang, ln, wd, 3)
    return cx

def motif_C(canvas, rnd):
    cx = int(0.75*W); cy = Y_FAR + int(PLANE*0.52)
    fill = load("Assets/Art/Level01/ModularSlices/GroundFill_Tile.png")
    trod = fill.crop((30, 150, 330, 236))            # уплотнённый грунт
    trod = trod.resize((int(trod.width*1.55), int(trod.height*1.25)), Image.LANCZOS)
    # пятно: маска-эллипс с рваными краями
    m = Image.new("L", trod.size, 0)
    d0 = ImageDraw.Draw(m)
    pts = [(trod.width/2 + math.cos(2*math.pi*i/28)*trod.width*0.5*(1+rnd.uniform(-0.10, 0.10)),
            trod.height/2 + math.sin(2*math.pi*i/28)*trod.height*0.46*(1+rnd.uniform(-0.12, 0.12))) for i in range(28)]
    d0.polygon(pts, fill=255)
    m = m.filter(ImageFilter.GaussianBlur(9))
    tmp = canvas.crop((cx-trod.width//2, cy-trod.height//2, cx-trod.width//2+trod.width, cy-trod.height//2+trod.height))
    canvas.paste(Image.composite(trod, tmp, m), (cx-trod.width//2, cy-trod.height//2))
    # контур пятна
    out = m.point(lambda v: 255 if v > 110 else 0)
    ring = ImageChops.subtract(out, out.filter(ImageFilter.MinFilter(7)))
    full = Image.new("L", canvas.size, 0)
    full.paste(ring, (cx-trod.width//2, cy-trod.height//2))
    canvas.paste(Image.new("RGBA", canvas.size, C['dark']+(255,)), (0, 0), full)
    return cx

def scatter_pebbles(canvas, rnd, avoid_x, n=7):
    peb = [load("Assets/Art/Level01/Decorations/Pebbles_01.png"),
           load("Assets/Art/Level01/Decorations/Pebbles_02.png")]
    placed = []
    for _ in range(n):
        for _t in range(60):
            x = rnd.randint(110, W-190); y = rnd.randint(Y_FAR+24, Y_LIP-28)
            if abs(x-avoid_x) > 210 and all(abs(x-px) > 150 or abs(y-py) > 44 for px, py in placed): break
        p = rnd.choice(peb); s = rnd.uniform(0.6, 0.95)
        p = p.resize((int(p.width*s), int(p.height*s)), Image.LANCZOS)
        contact_shadow(canvas, x+p.width/2+2, y+p.height*0.92, p.width*0.5, p.height*0.26, 85)
        canvas.alpha_composite(p, (x, y)); placed.append((x, y))

# ---------------------------------------------------------- полосы
def apply_far_strip(canvas, rnd):
    a = rgb_arr(canvas)
    strip = a[:Y_FAR].copy()
    for src, dst in ((C['base'], C['mid']), (C['light'], C['base']), (C['mid'], C['dark']), (C['sl'], C['sm']), (C['sm'], C['sd'])):
        m = np.all(np.abs(strip - np.array(src, np.float32)) < 1.5, -1)
        strip[m] = dst
    ramp = np.linspace(1.0, 0.905, Y_FAR, np.float32)[:, None, None]
    strip *= ramp
    out = a.copy()
    n = pnoise(rnd, W, kmax=9)
    w = (np.clip((Y_FAR + 6 - np.arange(Y_FAR+6)[:, None]) / 14.0, 0, 1) ** 1.4)   # 0..1, макс у стены
    w = np.repeat(w, W, axis=1)[..., None]
    out[:Y_FAR+6] = out[:Y_FAR+6]*(1-w) + np.concatenate([strip, strip[-6:]], 0)*w
    canvas.paste(arr_img(out), (0, 0))

def apply_lip(canvas, rnd):
    lip = Image.new("RGBA", (W, LIP), C['dark'] + (255,))
    a = np.zeros((LIP, W, 3), np.float32); a[:] = np.array(C['dark'], np.float32)/255
    rng = np.random.RandomState(77)
    # фасетки разреза грунта (мелкие комки), 1:1 стиль
    d = ImageDraw.Draw(lip)
    for _ in range(46):
        x = rng.randint(-20, W+10); y = rng.randint(6, LIP-2)
        rx = rng.randint(12, 34); ry = rng.randint(4, 8)
        col = C['mid'] if rng.rand() < 0.55 else (C['lip'] if rng.rand() < 0.5 else C['dark'])
        d.ellipse([x, y, x+rx, y+ry], fill=col + (255,))
    # верхний контур кромки — толстый тёмный, с периодической неровностью
    n = pnoise(rnd, W, kmax=13)
    ys = (1 + n*4).astype(int)
    d.line([(0, 3), (W, 3)], fill=C['out'] + (255,), width=1)
    for x in range(W):
        d.line([(x, 0), (x, int(1+ys[x]))], fill=C['out'] + (255,))
    # травяные пучки (библиотечные), редко, лёгкий навес над кромкой
    tufts = [load("Assets/Art/Level01/Plants/Grass_Tuft_01.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_02.png"),
             load("Assets/Art/Level01/Plants/Grass_Tuft_03.png")]
    x = 150
    while x < W-150:
        t = tufts[rnd.randint(0, 2)]; s = rnd.uniform(0.6, 0.85)
        t2 = t.resize((max(6, int(t.width*s)), max(6, int(t.height*s))), Image.LANCZOS)
        lip.alpha_composite(t2, (x, 2-int(t2.height*0.6)))
        x += rnd.randint(170, 300)
    canvas.paste(lip, (0, Y_LIP))

def edge_neutral(canvas):
    a = rgb_arr(canvas)
    mean = a[:, :EDGE].reshape(-1, 3).mean(0)
    tgt = np.array(C['base'], np.float32)*0.9 + mean*0.1
    for x0, x1, ramp in ((0, EDGE, np.linspace(1.0, 0.0, EDGE)), (W-EDGE, W, np.linspace(0.0, 1.0, EDGE))):
        r = ramp[None, :, None]
        a[:, x0:x1] = a[:, x0:x1]*(1-r*0.5) + tgt*(r*0.5)
    canvas.paste(arr_img(a), (0, 0))

def snap(im):
    a = np.asarray(im.convert("RGB")).astype(np.int32)
    pal = np.array(PAL, np.int32); flat = a.reshape(-1, 3)
    d = ((flat[:, None, :]-pal[None, :, :])**2).sum(-1)
    out = pal[d.argmin(1)].reshape(a.shape).astype(np.uint8)
    res = Image.fromarray(out, "RGB").convert("RGBA"); res.putalpha(im.getchannel("A"))
    return res

def build(variant, seed, crops):
    rnd = random.Random(seed)
    base = quilt(crops, seed)
    rgb, thr = palettize(base)
    canvas = Image.fromarray((rgb*255).round().astype(np.uint8), "RGB").convert("RGBA")
    cx = {"A": motif_A, "B": motif_B, "C": motif_C}[variant](canvas, rnd)
    scatter_pebbles(canvas, rnd, cx)
    apply_far_strip(canvas, rnd)
    apply_lip(canvas, rnd)
    edge_neutral(canvas)
    return snap(canvas), thr

def build_far_shadow(seed):
    rnd = random.Random(seed); h = 128
    ys = np.arange(h, dtype=np.float32)[:, None]
    n = pnoise(rnd, W, kmax=13)[None, :]; n2 = pnoise(rnd, W, kmax=5)[None, :]
    base = np.clip(1.0 - ys/(h-1), 0, 1)**1.25
    alpha = base*(0.72 + 0.28*(0.6*n + 0.4*n2))
    alpha = np.where(base < 0.08 + 0.14*n, alpha*0.30, alpha)
    alpha = np.clip(alpha, 0, 1)*0.45
    a8 = (alpha*255).astype(np.uint8)
    im = Image.fromarray(np.dstack([np.full((h, W), C['shd'][0], np.uint8),
                                    np.full((h, W), C['shd'][1], np.uint8),
                                    np.full((h, W), C['shd'][2], np.uint8), a8]), "RGBA")
    d = ImageDraw.Draw(im)
    for _ in range(320):
        x = rnd.randint(0, W-1); y = rnd.randint(0, 40); r = rnd.randint(1, 4)
        d.ellipse([x, y, x+r, y+max(1, r-1)], fill=C['shd'] + (rnd.randint(110, 215),))
    return im.filter(ImageFilter.GaussianBlur(0.4))

if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True)
    crops = soil_crops()
    print("crops:", len(crops))
    for i, c in enumerate(crops[:8]):
        c.save(os.path.join(TMP, f"src_crop_{i}.png"))
    for v, s in (("A", 5101), ("B", 5202), ("C", 5303)):
        img, thr = build(v, s, crops)
        img.save(os.path.join(TMP, f"ArenaFloor_Plane_{v}_draft.png"))
        print("saved", v, img.size, "thr", np.round(thr, 3))
    fs = build_far_shadow(5404)
    fs.save(os.path.join(TMP, "ArenaFloor_FarShadow_draft.png")); print("saved FarShadow", fs.size)
