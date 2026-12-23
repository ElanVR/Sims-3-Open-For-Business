#if GAME
using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // The salon modal edits temporary outfits using the accepted clothing preview.
    // The service keeps its native world, animation driver and linked interactions.
    public static class SalonAppearance
    {
        private static readonly BodyTypes[] Parts = {
            BodyTypes.Hair, BodyTypes.Beard, BodyTypes.Eyebrows, BodyTypes.Glasses,
            BodyTypes.Lipstick, BodyTypes.EyeShadow, BodyTypes.EyeLiner,
            BodyTypes.Blush, BodyTypes.CostumeMakeup, BodyTypes.Mascara,
            BodyTypes.BodyHairUpperChest, BodyTypes.BodyHairStomach,
            BodyTypes.BodyHairLowerBack, BodyTypes.BodyHairUpperBack,
            BodyTypes.BodyHairFullBack, BodyTypes.BodyHairForearms,
            BodyTypes.BodyHairCalves, BodyTypes.BodyHairFeet
        };
        private static bool SamePreset(string first,string second)
        { return string.Equals(first??string.Empty,second??string.Empty,StringComparison.Ordinal); }
        public static bool IsAppearancePart(BodyTypes body)
        { return Array.IndexOf(Parts,body)>=0; }
        // The original autonomous success does not invoke Change Appearance.
        // Identity/lifecycle checks apply to it; editor restrictions do not.
        public static bool ServiceEligible(Sim customer)
        { return EligibilityFailure(customer,false)==null; }
        public static bool Eligible(Sim customer)
        { return EligibilityFailure(customer,true)==null; }
        internal static string EligibilityFailure(Sim customer,bool editing)
        {
            if(customer==null)return "missing_customer";
            if(customer.HasBeenDestroyed)return "destroyed_customer";
            SimDescription description=customer.SimDescription;
            if(description==null)return "missing_description";
            if(customer.Household==null)return "missing_household";
            if(!description.IsHuman)return "not_human";
            if(!description.ChildOrAbove)return "too_young";
            if(description.IsDead)return "dead_customer";
            if(description.IsEP11Bot)return "bot_customer";
            if(!editing)return null;
            if(description.IsUsingMaternityOutfits)return "maternity_outfit";
            SimOutfit outfit=customer.CurrentOutfit;
            if(outfit==null)return "missing_outfit";
            if(!outfit.IsValid)return "invalid_outfit";
            if(customer.OccultManager==null)return "missing_occult_manager";
            if(customer.OccultManager.DisallowClothesChange())return "clothes_change_disallowed";
            if(customer.BuffManager!=null && customer.BuffManager.HasTransformBuff())return "transformed_customer";
            return null;
        }
        private static bool Current(Sim sim,int generation)
        { return CurrentService(sim,generation) && Eligible(sim); }
        private static bool CurrentService(Sim sim,int generation)
        { return Bootstrap.Ready && generation==Bootstrap.Generation && !GameStates.IsGameShuttingDown && ServiceEligible(sim); }
        public static AppearanceChange Begin(Sim customer,bool choose,bool failed)
        { return Begin(customer,choose,failed,false); }
        private static AppearanceChange Begin(Sim customer,bool choose,bool failed,bool forceRandom)
        {
            AppearanceChange change=new AppearanceChange(customer,false);
            bool unchanged=!choose && !failed && !forceRandom;
            try
            {
                string rejection=!Bootstrap.Ready?"not_ready":GameStates.IsGameShuttingDown?"shutdown":EligibilityFailure(customer,!unchanged);
                if(rejection!=null){Bootstrap.Trace("SALON_APPEARANCE_REJECT; reason="+rejection+"; customer="+(customer==null||customer.SimDescription==null?"none":customer.SimDescription.SimDescriptionId.ToString())+"; choose="+choose+"; failed="+failed);return change;}
                // No colors, outfit cache or wardrobe snapshot is needed on
                // the original Makee1007 branch that keeps the existing look.
                if(unchanged){change.AcceptUnchanged();Bootstrap.Trace("SALON_APPEARANCE_UNCHANGED; reason=autonomous_success");return change;}
                change.Dispose();change=new AppearanceChange(customer,true);
                bool cancelled=false;
                using(Selection selection=choose?Select(customer,out cancelled):RandomLook(customer,failed))
                {
                    // The original Change Appearance primitive rejoins node17
                    // on both outputs. Closing its editor finishes the service
                    // with the old look; an unavailable or failed editor aborts.
                    if(selection==null && cancelled && Current(customer,change.Generation)){change.AcceptUnchanged();Bootstrap.Trace("SALON_APPEARANCE_UNCHANGED; reason=editor_cancelled");return change;}
                    if(selection==null || !Current(customer,change.Generation)){Bootstrap.Trace("SALON_APPEARANCE_REJECT; selection="+(selection!=null)+"; current="+Current(customer,change.Generation));return change;}
                    change.Prepare(selection);Bootstrap.Trace("SALON_APPEARANCE_PREPARED; accepted="+change.Accepted+"; changed="+change.Changed);
                }
                return change;
            }
            catch(ResetException){change.Dispose();throw;}
            catch(Exception ex){change.Dispose();Bootstrap.Trace("SALON_APPEARANCE_ERROR; "+ex);Bootstrap.Error("Salon appearance",ex);return new AppearanceChange(customer,false);}
        }
        public static bool Choose(Sim customer)
        { using(AppearanceChange change=Begin(customer,true,false)){if(!change.Accepted)return false;change.Commit();return true;} }
        public static bool ApplyRandom(Sim customer,bool failed)
        { using(AppearanceChange change=Begin(customer,false,failed,true)){if(!change.Accepted)return false;change.Commit();return true;} }
        private static string CacheName(string stage,SimDescription description)
        { return ClothingCollection.CacheName("Salon"+stage,description); }
        internal static SimOutfit Copy(SimOutfit source,SimDescription description,string stage)
        {
            using(SimBuilder builder=new SimBuilder())
            {
                builder.UseCompression=true;
                // This is an exact snapshot, so keep the selected hair presets.
                // The description identifies the cache owner, not the old colors.
                OutfitUtils.SetOutfit(builder,source,null,ulong.MaxValue,false);
                builder.MorphSpecial=source.MorphWeightD;
                SimOutfit copy=new SimOutfit(builder.CacheOutfit(CacheName(stage,description)));
                if(copy.IsValid)return copy;
                copy.Uncache();return null;
            }
        }
        private static Selection Select(Sim customer,out bool cancelled)
        {
            cancelled=false;
            if(Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress || MoveDialog.InProgress())return null;
            Bootstrap.Trace("SALON_EDITOR_OPEN; mode=ported-modal");
            Selection selected=SalonAppearanceDialog.Show(customer,out cancelled);
            Bootstrap.Trace("SALON_EDITOR_CLOSE; accepted="+(selected!=null)+"; cancelled="+cancelled);
            return selected;
        }
        private static Selection RandomLook(Sim customer,bool failed)
        {
            SimDescription description=customer.SimDescription;
            using(SimBuilder builder=new SimBuilder())
            {
                builder.UseCompression=true;
                OutfitUtils.SetOutfit(builder,customer.CurrentOutfit,description,ulong.MaxValue,false);
                bool changed=RandomPart(builder,description,BodyTypes.Hair);
                if(failed)changed=RandomPart(builder,description,BodyTypes.CostumeMakeup)||changed;
                if(!changed)return null;
                builder.MorphSpecial=customer.CurrentOutfit.MorphWeightD;
                SimOutfit result=new SimOutfit(builder.CacheOutfit(CacheName(failed?"Failure":"Random",description)));
                if(result.IsValid)return new Selection(result,new Colors(description));
                result.Uncache();return null;
            }
        }
        private static bool RandomPart(SimBuilder builder,SimDescription description,BodyTypes body)
        {
            List<CASPart> choices=new List<CASPart>();
            foreach(CASPart part in OutfitUtils.GetCachedParts(description.AgeGenderSpecies,body,0,uint.MaxValue))
            {
                if(!OutfitUtils.PartMatchesSim(builder,(uint)OutfitCategories.Everyday,part))continue;
                bool worn=false;foreach(CASPart current in builder.Parts)if(current.Key==part.Key)worn=true;
                if(!worn)choices.Add(part);
            }
            if(choices.Count==0)return false;
            CASPart selected=choices[RandomUtil.GetInt(choices.Count-1)];
            builder.RemoveParts(body);if(!builder.AddPart(selected))throw new InvalidOperationException("No se pudo aplicar el peinado del salon.");
            uint presets=CASUtils.PartDataNumPresets(selected.Key);
            string preset=presets==0?CASUtils.PartDataGetDefaultPreset(selected.Key):CASUtils.PartDataGetPreset(selected.Key,(uint)RandomUtil.GetInt((int)presets-1));
            if(!string.IsNullOrEmpty(preset))
            {
                if(!CASUtils.ApplyPresetToPart(builder,selected,preset))throw new InvalidOperationException("TS3 rechazo el preset del salon.");
                builder.SetPartPreset(selected.Key,null,preset);
            }
            OutfitUtils.AdjustPresetForHairColor(builder,selected,description);
            return true;
        }
        internal sealed class Selection:IDisposable
        {
            public SimOutfit Outfit;public Colors Hair;
            public Selection(SimOutfit outfit,Colors hair){Outfit=outfit;Hair=hair;}
            public void Dispose(){if(Outfit!=null){Outfit.Uncache();Outfit=null;}}
        }
        internal sealed class Colors
        {
            private readonly GeneticColor[] Hair,Facial;private readonly GeneticColor Brows,Body;
            private readonly bool BeardUsesHair,BrowsUseHair,BodyUsesHair,Propagate;
            public Colors(SimDescription description)
                        {
                Hair=Clone(description.HairColors);BeardUsesHair=description.BeardUsesHairColor;BrowsUseHair=description.EyebrowsUseHairColor;BodyUsesHair=description.BodyHairUsesHairColor;Propagate=description.PropagateHairStyle;
                // These native getters otherwise substitute scalp-hair colors
                // when their link flag is true. Read the stored colors without
                // yielding, and restore the three flags even if a getter fails.
                try{description.BeardUsesHairColor=false;description.EyebrowsUseHairColor=false;description.BodyHairUsesHairColor=false;Facial=Clone(description.FacialHairColors);Brows=new GeneticColor(description.EyebrowColor);Body=new GeneticColor(description.BodyHairColor);}
                finally{description.BeardUsesHairColor=BeardUsesHair;description.EyebrowsUseHairColor=BrowsUseHair;description.BodyHairUsesHairColor=BodyUsesHair;}
            }
            private static GeneticColor[] Clone(GeneticColor[] input){GeneticColor[] output=new GeneticColor[input.Length];for(int n=0;n<input.Length;n++)output[n]=new GeneticColor(input[n]);return output;}
            public void Apply(SimDescription description)
            {description.HairColors=Clone(Hair);description.FacialHairColors=Clone(Facial);description.EyebrowColor=new GeneticColor(Brows);description.BodyHairColor=new GeneticColor(Body);description.BeardUsesHairColor=BeardUsesHair;description.EyebrowsUseHairColor=BrowsUseHair;description.BodyHairUsesHairColor=BodyUsesHair;description.PropagateHairStyle=Propagate;}
        }
        private sealed class OutfitSlot
        {public OutfitCategories Category;public int Index;public SimOutfit Original,Replacement;public bool Removed,Installed;}
        private sealed class DefaultReference
        {public ClothingDefault Saved;public ResourceKey Original,Replacement;public bool Remapped;}
        private sealed class UniformReference
        {public StaffData Saved;public ResourceKey Original,Replacement;public bool Remapped;}
        public sealed class AppearanceChange:IDisposable
        {
            internal readonly int Generation;private readonly Sim Customer;private readonly SimDescription Description;
            private readonly List<OutfitSlot> Slots=new List<OutfitSlot>();private readonly Colors OriginalColors;
            private readonly List<DefaultReference> Defaults=new List<DefaultReference>();
            private readonly List<UniformReference> Uniforms=new List<UniformReference>();
            private readonly OutfitCategories OriginalCategory;private readonly int OriginalIndex,CareerIndex;
            private readonly float Aging;private readonly bool HasSnapshot;private bool Committed,Disposed,Applied;
            public bool Accepted{get;private set;}public bool Changed{get;private set;}
            internal AppearanceChange(Sim customer):this(customer,true){}
            internal AppearanceChange(Sim customer,bool capture)
            {
                Generation=Bootstrap.Generation;Customer=customer;Description=customer==null?null:customer.SimDescription;
                if(!capture || Description==null)return;HasSnapshot=true;
                OriginalColors=new Colors(Description);OriginalCategory=customer.CurrentOutfitCategory;OriginalIndex=customer.CurrentOutfitIndex;
                CareerIndex=Description.CareerOutfitIndex;Aging=Description.AgingYearsSinceLastAgeTransition;
            }
            private static bool SameAppearance(SimOutfit first,SimOutfit second)
            {
                foreach(CASPart part in first.Parts)if(IsAppearancePart(part.BodyType))
                {bool found=false;foreach(CASPart other in second.Parts)if(other.Key==part.Key && SamePreset(first.GetPartPreset(part.Key),second.GetPartPreset(other.Key)))found=true;if(!found)return false;}
                foreach(CASPart part in second.Parts)if(IsAppearancePart(part.BodyType)){bool found=false;foreach(CASPart other in first.Parts)if(other.Key==part.Key)found=true;if(!found)return false;}
                return true;
            }
            private static SimOutfit Merge(SimOutfit basis,Selection selection,SimDescription description)
            {
                using(SimBuilder builder=new SimBuilder())
                {
                    builder.UseCompression=true;OutfitUtils.SetOutfit(builder,basis,description,ulong.MaxValue,false);
                    builder.RemoveParts(Parts);
                    ulong mask=0;foreach(BodyTypes body in Parts)mask|=1UL<<(int)body;
                    OutfitUtils.SetOutfit(builder,selection.Outfit,null,mask,false);
                    builder.MorphSpecial=basis.MorphWeightD;builder.FurMap=basis.FurMap;
                    builder.HairBaseColor=selection.Outfit.HairBaseColor;builder.HairHaloLowColor=selection.Outfit.HairHaloLowColor;builder.HairHaloHighColor=selection.Outfit.HairHaloHighColor;
                    SimOutfit result=new SimOutfit(builder.CacheOutfit(CacheName("Applied",description)));
                    if(result.IsValid){Preserved(basis,result);return result;}
                    result.Uncache();throw new InvalidOperationException("TS3 no pudo crear la apariencia elegida.");
                }
            }
            private static void Preserved(SimOutfit basis,SimOutfit result)
            {
                foreach(CASPart part in basis.Parts)if(!IsAppearancePart(part.BodyType))
                {bool found=false;foreach(CASPart actual in result.Parts)if(actual.Key==part.Key && SamePreset(basis.GetPartPreset(part.Key),result.GetPartPreset(actual.Key)))found=true;if(!found){result.Uncache();throw new InvalidOperationException("El cambio de apariencia altero ropa o identidad del cliente.");}}
                foreach(CASPart part in result.Parts)if(!IsAppearancePart(part.BodyType))
                {bool found=false;foreach(CASPart original in basis.Parts)if(original.Key==part.Key)found=true;if(!found){result.Uncache();throw new InvalidOperationException("El cambio de apariencia anadio una parte ajena al servicio.");}}
                SimOutfit.BlendInfo[] originalBlends=basis.Blends,actualBlends=result.Blends;
                foreach(SimOutfit.BlendInfo blend in originalBlends)
                {float actualAmount=0;foreach(SimOutfit.BlendInfo actual in actualBlends)if(actual.key==blend.key)actualAmount=actual.amount;if(Math.Abs(actualAmount-blend.amount)>.000001f){result.Uncache();throw new InvalidOperationException("El cambio de apariencia altero un rasgo facial.");}}
                foreach(SimOutfit.BlendInfo blend in actualBlends)
                {float originalAmount=0;foreach(SimOutfit.BlendInfo original in originalBlends)if(original.key==blend.key)originalAmount=original.amount;if(Math.Abs(originalAmount-blend.amount)>.000001f){result.Uncache();throw new InvalidOperationException("El cambio de apariencia anadio un rasgo facial.");}}
                if(result.SkinToneKey!=basis.SkinToneKey || Math.Abs(result.SkinToneIndex-basis.SkinToneIndex)>.000001f
                    || Math.Abs(result.MorphWeightA-basis.MorphWeightA)>.000001f || Math.Abs(result.MorphWeightB-basis.MorphWeightB)>.000001f
                    || Math.Abs(result.MorphWeightC-basis.MorphWeightC)>.000001f || Math.Abs(result.MorphWeightD-basis.MorphWeightD)>.000001f)
                {result.Uncache();throw new InvalidOperationException("El cambio de apariencia altero la piel o el cuerpo del cliente.");}
            }
            private static ResourceKey UniformKey(StaffData employee)
            {return new ResourceKey(employee.UniformOutfitInstance,employee.UniformOutfitType,employee.UniformOutfitGroup);}
            private static void SetUniformKey(StaffData employee,ResourceKey key)
            {employee.UniformOutfitInstance=key.InstanceId;employee.UniformOutfitType=key.TypeId;employee.UniformOutfitGroup=key.GroupId;}
            private void CaptureReferences()
            {
                // For(description) creates a collection on demand. Only inspect
                // existing records here, including when acquired clothing is off.
                if(Registry.Data.ClothingCollections!=null && Description.Household!=null)
                    foreach(HouseholdClothing collection in Registry.Data.ClothingCollections)
                    {
                        if(collection==null || collection.HouseholdId!=Description.Household.HouseholdId || collection.Defaults==null)continue;
                        foreach(ClothingDefault saved in collection.Defaults)
                        {
                            if(saved==null || saved.SimId!=Description.SimDescriptionId || saved.Category<0 || saved.Category>6)continue;
                            OutfitCategories category=ClothingOutfits.NativeCategory((ClothingCategory)saved.Category);
                            foreach(OutfitSlot slot in Slots)if(slot.Category==category && slot.Original.Key==saved.Outfit)
                            {bool duplicate=false;foreach(DefaultReference present in Defaults)if(present.Saved==saved)duplicate=true;if(!duplicate)Defaults.Add(new DefaultReference{Saved=saved,Original=saved.Outfit,Replacement=slot.Replacement.Key});break;}
                        }
                    }
                if(Registry.Data.Businesses!=null)foreach(BusinessData business in Registry.Data.Businesses)
                {
                    if(business==null || business.Employees==null)continue;
                    foreach(StaffData employee in business.Employees)
                    {
                        if(employee==null || employee.SimId!=Description.SimDescriptionId || employee.UniformOutfitInstance==0)continue;
                        ResourceKey key=UniformKey(employee);
                        foreach(OutfitSlot slot in Slots)if(slot.Category==OutfitCategories.Special && slot.Original.Key==key)
                        {bool duplicate=false;foreach(UniformReference present in Uniforms)if(present.Saved==employee)duplicate=true;if(!duplicate)Uniforms.Add(new UniformReference{Saved=employee,Original=key,Replacement=slot.Replacement.Key});break;}
                    }
                }
            }
            private void RemapReferences()
            {
                foreach(DefaultReference saved in Defaults){if(saved.Saved.Outfit!=saved.Original)throw new InvalidOperationException("El atuendo planificado cambio durante el servicio.");saved.Saved.Outfit=saved.Replacement;saved.Remapped=true;}
                foreach(UniformReference saved in Uniforms){if(UniformKey(saved.Saved)!=saved.Original)throw new InvalidOperationException("El uniforme cambio durante el servicio.");SetUniformKey(saved.Saved,saved.Replacement);saved.Remapped=true;}
            }
            private void RestoreReferences()
            {
                foreach(DefaultReference saved in Defaults)if(saved.Remapped){if(saved.Saved.Outfit!=saved.Replacement)throw new InvalidOperationException("El atuendo planificado fue modificado antes de restaurar.");saved.Saved.Outfit=saved.Original;saved.Remapped=false;}
                foreach(UniformReference saved in Uniforms)if(saved.Remapped){if(UniformKey(saved.Saved)!=saved.Replacement)throw new InvalidOperationException("El uniforme fue modificado antes de restaurar.");SetUniformKey(saved.Saved,saved.Original);saved.Remapped=false;}
            }
            internal void AcceptUnchanged()
            {if(!Disposed && CurrentService(Customer,Generation))Accepted=true;}
            internal void Prepare(Selection selection)
            {
                if(Disposed || !Current(Customer,Generation))return;
                foreach(DictionaryEntry entry in Description.GetCurrentOutfits())
                {
                    ArrayList outfits=entry.Value as ArrayList;if(outfits==null)continue;
                    for(int index=0;index<outfits.Count;index++)
                    {
                        SimOutfit original=outfits[index] as SimOutfit;if(original==null || !original.IsValid)continue;
                        SimOutfit replacement=Merge(original,selection,Description);
                        Slots.Add(new OutfitSlot{Category=(OutfitCategories)entry.Key,Index=index,Original=original,Replacement=replacement});
                        Changed|=!SameAppearance(original,replacement);
                    }
                }
                if(Slots.Count==0 || !Current(Customer,Generation))return;
                foreach(OutfitSlot slot in Slots)if(Description.GetOutfit(slot.Category,slot.Index).Key!=slot.Original.Key)throw new InvalidOperationException("Los atuendos cambiaron mientras se preparaba el servicio.");
                if(Changed)
                {
                    CaptureReferences();
                    foreach(OutfitSlot slot in Slots)
                    {Applied=true;Description.RemoveOutfit(slot.Category,slot.Index,false);slot.Removed=true;Description.AddOutfit(slot.Replacement,slot.Category,slot.Index);slot.Installed=true;}
                    RemapReferences();selection.Hair.Apply(Description);Refresh(false);
                }
                Accepted=true;
            }
            private void Refresh(bool restoring)
            {
                Description.CareerOutfitIndex=CareerIndex;Description.AgingYearsSinceLastAgeTransition=Aging;
                SimOutfit outfit=Description.GetOutfit(OriginalCategory,OriginalIndex);
                if(outfit==null || !outfit.IsValid)throw new InvalidOperationException("No se encontro el atuendo del cliente al actualizar su apariencia.");
                Customer.SwitchToOutfitWithoutSpin(OriginalCategory,outfit,OriginalIndex);
                if(Customer.CurrentOutfit==null || Customer.CurrentOutfit.Key!=outfit.Key)throw new InvalidOperationException(restoring?"No se pudo restaurar la apariencia anterior.":"No se pudo mostrar la apariencia elegida.");
                HudModel hud=Sims3.UI.Responder.Instance.HudModel as HudModel;if(hud!=null)hud.NotifySimChanged(Customer.ObjectId);
            }
            public void Commit()
            {if(Disposed)throw new ObjectDisposedException("AppearanceChange");if(!Accepted)throw new InvalidOperationException("No hay una apariencia aceptada.");Committed=true;}
            private bool Referenced(ResourceKey key)
            {
                foreach(DictionaryEntry entry in Description.GetCurrentOutfits()){OutfitCategories category=(OutfitCategories)entry.Key;foreach(bool maternity in new bool[]{false,true}){ArrayList outfits=Description.GetOutfits(category,maternity);if(outfits!=null)foreach(SimOutfit outfit in outfits)if(outfit.Key==key)return true;}}
                // Another Sim may retain the same cached outfit through one of
                // these ledgers. Its references belong to that Sim, not this edit.
                if(Registry.Data.ClothingCollections!=null)foreach(HouseholdClothing collection in Registry.Data.ClothingCollections)if(collection!=null && collection.Defaults!=null)foreach(ClothingDefault saved in collection.Defaults)if(saved!=null && saved.Outfit==key)return true;
                if(Registry.Data.Businesses!=null)foreach(BusinessData business in Registry.Data.Businesses)if(business!=null && business.Employees!=null)foreach(StaffData employee in business.Employees)if(employee!=null && UniformKey(employee)==key)return true;
                return false;
            }
            public void Dispose()
            {
                if(Disposed)return;Disposed=true;
                if(!HasSnapshot)return;
                if(!Bootstrap.Ready || Generation!=Bootstrap.Generation || GameStates.IsGameShuttingDown || Customer==null || Customer.HasBeenDestroyed || Description==null)return;
                try
                {
                    if(!Committed && Applied)
                    {
                        for(int index=Slots.Count-1;index>=0;index--)
                        {OutfitSlot slot=Slots[index];if(!slot.Removed)continue;if(slot.Installed){SimOutfit current=Description.GetOutfit(slot.Category,slot.Index);if(current==null || current.Key!=slot.Replacement.Key)throw new InvalidOperationException("La apariencia del cliente fue modificada antes de restaurar.");Description.RemoveOutfit(slot.Category,slot.Index,false);}Description.AddOutfit(slot.Original,slot.Category,slot.Index);slot.Installed=false;slot.Removed=false;}
                        RestoreReferences();OriginalColors.Apply(Description);Refresh(true);
                    }
                }
                finally
                {
                    Description.CareerOutfitIndex=CareerIndex;Description.AgingYearsSinceLastAgeTransition=Aging;
                    Dictionary<ResourceKey,bool> released=new Dictionary<ResourceKey,bool>();
                    foreach(OutfitSlot slot in Slots)
                    {SimOutfit discard=Committed&&Changed?slot.Original:slot.Replacement;if(!released.ContainsKey(discard.Key)&&!Referenced(discard.Key)){discard.Uncache();released.Add(discard.Key,true);}}
                    Slots.Clear();Defaults.Clear();Uniforms.Clear();
                }
            }
        }
    }
}
#endif
