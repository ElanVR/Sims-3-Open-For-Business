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
  {if(!Bootstrap.Ready||generation!=Bootstrap.Generation||actor==null||actor.HasBeenDestroyed||actor.LotCurrent!=lot||actor.HasExitReason(ExitReason.Canceled|ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.RouteFailed))return false;if(command==5)return true;BusinessData business=Registry.At(lot);return command==0?actor.LotHome==lot&&business==null:BusinessUI.Valid(actor,business)&&(command!=2||Market.IsHomeBusiness(business));}
  public static string Name(int command)
  {return OFBLocalization.Text(command==0?"Abrir Negocio en Casa":command==1?"Contratar empleados para este solar":command==2?"Cerrar Negocio":"Abrir Negocio en solar comunitario propio");}
  public static void Execute(Sim actor,int command){if(command==5)BusinessUI.OpenOwnedCommunity(actor);else BusinessUI.PhoneAction(actor,command);}
  public static bool Queue(Sim actor,GameObject device,int command)
  {
   if(actor==null||actor.InteractionQueue==null)return false;
   Computer computer=device as Computer;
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
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,Computer,BusinessComputerAction>
  {
   public int Command;public Definition(){}public Definition(int command){Command=command;}
   protected override string GetInteractionName(Sim actor,Computer computer,InteractionObjectPair pair){return BusinessDeviceAction.Name(Command);}
   protected override bool Test(Sim actor,Computer computer,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&computer!=null&&!computer.HasBeenDestroyed;}
  }
  protected override bool Run()
  {
   int command=((Definition)InteractionDefinition).Command,generation=Bootstrap.Generation;Lot lot=Actor.LotCurrent;
   if(!BusinessDeviceAction.Valid(Actor,command,lot,generation))return false;StandardEntry();
   if(!Target.StartComputing(this,SurfaceHeight.Table,true)){StandardExit();return false;}
   Target.StartVideo(Computer.VideoType.Browse);AnimateSim("WorkTyping");
   bool valid=BusinessDeviceAction.Valid(Actor,command,lot,generation)&&!Actor.HasExitReason(ExitReason.Default);
   if(valid){Bootstrap.Trace("BUSINESS_DEVICE; device="+Target.GetType().Name+"; command="+command);BusinessDeviceAction.Execute(Actor,command);}
   Target.StopComputing(this,Computer.StopComputingAction.TurnOff,false);StandardExit();return valid;
  }
 }
}
