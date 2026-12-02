using System;
using System.Globalization;

namespace ResShortcut
{
    /// <summary>
    /// Một độ phân giải: Rộng x Cao @ Tần số quét (Hz).
    /// Frequency &lt;= 1 nghĩa là "chọn Hz cao nhất có sẵn".
    /// </summary>
    internal sealed class Resolution : IEquatable<Resolution>
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int Frequency;

        public Resolution(int width, int height, int frequency)
        {
            Width = width;
            Height = height;
            Frequency = frequency < 0 ? 0 : frequency;
        }

        public bool HasFrequency
        {
            get { return Frequency > 1; }
        }

        public bool SameSize(Resolution other)
        {
            return other != null && other.Width == Width && other.Height == Height;
        }

        /// <summary>So khớp lỏng (Hz lệch tối đa 1, vd 59 vs 60) – dùng để gắn nhãn res custom NVIDIA.</summary>
        public bool RoughlyEquals(Resolution other)
        {
            if (!SameSize(other)) return false;
            if (!HasFrequency || !other.HasFrequency) return true;
            return Math.Abs(other.Frequency - Frequency) <= 1;
        }

        public override string ToString()
        {
            return HasFrequency
                ? string.Format(CultureInfo.InvariantCulture, "{0} x {1} @ {2} Hz", Width, Height, Frequency)
                : string.Format(CultureInfo.InvariantCulture, "{0} x {1}", Width, Height);
        }

        public string ToShortString()
        {
            return HasFrequency
                ? string.Format(CultureInfo.InvariantCulture, "{0}x{1}@{2}Hz", Width, Height, Frequency)
                : string.Format(CultureInfo.InvariantCulture, "{0}x{1}", Width, Height);
        }

        /// <summary>Dạng lưu file cấu hình: "1440x1080@144" hoặc "1440x1080".</summary>
        public string Serialize()
        {
            return HasFrequency
                ? string.Format(CultureInfo.InvariantCulture, "{0}x{1}@{2}", Width, Height, Frequency)
                : string.Format(CultureInfo.InvariantCulture, "{0}x{1}", Width, Height);
        }

        /// <summary>Đọc "1440x1080", "1440x1080@144", "1440 x 1080 @ 144 Hz". Trả về null nếu sai định dạng.</summary>
        public static Resolution Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string s = text.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace("hz", string.Empty);
            if (s.Length == 0) return null;

            int freq = 0;
            int at = s.IndexOf('@');
            if (at >= 0)
            {
                if (!int.TryParse(s.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out freq)) return null;
                s = s.Substring(0, at);
            }

            string[] parts = s.Split('x', '*');
            int w, h;
            if (parts.Length != 2) return null;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out w)) return null;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return null;
            if (w <= 0 || h <= 0 || w > 32768 || h > 32768 || freq < 0 || freq > 2000) return null;
            return new Resolution(w, h, freq);
        }

        public bool Equals(Resolution other)
        {
            if (ReferenceEquals(other, null)) return false;
            return Width == other.Width && Height == other.Height &&
                   (HasFrequency ? Frequency : 0) == (other.HasFrequency ? other.Frequency : 0);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Resolution);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Width * 397) ^ (Height * 31) ^ (HasFrequency ? Frequency : 0);
            }
        }
    }
}
