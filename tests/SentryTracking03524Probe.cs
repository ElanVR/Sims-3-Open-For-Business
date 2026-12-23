using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class RuntimeProbe{
 static Dictionary<short,OpCode> Ops=new Dictionary<short,OpCode>();static Assembly Assembly;static int Checks;
 static void Check(bool b,string n){Checks++;if(!b)throw new Exception(n);}
 static List<string> Calls(string name,string method){
  var t=Assembly.GetType(name,true);MethodInfo m=null;foreach(var candidate in t.GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public))if(candidate.Name==method&&(m==null||candidate.GetParameters().Length>m.GetParameters().Length))m=candidate;var b=m.GetMethodBody();var il=b.GetILAsByteArray();var calls=new List<string>();
  for(int i=0;i<il.Length;){int start=i;short n=il[i++];if(n==254)n=(short)(0xfe00|il[i++]);var op=Ops[n];int len=0;
   switch(op.OperandType){case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:len=1;break;case OperandType.InlineVar:len=2;break;case OperandType.InlineI8:case OperandType.InlineR:len=8;break;case OperandType.InlineSwitch:len=4+4*BitConverter.ToInt32(il,i);break;default:len=4;break;}
   if(op.Name=="isinst")calls.Add("type:"+m.Module.ResolveType(BitConverter.ToInt32(il,i)).FullName);
   if(op.OperandType==OperandType.InlineMethod){var c=m.Module.ResolveMethod(BitConverter.ToInt32(il,i));string call=c.DeclaringType.Name+"."+c.Name;calls.Add(call);
    
   }i+=len;
  }return calls;
 }
 static void Main(string[] a){
  AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=delegate(object o,ResolveEventArgs e){string p=Path.Combine(a[1],new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?System.Reflection.Assembly.ReflectionOnlyLoadFrom(p):System.Reflection.Assembly.ReflectionOnlyLoad(e.Name);};
  Assembly=System.Reflection.Assembly.ReflectionOnlyLoadFrom(a[0]);foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static))if(f.FieldType==typeof(OpCode)){var op=(OpCode)f.GetValue(null);Ops[op.Value]=op;}
  string prefix="Elanvr.OpenForBusiness.";var calls=Calls(prefix+"WorkbenchSentry","Intervene");Check(calls.Contains("WorkbenchSentryShock.Execute"),"real GAME branch invokes queued discharge");Check(!calls.Contains("Sim.PlayReaction"),"surprise reaction removed from real intervention");
  calls=Calls(prefix+"WorkbenchSentryShock","Execute");foreach(string call in new[]{"InteractionQueue.AddNext","InteractionQueue.CancelInteraction","Simulator.Sleep"})Check(calls.Contains(call),"victim queue lifecycle: "+call);
  calls=Calls(prefix+"WorkbenchSentryShock","Run");foreach(string call in new[]{"WorkbenchRobots.StunPhase","WorkbenchRobots.EndStun","BusinessAnimationHandoff.Idle","BuffManager.AddElement"})Check(calls.Contains(call),"original scene runtime: "+call);
  foreach(string method in new[]{"Execute","Run","AddEffect","StopEffects"})foreach(string call in Calls(prefix+"WorkbenchSentryShock",method))Check(!call.Contains(".Kill")&&!call.Contains("SimShockedBy")&&!call.Contains("CreateObject")&&!call.Contains("CancelAllInteractions")&&!call.Contains("SetRig")&&!call.Contains("SetPosition"),"no death/fire/extra objects or flight modifications: "+call);
  calls=Calls(prefix+"WorkbenchRobots","StunPhase");Check(calls.Contains("StateMachineClient.RequestState")&&calls.Contains("StateMachineClient.SetActor"),"existing driver binds both original roles");Check(!calls.Contains("StateMachineClient.Acquire"),"no competing robot animation driver");
  Check(Calls(prefix+"WorkbenchRobots","EndStun").Contains("StateMachineClient.RemoveActor"),"victim detached on completion/cancel");
  var type=Assembly.GetType(prefix+"WorkbenchSentryHover",true);Check((ulong)type.GetField("Rig",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue()==1584779380403907447UL,"confirmed flight rig preserved");Check((string)type.GetField("Graph",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue()=="ElanvrOFB03523Sentry","private graph with unchanged flight and new stun phases selected");
  calls=Calls(prefix+"WorkbenchSentry","Intervene");Check(calls.Contains("WorkbenchSentry.Approach"),"real intervention uses moving-target pursuit");
  calls=Calls(prefix+"WorkbenchSentry","Approach");Check(calls.Contains("WorkbenchRobotRouting.To")&&calls.Contains("WorkbenchSentry.Relevant")&&calls.Contains("Simulator.Sleep"),"native leg, threat checks and cooperative yield in compiled pursuit");
  foreach(string call in calls)Check(!call.Contains("ToDock")&&!call.Contains("Reframe")&&!call.Contains("CreateObject")&&!call.Contains("SetPosition")&&!call.Contains("SetRig"),"pursuit never docks, teleports or changes flight: "+call);
  Console.WriteLine(Checks+" compiled Sentry tracking/shock integration checks PASS; native playback not executed");
 }
}
