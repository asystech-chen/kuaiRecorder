using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KuaiRecorder
{
    /// <summary>
    /// 轻量电平条（外观接近系统 ProgressBar）。
    /// Windows 原生 ProgressBar 置灰后仍会显示主题色填充，无法满足"关闭录制时变灰但继续显示电平"，
    /// 所以这里用最小自绘：正常为 Windows 进度条绿，变灰时为灰色填充。
    /// </summary>
    internal sealed class MeterBar : Control
    {
        private int _value; // 0..600（映射 -60..0 dB）
        private bool _dimmed;

        public MeterBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            BackColor = SystemColors.Window;
            DoubleBuffered = true;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < 0)
                {
                    v = 0;
                }
                else if (v > 600)
                {
                    v = 600;
                }
                if (_value != v)
                {
                    _value = v;
                    Invalidate();
                }
            }
        }

        /// <summary>true 时填充为灰色（该音源未开启录制），但 Value 继续反映实时电平。</summary>
        public bool Dimmed
        {
            get { return _dimmed; }
            set
            {
                if (_dimmed != value)
                {
                    _dimmed = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(BackColor);

            float scale = Math.Max(1f, DeviceDpi / 96f);
            RectangleF track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (SolidBrush bg = new SolidBrush(SystemColors.ControlLight))
            {
                g.FillRectangle(bg, track);
            }
            using (Pen border = new Pen(SystemColors.ControlDark, Math.Max(1f, scale)))
            {
                g.DrawRectangle(border, track.X, track.Y, track.Width, track.Height);
            }

            float pad = 1.5f * scale;
            float usable = Math.Max(1f, Width - pad * 2f);
            float fillWidth = usable * (_value / 600f);
            if (fillWidth > 0.5f)
            {
                Color fillColor = _dimmed
                    ? SystemColors.ControlDark
                    : Color.FromArgb(0x06, 0xB0, 0x25); // Windows 进度条绿
                using (SolidBrush fill = new SolidBrush(fillColor))
                {
                    g.FillRectangle(fill, pad, pad, fillWidth, Math.Max(1f, Height - pad * 2f));
                }
            }
        }
    }
}
