using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;
using s3pi.Interfaces;
using meshExpImp.ModelBlocks;
using V=meshExpImp.ModelBlocks.Vertex;
// 0.39.3: TS2 produce bins (GazeEase, VeggiStuf) get the produce piles of the original FULL model as extra meshes of
// the existing (swatch-enabled) MLOD. Each pile variant only draws in its own geometry state; the wood keeps every
// state, so the selected wood colour is untouched. inspect <mlod> | append <mlod> <piles.json> <out>
class ProducePileTool
{
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
 static GenericRCOLResource Read(string file){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(file)));}
 static void Save(GenericRCOLResource r,string file){using(Stream s=r.Stream)using(Stream f=File.Create(file)){s.Position=0;s.CopyTo(f);}}
 static uint Fnv32(string s){uint h=0x811C9DC5;foreach(byte b in System.Text.Encoding.ASCII.GetBytes(s.ToLowerInvariant())){h*=0x01000193;h^=b;}return h;}
 static MATD Matd(GenericRCOLResource r,GenericRCOLResource.ChunkReference reference)
 {
  var block=GenericRCOLResource.ChunkReference.GetBlock(r,reference);var matd=block as MATD;if(matd!=null)return matd;
  var mtst=block as MTST;if(mtst==null)return null;return GenericRCOLResource.ChunkReference.GetBlock(r,mtst.Index) as MATD;
 }
 static GenericRCOLResource.ChunkReference Add(GenericRCOLResource r,ARCOLBlock b,ulong id)
 {
  int i=r.ChunkEntries.Count;bool metadata=b is VBSI;
  r.ChunkEntries.Add(new GenericRCOLResource.ChunkEntry(1,null,new TGIBlock(1,null,"ITG",metadata?0:b.ResourceType,0,metadata?0:id),b));
  return new GenericRCOLResource.ChunkReference(1,null,(uint)((metadata?0x10000000u:0u)+(uint)(i+1)));
 }
 static void Param(MATD mat,ShaderData value){var data=mat.Mtnf.SData;for(int i=data.Count-1;i>=0;i--)if(data[i].Field==value.Field)data.RemoveAt(i);data.Add(value);}
 static float[] Sub(float[] a,float[] b){return new float[]{a[0]-b[0],a[1]-b[1],a[2]-b[2]};}
 static float Dot(float[] a,float[] b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
 static float[] Cross(float[] a,float[] b){return new float[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]};}
 static void Tangents(List<V> vertices,List<int> indices)
 {
  var t=vertices.Select(v=>new float[3]).ToArray();
  for(int i=0;i<indices.Count;i+=3){int a=indices[i],j=indices[i+1],k=indices[i+2];var p=Sub(vertices[j].Position,vertices[a].Position);var q=Sub(vertices[k].Position,vertices[a].Position);
   float du1=vertices[j].UV[0][0]-vertices[a].UV[0][0],dv1=vertices[j].UV[0][1]-vertices[a].UV[0][1],du2=vertices[k].UV[0][0]-vertices[a].UV[0][0],dv2=vertices[k].UV[0][1]-vertices[a].UV[0][1];
   float det=du1*dv2-du2*dv1;if(Math.Abs(det)<1e-12f)continue;float f=1f/det;var tan=new float[]{(p[0]*dv2-q[0]*dv1)*f,(p[1]*dv2-q[1]*dv1)*f,(p[2]*dv2-q[2]*dv1)*f};
   foreach(int x in new[]{a,j,k})for(int c=0;c<3;c++)t[x][c]+=tan[c];}
  for(int i=0;i<vertices.Count;i++){V v=vertices[i];float[] n=v.Normal;float dot=Dot(n,t[i]);float[] tangent={t[i][0]-n[0]*dot,t[i][1]-n[1]*dot,t[i][2]-n[2]*dot};
   if(Dot(tangent,tangent)<1e-8)tangent=Cross(Math.Abs(n[1])<.9?new float[]{0,1,0}:new float[]{1,0,0},n);float d=(float)Math.Sqrt(Dot(tangent,tangent));v.Tangents=new float[]{tangent[0]/d,tangent[1]/d,tangent[2]/d};vertices[i]=v;}
 }
 static BoundingBox Box(IEnumerable<V> vs){V[] v=vs.ToArray();return new BoundingBox(1,null,new s3pi.Interfaces.Vertex(1,null,v.Min(x=>x.Position[0]),v.Min(x=>x.Position[1]),v.Min(x=>x.Position[2])),new s3pi.Interfaces.Vertex(1,null,v.Max(x=>x.Position[0]),v.Max(x=>x.Position[1]),v.Max(x=>x.Position[2])));}
 static string Joints(MLOD.Mesh mesh){var s=new List<string>();foreach(uint x in mesh.JointReferences)s.Add(x.ToString("X8"));return string.Join(",",s);}
 static T WithoutShadow<T>(T flags) where T:struct{return (T)Enum.ToObject(typeof(T),Convert.ToUInt32(flags)&~0x18u);}
 static void Inspect(GenericRCOLResource r)
 {
  foreach(var entry in r.ChunkEntries){
   var mtst=entry.RCOLBlock as MTST;if(mtst!=null)Console.WriteLine("MTST "+mtst["Value"]);
   var m=entry.RCOLBlock as MLOD;if(m==null)continue;
   foreach(var mesh in m.Meshes){var mat=Matd(r,mesh.MaterialIndex);var block=GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);
    Console.WriteLine("MESH name="+mesh.Name.ToString("X8")+" material="+(block==null?"none":block.GetType().Name)+" shader="+(mat==null?"none":mat.Shader.ToString())+" vertices="+mesh.VertexCount+" prims="+mesh.PrimitiveCount+" start="+mesh.StartIndex+" flags="+Convert.ToUInt32(mesh.Flags).ToString("X")+" joints="+Joints(mesh)+" bounds="+mesh.Bounds["Value"].ToString().Replace("\n"," ")+" states="+string.Join(";",mesh.GeometryStates.Select(s=>s.Name.ToString("X8")+":"+s.StartIndex+"/"+s.MinVertexIndex+"/"+s.VertexCount+"/"+s.PrimitiveCount)));}
  }
 }
 static void Main(string[] a)
 {
  System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.MeshChunks.dll"));System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.RCOLChunks.dll"));
  GenericRCOLResource r=Read(a[1]);
  if(a[0]=="inspect"){Inspect(r);return;}
  if(a[0]!="append")throw new ArgumentException(a[0]);
  object[] piles=(object[])Json.DeserializeObject(File.ReadAllText(a[2]));ulong id=Convert.ToUInt64(a[4],16);
  MLOD m=r.ChunkEntries.Select(x=>x.RCOLBlock).OfType<MLOD>().Single();
  // Visible wood subset of the converted fixture: its vertex format, skin and draw palette are reused as-is.
  var basis=m.Meshes.First(x=>{var mat=Matd(r,x.MaterialIndex);return mat!=null&&mat.Shader==ShaderType.Phong&&x.PrimitiveCount>0;});
  var nativeFormat=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.VertexFormatIndex);
  var nativeVb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.VertexBufferIndex);
  var nativeIb=(IBUF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.IndexBufferIndex);
  var nativeSkin=(SKIN)GenericRCOLResource.ChunkReference.GetBlock(r,basis.SkinControllerIndex);
  var nativeMaterial=Matd(r,basis.MaterialIndex);
  float basisScale=((ElementFloat3)nativeMaterial.Mtnf.SData.First(x=>x.Field==FieldType.UVScales)).Data0;
  V first=nativeVb.GetVertices(basis,nativeFormat,new float[]{basisScale,basisScale,basisScale})[0];
  var states=piles.Select(p=>(string)((Dictionary<string,object>)p)["state"]).Concat(new[]{(string)((Dictionary<string,object>)piles[0])["empty_state"]}).Distinct().ToArray();
  // Every existing mesh draws its whole range in every new state (whatever the engine does with meshes lacking a state).
  foreach(var mesh in m.Meshes)foreach(string s in states)if(!mesh.GeometryStates.Any(x=>x.Name==Fnv32(s)))mesh.GeometryStates.Add(new MLOD.GeometryState(1,null,Fnv32(s),mesh.StartIndex,mesh.MinVertexIndex,mesh.VertexCount,mesh.PrimitiveCount));
  int part=0;
  foreach(Dictionary<string,object> pile in piles){
   var points=(object[])pile["vertices"];var norms=(object[])pile["normals"];var uv=(object[])pile["uv"];var faces=(object[])pile["faces"];
   var vertices=new List<V>();var inds=new List<int>();var remap=new Dictionary<int,int>();
   foreach(object f in faces)foreach(object value in (object[])f){int old=Convert.ToInt32(value);int n;if(!remap.TryGetValue(old,out n)){n=vertices.Count;remap.Add(old,n);object[] p=(object[])points[old],no=(object[])norms[old],u=(object[])uv[old];
    // Same mapping as CommercialMeshTool 'animated-front' (TS2 z-up -> TS3 y-up, front axes flipped).
    float x=Convert.ToSingle(p[0]),y=Convert.ToSingle(p[2]),z=-Convert.ToSingle(p[1]);float nx=Convert.ToSingle(no[0]),ny=Convert.ToSingle(no[2]),nz=-Convert.ToSingle(no[1]);
    vertices.Add(new V{Position=new float[]{-x,y,-z},Normal=new float[]{-nx,ny,-nz,0},UV=new float[][]{new float[]{Convert.ToSingle(u[0]),Convert.ToSingle(u[1])}},BlendIndices=(byte[])first.BlendIndices.Clone(),BlendWeights=(float[])first.BlendWeights.Clone(),Tangents=null,Color=null});}inds.Add(n);}
   Tangents(vertices,inds);
   float uvScale=Math.Max(1,(float)Math.Ceiling(vertices.Max(v=>v.UV[0].Max(q=>Math.Abs(q)))-1e-5f))/32767f;float[] scales={uvScale,uvScale,uvScale};
   var mesh=new MLOD.Mesh(1,null,basis);mesh.StartIndex=mesh.StartVertex=mesh.MinVertexIndex=0;mesh.StreamOffset=0;mesh.VertexCount=mesh.PrimitiveCount=0;mesh.GeometryStates.Clear();
   mesh.Name=Fnv32("mesh_"+(string)pile["state"]);mesh.JointReferences.Clear();foreach(uint hash in basis.JointReferences)mesh.JointReferences.Add(hash);mesh.Flags=WithoutShadow(basis.Flags);mesh.Bounds=Box(vertices);
   var format=new VRTF(1,null,nativeFormat);var vb=new VBUF(1,null,nativeVb);vb.Buffer=new byte[0];var ib=new IBUF(1,null,nativeIb);ib.Buffer=new int[0];ib.Version=2;ib.Flags=IBUF.FormatFlags.DifferencedIndices;
   ulong chunk=id+(ulong)(part*8);
   var mat=new MATD(1,null,nativeMaterial);mat.Shader=ShaderType.Phong;
   for(int i=mat.Mtnf.SData.Count-1;i>=0;i--){var field=mat.Mtnf.SData[i].Field;if(field==FieldType.SpecularMap||field==FieldType.NormalMap||field==FieldType.AlphaMap)mat.Mtnf.SData.RemoveAt(i);}
   var props=(Dictionary<string,object>)pile["properties"];var culture=System.Globalization.CultureInfo.InvariantCulture;string[] spec=((string)props["stdMatSpecCoef"]).Split(',');
   Param(mat,new ElementFloat4(1,null,FieldType.Diffuse,.8f,.8f,.8f,1));
   Param(mat,new ElementFloat3(1,null,FieldType.Specular,float.Parse(spec[0],culture),float.Parse(spec[1],culture),float.Parse(spec[2],culture)));
   Param(mat,new ElementFloat(1,null,FieldType.Shininess,float.Parse((string)props["stdMatSpecPower"],culture)));
   Param(mat,new ElementFloat(1,null,FieldType.FresnelOffset,0));Param(mat,new ElementFloat(1,null,FieldType.NormalMapScale,0));Param(mat,new ElementFloat(1,null,FieldType.Transparency,1));
   Param(mat,new ElementFloat3(1,null,FieldType.UVScales,uvScale,0,0));
   foreach(var selector in mat.Mtnf.SData.Where(x=>x.Field.ToString().EndsWith("UVSelector")&&x is ElementFloat3).ToArray())Param(mat,new ElementFloat3(1,null,selector.Field,uvScale,0,0));
   int n0=r.Resources.Count;r.Resources.Add(new TGIBlock(1,null,"ITG",0x00B2D882,0,Convert.ToUInt64((string)pile["texture"],16)));
   Param(mat,new ElementTextureRef(1,null,FieldType.DiffuseMap,new GenericRCOLResource.ChunkReference(1,null,0x30000000u+(uint)(n0+1))));
   bool cutout=props.ContainsKey("stdMatAlphaTestEnabled")&&(string)props["stdMatAlphaTestEnabled"]=="1";
   Param(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,cutout?float.Parse((string)props["stdMatAlphaRefValue"],culture):0));
   mesh.VertexFormatIndex=Add(r,format,chunk+1);mesh.VertexBufferIndex=Add(r,vb,chunk+2);mesh.IndexBufferIndex=Add(r,ib,chunk+3);mesh.MaterialIndex=Add(r,mat,chunk+4);mesh.SkinControllerIndex=Add(r,new SKIN(1,null,nativeSkin),chunk+6);
   m.Meshes.Add(mesh);mesh=m.Meshes[m.Meshes.Count-1];
   vb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexBufferIndex);ib=(IBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.IndexBufferIndex);format=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexFormatIndex);
   if(!vb.SetVertices(m,mesh,format,vertices.ToArray(),scales))throw new InvalidDataException("Unsupported vertex encoding");inds.InsertRange(0,new int[]{0,0,0});ib.SetIndices(m,mesh,inds.ToArray());
   var swizzle=new VBSI(1,null,new VBSI.SegmentList(null));swizzle.Segments.Add(VBSI.SegmentInfo.FromMesh(mesh,format));vb.SwizzleInfo=Add(r,swizzle,chunk+5);
   // Drawn only in its own state. By default the mesh draws one degenerate triangle (indices 0,0,0: nothing visible):
   // like every native state mesh (guitar 0x8B391A) its default range is not empty, so the renderer keeps the mesh and
   // the state ranges apply. Other states draw nothing (0 primitives, as the native guitar stand does).
   if(mesh.PrimitiveCount!=inds.Count/3)throw new InvalidDataException("primitive count");
   foreach(string s in states)mesh.GeometryStates.Add(s==(string)pile["state"]?new MLOD.GeometryState(1,null,Fnv32(s),mesh.StartIndex+3,mesh.MinVertexIndex,mesh.VertexCount,mesh.PrimitiveCount-1):new MLOD.GeometryState(1,null,Fnv32(s),mesh.StartIndex,mesh.MinVertexIndex,mesh.VertexCount,0));
   mesh.PrimitiveCount=1;part++;
   Console.WriteLine("PILE state="+pile["state"]+" hash="+Fnv32((string)pile["state"]).ToString("X8")+" vertices="+vertices.Count+" faces="+inds.Count/3);
  }
  Save(r,a[3]);Inspect(Read(a[3]));
 }
}
