using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class RuntimeProbe{
 static Dictionary<short,OpCode> Ops=new Dictionary<short,OpCode>();static Assembly Assembly;static int Checks;
 static void Check(bool b,string n){Checks++;if(!b)throw new Exception(n);}
 static List<string> Calls(string name,string method){
  var t=Assembly.GetType(name,true);MethodInfo m=null;foreach(var candidate in t.GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public))if(candidate.Name==method&&(m==null||candidate.GetParameters().Length>m.GetParameters().Length))m=candidate;var b=m.GetMethodBody();var il=b.GetILAsByteArray();var calls=new List<string>();
  for(int i=0;i<il.Length;){int start=i;short n=il[i++];if(n==254)n=(short)(0xfe00|il[i++]);var op=Ops[n];int len=0;
   switch(op.OperandType){case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:len=1;break;case OperandType.InlineVar:len=2;break;case OperandType.InlineI8:case OperandType.InlineR:len=8;break;case OperandType.InlineSwitch:len=4+4*BitConverter.ToInt32(il,i);break;default:len=4;break;}
   if(op.OperandType==OperandType.InlineMethod){var c=m.Module.ResolveMethod(BitConverter.ToInt32(il,i));string call=c.DeclaringType.Name+"."+c.Name;calls.Add(call);
    
   }i+=len;
  }return calls;
 }
 static void Main(string[] a){
  AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=delegate(object o,ResolveEventArgs e){string p=Path.Combine(a[1],new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?System.Reflection.Assembly.ReflectionOnlyLoadFrom(p):System.Reflection.Assembly.ReflectionOnlyLoad(e.Name);};
  Assembly=System.Reflection.Assembly.ReflectionOnlyLoadFrom(a[0]);foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static))if(f.FieldType==typeof(OpCode)){var op=(OpCode)f.GetValue(null);Ops[op.Value]=op;}
  string prefix="Elanvr.OpenForBusiness.";
  foreach(string[] pair in new[]{new[]{"WorkbenchRobotWorker","TraceRun"},new[]{"WorkbenchRobots","EnsureBody"},new[]{"WorkbenchRobots","Step"},new[]{"WorkbenchRobotCommand","Run"},new[]{"WorkbenchRobotRouting","TraceRoute"},new[]{"WorkbenchRobotRepair","Run"},new[]{"WorkbenchMunchieDelivery","Deliver"},new[]{"WorkbenchSentry","Intervene"}}){
   Check(Calls(prefix+pair[0],pair[1]).Contains("WorkbenchRobotDiagnostics.Event"),"Compiled diagnostic missing: "+pair[0]+"."+pair[1]);
  }
  Check(Calls(prefix+"OFBDebugSnapshot","Capture").Contains("WorkbenchRobotDiagnostics.Snapshot"),"Existing debug checkpoint captures robots");
  Check(Calls(prefix+"OFBDebugSnapshot","Reset").Contains("WorkbenchRobotDiagnostics.Reset"),"Off clears diagnostic cache");
  Check(Calls(prefix+"WorkbenchRobotRouting","ToDock").Contains("WorkbenchRobotRouting.TraceRoute"),"Native home plan result instrumented");
  var calls=Calls(prefix+"WorkbenchRobotDiagnostics","Event");
  foreach(string call in calls)Check(!call.Contains("RequestState")&&!call.Contains("PlanTo")&&!call.Contains("CreateObject")&&!call.Contains("GetInt")&&!call.Contains("SetPosition"),"Observer invokes gameplay: "+call);
  var router=Assembly.GetType(prefix+"WorkbenchRobotRouting",true);
  Check((uint)router.GetField("RouteFlags",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue()==4384u,"Route classification must include native age/gender/species");
  Check(Calls(prefix+"WorkbenchRobotRouting","WalkSpec").Contains("RouteAnimationSpec..ctor"),"Native locomotion spec constructed");
  Check(Calls(prefix+"WorkbenchInteraction","RunWork").Contains("WorkbenchAccess.Route"),"Collection access connected to real workbench action");
  Check(Calls(prefix+"WorkbenchAccess","Route").Contains("Sim.RouteToObjectRadialRange"),"Collect uses native reachable approach");
  Check(Calls(prefix+"WorkbenchAccess","Route").Contains("Sim.RouteToSlotAndCheckInUse"),"Manufacturing keeps exact native work slot");
  var body=Assembly.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody",true);var kind=body.GetMethod("GetScriptExecuteType");
  Check(kind.DeclaringType==body&&kind.IsVirtual,"Body overrides static object's execution mode");
  int expected=Convert.ToInt32(kind.ReturnType.GetField("Threaded").GetRawConstantValue());var code=kind.GetMethodBody().GetILAsByteArray();bool threaded=false;foreach(byte v in code)if(v>=0x16&&v<=0x1e&&v-0x16==expected)threaded=true;Check(threaded,"Native Threaded enum selected in compiled body");
  Check(Calls(body.FullName,"Simulate").Contains("WorkbenchRobotWorker.BodyTick"),"Native body task pumps work");
  Check(!Calls(prefix+"WorkbenchRobotWorker","Prepare").Contains("WorkbenchRobotWorker.Execute"),"Helper cannot execute body work");
  Check(Calls(prefix+"WorkbenchRobotWorker","BodyTick").Contains("WorkbenchRobotWorker.Execute"),"Body task owns production execution");
  Check(Calls(prefix+"WorkbenchRobotWorker","BodyTick").Contains("Simulator.get_CurrentTask"),"Dispatch checks native current task");
  Check(Calls(prefix+"WorkbenchRobots","EnsureBody").Contains("WorkbenchRobots.Initialize"),"Scene initializer separated from factory");
  Console.WriteLine(Checks+" compiled robot diagnostic boundary checks PASS; native simulation not executed");
 }
}
