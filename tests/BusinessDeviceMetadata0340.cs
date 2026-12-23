using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class BusinessDeviceMetadata0340
{
 static string Refs;static int Checks;
 static Assembly Resolve(object sender,ResolveEventArgs args){return Assembly.ReflectionOnlyLoadFrom(Path.Combine(Refs,new AssemblyName(args.Name).Name+".dll"));}
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Checks++;}
 static List<string> Calls(MethodInfo method)
 {
  Dictionary<short,OpCode> ops=new Dictionary<short,OpCode>();foreach(FieldInfo f in typeof(OpCodes).GetFields())if(f.FieldType==typeof(OpCode)){OpCode op=(OpCode)f.GetValue(null);ops[op.Value]=op;}
  byte[] il=method.GetMethodBody().GetILAsByteArray();List<string> result=new List<string>();int p=0;
  while(p<il.Length){short value=il[p++];if(value==254)value=(short)(0xfe00|il[p++]);OpCode op=ops[value];int n=0;
   switch(op.OperandType){case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:n=1;break;case OperandType.InlineVar:n=2;break;case OperandType.InlineI8:case OperandType.InlineR:n=8;break;case OperandType.InlineSwitch:n=4+4*BitConverter.ToInt32(il,p);break;default:n=4;break;}
   if(op.OperandType==OperandType.InlineMethod){MethodBase call=method.Module.ResolveMethod(BitConverter.ToInt32(il,p));result.Add(call.DeclaringType.FullName+"."+call.Name);}p+=n;
  }return result;
 }
 static void Main(string[] args)
 {
  Refs=args[1];AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=Resolve;Assembly mod=Assembly.ReflectionOnlyLoadFrom(args[0]);Check(mod.GetName().Version.ToString()=="0.34.0.0","candidate assembly version");
  Type phone=mod.GetType("Elanvr.OpenForBusiness.BusinessTelephoneAction",true),computer=mod.GetType("Elanvr.OpenForBusiness.BusinessComputerAction",true);
  Check(phone.BaseType.FullName=="Sims3.Gameplay.Objects.Electronics.Phone+Call"&&phone.BaseType.Assembly!=mod,"telephone inherits actual native call controller");
  Check(phone.GetMethod("Run",BindingFlags.Instance|BindingFlags.NonPublic).DeclaringType==phone.BaseType,"native phone Run retains handset/mobile/fixed/smartphone lifecycle");
  Check(computer.BaseType.FullName=="Sims3.Gameplay.Objects.Electronics.Computer+ComputerInteraction"&&computer.BaseType.Assembly!=mod,"computer uses actual native posture interaction");
  List<string> calls=Calls(computer.GetMethod("Run",BindingFlags.Instance|BindingFlags.NonPublic));foreach(string call in new[]{"Sims3.Gameplay.Objects.Electronics.Computer.StartComputing","Sims3.Gameplay.Objects.Electronics.Computer.StartVideo","Sims3.Gameplay.Objects.Electronics.Computer.StopComputing","Elanvr.OpenForBusiness.BusinessDeviceAction.Execute"})Check(calls.Contains(call),"compiled computer path calls "+call);
  calls=Calls(phone.GetMethod("OnCallFinished",BindingFlags.Instance|BindingFlags.NonPublic));Check(calls.FindAll(delegate(string c){return c=="Elanvr.OpenForBusiness.BusinessDeviceAction.Execute";}).Count==1,"phone commits one administrative action");
  foreach(string name in new[]{"BusinessSocial","ClothingSuggestionSocial","BusinessPerkLesson","BusinessInfluence","EmployeeOrder","EmployeeResign"})Check(mod.GetType("Elanvr.OpenForBusiness."+name,true).BaseType==mod.GetType("Elanvr.OpenForBusiness.OriginalBusinessSocial",true),"original scene connected to "+name);
  Console.WriteLine(Checks+" compiled native device/scene contracts passed; reflection only, no native engine execution");
 }
}
