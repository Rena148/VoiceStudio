using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;

namespace VoiceStudio {
 [DataContract] public class Settings {
  [DataMember] public bool Gate = true, Noise = false, Eq = true, DeEss = true, Comp = true, Bypass = false;
  [DataMember] public bool Nova = false;
  [DataMember] public byte[] NovaState;
  [DataMember] public double GateDb = -48, GateRelease = 140, NoiseAmount = 70, HighPass = 75;
  [DataMember] public double Low = 0, Body = -2, Presence = 2, Air = 0;
  [DataMember] public double EssDb = -27, EssHz = 5500, EssMax = 6;
  [DataMember] public double CompDb = -18, Ratio = 3, Attack = 10, Release = 120, Gain = 0;
  public Settings Copy() { return (Settings)MemberwiseClone(); }
  public void Validate() {
   if (NovaState != null && NovaState.Length > 16 * 1024 * 1024) throw new InvalidDataException("The Nova state is too large.");
   Check(GateDb, -80, -10); Check(GateRelease, 20, 600); Check(NoiseAmount, 0, 100); Check(HighPass, 20, 200);
   Check(Low, -12, 12); Check(Body, -12, 12); Check(Presence, -12, 12); Check(Air, -12, 12);
   Check(EssDb, -60, -5); Check(EssHz, 2500, 10000); Check(EssMax, 0, 18);
   Check(CompDb, -50, 0); Check(Ratio, 1, 10); Check(Attack, 1, 100); Check(Release, 20, 1000); Check(Gain, -24, 24);
  }
  static void Check(double x, double a, double b) {
   if (Double.IsNaN(x) || Double.IsInfinity(x) || x < a || x > b)
    throw new InvalidDataException("The profile contains values outside the supported range.");
  }
 }

 static class PeakLatch {
  public static void UpdateMax(ref int targetScaled, float peak) {
   int next = Math.Max(0, Math.Min(2000000, (int)Math.Round(peak * 1000000f)));
   while (true) {
    int cur = Volatile.Read(ref targetScaled);
    if (next <= cur) return;
    if (Interlocked.CompareExchange(ref targetScaled, next, cur) == cur) return;
   }
  }
  public static float ReadAndReset(ref int targetScaled) {
   return Interlocked.Exchange(ref targetScaled, 0) / 1000000f;
  }
 }

 // Prepared on the UI thread. Only the audio thread advances the transition.
 sealed class ProfileSwitch {
  public readonly PluginChain Next;
  public readonly double Gain;
  public readonly string FileName;
  public readonly float[] Samples = new float[480];
  public int Warmup;
  public Exception Failure;
  public volatile bool Done;

  public ProfileSwitch(PluginChain next, double gain, string fileName) {
   Next = next; Gain = gain; FileName = fileName;
   Warmup = next.Latency;
  }
 }

 class Dsp {
  public volatile Settings Config = new Settings();
  public volatile bool Muted;
  public PluginChain Chain;
  public volatile ProfileSwitch Pending;
  readonly float[] novaBuffer = new float[480];
  readonly float[] shortInFloat = new float[480];
  readonly float[] shortOutFloat = new float[960];
  public int PluginLatency;
  public double InputPeak, OutputPeak;
  int inLatch, outLatch, clipLatch;
  double outGain = 1, muteGain = 1;
  static readonly double Ceiling = Amp(-1);
  bool firstBlock = true;

  public static double Db(double x) { return 20 * Math.Log10(Math.Max(1e-9, x)); }
  public static double Amp(double db) { return Math.Pow(10, db / 20); }

  public void ReadAndResetPeaks(out float inPeak, out float outPeak, out bool clipped) {
   inPeak = PeakLatch.ReadAndReset(ref inLatch);
   outPeak = PeakLatch.ReadAndReset(ref outLatch);
   clipped = Interlocked.Exchange(ref clipLatch, 0) != 0;
  }

  public void ProcessFloat(float[] inputMono, float[] outputStereo, int count) {
   var change = Pending;
   Settings s = Config;
   double inP = 0, outP = 0;
   double targetMute = Muted ? 0.0 : 1.0;
   if (firstBlock) { muteGain = targetMute; firstBlock = false; }
   for (int i = 0; i < count; i++) {
    float raw = inputMono[i];
    inP = Math.Max(inP, Math.Abs(raw));
    if (muteGain != targetMute)
     muteGain += Math.Max(-1.0 / 240.0, Math.Min(1.0 / 240.0, targetMute - muteGain));
    novaBuffer[i] = (float)(raw * muteGain);
   }
   InputPeak = inP;

   if (change != null && !change.Done) {
    if (s.Bypass) {
     Chain = change.Next;
     change.Done = true;
    } else {
     Array.Copy(novaBuffer, change.Samples, count);
     if (Chain != null) Chain.Process(novaBuffer, count);
     try {
      change.Next.Process(change.Samples, count);
      if (change.Warmup > 0) change.Warmup -= count;
      else {
       // Crossfade one block after the incoming chain fills its delay line.
       for (int i = 0; i < count; i++) {
        float mix = (i + 1f) / count;
        novaBuffer[i] = novaBuffer[i] * (1 - mix) + change.Samples[i] * mix;
       }
       Chain = change.Next;
       change.Done = true;
      }
     } catch (Exception ex) {
      change.Failure = ex;
      change.Done = true;
     }
    }
   } else if (!s.Bypass && Chain != null) Chain.Process(novaBuffer, count);
   PluginLatency = s.Bypass || Chain == null ? 0 : Chain.Latency;

   double gain = change != null && change.Done && change.Failure == null ? change.Gain : s.Gain;
   double targetGain = s.Bypass || gain == 0 ? 1 : Amp(gain);
   bool clipped = false;
   for (int i = 0; i < count; i++) {
    if (outGain != targetGain) outGain = .999 * outGain + .001 * targetGain;
    double scaled = novaBuffer[i] * outGain;
    if (Math.Abs(scaled) > Ceiling) {
     clipped = true;
     scaled = scaled < 0 ? -Ceiling : Ceiling;
    }
    float x = (float)scaled;
    outP = Math.Max(outP, Math.Abs(x));
    outputStereo[i * 2] = outputStereo[i * 2 + 1] = x;
   }
   OutputPeak = outP;
   PeakLatch.UpdateMax(ref inLatch, (float)inP);
   PeakLatch.UpdateMax(ref outLatch, (float)outP);
   if (clipped) Interlocked.Exchange(ref clipLatch, 1);
  }

  public void Process(short[] input, short[] output, int count) {
   for (int i = 0; i < count; i++) shortInFloat[i] = input[i] / 32768f;
   ProcessFloat(shortInFloat, shortOutFloat, count);
   for (int i = 0; i < count; i++) {
    short s = (short)Math.Round(Math.Max(-1.0f, Math.Min(1.0f, shortOutFloat[i * 2])) * 32767f);
    output[i * 2] = output[i * 2 + 1] = s;
   }
  }
 }

 sealed class AudioDeviceException : InvalidOperationException {
  public AudioDeviceException(string message) : base(message) {}
 }

 static class Native {
  [DllImport("avrt.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr AvSetMmThreadCharacteristics(string task, ref uint index);
  [DllImport("avrt.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);
  [StructLayout(LayoutKind.Sequential, Pack = 2)] public struct Format { public ushort tag, channels; public uint rate, bytes; public ushort align, bits, extra; }
  [StructLayout(LayoutKind.Sequential)] public struct Header { public IntPtr data; public uint length, recorded; public UIntPtr user; public uint flags, loops; public IntPtr next; public UIntPtr reserved; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct InCaps { public ushort mid, pid; public uint version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint formats; public ushort channels, reserved; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct OutCaps { public ushort mid, pid; public uint version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint formats; public ushort channels, reserved; public uint support; }
  [DllImport("winmm.dll")] public static extern uint waveInGetNumDevs();
  [DllImport("winmm.dll")] public static extern uint waveOutGetNumDevs();
  [DllImport("winmm.dll", CharSet = CharSet.Unicode)] public static extern uint waveInGetDevCaps(UIntPtr id, out InCaps caps, uint size);
  [DllImport("winmm.dll", CharSet = CharSet.Unicode)] public static extern uint waveOutGetDevCaps(UIntPtr id, out OutCaps caps, uint size);
  [DllImport("winmm.dll")] public static extern uint waveInOpen(out IntPtr h, uint id, ref Format f, IntPtr cb, IntPtr instance, uint flags);
  [DllImport("winmm.dll")] public static extern uint waveOutOpen(out IntPtr h, uint id, ref Format f, IntPtr cb, IntPtr instance, uint flags);
  [DllImport("winmm.dll")] public static extern uint waveInPrepareHeader(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveInUnprepareHeader(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveInAddBuffer(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveOutPrepareHeader(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveOutUnprepareHeader(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveOutWrite(IntPtr h, IntPtr p, uint n);
  [DllImport("winmm.dll")] public static extern uint waveInStart(IntPtr h);
  [DllImport("winmm.dll")] public static extern uint waveInReset(IntPtr h);
  [DllImport("winmm.dll")] public static extern uint waveOutReset(IntPtr h);
  [DllImport("winmm.dll")] public static extern uint waveInClose(IntPtr h);
  [DllImport("winmm.dll")] public static extern uint waveOutClose(IntPtr h);
  public static void Check(uint code, string action) { if (code != 0) throw new AudioDeviceException(action + " (WinMM " + code + "). Check the device and its 48 kHz format."); }
 }

 class Block {
  public IntPtr Ptr, Data; public bool Prepared, Submitted;
  public static uint Size = (uint)Marshal.SizeOf(typeof(Native.Header));
  public Block(int bytes) { Data = Marshal.AllocHGlobal(bytes); Ptr = Marshal.AllocHGlobal((int)Size); Native.Header h = new Native.Header(); h.data = Data; h.length = (uint)bytes; Marshal.StructureToPtr(h, Ptr, false); }
  static readonly int FlagsOffset = (int)Marshal.OffsetOf(typeof(Native.Header), "flags"), RecordedOffset = (int)Marshal.OffsetOf(typeof(Native.Header), "recorded"), LengthOffset = (int)Marshal.OffsetOf(typeof(Native.Header), "length");
  public uint Flags { get { return unchecked((uint)Marshal.ReadInt32(Ptr, FlagsOffset)); } }
  public uint Recorded { get { return unchecked((uint)Marshal.ReadInt32(Ptr, RecordedOffset)); } }
  public void SetLength(int bytes) { Marshal.WriteInt32(Ptr, LengthOffset, bytes); }
  public Native.Header Read() { return (Native.Header)Marshal.PtrToStructure(Ptr, typeof(Native.Header)); }
  public void Free() { Marshal.FreeHGlobal(Ptr); Marshal.FreeHGlobal(Data); Ptr = Data = IntPtr.Zero; }
 }

 class MonitorMix {
  readonly float[] delay = new float[131072];
  readonly float[] rawScratch = new float[480], wetScratch = new float[960], outScratch = new float[960];
  int position; double blend = 1, volume;
  public int DelaySamples = 0;
  public volatile bool Wet = true;
  public volatile float Volume = .25f;

  // False means the fade has finished and no headphone buffer needs submitting.
  public bool ProcessFloat(float[] raw, float[] processedStereo, float[] destStereo, int count) {
   double target = Wet ? 1 : 0, v = Volume;
   if (v == 0 && volume == 0) {
    // Keep dry history aligned across mute, including wraparound and A/B changes.
    int first = Math.Min(count, delay.Length - position);
    Array.Copy(raw, 0, delay, position, first);
    if (first < count) Array.Copy(raw, first, delay, 0, count - first);
    position = (position + count) % delay.Length;
    blend += Math.Max(-count / 480.0, Math.Min(count / 480.0, target - blend));
    Array.Clear(destStereo, 0, count * 2);
    return false;
   }
   int lag = Math.Max(0, Math.Min(delay.Length - 1, DelaySamples));
   const float ceiling = 0.8912509f; // -1 dBFS
   for (int i = 0; i < count; i++) {
    float dry = lag == 0 ? raw[i] : delay[(position - lag) & (delay.Length - 1)];
    delay[position] = raw[i];
    position = (position + 1) & (delay.Length - 1);
    blend += Math.Max(-1.0 / 480, Math.Min(1.0 / 480, target - blend));
    volume += Math.Max(-1.0 / 480, Math.Min(1.0 / 480, v - volume));
    double sample = (dry * (1 - blend) + processedStereo[i * 2] * blend) * volume;
    float y = (float)Math.Max(-ceiling, Math.Min(ceiling, sample));
    destStereo[2 * i] = destStereo[2 * i + 1] = y;
   }
   return true;
  }

  public void Process(short[] raw, short[] processed, short[] dest, int count) {
   for (int i = 0; i < count; i++) {
    rawScratch[i] = raw[i] / 32768f;
    wetScratch[2 * i] = processed[2 * i] / 32768f;
    wetScratch[2 * i + 1] = processed[2 * i + 1] / 32768f;
   }
   ProcessFloat(rawScratch, wetScratch, outScratch, count);
   for (int i = 0; i < count; i++) {
    short y = (short)Math.Round(Math.Max(-0.8912509f, Math.Min(0.8912509f, outScratch[2 * i])) * 32767f);
    dest[2 * i] = dest[2 * i + 1] = y;
   }
  }
 }

 public enum VoiceCheckState { Idle = 0, Recording = 1, Playing = 2 }

 sealed class VoiceCheckLoop {
  public const int MaxFrames = 48000 * 5;
  float[] buffer;
  readonly object sync = new object();
  volatile VoiceCheckState state = VoiceCheckState.Idle;
  int length, cursor;

  public VoiceCheckState State { get { return state; } }
  public float Progress {
   get {
    lock (sync) {
     if (state == VoiceCheckState.Recording) return (float)length / MaxFrames;
     if (state == VoiceCheckState.Playing && length > 0) return (float)cursor / length;
     return 0f;
    }
   }
  }

  public void StartRecording() {
   // Allocate on the UI thread, only when a recording is requested.
   if (buffer == null) buffer = new float[MaxFrames];
   lock (sync) { length = 0; cursor = 0; state = VoiceCheckState.Recording; }
  }

  public void FinishRecordingOrStop() {
   lock (sync) {
    if (state == VoiceCheckState.Recording) {
     if (length >= 4800) { cursor = 0; state = VoiceCheckState.Playing; }
     else { length = 0; cursor = 0; state = VoiceCheckState.Idle; }
    } else {
     state = VoiceCheckState.Idle; cursor = 0;
    }
   }
  }

  public void Cancel() {
   lock (sync) { state = VoiceCheckState.Idle; length = 0; cursor = 0; }
  }

  // Returns true when playing back the recorded loop (send-to-apps stays muted).
  public bool ProcessBlock(float[] mono, int count) {
   if (state == VoiceCheckState.Idle) return false;
   lock (sync) {
    if (state == VoiceCheckState.Recording) {
     int copy = Math.Min(count, MaxFrames - length);
     if (copy > 0) { Array.Copy(mono, 0, buffer, length, copy); length += copy; }
     if (length >= MaxFrames) { cursor = 0; state = VoiceCheckState.Playing; }
     return false;
    }
    if (state == VoiceCheckState.Playing && length > 0) {
     for (int i = 0; i < count; i++) {
      mono[i] = buffer[cursor];
      cursor++;
      if (cursor >= length) cursor = 0;
     }
     return true;
    }
    return false;
   }
  }
 }

 class AudioEngine : IDisposable {
  AutoResetEvent captureReady;
  public long DeviceWaits;
  public volatile bool MultimediaScheduled;
  IntPtr input, output, monitor;
  readonly List<Block> inputs = new List<Block>(), outputs = new List<Block>(), monitors = new List<Block>();
  WasapiAudio.CaptureStream wasapiIn;
  WasapiAudio.RenderStream wasapiOut;
  volatile WasapiAudio.RenderStream wasapiMon;
  string monitorId;
  Thread worker;
  volatile bool stop;
  int monitorLatch;

  public readonly MonitorMix Monitor = new MonitorMix();
  public readonly VoiceCheckLoop VoiceLoop = new VoiceCheckLoop();
  public int MonitorDrops;
  public long CapturedFrames, MonitorFrames, MonitorCompletedBuffers;
  public volatile float MonitorLevel, ProcessMs;
  public readonly Dsp Dsp = new Dsp();
  public volatile string Error, MonitorWarning;
  public volatile bool DeviceLost;
  public volatile float InLevel, OutLevel;
  public int Drops;
  public volatile bool Running;
  public AudioBackend ActiveBackend { get; private set; }

  public void ReadMeters(out float inPeak, out float outPeak, out float monPeak, out bool clipped) {
   Dsp.ReadAndResetPeaks(out inPeak, out outPeak, out clipped);
   monPeak = PeakLatch.ReadAndReset(ref monitorLatch);
  }

  public static List<AudioDeviceInfo> Devices(bool capture, AudioBackend backend) {
   if (backend == AudioBackend.Wasapi) {
    try { return WasapiAudio.ListDevices(capture); }
    catch { return new List<AudioDeviceInfo>(); }
   }
   return WinMmDevices(capture);
  }

  public static List<string> Devices(bool capture) {
   var list = new List<string>();
   foreach (var d in WinMmDevices(capture)) list.Add(d.Name);
   return list;
  }

  static List<AudioDeviceInfo> WinMmDevices(bool capture) {
   var list = new List<AudioDeviceInfo>();
   uint n = capture ? Native.waveInGetNumDevs() : Native.waveOutGetNumDevs();
   for (uint i = 0; i < n; i++) {
    if (capture) {
     Native.InCaps c;
     Native.Check(Native.waveInGetDevCaps((UIntPtr)i, out c, (uint)Marshal.SizeOf(typeof(Native.InCaps))), "Read microphone");
     list.Add(new AudioDeviceInfo { LegacyIndex = (int)i, Id = "", Name = c.name, Backend = AudioBackend.WinMm });
    } else {
     Native.OutCaps c;
     Native.Check(Native.waveOutGetDevCaps((UIntPtr)i, out c, (uint)Marshal.SizeOf(typeof(Native.OutCaps))), "Read output");
     list.Add(new AudioDeviceInfo { LegacyIndex = (int)i, Id = "", Name = c.name, Backend = AudioBackend.WinMm });
    }
   }
   return list;
  }

  public void Start(int inId, int outId, int monitorId) {
   ActiveBackend = AudioBackend.WinMm;
   StartWinMm(inId, outId, monitorId);
  }

  public void Start(AudioBackend backend, AudioDeviceInfo inDev, AudioDeviceInfo outDev, AudioDeviceInfo monDev) {
   ActiveBackend = backend;
   if (backend == AudioBackend.Wasapi) StartWasapi(inDev, outDev, monDev);
   else StartWinMm(inDev != null ? inDev.LegacyIndex : -1, outDev != null ? outDev.LegacyIndex : -1, monDev != null ? monDev.LegacyIndex : -1);
  }

  public void SetMonitorVolume(float volume) {
   // Open on the UI thread only when needed. Publish the initialized stream
   // before the worker sees the nonzero volume.
   if (volume > 0 && !String.IsNullOrEmpty(monitorId) && wasapiMon == null) {
    try { wasapiMon = new WasapiAudio.RenderStream(monitorId); }
    catch (COMException ex) {
     if (wasapiOut == null) {
      if (!Running) throw;
      Error = "Headphone monitor unavailable (" + ex.Message + ").";
      return;
     }
     MonitorWarning = "Headphone monitor unavailable (" + ex.Message + ").";
    }
   }
   Monitor.Volume = volume;
  }

  void StartWasapi(AudioDeviceInfo inDev, AudioDeviceInfo outDev, AudioDeviceInfo monDev) {
   try {
    if (inDev == null || String.IsNullOrEmpty(inDev.Id)) throw new InvalidOperationException("No WASAPI microphone selected.");
    wasapiIn = new WasapiAudio.CaptureStream(inDev.Id);
    if (outDev != null && !String.IsNullOrEmpty(outDev.Id)) wasapiOut = new WasapiAudio.RenderStream(outDev.Id);
    monitorId = monDev != null ? monDev.Id : null;
    SetMonitorVolume(Monitor.Volume);
    if (Dsp.Chain != null) Dsp.Chain.Start();
    if (wasapiOut != null) wasapiOut.Start();
    wasapiIn.Start();
    Running = true;
    worker = new Thread(LoopWasapi) { IsBackground = true, Name = "Voice Studio Audio (WASAPI)", Priority = ThreadPriority.AboveNormal };
    worker.Start();
   } catch { Dispose(); throw; }
  }

  void StartWinMm(int inId, int outId, int monitorId) {
   try {
    Native.Format f = new Native.Format(); f.tag = 1; f.channels = 1; f.rate = 48000; f.bytes = 96000; f.align = 2; f.bits = 16;
    captureReady = new AutoResetEvent(false); Native.Check(Native.waveInOpen(out input, (uint)inId, ref f, captureReady.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000), "Open microphone");
    f.channels = 2; f.align = 4; f.bytes = 192000;
    if (outId >= 0) Native.Check(Native.waveOutOpen(out output, (uint)outId, ref f, IntPtr.Zero, IntPtr.Zero, 0), "Open output");
    if (monitorId >= 0) Native.Check(Native.waveOutOpen(out monitor, (uint)monitorId, ref f, IntPtr.Zero, IntPtr.Zero, 0), "Open monitoring headphones");
    for (int i = 0; i < 6; i++) { Block b = new Block(960); inputs.Add(b); Native.Check(Native.waveInPrepareHeader(input, b.Ptr, Block.Size), "Prepare input"); b.Prepared = true; Native.Check(Native.waveInAddBuffer(input, b.Ptr, Block.Size), "Queue input"); }
    if (output != IntPtr.Zero) PrepareOutput(output, outputs, 12);
    if (monitor != IntPtr.Zero) PrepareOutput(monitor, monitors);
    if (Dsp.Chain != null) Dsp.Chain.Start(); Native.Check(Native.waveInStart(input), "Start capture"); Running = true;
    worker = new Thread(LoopWinMm) { IsBackground = true, Name = "Voice Studio Audio (WinMM)", Priority = ThreadPriority.AboveNormal };
    worker.Start();
   } catch { Dispose(); throw; }
  }

  void LoopWasapi() {
   const int ringCap = 16384;
   float[] ring = new float[ringCap];
   int writePos = 0, readPos = 0, buffered = 0;
   float[] engineMono = new float[480], dstStereo = new float[960], monStereo = new float[960], silenceStereo = new float[960];
   int silentBlocks = 0;
   Stopwatch timer = new Stopwatch();
   uint taskIndex = 0;
   IntPtr scheduling = Native.AvSetMmThreadCharacteristics("Audio", ref taskIndex);
   MultimediaScheduled = scheduling != IntPtr.Zero;
   try {
    while (!stop) {
     bool signaled = wasapiIn.ReadyEvent.WaitOne(100);
     if (stop) break;
     if (!signaled) Interlocked.Increment(ref DeviceWaits);
     int droppedCapture;
     int read = wasapiIn.DrainAvailable(ring, ref writePos, ringCap - buffered, out droppedCapture);
     buffered += read;
     if (droppedCapture > 0) Interlocked.Increment(ref Drops);
     while (buffered >= 480 && !stop) {
      int first = Math.Min(480, ringCap - readPos);
      Array.Copy(ring, readPos, engineMono, 0, first);
      if (first < 480) Array.Copy(ring, 0, engineMono, first, 480 - first);
      readPos = (readPos + 480) % ringCap;
      buffered -= 480;
      Interlocked.Add(ref CapturedFrames, 480);

      bool isLoopPlaying = VoiceLoop.ProcessBlock(engineMono, 480);
      timer.Restart();
      Dsp.ProcessFloat(engineMono, dstStereo, 480);
      timer.Stop();
      ProcessMs = (float)timer.Elapsed.TotalMilliseconds;
      InLevel = (float)Dsp.InputPeak;
      OutLevel = (float)Dsp.OutputPeak;

      if (wasapiOut != null) {
       float[] appOut = isLoopPlaying ? silenceStereo : dstStereo;
       if (!wasapiOut.WriteStereo(appOut, 480)) Interlocked.Increment(ref Drops);
      }

      if (!String.IsNullOrEmpty(monitorId)) {
       Monitor.DelaySamples = Dsp.PluginLatency;
       bool audible = Monitor.ProcessFloat(engineMono, dstStereo, monStereo, 480);
       var headphones = wasapiMon;
       if (headphones == null) { MonitorLevel = 0; continue; }
       try {
        if (!audible) {
         MonitorLevel = 0;
         // Drain the final fade before pausing the 60 ms render buffer.
         if (silentBlocks < 8 && ++silentBlocks == 8) headphones.Pause();
         continue;
        }
        silentBlocks = 0;
        float peak = 0f;
        for (int i = 0; i < 960; i += 2) peak = Math.Max(peak, Math.Abs(monStereo[i]));
        MonitorLevel = peak;
        PeakLatch.UpdateMax(ref monitorLatch, peak);
        headphones.Start();
        if (!headphones.WriteStereo(monStereo, 480)) Interlocked.Increment(ref MonitorDrops);
        else Interlocked.Add(ref MonitorFrames, 480);
       } catch (COMException ex) {
        if (wasapiOut == null) throw;
        MonitorWarning = "Headphone monitor disconnected (" + ex.Message + ").";
        headphones.Dispose();
        wasapiMon = null;
       }
      }
     }
    }
   } catch (Exception ex) {
    DeviceLost = ex is COMException;
    Error = ex.Message;
   } finally {
    if (scheduling != IntPtr.Zero) Native.AvRevertMmThreadCharacteristics(scheduling);
    MultimediaScheduled = false;
    Running = false;
   }
  }

  static void PrepareOutput(IntPtr handle, List<Block> blocks, int capacity = 6) {
   for (int i = 0; i < capacity; i++) { Block b = new Block(1920); blocks.Add(b); Native.Check(Native.waveOutPrepareHeader(handle, b.Ptr, Block.Size), "Prepare output"); b.Prepared = true; }
  }

  static bool Send(IntPtr handle, List<Block> blocks, ref int index, short[] samples, int count) {
   Block o = blocks[index];
   if (o.Submitted && (o.Flags & 1) == 0) return false;
   Marshal.Copy(samples, 0, o.Data, count * 2);
   o.SetLength(count * 4);
   Native.Check(Native.waveOutWrite(handle, o.Ptr, Block.Size), "Send audio");
   o.Submitted = true;
   index = (index + 1) % blocks.Count;
   return true;
  }

  void LoopWinMm() {
   short[] src = new short[480], dst = new short[960], listen = new short[960], silence = new short[960];
   float[] engineMono = new float[480], dstFloat = new float[960], listenFloat = new float[960];
   int index = 0, outIndex = 0, monitorIndex = 0;
   Stopwatch timer = new Stopwatch();
   uint taskIndex = 0;
   IntPtr scheduling = Native.AvSetMmThreadCharacteristics("Audio", ref taskIndex);
   MultimediaScheduled = scheduling != IntPtr.Zero;
   try {
    while (!stop) {
     Block b = inputs[index];
     if ((b.Flags & 1) == 0) { Interlocked.Increment(ref DeviceWaits); captureReady.WaitOne(100); continue; }
     int count = Math.Min(480, (int)b.Recorded / 2);
     if (count == 0) { Native.Check(Native.waveInAddBuffer(input, b.Ptr, Block.Size), "Receive audio"); index = (index + 1) % inputs.Count; continue; }
     Interlocked.Add(ref CapturedFrames, count);
     Marshal.Copy(b.Data, src, 0, count);
     for (int i = 0; i < count; i++) engineMono[i] = src[i] / 32768f;
     bool isLoopPlaying = VoiceLoop.ProcessBlock(engineMono, count);
     timer.Restart();
     Dsp.ProcessFloat(engineMono, dstFloat, count);
     timer.Stop();
     ProcessMs = (float)timer.Elapsed.TotalMilliseconds;
     InLevel = (float)Dsp.InputPeak;
     OutLevel = (float)Dsp.OutputPeak;
     for (int i = 0; i < count; i++) {
      short y = (short)Math.Round(Math.Max(-1.0f, Math.Min(1.0f, dstFloat[i * 2])) * 32767f);
      dst[i * 2] = dst[i * 2 + 1] = y;
     }
     if (output != IntPtr.Zero && !Send(output, outputs, ref outIndex, isLoopPlaying ? silence : dst, count)) Interlocked.Increment(ref Drops);
     Monitor.DelaySamples = Dsp.PluginLatency;
     if (monitor != IntPtr.Zero && Monitor.ProcessFloat(engineMono, dstFloat, listenFloat, count)) {
      float peak = 0;
      for (int i = 0; i < count; i++) {
       float f = listenFloat[i * 2];
       peak = Math.Max(peak, Math.Abs(f));
       short y = (short)Math.Round(Math.Max(-0.8912509f, Math.Min(0.8912509f, f)) * 32767f);
       listen[i * 2] = listen[i * 2 + 1] = y;
      }
      MonitorLevel = peak;
      PeakLatch.UpdateMax(ref monitorLatch, peak);
      Block queued = monitors[monitorIndex];
      if (queued.Submitted && (queued.Flags & 1) != 0) Interlocked.Increment(ref MonitorCompletedBuffers);
      if (!Send(monitor, monitors, ref monitorIndex, listen, count)) Interlocked.Increment(ref MonitorDrops);
      else Interlocked.Add(ref MonitorFrames, count);
     } else MonitorLevel = 0;
     Native.Check(Native.waveInAddBuffer(input, b.Ptr, Block.Size), "Receive audio");
     index = (index + 1) % inputs.Count;
    }
   } catch (Exception ex) {
    DeviceLost = ex is AudioDeviceException;
    Error = ex.Message;
   }
   finally { if (scheduling != IntPtr.Zero) Native.AvRevertMmThreadCharacteristics(scheduling); MultimediaScheduled = false; Running = false; }
  }

  public void Dispose() {
   stop = true;
   if (captureReady != null) captureReady.Set();
   if (wasapiIn != null && wasapiIn.ReadyEvent != null) try { wasapiIn.ReadyEvent.Set(); } catch {}
   if (worker != null) { worker.Join(); worker = null; }
   if (Dsp.Chain != null) Dsp.Chain.Stop();
   if (wasapiIn != null) { wasapiIn.Dispose(); wasapiIn = null; }
   if (wasapiOut != null) { wasapiOut.Dispose(); wasapiOut = null; }
   if (wasapiMon != null) { wasapiMon.Dispose(); wasapiMon = null; }
   if (input != IntPtr.Zero) Native.waveInReset(input); if (output != IntPtr.Zero) Native.waveOutReset(output); if (monitor != IntPtr.Zero) Native.waveOutReset(monitor);
   foreach (Block b in inputs) { if (b.Prepared) Native.waveInUnprepareHeader(input, b.Ptr, Block.Size); b.Free(); } inputs.Clear();
   foreach (Block b in outputs) { if (b.Prepared) Native.waveOutUnprepareHeader(output, b.Ptr, Block.Size); b.Free(); } outputs.Clear();
   foreach (Block b in monitors) { if (b.Prepared) Native.waveOutUnprepareHeader(monitor, b.Ptr, Block.Size); b.Free(); } monitors.Clear();
   if (monitor != IntPtr.Zero) { Native.waveOutClose(monitor); monitor = IntPtr.Zero; }
   if (input != IntPtr.Zero) { Native.waveInClose(input); input = IntPtr.Zero; }
   if (output != IntPtr.Zero) { Native.waveOutClose(output); output = IntPtr.Zero; }
   if (captureReady != null) { captureReady.Dispose(); captureReady = null; }
   Running = false;
  }
 }
}
