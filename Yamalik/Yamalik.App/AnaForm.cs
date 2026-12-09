using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Yamalik.Core;

namespace Yamalik.App
{
    public class AnaForm : Form
    {
        private const int W = 980;
        private const int H = 720;
        private const int BaslikH = 64;
        private const int RayW = 240;
        private const int IcerikW = W - RayW;
        private const int IcerikH = 588;
        private const int AltH = 68;
        private const int Pad = 36;
        private const int IciW = IcerikW - Pad * 2;

        private readonly Ayarlar _ayarlar;
        private readonly Panel[] _adimPanelleri = new Panel[4];
        private readonly AdimOgesi[] _adimOgeleri = new AdimOgesi[4];
        private readonly string[] _adimBasliklari = { "Yama paketi", "Oyun klasörü", "Kontrol", "Kurulum" };
        private readonly string[] _adimAltlari = { "Paketi seç", "Klasörü belirle", "Doğrula", "Uygula" };

        private Paket _paket;
        private KurulumYapici.Sonuc _sonuc;
        private string _sonBuildId;
        private string _kurulanKlasor;
        private string _kurulanGameId;
        private int? _kurulanAppId;
        private bool _mesgul;
        private bool _geriAlindi;
        private int _adim;
        private int _enIleri;

        private YuvarlakButon _geri;
        private YuvarlakButon _ileri;
        private Label _sayac;
        private bool _kapaniyor;

        // 1. adim
        private SurukleAlani _surukle;
        private YuvarlakButon _dosyaSec;
        private YuvarlakButon _kaldir;
        private Kart _paketKart;
        private Kart _paketIpucu;
        private Label[] _paketDegerleri;

        // 2. adim
        private GirisAlani _oyunGiris;
        private OnaySatiri _oyunDurum;
        private Label _oyunIpucu;
        private Label _dosyaOnizleme;
        private Label _dosyaSayisi;

        // 3. adim
        private Label[] _ozetDegerleri;
        private OnaySatiri[] _kontroller;

        // 4. adim
        private IlerlemeCubugu _cubuk;
        private Label _yuzde;
        private Label _islemDurum;
        private Bildirim _bildirim;
        private TextBox _log;
        private YuvarlakButon _yeniYama;

        private NotifyIcon _tepsi;

        public AnaForm()
        {
            _ayarlar = AyarYoneticisi.Yukle();

            ArayuzKur();
            TepsiKur();
            AdimaGit(0);

            var son = _ayarlar.sonPaket;
            if (!string.IsNullOrEmpty(son) && File.Exists(son) && son.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                PaketSec(son, false);
            else
                PaketGorunum();
        }

        // =============================================================== pencere

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        private void ArayuzKur()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            MinimumSize = new Size(W, H);
            MaximumSize = new Size(W, H);
            Text = "Yamalık · Kurulum Yardımcısı";
            BackColor = Tema.Arka;
            AllowDrop = true;
            KeyPreview = true;
            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && !(ActiveControl is TextBox))
                {
                    IleriTiklandi();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    if (_adim > 0 && _adim < 3 && !_mesgul) AdimaGit(_adim - 1);
                    else if (_adim == 0) { _kapaniyor = true; Close(); }
                }
            };

            BaslikKur();
            RayKur();
            IcerikKur();
            AltKur();

            Paint += PencereCercevesi;
            FormClosing += FormKapaniyor;
        }

        private void PencereCercevesi(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var kalem = new Pen(Tema.CokDerin))
                g.DrawRectangle(kalem, 0, 0, Width - 1, Height - 1);

            using (var kalem = new Pen(Color.FromArgb(120, Tema.Vurgu)))
                g.DrawLine(kalem, 0, 0, Width - 1, 0);
        }

        private void FormKapaniyor(object sender, FormClosingEventArgs e)
        {
            if (_mesgul && !_kapaniyor)
            {
                e.Cancel = true;
                if (_tepsi != null)
                    _tepsi.ShowBalloonTip(2500, "Kurulum sürüyor", "Kurulum bitmeden uygulama kapatılamaz.", ToolTipIcon.Warning);
                return;
            }
            if (_tepsi != null)
            {
                _tepsi.Visible = false;
                _tepsi.Dispose();
                _tepsi = null;
            }
        }

        private void BaslikKur()
        {
            var baslik = new Zemin { Location = new Point(0, 0), Size = new Size(W, BaslikH), Ust = Tema.Derin, Alt = Tema.Derin };
            baslik.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics;

                // Ust kenarda ortada parlayan ince vurgu cizgisi.
                using (var firca = new LinearGradientBrush(
                    new Rectangle(0, 0, W, 2),
                    Color.FromArgb(0, Tema.Vurgu),
                    Color.FromArgb(0, Tema.Vurgu),
                    0f))
                {
                    var renkler = new ColorBlend(3);
                    renkler.Colors = new[]
                    {
                        Color.FromArgb(0, Tema.Vurgu),
                        Color.FromArgb(210, Tema.Vurgu),
                        Color.FromArgb(0, Tema.Vurgu)
                    };
                    renkler.Positions = new[] { 0f, 0.3f, 1f };
                    firca.InterpolationColors = renkler;
                    g.FillRectangle(firca, 0, 0, W, 2);
                }

                using (var kalem = new Pen(Tema.CokDerin))
                    e.Graphics.DrawLine(kalem, 0, BaslikH - 1, W, BaslikH - 1);
            };
            Controls.Add(baslik);

            // Marka isareti: yuvarlak kare icinde Y.
            var marka = new Panel { Location = new Point(22, 15), Size = new Size(34, 34), BackColor = Color.Transparent };
            marka.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new Rectangle(0, 0, 33, 33);
                Tema.DolguGradyan(g, r, 10,
                    ColorTranslator.FromHtml("#93dcff"), ColorTranslator.FromHtml("#3b8cbe"));
                Tema.UstIsik(g, r, 10, 70);
                Tema.Cerceve(g, r, 10, Color.FromArgb(90, Color.White), 1f);
                Tema.Yaz(g, "Y", Tema.FMarkaHarfi, ColorTranslator.FromHtml("#0b1a25"), r, Tema.Orta);
            };
            baslik.Controls.Add(marka);

            var logo = Yazi(baslik, "YAMALIK", Tema.FMarka, Tema.MetinGuclu, 68, 9, 240, 30);
            logo.Font = Tema.FMarka;

            Yazi(baslik, "KURULUM  YARDIMCISI", Tema.FEtiket, Tema.Vurgu, 69, 39, 260, 14);

            Yazi(baslik, "v1.0", Tema.FKucuk, Tema.CokSoluk, W - 156, 24, 46, 18)
                .TextAlign = ContentAlignment.MiddleRight;

            var kucult = new BaslikDugmesi { Location = new Point(W - 88, 17), Tur = BaslikDugmesi.Tip.Kucult };
            kucult.Click += delegate { WindowState = FormWindowState.Minimized; };
            baslik.Controls.Add(kucult);

            var kapat = new BaslikDugmesi { Location = new Point(W - 50, 17), Tur = BaslikDugmesi.Tip.Kapat };
            kapat.Click += delegate { Close(); };
            baslik.Controls.Add(kapat);

            Surukle(baslik);
            Surukle(logo);
            Surukle(marka);
        }

        private void Surukle(Control tutamac)
        {
            Point baslangic = Point.Empty;
            var basildi = false;

            tutamac.MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    basildi = true;
                    baslangic = e.Location;
                }
            };
            tutamac.MouseMove += delegate (object s, MouseEventArgs e)
            {
                if (basildi)
                {
                    Location = new Point(Location.X + e.X - baslangic.X, Location.Y + e.Y - baslangic.Y);
                }
            };
            tutamac.MouseUp += delegate { basildi = false; };
        }

        private void RayKur()
        {
            var ray = new Zemin
            {
                Location = new Point(0, BaslikH),
                Size = new Size(RayW, H - BaslikH),
                Ust = ColorTranslator.FromHtml("#141c26"),
                Alt = Tema.Derin
            };
            ray.Paint += delegate (object s, PaintEventArgs e)
            {
                using (var kalem = new Pen(Tema.CokDerin))
                    e.Graphics.DrawLine(kalem, RayW - 1, 0, RayW - 1, ray.Height);
            };
            Controls.Add(ray);

            Yazi(ray, "KURULUM AKIŞI", Tema.FEtiket, Tema.CokSoluk, 20, 24, 200, 16);

            for (var i = 0; i < 4; i++)
            {
                var oge = new AdimOgesi
                {
                    Adim = i + 1,
                    Baslik = _adimBasliklari[i],
                    Alt = _adimAltlari[i],
                    Location = new Point(14, 54 + i * 68),
                    Size = new Size(RayW - 28, 68),
                    UstBag = i > 0,
                    AltBag = i < 3
                };
                var hedef = i;
                oge.Click += delegate { RayTiklandi(hedef); };
                ray.Controls.Add(oge);
                _adimOgeleri[i] = oge;
            }

            var cizgi = new Panel { Location = new Point(20, 486), Size = new Size(RayW - 40, 1), BackColor = Tema.CizgiSoft };
            ray.Controls.Add(cizgi);

            Yazi(ray, "GÜVENLİ KURULUM", Tema.FEtiket, Tema.CokSoluk, 20, 502, 200, 16);

            ray.Controls.Add(new OnaySatiri { Metin = "SHA-256 paket doğrulaması", Tur = OnaySatiri.Tip.Tamam, Location = new Point(18, 524), Size = new Size(RayW - 32, 24) });
            ray.Controls.Add(new OnaySatiri { Metin = "Yalnızca değişen dosya yedeği", Tur = OnaySatiri.Tip.Tamam, Location = new Point(18, 550), Size = new Size(RayW - 32, 24) });
            ray.Controls.Add(new OnaySatiri { Metin = "Tek tuşla geri alma", Tur = OnaySatiri.Tip.Tamam, Location = new Point(18, 576), Size = new Size(RayW - 32, 24) });

            Yazi(ray, "%AppData%\\Yamalik", Tema.FKucuk, Tema.CokSoluk, 20, 618, RayW - 40, 18);
        }

        private void IcerikKur()
        {
            var icerik = new Zemin
            {
                Location = new Point(RayW, BaslikH),
                Size = new Size(IcerikW, IcerikH),
                Ust = ColorTranslator.FromHtml("#1e2f42"),
                Alt = Tema.Arka,
                Isik = true
            };
            Controls.Add(icerik);

            for (var i = 0; i < 4; i++)
            {
                _adimPanelleri[i] = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(IcerikW, IcerikH),
                    BackColor = Color.Transparent,
                    Visible = i == 0
                };
                icerik.Controls.Add(_adimPanelleri[i]);
            }

            Adim1Kur(_adimPanelleri[0]);
            Adim2Kur(_adimPanelleri[1]);
            Adim3Kur(_adimPanelleri[2]);
            Adim4Kur(_adimPanelleri[3]);
        }

        private void AltKur()
        {
            var alt = new Zemin
            {
                Location = new Point(RayW, BaslikH + IcerikH),
                Size = new Size(IcerikW, AltH),
                Ust = ColorTranslator.FromHtml("#141c26"),
                Alt = Tema.CokDerin
            };
            alt.Paint += delegate (object s, PaintEventArgs e)
            {
                using (var kalem = new Pen(Tema.CizgiSoft))
                    e.Graphics.DrawLine(kalem, 0, 0, alt.Width, 0);
            };
            Controls.Add(alt);

            _geri = new YuvarlakButon
            {
                Location = new Point(Pad, 14),
                Size = new Size(158, 40),
                Tur = ButonTur.Ikincil,
                Ikon = IkonTuru.Geri,
                Text = "Geri"
            };
            _geri.Click += delegate { GeriTiklandi(); };
            alt.Controls.Add(_geri);

            _sayac = Yazi(alt, "ADIM 1 / 4", Tema.FEtiket, Tema.CokSoluk, IcerikW / 2 - 90, 22, 180, 20);
            _sayac.TextAlign = ContentAlignment.MiddleCenter;

            _ileri = new YuvarlakButon
            {
                Location = new Point(IcerikW - Pad - 178, 14),
                Size = new Size(178, 40),
                Tur = ButonTur.Birincil,
                Ikon = IkonTuru.Ileri,
                Text = "Devam"
            };
            _ileri.Click += delegate { IleriTiklandi(); };
            alt.Controls.Add(_ileri);
        }

        // ================================================================ adim 1

        private void Adim1Kur(Panel icerik)
        {

            BaslikBlogu(icerik, "ADIM 1 · PAKET", "Yama paketini seç",
                "Kurulum yardımcısının okuyabileceği bir .zip paketi seç veya pencereye sürükle.");

            _surukle = new SurukleAlani
            {
                Location = new Point(Pad, 118),
                Size = new Size(IciW, 170),
                Baslik = "Paketi buraya sürükle",
                Alt = "ya da .zip dosyasını seçmek için aşağıdaki düğmeyi kullan"
            };
            icerik.Controls.Add(_surukle);

            _dosyaSec = new YuvarlakButon
            {
                Location = new Point(Pad, 304),
                Size = new Size(158, 40),
                Text = "Dosya seç…",
                Ikon = IkonTuru.Ara,
                Tur = ButonTur.Ikincil
            };
            _dosyaSec.Click += delegate { PaketSecDialog(); };
            icerik.Controls.Add(_dosyaSec);

            _kaldir = new YuvarlakButon
            {
                Location = new Point(Pad + 170, 304),
                Size = new Size(120, 40),
                Text = "Kaldır",
                Ikon = IkonTuru.Sil,
                Tur = ButonTur.Hayalet
            };
            _kaldir.Click += delegate { PaketTemizle(); };
            icerik.Controls.Add(_kaldir);

            _paketKart = new Kart { Location = new Point(Pad, 358), Size = new Size(IciW, 196) };
            icerik.Controls.Add(_paketKart);

            var baslik = Yazi(_paketKart, "PAKET BİLGİLERİ", Tema.FEtiket, Tema.CokSoluk, 20, 14, 300, 16);
            baslik.Font = Tema.FEtiket;

            var anahtarlar = new[] { "Oyun", "Sürüm", "Hedef klasör", "Dosya", "Boyut" };
            _paketDegerleri = new Label[anahtarlar.Length];
            for (var i = 0; i < anahtarlar.Length; i++)
            {
                var y = 44 + i * 28;
                Yazi(_paketKart, anahtarlar[i], Tema.FEtiket, Tema.Soluk, 20, y, 110, 22);
                _paketDegerleri[i] = Yazi(_paketKart, "—", Tema.FGovde, Tema.Metin, 138, y, IciW - 170, 22);
                _paketDegerleri[i].AutoEllipsis = true;
            }

            _paketIpucu = new Kart { Location = new Point(Pad, 358), Size = new Size(IciW, 196) };
            icerik.Controls.Add(_paketIpucu);

            Yazi(_paketIpucu, "PAKET NEDİR?", Tema.FEtiket, Tema.CokSoluk, 20, 14, 300, 16);

            var aciklama = Yazi(_paketIpucu,
                "Yamalık'tan indirdiğin yama .zip dosyasının içinde bir manifest.json bulunur. " +
                "Yardımcı bu dosyayı okuyarak hangi dosyaların nereye kurulacağını, sürümü ve " +
                "SHA-256 özetlerini öğrenir; böylece yanlış veya bozuk paket kurulmaz.",
                Tema.FKucuk, Tema.Metin, 20, 38, IciW - 40, 44);
            aciklama.TextAlign = ContentAlignment.TopLeft;

            var satirlar = new[]
            {
                "Manifest yoksa paket reddedilir.",
                "Her dosya kopyalanmadan önce SHA-256 ile doğrulanır.",
                "Hedef klasör oyunun kurulu olduğu dizindir."
            };
            for (var i = 0; i < satirlar.Length; i++)
            {
                var satir = Yazi(_paketIpucu, satirlar[i], Tema.FKucuk, Tema.Soluk, 20, 94 + i * 26, IciW - 40, 22);
                satir.TextAlign = ContentAlignment.MiddleLeft;
            }
        }

        // ================================================================ adim 2

        private void Adim2Kur(Panel icerik)
        {

            BaslikBlogu(icerik, "ADIM 2 · OYUN", "Oyun klasörünü seç",
                "Yamanın uygulanacağı kurulum dizinini belirle. Steam kimliği varsa otomatik bulunur.");

            _oyunGiris = new GirisAlani("Örn. D:\\SteamLibrary\\steamapps\\common\\Oyun Adı")
            {
                Location = new Point(Pad, 130),
                Size = new Size(IciW, 44)
            };
            _oyunGiris.TextChangedHandler += delegate { OyunDurumGuncelle(); ButonlariYenile(); };
            icerik.Controls.Add(_oyunGiris);

            var gozat = new YuvarlakButon
            {
                Location = new Point(Pad, 186),
                Size = new Size(132, 40),
                Text = "Gözat…",
                Ikon = IkonTuru.Klasor,
                Tur = ButonTur.Ikincil
            };
            gozat.Click += delegate { OyunSecDialog(); };
            icerik.Controls.Add(gozat);

            var steam = new YuvarlakButon
            {
                Location = new Point(Pad + 144, 186),
                Size = new Size(176, 40),
                Text = "Steam'de bul",
                Ikon = IkonTuru.Ara,
                Tur = ButonTur.Ikincil
            };
            steam.Click += delegate { SteamAra(true); };
            icerik.Controls.Add(steam);

            _oyunDurum = new OnaySatiri
            {
                Location = new Point(Pad, 238),
                Size = new Size(IciW, 26),
                Metin = "Klasör seçilmedi.",
                Tur = OnaySatiri.Tip.Uyari
            };
            icerik.Controls.Add(_oyunDurum);

            var ipucu = new Kart { Location = new Point(Pad, 286), Size = new Size(IciW, 128) };
            icerik.Controls.Add(ipucu);

            Yazi(ipucu, "İPUÇLARI", Tema.FEtiket, Tema.CokSoluk, 20, 14, 300, 16);
            Yazi(ipucu, "• Klasörü doğrudan bu pencerenin üzerine sürükleyebilirsin.", Tema.FKucuk, Tema.Metin, 20, 42, IciW - 40, 20);
            Yazi(ipucu, "• Steam kütüphaneleri libraryfolders.vdf üzerinden taranır.", Tema.FKucuk, Tema.Metin, 20, 66, IciW - 40, 20);
            Yazi(ipucu, "• Program Files altındaki oyunlarda yönetici izni istenir.", Tema.FKucuk, Tema.Metin, 20, 90, IciW - 40, 20);

            _oyunIpucu = Yazi(icerik, string.Empty, Tema.FKucuk, Tema.Soluk, Pad + 340, 240, IciW - 340, 22);
            _oyunIpucu.TextAlign = ContentAlignment.MiddleRight;

            var dosyalar = new Kart { Location = new Point(Pad, 424), Size = new Size(IciW, 148) };
            icerik.Controls.Add(dosyalar);

            Yazi(dosyalar, "KURULACAK DOSYALAR", Tema.FEtiket, Tema.CokSoluk, 20, 12, 400, 16);
            _dosyaSayisi = Yazi(dosyalar, string.Empty, Tema.FEtiket, Tema.Vurgu, IciW - 220, 12, 200, 16);
            _dosyaSayisi.TextAlign = ContentAlignment.MiddleRight;
            _dosyaOnizleme = Yazi(dosyalar, "Paket seçildiğinde hedef dosyalar burada listelenir.",
                Tema.FMono, Tema.Soluk, 20, 36, IciW - 40, 104);
            _dosyaOnizleme.TextAlign = ContentAlignment.TopLeft;
        }

        // ================================================================ adim 3

        private void Adim3Kur(Panel icerik)
        {

            BaslikBlogu(icerik, "ADIM 3 · KONTROL", "Kontrol et ve uygula",
                "Kurulumdan önce paket bütünlüğü ve oyun klasörü bir kez daha doğrulanır.");

            var ozet = new Kart { Location = new Point(Pad, 110), Size = new Size(IciW, 272) };
            icerik.Controls.Add(ozet);

            Yazi(ozet, "KURULUM ÖZETİ", Tema.FEtiket, Tema.CokSoluk, 20, 14, 300, 16);

            var anahtarlar = new[] { "Yama paketi", "Oyun", "Sürüm", "Hedef klasör", "Dosya", "Boyut", "Oyun klasörü" };
            _ozetDegerleri = new Label[anahtarlar.Length];
            for (var i = 0; i < anahtarlar.Length; i++)
            {
                var y = 46 + i * 30;
                Yazi(ozet, anahtarlar[i], Tema.FEtiket, Tema.Soluk, 20, y, 120, 22);
                _ozetDegerleri[i] = Yazi(ozet, "—", Tema.FGovde, Tema.Metin, 150, y, IciW - 180, 22);
                _ozetDegerleri[i].AutoEllipsis = true;
            }

            var kontrol = new Kart { Location = new Point(Pad, 398), Size = new Size(IciW, 150) };
            icerik.Controls.Add(kontrol);

            Yazi(kontrol, "GÜVENLİK KONTROLLERİ", Tema.FEtiket, Tema.CokSoluk, 20, 14, 300, 16);

            var metinler = new[]
            {
                "Paketteki her dosyanın SHA-256 özeti manifestle karşılaştırılır.",
                "Yalnızca yamanın değiştireceği dosyalar yedeklenir.",
                "Oyun açıksa kurulum başlatılmaz; hata olursa değişiklik geri alınır."
            };
            _kontroller = new OnaySatiri[metinler.Length];
            for (var i = 0; i < metinler.Length; i++)
            {
                _kontroller[i] = new OnaySatiri
                {
                    Metin = metinler[i],
                    Tur = OnaySatiri.Tip.Tamam,
                    Location = new Point(18, 42 + i * 32),
                    Size = new Size(IciW - 40, 26)
                };
                kontrol.Controls.Add(_kontroller[i]);
            }
        }

        // ================================================================ adim 4

        private void Adim4Kur(Panel icerik)
        {

            BaslikBlogu(icerik, "ADIM 4 · UYGULAMA", "Kurulum",
                "Dosyalar doğrulanıyor, yedekleniyor ve oyun klasörüne yazılıyor.");

            Yazi(icerik, "KURULUM İLERLEMESİ", Tema.FEtiket, Tema.CokSoluk, Pad, 100, 300, 16);

            _yuzde = Yazi(icerik, "%0", Tema.FSayi, Tema.Vurgu, Pad + IciW - 76, 94, 76, 22);
            _yuzde.TextAlign = ContentAlignment.MiddleRight;

            _cubuk = new IlerlemeCubugu { Location = new Point(Pad, 124), Size = new Size(IciW, 10) };
            icerik.Controls.Add(_cubuk);

            _islemDurum = Yazi(icerik, "Hazırlanıyor…", Tema.FKucuk, Tema.Soluk, Pad, 142, IciW, 20);

            _bildirim = new Bildirim
            {
                Location = new Point(Pad, 172),
                Size = new Size(IciW, 96),
                Visible = false
            };
            icerik.Controls.Add(_bildirim);

            var gunluk = new Kart { Location = new Point(Pad, 280), Size = new Size(IciW, 246) };
            icerik.Controls.Add(gunluk);

            Yazi(gunluk, "İŞLEM GÜNLÜĞÜ", Tema.FEtiket, Tema.CokSoluk, 20, 12, 300, 16);

            _log = new TextBox
            {
                Location = new Point(16, 36),
                Size = new Size(IciW - 32, 196),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.None,
                BorderStyle = BorderStyle.None,
                BackColor = Tema.Panel3,
                ForeColor = Tema.Soluk,
                Font = Tema.FMono,
                TabStop = false
            };
            gunluk.Controls.Add(_log);

            var gunlukAc = new YuvarlakButon
            {
                Location = new Point(Pad, 536),
                Size = new Size(140, 32),
                Text = "Günlüğü aç",
                Ikon = IkonTuru.Disa,
                Tur = ButonTur.Hayalet
            };
            gunlukAc.Click += delegate { KlasorAc(YamalikYollari.Gunlukler); };
            icerik.Controls.Add(gunlukAc);

            var yedekAc = new YuvarlakButon
            {
                Location = new Point(Pad + 150, 536),
                Size = new Size(150, 32),
                Text = "Yedek klasörü",
                Ikon = IkonTuru.Klasor,
                Tur = ButonTur.Hayalet
            };
            yedekAc.Click += delegate { KlasorAc(YamalikYollari.Yedekler); };
            icerik.Controls.Add(yedekAc);

            _yeniYama = new YuvarlakButon
            {
                Location = new Point(Pad + 310, 536),
                Size = new Size(170, 32),
                Text = "Yeni yama uygula",
                Ikon = IkonTuru.Yildiz,
                Tur = ButonTur.Hayalet,
                Visible = false
            };
            _yeniYama.Click += delegate { Sifirla(); };
            icerik.Controls.Add(_yeniYama);
        }

        // ============================================================ yardimcilar

        private static Label Yazi(Control ebeveyn, string metin, Font font, Color renk, int x, int y, int w, int h)
        {
            var l = new Label
            {
                Text = metin,
                Font = font,
                ForeColor = renk,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(x, y),
                Size = new Size(w, h),
                TextAlign = ContentAlignment.MiddleLeft
            };
            ebeveyn.Controls.Add(l);
            return l;
        }

        private Control BaslikBlogu(Control icerik, string etiket, string baslik, string aciklama)
        {
            var kap = new Panel { Location = new Point(Pad, 18), Size = new Size(IciW, 84), BackColor = Color.Transparent };

            var e = new Label
            {
                Text = etiket,
                Font = Tema.FEtiket,
                ForeColor = Tema.Vurgu,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(0, 0),
                Size = new Size(IciW, 14)
            };
            kap.Controls.Add(e);

            var b = new Label
            {
                Text = baslik,
                Font = Tema.FBaslik,
                ForeColor = Tema.MetinGuclu,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(0, 16),
                Size = new Size(IciW, 34),
                TextAlign = ContentAlignment.MiddleLeft
            };
            kap.Controls.Add(b);

            var a = new Label
            {
                Text = aciklama,
                Font = Tema.FGovde,
                ForeColor = Tema.Soluk,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(0, 54),
                Size = new Size(IciW, 22),
                AutoEllipsis = true
            };
            kap.Controls.Add(a);

            icerik.Controls.Add(kap);
            return kap;
        }

        // ================================================================ akis

        private void RayTiklandi(int hedef)
        {
            if (_mesgul || hedef > _enIleri || hedef == _adim) return;
            AdimaGit(hedef);
        }

        private void AdimaGit(int adim)
        {
            _adim = adim;
            if (adim > _enIleri) _enIleri = adim;

            for (var i = 0; i < 4; i++)
            {
                _adimPanelleri[i].Visible = i == adim;

                _adimOgeleri[i].Durum = i < adim ? AdimDurum.Tamam : (i == adim ? AdimDurum.Aktif : AdimDurum.Bekliyor);
                _adimOgeleri[i].Tiklanabilir = i <= _enIleri && i != adim;
            }

            _sayac.Text = "ADIM " + (adim + 1) + " / 4";
            ButonlariYenile();

            if (adim == 2) OzetGuncelle();
            if (adim == 3) _yeniYama.Visible = _sonuc != null && !_mesgul;
        }

        private void ButonlariYenile()
        {
            _geri.Tur = ButonTur.Ikincil;
            _geri.Ikon = IkonTuru.Geri;
            _ileri.Tur = ButonTur.Birincil;
            _ileri.Ikon = IkonTuru.Ileri;
            _geri.Enabled = !_mesgul;
            _ileri.Enabled = !_mesgul;

            switch (_adim)
            {
                case 0:
                    _geri.Text = "Kapat";
                    _geri.Ikon = IkonTuru.Yok;
                    _geri.Tur = ButonTur.Hayalet;
                    _geri.Enabled = true;
                    _ileri.Text = "Devam";
                    _ileri.Enabled = _paket != null && !_mesgul;
                    break;

                case 1:
                    _geri.Text = "Geri";
                    _ileri.Text = "Devam";
                    _ileri.Enabled = Directory.Exists(OyunKlasoru()) && !_mesgul;
                    break;

                case 2:
                    _geri.Text = "Geri";
                    _ileri.Text = "Yama Uygula";
                    _ileri.Ikon = IkonTuru.Onay;
                    _ileri.Enabled = _paket != null && Directory.Exists(OyunKlasoru()) && !_mesgul;
                    break;

                case 3:
                    if (_mesgul)
                    {
                        _geri.Text = "Geri";
                        _geri.Enabled = false;
                        _ileri.Text = "Kuruluyor…";
                        _ileri.Ikon = IkonTuru.Yok;
                        _ileri.Enabled = false;
                    }
                    else if (_sonuc != null)
                    {
                        if (_geriAlindi)
                        {
                            _geri.Text = "Geri alındı";
                            _geri.Enabled = false;
                        }
                        else
                        {
                            _geri.Text = "Kurulumu geri al";
                            _geri.Tur = ButonTur.Tehlike;
                            _geri.Ikon = IkonTuru.Geri;
                            _geri.Enabled = true;
                        }

                        var steam = _kurulanAppId.HasValue && _kurulanAppId.Value > 0;
                        _ileri.Text = steam ? "Oyunu başlat" : "Klasörü aç";
                        _ileri.Ikon = steam ? IkonTuru.Oynat : IkonTuru.Klasor;
                        _ileri.Enabled = true;
                    }
                    else
                    {
                        _geri.Text = "Geri";
                        _geri.Enabled = true;
                        _ileri.Text = "Tekrar dene";
                        _ileri.Ikon = IkonTuru.Onay;
                        _ileri.Enabled = true;
                    }
                    break;
            }
        }

        private void IleriTiklandi()
        {
            if (_mesgul) return;

            switch (_adim)
            {
                case 0:
                    if (_paket == null) { PaketSecDialog(); return; }
                    AdimaGit(1);
                    if (_oyunGiris.Text.Length == 0 && _ayarlar != null)
                    {
                        var kayitli = _ayarlar.Klasor(KurulumYapici.GameId(_paket.Manifest));
                        if (!string.IsNullOrEmpty(kayitli) && Directory.Exists(kayitli))
                            _oyunGiris.Text = kayitli;
                    }
                    OyunDurumGuncelle();
                    ButonlariYenile();
                    break;

                case 1:
                    if (!Directory.Exists(OyunKlasoru()))
                    {
                        _oyunDurum.Tur = OnaySatiri.Tip.Uyari;
                        _oyunDurum.Metin = "Geçerli bir klasör seç.";
                        _oyunDurum.Invalidate();
                        return;
                    }
                    KlasoruKaydet();
                    AdimaGit(2);
                    break;

                case 2:
                    KurulumuBaslat();
                    break;

                case 3:
                    if (_sonuc != null) OyunuBaslat();
                    else KurulumuBaslat();
                    break;
            }
        }

        private void GeriTiklandi()
        {
            if (_mesgul) return;

            switch (_adim)
            {
                case 0:
                    _kapaniyor = true;
                    Close();
                    break;
                case 1:
                    AdimaGit(0);
                    break;
                case 2:
                    AdimaGit(1);
                    break;
                case 3:
                    if (_sonuc != null && !_geriAlindi) GeriaAlTiklandi();
                    else if (_sonuc == null) AdimaGit(2);
                    else { _kapaniyor = true; Close(); }
                    break;
            }
        }

        // ================================================================ paket

        private void PaketSecDialog()
        {
            using (var d = new OpenFileDialog())
            {
                d.Title = "Yama paketini seç";
                d.Filter = "Yama paketi (*.zip)|*.zip|Tüm dosyalar (*.*)|*.*";
                if (d.ShowDialog(this) == DialogResult.OK)
                    PaketSec(d.FileName, true);
            }
        }

        private void PaketSec(string yol, bool ilerle)
        {
            try
            {
                var paket = PaketOkuyucu.Oku(yol);
                _paket = paket;

                _ayarlar.sonPaket = yol;
                AyarYoneticisi.Kaydet(_ayarlar);

                PaketGorunum();
                if (ilerle)
                {
                    AdimaGit(1);
                    var kayitli = _ayarlar.Klasor(KurulumYapici.GameId(paket.Manifest));
                    if (!string.IsNullOrEmpty(kayitli) && Directory.Exists(kayitli))
                        _oyunGiris.Text = kayitli;
                    OyunDurumGuncelle();
                    ButonlariYenile();
                }
            }
            catch (Exception ex)
            {
                _paket = null;
                PaketGorunum();
                _bildirim.Ayarla(Bildirim.Tip.Hata, "Paket okunamadı", ex.Message);
                MessageBox.Show(ex.Message, "Paket okunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PaketTemizle()
        {
            _paket = null;
            _ayarlar.sonPaket = null;
            AyarYoneticisi.Kaydet(_ayarlar);
            PaketGorunum();
            AdimaGit(0);
            ButonlariYenile();
        }

        private void PaketGorunum()
        {
            if (_paket == null)
            {
                _surukle.Secili = false;
                _surukle.Invalidate();
                _kaldir.Visible = false;
                _paketKart.Visible = false;
                _paketIpucu.Visible = true;
                _paketIpucu.BringToFront();
                for (var i = 0; i < _paketDegerleri.Length; i++) _paketDegerleri[i].Text = "—";
                DosyaOnizlemeGuncelle(false);
                return;
            }

            var m = _paket.Manifest;
            _surukle.Secili = true;
            _surukle.UstSatir = m.GorunenAd + "  ·  v" + (m.version ?? "-");
            _surukle.OrtaSatir = m.GorunenOyun + "  ·  " + _paket.Dosyalar.Count + " dosya  ·  " + Boyut(_paket.ToplamBayt);
            _surukle.Invalidate();

            _kaldir.Visible = true;
            _paketKart.Visible = true;
            _paketIpucu.Visible = false;
            _paketKart.BringToFront();

            _paketDegerleri[0].Text = m.GorunenOyun;
            _paketDegerleri[1].Text = m.version ?? "—";
            _paketDegerleri[2].Text = string.IsNullOrEmpty(m.target) ? "Oyun kökü" : m.target;
            _paketDegerleri[3].Text = _paket.Dosyalar.Count + " dosya";
            _paketDegerleri[4].Text = Boyut(_paket.ToplamBayt);

            DosyaOnizlemeGuncelle(false);
        }

        // ================================================================ oyun

        private string OyunKlasoru()
        {
            return _oyunGiris == null ? string.Empty : _oyunGiris.Text.Trim().Trim('"');
        }

        private void OyunSecDialog()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Oyunun kurulu olduğu klasörü seç";
                var mevcut = OyunKlasoru();
                if (Directory.Exists(mevcut)) d.SelectedPath = mevcut;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    _oyunGiris.Text = d.SelectedPath;
                    _sonBuildId = null;
                    OyunDurumGuncelle();
                    ButonlariYenile();
                }
            }
        }

        private void Done()
        {
        }

        private void KlasoruKaydet()
        {
            if (_paket == null) return;
            var gameId = KurulumYapici.GameId(_paket.Manifest);
            _ayarlar.KlasorAyarla(gameId, OyunKlasoru());
            AyarYoneticisi.Kaydet(_ayarlar);
        }

        private void OyunDurumGuncelle()
        {
            var yol = OyunKlasoru();
            if (yol.Length == 0)
            {
                _oyunDurum.Tur = OnaySatiri.Tip.Uyari;
                _oyunDurum.Metin = "Klasör seçilmedi.";
            }
            else if (Directory.Exists(yol))
            {
                _oyunDurum.Tur = OnaySatiri.Tip.Tamam;
                _oyunDurum.Metin = "Klasör bulundu: " + yol;
            }
            else
            {
                _oyunDurum.Tur = OnaySatiri.Tip.Uyari;
                _oyunDurum.Metin = "Bu yolda bir klasör yok.";
            }
            _oyunDurum.Invalidate();

            if (_oyunIpucu != null)
                _oyunIpucu.Text = _sonBuildId == null ? string.Empty : "Steam build: " + _sonBuildId;

            DosyaOnizlemeGuncelle(_adim == 2 && _paket != null);
        }

        private void DosyaOnizlemeGuncelle(bool ozet)
        {
            if (_dosyaOnizleme == null) return;
            if (_dosyaSayisi != null)
                _dosyaSayisi.Text = _paket == null ? string.Empty : _paket.Dosyalar.Count + " DOSYA";
            if (_paket == null)
            {
                _dosyaOnizleme.Text = "Paket seçildiğinde hedef dosyalar burada listelenir.";
                _dosyaOnizleme.ForeColor = Tema.Soluk;
                if (ozet) OzetGuncelle();
                return;
            }

            var satirlar = new List<string>();
            var sinir = Math.Min(_paket.Dosyalar.Count, 6);
            for (var i = 0; i < sinir; i++)
                satirlar.Add("  " + _paket.Dosyalar[i].path);
            if (_paket.Dosyalar.Count > sinir)
                satirlar.Add("  …  +" + (_paket.Dosyalar.Count - sinir) + " dosya daha");

            _dosyaOnizleme.Text = string.Join(Environment.NewLine, satirlar.ToArray());
            _dosyaOnizleme.ForeColor = Tema.Metin;
            if (ozet) OzetGuncelle();
        }

        private void SteamAra(bool kullaniciIstedi)
        {
            if (_paket == null)
            {
                if (kullaniciIstedi) Uyari("Önce bir yama paketi seç.");
                return;
            }

            OyunKonumu konum = null;
            var appId = _paket.Manifest.steamAppId;

            if (appId.HasValue && appId.Value > 0)
                konum = SteamBulucu.Bul(appId.Value);

            // Steam kimliği yoksa (veya bulunamadıysa) oyun adına göre kütüphaneyi tara.
            if (konum == null)
                konum = SteamBulucu.AdaGoreBul(_paket.Manifest.GorunenOyun);

            if (konum == null)
            {
                if (kullaniciIstedi)
                {
                    var neden = SteamBulucu.SteamKoku() == null
                        ? "Bu bilgisayarda Steam kurulu görünmüyor."
                        : "Steam kütüphanesinde bu oyun bulunamadı.";
                    Uyari(neden + " Klasörü elle seçebilirsin.");
                }
                return;
            }

            _oyunGiris.Text = konum.Klasor;
            _sonBuildId = konum.BuildId;
            OyunDurumGuncelle();
            KlasoruKaydet();
            ButonlariYenile();
        }

        private void Uyari(string mesaj)
        {
            _oyunDurum.Tur = OnaySatiri.Tip.Uyari;
            _oyunDurum.Metin = mesaj;
            _oyunDurum.Invalidate();
        }

        private void OzetGuncelle()
        {
            if (_paket == null) return;
            var m = _paket.Manifest;
            _ozetDegerleri[0].Text = m.GorunenAd;
            _ozetDegerleri[1].Text = m.GorunenOyun;
            _ozetDegerleri[2].Text = m.version ?? "—";
            _ozetDegerleri[3].Text = string.IsNullOrEmpty(m.target) ? "Oyun kökü" : m.target;
            _ozetDegerleri[4].Text = _paket.Dosyalar.Count + " dosya";
            _ozetDegerleri[5].Text = Boyut(_paket.ToplamBayt);
            _ozetDegerleri[6].Text = OyunKlasoru();
        }

        // ============================================================== kurulum

        private void KurulumuBaslat()
        {
            if (_mesgul) return;

            if (_paket == null)
            {
                PaketSecDialog();
                if (_paket == null) return;
            }

            var oyun = OyunKlasoru();
            if (!Directory.Exists(oyun))
            {
                AdimaGit(1);
                _oyunDurum.Tur = OnaySatiri.Tip.Uyari;
                _oyunDurum.Metin = "Kurulumdan önce geçerli bir oyun klasörü seç.";
                _oyunDurum.Invalidate();
                return;
            }

            KlasoruKaydet();
            AdimaGit(3);

            _sonuc = null;
            _geriAlindi = false;
            _kurulanAppId = _paket.Manifest.steamAppId;
            _kurulanGameId = KurulumYapici.GameId(_paket.Manifest);
            _kurulanKlasor = oyun;
            _yeniYama.Visible = false;
            _log.Clear();
            _cubuk.Deger = 0;
            _yuzde.Text = "%0";
            _bildirim.Visible = false;

            var kilit = OyunKontrol.CalisanDosya(_paket, oyun);
            if (kilit != null)
            {
                Mesgul(false);
                _islemDurum.Text = "Kurulum başlatılmadı.";
                _bildirim.Ayarla(Bildirim.Tip.Hata, "Oyun açık görünüyor",
                    "Şu dosya kilitli: " + kilit + "\nOyunu kapatıp “Tekrar dene”ye bas.");
                ButonlariYenile();
                GunlukYaz("Oyun acik oldugu icin kurulum durduruldu: " + kilit);
                return;
            }

            var paket = _paket;
            var buildId = _sonBuildId;
            if (string.IsNullOrEmpty(buildId) && paket.Manifest.steamAppId.HasValue && paket.Manifest.steamAppId.Value > 0)
            {
                var konum = SteamBulucu.Bul(paket.Manifest.steamAppId.Value);
                if (konum != null) buildId = konum.BuildId;
            }

            Mesgul(true);
            _islemDurum.Text = "Dosyalar doğrulanıyor…";
            _bildirim.Ayarla(Bildirim.Tip.Bilgi, "Kurulum sürüyor",
                "Paket doğrulanıyor, yedek alınıyor ve dosyalar kopyalanıyor. Bu pencereyi kapatma.");
            GunlukYaz("Kurulum basladi: " + paket.Manifest.GorunenAd + " -> " + oyun);

            var isParcacik = new Thread(delegate ()
            {
                try
                {
                    PaketOkuyucu.Dogrula(paket, delegate (int y, string m)
                    {
                        Ilerleme((int)(y * 0.35), m);
                    });

                    var sonuc = KurulumYapici.Kur(paket, oyun, buildId, paket.Manifest.steamAppId,
                        delegate (int y, string m)
                        {
                            Ilerleme(35 + (int)(y * 0.65), m);
                        });

                    BeginInvoke(new Action(delegate { KurulumBasarili(paket, buildId, sonuc); }));
                }
                catch (UnauthorizedAccessException ex)
                {
                    BeginInvoke(new Action<Exception>(YoneticiGerekli), ex);
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action<Exception>(KurulumHatasi), ex);
                }
            });
            isParcacik.IsBackground = true;
            isParcacik.Start();
        }

        private void KurulumBasarili(Paket paket, string buildId, KurulumYapici.Sonuc sonuc)
        {
            _sonuc = sonuc;
            Mesgul(false);
            Ilerleme(100, "Kurulum tamamlandı.");

            _bildirim.Ayarla(Bildirim.Tip.Basari, "Yama uygulandı",
                paket.Manifest.GorunenAd + " başarıyla kuruldu.\nYedek: " + KisaYol(sonuc.YedekKlasoru));
            _islemDurum.Text = "Tamamlandı. Oyunu başlatabilirsin.";
            _yeniYama.Visible = true;

            _ayarlar.KlasorAyarla(_kurulanGameId, _kurulanKlasor);
            _ayarlar.BuildIdAyarla(_kurulanGameId, buildId);
            AyarYoneticisi.Kaydet(_ayarlar);

            GunlukYaz("KURULDU: " + paket.Manifest.GorunenAd + " -> " + _kurulanKlasor);
            ButonlariYenile();
        }

        private void KurulumHatasi(Exception ex)
        {
            Mesgul(false);
            _cubuk.Deger = 0;
            _yuzde.Text = "%0";
            _islemDurum.Text = "Kurulum başarısız oldu.";
            _bildirim.Ayarla(Bildirim.Tip.Hata, "Kurulum başarısız",
                ex.Message + "\nDeğişiklikler otomatik olarak geri alındı.");
            _bildirim.Visible = true;
            GunlukYaz("HATA: " + ex.Message);
            ButonlariYenile();
        }

        private void YoneticiGerekli(Exception ex)
        {
            Mesgul(false);
            _islemDurum.Text = "Yazma izni gerekiyor.";
            _bildirim.Ayarla(Bildirim.Tip.Uyari, "Yönetici izni gerekiyor",
                "Oyun klasörü korumalı bir konumda. Uygulamayı yönetici olarak yeniden başlatabilirsin.");
            GunlukYaz("IZIN HATASI: " + ex.Message);

            var cevap = MessageBox.Show(
                "Oyun klasörüne yazmak için yönetici izni gerekiyor.\n\n" +
                "Uygulama yönetici olarak yeniden başlatılsın mı?",
                "Yönetici izni", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (cevap != DialogResult.Yes)
            {
                ButonlariYenile();
                return;
            }

            try
            {
                var bilgi = new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    Arguments = "--yedek-kok \"" + YamalikYollari.Kok + "\"",
                    Verb = "runas",
                    UseShellExecute = true
                };
                Process.Start(bilgi);
                _kapaniyor = true;
                Close();
            }
            catch
            {
                MessageBox.Show("Yönetici olarak başlatılamadı.", "Yamalık",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void GeriaAlTiklandi()
        {
            if (_mesgul) return;

            var gameId = _kurulanGameId ?? EnSonYedekOyunu();
            if (string.IsNullOrEmpty(gameId))
            {
                _bildirim.Ayarla(Bildirim.Tip.Uyari, "Yedek yok", "Geri alınacak bir yedek bulunamadı.");
                return;
            }

            var klasor = YedekYoneticisi.SonYedekKlasoru(gameId);
            var kayit = YedekYoneticisi.Oku(klasor);
            if (kayit == null || kayit.geriAlindi)
            {
                _bildirim.Ayarla(Bildirim.Tip.Uyari, "Yedek yok", "Geri alınacak bir yedek bulunamadı.");
                return;
            }

            if (GeriAlma.BuildIdDegistiMi(kayit))
            {
                var cevap = MessageBox.Show(
                    "Oyun kurulumdan sonra güncellenmiş görünüyor.\n\n" +
                    "Eski yedeği geri yüklemek oyun dosyalarını bozabilir. " +
                    "Bunun yerine Steam dosya doğrulaması açılsın mı?",
                    "Oyun güncellenmiş", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (cevap == DialogResult.Yes && kayit.steamAppId.HasValue)
                    Process.Start("steam://validate/" + kayit.steamAppId.Value);
                return;
            }

            if (MessageBox.Show(
                    kayit.paketAdi + " geri alınsın mı?\n\n" + kayit.oyunKlasoru,
                    "Geri al", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                GeriAlma.GeriAl(gameId);
                _geriAlindi = true;
                _cubuk.Deger = 0;
                _yuzde.Text = "%0";
                _islemDurum.Text = "Değişiklikler geri alındı.";
                _bildirim.Ayarla(Bildirim.Tip.Bilgi, "Geri alındı",
                    kayit.paketAdi + " kaldırıldı; orijinal dosyalar geri yüklendi.");
                GunlukYaz("GERI ALINDI: " + kayit.paketAdi);
            }
            catch (Exception ex)
            {
                _bildirim.Ayarla(Bildirim.Tip.Hata, "Geri alma başarısız", ex.Message);
                GunlukYaz("GERI ALMA HATASI: " + ex.Message);
            }
            ButonlariYenile();
        }

        // ================================================================ oyun

        private void OyunuBaslat()
        {
            try
            {
                if (_kurulanAppId.HasValue && _kurulanAppId.Value > 0)
                {
                    Process.Start("steam://rungameid/" + _kurulanAppId.Value);
                    return;
                }
                KlasorAc(string.IsNullOrEmpty(_kurulanKlasor) ? OyunKlasoru() : _kurulanKlasor);
            }
            catch (Exception ex)
            {
                _bildirim.Ayarla(Bildirim.Tip.Hata, "Başlatılamadı", ex.Message);
            }
        }

        private void KlasorAc(string yol)
        {
            try
            {
                if (!Directory.Exists(yol)) Directory.CreateDirectory(yol);
                Process.Start("explorer.exe", "\"" + yol + "\"");
            }
            catch { }
        }

        private void Sifirla()
        {
            _sonuc = null;
            _geriAlindi = false;
            _kurulanKlasor = null;
            _kurulanGameId = null;
            _kurulanAppId = null;
            _paket = null;
            _ayarlar.sonPaket = null;
            AyarYoneticisi.Kaydet(_ayarlar);

            _cubuk.Deger = 0;
            _yuzde.Text = "%0";
            _islemDurum.Text = "Hazırlanıyor…";
            _bildirim.Visible = false;
            _log.Clear();
            _yeniYama.Visible = false;

            PaketGorunum();
            _enIleri = 0;
            AdimaGit(0);
            ButonlariYenile();
        }

        // =============================================================== yardim

        private void Mesgul(bool mesgul)
        {
            _mesgul = mesgul;
            Cursor = mesgul ? Cursors.WaitCursor : Cursors.Default;
            _ileri.Enabled = !mesgul;
            _geri.Enabled = !mesgul;
            if (mesgul) _yeniYama.Visible = false;
            ButonlariYenile();
        }

        private void Ilerleme(int yuzde, string mesaj)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int, string>(Ilerleme), yuzde, mesaj);
                return;
            }
            _cubuk.Deger = yuzde;
            _yuzde.Text = "%" + yuzde;
            if (!string.IsNullOrEmpty(mesaj)) _islemDurum.Text = mesaj;
        }

        private void GunlukYaz(string metin)
        {
            var satir = DateTime.Now.ToString("HH:mm:ss") + "   " + metin;
            _log.AppendText(satir + Environment.NewLine);

            // Cubuk kullanmadan son satirlari gorunur tut: eski satirlari kirp.
            var satirlar = _log.Lines;
            var sinir = Math.Max(8, _log.ClientSize.Height / (_log.Font.Height + 1));
            if (satirlar.Length > sinir)
            {
                var kirp = new string[sinir];
                Array.Copy(satirlar, satirlar.Length - sinir, kirp, 0, sinir);
                _log.Lines = kirp;
            }

            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
            Gunluk.Yaz(metin);
        }

        private string EnSonYedekOyunu()
        {
            try
            {
                if (!Directory.Exists(YamalikYollari.Yedekler)) return null;
                string enIyi = null;
                var enYeni = DateTime.MinValue;
                foreach (var oyunKlasoru in Directory.GetDirectories(YamalikYollari.Yedekler))
                {
                    foreach (var yedek in Directory.GetDirectories(oyunKlasoru))
                    {
                        var kayit = Path.Combine(yedek, YedekYoneticisi.KayitAdi);
                        if (!File.Exists(kayit)) continue;
                        var zaman = File.GetLastWriteTime(kayit);
                        if (zaman > enYeni)
                        {
                            enYeni = zaman;
                            enIyi = Path.GetFileName(oyunKlasoru);
                        }
                    }
                }
                return enIyi;
            }
            catch { return null; }
        }

        /// <summary>Uzun yolu "…\son-iki-parca" bicimine indirger.</summary>
        private static string KisaYol(string yol)
        {
            if (string.IsNullOrEmpty(yol)) return "—";
            var parcalar = yol.TrimEnd('\\').Split('\\');
            if (parcalar.Length <= 3) return yol;
            return "…\\" + parcalar[parcalar.Length - 2] + "\\" + parcalar[parcalar.Length - 1];
        }

        private static string Boyut(long bayt)        {
            if (bayt >= 1024L * 1024L) return (bayt / (1024.0 * 1024.0)).ToString("0.0") + " MB";
            if (bayt >= 1024L) return (bayt / 1024.0).ToString("0") + " KB";
            return bayt + " B";
        }

        // =============================================================== tepsi

        private void TepsiKur()
        {
            Icon ikon;
            try
            {
                using (var bmp = new Bitmap(32, 32))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.Transparent);
                        using (var firca = new SolidBrush(Tema.Vurgu))
                            g.FillEllipse(firca, 1, 1, 30, 30);
                        using (var font = new Font("Segoe UI", 15f, FontStyle.Bold))
                        using (var firca = new SolidBrush(Tema.CokDerin))
                        {
                            var olcum = g.MeasureString("Y", font);
                            g.DrawString("Y", font, firca, (32 - olcum.Width) / 2f, (32 - olcum.Height) / 2f);
                        }
                    }
                    ikon = Icon.FromHandle(bmp.GetHicon());
                }
            }
            catch
            {
                ikon = SystemIcons.Application;
            }

            var menu = new ContextMenuStrip
            {
                BackColor = Tema.Panel2,
                ForeColor = Tema.Metin,
                Renderer = new ToolStripProfessionalRenderer(new KoyuRenkTablosu())
            };
            menu.Items.Add("Göster", null, delegate { Goster(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, delegate { _kapaniyor = true; Close(); });

            _tepsi = new NotifyIcon
            {
                Icon = ikon,
                Text = "Yamalık · Kurulum Yardımcısı",
                Visible = true,
                ContextMenuStrip = menu
            };
            _tepsi.DoubleClick += delegate { Goster(); };
            Icon = ikon;
        }

        private void Goster()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        // ============================================================ surukle

        /// <summary>Yalnizca gelistirme/onizleme icin: paketi ve adimi hazir acar.</summary>
        public void DemoPaket(string yol)        {
            PaketSec(yol, false);
        }

        public void DemoOyun(string klasor)
        {
            _oyunGiris.Text = klasor;
            OyunDurumGuncelle();
        }

        public void DemoAdim(int adim)        {
            _enIleri = Math.Max(_enIleri, adim);
            AdimaGit(adim);
            if (adim == 3)
            {
                _sonuc = new KurulumYapici.Sonuc { Mesaj = "demo" };
                _kurulanKlasor = OyunKlasoru();
                _yeniYama.Visible = true;
                _cubuk.Deger = 72;
                _yuzde.Text = "%72";
                _islemDurum.Text = "Kuruluyor: Data/strings.ini";
                _bildirim.Ayarla(Bildirim.Tip.Bilgi, "Kurulum sürüyor",
                    "Paket doğrulanıyor, yedek alınıyor ve dosyalar kopyalanıyor.");
                GunlukYaz("demo: Data/strings.ini kopyalandi");
                GunlukYaz("demo: yedek alindi -> %AppData%\\Yamalik\\backups");
            }
            ButonlariYenile();
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                if (_surukle != null) _surukle.Uzerinde = true;
            }
            else e.Effect = DragDropEffects.None;
            base.OnDragEnter(e);
        }

        protected override void OnDragLeave(EventArgs e)
        {
            if (_surukle != null) _surukle.Uzerinde = false;
            base.OnDragLeave(e);
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            if (_surukle != null) _surukle.Uzerinde = false;

            var yollar = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (yollar == null || yollar.Length == 0 || _mesgul) return;

            var yol = yollar[0];
            if (Directory.Exists(yol))
            {
                _oyunGiris.Text = yol;
                _sonBuildId = null;
                OyunDurumGuncelle();
                KlasoruKaydet();
                if (_adim == 0) AdimaGit(1);
                else if (_adim != 3) AdimaGit(1);
                ButonlariYenile();
            }
            else if (File.Exists(yol) && yol.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                PaketSec(yol, true);
            }
            base.OnDragDrop(e);
        }

        private class KoyuRenkTablosu : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Tema.Panel2; } }
            public override Color ImageMarginGradientBegin { get { return Tema.Panel2; } }
            public override Color ImageMarginGradientMiddle { get { return Tema.Panel2; } }
            public override Color ImageMarginGradientEnd { get { return Tema.Panel2; } }
            public override Color MenuBorder { get { return Tema.Cizgi; } }
            public override Color MenuItemBorder { get { return Tema.Cizgi; } }
            public override Color MenuItemSelected { get { return Tema.Panel3; } }
            public override Color SeparatorDark { get { return Tema.CizgiSoft; } }
            public override Color SeparatorLight { get { return Tema.CizgiSoft; } }
        }
    }
}
