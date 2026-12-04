using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using VoiceStudio;

static class TestRunner {
 static void Assert(bool ok, string message) { if (!ok) throw new Exception(message); }
 static object Field(object f, string n) { return f.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f); }

 [STAThread] static int Main() {
  try {
   var report = new StringBuilder();
   TestStartup();
   report.AppendLine("PASS: startup settings, WASAPI ID/prefix migration, ambiguous rejection, and crash-guard recovery.");
   TestAudio();
   report.AppendLine("PASS: float/PCM DSP, smooth mute, peak latch, clip detect, output ceiling, and bypass.");
   TestMonitorAndVoiceLoop();
   report.AppendLine("PASS: dry/wet monitoring, latency alignment, zero-delay dry, and 5s voice check loop.");
   TestPortabilityAndCleanup();
   report.AppendLine("PASS: portable plugin fallback matching and safe Data\\Plugins cleanup boundary.");

   var block = new Block(1920);
   try {
    var h = block.Read(); h.flags = 3; h.recorded = 960; h.user = (UIntPtr)123;
    Marshal.StructureToPtr(h, block.Ptr, false);
    block.SetLength(1280);
    var got = block.Read();
    Assert(block.Flags == 3 && block.Recorded == 960 && got.length == 1280 && got.user == (UIntPtr)123, "Native audio header corruption");
   } finally { block.Free(); }
   report.AppendLine("PASS: driver-owned audio-header fields are preserved.");

   var p = new ChainProfile { Gain = 2.5 };
   string profile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "roundtrip.json");
   p.Write(profile);
   var round = ChainProfile.Read(profile);
   using (var chain = PluginChain.From(round)) { Assert(chain.Nodes.Count == 0 && round.Gain == 2.5, "Empty profile round trip"); }
   bool rejected = false;
   try { using (var bad = PluginChain.From(new ChainProfile { Gain = Double.NaN })) {} } catch (InvalidDataException) { rejected = true; }
   Assert(rejected, "Invalid gain accepted");
   report.AppendLine("PASS: public empty-profile round trip and validation.");

   var cap = AudioEngine.Devices(true, AudioBackend.Wasapi);
   var ren = AudioEngine.Devices(false, AudioBackend.Wasapi);
   Assert(cap != null && ren != null, "WASAPI enumeration returned null");
   report.AppendLine("PASS: WASAPI enumeration (" + cap.Count + " capture, " + ren.Count + " render).");

   Application.EnableVisualStyles();
   TestUiControlsAndSettings();
   report.AppendLine("PASS: DeviceSelector menu lifecycle and SettingsDialog theme switching.");
   foreach (var theme in UiTheme.All) {
    using (var bmp = UiTheme.BuildBrandBitmap(theme, 32)) {
     Assert(bmp.Width == 32 && bmp.Height == 32 && bmp.GetPixel(16, 16).A > 200, "Brand bitmap missing pixels for " + theme.Id);
    }
    using (var form = new MainWindow(theme, false)) {
     form.Show(); Application.DoEvents();
     IntPtr hBefore = form.Handle;
     Assert(form.Text == "Voice Studio", "Version leaked into window title");
     Assert(((PluginChain)Field(form, "chain")).Nodes.Count == 0, "Fresh install attempted to load private plugins");
     form.Close();
     Assert(!form.Visible && !form.IsDisposed && ((NotifyIcon)Field(form, "tray")).Visible, "Tray hide failed");
     Assert(form.Handle == hBefore, "Tray hide recreated window handle");
     form.RestoreFromTray();
     Assert(form.Visible && form.ShowInTaskbar, "Tray restore failed");
     Assert(form.Handle == hBefore, "Tray restore recreated window handle");
     form.RequestExit();
     Assert(form.IsDisposed, "Explicit exit failed");
    }
    report.AppendLine("PASS: " + theme.Id + " clean startup, empty chain, tray hide/restore/exit.");
   }

   Assert(typeof(MainWindow).Assembly.GetName().Version.ToString() == "1.2.0.0", "Wrong assembly version");
   report.AppendLine("PASS: assembly version 1.2.0.0; no bundled third-party effect required.");
   File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-results.txt"), report.ToString());
   Console.WriteLine(report);
   return 0;
  } catch (Exception e) {
   Console.Error.WriteLine(e);
   return 1;
  }
 }

 static void TestStartup() {
  Assert(StartupSettings.Find(new[] { "Cable", "Headphones" }, "Cable") == 0, "Initial routing");
  Assert(StartupSettings.Find(new[] { "Headphones", "Cable" }, "Cable") == 1, "Device reordering");
  Assert(StartupSettings.Find(new[] { "Headphones" }, "Cable") == -1, "Missing device fallback");
  Assert(StartupSettings.Find(new[] { "Cable", "Cable" }, "Cable") == -1, "Ambiguous route");

  var devs = new[] {
   new AudioDeviceInfo { Id = "id-cable-1", Name = "CABLE Input (VB-Audio Virtual Cable)" },
   new AudioDeviceInfo { Id = "id-cable-16", Name = "CABLE In 16ch (VB-Audio Virtual Cable)" },
   new AudioDeviceInfo { Id = "id-fifine", Name = "Microphone (2- fifine Microphone)" }
  };
  Assert(StartupSettings.FindDevice(devs, "id-fifine", "Old Name") == 2, "Exact ID match failed");
  Assert(StartupSettings.FindDevice(devs, "", "Microphone (2- fifine Microphon") == 2, "WinMM 31-char prefix migration failed");
  Assert(StartupSettings.FindDevice(devs, "", "CABLE Input (VB-Audio Virtual C") == 0, "Unique cable prefix migration failed");
  Assert(StartupSettings.FindDevice(devs, "", "CABLE In (ambiguous prefix)") == -1, "Non-matching long name matched");
  var ambig = new[] {
   new AudioDeviceInfo { Id = "a", Name = "USB Audio Device (1) Very Long Name" },
   new AudioDeviceInfo { Id = "b", Name = "USB Audio Device (2) Very Long Name" }
  };
  Assert(StartupSettings.FindDevice(ambig, "", "USB Audio Device") == -1, "Short prefix matched unexpectedly");

  string path = StartupSettings.FilePath;
  byte[] prior = File.Exists(path) ? File.ReadAllBytes(path) : null;
  try {
   new StartupSettings {
    Microphone = "Missing test microphone", Output = "Missing test cable", Listen = "Off - choose headphones",
    Volume = 0, AutoStart = true, Minimized = false, Wet = true, PendingAutoStart = true
   }.Write(path);
   var saved = StartupSettings.Read(path);
   Assert(saved.Volume == 0 && saved.AutoStart && saved.Wet && saved.Theme == "graphite" && saved.Backend == "Wasapi" && saved.Hotkeys, "Settings defaults/round trip");

   using (var form = new MainWindow(UiTheme.Graphite, false)) {
    form.Show(); Application.DoEvents();
    Assert(Math.Abs(((DarkSlider)Field(form, "volSlider")).Value) < 0.01, "Monitor mute restoration");
    Assert(((DeviceSelector)Field(form, "input")).SelectedIndex == -1 && ((DeviceSelector)Field(form, "output")).SelectedIndex == -1, "Unsafe route fallback");
    Assert(Field(form, "engine") == null, "Started with missing saved device or crash guard");
    form.RequestExit();
   }
   var after = StartupSettings.Read(path);
   Assert(after.Microphone == "Missing test microphone", "Lost remembered missing route");
   Assert(!after.PendingAutoStart, "Crash guard did not clear PendingAutoStart");
  } finally {
   if (prior == null) { if (File.Exists(path)) File.Delete(path); }
   else File.WriteAllBytes(path, prior);
  }
 }

 static void TestAudio() {
  var d = new Dsp { Chain = new PluginChain(), Config = new Settings { Bypass = true } };
  short[] input = new short[480], output = new short[960];
  for (int i = 0; i < 480; i++) input[i] = (short)(i * 30 - 7000);
  d.Process(input, output, 480);
  for (int i = 0; i < 480; i++) Assert(output[2 * i] == output[2 * i + 1] && Math.Abs(output[2 * i] - input[i]) <= 1, "Passthrough mismatch");

  d.Config = new Settings { Gain = 24 };
  for (int b = 0; b < 100; b++) {
   for (int i = 0; i < 480; i++) input[i] = 30000;
   d.Process(input, output, 480);
  }
  foreach (short s in output) Assert(Math.Abs((int)s) <= 29205, "Ceiling exceeded");

  float inP, outP; bool clipped;
  d.ReadAndResetPeaks(out inP, out outP, out clipped);
  Assert(inP > 0.9f && outP > 0.85f && clipped, "Peak latch or clip detection failed");
  d.ReadAndResetPeaks(out inP, out outP, out clipped);
  Assert(inP == 0f && outP == 0f && !clipped, "Peak latch did not reset");

  d.Muted = true;
  float[] fIn = new float[480], fOut = new float[960];
  for (int i = 0; i < 480; i++) fIn[i] = 0.5f;
  for (int b = 0; b < 20; b++) d.ProcessFloat(fIn, fOut, 480);
  Assert(Math.Abs(fOut[958]) < 0.001f, "Smooth mute did not silence output");

  d.Muted = false;
  for (int b = 0; b < 20; b++) d.ProcessFloat(fIn, fOut, 480);
  d.Config = new Settings { Bypass = true, Gain = 24 };
  for (int b = 0; b < 100; b++) {
   for (int i = 0; i < 480; i++) input[i] = 8000;
   d.Process(input, output, 480);
  }
  Assert(Math.Abs(output[0] - 8000) <= 1, "Bypass did not skip output trim");
 }

 static void TestMonitorAndVoiceLoop() {
  var m = new MonitorMix { Wet = false, Volume = 1, DelaySamples = 512 };
  short[] raw = new short[480], wet = new short[960], outbuf = new short[960];
  for (int b = 0; b < 8; b++) {
   for (int i = 0; i < 480; i++) { raw[i] = (short)((b * 480 + i) % 2000); wet[i * 2] = wet[i * 2 + 1] = 8000; }
   m.Process(raw, wet, outbuf, 480);
   if (b > 2) for (int i = 0; i < 480; i++) Assert(Math.Abs(outbuf[2 * i] - (b * 480 + i - 512) % 2000) <= 1, "Dry alignment failed");
  }
  m.Wet = true; m.Process(raw, wet, outbuf, 480);
  Assert(Math.Abs(outbuf[958] - 8000) <= 1, "Wet transition failed");
  m.Volume = 0; m.Process(raw, wet, outbuf, 480);
  Assert(outbuf[958] == 0 && wet[958] == 8000, "Monitor volume changed app output");
  m = new MonitorMix { Wet = false, Volume = 1, DelaySamples = 0 };
  for (int i = 0; i < 480; i++) raw[i] = 4000;
  for (int b = 0; b < 3; b++) m.Process(raw, wet, outbuf, 480);
  Assert(Math.Abs(outbuf[958] - 4000) <= 1, "Zero-latency dry failed");

  var loop = new VoiceCheckLoop();
  loop.StartRecording();
  Assert(loop.State == VoiceCheckState.Recording, "VoiceLoop did not enter Recording");
  float[] mic = new float[480], eng = new float[480];
  for (int b = 0; b < 12; b++) {
   for (int i = 0; i < 480; i++) mic[i] = 0.25f;
   Assert(!loop.ProcessBlock(mic, eng, 480), "Reported playing during recording");
  }
  loop.FinishRecordingOrStop();
  Assert(loop.State == VoiceCheckState.Playing, "VoiceLoop did not transition to Playing");
  for (int i = 0; i < 480; i++) mic[i] = -0.9f;
  Assert(loop.ProcessBlock(mic, eng, 480), "ProcessBlock did not report loop playback");
  Assert(Math.Abs(eng[0] - 0.25f) < 0.001f, "Loop playback did not output recorded sample");
 }

 static void TestPortabilityAndCleanup() {
  string tempRoot = Path.Combine(Path.GetTempPath(), "vs-test-" + Guid.NewGuid().ToString("N"));
  string pluginsRoot = Path.Combine(tempRoot, "Plugins");
  string g1 = Path.Combine(pluginsRoot, "guid1");
  string outside = Path.Combine(tempRoot, "External");
  Directory.CreateDirectory(g1);
  Directory.CreateDirectory(outside);
  string fakeDll = Path.Combine(g1, "TDR Nova.dll");
  File.WriteAllBytes(fakeDll, new byte[] { 1, 2, 3 });
  string extDll = Path.Combine(outside, "Other.dll");
  File.WriteAllBytes(extDll, new byte[] { 4, 5, 6 });
  try {
   string hit = PluginNode.FindPortableMatch(@"Data\Plugins\oldguid\TDR Nova.dll", pluginsRoot);
   Assert(String.Equals(hit, fakeDll, StringComparison.OrdinalIgnoreCase), "Portable match failed");
   string managed = PluginChain.GetManagedFolder(fakeDll, pluginsRoot);
   Assert(String.Equals(managed, g1, StringComparison.OrdinalIgnoreCase), "Managed folder lookup failed");
   Assert(PluginChain.GetManagedFolder(extDll, pluginsRoot) == null, "External folder wrongly marked as managed");
  } finally {
   try { Directory.Delete(tempRoot, true); } catch {}
  }
 }

 static void TestUiControlsAndSettings() {
  using (var host = new Form { Size = new System.Drawing.Size(400, 300) }) {
   var sel = new DeviceSelector { Width = 220 };
   sel.SetItems(new object[] { "One", "Two", "Three" }, 0);
   host.Controls.Add(sel);
   host.Show();
   Application.DoEvents();
   sel.OpenMenu();
   Application.DoEvents();
   var menu = (ContextMenuStrip)Field(sel, "activeMenu");
   Assert(menu != null && menu.Items.Count == 3, "DeviceSelector menu did not populate");
   menu.Items[1].PerformClick();
   menu.Close();
   Application.DoEvents();
   Assert(sel.SelectedIndex == 1 && !menu.IsDisposed, "DeviceSelector menu threw or disposed prematurely");
  }

  var s = new StartupSettings();
  UiTheme switched = null;
  using (var dlg = new SettingsDialog(UiTheme.Graphite, s, delegate(UiTheme t) { switched = t; }, null, null)) {
   dlg.Show();
   Application.DoEvents();
   var btns = (System.Collections.Generic.List<DarkButton>)Field(dlg, "themeBtns");
   foreach (var btn in btns) {
    Assert(btn.Parent != null && btn.Bottom <= btn.Parent.ClientSize.Height, "Theme button clipped vertically");
   }
   dlg.SelectTheme(UiTheme.Obsidian);
   Assert(switched == UiTheme.Obsidian && s.Theme == "obsidian", "SettingsDialog Obsidian switch failed");
   dlg.SelectTheme(UiTheme.Carbon);
   Assert(switched == UiTheme.Carbon && s.Theme == "carbon", "SettingsDialog Carbon switch failed");
   dlg.SelectTheme(UiTheme.Graphite);
   Assert(switched == UiTheme.Graphite && s.Theme == "graphite", "SettingsDialog Graphite switch failed");
  }
 }
}
