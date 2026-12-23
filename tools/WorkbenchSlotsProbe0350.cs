// Independent S3PI reader; does not use the factory's JSON or serializer.
using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
class WorkbenchSlotsProbe0350
{
 static Dictionary<string,object> Row(RSLT.Part p){return new Dictionary<string,object>{{"slot",p.SlotName},{"bone",p.BoneName},{"matrix",new float[]{p.X.Rot1,p.X.Rot2,p.X.Rot3,p.X.Pos,p.Y.Rot1,p.Y.Rot2,p.Y.Rot3,p.Y.Pos,p.Z.Rot1,p.Z.Rot2,p.Z.Rot3,p.Z.Pos}}};}
 static void Main(string[] paths){var result=new List<object>();foreach(string path in paths){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(path)));foreach(var e in r.ChunkEntries){var s=e.RCOLBlock as RSLT;if(s==null)continue;var routes=new List<object>();var containers=new List<object>();foreach(var p in s.Routes)routes.Add(Row(p));foreach(var p in s.Containers)containers.Add(Row(p));result.Add(new{file=path,routes=routes,containers=containers,effects=s.Effects.Count,ik=s.InverseKineticsTargets.Count});}}Console.Write(new JavaScriptSerializer().Serialize(result));}
}
