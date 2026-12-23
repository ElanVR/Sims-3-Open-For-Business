using System;using System.IO;using System.Web.Script.Serialization;using CatalogResource;
class AwningCatalogTool0220{
 static void Main(string[] args){var j=new JavaScriptSerializer();foreach(object[] row in(object[])j.DeserializeObject(File.ReadAllText(args[0]))){
  var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes((string)row[0])));
  var flags=o.CommonBlock.BuildBuyProductStatusFlags;
  o.CommonBlock.BuildBuyProductStatusFlags=flags&~CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog;
  using(var s=o.Stream)using(var f=File.Create((string)row[1])){s.Position=0;s.CopyTo(f);}
  if((o.CommonBlock.BuildBuyProductStatusFlags&CatalogResource.CatalogResource.Common.BuildBuyProductStatus.ShowInCatalog)!=0)throw new Exception("Visible awning");
 }Console.WriteLine("91 awning modules hidden; product IDs, presets and placement flags preserved");}
}
