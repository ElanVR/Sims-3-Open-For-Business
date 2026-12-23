using System;using System.IO;using System.Linq;using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class CarBulb0253{
 static byte[] Bytes(ARCOLBlock b){using(var s=b.UnParse())using(var m=new MemoryStream()){s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static void Main(string[] a){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));uint name=Convert.ToUInt32(a[2],16);int count=0;var before=r.ChunkEntries.Select(e=>Bytes(e.RCOLBlock)).ToArray();
  foreach(var e in r.ChunkEntries){var m=e.RCOLBlock as MATD;if(m!=null&&m.MaterialNameHash==name){m.Shader=ShaderType.FullBright;count++;}}
  if(count!=1)throw new InvalidDataException("Expected the independent bulb material");using(var s=r.Stream)using(var f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}
  var read=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[1])));for(int i=0;i<before.Length;i++){var m=read.ChunkEntries[i].RCOLBlock as MATD;if(m!=null&&m.MaterialNameHash==name)m.Shader=ShaderType.Phong;if(!before[i].SequenceEqual(Bytes(read.ChunkEntries[i].RCOLBlock)))throw new InvalidDataException("Changed beyond bulb shader");}Console.WriteLine("Only bulb shader changed; beam, geometry and compositor links exact");
 }
}
