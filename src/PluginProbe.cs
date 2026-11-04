using System;
using System.IO;
namespace VoiceStudio {
// An isolated-process compatibility check, not a security sandbox.
static class PluginProbe {
 public static void Run(string path,string report){try{using(var p=new PluginNode(path)){byte[] state=p.Save();p.Load(state);p.Start();float[] samples=new float[480];for(int b=0;b<200;b++){for(int i=0;i<480;i++)samples[i]=(float)(.12*Math.Sin(2*Math.PI*230*(b*480+i)/48000));p.Process(samples,480);foreach(float value in samples)if(float.IsNaN(value)||float.IsInfinity(value))throw new Exception("The plugin produced invalid audio.");}p.Stop();p.Load(state);p.Start();p.Process(samples,480);p.Stop();File.WriteAllText(report,"PASS\n"+p.Name+"\nLoad, state round trip, float processing and restart completed.");}}catch(Exception e){File.WriteAllText(report,"FAIL\n"+e.Message);Environment.ExitCode=1;}}
}
}
