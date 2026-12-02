import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
D = r"C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-27T18-20-46-281Z"

def load(n): return np.asarray(Image.open(os.path.join(D,n)).convert("RGB")).astype(np.int16)
def L(a):
    c=a/255.0
    f=np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
    return 0.2126*f[...,0]+0.7152*f[...,1]+0.0722*f[...,2]

for name in ("R2_1_arena_overview.png","R2_2_play_scale_heroes.png"):
    im = load(name); H,W,_ = im.shape
    R,G,B = im[...,0],im[...,1],im[...,2]
    blue = (B > R+40) & (B > 140) & (G > 120)
    rows = blue.mean(axis=1)
    hot = np.where(rows > 0.20)[0]
    print(f"\n=== {name} ===")
    if len(hot):
        groups=[]; s=hot[0]; p=hot[0]
        for y in hot[1:]:
            if y-p>3: groups.append((s,p)); s=y
            p=y
        groups.append((s,p))
        for a,b in groups:
            yc=(a+b)//2
            px = im[yc, 700:720].mean(axis=0)
            print(f"  голубая полоса строки {a}..{b} ({b-a+1} px, {rows[a:b+1].mean()*100:.1f}% ширины), центр RGB=#{int(px[0]):02X}{int(px[1]):02X}{int(px[2]):02X}")
    else:
        print("  голубых полос >20% нет; макс доля", round(float(rows.max()*100),1), "% на y=", int(rows.argmax()))
    # небо в прямоугольнике стены и ниже пола
    print("  голубое: верх 0-120 = %.2f%%" % (blue[0:120].mean()*100))
    for y0,y1 in ((120,560),(560,760),(760,899)):
        print(f"           {y0}-{y1} = {blue[y0:y1].mean()*100:.2f}%")
    # швы ниже пола: вертикальные рёбра
    band = im[790:899].astype(np.float64)
    d = np.abs(np.diff(band,axis=1)).mean(axis=(0,2))
    thr = d.mean()+3*d.std()
    edges = np.where(d>thr)[0]
    print(f"  вертикальных рёбер ниже пола (>{thr:.1f}): {len(edges)}")

# контактные тени: сравнить luma под ступнями и рядом
im = load("R2_1_arena_overview.png"); lum = L(im.astype(np.float64))*255
def probe(x0,x1,y0,y1,label):
    v = lum[y0:y1, x0:x1].mean()
    print(f"   {label}: luma={v:.1f}")
print("\nтени в R2_1 (хомяк стоит x≈410-450, ступни y≈655):")
probe(390,470,660,680,"под ступнями хомяка")
probe(600,680,660,680,"пол в 4 unit правее")
probe(150,210,660,680,"пол левее (под героиней y≈600)")
im2 = load("R2_2_play_scale_heroes.png"); lum2 = L(im2.astype(np.float64))*255
print("тени в R2_2 (хомяк x≈640-760, ступни y≈690):")
for (x0,x1,y0,y1,lab) in ((600,780,692,712,"под ступнями хомяка"),(900,1080,692,712,"пол правее"),(430,520,540,560,"под героиней")):
    print(f"   {lab}: luma={lum2[y0:y1,x0:x1].mean():.1f}")
