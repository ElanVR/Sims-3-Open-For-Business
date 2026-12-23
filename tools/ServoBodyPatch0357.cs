// Build-time CASP patch: native body IK targets and a neutral multiplier.
using System;using System.IO;using System.Xml.Linq;using CASPartResource;using s3pi.Interfaces;
class ServoBodyPatch0357{
 static void Main(string[] a){
  var p=new CASPartResource.CASPartResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  if(p.Presets.Count!=1)throw new InvalidDataException("Expected one private preset");
  var xml=XElement.Parse(p.Presets[0].XmlFile.ReadToEnd());int changes=0;
  foreach(var v in xml.Descendants("value"))if((string)v.Attribute("key")=="Multiplier"){v.SetAttributeValue("value","key:00B2D882:00000000:"+a[2]);changes++;}
  if(changes!=1)throw new InvalidDataException("Body multiplier missing");
  p.Presets.Clear();p.Presets.Add(new CASPartResource.CASPartResource.Preset(1,null,xml.ToString(SaveOptions.DisableFormatting),0));
  p.TGIBlocks.Add(new TGIBlock(1,null,"IGT",0x00B2D882,0,Convert.ToUInt64(a[2],16)));
  int index=p.TGIBlocks.Count;if(index>=256)throw new InvalidDataException("CASP key capacity");
  p.TGIBlocks.Add(new TGIBlock(1,null,"IGT",0x0355E0A6,0,Convert.ToUInt64(a[3],16)));
  p.BONDIndexes.Clear();for(int i=0;i<5;i++)p.BONDIndexes.Add((byte)index);
  using(var s=p.Stream)using(var f=File.Create(a[1])){s.Position=0;s.CopyTo(f);}
 }
}
