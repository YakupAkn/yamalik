using System;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>Oyunun acik olup olmadigini dosya kilidinden anlar.</summary>
    public static class OyunKontrol
    {
        public static bool DosyaKilitliMi(string yol)
        {
            if (!File.Exists(yol)) return false;
            try
            {
                using (new FileStream(yol, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return false;
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                // Kilit degil, izin sorunu; kurulum tarafinda ele alinir.
                return false;
            }
        }

        /// <summary>Kilitli ilk hedef dosyayi dondurur, yoksa null.</summary>
        public static string CalisanDosya(Paket paket, string oyunKlasoru)
        {
            if (paket == null) return null;
            foreach (var dosya in paket.Dosyalar)
            {
                string hedef;
                try { hedef = YolGuvenligi.Birlestir(oyunKlasoru, dosya.path); }
                catch { continue; }
                if (DosyaKilitliMi(hedef)) return dosya.path;
            }
            return null;
        }
    }
}
