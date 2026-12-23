using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class TicketBrowsing
 {
  private sealed class State
  {public VisitData Visit;public Receipt Receipt;public TicketMachine Machine;public InteractionInstance Owner,Receiver;public TicketUse Suspended;public int Generation;public double Last;public bool Ready;}
  private static readonly Dictionary<VisitData,State> Active=new Dictionary<VisitData,State>();
  private static bool Live(State s)
  {return s!=null&&Bootstrap.Ready&&s.Generation==Bootstrap.Generation&&s.Visit.Receipt==s.Receipt&&!s.Visit.Completed&&s.Visit.AdmissionTicket==0&&s.Visit.Business.Open&&s.Visit.Business.AdmissionEnabled&&s.Machine!=null&&!s.Machine.HasBeenDestroyed&&s.Machine.Enabled&&s.Visit.Sim!=null&&s.Visit.Sim.LotCurrent==s.Machine.LotCurrent;}
  public static bool Selling(VisitData v){State s;return v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&s.Receiver!=null;}
  public static bool Considering(VisitData v)
  {State s;return v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&s.Ready&&CustomerBehaviour.Brain(v).Interest>=0&&(s.Receiver==null?v.Sim.CurrentInteraction==s.Owner:v.Sim.CurrentInteraction==s.Receiver);}
  public static bool Begin(VisitData v,TicketMachine machine,TicketUse owner)
  {
   State s;if(!Active.TryGetValue(v,out s)||!Live(s)||s.Machine!=machine||s.Owner!=owner){
    CustomerBrain b=CustomerBehaviour.Brain(v);b.NewProduct(v.Business.AdmissionHourly,Math.Max(1,v.Business.AdmissionBaseRate));
    b.Interest=(int)CustomerRules.InitialInterest(b.InterestPrice,b.InterestValue,b.Shopping,0,v.Business.Customer(v.SimId).Loyalty,0,false,v.Business.BestOfTheBest,RandomUtil.GetInt(1,10),RandomUtil.RandomChance(50));
    s=new State{Visit=v,Receipt=v.Receipt,Machine=machine,Owner=owner,Generation=Bootstrap.Generation};Active[v]=s;
   }
   if(!Live(s))return false;s.Receiver=null;s.Ready=true;s.Last=Bootstrap.Now;v.AdmissionDeciding=true;
   Bootstrap.Trace("TICKET_CONSIDER; sim="+v.SimId+"; machine="+machine.ObjectId+"; interest="+CustomerBehaviour.Brain(v).Interest);return true;
  }
  public static void Advance(VisitData v,TicketUse owner)
  {
   State s;if(!Active.TryGetValue(v,out s)||!Live(s)||s.Owner!=owner||s.Receiver!=null)return;
   CustomerBrain b=CustomerBehaviour.Brain(v);b.BrowseMinutes+=Math.Max(0,Bootstrap.Now-s.Last);s.Last=Bootstrap.Now;b.BrowseCycles++;
   b.InterestPrice=AcceptedRate(v,v.Business.AdmissionHourly);b.InterestValue=Math.Max(1,v.Business.AdmissionBaseRate);
   b.Interest=(int)CustomerRules.AdvanceInterest(b.Interest,b.InterestPrice,b.InterestValue,b.BrowseMinutes,b.Shopping,0,v.Business.Customer(v.SimId).Loyalty,0,false,b.ForceGoodDeal);if(b.ForceGoodDeal>0)b.ForceGoodDeal--;
  }
  public static int AcceptedRate(VisitData v,int fallback)
  {State s;return v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&CustomerBehaviour.Brain(v).BargainPrice>0?CustomerBehaviour.Brain(v).BargainPrice:fallback;}
  public static bool BeginSales(VisitData v,InteractionInstance seller,InteractionInstance receiver)
  {
   State s;if(!Considering(v)||!Active.TryGetValue(v,out s))return false;InteractionInstance old=s.Owner;
   s.Suspended=old as TicketUse;s.Owner=seller;s.Receiver=receiver;s.Ready=false;v.AdmissionDeciding=false;CustomerIndicators.Hide(v);
   if(old!=null&&v.Sim.InteractionQueue!=null)v.Sim.InteractionQueue.CancelInteraction(old,false);return true;
  }
  public static bool OwnsSales(VisitData v,InteractionInstance seller){State s;return v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&s.Owner==seller;}
  public static void AttachReceiver(VisitData v,InteractionInstance seller,InteractionInstance receiver){State s;if(v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&s.Owner==seller)s.Receiver=receiver;}
  public static void SalesReady(VisitData v,InteractionInstance seller)
  {State s;if(v!=null&&Active.TryGetValue(v,out s)&&Live(s)&&s.Owner==seller){s.Ready=true;s.Last=Bootstrap.Now;v.AdmissionDeciding=true;CustomerIndicators.Refresh(v);}}
  public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode,InteractionInstance owner){return ApplySales(seller,customer,v,mode,owner,null);}
  public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode,InteractionInstance owner,bool? decision)
  {
   State s;if(v==null||!Active.TryGetValue(v,out s)||!Live(s)||s.Owner!=owner||s.Receiver==null)return false;
   CustomerBrain b=CustomerBehaviour.Brain(v);TalentData talent=Registry.Talents(seller.SimDescription.SimDescriptionId);SalesTechnique technique=CustomerAttention.Technique(mode);
   Relationship relation=Relationship.Get(seller,customer,true);double liking=relation==null?0:relation.LTR.Liking;if(relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext)liking=Math.Min(liking,-30);
   bool accepted=decision.HasValue?decision.Value:CustomerSalesRules.Accept(technique,talent.Badge(BadgeKind.Sales),customer.MoodManager.MoodValue,liking,CustomerAttention.Personality(technique==SalesTechnique.Dazzle?customer:seller,technique==SalesTechnique.Basic),customer.TraitManager.HasElement(TraitNames.Frugal));
   int generation=Bootstrap.Generation;if(!decision.HasValue&&technique==SalesTechnique.Manipulate)accepted=customer.IsSelectable?Sims3.UI.TwoButtonDialog.Show(OFBLocalization.Text("¿Aceptar la propuesta de compra?"),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Rechazar")):CustomerSalesRules.Accept(technique,0,customer.MoodManager.MoodValue,v.Business.Customer(v.SimId).Loyalty,0,false);
   if(!Live(s)||generation!=Bootstrap.Generation)return false;
   int rate=AcceptedRate(v,v.Business.AdmissionHourly);int occurrence=b.RecordSale(seller.SimDescription.SimDescriptionId,s.Machine.GetResourceKey().InstanceId,(int)technique);
   int points=CustomerSalesRules.BuyBar(technique,accepted);if(talent.Perks[(int)PerkTrack.Perception]>=4)points+=points*30/100;
   b.Interest=CustomerRules.ClampSocialInterest(b.Interest+CustomerRules.SocialInterest(points,rate,occurrence));
   CustomerReview.Change(v,CustomerSalesRules.Loyalty(technique,accepted));if(relation!=null)relation.LTR.UpdateLiking(CustomerSalesRules.Relationship(technique,accepted));
   if(accepted&&technique==SalesTechnique.Discount){b.BargainPrice=CustomerSalesRules.DiscountedPrice(rate,v.Business.AdmissionBaseRate);b.InterestPrice=b.BargainPrice;}
   if(accepted&&technique==SalesTechnique.Dazzle)b.ForceGoodDeal=4;
   if(technique==SalesTechnique.Dazzle)seller.Motives.SetValue(CommodityKind.Energy,Math.Max(-100,seller.Motives.GetValue(CommodityKind.Energy)-15));
   if(technique==SalesTechnique.Manipulate)foreach(CommodityKind kind in new[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Fun,CommodityKind.Social,CommodityKind.Hygiene})seller.Motives.SetValue(kind,Math.Max(-100,seller.Motives.GetValue(kind)-35));
   TalentBadges.Sale(seller,(int)technique,accepted);CustomerIndicators.Refresh(v);Bootstrap.Trace("TICKET_SALES; sim="+v.SimId+"; technique="+technique+"; accepted="+accepted+"; interest="+b.Interest+"; rate="+AcceptedRate(v,rate));return accepted;
  }
  public static void Continue(VisitData v,InteractionInstance owner)
  {
   State s;if(v==null||!Active.TryGetValue(v,out s)||s.Owner!=owner)return;if(!Live(s)){Forget(v);return;}
   TicketMachine machine=s.Machine;s.Ready=false;s.Receiver=null;v.AdmissionDeciding=false;
   // Native cancellation can leave the old action in its queue until Cleanup.
   // Detach only that known predecessor. Its instance guards then make its
   // delayed finally harmless to the new admission owner and negotiated quote.
   if(v.AdmissionAction!=null&&v.AdmissionAction==s.Suspended){s.Suspended.ReleaseReservation();v.AdmissionAction=null;v.AdmissionPending=false;}
   else if(TicketAdmission.PendingUse(v)){s.Owner=v.AdmissionAction;return;}
   if(!TicketAdmission.Queue(v,machine)){Forget(v);return;}s.Owner=v.AdmissionAction;s.Last=Bootstrap.Now;
  }
  public static void End(VisitData v,InteractionInstance owner)
  {State s;if(v!=null&&Active.TryGetValue(v,out s)&&s.Owner==owner)Forget(v);}
  public static void Forget(VisitData v)
  {if(v==null||!Active.Remove(v))return;v.AdmissionDeciding=false;CustomerIndicators.Hide(v);if(Bootstrap.Ready)CustomerBehaviour.Brain(v).NewProduct(0,0);}
  public static void Stop(){Active.Clear();}
 }
}
