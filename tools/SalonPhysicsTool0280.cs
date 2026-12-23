// Native resource envelopes with private original-size route/placement data.
using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class SalonPhysicsTool0280 {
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
    float radius=Single.Parse(a[4],System.Globalization.CultureInfo.InvariantCulture);if(radius>0){var b=new[]{-radius,-radius,radius,radius};f.FootprintAreas.Add(Rectangle(basis,b,0x6DF0AFE0u,5));if(a.Length<6||a[5]!="walkable")f.FootprintAreas.Add(Rectangle(basis,b,0x909E52F6u,6));if(a.Length>6&&a[6]=="circle")foreach(var area in f.FootprintAreas){area.ClosedPolygon.Clear();for(int n=0;n<32;n++){double angle=-n*2*Math.PI/32;area.ClosedPolygon.Add(new FTPT.PolygonPoint(1,null,radius*(float)Math.Cos(angle),radius*(float)Math.Sin(angle)));}}}
   }Save(r,a[2]);return;
  }
  if(a[0]=="slots"){
   object[] routes=(object[])new JavaScriptSerializer().DeserializeObject(File.ReadAllText(a[4]));
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;var s=e.RCOLBlock as RSLT;if(s==null)continue;
    var basis=new RSLT.Part(1,null,s.Routes[0]);var sampleContainer=new RSLT.SlottedPart(1,null,s.Containers[0]);s.Routes.Clear();s.RouteOffsets.Clear();s.Containers.Clear();s.ContainerOffsets.Clear();s.Effects.Clear();s.EffectOffsets.Clear();s.InverseKineticsTargets.Clear();s.InverseKineticsTargetOffsets.Clear();s.Cones.Clear();s.ConeOffsets.Clear();
    foreach(Dictionary<string,object> row in routes){var p=new RSLT.Part(1,null,basis);p.SlotName=Convert.ToUInt32(row["slot_hash"]);p.BoneName=Convert.ToUInt32(row["bone_hash"]);object[] m=(object[])row["matrix"];
     p.X.Rot1=Convert.ToSingle(m[0]);p.X.Rot2=Convert.ToSingle(m[1]);p.X.Rot3=Convert.ToSingle(m[2]);p.X.Pos=Convert.ToSingle(m[3]);
     p.Y.Rot1=Convert.ToSingle(m[4]);p.Y.Rot2=Convert.ToSingle(m[5]);p.Y.Rot3=Convert.ToSingle(m[6]);p.Y.Pos=Convert.ToSingle(m[7]);
     p.Z.Rot1=Convert.ToSingle(m[8]);p.Z.Rot2=Convert.ToSingle(m[9]);p.Z.Rot3=Convert.ToSingle(m[10]);p.Z.Pos=Convert.ToSingle(m[11]);if(row.ContainsKey("container")&&(bool)row["container"]){var c=new RSLT.SlottedPart(1,null,sampleContainer);c.SlotName=p.SlotName;c.BoneName=p.BoneName;c.X=p.X;c.Y=p.Y;c.Z=p.Z;s.Containers.Add(c);}else s.Routes.Add(p);
    }
   }Save(r,a[2]);return;
  }
  if(a[0]=="proxy"){
   ulong body=Convert.ToUInt64(a[4],16),slots=Convert.ToUInt64(a[5],16);var rendered=Read(a[6]);MODL model=null;foreach(var e in rendered.ChunkEntries)if(e.RCOLBlock is MODL)model=(MODL)e.RCOLBlock;if(model==null)throw new InvalidDataException("Missing rendered bounds");
   foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0x18000001;var v=e.RCOLBlock as VPXY;if(v==null)continue;
    foreach(var k in v.TGIBlocks){if(k.ResourceType==0x8EAF13DE){k.Instance=id;k.ResourceGroup=0;}if(k.ResourceType==0xD3044521){k.Instance=slots;k.ResourceGroup=0;}if(k.ResourceType==0xD382BF57){k.Instance=body;k.ResourceGroup=0;}if(k.ResourceType==0x01661233||k.ResourceType==0x01D10F34){k.Instance=id;k.ResourceGroup=k.ResourceType==0x01661233?0x18000001u:0x18000000u;}}
    for(int i=v.Entries.Count-1;i>=0;i--){var entry=v.Entries[i] as VPXY.Entry01;if(entry!=null){uint t=v.TGIBlocks[entry.TGIIndex].ResourceType;if(t==0x03B4C61D||t==0x01D0E75D)v.Entries.RemoveAt(i);}}
    // The dresser's deprecated shape-footprint and high LOD table entries were
    // already removed above. Do not retain their donor keys or FTPTIndex.
    // Alias those now unused table slots to this object's real private FTPT;
    // live entry indexes keep their original order and native envelope layout.
    foreach(var k in v.TGIBlocks)if(k.ResourceType==0x03B4C61D||k.ResourceType==0x01D0E75D){k.ResourceType=0xD382BF57;k.ResourceGroup=0;k.Instance=body;}
    v.FTPTIndex=0;for(int i=0;i<v.TGIBlocks.Count;i++)if(v.TGIBlocks[i].ResourceType==0xD382BF57){v.FTPTIndex=i;break;}
    v.Bounds=model.Bounds;v.Modular=false;
   }Save(r,a[2]);return;
  }throw new ArgumentException(a[0]);
 }
}
