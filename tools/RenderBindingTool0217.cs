// Native material-set bridge and draw identities; geometry remains byte-exact.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;using CatalogResource;
class RenderBindingTool0217 {
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Save(GenericRCOLResource r,string p){using(var s=r.Stream)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static uint Hash(string s){uint h=0x811c9dc5;foreach(char c in s.ToLowerInvariant())h=unchecked(h*0x1000193)^(byte)c;return h;}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static MATD Material(GenericRCOLResource r,MLOD.Mesh mesh){var b=GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);var state=b as MTST;return state==null?(MATD)b:(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,state.Index);}
 static void Set(MATD m,ShaderData d){for(int n=m.Mtnf.SData.Count-1;n>=0;n--)if(m.Mtnf.SData[n].Field==d.Field)m.Mtnf.SData.RemoveAt(n);m.Mtnf.SData.Add(d);}
 static object Info(GenericRCOLResource r){return new{chunks=r.ChunkEntries.Count,meshes=r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MLOD>().SelectMany(l=>l.Meshes).Where(m=>m.VertexCount>0).Select(m=>new{mesh=m.Name,vertices=m.VertexCount,material=Material(r,m).MaterialNameHash,shader=Material(r,m).Shader.ToString(),set=GenericRCOLResource.ChunkReference.GetBlock(r,m.MaterialIndex).Tag,states=(GenericRCOLResource.ChunkReference.GetBlock(r,m.MaterialIndex)as MTST)==null?null:((MTST)GenericRCOLResource.ChunkReference.GetBlock(r,m.MaterialIndex)).Entries.Select(e=>new{state=e.MaterialState.ToString(),material=((MATD)GenericRCOLResource.ChunkReference.GetBlock(r,e.Index)).MaterialNameHash}).ToArray()}).ToArray()};}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in(object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  var r=Read(a[1]);
  if(a[0]=="info"){Console.WriteLine(J.Serialize(Info(r)));return;}
  if(a[0]=="text"){foreach(var c in r.ChunkEntries)Console.WriteLine(c.RCOLBlock.Tag+"\n"+c.RCOLBlock.ToString());return;}
  if(a[0]=="footprint-info"){Console.WriteLine(J.Serialize(r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<FTPT>().SelectMany(f=>f.FootprintAreas).Select(p=>new{name=p.Name,flags=(uint)p.AreaTypeFlags,intersection=p.AllowIntersectionFlags.ToString(),surface=p.SurfaceTypeFlags.ToString(),attributes=p.SurfaceAttributeFlags.ToString(),polygon=p.ClosedPolygon.Select(v=>new[]{v.X,v.Z}).ToArray(),lower=new[]{p.Lower.X,p.Lower.Z},upper=new[]{p.Upper.X,p.Upper.Z}}).ToArray()));return;}
  if(a[0]=="footprint"){
   var before=Read(a[1]);var bounds=a[3].Split(',').Select(x=>float.Parse(x,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
   foreach(var f in r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<FTPT>())foreach(var p in f.FootprintAreas){
    p.ClosedPolygon.Clear();foreach(var v in new[]{new[]{bounds[0],bounds[1]},new[]{bounds[0],bounds[3]},new[]{bounds[2],bounds[3]},new[]{bounds[2],bounds[1]}})p.ClosedPolygon.Add(new FTPT.PolygonPoint(1,null,v[0],v[1]));
    p.Lower=new FTPT.PolygonPoint(1,null,bounds[0],bounds[1]);p.Upper=new FTPT.PolygonPoint(1,null,bounds[2],bounds[3]);
   }Save(r,a[2]);Console.WriteLine(J.Serialize(new{file=a[2],bounds=bounds}));return;
  }
  if(a[0]!="model")throw new ArgumentException(a[0]);
  var rows=(object[])J.DeserializeObject(File.ReadAllText(a[3]));var baseline=Read(a[1]);int original=r.ChunkEntries.Count;int draw=0;
  foreach(var l in r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MLOD>().ToArray()){
   int i=0;foreach(var mesh in l.Meshes){if(mesh.VertexCount==0)continue;var row=(Dictionary<string,object>)rows[i++];var mat=Material(r,mesh);string part=(string)row["part"];
    mesh.Name=Hash((string)row["mesh"]);mat.MaterialNameHash=Hash(part);
    Set(mat,new ElementInt(1,null,FieldType.MaskWidth,Convert.ToInt32(row["width"])));
    Set(mat,new ElementInt(1,null,FieldType.MaskHeight,Convert.ToInt32(row["height"])));
    // Mutable opaque/cutout draws use a native default material set.
    // Invariant glass/light stays outside the catalog compositor, like the
    // glass subset of the base-game end table. Do not share its target name.
    if((bool)row["mutable"]){
     var old=mesh.MaterialIndex;var set=new MTST(1,null,mat.MaterialNameHash,old,new[]{new MTST.Entry(1,null,old,MTST.State.Default)});
     int index=r.ChunkEntries.Count;ulong id=Convert.ToUInt64((string)row["id"],16);
     r.ChunkEntries.Add(new GenericRCOLResource.ChunkEntry(1,null,new TGIBlock(1,null,"ITG",set.ResourceType,0,id),set));
     mesh.MaterialIndex=new GenericRCOLResource.ChunkReference(1,null,0x10000000u+(uint)(index-r.PublicChunks+1));
    }draw++;
   }if(i!=rows.Length)throw new InvalidDataException("Source subset count differs");
  }
  int kept=0;for(int n=0;n<original;n++){
   var b=baseline.ChunkEntries[n].RCOLBlock;if(b is MATD||b is MLOD)continue;
   if(!Bytes(b).SequenceEqual(Bytes(r.ChunkEntries[n].RCOLBlock)))throw new InvalidDataException("Geometry, UV, skin or bounds chunk changed: "+b.Tag);kept++;
  }
  foreach(var pair in baseline.ChunkEntries.Select((entry,n)=>new{entry,n}).Where(v=>v.entry.RCOLBlock is MLOD)){
   var source=(MLOD)pair.entry.RCOLBlock;var changed=(MLOD)r.ChunkEntries[pair.n].RCOLBlock;var names=changed.Meshes.Select(m=>m.Name).ToArray();var refs=changed.Meshes.Select(m=>new GenericRCOLResource.ChunkReference(1,null,m.MaterialIndex)).ToArray();
   for(int n=0;n<changed.Meshes.Count;n++){changed.Meshes[n].Name=source.Meshes[n].Name;changed.Meshes[n].MaterialIndex=source.Meshes[n].MaterialIndex;}
   if(!Bytes(source).SequenceEqual(Bytes(changed)))throw new InvalidDataException("MLOD changed beyond draw names/material links");
   for(int n=0;n<changed.Meshes.Count;n++){changed.Meshes[n].Name=names[n];changed.Meshes[n].MaterialIndex=refs[n];}
  }
  Save(r,a[2]);var read=Read(a[2]);
  foreach(var mesh in read.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MLOD>().SelectMany(l=>l.Meshes).Where(m=>m.VertexCount>0)){
   var set=GenericRCOLResource.ChunkReference.GetBlock(read,mesh.MaterialIndex) as MTST;if(set==null)continue;
   if(set.Entries.Count!=1||set.Entries[0].MaterialState!=MTST.State.Default||set.NameHash!=Material(read,mesh).MaterialNameHash)throw new InvalidDataException("Broken default material set");
  }
  Console.WriteLine(J.Serialize(new{file=a[2],draws=draw,protected_chunks=kept,parsed=Info(read)}));
 }
}
