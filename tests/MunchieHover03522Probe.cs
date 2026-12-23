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
  string prefix="Elanvr.OpenForBusiness.";
  var calls=Calls(prefix+"WorkbenchRobots","Initialize");Check(calls.Contains("WorkbenchRobotVisuals.Recover")&&calls.Contains("WorkbenchRobotSpatial.Refresh"),"native initialization recovers original presentation and spatial cache");
  var lease=Assembly.GetType(prefix+"WorkbenchRobots+Lease",true);Check(lease.GetField("Presentation")==null&&lease.GetField("Actor")==null,"no experimental scene actor or invisible proxy lease");
  Check(Assembly.GetType(prefix+"WorkbenchRobotVisuals",true).GetMethod("Create",BindingFlags.Static|BindingFlags.NonPublic)==null,"retired helper never creates a visual");
  calls=Calls(prefix+"WorkbenchRobotVisuals","Recover");Check(calls.Contains("AnimationUtil.SetRig")&&calls.Contains("ISlots.GetChildren")&&calls.Contains("GameObject.ResetParentVisibilityFlags"),"original rig, retired child cleanup and visibility restoration compiled");
  foreach(string call in calls)Check(!call.Contains("CreateObject")&&!call.Contains("SetPosition")&&!call.Contains("AttachToBone"),"recovery must not recreate rejected presentation: "+call);
  calls=Calls(prefix+"WorkbenchRobotSpatial","Refresh");foreach(string call in new[]{"World.GetLotLocation","GameObject.get_InternalLotCurrent","Lot.AddObjectToLot","GameObject.InternalOnSetRoomAndLevel"})Check(calls.Contains(call),"physical point/cache native contract: "+call);
  foreach(string call in calls)Check(!call.Contains("SetPosition")&&!call.Contains("SetForward"),"cache repair cannot move robot: "+call);
  calls=Calls(prefix+"WorkbenchRobotSpatial","Move");foreach(string call in new[]{"GameObject.DoPreLeavingValidSpatialConfiguration","GameObject.UnParent","GameObject.SetPosition","GameObject.DoPostReachingValidSpatialConfiguration","WorkbenchRobotSpatial.Refresh"})Check(calls.Contains(call),"balanced finite reframe: "+call);
  foreach(string method in new[]{"To","ToDock","ToPoint"})Check(Calls(prefix+"WorkbenchRobotRouting",method).Contains("WorkbenchRobotSpatial.Refresh"),"route context repaired: "+method);
  Check(Calls(prefix+"WorkbenchRobots","Step").Contains("WorkbenchRobotSpatial.Move"),"finite phase uses spatial transaction");
  Check(Calls(prefix+"WorkbenchProducts","Start").Contains("WorkbenchRobotSpatial.Start")&&Calls(prefix+"WorkbenchProducts","Stop").Contains("WorkbenchRobotSpatial.Stop"),"mode lifecycle installed and removed with products");
  Check(Calls(prefix+"WorkbenchRobotWorker","Pulse").Contains("WorkbenchRobotSpatial.Prepare"),"scheduler prepares missing off bodies before powered/work gates");
  Check(Calls(prefix+"WorkbenchRobotSpatial","Mode").Contains("Bootstrap.Defer"),"UI mode callback defers simulation work");
  calls=Calls(prefix+"WorkbenchRobots","Initialize");Check(calls.Contains("WorkbenchMunchieHover.Apply"),"lift profile selected before original single actor graph");
  calls=Calls(prefix+"WorkbenchRobots","Dispose");Check(calls.Contains("WorkbenchMunchieHover.Restore")&&calls.IndexOf("StateMachineClient.Dispose")<calls.IndexOf("WorkbenchMunchieHover.Restore"),"restore original rig after driver disposal");
  foreach(string method in new[]{"Apply","Restore","Diagnostic"})foreach(string call in Calls(prefix+"WorkbenchMunchieHover",method))Check(!call.Contains("CreateObject")&&!call.Contains("SetPosition")&&!call.Contains("AttachToBone")&&!call.Contains("RequestState"),"single object only, no manual movement/extra animation requests: "+call);
  calls=Calls(prefix+"WorkbenchMunchieHover","Diagnostic");Check(calls.Contains("AnimationUtil.GetActiveClips")&&calls.Contains("IDisposable.Dispose"),"native clip information acquired and disposed");
  Check(Calls(prefix+"WorkbenchRobotRouting","TraceRoute").Contains("WorkbenchMunchieHover.Diagnostic"),"route diagnostics include visible height and active clips");
  Console.WriteLine(Checks+" compiled single-object Munchie checks PASS; native simulation not executed");
 }
}
