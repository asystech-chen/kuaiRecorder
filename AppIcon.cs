using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace KuaiRecorder
{
    /// <summary>从程序集内嵌资源加载应用图标（窗口标题栏/任务栏用）。</summary>
    internal static class AppIcon
    {
        private static Icon _icon;
        private static MemoryStream _stream;

        public static Icon Get()
        {
            if (_icon == null)
            {
                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    using (Stream s = asm.GetManifestResourceStream("KuaiRecorder.app.ico"))
                    {
                        if (s != null)
                        {
                            MemoryStream buffer = new MemoryStream();
                            s.CopyTo(buffer);
                            buffer.Position = 0;
                            _stream = buffer;
                            _icon = new Icon(buffer);
                        }
                    }
                }
                catch
                {
                    _icon = null;
                }
            }
            return _icon;
        }
    }
}
