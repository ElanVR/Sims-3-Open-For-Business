// Execute the installed metadata parser, swap, serializer and apply wrapper.
// IWorld is the recorded native boundary: the game/render engine is not run.
using System;using System.IO;using System.Linq;using System.Reflection;using System.Globalization;using System.Collections;using System.Collections.Generic;using System.Xml;using System.Web.Script.Serialization;
using System.Runtime.Remoting.Proxies;using System.Runtime.Remoting.Messaging;
using Sims3.Metadata;using Sims3.SimIFace;
class NativeDesignOracle0252 {
 static string refs;static JavaScriptSerializer J=new JavaScriptSerializer{MaxJsonLength=80000000};
 static void Main(string[] a){refs=a[0];AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>Assembly.LoadFrom(Path.Combine(refs,new AssemblyName(e.Name).Name+".dll"));System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;Run(a[1]);}
 class WorldBoundary:RealProxy {
  public string Built,Applied;public int Patterns,Maps;public WorldBoundary():base(typeof(IWorld)){}
  public override IMessage Invoke(IMessage message){var m=(IMethodCallMessage)message;object ret=null;
   switch(m.MethodName){case "DesignModeSwap_Create":ret=1u;break;case "DesignModeSwap_Release":break;case "DesignModeSwap_GetPatternKey":ret=new ResourceKey(0x12345678,0x0341acc9,0);break;case "DesignModeSwap_SetNewPattern":Patterns++;ret=true;break;case "DesignModeSwap_SetNewCompositor":Maps++;ret=true;break;case "DesignModeSwap_StartMaterialBuild":Built=(string)m.Args[1];ret=true;break;case "DesignModeSwap_ApplyToObject":Applied=Built;break;default:throw new InvalidOperationException("Unexpected native call "+m.MethodName);}
   return new ReturnMessage(ret,null,0,m.LogicalCallContext,m);
  }
 }
 static void Check(bool value,string why){if(!value)throw new InvalidDataException(why);}
 static Dictionary<string,Complate> Parse(string text){var d=new Dictionary<string,Complate>();string root=Complate.ProcessPreset(text,d);Check(!string.IsNullOrEmpty(root)&&d.ContainsKey(root),"Native preset parse failed");return d;}
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(string plan){
  var spec=(Dictionary<string,object>)J.DeserializeObject(File.ReadAllText(plan));var world=new WorldBoundary();AppDomain.CurrentDomain.SetData("World",world.GetTransparentProxy());var reports=new List<object>();
  foreach(Dictionary<string,object> row in(object[])spec["cache"]){var comp=new Complate();comp.Parse(File.ReadAllText((string)row["file"]));var k=new ResourceKey(Convert.ToUInt64((string)row["instance"],16),0x0333406c,0);typeof(Complate).GetField("mKey",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(comp,k);typeof(Complate).GetMethod("SetCachedComplate",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{k,comp});}
  foreach(Dictionary<string,object> row in(object[])spec["tasks"]){
   string text=File.ReadAllText((string)row["preset"]);var dict=Parse(text);string name=Complate.ProcessPreset(text,dict);var root=dict[name];bool expected=(bool)row["valid"];var pats=new SortedList<string,Complate>();foreach(var v in dict)if(v.Key!=name)pats.Add(v.Key,v.Value);
   int beforePatterns=world.Patterns,beforeMaps=world.Maps;world.Built=world.Applied=null;bool ok;
   using(var swap=new DesignModeSwap()){ok=Complate.SetupDesignSwap(swap,pats,text,true,null);Check(ok==expected,"Native SetupDesignSwap result mismatch: "+row["preset"]);if(ok){Check(world.Patterns>beforePatterns&&world.Maps>beforeMaps,"Missing native material submissions");swap.ApplyToObject();Check(world.Applied!=null,"Apply did not receive committed preset");}}
   if(expected){var committed=Parse(world.Applied);string rootName=Complate.ProcessPreset(world.Applied,committed);Check(committed[rootName].Equals(root),"Native roundtrip changed material values");var saved=new XmlDocument();saved.LoadXml("<preset />");committed[rootName].AddToPreset(saved,committed);var loaded=Parse(saved.OuterXml);string loadedName=Complate.ProcessPreset(saved.OuterXml,loaded);Check(loaded[loadedName].Equals(root),"Native save/load changed material values");Check(loaded["Pattern A"].Equals(dict["Pattern A"]),"Pattern lost on save/load");string output=(string)row["roundtrip"];File.WriteAllText(output,saved.OuterXml);
    if(row.ContainsKey("exports")){
     uint group=Convert.ToUInt32(row["group"]);root.Process();Hashtable maps=root.CreateTextureCompositors(group);foreach(Dictionary<string,object> export in(object[])row["exports"]){string mapName=(string)export["map"];TextureCompositor c;
      if(mapName=="Pattern A"){var p=dict["Pattern A"];p.Process();c=p.CreateTextureCompositor(null,null,group);}else c=(TextureCompositor)maps[mapName];Check(c!=null,"Missing processed compositor "+mapName);File.WriteAllBytes((string)export["file"],c.ExportData(null,null,null));
     }
    }
   }
   reports.Add(new{preset=row["preset"],expected=expected,native_swap_accepted=ok,patterns=pats.Count,pattern_submissions=world.Patterns-beforePatterns,compositor_submissions=world.Maps-beforeMaps,apply_and_roundtrip_checked=expected});
  }
  File.WriteAllText((string)spec["report"],J.Serialize(new{status="PASS",cases=reports.Count,results=reports,real_metadata_assembly=true,native_world_recorded=true,game_executed=false}));Console.WriteLine("Native metadata validation/commit replay PASS: "+reports.Count+" cases");
 }
}
