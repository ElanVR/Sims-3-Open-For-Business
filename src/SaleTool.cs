using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // For-sale picking is installed only in the owned native Build/Buy session.
    public static class SaleTool
    {
        private static SceneMgrWindow sScene;
        private static Window sMain;
        private static Sim sActor;
        private static BusinessData sBusiness;
        private static uint sTrigger;
        private static ObjectGuid sHover=ObjectGuid.InvalidObjectGuid;
        private static readonly List<ObjectGuid> sTinted=new List<ObjectGuid>();
        private static DateTime sNextTint;private static bool sConsumedDown;
        private sealed class Preview {public StockData Stock;public GameObject Object,Sign;public Vector3 Position,Forward;public List<uint> EnabledFootprints=new List<uint>();}
        private static readonly List<Preview> sPreviews=new List<Preview>();
        public static bool Active{get{return BusinessBuildTools.Tagging;}}
        public static void Start(Sim actor,BusinessData business){BusinessBuildTools.ToggleTag(actor,business);}
        public static void Attach(Sim actor,BusinessData business)
        {
            if(sScene!=null)return;SceneMgrWindow scene=UIManager.GetSceneWindow();if(scene==null||!BusinessContext.Editing||!BusinessContext.Valid(actor,business))return;
            sScene=scene;sActor=actor;sBusiness=business;sMain=UIManager.GetMainWindow();
            try{sScene.UserToolMouseDown+=Down;sScene.UserToolMouseUp+=Pick;sScene.UserToolMouseMove+=Move;sMain.TriggerDown+=Trigger;sTrigger=sMain.AddTriggerHook("OKCancelDialog",TriggerActivationMode.kPermanent,19);sScene.StartForwardingEventsToUserTools();sNextTint=DateTime.MinValue;}
            catch{Detach();throw;}
        }
        private static bool Down(WindowBase sender,ref ScenePickArgs e){sConsumedDown=World.HandToolGetObjectHeld()==ObjectGuid.InvalidObjectGuid;return sConsumedDown;}
        private static bool Pick(WindowBase sender,ref ScenePickArgs e)
        {
            if(!sConsumedDown)return false;sConsumedDown=false;ulong id=e.mObjectId;Sim actor=sActor;BusinessData business=sBusiness;int generation=Bootstrap.Generation;
            BusinessBuildTools.Defer(delegate{if(!Active||generation!=Bootstrap.Generation||actor!=Sim.ActiveActor||!BusinessContext.Valid(actor,business))return;GameObject obj=GameObject.GetObject(new ObjectGuid(id));if(obj==null||obj.LotCurrent!=Registry.Lot(business))return;StockData stock=Registry.StockFor(obj);foreach(Preview preview in sPreviews)if(preview.Object==obj)stock=preview.Stock;if(stock!=null){if(obj.UseCount==0)Market.RemoveStock(stock);}else if(!ToggleContents(business,obj)&&Market.Mark(business,obj)==null)Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se puede poner este objeto a la venta: debe estar libre y no contener otros objetos."),true);});return true;
        }
        private static bool ToggleContents(BusinessData business,GameObject surface)
        {
            List<GameObject> goods=new List<GameObject>();foreach(GameObject child in surface.GetContainedObjectList<GameObject>(surface.GetContainmentSlots()))if(child!=surface&&child.LotCurrent==Registry.Lot(business)&&child.UseCount==0&&(Registry.StockFor(child)!=null||Market.CanMark(child)))goods.Add(child);
            if(goods.Count==0)return false;bool all=true;foreach(GameObject child in goods)if(Registry.StockFor(child)==null)all=false;
            foreach(GameObject child in goods){StockData stock=Registry.StockFor(child);if(all){if(stock!=null)Market.RemoveStock(stock);}else{if(stock==null)stock=Market.Mark(business,child);if(stock!=null){stock.PricePercent=business.PricePercent;stock.CustomPrice=0;}}}return true;
        }
        private static bool Move(WindowBase sender,ref ScenePickArgs e)
        {
            if(World.HandToolGetObjectHeld()!=ObjectGuid.InvalidObjectGuid)return false;
            ObjectGuid id=new ObjectGuid(e.mObjectId);if(id==sHover)return true;ClearHover();GameObject obj=GameObject.GetObject(id);
            if(obj!=null&&obj.LotCurrent==Registry.Lot(sBusiness)&&Market.CanMark(obj)&&obj.UseCount==0){sHover=id;World.SetObjectHighlight(id,true);}return true;
        }
        private static void ClearHover(){if(sHover!=ObjectGuid.InvalidObjectGuid){GameObject obj=GameObject.GetObject(sHover);if(obj!=null&&!obj.HasBeenDestroyed)World.SetObjectHighlight(sHover,false);sHover=ObjectGuid.InvalidObjectGuid;}}
        private static void Trigger(WindowBase sender,UITriggerEventArgs e){if(e.TriggerCode==69926913){e.Handled=true;Stop();}}
        public static void UpdateOverlay(BusinessData business){sBusiness=business;if(DateTime.UtcNow>=sNextTint)RefreshTint();}
        private static void RefreshTint(){sNextTint=DateTime.UtcNow.AddMilliseconds(500);RefreshPreviews();foreach(GameObject obj in Registry.Lot(sBusiness).GetObjects<GameObject>()){if(obj is Sim||obj.HasBeenDestroyed||!obj.InWorld||(obj.Product==null&&Registry.StockFor(obj)==null))continue;StockData stock=Registry.StockFor(obj);bool ghost=false,hidden=false;foreach(Preview preview in sPreviews){if(preview.Object==obj){stock=preview.Stock;ghost=true;}if(preview.Sign==obj)hidden=true;}if(!sTinted.Contains(obj.ObjectId))sTinted.Add(obj.ObjectId);bool sale=stock!=null;
#if GAME
            if(!sale)sale=ShopStorage.OnSale(obj);
#endif
            World.ObjectSetColorTint(obj.ObjectId,sale?1f:0.35f,sale?1f:0.35f,sale?0.15f:0.35f,0f);World.ObjectSetOpacity(obj.ObjectId,hidden?0f:ghost||stock!=null&&stock.SoldOut?0.4f:1f,0f);}}
        private static void RefreshPreviews(){foreach(Preview preview in new List<Preview>(sPreviews))if(preview.Stock.Removed||!preview.Stock.SoldOut||preview.Object.HasBeenDestroyed){RemovePreview(preview);sPreviews.Remove(preview);}foreach(StockData stock in Registry.StockAt(sBusiness)){if(!stock.SoldOut||stock.Template==null||stock.Template.HasBeenDestroyed||stock.Sign==null||stock.Sign.HasBeenDestroyed)continue;bool exists=false;foreach(Preview preview in sPreviews)if(preview.Stock==stock)exists=true;if(exists)continue;Preview added=new Preview{Stock=stock,Object=stock.Template,Sign=stock.Sign,Position=stock.Template.Position,Forward=stock.Template.ForwardVector};sPreviews.Add(added);stock.TemplatePreviewActive=true;stock.TemplatePreviewPosition=added.Position;stock.TemplatePreviewForward=added.Forward;stock.TemplatePreviewFootprints=added.EnabledFootprints;foreach(uint footprint in added.Object.GetFootprintNameHashes())if(added.Object.IsFootprintEnabled(footprint)){added.EnabledFootprints.Add(footprint);added.Object.DisableFootprint(footprint);}added.Object.SetPosition(stock.Sign.Position);added.Object.SetForward(stock.Forward);added.Object.AddToWorld();}}
        private static void RemovePreview(Preview preview){if(preview.Object!=null&&!preview.Object.HasBeenDestroyed){if(preview.Object.InWorld){World.ObjectSetColorTint(preview.Object.ObjectId,1,1,1,0);World.ObjectSetOpacity(preview.Object.ObjectId,1,0);}preview.Object.RemoveFromWorld();preview.Object.SetPosition(preview.Position);preview.Object.SetForward(preview.Forward);foreach(uint footprint in preview.EnabledFootprints)preview.Object.EnableFootprint(footprint);}if(preview.Sign!=null&&!preview.Sign.HasBeenDestroyed)World.ObjectSetOpacity(preview.Sign.ObjectId,1,0);preview.Stock.TemplatePreviewActive=false;}
        private static void ClearTint(){foreach(ObjectGuid id in sTinted){GameObject obj=GameObject.GetObject(id);if(obj==null||obj.HasBeenDestroyed||!obj.InWorld)continue;World.ObjectSetColorTint(id,1f,1f,1f,0f);World.ObjectSetOpacity(id,1f,0f);}sTinted.Clear();}
        public static void Detach()
        {
            SceneMgrWindow scene=sScene;if(scene==null)return;sScene=null;
            try{scene.UserToolMouseDown-=Down;scene.UserToolMouseUp-=Pick;scene.UserToolMouseMove-=Move;if(sMain!=null&&!sMain.Disposed){sMain.TriggerDown-=Trigger;if(sTrigger!=0)sMain.RemoveTriggerHook(sTrigger);}if(GameStates.IsLiveState&&scene.ForwardingEventsToUserTools)scene.StartForwardingEventsToGame();ClearHover();}
            finally{sMain=null;sActor=null;sTrigger=0;sConsumedDown=false;}
        }
        public static void ClearOverlay(){ClearHover();ClearTint();foreach(Preview preview in sPreviews)try{RemovePreview(preview);}catch(Exception ex){Bootstrap.Error("SaleTool.PreviewCleanup",ex);}sPreviews.Clear();sBusiness=null;}
        public static void Stop(){if(Active)BusinessBuildTools.Stop(true);else{Detach();ClearOverlay();}}
    }
}
