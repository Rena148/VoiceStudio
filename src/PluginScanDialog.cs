using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VoiceStudio {
 sealed class PluginScanDialog : Form {
  readonly UiTheme theme;
  readonly ListBox list;
  readonly DarkButton importBtn, browseBtn, cancelBtn;
  readonly Label infoLabel;
  List<ScannedPlugin> scanned = new List<ScannedPlugin>();

  public string[] SelectedPaths { get; private set; }
  public bool BrowseRequested { get; private set; }

  public PluginScanDialog(UiTheme currentTheme, IEnumerable<string> activePluginNames) {
   theme = currentTheme;
   SelectedPaths = new string[0];
   Text = "Add or Scan VST Plugins - Voice Studio";
   FormBorderStyle = FormBorderStyle.FixedDialog;
   MaximizeBox = false;
   MinimizeBox = false;
   StartPosition = FormStartPosition.CenterParent;
   ClientSize = new Size(560, 440);
   BackColor = theme.Background;
   ForeColor = theme.Ink;
   Font = new Font("Segoe UI", 9.5f);
   UiTheme.ApplyDarkTitleBar(Handle);

   var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 3 };
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
   root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
   Controls.Add(root);

   infoLabel = new Label { Text = "Scanning standard Windows VST2/VST3 folders...", Dock = DockStyle.Fill, ForeColor = theme.Muted, TextAlign = ContentAlignment.MiddleLeft };
   root.Controls.Add(infoLabel, 0, 0);

   var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 4, 0, 10) };
   card.ApplyTheme(theme);
   list = new ListBox {
    Dock = DockStyle.Fill, BackColor = theme.Panel, ForeColor = theme.Ink, BorderStyle = BorderStyle.None,
    SelectionMode = SelectionMode.MultiExtended, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 32
   };
   list.DrawItem += DrawItemRow;
   list.SelectedIndexChanged += delegate { importBtn.Enabled = list.SelectedIndices.Count > 0; };
   list.DoubleClick += delegate { if (list.SelectedIndices.Count > 0) ConfirmImport(); };
   card.Controls.Add(list);
   root.Controls.Add(card, 0, 1);

   var footer = new Panel { Dock = DockStyle.Fill };
   browseBtn = new DarkButton { Text = "Browse file...", Width = 120, Height = 32, Dock = DockStyle.Left };
   browseBtn.ApplyTheme(theme);
   browseBtn.Click += delegate { BrowseRequested = true; DialogResult = DialogResult.OK; Close(); };

   cancelBtn = new DarkButton { Text = "Cancel", Width = 90, Height = 32, Dock = DockStyle.Right, Margin = new Padding(8, 0, 0, 0) };
   cancelBtn.ApplyTheme(theme);
   cancelBtn.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

   importBtn = new DarkButton { Text = "Import selected", Width = 140, Height = 32, Variant = DarkButtonVariant.Accent, Dock = DockStyle.Right, Enabled = false };
   importBtn.ApplyTheme(theme);
   importBtn.Click += delegate { ConfirmImport(); };

   var spacer = new Panel { Width = 8, Dock = DockStyle.Right };
   footer.Controls.Add(importBtn);
   footer.Controls.Add(spacer);
   footer.Controls.Add(cancelBtn);
   footer.Controls.Add(browseBtn);
   root.Controls.Add(footer, 0, 2);

   var activeSnapshot = new List<string>(activePluginNames ?? new string[0]);
   Shown += async delegate {
    var items = await Task.Run(delegate { return PluginScanner.ScanSystem(activeSnapshot); });
    if (IsDisposed) return;
    scanned = items;
    list.Items.Clear();
    foreach (var p in scanned) list.Items.Add(p);
    infoLabel.Text = scanned.Count == 0
     ? "No plugins found in standard VST folders. Use 'Browse file...' or drag & drop .vst3 / .dll files."
     : "Found " + scanned.Count + " plugins. Select one or more (Ctrl+Click) to import & verify:";
   };
  }

  void ConfirmImport() {
   var paths = new List<string>();
   foreach (int idx in list.SelectedIndices) {
    if (idx >= 0 && idx < scanned.Count) paths.Add(scanned[idx].SourcePath);
   }
   SelectedPaths = paths.ToArray();
   DialogResult = DialogResult.OK;
   Close();
  }

  void DrawItemRow(object sender, DrawItemEventArgs e) {
   if (e.Index < 0 || e.Index >= scanned.Count) return;
   var p = scanned[e.Index];
   bool sel = (e.State & DrawItemState.Selected) != 0;
   using (var bg = new SolidBrush(sel ? theme.Raised : theme.Panel)) e.Graphics.FillRectangle(bg, e.Bounds);
   using (var badgeFont = new Font("Consolas", 8f)) {
    var fmtR = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 6, 42, 20);
    GdiHelper.FillRounded(e.Graphics, theme.Background, fmtR, 4);
    TextRenderer.DrawText(e.Graphics, p.Format, badgeFont, fmtR, theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    TextRenderer.DrawText(e.Graphics, p.Name + (p.AlreadyImported ? "  (in chain)" : ""), Font, new Rectangle(fmtR.Right + 10, e.Bounds.Y, e.Bounds.Width - 100, e.Bounds.Height), p.AlreadyImported ? theme.Muted : theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
   }
  }
 }
}
