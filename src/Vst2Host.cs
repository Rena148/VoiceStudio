using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VoiceStudio {
// Minimal VST 2.4 x64 host. Only replacing effects with state chunks are supported.
// Native delegates remain rooted for the entire plugin lifetime.
sealed class Vst2Host : IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Effect {
  public int magic; public IntPtr dispatcher,process,setParameter,getParameter;
  public int programs,parameters,inputs,outputs,flags;public IntPtr reserved1,reserved2;
  public int initialDelay,realQualities,offQualities;public float ioRatio;
  public IntPtr obj,user; public int uniqueId,version; public IntPtr replacing,doubleReplacing;
 }
 [StructLayout(LayoutKind.Sequential)] struct Rect {public short top,left,bottom,right;}
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr HostCallback(IntPtr effect,int opcode,int index,IntPtr value,IntPtr ptr,float opt);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Entry(HostCallback callback);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Dispatch(IntPtr effect,int opcode,int index,IntPtr value,IntPtr ptr,float opt);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void ProcessBlock(IntPtr effect,IntPtr input,IntPtr output,int frames);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void SetParam(IntPtr effect,int index,float value);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate float GetParam(IntPtr effect,int index);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi)]static extern IntPtr GetProcAddress(IntPtr module,string name);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
 readonly object sync=new object();IntPtr module,effect,inPtrs,outPtrs,timeInfo;IntPtr[] inputs,outputs;
 HostCallback callback;Dispatch dispatch;ProcessBlock process;SetParam setParam;GetParam getParam;Effect info;
 readonly float[] channel=new float[480],result=new float[480];Form editor;System.Windows.Forms.Timer idle;
 readonly double[] clockPosition=new double[1];
 bool opened,powered,processing,disposed;double samplePosition;public int RequestedWidth,RequestedHeight;
 static readonly int DelayOffset=(int)Marshal.OffsetOf(typeof(Effect),"initialDelay");
 public int Latency {get{lock(sync){return effect==IntPtr.Zero?0:Math.Max(0,Marshal.ReadInt32(effect,DelayOffset));}}}
 public int ParameterCount {get{return info.parameters;}}
 public string Name {get;private set;}
 public Vst2Host(string path){
  try {
   module=LoadLibraryEx(Path.GetFullPath(path),IntPtr.Zero,0x100|0x1000);
   if(module==IntPtr.Zero)throw new InvalidOperationException("Could not load VST2 x64. Windows error "+Marshal.GetLastWin32Error());
   IntPtr entry=GetProcAddress(module,"VSTPluginMain");if(entry==IntPtr.Zero)entry=GetProcAddress(module,"main");
   if(entry==IntPtr.Zero)throw new InvalidDataException("The file is not a compatible VST2 plugin.");
   timeInfo=Marshal.AllocHGlobal(88);for(int i=0;i<88;i++)Marshal.WriteByte(timeInfo,i,0);Marshal.Copy(new double[]{0,48000},0,timeInfo,2);
   callback=Callback;effect=((Entry)Marshal.GetDelegateForFunctionPointer(entry,typeof(Entry)))(callback);
   if(effect==IntPtr.Zero)throw new InvalidDataException("The plugin could not create an instance.");
   info=(Effect)Marshal.PtrToStructure(effect,typeof(Effect));
   if(info.magic!=0x56737450 || info.dispatcher==IntPtr.Zero)throw new InvalidDataException("Invalid VST2 header.");
   dispatch=(Dispatch)Marshal.GetDelegateForFunctionPointer(info.dispatcher,typeof(Dispatch));
   Call(0);opened=true;info=(Effect)Marshal.PtrToStructure(effect,typeof(Effect));
   if(info.inputs<1||info.inputs>8||info.outputs<1||info.outputs>8||info.replacing==IntPtr.Zero||(info.flags&16)==0)throw new InvalidDataException("Unsupported channel configuration.");
   process=(ProcessBlock)Marshal.GetDelegateForFunctionPointer(info.replacing,typeof(ProcessBlock));
   setParam=(SetParam)Marshal.GetDelegateForFunctionPointer(info.setParameter,typeof(SetParam));getParam=(GetParam)Marshal.GetDelegateForFunctionPointer(info.getParameter,typeof(GetParam));
   dispatch(effect,10,0,IntPtr.Zero,IntPtr.Zero,48000);dispatch(effect,11,0,(IntPtr)480,IntPtr.Zero,0);
   inputs=AllocateChannels(info.inputs,out inPtrs);outputs=AllocateChannels(info.outputs,out outPtrs);
   Name=Text(45,0);
  }catch{Dispose();throw;}
 }
 static IntPtr[] AllocateChannels(int count,out IntPtr table){var pointers=new IntPtr[count];table=Marshal.AllocHGlobal(count*IntPtr.Size);for(int i=0;i<count;i++){pointers[i]=Marshal.AllocHGlobal(480*4);Marshal.WriteIntPtr(table,i*IntPtr.Size,pointers[i]);}return pointers;}
 void Call(int opcode){dispatch(effect,opcode,0,IntPtr.Zero,IntPtr.Zero,0);}
 public void Start(){lock(sync){if(processing)return;dispatch(effect,12,0,(IntPtr)1,IntPtr.Zero,0);powered=true;Call(71);processing=true;samplePosition=0;}}
 public void Stop(){lock(sync){if(processing){Call(72);processing=false;}if(powered){dispatch(effect,12,0,IntPtr.Zero,IntPtr.Zero,0);powered=false;}}}
 IntPtr Callback(IntPtr e,int op,int index,IntPtr value,IntPtr ptr,float opt){
  // Never call UI synchronously from the audio callback.
  switch(op){
   case 1:return (IntPtr)2400;
   case 2:return (IntPtr)0;
   case 7:return timeInfo;
   case 15:RequestedWidth=index;RequestedHeight=value.ToInt32();return (IntPtr)1;
   case 16:return (IntPtr)48000;
   case 17:return (IntPtr)480;
   case 23:return (IntPtr)1;
   case 32:WriteAscii(ptr,"Voice Studio");return (IntPtr)1;
   case 33:WriteAscii(ptr,"Voice Studio");return (IntPtr)1;
   case 34:return (IntPtr)1000;
   case 37:string request=ptr==IntPtr.Zero?"":Marshal.PtrToStringAnsi(ptr);return (IntPtr)(request=="sizeWindow"?1:0);
   case 38:return (IntPtr)1;
   default:return IntPtr.Zero;
  }
 }
 static void WriteAscii(IntPtr ptr,string value){if(ptr==IntPtr.Zero)return;byte[] bytes=Encoding.ASCII.GetBytes(value+"\0");Marshal.Copy(bytes,0,ptr,bytes.Length);}
 string Text(int op,int index){IntPtr ptr=Marshal.AllocHGlobal(256);try{for(int i=0;i<256;i++)Marshal.WriteByte(ptr,i,0);dispatch(effect,op,index,IntPtr.Zero,ptr,0);return Marshal.PtrToStringAnsi(ptr);}finally{Marshal.FreeHGlobal(ptr);}}
 public string ParameterName(int index){lock(sync){return Text(8,index);}}
 public float Parameter(int index){lock(sync){return getParam(effect,index);}}
 public void Parameter(int index,float value){lock(sync){if(index<0||index>=info.parameters||value<0||value>1)throw new ArgumentOutOfRangeException();setParam(effect,index,value);}}
 public void Process(float[] mono,int count){lock(sync){if(!processing)throw new InvalidOperationException("The plugin is not ready to process audio.");if(count<1||count>480)throw new ArgumentOutOfRangeException("count");
  for(int c=0;c<inputs.Length;c++){if(c<2)Marshal.Copy(mono,0,inputs[c],count);else{Array.Clear(channel,0,count);Marshal.Copy(channel,0,inputs[c],count);}}
  process(effect,inPtrs,outPtrs,count);Marshal.Copy(outputs[0],result,0,count);
  if(outputs.Length>1){Marshal.Copy(outputs[1],channel,0,count);for(int i=0;i<count;i++)result[i]=.5f*(result[i]+channel[i]);}
  for(int i=0;i<count;i++){if(float.IsNaN(result[i])||float.IsInfinity(result[i]))throw new InvalidDataException("The plugin returned invalid audio.");mono[i]=result[i];}
  samplePosition+=count;clockPosition[0]=samplePosition;Marshal.Copy(clockPosition,0,timeInfo,1);
 }}
 public byte[] SaveState(){lock(sync){IntPtr ptr=Marshal.AllocHGlobal(IntPtr.Size);try{Marshal.WriteIntPtr(ptr,IntPtr.Zero);long length=dispatch(effect,23,1,IntPtr.Zero,ptr,0).ToInt64();IntPtr data=Marshal.ReadIntPtr(ptr);if(length<=0||length>16*1024*1024||data==IntPtr.Zero)throw new InvalidDataException("The plugin did not return a valid state.");byte[] chunk=new byte[(int)length];Marshal.Copy(data,chunk,0,chunk.Length);return chunk;}finally{Marshal.FreeHGlobal(ptr);}}}
 public void LoadState(byte[] chunk){if(chunk==null||chunk.Length==0||chunk.Length>16*1024*1024)throw new InvalidDataException("Invalid plugin state.");lock(sync){bool restart=processing;Stop();IntPtr ptr=Marshal.AllocHGlobal(chunk.Length);try{Marshal.Copy(chunk,0,ptr,chunk.Length);dispatch(effect,24,1,(IntPtr)chunk.Length,ptr,0);}finally{Marshal.FreeHGlobal(ptr);if(restart)Start();}}}
 public bool IsEditorOpen { get { lock (sync) { return editor != null && !editor.IsDisposed; } } }
 public void ShowEditor(IWin32Window owner){lock(sync){if(editor!=null&&!editor.IsDisposed){editor.Activate();return;}if((info.flags&1)==0)throw new InvalidOperationException("The plugin does not provide an editor.");
  string title=(String.IsNullOrWhiteSpace(Name)?"VST2":Name)+" - Voice Studio";
  editor=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,ClientSize=new Size(1000,650)};
  UiTheme.ApplyDarkTitleBar(editor.Handle);
  editor.Show(owner);dispatch(effect,14,0,IntPtr.Zero,editor.Handle,0);ResizeEditor();idle=new System.Windows.Forms.Timer{Interval=33};idle.Tick+=delegate{lock(sync){if(editor!=null&&!editor.IsDisposed){Call(19);ResizeEditor();}}};idle.Start();editor.FormClosing+=delegate{lock(sync){if(idle!=null){idle.Stop();idle.Dispose();idle=null;}Call(15);editor=null;}};
 }}
 void ResizeEditor(){if(editor==null)return;IntPtr ptr=Marshal.AllocHGlobal(IntPtr.Size);try{Marshal.WriteIntPtr(ptr,IntPtr.Zero);dispatch(effect,13,0,IntPtr.Zero,ptr,0);IntPtr r=Marshal.ReadIntPtr(ptr);int w=RequestedWidth,h=RequestedHeight;if(r!=IntPtr.Zero){Rect rect=(Rect)Marshal.PtrToStructure(r,typeof(Rect));if(w==0)w=rect.right-rect.left;if(h==0)h=rect.bottom-rect.top;}if(w>100&&w<4000&&h>100&&h<3000&&editor.ClientSize!=new Size(w,h))editor.ClientSize=new Size(w,h);RequestedWidth=RequestedHeight=0;}finally{Marshal.FreeHGlobal(ptr);}}
 public void CloseEditor(){lock(sync){if(editor!=null)editor.Close();}}
 public void Dispose(){lock(sync){if(disposed)return;disposed=true;CloseEditor();if(dispatch!=null&&effect!=IntPtr.Zero){Stop();if(opened)Call(1);}effect=IntPtr.Zero;
  if(inputs!=null)foreach(IntPtr p in inputs)if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);if(outputs!=null)foreach(IntPtr p in outputs)if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);if(inPtrs!=IntPtr.Zero)Marshal.FreeHGlobal(inPtrs);if(outPtrs!=IntPtr.Zero)Marshal.FreeHGlobal(outPtrs);if(timeInfo!=IntPtr.Zero)Marshal.FreeHGlobal(timeInfo);if(module!=IntPtr.Zero)FreeLibrary(module);module=IntPtr.Zero;GC.KeepAlive(callback);
 }}
}
}
