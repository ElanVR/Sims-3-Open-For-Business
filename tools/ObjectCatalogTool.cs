// Build-time reader/editor. s3pi is a separate local dependency, not bundled in the mod.
using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using CatalogResource;
using ObjKeyResource;
class ObjectCatalogTool
{
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
 static ObjectCatalogResource Read(string file){return new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(file)));}
 static object Info(ObjectCatalogResource o){List<object> t=new List<object>();foreach(var k in o.TGIBlocks)t.Add(new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance});return new{version=o.Version,name=o.Version>=0x16?o.InstanceName:o.CommonBlock.Name,common_name=o.CommonBlock.Name,common_desc=o.CommonBlock.Desc,common_version=o.CommonBlock.Version,name_guid=o.CommonBlock.NameGUID,desc_guid=o.CommonBlock.DescGUID,price=o.CommonBlock.Price,status=(byte)o.CommonBlock.BuildBuyProductStatusFlags,png=o.CommonBlock.PngInstance,rooms=(uint)o.RoomCategoryFlags,function=(uint)o.FunctionCategoryFlags,subcategory=(ulong)o.FunctionSubCategoryFlags,objk_index=o.OBJKIndex,tgi=t,placement=(uint)o.SlotPlacementFlags,wall=(uint)o.WallPlacementFlags,object_type=(uint)o.ObjectTypeFlags};}
 static object KeyInfo(ObjKeyResource.ObjKeyResource k){var components=new List<object>();foreach(var c in k.Components)components.Add(new{name=c.Element.ToString(),id=(uint)c.Element});string script=null;foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))script=((ObjKeyResource.ObjKeyResource.CDTString)d).Data;var keys=new List<object>();foreach(var t in k.TGIBlocks)keys.Add(new{type=t.ResourceType,group=t.ResourceGroup,instance=t.Instance});return new{components=components,script_class=script,tgi=keys};}
 static void EnableNativeAnimation(ObjKeyResource.ObjKeyResource k){
  // The static register/sign donors omit both engine components. Native
  // animated objects (LitterBoxUber, dishwasher, pencil) include Animation
  // and Sacs after Model; skeletal CLIP tracks need that capability.
  var list=new List<ObjKeyResource.ObjKeyResource.ComponentElement>(k.Components);int position=0;
  for(int i=0;i<list.Count;i++)if(list[i].Element==ObjKeyResource.ObjKeyResource.Component.Model)position=i+1;
  foreach(var kind in new[]{ObjKeyResource.ObjKeyResource.Component.Animation,ObjKeyResource.ObjKeyResource.Component.Sacs}){
   if(list.Exists(c=>c.Element==kind))continue;
   list.Insert(position++,new ObjKeyResource.ObjKeyResource.ComponentElement(1,null,kind));
  }
  k.Components=new ObjKeyResource.ObjKeyResource.ComponentList(null,list);
 }
 static void Save(Stream s,string file){s.Position=0;using(FileStream f=File.Create(file))s.CopyTo(f);}
 static void Main(string[] a)
 {
  if(a[0]=="inspect"){foreach(string p in Directory.GetFiles(a[1],"*.objd")){try{Console.WriteLine(Json.Serialize(new{file=p,data=Info(Read(p))}));}catch(Exception ex){Console.Error.WriteLine(p+": "+ex.Message);}}return;}
  if(a[0]=="dump"){Console.WriteLine(Read(a[1]).Value);return;}
  if(a[0]=="key"){var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));Console.WriteLine(k.Value);return;}
  if(a[0]=="keyinfo"){var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));Console.WriteLine(Json.Serialize(KeyInfo(k)));return;}
  if(a[0]=="enableanimation"){
   var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));bool allowed=false;
   foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase)){string script=((ObjKeyResource.ObjKeyResource.CDTString)d).Data;allowed=script=="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister"||script=="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp";}
   if(!allowed)throw new InvalidDataException("Animation upgrade is limited to trade register/accessories");
   EnableNativeAnimation(k);Save(k.Stream,a[2]);Console.WriteLine(Json.Serialize(KeyInfo(k)));return;
  }
  if(a[0]=="signclone"||a[0]=="openclone"||a[0]=="bagclone"){
   bool business=a[0]=="openclone";
   var o=Read(a[1]);var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   if(o.Version<0x16)o.Version=0x16;
   o.InstanceName=a[4];o.CommonBlock.NameGUID=Convert.ToUInt64(a[5],16);o.CommonBlock.DescGUID=Convert.ToUInt64(a[6],16);o.CommonBlock.Price=business?20u:0u;
   // The wall clones retain native painting placement, without its recolor
   // presets overriding the original TS2 sign textures.
   if(business||a[4].EndsWith("Wall")){o.Materials.Clear();o.CommonBlock.EnvironmentScore=0;o.CommonBlock.PngInstance=0;}
   o.CommonBlock.Name=business?"Elanvr.OpenForBusiness.OpenClosedSign.Name":"Elanvr.OpenForBusiness.RestockSign.Name";o.CommonBlock.Desc=business?"Elanvr.OpenForBusiness.OpenClosedSign.Description":"Elanvr.OpenForBusiness.RestockSign.Description";
   o.CommonBlock.BuildBuyProductStatusFlags=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ProductionProduct|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ObjProductMadeUsingNewEntryScheme;
   if(business){o.CommonBlock.BuildBuyProductStatusFlags|=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog;o.RoomCategoryFlags=ObjectCatalogResource.RoomCategory.Study|ObjectCatalogResource.RoomCategory.Living|ObjectCatalogResource.RoomCategory.Dining;o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Decor;o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.DecorMisc|ObjectCatalogResource.FunctionSubCategory.DecorWallArt;if(o.Version>=0x1C)o.FunctionSubCategoryFlags2=0;o.RoomSubCategoryFlags=0;o.BuildCategoryFlags=0;o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.None;
    // Native wall decoration: wall at the tile's min-Z edge, not a floor
    // placement with only OnWall set. Same flags as SculptureWallMountedFish.
    o.WallPlacementFlags=(ObjectCatalogResource.WallPlacement)0xCC02;o.ObjectTypeFlags=ObjectCatalogResource.ObjectType.HideWhenWallDown;}
   if(a[4].EndsWith("Shelf")||a[4].EndsWith("Counter"))o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.Small|ObjectCatalogResource.SlotPlacement.Decorative;
   if(a[4].EndsWith("Wall")){o.ObjectTypeFlags|=ObjectCatalogResource.ObjectType.HideWhenWallDown;o.WallPlacementFlags=(ObjectCatalogResource.WallPlacement)0xCC02;o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.None;}
   if(a[4].EndsWith("Ceiling"))o.ObjectTypeFlags|=ObjectCatalogResource.ObjectType.ElevationFromCeiling;
   o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[7],16);
   foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))((ObjKeyResource.ObjKeyResource.CDTString)d).Data=business?"Sims3.Gameplay.Objects.ElanvrBusiness.OpenClosedSign":"Sims3.Gameplay.Objects.ElanvrBusiness.RestockSign";
    if(a[0]=="bagclone"){
     o.CommonBlock.Name="Elanvr.OpenForBusiness.CustomerBag.Name";o.CommonBlock.Desc="Elanvr.OpenForBusiness.CustomerBag.Description";
     o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.None;o.WallPlacementFlags=0;o.ObjectTypeFlags=0;
     foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))((ObjKeyResource.ObjKeyResource.CDTString)d).Data=a.Length>9?a[9]:"Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag";
     if(a.Length>9&&a[9]=="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp")EnableNativeAnimation(k);
    }
    k.TGIBlocks[0].ResourceGroup=0x18000001;k.TGIBlocks[0].Instance=Convert.ToUInt64(a[8],16);
   Save(o.Stream,a[3]+".objd");Save(k.Stream,a[3]+".objk");Console.WriteLine(Json.Serialize(Info(Read(a[3]+".objd"))));return;
  }
  if(a[0]=="awardclone"){
   var o=Read(a[1]);var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   if(o.Version>=0x16)o.InstanceName="ElanvrOFBBestBusinessAward";o.CommonBlock.Name="Elanvr.OpenForBusiness.BusinessAward.Name";o.CommonBlock.Desc="Elanvr.OpenForBusiness.BusinessAward.Description";
   o.CommonBlock.NameGUID=Convert.ToUInt64(a[4],16);o.CommonBlock.DescGUID=Convert.ToUInt64(a[5],16);o.CommonBlock.Price=0;
   o.CommonBlock.BuildBuyProductStatusFlags=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ProductionProduct|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ObjProductMadeUsingNewEntryScheme;
   o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[6],16);
   foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))((ObjKeyResource.ObjKeyResource.CDTString)d).Data="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAward";
   Save(o.Stream,a[3]+".objd");Save(k.Stream,a[3]+".objk");Console.WriteLine(Json.Serialize(Info(o)));return;
  }
  if(a[0]=="clone"){
   var o=Read(a[1]);var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[2])));
   o.InstanceName="ElanvrOpenForBusinessRegister";o.CommonBlock.NameGUID=Convert.ToUInt64(a[4],16);o.CommonBlock.DescGUID=Convert.ToUInt64(a[5],16);o.CommonBlock.Price=750;
   o.CommonBlock.Name="Elanvr.OpenForBusiness.CashRegister.Name";o.CommonBlock.Desc="Elanvr.OpenForBusiness.CashRegister.Description";
   // Keep the production/new-entry flags used by visible native buy objects.
   // ShippingProduct is a different native publication state, not a synonym.
   o.CommonBlock.BuildBuyProductStatusFlags=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ProductionProduct|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ObjProductMadeUsingNewEntryScheme;
   // Community/Residential are exclusive-use restrictions. BuyController rejects
   // Community (0x200) on homes and Residential (0x400) on community lots.
   // Set neither restriction so the register is available on both lot types.
   o.RoomCategoryFlags=ObjectCatalogResource.RoomCategory.Study;
   o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Electronics;o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.ElectronicsMisc;
   if(o.Version>=0x1C)o.FunctionSubCategoryFlags2=0;o.RoomSubCategoryFlags=0;o.BuildCategoryFlags=0;
   o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[6],16);
   bool found=false;foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase)){((ObjKeyResource.ObjKeyResource.CDTString)d).Data="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister";found=true;}
   if(!found)throw new InvalidDataException("Source register has no ScriptClass");
   if(a.Length>7){o.Materials.Clear();o.CommonBlock.PngInstance=0;k.TGIBlocks[0].ResourceGroup=0x18000001;k.TGIBlocks[0].Instance=Convert.ToUInt64(a[7],16);EnableNativeAnimation(k);}
   Directory.CreateDirectory(a[3]);Save(o.Stream,Path.Combine(a[3],"BusinessRegister.objd"));Save(k.Stream,Path.Combine(a[3],"BusinessRegister.objk"));
   Console.WriteLine(Json.Serialize(Info(Read(Path.Combine(a[3],"BusinessRegister.objd")))));return;
  }
  throw new ArgumentException("Unknown command");
 }
}
