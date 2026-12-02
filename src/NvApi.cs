using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace ResShortcut
{
    /// <summary>
    /// Đọc danh sách "Custom Resolution" đã tạo trong NVIDIA Control Panel thông qua NVAPI
    /// (nvapi64.dll đi kèm driver NVIDIA). Chỉ đọc – không tạo/xóa/sửa gì.
    /// Nếu không có card NVIDIA, mọi hàm đều trả về danh sách rỗng kèm thông báo.
    /// </summary>
    internal static class NvApi
    {
        private const int NVAPI_OK = 0;
        private const int NVAPI_END_ENUMERATION = -7;

        // ID lấy từ nvapi_interface.h (NVIDIA NVAPI SDK).
        private const uint ID_NvAPI_Initialize = 0x0150E828;
        private const uint ID_NvAPI_DISP_GetDisplayIdByDisplayName = 0xAE457190;
        private const uint ID_NvAPI_DISP_EnumCustomDisplay = 0xA2072D59;

        /// <summary>
        /// NV_CUSTOM_DISPLAY (nvapi.h, pack 8) – 144 byte. Chỉ khai báo các trường cần đọc.
        /// Offset: timing bắt đầu tại 44; NV_TIMING.etc tại +32; NV_TIMINGEXT.rr tại +4, rrx1k tại +8.
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 144)]
        private struct NV_CUSTOM_DISPLAY
        {
            [FieldOffset(0)] public uint version;
            [FieldOffset(4)] public uint width;
            [FieldOffset(8)] public uint height;
            [FieldOffset(12)] public uint depth;
            [FieldOffset(44)] public ushort HVisible;
            [FieldOffset(56)] public ushort VVisible;
            [FieldOffset(68)] public ushort interlaced;
            [FieldOffset(72)] public uint pclk;
            [FieldOffset(80)] public ushort rr;
            [FieldOffset(84)] public uint rrx1k;
        }

        private const uint NV_CUSTOM_DISPLAY_VER = 144u | (1u << 16);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr QueryInterfaceFn(uint id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int InitializeFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetDisplayIdByDisplayNameFn([MarshalAs(UnmanagedType.LPStr)] string displayName, out uint displayId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int EnumCustomDisplayFn(uint displayId, uint index, ref NV_CUSTOM_DISPLAY customDisplay);

        private static bool _available;
        private static string _initError;
        private static GetDisplayIdByDisplayNameFn _getDisplayId;
        private static EnumCustomDisplayFn _enumCustomDisplay;

        private static IntPtr LoadSystemLibrary(string dllName)
        {
            IntPtr lib = NativeMethods.LoadLibraryEx(dllName, IntPtr.Zero, NativeMethods.LOAD_LIBRARY_SEARCH_SYSTEM32);
            if (lib != IntPtr.Zero) return lib;

            // Windows 7 chưa cài KB2533623 có thể trả ERROR_INVALID_PARAMETER (87) với cờ LOAD_LIBRARY_SEARCH_SYSTEM32.
            if (Marshal.GetLastWin32Error() == 87)
            {
                string sysPath = Path.Combine(Environment.SystemDirectory, dllName);
                if (File.Exists(sysPath)) return NativeMethods.LoadLibrary(sysPath);
            }
            return IntPtr.Zero;
        }

        private static bool EnsureInitialized()
        {
            if (_available) return true;
            try
            {
                string dllName = IntPtr.Size == 8 ? "nvapi64.dll" : "nvapi.dll";
                IntPtr lib = LoadSystemLibrary(dllName);
                if (lib == IntPtr.Zero)
                {
                    _initError = "Không tìm thấy driver NVIDIA (nvapi).";
                    return false;
                }

                IntPtr qiPtr = NativeMethods.GetProcAddress(lib, "nvapi_QueryInterface");
                if (qiPtr == IntPtr.Zero)
                {
                    _initError = "Driver NVIDIA không hỗ trợ NVAPI.";
                    return false;
                }

                QueryInterfaceFn query = (QueryInterfaceFn)Marshal.GetDelegateForFunctionPointer(qiPtr, typeof(QueryInterfaceFn));
                InitializeFn init = GetFunction<InitializeFn>(query, ID_NvAPI_Initialize);
                if (init == null || init() != NVAPI_OK)
                {
                    _initError = "Không khởi tạo được NVAPI.";
                    return false;
                }

                _getDisplayId = GetFunction<GetDisplayIdByDisplayNameFn>(query, ID_NvAPI_DISP_GetDisplayIdByDisplayName);
                _enumCustomDisplay = GetFunction<EnumCustomDisplayFn>(query, ID_NvAPI_DISP_EnumCustomDisplay);
                if (_getDisplayId == null || _enumCustomDisplay == null)
                {
                    _initError = "Driver NVIDIA quá cũ (thiếu hàm EnumCustomDisplay).";
                    return false;
                }

                _available = true;
                return true;
            }
            catch (Exception ex)
            {
                _initError = "Lỗi NVAPI: " + ex.Message;
                return false;
            }
        }

        private static T GetFunction<T>(QueryInterfaceFn query, uint id) where T : class
        {
            IntPtr p = query(id);
            if (p == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }

        /// <summary>
        /// Trả về các res custom NVIDIA của màn hình (tên GDI, vd "\\.\DISPLAY1").
        /// status: mô tả kết quả để hiện lên giao diện.
        /// </summary>
        public static List<Resolution> GetCustomResolutions(string gdiDeviceName, out string status)
        {
            List<Resolution> list = new List<Resolution>();
            if (!EnsureInitialized())
            {
                status = _initError;
                return list;
            }

            try
            {
                uint displayId;
                int r = _getDisplayId(gdiDeviceName, out displayId);
                if (r != NVAPI_OK)
                {
                    status = "Màn hình này không được nối với card NVIDIA (NVAPI " + r + ").";
                    return list;
                }

                int last = NVAPI_OK;
                for (uint i = 0; i < 256; i++)
                {
                    NV_CUSTOM_DISPLAY cd = new NV_CUSTOM_DISPLAY();
                    cd.version = NV_CUSTOM_DISPLAY_VER;
                    last = _enumCustomDisplay(displayId, i, ref cd);
                    if (last != NVAPI_OK) break;

                    int w = (int)(cd.width != 0 ? cd.width : cd.HVisible);
                    int h = (int)(cd.height != 0 ? cd.height : cd.VVisible);
                    int hz = cd.rr != 0 ? cd.rr : (int)Math.Round(cd.rrx1k / 1000.0);
                    if (w <= 0 || h <= 0) continue;

                    Resolution res = new Resolution(w, h, hz);
                    if (!list.Contains(res)) list.Add(res);
                }

                if (list.Count > 0)
                    status = "NVIDIA: đọc được " + list.Count + " res custom từ NVIDIA Control Panel.";
                else if (last == NVAPI_END_ENUMERATION)
                    status = "NVIDIA: chưa có res custom nào trong NVIDIA Control Panel cho màn hình này.";
                else
                    status = "NVIDIA: không đọc được danh sách res custom (NVAPI " + last + ").";
            }
            catch (Exception ex)
            {
                status = "Lỗi NVAPI: " + ex.Message;
            }
            return list;
        }
    }
}
