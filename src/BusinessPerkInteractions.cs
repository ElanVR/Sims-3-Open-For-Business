using System;using System.Collections.Generic;using System.Reflection;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Objects.Electronics;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class BusinessPerkSelf:Interaction<Sim,Sim>
 {
  public enum ActionKind{Influence,Prospect,Rally}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Sim,BusinessPerkSelf>
  {
   public ActionKind Action;private bool Bound;public Definition(){}public Definition(ActionKind kind){Action=kind;Bound=true;}
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return OFBLocalization.Text(Action==ActionKind.Influence?"Influencia":Action==ActionKind.Prospect?"Buscar objetivo":"¡Somos una piña!");}
   protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&a==t&&a.SimDescription.IsHuman&&a.SimDescription.TeenOrAbove&&(Action==ActionKind.Influence||BusinessPerkRuntime.Level(a,Action==ActionKind.Rally?PerkTrack.Motivation:PerkTrack.Perception)>=(Action==ActionKind.Rally?5:3));}
   protected override void AddInteractions(InteractionObjectPair p,Sim a,Sim t,List<InteractionObjectPair> rows){if(Bound){rows.Add(p);return;}foreach(ActionKind k in Enum.GetValues(typeof(ActionKind))){Definition d=new Definition(k);GreyedOutTooltipCallback tip=null;if(d.Test(a,t,false,ref tip))rows.Add(new InteractionObjectPair(d,t));}}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  private static Sim Highlighted;private static AlarmHandle HighlightAlarm=AlarmHandle.kInvalidHandle;
  public static void ClearHighlight(){if(HighlightAlarm!=AlarmHandle.kInvalidHandle){AlarmManager.Global.RemoveAlarm(HighlightAlarm);HighlightAlarm=AlarmHandle.kInvalidHandle;}Sim previous=Highlighted;Highlighted=null;if(previous!=null&&!previous.HasBeenDestroyed)Sims3.SimIFace.World.SetObjectHighlight(previous.ObjectId,false);}
  public static void Highlight(Sim found){ClearHighlight();if(found==null||found.HasBeenDestroyed||!Bootstrap.Ready)return;Highlighted=found;Sims3.SimIFace.World.SetObjectHighlight(found.ObjectId,true);HighlightAlarm=AlarmManager.Global.AddAlarm(5,TimeUnit.Minutes,ClearHighlight,"OFB: scope mark highlight",AlarmType.NeverPersisted,found);Bootstrap.Trace("PERK_SCOPE_MARK; sim="+found.SimDescription.SimDescriptionId);}

  public static Sim FindMark(Sim actor)
  {
   if(actor==null||actor.LotCurrent==null)return null;Sim best=null;double score=Double.MinValue;
   foreach(Sim sim in actor.LotCurrent.GetSims()){VisitData v=Market.Visit(sim);if(sim==actor||sim.Household==actor.Household||v==null||v.Completed||v.Phase!=VisitPhase.Browsing||sim.RoomId!=actor.RoomId||sim.CurrentInteraction is Browse||sim.CurrentInteraction is ClothingBrowse||sim.CurrentInteraction is PetShopBrowse||sim.CurrentInteraction is BuyDisplayCar||sim.CurrentInteraction is TicketUse)continue;
    // Original ScopeForMark: inverse shopping, customer loyalty and mood; not the
    // current product's buy-bar, which may not have been created yet.
    double value=OriginalPerkRules.ScopeScore(CustomerBehaviour.Brain(v).Shopping,v.Business.Customer(v.SimId).Loyalty,sim.MoodManager.MoodValue);if(value>score){best=sim;score=value;}}
   return best;
  }
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null)return false;Bootstrap.Trace("PERK_SELF; action="+d.Action+"; sim="+Actor.SimDescription.SimDescriptionId);
   if(d.Action==ActionKind.Influence){SimpleMessageDialog.Show(OFBLocalization.Text("Influencia"),OFBLocalization.Text("{0} / {1}",BusinessPerkRuntime.Points(Actor),BusinessPerkRuntime.Capacity(Actor.SimDescription)));return true;}
   if(d.Action==ActionKind.Prospect){StandardEntry();try{using(BusinessPerkRallyScene scopeScene=BusinessPerkRallyScene.Solo(Actor,"ElanvrOFBScopeOriginal")){if(scopeScene==null||!scopeScene.Phase("Start"))return false;scopeScene.Finish();}}finally{StandardExit();}Sim found=FindMark(Actor);if(found!=null){Highlight(found);Bootstrap.Notify(Actor,OFBLocalization.Text("Comprador potencial: {0}\nInterés de compra: {1}%",found.FullName,Math.Round(Math.Max(0,Math.Min(99,-CustomerBehaviour.Brain(Market.Visit(found)).Shopping)))),false);}else Bootstrap.Notify(Actor,OFBLocalization.Text("No hay compradores potenciales presentes."),false);return true;}
   StandardEntry();int generation=Bootstrap.Generation;Lot lot=Actor.LotCurrent;double previous=Bootstrap.Now;
   BusinessPerkRallyScene scene=null;try{
    scene=BusinessPerkRallyScene.Create(Actor);if(scene==null||!scene.Phase("Start"))return false;RallyCost(Actor,ref previous);
    // Persona 23BE node23 increments local1 and compares it with literal3.
    // Alternate aliases allow repeated random clips without a redundant state.
    for(int cycle=0;cycle<OriginalPerkRules.RallyCycles;cycle++){
     if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Actor.LotCurrent!=lot||Actor.HasExitReason(ExitReason.Default)||Actor.SimDescription.IsDead)return false;
     int loop=RandomUtil.GetInt(0,2)+1+(cycle%2)*3;if(!scene.Phase("Loop"+loop))return false;RallyCost(Actor,ref previous);
    }
    scene.Finish();RallyCost(Actor,ref previous);
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||Actor.LotCurrent!=lot||Actor.HasExitReason(ExitReason.Default)||Actor.SimDescription.IsDead)return false;
    foreach(Sim sim in lot.GetSims())if(sim!=Actor&&!sim.HasBeenDestroyed&&sim.SimDescription.IsHuman&&sim.RoomId==Actor.RoomId&&!sim.IsSleeping&&(sim.Position-Actor.Position).LengthSqr()<=OriginalPerkRules.RallyRange*OriginalPerkRules.RallyRange)foreach(CommodityKind k in BusinessPerkRuntime.Motives)sim.Motives.SetValue(k,Math.Min(100,sim.Motives.GetValue(k)+20));
    int critical=0;foreach(CommodityKind k in BusinessPerkRuntime.Motives)if(Actor.Motives.GetValue(k)<-75)critical++;
    Bootstrap.Trace("PERK_RALLY_COMPLETE; sim="+Actor.SimDescription.SimDescriptionId+"; cycles="+OriginalPerkRules.RallyCycles+"; critical="+critical);
    if(critical>=4&&Actor.CanBeKilled())Actor.Kill(SimDescription.DeathType.Starve);return true;
   }finally{try{if(scene!=null)scene.Dispose();}finally{StandardExit();}}
  }
  private static void RallyCost(Sim actor,ref double previous){double now=Bootstrap.Now,elapsed=Math.Max(0,now-previous);previous=now;foreach(CommodityKind k in BusinessPerkRuntime.Motives)actor.Motives.SetValue(k,Math.Max(-100,actor.Motives.GetValue(k)-(float)(elapsed*3)));}
 }
 // Use the game's own call implementation after selecting an unknown resident.
 // Opening a phonebook never creates relationships with the whole town.
 public sealed class BusinessPerkPhone:ImmediateInteraction<Sim,Phone>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,Phone,BusinessPerkPhone>
  {
   protected override string GetInteractionName(Sim a,Phone t,InteractionObjectPair p){return OFBLocalization.Text("Memoria num\u00e9rica");}
   protected override bool Test(Sim a,Phone t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&BusinessPerkRuntime.Level(a,PerkTrack.Connections)>=4;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
   foreach(Household household in Household.GetHouseholdsLivingInWorld())foreach(SimDescription sim in household.AllSimDescriptions)
    if(sim!=Actor.SimDescription&&sim.Household!=Actor.Household&&(sim.CreatedSim==null||sim.CreatedSim.LotCurrent!=Actor.LotCurrent)&&sim.IsHuman&&sim.ChildOrAbove&&!sim.IsDead&&sim.LotHome!=null&&sim.AssignedRole==null&&Target.CanCallSim(Actor.SimDescription,sim,false))rows.Add(BusinessUI.Row(sim,sim.FullName,""));
   SimDescription selected=BusinessUI.Pick(OFBLocalization.Text("Memoria num\u00e9rica"),rows)as SimDescription;
   if(selected==null||!Bootstrap.Ready||BusinessPerkRuntime.Level(Actor,PerkTrack.Connections)<4)return false;
   bool queued=Target.PushCallChat(Actor,selected);Bootstrap.Trace("PERK_PHONE; sim="+Actor.SimDescription.SimDescriptionId+"; target="+selected.SimDescriptionId+"; queued="+queued);return queued;
  }
 }
}
