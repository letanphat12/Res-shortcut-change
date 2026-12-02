using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ResShortcut
{
    /// <summary>
    /// Cửa sổ ẩn nhận WM_HOTKEY (phím tắt toàn cục) và thông điệp "mở cài đặt" từ instance thứ hai.
    /// Là cửa sổ top-level ẩn (không phải message-only) để nhận được HWND_BROADCAST.
    /// </summary>
    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        public static readonly int WM_SHOW_SETTINGS = NativeMethods.RegisterWindowMessage("ResShortcut.ShowSettings");

        private readonly List<int> _registered = new List<int>();

        public event Action<int> HotkeyPressed;
        public event EventHandler ShowSettingsRequested;

        public MessageWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "ResShortcut.MessageWindow";
            CreateHandle(cp);
        }

        /// <summary>Đăng ký phím tắt. Trả về false nếu phím đang bị ứng dụng khác chiếm.</summary>
        public bool Register(int id, Hotkey hotkey)
        {
            if (hotkey.IsEmpty) return true;
            uint mods = (uint)(hotkey.Modifiers | NativeMethods.MOD_NOREPEAT);
            if (!NativeMethods.RegisterHotKey(Handle, id, mods, (uint)hotkey.Key)) return false;
            _registered.Add(id);
            return true;
        }

        public void UnregisterAll()
        {
            foreach (int id in _registered)
                NativeMethods.UnregisterHotKey(Handle, id);
            _registered.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                if (HotkeyPressed != null) HotkeyPressed(m.WParam.ToInt32());
                return;
            }
            if (WM_SHOW_SETTINGS != 0 && m.Msg == WM_SHOW_SETTINGS)
            {
                if (ShowSettingsRequested != null) ShowSettingsRequested(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                UnregisterAll();
                DestroyHandle();
            }
        }
    }
}
