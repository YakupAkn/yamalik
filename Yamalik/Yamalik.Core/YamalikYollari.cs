using System;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>%AppData%\Yamalik altindaki tum kalici konumlar.</summary>
    public static class YamalikYollari
    {
        private static string _kok;

        public static string Kok
        {
            get
            {
                if (!string.IsNullOrEmpty(_kok)) return _kok;
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "Yamalik");
            }
            set { _kok = value; }
        }

        public static string Yedekler { get { return Path.Combine(Kok, "backups"); } }
        public static string Gunlukler { get { return Path.Combine(Kok, "logs"); } }
        public static string Ayarlar { get { return Path.Combine(Kok, "settings.json"); } }

        public static void Hazirla()
        {
            Directory.CreateDirectory(Kok);
            Directory.CreateDirectory(Yedekler);
            Directory.CreateDirectory(Gunlukler);
        }
    }
}
