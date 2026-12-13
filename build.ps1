# Compila o Control.ppt com o compilador do .NET Framework que já vem no Windows.
# Uso:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Compilador do .NET Framework 4 (csc.exe) não encontrado.' }

# ---- ícone (ICO com imagens PNG em 16/32/48/256 px) ----
Add-Type -AssemblyName System.Drawing
$ico = Join-Path $src 'app.ico'
$sizes = 16, 32, 48, 256
$pngs = foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $m = [Math]::Max(1, $s / 32)
    $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(29, 78, 216))
    $g.FillEllipse($blue, $m * 0.5, $m * 0.5, $s - $m, $s - $m)
    $pts = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ($s * 0.38), ($s * 0.27)),
        (New-Object System.Drawing.PointF ($s * 0.76), ($s * 0.50)),
        (New-Object System.Drawing.PointF ($s * 0.38), ($s * 0.73)))
    $g.FillPolygon([System.Drawing.Brushes]::White, $pts)
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}
$fs = [System.IO.File]::Create($ico)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = $pngs[$i]
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$d.Length); $bw.Write([UInt32]$offset)
    $offset += $d.Length
}
foreach ($d in $pngs) { $bw.Write([byte[]]$d) }
$bw.Close()

# ---- versão: Program.cs e AssemblyInfo.cs precisam bater ----
$ver = [regex]::Match((Get-Content (Join-Path $src 'Program.cs') -Raw -Encoding UTF8), 'Version\s*=\s*"([^"]+)"').Groups[1].Value
$asm = [regex]::Matches((Get-Content (Join-Path $src 'AssemblyInfo.cs') -Raw -Encoding UTF8), 'Version\("([^"]+)"\)') | ForEach-Object { $_.Groups[1].Value }
foreach ($a in $asm) {
    if ($a -ne "$ver.0" -and $a -ne $ver) { throw "Versões diferentes: Program.cs = $ver, AssemblyInfo.cs = $a. Ajuste as duas para o mesmo número." }
}

# ---- compilação ----
$exe = Join-Path $dist 'ControlPpt.exe'
$files = Get-ChildItem (Join-Path $src '*.cs') | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
    "/out:$exe" "/win32icon:$ico" `
    "/resource:$(Join-Path $src 'web\index.html'),ControlPpt.index.html" `
    "/resource:$(Join-Path $src 'github.png'),ControlPpt.github.png" `
    /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    $files
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação ($LASTEXITCODE)" }

# ---- pacote para levar à igreja ----
$zip = Join-Path $dist 'ControlPpt.zip'
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path $exe, (Join-Path $root 'LEIA-ME.txt'), (Join-Path $root 'LICENSE'), (Join-Path $root 'LICENSE.pt-BR.txt') -DestinationPath $zip
Write-Host "OK: $exe"
Write-Host "OK: $zip"
