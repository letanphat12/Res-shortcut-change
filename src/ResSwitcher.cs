using System;

namespace ResShortcut
{
    internal enum SwitchAction
    {
        Toggle,
        Custom,
        Normal
    }

    /// <summary>Logic chuyển res dùng chung cho phím tắt, menu khay và dòng lệnh.</summary>
    internal static class ResSwitcher
    {
        public static string ResolveDevice(AppConfig cfg)
        {
            DisplayInfo d = DisplayManager.FindDisplay(cfg.DisplayDevice);
            return d == null ? null : d.DeviceName;
        }

        /// <summary>Res tùy chọn có đang được dùng không (dựa vào res hiện tại – không cần nhớ trạng thái).</summary>
        public static bool IsCustomActive(AppConfig cfg, Resolution current)
        {
            Resolution custom = cfg.CustomRes;
            Resolution normal = cfg.NormalRes;
            if (custom == null || current == null || !custom.SameSize(current)) return false;
            if (normal == null || !normal.SameSize(custom)) return true;

            // Hai res cùng kích thước, chỉ khác Hz -> phân biệt bằng Hz.
            if (custom.HasFrequency) return current.Frequency == custom.Frequency;
            return !normal.HasFrequency || current.Frequency != normal.Frequency;
        }

        /// <summary>Res bình thường có đang được dùng không.</summary>
        public static bool IsNormalActive(AppConfig cfg, Resolution current)
        {
            Resolution normal = cfg.NormalRes;
            Resolution custom = cfg.CustomRes;
            if (normal == null || current == null || !normal.SameSize(current)) return false;
            if (custom == null || !custom.SameSize(normal)) return true;

            // Hai res cùng kích thước, chỉ khác Hz -> phân biệt bằng Hz.
            if (normal.HasFrequency) return current.Frequency == normal.Frequency;
            return !custom.HasFrequency || current.Frequency != custom.Frequency;
        }

        /// <summary>Thực hiện chuyển res. Trả về null nếu thành công, ngược lại là thông báo lỗi.</summary>
        public static string Switch(AppConfig cfg, SwitchAction action, out Resolution applied, out bool toCustom)
        {
            applied = null;
            toCustom = false;

            if (!cfg.IsComplete)
                return "Chưa chọn res bình thường / res tùy chọn. Mở Cài đặt để thiết lập.";

            string device = ResolveDevice(cfg);
            if (device == null) return "Không tìm thấy màn hình nào.";

            switch (action)
            {
                case SwitchAction.Custom:
                    toCustom = true;
                    break;
                case SwitchAction.Normal:
                    toCustom = false;
                    break;
                default:
                    toCustom = !IsCustomActive(cfg, DisplayManager.GetCurrent(device));
                    break;
            }

            Resolution target = toCustom ? cfg.CustomRes : cfg.NormalRes;
            return DisplayManager.Apply(device, target, cfg.Scaling, cfg.Persist, out applied);
        }
    }
}
