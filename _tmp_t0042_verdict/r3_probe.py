import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
D = r"C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-27T18-32-02-723Z"
def load(n): return np.asarray(Image.open(os.path.join(D,n)).convert("RGB")).astype(np.int16)
def L(a):
    c=a/255.0
    f=np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
    return 0.2126*f[...,0]+0.7152*f[...,1]+0.0722*f[...,2]

for name in ("R3A_overview.png","R3B_play_left.png","R3C_gate_east.png","R3D_wall_detail.png"):
    im = load(name); H,W,_ = im.shape
    R,G,B = im[...,0],im[...,1],im[...,2]
    blue = (B > R+40) & (B > 140) & (G > 120)
    # пол: ищем строку, где грунт (оранжевый) доминирует; нижняя кромка пола = последняя такая строка в верхней части
    orange = (R>110)&(R>G+40)&(G>B)
    rows_or = orange.mean(axis=1)
    # намеренно ищем голубые строки ВО ВСЁМ кадре ниже 600
    rows = blue.mean(axis=1)
    hot = [ (y, round(float(rows[y])*100,1)) for y in range(600,H) if rows[y] > 0.05 ]
    print(f"\n=== {name} ===")
    print("  голубые строки ниже y=600 (>5% ширины):", hot if hot else "нет")
    # тени: ищем самое тёмное пятно под фигурой в полосе пола
    lum = L(im.astype(np.float64))*255
    # полоса пола: строки, где оранжевый > 40%
    floor_rows = [y for y in range(400, H) if rows_or[y] > 0.40]
    if floor_rows:
        print(f"  полоса пола: строки {floor_rows[0]}..{floor_rows[-1]}")
    # профиль luma под персонажем в R3D (хомяк x≈330-500, ступни y≈720)
    for (x0,x1,y0,y1,lab) in ((300,520,725,755,"под ступнями хомяка"),(700,900,725,755,"пол правее"),(230,290,560,590,"под героиней")):
        if y1 < H:
            print(f"   {lab}: luma={lum[y0:y1,x0:x1].mean():.1f}")
