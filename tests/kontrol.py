#!/usr/bin/env python3
"""Yamalık site kontrol betiği.

Kullanım:
    python tests/kontrol.py                 # tüm kontroller
    python tests/kontrol.py --shots once    # ekran görüntülerini al
    python tests/kontrol.py --update-baseline

Kontroller:
  * ana sayfa, yama listesi, tüm oyun detayları ve indirme sayfaları açılıyor
  * konsol hatası / sayfa hatası yok
  * kırık iç bağlantı ve görsel yok
  * 360, 768, 1440 px genişlikte yatay taşma yok
  * indirme adresleri ve SHA-256 değerleri başlangıç kaydıyla aynı
"""

import argparse
import datetime
import html as html_module
import json
import os
import re
import subprocess
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parent.parent
BASE = "http://127.0.0.1:8765"
BASELINE = Path(__file__).resolve().parent / "baslangic-indirmeler.json"
VIEWPORTS = [360, 768, 1440]
SKIP_LINK_PREFIXES = ("mailto:", "tel:", "javascript:", "data:")


def start_server():
    proc = subprocess.Popen(
        [sys.executable, str(ROOT / "sunucu.py"), "8765"],
        cwd=str(ROOT),
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
    )
    for _ in range(60):
        try:
            urllib.request.urlopen(BASE + "/", timeout=1).read(1)
            return proc
        except Exception:
            time.sleep(0.15)
    proc.terminate()
    raise RuntimeError("Yerel sunucu başlamadı")


def pages():
    result = ["/", "/yamalar.html"]
    for base in ("oyun", "indir", "blog"):
        for index in sorted((ROOT / base).rglob("index.html")):
            rel = index.parent.relative_to(ROOT).as_posix()
            result.append("/" + rel + "/")
    for name in ("ara.html", "hakkinda.html", "kurulum.html", "destek.html"):
        if (ROOT / name).is_file():
            result.append("/" + name)
    return result


def load_patch_index():
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    rows = []
    for game in data.get("oyunlar", []):
        for patch in game.get("yamalar", []):
            rows.append(
                {
                    "oyun": game["slug"],
                    "paket": patch.get("slug", ""),
                    "dosya": patch.get("dosya", ""),
                    "yol": patch.get("yol", ""),
                    "sha256": patch.get("sha256", ""),
                    "sayfa": patch.get("sayfa", ""),
                }
            )
    return sorted(rows, key=lambda item: (item["oyun"], item["paket"]))


def check_baseline(update=False):
    current = load_patch_index()
    if update or not BASELINE.exists():
        BASELINE.write_text(json.dumps(current, ensure_ascii=False, indent=2), encoding="utf-8")
        print("İndirme başlangıç kaydı yazıldı:", BASELINE)
        return []
    expected = json.loads(BASELINE.read_text(encoding="utf-8"))
    problems = []
    exp = {(row["oyun"], row["paket"]): row for row in expected}
    cur = {(row["oyun"], row["paket"]): row for row in current}
    for key in sorted(set(exp) | set(cur)):
        if key not in exp:
            problems.append("Yeni indirme kaydı: %s / %s" % key)
        elif key not in cur:
            problems.append("Kaybolan indirme kaydı: %s / %s" % key)
        else:
            for field in ("dosya", "yol", "sha256", "sayfa"):
                if exp[key][field] != cur[key][field]:
                    problems.append(
                        "Değişen indirme %s/%s %s: %r -> %r"
                        % (key[0], key[1], field, exp[key][field], cur[key][field])
                    )
    return problems


def resolve_links(base_url, html):
    hrefs = re.findall(r'(?:href|src)="([^"]+)"', html)
    uniq = []
    for value in hrefs:
        value = value.strip()
        if not value or value.startswith("#") or value.startswith(SKIP_LINK_PREFIXES):
            continue
        if re.match(r"^[a-z][a-z0-9+.-]*:", value, re.I):
            continue
        full = urllib.parse.urljoin(base_url, value)
        if full.startswith(BASE) and full not in uniq:
            uniq.append(full)
    return uniq


def url_ok(url):
    req = urllib.request.Request(url, method="HEAD")
    try:
        with urllib.request.urlopen(req, timeout=5) as response:
            return response.status < 400
    except urllib.error.HTTPError as error:
        return error.code < 400
    except Exception:
        return False


def check_rail(browser, problems):
    """Ana sayfadaki yatay oyun sırasını sınar: oklar, klavye, fare ile çekme."""
    page = browser.new_page(viewport={"width": 360, "height": 900})
    try:
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(250)

        def state():
            return page.evaluate(
                """() => {
                    const list = document.getElementById('cardlist');
                    const prev = document.querySelector('[data-rail="prev"]');
                    const next = document.querySelector('[data-rail="next"]');
                    return {
                        sol: Math.round(list.scrollLeft),
                        azami: list.scrollWidth - list.clientWidth,
                        onceki: prev.disabled,
                        sonraki: next.disabled,
                        oklarGorunur: getComputedStyle(prev).display !== 'none'
                    };
                }"""
            )

        ilk = state()
        if ilk["azami"] <= 2:
            problems.append("ana sayfa: oyun sırası taşmıyor, ok testi yapılamadı")
        else:
            if not ilk["oklarGorunur"]:
                problems.append("ana sayfa: taşma var ama ok butonları gizli")
            if not ilk["onceki"]:
                problems.append("ana sayfa: başlangıçta 'önceki' ok pasif değil")
            if ilk["sonraki"]:
                problems.append("ana sayfa: başlangıçta 'sonraki' ok pasif")

            page.click('[data-rail="next"]')
            page.wait_for_timeout(700)
            kaydi = state()
            if kaydi["sol"] <= ilk["sol"]:
                problems.append("ana sayfa: 'sonraki' ok sırayı kaydırmadı")
            if kaydi["onceki"]:
                problems.append("ana sayfa: kaydırdıktan sonra 'önceki' ok etkin değil")

            page.evaluate("document.getElementById('cardlist').scrollTo({left: 1e6})")
            page.wait_for_timeout(450)
            son = state()
            if not son["sonraki"]:
                problems.append("ana sayfa: sıra sonunda 'sonraki' ok pasif değil")
            if son["onceki"]:
                problems.append("ana sayfa: sıra sonunda 'önceki' ok pasif")

            page.evaluate("document.getElementById('cardlist').scrollTo({left: 0})")
            page.wait_for_timeout(350)
            page.focus("#cardlist")
            page.keyboard.press("ArrowRight")
            page.wait_for_timeout(750)
            if state()["sol"] <= 0:
                problems.append("ana sayfa: klavye sağ oku sırayı kaydırmadı")

        # Fare ile tutup çekme: sayfa açılmamalı, sıra kaymalı.
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(250)
        page.locator(".card-cover").first.scroll_into_view_if_needed()
        page.wait_for_timeout(200)
        kutu = page.locator(".card-cover").first.bounding_box()
        x = kutu["x"] + kutu["width"] / 2
        y = kutu["y"] + kutu["height"] / 2
        page.mouse.move(x, y)
        page.mouse.down()
        for adim in range(1, 9):
            page.mouse.move(x - 22 * adim, y)
            page.wait_for_timeout(25)
        page.mouse.up()
        page.wait_for_timeout(450)
        if page.url.rstrip("/") != BASE.rstrip("/"):
            problems.append("ana sayfa: fare ile çektikten sonra oyun sayfası açıldı (%s)" % page.url)
        if state()["sol"] < 20:
            problems.append("ana sayfa: fare ile çekme sırayı kaydırmadı")

        # Sürüklemeden normal tık oyun sayfasını açmalı.
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(250)
        page.locator(".card-cover").first.scroll_into_view_if_needed()
        page.wait_for_timeout(200)
        kutu = page.locator(".card-cover").first.bounding_box()
        page.mouse.click(kutu["x"] + kutu["width"] / 2, kutu["y"] + kutu["height"] / 2)
        try:
            page.wait_for_url("**/oyun/**", timeout=5000)
        except Exception:
            problems.append("ana sayfa: karta normal tık oyun sayfasını açmadı (%s)" % page.url)
    finally:
        page.close()


def check_nav(browser, problems):
    """Üst menü: "Rehber" bağlantısı statik HTML'de olmalı, hiçbir genişlikte kesilmemeli."""
    for width in (360, 414, 768, 1024):
        page = browser.new_page(viewport={"width": width, "height": 800})
        for path in ("/", "/destek.html"):
            page.goto(BASE + path, wait_until="networkidle")
            page.wait_for_timeout(150)
            info = page.evaluate(
                """() => {
                    const nav = document.querySelector('.main-nav');
                    const link = nav && nav.querySelector('a[href$="destek.html"]');
                    if (!nav) return { yok: true };
                    const kutu = link ? link.getBoundingClientRect() : null;
                    return {
                        var: !!link,
                        kesik: nav.scrollWidth > nav.clientWidth + 1,
                        disarida: !!(kutu && (kutu.right > window.innerWidth + 1 || kutu.left < -1)),
                        aramaLinki: !!nav.querySelector('a[href*="ara.html"]'),
                        aramaKutusu: document.querySelectorAll('.searchbox').length,
                        temaRengi: (document.querySelector('meta[name="theme-color"]') || {}).content || ''
                    };
                }"""
            )
            if info.get("yok"):
                problems.append("%s %spx: üst menü bulunamadı" % (path, width))
            elif not info["var"]:
                problems.append("%s %spx: üst menüde statik 'Rehber' bağlantısı yok" % (path, width))
            elif info["kesik"] or info["disarida"]:
                problems.append("%s %spx: üst menü taşıyor, 'Rehber' kesiliyor" % (path, width))
            if not info.get("yok") and info["aramaLinki"]:
                problems.append("%s %spx: menüde ayrıca 'Arama' bağlantısı var (arama kutusuyla tekrar)" % (path, width))
            if not info.get("yok") and info["aramaKutusu"] != 1:
                problems.append("%s %spx: üst çubukta %d arama kutusu var (1 olmalı)" % (path, width, info["aramaKutusu"]))
            if not info.get("yok") and info["temaRengi"] != "#111318":
                problems.append("%s %spx: theme-color palete uymuyor (%s)" % (path, width, info["temaRengi"]))
        page.close()


def check_filters(browser, problems):
    """Liste filtreleri: arama kutusu + en fazla 5 ana kategori, tüm oyunları kapsar."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    oyunlar = data.get("oyunlar", [])
    tum_adlar = [str(g.get("ad") or "") for g in oyunlar]
    yamali_adlar = [str(g.get("ad") or "") for g in oyunlar if g.get("yamalar")]
    cases = (
        ("/", "#cardlist", ".game-card", tum_adlar),
        ("/yamalar.html", "#patch-list", ".patch-group", yamali_adlar),
    )
    for width in (360, 1440):
        page = browser.new_page(viewport={"width": width, "height": 900})
        try:
            for path, list_sel, item_sel, beklenen in cases:
                page.goto(BASE + path, wait_until="networkidle")
                page.wait_for_timeout(300)
                info = page.evaluate(
                    """(sel) => {
                        const bar = document.getElementById('filter-bar');
                        const input = bar ? bar.querySelector('input[type="search"]') : null;
                        const chips = bar ? Array.from(bar.querySelectorAll('.filter-chips .chip')) : [];
                        return {
                            aramaVar: !!input,
                            aramaEtiket: input ? (input.getAttribute('aria-label') || '') : '',
                            cipler: chips.map(function (c) { return c.textContent.trim(); }),
                            adet: document.querySelectorAll(sel).length
                        };
                    }""",
                    item_sel,
                )
                etiket = "%s %spx" % (path, width)
                if not info["aramaVar"]:
                    problems.append("%s: filtre çubuğunda arama kutusu yok" % etiket)
                elif not info["aramaEtiket"]:
                    problems.append("%s: filtre aramasının erişilebilir adı yok" % etiket)
                if len(info["cipler"]) > 6:
                    problems.append(
                        "%s: %d filtre çipi var (Tümü + en fazla 5 kategori olmalı)"
                        % (etiket, len(info["cipler"]))
                    )
                if info["adet"] != len(beklenen):
                    problems.append(
                        "%s: filtre öncesi %d kayıt görünüyor (%d olmalı)"
                        % (etiket, info["adet"], len(beklenen))
                    )

                arama = '#filter-bar input[type="search"]'
                page.fill(arama, "mind")
                page.wait_for_timeout(300)
                metinler = page.eval_on_selector_all(item_sel, "els => els.map(e => e.textContent)")
                if len(metinler) != 1 or "Mind Scanners" not in metinler[0]:
                    problems.append("%s: arama 'mind' tek sonuç (Mind Scanners) vermiyor" % etiket)
                if "q=mind" not in page.url:
                    problems.append("%s: arama adresi güncellemiyor (%s)" % (etiket, page.url))

                page.fill(arama, "")
                page.wait_for_timeout(300)
                if page.locator(item_sel).count() != len(beklenen):
                    problems.append("%s: arama temizlenince tüm kayıtlar dönmüyor" % etiket)

                # Her kategori en az bir oyun göstermeli; kategorilerin birleşimi
                # veri kaynağındaki oyunların tamamını kapsamalı.
                chips = page.locator("#filter-bar .filter-chips .chip")
                gorulen = set()
                for i in range(1, chips.count()):
                    chips.nth(i).click()
                    page.wait_for_timeout(250)
                    parcalar = page.eval_on_selector_all(item_sel, "els => els.map(e => e.textContent)")
                    if not parcalar:
                        problems.append(
                            "%s: '%s' kategorisi boş sonuç veriyor" % (etiket, info["cipler"][i])
                        )
                    for parca in parcalar:
                        for ad in beklenen:
                            if ad in parca:
                                gorulen.add(ad)
                eksik = [ad for ad in beklenen if ad not in gorulen]
                if eksik:
                    problems.append(
                        "%s: kategoriler şu oyunları kapsamıyor: %s" % (etiket, ", ".join(eksik))
                    )
        finally:
            page.close()


def check_download(browser, problems):
    """İndirme sayfası: SHA bloğu katlanabilir, mobilde İndir her an erişilebilir."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    hedef = ""
    for game in data.get("oyunlar", []):
        yamalar = game.get("yamalar") or []
        if yamalar:
            hedef = "/indir/%s/%s/" % (game.get("slug"), yamalar[0].get("slug"))
            break
    if not hedef:
        problems.append("indirme denetimi: veri kaynağında paket yok")
        return

    for width in (360, 1440):
        page = browser.new_page(viewport={"width": width, "height": 800})
        try:
            page.goto(BASE + hedef, wait_until="networkidle")
            page.wait_for_timeout(300)
            etiket = "%s %spx" % (hedef, width)
            info = page.evaluate(
                """() => {
                    const det = document.querySelector('.hash-panel');
                    const bar = document.getElementById('dl-mobil-bar');
                    const btn = document.getElementById('dl-mobil-buton');
                    const kutu = bar ? bar.getBoundingClientRect() : null;
                    return {
                        etiket: det ? det.tagName : '',
                        acik: det ? det.open : null,
                        barVar: !!bar,
                        barGizli: bar ? bar.hidden : true,
                        barDisplay: bar ? getComputedStyle(bar).display : '',
                        btnVar: !!btn,
                        btnEtkin: btn ? !btn.disabled : false,
                        btnMetin: btn ? btn.textContent.trim() : '',
                        ust: kutu ? Math.round(kutu.top) : 0,
                        alt: kutu ? Math.round(kutu.bottom) : 0,
                        yukseklik: window.innerHeight
                    };
                }"""
            )
            if info["etiket"] != "DETAILS":
                problems.append("%s: SHA bloğu katlanabilir (details) değil (%s)" % (etiket, info["etiket"]))
            elif info["acik"]:
                problems.append("%s: SHA bloğu başlangıçta açık" % etiket)
            else:
                page.click(".hash-ozet")
                page.wait_for_timeout(200)
                if not page.evaluate("document.querySelector('.hash-panel').open"):
                    problems.append("%s: SHA bloğu başlığa tıklayınca açılmıyor" % etiket)
                page.click(".hash-ozet")
                page.wait_for_timeout(200)
                if page.evaluate("document.querySelector('.hash-panel').open"):
                    problems.append("%s: SHA bloğu ikinci tıklamada kapanmıyor" % etiket)

            if not info["barVar"] or not info["btnVar"]:
                problems.append("%s: mobil indirme çubuğu/düğmesi yok" % etiket)
                continue
            if width <= 760:
                if info["barGizli"] or info["barDisplay"] != "flex":
                    problems.append("%s: mobil indirme çubuğu görünmüyor" % etiket)
                if not info["btnEtkin"]:
                    problems.append("%s: mobil indirme düğmesi pasif" % etiket)
                if "İndir" not in info["btnMetin"]:
                    problems.append("%s: mobil indirme düğmesi metni 'İndir' değil (%s)" % (etiket, info["btnMetin"]))
                if info["alt"] > info["yukseklik"] + 1 or info["ust"] < 0:
                    problems.append("%s: mobil indirme çubuğu ekran dışında" % etiket)
            else:
                if info["barDisplay"] != "none":
                    problems.append("%s: masaüstünde mobil indirme çubuğu görünüyor" % etiket)
        finally:
            page.close()


def check_gallery(browser, problems):
    """Detay galerisi temayla uyumlu olmalı; tıklayınca Esc/oklarla çalışan büyütme açılmalı."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    hedef = ""
    adet = 0
    for game in data.get("oyunlar", []):
        galeri = game.get("galeri") or []
        if len(galeri) > 1:
            hedef = "/oyun/%s/" % game.get("slug")
            adet = len(galeri)
            break
    if not hedef:
        problems.append("galeri denetimi: en az iki görselli oyun bulunamadı")
        return

    page = browser.new_page(viewport={"width": 1440, "height": 900})
    try:
        page.goto(BASE + hedef, wait_until="networkidle")
        page.wait_for_timeout(350)
        dugmeler = page.locator(".gallery button")
        if dugmeler.count() != adet:
            problems.append("%s: galeride %d görsel var (%d olmalı)" % (hedef, dugmeler.count(), adet))
        if not page.locator('.gallery button[aria-haspopup="dialog"]').count():
            problems.append("%s: galeri düğmelerinde aria-haspopup=dialog yok" % hedef)

        dugmeler.first.scroll_into_view_if_needed()
        page.wait_for_timeout(150)
        dugmeler.first.click()
        page.wait_for_timeout(350)
        info = page.evaluate(
            """() => {
                const box = document.getElementById('lightbox');
                const img = document.getElementById('lb-img');
                const count = document.getElementById('lb-count');
                const style = getComputedStyle(box);
                return {
                    gizli: box.hidden,
                    display: style.display,
                    kaynak: img ? (img.currentSrc || img.src) : '',
                    sayac: count ? count.textContent.trim() : '',
                    odak: document.activeElement ? document.activeElement.className : ''
                };
            }"""
        )
        if info["gizli"] or info["display"] == "none":
            problems.append("%s: galeri görseline tıklayınca büyütme açılmıyor" % hedef)
        elif info["sayac"] != "1 / %d" % adet:
            problems.append("%s: büyütmede sayaç yanlış (%s)" % (hedef, info["sayac"]))
        if not info["kaynak"]:
            problems.append("%s: büyütmede görsel kaynağı boş" % hedef)
        if "lb-close" not in info["odak"]:
            problems.append("%s: büyütme açılınca odak kapatma düğmesine gitmiyor" % hedef)

        page.keyboard.press("ArrowRight")
        page.wait_for_timeout(200)
        if page.inner_text("#lb-count").strip() != "2 / %d" % adet:
            problems.append("%s: sağ ok büyütmede sonraki görsele geçmiyor" % hedef)
        page.keyboard.press("ArrowLeft")
        page.wait_for_timeout(200)
        if page.inner_text("#lb-count").strip() != "1 / %d" % adet:
            problems.append("%s: sol ok büyütmede önceki görsele geçmiyor" % hedef)

        page.keyboard.press("Escape")
        page.wait_for_timeout(250)
        if not page.evaluate("document.getElementById('lightbox').hidden"):
            problems.append("%s: Esc büyütmeyi kapatmıyor" % hedef)
        if page.evaluate("document.body.style.overflow"):
            problems.append("%s: büyütme kapanınca sayfa kaydırması açılmıyor" % hedef)
        odak = page.evaluate("document.activeElement ? document.activeElement.getAttribute('aria-label') : ''")
        if odak != "Galeri görseli 1 büyüt":
            problems.append("%s: büyütme kapanınca odak galeri düğmesine dönmüyor (%s)" % (hedef, odak))
    finally:
        page.close()


def check_nojs(browser, problems):
    """JavaScript kapalıyken de oyun adları, açıklamalar ve indirme bağlantıları görünmeli."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    oyunlar = data.get("oyunlar", [])
    if not oyunlar:
        problems.append("JS'siz denetim: veri kaynağında oyun yok")
        return

    ctx = browser.new_context(java_script_enabled=False, viewport={"width": 1280, "height": 900})
    page = ctx.new_page()
    try:
        def bak(path):
            page.goto(BASE + path, wait_until="load")
            page.wait_for_timeout(120)
            return page.evaluate(
                """() => ({
                    metin: (document.body.innerText || '').replace(/\\s+/g, ' '),
                    linkler: Array.from(document.querySelectorAll('a[href]')).map(a => a.getAttribute('href')),
                    skeletonGorunur: Array.from(document.querySelectorAll('.skeleton'))
                        .some(el => getComputedStyle(el).display !== 'none')
                })"""
            )

        ana = bak("/")
        for game in oyunlar:
            ad = str(game.get("ad") or "")
            if ad not in ana["metin"]:
                problems.append("JS'siz ana sayfa: '%s' adı görünmüyor" % ad)
            hedef = "oyun/%s/" % game.get("slug")
            if not any(hedef in (link or "") for link in ana["linkler"]):
                problems.append("JS'siz ana sayfa: '%s' sayfasına bağlantı yok" % ad)
            kisa = str(game.get("kisa") or "")
            if kisa and kisa[:40] not in ana["metin"]:
                problems.append("JS'siz ana sayfa: '%s' açıklaması görünmüyor" % ad)

        yamalar = bak("/yamalar.html")
        for game in oyunlar:
            for patch in game.get("yamalar", []):
                dosya = str(patch.get("dosya") or "")
                if dosya and dosya not in yamalar["metin"]:
                    problems.append("JS'siz yamalar sayfası: '%s' paketi görünmüyor" % dosya)
                hedef = "indir/%s/%s/" % (game.get("slug"), patch.get("slug"))
                if not any(hedef in (link or "") for link in yamalar["linkler"]):
                    problems.append("JS'siz yamalar sayfası: '%s' indirme sayfasına bağlantı yok" % dosya)

        for game in oyunlar:
            slug = str(game.get("slug") or "")
            detay = bak("/oyun/%s/" % slug)
            if str(game.get("ad") or "") not in detay["metin"]:
                problems.append("JS'siz oyun sayfası %s: oyun adı yok" % slug)
            aciklama = " ".join(game.get("aciklama") or [])
            if aciklama and aciklama[:60] not in detay["metin"]:
                problems.append("JS'siz oyun sayfası %s: açıklama yok" % slug)
            for patch in game.get("yamalar", []):
                hedef = "indir/%s/%s" % (slug, patch.get("slug"))
                if not any(hedef in (link or "") for link in detay["linkler"]):
                    problems.append(
                        "JS'siz oyun sayfası %s: '%s' indirme bağlantısı yok" % (slug, patch.get("slug"))
                    )
            if detay["skeletonGorunur"]:
                problems.append("JS'siz oyun sayfası %s: iskelet yükleniyor olarak kaldı" % slug)

        for game in oyunlar:
            for patch in game.get("yamalar", []):
                sayfa = bak("/indir/%s/%s/" % (game.get("slug"), patch.get("slug")))
                yol = str(patch.get("yol") or "")
                if yol and not any(yol in (link or "") for link in sayfa["linkler"]):
                    problems.append(
                        "JS'siz indirme sayfası %s/%s: doğrudan dosya bağlantısı yok"
                        % (game.get("slug"), patch.get("slug"))
                    )
                adim = (game.get("kurulum") or [""])[0].replace("`", "")
                metin = sayfa["metin"].replace("`", "")
                if adim and adim[:30] not in metin:
                    problems.append(
                        "JS'siz indirme sayfası %s/%s: kurulum adımları yok"
                        % (game.get("slug"), patch.get("slug"))
                    )

        for path in ("/ara.html", "/404.html"):
            sayfa = bak(path)
            if "js-fallback" not in page.content():
                problems.append("%s: JavaScript kapalıyken yönlendirme kutusu yok" % path)
            if sayfa["skeletonGorunur"]:
                problems.append("%s: JavaScript kapalıyken iskelet görünüyor" % path)
            if not any("yamalar.html" in (link or "") for link in sayfa["linkler"]):
                problems.append("%s: JavaScript kapalıyken yamalar bağlantısı yok" % path)

        # JS açıkken no-js sınıfı kalkmalı (iskeletler normal çalışsın).
        ctx2 = browser.new_context(viewport={"width": 1280, "height": 900})
        p2 = ctx2.new_page()
        try:
            p2.goto(BASE + "/", wait_until="networkidle")
            if p2.evaluate("document.documentElement.classList.contains('no-js')"):
                problems.append("JS açıkken html üzerinde 'no-js' sınıfı kaldı")
        finally:
            p2.close()
            ctx2.close()
    finally:
        page.close()
        ctx.close()


CSS_LAYERS = ["temel.css", "duzen.css", "bilesenler.css", "sayfalar.css"]


def check_styles(problems):
    """CSS dört katmana bölünmüş olmalı ve her sayfa doğru sırada yüklemeli."""
    for name in CSS_LAYERS:
        if not (ROOT / "varliklar" / name).is_file():
            problems.append("stil: varliklar/%s yok" % name)
    if (ROOT / "varliklar" / "stil.css").exists():
        problems.append("stil: eski varliklar/stil.css hâlâ duruyor")

    for path in sorted(ROOT.rglob("*.html")):
        rel = path.relative_to(ROOT)
        if "taslaklar" in rel.parts or "araclar" in rel.parts:
            continue
        metin = path.read_text(encoding="utf-8")
        if not re.match(r"\s*(<!doctype html|<html)", metin, re.I):
            continue
        if re.search(r"stil\.css", metin):
            problems.append("%s: hâlâ stil.css bağlantısı var" % rel.as_posix())
            continue
        hrefs = re.findall(r'<link rel="stylesheet" href="([^"]+)"', metin)
        bizim = [h.rsplit("/", 1)[-1] for h in hrefs if h.rsplit("/", 1)[-1] in CSS_LAYERS]
        if bizim != CSS_LAYERS:
            problems.append(
                "%s: CSS katmanları eksik/yanlış sırada (%s)" % (rel.as_posix(), bizim)
            )


def check_keyboard(browser, problems):
    """Klavye: atla bağlantısı, görünür odak, kart sırası, arama ve SHA özeti."""
    page = browser.new_page(viewport={"width": 1280, "height": 900})
    try:
        page.goto(BASE + "/", wait_until="networkidle")
        page.evaluate("document.activeElement && document.activeElement.blur()")
        page.keyboard.press("Tab")
        ilk = page.evaluate(
            """() => {
                const a = document.activeElement;
                const s = getComputedStyle(a);
                const r = a.getBoundingClientRect();
                return {
                    sinif: String(a.className || ''),
                    gorunur: s.visibility !== 'hidden' && s.display !== 'none' && r.left >= 0 && r.width > 0,
                    cerceve: s.outlineStyle !== 'none' && s.outlineWidth !== '0px'
                };
            }"""
        )
        if "skip-link" not in ilk["sinif"]:
            problems.append("klavye: ilk Tab atla bağlantısına gitmiyor (%s)" % ilk["sinif"])
        elif not ilk["gorunur"]:
            problems.append("klavye: atla bağlantısı odakta görünmüyor")
        elif not ilk["cerceve"]:
            problems.append("klavye: atla bağlantısında görünür odak halkası yok")

        page.keyboard.press("Enter")
        page.wait_for_timeout(200)
        hedef = page.evaluate(
            """() => {
                const m = document.getElementById('main');
                return { odak: !!m && document.activeElement === m, hash: location.hash };
            }"""
        )
        if not hedef["odak"]:
            problems.append("klavye: atla bağlantısı içeriğe odak taşımıyor (%s)" % hedef["hash"])

        # İlk on iki odaklanabilir öğede görünür halka olmalı.
        page.goto(BASE + "/", wait_until="networkidle")
        page.evaluate("document.activeElement && document.activeElement.blur()")
        halkasiz = []
        for _ in range(12):
            page.keyboard.press("Tab")
            bilgi = page.evaluate(
                """() => {
                    const a = document.activeElement;
                    if (!a || a === document.body) return null;
                    const s = getComputedStyle(a);
                    const kutu = a.closest('.searchbox');
                    const ks = kutu ? getComputedStyle(kutu) : null;
                    return {
                        etiket: a.tagName.toLowerCase() + '.' + String(a.className || ''),
                        halka: (s.outlineStyle !== 'none' && s.outlineWidth !== '0px') ||
                               s.boxShadow !== 'none' ||
                               (ks ? ks.boxShadow !== 'none' : false)
                    };
                }"""
            )
            if bilgi and not bilgi["halka"]:
                halkasiz.append(bilgi["etiket"])
        if halkasiz:
            problems.append("klavye: görünür odak halkası olmayan öğeler: %s" % ", ".join(halkasiz))

        # Kart sırası ok tuşlarıyla kayar.
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(250)
        once = page.evaluate("document.getElementById('cardlist').scrollLeft")
        page.focus("#cardlist")
        page.keyboard.press("ArrowRight")
        page.wait_for_timeout(700)
        sonra = page.evaluate("document.getElementById('cardlist').scrollLeft")
        if sonra <= once:
            problems.append("klavye: kart sırası sağ okla kaymıyor (%s → %s)" % (once, sonra))

        # Arama önerileri ok tuşlarıyla gezilir, Esc odağı girdiye döndürür.
        page.evaluate("document.activeElement && document.activeElement.blur()")
        page.fill(".searchbox input", "mind")
        page.wait_for_timeout(600)
        if not page.evaluate("document.querySelector('.search-suggest').classList.contains('visible')"):
            problems.append("klavye: arama önerileri açılmıyor")
        else:
            page.keyboard.press("ArrowDown")
            page.wait_for_timeout(150)
            odak = page.evaluate(
                """() => {
                    const a = document.activeElement;
                    return {
                        icerde: !!(a && a.closest && a.closest('.search-suggest')),
                        metin: (a ? a.textContent : '').trim().slice(0, 40)
                    };
                }"""
            )
            if not odak["icerde"]:
                problems.append("klavye: aşağı ok arama önerisine odak taşımıyor")
            page.keyboard.press("Escape")
            page.wait_for_timeout(150)
            geri = page.evaluate(
                """() => ({
                    odak: document.activeElement === document.querySelector('.searchbox input'),
                    gizli: !document.querySelector('.search-suggest').classList.contains('visible')
                })"""
            )
            if not geri["odak"] or not geri["gizli"]:
                problems.append("klavye: Esc aramayı kapatıp odağı girdiye döndürmüyor")

        # SHA özeti Enter ile açılıp kapanır.
        page.goto(BASE + "/indir/scp-containment-breach/scp-cb-turkce-yama/", wait_until="networkidle")
        page.wait_for_timeout(300)
        page.locator(".hash-ozet").scroll_into_view_if_needed()
        page.focus(".hash-ozet")
        page.keyboard.press("Enter")
        page.wait_for_timeout(200)
        if not page.evaluate("document.querySelector('.hash-panel').open"):
            problems.append("klavye: SHA özeti Enter ile açılmıyor")
        page.keyboard.press("Enter")
        page.wait_for_timeout(200)
        if page.evaluate("document.querySelector('.hash-panel').open"):
            problems.append("klavye: SHA özeti Enter ile kapanmıyor")

        # Detay sayfasında atla bağlantısı #detail-root'a odak taşır.
        page.goto(BASE + "/oyun/scp-containment-breach/", wait_until="networkidle")
        page.evaluate("document.activeElement && document.activeElement.blur()")
        page.keyboard.press("Tab")
        page.keyboard.press("Enter")
        page.wait_for_timeout(200)
        detay = page.evaluate(
            """() => {
                const m = document.getElementById('detail-root');
                return { odak: !!m && document.activeElement === m, hash: location.hash };
            }"""
        )
        if not detay["odak"]:
            problems.append("klavye: detay sayfasında atla bağlantısı #detail-root'a odak taşımıyor (%s)" % detay["hash"])
    finally:
        page.close()


def _hex_lum(value):
    value = value.lstrip("#")
    if len(value) == 3:
        value = "".join(c * 2 for c in value)
    parts = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]

    def kanal(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    r, g, b = (kanal(c) for c in parts)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def _contrast(a, b):
    la, lb = _hex_lum(a), _hex_lum(b)
    if la < lb:
        la, lb = lb, la
    return (la + 0.05) / (lb + 0.05)


def check_a11y(browser, problems):
    """Kontrast, alt metinleri, başlık sırası ve erişilebilir adlar."""
    # 1) Renk belirteçleri: metin/panel eşleşmeleri WCAG AA'yı geçmeli.
    temel = (ROOT / "varliklar" / "temel.css").read_text(encoding="utf-8")
    root = temel[:temel.find("}")]
    tokens = dict(re.findall(r"--([a-z0-9-]+):\s*(#[0-9a-fA-F]{3,8})", root))
    ciftler = [
        ("text", "bg"), ("text", "panel"), ("text-body", "bg"), ("text-body", "panel"),
        ("text-soft-3", "panel"), ("muted", "bg"), ("muted", "panel"),
        ("muted-2", "bg"), ("nav-text", "bg-deep"), ("placeholder", "input-bg"),
        ("accent", "bg"), ("accent", "panel"), ("accent-soft", "panel"),
        ("on-accent", "accent"), ("primary-text", "primary-1"), ("primary-text", "primary-2"),
        ("ok-text-2", "ok-bg"), ("bad-text-2", "bad-bg"),
    ]
    for fg, bg in ciftler:
        if fg not in tokens or bg not in tokens:
            problems.append("erişilebilirlik: %s/%s belirteci bulunamadı" % (fg, bg))
            continue
        oran = _contrast(tokens[fg], tokens[bg])
        if oran < 4.5:
            problems.append(
                "erişilebilirlik: %s üzerinde %s kontrastı %.2f (en az 4.5 olmalı)"
                % (bg, fg, oran)
            )

    page = browser.new_page(viewport={"width": 1440, "height": 900})
    try:
        for path in ("/", "/yamalar.html", "/oyun/scp-containment-breach/",
                     "/indir/scp-containment-breach/scp-cb-turkce-yama/",
                     "/ara.html", "/destek.html", "/kurulum.html", "/hakkinda.html",
                     "/blog/", "/404.html"):
            page.goto(BASE + path, wait_until="networkidle")
            page.wait_for_timeout(300)
            rapor = page.evaluate(
                """() => {
                    const gorunur = (el) => {
                        const s = getComputedStyle(el);
                        const r = el.getBoundingClientRect();
                        return s.display !== 'none' && s.visibility !== 'hidden'
                            && !el.closest('[hidden]') && (r.width > 0 || r.height > 0);
                    };
                    // Alt özniteliği hiç olmayan görseller (boş alt süsleme içindir).
                    const altsiz = [];
                    document.querySelectorAll('img').forEach((img) => {
                        if (!gorunur(img)) return;
                        if (!img.hasAttribute('alt')) altsiz.push(img.getAttribute('src') || '');
                    });
                    // Başlık sırası: tek h1, atlanan seviye yok.
                    const basliklar = Array.from(document.querySelectorAll('h1,h2,h3,h4,h5,h6'))
                        .filter(gorunur).map((h) => Number(h.tagName[1]));
                    const h1 = basliklar.filter((n) => n === 1).length;
                    const atlama = [];
                    for (let i = 1; i < basliklar.length; i++) {
                        if (basliklar[i] - basliklar[i - 1] > 1) atlama.push(basliklar[i - 1] + '→' + basliklar[i]);
                    }
                    // Paragraf içi bağlantılar altı çizili olmalı (yalnızca renk yetmez).
                    const altcizgisiz = [];
                    document.querySelectorAll('p a[href]').forEach((a) => {
                        if (!gorunur(a)) return;
                        const s = getComputedStyle(a);
                        if (s.textDecorationLine.indexOf('underline') === -1) {
                            altcizgisiz.push((a.textContent || '').trim().slice(0, 30));
                        }
                    });
                    // Erişilebilir adı olmayan düğme/bağlantı.
                    const adsiz = [];
                    document.querySelectorAll('button, a[href]').forEach((el) => {
                        if (!gorunur(el)) return;
                        if (el.getAttribute('aria-hidden') === 'true' || el.closest('[aria-hidden="true"]')) return;
                        const ad = (el.getAttribute('aria-label') || el.textContent || '').trim();
                        if (!ad) adsiz.push(el.tagName.toLowerCase() + '.' + String(el.className || ''));
                    });
                    return { altsiz, h1, atlama, altcizgisiz, adsiz };
                }"""
            )
            if rapor["altsiz"]:
                problems.append("%s: alt metni eksik görseller: %s" % (path, ", ".join(rapor["altsiz"][:4])))
            if rapor["h1"] != 1:
                problems.append("%s: tam olarak bir h1 olmalı (%d var)" % (path, rapor["h1"]))
            if rapor["atlama"]:
                problems.append("%s: başlık seviyesi atlanıyor (%s)" % (path, ", ".join(rapor["atlama"])))
            if rapor["altcizgisiz"]:
                problems.append("%s: paragraf içi bağlantı altı çizgisiz: %s" % (path, ", ".join(rapor["altcizgisiz"][:4])))
            if rapor["adsiz"]:
                problems.append("%s: erişilebilir adı olmayan öğe: %s" % (path, ", ".join(rapor["adsiz"][:4])))
    finally:
        page.close()


def check_images(problems):
    """WebP yedeği, width/height ve ekran dışı görsellerde lazy yükleme."""
    meta_yolu = ROOT / "veriler" / "gorseller.json"
    if not meta_yolu.is_file():
        problems.append("görsel: veriler/gorseller.json yok (araclar/webp-olustur.py çalıştırılmalı)")
        return
    veri = json.loads(meta_yolu.read_text(encoding="utf-8")).get("gorseller", {})

    for rel, info in veri.items():
        kaynak = ROOT / rel
        if not kaynak.is_file():
            problems.append("görsel: kaynak yok %s" % rel)
            continue
        webp = ROOT / info.get("webp", "")
        if not info.get("webp") or not webp.is_file():
            problems.append("görsel: WebP yedeği yok %s" % rel)
        elif webp.stat().st_size >= kaynak.stat().st_size:
            problems.append("görsel: WebP kaynaktan büyük %s" % rel)
        if not info.get("w") or not info.get("h"):
            problems.append("görsel: boyut kaydı eksik %s" % rel)

    # Statik HTML: her <img> boyutlu, <picture> içinde WebP kaynağı var.
    for path in sorted(ROOT.rglob("*.html")):
        rel = path.relative_to(ROOT)
        if "taslaklar" in rel.parts or "araclar" in rel.parts:
            continue
        metin = path.read_text(encoding="utf-8")
        if not re.match(r"\s*(<!doctype html|<html)", metin, re.I):
            continue
        for etiket in re.findall(r"<img\b[^>]*>", metin):
            if 'src="' not in etiket:
                continue  # JS ile doldurulan yer tutucular (ör. #feature-img)
            if " width=" not in etiket or " height=" not in etiket:
                problems.append("%s: boyutsuz <img> (%s)" % (rel.as_posix(), etiket[:70]))
            if "loading=" not in etiket:
                problems.append("%s: loading özniteliği yok (%s)" % (rel.as_posix(), etiket[:70]))
        pictures = re.findall(r"<picture>.*?</picture>", metin, re.S)
        for blok in pictures:
            if 'type="image/webp"' not in blok:
                problems.append("%s: <picture> içinde WebP kaynağı yok" % rel.as_posix())
            img = re.search(r"<img\b[^>]*>", blok)
            if img and not re.search(r'src="[^"]+\.jpe?g"', img.group(0)):
                problems.append("%s: <picture> yedeği JPEG değil" % rel.as_posix())


def check_images_live(browser, problems):
    page = browser.new_page(viewport={"width": 1440, "height": 900})
    try:
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(500)
        ana = page.evaluate(
            """() => {
                const imgs = Array.from(document.querySelectorAll('.game-card img'));
                return {
                    adet: imgs.length,
                    webp: imgs.filter(i => (i.currentSrc || '').endsWith('.webp')).length,
                    kirik: imgs.filter(i => i.complete && i.naturalWidth === 0).length
                };
            }"""
        )
        if ana["adet"] and ana["webp"] < ana["adet"]:
            problems.append("görsel: ana sayfa kartlarında WebP kullanılmıyor (%d/%d)" % (ana["webp"], ana["adet"]))
        if ana["kirik"]:
            problems.append("görsel: ana sayfada %d kırık görsel var" % ana["kirik"])

        page.goto(BASE + "/oyun/round-and-round-inc/", wait_until="networkidle")
        page.wait_for_timeout(600)
        galeri = page.evaluate(
            """() => {
                const g = document.querySelector('.gallery');
                if (!g) return null;
                const imgs = Array.from(g.querySelectorAll('img'));
                return {
                    adet: imgs.length,
                    webp: imgs.filter(i => (i.currentSrc || '').endsWith('.webp')).length,
                    lazy: imgs.filter(i => i.loading === 'lazy').length,
                    kirik: imgs.filter(i => i.complete && i.naturalWidth === 0).length
                };
            }"""
        )
        if not galeri or not galeri["adet"]:
            problems.append("görsel: galeri görselleri yüklenmedi")
        else:
            if galeri["webp"] < galeri["adet"]:
                problems.append("görsel: galeride WebP kullanılmıyor (%d/%d)" % (galeri["webp"], galeri["adet"]))
            if galeri["lazy"] < galeri["adet"]:
                problems.append("görsel: galeri görselleri lazy değil (%d/%d)" % (galeri["lazy"], galeri["adet"]))
            if galeri["kirik"]:
                problems.append("görsel: galeride %d kırık görsel var" % galeri["kirik"])
    finally:
        page.close()


def check_reduced_motion(browser, problems):
    """Hareket azaltma tercihi: CSS bloğu ve tarayıcıda uygulanması."""
    css = (ROOT / "varliklar" / "sayfalar.css").read_text(encoding="utf-8")
    if "@media (prefers-reduced-motion: reduce)" not in css:
        problems.append("hareket: prefers-reduced-motion bloğu yok")
    else:
        blok = css.split("@media (prefers-reduced-motion: reduce)", 1)[1]
        for gerekli in ("transition: none", "animation: none", "scroll-behavior: auto"):
            if gerekli not in blok:
                problems.append("hareket: azaltma bloğunda '%s' eksik" % gerekli)

    page = browser.new_page(viewport={"width": 1440, "height": 900})
    try:
        page.emulate_media(reduced_motion="reduce")
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(400)
        deger = page.evaluate(
            """() => {
                const kart = document.querySelector('.game-card');
                return {
                    kaydirma: getComputedStyle(document.documentElement).scrollBehavior,
                    gecis: kart ? getComputedStyle(kart).transitionDuration : null,
                    medya: matchMedia('(prefers-reduced-motion: reduce)').matches
                };
            }"""
        )
        if not deger["medya"]:
            problems.append("hareket: tarayıcı azaltma tercihi uygulanmadı")
        if deger["kaydirma"] != "auto":
            problems.append("hareket: html scroll-behavior 'auto' değil (%s)" % deger["kaydirma"])
        if deger["gecis"] not in (None, "0s"):
            problems.append("hareket: kart geçişi kapalı değil (%s)" % deger["gecis"])

        if page.locator(".game-card").count():
            page.hover(".game-card")
            page.wait_for_timeout(120)
            transform = page.evaluate(
                "() => { const e = document.querySelector('.card-art'); return e ? getComputedStyle(e).transform : null; }"
            )
            if transform not in (None, "none"):
                problems.append("hareket: hover yakınlaştırması kapanmadı (%s)" % transform)
    finally:
        page.close()


def check_404(browser, problems):
    """Bilinmeyen yol gerçek 404 durumu ve yardımcı 404 sayfası döndürmeli."""
    yol = "/olmayan-sayfa-kontrol"
    try:
        with urllib.request.urlopen(BASE + yol, timeout=10) as yanit:
            problems.append("404: bilinmeyen yol %s durumu döndürdü" % yanit.status)
            govde = yanit.read().decode("utf-8", "replace")
    except urllib.error.HTTPError as hata:
        if hata.code != 404:
            problems.append("404: bilinmeyen yol %s durumu döndürdü" % hata.code)
        govde = hata.read().decode("utf-8", "replace")
    except Exception as hata:  # noqa: BLE001 - ağ hatası da sorundur
        problems.append("404: bilinmeyen yol isteği başarısız (%s)" % hata)
        return

    if "Bu sayfa bulunamadı" not in govde:
        problems.append("404: sayfada 'Bu sayfa bulunamadı' başlığı yok")
    if 'name="robots" content="noindex' not in govde:
        problems.append("404: noindex meta etiketi yok")
    if govde.count("<h1") != 1:
        problems.append("404: sayfada tek h1 yok")

    page = browser.new_page(viewport={"width": 360, "height": 900})
    try:
        page.goto(BASE + yol, wait_until="networkidle")
        page.wait_for_timeout(600)
        bilgi = page.evaluate(
            """() => {
                const kartlar = document.querySelectorAll('#nf-list .game-card');
                return {
                    kart: kartlar.length,
                    arama: !!document.querySelector('.nf-search input[name="q"]'),
                    tasma: Math.max(document.documentElement.scrollWidth, document.body.scrollWidth)
                        - document.documentElement.clientWidth
                };
            }"""
        )
        if not bilgi["arama"]:
            problems.append("404: arama kutusu yok")
        if bilgi["kart"] < 3:
            problems.append("404: popüler oyun önerileri yüklenmedi (%d kart)" % bilgi["kart"])
        if bilgi["tasma"] > 1:
            problems.append("404: 360 px'te yatay taşma %d px" % bilgi["tasma"])
    finally:
        page.close()


def check_search(browser, problems):
    """Arama Türkçe karakterlerden bağımsız eşleşmeli; sonuçsuz durum görünmeli."""
    page = browser.new_page(viewport={"width": 1280, "height": 900})
    try:
        def ara(terim):
            page.goto(BASE + "/ara.html?q=" + urllib.parse.quote(terim), wait_until="networkidle")
            page.wait_for_timeout(500)
            return page.evaluate(
                """() => ({
                    adet: document.querySelectorAll('#search-results .search-result').length,
                    basliklar: Array.from(document.querySelectorAll('#search-results .search-result-title'))
                        .map(n => n.textContent.trim()).slice(0, 3),
                    meta: (document.getElementById('result-meta') || {}).textContent || '',
                    durum: !!document.querySelector('#search-results .state-box')
                })"""
            )

        # Büyük/küçük harf ve ASCII karşılıkları aynı sonucu vermeli.
        ciftler = [
            ("i have", "I Have No Mouth, and I Must Scream"),
            ("I HAVE", "I Have No Mouth, and I Must Scream"),
            ("kabus", "I Have No Mouth, and I Must Scream"),
            ("kâbus", "I Have No Mouth, and I Must Scream"),
            ("kapidan", "Round and Round Inc."),
            ("KAPIDAN", "Round and Round Inc."),
            ("tarama", "Mind Scanners"),
        ]
        for terim, beklenen in ciftler:
            sonuc = ara(terim)
            if not sonuc["adet"]:
                problems.append("arama: '%s' için sonuç yok" % terim)
                continue
            if not any(beklenen in b for b in sonuc["basliklar"]):
                problems.append(
                    "arama: '%s' beklenen kaydı bulamadı (%s)" % (terim, "; ".join(sonuc["basliklar"]))
                )

        bos = ara("zzzz-olmayan-kayit")
        if bos["adet"]:
            problems.append("arama: sonuçsuz terimde %d sonuç listelendi" % bos["adet"])
        if not bos["durum"]:
            problems.append("arama: sonuçsuz durumda 'Sonuç bulunamadı' kutusu yok")
        if "0 sonuç" not in bos["meta"]:
            problems.append("arama: sonuçsuz durumda meta '0 sonuç' yazmıyor (%s)" % bos["meta"])

        # Üst arama önerileri de aynı sadeleştirmeyi kullanmalı.
        page.goto(BASE + "/", wait_until="networkidle")
        page.wait_for_timeout(400)
        kutu = page.locator(".searchbox input[name='q']").first
        kutu.click()
        kutu.type("kabus", delay=40)
        page.wait_for_timeout(700)
        oneriler = page.evaluate(
            """() => Array.from(document.querySelectorAll('.search-suggest .search-result-title'))
                .map(n => n.textContent.trim()).slice(0, 6)"""
        )
        if not any("I Have No Mouth" in o for o in oneriler):
            problems.append("arama: üst arama önerileri 'kabus' ile eşleşmedi")
    finally:
        page.close()


def _jsonld_nodes(metin):
    """Sayfadaki tüm JSON-LD düğümlerini düz liste olarak döndürür."""
    dugumler = []
    for blok in re.findall(r'<script type="application/ld\+json">(.*?)</script>', metin, re.S):
        try:
            veri = json.loads(blok)
        except ValueError:
            continue
        if isinstance(veri, dict) and "@graph" in veri:
            dugumler.extend(veri["@graph"])
        elif isinstance(veri, list):
            dugumler.extend(veri)
        else:
            dugumler.append(veri)
    return dugumler


def _duz(metin):
    return re.sub(r"\s+", " ", (metin or "")).strip()


def check_related(problems):
    """Breadcrumb yapılandırılmış verisi ve ilgili yazı/oyun bağlantıları."""
    hedefler = []
    hedefler.extend(sorted((ROOT / "oyun").glob("*/index.html")))
    hedefler.extend(path for path in sorted((ROOT / "blog").glob("*/index.html")))
    hedefler.append(ROOT / "blog" / "index.html")

    for path in hedefler:
        rel = path.relative_to(ROOT).as_posix()
        metin = path.read_text(encoding="utf-8")
        crumblar = [n for n in _jsonld_nodes(metin) if n.get("@type") == "BreadcrumbList"]
        if len(crumblar) != 1:
            problems.append("%s: tam bir BreadcrumbList yok (%d)" % (rel, len(crumblar)))
            continue
        maddeler = crumblar[0].get("itemListElement") or []
        konumlar = [int(m.get("position", 0)) for m in maddeler]
        if konumlar != list(range(1, len(maddeler) + 1)):
            problems.append("%s: breadcrumb position sırası bozuk (%s)" % (rel, konumlar))

        canonical = re.search(r'<link rel="canonical" href="([^"]+)"', metin)
        if canonical and maddeler:
            son = str(maddeler[-1].get("item") or "")
            if son and son.rstrip("/") != canonical.group(1).rstrip("/"):
                problems.append("%s: breadcrumb son öğesi canonical ile aynı değil" % rel)

        # Görünen kırıntı ile yapılandırılmış veri adları eşleşmeli.
        gorunen = re.search(r'<nav class="breadcrumb"[^>]*>(.*?)</nav>', metin, re.S)
        if not gorunen:
            problems.append("%s: görünen sayfa yolu (breadcrumb) yok" % rel)
        else:
            adlar = [html_module.unescape(_duz(a)) for a in re.findall(r">([^<>]+)<", gorunen.group(1))]
            adlar = [a for a in adlar if a and a != "/"]
            ld_adlar = [_duz(m.get("name")) for m in maddeler]
            if adlar != ld_adlar:
                problems.append(
                    "%s: görünen kırıntı %s, yapılandırılmış veri %s" % (rel, adlar, ld_adlar)
                )

        # Bağlantılar gerçek dosyaya çıkmalı, kendine dönmemeli.
        for blok in re.findall(
            r'<(?:nav|section) class="(?:blog-ilgili[^"]*|panel ilgili-panel)"[^>]*>(.*?)</(?:nav|section)>',
            metin, re.S,
        ):
            hrefler = re.findall(r'href="([^"]+)"', blok)
            if not hrefler:
                problems.append("%s: ilgili bağlantı bloğu boş" % rel)
            for href in hrefler:
                if href.startswith(("#", "http:", "https:", "mailto:")):
                    continue
                hedef = (path.parent / href).resolve()
                if hedef.is_dir():
                    hedef = hedef / "index.html"
                if not hedef.exists():
                    problems.append("%s: ilgili bağlantı kırık (%s)" % (rel, href))
                if hedef.resolve() == path.resolve():
                    problems.append("%s: ilgili bağlantı sayfanın kendisine dönüyor" % rel)

        # Her oyun sayfası en az bir rehbere, her yazı en az bir oyuna bağlanmalı.
        if rel.startswith("oyun/"):
            if not re.search(r'<section class="panel ilgili-panel">', metin):
                problems.append("%s: ilgili rehber bölümü yok" % rel)
            if not re.search(r'class="ilgili-list"', metin):
                problems.append("%s: ilgili rehber bağlantıları yok" % rel)
        elif rel.startswith("blog/") and rel != "blog/index.html":
            if not re.search(r'<nav class="blog-ilgili" aria-label="İlgili yazılar">', metin):
                problems.append("%s: ilgili yazılar bölümü yok" % rel)


def check_seo(problems):
    """Her sayfada benzersiz title/açıklama, doğru canonical, og:site_name ve favicon."""
    site = "https://yakupakn.github.io/yamalik/"
    skip = {"404.html", "googledaf95a807b2cc74f.html"}
    pages_ = []
    for path in sorted(ROOT.glob("*.html")):
        if path.name not in skip:
            pages_.append(path)
    for base in ("oyun", "indir", "blog"):
        pages_.extend(sorted((ROOT / base).rglob("index.html")))

    def beklenen(path):
        rel = path.relative_to(ROOT).as_posix()
        if rel == "index.html":
            return site
        if path.name == "index.html":
            return site + rel[:-len("index.html")]
        return site + rel

    titles = {}
    descs = {}
    for path in pages_:
        rel = path.relative_to(ROOT).as_posix()
        html = path.read_text(encoding="utf-8")
        title = re.search(r"<title>(.*?)</title>", html, re.S)
        desc = re.search(r'<meta name="description" content="(.*?)"', html, re.S)
        canon = re.search(r'<link rel="canonical" href="(.*?)"', html)
        ogsite = re.search(r'<meta property="og:site_name" content="(.*?)"', html)
        ogtype = re.search(r'<meta property="og:type" content="(.*?)"', html)
        icon = re.search(r'<link rel="icon"[^>]*>', html)

        if not title or not title.group(1).strip():
            problems.append("%s: title yok" % rel)
        else:
            titles.setdefault(title.group(1).strip(), []).append(rel)
        if not desc or not desc.group(1).strip():
            problems.append("%s: açıklama yok" % rel)
        else:
            descs.setdefault(desc.group(1).strip(), []).append(rel)
        if not canon:
            problems.append("%s: canonical yok" % rel)
        elif canon.group(1) != beklenen(path):
            problems.append("%s: canonical yanlış (%s)" % (rel, canon.group(1)))
        if not ogsite:
            problems.append("%s: og:site_name yok" % rel)
        elif ogsite.group(1) != "Yamalık":
            problems.append("%s: og:site_name 'Yamalık' değil (%s)" % (rel, ogsite.group(1)))
        if not icon:
            problems.append("%s: favicon bağlantısı yok" % rel)

        beklenen_tip = "website"
        if rel.startswith("oyun/") or rel == "kurulum.html" or (
            rel.startswith("blog/") and rel != "blog/index.html"
        ):
            beklenen_tip = "article"
        elif rel.startswith("indir/"):
            beklenen_tip = "product"
        if not ogtype:
            problems.append("%s: og:type yok" % rel)
        elif ogtype.group(1) != beklenen_tip:
            problems.append("%s: og:type '%s' değil (%s)" % (rel, beklenen_tip, ogtype.group(1)))

    for title, paths in titles.items():
        if len(paths) > 1:
            problems.append("Aynı title: %s -> %s" % (title, ", ".join(paths)))
    for desc, paths in descs.items():
        if len(paths) > 1:
            problems.append("Aynı açıklama: %s -> %s" % (desc[:50], ", ".join(paths)))

    # Ana sayfadaki WebSite yapısal verisi
    html = (ROOT / "index.html").read_text(encoding="utf-8")
    block = re.search(r'<script type="application/ld\+json">(.*?)</script>', html, re.S)
    if not block:
        problems.append("ana sayfa: JSON-LD yok")
    else:
        try:
            data = json.loads(block.group(1))
        except ValueError as exc:
            problems.append("ana sayfa: JSON-LD çözülemedi (%s)" % exc)
            data = {}
        graph = data.get("@graph") or [data]
        site_node = next((n for n in graph if n.get("@type") == "WebSite"), None)
        if not site_node:
            problems.append("ana sayfa: JSON-LD içinde WebSite yok")
        elif site_node.get("name") != "Yamalık":
            problems.append("ana sayfa: JSON-LD WebSite adı 'Yamalık' değil")


def check_sitemap(problems):
    """sitemap.xml yalnızca gerçek, canonical ve dizine açık sayfaları içermeli."""
    site = "https://yakupakn.github.io/yamalik/"
    sitemap = ROOT / "sitemap.xml"
    if not sitemap.is_file():
        problems.append("sitemap.xml yok")
        return
    xml = sitemap.read_text(encoding="utf-8")
    locs = re.findall(r"<loc>(.*?)</loc>", xml)
    if len(locs) != len(set(locs)):
        problems.append("sitemap.xml: tekrarlanan adres var")

    bugun = datetime.date.today().isoformat()
    for mod in re.findall(r"<lastmod>(.*?)</lastmod>", xml):
        if not re.match(r"^\d{4}-\d{2}-\d{2}$", mod):
            problems.append("sitemap.xml: geçersiz lastmod biçimi (%s)" % mod)
        elif mod > bugun:
            problems.append("sitemap.xml: gelecekteki lastmod (%s)" % mod)

    def dosya(url):
        if not url.startswith(site):
            return None
        rel = url[len(site):]
        if rel == "":
            return ROOT / "index.html"
        if rel.endswith("/"):
            return ROOT / rel / "index.html"
        return ROOT / rel

    def canonical(url):
        path = dosya(url)
        if not path or not path.is_file():
            return None
        html = path.read_text(encoding="utf-8")
        if re.search(r'<meta name="robots" content="[^"]*noindex', html):
            return None
        found = re.search(r'<link rel="canonical" href="(.*?)"', html)
        return found.group(1) if found else None

    for url in locs:
        path = dosya(url)
        if path is None:
            problems.append("sitemap.xml: site dışı adres (%s)" % url)
        elif not path.is_file():
            problems.append("sitemap.xml: sayfa yok (%s)" % url)
        else:
            if canonical(url) is None:
                problems.append("sitemap.xml: noindex/canonical'sız sayfa (%s)" % url)
            elif canonical(url) != url:
                problems.append("sitemap.xml: canonical uyuşmuyor (%s -> %s)" % (url, canonical(url)))

    # Dizine açık her sayfa sitemap'te olmalı
    beklenen = set()
    for path in sorted(ROOT.glob("*.html")):
        if path.name in ("404.html", "detay.html", "googledaf95a807b2cc74f.html"):
            continue
        html = path.read_text(encoding="utf-8")
        if re.search(r'<meta name="robots" content="[^"]*noindex', html):
            continue
        rel = path.relative_to(ROOT).as_posix()
        beklenen.add(site if rel == "index.html" else site + rel)
    for base in ("oyun", "indir", "blog"):
        for path in sorted((ROOT / base).rglob("index.html")):
            rel = path.relative_to(ROOT).as_posix()
            beklenen.add(site + rel[:-len("index.html")])
    for url in sorted(beklenen - set(locs)):
        problems.append("sitemap.xml: eksik sayfa (%s)" % url)


def check_home_text(problems):
    """Ana sayfadaki açıklama ve SSS oyun listesi veri kaynağıyla aynı olmalı."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    names = [g.get("ad", "") for g in data.get("oyunlar", [])]
    html = (ROOT / "index.html").read_text(encoding="utf-8")
    desc = re.search(r'<meta name="description" content="(.*?)"', html, re.S)
    visible = re.search(r"<p>Şu anda (.*?) için çalışmalar bulunuyor", html)
    blocks = re.findall(r'<script type="application/ld\+json">(.*?)</script>', html, re.S)
    faq = ""
    for block in blocks:
        try:
            payload = json.loads(block)
        except ValueError:
            continue
        if payload.get("@type") == "FAQPage":
            for item in payload.get("mainEntity", []):
                if item.get("name") == "Hangi oyunlar için Türkçe yama var?":
                    faq = item.get("acceptedAnswer", {}).get("text", "")
    if not desc:
        problems.append("ana sayfa: açıklama yok")
    if not visible:
        problems.append("ana sayfa: SSS oyun listesi bulunamadı")
    if not faq:
        problems.append("ana sayfa: SSS yapısal verisinde oyun listesi yok")
    for name in names:
        if desc and name not in desc.group(1):
            problems.append("ana sayfa: açıklamada oyun eksik (%s)" % name)
        if visible and name not in visible.group(1):
            problems.append("ana sayfa: görünür SSS'de oyun eksik (%s)" % name)
        if faq and name not in faq:
            problems.append("ana sayfa: SSS yapısal verisinde oyun eksik (%s)" % name)


def check_versions(problems):
    """Yama sürümü ile oyun uyumluluk sürümü karışmamalı."""
    data = json.loads((ROOT / "veriler" / "oyunlar.json").read_text(encoding="utf-8"))
    for game in data.get("oyunlar", []):
        surum = str(game.get("surum") or "")
        uyum = game.get("uyumluluk") or {}
        etiket = str(uyum.get("etiket") or "")
        for patch in game.get("yamalar", []):
            ad = str(patch.get("ad") or "")
            found = re.search(r"\(v([0-9]+\.[0-9.]+)\)", ad)
            if found and surum and found.group(1) != surum and not etiket:
                problems.append(
                    "%s: paket adındaki sürüm yama sürümüyle uyuşmuyor (%s, yama v%s)"
                    % (game.get("slug"), ad, surum)
                )
        if not etiket:
            continue
        detail = ROOT / "oyun" / str(game.get("slug")) / "index.html"
        if not detail.is_file() or etiket not in detail.read_text(encoding="utf-8"):
            problems.append("%s: oyun uyumluluk etiketi detay sayfasında yok (%s)" % (game.get("slug"), etiket))
        for patch in game.get("yamalar", []):
            ad = str(patch.get("ad") or "")
            page = ROOT / "indir" / str(game.get("slug")) / str(patch.get("slug")) / "index.html"
            if not page.is_file():
                continue
            html = page.read_text(encoding="utf-8")
            if etiket not in html:
                problems.append("%s/%s: uyumluluk etiketi indirme sayfasında yok" % (game.get("slug"), patch.get("slug")))
            if re.search(r"\(v[0-9]+\.[0-9.]+\)", ad):
                clean = re.sub(r"\s*\(v[0-9][0-9.]*\)\s*$", "", ad)
                if clean and clean not in html:
                    problems.append("%s/%s: temiz paket adı indirme sayfasında yok (%s)" % (game.get("slug"), patch.get("slug"), clean))


def run(shots=None, update_baseline=False):
    problems = []
    check_styles(problems)
    check_images(problems)
    check_related(problems)
    check_seo(problems)
    check_sitemap(problems)
    check_home_text(problems)
    check_versions(problems)
    base_problems = check_baseline(update=update_baseline)
    problems.extend(base_problems)
    if shots:
        (ROOT / shots).mkdir(parents=True, exist_ok=True)

    server = start_server()
    try:
        with sync_playwright() as p:
            browser = p.chromium.launch()
            page = browser.new_page()
            for path in pages():
                url = BASE + path
                console_errors = []
                page.close()
                page = browser.new_page()
                page.on("console", lambda msg: console_errors.append(msg.text) if msg.type == "error" else None)
                page.on("pageerror", lambda exc: console_errors.append(str(exc)))
                response = page.goto(url, wait_until="networkidle")
                if response is None or response.status >= 400:
                    problems.append("%s açılmadı (HTTP %s)" % (path, response.status if response else "-"))
                page.wait_for_timeout(250)
                html = page.content()
                for link in resolve_links(url, html):
                    if not url_ok(link):
                        problems.append("%s kırık bağlantı: %s" % (path, link))
                bad_images = page.evaluate(
                    """() => Array.from(document.images)
                        .filter(img => img.getAttribute('src') && img.complete && img.naturalWidth === 0)
                        .map(img => img.currentSrc || img.src)"""
                )
                for image in bad_images:
                    problems.append("%s kırık görsel: %s" % (path, image))
                # Bekleme sonrası konsol hataları
                for message in console_errors:
                    problems.append("%s konsol hatası: %s" % (path, message))
                if shots:
                    name = "ana" if path == "/" else path.strip("/").replace("/", "-")
                    page.screenshot(path=str(ROOT / shots / (name + ".png")), full_page=True)

            # Yatay taşma kontrolü
            for width in VIEWPORTS:
                page.set_viewport_size({"width": width, "height": 900})
                for path in pages():
                    page.goto(BASE + path, wait_until="networkidle")
                    page.wait_for_timeout(150)
                    overflow = page.evaluate(
                        "() => Math.max(document.documentElement.scrollWidth, document.body.scrollWidth) - document.documentElement.clientWidth"
                    )
                    if overflow > 1:
                        problems.append("%s %spx yatay taşma: %spx" % (path, width, overflow))
            check_rail(browser, problems)
            check_nav(browser, problems)
            check_filters(browser, problems)
            check_download(browser, problems)
            check_gallery(browser, problems)
            check_nojs(browser, problems)
            check_404(browser, problems)
            check_search(browser, problems)
            check_keyboard(browser, problems)
            check_a11y(browser, problems)
            check_reduced_motion(browser, problems)
            check_images_live(browser, problems)
            browser.close()
    finally:
        server.terminate()
        try:
            server.wait(timeout=5)
        except subprocess.TimeoutExpired:
            server.kill()

    if problems:
        print("\nSORUNLAR (%d):" % len(problems))
        for item in problems:
            print(" -", item)
        return 1
    print("Tüm kontroller geçti (%d sayfa, %s px)." % (len(pages()), ", ".join(map(str, VIEWPORTS))))
    return 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--shots", help="ekran görüntülerini bu klasöre yaz")
    parser.add_argument("--update-baseline", action="store_true")
    args = parser.parse_args()
    raise SystemExit(run(args.shots, args.update_baseline))
