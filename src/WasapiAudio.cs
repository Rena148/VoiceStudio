using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace VoiceStudio {
 public enum AudioBackend { Wasapi = 0, WinMm = 1 }

 public sealed class AudioDeviceInfo {
  public int LegacyIndex;
  public string Id;
  public string Name;
  public AudioBackend Backend;
  public override string ToString() { return Name ?? ""; }
 }

 static class WasapiAudio {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
  class MMDeviceEnumeratorCom {}

  [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator {
   [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
   [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
   [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
  }

  [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceCollection {
   [PreserveSig] int GetCount(out uint count);
   [PreserveSig] int Item(uint index, out IMMDevice device);
  }

  [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice {
   [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
   [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore props);
   [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
   [PreserveSig] int GetState(out uint state);
  }

  [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IPropertyStore {
   [PreserveSig] int GetCount(out uint count);
   [PreserveSig] int GetAt(uint index, out PropertyKey key);
   [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant val);
  }

  [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioClient {
   [PreserveSig] int Initialize(int shareMode, uint streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr audioSessionGuid);
   [PreserveSig] int GetBufferSize(out uint numBufferFrames);
   [PreserveSig] int GetStreamLatency(out long phnsLatency);
   [PreserveSig] int GetCurrentPadding(out uint numPaddingFrames);
   [PreserveSig] int IsFormatSupported(int shareMode, IntPtr pFormat, out IntPtr ppClosestMatch);
   [PreserveSig] int GetMixFormat(out IntPtr ppDeviceFormat);
   [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minPeriod);
   [PreserveSig] int Start();
   [PreserveSig] int Stop();
   [PreserveSig] int Reset();
   [PreserveSig] int SetEventHandle(IntPtr eventHandle);
   [PreserveSig] int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
  }

  [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioCaptureClient {
   [PreserveSig] int GetBuffer(out IntPtr ppData, out uint numFramesToRead, out uint flags, out ulong devPos, out ulong qpcPos);
   [PreserveSig] int ReleaseBuffer(uint numFramesRead);
   [PreserveSig] int GetNextPacketSize(out uint numFramesInNextPacket);
  }

  [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioRenderClient {
   [PreserveSig] int GetBuffer(uint numFramesRequested, out IntPtr ppData);
   [PreserveSig] int ReleaseBuffer(uint numFramesWritten, uint flags);
  }

  [StructLayout(LayoutKind.Sequential)]
  struct PropertyKey { public Guid fmtid; public uint pid; }

  [StructLayout(LayoutKind.Sequential)]
  struct PropVariant { public ushort vt, r1, r2, r3; public IntPtr p1, p2; }

  [StructLayout(LayoutKind.Sequential, Pack = 2)]
  struct WaveFormat {
   public ushort wFormatTag, nChannels;
   public uint nSamplesPerSec, nAvgBytesPerSec;
   public ushort nBlockAlign, wBitsPerSample, cbSize;
  }

  [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant pvar);

  static readonly PropertyKey PkeyDeviceFriendlyName = new PropertyKey {
   fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14
  };
  static readonly Guid IidAudioClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
  static readonly Guid IidAudioCaptureClient = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
  static readonly Guid IidAudioRenderClient = new Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");

  const uint FlagEventCallback = 0x00040000;
  const uint FlagAutoConvertPcm = 0x80000000;
  const uint FlagSrcDefaultQuality = 0x08000000;
  const uint BufferSilent = 0x2;

  public static List<AudioDeviceInfo> ListDevices(bool capture) {
   var result = new List<AudioDeviceInfo>();
   IMMDeviceEnumerator enumerator = null;
   IMMDeviceCollection collection = null;
   try {
    enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
    Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(capture ? 1 : 0, 1, out collection));
    uint count;
    Marshal.ThrowExceptionForHR(collection.GetCount(out count));
    for (uint i = 0; i < count; i++) {
     IMMDevice device = null;
     IPropertyStore props = null;
     try {
      Marshal.ThrowExceptionForHR(collection.Item(i, out device));
      string id;
      Marshal.ThrowExceptionForHR(device.GetId(out id));
      string name = id;
      if (device.OpenPropertyStore(0, out props) == 0 && props != null) {
       PropVariant pv;
       var key = PkeyDeviceFriendlyName;
       if (props.GetValue(ref key, out pv) == 0) {
        try {
         if (pv.vt == 31 && pv.p1 != IntPtr.Zero) {
          string friendly = Marshal.PtrToStringUni(pv.p1);
          if (!String.IsNullOrWhiteSpace(friendly)) name = friendly;
         }
        } finally { PropVariantClear(ref pv); }
       }
      }
      result.Add(new AudioDeviceInfo { LegacyIndex = (int)i, Id = id, Name = name, Backend = AudioBackend.Wasapi });
     } finally {
      if (props != null) Marshal.ReleaseComObject(props);
      if (device != null) Marshal.ReleaseComObject(device);
     }
    }
   } finally {
    if (collection != null) Marshal.ReleaseComObject(collection);
    if (enumerator != null) Marshal.ReleaseComObject(enumerator);
   }
   return result;
  }

  static IntPtr AllocFloatFormat(int channels) {
   var wf = new WaveFormat {
    wFormatTag = 3, // WAVE_FORMAT_IEEE_FLOAT
    nChannels = (ushort)channels,
    nSamplesPerSec = 48000,
    wBitsPerSample = 32,
    nBlockAlign = (ushort)(channels * 4),
    nAvgBytesPerSec = (uint)(48000 * channels * 4),
    cbSize = 0
   };
   IntPtr ptr = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(WaveFormat)));
   Marshal.StructureToPtr(wf, ptr, false);
   return ptr;
  }

  static IMMDevice OpenDevice(string deviceId) {
   IMMDeviceEnumerator enumerator = null;
   try {
    enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
    IMMDevice device;
    Marshal.ThrowExceptionForHR(enumerator.GetDevice(deviceId, out device));
    return device;
   } finally {
    if (enumerator != null) Marshal.ReleaseComObject(enumerator);
   }
  }

  public sealed class CaptureStream : IDisposable {
   IMMDevice device;
   IAudioClient client;
   IAudioCaptureClient capture;
   AutoResetEvent ready;
   int channels = 1;
   float[] scratch = new float[4096];
   bool started;

   public AutoResetEvent ReadyEvent { get { return ready; } }

   public CaptureStream(string deviceId) {
    try {
     device = OpenDevice(deviceId);
     object obj;
     Guid iid = IidAudioClient;
     Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23, IntPtr.Zero, out obj));
     client = (IAudioClient)obj;
     uint flags = FlagEventCallback | FlagAutoConvertPcm | FlagSrcDefaultQuality;
     int hr = InitializeWithChannels(1, flags, 200000);
     if (hr != 0) {
      channels = 2;
      Marshal.ThrowExceptionForHR(InitializeWithChannels(2, flags, 200000));
     }
     ready = new AutoResetEvent(false);
     Marshal.ThrowExceptionForHR(client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle()));
     object capObj;
     Guid capIid = IidAudioCaptureClient;
     Marshal.ThrowExceptionForHR(client.GetService(ref capIid, out capObj));
     capture = (IAudioCaptureClient)capObj;
    } catch { Dispose(); throw; }
   }

   int InitializeWithChannels(int ch, uint flags, long bufferHns) {
    IntPtr fmt = AllocFloatFormat(ch);
    try { return client.Initialize(0, flags, bufferHns, 0, fmt, IntPtr.Zero); }
    finally { Marshal.FreeCoTaskMem(fmt); }
   }

   public void Start() {
    if (started) return;
    Marshal.ThrowExceptionForHR(client.Start());
    started = true;
   }

   public int DrainAvailable(float[] ring, ref int writeOffset, int freeSpace, out int droppedFrames) {
    droppedFrames = 0;
    int totalRead = 0;
    int ringLen = ring.Length;
    while (true) {
     uint packetFrames;
     Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out packetFrames));
     if (packetFrames == 0) break;
     IntPtr data;
     uint frames;
     uint flags;
     ulong devPos, qpcPos;
     Marshal.ThrowExceptionForHR(capture.GetBuffer(out data, out frames, out flags, out devPos, out qpcPos));
     try {
      int n = (int)frames;
      bool silent = (flags & BufferSilent) != 0 || data == IntPtr.Zero;
      int room = Math.Max(0, freeSpace - totalRead);
      int accepted = Math.Min(n, room);
      droppedFrames += (n - accepted);
      int first = Math.Min(accepted, ringLen - writeOffset);
      if (silent) {
       Array.Clear(ring, writeOffset, first);
       if (first < accepted) Array.Clear(ring, 0, accepted - first);
      } else if (channels == 1) {
       Marshal.Copy(data, ring, writeOffset, first);
       if (first < accepted) Marshal.Copy(IntPtr.Add(data, first * sizeof(float)), ring, 0, accepted - first);
      } else {
       int needed = accepted * 2;
       if (scratch.Length < needed) scratch = new float[needed];
       Marshal.Copy(data, scratch, 0, needed);
       for (int i = 0; i < accepted; i++)
        ring[(writeOffset + i) % ringLen] = 0.5f * (scratch[i * 2] + scratch[i * 2 + 1]);
      }
      writeOffset = (writeOffset + accepted) % ringLen;
      totalRead += accepted;
     } finally {
      Marshal.ThrowExceptionForHR(capture.ReleaseBuffer(frames));
     }
    }
    return totalRead;
   }

   public void Dispose() {
    if (client != null && started) { try { client.Stop(); } catch {} started = false; }
    if (capture != null) { Marshal.ReleaseComObject(capture); capture = null; }
    if (client != null) { Marshal.ReleaseComObject(client); client = null; }
    if (device != null) { Marshal.ReleaseComObject(device); device = null; }
    if (ready != null) { ready.Dispose(); ready = null; }
   }
  }

  public sealed class RenderStream : IDisposable {
   IMMDevice device;
   IAudioClient client;
   IAudioRenderClient render;
   uint bufferFrames;
   bool started;

   public RenderStream(string deviceId) {
    try {
     device = OpenDevice(deviceId);
     object obj;
     Guid iid = IidAudioClient;
     Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23, IntPtr.Zero, out obj));
     client = (IAudioClient)obj;
     uint flags = FlagAutoConvertPcm | FlagSrcDefaultQuality;
     IntPtr fmt = AllocFloatFormat(2);
     try { Marshal.ThrowExceptionForHR(client.Initialize(0, flags, 600000, 0, fmt, IntPtr.Zero)); }
     finally { Marshal.FreeCoTaskMem(fmt); }
     Marshal.ThrowExceptionForHR(client.GetBufferSize(out bufferFrames));
     object renObj;
     Guid renIid = IidAudioRenderClient;
     Marshal.ThrowExceptionForHR(client.GetService(ref renIid, out renObj));
     render = (IAudioRenderClient)renObj;
     // Pre-fill 10ms of silence before starting so virtual cable endpoints avoid startup underflow.
     uint prefill = Math.Min(bufferFrames, 480);
     if (prefill > 0) {
      IntPtr p;
      Marshal.ThrowExceptionForHR(render.GetBuffer(prefill, out p));
      Marshal.ThrowExceptionForHR(render.ReleaseBuffer(prefill, BufferSilent));
     }
    } catch { Dispose(); throw; }
   }

   public void Start() {
    if (started) return;
    Marshal.ThrowExceptionForHR(client.Start());
    started = true;
   }

   public void Pause() {
    if (!started) return;
    Marshal.ThrowExceptionForHR(client.Stop());
    started = false;
    Marshal.ThrowExceptionForHR(client.Reset());
   }

   public bool WriteStereo(float[] samples, int frames) {
    uint padding;
    Marshal.ThrowExceptionForHR(client.GetCurrentPadding(out padding));
    uint avail = bufferFrames > padding ? bufferFrames - padding : 0;
    if (avail < (uint)frames) return false;
    IntPtr data;
    Marshal.ThrowExceptionForHR(render.GetBuffer((uint)frames, out data));
    Marshal.Copy(samples, 0, data, frames * 2);
    Marshal.ThrowExceptionForHR(render.ReleaseBuffer((uint)frames, 0));
    return true;
   }

   public void Dispose() {
    if (client != null && started) { try { client.Stop(); } catch {} started = false; }
    if (render != null) { Marshal.ReleaseComObject(render); render = null; }
    if (client != null) { Marshal.ReleaseComObject(client); client = null; }
    if (device != null) { Marshal.ReleaseComObject(device); device = null; }
   }
  }
 }
}
