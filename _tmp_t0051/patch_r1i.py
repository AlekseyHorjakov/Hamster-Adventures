# -*- coding: utf-8 -*-
"""Патч gen_r1h -> gen_r1i: уровни шкалы, камни до 5-8 %, трава 9 шт. с шагом 40-260,
   корка с поправкой luma кромки, одинаковые крайние 8 px (шов <=5), C - плашка 52."""
import io, os
d = os.path.dirname(__file__)
s = io.open(os.path.join(d, "gen_r1h.py"), encoding="utf-8").read()

s = s.replace("LEVELS = np.array([46.0, 52.0, 58.0, 63.0, 68.0, 71.5, 74.0, 76.0, 79.0, 84.0, 90.0, 96.0, 100.0, 104.0])",
              "LEVELS = np.array([46.0, 52.0, 56.0, 60.0, 64.0, 68.0, 72.0, 76.0, 82.0, 88.0, 94.0, 100.0])")

# --- камни: 6-7 средних
s = s.replace('mids = {"A": [118, 112, 106, 98, 90], "B": [112, 106, 100, 92, 84], "C": [104, 98, 92, 84, 76]}[variant]',
              'mids = {"A": [120, 114, 108, 100, 92, 84], "B": [114, 108, 102, 94, 86, 78],\n'
              '            "C": [108, 102, 96, 90, 82, 74, 66]}[variant]')
s = s.replace('xsf = {"A": (0.13, 0.34, 0.55, 0.72, 0.88), "B": (0.18, 0.40, 0.62, 0.80, 0.92),\n           "C": (0.22, 0.43, 0.60, 0.75, 0.90)}[variant]',
              'xsf = {"A": (0.10, 0.28, 0.46, 0.62, 0.78, 0.92), "B": (0.12, 0.30, 0.48, 0.64, 0.80, 0.93),\n'
              '           "C": (0.10, 0.26, 0.42, 0.56, 0.70, 0.84, 0.95)}[variant]')
s = s.replace("        place_stone(stone_sprite(stones_lib[i % 2], tw, 0.86),",
              "        place_stone(stone_sprite(stones_lib[i % 2], tw, 0.86),")

# --- C: пятно темнее
s = s.replace("L = L*(1-pw) + (54.0 + 0.35*(L-75.0))*pw",
              "L = L*(1-pw) + (52.0 + 0.35*(L-75.0))*pw")

# --- трава: 9 пучков, шаг 40..260, заполняют ширину
old_t = s[s.index("    n_t = rnd.randint(7, 9)"):s.index("    # ---- 7. краевые зоны")]
new_t = """    n_t = 9
    target = W - 170.0
    k = n_t - 1
    for _ in range(200):
        steps = [rnd.uniform(40.0, 260.0) for _ in range(k)]
        ssum = sum(steps)
        diff = target - ssum
        steps = [min(260.0, max(40.0, st + diff/k)) for st in steps]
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

"""
s = s.replace(old_t, new_t)

# --- поправка luma кромки к цели 67 (после корки и травы)
s = s.replace("""    # ---- 7. краевые зоны""", """    # поправка тона кромки к норме 66-69
    a_lip = rgb_arr(canvas.crop((0, Y_LIP, W, H)))
    cur = luma_rgb(a_lip).mean()
    dlt = 67.0 - cur
    if abs(dlt) > 0.3:
        l_new = np.clip(luma_rgb(a_lip) + dlt, 52, 108)
        canvas.paste(arr_img(ramp_lip(l_new)), (0, Y_LIP))

    # ---- 7. краевые зоны""")

# --- краевые зоны: одинаковые крайние 8 px у всех плиток (шов <=5), затем плавный переход до 32 px
old_e = s[s.index("    # ---- 7. краевые зоны"):]
new_e = '''    # ---- 7. краевые зоны 32 px: нейтральный тон, крайние 8 px идентичны у всех плиток
    a = rgb_arr(canvas); l = luma_rgb(a)
    nrnd = random.Random(4242)                       # один и тот же узор для всех плиток
    edge_noise = np.array([nrnd.uniform(-1.6, 1.6) for _ in range(8)], np.float32)
    for x0, x1, ramp in ((0, 32, np.linspace(1.0, 0.0, 32)), (W-32, W, np.linspace(0.0, 1.0, 32))):
        wgt = ramp[None, :]
        sl = l[:, x0:x1]; rowmean = sl.mean(axis=1, keepdims=True)
        l2 = sl*(1-wgt*0.72) + (75.0 + 0.40*(sl-rowmean))*(wgt*0.72)
        a[:, x0:x1] = ramp_brown(np.clip(l2, 46, 104))
    # крайние 8 px: ровный нейтральный тон (одинаков на всех вариантах) + мелкая зернистость
    base_edge = 74.5
    for x0 in (0, W-8):
        for i in range(8):
            col = base_edge + edge_noise[i] + 0.8*np.sin(np.arange(H)/9.0 + i)
            a[:, x0+i] = ramp_brown(np.clip(col[:, None], 46, 104))[:, 0, :]
    canvas = arr_img(a).convert("RGBA")
    return canvas
'''
s = s[:s.index("    # ---- 7. краевые зоны")] + new_e
io.open(os.path.join(d, "gen_r1i.py"), "w", encoding="utf-8").write(s)
print("patched -> gen_r1i.py")
