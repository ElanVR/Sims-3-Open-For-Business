using System;using System.IO;using System.Linq;
using s3pi.GenericRCOLResource;
class GlyphMaterialTool{
 static void Param(MATD m,ShaderData p){for(int i=m.Mtnf.SData.Count-1;i>=0;i--)if(m.Mtnf.SData[i].Field==p.Field)m.Mtnf.SData.RemoveAt(i);m.Mtnf.SData.Add(p);}
 static float Number(string s){return float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);}
 static void Main(string[] a){
  var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  var native=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  var basis=native.ChunkEntries.Select(e=>e.RCOLBlock as MATD).Single(m=>m!=null&&m.Shader==ShaderType.Plumbob);
  float period=Number(a[2]);if(period<=0||float.IsNaN(period)||float.IsInfinity(period))throw new InvalidDataException("Invalid glyph rotation period");
  float[] c=a.Skip(3).Select(Number).ToArray();if(c.Length!=3||c.Any(x=>x<0||float.IsNaN(x)||float.IsInfinity(x)))throw new InvalidDataException("Invalid glyph colour");
  foreach(var e in r.ChunkEntries){var m=e.RCOLBlock as MATD;if(m==null)continue;
   var uv=m.Mtnf.SData.SingleOrDefault(p=>p.Field==FieldType.UVScales);
   // The native Plumbob vertex shader rotates position AND normal around Y.
   // Its bytecode takes GameTimeData.x * RotationSpeed in radians, so 2pi/T.
   m.Shader=ShaderType.Plumbob;
   // s3pi's MATD.Mtnf setter copies the existing value in this build.
   // Replace the actual parameter list so no donor texture fields survive.
   var parameters=new MTNF(1,null,basis.Mtnf);m.Mtnf.SData.Clear();
   foreach(var parameter in parameters.SData)m.Mtnf.SData.Add(parameter);
   if(uv!=null)Param(m,uv);
   Param(m,new ElementFloat3(1,null,FieldType.Diffuse,c[0],c[1],c[2]));
   Param(m,new ElementFloat(1,null,FieldType.RotationSpeed,(float)(2*Math.PI/period)));
   Param(m,new ElementFloat(1,null,FieldType.BounceAmountMeters,0));
   Param(m,new ElementFloat3(1,null,FieldType.Specular,0,0,0));
   Param(m,new ElementFloat(1,null,FieldType.FresnelOffset,0));
   Param(m,new ElementFloat(1,null,FieldType.RefractionDistortionScale,0));
   Param(m,new ElementFloat(1,null,FieldType.Transparency,1));
  }
  using(var s=r.Stream)using(var f=File.Create(a[0])){s.Position=0;s.CopyTo(f);}
 }
}
