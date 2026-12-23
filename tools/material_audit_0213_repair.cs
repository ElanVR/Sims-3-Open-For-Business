// Native TS3 object material bridge. This utility changes MATD blocks only.
// Original opacity multipliers belong in the atlas alpha, not in this tool.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Globalization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class MaterialAudit0213Repair {
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static uint Hash(string s){uint h=0x811c9dc5;foreach(char c in s.ToLowerInvariant())h=unchecked(h*0x1000193)^(byte)c;return h;}
 static void Remove(MATD m,FieldType f){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==f)m.Mtnf.SData.RemoveAt(i);}
 static void Set(MATD m,ShaderData d){Remove(m,d.Field);m.Mtnf.SData.Add(d);}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static string Text(Dictionary<string,object> p,string name,string fallback){return p.ContainsKey(name)?Convert.ToString(p[name],CultureInfo.InvariantCulture):fallback;}
 static object Value(ShaderData d,GenericRCOLResource r){var f=d as ElementFloat;if(f!=null)return new[]{f.Data};var f2=d as ElementFloat2;if(f2!=null)return new[]{f2.Data0,f2.Data1};var f3=d as ElementFloat3;if(f3!=null)return new[]{f3.Data0,f3.Data1,f3.Data2};var f4=d as ElementFloat4;if(f4!=null)return new[]{f4.Data0,f4.Data1,f4.Data2,f4.Data3};var t=d as ElementTextureRef;if(t!=null){var k=GenericRCOLResource.ChunkReference.GetKey(r,t.Data);return new{reference=t.Data.Value,key=k==null?null:new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance}};}return d.ToString();}
 static object Dump(GenericRCOLResource r){return new{materials=r.ChunkEntries.Select(x=>x.RCOLBlock as MLOD).Where(x=>x!=null).SelectMany(x=>x.Meshes).Where(x=>x.VertexCount>0).Select(x=>new{mesh=x.Name,vertices=x.VertexCount,material=x.MaterialIndex.Value,body=MaterialDump((MATD)GenericRCOLResource.ChunkReference.GetBlock(r,x.MaterialIndex),r)}).ToArray()};}
 static object MaterialDump(MATD m,GenericRCOLResource r){return new{name=m.MaterialNameHash,shader=m.Shader.ToString(),fields=m.Mtnf.SData.Select(d=>new{field=d.Field.ToString(),value=Value(d,r)}).ToArray()};}
 static int Verify(GenericRCOLResource before,GenericRCOLResource after,bool allowTextureAppend=false){if(before.ChunkEntries.Count!=after.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");int preserved=0;for(int i=0;i<after.ChunkEntries.Count;i++)if(!(after.ChunkEntries[i].RCOLBlock is MATD)){if(!Bytes(after.ChunkEntries[i].RCOLBlock).SequenceEqual(Bytes(before.ChunkEntries[i].RCOLBlock)))throw new InvalidDataException("Non-material chunk changed "+i);preserved++;}if(before.Resources.Count>after.Resources.Count||(!allowTextureAppend&&before.Resources.Count!=after.Resources.Count)||before.Resources.Where((k,i)=>k.ResourceType!=after.Resources[i].ResourceType||k.ResourceGroup!=after.Resources[i].ResourceGroup||k.Instance!=after.Resources[i].Instance).Any())throw new InvalidDataException("Original external resource table changed");if(allowTextureAppend&&after.Resources.Skip(before.Resources.Count).Any(k=>k.ResourceType!=0x00b2d882))throw new InvalidDataException("Only DDS references may be appended");return preserved;}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in (object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  if(a[0]=="dump"){Console.WriteLine(J.Serialize(Dump(Read(a[1]))));return;}
  if(a[0]=="verify"||a[0]=="verify-append"){var old=Read(a[1]);var now=Read(a[2]);int preserved=Verify(old,now,a[0]=="verify-append");Console.WriteLine(J.Serialize(new{file=a[2],non_material_chunks_preserved=preserved,appended_dds_references=now.Resources.Count-old.Resources.Count,parsed=Dump(now)}));return;}
  if(a[0]!="repair")throw new ArgumentException("Expected repair input output source-subsets.json");
  var before=Read(a[1]);var r=Read(a[1]);var gs=a[3]=="-"?null:(object[])J.DeserializeObject(File.ReadAllText(a[3]));var audit=new List<object>();
  foreach(var entry in r.ChunkEntries){var lod=entry.RCOLBlock as MLOD;if(lod==null)continue;int ix=0;
   foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0)continue;if(gs!=null&&ix>=gs.Length)throw new InvalidDataException("More visible native meshes than source subsets");var row=gs==null?new Dictionary<string,object>{{"name",mesh.Name.ToString()},{"properties",new Dictionary<string,object>()}}:(Dictionary<string,object>)gs[ix];ix++;var p=(Dictionary<string,object>)row["properties"];var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);
    string blend=Text(p,"stdMatAlphaBlendMode","none");bool cutout=Text(p,"stdMatAlphaTestEnabled","0")=="1";bool glass=blend=="blend"&&!p.ContainsKey("stdMatBaseTextureName")&&(mat.Shader==ShaderType.GlassForObjects||mat.Shader==ShaderType.GlassForObjectsTranslucent);
    string part=gs==null?null:row.ContainsKey("part")?(string)row["part"]:a.Length>4?"ofbPart."+a[4]+"."+(ix-1):null;
    if(part!=null)mat.MaterialNameHash=Hash(part);
    var scales=mat.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.UVScales) as ElementFloat3;if(scales==null){if(gs==null)continue;throw new InvalidDataException("Missing packed UV scale");}float uv=scales.Data0;
    // Native object shaders choose and unpack the UV stream through these
    // coefficients. Do not keep the unrelated donor's old short-UV scale.
    foreach(var selector in mat.Mtnf.SData.Where(x=>x.Field.ToString().EndsWith("UVSelector")&&x is ElementFloat3).Cast<ElementFloat3>().ToArray()){
     if((selector.Data1!=0&&scales.Data1==0)||(selector.Data2!=0&&scales.Data2==0))throw new InvalidDataException("Selected UV channel has no native scale");
     Set(mat,new ElementFloat3(1,null,selector.Field,selector.Data0!=0?scales.Data0:0,selector.Data1!=0?scales.Data1:0,selector.Data2!=0?scales.Data2:0));
    }
    if(gs!=null&&!glass){
     if(cutout||blend=="blend")mat.Shader=ShaderType.PhongAlpha;
     if(blend=="additive")mat.Shader=ShaderType.Additive;
     // Native object AlphaMaskThreshold is byte-valued (e.g.120/150), unlike
     // TS2 source alpha normalized texels. Dividing by255 made holes visible.
     float threshold=cutout?Single.Parse(Text(p,"stdMatAlphaRefValue","127"),CultureInfo.InvariantCulture):0;
     if(threshold<0||threshold>255)throw new InvalidDataException("Invalid source alpha-test threshold");
     Set(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,threshold));
     // The object PhongAlpha native contract uses AlphaMap, not an unverified
     // UseDiffuseForAlphaTest knob inherited from a different shader family.
     Remove(mat,FieldType.UseDiffuseForAlphaTest);
     if(mat.Shader==ShaderType.PhongAlpha){var diffuse=mat.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.DiffuseMap) as ElementTextureRef;if(diffuse==null)throw new InvalidDataException("Textured alpha material lacks original atlas");Set(mat,new ElementTextureRef(1,null,FieldType.AlphaMap,new GenericRCOLResource.ChunkReference(1,null,diffuse.Data)));}
    }
    audit.Add(new{subset=row["name"],part=part,name=mat.MaterialNameHash,shader=mat.Shader.ToString(),packed_uv_scale=uv,cutout=cutout,glass=glass});
   }if(gs!=null&&ix!=gs.Length)throw new InvalidDataException("Fewer visible native meshes than source subsets");
  }
  Verify(before,r);
  using(var s=r.Stream)using(var f=File.Create(a[2])){s.Position=0;s.CopyTo(f);}Console.WriteLine(J.Serialize(new{file=a[2],materials=audit.ToArray(),geometry_skin_bounds_preserved=true}));
 }
}
