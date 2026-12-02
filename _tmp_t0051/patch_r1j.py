# -*- coding: utf-8 -*-
"""Патч gen_r1i -> gen_r1j (чистая замена блока кромки):
   порядок «корка -> поправка тона -> трава», камни B/C +1, C плашка 50."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1i.py"), encoding="utf-8").read()

s = s.replace("L = L*(1-pw) + (52.0 + 0.35*(L-75.0))*pw",
              "L = L*(1-pw) + (50.0 + 0.35*(L-75.0))*pw")

s = s.replace('mids = {"A": [120, 114, 108, 100, 92, 84], "B": [114, 108, 102, 94, 86, 78],\n'
              '            "C": [108, 102, 96, 90, 82, 74, 66]}[variant]',
              'mids = {"A": [120, 114, 108, 100, 92, 84],\n'
              '            "B": [116, 110, 104, 96, 88, 80, 72],\n'
              '            "C": [110, 104, 98, 92, 84, 76, 68, 60]}[variant]')
s = s.replace('xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92),\n'
              '           "B": (0.12, 0.30, 0.48, 0.64, 0.80, 0.93),\n'
              '           "C": (0.10, 0.26, 0.42, 0.56, 0.70, 0.84, 0.95)}[variant]',
              'xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92),\n'
              '           "B": (0.10, 0.26, 0.42, 0.58, 0.72, 0.86, 0.95),\n'
              '           "C": (0.08, 0.22, 0.36, 0.50, 0.63, 0.76, 0.88, 0.96)}[variant]')

i0 = s.index("    # --- кромка: корка")
i1 = s.index("    # --- краевые зоны 32 px:")
tail = '''    # --- кромка: корка (светлая сухая земля) -> поправка тона -> 9 пучков травы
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
        l_new = l_new*(1 - 0.5*np.exp(-np.arange(LIP, dtype=np.float32)[:, None]/3.0)) + \\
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

'''
s = s[:i0] + tail + s[i1:]
io.open(os.path.join(d, "gen_r1j.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1j.py")
