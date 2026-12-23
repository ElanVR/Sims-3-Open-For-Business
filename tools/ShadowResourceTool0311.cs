using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;
using s3pi.Interfaces;
using meshExpImp.ModelBlocks;

// Dedicated native shadow writer: preserve the shadow-only VBUF/IBUF resource aliases.
// The generic s3pi VBUF/IBUF ResourceType properties report the normal mesh types;
// using those properties for replacement chunks loses the native render-stream contract.
// Reads every draw group, including unskinned shadow groups. Never exports TS2 geometry.
class ShadowResourceTool0311
{
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=100000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static object Key(IResourceKey k){return new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance};}
 static IRCOLBlock Block(GenericRCOLResource r,GenericRCOLResource.ChunkReference k){return GenericRCOLResource.ChunkReference.GetBlock(r,k);}
 static MATD Material(GenericRCOLResource r,MLOD.Mesh m){var b=Block(r,m.MaterialIndex);var s=b as MTST;return s==null?(MATD)b:(MATD)Block(r,s.Index);}
 static object PositionInfo(GenericRCOLResource r,MLOD.Mesh m){if(m.VertexCount==0)return null;var f=Block(r,m.VertexFormatIndex)as VRTF??VRTF.CreateDefaultForMesh(m);var vs=((VBUF)Block(r,m.VertexBufferIndex)).GetVertices(m,f,new[]{1f,1f,1f});return new{w=vs.Select(v=>v.Position.Length>3?v.Position[3]:0).Distinct().OrderBy(x=>x).Take(100).ToArray(),scale=Block(r,m.ScaleOffsetIndex)==null?null:Block(r,m.ScaleOffsetIndex).ToString(),fields=(Block(r,m.ScaleOffsetIndex)as MATD)==null?null:((MATD)Block(r,m.ScaleOffsetIndex)).Mtnf.SData.Select(x=>x.ToString()).ToArray()};}
 static bool Casts(MATD mat){return mat.Shader==ShaderType.Phong||mat.Shader==ShaderType.SolidPhong||mat.Shader==ShaderType.FullBright;}
 static GenericRCOLResource.ChunkReference Add(GenericRCOLResource r,ARCOLBlock b,ulong id){int i=r.ChunkEntries.Count;bool metadata=b is VBSI;r.ChunkEntries.Add(new GenericRCOLResource.ChunkEntry(1,null,new TGIBlock(1,null,"ITG",metadata?0:b is VBUF?0x0229684Bu:b is IBUF?0x0229684Fu:b.ResourceType,0,metadata?0:id),b));return new GenericRCOLResource.ChunkReference(1,null,0x10000000u+(uint)(i-r.PublicChunks+1));}
 static BoundingBox Box(float[] lo,float[] hi){return new BoundingBox(1,null,new s3pi.Interfaces.Vertex(1,null,lo[0],lo[1],lo[2]),new s3pi.Interfaces.Vertex(1,null,hi[0],hi[1],hi[2]));}
 static void Save(GenericRCOLResource r,string p){using(var s=r.Stream)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static void Shadow(string source,string template,string output,ulong id,uint group)
 {
  var input=Read(source);var vertices=new List<float[]>();var indices=new List<int>();
  foreach(var c in input.ChunkEntries){var lod=c.RCOLBlock as MLOD;if(lod==null)continue;foreach(var mesh in lod.Meshes){if(mesh.VertexCount==0||!Casts(Material(input,mesh)))continue;
   var f=(VRTF)Block(input,mesh.VertexFormatIndex);var vb=(VBUF)Block(input,mesh.VertexBufferIndex);var ib=(IBUF)Block(input,mesh.IndexBufferIndex);
   var vs=vb.GetVertices(mesh,f,new[]{1f,1f,1f});int start=vertices.Count;vertices.AddRange(vs.Select(v=>v.Position.Take(3).ToArray()));indices.AddRange(ib.GetIndices(mesh).Select(i=>i+start));
  }}
  if(vertices.Count==0)throw new InvalidDataException("No physical geometry: "+source);
  var r=Read(template);r.Resources.Clear();var entry=r.ChunkEntries.First(c=>c.RCOLBlock is MLOD);entry.TGIBlock=new TGIBlock(1,null,"ITG",0x01d10f34,group,id);
  var m=(MLOD)entry.RCOLBlock;var meshOut=new MLOD.Mesh(1,null,m.Meshes[0]);m.Meshes.Clear();
  float[] lo=Enumerable.Range(0,3).Select(i=>vertices.Min(v=>v[i])).ToArray(),hi=Enumerable.Range(0,3).Select(i=>vertices.Max(v=>v[i])).ToArray();
  float[] center=Enumerable.Range(0,3).Select(i=>(lo[i]+hi[i])*.5f).ToArray(),scale=Enumerable.Range(0,3).Select(i=>Math.Max((hi[i]-lo[i])*.5f/32767f,1e-8f)).ToArray();
  // Native sun-shadow vertices are signed SHORT4 (8 bytes), with raw W=0.
  // The shader expands XYZ with PosScale/PosOffset; no visible-mesh UV scale is involved.
  byte[] packed;using(var s=new MemoryStream()){using(var w=new BinaryWriter(s)){foreach(var v in vertices){for(int j=0;j<3;j++)w.Write((short)Math.Max(-32767,Math.Min(32767,Math.Round((v[j]-center[j])/scale[j]))));w.Write((short)0);}packed=s.ToArray();}}
  meshOut.VertexCount=vertices.Count;meshOut.PrimitiveCount=indices.Count/3;meshOut.StreamOffset=0;meshOut.StartVertex=meshOut.StartIndex=meshOut.MinVertexIndex=0;meshOut.GeometryStates.Clear();meshOut.Bounds=Box(lo,hi);
  var vbOut=new VBUF(1,null,(VBUF)Block(r,meshOut.VertexBufferIndex));vbOut.Buffer=packed;
  var ibOut=new IBUF(1,null,(IBUF)Block(r,meshOut.IndexBufferIndex));ibOut.Buffer=new int[0];ibOut.Version=2;ibOut.Flags=IBUF.FormatFlags.DifferencedIndices;
  var so=new MATD(1,null,(MATD)Block(r,meshOut.ScaleOffsetIndex));
  foreach(var d in so.Mtnf.SData){var v=d as ElementFloat4;if(v==null)continue;if(d.Field==FieldType.PosScale){v.Data0=scale[0];v.Data1=scale[1];v.Data2=scale[2];}if(d.Field==FieldType.PosOffset){v.Data0=center[0];v.Data1=center[1];v.Data2=center[2];}}
  meshOut.VertexBufferIndex=Add(r,vbOut,id+1);meshOut.IndexBufferIndex=Add(r,ibOut,id+2);meshOut.ScaleOffsetIndex=Add(r,so,id+3);m.Meshes.Add(meshOut);meshOut=m.Meshes[0];
  ibOut=(IBUF)Block(r,meshOut.IndexBufferIndex);meshOut.PrimitiveCount=0;ibOut.SetIndices(m,meshOut,indices.ToArray());
  var swizzle=new VBSI(1,null,new VBSI.SegmentList(null));swizzle.Segments.Add(VBSI.SegmentInfo.FromMesh(meshOut,VRTF.CreateDefaultForSunShadow()));
  vbOut=(VBUF)Block(r,meshOut.VertexBufferIndex);vbOut.SwizzleInfo=Add(r,swizzle,id+4);
  Save(r,output);
 }
 static object Geometry(string p)
 {
  var r=Read(p);var list=new List<object>();foreach(var c in r.ChunkEntries){var lod=c.RCOLBlock as MLOD;if(lod==null)continue;foreach(var m in lod.Meshes){if(m.VertexCount==0)continue;
   var f=Block(r,m.VertexFormatIndex)as VRTF??VRTF.CreateDefaultForMesh(m);var vs=((VBUF)Block(r,m.VertexBufferIndex)).GetVertices(m,f,new[]{1f,1f,1f});
   list.Add(new{shader=Material(r,m).Shader.ToString(),casts=Casts(Material(r,m)),positions=vs.Select(v=>v.Position.Take(3).ToArray()).ToArray(),indices=((IBUF)Block(r,m.IndexBufferIndex)).GetIndices(m)});
  }}return new{file=p,meshes=list};
 }
 static object Inspect(string p)
 {
  var r=Read(p);
  return new{file=p,refs=r.Resources.Select(Key).ToArray(),chunks=r.ChunkEntries.Select(c=>new{key=Key(c.TGIBlock),tag=c.RCOLBlock.Tag,
   lods=c.RCOLBlock is MODL?((MODL)c.RCOLBlock).Entries.Select(e=>new{id=(uint)e.Id,reference=e.ModelLodIndex.Value,flags=(uint)e.Flags,min=e.MinZValue,max=e.MaxZValue}).ToArray():null,
   meshes=c.RCOLBlock is MLOD?((MLOD)c.RCOLBlock).Meshes.Select(m=>new{name=m.Name,flags=(uint)m.Flags,vertices=m.VertexCount,faces=m.PrimitiveCount,shader=Material(r,m).Shader.ToString(),material=m.MaterialIndex.Value,
    vrtf=m.VertexFormatIndex.Value,skin=m.SkinControllerIndex.Value,scale=m.ScaleOffsetIndex.Value,joints=m.JointReferences.ToArray(),
    layouts=(Block(r,m.VertexFormatIndex)as VRTF??VRTF.CreateDefaultForMesh(m)).Layouts.Select(x=>new{usage=x.Usage.ToString(),format=x.Format.ToString(),offset=x.Offset}).ToArray(),
    fields=Material(r,m).Mtnf.SData.Select(d=>new{field=d.Field.ToString(),value=d.ToString()}).ToArray(),position=PositionInfo(r,m)
   }).ToArray():null}).ToArray()};
 }
 static void Main(string[] a)
 {
  System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.MeshChunks.dll"));
  System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.RCOLChunks.dll"));
  if(a[0]=="inspect")foreach(string p in a.Skip(1))Console.WriteLine(J.Serialize(Inspect(p)));
  else if(a[0]=="batch")foreach(string p in File.ReadAllLines(a[1]))Console.WriteLine(J.Serialize(Inspect(p)));
  else if(a[0]=="geometry-batch")foreach(string p in File.ReadAllLines(a[1]))Console.WriteLine(J.Serialize(Geometry(p)));
  else if(a[0]=="shadow-batch")foreach(var line in File.ReadAllLines(a[1])){var x=line.Split('|');Shadow(x[0],x[1],x[2],Convert.ToUInt64(x[3],16),Convert.ToUInt32(x[4],16));}
  else throw new ArgumentException("Unknown command");
 }
}
