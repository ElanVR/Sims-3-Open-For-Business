// Native preset specular texture extension. No geometry, animation, or runtime code.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using CatalogResource;using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class SpecularMapTool0213{
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Save(Stream s,string p){s.Position=0;using(var f=File.Create(p))s.CopyTo(f);}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Set(MATD m,ShaderData d){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==d.Field)m.Mtnf.SData.RemoveAt(i);m.Mtnf.SData.Add(d);}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in(object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  if(a[0]=="model"){
   var r=Read(a[1]);ulong texture=Convert.ToUInt64(a[3],16);int refIndex=-1;int count=0;
   foreach(var entry in r.ChunkEntries){var lod=entry.RCOLBlock as MLOD;if(lod==null)continue;
    foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0)continue;var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);
     if(mat.Shader!=ShaderType.Phong&&mat.Shader!=ShaderType.PhongAlpha)continue;
     if(refIndex<0){refIndex=r.Resources.Count;r.Resources.Add(new TGIBlock(1,null,"ITG",0x00b2d882,0,texture));}
     Set(mat,new ElementFloat3(1,null,FieldType.Specular,1,1,1));
     var selector=mat.Mtnf.SData.OfType<ElementFloat3>().First(p=>p.Field==FieldType.DiffuseUVSelector);
     Set(mat,new ElementFloat3(1,null,FieldType.SpecularUVSelector,selector.Data0,selector.Data1,selector.Data2));
     var scale=mat.Mtnf.SData.OfType<ElementFloat2>().FirstOrDefault(p=>p.Field==FieldType.DiffuseUVScale);
     Set(mat,new ElementFloat2(1,null,FieldType.SpecularUVScale,scale==null?1:scale.Data0,scale==null?1:scale.Data1));
     Set(mat,new ElementTextureRef(1,null,FieldType.SpecularMap,new GenericRCOLResource.ChunkReference(1,null,0x30000000u+(uint)refIndex+1)));count++;
    }
   }Save(r.Stream,a[2]);Console.WriteLine(J.Serialize(new{file=a[2],specular_meshes=count}));return;
  }
  if(a[0]=="verify-model"){
   var before=Read(a[1]);var after=Read(a[2]);if(before.ChunkEntries.Count!=after.ChunkEntries.Count)throw new InvalidDataException("Chunk count changed");
   if(after.Resources.Count<before.Resources.Count||after.Resources.Count>before.Resources.Count+1)throw new InvalidDataException("Unexpected external reference changes");
   for(int i=0;i<before.Resources.Count;i++){var x=before.Resources[i];var y=after.Resources[i];if(x.ResourceType!=y.ResourceType||x.ResourceGroup!=y.ResourceGroup||x.Instance!=y.Instance)throw new InvalidDataException("Old reference index changed");}
   int preserved=0,changed=0;foreach(var pair in before.ChunkEntries.Zip(after.ChunkEntries,(x,y)=>new{x,y})){
    var bm=pair.x.RCOLBlock as MATD;var am=pair.y.RCOLBlock as MATD;
    if(bm==null){if(!Bytes(pair.x.RCOLBlock).SequenceEqual(Bytes(pair.y.RCOLBlock)))throw new InvalidDataException("Non-MATD chunk changed");preserved++;continue;}
    if(!Bytes(bm).SequenceEqual(Bytes(am))){
     if(am.Shader!=bm.Shader||am.MaterialNameHash!=bm.MaterialNameHash)throw new InvalidDataException("Shader/material name changed");
     var remove=new[]{FieldType.Specular,FieldType.SpecularMap,FieldType.SpecularUVSelector,FieldType.SpecularUVScale};
     for(int i=bm.Mtnf.SData.Count-1;i>=0;i--)if(remove.Contains(bm.Mtnf.SData[i].Field))bm.Mtnf.SData.RemoveAt(i);
     for(int i=am.Mtnf.SData.Count-1;i>=0;i--)if(remove.Contains(am.Mtnf.SData[i].Field))am.Mtnf.SData.RemoveAt(i);
     if(!Bytes(bm).SequenceEqual(Bytes(am)))throw new InvalidDataException("MATD changed beyond supported specular fields");changed++;
    }
   }Console.WriteLine(J.Serialize(new{file=a[2],preserved_chunks=preserved,changed_materials=changed}));return;
  }
  if(a[0]=="catalog"){
   var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));var rows=(object[])J.DeserializeObject(File.ReadAllText(a[3]));
   if(rows.Length!=o.Materials.Count)throw new InvalidDataException("Preset count mismatch");
   for(int n=0;n<rows.Length;n++){
    var m=o.Materials[n];var row=(Dictionary<string,object>)rows[n];m.TGIBlocks[m.MaterialBlock.ComplateXMLIndex].Instance=Convert.ToUInt64(a[4],16);
    foreach(Dictionary<string,object> value in(object[])row["specular"]){
     string name=(string)value["parameter"];if(m.MaterialBlock.ComplateOverrides.Any(v=>v.VariableName==name))throw new InvalidDataException("Duplicate specular parameter");
     if(m.TGIBlocks.Count>254)throw new InvalidDataException("Preset TGI overflow");byte id=(byte)m.TGIBlocks.Count;
     m.TGIBlocks.Add(new TGIBlock(1,null,"TGI",0x00b2d882,0,Convert.ToUInt64((string)value["texture"],16)));
     m.MaterialBlock.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC03_TGIIndex(1,null,0,name,id,m.TGIBlocks));
    }
   }Save(o.Stream,a[2]);return;
  }
  if(a[0]=="verify-catalog"){
   var before=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));var after=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   if(before.Materials.Count!=after.Materials.Count)throw new InvalidDataException("Preset count changed");
   for(int i=0;i<before.Materials.Count;i++)if(before.Materials[i].Unknown3!=after.Materials[i].Unknown3)throw new InvalidDataException("Preset IDs changed");
   after.Materials.Clear();foreach(var m in before.Materials)after.Materials.Add(m);
   using(var s=after.Stream)using(var memory=new MemoryStream()){s.Position=0;s.CopyTo(memory);if(!memory.ToArray().SequenceEqual(File.ReadAllBytes(a[1])))throw new InvalidDataException("Non-preset catalog bytes changed");}
   Console.WriteLine("Catalog IDs and every non-preset byte preserved");return;
  }
  if(a[0]=="catalog-info"){
   foreach(string file in Directory.GetFiles(a[1],"*.objd")){
    var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(file)));
    Console.WriteLine(J.Serialize(new{file=Path.GetFileName(file),presets=o.Materials.Select(m=>new{id=m.Unknown3,xml=m.TGIBlocks[m.MaterialBlock.ComplateXMLIndex].Instance,textures=m.MaterialBlock.ComplateOverrides.OfType<CatalogResource.CatalogResource.TC03_TGIIndex>().Select(v=>new{name=v.VariableName,key=m.TGIBlocks[v.TGIIndex].Instance}).ToArray()}).ToArray()}));
   }return;
  }
  if(a[0]=="model-info"){
   foreach(string file in Directory.GetFiles(a[1],"*.modl")){
    var r=Read(file);var rows=new List<object>();
    foreach(var entry in r.ChunkEntries){var lod=entry.RCOLBlock as MLOD;if(lod==null)continue;
     foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0)continue;var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);
      var tex=mat.Mtnf.SData.OfType<ElementTextureRef>().FirstOrDefault(p=>p.Field==FieldType.AlphaMap);
      ulong? key=null;if(tex!=null){int index=new GenericRCOLResource.ChunkReference(1,null,tex.Data).TGIBlockIndex;if(index>=0&&index<r.Resources.Count)key=r.Resources[index].Instance;}
      rows.Add(new{shader=mat.Shader.ToString(),alpha=key});
     }
    }Console.WriteLine(J.Serialize(new{file=Path.GetFileName(file),meshes=rows}));
   }return;
  }
  throw new ArgumentException(a[0]);
 }
}
