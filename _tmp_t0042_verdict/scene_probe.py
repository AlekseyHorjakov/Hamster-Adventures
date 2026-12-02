import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
D = r"C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-27T17-58-26-353Z"

def load(n): return np.asarray(Image.open(os.path.join(D,n)).convert("RGB")).astype(np.int16)

def lum(c):
    c = c/255.0
    f = np.where(c <= 0.04045, c/12.92, ((c+0.055)/1.055)**2.4)
    return 0.2126*f[...,0] + 0.7152*f[...,1] + 0.0722*f[...,2]

def cr(a, b):
    la, lb = lum(np.array(a, float)), lum(np.array(b, float))
    hi, lo = max(la, lb), min(la, lb)
    return round(float((hi+0.05)/(lo+0.05)), 2)

im = load("91_arena_overview.png")
H, W, _ = im.shape
print("frame", W, H)
R, G, B = im[...,0], im[...,1], im[...,2]
sky = (B > R + 30) & (B > 110)
print("доля неба по строкам (полосы):")
for y0, y1, name in ((0,90,"верх 0-89"), (90,555,"стена 90-554"), (555,760,"пол 555-759"), (760,900,"под полом 760-899")):
    print(f"  {name}: небо {sky[y0:y1].mean()*100:.2f}%")
# вертикальные щели неба в зоне стены
cols = sky[90:555].mean(axis=0)
slits = np.where(cols > 0.05)[0]
groups = []
if len(slits):
    s = slits[0]; p = slits[0]
    for x in slits[1:]:
        if x - p > 6:
            groups.append((s, p)); s = x
        p = x
    groups.append((s, p))
print("вертикальные щели неба в зоне стены (x-диапазоны, ширина px):", [(int(a), int(b), int(b-a+1)) for a, b in groups])
# полоса пола: где доминирует оранжевый грунт
orange = (R > 110) & (R > G + 40) & (G > B)
rowshare = orange.mean(axis=1)
rows = np.where(rowshare > 0.55)[0]
print("строки с грунтом >55%:", int(rows.min()) if len(rows) else None, "..", int(rows.max()) if len(rows) else None,
      "=> высота", int(rows.max()-rows.min()+1) if len(rows) else 0, "px (", round((rows.max()-rows.min()+1)/H*100,1), "% кадра)")
# повтор блоков под полом: сильные вертикальные рёбра
band = im[770:900].astype(np.float64)
d = np.abs(np.diff(band, axis=1)).mean(axis=(0,2))
thr = d.mean() + 3*d.std()
edges = np.where(d > thr)[0]
eg = []
if len(edges):
    s = edges[0]; p = edges[0]
    for x in edges[1:]:
        if x - p > 15:
            eg.append(int(s)); s = x
        p = x
    eg.append(int(s))
print("вертикальные швы в полосе под полом (x):", eg, "=> блоков ≈", len(eg)+1)
# контраст персонажей
pts = {"платье героини": (500, 545), "мех хомяка": (395, 600), "куртка хомяка": (375, 585),
       "пол у ног": (420, 660), "пол центр": (900, 690), "пол дальний": (900, 570)}
for k,(x,y) in pts.items():
    print(f"  {k} px({x},{y}) = #{im[y,x,0]:02X}{im[y,x,1]:02X}{im[y,x,2]:02X}")
print("контраст: мех/пол =", cr(im[600,395], im[660,420]), "| платье/пол =", cr(im[545,500], im[660,420]),
      "| пол/пол-дальний =", cr(im[690,900], im[570,900]))
# тени под персонажами: ищем затемнение в полосе 5..30 px под ступнями
for name,(x,y) in (("хомяк", (430, 690)), ("героиня", (470, 640))):
    strip = im[y-4:y+26, x-60:x+60].astype(np.float64)
    print(f"  {name}: средняя luma полосы под ступнями={lum(strip).mean()*255:.1f}")
print("  luma пола рядом (920..980, 660..700):", round(float(lum(im[660:700, 920:980].astype(np.float64)).mean()*255),1))
