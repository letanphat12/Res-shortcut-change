using System;
using System.Drawing;
using System.Windows.Forms;

namespace ResShortcut
{
    /// <summary>
    /// Hộp thoại "Giữ độ phân giải này?" có đếm ngược – nếu màn hình đen / không hiển thị được,
    /// cứ chờ là tự quay lại res cũ (giống hộp thoại của Windows).
    /// </summary>
    internal sealed class ConfirmForm : Form
    {
        private readonly Timer _timer;
        private readonly Label _label;
        private readonly Resolution _res;
        private int _remaining;

        public ConfirmForm(Resolution res, int seconds)
        {
            _res = res;
            _remaining = seconds;

            Text = "ResShortcut";
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Font.Height / 2);

            int em = Font.Height;

            TableLayoutPanel root = new TableLayoutPanel();
            root.ColumnCount = 1;
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            root.Location = new Point(Padding.Left, Padding.Top);

            _label = new Label();
            _label.AutoSize = true;
            _label.MaximumSize = new Size(em * 24, 0);
            _label.Margin = new Padding(em / 2);
            root.Controls.Add(_label, 0, 0);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttons.Dock = DockStyle.Fill;
            buttons.WrapContents = false;

            Button revert = new Button();
            revert.Text = "Quay lại";
            revert.AutoSize = true;
            revert.MinimumSize = new Size(em * 6, 0);
            revert.DialogResult = DialogResult.No;

            Button keep = new Button();
            keep.Text = "Giữ res này";
            keep.AutoSize = true;
            keep.MinimumSize = new Size(em * 6, 0);
            keep.DialogResult = DialogResult.Yes;

            buttons.Controls.Add(revert);
            buttons.Controls.Add(keep);
            root.Controls.Add(buttons, 0, 1);

            Controls.Add(root);
            AcceptButton = revert;   // An toàn: Enter/Esc đều quay lại.
            CancelButton = revert;

            _timer = new Timer();
            _timer.Interval = 1000;
            _timer.Tick += OnTick;
            UpdateText();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            _remaining--;
            if (_remaining <= 0)
            {
                _timer.Stop();
                DialogResult = DialogResult.No;
                Close();
                return;
            }
            UpdateText();
        }

        private void UpdateText()
        {
            _label.Text = "Đã chuyển sang " + _res + ".\n\nGiữ độ phân giải này?\nTự động quay lại sau " + _remaining + " giây.";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
