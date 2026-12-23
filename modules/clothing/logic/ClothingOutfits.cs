#if GAME
using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    [Persistable]
    public sealed class ClothingOutfitLine
    {
        public SimOutfit Outfit;
        public OutfitCategories Category;
        public ulong RecipientId;
        public bool Delivered, Wear;
        public bool CollectionOnly;
        public int Units=1;
        public int CollectionCategory=-1;
        public List<ClothingGarment> Garments=new List<ClothingGarment>();
        public List<ulong> CollectionAdditions=new List<ulong>();
    }

    // Like ClothingPedestal.PlanOutfit, CAS edits a separate temporary Sim
    // description. The shopper and recipient remain untouched until checkout.
    public static class ClothingOutfits
    {

        private static readonly OutfitCategories[] sCategories = {
            OutfitCategories.Everyday, OutfitCategories.Formalwear,
            OutfitCategories.Sleepwear, OutfitCategories.Swimwear,
            OutfitCategories.Athletic, OutfitCategories.Outerwear };
        public static OutfitCategories NativeCategory(ClothingCategory category)
        {
            switch(category)
            {
                case ClothingCategory.Everyday:return OutfitCategories.Everyday;
                case ClothingCategory.Formal:return OutfitCategories.Formalwear;
                case ClothingCategory.Sleep:
                case ClothingCategory.Underwear:return OutfitCategories.Sleepwear;
                case ClothingCategory.Swim:return OutfitCategories.Swimwear;
                case ClothingCategory.Athletic:return OutfitCategories.Athletic;
                case ClothingCategory.Outerwear:return OutfitCategories.Outerwear;
                default:throw new ArgumentOutOfRangeException("category");
            }
        }
        public static bool EligibleRecipient(SimDescription recipient)
        { return recipient!=null && !recipient.IsDead && recipient.IsHuman && recipient.ToddlerOrAbove && !recipient.IsEP11Bot; }
        public static SimDescription ChooseRecipient(Sim actor)
        { return ChooseRecipient(actor,true); }
        public static SimDescription ChooseRecipient(Sim actor,bool householdOnly)
        {
            if(actor==null || !actor.IsSelectable || actor.Household==null || !Bootstrap.Ready)return null;
            List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
            List<ulong> added=new List<ulong>();
            foreach(SimDescription recipient in actor.Household.SimDescriptions)
                AddRecipient(rows,added,recipient,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Unidad doméstica"));
            if(!householdOnly && actor.LotCurrent!=null)
                foreach(Sim sim in actor.LotCurrent.GetObjects<Sim>())
                    if(sim!=null)AddRecipient(rows,added,sim.SimDescription,global::Elanvr.OpenForBusiness.OFBLocalization.Text("En este solar"));
            return BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa para..."),rows)as SimDescription;
        }
        private static void AddRecipient(List<ObjectPicker.RowInfo> rows,List<ulong> added,SimDescription recipient,string label)
        {
            if(!EligibleRecipient(recipient) || added.Contains(recipient.SimDescriptionId))return;
            added.Add(recipient.SimDescriptionId);rows.Add(BusinessUI.Person(recipient,recipient,label));
        }
        private static string CacheName(string stage,SimDescription recipient)
        { return ClothingCollection.CacheName(stage,recipient); }
        private static SimOutfit CopyOutfit(SimOutfit source,SimDescription recipient,string stage)
        {
            if(source==null || !source.IsValid)return null;
            using(SimBuilder builder=new SimBuilder())
            {
                builder.UseCompression=true;
                OutfitUtils.SetOutfit(builder,source,recipient,ulong.MaxValue,false);
                return new SimOutfit(builder.CacheOutfit(CacheName(stage,recipient)));
            }
        }
        public static ulong ClothingComponents
        {
            get
            {
                ulong mask=0;
                foreach(BodyTypes body in Enum.GetValues(typeof(BodyTypes)))
                    if(BodyTypeCategoryUtils.IsTypeClothing(body) || BodyTypeCategoryUtils.IsTypeAccessory(body) || body==BodyTypes.Shoes)
                        mask|=(ulong)(1L<<(int)body);
                return mask;
            }
        }
        // Public for previews and checkout validation. This creates a new
        // cache owned by the caller, never changes the recipient description.
        public static SimOutfit MergeClothing(SimDescription recipient,OutfitCategories category,SimOutfit clothes)
        {
            if(!EligibleRecipient(recipient) || clothes==null || !clothes.IsValid)return null;
            CASAgeGenderFlags identity=CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask|CASAgeGenderFlags.SpeciesMask;
            if((clothes.AgeGenderSpecies&identity)!=(recipient.AgeGenderSpecies&identity))return null;
            SimOutfit baseline=recipient.GetOutfit(category,0) ?? recipient.GetOutfit(OutfitCategories.Everyday,0);
            if(baseline==null || !baseline.IsValid)return null;
            using(SimBuilder builder=new SimBuilder())
            {
                builder.UseCompression=true;
                OutfitUtils.SetOutfit(builder,baseline,recipient,ulong.MaxValue,false);
                OutfitUtils.SetOutfit(builder,clothes,null,ClothingComponents,false);
                // Native SetOutfit copies these ancillary values regardless of its mask.
                // Keep the recipient hair/fur and fourth body morph exactly.
                builder.NumCurls=baseline.NumCurls;builder.CurlPixelRadius=baseline.CurlPixelRadius;builder.FurMap=baseline.FurMap;
                builder.MorphSpecial=baseline.MorphWeightD;
                SimOutfit result=new SimOutfit(builder.CacheOutfit(CacheName("Purchase",recipient)));
                if(result.IsValid && (result.AgeGenderSpecies&identity)==(recipient.AgeGenderSpecies&identity))return result;
                result.Uncache();return null;
            }
        }
        public static ClothingOutfitLine Select(Sim actor,SimDescription recipient,ClothingCategory category)
        {
            if(ClothingCollection.Enabled)return ClothingCollectionDialog.Choose(actor,recipient,category,true);
            ClothingDiagnostics.Record("selector","begin; category="+category,actor,null);
            if(actor==null || !actor.IsSelectable || actor.HasBeenDestroyed || !actor.SimDescription.ChildOrAbove || !EligibleRecipient(recipient) || !Bootstrap.Ready)return null;
            if(Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress || MoveDialog.InProgress())return null;
            if(category==ClothingCategory.Outerwear && !GameUtils.IsInstalled(ProductVersion.EP8))return null;
            int generation=Bootstrap.Generation;
            using(SelectorLease lease=new SelectorLease(generation))
            {
                if(!lease.Acquire(actor) || !Bootstrap.Ready || generation!=Bootstrap.Generation || actor.HasBeenDestroyed){ClothingDiagnostics.Record("selector","semaphore or actor unavailable",actor,null);return null;}
                OutfitCategories nativeCategory=NativeCategory(category);
                SimOutfit original=recipient.GetOutfit(OutfitCategories.Everyday,0);
                SimOutfit everyday=CopyOutfit(original,recipient,"PreviewBase");
                if(everyday==null || !everyday.IsValid)return null;
                SimDescription preview=new SimDescription(everyday);lease.Preview=preview;
                preview.FirstName=recipient.FirstNameUnlocalized;preview.LastName=recipient.LastNameUnlocalized;
                preview.AgingEnabled=false;
                preview.AddOutfit(everyday,OutfitCategories.Everyday,0);
                foreach(OutfitCategories current in sCategories)
                {
                    if(current==OutfitCategories.Everyday || (current==OutfitCategories.Outerwear && !GameUtils.IsInstalled(ProductVersion.EP8)))continue;
                    SimOutfit basis=recipient.GetOutfit(current,0) ?? original;
                    SimOutfit copy=CopyOutfit(basis,recipient,"Preview"+current);
                    if(copy!=null && copy.IsValid)preview.AddOutfit(copy,current,0);
                }
                Household.CreateTouristHousehold();
                Household.TouristHousehold.AddTemporary(preview);lease.AddedTemporary=true;
                CASChangeReporter.Instance.ClearChanges();
                ClothingDiagnostics.Record("selector","enter CAS",actor,null);
                GameStates.TransitionToCASDresserMode();
                CASLogic cas=CASLogic.GetSingleton();
                if(cas==null)return null;
                lease.Cas=cas;lease.PreviousMannequin=cas.IsEditingMannequin;
                cas.IsEditingMannequin=true;
                cas.LoadSim(preview,nativeCategory,0);
                while(Bootstrap.Ready && generation==Bootstrap.Generation && !GameStates.IsGameShuttingDown && GameStates.NextInWorldStateId!=InWorldState.SubState.LiveMode)
                    Simulator.Sleep(0u);
                ClothingDiagnostics.Record("selector","CAS returned; cancelled="+CASChangeReporter.Instance.CasCancelled+"; generation="+generation+"/"+Bootstrap.Generation,actor,null);
                if(!Bootstrap.Ready || generation!=Bootstrap.Generation || GameStates.IsGameShuttingDown || CASChangeReporter.Instance.CasCancelled || actor.HasBeenDestroyed || !EligibleRecipient(recipient))return null;
                SimOutfit selected=preview.GetOutfit(nativeCategory,0);
                SimOutfit purchased=MergeClothing(recipient,nativeCategory,selected);
                ClothingDiagnostics.Record("selector","merge returned; selectedValid="+(selected!=null&&selected.IsValid)+"; purchaseValid="+(purchased!=null&&purchased.IsValid),actor,null);
                return purchased==null ? null : new ClothingOutfitLine { RecipientId=recipient.SimDescriptionId,Category=nativeCategory,Outfit=purchased };
            }
        }
        public static void Release(ClothingOutfitLine line)
        {
            if(line==null || line.Delivered || line.Outfit==null)return;
            SimOutfit outfit=line.Outfit;line.Outfit=null;outfit.Uncache();
        }
        private sealed class SelectorLease:IDisposable
        {
            private readonly int mGeneration;
            private bool mSemaphore,mDisposed;
            public SimDescription Preview;
            public bool AddedTemporary,PreviousMannequin;
            public CASLogic Cas;
            public SelectorLease(int generation){mGeneration=generation;}
            public bool Acquire(Sim actor)
            {mSemaphore=GameStates.WaitForInteractionStateChangeSemaphore(actor,ExitReason.Default);return mSemaphore;}
            // The native semaphore release and cleanup calls do not yield.
            public void Dispose()
            {
                if(mDisposed)return;mDisposed=true;
                try
                {
                    if(mGeneration==Bootstrap.Generation && !GameStates.IsGameShuttingDown)
                    {
                        if(Cas!=null)Cas.IsEditingMannequin=PreviousMannequin;
                        CASChangeReporter.Instance.ClearChanges();
                        if(Preview!=null)
                        {
                            if(AddedTemporary && Household.TouristHousehold!=null)Household.TouristHousehold.RemoveTemporary(Preview);
                            Preview.ClearOutfits(false);
                            Preview.Dispose(false);
                        }
                    }
                }
                catch(ResetException){throw;}
                catch(Exception e){Bootstrap.Error("Clothing selector cleanup",e);}
                finally
                {
                    Preview=null;Cas=null;
                    if(mSemaphore){mSemaphore=false;GameStates.ReleaseInteractionStateChangeSemaphore();}
                }
            }
        }
    }
}
#endif
