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
  var calls=Calls(prefix+"WorkbenchRobots","Initialize");
  Check(calls.Contains("WorkbenchRobotVisuals.Create"),"split helper compiled in GAME initialization");
  Check(calls.Contains("StateMachineClient.SetActor"),"visual actor assigned to original graph");
  calls=Calls(prefix+"WorkbenchRobotVisuals","Create");
  foreach(string call in new[]{"AnimationUtil.SetRig","ISlots.AttachToBone","GlobalFunctions.CreateObjectOutOfWorld","GameObject.AddToWorld"})Check(calls.Contains(call),"native helper call: "+call);
  foreach(string method in new[]{"Create","Visibility","Release","Describe"})foreach(string call in Calls(prefix+"WorkbenchRobotVisuals",method))Check(!call.Contains("SetPosition")&&!call.Contains("SetForward")&&!call.Contains("Instantiate")&&!call.Contains("RequestState")&&!call.Contains("PlanTo"),"no manual motion/hidden Sim/second route: "+call);
  calls=Calls(prefix+"WorkbenchRobotVisuals","Visibility");Check(calls.Contains("GameObject.ResetParentVisibilityFlags"),"visual visibility reset compiled");
  calls=Calls(prefix+"WorkbenchMunchieDelivery","Deliver");Check(calls.Contains("WorkbenchRobots.AnimationActor")&&calls.Contains("ISlots.AttachToSlot"),"carried food attaches to original visual slot");
  Check(Calls(prefix+"WorkbenchRobots","Dispose").Contains("WorkbenchRobotVisuals.Release"),"scene release cleans presentation");
  calls=Calls("Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp","GetAllInteractionsForActor");Check(calls.Contains("type:Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody")&&calls.FindAll(delegate(string call){return call=="GameObject.GetAllInteractionsForActor";}).Count==2,"visible helper dispatches robot and preserves native fallback");
  Console.WriteLine(Checks+" compiled split-robot boundary checks PASS; native simulation not executed");
 }
}
