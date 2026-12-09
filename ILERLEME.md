# İlerleme

- Başlangıç saati: 2026-12-09 22:54:42
- Dal: `yenileme`
- Başlangıç etiketi: `baslangic`

## Adım 01 — Proje incelemesi

Yapılan iş: Proje yapısı, statik sayfalar, üretim betikleri ve JavaScript'in
ürettiği bölümler incelendi.

### Sayfalar

- Elle yazılan kök sayfalar: `index.html`, `yamalar.html`, `ara.html`,
  `hakkinda.html`, `kurulum.html`, `404.html`, `detay.html` (eski bağlantı
  yönlendirmesi).
- `dizin-olustur.ps1` tarafından üretilen sayfalar:
  `oyun/<slug>/index.html`, `indir/<slug>/<paket>/index.html`,
  `blog/index.html`, `blog/<yazi>/index.html`, `destek.html`.
- Betik ayrıca `veriler/oyunlar.json`, `veriler/arama.json`,
  `veriler/blog.json`, `sitemap.xml`, `robots.txt` ve `feed.xml` üretir.
- `index.html` ve `yamalar.html` elle yazılan kabuklardır; betik yalnızca
  `<!--KARTLAR-START-->`, `<!--YAMALAR-START-->` ve sayaç işaretleri arasını
  günceller.

### JavaScript'in ürettiği bölümler (`varliklar/site.js`)

- Ana sayfa: öne çıkan oyun, filtre çubuğu, oyun kartları (JS açıksa yeniden
  çizilir; statik kartlar JS kapalıyken de görünür).
- Yamalar sayfası: filtre çubuğu ve paket grupları.
- Oyun detayı: galeri + lightbox, uyumluluk paneli, Tükçe destek paneli,
  ilgili oyunlar.
- İndirme sayfası: dosya bilgisi, SHA-256 paneli, indirme akışı.
- Arama sayfası, blog listesi/yazısı, 404 önerileri.
- Üst menüye "Destek" bağlantısı JS ile eklenir; arama kutusu canlı öneri
  üretir.

### Üretim betikleri

- `dizin-olustur.ps1` (PowerShell): oyun ve blog JSON'larını tarar, sayfaları,
  veri dosyalarını ve site haritasını üretir.
- `sunucu.py`: güvenli yerel önizleme sunucusu.
- `cember-dondur.py`: oyun kataloğu döndürme yardımcısı.
- `Yamalik/`: ayrı masaüstü kurulum uygulaması (site üretimiyle ilgisiz).

### Test durumu

Proje incelendi; henüz kontrol betiği yok (Adım 02'de eklenecek).
