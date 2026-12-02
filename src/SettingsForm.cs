using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ResShortcut
{
    internal sealed class SettingsForm : Form
    {
        private sealed class ModeItem
        {
            public readonly Resolution Res;
            public readonly bool IsNvCustom;
            public readonly bool Missing;

            public ModeItem(Resolution res, bool isNvCustom, bool missing)
            {
                Res = res;
                IsNvCustom = isNvCustom;
                Missing = missing;
            }

            public override string ToString()
            {
                string s = Res.ToString();
                if (IsNvCustom) s += Strings.TagNvCustom;
                if (Missing) s += Strings.TagMissing;
                return s;
            }
        }

        private readonly AppConfig _cfg;

        private ComboBox _cbDisplay;
        private ComboBox _cbNormal;
        private ComboBox _cbCustom;
        private ComboBox _cbScaling;
        private ComboBox _cbLanguage;
        private CheckBox _chkOnlyNv;
        private CheckBox _chkAutoStart;
        private CheckBox _chkRestore;
        private CheckBox _chkPersist;
        private CheckBox _chkNotify;
        private HotkeyBox _hkToggle;
        private HotkeyBox _hkCustom;
        private HotkeyBox _hkNormal;
        private Label _lblNvStatus;
        private Label _lblCurrent;
        private Font _boldFont;
        private bool _autoStartChecked;

        private List<Resolution> _modes = new List<Resolution>();
        private List<Resolution> _nvCustoms = new List<Resolution>();
        private bool _loading;

        // Kích thước layout (tính theo font hệ thống nên tự co giãn theo DPI).
        private int _em;
        private int _pad;
        private int _gap;
        private int _labelW;
        private int _fieldW;
        private int _extraW;
        private int _rowH;

        public AppConfig Result { get; private set; }

        public SettingsForm(AppConfig cfg, Icon icon)
        {
            _cfg = cfg.Clone();
            _autoStartChecked = AutoStart.IsEnabled();

            Text = Strings.SettingsTitle;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            if (icon != null) Icon = icon;

            BuildUi();
            LoadValues();
        }

        /// <summary>Đổi ngôn ngữ ngay lập tức khi người dùng chọn trong menu khay hoặc ô Ngôn ngữ.</summary>
        public void ApplyLanguage(AppLanguage lang)
        {
            if (_loading) return;
            CaptureToWorkingConfig();
            _cfg.Language = lang;
            Strings.Current = lang;
            RebuildUi();
        }

        private void CaptureToWorkingConfig()
        {
            DisplayInfo d = SelectedDisplay;
            if (d != null) _cfg.DisplayDevice = d.DeviceName;
            Resolution normal = SelectedRes(_cbNormal);
            if (normal != null) _cfg.NormalRes = normal;
            Resolution custom = SelectedRes(_cbCustom);
            if (custom != null) _cfg.CustomRes = custom;
            _cfg.Scaling = SelectedScaling;
            _cfg.OnlyNvidiaCustom = _chkOnlyNv.Checked;
            _cfg.RestoreOnExit = _chkRestore.Checked;
            _cfg.Persist = _chkPersist.Checked;
            _cfg.ShowNotifications = _chkNotify.Checked;
            _cfg.ToggleHotkey = _hkToggle.Value;
            _cfg.CustomHotkey = _hkCustom.Value;
            _cfg.NormalHotkey = _hkNormal.Value;
            _autoStartChecked = _chkAutoStart.Checked;
        }

        private void RebuildUi()
        {
            SuspendLayout();
            try
            {
                while (Controls.Count > 0)
                {
                    Control c = Controls[0];
                    Controls.RemoveAt(0);
                    c.Dispose();
                }
                if (_boldFont != null)
                {
                    _boldFont.Dispose();
                    _boldFont = null;
                }

                Text = Strings.SettingsTitle;
                BuildUi();
                LoadValues();
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        // ------------------------------------------------------------------ UI
        // Layout tự tính tọa độ (không dùng AutoSize lồng nhau) để hiển thị ổn định ở mọi DPI.

        private void BuildUi()
        {
            _em = Font.Height;
            _pad = Math.Max(8, _em * 2 / 3);
            _gap = Math.Max(4, _em / 3);

            // --- Tạo control
            _cbDisplay = NewCombo();
            _cbDisplay.SelectedIndexChanged += delegate { if (!_loading) ReloadModes(); };
            _lblNvStatus = NewHint();
            _lblNvStatus.AutoEllipsis = true;

            _lblCurrent = new Label();
            _boldFont = new Font(Font, FontStyle.Bold);
            _lblCurrent.Font = _boldFont;
            _lblCurrent.TextAlign = ContentAlignment.MiddleLeft;
            _lblCurrent.Text = "?";

            _cbNormal = NewCombo();
            Button btnCurrent = NewButton(Strings.BtnUseCurrent);
            btnCurrent.Click += delegate { SelectCurrentAsNormal(); };

            _cbCustom = NewCombo();
            Button btnTest = NewButton(Strings.BtnTest);
            btnTest.Click += delegate { TestCustom(); };

            _chkOnlyNv = NewCheck(Strings.ChkOnlyNv);
            _chkOnlyNv.CheckedChanged += delegate { if (!_loading) FillCustomCombo(SelectedRes(_cbCustom)); };

            _cbScaling = NewCombo();
            _cbScaling.Items.Add(Strings.ScalingKeep);
            _cbScaling.Items.Add(Strings.ScalingStretch);
            _cbScaling.Items.Add(Strings.ScalingCenter);

            Label resHint = NewHint();
            resHint.Text = Strings.ResHint;
            Button btnNvcp = NewButton(Strings.BtnOpenNvcp);
            btnNvcp.Click += delegate { OpenNvidiaControlPanel(); };
            Button btnRefresh = NewButton(Strings.BtnRefresh);
            btnRefresh.Click += delegate { ReloadModes(); };

            _hkToggle = new HotkeyBox();
            _hkCustom = new HotkeyBox();
            _hkNormal = new HotkeyBox();
            foreach (HotkeyBox h in new HotkeyBox[] { _hkToggle, _hkCustom, _hkNormal }) h.Font = Font;
            Label keyHint = NewHint();
            keyHint.Text = Strings.KeyHint;

            _cbLanguage = NewCombo();
            _cbLanguage.Items.Add(Strings.LanguageDisplayName(AppLanguage.Vi));
            _cbLanguage.Items.Add(Strings.LanguageDisplayName(AppLanguage.En));
            _cbLanguage.Items.Add(Strings.LanguageDisplayName(AppLanguage.Zh));
            _cbLanguage.SelectedIndexChanged += delegate
            {
                if (_loading || _cbLanguage.SelectedIndex < 0) return;
                AppLanguage next = (AppLanguage)_cbLanguage.SelectedIndex;
                if (next == _cfg.Language) return;
                // Trì hoãn rebuild sang vòng message kế tiếp để không Dispose chính ComboBox đang phát sự kiện.
                if (IsHandleCreated)
                    BeginInvoke(new MethodInvoker(delegate { if (!IsDisposed) ApplyLanguage(next); }));
                else
                    ApplyLanguage(next);
            };

            _chkAutoStart = NewCheck(Strings.ChkAutoStart);
            _chkRestore = NewCheck(Strings.ChkRestoreOnExit);
            _chkPersist = NewCheck(Strings.ChkPersist);
            _chkNotify = NewCheck(Strings.ChkNotify);

            Button btnSave = NewButton(Strings.BtnSave);
            btnSave.Click += delegate { SaveAndClose(); };
            Button btnCancel = NewButton(Strings.BtnCancel);
            // Form mở dạng modeless (Show) nên phải tự Close – DialogResult không tự đóng form.
            btnCancel.Click += delegate { Close(); };

            // --- Kích thước cột
            string[] rowLabels =
            {
                Strings.LblDisplay, Strings.LblCurrent, Strings.LblNormalRes, Strings.LblCustomRes, Strings.LblScaling,
                Strings.LblHkToggle, Strings.LblHkCustom, Strings.LblHkNormal, Strings.LblLanguage
            };
            _labelW = 0;
            foreach (string s in rowLabels) _labelW = Math.Max(_labelW, TextWidth(s));
            _labelW += _gap * 2;
            _fieldW = _em * 20;
            _extraW = Math.Max(TextWidth(btnCurrent.Text), TextWidth(btnTest.Text)) + _em * 2;
            _rowH = Math.Max(_cbNormal.Height, _hkToggle.Height) + 2;

            int minInnerW = _labelW + _fieldW + _gap + _extraW;
            foreach (CheckBox c in new CheckBox[] { _chkAutoStart, _chkRestore, _chkPersist, _chkNotify })
                minInnerW = Math.Max(minInnerW, c.PreferredSize.Width + _gap);
            minInnerW = Math.Max(minInnerW, _labelW + _chkOnlyNv.PreferredSize.Width + _gap);
            int innerW = minInnerW;
            int groupW = innerW + _pad * 2;
            int wideW = innerW - _labelW;   // ô trải dài qua cột nút

            foreach (Button b in new Button[] { btnCurrent, btnTest, btnNvcp, btnRefresh, btnSave, btnCancel })
                b.Height = _rowH + 2;
            _hkToggle.Width = _hkCustom.Width = _hkNormal.Width = _fieldW;

            int y = _pad;

            // --- Nhóm: Màn hình
            GroupBox gDisplay = NewGroup(Strings.GrpDisplay, y, groupW);
            int gy = GroupFirstRow();
            gy = Row(gDisplay, gy, Strings.LblDisplay, _cbDisplay, wideW, null);
            _lblNvStatus.Bounds = new Rectangle(_pad + _labelW, gy, wideW, TextHeight("A\nB", wideW));
            gDisplay.Controls.Add(_lblNvStatus);
            gy = _lblNvStatus.Bottom + _gap;
            y = EndGroup(gDisplay, gy);

            // --- Nhóm: Độ phân giải
            GroupBox gRes = NewGroup(Strings.GrpResolution, y, groupW);
            gy = GroupFirstRow();
            gy = Row(gRes, gy, Strings.LblCurrent, _lblCurrent, wideW, null);
            gy = Row(gRes, gy, Strings.LblNormalRes, _cbNormal, _fieldW, btnCurrent);
            gy = Row(gRes, gy, Strings.LblCustomRes, _cbCustom, _fieldW, btnTest);
            gy = Row(gRes, gy, null, _chkOnlyNv, wideW, null);
            gy = Row(gRes, gy, Strings.LblScaling, _cbScaling, _fieldW, null);
            gy = FullWidth(gRes, gy, resHint, innerW);
            btnNvcp.Width = TextWidth(btnNvcp.Text) + _em * 2;
            btnRefresh.Width = TextWidth(btnRefresh.Text) + _em * 2;
            btnNvcp.Location = new Point(_pad, gy);
            btnRefresh.Location = new Point(btnNvcp.Right + _gap, gy);
            gRes.Controls.Add(btnNvcp);
            gRes.Controls.Add(btnRefresh);
            gy = btnNvcp.Bottom + _gap;
            y = EndGroup(gRes, gy);

            // --- Nhóm: Phím tắt
            GroupBox gKeys = NewGroup(Strings.GrpHotkeys, y, groupW);
            gy = GroupFirstRow();
            gy = Row(gKeys, gy, Strings.LblHkToggle, _hkToggle, _fieldW, null);
            gy = Row(gKeys, gy, Strings.LblHkCustom, _hkCustom, _fieldW, null);
            gy = Row(gKeys, gy, Strings.LblHkNormal, _hkNormal, _fieldW, null);
            gy = FullWidth(gKeys, gy, keyHint, innerW);
            y = EndGroup(gKeys, gy);

            // --- Nhóm: Tùy chọn
            GroupBox gOpts = NewGroup(Strings.GrpOptions, y, groupW);
            gy = GroupFirstRow();
            gy = Row(gOpts, gy, Strings.LblLanguage, _cbLanguage, _fieldW, null);
            foreach (CheckBox c in new CheckBox[] { _chkAutoStart, _chkRestore, _chkPersist, _chkNotify })
            {
                c.Location = new Point(_pad, gy);
                gOpts.Controls.Add(c);
                gy = c.Bottom + _gap / 2;
            }
            y = EndGroup(gOpts, gy + _gap);

            // --- Nút Lưu / Hủy
            int bw = Math.Max(TextWidth(btnCancel.Text), TextWidth(btnSave.Text)) + _em * 4;
            btnCancel.Bounds = new Rectangle(_pad + groupW - bw, y, bw, btnCancel.Height);
            btnSave.Bounds = new Rectangle(btnCancel.Left - _gap - bw, y, bw, btnSave.Height);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);

            ClientSize = new Size(groupW + _pad * 2, btnCancel.Bottom + _pad);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private int TextWidth(string text)
        {
            return TextRenderer.MeasureText(text, Font).Width;
        }

        private int TextHeight(string text, int width)
        {
            return TextRenderer.MeasureText(text, Font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
        }

        private GroupBox NewGroup(string title, int y, int width)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.Font = Font;
            g.Location = new Point(_pad, y);
            g.Width = width;
            Controls.Add(g);
            return g;
        }

        private int GroupFirstRow()
        {
            return _em + _gap;
        }

        private int EndGroup(GroupBox g, int contentBottom)
        {
            g.Height = contentBottom + _gap;
            return g.Bottom + _gap * 2;
        }

        /// <summary>Một dòng: [nhãn] [ô chính] [nút phụ]. Trả về y của dòng kế tiếp.</summary>
        private int Row(Control parent, int y, string label, Control field, int fieldWidth, Control extra)
        {
            int h = _rowH;
            if (field is CheckBox) h = Math.Max(h, field.PreferredSize.Height);
            if (extra != null) h = Math.Max(h, extra.Height);

            if (label != null)
            {
                Label l = new Label();
                l.Text = label;
                l.Font = Font;
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.Bounds = new Rectangle(_pad, y, _labelW, h);
                parent.Controls.Add(l);
            }

            int fh = field is ComboBox || field is TextBox ? field.Height : h;
            if (field is CheckBox) fh = field.PreferredSize.Height;
            field.Bounds = new Rectangle(_pad + _labelW, y + (h - fh) / 2, fieldWidth, fh);
            parent.Controls.Add(field);

            if (extra != null)
            {
                extra.Bounds = new Rectangle(_pad + _labelW + _fieldW + _gap, y + (h - extra.Height) / 2, _extraW, extra.Height);
                parent.Controls.Add(extra);
            }
            return y + h + _gap;
        }

        private int FullWidth(Control parent, int y, Label label, int width)
        {
            label.Bounds = new Rectangle(_pad, y, width, TextHeight(label.Text, width));
            parent.Controls.Add(label);
            return label.Bottom + _gap;
        }

        private Label NewHint()
        {
            Label l = new Label();
            l.Font = Font;
            l.ForeColor = SystemColors.GrayText;
            return l;
        }

        private ComboBox NewCombo()
        {
            ComboBox c = new ComboBox();
            c.Font = Font;
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.MaxDropDownItems = 20;
            return c;
        }

        private Button NewButton(string text)
        {
            Button b = new Button();
            b.Font = Font;
            b.Text = text;
            b.UseVisualStyleBackColor = true;
            return b;
        }

        private CheckBox NewCheck(string text)
        {
            CheckBox c = new CheckBox();
            c.Font = Font;
            c.Text = text;
            c.AutoSize = true;
            return c;
        }

        // ---------------------------------------------------------------- Data

        private void LoadValues()
        {
            _loading = true;
            try
            {
                List<DisplayInfo> displays = DisplayManager.GetDisplays();
                DisplayInfo selected = DisplayManager.FindDisplay(_cfg.DisplayDevice);
                _cbDisplay.Items.Clear();
                foreach (DisplayInfo d in displays)
                {
                    _cbDisplay.Items.Add(d);
                    if (selected != null && d.DeviceName == selected.DeviceName) _cbDisplay.SelectedItem = d;
                }
                if (_cbDisplay.SelectedIndex < 0 && _cbDisplay.Items.Count > 0) _cbDisplay.SelectedIndex = 0;

                _cbScaling.SelectedIndex = (int)_cfg.Scaling;
                _cbLanguage.SelectedIndex = (int)_cfg.Language;
                _chkOnlyNv.Checked = _cfg.OnlyNvidiaCustom;
                _chkAutoStart.Checked = _autoStartChecked;
                _chkRestore.Checked = _cfg.RestoreOnExit;
                _chkPersist.Checked = _cfg.Persist;
                _chkNotify.Checked = _cfg.ShowNotifications;
                _hkToggle.Value = _cfg.ToggleHotkey;
                _hkCustom.Value = _cfg.CustomHotkey;
                _hkNormal.Value = _cfg.NormalHotkey;
            }
            finally
            {
                _loading = false;
            }
            ReloadModes();
        }

        private DisplayInfo SelectedDisplay
        {
            get { return _cbDisplay.SelectedItem as DisplayInfo; }
        }

        private static Resolution SelectedRes(ComboBox combo)
        {
            ModeItem item = combo.SelectedItem as ModeItem;
            return item == null ? null : item.Res;
        }

        private bool IsNvCustom(Resolution r)
        {
            foreach (Resolution nv in _nvCustoms)
                if (nv.RoughlyEquals(r)) return true;
            return false;
        }

        private void ReloadModes()
        {
            Resolution prevNormal = SelectedRes(_cbNormal) ?? _cfg.NormalRes;
            Resolution prevCustom = SelectedRes(_cbCustom) ?? _cfg.CustomRes;

            DisplayInfo d = SelectedDisplay;
            if (d == null)
            {
                _modes = new List<Resolution>();
                _nvCustoms = new List<Resolution>();
                _lblNvStatus.Text = Strings.ErrNoDisplayAny;
                _lblCurrent.Text = "?";
                FillCombo(_cbNormal, new List<ModeItem>(), null);
                FillCombo(_cbCustom, new List<ModeItem>(), null);
                return;
            }

            _modes = DisplayManager.GetModes(d.DeviceName);
            string status;
            _nvCustoms = NvApi.GetCustomResolutions(d.DeviceName, out status);
            if (!d.IsNvidia && _nvCustoms.Count == 0)
                status = Strings.NonNvidiaStatus(d.AdapterName);
            _lblNvStatus.Text = status;
            _chkOnlyNv.Enabled = _nvCustoms.Count > 0;

            Resolution current = UpdateCurrentLabel();
            FillCombo(_cbNormal, BuildItems(false), prevNormal ?? current);
            FillCustomCombo(prevCustom);
        }

        private Resolution UpdateCurrentLabel()
        {
            DisplayInfo d = SelectedDisplay;
            Resolution current = d == null ? null : DisplayManager.GetCurrent(d.DeviceName);
            _lblCurrent.Text = current == null ? "?" : current.ToString();
            return current;
        }

        private List<ModeItem> BuildItems(bool onlyNv)
        {
            List<ModeItem> items = new List<ModeItem>();
            foreach (Resolution m in _modes)
            {
                bool nv = IsNvCustom(m);
                if (!onlyNv || nv) items.Add(new ModeItem(m, nv, false));
            }

            // Res custom NVIDIA mà Windows chưa liệt kê – vẫn cho chọn, khi chuyển sẽ được kiểm tra.
            foreach (Resolution nv in _nvCustoms)
            {
                bool listed = false;
                foreach (Resolution m in _modes)
                    if (nv.RoughlyEquals(m)) { listed = true; break; }
                if (!listed) items.Add(new ModeItem(nv, true, false));
            }
            return items;
        }

        private void FillCustomCombo(Resolution preferred)
        {
            bool onlyNv = _chkOnlyNv.Checked && _nvCustoms.Count > 0;
            List<ModeItem> items = BuildItems(onlyNv);
            // Res custom NVIDIA lên đầu danh sách.
            items.Sort(delegate(ModeItem a, ModeItem b)
            {
                if (a.IsNvCustom != b.IsNvCustom) return a.IsNvCustom ? -1 : 1;
                return DisplayManager.CompareDescending(a.Res, b.Res);
            });
            FillCombo(_cbCustom, items, preferred);
        }

        private static void FillCombo(ComboBox combo, List<ModeItem> items, Resolution preferred)
        {
            combo.BeginUpdate();
            try
            {
                combo.Items.Clear();
                foreach (ModeItem item in items) combo.Items.Add(item);

                int index = FindIndex(combo, preferred);
                if (index < 0 && preferred != null)
                {
                    combo.Items.Insert(0, new ModeItem(preferred, false, true));
                    index = 0;
                }
                if (index < 0 && combo.Items.Count > 0) index = 0;
                combo.SelectedIndex = index;
            }
            finally
            {
                combo.EndUpdate();
            }
        }

        private static int FindIndex(ComboBox combo, Resolution res)
        {
            if (res == null) return -1;
            for (int i = 0; i < combo.Items.Count; i++)
                if (((ModeItem)combo.Items[i]).Res.Equals(res)) return i;
            // Cấu hình không ghi Hz -> lấy mode cùng kích thước có Hz cao nhất (danh sách đã sắp giảm dần).
            if (!res.HasFrequency)
            {
                for (int i = 0; i < combo.Items.Count; i++)
                    if (((ModeItem)combo.Items[i]).Res.SameSize(res)) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------- Actions

        private void SelectCurrentAsNormal()
        {
            Resolution current = UpdateCurrentLabel();
            if (current == null) return;
            int index = FindIndex(_cbNormal, current);
            if (index >= 0) _cbNormal.SelectedIndex = index;
            else FillCombo(_cbNormal, BuildItems(false), current);
        }

        private ScalingMode SelectedScaling
        {
            get { return _cbScaling.SelectedIndex < 0 ? ScalingMode.Keep : (ScalingMode)_cbScaling.SelectedIndex; }
        }

        private void TestCustom()
        {
            DisplayInfo d = SelectedDisplay;
            Resolution target = SelectedRes(_cbCustom);
            if (d == null || target == null)
            {
                MessageBox.Show(this, Strings.MsgSelectCustomFirst, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Resolution before = DisplayManager.GetCurrent(d.DeviceName);
            Resolution applied;
            string error = DisplayManager.Apply(d.DeviceName, target, SelectedScaling, false, out applied);
            if (error != null)
            {
                UpdateCurrentLabel();
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            bool keep;
            using (ConfirmForm confirm = new ConfirmForm(applied ?? target, 15))
                keep = confirm.ShowDialog(this) == DialogResult.Yes;

            if (!keep && before != null)
            {
                Resolution reverted;
                string revertError = DisplayManager.Apply(d.DeviceName, before, ScalingMode.Keep, false, out reverted);
                if (revertError != null)
                    MessageBox.Show(this, revertError, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateCurrentLabel();
        }

        private void OpenNvidiaControlPanel()
        {
            string[] exePaths =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    @"NVIDIA Corporation\Control Panel Client\nvcplui.exe"),
                Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? string.Empty,
                    @"NVIDIA Corporation\Control Panel Client\nvcplui.exe")
            };

            try
            {
                foreach (string exe in exePaths)
                {
                    if (exe.Length > 0 && File.Exists(exe))
                    {
                        Process.Start(exe);
                        return;
                    }
                }
                // Driver DCH: NVIDIA Control Panel là app Microsoft Store.
                Process.Start("explorer.exe",
                    @"shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.MsgOpenNvcpFailed(ex.Message),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static bool IsSafeStandaloneKey(Keys key)
        {
            if (key >= Keys.F1 && key <= Keys.F24) return true;
            switch (key)
            {
                case Keys.Pause:
                case Keys.Scroll:
                case Keys.Insert:
                case Keys.NumLock:
                case Keys.BrowserBack:
                case Keys.BrowserForward:
                case Keys.BrowserHome:
                case Keys.LaunchApplication1:
                case Keys.LaunchApplication2:
                case Keys.MediaNextTrack:
                case Keys.MediaPreviousTrack:
                case Keys.MediaPlayPause:
                case Keys.MediaStop:
                    return true;
                default:
                    return false;
            }
        }

        private void SaveAndClose()
        {
            DisplayInfo d = SelectedDisplay;
            Resolution normal = SelectedRes(_cbNormal);
            Resolution custom = SelectedRes(_cbCustom);

            if (d == null)
            {
                MessageBox.Show(this, Strings.ErrNoDisplayAny, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (normal == null || custom == null)
            {
                MessageBox.Show(this, Strings.MsgSelectBothRes, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (normal.Equals(custom))
            {
                MessageBox.Show(this, Strings.MsgSameRes, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            HotkeyBox[] boxes = { _hkToggle, _hkCustom, _hkNormal };
            List<Hotkey> used = new List<Hotkey>();
            foreach (HotkeyBox box in boxes)
            {
                Hotkey hk = box.Value;
                if (hk.IsEmpty) continue;
                if (used.Contains(hk))
                {
                    MessageBox.Show(this, Strings.MsgDuplicateHotkey(hk), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    box.Focus();
                    return;
                }
                used.Add(hk);

                if (hk.Modifiers == 0 && !IsSafeStandaloneKey((Keys)hk.Key))
                {
                    DialogResult answer = MessageBox.Show(this, Strings.MsgStandaloneKeyWarning(hk),
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                    if (answer != DialogResult.Yes)
                    {
                        box.Focus();
                        return;
                    }
                }
            }
            if (used.Count == 0)
            {
                DialogResult answer = MessageBox.Show(this, Strings.MsgNoHotkeyWarning,
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) return;
            }

            try
            {
                if (_chkAutoStart.Checked != AutoStart.IsEnabled()) AutoStart.Set(_chkAutoStart.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.MsgAutoStartFailed(ex.Message), Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            _cfg.DisplayDevice = d.DeviceName;
            _cfg.NormalRes = normal;
            _cfg.CustomRes = custom;
            _cfg.Scaling = SelectedScaling;
            _cfg.Language = _cbLanguage.SelectedIndex < 0 ? AppLanguage.Vi : (AppLanguage)_cbLanguage.SelectedIndex;
            _cfg.OnlyNvidiaCustom = _chkOnlyNv.Checked;
            _cfg.RestoreOnExit = _chkRestore.Checked;
            _cfg.Persist = _chkPersist.Checked;
            _cfg.ShowNotifications = _chkNotify.Checked;
            _cfg.ToggleHotkey = _hkToggle.Value;
            _cfg.CustomHotkey = _hkCustom.Value;
            _cfg.NormalHotkey = _hkNormal.Value;

            Result = _cfg;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _boldFont != null)
            {
                _boldFont.Dispose();
                _boldFont = null;
            }
            base.Dispose(disposing);
        }
    }
}
