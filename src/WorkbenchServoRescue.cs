using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Keep EA's request, travel, worker, service situation and billing. Only
 // teach the assigned technician about this Sim-shaped repair target.
 internal static class WorkbenchServoRescue
 {
  private static readonly List<RepairVisit> Visits=new List<RepairVisit>();
  private static readonly Dictionary<Lot,double> Failed=new Dictionary<Lot,double>();
  private static readonly Dictionary<Lot,double> Retry=new Dictionary<Lot,double>();
  private static bool Eligible(Sim servo,WorkbenchServoState state)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&GameStates.IsLiveState&&servo!=null&&!servo.HasBeenDestroyed&&servo.InWorld
    &&state!=null&&WorkbenchServoNeeds.Find(servo)==state&&state.Broken&&state.PoweredDown&&!state.Malfunctioning
    &&servo.LotCurrent!=null&&!servo.LotCurrent.IsCommunityLot&&servo.LotCurrent==servo.LotHome;}
  internal static void Tick(Sim servo,WorkbenchServoState state)
  {
   if(!Eligible(servo,state))return;Lot lot=servo.LotCurrent;Repairman service=Repairman.Instance;if(service==null)return;
   foreach(RepairVisit visit in Visits)if(visit.Servo==servo||visit.Parent!=null&&visit.Parent.Lot==lot)return;
   double failedUntil;bool waiting=Failed.TryGetValue(lot,out failedUntil)&&failedUntil>Bootstrap.Now&&failedUntil<=Bootstrap.Now+30;
   foreach(Sim worker in lot.GetSims()){
    if(waiting)break;
    if(worker==null||worker.HasBeenDestroyed||worker.Service!=service||worker.InteractionQueue==null)continue;
    RepairmanSituation situation=ServiceSituation.FindServiceSituationInvolving(worker)as RepairmanSituation;
    if(situation==null||situation.Lot!=lot||situation.Worker!=worker||situation.Service!=service)continue;
    // A saved private child has no live driver/queue lease. Return it to a
    // native state before acquiring a fresh visit in this generation.
    RepairVisit stale=situation.Child as RepairVisit;
    if(stale!=null&&!Visits.Contains(stale))situation.SetState(new RepairmanSituation.Fixing(situation));
    if(!(situation.Child is RepairmanSituation.Fixing)&&!(situation.Child is RepairmanSituation.HangAroundBeforeLeaving))continue;
    // Do not interrupt another repair, a player command, routing or a social.
    if(worker.CurrentInteraction!=null)continue;
    RepairVisit next=new RepairVisit(situation,servo,state);situation.SetState(next);return;
   }
   foreach(Sim other in lot.GetSims()){
    if(other==null||other==servo||other.HasBeenDestroyed||!other.InWorld||!other.IsHuman||other.SimDescription==null||!other.SimDescription.TeenOrAbove)continue;
    WorkbenchServoState helper=WorkbenchServoNeeds.Find(other);
    if(helper==null||!helper.Broken&&!helper.PoweredDown)return;
   }
   if(service.IsServiceRequested(lot)||service.IsAnySimAssignedToLot(lot))return;
   double until;if(Retry.TryGetValue(lot,out until)&&until>Bootstrap.Now&&until<=Bootstrap.Now+30)return;
   Retry[lot]=Bootstrap.Now+30;service.MakeServiceRequest(lot,true,servo.ObjectId);
   WorkbenchRobotDiagnostics.Servo(servo,"REPAIR_SERVICE_REQUESTED","nativeTariff=True");
  }
  [Persistable]internal sealed class RepairVisit:ChildSituation<RepairmanSituation>
  {
   internal Sim Servo;private WorkbenchServoState State;
   [Persistable(false)]private int Generation;
   [Persistable(false)]private WorkbenchServoFault Action;
   [Persistable(false)]private AlarmHandle Alarm=AlarmHandle.kInvalidHandle;
   [Persistable(false)]private bool Registered;
   [Persistable(false)]private double Deadline;
   public RepairVisit(){}
   internal RepairVisit(RepairmanSituation parent,Sim servo,WorkbenchServoState state):base(parent){Servo=servo;State=state;Generation=Bootstrap.Generation;}
   public override void Init(RepairmanSituation parent)
   {
    if(Generation!=Bootstrap.Generation||!Eligible(Servo,State)||parent.Worker==null||parent.Worker.HasBeenDestroyed){if(Generation==Bootstrap.Generation&&Bootstrap.Ready&&parent.Child==this)parent.SetState(new RepairmanSituation.Fixing(parent));return;}
    Visits.Add(this);Registered=true;Deadline=Bootstrap.Now+240;
    Action=new WorkbenchServoFault.Definition(true).CreateInstance(Servo,parent.Worker,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false)as WorkbenchServoFault;
    if(Action==null||!parent.Worker.InteractionQueue.AddNext(Action)){Finish();return;}
    Alarm=AlarmManager.Global.AddAlarmRepeating(1,TimeUnit.Minutes,Check,1,TimeUnit.Minutes,"OFB Servo repair service",AlarmType.NeverPersisted,null);
    WorkbenchRobotDiagnostics.Servo(Servo,"REPAIR_SERVICE_STARTED","worker="+parent.Worker.ObjectId);
   }
   private void Check()
   {
    if(Parent==null||Parent.Child!=this)return;
    if(Bootstrap.Now>=Deadline||Generation!=Bootstrap.Generation||!Eligible(Servo,State)||Parent.Worker==null||Parent.Worker.HasBeenDestroyed||Parent.Worker.LotCurrent!=Parent.Lot){Finish();return;}
    if(Parent.Worker.CurrentInteraction==Action)return;
    foreach(InteractionInstance queued in Parent.Worker.InteractionQueue.InteractionList)if(queued==Action)return;
    Finish();
   }
   private void Finish()
   {if(Parent!=null&&Parent.Child==this&&Generation==Bootstrap.Generation&&Bootstrap.Ready){if(State!=null&&State.Broken)Failed[Parent.Lot]=Bootstrap.Now+30;Parent.SetState(new RepairmanSituation.Fixing(Parent));}}
   protected override void CleanUp()
   {
    Visits.Remove(this);Registered=false;
    try{if(Alarm!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(Alarm);Alarm=AlarmHandle.kInvalidHandle;}
    finally{try{if(Action!=null&&Parent!=null&&Parent.Worker!=null&&!Parent.Worker.HasBeenDestroyed&&Parent.Worker.InteractionQueue!=null)Parent.Worker.InteractionQueue.CancelInteraction(Action,false);}
     finally{Action=null;base.CleanUp();}}
   }
   internal void Release(){
    if(ModRemoval.InProgress&&Parent!=null&&Parent.Child==this&&Parent.Worker!=null&&!Parent.Worker.HasBeenDestroyed)Parent.SetState(new RepairmanSituation.Fixing(Parent));
    else if(Registered){Finish();if(Registered)CleanUp();}
   }
  }
  internal static void Stop(){foreach(RepairVisit visit in new List<RepairVisit>(Visits))visit.Release();Visits.Clear();Retry.Clear();Failed.Clear();
   if(ModRemoval.InProgress)foreach(Sim worker in Sims3.Gameplay.Queries.GetObjects<Sim>()){
    ServiceSituation situation=ServiceSituation.FindServiceSituationInvolving(worker);RepairVisit saved=situation==null?null:situation.Child as RepairVisit;if(saved!=null)saved.Release();
   }}
 }
}
