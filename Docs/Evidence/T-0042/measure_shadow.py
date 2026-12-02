import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
p = os.path.join(R, "Assets", "Art", "Level01", "Arena", "ArenaFloor_FarShadow.png")
s = np.asarray(Image.open(p).convert("RGBA")).astype(np.int16)
alpha = s[..., 3]; rgb = s[..., :3]
print("shape", s.shape)
rows_a = alpha.mean(axis=1)
for y in (0, 4, 8, 16, 24, 32, 48, 64, 80, 96, 112, 120, 127):
    m = alpha[y] > 8
    c = rgb[y][m].mean(axis=0) if m.any() else [0, 0, 0]
    print(f"y={y:3d} alpha_avg={rows_a[y]:6.1f} alpha_max={alpha[y].max():3d} RGB={tuple(int(v) for v in c)} share_a_gt8={m.mean()*100:5.1f}%")
mask = alpha > 8
print("overall alpha avg", round(float(alpha.mean()),1), "max", int(alpha.max()))
print("share alpha>8:", round(float(mask.mean()*100),2), "% ; alpha>60:", round(float((alpha>60).mean()*100),3), "%")
target = np.array([0x24,0x0C,0x0C])
d = np.abs(rgb[mask].astype(np.int16)-target).mean()
print("mean RGB deviation from #240C0C among alpha>8:", round(float(d),1))
print("median RGB among alpha>8:", tuple(int(v) for v in np.median(rgb[mask],axis=0)))
print("median RGB among alpha>60:", tuple(int(v) for v in np.median(rgb[alpha>60],axis=0)))
# warm vs neutral check
med = np.median(rgb[mask],axis=0)
print("warmth R-B of median:", int(med[0]-med[2]))
# is there a bright wave at bottom?
print("rows 100..127 mean RGB where alpha>8:")
for y in range(100,128,4):
    m2 = alpha[y]>8
    if m2.any():
        print("  y",y, tuple(int(v) for v in rgb[y][m2].mean(axis=0)), "alpha", round(float(alpha[y][m2].mean()),1))
