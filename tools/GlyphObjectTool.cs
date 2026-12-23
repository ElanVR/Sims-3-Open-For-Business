using System;using System.IO;using System.Collections.Generic;
using CatalogResource;using ObjKeyResource;
class GlyphObjectTool{
 static void Save(Stream s,string p){s.Position=0;using(var f=File.Create(p))s.CopyTo(f);}
 static void Main(string[] a){
  if(a[0]=="inspect"){var inspected=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));Console.WriteLine("{\"materials\":"+inspected.Materials.Count+",\"status\":"+(byte)inspected.CommonBlock.BuildBuyProductStatusFlags+"}");return;}
  var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  string script=null;foreach(var d in k.ComponentData)if(string.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase))script=((ObjKeyResource.ObjKeyResource.CDTString)d).Data;
  if(script!="Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph")throw new InvalidDataException("Only private purchase glyphs may be edited");
  o.Materials.Clear();o.CommonBlock.EnvironmentScore=0;o.CommonBlock.PngInstance=0;
  o.RoomCategoryFlags=0;o.FunctionCategoryFlags=0;o.FunctionSubCategoryFlags=0;if(o.Version>=0x1C)o.FunctionSubCategoryFlags2=0;o.RoomSubCategoryFlags=0;o.BuildCategoryFlags=0;
  var components=new List<ObjKeyResource.ObjKeyResource.ComponentElement>(k.Components);int position=0;
  for(int i=0;i<components.Count;i++)if(components[i].Element==ObjKeyResource.ObjKeyResource.Component.Model)position=i+1;
  foreach(var kind in new[]{ObjKeyResource.ObjKeyResource.Component.Animation,ObjKeyResource.ObjKeyResource.Component.Sacs})if(!components.Exists(c=>c.Element==kind))components.Insert(position++,new ObjKeyResource.ObjKeyResource.ComponentElement(1,null,kind));
  k.Components=new ObjKeyResource.ObjKeyResource.ComponentList(null,components);Save(o.Stream,a[0]);Save(k.Stream,a[1]);
 }
}
