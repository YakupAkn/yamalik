using System;
using System.Collections.Generic;
using System.IO;

namespace Yamalik.Core
{
    /// <summary>%AppData%\Yamalik\settings.json icindeki kullanici tercihleri.</summary>
    public class Ayarlar
    {
        public Dictionary<string, string> sonKlasor { get; set; }
        public Dictionary<string, string> sonBuildId { get; set; }
        public string sonPaket { get; set; }

        public Ayarlar()
        {
            sonKlasor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            sonBuildId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public string Klasor(string gameId)
        {
            string deger;
            return gameId != null && sonKlasor.TryGetValue(gameId, out deger) ? deger : null;
        }

        public void KlasorAyarla(string gameId, string klasor)
        {
            if (string.IsNullOrEmpty(gameId)) return;
            sonKlasor[gameId] = klasor;
        }

        public string BuildId(string gameId)
        {
            string deger;
            return gameId != null && sonBuildId.TryGetValue(gameId, out deger) ? deger : null;
        }

        public void BuildIdAyarla(string gameId, string buildId)
        {
            if (string.IsNullOrEmpty(gameId) || string.IsNullOrEmpty(buildId)) return;
            sonBuildId[gameId] = buildId;
        }
    }

    public static class AyarYoneticisi
    {
        public static Ayarlar Yukle()
        {
            try
            {
                YamalikYollari.Hazirla();
                if (File.Exists(YamalikYollari.Ayarlar))
                    return JsonYardim.Oku<Ayarlar>(File.ReadAllText(YamalikYollari.Ayarlar));
            }
            catch (Exception ex)
            {
                Gunluk.Yaz("Ayarlar okunamadi: " + ex.Message);
            }
            return new Ayarlar();
        }

        public static void Kaydet(Ayarlar ayarlar)
        {
            try
            {
                YamalikYollari.Hazirla();
                var json = JsonYardim.Yaz(ayarlar);
                File.WriteAllText(YamalikYollari.Ayarlar, json, new System.Text.UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Gunluk.Yaz("Ayarlar kaydedilemedi: " + ex.Message);
            }
        }
    }
}
