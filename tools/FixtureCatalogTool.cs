// Private clothing catalog bindings. Build tool only; native presets and
// thumbnail keys are removed so they cannot replace original TS2 materials.
using System;using System.IO;using System.Collections.Generic;
using CatalogResource;using ObjKeyResource;
class FixtureCatalogTool {
 static void Save(Stream s,string p){s.Position=0;using(var f=File.Create(p))s.CopyTo(f);}
 static void Main(string[] a){
  var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  string label=a[3],stem="Elanvr.OpenForBusiness.Commercial."+label;
  if(o.Version<0x16)o.Version=0x16;
  o.InstanceName="ElanvrOFB"+label;o.CommonBlock.Name=stem+".Name";o.CommonBlock.Desc=stem+".Description";
  o.CommonBlock.NameGUID=Convert.ToUInt64(a[4],16);o.CommonBlock.DescGUID=Convert.ToUInt64(a[5],16);o.CommonBlock.Price=UInt32.Parse(a[7]);
  o.Materials.Clear();o.CommonBlock.PngInstance=0;o.CommonBlock.EnvironmentScore=0;
  o.CommonBlock.BuildBuyProductStatusFlags=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ProductionProduct|CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ObjProductMadeUsingNewEntryScheme;
  bool catalog=a[11]=="catalog";
  if(catalog)o.CommonBlock.BuildBuyProductStatusFlags|=CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog;
  // Dresser donor: Storage > Dressers, available on either lot type.
  o.RoomCategoryFlags=(ObjectCatalogResource.RoomCategory)64;
  o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Decor;
  o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.DecorMisc;
  if(!catalog){o.RoomCategoryFlags=0;o.FunctionCategoryFlags=0;o.FunctionSubCategoryFlags=0;}
  o.RoomSubCategoryFlags=0;o.BuildCategoryFlags=0;if(o.Version>=0x1C)o.FunctionSubCategoryFlags2=0;
  o.ObjectTypeFlags=0;o.WallPlacementFlags=0;o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.None;
  if(label=="StockStackCube")o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.Large;
  if(a[10]=="tray")o.SlotPlacementFlags=ObjectCatalogResource.SlotPlacement.Small;
  if(a[10]=="display"){o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Surfaces;o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.SurfacesDisplays;}
  if(a[10]=="counter"){o.FunctionCategoryFlags=ObjectCatalogResource.FunctionCategory.Surfaces;o.FunctionSubCategoryFlags=ObjectCatalogResource.FunctionSubCategory.SurfacesCounters;}
  if(a[10]=="wall"){o.WallPlacementFlags=(ObjectCatalogResource.WallPlacement)0xCC02;o.ObjectTypeFlags=ObjectCatalogResource.ObjectType.HideWhenWallDown;o.FunctionSubCategoryFlags|=ObjectCatalogResource.FunctionSubCategory.DecorWallArt;}
  o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[6],16);
  bool found=false;foreach(var d in k.ComponentData)if(String.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase)){((ObjKeyResource.ObjKeyResource.CDTString)d).Data="Sims3.Gameplay.Objects.ElanvrBusiness."+a[9];found=true;}
  if(!found)throw new InvalidDataException("Missing donor ScriptClass");
  var components=new List<ObjKeyResource.ObjKeyResource.ComponentElement>(k.Components);int position=0;
  for(int i=0;i<components.Count;i++)if(components[i].Element==ObjKeyResource.ObjKeyResource.Component.Model)position=i+1;
  foreach(var kind in new[]{ObjKeyResource.ObjKeyResource.Component.Animation,ObjKeyResource.ObjKeyResource.Component.Sacs})if(!components.Exists(c=>c.Element==kind))components.Insert(position++,new ObjKeyResource.ObjKeyResource.ComponentElement(1,null,kind));
  k.Components=new ObjKeyResource.ObjKeyResource.ComponentList(null,components);
  k.TGIBlocks[0].ResourceType=0x736884F1;k.TGIBlocks[0].ResourceGroup=0x18000001;k.TGIBlocks[0].Instance=Convert.ToUInt64(a[8],16);
  Save(o.Stream,a[2]+".objd");Save(k.Stream,a[2]+".objk");
 }
}
