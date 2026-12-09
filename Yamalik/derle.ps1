param(
    [switch]$Calistir,
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$kok = $PSScriptRoot

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'csc.exe bulunamadi. .NET Framework 4.x gerekli.'
}

$cekirdek = Get-ChildItem (Join-Path $kok 'Yamalik.Core') -Filter *.cs | ForEach-Object { $_.FullName }
$uygulama = Get-ChildItem (Join-Path $kok 'Yamalik.App') -Filter *.cs | ForEach-Object { $_.FullName }
$testler = Get-ChildItem (Join-Path $kok 'Yamalik.Tests') -Filter *.cs | ForEach-Object { $_.FullName }

$referanslar = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll',
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll'
)

$ortak = @('/nologo', '/codepage:65001', '/optimize+', '/platform:anycpu', '/langversion:5') + $referanslar

function Derle([string]$cikti, [string]$tur, [string]$giris, [string[]]$kaynaklar) {
    $argumanlar = @() + $ortak
    $argumanlar += "/target:$tur"
    $argumanlar += "/out:$cikti"
    if ($giris) { $argumanlar += "/main:$giris" }
    $argumanlar += $kaynaklar
    Write-Host "Derleniyor: $cikti"
    & $csc @argumanlar
    if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz: $cikti" }
}

$exe = Join-Path $kok 'Yamalik.exe'
Derle $exe 'winexe' 'Yamalik.App.Program' ($cekirdek + $uygulama)

if ($Test) {
    $testExe = Join-Path $kok 'Yamalik.Tests.exe'
    Derle $testExe 'exe' 'Yamalik.Tests.Program' ($cekirdek + $testler)
    Write-Host ''
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw 'Testler basarisiz.' }
}

Write-Host ''
Write-Host "Hazir: $exe"

if ($Calistir) {
    Start-Process -FilePath $exe -WorkingDirectory $kok
}
