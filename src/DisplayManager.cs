using System;
using System.Collections.Generic;

namespace ResShortcut
{
    internal enum ScalingMode
    {
        /// <summary>Không đụng tới – dùng thiết lập scaling của NVIDIA Control Panel.</summary>
        Keep = 0,
        /// <summary>Kéo giãn toàn màn hình (stretched).</summary>
        Stretch = 1,
        /// <summary>Không scale, căn giữa (viền đen).</summary>
        Center = 2
    }

    internal sealed class DisplayInfo
    {
        public string DeviceName;   // \\.\DISPLAY1
        public string AdapterName;  // NVIDIA GeForce RTX 4060
        public string MonitorName;  // Generic PnP Monitor
        public bool IsPrimary;

        public string ShortName
        {
            get { return DeviceName.Replace(@"\\.\", string.Empty); }
        }

        public bool IsNvidia
        {
            get { return AdapterName != null && AdapterName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0; }
        }

        public override string ToString()
        {
            string s = ShortName + " – " + AdapterName;
            if (IsPrimary) s += "  [màn hình chính]";
            return s;
        }
    }

    internal static class DisplayManager
    {
        public static List<DisplayInfo> GetDisplays()
        {
            List<DisplayInfo> list = new List<DisplayInfo>();
            for (uint i = 0; i < 64; i++)
            {
                DISPLAY_DEVICE dd = NativeMethods.NewDisplayDevice();
                if (!NativeMethods.EnumDisplayDevices(null, i, ref dd, 0)) break;
                if ((dd.StateFlags & NativeMethods.DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) continue;
                if ((dd.StateFlags & NativeMethods.DISPLAY_DEVICE_MIRRORING_DRIVER) != 0) continue;

                DisplayInfo info = new DisplayInfo();
                info.DeviceName = dd.DeviceName;
                info.AdapterName = dd.DeviceString;
                info.IsPrimary = (dd.StateFlags & NativeMethods.DISPLAY_DEVICE_PRIMARY_DEVICE) != 0;

                DISPLAY_DEVICE mon = NativeMethods.NewDisplayDevice();
                if (NativeMethods.EnumDisplayDevices(dd.DeviceName, 0, ref mon, 0))
                    info.MonitorName = mon.DeviceString;

                list.Add(info);
            }
            return list;
        }

        /// <summary>
        /// Tìm màn hình theo tên đã lưu; nếu không còn (đổi cổng, rút màn hình...) thì lấy màn hình chính.
        /// </summary>
        public static DisplayInfo FindDisplay(string deviceName)
        {
            List<DisplayInfo> displays = GetDisplays();
            if (!string.IsNullOrEmpty(deviceName))
            {
                foreach (DisplayInfo d in displays)
                    if (string.Equals(d.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase)) return d;
            }
            foreach (DisplayInfo d in displays)
                if (d.IsPrimary) return d;
            return displays.Count > 0 ? displays[0] : null;
        }

        /// <summary>Danh sách mode Windows báo cho màn hình (đã bao gồm res custom tạo trong NVIDIA Control Panel).</summary>
        public static List<Resolution> GetModes(string device)
        {
            List<DEVMODE> raw = new List<DEVMODE>();
            int maxBpp = 0;
            for (int i = 0; i < 10000; i++)
            {
                DEVMODE dm = NativeMethods.NewDevMode();
                if (!NativeMethods.EnumDisplaySettingsEx(device, i, ref dm, 0)) break;
                if ((dm.dmDisplayFlags & NativeMethods.DM_INTERLACED) != 0) continue;
                raw.Add(dm);
                if (dm.dmBitsPerPel > maxBpp) maxBpp = dm.dmBitsPerPel;
            }

            List<Resolution> result = new List<Resolution>();
            HashSet<Resolution> seen = new HashSet<Resolution>();
            foreach (DEVMODE dm in raw)
            {
                if (dm.dmBitsPerPel != maxBpp) continue;
                Resolution r = new Resolution(dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency);
                if (seen.Add(r)) result.Add(r);
            }
            result.Sort(CompareDescending);
            return result;
        }

        public static int CompareDescending(Resolution a, Resolution b)
        {
            if (a.Width != b.Width) return b.Width.CompareTo(a.Width);
            if (a.Height != b.Height) return b.Height.CompareTo(a.Height);
            return b.Frequency.CompareTo(a.Frequency);
        }

        public static Resolution GetCurrent(string device)
        {
            DEVMODE dm = NativeMethods.NewDevMode();
            if (!NativeMethods.EnumDisplaySettingsEx(device, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm, 0)) return null;
            return new Resolution(dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency);
        }

        /// <summary>
        /// Đổi độ phân giải. Trả về null nếu thành công, ngược lại là thông báo lỗi (tiếng Việt).
        /// </summary>
        public static string Apply(string device, Resolution target, ScalingMode scaling, bool persist, out Resolution applied)
        {
            applied = null;
            if (string.IsNullOrEmpty(device)) return "Không tìm thấy màn hình.";
            if (target == null) return "Chưa chọn độ phân giải.";

            List<Resolution> modes = GetModes(device);
            bool sizeExists = false;
            int bestFreq = 0;
            foreach (Resolution m in modes)
            {
                if (!m.SameSize(target)) continue;
                sizeExists = true;
                if (m.Frequency > bestFreq) bestFreq = m.Frequency;
            }

            int freq = target.HasFrequency ? target.Frequency : bestFreq;

            DEVMODE dm = NativeMethods.NewDevMode();
            if (!NativeMethods.EnumDisplaySettingsEx(device, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm, 0))
                return "Không đọc được thiết lập hiện tại của màn hình " + device + ".";

            dm.dmPelsWidth = target.Width;
            dm.dmPelsHeight = target.Height;
            dm.dmFields = NativeMethods.DM_PELSWIDTH | NativeMethods.DM_PELSHEIGHT;
            if (freq > 1)
            {
                dm.dmDisplayFrequency = freq;
                dm.dmFields |= NativeMethods.DM_DISPLAYFREQUENCY;
            }

            bool scalingRequested = scaling != ScalingMode.Keep;
            if (scalingRequested)
            {
                dm.dmDisplayFixedOutput = scaling == ScalingMode.Stretch ? NativeMethods.DMDFO_STRETCH : NativeMethods.DMDFO_CENTER;
                dm.dmFields |= NativeMethods.DM_DISPLAYFIXEDOUTPUT;
            }

            int r = NativeMethods.ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero, NativeMethods.CDS_TEST, IntPtr.Zero);
            if (r != NativeMethods.DISP_CHANGE_SUCCESSFUL && scalingRequested)
            {
                // Một số driver không nhận cờ scaling -> thử lại không kèm scaling.
                dm.dmFields &= ~NativeMethods.DM_DISPLAYFIXEDOUTPUT;
                r = NativeMethods.ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero, NativeMethods.CDS_TEST, IntPtr.Zero);
            }
            if (r != NativeMethods.DISP_CHANGE_SUCCESSFUL)
                return DescribeFailure(r, target, sizeExists);

            int flags = persist ? NativeMethods.CDS_UPDATEREGISTRY : 0;
            r = NativeMethods.ChangeDisplaySettingsEx(device, ref dm, IntPtr.Zero, flags, IntPtr.Zero);
            if (r == NativeMethods.DISP_CHANGE_RESTART)
                return "Windows yêu cầu khởi động lại máy để áp dụng độ phân giải " + target + ".";
            if (r != NativeMethods.DISP_CHANGE_SUCCESSFUL)
                return DescribeFailure(r, target, sizeExists);

            applied = GetCurrent(device) ?? new Resolution(target.Width, target.Height, freq);
            return null;
        }

        private static string DescribeFailure(int code, Resolution target, bool sizeExists)
        {
            string reason;
            switch (code)
            {
                case NativeMethods.DISP_CHANGE_BADMODE: reason = "card/màn hình không hỗ trợ chế độ này"; break;
                case NativeMethods.DISP_CHANGE_FAILED: reason = "driver từ chối đổi chế độ"; break;
                case NativeMethods.DISP_CHANGE_NOTUPDATED: reason = "không ghi được vào registry"; break;
                case NativeMethods.DISP_CHANGE_BADFLAGS:
                case NativeMethods.DISP_CHANGE_BADPARAM: reason = "tham số không hợp lệ"; break;
                case NativeMethods.DISP_CHANGE_BADDUALVIEW: reason = "hệ thống đang ở chế độ DualView"; break;
                default: reason = "mã lỗi " + code; break;
            }

            string msg = "Không chuyển được sang " + target + " (" + reason + ").";
            if (!sizeExists)
            {
                msg += "\n\nĐộ phân giải " + target.Width + " x " + target.Height +
                       " chưa có trong danh sách của màn hình. Hãy tạo nó trong NVIDIA Control Panel:\n" +
                       "Display > Change resolution > Customize... > Create Custom Resolution.";
            }
            return msg;
        }
    }
}
