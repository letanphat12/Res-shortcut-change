using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("ResShortcut")]
[assembly: AssemblyDescription("Đổi độ phân giải (custom res NVIDIA) bằng phím tắt")]
[assembly: AssemblyProduct("ResShortcut")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]

namespace ResShortcut
{
    internal static class Program
    {
        private const string MutexName = @"Local\ResShortcut.SingleInstance";

        [STAThread]
        private static int Main(string[] args)
        {
            // app.manifest đã khai báo dpiAware; gọi thêm để bản build không kèm manifest cũng hiển thị nét.
            try
            {
                if (Environment.OSVersion.Platform == PlatformID.Win32NT && Environment.OSVersion.Version.Major >= 6)
                    NativeMethods.SetProcessDPIAware();
            }
            catch
            {
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { ShowFatal(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ShowFatal(e.ExceptionObject as Exception);
            };

            SwitchAction? oneShot = null;
            bool startup = false;
            bool showHelp = false;
            foreach (string arg in args)
            {
                switch (arg.Trim().TrimStart('-', '/').ToLowerInvariant())
                {
                    case "toggle": oneShot = SwitchAction.Toggle; break;
                    case "custom": oneShot = SwitchAction.Custom; break;
                    case "normal": oneShot = SwitchAction.Normal; break;
                    case "startup": startup = true; break;
                    case "help":
                    case "h":
                    case "?":
                        showHelp = true;
                        break;
                }
            }

            AppConfig cfg;
            try
            {
                cfg = AppConfig.Load();
            }
            catch (Exception ex)
            {
                if (!showHelp)
                {
                    MessageBox.Show(Strings.ErrLoadConfig(AppConfig.FilePath, ex.Message),
                        "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                cfg = new AppConfig();
            }

            Strings.Current = cfg.Language;

            if (showHelp)
            {
                MessageBox.Show(Strings.HelpText, "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            if (oneShot.HasValue) return RunOnce(cfg, oneShot.Value);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Đã có 1 bản đang chạy -> bảo nó mở cửa sổ Cài đặt.
                    NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, MessageWindow.WM_SHOW_SETTINGS, IntPtr.Zero, IntPtr.Zero);
                    return 0;
                }

                Application.Run(new TrayApp(cfg, startup));
                GC.KeepAlive(mutex);
            }
            return 0;
        }

        private static int RunOnce(AppConfig cfg, SwitchAction action)
        {
            Resolution applied;
            bool toCustom;
            string error = ResSwitcher.Switch(cfg, action, out applied, out toCustom);
            if (error == null) return 0;
            MessageBox.Show(error, "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        private static void ShowFatal(Exception ex)
        {
            try
            {
                MessageBox.Show(Strings.ErrFatal(ex == null ? null : ex.ToString()),
                    "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
            }
        }
    }
}
