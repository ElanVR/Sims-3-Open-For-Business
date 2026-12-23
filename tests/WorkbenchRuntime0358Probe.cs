using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class RuntimeProbe{
 static Dictionary<short,OpCode> Ops=new Dictionary<short,OpCode>();static Assembly Assembly;static int Checks;
 static void Check(bool b,string n){Checks++;if(!b)throw new Exception(n);}
 static List<string> Calls(string name,string method){
  var t=Assembly.GetType(name,true);var m=t.GetMethod(method,BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);var b=m.GetMethodBody();var il=b.GetILAsByteArray();var calls=new List<string>();
  for(int i=0;i<il.Length;){int start=i;short n=il[i++];if(n==254)n=(short)(0xfe00|il[i++]);var op=Ops[n];int len=0;
   switch(op.OperandType){case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:len=1;break;case OperandType.InlineVar:len=2;break;case OperandType.InlineI8:case OperandType.InlineR:len=8;break;case OperandType.InlineSwitch:len=4+4*BitConverter.ToInt32(il,i);break;default:len=4;break;}
   if(op.OperandType==OperandType.InlineMethod){var c=m.Module.ResolveMethod(BitConverter.ToInt32(il,i));string call=c.DeclaringType.Name+"."+c.Name;calls.Add(call);
    foreach(var h in b.ExceptionHandlingClauses)if(h.Flags==ExceptionHandlingClauseOptions.Finally&&start>=h.HandlerOffset&&start<h.HandlerOffset+h.HandlerLength)Check(call!="BusinessAnimationHandoff.Exit"&&call!="WorkbenchOriginalToyScene.Finish","Yield in finally: "+call);
   }i+=len;
  }return calls;
 }
 static void Main(string[] a){
  AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=delegate(object o,ResolveEventArgs e){string p=Path.Combine(a[1],new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?System.Reflection.Assembly.ReflectionOnlyLoadFrom(p):System.Reflection.Assembly.ReflectionOnlyLoad(e.Name);};
  Assembly=System.Reflection.Assembly.ReflectionOnlyLoadFrom(a[0]);foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static))if(f.FieldType==typeof(OpCode)){var op=(OpCode)f.GetValue(null);Ops[op.Value]=op;}
  string prefix="Elanvr.OpenForBusiness.";var dispose=Calls(prefix+"WorkbenchOriginalToyScene","Dispose");Check(!dispose.Contains("BusinessAnimationHandoff.Exit"),"Dispose must never yield");Check(Calls(prefix+"WorkbenchPlay","Run").Contains("WorkbenchOriginalToyScene.Finish"),"Finish must run before finally");
  var routing=Assembly.GetType(prefix+"WorkbenchRobotRouting",true);var body=Assembly.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody",true);
  Check(routing.GetConstructor(new Type[]{body})!=null,"Native AddComponent prepended owner binds constructor");Check(routing.GetConstructor(new Type[]{body,body})==null,"Previous duplicate-owner constructor rejected");
  Check(Calls(prefix+"WorkbenchServoCreation","Create").Exists(delegate(string call){return call.EndsWith(".SetForward");}),"Activation preserves shell forward");
  Check(Calls("Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody","OnStartup").Exists(delegate(string s){return s.StartsWith("GameObject.AddComponent");}),"Robot installs routing component");
  Console.WriteLine(Checks+" compiled runtime/constructor boundary checks PASS; native simulation not executed");
 }
}
