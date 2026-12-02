import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
A = os.path.join(R,"Assets","Art","Level01","Arena")
def load(p): return np.asarray(Image.open(p).convert("RGBA")).astype(np.int16)
def luma(a): return 0.2126*a[...,0]+0.7152*a[...,1]+0.0722*a[...,2]

for n in ("A","B","C"):
    a = load(os.path.join(A,f"ArenaFloor_Plane_{n}.png"))
    L = luma(a[...,:3]); Rc,Gc,Bc = a[...,0],a[...,1],a[...,2]
    colstd = L.std(axis=0)
    print(f"\n=== {n} ===")
    print(f" std краевых столбцов: 0..31 = {colstd[:32].min():.1f}..{colstd[:32].max():.1f} (медиана {np.median(colstd[:32]):.1f})"
          f" | 2016..2047 = {colstd[-32:].min():.1f}..{colstd[-32:].max():.1f} (медиана {np.median(colstd[-32:]):.1f})")
    print(f" Δ тона краевых 5-px полос: {abs(L[:,:5].mean()-L[:,-5:].mean()):.2f}")
    grey = (np.abs(Rc-Gc) < 18) & (np.abs(Gc-Bc) < 18) & (Rc > 40)
    plane_grey = grey[35:285]
    print(f" серое всего (y35..284) = {plane_grey.mean()*100:.2f}% | в y=110..210 = {grey[110:210].mean()*100:.4f}%")
    dark = (Rc<45)&(Gc<45)&(Bc<45)
    print(f" тёмных (контур/швы) в плоскости = {dark[35:285].mean()*100:.2f}%")
    far, pl, fr = L[0:35].mean(), L[35:285].mean(), L[285:320].mean()
    d = np.abs(np.diff(L.mean(axis=1)))
    print(f" luma: дальняя {far:.1f} | плоскость {pl:.1f} | кромка {fr:.1f} | макс скачок {d.max():.2f} (y={int(d.argmax())})")
    print(f" зеркало (допуск 2) = {(np.abs(a[35:285,:1024,:3].astype(float)-a[35:285,::-1,:3][:,:1024,:].astype(float)).max(axis=2)<=2).mean()*100:.1f}%")
    band = a[285:320]
    g2 = (band[...,1] > band[...,0]+10) & (band[...,1] > 50) & (band[...,3] > 0)
    cols = g2.any(axis=0); cnt=0; i=0
    while i < len(cols):
        if cols[i]:
            cnt+=1
            while i < len(cols) and cols[i]: i+=1
        else: i+=1
    print(f" пучков травы на кромке = {cnt}")

# тень под крупнейшим серым пятном в A
a = load(os.path.join(A,"ArenaFloor_Plane_A.png"))
L = luma(a[...,:3]); grey = (np.abs(a[...,0]-a[...,1])<18)&(np.abs(a[...,1]-a[...,2])<18)&(a[...,0]>40)
rows = grey[35:285].sum(axis=1)
best = np.argsort(rows)[-6:]
print("\n крупные серые строки (y, px):", [(int(35+i), int(rows[i])) for i in sorted(best)])
# берём окно по x самого густого места
y0 = 35+int(np.argmax(rows))
xs = np.where(grey[y0])[0]
x_lo, x_hi = int(xs.min()), int(xs.max())
print(f" строка y={y0}: серое x={x_lo}..{x_hi}")
col = grey[35:285, x_lo:x_hi+1].sum(axis=1)
yy = 35+int(np.argmax(col))
below = L[yy+5:yy+20, x_lo:x_hi+1].mean()
above = L[yy-20:yy-5, x_lo:x_hi+1].mean()
print(f" окно y={yy} x={x_lo}..{x_hi}: luma ниже пятна={below:.1f}, выше={above:.1f}, Δ={above-below:+.1f}")
