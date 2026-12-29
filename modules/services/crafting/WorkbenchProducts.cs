using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;
namespace Elanvr.OpenForBusiness
{
 public static class WorkbenchProducts
 {
  private static readonly List<WorkbenchArtifact> Flowers=new List<WorkbenchArtifact>();
#if GAME
  // 7F0A24FD:1001 pollen around a snapdragon for 50 ticks, whenever it changes the mood of the Sims near it.
  private sealed class Pollen{public readonly SceneEffects Effects=new SceneEffects();public double Until;}
  private static readonly Dictionary<WorkbenchArtifact,Pollen> Clouds=new Dictionary<WorkbenchArtifact,Pollen>();
  private static void EndPollen(WorkbenchArtifact flower){Pollen cloud;if(!Clouds.TryGetValue(flower,out cloud))return;Clouds.Remove(flower);cloud.Effects.Dispose();}
#endif
  private sealed class PoseLease{public StateMachineClient Driver;public bool Pending=true,Ready,Cancelled;public ObjectGuid Task=Simulator.CurrentTask;}
  private static readonly Dictionary<WorkbenchArtifact,PoseLease> Poses=new Dictionary<WorkbenchArtifact,PoseLease>();
  private static AlarmHandle Alarm=AlarmHandle.kInvalidHandle;private static int Generation;
  public static void Start(){Stop();
#if GAME
WorkbenchRobotSpatial.Start();
WorkbenchRobotVisuals.RecoverAll();
#endif
Generation=Bootstrap.Generation;WorkbenchServoNeeds.Recover();foreach(WorkbenchArtifact product in Sims3.Gameplay.Queries.GetObjects<WorkbenchArtifact>())Bind(product);WorkbenchServoHud.Start();Alarm=AlarmManager.Global.AddAlarmRepeating(1,TimeUnit.Minutes,Pulse,1,TimeUnit.Minutes,"OFB crafted products",AlarmType.NeverPersisted,null);}
  public static void Stop(){
#if GAME
WorkbenchRobotSpatial.Stop();WorkbenchMunchieTrip.Stop();
#endif
if(Alarm!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(Alarm);Alarm=AlarmHandle.kInvalidHandle;WorkbenchTwirl.Stop();WorkbenchRobotRepair.Stop();WorkbenchRemotePound.Stop();foreach(WorkbenchArtifact product in new List<WorkbenchArtifact>(Poses.Keys))ReleasePose(product);WorkbenchServoHud.Stop();
#if GAME
WorkbenchServoRescue.Stop();
#endif
WorkbenchServoCommand.Stop();WorkbenchServoNeeds.Stop();WorkbenchRobotWorker.Stop();WorkbenchRobots.Stop();
#if GAME
   foreach(WorkbenchArtifact flower in new List<WorkbenchArtifact>(Clouds.Keys))EndPollen(flower);
#endif
   Flowers.Clear();}
  public static void Bind(WorkbenchArtifact product)
  {
   if(product==null||product.HasBeenDestroyed)return;
   if(product is CraftJackBoxEvil||product is CraftKiteEvil||product is CraftSprinklerEvil)product.Defective=true;
   CraftServo servo=product as CraftServo;if(servo!=null)WorkbenchServoInitialize.Bind(servo);
   CraftTwirl twirl=product as CraftTwirl;if(twirl!=null)WorkbenchTwirl.Bind(twirl);else WorkbenchPlay.Bind(product);
   if(product is CraftSnapdragon&&!Flowers.Contains(product)){Flowers.Add(product);if(product.NextEffectAt<=0)product.NextEffectAt=Bootstrap.Now+200.0/30;}
   if(Bootstrap.Ready&&!ModRemoval.InProgress&&product.Parent is OFBWorkbench)BenchPose(product);
   WorkbenchRobotDock dock=product as WorkbenchRobotDock;if(dock!=null&&!dock.InProgress&&Bootstrap.Ready&&!ModRemoval.InProgress){WorkbenchRobots.EnsureBody(dock);WorkbenchRobotRepair.Bind(dock);WorkbenchRobotWorker.Bind(dock);}
  }
  public static bool BenchPose(WorkbenchArtifact product)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||product==null||product.HasBeenDestroyed)return false;if(!(product.Parent is OFBWorkbench)||product.RecipeId>=7&&product.RecipeId<=12)return true;PoseLease lease;
   if(Poses.TryGetValue(product,out lease)){
    // Acquire/RequestState may yield. Publish ownership first, and never
    // acquire two drivers for a startup Bind racing the crafting interaction.
    if(lease.Pending&&lease.Task==Simulator.CurrentTask)return false;long deadline=Simulator.TicksElapsed()+75;
    while(lease.Pending&&!lease.Cancelled&&Bootstrap.Ready&&!product.HasBeenDestroyed&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
    return lease.Ready&&!lease.Cancelled&&Bootstrap.Ready&&!product.HasBeenDestroyed;
   }
   lease=new PoseLease();Poses.Add(product,lease);int generation=Bootstrap.Generation;bool retained=false;
   try{lease.Driver=StateMachineClient.Acquire(product,"ElanvrOFB0350BenchProduct"+product.RecipeId);if(lease.Driver==null||lease.Cancelled||generation!=Bootstrap.Generation||!Bootstrap.Ready||product.HasBeenDestroyed)return false;lease.Driver.UseActorBridgeOrigins=false;lease.Driver.SetActor("product",product);lease.Driver.EnterState("product","Enter");lease.Driver.RequestState(true,"product","Start",DriverRequestFlags.kRequestEmulateEdith,2);if(lease.Cancelled||generation!=Bootstrap.Generation||!Bootstrap.Ready||product.HasBeenDestroyed||!(product.Parent is OFBWorkbench))return false;lease.Ready=true;retained=true;return true;}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Craft.BenchPose",ex);return false;}
   finally{lease.Pending=false;if(!retained||lease.Cancelled){PoseLease current;if(Poses.TryGetValue(product,out current)&&current==lease)Poses.Remove(product);DisposePose(lease);}}
  }
  public static void Release(WorkbenchArtifact product){Flowers.Remove(product);
#if GAME
   EndPollen(product);
#endif
   ReleasePose(product);}
  public static void ReleasePose(WorkbenchArtifact product)
  {WorkbenchRobots.Suspend(product);PoseLease lease;if(!Poses.TryGetValue(product,out lease))return;Poses.Remove(product);lease.Cancelled=true;if(!lease.Pending)DisposePose(lease);}
  private static void DisposePose(PoseLease lease){StateMachineClient driver=lease.Driver;lease.Driver=null;if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}}
  public static void ShowConstruction(OFBWorkbench station,WorkbenchRecipeData recipe)
  {
   if(station==null||station.Order==null||station.Output==null||station.Output.HasBeenDestroyed)return;
   // 7F067AA0:2001/201D changes the RAW MATERIAL model at 40/50%, not
   // the finished product. Keep the output hidden until completion.
   if(!station.Order.Finished)station.Output.SetHiddenFlags(HiddenFlags.Model);
  }
  public static WorkbenchArtifact DefectiveResult(WorkbenchArtifact product,OFBWorkbench station,WorkbenchOrder order,int generation)
  {
   Sim worker=station.Worker;
   if(!ReplacementLive(product,station,order,worker,generation)||product.Parent!=station)return null;
   string name=product is CraftJackBox?"CraftJackBoxEvil":product is CraftKite?"CraftKiteEvil":product is CraftSprinkler?"CraftSprinklerEvil":null;
   if(name==null)return product;
   WorkbenchArtifact result=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+name,ProductVersion.BaseGame)as WorkbenchArtifact;
   if(result==null)return null;
   bool detached=false,transferred=false;
   try{
    if(!ReplacementLive(product,station,order,worker,generation)||product.Parent!=station)return null;
    result.SetHiddenFlags(HiddenFlags.Everything);result.CraftedBy=product.CraftedBy;result.CraftedName=product.CraftedName;
    result.CraftedDescription=product.CraftedDescription;result.ColorPreset=product.ColorPreset;result.Defective=true;result.InProgress=true;
    product.UnParent();detached=true;
    if(!result.ParentToSlot(station,Slot.ContainmentSlot_0))return null;
    result.AddToWorld();
    if(!ReplacementLive(product,station,order,worker,generation)||result.HasBeenDestroyed||result.Parent!=station)return null;
    transferred=true;return result;
   }finally{
    if(!transferred){
     try{if(!result.HasBeenDestroyed)result.Destroy();}
     finally{
      if(detached&&generation==Bootstrap.Generation&&!station.HasBeenDestroyed&&!product.HasBeenDestroyed
         &&station.Order==order&&station.Output==product&&product.Parent==null
         &&station.GetContainedObject(Slot.ContainmentSlot_0)==null)product.ParentToSlot(station,Slot.ContainmentSlot_0);
     }
    }
   }
  }
  private static bool ReplacementLive(WorkbenchArtifact product,OFBWorkbench station,WorkbenchOrder order,Sim worker,int generation)
  {return generation==Bootstrap.Generation&&WorkbenchService.Eligible(worker,station)&&!product.HasBeenDestroyed
    &&station.Worker==worker&&station.Order==order&&station.Output==product;}
  private static void Pulse()
  {
   if(!Bootstrap.Ready||Generation!=Bootstrap.Generation||ModRemoval.InProgress)return;
   WorkbenchServoNeeds.Tick();WorkbenchRobotWorker.Pulse();
#if GAME
   foreach(KeyValuePair<WorkbenchArtifact,Pollen> cloud in new Dictionary<WorkbenchArtifact,Pollen>(Clouds))if(cloud.Key.HasBeenDestroyed||!cloud.Key.InWorld||Bootstrap.Now>=cloud.Value.Until)EndPollen(cloud.Key);
#endif
   foreach(WorkbenchArtifact flower in new List<WorkbenchArtifact>(Flowers)){
    if(flower==null||flower.HasBeenDestroyed){Flowers.Remove(flower);continue;}if(!flower.InWorld||flower.InProgress||flower.Parent is OFBWorkbench||flower.LotCurrent==null||Bootstrap.Now<flower.NextEffectAt)continue;
    // Original 7F0A24FD:1001: 200-tick idle, optional 40+10-tick effect;
    // same floor, three tiles, includes bouquets marked for sale. Energy's
    // good delta is exactly zero; the bad variant can drain it.
    bool emit=RandomUtil.GetInt(0,99)<25;flower.NextEffectAt=Bootstrap.Now+(200+(emit?50:0))/30.0;
#if GAME
    if(emit){EndPollen(flower);Pollen cloud=new Pollen();cloud.Until=Bootstrap.Now+50/30.0;Clouds.Add(flower,cloud);cloud.Effects.Keep(flower.Defective?"pollenmetabad":"pollenmeta",flower,"slot_plant_smell_fx",true);}
#endif
    foreach(Sim sim in flower.LotCurrent.GetSims())if(sim!=null&&!sim.HasBeenDestroyed&&sim.Motives!=null&&sim.Level==flower.Level&&(sim.Position-flower.Position).LengthSqr()<=9){
     CommodityKind[] kinds={CommodityKind.Hunger,CommodityKind.Bladder,CommodityKind.Energy,CommodityKind.Fun,CommodityKind.Social,CommodityKind.Hygiene};int[] good={5,3,0,5,3,3},bad={-15,-30,-15,-30,-15,-30};
     for(int n=0;n<kinds.Length;n++){Motive motive=sim.Motives.GetMotive(kinds[n]);if(motive!=null&&motive.HasDecay)sim.Motives.ChangeValue(kinds[n],flower.Defective?bad[n]:good[n]);}
    }
   }
  }
 }
}
