using System;using System.IO;using System.Reflection;using System.Text.RegularExpressions;
class PreviewRenderApi0263
{
 static string refs;static void Main(string[] args){refs=Path.GetFullPath(args[0]);AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){string p=Path.Combine(refs,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
  Regex words=new Regex("lod|detail|lighting|lightrig|render|shader|visual|texture",RegexOptions.IgnoreCase);
  foreach(string name in new[]{"SimIFace.dll","UI.dll","Sims3GameplaySystems.dll"}){
   Assembly a=Assembly.LoadFrom(Path.Combine(refs,name));Type[] types;
   try{types=a.GetTypes();}catch(ReflectionTypeLoadException ex){types=ex.Types;}
   foreach(Type t in types){if(t==null)continue;foreach(MethodInfo m in t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly))if(words.IsMatch(m.Name))Console.WriteLine(t.FullName+" :: "+m);}
  }
 }
}
