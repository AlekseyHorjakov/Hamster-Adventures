# T-0052 R2 — замер кадра арены по критериям Art Director (итерация 1 вердикта).
# Кадр A1: 1600×900, камера (0, 4.6), ortho 7.5 → 60 px на unit; x_px = (worldX + 13.333) * 60; y_px = (12.1 − worldY) * 60.
param([string]$Image)

Add-Type -AssemblyName System.Drawing
$img = [System.Drawing.Bitmap]::new((Get-Item $Image).FullName)
$W = $img.Width; $H = $img.Height
$pxPerUnit = 60.0
function RowOf([double]$worldY) { [int][math]::Round(($H / $pxPerUnit / 2 + 4.6 - $worldY) * $pxPerUnit) }
function ColOf([double]$worldX) { [int][math]::Round(($worldX + 13.3333) * $pxPerUnit) }

function IsSky($c) { return ($c.B -gt ($c.R + 35)) -and ($c.G -gt ($c.R + 15)) }
function IsGreen($c) { return ($c.G -gt ($c.R + 25)) -and ($c.G -gt ($c.B + 10)) }
function Luma($c) { return 0.2126 * $c.R + 0.7152 * $c.G + 0.0722 * $c.B }

# --- 1. Стена: доля неба/леса и самый широкий вертикальный просвет
$wallTop = RowOf 10.54
$wallBottom = RowOf 2.85
$sky = 0; $green = 0; $total = 0
$skyColumns = New-Object bool[] $W
for ($x = 0; $x -lt $W; $x++) { $skyColumns[$x] = $true }
for ($y = $wallTop; $y -lt $wallBottom; $y++) {
    for ($x = 0; $x -lt $W; $x += 2) {
        $c = $img.GetPixel($x, $y)
        $total++
        if (IsSky $c) { $sky++; $skyColumns[$x] = $false }
        elseif (IsGreen $c) { $green++ }
    }
}
$skyPct = 100.0 * $sky / $total
$greenPct = 100.0 * $green / $total
$maxRun = 0; $run = 0
for ($x = 0; $x -lt $W; $x++) { if ($skyColumns[$x]) { $run += 2; if ($run -gt $maxRun) { $maxRun = $run } } else { $run = 0 } }
"WALL: rows $wallTop..$wallBottom | sky=$([math]::Round($skyPct,2))% green=$([math]::Round($greenPct,2))% | widestSkyColumnRun=$maxRun px"

# --- 2. Полоса ниже пола: небо и вертикальные швы
$bandTop = RowOf (-0.57)
$bandBottom = $H - 1
$sky2 = 0; $total2 = 0
for ($y = $bandTop; $y -le $bandBottom; $y++) {
    for ($x = 0; $x -lt $W; $x += 2) { $c = $img.GetPixel($x, $y); $total2++; if (IsSky $c) { $sky2++ } }
}
$sky2Pct = 100.0 * $sky2 / $total2
$seams = 0
for ($x = 1; $x -lt $W; $x++) {
    $hit = 0; $rows = 0
    for ($y = $bandTop; $y -le $bandBottom; $y += 3) {
        $a = Luma $img.GetPixel($x - 1, $y); $b = Luma $img.GetPixel($x, $y)
        $rows++; if ([math]::Abs($a - $b) -gt 10) { $hit++ }
    }
    if ($rows -gt 0 -and ($hit / $rows) -gt 0.6) { $seams++ }
}
"UNDERFLOOR: rows $bandTop..$bandBottom | sky=$([math]::Round($sky2Pct,2))% | verticalSeams=$seams"

# --- 3. Контактная тень под Хомяком (feet y=0.9, x=−6.4) против пола рядом
$t1 = RowOf (0.9 - 0.08); $t2 = RowOf (0.9 - 0.42)
$c1 = ColOf (-6.95); $c2 = ColOf (-5.85)
$r1 = ColOf (-9.60); $r2 = ColOf (-8.50)
$shadowSum = 0.0; $shadowN = 0; $refSum = 0.0; $refN = 0
for ($y = $t1; $y -le $t2; $y++) {
    for ($x = $c1; $x -le $c2; $x++) { $shadowSum += (Luma $img.GetPixel($x, $y)); $shadowN++ }
    for ($x = $r1; $x -le $r2; $x++) { $refSum += (Luma $img.GetPixel($x, $y)); $refN++ }
}
$shadowLuma = $shadowSum / [math]::Max(1, $shadowN)
$refLuma = $refSum / [math]::Max(1, $refN)
$drop = 100.0 * ($refLuma - $shadowLuma) / [math]::Max(0.001, $refLuma)
"SHADOW(hamster): rows $t1..$t2 | lumaUnder=$([math]::Round($shadowLuma,1)) lumaRef=$([math]::Round($refLuma,1)) drop=$([math]::Round($drop,1))%"

$img.Dispose()
