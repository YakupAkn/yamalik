using System.Web.Script.Serialization;

namespace Yamalik.Core
{
    /// <summary>.NET Framework ile gelen JavaScriptSerializer sarmalayicisi.</summary>
    public static class JsonYardim
    {
        private const int Sinir = 64 * 1024 * 1024;

        public static T Oku<T>(string json)
        {
            var seri = new JavaScriptSerializer();
            seri.MaxJsonLength = Sinir;
            return seri.Deserialize<T>(json);
        }

        public static string Yaz(object veri)
        {
            var seri = new JavaScriptSerializer();
            seri.MaxJsonLength = Sinir;
            return seri.Serialize(veri);
        }
    }
}
