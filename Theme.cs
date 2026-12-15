using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KuaiRecorder
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(0xF5, 0xF6, 0xF8);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(0xE4, 0xE7, 0xEC);
        public static readonly Color Text = Color.FromArgb(0x1F, 0x23, 0x29);
        public static readonly Color TextSecondary = Color.FromArgb(0x6B, 0x72, 0x80);
        public static readonly Color TextDisabled = Color.FromArgb(0xB4, 0xBA, 0xC3);
        public static readonly Color Accent = Color.FromArgb(0xE5, 0x48, 0x4D);
        public static readonly Color AccentHover = Color.FromArgb(0xCF, 0x3C, 0x41);
        public static readonly Color AccentPressed = Color.FromArgb(0xB9, 0x34, 0x39);
        public static readonly Color Playback = Color.FromArgb(0x3B, 0x6E, 0xF6);
        public static readonly Color Hover = Color.FromArgb(0xEC, 0xEE, 0xF2);
        public static readonly Color Pressed = Color.FromArgb(0xE1, 0xE4, 0xEA);
        public static readonly Color DisabledBg = Color.FromArgb(0xF0, 0xF1, 0xF3);
        public static readonly Color Track = Color.FromArgb(0xD9, 0xDD, 0xE3);
        public static readonly Color WaveIdle = Color.FromArgb(0xD3, 0xD8, 0xDF);
        public static readonly Color WaveActive = Accent;
        public static readonly Color SoftLine = Color.FromArgb(0xEE, 0xF0, 0xF3);

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Max(0f, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f));
            if (r <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    internal enum IconKind
    {
        Record,
        Stop,
        Pause,
        Play,
        Rerecord,
        Settings,
        Folder
    }

    internal enum ButtonStyle
    {
        Primary,
        Secondary
    }

    /// <summary>内嵌矢量图标：全部用 GDI+ 直接画，不依赖图片资源和图标字体。</summary>
    internal static class IconPainter
    {
        public static void Draw(Graphics g, RectangleF bounds, IconKind kind, Color color)
        {
            float s = Math.Min(bounds.Width, bounds.Height);
            RectangleF r = new RectangleF(
                bounds.X + (bounds.Width - s) / 2f,
                bounds.Y + (bounds.Height - s) / 2f,
                s, s);

            using (SolidBrush brush = new SolidBrush(color))
            using (Pen pen = new Pen(color, Math.Max(1.4f, s * 0.10f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (kind)
                {
                    case IconKind.Record:
                        using (GraphicsPath p = Theme.RoundRect(Inset(r, 0.18f), s * 0.5f))
                        {
                            g.FillPath(brush, p);
                        }
                        break;

                    case IconKind.Stop:
                        using (GraphicsPath p = Theme.RoundRect(Inset(r, 0.21f), s * 0.12f))
                        {
                            g.FillPath(brush, p);
                        }
                        break;

                    case IconKind.Pause:
                        using (GraphicsPath p1 = Theme.RoundRect(
                                   new RectangleF(r.X + s * 0.27f, r.Y + s * 0.20f, s * 0.16f, s * 0.60f), s * 0.06f))
                        using (GraphicsPath p2 = Theme.RoundRect(
                                   new RectangleF(r.X + s * 0.57f, r.Y + s * 0.20f, s * 0.16f, s * 0.60f), s * 0.06f))
                        {
                            g.FillPath(brush, p1);
                            g.FillPath(brush, p2);
                        }
                        break;

                    case IconKind.Play:
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(r.X + s * 0.31f, r.Y + s * 0.18f),
                            new PointF(r.X + s * 0.80f, r.Y + s * 0.50f),
                            new PointF(r.X + s * 0.31f, r.Y + s * 0.82f)
                        });
                        break;

                    case IconKind.Rerecord:
                        RectangleF arc = Inset(r, 0.19f);
                        g.DrawArc(pen, arc, 60f, 280f);
                        double endAngle = 340.0 * Math.PI / 180.0;
                        float cx = arc.X + arc.Width / 2f;
                        float cy = arc.Y + arc.Height / 2f;
                        float ex = cx + arc.Width / 2f * (float)Math.Cos(endAngle);
                        float ey = cy + arc.Height / 2f * (float)Math.Sin(endAngle);
                        float tx = -(float)Math.Sin(endAngle);
                        float ty = (float)Math.Cos(endAngle);
                        float px = -ty;
                        float py = tx;
                        float tipX = ex + tx * s * 0.17f;
                        float tipY = ey + ty * s * 0.17f;
                        float baseX = ex - tx * s * 0.02f;
                        float baseY = ey - ty * s * 0.02f;
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(tipX, tipY),
                            new PointF(baseX + px * s * 0.13f, baseY + py * s * 0.13f),
                            new PointF(baseX - px * s * 0.13f, baseY - py * s * 0.13f)
                        });
                        break;

                    case IconKind.Folder:
                        float fx = r.X + s * 0.14f;
                        float fy = r.Y + s * 0.22f;
                        float fw = s * 0.72f;
                        float fh = s * 0.56f;
                        using (GraphicsPath folder = new GraphicsPath())
                        {
                            folder.AddLines(new[]
                            {
                                new PointF(fx, fy + s * 0.10f),
                                new PointF(fx + s * 0.04f, fy),
                                new PointF(fx + fw * 0.40f, fy),
                                new PointF(fx + fw * 0.40f + s * 0.06f, fy + s * 0.10f),
                                new PointF(fx + fw, fy + s * 0.10f),
                                new PointF(fx + fw, fy + fh),
                                new PointF(fx, fy + fh)
                            });
                            folder.CloseFigure();
                            g.FillPath(brush, folder);
                        }
                        break;

                    case IconKind.Settings:
                        float gx = r.X + s * 0.5f;
                        float gy = r.Y + s * 0.5f;
                        for (int i = 0; i < 8; i++)
                        {
                            GraphicsState state = g.Save();
                            g.TranslateTransform(gx, gy);
                            g.RotateTransform(i * 45f);
                            using (GraphicsPath tooth = Theme.RoundRect(
                                       new RectangleF(-s * 0.075f, -s * 0.43f, s * 0.15f, s * 0.20f),
                                       s * 0.04f))
                            {
                                g.FillPath(brush, tooth);
                            }
                            g.Restore(state);
                        }
                        using (Pen ring = new Pen(color, s * 0.14f))
                        {
                            ring.LineJoin = LineJoin.Round;
                            g.DrawEllipse(ring, gx - s * 0.27f, gy - s * 0.27f, s * 0.54f, s * 0.54f);
                        }
                        break;
                }
            }
        }

        private static RectangleF Inset(RectangleF r, float f)
        {
            return new RectangleF(
                r.X + r.Width * f,
                r.Y + r.Height * f,
                r.Width * (1f - 2f * f),
                r.Height * (1f - 2f * f));
        }
    }
}
