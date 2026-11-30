# Draws icon.png (256x256): a wrapped candy in the six science colours with a rename tag.
# Usage: powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path (Split-Path $PSScriptRoot -Parent) "icon.png"
$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = "AntiAlias"
$g.Clear([System.Drawing.Color]::FromArgb(255, 18, 28, 48))

function C($r, $gr, $b) { [System.Drawing.Color]::FromArgb(255, $r, $gr, $b) }

# wrapper twists (left and right fans)
$wrap = New-Object System.Drawing.SolidBrush (C 235 235 245)
$edge = New-Object System.Drawing.Pen (C 120 200 255), 4
$left = [System.Drawing.Point[]]@((New-Object System.Drawing.Point 78, 118), (New-Object System.Drawing.Point 18, 72), (New-Object System.Drawing.Point 30, 118), (New-Object System.Drawing.Point 14, 166), (New-Object System.Drawing.Point 78, 128))
$right = [System.Drawing.Point[]]@((New-Object System.Drawing.Point 178, 118), (New-Object System.Drawing.Point 238, 72), (New-Object System.Drawing.Point 226, 118), (New-Object System.Drawing.Point 242, 166), (New-Object System.Drawing.Point 178, 128))
$g.FillPolygon($wrap, $left); $g.DrawPolygon($edge, $left)
$g.FillPolygon($wrap, $right); $g.DrawPolygon($edge, $right)

# candy body: six colour stripes clipped to an ellipse
$body = New-Object System.Drawing.Drawing2D.GraphicsPath
$body.AddEllipse(62, 70, 132, 108)
$g.SetClip($body)
$cols = @((C 70 130 255), (C 235 60 60), (C 245 200 40), (C 160 80 230), (C 60 200 110), (C 245 245 245))
for ($i = 0; $i -lt 6; $i++) {
    $b = New-Object System.Drawing.SolidBrush $cols[$i]
    $pts = [System.Drawing.Point[]]@((New-Object System.Drawing.Point (60 + 24 * $i), 60), (New-Object System.Drawing.Point (86 + 24 * $i + 60 * [int]($i -eq 5)), 60), (New-Object System.Drawing.Point (56 + 24 * $i + 60 * [int]($i -eq 5)), 190), (New-Object System.Drawing.Point (30 + 24 * $i - 40 * [int]($i -eq 0)), 190))
    $g.FillPolygon($b, $pts)
}
$g.ResetClip()
$g.DrawEllipse((New-Object System.Drawing.Pen (C 255 255 255), 5), 62, 70, 132, 108)
# shine
$g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 255, 255, 255))), 88, 84, 40, 20)

# rename tag: "Aa" label at the bottom
$tag = New-Object System.Drawing.Drawing2D.GraphicsPath
$tag.AddRectangle((New-Object System.Drawing.Rectangle 66, 196, 124, 44))
$g.FillPath((New-Object System.Drawing.SolidBrush (C 120 200 255)), $tag)
$font = New-Object System.Drawing.Font "Segoe UI", 22, ([System.Drawing.FontStyle]::Bold)
$fmt = New-Object System.Drawing.StringFormat
$fmt.Alignment = "Center"; $fmt.LineAlignment = "Center"
$g.DrawString("A > B", $font, (New-Object System.Drawing.SolidBrush (C 18 28 48)), (New-Object System.Drawing.RectangleF 66, 196, 124, 44), $fmt)

$g.Dispose()
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Wrote $out"
