using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Yamalik.App
{
    public enum ButonTur { Birincil, Ikincil, Hayalet, Tehlike, Basari }
    public enum AdimDurum { Bekliyor, Aktif, Tamam }

    /// <summary>Yuvarlatilmis, koyu temaya uygun buton.</summary>
    public class YuvarlakButon : Control
    {
        private ButonTur _tur = ButonTur.Ikincil;
        private IkonTuru _ikon = IkonTuru.Yok;
        private bool _uzerinde;
        private bool _basili;
        private int _yaricap = 7;

        public YuvarlakButon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Tema.FButon;
            ForeColor = Tema.Metin;
            Cursor = Cursors.Hand;
            Size = new Size(150, 42);
        }

        public ButonTur Tur
        {
            get { return _tur; }
            set { _tur = value; Invalidate(); }
        }

        public IkonTuru Ikon
        {
            get { return _ikon; }
            set { _ikon = value; Invalidate(); }
        }

        public int Yaricap
        {
            get { return _yaricap; }
            set { _yaricap = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; _basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _basili = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _basili = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { _uzerinde = false; _basili = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color dolgu, kenar, yazi;
            var kenarKalinlik = 1f;

            if (!Enabled)
            {
                dolgu = Tema.Panel3;
                kenar = Tema.CizgiSoft;
                yazi = Tema.CokSoluk;
            }
            else
            {
                switch (_tur)
                {
                    case ButonTur.Birincil:
                        dolgu = _basili ? Tema.YesilKoyu : (_uzerinde ? ColorTranslator.FromHtml("#b9e51f") : Tema.Yesil);
                        kenar = ColorTranslator.FromHtml("#87ad06");
                        yazi = ColorTranslator.FromHtml("#101a05");
                        break;
                    case ButonTur.Basari:
                        dolgu = _basili ? ColorTranslator.FromHtml("#1d3a10") : (_uzerinde ? ColorTranslator.FromHtml("#274a15") : ColorTranslator.FromHtml("#223f13"));
                        kenar = Tema.YesilKoyu;
                        yazi = Tema.YesilMetin;
                        break;
                    case ButonTur.Tehlike:
                        dolgu = _basili ? ColorTranslator.FromHtml("#341410") : (_uzerinde ? ColorTranslator.FromHtml("#45201a") : ColorTranslator.FromHtml("#2d1613"));
                        kenar = ColorTranslator.FromHtml("#6d2a20");
                        yazi = Tema.TehlikeAcik;
                        break;
                    case ButonTur.Hayalet:
                        dolgu = _basili ? Tema.Panel2 : (_uzerinde ? Tema.Panel3 : Color.Empty);
                        kenar = Color.Empty;
                        yazi = _uzerinde ? Tema.MetinGuclu : Tema.Soluk;
                        break;
                    default:
                        dolgu = _basili ? Tema.Panel : (_uzerinde ? Tema.Panel4 : Tema.Panel2);
                        kenar = _uzerinde ? Tema.VurguKoyu : Tema.Cizgi;
                        yazi = _uzerinde ? Tema.MetinGuclu : Tema.Metin;
                        break;
                }
            }

            if (dolgu != Color.Empty)
            {
                if (Enabled && _tur == ButonTur.Birincil)
                {
                    // Parlak birincil dugme: hafif dikey gecis ve ust isik.
                    Tema.DolguGradyan(g, r, _yaricap, Tema.Karistir(dolgu, Color.White, 0.14),
                        Tema.Karistir(dolgu, Color.Black, 0.10));
                    using (var firca = new SolidBrush(Color.FromArgb(46, Color.White)))
                        g.FillRectangle(firca, _yaricap, 1, Math.Max(0, Width - _yaricap * 2 - 2), 2);
                }
                else
                {
                    Tema.Dolgu(g, r, _yaricap, dolgu);
                }

                if (kenar != Color.Empty)
                    Tema.Cerceve(g, r, _yaricap, kenar, kenarKalinlik);
            }

            var ikonBoyut = _ikon == IkonTuru.Yok ? 0 : 15;
            var bosluk = ikonBoyut == 0 ? 0 : 8;
            var olcum = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, TextFormatFlags.NoPadding);
            var toplam = ikonBoyut + bosluk + olcum.Width;
            var x = (Width - toplam) / 2;

            if (ikonBoyut > 0)
                Simgeler.Ciz(g, _ikon, new Rectangle(x, (Height - ikonBoyut) / 2, ikonBoyut, ikonBoyut), yazi);

            Tema.Yaz(g, Text, Font, yazi,
                new Rectangle(x + ikonBoyut + bosluk, 0, olcum.Width + 2, Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        public void IkonMetin(string metin, IkonTuru ikon)
        {
            Text = metin;
            Ikon = ikon;
        }
    }

    /// <summary>Yuvarlatilmis, ince cerceveli yuzey. Cocuk kontroller bu yuzeye oturur.</summary>
    public class Kart : Panel
    {
        private int _yaricap = 10;
        private Color _dolgu = Tema.Panel;
        private Color _kenar = Tema.Cizgi;
        private bool _vurgulu;

        public Kart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public int Yaricap
        {
            get { return _yaricap; }
            set { _yaricap = value; Invalidate(); }
        }

        public Color Dolgu
        {
            get { return _dolgu; }
            set { _dolgu = value; Invalidate(); }
        }

        public Color Kenar
        {
            get { return _kenar; }
            set { _kenar = value; Invalidate(); }
        }

        public bool Vurgulu
        {
            get { return _vurgulu; }
            set { _vurgulu = value; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Once ebeveynin arka planini ciz: saydam kose bosluklari olusmasin.
            base.OnPaintBackground(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);

            if (_vurgulu)
            {
                // disarida hafif bir isik
                using (var yol = Tema.Yuvarlak(new Rectangle(0, 0, Width - 1, Height - 1), _yaricap + 2))
                using (var firca = new SolidBrush(Color.FromArgb(18, Tema.Vurgu)))
                    g.FillPath(firca, yol);
            }

            // Hafif dikey gecis + ust isik: duz panel yerine yuzey hissi.
            var alt = Tema.Karistir(_dolgu, Color.Black, 0.22);
            Tema.DolguGradyan(g, r, _yaricap, Tema.Karistir(_dolgu, Color.White, 0.035), alt);
            Tema.UstIsik(g, r, _yaricap, 22);
            Tema.Cerceve(g, r, _yaricap, _kenar, 1f);
        }
    }

    /// <summary>Sol taraftaki adim gostergesi.</summary>
    public class AdimOgesi : Control
    {
        private AdimDurum _durum = AdimDurum.Bekliyor;
        private bool _uzerinde;

        public AdimOgesi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 62;
        }

        public int Adim { get; set; }
        public string Baslik { get; set; }
        public string Alt { get; set; }
        public bool UstBag { get; set; }
        public bool AltBag { get; set; }

        public AdimDurum Durum
        {
            get { return _durum; }
            set { _durum = value; Invalidate(); }
        }

        public bool Tiklanabilir { get; set; }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Cursor = Tiklanabilir ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);

            if (_durum == AdimDurum.Aktif)
            {
                Tema.Dolgu(g, r, 8, Tema.Panel2);
                using (var firca = new SolidBrush(Tema.Vurgu))
                    g.FillRectangle(firca, 0, 16, 3, Height - 32);
            }
            else if (_uzerinde && Tiklanabilir)
            {
                Tema.Dolgu(g, r, 8, Color.FromArgb(12, Tema.Vurgu));
            }

            var daire = new Rectangle(18, (Height - 26) / 2, 26, 26);
            var aktif = _durum == AdimDurum.Aktif;
            var tamam = _durum == AdimDurum.Tamam;

            // Adimlar arasi akis cizgisi: tamamlanan kisim yesil.
            var bagX = daire.X + daire.Width / 2 - 1;
            if (UstBag)
            {
                using (var firca = new SolidBrush(tamam || aktif ? Tema.YesilKoyu : Tema.CizgiSoft))
                    g.FillRectangle(firca, bagX, 0, 2, daire.Y);
            }
            if (AltBag)
            {
                using (var firca = new SolidBrush(tamam ? Tema.YesilKoyu : Tema.CizgiSoft))
                    g.FillRectangle(firca, bagX, daire.Bottom, 2, Height - daire.Bottom);
            }

            if (tamam)
            {
                using (var firca = new SolidBrush(Tema.YesilKoyu))
                    g.FillEllipse(firca, daire);
                using (var kalem = new Pen(Tema.YesilMetin, 1.8f))
                    g.DrawEllipse(kalem, daire);
                Simgeler.Ciz(g, IkonTuru.Onay, new Rectangle(daire.X + 6, daire.Y + 6, 14, 14), Tema.YesilMetin);
            }
            else if (aktif)
            {
                using (var firca = new SolidBrush(Tema.Vurgu))
                    g.FillEllipse(firca, daire);
                Tema.Yaz(g, Adim.ToString(), Tema.FAdim, Tema.CokDerin, daire, Tema.Orta);
            }
            else
            {
                using (var firca = new SolidBrush(Tema.Panel3))
                    g.FillEllipse(firca, daire);
                using (var kalem = new Pen(Tema.CizgiSoft, 1.2f))
                    g.DrawEllipse(kalem, daire);
                Tema.Yaz(g, Adim.ToString(), Tema.FAdim, Tema.CokSoluk, daire, Tema.Orta);
            }

            var yazi = aktif ? Tema.MetinGuclu : (tamam ? Tema.Metin : Tema.Soluk);
            Tema.Yaz(g, Baslik, Tema.FAdim, yazi,
                new Rectangle(56, 16, Width - 66, 20),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            Tema.Yaz(g, Alt, Tema.FKucuk, aktif ? Tema.Metin : Tema.CokSoluk,
                new Rectangle(56, 36, Width - 66, 18),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Surukle-birak hedefi. Secili paket varsa kompakt karta donusur.</summary>
    public class SurukleAlani : Control
    {
        private bool _uzerinde;
        private bool _secili;

        public SurukleAlani()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 170;
        }

        public string Baslik { get; set; }
        public string Alt { get; set; }
        public string UstSatir { get; set; }
        public string OrtaSatir { get; set; }

        public bool Secili
        {
            get { return _secili; }
            set { _secili = value; Invalidate(); }
        }

        public bool Uzerinde
        {
            get { return _uzerinde; }
            set { if (_uzerinde != value) { _uzerinde = value; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);

            var cizgi = _uzerinde ? Tema.Vurgu : (_secili ? Tema.Cizgi : Tema.CizgiSoft);
            Tema.Dolgu(g, r, 10, _uzerinde ? Tema.Panel2 : (_secili ? Tema.Panel : Color.FromArgb(150, Tema.Panel)));

            using (var yol = Tema.Yuvarlak(new Rectangle(1, 1, Width - 3, Height - 3), 9))
            using (var kalem = new Pen(cizgi, _secili ? 1.3f : 1.2f))
            {
                if (!_secili)
                {
                    kalem.DashStyle = DashStyle.Custom;
                    kalem.DashPattern = new float[] { 5f, 4f };
                }
                g.DrawPath(kalem, yol);
            }

            if (_secili)
            {
                CizSecili(g);
            }
            else
            {
                CizBos(g);
            }
        }

        private void CizBos(Graphics g)
        {
            var daire = new Rectangle((Width - 56) / 2, 32, 56, 56);
            using (var firca = new SolidBrush(Tema.Panel3))
                g.FillEllipse(firca, daire);
            using (var kalem = new Pen(_uzerinde ? Tema.Vurgu : Tema.Cizgi, 1.3f))
                g.DrawEllipse(kalem, daire);
            Simgeler.Ciz(g, IkonTuru.Dosya, new Rectangle(daire.X + 17, daire.Y + 17, 22, 22), _uzerinde ? Tema.Vurgu : Tema.Soluk);

            Tema.Yaz(g, Baslik ?? "Paketi buraya sürükle", Tema.FGovdeKalin,
                Tema.MetinGuclu, new Rectangle(0, 100, Width, 22), Tema.Orta);
            Tema.Yaz(g, Alt ?? "ya da .zip dosyasını seçmek için aşağıdaki düğmeyi kullan",
                Tema.FKucuk, Tema.Soluk, new Rectangle(0, 122, Width, 20), Tema.Orta);
        }

        private void CizSecili(Graphics g)
        {
            var daire = new Rectangle(28, (Height - 56) / 2, 56, 56);
            using (var firca = new SolidBrush(Tema.Panel3))
                g.FillEllipse(firca, daire);
            using (var kalem = new Pen(Tema.Cizgi, 1.2f))
                g.DrawEllipse(kalem, daire);
            Simgeler.Ciz(g, IkonTuru.Dosya, new Rectangle(daire.X + 17, daire.Y + 17, 22, 22), Tema.Vurgu);

            Tema.Yaz(g, UstSatir, Tema.FGovdeKalin, Tema.MetinGuclu,
                new Rectangle(104, 44, Width - 240, 24),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            Tema.Yaz(g, OrtaSatir, Tema.FKucuk, Tema.Metin,
                new Rectangle(104, 70, Width - 180, 20),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);

            Tema.Yaz(g, "MANİFEST HAZIR", Tema.FEtiket, Tema.Yesil,
                new Rectangle(104, 96, Width - 160, 16), Tema.Sol);

            var rozet = new Rectangle(Width - 100, (Height - 26) / 2, 72, 26);
            Tema.Dolgu(g, rozet, 13, Tema.YesilKoyu);
            Tema.Yaz(g, "HAZIR", Tema.FEtiket, Tema.YesilMetin, rozet, Tema.Orta);
        }
    }

    /// <summary>Koyu temaya uygun metin kutusu.</summary>
    public class GirisAlani : Control
    {
        private readonly TextBox _kutu;
        private readonly string _ipucu;
        private bool _odak;

        public GirisAlani(string ipucu)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _ipucu = ipucu;
            Height = 44;

            _kutu = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Tema.Panel3,
                ForeColor = Tema.MetinGuclu,
                Font = new Font("Segoe UI", 10f),
                TabIndex = 0
            };
            _kutu.GotFocus += delegate { _odak = true; Invalidate(); };
            _kutu.LostFocus += delegate { _odak = false; Invalidate(); };
            _kutu.TextChanged += delegate
            {
                Invalidate();
                var h = TextChangedHandler;
                if (h != null) h(this, EventArgs.Empty);
            };
            Controls.Add(_kutu);
            Yerlesim();
        }

        public event EventHandler TextChangedHandler;

        public override string Text
        {
            get { return _kutu.Text; }
            set { _kutu.Text = value ?? string.Empty; }
        }

        public TextBox Kutu { get { return _kutu; } }

        public string Ipucu { get { return _ipucu; } }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Yerlesim(); }

        private void Yerlesim()
        {
            if (_kutu == null) return;
            _kutu.SetBounds(14, (Height - _kutu.PreferredHeight) / 2 + 1, Math.Max(10, Width - 28), _kutu.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);

            Tema.Dolgu(g, r, 8, Tema.Panel3);
            Tema.Cerceve(g, r, 8, _odak ? Tema.Vurgu : Tema.Cizgi, _odak ? 1.4f : 1f);

            if (string.IsNullOrEmpty(_kutu.Text) && !_odak)
            {
                Tema.Yaz(g, _ipucu, _kutu.Font, Tema.CokSoluk,
                    new Rectangle(15, 0, Width - 30, Height),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);
            }
        }
    }

    /// <summary>Adim sonundaki bildirim kutusu.</summary>
    public class Bildirim : Control
    {
        public enum Tip { Bilgi, Basari, Hata, Uyari }

        private Tip _tip = Tip.Bilgi;

        public Bildirim()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 96;
        }

        public Tip Tur
        {
            get { return _tip; }
            set { _tip = value; Invalidate(); }
        }

        public string Baslik { get; set; }
        public string Alt { get; set; }

        public void Ayarla(Tip tip, string baslik, string alt)
        {
            _tip = tip;
            Baslik = baslik;
            Alt = alt;
            Visible = true;
            Invalidate();
        }

        private void Renkler(out Color dolgu, out Color kenar, out Color ikon)
        {
            switch (_tip)
            {
                case Tip.Basari:
                    dolgu = ColorTranslator.FromHtml("#1b2a14");
                    kenar = Tema.YesilKoyu;
                    ikon = Tema.Yesil;
                    break;
                case Tip.Hata:
                    dolgu = ColorTranslator.FromHtml("#2b1613");
                    kenar = ColorTranslator.FromHtml("#6d2a20");
                    ikon = Tema.Tehlike;
                    break;
                case Tip.Uyari:
                    dolgu = ColorTranslator.FromHtml("#2b2410");
                    kenar = ColorTranslator.FromHtml("#6b5a1c");
                    ikon = ColorTranslator.FromHtml("#e8c34a");
                    break;
                default:
                    dolgu = ColorTranslator.FromHtml("#14283a");
                    kenar = Tema.Cizgi;
                    ikon = Tema.Vurgu;
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color dolgu, kenar, ikon;
            Renkler(out dolgu, out kenar, out ikon);

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Tema.Dolgu(g, r, 10, dolgu);
            Tema.Cerceve(g, r, 10, kenar, 1f);
            using (var firca = new SolidBrush(Color.FromArgb(60, ikon)))
                using (var yol = Tema.Yuvarlak(r, 10))
                {
                    g.SetClip(yol);
                    g.FillRectangle(firca, 0, 0, 4, Height);
                    g.ResetClip();
                }

            var daire = new Rectangle(22, (Height - 38) / 2, 38, 38);
            using (var firca = new SolidBrush(Color.FromArgb(30, ikon)))
                g.FillEllipse(firca, daire);
            using (var kalem = new Pen(Color.FromArgb(110, ikon), 1.2f))
                g.DrawEllipse(kalem, daire);

            if (_tip == Tip.Basari)
                Simgeler.Ciz(g, IkonTuru.Onay, new Rectangle(daire.X + 11, daire.Y + 11, 16, 16), ikon);
            else if (_tip == Tip.Hata)
                Simgeler.Ciz(g, IkonTuru.Sil, new Rectangle(daire.X + 11, daire.Y + 11, 16, 16), ikon);
            else
                Tema.Yaz(g, "i", new Font("Segoe UI Semibold", 13f, FontStyle.Bold), ikon, daire, Tema.Orta);

            var metinBaslik = Baslik ?? string.Empty;
            var olcum = TextRenderer.MeasureText(metinBaslik, Tema.FGovdeKalin, Size.Empty, TextFormatFlags.NoPadding);
            Tema.Yaz(g, metinBaslik, Tema.FGovdeKalin, Tema.MetinGuclu,
                new Rectangle(74, 20, Width - 96, 22), Tema.Sol);

            Tema.Yaz(g, Alt, Tema.FKucuk, Tema.Metin,
                new Rectangle(74, 44, Width - 96, Height - 56),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Ilerleme cubugu; hedef degere yumusak gecis yapar.</summary>
    public class IlerlemeCubugu : Control
    {
        private int _deger;
        private double _gorunen;
        private readonly Timer _zaman;

        public IlerlemeCubugu()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 10;
            _zaman = new Timer { Interval = 16 };
            _zaman.Tick += delegate
            {
                var fark = _deger - _gorunen;
                if (Math.Abs(fark) < 0.35)
                {
                    _gorunen = _deger;
                    _zaman.Stop();
                }
                else
                {
                    _gorunen += fark * 0.24;
                }
                Invalidate();
            };
        }

        public int Deger
        {
            get { return _deger; }
            set
            {
                var yeni = Math.Max(0, Math.Min(100, value));
                if (_deger == yeni) return;
                _deger = yeni;
                if (!IsHandleCreated || !Visible)
                {
                    _gorunen = _deger;
                    Invalidate();
                    return;
                }
                if (!_zaman.Enabled) _zaman.Start();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Tema.Dolgu(g, r, Height / 2, Tema.Panel3);
            Tema.Cerceve(g, r, Height / 2, Tema.CizgiSoft, 1f);

            var oran = _gorunen / 100.0;
            var genislik = (int)Math.Round((Width - 2) * oran);
            if (genislik > 3)
            {
                var bitti = _gorunen >= 99.5;
                var d = new Rectangle(1, 1, genislik, Height - 3);
                var ust = bitti ? ColorTranslator.FromHtml("#c3ef3f") : ColorTranslator.FromHtml("#8ed8ff");
                var alt = bitti ? Tema.Yesil : Tema.VurguKoyu;
                Tema.DolguGradyan(g, d, d.Height / 2, ust, alt);

                using (var firca = new SolidBrush(Color.FromArgb(80, Color.White)))
                    g.FillRectangle(firca, Math.Min(genislik - 4, 4), 2, Math.Max(0, genislik - 8), 1);

                // Uctaki yumusak parilti
                using (var firca = new SolidBrush(Color.FromArgb(60, ust)))
                {
                    var uc = new Rectangle(d.Right - 14, d.Y, 14, d.Height);
                    using (var yol = Tema.Yuvarlak(uc, d.Height / 2))
                        g.FillPath(firca, yol);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _zaman.Stop();
                _zaman.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Cercevesiz pencere icin baslik cubugu dugmesi.</summary>
    public class BaslikDugmesi : Control
    {
        public enum Tip { Kucult, Kapat }

        private bool _uzerinde;
        private Tip _tip = Tip.Kucult;

        public BaslikDugmesi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(34, 30);
            Cursor = Cursors.Hand;
        }

        public Tip Tur
        {
            get { return _tip; }
            set { _tip = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_uzerinde)
            {
                var renk = _tip == Tip.Kapat ? ColorTranslator.FromHtml("#c42b1c") : Tema.Panel2;
                Tema.Dolgu(g, new Rectangle(0, 0, Width - 1, Height - 1), 6, renk);
            }

            var renk2 = _uzerinde && _tip == Tip.Kapat ? Color.White : Tema.Soluk;
            using (var kalem = new Pen(renk2, 1.6f))
            {
                kalem.StartCap = LineCap.Round;
                kalem.EndCap = LineCap.Round;
                var cx = Width / 2;
                var cy = Height / 2;
                if (_tip == Tip.Kapat)
                {
                    g.DrawLine(kalem, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(kalem, cx + 5, cy - 5, cx - 5, cy + 5);
                }
                else
                {
                    g.DrawLine(kalem, cx - 5, cy + 3, cx + 5, cy + 3);
                }
            }
        }
    }

    /// <summary>Onay listesi satiri.</summary>
    public class OnaySatiri : Control    {
        public enum Tip { Bilgi, Tamam, Uyari }

        private Tip _tip = Tip.Bilgi;

        public OnaySatiri()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 28;
        }

        public Tip Tur
        {
            get { return _tip; }
            set { _tip = value; Invalidate(); }
        }

        public string Metin { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var renk = _tip == Tip.Tamam ? Tema.Yesil : (_tip == Tip.Uyari ? ColorTranslator.FromHtml("#e8c34a") : Tema.Vurgu);
            var daire = new Rectangle(0, (Height - 18) / 2, 18, 18);

            using (var firca = new SolidBrush(Color.FromArgb(28, renk)))
                g.FillEllipse(firca, daire);
            using (var kalem = new Pen(Color.FromArgb(120, renk), 1.1f))
                g.DrawEllipse(kalem, daire);

            if (_tip == Tip.Tamam)
                Simgeler.Ciz(g, IkonTuru.Onay, new Rectangle(daire.X + 5, daire.Y + 5, 8, 8), renk);
            else if (_tip == Tip.Uyari)
                Tema.Yaz(g, "!", new Font("Segoe UI Semibold", 9f, FontStyle.Bold), renk, daire, Tema.Orta);
            else
                Tema.Yaz(g, "i", Tema.FEtiket, renk, daire, Tema.Orta);

            Tema.Yaz(g, Metin, Tema.FKucuk, Tema.Metin,
                new Rectangle(28, 0, Width - 28, Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis);
        }
    }
}
