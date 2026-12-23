// Modify only the original OFB catalog price in an already approved OBJD.
using System;using System.IO;using CatalogResource;
class ClothingPriceTool{
 static void Main(string[] args){var raw=File.ReadAllBytes(args[0]);var obj=new ObjectCatalogResource(1,new MemoryStream(raw));if(obj.CommonBlock.Price!=3000)throw new InvalidDataException("Expected basic rack price 3000");obj.CommonBlock.Price=2500;var stream=obj.Stream;stream.Position=0;using(var file=File.Create(args[1]))stream.CopyTo(file);}
}
