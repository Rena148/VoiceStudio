using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace VoiceStudio {
 [DataContract] sealed class StartupSettings {
  [DataMember] public string Microphone, Output, Listen;
  [DataMember(EmitDefaultValue = false)] public string MicrophoneId, OutputId, ListenId;
  [DataMember] public int Volume = 25;
  [DataMember] public bool Wet = true, Bypass, AutoStart, Minimized;
  [DataMember] public string Theme = "graphite", Backend = "Wasapi";
  [DataMember] public bool Muted, Hotkeys = true, PendingAutoStart;

  [OnDeserializing]
  void OnDeserializing(StreamingContext ctx) {
   Volume = 25; Wet = true; Theme = "graphite"; Backend = "Wasapi"; Hotkeys = true;
  }

  public static string FilePath { get { return Path.Combine(AppPaths.Data, "Startup.json"); } }

  public AudioBackend ParsedBackend {
   get { return String.Equals(Backend, "WinMm", StringComparison.OrdinalIgnoreCase) ? AudioBackend.WinMm : AudioBackend.Wasapi; }
   set { Backend = value == AudioBackend.WinMm ? "WinMm" : "Wasapi"; }
  }

  public static StartupSettings Read(string path) {
   if (!File.Exists(path)) return new StartupSettings();
   using (var f = File.OpenRead(path)) {
    if (f.Length > 65536) throw new InvalidDataException("Startup settings are too large.");
    var s = (StartupSettings)new DataContractJsonSerializer(typeof(StartupSettings)).ReadObject(f);
    if (s == null || s.Volume < 0 || s.Volume > 100) throw new InvalidDataException("Invalid startup settings.");
    s.Theme = UiTheme.ParseOrDefault(s.Theme).Id;
    s.Backend = String.Equals(s.Backend, "WinMm", StringComparison.OrdinalIgnoreCase) ? "WinMm" : "Wasapi";
    return s;
   }
  }

  public void Write(string path) {
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   string temp = path + ".tmp";
   using (var f = File.Create(temp)) new DataContractJsonSerializer(typeof(StartupSettings)).WriteObject(f, this);
   if (File.Exists(path)) File.Replace(temp, path, null);
   else File.Move(temp, path);
  }

  internal static int Find(string[] devices, string name) {
   if (String.IsNullOrEmpty(name)) return -1;
   int result = -1;
   for (int i = 0; i < devices.Length; i++) {
    if (String.Equals(devices[i], name, StringComparison.Ordinal)) {
     if (result >= 0) return -1;
     result = i;
    }
   }
   return result;
  }

  // Runtime recovery must never pick a different endpoint with the same label.
  internal static int FindExact(AudioDeviceInfo[] devices, string id, string name) {
   bool useId = !String.IsNullOrEmpty(id);
   if (!useId && String.IsNullOrEmpty(name)) return -1;
   int found = -1;
   for (int i = 0; i < devices.Length; i++) {
    if (useId ? devices[i].Id == id : devices[i].Name == name) {
     if (found >= 0) return -1;
     found = i;
    }
   }
   return found;
  }

  // Never select a wrong or ambiguous device; safely migrate unique 31-char WinMM truncated names.
  internal static int FindDevice(AudioDeviceInfo[] devices, string savedId, string savedName) {
   if (devices == null || devices.Length == 0) return -1;
   if (!String.IsNullOrEmpty(savedId)) {
    int idHit = -1;
    for (int i = 0; i < devices.Length; i++) {
     if (String.Equals(devices[i].Id, savedId, StringComparison.Ordinal)) {
      if (idHit >= 0) { idHit = -1; break; }
      idHit = i;
     }
    }
    if (idHit >= 0) return idHit;
   }
   if (String.IsNullOrEmpty(savedName)) return -1;
   int exact = -1;
   for (int i = 0; i < devices.Length; i++) {
    if (String.Equals(devices[i].Name, savedName, StringComparison.Ordinal)) {
     if (exact >= 0) return -1;
     exact = i;
    }
   }
   if (exact >= 0) return exact;
   if (savedName.Length >= 25) {
    int prefixHit = -1;
    for (int i = 0; i < devices.Length; i++) {
     string devName = devices[i].Name ?? "";
     if (devName.StartsWith(savedName, StringComparison.Ordinal)) {
      if (prefixHit >= 0) return -1;
      prefixHit = i;
     }
    }
    return prefixHit;
   }
   return -1;
  }
 }
}
