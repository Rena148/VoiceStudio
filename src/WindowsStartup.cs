using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace VoiceStudio {
static class WindowsStartup {
 static string Shortcut {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"VoiceStudio.lnk");}}
 static object Call(object obj,string name,BindingFlags flags,params object[] args){return obj.GetType().InvokeMember(name,flags,null,obj,args);}
 public static bool Enabled {get{
  if(!File.Exists(Shortcut))return false;
  object shell=null,link=null;
  try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=Call(shell,"CreateShortcut",BindingFlags.InvokeMethod,Shortcut);
   return String.Equals((string)Call(link,"TargetPath",BindingFlags.GetProperty),Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
  }finally{if(link!=null)Marshal.FinalReleaseComObject(link);if(shell!=null)Marshal.FinalReleaseComObject(shell);}
 }}
 public static void Set(bool enabled){
  if(!enabled){if(Enabled)File.Delete(Shortcut);return;}
  Directory.CreateDirectory(Path.GetDirectoryName(Shortcut));object shell=null,link=null;
  try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=Call(shell,"CreateShortcut",BindingFlags.InvokeMethod,Shortcut);
   Call(link,"TargetPath",BindingFlags.SetProperty,Application.ExecutablePath);
   Call(link,"WorkingDirectory",BindingFlags.SetProperty,AppDomain.CurrentDomain.BaseDirectory);
   Call(link,"Description",BindingFlags.SetProperty,"Voice Studio microphone effects");
   Call(link,"Save",BindingFlags.InvokeMethod);
  }finally{if(link!=null)Marshal.FinalReleaseComObject(link);if(shell!=null)Marshal.FinalReleaseComObject(shell);}
 }
}
}
