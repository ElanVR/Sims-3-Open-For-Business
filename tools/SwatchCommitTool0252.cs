// Real native pattern blocks in the catalog; no changes to meshes or gameplay.
using System;using System.IO;using System.Linq;using System.Xml;using System.Globalization;using System.Collections.Generic;using System.Web.Script.Serialization;
using CatalogResource;using s3pi.Interfaces;
class SwatchCommitTool0252 {
 static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=80000000};
 static ObjectCatalogResource Read(string p){return new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static string K(IResourceKey k){return string.Format("key:{0:X8}:{1:X8}:{2:X16}",k.ResourceType,k.ResourceGroup,k.Instance);}
 static string F(float v){return v.ToString("R",CultureInfo.InvariantCulture);}
 static XmlElement Block(XmlDocument doc,CatalogResource.CatalogResource.MaterialBlock b,IList<TGIBlock> keys,bool pattern){
  var e=doc.CreateElement(pattern?"pattern":"complate");e.SetAttribute("name",b.Name);e.SetAttribute("reskey",K(keys[b.ComplateXMLIndex]));if(pattern)e.SetAttribute("variable",b.Pattern);
  foreach(var v in b.ComplateOverrides){string value=null;
   if(v is CatalogResource.CatalogResource.TC01_String)value=((CatalogResource.CatalogResource.TC01_String)v).Data;
   else if(v is CatalogResource.CatalogResource.TC03_TGIIndex)value=K(keys[((CatalogResource.CatalogResource.TC03_TGIIndex)v).TGIIndex]);
   else if(v is CatalogResource.CatalogResource.TC02_ARGB){uint c=((CatalogResource.CatalogResource.TC02_ARGB)v).ARGB;value=string.Join(",",new[]{F(((c>>16)&255)/255f),F(((c>>8)&255)/255f),F((c&255)/255f),F((c>>24)/255f)});}
   else if(v is CatalogResource.CatalogResource.TC07_Boolean)value=((CatalogResource.CatalogResource.TC07_Boolean)v).Unknown1.ToString();
   else if(v is CatalogResource.CatalogResource.TC04_Single)value=F(((CatalogResource.CatalogResource.TC04_Single)v).Unknown1);
   else if(v is CatalogResource.CatalogResource.TC05_XY){var x=(CatalogResource.CatalogResource.TC05_XY)v;value=F(x.Unknown1)+","+F(x.Unknown2);}
   else if(v is CatalogResource.CatalogResource.TC06_XYZ){var x=(CatalogResource.CatalogResource.TC06_XYZ)v;value=F(x.Unknown1)+","+F(x.Unknown2)+","+F(x.Unknown3);}
   else throw new InvalidDataException(v.GetType().Name);
   var child=doc.CreateElement("value");child.SetAttribute("key",v.VariableName);child.SetAttribute("value",value);e.AppendChild(child);
  }
  foreach(var child in b.MaterialBlocks)e.AppendChild(Block(doc,child,keys,true));return e;
 }
 static void Main(string[] a){
  if(a[0]=="batch"){foreach(object[] row in(object[])J.DeserializeObject(File.ReadAllText(a[1])))Main(row.Select(v=>(string)v).ToArray());return;}
  var o=Read(a[1]);
  if(a[0]=="catalog"){
   foreach(var m in o.Materials){var b=m.MaterialBlock;if(b.MaterialBlocks.Count!=0||b.ComplateOverrides.Any(v=>v.VariableName=="Pattern A"))throw new InvalidDataException("Pattern already exists");
    byte n=(byte)m.TGIBlocks.Count;m.TGIBlocks.Add(new TGIBlock(1,null,"TGI",0x0333406c,0,0x71d5efb6c391bc17));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC01_String(1,null,0,"Pattern A","Materials\\Miscellaneous\\solidColor_1"));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC07_Boolean(1,null,0,"Pattern A Enabled",true));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC07_Boolean(1,null,0,"Pattern A Linked",false));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC05_XY(1,null,0,"Pattern A Tiling",1,1));
    b.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC04_Single(1,null,0,"Pattern A Rotation",0));
    var p=new CatalogResource.CatalogResource.MaterialBlock(1,null,m.TGIBlocks);p.ComplateXMLIndex=n;p.Name="solidColor_1";p.Pattern="Pattern A";
    p.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC01_String(1,null,0,"filename","Materials\\Miscellaneous\\solidColor_1"));p.ComplateOverrides.Add(new CatalogResource.CatalogResource.TC02_ARGB(1,null,0,"Color",0xffffffff));b.MaterialBlocks.Add(p);
   }
   using(var s=o.Stream)using(var f=File.Create(a[2])){s.Position=0;s.CopyTo(f);}
   // Undo only the added data in the serialized candidate and prove exact catalog preservation.
   var check=Read(a[2]);foreach(var m in check.Materials){var b=m.MaterialBlock;b.MaterialBlocks.Clear();foreach(var v in b.ComplateOverrides.Where(v=>v.VariableName.StartsWith("Pattern A")).ToArray())b.ComplateOverrides.Remove(v);m.TGIBlocks.RemoveAt(m.TGIBlocks.Count-1);}
   using(var s=check.Stream)using(var buf=new MemoryStream()){s.Position=0;s.CopyTo(buf);if(!buf.ToArray().SequenceEqual(File.ReadAllBytes(a[1])))throw new InvalidDataException("Catalog changed beyond pattern channel");}
   Console.WriteLine(J.Serialize(new{file=a[2],preserved_catalog=true,presets=o.Materials.Count}));return;
  }
  if(a[0]=="presets"){
   Directory.CreateDirectory(a[2]);int n=0;foreach(var m in o.Materials){var doc=new XmlDocument();doc.LoadXml("<preset />");doc.DocumentElement.AppendChild(Block(doc,m.MaterialBlock,m.TGIBlocks,false));doc.Save(Path.Combine(a[2],(n++)+".xml"));}
   Console.WriteLine(J.Serialize(new{file=a[1],presets=n}));return;
  }
  throw new ArgumentException(a[0]);
 }
}
