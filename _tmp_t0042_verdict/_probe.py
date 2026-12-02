import numpy as np
from PIL import Image
import os, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
try:
    from scipy import ndimage as ndi
    HAS_SCIPY = True
except Exception:
    HAS_SCIPY = False
print("scipy:", HAS_SCIPY)

R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
A = os.path.join(R, "Assets", "Art", "Level01", "Arena")

def load(p):
    return np.asarray(Image.open(p).convert("RGBA")).astype(np.int16)

def luma(a):
    return 0.2126*a[...,0] + 0.7152*a[...,1] + 0.0722*a[...,2]

LIB = {"#9C3C0C":(0x9C,0x3C,0x0C),"#843C0C":(0x84,0x3C,0x0C),"#6C240C":(0x6C,0x24,0x0C),
       "#CC540C":(0xCC,0x54,0x0C),"#B46C24":(0xB4,0x6C,0x24),"#0C0C0C":(0x0C,0x0C,0x0C),
       "#9C9C9C":(0x9C,0x9C,0x9C),"#848484":(0x84,0x84,0x84),"#6C6C6C":(0x6C,0x6C,0x6C)}

for n in ("A","B","C"):
    a = load(os.path.join(A, f"ArenaFloor_Plane_{n}.png"))
    plane = a[35:285]
    Rc,Gc,Bc = plane[...,0],plane[...,1],plane[...,2]
    h,w,_ = plane.shape
    mirror_eq = (np.abs(plane[:,:w//2,:].astype(np.float64) - plane[:,::-1,:][:,:w//2,:].astype(np.float64)).max(axis=2) <= 2).mean()
    grey = (np.abs(Rc-Gc) < 18) & (np.abs(Gc-Bc) < 18) & (Rc > 40)
    dark = (Rc < 40) & (Gc < 40) & (Bc < 40) & (plane[...,3] > 0)
    print(f"\n=== {n} ===")
    print(f" mirror_share={mirror_eq*100:.1f}%  grey_stone={grey.mean()*100:.2f}%  dark_contour={dark.mean()*100:.2f}%")
    # rock components
    if HAS_SCIPY:
        lab, k = ndi.label(grey)
        sizes = ndi.sum(grey, lab, range(1, k+1))
        big = sizes[sizes >= 400]
        print(f" grey components={k}; >=400px: {len(big)}; sizes={sorted([int(s) for s in big], reverse=True)[:12]}")
        # пыль/сор мелкие
        small = sizes[(sizes < 400)]
        print(f" small grey comps (<400px)={len(small)}")
    # flatness of grey: how many library grey tones and their shares (nearest-tone assignment)
    gr = np.stack([Rc[grey],Gc[grey],Bc[grey]],1).astype(np.float64)
    tones = np.array([[0x9C,0x9C,0x9C],[0x84,0x84,0x84],[0x6C,0x6C,0x6C],[0xB4,0xB4,0xB4],[0xD8,0xD8,0xD8]])
    names = ["#9C9C9C","#848484","#6C6C6C","#B4B4B4","#D8D8D8"]
    d = ((gr[:,None,:]-tones[None,:,:])**2).sum(2)
    idx = d.argmin(1)
    tot = len(idx)
    print(" grey tone shares:", {names[i]: round(100*float((idx==i).mean()),1) for i in range(len(names))})
    # контур: доля тёмных пикселей, окружённых грунтом (кольца на земле) vs примыкающих к серому (обводка камней)
    if HAS_SCIPY:
        near_grey = ndi.maximum_filter(grey.astype(np.uint8), size=9) > 0
        rings_on_soil = dark & ~near_grey
        print(f" dark pixels near grey (rock outlines): {100*float((dark & near_grey).sum())/max(1,dark.sum()):.1f}% ; on soil (rings): {100*float(rings_on_soil.sum())/max(1,dark.sum()):.1f}%")
        if rings_on_soil.sum() > 0:
            lab2, k2 = ndi.label(rings_on_soil)
            print(f" ring-on-soil components={k2}")
    # luma rows
    L = luma(a[...,:3]).mean(axis=1)
    dd = np.abs(np.diff(L))
    far = L[0:35].mean(); pl = L[35:285].mean(); fr = L[285:320].mean()
    print(f" luma far={far:.1f} plane={pl:.1f} front={fr:.1f} ; max row jump in plane band={dd[35:284].max():.2f} at y={35+int(dd[35:284].argmax())} ; overall max={dd.max():.2f} at y={int(dd.argmax())}")
    # tufts
    band = a[285:320]
    g2 = (band[...,1] > band[...,0]+10) & (band[...,1] > 50) & (band[...,3] > 0)
    cols = g2.any(axis=0); groups=[]; i=0
    while i < len(cols):
        if cols[i]:
            j=i
            while j < len(cols) and cols[j]: j+=1
            groups.append((i,j-1)); i=j
        else: i+=1
    c=[round((s+e)/2) for s,e in groups]
    gaps=[c[k+1]-c[k] for k in range(len(c)-1)]
    print(f" tufts={len(groups)} centers={c} gaps={gaps}")
