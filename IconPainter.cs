using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using AsysCommon.UI;

namespace AsysMic
{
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
