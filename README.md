# Yamalık — Türkçe Yama Merkezi

Oyunlar için hazırlanmış gayriresmî Türkçe yamaları tek yerde toplayan, klasör
tabanlı bir site. İçerik oyun klasörlerinde durur; `dizin-olustur.ps1` bu
klasörleri tarayıp JSON verisi üretir, sayfalar da bu JSON ile çalışır.

## Sayfalar

| Adres | Açıklama |
| --- | --- |
| `/` (`index.html`) | Mağaza: öne çıkan oyun, tüm oyun kartları |
| `/yamalar.html` | Tüm indirme paketleri; her satır indirme sayfasına gider |
| `/ara.html` | Oyun, tür veya yama adına göre arama |
| `/hakkinda.html` | Site, klasör yapısı, güvenlik ve lisans bilgileri |
| `/blog/` | Blog listesi |
| `/blog/<yazi>/` | Blog yazısı |
| `/oyun/<slug>/` | Oyun detayı: açıklama, galeri, kurulum, değişiklik günlüğü |
| `/indir/<slug>/<paket>/` | İndirme sayfası: dosya bilgisi, doğrulama, indirme, reklam alanı |

Eski `detay.html?oyun=<slug>` bağlantıları `/oyun/<slug>/` adresine yönlenir.
`oyun/`, `indir/` ve `blog/` altındaki sayfalar `dizin-olustur.ps1` tarafından
üretilir; elle düzenlenmez.

## Klasör yapısı

```text
oyunlar/
  scp-containment-breach/
    oyun.json          açıklama, özellikler, kurulum adımları, notlar
    kapak.jpg          kart ve detay kapağı
    galeri/            1.jpg, 2.jpg, 3.jpg ... (+ üretilen .webp kopyaları)
    yamalar/           yerel kopyalar (git'e girmez, Releases'te yayınlanır)
  mind-scanners/
    ...
blogu/
  <yazi>/
    yazi.json          baslik, tarih, ozet, etiketler, icerik
    kapak.jpg          isteğe bağlı kapak
sablonlar/
  sayfa.html           üretilen sayfaların ortak kabuğu
varliklar/
  temel.css            renk, yazı tipi ve ölçü değişkenleri
  duzen.css            üst menü, hero, alt bilgi
  bilesenler.css       kart, düğme, panel, galeri
  sayfalar.css         sayfa düzenleri + responsive kurallar (en sonda)
  destek.css, destek-ek.css   destek sayfasına özel kurallar
  site.js              JSON verisini güvenli DOM API'leriyle işler
  fontlar/             Manrope (self-hosted, OFL)
veriler/
  oyunlar.json         üretilen oyun dizini
  arama.json           üretilen arama dizini
  blog.json            üretilen blog dizini
  gorseller.json       görsel boyutları ve WebP yolları (üretilir)
oyun/  indir/  blog/   üretilen statik sayfalar
tests/
  kontrol.py           Playwright tabanlı kontrol betiği
  baslangic-indirmeler.json   indirme adresi/SHA-256 başlangıç kaydı
  ekran/               adım adım tam sayfa ekran görüntüleri
araclar/
  webp-olustur.py      JPEG görsellerden WebP kopyası üretir
  blog-kapak.py        blog yazıları için sosyal paylaşım kapağı üretir
  kapak-uretici.html   kapak tasarım motoru (tarayıcıda önizleme)
  kapak-ayarlari.json  yazı bazında kapak başlığı/kategori/varyasyon
  kapak-fontlar/       kapak üretiminde kullanılan yerel yazı tipleri
dizin-olustur.ps1      klasör tarayıcı / sayfa ve JSON üretici
sunucu.py              yerel önizleme sunucusu
```

### Yeni oyun ekleme

1. `oyunlar/` altında küçük harfli, tireli bir klasör aç: `oyunlar/yeni-oyun/`.
   Klasör adı aynı zamanda sayfa adresi olur (`/oyun/yeni-oyun/`).
2. İçine `oyun.json`, `kapak.jpg` (4:5 dikey önerilir), `galeri/` ve
   `yamalar/` ekle. Galeriye en az bir görsel koy; dosya adlarını
   `1.jpg`, `2.jpg` gibi sıralı tut.
3. `oyun.json` içinde en az `ad` alanı bulunsun. Zorunlu alanlar:

   ```json
   {
     "ad": "Oyunun Adı",
     "slug": "yeni-oyun",
     "kisa": "Kart ve meta açıklamasında görünen tek cümle.",
     "turler": ["Macera"],
     "gelistirici": "Stüdyo",
     "cikis": "2020",
     "surum": "1.0.0",
     "etiket": "PC (Steam)"
   }
   ```

   `slug` klasör adıyla aynı olmalı (küçük harf, tire, Türkçe karakter yok).
   İsteğe bağlı alanlar: `kisa`, `gelistirici`, `cikis`, `turler`,
   `aciklama`, `ozellikler`, `kurulum`, `notlar`, `istatistikler`, `surum`,
   `uyumluluk` (`surum`, `platform`, `uyari`), `degisiklikler`,
   `yamaAdlari`, `yamaAciklamalari`, `oneCikanYama`, `gizliYamalar`,
   `hariciYamalar`.
   `degisiklikler` her kaydında `surum`, `tarih` ve `maddeler` alanlarını taşır.
4. Yama dosyalarını `yamalar/` altına koy (depoya girmez) ve yayınlandıktan
   sonra `hariciYamalar` içinde adres + SHA-256 ile eşle. Birden fazla paket
   varsa `yamaAdlari` / `yamaAciklamalari` ile görünen adları belirle.
5. Yeni oyunu dizine ekle, sonra görselleri WebP'ye çevir (JPEG yedek olarak
   kalır), ardından dizini bir kez daha üret:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\dizin-olustur.ps1
   python araclar/webp-olustur.py
   powershell -ExecutionPolicy Bypass -File .\dizin-olustur.ps1
   ```

   `webp-olustur.py` görsel listesini `veriler/oyunlar.json` üzerinden okur;
   bu yüzden yeni oyunda önce dizin üretilmelidir. Betik
   `veriler/gorseller.json` içine genişlik, yükseklik ve `.webp` yolunu
   yazar; sayfalar `<picture>` ile WebP, `<img>` ile JPEG sunar.
6. Kontrol betiğini çalıştır (aşağıdaki "Kontrol betiği" bölümü). Yeni oyun
   kartı, galerisi, indirme sayfası ve bağlantıları otomatik taranır.

Betik galerideki tüm görselleri ve `yamalar/` içindeki tüm dosyaları otomatik
toplar, boyutlarını hesaplar, JSON dosyalarını ve statik sayfaları UTF-8 olarak
yazar. Görsel veya yama dosyası ekledikten sonra betiği tekrar çalıştırmak
yeterlidir.

7. Kontrol betiğini çalıştır (aşağıdaki "Kontrol betiği" bölümü). Yeni oyun
   kartı, galerisi, indirme sayfası ve bağlantıları otomatik taranır.

Notlar:

- `guncelleme` tarihi elle yazılmaz; `oyun.json` ve oyun klasöründeki içerik
  dosyalarının en yeni değişiklik zamanından hesaplanır. `.webp` kopyaları bu
  hesaba katılmaz.
- Oyun sayfasındaki "İlgili rehberler" ve blog yazısındaki "İlgili oyunlar"
  bağlantıları etiketlere ve slug'lara göre otomatik kurulur; ek alan
  gerekmez.

### Blog yazısı ekleme

1. `blogu/<yazi-slug>/` klasörü aç ve içine `yazi.json` koy.
2. Alanlar: `baslik`, `tarih` (`YYYY-MM-DD`), `ozet`, `etiketler`, `icerik`
   (paragraf dizisi). İsteğe bağlı `kapak.jpg`.
3. Blog kapak görseli yoksa üret:

   ```powershell
   python araclar/blog-kapak.py                       # eksik kapakları yazar
   python araclar/blog-kapak.py --zorla               # hepsini yeniden üretir
   python araclar/blog-kapak.py --zorla --sadece <slug>  # tek kapak
   ```

   Kapaklar `araclar/kapak-uretici.html` içindeki canvas motoruyla üretilir:
   başlığın adresinden türetilen desen, renk, yerleşim ve simgeyle 1200×630
   JPEG çizilir (koyu zemin + yeşil mor turuncu duyuru paleti, kategoriye göre
   ton). Aynı başlık her zaman aynı kapağı verir. `araclar/kapak-ayarlari.json`
   içinde yazı bazında kısa başlık, kategori (`guvenlik`, `rehber`, `yama`,
   `ceviri`, `duyuru`), etiket ve `varyasyon` ayarlanabilir; tanımsız yazılarda
   başlık ve etiketler `yazi.json`'dan alınır. Tasarımı tarayıcıda denemek için
   `araclar/kapak-uretici.html` dosyasını aç.

   Ardından `python araclar/webp-olustur.py` çalıştır; kapaklar da WebP'ye
   çevrilir. Betik Playwright/Chromium kullanır; yazı tipleri
   `araclar/kapak-fontlar/` içindeki yerel WOFF2 dosyalarından yüklenir, bu
   yüzden internet bağlantısı gerekmez.
4. `dizin-olustur.ps1` çalıştır; `/blog/<yazi>/` sayfası ve blog listesi
   kendiliğinden üretilir.

### Yerel sunucu

```powershell
python sunucu.py          # http://127.0.0.1:8000
python sunucu.py 8765     # başka port
```

Ardından `http://127.0.0.1:8000/` adresini aç. JSON dosyaları `fetch` ile
okunduğu için sayfaların `file://` yerine HTTP üzerinden açılması gerekir.

`python -m http.server` yerine `sunucu.py` kullan: varsayılan sunucu `.git/`
gibi gizli dosyaları ve klasör listelerini dışarı verir. `sunucu.py` bunları
404 ile kapatır, bilinmeyen yollarda `404.html` sunar ve güvenlik başlıkları
(`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`) ekler.

## Kontrol betiği

Site değişiklikleri `tests/kontrol.py` ile doğrulanır. Betik kendi yerel
sunucusunu açar, ardından gerçek Chromium'da sayfaları gezer:

```powershell
cd C:\Projeler\yamalik
$env:PYTHONIOENCODING = 'utf-8'
python tests/kontrol.py
```

Gerekenler: Python 3, `playwright` ve Chromium (`playwright install
chromium`). Betik yaklaşık 5–8 dakika sürer.

Denetlenenler:

- **Bağlantılar ve sayfalar:** ana sayfa, yamalar, tüm oyun/indirme/blog
  sayfaları ve statik sayfalar açılıyor mu; kırık iç bağlantı, kırık görsel
  veya konsol hatası var mı.
- **Taşma:** 360, 768 ve 1440 px genişliklerde yatay taşma yok.
- **Kart rayı:** ok düğmeleri, klavye gezinmesi, sürükleyerek kaydırma ve
  uçlarda pasiflik.
- **Menü, filtre, arama:** mobil menü, 5 kategori filtresi, `?q=` araması ve
  Türkçe karakterden bağımsız eşleşme, sonuçsuz durum.
- **İndirme:** doğrudan dosya bağlantısı, SHA-256 özetinin gerçek dosyayla
  eşleşmesi (`tests/baslangic-indirmeler.json`), mobil sabit indirme çubuğu.
- **Galeri ve büyütme:** lightbox, Esc/ok tuşları, odak tuzağı.
- **JavaScript kapalı:** içerik ve doğrudan indirme bağlantıları görünür.
- **Erişilebilirlik:** renk kontrastı, alt metinleri, başlık sırası, tek
  `h1`, görünür odak halkası, `prefers-reduced-motion`.
- **SEO:** benzersiz title/description, canonical, `og:*`, JSON-LD
  (`BreadcrumbList` dâhil), sitemap/robots, `404` ve `detay.html` dışlaması.
- **Görseller:** her `<img>` için boyut ve WebP/JPEG kaynağı, eksik dosya yok.

Faydalı seçenekler:

```powershell
python tests/kontrol.py --shots tests/ekran/yeni   # tam sayfa ekran görüntüleri
python tests/kontrol.py --update-baseline          # indirme SHA-256 kaydını yenile
```

`--shots` verilen klasöre 27 sayfanın tam sayfa PNG'sini yazar; görsel
değişikliği gözle karşılaştırmak için kullanılır. `--update-baseline` yalnızca
yama dosyaları bilinçli olarak güncellendiğinde çalıştırılmalıdır.

Bir adımı bitirmeden önce betik geçmiyorsa commit alınmaz; önce üretici
(`dizin-olustur.ps1`) veya kaynak dosya düzeltilir, üretilen çıktı elle
değiştirilmez.

## Yamaların barındırılması (GitHub Releases)

Yama dosyaları depoda tutulmaz. Her sürüm bir GitHub Release olarak yayınlanır:

- `scp-cb-v1.1.0` — `SCP-CB-Turkce-Yama.zip`, `SCP_Turkce_Gorseller_v2.zip`
- `mind-scanners-v1.0.0` — `Mind-Scanners-Turkce-Yama.zip`, `system_sheet.csv`

`oyun.json` içindeki `hariciYamalar` alanı dosya adını indirme adresine ve
SHA-256 özetine bağlar:

```json
"hariciYamalar": {
  "SCP-CB-Turkce-Yama.zip": {
    "url": "https://github.com/.../releases/download/scp-cb-v1.1.0/SCP-CB-Turkce-Yama.zip",
    "sha256": "..."
  }
}
```

`dizin-olustur.ps1 -Dogrula` her harici adrese HEAD isteği atar ve sonucu JSON'a
yazar. İndirme sayfası "✓ Doğrulandı" rozetini bu sonuçtan gösterir.

`oyunlar/*/yamalar/` yerel kopyalar önizleme için diskte kalabilir; `.gitignore`
sayesinde depoya girmez. Yeni sürüm yüklemek için:

```powershell
gh release create <etiket> <dosya> --title "..." --notes "..."
gh release upload <etiket> <yeni-dosya> --clobber
```

## İndirme sayfası, reklam ve indirme kimliği

- İndirme bağlantısı yalnızca `/indir/<oyun>/<paket>/` sayfasında oluşturulur;
  mağaza, yamalar ve detay sayfalarındaki butonlar bu sayfaya yönlendirir.
- Reklam alanı (`#reklam-alani`) sayfa açılışında gizlidir; yalnızca "İndir"
  butonuna basıldığında görünür. Reklam bir kapı değildir, indirmeyi engellemez.
- Her tıklamada rastgele bir indirme kimliği üretilir. Kimlik sayfada gösterilir
  ve `localStorage` içindeki `yamalik-indirmeler` listesine yazılır.
- İsteğe bağlı analitik: sayfaya `window.YAMALIK_ANALITIK = function (kayit) {}`
  tanımlarsan her indirme bu fonksiyona da iletilir.
- Not: GitHub Releases yanıtı `Content-Disposition` ile dosya adını sabitlediği
  ve CORS başlığı göndermediği için kimlik, indirilen dosyanın adına
  yazılamıyor. Dosya adına kimlik yazmak için aynı kaynaklı bir sunucu veya
  Cloudflare Worker gerekir.

## Güvenlik yaklaşımı

- Site tamamen statiktir: sunucu tarafı kod, veritabanı ve oturum yoktur.
  Bu nedenle SQL enjeksiyonu yüzeyi bulunmaz; form verisi hiçbir sorguya
  gitmez. Kullanıcı girdisi yalnızca arama kutusu ve URL parametreleridir.
- JSON yalnızca veri olarak kullanılır; sayfalar `innerHTML` ile HTML basmaz,
  düğümleri `textContent` ile kurar.
- Markdown bağlantıları (`[metin](adres)`) `SafeHref` / `safeHref` ile
  doğrulanır: yalnızca `http`, `https`, `mailto` ve site içi göreli yollar
  kabul edilir. `javascript:`, `data:`, `vbscript:` ve HTML entity ile
  gizlenmiş şemalar (`java&#115;cript:`) reddedilir ve bağlantı düz metne
  dönüşür.
- Her sayfada `Content-Security-Policy` meta etiketi vardır:
  `default-src 'self'`, `object-src 'none'`, `base-uri 'self'`; betikler
  yalnızca aynı kaynaktan yüklenir, satır içi betikler engellenir. (CSP meta
  üzerinden verildiği için `frame-ancestors` kullanılmaz.)
- Görsel yolları göreli adreslerle sınırlandırılır; `..`, ters bölü, tırnak ve
  dış URL'ler reddedilir. İndirme adresleri yalnızca `https://` veya yerel yol
  olabilir.
- Detay ve indirme sayfaları yalnızca `a-z`, `0-9` ve `-` içeren doğrulanmış
  slug kabul eder.
- Reklam alanı boş bir yer tutucudur; site kendi başına üçüncü taraf betik
  yüklemez.
- Yerel önizleme `sunucu.py` ile yapılır: gizli dosyalar (`.git`, `.env`) ve
  klasör listeleri kapalıdır, yol kaçışları (`..`, `%2e%2e`) reddedilir.

### Bilinen sınırlar

- GitHub Pages özel HTTP başlığı göndermeye izin vermez. Bu yüzden
  `X-Frame-Options` yalnızca yerel önizlemede etkilidir; production'da
  tıklama hırsızlığına (clickjacking) karşı ek koruma için özel alan adı +
  Cloudflare gibi bir katman gerekir.
- `veriler/*.json` dosyaları istemci tarafından okunduğu için herkese açıktır;
  içlerinde gizli bilgi tutulmamalıdır.

## Yamalar

### SCP: Containment Breach

- `SCP-CB-Turkce-Yama.zip` — menü, ayarlar, altyazılar, eşya adları, ölüm
  mesajları ve SCP-294 metinleri. `Turkce\Data` içindeki 5 INI dosyası oyunun
  `Data` klasörüne çıkarılır; harfler bozuk görünürse `ASCII_Yedek\Data`
  içindeki 5 dosya kullanılır.
- `SCP_Turkce_Gorseller_v2.zip` — orijinal çözünürlükte 42 oyun içi belge
  görseli. Dosya adları oyuna hazırdır (`_tr` eki yoktur); görseller doğrudan
  `GFX\items` klasörüne çıkarılır. Eski `SCP_Turkce_Belgeler_Yama.zip` arşivde
  durur, sitede gösterilmez.

### SCP: Containment Breach Multiplayer

- `SCP-MP-Turkce-Yama.zip` — Steam'deki 1.3.05 sürümü için güvenli Türkçe yama.
  Yalnızca serbest metin içeren INI dosyaları ve belge görselleri değiştirilir;
  oyun motoruna, DLL'lere veya exe'ye dokunulmaz. `Turkce\Data` ve
  `Turkce\Loadingscreens` içindeki dosyalar oyunun aynı adlı klasörlerine,
  `Turkce\GFX\items` içindeki 46 belge görseli `GFX\items` klasörüne çıkarılır.
  Menü ve HUD İngilizce kalır. Paket `manifest.json` sayesinde Yamalık aracıyla
  da kurulabilir; ayrıntılar zip içindeki `OKU-BENI.txt` dosyasında.

### Mind Scanners

- `Mind-Scanners-Turkce-Yama.zip` — v1.0.4 için kurulum paketi. Zip içindeki
  `resources.assets` ve `level1` dosyaları oyunun `Mind Scanners_Data`
  klasörüne çıkarılır; ardından Ayarlar > Dil bölümünden Türkçe seçilir.
- `system_sheet.csv` — 5.854 satırlık kaynak çeviri tablosu. `id` ve `en`
  sütunları kaynaktır; Türkçe karşılıklar `tr` sütunundadır. CSV doğrudan
  oyuna kopyalanmaz; uygulanmış hâli kurulum paketindeki iki dosyadır.

## Yasal not

Bu sitedeki indirmeler oyunların tam sürümünü içermez. Yalnızca Türkçe yama
dosyaları paylaşılır; oyunu ayrıca satın almak gerekir. Oyun adları ve kapak
görselleri ilgili hak sahiplerine aittir.

## Lisans ve emeği geçenler

- Oyun: Joonas “Regalis” Rikkonen ve katkıda bulunanlar —
  <https://github.com/Regalis11/scpcb>
- Evren: SCP Wiki — <https://scp-wiki.wikidot.com/>
- Mind Scanners: The Outer Zone
- Türkçe çeviri: Yakup Delil Akın
- Çeviri metinleri CC BY-SA 3.0 ile paylaşılır:
  <https://creativecommons.org/licenses/by-sa/3.0/deed.tr>

Bu site oyun geliştiricileri, yayıncıları veya Steam ile bağlantılı değildir.
Tüm oyun adları ve görselleri ilgili sahiplerine aittir.
