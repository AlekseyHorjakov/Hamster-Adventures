from PIL import Image
import os
D = r"C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-27T18-20-46-281Z"
OUT = r"D:\dev\Hamster-Adventures\Hamster Adventures\_tmp_t0042_verdict\crops"
os.makedirs(OUT, exist_ok=True)
def crop(src, box, scale, name):
    im = Image.open(os.path.join(D, src)).convert("RGB")
    c = im.crop(box); c = c.resize((c.width*scale, c.height*scale), Image.NEAREST)
    c.save(os.path.join(OUT, name)); print(name, c.size)
# голубая щель под полом (обзорный кадр)
crop("R2_1_arena_overview.png", (500, 700, 1100, 790), 3, "R2_blue_slit_3x.png")
# тень под хомяком (игровой кадр)
crop("R2_2_play_scale_heroes.png", (560, 640, 900, 780), 3, "R2_shadow_3x.png")
# ворота (восточные) в игровом кадре — читаемость створки
crop("R2_1_arena_overview.png", (1300, 540, 1600, 760), 3, "R2_gate_3x.png")
