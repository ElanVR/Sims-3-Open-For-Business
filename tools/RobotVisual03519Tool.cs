using System;using System.IO;using CatalogResource;using ObjKeyResource;
class RobotVisual03519Tool {
 static void Save(Stream s,string p){s.Position=0;using(var f=File.Create(p))s.CopyTo(f);}
 static void Main(string[] a){
  var o=new ObjectCatalogResource(1,new MemoryStream(File.ReadAllBytes(a[0])));
  var k=new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(a[1])));
  for(int i=k.Components.Count-1;i>=0;i--)if(k.Components[i].Element==ObjKeyResource.ObjKeyResource.Component.Steering)k.Components.RemoveAt(i);
  for(int i=k.ComponentData.Count-1;i>=0;i--)if(k.ComponentData[i].Key=="steeringInstance")k.ComponentData.RemoveAt(i);
  bool found=false;foreach(var d in k.ComponentData)if(String.Equals(d.Key,"ScriptClass",StringComparison.OrdinalIgnoreCase)){((ObjKeyResource.ObjKeyResource.CDTString)d).Data="Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp";found=true;}
  if(!found)throw new InvalidDataException("Missing original ScriptClass");
  o.InstanceName="ElanvrOFB"+a[3];o.TGIBlocks[(int)o.OBJKIndex].ResourceGroup=0;o.TGIBlocks[(int)o.OBJKIndex].Instance=Convert.ToUInt64(a[4]);
  Save(o.Stream,a[2]+".objd");Save(k.Stream,a[2]+".objk");
  // Independent serialized re-read: private prop has animation, no steering
  // and no Sim identity. All original model references remain unchanged.
  var reread=new ObjKeyResource.ObjKeyResource(1,File.OpenRead(a[2]+".objk"));
  int anim=0,sacs=0;foreach(var c in reread.Components){if(c.Element==ObjKeyResource.ObjKeyResource.Component.Steering||c.Element==ObjKeyResource.ObjKeyResource.Component.Sim)throw new InvalidDataException("Visual owns movement/Sim component");if(c.Element==ObjKeyResource.ObjKeyResource.Component.Animation)anim++;if(c.Element==ObjKeyResource.ObjKeyResource.Component.Sacs)sacs++;}
  if(anim!=1||sacs!=1)throw new InvalidDataException("Missing original animation components");
  for(int i=0;i<k.TGIBlocks.Count;i++)if(k.TGIBlocks[i].ToString()!=reread.TGIBlocks[i].ToString())throw new InvalidDataException("Model references changed");
  Console.WriteLine("PASS private original visual: "+a[3]);
 }
}
