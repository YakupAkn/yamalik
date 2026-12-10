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
    return $value.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;').Replace('"', '&quot;').Replace("'", '&#39;')
}

# Görsel boyutları ve WebP yolları (araclar/webp-olustur.py üretir).
$script:gorselMeta = @{}
function Load-GorselMeta([string]$root) {
    $script:gorselMeta = @{}
    $yol = Join-Path $root 'veriler/gorseller.json'
    if (-not (Test-Path $yol)) { return }
    try {
        $veri = Get-Content -Raw -Encoding UTF8 $yol | ConvertFrom-Json
        foreach ($prop in $veri.gorseller.PSObject.Properties) {
            $script:gorselMeta[$prop.Name] = $prop.Value
        }
    } catch {
        Write-Host "UYARI: gorseller.json okunamadi - $($_.Exception.Message)"
    }
}

# <picture> + <img>: WebP varsa onu sunar, JPEG yedek kalır. Boyutlar
# yazıldığı için görsel yüklenirken sayfa kaymıyor.
# $sade = $true ise yalnızca <img> yazılır (flex düzeninde <picture>
# fazladan boşluk ürettiği için kahraman görsellerinde kullanılır).
function Get-ImgHtml([string]$src, [string]$alt, [string]$sinif, [string]$kok, [string]$ek, [bool]$sade = $false) {
    if ([string]::IsNullOrWhiteSpace($src)) { return '' }
    $temiz = $src.Replace('\', '/').TrimStart('/')
    $meta = $script:gorselMeta[$temiz]
    $boyut = ''
    $webp = ''
    if ($meta) {
        if ($meta.w -and $meta.h) { $boyut = ' width="' + $meta.w + '" height="' + $meta.h + '"' }
        if ($meta.webp) { $webp = $meta.webp }
    }
    $attr = ''
    if ($sinif) { $attr += ' class="' + $sinif + '"' }
    $img = '<img' + $attr + ' src="' + $kok + (Html $src) + '" alt="' + (Html $alt) + '"' + $boyut + ' decoding="async"'
    if ($ek) { $img += ' ' + $ek }
    $img += '>'
    if ($sade -or -not $webp) { return $img }
    return '<picture><source type="image/webp" srcset="' + $kok + (Html $webp) + '">' + $img + '</picture>'
}

# Görünen yama adı. Paket adındaki "(v1.0.4)" oyun uyumluluğunu gösteriyorsa
# (yani yama sürümü değilse) ad temizlenir, uyumluluk ayrı etiketle verilir.
function Get-PatchAd($game, $patch) {
    $ad = [string]$patch.ad
    if ($game.uyumluluk -and $game.uyumluluk.etiket) {
        $ad = [regex]::Replace($ad, '\s*\(v[0-9][0-9.]*\)\s*$', '')
    }
    return $ad
}

# Bağlantı hedefi doğrulaması (XSS koruması).
# Yalnızca http(s), mailto ve site içi göreli yollar kabul edilir;
# javascript:, data:, vbscript: ve benzeri şemalar reddedilir.
function SafeHref([string]$value, [string]$kok) {
    if ([string]::IsNullOrWhiteSpace($value)) { return '' }
    $href = $value.Trim()
    if ($href.StartsWith('@/')) { $href = $kok + $href.Substring(2) }
    # HTML entity ile gizlenmiş şema denemelerini (java&#115;cript:) reddet.
    if ($href -match '&(#|amp#)') { return '' }
    if ($href -match '^(?i)(https?://|mailto:)') { return $href }
    if ($href -match '^(?i)[a-z][a-z0-9+.-]*:') { return '' }
    if ($href.StartsWith('//')) { return '' }
    if ($href.Contains('\') -or $href.Contains('"') -or $href.Contains("'")) { return '' }
    return $href
}

function Convert-Inline([string]$text, [string]$kok) {
    if ($null -eq $text) { return '' }
    $encoded = Html $text
    $encoded = [regex]::Replace($encoded, '`([^`]+)`', '<code>$1</code>')
    $encoded = [regex]::Replace($encoded, '\*\*([^*]+)\*\*', '<strong>$1</strong>')
    $encoded = [regex]::Replace($encoded, '\[([^\]]+)\]\(([^)]+)\)', {
        param($m)
        $href = SafeHref $m.Groups[2].Value $kok
        if (-not $href) { return $m.Groups[1].Value }
        return '<a href="' + $href + '">' + $m.Groups[1].Value + '</a>'
    })
    return $encoded
}

function Convert-BlogContent($items, [string]$kok) {
    $sb = New-Object System.Text.StringBuilder
    $inList = $false
    foreach ($raw in @($items)) {
        $line = [string]$raw
        if ($line.StartsWith('## ')) {
            if ($inList) { [void]$sb.AppendLine('</ul>'); $inList = $false }
            [void]$sb.AppendLine('<h2>' + (Convert-Inline $line.Substring(3) $kok) + '</h2>')
        } elseif ($line.StartsWith('### ')) {
            if ($inList) { [void]$sb.AppendLine('</ul>'); $inList = $false }
            [void]$sb.AppendLine('<h3>' + (Convert-Inline $line.Substring(4) $kok) + '</h3>')
        } elseif ($line.StartsWith('> ')) {
            if ($inList) { [void]$sb.AppendLine('</ul>'); $inList = $false }
            [void]$sb.AppendLine('<p class="not-kutusu">' + (Convert-Inline $line.Substring(2) $kok) + '</p>')
        } elseif ($line.StartsWith('- ')) {
            if (-not $inList) { [void]$sb.AppendLine('<ul>'); $inList = $true }
            [void]$sb.AppendLine('<li>' + (Convert-Inline $line.Substring(2) $kok) + '</li>')
        } else {
            if ($inList) { [void]$sb.AppendLine('</ul>'); $inList = $false }
            [void]$sb.AppendLine('<p>' + (Convert-Inline $line $kok) + '</p>')
        }
    }
    if ($inList) { [void]$sb.AppendLine('</ul>') }
    return $sb.ToString()
}

function Remove-Markdown([string]$text) {
    if ([string]::IsNullOrEmpty($text)) { return '' }
    $t = [regex]::Replace($text, '\[([^\]]+)\]\([^)]*\)', '$1')
    $t = [regex]::Replace($t, '\*\*([^*]+)\*\*', '$1')
    return $t.Replace('`', '')
}

function Get-BlogTags($tags, [int]$limit) {
    $sb = New-Object System.Text.StringBuilder
    $list = @($tags)
    if ($limit -gt 0) { $list = @($list | Select-Object -First $limit) }
    foreach ($tag in $list) {
        if ([string]::IsNullOrWhiteSpace([string]$tag)) { continue }
        [void]$sb.Append('<span class="tag">' + (Html ([string]$tag)) + '</span>')
    }
    return $sb.ToString()
}

# Oyun sayfası için ilgili rehber yazıları. Önce oyunun adını/slug'ını
# etiketinde ya da metninde geçen yazılar, sonra genel kurulum/doğrulama
# rehberleri gelir. En fazla $limit yazı döner.
function Get-IlgiliYazilar($game, $posts, [int]$limit = 3) {
    $ad = ([string]$game.ad).ToLowerInvariant()
    $slug = ([string]$game.slug).ToLowerInvariant()
    $genel = @('kurulum', 'rehber', 'doğrulama', 'sorun giderme')
    $puanli = @()
    foreach ($post in @($posts)) {
        $puan = 0
        $etiketler = @($post.etiketler | ForEach-Object { ([string]$_).ToLowerInvariant() })
        if ($etiketler -contains $ad) { $puan += 5 }
        $metin = (([string]$post.baslik) + ' ' + ([string]$post.ozet) + ' ' + ((@($post.icerik) | ForEach-Object { [string]$_ }) -join ' ')).ToLowerInvariant()
        if ($ad -and $metin.Contains($ad)) { $puan += 3 }
        elseif ($slug -and $metin.Contains($slug)) { $puan += 2 }
        foreach ($g in $genel) {
            if ($etiketler -contains $g) { $puan += 1 }
        }
        if ($puan -gt 0) {
            $puanli += [pscustomobject]@{ post = $post; puan = $puan }
        }
    }
    return @($puanli |
        Sort-Object -Property @{ Expression = 'puan'; Descending = $true }, @{ Expression = { $_.post.tarih }; Descending = $true } |
        Select-Object -First $limit |
        ForEach-Object { $_.post })
}

# Blog yazısı için ilgili oyunlar: yazının etiketlerinde oyunun adı varsa
# (ör. "Mind Scanners") ya da yazı slug'ı oyun slug'ını içeriyorsa listelenir.
# Böylece genel rehberlerde yalnızca örnek olarak geçen oyunlar bağlanmaz.
function Get-IlgiliOyunlar($post, $games, [int]$limit = 3) {
    $etiketler = @($post.etiketler | ForEach-Object { ([string]$_).ToLowerInvariant() })
    $postSlug = ([string]$post.slug).ToLowerInvariant()
    $sonuc = @()
    foreach ($game in @($games)) {
        $ad = ([string]$game.ad).ToLowerInvariant()
        $slug = ([string]$game.slug).ToLowerInvariant()
        if (($ad -and $etiketler -contains $ad) -or ($slug -and $postSlug.Contains($slug))) {
            $sonuc += $game
        }
    }
    return @($sonuc | Select-Object -First $limit)
}

function Get-GameFaq($game) {
    $ad = [string]$game.ad
    $steps = @($game.kurulum)
    $stepText = (@($steps | Select-Object -First 3) -join ' ').Replace('`', '')
    if (-not $stepText) { $stepText = 'Oyunu kapat, oyun klasörünün yedeğini al ve paketi çıkar.' }
    $uyum = ''
    if ($game.uyumluluk -and $game.uyumluluk.surum) { $uyum = [string]$game.uyumluluk.surum }
    $uyari = ''
    if ($game.uyumluluk -and $game.uyumluluk.uyari) { $uyari = [string]$game.uyumluluk.uyari }

    $faq = New-Object System.Collections.ArrayList
    $dilAdimi = if ($game.dilAyari -eq $false) { '' } else { ' Ardından oyunun dil ayarını Türkçe yap.' }
    [void]$faq.Add([pscustomobject]@{
        soru = "$ad Türkçe yama nasıl kurulur?"
        cevap = "Kurulum adımları: $stepText$dilAdimi Ayrıntılı anlatım kurulum rehberinde."
    })
    if ($uyum) {
        [void]$faq.Add([pscustomobject]@{
            soru = "$ad Türkçe yama hangi oyun sürümüyle uyumlu?"
            cevap = "Yama $uyum sürümü için hazırlandı. $uyari"
        })
    }
    [void]$faq.Add([pscustomobject]@{
        soru = "$ad Türkçe yaması ücretsiz mi?"
        cevap = "Evet. Yamalık'taki tüm yamalar ücretsizdir. Yama yalnızca çeviri dosyalarını içerir; oyunun kendisini satın alman gerekir."
    })
    [void]$faq.Add([pscustomobject]@{
        soru = "Steam doğrulaması yamayı siler mi?"
        cevap = "Evet. Steam dosya bütünlüğünü doğruladığında değiştirilmiş dosyaları orijinaliyle değiştirir ve yama silinir. Bu durumda indirdiğin paketi yeniden uygulaman yeterlidir."
    })
    return $faq
}

function Get-GameFaqGraph($game) {
    $items = New-Object System.Collections.ArrayList
    foreach ($item in (Get-GameFaq $game)) {
        [void]$items.Add([ordered]@{
            '@type'          = 'Question'
            'name'           = $item.soru
            'acceptedAnswer' = [ordered]@{ '@type' = 'Answer'; 'text' = $item.cevap }
        })
    }
    return [ordered]@{ '@type' = 'FAQPage'; 'mainEntity' = @($items) }
}

function Get-DestekFaqGraph($sorular) {
    $items = New-Object System.Collections.ArrayList
    foreach ($soru in @($sorular)) {
        if (-not $soru.soru) { continue }
        $cevap = [string]$soru.cevap
        $cevap = [regex]::Replace($cevap, '\[([^\]]+)\]\([^)]+\)', '$1')
        $cevap = $cevap.Replace('`', '')
        [void]$items.Add([ordered]@{
            '@type'          = 'Question'
            'name'           = [string]$soru.soru
            'acceptedAnswer' = [ordered]@{ '@type' = 'Answer'; 'text' = $cevap }
        })
    }
    return [ordered]@{ '@type' = 'FAQPage'; 'mainEntity' = @($items) }
}

function Get-GameDetailHtml($game, [string]$kok) {
    $sb = New-Object System.Text.StringBuilder
    $slug = Html ([string]$game.slug)

    [void]$sb.AppendLine('<main id="detail-root" data-statik="1" tabindex="-1">')
    [void]$sb.AppendLine('  <div class="wrap">')
    [void]$sb.AppendLine('    <nav class="breadcrumb" aria-label="Sayfa yolu">')
    [void]$sb.AppendLine('      <a href="' + $kok + 'index.html">Mağaza</a>')
    [void]$sb.AppendLine('      <span class="sep">/</span>')
    [void]$sb.AppendLine('      <span>' + (Html ([string]$game.ad)) + '</span>')
    [void]$sb.AppendLine('    </nav>')
    [void]$sb.AppendLine('  </div>')

    [void]$sb.AppendLine('  <header class="detail-hero">')
    if ($game.kapak) {
        [void]$sb.AppendLine('    ' + (Get-ImgHtml ([string]$game.kapak) '' 'detail-bg' $kok 'aria-hidden="true" loading="eager"' $true))
    }
    [void]$sb.AppendLine('    <div class="wrap">')
    if ($game.kapak) {
        [void]$sb.AppendLine('      ' + (Get-ImgHtml ([string]$game.kapak) ($game.ad + ' kapak görseli') 'detail-cover' $kok 'loading="eager"' $true))
    }
    [void]$sb.AppendLine('      <div class="detail-head">')
    [void]$sb.AppendLine('        <h1>' + (Html ([string]$game.ad)) + ' Türkçe Yama</h1>')
    if ($game.kisa) { [void]$sb.AppendLine('        <p>' + (Html ([string]$game.kisa)) + '</p>') }
    $pills = New-Object System.Text.StringBuilder
    if ($game.etiket) { [void]$pills.Append('<span class="pill">' + (Html ([string]$game.etiket)) + '</span>') }
    if ($game.surum) { [void]$pills.Append('<span class="pill">Yama v' + (Html ([string]$game.surum)) + '</span>') }
    foreach ($tur in @($game.turler)) {
        if ($tur) { [void]$pills.Append('<span class="pill">' + (Html ([string]$tur)) + '</span>') }
    }
    if ($pills.Length) { [void]$sb.AppendLine('        <div class="pills">' + $pills.ToString() + '</div>') }
    [void]$sb.AppendLine('      </div>')
    [void]$sb.AppendLine('    </div>')
    [void]$sb.AppendLine('  </header>')

    [void]$sb.AppendLine('  <div class="wrap">')
    [void]$sb.AppendLine('    <div class="detail-layout">')
    [void]$sb.AppendLine('      <div class="detail-main">')

    if (@($game.aciklama).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Oyun Hakkında</h2>')
        foreach ($p in @($game.aciklama)) { [void]$sb.AppendLine('<p>' + (Convert-Inline ([string]$p) $kok) + '</p>') }
        [void]$sb.AppendLine('        </section>')
    }
    if (@($game.galeri).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Galeri</h2><div class="gallery">')
        foreach ($img in @($game.galeri)) {
            [void]$sb.AppendLine((Get-ImgHtml ([string]$img) ($game.ad + ' ekran görüntüsü') '' $kok 'loading="lazy"'))
        }
        [void]$sb.AppendLine('        </div></section>')
    }
    if (@($game.ozellikler).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Yama Kapsamı</h2><ul class="feature-list">')
        foreach ($item in @($game.ozellikler)) { [void]$sb.AppendLine('<li>' + (Html ([string]$item)) + '</li>') }
        [void]$sb.AppendLine('        </ul></section>')
    }
    if (@($game.kurulum).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Kurulum Adımları</h2><ol class="steps">')
        foreach ($step in @($game.kurulum)) { [void]$sb.AppendLine('<li>' + (Convert-Inline ([string]$step) $kok) + '</li>') }
        [void]$sb.AppendLine('        </ol></section>')
    }
    if (@($game.notlar).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Notlar</h2><ul class="note-list">')
        foreach ($note in @($game.notlar)) { [void]$sb.AppendLine('<li>' + (Convert-Inline ([string]$note) $kok) + '</li>') }
        [void]$sb.AppendLine('        </ul></section>')
    }
    if (@($game.degisiklikler).Count) {
        [void]$sb.AppendLine('        <section class="panel"><h2>Değişiklik Günlüğü</h2><div class="changelog">')
        foreach ($entry in @($game.degisiklikler)) {
            if (-not $entry) { continue }
            [void]$sb.AppendLine('<div class="changelog-item"><div class="changelog-head">')
            if ($entry.surum) { [void]$sb.AppendLine('<span class="changelog-version">v' + (Html ([string]$entry.surum)) + '</span>') }
            if ($entry.tarih) { [void]$sb.AppendLine('<span class="changelog-date">' + (Html ([string]$entry.tarih)) + '</span>') }
            [void]$sb.AppendLine('</div>')
            if (@($entry.maddeler).Count) {
                [void]$sb.AppendLine('<ul class="changelog-list">')
                foreach ($madde in @($entry.maddeler)) { [void]$sb.AppendLine('<li>' + (Convert-Inline ([string]$madde) $kok) + '</li>') }
                [void]$sb.AppendLine('</ul>')
            }
            [void]$sb.AppendLine('</div>')
        }
        [void]$sb.AppendLine('        </div></section>')
    }
    $yazilar = @($game.ilgiliYazilar)
    if ($yazilar.Count) {
        [void]$sb.AppendLine('        <section class="panel ilgili-panel"><h2>İlgili rehberler</h2>')
        [void]$sb.AppendLine('        <ul class="ilgili-list">')
        foreach ($yazi in $yazilar) {
            [void]$sb.AppendLine('          <li><a href="' + $kok + 'blog/' + (Html ([string]$yazi.slug)) + '/">' + (Html ([string]$yazi.baslik)) + '</a>' +
                $(if ($yazi.ozet) { '<span>' + (Html ([string]$yazi.ozet)) + '</span>' } else { '' }) + '</li>')
        }
        [void]$sb.AppendLine('        </ul></section>')
    }
    if ($game.uyumluluk) {
        [void]$sb.AppendLine('        <section class="panel compat-panel"><h2>Sürüm Uyumluluğu</h2><dl class="info-list">')
        if ($game.uyumluluk.surum) { [void]$sb.AppendLine('<div><dt>Sürüm</dt><dd>' + (Html ([string]$game.uyumluluk.surum)) + '</dd></div>') }
        if ($game.uyumluluk.platform) { [void]$sb.AppendLine('<div><dt>Platform</dt><dd>' + (Html ([string]$game.uyumluluk.platform)) + '</dd></div>') }
        if ($game.uyumluluk.uyari) { [void]$sb.AppendLine('<div><dt>Not</dt><dd>' + (Html ([string]$game.uyumluluk.uyari)) + '</dd></div>') }
        [void]$sb.AppendLine('        </dl></section>')
    }
    if (@($game.istatistikler).Count) {
        [void]$sb.AppendLine('        <div class="stat-grid">')
        foreach ($stat in @($game.istatistikler)) {
            [void]$sb.AppendLine('<div class="stat"><b>' + (Html ([string]$stat.deger)) + '</b><span>' + (Html ([string]$stat.etiket)) + '</span></div>')
        }
        [void]$sb.AppendLine('        </div>')
    }
    [void]$sb.AppendLine('      </div>')

    [void]$sb.AppendLine('      <aside class="detail-aside">')
    [void]$sb.AppendLine('        <section class="panel"><h2>Bilgiler</h2><dl class="info-list">')
    $rows = @(
        @('Geliştirici', $game.gelistirici),
        @('Çıkış', $game.cikis),
        @('Platform', $game.etiket),
        @('Yama sürümü', $(if ($game.surum) { 'v' + $game.surum } else { '' })),
        @('Güncelleme', $game.guncelleme)
    )
    foreach ($row in $rows) {
        if (-not $row[1]) { continue }
        [void]$sb.AppendLine('<div><dt>' + (Html ([string]$row[0])) + '</dt><dd>' + (Html ([string]$row[1])) + '</dd></div>')
    }
    [void]$sb.AppendLine('        </dl></section>')

    $patches = @($game.yamalar)
    if ($patches.Count) {
        [void]$sb.AppendLine('        <div class="indir-yapiskan">')
        [void]$sb.AppendLine('        <div class="dl-list" id="indir">')
        foreach ($patch in $patches) {
            $pAd = Get-PatchAd $game $patch
            [void]$sb.AppendLine('          <div class="download-card">')
            [void]$sb.AppendLine('            <h3>' + (Html $pAd) + '</h3>')
            $metaText = (@([string]$patch.dosya, [string]$patch.boyut, $(if ($game.uyumluluk -and $game.uyumluluk.etiket) { [string]$game.uyumluluk.etiket } else { '' })) | Where-Object { $_ }) -join ' • '
            [void]$sb.AppendLine('            <p class="meta">' + (Html $metaText) + '</p>')
            if ($patch.aciklama) { [void]$sb.AppendLine('            <p>' + (Html ([string]$patch.aciklama)) + '</p>') }
            [void]$sb.AppendLine('            <a class="btn btn-primary" href="' + $kok + (Html (SafeHref ([string]$patch.sayfa) '')) + '" title="' + (Html $pAd) + '">İndir</a>')
            [void]$sb.AppendLine('          </div>')
        }
        [void]$sb.AppendLine('        </div>')
        [void]$sb.AppendLine('        </div>')
    } else {
        [void]$sb.AppendLine('        <section class="panel"><h2>İndirme</h2><p>Bu oyun için henüz indirilebilir bir paket eklenmedi.</p></section>')
    }
    [void]$sb.AppendLine('        <div class="legal-note"><strong>Yasal not</strong> Bu indirmeler oyunun tam sürümünü içermez; yalnızca yama dosyalarını içerir. Oyunu ayrıca satın almanız gerekir.</div>')
    [void]$sb.AppendLine('        <p class="seo-linkler"><a href="' + $kok + 'kurulum.html">Kurulum rehberi</a> · <a href="' + $kok + 'yamalar.html">Tüm yamalar</a></p>')
    [void]$sb.AppendLine('      </aside>')
    [void]$sb.AppendLine('    </div>')
    [void]$sb.AppendLine('  </div>')
    [void]$sb.AppendLine('</main>')
    return $sb.ToString()
}

function Get-GameFaqHtml($game, [string]$kok) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<section class="wrap seo-sss" aria-label="Sık sorulan sorular">')
    [void]$sb.AppendLine('  <h2>' + (Html ([string]$game.ad)) + ' Türkçe yama hakkında sık sorulanlar</h2>')
    [void]$sb.AppendLine('  <div class="sss-liste">')
    $ilk = $true
    foreach ($item in (Get-GameFaq $game)) {
        $acik = if ($ilk) { ' open' } else { '' }
        [void]$sb.AppendLine('    <details class="sss-madde"' + $acik + '>')
        [void]$sb.AppendLine('      <summary>' + (Html $item.soru) + '</summary>')
        [void]$sb.AppendLine('      <p>' + (Html $item.cevap) + '</p>')
        [void]$sb.AppendLine('    </details>')
        $ilk = $false
    }
    [void]$sb.AppendLine('  </div>')
    [void]$sb.AppendLine('  <p class="seo-linkler"><a href="' + $kok + 'kurulum.html">Kurulum rehberi</a> · <a href="' + $kok + 'blog/turkce-yama-virus-mu/">Virüs ve güvenlik</a> · <a href="' + $kok + 'blog/sha256-ile-turkce-yama-dogrulama/">SHA-256 doğrulama</a> · <a href="' + $kok + 'blog/turkce-yama-neden-calismiyor/">Yama çalışmıyorsa</a></p>')
    [void]$sb.AppendLine('</section>')
    return $sb.ToString()
}

function Get-DownloadGraph($game, $patch, [string]$siteUrl) {
    $pAd = Get-PatchAd $game $patch
    $crumbs = New-Object System.Collections.ArrayList
    [void]$crumbs.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 1; 'name' = 'Mağaza'; 'item' = "$siteUrl/" })
    [void]$crumbs.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 2; 'name' = [string]$game.ad; 'item' = "$siteUrl/oyun/$($game.slug)/" })
    [void]$crumbs.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 3; 'name' = $pAd; 'item' = "$siteUrl/indir/$($game.slug)/$($patch.slug)/" })

    $app = [ordered]@{
        '@type'             = 'SoftwareApplication'
        'name'              = "$pAd — $($game.ad) Türkçe Yama"
        'url'               = "$siteUrl/indir/$($game.slug)/$($patch.slug)/"
        'applicationCategory' = 'GameApplication'
        'operatingSystem'   = 'Windows'
        'inLanguage'        = 'tr'
        'softwareVersion'   = [string]$game.surum
        'offers'            = [ordered]@{ '@type' = 'Offer'; 'price' = '0'; 'priceCurrency' = 'TRY'; 'availability' = 'https://schema.org/InStock' }
    }
    if ($patch.aciklama) { $app['description'] = [string]$patch.aciklama }
    if ($patch.bayt) { $app['fileSize'] = [string]$patch.bayt }
    if ($game.gelistirici) { $app['publisher'] = [ordered]@{ '@type' = 'Organization'; 'name' = [string]$game.gelistirici } }

    return @(
        $app,
        [ordered]@{ '@type' = 'BreadcrumbList'; 'itemListElement' = @($crumbs) }
    )
}

function Get-BlogIndexGraph($posts, [string]$siteUrl) {
    $items = New-Object System.Collections.ArrayList
    $position = 1
    foreach ($post in $posts) {
        [void]$items.Add([ordered]@{
            '@type'    = 'ListItem'
            'position' = $position
            'url'      = "$siteUrl/blog/$($post.slug)/"
            'name'     = [string]$post.baslik
        })
        $position++
    }
    $crumbs = @(
        [ordered]@{ '@type' = 'ListItem'; 'position' = 1; 'name' = 'Mağaza'; 'item' = "$siteUrl/" },
        [ordered]@{ '@type' = 'ListItem'; 'position' = 2; 'name' = 'Blog'; 'item' = "$siteUrl/blog/" }
    )
    return @(
        [ordered]@{
            '@type'           = 'Blog'
            'name'            = 'Yamalık Blog'
            'url'             = "$siteUrl/blog/"
            'inLanguage'      = 'tr'
            'description'     = 'Türkçe yama sürüm notları, kurulum rehberleri ve oyun çeviri yazıları.'
            'blogPost'        = @($items | ForEach-Object { [ordered]@{ '@type' = 'BlogPosting'; 'url' = $_.url; 'headline' = $_.name } })
        },
        [ordered]@{ '@type' = 'BreadcrumbList'; 'itemListElement' = $crumbs }
    )
}

function Get-DownloadStatic($game, $patch, [string]$kok) {
    $slug = Html ([string]$game.slug)
    $sb = New-Object System.Text.StringBuilder

    # Hero chips
    if ($game.uyumluluk -and $game.uyumluluk.etiket) { [void]$sb.AppendLine('<span class="dl-chip">' + (Html ([string]$game.uyumluluk.etiket)) + '</span>') }
    [void]$sb.AppendLine('<span class="dl-chip">' + (Html ([string]$patch.boyut)) + '</span>')
    [void]$sb.AppendLine('<span class="dl-chip">' + (Html ([string]$patch.dosya)) + '</span>')
    if ($patch.dogrulama -eq 'ok') { [void]$sb.AppendLine('<span class="dl-chip">✓ Doğrulandı</span>') }

    # Steps
    $steps = New-Object System.Text.StringBuilder
    foreach ($step in @($game.kurulum)) {
        [void]$steps.AppendLine('<li>' + (Convert-Inline ([string]$step) $kok) + '</li>')
    }

    # Notes
    $notes = New-Object System.Text.StringBuilder
    foreach ($note in @($game.notlar)) {
        [void]$notes.AppendLine('<li>' + (Convert-Inline ([string]$note) $kok) + '</li>')
    }

    # File facts
    $facts = New-Object System.Text.StringBuilder
    $factRows = @(
        @('Dosya', $patch.dosya),
        @('Boyut', $patch.boyut),
        @('Sürüm', $(if ($game.surum) { 'v' + $game.surum } else { '' })),
        @('Tür', ([string]$patch.uzanti).ToUpper()),
        @('Kaynak', $(if ($patch.harici) { 'GitHub Releases' } else { 'Yerel sunucu' })),
        @('Doğrulama', $(if ($patch.dogrulama -eq 'ok') { $patch.dogrulamaT } else { '' }))
    )
    foreach ($row in $factRows) {
        if (-not $row[1]) { continue }
        [void]$facts.AppendLine('<div><dt>' + (Html ([string]$row[0])) + '</dt><dd>' + (Html ([string]$row[1])) + '</dd></div>')
    }

    # Compatibility
    $compat = ''
    if ($game.uyumluluk) {
        $cs = New-Object System.Text.StringBuilder
        [void]$cs.AppendLine('<section class="panel compat-panel"><h2>Sürüm Uyumluluğu</h2><dl class="info-list">')
        if ($game.uyumluluk.surum) { [void]$cs.AppendLine('<div><dt>Desteklenen oyun sürümü</dt><dd>' + (Html ([string]$game.uyumluluk.surum)) + '</dd></div>') }
        if ($game.uyumluluk.platform) { [void]$cs.AppendLine('<div><dt>Test edilen platform</dt><dd>' + (Html ([string]$game.uyumluluk.platform)) + '</dd></div>') }
        [void]$cs.AppendLine('</dl>')
        if ($game.uyumluluk.uyari) { [void]$cs.AppendLine('<p class="compat-uyari">' + (Html ([string]$game.uyumluluk.uyari)) + '</p>') }
        [void]$cs.AppendLine('</section>')
        $compat = $cs.ToString()
    }

    return [pscustomobject]@{
        Hero   = $sb.ToString()
        Steps  = $steps.ToString()
        Notes  = $notes.ToString()
        Facts  = $facts.ToString()
        Compat = $compat
    }
}

function Get-CeviriDurumu($game) {
    $d = $game.destek
    if (-not $d) { return '' }
    $fan = $false
    if ($null -ne $d.fanYama) { $fan = [bool]$d.fanYama }
    elseif (@($game.yamalar).Count -gt 0) { $fan = $true }
    if (-not $fan) { return '' }
    $parts = @()
    if ($d.fanArayuz -ne $null -and [bool]$d.fanArayuz) { $parts += 'arayüz' }
    if ($d.fanAltyazi -ne $null -and [bool]$d.fanAltyazi) { $parts += 'altyazı' }
    if ($d.fanDublaj -ne $null -and [bool]$d.fanDublaj) { $parts += 'dublaj' }
    if (-not $parts.Count) { return 'Türkçe yama' }
    return 'Türkçe ' + ($parts -join ' + ')
}

function Get-GameCardHtml($game, [string]$kok) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<article class="game-card">')
    [void]$sb.AppendLine('  <a class="card-cover" href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">')
    if ($game.kapak) {
        [void]$sb.AppendLine('    ' + (Get-ImgHtml ([string]$game.kapak) '' 'card-bg' $kok 'aria-hidden="true" loading="lazy"'))
        [void]$sb.AppendLine('    ' + (Get-ImgHtml ([string]$game.kapak) ($game.ad + ' kapak görseli') 'card-art' $kok 'loading="lazy"'))
    }
    if ($game.etiket) {
        [void]$sb.AppendLine('    <span class="card-badge">' + (Html ([string]$game.etiket)) + '</span>')
    }
    [void]$sb.AppendLine('  </a>')
    [void]$sb.AppendLine('  <div class="card-body">')
    [void]$sb.AppendLine('    <h3 class="card-title"><a href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">' + (Html ([string]$game.ad)) + '</a></h3>')
    $durum = Get-CeviriDurumu $game
    if ($durum) { [void]$sb.AppendLine('    <p class="card-status">' + (Html $durum) + '</p>') }
    $patchCount = @($game.yamalar).Count
    $meta = New-Object System.Text.StringBuilder
    if ($game.yeniEtiket) { [void]$meta.Append('<span class="yeni-etiket">' + (Html ([string]$game.yeniEtiket)) + '</span>') }
    $tagLimit = if ($patchCount -gt 1) { 2 } else { 3 }
    foreach ($tur in @($game.turler | Select-Object -First $tagLimit)) {
        if ($tur) { [void]$meta.Append('<span class="tag">' + (Html ([string]$tur)) + '</span>') }
    }
    if ($patchCount -gt 1) { [void]$meta.Append('<span class="tag">' + $patchCount + ' paket</span>') }
    if ($meta.Length) { [void]$sb.AppendLine('    <div class="card-meta">' + $meta.ToString() + '</div>') }
    if ($game.kisa) {
        [void]$sb.AppendLine('    <p class="card-desc">' + (Html ([string]$game.kisa)) + '</p>')
    }
    [void]$sb.AppendLine('    <div class="card-foot">')
    [void]$sb.AppendLine('      <a class="btn btn-ghost btn-sm" href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">Detay</a>')
    if ($patchCount) {
        $first = @($game.yamalar)[0]
        $pAd = Get-PatchAd $game $first
        if ($patchCount -gt 1) {
            $href = $kok + 'oyun/' + (Html ([string]$game.slug)) + '/#indir'
            $title = $patchCount.ToString() + ' paket: ' + $pAd
        } else {
            $href = $kok + (Html (SafeHref ([string]$first.sayfa) ''))
            $title = $pAd
        }
        [void]$sb.AppendLine('      <a class="btn btn-primary btn-sm" href="' + $href + '" title="' + (Html $title) + '">İndir</a>')
    }
    [void]$sb.AppendLine('    </div>')
    [void]$sb.AppendLine('  </div>')
    [void]$sb.AppendLine('</article>')
    return $sb.ToString()
}

function Get-PatchGroupsHtml($games, [string]$kok) {
    $sb = New-Object System.Text.StringBuilder
    foreach ($game in $games) {
        $patches = @($game.yamalar)
        if (-not $patches.Count) { continue }
        [void]$sb.AppendLine('<section class="patch-group">')
        [void]$sb.AppendLine('  <div class="patch-group-head">')
        if ($game.kapak) {
            [void]$sb.AppendLine('    ' + (Get-ImgHtml ([string]$game.kapak) ($game.ad + ' kapak görseli') '' $kok 'loading="lazy"'))
        }
        [void]$sb.AppendLine('    <div>')
        $etiketHtml = ''
        if ($game.yeniEtiket) { $etiketHtml = ' <span class="yeni-etiket">' + (Html ([string]$game.yeniEtiket)) + '</span>' }
        [void]$sb.AppendLine('      <h2><a href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">' + (Html ([string]$game.ad)) + '</a>' + $etiketHtml + '</h2>')
        $version = if ($game.surum) { ' • v' + $game.surum } else { '' }
        [void]$sb.AppendLine('      <p>' + $patches.Count + ' indirme paketi • ' + (Html ([string]$game.etiket)) + (Html $version) + '</p>')
        [void]$sb.AppendLine('    </div>')
        [void]$sb.AppendLine('    <a class="btn btn-ghost btn-sm to-detail" href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">Oyun sayfası</a>')
        [void]$sb.AppendLine('  </div>')
        foreach ($patch in $patches) {
            $pAd = Get-PatchAd $game $patch
            [void]$sb.AppendLine('  <div class="patch-row">')
            [void]$sb.AppendLine('    <div>')
            [void]$sb.AppendLine('      <h3 class="patch-name"><span class="ext">' + (Html ([string]$patch.uzanti)) + '</span>' + (Html $pAd) + '</h3>')
            if ($patch.dosya) {
                $fileLine = [string]$patch.dosya
                if ($game.uyumluluk -and $game.uyumluluk.etiket) { $fileLine = $fileLine + ' • ' + [string]$game.uyumluluk.etiket }
                [void]$sb.AppendLine('      <p class="patch-file">' + (Html $fileLine) + '</p>')
            }
            if ($patch.aciklama) { [void]$sb.AppendLine('      <p class="patch-desc">' + (Html ([string]$patch.aciklama)) + '</p>') }
            [void]$sb.AppendLine('    </div>')
            [void]$sb.AppendLine('    <div class="patch-action">')
            [void]$sb.AppendLine('      <span class="patch-size">' + (Html ([string]$patch.boyut)) + '</span>')
            [void]$sb.AppendLine('      <a class="btn btn-primary btn-sm" href="' + $kok + (Html (SafeHref ([string]$patch.sayfa) '')) + '" aria-label="İndir: ' + (Html $pAd) + '">İndir</a>')
            [void]$sb.AppendLine('    </div>')
            [void]$sb.AppendLine('  </div>')
        }
        [void]$sb.AppendLine('</section>')
    }
    return $sb.ToString()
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
        @{ k = 'rehber';   t = 'Rehber';   h = 'destek.html' },
        @{ k = 'blog';     t = 'Blog';     h = 'blog/' }
    )
    $nav = New-Object System.Text.StringBuilder
    foreach ($item in $items) {
        $cur = ''
        $rehberSayfasi = ($item.k -eq 'rehber') -and (@('destek', 'kurulum') -contains $current)
        if ($item.k -eq $current -or $rehberSayfasi) { $cur = ' aria-current="page"' }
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
    <span><a href="$($kok)kurulum.html">Kurulum</a> • <a href="$($kok)destek.html">Rehber</a> • <a href="$($kok)hakkinda.html">Bilgi</a> • Gayriresmî hayran çalışması</span>
  </div>
</footer>
"@
}

function Get-Tokens([string]$kok, [string]$page, [string]$title, [string]$desc, [string]$canonical, [string]$ogimage, [string]$jsonld, [string]$bodyAttr) {
    if (-not $ogimage) {
        $ogimage = "<meta property=""og:image"" content=""$siteUrl/varliklar/og-gorsel.png"">" + "`n" +
                   "<meta property=""og:image:width"" content=""1200"">" + "`n" +
                   "<meta property=""og:image:height"" content=""630"">"
    }
    $ogUrl = "$siteUrl/varliklar/og-gorsel.png"
    if ($ogimage -match 'content="([^"]+)"') { $ogUrl = $Matches[1] }
    return @{
        KOK       = $kok
        PAGE      = $page
        TITLE     = $title
        DESC      = $desc
        CANONICAL = $canonical
        OGIMAGE   = $ogimage
        OGCARD    = "<meta name=""twitter:card"" content=""summary_large_image"">" + "`n" +
                    "<meta name=""twitter:image"" content=""$ogUrl"">"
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

function Get-JsonLd([string]$name, [string]$desc, [string]$url, [string]$image, [object]$extraGraph) {
    $obj = [ordered]@{
        '@context'    = 'https://schema.org'
        '@type'       = 'WebPage'
        'name'        = $name
        'description' = $desc
        'url'         = $url
        'inLanguage'  = 'tr'
    }
    if ($image) { $obj['primaryImageOfPage'] = $image }
    $graph = New-Object System.Collections.ArrayList
    [void]$graph.Add($obj)
    if ($extraGraph) {
        foreach ($node in @($extraGraph)) { if ($node) { [void]$graph.Add($node) } }
    }
    $payload = if ($graph.Count -gt 1) {
        [ordered]@{ '@context' = 'https://schema.org'; '@graph' = @($graph) }
    } else { $obj }
    $json = ($payload | ConvertTo-Json -Compress -Depth 12) -replace '</', '<\/'
    return "<script type=""application/ld+json"">$json</script>"
}

function Get-GameGraph($game, [string]$siteUrl) {
    $node = [ordered]@{
        '@type'   = 'VideoGame'
        'name'    = [string]$game.ad
        'url'     = "$siteUrl/oyun/$($game.slug)/"
        'inLanguage' = 'tr'
    }
    if ($game.kisa) { $node['description'] = [string]$game.kisa }
    if ($game.gelistirici) { $node['author'] = [ordered]@{ '@type' = 'Organization'; 'name' = [string]$game.gelistirici } }
    if ($game.cikis) { $node['datePublished'] = [string]$game.cikis }
    if ($game.turler -and @($game.turler).Count) { $node['genre'] = @($game.turler) }
    if ($game.etiket) { $node['gamePlatform'] = [string]$game.etiket }
    if ($game.kapak) { $node['image'] = "$siteUrl/$($game.kapak)" }
    if ($game.surum) { $node['version'] = [string]$game.surum }

    $crumbItems = New-Object System.Collections.ArrayList
    [void]$crumbItems.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 1; 'name' = 'Mağaza'; 'item' = "$siteUrl/" })
    [void]$crumbItems.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 2; 'name' = [string]$game.ad; 'item' = "$siteUrl/oyun/$($game.slug)/" })
    $crumb = [ordered]@{
        '@type'           = 'BreadcrumbList'
        'itemListElement' = @($crumbItems)
    }
    return @($node, $crumb)
}

function Get-PostGraph($post, [string]$siteUrl) {
    $node = [ordered]@{
        '@type'         = 'BlogPosting'
        'headline'      = [string]$post.baslik
        'url'           = "$siteUrl/blog/$($post.slug)/"
        'inLanguage'    = 'tr'
        'datePublished' = [string]$post.tarih
        'dateModified'  = [string]$post.tarih
        'mainEntityOfPage' = [ordered]@{ '@type' = 'WebPage'; '@id' = "$siteUrl/blog/$($post.slug)/" }
        'author'        = [ordered]@{ '@type' = 'Organization'; 'name' = 'Yamalık' }
        'publisher'     = [ordered]@{ '@type' = 'Organization'; 'name' = 'Yamalık'; 'url' = "$siteUrl/" }
    }
    if ($post.ozet) { $node['description'] = [string]$post.ozet }
    if ($post.kapak) { $node['image'] = "$siteUrl/$($post.kapak)" }
    if ($post.etiketler -and @($post.etiketler).Count) { $node['keywords'] = (@($post.etiketler) -join ', ') }

    $crumbItems = New-Object System.Collections.ArrayList
    [void]$crumbItems.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 1; 'name' = 'Mağaza'; 'item' = "$siteUrl/" })
    [void]$crumbItems.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 2; 'name' = 'Blog'; 'item' = "$siteUrl/blog/" })
    [void]$crumbItems.Add([ordered]@{ '@type' = 'ListItem'; 'position' = 3; 'name' = [string]$post.baslik; 'item' = "$siteUrl/blog/$($post.slug)/" })
    $crumb = [ordered]@{
        '@type'           = 'BreadcrumbList'
        'itemListElement' = @($crumbItems)
    }
    return @($node, $crumb)
}

# ---------------------------------------------------------------------------
# Yama paketi manifestleri (kurulum yardimcisi icin)
# ---------------------------------------------------------------------------
Add-Type -AssemblyName System.IO.Compression.FileSystem | Out-Null

function Get-StreamSha256($akis) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bayt = $sha.ComputeHash($akis)
        $sb = New-Object System.Text.StringBuilder
        foreach ($b in $bayt) { [void]$sb.Append($b.ToString('x2')) }
        return $sb.ToString()
    } finally {
        $sha.Dispose()
    }
}

function Get-ArsivManifestMetni([string]$zipYolu) {
    $arsiv = [System.IO.Compression.ZipFile]::OpenRead($zipYolu)
    try {
        foreach ($girdi in $arsiv.Entries) {
            if ($girdi.FullName -ieq 'manifest.json') {
                $okuyucu = New-Object System.IO.StreamReader($girdi.Open(), [System.Text.Encoding]::UTF8)
                try { return $okuyucu.ReadToEnd() } finally { $okuyucu.Dispose() }
            }
        }
    } finally {
        $arsiv.Dispose()
    }
    return $null
}

function Write-ArsivManifest([string]$zipYolu, [string]$json) {
    $gecici = "$zipYolu.yeni"
    if (Test-Path $gecici) { Remove-Item $gecici -Force }
    $kaynak = [System.IO.Compression.ZipFile]::OpenRead($zipYolu)
    try {
        $hedef = [System.IO.Compression.ZipFile]::Open($gecici, [System.IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($girdi in $kaynak.Entries) {
                if ($girdi.FullName -ieq 'manifest.json') { continue }
                $yeni = $hedef.CreateEntry($girdi.FullName, [System.IO.Compression.CompressionLevel]::Optimal)
                $yeni.LastWriteTime = $girdi.LastWriteTime
                $giris = $girdi.Open()
                $cikis = $yeni.Open()
                try { $giris.CopyTo($cikis) } finally { $cikis.Dispose(); $giris.Dispose() }
            }
            $m = $hedef.CreateEntry('manifest.json', [System.IO.Compression.CompressionLevel]::Optimal)
            $yazici = New-Object System.IO.StreamWriter($m.Open(), (New-Object System.Text.UTF8Encoding($false)))
            try { $yazici.Write($json) } finally { $yazici.Dispose() }
        } finally {
            $hedef.Dispose()
        }
    } finally {
        $kaynak.Dispose()
    }
    Move-Item -LiteralPath $gecici -Destination $zipYolu -Force
}

function Sync-YamaManifestleri([string]$oyunlarDir, [string]$indirlerDir) {
    if (-not (Test-Path $indirlerDir)) { return }
    foreach ($dir in (Get-ChildItem $oyunlarDir -Directory | Sort-Object Name)) {
        $metaPath = Join-Path $dir.FullName 'oyun.json'
        if (-not (Test-Path $metaPath)) { continue }
        try { $meta = Get-Content -Raw -Encoding UTF8 $metaPath | ConvertFrom-Json } catch { continue }
        if (-not $meta.yamaKurulum) { continue }

        foreach ($ozellik in $meta.yamaKurulum.PSObject.Properties) {
            $dosyaAdi = $ozellik.Name
            $ayar = $ozellik.Value
            $zipYolu = Join-Path $indirlerDir $dosyaAdi
            if (-not (Test-Path $zipYolu)) { continue }

            $hedefKok = ([string]$ayar.hedef).Replace('\', '/').Trim('/')
            $kaynakKok = ([string]$ayar.kaynak).Replace('\', '/').Trim('/')
            $kaynakOn = if ($kaynakKok) { $kaynakKok + '/' } else { '' }
            $haric = @()
            if ($ayar.haric) { $haric = @($ayar.haric) }

            $dosyalar = New-Object System.Collections.ArrayList
            $arsiv = [System.IO.Compression.ZipFile]::OpenRead($zipYolu)
            try {
                foreach ($girdi in $arsiv.Entries) {
                    if ($girdi.FullName.EndsWith('/')) { continue }
                    $ad = $girdi.FullName.Replace('\', '/')
                    if ($ad -ieq 'manifest.json') { continue }
                    if ($haric -contains $ad) { continue }

                    $ic = $ad
                    if ($kaynakOn) {
                        if (-not $ad.StartsWith($kaynakOn, [System.StringComparison]::OrdinalIgnoreCase)) { continue }
                        $ic = $ad.Substring($kaynakOn.Length)
                    }
                    $hedef = if ($hedefKok) { "$hedefKok/$ic" } else { $ic }

                    $akis = $girdi.Open()
                    try { $ozet = Get-StreamSha256 $akis } finally { $akis.Dispose() }

                    [void]$dosyalar.Add([ordered]@{
                        path   = $hedef
                        inZip  = $ad
                        sha256 = $ozet
                        size   = [long]$girdi.Length
                    })
                }
            } finally {
                $arsiv.Dispose()
            }

            if ($dosyalar.Count -eq 0) {
                Write-Host "MANIFEST SKIP $dosyaAdi : kurulacak dosya yok"
                continue
            }

            $yamaAdi = $dosyaAdi
            if ($meta.yamaAdlari -and $meta.yamaAdlari.PSObject.Properties[$dosyaAdi]) {
                $yamaAdi = [string]$meta.yamaAdlari.($dosyaAdi)
            }

            $manifest = [ordered]@{
                manifestVersion = 1
                id              = "$($dir.Name)-$(Get-PatchSlug $dosyaAdi)"
                gameId          = $dir.Name
                game            = [string]$meta.ad
                name            = $yamaAdi
                version         = [string]$meta.surum
                target          = $hedefKok
                steamAppId      = $ayar.steamAppId
                files           = @($dosyalar | Sort-Object { $_.path })
            }
            $json = $manifest | ConvertTo-Json -Depth 10

            $mevcut = Get-ArsivManifestMetni $zipYolu
            if ($mevcut -and $mevcut.Trim() -eq $json.Trim()) {
                Write-Host "MANIFEST OK $dosyaAdi"
                continue
            }

            Write-ArsivManifest $zipYolu $json
            $yeniBoyut = (Get-Item -LiteralPath $zipYolu).Length
            Write-Host "MANIFEST YAZILDI $dosyaAdi ($($dosyalar.Count) dosya, $yeniBoyut bayt)"
        }
    }
}

Sync-YamaManifestleri $gamesDir (Join-Path $root 'indirler')

# ---------------------------------------------------------------------------
# Pass 1: games
# ---------------------------------------------------------------------------
$games = New-Object System.Collections.ArrayList
$search = New-Object System.Collections.ArrayList
$verifyDate = (Get-Date).ToString('yyyy-MM-dd')
Load-GorselMeta $root

# Önceki üretimdeki güncelleme tarihleri (varsa) korunur.
$script:oncekiGuncelleme = @{}
$oncekiYol = Join-Path $dataDir 'oyunlar.json'
if (Test-Path $oncekiYol) {
    try {
        $eskiVeri = Get-Content -Raw -Encoding UTF8 $oncekiYol | ConvertFrom-Json
        foreach ($eg in @($eskiVeri.oyunlar)) {
            if ($eg.slug -and $eg.guncelleme) {
                $script:oncekiGuncelleme[[string]$eg.slug] = ([string]$eg.guncelleme).Substring(0, 10)
            }
        }
    } catch { }
}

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
        $galeriDosyalar = @(Get-ChildItem $galleryDir -File | Where-Object { $imageExt -contains $_.Extension.ToLower() } | Sort-Object Name)
        foreach ($img in $galeriDosyalar) {
            # Aynı adlı JPEG'in yanındaki .webp yalnızca <picture> yedeğidir; ayrı görsel sayılmaz.
            if ($img.Extension.ToLower() -eq '.webp') {
                $kardes = Join-Path $galleryDir ($img.BaseName + '.jpg')
                if (Test-Path $kardes) { continue }
                $kardes = Join-Path $galleryDir ($img.BaseName + '.jpeg')
                if (Test-Path $kardes) { continue }
            }
            [void]$gallery.Add("oyunlar/$slug/galeri/$($img.Name)")
        }
    }

    $patches = New-Object System.Collections.ArrayList
    $patchDir = Join-Path $dir.FullName 'yamalar'
    # Güncelleme tarihi içerik dosyalarından türetilir; üretilen .webp
    # yedekleri tarihi ileri çekmemeli.
    $lastWrite = (Get-Item $metaPath).LastWriteTime
    $icerik = @(Get-ChildItem $dir.FullName -File |
        Where-Object { $_.Extension.ToLower() -ne '.webp' })
    if (Test-Path $galleryDir) {
        $icerik += @(Get-ChildItem $galleryDir -File | Where-Object { $_.Extension.ToLower() -ne '.webp' })
    }
    foreach ($f in $icerik) {
        if ($f.LastWriteTime -gt $lastWrite) { $lastWrite = $f.LastWriteTime }
    }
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

            # Aynı alan adından sunulan kopya varsa onu kullan: tarayıcı indirdiği
            # dosyayı okuyabildiği için "son indirileni doğrula" ek istek yapmadan çalışır.
            $yerelKopya = Join-Path $root "indirler/$($file.Name)"
            $yerelVar = Test-Path -LiteralPath $yerelKopya
            # Yerel kopya varsa sayfa o kopyayi sunar; gosterilen hash ve boyut
            # da sunulan dosyayla birebir ayni olmali.
            if ($yerelVar) {
                $sha = (Get-FileHash -LiteralPath $yerelKopya -Algorithm SHA256).Hash.ToLowerInvariant()
            }
            $bayt = if ($yerelVar) { [long](Get-Item -LiteralPath $yerelKopya).Length } else { [long]$file.Length }
            $pathValue = if ($yerelVar) { "indirler/$($file.Name)" } elseif ($url) { $url } else { "oyunlar/$slug/yamalar/$($file.Name)" }
            $patchSlug = Get-PatchSlug $file.Name

            [void]$patches.Add([pscustomobject]@{
                ad          = $display
                slug        = $patchSlug
                dosya       = $file.Name
                yol         = $pathValue
                boyut       = (Get-InvariantSize $bayt)
                bayt        = $bayt
                uzanti      = $file.Extension.TrimStart('.').ToLower()
                aciklama    = $desc
                tarih       = $file.LastWriteTime.ToString('yyyy-MM-dd')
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

    $gDate = $lastWrite.ToString('yyyy-MM-dd')
    # Var olan bir oyunun tarihi, yalnızca indirme paketleri gerçekten
    # yenilendiyse ilerler; görsel/meta düzenlemeleri sıralamayı bozmasın.
    $onceki = $script:oncekiGuncelleme[$slug]
    if ($onceki) {
        $paketYeni = $false
        if (Test-Path $patchDir) {
            foreach ($pf in (Get-ChildItem $patchDir -File | Where-Object { $hiddenPatches -notcontains $_.Name })) {
                if ($pf.LastWriteTime.ToString('yyyy-MM-dd') -gt $onceki) { $paketYeni = $true }
            }
        }
        if (-not $paketYeni) { $gDate = $onceki }
    }
    $guncellemeTarihi = $gDate

    # Tek etiket: son 7 günde güncelleme varsa "YENİ GÜNCELLEME",
    # yama yeni yayımlandıysa "YENİ". İkisi birlikte gösterilmez.
    $enYeniYamaTarihi = [string]($patches | ForEach-Object { [string]$_.tarih } |
        Where-Object { $_ } | Sort-Object -Descending | Select-Object -First 1)
    $yeniEtiket = ''
    $bugun = (Get-Date).Date
    $gDateObj = $null
    try { $gDateObj = [datetime]::ParseExact($guncellemeTarihi, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } catch { }
    $yDateObj = $null
    if ($enYeniYamaTarihi) {
        try { $yDateObj = [datetime]::ParseExact([string]$enYeniYamaTarihi, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } catch { }
    }
    if ($gDateObj -and (($bugun - $gDateObj.Date).Days -le 7)) {
        if ($yDateObj -and $yDateObj.Date -eq $gDateObj.Date) { $yeniEtiket = 'YENİ' }
        else { $yeniEtiket = 'YENİ GÜNCELLEME' }
    } elseif ($yDateObj -and (($bugun - $yDateObj.Date).Days -le 7)) {
        $yeniEtiket = 'YENİ'
    }

    $game = [pscustomobject]@{
        slug          = $slug
        ad            = [string]$meta.ad
        etiket        = if ($meta.etiket) { [string]$meta.etiket } else { 'PC' }
        platformlar   = @($meta.platformlar)
        destek        = $meta.destek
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
        dilAyari      = if ($meta.dilAyari -ne $null) { [bool]$meta.dilAyari } else { $true }
        uyumluluk     = $meta.uyumluluk
        degisiklikler = @($meta.degisiklikler)
        yamalar       = @($patches)
        guncelleme    = $guncellemeTarihi
        yeniEtiket    = $yeniEtiket
        yayin         = $enYeniYamaTarihi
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
        tur   = 'oyun'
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

# Her oyuna ilgili rehber yazılarını iliştir; hem statik HTML hem site.js
# aynı listeyi kullanır.
foreach ($g in $games) {
    $ilgili = @(Get-IlgiliYazilar $g $posts | ForEach-Object {
        [pscustomobject]@{
            slug   = [string]$_.slug
            baslik = [string]$_.baslik
            ozet   = [string]$_.ozet
        }
    })
    $g | Add-Member -NotePropertyName ilgiliYazilar -NotePropertyValue $ilgili -Force
}

# ---------------------------------------------------------------------------
# Pass 3: destek SSS + blog kayıtlarını arama dizinine ekle
# ---------------------------------------------------------------------------
$destekPath = Join-Path $dataDir 'destek.json'
$destekData = $null
$destekSorular = @()
if (Test-Path $destekPath) {
    try {
        $destekData = Get-Content -Raw -Encoding UTF8 $destekPath | ConvertFrom-Json
        $destekSorular = @($destekData.sorular)
    } catch {
        Write-Host "SKIP destek.json : okunamadi"
    }
}

$destekKategoriAd = @{}
if ($destekData) {
    foreach ($kategori in @($destekData.kategoriler)) {
        if ($kategori.id) { $destekKategoriAd[[string]$kategori.id] = [string]$kategori.ad }
    }
}

foreach ($post in $posts) {
    $postText = @(
        $post.baslik,
        $post.ozet,
        ($post.etiketler -join ' '),
        (@($post.icerik) -join ' ')
    ) -join ' '
    [void]$search.Add([pscustomobject]@{
        slug  = 'blog/' + $post.slug
        tur   = 'blog'
        ad    = $post.baslik
        kisa  = $post.ozet
        kapak = $post.kapak
        metin = $postText
        href  = 'blog/' + $post.slug + '/'
    })
}

foreach ($soru in $destekSorular) {
    $kategoriAd = ''
    if ($soru.kategori -and $destekKategoriAd.ContainsKey([string]$soru.kategori)) {
        $kategoriAd = $destekKategoriAd[[string]$soru.kategori]
    }
    $soruText = @($soru.soru, $soru.cevap, $kategoriAd) -join ' '
    [void]$search.Add([pscustomobject]@{
        slug  = 'destek/' + $soru.id
        tur   = 'destek'
        ad    = $soru.soru
        kisa  = $kategoriAd
        kapak = ''
        metin = $soruText
        href  = 'destek.html#soru-' + $soru.id
    })
}

# Rehber sayfasındaki konu başlıkları da aranabilir olsun: başlık, içerik,
# muhtemel aramalar ve konuya bağlı soruların tamamı dizine girer.
if ($destekData) {
    foreach ($konu in @($destekData.konular)) {
        $kid = [string]$konu.id
        if ($kid -notmatch '^[a-z0-9-]+$') { continue }
        $bagliSorular = @($destekSorular | Where-Object { @($konu.sorular) -contains [string]$_.id })
        $konuText = @(
            [string]$konu.baslik,
            (Remove-Markdown ([string]$konu.icerik)),
            (@($konu.muhtemelSorular) -join ' '),
            (($bagliSorular | ForEach-Object { "$($_.soru) $(Remove-Markdown ([string]$_.cevap))" }) -join ' ')
        ) -join ' '
        [void]$search.Add([pscustomobject]@{
            slug  = 'destek/konu-' + $kid
            tur   = 'destek'
            ad    = [string]$konu.baslik
            kisa  = 'Konu'
            kapak = ''
            metin = $konuText
            href  = 'destek.html#konu-' + $kid
        })
    }
}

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
# Static SEO: oyun kartları ve yama listesi (JavaScript çalışmadan da görünür)
# ---------------------------------------------------------------------------
$gamesWithPatches = @($games | Where-Object { @($_.yamalar).Count -gt 0 })
$cardHtml = (($games | ForEach-Object { Get-GameCardHtml $_ '' }) -join "`n")
$groupHtml = Get-PatchGroupsHtml $gamesWithPatches ''

$indexPath = Join-Path $root 'index.html'
$indexHtml = [IO.File]::ReadAllText($indexPath, [Text.Encoding]::UTF8)
$indexHtml = [regex]::Replace($indexHtml, '(?s)<!--KARTLAR-START-->.*?<!--KARTLAR-END-->', "<!--KARTLAR-START-->`n" + $cardHtml + "`n<!--KARTLAR-END-->")
$indexHtml = [regex]::Replace($indexHtml, '(<span class="pill" id="pill-games">)[^<]*(</span>)', ('${1}' + $games.Count + ' oyun${2}'))
$indexHtml = [regex]::Replace($indexHtml, '(<span class="pill" id="pill-patches">)[^<]*(</span>)', ('${1}' + @($games | ForEach-Object { @($_.yamalar).Count } | Measure-Object -Sum).Sum + ' indirme paketi${2}'))

# "Öne çıkan" her gün sırayla değişsin; tek bir oyun (ör. SCP) hep üstte kalmasın.
if ($gamesWithPatches.Count) {
    $seciliOyun = @($gamesWithPatches)[(Get-Date).DayOfYear % $gamesWithPatches.Count]
    $oneCikanHtml = 'Öne çıkan: <a href="oyun/' + (Html ([string]$seciliOyun.slug)) + '/">' + (Html ([string]$seciliOyun.ad)) + '</a>'
    $indexHtml = [regex]::Replace($indexHtml, '(<p class="feature-now" id="feature-now">).*?(</p>)', ('${1}' + $oneCikanHtml + '${2}'))
    # site.js de aynı oyunu öne çıkarsın: seçimi HTML'den okur.
    $indexHtml = [regex]::Replace($indexHtml, '(<section class="feature" id="feature"[^>]*data-one-cikan=")[^"]*(")', ('${1}' + (Html ([string]$seciliOyun.slug)) + '${2}'))
}

# Oyun adları tek kaynaktan: açıklama metinleri ve SSS yanıtları buradan üretilir.
$gameNames = @($games | ForEach-Object { [string]$_.ad } | Where-Object { $_ })
if ($gameNames.Count -eq 0) { $gameList = 'oyunlar' }
elseif ($gameNames.Count -eq 1) { $gameList = $gameNames[0] }
else { $gameList = (($gameNames[0..($gameNames.Count - 2)] -join ', ') + ' ve ' + $gameNames[-1]) }
$indexDesc = 'Yamalık, ' + $gameList + ' için ücretsiz Türkçe yamalar sunar. Kurulum rehberi, SHA-256 doğrulama ve sürüm notları.'
$indexHtml = [regex]::Replace($indexHtml, '(<meta name="description" content=")[^"]*(">)', ('${1}' + $indexDesc + '${2}'))
$indexHtml = [regex]::Replace($indexHtml, '(<meta property="og:description" content=")[^"]*(">)', ('${1}' + $indexDesc + '${2}'))
$faqAnswer = 'Şu anda ' + $gameList + ' için çalışmalar bulunuyor.'
$indexHtml = [regex]::Replace($indexHtml, '("name":"Hangi oyunlar için Türkçe yama var\?","acceptedAnswer":\{"@type":"Answer","text":")[^"]*(")', ('${1}' + $faqAnswer + '${2}'))
$indexHtml = [regex]::Replace($indexHtml, '(<p>Şu anda )[^<]*( için çalışmalar bulunuyor\.)', ('${1}' + $gameList + '${2}'))
Write-Utf8NoBom $indexPath $indexHtml

$yamalarPath = Join-Path $root 'yamalar.html'
$yamalarHtml = [IO.File]::ReadAllText($yamalarPath, [Text.Encoding]::UTF8)
$yamalarHtml = [regex]::Replace($yamalarHtml, '(?s)<!--YAMALAR-START-->.*?<!--YAMALAR-END-->', "<!--YAMALAR-START-->`n" + $groupHtml + "`n<!--YAMALAR-END-->")
$yamalarHtml = [regex]::Replace($yamalarHtml, '(<b id="stat-games">)[^<]*(</b>)', ('${1}' + $gamesWithPatches.Count + '${2}'))
$yamalarHtml = [regex]::Replace($yamalarHtml, '(<b id="stat-patches">)[^<]*(</b>)', ('${1}' + @($gamesWithPatches | ForEach-Object { @($_.yamalar).Count } | Measure-Object -Sum).Sum + '${2}'))
Write-Utf8NoBom $yamalarPath $yamalarHtml

# Site genelinde marka + arama eylemli yapısal veri (index.html)
$itemList = New-Object System.Collections.ArrayList
$position = 1
foreach ($game in $games) {
    [void]$itemList.Add([ordered]@{
        '@type'    = 'ListItem'
        'position' = $position
        'url'      = "$siteUrl/oyun/$($game.slug)/"
        'name'     = [string]$game.ad
    })
    $position++
}
$siteGraph = [ordered]@{
    '@context' = 'https://schema.org'
    '@graph'   = @(
        [ordered]@{
            '@type'            = 'WebSite'
            'name'             = 'Yamalık'
            'alternateName'    = @('Yamalık Türkçe Yama', 'Yamalik', 'yamalık türkçe yama')
            'url'              = "$siteUrl/"
            'inLanguage'       = 'tr'
            'description'      = 'Yamalık, oyunlar için ücretsiz Türkçe yamalar sunan bağımsız bir arşivdir: kurulum rehberleri, sürüm notları, SHA-256 doğrulama ve doğrulanabilir indirme paketleri.'
            'potentialAction'  = [ordered]@{
                '@type'       = 'SearchAction'
                'target'      = [ordered]@{ '@type' = 'EntryPoint'; 'urlTemplate' = "$siteUrl/ara.html?q={search_term_string}" }
                'query-input' = 'required name=search_term_string'
            }
        },
        [ordered]@{
            '@type' = 'Organization'
            'name'  = 'Yamalık'
            'url'   = "$siteUrl/"
            'logo'  = [ordered]@{ '@type' = 'ImageObject'; 'url' = "$siteUrl/varliklar/ikon-512.png"; 'width' = 512; 'height' = 512 }
        },
        [ordered]@{
            '@type'           = 'ItemList'
            'name'            = 'Türkçe yamalı oyunlar'
            'itemListElement' = @($itemList)
        }
    )
}
$siteJson = ($siteGraph | ConvertTo-Json -Compress -Depth 12) -replace '</', '<\/'
$siteJsonTag = "<script type=""application/ld+json"">$siteJson</script>"
$indexHtml = [IO.File]::ReadAllText($indexPath, [Text.Encoding]::UTF8)
if ($indexHtml -match '(?s)<!--SITE-JSONLD-START-->.*?<!--SITE-JSONLD-END-->') {
    $indexHtml = [regex]::Replace($indexHtml, '(?s)<!--SITE-JSONLD-START-->.*?<!--SITE-JSONLD-END-->', "<!--SITE-JSONLD-START-->`n$siteJsonTag`n<!--SITE-JSONLD-END-->")
} else {
    $indexHtml = $indexHtml.Replace('</head>', "<!--SITE-JSONLD-START-->`n$siteJsonTag`n<!--SITE-JSONLD-END-->`n</head>")
}
Write-Utf8NoBom $indexPath $indexHtml

# ---------------------------------------------------------------------------
# Pass 3: generate pages
# ---------------------------------------------------------------------------
$detailBody = @'
<main id="detail-root" tabindex="-1">
  <div class="wrap" style="padding-top:24px">
    <div class="skeleton"></div>
  </div>
</main>
'@

$downloadBody = @'
<main class="wrap" id="main" tabindex="-1">
  <nav class="breadcrumb" aria-label="Sayfa yolu">
    <a id="dl-crumb-oyun" href="#">Mağaza</a>
    <span class="sep">/</span>
    <a id="dl-crumb-oyun-ad" href="#"></a>
    <span class="sep">/</span>
    <span id="dl-crumb-paket">İndirme</span>
  </nav>

  <div class="dl-hero">
    <span class="eyebrow">İndirme paketi</span>
    <h1 id="dl-baslik">Yama paketi</h1>
    <p class="dl-alt" id="dl-alt"></p>
    <div class="dl-facts" id="dl-facts"></div>
    <div class="dl-action">
      <button class="btn btn-primary btn-lg" id="dl-buton" type="button" disabled>
        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 4v10m0 0l-4-4m4 4l4-4M5 19h14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>
        İndir
      </button>
      <span class="dl-durum" id="dl-durum" role="status" aria-live="polite"></span>
    </div>
    <!--DL-NOSCRIPT-->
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
      <section class="panel dl-ozet">
        <h2>Dosya Özeti</h2>
        <dl class="info-list" id="dl-dosya"></dl>
        <p class="dl-ozet-ipucu">İndirdikten sonra dosyayı sayfadaki SHA-256 aracıyla doğrulayabilirsin.</p>
        <div class="dl-ozet-eylem">
          <button class="btn btn-primary btn-lg" id="dl-buton-2" type="button" disabled>
            <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 4v10m0 0l-4-4m4 4l4-4M5 19h14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>
            İndir
          </button>
          <span class="dl-durum" id="dl-durum-2" role="status" aria-live="polite"></span>
        </div>
      </section>
      <div class="legal-note">
        <strong>Yasal not</strong> Bu indirme oyunun tam sürümünü içermez; yalnızca yama dosyasını içerir. Oyunu ayrıca satın almanız gerekir.
      </div>
    </aside>
  </div>
  <div class="dl-mobil-bar" id="dl-mobil-bar" hidden>
    <span class="dl-mobil-ad" id="dl-mobil-ad">Yama paketi</span>
    <button class="btn btn-primary" id="dl-mobil-buton" type="button" disabled>
      <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 4v10m0 0l-4-4m4 4l4-4M5 19h14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>
      İndir
    </button>
  </div>
</main>
'@

$blogListBody = @'
<main class="wrap" id="main" tabindex="-1">
  <nav class="breadcrumb" aria-label="Sayfa yolu">
    <a href="../index.html">Mağaza</a>
    <span class="sep">/</span>
    <span>Blog</span>
  </nav>
  <div class="page-head">
    <h1>Blog</h1>
    <p>Türkçe yama sürüm notları, kurulum rehberleri ve site haberleri.</p>
  </div>
  <div class="blog-grid" id="blog-list">
    <div class="skeleton"></div>
  </div>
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
    $jsonld = Get-JsonLd $titlePlain $descPlain $canonical $(if ($game.kapak) { "$siteUrl/$($game.kapak)" } else { '' }) (@(Get-GameGraph $game $siteUrl) + @(Get-GameFaqGraph $game))
    $content = (Get-Header $kok '' '#detail-root') + "`n" + (Get-GameDetailHtml $game $kok) + "`n" + (Get-GameFaqHtml $game $kok) + "`n" + (Get-Footer $kok)
    $tokens = Get-Tokens $kok 'detay' (Html $titlePlain) (Html $descPlain) $canonical $ogimage $jsonld " data-oyun=""$($game.slug)"""
    $tokens['OGRTYPE'] = 'article'
    New-Page $tokens (Join-Path $root "oyun/$($game.slug)/index.html") $content

    # --- download pages ---
    foreach ($patch in $game.yamalar) {
        $kok = '../../../'
        $pAd = Get-PatchAd $game $patch
        $ptitlePlain = "$pAd — $($game.ad) Türkçe Yama | Yamalık"
        $pdescPlain = "$($game.ad) için $pAd paketini indir. " + $(if ($patch.aciklama) { $patch.aciklama } else { 'Kurulum adımları ve dosya bilgileri.' })
        $pcanonical = "$siteUrl/indir/$($game.slug)/$($patch.slug)/"
        $pogimage = ''
        if ($game.kapak) { $pogimage = "<meta property=""og:image"" content=""$siteUrl/$($game.kapak)"">" }
        $pjsonld = Get-JsonLd $ptitlePlain $pdescPlain $pcanonical $(if ($game.kapak) { "$siteUrl/$($game.kapak)" } else { '' }) (Get-DownloadGraph $game $patch $siteUrl)
        $pcontent = (Get-Header $kok '' '#main') + "`n" + $downloadBody + "`n" + (Get-Footer $kok)
        $pcontent = $pcontent.Replace('<a id="dl-crumb-oyun" href="#">Mağaza</a>', '<a id="dl-crumb-oyun" href="' + $kok + 'index.html">Mağaza</a>')
        $pcontent = $pcontent.Replace('<a id="dl-crumb-oyun-ad" href="#"></a>', '<a id="dl-crumb-oyun-ad" href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">' + (Html ([string]$game.ad)) + '</a>')
        $pcontent = $pcontent.Replace('<span id="dl-crumb-paket">İndirme</span>', '<span id="dl-crumb-paket">' + (Html $pAd) + '</span>')
        $pcontent = $pcontent.Replace('<h1 id="dl-baslik">Yama paketi</h1>', '<h1 id="dl-baslik">' + (Html ([string]$game.ad)) + ' — ' + (Html $pAd) + '</h1>')
        $pcontent = $pcontent.Replace('<p class="dl-alt" id="dl-alt"></p>', '<p class="dl-alt" id="dl-alt">' + (Html $pdescPlain) + '</p>')
        $pcontent = $pcontent.Replace('<p class="dl-geri"><a id="dl-geri" href="#">← Oyun sayfasına dön</a></p>', '<p class="dl-geri"><a id="dl-geri" href="' + $kok + 'oyun/' + (Html ([string]$game.slug)) + '/">← ' + (Html ([string]$game.ad)) + ' sayfasına dön</a></p>')
        $pcontent = $pcontent.Replace('<button class="btn btn-primary btn-lg" id="dl-buton" type="button" disabled>İndir</button>', '<button class="btn btn-primary btn-lg" id="dl-buton" type="button" disabled>İndir</button>')
        $static = Get-DownloadStatic $game $patch $kok
        $noscript = '<noscript><div class="js-fallback"><p>JavaScript kapalıyken indirme düğmesi çalışmaz; dosyayı doğrudan aşağıdaki bağlantıdan indirebilirsin.</p><div class="js-fallback-links"><a class="btn btn-primary btn-sm" href="' + $kok + (Html (SafeHref ([string]$patch.yol) '')) + '" download>Dosyayı indir</a></div></div></noscript>'
        $pcontent = $pcontent.Replace('<!--DL-NOSCRIPT-->', $noscript)
        $pcontent = $pcontent.Replace('<div class="dl-facts" id="dl-facts"></div>', '<div class="dl-facts" id="dl-facts">' + "`n" + $static.Hero + '</div>')
        $pcontent = $pcontent.Replace('<ol class="steps" id="dl-adimlar"></ol>', '<ol class="steps" id="dl-adimlar">' + "`n" + $static.Steps + '</ol>')
        $pcontent = $pcontent.Replace('<section class="panel" id="dl-notlar-panel" hidden>', '<section class="panel" id="dl-notlar-panel">')
        $pcontent = $pcontent.Replace('<ul class="note-list" id="dl-notlar"></ul>', '<ul class="note-list" id="dl-notlar">' + "`n" + $static.Notes + '</ul>')
        $pcontent = $pcontent.Replace('<dl class="info-list" id="dl-dosya"></dl>', '<dl class="info-list" id="dl-dosya">' + "`n" + $static.Facts + '</dl>')
        if ($static.Compat) {
            $pcontent = $pcontent.Replace('<div class="dl-col">', '<div class="dl-col">' + "`n" + $static.Compat)
        }
        $ptokens = Get-Tokens $kok 'indirme' (Html $ptitlePlain) (Html $pdescPlain) $pcanonical $pogimage $pjsonld " data-oyun=""$($game.slug)"" data-paket=""$($patch.dosya)"" data-statik=""1"""
        $ptokens['OGRTYPE'] = 'product'
        New-Page $ptokens (Join-Path $root "indir/$($game.slug)/$($patch.slug)/index.html") $pcontent
    }
}

# --- blog list ---
$kok = '../'
$blogCanonical = "$siteUrl/blog/"
$blogTitle = 'Blog — Yamalık'
$blogDesc = 'Türkçe yama sürüm notları, kurulum rehberleri ve site haberleri.'
$blogJsonLd = Get-JsonLd $blogTitle $blogDesc $blogCanonical '' (Get-BlogIndexGraph $posts $siteUrl)

$cardBuilder = New-Object System.Text.StringBuilder
foreach ($post in $posts) {
    [void]$cardBuilder.AppendLine('<article class="blog-card">')
    [void]$cardBuilder.AppendLine('  <a class="blog-card-link" href="' + (Html ([string]$post.slug)) + '/">')
    if ($post.kapak) {
        [void]$cardBuilder.AppendLine('    ' + (Get-ImgHtml ([string]$post.kapak) ([string]$post.baslik) '' $kok 'loading="lazy"'))
    }
    [void]$cardBuilder.AppendLine('    <div class="blog-card-body">')
    if ($post.tarih) {
        [void]$cardBuilder.AppendLine('      <time class="blog-date" datetime="' + (Html $post.tarih) + '">' + (Html $post.tarih) + '</time>')
    }
    [void]$cardBuilder.AppendLine('      <h2>' + (Html $post.baslik) + '</h2>')
    if ($post.ozet) { [void]$cardBuilder.AppendLine('      <p>' + (Html $post.ozet) + '</p>') }
    [void]$cardBuilder.AppendLine('      <div class="blog-tags">' + (Get-BlogTags $post.etiketler 3) + '</div>')
    [void]$cardBuilder.AppendLine('    </div>')
    [void]$cardBuilder.AppendLine('  </a>')
    [void]$cardBuilder.AppendLine('</article>')
}
$blogListBody = $blogListBody.Replace('<div class="skeleton"></div>', $cardBuilder.ToString())

$blogContent = (Get-Header $kok 'blog' '#main') + "`n" + $blogListBody + "`n" + (Get-Footer $kok)
$blogTokens = Get-Tokens $kok 'blog' (Html $blogTitle) (Html $blogDesc) $blogCanonical '' $blogJsonLd ''
New-Page $blogTokens (Join-Path $root 'blog/index.html') $blogContent

# --- blog posts ---
$postIndex = 0
foreach ($post in $posts) {
    $kok = '../../'
    $postTitle = "$($post.baslik) — Yamalık Blog"
    $postCanonical = "$siteUrl/blog/$($post.slug)/"
    $postOg = ''
    if ($post.kapak) { $postOg = "<meta property=""og:image"" content=""$siteUrl/$($post.kapak)"">" }
    $postJsonLd = Get-JsonLd $postTitle $post.ozet $postCanonical $(if ($post.kapak) { "$siteUrl/$($post.kapak)" } else { '' }) (Get-PostGraph $post $siteUrl)

    $article = New-Object System.Text.StringBuilder
    [void]$article.AppendLine('<main class="wrap" id="main" tabindex="-1">')
    [void]$article.AppendLine('  <nav class="breadcrumb" aria-label="Sayfa yolu">')
    [void]$article.AppendLine('    <a href="' + $kok + 'index.html">Mağaza</a>')
    [void]$article.AppendLine('    <span class="sep">/</span>')
    [void]$article.AppendLine('    <a href="' + $kok + 'blog/">Blog</a>')
    [void]$article.AppendLine('    <span class="sep">/</span>')
    [void]$article.AppendLine('    <span>' + (Html $post.baslik) + '</span>')
    [void]$article.AppendLine('  </nav>')
    [void]$article.AppendLine('  <article class="blog-post" id="blog-root" data-statik="1">')
    [void]$article.AppendLine('    <header class="blog-head">')
    if ($post.tarih) {
        [void]$article.AppendLine('      <time class="blog-date" datetime="' + (Html $post.tarih) + '">' + (Html $post.tarih) + '</time>')
    }
    [void]$article.AppendLine('      <h1>' + (Html $post.baslik) + '</h1>')
    [void]$article.AppendLine('      <div class="blog-tags">' + (Get-BlogTags $post.etiketler 6) + '</div>')
    [void]$article.AppendLine('    </header>')
    if ($post.kapak) {
        [void]$article.AppendLine('    ' + (Get-ImgHtml ([string]$post.kapak) ([string]$post.baslik) 'blog-cover' $kok 'loading="eager"'))
    }
    [void]$article.AppendLine('    <div class="blog-content">')
    [void]$article.Append((Convert-BlogContent $post.icerik $kok))
    [void]$article.AppendLine('    </div>')

    # İlgili yazılar: aynı etiketi paylaşanlardan başlayarak 3 yazı.
    $related = @()
    $mine = @($post.etiketler)
    foreach ($other in $posts) {
        if ($other.slug -eq $post.slug) { continue }
        $score = 0
        foreach ($tag in @($other.etiketler)) {
            if ($mine -contains $tag) { $score++ }
        }
        $related += [pscustomobject]@{ post = $other; score = $score }
    }
    $related = @($related | Sort-Object -Property @{ Expression = 'score'; Descending = $true }, @{ Expression = { $_.post.tarih }; Descending = $true } | Select-Object -First 3)
    if ($related.Count) {
        [void]$article.AppendLine('    <nav class="blog-ilgili" aria-label="İlgili yazılar">')
        [void]$article.AppendLine('      <h2>İlgili yazılar</h2>')
        [void]$article.AppendLine('      <ul>')
        foreach ($item in $related) {
            [void]$article.AppendLine('        <li><a href="' + $kok + 'blog/' + (Html ([string]$item.post.slug)) + '/">' + (Html $item.post.baslik) + '</a></li>')
        }
        [void]$article.AppendLine('      </ul>')
        [void]$article.AppendLine('    </nav>')
    }
    $ilgiliOyunlar = @(Get-IlgiliOyunlar $post $games)
    if ($ilgiliOyunlar.Count) {
        [void]$article.AppendLine('    <nav class="blog-ilgili" aria-label="İlgili oyunlar">')
        [void]$article.AppendLine('      <h2>İlgili oyunlar</h2>')
        [void]$article.AppendLine('      <ul>')
        foreach ($oyun in $ilgiliOyunlar) {
            [void]$article.AppendLine('        <li><a href="' + $kok + 'oyun/' + (Html ([string]$oyun.slug)) + '/">' + (Html ([string]$oyun.ad)) + ' Türkçe Yama</a></li>')
        }
        [void]$article.AppendLine('      </ul>')
        [void]$article.AppendLine('    </nav>')
    }
    [void]$article.AppendLine('    <p class="blog-back"><a href="' + $kok + 'blog/">← Tüm yazılar</a></p>')
    [void]$article.AppendLine('  </article>')
    [void]$article.AppendLine('</main>')

    $postContent = (Get-Header $kok 'blog' '#main') + "`n" + $article.ToString() + "`n" + (Get-Footer $kok)
    $postTokens = Get-Tokens $kok 'blog-yazi' (Html $postTitle) (Html $post.ozet) $postCanonical $postOg $postJsonLd " data-yazi=""$($post.slug)"""
    $postTokens['OGRTYPE'] = 'article'
    New-Page $postTokens (Join-Path $root "blog/$($post.slug)/index.html") $postContent
    $postIndex++
}

# ---------------------------------------------------------------------------
# Destek / yardım merkezi
# ---------------------------------------------------------------------------
if ($destekData) {
    $destekKok = ''
    $destekTitle = 'Türkçe Yama Rehberi ve Destek — Yamalık'
    $destekDesc = 'Türkçe yama kurulumu, sorun giderme, güvenlik ve dosya doğrulama hakkında konular ve sık sorulan sorular. Sorununu ara, çözümü bul.'
    $destekCanonical = "$siteUrl/destek.html"
    $destekJsonLd = Get-JsonLd $destekTitle $destekDesc $destekCanonical '' (Get-DestekFaqGraph $destekSorular)

    $destekKategoriSayi = @{}
    $soruSozluk = @{}
    foreach ($soru in $destekSorular) {
        if ($soru.kategori) {
            $key = [string]$soru.kategori
            if (-not $destekKategoriSayi.ContainsKey($key)) { $destekKategoriSayi[$key] = 0 }
            $destekKategoriSayi[$key] = $destekKategoriSayi[$key] + 1
        }
        if ($soru.id) { $soruSozluk[[string]$soru.id] = $soru }
    }
    # Konuların "muhtemel aramalar" ifadelerini bağlı sorulara da ekle;
    # böylece rehber araması günlük dille yazılmış sorguları da bulur.
    $soruMuhtemel = @{}
    foreach ($konu in @($destekData.konular)) {
        foreach ($sid in @($konu.sorular)) {
            $sid = [string]$sid
            if (-not $soruMuhtemel.ContainsKey($sid)) { $soruMuhtemel[$sid] = @() }
            $soruMuhtemel[$sid] += @($konu.muhtemelSorular)
        }
    }

    $db = New-Object System.Text.StringBuilder
    [void]$db.AppendLine('<link rel="stylesheet" href="varliklar/destek-ek.css">')
    [void]$db.AppendLine('<main class="wrap destek-page" id="main" tabindex="-1">')
    [void]$db.AppendLine('  <nav class="breadcrumb" aria-label="Sayfa yolu">')
    [void]$db.AppendLine('    <a href="index.html">Mağaza</a>')
    [void]$db.AppendLine('    <span class="sep">/</span>')
    [void]$db.AppendLine('    <span aria-current="page">Rehber</span>')
    [void]$db.AppendLine('  </nav>')
    [void]$db.AppendLine('  <section class="destek-hero">')
    [void]$db.AppendLine('    <h1>Türkçe Yama Rehberi</h1>')
    [void]$db.AppendLine('    <form class="destek-arama" id="destek-arama-form" role="search" action="destek.html" method="get">')
    [void]$db.AppendLine('      <label class="sr-only" for="destek-arama">Sorunu ara</label>')
    [void]$db.AppendLine('      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" aria-hidden="true"><circle cx="11" cy="11" r="7" stroke="currentColor" stroke-width="2"></circle><path d="M20 20l-3.5-3.5" stroke="currentColor" stroke-width="2" stroke-linecap="round"></path></svg>')
    [void]$db.AppendLine('      <input id="destek-arama" name="q" type="search" placeholder="Sorunu buraya yaz" maxlength="200" autocomplete="off">')
    [void]$db.AppendLine('      <button type="submit" class="sr-only">Ara</button>')
    [void]$db.AppendLine('    </form>')
    [void]$db.AppendLine('    <p class="destek-alt-link">Sorun devam mı ediyor? <a href="kurulum.html">Kurulum rehberine</a> veya <a href="blog/">rehber yazılarına</a> göz at.</p>')
    [void]$db.AppendLine('  </section>')

    if (@($destekData.konular).Count) {
        [void]$db.AppendLine('  <section class="destek-konular" aria-labelledby="konular-baslik">')
        [void]$db.AppendLine('    <div class="destek-sss-head">')
        [void]$db.AppendLine('      <h2 id="konular-baslik">Konular</h2>')
        [void]$db.AppendLine('      <span class="destek-meta">' + @($destekData.konular).Count + ' konu</span>')
        [void]$db.AppendLine('    </div>')
        [void]$db.AppendLine('    <div class="konu-grid">')
        foreach ($konu in @($destekData.konular)) {
            $kid = [string]$konu.id
            if ($kid -notmatch '^[a-z0-9-]+$') { continue }
            $konuSorular = @()
            foreach ($sid in @($konu.sorular)) {
                if ($soruSozluk.ContainsKey([string]$sid)) { $konuSorular += $soruSozluk[[string]$sid] }
            }
            $aramaParcalari = @([string]$konu.baslik, (Remove-Markdown ([string]$konu.icerik)))
            $aramaParcalari += @($konu.muhtemelSorular)
            $aramaParcalari += @($konuSorular | ForEach-Object { [string]$_.soru })
            $konuArama = Html ((@($aramaParcalari) | Where-Object { $_ }) -join ' ')
            [void]$db.AppendLine('      <article class="konu-kart" id="konu-' + $kid + '" data-arama="' + $konuArama + '">')
            [void]$db.AppendLine('        <h3>' + (Html ([string]$konu.baslik)) + '</h3>')
            [void]$db.AppendLine('        <p>' + (Convert-Inline ([string]$konu.icerik) $destekKok) + '</p>')
            if ($konuSorular.Count) {
                [void]$db.AppendLine('        <ul class="konu-sorular">')
                foreach ($soru in $konuSorular) {
                    [void]$db.AppendLine('          <li><a href="#soru-' + (Html ([string]$soru.id)) + '">' + (Html ([string]$soru.soru)) + '</a></li>')
                }
                [void]$db.AppendLine('        </ul>')
            }
            if (@($konu.muhtemelSorular).Count) {
                [void]$db.AppendLine('        <p class="konu-arama"><span>Muhtemel aramalar:</span> ' + (Html ((@($konu.muhtemelSorular) -join ' · '))) + '</p>')
            }
            [void]$db.AppendLine('      </article>')
        }
        [void]$db.AppendLine('    </div>')
        [void]$db.AppendLine('  </section>')
    }

    [void]$db.AppendLine('  <section class="destek-sss" aria-labelledby="sss-baslik">')
    [void]$db.AppendLine('    <div class="destek-sss-head">')
    [void]$db.AppendLine('      <h2 id="sss-baslik">Sıkça Sorulan Sorular</h2>')
    [void]$db.AppendLine('      <span class="destek-meta" id="destek-meta">' + @($destekSorular).Count + ' soru</span>')
    [void]$db.AppendLine('    </div>')
    [void]$db.AppendLine('    <div class="destek-filtre" id="destek-filtre" role="group" aria-label="Konuya göre filtrele">')
    [void]$db.AppendLine('      <button type="button" data-filtre="tum" class="aktif">Tümü <span>' + @($destekSorular).Count + '</span></button>')
    foreach ($kategori in @($destekData.kategoriler)) {
        if (-not $kategori.id) { continue }
        $kid = [string]$kategori.id
        if ($kid -notmatch '^[a-z0-9-]+$') { continue }
        $sayi = 0
        if ($destekKategoriSayi.ContainsKey($kid)) { $sayi = $destekKategoriSayi[$kid] }
        [void]$db.AppendLine('      <button type="button" data-filtre="' + $kid + '">' + (Html ([string]$kategori.ad)) + ' <span>' + $sayi + '</span></button>')
    }
    [void]$db.AppendLine('    </div>')
    [void]$db.AppendLine('    <div class="destek-liste" id="destek-liste">')

    foreach ($soru in $destekSorular) {
        $sid = [string]$soru.id
        if ($sid -notmatch '^[a-z0-9-]+$') { continue }
        $kategoriAd = 'Genel'
        $kategoriId = ''
        if ($soru.kategori -and $destekKategoriAd.ContainsKey([string]$soru.kategori)) {
            $kategoriId = [string]$soru.kategori
            $kategoriAd = $destekKategoriAd[$kategoriId]
        }
        $aramaParcalari = @([string]$soru.soru, (Remove-Markdown ([string]$soru.cevap)), $kategoriAd)
        $aramaParcalari += @($soru.muhtemelSorular)
        if ($soruMuhtemel.ContainsKey($sid)) { $aramaParcalari += @($soruMuhtemel[$sid]) }
        $aramaMetni = Html ((@($aramaParcalari) | Where-Object { $_ }) -join ' ')
        [void]$db.AppendLine('      <details id="soru-' + $sid + '" data-kategori="' + (Html $kategoriId) + '" data-arama="' + $aramaMetni + '">')
        [void]$db.AppendLine('        <summary><span class="soru-kategori">' + (Html $kategoriAd) + '</span><span class="soru-metin">' + (Html ([string]$soru.soru)) + '</span></summary>')
        [void]$db.AppendLine('        <p>' + (Convert-Inline ([string]$soru.cevap) $destekKok) + '</p>')
        [void]$db.AppendLine('      </details>')
    }

    [void]$db.AppendLine('    </div>')
    [void]$db.AppendLine('    <div class="destek-bos" id="destek-bos" hidden><b>Aramanla eşleşen soru yok.</b><br>Farklı bir kelime dene veya konu filtresini "Tümü" yap.</div>')
    [void]$db.AppendLine('  </section>')
    if (@($destekData.notlar).Count) {
        [void]$db.AppendLine('  <section class="destek-notlar" aria-labelledby="notlar-baslik">')
        [void]$db.AppendLine('    <h2 id="notlar-baslik">Yama Notları</h2>')
        [void]$db.AppendLine('    <div class="destek-notlar-icerik">')
        foreach ($not in @($destekData.notlar)) {
            if (-not $not.baslik) { continue }
            [void]$db.AppendLine('      <h3>' + (Html ([string]$not.baslik)) + '</h3>')
            if ($not.uyari) { [void]$db.AppendLine('      <p class="notlar-uyari">' + (Convert-Inline ([string]$not.uyari) $destekKok) + '</p>') }
            if ($not.paragraflar) { foreach ($par in @($not.paragraflar)) { [void]$db.AppendLine('      <p>' + (Convert-Inline ([string]$par) $destekKok) + '</p>') } }
            if ($not.adimlar -and @($not.adimlar).Count) {
                [void]$db.AppendLine('      <ol class="notlar-adimlar">')
                foreach ($adim in @($not.adimlar)) { [void]$db.AppendLine('        <li>' + (Convert-Inline ([string]$adim) $destekKok) + '</li>') }
                [void]$db.AppendLine('      </ol>')
            }
        }
        [void]$db.AppendLine('    </div>')
        [void]$db.AppendLine('  </section>')
    }
    [void]$db.AppendLine('  <p class="destek-not">Bu sayfadaki çözümler işe yaramadıysa oyunun adını, sürümünü ve yama sürümünü not alıp <a href="https://github.com/YakupAkn/yamalik/issues" target="_blank" rel="noopener noreferrer">GitHub üzerinden bildirim aç</a>.</p>')
    [void]$db.AppendLine('</main>')

    $destekContent = (Get-Header $destekKok 'destek' '#main') + "`n" + $db.ToString() + "`n" + (Get-Footer $destekKok)
    $destekTokens = Get-Tokens $destekKok 'destek' (Html $destekTitle) (Html $destekDesc) $destekCanonical '' $destekJsonLd ''
    New-Page $destekTokens (Join-Path $root 'destek.html') $destekContent
}

# ---------------------------------------------------------------------------
# RSS feed (blog)
# ---------------------------------------------------------------------------
function Get-Rfc822([string]$date) {
    try {
        return ([datetime]::ParseExact($date, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)).ToString('r')
    } catch {
        return (Get-Date).ToString('r')
    }
}

$feed = New-Object System.Text.StringBuilder
[void]$feed.AppendLine('<?xml version="1.0" encoding="UTF-8"?>')
[void]$feed.AppendLine('<rss version="2.0" xmlns:atom="http://www.w3.org/2005/Atom">')
[void]$feed.AppendLine('  <channel>')
[void]$feed.AppendLine('    <title>Yamalık Blog</title>')
[void]$feed.AppendLine("    <link>$(Html "$siteUrl/blog/")</link>")
[void]$feed.AppendLine('    <description>Türkçe yama sürüm notları, kurulum rehberleri ve site haberleri.</description>')
[void]$feed.AppendLine('    <language>tr</language>')
[void]$feed.AppendLine("    <lastBuildDate>$((Get-Date).ToString('r'))</lastBuildDate>")
[void]$feed.AppendLine("    <atom:link href=""$(Html "$siteUrl/feed.xml")"" rel=""self"" type=""application/rss+xml""/>")
foreach ($post in $posts) {
    $link = "$siteUrl/blog/$($post.slug)/"
    [void]$feed.AppendLine('    <item>')
    [void]$feed.AppendLine("      <title>$(Html $post.baslik)</title>")
    [void]$feed.AppendLine("      <link>$(Html $link)</link>")
    [void]$feed.AppendLine("      <guid isPermaLink=""true"">$(Html $link)</guid>")
    [void]$feed.AppendLine("      <pubDate>$(Get-Rfc822 $post.tarih)</pubDate>")
    [void]$feed.AppendLine("      <description>$(Html $post.ozet)</description>")
    foreach ($tag in @($post.etiketler)) {
        if ($tag) { [void]$feed.AppendLine("      <category>$(Html $tag)</category>") }
    }
    [void]$feed.AppendLine('    </item>')
}
[void]$feed.AppendLine('  </channel>')
[void]$feed.AppendLine('</rss>')
Write-Utf8NoBom (Join-Path $root 'feed.xml') $feed.ToString()

# ---------------------------------------------------------------------------
# Sitemap + robots
# ---------------------------------------------------------------------------
# Statik sayfaların lastmod değeri dosyanın son git commit tarihinden gelir;
# böylece her üretimde "bugün" yazıp arama motorlarına yanlış sinyal
# gönderilmez. Git yoksa dosya değişiklik zamanına düşer.
function Get-SonDegisiklik([string]$rel) {
    $tam = Join-Path $root $rel
    try {
        $gitTarih = & git -C $root log -1 --format=%cs -- $rel 2>$null
        if ($LASTEXITCODE -eq 0 -and $gitTarih -match '^\d{4}-\d{2}-\d{2}$') {
            return $gitTarih
        }
    } catch {
        # git yoksa aşağıdaki dosya tarihine düşülür
    }
    if (Test-Path $tam) { return (Get-Item $tam).LastWriteTime.ToString('yyyy-MM-dd') }
    return (Get-Date).ToString('yyyy-MM-dd')
}

$urls = New-Object System.Collections.ArrayList
[void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/"; mod = (Get-SonDegisiklik 'index.html') })
foreach ($page in @('yamalar.html', 'destek.html', 'hakkinda.html', 'kurulum.html', 'blog/')) {
    [void]$urls.Add([pscustomobject]@{ loc = "$siteUrl/$page"; mod = (Get-SonDegisiklik $page) })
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
