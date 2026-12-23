using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace.CAS;

namespace Elanvr.OpenForBusiness
{
    public static class ClothingShoppingFlow
    {
        public static bool ShouldTry(VisitData visit,StockData stock)
        {
            if(visit==null||visit.Sim==null||visit.Sim.IsSelectable||visit.ClothingTriedStock==stock||visit.Pending||visit.DiningParty!=null||ClothingRetail.Booth(visit.Sim)==null)return false;
            // Reuse the original converted autonomous idle choice instead of
            // an unconditional fitting-room visit or a guaranteed purchase.
            return CustomerRules.Choose(RandomUtil.GetInt(0,99))==ShoppingChoice.Idle;
        }
        public static bool QueueTry(VisitData visit,StockData stock)
        {
            if(visit==null||visit.Sim==null||stock==null||!stock.Available)return false;
            ClothingTryOn.Definition definition=new ClothingTryOn.Definition{ResumeVisit=visit,ResumeStock=stock};
            InteractionInstance action=definition.CreateInstance(stock.Display,visit.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),true,true);
            bool queued=visit.Sim.InteractionQueue.AddNext(action);if(queued)visit.ClothingTriedStock=stock;return queued;
        }
        public static bool SelectSuggested(VisitData visit,StockData stock,ClothingParcel parcel)
        {
            Sim chooser=Sim.ActiveActor;ClothingCategory category=(ClothingCategory)visit.SuggestedClothingCategory;visit.HasClothingSuggestion=false;
            ClothingOutfitLine line=null;
            if(chooser!=null&&chooser.IsSelectable)line=ClothingCollection.Enabled?ClothingCollectionDialog.ChooseSuggested(chooser,visit.Sim.SimDescription,category):ClothingActions.Select(chooser,visit.Sim.SimDescription,category,false);
            else line=ClothingCommunity.RandomSelection(visit.Sim,category);
            if(line==null)return false;
            ClothingRack rack=stock.Display as ClothingRack;int price=CustomerBehaviour.OfferedPrice(visit,stock);
            if(rack==null||line.Units<1||line.Units>rack.Quantity||(long)price*line.Units>CustomerBehaviour.Budget(visit)){ClothingOutfits.Release(line);return false;}
            line.Wear=!visit.Sim.IsSelectable&&category==ClothingCategory.Everyday&&!line.CollectionOnly;parcel.Outfits.Add(line);parcel.Quantity=line.Units;parcel.Fake=false;return true;
        }
    }
}
