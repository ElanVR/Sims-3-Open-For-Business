using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ShelvesStorage;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Miscellaneous.Shopping;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Elanvr.OpenForBusiness
{
    public static class ClothingAccess
    {
        private sealed class Original{public GameObject Object;public InteractionDefinition Definition;public bool Solo;}
        private static readonly List<Original> Originals=new List<Original>();
        private static readonly List<GameObject> Targets=new List<GameObject>();
        private static bool sRefreshQueued;
        private static bool Relevant(InteractionDefinition definition)
        {
            if(definition==null)return false;string name=definition.GetType().FullName;
            return name.IndexOf(".Dresser+CreateAnOutfit+",StringComparison.Ordinal)>=0||name.IndexOf(".Dresser+ChangeClothes+",StringComparison.Ordinal)>=0||name.IndexOf(".Sim+PlanOutfit+",StringComparison.Ordinal)>=0||name.IndexOf(".Sim+ChangeClothes+",StringComparison.Ordinal)>=0||name.IndexOf(".ActorTrailer+PlanOutfit+",StringComparison.Ordinal)>=0||name.IndexOf(".ClothingPedestal+PlanOutfit+",StringComparison.Ordinal)>=0||name.IndexOf(".FairyHouse+CreateAnOutfit+",StringComparison.Ordinal)>=0||name.IndexOf(".FairyHouse+ChangeClothes+",StringComparison.Ordinal)>=0||name.IndexOf(".StylingStation+MakeoverSelf+",StringComparison.Ordinal)>=0;
        }
        private static void Capture(GameObject obj,List<InteractionObjectPair> list,bool solo)
        {
            if(list==null)return;
            foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(list))if(pair!=null&&Relevant(pair.InteractionDefinition)){
                bool known=false;foreach(Original saved in Originals)if(saved.Object==obj&&saved.Definition.GetType()==pair.InteractionDefinition.GetType()&&saved.Solo==solo){known=true;break;}
                if(!known)Originals.Add(new Original{Object=obj,Definition=pair.InteractionDefinition,Solo=solo});
                if(solo)((Sim)obj).RemoveSoloInteraction(pair.InteractionDefinition as ISoloInteractionDefinition);else obj.RemoveInteractionByType(pair.InteractionDefinition);
            }
        }
        public static void Bind(GameObject obj)
        {
            if(!ClothingCollection.Enabled||obj==null||obj.HasBeenDestroyed)return;
            if(!(obj is Dresser)&&!(obj is Sim)&&!(obj is FairyHouse)&&!(obj is ClothingPedestal)&&!(obj is StylingStation))return;Sim sim=obj as Sim;
            bool relevant=obj is Dresser||obj is Sim;int before=Originals.Count;Capture(obj,obj.Interactions,false);
            if(sim!=null)Capture(obj,sim.SoloInteractions,true);
            if(!relevant&&before==Originals.Count)return;
            if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is CollectionWardrobeAccess.Definition)obj.RemoveInteractionByType(CollectionWardrobeAccess.Singleton);obj.AddInteraction(CollectionWardrobeAccess.Singleton);if(!Targets.Contains(obj))Targets.Add(obj);
        }
        public static void ScheduleRefresh()
        {if(sRefreshQueued)return;sRefreshQueued=true;int generation=Bootstrap.Generation;Bootstrap.Defer(delegate{try{if(Bootstrap.Ready&&generation==Bootstrap.Generation)RefreshAll();}finally{sRefreshQueued=false;}});}
        public static void RefreshAll()
        {
            if(!ClothingCollection.Enabled){Restore();return;}
            foreach(Dresser obj in Sims3.Gameplay.Queries.GetObjects<Dresser>())SafeBind(obj);
            foreach(Sim obj in Sims3.Gameplay.Queries.GetObjects<Sim>())SafeBind(obj);
            foreach(FairyHouse obj in Sims3.Gameplay.Queries.GetObjects<FairyHouse>())SafeBind(obj);
            foreach(ClothingPedestal obj in Sims3.Gameplay.Queries.GetObjects<ClothingPedestal>())SafeBind(obj);
            foreach(StylingStation obj in Sims3.Gameplay.Queries.GetObjects<StylingStation>())SafeBind(obj);
        }
        private static void SafeBind(GameObject obj){try{Bind(obj);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Bind acquired wardrobe",ex);}}
        public static void Restore()
        {
            sRefreshQueued=false;foreach(GameObject obj in Targets)if(obj!=null&&!obj.HasBeenDestroyed)if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is CollectionWardrobeAccess.Definition)obj.RemoveInteractionByType(CollectionWardrobeAccess.Singleton);Targets.Clear();
            foreach(Original original in Originals)if(original.Object!=null&&!original.Object.HasBeenDestroyed){if(original.Solo){Sim sim=original.Object as Sim;ISoloInteractionDefinition solo=original.Definition as ISoloInteractionDefinition;if(sim!=null&&solo!=null)sim.AddSoloInteraction(solo);}else original.Object.AddInteraction(original.Definition);}Originals.Clear();
        }
        public static int Install(Sim actor,ClothingOutfitLine line,bool defaultOutfit)
        {
            if(actor==null||line==null||line.Outfit==null||!line.Outfit.IsValid)return -1;
            if(!ClothingCollection.Enabled||line.CollectionCategory<0||line.CollectionCategory>6||line.Garments==null||line.Garments.Count==0)return -1;
            HouseholdClothing collection=ClothingCollection.For(actor.SimDescription);if(collection==null)return -1;
            foreach(ClothingGarment chosen in line.Garments){bool found=false;foreach(ClothingGarment owned in collection.Garments)if(owned.SameDesign(chosen)&&ClothingCollection.Compatible(owned,actor.SimDescription,(ClothingCategory)line.CollectionCategory)){found=true;break;}if(!found)return -1;}
            int index=actor.SimDescription.GetOutfitCount(line.Category);try{actor.SimDescription.AddOutfit(line.Outfit,line.Category);}finally{ArrayList installed=actor.SimDescription.GetOutfits(line.Category);if(installed!=null)foreach(SimOutfit outfit in installed)if(outfit.Key==line.Outfit.Key){line.Delivered=true;break;}}
            if(defaultOutfit){ClothingCollection.SetDefault(actor.SimDescription,(ClothingCategory)line.CollectionCategory,line.Outfit.Key);if(index>0&&line.CollectionCategory!=(int)ClothingCategory.Underwear){ArrayList outfits=actor.SimDescription.GetOutfits(line.Category);object previous=outfits[0];outfits[0]=outfits[index];outfits[index]=previous;index=0;}}
            return index;
        }
        // Resolve a saved category default without composing or installing
        // another outfit. Underwear and sleepwear keep independent defaults.
        public static int DefaultIndex(SimDescription sim,ClothingCategory category)
        {
            if(sim==null)return -1;
            SimOutfit saved=ClothingCollection.DefaultOutfit(sim,category);
            if(saved==null||!saved.IsValid)return -1;
            ArrayList outfits=sim.GetOutfits(ClothingOutfits.NativeCategory(category));
            if(outfits!=null)for(int n=0;n<outfits.Count;n++){SimOutfit outfit=outfits[n]as SimOutfit;if(outfit!=null&&outfit.IsValid&&outfit.Key==saved.Key)return n;}
            return -1;
        }
    }
    public sealed class CollectionWardrobeAccess:Interaction<Sim,GameObject>
    {
        private ClothingOutfitLine mLine;private Sim.SwitchOutfitHelper mSwitch;private bool mOpened,mEntered;
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,CollectionWardrobeAccess>
        {
            public bool Plan;public ClothingCategory? Category;
            public Definition(){}public Definition(bool plan){Plan=plan;}public Definition(bool plan,ClothingCategory category){Plan=plan;Category=category;}
            public override string[] GetPath(bool female){return Category.HasValue?new[]{Plan?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar atuendo..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiarse de ropa...")}:new string[0];}
            protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return Category.HasValue?ClothingCategoryMenu.Label(Category.Value):Plan?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar atuendo..."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiarse de ropa...");}
            protected override void AddInteractions(InteractionObjectPair pair,Sim actor,GameObject target,List<InteractionObjectPair> results){if(Category.HasValue){results.Add(pair);return;}foreach(ClothingCategory category in ClothingCategoryMenu.Categories(actor.SimDescription)){results.Add(new InteractionObjectPair(new Definition(false,category),target));results.Add(new InteractionObjectPair(new Definition(true,category),target));}}
            protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {return !autonomous&&Bootstrap.Ready&&ClothingCollection.Enabled&&actor!=null&&actor.IsSelectable&&actor.SimDescription.ChildOrAbove&&actor.SimDescription.IsHuman&&(!Category.HasValue||ClothingCategoryMenu.Allowed(actor.SimDescription,Category.Value))&&(!(target is Sim)||actor==target)&&!actor.BuffManager.DisallowClothesChange()&&!actor.OccultManager.DisallowClothesChange();}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run()
        {
            bool done=false;Dresser dresser=Target as Dresser;
            try{
                try{done=ChooseAndChange(dresser);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Acquired wardrobe access",ex);}
                // The native drawer exit yields. Finish it while this
                // interaction still owns its driver, outside finally.
                if(mOpened&&Bootstrap.Ready){bool closed=dresser.CloseDrawerAndExit(this,Actor);mOpened=false;done=done&&closed;}
                return done;
            }finally{if(mSwitch!=null){mSwitch.Dispose();mSwitch=null;}if(mOpened){dresser.UpdateFootprint(false,Actor);dresser.RemoveFromUseList(Actor);mOpened=false;}ClothingOutfits.Release(mLine);mLine=null;if(mEntered)StandardExit();}
        }
        private bool ChooseAndChange(Dresser dresser)
        {
            if(!ClothingCollection.Enabled)return false;int generation=Bootstrap.Generation;
            ClothingCategory? category=ClothingCategoryMenu.Resolve(((Definition)InteractionDefinition).Category,Actor.SimDescription);if(!ClothingCategoryMenu.Allowed(Actor.SimDescription,category.Value))return false;
            if(dresser!=null){if(!dresser.RouteAndOpenDrawer(this,Actor))return false;mOpened=true;}
            else if(!(Target is Sim)&&!Actor.RouteToObjectRadius(Target,1f))return false;
            bool plan=((Definition)InteractionDefinition).Plan;
            OutfitCategories nativeCategory=ClothingOutfits.NativeCategory(category.Value);int index;ResourceKey outfitKey;
            if(plan){
                mLine=ClothingCollectionDialog.Choose(Actor,Actor.SimDescription,category.Value,false);if(mLine==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;
                index=ClothingAccess.Install(Actor,mLine,true);if(index<0)return false;outfitKey=mLine.Outfit.Key;
            }else{
                index=ClothingAccess.DefaultIndex(Actor.SimDescription,category.Value);if(index<0)return false;
                outfitKey=Actor.SimDescription.GetOutfit(nativeCategory,index).Key;
            }
            if(dresser==null){StandardEntry();mEntered=true;}
            bool changed;
            if(dresser!=null){mSwitch=new Sim.SwitchOutfitHelper(Actor,outfitKey);mSwitch.Start();if(dresser.IsActorTrailerVariant)mSwitch.ChangeOutfit();else{mSwitch.Wait(true);mSwitch.AddScriptEventHandler(this);AnimateSim("ClothesSpin");}changed=!Actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested);}
            else changed=Actor.SwitchToOutfitWithSpin(nativeCategory,index);
            if(changed)Actor.MarkUserDirectedClothingChange();return changed;
        }
    }
}
