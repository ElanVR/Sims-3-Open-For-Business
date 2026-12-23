using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.RabbitHoles;

public class Bistro : RestaurantWithEvents, IBistro, IFieldTrippable
{
	[Persistable(false)]
	private Dictionary<ObjectGuid, ChosenEvent> mChosenEvents = new Dictionary<ObjectGuid, ChosenEvent>();

	[Persistable(false)]
	protected static List<EventRestaurant> mEvents = new List<EventRestaurant>();

	[Tunable]
	private static RabbitHoleTuningClass kRabbitHoleTuning = new RabbitHoleTuningClass();

	[Tunable]
	private static Tuning kRestaurantTuning = new Tuning();

	[Tunable]
	[TunableComment("How long (in Sim minutes) the Sims waits inside the bistro when getting food to eat outside")]
	private static float sHowLongToWaitInRabbitHoleWhenGettingFoodToEatOutside = 5f;

	[Tunable]
	[TunableComment("How much a Bartending class costs, in Simoleons")]
	private static int kClassBartendingCost = 200;

	[Tunable]
	[TunableComment("How long a Bartending class lasts, in Sim minutes")]
	private static float kClassBartendingDuration = 60f;

	[Tunable]
	[TunableComment("How much Cooking skill a sim gets per hour on a field trip")]
	private static float kFieldTripCookingIncrease = 20f;

	[Tunable]
	[TunableComment("How much Cooking skill a child gets per hour on a field trip")]
	private static float kFieldTripChildCookingIncrease = 20f;

	[TunableComment("How much careerPerformace increase per hour on a field trip")]
	[Tunable]
	private static float kFieldTripPerformanceIncrease = 20f;

	[Tunable]
	[TunableComment("How much fun a sim gains per hour on a field trip")]
	private static float kFieldTripFunIncrease = 20f;

	[Tunable]
	[TunableComment("Chance of getting nauseaus from badfood")]
	private static float kBadFieldTripFoodChance = 0.1f;

	[TunableComment("At what percentage points of the field trip should do a TNS")]
	[Tunable]
	private static float[] kFieldTripTNSPercentages = new float[2] { 0.33f, 0.66f };

	private static TNSNames[] kFieldTripTNS = new TNSNames[2]
	{
		TNSNames.BistroFieldTripOne,
		TNSNames.BistroFieldTripTwo
	};

	public override RabbitHoleTuningClass RabbitHoleTuning => kRabbitHoleTuning;

	public override Tuning RestaurantTuning => kRestaurantTuning;

	public static float HowLongToWaitInRabbitHoleWhenGettingFoodToEatOutside => sHowLongToWaitInRabbitHoleWhenGettingFoodToEatOutside;

	public override int BuffStrength => Cooking.GreatMealBuffTuning.kBuffThreshold;

	public override float BuffDuration => Cooking.GreatMealBuffTuning.kBuffDuration;

	public override int DessertBuffStrength => Cooking.AmazingMealBuffTuning.kBuffThreshold;

	public override float DessertBuffDuration => Cooking.AmazingMealBuffTuning.kBuffDuration;

	protected override Dictionary<ObjectGuid, ChosenEvent> ChosenEvents => mChosenEvents;

	protected override List<EventRestaurant> EventsList => mEvents;

	public override ResourceKey RabbitHoleMapTagIconKey => ResourceKey.CreatePNGKey("hud_icon_bistro_r2", 0u);

	public string RewardObjectMedatorName => "sculptureRewardBistroBento";

	public TNSNames FieldTripOverTnsId => TNSNames.FieldTripOverRestaurant;

	public TNSNames FieldTripRewardTnsId => TNSNames.FieldTripRewardBistro;

	public ProductVersion RewardObjectProductVersion => ProductVersion.EP4;

	public FieldTripSituation.FieldTripRewardFlag Reward => FieldTripSituation.FieldTripRewardFlag.Bistro;

	public override void OnStartupRabbitHole()
	{
		base.OnStartupRabbitHole();
		AddInteraction(EatOutside.EatOutsideSingleton);
		if (GameUtils.IsInstalled(ProductVersion.EP3))
		{
			AddInteraction(new AttendClassInRabbitHole.Definition(SkillNames.Bartending, kClassBartendingCost, kClassBartendingDuration));
		}
		if (GameUtils.IsDowntownWorld())
		{
			AddAmbientSound("rhole_bistro_table_oneshot_bp");
			AddAmbientSound("rhole_bistro_walla_loop_bp");
			AddAmbientSound("rhole_bistro_walla_oneshot_bp");
		}
		else if (GameUtils.IsFutureWorld())
		{
			AddAmbientSound("rhole_restaurant_future_lp");
			AddAmbientSound("rhole_restaurant_future_oneshot");
		}
		else
		{
			AddAmbientSound("rhole_bistro_music_loop");
			AddAmbientSound("rhole_bistro_walla_loop");
			AddAmbientSound("rhole_bistro_table_oneshot");
			AddAmbientSound("rhole_bistro_walla_oneshot");
		}
	}

	public override void OnCreation()
	{
		base.OnCreation();
		mStylizedThumbnail = new ThumbnailKey(ResourceKey.CreatePNGKey("object_rabbithole_restaurantbistro", 0u), ThumbnailSize.Medium);
	}

	public static void LoadRestaurantEvents()
	{
		RestaurantWithEvents.LoadRestaurantEvents("Bistro", mEvents);
	}

	public int OnFieldtripStart()
	{
		return -1;
	}

	public TNSNames OnFieldtripUpdate(Sim sim, int type, InteractionInstance.LoopData loopData, float totalTime, bool doTNS, bool isAdult)
	{
		float mDeltaTime = loopData.mDeltaTime;
		if (sim.SimDescription.TeenOrAbove)
		{
			sim.SkillManager.AddElement(SkillNames.Cooking);
			sim.SkillManager.AddSkillPoints(SkillNames.Cooking, mDeltaTime * kFieldTripCookingIncrease / 60f);
		}
		else
		{
			sim.SkillManager.AddElement(SkillNames.ChildCooking);
			sim.SkillManager.AddSkillPoints(SkillNames.ChildCooking, mDeltaTime * kFieldTripChildCookingIncrease / 60f);
		}
		float hour = SimClock.CurrentTime().Hour;
		if (hour > 12f && hour - mDeltaTime / 60f < 12f)
		{
			if (RandomUtil.RandomChance01(kBadFieldTripFoodChance))
			{
				sim.BuffManager.AddElement(BuffNames.Nauseous, Origin.FromRestaurant);
			}
			else
			{
				sim.BuffManager.AddElement(BuffNames.Meal, Cooking.GreatMealBuffTuning.kBuffThreshold, Cooking.GreatMealBuffTuning.kBuffDuration, Origin.FromRestaurant);
			}
		}
		return UpdateFieldTripCommon(sim, totalTime, loopData, kFieldTripFunIncrease, kFieldTripPerformanceIncrease, kFieldTripTNSPercentages, kFieldTripTNS, doTNS);
	}

	public void OnFieldtripEnd(FieldTripSituation fieldtrip, int type)
	{
	}
}
