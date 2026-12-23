"""Apply the scoped 0322 runtime repair in place, preserving source hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new):
 p=B/rel;s=p.read_text(encoding='utf8');assert s.count(old)==1,(rel,old[:100]);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 edit('modules/core/lifecycle/Bootstrap.cs','0.32.1.0','0.32.2.0')
 edit('modules/core/lifecycle/Bootstrap.cs','0.32.1','0.32.2')
 p='modules/shared/customers/RetailConsideration.cs'
 marker='  public static bool Continue(VisitData visit,StockData stock,InteractionInstance owner,int bonus)'
 edit(p,marker,'''  public static InteractionInstance CreateBrowse(StockData stock,Sim sim,InteractionPriority priority)
  {
   if(stock==null||stock.Display==null||sim==null)return null;
   InteractionDefinition definition=stock.Pets?(InteractionDefinition)new PetShopBrowse.Definition(stock):stock.Clothing?(InteractionDefinition)new ClothingBrowse.Definition(stock):new Browse.Definition(stock);
   return definition.CreateInstance(stock.Display,sim,priority,false,true);
  }
'''+marker)
 edit(p,'InteractionInstance next=stock.Clothing?new ClothingBrowse.Definition(stock).CreateInstance(stock.Display,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true):new Browse.Definition(stock).CreateInstance(stock.Display,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);','InteractionInstance next=CreateBrowse(stock,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected));')
 edit('modules/shared/customers/CustomerBehaviour.cs','InteractionInstance action=selected.Pets?new PetShopBrowse.Definition(selected).CreateInstance(selected.Display,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true):selected.Clothing?new ClothingBrowse.Definition(selected).CreateInstance(selected.Display,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true):new Browse.Definition(selected).CreateInstance(selected.Display,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);','InteractionInstance action=RetailConsideration.CreateBrowse(selected,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected));')
 edit('modules/shared/customers/CustomerWindowShopping.cs','new Browse.Definition(stock).CreateInstance(stock.Display,Actor,GetPriority(),false,true)','RetailConsideration.CreateBrowse(stock,Actor,GetPriority())')
 edit('modules/shared/socials/BusinessSocial.cs','action is Browse||action is ClothingBrowse||action is WaitForHelp','action is Browse||action is ClothingBrowse||action is PetShopBrowse||action is WaitForHelp')
 edit('modules/pets/logic/PetShop.cs','sim.Autonomy.AllowedToRunMetaAutonomy=false;','PetDisplayWait.CancelAutonomous(sim,display);')
 edit('modules/pets/logic/PetShop.cs','PetSaleToken token=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.EP5)as PetSaleToken;if(token==null)return false;','''// The receipt OBJD is group 0; EP5 is required for the animals, not
   // for this hidden merchandise token. The native factory uses the group
   // derived from ProductVersion and does not search other groups.
   PetSaleToken token=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.BaseGame)as PetSaleToken;
   if(token==null){Bootstrap.Trace("PET_TOKEN_FACTORY_FAILED; buyer="+visit.SimId+"; display="+display.ObjectId+"; product=ElanvrOFBPetSaleToken; group=0");return false;}''')
 edit('modules/pets/logic/PetShop.cs',' public sealed class PetDisplayWait:Interaction<Sim,PetShopDisplay>',' [Persistable]public sealed class PetDisplayWait:Interaction<Sim,PetShopDisplay>')
 edit('modules/pets/logic/PetShop.cs','  protected override bool Run(){if(Target==null||Target.Animal==null||Target.Animal.Pet.CreatedSim!=Actor)return false;Actor.LoopIdle();while(Bootstrap.Ready&&!Target.HasBeenDestroyed&&Target.Stocked&&Actor.Parent==Target)if(Actor.WaitForExitReason(2,ExitReason.Default))break;return true;}','''  // This lock belongs only to the technical animal held by this display.
  // Persist its ownership with the interaction, as the native counter persists.
  private bool OwnAutonomyLock,PreviousMetaAutonomy;
  private static bool Held(Sim actor,PetShopDisplay target)
  {return actor!=null&&target!=null&&!target.HasBeenDestroyed&&target.Stocked&&target.AnimalDisplayOwner==target.ObjectId.Value&&PetOwnership.IsHeld(target.Animal)&&target.Animal.Pet.CreatedSim==actor&&actor.Parent==target;}
  public static void CancelAutonomous(Sim actor,PetShopDisplay target)
  {if(!Held(actor,target)||actor.InteractionQueue==null)return;foreach(InteractionInstance action in new List<InteractionInstance>(actor.InteractionQueue.InteractionList))if(action!=null&&action.Autonomous&&!(action is PetDisplayWait))actor.InteractionQueue.CancelInteraction(action,false);}
  protected override bool Run()
  {
   if(!Held(Actor,Target))return false;
   try{
    if(!OwnAutonomyLock){PreviousMetaAutonomy=Actor.Autonomy.AllowedToRunMetaAutonomy;Actor.Autonomy.IncrementAutonomyDisabled();OwnAutonomyLock=true;}
    else if(!Actor.Autonomy.AutonomyDisabled)Actor.Autonomy.IncrementAutonomyDisabled();
    Actor.Autonomy.AllowedToRunMetaAutonomy=false;CancelAutonomous(Actor,Target);Actor.LoopIdle();
    while(Bootstrap.Ready&&Held(Actor,Target)){CancelAutonomous(Actor,Target);if(Actor.WaitForExitReason(2,ExitReason.Default))break;}
    return true;
   }finally{if(OwnAutonomyLock){Actor.Autonomy.DecrementAutonomyDisabled();Actor.Autonomy.AllowedToRunMetaAutonomy=PreviousMetaAutonomy;OwnAutonomyLock=false;}}
  }''')
 p='modules/pets/logic/PetShopInteraction.cs';s=(B/p).read_text(encoding='utf8');start=s.index('  protected override bool Run()',s.index(' public sealed class PetShopBrowse:'));end=s.index('\n }\n public static class PetShopAnimation',start)
 body='''  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;StockData stock=d==null?null:d.Stock;BusinessData b=Registry.ForStock(stock);VisitData visit=null;CustomerBrain brain=null;
   bool bought=false,entered=false,reserved=false;string result="unavailable";int generation=Bootstrap.Generation;
   try{
    if(stock==null||b==null||!b.Open||Actor.IsSelectable||Target==null||!Target.Ready||Target.ReservedBy!=0)return false;
    BusinessSession session=Market.Session(b,true);visit=session.Find(Actor.SimDescription.SimDescriptionId)??session.Admit(Actor);
    if(visit==null||!MixedBusiness.CanStartService(visit)||!PetShop.CanNpcBuy(visit,Target)){result="capacity_or_visit";return false;}
    Target.ReservedBy=visit.SimId;reserved=true;result="route_failed";
    if(!Actor.RouteToSlotAndCheckInUse(Target,Slot.RoutingSlot_0))return false;
    result="stock_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!stock.Available||!b.Open)return false;
    visit.Stock=stock;visit.Activity=CustomerActivity.Shopping;brain=CustomerBehaviour.Brain(visit);if(brain.DecisionRecorded||brain.ProductKey!=Target.ObjectId.Value)brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);brain.ProductKey=Target.ObjectId.Value;
    StandardEntry();entered=true;BeginCommodityUpdates();
    result="owner_changed";if(!RetailConsideration.Begin(visit,stock,this))return false;
    while(Bootstrap.Ready&&generation==Bootstrap.Generation&&b.Open&&stock.Available&&visit.Stock==stock&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp&&brain.Interest<99&&!CustomerRules.BrowseFailed(brain)){
     result="cancelled";if(!DoTimedLoop(1,ExitReason.Default))return false;
     result="owner_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!RetailConsideration.Considering(visit))return false;RetailConsideration.Advance(visit,stock,this);
    }
    result="stock_changed";if(!Bootstrap.Ready||generation!=Bootstrap.Generation||!stock.Available||visit.Stock!=stock||!b.Open)return false;
    bool buy=brain.Interest>=99&&CustomerBehaviour.Afford(visit,stock)&&PetShop.CanNpcBuy(visit,Target);
    result=brain.NeedsHelp?"needs_help":brain.Interest<99?"rejected":!CustomerBehaviour.Afford(visit,stock)?"funds":"capacity";
    if(buy){result="animation_cancelled";if(!PetShopAnimation.Play(Actor,Target)||!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;buy=PetShop.TakeNpc(visit,stock);bought=buy;result=bought?"basket_added":"basket_failed";}
    CustomerBehaviour.Decision(visit,stock,buy);if(bought){CustomerBasket.EnsureCarry(visit);if(Bootstrap.Ready&&generation==Bootstrap.Generation&&CustomerBehaviour.WantsToLeave(visit))session.BeginCheckout(visit);}return true;
   }catch(ResetException){result="reset";throw;}catch(Exception ex){result="exception";Bootstrap.Error("PetShop.Browse",ex);return false;}
   finally{
    Bootstrap.Trace("PET_BROWSE_RESULT; buyer="+(visit==null?0:visit.SimId)+"; display="+(Target==null?"none":Target.ObjectId.ToString())+"; result="+result+"; interest="+(brain==null?-1:brain.Interest)+"; cycles="+(brain==null?0:brain.BrowseCycles)+"; minutes="+(brain==null?0:brain.BrowseMinutes));
    RetailConsideration.End(visit,this);if(entered){EndCommodityUpdates(bought);StandardExit();}if(reserved&&!Target.HasBeenDestroyed&&Target.ReservedBy==visit.SimId)Target.ReservedBy=0;
   }
  }'''
 (B/p).write_text(s[:start]+body+s[end:],encoding='utf8')
 p='modules/core/diagnostics/OFBDebug.cs';marker='            foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())'
 # Literal full line has a condition appended.
 s=(B/p).read_text(encoding='utf8');i=s.index(marker)
 extra='''            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay display in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay>())if(display!=null&&!display.HasBeenDestroyed){
                Sim animal=display.Animal==null||display.Animal.Pet==null?null:display.Animal.Pet.CreatedSim;
                Row("PET_DISPLAY; object="+display.ObjectId,"stocked="+display.Stocked+"; notForSale="+display.NotForSale+"; version="+display.SaleStateVersion+"; reserved="+display.ReservedBy+"; ready="+display.Ready+"; held="+PetOwnership.IsHeld(display.Animal)+"; pet="+(display.Animal==null?0:display.Animal.PetId)+"; parent="+(animal==null?"none":animal.Parent+"")+"; autonomyDisabled="+(animal!=null&&animal.Autonomy.AutonomyDisabled),full,seen);
            }
'''
 (B/p).write_text(s[:i]+extra+s[i:],encoding='utf8')
 print('0322 scoped runtime changes applied in place.')
if __name__=='__main__':main()
