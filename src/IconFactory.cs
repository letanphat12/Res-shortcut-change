using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ResShortcut
{
    /// <summary>Vẽ icon khay: màn hình xanh dương = res bình thường, xanh lá = đang dùng res tùy chọn.</summary>
    internal static class IconFactory
    {
        private static readonly Color NormalColor = Color.FromArgb(0x1E, 0x88, 0xE5);
        private static readonly Color CustomColor = Color.FromArgb(0x76, 0xB9, 0x00);
        private static readonly Color StandColor = Color.FromArgb(0x60, 0x60, 0x60);

        public static Icon Create(bool customActive, int size)
        {
            if (size < 16) size = 16;
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    float u = size / 16f;

                    RectangleF screen = new RectangleF(0.5f * u, 1.5f * u, 15f * u, 10f * u);
                    using (GraphicsPath path = RoundedRect(screen, 1.5f * u))
                    using (SolidBrush fill = new SolidBrush(customActive ? CustomColor : NormalColor))
                    using (Pen border = new Pen(Color.FromArgb(0x30, 0x30, 0x30), Math.Max(1f, 0.8f * u)))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(border, path);
                    }

                    // Hai mũi tên ngang thể hiện "kéo giãn / đổi res".
                    using (Pen arrow = new Pen(Color.White, Math.Max(1.2f, 1.3f * u)))
                    {
                        arrow.StartCap = LineCap.Round;
                        arrow.EndCap = LineCap.Round;
                        float cy = 6.5f * u;
                        g.DrawLine(arrow, 3.5f * u, cy, 12.5f * u, cy);
                        g.DrawLine(arrow, 3.5f * u, cy, 5.5f * u, cy - 2f * u);
                        g.DrawLine(arrow, 3.5f * u, cy, 5.5f * u, cy + 2f * u);
                        g.DrawLine(arrow, 12.5f * u, cy, 10.5f * u, cy - 2f * u);
                        g.DrawLine(arrow, 12.5f * u, cy, 10.5f * u, cy + 2f * u);
                    }

                    using (SolidBrush stand = new SolidBrush(StandColor))
                    {
                        g.FillRectangle(stand, 6.5f * u, 11.5f * u, 3f * u, 2.5f * u);
                        g.FillRectangle(stand, 4f * u, 13.8f * u, 8f * u, 1.7f * u);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                        return (Icon)tmp.Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
