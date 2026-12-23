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
  Check(Calls(prefix+"WorkbenchMunchieDelivery","WantsDelivery").Contains("WorkbenchMunchieTrip.Available"),"open restaurant gate wired into ordinary orders");
  var calls=Calls(prefix+"WorkbenchMunchieDelivery","Deliver");Check(calls.Contains("WorkbenchMunchieTrip.Visit"),"real GAME delivery uses owned restaurant trip");Check(calls.Contains("WorkbenchMunchieDelivery.Place")&&calls.Contains("Household.ModifyFamilyFunds")&&calls.IndexOf("WorkbenchMunchieDelivery.Place")<calls.IndexOf("Household.ModifyFamilyFunds"),"debit follows placement in real assembly");
  Check(Calls(prefix+"WorkbenchRobotSpatial","Refresh").Contains("WorkbenchMunchieTrip.TryExpected"),"foreign-lot access limited by owned trip");
  Check(Calls(prefix+"WorkbenchRobotSpatial","Prepare").Contains("WorkbenchMunchieTrip.Recover"),"scheduler recovers cancelled/reloaded trip");
  Check(Calls(prefix+"WorkbenchRobotWorker","BodyTick").Contains("WorkbenchMunchieTrip.Recover"),"body task recovers before acquiring scene");
  calls=Calls(prefix+"WorkbenchRobots","Initialize");Check(calls.IndexOf("WorkbenchMunchieTrip.Recover")<calls.IndexOf("WorkbenchMunchieHover.Apply"),"reload restoration precedes private flight profile");
  Check(Calls(prefix+"WorkbenchProducts","Stop").Contains("WorkbenchMunchieTrip.Stop"),"world cleanup revokes trip leases");
  var dock=Assembly.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotDock",true);foreach(string f in new[]{"FoodTripAway","FoodReturnPosition","FoodReturnForward"})Check(dock.GetField(f)!=null,"saved recovery marker: "+f);
  calls=Calls(prefix+"WorkbenchMunchieTrip","Run");Check(calls.Contains("WorkbenchRobotRouting.ToPoint")&&calls.Contains("WorkbenchMunchieTrip.Relocate")&&calls.Contains("WorkbenchMunchieTrip.Fade"),"trip invokes native local routes and finite fades/relocations");
  foreach(string call in calls)Check(!call.Contains("ModifyFamilyFunds")&&!call.Contains("SetRig")&&!call.Contains("CreateObject"),"trip itself never charges, replaces rigs or creates another robot: "+call);
  Check(Calls(prefix+"WorkbenchMunchieTrip","Recover").Contains("WorkbenchMunchieTrip.ClearCarry"),"persisted carry props cleaned during recovery");
  calls=Calls(prefix+"WorkbenchMunchieTrip","Relocate");Check(calls.Contains("WorkbenchRobotSpatial.Move"),"finite relocation uses spatial transaction");
  var type=Assembly.GetType(prefix+"WorkbenchMunchieHover",true);Check((ulong)type.GetField("Rig",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue()==4639460664396580014UL,"confirmed Munchie flight rig retained");
  type=Assembly.GetType(prefix+"WorkbenchMunchieRules",true);Check((int)type.GetField("DeliveryPrice",BindingFlags.Static|BindingFlags.Public).GetRawConstantValue()==40,"fixed 40 price retained");
  Console.WriteLine(Checks+" compiled Munchie trip integration checks PASS; native game not executed");
 }
}
