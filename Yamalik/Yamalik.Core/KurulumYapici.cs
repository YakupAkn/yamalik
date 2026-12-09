using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Yamalik.Core
{
    /// <summary>
    /// Secmeli yedek + kurulum. Her dosya once gecici ada yazilir, sonra yerine tasinir.
    /// Herhangi bir adimda hata olursa o ana kadar yapilanlar geri alinir.
    /// </summary>
    public static class KurulumYapici
    {
        public class Sonuc
        {
            public YedekKaydi Yedek { get; set; }
            public string YedekKlasoru { get; set; }
            public string Mesaj { get; set; }
        }

        public static Sonuc Kur(Paket paket, string oyunKlasoru,
                                string buildId, int? steamAppId,
                                Action<int, string> ilerleme)
        {
            if (paket == null) throw new YamalikHatasi("Paket okunmadi.");
            if (!Directory.Exists(oyunKlasoru))
                throw new YamalikHatasi("Oyun klasoru bulunamadi: " + oyunKlasoru);

            var kok = Path.GetFullPath(oyunKlasoru);
            var gameId = GameId(paket.Manifest);
            var yedekKlasoru = YedekYoneticisi.YeniYedekKlasoru(gameId, kok);

            var kayit = new YedekKaydi
            {
                gameId = gameId,
                oyunKlasoru = kok,
                paketId = paket.Manifest.id,
                paketAdi = paket.Manifest.GorunenAd,
                paketSurum = paket.Manifest.version,
                tarih = DateTime.Now.ToString("s"),
                buildId = buildId,
                steamAppId = steamAppId,
                geriAlindi = false
            };

            var tamamlanan = new List<YedekDosya>();
            var olusturulanKlasorler = new List<string>();

            try
            {
                using (var arsiv = ZipFile.OpenRead(paket.ZipYolu))
                {
                    var indeks = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
                    foreach (var girdi in arsiv.Entries)
                    {
                        if (girdi.FullName.EndsWith("/", StringComparison.Ordinal)) continue;
                        indeks[girdi.FullName.Replace('\\', '/')] = girdi;
                    }

                    var sayac = 0;
                    foreach (var dosya in paket.Dosyalar)
                    {
                        sayac++;
                        if (ilerleme != null)
                            ilerleme((int)((sayac - 1) * 100.0 / paket.Dosyalar.Count), "Kuruluyor: " + dosya.path);

                        var hedef = YolGuvenligi.Birlestir(kok, dosya.path);
                        var hedefKlasor = Path.GetDirectoryName(hedef);
                        if (!Directory.Exists(hedefKlasor))
                        {
                            Directory.CreateDirectory(hedefKlasor);
                            olusturulanKlasorler.Add(hedefKlasor);
                        }

                        var vardi = File.Exists(hedef);
                        var kayitDosya = new YedekDosya { path = dosya.path, vardi = vardi };

                        if (vardi)
                        {
                            // Sadece yamanin dokunacagi dosyalar yedeklenir.
                            var yedekYolu = YedekYoneticisi.YedekDosyaYolu(yedekKlasoru, dosya.path);
                            Directory.CreateDirectory(Path.GetDirectoryName(yedekYolu));
                            File.Copy(hedef, yedekYolu, true);
                            kayitDosya.sha256 = PaketOkuyucu.DosyaOzeti(hedef);
                        }
                        else
                        {
                            kayit.eklenen.Add(dosya.path);
                        }
                        tamamlanan.Add(kayitDosya);

                        ZipArchiveEntry girdi;
                        if (!indeks.TryGetValue(dosya.inZip ?? dosya.path, out girdi))
                            throw new YamalikHatasi("Arsivde dosya yok: " + dosya.inZip);

                        var gecici = hedef + ".ymk-" + Guid.NewGuid().ToString("N") + ".tmp";
                        using (var kaynak = girdi.Open())
                        using (var hedefAkis = File.Create(gecici))
                            kaynak.CopyTo(hedefAkis);

                        // Dogrulanmis icerigi bir kez daha kontrol et: diskte bozulma olmasin.
                        var yazilan = PaketOkuyucu.DosyaOzeti(gecici);
                        if (!string.Equals(yazilan, dosya.sha256, StringComparison.OrdinalIgnoreCase))
                            throw new YamalikHatasi("Yazilan dosya dogrulanamadi: " + dosya.path);

                        DosyayiYerlestir(gecici, hedef, vardi);
                    }
                }

                kayit.dosyalar = tamamlanan;
                YedekYoneticisi.Kaydet(kayit, yedekKlasoru);
                if (ilerleme != null) ilerleme(100, "Kurulum tamamlandi.");

                return new Sonuc
                {
                    Yedek = kayit,
                    YedekKlasoru = yedekKlasoru,
                    Mesaj = paket.Manifest.GorunenAd + " kuruldu."
                };
            }
            catch (Exception ex)
            {
                // O ana kadar yazilanlari geri al.
                try
                {
                    kayit.dosyalar = tamamlanan;
                    GeriAlma.YedektenGeriAl(kayit, yedekKlasoru, kok, olusturulanKlasorler);
                    Gunluk.Yaz("KURULUM HATASI geri alindi: " + ex.Message);
                }
                catch (Exception geriAlHatasi)
                {
                    Gunluk.Yaz("GERI ALMA BASARISIZ: " + geriAlHatasi);
                }
                throw new YamalikHatasi("Kurulum yarida kaldi, yapilan degisiklikler geri alindi. " + ex.Message, ex);
            }
        }

        public static string GameId(YamaManifesti m)
        {
            if (m == null) return "diger";
            if (!string.IsNullOrEmpty(m.gameId)) return m.gameId;
            if (!string.IsNullOrEmpty(m.id)) return m.id;
            return "diger";
        }

        private static void DosyayiYerlestir(string gecici, string hedef, bool hedefVardi)
        {
            if (hedefVardi)
            {
                var ozellik = File.GetAttributes(hedef);
                if ((ozellik & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    File.SetAttributes(hedef, ozellik & ~FileAttributes.ReadOnly);
                File.Replace(gecici, hedef, null);
            }
            else
            {
                File.Move(gecici, hedef);
            }
        }
    }
}
