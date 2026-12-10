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

## Adım 02 — Playwright kontrol betiği

Yapılan iş: `tests/kontrol.py` eklendi. Ana sayfa, yama listesi, tüm oyun
detayları, tüm indirme sayfaları ve blog sayfalarını açıyor; konsol/sayfa
hatalarını, kırık iç bağlantıları ve görselleri, 360/768/1440 px yatay
taşmayı kontrol ediyor. İndirme adresi ve SHA-256 değerleri
`tests/baslangic-indirmeler.json` dosyasına kaydedilip her koşuda
karşılaştırılıyor.

Değişen dosyalar: `tests/kontrol.py`, `tests/baslangic-indirmeler.json`,
`ILERLEME.md`.

Test sonucu: 27 sayfa, 3 genişlikte geçti; sorun yok.

## Adım 03 — "Önce" ekran görüntüleri

Yapılan iş: 27 sayfanın tam sayfa ekran görüntüsü
`tests/ekran/once/` altına alındı ve ana sayfa gözle kontrol edildi.

Değişen dosyalar: `tests/ekran/once/*.png`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti; görüntüler alındı.

## Adım 04 — Renkleri CSS değişkenlerine taşı

Yapılan iş: `varliklar/stil.css` içindeki tüm ham renk değerleri (`:root`
dışında) CSS değişkenlerine dönüştürüldü. Mevcut temel değişkenler korundu;
yüzey, metin, kenarlık, saydamlık ve gölge için yeni belirteçler eklendi.
Görünüm birebir aynı kaldı.

Değişen dosyalar: `varliklar/stil.css`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti. 27 sayfanın tam sayfa ekran görüntüsü
`tests/ekran/adim04/` altına alındı; `tests/ekran/once/` ile piksel
karşılaştırmasında hiçbir fark yok (0 piksel).

## Adım 05 — Media query ve buton kurallarını birleştir

Yapılan iş: Üç ayrı yerde duran `@media (max-width: 960px / 760px / 460px)`
blokları tek "Responsive" bölümünde birleştirildi; indirme sayfasına ait 960
ve 460 px kuralları da aynı bloklara taşındı. `prefers-reduced-motion` bloğu
responsive bölümün sonuna alındı. Dağınık duran `.btn-lg` kuralı `.btn-sm`
yanına taşındı; böylece tüm buton boyutları tek yerde.

Değişen dosyalar: `varliklar/stil.css`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti. `tests/ekran/adim05/` görüntüleri
`tests/ekran/adim04/` ile piksel karşılaştırmasında farksız (0 piksel).

## Adım 06 — Yeni palet

Yapılan iş: Renk belirteçleri yeni palete geçirildi. Zemin `#111318`, panel
`#171a20`, tek vurgu amber `#f2b544`. Eski Steam mavisi, çift vurgu ve yeşil
düğme tonları kaldırıldı; birincil düğme amber tonlarına, durum renkleri
(ok/hata/uyarı) yumuşak tonlara taşındı. Belirteç bloğu başlıklarla yeniden
düzenlendi. Metin tonları koyu zemin üzerinde okunaklı kontrasta göre seçildi
(gövde metni ~9:1, soluk metin ~5,5:1, amber ~9:1).

Değişen dosyalar: `varliklar/stil.css`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (görsel karşılaştırma yerine gözle bakıldı;
palet değişikliği beklenen fark). Önce/sonra görüntüleri
`tests/ekran/adim06/` altında.

## Adım 07 — Manrope ve yazı ölçeği

Yapılan iş: Manrope değişken yazı tipi projeye alındı
(`varliklar/fontlar/manrope-latin.woff2`, `manrope-latin-ext.woff2`, lisans:
`OFL.txt`). `@font-face` tanımları `stil.css` içine eklendi; yedek yığın
`"Segoe UI", system-ui, -apple-system, Arial, sans-serif`. Yazı ölçeği
belirteç olarak tanımlandı: `--fs-12 / 14 / 16 / 20 / 28 / 40`. Tüm
`font-size` değerleri ve `clamp()` başlıkları bu altı basamağa oturtuldu,
ham piksel değeri kalmadı.

Değişen dosyalar: `varliklar/stil.css`,
`varliklar/fontlar/manrope-latin.woff2`,
`varliklar/fontlar/manrope-latin-ext.woff2`, `varliklar/fontlar/OFL.txt`,
`ILERLEME.md`.

Test sonucu: Kontrol betiği geçti; font yüklendi, taşma yok. Görüntüler
`tests/ekran/adim07/`.

## Adım 08 — Oyun kartı

Yapılan iş: Kart düzeni yenilendi.

- Dikey kapak: `aspect-ratio: 4/5`. Yatay kapak görselleri kırpılmadan
  `object-fit: contain` ile ortalanıyor; arkada aynı görselin bulanık,
  karartılmış kopyası (`card-bg`) dolgu olarak duruyor.
- Oyun adı kart başlığı olarak kaldı; altına yalnızca mevcut `destek`
  verisinden üretilen çeviri durumu satırı geldi (ör. "Türkçe arayüz +
  altyazı"). Veri yoksa satır hiç basılmıyor.
- Etiketler en fazla 3: paket sayısı etiketi varsa türlerden 2 tanesi
  gösteriliyor. Birden fazla paket varsa "2 paket" yazılıyor; tek pakette
  paket etiketi yok. Eski "N indirme" ifadesi kaldırıldı.
- Birden fazla paketli oyunda karttaki "İndir" artık detay sayfasındaki
  paket listesine gidiyor (`oyun/<slug>/#indir`). Bağlantı hedefi hem
  statik üretimde (`dizin-olustur.ps1`) hem JS kart üretiminde
  (`varliklar/site.js`) aynı. Paket listesine `id="indir"` eklendi ve
  yapışkan başlık altında kalmasın diye `scroll-margin-top` verildi.

Değişen dosyalar: `dizin-olustur.ps1`, `varliklar/site.js`,
`varliklar/stil.css`, üretilen sayfalar (`index.html`,
`oyun/*/index.html`, `veriler/*.json`, `feed.xml`, `sitemap.xml`),
`ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 3 genişlik). `node --check
varliklar/site.js` temiz. Görüntüler `tests/ekran/adim08/`.

## Adım 09 — Yatay kaydırmalı oyun sırası

Yapılan iş: Ana sayfadaki oyun kartları yatay kaydırmalı tek sıraya alındı.

- #cardlist kapsayıcısına card-rail sınıfı eklendi. Kapsayıcı
  `display: flex` + `overflow-x: auto` + `scroll-snap-type: x mandatory`
  kullanıyor; her kart `scroll-snap-align: start` ile hizalanıyor.
- Kart genişliği `clamp(258px, 78vw, 340px)`: 360 px'te kart ekranın
  büyük kısmını kaplar, sağda bir sonraki kartın kenarı görünür. Kenar
  boşlukları `scroll-padding-inline` ile hizalandı.
- Dokunmatikte parmakla kaydırma `-webkit-overflow-scrolling: touch` ve
  `overscroll-behavior-x: contain` ile sayfa kaydırmasına taşmadan çalışır.
- Sıra başlığındaki ipucu "kaydırarak gezin, karta tıkla" oldu.
- Diğer sayfalardaki (arama, 404) klasik ızgara düzeni değişmedi; yeni
  `card-rail` yalnızca ana sayfada kullanılıyor.

Değişen dosyalar: varliklar/stil.css, index.html, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). Tarayıcıda
ölçüm: 360 px'te kapsayıcı 332 px, içerik 1187 px (kaydırma etkin, 4 kart);
768 px'te 728/1424; 1440 px'te 1080/1424. Görüntüler tests/ekran/adim09/.

## Adım 10 — Sıra ok butonları

Yapılan iş: Yatay oyun sırasına sol/sağ ok butonları eklendi.

- index.html içinde sıra kapsayıcısı ail-shell oldu; ok butonları
  (ail-prev, ail-next) SVG ok ikonlarıyla bu kabuğun içinde duruyor.
  Butonlar aria-controls="cardlist" ve anlamlı aria-label taşıyor.
- site.js'e `initCardRail` eklendi:
  - oklar bir kart + boşluk kadar yumuşak kaydırıyor;
  - başta "önceki", sonda "sonraki" pasifleşiyor (`disabled`);
  - içerik taşmıyorsa kabuğa `no-overflow` sınıfı ekleniyor ve oklar
    tamamen gizleniyor;
  - pencere yeniden boyutlandığında ve kartlar yeniden çizildiğinde
    (MutationObserver) durum güncelleniyor.
- Liste `tabindex="0"` + `role="region"` ile klavyeyle odaklanabilir;
  odaktayken sol/sağ ok birer kart, Home/End başa/sona kaydırıyor. Odak
  halkası sıra kapsayıcısında görünür.
- Ok butonları temaya uygun: yuvarlak, panel zeminli, üzerine gelince amber.
  Mobilde 36 px'e küçülüyor.

Değişen dosyalar: varliklar/stil.css, varliklar/site.js, index.html,
ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px).
Tarayıcıda ölçüm: 360 px'te kaydırma 855 px; "sonraki" bir tıkla 301 px
kaydırıyor, sonda "sonraki" pasif, başta "önceki" pasif; klavye ile sağ ok
aynı adımı atıyor. 1440 px'te taşma 344 px, ok davranışı aynı. Görüntüler
tests/ekran/adim10/.

## Adım 11 — Fare ile tutup çekme

Yapılan iş: Oyun sırası fare ile tutup çekilerek kaydırılabiliyor.

- site.js initCardRail içine pointer olayları eklendi: yalnızca
  `pointerType === "mouse"` ve sol tuş için çekme başlıyor; dokunmatikte
  yerel kaydırma bozulmuyor.
- 5 px'ten fazla yatay hareket "sürükleme" sayılıyor: `is-dragging` sınıfı
  ekleniyor (`scroll-snap-type: none`, `cursor: grabbing`), sıra fareyi
  takip ediyor.
- Sürükleme bittiğinde kartın bağlantısı açılmıyor: tek seferlik yakalama
  dinleyicisi tıklamayı engelliyor. Sürüklemeden yapılan normal tık oyun
  sayfasını açmaya devam ediyor.
- Kart görsellerinin tarayıcı sürüklemesi kapatıldı (`draggable = false`,
  CSS `-webkit-user-drag: none`); sıra üzerinde metin seçimi kapalı.
- Kontrol betiğine `check_rail` testi eklendi: okların uçlarda pasifleşmesi,
  taşma yoksa gizlenmesi, klavye oku, fare ile çekince sayfanın açılmaması ve
  sıranın kayması, normal tıkla oyun sayfasının açılması sınanıyor.

Değişen dosyalar: varliklar/site.js, varliklar/stil.css,
tests/kontrol.py, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px) ve yeni
`check_rail` testleri dahil tümü yeşil. Görüntüler tests/ekran/adim11/.

## Adım 12 — Ana sayfa üst bölümü

Yapılan iş: Ana sayfanın üst bölümü sadeleştirildi.

- Görünür tek `h1` artık `Oyunlarını Türkçe oyna`. Bölümdeki eski
  "öne çıkan oyun" başlığı (`h2`) kaldırıldı; gereksiz `sr-only`
  `h1` de silindi, böylece sayfada yalnızca bir adet `h1` var.
- Kısa değer cümlesi tek paragrafa indirildi: "Menüler, altyazılar ve oyun
  içi belgeler için elle hazırlanmış yamalar; her paket sürüm numarası ve
  SHA-256 doğrulamasıyla yayınlanır."
- Buton sayısı iki: `Yamaları Gör` (`#tum-oyunlar` bölümüne kaydırır)
  ve `Kurulum Rehberi`. Her ikisi de site içi, yeni sekme açmıyor.
- Öne çıkan oyun bilgisi artık küçük bir satır: "Öne çıkan: <oyun>".
  `site.js` bu satırı veriden dolduruyor ve oyunun detay sayfasına
  bağlıyor; veri gelmezse statik SCP bağlantısı kalıyor.
- `feature-actions` içeriği JS ile üretilmiyor; statik HTML. Böylece JS
  kapalıyken de iki buton görünür.

Değişen dosyalar: index.html, varliklar/site.js, varliklar/stil.css,
ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). Tarayıcıda
`h1` sayısı 1, üst bölüm butonları 2. Görüntüler tests/ekran/adim12/.

## Adım 13 — İndir → Doğrula → Kur şeridi

Yapılan iş: Ana sayfaya üç adımlı kurulum şeridi eklendi.

- Giriş paragrafının altına `İndir → Doğrula → Kur` üç adımlı bölüm
  geldi. Numaralı daireler, başlık ve tek cümlelik açıklama; "Kur" adımı
  kurulum rehberine bağlanıyor.
- Masaüstünde üç eşit sütun, adımlar arasında ince bağlantı çizgisi;
  820 px altında tek sütuna iniyor (çizgiler kalkıyor).
- Bölüm semantik `ol` listesi ve `aria-label` taşıyor; başlıklar `h2`
  (sayfa tek `h1` kuralı korunuyor). Renkler mevcut palet belirteçleriyle
  uyumlu (amber vurgu).
- Hiçbir yeni kütüphane veya dış kaynak kullanılmadı.

Değişen dosyalar: index.html, varliklar/stil.css, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). 360 px'te
şerit tek sütunda okunaklı. Görüntüler tests/ekran/adim13/.

## Adım 14 — SSS akordeonu

Yapılan iş: Sık sorulan sorular bölümü açılır-kapanır akordeona çevrildi.

- Ana sayfadaki SSS `dl/dt/dd` yapısından semantik `details/summary`
  yapısına taşındı; ilk soru açık, diğerleri kapalı geliyor.
- Oyun detay sayfalarındaki SSS de aynı yapıya geçti. Bunun için elle
  yazılmış çıktı değil, üreten kaynak (`dizin-olustur.ps1` içindeki
  `Get-GameFaqHtml`) değiştirildi; oyun sayfaları betikle yeniden üretildi.
- Başlıklar `summary` içinde; sağda dönen ok işareti var
  (`[open]` durumunda yukarı bakıyor). Kapalıyken gövde görünmüyor.
- JS gerekmiyor; `details` yerel olarak klavye ve ekran okuyucu dostu.
  Bölüm başlığı `aria-labelledby` ile bağlandı.
- Renkler mevcut palet belirteçlerinden; yeni bağımlılık yok.

Değişen dosyalar: index.html, dizin-olustur.ps1, üretilen oyun sayfaları,
veriler/*.json, feed.xml, sitemap.xml, varliklar/stil.css,
tests/kontrol.py, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). Kart tıklama
testi kapak bağlantısına yönlendirildi (kartın ortası başlık metnine denk
geldiği için tıklama bağlantıya ulaşmıyordu); davranış değişmedi, test
gerçek bağlantıyı hedefliyor. Görüntüler tests/ekran/adim14/.

## Adım 15 — Detay sayfası: destek tablosu ve sabit indirme kartı

Yapılan iş: Oyun detay sayfasının sağ sütunu ve destek bölümü düzenlendi.

- "Türkçe Destek Durumu" artık gerçek bir `table`: "Bileşen / Durum"
  başlıkları, ferah satır aralıkları ve ince ayırıcı çizgiler. Satırlar
  Arayüz, Altyazı, Dublaj, Fan yama. Durum etiketleri (Türkçe/İngilizce/Var)
  sağa hizalı. Tabloya ekran okuyucu için `caption` eklendi.
- İndirme kartları masaüstünde sabit (`position: sticky`): sayfa
  kaydırılırken "İndir" butonları üstte kalıyor. 960 px altında sabitlik
  kapanıyor, kart normal akışa dönüyor; böylece mobilde "İndir" erişilebilir
  kalıyor.
- Aynı davranış statik üretimde (`dizin-olustur.ps1` → `indir-yapiskan`)
  ve JS ile çizilen detayda (`site.js`) birebir uygulandı; inline stil
  yerine `.dl-list` sınıfı kullanılıyor.
- Sağ sütunun kendi yapışkanlığı kaldırıldı; yalnızca indirme grubu
  yapışıyor, böylece "Bilgiler" paneli normal akışta kalıyor.

Değişen dosyalar: dizin-olustur.ps1, varliklar/site.js,
varliklar/stil.css, üretilen oyun sayfaları, veriler/*.json, feed.xml,
sitemap.xml, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). 1440 px'te
kaydırma sırasında indirme grubu `top: 82px`'te sabit kalıyor; 360 px'te
`position: static`. Görüntüler tests/ekran/adim15/.

## Adım 16 — İndirme sayfası sağ sütunu

Yapılan iş: İndirme sayfasının boş duran sağ sütunu dosya özetiyle
dolduruldu ve "İndir" düğmesi en belirgin eylem oldu.

- Sağ sütundaki "Dosya Bilgisi" paneli "Dosya Özeti" oldu ve yeni alanlar
  kazandı: dosya adı, boyut, tür, kaynak (GitHub Releases / yerel), sürüm,
  platform, güncelleme tarihi, doğrulama ve kısaltılmış SHA-256.
  Altında "SHA-256 aracıyla doğrula" ipucu var.
- Panelin içine ikinci bir `İndir` düğmesi eklendi; ikisi aynı indirme
  akışını tetikliyor ve durum metni birbirine yansıyor. Böylece sayfa
  aşağı kaydırıldığında da indirme hep erişilebilir.
- İndirme düğmeleri indirme simgesi (SVG) taşıyor, genişliği ve vurgusu
  artırıldı; masaüstünde sağ sütun yapışkan (`top: 82px`), 960 px altında
  sabitlik kapanıyor. 360 px'te düğme tam genişlikte kalıyor.
- "Dosya Doğrulama" paneli (SHA-256 aracı) önceki adımda planlanan yere,
  kurulum adımlarının hemen altına yerleşmiş durumda; bu adımda yalnızca
  sağ sütun ve indirme eylemi değişti.

Değişen dosyalar: dizin-olustur.ps1, varliklar/site.js,
varliklar/stil.css, üretilen indirme sayfaları, veriler/*.json,
feed.xml, sitemap.xml, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px). 1440 px'te
kaydırma sırasında sağ sütun `top: 82px`'te sabit; 360 px'te
`position: static` ve düğme 290 px genişlikte görünür. Görüntüler
tests/ekran/adim16/.

## Adım 17 — Mobil üst menü ve statik "Destek" bağlantısı

Yapılan iş: Üst menüye sığmayan bağlantılar düzeltildi ve "Destek"
bağlantısı JavaScript enjeksiyonundan statik HTML'e taşındı.

- "Destek" bağlantısı elle yazılan sayfalarda (`index.html`,
  `yamalar.html`, `ara.html`, `hakkinda.html`, `kurulum.html`,
  `detay.html`, `404.html`) doğrudan menüye eklendi. Üretilen sayfalarda
  zaten `Get-Header` üzerinden geliyordu; böylece 37 HTML dosyasının
  tamamında menü aynı ve JS çalışmadan da görünür.
- `injectDestekNav` artık çağrılmıyor; eski bir sayfada bağlantı eksik
  kalırsa diye yedek olarak duruyor, yoksa hiçbir şey yapmıyor.
- Menü 880 px altında kendi satırına iniyor ve gerekirse iki satıra sarıyor;
  önceki `overflow-x: auto` yöntemi "Hakkında" bağlantısını yatay kaydırma
  arkasında bırakıyordu. Artık hiçbir genişlikte bağlantı kesilmiyor,
  sayfa da yana taşmıyor (360/414/768/1024 px doğrulandı).
- Menü kendi satırına indiğinde üst çubuk boşluğu korunuyor; 360 px'te
  başlık + arama tek satırda, menü iki satırda (74 px) duruyor.
- Kontrol betiğine `check_nav` eklendi: her sayfada statik "Destek"
  bağlantısı var mı, menü taşıyor/kesiliyor mu (360, 414, 768, 1024 px).

Değişen dosyalar: index.html, yamalar.html, ara.html,
hakkinda.html, kurulum.html, detay.html, 404.html,
varliklar/site.js, varliklar/stil.css, tests/kontrol.py,
ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px + menü
kontrolü). Görüntüler tests/ekran/adim17/.

## Adım 18 — Title, açıklama, canonical, og:site_name ve favicon

Yapılan iş: Sayfa başlıkları ve meta bilgileri denetlendi, eksikler
tamamlandı ve bunlar test altına alındı.

- 28 HTML sayfasının (404 ve Google doğrulama dosyası hariç) title ve
  açıklaması tekil; canonical adresleri kendi sayfalarını gösteriyor
  (`https://yakupakn.github.io/yamalik/...`). Üretilen sayfalarda bunlar
  zaten `New-Page` üzerinden geliyordu.
- `og:site_name` her sayfada "Yamalık"; ana sayfadaki `WebSite`
  JSON-LD `name` alanı da "Yamalık".
- Eksik olan iki sayfa tamamlandı: `detay.html` ve `404.html` artık
  favicon, apple-touch-icon ve manifest bağlantılarını taşıyor; `404.html`
  ayrıca `og:site_name` kazandı. 404 bilinçli olarak `noindex` ve
  canonical'sız (var olmayan adreslere canonical verilmez).
- Kontrol betiğine `check_seo` eklendi: her sayfada title/açıklama var mı,
  tekil mi, canonical doğru mu, `og:site_name` "Yamalık" mı, favicon
  bağlantısı var mı ve ana sayfa JSON-LD `WebSite` adı doğru mu.

Değişen dosyalar: 404.html, detay.html, tests/kontrol.py,
ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; 28 dosyada
SEO denetimi). Görüntüler tests/ekran/adim18/.

## Adım 19 — sitemap.xml yalnızca gerçek sayfalar

Yapılan iş: Site haritası ile sayfaların birebir uyuşması sağlandı ve
denetimi otomatikleştirildi.

- sitemap 26 adres içeriyordu; dizine açık olan `ara.html` eksikti.
  Üretici (`dizin-olustur.ps1`) artık onu da ekliyor: 27 adres.
- `404.html` (noindex), `detay.html` (noindex demo) ve Google
  doğrulama dosyası bilinçli olarak site haritasında yok.
- Her adres gerçek bir dosyaya karşılık geliyor, canonical'ı kendisini
  gösteriyor ve site dışı adres yok; sonundaki eğik çizgi kuralı
  (dizin sayfaları `/`, `.html` sayfaları dosya adı) canonical ile aynı.
- Kontrol betiğine `check_sitemap` eklendi: eksik/fazla adres, kırık
  adres, noindex sayfa, canonical uyuşmazlığı ve tekrar eden adres
  durumlarını yakalıyor. Site haritası ile sayfalar bir daha sessizce
  ayrışamaz.

Değişen dosyalar: dizin-olustur.ps1, sitemap.xml, tests/kontrol.py,
üretilen veriler/*.json, feed.xml, ILERLEME.md.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; sitemap
denetimi 27 adres). Görüntüler tests/ekran/adim19/.

## Adım 20 — Ara kontrol

Yapılan iş: 19 adımın sonunda tüm testler çalıştırıldı, sayfaların "sonra"
görüntüleri alındı ve durum özetlendi.

- `python tests/kontrol.py --shots tests/ekran/sonra` → geçti: 27 sayfa,
  360/768/1440 px, konsol hatası yok, kırık iç bağlantı/görsel yok,
  yatay taşma yok, indirme adresleri ve SHA-256 değerleri başlangıçla aynı.
  Ek olarak `check_rail` (oklar/klavye/fare), `check_nav` (statik Destek,
  menü taşması), `check_seo` (title/açıklama/canonical/og:site_name/favicon)
  ve `check_sitemap` (27 adres) yeşil.
- 360 px ve 1440 px'te ana sayfa, destek, oyun detayı, indirme ve yamalar
  sayfaları gözle karşılaştırıldı: palet tutarlı (zemin `#111318`, panel
  `#171a20`, tek amber vurgu), kart sırası, akordeonlar ve sabit indirme
  kartı beklendiği gibi.
- `ILERLEME.md` içinde önceki adımların PowerShell here-string ile
  yazılmasından kalan 42 kontrol karakteri (\t, \x07, \x0b, \x0c) düzeltildi;
  dosya adları yeniden okunur hâle geldi. İçerik değişmedi.

Bilinen ve sonraki adımlara bırakılan noktalar:
- Adım 21: ana sayfa SSS'si ve meta açıklamalar hâlâ "3 oyun" diyor; sitede
  4 oyun var (Round and Round Inc. eksik). Sayılar tek kaynaktan üretilecek.
- Adım 22: Mind Scanners'ta "Yama v1.0.0" ile paket adındaki "(v1.0.4)"
  karışıyor; ikincisi oyun sürümü uyumluluğu olarak ayrılacak. Diğer üç
  oyunda yama sürümü ile oyun sürümü ayrımı doğru görünüyor.
- Adım 23: `theme-color` hâlâ `#1b2838`; "⌕" düğmesi ile "Arama" menü
  bağlantısı birlikte duruyor.
- SCP Türkçe dil paketi (ayrı iş) dosya olarak teslim edildi; bu kurulumda
  dil seçimi motor/Steam düzeyinde çalışmadığı için oyun içi doğrulama
  yapılamadı. Sitede buna dair bir iddia yok.

Değişen dosyalar: `ILERLEME.md`, `tests/ekran/sonra/` görüntüleri.

Test sonucu: Tüm kontroller geçti (27 sayfa, 360/768/1440 px).

## Adım 21 — Oyun listesi ve sayılar tek kaynaktan

Yapılan iş: Ana sayfadaki açıklama ve SSS yanıtı eksik oyunu (Round and
Round Inc.) içerecek şekilde veriden üretiliyor.

- `dizin-olustur.ps1` artık oyun adlarını `veriler/oyunlar.json` içindeki
  `oyunlar` dizisinden alıp Türkçe bağlaçla ("A, B, C ve D") birleştiriyor.
  Bu liste üç yerde kullanılıyor: ana sayfa `description`, `og:description`
  ve SSS yanıtı (hem görünür paragraf hem `FAQPage` yapısal verisi).
- Önceki metin yalnızca 3 oyunu sayıyordu; artık 4 oyunun tamamı geçiyor:
  I Have No Mouth, and I Must Scream, Mind Scanners, Round and Round Inc. ve
  SCP: Containment Breach.
- Sayılar zaten üretiliyordu: "4 oyun" rozeti `pill-games`, yamalar
  sayfasındaki "4 yamalı oyun / 6 indirme paketi" sayaçları ve ana sayfa
  yapısal verisindeki `ItemList` oyun verisinden geliyor.
- Yeni bir oyun eklendiğinde açıklama ve SSS kendiliğinden güncellenir;
  elle metin düzenlemek gerekmez. Betik tekrar çalıştırıldığında çıktı
  değişmiyor (idempotent).
- Kontrol betiğine `check_home_text` eklendi: açıklamada, görünür SSS'de ve
  SSS yapısal verisinde veri kaynağındaki her oyun adı geçmeli.

Değişen dosyalar: `dizin-olustur.ps1`, `index.html`, `tests/kontrol.py`,
üretilen `veriler/*.json`, `feed.xml`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; oyun listesi
denetimi). Görüntüler `tests/ekran/adim21/`.

## Adım 22 — Yama sürümü ile oyun sürümünü ayır

Yapılan iş: Mind Scanners'ta paket adındaki "(v1.0.4)" artık yama sürümü
değil oyun uyumluluğu olarak sunuluyor.

- `oyunlar/mind-scanners/oyun.json` içindeki `uyumluluk` bloğuna
  `etiket: "Oyun v1.0.4 uyumlu"` eklendi. Paket adı "Türkçe Yama (v1.0.4)"
  olarak korundu (veri kaynağı değişmedi); görünen adda yama sürümü ile
  karışmaması için üretici temizliyor.
- Yeni `Get-PatchAd` yardımcısı (PowerShell) ve `patchAd` (JS): oyunun
  uyumluluk etiketi varsa paket adının sonundaki "(vX.Y.Z)" kırpılıyor ve
  yerine ayrı "Oyun v1.0.4 uyumlu" etiketi gösteriliyor. Etiket; oyun detay
  sayfasındaki indirme kartlarında, "Yamalar" listesinde, indirme
  sayfasının üst bilgi çiplerinde ve meta açıklamada görünüyor.
- `softwareVersion` (JSON-LD) artık paket adı yerine gerçek yama sürümünü
  (`game.surum`) taşıyor; böylece yapısal veri de doğru.
- Diğer üç oyun kontrol edildi: IHNMAIMS/round-and-round paketlerindeki
  `v1.0.0` oyunun `surum` alanıyla aynı ve gerçekten yama sürümü; SCP
  paketlerinde sürüm eki yok ("Belgeler (v2)" belge setinin sürümü).
  Emin olunmayan sürümler değiştirilmedi.
- Kontrol betiğine `check_versions` eklendi: uyumluluk etiketi varsa detay
  ve indirme sayfalarında bulunmalı, paket adındaki sürüm yama sürümünden
  farklıysa etiket zorunlu, temiz ad sayfada görünmeli.

Değişen dosyalar: `oyunlar/mind-scanners/oyun.json`, `dizin-olustur.ps1`,
`varliklar/site.js`, üretilen oyun/indirme sayfaları, `yamalar.html`,
`veriler/*.json`, `feed.xml`, `tests/kontrol.py`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; sürüm
denetimi). Görüntüler `tests/ekran/adim22/`.

## Adım 23 — Menü tutarlılığı, arama tekrarı ve theme-color

Yapılan iş: Üst menü tüm sayfalarda aynı, arama tekrarı kaldırıldı ve
tarayıcı rengi yeni palete uyduruldu.

- Menüdeki ayrı "Arama" bağlantısı kaldırıldı; arama zaten üst çubuktaki
  kutudan (ve 404/ara sayfalarındaki formlardan) erişiliyor. Menü artık
  Mağaza · Yamalar · Destek · Blog · Hakkında. Böylece "⌕" düğmesi ile
  "Arama" bağlantısı çiftlenmiyor.
- Değişiklik 29 HTML dosyasında uygulandı ve üretici (`Get-Header`) de
  güncellendi; bir sonraki üretimde menü aynı kalır. Elle yazılan
  sayfalar ile üretilen sayfalar arasında fark yok.
- `theme-color` ve `manifest.webmanifest` içindeki `theme_color`
  `#1b2838` (eski Steam mavisi) yerine yeni zemin rengi `#111318`.
- Kontrol betiğindeki `check_nav` genişletildi: menüde ayrıca "Arama"
  bağlantısı olmamalı, üst çubukta tam olarak 1 arama kutusu olmalı ve
  tema rengi paletle aynı olmalı (360/414/768/1024 px).

Değişen dosyalar: `dizin-olustur.ps1`, `sablonlar/sayfa.html`, tüm HTML
sayfaları, `manifest.webmanifest`, `tests/kontrol.py`, üretilen
`veriler/*.json`, `feed.xml`, `sitemap.xml`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; menü/arama/
tema denetimi). Görüntüler `tests/ekran/adim23/`.

## Adım 24 — Filtreler sadeleşti: arama + en fazla 5 ana kategori

Yapılan iş: Oyun listesi ve yama listesindeki filtre çubuğu sabit beş ana
kategoriye indirildi, yanına arama kutusu eklendi.

- Yeni `ANA_KATEGORILER` / `ANA_KATEGORI_ESLEME` tablosu (`site.js`):
  ayrıntılı tür etiketleri ana başlıklara toplanıyor. Macera ← Macera,
  Puanla ve Tıkla; Simülasyon ← Simülasyon, Yönetim, Artımlı; Korku ←
  Korku, Psikolojik Korku, Hayatta Kalma; Bulmaca ← Bulmaca. Eşlenmeyen
  bir tür eklenirse oyun "Diğer" altında görünür, böylece hiçbir oyun
  filtresiz kalmaz.
- Sonuç: ana sayfa ve "Yamalar" sayfasında sırasıyla Tümü · Macera ·
  Simülasyon · Korku · Bulmaca. Önceki 10 ayrıntılı çip (Puanla ve Tıkla,
  Yönetim, Artımlı, Psikolojik Korku, Hayatta Kalma, Birinci Şahıs…)
  kalktı; bu etiketler kartlarda ve oyun sayfalarında okunmaya devam ediyor.
- Filtre çubuğuna "Oyun ara" kutusu eklendi: oyun adı, kısa açıklama ve
  geliştirici içinde Türkçe'ye duyarlı arama yapıyor. Arama ve kategori
  birlikte çalışıyor; ikisi de adres çubuğuna yazılıyor (`?q=`, `?tur=`).
- "Yalnızca yaması olanlar" onay kutusu kaldırıldı: dört oyunun da yaması
  olduğu için hiçbir zaman sonucu değiştirmiyordu; "Yamalar" sayfası zaten
  yalnızca paketli oyunları listeliyor.
- Mobilde (≤760 px) arama, çipler ve sıralama tam satır olarak alt alta
  diziliyor; 360 px'de çipler tek satıra sıkışmıyor.
- Kontrol betiğine `check_filters` eklendi: iki sayfada da arama kutusu ve
  erişilebilir adı var mı, çip sayısı Tümü + en fazla 5 mi, arama "mind"
  için tek sonucu (Mind Scanners) veriyor mu, adres güncelleniyor mu,
  arama temizlenince tüm kayıtlar dönüyor mu, her kategori boş değil mi ve
  kategoriler veri kaynağındaki tüm oyunları kapsıyor mu (360 ve 1440 px).

Değişen dosyalar: `varliklar/site.js`, `varliklar/stil.css`,
`tests/kontrol.py`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; filtre
denetimi). Görüntüler `tests/ekran/adim24/`.

## Adım 25 — Katlanabilir SHA bloğu, mobilde erişilebilir "İndir"

Yapılan iş: İndirme sayfasındaki SHA-256 doğrulama paneli katlanabilir oldu;
mobilde indirme düğmesi ekranın altında sabit bir çubukta her an erişilebilir.

- Doğrulama paneli `section` yerine `<details class="panel hash-panel">`
  oldu. Başlık `<summary>`: "Dosya Doğrulama" + "SHA-256" rozeti + dönen
  ok işareti. Başlangıçta kapalı; böylece kurulum adımları ve dosya özeti
  ilk bakışta görünüyor. Kopyalama, "Son indirilen dosyayı doğrula" ve
  "Başka bir dosyayı seçerek doğrula" araçları açılınca aynı yerde duruyor.
- `<details>` klavyeyle açılıp kapanıyor (Enter/Boşluk) ve odak halkası
  görünüyor; `::-webkit-details-marker` gizlenip özel ok çizildi.
- Mobil (760 px ve altı) için sayfanın altına sabit `dl-mobil-bar` eklendi:
  solda oyun + paket adı (taşarsa üç nokta), sağda "İndir" düğmesi. Çubuk
  üretim şablonunda boş gelir; JS veriyi yükleyince görünür ve etkinleşir,
  `body` alt boşluğu artırılarak içerik çubuğun altında kalmıyor. Masaüstünde
  `display: none`. "İndirme başladı" durumu üç düğmede de yazılıyor
  (hero, aside, mobil çubuk).
- Kontrol betiğine `check_download` eklendi (360 ve 1440 px): SHA bloğu
  `DETAILS` mi, başlangıçta kapalı mı, iki tıklamada açılıp kapanıyor mu,
  mobil çubuk görünür/etkin ve ekran içinde mi, masaüstünde gizli mi.

Değişen dosyalar: `dizin-olustur.ps1` (indirme şablonu), `varliklar/site.js`,
`varliklar/stil.css`, üretilen indirme sayfaları, `veriler/*.json`,
`feed.xml`, `tests/kontrol.py`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; indirme
denetimi). Görüntüler `tests/ekran/adim25/`.

## Adım 26 — Detay galerisi temayla uyumlu, büyütme Esc ve oklarla

Yapılan iş: Oyun detayındaki galeri palete uyduruldu, büyütmede eksik
erişilebilirlik ve klavye davranışı tamamlandı.

- Galeri karoları temaya uygun: kart zemini `--code-bg`, kenarlık `--border`,
  üzerine gelince kenarlık amber (`--line-accent`) oluyor ve sağ altta
  "+" büyütme işareti beliriyor. Odak halkası (`:focus-visible`) amber;
  klavyeyle gezen kullanıcı hangi karonun seçili olduğunu görüyor.
- Büyütme (lightbox) zaten `dialog` rolünde, `aria-modal`, kapatma/önceki/
  sonraki düğmeleri, `1 / 3` sayacı ve `Esc`/ok tuşlarıyla çalışıyordu;
  korunan davranışlar artık testle güvenceye alındı. Galeri düğmelerine
  `aria-haspopup="dialog"` eklendi.
- Büyütme açılınca odak kapatma düğmesine, kapanınca tıklanan galeri
  düğmesine dönüyor; `body` kaydırması kilitlenip kapanınca açılıyor.
  Görsel `object-fit: contain`, genişlik `min(1100px, 92vw)`, yükseklik
  `82vh`; paletin koyu perdesi ve ince amber kenarlık kullanılıyor.
- Kontrol betiğine `check_gallery` eklendi: galeri karo sayısı veri
  kaynağıyla aynı mı, `aria-haspopup` var mı, tıklayınca büyütme açılıyor
  ve sayaç `1 / N` mi, odak kapatma düğmesinde mi, sağ/sol ok görseli
  değiştiriyor mu, `Esc` kapatıyor mu, sayfa kaydırması ve odak geri
  dönüyor mu.

Değişen dosyalar: `varliklar/stil.css`, `varliklar/site.js`,
`tests/kontrol.py`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; galeri
denetimi). Görüntüler `tests/ekran/adim26/`.

## Adım 27 — JavaScript kapalıyken içerik görünür

Yapılan iş: Site JavaScript olmadan da oyun adlarını, açıklamaları ve
indirme bağlantılarını gösteriyor; JS'siz çalışan bir test eklendi.

- Tüm sayfaların `<html>` etiketine `class="no-js"` eklendi (28 dosya +
  şablon). `site.js` çalışır çalışmaz sınıfı kaldırıyor, böylece normal
  ziyaretçide hiçbir görünüm değişmiyor.
- JS'siz ana sayfada yatay kart sırası alt alta ızgaraya dönüşüyor
  (`.no-js .card-rail`), oklar ve "kaydırarak gezin" ipucu gizleniyor.
  Böylece dört oyunun hepsi, kapağı, tür etiketi, açıklaması, fiyatı ve
  "Detay"/"İndir" düğmeleriyle görünüyor; kartlar zaten üretici tarafından
  statik basılıyor.
- Boş kalan JS kutuları JS'siz gizlendi: `filter-bar`, arama sonucu sayacı,
  sonuç türü düğmeleri ve iskelet kutular.
- `ara.html`: "Arama JavaScript gerektiriyor" açıklaması ve Tüm oyunlar /
  Tüm yamalar / Kurulum / Destek bağlantıları içeren `noscript` kutusu.
  `404.html`: öneri listesi artık boş geliyor (iskelet yok), `noscript`
  kutusunda mağaza ve yamalar bağlantıları var. 404'ün stil dosyası
  `document.write` yerine normal `<link>` ile yükleniyor; yerel önizlemede
  yol düzeltmesi JS ile yapılıyor, böylece CSS JS'siz de geliyor.
- İndirme sayfaları: JS'siz "İndir" düğmesinin çalışmadığını söyleyen ve
  dosyayı doğrudan veren `noscript` bağlantısı eklendi (`download`
  özniteliğiyle). Kurulum adımları, notlar, dosya özeti ve uyumluluk
  bilgisi zaten statik basılıyor.
- Kontrol betiğine `check_nojs` eklendi: JS kapalı tarayıcıda ana sayfada
  her oyunun adı + kısa açıklaması + oyun bağlantısı, yamalar sayfasında
  her paketin dosya adı + indirme bağlantısı, oyun sayfalarında ad +
  açıklama + indirme bağlantısı, indirme sayfalarında doğrudan dosya
  bağlantısı + kurulum adımı, `ara.html`/`404.html` sayfalarında
  yönlendirme kutusu ve iskelet olmaması doğrulanıyor. JS açıkken `no-js`
  sınıfının kalktığı da sınanıyor.

Değişen dosyalar: `varliklar/site.js`, `varliklar/stil.css`,
`dizin-olustur.ps1`, `sablonlar/sayfa.html`, `ara.html`, `404.html`,
tüm HTML sayfaları, `tests/kontrol.py`, `veriler/*.json`, `feed.xml`,
`ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; JS'siz
denetim). Görüntüler `tests/ekran/adim27/`.

## Adım 28 — `stil.css` dört katmana bölündü

Yapılan iş: Tek parça `varliklar/stil.css` (1841 satır) `temel`, `duzen`,
`bilesenler` ve `sayfalar` katmanlarına ayrıldı. Görünüm birebir aynı kaldı.

- `varliklar/temel.css`: renk belirteçleri (`:root`), yazı tipi yüzleri ve
  temel öğe/sıfırlama kuralları.
- `varliklar/duzen.css`: sayfa iskeleti — üst çubuk, kapak, sayfa başlığı,
  bölüm başlığı, alt bilgi.
- `varliklar/bilesenler.css`: yeniden kullanılan parçalar — kartlar,
  düğmeler, panel, galeri, büyütme, arama durumları, filtre çubuğu, ilgili
  oyunlar, uyumluluk, sayaç, SHA doğrulama, JS'siz durumlar, SSS ve destek
  tablosu.
- `varliklar/sayfalar.css`: sayfaya özel yerleşimler — yamalar, oyun detayı,
  arama, indirme, blog, oyun SSS şeridi, 404 ve tüm duyarlı (responsive)
  kurallar. Responsive blok her zaman en sonda kalıyor.
- `stil.css` silindi. Tüm sayfalar ve `sablonlar/sayfa.html` dört dosyayı
  bu sırayla yüklüyor; `404.html` yerel önizleme için dört bağlantıyı da
  `data-kok-css` ile düzeltiyor.
- Bölme betiği kaynak satırları yorumlar ve boş satırlar dışında aynen
  taşıdı: normalleştirilmiş CSS uzunluğu önce/sonra 42.839 karakter,
  parantez sayıları dengeli.
- Görünüm değişmediği, ana sayfa, yamalar, oyun detayı, indirme, blog,
  destek ve kurulum sayfalarının 360/768/1440 px tam sayfa görüntüleri
  bölme öncesi/sonrası piksel piksel karşılaştırılarak doğrulandı (21/21
  görüntü birebir aynı).
- Kontrol betiğine `check_styles` eklendi: dört katman dosyası var mı,
  eski `stil.css` kalmış mı, her sayfa katmanları doğru sırada yüklüyor mu.

Değişen dosyalar: `varliklar/temel.css`, `varliklar/duzen.css`,
`varliklar/bilesenler.css`, `varliklar/sayfalar.css` (yeni),
`varliklar/stil.css` (silindi), `sablonlar/sayfa.html`, doğrudan HTML
sayfaları, üretilen sayfalar, `tests/kontrol.py`, `ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; CSS katman
denetimi). Görüntüler `tests/ekran/adim28/`.

## Adım 29 — Klavye ile gezinme ve görünür odak

Yapılan iş: Sitenin tamamı klavyeyle gezilebiliyor; her odaklanan öğe
görünür bir odak halkası gösteriyor.

- "İçeriğe atla" bağlantısı artık gerçekten çalışıyor: `main` öğelerine
  `tabindex="-1"` eklendi (ana, oyun detayı, indirme, blog, destek, 404,
  `detay.html`). Enter'a basınca hedefe kaydırılıyor ve odak `main`'e
  taşınıyor, böylece ekran okuyucu ve klavye kullanıcısı menüyü atlıyor.
  `main:focus` çerçevesiz, böylece sayfa içeriğinde yanlış bir halka yok.
- Üst çubuktaki arama kutusu odaklandığında yalnızca kenarlık değil,
  amber bir odak halkası (`box-shadow`) da görünüyor; eski haliyle
  `:focus-within` çerçevesi tek başına zayıftı.
- Arama önerileri klavyeyle geziliyor: aşağı/yukarı ok öneriler arasında
  ilerliyor, Home/End ilk/son öneriye gidiyor, Esc önerileri kapatıp
  odağı arama girdisine döndürüyor (kapatma sonrası `focus` dinleyicisi
  önerileri yeniden açmıyor).
- Kart sırası zaten ok tuşları, Home/End ve fare sürüklemesini
  destekliyordu; odak halkası korunuyor.
- SHA özeti (`summary`) Enter/Boşluk ile açılıp kapanıyor ve odak
  halkası görünüyor.
- Klavye ile gezilen on iki öğede görünür halka taraması yapıldı:
  geri kalan öğeler `:focus-visible` genel kuralından halka alıyor.
- Kontrol betiğine `check_keyboard` eklendi: ilk Tab atla bağlantısına
  gidiyor ve görünüyor mu, Enter içeriğe odak taşıyor mu, ilk on iki
  odakta halka var mı, kart sırası sağ okla kayıyor mu, öneriler açılıp
  ok tuşlarıyla geziliyor ve Esc odağı girdiye döndürüyor mu, SHA özeti
  Enter ile açılıp kapanıyor mu, detay sayfası atla bağlantısı
  `#detail-root`'a odak taşıyor mu.

Değişen dosyalar: `varliklar/site.js`, `varliklar/temel.css`,
`varliklar/duzen.css`, `dizin-olustur.ps1`, doğrudan HTML sayfaları,
üretilen sayfalar, `tests/kontrol.py`, `veriler/*.json`, `feed.xml`,
`ILERLEME.md`.

Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; klavye
denetimi). Görüntüler `tests/ekran/adim29/`.

## Adım 30 — Kontrast, alt metinleri, başlık sırası

Yapılan iş: Sayfalar axe (WCAG 2.1 A/AA + en iyi uygulamalar) taramasından
geçirildi, bulunan ihlaller düzeltildi ve denetimler kalıcı testlere
dönüştürüldü.

Bulgular ve düzeltmeler:

- **`link-in-text-block` (ana sayfa):** Paragraf içindeki bağlantılar
  yalnızca amber rengiyle ayırt ediliyordu (çevre metnine göre 1.06:1).
  Artık tüm paragraf bağlantıları altı çizili (`p a`), üzerine gelince
  çizgi kalınlaşıyor. Renk körlüğünde de bağlantı seçilebiliyor.
- **`region` (ana sayfa):** Vitrin bölümü (`#feature`) bir yer işareti
  değildi. `<section id="feature" aria-label="Oyun vitrini">` yapıldı.
- **`scrollable-region-focusable` (hakkında):** Yatay kaydırılabilen iki
  `<pre>` bloğu klavyeyle kaydırılamıyordu; `tabindex="0"` ve
  `aria-label` eklendi.
- **`page-has-heading-one` (`detay.html`):** JS ile dolan eski yönlendirme
  sayfasında başlık yoktu. Görsel olarak gizli `<h1 class="sr-only">`
  eklendi; JS içeriği kurarken bunu temizleyip gerçek oyun başlığını
  (`h1`) koyuyor, yani son sayfada tek `h1` kalıyor.

Doğrulama:

- Renk belirteçleri tablosu WCAG AA'ya göre hesaplandı: gövde metni
  9.5–11.9, soluk metin (`--muted`) 5.4–6.6, bağlantı (`--accent`)
  8.6–10.6, düğme yazısı (`--primary-text` / `--primary-1..2`) ve durum
  rozetleri 4.5'in üzerinde. Hiçbir eşleşme eşiğin altında değil.
- Kontrol betiğine `check_a11y` eklendi: belirteç çiftlerinin kontrastı,
  alt özniteliği olmayan görsel, sayfa başına tam bir `h1` ve atlanan
  başlık seviyesi, altı çizgisiz paragraf bağlantısı, erişilebilir adı
  olmayan düğme/bağlantı — ana sayfa, yamalar, detay, indirme, arama,
  destek, kurulum, hakkında ve blog sayfalarında.
- Ek olarak 29 sayfa 360 ve 1440 px'te axe ile tarandı: ihlal 0.

Değişen dosyalar: `index.html`, `hakkinda.html`, `detay.html`,
`varliklar/temel.css`, `tests/kontrol.py`, `ILERLEME.md`.
Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; erişilebilirlik
denetimi). Görüntüler `tests/ekran/adim30/`. Görünür tek fark paragraf
bağlantılarının altı çizili olması.
## Adım 31 — Görselleri küçült (WebP + yedek, boyutlar, lazy)

Yapılan iş: Sitedeki oyun kapakları ve galeri görselleri WebP'ye çevrildi,
her görsele `width`/`height` yazıldı, ekran dışı görseller `loading="lazy"`
yapıldı. Yama klasörlerindeki (`oyunlar/*/yamalar/**`) kanıt görsellerine
dokunulmadı.

- `araclar/webp-olustur.py`: `veriler/oyunlar.json` içindeki kapak ve
  galeri yollarını okur, aynı klasörde aynı adlı `.webp` üretir (kalite 82,
  en fazla 1920 px genişlik) ve boyutları `veriler/gorseller.json` içine
  yazar. Dönüştürülen 18 görsel: JPEG 5.5 MB → WebP 2.1 MB.
- `dizin-olustur.ps1`: `gorseller.json` yükleniyor; yeni `Get-ImgHtml`
  yardımcısı WebP varsa `<picture><source type="image/webp">` + JPEG
  yedekli `<img>` üretiyor, `width`/`height` ve `decoding="async"` yazıyor.
  Kapak, galeri, kart, blog ve arama sonucu görselleri bu yardımcıdan
  geçiyor. Galeri klasörü taranırken JPEG'in yanındaki `.webp` yedeği ayrı
  görsel sayılmıyor.
- `varliklar/site.js`: aynı davranışı JS ile üretilen kart, galeri, ilgili
  oyun, blog ve arama sonuçları için `picture()` yardımcısı yapıyor;
  lightbox `<source>` ile WebP'yi de gösteriyor.
- Kahraman (`.detail-hero`) görselleri düz `<img>` kaldı: `.wrap` bir flex
  kabı ve `<picture>` burada fazladan boşluk üretiyordu (360 px'te +24,
  768 px'te +63 px yükseklik). Bu iki görsel `loading="eager"`.
- `varliklar/temel.css`: `picture { display: contents }` — kaynak seçimi
  yerleşime karışmıyor.
- Güncelleme tarihi düzeltmesi: üretilen `.webp` dosyaları oyun klasörünün
  değişiklik tarihini ileri çekip sıralamayı bozuyordu. Tarih artık
  `oyun.json` + gerçek içerik dosyalarından türetiliyor ve önceki üretimdeki
  tarih, indirme paketleri yenilenmedikçe korunuyor.

Doğrulama:

- 21 tam sayfa ekran görüntüsü (7 sayfa × 360/768/1440) önce/sonra
  karşılaştırıldı: tüm sayfa yükseklikleri aynı. Kalan pikseller yalnızca
  WebP/JPEG sıkıştırma farkı (kart, galeri ve yama kapağı alanlarında).
- `tests/kontrol.py`: `check_images` — kayıtlı her görselin WebP yedeği var
  ve kaynaktan küçük, boyut kaydı tam; statik HTML'de her `src`'li `<img>`
  `width`+`height` ve `loading` taşıyor, her `<picture>` WebP kaynaklı ve
  JPEG yedekli. `check_images_live` — tarayıcıda ana sayfa kartlarının ve
  galerinin gerçekten WebP olarak geldiğini, kırık görsel olmadığını
  doğruluyor.

Değişen dosyalar: `dizin-olustur.ps1`, `varliklar/site.js`,
`varliklar/temel.css`, `tests/kontrol.py`, `araclar/webp-olustur.py`,
`veriler/gorseller.json`, 18 `.webp` dosyası, üretilen HTML/JSON/feed,
`ILERLEME.md`.
Test sonucu: Kontrol betiği geçti (27 sayfa, 360/768/1440 px; görsel
denetimleri). Görüntüler `tests/ekran/adim31/`.

## Adım 32 — Kullanılmayan CSS ve JS'i temizle

Yapılan iş: Dört CSS dosyasındaki 203 sınıf, tüm `#id` seçicileri, özel
değişkenler ve `site.js` içindeki 60 üst düzey fonksiyon; üretilen HTML,
şablonlar, `site.js` ve `dizin-olustur.ps1` kaynaklarıyla karşılaştırıldı.
Yalnızca hiçbir yerde üretilmeyen/çağrılmayan parçalar silindi:

- `varliklar/bilesenler.css`: kullanılmayan `.btn-block` kuralı.
- `varliklar/temel.css`: hiçbir yerde `var()` ile okunmayan `--danger` ve
  `--stage-55` değişkenleri.
- `varliklar/site.js`: eski destek tablosundan kalan ve artık çağrılmayan
  `platformCell`, `fanCell` ve yalnızca `platformCell` tarafından kullanılan
  `platformsOf` fonksiyonları.

`turkceDestekPanel` içinde hâlâ üretilen `.fan-durum` rozeti ve
`.dil-etiket` korundu; ilk denemede `.fan-durum` kuralları silinince detay
sayfası 3 px kısaldı, karşılaştırma yakaladı ve kurallar geri konuldu.

Doğrulama:

- 21 tam sayfa ekran görüntüsü (7 sayfa × 360/768/1440) temizlik öncesi ve
  sonrası karşılaştırıldı: 21/21 aynı, sayfa yükseklikleri değişmedi.
- `node --check varliklar/site.js` geçti.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; görsel ve erişilebilirlik
  denetimleri dâhil).

Değişen dosyalar: `varliklar/bilesenler.css`, `varliklar/temel.css`,
`varliklar/site.js`, `ILERLEME.md`, `tests/ekran/adim32/`.
Test sonucu: Tüm kontroller geçti. Görünüm değişmedi.

## Adım 33 — `prefers-reduced-motion` desteği

Yapılan iş: Hareket azaltma tercihi hem CSS hem JavaScript tarafında
tam hâle getirildi.

- `varliklar/sayfalar.css`: zaten var olan `@media (prefers-reduced-motion:
  reduce)` bloğu genişletildi. Geçiş ve animasyonların yanında
  `html` ve `.card-rail` için `scroll-behavior: auto`; kart ve galeri
  yakınlaştırma hareketleri (`transform: none`) de kapatılıyor.
- `varliklar/site.js`: `matchMedia('(prefers-reduced-motion: reduce)')`
  üzerinden `kaydirmaDavranisi()` yardımcısı eklendi. Kart rayının ok
  düğmeleri ve Home/End tuşları artık tercih açıkken `behavior: 'auto'`
  ile anında kaydırıyor; tercih kapalıyken eskisi gibi yumuşak.
- `tests/kontrol.py`: `check_reduced_motion` eklendi. CSS bloğunda
  `transition: none`, `animation: none` ve `scroll-behavior: auto`
  kurallarını; tarayıcıda Playwright'ın `reduced_motion="reduce"`
  emülasyonuyla `html` kaydırma davranışını, kart geçiş süresinin `0s`
  olduğunu, hover yakınlaştırmasının kapandığını ve rayın Home/End ile
  anında kaydığını doğruluyor.

Doğrulama:

- Emülasyonla: `medya: True`, `scroll-behavior: auto`, kart
  `transition-duration: 0s`, hover `transform: none`, ray `End` ile
  anında kaydı.
- Tercih kapalıyken 21 tam sayfa ekran görüntüsü (7 sayfa × 360/768/1440)
  değişiklik öncesi ve sonrası karşılaştırıldı: 21/21 aynı.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px).

Değişen dosyalar: `varliklar/sayfalar.css`, `varliklar/site.js`,
`tests/kontrol.py`, `ILERLEME.md`, `tests/ekran/adim33/`.
Test sonucu: Tüm kontroller geçti. Normal görünüm değişmedi.

## Adım 34 — 404 sayfası

Yapılan iş: 404 sayfası gözden geçirildi ve eksikleri tamamlandı; sayfa
artık kalıcı testlerle korunuyor.

- Sayfa zaten vardı (`404.html`: `noindex`, tek `h1`, arama kutusu,
  mağaza/yamalar/kurulum düğmeleri, popüler oyun kartları, JS'siz
  yönlendirme kutusu, yerel önizleme için yol düzeltmesi). Görsel olarak
  temayla uyumlu olduğu doğrulandı (360/768/1440).
- Büyük "404" filigranı tekrar eden, süs amaçlı bir metindi ve `--border`
  rengiyle düşük kontrastlıydı. Ekran okuyucuların iki kez "404" dememesi
  ve kontrast kuralına takılmaması için `aria-hidden="true"` yapıldı;
  başlık bilgisini `h1` taşıyor.
- `tests/kontrol.py`:
  - `check_404`: bilinmeyen yola istekte gerçek **404 durum kodu**
    döndüğünü, gövdede "Bu sayfa bulunamadı" başlığını, `noindex`
    etiketini ve tek `h1` olduğunu; tarayıcıda arama kutusunun ve en az
    3 popüler oyun kartının yüklendiğini, 360 px'te yatay taşma
    olmadığını doğruluyor.
  - `check_a11y` artık `/404.html` sayfasını da tarıyor.

Doğrulama:

- `/olmayan-sayfa-kontrol` → durum 404, tek `h1`, `noindex`, kartlar
  yüklendi, taşma 0 px.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; 404 denetimi dâhil).

Değişen dosyalar: `404.html`, `tests/kontrol.py`, `ILERLEME.md`,
`tests/ekran/adim34/`.
Test sonucu: Tüm kontroller geçti.

## Adım 35 — Aramada Türkçe karakter duyarlılığı ve "sonuç yok"

Yapılan iş: Arama artık yazılan Türkçe karakterlerden ve büyük/küçük
harften bağımsız eşleşiyor; sonuçsuz durum daha yardımcı bir kutu
gösteriyor.

- `varliklar/site.js`: `aramaMetni()` yardımcısı eklendi. Metni
  `tr-TR` küçük harfe çevirip `ı/İ/i` → `i`, `ş→s`, `ç→c`, `ğ→g`,
  `ü→u`, `ö→o`, `â→a`, `î→i`, `û→u` yapıyor ve kalan aksanları NFD ile
  ayıklıyor. Yalnızca karşılaştırmada kullanılıyor; ekranda yazılan metin
  `trLower` ile aynen korunuyor.
- Aynı sadeleştirme üç yerde uygulanıyor: `ara.html` sayfa araması
  (`initSearch`), üst menü önerileri (`initHeaderSearch`) ve mağaza
  filtresinin metin araması (`gameMatchesQuery`).
- Sonuçsuz durum: meta satırı artık `0 sonuç: “…”` yazıyor (eskiden
  yazılan terim gösterilmiyordu) ve kutuda aranan terim, kısaltma ve
  Türkçe karakter atlama (`ş→s`, `ı→i`) önerisi yer alıyor.
- `tests/kontrol.py`: `check_search` eklendi. `i have` / `I HAVE`,
  `kabus` / `kâbus`, `kapidan` / `KAPIDAN`, `tarama` çiftlerinin aynı
  kaydı bulduğunu; anlamsız terimde 0 sonuç, "Sonuç bulunamadı" kutusu ve
  `0 sonuç` meta satırını; üst arama önerilerinin de `kabus` ile
  eşleştiğini doğruluyor.

Doğrulama:

- Elle: `i have` (1), `I HAVE` (1), `kabus` (1), `kâbus` (1),
  `kapidan` (1), `KAPIDAN` (1), `tarama` (4), `zzzz-olmayan-kayit`
  (0 + durum kutusu). Üst öneri: "I Have No Mouth…".
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; arama denetimi dâhil).

Değişen dosyalar: `varliklar/site.js`, `tests/kontrol.py`, `ILERLEME.md`,
`tests/ekran/adim35/`.
Test sonucu: Tüm kontroller geçti.

## Adım 36 — Detay ve blog: breadcrumb verisi, ilgili yazı/oyun linkleri

Yapılan iş: Oyun sayfalarına ilgili rehber yazıları, blog yazılarına ilgili
oyun bağlantıları eklendi; breadcrumb hem görünen HTML'de hem
`BreadcrumbList` yapılandırılmış verisinde eksiksiz ve tutarlı hâle
getirildi.

- `dizin-olustur.ps1`:
  - `Get-IlgiliYazilar`: oyunun adı yazının etiketlerinde ya da metninde
    geçen yazıları (5/3/2 puan), ardından kurulum/rehber/doğrulama gibi
    genel etiketli yazıları (1 puan) öne alır, tarihle ikinci sıralama
    yapar, en fazla 3 yazı döndürür.
  - `Get-IlgiliOyunlar`: yalnızca yazının etiketinde oyunun adı geçiyorsa
    veya yazı slug'ı oyun slug'ını içeriyorsa bağlar. Genel rehberlerde
    örnek olarak anılan oyunların yanlışlıkla "ilgili" sayılmaması için
    ilk sürümdeki metin araması daraltıldı.
  - Oyun detayına "İlgili rehberler" paneli (başlık + özet), blog yazısına
    "İlgili oyunlar" bloğu eklendi.
  - Blog listesine Mağaza › Blog kırıntısı eklendi; blog yazısı kırıntısı
    Mağaza › Blog › Yazı oldu (önceden yalnızca Blog › Yazı).
  - Kullanılmayan `$blogPostBody` şablonu kaldırıldı (statik blog yazıları
    bu şablonu hiç kullanmıyordu).
- `varliklar/bilesenler.css`: `.ilgili-list` (amber sol çizgi, başlık +
  soluk özet).
- `tests/kontrol.py`: `check_related` eklendi. Her oyun ve blog yazısında
  tam bir `BreadcrumbList` (position 1..n), son öğenin canonical ile
  eşleşmesi, görünen kırıntı adlarının yapılandırılmış veriyle birebir
  aynı olması (HTML varlıkları çözülerek), ilgili bağlantıların var olan
  dosyaya çıkması ve sayfanın kendisine dönmemesi, her oyun sayfasında
  ilgili rehber, her yazıda ilgili yazı bölümü olması doğrulanıyor.

Doğrulama:

- Mind Scanners → "Mind Scanners Türkçe yama nasıl kurulur?" + genel
  rehberler; SCP → "SCP belgeleri v2" + güvenlik yazıları.
- Mind Scanners kurulum ve SCP belgeleri yazıları → ilgili oyun bağlantısı;
  genel rehberlerde yalnızca etiket/slug eşleşen oyunlar bağlanıyor.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; breadcrumb ve ilgili
  bağlantı denetimi dâhil).
- 21 tam sayfa ekran görüntüsü önce/sonra: değişiklik yok (izlenen 7 sayfa
  oyun/blog alt sayfalarını içermiyor).

Değişen dosyalar: `dizin-olustur.ps1`, `varliklar/bilesenler.css`,
`tests/kontrol.py`, üretilen sayfalar, `ILERLEME.md`,
`tests/ekran/adim36/`.
Test sonucu: Tüm kontroller geçti.

## Adım 37 — Blog, kurulum, hakkında ve destek sayfalarını yeni tasarıma uydur

Yapılan iş: Dört statik sayfanın sayfa yolu (breadcrumb) ve başlık düzeni
mağaza/oyun/blog sayfalarıyla aynı kalıba getirildi.

- `kurulum.html` ve `hakkinda.html`: sayfa başlığının üstüne
  "Mağaza › Kurulum" ve "Mağaza › Hakkında" kırıntısı eklendi; `.page-head`
  düzeni korundu.
- `destek.html`: kırıntı `Anasayfa > Destek` (özel ayırıcı karakter, farklı
  yazı boyutu) yerine diğer sayfalarla aynı `Mağaza / Destek` biçimine
  getirildi. `dizin-olustur.ps1` içindeki üretici (satır ~1709) da aynı
  biçime güncellendi; üretim sonrası sayfa birebir aynı kalıyor.
- `varliklar/destek-ek.css`: artık kullanılmayan `.destek-breadcrumb`
  kuralları sadeleştirildi; yalnızca `.destek-page .breadcrumb
  [aria-current="page"]` kalınlığı kaldı, geri kalan görünüm ortak
  `.breadcrumb` bileşeninden geliyor.

Doğrulama:

- Dört sayfa 360/768/1440 px'te gözden geçirildi; kırıntı, başlık, panel
  ve düğme stilleri diğer sayfalarla tutarlı; yatay taşma yok.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px).

Değişen dosyalar: `kurulum.html`, `hakkinda.html`, `destek.html`,
`dizin-olustur.ps1`, `varliklar/destek-ek.css`, `ILERLEME.md`,
`tests/ekran/adim37/`.
Test sonucu: Tüm kontroller geçti.

## Adım 38 — 360 px'te tüm sayfaların tek tek görsel kontrolü

Yapılan iş: 28 sayfa (ana sayfa, 4 oyun, 6 indirme, 10 blog yazısı, blog
listesi, yamalar, destek, kurulum, hakkında, arama, 404) 360 px
genişlikte tek tek açıldı, tam sayfa ekran görüntüsü alındı ve incelendi.

- Her sayfada yatay taşma ölçüldü: **28/28 sayfada 0 px**.
- Görsel incelemede düzeltme gerektiren yeni bir sorun bulunmadı:
  - Kırıntı, başlık, panel ve düğmeler 360 px'te okunaklı ve hizalı.
  - Oyun sayfası galerisi 2 sütuna iniyor, "İlgili rehberler" tek sütun
    akıyor; sürüm uyumluluğu ve uyarı kutusu taşmıyor.
  - İndirme sayfasında sabit "İndir" çubuğu içerikle çakışmıyor, SHA-256
    paneli kapalı hâlde tek satırda duruyor.
  - Blog listesi ve yazıları tek sütun; etiketler satır sonunda sarıyor.
  - Destek sayfası arama kutusu ve filtre düğmeleri ekrana sığıyor.
  - Arama sayfası sonuç kartları ve 404 öneri kartları taşmıyor.
- Ekran görüntüleri `tests/ekran/adim38/` altına kaydedildi.

Doğrulama:

- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; 404 ve arama
  denetimleri dâhil).
- 360 px tam sayfa görüntüleri: 28 dosya, taşma yok.

Değişen dosyalar: `ILERLEME.md`, `tests/ekran/adim38/`.
Test sonucu: Tüm kontroller geçti.

## Adım 39 — Kontrol betiği ve yeni oyun ekleme adımları README'de

Yapılan iş: `README.md` güncel yapıya göre yenilendi; test ve içerik ekleme
akışı belgelendi.

- "Klasör yapısı" güncellendi: `stil.css` yerine dört CSS katmanı
  (`temel`, `duzen`, `bilesenler`, `sayfalar`) ve `destek*.css`, `fontlar/`,
  `veriler/gorseller.json`, `tests/`, `araclar/`, `sunucu.py` eklendi.
- "Yeni oyun ekleme" genişletildi:
  - klasör adı = sayfa adresi (`/oyun/<slug>/`) ve `slug` alanının klasörle
    aynı olması kuralı,
  - örnek `oyun.json` (zorunlu alanlar) ve tüm isteğe bağlı alanlar
    (`uyumluluk` dâhil),
  - `hariciYamalar` ile paket adı + SHA-256 eşleme,
  - `python araclar/webp-olustur.py` ile WebP üretimi ve
    `veriler/gorseller.json`,
  - `dizin-olustur.ps1` çalıştırma ve ardından kontrol betiği.
  - `guncelleme` tarihinin otomatik hesaplandığı, ilgili yazı/oyun
    bağlantılarının etiketlerden kurulduğu notları.
- Yeni "Kontrol betiği" bölümü eklendi: gereksinimler, çalıştırma komutu,
  denetlenen başlıklar (bağlantı/taşma/ray/menü/filtre/arama/indirme/SHA/
  galeri/JS'siz/erişilebilirlik/SEO/görseller), `--shots` ve
  `--update-baseline` seçenekleri, "test geçmeden commit alınmaz" kuralı.

Doğrulama:

- README'de eski `stil.css` ve `Anasayfa` ifadeleri kalmadı.
- Komutlar gerçek betik seçenekleriyle eşleşiyor (`--shots`,
  `--update-baseline`, `araclar/webp-olustur.py`, `sunucu.py`).
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px).

Değişen dosyalar: `README.md`, `ILERLEME.md`.
Test sonucu: Tüm kontroller geçti.

## Adım 40 — Tüm testler, son ekran görüntüleri ve özet rapor

Yapılan iş: PLAN'daki 40 adımın son kapanış turu. Tüm kontroller yeniden
çalıştırıldı, 27 sayfanın 360/768/1440 px tam sayfa görüntüleri
`tests/ekran/adim40/` altına alındı ve site bütün olarak özetlendi.

Son durum:

- **İçerik:** 4 oyun, 6 indirme paketi, 10 blog yazısı.
- **Sayfalar:** 27 dizine açık sayfa (sitemap.xml), ayrıca `noindex`
  `404.html` ve `detay.html`; ikisi de sitemap dışında.
- **Görseller:** 18 kapak/galeri görseli; JPEG 5,46 MB → WebP 2,11 MB
  (%61 küçülme). Her görselde WebP + JPEG yedeği, `width`/`height`,
  `loading="lazy"` (hero hariç) ve `decoding="async"` var.
- **Test kapsamı:** 19 ayrı denetim — bağlantı/görsel/konsol, taşma
  (360/768/1440), kart rayı, menü, filtre, arama (Türkçe karakter),
  indirme + SHA-256, galeri/lightbox, JS'siz görünüm, erişilebilirlik
  (kontrast, alt metin, başlık sırası, odak), `prefers-reduced-motion`,
  404, breadcrumb/ilgili bağlantılar, SEO, sitemap, ana sayfa metni,
  sürüm ayrımı.
- **Sonuç:** `Tüm kontroller geçti (27 sayfa, 360, 768, 1440 px).`

Öne çıkan iyileştirmeler (adım özeti):

| Alan | Yapılan |
| --- | --- |
| Tasarım | Palet + Manrope, 4:5 kartlar, tek amber vurgu, 4 CSS katmanı |
| Gezinme | Yatay kart rayı (ok/klavye/sürükleme), mobil menü, kırıntılar |
| İçerik | Tek kaynaktan oyun/paket sayısı, yama–oyun sürümü ayrımı, SSS akordeonu |
| İndirme | SHA-256 paneli, mobil sabit çubuk, ikinci indir düğmesi, dosya özeti |
| Erişilebilirlik | Skip-link, odak halkası, axe 0 ihlal, `prefers-reduced-motion` |
| Performans | WebP + boyut + lazy, self-hosted font, kullanılmayan CSS/JS temizliği |
| SEO | Benzersiz meta/canonical, `og:*`, JSON-LD (WebPage, VideoGame, SoftwareApplication, FAQPage, BlogPosting, BreadcrumbList), sitemap/robots, ilgili içerik bağlantıları |
| Dayanıklılık | JS kapalıyken tam içerik ve doğrudan indirme bağlantısı, gerçek 404 |

Doğrulama:

- Tüm testler geçti; 27 sayfa × 3 genişlik, arama/404/görsel/SHA dâhil.
- Son ekran görüntüleri `tests/ekran/adim40/` (27 dosya) altında.
- `main` dalına dokunulmadı; çalışma `yenileme` dalında, `PLAN.md`
  sürüm kontrolü dışında bırakıldı.

Değişen dosyalar: `ILERLEME.md`, `tests/ekran/adim40/`.
Test sonucu: Tüm kontroller geçti.

## Denetim turu 1 — Arama sayfası ve sitemap `lastmod`

PLAN'ın 40 sonrası denetim turu kapsamında site bir kez daha gözden
geçirildi. İki gerçek bulgu düzeltildi.

**Bulgu 1 — Arama sonuç sayfası dizine açıktı.** `ara.html` sitemap'te yer
alıyordu ve `noindex` taşımıyordu. `?q=` ile sonsuz sayıda sonuç adresi
oluşabildiği için arama sayfaları genelde dizine alınmaz.

- `ara.html`: `<meta name="robots" content="noindex, follow">` eklendi.
- `dizin-olustur.ps1`: `ara.html` sitemap listesinden çıkarıldı.

**Bulgu 2 — Statik sayfaların `lastmod` değeri her üretimde "bugün"
oluyordu.** Bu, arama motorlarına sayfaların sürekli değiştiği sinyalini
veriyordu.

- `dizin-olustur.ps1`: `Get-SonDegisiklik` eklendi. Statik sayfaların
  (`/`, `yamalar`, `destek`, `hakkinda`, `kurulum`, `blog/`) `lastmod`
  değeri artık dosyanın son git commit tarihinden geliyor; git yoksa dosya
  değişiklik zamanına düşüyor.
- `tests/kontrol.py`: sitemap `lastmod` değerlerinin `YYYY-MM-DD`
  biçiminde ve gelecekte olmadığı doğrulanıyor.

Doğrulama:

- `sitemap.xml`: 26 adres; `ara.html`, `404.html`, `detay.html` yok.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px).

Değişen dosyalar: `ara.html`, `dizin-olustur.ps1`, `sitemap.xml`,
`tests/kontrol.py`, `ILERLEME.md`.
Test sonucu: Tüm kontroller geçti.

## Denetim turu 2 — Sayfa türüne göre `og:type`

**Bulgu — Tüm sayfalar `og:type=website` bildiriyordu.** Oyun ve indirme
sayfaları ile rehber yazıları `website` olarak paylaşılıyordu; içerik türü
sosyal platformlara ve arama motorlarına yanlış aktarılıyordu.

- `dizin-olustur.ps1`: oyun detayı ve blog yazısı `article`, indirme
  sayfası `product` olarak işaretlendi. Ana sayfa, yamalar, destek,
  hakkında ve arama `website` kalıyor; kurulum rehberi `article`.
- `tests/kontrol.py`: `check_seo` artık her sayfanın `og:type` değerini
  yoluyla eşleştiriyor (oyun/blog/kurulum `article`, indirme `product`,
  diğerleri `website`).

Doğrulama:

- Oyun `article`, indirme `product`, blog yazısı `article`, ana sayfa
  `website`.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px).

Değişen dosyalar: `dizin-olustur.ps1`, üretilen sayfalar,
`tests/kontrol.py`, `ILERLEME.md`.
Test sonucu: Tüm kontroller geçti.

## Denetim turu 3 — Blog kapak görselleri

**Bulgu — Blog yazılarının kapak görseli yoktu.** `blog.json` içindeki
`kapak` alanı tüm yazılarda boştu; blog listesi kartları görselsiz, sosyal
paylaşımda ise hep genel site görseli çıkıyordu. Bu bir kod eksiği değil,
içerik eksikliğiydi.

- `araclar/blog-kapak.py` eklendi. Her `blogu/<yazi>/yazi.json` için
  1200×630 JPEG kapak üretir:
  - sitenin koyu zemin (`#111318`/`#171a20`) ve tek amber (`#f2b544`)
    paleti; slug'a göre üç farklı soyut vurgu (halka, yuvarlak köşe,
    diyagonal),
  - başlık otomatik sarılır, taşarsa punto küçülür (en fazla 3 satır),
  - üstte "YAMALIK BLOG", altta tarih + ilk etiket, en altta amber şerit.
  - `--zorla` verilmedikçe var olan kapak korunur.
- 10 yazı için kapak üretildi ve `araclar/webp-olustur.py` ile WebP
  kopyaları çıkarıldı (kapaklar toplam ~500 KB JPEG, ~210 KB WebP).
- `araclar/webp-olustur.py`: `blogu/*/kapak.jpg` dosyaları da taranacak
  şekilde genişletildi; `veriler/gorseller.json` 18 → 28 kayıt.
- `varliklar/sayfalar.css`: `.blog-card img` için `height: auto` eklendi.
  Kapakların `width`/`height` özniteliği 16:9 kutuyla çakışıp kart
  görselini 630 px yüksekliğe çıkarıyordu; artık kart 16:9 kalıyor.
- `dizin-olustur.ps1`: blog yazısı kapağı `loading="eager"` (sayfanın üst
  görseli) olarak işaretlendi.
- `README.md`: blog kapak üretimi ve `blog-kapak.py` belgelendi.

Doğrulama:

- Blog listesi 1440 px: kartlar 16:9 kapaklı, başlık/tarih/etiket düzeni
  bozulmadan; yazı sayfasında kapak başlığın altında.
- `og:image` ve `BlogPosting.image` artık her yazıda kendi kapağını
  gösteriyor.
- Kontrol betiği geçti (27 sayfa, 360/768/1440 px; görsel boyut/WebP
  denetimi dâhil).

Değişen dosyalar: `araclar/blog-kapak.py`, `araclar/webp-olustur.py`,
`dizin-olustur.ps1`, `varliklar/sayfalar.css`, `blogu/*/kapak.jpg`,
`blogu/*/kapak.webp`, `veriler/gorseller.json`, üretilen blog sayfaları,
`README.md`, `ILERLEME.md`.
Test sonucu: Tüm kontroller geçti.

