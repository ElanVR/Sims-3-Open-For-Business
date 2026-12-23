// Native TS3 object material bridge. This utility changes MATD blocks only.
// Original opacity multipliers belong in the atlas alpha, not in this tool.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Globalization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class MaterialRepair0216 {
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
 static int Verify(GenericRCOLResource before,GenericRCOLResource after,bool allowTextureAppend=false){if(before.ChunkEntries.Count!=after.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");int preserved=0;for(int i=0;i<after.ChunkEntries.Count;i++){var am=after.ChunkEntries[i].RCOLBlock as MATD;var bm=before.ChunkEntries[i].RCOLBlock as MATD;if(am!=null&&am.MaterialNameHash!=bm.MaterialNameHash)throw new InvalidDataException("Original material state/compositor identity changed");}for(int i=0;i<after.ChunkEntries.Count;i++)if(!(after.ChunkEntries[i].RCOLBlock is MATD)){if(!Bytes(after.ChunkEntries[i].RCOLBlock).SequenceEqual(Bytes(before.ChunkEntries[i].RCOLBlock)))throw new InvalidDataException("Non-material chunk changed "+i);preserved++;}if(before.Resources.Count>after.Resources.Count||(!allowTextureAppend&&before.Resources.Count!=after.Resources.Count)||before.Resources.Where((k,i)=>k.ResourceType!=after.Resources[i].ResourceType||k.ResourceGroup!=after.Resources[i].ResourceGroup||k.Instance!=after.Resources[i].Instance).Any())throw new InvalidDataException("Original external resource table changed");if(allowTextureAppend&&after.Resources.Skip(before.Resources.Count).Any(k=>k.ResourceType!=0x00b2d882))throw new InvalidDataException("Only DDS references may be appended");return preserved;}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in (object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  if(a[0]=="dump"){Console.WriteLine(J.Serialize(Dump(Read(a[1]))));return;}
  if(a[0]=="verify"||a[0]=="verify-append"){var old=Read(a[1]);var now=Read(a[2]);int preserved=Verify(old,now,a[0]=="verify-append");Console.WriteLine(J.Serialize(new{file=a[2],non_material_chunks_preserved=preserved,appended_dds_references=now.Resources.Count-old.Resources.Count,parsed=Dump(now)}));return;}
  if(a[0]!="repair")throw new ArgumentException("Expected repair input output source-subsets.json podium.modl atlas-hex");
  var before=Read(a[1]);var r=Read(a[1]);var gs=(object[])J.DeserializeObject(File.ReadAllText(a[3]));
  var donor=Read(a[4]).ChunkEntries.Select(e=>e.RCOLBlock as MATD).First(m=>m!=null&&m.Shader==ShaderType.PhongAlpha);
  ulong texture=Convert.ToUInt64(a[5],16);var audit=new List<object>();int changed=0;
  foreach(var entry in r.ChunkEntries){var lod=entry.RCOLBlock as MLOD;if(lod==null)continue;int ix=0;
   foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0)continue;
    if(ix>=gs.Length)throw new InvalidDataException("More visible meshes than source subsets");
    var row=(Dictionary<string,object>)gs[ix++];var p=(Dictionary<string,object>)row["properties"];
    var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);
    string blend=Text(p,"stdMatAlphaBlendMode","none");bool cutout=Text(p,"stdMatAlphaTestEnabled","0")=="1";
    string oldShader=mat.Shader.ToString();var saved=Bytes(mat);
    if(blend=="blend"&&mat.Shader!=ShaderType.PhongAlpha){
     // Use the known-good podium's textured alpha path for all smooth glass.
     // The private atlas already contains the original TXMT tint and opacity.
     // No native end-table refraction constants or duplicated alpha multipliers.
     var scales=(ElementFloat3)mat.Mtnf.SData.First(x=>x.Field==FieldType.UVScales);
     mat.Shader=ShaderType.PhongAlpha;mat.Mtnf.SData=new ShaderDataList(null,donor.Mtnf.SData);
     Set(mat,new ElementFloat3(1,null,FieldType.UVScales,scales.Data0,scales.Data1,scales.Data2));
     foreach(var selector in mat.Mtnf.SData.Where(x=>x.Field.ToString().EndsWith("UVSelector")&&x is ElementFloat3).Cast<ElementFloat3>().ToArray())
      Set(mat,new ElementFloat3(1,null,selector.Field,scales.Data0,0,0));
     int tex=r.Resources.FindIndex(k=>k.ResourceType==0x00b2d882&&k.ResourceGroup==0&&k.Instance==texture);
     if(tex<0){tex=r.Resources.Count;r.Resources.Add(new TGIBlock(1,null,"ITG",0x00b2d882,0,texture));}
     var atlas=new GenericRCOLResource.ChunkReference(1,null,0x30000000u+(uint)(tex+1));
     Set(mat,new ElementTextureRef(1,null,FieldType.DiffuseMap,atlas));
     Set(mat,new ElementTextureRef(1,null,FieldType.AlphaMap,new GenericRCOLResource.ChunkReference(1,null,atlas)));
     string[] spec=Text(p,"stdMatSpecCoef","0,0,0").Split(',');
     Set(mat,new ElementFloat3(1,null,FieldType.Specular,Single.Parse(spec[0],CultureInfo.InvariantCulture),Single.Parse(spec[1],CultureInfo.InvariantCulture),Single.Parse(spec[2],CultureInfo.InvariantCulture)));
     Set(mat,new ElementFloat(1,null,FieldType.Shininess,Single.Parse(Text(p,"stdMatSpecPower","20"),CultureInfo.InvariantCulture)));
    }else if(cutout&&blend!="blend"){
     // Native Phong executes texkill against DiffuseMap.a * 255 - threshold.
     // PhongAlpha blends whole surfaces and has no such discard binding.
     mat.Shader=ShaderType.Phong;Remove(mat,FieldType.AlphaMap);Remove(mat,FieldType.UseDiffuseForAlphaTest);
     Set(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,Single.Parse(Text(p,"stdMatAlphaRefValue","127"),CultureInfo.InvariantCulture)));
    }
    bool edit=!saved.SequenceEqual(Bytes(mat));if(edit)changed++;
    audit.Add(new{subset=row["name"],previous_shader=oldShader,shader=mat.Shader.ToString(),category=blend=="blend"?"blend":cutout?"cutout":"opaque",changed=edit});
   }if(ix!=gs.Length)throw new InvalidDataException("Fewer visible meshes than source subsets");
  }
  int protectedChunks=Verify(before,r,true);
  using(var s=r.Stream)using(var f=File.Create(a[2])){s.Position=0;s.CopyTo(f);}
  Console.WriteLine(J.Serialize(new{file=a[2],changed_materials=changed,non_material_chunks_preserved=protectedChunks,appended_dds_references=r.Resources.Count-before.Resources.Count,materials=audit.ToArray()}));
 }
}
