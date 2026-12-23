using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;
using s3pi.Interfaces;
using meshExpImp.ModelBlocks;
using System.Linq;
using V=meshExpImp.ModelBlocks.Vertex;
class CommercialMeshTool
{
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
 static float HeightOffset;
 static bool WallObject;
 static object[] AnimatedBones;
 static bool AnimatedRegister;
 static float[] Position(object[] p){float x=Convert.ToSingle(p[0]),y=Convert.ToSingle(p[2])+HeightOffset,z=-Convert.ToSingle(p[1]);return AnimatedRegister?new float[]{-x,y,-z}:new float[]{x,y,z};}
 static float[] Normal(object[] n){float x=Convert.ToSingle(n[0]),y=Convert.ToSingle(n[2]),z=-Convert.ToSingle(n[1]);return AnimatedRegister?new float[]{-x,y,-z,0}:new float[]{x,y,z,0};}
 static T WithoutShadow<T>(T flags) where T:struct{return (T)Enum.ToObject(typeof(T),Convert.ToUInt32(flags)&~0x18u);}
 static GenericRCOLResource Read(string file){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(file)));}
 static object Key(IResourceKey k){return new{type=k.ResourceType,group=k.ResourceGroup,instance=k.Instance};}
 static meshExpImp.ModelBlocks.Vector3 SkinVector(object[] m,int p){return new meshExpImp.ModelBlocks.Vector3(1,null,Convert.ToSingle(m[p]),Convert.ToSingle(m[p+1]),Convert.ToSingle(m[p+2]));}
 static float[] PackedWeights(float[] weights){int[] bytes=weights.Select(w=>(int)Math.Floor(w*255.0)).ToArray();int remaining=255-bytes.Sum();foreach(int index in Enumerable.Range(0,4).OrderByDescending(i=>weights[i]*255.0-bytes[i]).Take(remaining))bytes[index]++;return bytes.Select(b=>b/255f).ToArray();}
 static void Save(GenericRCOLResource r,string file){using(Stream s=r.Stream)using(Stream f=File.Create(file)){s.Position=0;s.CopyTo(f);}}
 static GenericRCOLResource.ChunkReference Add(GenericRCOLResource r,ARCOLBlock b,ulong id){int i=r.ChunkEntries.Count;bool metadata=b is VBSI;r.ChunkEntries.Add(new GenericRCOLResource.ChunkEntry(1,null,new TGIBlock(1,null,"ITG",metadata?0:b.ResourceType,0,metadata?0:id),b));return new GenericRCOLResource.ChunkReference(1,null,0x10000000u+(uint)(i-r.PublicChunks+1));}
 static BoundingBox Box(IEnumerable<V> vertices){V[] v=vertices.ToArray();return new BoundingBox(1,null,new s3pi.Interfaces.Vertex(1,null,v.Min(x=>x.Position[0]),v.Min(x=>x.Position[1]),v.Min(x=>x.Position[2])),new s3pi.Interfaces.Vertex(1,null,v.Max(x=>x.Position[0]),v.Max(x=>x.Position[1]),v.Max(x=>x.Position[2])));}
 static readonly float[] UVScale={1f/32767f,1f/32767f,1f/32767f};
 static void Param(MATD mat,ShaderData value){var data=mat.Mtnf.SData;for(int i=data.Count-1;i>=0;i--)if(data[i].Field==value.Field)data.RemoveAt(i);data.Add(value);}
 static MATD Material(bool metal,GenericRCOLResource r,ulong texture,MATD basis,float uvScale,Dictionary<string,object> props){
  // Signs share their original atlas; the clipboard hardware instead has
  // an original untextured metal TXMT. Preserve that material boundary.
  var mat=new MATD(1,null,basis);
  // Original per-subset TXMT coefficients. Texture atlas already contains the
  // diffuse color; transparent podium glass uses the native alpha shader.
  string blend=(string)props["stdMatAlphaBlendMode"];bool cutout=props.ContainsKey("stdMatAlphaTestEnabled")&&(string)props["stdMatAlphaTestEnabled"]=="1";
  mat.Shader=blend=="blend"?ShaderType.PhongAlpha:ShaderType.Phong;if(blend=="additive")mat.Shader=ShaderType.Additive;
  if(props.ContainsKey("stdMatEmissiveCoef")){string[] e=((string)props["stdMatEmissiveCoef"]).Split(',');float glow=float.Parse(e[0],System.Globalization.CultureInfo.InvariantCulture)+float.Parse(e[1],System.Globalization.CultureInfo.InvariantCulture)+float.Parse(e[2],System.Globalization.CultureInfo.InvariantCulture);if(glow>.01f){if(blend=="none"&&!cutout)mat.Shader=ShaderType.FullBright;Param(mat,new ElementFloat3(1,null,FieldType.Emission,1,1,1));}}
  Param(mat,new ElementFloat4(1,null,FieldType.Diffuse,.8f,.8f,.8f,1));
  string[] spec=((string)props["stdMatSpecCoef"]).Split(',');
  var culture=System.Globalization.CultureInfo.InvariantCulture;
  Param(mat,new ElementFloat3(1,null,FieldType.Specular,float.Parse(spec[0],culture),float.Parse(spec[1],culture),float.Parse(spec[2],culture)));
  Param(mat,new ElementFloat(1,null,FieldType.Shininess,float.Parse((string)props["stdMatSpecPower"],culture)));
  Param(mat,new ElementFloat(1,null,FieldType.FresnelOffset,0));
  for(int i=mat.Mtnf.SData.Count-1;i>=0;i--)if(mat.Mtnf.SData[i].Field==FieldType.SpecularMap)mat.Mtnf.SData.RemoveAt(i);
  Param(mat,new ElementFloat(1,null,FieldType.NormalMapScale,0));
  Param(mat,new ElementFloat(1,null,FieldType.Transparency,1));
  Param(mat,new ElementFloat3(1,null,FieldType.UVScales,uvScale,0,0));
  // Native selectors contain the unpacking coefficient of the selected UV
  // stream. The cloned donor's coefficient is unrelated to this new buffer.
  foreach(var selector in mat.Mtnf.SData.Where(x=>x.Field.ToString().EndsWith("UVSelector")&&x is ElementFloat3).ToArray())Param(mat,new ElementFloat3(1,null,selector.Field,uvScale,0,0));
  int n=r.Resources.Count;r.Resources.Add(new TGIBlock(1,null,"ITG",0x00B2D882,0,texture));
  var atlas=new GenericRCOLResource.ChunkReference(1,null,0x30000000u+(uint)(n+1));Param(mat,new ElementTextureRef(1,null,FieldType.DiffuseMap,atlas));
  // Phong performs byte-valued alpha test; PhongAlpha is reserved for smooth
  // transparency. The atlas contains the original tint and opacity.
  Param(mat,new ElementFloat(1,null,FieldType.AlphaMaskThreshold,cutout&&blend!="blend"?float.Parse(props.ContainsKey("stdMatAlphaRefValue")?(string)props["stdMatAlphaRefValue"]:"127",culture):0));
  if(mat.Shader==ShaderType.PhongAlpha)Param(mat,new ElementTextureRef(1,null,FieldType.AlphaMap,new GenericRCOLResource.ChunkReference(1,null,atlas)));
  return mat;
 }
 static float[] ScalarData(ShaderData p){
  var one=p as ElementFloat;if(one!=null)return new[]{one.Data};
  var two=p as ElementFloat2;if(two!=null)return new[]{two.Data0,two.Data1};
  var three=p as ElementFloat3;if(three!=null)return new[]{three.Data0,three.Data1,three.Data2};
  var four=p as ElementFloat4;if(four!=null)return new[]{four.Data0,four.Data1,four.Data2,four.Data3};
  return null;
 }
 static float[] Sub(float[] a,float[] b){return new float[]{a[0]-b[0],a[1]-b[1],a[2]-b[2]};}
 static float Dot(float[] a,float[] b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
 static float[] Cross(float[] a,float[] b){return new float[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]};}
 static float[] Unit(float[] a){float d=(float)Math.Sqrt(Dot(a,a));return d>1e-8?new float[]{a[0]/d,a[1]/d,a[2]/d}:new float[]{1,0,0};}
 static object[] MergeVisible(object[] groups){
  var points=new List<object>();var normals=new List<object>();var uv=new List<object>();var faces=new List<object>();var joints=new List<object>();var weights=new List<object>();
  foreach(Dictionary<string,object> group in groups){if(((string)group["name"]).ToLowerInvariant().Contains("shadow"))continue;int offset=points.Count;points.AddRange((object[])group["vertices"]);normals.AddRange((object[])group["normals"]);uv.AddRange((object[])group["uv"]);if(AnimatedBones!=null){joints.AddRange((object[])group["joints"]);weights.AddRange((object[])group["weights"]);}foreach(object[] face in (object[])group["faces"])faces.Add(face.Select(x=>(object)(Convert.ToInt32(x)+offset)).ToArray());}
  return new object[]{new Dictionary<string,object>{{"name","surface"},{"vertices",points.ToArray()},{"normals",normals.ToArray()},{"uv",uv.ToArray()},{"faces",faces.ToArray()},{"joints",joints.ToArray()},{"weights",weights.ToArray()}}};
 }
 static void Tangents(List<V> vertices,List<int> indices){
  var t=vertices.Select(v=>new float[3]).ToArray();var b=vertices.Select(v=>new float[3]).ToArray();
  for(int i=0;i<indices.Count;i+=3){int a=indices[i],j=indices[i+1],k=indices[i+2];var p=Sub(vertices[j].Position,vertices[a].Position);var q=Sub(vertices[k].Position,vertices[a].Position);var uv=Sub(new float[]{vertices[j].UV[0][0],vertices[j].UV[0][1],0},new float[]{vertices[a].UV[0][0],vertices[a].UV[0][1],0});var uw=Sub(new float[]{vertices[k].UV[0][0],vertices[k].UV[0][1],0},new float[]{vertices[a].UV[0][0],vertices[a].UV[0][1],0});float det=uv[0]*uw[1]-uv[1]*uw[0];if(Math.Abs(det)<1e-8)continue;foreach(int v in new int[]{a,j,k})for(int c=0;c<3;c++){t[v][c]+=(p[c]*uw[1]-q[c]*uv[1])/det;b[v][c]+=(q[c]*uv[0]-p[c]*uw[0])/det;}}
  for(int i=0;i<vertices.Count;i++){V v=vertices[i];float[] n=v.Normal;float dot=Dot(n,t[i]);float[] tangent=new float[]{t[i][0]-n[0]*dot,t[i][1]-n[1]*dot,t[i][2]-n[2]*dot};if(Dot(tangent,tangent)<1e-8)tangent=Cross(Math.Abs(n[1])<.9?new float[]{0,1,0}:new float[]{1,0,0},n);tangent=Unit(tangent);v.Tangents=new float[]{tangent[0],tangent[1],tangent[2],Dot(Cross(n,tangent),b[i])<0?-1:1};vertices[i]=v;}
 }
 static void ConvertMesh(GenericRCOLResource r,object[] groups,ulong id,ulong texture){
  MLOD m=null;MODL model=null;foreach(var entry in r.ChunkEntries){if(entry.RCOLBlock is MLOD)m=(MLOD)entry.RCOLBlock;if(entry.RCOLBlock is MODL)model=(MODL)entry.RCOLBlock;}if(m==null)return;
  // The first native subset is a DROP SHADOW, not visible object geometry.
  var basis=m.Meshes.First(x=>((MATD)GenericRCOLResource.ChunkReference.GetBlock(r,x.MaterialIndex)).Shader==ShaderType.Phong);
  var nativeFormat=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.VertexFormatIndex);
  var nativeVb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.VertexBufferIndex);
  var nativeIb=(IBUF)GenericRCOLResource.ChunkReference.GetBlock(r,basis.IndexBufferIndex);
  var nativeSkin=(SKIN)GenericRCOLResource.ChunkReference.GetBlock(r,basis.SkinControllerIndex);
  var nativeMaterial=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,basis.MaterialIndex);
  if(nativeSkin==null||nativeSkin.Bones==null||basis.JointReferences==null)throw new InvalidDataException("Missing native skin/palette before conversion");
  uint[] nativePalette=basis.JointReferences.ToArray();
  if(nativePalette.Length==0||nativePalette.Any(hash=>!nativeSkin.Bones.Any(b=>b.NameHash==hash)))throw new InvalidDataException("Native palette has no corresponding skin bone");
  byte[] nativeIndices=nativeVb.GetVertices(basis,nativeFormat,null)[0].BlendIndices;
  var nativeOrder=m.Meshes.ToArray();m.Meshes.Clear();
  // Preserve draw-group indices, but never render the donor's rectangular
  // baked shadow. Its geometry describes the donor, not the converted object.
  foreach(var original in nativeOrder)if(original!=basis){m.Meshes.Add(original);m.Meshes[m.Meshes.Count-1].VertexCount=0;m.Meshes[m.Meshes.Count-1].PrimitiveCount=0;m.Meshes[m.Meshes.Count-1].GeometryStates.Clear();}
  if(AnimatedBones==null)groups=MergeVisible(groups);List<V> all=new List<V>();int part=0;
  foreach(object o in groups){var g=(Dictionary<string,object>)o;string name=(string)g["name"];if(name.ToLowerInvariant().Contains("shadow"))continue;bool metal=name.ToLowerInvariant().Contains("metal");var points=(object[])g["vertices"];var norms=(object[])g["normals"];var uv=(object[])g["uv"];var faces=(object[])g["faces"];Dictionary<int,int> remap=new Dictionary<int,int>();List<int> inds=new List<int>();List<V> vertices=new List<V>();
   int[] usedAnimatedJoints=AnimatedBones==null?new int[0]:((object[])g["joints"]).SelectMany(x=>(object[])x).Select(Convert.ToInt32).Distinct().OrderBy(x=>x).ToArray();
   if(usedAnimatedJoints.Length>60)throw new InvalidDataException("Clothing draw palette exceeds sixty bones");
   var localJoints=new Dictionary<int,byte>();for(int j=0;j<usedAnimatedJoints.Length;j++)localJoints[usedAnimatedJoints[j]]=(byte)j;
   if(AnimatedBones!=null)nativePalette=usedAnimatedJoints.Select(x=>Convert.ToUInt32(((Dictionary<string,object>)AnimatedBones[x])["hash"])).ToArray();
   foreach(object f in faces)foreach(object value in (object[])f){int old=Convert.ToInt32(value);int n;if(!remap.TryGetValue(old,out n)){n=vertices.Count;remap.Add(old,n);object[] p=(object[])points[old],normal=(object[])norms[old],u=(object[])uv[old];vertices.Add(new V{Position=Position(p),Normal=Normal(normal),UV=new float[][]{new float[]{Convert.ToSingle(u[0]),Convert.ToSingle(u[1])}},BlendIndices=(byte[])nativeIndices.Clone(),BlendWeights=new float[]{1,0,0,0},Tangents=null,Color=null});}inds.Add(n);}
   if(AnimatedBones!=null)foreach(var pair in remap){V v=vertices[pair.Value];object[] joints=(object[])((object[])g["joints"])[pair.Key],weights=(object[])((object[])g["weights"])[pair.Key];v.BlendIndices=new byte[]{0,0,0,0};v.BlendWeights=new float[]{0,0,0,0};for(int j=0;j<joints.Length&&j<4;j++){int joint=Convert.ToInt32(joints[j]);if(joint<0||joint>=AnimatedBones.Length)throw new InvalidDataException("Animated joint outside palette");v.BlendIndices[j]=localJoints[joint];v.BlendWeights[j]=Convert.ToSingle(weights[j]);}if(Math.Abs(v.BlendWeights.Sum()-1)>1e-5)throw new InvalidDataException("Animated weights do not sum to one");v.BlendWeights=PackedWeights(v.BlendWeights);vertices[pair.Value]=v;}
   Tangents(vertices,inds);
   // Original TS2 atlas reaches 1.000000357 from float rounding. Ceil(1+eps)
   // doubled the scale and the renderer sampled only half the sign. Keep
   // integer atlas scale stable within one UV quantization step for this object.
   float uvScale=Math.Max(1,(float)Math.Ceiling(vertices.Max(v=>v.UV[0].Max(x=>Math.Abs(x)))-(WallObject?1e-5f:0)))/32767f;
   float[] scales={uvScale,uvScale,uvScale};
   var mesh=new MLOD.Mesh(1,null,basis);
   mesh.StartIndex=mesh.StartVertex=mesh.MinVertexIndex=0;mesh.StreamOffset=0;mesh.VertexCount=mesh.PrimitiveCount=0;mesh.GeometryStates.Clear();
   // Preserve the exact draw-bone palette of the native visible subset.
   // b__ROOT__ exists in the rig, but is not its original render binding.
   mesh.JointReferences.Clear();foreach(uint hash in nativePalette)mesh.JointReferences.Add(hash);mesh.Flags=WithoutShadow(basis.Flags);mesh.Bounds=Box(vertices);
   var format=new VRTF(1,null,nativeFormat);
   var vb=new VBUF(1,null,nativeVb);vb.Buffer=new byte[0];
   var ib=new IBUF(1,null,nativeIb);ib.Buffer=new int[0];
   // Native version 2/delta-coded indices. The 0.6.0 constructor emitted version 0.
   ib.Version=2;ib.Flags=IBUF.FormatFlags.DifferencedIndices;
   ulong chunkId=id+(ulong)(part*8);
   mesh.VertexFormatIndex=Add(r,format,chunkId+1);mesh.VertexBufferIndex=Add(r,vb,chunkId+2);
   mesh.IndexBufferIndex=Add(r,ib,chunkId+3);mesh.MaterialIndex=Add(r,Material(metal,r,texture,nativeMaterial,uvScale,(Dictionary<string,object>)g["properties"]),chunkId+4);
   var drawSkin=new SKIN(1,null,nativeSkin);
   if(AnimatedBones!=null){drawSkin.Bones.Clear();foreach(int animatedIndex in usedAnimatedJoints){var bone=(Dictionary<string,object>)AnimatedBones[animatedIndex];object[] matrix=(object[])bone["inverse"];drawSkin.Bones.Add(new SKIN.Bone(1,null,Convert.ToUInt32(bone["hash"]),new Matrix43(1,null,SkinVector(matrix,0),SkinVector(matrix,3),SkinVector(matrix,6),SkinVector(matrix,9))));}}
   mesh.SkinControllerIndex=Add(r,drawSkin,chunkId+6);
   m.Meshes.Add(mesh);mesh=m.Meshes[m.Meshes.Count-1];
   vb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexBufferIndex);
   ib=(IBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.IndexBufferIndex);
   format=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexFormatIndex);
   if(!vb.SetVertices(m,mesh,format,vertices.ToArray(),scales))throw new InvalidDataException("Unsupported vertex encoding");
   ib.SetIndices(m,mesh,inds.ToArray());
   var swizzle=new VBSI(1,null,new VBSI.SegmentList(null));swizzle.Segments.Add(VBSI.SegmentInfo.FromMesh(mesh,format));
   vb.SwizzleInfo=Add(r,swizzle,chunkId+5);
   all.AddRange(vertices);part++;

  }
  if(model!=null){model.Bounds=Box(all);model.ExtraBounds.Clear();for(int i=model.Entries.Count-1;i>=0;i--)if((uint)model.Entries[i].Id>=0x10000)model.Entries.RemoveAt(i);}
 }
 static void Main(string[] a){
  System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.MeshChunks.dll"));System.Reflection.Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"s3pi.RCOLChunks.dll"));
  GenericRCOLResource r=Read(a[1]);List<object> refs=new List<object>(),chunks=new List<object>();foreach(var k in r.Resources)refs.Add(Key(k));
  if(a[0]=="convert"){
   ulong id=Convert.ToUInt64(a[4],16),texture=Convert.ToUInt64(a[5],16);object[] groups=(object[])Json.DeserializeObject(File.ReadAllText(a[2]));HeightOffset=a.Length>6?float.Parse(a[6],System.Globalization.CultureInfo.InvariantCulture):0;WallObject=a.Length>7&&a[7]=="wall";AnimatedRegister=a.Length>7&&(a[7]=="animated-register"||a[7]=="animated-front");AnimatedBones=a.Length>8?(object[])Json.DeserializeObject(File.ReadAllText(a[8])):null;
   // Wall placement uses the complete native PaintingHomeSweetHome proxy:
   // painting FTPT, look-at rig and slots. Remap only its render model to our
   // private resources; its game-provided placement metadata stays intact.
   foreach(var key in r.Resources){if(key.Instance==0x18D0EFEE&&key.ResourceGroup<0x18010000)key.Instance=id;}
   foreach(var entry in r.ChunkEntries){if(entry.TGIBlock.Instance==0x18D0EFEE)entry.TGIBlock.Instance=id;VPXY v=entry.RCOLBlock as VPXY;if(v!=null){if(WallObject||AnimatedBones!=null)entry.TGIBlock=new TGIBlock(1,null,"ITG",0x736884F1,0x18000001,id);foreach(var key in v.TGIBlocks){if(AnimatedBones!=null){if(key.ResourceType==0x8EAF13DE){key.Instance=id;key.ResourceGroup=0;}if(key.ResourceType==0x01661233||key.ResourceType==0x01D10F34){key.Instance=id;key.ResourceGroup=key.ResourceType==0x01661233?0x18000001u:0x18000000u;}}if(key.Instance==0x18D0EFEE)key.Instance=id;if(WallObject&&key.Instance==0xE0F3C&&(key.ResourceType==0x01661233||key.ResourceType==0x01D10F34)){key.Instance=id;key.ResourceGroup=0x18000001;}}var points=new List<V>();foreach(Dictionary<string,object> group in groups)if(!((string)group["name"]).Contains("shadow"))foreach(object[] p in (object[])group["vertices"])points.Add(new V{Position=Position(p)});v.Bounds=Box(points);for(int i=v.Entries.Count-1;i>=0;i--){var e=v.Entries[i] as VPXY.Entry01;if(e!=null&&((!AnimatedRegister&&v.TGIBlocks[e.TGIIndex].ResourceType==0xD382BF57)||(AnimatedRegister&&v.TGIBlocks[e.TGIIndex].ResourceType==0x03B4C61D)))v.Entries.RemoveAt(i);}}}
   ConvertMesh(r,groups,id,texture);Save(r,a[3]);Console.WriteLine("Converted "+a[3]);return;
  }
  if(a[0]=="geometry"){
   List<object> geometry=new List<object>();foreach(var entry in r.ChunkEntries){MLOD lod=entry.RCOLBlock as MLOD;if(lod==null)continue;foreach(var mesh in lod.Meshes){if(mesh.VertexFormatIndex.TGIBlockIndex<0||mesh.SkinControllerIndex.TGIBlockIndex<0)continue;var format=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexFormatIndex);var vb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexBufferIndex);var ib=(IBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.IndexBufferIndex);var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex);float uvScale=((ElementFloat3)mat.Mtnf.SData.First(x=>x.Field==FieldType.UVScales)).Data0;var vertices=vb.GetVertices(mesh,format,new float[]{uvScale,uvScale,uvScale});int[] indices=ib.GetIndices(mesh);if(indices.Any(i=>i<0||i>=vertices.Length))throw new InvalidDataException("Index out of range");byte[] indexBytes;using(var stream=ib.UnParse()){using(var memory=new MemoryStream()){stream.Position=0;stream.CopyTo(memory);indexBytes=memory.ToArray();}}
var skin=(SKIN)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.SkinControllerIndex);if(skin==null)throw new InvalidDataException("Skin missing "+mesh.SkinControllerIndex.Value);
var swizzleBlock=GenericRCOLResource.ChunkReference.GetBlock(r,vb.SwizzleInfo);VBSI swizzle;if(swizzleBlock==null)throw new InvalidDataException("Swizzle missing "+vb.SwizzleInfo.Value);using(var swizzleStream=swizzleBlock.UnParse()){if(swizzleStream==null)throw new InvalidDataException("Swizzle stream missing");swizzleStream.Position=0;swizzle=new VBSI(1,null,swizzleStream);}if(swizzle.Segments==null)throw new InvalidDataException("Swizzle segments missing");
var rawIndices=Convert.ToBase64String(indexBytes);
var rawVertices=Convert.ToBase64String(vb.Buffer);
var layouts=format.Layouts.Select(x=>new{usage=x.Usage.ToString(),format=x.Format.ToString(),offset=x.Offset}).ToArray();
var jointArray=mesh.JointReferences.ToArray();
uint root=skin.Bones.First().NameHash;
int swizzleCount=swizzle.Segments[0].VertexCount;
var parameters=mat.Mtnf.SData.Select(x=>new{field=x.Field.ToString(),type=x.GetType().Name,data=ScalarData(x)}).ToArray();
var vertexArray=vertices.Select(v=>new{position=v.Position,normal=v.Normal,uv=v.UV,tangent=v.Tangents,blend_indices=v.BlendIndices,blend_weights=v.BlendWeights}).ToArray();
var skinBones=skin.Bones.Select(b=>new{hash=b.NameHash,matrix=new[]{b.InverseBindPose.Right.X,b.InverseBindPose.Right.Y,b.InverseBindPose.Right.Z,b.InverseBindPose.Up.X,b.InverseBindPose.Up.Y,b.InverseBindPose.Up.Z,b.InverseBindPose.Back.X,b.InverseBindPose.Back.Y,b.InverseBindPose.Back.Z,b.InverseBindPose.Translate.X,b.InverseBindPose.Translate.Y,b.InverseBindPose.Translate.Z}}).ToArray();
geometry.Add(new{shader=mat.Shader.ToString(),uv_scale=uvScale,index_ref=(uint)(0x10000000+mesh.IndexBufferIndex.TGIBlockIndex+1),vertex_ref=(uint)(0x10000000+mesh.VertexBufferIndex.TGIBlockIndex+1),skin_ref=(uint)(0x10000000+mesh.SkinControllerIndex.TGIBlockIndex+1),index_raw=rawIndices,vertex_raw=rawVertices,stride=format.Stride,layouts=layouts,joints=jointArray,skin_root=root,skin_bones=skinBones,swizzle_count=swizzleCount,swizzle_ref=(uint)(0x10000000+vb.SwizzleInfo.TGIBlockIndex+1),parameters=parameters,vertices=vertexArray,indices=indices});}}

   Console.WriteLine(Json.Serialize(geometry));return;
  }
  if(a[0]=="dump"){foreach(var c in r.ChunkEntries)Console.WriteLine(c.RCOLBlock.ToString()+"\n"+c.RCOLBlock["Value"]);return;}
  foreach(var c in r.ChunkEntries){List<object> local=new List<object>();VPXY v=c.RCOLBlock as VPXY;if(v!=null)foreach(var k in v.TGIBlocks)local.Add(Key(k));MLOD m=c.RCOLBlock as MLOD;List<object> meshes=new List<object>();if(m!=null)foreach(var mesh in m.Meshes)meshes.Add(new{name=mesh.Name,flags=Convert.ToUInt32(mesh.Flags),shader=((MATD)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.MaterialIndex)).Shader.ToString(),vertices=mesh.VertexCount,faces=mesh.PrimitiveCount,material=mesh.MaterialIndex.Value,vrtf=mesh.VertexFormatIndex.Value,vbuf=(uint)(0x10000000+mesh.VertexBufferIndex.TGIBlockIndex+1),ibuf=mesh.IndexBufferIndex.Value});chunks.Add(new{key=Key(c.TGIBlock),tag=c.RCOLBlock.Tag,refs=local,meshes=meshes});}
  Console.WriteLine(Json.Serialize(new{refs=refs,chunks=chunks}));
 }
}


