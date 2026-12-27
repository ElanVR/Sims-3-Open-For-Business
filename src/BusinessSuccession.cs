using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Core;
namespace Elanvr.OpenForBusiness
{
 // 0.38.36 (user, 12/12/2026): «Si un sim es borrado, muere o es deshauciado, el titulo de propiedad debe ir primero a su
 // conyugue si vive, si no, a sus hijos si viven, si no, a sus padres, si viven y si los anteriores no existen deben ir a
 // cualquier sim de la unidad domestica de donde viene que esté vivo, si no hay nadie entonces el negocio debe cerrarse por
 // completo y debe de eliminarse del registro. Si se deshacia a toda la unidad domestica entonces el negocio deja de existir».
 // The lot (home lot or real-estate deed) belongs to the owning household, so the heir is chosen among the living members
 // of that household, in the order spouse, children (eldest first), parents, then anyone else (eldest first).
 // A whole household evicted or deleted ends the business (Market.Tick through Market.OwnsBusinessProperty).
 // 0.38.37 (user, 13/12/2026, on heirs living in another household: «solo solares comunitarios»): a business on a lot
 // held by deed (community venue or private lot, not the family home) may go to the spouse, a child or a parent living
 // in another household, and the deed moves to that household; a business in the family home stays in the household.
 internal static class BusinessSuccession
 {
  // The owner's family as last seen alive, so the order still applies after the owner is deleted.
  private static readonly Dictionary<ulong,ulong[]> Family=new Dictionary<ulong,ulong[]>();
  private static ulong Id(Genealogy g){if(g==null)return 0;var d=g.IMiniSimDescription;return d==null?0:d.SimDescriptionId;}
  private static ulong[] Relatives(SimDescription owner)
  {
   List<ulong> spouse=new List<ulong>(),children=new List<ulong>(),parents=new List<ulong>();
   if(owner.IsMarried&&owner.Partner!=null)spouse.Add(owner.Partner.SimDescriptionId);
   Genealogy g=owner.Genealogy;
   if(g!=null)
   {
    if(Id(g.Spouse)!=0&&!spouse.Contains(Id(g.Spouse)))spouse.Add(Id(g.Spouse));
    if(g.Children!=null)foreach(Genealogy c in g.Children)if(Id(c)!=0)children.Add(Id(c));
    if(g.Parents!=null)foreach(Genealogy p in g.Parents)if(Id(p)!=0)parents.Add(Id(p));
   }
   // Eldest child first.
   children.Sort(delegate(ulong a,ulong b){return Age(b).CompareTo(Age(a));});
   List<ulong> all=new List<ulong>();all.AddRange(spouse);all.AddRange(children);all.AddRange(parents);all.Add(0);return all.ToArray();
  }
  private static int Age(ulong id){SimDescription d=SimDescription.Find(id);return d==null?0:(int)d.Age;}
  private static bool Living(SimDescription d,Household h){return d!=null&&!d.IsDead&&d.IsHuman&&d.Household==h;}
  // A relative in another household can take a deed when that household lives in town (has a home and real estate).
  private static bool CanTakeDeed(SimDescription d){if(d==null||d.IsDead||!d.IsHuman)return false;Household x=d.Household;return x!=null&&x.LotHome!=null&&x.RealEstateManager!=null;}
  internal static SimDescription Heir(ulong[] family,Household h,ulong owner){return Heir(family,h,owner,false);}
  internal static SimDescription Heir(ulong[] family,Household h,ulong owner,bool deed)
  {
   if(h==null)return null;
   if(family!=null)foreach(ulong id in family){if(id==0||id==owner)continue;SimDescription d=SimDescription.Find(id);if(Living(d,h)||deed&&CanTakeDeed(d))return d;}
   SimDescription eldest=null;
   foreach(SimDescription d in h.SimDescriptions)if(d.SimDescriptionId!=owner&&Living(d,h)&&(eldest==null||(int)d.Age>(int)eldest.Age))eldest=d;
   return eldest;
  }
  // Travel (vacation, university, future): Sims left at home are not loaded in the destination world, so a missing owner or
  // household there means nothing; nothing is inherited or ended while away.
  internal static bool Away{get{return GameStates.IsOnVacation||GameStates.IsTravelling;}}
  // False when the business no longer exists.
  internal static bool Check(BusinessData b,Household h)
  {
   if(Away)return true;
   SimDescription owner=SimDescription.Find(b.OwnerSimId);
   if(Living(owner,h)){Family[b.OwnerSimId]=Relatives(owner);return true;}
   ulong[] family;if(owner!=null)family=Relatives(owner);else Family.TryGetValue(b.OwnerSimId,out family);
   string cause=owner==null?"deleted":owner.IsDead?"died":"left_household";
   Lot lot=Registry.Lot(b);bool deed=h!=null&&lot!=null&&h.LotHome!=lot;
   SimDescription heir=Heir(family,h,b.OwnerSimId,deed);
   // The deed could not move (unexpected property kind): fall back to the owning household.
   if(heir!=null&&heir.Household!=h&&!MoveDeed(lot,h,heir.Household)){Bootstrap.Trace("BUSINESS_DEED_NOT_MOVED; lot="+b.LotId+"; to="+heir.SimDescriptionId);heir=Heir(family,h,b.OwnerSimId,false);}
   if(heir==null){End(b,"no_heir;cause="+cause);return false;}
   ulong previous=b.OwnerSimId;b.OwnerSimId=heir.SimDescriptionId;b.OwnerHouseholdId=heir.Household.HouseholdId;Family.Remove(previous);Family[heir.SimDescriptionId]=Relatives(heir);
   Bootstrap.Trace("BUSINESS_SUCCESSION; lot="+b.LotId+"; from="+previous+"; to="+heir.SimDescriptionId+"; cause="+cause+"; household="+(heir.Household==h?"same":"other:"+heir.Household.HouseholdId));
   Notify(heir.CreatedSim,TownBusinessText.Text(TownBusinessText.Inherited,heir.FullName,b.Name));
   return true;
  }
  // 0.40.10: the owner gives the business away in life (BusinessTransfer).
  internal static bool Transfer(BusinessData b,Household from,SimDescription receiver)
  {
   if(b==null||!CanTakeDeed(receiver)||receiver.Household==from||!MoveDeed(Registry.Lot(b),from,receiver.Household))return false;
   ulong previous=b.OwnerSimId;b.OwnerSimId=receiver.SimDescriptionId;b.OwnerHouseholdId=receiver.Household.HouseholdId;Family.Remove(previous);Family[receiver.SimDescriptionId]=Relatives(receiver);
   ReleaseFamilyStaff(b);Bootstrap.Trace("BUSINESS_TRANSFERRED; lot="+b.LotId+"; from="+previous+"; to="+receiver.SimDescriptionId+"; household="+receiver.Household.HouseholdId);return true;
  }
  // An employee who belongs to the owning household cannot keep working for wages in the family business (hiring never
  // offers them): after a succession to another household (an heir or relatives already on the staff) or after moving in,
  // the contract ends as when fired (pending wage settled, sent home).
  internal static void ReleaseFamilyStaff(BusinessData b)
  {
   Household h=Registry.Household(b);if(h==null||b.PublicCommunity)return;
   foreach(StaffData e in new List<StaffData>(b.Employees))
   {
    if(e.Quit)continue;SimDescription d=SimDescription.Find(e.SimId);if(d==null||d.Household!=h)continue;
    Market.SendEmployeeHome(b,e);e.Quit=true;Bootstrap.Trace("BUSINESS_STAFF_FAMILY; lot="+b.LotId+"; sim="+e.SimId+"; household="+h.HouseholdId);
   }
  }
  // Gives the heir's household the same deed for free (native PurchaseVenue/GivePrivateLot, collectible funds kept), then
  // takes it from the old household (given first, so a private lot keeps its subtype).
  internal static bool MoveDeed(Lot lot,Household from,Household to)
  {
   if(lot==null||from==null||to==null||from==to||from.RealEstateManager==null||to.RealEstateManager==null)return false;
   PropertyData p=from.RealEstateManager.FindProperty(lot);if(p==null||!p.IsFullOwner)return false;
   PropertyData given=to.RealEstateManager.FindProperty(lot);
   if(given==null)
   {
    if(p is PropertyData.PrivateLot)given=to.RealEstateManager.GivePrivateLot(lot) as PropertyData;
    else if(p is PropertyData.Venue)given=to.RealEstateManager.PurchaseVenue(lot,true) as PropertyData;
    if(given==null)return false;
    given.CurrentCollectibleFunds+=p.CurrentCollectibleFunds;
   }
   from.RealEstateManager.RemoveFromProperties(p);
   Bootstrap.Trace("BUSINESS_DEED_MOVED; lot="+lot.LotId+"; from="+from.HouseholdId+"; to="+to.HouseholdId+"; kind="+p.PropertyType);
   return true;
  }
  // Closes the business for good and removes it from the registry (stock tags, staff and sessions go with it).
  internal static void End(BusinessData b,string reason)
  {
   string name=b.Name;Market.Unregister(b);Bootstrap.Trace("BUSINESS_ENDED; lot="+b.LotId+"; reason="+reason);
   if(reason!="property_lost")Notify(null,TownBusinessText.Text(TownBusinessText.Ended,name));
  }
  private static void Notify(Sim sim,string text){Bootstrap.Notify(sim!=null&&sim.IsSelectable?sim:Sim.ActiveActor,text,false);}
 }
}
