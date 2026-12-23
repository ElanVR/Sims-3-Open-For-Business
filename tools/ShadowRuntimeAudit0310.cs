using System;using System.IO;using System.Reflection;using System.Reflection.Emit;using System.Collections.Generic;using System.Web.Script.Serialization;
// Metadata-only audit of the actual production DLL, without invoking the native engine.
class ShadowRuntimeAudit0310
{
 static string Refs;static Dictionary<short,OpCode> Codes=new Dictionary<short,OpCode>();
 static Assembly Resolve(object sender,ResolveEventArgs e){string p=Path.Combine(Refs,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.ReflectionOnlyLoadFrom(p):Assembly.ReflectionOnlyLoad(e.Name);}
 static void Main(string[] a){Refs=a[1];AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=Resolve;foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static)){if(f.FieldType==typeof(OpCode)){var c=(OpCode)f.GetValue(null);Codes[c.Value]=c;}}
  var asm=Assembly.ReflectionOnlyLoadFrom(a[0]);var result=new List<object>();int worldOn=0,worldOff=0,uiOff=0;
  foreach(var t in asm.GetTypes()){var methods=new List<MethodBase>();methods.AddRange(t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly));methods.AddRange(t.GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance));
   foreach(var method in methods){var body=method.GetMethodBody();if(body==null)continue;byte[] il=body.GetILAsByteArray();OpCode previous=default(OpCode);for(int p=0;p<il.Length;){int at=p;short code=il[p++];if(code==0xfe)code=unchecked((short)(0xfe00|il[p++]));OpCode op=Codes[code];int size;
    switch(op.OperandType){case OperandType.InlineNone:size=0;break;case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:size=1;break;case OperandType.InlineVar:size=2;break;case OperandType.InlineI8:case OperandType.InlineR:size=8;break;case OperandType.InlineSwitch:size=4+4*BitConverter.ToInt32(il,p);break;default:size=4;break;}
    if(op==OpCodes.Call||op==OpCodes.Callvirt){MethodBase target=null;try{target=method.Module.ResolveMethod(BitConverter.ToInt32(il,p));}catch{}if(target!=null&&target.Name=="EnableDropShadow"&&target.DeclaringType.FullName=="Sims3.SimIFace.Objects"){
     bool isUI=t.FullName.Contains("ClothingSimPreview")||t.FullName.EndsWith(".PurchaseInterestGlyph");bool enabled=previous==OpCodes.Ldc_I4_1;if(previous!=OpCodes.Ldc_I4_0&&!enabled)throw new Exception("Nonconstant native shadow state: "+method);
     if(isUI){if(enabled)throw new Exception("UI proxy casts shadows");uiOff++;}else if(enabled)worldOn++;else worldOff++;
     result.Add(new{type=t.FullName,method=method.Name,offset=at,enabled=enabled,ui_only=isUI});
    }}p+=size;previous=op;
   }}
  }
  Console.WriteLine(new JavaScriptSerializer().Serialize(new{assembly=a[0],world_enabled=worldOn,world_disabled=worldOff,ui_disabled=uiOff,calls=result,native_game_executed=false}));
  if(a.Length<3||a[2]!="baseline"){if(worldOff!=0||worldOn<25||uiOff!=2)Environment.Exit(1);}
 }
}
