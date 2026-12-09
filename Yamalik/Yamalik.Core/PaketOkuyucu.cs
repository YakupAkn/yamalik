using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Yamalik.Core
{
    /// <summary>Paket okuma ve SHA-256 dogrulama.</summary>
    public static class PaketOkuyucu
    {
        public const string ManifestAdi = "manifest.json";

        public static Paket Oku(string zipYolu)
        {
            if (!File.Exists(zipYolu))
                throw new YamalikHatasi("Paket dosyasi bulunamadi: " + zipYolu);
            if (!string.Equals(Path.GetExtension(zipYolu), ".zip", StringComparison.OrdinalIgnoreCase))
                throw new YamalikHatasi("Paket bir .zip dosyasi olmali.");

            using (var arsiv = ZipFile.OpenRead(zipYolu))
            {
                var girdi = ManifestGirdisi(arsiv);
                if (girdi == null)
                    throw new YamalikHatasi("Bu pakette manifest.json yok. Paket kurulum yardimcisi icin hazirlanmamis.");

                string json;
                using (var okuyucu = new StreamReader(girdi.Open(), Encoding.UTF8, true))
                    json = okuyucu.ReadToEnd();

                YamaManifesti manifest;
                try
                {
                    manifest = JsonYardim.Oku<YamaManifesti>(json);
                }
                catch (Exception ex)
                {
                    throw new YamalikHatasi("manifest.json okunamadi: " + ex.Message, ex);
                }

                ManifestiKontrol(manifest);

                var paket = new Paket { ZipYolu = zipYolu, Manifest = manifest };
                var indeks = GirsiIndeksi(arsiv);
                long toplam = 0;

                foreach (var dosya in manifest.files)
                {
                    var arsivAdi = string.IsNullOrEmpty(dosya.inZip) ? dosya.path : dosya.inZip;
                    arsivAdi = YolGuvenligi.Temizle(arsivAdi);
                    dosya.path = YolGuvenligi.Temizle(dosya.path);
                    dosya.inZip = arsivAdi;

                    ZipArchiveEntry eslesme;
                    if (!indeks.TryGetValue(arsivAdi, out eslesme))
                        throw new YamalikHatasi("Arsivde dosya yok: " + arsivAdi);

                    paket.Dosyalar.Add(dosya);
                    toplam += eslesme.Length;
                }

                paket.ToplamBayt = toplam;
                return paket;
            }
        }

        /// <summary>Her dosyanin SHA-256 degerini manifest ile karsilastirir.</summary>
        public static void Dogrula(Paket paket, Action<int, string> ilerleme)
        {
            if (paket == null) throw new YamalikHatasi("Paket okunmadi.");

            using (var arsiv = ZipFile.OpenRead(paket.ZipYolu))
            {
                var indeks = GirsiIndeksi(arsiv);
                var sayac = 0;
                foreach (var dosya in paket.Dosyalar)
                {
                    sayac++;
                    if (ilerleme != null)
                        ilerleme((int)(sayac * 100.0 / paket.Dosyalar.Count), "Dogrulaniyor: " + dosya.path);

                    ZipArchiveEntry girdi;
                    if (!indeks.TryGetValue(dosya.inZip, out girdi))
                        throw new YamalikHatasi("Arsivde dosya yok: " + dosya.inZip);

                    string ozet;
                    using (var akis = girdi.Open())
                        ozet = Ozetle(akis);

                    if (string.IsNullOrEmpty(dosya.sha256))
                        throw new YamalikHatasi("Manifestte SHA-256 bos: " + dosya.path);

                    if (!string.Equals(ozet, dosya.sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                        throw new YamalikHatasi(
                            "Bozuk veya degistirilmis dosya: " + dosya.path +
                            "\nBeklenen: " + dosya.sha256 + "\nBulunan:  " + ozet);
                }
            }
            if (ilerleme != null) ilerleme(100, "Paket dogrulandi.");
        }

        public static string Ozetle(Stream akis)
        {
            using (var sha = SHA256.Create())
            {
                var bayt = sha.ComputeHash(akis);
                var sb = new StringBuilder(bayt.Length * 2);
                foreach (var b in bayt) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static string DosyaOzeti(string yol)
        {
            using (var fs = File.OpenRead(yol))
                return Ozetle(fs);
        }

        private static ZipArchiveEntry ManifestGirdisi(ZipArchive arsiv)
        {
            foreach (var girdi in arsiv.Entries)
            {
                var ad = girdi.FullName.Replace('\\', '/');
                if (string.Equals(ad, ManifestAdi, StringComparison.OrdinalIgnoreCase))
                    return girdi;
            }
            return null;
        }

        private static Dictionary<string, ZipArchiveEntry> GirsiIndeksi(ZipArchive arsiv)
        {
            var indeks = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var girdi in arsiv.Entries)
            {
                if (girdi.FullName.EndsWith("/", StringComparison.Ordinal)) continue;
                var ad = girdi.FullName.Replace('\\', '/');
                indeks[ad] = girdi;
            }
            return indeks;
        }

        private static void ManifestiKontrol(YamaManifesti m)
        {
            if (m == null) throw new YamalikHatasi("Manifest bos.");
            if (m.manifestVersion > 1)
                throw new YamalikHatasi("Bu paket daha yeni bir yardimci surumu istiyor (manifest v" + m.manifestVersion + ").");
            if (m.files == null || m.files.Count == 0)
                throw new YamalikHatasi("Manifestte kurulacak dosya listesi bos.");
            if (string.IsNullOrEmpty(m.id) && string.IsNullOrEmpty(m.gameId))
                throw new YamalikHatasi("Manifestte oyun kimligi yok.");
        }
    }
}
