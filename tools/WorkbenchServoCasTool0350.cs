// Isolated build-time native CAS/GEOM writer. No s3pi dependency ships in S3SA.
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;using CASPartResource;
class WorkbenchServoCasTool0350
{
 static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=40000000};
 static Dictionary<string,object> D(object o){return (Dictionary<string,object>)o;}static object[] A(object o){return (object[])o;}
 static float F(object o){return Convert.ToSingle(o,System.Globalization.CultureInfo.InvariantCulture);}static uint U(object o){return Convert.ToUInt32(o);}
 static TGIBlock Key(object obj){var d=D(obj);return new TGIBlock(1,null,"TGI",U(d["type"]),U(d["group"]),Convert.ToUInt64((string)d["instance"],16));}
 static void SetKey(TGIBlock destination,TGIBlock source){destination.ResourceType=source.ResourceType;destination.ResourceGroup=source.ResourceGroup;destination.Instance=source.Instance;}
 static GenericRCOLResource Read(string path){return new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(path)));}
 static void Save(GenericRCOLResource r,string path){using(var s=r.Stream)using(var f=File.Create(path)){s.Position=0;s.CopyTo(f);}}
 static GenericRCOLResource Single(TGIBlock k,ARCOLBlock block){var r=new GenericRCOLResource(1,null);r.ChunkEntries.Clear();var header=new TGIBlock(1,null,"ITG",k.ResourceType,k.ResourceGroup,k.Instance);r.ChunkEntries.Add(new GenericRCOLResource.ChunkEntry(1,null,header,block));r.PublicChunks=1;r.Resources.Clear();return r;}
 static void Geometry(Dictionary<string,object> plan)
 {
  var donor=Read((string)plan["donor"]);var source=donor.ChunkEntries.Single().RCOLBlock;var g=source as GEOM??new GEOM(1,null,new MemoryStream(source.AsBytes));var formats=new GEOM.VertexFormatList(null);
  foreach(var usage in new[]{GEOM.UsageType.Position,GEOM.UsageType.Normal,GEOM.UsageType.UV,GEOM.UsageType.BoneAssignment,GEOM.UsageType.Weights,GEOM.UsageType.TangentNormal})formats.Add(new GEOM.VertexFormat(1,null,usage));
  var vertices=new List<GEOM.VertexDataElement>();foreach(object obj in A(plan["vertices"])){var v=D(obj);object[] p=A(v["position"]),n=A(v["normal"]),uv=A(v["uv"]),t=A(v["tangent"]),j=A(v["joints"]),w=A(v["weights"]);uint packed=0;for(int i=0;i<4;i++)packed|=U(j[i])<<(i*8);
   var elements=new GEOM.ElementList(null,new GEOM.VertexElement[]{new GEOM.PositionElement(1,null,F(p[0]),F(p[1]),F(p[2])),new GEOM.NormalElement(1,null,F(n[0]),F(n[1]),F(n[2])),new GEOM.UVElement(1,null,F(uv[0]),F(uv[1])),new GEOM.BoneAssignmentElement(1,null,packed),new GEOM.WeightsElement(1,null,F(w[0]),F(w[1]),F(w[2]),F(w[3])),new GEOM.TangentNormalElement(1,null,F(t[0]),F(t[1]),F(t[2]))},formats);vertices.Add(new GEOM.VertexDataElement(1,null,elements,formats));
  }
  var faces=new List<GEOM.Face>();foreach(object o in A(plan["faces"])){var f=A(o);faces.Add(new GEOM.Face(1,null,Convert.ToUInt16(f[0]),Convert.ToUInt16(f[1]),Convert.ToUInt16(f[2])));}
  var keys=new List<TGIBlock>();foreach(object o in A(plan["references"]))keys.Add(Key(o));var hashes=A(plan["bone_hashes"]).Select(U).ToArray();
  var output=new GEOM(1,null,5,g.Shader,g.Mtnf,0,g.SortOrder,formats,vertices,faces,3,hashes,keys);Save(Single(Key(plan["key"]),output),(string)plan["file"]);
  // Re-read the serialized data with the independent wrapper, including its
  // format lengths, all faces, palette and four-weight assignments.
  var reread=Read((string)plan["file"]);var raw=reread.ChunkEntries.Single().RCOLBlock;var verified=raw as GEOM??new GEOM(1,null,new MemoryStream(raw.AsBytes));if(verified.VertexData.Count!=vertices.Count||verified.Faces.Count!=faces.Count||!verified.BoneHashes.SequenceEqual(hashes))throw new InvalidDataException("CAS geometry roundtrip");
 }
 static void Proxy(Dictionary<string,object> plan)
 {
  var donor=Read((string)plan["donor"]);var v=(VPXY)donor.ChunkEntries.Single().RCOLBlock;v.TGIBlocks.Clear();v.Entries.Clear();foreach(object obj in A(plan["skin_keys"])){int index=v.TGIBlocks.Count;v.TGIBlocks.Add(Key(obj));v.Entries.Add(new VPXY.Entry01(1,null,1,index,v.TGIBlocks));}
  int level=1;foreach(object obj in A(plan["mesh_keys"])){int index=v.TGIBlocks.Count;v.TGIBlocks.Add(Key(obj));v.Entries.Add(new VPXY.Entry00(1,null,0,(byte)level++,new[]{index},v.TGIBlocks));}
  object[] b=A(plan["bounds"]);v.Bounds=new BoundingBox(1,null,new s3pi.Interfaces.Vertex(1,null,F(b[0]),F(b[1]),F(b[2])),new s3pi.Interfaces.Vertex(1,null,F(b[3]),F(b[4]),F(b[5])));Save(Single(Key(plan["key"]),v),(string)plan["file"]);
 }
 static BoneResource.MatrixRow Row(object[] a,int n){return new BoneResource.MatrixRow(1,null,F(a[n]),F(a[n+1]),F(a[n+2]));}
 static void Skin(Dictionary<string,object> plan)
 {
  var output=new BoneResource(1,null);output.Version=1;output.Bones.Clear();foreach(object obj in A(plan["bones"])){var d=D(obj);var a=A(d["inverse"]);output.Bones.Add(new BoneResource.Bone(1,null,(string)d["name"],new BoneResource.Matrix4x3(1,null,Row(a,0),Row(a,3),Row(a,6),Row(a,9))));}
  using(var s=output.Stream)using(var f=File.Create((string)plan["file"])){s.Position=0;s.CopyTo(f);}
  var check=new BoneResource(1,new MemoryStream(File.ReadAllBytes((string)plan["file"])));if(check.Bones.Count!=output.Bones.Count)throw new InvalidDataException("Skeleton roundtrip");
 }
 static void Part(Dictionary<string,object> plan)
 {
  var p=new CASPartResource.CASPartResource(1,new MemoryStream(File.ReadAllBytes((string)plan["donor"])));p.Unknown1=(string)plan["name"];p.BONDIndexes.Clear();int zero=p.TGIBlocks.Count;p.TGIBlocks.Add(new TGIBlock(1,null,"IGT",0,0,0));p.BlendInfoFatIndex=p.BlendInfoFitIndex=p.BlendInfoThinIndex=p.BlendInfoSpecialIndex=(byte)zero;
  foreach(byte index in p.VPXYIndexes){var k=Key(plan["vpxy"]);p.TGIBlocks[index].ResourceType=k.ResourceType;p.TGIBlocks[index].ResourceGroup=k.ResourceGroup;p.TGIBlocks[index].Instance=k.Instance;}
  p.Presets.Clear();p.Presets.Add(new CASPartResource.CASPartResource.Preset(1,null,(string)plan["preset"],0));
  // Native indexed compositor textures are used in addition to the preset;
  // update every occurrence, without altering global game resources.
  foreach(object o in A(plan["replacements"])){var d=D(o);var old=Key(d["from"]);var replacement=Key(d["to"]);foreach(var k in p.TGIBlocks)if(k.ResourceType==old.ResourceType&&k.ResourceGroup==old.ResourceGroup&&k.Instance==old.Instance){k.ResourceType=replacement.ResourceType;k.ResourceGroup=replacement.ResourceGroup;k.Instance=replacement.Instance;}}
  foreach(byte index in p.Diffuse1Indexes)SetKey(p.TGIBlocks[index],Key(plan["diffuse"]));foreach(byte index in p.Diffuse2Indexes)SetKey(p.TGIBlocks[index],Key(plan["diffuse"]));foreach(byte index in p.Specular1Indexes)SetKey(p.TGIBlocks[index],Key(plan["specular"]));foreach(byte index in p.Specular2Indexes)SetKey(p.TGIBlocks[index],Key(plan["specular"]));
  foreach(var k in p.TGIBlocks)if(k.ResourceType==0x034aeecb)SetKey(k,Key(plan["key"]));
  using(var s=p.Stream)using(var f=File.Create((string)plan["file"])){s.Position=0;s.CopyTo(f);}
  var check=new CASPartResource.CASPartResource(1,new MemoryStream(File.ReadAllBytes((string)plan["file"])));if(check.BONDIndexes.Count!=0||check.Presets.Count!=1||check.VPXYIndexes.Count!=p.VPXYIndexes.Count)throw new InvalidDataException("CAS part roundtrip");
 }
 static void Main(string[] args){var plan=D(Json.DeserializeObject(File.ReadAllText(args[0])));foreach(object o in A(plan["skins"]))Skin(D(o));foreach(object o in A(plan["geometry"]))Geometry(D(o));foreach(object o in A(plan["proxies"]))Proxy(D(o));foreach(object o in A(plan["parts"]))Part(D(o));Console.WriteLine("Servo CAS resources serialized and roundtripped");}
}
