using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Yamalik.App
{
    /// <summary>Yamalik sitesinin paleti ve cizim yardimcilari.</summary>
    public static class Tema
    {
        public static readonly Color Arka = ColorTranslator.FromHtml("#1b2838");
        public static readonly Color ArkaUst = ColorTranslator.FromHtml("#22364d");
        public static readonly Color Derin = ColorTranslator.FromHtml("#171a21");
        public static readonly Color CokDerin = ColorTranslator.FromHtml("#0e141b");
        public static readonly Color Panel = ColorTranslator.FromHtml("#16202d");
        public static readonly Color Panel2 = ColorTranslator.FromHtml("#1f2d3d");
        public static readonly Color Panel3 = ColorTranslator.FromHtml("#12202e");
        public static readonly Color Panel4 = ColorTranslator.FromHtml("#233c52");
        public static readonly Color Cizgi = ColorTranslator.FromHtml("#2a475e");
        public static readonly Color CizgiSoft = ColorTranslator.FromHtml("#223648");
        public static readonly Color Metin = ColorTranslator.FromHtml("#c7d5e0");
        public static readonly Color MetinGuclu = Color.White;
        public static readonly Color Soluk = ColorTranslator.FromHtml("#8f98a0");
        public static readonly Color CokSoluk = ColorTranslator.FromHtml("#5b6b78");
        public static readonly Color Vurgu = ColorTranslator.FromHtml("#66c0f4");
        public static readonly Color VurguKoyu = ColorTranslator.FromHtml("#2a6d96");
        public static readonly Color Yesil = ColorTranslator.FromHtml("#a4d007");
        public static readonly Color YesilKoyu = ColorTranslator.FromHtml("#4c6b22");
        public static readonly Color YesilMetin = ColorTranslator.FromHtml("#e6f3c9");
        public static readonly Color Tehlike = ColorTranslator.FromHtml("#d94126");
        public static readonly Color TehlikeAcik = ColorTranslator.FromHtml("#f3a496");

        public static readonly Font FMarka = new Font("Segoe UI Semibold", 16f, FontStyle.Bold);
        public static readonly Font FBaslik = new Font("Segoe UI Semibold", 17.5f, FontStyle.Bold);
        public static readonly Font FGovde = new Font("Segoe UI", 9.75f, FontStyle.Regular);
        public static readonly Font FGovdeKalin = new Font("Segoe UI Semibold", 9.75f, FontStyle.Bold);
        public static readonly Font FKucuk = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font FEtiket = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold);
        public static readonly Font FButon = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold);
        public static readonly Font FMono = new Font("Consolas", 8.25f, FontStyle.Regular);
        public static readonly Font FBuyuk = new Font("Segoe UI Semibold", 22f, FontStyle.Bold);
        public static readonly Font FAdim = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        public static readonly Font FSayi = new Font("Segoe UI Semibold", 13.5f, FontStyle.Bold);
        public static readonly Font FMarkaHarfi = new Font("Segoe UI Semibold", 15f, FontStyle.Bold);

        public static Color Karistir(Color a, Color b, double oran)
        {
            if (oran < 0) oran = 0;
            if (oran > 1) oran = 1;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * oran),
                (int)(a.G + (b.G - a.G) * oran),
                (int)(a.B + (b.B - a.B) * oran));
        }

        public static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
        {
            var yol = new GraphicsPath();
            if (yaricap <= 0 || r.Width <= 0 || r.Height <= 0)
            {
                yol.AddRectangle(r);
                return yol;
            }
            var d = yaricap * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        public static void Dolgu(Graphics g, Rectangle r, int yaricap, Color renk)
        {
            using (var yol = Yuvarlak(r, yaricap))
            using (var firca = new SolidBrush(renk))
                g.FillPath(firca, yol);
        }

        /// <summary>Dikey gecisli dolgu: yuzeylere derinlik verir.</summary>
        public static void DolguGradyan(Graphics g, Rectangle r, int yaricap, Color ust, Color alt)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var yol = Yuvarlak(r, yaricap))
            using (var firca = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, r.Width), Math.Max(1, r.Height)), ust, alt, 90f))
            {
                g.FillPath(firca, yol);
            }
        }

        /// <summary>Kartin ust kenarina ince bir isik cizgisi ekler.</summary>
        public static void UstIsik(Graphics g, Rectangle r, int yaricap, int alfa)
        {
            if (r.Width <= yaricap * 2 + 4) return;
            var ust = new Rectangle(r.X + yaricap, r.Y + 1, r.Width - yaricap * 2, 2);
            using (var firca = new LinearGradientBrush(
                new Rectangle(ust.X, ust.Y, Math.Max(1, ust.Width), ust.Height),
                Color.FromArgb(0, Color.White),
                Color.FromArgb(alfa, Color.White),
                0f))
            {
                var renkler = new ColorBlend(3);
                renkler.Colors = new[]
                {
                    Color.FromArgb(0, Color.White),
                    Color.FromArgb(alfa, Color.White),
                    Color.FromArgb(0, Color.White)
                };
                renkler.Positions = new[] { 0f, 0.5f, 1f };
                firca.InterpolationColors = renkler;
                g.FillRectangle(firca, ust);
            }
        }

        public static void Cerceve(Graphics g, Rectangle r, int yaricap, Color renk, float kalinlik)
        {
            using (var yol = Yuvarlak(r, yaricap))
            using (var kalem = new Pen(renk, kalinlik))
            {
                kalem.Alignment = PenAlignment.Inset;
                g.DrawPath(kalem, yol);
            }
        }

        public static void Yaz(Graphics g, string metin, Font font, Color renk, Rectangle alan,
                               TextFormatFlags bayraklar)
        {
            TextRenderer.DrawText(g, metin ?? string.Empty, font, alan, renk,
                bayraklar | TextFormatFlags.NoPadding);
        }

        public static TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        public static TextFormatFlags Sag = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        public static TextFormatFlags Orta = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
    }

    public enum IkonTuru
    {
        Yok, Ileri, Geri, Dosya, Klasor, Oynat, Onay, Sil, Ara, Disa, Asagi, Kalkan, Yildiz
    }

    public static class Simgeler
    {
        public static void Ciz(Graphics g, IkonTuru tur, Rectangle r, Color renk)
        {
            if (tur == IkonTuru.Yok) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var kalem = new Pen(renk, 1.7f))
            {
                kalem.StartCap = LineCap.Round;
                kalem.EndCap = LineCap.Round;
                kalem.LineJoin = LineJoin.Round;

                var ortaX = r.X + r.Width / 2;
                var ortaY = r.Y + r.Height / 2;

                switch (tur)
                {
                    case IkonTuru.Ileri:
                        g.DrawLines(kalem, new[]
                        {
                            new Point(r.X + r.Width / 3, r.Y + r.Height / 4),
                            new Point(r.X + r.Width * 2 / 3, ortaY),
                            new Point(r.X + r.Width / 3, r.Bottom - r.Height / 4)
                        });
                        break;

                    case IkonTuru.Geri:
                        g.DrawLines(kalem, new[]
                        {
                            new Point(r.X + r.Width * 2 / 3, r.Y + r.Height / 4),
                            new Point(r.X + r.Width / 3, ortaY),
                            new Point(r.X + r.Width * 2 / 3, r.Bottom - r.Height / 4)
                        });
                        break;

                    case IkonTuru.Dosya:
                        {
                            var govde = new Rectangle(r.X + 3, r.Y + 2, r.Width - 6, r.Height - 4);
                            using (var yol = new GraphicsPath())
                            {
                                yol.AddLines(new[]
                                {
                                    new Point(govde.X, govde.Y),
                                    new Point(govde.Right - 5, govde.Y),
                                    new Point(govde.Right, govde.Y + 5),
                                    new Point(govde.Right, govde.Bottom),
                                    new Point(govde.X, govde.Bottom)
                                });
                                yol.CloseFigure();
                                g.DrawPath(kalem, yol);
                            }
                            g.DrawLines(kalem, new[]
                            {
                                new Point(govde.Right - 5, govde.Y),
                                new Point(govde.Right - 5, govde.Y + 5),
                                new Point(govde.Right, govde.Y + 5)
                            });
                        }
                        break;

                    case IkonTuru.Klasor:
                        {
                            var yol = new GraphicsPath();
                            var x = r.X + 2;
                            var y = r.Y + 5;
                            var w = r.Width - 4;
                            var h = r.Height - 8;
                            yol.AddLines(new[]
                            {
                                new Point(x, y + 3),
                                new Point(x + w / 3, y + 3),
                                new Point(x + w / 3 + 3, y),
                                new Point(x + w * 2 / 3, y),
                                new Point(x + w, y + 3),
                                new Point(x + w, y + h),
                                new Point(x, y + h)
                            });
                            yol.CloseFigure();
                            g.DrawPath(kalem, yol);
                        }
                        break;

                    case IkonTuru.Oynat:
                        using (var firca = new SolidBrush(renk))
                        {
                            g.FillPolygon(firca, new[]
                            {
                                new Point(r.X + r.Width / 4, r.Y + 2),
                                new Point(r.Right - 2, ortaY),
                                new Point(r.X + r.Width / 4, r.Bottom - 2)
                            });
                        }
                        break;

                    case IkonTuru.Onay:
                        g.DrawLines(kalem, new[]
                        {
                            new Point(r.X + 2, r.Y + r.Height / 2),
                            new Point(r.X + r.Width * 2 / 5, r.Bottom - 3),
                            new Point(r.Right - 1, r.Y + 3)
                        });
                        break;

                    case IkonTuru.Sil:
                        g.DrawLine(kalem, r.X + 3, r.Y + 3, r.Right - 3, r.Bottom - 3);
                        g.DrawLine(kalem, r.Right - 3, r.Y + 3, r.X + 3, r.Bottom - 3);
                        break;

                    case IkonTuru.Ara:
                        {
                            var d = r.Width - 7;
                            g.DrawEllipse(kalem, r.X + 2, r.Y + 2, d, d);
                            g.DrawLine(kalem, r.X + 2 + d - 1, r.Y + 2 + d - 1, r.Right - 1, r.Bottom - 1);
                        }
                        break;

                    case IkonTuru.Disa:
                        g.DrawRectangle(kalem, r.X + 2, r.Y + 6, 8, 8);
                        g.DrawLine(kalem, r.X + 6, r.Y + 4, r.Right - 2, r.Y + 4);
                        g.DrawLine(kalem, r.Right - 2, r.Y + 4, r.Right - 2, r.Y + 10);
                        break;

                    case IkonTuru.Asagi:
                        g.DrawLines(kalem, new[]
                        {
                            new Point(r.X + r.Width / 4, r.Y + r.Height / 3),
                            new Point(ortaX, r.Bottom - r.Height / 3),
                            new Point(r.X + r.Width * 3 / 4, r.Y + r.Height / 3)
                        });
                        break;

                    case IkonTuru.Kalkan:
                        {
                            var yol = new GraphicsPath();
                            yol.AddLines(new[]
                            {
                                new Point(ortaX, r.Y + 1),
                                new Point(r.Right - 2, r.Y + 4),
                                new Point(r.Right - 2, ortaY + 2),
                                new Point(ortaX, r.Bottom - 1),
                                new Point(r.X + 2, ortaY + 2),
                                new Point(r.X + 2, r.Y + 4)
                            });
                            yol.CloseFigure();
                            g.DrawPath(kalem, yol);
                        }
                        break;

                    case IkonTuru.Yildiz:
                        {
                            var pts = new Point[10];
                            var dis = r.Width / 2.0;
                            var ic = dis * 0.45;
                            for (var i = 0; i < 10; i++)
                            {
                                var aci = -Math.PI / 2 + i * Math.PI / 5;
                                var yari = i % 2 == 0 ? dis : ic;
                                pts[i] = new Point(
                                    (int)(ortaX + yari * Math.Cos(aci)),
                                    (int)(ortaY + yari * Math.Sin(aci)));
                            }
                            g.DrawPolygon(kalem, pts);
                        }
                        break;
                }
            }
        }
    }
}
