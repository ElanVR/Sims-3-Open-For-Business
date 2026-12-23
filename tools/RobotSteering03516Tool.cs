using System;using System.IO;using ObjKeyResource;
class RobotSteering03516Tool {
 static int Checks;static void Check(bool b,string m){Checks++;if(!b)throw new InvalidDataException(m);}
 static ObjKeyResource.ObjKeyResource Read(string p){return new ObjKeyResource.ObjKeyResource(1,new MemoryStream(File.ReadAllBytes(p)));}
 static byte[] Bytes(ObjKeyResource.ObjKeyResource k){using(var m=new MemoryStream()){var s=k.Stream;s.Position=0;s.CopyTo(m);return m.ToArray();}}
 static bool Same(byte[] a,byte[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
 static void Validate(ObjKeyResource.ObjKeyResource k){int steering=0,sim=0,data=0;foreach(var c in k.Components){if(c.Element==ObjKeyResource.ObjKeyResource.Component.Steering)steering++;if(c.Element==ObjKeyResource.ObjKeyResource.Component.Sim)sim++;}Check(steering==1,"exactly one native Steering");Check(sim==0,"no native Sim identity");foreach(var d in k.ComponentData)if(d.Key=="steeringInstance"){data++;var typed=d as ObjKeyResource.ObjKeyResource.CDTSteeringInstance;Check(typed!=null&&typed.Data=="Sim","native steering instance type and profile");}Check(data==1,"one steeringInstance");}
 static bool Rejected(ObjKeyResource.ObjKeyResource k){try{Validate(k);return false;}catch(InvalidDataException){return true;}}
 static void Main(string[] a){Directory.CreateDirectory(a[1]);foreach(string input in Directory.GetFiles(a[0],"robot_*.objk")){var k=Read(input);Check(Rejected(k),"previous static body rejected");int nc=k.Components.Count,nd=k.ComponentData.Count;
 k.Components.Add(new ObjKeyResource.ObjKeyResource.ComponentElement(1,null,ObjKeyResource.ObjKeyResource.Component.Steering));k.ComponentData.Add(new ObjKeyResource.ObjKeyResource.CDTSteeringInstance(1,null,"steeringInstance",3,"Sim"));Validate(k);
 string output=Path.Combine(a[1],Path.GetFileName(input));File.WriteAllBytes(output,Bytes(k));var reread=Read(output);Validate(reread);
 reread.ComponentData.RemoveAt(nd);Check(Rejected(reread),"missing instance rejected");reread.ComponentData.Add(new ObjKeyResource.ObjKeyResource.CDTString(1,null,"steeringInstance",0,"Sim"));Check(Rejected(reread),"wrong serialized control code rejected");reread=Read(output);reread.Components.Add(new ObjKeyResource.ObjKeyResource.ComponentElement(1,null,ObjKeyResource.ObjKeyResource.Component.Steering));Check(Rejected(reread),"duplicate native component rejected");
 reread=Read(output);reread.Components.RemoveAt(nc);reread.ComponentData.RemoveAt(nd);Check(Same(Bytes(reread),File.ReadAllBytes(input)),"all previous component data and TGIs identical");Console.WriteLine("PATCH PASS "+Path.GetFileName(input));}
 foreach(string input in new[]{"original_000000000098A9BD.objk","original_000000000098B27C.objk"}){Validate(Read(Path.Combine(a[0],input)));Console.WriteLine("NATIVE NON-SIM PASS "+input);}Console.WriteLine("PASS: "+Checks+" resource checks including negative controls; native game not executed");
 }
}
