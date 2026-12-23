// Run the installed game's managed serializer offline, without starting TS3.
using System;using System.IO;using System.Reflection;
class NativeCompositorOracle0251 {
 static string refs;
 static void Main(string[] a){refs=a[0];AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>Assembly.LoadFrom(Path.Combine(refs,new AssemblyName(e.Name).Name+".dll"));Run(a);}
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(string[] a){foreach(string line in File.ReadAllLines(a[1])){var row=line.Split('\t');var c=new Sims3.Metadata.TextureCompositor();var step=new Sims3.Metadata.TextureStepDrawImage();step.StepKind=Sims3.Metadata.TextureCompositor.StepKinds.DrawImage;step.ImageSettings=row[1];step.EnableBlending=false;step.EnableFiltering=true;step.ColorOutput=Sims3.Metadata.DrawableTextureStep.ColorWrite.All;c.AddStep(step);File.WriteAllBytes(row[0],c.ExportData(null,null,null));}Console.WriteLine("Compositors serialized by the installed game's managed exporter");}
}
