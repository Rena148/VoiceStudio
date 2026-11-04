using System;
using System.Drawing;
using System.Windows.Forms;
namespace VoiceStudio {
sealed class UiTheme {
 public string Id,Title; public Color Background,Panel,Raised,Ink,Muted,Accent;
 static Color C(int r,int g,int b){return Color.FromArgb(r,g,b);}
 public static UiTheme Graphite=new UiTheme{Id="graphite",Title="Graphite / Mint",Background=C(20,21,23),Panel=C(29,31,34),Raised=C(43,46,50),Ink=C(237,240,242),Muted=C(167,176,183),Accent=C(113,215,184)};
 public static UiTheme Parse(string id){if(String.Equals(id,"graphite",StringComparison.OrdinalIgnoreCase))return Graphite;throw new ArgumentException("Unknown design: "+id);}
 public static UiTheme Default {get{return Graphite;}}
}
sealed partial class MainWindow {
 void StyleCombo(ComboBox box){box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=22;box.DrawItem+=delegate(object sender,DrawItemEventArgs e){using(var fill=new SolidBrush(raised))e.Graphics.FillRectangle(fill,e.Bounds);string value=e.Index>=0&&e.Index<box.Items.Count?box.Items[e.Index].ToString():box.Text;TextRenderer.DrawText(e.Graphics,value,box.Font,new Rectangle(e.Bounds.X+4,e.Bounds.Y,e.Bounds.Width-6,e.Bounds.Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();};}
 readonly string[] previewNames={"Noise Gate","Noise Removal","Equalizer","De-Esser","Compressor"};
 void PopulatePreview(){
  input.Items.Add("Microphone (USB Audio)");input.SelectedIndex=0;output.Items.Add("Preview only");output.Items.Add("CABLE Input (Virtual Audio Cable)");output.SelectedIndex=1;listen.Items.Add("Off - choose headphones");listen.Items.Add("Headphones (USB Audio)");listen.SelectedIndex=1;
  list.Items.Clear();list.Items.AddRange(previewNames);list.SelectedIndex=2;profileLabel.Text="My voice profile";details.Text="Equalizer\nVST3  /  Active\nOpen the editor to shape your voice.";edit.Enabled=enable.Enabled=remove.Enabled=up.Enabled=down.Enabled=true;
  enable.Text="Bypass plugin";status.Text="Design preview - sample devices and effects. No microphone or plugin is loaded.";hint.Text="One clear route: microphone > your effects > your apps. A/B listening stays private.";
  meters.Text="Input       -18.2 dBFS\nProcessed   -12.4 dBFS\nListening   -24.4 dBFS";start.Text="Start audio";start.Enabled=true;
  foreach(var c in new[]{input,output,listen}){var parent=(TableLayoutPanel)c.Parent;var position=parent.GetPositionFromControl(c);parent.Controls.Remove(c);var cell=new Panel{Dock=DockStyle.Fill,Margin=c.Margin};cell.Controls.Add(c);c.Visible=false;cell.Controls.Add(new Label{Dock=DockStyle.Fill,Text=c.Text+"   \u25be",ForeColor=ink,BackColor=raised,Padding=new Padding(6,5,4,0),BorderStyle=BorderStyle.FixedSingle,AutoSize=false});parent.Controls.Add(cell,position.Column,position.Row);}
 }
 void DrawPreviewPlugin(DrawItemEventArgs e){if(e.Index<0||e.Index>=previewNames.Length)return;bool selected=e.Index==2;using(var fill=new SolidBrush(selected?raised:panel))e.Graphics.FillRectangle(fill,e.Bounds);using(var dot=new SolidBrush(accent))e.Graphics.FillEllipse(dot,e.Bounds.Left+10,e.Bounds.Top+15,7,7);TextRenderer.DrawText(e.Graphics,(e.Index+1).ToString("00")+"   "+previewNames[e.Index],list.Font,new Rectangle(e.Bounds.Left+30,e.Bounds.Top+7,e.Bounds.Width-40,28),ink,TextFormatFlags.EndEllipsis);}
}
}
