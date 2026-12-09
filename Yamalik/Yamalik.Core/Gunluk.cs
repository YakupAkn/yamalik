using System;
using System.IO;
using System.Text;

namespace Yamalik.Core
{
    /// <summary>Basit, iplik guvenli gunluk. Kullanici sorun bildirdiginde ilk bakilacak yer.</summary>
    public static class Gunluk
    {
        private static readonly object Kilit = new object();

        public static void Yaz(string mesaj)
        {
            try
            {
                lock (Kilit)
                {
                    YamalikYollari.Hazirla();
                    var dosya = Path.Combine(YamalikYollari.Gunlukler, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                    var satir = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + mesaj + Environment.NewLine;
                    File.AppendAllText(dosya, satir, new UTF8Encoding(false));
                }
            }
            catch
            {
                // Gunluk yazamamak uygulamayi durdurmamali.
            }
        }
    }
}
