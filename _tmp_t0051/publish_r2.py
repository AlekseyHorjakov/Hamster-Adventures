# -*- coding: utf-8 -*-
"""R2: публикация плиток (meta сохраняются), seam-тест, превью реального масштаба 54 px/unit и зумы 2x."""
import os, io, shutil
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
OUT = os.path.join(ROOT, "Assets", "Art", "Level01", "Arena")
EV = os.path.join(ROOT, "Docs", "Evidence", "T-0051")

for v in "ABC":
    shutil.copyfile(os.path.join(TMP, f"R2f_Plane_{v}.png"), os.path.join(OUT, f"ArenaFloor_Plane_{v}.png"))
    im = Image.open(os.path.join(OUT, f"ArenaFloor_Plane_{v}.png"))
    print("published", v, im.size, os.path.getsize(os.path.join(OUT, f"ArenaFloor_Plane_{v}.png")), "bytes")

ims = [Image.open(os.path.join(OUT, f"ArenaFloor_Plane_{v}.png")).convert("RGB") for v in "ABC"]
W = sum(i.width for i in ims); Hh = ims[0].height
seam = Image.new("RGB", (W, Hh)); x = 0
for i in ims: seam.paste(i, (x, 0)); x += i.width
seam.save(os.path.join(EV, "floor_seam_test.png"))

# реальный масштаб 1080p/ortho10: 54 px на unit -> плитка 20.48 unit = 1106 px, полоса 3.20 unit = 173 px
seam.resize((1106*3, 173), Image.LANCZOS).save(os.path.join(EV, "floor_54ppu_preview.png"))

A = Image.open(os.path.join(OUT, "ArenaFloor_Plane_A.png")).convert("RGB")
# зум 2x: кромка (S1), камень (B2), шов (B1)
A.crop((0, 30, 240, 300)).resize((480, 540), Image.LANCZOS).save(os.path.join(EV, "R2_zoom_edge_2x.png"))
for v in "ABC":
    im = Image.open(os.path.join(OUT, f"ArenaFloor_Plane_{v}.png")).convert("RGB")
    im.crop((0, 190, 380, 320)).resize((760, 260), Image.LANCZOS).save(os.path.join(EV, f"R2_zoom_stone_{v}_2x.png"))
B = Image.open(os.path.join(OUT, "ArenaFloor_Plane_B.png")).convert("RGB")
B.crop((620, 90, 1180, 260)).resize((1120, 340), Image.LANCZOS).save(os.path.join(EV, "R2_zoom_gully_B_2x.png"))
print("evidence images written")
