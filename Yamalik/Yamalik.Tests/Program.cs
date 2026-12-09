using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Yamalik.Core;

namespace Yamalik.Tests
{
    internal static class Program
    {
        private static int _basarili;
        private static int _basarisiz;

        private static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--gercek")
                return GercekPaket(args);

            var gecici = Path.Combine(Path.GetTempPath(), "yamalik-test-" + Guid.NewGuid().ToString("N"));
            YamalikYollari.Kok = Path.Combine(gecici, "appdata");
            Directory.CreateDirectory(gecici);

            try
            {
                Test("Yol: .. reddedilir", delegate
                {
                    BekleHata(delegate { YolGuvenligi.Temizle("../kacis.txt"); });
                });

                Test("Yol: mutlak yol reddedilir", delegate
                {
                    BekleHata(delegate { YolGuvenligi.Temizle("C:/Windows/x.txt"); });
                    BekleHata(delegate { YolGuvenligi.Temizle("/etc/passwd"); });
                });

                Test("Yol: alternate data stream reddedilir", delegate
                {
                    BekleHata(delegate { YolGuvenligi.Temizle("dosya.txt:hidden"); });
                });

                Test("Yol: kok disina cikilamaz", delegate
                {
                    var kok = Path.Combine(gecici, "oyun");
                    Directory.CreateDirectory(kok);
                    BekleHata(delegate { YolGuvenligi.Birlestir(kok, "..\\..\\kacis"); });
                    Esit(Path.Combine(kok, "Data", "a.ini"), YolGuvenligi.Birlestir(kok, "Data/a.ini"));
                });

                Test("Paket: manifest okunur", delegate
                {
                    var oyun = OyunHazirla(gecici);
                    var zip = PaketHazirla(gecici, "paket1.zip", new Dictionary<string, string>
                    {
                        { "manifest.json", ManifestJson("test-oyun", "Test Yama") },
                        { "Turkce/Data/a.ini", "yeni-a" },
                        { "Turkce/Data/b.ini", "yeni-b" }
                    });

                    var paket = PaketOkuyucu.Oku(zip);
                    Esit("test-oyun", paket.Manifest.gameId);
                    Esit(2, paket.Dosyalar.Count);
                    Esit("Data/a.ini", paket.Dosyalar[0].path);
                    Esit("Turkce/Data/a.ini", paket.Dosyalar[0].inZip);
                });

                Test("Paket: manifest yoksa hata", delegate
                {
                    var zip = PaketHazirla(gecici, "manifest-yok.zip", new Dictionary<string, string>
                    {
                        { "Data/a.ini", "x" }
                    });
                    BekleHata(delegate { PaketOkuyucu.Oku(zip); });
                });

                Test("Dogrulama: bozuk paket reddedilir", delegate
                {
                    var zip = PaketHazirla(gecici, "bozuk.zip", new Dictionary<string, string>
                    {
                        { "manifest.json", ManifestJson("test-oyun", "Test Yama") },
                        { "Turkce/Data/a.ini", "beklenmeyen-icerik" },
                        { "Turkce/Data/b.ini", "yeni-b" }
                    });
                    var paket = PaketOkuyucu.Oku(zip);
                    BekleHata(delegate { PaketOkuyucu.Dogrula(paket, null); });
                });

                Test("Kurulum ve geri alma", delegate
                {
                    var oyun = Path.Combine(gecici, "oyun-kur");
                    if (Directory.Exists(oyun)) Directory.Delete(oyun, true);
                    Directory.CreateDirectory(Path.Combine(oyun, "Data"));
                    File.WriteAllText(Path.Combine(oyun, "Data", "a.ini"), "eski-a");

                    var zip = PaketHazirla(gecici, "kur.zip", new Dictionary<string, string>
                    {
                        { "manifest.json", ManifestJson("test-oyun", "Test Yama") },
                        { "Turkce/Data/a.ini", "yeni-a" },
                        { "Turkce/Data/b.ini", "yeni-b" }
                    });

                    var paket = PaketOkuyucu.Oku(zip);
                    PaketOkuyucu.Dogrula(paket, null);
                    var sonuc = KurulumYapici.Kur(paket, oyun, "123", null, null);

                    Esit("yeni-a", File.ReadAllText(Path.Combine(oyun, "Data", "a.ini")));
                    Esit("yeni-b", File.ReadAllText(Path.Combine(oyun, "Data", "b.ini")));
                    Dogru(File.Exists(Path.Combine(oyun, "Data", "a.ini.bak")) == false, "gecici dosya kalmamali");

                    GeriAlma.GeriAl("test-oyun");

                    Esit("eski-a", File.ReadAllText(Path.Combine(oyun, "Data", "a.ini")));
                    Dogru(!File.Exists(Path.Combine(oyun, "Data", "b.ini")), "eklenen dosya silinmeli");
                    Dogru(sonuc.YedekKlasoru != null, "yedek klasoru donmeli");
                });

                Test("Hata: yarim kurulum geri alinir", delegate
                {
                    var oyun = Path.Combine(gecici, "oyun-hata");
                    if (Directory.Exists(oyun)) Directory.Delete(oyun, true);
                    Directory.CreateDirectory(Path.Combine(oyun, "Data"));
                    File.WriteAllText(Path.Combine(oyun, "Data", "a.ini"), "eski-a");

                    // Manifest a.ini icin dogru hash, b.ini icin yanlis hash tasiyor.
                    var json = ManifestJsonIkiDosya("test-hata", "Hata Yama", "yeni-a", "beklenen-b");
                    var zip = PaketHazirla(gecici, "hata.zip", new Dictionary<string, string>
                    {
                        { "manifest.json", json },
                        { "Turkce/Data/a.ini", "yeni-a" },
                        { "Turkce/Data/b.ini", "farkli-b" }
                    });

                    var paket = PaketOkuyucu.Oku(zip);
                    BekleHata(delegate { KurulumYapici.Kur(paket, oyun, null, null, null); });

                    Esit("eski-a", File.ReadAllText(Path.Combine(oyun, "Data", "a.ini")));
                    Dogru(!File.Exists(Path.Combine(oyun, "Data", "b.ini")), "yarim kalan dosya temizlenmeli");
                });

                Test("Yedek: son yedek bulunur", delegate
                {
                    var son = YedekYoneticisi.SonYedekKlasoru("test-oyun");
                    Dogru(son != null, "yedek klasoru bulunmali");
                    var kayit = YedekYoneticisi.Oku(son);
                    Dogru(kayit != null, "yedek kaydi okunmali");
                    Dogru(kayit.geriAlindi, "geri alindi isaretlenmeli");
                });
            }
            finally
            {
                try { Directory.Delete(gecici, true); } catch { }
            }

            Console.WriteLine();
            Console.WriteLine("Basarili: " + _basarili + "  Basarisiz: " + _basarisiz);
            return _basarisiz == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------- yardimcilar

        /// <summary>Gercek bir paketi gercek bir klasore kurup geri alarak uctan uca dener.</summary>
        private static int GercekPaket(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("kullanim: --gercek <zip> <oyun-klasoru> [--geri-al]");
                return 2;
            }

            YamalikYollari.Kok = Path.Combine(Path.GetTempPath(), "yamalik-gercek-" + Guid.NewGuid().ToString("N"));
            try
            {
                var paket = PaketOkuyucu.Oku(args[1]);
                Console.WriteLine("paket: " + paket.Manifest.name + " / " + paket.Manifest.game +
                                  " / " + paket.Dosyalar.Count + " dosya / hedef " + paket.Manifest.target);

                PaketOkuyucu.Dogrula(paket, null);
                Console.WriteLine("dogrulama: OK");

                var sonuc = KurulumYapici.Kur(paket, args[2], null, null, null);
                Console.WriteLine("kurulum: OK -> " + sonuc.YedekKlasoru);

                foreach (var d in paket.Dosyalar)
                {
                    var yol = YolGuvenligi.Birlestir(args[2], d.path);
                    var durum = !File.Exists(yol) ? "YOK"
                        : (string.Equals(PaketOkuyucu.DosyaOzeti(yol), d.sha256, StringComparison.OrdinalIgnoreCase) ? "OK" : "HASH FARKLI");
                    Console.WriteLine("  " + d.path + " -> " + durum);
                }

                if (args.Length > 3 && args[3] == "--geri-al")
                {
                    // Kurulumdan once klasordeki tum dosyalar "DENEME ESKI ICERIK" ile basliyordu.
                    GeriAlma.GeriAl(paket.Manifest.gameId);
                    Console.WriteLine("geri alma: OK");

                    foreach (var d in paket.Dosyalar)
                    {
                        var yol = YolGuvenligi.Birlestir(args[2], d.path);
                        if (!File.Exists(yol))
                        {
                            Console.WriteLine("  " + d.path + " -> SILINDI (bekleniyor: eklenen dosya)");
                            continue;
                        }
                        var ilk = File.ReadAllText(yol);
                        Console.WriteLine("  " + d.path + " -> " + (ilk.StartsWith("DENEME ESKI ICERIK") ? "ESKI HALINE DONDU" : "ESKI DEGIL"));
                    }
                }

                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("HATA: " + ex.Message);
                return 1;
            }
            finally
            {
                try { Directory.Delete(YamalikYollari.Kok, true); } catch { }
            }
        }

        private static void Test(string ad, Action govde)
        {
            try
            {
                govde();
                _basarili++;
                Console.WriteLine("  OK   " + ad);
            }
            catch (Exception ex)
            {
                _basarisiz++;
                Console.WriteLine("  FAIL " + ad + " -> " + ex.Message);
            }
        }

        private static void Esit<T>(T beklenen, T bulunan)
        {
            if (!object.Equals(beklenen, bulunan))
                throw new Exception("Beklenen: " + beklenen + ", bulunan: " + bulunan);
        }

        private static void Dogru(bool kosul, string mesaj)
        {
            if (!kosul) throw new Exception(mesaj);
        }

        private static void BekleHata(Action govde)
        {
            try { govde(); }
            catch (YamalikHatasi) { return; }
            catch (Exception) { return; }
            throw new Exception("Hata bekleniyordu ama islem basarili oldu.");
        }

        private static string OyunHazirla(string kok)
        {
            var oyun = Path.Combine(kok, "oyun");
            Directory.CreateDirectory(Path.Combine(oyun, "Data"));
            return oyun;
        }

        private static string ManifestJson(string gameId, string ad)
        {
            var json = new StringBuilder();
            json.Append("{");
            json.Append("\"manifestVersion\":1,");
            json.Append("\"id\":\"" + gameId + "-metin\","); 
            json.Append("\"gameId\":\"" + gameId + "\",");
            json.Append("\"game\":\"Test Oyun\","); 
            json.Append("\"name\":\"" + ad + "\",");
            json.Append("\"version\":\"1.0\",");
            json.Append("\"target\":\"Data\",");
            json.Append("\"steamAppId\":null,");
            json.Append("\"files\":[");
            json.Append("{\"path\":\"Data/a.ini\",\"inZip\":\"Turkce/Data/a.ini\",\"sha256\":\"" + Ozet("yeni-a") + "\"},");
            json.Append("{\"path\":\"Data/b.ini\",\"inZip\":\"Turkce/Data/b.ini\",\"sha256\":\"" + Ozet("yeni-b") + "\"}");
            json.Append("]}");
            return json.ToString();
        }

        private static string ManifestJsonIkiDosya(string gameId, string ad, string icerikA, string beklenenB)
        {
            var json = new StringBuilder();
            json.Append("{");
            json.Append("\"manifestVersion\":1,");
            json.Append("\"id\":\"" + gameId + "-metin\",");
            json.Append("\"gameId\":\"" + gameId + "\",");
            json.Append("\"game\":\"Test Oyun\",");
            json.Append("\"name\":\"" + ad + "\",");
            json.Append("\"version\":\"1.0\",");
            json.Append("\"target\":\"Data\",");
            json.Append("\"files\":[");
            json.Append("{\"path\":\"Data/a.ini\",\"inZip\":\"Turkce/Data/a.ini\",\"sha256\":\"" + Ozet(icerikA) + "\"},");
            json.Append("{\"path\":\"Data/b.ini\",\"inZip\":\"Turkce/Data/b.ini\",\"sha256\":\"" + Ozet(beklenenB) + "\"}");
            json.Append("]}");
            return json.ToString();
        }

        private static string Ozet(string metin)
        {
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(metin)))
                return PaketOkuyucu.Ozetle(ms);
        }

        private static string PaketHazirla(string kok, string ad, Dictionary<string, string> dosyalar)
        {
            var yol = Path.Combine(kok, ad);
            if (File.Exists(yol)) File.Delete(yol);

            using (var fs = new FileStream(yol, FileMode.CreateNew))
            using (var arsiv = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (var cift in dosyalar)
                {
                    var girdi = arsiv.CreateEntry(cift.Key, CompressionLevel.Optimal);
                    using (var yazici = new StreamWriter(girdi.Open(), new UTF8Encoding(false)))
                        yazici.Write(cift.Value);
                }
            }
            return yol;
        }
    }
}
