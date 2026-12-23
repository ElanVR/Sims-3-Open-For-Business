using System;using System.Collections.Generic;using System.Text;
namespace Sims3.Gameplay.Actors{public class Sim{public static Sim ActiveActor=new Sim();}}
namespace Sims3.SimIFace{
 public delegate int CommandHandler(object[] args);
 public static class CommandSystem{public static int Registers;public static CommandHandler Callback;public static string Name,Help;public static bool RegisterCommand(string name,string help,CommandHandler handler,bool hidden){Registers++;Name=name;Help=help;Callback=handler;return true;}}
 public static class Simulator{
  public static uint Serial;public static int Created,Appended,Closed;public static bool FailCreate,FailAppend,FailClose;public static Action DuringAppend;
  public static Dictionary<uint,StringBuilder> Files=new Dictionary<uint,StringBuilder>();public static List<uint> Open=new List<uint>();public static List<char[]> Buffers=new List<char[]>();
  public static string CreateExportFile(ref uint handle,string prefix){Created++;if(FailCreate)throw new InvalidOperationException("fake native create failed");handle=++Serial;Files[handle]=new StringBuilder();Open.Add(handle);return "Z:/Moved user data/"+prefix+"Export_"+Serial.ToString("X8")+".xml";}
  public static bool AppendToScriptErrorFile(uint handle,char[] buffer){Appended++;if(FailAppend)return false;if(!Open.Contains(handle))throw new Exception("closed handle");if(buffer.Length!=8192)throw new Exception("wrong native buffer length");int end=Array.IndexOf(buffer,'\0');if(end<0||end>8191)throw new Exception("missing NUL");for(int i=0;i<end;i++)if(buffer[i]>127)throw new Exception("native ANSI received unicode");Files[handle].Append(buffer,0,end);Buffers.Add(buffer);Action action=DuringAppend;DuringAppend=null;if(action!=null)action();return true;}
  public static bool CloseScriptErrorFile(uint handle){Closed++;Open.Remove(handle);return !FailClose;}
 }
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation=1,Notices;public static double Now=123.5;public static bool Ready=true;public static string Notice;public static void Notify(Sims3.Gameplay.Actors.Sim actor,string text,bool bad){Notices++;Notice=text;}}
 internal static class OFBDebugSnapshot{public static int Resets,Captures;public static bool Throw;public static void Reset(){Resets++;}public static void Capture(bool full){Captures++;if(Throw)throw new Exception("snapshot read failed");}}
}
