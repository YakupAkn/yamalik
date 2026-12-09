# Yamalık · Kurulum Yardımcısı

Siteden indirilen Türkçe yama paketlerini oyun klasörüne kuran küçük Windows aracı.
Python, .NET kurulumu veya ek DLL gerektirmez; **tek `.exe`** olarak çalışır
(Windows 10/11'de hazır gelen .NET Framework 4.8 ile derlenir).

## Kullanım

Arayüz dört adımdan oluşur; her adımda altta **Geri** ve **Devam** düğmeleri vardır.

| Adım | Ne yapılır |
| --- | --- |
| **1 · Yama paketi** | `.zip` sürükle-bırak veya `Dosya seç…`. Paket okunur, `manifest.json` doğrulanır, içerik özeti gösterilir. |
| **2 · Oyun klasörü** | `Gözat…`, `Steam'de bul` veya klasörü pencereye sürükle. Kurulacak dosya listesi burada görünür. |
| **3 · Kontrol** | Kurulum özeti ve güvenlik kontrolleri. `Yama Uygula` ile kurulum başlar. |
| **4 · Kurulum** | Yüzdelik ilerleme, işlem günlüğü, sonuç bildirimi. `Kurulumu geri al` ve `Oyunu başlat` burada. |

Paket içindeki `manifest.json` sayesinde araç hangi dosyaların nereye
kopyalanacağını, SHA-256 değerlerini ve hedef alt klasörü bilir.

Adımlar arasında sol taraftaki akıştan geri dönebilirsin; `Enter` ileri,
`Esc` geri gider.

## Ne yapar, ne yapmaz

- ✅ Kurulumdan önce **SHA-256 doğrulaması** yapar; bozuk/oynanmış paketi reddeder.
- ✅ Yalnızca yamanın dokunacağı dosyaları yedekler (oyunun tamamını değil).
- ✅ Oyun açıksa (dosya kilitliyse) kuruluma başlamaz.
- ✅ Her dosyayı önce geçici ada yazar; hata olursa o ana kadarki değişiklikleri geri alır.
- ✅ Yamanın **eklediği** dosyaları geri almada siler.
- ✅ Oyun güncellenmişse (Steam build ID değiştiyse) eski yedeği geri yüklemek yerine
  `steam://validate/...` önerir.
- ❌ Mağazadan indirme yapmaz (v1). Paketi kullanıcı siteden indirir.
- ❌ Kendi kendini güncellemez (imzasız exe'de antivirüs riski yüzünden v1'de yok).

## Dosya konumları

```
%AppData%\Yamalik\
  settings.json          son paket / son oyun klasörü / build ID
  backups\<oyun>\<tarih>\  yedeklenen dosyalar + yedek.json
  logs\yyyy-MM-dd.log      kurulum ve geri alma kayıtları
```

## Manifest biçimi

```json
{
  "manifestVersion": 1,
  "id": "scp-containment-breach-scp-cb-turkce-yama",
  "gameId": "scp-containment-breach",
  "game": "SCP: Containment Breach",
  "name": "Metinler",
  "version": "1.1.0",
  "target": "Data",
  "steamAppId": null,
  "files": [
    { "path": "Data/strings.ini", "inZip": "Turkce/Data/strings.ini", "sha256": "…", "size": 43311 }
  ]
}
```

`path` oyun klasörüne göre göreli nihai yoldur. `..`, sürücü harfi, mutlak yol ve
`:` içeren yollar reddedilir (zip-slip koruması).

### Manifest nereden geliyor?

`dizin-olustur.ps1` her çalıştığında `indirler/` altındaki paketleri tarar,
`oyunlar/<slug>/oyun.json` içindeki `yamaKurulum` ayarına göre dosya listesini ve
hash'leri üretir, `manifest.json`'ı zip'e yazar. Ayar örneği:

```json
"yamaKurulum": {
  "SCP-CB-Turkce-Yama.zip": {
    "hedef": "Data",
    "kaynak": "Turkce/Data",
    "haric": ["OKU-BENI.txt"]
  }
}
```

- `hedef`: oyun klasörüne göre hedef alt klasör.
- `kaynak`: zip içinde yalnızca bu ön ekin altındaki dosyalar kurulur (isteğe bağlı).
- `haric`: kurulmayacak zip girdileri (README gibi).
- `steamAppId`: verilirse `Steam'de bul` çalışır.

## Derleme

```powershell
powershell -ExecutionPolicy Bypass -File .\Yamalik\derle.ps1 -Test
powershell -ExecutionPolicy Bypass -File .\Yamalik\derle.ps1 -Calistir
```

- `derle.ps1` Windows'taki `csc.exe` ile derler; SDK gerekmez.
- `-Test` yedekleme/geri alma ve yol güvenliği testlerini çalıştırır.

## Proje yapısı

```
Yamalik/
  Yamalik.App/     arayüz (WinForms, özel çizilmiş tema, adım ekranları)
    Tema.cs          renkler, fontlar, yuvarlak köşe/ikon çizimi
    Bilesenler.cs    yuvarlak buton, kart, adım göstergesi, sürükle alanı…
    Zemin.cs         gradyan arka plan
    AnaForm.cs       4 adımlı akış ve tüm etkileşim
    Program.cs       giriş noktası
  Yamalik.Core/    Modeller, JsonYardim, YolGuvenligi, PaketOkuyucu,
                   SteamBulucu, OyunKontrol, YedekYoneticisi,
                   KurulumYapici, GeriAlma, Ayarlar, Kaynaklar, Gunluk
  Yamalik.Tests/   bağımlılıksız test çalıştırıcısı
  deneme-oyun/     güvenli deneme için sahte oyun klasörü (git'e girmez)
  derle.ps1        derleme + test
  kesit.ps1        geliştirme: adım ekran görüntüsü alır
```

## Bilinen sınırlar (v1)

- İmzasız `.exe` olduğu için SmartScreen "Windows korumalı" uyarısı gösterebilir.
  Kod imzalama sertifikası alınınca bu uyarı kalkar.
- Steam kimliği tanımlı olmayan paketlerde `Steam'de bul` oyun adına göre
  kütüphaneyi tarar; bulamazsa klasörü elle seçersin (SCP:CB gibi).
- GitHub Releases'ten indirme, Epic/GOG bulucu ve kendi güncellemesi ileride eklenecek.
