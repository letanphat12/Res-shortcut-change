using System;
using System.Globalization;

namespace ResShortcut
{
    internal enum AppLanguage
    {
        Vi = 0,
        En = 1,
        Zh = 2
    }

    /// <summary>Chuỗi giao diện đa ngôn ngữ (Tiếng Việt / English / 中文).</summary>
    internal static class Strings
    {
        private static AppLanguage _current = AppLanguage.Vi;

        public static AppLanguage Current
        {
            get { return _current; }
            set { _current = value; }
        }

        public static AppLanguage ParseLanguage(string code)
        {
            if (string.IsNullOrEmpty(code)) return AppLanguage.Vi;
            string s = code.Trim().ToLowerInvariant();
            if (s == "en" || s == "en-us" || s == "english") return AppLanguage.En;
            if (s == "zh" || s == "zh-cn" || s == "zh-hans" || s == "cn" || s == "chinese") return AppLanguage.Zh;
            return AppLanguage.Vi;
        }

        public static string ToCode(AppLanguage lang)
        {
            switch (lang)
            {
                case AppLanguage.En: return "en";
                case AppLanguage.Zh: return "zh";
                default: return "vi";
            }
        }

        public static string LanguageDisplayName(AppLanguage lang)
        {
            switch (lang)
            {
                case AppLanguage.En: return "English";
                case AppLanguage.Zh: return "中文 (简体)";
                default: return "Tiếng Việt";
            }
        }

        private static string Pick(string vi, string en, string zh)
        {
            switch (_current)
            {
                case AppLanguage.En: return en;
                case AppLanguage.Zh: return zh;
                default: return vi;
            }
        }

        private static string Fmt(string vi, string en, string zh, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Pick(vi, en, zh), args);
        }

        // ------------------------------------------------------------- Program

        public static string HelpText
        {
            get
            {
                return Pick(
                    "ResShortcut – đổi độ phân giải bằng phím tắt\n\n" +
                    "Chạy không tham số: chạy nền ở khay hệ thống (phím tắt toàn cục).\n\n" +
                    "Tham số dòng lệnh (dùng cấu hình đã lưu, chạy xong thoát ngay):\n" +
                    "  --toggle   chuyển qua lại res bình thường <-> res tùy chọn\n" +
                    "  --custom   chuyển sang res tùy chọn\n" +
                    "  --normal   về res bình thường\n" +
                    "  --startup  chạy nền, không hiện thông báo chào (dùng khi khởi động cùng Windows)\n",

                    "ResShortcut – switch display resolution with hotkeys\n\n" +
                    "Run with no arguments: run in the system tray (global hotkeys).\n\n" +
                    "Command-line arguments (uses saved config and exits immediately):\n" +
                    "  --toggle   toggle between normal and custom resolution\n" +
                    "  --custom   switch to custom resolution\n" +
                    "  --normal   switch to normal resolution\n" +
                    "  --startup  run in background without welcome notification (for Windows startup)\n",

                    "ResShortcut – 使用快捷键切换屏幕分辨率\n\n" +
                    "不带参数运行：在系统托盘后台运行（支持全局快捷键）。\n\n" +
                    "命令行参数（使用已保存的配置，执行后立即退出）：\n" +
                    "  --toggle   在常用分辨率与自定义分辨率之间切换\n" +
                    "  --custom   切换到自定义分辨率\n" +
                    "  --normal   恢复为常用分辨率\n" +
                    "  --startup  后台运行且不显示启动通知（用于开机自启动）\n");
            }
        }

        public static string ErrLoadConfig(string path, string msg)
        {
            return Fmt(
                "Không đọc được file cấu hình {0}:\n{1}\n\nSẽ dùng cấu hình mặc định.",
                "Could not read configuration file {0}:\n{1}\n\nDefault settings will be used.",
                "无法读取配置文件 {0}：\n{1}\n\n将使用默认配置。",
                path, msg);
        }

        public static string ErrFatal(string details)
        {
            return Fmt(
                "Lỗi không mong muốn:\n\n{0}",
                "Unexpected error:\n\n{0}",
                "发生意外错误：\n\n{0}",
                details ?? Unknown);
        }

        public static string Unknown { get { return Pick("(không rõ)", "(unknown)", "(未知)"); } }

        // ------------------------------------------------------ DisplayManager

        public static string PrimaryTag { get { return Pick("  [màn hình chính]", "  [Primary]", "  [主显示器]"); } }
        public static string ErrNoDisplay { get { return Pick("Không tìm thấy màn hình.", "Display not found.", "未找到显示器。"); } }
        public static string ErrNoDisplayAny { get { return Pick("Không tìm thấy màn hình nào.", "No display found.", "未找到任何显示器。"); } }
        public static string ErrNoResolution { get { return Pick("Chưa chọn độ phân giải.", "No resolution selected.", "尚未选择分辨率。"); } }

        public static string ErrReadCurrentSettings(string device)
        {
            return Fmt(
                "Không đọc được thiết lập hiện tại của màn hình {0}.",
                "Could not read current settings for display {0}.",
                "无法读取显示器 {0} 的当前设置。",
                device);
        }

        public static string ErrRestartRequired(Resolution target)
        {
            return Fmt(
                "Windows yêu cầu khởi động lại máy để áp dụng độ phân giải {0}.",
                "Windows requires a restart to apply resolution {0}.",
                "Windows 需要重启电脑才能应用分辨率 {0}。",
                target);
        }

        public static string DispReasonBadMode { get { return Pick("card/màn hình không hỗ trợ chế độ này", "mode not supported by GPU/monitor", "显卡或显示器不支持此模式"); } }
        public static string DispReasonFailed { get { return Pick("driver từ chối đổi chế độ", "driver rejected the mode change", "驱动程序拒绝更改显示模式"); } }
        public static string DispReasonNotUpdated { get { return Pick("không ghi được vào registry", "could not write to registry", "无法写入注册表"); } }
        public static string DispReasonBadParam { get { return Pick("tham số không hợp lệ", "invalid parameters", "参数无效"); } }
        public static string DispReasonBadDualView { get { return Pick("hệ thống đang ở chế độ DualView", "system is in DualView mode", "系统处于 DualView 模式"); } }

        public static string DispReasonCode(int code)
        {
            return Fmt("mã lỗi {0}", "error code {0}", "错误代码 {0}", code);
        }

        public static string ErrSwitchFailed(Resolution target, string reason)
        {
            return Fmt(
                "Không chuyển được sang {0} ({1}).",
                "Could not switch to {0} ({1}).",
                "无法切换到 {0}（{1}）。",
                target, reason);
        }

        public static string ErrModeMissingHint(int width, int height)
        {
            return Fmt(
                "\n\nĐộ phân giải {0} x {1} chưa có trong danh sách của màn hình. Hãy tạo nó trong NVIDIA Control Panel:\n" +
                "Display > Change resolution > Customize... > Create Custom Resolution.",
                "\n\nResolution {0} x {1} is not in this display's mode list. Create it in NVIDIA Control Panel:\n" +
                "Display > Change resolution > Customize... > Create Custom Resolution.",
                "\n\n此显示器列表中没有 {0} x {1} 分辨率。请先在 NVIDIA 控制面板中创建：\n" +
                "显示 > 更改分辨率 > 自定义... > 创建自定义分辨率。",
                width, height);
        }

        // --------------------------------------------------------------- NvApi

        public static string NvErrNoDriver { get { return Pick("Không tìm thấy driver NVIDIA (nvapi).", "NVIDIA driver (nvapi) not found.", "未找到 NVIDIA 驱动 (nvapi)。"); } }
        public static string NvErrUnsupported { get { return Pick("Driver NVIDIA không hỗ trợ NVAPI.", "NVIDIA driver does not support NVAPI.", "NVIDIA 驱动不支持 NVAPI。"); } }
        public static string NvErrInitFailed { get { return Pick("Không khởi tạo được NVAPI.", "Could not initialize NVAPI.", "无法初始化 NVAPI。"); } }
        public static string NvErrTooOld { get { return Pick("Driver NVIDIA quá cũ (thiếu hàm EnumCustomDisplay).", "NVIDIA driver is too old (missing EnumCustomDisplay).", "NVIDIA 驱动版本过旧（缺少 EnumCustomDisplay）。"); } }
        public static string NvStatusEmpty { get { return Pick("NVIDIA: chưa có res custom nào trong NVIDIA Control Panel cho màn hình này.", "NVIDIA: no custom resolutions found in NVIDIA Control Panel for this display.", "NVIDIA：此显示器在 NVIDIA 控制面板中尚无自定义分辨率。"); } }

        public static string NvErrGeneric(string msg)
        {
            return Fmt("Lỗi NVAPI: {0}", "NVAPI error: {0}", "NVAPI 错误：{0}", msg);
        }

        public static string NvErrNotConnected(int code)
        {
            return Fmt(
                "Màn hình này không được nối với card NVIDIA (NVAPI {0}).",
                "This display is not connected to an NVIDIA GPU (NVAPI {0}).",
                "此显示器未连接到 NVIDIA 显卡（NVAPI {0}）。",
                code);
        }

        public static string NvStatusFound(int count)
        {
            return Fmt(
                "NVIDIA: đọc được {0} res custom từ NVIDIA Control Panel.",
                "NVIDIA: found {0} custom resolution(s) in NVIDIA Control Panel.",
                "NVIDIA：从 NVIDIA 控制面板读取到 {0} 个自定义分辨率。",
                count);
        }

        public static string NvStatusReadFailed(int code)
        {
            return Fmt(
                "NVIDIA: không đọc được danh sách res custom (NVAPI {0}).",
                "NVIDIA: could not read custom resolutions (NVAPI {0}).",
                "NVIDIA：无法读取自定义分辨率列表（NVAPI {0}）。",
                code);
        }

        // --------------------------------------------------------- ResSwitcher

        public static string ErrConfigIncomplete
        {
            get
            {
                return Pick(
                    "Chưa chọn res bình thường / res tùy chọn. Mở Cài đặt để thiết lập.",
                    "Normal / custom resolution is not set. Open Settings to configure.",
                    "尚未设置常用分辨率或自定义分辨率，请打开设置进行配置。");
            }
        }

        // ----------------------------------------------------------- HotkeyBox

        public static string HotkeyEmpty { get { return Pick("(không dùng)", "(None)", "(未设置)"); } }

        // --------------------------------------------------------- ConfirmForm

        public static string BtnRevert { get { return Pick("Quay lại", "Revert", "还原"); } }
        public static string BtnKeep { get { return Pick("Giữ res này", "Keep changes", "保留此分辨率"); } }

        public static string ConfirmMessage(Resolution res, int seconds)
        {
            return Fmt(
                "Đã chuyển sang {0}.\n\nGiữ độ phân giải này?\nTự động quay lại sau {1} giây.",
                "Switched to {0}.\n\nKeep this resolution?\nReverting automatically in {1} second(s).",
                "已切换到 {0}。\n\n是否保留此分辨率？\n将在 {1} 秒后自动还原。",
                res, seconds);
        }

        // ------------------------------------------------------------- TrayApp

        public static string MenuCurrent(string res) { return Fmt("Đang dùng: {0}", "Current: {0}", "当前：{0}", res); }
        public static string MenuToggle { get { return Pick("Chuyển qua lại", "Toggle resolution", "切换分辨率"); } }
        public static string MenuCustom { get { return Pick("Sang res tùy chọn", "Switch to custom", "切换到自定义分辨率"); } }
        public static string MenuNormal { get { return Pick("Về res bình thường", "Switch to normal", "恢复常用分辨率"); } }
        public static string MenuLanguage { get { return Pick("Ngôn ngữ", "Language", "语言"); } }
        public static string MenuSettings { get { return Pick("Cài đặt...", "Settings...", "设置..."); } }
        public static string MenuExit { get { return Pick("Thoát", "Exit", "退出"); } }

        public static string BalloonRunningTitle
        {
            get { return Pick("ResShortcut đang chạy ở khay hệ thống", "ResShortcut is running in the system tray", "ResShortcut 正在系统托盘运行"); }
        }

        public static string BalloonHotkeyErrorTitle { get { return Pick("Lỗi phím tắt", "Hotkey error", "快捷键错误"); } }

        public static string ErrHotkeyRegister(string list)
        {
            return Fmt(
                "Không đăng ký được phím tắt: {0}.\n" +
                "Phím có thể đang bị ứng dụng khác dùng (Discord, OBS, overlay NVIDIA...). " +
                "Hãy chọn tổ hợp khác trong Cài đặt.",
                "Could not register hotkey(s): {0}.\n" +
                "They may already be in use by another app (Discord, OBS, NVIDIA overlay...). " +
                "Please choose another shortcut in Settings.",
                "无法注册快捷键：{0}。\n" +
                "快捷键可能已被其他应用占用（Discord、OBS、NVIDIA 覆盖层等）。请在设置中选择其他组合键。",
                list);
        }

        public static string SummaryToggle(Hotkey hk) { return Fmt("{0}: chuyển qua lại", "{0}: toggle", "{0}：切换", hk); }
        public static string SummaryCustom(Hotkey hk) { return Fmt("{0}: res tùy chọn", "{0}: custom res", "{0}：自定义分辨率", hk); }
        public static string SummaryNormal(Hotkey hk) { return Fmt("{0}: res bình thường", "{0}: normal res", "{0}：常用分辨率", hk); }

        public static string SummaryNoHotkey
        {
            get { return Pick("Chưa gán phím tắt – dùng menu chuột phải ở icon.", "No hotkeys assigned – use the tray icon menu.", "未设置快捷键 – 请使用托盘图标右键菜单。"); }
        }

        public static string BalloonSwitchFailedTitle { get { return Pick("Không đổi được độ phân giải", "Failed to change resolution", "更改分辨率失败"); } }
        public static string BalloonCustomTitle { get { return Pick("Res tùy chọn", "Custom resolution", "自定义分辨率"); } }
        public static string BalloonNormalTitle { get { return Pick("Res bình thường", "Normal resolution", "常用分辨率"); } }
        public static string BalloonSwitchedTo(Resolution res) { return Fmt("Đã chuyển sang {0}", "Switched to {0}", "已切换到 {0}", res); }
        public static string TooltipCustomSuffix { get { return Pick(" (tùy chọn)", " (custom)", " (自定义)"); } }
        public static string BalloonSavedTitle { get { return Pick("Đã lưu cài đặt", "Settings saved", "设置已保存"); } }

        public static string ErrSaveConfig(string path, string msg)
        {
            return Fmt(
                "Không lưu được cấu hình vào {0}:\n{1}",
                "Could not save settings to {0}:\n{1}",
                "无法保存配置到 {0}：\n{1}",
                path, msg);
        }

        // -------------------------------------------------------- SettingsForm

        public static string SettingsTitle { get { return Pick("ResShortcut – Cài đặt", "ResShortcut – Settings", "ResShortcut – 设置"); } }
        public static string TagNvCustom { get { return Pick("    [NVIDIA custom]", "    [NVIDIA custom]", "    [NVIDIA 自定义]"); } }
        public static string TagMissing { get { return Pick("    [không có trên màn hình này]", "    [not available on this display]", "    [此显示器不支持]"); } }

        public static string GrpDisplay { get { return Pick("Màn hình", "Display", "显示器"); } }
        public static string GrpResolution { get { return Pick("Độ phân giải", "Resolution", "分辨率"); } }
        public static string GrpHotkeys { get { return Pick("Phím tắt", "Hotkeys", "快捷键"); } }
        public static string GrpOptions { get { return Pick("Tùy chọn", "Options", "选项"); } }

        public static string LblDisplay { get { return Pick("Màn hình:", "Display:", "显示器："); } }
        public static string LblCurrent { get { return Pick("Đang dùng:", "Current:", "当前："); } }
        public static string LblNormalRes { get { return Pick("Res bình thường:", "Normal res:", "常用分辨率："); } }
        public static string LblCustomRes { get { return Pick("Res tùy chọn:", "Custom res:", "自定义分辨率："); } }
        public static string LblScaling { get { return Pick("Scaling:", "Scaling:", "缩放模式："); } }
        public static string LblHkToggle { get { return Pick("Chuyển qua lại:", "Toggle:", "切换："); } }
        public static string LblHkCustom { get { return Pick("Sang res tùy chọn:", "To custom:", "切到自定义："); } }
        public static string LblHkNormal { get { return Pick("Về res bình thường:", "To normal:", "恢复常用："); } }
        public static string LblLanguage { get { return Pick("Ngôn ngữ:", "Language:", "语言："); } }

        public static string BtnUseCurrent { get { return Pick("Lấy res hiện tại", "Use current", "使用当前"); } }
        public static string BtnTest { get { return Pick("Thử ngay", "Test now", "立即测试"); } }
        public static string BtnOpenNvcp { get { return Pick("Mở NVIDIA Control Panel", "Open NVIDIA Control Panel", "打开 NVIDIA 控制面板"); } }
        public static string BtnRefresh { get { return Pick("Làm mới", "Refresh", "刷新"); } }
        public static string BtnSave { get { return Pick("Lưu", "Save", "保存"); } }
        public static string BtnCancel { get { return Pick("Hủy", "Cancel", "取消"); } }

        public static string ScalingKeep { get { return Pick("Giữ nguyên (theo NVIDIA Control Panel)", "Keep (use NVIDIA Control Panel)", "保持不变（遵循 NVIDIA 控制面板）"); } }
        public static string ScalingStretch { get { return Pick("Kéo giãn toàn màn hình (stretched)", "Full-screen stretch", "全屏拉伸 (stretched)"); } }
        public static string ScalingCenter { get { return Pick("Không scale – căn giữa (viền đen)", "No scaling – centered (black bars)", "不缩放 – 居中显示（黑边）"); } }

        public static string ChkOnlyNv { get { return Pick("Chỉ hiện res custom tạo trong NVIDIA Control Panel", "Only show custom resolutions from NVIDIA Control Panel", "仅显示在 NVIDIA 控制面板中创建的自定义分辨率"); } }
        public static string ChkAutoStart { get { return Pick("Khởi động cùng Windows", "Start with Windows", "开机自启动"); } }
        public static string ChkRestoreOnExit { get { return Pick("Tự về res bình thường khi thoát app", "Restore normal resolution on exit", "退出时自动恢复常用分辨率"); } }
        public static string ChkPersist { get { return Pick("Lưu res vào Windows (giữ nguyên sau khi khởi động lại máy)", "Save resolution to Windows (persist after reboot)", "将分辨率写入 Windows（重启后保持）"); } }
        public static string ChkNotify { get { return Pick("Hiện thông báo khi chuyển res", "Show notifications when switching", "切换分辨率时显示通知"); } }

        public static string ResHint
        {
            get
            {
                return Pick(
                    "Res tùy chọn phải được tạo trước trong NVIDIA Control Panel: Display > Change resolution > " +
                    "Customize... > Create Custom Resolution. Tạo xong bấm \"Làm mới\".\n" +
                    "Muốn hình bị kéo giãn (stretched): Adjust desktop size and position > Scaling mode = " +
                    "Full-screen, Perform scaling on = GPU.",

                    "Custom resolutions must be created first in NVIDIA Control Panel: Display > Change resolution > " +
                    "Customize... > Create Custom Resolution, then click \"Refresh\".\n" +
                    "For stretched display: Adjust desktop size and position > Scaling mode = Full-screen, " +
                    "Perform scaling on = GPU.",

                    "自定义分辨率需先在 NVIDIA 控制面板中创建：显示 > 更改分辨率 > 自定义... > 创建自定义分辨率，创建后点击“刷新”。\n" +
                    "如需全屏拉伸显示：调整桌面尺寸和位置 > 缩放模式选择“全屏”，执行缩放选择“GPU”。");
            }
        }

        public static string KeyHint
        {
            get
            {
                return Pick(
                    "Bấm vào ô rồi nhấn tổ hợp phím (vd Ctrl + Alt + F8, hoặc 1 phím như F8 / Pause). Backspace / Delete / Esc để xóa.",
                    "Click a box and press a key combination (e.g. Ctrl + Alt + F8, or a single key like F8 / Pause). Press Backspace / Delete / Esc to clear.",
                    "点击输入框并按下组合键（如 Ctrl + Alt + F8，或单个按键如 F8 / Pause）。按 Backspace / Delete / Esc 可清除。");
            }
        }

        public static string NonNvidiaStatus(string adapter)
        {
            return Fmt(
                "Màn hình này đang chạy trên \"{0}\" (không phải NVIDIA) – vẫn đổi res được, nhưng không có danh sách res custom của NVIDIA.",
                "This display is running on \"{0}\" (non-NVIDIA) – resolution switching still works, without the NVIDIA custom list.",
                "此显示器当前运行在“{0}”（非 NVIDIA 显卡）– 仍可切换分辨率，但没有 NVIDIA 自定义分辨率列表。",
                adapter);
        }

        public static string MsgSelectCustomFirst { get { return Pick("Hãy chọn res tùy chọn trước.", "Please select a custom resolution first.", "请先选择一个自定义分辨率。"); } }
        public static string MsgSelectBothRes { get { return Pick("Hãy chọn cả res bình thường và res tùy chọn.", "Please select both normal and custom resolutions.", "请同时选择常用分辨率和自定义分辨率。"); } }
        public static string MsgSameRes { get { return Pick("Res bình thường và res tùy chọn đang giống nhau.", "Normal and custom resolutions cannot be the same.", "常用分辨率和自定义分辨率不能相同。"); } }

        public static string MsgOpenNvcpFailed(string err)
        {
            return Fmt(
                "Không mở được NVIDIA Control Panel ({0}).\nHãy chuột phải ra Desktop > NVIDIA Control Panel.",
                "Could not open NVIDIA Control Panel ({0}).\nRight-click on Desktop > NVIDIA Control Panel.",
                "无法打开 NVIDIA 控制面板（{0}）。\n请在桌面右键点击 > NVIDIA 控制面板。",
                err);
        }

        public static string MsgDuplicateHotkey(Hotkey hk)
        {
            return Fmt(
                "Phím tắt {0} đang bị gán 2 lần.",
                "Hotkey {0} is assigned more than once.",
                "快捷键 {0} 被重复分配。",
                hk);
        }

        public static string MsgStandaloneKeyWarning(Hotkey hk)
        {
            return Fmt(
                "Phím \"{0}\" không kèm Ctrl/Alt/Shift sẽ bị ResShortcut chiếm trên toàn hệ thống " +
                "(không gõ được phím đó trong game/ứng dụng khác).\n\nVẫn dùng phím này?",
                "Key \"{0}\" without Ctrl/Alt/Shift will be captured globally by ResShortcut " +
                "(it will not work in games or other apps).\n\nUse this key anyway?",
                "未搭配 Ctrl/Alt/Shift 的按键“{0}”将被 ResShortcut 全局占用（在游戏或其他应用中无法输入该按键）。\n\n仍要使用此按键吗？",
                hk);
        }

        public static string MsgNoHotkeyWarning
        {
            get
            {
                return Pick(
                    "Chưa gán phím tắt nào – chỉ có thể chuyển res từ menu ở khay hệ thống.\n\nVẫn lưu?",
                    "No hotkeys assigned – you can only switch resolutions from the system tray menu.\n\nSave anyway?",
                    "尚未设置任何快捷键 – 只能通过系统托盘菜单切换分辨率。\n\n仍要保存吗？");
            }
        }

        public static string MsgAutoStartFailed(string err)
        {
            return Fmt(
                "Không cài được \"Khởi động cùng Windows\": {0}",
                "Could not update \"Start with Windows\": {0}",
                "无法设置“开机自启动”：{0}",
                err);
        }
    }
}
