using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class NativeAnimationCalls{
 static string dir;static Assembly Resolve(object sender,ResolveEventArgs args){string p=Path.Combine(dir,new AssemblyName(args.Name).Name+".dll");return File.Exists(p)?Assembly.ReflectionOnlyLoadFrom(p):Assembly.ReflectionOnlyLoad(args.Name);}
 static void Main(string[] args){dir=Path.GetFullPath(args[0]);AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=Resolve;Dictionary<ushort,OpCode> codes=new Dictionary<ushort,OpCode>();foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Static|BindingFlags.Public)){OpCode op=(OpCode)f.GetValue(null);codes[(ushort)op.Value]=op;}
 foreach(string file in new[]{"Sims3GameplaySystems.dll","Sims3GameplayObjects.dll","Sims3StoreObjects.dll"}){
  Assembly a=Assembly.ReflectionOnlyLoadFrom(Path.Combine(dir,file));Dictionary<int,string> methods=new Dictionary<int,string>();
  foreach(Type t in a.GetTypes()){var all=new List<MethodBase>(t.GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly));all.AddRange(t.GetConstructors(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic));foreach(var m in all){
   MethodBody body;try{body=m.GetMethodBody();}catch{continue;}if(body==null)continue;byte[] il=body.GetILAsByteArray();int p=0;
   while(p<il.Length){ushort value=il[p++];if(value==0xfe)value=(ushort)(0xfe00|il[p++]);OpCode op;if(!codes.TryGetValue(value,out op))break;int size=0;
    switch(op.OperandType){case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:size=1;break;case OperandType.InlineVar:size=2;break;case OperandType.InlineI8:case OperandType.InlineR:size=8;break;case OperandType.InlineSwitch:size=4+4*BitConverter.ToInt32(il,p);break;default:size=4;break;}
    if(op.OperandType==OperandType.InlineMethod){int token=BitConverter.ToInt32(il,p);string name;if(!methods.TryGetValue(token,out name)){try{name=a.ManifestModule.ResolveMethod(token).Name;}catch{name="?";}methods[token]=name;}if(name=="SetBoneTimeRotation"||name=="CreateTimeController")Console.WriteLine(file+" "+t.FullName+"::"+m.Name+" -> "+name+" @"+(p-1));}
    p+=size;
   }
  }}
 }
 }
}
