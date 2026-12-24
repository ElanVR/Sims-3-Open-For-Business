using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Elanvr.OpenForBusiness;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public class CommercialProp:GameObject
 {public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);}}
 [Persistable]public sealed class CommercialAwning:GameObject,IHasCustomPrice
 {
  public bool ToolMade,TileRoot;public bool ToolPreview;public int TileX,TileZ,Style,DeckLevel;public int ToolOrientationVersion;public int ToolSupportVersion;public bool WallViewHidden;public float BaseHeight;public ulong ToolModel;
  public int CustomPrice{get{return ToolMade?(ToolPreview?0:TileRoot?AwningGrid.Price(Style):0):Math.Max(0,PurchasedPrice+ValueModifier);}}
  public override bool HandToolAllowUserPickup(){return !ToolMade&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return !ToolMade&&base.CanBeSold();}public override bool CanBeRepossessed(bool doInUseCheck){return !ToolMade&&base.CanBeRepossessed(doInUseCheck);}
  public void RefreshToolModel(){if(ToolMade&&ToolModel!=0){SetModel(new ResourceKey(ToolModel,0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}}
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);RefreshToolModel();AwningBuilder.RecoverOrientation(this);AwningVisibility.Bind(this);}
 }
 [Persistable]public sealed class AdmissionTicketProp:CommercialProp{}
 [Persistable]public class CommercialSign:GameObject
 {
  public bool Lit=true;protected virtual string Label{get{return "ProduceMarketSign";}}
  public void RefreshLight(){if(!HasBeenDestroyed){SetModel(CommercialBusiness.Model(Label+(Lit?"":"Off")));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}}
  public override void OnStartup(){base.OnStartup();Bootstrap.Defer(delegate{if(!HasBeenDestroyed){RefreshLight();CommercialBusiness.Bind(this);}});}
 }
 [Persistable]public sealed class ProduceMarketSign:CommercialSign{protected override string Label{get{return "ProduceMarketSign";}}}
 [Persistable]public sealed class SynapseSign:CommercialSign{protected override string Label{get{return "SynapseSign";}}}
 [Persistable]public sealed class ClothingSaleSign:CommercialSign{protected override string Label{get{return "ClothingSaleSign";}}}
 [Persistable]public sealed class TicketMachine:GameObject
 {
  public bool Enabled=false,Configured;public GameObject Screen;[Persistable(false)]private ulong User;[Persistable(false)]private TicketUse UserAction;
  public bool AvailableTo(Sim sim){return User==0||sim!=null&&User==sim.SimDescription.SimDescriptionId;}
  public bool Claim(Sim sim){if(sim==null||HasBeenDestroyed||!AvailableTo(sim))return false;User=sim.SimDescription.SimDescriptionId;return true;}
  public void Release(ulong id){if(User==id)User=0;}
  public bool ClaimUse(Sim sim,TicketUse action){if(UserAction!=null&&UserAction!=action)return false;if(!Claim(sim))return false;UserAction=action;return true;}
  public void ReleaseUse(TicketUse action){if(UserAction!=action)return;UserAction=null;User=0;}
  public void ShowScreen(int state)
  {
   if(HasBeenDestroyed||Screen==null||Screen.HasBeenDestroyed)return;
   Screen.SetModel(CommercialBusiness.Model("TicketScreen"+(state==0?"off":"state"+Math.Max(1,Math.Min(3,state)))));Sims3.SimIFace.Objects.EnableDropShadow(Screen.ObjectId,false);
  }
  public void EnsureScreen()
  {
   if(HasBeenDestroyed)return;
   if(Screen==null||Screen.HasBeenDestroyed){Screen=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBTicketScreenoff",ProductVersion.BaseGame)as GameObject;if(Screen==null)return;}
   if(Screen.Parent!=this){if(Screen.Parent!=null)Screen.UnParent();if(!Screen.ParentToSlot(this,Slot.ContainmentSlot_1))return;}Screen.AddToWorld();ShowScreen(Enabled?1:0);
  }
  public override void OnStartup(){base.OnStartup();User=0;UserAction=null;Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed){EnsureScreen();CommercialBusiness.Bind(this);}});}
 }
 [Persistable]public sealed class CarDisplay:ParkingSpace
 {
  public bool Rotating=true;[Persistable(false)]private StateMachineClient Driver;
  public override void OnStartup(){base.OnStartup();RemoveInteractionByType(Vehicle.BuyVehicleFromISupportsBuyingVehicles.Singleton);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed){RestoreVehicleAnchor();CommercialBusiness.Bind(this);RefreshRotation();}});}
  public override bool HandToolAllowPlacementInSlot(IGameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks)
  {IGameObject occupant=GetContainedObject(Slot.ContainmentSlot_0);bool allowed=slot==Slot.ContainmentSlot_0&&obj is CarOwnable&&(occupant==null||occupant==obj);checks.IgnoreSlotPlacementFlags=allowed;checks.IgnoreIntersectionCheck=allowed;checks.CacheResult=false;return allowed;}
  private void RestoreVehicleAnchor()
  {GameObject car=GetContainedObject(Slot.ContainmentSlot_0)as GameObject;if(car!=null&&!car.HasBeenDestroyed&&car.Parent==this){bool attached=car.ParentToSlot(this,Slot.ContainmentSlot_0);Bootstrap.Trace("CAR_DISPLAY_ANCHOR; platform="+ObjectId+"; car="+car.ObjectId+"; reattached="+attached+"; platformY="+Position.y+"; slotY="+GetSlotPosition(Slot.ContainmentSlot_0).y+"; carY="+car.Position.y);}}
  public override void OnHandToolChildSlotted(IGameObject obj,Slot slot){base.OnHandToolChildSlotted(obj,slot);Bootstrap.Defer(delegate{GameObject car=obj as GameObject;if(car!=null&&!car.HasBeenDestroyed){RestoreVehicleAnchor();Bootstrap.Bind(car);}});}
  public void RefreshRotation()
  {
   if(!Bootstrap.Ready||HasBeenDestroyed||!Rotating||IsOnHandTool){StopRotation();return;}if(Driver!=null)return;
   try{Driver=StateMachineClient.Acquire(this,"ElanvrOFBCarDisplayRotate");if(Driver==null)return;Driver.SetActor("platform",this);Driver.EnterState("platform","Enter");Driver.RequestState(false,"platform","LoopRotate");}catch(ResetException){throw;}catch(Exception ex){Rotating=false;try{StopRotation();}catch{}Bootstrap.Error("Car display animation",ex);}
  }
  public void StopRotation(){StateMachineClient driver=Driver;Driver=null;if(driver!=null){try{driver.Reset();}finally{driver.Dispose();}}}
  public override void OnHandToolPickup(ePickupTypeHandTool type){StopRotation();base.OnHandToolPickup(type);}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Bootstrap.Defer(delegate{if(!HasBeenDestroyed){RestoreVehicleAnchor();RefreshRotation();}});}
  public override void Dispose(){StopRotation();base.Dispose();}
 }
}
