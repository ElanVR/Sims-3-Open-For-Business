// 0.40.10: adds a visibility state to one mesh of a model, the way native objects hide a part ("empty", "LaptopOnly").
// usage: GeometryStateTool0410 <in> <out> <vertex count of the mesh> <kept primitives> <reduced state hash, hex> <full state hash, hex>
using System;using System.IO;using System.Linq;
using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class GeometryStateTool0410
{
 static int Main(string[] a)
 {
  GenericRCOLResource r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));int vertices=int.Parse(a[2]),kept=int.Parse(a[3]),done=0;uint name=Convert.ToUInt32(a[4],16);
  foreach(var chunk in r.ChunkEntries){MLOD lod=chunk.RCOLBlock as MLOD;if(lod==null)continue;
   foreach(var mesh in lod.Meshes)if(mesh.VertexCount==vertices){
    if(mesh.GeometryStates.Count!=0)throw new Exception("The mesh already has states");
    mesh.GeometryStates.Add(new MLOD.GeometryState(1,null,name,0,0,kept==0?0:vertices,kept));
    mesh.GeometryStates.Add(new MLOD.GeometryState(1,null,Convert.ToUInt32(a[5],16),0,0,vertices,mesh.PrimitiveCount));done++;
   }
  }
  if(done!=1)throw new Exception("Expected one mesh, found "+done);
  using(Stream s=r.Stream)using(Stream f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}
  return 0;
 }
}
