using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.RabbitHoles;

public class EatHere : RestaurantInteraction<EatHere>, IGroupAllowedRabbitholeInteraction
{
	public class Definition : RestaurantInteractionDefinition, IOverridesVisualType
	{
		private bool mIsForOpp;

		public InteractionVisualTypes GetVisualType
		{
			get
			{
				if (mIsForOpp)
				{
					return InteractionVisualTypes.Opportunity;
				}
				return InteractionVisualTypes.Trait;
			}
		}

		public Definition()
		{
		}

		public Definition(Restaurant.EatType eatType, string menuText, string[] menuPath, int costPerSim, Restaurant target)
			: base(eatType, menuText, menuPath, costPerSim, "EatWith", target)
		{
		}

		protected override bool Test(Sim a, Restaurant target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			mIsForOpp = false;
			if (a.OpportunityManager != null && a.OpportunityManager.TestStillValid(a, target, this))
			{
				mIsForOpp = true;
			}
			return base.Test(a, target, isAutonomous, ref greyedOutTooltipCallback);
		}

		protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Restaurant target, List<InteractionObjectPair> results)
		{
			int num = target.RestaurantTuning.BreakfastLunchBrunchCost;
			if (Food.GetCurrentMealTime() == Recipe.MealTime.Dinner)
			{
				num = target.RestaurantTuning.DinnerCost;
			}
			int num2 = target.GetCostForSim(actor, num);
			if (actor.Occupation is Journalism && (actor.Occupation as Journalism).CanReviewRabbitHole(target))
			{
				Definition interaction = new Definition(Restaurant.EatType.Review, LocalizeString("ReviewRestaurant"), new string[1] { LocalizeString("EatHere") }, 0, target);
				results.Add(new InteractionObjectPair(interaction, target));
			}
			else
			{
				Definition interaction2 = new Definition(Restaurant.EatType.Alone, LocalizeString(actor.IsFemale, "Alone", num2), new string[1] { LocalizeString("EatHere") }, num, target);
				results.Add(new InteractionObjectPair(interaction2, target));
			}
			string name = "WithOthers";
			bool isDate = false;
			bool isPack = false;
			if (actor.IsInGroupOrDateSituation(out isDate))
			{
				if (isDate)
				{
					name = "WithDate";
				}
				else
				{
					name = ((!actor.IsInGroupOrPackSituation(out isPack) || !isPack) ? "WithGroup" : "WithPack");
				}
				num2 = target.GetCostForGroup(actor, num);
			}
			Definition interaction3 = new EatHereWithOthers(Restaurant.EatType.WithOthers, LocalizeString(name, num2), new string[1] { LocalizeString("EatHere") }, num, target);
			results.Add(new InteractionObjectPair(interaction3, target));
		}

		public virtual void OnInRabbitHole(EatHere interactionInstance)
		{
		}

		public virtual void OnCleanup(EatHere interactionInstance)
		{
		}

		public virtual void OnLoopCallback(EatHere interactionInstance, float deltaTime)
		{
		}
	}

	private class EatDessertStage : TimedStage
	{
		public EatDessertStage()
		{
		}

		public EatDessertStage(string name, float timeToCompletion, bool showCompletionTime, bool selectable, bool visibleProgress)
			: base(name, timeToCompletion, showCompletionTime, selectable, visibleProgress)
		{
		}

		public override ResourceKey GetIconKey()
		{
			return ResourceKey.CreatePNGKey("hud_interactions_stage_dessert", 0u);
		}
	}

	private const string sLocalizationKey = "Gameplay/Objects/RabbitHoles/EatHere";

	public static readonly InteractionDefinition Singleton = new Definition();

	public static string LocalizeString(string name, params object[] parameters)
	{
		return LocalizeString(bIsFemale: false, name, parameters);
	}

	public static string LocalizeString(bool bIsFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(bIsFemale, "Gameplay/Objects/RabbitHoles/EatHere:" + name, parameters);
	}

	protected override bool Run()
	{
		if (InteractionDefinition is Definition { EatingType: Restaurant.EatType.Review })
		{
			GroupingSituation situationOfType = Actor.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null && !situationOfType.ConfirmLeaveGroup(Actor))
			{
				return false;
			}
		}
		return base.Run();
	}

	public override string GetInteractionName()
	{
		if (ActiveStage != null)
		{
			return ActiveStage.Name;
		}
		return LocalizeString("EatAtRestaurant", Food.GetCurrentMealTimeString());
	}

	public override void Cleanup()
	{
		(InteractionDefinition as Definition).OnCleanup(this);
		Food.PostEat(Actor, Target, mIsSufficientlyFullForStuffed, tookABite: true, mHasFatDelta);
		base.Cleanup();
	}

	protected override bool BeforeEnteringRabbitHole()
	{
		List<Stage> list = new List<Stage>();
		TimedStage item = new TimedStage(LocalizeString("EatAtRestaurant", Food.GetCurrentMealTimeString()), Target.RestaurantTuning.EatLength, showCompletionTime: false, selectable: true, visibleProgress: true);
		list.Add(item);
		Recipe.MealTime currentMealTime = Food.GetCurrentMealTime();
		if (currentMealTime == Recipe.MealTime.Lunch || currentMealTime == Recipe.MealTime.Dinner)
		{
			TimedStage item2 = new EatDessertStage(LocalizeString("StayForDessert"), Target.RestaurantTuning.DessertLength, showCompletionTime: false, selectable: true, visibleProgress: true);
			list.Add(item2);
		}
		Stages = list;
		return base.BeforeEnteringRabbitHole();
	}

	protected override bool InRabbitHole()
	{
		mMealTime = Food.GetCurrentMealTime();
		mStartHour = SimClock.HoursPassedOfDay;
		(InteractionDefinition as Definition).OnInRabbitHole(this);
		StartStages();
		BeginCommodityUpdates();
		AddMotiveArrow((Actor.SimDescription.IsVampire && Actor.SimDescription.YoungAdultOrAbove) ? CommodityKind.VampireThirst : CommodityKind.Hunger, isPositive: true);
		bool flag = DoLoop(ExitReason.Default, LoopCallback, null);
		EndCommodityUpdates(flag);
		if (flag)
		{
			bool flag2 = ActiveStage is EatDessertStage;
			int buffStrength = (flag2 ? Target.DessertBuffStrength : Target.BuffStrength);
			float buffDuration = (flag2 ? Target.DessertBuffDuration : Target.BuffDuration);
			AddMealBuffAndSolveHunger(Actor, buffStrength, buffDuration);
			if (Actor.CarryingChildPosture != null)
			{
				AddMealBuffAndSolveHunger(Actor.CarryingChildPosture.Child, buffStrength, buffDuration);
			}
			EventTracker.SendEvent(EventTypeId.kAteAtRestaurant, Actor, Target);
			int num = ((mMealTime == Recipe.MealTime.Dinner) ? Target.RestaurantTuning.DinnerCost : Target.RestaurantTuning.BreakfastLunchBrunchCost);
			if (flag2)
			{
				num += Target.RestaurantTuning.DessertCost;
			}
			if (mMealTime == Recipe.MealTime.Dinner && mStartHour < Target.RestaurantTuning.EarlyBirdTime)
			{
				num = (int)((float)num * Target.RestaurantTuning.EarlyBirdDiscount);
			}
			if (mEatingType == Restaurant.EatType.Review)
			{
				(Actor.Occupation as Journalism).RabbitHolesReviewed.Add(new Journalism.ReviewedRabbitHole(Target, ShowVenue.ShowTypes.kNoShow));
			}
			else
			{
				int billAmount = Target.GetCostForSim(Actor, num);
				AddCostAndBuffsForOtherSims(num, ref billAmount, bAddBuffs: true, buffStrength, buffDuration);
				ChargeBill(billAmount, LocalizeString(Actor.IsFemale, "CantAffordMeal", Actor));
			}
			if (Actor.HasTrait(TraitNames.NaturalCook) && RandomUtil.RandomChance01(TraitTuning.NaturalCookTraitChanceToLearnRecipeAtRestaurant))
			{
				Recipe recipe = Recipe.RandomRecipeOfSkillLevelRange(0, Actor.SkillManager.GetSkillLevel(SkillNames.Cooking), Actor);
				if (recipe != null && recipe.Learn(Actor))
				{
					Actor.ShowTNSIfSelectable(LocalizeString(Actor.IsFemale, "NaturalCookLearnedRecipe", recipe, Actor), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, Actor.ObjectId);
				}
			}
		}
		TraitFunctions.TraitKleptomaniacStealFromRestaurant(Actor, Target, stealCup: false);
		Target.OnFinishedEating(Actor, mIsSufficientlyFullForStuffed, mHasFatDelta);
		mbDoneEating = true;
		return flag;
	}

	private static void AddMealBuffAndSolveHunger(Sim sim, int buffStrength, float buffDuration)
	{
		bool isVampire = sim.SimDescription.IsVampire;
		if (isVampire)
		{
			sim.BuffManager.AddElement(BuffNames.Sated, Origin.FromReceivingVampireNutrients);
		}
		else if (!sim.BuffManager.HasElement(BuffNames.DivineMeal))
		{
			sim.BuffManager.AddElement(BuffNames.Meal, buffStrength, buffDuration, Origin.FromGoodMeal);
		}
		sim.Motives.SetMax((isVampire && sim.SimDescription.YoungAdultOrAbove) ? CommodityKind.VampireThirst : CommodityKind.Hunger);
	}

	protected override void LoopCallback(StateMachineClient smc, LoopData ld)
	{
		(InteractionDefinition as Definition).OnLoopCallback(this, ld.mDeltaTime);
		base.LoopCallback(smc, ld);
	}
}
