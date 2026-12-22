using AsysCommon.UI;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AsysMic
{
    /// <summary>可拖动的播放进度条。Value 为 0..1 的比例。</summary>
    internal sealed class SeekBar : Control
    {
        private double _value;
        private double _dragValue;
        private bool _dragging;

        public SeekBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = false;
            Height = 20;
        }

        /// <summary>拖动结束后触发（Value 已是最终比例）。</summary>
        public event EventHandler SeekRequested;

        /// <summary>是否接受鼠标操作（例如没有录音时为 false）。</summary>
        public bool Interactable { get; set; }

        public bool IsDragging
        {
            get { return _dragging; }
        }

        public double Value
        {
            get { return _dragging ? _dragValue : _value; }
            set
            {
                if (_dragging)
                {
                    return;
                }
                double v = value;
                if (v < 0.0)
                {
                    v = 0.0;
                }
                else if (v > 1.0)
                {
                    v = 1.0;
                }
                if (Math.Abs(v - _value) > 0.0005)
                {
                    _value = v;
                    Invalidate();
                }
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled && Interactable ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || !Interactable || e.Button != MouseButtons.Left)
            {
                return;
            }
            _dragging = true;
            Capture = true;
            UpdateDrag(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                UpdateDrag(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_dragging)
            {
                return;
            }
            UpdateDrag(e.X);
            _dragging = false;
            _value = _dragValue;
            Capture = false;
            Invalidate();
            EventHandler handler = SeekRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void UpdateDrag(int x)
        {
            float scale = Math.Max(1f, DeviceDpi / 96f);
            float pad = 7f * scale;
            float usable = Math.Max(1f, Width - pad * 2f);
            double v = (x - pad) / usable;
            if (v < 0.0)
            {
                v = 0.0;
            }
            else if (v > 1.0)
            {
                v = 1.0;
            }
            _dragValue = v;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float scale = Math.Max(1f, DeviceDpi / 96f);
            float pad = 7f * scale;
            float trackH = 4f * scale;
            float y = Height / 2f - trackH / 2f;
            float usable = Math.Max(1f, Width - pad * 2f);
            double v = Value;
            bool active = Enabled && Interactable;

            Color track = active ? Theme.DividerColor : Color.FromArgb(0xEA, 0xEC, 0xF0);
            Color fill = active ? Theme.AccentBlue : Theme.MutedText;

            using (GraphicsPath bgPath = Theme.RoundRect(
                       new RectangleF(pad, y, usable, trackH), trackH / 2f))
            using (SolidBrush b = new SolidBrush(track))
            {
                g.FillPath(b, bgPath);
            }

            float fillW = (float)(usable * v);
            if (fillW > 0.5f)
            {
                using (GraphicsPath fillPath = Theme.RoundRect(
                           new RectangleF(pad, y, fillW, trackH), trackH / 2f))
                using (SolidBrush b = new SolidBrush(fill))
                {
                    g.FillPath(b, fillPath);
                }
            }

            if (active)
            {
                float thumbR = 6f * scale;
                float tx = pad + usable * (float)v;
                using (SolidBrush b = new SolidBrush(Theme.AccentBlue))
                {
                    g.FillEllipse(b, tx - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);
                }
            }
        }
    }
}
