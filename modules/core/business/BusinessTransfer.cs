using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 20): "Transfer Lot Ownership" 7F2E6559. The owner gives the business and the deed of its
 // lot to a Sim of another household, for nothing in return and without changing the relationship, as in TS2.
 // The family home is never given: its business can only change hands inside the household.
 public sealed class BusinessTransfer:OriginalBusinessSocial
 {
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public Definition():base("Chat",new string[0],null,false){}
   protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair){return OFBLocalization.Text("Transferir propiedad del solar");}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessTransfer action=new BusinessTransfer();action.Init(ref p);return action;}
   protected override bool Test(Sim actor,Sim target,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&Eligible(actor,target)&&Businesses(actor).Count>0;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  public static bool Eligible(Sim actor,Sim target)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||BusinessSuccession.Away||actor==null||target==null||actor==target||actor.HasBeenDestroyed||target.HasBeenDestroyed||actor.LotCurrent!=target.LotCurrent)return false;
   SimDescription a=actor.SimDescription,t=target.SimDescription;if(a==null||t==null||!a.IsHuman||!t.IsHuman||!a.YoungAdultOrAbove||!t.YoungAdultOrAbove||t.IsDead)return false;
   Household to=target.Household;return actor.Household!=null&&actor.Household.RealEstateManager!=null&&to!=null&&to!=actor.Household&&to.LotHome!=null&&to.RealEstateManager!=null;
  }
  public static bool Transferable(Sim actor,BusinessData b)
  {
   Lot lot=Registry.Lot(b);if(lot==null||b.PublicCommunity||lot==actor.LotHome||!BusinessUI.Valid(actor,b))return false;
   PropertyData deed=actor.Household.RealEstateManager.FindProperty(lot);return deed!=null&&deed.IsFullOwner;
  }
  private static List<BusinessData> Businesses(Sim actor)
  {List<BusinessData> all=new List<BusinessData>();foreach(BusinessData b in Registry.Data.Businesses)if(Transferable(actor,b))all.Add(b);return all;}
  private bool Ready(int generation,BusinessData b){return generation==Bootstrap.Generation&&Eligible(Actor,Target)&&Transferable(Actor,b);}
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;if(!Eligible(Actor,Target))return false;
   List<BusinessData> all=Businesses(Actor);if(all.Count==0)return false;BusinessData b=all[0];
   if(all.Count>1)
   {
    List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(BusinessData x in all)rows.Add(BusinessUI.Row(x,x.Name,BusinessUI.LotName(Registry.Lot(x))));
    b=BusinessUI.Pick(OFBLocalization.Text("Transferir propiedad del solar"),rows)as BusinessData;
   }
   if(b==null||!Ready(generation,b))return false;
   if(!TwoButtonDialog.Show(OFBLocalization.Text("¿Seguro que quieres transferir «{0}» y su solar a {1}? No recibirás nada a cambio y no se puede deshacer.",b.Name,Target.FullName),OFBLocalization.Text("Sí"),OFBLocalization.Text("No")))return false;
   if(!Ready(generation,b)||!OriginalScene("TransferAsk|"+(RandomUtil.GetInt(0,1)==0?"TransferYes":"TransferGlad"))||!Ready(generation,b))return false;
   // Without a manager nobody would be left running it: close the doors before changing hands.
   if(!BusinessManagers.HasAssignedManager(b)){Market.SetOpen(b,false);Market.DismissStaff(b);}
   if(!BusinessSuccession.Transfer(b,Actor.Household,Target.SimDescription))return false;
   Bootstrap.Notify(Actor,OFBLocalization.Text("«{0}» y su solar pertenecen ahora a {1}.",b.Name,Target.FullName),false);return true;
  }
 }
}
