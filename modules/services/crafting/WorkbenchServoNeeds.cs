using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 [Persistable]public sealed class WorkbenchServoState
 {
  public ulong SimId,CreatorId,HouseholdId;public int World;public float Power=100,Environment;
  public bool Committed,PoweredDown,Broken,DoChores=true,OriginalAgingEnabled,BootPending;
  public int RepairRemaining,AppearanceRevision;
  public bool MalfunctionPending;
  [Persistable(false)]public bool Malfunctioning;
  public double NextChoresAt;public OutfitCategoryMap RetirementOutfits;public CraftServo Source;
  // In-progress animation/route ownership never survives a world change.
  [Persistable(false)]public bool Recharging;
 }
 public static class WorkbenchServoNeeds
 {
  private sealed class Lease
  {
   public Sim Sim;public WorkbenchServoState State;public long Minute,PowerBucket,FaultHour;public bool SoftFrozen;
   public readonly Dictionary<CommodityKind,Motive> Motives=new Dictionary<CommodityKind,Motive>();
   public readonly Dictionary<CommodityKind,bool> Decay=new Dictionary<CommodityKind,bool>();
   public readonly Dictionary<CommodityKind,float> Values=new Dictionary<CommodityKind,float>();
  }
  private static readonly Dictionary<ulong,Lease> Leases=new Dictionary<ulong,Lease>();
  // 0.38.43: the base needs are no longer leased here. The Servo native occult entry (WorkbenchServoOccult) owns the
  // motive set: BatteryPower carries Power, Hunger/Bladder/Hygiene/Energy are kept full, and any real occult's own need
  // works natively. A missing base need (vampire: no Hunger) never disengages the Servo any more.
  private static readonly CommodityKind[] Soft={CommodityKind.Fun,CommodityKind.Social};
  public static List<WorkbenchServoState> States{get{if(Registry.Data.Servos==null)Registry.Data.Servos=new List<WorkbenchServoState>();return Registry.Data.Servos;}}
  public static WorkbenchServoState Find(Sim sim){if(sim==null||sim.SimDescription==null)return null;ulong id=sim.SimDescription.SimDescriptionId;foreach(WorkbenchServoState state in States)if(state.Committed&&state.SimId==id)return state;return null;}
  public static bool IsServo(Sim sim){return Find(sim)!=null;}
  private static bool Live(Sim sim,WorkbenchServoState state)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&sim.Motives!=null&&sim.SimDescription!=null&&sim.SimDescription.CreatedSim==sim&&state!=null&&state.Committed&&state.SimId==sim.SimDescription.SimDescriptionId&&state.World==(int)GameUtils.GetCurrentWorld();}
  public static bool Bind(Sim sim)
  {
   WorkbenchServoState state=Find(sim);
   if(state!=null&&state.World!=(int)GameUtils.GetCurrentWorld()&&Bootstrap.Ready&&!ModRemoval.InProgress&&sim!=null&&sim.InWorld&&!sim.HasBeenDestroyed&&sim.SimDescription.CreatedSim==sim&&WorkbenchServoAppearance.Matches(sim.SimDescription)){state.World=(int)GameUtils.GetCurrentWorld();Bootstrap.Trace("SERVO_TRAVEL_REBOUND; sim="+state.SimId+"; world="+state.World);}
   // A native motive rebuild (RecreateMotives: new Motive objects at their tuning start values; 0.38.43 bench: Fun 99 -> 0)
   // must not reset the Servo's Fun/Social: the previous lease's values carry over to the new motives of the same Sim.
   Dictionary<CommodityKind,float> carry=null;
   if(!Live(sim,state))return false;Lease old;if(Leases.TryGetValue(state.SimId,out old)){
    bool same=old.Sim==sim&&WorkbenchServoOccultMotives.Attached(sim.SimDescription);foreach(CommodityKind kind in Soft){Motive current=sim.Motives.GetMotive(kind),saved;old.Motives.TryGetValue(kind,out saved);same=same&&current==saved;}if(same){sim.SimDescription.AgingEnabled=false;return true;}
    if(old.Sim==sim){carry=new Dictionary<CommodityKind,float>();foreach(KeyValuePair<CommodityKind,Motive> pair in old.Motives)if(pair.Value!=null&&pair.Value!=sim.Motives.GetMotive(pair.Key))carry[pair.Key]=pair.Value.Value;}
    Release(old);Leases.Remove(state.SimId);
   }
   if(!WorkbenchServoOccultMotives.Attach(sim))return false;
   Lease lease=new Lease{Sim=sim,State=state,Minute=(long)Math.Floor(Bootstrap.Now),PowerBucket=WorkbenchServoRules.PowerBucket(Bootstrap.Now),FaultHour=WorkbenchServoRules.FaultHour(Bootstrap.Now)};
   foreach(CommodityKind kind in Soft){Motive motive=sim.Motives.GetMotive(kind);if(motive!=null){float value;if(carry!=null&&carry.TryGetValue(kind,out value)){motive.Value=value;motive.UpdateUIValue();}lease.Motives.Add(kind,motive);lease.Decay.Add(kind,motive.HasDecay);}}
   Leases.Add(state.SimId,lease);state.Recharging=false;state.Malfunctioning=false;sim.SimDescription.AgingEnabled=false;Apply(lease);return true;
  }
  private static void Apply(Lease lease)
  {
   Cheat(lease);
   WorkbenchServoOccultMotives.KeepLast(lease.Sim.SimDescription);WorkbenchServoOccultMotives.Shape(lease.Sim,null);
   bool freeze=lease.State.PoweredDown&&!lease.State.Recharging;
   foreach(CommodityKind kind in Soft)if(lease.Motives.ContainsKey(kind)){Motive motive=lease.Motives[kind];if(freeze)motive.FreezeDecay(false);else if(lease.SoftFrozen)motive.SetDecay(lease.Decay[kind]);}lease.SoftFrozen=freeze;
  }
  // 0.38.44 (approved): the native need cheats reach the Servo's Power as they reach every native need.
  // Mailbox «Make Needs Static» (Cheats.sMotiveDecayEnabled false): TS3 forces every need of a selectable Sim to its
  // ideal value (Motive.CheckMotiveCheat); the Power is held full the same way. «Make All Happy»: ServoMakeAllHappy.
  private static void Cheat(Lease lease)
  {
   Sim sim=lease.Sim;WorkbenchServoState state=lease.State;if(sim==null||state.Power>=100)return;
   if(Sims3.Gameplay.Core.Cheats.sMotiveDecayEnabled||!sim.IsSelectable)return;float before=state.Power;state.Power=100;
#if GAME
   WorkbenchRobotDiagnostics.Servo(sim,"POWER_CHEAT","before="+before+"; static=True");
#endif
  }
  // Fills the Power of every Servo of the active household (after the native «Make All Happy» ran).
  public static int FillHousehold(string reason)
  {
   int filled=0;if(!Bootstrap.Ready||ModRemoval.InProgress||Household.ActiveHousehold==null)return 0;
   foreach(WorkbenchServoState state in States){if(!state.Committed)continue;SimDescription d=SimDescription.Find(state.SimId);if(d==null||d.Household!=Household.ActiveHousehold)continue;
    float before=state.Power;state.Power=100;filled++;
#if GAME
    if(d.CreatedSim!=null)WorkbenchRobotDiagnostics.Servo(d.CreatedSim,"POWER_CHEAT","before="+before+"; reason="+reason);
#endif
   }
   return filled;
  }
  // testingcheats: dragging the Energía bar (WorkbenchServoHud) sets the Power, as dragging a native need sets it.
  public static bool SetPower(Sim sim,float value)
  {
   WorkbenchServoState state=Find(sim);if(state==null||!Bootstrap.Ready||ModRemoval.InProgress)return false;state.Power=WorkbenchServoRules.Clamp(value);return true;
  }
  // Reads the result of SimUpdate.CalculateSimEnvironmentScore. That native
  // calculation already includes room area, dirty/burnt tiles, lighting,
  // outdoors, object condition and the Sim's traits; do not sum objects twice.
  public static float RoomValue(Sim sim)
  {return sim==null||sim.Motives==null?0:WorkbenchServoRules.Environment(sim.Motives.GetValue(CommodityKind.Decoration),sim.Motives.GetValue(CommodityKind.Dirtiness));}
  public static void Tick()
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress)return;int generation=Bootstrap.Generation;
   foreach(WorkbenchServoState state in new List<WorkbenchServoState>(States)){
    if(generation!=Bootstrap.Generation)return;if(!state.Committed)continue;if(state.Source!=null)WorkbenchServoCreation.Consume(state);SimDescription description=SimDescription.Find(state.SimId);Sim sim=description==null?null:description.CreatedSim;
    if(!Bind(sim)){Lease gone;if(Leases.TryGetValue(state.SimId,out gone)){Release(gone);Leases.Remove(state.SimId);}continue;}
    WorkbenchServoCommand.CheckBoot(sim,state);Lease lease=Leases[state.SimId];long minute=(long)Math.Floor(Bootstrap.Now),bucket=WorkbenchServoRules.PowerBucket(Bootstrap.Now);
    if(minute<lease.Minute){lease.Minute=minute;lease.PowerBucket=bucket;lease.FaultHour=WorkbenchServoRules.FaultHour(minute);}if(minute==lease.Minute){Apply(lease);continue;}
    // One update per simulated minute, as original controller Main. A low-LOD
    // or unloaded interval is not replayed as a burst of water/power damage.
    // 0.40.10 (user, TS2 difference 27): one malfunction draw per hour, not per minute. Skipped minutes cannot lose or repeat it.
    long faultHour=WorkbenchServoRules.FaultHour(minute);bool draw=faultHour!=lease.FaultHour;lease.FaultHour=faultHour;
    lease.Minute=minute;state.Environment=RoomValue(sim);
    if(state.Broken){state.PoweredDown=true;state.Recharging=false;Apply(lease);WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Wait);
#if GAME
     WorkbenchServoRescue.Tick(sim,state);
#endif
     continue;}
    if(state.Malfunctioning){Apply(lease);continue;}
    if(state.Recharging){sim.Motives.ChangeValue(CommodityKind.Social,-20f/60);sim.Motives.ChangeValue(CommodityKind.Fun,-8f/60);}
    if(!state.PoweredDown&&Wet(sim)){state.Power=WorkbenchServoRules.Clamp(state.Power-30);sim.Motives.ChangeValue(CommodityKind.Social,-15);sim.Motives.ChangeValue(CommodityKind.Fun,-15);
#if GAME
     WorkbenchRobotDiagnostics.Servo(sim,"WATER_DAMAGE","source="+WorkbenchServoWater.Exposure(sim));
#endif
    }
    if(bucket!=lease.PowerBucket){float before=state.Power;lease.PowerBucket=bucket;state.Power=WorkbenchServoRules.Power(state.Power,state.Recharging,state.PoweredDown,sim.SimDescription.IsVampire,SimClock.IsNightTime(),!sim.IsOutside);
#if GAME
     WorkbenchRobotDiagnostics.Servo(sim,"POWER_TICK","before="+before+"; after="+state.Power);
#endif
    }
    Apply(lease);
    if(!state.PoweredDown&&(draw||state.MalfunctionPending)&&WorkbenchServoFault.TryQueue(sim,state,minute))continue;
    if(state.PoweredDown)WorkbenchServoCommand.Queue(sim,WorkbenchServoCommand.Command.Wait);
    else if(!state.Recharging&&WorkbenchServoRules.RechargeNeeded(state.Power))WorkbenchServoCommand.Queue(sim,WorkbenchServoRules.EmergencyShutdown(state.Power)?WorkbenchServoCommand.Command.PowerDown:WorkbenchServoCommand.Command.Recharge);
    else WorkbenchServoChores.Tick(sim,state);
   }
  }
  private static bool Wet(Sim sim)
  {
#if GAME
   return WorkbenchServoWater.Exposure(sim)!=null;
#else
   return sim.Posture is SwimmingInPool||sim.BuffManager!=null&&sim.BuffManager.HasElement(BuffNames.Soaked);
#endif
  }
  private static void Release(Lease lease)
  {
   lease.State.Recharging=false;if(lease.Sim==null||lease.Sim.HasBeenDestroyed||lease.Sim.Motives==null)return;
   foreach(KeyValuePair<CommodityKind,Motive> pair in lease.Motives){Motive motive=lease.Sim.Motives.GetMotive(pair.Key);if(motive!=pair.Value)continue;motive.SetDecay(lease.Decay[pair.Key]);}
  }
  public static void Stop(){ServoMakeAllHappy.Unhook();foreach(Lease lease in Leases.Values)Release(lease);Leases.Clear();}
  public static void Release(Sim sim){if(sim==null||sim.SimDescription==null)return;Lease lease;if(Leases.TryGetValue(sim.SimDescription.SimDescriptionId,out lease)&&lease.Sim==sim){Release(lease);Leases.Remove(sim.SimDescription.SimDescriptionId);}}
  public static void Recover()
  {
   ServoMakeAllHappy.Hook();
   int world=(int)GameUtils.GetCurrentWorld();foreach(WorkbenchServoState state in new List<WorkbenchServoState>(States)){
    if(state.World!=world)continue;state.Recharging=false;SimDescription description=SimDescription.Find(state.SimId);
    if(state.Committed){state.BootPending=false;WorkbenchServoCreation.Consume(state);if(description!=null&&description.CreatedSim!=null&&!description.CreatedSim.HasBeenDestroyed&&description.CreatedSim.InWorld){state.BootPending=false;description.CreatedSim.SetHiddenFlags(HiddenFlags.Nothing);
#if GAME
     if(!WorkbenchServoAppearance.Recover(description.CreatedSim,state))continue;
#endif
     Bind(description.CreatedSim);WorkbenchServoCommand.Bind(description.CreatedSim);}continue;}
    // Only an uncommitted description generated for the recorded household
    // may be discarded. Never remove an unrelated or transferred resident.
    if(description!=null&&description.Household!=null&&description.Household.HouseholdId!=state.HouseholdId){Bootstrap.Trace("SERVO_RECOVERY_FOREIGN_HOUSEHOLD; sim="+state.SimId);continue;}
    if(description!=null)WorkbenchServoCreation.DiscardPending(description,state);States.Remove(state);
   }
   // A Servo occult entry on a Sim that is no longer a registered Servo (registry lost) is removed with its battery need.
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&!IsServo(sim)&&WorkbenchServoOccultMotives.Attached(sim.SimDescription))WorkbenchServoOccultMotives.Detach(sim.SimDescription);
  }
 }
 // 0.38.44 (approved: «Hacer felices a todos» also fills the Servo's Power). The native cheat cannot be observed from
 // outside: it only calls SetMax, which TS3 ignores on the Servo's frozen needs. The mailbox cheat menu reads
 // Cheats.MakeAllHappy.Singleton each time it is built, so while the mod runs that field holds this wrapper: same name
 // and test, it runs the ORIGINAL native interaction unchanged, then fills the household Servos. Stop() puts the
 // original definition back (mod stop, world change, retirement). If the field cannot be replaced, nothing changes.
 public sealed class ServoMakeAllHappy:Sims3.Gameplay.Interactions.ImmediateInteraction<Sim,Sims3.Gameplay.Core.Mailbox>
 {
  private static Sims3.Gameplay.Interactions.InteractionDefinition Original;private static System.Reflection.FieldInfo Field;
  [DoesntRequireTuning]
  private sealed class Definition:Sims3.Gameplay.Interactions.ActorlessInteractionDefinition<Sim,Sims3.Gameplay.Core.Mailbox,ServoMakeAllHappy>
  {
   protected override string GetInteractionName(Sim a,Sims3.Gameplay.Core.Mailbox target,InteractionObjectPair interaction){return Sims3.Gameplay.Core.Cheats.LocalizeString("MakeAllHappy");}
   protected override bool Test(Sim a,Sims3.Gameplay.Core.Mailbox target,bool isAutonomous,ref GreyedOutTooltipCallback greyedOutTooltipCallback)
   {return target!=null&&target.LotCurrent!=null&&target.LotCurrent.Household!=null&&target.LotCurrent.Household==Household.ActiveHousehold;}
  }
  public static readonly Sims3.Gameplay.Interactions.InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   bool ok=false;Sims3.Gameplay.Interactions.InteractionDefinition original=Original;
   if(original!=null){Sims3.Gameplay.Interactions.InteractionInstance native=original.CreateInstance(Target,Actor,GetPriority(),Autonomous,CancellableByPlayer);
    try{if(native.Test())ok=native.RunInteractionWithoutCleanup();}finally{native.Cleanup();}}
   int filled=WorkbenchServoNeeds.FillHousehold("make all happy");Bootstrap.Trace("SERVO_MAKE_ALL_HAPPY; native="+ok+"; servos="+filled);
   return ok;
  }
  public static void Hook()
  {
   try{
    if(Field==null)Field=typeof(Sims3.Gameplay.Core.Cheats.MakeAllHappy).GetField("Singleton",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    if(Field==null)return;Sims3.Gameplay.Interactions.InteractionDefinition current=Field.GetValue(null)as Sims3.Gameplay.Interactions.InteractionDefinition;if(current==null||current==Singleton)return;
    Original=current;Field.SetValue(null,Singleton);bool hooked=Field.GetValue(null)==Singleton;if(!hooked)Original=null;
    Bootstrap.Trace("SERVO_MAKE_ALL_HAPPY_HOOK; hooked="+hooked+"; original="+current.GetType().FullName);
   }catch(ResetException){throw;}catch(Exception ex){Original=null;Bootstrap.Error("Servo.MakeAllHappyHook",ex);}
  }
  public static void Unhook()
  {
   try{if(Field!=null&&Original!=null&&Field.GetValue(null)==Singleton)Field.SetValue(null,Original);Original=null;}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Servo.MakeAllHappyUnhook",ex);}
  }
 }
}
