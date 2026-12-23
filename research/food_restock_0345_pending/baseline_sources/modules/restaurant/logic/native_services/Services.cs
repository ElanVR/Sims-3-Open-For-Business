using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public static class Services
    {
        public static void RequestDining(VisitData v){
            if(v==null||v.Business==null||!MixedBusiness.HasDining(v.Business)||v.DiningParty!=null)return;
            BusinessSession session=Market.Session(v.Business,false);if(session!=null)RestaurantFlow.JoinAutomatic(session,v);
        }
        public static bool RequestCook(Sim chef,BusinessData b){
            if(b!=null&&MixedBusiness.HasDining(b))return RestaurantFlow.AssignWork(chef,b,StaffJob.Chef,null);
            if(chef==null||!b.Open||chef.LotCurrent!=Registry.Lot(b)||BusinessSession.HasPendingInteraction(chef))return false;
            Household owner=Registry.Household(b);if(owner==null)return false;
            List<Recipe> recipes=new List<Recipe>();foreach(Recipe recipe in Recipe.GetListOfKnownGroupMeals(chef,1))if(b.Menu.Contains(recipe.Key))recipes.Add(recipe);if(recipes.Count==0)return false;
            Recipe chosen=null;BusinessSession session=Market.Session(b,false);if(session!=null)foreach(VisitData v in session.Customers)if(!v.Completed&&v.RecipeKey!=null)foreach(Recipe recipe in recipes)if(recipe.Key==v.RecipeKey){chosen=recipe;break;}
            if(chosen==null)chosen=RandomUtil.GetRandomObjectFromList(recipes);
            int prepared=0;foreach(ServingContainerGroup food in chef.LotCurrent.GetObjects<ServingContainerGroup>())if(food.IsEdible()&&Registry.StockFor(food)==null){prepared++;if(food.CookingProcess!=null&&food.CookingProcess.Recipe!=null&&food.CookingProcess.Recipe.Key==chosen.Key)return false;}if(prepared>=Math.Max(1,b.Menu.Count))return false;
            int supply=chosen.CalculateCost(new List<Sims3.Gameplay.Objects.FoodObjects.Ingredient>(),new List<Sims3.Gameplay.Objects.FoodObjects.Ingredient>());
            if(supply<0||owner.FamilyFunds<supply)return false;
            foreach(Fridge fridge in chef.LotCurrent.GetObjects<Fridge>())if(!fridge.InUse){
                BusinessCook.Definition def=new BusinessCook.Definition(b,chosen,supply);InteractionInstance instance=def.CreateInstance(fridge,chef,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
                if(Crafting.ValidNative(instance))return chef.InteractionQueue.Add(instance);
            }return false;
        }

    }
    // The native cooking pipeline prepares actual food and retains normal cooking failures.
    public sealed class BusinessCook:Fridge_Have
    {
        public new sealed class Definition:Fridge_Have.Definition
        {
            public BusinessData Business;public int SupplyAllowance;
            public Definition(){ }
            public Definition(BusinessData b,Recipe recipe,int supply):base(recipe.GenericName,recipe,new string[0],null,Recipe.MealDestination.SurfaceOnly,Recipe.MealQuantity.Group,Recipe.MealRepetition.MakeOne,false,0){Business=b;SupplyAllowance=supply;}
            protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessCook instance=new BusinessCook();instance.Init(ref p);return instance;}
        }
        private bool mStarted;
        protected override void PushNextInteraction(IRemovableFromFridgeAsInitialRecipeStep food,GameObject obj){mStarted=true;base.PushNextInteraction(food,obj);}
        protected override bool Run(){
            Definition def=InteractionDefinition as Definition;if(def==null||!Bootstrap.Ready||!def.Business.Open||Actor.LotCurrent!=Registry.Lot(def.Business))return false;
            Household owner=Registry.Household(def.Business),worker=Actor.Household;if(owner==null||worker==null||owner.FamilyFunds<def.SupplyAllowance)return false;
            // A non-owner chef receives a fixed materials allowance, not a guessed
            // difference between household balances across a yielding interaction.
            bool transferred=owner!=worker&&def.SupplyAllowance>0,done=false;
            if(transferred){owner.ModifyFamilyFunds(-def.SupplyAllowance);worker.ModifyFamilyFunds(def.SupplyAllowance);}
            try{done=base.Run();return done;}
            catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Cook",ex);return false;}
            finally{
                if(transferred&&!mStarted){worker.ModifyFamilyFunds(-def.SupplyAllowance);owner.ModifyFamilyFunds(def.SupplyAllowance);}
                if(mStarted){int expense=transferred?def.SupplyAllowance:0;def.Business.StockExpenses+=expense;def.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Materiales de cocina: {0}",ChosenRecipe.GenericName),-expense);}
            }
        }
    }
    public sealed class ServeMeal:ServingContainerGroup.ServingContainerGroup_GrabAServing
    {
        [DoesntRequireTuning]
        public new sealed class Definition:InteractionDefinition<Sim,ServingContainerGroup,ServeMeal>
        {
            public VisitData Visit;public Definition(){ }public Definition(VisitData v){Visit=v;}
            protected override string GetInteractionName(Sim a,ServingContainerGroup t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Servir pedido del restaurante");}
            protected override bool Test(Sim a,ServingContainerGroup t,bool auto,ref GreyedOutTooltipCallback tip){return Bootstrap.Ready&&Visit!=null&&!Visit.Completed&&Visit.Business.Open&&t.IsEdible();}
        }
        protected override bool Run(){
            Definition def=InteractionDefinition as Definition;VisitData v=def==null?null:def.Visit;
            try{
                if(!Bootstrap.Ready||v==null||v.Completed||!v.Business.Open||v.Sim==null||v.Sim.LotCurrent!=Actor.LotCurrent||!Target.IsEdible())return false;
                PushEat=false;if(!Target.RunBodyForGrabAServing(Actor,Target,this,false))return false;
                GameObject plate=Actor.GetObjectInRightHand();if(plate==null)return false;
                bool pushed=Actor.InteractionQueue.PushAsContinuation(new HandMeal.Definition(v,plate).CreateInstance(v.Sim,Actor,GetPriority(),false,true),true);
                if(!pushed)v.Pending=false;return pushed;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("ServeMeal",ex);return false;}
            finally{if(v!=null&&!v.Completed&&Actor.GetObjectInRightHand()==null)v.Pending=false;}
        }
    }
    public sealed class HandMeal:SocialInteractionA
    {
        [DoesntRequireTuning]
        public new sealed class Definition:SocialInteractionA.Definition
        {
            public VisitData Visit;public GameObject Plate;
            public Definition():base("Hand Over Food",new string[0],null,false){ }
            public Definition(VisitData v,GameObject plate):base("Hand Over Food",new string[0],null,false){Visit=v;Plate=plate;}
            protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){HandMeal instance=new HandMeal();instance.Init(ref p);return instance;}
        }
        protected override bool Run(){
            Definition def=InteractionDefinition as Definition;VisitData v=def==null?null:def.Visit;
            try{if(!Bootstrap.Ready||v==null||v.DiningParty!=null||v.Completed||!v.Business.Open||def.Plate==null||Actor.GetObjectInRightHand()!=def.Plate||Target!=v.Sim)return false;
                bool delivered=base.Run();if(delivered&&Actor.GetObjectInRightHand()!=def.Plate)Market.PayService(v,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comida: {0}",v.RecipeKey),50);return delivered;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("HandMeal",ex);return false;}
            finally{if(v!=null)v.Pending=false;}
        }
    }
}
