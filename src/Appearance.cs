using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace VoiceStudio {
 sealed class UiTheme {
  public string Id, Title;
  public Color Background, Panel, Raised, Border, Ink, Muted, Accent, AccentInk, Amber, Red;

  static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

  public static readonly UiTheme Graphite = new UiTheme {
   Id = "graphite", Title = "Graphite / Mint",
   Background = C(20, 21, 23), Panel = C(28, 30, 33), Raised = C(38, 41, 46), Border = C(49, 53, 59),
   Ink = C(237, 240, 242), Muted = C(154, 164, 173), Accent = C(113, 215, 184), AccentInk = C(12, 27, 22),
   Amber = C(245, 185, 113), Red = C(242, 109, 109)
  };

  public static readonly UiTheme Obsidian = new UiTheme {
   Id = "obsidian", Title = "Obsidian / Cyan",
   Background = C(15, 18, 24), Panel = C(22, 27, 36), Raised = C(32, 39, 52), Border = C(44, 54, 72),
   Ink = C(238, 242, 246), Muted = C(148, 163, 184), Accent = C(56, 189, 248), AccentInk = C(9, 23, 36),
   Amber = C(245, 185, 113), Red = C(242, 109, 109)
  };

  public static readonly UiTheme Carbon = new UiTheme {
   Id = "carbon", Title = "Carbon / Amber",
   Background = C(20, 20, 20), Panel = C(28, 28, 28), Raised = C(38, 38, 38), Border = C(51, 51, 51),
   Ink = C(242, 242, 242), Muted = C(161, 161, 170), Accent = C(245, 158, 11), AccentInk = C(28, 18, 4),
   Amber = C(245, 185, 113), Red = C(242, 109, 109)
  };

  public static readonly UiTheme[] All = { Graphite, Obsidian, Carbon };
  public static UiTheme Default { get { return Graphite; } }

  public static UiTheme Parse(string id) {
   if (String.IsNullOrWhiteSpace(id)) return Graphite;
   foreach (var t in All) if (String.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) return t;
   throw new ArgumentException("Unknown design: " + id);
  }

  public static UiTheme ParseOrDefault(string id) {
   if (String.IsNullOrWhiteSpace(id)) return Graphite;
   foreach (var t in All) if (String.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) return t;
   return Graphite;
  }

  [DllImport("dwmapi.dll")]
  static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

  public static void ApplyDarkTitleBar(IntPtr hwnd) {
   if (hwnd == IntPtr.Zero) return;
   try {
    int useDark = 1;
    if (DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int)) != 0)
     DwmSetWindowAttribute(hwnd, 19, ref useDark, sizeof(int));
   } catch {}
  }

  static GraphicsPath RoundedF(float x, float y, float w, float h, float r) {
   var path = new GraphicsPath();
   float d = Math.Max(1f, Math.Min(r * 2f, Math.Min(w, h)));
   path.AddArc(x, y, d, d, 180, 90);
   path.AddArc(x + w - d, y, d, d, 270, 90);
   path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
   path.AddArc(x, y + h - d, d, d, 90, 90);
   path.CloseFigure();
   return path;
  }

  // Option C: Voice Pulse Dark — 5 symmetric rounded pulse bars on dark squircle.
  public static void DrawBrandLogo(Graphics g, UiTheme theme, RectangleF bounds) {
   var t = theme ?? Default;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   g.PixelOffsetMode = PixelOffsetMode.HighQuality;
   float s = Math.Min(bounds.Width, bounds.Height) / 64f;
   float ox = bounds.X + (bounds.Width - 64f * s) * 0.5f;
   float oy = bounds.Y + (bounds.Height - 64f * s) * 0.5f;

   using (var frame = RoundedF(ox + 3f * s, oy + 3f * s, 58f * s, 58f * s, 16f * s)) {
    using (var fill = new SolidBrush(t.Background)) g.FillPath(fill, frame);
    using (var pen = new Pen(t.Border, Math.Max(1f, 3f * s))) g.DrawPath(pen, frame);
   }

   float[] xs = { 13f, 21f, 29f, 37f, 45f };
   float[] ys = { 27f, 19f, 12f, 19f, 27f };
   float[] hs = { 10f, 26f, 40f, 26f, 10f };
   bool[] isAccent = { false, true, true, true, false };

   using (var inkBrush = new SolidBrush(t.Ink))
   using (var accBrush = new SolidBrush(t.Accent)) {
    for (int i = 0; i < 5; i++) {
     using (var bar = RoundedF(ox + xs[i] * s, oy + ys[i] * s, 6f * s, hs[i] * s, 3f * s))
      g.FillPath(isAccent[i] ? accBrush : inkBrush, bar);
    }
   }
  }

  public static Bitmap BuildBrandBitmap(UiTheme theme, int size) {
   var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
   using (var g = Graphics.FromImage(bmp)) {
    g.Clear(Color.Transparent);
    DrawBrandLogo(g, theme, new RectangleF(0, 0, size, size));
   }
   return bmp;
  }
 }
}
