using System;using System.Collections.Generic;using Sims3.SimIFace.CAS;
using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.SimIFace;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public class ClothingRack:GameObject,Sims3.Gameplay.Interfaces.IHasCustomPrice
 {
  public bool Premium;public int Quantity=10;
  public int Maximum{get{return ClothingRules.MaxStock(Premium);}}
  public override int Cost{get{return Premium?5000:2500;}}
  public int CustomPrice{get{return Math.Max(1,Cost-(Maximum-Math.Max(0,Math.Min(Maximum,Quantity)))*ClothingRules.BaseStockUnitValue);}}
  public virtual ulong FullModel{get{return ClothingModels.RackModel;}}
  public virtual ulong EmptyModel{get{return ClothingModels.RackEmptyModel;}}
  public virtual string AnimationSuffix{get{return "";}}
  public void RefreshModel(){if(!HasBeenDestroyed){SetModel(new ResourceKey(Quantity>0?FullModel:EmptyModel,0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}}
  public override void OnStartup(){base.OnStartup();Quantity=Math.Max(0,Math.Min(Maximum,Quantity));RefreshModel();ClothingRetail.Bind(this);}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Perchero de ropa — Abren Negocios");}
 }
 [Persistable]public sealed class ClothingRackPremium:ClothingRack
 {public ClothingRackPremium(){Premium=true;Quantity=15;}public override ulong FullModel{get{return ClothingModels.RackPremiumModel;}}public override ulong EmptyModel{get{return ClothingModels.RackPremiumEmptyModel;}}public override string AnimationSuffix{get{return "Premium";}}public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Perchero de ropa prémium — Abren Negocios");}}
 [Persistable]public sealed class ClothingDressRack:ClothingRack
 {public override ulong FullModel{get{return ClothingModels.DressRackModel;}}public override ulong EmptyModel{get{return ClothingModels.DressRackEmptyModel;}}public override string AnimationSuffix{get{return "Dress";}}public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Perchero de vestidos — Abren Negocios");}}
 [Persistable]public sealed class ClothingDressRackPremium:ClothingRack
 {public ClothingDressRackPremium(){Premium=true;Quantity=15;}public override ulong FullModel{get{return ClothingModels.DressRackPremiumModel;}}public override ulong EmptyModel{get{return ClothingModels.DressRackPremiumEmptyModel;}}public override string AnimationSuffix{get{return "DressPremium";}}public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Perchero de vestidos prémium — Abren Negocios");}}
 [Persistable]public class FittingBooth:GameObject
 {
  [Persistable(false)]private ulong mLead,mPartner;
  // These ledgers survive a save taken during a scene; the scene itself does
  // not. Restoring a world must always make its occupants visible again.
  public List<ulong> HiddenActors=new List<ulong>();
  public List<HiddenFlags> OriginalVisibility=new List<HiddenFlags>();
  public ulong PreviewActor;public OutfitCategories PreviewCategory;
  public int PreviewIndex;public ResourceKey PreviewKey,PreviewOriginalKey;
  [Persistable(false)]public Sim Occupant;
  [Persistable(false)]public Sim RequestedPartner;
  [Persistable(false)]public bool RequestedBaby,RequestedAccepted;
  // A refused "Ask To Join" Sim standing on the entrance; the occupant waits before leaving.
  [Persistable(false)]public Sim EntranceUser;
  // TS2 PlayIn TEST: only a Sim trying clothes on inside the booth can be
  // joined. The rack the garments came from offers the original Ask To Join.
  [Persistable(false)]public bool AcceptingJoin;[Persistable(false)]public ClothingRack TrialRack;
  public virtual string AnimationSuffix{get{return "";}}
  public void HideActor(Sim actor)
  {if(actor==null)return;ulong id=actor.SimDescription.SimDescriptionId;if(!HiddenActors.Contains(id)){HiddenActors.Add(id);OriginalVisibility.Add(actor.GetHiddenFlags());}actor.SetHiddenFlags(actor.GetHiddenFlags()|HiddenFlags.Model);actor.SimRoutingComponent.DisableDynamicFootprint();}
  public void ShowActor(Sim actor)
  {if(actor==null||actor.HasBeenDestroyed)return;int index=HiddenActors.IndexOf(actor.SimDescription.SimDescriptionId);if(index<0)return;actor.SetHiddenFlags(index<OriginalVisibility.Count?OriginalVisibility[index]:HiddenFlags.Nothing);actor.SimRoutingComponent.EnableDynamicFootprint();HiddenActors.RemoveAt(index);if(index<OriginalVisibility.Count)OriginalVisibility.RemoveAt(index);}
  public bool Busy{get{return mLead!=0;}}
  public bool Claim(Sim lead,Sim partner)
  {if(lead==null||HasBeenDestroyed||Busy)return false;mLead=lead.SimDescription.SimDescriptionId;mPartner=partner==null?0:partner.SimDescription.SimDescriptionId;RequestedPartner=null;RequestedBaby=false;RequestedAccepted=false;AcceptingJoin=false;TrialRack=null;AddToUseList(lead);if(partner!=null)AddToUseList(partner);return true;}
  public bool AdoptPartner(Sim lead,Sim partner){if(lead==null||partner==null||mLead!=lead.SimDescription.SimDescriptionId||mPartner!=0)return false;mPartner=partner.SimDescription.SimDescriptionId;AddToUseList(partner);RequestedPartner=null;return true;}
  public bool RequestJoin(Sim partner,bool baby,bool accepted){if(!AcceptingJoin||Occupant==null||partner==null||partner==Occupant||mPartner!=0||RequestedPartner!=null)return false;RequestedPartner=partner;RequestedBaby=baby;RequestedAccepted=accepted;return true;}
  public bool Owns(Sim sim){return sim!=null&&(sim.SimDescription.SimDescriptionId==mLead||mPartner!=0&&sim.SimDescription.SimDescriptionId==mPartner);}
  public void Release(Sim lead){if(lead!=null&&lead.SimDescription.SimDescriptionId==mLead){ShowActor(lead);RemoveFromUseList(lead);Sims3.Gameplay.CAS.SimDescription partner=Sims3.Gameplay.CAS.SimDescription.Find(mPartner);if(partner!=null){ShowActor(partner.CreatedSim);if(partner.CreatedSim!=null)RemoveFromUseList(partner.CreatedSim);}mLead=0;mPartner=0;Occupant=null;RequestedPartner=null;RequestedBaby=false;RequestedAccepted=false;AcceptingJoin=false;TrialRack=null;}}
  public void Recover(){for(int i=HiddenActors.Count-1;i>=0;i--){Sims3.Gameplay.CAS.SimDescription description=Sims3.Gameplay.CAS.SimDescription.Find(HiddenActors[i]);if(description!=null&&description.CreatedSim!=null)ShowActor(description.CreatedSim);}ClothingTrial.Recover(this);ClearUseList();mLead=0;mPartner=0;Occupant=null;RequestedPartner=null;RequestedBaby=false;}
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);ClothingRetail.Bind(this);}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Probador colonial — Abren Negocios");}
 }
 [Persistable]public sealed class FittingBoothModern:FittingBooth
 {public override string AnimationSuffix{get{return "Modern";}}public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Probador de diseño — Abren Negocios");}}
 [Persistable]public sealed class ClothingStepStool:GameObject
 {public ulong ActorId;public Vector3 Origin,Forward;public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}public void Recover(){Sims3.Gameplay.CAS.SimDescription description=Sims3.Gameplay.CAS.SimDescription.Find(ActorId);Sim actor=description==null?null:description.CreatedSim;if(actor!=null&&!actor.HasBeenDestroyed){actor.SetPosition(Origin);actor.SetForward(Forward);}Destroy();}}
 [Persistable]public sealed class ClothingParcel:GameObject,INonPurgeableFromNPCInventory,ICustomCarryable
 {
  public List<ClothingOutfitLine> Outfits=new List<ClothingOutfitLine>();
  public ulong BuyerId;public int Quantity=1;public bool Fake,Paid;
  public string CustomCarryGraphName{get{return "ElanvrOFBClothingParcelCarry";}}
  public string CustomCarryGraphObjectName{get{return "trashbag";}}
  public float CarryRouteToObjectRadius{get{return 1;}}
  public InteractionInstance PutDownHeldObject(Sim parent,Callback callback){return CarrySystem.PutDownHeldObject.Singleton.CreateInstanceWithCallbacks(this,parent,parent.InheritedPriority(),false,true,null,null,callback);}
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override void Dispose(){ClothingActions.Release(this);base.Dispose();}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Prendas elegidas");}
 }
}
