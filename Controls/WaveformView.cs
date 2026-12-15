using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KuaiRecorder
{
    /// <summary>实时电平波形（从右向左滚动），放在原生 Panel 里使用。</summary>
    internal sealed class WaveformView : Control
    {
        private const int MaxBars = 96;
        private readonly List<float> _levels = new List<float>();
        private Color _barColor = SystemColors.ControlDark;

        public WaveformView()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            BackColor = SystemColors.Window;
            DoubleBuffered = true;
        }

        public void SetBarColor(Color color)
        {
            if (_barColor != color)
            {
                _barColor = color;
                Invalidate();
            }
        }

        public void Clear()
        {
            _levels.Clear();
            Invalidate();
        }

        public void PushLevel(float level)
        {
            if (level < 0f)
            {
                level = 0f;
            }
            else if (level > 1f)
            {
                level = 1f;
            }
            _levels.Add(level);
            if (_levels.Count > MaxBars)
            {
                _levels.RemoveRange(0, _levels.Count - MaxBars);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float scale = Math.Max(1f, DeviceDpi / 96f);
            float padX = 10f * scale;
            float padY = 8f * scale;
            float innerW = Math.Max(1f, Width - padX * 2f);
            float innerH = Math.Max(1f, Height - padY * 2f);
            float midY = Height / 2f;
            float slot = innerW / MaxBars;
            float barW = Math.Max(1.6f * scale, slot * 0.55f);

            using (Pen center = new Pen(SystemColors.ControlLight, Math.Max(1f, scale * 0.8f)))
            {
                g.DrawLine(center, padX, midY, Width - padX, midY);
            }

            using (SolidBrush brush = new SolidBrush(_barColor))
            {
                int offset = MaxBars - _levels.Count;
                if (offset < 0)
                {
                    offset = 0;
                }
                for (int i = 0; i < _levels.Count; i++)
                {
                    float level = _levels[i];
                    float risen = (float)Math.Sqrt(level);
                    float h = Math.Max(2.5f * scale, risen * innerH * 0.94f);
                    float x = padX + (offset + i) * slot + (slot - barW) / 2f;
                    float top = midY - h / 2f;
                    using (GraphicsPath bar = Theme.RoundRect(
                               new RectangleF(x, top, barW, h), barW / 2f))
                    {
                        g.FillPath(brush, bar);
                    }
                }
            }
        }
    }
}
