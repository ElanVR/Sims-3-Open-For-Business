// Build-time native CAS mesh schema; no dependency is added to the game DLL.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class WorkbenchCasMeshProbe0350
{
 static object Key(TGIBlock k){return new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance.ToString("X16")};}
 static object Geometry(GEOM g){return new{vertices=g.VertexData.Select(v=>new{position=Position(v,GEOM.UsageType.Position),normal=Position(v,GEOM.UsageType.Normal),tangent=Position(v,GEOM.UsageType.TangentNormal),uv=UV(v),joints=((GEOM.BoneAssignmentElement)v.Vertex[GEOM.UsageType.BoneAssignment]).ID,weights=Weights(v)}).ToArray(),faces=g.Faces.Select(f=>new[]{f.VertexDataIndex0,f.VertexDataIndex1,f.VertexDataIndex2}).ToArray()};}
 static float[] Position(GEOM.VertexDataElement v,GEOM.UsageType type){var e=(GEOM.PositionElement)v.Vertex[type];return new[]{e.X,e.Y,e.Z};}static float[] UV(GEOM.VertexDataElement v){var e=(GEOM.UVElement)v.Vertex[GEOM.UsageType.UV];return new[]{e.U,e.V};}static float[] Weights(GEOM.VertexDataElement v){var e=(GEOM.WeightsElement)v.Vertex[GEOM.UsageType.Weights];return new[]{e.W1,e.W2,e.W3,e.W4};}
 static void Main(string[] args){bool full=args.Contains("--geometry");var rows=new List<object>();foreach(string path in args.Where(p=>p!="--geometry")){var resource=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(path)));var chunks=new List<object>();foreach(var entry in resource.ChunkEntries){var block=entry.RCOLBlock;
   if(block.Tag=="VPXY"){var v=block as VPXY;chunks.Add(new{tag=v.Tag,keys=v.TGIBlocks.Select(Key).ToArray(),entries=v.Entries.Select(e=>e.Value).ToArray(),bounds=v.Bounds.Value});}
   else if(block.Tag=="GEOM"){var g=block as GEOM??new GEOM(1,null,new MemoryStream(block.AsBytes));chunks.Add(new{tag=g.Tag,shader=g.Shader.ToString(),vertices=g.VertexData.Count,faces=g.Faces.Count,formats=g.VertexFormats.Select(f=>f.Usage.ToString()).ToArray(),bones=g.BoneHashes.ToArray(),skinIndex=g.SkinIndex,keys=g.TGIBlocks.Select(Key).ToArray(),material=g.Mtnf==null?null:g.Mtnf.SData.Select(d=>d.ToString()).ToArray(),first=g.VertexData.Count==0?null:g.VertexData[0].Value,geometry=full?Geometry(g):null});}
   else chunks.Add(new{tag=block.Tag});
  }rows.Add(new{file=path,chunks=chunks,external=resource.Resources.Select(Key).ToArray()});}var json=new JavaScriptSerializer{MaxJsonLength=10000000};Console.WriteLine(json.Serialize(rows));}
}
