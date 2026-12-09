using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Yamalik.Core
{
    public class OyunKonumu
    {
        public string Klasor { get; set; }
        public string BuildId { get; set; }
        public int? SteamAppId { get; set; }
        public string Kaynak { get; set; }
    }

    /// <summary>Steam kutuphanelerini tarayip oyun klasorunu ve build ID'sini bulur.</summary>
    public static class SteamBulucu
    {
        public static OyunKonumu Bul(int appId)
        {
            var kok = SteamKoku();
            if (string.IsNullOrEmpty(kok)) return null;

            foreach (var kutuphane in Kutuphaneler(kok))
            {
                var acf = Path.Combine(kutuphane, "steamapps", "appmanifest_" + appId + ".acf");
                if (!File.Exists(acf)) continue;

                string icerik;
                try { icerik = File.ReadAllText(acf); }
                catch { continue; }

                var klasorAdi = Deger(icerik, "installdir");
                if (string.IsNullOrEmpty(klasorAdi)) continue;

                var oyunKlasoru = Path.Combine(kutuphane, "steamapps", "common", klasorAdi);
                if (!Directory.Exists(oyunKlasoru)) continue;

                return new OyunKonumu
                {
                    Klasor = oyunKlasoru,
                    BuildId = Deger(icerik, "buildid"),
                    SteamAppId = appId,
                    Kaynak = "steam"
                };
            }
            return null;
        }

        public static string SteamKoku()
        {
            var adaylar = new List<string>();

            var hkcu = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!string.IsNullOrEmpty(hkcu)) adaylar.Add(hkcu);

            var hklm = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
            if (!string.IsNullOrEmpty(hklm)) adaylar.Add(hklm);

            var hklm32 = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath", null) as string;
            if (!string.IsNullOrEmpty(hklm32)) adaylar.Add(hklm32);

            foreach (var aday in adaylar)
            {
                if (Directory.Exists(aday)) return aday;
            }
            return null;
        }

        public static List<string> Kutuphaneler(string steamKoku)        {
            var liste = new List<string>();
            Ekle(liste, steamKoku);

            var vdf = Path.Combine(steamKoku, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf)) return liste;

            string icerik;
            try { icerik = File.ReadAllText(vdf); }
            catch { return liste; }

            // Yeni format: "path"  "D:\\SteamLibrary"
            foreach (Match m in Regex.Matches(icerik, "\"path\"\\s*\"([^\"]+)\""))
                Ekle(liste, m.Groups[1].Value.Replace("\\\\", "\\"));

            // Eski format: "1"  "D:\\SteamLibrary"
            foreach (Match m in Regex.Matches(icerik, "\"\\d+\"\\s*\"([A-Za-z]:[^\"]+)\""))
                Ekle(liste, m.Groups[1].Value.Replace("\\\\", "\\"));

            return liste;
        }

        /// <summary>
        /// Steam kimligi olmayan paketler icin: kutuphane klasorlerini oyun adina
        /// benzerlikle tarar. Yanlis oyun secmemek icin yalnizca guclu eslesme kabul edilir.
        /// </summary>
        public static OyunKonumu AdaGoreBul(string oyunAdi)
        {
            if (string.IsNullOrWhiteSpace(oyunAdi)) return null;

            var kok = SteamKoku();
            if (string.IsNullOrEmpty(kok)) return null;

            var hedef = Normalize(oyunAdi);
            if (hedef.Length < 4) return null;

            foreach (var kutuphane in Kutuphaneler(kok))
            {
                var ortak = Path.Combine(kutuphane, "steamapps", "common");
                if (!Directory.Exists(ortak)) continue;

                foreach (var klasor in Directory.GetDirectories(ortak))
                {
                    var ad = Normalize(Path.GetFileName(klasor));
                    if (ad.Length == 0) continue;
                    if (ad == hedef || ad.Contains(hedef) || hedef.Contains(ad))
                    {
                        return new OyunKonumu
                        {
                            Klasor = klasor,
                            BuildId = null,
                            SteamAppId = null,
                            Kaynak = "steam-isim"
                        };
                    }
                }
            }
            return null;
        }

        private static string Normalize(string deger)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in deger.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static void Ekle(List<string> liste, string yol)
        {
            if (string.IsNullOrEmpty(yol)) return;
            var tam = Path.GetFullPath(yol);
            foreach (var mevcut in liste)
            {
                if (string.Equals(mevcut, tam, StringComparison.OrdinalIgnoreCase)) return;
            }
            liste.Add(tam);
        }

        private static string Deger(string icerik, string anahtar)
        {
            var m = Regex.Match(icerik, "\"" + Regex.Escape(anahtar) + "\"\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
