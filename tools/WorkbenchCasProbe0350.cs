// Build-time CASP metadata reader. The wrapper sources retain their GPL header
// in the isolated research directory; no s3pi library is added to the mod DLL.
using System;using System.IO;using System.Collections.Generic;using System.Web.Script.Serialization;
using CASPartResource;
class WorkbenchCasProbe0350
{
 static void Main(string[] args)
 {
  var serializer=new JavaScriptSerializer();serializer.MaxJsonLength=10000000;var parts=new List<object>();
  foreach(string path in args){var part=new CASPartResource.CASPartResource(1,new MemoryStream(File.ReadAllBytes(path)));var keys=new List<object>();foreach(var key in part.TGIBlocks)keys.Add(new{type=key.ResourceType,group=key.ResourceGroup,instance=key.Instance.ToString("X16")});
   var lods=new List<object>();foreach(var lod in part.LODInfo){var assets=new List<object>();foreach(var asset in lod.LODAssets)assets.Add(new{sorting=asset.Sorting.ToString(),spec=asset.SpecLevel.ToString(),shadow=asset.CastShadow.ToString()});lods.Add(new{level=lod.Level,destination=lod.DestTexture.ToString(),assets=assets});}
   var presets=new List<object>();foreach(var preset in part.Presets)presets.Add(new{xml=preset.XmlFile.ReadToEnd(),index=preset.Unknown1});
   parts.Add(new{file=path,version=part.Version,name=part.Unknown1,clothing=part.Clothing.ToString(),dataType=part.DataType.ToString(),ageGender=part.AgeGender.ToString(),categories=part.ClothingCategory.ToString(),overlay=part.OverlayPriority,vpxy=new List<byte>(part.VPXYIndexes),diffuse=new List<byte>(part.Diffuse1Indexes),specular=new List<byte>(part.Specular1Indexes),bonds=new List<byte>(part.BONDIndexes),blends=new[]{part.BlendInfoFatIndex,part.BlendInfoFitIndex,part.BlendInfoThinIndex,part.BlendInfoSpecialIndex},keys=keys,lods=lods,presets=presets});
  }
  Console.WriteLine(serializer.Serialize(parts));
 }
}
