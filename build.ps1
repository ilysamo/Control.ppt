# Compila o Control.ppt com o compilador do .NET Framework que já vem no Windows.
# Uso:  powershell -ExecutionPolicy Bypass -File build.ps1
#
# Gera em dist\:
#   ControlPpt.exe e ControlPpt-<versão>.zip  - sempre;
#   ControlPpt-<versão>-Setup.exe             - instalador, se o Inno Setup 6 estiver instalado (jrsoftware.org);
#   ControlPpt-<versão>.msix                  - pacote da Microsoft Store, se o Windows SDK estiver instalado (makeappx.exe).
#     Identidade do pacote (Partner Center > Identidade do produto), por variáveis de ambiente:
#     MSIX_NAME, MSIX_PUBLISHER (ex.: CN=1234ABCD-...) e MSIX_PUBLISHER_NAME. Sem elas, usa valores de teste.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Compilador do .NET Framework 4 (csc.exe) não encontrado.' }

# ---- logo: círculo azul com "play", desenhado em qualquer tamanho ----
Add-Type -AssemblyName System.Drawing
function New-Logo([int]$w, [int]$h, [int]$s) {
    # imagem w x h, com o logo de s px centralizado
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $x = ($w - $s) / 2; $y = ($h - $s) / 2
    $m = [Math]::Max(1, $s / 32)
    $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(29, 78, 216))
    $g.FillEllipse($blue, $x + $m * 0.5, $y + $m * 0.5, $s - $m, $s - $m)
    $pts = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ($x + $s * 0.38), ($y + $s * 0.27)),
        (New-Object System.Drawing.PointF ($x + $s * 0.76), ($y + $s * 0.50)),
        (New-Object System.Drawing.PointF ($x + $s * 0.38), ($y + $s * 0.73)))
    $g.FillPolygon([System.Drawing.Brushes]::White, $pts)
    $g.Dispose()
    $blue.Dispose()
    return $bmp
}

# ---- ícone (ICO com imagens PNG em 16/32/48/256 px) ----
$ico = Join-Path $src 'app.ico'
$sizes = 16, 32, 48, 256
$pngs = foreach ($s in $sizes) {
    $bmp = New-Logo $s $s $s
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
$program = Get-Content (Join-Path $src 'Program.cs') -Raw -Encoding UTF8
$ver = [regex]::Match($program, 'Version\s*=\s*"([^"]+)"').Groups[1].Value
$author = [regex]::Match($program, 'Author\s*=\s*"([^"]+)"').Groups[1].Value
$asm = [regex]::Matches((Get-Content (Join-Path $src 'AssemblyInfo.cs') -Raw -Encoding UTF8), 'Version\("([^"]+)"\)') | ForEach-Object { $_.Groups[1].Value }
foreach ($a in $asm) {
    if ($a -ne "$ver.0" -and $a -ne $ver) { throw "Versões diferentes: Program.cs = $ver, AssemblyInfo.cs = $a. Ajuste as duas para o mesmo número." }
}

# ---- compilação ----
# pacotes de versões anteriores saem, para não confundir
Get-ChildItem $dist -File | Where-Object { $_.Name -match '^ControlPpt(-.+)?\.(zip|msix)$|^ControlPpt-.*Setup\.exe$' } | Remove-Item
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
$docs = (Join-Path $root 'LEIA-ME.txt'), (Join-Path $root 'LICENSE'), (Join-Path $root 'LICENSE.pt-BR.txt')
$zip = Join-Path $dist "ControlPpt-$ver.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path (@($exe) + $docs) -DestinationPath $zip
Write-Host "OK: $exe"
Write-Host "OK: $zip"

# ---- instalador (Inno Setup 6) ----
$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
          "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    & $iscc /Q "/DAppVersion=$ver" (Join-Path $root 'installer\ControlPpt.iss')
    if ($LASTEXITCODE -ne 0) { throw "Falha ao gerar o instalador ($LASTEXITCODE)" }
    Write-Host "OK: $(Join-Path $dist "ControlPpt-$ver-Setup.exe")"
} else {
    Write-Host 'Instalador: pulado (Inno Setup 6 não encontrado).'
}

# ---- pacote MSIX (Microsoft Store) ----
$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
if ($makeappx) {
    $stage = Join-Path $dist 'msix'
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    $assets = Join-Path $stage 'Assets'
    New-Item -ItemType Directory -Force $assets | Out-Null
    Copy-Item (@($exe) + $docs) $stage

    # imagens do pacote (nome, largura, altura, tamanho do logo)
    foreach ($a in @(@('StoreLogo', 50, 50, 50), @('Square44x44Logo', 44, 44, 44), @('Square150x150Logo', 150, 150, 96),
                     @('Wide310x150Logo', 310, 150, 96))) {
        $bmp = New-Logo $a[1] $a[2] $a[3]
        $bmp.Save((Join-Path $assets "$($a[0]).png"), [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
    }

    function Esc([string]$v) { [Security.SecurityElement]::Escape($v) }
    $name = if ($env:MSIX_NAME) { $env:MSIX_NAME } else { 'ControlPpt' }
    $pub = if ($env:MSIX_PUBLISHER) { $env:MSIX_PUBLISHER } else { 'CN=ControlPpt-Teste' }
    $pubName = if ($env:MSIX_PUBLISHER_NAME) { $env:MSIX_PUBLISHER_NAME } else { $author }
    $manifest = (Get-Content (Join-Path $root 'msix\AppxManifest.xml') -Raw -Encoding UTF8).
        Replace('{{NAME}}', (Esc $name)).Replace('{{PUBLISHER}}', (Esc $pub)).
        Replace('{{PUBLISHERNAME}}', (Esc $pubName)).Replace('{{VERSION}}', $ver)
    [IO.File]::WriteAllText((Join-Path $stage 'AppxManifest.xml'), $manifest, (New-Object Text.UTF8Encoding $false))

    $msix = Join-Path $dist "ControlPpt-$ver.msix"
    & $makeappx.FullName pack /o /d $stage /p $msix | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Falha ao gerar o MSIX ($LASTEXITCODE)" }
    Remove-Item $stage -Recurse -Force
    Write-Host "OK: $msix"
} else {
    Write-Host 'MSIX: pulado (Windows SDK / makeappx.exe não encontrado).'
}
