using AsysCommon.UI;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AsysMic
{
    /// <summary>水平音量条：按 dBFS 显示（-60..0），绿/黄/红三段。</summary>
    internal sealed class LevelMeter : Control
    {
        private double _db = -60.0;

        public LevelMeter()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            BackColor = Theme.InputBack;
            DoubleBuffered = true;
        }

        /// <summary>当前响度（dBFS，-60..0）。</summary>
        public double Db
        {
            get { return _db; }
            set
            {
                double v = value;
                if (v < -60.0)
                {
                    v = -60.0;
                }
                else if (v > 0.0)
                {
                    v = 0.0;
                }
                if (Math.Abs(v - _db) >= 0.2)
                {
                    _db = v;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float scale = Math.Max(1f, DeviceDpi / 96f);
            RectangleF track = new RectangleF(0.5f * scale, 2f * scale,
                Width - 1f * scale, Height - 4f * scale);
            if (track.Height < 4f)
            {
                track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            }
            float radius = track.Height / 2f;
            using (GraphicsPath trackPath = Theme.RoundRect(track, radius))
            {
                using (SolidBrush bg = new SolidBrush(Theme.DividerColor))
                {
                    g.FillPath(bg, trackPath);
                }

                double fraction = (_db + 60.0) / 60.0;
                if (fraction < 0.0)
                {
                    fraction = 0.0;
                }
                else if (fraction > 1.0)
                {
                    fraction = 1.0;
                }
                if (fraction <= 0.001)
                {
                    return;
                }

                // -60..0 dB 映射：0.80 处约 -12 dB（黄），0.95 处约 -3 dB（红）。
                const float yellowStart = 0.80f;
                const float redStart = 0.95f;
                float f = (float)fraction;

                GraphicsState state = g.Save();
                g.SetClip(trackPath);
                try
                {
                    float greenWidth = Math.Min(f, yellowStart) * track.Width;
                    if (greenWidth > 0f)
                    {
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(0x2E, 0xA0, 0x43)))
                        {
                            g.FillRectangle(b, track.X, track.Y, greenWidth, track.Height);
                        }
                    }
                    if (f > yellowStart)
                    {
                        float yEnd = Math.Min(f, redStart);
                        float x = track.X + yellowStart * track.Width;
                        float w = (yEnd - yellowStart) * track.Width;
                        if (w > 0f)
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(0xE0, 0xA1, 0x00)))
                            {
                                g.FillRectangle(b, x, track.Y, w, track.Height);
                            }
                        }
                    }
                    if (f > redStart)
                    {
                        float x = track.X + redStart * track.Width;
                        float w = (f - redStart) * track.Width;
                        if (w > 0f)
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(0xE5, 0x48, 0x4D)))
                            {
                                g.FillRectangle(b, x, track.Y, w, track.Height);
                            }
                        }
                    }
                }
                finally
                {
                    g.Restore(state);
                }
            }
        }
    }
}
