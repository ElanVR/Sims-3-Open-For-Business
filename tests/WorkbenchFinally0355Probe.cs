using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;
class FinallyProbe{
 static void Main(string[] a){
  AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=delegate(object sender,ResolveEventArgs e){string p=Path.Combine(a[1],new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.ReflectionOnlyLoadFrom(p):Assembly.ReflectionOnlyLoad(e.Name);};
  var assembly=Assembly.ReflectionOnlyLoadFrom(a[0]);var type=assembly.GetType("Elanvr.OpenForBusiness.WorkbenchInteraction",true);var method=type.GetMethod("Run",BindingFlags.Instance|BindingFlags.NonPublic);var body=method.GetMethodBody();byte[] il=body.GetILAsByteArray();
  var ops=new Dictionary<short,OpCode>();foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static))if(f.FieldType==typeof(OpCode)){var op=(OpCode)f.GetValue(null);ops[op.Value]=op;}
  int count=0;
  for(int i=0;i<il.Length;){int start=i;short n=il[i++];if(n==254)n=(short)(0xfe00|il[i++]);OpCode op=ops[n];int len=0;switch(op.OperandType){
   case OperandType.InlineNone:break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:len=1;break;
   case OperandType.InlineVar:len=2;break;case OperandType.InlineI8:case OperandType.InlineR:len=8;break;case OperandType.InlineSwitch:len=4+4*BitConverter.ToInt32(il,i);break;default:len=4;break;}
   if(op.OperandType==OperandType.InlineMethod){var call=method.Module.ResolveMethod(BitConverter.ToInt32(il,i));foreach(var h in body.ExceptionHandlingClauses)if(h.Flags==ExceptionHandlingClauseOptions.Finally&&start>=h.HandlerOffset&&start<h.HandlerOffset+h.HandlerLength){count++;if(call.Name=="Stop"&&call.DeclaringType.Name=="WorkbenchAnimation")throw new Exception("FAIL: yielding Stop inside production finally");}}
   i+=len;
  }
  Console.WriteLine(count+" production finally calls checked; no yielding scene Stop");
 }
}
