using Sims3.Gameplay.Autonomy;
using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Objects.Miscellaneous.Shopping;
using Sims3.SimIFace;
using Sims3.UI;
using OFB=global::Elanvr.OpenForBusiness;

// Custom object classes must live under Sims3 for the game's script factory.
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class BusinessRegister:ShoppingRegister
 {
  public ulong CashierSimId;
  public override RegisterType GetRegisterType{get{return RegisterType.General;}}
  public override float PercentModifier{get{return 1f;}}
  public override Role.RoleType RoleType{get{return Role.RoleType.None;}}
  public override string RegisterRoleName(bool female){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cajero de Abren Negocios");}
  public override Dictionary<string,List<StoreItem>> ItemDictionary(Sim customer){return new Dictionary<string,List<StoreItem>>();}
  public override List<ISellableUIItem> CreateSellableObjectsList(Sim customer){return new List<ISellableUIItem>();}
  public override void AddRoleGivingInteraction(Sim sim){}
  public override void RemoveRoleGivingInteraction(Sim sim){}
  public override void PushRoleStartingInteraction(Sim sim){}
  public override void OnStartup()
  {
   // ShoppingRegister.OnStartup only adds the vanilla catalog/merchant actions.
   // The clone uses the original TS2 render rig and TS3 counter routes, with OFB actions.
   foreach(Sims3.Gameplay.Interactions.InteractionDefinition definition in new Sims3.Gameplay.Interactions.InteractionDefinition[]{OFB.Manage.Singleton,OFB.WorkRegister.Singleton,OFB.WorkRegister.TheseCustomersSingleton,OFB.RegisterPrice.Singleton,OFB.AssignRegister.Singleton,OFB.PayAtRegister.Singleton})
    if(Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(Interactions))if(pair!=null&&pair.InteractionDefinition!=null&&pair.InteractionDefinition.GetType()==definition.GetType())RemoveInteractionByType(definition);
   AddInteraction(OFB.WorkRegister.Singleton);AddInteraction(OFB.WorkRegister.TheseCustomersSingleton);
   AddInteraction(OFB.RegisterPrice.Singleton);AddInteraction(OFB.AssignRegister.Singleton);
   AddInteraction(OFB.PayAtRegister.Singleton);
   Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);
   CashierSimId=0;
  }
  public bool HasCashier
  {
   get{
    if(CashierSimId==0)return false;
    Sims3.Gameplay.CAS.SimDescription d=Sims3.Gameplay.CAS.SimDescription.Find(CashierSimId);Sim sim=d==null?null:d.CreatedSim;
    OFB.BusinessData b=OFB.Registry.At(LotCurrent);OFB.StaffData e=b==null?null:b.Employee(CashierSimId);
    bool assigned=e!=null&&!e.Quit&&!e.SentHome&&!e.OnBreak&&e.Job==OFB.StaffJob.Cashier&&b.StaffOnDuty;
    OFB.BusinessSession session=b==null?null:OFB.Market.Session(b,false);
    bool ownerWorking=sim!=null&&b!=null&&OFB.Registry.Owns(sim,b)&&(sim.CurrentInteraction is OFB.WorkRegister||sim.CurrentInteraction is OFB.Checkout||(session!=null&&session.CheckoutReserved(CashierSimId)));
    if(sim==null||sim.HasBeenDestroyed||sim.LotCurrent!=LotCurrent||(!assigned&&!ownerWorking)){CashierSimId=0;return false;}return true;
   }
  }
  public bool Claim(Sim sim){if(sim==null||HasBeenDestroyed||!(Parent is Counter))return false;bool occupied=HasCashier;if(occupied&&CashierSimId!=sim.SimDescription.SimDescriptionId)return false;CashierSimId=sim.SimDescription.SimDescriptionId;return true;}
  public void Release(ulong id){if(CashierSimId==id)CashierSimId=0;}
 }
}
