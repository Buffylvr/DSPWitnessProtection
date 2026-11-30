# Draws icon.png (256x256): the striped candy in disguise (glasses, eyebrows, fake mustache) - Witness Protection.
# Usage: powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path (Split-Path $PSScriptRoot -Parent) "icon.png"
$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = "AntiAlias"
$g.Clear([System.Drawing.Color]::FromArgb(255, 18, 28, 48))

function C($r, $gr, $b) { [System.Drawing.Color]::FromArgb(255, $r, $gr, $b) }
function P($x, $y) { New-Object System.Drawing.Point $x, $y }
function Brush($c) { New-Object System.Drawing.SolidBrush $c }

# wrapper twists
$wrap = Brush (C 235 235 245)
$edge = New-Object System.Drawing.Pen (C 120 200 255), 4
$left = [System.Drawing.Point[]]@((P 66 120), (P 8 70), (P 22 124), (P 6 178), (P 66 136))
$right = [System.Drawing.Point[]]@((P 190 120), (P 248 70), (P 234 124), (P 250 178), (P 190 136))
$g.FillPolygon($wrap, $left); $g.DrawPolygon($edge, $left)
$g.FillPolygon($wrap, $right); $g.DrawPolygon($edge, $right)

# candy body: six science-colour stripes clipped to an ellipse
$bx = 52; $by = 64; $bw = 152; $bh = 128
$body = New-Object System.Drawing.Drawing2D.GraphicsPath
$body.AddEllipse($bx, $by, $bw, $bh)
$g.SetClip($body)
$cols = @((C 70 130 255), (C 235 60 60), (C 245 200 40), (C 160 80 230), (C 60 200 110), (C 245 245 245))
for ($i = 0; $i -lt 6; $i++) {
    $x0 = 40 + 28 * $i
    $w = 30; if ($i -eq 5) { $w = 120 }
    $pts = [System.Drawing.Point[]]@((P ($x0 + 30) 50), (P ($x0 + 30 + $w) 50), (P ($x0 + $w) 210), (P ($x0 - 20 * [int]($i -eq 0)) 210))
    $g.FillPolygon((Brush $cols[$i]), $pts)
}
$g.ResetClip()
$g.DrawEllipse((New-Object System.Drawing.Pen (C 255 255 255), 5), $bx, $by, $bw, $bh)

# disguise: bushy eyebrows, round black glasses, big nose, fake mustache
$black = Brush (C 20 20 24)
$frame = New-Object System.Drawing.Pen (C 20 20 24), 7
$g.FillEllipse($black, 74, 88, 46, 14)      # eyebrows
$g.FillEllipse($black, 136, 88, 46, 14)
$g.DrawEllipse($frame, 80, 102, 40, 34)     # glasses
$g.DrawEllipse($frame, 136, 102, 40, 34)
$g.DrawLine($frame, 120, 116, 136, 116)     # bridge
$g.FillEllipse((Brush ([System.Drawing.Color]::FromArgb(150, 180, 220, 255))), 84, 106, 32, 26)
$g.FillEllipse((Brush ([System.Drawing.Color]::FromArgb(150, 180, 220, 255))), 140, 106, 32, 26)
$g.FillEllipse((Brush (C 240 170 140)), 113, 118, 30, 30)   # nose
$g.DrawEllipse((New-Object System.Drawing.Pen (C 150 90 70), 3), 113, 118, 30, 30)
$must = New-Object System.Drawing.Drawing2D.GraphicsPath  # mustache: two curled halves
$must.AddBezier((P 128 150), (P 112 140), (P 84 142), (P 76 160))
$must.AddBezier((P 76 160), (P 92 170), (P 116 166), (P 128 158))
$must.AddBezier((P 128 158), (P 140 166), (P 164 170), (P 180 160))
$must.AddBezier((P 180 160), (P 172 142), (P 144 140), (P 128 150))
$g.FillPath($black, $must)

# "?" name tag: the item's old name is classified
$tag = New-Object System.Drawing.Rectangle 70, 206, 116, 40
$g.FillRectangle((Brush (C 120 200 255)), $tag)
$font = New-Object System.Drawing.Font "Segoe UI", 20, ([System.Drawing.FontStyle]::Bold)
$fmt = New-Object System.Drawing.StringFormat
$fmt.Alignment = "Center"; $fmt.LineAlignment = "Center"
$g.DrawString("???", $font, (Brush (C 18 28 48)), (New-Object System.Drawing.RectangleF 70, 206, 116, 40), $fmt)

$g.Dispose()
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Wrote $out"
