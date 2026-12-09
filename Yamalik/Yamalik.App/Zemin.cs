using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Yamalik.App
{
    /// <summary>Yumusak gecisli arka plan zemini.</summary>
    public class Zemin : Panel
    {
        private Color _ust = Tema.Arka;
        private Color _alt = Tema.Arka;
        private bool _isik;

        public Zemin()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            DoubleBuffered = true;
        }

        public Color Ust
        {
            get { return _ust; }
            set { _ust = value; Invalidate(); }
        }

        public Color Alt
        {
            get { return _alt; }
            set { _alt = value; Invalidate(); }
        }

        public bool Isik
        {
            get { return _isik; }
            set { _isik = value; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            var g = e.Graphics;
            if (_ust == _alt)
            {
                using (var firca = new SolidBrush(_ust))
                    g.FillRectangle(firca, ClientRectangle);
            }
            else
            {
                using (var firca = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), _ust, _alt, 90f))
                    g.FillRectangle(firca, ClientRectangle);
            }

            if (_isik)
            {
                var yukseklik = Math.Min(Height, 360);
                using (var firca = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, yukseklik),
                    Color.FromArgb(30, Tema.Vurgu),
                    Color.FromArgb(0, Tema.Vurgu),
                    90f))
                {
                    g.FillRectangle(firca, 0, 0, Width, yukseklik);
                }
            }
        }
    }
}
