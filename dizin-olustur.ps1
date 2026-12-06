# Yamalik directory builder
# Scans oyunlar/<slug>/oyun.json and blogu/<slug>/yazi.json, resolves gallery,
# patch files and external (GitHub Releases) links, then writes:
#   veriler/oyunlar.json, veriler/arama.json, veriler/blog.json
#   oyun/<slug>/index.html, indir/<slug>/<paket>/index.html
#   blog/index.html, blog/<slug>/index.html
#   sitemap.xml, robots.txt
# Requires no external modules. Output is UTF-8 without BOM.
#
# -Dogrula : checks every external patch URL with an HTTP HEAD request and
#            records the result in the generated JSON.

param([switch]$Dogrula)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$gamesDir = Join-Path $root 'oyunlar'
$blogDir = Join-Path $root 'blogu'
$dataDir = Join-Path $root 'veriler'
$templateDir = Join-Path $root 'sablonlar'
$imageExt = @('.jpg', '.jpeg', '.png', '.webp', '.gif', '.avif')

# Canonical site address. Change this when the domain changes.
$siteUrl = 'https://yakupakn.github.io/yamalik'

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

function Html([string]$value) {
    if ($null -eq $value) { return '' }
    return [System.Net.WebUtility]::HtmlEncode($value)
}

function Get-PatchSlug([string]$name) {
    $base = [IO.Path]::GetFileNameWithoutExtension($name)
    $base = $base.ToLowerInvariant()
    $base = [Text.RegularExpressions.Regex]::Replace($base, '[^a-z0-9]+', '-').Trim('-')
    if ($base.Length -gt 60) { $base = $base.Substring(0, 60).Trim('-') }
    if (-not $base) { $base = 'yama' }
    return $base
}

function Get-Slug([string]$value) {
    if ($value -notmatch '^[a-z0-9][a-z0-9-]{0,59}$') { return '' }
    return $value
}

function Test-Url([string]$url) {
    try {
        $code = & curl.exe -s -o NUL -L --max-time 30 -w "%{http_code}" $url 2>$null
        return [string]$code
    } catch {
        return '000'
    }
}

if (-not (Test-Path $gamesDir)) {
    throw "oyunlar klasoru bulunamadi: $gamesDir"
}
if (-not (Test-Path $dataDir)) {
    New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
}

$pageTemplate = Get-Content -Raw -Encoding UTF8 (Join-Path $templateDir 'sayfa.html')

function Get-Header([string]$kok, [string]$current, [string]$anchor) {
    $items = @(
        @{ k = 'magaza';   t = 'Mağaza';   h = 'index.html' },
        @{ k = 'yamalar';  t = 'Yamalar';  h = 'yamalar.html' },
        @{ k = 'blog';     t = 'Blog';     h = 'blog/' },
        @{ k = 'ara';      t = 'Arama';    h = 'ara.html' },
        @{ k = 'hakkinda'; t = 'Hakkında'; h = 'hakkinda.html' }
    )
    $nav = New-Object System.Text.StringBuilder
    foreach ($item in $items) {
        $cur = ''
        if ($item.k -eq $current) { $cur = ' aria-current="page"' }
        [void]$nav.Append("<a href=""$kok$($item.h)""$cur>$($item.t)</a>`n      ")
    }
    return @"
<a class="skip-link" href="$anchor">İçeriğe atla</a>

<header class="site-header">
  <div class="wrap bar">
    <a class="brand" href="$($kok)index.html">YAMA<span>LIK</span></a>
    <nav class="main-nav" aria-label="Ana menü">
      $($nav.ToString())
    </nav>
    <form class="searchbox" action="$($kok)ara.html" method="get" role="search">
      <input type="search" name="q" placeholder="Yama ara..." aria-label="Yama ara">
      <button type="submit" aria-label="Ara">⌕</button>
    </form>
  </div>
</header>
"@
}

function Get-Footer([string]$kok) {
    return @"
<footer class="site-footer">
  <div class="wrap">
    <span>YAMALIK • Türkçe yama merkezi</span>
    <span>Gayriresmî hayran çalışması • <a href="$($kok)hakkinda.html">Bilgi</a></span>
  </div>
</footer>
"@
}

function Get-Tokens([string]$kok, [string]$page, [string]$title, [string]$desc, [string]$canonical, [string]$ogimage, [string]$jsonld, [string]$bodyAttr) {
    return @{
        KOK       = $kok
        PAGE      = $page
        TITLE     = $title
        DESC      = $desc
        CANONICAL = $canonical
        OGIMAGE   = $ogimage
        JSONLD    = $jsonld
        BODYATTR  = $bodyAttr
        OGRTYPE   = 'website'
    }
}

function New-Page([hashtable]$tokens, [string]$outPath, [string]$content) {
    $html = $pageTemplate
    $tokens['CONTENT'] = $content
    foreach ($key in @($tokens.Keys)) {
        $html = $html.Replace("{{$key}}", [string]$tokens[$key])
    }
    $dir = Split-Path -Parent $outPath
    if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    Write-Utf8NoBom $outPath $html
}

function Get-JsonLd([string]$name, [string]$desc, [string]$url, [string]$image) {
    $obj = [ordered]@{
        '@context'    = 'https://schema.org'
        '@type'       = 'WebPage'
        'name'        = $name
        'description' = $desc
        'url'         = $url
    }
    if ($image) { $obj['primaryImageOfPage'] = $image }
    $json = ($obj | ConvertTo-Json -Compress) -replace '</', '<\/'
    return "<script type=""application/ld+json"">$json</script>"
}

# ---------------------------------------------------------------------------
# Pass 1: games
# ---------------------------------------------------------------------------
$games = New-Object System.Collections.ArrayList
$search = New-Object System.Collections.ArrayList
$verifyDate = (Get-Date).ToString('yyyy-MM-dd')

foreach ($dir in (Get-ChildItem $gamesDir -Directory | Sort-Object Name)) {
    $slug = $dir.Name
    if (-not (Get-Slug $slug)) {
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

            $external = $null
            if ($meta.hariciYamalar -and $meta.hariciYamalar.PSObject.Properties[$file.Name]) {
                $external = $meta.hariciYamalar.PSObject.Properties[$file.Name].Value
            }

            $url = ''
            $sha = ''
            if ($external) {
                if ($external.url) { $url = [string]$external.url }
                if ($external.sha256) { $sha = ([string]$external.sha256).ToLowerInvariant() }
            }

            $verification = ''
            if ($url) {
                if ($Dogrula) {
                    $code = Test-Url $url
                    if ($code -eq '200') { $verification = 'ok' } else { $verification = "hata ($code)" }
                    Write-Host "   HEAD $($file.Name) -> $code"
                }
            }

            $pathValue = if ($url) { $url } else { "oyunlar/$slug/yamalar/$($file.Name)" }
            $patchSlug = Get-PatchSlug $file.Name

            [void]$patches.Add([pscustomobject]@{
                ad          = $display
                slug        = $patchSlug
                dosya       = $file.Name
                yol         = $pathValue
                boyut       = (Get-InvariantSize $file.Length)
                bayt        = [long]$file.Length
                uzanti      = $file.Extension.TrimStart('.').ToLower()
                aciklama    = $desc
                harici      = [bool]$url
                sha256      = $sha
                dogrulama   = $verification
                dogrulamaT  = if ($verification) { $verifyDate } else { '' }
                sayfa       = "indir/$slug/$patchSlug/"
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
        slug  = $slug
        ad    = $game.ad
        kisa  = $game.kisa
        kapak = $cover
        metin = $searchText
    })

    Write-Host "OK $slug : $($gallery.Count) gorsel, $($patches.Count) yama"
}

# ---------------------------------------------------------------------------
# Pass 2: blog
# ---------------------------------------------------------------------------
$posts = New-Object System.Collections.ArrayList
if (Test-Path $blogDir) {
    foreach ($dir in (Get-ChildItem $blogDir -Directory | Sort-Object Name)) {
        $postSlug = $dir.Name
        if (-not (Get-Slug $postSlug)) {
            Write-Host "SKIP blog/$postSlug : gecersiz klasor adi"
            continue
        }
        $metaPath = Join-Path $dir.FullName 'yazi.json'
        if (-not (Test-Path $metaPath)) { continue }
        try {
            $meta = Get-Content -Raw -Encoding UTF8 $metaPath | ConvertFrom-Json
        } catch {
            Write-Host "SKIP blog/$postSlug : yazi.json okunamadi"
            continue
        }
        if ([string]::IsNullOrWhiteSpace([string]$meta.baslik)) { continue }

        $postCover = ''
        $coverPath = Join-Path $dir.FullName 'kapak.jpg'
        if (Test-Path $coverPath) { $postCover = "blogu/$postSlug/kapak.jpg" }

        [void]$posts.Add([pscustomobject]@{
            slug     = $postSlug
            baslik   = [string]$meta.baslik
            tarih    = if ($meta.tarih) { [string]$meta.tarih } else { $dir.LastWriteTime.ToString('yyyy-MM-dd') }
            ozet     = if ($meta.ozet) { [string]$meta.ozet } else { '' }
            etiketler= @($meta.etiketler)
            icerik   = @($meta.icerik)
            kapak    = $postCover
        })
        Write-Host "OK blog/$postSlug"
    }
}
$posts = @($posts | Sort-Object -Property tarih -Descending)

# ---------------------------------------------------------------------------
# Write data files
# ---------------------------------------------------------------------------
$now = (Get-Date).ToString('yyyy-MM-dd HH:mm')
$payload = [pscustomobject]@{
    surum      = 2
    guncelleme = $now
    oyunlar    = @($games)
}
Write-Utf8NoBom (Join-Path $dataDir 'oyunlar.json') ($payload | ConvertTo-Json -Depth 12)

$index = [pscustomobject]@{
    surum      = 1
    guncelleme = $now
    kayitlar   = @($search)
}
Write-Utf8NoBom (Join-Path $dataDir 'arama.json') ($index | ConvertTo-Json -Depth 8)

$blogPayload = [pscustomobject]@{
    surum      = 1
    guncelleme = $now
    yazilar    = @($posts)
}
Write-Utf8NoBom (Join-Path $dataDir 'blog.json') ($blogPayload | ConvertTo-Json -Depth 10)

# ---------------------------------------------------------------------------
# Pass 3: generate pages
# ---------------------------------------------------------------------------
$detailBody = @'
<main id="detail-root">
  <div class="wrap" style="padding-top:24px">
    <div class="skeleton"></div>
  </div>
</main>
'@

$downloadBody = @'
<main class="wrap" id="main">
  <nav class="breadcrumb" aria-label="Sayfa yolu">
    <a id="dl-crumb-oyun" href="#">Mağaza</a>
    <span class="sep">/</span>
    <span id="dl-crumb-paket">İndirme</span>
  </nav>

  <div class="dl-hero">
    <span class="eyebrow">İndirme paketi</span>
    <h1 id="dl-baslik">Yama paketi</h1>
    <p class="dl-alt" id="dl-alt"></p>
    <div class="dl-facts" id="dl-facts"></div>
    <div class="dl-action">
      <button class="btn btn-primary btn-lg" id="dl-buton" type="button" disabled>İndir</button>
      <span class="dl-durum" id="dl-durum" role="status" aria-live="polite"></span>
    </div>
    <p class="dl-token" id="dl-token" hidden></p>
    <p class="dl-note" id="dl-not"></p>
  </div>

  <div class="reklam-alani" id="reklam-alani" hidden aria-label="Reklam alanı">
    <div class="reklam-ic">
      <span class="reklam-etiket">Reklam</span>
      <p>İndirme sürerken bu alan görünür. Reklam kodunu (ör. AdSense) buraya ekleyebilirsin.</p>
      <p class="reklam-alt">Çeviriler ücretsiz kalıyor; reklam ve bağışlar alan adı ve sunucu masraflarını karşılıyor.</p>
    </div>
  </div>

  <div class="dl-layout">
    <div class="dl-col">
      <section class="panel">
        <h2>Kurulum Adımları</h2>
        <ol class="steps" id="dl-adimlar"></ol>
      </section>
      <section class="panel" id="dl-notlar-panel" hidden>
        <h2>Notlar</h2>
        <ul class="note-list" id="dl-notlar"></ul>
      </section>
      <p class="dl-geri"><a id="dl-geri" href="#">← Oyun sayfasına dön</a></p>
    </div>
    <aside class="dl-aside">
      <section class="panel">
        <h2>Dosya Bilgisi</h2>
        <dl class="info-list" id="dl-dosya"></dl>
      </section>
      <div class="legal-note">
        <strong>Yasal not</strong> Bu indirme oyunun tam sürümünü içermez; yalnızca yama dosyasını içerir. Oyunu ayrıca satın almanız gerekir.
      </div>
    </aside>
  </div>
</main>
'@

$blogListBody = @'
<main class="wrap" id="main">
  <div class="page-head">
    <h1>Blog</h1>
    <p>Türkçe yama sürüm notları, kurulum rehberleri ve site haberleri.</p>
  </div>
  <div class="blog-grid" id="blog-list">
    <div class="skeleton"></div>
  </div>
</main>
'@

$blogPostBody = @'
<main class="wrap" id="main">
  <nav class="breadcrumb" aria-label="Sayfa yolu">
    <a id="yazi-crumb-blog" href="#">Blog</a>
    <span class="sep">/</span>
    <span id="yazi-crumb">Yazı</span>
  </nav>
  <article class="blog-post" id="blog-root">
    <div class="skeleton"></div>
  </article>
</main>
'@

foreach ($game in $games) {
    # --- detail page ---
    $kok = '../../'
    $titlePlain = "$($game.ad) — Türkçe Yama v$($game.surum) | Yamalık"
    $descPlain = "$($game.ad) için Türkçe yama: " + $(if ($game.kisa) { $game.kisa } else { 'kurulum adımları ve indirme paketleri.' })
    $canonical = "$siteUrl/oyun/$($game.slug)/"
    $ogimage = ''
    if ($game.kapak) {
        $ogimage = "<meta property=""og:image"" content=""$siteUrl/$($game.kapak)"">"
    }
    $jsonld = Get-JsonLd $titlePlain $descPlain $canonical $(if ($game.kapak) { "$siteUrl/$($game.kapak)" } else { '' })
    $content = (Get-Header $kok '' '#detail-root') + "`n" + $detailBody + "`n" + (Get-Footer $kok)
    $tokens = Get-Tokens $kok 'detay' (Html $titlePlain) (Html $descPlain) $canonical $ogimage $jsonld " data-oyun=""$($game.slug)"""
    New-Page $tokens (Join-Path $root "oyun/$($game.slug)/index.html") $content

    # --- download pages ---
    foreach ($patch in $game.yamalar) {
        $kok = '../../../'
        $ptitlePlain = "$($patch.ad) — $($game.ad) Türkçe Yama | Yamalık"
        $pdescPlain = "$($game.ad) için $($patch.ad) paketini indir. " + $(if ($patch.aciklama) { $patch.aciklama } else { 'Kurulum adımları ve dosya bilgileri.' })
        $pcanonical = "$siteUrl/indir/$($game.slug)/$($patch.slug)/"
        $pogimage = ''
        if ($game.kapak) { $pogimage = "<meta property=""og:image"" content=""$siteUrl/$($game.kapak)"">" }
        $pjsonld = Get-JsonLd $ptitlePlain $pdescPlain $pcanonical $(if ($game.kapak) { "$siteUrl/$($game.kapak)" } else { '' })
        $pcontent = (Get-Header $kok '' '#main') + "`n" + $downloadBody + "`n" + (Get-Footer $kok)
        $ptokens = Get-Tokens $kok 'indirme' (Html $ptitlePlain) (Html $pdescPlain) $pcanonical $pogimage $pjsonld " data-oyun=""$($game.slug)"" data-paket=""$($patch.dosya)"""
        New-Page $ptokens (Join-Path $root "indir/$($game.slug)/$($patch.slug)/index.html") $pcontent
    }
}

# --- blog list ---
$kok = '../'
$blogCanonical = "$siteUrl/blog/"
$blogTitle = 'Blog — Yamalık'
$blogDesc = 'Türkçe yama sürüm notları, kurulum rehberleri ve site haberleri.'
$blogJsonLd = Get-JsonLd $blogTitle $blogDesc $blogCanonical ''
$blogContent = (Get-Header $kok 'blog' '#main') + "`n" + $blogListBody + "`n" + (Get-Footer $kok)
$blogTokens = Get-Tokens $kok 'blog' (Html $blogTitle) (Html $blogDesc) $blogCanonical '' $blogJsonLd ''
New-Page $blogTokens (Join-Path $root 'blog/index.html') $blogContent

# --- blog posts ---
foreach ($post in $posts) {
    $kok = '../../'
    $postTitle = "$($post.baslik) — Yamalık Blog"
    $postCanonical = "$siteUrl/blog/$($post.slug)/"
    $postOg = ''
    if ($post.kapak) { $postOg = "<meta property=""og:image"" content=""$siteUrl/$($post.kapak)"">" }
    $postJsonLd = Get-JsonLd $postTitle $post.ozet $postCanonical $(if ($post.kapak) { "$siteUrl/$($post.kapak)" } else { '' })
    $postContent = (Get-Header $kok 'blog' '#main') + "`n" + $blogPostBody + "`n" + (Get-Footer $kok)
    $postTokens = Get-Tokens $kok 'blog-yazi' (Html $postTitle) (Html $post.ozet) $postCanonical $postOg $postJsonLd " data-yazi=""$($post.slug)"""
    New-Page $postTokens (Join-Path $root "blog/$($post.slug)/index.html") $postContent
}

# ---------------------------------------------------------------------------
# Sitemap + robots
# ---------------------------------------------------------------------------
$urls = New-Object System.Collections.ArrayList
[void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/"; mod = (Get-Date).ToString('yyyy-MM-dd') })
foreach ($page in @('yamalar.html', 'ara.html', 'hakkinda.html', 'blog/')) {
    [void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/$page"; mod = (Get-Date).ToString('yyyy-MM-dd') })
}
foreach ($game in $games) {
    [void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/oyun/$($game.slug)/"; mod = $game.guncelleme })
    foreach ($patch in $game.yamalar) {
        [void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/indir/$($game.slug)/$($patch.slug)/"; mod = $game.guncelleme })
    }
}
foreach ($post in $posts) {
    [void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/blog/$($post.slug)/"; mod = $post.tarih })
}

$sm = New-Object System.Text.StringBuilder
[void]$sm.AppendLine('<?xml version="1.0" encoding="UTF-8"?>')
[void]$sm.AppendLine('<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">')
foreach ($u in $urls) {
    [void]$sm.AppendLine("  <url><loc>$(Html $u.loc)</loc><lastmod>$($u.mod)</lastmod></url>")
}
[void]$sm.AppendLine('</urlset>')
Write-Utf8NoBom (Join-Path $root 'sitemap.xml') $sm.ToString()

$robots = "User-agent: *`nAllow: /`n`nSitemap: $siteUrl/sitemap.xml`n"
Write-Utf8NoBom (Join-Path $root 'robots.txt') $robots

Write-Host ""
Write-Host "Bitti: $($games.Count) oyun, $($posts.Count) blog yazisi"
Write-Host "Sayfalar: oyun/*/index.html, indir/*/*/index.html, blog/*/index.html, sitemap.xml, robots.txt"
