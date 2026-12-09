using System;
using System.Collections.Generic;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>Yedek klasorlerini ve yedek.json dosyalarini yonetir.</summary>
    public static class YedekYoneticisi
    {
        public const string KayitAdi = "yedek.json";

        public static string OyunKlasoru(string gameId)
        {
            var guvenli = YolGuvenligi.GuvenliAd(gameId);
            return Path.Combine(YamalikYollari.Yedekler, guvenli);
        }

        public static string YeniYedekKlasoru(string gameId, string oyunKlasoru)
        {
            var kok = OyunKlasoru(gameId);
            Directory.CreateDirectory(kok);
            var taban = Path.Combine(kok, DateTime.Now.ToString("yyyy-MM-dd_HHmmss"));
            var aday = taban;
            var sayac = 2;
            while (Directory.Exists(aday))
            {
                aday = taban + "_" + sayac;
                sayac++;
            }
            Directory.CreateDirectory(aday);
            Directory.CreateDirectory(Path.Combine(aday, "dosyalar"));
            return aday;
        }

        public static void Kaydet(YedekKaydi kayit, string yedekKlasoru)
        {
            Directory.CreateDirectory(yedekKlasoru);
            var json = JsonYardim.Yaz(kayit);
            File.WriteAllText(Path.Combine(yedekKlasoru, KayitAdi), json, new System.Text.UTF8Encoding(false));
        }

        public static YedekKaydi Oku(string yedekKlasoru)
        {
            var yol = Path.Combine(yedekKlasoru, KayitAdi);
            if (!File.Exists(yol)) return null;
            try
            {
                return JsonYardim.Oku<YedekKaydi>(File.ReadAllText(yol));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>En yeni yedek klasorunu (geri alinmamis olanlari tercih ederek) dondurur.</summary>
        public static string SonYedekKlasoru(string gameId)
        {
            var kok = OyunKlasoru(gameId);
            if (!Directory.Exists(kok)) return null;

            var adaylar = new List<string>(Directory.GetDirectories(kok));
            adaylar.Sort(StringComparer.OrdinalIgnoreCase);
            adaylar.Reverse();

            string yedekli = null;
            foreach (var klasor in adaylar)
            {
                var kayit = Oku(klasor);
                if (kayit == null) continue;
                if (!kayit.geriAlindi) return klasor;
                if (yedekli == null) yedekli = klasor;
            }
            return yedekli;
        }

        public static string YedekDosyaYolu(string yedekKlasoru, string goreli)
        {
            return YolGuvenligi.Birlestir(Path.Combine(yedekKlasoru, "dosyalar"), goreli);
        }
    }
}
