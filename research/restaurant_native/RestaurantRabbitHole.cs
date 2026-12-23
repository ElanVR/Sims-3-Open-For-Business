using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.RabbitHoles;

public abstract class Restaurant : RabbitHole, IRabbitHoleSellsGoodsOrServices, IRestaurant, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public class Tuning
	{
		[TunableComment("The time the restaurant opens.")]
		[Tunable]
		public readonly float OpenTime = 11f;

		[TunableComment("The time the restaurant closes.")]
		[Tunable]
		public readonly float CloseTime = 23f;

		[Tunable]
		[TunableComment("The time the restaurant has early bird special. Set to -1 if never.")]
		public readonly float EarlyBirdTime = 18f;

		[TunableComment("Discount when eating dinner for the early bird special.")]
		[Tunable]
		public readonly float EarlyBirdDiscount = 0.8f;

		[Tunable]
		[TunableComment("Cost per sim of breakfast/lunch/brunch.")]
		public readonly int BreakfastLunchBrunchCost = 20;

		[TunableComment("Cost per sim for dinner.")]
		[Tunable]
		public readonly int DinnerCost = 30;

		[TunableComment("Cost per sim for dessert.")]
		[Tunable]
		public readonly int DessertCost = 12;

		[Tunable]
		[TunableComment("Cost per sim for drinks.")]
		public readonly int DrinksCost = 10;

		[Tunable]
		[TunableComment("Eat interaction length in sim minutes.")]
		public readonly float EatLength = 30f;

		[TunableComment("Drink interaction length in sim minutes.")]
		[Tunable]
		public readonly float DrinkLength = 20f;

		[Tunable]
		[TunableComment("Stay for dessert interaction length in sim minutes.")]
		public readonly float DessertLength = 45f;

		[Tunable]
		[TunableComment("Minimum amount of added relationship with people you eat with.")]
		public readonly float MinRelationshipDiningCompanions = 15f;

		[Tunable]
		[TunableComment("Maximium amount of added relationship with people you eat with.")]
		public readonly float MaxRelationshipDiningCompanions = 25f;

		[TunableComment("Appropriate clothing style for dining at this venue.")]
		[Tunable]
		public readonly OutfitCategories ClothingStyle = OutfitCategories.Everyday;
	}

	public enum EatType
	{
		Alone,
		WithOthers,
		Review
	}

	public class EventRestaurant : Career.EventChoice
	{
		private enum EatInteractionType
		{
			None,
			EatAny,
			EatAlone,
			EatWithOthers,
			DrinkAny,
			DrinkAlone,
			DrinkWithOthers
		}

		private static string kRestaurantLocalizationPath = "Gameplay/Excel/RestaurantEvents/";

		private EatInteractionType mInteractionType;

		private bool bNeedsJob;

		public EventRestaurant()
		{
		}

		public EventRestaurant(XmlDbRow row, string tableName)
			: base(row, null, tableName)
		{
			row.TryGetEnum("EatOrDrink", out mInteractionType, EatInteractionType.None);
			bNeedsJob = row.GetIsNonEmpty("NeedsJob");
		}

		protected override string GetLocalizationPath()
		{
			return kRestaurantLocalizationPath;
		}

		public bool IsEligible(Sim sim)
		{
			bool flag = false;
			if (sim.CurrentInteraction is IRestaurantInteraction restaurantInteraction)
			{
				bool flag2 = restaurantInteraction is EatHere;
				bool flag3 = restaurantInteraction is GetDrinks;
				switch (mInteractionType)
				{
				case EatInteractionType.EatAny:
					flag = flag2;
					break;
				case EatInteractionType.EatAlone:
					flag = flag2 && !restaurantInteraction.HasFollowers();
					break;
				case EatInteractionType.EatWithOthers:
					flag = flag2 && restaurantInteraction.HasFollowers();
					break;
				case EatInteractionType.DrinkAny:
					flag = flag3;
					break;
				case EatInteractionType.DrinkAlone:
					flag = flag3 && !restaurantInteraction.HasFollowers();
					break;
				case EatInteractionType.DrinkWithOthers:
					flag = flag3 && restaurantInteraction.HasFollowers();
					break;
				}
			}
			if (flag)
			{
				if (bNeedsJob)
				{
					if (bNeedsJob && sim.Occupation != null)
					{
						return sim.Occupation.Boss != null;
					}
					return false;
				}
				return true;
			}
			return false;
		}

		public void RunRestaurantEvent(Sim sim)
		{
			bool bDialogResult = Display(Localization.LocalizeString(sim.IsFemale, mDescription, sim), sim.ObjectId, null);
			GiveRewards(bDialogResult, sim, "w_cooking_skill", Origin.FromRestaurant);
		}
	}

	[Tunable]
	[TunableComment("How long through the eat/drink it is still cancellable. Range: [0,1]")]
	private static float kCancellablePercentage = 0.75f;

	[Tunable]
	[TunableComment("The base chance the sim will meet someone when getting drinks alone. Final value is influences by traits. Range: [0,1]")]
	private static float kBaseChanceToMeetNewSim = 0.1f;

	[Tunable]
	[TunableComment("If the sim meets someone new, the base chance they will be put in a friendly STC. Final value is influences by traits. Range: [0,1]")]
	private static float kBaseChanceForFriendlyContext = 0.15f;

	[Tunable]
	[TunableComment("If the sim meets someone new, the base chance they will be put in a flirty STC. Final value is influences by traits. Range: [0,1]")]
	private static float kBaseChanceForFlirtyContext = 0.1f;

	[Tunable]
	[TunableComment("Minimum amount of added relationship with sims you randomly meet when getting drinks.")]
	private static float kMinRelationshipNewSim = 25f;

	[TunableComment("Maximium amount of added relationship with sims you randomly meet when getting drinks.")]
	[Tunable]
	private static float kMaxRelationshipNewSim = 40f;

	[Tunable]
	[TunableComment("Minimum amount of added relationship with a sim you already know when getting drinks.")]
	private static float kMinRelationshipKnownSim = 25f;

	[Tunable]
	[TunableComment("Maximium amount of added relationship with a sim you already know when getting drinks.")]
	private static float kMaxRelationshipKnownSim = 40f;

	[Tunable]
	[TunableComment("How much a Cooking class costs, in Simoleons")]
	private static int kClassCookingCost = 500;

	[TunableComment("How long a Cooking class lasts, in Sim minutes")]
	[Tunable]
	private static float kClassCookingDuration = 60f;

	[Tunable]
	[TunableComment("Tuning for the Check For Diving Work interaction.")]
	private static CheckForDivingWorkTuningClass kCheckForDivingWorkTuning = new CheckForDivingWorkTuningClass();

	public static float CancellablePercentage => kCancellablePercentage;

	public static float BaseChanceToMeetNewSim => kBaseChanceToMeetNewSim;

	public static float BaseChanceForFriendlyContext => kBaseChanceForFriendlyContext;

	public static float BaseChanceForFlirtyContext => kBaseChanceForFlirtyContext;

	public static float MinRelationshipNewSim => kMinRelationshipNewSim;

	public static float MaxRelationshipNewSim => kMaxRelationshipNewSim;

	public static float MinRelationshipKnownSim => kMinRelationshipKnownSim;

	public static float MaxRelationshipKnownSim => kMaxRelationshipKnownSim;

	public CheckForDivingWorkTuningClass CheckForDivingWorkTuning => kCheckForDivingWorkTuning;

	public abstract Tuning RestaurantTuning { get; }

	public abstract int BuffStrength { get; }

	public abstract float BuffDuration { get; }

	public abstract int DessertBuffStrength { get; }

	public abstract float DessertBuffDuration { get; }

	public bool IsOpen
	{
		get
		{
			float hoursPassedOfDay = SimClock.HoursPassedOfDay;
			if (hoursPassedOfDay >= RestaurantTuning.OpenTime)
			{
				return hoursPassedOfDay < RestaurantTuning.CloseTime;
			}
			return false;
		}
	}

	public override string RabbitHoleMapTagDescriptionText
	{
		get
		{
			if (RestaurantTuning.OpenTime == 0f && RestaurantTuning.CloseTime == 24f)
			{
				return Localization.LocalizeString("Gameplay/MapTags/StoreMapTag:OpenAlways");
			}
			return Localization.LocalizeString("Gameplay/MapTags/StoreMapTag:HoverText", RestaurantTuning.OpenTime, RestaurantTuning.CloseTime);
		}
	}

	public Restaurant()
		: base(RabbitHoleType.Restaurant)
	{
		RabbitHoleProxy = this;
	}

	public override void OnStartupRabbitHole()
	{
		Career staticCareer = CareerManager.GetStaticCareer(OccupationNames.Culinary);
		CareerLocations.Add((ulong)staticCareer.Guid, new CareerLocation(this, staticCareer));
		MetaAds.Add(new InteractionObjectPair(AutonomouslyGoForMealInRestaurant.Singleton, this));
		AddInteraction(EatHere.Singleton);
		AddInteraction(GetDrinks.Singleton);
		AddInteraction(new AttendClassInRabbitHole.Definition(SkillNames.Cooking, kClassCookingCost, kClassCookingDuration));
		if (GameUtils.IsInstalled(ProductVersion.EP10))
		{
			AddInteraction(new CheckForDivingWork.Definition(CheckForDivingWorkTuning));
		}
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(ShowVisualStateDefault.Singleton);
		debugInteractions.Add(ShowVisualStateManyLights.Singleton);
	}

	public override MetaAutonomyVenueType GetMetaAutonomyVenueType()
	{
		return MetaAutonomyVenueType.Restaurant;
	}

	public override ActiveTopic GetActiveTopic()
	{
		return new ActiveTopic("Visiting Restaurant");
	}

	public virtual void OnStartedEating(Sim sim, bool bAutonomous, ref bool isSufficientlyFullForStuffed, ref bool hasFatDelta)
	{
	}

	public virtual void OnFinishedEating(Sim sim, bool isSufficientlyFullForStuffed, bool hasFatDelta)
	{
	}

	public virtual bool CanEatHere(Sim a, int costPerSim, EatType eatType, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (eatType == EatType.WithOthers)
		{
			List<Sim> list = null;
			GroupingSituation situationOfType = a.GetSituationOfType<GroupingSituation>();
			if (situationOfType == null || situationOfType.Participants == null)
			{
				list = Terrain.GoHereWith.GetValidFollowers(a, CASAGSAvailabilityFlags.AllAnimalsMask, bAllowToddlersAndBabies: false);
			}
			else
			{
				list = new List<Sim>();
				list.AddRange(situationOfType.Participants);
				list.Remove(a);
			}
			if (list == null || list.Count == 0)
			{
				return false;
			}
		}
		bool bNotWelcome = false;
		_ = SimClock.HoursPassedOfDay;
		if (a.Occupation is Journalism && (a.Occupation as Journalism).BadReviewWrittenOnRabbitHole(this))
		{
			bNotWelcome = true;
		}
		if (!IsOpen || bNotWelcome)
		{
			greyedOutTooltipCallback = () => bNotWelcome ? Localization.LocalizeString("Gameplay/Objects/RabbitHoles/EatHere:NotWelcomeFromBadReview") : Localization.LocalizeString("Gameplay/MapTags/StoreMapTag:HoverText", RestaurantTuning.OpenTime, RestaurantTuning.CloseTime);
			return false;
		}
		if (a.FamilyFunds < costPerSim)
		{
			greyedOutTooltipCallback = () => Localization.LocalizeString(a.IsFemale, "Gameplay/Objects/RabbitHoles/EatHere:CantAffordMeal", a);
			return false;
		}
		return true;
	}

	public static void GetTitleForSimPicker(List<ObjectPicker.RowInfo> selectedRows, ref string caption, ref string toolTip, int costPerSim, Restaurant target)
	{
		int num = target.GetCostForSim(Sim.ActiveActor, costPerSim);
		if (selectedRows != null)
		{
			foreach (ObjectPicker.RowInfo selectedRow in selectedRows)
			{
				if (selectedRow.Item is Sim sim && sim.Household == Household.ActiveHousehold)
				{
					num += target.GetCostForSim(sim, costPerSim);
				}
			}
		}
		caption = Localization.LocalizeString("Gameplay/Objects/RabbitHoles/RestaurantInteraction<TInteraction>:CostSoFar", num);
		toolTip = Localization.LocalizeString("Gameplay/Objects/RabbitHoles/RestaurantInteraction<TInteraction>:EatWithOthersTooltip");
	}

	public int GetCostForSim(Sim sim, int normalCost)
	{
		int result = normalCost;
		if (sim.HasTrait(TraitNames.DiscountDiner))
		{
			return 0;
		}
		if (sim.Household.RealEstateManager.FindProperty(this) != null)
		{
			return 0;
		}
		Career occupationAsCareer = sim.OccupationAsCareer;
		if (occupationAsCareer is Culinary)
		{
			int level = occupationAsCareer.CurLevel.Level;
			if (level == Culinary.kLevelToGetDiscountAtAllRestaurants || (level >= Culinary.kLevelToGetDiscountAtWork && occupationAsCareer.CareerLoc.Owner == this))
			{
				result = (int)((float)normalCost * Culinary.kChefDiscount);
			}
		}
		return result;
	}

	public int GetCostForGroup(Sim actor, int normalCost)
	{
		int num = GetCostForSim(actor, normalCost);
		GroupingSituation situationOfType = actor.GetSituationOfType<GroupingSituation>();
		if (situationOfType != null)
		{
			IEnumerable<Sim> participants = situationOfType.Participants;
			foreach (Sim item in participants)
			{
				if (item != actor && actor.Household == item.Household)
				{
					num += GetCostForSim(item, normalCost);
				}
			}
		}
		return num;
	}

	public static void ChargeBill(Sim actor, List<Sim> followers, int billAmount, string tnsText)
	{
		if (!CelebrityManager.TryModifyFundsWithCelebrityDiscount(actor, actor.LotCurrent, billAmount, forceReaction: true) && !GameUtils.IsFutureWorld())
		{
			actor.ShowTNSIfSelectable(tnsText, StyledNotification.NotificationStyle.kGameMessageNegative);
			actor.UnpaidBills += billAmount;
			if (followers != null && followers.Count > 0)
			{
				actor.BuffManager.AddElement(BuffNames.Embarrassed, Origin.FromUnpaidBills);
			}
		}
	}
}
