using AsysCommon.UI;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace AsysMic
{
    /// <summary>
    /// 原生 WinForms 按钮 + 运行时绘制的图标（无文字）。
    /// 按钮外观交给系统主题，图标用 GDI+ 画到 Bitmap 后作为 Button.Image。
    /// </summary>
    internal sealed class IconButton : Button
    {
        private IconKind _kind = IconKind.Settings;
        private int _iconSize = 24;
        private Color _iconColor = Theme.TextColor;
        private Color _disabledColor = Theme.MutedText;

        public IconButton()
        {
            UseVisualStyleBackColor = true;
            Text = "";
            ImageAlign = ContentAlignment.MiddleCenter;
            TabStop = true;
        }

        public IconKind Kind
        {
            get { return _kind; }
            set
            {
                if (_kind != value)
                {
                    _kind = value;
                    ApplyIcon();
                }
            }
        }

        public int IconSize
        {
            get { return _iconSize; }
            set
            {
                int size = Math.Max(8, value);
                if (_iconSize != size)
                {
                    _iconSize = size;
                    ApplyIcon();
                }
            }
        }

        public Color IconColor
        {
            get { return _iconColor; }
            set
            {
                if (_iconColor != value)
                {
                    _iconColor = value;
                    ApplyIcon();
                }
            }
        }

        public Color DisabledColor
        {
            get { return _disabledColor; }
            set
            {
                if (_disabledColor != value)
                {
                    _disabledColor = value;
                    ApplyIcon();
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyIcon();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyIcon();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ApplyIcon();
        }

        private void ApplyIcon()
        {
            float scale = DeviceDpi > 0 ? DeviceDpi / 96f : 1f;
            if (scale < 1f)
            {
                scale = 1f;
            }
            int px = Math.Max(8, (int)Math.Round(_iconSize * scale));
            Bitmap bitmap = new Bitmap(px, px, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                IconPainter.Draw(g, new RectangleF(0f, 0f, px, px), _kind,
                    Enabled ? _iconColor : _disabledColor);
            }
            Image old = Image;
            Image = bitmap;
            if (old != null)
            {
                old.Dispose();
            }
        }
    }
}
