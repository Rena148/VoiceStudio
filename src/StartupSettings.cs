using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace VoiceStudio {
[DataContract] sealed class StartupSettings {
 [DataMember] public string Microphone, Output, Listen;
 [DataMember] public int Volume=25;
 [DataMember] public bool Wet=true, Bypass, AutoStart, Minimized;
 public static string FilePath { get { return Path.Combine(AppPaths.Data,"Startup.json"); } }
 public static StartupSettings Read(string path){
  if(!File.Exists(path))return new StartupSettings();
  using(var f=File.OpenRead(path)){
   if(f.Length>65536)throw new InvalidDataException("Startup settings are too large.");
   var s=(StartupSettings)new DataContractJsonSerializer(typeof(StartupSettings)).ReadObject(f);
   if(s==null||s.Volume<0||s.Volume>100)throw new InvalidDataException("Invalid startup settings.");
   return s;
  }
 }
 public void Write(string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+".tmp";
  using(var f=File.Create(temp))new DataContractJsonSerializer(typeof(StartupSettings)).WriteObject(f,this);
  if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 }
 // Never select another device when a remembered device is absent or ambiguous.
 internal static int Find(string[] devices,string name){
  if(String.IsNullOrEmpty(name))return -1;
  int result=-1;for(int i=0;i<devices.Length;i++)if(String.Equals(devices[i],name,StringComparison.Ordinal)){
   if(result>=0)return -1;result=i;
  }return result;
 }
}
sealed partial class MainWindow {
 StartupSettings startup=new StartupSettings();
 bool startupReady,sessionRestored;
 Timer startupRetry; int startupAttempts;
 ToolStripMenuItem autoStartItem,minimizedItem;
 void AddStartupMenu(){
  var windowsItem=new ToolStripMenuItem("Start with Windows");
  try{windowsItem.Checked=WindowsStartup.Enabled;}catch{windowsItem.Enabled=false;}
  windowsItem.Click+=delegate{try{WindowsStartup.Set(!windowsItem.Checked);windowsItem.Checked=WindowsStartup.Enabled;}catch(Exception e){Error(e);}};
  autoStartItem=new ToolStripMenuItem("Start audio automatically"){CheckOnClick=true};
  minimizedItem=new ToolStripMenuItem("Start minimized to tray"){CheckOnClick=true};
  autoStartItem.CheckedChanged+=delegate{if(startupReady){startup.AutoStart=autoStartItem.Checked;if(!startup.AutoStart)CancelStartupRetry();SaveStartupSafe();}};
  minimizedItem.CheckedChanged+=delegate{if(startupReady){startup.Minimized=minimizedItem.Checked;SaveStartupSafe();}};
  trayMenu.Items.Insert(2,windowsItem);trayMenu.Items.Insert(3,autoStartItem);trayMenu.Items.Insert(4,minimizedItem);
 }
 void RestoreStartup(){
  try{
   startup=StartupSettings.Read(StartupSettings.FilePath);
   volume.Value=startup.Volume;wet.Checked=startup.Wet;dry.Checked=!startup.Wet;bypass.Checked=startup.Bypass;
   autoStartItem.Checked=startup.AutoStart;minimizedItem.Checked=startup.Minimized;
   ApplyRememberedDevices();startupReady=true;
   if(startup.Minimized&&sessionRestored){trayNotice=true;HideToTray();}
   if(startup.AutoStart&&sessionRestored){
    startupRetry=new Timer{Interval=1000};startupRetry.Tick+=delegate{TryStartupAudio();};startupRetry.Start();
    TryStartupAudio();
   }
  }catch(Exception e){startupReady=false;status.Text="Could not restore startup settings: "+e.Message;RestoreFromTray();}
 }
 bool ApplyRememberedDevices(){
  if(String.IsNullOrEmpty(startup.Microphone))return false;
  input.SelectedIndex=StartupSettings.Find(input.Items.Cast<string>().ToArray(),startup.Microphone);
  output.SelectedIndex=StartupSettings.Find(output.Items.Cast<string>().ToArray(),startup.Output);
  listen.SelectedIndex=StartupSettings.Find(listen.Items.Cast<string>().ToArray(),startup.Listen);
  UpdateRoute();return input.SelectedIndex>=0&&output.SelectedIndex>=0&&listen.SelectedIndex>=0&&start.Enabled;
 }
 void TryStartupAudio(){
  if(engine!=null){CancelStartupRetry();return;}
  startupAttempts++;string failure="Saved audio devices are not ready.";
  try{RefreshDevices();if(ApplyRememberedDevices()){Toggle();CancelStartupRetry();return;}}
  catch(Exception e){failure=e.Message;}
  status.Text="Waiting for saved audio devices ("+startupAttempts+"/60). "+failure;
  if(startupAttempts>=60){CancelStartupRetry();RestoreFromTray();status.Text="Automatic start stopped. Check your saved devices and press Start audio. "+failure;}
 }
 void CancelStartupRetry(){if(startupRetry!=null){startupRetry.Stop();startupRetry.Dispose();startupRetry=null;}}
 void SaveStartup(){
  if(preview||!startupReady)return;
  // Preserve the remembered route if a device is temporarily disconnected at login.
  if(input.SelectedIndex>=0&&output.SelectedIndex>=0&&listen.SelectedIndex>=0){
   startup.Microphone=input.Text;startup.Output=output.Text;startup.Listen=listen.Text;
  }
  startup.Volume=(int)volume.Value;startup.Wet=wet.Checked;startup.Bypass=bypass.Checked;
  startup.Write(StartupSettings.FilePath);
 }
 void SaveStartupSafe(){try{SaveStartup();}catch(Exception e){status.Text="Could not save startup settings: "+e.Message;}}
}
}
