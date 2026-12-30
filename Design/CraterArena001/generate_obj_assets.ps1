$ErrorActionPreference = 'Stop'

$sourceRoot = Join-Path $PSScriptRoot '../../Assets/Art/CraterArena001/Source'
New-Item -ItemType Directory -Force -Path $sourceRoot | Out-Null

function New-Buffers {
    return @{
        Vertices = New-Object 'System.Collections.Generic.List[object]'
        UVs = New-Object 'System.Collections.Generic.List[object]'
        Faces = New-Object 'System.Collections.Generic.List[object]'
    }
}

function Add-Vertex($buffer, [double]$x, [double]$y, [double]$z, [double]$u, [double]$v) {
    $buffer.Vertices.Add(@($x, $y, $z))
    $buffer.UVs.Add(@($u, $v))
    return $buffer.Vertices.Count
}

function Add-Triangle($buffer, [int]$a, [int]$b, [int]$c) {
    $buffer.Faces.Add(@($a, $b, $c))
}

function Write-Obj($name, $buffer, $material) {
    $lines = New-Object 'System.Collections.Generic.List[string]'
    $lines.Add("mtllib CraterArenaMaterials.mtl")
    $lines.Add("o $name")
    foreach ($v in $buffer.Vertices) { $lines.Add(('v {0:F5} {1:F5} {2:F5}' -f $v[0], $v[1], $v[2])) }
    foreach ($uv in $buffer.UVs) { $lines.Add(('vt {0:F5} {1:F5}' -f $uv[0], $uv[1])) }
    $lines.Add("usemtl $material")
    foreach ($f in $buffer.Faces) { $lines.Add(('f {0}/{0} {1}/{1} {2}/{2}' -f $f[0], $f[1], $f[2])) }
    Set-Content -LiteralPath (Join-Path $sourceRoot "$name.obj") -Value $lines -Encoding ascii
}

function New-Prism($name, [double]$radiusX, [double]$radiusZ, [double]$height, [int]$sides, [int]$seed, $material) {
    $random = [System.Random]::new($seed)
    $buffer = New-Buffers
    $top = @(); $bottom = @()
    for ($i = 0; $i -lt $sides; $i++) {
        $a = $i / [double]$sides * [Math]::PI * 2
        $j = 0.94 + $random.NextDouble() * 0.06
        $top += Add-Vertex $buffer ([Math]::Cos($a) * $radiusX * $j) $height ([Math]::Sin($a) * $radiusZ * $j) ($i / [double]$sides) 1
        $bottom += Add-Vertex $buffer ([Math]::Cos($a) * $radiusX * $j) 0 ([Math]::Sin($a) * $radiusZ * $j) ($i / [double]$sides) 0
    }
    $topCenter = Add-Vertex $buffer 0 $height 0 0.5 0.5
    $bottomCenter = Add-Vertex $buffer 0 0 0 0.5 0.5
    for ($i = 0; $i -lt $sides; $i++) {
        $n = ($i + 1) % $sides
        Add-Triangle $buffer $topCenter $top[$i] $top[$n]
        Add-Triangle $buffer $bottomCenter $bottom[$n] $bottom[$i]
        Add-Triangle $buffer $top[$i] $bottom[$i] $bottom[$n]
        Add-Triangle $buffer $top[$i] $bottom[$n] $top[$n]
    }
    Write-Obj $name $buffer $material
}

function New-Rock($name, [double]$width, [double]$height, [double]$depth, [int]$sides, [int]$seed) {
    $random = [System.Random]::new($seed)
    $buffer = New-Buffers
    $rings = @()
    for ($ring = 0; $ring -lt 3; $ring++) {
        $ringIndices = @()
        $y = if ($ring -eq 0) { 0 } elseif ($ring -eq 1) { $height * 0.5 } else { $height }
        for ($i = 0; $i -lt $sides; $i++) {
            $a = $i / [double]$sides * [Math]::PI * 2
            $j = 0.76 + $random.NextDouble() * 0.36
            $scale = if ($ring -eq 1) { 0.88 } elseif ($ring -eq 2) { 0.62 + $random.NextDouble() * 0.18 } else { 1 }
            $ringIndices += Add-Vertex $buffer ([Math]::Cos($a) * $width * $j * $scale) $y ([Math]::Sin($a) * $depth * $j * $scale) ($i / [double]$sides) ($ring / 2.0)
        }
        $rings += ,$ringIndices
    }
    $topCenter = Add-Vertex $buffer 0 ($height * 1.04) 0 0.5 1
    $bottomCenter = Add-Vertex $buffer 0 0 0 0.5 0
    for ($i = 0; $i -lt $sides; $i++) {
        $n = ($i + 1) % $sides
        Add-Triangle $buffer $bottomCenter $rings[0][$n] $rings[0][$i]
        for ($ring = 0; $ring -lt 2; $ring++) {
            Add-Triangle $buffer $rings[$ring][$i] $rings[$ring + 1][$i] $rings[$ring + 1][$n]
            Add-Triangle $buffer $rings[$ring][$i] $rings[$ring + 1][$n] $rings[$ring][$n]
        }
        Add-Triangle $buffer $topCenter $rings[2][$i] $rings[2][$n]
    }
    Write-Obj $name $buffer 'CraterRock'
}

function New-Root {
    $buffer = New-Buffers
    $points = @(@(-1.5, 0.14, 0), @(-0.6, 0.25, 0.12), @(0.35, 0.17, -0.05), @(1.25, 0.08, 0.15))
    $sides = 6
    $rings = @()
    for ($p = 0; $p -lt $points.Count; $p++) {
        $point = $points[$p]
        $next = if ($p -eq $points.Count - 1) { $points[$p - 1] } else { $points[$p + 1] }
        $tx = $next[0] - $point[0]; $tz = $next[2] - $point[2]
        $length = [Math]::Sqrt($tx * $tx + $tz * $tz); $tx /= $length; $tz /= $length
        $sx = -$tz; $sz = $tx
        $radius = 0.28 - 0.20 * ($p / [double]($points.Count - 1))
        $indices = @()
        for ($i = 0; $i -lt $sides; $i++) {
            $a = $i / [double]$sides * [Math]::PI * 2
            $indices += Add-Vertex $buffer ($point[0] + $sx * [Math]::Sin($a) * $radius) ($point[1] + [Math]::Cos($a) * $radius) ($point[2] + $sz * [Math]::Sin($a) * $radius) ($i / [double]$sides) ($p / [double]($points.Count - 1))
        }
        $rings += ,$indices
    }
    for ($p = 0; $p -lt $rings.Count - 1; $p++) {
        for ($i = 0; $i -lt $sides; $i++) {
            $n = ($i + 1) % $sides
            Add-Triangle $buffer $rings[$p][$i] $rings[$p + 1][$i] $rings[$p + 1][$n]
            Add-Triangle $buffer $rings[$p][$i] $rings[$p + 1][$n] $rings[$p][$n]
        }
    }
    Write-Obj 'CraterRoot' $buffer 'CraterBark'
}

function New-Grass {
    $buffer = New-Buffers
    for ($i = 0; $i -lt 6; $i++) {
        $a = $i / 6.0 * [Math]::PI * 2
        $sideX = -[Math]::Sin($a) * 0.08; $sideZ = [Math]::Cos($a) * 0.08
        $x = [Math]::Cos($a) * 0.12; $z = [Math]::Sin($a) * 0.12
        $base = Add-Vertex $buffer ($x - $sideX) 0 ($z - $sideZ) 0 0
        $mid = Add-Vertex $buffer ($x - $sideX * 0.35) 0.45 ($z - $sideZ * 0.35) 0.5 0.5
        $tip = Add-Vertex $buffer ($x + [Math]::Cos($a) * 0.15) 1.0 ($z + [Math]::Sin($a) * 0.15) 1 1
        $midR = Add-Vertex $buffer ($x + $sideX * 0.35) 0.45 ($z + $sideZ * 0.35) 0.5 0.5
        $baseR = Add-Vertex $buffer ($x + $sideX) 0 ($z + $sideZ) 1 0
        Add-Triangle $buffer $base $mid $tip; Add-Triangle $buffer $tip $midR $baseR
        Add-Triangle $buffer $baseR $midR $tip; Add-Triangle $buffer $tip $mid $base
    }
    Write-Obj 'CraterGrassTuft' $buffer 'CraterGrass'
}

function New-Bush {
    $buffer = New-Buffers
    $lobes = @(@(-0.42, 0.45, 0, 0.58, 0.58, 0.55), @(0.25, 0.52, 0.08, 0.72, 0.7, 0.62), @(0.72, 0.33, -0.18, 0.45, 0.43, 0.42))
    foreach ($lobe in $lobes) {
        $start = $buffer.Vertices.Count + 1; $sides = 8; $rings = 3
        for ($ring = 0; $ring -lt $rings; $ring++) {
            $v = $ring / [double]($rings - 1); $y = -1 + 2 * $v; $r = [Math]::Sqrt([Math]::Max(0, 1 - $y * $y))
            for ($i = 0; $i -lt $sides; $i++) {
                $a = $i / [double]$sides * [Math]::PI * 2
                Add-Vertex $buffer ($lobe[0] + [Math]::Cos($a) * $r * $lobe[3]) ($lobe[1] + $y * $lobe[4] * 0.5) ($lobe[2] + [Math]::Sin($a) * $r * $lobe[5]) ($i / [double]$sides) $v | Out-Null
            }
        }
        for ($ring = 0; $ring -lt $rings - 1; $ring++) {
            for ($i = 0; $i -lt $sides; $i++) {
                $n = ($i + 1) % $sides; $a = $start + $ring * $sides + $i; $b = $start + $ring * $sides + $n; $c = $start + ($ring + 1) * $sides + $i; $d = $start + ($ring + 1) * $sides + $n
                Add-Triangle $buffer $a $c $d; Add-Triangle $buffer $a $d $b
            }
        }
    }
    Write-Obj 'CraterBush' $buffer 'CraterBush'
}

New-Prism 'CraterGround_24m' 12 12 0.62 16 4201 'CraterGround'
New-Rock 'CraterRock_A' 1.35 1.20 1.10 7 4202
New-Rock 'CraterRock_B' 1.75 1.45 1.30 8 4203
New-Rock 'CraterRock_C' 2.20 1.85 1.60 9 4204
New-Rock 'CraterRock_D' 2.90 2.15 1.90 10 4205
New-Prism 'CraterStump' 1.0 0.9 1.15 9 4206 'CraterBark'
New-Root
New-Grass
New-Bush

$mtl = @"
newmtl CraterGround
Kd 0.58 0.55 0.47
Ka 0.58 0.55 0.47
Ks 0.05 0.05 0.05
Ns 8
newmtl CraterRock
Kd 0.28 0.30 0.28
Ka 0.28 0.30 0.28
Ks 0.05 0.05 0.05
Ns 8
newmtl CraterBark
Kd 0.25 0.20 0.15
Ka 0.25 0.20 0.15
Ks 0.04 0.04 0.04
Ns 8
newmtl CraterGrass
Kd 0.35 0.39 0.25
Ka 0.35 0.39 0.25
Ks 0.02 0.02 0.02
Ns 4
newmtl CraterBush
Kd 0.29 0.34 0.25
Ka 0.29 0.34 0.25
Ks 0.02 0.02 0.02
Ns 4
"@
Set-Content -LiteralPath (Join-Path $sourceRoot 'CraterArenaMaterials.mtl') -Value $mtl -Encoding ascii

Add-Type -AssemblyName System.Drawing
function New-Texture($name, [int]$size, [int]$seed, [int]$r, [int]$g, [int]$b) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $cellSize = [Math]::Max(8, [int]($size / 12))
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            $cellX = [int][Math]::Floor($x / [double]$cellSize)
            $cellY = [int][Math]::Floor($y / [double]$cellSize)
            $cellRandom = [System.Random]::new($seed + $cellX * 92821 + $cellY * 68917)
            $coarse = 0.82 + $cellRandom.NextDouble() * 0.28
            $micro = 0.97 + (($x * 13 + $y * 17 + $seed) % 7) / 100.0
            $noise = $coarse * $micro
            $rr = [Math]::Min(255, [Math]::Max(0, [int]($r * $noise)))
            $gg = [Math]::Min(255, [Math]::Max(0, [int]($g * $noise)))
            $bb = [Math]::Min(255, [Math]::Max(0, [int]($b * $noise)))
            $bmp.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, $rr, $gg, $bb))
        }
    }
    $bmp.Save((Join-Path $sourceRoot "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

New-Texture 'CraterGround_HandPainted' 256 2201 148 140 120
New-Texture 'CraterRock_HandPainted' 128 2202 72 76 71
New-Texture 'CraterBark_HandPainted' 128 2203 64 51 38
New-Texture 'CraterGrass_HandPainted' 128 2204 89 99 64
New-Texture 'CraterStain' 128 2205 54 41 29
Write-Output "OBJ and PNG source assets written to $sourceRoot"
