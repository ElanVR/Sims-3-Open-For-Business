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
  Check(Calls(prefix+"WorkbenchServoNeeds","Wet").Contains("WorkbenchServoWater.Exposure"),"shipping water detection uses physical native occupancy");
  var calls=Calls(prefix+"WorkbenchServoNeeds","Tick");Check(calls.Contains("WorkbenchServoFault.TryQueue")&&calls.Contains("WorkbenchServoRescue.Tick"),"both fault and assistance wired into live controller");
  var fault=Assembly.GetType(prefix+"WorkbenchServoFault",true);Check(fault.GetMethod("Test",new Type[0]).DeclaringType==fault,"private amok instance has real queue Test override");
  calls=Calls(prefix+"WorkbenchServoFault","ShockNearest");Check(calls.Contains("WorkbenchServoDischarge.Execute"),"shipping fault uses owned receiver");
  var receiver=Assembly.GetType(prefix+"WorkbenchServoDischarge",true);Check(receiver.GetMethod("Test",new Type[0]).DeclaringType==receiver,"receiver has real queue Test override");
  foreach(string call in Calls(prefix+"WorkbenchServoDischarge","Run"))Check(!call.Contains("Kill")&&!call.Contains("AddFire")&&!call.Contains("SimShockedBy"),"type2 original has no direct death/fire: "+call);
  calls=Calls(prefix+"WorkbenchServoRescue","Tick");Check(calls.Contains("Service.MakeServiceRequest")&&calls.Contains("ServiceSituation.FindServiceSituationInvolving"),"native request and existing technician used");
  foreach(string call in calls)Check(!call.Contains("ModifyFamilyFunds")&&!call.Contains("CreateSim"),"native billing and worker generation preserved: "+call);
  Check(Calls(prefix+"WorkbenchProducts","Stop").Contains("WorkbenchServoRescue.Stop"),"service leases cleaned on world/removal stop");
  foreach(string call in Calls(prefix+"WorkbenchSecondaryScene","Dispose"))Check(!call.Contains("Idle")&&!call.Contains("RequestState")&&!call.Contains("Sleep"),"non-yielding scene disposal: "+call);
  Check(Calls(prefix+"WorkbenchSecondaryScene","Finish").Contains("StateMachineClient.RequestState"),"yielding exit is explicit Run work");
  Check(Calls(prefix+"WorkbenchServoFault","RepairWork").Contains("WorkbenchSecondaryScene.CompleteRepair"),"repair explicitly commits its pose handoff");
  Check(!Calls(prefix+"WorkbenchServoFault","Repair").Contains("WorkbenchServoCommand.Queue"),"completed repair never schedules a second power-on");
  foreach(string call in Calls(prefix+"WorkbenchServoCommand","CompleteRepair"))Check(!call.Contains("RequestState")&&!call.Contains("Idle")&&!call.Contains("Sleep"),"completion marker never yields");
  calls=Calls(prefix+"WorkbenchServoFault","RunToFixture");Check(calls.Contains("WorkbenchServoRunOverlay.Start")&&calls.Contains("WorkbenchServoRunOverlay.Finish"),"shipping routes own overlay lifetime");Check(!calls.Contains("WorkbenchSecondaryScene.Phase"),"no full-body scene in running route");
  foreach(string method in new string[]{"Start","Finish","Dispose"})foreach(string call in Calls(prefix+"WorkbenchServoRunOverlay",method))Check(!call.Contains("Idle"),"running overlay never idles the Sim: "+call);
  foreach(string call in Calls(prefix+"WorkbenchServoRunOverlay","Dispose"))Check(!call.Contains("Sleep")&&!call.Contains("RequestState"),"running cleanup does not yield: "+call);
  Check(Calls(prefix+"WorkbenchRobotDiagnostics","ServoClips").Contains("AnimationUtil.GetActiveClips"),"shipping diagnostics read real native clip priorities");
  var state=Assembly.GetType(prefix+"WorkbenchServoState",true);Check(state.GetField("MalfunctionPending")!=null,"pending episode survives save");
  Check(Assembly.GetName().Version.ToString()=="0.35.38.0","shipping candidate version");
  Console.WriteLine(Checks+" compiled Servo water integration checks PASS; native game not executed");
 }
}
