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
  const string Lib = "VstBridge.dll"; IntPtr handle; Form editor; System.Windows.Forms.Timer idle;
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern IntPtr vs_open(string path);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern void vs_close(IntPtr p);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr vs_error();
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr vs_name(IntPtr p);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_power(IntPtr p, int on);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_process(IntPtr p, [In, Out] float[] audio, int n);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_latency(IntPtr p);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_editor(IntPtr p, IntPtr hwnd);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern void vs_editor_close(IntPtr p);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_save(IntPtr p, [Out] byte[] data, int size);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_restore(IntPtr p, byte[] data, int size);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_count(IntPtr p);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)] static extern int vs_param(IntPtr p, int index, StringBuilder name, out double value);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int vs_set(IntPtr p, int index, double value);
  [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern void vs_idle(IntPtr p);
  static void Check(int result) { if (result <= 0) throw new InvalidOperationException(Marshal.PtrToStringAnsi(vs_error())); }

  public string Name { get; private set; }
  public int Latency { get { return vs_latency(handle); } }
  public int ParameterCount { get { return vs_count(handle); } }
  public bool IsEditorOpen { get { return editor != null && !editor.IsDisposed; } }

  public Vst3Host(string path) {
   handle = vs_open(path);
   if (handle == IntPtr.Zero) Check(0);
   Name = Marshal.PtrToStringAnsi(vs_name(handle));
  }
  public void Start() { Check(vs_power(handle, 1)); }
  public void Stop() { Check(vs_power(handle, 0)); }
  public void Process(float[] data, int n) { Check(vs_process(handle, data, n)); }
  public byte[] Save() { int n = vs_save(handle, null, 0); Check(n); byte[] data = new byte[n]; Check(vs_save(handle, data, n)); return data; }
  public void Load(byte[] data) { if (data != null) Check(vs_restore(handle, data, data.Length)); }
  public string Parameter(int index, out double value) { var name = new StringBuilder(128); Check(vs_param(handle, index, name, out value)); return name.ToString(); }
  public void Set(int index, double value) { Check(vs_set(handle, index, value)); }

  public void ShowEditor(Form owner) {
   if (editor != null && !editor.IsDisposed) { editor.Activate(); return; }
   var f = new Form { Text = Name + " - Voice Studio", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.None };
   UiTheme.ApplyDarkTitleBar(f.Handle);
   try {
    Check(vs_editor(handle, f.Handle));
    editor = f;
    idle = new System.Windows.Forms.Timer { Interval = 33 };
    idle.Tick += delegate { vs_idle(handle); };
    idle.Start();
    f.FormClosed += delegate { if (idle != null) { idle.Stop(); idle.Dispose(); idle = null; } vs_editor_close(handle); editor = null; };
    f.Show(owner);
   } catch { vs_editor_close(handle); f.Dispose(); throw; }
  }
  public void CloseEditor() { if (editor != null && !editor.IsDisposed) editor.Close(); }
  public void Dispose() { CloseEditor(); if (handle != IntPtr.Zero) { vs_close(handle); handle = IntPtr.Zero; } }
 }

 [DataContract] public sealed class PluginSpec {
  [DataMember] public string Path;
  [DataMember] public bool Enabled = true;
  [DataMember] public byte[] State;
 }

 [DataContract] public sealed class ChainProfile {
  [DataMember] public int Version = 2;
  [DataMember] public List<PluginSpec> Plugins = new List<PluginSpec>();
  [DataMember] public double Gain;
  public static ChainProfile Read(string path) {
   using (var f = File.OpenRead(path)) {
    if (f.Length > 128 * 1024 * 1024) throw new InvalidDataException("Profile is too large.");
    return (ChainProfile)new DataContractJsonSerializer(typeof(ChainProfile)).ReadObject(f);
   }
  }
  public void Write(string path) {
   Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
   string temp = path + ".tmp";
   using (var f = File.Create(temp)) new DataContractJsonSerializer(typeof(ChainProfile)).WriteObject(f, this);
   if (File.Exists(path)) File.Replace(temp, path, null);
   else File.Move(temp, path);
  }
 }

 sealed class PluginNode : IDisposable {
  public string Path, Name;
  public volatile bool Enabled = true;
  public Vst3Host Vst3;
  public Vst2Host Vst2;

  public PluginNode(string path) : this(path, AppPaths.Plugins) {}

  public PluginNode(string path, string portableRoot) {
   string remappedRelative;
   string absolute = ResolvePortable(path, portableRoot, out remappedRelative);
   Path = remappedRelative ?? path;
   if (System.IO.Path.GetExtension(absolute).Equals(".vst3", StringComparison.OrdinalIgnoreCase)) {
    Vst3 = new Vst3Host(absolute);
    Name = Vst3.Name;
   } else {
    Vst2 = new Vst2Host(absolute);
    Name = Vst2.Name;
   }
  }

  public string Format { get { return Vst3 != null ? "VST3" : "VST2"; } }
  public int Latency { get { return Vst3 != null ? Vst3.Latency : Vst2.Latency; } }
  public double LatencyMs { get { return Latency / 48.0; } }
  public bool IsEditorOpen { get { return Vst3 != null ? Vst3.IsEditorOpen : (Vst2 != null && Vst2.IsEditorOpen); } }

  public static string Resolve(string path) {
   string abs = System.IO.Path.GetFullPath(System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path));
   if (Directory.Exists(abs)) {
    string dir = System.IO.Path.Combine(abs, "Contents", "x86_64-win");
    if (!Directory.Exists(dir)) throw new InvalidDataException("This VST3 bundle does not contain a Windows x64 module.");
    string[] files = Directory.GetFiles(dir, "*.vst3");
    if (files.Length != 1) throw new InvalidDataException("Expected one x64 module in the VST3 bundle.");
    return files[0];
   }
   if (!File.Exists(abs)) throw new FileNotFoundException("Plugin not found: " + System.IO.Path.GetFileName(abs) + " (" + path + ").", abs);
   return abs;
  }

  public static string ResolvePortable(string path, string pluginsRoot, out string remappedRelative) {
   remappedRelative = null;
   try {
    return Resolve(path);
   } catch (FileNotFoundException) {
    // Fallback for profiles imported across folders/installations: match leaf plugin file or bundle name inside pluginsRoot.
    string candidate = FindPortableMatch(path, pluginsRoot);
    if (candidate == null) throw;
    string baseDir = System.IO.Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
    if (candidate.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
     remappedRelative = candidate.Substring(baseDir.Length).TrimStart(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
    else remappedRelative = candidate;
    return Resolve(candidate);
   }
  }

  internal static string FindPortableMatch(string originalPath, string pluginsRoot) {
   if (String.IsNullOrWhiteSpace(originalPath) || String.IsNullOrWhiteSpace(pluginsRoot) || !Directory.Exists(pluginsRoot)) return null;
   string clean = originalPath.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
   string leaf = System.IO.Path.GetFileName(clean);
   // If path pointed inside Foo.vst3\Contents\x86_64-win\Foo.vst3, also check bundle folder name.
   string bundleLeaf = null;
   string p1 = System.IO.Path.GetDirectoryName(clean);
   if (!String.IsNullOrEmpty(p1) && System.IO.Path.GetFileName(p1).Equals("x86_64-win", StringComparison.OrdinalIgnoreCase)) {
    string p2 = System.IO.Path.GetDirectoryName(p1);
    if (!String.IsNullOrEmpty(p2) && System.IO.Path.GetFileName(p2).Equals("Contents", StringComparison.OrdinalIgnoreCase)) {
     string b = System.IO.Path.GetDirectoryName(p2);
     if (!String.IsNullOrEmpty(b)) bundleLeaf = System.IO.Path.GetFileName(b);
    }
   }
   var matches = new List<string>();
   foreach (string guidDir in Directory.GetDirectories(pluginsRoot)) {
    string fileTarget = System.IO.Path.Combine(guidDir, leaf);
    if (File.Exists(fileTarget) || Directory.Exists(fileTarget)) { matches.Add(fileTarget); continue; }
    if (bundleLeaf != null) {
     string bundleTarget = System.IO.Path.Combine(guidDir, bundleLeaf);
     if (Directory.Exists(bundleTarget)) matches.Add(bundleTarget);
    }
   }
   return matches.Count == 1 ? matches[0] : null;
  }

  public void Start() { if (Vst3 != null) Vst3.Start(); else Vst2.Start(); }
  public void Stop() { if (Vst3 != null) Vst3.Stop(); else Vst2.Stop(); }
  public void Process(float[] x, int n) { if (Vst3 != null) Vst3.Process(x, n); else Vst2.Process(x, n); }
  public byte[] Save() { return Vst3 != null ? Vst3.Save() : Vst2.SaveState(); }
  public void Load(byte[] data) { if (data == null) return; if (Vst3 != null) Vst3.Load(data); else Vst2.LoadState(data); }
  public void Edit(Form owner) { if (Vst3 != null) Vst3.ShowEditor(owner); else Vst2.ShowEditor(owner); }
  public void CloseEditor() { if (Vst3 != null) Vst3.CloseEditor(); else Vst2.CloseEditor(); }
  public void Dispose() { if (Vst3 != null) Vst3.Dispose(); if (Vst2 != null) Vst2.Dispose(); }
  public override string ToString() { return (Enabled ? "ON    " : "OFF   ") + Name; }
 }

 sealed class PluginChain : IDisposable {
  public readonly List<PluginNode> Nodes = new List<PluginNode>();
  public readonly object Sync = new object();
  volatile PluginNode[] order = new PluginNode[0];
  bool running;

  public void RebuildOrder() {
   lock (Sync) { order = Nodes.ToArray(); }
  }

  public int Latency {
   get {
    var cur = order;
    int n = 0;
    for (int i = 0; i < cur.Length; i++) if (cur[i].Enabled) n += cur[i].Latency;
    return Math.Min(130000, n);
   }
  }

  public void Start() {
   lock (Sync) {
    RebuildOrder();
    try { foreach (var p in Nodes) p.Start(); running = true; }
    catch { foreach (var p in Nodes) try { p.Stop(); } catch {} throw; }
   }
  }

  public void Stop() { lock (Sync) { foreach (var p in Nodes) p.Stop(); running = false; } }

  public void Process(float[] data, int count) {
   var cur = order;
   for (int i = 0; i < cur.Length; i++) if (cur[i].Enabled) cur[i].Process(data, count);
  }

  public void Add(PluginNode node) {
   lock (Sync) { Nodes.Add(node); RebuildOrder(); }
  }

  public void Move(int index, int to) {
   lock (Sync) {
    if (index < 0 || to < 0 || index >= Nodes.Count || to >= Nodes.Count) return;
    var item = Nodes[index];
    Nodes.RemoveAt(index);
    Nodes.Insert(to, item);
    RebuildOrder();
   }
  }

  public void RemoveAndCleanup(int index, string pluginsRoot) {
   PluginNode victim;
   string victimFolder;
   bool sharedFolder = false;
   lock (Sync) {
    if (index < 0 || index >= Nodes.Count) return;
    victim = Nodes[index];
    victimFolder = GetManagedFolder(victim.Path, pluginsRoot);
    Nodes.RemoveAt(index);
    RebuildOrder();
    if (victimFolder != null) {
     foreach (var other in Nodes) {
      if (String.Equals(GetManagedFolder(other.Path, pluginsRoot), victimFolder, StringComparison.OrdinalIgnoreCase)) {
       sharedFolder = true; break;
      }
     }
    }
   }
   victim.Dispose();
   if (victimFolder != null && !sharedFolder && Directory.Exists(victimFolder)) {
    try { Directory.Delete(victimFolder, true); } catch {}
   }
  }

  internal static string GetManagedFolder(string pluginPath, string pluginsRoot) {
   if (String.IsNullOrWhiteSpace(pluginPath) || String.IsNullOrWhiteSpace(pluginsRoot)) return null;
   string root = Path.GetFullPath(pluginsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
   string abs = Path.GetFullPath(Path.IsPathRooted(pluginPath) ? pluginPath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, pluginPath));
   if (!abs.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
   string rest = abs.Substring(root.Length + 1);
   int sep = rest.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar });
   string childName = sep > 0 ? rest.Substring(0, sep) : rest;
   if (String.IsNullOrEmpty(childName)) return null;
   string childFull = Path.Combine(root, childName);
   return Directory.Exists(childFull) ? childFull : null;
  }

  public ChainProfile Snapshot(double gain) {
   PluginNode[] cur;
   lock (Sync) { cur = Nodes.ToArray(); }
   var profile = new ChainProfile { Gain = gain };
   foreach (var p in cur) profile.Plugins.Add(new PluginSpec { Path = p.Path, Enabled = p.Enabled, State = p.Save() });
   return profile;
  }

  public static PluginChain From(ChainProfile profile) {
   if (profile == null || profile.Version != 2 || profile.Plugins == null || profile.Plugins.Count > 32 || Double.IsNaN(profile.Gain) || Double.IsInfinity(profile.Gain) || Math.Abs(profile.Gain) > 24)
    throw new InvalidDataException("Unsupported or invalid chain profile.");
   var c = new PluginChain();
   try {
    foreach (var s in profile.Plugins) {
     if (s == null || String.IsNullOrWhiteSpace(s.Path) || (s.State != null && s.State.Length > 32 * 1024 * 1024))
      throw new InvalidDataException("Invalid plugin entry.");
     var p = new PluginNode(s.Path);
     c.Nodes.Add(p);
     p.Enabled = s.Enabled;
     p.Load(s.State);
    }
    c.RebuildOrder();
    return c;
   } catch { c.Dispose(); throw; }
  }

  public void Dispose() {
   lock (Sync) {
    if (running) Stop();
    order = new PluginNode[0];
    foreach (var p in Nodes) p.Dispose();
    Nodes.Clear();
   }
  }
 }
}
