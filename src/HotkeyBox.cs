using System;
using System.Drawing;
using System.Windows.Forms;

namespace ResShortcut
{
    /// <summary>Ô nhập phím tắt: bấm tổ hợp phím để gán, Backspace/Delete/Esc để xóa.</summary>
    internal sealed class HotkeyBox : TextBox
    {
        private Hotkey _value;

        public event EventHandler ValueChanged;

        public HotkeyBox()
        {
            ReadOnly = true;
            BackColor = SystemColors.Window;
            ShortcutsEnabled = false;
            Cursor = Cursors.Hand;
            TextAlign = HorizontalAlignment.Center;
            Text = Strings.HotkeyEmpty;
        }

        public Hotkey Value
        {
            get { return _value; }
            set
            {
                _value = value;
                Text = value.IsEmpty ? Strings.HotkeyEmpty : value.ToString();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public void RefreshText()
        {
            Text = _value.IsEmpty ? Strings.HotkeyEmpty : _value.ToString();
        }

        private static int CurrentModifiers(KeyEventArgs e)
        {
            int mods = 0;
            if (e.Control) mods |= Hotkey.MOD_CONTROL;
            if (e.Alt) mods |= Hotkey.MOD_ALT;
            if (e.Shift) mods |= Hotkey.MOD_SHIFT;
            if ((NativeMethods.GetKeyState((int)Keys.LWin) & 0x8000) != 0 ||
                (NativeMethods.GetKeyState((int)Keys.RWin) & 0x8000) != 0)
                mods |= Hotkey.MOD_WIN;
            return mods;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            // Để Tab / Shift+Tab chuyển ô như bình thường, còn lại bắt hết (kể cả Enter, Esc, Alt+...).
            Keys key = keyData & Keys.KeyCode;
            Keys mods = keyData & Keys.Modifiers;
            if (key == Keys.Tab && (mods == Keys.None || mods == Keys.Shift)) return false;
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            Keys mods = keyData & Keys.Modifiers;
            if (key == Keys.Tab && (mods == Keys.None || mods == Keys.Shift))
                return base.ProcessCmdKey(ref msg, keyData);
            // Không cho form xử lý (Enter = Lưu, Esc = Hủy, Alt = menu...) khi đang gán phím.
            return false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys key = e.KeyCode;
            int mods = CurrentModifiers(e);

            if (mods == 0 && (key == Keys.Back || key == Keys.Delete || key == Keys.Escape))
            {
                Value = Hotkey.Empty;
                return;
            }

            if (Hotkey.IsModifierKey(key))
            {
                Text = Hotkey.ModifiersToString(mods) + " + ...";
                return;
            }

            Value = new Hotkey(mods, (int)key);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            // Nhả phím modifier mà chưa bấm phím chính -> hiện lại giá trị cũ.
            if (Hotkey.IsModifierKey(e.KeyCode) && CurrentModifiers(e) == 0)
                Text = _value.IsEmpty ? Strings.HotkeyEmpty : _value.ToString();
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            Text = _value.IsEmpty ? Strings.HotkeyEmpty : _value.ToString();
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            e.Handled = true;
        }
    }
}
