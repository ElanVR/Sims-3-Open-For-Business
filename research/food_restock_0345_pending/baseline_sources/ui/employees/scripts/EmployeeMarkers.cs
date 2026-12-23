using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class EmployeeMarkers
 {
  private static Window sMain;private static DateTime sNext;private static bool sQueued;
  private static readonly Dictionary<ulong,EmployeeStatusSphere> Markers=new Dictionary<ulong,EmployeeStatusSphere>();
  public static void Start(){if(sMain!=null)return;Recover();sMain=UIManager.GetMainWindow();if(sMain!=null)sMain.Tick+=Tick;}
  private static void Recover(){foreach(EmployeeStatusSphere marker in Sims3.Gameplay.Queries.GetObjects<EmployeeStatusSphere>())Destroy(marker);}
  private static void Tick(WindowBase sender,UIEventArgs e)
  {
   if(sQueued||DateTime.UtcNow<sNext)return;sNext=DateTime.UtcNow.AddMilliseconds(100);sQueued=true;int generation=Bootstrap.Generation;
   BusinessBuildTools.Defer(delegate{if(generation!=Bootstrap.Generation)return;sQueued=false;try{Update();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("EmployeeMarkers",ex);Clear();}});
  }
  public static bool Show(BusinessData business,StaffData staff,Sim sim)
  {return Bootstrap.Ready&&business!=null&&!business.PublicCommunity&&business.StaffOnDuty&&staff!=null&&!staff.Quit&&!staff.SentHome&&sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==Registry.Lot(business);}
  private static void Update()
  {
   BusinessData business=Registry.At(BusinessContext.ViewedLot);bool visible=Bootstrap.Ready&&GameStates.IsLiveState&&!UIManager.IsModal()&&UIManager.GetSceneWindow()!=null&&!UIManager.GetSceneWindow().MapViewModeEnabled;
   List<ulong> keep=new List<ulong>();if(visible&&business!=null)foreach(StaffData staff in business.Employees){SimDescription description=SimDescription.Find(staff.SimId);Sim sim=description==null?null:description.CreatedSim;if(!Show(business,staff,sim))continue;
    EmployeeStatusSphere marker;if(Markers.TryGetValue(staff.SimId,out marker)&&(marker==null||marker.HasBeenDestroyed||marker.Subject!=sim)){Destroy(marker);Markers.Remove(staff.SimId);marker=null;}
    if(marker==null){GameObject created=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBEmployeeStatus",ProductVersion.BaseGame)as GameObject;marker=created as EmployeeStatusSphere;if(marker==null){if(created!=null)created.Destroy();continue;}marker.SetHiddenFlags(HiddenFlags.Everything);marker.AddToWorld();
     // Same human containment slot and offset as native PlumbBob.ParentTo.
     // Never occupy it or force a Sim into the bind pose.
     ISlots slots=AppDomain.CurrentDomain.GetData("Slots")as ISlots;Vector3 offset=new Vector3(.097f,1.58f,-.113f),axis=Vector3.UnitY;
     if(slots==null){Destroy(marker);continue;}TransformParentingReturnCode result=slots.AttachToSlot(marker.ObjectId,sim.ObjectId,(uint)Sim.ContainmentSlots.RightCarry,false,false,ref offset,ref axis,0f);
     if(!Slots.IsSuccess(result)){Destroy(marker);Bootstrap.Trace("EMPLOYEE_SPHERE_ATTACH_FAILED; sim="+staff.SimId+"; result="+result);continue;}
     marker.Subject=sim;Markers.Add(staff.SimId,marker);Bootstrap.Trace("EMPLOYEE_SPHERE_CREATED; sim="+staff.SimId+"; object="+marker.ObjectId);
    }
    marker.SetMood(EmployeeNeedsRules.MoodPercent(sim.MoodManager==null?0:sim.MoodManager.MoodValue));marker.SetHiddenFlags(HiddenFlags.Nothing);keep.Add(staff.SimId);
   }
   foreach(ulong id in new List<ulong>(Markers.Keys))if(!keep.Contains(id)){Destroy(Markers[id]);Markers.Remove(id);}
  }
  private static void Destroy(EmployeeStatusSphere marker){if(marker==null||marker.HasBeenDestroyed)return;marker.SetHiddenFlags(HiddenFlags.Everything);try{if(marker.Parent!=null)marker.UnParent();}finally{marker.Destroy();}}
  private static void Clear(){foreach(EmployeeStatusSphere marker in Markers.Values)Destroy(marker);Markers.Clear();}
  public static void Stop(){if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;sMain=null;sQueued=false;sNext=DateTime.MinValue;Clear();}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable(false)]public sealed class EmployeeStatusSphere:GameObject
 {
  private static readonly ulong[] Models={15505364506001325386UL,15505364506001325387UL,15505364506001325384UL,15505364506001325385UL};private int mMood=-1;
  [Persistable(false)]public Sim Subject;
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Animation.CreateTransformController(ObjectId);Animation.DisableForceDiscontinuousOnParenting(ObjectId);}
  public void SetMood(int mood){int index=mood>=70?0:mood>=45?1:mood>=20?2:3;if(index==mMood)return;SetModel(new ResourceKey(Models[index],0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);mMood=index;}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleado");}
 }
}
