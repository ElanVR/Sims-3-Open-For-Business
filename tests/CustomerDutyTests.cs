using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;
class CustomerDutyTests{
 static int checks;static void Check(bool v,string why){if(!v)throw new Exception(why);checks++;}
 static void Main(){
  Sim sim=new Sim();VisitData v=new VisitData{Sim=sim,Held=true,BasketCount=1};
  sim.Autonomy.Disabled=2;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==3&&v.AutonomyLocked,"customer takes exactly one local autonomy hold");
  for(int n=0;n<50;n++)CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==3,"polling cannot leak holds");
  InteractionInstance chat=new Native.Chat{Target=sim},game=new Native.Game{Autonomous=true},directed=new Native.Game(),checkout=new Checkout{Autonomous=true},fire=new Native.ReactToFire{Autonomous=true};
  sim.InteractionQueue.Actions.AddRange(new[]{chat,game,directed,checkout,fire});CustomerDuty.Refresh(v);
  Check(sim.InteractionQueue.Cancelled.Contains(chat)&&sim.InteractionQueue.Cancelled.Contains(game),"ordinary autonomous action and social are cancelled with unpaid basket");
  Check(!sim.InteractionQueue.Cancelled.Contains(directed)&&!sim.InteractionQueue.Cancelled.Contains(checkout)&&!sim.InteractionQueue.Cancelled.Contains(fire),"directed commands, reserved checkout and emergency survive");
  var putDown=new Native.PutDownChild{Autonomous=true};sim.InteractionQueue.Actions.Add(putDown);CustomerDuty.Refresh(v);Check(!sim.InteractionQueue.Cancelled.Contains(putDown),"a parent may put the carried baby down");
  Sim other=new Sim();sim.LotCurrent=new Sims3.Gameplay.Core.Lot();sim.LotCurrent.Sims.Add(other);var incoming=new Native.Chat{Target=sim};other.InteractionQueue.Actions.Add(incoming);CustomerDuty.Refresh(v);Check(other.InteractionQueue.Cancelled.Contains(incoming),"incoming chat cannot interrupt customer role");
  var response=new BusinessSocialReceiver{Target=other};var sale=new BusinessSocial{Target=sim};sim.InteractionQueue.Actions.Add(response);other.InteractionQueue.Actions.Add(sale);CustomerDuty.Refresh(v);Check(!sim.InteractionQueue.Cancelled.Contains(response)&&!other.InteractionQueue.Cancelled.Contains(sale),"both halves of business sale survive while unrelated chats stay blocked");
  v.Completed=true;v.Pending=true;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==3,"paid basket remains protected until linked checkout finishes");
  v.Pending=false;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==2&&!v.AutonomyLocked,"end of checkout restores only our hold");CustomerDuty.Release(v);Check(sim.Autonomy.Disabled==2,"double release safe");
  v.Completed=false;v.BasketCount=1;sim.IsSelectable=true;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==2,"playable customer never held");
  sim.IsSelectable=false;CustomerDuty.Refresh(v);v.BasketCount=0;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==2,"abandoned escrow releases customer hold");
  v.Held=false;v.BasketCount=1;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==2,"no invented hold for unrelated visitor");
  v.Held=true;v.BasketCount=0;v.AdmissionPending=true;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==3,"ticket consideration holds NPC autonomy without a basket");v.AdmissionPending=false;CustomerDuty.Refresh(v);Check(sim.Autonomy.Disabled==2,"ticket completion releases only admission hold");
  CustomerDuty.Release(null);CustomerDuty.Refresh(null);Check(sim.Autonomy.Disabled==2,"missing visit safe");
  Console.WriteLine(checks+" customer autonomy assertions passed (production hold and interruption filter, simulator doubles)");
 }
}
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{}}
namespace Sims3.Gameplay.Interactions{public enum InteractionPriorityLevel{Zero,Autonomous,UserDirected,High} public class InteractionPriority{public InteractionPriorityLevel Level;} public class InteractionInstance{public bool Autonomous;public object Target;public InteractionPriorityLevel PriorityLevel=InteractionPriorityLevel.UserDirected;public InteractionPriority GetPriority(){return new InteractionPriority{Level=PriorityLevel};}}public class Queue{public List<InteractionInstance> Actions=new List<InteractionInstance>(),Cancelled=new List<InteractionInstance>();public List<InteractionInstance> InteractionList{get{return Actions;}}public void CancelInteraction(InteractionInstance action,bool force){Cancelled.Add(action);Actions.Remove(action);}}}
namespace Sims3.Gameplay.Socializing{public class SocialInteraction:InteractionInstance{}}
namespace Sims3.Gameplay.Core{public class Lot{public List<Sim>Sims=new List<Sim>();public List<Sim>GetSims(){return Sims;}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Energy,Hunger,Bladder,Hygiene}}
namespace Sims3.Gameplay.Actors{public class Autonomy{public int Disabled;public bool AllowedToRunMetaAutonomy=true;public void IncrementAutonomyDisabled(){Disabled++;}public void DecrementAutonomyDisabled(){Disabled--;}}public class Motives{public int GetValue(Sims3.Gameplay.Autonomy.CommodityKind c){return 0;}}public class Sim{public bool IsSelectable;public Autonomy Autonomy=new Autonomy();public Queue InteractionQueue=new Queue();public Sims3.Gameplay.Core.Lot LotCurrent;public Motives Motives=new Motives();}}
namespace Elanvr.OpenForBusiness{public class RestaurantParty{public bool ReservationReleased;}public class VisitData{public RestaurantParty DiningParty;public Sim Sim;public bool Held,Completed,Pending,AutonomyLocked,AdmissionPending;public int BasketCount;}public class Checkout:InteractionInstance{}public class BusinessSocial:Sims3.Gameplay.Socializing.SocialInteraction{}public class BusinessSocialReceiver:Sims3.Gameplay.Socializing.SocialInteraction{}}
namespace Native{public class Chat:Sims3.Gameplay.Socializing.SocialInteraction{}public class Game:InteractionInstance{}public class ReactToFire:InteractionInstance{}public class PutDownChild:Sims3.Gameplay.Socializing.SocialInteraction{}}
