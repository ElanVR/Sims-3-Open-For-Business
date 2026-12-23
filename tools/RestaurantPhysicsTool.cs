using System;using System.IO;using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class RestaurantPhysicsTool
{
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Save(GenericRCOLResource r,string p){using(var s=r.Stream)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static void Main(string[] a){var r=Read(a[1]);ulong id=Convert.ToUInt64(a[3],16);
  if(a[0]=="inspect-footprint"){
   var areas=new System.Collections.Generic.List<object>();var slots=new System.Collections.Generic.List<object>();
   foreach(var e in r.ChunkEntries){FTPT f=e.RCOLBlock as FTPT;if(f==null)continue;foreach(var area in f.FootprintAreas)areas.Add(new{lower=new[]{area.Lower.X,area.Lower.Z},upper=new[]{area.Upper.X,area.Upper.Z},points=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(area.ClosedPolygon,p=>new[]{p.X,p.Z}))});foreach(var area in f.SlotAreas)slots.Add(new{lower=new[]{area.Lower.X,area.Lower.Z},upper=new[]{area.Upper.X,area.Upper.Z},points=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(area.ClosedPolygon,p=>new[]{p.X,p.Z}))});}
   Console.WriteLine(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{body=areas,slots=slots}));return;
  }
  if(a[0]=="footprint"){
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;FTPT f=e.RCOLBlock as FTPT;if(f==null)continue;
    // Widen body only. Cooking/oven route reservations remain at the native bay.
    if(a[4]=="Stove")foreach(var area in f.FootprintAreas){foreach(var p in area.ClosedPolygon)p.X=p.X*2+.5f;area.Lower.X=area.Lower.X*2+.5f;area.Upper.X=area.Upper.X*2+.5f;}
   }Save(r,a[2]);return;
  }
  if(a[0]=="proxy"){
   ulong rig=Convert.ToUInt64(a[4],16);int footprint=0;
   var rendered=Read(a[a.Length-1]);MODL model=null;foreach(var e in rendered.ChunkEntries)if(e.RCOLBlock is MODL)model=(MODL)e.RCOLBlock;if(model==null)throw new InvalidDataException("Missing rendered bounds");
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0x18000001;VPXY v=e.RCOLBlock as VPXY;if(v==null)continue;
    foreach(var k in v.TGIBlocks){if(k.ResourceType==0x8EAF13DE){k.Instance=rig;k.ResourceGroup=0;}if(k.ResourceType==0x01661233||k.ResourceType==0x01D10F34){k.Instance=id;k.ResourceGroup=k.ResourceType==0x01661233?0x18000001u:0x18000000u;}if(k.ResourceType==0xD382BF57){k.Instance=Convert.ToUInt64(a[5+footprint++],16);k.ResourceGroup=0;}}
    v.Bounds=model.Bounds;for(int i=v.Entries.Count-1;i>=0;i--){var entry=v.Entries[i] as VPXY.Entry01;if(entry!=null&&v.TGIBlocks[entry.TGIIndex].ResourceType==0x03B4C61D)v.Entries.RemoveAt(i);}
   }Save(r,a[2]);return;
  }throw new ArgumentException(a[0]);
 }
}
