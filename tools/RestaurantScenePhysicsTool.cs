using System;using System.IO;using s3pi.GenericRCOLResource;using s3pi.Interfaces;
class RestaurantScenePhysicsTool
{
 static void Main(string[] a){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));ulong slots=Convert.ToUInt64(a[2],16);
  foreach(var chunk in r.ChunkEntries){VPXY v=chunk.RCOLBlock as VPXY;if(v==null)continue;int found=0;
   // VPXY's internal table is TGI, while RCOL's outer table is ITG. Reuse
   // the native active RSLT entry and its serialization instead of appending
   // an ITG block that the engine reads as an entirely different resource.
   foreach(var entry in v.Entries){VPXY.Entry01 direct=entry as VPXY.Entry01;if(direct==null)continue;TGIBlock key=v.TGIBlocks[direct.TGIIndex];if(key.ResourceType!=0xD3044521)continue;key.Instance=slots;key.ResourceGroup=0;found++;}
   if(found!=1)throw new InvalidDataException("VPXY must contain exactly one active native RSLT entry");
  }
  using(var s=r.Stream)using(var output=File.Create(a[1])){s.Position=0;s.CopyTo(output);}
 }
}
