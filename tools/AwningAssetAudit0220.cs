using System;using System.IO;using System.Linq;using System.Web.Script.Serialization;using CatalogResource;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class AwningAssetAudit0220{
 static byte[] Bytes(Stream s){using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Main(string[] a){
  var j=new JavaScriptSerializer();foreach(object[] row in(object[])j.DeserializeObject(File.ReadAllText(a[0]))){
   string mode=(string)row[0],source=(string)row[1];
   if(mode=="catalog"){
    var old=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(source)));var before=old.CommonBlock.BuildBuyProductStatusFlags;old.CommonBlock.BuildBuyProductStatusFlags&=~CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog;
    if(!Bytes(old.Stream).SequenceEqual(File.ReadAllBytes((string)row[2])))throw new Exception("Changes beyond the catalog flag: "+source);
    if(old.CommonBlock.NameGUID==0||old.CommonBlock.DescGUID==0)throw new Exception("Missing name/description");
    Console.WriteLine(j.Serialize(new{mode=mode,file=source,presets=old.Materials.Count,onlyCatalogBitChanged=true}));
   }else{
    var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(source)));var ids=r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MODL>().SelectMany(m=>m.Entries).Select(e=>(uint)e.Id).ToArray();
    if(ids.Any(v=>v>=0x10000))throw new Exception("Active donor shadow LOD: "+source);
    var textures=r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MLOD>().SelectMany(m=>m.Meshes).Where(m=>m.VertexCount>0).Select(m=>(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,m.MaterialIndex)).SelectMany(mat=>mat.Mtnf.SData.OfType<ElementTextureRef>()).Select(t=>GenericRCOLResource.ChunkReference.GetKey(r,t.Data)).Where(k=>k!=null).Select(k=>new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance}).ToArray();
    Console.WriteLine(j.Serialize(new{mode=mode,file=source,activeLods=ids,usedTextures=textures,unusedDonorShadowRefsAllowed=true}));
   }
  }
 }
}
