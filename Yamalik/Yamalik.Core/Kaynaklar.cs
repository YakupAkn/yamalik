using System;

namespace Yamalik.Core
{
    /// <summary>
    /// Yama paketinin kaynagi. Bugun yerel klasor; ileride GitHub Releases icin
    /// ayni arayuzu uygulayan yeni bir sinif yeterli olur.
    /// </summary>
    public interface IYamaKaynagi
    {
        string Ad { get; }
        bool Uygun(string hedef);
        Paket Getir(string hedef, Action<int, string> ilerleme);
    }

    public class YerelKlasorKaynagi : IYamaKaynagi
    {
        public string Ad { get { return "Yerel klasor"; } }

        public bool Uygun(string hedef)
        {
            return !string.IsNullOrEmpty(hedef) && System.IO.File.Exists(hedef)
                   && hedef.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
        }

        public Paket Getir(string hedef, Action<int, string> ilerleme)
        {
            if (ilerleme != null) ilerleme(0, "Paket okunuyor...");
            var paket = PaketOkuyucu.Oku(hedef);
            if (ilerleme != null) ilerleme(100, "Paket okundu.");
            return paket;
        }
    }
}
