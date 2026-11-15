# Builds the vector-inspired Orbit mark at each native Windows icon size.
# Uses only System.Drawing; no downloads or external design dependencies.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assetDirectory = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Assets'))
[System.IO.Directory]::CreateDirectory($assetDirectory) | Out-Null

function New-OrbitBitmap([int]$size) {
    $drawing = New-Object System.Drawing.Bitmap ($size * 4), ($size * 4)
    $canvas = [System.Drawing.Graphics]::FromImage($drawing)
    $canvas.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $canvas.ScaleTransform($size * 4 / 256.0, $size * 4 / 256.0)
    $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tile.AddArc(8, 8, 120, 120, 180, 90)
    $tile.AddArc(128, 8, 120, 120, 270, 90)
    $tile.AddArc(128, 128, 120, 120, 0, 90)
    $tile.AddArc(8, 128, 120, 120, 90, 90)
    $tile.CloseFigure()
    $background = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(20, 8)), ([System.Drawing.PointF]::new(150, 248)), ([System.Drawing.Color]::FromArgb(43, 54, 76)), ([System.Drawing.Color]::FromArgb(24, 30, 43))
    $background.WrapMode = [System.Drawing.Drawing2D.WrapMode]::TileFlipXY
    $border = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(66, 79, 100)), 1.5
    $canvas.FillPath($background, $tile)
    $canvas.DrawPath($border, $tile)
    $shadow = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(107, 13, 20, 34)), 23
    $shadow.StartCap = $shadow.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $canvas.DrawArc($shadow, 58, 62, 140, 140, -16, 303)
    $ringBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(58, 58)), ([System.Drawing.PointF]::new(198, 198)), ([System.Drawing.Color]::FromArgb(182, 220, 255)), ([System.Drawing.Color]::FromArgb(99, 143, 227))
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend 3
    $blend.Colors = @([System.Drawing.Color]::FromArgb(182, 220, 255), [System.Drawing.Color]::FromArgb(140, 184, 245), [System.Drawing.Color]::FromArgb(99, 143, 227))
    $blend.Positions = @(0.0, 0.5, 1.0)
    $ringBrush.InterpolationColors = $blend
    $ringBrush.WrapMode = [System.Drawing.Drawing2D.WrapMode]::TileFlipXY
    $ring = New-Object System.Drawing.Pen $ringBrush, 19
    $ring.StartCap = $ring.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $canvas.DrawArc($ring, 58, 58, 140, 140, -16, 303)
    $halo = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, 44, 62))
    $canvas.FillEllipse($halo, 161, 62, 33, 33)
    $satellite = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(165, 66)), ([System.Drawing.PointF]::new(180, 91)), ([System.Drawing.Color]::FromArgb(117, 239, 208)), ([System.Drawing.Color]::FromArgb(53, 181, 161))
    $satellite.WrapMode = [System.Drawing.Drawing2D.WrapMode]::TileFlipXY
    $canvas.FillEllipse($satellite, 165, 66, 25, 25)
    $canvas.Dispose()
    foreach ($resource in @($tile, $background, $border, $shadow, $ring, $ringBrush, $halo, $satellite)) { $resource.Dispose() }
    $result = New-Object System.Drawing.Bitmap $size, $size
    $resizer = [System.Drawing.Graphics]::FromImage($result)
    $resizer.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $resizer.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $resizer.DrawImage($drawing, [System.Drawing.Rectangle]::new(0, 0, $size, $size), 0, 0, $drawing.Width, $drawing.Height, [System.Drawing.GraphicsUnit]::Pixel)
    $resizer.Dispose()
    $drawing.Dispose()
    return ,$result
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$frames = @()
foreach ($size in $sizes) {
    $bitmap = New-OrbitBitmap $size
    $memory = New-Object System.IO.MemoryStream
    $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += ,$memory.ToArray()
    if ($size -eq 256) { $bitmap.Save((Join-Path $assetDirectory 'Orbit.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $memory.Dispose()
    $bitmap.Dispose()
}
$stream = [System.IO.File]::Create((Join-Path $assetDirectory 'Orbit.ico'))
$writer = New-Object System.IO.BinaryWriter $stream
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
    $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$frames[$i].Length); $writer.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
$writer.Dispose()

# Contact sheet: inspect legibility on both dark and light backgrounds.
$preview = New-Object System.Drawing.Bitmap 640, 300
$previewCanvas = [System.Drawing.Graphics]::FromImage($preview)
$previewCanvas.Clear([System.Drawing.Color]::FromArgb(24, 30, 43))
$light = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 244, 250))
$previewCanvas.FillRectangle($light, 0, 150, 640, 150)
$text = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(230, 237, 247))
$muted = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(100, 116, 139))
$font = New-Object System.Drawing.Font 'Segoe UI', 11
foreach ($row in @(0, 150)) {
    $x = 20
    foreach ($size in @(16, 24, 32, 48, 64, 96)) {
        $bitmap = New-OrbitBitmap $size
        $previewCanvas.DrawImageUnscaled($bitmap, $x, $row + 20 + (96 - $size) / 2)
        $previewCanvas.DrawString("$size", $font, $(if ($row -eq 0) { $text } else { $muted }), $x, $row + 122)
        $x += $size + 28
        $bitmap.Dispose()
    }
}
$preview.Save((Join-Path $assetDirectory 'Orbit-preview.png'), [System.Drawing.Imaging.ImageFormat]::Png)
foreach ($resource in @($previewCanvas, $preview, $light, $text, $muted, $font)) { $resource.Dispose() }
Write-Output 'Generated Orbit.ico (10 sizes), Orbit.png and preview.'
