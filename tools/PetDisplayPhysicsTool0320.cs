// New two-tile pet display envelope; does not modify existing footprint tools.
using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class PetDisplayPhysicsTool0320{
 static void Main(string[] a){
  if(a[0]=="inspect"){
   var read=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[1])));var rows=new List<object>();
   foreach(var e in read.ChunkEntries){var f=e.RCOLBlock as FTPT;if(f==null)continue;foreach(var x in f.FootprintAreas){var points=new List<object>();foreach(var p in x.ClosedPolygon)points.Add(new[]{p.X,p.Z});rows.Add(new{name=x.Name,flags=(uint)x.AreaTypeFlags,lower=new[]{x.Lower.X,x.Lower.Z},upper=new[]{x.Upper.X,x.Upper.Z},polygon=points});}}
   Console.WriteLine(new JavaScriptSerializer().Serialize(rows));return;
  }
  var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));ulong id=Convert.ToUInt64(a[2],16);
  foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;var f=e.RCOLBlock as FTPT;if(f==null)continue;var basis=new FTPT.Area(1,null,f.FootprintAreas[0]);f.FootprintAreas.Clear();f.SlotAreas.Clear();
   foreach(var kind in new uint[]{5,6}){var p=new FTPT.Area(1,null,basis);p.Name=kind==5?0x6DF0AFE0u:0x909E52F6u;p.AreaTypeFlags=(FTPT.AreaType)kind;p.ClosedPolygon.Clear();
    foreach(var xy in new[]{new[]{-.49f,-.49f},new[]{-.49f,1.49f},new[]{.49f,1.49f},new[]{.49f,-.49f}})p.ClosedPolygon.Add(new FTPT.PolygonPoint(1,null,xy[0],xy[1]));p.Lower=new FTPT.PolygonPoint(1,null,-.49f,-.49f);p.Upper=new FTPT.PolygonPoint(1,null,.49f,1.49f);f.FootprintAreas.Add(p);}
  }using(var s=r.Stream)using(var f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}
 }
}
