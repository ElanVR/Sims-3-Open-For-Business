// Historical parser retained for old regression fixtures; absent from the game DLL.
#if !GAME
using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 // Native callers may pass individual arguments or a single tail string.
 public sealed class CheckoutDiagnosticCommand
 {
  public string Name="status";public int Count=3;public bool Valid=true;
  public static CheckoutDiagnosticCommand Parse(object[] args)
  {return Parse(args,"ofbtest");}
  public static CheckoutDiagnosticCommand Parse(object[] args,string commandName)
  {
   List<string> words=new List<string>();
   if(args!=null)foreach(object arg in args)if(arg!=null)words.AddRange(Convert.ToString(arg).Split(new char[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries));
   if(words.Count>0&&words[0].Equals(commandName,StringComparison.OrdinalIgnoreCase))words.RemoveAt(0);
   CheckoutDiagnosticCommand command=new CheckoutDiagnosticCommand();
   if(words.Count==0)return command;
   command.Name=words[0].ToLowerInvariant();
   if(command.Name=="start"){
    if(words.Count>2||words.Count==2&&(!int.TryParse(words[1],out command.Count)||command.Count<1||command.Count>10))command.Valid=false;
   }else if(words.Count!=1||!(command.Name=="status"||command.Name=="dump"||command.Name=="stop"||command.Name=="help"))command.Valid=false;
   return command;
  }
 }
}

#endif
