# Yamalık — Türkçe Yama Merkezi

Oyunlar için hazırlanmış gayriresmî Türkçe yamaları tek yerde toplayan, klasör
tabanlı bir site. İçerik oyun klasörlerinde durur; `dizin-olustur.ps1` bu
klasörleri tarayıp JSON verisi üretir, sayfalar da bu JSON ile çalışır.

## Sayfalar

| Sayfa | Açıklama |
| --- | --- |
| `index.html` | Mağaza: öne çıkan oyun, tüm oyun kartları |
| `yamalar.html` | Tüm indirme paketleri ve doğrudan indirme bağlantıları |
| `ara.html` | Oyun, tür veya yama adına göre arama |
| `hakkinda.html` | Site, klasör yapısı, güvenlik ve lisans bilgileri |
| `detay.html?oyun=<slug>` | Oyun detayı: açıklama, galeri, kurulum, indirmeler |

## Klasör yapısı

```text
oyunlar/
  scp-containment-breach/
    oyun.json          açıklama, özellikler, kurulum adımları, notlar
    kapak.jpg          kart ve detay kapağı
    galeri/            1.jpg, 2.jpg, 3.jpg ...
    yamalar/           zip, csv ve diğer indirme dosyaları
  mind-scanners/
    ...
varliklar/
  stil.css             ortak görünüm
  site.js              JSON verisini güvenli DOM API'leriyle işler
veriler/
  oyunlar.json         üretilen oyun dizini
  arama.json           üretilen arama dizini
dizin-olustur.ps1      klasör tarayıcı / JSON üretici
```

### Yeni oyun ekleme

1. `oyunlar/` altında küçük harfli, tireli bir klasör aç: `oyunlar/yeni-oyun/`.
2. İçine `oyun.json`, `kapak.jpg`, `galeri/` ve `yamalar/` ekle.
3. `oyun.json` içinde en az `ad` alanı bulunsun. İsteğe bağlı alanlar:
   `etiket`, `kisa`, `gelistirici`, `cikis`, `turler`, `aciklama`,
   `ozellikler`, `kurulum`, `notlar`, `istatistikler`, `surum`,
   `degisiklikler`, `yamaAdlari`, `yamaAciklamalari`, `oneCikanYama`.
   `degisiklikler` her kaydında `surum`, `tarih` ve `maddeler` alanlarını taşır.
4. Dizini yenile:

```powershell
powershell -ExecutionPolicy Bypass -File .\dizin-olustur.ps1
```

Betik galerideki tüm görselleri ve `yamalar/` içindeki tüm dosyaları otomatik
toplar, boyutlarını hesaplar ve JSON dosyalarını UTF-8 olarak yazar. Görsel veya
yama dosyası ekledikten sonra betiği tekrar çalıştırmak yeterlidir.

### Yerel sunucu

```powershell
python -m http.server 8765 --bind 127.0.0.1
```

Ardından `http://127.0.0.1:8765/` adresini aç. JSON dosyaları `fetch` ile
okunduğu için sayfaların `file://` yerine HTTP üzerinden açılması gerekir.

## Güvenlik yaklaşımı

- JSON yalnızca veri olarak kullanılır; sayfalar `innerHTML` ile HTML basmaz,
  düğümleri `textContent` ile kurar.
- Görsel ve indirme yolları göreli adreslerle sınırlandırılır; `..`, ters bölü,
  tırnak ve dış URL'ler reddedilir.
- Detay sayfası yalnızca `a-z`, `0-9` ve `-` içeren doğrulanmış slug kabul eder.
- Site üçüncü taraf betik, reklam veya takip kodu içermez.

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
