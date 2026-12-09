using System;
using System.Collections.Generic;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>Yedekten geri yukleme ve yamanin ekledigi dosyalarin silinmesi.</summary>
    public static class GeriAlma
    {
        public static void YedektenGeriYukle(YedekKaydi kayit, string yedekKlasoru, string oyunKlasoru)
        {
            if (kayit == null) throw new YamalikHatasi("Yedek kaydi yok.");
            YedektenGeriAl(kayit, yedekKlasoru, oyunKlasoru, new List<string>());
        }

        internal static void YedektenGeriAl(YedekKaydi kayit, string yedekKlasoru,
                                            string oyunKlasoru, List<string> olusturulanKlasorler)
        {
            var kok = Path.GetFullPath(oyunKlasoru);

            if (kayit.dosyalar != null)
            {
                for (var i = kayit.dosyalar.Count - 1; i >= 0; i--)
                {
                    var dosya = kayit.dosyalar[i];
                    var hedef = YolGuvenligi.Birlestir(kok, dosya.path);
                    try
                    {
                        if (dosya.vardi)
                        {
                            var yedekYolu = YedekYoneticisi.YedekDosyaYolu(yedekKlasoru, dosya.path);
                            if (File.Exists(yedekYolu))
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(hedef));
                                File.Copy(yedekYolu, hedef, true);
                            }
                        }
                        else if (File.Exists(hedef))
                        {
                            File.Delete(hedef);
                        }
                    }
                    catch (Exception ex)
                    {
                        Gunluk.Yaz("Geri alma dosya hatasi " + dosya.path + ": " + ex.Message);
                    }
                }
            }

            if (kayit.eklenen != null)
            {
                foreach (var goreli in kayit.eklenen)
                {
                    try
                    {
                        var hedef = YolGuvenligi.Birlestir(kok, goreli);
                        if (File.Exists(hedef)) File.Delete(hedef);
                    }
                    catch (Exception ex)
                    {
                        Gunluk.Yaz("Eklenen dosya silinemedi " + goreli + ": " + ex.Message);
                    }
                }
            }

            if (olusturulanKlasorler != null)
            {
                for (var i = olusturulanKlasorler.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        var klasor = olusturulanKlasorler[i];
                        if (Directory.Exists(klasor) && Directory.GetFileSystemEntries(klasor).Length == 0)
                            Directory.Delete(klasor);
                    }
                    catch { }
                }
            }
        }

        public static void GeriAl(string gameId)
        {
            var klasor = YedekYoneticisi.SonYedekKlasoru(gameId);
            if (klasor == null)
                throw new YamalikHatasi("Geri alinacak bir yedek bulunamadi.");

            var kayit = YedekYoneticisi.Oku(klasor);
            if (kayit == null)
                throw new YamalikHatasi("Yedek kaydi okunamadi: " + klasor);
            if (kayit.geriAlindi)
                throw new YamalikHatasi("Bu yedek zaten geri alinmis.");

            GeriYukle(kayit, klasor);
        }

        /// <summary>Oyun guncellenmisse geri almak yerine magaza dogrulamasina yonlendirmek gerekir.</summary>
        public static bool BuildIdDegistiMi(YedekKaydi kayit)
        {
            if (kayit == null || string.IsNullOrEmpty(kayit.buildId)) return false;
            if (!kayit.steamAppId.HasValue) return false;
            var konum = SteamBulucu.Bul(kayit.steamAppId.Value);
            if (konum == null) return false;
            return !string.Equals(konum.BuildId, kayit.buildId, StringComparison.OrdinalIgnoreCase);
        }

        private static void GeriYukle(YedekKaydi kayit, string klasor)
        {
            if (!Directory.Exists(kayit.oyunKlasoru))
                throw new YamalikHatasi("Oyun klasoru artik yok: " + kayit.oyunKlasoru);

            YedektenGeriYukle(kayit, klasor, kayit.oyunKlasoru);

            kayit.geriAlindi = true;
            YedekYoneticisi.Kaydet(kayit, klasor);
            Gunluk.Yaz("Geri alindi: " + kayit.paketAdi + " (" + kayit.gameId + ")");
        }
    }
}
