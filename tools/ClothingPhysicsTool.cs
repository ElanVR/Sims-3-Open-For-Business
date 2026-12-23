// Native resource envelopes with private original-size route/placement data.
using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class ClothingPhysicsTool {
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Save(GenericRCOLResource r,string p){using(var s=r.Stream)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static FTPT.Area Rectangle(FTPT.Area basis,float[] b,uint name,uint flags){
  var a=new FTPT.Area(1,null,basis);a.Name=name;a.AreaTypeFlags=(FTPT.AreaType)flags;a.ClosedPolygon.Clear();
  foreach(var v in new[]{new[]{b[0],b[1]},new[]{b[0],b[3]},new[]{b[2],b[3]},new[]{b[2],b[1]}})a.ClosedPolygon.Add(new FTPT.PolygonPoint(1,null,v[0],v[1]));
  a.Lower=new FTPT.PolygonPoint(1,null,b[0],b[1]);a.Upper=new FTPT.PolygonPoint(1,null,b[2],b[3]);return a;
 }
 static void Main(string[] a){var r=Read(a[1]);ulong id=Convert.ToUInt64(a[3],16);
  if(a[0]=="footprint"){
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;var f=e.RCOLBlock as FTPT;if(f==null)continue;
    var basis=new FTPT.Area(1,null,f.FootprintAreas[0]);f.FootprintAreas.Clear();f.SlotAreas.Clear();
    string label=a[4];if(label=="ClothingParcel"||label=="ClothingStepStool")continue;
    bool booth=label.StartsWith("FittingBooth");var bounds=booth?new[]{-.51f,-.71f,.51f,.42f}:new[]{-.52f,-.28f,.52f,.28f};
    f.FootprintAreas.Add(Rectangle(basis,bounds,0x6DF0AFE0u,5));
    if(booth){
     // Author the original min-Z walls, then convert the whole footprint below.
     f.FootprintAreas.Add(Rectangle(basis,new[]{-.51f,-.71f,-.43f,.42f},0x909E52F6u,6));
     f.FootprintAreas.Add(Rectangle(basis,new[]{.43f,-.71f,.51f,.42f},0x909E52F7u,6));
     f.FootprintAreas.Add(Rectangle(basis,new[]{-.43f,.34f,.43f,.42f},0x909E52F8u,6));
    }else f.FootprintAreas.Add(Rectangle(basis,bounds,0x909E52F6u,6));
    // Same native front as the mesh/RIG; the opening is now at positive Z.
    foreach(var area in f.FootprintAreas){foreach(var v in area.ClosedPolygon){v.X=-v.X;v.Z=-v.Z;}float lx=area.Lower.X,lz=area.Lower.Z;area.Lower.X=-area.Upper.X;area.Lower.Z=-area.Upper.Z;area.Upper.X=-lx;area.Upper.Z=-lz;}
   }Save(r,a[2]);return;
  }
  if(a[0]=="slots"){
   object[] routes=(object[])new JavaScriptSerializer().DeserializeObject(File.ReadAllText(a[4]));
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;var s=e.RCOLBlock as RSLT;if(s==null)continue;
    var basis=new RSLT.Part(1,null,s.Routes[0]);s.Routes.Clear();s.RouteOffsets.Clear();s.Containers.Clear();s.ContainerOffsets.Clear();s.Effects.Clear();s.EffectOffsets.Clear();s.InverseKineticsTargets.Clear();s.InverseKineticsTargetOffsets.Clear();s.Cones.Clear();s.ConeOffsets.Clear();
    foreach(Dictionary<string,object> row in routes){var p=new RSLT.Part(1,null,basis);p.SlotName=Convert.ToUInt32(row["slot_hash"]);p.BoneName=Convert.ToUInt32(row["bone_hash"]);object[] m=(object[])row["matrix"];
     p.X.Rot1=Convert.ToSingle(m[0]);p.X.Rot2=Convert.ToSingle(m[1]);p.X.Rot3=Convert.ToSingle(m[2]);p.X.Pos=Convert.ToSingle(m[3]);
     p.Y.Rot1=Convert.ToSingle(m[4]);p.Y.Rot2=Convert.ToSingle(m[5]);p.Y.Rot3=Convert.ToSingle(m[6]);p.Y.Pos=Convert.ToSingle(m[7]);
     p.Z.Rot1=Convert.ToSingle(m[8]);p.Z.Rot2=Convert.ToSingle(m[9]);p.Z.Rot3=Convert.ToSingle(m[10]);p.Z.Pos=Convert.ToSingle(m[11]);s.Routes.Add(p);
    }
   }Save(r,a[2]);return;
  }
  if(a[0]=="proxy"){
   ulong body=Convert.ToUInt64(a[4],16),slots=Convert.ToUInt64(a[5],16);var rendered=Read(a[6]);MODL model=null;foreach(var e in rendered.ChunkEntries)if(e.RCOLBlock is MODL)model=(MODL)e.RCOLBlock;if(model==null)throw new InvalidDataException("Missing rendered bounds");
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0x18000001;var v=e.RCOLBlock as VPXY;if(v==null)continue;
    foreach(var k in v.TGIBlocks){if(k.ResourceType==0x8EAF13DE){k.Instance=id;k.ResourceGroup=0;}if(k.ResourceType==0xD3044521){k.Instance=slots;k.ResourceGroup=0;}if(k.ResourceType==0xD382BF57){k.Instance=body;k.ResourceGroup=0;}if(k.ResourceType==0x01661233||k.ResourceType==0x01D10F34){k.Instance=id;k.ResourceGroup=k.ResourceType==0x01661233?0x18000001u:0x18000000u;}}
    for(int i=v.Entries.Count-1;i>=0;i--){var entry=v.Entries[i] as VPXY.Entry01;if(entry!=null){uint t=v.TGIBlocks[entry.TGIIndex].ResourceType;if(t==0x03B4C61D||t==0x01D0E75D)v.Entries.RemoveAt(i);}}
    v.Bounds=model.Bounds;v.Modular=false;
   }Save(r,a[2]);return;
  }throw new ArgumentException(a[0]);
 }
}
