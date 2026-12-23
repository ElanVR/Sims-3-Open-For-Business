// Targeted catalog/material repair; geometry, skin and animation tracks stay intact.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using CatalogResource;using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class CatalogRepairTool{
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Save(Stream s,string p){s.Position=0;using(var f=File.Create(p))s.CopyTo(f);}
 static uint Hash(string s){uint h=0x811c9dc5;foreach(char c in s.ToLowerInvariant())h=unchecked(h*0x1000193)^(byte)c;return h;}
 static void Set(MATD m,ShaderData d){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==d.Field)m.Mtnf.SData.RemoveAt(i);m.Mtnf.SData.Add(d);}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in (object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  if(a[0]=="catalog"){
   var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));object[] presets=(object[])J.DeserializeObject(File.ReadAllText(a[3]));o.Materials.Clear();
   foreach(Dictionary<string,object> row in presets){
    var m=new CatalogResource.CatalogResource.Material(1,null);m.MaterialType=1;m.Unknown2=0x42;m.Unknown3=Convert.ToUInt32(row["id"])+1;
    m.TGIBlocks.Add(new TGIBlock(1,null,"TGI",0x0333406c,0,Convert.ToUInt64(a[4],16)));
    m.TGIBlocks.Add(new TGIBlock(1,null,"TGI",0x00b2d882,0,Convert.ToUInt64((string)row["texture"],16)));
    var b=m.MaterialBlock;b.ComplateXMLIndex=0;b.Name="OFBOriginalAtlas";b.Pattern="";b.ComplateOverrides.Clear();b.MaterialBlocks.Clear();
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC03_TGIIndex(1,null,0,"Atlas",1,m.TGIBlocks));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC01_String(1,null,0,"filename","OFBOriginalAtlas"));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC01_String(1,null,0,"partType",a[5]));
    if(row.ContainsKey("additional"))foreach(Dictionary<string,object> extra in (object[])row["additional"]){byte n=(byte)m.TGIBlocks.Count;m.TGIBlocks.Add(new TGIBlock(1,null,"TGI",0x00b2d882,0,Convert.ToUInt64((string)extra["texture"],16)));b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC03_TGIIndex(1,null,0,(string)extra["parameter"],n,m.TGIBlocks));}
    o.Materials.Add(m);
   }Save(o.Stream,a[2]);return;
  }
  if(a[0]=="cataloginfo"){
   foreach(string p in Directory.GetFiles(a[1],"*.objd")){
    var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(p)));
    Console.WriteLine(J.Serialize(new{file=Path.GetFileName(p),name=o.Version>=0x16?o.InstanceName:o.CommonBlock.Name,name_guid=o.CommonBlock.NameGUID,desc_guid=o.CommonBlock.DescGUID,visible=((byte)o.CommonBlock.BuildBuyProductStatusFlags&1)!=0,presets=o.Materials.Select(m=>new{id=m.Unknown3,root=m.MaterialBlock.Name,part=m.MaterialBlock.Pattern,xml=m.TGIBlocks[m.MaterialBlock.ComplateXMLIndex].Instance,parameters=m.MaterialBlock.ComplateOverrides.Select(x=>x.Value).ToArray(),textures=m.TGIBlocks.Where(k=>k.ResourceType==0x00b2d882).Select(k=>k.Instance).ToArray()}).ToArray()}));
   }return;
  }
  if(a[0]=="preset-ids"){
   var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
   for(int n=0;n<o.Materials.Count;n++)o.Materials[n].Unknown3=(uint)n+1;
   Save(o.Stream,a[2]);return;
  }
  if(a[0]=="verify-preset-ids"){
   var before=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));var after=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   if(before.Materials.Count!=after.Materials.Count)throw new InvalidDataException("Preset count changed");
   for(int n=0;n<after.Materials.Count;n++){if(after.Materials[n].Unknown3!=(uint)n+1)throw new InvalidDataException("Nonunique preset ID");after.Materials[n].Unknown3=before.Materials[n].Unknown3;}
   using(var s=after.Stream)using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);if(!m.ToArray().SequenceEqual(File.ReadAllBytes(a[1])))throw new InvalidDataException("Changed data beyond preset IDs");}
   Console.WriteLine("Preset IDs verified; all other catalog bytes preserved");return;
  }
  if(a[0]=="verify-model"){
   var old=Read(a[1]);var now=Read(a[2]);if(old.ChunkEntries.Count!=now.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");int preserved=0;
   for(int i=0;i<old.ChunkEntries.Count;i++)if(!(old.ChunkEntries[i].RCOLBlock is MATD)){if(!Bytes(old.ChunkEntries[i].RCOLBlock).SequenceEqual(Bytes(now.ChunkEntries[i].RCOLBlock)))throw new InvalidDataException("Geometry/bounds/skin chunk changed "+i);preserved++;}
   var draws=now.ChunkEntries.Select(e=>e.RCOLBlock as MLOD).Where(l=>l!=null).SelectMany(l=>l.Meshes).Where(mesh=>mesh.VertexCount>0).Select(mesh=>(MATD)GenericRCOLResource.ChunkReference.GetBlock(now,mesh.MaterialIndex));
   Console.WriteLine(J.Serialize(new{preserved=preserved,materials=draws.Select(m=>new{name=m.MaterialNameHash,shader=m.Shader.ToString(),cutout=m.Mtnf.SData.Where(p=>p.Field==FieldType.UseDiffuseForAlphaTest).Select(p=>((ElementFloat)p).Data).ToArray(),threshold=m.Mtnf.SData.Where(p=>p.Field==FieldType.AlphaMaskThreshold).Select(p=>((ElementFloat)p).Data).ToArray(),diffuse=m.Mtnf.SData.Where(p=>p.Field==FieldType.Diffuse).Select(p=>new[]{((ElementFloat4)p).Data0,((ElementFloat4)p).Data1,((ElementFloat4)p).Data2,((ElementFloat4)p).Data3}).ToArray(),texture=m.Mtnf.SData.Any(p=>p.Field==FieldType.DiffuseMap)}).ToArray()}));return;
  }
  if(a[0]=="model"){
   var r=Read(a[1]);var groups=(object[])J.DeserializeObject(File.ReadAllText(a[3]));bool recolor=a[4]=="presets";int count=0;
   foreach(var entry in r.ChunkEntries){var lod=entry.RCOLBlock as MLOD;if(lod==null)continue;int index=0;
    foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0)continue;var row=(Dictionary<string,object>)groups[index++];var props=(Dictionary<string,object>)row["properties"];
     var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);string blend=props.ContainsKey("stdMatAlphaBlendMode")?(string)props["stdMatAlphaBlendMode"]:"none";bool cutout=props.ContainsKey("stdMatAlphaTestEnabled")&&(string)props["stdMatAlphaTestEnabled"]=="1";
     bool glass=blend=="blend"&&!props.ContainsKey("stdMatBaseTextureName");
     if(recolor)mat.MaterialNameHash=Hash(glass?"ofbGlass"+index:a[6]);
     // The generated atlas already carries glass tint/alpha. Preserve its
     // textured PhongAlpha material, as on the accepted restaurant podium.
     // Importing EndTable GlassForObjects loses that atlas and adds refraction.
     if(blend=="blend")mat.Shader=ShaderType.PhongAlpha;
     else if(cutout)mat.Shader=ShaderType.Phong;
     if(blend=="additive")mat.Shader=ShaderType.Additive;
     for(int i=mat.Mtnf.SData.Count-1;i>=0;i--)if(mat.Mtnf.SData[i].Field==FieldType.UseDiffuseForAlphaTest||
       (mat.Shader==ShaderType.Phong&&mat.Mtnf.SData[i].Field==FieldType.AlphaMap))mat.Mtnf.SData.RemoveAt(i);
     float threshold=cutout&&blend!="blend"?(props.ContainsKey("stdMatAlphaRefValue")?Single.Parse((string)props["stdMatAlphaRefValue"],System.Globalization.CultureInfo.InvariantCulture):127):0;
     Set(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,threshold));
     if(mat.Shader==ShaderType.PhongAlpha){var diffuse=mat.Mtnf.SData.First(x=>x.Field==FieldType.DiffuseMap) as ElementTextureRef;Set(mat,new ElementTextureRef(1,null,FieldType.AlphaMap,new GenericRCOLResource.ChunkReference(1,null,diffuse.Data)));}
     var scales=mat.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.UVScales) as ElementFloat3;
     if(scales!=null)foreach(var selector in mat.Mtnf.SData.Where(x=>x.Field.ToString().EndsWith("UVSelector")&&x is ElementFloat3).Cast<ElementFloat3>().ToArray())Set(mat,new ElementFloat3(1,null,selector.Field,selector.Data0!=0?scales.Data0:0,selector.Data1!=0?scales.Data1:0,selector.Data2!=0?scales.Data2:0));
     count++;
    }if(index!=groups.Length)throw new InvalidDataException("Source subset count differs from native draw meshes");
   }if(count==0)throw new InvalidDataException("No visible meshes");Save(r.Stream,a[2]);return;
  }throw new ArgumentException(a[0]);
 }
}
