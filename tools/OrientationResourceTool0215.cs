// Rotate the existing verified object payloads; never rebuild materials/UVs.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using s3pi.Interfaces;using meshExpImp.ModelBlocks;
class OrientationResourceTool0215 {
 static float ShiftZ;
 static readonly JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=40000000};
 static GenericRCOLResource Read(string p){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Save(GenericRCOLResource r,string p){using(var s=r.Stream)using(var f=File.Create(p)){s.Position=0;s.CopyTo(f);}}
 static BoundingBox Yaw(BoundingBox b){return new BoundingBox(1,null,new s3pi.Interfaces.Vertex(1,null,-b.Max.X,b.Min.Y,-b.Max.Z+ShiftZ),new s3pi.Interfaces.Vertex(1,null,-b.Min.X,b.Max.Y,-b.Min.Z+ShiftZ));}
 static void NegShort(byte[] b,int p){short v=BitConverter.ToInt16(b,p);if(v==short.MinValue)throw new InvalidDataException("Unrepresentable signed position");Array.Copy(BitConverter.GetBytes((short)-v),0,b,p,2);}
 static void NegFloat(byte[] b,int p){Array.Copy(BitConverter.GetBytes(-BitConverter.ToSingle(b,p)),0,b,p,4);}
 static byte NegNormal(byte v){return v==0?(byte)255:v==255?(byte)0:(byte)(254-v);}
 static void Vertex(byte[] b,int p,VRTF.ElementLayout f){
  if(f.Usage!=VRTF.ElementUsage.Position&&f.Usage!=VRTF.ElementUsage.Normal&&f.Usage!=VRTF.ElementUsage.Tangent)return;
  p+=f.Offset;
  if(f.Format==VRTF.ElementFormat.Short4){NegShort(b,p);NegShort(b,p+4);if(f.Usage==VRTF.ElementUsage.Position&&ShiftZ!=0){int denominator=BitConverter.ToUInt16(b,p+6);if(denominator==0)denominator=32767;int z=BitConverter.ToInt16(b,p+4)+(int)Math.Round(ShiftZ*denominator);Array.Copy(BitConverter.GetBytes(checked((short)z)),0,b,p+4,2);}}
  else if(f.Format==VRTF.ElementFormat.Float3||f.Format==VRTF.ElementFormat.Float4){NegFloat(b,p);NegFloat(b,p+8);if(f.Usage==VRTF.ElementUsage.Position&&ShiftZ!=0)Array.Copy(BitConverter.GetBytes(BitConverter.ToSingle(b,p+8)+ShiftZ),0,b,p+8,4);}
  else if(f.Format==VRTF.ElementFormat.ColorUByte4&&(f.Usage==VRTF.ElementUsage.Normal||f.Usage==VRTF.ElementUsage.Tangent)){b[p]=NegNormal(b[p]);b[p+2]=NegNormal(b[p+2]);}
  else throw new InvalidDataException("Unsupported orientation stream: "+f.Usage+" "+f.Format);
 }
 static Matrix43 Skin(Matrix43 m){
  return new Matrix43(1,null,new Vector3(1,null,m.Right.X,-m.Right.Y,m.Right.Z),new Vector3(1,null,-m.Up.X,m.Up.Y,-m.Up.Z),new Vector3(1,null,m.Back.X,-m.Back.Y,m.Back.Z),new Vector3(1,null,-m.Translate.X,m.Translate.Y,-m.Translate.Z));
 }
 static void Slot(RSLT.Part p,bool route){
  // Container transforms change basis (R M R^-1). Route frames orient a
  // native Sim: remove the old +Y/-Z alias flip while rotating the origin.
  p.X.Pos=-p.X.Pos;p.Z.Pos=-p.Z.Pos;
  if(route){p.X.Rot1=-p.X.Rot1;p.X.Rot2=-p.X.Rot2;p.X.Rot3=-p.X.Rot3;p.Z.Rot1=-p.Z.Rot1;p.Z.Rot2=-p.Z.Rot2;p.Z.Rot3=-p.Z.Rot3;}
  else {p.X.Rot2=-p.X.Rot2;p.Y.Rot1=-p.Y.Rot1;p.Y.Rot3=-p.Y.Rot3;p.Z.Rot2=-p.Z.Rot2;}
 }
 static object Rotate(string input,string output,string mode){
  ShiftZ=mode.StartsWith("wall:")?float.Parse(mode.Substring(5),System.Globalization.CultureInfo.InvariantCulture):0;
  var r=Read(input);var original=r.ChunkEntries.Select(e=>Bytes(e.RCOLBlock)).ToArray();var allowed=new HashSet<int>();var buffers=new Dictionary<VBUF,HashSet<int>>();int vertices=0,skins=0,slots=0;
  foreach(var entry in r.ChunkEntries){
   var model=entry.RCOLBlock as MODL;if(model!=null){model.Bounds=Yaw(model.Bounds);for(int n=0;n<model.ExtraBounds.Count;n++)model.ExtraBounds[n]=Yaw(model.ExtraBounds[n]);allowed.Add(r.ChunkEntries.IndexOf(entry));}
   var lod=entry.RCOLBlock as MLOD;if(lod!=null){allowed.Add(r.ChunkEntries.IndexOf(entry));foreach(var mesh in lod.Meshes){
    mesh.Bounds=Yaw(mesh.Bounds);
    if(mesh.GeometryStates.Count!=0)throw new InvalidDataException("Geometry states require an explicit vertex range");
    var format=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexFormatIndex);var vb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(r,mesh.VertexBufferIndex);
    HashSet<int> done;if(!buffers.TryGetValue(vb,out done)){done=new HashSet<int>();buffers[vb]=done;}
    var data=vb.Buffer;for(int n=0;n<mesh.VertexCount;n++){int start=checked((int)mesh.StreamOffset+n*format.Stride);if(!done.Add(start))continue;foreach(var f in format.Layouts)Vertex(data,start,f);vertices++;}vb.Buffer=data;
   }}
   var skin=entry.RCOLBlock as SKIN;if(skin!=null){foreach(var bone in skin.Bones)bone.InverseBindPose=Skin(bone.InverseBindPose);skins++;allowed.Add(r.ChunkEntries.IndexOf(entry));}
   var proxy=entry.RCOLBlock as VPXY;if(proxy!=null){proxy.Bounds=Yaw(proxy.Bounds);allowed.Add(r.ChunkEntries.IndexOf(entry));}
   var footprint=entry.RCOLBlock as FTPT;if(footprint!=null){foreach(var area in footprint.FootprintAreas.Concat(footprint.SlotAreas)){
    foreach(var v in area.ClosedPolygon){v.X=-v.X;v.Z=-v.Z;}
    float lx=area.Lower.X,lz=area.Lower.Z;area.Lower.X=-area.Upper.X;area.Lower.Z=-area.Upper.Z;area.Upper.X=-lx;area.Upper.Z=-lz;
   }allowed.Add(r.ChunkEntries.IndexOf(entry));}
   var sl=entry.RCOLBlock as RSLT;if(sl!=null){if(sl.RouteOffsets.Count+sl.ContainerOffsets.Count+sl.EffectOffsets.Count+sl.InverseKineticsTargetOffsets.Count+sl.ConeOffsets.Count!=0)throw new InvalidDataException("Slot offsets need explicit transform support");
    foreach(var p in sl.Routes){Slot(p,true);slots++;}foreach(var p in sl.Containers){Slot(p,false);slots++;}
    if(sl.Effects.Count+sl.InverseKineticsTargets.Count+sl.Cones.Count!=0)throw new InvalidDataException("Unmapped auxiliary slot kind");allowed.Add(r.ChunkEntries.IndexOf(entry));}
  }
  for(int n=0;n<r.ChunkEntries.Count;n++)if(r.ChunkEntries[n].RCOLBlock is VBUF)allowed.Add(n);
  int unchanged=0;for(int n=0;n<original.Length;n++){if(!allowed.Contains(n)){if(!original[n].SequenceEqual(Bytes(r.ChunkEntries[n].RCOLBlock)))throw new InvalidDataException("Unrelated chunk modified");unchanged++;}}
  Save(r,output);return new{vertices=vertices,skins=skins,slots=slots,untouched_chunks=unchanged};
 }
 static void Check(bool yes,string label){if(!yes)throw new InvalidDataException(label);}
 static bool Close(float a,float b,float tolerance){return Math.Abs(a-b)<=tolerance;}
 static object Verify(string input,string output,string mode){
  ShiftZ=mode.StartsWith("wall:")?float.Parse(mode.Substring(5),System.Globalization.CultureInfo.InvariantCulture):0;
  var before=Read(input);var after=Read(output);Check(before.ChunkEntries.Count==after.ChunkEntries.Count,"Chunk count");
  Check(before.Resources.Select(x=>x.ToString()).SequenceEqual(after.Resources.Select(x=>x.ToString())),"Resource references");
  int vertices=0,materials=0,untouched=0,skins=0;
  for(int n=0;n<before.ChunkEntries.Count;n++){
   var a=before.ChunkEntries[n].RCOLBlock;var b=after.ChunkEntries[n].RCOLBlock;Check(a.Tag==b.Tag,"Chunk type/order");
   if(!(a is MLOD)&&!(a is MODL)&&!(a is VBUF)&&!(a is SKIN)&&!(a is VPXY)&&!(a is FTPT)&&!(a is RSLT)){Check(Bytes(a).SequenceEqual(Bytes(b)),"Immutable chunk "+a.Tag);untouched++;if(a is MATD||a.Tag=="MTST")materials++;}
   var lod=a as MLOD;var lod2=b as MLOD;
   if(lod!=null){Check(lod.Meshes.Count==lod2.Meshes.Count,"Mesh count");for(int j=0;j<lod.Meshes.Count;j++){
    var mesh=lod.Meshes[j];var mesh2=lod2.Meshes[j];Check(mesh.JointReferences.ToArray().SequenceEqual(mesh2.JointReferences.ToArray()),"Joint palette");Check(mesh.Flags==mesh2.Flags,"Mesh flags");
    Check(mesh.VertexCount==mesh2.VertexCount,"Mesh vertex count");if(mesh.VertexCount==0)continue;
    var mat=(MATD)GenericRCOLResource.ChunkReference.GetBlock(before,mesh.MaterialIndex);var scale=(ElementFloat3)mat.Mtnf.SData.FirstOrDefault(x=>x.Field==FieldType.UVScales);float factor=scale==null?1f/32767f:scale.Data0;float[] uv=new[]{factor,factor,factor};
    var vb=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(before,mesh.VertexBufferIndex);var vb2=(VBUF)GenericRCOLResource.ChunkReference.GetBlock(after,mesh2.VertexBufferIndex);
    var fmt=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(before,mesh.VertexFormatIndex);var fmt2=(VRTF)GenericRCOLResource.ChunkReference.GetBlock(after,mesh2.VertexFormatIndex);
    var va=vb.GetVertices(mesh,fmt,uv);var vz=vb2.GetVertices(mesh2,fmt2,uv);Check(va.Length==vz.Length,"Vertex count");
    // Preserve every byte outside the actual X/Z position/normal/tangent
    // components, including all UV streams and packed skinning weights.
    var mask=new HashSet<int>();foreach(var f in fmt.Layouts){if(f.Usage!=VRTF.ElementUsage.Position&&f.Usage!=VRTF.ElementUsage.Normal&&f.Usage!=VRTF.ElementUsage.Tangent)continue;int width=f.Format==VRTF.ElementFormat.Short4?2:f.Format==VRTF.ElementFormat.ColorUByte4?1:4;int first=f.Format==VRTF.ElementFormat.ColorUByte4?0:0;int last=f.Format==VRTF.ElementFormat.ColorUByte4?2:width*2;
     for(int v=0;v<mesh.VertexCount;v++)for(int z=0;z<width;z++){mask.Add((int)mesh.StreamOffset+v*fmt.Stride+f.Offset+first+z);mask.Add((int)mesh.StreamOffset+v*fmt.Stride+f.Offset+last+z);}}
    Check(vb.Buffer.Length==vb2.Buffer.Length,"Vertex buffer length");for(int v=0;v<vb.Buffer.Length;v++)if(!mask.Contains(v))Check(vb.Buffer[v]==vb2.Buffer[v],"Unrelated vertex byte");
    for(int v=0;v<va.Length;v++){
     Check(Close(vz[v].Position[0],-va[v].Position[0],.0003f)&&Close(vz[v].Position[1],va[v].Position[1],.000001f)&&Close(vz[v].Position[2],-va[v].Position[2]+ShiftZ,.0003f),"Decoded position");
     for(int axis=0;axis<3;axis++){int sign=axis==1?1:-1;Check(Close(vz[v].Normal[axis],sign*va[v].Normal[axis],1f/128f+.00001f),"Decoded normal");if(va[v].Tangents!=null)Check(Close(vz[v].Tangents[axis],sign*va[v].Tangents[axis],1f/128f+.00001f),"Decoded tangent");}
     Check(va[v].BlendIndices.SequenceEqual(vz[v].BlendIndices)&&va[v].BlendWeights.SequenceEqual(vz[v].BlendWeights),"Skin weights/indices");
     for(int u=0;u<va[v].UV.Length;u++)Check(va[v].UV[u].SequenceEqual(vz[v].UV[u]),"Decoded UV");vertices++;
    }
   }}
   var skin=a as SKIN;var skin2=b as SKIN;if(skin!=null){Check(skin.Bones.Count==skin2.Bones.Count,"Skin bone count");for(int j=0;j<skin.Bones.Count;j++){Check(skin.Bones[j].NameHash==skin2.Bones[j].NameHash,"Skin identity");var expected=Skin(skin.Bones[j].InverseBindPose);Check(expected.ToString()==skin2.Bones[j].InverseBindPose.ToString(),"Inverse bind basis");}skins++;}
  }
  return new{status="PASS",vertices=vertices,materials=materials,immutable_chunks=untouched,skins=skins};
 }
 static void Main(string[] a){
  if(a[0]=="bounds"){var r=Read(a[1]);var b=r.ChunkEntries.Select(e=>e.RCOLBlock).OfType<MODL>().Single().Bounds;Console.WriteLine(J.Serialize(new{min=new[]{b.Min.X,b.Min.Y,b.Min.Z},max=new[]{b.Max.X,b.Max.Y,b.Max.Z}}));return;}
  if(a[0]=="batch"){foreach(object[] row in (object[])J.DeserializeObject(File.ReadAllText(a[1])))Console.WriteLine(J.Serialize(Rotate((string)row[0],(string)row[1],(string)row[2])));return;}
  if(a[0]=="verify-batch"){foreach(object[] row in (object[])J.DeserializeObject(File.ReadAllText(a[1])))Console.WriteLine(J.Serialize(Verify((string)row[0],(string)row[1],(string)row[2])));return;}
  Console.WriteLine(J.Serialize(Rotate(a[1],a[2],a[0])));
 }
}
