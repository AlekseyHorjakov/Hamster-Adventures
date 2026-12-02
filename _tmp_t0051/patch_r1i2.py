# -*- coding: utf-8 -*-
"""Патч gen_r1h -> gen_r1i (корректный): камни 6-7, корка кромки реально накладывается,
   трава 9 шт. шаг 40-260, поправка luma кромки, крайние 8 px идентичны (шов <=5), C плашка 52."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1h.py"), encoding="utf-8").read()

s = s.replace("LEVELS = np.array([46.0, 52.0, 58.0, 63.0, 68.0, 71.5, 74.0, 76.0, 79.0, 84.0, 90.0, 96.0, 100.0, 104.0])",
              "LEVELS = np.array([46.0, 52.0, 56.0, 60.0, 64.0, 68.0, 72.0, 76.0, 82.0, 88.0, 94.0, 100.0])")

old_mid = '''    mids = {"A": [118, 112, 106, 98, 90], "B": [112, 106, 100, 92, 84], "C": [104, 98, 92, 84, 76]}[variant]
    xsf = {"A": (0.13, 0.34, 0.55, 0.72, 0.88), "B": (0.18, 0.40, 0.62, 0.80, 0.92),
           "C": (0.22, 0.43, 0.60, 0.75, 0.90)}[variant]'''
new_mid = '''    mids = {"A": [120, 114, 108, 100, 92, 84], "B": [114, 108, 102, 94, 86, 78],
            "C": [108, 102, 96, 90, 82, 74, 66]}[variant]
    xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92),
           "B": (0.12, 0.30, 0.48, 0.64, 0.80, 0.93),
           "C": (0.10, 0.26, 0.42, 0.56, 0.70, 0.84, 0.95)}[variant]'''
assert old_mid in s; s = s.replace(old_mid, new_mid)
s = s.replace("    for i in range({\"A\": 9, \"B\": 8, \"C\": 8}[variant]):",
              "    for i in range(9):")

s = s.replace("L = L*(1-pw) + (54.0 + 0.35*(L-75.0))*pw",
              "L = L*(1-pw) + (52.0 + 0.35*(L-75.0))*pw")

i0 = s.index("    # --- кромка: корка #B46C24")
new_tail = '''    # --- кромка: корка (светлая сухая земля) + 9 пучков травы + поправка тона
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
'''
s = s[:i0] + new_tail
io.open(os.path.join(d, "gen_r1i.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1i.py")
