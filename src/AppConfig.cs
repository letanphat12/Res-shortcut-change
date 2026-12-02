using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ResShortcut
{
    /// <summary>Cấu hình, lưu dạng Key=Value trong ResShortcut.ini.</summary>
    internal sealed class AppConfig
    {
        public const string FileName = "ResShortcut.ini";

        public string DisplayDevice = string.Empty;   // rỗng = màn hình chính
        public Resolution NormalRes;
        public Resolution CustomRes;
        public ScalingMode Scaling = ScalingMode.Keep;
        public bool Persist;                          // ghi vào registry Windows (giữ sau khi khởi động lại)
        public bool RestoreOnExit = true;
        public bool ShowNotifications = true;
        public bool OnlyNvidiaCustom = true;
        public AppLanguage Language = AppLanguage.Vi;
        public Hotkey ToggleHotkey = new Hotkey(Hotkey.MOD_CONTROL | Hotkey.MOD_ALT, (int)Keys.F8);
        public Hotkey CustomHotkey;
        public Hotkey NormalHotkey;

        private static string _path;

        public bool IsComplete
        {
            get { return NormalRes != null && CustomRes != null; }
        }

        public static string FilePath
        {
            get
            {
                if (_path == null) _path = ResolvePath();
                return _path;
            }
        }

        public AppConfig Clone()
        {
            return (AppConfig)MemberwiseClone();
        }

        /// <summary>Ưu tiên file cạnh .exe (bản portable) nếu thư mục ghi được; ngược lại dùng %APPDATA%\ResShortcut.</summary>
        private static string ResolvePath()
        {
            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            string portable = Path.Combine(exeDir, FileName);
            string appData = Path.Combine(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ResShortcut"), FileName);

            bool writable = IsWritable(exeDir);
            if (File.Exists(portable) && writable) return portable;
            if (File.Exists(appData)) return appData;
            return writable ? portable : appData;
        }

        private static bool IsWritable(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AppConfig Load()
        {
            AppConfig cfg = new AppConfig();
            string path = FilePath;
            if (!File.Exists(path))
            {
                // Nếu thư mục chứa .exe chỉ đọc và chưa có file ở %APPDATA%, vẫn đọc cấu hình ban đầu cạnh .exe (nếu có).
                string portable = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), FileName);
                if (!string.Equals(path, portable, StringComparison.OrdinalIgnoreCase) && File.Exists(portable))
                    path = portable;
                else
                    return cfg;
            }

            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';' || line[0] == '[') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            string v;
            if (values.TryGetValue("Display", out v)) cfg.DisplayDevice = v;
            if (values.TryGetValue("NormalRes", out v)) cfg.NormalRes = Resolution.Parse(v);
            if (values.TryGetValue("CustomRes", out v)) cfg.CustomRes = Resolution.Parse(v);
            if (values.TryGetValue("Scaling", out v)) cfg.Scaling = ParseScaling(v);
            if (values.TryGetValue("Persist", out v)) cfg.Persist = ParseBool(v, cfg.Persist);
            if (values.TryGetValue("RestoreOnExit", out v)) cfg.RestoreOnExit = ParseBool(v, cfg.RestoreOnExit);
            if (values.TryGetValue("ShowNotifications", out v)) cfg.ShowNotifications = ParseBool(v, cfg.ShowNotifications);
            if (values.TryGetValue("OnlyNvidiaCustom", out v)) cfg.OnlyNvidiaCustom = ParseBool(v, cfg.OnlyNvidiaCustom);
            if (values.TryGetValue("Language", out v)) cfg.Language = Strings.ParseLanguage(v);
            if (values.TryGetValue("HotkeyToggle", out v)) cfg.ToggleHotkey = Hotkey.Parse(v);
            if (values.TryGetValue("HotkeyCustom", out v)) cfg.CustomHotkey = Hotkey.Parse(v);
            if (values.TryGetValue("HotkeyNormal", out v)) cfg.NormalHotkey = Hotkey.Parse(v);
            return cfg;
        }

        public void Save()
        {
            string path = FilePath;
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; ResShortcut - cấu hình. Có thể sửa bằng tay khi app đang tắt.");
            sb.AppendLine("; Res: RộngxCao@Hz (vd 1440x1080@144). Bỏ @Hz để tự chọn Hz cao nhất.");
            sb.AppendLine("; Hotkey: modifiers,vk  (modifiers: Alt=1 Ctrl=2 Shift=4 Win=8 - cộng lại; vk = mã phím ảo Windows).");
            sb.AppendLine("; Scaling: Keep | Stretch | Center");
            sb.AppendLine("; Language: vi | en | zh");
            sb.AppendLine("Display=" + DisplayDevice);
            sb.AppendLine("NormalRes=" + (NormalRes != null ? NormalRes.Serialize() : string.Empty));
            sb.AppendLine("CustomRes=" + (CustomRes != null ? CustomRes.Serialize() : string.Empty));
            sb.AppendLine("Scaling=" + Scaling);
            sb.AppendLine("Persist=" + (Persist ? "1" : "0"));
            sb.AppendLine("RestoreOnExit=" + (RestoreOnExit ? "1" : "0"));
            sb.AppendLine("ShowNotifications=" + (ShowNotifications ? "1" : "0"));
            sb.AppendLine("OnlyNvidiaCustom=" + (OnlyNvidiaCustom ? "1" : "0"));
            sb.AppendLine("Language=" + Strings.ToCode(Language));
            sb.AppendLine("HotkeyToggle=" + ToggleHotkey.Serialize());
            sb.AppendLine("HotkeyCustom=" + CustomHotkey.Serialize());
            sb.AppendLine("HotkeyNormal=" + NormalHotkey.Serialize());
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static bool ParseBool(string v, bool fallback)
        {
            if (string.IsNullOrEmpty(v)) return fallback;
            v = v.Trim().ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off") return false;
            return fallback;
        }

        private static ScalingMode ParseScaling(string v)
        {
            if (string.Equals(v, "Stretch", StringComparison.OrdinalIgnoreCase)) return ScalingMode.Stretch;
            if (string.Equals(v, "Center", StringComparison.OrdinalIgnoreCase)) return ScalingMode.Center;
            return ScalingMode.Keep;
        }
    }

    /// <summary>Bật/tắt "Khởi động cùng Windows" qua HKCU\...\Run.</summary>
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ResShortcut";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    string value = key == null ? null : key.GetValue(ValueName) as string;
                    return value != null && value.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void Set(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null) return;
                if (enabled)
                    key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --startup");
                else
                    key.DeleteValue(ValueName, false);
            }
        }
    }
}
