// Private workbench materials: preserve every non-MATD chunk and support
// mutable translucent flower vases with matching DiffuseMap/AlphaMap TXTCs.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Globalization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class WorkbenchRenderTool0350
{
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static MATD Material(GenericRCOLResource r,MLOD.Mesh mesh){var b=GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);var state=b as MTST;return state==null?(MATD)b:(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,state.Index);}
 static void Remove(MATD m,FieldType field){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==field)m.Mtnf.SData.RemoveAt(i);}
 static void Set(MATD m,ShaderData d){Remove(m,d.Field);m.Mtnf.SData.Add(d);}
 static string Text(Dictionary<string,object> p,string key,string fallback){return p.ContainsKey(key)?Convert.ToString(p[key],CultureInfo.InvariantCulture):fallback;}
 static void Main(string[] a)
 {
  var before=Read(a[1]);var r=Read(a[1]);var rows=(object[])J.DeserializeObject(File.ReadAllText(a[3]));int changed=0;
  if(a[0]=="materials")foreach(var lod in r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MLOD>()){
   int ix=0;foreach(var draw in lod.Meshes){if(draw.VertexCount==0)continue;var source=(Dictionary<string,object>)rows[ix++];var p=(Dictionary<string,object>)source["properties"];MATD mat=Material(r,draw);string blend=Text(p,"stdMatAlphaBlendMode","none");bool cut=Text(p,"stdMatAlphaTestEnabled","0")=="1";
    mat.Shader=blend=="blend"?ShaderType.PhongAlpha:blend=="additive"?ShaderType.Additive:ShaderType.Phong;Remove(mat,FieldType.UseDiffuseForAlphaTest);Set(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,cut&&blend!="blend"?Single.Parse(Text(p,"stdMatAlphaRefValue","127"),CultureInfo.InvariantCulture):0));
    if(blend=="blend"){if(!mat.Mtnf.SData.Any(t=>t.Field==FieldType.AlphaMap)){var diffuse=mat.Mtnf.SData.OfType<ElementTextureRef>().Single(t=>t.Field==FieldType.DiffuseMap);Set(mat,new ElementTextureRef(1,null,FieldType.AlphaMap,new GenericRCOLResource.ChunkReference(1,null,diffuse.Data)));}}else Remove(mat,FieldType.AlphaMap);changed++;
   }if(ix!=rows.Length)throw new InvalidDataException("Source subset count differs");
  }
  else if(a[0]=="bind")foreach(Dictionary<string,object> row in rows){MATD mat=(MATD)r.ChunkEntries[Convert.ToInt32(row["material"])].RCOLBlock;foreach(string name in new[]{"DiffuseMap","AlphaMap"})if(row.ContainsKey(name)){
    var k=(Dictionary<string,object>)row[name];int index=r.Resources.Count;r.Resources.Add(new TGIBlock(1,null,"ITG",0x033a1435,Convert.ToUInt32(k["group"]),Convert.ToUInt64((string)k["instance"],16)));Set(mat,new ElementTextureRef(1,null,(FieldType)Enum.Parse(typeof(FieldType),name),new GenericRCOLResource.ChunkReference(1,null,0x30000001u+(uint)index)));changed++;
  }}else throw new ArgumentException(a[0]);
  // 0.36.32: TS3 caches a composite DiffuseMap as DXT5 only when every material
  // bound to it uses alpha; one opaque Phong in the set makes it DXT1 and the
  // other parts lose their cutouts. Opaque parts of a mixed set get threshold 1
  // (texkill of alpha 0 only; see CompositeAlphaRepair03632.cs).
  if(a[0]=="bind"){var set=r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MATD>().Where(m=>{var d=m.Mtnf.SData.OfType<ElementTextureRef>().FirstOrDefault(t=>t.Field==FieldType.DiffuseMap);var k=d==null?null:GenericRCOLResource.ChunkReference.GetKey(r,d.Data);return k!=null&&k.ResourceType==0x033a1435;}).ToList();
   Func<MATD,float> thr=m=>{var t=m.Mtnf.SData.OfType<ElementFloat>().FirstOrDefault(x=>x.Field==FieldType.AlphaMaskThreshold);return t==null?0:t.Data;};
   if(set.Any(m=>m.Shader==ShaderType.PhongAlpha||(m.Shader==ShaderType.Phong&&thr(m)>0)))foreach(var m in set.Where(m=>m.Shader==ShaderType.Phong&&thr(m)==0)){var v=new ElementFloat(1,null,FieldType.AlphaMaskThreshold,1);int k=m.Mtnf.SData.FindIndex(x=>x.Field==FieldType.AlphaMaskThreshold);if(k<0)m.Mtnf.SData.Add(v);else m.Mtnf.SData[k]=v;changed++;}}
  for(int i=0;i<before.ChunkEntries.Count;i++)if(!(before.ChunkEntries[i].RCOLBlock is MATD)&&!Bytes(before.ChunkEntries[i].RCOLBlock).SequenceEqual(Bytes(r.ChunkEntries[i].RCOLBlock)))throw new InvalidDataException("Protected geometry/skin/bounds chunk changed");
  using(var s=r.Stream)using(var output=File.Create(a[2])){s.Position=0;s.CopyTo(output);}Console.WriteLine(J.Serialize(new{mode=a[0],changed=changed,protected_chunks=before.ChunkEntries.Count(e=>!(e.RCOLBlock is MATD))}));
 }
}
