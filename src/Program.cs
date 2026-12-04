using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;

namespace VoiceStudio {
 static class Program {
  [STAThread] static void Main(string[] args) {
   Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
   Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
   if (args.Length == 3 && args[0] == "--plugin-test") { PluginProbe.Run(args[1], args[2]); return; }
   if (args.Length == 4 && args[0] == "--render-logo") {
    var t = UiTheme.Parse(args[1]);
    int size = int.Parse(args[2]);
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[3])));
    using (var bmp = UiTheme.BuildBrandBitmap(t, size)) bmp.Save(args[3], ImageFormat.Png);
    return;
   }
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   if (args.Length == 3 && args[0] == "--render-design") {
    using (var window = new MainWindow(UiTheme.Parse(args[1]), true)) {
     window.Show(); Application.DoEvents(); window.Refresh(); Application.DoEvents();
     using (var bitmap = new Bitmap(window.Width, window.Height)) {
      window.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
      bitmap.Save(args[2]);
     }
    }
    return;
   }
   if (args.Length == 3 && args[0] == "--render-settings") {
    var s = new StartupSettings { AutoStart = true, Minimized = true, Hotkeys = true };
    using (var dlg = new SettingsDialog(UiTheme.Parse(args[1]), s, null, null, null)) {
     dlg.Show(); Application.DoEvents(); dlg.Refresh(); Application.DoEvents();
     using (var bitmap = new Bitmap(dlg.Width, dlg.Height)) {
      dlg.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
      bitmap.Save(args[2]);
     }
    }
    return;
   }
   bool first;
   using (var instance = new Mutex(true, "Local\\VoiceStudio.Public." + UiTheme.Default.Id, out first))
   using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\VoiceStudio.Public.Show." + UiTheme.Default.Id)) {
    if (!first) { show.Set(); return; }
    try {
     using (var window = new MainWindow()) {
      IntPtr handle = window.Handle;
      var wait = ThreadPool.RegisterWaitForSingleObject(show, delegate(object state, bool timedOut) {
       try { if (!window.IsDisposed) window.BeginInvoke((Action)window.RestoreFromTray); }
       catch (InvalidOperationException) {}
      }, null, Timeout.Infinite, false);
      try { Application.Run(window); }
      finally { wait.Unregister(null); }
     }
    } finally { instance.ReleaseMutex(); }
   }
  }
 }
}
