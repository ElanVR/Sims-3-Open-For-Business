// Build-time edits of private workbench resources only.
using System;using System.IO;using System.Linq;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;using CatalogResource;
class WorkshopRepairTool0355{
 static void Main(string[] a){
  if(a[0]=="flags"){var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));Console.WriteLine((uint)o.ObjectTypeFlags);return;}
  if(a[0]=="drag"){
   var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
   o.ObjectTypeFlags|=ObjectCatalogResource.ObjectType.LiveDraggingEnabled;
   using(var s=o.Stream)using(var f=File.Create(a[2])){s.Position=0;s.CopyTo(f);}return;
  }
  var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  var block=r.ChunkEntries.Single().RCOLBlock;
  var g=block as GEOM??new GEOM(1,null,new MemoryStream(block.AsBytes));
  foreach(var d in g.Mtnf.SData){
   if(d.Field==FieldType.Reflective){var v=(ElementFloat3)d;v.Data0=v.Data1=v.Data2=.091f;}
   if(d.Field==FieldType.reflectivity)((ElementFloat)d).Data=.091f;
   if(d.Field==FieldType.Shininess)((ElementFloat)d).Data=2f;
  }
  r.ChunkEntries.Single().RCOLBlock=g;
  using(var s=r.Stream)using(var f=File.Create(a[2])){s.Position=0;s.CopyTo(f);}
 }
}
