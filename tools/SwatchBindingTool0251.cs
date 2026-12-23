// Inspect and repair native compositor bindings without changing geometry.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;using CatalogResource;
class SwatchBindingTool0251 {
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=80000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static object Key(IResourceKey k){return new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance};}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Save(Stream s,string p){using(s)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static object Model(GenericRCOLResource r){return new{materials=r.ChunkEntries.Select((e,n)=>new{e,n}).Where(v=>v.e.RCOLBlock is MATD).Select(v=>new{index=v.n,name=((MATD)v.e.RCOLBlock).MaterialNameHash,shader=((MATD)v.e.RCOLBlock).Shader.ToString(),maps=((MATD)v.e.RCOLBlock).Mtnf.SData.OfType<ElementTextureRef>().Select(t=>new{field=t.Field.ToString(),key=Key(GenericRCOLResource.ChunkReference.GetKey(r,t.Data))}).ToArray()}).ToArray()};}
 static object Catalog(ObjectCatalogResource o){return new{presets=o.Materials.Select(m=>new{id=m.Unknown3,name=m.MaterialBlock.Name,xml=Key(m.TGIBlocks[m.MaterialBlock.ComplateXMLIndex]),strings=m.MaterialBlock.ComplateOverrides.OfType<CatalogResource.CatalogResource.TC01_String>().ToDictionary(v=>v.VariableName,v=>v.Data),textures=m.MaterialBlock.ComplateOverrides.OfType<CatalogResource.CatalogResource.TC03_TGIIndex>().ToDictionary(v=>v.VariableName,v=>Key(m.TGIBlocks[v.TGIIndex]))}).ToArray()};}
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in(object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(x=>(string)x).ToArray());return;}
  if(a[0]=="catalog-info"){Console.WriteLine(J.Serialize(Catalog(new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1]))))));return;}
  if(a[0]=="model-info"){Console.WriteLine(J.Serialize(Model(Read(a[1]))));return;}
  if(a[0]=="catalog"){
   var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));var original=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
   foreach(var m in o.Materials){if(m.MaterialBlock.ComplateOverrides.Any(v=>v.VariableName=="daeFileName"))throw new InvalidDataException("Already bound");m.MaterialBlock.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC01_String(1,null,0,"daeFileName",a[3]));}
   Save(o.Stream,a[2]);var check=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   foreach(var m in check.Materials){var added=m.MaterialBlock.ComplateOverrides.Single(v=>v.VariableName=="daeFileName");m.MaterialBlock.ComplateOverrides.Remove(added);}
   using(var s=check.Stream)using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);if(!m.ToArray().SequenceEqual(File.ReadAllBytes(a[1])))throw new InvalidDataException("Catalog changed beyond daeFileName");}
   Console.WriteLine(J.Serialize(new{file=a[2],presets=o.Materials.Count}));return;
  }
  if(a[0]=="model"){
   var r=Read(a[1]);var baseline=Read(a[1]);var rows=(object[])J.DeserializeObject(File.ReadAllText(a[3]));int changed=0;
   foreach(Dictionary<string,object> row in rows){int index=Convert.ToInt32(row["material"]);var mat=(MATD)r.ChunkEntries[index].RCOLBlock;
    foreach(string field in new[]{"DiffuseMap","SpecularMap"}.Where(f=>row.ContainsKey(f))){
     var original=mat.Mtnf.SData.OfType<ElementTextureRef>().Single(t=>t.Field.ToString()==field);int pos=mat.Mtnf.SData.IndexOf(original);var k=(Dictionary<string,object>)row[field];int refIndex=r.Resources.Count;
     r.Resources.Add(new TGIBlock(1,null,"ITG",0x033a1435,Convert.ToUInt32(k["group"]),Convert.ToUInt64((string)k["instance"],16)));
     mat.Mtnf.SData[pos]=new ElementTextureRef(1,null,original.Field,new GenericRCOLResource.ChunkReference(1,null,0x30000000u+(uint)refIndex+1));
    }changed++;
   }
   Save(r.Stream,a[2]);var actual=Read(a[2]);int preserved=0;
   for(int i=0;i<baseline.ChunkEntries.Count;i++){
    var x=baseline.ChunkEntries[i].RCOLBlock;var y=actual.ChunkEntries[i].RCOLBlock;
    if(rows.Cast<Dictionary<string,object>>().Any(v=>Convert.ToInt32(v["material"])==i)){
     var xm=(MATD)x;var ym=(MATD)y;foreach(var t in xm.Mtnf.SData.OfType<ElementTextureRef>().Where(v=>v.Field==FieldType.DiffuseMap||v.Field==FieldType.SpecularMap).ToArray()){int n=ym.Mtnf.SData.ToList().FindIndex(v=>v.Field==t.Field);ym.Mtnf.SData[n]=new ElementTextureRef(1,null,t.Field,new GenericRCOLResource.ChunkReference(1,null,t.Data));}
    }
    if(!Bytes(x).SequenceEqual(Bytes(y)))throw new InvalidDataException("Unrelated chunk/material change: "+i);preserved++;
   }
   Console.WriteLine(J.Serialize(new{file=a[2],changed_materials=changed,protected_chunks=preserved}));return;
  }
  throw new ArgumentException(a[0]);
 }
}
