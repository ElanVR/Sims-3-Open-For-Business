// Build dependency only. Clones the catalog and script binding; EA visuals and
// physical resources retain their installed native resource references.
using System;
using System.IO;
using System.Web.Script.Serialization;
using CatalogResource;
using ObjKeyResource;
class RestaurantCatalogTool
{
 static void Save(Stream stream,string file){stream.Position=0;using(FileStream f=File.Create(file))stream.CopyTo(f);}
 static void Main(string[] a)
 {
  var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  string label=a[3],stem="Elanvr.OpenForBusiness.Restaurant."+label;
  if(o.Version<0x16)o.Version=0x16;
  o.InstanceName="ElanvrOFBRestaurant"+label;
  o.CommonBlock.Name=stem+".Name";o.CommonBlock.Desc=stem+".Description";
  o.CommonBlock.NameGUID=Convert.ToUInt64(a[4],16);o.CommonBlock.DescGUID=Convert.ToUInt64(a[5],16);
  o.CommonBlock.Price=UInt32.Parse(a[7]);
  o.CommonBlock.BuildBuyProductStatusFlags=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ProductionProduct|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ObjProductMadeUsingNewEntryScheme;
  // These two flags exclude the opposite lot type. Restaurant objects support
  // both residential and community businesses.
  o.RoomCategoryFlags=(ObjectCatalogResource.RoomCategory)((uint)o.RoomCategoryFlags&~0x600u);
  if(label=="HostStand"){
   o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Decor;
   o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.DecorMisc;
   o.RoomCategoryFlags=ObjectCatalogResource.RoomCategory.Dining;
   o.RoomSubCategoryFlags=0;o.BuildCategoryFlags=0;
   if(o.Version>=0x1C)o.FunctionSubCategoryFlags2=0;
  }
  o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;
  o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[6],16);
  bool found=false;
  foreach(var d in k.ComponentData)if(String.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase)){
   ((ObjKeyResource.ObjKeyResource.CDTString)d).Data="Sims3.Gameplay.Objects.ElanvrBusiness.Restaurant"+label;found=true;
  }
  if(!found)throw new InvalidDataException("Native donor lacks ScriptClass");
  if(a.Length>8){o.Materials.Clear();o.CommonBlock.PngInstance=0;k.TGIBlocks[0].ResourceType=0x736884F1;k.TGIBlocks[0].ResourceGroup=0x18000001;k.TGIBlocks[0].Instance=Convert.ToUInt64(a[8],16);}
  Save(o.Stream,a[2]+".objd");Save(k.Stream,a[2]+".objk");
  Console.WriteLine(new JavaScriptSerializer().Serialize(new{name=o.InstanceName,price=o.CommonBlock.Price,function=(uint)o.FunctionCategoryFlags,subcategory=(ulong)o.FunctionSubCategoryFlags,rooms=(uint)o.RoomCategoryFlags,object_type=(uint)o.ObjectTypeFlags,placement=(uint)o.SlotPlacementFlags,wall=(uint)o.WallPlacementFlags,model_type=k.TGIBlocks[0].ResourceType,model_group=k.TGIBlocks[0].ResourceGroup,model_instance=k.TGIBlocks[0].Instance}));
 }
}
