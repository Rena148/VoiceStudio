using System;
using System.IO;
using System.Collections.Generic;

namespace VoiceStudio {
 sealed class ScannedPlugin {
  public string Name, Format, SourcePath;
  public bool AlreadyImported;
 }

 static class PluginScanner {
  public static string NormalizeSource(string path) {
   if (String.IsNullOrWhiteSpace(path)) return path;
   string full = Path.GetFullPath(path);
   string parent = Path.GetDirectoryName(full);
   if (!String.IsNullOrEmpty(parent) && Path.GetFileName(parent).Equals("x86_64-win", StringComparison.OrdinalIgnoreCase)) {
    string p2 = Path.GetDirectoryName(parent);
    if (!String.IsNullOrEmpty(p2) && Path.GetFileName(p2).Equals("Contents", StringComparison.OrdinalIgnoreCase))
     return Path.GetDirectoryName(p2);
   }
   return full;
  }

  public static bool IsSupportedPath(string path) {
   if (String.IsNullOrWhiteSpace(path)) return false;
   string ext = Path.GetExtension(path);
   if (!ext.Equals(".vst3", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".dll", StringComparison.OrdinalIgnoreCase)) return false;
   return File.Exists(path) || Directory.Exists(path);
  }

  public static List<ScannedPlugin> ScanSystem(IEnumerable<string> activeNames) {
   var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if (activeNames != null) foreach (string n in activeNames) if (!String.IsNullOrEmpty(n)) existing.Add(n);
   var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var results = new List<ScannedPlugin>();
   string[] roots = {
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "VST3"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Common", "VST3"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "VSTPlugins"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steinberg", "VSTPlugins"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Common Files", "VST2")
   };
   foreach (string root in roots) {
    if (String.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
    Walk(root, 0, seen, existing, results);
   }
   results.Sort((a, b) => String.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
   return results;
  }

  static void Walk(string dir, int depth, HashSet<string> seen, HashSet<string> existing, List<ScannedPlugin> results) {
   if (depth > 4) return;
   try {
    if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) return;
    foreach (string file in Directory.GetFiles(dir)) {
     string ext = Path.GetExtension(file);
     if (ext.Equals(".vst3", StringComparison.OrdinalIgnoreCase) || ext.Equals(".dll", StringComparison.OrdinalIgnoreCase)) {
      string norm = NormalizeSource(file);
      if (seen.Add(norm)) {
       string name = Path.GetFileNameWithoutExtension(norm);
       results.Add(new ScannedPlugin {
        Name = name,
        Format = ext.Equals(".vst3", StringComparison.OrdinalIgnoreCase) ? "VST3" : "VST2",
        SourcePath = norm,
        AlreadyImported = existing.Contains(name)
       });
      }
     }
    }
    foreach (string sub in Directory.GetDirectories(dir)) {
     if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue;
     if (sub.EndsWith(".vst3", StringComparison.OrdinalIgnoreCase)) {
      string x64 = Path.Combine(sub, "Contents", "x86_64-win");
      if (Directory.Exists(x64) && Directory.GetFiles(x64, "*.vst3").Length == 1 && seen.Add(sub)) {
       string name = Path.GetFileNameWithoutExtension(sub);
       results.Add(new ScannedPlugin { Name = name, Format = "VST3", SourcePath = sub, AlreadyImported = existing.Contains(name) });
      }
     } else {
      Walk(sub, depth + 1, seen, existing, results);
     }
    }
   } catch {}
  }
 }
}
