using System;using System.IO;using System.Text;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;using VoiceStudio;
static class TestRunner{
 static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
 static object Field(object f,string n){return f.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);}
 [STAThread]static int Main(){try{var report=new StringBuilder();TestStartup();report.AppendLine("PASS: startup settings, zero monitor volume, reordered/missing/ambiguous devices and automatic-start guard.");TestAudio();report.AppendLine("PASS: empty-chain PCM, output protection, gain smoothing and bypass.");TestMonitor();report.AppendLine("PASS: dry/wet monitoring, reported-latency alignment, zero-delay original and independent volume.");var block=new Block(1920);try{var h=block.Read();h.flags=3;h.recorded=960;h.user=(UIntPtr)123;Marshal.StructureToPtr(h,block.Ptr,false);block.SetLength(1280);var got=block.Read();Assert(block.Flags==3&&block.Recorded==960&&got.length==1280&&got.user==(UIntPtr)123,"Native audio header corruption");}finally{block.Free();}report.AppendLine("PASS: driver-owned audio-header fields are preserved.");
 var p=new ChainProfile{Gain=2.5};string profile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"roundtrip.json");p.Write(profile);var round=ChainProfile.Read(profile);using(var chain=PluginChain.From(round)){Assert(chain.Nodes.Count==0&&round.Gain==2.5,"Empty profile round trip");}bool rejected=false;try{using(var bad=PluginChain.From(new ChainProfile{Gain=Double.NaN})){} }catch(InvalidDataException){rejected=true;}Assert(rejected,"Invalid gain accepted");report.AppendLine("PASS: public empty-profile round trip and validation.");
 Application.EnableVisualStyles();foreach(var theme in new[]{UiTheme.Graphite}){using(var form=new MainWindow(theme,false)){form.Show();Application.DoEvents();Assert(form.Text=="Voice Studio","Version leaked into window title");Assert(((PluginChain)Field(form,"chain")).Nodes.Count==0,"Fresh install attempted to load private plugins");form.Close();Assert(!form.Visible&&!form.IsDisposed&&((NotifyIcon)Field(form,"tray")).Visible,"Tray hide failed");form.RestoreFromTray();Assert(form.Visible&&form.ShowInTaskbar,"Tray restore failed");form.RequestExit();Assert(form.IsDisposed,"Explicit exit failed");}report.AppendLine("PASS: "+theme.Id+" clean startup, empty chain, tray hide/restore/exit.");}
 Assert(typeof(MainWindow).Assembly.GetName().Version.ToString()=="1.1.0.0","Wrong assembly version");report.AppendLine("PASS: assembly version 1.1.0.0; no bundled third-party effect required.");File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-results.txt"),report.ToString());Console.WriteLine(report);return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
 static void TestStartup(){
  Assert(StartupSettings.Find(new[]{"Cable","Headphones"},"Cable")==0,"Initial routing");
  Assert(StartupSettings.Find(new[]{"Headphones","Cable"},"Cable")==1,"Device reordering");
  Assert(StartupSettings.Find(new[]{"Headphones"},"Cable")==-1,"Missing device fallback");
  Assert(StartupSettings.Find(new[]{"Cable","Cable"},"Cable")==-1,"Ambiguous route");
  string path=StartupSettings.FilePath;byte[] prior=File.Exists(path)?File.ReadAllBytes(path):null;
  try{
   new StartupSettings{Microphone="Missing test microphone",Output="Missing test cable",Listen="Off - choose headphones",Volume=0,AutoStart=true,Minimized=false,Wet=true}.Write(path);
   var saved=StartupSettings.Read(path);Assert(saved.Volume==0&&saved.AutoStart&&saved.Wet,"Settings round trip");
   using(var form=new MainWindow(UiTheme.Graphite,false)){
    form.Show();Application.DoEvents();Assert(((NumericUpDown)Field(form,"volume")).Value==0,"Monitor mute restoration");
    Assert(((ComboBox)Field(form,"input")).SelectedIndex==-1&&((ComboBox)Field(form,"output")).SelectedIndex==-1,"Unsafe route fallback");
    Assert(Field(form,"engine")==null,"Started with missing saved device");
    form.RequestExit();
   }
   Assert(StartupSettings.Read(path).Microphone=="Missing test microphone","Lost remembered missing route");
  }finally{if(prior==null)File.Delete(path);else File.WriteAllBytes(path,prior);}
 }
 static void TestAudio(){var d=new Dsp{Chain=new PluginChain(),Config=new Settings{Bypass=true}};short[] input=new short[480],output=new short[960];for(int i=0;i<480;i++)input[i]=(short)(i*30-7000);d.Process(input,output,480);for(int i=0;i<480;i++)Assert(output[2*i]==output[2*i+1]&&Math.Abs(output[2*i]-input[i])<=1,"Passthrough mismatch");d.Config=new Settings{Gain=24};for(int b=0;b<100;b++){for(int i=0;i<480;i++)input[i]=30000;d.Process(input,output,480);}foreach(short s in output)Assert(Math.Abs((int)s)<=29204,"Ceiling exceeded");d.Config=new Settings{Bypass=true,Gain=24};for(int b=0;b<100;b++){for(int i=0;i<480;i++)input[i]=8000;d.Process(input,output,480);}Assert(Math.Abs(output[0]-8000)<=1,"Bypass did not skip output trim");}
 static void TestMonitor(){var m=new MonitorMix{Wet=false,Volume=1,DelaySamples=512};short[] raw=new short[480],wet=new short[960],outbuf=new short[960];for(int b=0;b<8;b++){for(int i=0;i<480;i++){raw[i]=(short)((b*480+i)%2000);wet[i*2]=wet[i*2+1]=8000;}m.Process(raw,wet,outbuf,480);if(b>2)for(int i=0;i<480;i++)Assert(outbuf[2*i]==(b*480+i-512)%2000,"Dry alignment failed");}m.Wet=true;m.Process(raw,wet,outbuf,480);Assert(outbuf[958]==8000,"Wet transition failed");m.Volume=0;m.Process(raw,wet,outbuf,480);Assert(outbuf[958]==0&&wet[958]==8000,"Monitor volume changed app output");m=new MonitorMix{Wet=false,Volume=1,DelaySamples=0};for(int i=0;i<480;i++)raw[i]=4000;for(int b=0;b<3;b++)m.Process(raw,wet,outbuf,480);Assert(outbuf[958]==4000,"Zero-latency dry failed");}
}
