using System;
using System.IO;
namespace VoiceStudio {
 static class AppPaths {
  public static string Data { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data"); } }
  public static string Session { get { return Path.Combine(Data, "Last session.json"); } }
  public static string Plugins { get { return Path.Combine(Data, "Plugins"); } }
  public static string Profiles { get { return Path.Combine(Data, "Profiles"); } }
  public static void EnsureData() {
   Directory.CreateDirectory(Data);
   Directory.CreateDirectory(Plugins);
   Directory.CreateDirectory(Profiles);
  }
 }
}
