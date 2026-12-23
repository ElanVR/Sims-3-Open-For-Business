using System;using System.Text;using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;using Sims3.SimIFace.CAS;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class ClothingDiagnostics
 {
  // This short in-memory view is only a convenience. Every event is written
  // immediately by the unified sink and is never limited by this history.
  private static readonly List<string> History=new List<string>();
  public static void Begin(string action,Sim actor,GameObject target){Record(action,"begin episode",actor,target);}
  public static void Record(string action,string stage,Sim actor,GameObject target)
  {
   if(!OFBDebug.Enabled)return;
   try{
    ulong id=actor==null||actor.SimDescription==null?0:actor.SimDescription.SimDescriptionId;
    string line="CLOTHING_STAGE; action="+action+"; stage="+stage+"; actor="+id+"; target="+(target==null?ObjectGuid.InvalidObjectGuid:target.ObjectId)+"; exit="+(actor==null?"none":actor.ExitReason.ToString());
    History.Add(line);if(History.Count>48)History.RemoveAt(0);Bootstrap.Trace(line);
   }catch(Exception ex){try{Bootstrap.Trace("CLOTHING_OBSERVER_ERROR; action="+action+"; exception="+ex);}catch{}}
  }
  public static string Recent{get{return OFBDebug.Enabled?"CLOTHING_RECENT\n"+string.Join("\n",History.ToArray()):"";}}
  public static void Reset(){History.Clear();}
  public static string Snapshot(Lot lot)
  {
   if(!OFBDebug.Enabled)return "";
   StringBuilder text=new StringBuilder("CLOTHING_SNAPSHOT; passive=true\n");
   text.AppendLine("CLOTHING_IMPORT_PERFORMANCE; outfits="+ClothingCollection.ImportedOutfits+"; parts="+ClothingCollection.ImportedParts+"; lastMilliseconds="+ClothingCollection.LastImportMilliseconds+"; startupWorldImport=false; migrationNativeBuilders=0");
   text.AppendLine("CLOTHING_SYSTEM; choice="+Registry.Data.ClothingSystemChoice+"; acquired="+ClothingCollection.Enabled+"; cacheSerial="+Registry.Data.ClothingOutfitSerial+"; households="+(Registry.Data.ClothingCollections==null?0:Registry.Data.ClothingCollections.Count));
   if(Registry.Data.ClothingCollections!=null)foreach(HouseholdClothing collection in Registry.Data.ClothingCollections)text.AppendLine("WARDROBE; household="+collection.HouseholdId+"; garments="+collection.Garments.Count+"; seededSimAges="+collection.SeededSims.Count+"; defaults="+collection.Defaults.Count);

   if(lot!=null){foreach(ClothingRack rack in lot.GetObjects<ClothingRack>()){StockData stock=Registry.StockFor(rack);text.AppendLine("RACK; id="+rack.ObjectId+"; type="+rack.GetType().Name+"; stock="+rack.Quantity+"; maximum="+rack.Maximum+"; forSale="+(stock!=null&&!stock.Removed)+"; soldOut="+(stock!=null&&stock.SoldOut)+"; price="+(stock==null?0:stock.Price)+"; useCount="+rack.UseCount);}
    foreach(FittingBooth booth in lot.GetObjects<FittingBooth>()){text.AppendLine("BOOTH; id="+booth.ObjectId+"; type="+booth.GetType().Name+"; busy="+booth.Busy+"; occupant="+(booth.Occupant==null?0:booth.Occupant.SimDescription.SimDescriptionId)+"; hidden="+booth.HiddenActors.Count+"; preview="+booth.PreviewActor);}
    foreach(BusinessSession session in Market.Sessions)if(session.Lot==lot)foreach(VisitData visit in session.Customers){text.AppendLine("TICKET_MEMBER; sim="+visit.SimId+"; accepted="+visit.AdmissionAccepted+"; machine="+visit.AdmissionTicket+"; rate="+visit.AdmissionRate+"; currentRate="+visit.Business.AdmissionHourly+"; base="+visit.Business.AdmissionBaseRate+"; enabled="+visit.Business.AdmissionEnabled+"; paidUntil="+visit.AdmissionPaidUntil+"; pending="+visit.AdmissionPending+"; deciding="+visit.AdmissionDeciding+"; leaving="+visit.AdmissionLeaving);foreach(BasketItem item in visit.BasketItems){ClothingParcel parcel=item.Object as ClothingParcel;if(parcel!=null)text.AppendLine("CLOTHING_TOKEN; buyer="+visit.SimId+"; phase="+visit.Phase+"; quantity="+parcel.Quantity+"; fake="+parcel.Fake+"; paid="+parcel.Paid+"; choices="+(parcel.Outfits==null?0:parcel.Outfits.Count)+"; price="+item.Price+"; receipt="+visit.Completed);}}
   }
   if(lot!=null){ShopFixtures.Diagnose(lot,text);SalonService.Diagnose(lot,text);AssetState(lot,text);}
   return text.ToString();
  }
  // Read native design values after a user selects a style; never applies
  // materials, opens a designer or rebuilds native texture caches.
  private static void AssetState(Lot lot,StringBuilder text)
  {
   foreach(GameObject obj in lot.GetObjects<GameObject>())
   {
    if(obj==null||obj.HasBeenDestroyed||obj.Product==null)continue;
    string name=obj.Product.ObjectInstanceName;
    if(name==null||!name.StartsWith("ElanvrOFB",StringComparison.Ordinal))continue;
    try
    {
     string design=ObjectDesigner.GetObjectDesignPreset(obj.ObjectId);
     text.AppendLine("ASSET_NATIVE_DESIGN; object="+obj.ObjectId+"; product="+obj.Product.ProductResourceKey.InstanceId.ToString("X16")+"; name="+name+"; presets="+obj.Product.NumPresets+"; dimensions="+obj.Dimensions+"; xml="+(design==null?"null":design));
     foreach(uint footprint in obj.GetFootprintNameHashes())text.AppendLine("ASSET_NATIVE_FOOTPRINT; object="+obj.ObjectId+"; name="+footprint.ToString("X8")+"; enabled="+obj.IsFootprintEnabled(footprint));
    }
    catch(ResetException){throw;}
    catch(Exception e){text.AppendLine("ASSET_NATIVE_DESIGN_ERROR; product="+name+"; exception="+e.GetType().Name+"; message="+e.Message);}
   }
  }
  public static void Shutdown(){History.Clear();}
 }
}
