using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness
{
 internal static class WorkbenchProductMenu
 {
  // TS2 product Sell-for-$ pushes the station interaction (e.g. brick
  // 7FDDC673:102B/102C); playing/undocking still requires placement first.
  internal static void Append(Sim actor,WorkbenchArtifact product,List<InteractionObjectPair> results)
  {
   if(actor==null||product==null||product.HasBeenDestroyed||product.InProgress||results==null)return;
   OFBWorkbench station=product.Parent as OFBWorkbench;
   if(station==null||station.HasBeenDestroyed||station.Output!=product||station.Order==null||!station.Order.Finished)return;
   var definition=new WorkbenchInteraction.Definition(WorkbenchInteraction.Command.Sell,station.Order.RecipeId){ExpectedOutput=product};
   if(!definition.Available(actor,station))return;
   foreach(InteractionObjectPair pair in results){
    WorkbenchInteraction.Definition existing=pair.InteractionDefinition as WorkbenchInteraction.Definition;
    if(pair.Target==station&&existing!=null&&existing.Action==WorkbenchInteraction.Command.Sell)return;
   }
   results.Add(new InteractionObjectPair(definition,station));
  }
 }
}
