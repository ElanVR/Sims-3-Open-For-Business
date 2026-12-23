// Synthetic independent MATD channel-selection fixture. Geometry is unmodified.
using System;using System.IO;using System.Linq;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class MaterialAudit0213Fixture{
 static void Set(MATD m,ShaderData d){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==d.Field)m.Mtnf.SData.RemoveAt(i);m.Mtnf.SData.Add(d);}
 static void Main(string[] a){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));foreach(var lod in r.ChunkEntries.Select(x=>x.RCOLBlock as MLOD).Where(x=>x!=null))foreach(var mesh in lod.Meshes.Where(x=>x.VertexCount>0)){var m=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);Set(m,new ElementFloat3(1,null,FieldType.UVScales,.125f,.25f,a.Length>2?0:.5f));Set(m,new ElementFloat3(1,null,FieldType.DiffuseUVSelector,0,.123f,0));Set(m,new ElementFloat3(1,null,FieldType.SpecularUVSelector,0,0,.456f));Set(m,new ElementFloat3(1,null,FieldType.NormalMapUVSelector,.789f,0,0));}using(var s=r.Stream)using(var f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}}
}
