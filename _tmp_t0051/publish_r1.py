# -*- coding: utf-8 -*-
"""R1: публикация финальных плиток + .meta (PPU 100, pivot (0.5,0), mipmaps off) и отчёт-замер."""
import os, io, hashlib, shutil
import numpy as np
from PIL import Image

ROOT = r"D:\dev\Hamster-Adventures\Hamster Adventures"
TMP = os.path.join(ROOT, "_tmp_t0051")
OUT = os.path.join(ROOT, "Assets", "Art", "Level01", "Arena")
EV = os.path.join(ROOT, "Docs", "Evidence", "T-0051")
os.makedirs(OUT, exist_ok=True); os.makedirs(EV, exist_ok=True)

FILES = [("ArenaFloor_Plane_A.png", "R1_Plane_A.png", 2048, 320),
         ("ArenaFloor_Plane_B.png", "R1_Plane_B.png", 2048, 320),
         ("ArenaFloor_Plane_C.png", "R1_Plane_C.png", 2048, 320)]

def meta_text(name, w, h):
    src = open(os.path.join(OUT, "ArenaFloor_FarShadow.png.meta"), encoding="utf-8").read()
    sprite = name[:-4] + "_0"
    iid = int(hashlib.md5(name.encode()).hexdigest()[:15], 16) % 9_000_000_000_000_000_000
    sid = hashlib.md5((name + "sprite").encode()).hexdigest()[:32]
    # найти существующий .meta, чтобы унаследовать guid (иначе новый)
    mp = os.path.join(OUT, name + ".meta")
    guid = None
    if os.path.exists(mp):
        for line in open(mp, encoding="utf-8"):
            if line.startswith("guid: "):
                guid = line.split() [1]; break
    if not guid:
        guid = hashlib.md5(("HamsterAdventures/ArenaFloor/" + name).encode()).hexdigest()
    lines = src.splitlines()
    out = []
    for ln in lines:
        if ln.startswith("guid: "): out.append("guid: " + guid); continue
        if "second: ArenaFloor_FarShadow_0" in ln: out.append(ln.replace("ArenaFloor_FarShadow_0", sprite)); continue
        if ln.strip().startswith("213: "): out.append(ln.split("213:")[0] + "213: " + str(iid)); continue
        if ln.strip().startswith("name: ArenaFloor_FarShadow_0"): out.append(ln.replace("ArenaFloor_FarShadow_0", sprite)); continue
        if ln.strip().startswith("width: 2048"): out.append(ln.replace("2048", str(w))); continue
        if ln.strip().startswith("height: 128"): out.append(ln.replace("128", str(h))); continue
        if ln.strip().startswith("internalID: ") and "0" not in ln.strip()[12:].strip()[:1]:
            out.append(ln)
            continue
        if ln.strip().startswith("spriteID: "):
            out.append("      spriteID: " + sid); continue
        if ln.strip().startswith("ArenaFloor_FarShadow_0:"):
            out.append("      " + sprite + ": " + str(iid)); continue
        out.append(ln)
    return "\n".join(out) + "\n"

for out_name, tmp_name, w, h in FILES:
    src = os.path.join(TMP, tmp_name); dst = os.path.join(OUT, out_name)
    shutil.copyfile(src, dst)
    open(dst + ".meta", "w", encoding="utf-8", newline="\n").write(meta_text(out_name, w, h))
    im = Image.open(dst)
    print("published", out_name, im.size, os.path.getsize(dst), "bytes")

# seam-тест 6144x320 + превью игрового масштаба
ims = [Image.open(os.path.join(OUT, f"ArenaFloor_Plane_{v}.png")).convert("RGB") for v in "ABC"]
W = sum(i.width for i in ims); H = ims[0].height
canvas = Image.new("RGB", (W, H)); x = 0
for i in ims: canvas.paste(i, (x, 0)); x += i.width
canvas.save(os.path.join(EV, "floor_seam_test.png"))
canvas.resize((1842, 96), Image.LANCZOS).save(os.path.join(EV, "floor_game_scale_preview.png"))
print("seam test ->", os.path.join(EV, "floor_seam_test.png"), canvas.size)

# копия замера
shutil.copyfile(os.path.join(TMP, "_R1_measure.txt"), os.path.join(EV, "T-0051_R1_measure.txt"))
print("measure -> T-0051_R1_measure.txt")
