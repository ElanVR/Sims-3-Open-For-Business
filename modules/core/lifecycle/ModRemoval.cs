using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    public static class ModRemoval
    {
        private static string sRequested;private static int sGeneration;
        public static bool InProgress{get;private set;}


        public static string DiagnosticStatus(){return Status();}
        public static void ShowMenu(Sim actor)
        {
            if(!Bootstrap.Ready||actor==null||actor!=Sim.ActiveActor||!actor.IsSelectable||InProgress)return;int generation=Bootstrap.Generation;
            List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();rows.Add(BusinessUI.Row("status",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Revisar estado"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar referencias del mod")));rows.Add(BusinessUI.Row("world",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar este mundo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Retirar objetos y negocios del mundo actual")));rows.Add(BusinessUI.Row("all",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar la partida"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar la retirada completa del mod")));
            string chosen=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar desinstalación de Open For Business"),rows) as string;
            if(chosen==null||generation!=Bootstrap.Generation||!Bootstrap.Ready||actor!=Sim.ActiveActor||!actor.IsSelectable)return;
            sRequested=chosen;sGeneration=generation;
        }
        public static bool Process()
        {
            if(InProgress)return true;if(sRequested==null)return false;string command=sRequested;sRequested=null;if(sGeneration!=Bootstrap.Generation)return false;
            if(command!="all"&&command!="world"&&command!="status")return false;
            if(command=="status"){Bootstrap.RuntimeReport(Status());Bootstrap.Notify(Sim.ActiveActor,Status(),false);return false;}
            if(Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress){Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Espera a que termine el guardado antes de retirar el mod."),true);return false;}
            bool worldOnly=command=="world";List<int> foreign=ForeignWorlds();if(!worldOnly&&foreign.Count>0){Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hay referencias del mod en {0} mundos de viaje distintos. Visítalos y elige «Preparar este mundo» en el menú de desinstalación. Después vuelve y elige «Preparar la partida». «Revisar estado» muestra los identificadores.",foreign.Count),true);Bootstrap.RuntimeReport(Status());return false;}
            int objects=OwnedObjects().Count;
            string removalMessage=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar {0} para desinstalar Abren Negocios\n\nSe cerrarán sus negocios, se devolverán las compras sin pagar y se retirarán {1} objetos del mod. Se conservarán los atuendos guardados y los objetos nativos.\n\nAl terminar tendrás que guardar en una ranura nueva, salir y quitar el paquete. Esta operación no borra archivos ni otras partidas.",(worldOnly?global::Elanvr.OpenForBusiness.OFBLocalization.Text("este mundo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("la partida")),objects);
#if GAME
            if(WorkbenchServoRemoval.Count>0)removalMessage+="\n\n"+WorkbenchUseCatalog.Text(WorkbenchUseCatalog.RemoveServoWarning,WorkbenchServoRemoval.Count);
#endif
            if(!TwoButtonDialog.Show(removalMessage,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar retirada"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar")))return false;
            InProgress=true;int generation=Bootstrap.Generation;Bootstrap.Defer(delegate{Run(worldOnly,generation);});return true;
        }
        private static bool Ours(object obj)
        {return obj!=null&&obj.GetType().Assembly==typeof(ModRemoval).Assembly;}

        public static List<int> ForeignWorlds()
        {
            int current=(int)GameUtils.GetCurrentWorld();List<int> result=new List<int>();if(Registry.Data.PetPurchases!=null)foreach(PetPurchaseData p in Registry.Data.PetPurchases)if(p.World!=current&&!result.Contains(p.World))result.Add(p.World);foreach(BusinessData business in Registry.Data.Businesses)if(business.World!=current&&!result.Contains(business.World))result.Add(business.World);foreach(StockData stock in Registry.Data.Stock)if(!stock.Removed&&stock.World!=current&&!result.Contains(stock.World))result.Add(stock.World);if(Registry.Data.DisplayFood!=null)foreach(DisplayFoodHold hold in Registry.Data.DisplayFood)if(hold.World!=current&&!result.Contains(hold.World))result.Add(hold.World);
#if GAME
            WorkbenchServoRemoval.ForeignWorlds(result);RestaurantCoupons.ForeignWorlds(result);
#endif
            return result;
        }
        private static List<GameObject> OwnedObjects()
        {
            List<GameObject> result=new List<GameObject>();foreach(GameObject obj in Sims3.Gameplay.Queries.GetObjects<GameObject>())if(Ours(obj)&&!obj.HasBeenDestroyed&&!result.Contains(obj))result.Add(obj);
            foreach(Household household in Household.sHouseholdList){if(household.SharedFamilyInventory!=null)foreach(GameObject obj in household.SharedFamilyInventory.Inventory.FindAll<GameObject>(false))if(Ours(obj)&&!obj.HasBeenDestroyed&&!result.Contains(obj))result.Add(obj);foreach(SimDescription description in household.SimDescriptions){Sim sim=description.CreatedSim;if(sim!=null&&sim.Inventory!=null)foreach(GameObject obj in sim.Inventory.FindAll<GameObject>(false))if(Ours(obj)&&!obj.HasBeenDestroyed&&!result.Contains(obj))result.Add(obj);}}
            return result;
        }
        private static int ActionCount(bool cancel)
        {
            int count=0;foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim.InteractionQueue!=null){
                List<InteractionInstance> list=new List<InteractionInstance>(sim.InteractionQueue.InteractionList);if(sim.CurrentInteraction!=null&&!list.Contains(sim.CurrentInteraction))list.Add(sim.CurrentInteraction);
                foreach(InteractionInstance action in list)if(Ours(action)||Ours(action.InteractionDefinition)||BusinessInfluence.Owns(action)){count++;if(cancel)sim.InteractionQueue.CancelInteraction(action,false);}
            }return count;
        }
        private static string Status()
        {return "OFB_REMOVAL; version=0.21.0; world="+(int)GameUtils.GetCurrentWorld()+"; businesses="+Registry.Data.Businesses.Count+"; stock="+Registry.Data.Stock.Count+"; modObjects="+OwnedObjects().Count+"; queuedActions="+ActionCount(false)+"; clothingHouseholds="+(Registry.Data.ClothingCollections==null?0:Registry.Data.ClothingCollections.Count)+"; foreignWorlds="+string.Join(",",ForeignWorlds().ConvertAll<string>(delegate(int world){return world.ToString();}).ToArray());}
        private static void Run(bool worldOnly,int generation)
        {
            bool complete=false;bool wasReady=Bootstrap.Ready;
            try{
                BusinessPerkRuntime.PrepareRemoval();PetShop.PrepareRemoval();Bootstrap.RuntimeReport("REMOVAL_BEGIN; "+Status());SaleTool.Stop();BusinessBuildTools.Shutdown();
                // Quiesce every normal Test/Run gate before cancellation. The
                // world is still live: explicit recovery below may restore
                // outfits, but no new shopping/social scene can start.
                Bootstrap.Ready=false;
                ActionCount(true);long deadline=Simulator.TicksElapsed()+(long)(60*30/1.6);
                while(generation==Bootstrap.Generation&&!GameStates.IsGameShuttingDown&&ActionCount(false)>0&&Simulator.TicksElapsed()<deadline){ActionCount(true);Simulator.Sleep(0u);}
                if(generation!=Bootstrap.Generation||GameStates.IsGameShuttingDown)return;
                if(ActionCount(false)>0)throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hay una interacción del mod que todavía no ha terminado. No se borraron sus registros; repite el comando cuando el Sim termine de salir de la animación."));
#if GAME
                WorkbenchServoCommand.Stop();WorkbenchServoHud.Stop();WorkbenchServoRemoval.Retire();RestaurantCoupons.PrepareRemoval();
#endif
                ClothingTrial.RestoreForRemoval();ClothingFittingJourney.RecoverOrphans();foreach(FittingBooth booth in Sims3.Gameplay.Queries.GetObjects<FittingBooth>())booth.Recover();
                foreach(BusinessSession session in new List<BusinessSession>(Market.Sessions))if(session.Business.World==(int)GameUtils.GetCurrentWorld())foreach(VisitData visit in new List<VisitData>(session.Customers))foreach(BasketItem item in visit.BasketItems)if(!Market.RestoreForRemoval(item))throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo devolver una mercancía pendiente a su puesto o inventario del propietario."));
                foreach(CustomerBag bag in Sims3.Gameplay.Queries.GetObjects<CustomerBag>())if(bag.Items!=null)foreach(BasketItem item in bag.Items)if(!Market.RestoreForRemoval(item))throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo recuperar una bolsa abandonada."));
                if(Registry.Data.PendingReturns!=null)foreach(BasketItem item in new List<BasketItem>(Registry.Data.PendingReturns))if(!Market.RestoreForRemoval(item))throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Queda una devolución sin propietario o espacio disponible."));
                DisplayFood.ReleaseForRemoval();
#if GAME
                foreach(ShopDisplay display in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>())if(ClothingCommunity.Unowned(display.LotCurrent))ShopFixtures.DropTown(display);
#endif
                foreach(GameObject obj in OwnedObjects())PreserveContents(obj);
                foreach(BusinessData business in new List<BusinessData>(Registry.Data.Businesses))if(business.World==(int)GameUtils.GetCurrentWorld())Market.Unregister(business);
                Bootstrap.RuntimeReport("REMOVAL_OCCUPATIONS; released="+EmployeeOccupation.RemoveAll());
                Market.Stop();ClothingAccess.Restore();EmployeeMarkers.Stop();CustomerIndicators.Stop();BusinessHud.Stop();TalentBadges.Stop();
                SaleUse.RestoreAll();
                foreach(GameObject obj in Sims3.Gameplay.Queries.GetObjects<GameObject>())Strip(obj);
                foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())ReleasePostures(sim);
                foreach(GameObject obj in OwnedObjects()){
#if GAME
                    ShopDisplay bin=obj as ShopDisplay;if(bin!=null&&ClothingCommunity.Unowned(bin.LotCurrent))ShopFixtures.DropHidden(bin);
#endif
                    PreserveContents(obj);CustomerBag bag=obj as CustomerBag;if(bag!=null&&bag.Parent is Sim)CustomerBasket.ExitCarry(bag.Parent as Sim,bag);
                    if(obj.Parent!=null)obj.UnParent();Inventory inventory=Inventory.ParentInventory(obj);if(inventory!=null&&!inventory.TryToRemove(obj))throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo retirar un objeto del inventario: {0}",obj.GetType().Name));obj.Destroy();
                }
                if(OwnedObjects().Count!=0||ActionCount(false)!=0)throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Todavía quedan objetos o acciones del mod. No retires el paquete."));
                for(int index=Registry.Data.Stock.Count-1;index>=0;index--)if(Registry.Data.Stock[index].World==(int)GameUtils.GetCurrentWorld())Registry.Data.Stock.RemoveAt(index);
                PetShop.RemoveReferences();if(worldOnly){complete=true;Bootstrap.RuntimeReport("REMOVAL_WORLD_COMPLETE; "+Status());Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Este mundo quedó limpio de objetos y negocios del mod. Visita los demás mundos donde lo utilizaste y al terminar elige «Preparar la partida» para retirar también su configuración y colección."),false);return;}
                if(ForeignWorlds().Count!=0)throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quedan referencias en otros mundos."));
                BusinessCatalogCollection.RemoveEntries();Bootstrap.RetireForRemoval();Registry.Clear();complete=true;
                Bootstrap.RuntimeReport("REMOVAL_COMPLETE; customObjects=0; customActions=0; persistedRegistry=null; nativeOutfitsRetained=true");
                Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Retirada completada. Guarda ahora con «Guardar como» en una ranura nueva. Sal del juego normalmente y retira Elanvr_OpenForBusiness_TS3.package de Mods/Packages. Conserva la partida anterior como respaldo."),false);
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Mod removal",ex);if(!complete){Bootstrap.RuntimeReport("REMOVAL_INCOMPLETE; "+ex+"\n"+Status());Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("La retirada no ha terminado: {0} No quites el paquete todavía. «Revisar estado» muestra las referencias pendientes.",ex.Message),true);}}
            finally{InProgress=false;if(!Bootstrap.Retired&&generation==Bootstrap.Generation){Bootstrap.Ready=wasReady;if(Bootstrap.Ready){BusinessHud.Start();TalentBadges.Start();EmployeeMarkers.Start();ClothingAccess.RefreshAll();}}}
        }
        private static void ReleasePostures(Sim sim)
        {
            Sims3.Gameplay.ActorSystems.Posture previous=null,current=sim.Posture;int depth=0;
            while(current!=null&&depth++<64){Sims3.Gameplay.ActorSystems.Posture next=current.PreviousPosture;if(Ours(current)){if(previous==null){sim.PopPosture();current=sim.Posture;continue;}previous.PreviousPosture=next;current.PreviousPosture=null;}else previous=current;current=next;}
            if(depth>=64)throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo verificar la cadena de posturas del Sim."));
        }
        private static void PreserveContents(GameObject obj)
        {
            Household owner=Registry.Household(Registry.At(obj.LotCurrent))??Household.ActiveHousehold;
            List<GameObject> contents=obj.GetContainedObjectList<GameObject>(obj.GetContainmentSlots());if(obj.Inventory!=null&&!obj.Inventory.IsEmpty)foreach(GameObject child in obj.Inventory.FindAll<GameObject>(false))if(!contents.Contains(child))contents.Add(child);
            foreach(GameObject child in contents)if(!Ours(child)&&!(child is Sim)){if(owner==null||!owner.SharedFamilyInventory.Inventory.TryToMove(child))throw new InvalidOperationException(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Un objeto del mod contiene mercancías nativas que no se han podido conservar."));}
        }
        private static void Strip(GameObject obj)
        {
            if(obj==null||obj.HasBeenDestroyed)return;
            if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&Ours(pair.InteractionDefinition))obj.RemoveInteractionByType(pair.InteractionDefinition);
            if(obj.ItemComp!=null&&obj.ItemComp.InteractionsInventory!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.ItemComp.InteractionsInventory))if(pair!=null&&Ours(pair.InteractionDefinition))obj.ItemComp.InteractionsInventory.Remove(pair);
            Sim sim=obj as Sim;if(sim!=null&&sim.SoloInteractions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(sim.SoloInteractions))if(pair!=null&&Ours(pair.InteractionDefinition))sim.SoloInteractions.Remove(pair);
        }
        public static void Stop(){sRequested=null;InProgress=false;}
    }
}
