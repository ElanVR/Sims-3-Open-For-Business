using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using s3pi.GenericRCOLResource;
using s3pi.Interfaces;
using meshExpImp.ModelBlocks;
// 0.39.3 neon signs. TS2 lit parts carry emissive materials; TS3 Phong darkens them at night. The lit
// part of each "on" model switches to the native FullBright shader (as Late Night neon does), with
// BloomFactor 0 (1 overexposed white textures by day). The grocery "off" model hides the TS2 null overlay (alpha 0 in TS2, opaque grey in TS3).
// Usage: NeonSignTool0393 <in> <out> lit|hide <vertexCount>
class Ref:IEqualityComparer<IRCOLBlock>{public bool Equals(IRCOLBlock x,IRCOLBlock y){return ReferenceEquals(x,y);}public int GetHashCode(IRCOLBlock o){return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);}}
class NeonSignTool0393{
 static byte[] Bytes(IRCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static IEnumerable<IRCOLBlock> Materials(GenericRCOLResource r,GenericRCOLResource.ChunkReference reference){
  var block=GenericRCOLResource.ChunkReference.GetBlock(r,reference);
  if(block is MATD){yield return block;yield break;}
  var mtst=block as MTST;if(mtst==null)throw new InvalidDataException("Unexpected material block");
  yield return GenericRCOLResource.ChunkReference.GetBlock(r,mtst.Index);
  foreach(var e in mtst.Entries)yield return GenericRCOLResource.ChunkReference.GetBlock(r,e.Index);
 }
 static void Main(string[] a){
  var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));string mode=a[2];int vertices=int.Parse(a[3]);
  if(mode=="list"){foreach(var e in r.ChunkEntries){var m=e.RCOLBlock as MLOD;if(m==null)continue;int i=0;foreach(var mesh in m.Meshes){var mats=Materials(r,mesh.MaterialIndex).Distinct(new Ref()).Select(x=>{var d=(MATD)x;return d.Shader+"["+string.Join(",",d.Mtnf.SData.Select(f=>f.Field+"="+f.ToString().Replace("\n"," ").Replace("\r","")))+"]";});if(i==0){int j=0;foreach(var k in r.Resources)Console.WriteLine("TGI "+(j++)+" "+k);}Console.WriteLine("MESH "+(i++)+" vertices="+mesh.VertexCount+" prims="+mesh.PrimitiveCount+" states="+mesh.GeometryStates.Count+" mats="+string.Join(" | ",mats));}}return;}
  var before=r.ChunkEntries.Select(e=>Bytes(e.RCOLBlock)).ToArray();var touched=new HashSet<IRCOLBlock>(new Ref());int hit=0;
  foreach(var e in r.ChunkEntries){var m=e.RCOLBlock as MLOD;if(m==null)continue;
   foreach(var mesh in m.Meshes){if((int)mesh.VertexCount!=vertices)continue;hit++;
    if(mode=="hide"){mesh.PrimitiveCount=0;foreach(var g in mesh.GeometryStates)g.PrimitiveCount=0;touched.Add(m);continue;}
    foreach(var b in Materials(r,mesh.MaterialIndex).Distinct(new Ref()).ToList()){var d=(MATD)b;
     foreach(var o in m.Meshes)if(o!=mesh&&Materials(r,o.MaterialIndex).Contains(b,new Ref()))throw new InvalidDataException("Material shared with another mesh");
     if(d.Shader!=ShaderType.Phong)throw new InvalidDataException("Expected Phong, got "+d.Shader);
     d.Shader=ShaderType.FullBright;var data=d.Mtnf.SData;for(int i=data.Count-1;i>=0;i--)if(data[i].Field==FieldType.BloomFactor)data.RemoveAt(i);
     data.Add(new ElementFloat(1,null,FieldType.BloomFactor,0f));touched.Add(b);}
   }
  }
  if(hit!=1)throw new InvalidDataException("Expected one mesh with "+vertices+" vertices, found "+hit);
  using(var s=r.Stream)using(var f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}
  var read=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[1])));int changed=0;
  for(int i=0;i<before.Length;i++)if(!before[i].SequenceEqual(Bytes(read.ChunkEntries[i].RCOLBlock))){changed++;if(!touched.Contains(r.ChunkEntries[i].RCOLBlock))throw new InvalidDataException("Unexpected change in chunk "+i);}
  Console.WriteLine("NEON "+mode+" vertices="+vertices+" chunks="+changed);
 }
}
