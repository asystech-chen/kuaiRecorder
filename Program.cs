using AsysCommon.UI;
using System;
using System.Windows.Forms;

namespace AsysMic
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Loc.Init(AppSettings.Load().Language);
            AsysCommon.FFmpeg.FfmpegDownloader.Translate = Loc.T;
            DpiHelper.Enable();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                ShowFatal(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception error = e.ExceptionObject as Exception;
                ShowFatal(error ?? new Exception(Loc.T("未知错误")));
            };
            Application.Run(new MainForm());
        }

        private static void ShowFatal(Exception error)
        {
            MessageBox.Show(Loc.T("程序出现异常：\r\n") + error.Message, "ASYSmic",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
