using System;using System.IO;using System.Xml;using System.Collections.Generic;
using Sims3.UI;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
namespace Sims3.SimIFace.CAS{[Flags]public enum CASAgeGenderFlags{None=0,Child=1,Adult=2,Elder=4,Male=16,Female=32,Cat=64,Dog=128,LittleDog=256,Human=1024}}
namespace Sims3.SimIFace{
 public class PersistableAttribute:Attribute{}public class ResetException:Exception{}public enum ProductVersion{EP5}public struct Vector3{}
 public struct ResourceKey{public string Name;public static ResourceKey CreateOutfitKeyFromProductVersion(string n,ProductVersion p){return new ResourceKey{Name=n};}}
 public static class GameUtils{public static bool Installed=true;public static int World=42;public static bool IsInstalled(ProductVersion p){return Installed;}public static int GetCurrentWorld(){return World;}}
 public static class World{public static bool ResourceExists(ResourceKey k){return true;}}
 public static class Simulator{public static XmlReader ReadXml(string s){return XmlReader.Create(new StringReader("<Breeds/>"));}}
}
namespace Sims3.UI{public static class TwoButtonDialog{public static int Calls;public static bool Answer=true;public static bool Show(string s,string a,string c){Calls++;return Answer;}}}
namespace Sims3.Gameplay.Core{public class Lot{public Vector3 EntryPoint(){return new Vector3();}}}
namespace Sims3.Gameplay.Utilities{public static class Localization{public static string LocalizeString(string s){return s;}}}
namespace Sims3.Gameplay.Actors{public class Sim{public bool HasBeenDestroyed;public Household Household;public SimDescription SimDescription;public Vector3 Position;public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.CAS{
 public class PetManager{public string BreedName;}
 public class SimDescription{
  public static Dictionary<ulong,SimDescription> Index=new Dictionary<ulong,SimDescription>();public static bool NullInstantiation;public static Action InstantiateYield;
  public ulong SimDescriptionId;public Household Household;public Sim CreatedSim;public CASAgeGenderFlags Species;public bool IsHuman{get{return Species==CASAgeGenderFlags.Human;}}public bool IsDead,AgingEnabled=true,Disposed;public PetManager PetManager=new PetManager();
  public static SimDescription Find(ulong id){SimDescription d;Index.TryGetValue(id,out d);return d;}public void Dispose(){Disposed=true;}public Sim Instantiate(Vector3 p){if(InstantiateYield!=null)InstantiateYield();if(NullInstantiation)return null;return CreatedSim=new Sim{Household=Household,SimDescription=this};}
 }
 public class Household{
  public static Household NpcHousehold,ActiveHousehold;public static Dictionary<ulong,Household> Index=new Dictionary<ulong,Household>();public ulong HouseholdId;public bool IsSpecialHousehold,Capacity=true,ThrowBeforeAdd,ThrowAfterAdd;public Sims3.Gameplay.Core.Lot LotHome=new Sims3.Gameplay.Core.Lot();public List<SimDescription> AllSimDescriptions=new List<SimDescription>();
  public static Household Find(ulong id){Household h;Index.TryGetValue(id,out h);return h;}
  public bool CanAddSpeciesToHousehold(CASAgeGenderFlags s,int count,bool pregnancies){return Capacity;}public static void CreateNpcHousehold(){if(NpcHousehold==null){NpcHousehold=new Household{HouseholdId=1,IsSpecialHousehold=true,LotHome=null};Index[1]=NpcHousehold;}}
  public bool CanAddSimDescriptionToHousehold(SimDescription d,bool p){return Capacity;}public void Add(SimDescription d){if(ThrowBeforeAdd)throw new Exception("add before");if(!AllSimDescriptions.Contains(d))AllSimDescriptions.Add(d);d.Household=this;if(d.CreatedSim!=null)d.CreatedSim.Household=this;if(ThrowAfterAdd)throw new Exception("add after");}public void RemoveSimKeepHousehold(SimDescription d){AllSimDescriptions.Remove(d);d.Household=null;if(d.CreatedSim!=null)d.CreatedSim.Household=null;}
 }
 public static class GeneticsPet{public static ulong Next=100;public static int Calls;public static bool Refuse;public static Action Yield;public static SimDescription Last;public static SimDescription MakeRandomPet(CASAgeGenderFlags a,CASAgeGenderFlags g,CASAgeGenderFlags s){Calls++;Last=Refuse?null:new SimDescription{Species=s,SimDescriptionId=Next++};if(Yield!=null)Yield();return Last;}public static SimDescription MakePet(CASAgeGenderFlags a,CASAgeGenderFlags g,CASAgeGenderFlags s,ResourceKey k){return MakeRandomPet(a,g,s);}public static void AssignRandomTraits(SimDescription p){}}
}
namespace Sims3.Gameplay.Socializing{public static class Relationship{public static void CheckAddHumanParentFlagOnAdoption(Sim buyer,Sim pet){}}}
namespace Sims3.Gameplay.PetSystems{public static class PetAdoption{public static int Events;public static Sim LastAdopter;public static bool ThrowEvent;public static bool CanAddPetInHouse(Household h){return h.Capacity;}public static bool PetAdoptionEnd(Sim pet,Sim buyer,bool stray){Events++;LastAdopter=buyer;if(ThrowEvent)throw new Exception("optional event listener");return true;}}}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static List<Action> Jobs=new List<Action>();public static int Errors;public static void Defer(Action a){Jobs.Add(a);}public static void Trace(string s){}public static void Error(string s,Exception e){Errors++;}public static void Drain(){List<Action> jobs=new List<Action>(Jobs);Jobs.Clear();foreach(Action j in jobs)j();}}
 public static class ModRemoval{public static bool InProgress;}public static class OFBLocalization{public static string Text(string s){return s;}}
 public class PetPurchaseData{public int World=42,Price=399;public ulong BuyerId,BuyerHouseholdId;public CASAgeGenderFlags Species=CASAgeGenderFlags.Cat,Gender=CASAgeGenderFlags.Female;public string OutfitName;public PetOwnershipData Animal;public Receipt Receipt=new Receipt();public bool Busy,Done,Refunded,BuyerRefunded,SellerRefunded,NeedsConfirmation,Confirmed;public double RetryAt;}
 public sealed class Data{public List<PetPurchaseData> PetPurchases=new List<PetPurchaseData>();}public static class Registry{public static Data Data=new Data();}
 public static class PetShop{
  private static bool Prompting;public static int Refunds;private static void Refund(PetPurchaseData p,Household h){if(!p.Refunded){p.Refunded=true;Refunds++;}}
  public static PetBreed Breed(CASAgeGenderFlags s,string outfit){return null;}public static void Tick(){ProcessPurchases();}
  /* PROCESS */
  /* FINISH */
 }
}
class PetDeliveryTests0320{
 static int Checks;static Household Buyer;static Sim Human;static void Check(bool ok,string why){Checks++;if(!ok)throw new Exception(why);}
 static Sim AddHuman(Household h,ulong id){SimDescription d=new SimDescription{SimDescriptionId=id,Species=CASAgeGenderFlags.Human};Sim s=new Sim{Household=h,SimDescription=d};d.CreatedSim=s;h.Add(d);SimDescription.Index[id]=d;return s;}
 static void Reset(){Bootstrap.Ready=true;Bootstrap.Generation=1;Bootstrap.Now=0;Bootstrap.Errors=0;Bootstrap.Jobs.Clear();Registry.Data=new Data();ModRemoval.InProgress=false;GameUtils.World=42;GeneticsPet.Calls=0;GeneticsPet.Yield=null;GeneticsPet.Refuse=false;SimDescription.NullInstantiation=false;SimDescription.InstantiateYield=null;SimDescription.Index.Clear();Household.Index.Clear();Household.NpcHousehold=null;Buyer=new Household{HouseholdId=7};Household.Index[7]=Buyer;Household.ActiveHousehold=Buyer;Human=AddHuman(Buyer,10);Sims3.UI.TwoButtonDialog.Calls=0;Sims3.UI.TwoButtonDialog.Answer=true;Sims3.Gameplay.PetSystems.PetAdoption.Events=0;Sims3.Gameplay.PetSystems.PetAdoption.ThrowEvent=false;Sims3.Gameplay.PetSystems.PetAdoption.LastAdopter=null;PetShop.Refunds=0;}
 static PetPurchaseData Paid(bool confirmation){PetPurchaseData p=new PetPurchaseData{BuyerId=10,BuyerHouseholdId=7,NeedsConfirmation=confirmation,Confirmed=!confirmation};p.Receipt.Completed=true;Registry.Data.PetPurchases.Add(p);return p;}
 static void Tick(){PetShop.Tick();Bootstrap.Drain();}
 static void Main(){
  Reset();PetPurchaseData p=Paid(true);Tick();Check(p.Confirmed&&GeneticsPet.Calls==0&&Sims3.UI.TwoButtonDialog.Calls==1,"confirmation persisted before native creation");Tick();Check(p.Done&&p.Animal.Committed&&p.Animal.Pet.Household==Buyer&&GeneticsPet.Calls==1,"accepted purchase delivered once");Tick();Check(!Registry.Data.PetPurchases.Contains(p)&&GeneticsPet.Calls==1,"done record removed without duplicate pet");
  Reset();p=Paid(true);Sims3.UI.TwoButtonDialog.Answer=false;Tick();Check(p.Refunded&&PetShop.Refunds==1&&GeneticsPet.Calls==0,"declined confirmation refunds before generation");Tick();Check(PetShop.Refunds==1,"decline refund not replayed");
  Reset();p=Paid(true);Tick();Buyer.ThrowAfterAdd=true;Tick();SimDescription failed=GeneticsPet.Last;Check(!p.Done&&p.Confirmed&&p.Animal==null&&failed.Disposed&&failed.Household==null,"Add callback failure after ownership rolls back and disposes candidate");Check(Buyer.AllSimDescriptions.Count==1,"failed Add left no unpaid extra household pet");Buyer.ThrowAfterAdd=false;Bootstrap.Now=11;Tick();Check(p.Done&&GeneticsPet.Calls==2&&Sims3.UI.TwoButtonDialog.Calls==1&&Buyer.AllSimDescriptions.Count==2,"retry creates one successor without repeating confirmation");
  Reset();p=Paid(false);Buyer.ThrowBeforeAdd=true;Tick();Check(p.Animal==null&&GeneticsPet.Last.Disposed&&Buyer.AllSimDescriptions.Count==1,"Add failure before ownership recovers detached pet");Buyer.ThrowBeforeAdd=false;Bootstrap.Now=11;Tick();Check(p.Done&&Buyer.AllSimDescriptions.Count==2,"detached failure retry safe");
  Reset();p=Paid(false);SimDescription.NullInstantiation=true;Tick();Check(!p.Done&&p.Animal.Committed&&p.Animal.Pet.CreatedSim==null&&p.RetryAt==10,"null Instantiate is pending, preserving paid pet");SimDescription.NullInstantiation=false;Bootstrap.Now=11;Tick();Check(p.Done&&GeneticsPet.Calls==1&&Sims3.Gameplay.PetSystems.PetAdoption.Events==1,"null instantiation retry reuses exact paid pet");
  Reset();p=Paid(false);Household other=new Household{HouseholdId=8};Household.Index[8]=other;Buyer.RemoveSimKeepHousehold(Human.SimDescription);other.Add(Human.SimDescription);Sim fallback=AddHuman(Buyer,11);Tick();Check(p.Done&&Sims3.Gameplay.PetSystems.PetAdoption.LastAdopter==fallback,"moved purchaser replaced by actual recipient household human");
  Reset();p=Paid(false);Human.SimDescription.CreatedSim=null;Tick();Check(!p.Done&&p.Animal.Committed&&p.Animal.Pet.CreatedSim!=null&&Sims3.Gameplay.PetSystems.PetAdoption.Events==0,"without instantiated human wait before adoption events");Human.SimDescription.CreatedSim=Human;Bootstrap.Now=11;Tick();Check(p.Done&&GeneticsPet.Calls==1,"later human activation finishes exact existing pet");
  Reset();p=Paid(false);PetOwnershipData data=PetOwnership.Create(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,null);p.Animal=data;Buyer.ThrowAfterAdd=true;try{PetOwnership.Move(data,Buyer);}catch(Exception){}Buyer.ThrowAfterAdd=false;Tick();Check(p.Done&&p.Animal==data&&data.Committed&&GeneticsPet.Calls==1,"paid partial Add restored after save commits same animal");
  Reset();p=Paid(false);data=PetOwnership.Create(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,null);p.Animal=data;Buyer.ThrowBeforeAdd=true;try{PetOwnership.Move(data,Buyer);}catch(Exception){}Buyer.ThrowBeforeAdd=false;Tick();Check(p.Done&&p.Animal==data&&GeneticsPet.Calls==1,"paid partial Remove before Add restores holding then transfers same animal");
  Reset();p=Paid(false);GeneticsPet.Yield=delegate{Bootstrap.Generation++;};Tick();Check(!p.Done&&p.Animal==null&&GeneticsPet.Last.Disposed&&!p.Busy,"generation changes during native create safely release worker and new candidate");GeneticsPet.Yield=null;Tick();Check(p.Done&&GeneticsPet.Calls==2,"next world generation retries cleanly");
  Reset();p=Paid(false);Buyer.Capacity=false;Tick();Check(p.Refunded&&GeneticsPet.Calls==0,"capacity changed before fulfillment refunds without creating animal");
  Reset();p=Paid(false);PetPurchaseData second=Paid(false);Tick();Check(p.Done&&second.Done&&p.Animal.PetId!=second.Animal.PetId&&GeneticsPet.Calls==2,"C#3 deferred loop captures each distinct purchase");
  Reset();p=Paid(false);data=PetOwnership.Create(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,null);p.Animal=data;other=new Household{HouseholdId=8};Household.NpcHousehold.RemoveSimKeepHousehold(data.Pet);other.Add(data.Pet);Tick();Check(!p.Done&&p.Animal==data&&data.Pet.Household==other&&!data.Pet.Disposed&&GeneticsPet.Calls==1,"unexpected household animal retained without replacement or deletion");
  Reset();p=Paid(false);Sims3.Gameplay.PetSystems.PetAdoption.ThrowEvent=true;Tick();Check(p.Done&&p.Animal.Committed&&p.Animal.Pet.Household==Buyer,"optional adoption listener failure never rolls back paid household animal");Tick();Check(Sims3.Gameplay.PetSystems.PetAdoption.Events==1,"partial notification is not replayed");
  Reset();p=Paid(false);SimDescription.InstantiateYield=delegate{Bootstrap.Generation++;};Tick();Check(!p.Done&&p.Animal.Committed,"generation changes while instantiating delay receipt finish");SimDescription.InstantiateYield=null;Tick();Check(p.Done&&GeneticsPet.Calls==1,"generation retry reuses committed animal");
  Reset();p=Paid(false);p.BuyerRefunded=true;Tick();Check(p.Refunded&&GeneticsPet.Calls==0&&PetShop.Refunds==1,"partially refunded receipt resumes refund instead of delivering a pet");Tick();Check(GeneticsPet.Calls==0&&PetShop.Refunds==1,"completed partial refund cannot resume delivery");
  Console.WriteLine("Pet delivery: "+Checks+" checks; real ProcessPurchases/Finish and ownership adapter with doubled simulator boundaries");
 }
}
