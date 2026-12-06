# Generates src\app.ico for Spectre Clicker (ghost + cursor + red record dot) in several sizes.
# Only needed when the icon design changes; the generated app.ico is part of the source.
# -PreviewPath writes an optional PNG preview of the 256 px image.
param([string]$PreviewPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$target = Join-Path $PSScriptRoot '..\src\app.ico'
$sizes = 16, 24, 32, 48, 64, 256

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $size / 32.0

    # Rounded dark background
    $bg = [System.Drawing.Color]::FromArgb(255, 30, 41, 59)
    $r = 7 * $s
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, 2 * $r, 2 * $r, 180, 90)
    $path.AddArc($size - 2 * $r - 0.01, 0, 2 * $r, 2 * $r, 270, 90)
    $path.AddArc($size - 2 * $r - 0.01, $size - 2 * $r - 0.01, 2 * $r, 2 * $r, 0, 90)
    $path.AddArc(0, $size - 2 * $r - 0.01, 2 * $r, 2 * $r, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush $bg), $path)

    # Ghost: round head, straight sides, scalloped hem (coordinates on a 32 x 32 grid)
    $ghostColor = [System.Drawing.Color]::FromArgb(255, 230, 255, 26) # neon yellow
    $ghost = New-Object System.Drawing.Drawing2D.GraphicsPath
    $ghost.AddArc(3.5 * $s, 4.5 * $s, 16 * $s, 16 * $s, 180, 180)
    $ghost.AddLine(19.5 * $s, 12.5 * $s, 19.5 * $s, 27 * $s)
    foreach ($x0 in 19.5, 14.17, 8.83) {
        $x1 = $x0 - 5.33
        $ghost.AddBezier($x0 * $s, 27 * $s, ($x0 - 1.2) * $s, 23.5 * $s, ($x1 + 1.2) * $s, 23.5 * $s, $x1 * $s, 27 * $s)
    }
    $ghost.CloseFigure()
    if ($size -ge 48) {
        # Soft neon glow; skipped at small sizes where it would only blur the shape
        foreach ($i in 16..1) {
            $glow = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(9, 230, 255, 26)), ($i * 0.3 * $s)
            $glow.LineJoin = 'Round'
            $g.DrawPath($glow, $ghost)
        }
    }
    $g.FillPath((New-Object System.Drawing.SolidBrush $ghostColor), $ghost)

    # Eyes
    $eyeBrush = New-Object System.Drawing.SolidBrush $bg
    $g.FillEllipse($eyeBrush, 7.6 * $s, 10.5 * $s, 3 * $s, 4.2 * $s)
    $g.FillEllipse($eyeBrush, 12.9 * $s, 10.5 * $s, 3 * $s, 4.2 * $s)

    # Small cursor arrow the ghost "hands over", with a dark outline so it stays readable
    $tipX = 20.5; $tipY = 3.5; $k = 0.55
    $pts = @(
        @(0, 0), @(0, 18), @(4.5, 14), @(7.5, 21), @(10.5, 19.8), @(7.5, 13), @(13, 13)
    ) | ForEach-Object { New-Object System.Drawing.PointF (($tipX + $_[0] * $k) * $s), (($tipY + $_[1] * $k) * $s) }
    $outline = New-Object System.Drawing.Pen $bg, ([math]::Max(1.0, 1.6 * $s))
    $outline.LineJoin = 'Round'
    $g.DrawPolygon($outline, [System.Drawing.PointF[]]$pts)
    $g.FillPolygon([System.Drawing.Brushes]::White, [System.Drawing.PointF[]]$pts)

    # Red record dot with a background-coloured ring for separation
    $cx = 25; $cy = 25
    $ring = 6.2 * $s
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $bg), $cx * $s - $ring, $cy * $s - $ring, 2 * $ring, 2 * $ring)
    $dot = 4.8 * $s
    $red = [System.Drawing.Color]::FromArgb(255, 239, 68, 68)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $red), $cx * $s - $dot, $cy * $s - $dot, 2 * $dot, 2 * $dot)

    $g.Dispose()
    return $bmp
}

# Encode one image as a classic 32-bit DIB icon entry (widest compatibility, incl. System.Drawing.Icon).
function Get-DibBytes([System.Drawing.Bitmap]$bmp) {
    $n = $bmp.Width
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $ms
    $maskStride = [int]([math]::Ceiling($n / 32.0) * 4)
    $w.Write([int]40); $w.Write([int]$n); $w.Write([int]($n * 2))
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]0)
    $w.Write([int]($n * $n * 4 + $maskStride * $n)); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0)
    for ($y = $n - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $n; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A)
        }
    }
    $w.Write((New-Object byte[] ($maskStride * $n))) # AND mask unused with alpha
    $w.Flush()
    return $ms.ToArray()
}

$images = foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    [pscustomobject]@{ Size = $size; Bytes = (Get-DibBytes $bmp) }
    if ($PreviewPath -and $size -eq 256) { $bmp.Save($PreviewPath) }
    if ($PreviewPath -and $size -le 32) { $bmp.Save(($PreviewPath -replace '\.png$', "-$size.png")) }
    $bmp.Dispose()
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $dim = if ($img.Size -ge 256) { 0 } else { $img.Size }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$img.Bytes.Length); $w.Write([int]$offset)
    $offset += $img.Bytes.Length
}
foreach ($img in $images) { $w.Write([byte[]]$img.Bytes) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Resolve-Path (Split-Path $target)).Path + '\app.ico', $out.ToArray())
Write-Host "Wrote $target"
