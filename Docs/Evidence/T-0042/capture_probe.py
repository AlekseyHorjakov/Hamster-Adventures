import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
D = r"C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-27T18-12-49-383Z"

def load(n): return np.asarray(Image.open(os.path.join(D,n)).convert("RGB")).astype(np.int16)
def lum(a):
    c = a/255.0
    f = np.where(c<=0.04045, c/12.92, ((c+0.055)/1.055)**2.4)
    return 0.2126*f[...,0]+0.7152*f[...,1]+0.0722*f[...,2]

for name in ("T0042_arena_overview_new_floor.png","T0042_play_scale.png"):
    im = load(name); H,W,_ = im.shape
    R,G,B = im[...,0],im[...,1],im[...,2]
    blue = (B > R+40) & (B > 140) & (G > 120)
    rows = blue.mean(axis=1)
    hot = np.where(rows > 0.30)[0]
    print(f"\n=== {name} ({W}x{H}) ===")
    if len(hot):
        # группируем строки
        groups=[]; s=hot[0]; p=hot[0]
        for y in hot[1:]:
            if y-p>3: groups.append((s,p)); s=y
            p=y
        groups.append((s,p))
        print("  строки с голубым >30% ширины:", [(int(a),int(b),round(float(rows[a:b+1].mean()*100),1)) for a,b in groups])
    else:
        print("  строк с голубым >30% нет; максимум доли:", round(float(rows.max()*100),1), "% на y=", int(rows.argmax()))
    # доля голубого по полосам
    for y0,y1,label in ((0,150,"верх"),(150,600,"стена"),(600,760,"пол/низ пола"),(760,900,"под полом")):
        if y1 <= H: print(f"   голубое в полосе {label} ({y0}-{y1-1}): {blue[y0:y1].mean()*100:.2f}%")
    # тени под персонажами
    L = lum(im.astype(np.float64))
    print("  luma рядом с полом (проба 40x40):", round(float(L[620:660, 900:940].mean()*255),1))

# отдельно: тень под хомяком в overview
im = load("T0042_arena_overview_new_floor.png"); L = lum(im.astype(np.float64))*255
print("\nпрофиль luma по столбцу под хомяком (x=420), строки 655..700:", [round(float(L[y,410:430].mean()),1) for y in range(655,701,5)])
print("профиль luma по столбцу левее (x=300, пустой пол), строки 655..700:", [round(float(L[y,290:310].mean()),1) for y in range(655,701,5)])
