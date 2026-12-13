using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VoiceStudio {
 static class GdiHelper {
  public static GraphicsPath RoundedRect(Rectangle r, int radius) {
   var path = new GraphicsPath();
   int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
   path.AddArc(r.X, r.Y, d, d, 180, 90);
   path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
   path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
   path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
   path.CloseFigure();
   return path;
  }

  public static void FillRounded(Graphics g, Color color, Rectangle r, int radius) {
   using (var path = RoundedRect(r, radius))
   using (var brush = new SolidBrush(color))
    g.FillPath(brush, path);
  }

  public static void DrawRounded(Graphics g, Color color, Rectangle r, int radius, float width = 1f) {
   if (r.Width <= 1 || r.Height <= 1) return;
   using (var path = RoundedRect(r, radius))
   using (var pen = new Pen(color, width))
    g.DrawPath(pen, path);
  }

  public static Color Blend(Color a, Color b, float t) {
   t = Math.Max(0f, Math.Min(1f, t));
   return Color.FromArgb(
    (int)(a.R + (b.R - a.R) * t),
    (int)(a.G + (b.G - a.G) * t),
    (int)(a.B + (b.B - a.B) * t));
  }
 }

 sealed class DarkMenuColorTable : ProfessionalColorTable {
  readonly UiTheme t;
  public DarkMenuColorTable(UiTheme theme) { t = theme; }
  public override Color MenuBorder { get { return t.Border; } }
  public override Color MenuItemBorder { get { return t.Accent; } }
  public override Color MenuItemSelected { get { return t.Raised; } }
  public override Color MenuStripGradientBegin { get { return t.Panel; } }
  public override Color MenuStripGradientEnd { get { return t.Panel; } }
  public override Color MenuItemSelectedGradientBegin { get { return t.Raised; } }
  public override Color MenuItemSelectedGradientEnd { get { return t.Raised; } }
  public override Color MenuItemPressedGradientBegin { get { return t.Raised; } }
  public override Color MenuItemPressedGradientEnd { get { return t.Raised; } }
  public override Color ToolStripDropDownBackground { get { return t.Panel; } }
  public override Color ImageMarginGradientBegin { get { return t.Panel; } }
  public override Color ImageMarginGradientMiddle { get { return t.Panel; } }
  public override Color ImageMarginGradientEnd { get { return t.Panel; } }
  public override Color SeparatorDark { get { return t.Border; } }
  public override Color SeparatorLight { get { return t.Border; } }
  public override Color CheckBackground { get { return t.Raised; } }
  public override Color CheckSelectedBackground { get { return t.Raised; } }
 }

 sealed class DarkMenuRenderer : ToolStripProfessionalRenderer {
  UiTheme t;
  public DarkMenuRenderer(UiTheme theme) : base(new DarkMenuColorTable(theme)) { t = theme; RoundedEdges = false; }
  public void SetTheme(UiTheme theme) { t = theme; }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
   e.TextColor = e.Item.Enabled ? t.Ink : t.Muted;
   base.OnRenderItemText(e);
  }
  protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
   var r = new Rectangle(e.ImageRectangle.X + 2, e.ImageRectangle.Y + 2, 12, 12);
   e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
   GdiHelper.FillRounded(e.Graphics, t.Accent, r, 3);
   using (var pen = new Pen(t.AccentInk, 2f)) {
    e.Graphics.DrawLines(pen, new[] { new Point(r.X + 3, r.Y + 6), new Point(r.X + 5, r.Y + 9), new Point(r.X + 10, r.Y + 3) });
   }
  }
 }

 sealed class CardPanel : Panel {
  UiTheme theme = UiTheme.Default;
  public int Radius = 8;
  public CardPanel() {
   DoubleBuffered = true;
   ResizeRedraw = true;
  }
  public void ApplyTheme(UiTheme t) {
   theme = t;
   BackColor = t.Panel;
   ForeColor = t.Ink;
   Invalidate();
  }
  protected override void OnPaintBackground(PaintEventArgs e) {
   Color parentBg = Parent != null ? Parent.BackColor : theme.Background;
   e.Graphics.Clear(parentBg);
   e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
   var rect = new Rectangle(0, 0, Width - 1, Height - 1);
   GdiHelper.FillRounded(e.Graphics, theme.Panel, rect, Radius);
   GdiHelper.DrawRounded(e.Graphics, theme.Border, rect, Radius);
  }
 }

 enum DarkButtonVariant { Standard, Accent, DangerOutline, ActiveOutline }

 sealed class DarkButton : Control {
  UiTheme theme = UiTheme.Default;
  DarkButtonVariant variant = DarkButtonVariant.Standard;
  bool hover, down;
  public bool ShowDot;
  public Color DotColor;
  public string Chevron;

  public DarkButton() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Cursor = Cursors.Hand;
   Font = new Font("Segoe UI", 9.5f);
   Size = new Size(110, 32);
  }

  public DarkButtonVariant Variant { get { return variant; } set { variant = value; Invalidate(); } }
  public void ApplyTheme(UiTheme t) { theme = t; ForeColor = t.Ink; Invalidate(); }
  protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
  protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { down = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
  protected override void OnKeyDown(KeyEventArgs e) { if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)) { OnClick(EventArgs.Empty); e.Handled = true; } base.OnKeyDown(e); }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   var rect = new Rectangle(0, 0, Width - 1, Height - 1);
   Color fill = theme.Raised;
   Color border = theme.Border;
   Color text = theme.Ink;

   if (variant == DarkButtonVariant.Accent) {
    fill = theme.Accent;
    border = theme.Accent;
    text = theme.AccentInk;
   } else if (variant == DarkButtonVariant.DangerOutline) {
    fill = GdiHelper.Blend(theme.Panel, theme.Red, 0.16f);
    border = theme.Red;
    text = theme.Red;
   } else if (variant == DarkButtonVariant.ActiveOutline) {
    fill = theme.Raised;
    border = theme.Accent;
    text = theme.Ink;
   }

   if (!Enabled) {
    fill = GdiHelper.Blend(theme.Panel, theme.Raised, 0.45f);
    border = theme.Border;
    text = theme.Muted;
   } else if (down) {
    fill = GdiHelper.Blend(fill, Color.Black, 0.14f);
   } else if (hover) {
    fill = variant == DarkButtonVariant.Accent ? GdiHelper.Blend(fill, Color.White, 0.12f) : GdiHelper.Blend(fill, theme.Ink, 0.08f);
   }

   GdiHelper.FillRounded(g, fill, rect, 6);
   GdiHelper.DrawRounded(g, border, rect, 6);

   var textRect = new Rectangle(8, 0, Width - 16, Height);
   TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
   if (ShowDot) {
    int d = 7;
    Color dc = DotColor.IsEmpty ? theme.Accent : DotColor;
    using (var b = new SolidBrush(Enabled ? dc : theme.Muted))
     g.FillEllipse(b, 12, (Height - d) / 2, d, d);
    textRect = new Rectangle(24, 0, Width - 32, Height);
    flags |= TextFormatFlags.HorizontalCenter;
   } else if (!String.IsNullOrEmpty(Chevron)) {
    textRect = new Rectangle(10, 0, Width - 26, Height);
    flags |= TextFormatFlags.Left;
    TextRenderer.DrawText(g, Chevron, Font, new Rectangle(Width - 22, 0, 16, Height), Enabled ? theme.Muted : theme.Border, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
   } else {
    flags |= TextFormatFlags.HorizontalCenter;
   }
   TextRenderer.DrawText(g, Text, Font, textRect, text, flags);
  }
 }

 sealed class DeviceSelector : Control {
  UiTheme theme = UiTheme.Default;
  readonly List<object> items = new List<object>();
  ContextMenuStrip activeMenu;
  int selectedIndex = -1;
  bool hover;
  public event EventHandler SelectedIndexChanged;

  public DeviceSelector() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Cursor = Cursors.Hand;
   Font = new Font("Segoe UI", 9.5f);
   Height = 34;
  }

  public int Count { get { return items.Count; } }
  public int SelectedIndex {
   get { return selectedIndex; }
   set {
    int clamped = value >= 0 && value < items.Count ? value : -1;
    if (selectedIndex == clamped) return;
    selectedIndex = clamped;
    Invalidate();
    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
   }
  }
  public object SelectedItem { get { return selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null; } }
  public override string Text { get { return SelectedItem != null ? SelectedItem.ToString() : "Select..."; } }

  public void SetItems(IEnumerable<object> newItems, int selectIdx) {
   items.Clear();
   if (newItems != null) items.AddRange(newItems);
   selectedIndex = selectIdx >= 0 && selectIdx < items.Count ? selectIdx : -1;
   Invalidate();
  }

  public string[] ItemNames() {
   var arr = new string[items.Count];
   for (int i = 0; i < items.Count; i++) arr[i] = items[i].ToString();
   return arr;
  }

  public void ApplyTheme(UiTheme t) { theme = t; Invalidate(); }
  protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { Focus(); OpenMenu(); } base.OnMouseDown(e); }

  internal void OpenMenu() {
   if (items.Count == 0) return;
   if (activeMenu != null) { activeMenu.Dispose(); activeMenu = null; }
   var menu = new ContextMenuStrip {
    Renderer = new DarkMenuRenderer(theme),
    ShowImageMargin = false,
    Font = Font,
    MinimumSize = new Size(Math.Max(120, Width), 0)
   };
   for (int i = 0; i < items.Count; i++) {
    int idx = i;
    var item = new ToolStripMenuItem(items[i].ToString()) { Checked = idx == selectedIndex };
    item.Click += delegate { SelectedIndex = idx; };
    menu.Items.Add(item);
   }
   activeMenu = menu;
   menu.Show(this, new Point(0, Height + 2));
  }

  protected override void Dispose(bool disposing) {
   if (disposing && activeMenu != null) { activeMenu.Dispose(); activeMenu = null; }
   base.Dispose(disposing);
  }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   var rect = new Rectangle(0, 0, Width - 1, Height - 1);
   Color fill = Enabled ? (hover ? GdiHelper.Blend(theme.Raised, theme.Ink, 0.06f) : theme.Raised) : GdiHelper.Blend(theme.Panel, theme.Raised, 0.5f);
   GdiHelper.FillRounded(g, fill, rect, 6);
   GdiHelper.DrawRounded(g, hover && Enabled ? theme.Accent : theme.Border, rect, 6);
   string label = SelectedItem != null ? SelectedItem.ToString() : (items.Count == 0 ? "No devices found" : "Select device...");
   Color textColor = !Enabled ? theme.Muted : (SelectedItem != null ? theme.Ink : theme.Muted);
   TextRenderer.DrawText(g, label, Font, new Rectangle(10, 0, Width - 28, Height), textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
   TextRenderer.DrawText(g, "\u25BE", Font, new Rectangle(Width - 22, 0, 16, Height), theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
  }
 }

 sealed class VuMeterBar : Control {
  UiTheme theme = UiTheme.Default;
  double levelDb = -90, peakDb = -90;
  int peakHoldTicks, clipHoldTicks;

  public VuMeterBar() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Height = 10;
  }

  public double CurrentDb { get { return levelDb; } }
  public bool IsClipped { get { return clipHoldTicks > 0; } }

  public void ApplyTheme(UiTheme t) { theme = t; Invalidate(); }

  public void UpdateReading(float linearPeak, bool clipped) {
   if (linearPeak <= 1e-6f && !clipped && levelDb <= -90 && peakDb <= -90 && clipHoldTicks == 0) return;
   double db = linearPeak <= 1e-6f ? -90 : 20.0 * Math.Log10(linearPeak);
   db = Math.Max(-90, Math.Min(0, db));
   if (db >= levelDb) levelDb = db;
   else levelDb = Math.Max(-90, levelDb - 2.2);

   if (db >= peakDb) { peakDb = db; peakHoldTicks = 24; }
   else if (peakHoldTicks > 0) peakHoldTicks--;
   else peakDb = Math.Max(-90, peakDb - 1.4);

   if (clipped) clipHoldTicks = 30;
   else if (clipHoldTicks > 0) clipHoldTicks--;
   Invalidate();
  }

  public void Reset() {
   levelDb = peakDb = -90;
   peakHoldTicks = clipHoldTicks = 0;
   Invalidate();
  }

  static double Pct(double db) { return Math.Max(0.0, Math.Min(1.0, (db + 60.0) / 60.0)); }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   var rect = new Rectangle(0, 0, Width - 1, Height - 1);
   GdiHelper.FillRounded(g, Color.FromArgb(14, 16, 18), rect, 3);
   GdiHelper.DrawRounded(g, clipHoldTicks > 0 ? theme.Red : theme.Border, rect, 3);

   int innerW = Math.Max(0, Width - 4);
   int innerH = Math.Max(2, Height - 4);
   double fillPct = Pct(levelDb);
   int fillW = (int)Math.Round(innerW * fillPct);
   if (fillW > 0) {
    // Segmented Mint -> Amber -> Red regions without expensive PathGradientBrush allocations.
    int z1 = (int)(innerW * 0.72);
    int z2 = (int)(innerW * 0.88);
    int w1 = Math.Min(fillW, z1);
    if (w1 > 0) using (var b = new SolidBrush(theme.Accent)) g.FillRectangle(b, 2, 2, w1, innerH);
    if (fillW > z1) {
     int w2 = Math.Min(fillW, z2) - z1;
     if (w2 > 0) using (var b = new SolidBrush(theme.Amber)) g.FillRectangle(b, 2 + z1, 2, w2, innerH);
    }
    if (fillW > z2) {
     int w3 = fillW - z2;
     if (w3 > 0) using (var b = new SolidBrush(theme.Red)) g.FillRectangle(b, 2 + z2, 2, w3, innerH);
    }
   }

   double peakPct = Pct(peakDb);
   if (peakPct > 0.01) {
    int px = Math.Min(Width - 4, Math.Max(2, 2 + (int)Math.Round(innerW * peakPct)));
    using (var p = new Pen(clipHoldTicks > 0 ? theme.Red : Color.White, 2f))
     g.DrawLine(p, px, 2, px, Height - 3);
   }
  }
 }

 sealed class DarkSlider : Control {
  UiTheme theme = UiTheme.Default;
  double min = 0, max = 100, val = 25, step = 1, def = 25;
  bool dragging, hover;
  public event EventHandler ValueChanged;

  public DarkSlider() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Cursor = Cursors.Hand;
   Height = 24;
  }

  public double Minimum { get { return min; } set { min = value; Value = val; } }
  public double Maximum { get { return max; } set { max = value; Value = val; } }
  public double Step { get { return step; } set { step = value > 0 ? value : 1; } }
  public double DefaultValue { get { return def; } set { def = value; } }

  public double Value {
   get { return val; }
   set {
    double snapped = Math.Round(value / step) * step;
    double clamped = Math.Max(min, Math.Min(max, Math.Round(snapped, 4)));
    if (Math.Abs(val - clamped) < 1e-6) return;
    val = clamped;
    Invalidate();
    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
   }
  }

  public void ApplyTheme(UiTheme t) { theme = t; Invalidate(); }
  protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
  protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnDoubleClick(EventArgs e) { if (Enabled) Value = def; base.OnDoubleClick(e); }

  protected override void OnMouseDown(MouseEventArgs e) {
   if (Enabled && e.Button == MouseButtons.Left) { Focus(); dragging = true; UpdateFromX(e.X); }
   base.OnMouseDown(e);
  }
  protected override void OnMouseMove(MouseEventArgs e) { if (dragging) UpdateFromX(e.X); base.OnMouseMove(e); }
  protected override void OnMouseUp(MouseEventArgs e) { dragging = false; base.OnMouseUp(e); }
  protected override void OnMouseWheel(MouseEventArgs e) {
   if (Enabled) Value += e.Delta > 0 ? step : -step;
   base.OnMouseWheel(e);
  }
  protected override void OnKeyDown(KeyEventArgs e) {
   if (!Enabled) return;
   if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value += step; e.Handled = true; }
   else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value -= step; e.Handled = true; }
   base.OnKeyDown(e);
  }

  void UpdateFromX(int x) {
   int pad = 9;
   int span = Math.Max(1, Width - pad * 2);
   double t = Math.Max(0.0, Math.Min(1.0, (x - pad) / (double)span));
   Value = min + t * (max - min);
  }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   int pad = 9;
   int trackH = 6;
   int ty = (Height - trackH) / 2;
   int trackW = Math.Max(8, Width - pad * 2);
   var track = new Rectangle(pad, ty, trackW, trackH);
   GdiHelper.FillRounded(g, theme.Raised, track, 3);

   double t = max > min ? (val - min) / (max - min) : 0;
   int thumbX = pad + (int)Math.Round(t * trackW);
   if (min < 0 && max > 0) {
    int zeroX = pad + (int)Math.Round((-min / (max - min)) * trackW);
    int left = Math.Min(zeroX, thumbX);
    int w = Math.Abs(thumbX - zeroX);
    if (w > 1) GdiHelper.FillRounded(g, Enabled ? theme.Accent : theme.Muted, new Rectangle(left, ty, w, trackH), 3);
   } else {
    int w = Math.Max(0, thumbX - pad);
    if (w > 1) GdiHelper.FillRounded(g, Enabled ? theme.Accent : theme.Muted, new Rectangle(pad, ty, w, trackH), 3);
   }

   int r = hover || dragging ? 8 : 7;
   var thumbRect = new Rectangle(thumbX - r, Height / 2 - r, r * 2, r * 2);
   using (var b = new SolidBrush(Enabled ? theme.Accent : theme.Muted)) g.FillEllipse(b, thumbRect);
   using (var p = new Pen(theme.Background, 2f)) g.DrawEllipse(p, thumbRect);
  }
 }

 sealed class SegmentedToggle : Control {
  UiTheme theme = UiTheme.Default;
  bool leftSelected = true;
  public string LeftText = "A  Original (Dry)", RightText = "B  Processed (Wet)";
  public event EventHandler SelectionChanged;

  public SegmentedToggle() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Cursor = Cursors.Hand;
   Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
   Height = 36;
  }

  public bool LeftSelected {
   get { return leftSelected; }
   set {
    if (leftSelected == value) return;
    leftSelected = value;
    Invalidate();
    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
   }
  }

  public void ApplyTheme(UiTheme t) { theme = t; Invalidate(); }
  protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
  protected override void OnMouseDown(MouseEventArgs e) {
   if (Enabled && e.Button == MouseButtons.Left) {
    Focus();
    LeftSelected = e.X < Width / 2;
   }
   base.OnMouseDown(e);
  }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   var outer = new Rectangle(0, 0, Width - 1, Height - 1);
   GdiHelper.FillRounded(g, theme.Background, outer, 7);
   GdiHelper.DrawRounded(g, theme.Border, outer, 7);

   int half = Width / 2;
   var leftR = new Rectangle(3, 3, half - 4, Height - 7);
   var rightR = new Rectangle(half + 1, 3, Width - half - 5, Height - 7);
   var activeR = leftSelected ? leftR : rightR;

   GdiHelper.FillRounded(g, Enabled ? theme.Accent : theme.Raised, activeR, 5);
   Color activeInk = Enabled ? theme.AccentInk : theme.Muted;
   Color inactiveInk = theme.Muted;

   using (var bold = new Font(Font, FontStyle.Bold)) {
    TextRenderer.DrawText(g, LeftText, leftSelected ? bold : Font, leftR, leftSelected ? activeInk : inactiveInk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    TextRenderer.DrawText(g, RightText, !leftSelected ? bold : Font, rightR, !leftSelected ? activeInk : inactiveInk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
   }
  }
 }

 sealed class DarkToggleSwitch : Control {
  UiTheme theme = UiTheme.Default;
  bool isChecked;
  public event EventHandler CheckedChanged;

  public DarkToggleSwitch() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Cursor = Cursors.Hand;
   Size = new Size(42, 22);
  }

  public bool Checked {
   get { return isChecked; }
   set {
    if (isChecked == value) return;
    isChecked = value;
    Invalidate();
    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
   }
  }

  public void ApplyTheme(UiTheme t) { theme = t; Invalidate(); }
  protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
  protected override void OnMouseDown(MouseEventArgs e) { if (Enabled && e.Button == MouseButtons.Left) { Focus(); Checked = !Checked; } base.OnMouseDown(e); }
  protected override void OnKeyDown(KeyEventArgs e) { if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) { Checked = !Checked; e.Handled = true; } base.OnKeyDown(e); }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   int h = Math.Min(Height - 2, 20);
   int w = Math.Min(Width - 2, 40);
   int x = (Width - w) / 2;
   int y = (Height - h) / 2;
   var track = new Rectangle(x, y, w, h);
   Color bg = !Enabled ? theme.Panel : (isChecked ? theme.Accent : theme.Background);
   Color border = !Enabled ? theme.Border : (isChecked ? theme.Accent : theme.Border);
   GdiHelper.FillRounded(g, bg, track, h / 2);
   GdiHelper.DrawRounded(g, border, track, h / 2);

   int knob = h - 6;
   int kx = isChecked ? x + w - knob - 3 : x + 3;
   Color knobColor = !Enabled ? theme.Muted : (isChecked ? theme.AccentInk : theme.Muted);
   using (var b = new SolidBrush(knobColor)) g.FillEllipse(b, kx, y + 3, knob, knob);
  }
 }

 sealed class SmoothTableLayoutPanel : TableLayoutPanel {
  public SmoothTableLayoutPanel() {
   DoubleBuffered = true;
   ResizeRedraw = true;
  }
 }

 sealed class BrandLogoBox : Control {
  UiTheme theme = UiTheme.Default;
  public BrandLogoBox() {
   SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   Size = new Size(30, 30);
  }
  public void ApplyTheme(UiTheme t) { theme = t ?? UiTheme.Default; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
   UiTheme.DrawBrandLogo(e.Graphics, theme, new RectangleF(0, 0, Width, Height));
  }
 }

 sealed class ChainRowItem {
  public string Name, Format;
  public string Timing;
  public double LatencyMs;
  public bool Enabled;
 }

 sealed class PluginChainControl : Panel {
  UiTheme theme = UiTheme.Default;
  readonly List<ChainRowItem> items = new List<ChainRowItem>();
  int selectedIndex = -1, hoverIndex = -1, hoverBtn = -1; // btn: 0=pill, 1=edit, 2=up, 3=down
  int dragSource = -1, dragStartY;
  bool draggingRow;
  int scrollOffset;
  const int RowHeight = 48;
  const int RowGap = 6;

  public event EventHandler SelectedIndexChanged;
  public event Action<int> ToggleBypassRequested;
  public event Action<int> OpenEditorRequested;
  public event Action<int, int> MoveRequested;
  public event Action<string[]> FilesDropped;

  public PluginChainControl() {
   DoubleBuffered = true;
   ResizeRedraw = true;
   AllowDrop = true;
   Font = new Font("Segoe UI", 10f);
  }

  public int SelectedIndex {
   get { return selectedIndex; }
   set {
    int c = items.Count == 0 ? -1 : Math.Max(0, Math.Min(items.Count - 1, value));
    if (selectedIndex == c) return;
    selectedIndex = c;
    Invalidate();
    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
   }
  }

  public void ApplyTheme(UiTheme t) { theme = t; BackColor = t.Panel; Invalidate(); }

  public void SetItems(List<ChainRowItem> rows, int selectIdx) {
   items.Clear();
   if (rows != null) items.AddRange(rows);
   selectedIndex = items.Count == 0 ? -1 : Math.Max(0, Math.Min(items.Count - 1, selectIdx));
   ClampScroll();
   Invalidate();
  }

  public void UpdateTimings(List<PluginNode> nodes, bool live) {
   bool changed = false;
   for (int i = 0; i < items.Count && i < nodes.Count; i++) {
    var node = nodes[i];
    string text = live && node.Enabled
     ? String.Format("DSP {0:0.000} ms  ·  {1:0.0}%", node.ProcessMs, node.ProcessMs * 10)
     : null;
    if (items[i].Timing != text) { items[i].Timing = text; changed = true; }
   }
   if (changed) Invalidate();
  }

  int RowPitch { get { return RowHeight + RowGap; } }
  void ClampScroll() {
   int total = items.Count * RowPitch;
   int maxScroll = Math.Max(0, total - Height);
   scrollOffset = Math.Max(0, Math.Min(maxScroll, scrollOffset));
  }

  Rectangle RowRect(int i) { return new Rectangle(0, i * RowPitch - scrollOffset, Math.Max(20, Width - 2), RowHeight); }
  Rectangle PillRect(Rectangle r) { return new Rectangle(r.X + 38, r.Y + 12, 46, 23); }
  Rectangle DownRect(Rectangle r) { return new Rectangle(r.Right - 30, r.Y + 10, 24, 28); }
  Rectangle UpRect(Rectangle r) { return new Rectangle(r.Right - 56, r.Y + 10, 24, 28); }
  Rectangle EditRect(Rectangle r) { return new Rectangle(r.Right - 88, r.Y + 10, 28, 28); }

  int HitRow(Point pt) {
   for (int i = 0; i < items.Count; i++) if (RowRect(i).Contains(pt)) return i;
   return -1;
  }

  int HitButton(int idx, Point pt) {
   if (idx < 0 || idx >= items.Count) return -1;
   var r = RowRect(idx);
   if (PillRect(r).Contains(pt)) return 0;
   if (EditRect(r).Contains(pt)) return 1;
   if (UpRect(r).Contains(pt)) return 2;
   if (DownRect(r).Contains(pt)) return 3;
   return -1;
  }

  protected override void OnMouseWheel(MouseEventArgs e) {
   scrollOffset -= e.Delta / 3;
   ClampScroll();
   Invalidate();
   base.OnMouseWheel(e);
  }

  protected override void OnMouseMove(MouseEventArgs e) {
   if (dragSource >= 0 && e.Button == MouseButtons.Left && Math.Abs(e.Y - dragStartY) > 6) {
    draggingRow = true;
    Cursor = Cursors.SizeNS;
   }
   int r = HitRow(e.Location);
   int b = HitButton(r, e.Location);
   if (r != hoverIndex || b != hoverBtn) {
    hoverIndex = r; hoverBtn = b;
    if (!draggingRow) Cursor = b >= 0 ? Cursors.Hand : (r >= 0 ? Cursors.Default : Cursors.Default);
    Invalidate();
   }
   base.OnMouseMove(e);
  }

  protected override void OnMouseLeave(EventArgs e) {
   hoverIndex = -1; hoverBtn = -1;
   Invalidate();
   base.OnMouseLeave(e);
  }

  protected override void OnMouseDown(MouseEventArgs e) {
   if (e.Button != MouseButtons.Left) return;
   Focus();
   int r = HitRow(e.Location);
   if (r < 0) return;
   int b = HitButton(r, e.Location);
   if (b == 0) { if (ToggleBypassRequested != null) ToggleBypassRequested(r); return; }
   if (b == 1) { SelectedIndex = r; if (OpenEditorRequested != null) OpenEditorRequested(r); return; }
   if (b == 2) { if (r > 0 && MoveRequested != null) MoveRequested(r, r - 1); return; }
   if (b == 3) { if (r < items.Count - 1 && MoveRequested != null) MoveRequested(r, r + 1); return; }

   SelectedIndex = r;
   dragSource = r;
   dragStartY = e.Y;
   draggingRow = false;
   base.OnMouseDown(e);
  }

  protected override void OnMouseUp(MouseEventArgs e) {
   if (draggingRow && dragSource >= 0) {
    int target = Math.Max(0, Math.Min(items.Count - 1, (e.Y + scrollOffset) / RowPitch));
    if (target != dragSource && MoveRequested != null) MoveRequested(dragSource, target);
   }
   dragSource = -1;
   draggingRow = false;
   Cursor = hoverBtn >= 0 ? Cursors.Hand : Cursors.Default;
   base.OnMouseUp(e);
  }

  protected override void OnDoubleClick(EventArgs e) {
   var pt = PointToClient(Cursor.Position);
   int r = HitRow(pt);
   if (r >= 0 && HitButton(r, pt) < 0 && OpenEditorRequested != null) OpenEditorRequested(r);
   base.OnDoubleClick(e);
  }

  protected override void OnDragEnter(DragEventArgs e) {
   if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
   base.OnDragEnter(e);
  }

  protected override void OnDragDrop(DragEventArgs e) {
   var files = e.Data.GetData(DataFormats.FileDrop) as string[];
   if (files != null && files.Length > 0 && FilesDropped != null) FilesDropped(files);
   base.OnDragDrop(e);
  }

  protected override void OnPaint(PaintEventArgs e) {
   var g = e.Graphics;
   g.Clear(theme.Panel);
   g.SmoothingMode = SmoothingMode.AntiAlias;

   if (items.Count == 0) {
    var emptyRect = new Rectangle(4, 8, Width - 10, Math.Max(80, Height - 16));
    using (var pen = new Pen(theme.Border, 1f) { DashStyle = DashStyle.Dash }) {
     using (var path = GdiHelper.RoundedRect(emptyRect, 8)) g.DrawPath(pen, path);
    }
    TextRenderer.DrawText(g, "No plugins in your signal chain yet.\nClick '+ Add / Scan Plugins' or drop .vst3 / .dll files here.", Font, emptyRect, theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    return;
   }

   using (var smallFont = new Font("Consolas", 8.5f))
   using (var pillFont = new Font("Segoe UI", 8f, FontStyle.Bold))
   using (var badgeFont = new Font("Consolas", 8f)) {
    for (int i = 0; i < items.Count; i++) {
     var r = RowRect(i);
     if (r.Bottom < 0 || r.Top > Height) continue;
     var item = items[i];
     bool sel = i == selectedIndex;
     bool hov = i == hoverIndex;
     Color cardFill = sel ? theme.Raised : (hov ? GdiHelper.Blend(theme.Panel, theme.Raised, 0.55f) : GdiHelper.Blend(theme.Panel, theme.Background, 0.25f));
     Color border = sel ? theme.Accent : theme.Border;

     GdiHelper.FillRounded(g, cardFill, r, 7);
     GdiHelper.DrawRounded(g, border, r, 7);

     // Index 01..NN
     TextRenderer.DrawText(g, (i + 1).ToString("00"), smallFont, new Rectangle(r.X + 8, r.Y, 26, r.Height), theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

     // Clickable ON / OFF pill
     var pill = PillRect(r);
     Color pillBg = item.Enabled ? theme.Accent : theme.Background;
     Color pillBorder = item.Enabled ? theme.Accent : theme.Border;
     Color pillFg = item.Enabled ? theme.AccentInk : theme.Muted;
     GdiHelper.FillRounded(g, pillBg, pill, 10);
     GdiHelper.DrawRounded(g, pillBorder, pill, 10);
     TextRenderer.DrawText(g, item.Enabled ? "ON" : "OFF", pillFont, pill, pillFg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

     // Name
     int nameLeft = pill.Right + 10;
     int rightReserve = 188;
     int nameW = Math.Max(40, r.Width - nameLeft - rightReserve);
     int nameHeight = item.Timing == null ? r.Height : 27;
     TextRenderer.DrawText(g, item.Name, Font, new Rectangle(nameLeft, r.Y, nameW, nameHeight), item.Enabled ? theme.Ink : theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
     if (item.Timing != null)
      TextRenderer.DrawText(g, item.Timing, smallFont, new Rectangle(nameLeft, r.Y + 24, nameW, 19), theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

     // Format badge + latency
     var fmtRect = new Rectangle(r.Right - 186, r.Y + 14, 42, 20);
     GdiHelper.FillRounded(g, theme.Background, fmtRect, 4);
     TextRenderer.DrawText(g, item.Format, badgeFont, fmtRect, theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

     var latRect = new Rectangle(r.Right - 140, r.Y, 48, r.Height);
     TextRenderer.DrawText(g, item.LatencyMs.ToString("0.0") + "ms", badgeFont, latRect, theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

     // Edit sliders icon button
     var editR = EditRect(r);
     if (hov && hoverBtn == 1) GdiHelper.FillRounded(g, GdiHelper.Blend(theme.Raised, theme.Ink, 0.12f), editR, 5);
     DrawSlidersIcon(g, editR, theme.Accent);

     // Up/Down arrows
     var upR = UpRect(r);
     if (i > 0 && hov && hoverBtn == 2) GdiHelper.FillRounded(g, GdiHelper.Blend(theme.Raised, theme.Ink, 0.12f), upR, 5);
     TextRenderer.DrawText(g, "\u25B2", badgeFont, upR, i > 0 ? theme.Muted : theme.Border, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

     var dnR = DownRect(r);
     if (i < items.Count - 1 && hov && hoverBtn == 3) GdiHelper.FillRounded(g, GdiHelper.Blend(theme.Raised, theme.Ink, 0.12f), dnR, 5);
     TextRenderer.DrawText(g, "\u25BC", badgeFont, dnR, i < items.Count - 1 ? theme.Muted : theme.Border, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
   }
  }

  static void DrawSlidersIcon(Graphics g, Rectangle r, Color color) {
   int cx = r.X + r.Width / 2;
   int top = r.Y + 7;
   int bot = r.Bottom - 7;
   using (var pen = new Pen(color, 1.5f))
   using (var brush = new SolidBrush(color)) {
    int[] xs = { cx - 5, cx, cx + 5 };
    int[] ys = { top + 4, top + 9, top + 3 };
    for (int k = 0; k < 3; k++) {
     g.DrawLine(pen, xs[k], top, xs[k], bot);
     g.FillEllipse(brush, xs[k] - 2, ys[k] - 2, 4, 4);
    }
   }
  }
 }
}
