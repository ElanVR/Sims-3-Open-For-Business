// Native boundary simulation; WorkbenchProductMenu is the actual production file.
using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Sims3.Gameplay.Actors{public class Sim{}}
namespace Sims3.Gameplay.Autonomy{public class InteractionObjectPair{public object InteractionDefinition,Target;public InteractionObjectPair(object d,object t){InteractionDefinition=d;Target=t;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class WorkbenchArtifact{public bool HasBeenDestroyed,InProgress;public object Parent;}
 public class OFBWorkbench{public bool HasBeenDestroyed;public WorkbenchArtifact Output;public Order Order;}
 public class Order{public bool Finished;public int RecipeId;}
}
namespace Elanvr.OpenForBusiness{
 public class WorkbenchInteraction{public enum Command{Sell,Store}public class Definition{
  public Command Action;public int RecipeId;public WorkbenchArtifact ExpectedOutput;public static bool Permit=true;public static int Tests;
  public Definition(Command a,int r){Action=a;RecipeId=r;}public bool Available(Sim a,OFBWorkbench t){Tests++;return Permit;}
 }}
}
class Tests{
 static int Checks;static void Check(bool b,string s){Checks++;if(!b)throw new Exception("FAIL: "+s);}
 static void Main(){
  for(int recipe=1;recipe<=18;recipe++){
   var sim=new Sim();var product=new WorkbenchArtifact();var station=new OFBWorkbench{Output=product,Order=new Order{Finished=true,RecipeId=recipe}};product.Parent=station;
   var native=new InteractionObjectPair(new object(),product);var list=new List<InteractionObjectPair>{native};
   WorkbenchInteraction.Definition.Permit=true;WorkbenchInteraction.Definition.Tests=0;
   WorkbenchProductMenu.Append(sim,product,list);Check(list.Count==2&&list[0]==native,"preserve native menu");
   var d=list[1].InteractionDefinition as WorkbenchInteraction.Definition;
   Check(d!=null&&d.Action==WorkbenchInteraction.Command.Sell&&d.RecipeId==recipe,"original sell command");
   Check(list[1].Target==station&&d.ExpectedOutput==product,"route to station and pin exact product");
   Check(WorkbenchInteraction.Definition.Tests==1,"delegate access to real station test boundary");
   for(int i=0;i<10;i++)WorkbenchProductMenu.Append(sim,product,list);Check(list.Count==2,"no duplicate on repeat");
  }
  foreach(string fault in new[]{"no_actor","no_product","destroyed","in_progress","floor","other_parent","station_destroyed","wrong_output","no_order","unfinished","permission"}){
   var sim=new Sim();var p=new WorkbenchArtifact();var s=new OFBWorkbench{Output=p,Order=new Order{Finished=true,RecipeId=1}};p.Parent=s;WorkbenchInteraction.Definition.Permit=true;
   if(fault=="no_actor")sim=null;if(fault=="no_product")p=null;if(fault=="destroyed")p.HasBeenDestroyed=true;if(fault=="in_progress")p.InProgress=true;
   if(fault=="floor")p.Parent=null;if(fault=="other_parent")p.Parent=new object();if(fault=="station_destroyed")s.HasBeenDestroyed=true;if(fault=="wrong_output")s.Output=new WorkbenchArtifact();if(fault=="no_order")s.Order=null;if(fault=="unfinished")s.Order.Finished=false;if(fault=="permission")WorkbenchInteraction.Definition.Permit=false;
   var list=new List<InteractionObjectPair>();WorkbenchProductMenu.Append(sim,p,list);Check(list.Count==0,"hide invalid context: "+fault);
  }
  WorkbenchProductMenu.Append(new Sim(),new WorkbenchArtifact(),null);
  Console.WriteLine("PASS: "+Checks+" product menu checks; station permission/native menu boundaries simulated");
 }
}
