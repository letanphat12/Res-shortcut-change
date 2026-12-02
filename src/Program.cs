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

        private const string HelpText =
            "ResShortcut – đổi độ phân giải bằng phím tắt\n\n" +
            "Chạy không tham số: chạy nền ở khay hệ thống (phím tắt toàn cục).\n\n" +
            "Tham số dòng lệnh (dùng cấu hình đã lưu, chạy xong thoát ngay):\n" +
            "  --toggle   chuyển qua lại res bình thường <-> res tùy chọn\n" +
            "  --custom   chuyển sang res tùy chọn\n" +
            "  --normal   về res bình thường\n" +
            "  --startup  chạy nền, không hiện thông báo chào (dùng khi khởi động cùng Windows)\n";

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
                        MessageBox.Show(HelpText, "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return 0;
                }
            }

            AppConfig cfg;
            try
            {
                cfg = AppConfig.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không đọc được file cấu hình " + AppConfig.FilePath + ":\n" + ex.Message +
                                "\n\nSẽ dùng cấu hình mặc định.", "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cfg = new AppConfig();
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
                MessageBox.Show("Lỗi không mong muốn:\n\n" + (ex == null ? "(không rõ)" : ex.ToString()),
                    "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
            }
        }
    }
}
