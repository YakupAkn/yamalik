#!/usr/bin/env python3
"""Blog yazıları için 1200×630 sosyal paylaşım kapakları üretir.

Kullanım:
    python araclar/blog-kapak.py                # eksik kapakları üretir
    python araclar/blog-kapak.py --zorla        # hepsini yeniden üretir
    python araclar/blog-kapak.py --sadece <slug>

Kapaklar `araclar/kapak-uretici.html` içindeki canvas motoruyla çizilir.
Her yazının başlığı, kategorisi, tarihi ve etiketleri kullanılır; tasarım
başlıktan türetildiği için aynı yazı her zaman aynı kapağı verir. Başlık,
kategori ve varyasyon `araclar/kapak-ayarlari.json` dosyasından özelleştirilir.

Gereksinim: Python 3, playwright ve Chromium (`playwright install chromium`).
"""

import base64
import json
import sys
import threading
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ARACLAR = ROOT / "araclar"
BLOG = ROOT / "blogu"
AYARLAR = ARACLAR / "kapak-ayarlari.json"
GENISLIK, YUKSEKLIK = 1200, 630


class SessizSunucu(SimpleHTTPRequestHandler):
    def log_message(self, *_args):
        pass


def sunucu_baslat():
    handler = partial(SessizSunucu, directory=str(ARACLAR))
    httpd = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    thread = threading.Thread(target=httpd.serve_forever, daemon=True)
    thread.start()
    return httpd


def kategori_bul(yazi, slug):
    metin = " ".join(
        [slug, str(yazi.get("baslik") or "")]
        + [str(e) for e in (yazi.get("etiketler") or [])]
    ).lower()
    if any(k in metin for k in ("virüs", "virus", "defender", "antivirüs", "güvenli", "guvenli")):
        return "guvenlik"
    if any(k in metin for k in ("yayında", "yayin", "duyuru", "güncelleme", "guncelleme", "v2")):
        return "duyuru"
    if "çeviri" in metin or "ceviri" in metin:
        return "ceviri"
    return "rehber"


def kapak_ayari(slug, yazi, ayarlar):
    ayar = ayarlar.get(slug) or {}
    baslik = str(ayar.get("baslik") or yazi.get("baslik") or "").strip()
    kategori = str(ayar.get("kategori") or kategori_bul(yazi, slug))
    etiketler = ayar.get("etiketler")
    if etiketler is None:
        etiketler = [str(e) for e in (yazi.get("etiketler") or []) if e][:3]
    if isinstance(etiketler, str):
        etiketler = [e.strip() for e in etiketler.split(",") if e.strip()]
    return {
        "title": baslik,
        "cat": kategori,
        "date": str(yazi.get("tarih") or ""),
        "tags": ", ".join(str(e) for e in etiketler),
        "variant": int(ayar.get("varyasyon") or 0),
    }


def kapaklari_uret(secilen=None, zorla=False):
    try:
        from playwright.sync_api import sync_playwright
    except ImportError:
        print("Playwright bulunamadı. Kur: pip install playwright && playwright install chromium")
        return 1

    ayarlar = {}
    if AYARLAR.is_file():
        ayarlar = json.loads(AYARLAR.read_text(encoding="utf-8"))

    yazilar = sorted(BLOG.glob("*/yazi.json"))
    if not yazilar:
        print("Blog yazısı bulunamadı.")
        return 1
    if secilen:
        yazilar = [p for p in yazilar if p.parent.name == secilen]
        if not yazilar:
            print("Yazı bulunamadı:", secilen)
            return 1

    httpd = sunucu_baslat()
    adres = "http://127.0.0.1:%d/kapak-uretici.html?api=1" % httpd.server_port
    uretildi = 0
    try:
        with sync_playwright() as pw:
            tarayici = pw.chromium.launch()
            sayfa = tarayici.new_page(viewport={"width": 1400, "height": 900})
            sayfa.goto(adres, wait_until="load")
            sayfa.wait_for_function("typeof window.__kapak === 'function'")
            sayfa.wait_for_function("document.fonts.status === 'loaded'")

            for yol in yazilar:
                yazi = json.loads(yol.read_text(encoding="utf-8"))
                slug = yol.parent.name
                cikti = yol.parent / "kapak.jpg"
                if cikti.exists() and not zorla:
                    print("ATLANDI (var):", cikti.relative_to(ROOT).as_posix())
                    continue

                sonuc = sayfa.evaluate("o => window.__kapak(o)", kapak_ayari(slug, yazi, ayarlar))
                veri = base64.b64decode(sonuc["data"].split(",", 1)[1])
                gecici = cikti.with_suffix(".tmp.jpg")
                gecici.write_bytes(veri)
                with Image.open(gecici) as im:
                    if im.size != (GENISLIK, YUKSEKLIK):
                        raise SystemExit("Beklenmeyen kapak boyutu: %s" % (im.size,))
                    im.convert("RGB").save(cikti, "JPEG", quality=92, optimize=True, progressive=True)
                gecici.unlink(missing_ok=True)

                bilgi = sonuc["info"]
                print(
                    "yazıldı: %s  (desen: %s, yerleşim: %s, simge: %s)"
                    % (
                        cikti.relative_to(ROOT).as_posix(),
                        bilgi.get("pattern"),
                        bilgi.get("layout"),
                        bilgi.get("icon"),
                    )
                )
                uretildi += 1
            tarayici.close()
    finally:
        httpd.shutdown()
        httpd.server_close()

    print("Bitti: %d kapak üretildi." % uretildi)
    return 0


def main():
    argumanlar = sys.argv[1:]
    zorla = "--zorla" in argumanlar
    secilen = None
    if "--sadece" in argumanlar:
        indeks = argumanlar.index("--sadece")
        if indeks + 1 < len(argumanlar):
            secilen = argumanlar[indeks + 1]
    return kapaklari_uret(secilen=secilen, zorla=zorla)


if __name__ == "__main__":
    sys.exit(main())
