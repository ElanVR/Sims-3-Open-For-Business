// Read native FTPT/VPXY chunks independently of the Python transformation.
using System;using System.IO;using System.Linq;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class ClothingFrameProbe0267{
 static int Checks;static readonly JavaScriptSerializer J=new JavaScriptSerializer();
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static void Check(bool v,string message){Checks++;if(!v)throw new InvalidDataException(message);}
 static bool Close(float a,float b){return Math.Abs(a-b)<.00001;}
 static void Bounds(BoundingBox a,BoundingBox b){Check(Close(b.Min.X,-a.Max.X)&&Close(b.Max.X,-a.Min.X)&&Close(b.Min.Z,-a.Max.Z)&&Close(b.Max.Z,-a.Min.Z)&&Close(a.Min.Y,b.Min.Y)&&Close(a.Max.Y,b.Max.Y),"Visual proxy bounds must rotate with mesh");}
 static void Main(string[] args){foreach(object[] pair in(object[])J.DeserializeObject(File.ReadAllText(args[0]))){var a=Read((string)pair[0]);var b=Read((string)pair[1]);Check(a.ChunkEntries.Count==b.ChunkEntries.Count,"Chunk count");for(int n=0;n<a.ChunkEntries.Count;n++){var f=a.ChunkEntries[n].RCOLBlock as FTPT;var g=b.ChunkEntries[n].RCOLBlock as FTPT;if(f!=null){Check(f.FootprintAreas.Count==g.FootprintAreas.Count&&f.SlotAreas.Count==g.SlotAreas.Count,"Physical area counts");var aa=f.FootprintAreas.Concat(f.SlotAreas).ToArray();var bb=g.FootprintAreas.Concat(g.SlotAreas).ToArray();for(int i=0;i<aa.Length;i++){Check(aa[i].Name==bb[i].Name&&aa[i].AreaTypeFlags==bb[i].AreaTypeFlags,"Physical area identity/flags");Check(aa[i].ClosedPolygon.Count==bb[i].ClosedPolygon.Count,"Polygon count");for(int v=0;v<aa[i].ClosedPolygon.Count;v++)Check(Close(bb[i].ClosedPolygon[v].X,-aa[i].ClosedPolygon[v].X)&&Close(bb[i].ClosedPolygon[v].Z,-aa[i].ClosedPolygon[v].Z),"Collision and placement polygons rotate with opening");Check(Close(bb[i].Lower.X,-aa[i].Upper.X)&&Close(bb[i].Upper.X,-aa[i].Lower.X)&&Close(bb[i].Lower.Z,-aa[i].Upper.Z)&&Close(bb[i].Upper.Z,-aa[i].Lower.Z),"Physical bounds");}}
 var x=a.ChunkEntries[n].RCOLBlock as VPXY;var y=b.ChunkEntries[n].RCOLBlock as VPXY;if(x!=null){Bounds(x.Bounds,y.Bounds);Check(x.TGIBlocks.Select(t=>t.ToString()).SequenceEqual(y.TGIBlocks.Select(t=>t.ToString())),"Proxy TGI targets remain unchanged");}}
 }Console.WriteLine(J.Serialize(new{status="PASS",checks=Checks,native_game_executed=false}));}
}
