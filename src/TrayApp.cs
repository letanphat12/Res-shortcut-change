using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ResShortcut
{
    /// <summary>App chạy nền ở khay hệ thống: giữ phím tắt, icon trạng thái, menu chuột phải.</summary>
    internal sealed class TrayApp : ApplicationContext
    {
        private const int HK_TOGGLE = 1;
        private const int HK_CUSTOM = 2;
        private const int HK_NORMAL = 3;
        private const int HotkeyCooldownMs = 600;

        private AppConfig _cfg;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _miStatus;
        private readonly ToolStripMenuItem _miToggle;
        private readonly ToolStripMenuItem _miCustom;
        private readonly ToolStripMenuItem _miNormal;
        private readonly ToolStripMenuItem _miLanguage;
        private readonly ToolStripMenuItem _miLangVi;
        private readonly ToolStripMenuItem _miLangEn;
        private readonly ToolStripMenuItem _miLangZh;
        private readonly ToolStripMenuItem _miSettings;
        private readonly ToolStripMenuItem _miExit;
        private readonly MessageWindow _window;
        private readonly Icon _iconNormal;
        private readonly Icon _iconCustom;
        private readonly Icon _appIcon;
        private readonly Font _boldMenuFont;
        private readonly SynchronizationContext _sync;
        private SettingsForm _settings;
        private Resolution _current;
        private bool _customActive;
        private bool _switching;
        private bool _hasSwitched;
        private int _lastSwitchTick;
        private bool _exiting;
        private bool _cleanedUp;

        public TrayApp(AppConfig cfg, bool startedWithWindows)
        {
            _cfg = cfg;

            int traySize = SystemInformation.SmallIconSize.Width;
            _iconNormal = IconFactory.Create(false, traySize);
            _iconCustom = IconFactory.Create(true, traySize);
            _appIcon = LoadAppIcon();

            _menu = new ContextMenuStrip();
            _miStatus = new ToolStripMenuItem(Strings.MenuCurrent("?"));
            _miStatus.Enabled = false;
            _miToggle = new ToolStripMenuItem(Strings.MenuToggle, null, delegate { DoSwitch(SwitchAction.Toggle); });
            _miCustom = new ToolStripMenuItem(Strings.MenuCustom, null, delegate { DoSwitch(SwitchAction.Custom); });
            _miNormal = new ToolStripMenuItem(Strings.MenuNormal, null, delegate { DoSwitch(SwitchAction.Normal); });

            _miLangVi = new ToolStripMenuItem(Strings.LanguageDisplayName(AppLanguage.Vi), null, delegate { ChangeLanguage(AppLanguage.Vi); });
            _miLangEn = new ToolStripMenuItem(Strings.LanguageDisplayName(AppLanguage.En), null, delegate { ChangeLanguage(AppLanguage.En); });
            _miLangZh = new ToolStripMenuItem(Strings.LanguageDisplayName(AppLanguage.Zh), null, delegate { ChangeLanguage(AppLanguage.Zh); });
            _miLanguage = new ToolStripMenuItem(Strings.MenuLanguage);
            _miLanguage.DropDownItems.AddRange(new ToolStripItem[] { _miLangVi, _miLangEn, _miLangZh });

            _miSettings = new ToolStripMenuItem(Strings.MenuSettings, null, delegate { ShowSettings(); });
            _boldMenuFont = new Font(_miSettings.Font, FontStyle.Bold);
            _miSettings.Font = _boldMenuFont;
            _miExit = new ToolStripMenuItem(Strings.MenuExit, null, delegate { ExitApp(); });
            _menu.Items.AddRange(new ToolStripItem[]
            {
                _miStatus, new ToolStripSeparator(),
                _miToggle, _miCustom, _miNormal, new ToolStripSeparator(),
                _miLanguage, _miSettings, _miExit
            });
            _menu.Opening += delegate { UpdateMenu(); };

            if (!(SynchronizationContext.Current is WindowsFormsSynchronizationContext))
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            _sync = SynchronizationContext.Current;

            _tray = new NotifyIcon();
            _tray.Icon = _iconNormal;
            _tray.Text = "ResShortcut";
            _tray.ContextMenuStrip = _menu;
            _tray.DoubleClick += delegate { ShowSettings(); };
            _tray.Visible = true;

            _window = new MessageWindow();
            _window.HotkeyPressed += OnHotkey;
            _window.ShowSettingsRequested += delegate { ShowSettings(); };

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            RegisterHotkeys(true);
            UpdateState();

            if (!_cfg.IsComplete)
            {
                ShowSettings();
            }
            else if (!startedWithWindows && _cfg.ShowNotifications)
            {
                ShowBalloon(Strings.BalloonRunningTitle, HotkeySummary(), ToolTipIcon.Info);
            }
        }

        private Icon LoadAppIcon()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null) return icon;
            }
            catch
            {
            }
            return IconFactory.Create(false, 32);
        }

        // ------------------------------------------------------------- Hotkeys

        private void RegisterHotkeys(bool showErrors)
        {
            _window.UnregisterAll();

            List<string> failed = new List<string>();
            if (!_window.Register(HK_TOGGLE, _cfg.ToggleHotkey)) failed.Add(_cfg.ToggleHotkey.ToString());
            if (!_window.Register(HK_CUSTOM, _cfg.CustomHotkey)) failed.Add(_cfg.CustomHotkey.ToString());
            if (!_window.Register(HK_NORMAL, _cfg.NormalHotkey)) failed.Add(_cfg.NormalHotkey.ToString());
            if (failed.Count == 0) return;

            string msg = Strings.ErrHotkeyRegister(string.Join(", ", failed.ToArray()));
            if (showErrors)
                MessageBox.Show(msg, "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                ShowBalloon(Strings.BalloonHotkeyErrorTitle, msg, ToolTipIcon.Warning);
        }

        private void OnHotkey(int id)
        {
            if (_switching) return;
            if (_hasSwitched && unchecked((uint)(Environment.TickCount - _lastSwitchTick)) < (uint)HotkeyCooldownMs) return;

            switch (id)
            {
                case HK_TOGGLE: DoSwitch(SwitchAction.Toggle); break;
                case HK_CUSTOM: DoSwitch(SwitchAction.Custom); break;
                case HK_NORMAL: DoSwitch(SwitchAction.Normal); break;
            }
        }

        private string HotkeySummary()
        {
            List<string> parts = new List<string>();
            if (!_cfg.ToggleHotkey.IsEmpty) parts.Add(Strings.SummaryToggle(_cfg.ToggleHotkey));
            if (!_cfg.CustomHotkey.IsEmpty) parts.Add(Strings.SummaryCustom(_cfg.CustomHotkey));
            if (!_cfg.NormalHotkey.IsEmpty) parts.Add(Strings.SummaryNormal(_cfg.NormalHotkey));
            if (parts.Count == 0) return Strings.SummaryNoHotkey;
            return string.Join("\n", parts.ToArray());
        }

        // ------------------------------------------------------------ Switching

        private void DoSwitch(SwitchAction action)
        {
            if (!_cfg.IsComplete)
            {
                ShowSettings();
                return;
            }

            if (_switching) return;
            _switching = true;
            Resolution applied;
            bool toCustom;
            string error;
            try
            {
                error = ResSwitcher.Switch(_cfg, action, out applied, out toCustom);
                UpdateState();
            }
            finally
            {
                _switching = false;
                _hasSwitched = true;
                _lastSwitchTick = Environment.TickCount;
            }

            if (error != null)
            {
                ShowBalloon(Strings.BalloonSwitchFailedTitle, error, ToolTipIcon.Error);
                return;
            }
            if (_cfg.ShowNotifications)
            {
                ShowBalloon(toCustom ? Strings.BalloonCustomTitle : Strings.BalloonNormalTitle,
                    Strings.BalloonSwitchedTo(applied ?? (toCustom ? _cfg.CustomRes : _cfg.NormalRes)), ToolTipIcon.Info);
            }
        }

        private void ChangeLanguage(AppLanguage lang)
        {
            if (_cfg.Language == lang && Strings.Current == lang) return;
            _cfg.Language = lang;
            Strings.Current = lang;
            try
            {
                _cfg.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Strings.ErrSaveConfig(AppConfig.FilePath, ex.Message),
                    "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateState();
            UpdateMenu();
            if (_settings != null && !_settings.IsDisposed)
                _settings.ApplyLanguage(lang);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            _sync.Post(delegate { if (!_cleanedUp) UpdateState(); }, null);
        }

        private void UpdateState()
        {
            string device = ResSwitcher.ResolveDevice(_cfg);
            _current = device == null ? null : DisplayManager.GetCurrent(device);
            _customActive = _cfg.IsComplete && ResSwitcher.IsCustomActive(_cfg, _current);

            _tray.Icon = _customActive ? _iconCustom : _iconNormal;
            string tip = "ResShortcut: " + (_current == null ? "?" : _current.ToShortString()) +
                         (_customActive ? Strings.TooltipCustomSuffix : string.Empty);
            _tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        }

        private void UpdateMenu()
        {
            UpdateState();
            bool ready = _cfg.IsComplete;

            _miStatus.Text = Strings.MenuCurrent(_current == null ? "?" : _current.ToString());
            _miToggle.Text = Strings.MenuToggle;
            _miCustom.Text = Strings.MenuCustom + (ready ? "  (" + _cfg.CustomRes + ")" : string.Empty);
            _miNormal.Text = Strings.MenuNormal + (ready ? "  (" + _cfg.NormalRes + ")" : string.Empty);
            _miLanguage.Text = Strings.MenuLanguage;
            _miSettings.Text = Strings.MenuSettings;
            _miExit.Text = Strings.MenuExit;

            _miLangVi.Checked = _cfg.Language == AppLanguage.Vi;
            _miLangEn.Checked = _cfg.Language == AppLanguage.En;
            _miLangZh.Checked = _cfg.Language == AppLanguage.Zh;

            _miCustom.Checked = _customActive;
            _miNormal.Checked = ready && !_customActive && ResSwitcher.IsNormalActive(_cfg, _current);

            _miToggle.ShortcutKeyDisplayString = _cfg.ToggleHotkey.ToString();
            _miCustom.ShortcutKeyDisplayString = _cfg.CustomHotkey.ToString();
            _miNormal.ShortcutKeyDisplayString = _cfg.NormalHotkey.ToString();

            _miToggle.Enabled = ready;
            _miCustom.Enabled = ready;
            _miNormal.Enabled = ready;
        }

        private void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            if (_cleanedUp) return;
            _tray.ShowBalloonTip(3000, title, text, icon);
        }

        // ------------------------------------------------------------- Settings

        private void ShowSettings()
        {
            if (_exiting) return;
            if (_settings != null)
            {
                if (_settings.WindowState == FormWindowState.Minimized) _settings.WindowState = FormWindowState.Normal;
                _settings.Activate();
                return;
            }

            // Tạm gỡ phím tắt để có thể gán lại chính phím đó trong ô nhập.
            _window.UnregisterAll();
            _settings = new SettingsForm(_cfg, _appIcon);
            _settings.FormClosed += OnSettingsClosed;
            _settings.Show();
            _settings.Activate();
        }

        private void OnSettingsClosed(object sender, FormClosedEventArgs e)
        {
            SettingsForm form = _settings;
            _settings = null;
            if (_exiting) return;

            if (form != null && form.Result != null)
            {
                _cfg = form.Result;
                Strings.Current = _cfg.Language;
                try
                {
                    _cfg.Save();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Strings.ErrSaveConfig(AppConfig.FilePath, ex.Message),
                        "ResShortcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                RegisterHotkeys(true);
                UpdateState();
                UpdateMenu();
                if (_cfg.ShowNotifications) ShowBalloon(Strings.BalloonSavedTitle, HotkeySummary(), ToolTipIcon.Info);
            }
            else
            {
                Strings.Current = _cfg.Language;
                RegisterHotkeys(false);
                UpdateState();
                UpdateMenu();
            }
        }

        // ----------------------------------------------------------------- Exit

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;

            if (_settings != null) _settings.Close();

            if (_cfg.RestoreOnExit && _cfg.IsComplete)
            {
                UpdateState();
                if (_customActive)
                {
                    Resolution applied;
                    bool toCustom;
                    ResSwitcher.Switch(_cfg, SwitchAction.Normal, out applied, out toCustom);
                }
            }
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            Cleanup();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Cleanup();
            base.Dispose(disposing);
        }

        private void Cleanup()
        {
            if (_cleanedUp) return;
            _cleanedUp = true;

            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _window.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            _boldMenuFont.Dispose();
            _iconNormal.Dispose();
            _iconCustom.Dispose();
            _appIcon.Dispose();
        }
    }
}
