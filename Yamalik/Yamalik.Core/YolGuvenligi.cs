using System;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>
    /// Paket icindeki yollarin oyun klasoru disina cikmasini engeller (zip-slip).
    /// </summary>
    public static class YolGuvenligi
    {
        public static string Temizle(string goreli)
        {
            if (string.IsNullOrWhiteSpace(goreli))
                throw new YamalikHatasi("Bos dosya yolu.");

            var s = goreli.Replace('\\', '/').Trim();
            while (s.StartsWith("./", StringComparison.Ordinal)) s = s.Substring(2);

            if (s.StartsWith("/", StringComparison.Ordinal))
                throw new YamalikHatasi("Mutlak yol reddedildi: " + goreli);
            if (s.Length >= 2 && s[1] == ':')
                throw new YamalikHatasi("Surucu yolu reddedildi: " + goreli);

            var parcalar = s.Split('/');
            foreach (var p in parcalar)
            {
                if (p.Length == 0 || p == "." || p == "..")
                    throw new YamalikHatasi("Gecersiz yol bileseni: " + goreli);
                if (p.IndexOf(':') >= 0)
                    throw new YamalikHatasi("Gecersiz yol bileseni: " + goreli);
                if (p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new YamalikHatasi("Gecersiz dosya adi: " + goreli);
            }
            return string.Join("/", parcalar);
        }

        public static string Birlestir(string kok, string goreli)
        {
            var temiz = Temizle(goreli);
            var kokTam = Path.GetFullPath(kok).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var hedef = Path.GetFullPath(Path.Combine(kokTam, temiz.Replace('/', Path.DirectorySeparatorChar)));
            var sinir = kokTam + Path.DirectorySeparatorChar;
            if (!hedef.StartsWith(sinir, StringComparison.OrdinalIgnoreCase))
                throw new YamalikHatasi("Hedef klasor disina cikilamaz: " + goreli);
            return hedef;
        }

        /// <summary>Dosya adi olarak kullanilabilecek guvenli bir parca uretir.</summary>
        public static string GuvenliAd(string deger)
        {
            if (string.IsNullOrEmpty(deger)) return "diger";
            var sb = new System.Text.StringBuilder();
            foreach (var c in deger)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            }
            var sonuc = sb.ToString();
            return sonuc.Length == 0 ? "diger" : sonuc;
        }
    }
}
