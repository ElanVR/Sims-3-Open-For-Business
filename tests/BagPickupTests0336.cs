using System;using Elanvr.OpenForBusiness;
public static class BagPickupTests0336
{
 static int checks;static void Check(bool ok,string s){if(!ok)throw new Exception(s);checks++;}
 public static void Main(){
  var i=new CleanupProbe{Actor=new Sim(),Target=new Bag()};Check(i.Execute()&&i.Target.Settled&&i.Target.Settles==1,"native pickup accepts own cleanup when StandardEntry does not preoccupy bag");Check(i.Entries==1&&i.Exits==1&&i.Begins==1&&i.Ends==1,"balanced interaction and commodity lifecycle");
  i=new CleanupProbe{Actor=new Sim(),Target=new Bag{InUse=true}};Check(!i.Execute()&&!i.Target.Settled,"native foreign use still prevents pickup");
  i=new CleanupProbe{Actor=new Sim{Route=false},Target=new Bag()};Check(!i.Execute()&&i.Entries==0&&!i.Target.Settled,"route failure cannot settle items");
  i=new CleanupProbe{Actor=new Sim(),Target=new Bag{Abandoned=false}};Check(!i.Execute()&&!i.Target.Settled,"no cleanup of a carried/live customer bag");
  Bootstrap.Ready=false;i=new CleanupProbe{Actor=new Sim(),Target=new Bag()};Check(i.Execute()&&!i.Target.Settled&&i.Target.Added,"world shutdown retains abandoned escrow instead of settling it");Bootstrap.Ready=true;
  Console.WriteLine(checks+" production bag cleanup assertions; native routing/carry/escrow boundaries simulated.");
 }
}
namespace Elanvr.OpenForBusiness
{
 public class Sim{public bool Route=true;public string Position="here";public Description SimDescription=new Description();public bool RouteToObjectRadius(Bag b,int r){return Route;}}
 public class Description{public ulong SimDescriptionId=1;}public class Bag{public bool Abandoned=true,InUse,Settled,Added;public int Settles;public ulong ObjectId=2;public void UnParent(){}public void Settle(){Settled=true;Settles++;}public void SetPosition(string p){}public void AddToWorld(){Added=true;}}
 public static class Bootstrap{public static bool Ready=true;public static void Trace(string s){}}
 public static class CarrySystem{public static bool PickUp(Sim s,Bag b){if(b.InUse)return false;b.InUse=true;return true;}}
 public static class CustomerBasket{public static void ExitCarry(Sim s,Bag b){b.InUse=false;}}public static class ShoppingBagPosture{public static void Release(Sim s,Bag b){}}
 public partial class CleanupProbe{public Sim Actor;public Bag Target;public int Entries,Exits,Begins,Ends;public bool Execute(){return Run();}public void StandardEntry(){StandardEntry(true);}public void StandardEntry(bool add){Entries++;if(add)Target.InUse=true;}public void StandardExit(){Exits++;Target.InUse=false;}public void BeginCommodityUpdates(){Begins++;}public void EndCommodityUpdates(bool done){Ends++;}}
}
