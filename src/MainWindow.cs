using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace VoiceStudio {
 sealed class MainWindow : Form {
  UiTheme theme;
  readonly bool preview;

  // Header & branding
  BrandLogoBox brandLogo = new BrandLogoBox();
  Label titleLbl, profileBadge, routeSummaryLbl, statusLbl;
  DarkButton profilesBtn, saveBtn, settingsBtn, muteBtn, startBtn;

  // Routing & meters
  CardPanel routeCard, chainCard, inspectorCard, compareCard;
  DeviceSelector input = new DeviceSelector(), output = new DeviceSelector(), listen = new DeviceSelector();
  AudioDeviceInfo[] captureDevices, renderDevices;
  Label inDbLbl, outDbLbl, monLabelBtn, refreshLbl, hintLbl;
  VuMeterBar inMeter = new VuMeterBar(), outMeter = new VuMeterBar(), monMeter = new VuMeterBar();

  // Signal chain
  Label chainTitleLbl, chainCountLbl, dropHintLbl;
  DarkButton bypassAllBtn, addPluginBtn;
  PluginChainControl chainList = new PluginChainControl();

  // Inspector
  Label selHeaderLbl, selFormatBadge, selNameLbl, selMetaLbl, trimTitleLbl, trimReadoutLbl;
  DarkButton editBtn, bypassPluginBtn, removeBtn;
  DarkSlider trimSlider = new DarkSlider();

  // Listen & Compare
  Label compareTitleLbl, volTitleLbl, volReadoutLbl, dspFooterLbl;
  DarkButton testLoopBtn;
  SegmentedToggle abToggle = new SegmentedToggle();
  DarkSlider volSlider = new DarkSlider();

  // Core state
  PluginChain chain = new PluginChain();
  AudioEngine engine;
  StartupSettings startup = new StartupSettings();
  System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
  System.Windows.Forms.Timer autosaveTimer = new System.Windows.Forms.Timer();
  System.Windows.Forms.Timer volumeSaveTimer = new System.Windows.Forms.Timer();
  System.Windows.Forms.Timer startupRetry;
  System.Windows.Forms.Timer reconnectTimer;
  readonly Stopwatch captureWatch = new Stopwatch();
  long lastFrames;
  int startupAttempts;
  DateTime autoStartMarkedUtc;
  readonly Stopwatch timingRefresh = Stopwatch.StartNew();
  bool startupReady, sessionRestored, dirty, importing, exitRequested, released, trayNotice;
  bool muted, bypassAll;
  string profileName = "Last session", activeProfilePath;

  // Tray & menus
  NotifyIcon tray;
  ContextMenuStrip trayMenu, profilesMenu;
  DarkMenuRenderer menuRenderer;
  ToolStripMenuItem trayStatus, trayMuteItem, trayBypassItem, windowsItem, autoStartItem, minimizedItem;
  Icon trayIcon;

  // Global hotkeys
  [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
  const int HotkeyMuteId = 1, HotkeyBypassId = 2;
  const uint ModControl = 0x0002, ModShift = 0x0004, ModNoRepeat = 0x4000;
  bool hotkeysRegistered;

  public MainWindow() : this(UiTheme.Default, false) {}

  public MainWindow(UiTheme selected, bool isPreview) {
   theme = selected ?? UiTheme.Default;
   preview = isPreview;
   Text = "Voice Studio";
   MinimumSize = new Size(940, 680);
   Size = new Size(1060, 750);
   StartPosition = FormStartPosition.CenterScreen;
   BackColor = theme.Background;
   ForeColor = theme.Ink;
   Font = new Font("Segoe UI", 9.5f);
   AutoScaleMode = AutoScaleMode.Dpi;
   menuRenderer = new DarkMenuRenderer(theme);

   BuildUi();
   ApplyTheme(theme);

   timer.Interval = 33;
   timer.Tick += delegate { TickAudio(); };
   volumeSaveTimer.Interval = 350;
   volumeSaveTimer.Tick += delegate { SaveStartupSafe(); };

   autosaveTimer.Interval = 1500;
   autosaveTimer.Tick += delegate { autosaveTimer.Stop(); PersistSessionQuiet(); };

   Resize += delegate {
    timer.Interval = (!Visible || WindowState == FormWindowState.Minimized) ? 1000 : 33;
    UpdateProfiling();
   };
   VisibleChanged += delegate { UpdateProfiling(); };
   FormClosing += OnClosing;
   Shown += delegate {
    UiTheme.ApplyDarkTitleBar(Handle);
    if (preview) PopulatePreview();
    else { InitializeChain(); RestoreStartup(); }
   };

   if (!preview) {
    InitializeTray();
   } else {
    trayIcon = BuildAppIcon();
    Icon = trayIcon;
   }
   UpdateList(0);
  }

  protected override CreateParams CreateParams {
   get {
    var cp = base.CreateParams;
    cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: render entire window tree off-screen before displaying
    return cp;
   }
  }

  protected override void OnHandleCreated(EventArgs e) {
   base.OnHandleCreated(e);
   UiTheme.ApplyDarkTitleBar(Handle);
   if (!preview) SyncHotkeys();
  }

  protected override void WndProc(ref Message m) {
   if (m.Msg == 0x0312) { // WM_HOTKEY
    int id = m.WParam.ToInt32();
    if (id == HotkeyMuteId) ToggleMute();
    else if (id == HotkeyBypassId) ToggleBypassAll();
   }
   base.WndProc(ref m);
  }

  void BuildUi() {
   var root = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 10), ColumnCount = 1, RowCount = 5 };
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
   root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
   root.RowStyles.RemoveAt(3);
   // 4 rows: Header(64), Route(118), Workspace(100%), Status(24)
   root.RowCount = 4;
   root.RowStyles.Clear();
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
   root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
   Controls.Add(root);

   // 1. Header
   var header = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
   header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
   header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

   var brandPanel = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
   brandPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
   brandPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   var titleRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0), Padding = new Padding(0, 2, 0, 0) };
   brandLogo.Margin = new Padding(0, 2, 9, 0);
   titleLbl = new Label { Text = "VOICE STUDIO", AutoSize = true, Font = new Font("Segoe UI", 15.5f, FontStyle.Bold), Margin = new Padding(0, 0, 10, 0) };
   profileBadge = new Label { Text = "Last session", UseMnemonic = false, AutoSize = true, Margin = new Padding(0, 6, 0, 0), Padding = new Padding(7, 2, 7, 2), Font = new Font("Segoe UI", 8.5f) };
   titleRow.Controls.Add(brandLogo);
   titleRow.Controls.Add(titleLbl);
   titleRow.Controls.Add(profileBadge);
   routeSummaryLbl = new Label { Text = "Select microphone and output", UseMnemonic = false, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), Padding = new Padding(2, 0, 0, 0) };
   brandPanel.Controls.Add(titleRow, 0, 0);
   brandPanel.Controls.Add(routeSummaryLbl, 0, 1);
   header.Controls.Add(brandPanel, 0, 0);

   var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
   profilesBtn = new DarkButton { Text = "Profiles", Width = 96, Height = 34, Chevron = "\u25BE", Margin = new Padding(0, 0, 6, 0) };
   profilesBtn.Click += delegate { OpenProfilesMenu(); };
   saveBtn = new DarkButton { Text = "Save", Width = 74, Height = 34, Margin = new Padding(0, 0, 6, 0) };
   saveBtn.Click += delegate { SaveCurrentOrPrompt(); };
   settingsBtn = new DarkButton { Text = "Settings", Width = 84, Height = 34, Margin = new Padding(0, 0, 6, 0) };
   settingsBtn.Click += delegate { OpenSettings(); };
   muteBtn = new DarkButton { Text = "Mute", Width = 78, Height = 34, Margin = new Padding(0, 0, 6, 0) };
   muteBtn.Click += delegate { ToggleMute(); };
   startBtn = new DarkButton { Text = "Start audio", Width = 122, Height = 34, Variant = DarkButtonVariant.Accent, ShowDot = true, Margin = new Padding(0) };
   startBtn.Click += delegate {
    if (reconnectTimer != null) { CancelReconnect(); SetRunning(false); statusLbl.Text = "Reconnection cancelled."; }
    else SafeAction(Toggle);
   };
   actions.Controls.AddRange(new Control[] { profilesBtn, saveBtn, settingsBtn, muteBtn, startBtn });
   header.Controls.Add(actions, 1, 0);
   root.Controls.Add(header, 0, 0);

   // 2. Route Card
   routeCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 14, 8), Margin = new Padding(0, 4, 0, 12) };
   var routeGrid = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4 };
   for (int i = 0; i < 3; i++) routeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
   routeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
   routeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
   routeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
   routeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

   var inHdr = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
   var inLbl = new Label { Text = "INPUT MICROPHONE", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
   inDbLbl = new Label { Text = "-inf dB", Dock = DockStyle.Right, AutoSize = true, Font = new Font("Consolas", 8.5f) };
   inHdr.Controls.Add(inDbLbl); inHdr.Controls.Add(inLbl);
   routeGrid.Controls.Add(inHdr, 0, 0);

   var outHdr = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
   var outLbl = new Label { Text = "SEND TO APPS (DISCORD / OBS)", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
   outDbLbl = new Label { Text = "-inf dB", Dock = DockStyle.Right, AutoSize = true, Font = new Font("Consolas", 8.5f) };
   outHdr.Controls.Add(outDbLbl); outHdr.Controls.Add(outLbl);
   routeGrid.Controls.Add(outHdr, 1, 0);

   var monHdr = new Panel { Dock = DockStyle.Fill };
   monLabelBtn = new Label { Text = "LISTEN ON (HEADPHONES)", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
   refreshLbl = new Label { Text = "Refresh", Dock = DockStyle.Right, AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Underline), Cursor = Cursors.Hand };
   refreshLbl.Click += delegate { RefreshDevices(); };
   monHdr.Controls.Add(refreshLbl); monHdr.Controls.Add(monLabelBtn);
   routeGrid.Controls.Add(monHdr, 2, 0);

   input.Dock = DockStyle.Fill; input.Margin = new Padding(0, 0, 12, 2); input.AccessibleName = "Microphone";
   output.Dock = DockStyle.Fill; output.Margin = new Padding(0, 0, 12, 2); output.AccessibleName = "Send to apps";
   listen.Dock = DockStyle.Fill; listen.Margin = new Padding(0, 0, 0, 2); listen.AccessibleName = "Listen on";
   input.SelectedIndexChanged += delegate { UpdateRoute(); };
   output.SelectedIndexChanged += delegate { UpdateRoute(); };
   listen.SelectedIndexChanged += delegate { UpdateRoute(); };
   routeGrid.Controls.Add(input, 0, 1);
   routeGrid.Controls.Add(output, 1, 1);
   routeGrid.Controls.Add(listen, 2, 1);

   inMeter.Dock = DockStyle.Fill; inMeter.Margin = new Padding(0, 2, 12, 0);
   outMeter.Dock = DockStyle.Fill; outMeter.Margin = new Padding(0, 2, 12, 0);
   monMeter.Dock = DockStyle.Fill; monMeter.Margin = new Padding(0, 2, 0, 0);
   routeGrid.Controls.Add(inMeter, 0, 2);
   routeGrid.Controls.Add(outMeter, 1, 2);
   routeGrid.Controls.Add(monMeter, 2, 2);

   hintLbl = new Label { Dock = DockStyle.Fill, UseMnemonic = false, Font = new Font("Segoe UI", 8.5f), Padding = new Padding(0, 4, 0, 0), TextAlign = ContentAlignment.MiddleLeft };
   routeGrid.Controls.Add(hintLbl, 0, 3);
   routeGrid.SetColumnSpan(hintLbl, 3);
   routeCard.Controls.Add(routeGrid);
   root.Controls.Add(routeCard, 0, 1);

   // 3. Main Split Workspace
   var workspace = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
   workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
   workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

   // Left: Signal Chain Card
   chainCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14), Margin = new Padding(0, 0, 10, 0) };
   var chainGrid = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
   chainGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
   chainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   chainGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

   var chainTop = new Panel { Dock = DockStyle.Fill };
   chainTitleLbl = new Label { Text = "SIGNAL CHAIN", AutoSize = true, Location = new Point(0, 5), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
   chainCountLbl = new Label { Text = "Top to bottom", UseMnemonic = false, AutoSize = true, Location = new Point(104, 5), Font = new Font("Segoe UI", 8.5f) };
   bypassAllBtn = new DarkButton { Text = "Bypass all", Width = 98, Height = 28, Dock = DockStyle.Right };
   bypassAllBtn.Click += delegate { ToggleBypassAll(); };
   chainTop.Controls.Add(chainTitleLbl); chainTop.Controls.Add(chainCountLbl); chainTop.Controls.Add(bypassAllBtn);
   chainGrid.Controls.Add(chainTop, 0, 0);

   chainList.Dock = DockStyle.Fill;
   chainList.Margin = new Padding(0, 6, 0, 8);
   chainList.SelectedIndexChanged += delegate { UpdateSelection(); };
   chainList.ToggleBypassRequested += delegate(int idx) { TogglePluginAt(idx); };
   chainList.OpenEditorRequested += delegate(int idx) { EditPluginAt(idx); };
   chainList.MoveRequested += delegate(int from, int to) { MovePluginTo(from, to); };
   chainList.FilesDropped += delegate(string[] paths) { HandleDroppedPlugins(paths); };
   chainGrid.Controls.Add(chainList, 0, 1);

   var chainBot = new Panel { Dock = DockStyle.Fill };
   addPluginBtn = new DarkButton { Text = "+ Add / Scan Plugins", Width = 158, Height = 32, Dock = DockStyle.Left };
   addPluginBtn.Click += delegate { AddPluginFlow(); };
   dropHintLbl = new Label { Text = "Drag & drop .vst3 / .dll", UseMnemonic = false, Dock = DockStyle.Right, AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Consolas", 8.5f) };
   chainBot.Controls.Add(dropHintLbl); chainBot.Controls.Add(addPluginBtn);
   chainGrid.Controls.Add(chainBot, 0, 2);
   chainCard.Controls.Add(chainGrid);
   workspace.Controls.Add(chainCard, 0, 0);

   // Right: Inspector + Compare Cards
   var rightCol = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(4, 0, 0, 0) };
   rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
   rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

   // Right Top: Selected Effect
   inspectorCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14), Margin = new Padding(0, 0, 0, 8) };
   var insGrid = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
   insGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
   insGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
   insGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
   insGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
   insGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

   var insHdr = new Panel { Dock = DockStyle.Fill };
   selHeaderLbl = new Label { Text = "SELECTED EFFECT", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
   selFormatBadge = new Label { Text = "", Dock = DockStyle.Right, AutoSize = true, Padding = new Padding(6, 2, 6, 2), Font = new Font("Consolas", 8f) };
   insHdr.Controls.Add(selFormatBadge); insHdr.Controls.Add(selHeaderLbl);
   insGrid.Controls.Add(insHdr, 0, 0);

   var selTitleBox = new Panel { Dock = DockStyle.Fill };
   selNameLbl = new Label { Text = "No effect selected", UseMnemonic = false, Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 12f, FontStyle.Bold), AutoEllipsis = true };
   selMetaLbl = new Label { Text = "Add a plugin to begin.", UseMnemonic = false, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5f), AutoEllipsis = true };
   selTitleBox.Controls.Add(selMetaLbl); selTitleBox.Controls.Add(selNameLbl);
   insGrid.Controls.Add(selTitleBox, 0, 1);

   var selActions = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0, 2, 0, 2) };
   selActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
   selActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
   editBtn = new DarkButton { Text = "Open Editor", Dock = DockStyle.Fill, Height = 32, Variant = DarkButtonVariant.Accent, Margin = new Padding(0, 0, 6, 0) };
   editBtn.Click += delegate { SafeAction(delegate { EditPluginAt(chainList.SelectedIndex); }); };
   bypassPluginBtn = new DarkButton { Text = "Bypass Plugin", Dock = DockStyle.Fill, Height = 32, Margin = new Padding(0) };
   bypassPluginBtn.Click += delegate { TogglePluginAt(chainList.SelectedIndex); };
   selActions.Controls.Add(editBtn, 0, 0);
   selActions.Controls.Add(bypassPluginBtn, 1, 0);
   insGrid.Controls.Add(selActions, 0, 2);

   var remRow = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 0, 0) };
   removeBtn = new DarkButton { Text = "Remove from chain", Dock = DockStyle.Left, Width = 150, Height = 28 };
   removeBtn.Click += delegate { SafeAction(RemoveSelected); };
   remRow.Controls.Add(removeBtn);
   insGrid.Controls.Add(remRow, 0, 3);

   var trimBox = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
   var trimHdr = new Panel { Dock = DockStyle.Top, Height = 20 };
   trimTitleLbl = new Label { Text = "OUTPUT TRIM (Master Gain)", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
   trimReadoutLbl = new Label { Text = "+0.0 dB", Dock = DockStyle.Right, AutoSize = true, Font = new Font("Consolas", 9f, FontStyle.Bold) };
   trimHdr.Controls.Add(trimReadoutLbl); trimHdr.Controls.Add(trimTitleLbl);
   trimSlider.Minimum = -24; trimSlider.Maximum = 24; trimSlider.Step = 0.5; trimSlider.DefaultValue = 0; trimSlider.Value = 0;
   trimSlider.Dock = DockStyle.Top; trimSlider.Height = 26;
   trimSlider.ValueChanged += delegate {
    trimReadoutLbl.Text = (trimSlider.Value >= 0 ? "+" : "") + trimSlider.Value.ToString("0.0") + " dB";
    MarkDirty();
    Publish();
    ScheduleSessionSave();
   };
   trimBox.Controls.Add(trimSlider);
   trimBox.Controls.Add(trimHdr);
   insGrid.Controls.Add(trimBox, 0, 4);
   inspectorCard.Controls.Add(insGrid);
   rightCol.Controls.Add(inspectorCard, 0, 0);

   // Right Bottom: Listen & Compare
   compareCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14), Margin = new Padding(0) };
   var cmpGrid = new SmoothTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
   cmpGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
   cmpGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
   cmpGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   cmpGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

   var cmpHdr = new Panel { Dock = DockStyle.Fill };
   compareTitleLbl = new Label { Text = "LISTEN & COMPARE", UseMnemonic = false, AutoSize = true, Location = new Point(0, 4), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
   testLoopBtn = new DarkButton { Text = "Test 5s Loop", Width = 122, Height = 28, Dock = DockStyle.Right, ShowDot = true };
   testLoopBtn.Click += delegate { ToggleTestLoop(); };
   cmpHdr.Controls.Add(compareTitleLbl); cmpHdr.Controls.Add(testLoopBtn);
   cmpGrid.Controls.Add(cmpHdr, 0, 0);

   abToggle.Dock = DockStyle.Fill; abToggle.Margin = new Padding(0, 3, 0, 3);
   abToggle.LeftSelected = false;
   abToggle.SelectionChanged += delegate { Publish(); SaveStartupSafe(); };
   cmpGrid.Controls.Add(abToggle, 0, 1);

   var volBox = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
   var volHdr = new Panel { Dock = DockStyle.Top, Height = 20 };
   volTitleLbl = new Label { Text = "Headphone Volume (Apps hear B)", Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 8.5f) };
   volReadoutLbl = new Label { Text = "25%", Dock = DockStyle.Right, AutoSize = true, Font = new Font("Consolas", 9f, FontStyle.Bold) };
   volHdr.Controls.Add(volReadoutLbl); volHdr.Controls.Add(volTitleLbl);
   volSlider.Minimum = 0; volSlider.Maximum = 100; volSlider.Step = 1; volSlider.DefaultValue = 25; volSlider.Value = 25;
   volSlider.Dock = DockStyle.Top; volSlider.Height = 26;
   volSlider.ValueChanged += delegate {
    int v = (int)Math.Round(volSlider.Value);
    volReadoutLbl.Text = v == 0 ? "0% (Muted)" : v + "%";
    Publish();
    if (startupReady) { volumeSaveTimer.Stop(); volumeSaveTimer.Start(); }
   };
   volBox.Controls.Add(volSlider);
   volBox.Controls.Add(volHdr);
   cmpGrid.Controls.Add(volBox, 0, 2);

   dspFooterLbl = new Label { Text = "Idle  |  WASAPI 48 kHz  |  Drops 0/0", UseMnemonic = false, Dock = DockStyle.Fill, Font = new Font("Consolas", 8.5f), TextAlign = ContentAlignment.BottomLeft };
   cmpGrid.Controls.Add(dspFooterLbl, 0, 3);
   compareCard.Controls.Add(cmpGrid);
   rightCol.Controls.Add(compareCard, 0, 1);

   workspace.Controls.Add(rightCol, 1, 0);
   root.Controls.Add(workspace, 0, 2);

   // 4. Status Footer
   statusLbl = new Label { Dock = DockStyle.Fill, UseMnemonic = false, Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.MiddleLeft };
   root.Controls.Add(statusLbl, 0, 3);
  }

  internal void ApplyTheme(UiTheme next) {
   theme = next ?? UiTheme.Default;
   BackColor = theme.Background;
   ForeColor = theme.Ink;
   if (menuRenderer != null) menuRenderer.SetTheme(theme);

   titleLbl.ForeColor = theme.Ink;
   brandLogo.ApplyTheme(theme);
   if (trayIcon != null) {
    var prevIcon = trayIcon;
    trayIcon = BuildAppIcon();
    Icon = trayIcon;
    if (tray != null) tray.Icon = trayIcon;
    prevIcon.Dispose();
   }
   profileBadge.BackColor = theme.Panel; profileBadge.ForeColor = theme.Muted;
   routeSummaryLbl.ForeColor = theme.Muted;
   statusLbl.ForeColor = theme.Muted;

   foreach (var b in new[] { profilesBtn, saveBtn, settingsBtn, muteBtn, startBtn, bypassAllBtn, addPluginBtn, editBtn, bypassPluginBtn, removeBtn, testLoopBtn })
    b.ApplyTheme(theme);
   foreach (var c in new[] { routeCard, chainCard, inspectorCard, compareCard })
    c.ApplyTheme(theme);
   foreach (var d in new[] { input, output, listen })
    d.ApplyTheme(theme);
   foreach (var m in new[] { inMeter, outMeter, monMeter })
    m.ApplyTheme(theme);

   inDbLbl.ForeColor = theme.Ink;
   outDbLbl.ForeColor = theme.Accent;
   refreshLbl.ForeColor = theme.Accent;
   hintLbl.ForeColor = theme.Muted;
   chainTitleLbl.ForeColor = theme.Accent;
   chainCountLbl.ForeColor = theme.Muted;
   dropHintLbl.ForeColor = theme.Muted;
   chainList.ApplyTheme(theme);

   selHeaderLbl.ForeColor = theme.Accent;
   selFormatBadge.BackColor = theme.Raised; selFormatBadge.ForeColor = theme.Ink;
   selNameLbl.ForeColor = theme.Ink;
   selMetaLbl.ForeColor = theme.Muted;
   trimTitleLbl.ForeColor = theme.Muted;
   trimReadoutLbl.ForeColor = theme.Ink;
   trimSlider.ApplyTheme(theme);

   compareTitleLbl.ForeColor = theme.Accent;
   volTitleLbl.ForeColor = theme.Muted;
   volReadoutLbl.ForeColor = theme.Ink;
   volSlider.ApplyTheme(theme);
   abToggle.ApplyTheme(theme);
   dspFooterLbl.ForeColor = theme.Muted;

   // Apply static control label colors inside route headers
   foreach (Control c in routeCard.Controls[0].Controls) {
    var p = c as Panel;
    if (p != null) foreach (Control sub in p.Controls) if (sub != inDbLbl && sub != outDbLbl && sub != refreshLbl) sub.ForeColor = theme.Muted;
   }
   UpdateActionColors();
   Invalidate(true);
  }

  void UpdateActionColors() {
   startBtn.Variant = engine != null ? DarkButtonVariant.ActiveOutline : DarkButtonVariant.Accent;
   startBtn.DotColor = engine != null ? theme.Accent : theme.AccentInk;
   startBtn.Text = reconnectTimer != null ? "Cancel retry" : engine != null ? "Stop audio" : "Start audio";

   muteBtn.Variant = muted ? DarkButtonVariant.DangerOutline : DarkButtonVariant.Standard;
   muteBtn.Text = muted ? "Muted" : "Mute";

   bypassAllBtn.Variant = bypassAll ? DarkButtonVariant.ActiveOutline : DarkButtonVariant.Standard;
   bypassAllBtn.Text = bypassAll ? "ALL BYPASSED" : "Bypass all";

   var loopState = engine != null ? engine.VoiceLoop.State : VoiceCheckState.Idle;
   testLoopBtn.Enabled = engine != null && listen.SelectedIndex > 0;
   if (loopState == VoiceCheckState.Recording) {
    testLoopBtn.Variant = DarkButtonVariant.DangerOutline;
    testLoopBtn.DotColor = theme.Red;
    testLoopBtn.Text = String.Format("Rec {0:0.0}s...", engine.VoiceLoop.Progress * 5.0f);
   } else if (loopState == VoiceCheckState.Playing) {
    testLoopBtn.Variant = DarkButtonVariant.Accent;
    testLoopBtn.DotColor = theme.AccentInk;
    testLoopBtn.Text = "Stop 5s Loop";
   } else {
    testLoopBtn.Variant = DarkButtonVariant.Standard;
    testLoopBtn.DotColor = theme.Red;
    testLoopBtn.Text = "Test 5s Loop";
   }
  }

  void SafeAction(Action act) {
   try { act(); }
   catch (Exception ex) { MessageBox.Show(this, ex.Message, "Voice Studio", MessageBoxButtons.OK, MessageBoxIcon.Error); }
  }

  void InitializeChain() {
   try {
    sessionRestored = false;
    string autosave = AppPaths.Session;
    if (File.Exists(autosave)) {
     var p = ChainProfile.Read(autosave);
     var replacement = PluginChain.From(p);
     chain.Dispose();
     chain = replacement;
     trimSlider.Value = p.Gain;
     profileName = "Last session";
    }
    sessionRestored = true;
    dirty = false;
    UpdateList(0);
    statusLbl.Text = chain.Nodes.Count == 0
     ? "Ready. Add or drop VST2/VST3 plugins to shape your voice, or start with clean audio."
     : "Ready. Your saved plugin chain is restored.";
   } catch (Exception ex) {
    MessageBox.Show(this, ex.Message, "Voice Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
    statusLbl.Text = "Last session kept intact. Load a profile or add your missing plugins.";
    UpdateList(0);
   }
  }

  void PopulatePreview() {
   var previewNames = new[] {
    new ChainRowItem { Name = "Simple Noise Gate", Format = "VST3", LatencyMs = 2.0, Timing = "DSP 0.016 ms  ·  0.2%", Enabled = true },
    new ChainRowItem { Name = "Elgato Noise Removal", Format = "VST3", LatencyMs = 0.0, Timing = "DSP 0.177 ms  ·  1.8%", Enabled = true },
    new ChainRowItem { Name = "TDR Nova", Format = "VST3", LatencyMs = 3.8, Timing = "DSP 0.104 ms  ·  1.0%", Enabled = true },
    new ChainRowItem { Name = "Elgato De-Esser", Format = "VST3", LatencyMs = 0.0, Timing = "DSP 0.131 ms  ·  1.3%", Enabled = true },
    new ChainRowItem { Name = "Elgato Compressor", Format = "VST3", LatencyMs = 0.0, Timing = "DSP 0.011 ms  ·  0.1%", Enabled = true }
   };
   input.SetItems(new object[] { "Microphone (FIFINE K688 USB)" }, 0);
   output.SetItems(new object[] { "Preview only", "CABLE Input (VB-Audio Virtual Cable)" }, 1);
   listen.SetItems(new object[] { "Off - choose headphones", "Headphones (A50 Game)" }, 1);
   chainList.SetItems(new List<ChainRowItem>(previewNames), 2);
   profileBadge.Text = "My voice chain";
   routeSummaryLbl.Text = "FIFINE K688 USB  >>  5 effects  >>  CABLE Input";
   chainCountLbl.Text = "Top to bottom  ·  5/5 active";
   selNameLbl.Text = "TDR Nova";
   selFormatBadge.Text = "VST3";
   selMetaLbl.Text = "Active  ·  3.8 ms latency  ·  Live changes apply immediately";
   inMeter.UpdateReading(0.12f, false);
   outMeter.UpdateReading(0.24f, false);
   monMeter.UpdateReading(0.06f, false);
   inDbLbl.Text = "-18.4 dB";
   outDbLbl.Text = "-12.1 dB";
   volSlider.Value = 25;
   abToggle.LeftSelected = false;
   dspFooterLbl.Text = "DSP 0.45 ms  |  Delay 280 smp  |  Drops 0/0";
   statusLbl.Text = "Design preview - sample devices and effects. No microphone or plugin is loaded.";
   hintLbl.Text = "WASAPI Low-Latency route: microphone > 5 effects > CABLE Input. A/B monitoring stays private.";
   editBtn.Enabled = bypassPluginBtn.Enabled = removeBtn.Enabled = true;
   UpdateActionColors();
  }

  void UpdateList(int select) {
   var rows = new List<ChainRowItem>();
   foreach (var p in chain.Nodes) {
    rows.Add(new ChainRowItem { Name = p.Name, Format = p.Format, LatencyMs = p.LatencyMs, Enabled = p.Enabled });
   }
   chainList.SetItems(rows, select);
   int active = chain.Nodes.Count(n => n.Enabled);
   chainCountLbl.Text = chain.Nodes.Count == 0
    ? "Top to bottom"
    : String.Format("Top to bottom  ·  {0}/{1} active", active, chain.Nodes.Count);
   UpdateSelection();
   UpdateProfileLabel();
   UpdateRouteSummary();
  }

  PluginNode Selected { get { return preview || chainList.SelectedIndex < 0 || chainList.SelectedIndex >= chain.Nodes.Count ? null : chain.Nodes[chainList.SelectedIndex]; } }

  void UpdateSelection() {
   if (preview) return;
   var p = Selected;
   editBtn.Enabled = bypassPluginBtn.Enabled = p != null;
   removeBtn.Enabled = p != null && engine == null && !importing;
   if (p == null) {
    selNameLbl.Text = "No effect selected";
    selFormatBadge.Text = "";
    selMetaLbl.Text = "Add a VST2/VST3 plugin to shape your microphone.";
    bypassPluginBtn.Text = "Bypass Plugin";
   } else {
    selNameLbl.Text = p.Name;
    selFormatBadge.Text = p.Format;
    selMetaLbl.Text = String.Format("{0}  ·  {1:0.0} ms latency  ·  Live edits apply in real time", p.Enabled ? "Active" : "Bypassed", p.LatencyMs);
    bypassPluginBtn.Text = p.Enabled ? "Bypass Plugin" : "Enable Plugin";
   }
  }

  void TogglePluginAt(int idx) {
   if (preview || idx < 0 || idx >= chain.Nodes.Count) return;
   chain.Nodes[idx].Enabled = !chain.Nodes[idx].Enabled;
   MarkDirty();
   UpdateList(idx);
   ScheduleSessionSave();
  }

  void EditPluginAt(int idx) {
   if (preview || idx < 0 || idx >= chain.Nodes.Count) return;
   chain.Nodes[idx].Edit(this);
   MarkDirty();
   ScheduleSessionSave();
  }

  void MovePluginTo(int from, int to) {
   if (preview || from < 0 || to < 0 || from >= chain.Nodes.Count || to >= chain.Nodes.Count) return;
   chain.Move(from, to);
   MarkDirty();
   UpdateList(to);
   ScheduleSessionSave();
  }

  void RemoveSelected() {
   if (engine != null || Selected == null) return;
   int i = chainList.SelectedIndex;
   chain.Remove(i);
   MarkDirty();
   UpdateList(i);
   ScheduleSessionSave();
   statusLbl.Text = "Removed from this chain. Plugin files kept for saved profiles.";
  }

  void AddPluginFlow() {
   if (engine != null || importing) return;
   using (var dlg = new PluginScanDialog(theme, chain.Nodes.Select(n => n.Name))) {
    if (dlg.ShowDialog(this) != DialogResult.OK) return;
    if (dlg.BrowseRequested) {
     using (var fileDlg = new OpenFileDialog { Title = "Add a Windows x64 VST2/VST3 effect", Filter = "Audio plugins (*.vst3;*.dll)|*.vst3;*.dll", Multiselect = true }) {
      if (fileDlg.ShowDialog(this) == DialogResult.OK) ImportPluginBatch(fileDlg.FileNames);
     }
    } else if (dlg.SelectedPaths.Length > 0) {
     ImportPluginBatch(dlg.SelectedPaths);
    }
   }
  }

  void HandleDroppedPlugins(string[] paths) {
   if (preview || engine != null || importing || paths == null) return;
   var valid = new List<string>();
   foreach (string p in paths) if (PluginScanner.IsSupportedPath(p)) valid.Add(p);
   if (valid.Count == 0) { statusLbl.Text = "Drop .vst3 bundles or x64 .dll VST2 plugins to import."; return; }
   ImportPluginBatch(valid.ToArray());
  }

  async void ImportPluginBatch(string[] paths) {
   if (engine != null || importing || paths == null || paths.Length == 0) return;
   importing = true;
   addPluginBtn.Enabled = profilesBtn.Enabled = startBtn.Enabled = removeBtn.Enabled = false;
   try {
    foreach (string rawPath in paths) {
     string source = PluginScanner.NormalizeSource(rawPath);
     string container = Path.Combine(AppPaths.Plugins, Guid.NewGuid().ToString("N"));
     string target = Path.Combine(container, Path.GetFileName(source));
     statusLbl.Text = "Copying " + Path.GetFileName(source) + "...";
     await Task.Run(delegate {
      Directory.CreateDirectory(container);
      if (Directory.Exists(source)) CopyFolder(source, target);
      else File.Copy(source, target);
     });
     string module = PluginNode.Resolve(target);
     string report = Path.Combine(container, "probe.txt");
     var psi = new ProcessStartInfo(Application.ExecutablePath, "--plugin-test \"" + module + "\" \"" + report + "\"") { UseShellExecute = false, CreateNoWindow = true };
     statusLbl.Text = "Verifying " + Path.GetFileName(source) + " in isolated process...";
     bool ok = false;
     string errText = null;
     await Task.Run(delegate {
      using (var proc = Process.Start(psi)) {
       if (!proc.WaitForExit(20000)) { proc.Kill(); errText = "The plugin did not respond during its compatibility check."; return; }
       if (proc.ExitCode != 0 || !File.Exists(report) || !File.ReadAllText(report).StartsWith("PASS")) {
        errText = File.Exists(report) ? File.ReadAllText(report) : "The plugin process exited unexpectedly.";
        return;
       }
       ok = true;
      }
     });
     if (!ok) {
      try { if (Directory.Exists(container)) Directory.Delete(container, true); } catch {}
      throw new InvalidDataException("Plugin compatibility check failed for " + Path.GetFileName(source) + ".\n" + errText);
     }
     string relative = target.Substring(AppDomain.CurrentDomain.BaseDirectory.Length);
     chain.Add(new PluginNode(relative));
     MarkDirty();
     UpdateList(chain.Nodes.Count - 1);
     ScheduleSessionSave();
    }
    statusLbl.Text = "Plugin added. Click the sliders icon or 'Open Editor' to tune it.";
   } catch (Exception ex) {
    MessageBox.Show(this, ex.Message, "Voice Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
   } finally {
    importing = false;
    addPluginBtn.Enabled = profilesBtn.Enabled = true;
    UpdateSelection();
    UpdateRoute();
   }
  }

  static void CopyFolder(string from, string to) {
   Directory.CreateDirectory(to);
   foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
   foreach (string d in Directory.GetDirectories(from)) {
    if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Plugin bundles with directory links are unsupported.");
    CopyFolder(d, Path.Combine(to, Path.GetFileName(d)));
   }
  }

  void RefreshDevices() {
   if (engine != null || preview) return;
   var backend = startup.ParsedBackend;
   var prevIn = input.SelectedItem as AudioDeviceInfo;
   var prevOut = output.SelectedItem as AudioDeviceInfo;
   var prevMon = listen.SelectedItem as AudioDeviceInfo;

   captureDevices = AudioEngine.Devices(true, backend).ToArray();
   renderDevices = AudioEngine.Devices(false, backend).ToArray();

   int inIdx = prevIn != null ? StartupSettings.FindDevice(captureDevices, prevIn.Id, prevIn.Name) : -1;
   if (prevIn == null) {
    for (int i = 0; i < captureDevices.Length; i++) {
     if (captureDevices[i].Name.IndexOf("fifine", StringComparison.OrdinalIgnoreCase) >= 0) { inIdx = i; break; }
    }
    if (inIdx < 0 && captureDevices.Length > 0) inIdx = 0;
   }
   input.SetItems(captureDevices, inIdx);

   var outList = new List<object> { "Preview only" };
   outList.AddRange(renderDevices);
   int outIdx = prevOut != null ? StartupSettings.FindDevice(renderDevices, prevOut.Id, prevOut.Name) : -1;
   output.SetItems(outList, outIdx >= 0 ? outIdx + 1 : 0);

   var monList = new List<object> { "Off - choose headphones" };
   monList.AddRange(renderDevices);
   bool reconnect = listen.SelectedIndex < 0 && startupReady;
   int monIdx = prevMon != null ? StartupSettings.FindDevice(renderDevices, prevMon.Id, prevMon.Name)
    : reconnect ? StartupSettings.FindDevice(renderDevices, startup.ListenId, startup.Listen) : -1;
   listen.SetItems(monList, monIdx >= 0 ? monIdx + 1 : (reconnect || prevMon != null ? -1 : 0));

   UpdateRoute();
  }

  void UpdateRoute() {
   if (preview) return;
   int o = output.SelectedIndex - 1, l = listen.SelectedIndex - 1;
   var outDev = output.SelectedItem as AudioDeviceInfo;
   var monDev = listen.SelectedItem as AudioDeviceInfo;
   bool sameOut = outDev != null && monDev != null && ((!String.IsNullOrEmpty(outDev.Id) && outDev.Id == monDev.Id) || (o >= 0 && o == l));
   bool valid = input.SelectedIndex >= 0 && (o >= 0 || l >= 0) && !sameOut;
   startBtn.Enabled = !importing && (reconnectTimer != null || engine != null || valid);
   abToggle.Enabled = l >= 0;
   volSlider.Enabled = l >= 0;

   if (engine != null) {
    hintLbl.Text = String.Format("Live ({0})   ·   DSP % is each effect's share of a 10 ms block. Switch profiles live from Profiles.", engine.ActiveBackend == AudioBackend.Wasapi ? "WASAPI" : "WinMM");
   } else if (sameOut) {
    hintLbl.Text = "Choose different devices for app output and listening, or select Preview only.";
   } else if (l < 0) {
    hintLbl.Text = "A/B listening is off. Select headphones under Listen on to hear and compare your voice.";
   } else if (o < 0) {
    hintLbl.Text = "Preview mode: only you hear your processed microphone. Apps are not connected.";
   } else {
    hintLbl.Text = "Ready: select CABLE Input here, and choose CABLE Output as microphone in Discord / OBS.";
   }
   UpdateRouteSummary();
   Publish();
  }

  void UpdateRouteSummary() {
   if (preview) return;
   string mic = input.SelectedIndex >= 0 ? input.Text : "No mic";
   string dst = output.SelectedIndex > 0 ? output.Text : "Preview only";
   int active = chain.Nodes.Count(n => n.Enabled);
   string fx = bypassAll ? "Bypassed" : (active + (active == 1 ? " effect" : " effects"));
   routeSummaryLbl.Text = String.Format("{0}  >>  {1}  >>  {2}", Shorten(mic, 26), fx, Shorten(dst, 28));
  }

  static string Shorten(string s, int max) {
   if (String.IsNullOrEmpty(s) || s.Length <= max) return s ?? "";
   return s.Substring(0, max - 3) + "...";
  }

  void Publish() {
   if (engine != null) {
    var current = engine.Dsp.Config;
    if (current.Gain != trimSlider.Value || current.Bypass != bypassAll)
     engine.Dsp.Config = new Settings { Gain = trimSlider.Value, Bypass = bypassAll };
    engine.Dsp.Muted = muted;
    engine.Monitor.Wet = !abToggle.LeftSelected;
    engine.SetMonitorVolume((float)volSlider.Value / 100f);
   }
   UpdateActionColors();
   if (trayMuteItem != null) trayMuteItem.Checked = muted;
   if (trayBypassItem != null) trayBypassItem.Checked = bypassAll;
  }

  void ToggleMute() {
   if (preview) return;
   muted = !muted;
   Publish();
   SaveStartupSafe();
   statusLbl.Text = muted ? "Microphone muted (apps receive silence)." : "Microphone live.";
  }

  void ToggleBypassAll() {
   if (preview) return;
   bypassAll = !bypassAll;
   UpdateProfiling();
   UpdateRouteSummary();
   Publish();
   SaveStartupSafe();
   statusLbl.Text = bypassAll ? "All effects bypassed (apps hear raw microphone)." : "Signal chain active.";
  }

  void ToggleTestLoop() {
   if (preview || engine == null) return;
   var st = engine.VoiceLoop.State;
   if (st == VoiceCheckState.Idle) {
    engine.VoiceLoop.StartRecording();
    statusLbl.Text = "Recording up to 5s voice clip... speak normally (click again to start loop early).";
   } else if (st == VoiceCheckState.Recording) {
    engine.VoiceLoop.FinishRecordingOrStop();
    statusLbl.Text = engine.VoiceLoop.State == VoiceCheckState.Playing
     ? "Looping recorded clip through live effects. Apps stay muted while looping."
     : "Clip too short; returned to live microphone.";
   } else {
    engine.VoiceLoop.Cancel();
    statusLbl.Text = "Returned to live microphone.";
   }
   UpdateActionColors();
  }

  void Toggle() {
   if (engine != null) { Stop(); return; }
   try {
    var inDev = input.SelectedItem as AudioDeviceInfo;
    var outDev = output.SelectedIndex > 0 ? output.SelectedItem as AudioDeviceInfo : null;
    var monDev = listen.SelectedIndex > 0 ? listen.SelectedItem as AudioDeviceInfo : null;
    engine = new AudioEngine();
    engine.Dsp.Chain = chain;
    autoStartMarkedUtc = DateTime.UtcNow;
    Publish();
    engine.Start(startup.ParsedBackend, inDev, outDev, monDev);
    lastFrames = 0;
    captureWatch.Restart();
    CancelReconnect();
    SetRunning(true);
    statusLbl.Text = "Live (" + (startup.ParsedBackend == AudioBackend.Wasapi ? "WASAPI" : "WinMM") + ")";
    SaveStartupSafe();
   } catch {
    if (engine != null) engine.Dispose();
    engine = null;
    SetRunning(false);
    throw;
   }
  }

  void SetRunning(bool value) {
   timer.Enabled = value;
   if (tray != null) {
    tray.Text = value ? "Voice Studio - audio running" : "Voice Studio - audio stopped";
    trayStatus.Text = value ? "Audio running" : "Audio stopped";
   }
   input.Enabled = output.Enabled = listen.Enabled = addPluginBtn.Enabled = refreshLbl.Enabled = !value && reconnectTimer == null;
   settingsBtn.Enabled = reconnectTimer == null;
   UpdateProfiling();
   UpdateList(chainList.SelectedIndex);
   UpdateRoute();
   UpdateActionColors();
  }

  void UpdateProfiling() {
   if (preview || released) return;
   chain.Measure = engine != null && Visible && WindowState != FormWindowState.Minimized && !bypassAll;
   if (!chain.Measure) chainList.UpdateTimings(chain.Nodes, false);
  }

  void Stop(bool saveSession = true) {
   CancelStartupRetry();
   CancelReconnect();
   if (engine != null) {
    bool backendChanged = engine.ActiveBackend != startup.ParsedBackend;
    engine.VoiceLoop.Cancel();
    engine.Dispose();
    CompleteSwitch(true);
    engine = null;
    if (backendChanged) RefreshDevices();
   }
   SetRunning(false);
   inMeter.Reset(); outMeter.Reset(); monMeter.Reset();
   inDbLbl.Text = "-inf dB"; outDbLbl.Text = "-inf dB";
   dspFooterLbl.Text = "Idle  |  " + (startup.ParsedBackend == AudioBackend.Wasapi ? "WASAPI" : "WinMM") + " 48 kHz  |  Drops 0/0";
   statusLbl.Text = "Stopped";
   if (saveSession) PersistSessionQuiet();
  }

  void CancelReconnect() {
   if (reconnectTimer == null) return;
   reconnectTimer.Stop();
   reconnectTimer.Dispose();
   reconnectTimer = null;
  }

  void BeginReconnect() {
   Stop(false);
   startup.PendingAutoStart = false;
   reconnectTimer = new System.Windows.Forms.Timer { Interval = 1000 };
   reconnectTimer.Tick += delegate { RetryRoute(); };
   reconnectTimer.Start();
   SetRunning(false);
   tray.Text = "Voice Studio - waiting for audio devices";
   trayStatus.Text = "Reconnecting audio";
   statusLbl.Text = "Audio device disconnected. Waiting for the saved devices...";
  }

  void RetryRoute() {
   if (reconnectTimer == null || engine != null) return;
   reconnectTimer.Interval = Math.Min(5000, reconnectTimer.Interval * 2);
   try {
    RefreshDevices();
    if (!SelectRememberedDevices(true)) return;
    Toggle();
    statusLbl.Text = "Audio reconnected to your saved devices.";
   } catch (Exception ex) {
    statusLbl.Text = "Retrying saved audio devices. " + ex.Message;
   }
  }

  void TickAudio() {
   if (engine == null) return;
   CompleteSwitch(false);
   long frames = System.Threading.Interlocked.Read(ref engine.CapturedFrames);
   if (frames != lastFrames) { lastFrames = frames; captureWatch.Restart(); }
   if (engine.DeviceLost || (engine.Error == null && captureWatch.ElapsedMilliseconds >= 3000)) {
    BeginReconnect();
    return;
   }
   if (engine.Error != null) {
    string msg = engine.Error;
    Stop();
    RestoreFromTray();
    MessageBox.Show(this, msg, "Voice Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
    return;
   }
   if (engine.MonitorWarning != null) {
    statusLbl.Text = engine.MonitorWarning;
    engine.MonitorWarning = null;
   }

   // Clear crash-guard marker once engine survives ~2.5 real seconds (even when minimized at 1s timer).
   if (startup.PendingAutoStart && frames > 0 && (DateTime.UtcNow - autoStartMarkedUtc).TotalSeconds >= 2.5) {
    startup.PendingAutoStart = false;
    SaveStartupSafe();
   }

   if (!Visible || WindowState == FormWindowState.Minimized) return;

   if (chain.Measure && timingRefresh.ElapsedMilliseconds >= 500) {
    timingRefresh.Restart();
    chainList.UpdateTimings(chain.Nodes, true);
   }

   float inP, outP, monP; bool clipped;
   engine.ReadMeters(out inP, out outP, out monP, out clipped);
   inMeter.UpdateReading(inP, false);
   outMeter.UpdateReading(outP, clipped);
   monMeter.UpdateReading(monP, false);

   inDbLbl.Text = inMeter.CurrentDb <= -85 ? "-inf dB" : inMeter.CurrentDb.ToString("0.0") + " dB";
   outDbLbl.Text = clipped ? "CLIP!" : (outMeter.CurrentDb <= -85 ? "-inf dB" : outMeter.CurrentDb.ToString("0.0") + " dB");
   outDbLbl.ForeColor = clipped ? theme.Red : theme.Accent;

   if (engine.VoiceLoop.State != VoiceCheckState.Idle) UpdateActionColors();

   dspFooterLbl.Text = String.Format("DSP {0:0.00} ms  |  Delay {1} smp  |  Drops {2}/{3}",
    engine.ProcessMs, engine.Dsp.PluginLatency, engine.Drops, engine.MonitorDrops);
  }

  void MarkDirty() { dirty = true; UpdateProfileLabel(); }
  void UpdateProfileLabel() { profileBadge.Text = profileName + (dirty ? " *" : ""); }

  void ScheduleSessionSave() {
   if (preview) return;
   autosaveTimer.Stop();
   autosaveTimer.Start();
  }

  void PersistSession() {
   autosaveTimer.Stop();
   if (preview || (!sessionRestored && chain.Nodes.Count == 0 && activeProfilePath == null)) return;
   AppPaths.EnsureData();
   string backup = sessionRestored ? null : Path.Combine(AppPaths.Data, "Last session - recovery " + Guid.NewGuid().ToString("N") + ".json");
   chain.Snapshot(trimSlider.Value).Write(AppPaths.Session, backup);
   sessionRestored = true;
  }

  void PersistSessionQuiet() {
   try { PersistSession(); }
   catch (Exception ex) { statusLbl.Text = "Could not save the last session: " + ex.Message; }
  }

  void SaveCurrentOrPrompt() {
   if (!String.IsNullOrEmpty(activeProfilePath) && File.Exists(activeProfilePath)) {
    chain.Snapshot(trimSlider.Value).Write(activeProfilePath);
    dirty = false;
    UpdateProfileLabel();
    PersistSessionQuiet();
    statusLbl.Text = "Saved profile '" + profileName + "'.";
    return;
   }
   SaveProfileAs();
  }

  void SaveProfileAs() {
   AppPaths.EnsureData();
   using (var d = new SaveFileDialog { InitialDirectory = AppPaths.Profiles, Filter = "Voice Studio profile (*.json)|*.json", FileName = "My voice chain.json" }) {
    if (d.ShowDialog(this) == DialogResult.OK) {
     chain.Snapshot(trimSlider.Value).Write(d.FileName);
     activeProfilePath = d.FileName;
     profileName = Path.GetFileNameWithoutExtension(d.FileName);
     dirty = false;
     UpdateProfileLabel();
     PersistSessionQuiet();
     statusLbl.Text = "Saved profile '" + profileName + "'.";
    }
   }
  }

  void OpenProfilesMenu() {
   AppPaths.EnsureData();
   if (profilesMenu != null) { profilesMenu.Dispose(); profilesMenu = null; }
   var menu = new ContextMenuStrip { Renderer = menuRenderer, ShowImageMargin = false, Font = Font };
   if (Directory.Exists(AppPaths.Profiles)) {
    var files = Directory.GetFiles(AppPaths.Profiles, "*.json");
    if (files.Length > 0) {
     foreach (string file in files) {
      string f = file;
      var item = new ToolStripMenuItem(Path.GetFileNameWithoutExtension(f)) {
       Checked = String.Equals(f, activeProfilePath, StringComparison.OrdinalIgnoreCase)
      };
      item.Click += delegate { SafeAction(delegate { LoadProfileFromPath(f); }); };
      menu.Items.Add(item);
     }
     menu.Items.Add(new ToolStripSeparator());
    }
   }
   var loadOther = new ToolStripMenuItem("Load profile file...");
   loadOther.Click += delegate { SafeAction(LoadProfileBrowse); };
   var saveAs = new ToolStripMenuItem("Save profile as...");
   saveAs.Click += delegate { SafeAction(SaveProfileAs); };
   var clearChain = new ToolStripMenuItem("New empty chain") { Enabled = engine == null };
   clearChain.Click += delegate {
    chain.Dispose(); chain = new PluginChain(); trimSlider.Value = 0; activeProfilePath = null;
    profileName = "New profile"; dirty = false; UpdateList(0); PersistSessionQuiet();
   };
   menu.Items.Add(loadOther);
   menu.Items.Add(saveAs);
   menu.Items.Add(clearChain);
   profilesMenu = menu;
   menu.Show(profilesBtn, new Point(0, profilesBtn.Height + 2));
  }

  void LoadProfileBrowse() {
   using (var d = new OpenFileDialog { InitialDirectory = Directory.Exists(AppPaths.Profiles) ? AppPaths.Profiles : AppPaths.Data, Filter = "Voice Studio profile (*.json)|*.json" }) {
    if (d.ShowDialog(this) == DialogResult.OK) LoadProfileFromPath(d.FileName);
   }
  }

  void LoadProfileFromPath(string file) {
   if (engine != null && engine.Dsp.Pending != null) return;
   var p = ChainProfile.Read(file);
   if (p == null || p.Version != 2) {
    if (engine != null) throw new InvalidDataException("Stop audio before importing a legacy Nova-only profile.");
    using (var f = File.OpenRead(file)) {
     var old = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(f);
     old.Validate();
     var nova = chain.Nodes.Find(n => n.Vst2 != null && n.Name.IndexOf("Nova", StringComparison.OrdinalIgnoreCase) >= 0);
     if (nova == null || old.NovaState == null) throw new InvalidDataException("This old profile has no Nova state to import into the current chain.");
     nova.Load(old.NovaState);
     statusLbl.Text = "Imported legacy Nova settings.";
     MarkDirty();
     ScheduleSessionSave();
     return;
    }
   }
   var replacement = PluginChain.From(p);
   if (engine != null) {
    try {
     replacement.Start();
     var change = new ProfileSwitch(replacement, p.Gain, file);
     profilesBtn.Enabled = saveBtn.Enabled = chainList.Enabled = trimSlider.Enabled = editBtn.Enabled = bypassPluginBtn.Enabled = false;
     statusLbl.Text = "Switching to " + Path.GetFileNameWithoutExtension(file) + "...";
     engine.Dsp.Pending = change;
    } catch { replacement.Dispose(); throw; }
    return;
   }
   AdoptProfile(replacement, p.Gain, file);
  }

  // Called by the UI after the worker has finished with the previous chain,
  // or after Dispose has joined the worker during shutdown.
  void CompleteSwitch(bool stopped) {
   var change = engine.Dsp.Pending;
   if (change == null || (!change.Done && !stopped)) return;
   profilesBtn.Enabled = saveBtn.Enabled = chainList.Enabled = trimSlider.Enabled = true;
   if (!change.Done || change.Failure != null) {
    engine.Dsp.Pending = null;
    change.Next.Dispose();
    UpdateSelection();
    statusLbl.Text = change.Failure == null ? "Profile switch cancelled." : "Kept current profile. " + change.Failure.Message;
    return;
   }
   var dsp = engine.Dsp;
   if (stopped) engine = null;
   AdoptProfile(change.Next, change.Gain, change.FileName);
   dsp.Pending = null;
  }

  void AdoptProfile(PluginChain replacement, double gain, string file) {
   var previous = chain;
   chain = replacement;
   previous.Dispose();
   trimSlider.Value = gain;
   Publish();
   UpdateProfiling();
   activeProfilePath = file;
   profileName = Path.GetFileNameWithoutExtension(file);
   dirty = false;
   UpdateList(0);
   statusLbl.Text = "Loaded profile '" + profileName + "'.";
   ScheduleSessionSave();
  }

  void OpenSettings() {
   if (preview) return;
   var beforeBackend = startup.ParsedBackend;
   using (var dlg = new SettingsDialog(
    theme, startup,
    delegate(UiTheme nextTheme) { ApplyTheme(nextTheme); SaveStartupSafe(); },
    delegate(AudioBackend nextBackend) { SaveStartupSafe(); if (engine == null && nextBackend != beforeBackend) { RefreshDevices(); beforeBackend = nextBackend; } },
    delegate { SyncHotkeys(); SaveStartupSafe(); })) {
    dlg.ShowDialog(this);
   }
   SyncHotkeys();
   if (autoStartItem != null) autoStartItem.Checked = startup.AutoStart;
   if (minimizedItem != null) minimizedItem.Checked = startup.Minimized;
   if (windowsItem != null) try { windowsItem.Checked = WindowsStartup.Enabled; } catch {}
   SaveStartupSafe();
  }

  void SyncHotkeys() {
   if (preview || !IsHandleCreated) return;
   if (hotkeysRegistered) {
    UnregisterHotKey(Handle, HotkeyMuteId);
    UnregisterHotKey(Handle, HotkeyBypassId);
    hotkeysRegistered = false;
   }
   if (startup.Hotkeys) {
    bool a = RegisterHotKey(Handle, HotkeyMuteId, ModControl | ModShift | ModNoRepeat, (uint)Keys.M);
    bool b = RegisterHotKey(Handle, HotkeyBypassId, ModControl | ModShift | ModNoRepeat, (uint)Keys.B);
    hotkeysRegistered = a || b;
   }
  }

  Icon BuildAppIcon() {
   using (var bitmap = UiTheme.BuildBrandBitmap(theme, 32)) {
    IntPtr handle = bitmap.GetHicon();
    try { return (Icon)Icon.FromHandle(handle).Clone(); } finally { DestroyIcon(handle); }
   }
  }

  void InitializeTray() {
   trayMenu = new ContextMenuStrip { Renderer = menuRenderer };
   trayStatus = new ToolStripMenuItem("Audio stopped") { Enabled = false };
   trayMenu.Items.Add(trayStatus);
   trayMenu.Items.Add("Open Voice Studio", null, delegate { RestoreFromTray(); });
   trayMuteItem = new ToolStripMenuItem("Mute microphone") { CheckOnClick = false };
   trayMuteItem.Click += delegate { ToggleMute(); };
   trayBypassItem = new ToolStripMenuItem("Bypass all effects") { CheckOnClick = false };
   trayBypassItem.Click += delegate { ToggleBypassAll(); };
   trayMenu.Items.Add(trayMuteItem);
   trayMenu.Items.Add(trayBypassItem);
   trayMenu.Items.Add(new ToolStripSeparator());

   windowsItem = new ToolStripMenuItem("Start with Windows");
   try { windowsItem.Checked = WindowsStartup.Enabled; } catch { windowsItem.Enabled = false; }
   windowsItem.Click += delegate { SafeAction(delegate { WindowsStartup.Set(!windowsItem.Checked); windowsItem.Checked = WindowsStartup.Enabled; }); };
   autoStartItem = new ToolStripMenuItem("Start audio automatically") { CheckOnClick = true };
   minimizedItem = new ToolStripMenuItem("Start minimized to tray") { CheckOnClick = true };
   autoStartItem.CheckedChanged += delegate { if (startupReady) { startup.AutoStart = autoStartItem.Checked; if (!startup.AutoStart) CancelStartupRetry(); SaveStartupSafe(); } };
   minimizedItem.CheckedChanged += delegate { if (startupReady) { startup.Minimized = minimizedItem.Checked; SaveStartupSafe(); } };
   trayMenu.Items.Add(windowsItem);
   trayMenu.Items.Add(autoStartItem);
   trayMenu.Items.Add(minimizedItem);
   trayMenu.Items.Add(new ToolStripSeparator());
   trayMenu.Items.Add("Exit (stop audio)", null, delegate { RequestExit(); });

   trayIcon = BuildAppIcon();
   Icon = trayIcon;
   tray = new NotifyIcon { Icon = trayIcon, Text = "Voice Studio - audio stopped", ContextMenuStrip = trayMenu, Visible = true };
   tray.DoubleClick += delegate { RestoreFromTray(); };
  }

  void RestoreStartup() {
   try {
    startup = StartupSettings.Read(StartupSettings.FilePath);
    if (!String.IsNullOrEmpty(startup.Theme)) ApplyTheme(UiTheme.ParseOrDefault(startup.Theme));
    RefreshDevices();
    volSlider.Value = startup.Volume;
    abToggle.LeftSelected = !startup.Wet;
    bypassAll = startup.Bypass;
    muted = startup.Muted;
    if (autoStartItem != null) autoStartItem.Checked = startup.AutoStart;
    if (minimizedItem != null) minimizedItem.Checked = startup.Minimized;
    ApplyRememberedDevices();
    SyncHotkeys();
    Publish();
    startupReady = true;

    if (startup.Minimized && sessionRestored) { trayNotice = true; HideToTray(false); }

    if (startup.AutoStart && sessionRestored) {
     if (startup.PendingAutoStart) {
      startup.PendingAutoStart = false;
      SaveStartupSafe();
      RestoreFromTray();
      statusLbl.Text = "Previous automatic start did not complete cleanly. Review your plugins and press Start audio.";
      return;
     }
     startupRetry = new System.Windows.Forms.Timer { Interval = 1000 };
     startupRetry.Tick += delegate { TryStartupAudio(); };
     startupRetry.Start();
     TryStartupAudio();
    }
   } catch (Exception ex) {
    startupReady = false;
    if (captureDevices == null || renderDevices == null) RefreshDevices();
    statusLbl.Text = "Could not restore startup settings: " + ex.Message;
    RestoreFromTray();
   }
  }

  bool ApplyRememberedDevices() {
   return SelectRememberedDevices(false);
  }

  bool SelectRememberedDevices(bool strict) {
   if (String.IsNullOrEmpty(startup.Microphone) && String.IsNullOrEmpty(startup.MicrophoneId)) return false;
   Func<AudioDeviceInfo[], string, string, int> match = StartupSettings.FindDevice;
   if (strict) match = StartupSettings.FindExact;
   // Match against the very same snapshot shown in the selectors.
   input.SelectedIndex = match(captureDevices, startup.MicrophoneId, startup.Microphone);

   if (String.Equals(startup.Output, "Preview only", StringComparison.Ordinal)) output.SelectedIndex = 0;
   else {
    int outHit = match(renderDevices, startup.OutputId, startup.Output);
    output.SelectedIndex = outHit >= 0 ? outHit + 1 : -1;
   }

   if (String.Equals(startup.Listen, "Off - choose headphones", StringComparison.Ordinal)) listen.SelectedIndex = 0;
   else {
    int monHit = match(renderDevices, startup.ListenId, startup.Listen);
    listen.SelectedIndex = monHit >= 0 ? monHit + 1 : -1;
   }

   UpdateRoute();
   bool optionalMonitor = startup.Volume == 0 && output.SelectedIndex > 0;
   return input.SelectedIndex >= 0 && output.SelectedIndex >= 0 && (listen.SelectedIndex >= 0 || optionalMonitor)
    && (output.SelectedIndex > 0 || listen.SelectedIndex > 0)
    && (output.SelectedIndex <= 0 || output.SelectedIndex != listen.SelectedIndex) && !importing;
  }

  void TryStartupAudio() {
   if (engine != null) { CancelStartupRetry(); return; }
   startupAttempts++;
   string failure = "Saved audio devices are not ready.";
   try {
    if (startupAttempts > 1) RefreshDevices();
    if (ApplyRememberedDevices()) {
     startup.PendingAutoStart = true;
     SaveStartupSafe();
     Toggle();
     if (listen.SelectedIndex < 0) statusLbl.Text = "Live without muted headphones. Stop audio and refresh to reconnect them.";
     CancelStartupRetry();
     return;
    }
   } catch (Exception ex) { failure = ex.Message; }

   statusLbl.Text = "Waiting for saved audio devices (" + startupAttempts + "/60). " + failure;
   if (startupAttempts >= 60) {
    startup.PendingAutoStart = false;
    SaveStartupSafe();
    CancelStartupRetry();
    RestoreFromTray();
    statusLbl.Text = "Automatic start stopped. Check your saved devices and press Start audio. " + failure;
   }
  }

  void CancelStartupRetry() { if (startupRetry != null) { startupRetry.Stop(); startupRetry.Dispose(); startupRetry = null; } }

  void SaveStartup() {
   volumeSaveTimer.Stop();
   if (preview || !startupReady) return;
   if (reconnectTimer == null && input.SelectedIndex >= 0 && output.SelectedIndex >= 0) {
    var inDev = input.SelectedItem as AudioDeviceInfo;
    var outDev = output.SelectedItem as AudioDeviceInfo;
    var monDev = listen.SelectedItem as AudioDeviceInfo;
    startup.Microphone = input.Text; startup.MicrophoneId = inDev != null ? inDev.Id : "";
    startup.Output = output.Text; startup.OutputId = outDev != null ? outDev.Id : "";
    if (listen.SelectedIndex >= 0) {
     startup.Listen = listen.Text; startup.ListenId = monDev != null ? monDev.Id : "";
    }
   }
   startup.Volume = (int)Math.Round(volSlider.Value);
   startup.Wet = !abToggle.LeftSelected;
   startup.Bypass = bypassAll;
   startup.Muted = muted;
   startup.Theme = theme.Id;
   startup.Write(StartupSettings.FilePath);
  }

  void SaveStartupSafe() { try { SaveStartup(); } catch (Exception ex) { statusLbl.Text = "Could not save startup settings: " + ex.Message; } }

  void HideToTray(bool save = true) {
   // Keep ShowInTaskbar=true so WinForms does not destroy/recreate every child HWND on restore.
   foreach (var p in chain.Nodes) p.CloseEditor();
   Hide();
   timer.Interval = 1000;
   if (save) { SaveStartupSafe(); PersistSessionQuiet(); }
   if (!trayNotice) {
    trayNotice = true;
    tray.ShowBalloonTip(3000, "Voice Studio", engine != null ? "Audio keeps running. Double-click this icon to open; right-click to exit." : "Hidden in the system tray. Audio is stopped. Double-click to open.", ToolTipIcon.Info);
   }
  }

  internal void RestoreFromTray() {
   SuspendLayout();
   ShowInTaskbar = true;
   Show();
   WindowState = FormWindowState.Normal;
   timer.Interval = 33;
   ResumeLayout(true);
   Update();
   Activate();
  }

  internal void RequestExit() {
   if (importing) { RestoreFromTray(); statusLbl.Text = "Please wait for the plugin check to finish."; return; }
   exitRequested = true;
   Close();
  }

  void OnClosing(object sender, FormClosingEventArgs e) {
   bool shutdown = e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing;
   if (!preview && e.CloseReason == CloseReason.UserClosing && !exitRequested) { e.Cancel = true; HideToTray(); return; }
   if (importing && !shutdown) { e.Cancel = true; exitRequested = false; RestoreFromTray(); statusLbl.Text = "Please wait for the plugin check to finish."; return; }
   try {
    startup.PendingAutoStart = false;
    SaveStartup();
    Stop(false);
    PersistSession();
   } catch (Exception ex) {
    if (!shutdown) {
     RestoreFromTray();
     if (MessageBox.Show(this, "Could not save the last session: " + ex.Message + "\nClose anyway?", "Voice Studio", MessageBoxButtons.YesNo) == DialogResult.No) {
      e.Cancel = true; exitRequested = false; return;
     }
    }
   }
   ReleaseResources();
  }

  void ReleaseResources() {
   if (released) return;
   released = true;
   CancelStartupRetry();
   CancelReconnect();
   autosaveTimer.Stop(); autosaveTimer.Dispose();
   volumeSaveTimer.Stop(); volumeSaveTimer.Dispose();
   timer.Stop(); timer.Dispose();
   if (hotkeysRegistered && IsHandleCreated) {
    UnregisterHotKey(Handle, HotkeyMuteId);
    UnregisterHotKey(Handle, HotkeyBypassId);
    hotkeysRegistered = false;
   }
   if (engine != null) {
    engine.Dispose();
    if (engine.Dsp.Pending != null) engine.Dsp.Pending.Next.Dispose();
    engine = null;
   }
   chain.Dispose();
   if (tray != null) { tray.Visible = false; tray.Dispose(); }
   if (profilesMenu != null) { profilesMenu.Dispose(); profilesMenu = null; }
   if (trayMenu != null) trayMenu.Dispose();
   if (trayIcon != null) trayIcon.Dispose();
  }

  protected override void Dispose(bool disposing) {
   if (disposing) ReleaseResources();
   base.Dispose(disposing);
  }
 }
}
