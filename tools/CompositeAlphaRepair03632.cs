// 0.36.32: alpha-test cutouts lost on recolorable objects.
//
// A recolorable object's parts share one composited DiffuseMap (TXTC,
// uniqueTextureSpace=false). TS3 caches that composite as DXT5 only when every
// material bound to it uses alpha; with one opaque Phong (AlphaMaskThreshold 0)
// in the set it stores DXT1 and every cutout of the other parts is lost.
// compositorCache evidence: CraftJackBox (4 cutout parts) -> DXT5; flower
// workbench (3 opaque + 1 cutout) and 14 other port objects -> DXT1, alpha 255.
// Object Phong/PhongAlpha passes never read AlphaMap; the cutout alpha is the
// DiffuseMap alpha only (Shaders_Win32.precomp, research_material_passes_0216).
//
// Repair: in a composite set that mixes alpha materials (PhongAlpha, or Phong
// with AlphaMaskThreshold > 0) with opaque Phong (threshold 0), the opaque
// ones get AlphaMaskThreshold = 1: texkill only drops alpha 0, which their
// atlas regions never contain (checked by verify_workbench_cutouts_03632.py).
//
// scan <dir>         list RCOL files with a mixed composite set
// repair <in> <out>  apply the rule; verify that only those thresholds changed
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;
class CompositeAlphaRepair03632{
 const uint TXTC=0x033A1435;
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(byte[] b){return new GenericRCOLResource(1,new MemoryStream(b));}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static float Threshold(MATD m){var t=m.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.AlphaMaskThreshold) as ElementFloat;return t==null?0:t.Data;}
 static bool Composited(GenericRCOLResource r,MATD m){var d=m.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.DiffuseMap) as ElementTextureRef;if(d==null)return false;var k=GenericRCOLResource.ChunkReference.GetKey(r,d.Data);return k!=null&&k.ResourceType==TXTC;}
 static bool Alpha(MATD m){return m.Shader==ShaderType.PhongAlpha||(m.Shader==ShaderType.Phong&&Threshold(m)>0);}
 static bool Opaque(MATD m){return m.Shader==ShaderType.Phong&&Threshold(m)==0;}
 static List<int> Targets(GenericRCOLResource r){
  var set=new List<int>();for(int i=0;i<r.ChunkEntries.Count;i++){var m=r.ChunkEntries[i].RCOLBlock as MATD;if(m!=null&&Composited(r,m))set.Add(i);}
  var mats=set.Select(i=>(MATD)r.ChunkEntries[i].RCOLBlock).ToList();
  if(!mats.Any(Alpha)||!mats.Any(Opaque))return new List<int>();
  return set.Where(i=>Opaque((MATD)r.ChunkEntries[i].RCOLBlock)).ToList();}
 static string Text(ShaderData d){return d.Field+"|"+d.GetType().Name+"|"+d.ToString();}
 static void Main(string[] a){
  if(a[0]=="scan"){var rows=new List<object>();foreach(var f in Directory.GetFiles(a[1],"*.bin").OrderBy(x=>x)){var rr=Read(File.ReadAllBytes(f));var t=Targets(rr);if(t.Count>0)rows.Add(new{file=Path.GetFileName(f),opaque_materials=t.Count});}Console.WriteLine(J.Serialize(rows));return;}
  if(a[0]!="repair")throw new ArgumentException("scan <dir> | repair <in> <out>");
  byte[] raw=File.ReadAllBytes(a[1]);var before=Read(raw);var r=Read(raw);var targets=Targets(r);if(targets.Count==0)throw new InvalidDataException("No mixed composite set");
  foreach(int i in targets){var data=((MATD)r.ChunkEntries[i].RCOLBlock).Mtnf.SData;int k=data.FindIndex(x=>x.Field==FieldType.AlphaMaskThreshold);var v=new ElementFloat(1,null,FieldType.AlphaMaskThreshold,1);if(k<0)data.Add(v);else data[k]=v;}
  byte[] output;using(var s=r.Stream)using(var f=new MemoryStream()){s.Position=0;s.CopyTo(f);output=f.ToArray();}
  var after=Read(output);
  if(after.ChunkEntries.Count!=before.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");
  if(after.Resources.Count!=before.Resources.Count||after.Resources.Where((k,i)=>k.ResourceType!=before.Resources[i].ResourceType||k.ResourceGroup!=before.Resources[i].ResourceGroup||k.Instance!=before.Resources[i].Instance).Any())throw new InvalidDataException("Resource table changed");
  int preserved=0;
  for(int i=0;i<after.ChunkEntries.Count;i++){var x=after.ChunkEntries[i].RCOLBlock;var y=before.ChunkEntries[i].RCOLBlock;var mx=x as MATD;var my=y as MATD;
   if(mx==null){if(!Bytes(x).SequenceEqual(Bytes(y)))throw new InvalidDataException("Non-material chunk changed "+i);preserved++;continue;}
   if(mx.Shader!=my.Shader||mx.MaterialNameHash!=my.MaterialNameHash)throw new InvalidDataException("Material identity changed "+i);
   var ox=mx.Mtnf.SData.Where(d=>d.Field!=FieldType.AlphaMaskThreshold).Select(Text).ToArray();var oy=my.Mtnf.SData.Where(d=>d.Field!=FieldType.AlphaMaskThreshold).Select(Text).ToArray();
   if(!ox.SequenceEqual(oy))throw new InvalidDataException("Material field changed "+i);
   float want=targets.Contains(i)?1:Threshold(my);if(Threshold(mx)!=want)throw new InvalidDataException("Threshold not as planned "+i);}
  if(Targets(after).Count!=0)throw new InvalidDataException("Mixed set remains");
  File.WriteAllBytes(a[2],output);
  Console.WriteLine(J.Serialize(new{file=Path.GetFileName(a[1]),opaque_materials_set_to_1=targets.Count,chunks=targets.ToArray(),non_material_chunks_preserved=preserved}));
 }
}
