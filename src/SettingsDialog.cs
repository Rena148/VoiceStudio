using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace VoiceStudio {
 sealed class SettingsDialog : Form {
  UiTheme theme;
  readonly StartupSettings settings;
  readonly Action<UiTheme> onThemeChanged;
  readonly Action<AudioBackend> onBackendChanged;
  readonly Action onStartupPrefsChanged;

  DarkToggleSwitch chkWinStart, chkAutoAudio, chkMinimized, chkHotkeys;
  SegmentedToggle backendToggle;
  DarkButton doneBtn;
  Label noteLabel, bTitle, tTitle;
  readonly List<DarkToggleSwitch> switches = new List<DarkToggleSwitch>();
  readonly List<CardPanel> cards = new List<CardPanel>();
  readonly List<Label> titleLabels = new List<Label>();
  readonly List<Label> subLabels = new List<Label>();
  readonly List<DarkButton> themeBtns = new List<DarkButton>();
  readonly float scale;

  int S(int px) { return (int)Math.Round(px * scale); }

  protected override CreateParams CreateParams {
   get {
    var cp = base.CreateParams;
    cp.ExStyle |= 0x02000000;
    return cp;
   }
  }

  public SettingsDialog(UiTheme currentTheme, StartupSettings startup, Action<UiTheme> themeCallback, Action<AudioBackend> backendCallback, Action prefsCallback) {
   theme = currentTheme ?? UiTheme.Default;
   settings = startup;
   onThemeChanged = themeCallback;
   onBackendChanged = backendCallback;
   onStartupPrefsChanged = prefsCallback;
   using (var g = CreateGraphics()) scale = Math.Max(1f, g.DpiX / 96f);

   Text = "Startup & Engine Settings - Voice Studio";
   FormBorderStyle = FormBorderStyle.FixedDialog;
   MaximizeBox = false;
   MinimizeBox = false;
   StartPosition = FormStartPosition.CenterParent;
   ClientSize = new Size(S(570), S(564));
   BackColor = theme.Background;
   ForeColor = theme.Ink;
   Font = new Font("Segoe UI", 9.5f);
   UiTheme.ApplyDarkTitleBar(Handle);

   var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(S(20), S(18), S(20), S(16)), ColumnCount = 1, RowCount = 7 };
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(64)));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(64)));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(64)));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(64)));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(94)));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(98)));
   root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   Controls.Add(root);

   chkWinStart = AddToggleRow(root, 0, "Start with Windows", "Launch automatically when you sign in to Windows");
   try { chkWinStart.Checked = WindowsStartup.Enabled; } catch { chkWinStart.Enabled = false; }
   chkWinStart.CheckedChanged += delegate {
    try { WindowsStartup.Set(chkWinStart.Checked); chkWinStart.Checked = WindowsStartup.Enabled; }
    catch (Exception ex) { MessageBox.Show(this, ex.Message, "Voice Studio", MessageBoxButtons.OK, MessageBoxIcon.Error); }
   };

   chkAutoAudio = AddToggleRow(root, 1, "Start audio automatically", "Wait up to 60s for saved microphone & output");
   chkAutoAudio.Checked = settings.AutoStart;
   chkAutoAudio.CheckedChanged += delegate { settings.AutoStart = chkAutoAudio.Checked; if (onStartupPrefsChanged != null) onStartupPrefsChanged(); };

   chkMinimized = AddToggleRow(root, 2, "Start minimized to tray", "Keep running quietly in the system tray");
   chkMinimized.Checked = settings.Minimized;
   chkMinimized.CheckedChanged += delegate { settings.Minimized = chkMinimized.Checked; if (onStartupPrefsChanged != null) onStartupPrefsChanged(); };

   chkHotkeys = AddToggleRow(root, 3, "Global hotkeys", "Ctrl+Shift+M (Mute Mic)  |  Ctrl+Shift+B (Bypass All)");
   chkHotkeys.Checked = settings.Hotkeys;
   chkHotkeys.CheckedChanged += delegate { settings.Hotkeys = chkHotkeys.Checked; if (onStartupPrefsChanged != null) onStartupPrefsChanged(); };

   // Audio Backend Card
   var backendCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(S(14), S(10), S(14), S(12)), Margin = new Padding(0, 0, 0, S(10)) };
   backendCard.ApplyTheme(theme);
   cards.Add(backendCard);
   var bLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
   bLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(24)));
   bLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   bTitle = new Label { Text = "Audio Backend", UseMnemonic = false, Dock = DockStyle.Fill, ForeColor = theme.Ink, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
   titleLabels.Add(bTitle);
   backendToggle = new SegmentedToggle { Dock = DockStyle.Fill, Margin = new Padding(0, S(2), 0, S(2)), LeftText = "WASAPI Low-Latency", RightText = "WinMM Legacy", LeftSelected = settings.ParsedBackend == AudioBackend.Wasapi };
   backendToggle.ApplyTheme(theme);
   backendToggle.SelectionChanged += delegate {
    var next = backendToggle.LeftSelected ? AudioBackend.Wasapi : AudioBackend.WinMm;
    settings.ParsedBackend = next;
    if (onBackendChanged != null) onBackendChanged(next);
   };
   bLayout.Controls.Add(bTitle, 0, 0);
   bLayout.Controls.Add(backendToggle, 0, 1);
   backendCard.Controls.Add(bLayout);
   root.Controls.Add(backendCard, 0, 4);

   // Dark Theme Card (1-click pill buttons with accent color swatch)
   var themeCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(S(14), S(10), S(14), S(12)), Margin = new Padding(0, 0, 0, S(10)) };
   themeCard.ApplyTheme(theme);
   cards.Add(themeCard);
   var tLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
   tLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(24)));
   tLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   tTitle = new Label { Text = "Dark Theme", UseMnemonic = false, Dock = DockStyle.Fill, ForeColor = theme.Ink, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
   titleLabels.Add(tTitle);

   var tBtnsGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = UiTheme.All.Length, RowCount = 1, Padding = new Padding(0, S(3), 0, S(3)), Margin = new Padding(0) };
   for (int i = 0; i < UiTheme.All.Length; i++) {
    tBtnsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / UiTheme.All.Length));
    var candidate = UiTheme.All[i];
    var btn = new DarkButton {
     Text = candidate.Title,
     Dock = DockStyle.Fill,
     ShowDot = true,
     DotColor = candidate.Accent,
     Margin = i < UiTheme.All.Length - 1 ? new Padding(0, 0, S(8), 0) : new Padding(0)
    };
    btn.Click += delegate { SelectTheme(candidate); };
    themeBtns.Add(btn);
    tBtnsGrid.Controls.Add(btn, i, 0);
   }
   tLayout.Controls.Add(tTitle, 0, 0);
   tLayout.Controls.Add(tBtnsGrid, 0, 1);
   themeCard.Controls.Add(tLayout);
   root.Controls.Add(themeCard, 0, 5);

   // Footer
   var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, S(6), 0, 0) };
   footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
   footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(114)));
   noteLabel = new Label {
    Text = "Changes save automatically. Backend changes apply when audio is restarted.",
    UseMnemonic = false,
    Dock = DockStyle.Fill,
    ForeColor = theme.Muted,
    Font = new Font("Segoe UI", 8.5f),
    TextAlign = ContentAlignment.MiddleLeft
   };
   doneBtn = new DarkButton { Text = "Done", Dock = DockStyle.Fill, Margin = new Padding(S(10), S(14), 0, S(14)), Variant = DarkButtonVariant.Accent };
   doneBtn.Click += delegate { Close(); };
   footer.Controls.Add(noteLabel, 0, 0);
   footer.Controls.Add(doneBtn, 1, 0);
   root.Controls.Add(footer, 0, 6);

   ApplyLocalTheme();
  }

  internal void SelectTheme(UiTheme next) {
   theme = next ?? UiTheme.Default;
   settings.Theme = theme.Id;
   ApplyLocalTheme();
   if (onThemeChanged != null) onThemeChanged(theme);
  }

  DarkToggleSwitch AddToggleRow(TableLayoutPanel root, int row, string title, string sub) {
   var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(S(14), S(8), S(14), S(8)), Margin = new Padding(0, 0, 0, S(10)) };
   card.ApplyTheme(theme);
   cards.Add(card);

   var inner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
   inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
   inner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(52)));
   inner.RowStyles.Add(new RowStyle(SizeType.Absolute, S(21)));
   inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

   var lblTitle = new Label { Text = title, UseMnemonic = false, Dock = DockStyle.Fill, ForeColor = theme.Ink, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft };
   var lblSub = new Label { Text = sub, UseMnemonic = false, Dock = DockStyle.Fill, ForeColor = theme.Muted, Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.TopLeft };
   titleLabels.Add(lblTitle);
   subLabels.Add(lblSub);

   var chk = new DarkToggleSwitch { Dock = DockStyle.Fill };
   chk.ApplyTheme(theme);
   switches.Add(chk);

   EventHandler toggleHandler = delegate { if (chk.Enabled) chk.Checked = !chk.Checked; };
   card.Click += toggleHandler;
   lblTitle.Click += toggleHandler;
   lblSub.Click += toggleHandler;

   inner.Controls.Add(lblTitle, 0, 0);
   inner.Controls.Add(lblSub, 0, 1);
   inner.Controls.Add(chk, 1, 0);
   inner.SetRowSpan(chk, 2);
   card.Controls.Add(inner);
   root.Controls.Add(card, 0, row);
   return chk;
  }

  void ApplyLocalTheme() {
   BackColor = theme.Background;
   ForeColor = theme.Ink;
   foreach (var cp in cards) cp.ApplyTheme(theme);
   foreach (var l in titleLabels) l.ForeColor = theme.Ink;
   foreach (var l in subLabels) l.ForeColor = theme.Muted;
   foreach (var sw in switches) sw.ApplyTheme(theme);
   backendToggle.ApplyTheme(theme);
   for (int i = 0; i < themeBtns.Count; i++) {
    var candidate = UiTheme.All[i];
    bool active = String.Equals(candidate.Id, theme.Id, StringComparison.OrdinalIgnoreCase);
    themeBtns[i].Variant = active ? DarkButtonVariant.ActiveOutline : DarkButtonVariant.Standard;
    themeBtns[i].DotColor = candidate.Accent;
    themeBtns[i].ApplyTheme(theme);
   }
   doneBtn.ApplyTheme(theme);
   noteLabel.ForeColor = theme.Muted;
  }
 }
}
