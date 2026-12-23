using System;using System.IO;using System.Linq;using System.Web.Script.Serialization;
using s3pi.GenericRCOLResource;
class GlyphShaderProbe{
 static float[] Data(ShaderData p){var a=p as ElementFloat;if(a!=null)return new[]{a.Data};var b=p as ElementFloat2;if(b!=null)return new[]{b.Data0,b.Data1};var c=p as ElementFloat3;if(c!=null)return new[]{c.Data0,c.Data1,c.Data2};var d=p as ElementFloat4;if(d!=null)return new[]{d.Data0,d.Data1,d.Data2,d.Data3};return null;}
 static void Main(string[] args){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(args[0])));Console.WriteLine(new JavaScriptSerializer().Serialize(r.ChunkEntries.Where(c=>c.RCOLBlock is MATD).Select(c=>{var m=(MATD)c.RCOLBlock;return new{shader=m.Shader.ToString(),parameters=m.Mtnf.SData.Select(s=>new{field=s.Field.ToString(),type=s.GetType().Name,data=Data(s)}).ToArray()};}).ToArray()));}
}
