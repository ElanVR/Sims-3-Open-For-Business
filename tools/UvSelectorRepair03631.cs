// 0.36.31: workbench models unpack their short UVs with the donor's selector.
//
// ClothingMeshTool packs UVs with 1/32767 and writes UVScales=1/32767, but the
// MATD it clones from the retail donor (18D0EFEE) keeps DiffuseUVSelector and
// SpecularUVSelector at the donor's 1/32674. The object shaders unpack through
// the selector, so every texel lands 0.285% further right. On the flower
// workbench the fridge-door glass (u=3198 px of 4096) moved from its own tile
// (alpha 56, ends at 3204) into the opaque pale light tile (207,220,229): the
// door rendered as an opaque lavender sheet. Every native TS3 object MATD
// examined (research/material_audit_0213) has selector == UVScales; the 0.21.3
// catalog repair applied that rule, but the 0.35 workbench family never got it.
//
// scan <dir>          list RCOL files whose MATD selectors differ from UVScales
// repair <in> <out>   set each non-zero selector channel to its UVScales channel,
//                     in place in every MATD chunk (MTST-bound ones included);
//                     verify non-MATD chunks, the resource table and every other
//                     MATD field are unchanged, then re-read the output.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;
class UvSelectorRepair03631{
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(byte[] b){return new GenericRCOLResource(1,new MemoryStream(b));}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static bool Selector(ShaderData d){return d is ElementFloat3&&d.Field.ToString().EndsWith("UVSelector");}
 static ElementFloat3 Expected(ElementFloat3 s,ElementFloat3 sc){
  if((s.Data1!=0&&sc.Data1==0)||(s.Data2!=0&&sc.Data2==0))throw new InvalidDataException("Selected UV channel has no packed scale");
  return new ElementFloat3(1,null,s.Field,s.Data0!=0?sc.Data0:0,s.Data1!=0?sc.Data1:0,s.Data2!=0?sc.Data2:0);}
 static bool Same(ElementFloat3 a,ElementFloat3 b){return a.Data0==b.Data0&&a.Data1==b.Data1&&a.Data2==b.Data2;}
 static int Mismatches(GenericRCOLResource r){int n=0;foreach(var c in r.ChunkEntries){var m=c.RCOLBlock as MATD;if(m==null)continue;var sc=m.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.UVScales) as ElementFloat3;if(sc==null)continue;foreach(ElementFloat3 s in m.Mtnf.SData.Where(Selector))if(!Same(s,Expected(s,sc)))n++;}return n;}
 static string Text(ShaderData d){return d.Field+"|"+d.GetType().Name+"|"+d.ToString();}
 static void Main(string[] a){
  if(a[0]=="scan"){var rows=new List<object>();foreach(var f in Directory.GetFiles(a[1],"*.bin").OrderBy(x=>x)){int n=Mismatches(Read(File.ReadAllBytes(f)));if(n>0)rows.Add(new{file=Path.GetFileName(f),selectors=n});}Console.WriteLine(J.Serialize(rows));return;}
  if(a[0]!="repair")throw new ArgumentException("scan <dir> | repair <in> <out>");
  byte[] raw=File.ReadAllBytes(a[1]);var before=Read(raw);var r=Read(raw);int changed=0,materials=0;var shaders=new List<string>();
  foreach(var c in r.ChunkEntries){var m=c.RCOLBlock as MATD;if(m==null)continue;var data=m.Mtnf.SData;var sc=data.FirstOrDefault(x=>x.Field==FieldType.UVScales) as ElementFloat3;if(sc==null)continue;bool touched=false;
   for(int i=0;i<data.Count;i++){if(!Selector(data[i]))continue;var e=Expected((ElementFloat3)data[i],sc);if(Same((ElementFloat3)data[i],e))continue;data[i]=e;changed++;touched=true;}
   if(touched){materials++;shaders.Add(m.Shader.ToString());}}
  byte[] output;using(var s=r.Stream)using(var f=new MemoryStream()){s.Position=0;s.CopyTo(f);output=f.ToArray();}
  var after=Read(output);
  if(after.ChunkEntries.Count!=before.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");
  if(after.Resources.Count!=before.Resources.Count||after.Resources.Where((k,i)=>k.ResourceType!=before.Resources[i].ResourceType||k.ResourceGroup!=before.Resources[i].ResourceGroup||k.Instance!=before.Resources[i].Instance).Any())throw new InvalidDataException("Resource table changed");
  int preserved=0;
  for(int i=0;i<after.ChunkEntries.Count;i++){
   var x=after.ChunkEntries[i];var y=before.ChunkEntries[i];
   if(x.TGIBlock.ResourceType!=y.TGIBlock.ResourceType||x.TGIBlock.Instance!=y.TGIBlock.Instance)throw new InvalidDataException("Chunk key changed "+i);
   var mx=x.RCOLBlock as MATD;var my=y.RCOLBlock as MATD;
   if(mx==null){if(!Bytes(x.RCOLBlock).SequenceEqual(Bytes(y.RCOLBlock)))throw new InvalidDataException("Non-material chunk changed "+i);preserved++;continue;}
   if(mx.Shader!=my.Shader||mx.MaterialNameHash!=my.MaterialNameHash||mx.Mtnf.SData.Count!=my.Mtnf.SData.Count)throw new InvalidDataException("Material identity changed "+i);
   var sc=my.Mtnf.SData.FirstOrDefault(z=>z.Field==FieldType.UVScales) as ElementFloat3;
   for(int k=0;k<mx.Mtnf.SData.Count;k++){var dx=mx.Mtnf.SData[k];var dy=my.Mtnf.SData[k];
    if(sc!=null&&Selector(dy)){if(dx.Field!=dy.Field||!(dx is ElementFloat3)||!Same((ElementFloat3)dx,Expected((ElementFloat3)dy,sc)))throw new InvalidDataException("Selector not normalized "+i);}
    else if(Text(dx)!=Text(dy))throw new InvalidDataException("Material field changed "+i+" "+dy.Field);}
  }
  if(Mismatches(after)!=0)throw new InvalidDataException("Mismatch remains");
  File.WriteAllBytes(a[2],output);
  Console.WriteLine(J.Serialize(new{file=Path.GetFileName(a[1]),changed_selectors=changed,changed_materials=materials,shaders=shaders.Distinct().ToArray(),non_material_chunks_preserved=preserved}));
 }
}
