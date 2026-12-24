using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // 0.39.6: the native CAS lays a part's designs out in one row (CASClothingRow: the part, then its presets). Pages
    // of tiles, row by row; consecutive designs of a part stay together. A page lists catalog indices, -1 = empty.
    // 0.39.6: the clothing and uniform windows reach the Create a Style window (SalonAppearanceDialog.DesignColorDialog)
    // by name, so the clothing sources keep compiling on their own (managed test hosts): without it the Design button
    // just stays hidden.
    public static class GarmentDesign
    {
        private static System.Reflection.MethodInfo sEditable,sOpen;private static bool sLooked;
        private static void Look(){if(sLooked)return;sLooked=true;Type t=typeof(GarmentDesign).Assembly.GetType("Elanvr.OpenForBusiness.SalonAppearanceDialog+DesignColorDialog");if(t==null)return;const System.Reflection.BindingFlags any=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;sEditable=t.GetMethod("Editable",any);sOpen=t.GetMethod("Open",any);}
        public static bool Editable(string preset){Look();if(sEditable==null||string.IsNullOrEmpty(preset))return false;return (bool)sEditable.Invoke(null,new object[]{preset});}
        public static bool Open(string preset,float x,float y,Action<string> live,Action<string> done){Look();if(sOpen==null)return false;sOpen.Invoke(null,new object[]{preset,x,y,live,done});return true;}
    }
    public static class GarmentGrid
    {
        // 0.40.7 (user 24/12/2026): designs fill every slot. Until 0.40.6 a garment with several designs started a new row
        // (as CASClothingRow), which left holes in the mosaic at the end of nearly every row.
        public static List<int[]> Pages(IList<ClothingGarment> rows,int columns,int lines)
        {
            List<int[]> pages=new List<int[]>();int size=columns*lines;int[] page=null;
            for(int i=0;i<rows.Count;i++){if(i%size==0){page=Empty(size);pages.Add(page);}page[i%size]=i;}
            if(pages.Count==0)pages.Add(Empty(size));return pages;
        }
        private static int[] Empty(int size){int[] page=new int[size];for(int k=0;k<size;k++)page[k]=-1;return page;}
        public static int PageOf(List<int[]> pages,int index){if(index>=0)for(int p=0;p<pages.Count;p++)if(Array.IndexOf(pages[p],index)>=0)return p;return 0;}
        // The tile of what the Sim wears (CAS selects it when the panel opens): same part, and among its designs the one
        // whose preset matches (CASUtils.DesignPresetCompare, as CASClothingRow); else the part's first tile.
        public static int Worn(IList<ClothingGarment> rows,ClothingGarment worn)
        {
            if(worn==null)return -1;int first=-1,same=-1;string design=worn.NativePreset??worn.Preset;
            for(int i=0;i<rows.Count;i++){ClothingGarment g=rows[i];if(g.Part!=worn.Part)continue;if(first<0)first=i;if(same<0&&g.PresetIndex==worn.PresetIndex)same=i;
                if(g.PresetIndex==ClothingCollection.DefaultDesign||string.IsNullOrEmpty(design))return first;
                if(g.Preset!=null&&worn.Preset!=null&&string.Equals(g.Preset,worn.Preset,StringComparison.Ordinal))return i;
                try{if(g.PresetIndex<CASUtils.PartDataNumPresets(g.Part)){string candidate=CASUtils.PartDataGetPreset(g.Part,g.PresetIndex);if(string.Equals(candidate,design,StringComparison.Ordinal)||!string.IsNullOrEmpty(candidate)&&CASUtils.DesignPresetCompare(design,candidate))return i;}}
                catch(Exception ex){Bootstrap.Error("Worn design",ex);return first;}}
            return same>=0?same:first; // a recoloured design stays on the tile it was made from
        }
    }
    [Persistable] public sealed class ClothingGarment
    {
        public ulong Id;
        public ResourceKey Part;
        public string Preset;
        // Preserve the CAS payload separately from collection identity.
        public string NativePreset;
        public int Category,Body;
        public uint AgeGenderSpecies;
        public uint PresetIndex;
        public bool SameDesign(ClothingGarment other)
        {return other!=null&&Part==other.Part&&Category==other.Category&&string.Equals(Preset,other.Preset,StringComparison.Ordinal);}
        public ClothingGarment Copy()
        {return new ClothingGarment{Part=Part,Preset=Preset,NativePreset=NativePreset,Category=Category,Body=Body,AgeGenderSpecies=AgeGenderSpecies,PresetIndex=PresetIndex};}
    }
    [Persistable]public sealed class ClothingDefault
    {public ulong SimId;public int Category;public ResourceKey Outfit;}
    [Persistable] public sealed class HouseholdClothing
    {
        public ulong HouseholdId,NextId=1;
        public List<ClothingGarment> Garments=new List<ClothingGarment>();
        public List<string> SeededSims=new List<string>();
        public List<ClothingDefault> Defaults=new List<ClothingDefault>();
        public ulong Add(ClothingGarment garment)
        {
            foreach(ClothingGarment present in Garments)if(present.SameDesign(garment))return 0;
            ClothingGarment owned=garment.Copy();owned.Id=NextId++;Garments.Add(owned);return owned.Id;
        }
    }

    // The collection owns CAS part keys and presets, not a SimDescription or a
    // hidden editable Sim. It can be shared by compatible family members and
    // removed without deleting their native saved outfits.
    public static class ClothingCollection
    {
        private static bool sPrompting,sPromptQueued;
        public static int ImportedOutfits,ImportedParts,LastImportMilliseconds;

        public static bool Enabled{get{return Registry.Data.ClothingSystemChoice==1;}}
        public static bool Initialized{get{return Registry.Data.ClothingSystemChoice!=0;}}
        public static readonly BodyTypes[] Pieces={BodyTypes.FullBody,BodyTypes.UpperBody,BodyTypes.LowerBody,BodyTypes.Shoes};
        public static string CategoryName(ClothingCategory category)
        {return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa de diario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa formal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pijama"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bañador"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa deportiva"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa de exterior"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa interior")}[(int)category];}
        public static bool IsGarment(BodyTypes body)
        {return BodyTypeCategoryUtils.IsTypeClothing(body)||BodyTypeCategoryUtils.IsTypeAccessory(body)||body==BodyTypes.Shoes;}
        public static void ScheduleFirstUse()
        {if(Initialized||sPrompting||sPromptQueued||!Bootstrap.Ready)return;sPromptQueued=true;int generation=Bootstrap.Generation;Bootstrap.Defer(delegate{try{if(generation==Bootstrap.Generation)AskFirstUse();}finally{sPromptQueued=false;}});}
        public static void AskFirstUse()
        {
            if(Initialized||sPrompting||!Bootstrap.Ready||Sim.ActiveActor==null||!ModalDialog.EnableModalDialogs)return;
            sPrompting=true;int generation=Bootstrap.Generation;
            try{
                bool inventory=TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Cómo quieres gestionar la ropa en esta partida?\n\nRopa adquirida: colección compartida por hogar, compra de prendas en tiendas y selección sin CAS desde las cómodas. La ropa actual se conserva.\n\nCAS normal: conserva el sistema habitual de Los Sims 3."),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa adquirida"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("CAS normal"));
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation)return;
                Registry.Data.ClothingSystemChoice=inventory?1:2;
                ClothingAccess.ScheduleRefresh();
                Bootstrap.Trace("CLOTHING_SYSTEM_SELECTED; acquired="+inventory);
            }finally{sPrompting=false;}
        }
        public static HouseholdClothing For(SimDescription recipient)
        {
            if(recipient==null||recipient.Household==null)return null;
            if(Registry.Data.ClothingCollections==null)Registry.Data.ClothingCollections=new List<HouseholdClothing>();
            foreach(HouseholdClothing collection in Registry.Data.ClothingCollections)if(collection.HouseholdId==recipient.Household.HouseholdId)return collection;
            HouseholdClothing result=new HouseholdClothing{HouseholdId=recipient.Household.HouseholdId};Registry.Data.ClothingCollections.Add(result);return result;
        }
        // No world-wide wardrobe walk at first use. Import only the household
        // whose wardrobe or purchase is actually being opened, on its task.
        public static void SeedWorld(){if(Sim.ActiveActor!=null)SeedHousehold(Sim.ActiveActor.SimDescription);}
        public static void SeedHousehold(SimDescription recipient)
        {
            if(!Enabled||recipient==null||recipient.Household==null)return;int generation=Bootstrap.Generation;
            foreach(SimDescription member in new List<SimDescription>(recipient.Household.SimDescriptions)){
                if(!Bootstrap.Ready||generation!=Bootstrap.Generation)return;
                if(ClothingOutfits.EligibleRecipient(member))Seed(member);Simulator.Sleep(0u);
            }
        }
        public static void Seed(SimDescription sim)
        {
            if(!Enabled||!ClothingOutfits.EligibleRecipient(sim)||sim.Household==null)return;
            HouseholdClothing collection=For(sim);string stamp=sim.SimDescriptionId+":"+(uint)sim.Age;
            if(collection.SeededSims.Contains(stamp))return;int started=System.Environment.TickCount,read=0,parts=0;
            foreach(ClothingCategory category in Enum.GetValues(typeof(ClothingCategory))){
                if(category==ClothingCategory.Outerwear&&!GameUtils.IsInstalled(ProductVersion.EP8))continue;
                OutfitCategories native=ClothingOutfits.NativeCategory(category);
                int count=sim.GetOutfitCount(native);
                for(int index=0;index<count;index++)try{SimOutfit outfit=sim.GetOutfit(native,index);if(outfit==null||!outfit.IsValid)continue;read++;foreach(ClothingGarment garment in Extract(sim,outfit,category)){collection.Add(garment);parts++;}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Read existing clothing metadata",ex);}
            }
            collection.SeededSims.Add(stamp);ImportedOutfits+=read;ImportedParts+=parts;LastImportMilliseconds=unchecked(System.Environment.TickCount-started);Bootstrap.Trace("CLOTHING_IMPORT; sim="+sim.SimDescriptionId+"; outfits="+read+"; parts="+parts+"; milliseconds="+LastImportMilliseconds+"; nativeBuilders=0");
        }
        public static List<ClothingGarment> Extract(SimDescription sim,SimOutfit outfit,ClothingCategory category)
        {
            List<ClothingGarment> result=new List<ClothingGarment>();if(sim==null||outfit==null||!outfit.IsValid)return result;
            // Read the outfit metadata directly. SetOutfit on a SimBuilder
            // rebuilds appearance and can load meshes/textures for every Sim.
            foreach(CASPart part in outfit.Parts)if(IsGarment(part.BodyType)){ClothingGarment garment=new ClothingGarment{Part=part.Key,Body=(int)part.BodyType,Category=(int)category,AgeGenderSpecies=(uint)part.AgeGenderSpecies};StoreDesign(garment,outfit.GetPartPreset(part.Key));result.Add(garment);}
            return result;
        }
        public static bool Compatible(ClothingGarment garment,SimDescription sim,ClothingCategory category)
        {
            if(garment==null||sim==null||garment.Category!=(int)category)return false;
            CASAgeGenderFlags flags=(CASAgeGenderFlags)garment.AgeGenderSpecies;
            if((flags&sim.Age&CASAgeGenderFlags.AgeMask)==0||(flags&sim.Gender&CASAgeGenderFlags.GenderMask)==0)return false;
            return Species(flags)==Species(sim.AgeGenderSpecies);
        }
        public static List<ClothingGarment> Available(SimDescription sim,ClothingCategory category,bool catalog,BodyTypes body)
        {
            List<ClothingGarment> result=new List<ClothingGarment>();if(!ClothingOutfits.EligibleRecipient(sim))return result;
            if(!catalog){Seed(sim);HouseholdClothing owned=For(sim);if(owned!=null)foreach(ClothingGarment garment in owned.Garments)if(garment.Body==(int)body&&Compatible(garment,sim,category)){try{CASPart part=new CASPart(garment.Part);if(part.Key!=ResourceKey.kInvalidResourceKey)result.Add(garment);}catch(Exception ex){Bootstrap.Error("Unavailable acquired garment",ex);}}return result;}
            return Catalog(sim.AgeGenderSpecies,category,body,sim);
        }
        // 0.39.6: PresetIndex of a tile that shows the part's default design (CASUtils.PartDataGetDefaultPreset), as
        // the native CAS hair grid does (CASHair.PopulateTypesGrid). Not persisted: chosen designs keep their preset text.
        public const uint DefaultDesign=uint.MaxValue;
        // 0.40.7: presets the open window registered only to draw a recoloured garment's thumbnail (GarmentThumbnails; the
        // game appends them after the part's own). They are not designs of the store: catalogs do not list them.
        public static readonly List<KeyValuePair<ResourceKey,uint>> ThumbnailPresets=new List<KeyValuePair<ResourceKey,uint>>();
        public static uint DesignCount(ResourceKey part)
        {uint count=CASUtils.PartDataNumPresets(part);foreach(KeyValuePair<ResourceKey,uint> p in ThumbnailPresets)if(p.Key==part&&count>0)count--;return count;}
        // 0.39.6: what the native CAS lists (CASLogic.LoadDB): a part flagged hidden in CAS (0x1000000: NPC, mascot,
        // career and service outfits) only when the Sim wears it or the household wardrobe has it, or, in a stylist's
        // chair, when it is also flagged for stylists (0x400). PassportChallenges unlocks are not reproduced.
        public static bool CasVisible(CASPart part,SimDescription owner,bool stylist,ICollection<ResourceKey> worn)
        {uint flags=(uint)part.CategoryFlags;if((flags&0x1000000)==0||stylist&&(flags&0x400)!=0||worn!=null&&worn.Contains(part.Key))return true;try{return owner!=null&&owner.Household!=null&&owner.Household.WardrobeHasPart(part);}catch(Exception ex){Bootstrap.Error("CAS part visibility",ex);return false;}}
        // CASHair.PartIsHat: hats are the hair parts flagged 0x400000; CAS lists them apart, one tile per design.
        public static bool IsHat(CASPart part){return((uint)part.CategoryFlags&0x400000)!=0;}
        public static List<ClothingGarment> Catalog(CASAgeGenderFlags flags,ClothingCategory category,BodyTypes body){return Catalog(flags,category,body,null);}
        // Every design of a part, consecutively: the dialogs lay a part's designs out in one row (CASClothingRow).
        public static List<ClothingGarment> Catalog(CASAgeGenderFlags flags,ClothingCategory category,BodyTypes body,SimDescription owner)
        {
            List<ClothingGarment> result=new List<ClothingGarment>();
            foreach(CASPart part in OutfitUtils.GetCachedParts(flags,body,(uint)ClothingOutfits.NativeCategory(category),uint.MaxValue)){
                if(!CasVisible(part,owner,false,null))continue;
                uint count=DesignCount(part.Key);if(count==0)count=1;
                // Keep just resource keys/preset indices until a tile is chosen.
                for(uint n=0;n<count;n++)result.Add(new ClothingGarment{Part=part.Key,PresetIndex=n,Category=(int)category,Body=(int)body,AgeGenderSpecies=(uint)part.AgeGenderSpecies});
            }return result;
        }
        public static void LoadDesign(ClothingGarment garment)
        {if(garment!=null&&garment.Preset==null)StoreDesign(garment,garment.PresetIndex!=DefaultDesign&&CASUtils.PartDataNumPresets(garment.Part)>0?CASUtils.PartDataGetPreset(garment.Part,garment.PresetIndex):CASUtils.PartDataGetDefaultPreset(garment.Part));}
        private static void StoreDesign(ClothingGarment garment,string raw)
        {garment.Preset=CanonicalPreset(raw);garment.NativePreset=string.Equals(raw,garment.Preset,StringComparison.Ordinal)?null:raw;}
        public static void ApplyDesign(SimBuilder builder,CASPart part,ClothingGarment garment)
        {
            string preset=garment.NativePreset??garment.Preset;if(string.IsNullOrEmpty(preset))return;
            // The native OutfitUtils wrapper silently ignores a rejection.
            // A chosen design must never be replaced with everyday clothing.
            bool applied=CASUtils.ApplyPresetToPart(builder,part,preset);
            if(!applied&&garment.NativePreset==null){uint count=CASUtils.PartDataNumPresets(part.Key);for(uint n=0;n<Math.Min(count,32u);n++){string candidate=CASUtils.PartDataGetPreset(part.Key,n);if(string.Equals(CanonicalPreset(candidate),garment.Preset,StringComparison.Ordinal)&&CASUtils.ApplyPresetToPart(builder,part,candidate)){preset=candidate;garment.NativePreset=candidate;applied=true;break;}}}
            if(!applied)throw new InvalidOperationException("TS3 rechazó el diseño de la prenda seleccionada: "+garment.Part.InstanceId.ToString("X16"));
            builder.SetPartPreset(part.Key,null,preset);
        }
        public static string SelectionSignature(IList<ClothingGarment> garments)
        {List<string> values=new List<string>();if(garments!=null)foreach(ClothingGarment g in garments)values.Add(g.Body+":"+g.Part.InstanceId.ToString("X16")+":"+g.PresetIndex+":"+(g.Preset==null?"null":g.Preset.GetHashCode().ToString("X8")));return string.Join(",",values.ToArray());}
        // Native OutfitUtils.CASAGS_Subset treats an omitted species as Human.
        private static CASAgeGenderFlags Species(CASAgeGenderFlags flags){CASAgeGenderFlags species=flags&CASAgeGenderFlags.SpeciesMask;return species==CASAgeGenderFlags.None?CASAgeGenderFlags.Human:species;}
        public static bool Ownable(ClothingGarment garment,ClothingCategory category)
        {if(garment==null||garment.Part==ResourceKey.kInvalidResourceKey||garment.Category!=(int)category||!IsGarment((BodyTypes)garment.Body))return false;CASAgeGenderFlags flags=(CASAgeGenderFlags)garment.AgeGenderSpecies;return (flags&CASAgeGenderFlags.AgeMask)!=0&&(flags&CASAgeGenderFlags.GenderMask)!=0&&Species(flags)==CASAgeGenderFlags.Human;}
        public static string CacheName(string stage,SimDescription sim)
        {return "ElanvrOFB.Collection."+stage+"."+sim.SimDescriptionId+"."+(++Registry.Data.ClothingOutfitSerial);}
        public static SimOutfit Compose(SimDescription recipient,ClothingCategory category,IList<ClothingGarment> chosen)
        {
            if(!ClothingOutfits.EligibleRecipient(recipient)||chosen==null||chosen.Count==0||Enabled&&recipient.Household==null)return null;
            OutfitCategories native=ClothingOutfits.NativeCategory(category);SimOutfit basis=DefaultOutfit(recipient,category);if(basis==null||!basis.IsValid)return null;
            using(SimBuilder builder=new SimBuilder()){
                builder.UseCompression=true;OutfitUtils.SetOutfit(builder,basis,recipient,ulong.MaxValue,false);
                foreach(ClothingGarment garment in chosen){LoadDesign(garment);if(!Compatible(garment,recipient,category))return null;CASPart part=new CASPart(garment.Part);BodyTypes body=(BodyTypes)garment.Body;
                    if(body==BodyTypes.FullBody)builder.RemoveParts(BodyTypes.UpperBody,BodyTypes.LowerBody);else if(body==BodyTypes.UpperBody||body==BodyTypes.LowerBody)builder.RemoveParts(BodyTypes.FullBody);
                    builder.RemoveParts(body);if(!builder.AddPart(part))return null;ApplyDesign(builder,part,garment);
                }
                // A native stylist/other editor may have changed the baseline
                // since migration. Never smuggle unowned baseline pieces into
                // a combination merely by selecting an owned pair of shoes.
                if(Enabled){List<CASPart> parts=new List<CASPart>(builder.Parts);foreach(CASPart part in parts)if(IsGarment(part.BodyType)){
                    ClothingGarment design=new ClothingGarment{Part=part.Key,Preset=CanonicalPreset(builder.GetDesignPresetString(part)),Category=(int)category,Body=(int)part.BodyType,AgeGenderSpecies=(uint)part.AgeGenderSpecies};
                    bool allowed=false;foreach(ClothingGarment item in chosen)if(item.Part==part.Key&&item.Body==(int)part.BodyType){allowed=true;break;}if(!allowed)foreach(ClothingGarment item in For(recipient).Garments)if(item.SameDesign(design)){allowed=true;break;}
                    if(!allowed){builder.RemoveParts(part.BodyType);List<ClothingGarment> replacements=Available(recipient,category,false,part.BodyType);if(replacements.Count>0){ClothingGarment replacement=replacements[0];if(!builder.AddPart(new CASPart(replacement.Part)))return null;ApplyDesign(builder,new CASPart(replacement.Part),replacement);}}
                }}
                if(builder.GetWornParts(BodyTypes.FullBody).Count==0){
                    bool separate=false;foreach(ClothingGarment garment in chosen)if(garment.Body==(int)BodyTypes.UpperBody||garment.Body==(int)BodyTypes.LowerBody)separate=true;
                    List<ClothingGarment> full=Available(recipient,category,false,BodyTypes.FullBody);if(!separate&&full.Count>0){builder.RemoveParts(BodyTypes.UpperBody,BodyTypes.LowerBody);builder.AddPart(new CASPart(full[0].Part));ApplyDesign(builder,new CASPart(full[0].Part),full[0]);}
                }
                if(builder.GetWornParts(BodyTypes.FullBody).Count==0){
                    foreach(BodyTypes missing in new[]{BodyTypes.UpperBody,BodyTypes.LowerBody})if(builder.GetWornParts(missing).Count==0){
                        List<ClothingGarment> owned=Available(recipient,category,false,missing);if(owned.Count==0)return null;ClothingGarment fallback=owned[0];CASPart part=new CASPart(fallback.Part);if(!builder.AddPart(part))return null;ApplyDesign(builder,part,fallback);
                    }
                }
                SimOutfit result=new SimOutfit(builder.CacheOutfit(CacheName("Compose",recipient)));if(result.IsValid){foreach(ClothingGarment expected in chosen){bool found=false;foreach(CASPart actual in result.Parts)if(actual.Key==expected.Part&&actual.BodyType==(BodyTypes)expected.Body){found=true;break;}if(!found){result.Uncache();throw new InvalidOperationException("El atuendo generado perdió una prenda elegida: "+expected.Part.InstanceId.ToString("X16"));}}return result;}result.Uncache();return null;
            }
        }
        public static void Stage(ClothingOutfitLine line,SimDescription recipient)
        {
            if(!Enabled||line==null)return;Seed(recipient);HouseholdClothing collection=For(recipient);if(collection==null)throw new InvalidOperationException("La ropa no tiene un hogar destinatario.");
            if(line.CollectionAdditions==null)line.CollectionAdditions=new List<ulong>();
            ClothingCategory category=line.Garments!=null&&line.Garments.Count>0&&line.CollectionCategory>=0?(ClothingCategory)line.CollectionCategory:FromNative(line.Category);
            List<ClothingGarment> garments=line.Garments!=null&&line.Garments.Count>0?line.Garments:Extract(recipient,line.Outfit,category);
            foreach(ClothingGarment garment in garments){LoadDesign(garment);if(!(line.CollectionOnly?Ownable(garment,category):Compatible(garment,recipient,category)))throw new InvalidOperationException("Prenda incompatible con su destinatario.");ulong id=collection.Add(garment);if(id!=0)line.CollectionAdditions.Add(id);}
        }
        public static void Rollback(ClothingOutfitLine line)
        {
            if(line==null||line.CollectionAdditions==null||line.CollectionAdditions.Count==0)return;SimDescription recipient=SimDescription.Find(line.RecipientId);HouseholdClothing collection=For(recipient);if(collection==null)throw new InvalidOperationException("No se puede revertir la colección destinataria.");
            for(int index=collection.Garments.Count-1;index>=0;index--)if(line.CollectionAdditions.Contains(collection.Garments[index].Id))collection.Garments.RemoveAt(index);line.CollectionAdditions.Clear();
        }
        public static ClothingCategory FromNative(OutfitCategories category)
        {if(category==OutfitCategories.Formalwear)return ClothingCategory.Formal;if(category==OutfitCategories.Sleepwear)return ClothingCategory.Sleep;if(category==OutfitCategories.Swimwear)return ClothingCategory.Swim;if(category==OutfitCategories.Athletic)return ClothingCategory.Athletic;if(category==OutfitCategories.Outerwear)return ClothingCategory.Outerwear;return ClothingCategory.Everyday;}
        public static SimOutfit DefaultOutfit(SimDescription sim,ClothingCategory category)
        {
            if(!Enabled)return sim.GetOutfit(ClothingOutfits.NativeCategory(category),0)??sim.GetOutfit(OutfitCategories.Everyday,0);
            HouseholdClothing collection=For(sim);if(collection!=null&&collection.Defaults!=null)foreach(ClothingDefault saved in collection.Defaults)if(saved.SimId==sim.SimDescriptionId&&saved.Category==(int)category){System.Collections.ArrayList outfits=sim.GetOutfits(ClothingOutfits.NativeCategory(category));if(outfits!=null)foreach(SimOutfit outfit in outfits)if(outfit.Key==saved.Outfit)return outfit;}
            return sim.GetOutfit(ClothingOutfits.NativeCategory(category),0)??sim.GetOutfit(OutfitCategories.Everyday,0);
        }
        public static void SetDefault(SimDescription sim,ClothingCategory category,ResourceKey outfit)
        {HouseholdClothing collection=For(sim);if(collection==null)return;if(collection.Defaults==null)collection.Defaults=new List<ClothingDefault>();foreach(ClothingDefault saved in collection.Defaults)if(saved.SimId==sim.SimDescriptionId&&saved.Category==(int)category){saved.Outfit=outfit;return;}collection.Defaults.Add(new ClothingDefault{SimId=sim.SimDescriptionId,Category=(int)category,Outfit=outfit});}
        public static string CanonicalPreset(string preset)
        {if(string.IsNullOrEmpty(preset))return preset;try{return OutfitUtils.GetPresetStringFromPresetEntry(OutfitUtils.GetPresetEntryFromPresetString(preset));}catch(ResetException){throw;}catch(Exception){return preset;}}
        public static void Stop(){sPrompting=false;sPromptQueued=false;}
    }
}
