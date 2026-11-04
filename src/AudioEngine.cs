using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Windows.Forms;

namespace VoiceStudio {
[DataContract] public class Settings {
 [DataMember] public bool Gate=true, Noise=false, Eq=true, DeEss=true, Comp=true, Bypass=false;
 [DataMember] public bool Nova=false;
 [DataMember] public byte[] NovaState;
 [DataMember] public double GateDb=-48, GateRelease=140, NoiseAmount=70, HighPass=75;
 [DataMember] public double Low=0, Body=-2, Presence=2, Air=0;
 [DataMember] public double EssDb=-27, EssHz=5500, EssMax=6;
 [DataMember] public double CompDb=-18, Ratio=3, Attack=10, Release=120, Gain=0;
 public Settings Copy() { return (Settings)MemberwiseClone(); }
 public void Validate() {
  if(NovaState!=null&&NovaState.Length>16*1024*1024)throw new InvalidDataException("The Nova state is too large.");
  Check(GateDb,-80,-10); Check(GateRelease,20,600); Check(NoiseAmount,0,100); Check(HighPass,20,200);
  Check(Low,-12,12); Check(Body,-12,12); Check(Presence,-12,12); Check(Air,-12,12);
  Check(EssDb,-60,-5); Check(EssHz,2500,10000); Check(EssMax,0,18);
  Check(CompDb,-50,0); Check(Ratio,1,10); Check(Attack,1,100); Check(Release,20,1000); Check(Gain,-24,24);
 }
 static void Check(double x,double a,double b) { if(Double.IsNaN(x)||Double.IsInfinity(x)||x<a||x>b) throw new InvalidDataException("The profile contains values outside the supported range."); }
}
class Dsp { public volatile Settings Config=new Settings(); public PluginChain Chain; readonly float[] novaBuffer=new float[480]; public int PluginLatency; public double InputPeak,OutputPeak; double outGain=1;
 public static double Db(double x){return 20*Math.Log10(Math.Max(1e-9,x));} public static double Amp(double db){return Math.Pow(10,db/20);}
 public void Process(short[] input,short[] output,int count){Settings s=Config;InputPeak=OutputPeak=0;for(int i=0;i<count;i++){novaBuffer[i]=input[i]/32768f;InputPeak=Math.Max(InputPeak,Math.Abs(novaBuffer[i]));}if(!s.Bypass&&Chain!=null)Chain.Process(novaBuffer,count);PluginLatency=s.Bypass||Chain==null?0:Chain.Latency;double ceiling=Amp(-1),targetGain=s.Bypass?1:Amp(s.Gain);for(int i=0;i<count;i++){outGain=.999*outGain+.001*targetGain;double x=Math.Max(-ceiling,Math.Min(ceiling,novaBuffer[i]*outGain));OutputPeak=Math.Max(OutputPeak,Math.Abs(x));output[i*2]=output[i*2+1]=(short)Math.Round(x*32767);}}
}
static class Native {
 [DllImport("avrt.dll",CharSet=CharSet.Unicode,SetLastError=true)]public static extern IntPtr AvSetMmThreadCharacteristics(string task,ref uint index);
 [DllImport("avrt.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]public static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);
 [StructLayout(LayoutKind.Sequential,Pack=2)] public struct Format { public ushort tag,channels;public uint rate,bytes;public ushort align,bits,extra; }
 [StructLayout(LayoutKind.Sequential)] public struct Header {public IntPtr data;public uint length,recorded;public UIntPtr user;public uint flags,loops;public IntPtr next;public UIntPtr reserved;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] public struct InCaps {public ushort mid,pid;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint formats;public ushort channels,reserved;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] public struct OutCaps {public ushort mid,pid;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint formats;public ushort channels,reserved;public uint support;}
 [DllImport("winmm.dll")]public static extern uint waveInGetNumDevs();
 [DllImport("winmm.dll")]public static extern uint waveOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]public static extern uint waveInGetDevCaps(UIntPtr id,out InCaps caps,uint size);
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]public static extern uint waveOutGetDevCaps(UIntPtr id,out OutCaps caps,uint size);
 [DllImport("winmm.dll")]public static extern uint waveInOpen(out IntPtr h,uint id,ref Format f,IntPtr cb,IntPtr instance,uint flags);
 [DllImport("winmm.dll")]public static extern uint waveOutOpen(out IntPtr h,uint id,ref Format f,IntPtr cb,IntPtr instance,uint flags);
 [DllImport("winmm.dll")]public static extern uint waveInPrepareHeader(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveInUnprepareHeader(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveInAddBuffer(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveOutWrite(IntPtr h,IntPtr p,uint n);
 [DllImport("winmm.dll")]public static extern uint waveInStart(IntPtr h);
 [DllImport("winmm.dll")]public static extern uint waveInReset(IntPtr h);
 [DllImport("winmm.dll")]public static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")]public static extern uint waveInClose(IntPtr h);
 [DllImport("winmm.dll")]public static extern uint waveOutClose(IntPtr h);
 public static void Check(uint code,string action){if(code!=0)throw new InvalidOperationException(action+" (WinMM "+code+"). Check the device and its 48 kHz format.");}
}
class Block {
 public IntPtr Ptr,Data;public bool Prepared,Submitted;
 public static uint Size=(uint)Marshal.SizeOf(typeof(Native.Header));
 public Block(int bytes){Data=Marshal.AllocHGlobal(bytes);Ptr=Marshal.AllocHGlobal((int)Size);Native.Header h=new Native.Header();h.data=Data;h.length=(uint)bytes;Marshal.StructureToPtr(h,Ptr,false);}
  // Read only fields owned by the driver; no boxed header allocations on the audio thread.
 static readonly int FlagsOffset=(int)Marshal.OffsetOf(typeof(Native.Header),"flags"),RecordedOffset=(int)Marshal.OffsetOf(typeof(Native.Header),"recorded"),LengthOffset=(int)Marshal.OffsetOf(typeof(Native.Header),"length");
 public uint Flags {get{return unchecked((uint)Marshal.ReadInt32(Ptr,FlagsOffset));}}
 public uint Recorded {get{return unchecked((uint)Marshal.ReadInt32(Ptr,RecordedOffset));}}
 public void SetLength(int bytes){Marshal.WriteInt32(Ptr,LengthOffset,bytes);}
 public Native.Header Read(){return (Native.Header)Marshal.PtrToStructure(Ptr,typeof(Native.Header));}
 public void Free(){Marshal.FreeHGlobal(Ptr);Marshal.FreeHGlobal(Data);Ptr=Data=IntPtr.Zero;}
}
class MonitorMix {
 readonly short[] delay=new short[131072];int position;double blend=1,volume;public int DelaySamples=0;
 public volatile bool Wet=true;public volatile float Volume=.25f;
 public void Process(short[] raw,short[] processed,short[] dest,int count){
  double target=Wet?1:0,v=Volume;
  int lag=Math.Max(0,Math.Min(delay.Length-1,DelaySamples));
  for(int i=0;i<count;i++){double dry=lag==0?raw[i]:delay[(position-lag+delay.Length)%delay.Length];delay[position]=raw[i];position=(position+1)%delay.Length;
   blend+=Math.Max(-1.0/480,Math.Min(1.0/480,target-blend));volume+=Math.Max(-1.0/480,Math.Min(1.0/480,v-volume));
   double sample=(dry*(1-blend)+processed[i*2]*blend)*volume;
   short y=(short)Math.Round(Math.Max(-29204,Math.Min(29204,sample)));dest[2*i]=y;dest[2*i+1]=y;
  }
 }
}
class AudioEngine : IDisposable {
 AutoResetEvent captureReady; public long DeviceWaits; public volatile bool MultimediaScheduled; IntPtr input,output,monitor;readonly List<Block> inputs=new List<Block>(),outputs=new List<Block>(),monitors=new List<Block>();Thread worker;volatile bool stop;
 public readonly MonitorMix Monitor=new MonitorMix();public int MonitorDrops;public long CapturedFrames,MonitorFrames,MonitorCompletedBuffers;public volatile float MonitorLevel;
 public readonly Dsp Dsp=new Dsp();public volatile string Error;public volatile float InLevel,OutLevel,ProcessMs;public int Drops;public volatile bool Running;
 public static List<string> Devices(bool capture){var list=new List<string>();uint n=capture?Native.waveInGetNumDevs():Native.waveOutGetNumDevs();for(uint i=0;i<n;i++){if(capture){Native.InCaps c;Native.Check(Native.waveInGetDevCaps((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(Native.InCaps))),"Read microphone");list.Add(c.name);}else{Native.OutCaps c;Native.Check(Native.waveOutGetDevCaps((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(Native.OutCaps))),"Read output");list.Add(c.name);}}return list;}
 public void Start(int inId,int outId,int monitorId){
  try{
   Native.Format f=new Native.Format();f.tag=1;f.channels=1;f.rate=48000;f.bytes=96000;f.align=2;f.bits=16;
   captureReady=new AutoResetEvent(false);Native.Check(Native.waveInOpen(out input,(uint)inId,ref f,captureReady.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000),"Open microphone");
   f.channels=2;f.align=4;f.bytes=192000;
   if(outId>=0)Native.Check(Native.waveOutOpen(out output,(uint)outId,ref f,IntPtr.Zero,IntPtr.Zero,0),"Open output");
   if(monitorId>=0)Native.Check(Native.waveOutOpen(out monitor,(uint)monitorId,ref f,IntPtr.Zero,IntPtr.Zero,0),"Open monitoring headphones");
   for(int i=0;i<6;i++){Block b=new Block(960);inputs.Add(b);Native.Check(Native.waveInPrepareHeader(input,b.Ptr,Block.Size),"Prepare input");b.Prepared=true;Native.Check(Native.waveInAddBuffer(input,b.Ptr,Block.Size),"Queue input");}
   if(output!=IntPtr.Zero)PrepareOutput(output,outputs,12);
   if(monitor!=IntPtr.Zero)PrepareOutput(monitor,monitors);
   if(Dsp.Chain!=null)Dsp.Chain.Start();Native.Check(Native.waveInStart(input),"Start capture");Running=true;worker=new Thread(Loop);worker.IsBackground=true;worker.Name="Voice Studio Audio";worker.Priority=ThreadPriority.AboveNormal;worker.Start();
  }catch{Dispose();throw;}
 }
 static void PrepareOutput(IntPtr handle,List<Block> blocks,int capacity=6){for(int i=0;i<capacity;i++){Block b=new Block(1920);blocks.Add(b);Native.Check(Native.waveOutPrepareHeader(handle,b.Ptr,Block.Size),"Prepare output");b.Prepared=true;}}
 static bool Send(IntPtr handle,List<Block> blocks,ref int index,short[] samples,int count){Block o=blocks[index];if(o.Submitted&&(o.Flags&1)==0)return false;Marshal.Copy(samples,0,o.Data,count*2);o.SetLength(count*4);Native.Check(Native.waveOutWrite(handle,o.Ptr,Block.Size),"Send audio");o.Submitted=true;index=(index+1)%blocks.Count;return true;}
 void Loop(){
  short[] src=new short[480],dst=new short[960],listen=new short[960];int index=0,outIndex=0,monitorIndex=0;Stopwatch timer=new Stopwatch();uint taskIndex=0;IntPtr scheduling=Native.AvSetMmThreadCharacteristics("Audio",ref taskIndex);MultimediaScheduled=scheduling!=IntPtr.Zero;
  try{while(!stop){Block b=inputs[index];if((b.Flags&1)==0){Interlocked.Increment(ref DeviceWaits);captureReady.WaitOne(100);continue;}
   int count=Math.Min(480,(int)b.Recorded/2);if(count==0){Native.Check(Native.waveInAddBuffer(input,b.Ptr,Block.Size),"Receive audio");index=(index+1)%inputs.Count;continue;}Interlocked.Add(ref CapturedFrames,count);Marshal.Copy(b.Data,src,0,count);timer.Restart();Dsp.Process(src,dst,count);timer.Stop();ProcessMs=(float)timer.Elapsed.TotalMilliseconds;InLevel=(float)Dsp.InputPeak;OutLevel=(float)Dsp.OutputPeak;
   if(output!=IntPtr.Zero&&!Send(output,outputs,ref outIndex,dst,count))Interlocked.Increment(ref Drops);
   if(monitor!=IntPtr.Zero){Monitor.DelaySamples=Dsp.PluginLatency;Monitor.Process(src,dst,listen,count);float peak=0;for(int i=0;i<count*2;i++)peak=Math.Max(peak,Math.Abs((int)listen[i])/32768f);MonitorLevel=peak;Block queued=monitors[monitorIndex];if(queued.Submitted&&(queued.Flags&1)!=0)Interlocked.Increment(ref MonitorCompletedBuffers);if(!Send(monitor,monitors,ref monitorIndex,listen,count))Interlocked.Increment(ref MonitorDrops);else Interlocked.Add(ref MonitorFrames,count);}
   Native.Check(Native.waveInAddBuffer(input,b.Ptr,Block.Size),"Receive audio");index=(index+1)%inputs.Count;
  }}catch(Exception ex){Error=ex.Message;}finally{if(scheduling!=IntPtr.Zero)Native.AvRevertMmThreadCharacteristics(scheduling);MultimediaScheduled=false;Running=false;}
 }
 public void Dispose(){stop=true;if(captureReady!=null)captureReady.Set();if(worker!=null){worker.Join();worker=null;}
  if(Dsp.Chain!=null)Dsp.Chain.Stop();
  if(input!=IntPtr.Zero)Native.waveInReset(input);if(output!=IntPtr.Zero)Native.waveOutReset(output);if(monitor!=IntPtr.Zero)Native.waveOutReset(monitor);
  foreach(Block b in inputs){if(b.Prepared)Native.waveInUnprepareHeader(input,b.Ptr,Block.Size);b.Free();}inputs.Clear();
  foreach(Block b in outputs){if(b.Prepared)Native.waveOutUnprepareHeader(output,b.Ptr,Block.Size);b.Free();}outputs.Clear();
  foreach(Block b in monitors){if(b.Prepared)Native.waveOutUnprepareHeader(monitor,b.Ptr,Block.Size);b.Free();}monitors.Clear();
  if(monitor!=IntPtr.Zero){Native.waveOutClose(monitor);monitor=IntPtr.Zero;}
  if(input!=IntPtr.Zero){Native.waveInClose(input);input=IntPtr.Zero;}if(output!=IntPtr.Zero){Native.waveOutClose(output);output=IntPtr.Zero;}if(captureReady!=null){captureReady.Dispose();captureReady=null;}Running=false;
 }
}
}
