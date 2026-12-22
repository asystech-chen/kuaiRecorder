using AsysCommon.UI;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AsysMic
{
    /// <summary>白色圆角卡片背景。</summary>
    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            BackColor = Theme.FormBack;
            DoubleBuffered = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.FormBack);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Max(1f, DeviceDpi / 96f);
            using (GraphicsPath path = Theme.RoundRect(
                       new RectangleF(0.5f * scale, 0.5f * scale,
                           Width - 1f * scale, Height - 1f * scale), 12f * scale))
            {
                using (SolidBrush b = new SolidBrush(Theme.PanelBack))
                {
                    g.FillPath(b, path);
                }
                using (Pen p = new Pen(Theme.DividerColor, Math.Max(1f, scale)))
                {
                    g.DrawPath(p, path);
                }
            }
        }
    }
}
