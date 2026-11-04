using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;
namespace VoiceStudio {
sealed class Vst3Host : IDisposable {
 const string Lib="VstBridge.dll"; IntPtr handle;Form editor;Timer idle;
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern IntPtr vs_open(string path);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void vs_close(IntPtr p);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vs_error();
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vs_name(IntPtr p);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_power(IntPtr p,int on);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_process(IntPtr p,[In,Out]float[] audio,int n);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_latency(IntPtr p);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_editor(IntPtr p,IntPtr hwnd);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void vs_editor_close(IntPtr p);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_save(IntPtr p,[Out]byte[] data,int size);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_restore(IntPtr p,byte[] data,int size);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_count(IntPtr p);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int vs_param(IntPtr p,int index,StringBuilder name,out double value);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int vs_set(IntPtr p,int index,double value);
 static void Check(int result){if(result<=0)throw new InvalidOperationException(Marshal.PtrToStringAnsi(vs_error()));}
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void vs_idle(IntPtr p);
 public string Name {get;private set;} public int Latency {get{return vs_latency(handle);}}public int ParameterCount{get{return vs_count(handle);}}
 public Vst3Host(string path){handle=vs_open(path);if(handle==IntPtr.Zero)Check(0);Name=Marshal.PtrToStringAnsi(vs_name(handle));}
 public void Start(){Check(vs_power(handle,1));}public void Stop(){Check(vs_power(handle,0));}
 public void Process(float[] data,int n){Check(vs_process(handle,data,n));}
 public byte[] Save(){int n=vs_save(handle,null,0);Check(n);byte[] data=new byte[n];Check(vs_save(handle,data,n));return data;}
 public void Load(byte[] data){if(data!=null)Check(vs_restore(handle,data,data.Length));}
 public string Parameter(int index,out double value){var name=new StringBuilder(128);Check(vs_param(handle,index,name,out value));return name.ToString();}
 public void Set(int index,double value){Check(vs_set(handle,index,value));}
 public void ShowEditor(Form owner){if(editor!=null){editor.Activate();return;}var f=new Form{Text=Name+" - Voice Studio",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None};try{Check(vs_editor(handle,f.Handle));editor=f;idle=new Timer{Interval=33};idle.Tick+=delegate{vs_idle(handle);};idle.Start();f.FormClosed+=delegate{idle.Stop();idle.Dispose();idle=null;vs_editor_close(handle);editor=null;};f.Show(owner);}catch{vs_editor_close(handle);f.Dispose();throw;}}
 public void CloseEditor(){if(editor!=null)editor.Close();}
 public void Dispose(){CloseEditor();if(handle!=IntPtr.Zero){vs_close(handle);handle=IntPtr.Zero;}}
}
[DataContract] public sealed class PluginSpec {
 [DataMember] public string Path;
 [DataMember] public bool Enabled=true;
 [DataMember] public byte[] State;
}
[DataContract] public sealed class ChainProfile {
 [DataMember] public int Version=2;
 [DataMember] public List<PluginSpec> Plugins=new List<PluginSpec>();
 [DataMember] public double Gain;
 public static ChainProfile Read(string path){using(var f=File.OpenRead(path)){if(f.Length>128*1024*1024)throw new InvalidDataException("Profile is too large.");return (ChainProfile)new DataContractJsonSerializer(typeof(ChainProfile)).ReadObject(f);}}
 public void Write(string path){string temp=path+".tmp";using(var f=File.Create(temp))new DataContractJsonSerializer(typeof(ChainProfile)).WriteObject(f,this);if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
}
sealed class PluginNode:IDisposable {
 public string Path,Name;public bool Enabled=true;public Vst3Host Vst3;public Vst2Host Vst2;
 public PluginNode(string path){Path=path;string absolute=Resolve(path);if(System.IO.Path.GetExtension(absolute).Equals(".vst3",StringComparison.OrdinalIgnoreCase)){Vst3=new Vst3Host(absolute);Name=Vst3.Name;}else {Vst2=new Vst2Host(absolute);Name=Vst2.Name;}}
 public static string Resolve(string path){string abs=System.IO.Path.GetFullPath(System.IO.Path.IsPathRooted(path)?path:System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,path));if(Directory.Exists(abs)){string dir=System.IO.Path.Combine(abs,"Contents","x86_64-win");if(!Directory.Exists(dir))throw new InvalidDataException("This VST3 bundle does not contain a Windows x64 module.");string[] files=Directory.GetFiles(dir,"*.vst3");if(files.Length!=1)throw new InvalidDataException("Expected one x64 module in the VST3 bundle.");return files[0];}if(!File.Exists(abs))throw new FileNotFoundException("Plugin not found.",abs);return abs;}
 public int Latency{get{return Vst3!=null?Vst3.Latency:Vst2.Latency;}}
 public void Start(){if(Vst3!=null)Vst3.Start();else Vst2.Start();}public void Stop(){if(Vst3!=null)Vst3.Stop();else Vst2.Stop();}
 public void Process(float[] x,int n){if(Vst3!=null)Vst3.Process(x,n);else Vst2.Process(x,n);}
 public byte[] Save(){return Vst3!=null?Vst3.Save():Vst2.SaveState();}public void Load(byte[] data){if(data==null)return;if(Vst3!=null)Vst3.Load(data);else Vst2.LoadState(data);}
 public void Edit(Form owner){if(Vst3!=null)Vst3.ShowEditor(owner);else Vst2.ShowEditor(owner);}
 public void Dispose(){if(Vst3!=null)Vst3.Dispose();if(Vst2!=null)Vst2.Dispose();}
 public override string ToString(){return (Enabled?"ON    ":"OFF   ")+Name;}
}
sealed class PluginChain:IDisposable {
 public readonly List<PluginNode> Nodes=new List<PluginNode>();public readonly object Sync=new object();bool running;
 public int Latency{get{lock(Sync){int n=0;foreach(var p in Nodes)if(p.Enabled)n+=p.Latency;return Math.Min(130000,n);}}}
 public void Start(){lock(Sync){try{foreach(var p in Nodes)p.Start();running=true;}catch{foreach(var p in Nodes)try{p.Stop();}catch{}throw;}}}
 public void Stop(){lock(Sync){foreach(var p in Nodes)p.Stop();running=false;}}
 public void Process(float[] data,int count){lock(Sync){foreach(var p in Nodes)if(p.Enabled)p.Process(data,count);}}
 public void Move(int index,int to){lock(Sync){if(index<0||to<0||index>=Nodes.Count||to>=Nodes.Count)return;var item=Nodes[index];Nodes.RemoveAt(index);Nodes.Insert(to,item);}}
 public ChainProfile Snapshot(double gain){lock(Sync){var profile=new ChainProfile{Gain=gain};foreach(var p in Nodes)profile.Plugins.Add(new PluginSpec{Path=p.Path,Enabled=p.Enabled,State=p.Save()});return profile;}}
 public static PluginChain From(ChainProfile profile){if(profile==null||profile.Version!=2||profile.Plugins==null||profile.Plugins.Count>32||Double.IsNaN(profile.Gain)||Double.IsInfinity(profile.Gain)||Math.Abs(profile.Gain)>24)throw new InvalidDataException("Unsupported or invalid chain profile.");var c=new PluginChain();try{foreach(var s in profile.Plugins){if(s==null||String.IsNullOrWhiteSpace(s.Path)||s.State!=null&&s.State.Length>32*1024*1024)throw new InvalidDataException("Invalid plugin entry.");var p=new PluginNode(s.Path);c.Nodes.Add(p);p.Enabled=s.Enabled;p.Load(s.State);}return c;}catch{c.Dispose();throw;}}
 public void Dispose(){lock(Sync){if(running)Stop();foreach(var p in Nodes)p.Dispose();Nodes.Clear();}}
}
}
