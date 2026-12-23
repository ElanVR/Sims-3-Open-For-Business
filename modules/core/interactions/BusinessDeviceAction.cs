using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
namespace Elanvr.OpenForBusiness
{
 public static class BusinessDeviceAction
 {
  public static bool Valid(Sim actor,int command,Lot lot,int generation)
  {if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor==null||actor.HasBeenDestroyed||actor.LotCurrent!=lot||actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed))return false;if(command==5)return true;BusinessData business=Registry.At(lot);return command==0?BusinessUI.CanCreate(actor,lot)&&business==null:BusinessUI.Valid(actor,business)&&(command!=2||Market.IsHomeBusiness(business));}
  public static string Name(int command)
  {return OFBLocalization.Text(command==0?"Abrir Negocio en Casa":command==1?"Contratar empleados para este solar":command==2?"Cerrar Negocio":"Abrir Negocio en solar comunitario propio");}
  public static bool Fixed(GameObject device){return device!=null&&!device.HasBeenDestroyed&&device.InWorld&&!device.InInventory&&(device is Computer||device is Phone&&!(device is PhoneCell));}
  // The lot a business menu is about: a fixed device's own lot, otherwise (cell phone) the Sim's lot.
  public static Lot DeviceLot(Sim actor,GameObject device){return Fixed(device)?device.LotCurrent:actor==null?null:actor.LotCurrent;}
  public static void Execute(Sim actor,int command){if(command==5)BusinessUI.OpenOwnedCommunity(actor);else BusinessUI.PhoneAction(actor,command);}
  public static bool Queue(Sim actor,GameObject device,int command)
  {
   if(actor==null||actor.InteractionQueue==null)return false;
   Computer computer=device as Computer;
   // 0.38.19: a fixed computer or telephone on another lot: travel there first, then use it (native TS3 behaviour).
   if(Fixed(device)&&device.LotCurrent!=actor.LotCurrent){InteractionDefinition use=computer!=null?(InteractionDefinition)new BusinessComputerAction.Definition(command):new BusinessTelephoneAction.Definition(command);bool remote=BusinessTravel.Remote(actor,device,false,true);InteractionInstance trip=remote?new BusinessTravelTo.Definition(use,true).CreateInstance(device,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true):null;bool queued=trip!=null&&actor.InteractionQueue.Add(trip);Bootstrap.Trace("BUSINESS_DEVICE_TRIP; device="+device.GetType().Name+"; command="+command+"; lot="+(device.LotCurrent==null?0:device.LotCurrent.LotId)+"; remote="+remote+"; queued="+queued);return queued;}
   if(computer!=null)return actor.InteractionQueue.Add(new BusinessComputerAction.Definition(command).CreateInstance(computer,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
   Phone phone=device as Phone;
   if(phone==null&&device is Sim&&actor.Inventory!=null)phone=actor.Inventory.Find<PhoneCell>();
   if(phone==null||phone.HasBeenDestroyed||!phone.IsUsableBy(actor))return false;
   return actor.InteractionQueue.Add(new BusinessTelephoneAction.Definition(command).CreateInstance(phone,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
  }
 }
 public sealed class BusinessTelephoneAction:Phone.Call
 {
  private int Generation;private Lot Origin;private bool Finished;
  [DoesntRequireTuning]public sealed class Definition:CallDefinition<BusinessTelephoneAction>
  {
   public int Command;public Definition(){}public Definition(int command){Command=command;}
   protected override string GetInteractionName(Sim actor,Phone phone,InteractionObjectPair pair){return BusinessDeviceAction.Name(Command);}
   protected override bool Test(Sim actor,Phone phone,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&base.Test(actor,phone,auto,ref tip);}
  }
  protected override DialBehavior GetDialBehavior(){Generation=Bootstrap.Generation;Origin=Actor.LotCurrent;return BusinessDeviceAction.Valid(Actor,((Definition)InteractionDefinition).Command,Origin,Generation)?DialBehavior.Pickup:DialBehavior.DoNotPick;}
  protected override ConversationBehavior OnCallConnected(){return BusinessDeviceAction.Valid(Actor,((Definition)InteractionDefinition).Command,Origin,Generation)?ConversationBehavior.Chat:ConversationBehavior.JustHangUp;}
  protected override void OnCallFinished()
  {int command=((Definition)InteractionDefinition).Command;if(Finished||Actor.HasExitReason(ExitReason.Default)||!BusinessDeviceAction.Valid(Actor,command,Origin,Generation))return;Finished=true;Bootstrap.Trace("BUSINESS_DEVICE; device="+Target.GetType().Name+"; command="+command);BusinessDeviceAction.Execute(Actor,command);}
 }
 public sealed class BusinessComputerAction:Computer.ComputerInteraction
 {
  // 0.38.22: a [DoesntRequireTuning] definition has no posture tuning, so the Sim was never seated and
  // Computer.StartComputing refused (it needs the Sim sitting at the computer). Borrow the native computer
  // posture preconditions, exactly as InteractionInstance.Init copies them from tuning for native options.
  public override void Init(ref InteractionInstanceParameters parameters){base.Init(ref parameters);if(PosturePreconditions==null)PosturePreconditions=NativePosture();}
  private static Sims3.Gameplay.ActorSystems.PreconditionOptions NativePosture()
  {foreach(string name in new string[]{"Sims3.Gameplay.Objects.Electronics.Computer+CheckRealEstate+Definition","Sims3.Gameplay.Objects.Electronics.Computer+BrowseWeb+Definition"}){InteractionTuning tuning=AutonomyTuning.GetTuning(name,typeof(Computer).FullName);if(tuning!=null&&tuning.PosturePreconditions!=null)return new Sims3.Gameplay.ActorSystems.PreconditionOptions(tuning.PosturePreconditions);}Bootstrap.Trace("BUSINESS_DEVICE_NO_POSTURE_TUNING");return null;}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Computer,BusinessComputerAction>
  {
   public int Command;public Definition(){}public Definition(int command){Command=command;}
   protected override string GetInteractionName(Sim actor,Computer computer,InteractionObjectPair pair){return BusinessDeviceAction.Name(Command);}
   protected override bool Test(Sim actor,Computer computer,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&computer!=null&&!computer.HasBeenDestroyed;}
  }
  protected override bool Run()
  {
   int command=((Definition)InteractionDefinition).Command,generation=Bootstrap.Generation;Lot lot=Actor.LotCurrent;
   if(!BusinessDeviceAction.Valid(Actor,command,lot,generation)){Bootstrap.Trace("BUSINESS_DEVICE_REFUSED; device="+Target.GetType().Name+"; command="+command+"; lot="+(lot==null?0:lot.LotId));return false;}StandardEntry();
   if(!Target.StartComputing(this,SurfaceHeight.Table,true)){string transition="?";try{InteractionInstance t=PosturePreconditions==null?null:Actor.Posture.GetTransition(this);transition=t==null?"none":t.GetType().FullName+"@"+(t.Target==null?"null":t.Target.GetType().Name);}catch(ResetException){throw;}catch(Exception ex){transition="error:"+ex.GetType().Name;}Bootstrap.Trace("BUSINESS_DEVICE_NOT_STARTED; device="+Target.GetType().Name+"; command="+command+"; posturePre="+(PosturePreconditions!=null)+"; posture="+(Actor.Posture==null?"null":Actor.Posture.GetType().Name)+"; container="+(Actor.Posture==null||Actor.Posture.Container==null?"none":Actor.Posture.Container.GetType().Name)+"; parent="+(Target.Parent==null?"none":Target.Parent.GetType().Name)+"; transition="+transition);StandardExit();return false;}
   Target.StartVideo(Computer.VideoType.Browse);AnimateSim("WorkTyping");
   bool valid=BusinessDeviceAction.Valid(Actor,command,lot,generation)&&!Actor.HasExitReason(ExitReason.Default);
   if(valid){Bootstrap.Trace("BUSINESS_DEVICE; device="+Target.GetType().Name+"; command="+command);BusinessDeviceAction.Execute(Actor,command);}
   Target.StopComputing(this,Computer.StopComputingAction.TurnOff,false);StandardExit();return valid;
  }
 }
}
