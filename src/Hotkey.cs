using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace ResShortcut
{
    /// <summary>Tổ hợp phím tắt toàn cục (modifier theo chuẩn RegisterHotKey + mã phím ảo).</summary>
    internal struct Hotkey : IEquatable<Hotkey>
    {
        public const int MOD_ALT = 0x1;
        public const int MOD_CONTROL = 0x2;
        public const int MOD_SHIFT = 0x4;
        public const int MOD_WIN = 0x8;

        public readonly int Modifiers;
        public readonly int Key;

        public Hotkey(int modifiers, int key)
        {
            Modifiers = modifiers & (MOD_ALT | MOD_CONTROL | MOD_SHIFT | MOD_WIN);
            Key = key;
        }

        public static Hotkey Empty
        {
            get { return new Hotkey(0, 0); }
        }

        public bool IsEmpty
        {
            get { return Key == 0; }
        }

        public override string ToString()
        {
            if (IsEmpty) return string.Empty;
            string mods = ModifiersToString(Modifiers);
            string key = KeyName((Keys)Key);
            return mods.Length > 0 ? mods + " + " + key : key;
        }

        public static string ModifiersToString(int modifiers)
        {
            List<string> parts = new List<string>();
            if ((modifiers & MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((modifiers & MOD_ALT) != 0) parts.Add("Alt");
            if ((modifiers & MOD_SHIFT) != 0) parts.Add("Shift");
            if ((modifiers & MOD_WIN) != 0) parts.Add("Win");
            return string.Join(" + ", parts.ToArray());
        }

        /// <summary>Dạng lưu: "modifiers,vk" (vd "3,119" = Ctrl+Alt+F8). Chuỗi rỗng = không có.</summary>
        public string Serialize()
        {
            if (IsEmpty) return string.Empty;
            return Modifiers.ToString(CultureInfo.InvariantCulture) + "," + Key.ToString(CultureInfo.InvariantCulture);
        }

        public static Hotkey Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return Empty;
            string[] parts = text.Split(',');
            int mods, key;
            if (parts.Length != 2) return Empty;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mods)) return Empty;
            if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out key)) return Empty;
            if (key <= 0 || key > 0xFE) return Empty;
            return new Hotkey(mods, key);
        }

        public static bool IsModifierKey(Keys key)
        {
            switch (key)
            {
                case Keys.ControlKey:
                case Keys.LControlKey:
                case Keys.RControlKey:
                case Keys.ShiftKey:
                case Keys.LShiftKey:
                case Keys.RShiftKey:
                case Keys.Menu:
                case Keys.LMenu:
                case Keys.RMenu:
                case Keys.LWin:
                case Keys.RWin:
                    return true;
                default:
                    return false;
            }
        }

        public static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)(key - Keys.D0)).ToString(CultureInfo.InvariantCulture);
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "Num " + (int)(key - Keys.NumPad0);
            switch (key)
            {
                case Keys.Multiply: return "Num *";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num .";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Capital: return "CapsLock";
                case Keys.Next: return "PageDown";
                case Keys.Prior: return "PageUp";
                case Keys.Snapshot: return "PrintScreen";
                case Keys.Scroll: return "ScrollLock";
                case Keys.Oemtilde: return "`";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemPipe: return "\\";
                case Keys.OemSemicolon: return ";";
                case Keys.OemQuotes: return "'";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.OemBackslash: return "\\ (102)";
                default: return key.ToString();
            }
        }

        public bool Equals(Hotkey other)
        {
            return Modifiers == other.Modifiers && Key == other.Key;
        }

        public override bool Equals(object obj)
        {
            return obj is Hotkey && Equals((Hotkey)obj);
        }

        public override int GetHashCode()
        {
            return (Modifiers << 16) ^ Key;
        }
    }
}
