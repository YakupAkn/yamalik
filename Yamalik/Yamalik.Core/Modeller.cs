using System;
using System.Collections.Generic;

namespace Yamalik.Core
{
    public class YamalikHatasi : Exception
    {
        public YamalikHatasi(string mesaj) : base(mesaj) { }
        public YamalikHatasi(string mesaj, Exception ic) : base(mesaj, ic) { }
    }

    /// <summary>Paket icindeki manifest.json ile birebir eslesen dosya kaydi.</summary>
    public class YamaDosyasi
    {
        /// <summary>Oyun klasorune gore nihai yol, ornek: Data/strings.ini</summary>
        public string path { get; set; }
        /// <summary>Arsivdeki giris adi, ornek: Turkce/Data/strings.ini</summary>
        public string inZip { get; set; }
        public string sha256 { get; set; }
        public long size { get; set; }
    }

    public class YamaManifesti
    {
        public int manifestVersion { get; set; }
        public string id { get; set; }
        public string gameId { get; set; }
        public string game { get; set; }
        public string name { get; set; }
        public string version { get; set; }
        /// <summary>Oyun klasorune gore hedef alt klasor ("" kok).</summary>
        public string target { get; set; }
        public int? steamAppId { get; set; }
        public List<string> supportedGameVersions { get; set; }
        public List<YamaDosyasi> files { get; set; }
        public List<string> notes { get; set; }

        public YamaManifesti()
        {
            files = new List<YamaDosyasi>();
            supportedGameVersions = new List<string>();
            notes = new List<string>();
        }

        public string GorunenAd
        {
            get
            {
                if (!string.IsNullOrEmpty(name)) return name;
                if (!string.IsNullOrEmpty(id)) return id;
                return "Yama";
            }
        }

        public string GorunenOyun
        {
            get
            {
                if (!string.IsNullOrEmpty(game)) return game;
                if (!string.IsNullOrEmpty(gameId)) return gameId;
                return "-";
            }
        }
    }

    /// <summary>Okunmus ve dogrulanmis yama paketi.</summary>
    public class Paket
    {
        public string ZipYolu { get; set; }
        public YamaManifesti Manifest { get; set; }
        public List<YamaDosyasi> Dosyalar { get; set; }
        public long ToplamBayt { get; set; }

        public Paket()
        {
            Dosyalar = new List<YamaDosyasi>();
        }
    }

    public class YedekDosya
    {
        public string path { get; set; }
        public bool vardi { get; set; }
        public string sha256 { get; set; }
    }

    /// <summary>Bir kurulumun yedek manifesti; geri alma bu dosyayla calisir.</summary>
    public class YedekKaydi
    {
        public string gameId { get; set; }
        public string oyunKlasoru { get; set; }
        public string paketId { get; set; }
        public string paketAdi { get; set; }
        public string paketSurum { get; set; }
        public string tarih { get; set; }
        public string buildId { get; set; }
        public int? steamAppId { get; set; }
        public List<YedekDosya> dosyalar { get; set; }
        public List<string> eklenen { get; set; }
        public bool geriAlindi { get; set; }

        public YedekKaydi()
        {
            dosyalar = new List<YedekDosya>();
            eklenen = new List<string>();
        }
    }
}
