// Private rectangular footprints. Routes remain in the original CRES frame.
using System;using System.IO;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class WorkbenchPhysicsTool0350
{
 static void Main(string[] a)
 {
  var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));ulong id=Convert.ToUInt64(a[2],16);var culture=System.Globalization.CultureInfo.InvariantCulture;float[] b=new float[4];for(int i=0;i<4;i++)b[i]=Single.Parse(a[3+i],culture);
  if(b[0]>=b[2]||b[1]>=b[3])throw new InvalidDataException("Invalid bounds");
  foreach(var e in r.ChunkEntries){e.TGIBlock.Instance=id;e.TGIBlock.ResourceGroup=0;var f=e.RCOLBlock as FTPT;if(f==null)continue;var basis=new FTPT.Area(1,null,f.FootprintAreas[0]);f.FootprintAreas.Clear();f.SlotAreas.Clear();
   for(int i=0;i<2;i++){var p=new FTPT.Area(1,null,basis);p.Name=i==0?0x6DF0AFE0u:0x909E52F6u;p.AreaTypeFlags=(FTPT.AreaType)(i==0?5:6);p.ClosedPolygon.Clear();foreach(var v in new[]{new[]{b[0],b[1]},new[]{b[0],b[3]},new[]{b[2],b[3]},new[]{b[2],b[1]}})p.ClosedPolygon.Add(new FTPT.PolygonPoint(1,null,v[0],v[1]));p.Lower=new FTPT.PolygonPoint(1,null,b[0],b[1]);p.Upper=new FTPT.PolygonPoint(1,null,b[2],b[3]);f.FootprintAreas.Add(p);}
  }
  using(var s=r.Stream)using(var output=File.Create(a[1])){s.Position=0;s.CopyTo(output);}
 }
}
