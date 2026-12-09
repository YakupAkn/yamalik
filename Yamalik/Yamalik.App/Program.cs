using System;
using System.Windows.Forms;
using Yamalik.Core;

namespace Yamalik.App
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // Tek ornek: ayni anda iki yardimci penceresi acilmasin.
            bool ilk;
            using (var kilit = new System.Threading.Mutex(true, "Yamalik.Kurulum.Yardimcisi", out ilk))
            {
                if (!ilk)
                {
                    MessageBox.Show("Yamalık Kurulum Yardımcısı zaten açık.", "Yamalık",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Calistir(args);
            }
        }

        private static void Calistir(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Yonetici olarak yeniden baslatildiginda yedek kokunu koru.
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--yedek-kok", StringComparison.OrdinalIgnoreCase))
                    YamalikYollari.Kok = args[i + 1];
            }

            try
            {
                YamalikYollari.Hazirla();
                Gunluk.Yaz("Uygulama basladi. Kok: " + YamalikYollari.Kok);

                var form = new AnaForm();
                for (var i = 0; i < args.Length - 1; i++)
                {
                    if (string.Equals(args[i], "--paket", StringComparison.OrdinalIgnoreCase))
                        form.DemoPaket(args[i + 1]);
                    else if (string.Equals(args[i], "--oyun", StringComparison.OrdinalIgnoreCase))
                        form.DemoOyun(args[i + 1]);
                    else if (string.Equals(args[i], "--adim", StringComparison.OrdinalIgnoreCase))
                        form.DemoAdim(int.Parse(args[i + 1]));
                }
                Application.Run(form);
            }
            catch (Exception ex)
            {
                Gunluk.Yaz("KRITIK: " + ex);
                MessageBox.Show(
                    "Beklenmeyen bir hata olustu:\n\n" + ex.Message +
                    "\n\nGunluk: " + YamalikYollari.Gunlukler,
                    "Yamalik Kurulum",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
