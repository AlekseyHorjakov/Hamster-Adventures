import numpy as np
from PIL import Image
import os

R = r"D:\dev\Hamster-Adventures\Hamster Adventures"
A = os.path.join(R, "Assets", "Art", "Level01", "Arena")
E = os.path.join(R, "Docs", "Evidence", "T-0051")

def load(p):
    im = Image.open(p).convert("RGBA")
    return np.asarray(im).astype(np.int16)

def luma(a):
    return 0.2126*a[..., 0] + 0.7152*a[..., 1] + 0.0722*a[..., 2]

print("=== 1. Плоскости: симметрия по X (зеркало) и внутренние швы ===")
for n in ("A", "B", "C"):
    a = load(os.path.join(A, f"ArenaFloor_Plane_{n}.png"))
    plane = a[35:285, :, :3]
    h, w, _ = plane.shape
    # mirror symmetry: column x vs w-1-x
    left = plane[:, :w//2, :].astype(np.float64)
    right = plane[:, ::-1, :][:, :w//2, :].astype(np.float64)
    mad = np.abs(left-right).mean()
    identical = (np.abs(left-right).max(axis=2) <= 2).mean()
    # internal vertical seams: column-to-column mean abs diff
    cold = np.abs(np.diff(plane.astype(np.float64), axis=1)).mean(axis=(0, 2))
    med = np.median(cold)
    top = np.argsort(cold)[-6:][::-1]
    print(f"  {n}: mirror MAD={mad:.2f} | доля попиксельно совпадающих с зеркалом={identical*100:.1f}% "
          f"| col-diff медиана={med:.2f}, топ-6 столбцов={[(int(i), round(float(cold[i]),1)) for i in top]}")

print("=== 2. Профиль luma по строкам (полосы и границы) ===")
for n in ("A", "B", "C"):
    a = load(os.path.join(A, f"ArenaFloor_Plane_{n}.png"))
    L = luma(a[..., :3])
    rows = L.mean(axis=1)
    d = np.abs(np.diff(rows))
    jumps = np.argsort(d)[-5:][::-1]
    print(f"  {n}: luma y0-34={rows[0:35].mean():.1f} | y35-284={rows[35:285].mean():.1f} | y285-319={rows[285:320].mean():.1f}")
    print(f"       топ-5 скачков между строками: {[(int(j), round(float(d[j]),1)) for j in jumps]}")

print("=== 3. Передняя кромка: трава (пучки) — шаг и повторы ===")
palette_green = []
for n in ("A", "B", "C"):
    a = load(os.path.join(A, f"ArenaFloor_Plane_{n}.png"))
    band = a[285:320]
    g = (band[..., 1] > band[..., 0] + 10) & (band[..., 1] > 50) & (band[..., 3] > 0)
    cols = g.any(axis=0)
    groups = []
    i = 0
    while i < len(cols):
        if cols[i]:
            j = i
            while j < len(cols) and cols[j]:
                j += 1
            groups.append((i, j-1))
            i = j
        else:
            i += 1
    centers = [round((s+e)/2) for s, e in groups]
    gaps = [centers[k+1]-centers[k] for k in range(len(centers)-1)]
    print(f"  {n}: пучков={len(groups)}, ширины={[e-s+1 for s,e in groups][:14]}")
    print(f"       центры={centers[:14]} ... шаг: min={min(gaps) if gaps else 0} max={max(gaps) if gaps else 0} "
          f"сред={np.mean(gaps):.1f} ст.откл={np.std(gaps):.1f}" if gaps else "")

print("=== 4. Камни и палитра в игровой полосе ===")
for n in ("A", "B", "C"):
    a = load(os.path.join(A, f"ArenaFloor_Plane_{n}.png"))
    plane = a[35:285, :, :3]
    Rc, Gc, Bc = plane[..., 0], plane[..., 1], plane[..., 2]
    grey = (np.abs(Rc-Gc) < 18) & (np.abs(Gc-Bc) < 18) & (Rc > 40)
    print(f"  {n}: серые(камень)={grey.mean()*100:.2f}% | уникальных цветов={len(np.unique(plane.reshape(-1,3), axis=0))}")

print("=== 5. FarShadow: RGBA по строкам ===")
s = load(os.path.join(E, "..", "..", "..", "Assets", "Art", "Level01", "Arena", "ArenaFloor_FarShadow.png"))
print("  форма", s.shape)
alpha = s[..., 3]
rgb = s[..., :3]
rows_a = alpha.mean(axis=1)
for y in (0, 8, 16, 32, 48, 64, 96, 120, 127):
    # средний RGB только там, где альфа > 8
    m = alpha[y] > 8
    c = rgb[y][m].mean(axis=0) if m.any() else [0, 0, 0]
    print(f"   y={y:3d}: alpha ср={rows_a[y]:6.1f} max={alpha[y].max():3d} | RGB={tuple(int(v) for v in c)} | доля α>8={m.mean()*100:.0f}%")
print(f"  max alpha overall={alpha.max()}, средняя alpha={alpha.mean():.1f}")
# цвет по самым непрозрачным пикселям
idx = np.argsort(alpha.ravel())[-500:]
cols = rgb.reshape(-1, 3)[idx]
print("  RGB топ-500 непрозрачных пикселей: средний", tuple(int(v) for v in cols.mean(axis=0)),
      "| медиана", tuple(int(v) for v in np.median(cols, axis=0)))
# цвет спеклов
spec = (alpha > 60)
print(f"  пикселей с α>60: {spec.mean()*100:.3f}%")

print("=== 6. Проверка «тень #240C0C» ===")
target = np.array([0x24, 0x0C, 0x0C])
m = alpha > 8
if m.any():
    diff = np.abs(rgb[m].astype(np.int16) - target).mean()
    print(f"  среднее отклонение RGB(α>8) от #240C0C = {diff:.1f} (0 = точно #240C0C)")
