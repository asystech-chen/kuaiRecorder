using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KuaiRecorder
{
    /// <summary>
    /// 在创建任何窗口之前启用 system DPI awareness。
    /// 与 OfficeGO 的 DpiHelper 保持一致的做法。
    /// </summary>
    internal static class DpiHelper
    {
        private const int LogPixelsX = 88;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int index);

        /// <summary>当前系统 DPI（来自 GDI LOGPIXELSX）。</summary>
        public static int GetSystemDpi()
        {
            try
            {
                IntPtr dc = GetDC(IntPtr.Zero);
                if (dc != IntPtr.Zero)
                {
                    int dpi = GetDeviceCaps(dc, LogPixelsX);
                    ReleaseDC(IntPtr.Zero, dc);
                    if (dpi >= 96)
                    {
                        return dpi;
                    }
                }
            }
            catch
            {
                // 回退到 96。
            }
            return 96;
        }

        public static void Enable()
        {
            // .NET Framework WinForms 下最稳妥的是 system DPI awareness。
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // 忽略；程序将以 DPI unaware 运行。
            }
        }

        /// <summary>
        /// 某些环境（例如 Wine）下 WinForms 没有自动缩放固定尺寸窗口时的兜底。
        /// 若窗口已经达到目标尺寸（按 DPI 缩放过）则跳过。
        /// </summary>
        public static void ScaleFormIfNeeded(Form form, Size designSize)
        {
            if (form == null)
            {
                return;
            }

            float scale = GetSystemDpi() / 96f;
            if (scale <= 1.01f ||
                form.ClientSize.Width >= designSize.Width * scale * 0.9f)
            {
                return;
            }

            form.SuspendLayout();
            try
            {
                form.Scale(new SizeF(scale, scale));
                form.ClientSize = new Size(
                    (int)Math.Round(designSize.Width * scale),
                    (int)Math.Round(designSize.Height * scale));
            }
            finally
            {
                form.ResumeLayout(true);
            }
        }
    }
}
