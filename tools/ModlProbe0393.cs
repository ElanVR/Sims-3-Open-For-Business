using System;using System.IO;using System.Linq;using s3pi.Interfaces;using s3pi.GenericRCOLResource;using meshExpImp.ModelBlocks;
// 0.39.3 probe: list MODL LOD entries and the resource each one points to.
class ModlProbe0393{static void Main(string[] a){var r=new GenericRCOLResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
 Console.WriteLine("internal="+r.ChunkEntries.Count+" external="+r.Resources.Count);
 for(int i=0;i<r.Resources.Count;i++)Console.WriteLine(" ext["+i+"] "+r.Resources[i]);
 foreach(var e in r.ChunkEntries){var m=e.RCOLBlock as MODL;if(m==null)continue;Console.WriteLine(m["Value"]);}}}
