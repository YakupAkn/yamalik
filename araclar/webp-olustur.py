#!/usr/bin/env python3
"""Oyun kapak ve galeri görsellerinden WebP kopyaları üretir.

Kullanım:
    python araclar/webp-olustur.py

Her JPEG için aynı klasörde aynı adlı bir .webp yazar (yoksa veya kaynak
dosyadan eskiyse) ve boyutları veriler/gorseller.json içine kaydeder.
Sayfalar <picture> ile WebP sunar, <img> yedeği JPEG kalır.
"""

import json
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
KAYNAK = ROOT / "veriler" / "oyunlar.json"
CIKTI = ROOT / "veriler" / "gorseller.json"
KALITE = 82
# Galeri görselleri en fazla 1920 px genişlikte gösteriliyor.
AZAMI_GENISLIK = 1920


def resimler():
    data = json.loads(KAYNAK.read_text(encoding="utf-8"))
    yollar = []
    for oyun in data.get("oyunlar", []):
        if oyun.get("kapak"):
            yollar.append(oyun["kapak"])
        for gorsel in oyun.get("galeri") or []:
            yollar.append(gorsel)
    for kapak in sorted((ROOT / "blogu").glob("*/kapak.jpg")):
        yollar.append(kapak.relative_to(ROOT).as_posix())
    return list(dict.fromkeys(yollar))


def main():
    kayit = {}
    uretildi = 0
    for rel in resimler():
        kaynak = ROOT / rel
        if not kaynak.is_file():
            print("ATLANDI (yok):", rel)
            continue
        with Image.open(kaynak) as im:
            im = im.convert("RGB")
            genislik, yukseklik = im.size
            if genislik > AZAMI_GENISLIK:
                yeni_yukseklik = round(yukseklik * AZAMI_GENISLIK / genislik)
                im = im.resize((AZAMI_GENISLIK, yeni_yukseklik), Image.LANCZOS)
                genislik, yukseklik = im.size
            hedef = kaynak.with_suffix(".webp")
            if not hedef.exists() or hedef.stat().st_mtime < kaynak.stat().st_mtime:
                im.save(hedef, "WEBP", quality=KALITE, method=6)
                uretildi += 1
        kayit[rel] = {
            "w": genislik,
            "h": yukseklik,
            "webp": str(hedef.relative_to(ROOT)).replace("\\", "/") if hedef.exists() else "",
        }

    CIKTI.write_text(
        json.dumps({"gorseller": kayit}, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    toplam_jpg = sum((ROOT / r).stat().st_size for r in kayit)
    toplam_webp = sum(
        (ROOT / k["webp"]).stat().st_size for k in kayit.values() if k["webp"]
    )
    print("WebP üretildi:", uretildi, "| kayıt:", len(kayit))
    print(
        "JPEG %.1f MB → WebP %.1f MB"
        % (toplam_jpg / 1048576, toplam_webp / 1048576)
    )


if __name__ == "__main__":
    sys.exit(main())
