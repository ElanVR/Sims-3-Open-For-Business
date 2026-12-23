using System;using System.IO;using System.Reflection;using System.Collections.Generic;using System.Web.Script.Serialization;using ObjKeyResource;
class WorkbenchBindingCheck0350
{
 static void Main(string[] args)
 {
  string references=Path.GetFullPath(args[0]);AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=delegate(object sender,ResolveEventArgs e){string path=Path.Combine(references,new AssemblyName(e.Name).Name+".dll");return File.Exists(path)?Assembly.ReflectionOnlyLoadFrom(path):Assembly.ReflectionOnlyLoad(e.Name);};Assembly assembly=Assembly.ReflectionOnlyLoadFrom(Path.GetFullPath(args[1]));var rows=new List<object>();bool missing=false;
  for(int n=2;n<args.Length;n++){var resource=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(args[n])));string name=null;foreach(var data in resource.ComponentData)if(String.Equals(data.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))name=((ObjKeyResource.ObjKeyResource.CDTString)data).Data;bool found=name!=null&&assembly.GetType(name,false)!=null;missing|=!found;rows.Add(new{file=args[n],script=name,found=found});}
  Console.WriteLine(new JavaScriptSerializer().Serialize(rows));Environment.ExitCode=missing?1:0;
 }
}
