# T-0052 R3 — замер по критериям Art Director (вердикт итерации 2).
# Съёмка на orthographicSize 7.5, камера (0, 4.6), кадр 1600×900 → 60 px/unit.
#   x_px = (worldX + 13.3333) * 60;  y_px = (12.1 − worldY) * 60
param([string]$Image)

Add-Type -AssemblyName System.Drawing
$img = [System.Drawing.Bitmap]::new((Get-Item $Image).FullName)
$W = $img.Width; $H = $img.Height
$pxPerUnit = 60.0
function RowOf([double]$worldY) { [int][math]::Round((12.1 - $worldY) * $pxPerUnit) }
function ColOf([double]$worldX) { [int][math]::Round(($worldX + 13.3333) * $pxPerUnit) }
function Luma($c) { return 0.2126 * $c.R + 0.7152 * $c.G + 0.0722 * $c.B }
# Класс цвета #6DD2FC (озеро / небо в просвете)
function IsLake($c) { return ($c.B -gt 200) -and ($c.B -gt ($c.R + 80)) -and ($c.G -gt ($c.R + 60)) }

# --- B1: полоса от низа пола до низа кадра — ни одной строки цвета #6DD2FC
$bandTop = RowOf (-0.30)          # сразу под передней кромкой пола (Y0 − 0.35 = −0.35)
$bad = @()
for ($y = $bandTop; $y -lt $H; $y++) {
    $n = 0; $total = 0
    for ($x = 0; $x -lt $W; $x += 4) { $total++; if (IsLake $img.GetPixel($x, $y)) { $n++ } }
    $pct = 100.0 * $n / [math]::Max(1, $total)
    if ($pct -gt 5) { $bad += [pscustomobject]@{ Row = $y; Pct = [math]::Round($pct, 1) } }
}
"B1 UNDERFLOOR: строки $bandTop..$($H - 1) | строк с #6DD2FC > 5% ширины: $($bad.Count)"
if ($bad.Count -gt 0) { "   первая: y=$($bad[0].Row) ($($bad[0].Pct)%), последняя: y=$($bad[-1].Row) ($($bad[-1].Pct)%)" }

# --- B2: контактная тень под Хомяком (ступни y = 0.9, x = −6.4): полоса 5–25 px ниже ступней
$t1 = (RowOf 0.9) + 5
$t2 = (RowOf 0.9) + 25
$c1 = ColOf (-6.95); $c2 = ColOf (-5.85)
$r1 = ColOf (-9.60); $r2 = ColOf (-8.50)
$shadowSum = 0.0; $shadowN = 0; $refSum = 0.0; $refN = 0
for ($y = $t1; $y -le $t2; $y++) {
    for ($x = $c1; $x -le $c2; $x++) { $shadowSum += (Luma $img.GetPixel($x, $y)); $shadowN++ }
    for ($x = $r1; $x -le $r2; $x++) { $refSum += (Luma $img.GetPixel($x, $y)); $refN++ }
}
$sl = $shadowSum / [math]::Max(1, $shadowN)
$rl = $refSum / [math]::Max(1, $refN)
$drop = 100.0 * ($rl - $sl) / [math]::Max(0.001, $rl)
"B2 SHADOW: строки $t1..$t2 | luma под ступнями $([math]::Round($sl,1)) | luma пола рядом $([math]::Round($rl,1)) | падение $([math]::Round($drop,1))%"

# --- Контроль стены (не должно ухудшиться): небо/лес в прямоугольнике стены
$wallTop = RowOf 10.54; $wallBottom = RowOf 2.85
$sky = 0; $total = 0
for ($y = $wallTop; $y -lt $wallBottom; $y++) {
    for ($x = 0; $x -lt $W; $x += 2) { $c = $img.GetPixel($x, $y); $total++; if (($c.B -gt ($c.R + 35)) -and ($c.G -gt ($c.R + 15))) { $sky++ } }
}
"CONTROL WALL: небо в прямоугольнике стены $([math]::Round(100.0 * $sky / [math]::Max(1, $total),2))%"

$img.Dispose()
