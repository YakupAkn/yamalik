# Arşiv: Cry of Fear

2026-12-07 tarihinde siteden kaldırıldı.

## Neden arşivlendi

Oyunun dil dosyaları yapısı çeviri için uygun çıkmadı; yama üretmek
pratik değildi. Yerine başka bir oyun seçildi.

## İçerik

| Dosya | Açıklama |
| --- | --- |
| `oyun.json` | Oyun sayfası tanımı (v0.1.0, taslak durumda) |
| `kapak.jpg` | Steam mağaza kapağı, 460x215 |
| `galeri/1-3.jpg` | Steam ekran görüntüleri, 1920x1080 |

Taslak indirme paketi (`Cry-of-Fear-Turkce-Yama.zip`, 384 B, içi boş)
arşive alınmadı; hiçbir çeviri içermiyordu.

## Geri yüklemek için

```powershell
Move-Item .\arsiv\cry-of-fear .\oyunlar\cry-of-fear
powershell -ExecutionPolicy Bypass -File .\dizin-olustur.ps1
```

Not: `oyunlar/*/yamalar/*` depoya girmediği için geri yüklemede yama
paketini yeniden oluşturmak gerekir.
