#!/usr/bin/env python3
"""Blog yazıları için 1200×630 sosyal paylaşım kapakları üretir.

Kullanım:
    python araclar/blog-kapak.py

Her `blogu/<yazi>/yazi.json` için aynı klasöre `kapak.jpg` yazar. Kapak,
sitendeki koyu zemin + tek amber vurgu paletini kullanır; başlık, tarih ve
ilk etiket görünür. Var olan kapaklar `--zorla` verilmedikçe korunur.
"""

import hashlib
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
BLOG = ROOT / "blogu"
GENISLIK, YUKSEKLIK = 1200, 630

ARKA = (17, 19, 24)
PANEL = (23, 26, 32)
AMBER = (242, 181, 68)
METIN = (244, 245, 247)
SOLUK = (143, 151, 156)

FONT_BOLD = Path(r"C:\Windows\Fonts\segoeuib.ttf")
FONT_NORMAL = Path(r"C:\Windows\Fonts\segoeui.ttf")


def font(yol, boyut):
    if yol.is_file():
        return ImageFont.truetype(str(yol), boyut)
    return ImageFont.load_default()


def renk(hex_deger):
    hex_deger = hex_deger.lstrip("#")
    return tuple(int(hex_deger[i:i + 2], 16) for i in (0, 2, 4))


def karistir(a, b, oran):
    return tuple(round(a[i] + (b[i] - a[i]) * oran) for i in range(3))


def yaz(satir, en, yuk, poz):
    x, y = poz
    bbox = en.getbbox(satir)
    return (x + (GENISLIK - (bbox[2] - bbox[0])) / 2, y)


def sar(baslik, en, azami):
    kelimeler = baslik.split()
    satirlar = []
    satir = ""
    for kelime in kelimeler:
        deneme = (satir + " " + kelime).strip()
        if satir and en.getlength(deneme) > azami:
            satirlar.append(satir)
            satir = kelime
        else:
            satir = deneme
    if satir:
        satirlar.append(satir)
    return satirlar


def kapak_uret(yazi, cikti):
    slug = cikti.parent.name
    tohum = int(hashlib.sha256(slug.encode("utf-8")).hexdigest()[:8], 16)
    aci = tohum % 3

    im = Image.new("RGB", (GENISLIK, YUKSEKLIK), ARKA)
    ciz = ImageDraw.Draw(im)

    # Yumuşak dikey geçiş.
    for y in range(YUKSEKLIK):
        ciz.line([(0, y), (GENISLIK, y)], fill=karistir(ARKA, PANEL, y / YUKSEKLIK))

    # Köşede büyük, yarı saydam halka/diyagonal vurgu.
    vurgu = karistir(ARKA, AMBER, 0.16)
    if aci == 0:
        ciz.ellipse((-260, -300, 520, 480), outline=vurgu, width=42)
        ciz.ellipse((820, 360, 1520, 1060), outline=karistir(ARKA, AMBER, 0.08), width=28)
    elif aci == 1:
        ciz.rounded_rectangle((-160, 430, 420, 980), radius=120, outline=vurgu, width=38)
        ciz.rounded_rectangle((760, -220, 1340, 300), radius=110, outline=karistir(ARKA, AMBER, 0.09), width=30)
    else:
        ciz.polygon([(940, -60), (1320, 120), (1060, 600), (760, 320)], outline=vurgu)
        ciz.ellipse((-120, -160, 300, 260), fill=karistir(ARKA, AMBER, 0.05))

    # Üst şerit: site adı + bölüm.
    etiket_font = font(FONT_BOLD, 26)
    ciz.text((70, 58), "YAMALIK", font=etiket_font, fill=AMBER)
    ciz.text((70 + etiket_font.getlength("YAMALIK") + 16, 58), "BLOG",
             font=etiket_font, fill=SOLUK)
    ciz.line([(70, 110), (GENISLIK - 70, 110)], fill=(43, 50, 60), width=2)

    # Başlık: 2–4 satır, taşarsa punto küçülür.
    baslik = str(yazi.get("baslik") or "").strip()
    boyut = 74
    while boyut > 40:
        baslik_font = font(FONT_BOLD, boyut)
        satirlar = sar(baslik, baslik_font, GENISLIK - 180)
        if len(satirlar) <= 3 and all(
            baslik_font.getlength(s) <= GENISLIK - 180 for s in satirlar
        ):
            break
        boyut -= 4
    satir_yuk = int(boyut * 1.24)
    toplam = len(satirlar) * satir_yuk
    y = 200 + max(0, (250 - toplam) // 2)
    for satir in satirlar:
        bbox = baslik_font.getbbox(satir)
        x = (GENISLIK - (bbox[2] - bbox[0])) / 2
        ciz.text((x, y), satir, font=baslik_font, fill=METIN)
        y += satir_yuk

    # Alt şerit: tarih + ilk etiket.
    alt_font = font(FONT_NORMAL, 30)
    parcalar = []
    tarih = str(yazi.get("tarih") or "")
    if tarih:
        parcalar.append(tarih)
    etiketler = [str(e) for e in (yazi.get("etiketler") or []) if e]
    if etiketler:
        parcalar.append(etiketler[0])
    alt = "  ·  ".join(parcalar)
    if alt:
        bbox = alt_font.getbbox(alt)
        ciz.text(((GENISLIK - (bbox[2] - bbox[0])) / 2, YUKSEKLIK - 96),
                 alt, font=alt_font, fill=SOLUK)

    ciz.rectangle([0, YUKSEKLIK - 6, GENISLIK, YUKSEKLIK], fill=AMBER)
    im.save(cikti, "JPEG", quality=88, optimize=True, progressive=True)


def main():
    zorla = "--zorla" in sys.argv
    bloglar = sorted(p for p in BLOG.glob("*/yazi.json"))
    if not bloglar:
        print("Blog yazısı bulunamadı.")
        return 1
    for yol in bloglar:
        yazi = json.loads(yol.read_text(encoding="utf-8"))
        cikti = yol.parent / "kapak.jpg"
        if cikti.exists() and not zorla:
            print("ATLANDI (var):", cikti.relative_to(ROOT).as_posix())
            continue
        kapak_uret(yazi, cikti)
        print("yazıldı:", cikti.relative_to(ROOT).as_posix())
    return 0


if __name__ == "__main__":
    sys.exit(main())
