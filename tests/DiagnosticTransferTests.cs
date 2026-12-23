// Exact diagnostic membership method extracted from production; no TS3 engine.
using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;
class DiagnosticTransferTests
{
 static int checks;
 static void Check(bool actual,bool expected,string label){if(actual!=expected)throw new Exception(label);checks++;}
 static void Main(){
  Household buyerHome=new Household(),otherHome=new Household();
  buyerHome.SharedFamilyInventory=new SharedFamilyInventory{OwnerHousehold=buyerHome,Inventory=new Inventory()};
  VisitData visit=new VisitData{Sim=new Sim{Household=buyerHome,Inventory=new Inventory()}};
  GameObject obj=new GameObject();string detail;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"untransferred original fails");
  visit.Sim.Inventory.Items.Add(obj);
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),true,"exact original in personal container passes");
  Check(detail.Contains("personalContains=True")&&detail.Contains("destination=personal"),true,"personal destination is explicit");
  visit.Sim.Inventory.Items.Clear();buyerHome.SharedFamilyInventory.Inventory.Items.Add(obj);
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),true,"out-of-world family object without ItemComp passes");
  Check(detail.Contains("familyContains=True")&&detail.Contains("destination=family"),true,"family destination is explicit");
  buyerHome.SharedFamilyInventory.OwnerHousehold=otherHome;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"wrong household container fails");
  buyerHome.SharedFamilyInventory.OwnerHousehold=buyerHome;buyerHome.SharedFamilyInventory.HasBeenDestroyed=true;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"destroyed family owner fails");
  buyerHome.SharedFamilyInventory.HasBeenDestroyed=false;obj.HasBeenDestroyed=true;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"purged original cannot pass even if a stale reference remains");
  Check(detail.Contains("destroyed=True"),true,"purge is visible in report");
  obj.HasBeenDestroyed=false;buyerHome.SharedFamilyInventory.Inventory.Items.Clear();buyerHome.SharedFamilyInventory.Inventory.Items.Add(new GameObject());
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"different product of same type cannot replace original identity");
  Check(CheckoutDiagnostics.Arrived(visit,null,out detail),false,"null original fails");
  Check(CheckoutDiagnostics.Arrived(null,obj,out detail),false,"missing visit fails");
  visit.Sim.Household=null;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"missing household cannot imply family membership");
  visit.Sim.Inventory.Items.Add(obj);
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),true,"personal membership does not depend on family storage");
  visit.Sim.Inventory=null;visit.Sim=null;
  Check(CheckoutDiagnostics.Arrived(visit,obj,out detail),false,"missing buyer fails");
  Console.WriteLine(checks+" original merchandise diagnostic assertions passed (production method; native containers simulated)");
 }
}
namespace Elanvr.OpenForBusiness {
 public class VisitData{public Sim Sim;}
 public static partial class CheckoutDiagnostics{public static bool Arrived(VisitData visit,GameObject obj,out string detail){return GoodsArrived(visit,obj,out detail);}}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed;}}
namespace Sims3.Gameplay{public class Inventory{public readonly List<GameObject>Items=new List<GameObject>();public bool Contains(GameObject obj){return Items.Contains(obj);}}}
namespace Sims3.Gameplay.Core{public class Household{public SharedFamilyInventory SharedFamilyInventory;}public class SharedFamilyInventory{public bool HasBeenDestroyed;public Household OwnerHousehold;public Inventory Inventory;}}
namespace Sims3.Gameplay.Actors{public class Sim{public Household Household;public Inventory Inventory;}}
