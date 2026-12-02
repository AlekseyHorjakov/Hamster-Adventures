# -*- coding: utf-8 -*-
"""Правки gen_r1_final: плавная поправка кромки (окно 12 px над Y_LIP), крайние 12 px идентичны."""
import io, os
d = os.path.dirname(__file__)
p = os.path.join(d, "gen_r1_final.py")
s = io.open(p, encoding="utf-8").read()

old = """    a_lip = luma_rgb(rgb_arr(canvas.crop((0, Y_LIP, W, H))))
    dlt = 67.2 - a_lip.mean()
    if abs(dlt) > 0.2:
        rows = np.arange(LIP, dtype=np.float32)[:, None]
        fade = np.exp(-rows/3.0)
        l_new = np.clip((a_lip + dlt)*(1-0.5*fade) + a_lip*(0.5*fade), 52, 108)
        canvas.paste(arr_img(ramp(LIP_RAMP, l_new)), (0, Y_LIP))"""
new = """    topc = Y_LIP - 12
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
        canvas.paste(arr_img(seg), (0, topc))"""
assert old in s, "lip block not found"
s = s.replace(old, new)

s = s.replace("en = np.array([nrnd.uniform(-1.2, 1.2) for _ in range(8)], np.float32)",
              "en = np.array([nrnd.uniform(-0.7, 0.7) for _ in range(12)], np.float32)")
s = s.replace("    for x0 in (0, W-8):\n        for i in range(8):",
              "    for x0 in (0, W-12):\n        for i in range(12):")
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
