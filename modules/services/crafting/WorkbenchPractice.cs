using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 internal sealed class WorkbenchPractice:IDisposable
 {
  private readonly Sim Actor;private readonly OFBWorkbench Station;private readonly InteractionInstance Action;private readonly WorkbenchOrder Order;private readonly WorkbenchRecipeData Recipe;private readonly int Generation=Bootstrap.Generation;
  private readonly CommodityKind[] Kinds={CommodityKind.Fun,CommodityKind.Hygiene,CommodityKind.Energy};private readonly Motive[] Motives=new Motive[3];
  private double Last;private bool Disposed,Working;private BadgePractice Badge;private int BadgeLevel=-1;private AlarmHandle Alarm=AlarmHandle.kInvalidHandle;
  public WorkbenchPractice(Sim actor,OFBWorkbench station,InteractionInstance action,WorkbenchRecipeData recipe)
  {
   Actor=actor;Station=station;Action=action;Order=station.Order;Recipe=recipe;Last=Bootstrap.Now;
   for(int n=0;n<3;n++)Motives[n]=Actor.Motives.GetMotive(Kinds[n]);
   Alarm=AlarmManager.Global.AddAlarmRepeating(.5f,TimeUnit.Minutes,Poll,.5f,TimeUnit.Minutes,"OFB crafting progress",AlarmType.NeverPersisted,null);Poll();
  }
  public void BeginWork(){Poll();Working=true;}
  public void EndWork(){Poll();Working=false;if(Badge!=null)Badge.Dispose();Badge=null;BadgeLevel=-1;}
  public void Poll()
  {
   if(Disposed||!Bootstrap.Ready||Generation!=Bootstrap.Generation||Actor.HasBeenDestroyed||Station.HasBeenDestroyed||Station.Order!=Order||Station.Worker!=Actor||Actor.CurrentInteraction!=Action)return;
   double now=Bootstrap.Now,elapsed=Math.Max(0,now-Last);Last=now;if(Actor.HasExitReason(ExitReason.Default))return;
   int level=WorkbenchService.Badge(Actor,Station);if(!Recipe.CanMake(level))return;
   if(Working){if(BadgeLevel!=level){if(Badge!=null)Badge.Dispose();BadgeLevel=level;Badge=TalentBadges.Begin(Actor,WorkbenchCatalog.Badge(Station.Kind),Recipe.BadgeRates[level]);}
    Order.Progress=WorkbenchRules.Advance(Order.Progress,ref Order.PendingTicks,elapsed,Recipe.DelayTicks[level]);}
   // Original prim001D uses motive5=Energy,6=Comfort,8=Hygiene,F=Fun.
   // Its auto-clear-natural-decay bit is false. Add these work deltas while
   // native TS3 needs continue normally; never overwrite/freeze their rates.
   float[] rates={50,Station.Kind==WorkbenchKind.Flowers?-5:-10,-5};
   for(int n=0;n<3;n++)if(Motives[n]!=null&&Motives[n].HasDecay)Actor.Motives.ChangeValue(Kinds[n],(float)(rates[n]*elapsed/60));
   if(Actor.Motives.GetValue(CommodityKind.Energy)<-80)Actor.AddExitReason(ExitReason.MoodFailure);
  }
  public void Dispose()
  {
   if(Disposed)return;Poll();Disposed=true;if(Alarm!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(Alarm);Alarm=AlarmHandle.kInvalidHandle;if(Badge!=null)Badge.Dispose();Badge=null;
  }
 }
}
