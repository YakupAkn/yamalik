# Yamalik directory builder
# Scans oyunlar/<slug>/oyun.json, resolves gallery and patch files,
# then writes veriler/oyunlar.json and veriler/arama.json.
# Requires no external modules. Output is UTF-8 without BOM.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$gamesDir = Join-Path $root 'oyunlar'
$dataDir = Join-Path $root 'veriler'
$imageExt = @('.jpg', '.jpeg', '.png', '.webp', '.gif', '.avif')

function Get-InvariantSize([long]$bytes) {
    $ci = [Globalization.CultureInfo]::InvariantCulture
    if ($bytes -ge 1MB) { return [string]::Format($ci, '{0:0.#} MB', ($bytes / 1MB)) }
    if ($bytes -ge 1KB) { return [string]::Format($ci, '{0:0} KB', ($bytes / 1KB)) }
    return [string]::Format($ci, '{0} B', $bytes)
}

function Write-Utf8NoBom([string]$path, [string]$text) {
    $enc = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($path, $text, $enc)
}

if (-not (Test-Path $gamesDir)) {
    throw "oyunlar klasoru bulunamadi: $gamesDir"
}
if (-not (Test-Path $dataDir)) {
    New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
}

$games = New-Object System.Collections.ArrayList
$search = New-Object System.Collections.ArrayList

foreach ($dir in (Get-ChildItem $gamesDir -Directory | Sort-Object Name)) {
    $slug = $dir.Name
    if ($slug -notmatch '^[a-z0-9][a-z0-9-]{0,59}$') {
        Write-Host "SKIP $slug : gecersiz klasor adi"
        continue
    }

    $metaPath = Join-Path $dir.FullName 'oyun.json'
    if (-not (Test-Path $metaPath)) {
        Write-Host "SKIP $slug : oyun.json yok"
        continue
    }

    try {
        $meta = Get-Content -Raw -Encoding UTF8 $metaPath | ConvertFrom-Json
    } catch {
        Write-Host "SKIP $slug : oyun.json okunamadi - $($_.Exception.Message)"
        continue
    }

    if ([string]::IsNullOrWhiteSpace([string]$meta.ad)) {
        Write-Host "SKIP $slug : 'ad' alani bos"
        continue
    }

    $cover = ''
    $coverPath = Join-Path $dir.FullName 'kapak.jpg'
    if (Test-Path $coverPath) { $cover = "oyunlar/$slug/kapak.jpg" }

    $gallery = New-Object System.Collections.ArrayList
    $galleryDir = Join-Path $dir.FullName 'galeri'
    if (Test-Path $galleryDir) {
        foreach ($img in (Get-ChildItem $galleryDir -File | Where-Object { $imageExt -contains $_.Extension.ToLower() } | Sort-Object Name)) {
            [void]$gallery.Add("oyunlar/$slug/galeri/$($img.Name)")
        }
    }

    $patches = New-Object System.Collections.ArrayList
    $patchDir = Join-Path $dir.FullName 'yamalar'
    $lastWrite = $dir.LastWriteTime
    $hiddenPatches = @()
    if ($meta.gizliYamalar) { $hiddenPatches = @($meta.gizliYamalar) }
    if (Test-Path $patchDir) {
        foreach ($file in (Get-ChildItem $patchDir -File | Where-Object { $_.Name -notmatch '^\.' } | Sort-Object Name)) {
            if ($hiddenPatches -contains $file.Name) { continue }
            if ($file.LastWriteTime -gt $lastWrite) { $lastWrite = $file.LastWriteTime }
            $display = $file.Name
            $desc = ''
            if ($meta.yamaAdlari -and $meta.yamaAdlari.PSObject.Properties[$file.Name]) {
                $display = [string]$meta.yamaAdlari.($file.Name)
            }
            if ($meta.yamaAciklamalari -and $meta.yamaAciklamalari.PSObject.Properties[$file.Name]) {
                $desc = [string]$meta.yamaAciklamalari.($file.Name)
            }
            [void]$patches.Add([pscustomobject]@{
                ad        = $display
                dosya     = $file.Name
                yol       = "oyunlar/$slug/yamalar/$($file.Name)"
                boyut     = (Get-InvariantSize $file.Length)
                bayt      = [long]$file.Length
                uzanti    = $file.Extension.TrimStart('.').ToLower()
                aciklama  = $desc
            })
        }
    }

    if ($meta.oneCikanYama) {
        $featured = [string]$meta.oneCikanYama
        $ordered = New-Object System.Collections.ArrayList
        foreach ($item in ($patches | Where-Object { $_.dosya -eq $featured })) { [void]$ordered.Add($item) }
        foreach ($item in ($patches | Where-Object { $_.dosya -ne $featured })) { [void]$ordered.Add($item) }
        $patches = $ordered
    }

    $game = [pscustomobject]@{
        slug          = $slug
        ad            = [string]$meta.ad
        etiket        = if ($meta.etiket) { [string]$meta.etiket } else { 'PC' }
        kisa          = if ($meta.kisa) { [string]$meta.kisa } else { '' }
        gelistirici   = if ($meta.gelistirici) { [string]$meta.gelistirici } else { '' }
        cikis         = if ($meta.cikis) { [string]$meta.cikis } else { '' }
        turler        = @($meta.turler)
        kapak         = $cover
        galeri        = @($gallery)
        aciklama      = @($meta.aciklama)
        ozellikler    = @($meta.ozellikler)
        kurulum       = @($meta.kurulum)
        notlar        = @($meta.notlar)
        istatistikler = @($meta.istatistikler)
        surum         = if ($meta.surum) { [string]$meta.surum } else { '' }
        degisiklikler = @($meta.degisiklikler)
        yamalar       = @($patches)
        guncelleme    = $lastWrite.ToString('yyyy-MM-dd')
    }
    [void]$games.Add($game)

    $searchText = @(
        $game.ad,
        $game.kisa,
        $game.gelistirici,
        $game.surum,
        ($game.turler -join ' '),
        ($game.ozellikler -join ' '),
        (($patches | ForEach-Object { "$($_.ad) $($_.aciklama)" }) -join ' ')
    ) -join ' '

    [void]$search.Add([pscustomobject]@{
        slug = $slug
        ad   = $game.ad
        kisa = $game.kisa
        kapak = $cover
        metin = $searchText
    })

    Write-Host "OK $slug : $($gallery.Count) gorsel, $($patches.Count) yama"
}

$now = (Get-Date).ToString('yyyy-MM-dd HH:mm')
$payload = [pscustomobject]@{
    surum     = 1
    guncelleme = $now
    oyunlar   = @($games)
}
Write-Utf8NoBom (Join-Path $dataDir 'oyunlar.json') ($payload | ConvertTo-Json -Depth 12)

$index = [pscustomobject]@{
    surum     = 1
    guncelleme = $now
    kayitlar  = @($search)
}
Write-Utf8NoBom (Join-Path $dataDir 'arama.json') ($index | ConvertTo-Json -Depth 8)

Write-Host ""
Write-Host "Bitti: $($games.Count) oyun -> veriler/oyunlar.json, veriler/arama.json"
