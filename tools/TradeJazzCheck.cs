using System;using System.IO;using System.Collections.Generic;using System.Linq;
using s3pi.GenericRCOLResource;
class TradeJazzCheck
{
 static void Main(string[] args){int checks=0;var tags=new Dictionary<string,Type>{{"S_SM",typeof(JazzStateMachine)},{"S_AD",typeof(JazzActorDefinition)},{"S_St",typeof(JazzState)},{"S_DG",typeof(JazzDecisionGraph)},{"Play",typeof(JazzPlayAnimationNode)},{"Stop",typeof(JazzStopAnimationNode)}};
  foreach(string file in args){byte[] bytes=File.ReadAllBytes(file);uint n=BitConverter.ToUInt32(bytes,16);int table=20+(int)n*16;
   for(int i=0;i<n;i++){int offset=(int)BitConverter.ToUInt32(bytes,table+i*8),length=(int)BitConverter.ToUInt32(bytes,table+i*8+4);if(offset<20+n*24||offset+length>bytes.Length)throw new Exception("chunk bounds");byte[] raw=bytes.Skip(offset).Take(length).ToArray();string tag=System.Text.Encoding.ASCII.GetString(raw,0,4);using(var stream=new MemoryStream(raw)){JazzChunk chunk=(JazzChunk)Activator.CreateInstance(tags[tag],new object[]{1,null,stream});if(stream.Position!=length)throw new Exception("unconsumed Jazz chunk "+tag);if(chunk.ResourceType!=BitConverter.ToUInt32(bytes,28+i*16))throw new Exception("wrong Jazz resource type");using(Stream result=chunk.UnParse())using(var dest=new MemoryStream()){result.Position=0;result.CopyTo(dest);if(!raw.SequenceEqual(dest.ToArray()))throw new Exception("Jazz roundtrip "+tag);}}checks++;}
  }
  Console.WriteLine(checks+" Jazz chunks parsed and roundtripped with independent s3pi reader");
 }
}
