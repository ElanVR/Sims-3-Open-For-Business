using Sims3.Gameplay.Utilities;
using Sims3.Gameplay;
using Sims3.Gameplay.Autonomy;
using System;
using Sims3.UI;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public sealed class OpenOwnedBusiness:ImmediateInteraction<Sim,Computer>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,Computer,OpenOwnedBusiness>
  {
   public override string[] GetPath(bool female){return new string[]{Localization.LocalizeString("Gameplay/Core/Lot:RealEstateInteractionsPath")};}
   protected override string GetInteractionName(Sim a,Computer t,InteractionObjectPair p){return OFBLocalization.Text("Abrir Negocio en solar comunitario propio");}
   protected override bool Test(Sim a,Computer t,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&Bootstrap.Ready&&a!=null&&a.SimDescription!=null&&a.SimDescription.YoungAdultOrAbove&&a.Household!=null;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run(){try{return BusinessDeviceAction.Queue(Actor,Target,5);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("OpenOwnedBusiness",ex);return false;}}
 }
}
