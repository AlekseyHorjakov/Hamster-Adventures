import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
A = os.path.join(R,"Assets","Art","Level01","Arena")
E = os.path.join(R,"Docs","Evidence","T-0051")

def load(p): return np.asarray(Image.open(p).convert("RGBA")).astype(np.int16)
def luma(a): return 0.2126*a[...,0]+0.7152*a[...,1]+0.0722*a[...,2]

for n in ("A","B","C"):
    a = load(os.path.join(A,f"ArenaFloor_Plane_{n}.png"))
    L = luma(a[...,:3])            # 320 x 2048
    colstd = L.std(axis=0)
    med = np.median(colstd)
    flat = colstd < 1.0
    # ширина плоских зон у краёв
    left = 0
    while left < 200 and flat[left]: left += 1
    right = 0
    while right < 200 and flat[2047-right]: right += 1
    rowstd = L.std(axis=1)
    flatrows = np.where(rowstd < 2.0)[0]
    print(f"{n}: медиана std по столбцам={med:.2f}; плоских столбцов (std<1)={flat.mean()*100:.1f}% всех, "
          f"слева={left}px, справа={right}px; плоских строк (std<2)={len(flatrows)} -> {flatrows[:6].tolist() if len(flatrows) else []}")
    # профиль std в зоне краёв
    print("   std по первым 40 столбцам:", [round(float(v),2) for v in colstd[:40:4]],
          "| по последним 40:", [round(float(v),2) for v in colstd[-40::4]])
    print("   std по строкам 0..40:", [round(float(v),2) for v in rowstd[0:40:5]],
          "| 280..319:", [round(float(v),2) for v in rowstd[280:320:5]])

st = load(os.path.join(E,"floor_seam_test.png"))
L = luma(st[...,:3])
colstd = L.std(axis=0)
for x in (2030, 2040, 2048, 2056, 2066, 2080):
    print(f"seam_test x={x}: std={colstd[x]:.2f} mean={L[:,x].mean():.1f}")
