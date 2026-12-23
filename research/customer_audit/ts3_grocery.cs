using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.RabbitHoles;

public class Grocery : RecipeShoppingRabbitHole, IGrocery, IShoppingStoreSetsQuality
{
	private delegate void ProcessObjectFunction<T>(T obj, int value) where T : GameObject;

	private sealed class SellFish : RabbitHoleInteraction<Sim, Grocery>
	{
		private sealed class Definition : InteractionDefinition<Sim, Grocery, SellFish>
		{
			public override string GetInteractionName(ref InteractionInstanceParameters parameters)
			{
				return LocalizeString("SellFish", GetValue<Fish>(parameters.Actor));
			}

			protected override bool Test(Sim a, Grocery target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return a.Inventory.ContainsTypeNotInUse(typeof(Fish), 1);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private int fishValue;

		public override string GetInteractionName()
		{
			if (fishValue == 0)
			{
				fishValue = GetValue<Fish>(Actor);
			}
			return LocalizeString("SellFish", fishValue);
		}

		protected override bool InRabbitHole()
		{
			SellObjects<Fish>(Actor);
			return true;
		}
	}

	private sealed class SellFruitsAndVegetables : RabbitHoleInteraction<Sim, Grocery>
	{
		private sealed class Definition : InteractionDefinition<Sim, Grocery, SellFruitsAndVegetables>
		{
			public override string GetInteractionName(ref InteractionInstanceParameters parameters)
			{
				return LocalizeString("SellHarvestables", GetValue<Ingredient>(parameters.Actor, Ingredient.IsFruitOrVegetable));
			}

			protected override bool Test(Sim a, Grocery target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return a.Inventory.ContainsTypeNotInUse(typeof(Ingredient), 1, Ingredient.IsFruitOrVegetable);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private int mValue;

		public override string GetInteractionName()
		{
			if (mValue == 0)
			{
				mValue = GetValue<Ingredient>(Actor, Ingredient.IsFruitOrVegetable);
			}
			return LocalizeString("SellHarvestables", mValue);
		}

		protected override bool InRabbitHole()
		{
			SellObjects<Ingredient>(Actor, Ingredient.IsFruitOrVegetable);
			return true;
		}
	}

	private sealed class BuyLottoTicket : RabbitHoleInteraction<Sim, Grocery>
	{
		private sealed class Definition : InteractionDefinition<Sim, Grocery, BuyLottoTicket>
		{
			private bool mIsWinningLotto;

			public Definition()
			{
				mIsWinningLotto = false;
			}

			public Definition(bool winningLotto)
			{
				mIsWinningLotto = winningLotto;
			}

			protected override bool Test(Sim actor, Grocery target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (mIsWinningLotto)
				{
					if (!actor.BuffManager.HasElement(BuffNames.InsiderTips))
					{
						return false;
					}
				}
				else if (actor.BuffManager.HasElement(BuffNames.InsiderTips))
				{
					return false;
				}
				float hour = SimClock.CurrentTime().Hour;
				bool flag = true;
				if (kBuyLottoStart > kBuyLottoEnd)
				{
					if (kBuyLottoEnd < hour && hour < kBuyLottoStart)
					{
						flag = false;
					}
				}
				else if (hour < kBuyLottoStart || hour > kBuyLottoEnd)
				{
					flag = false;
				}
				if (!flag)
				{
					int hours = (int)kBuyLottoStart;
					int minutes = (int)((kBuyLottoStart - (float)(int)kBuyLottoStart) * 60f);
					DateAndTime dateAndTime = new DateAndTime(hours, minutes, 0);
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("LottoNotAvailable", dateAndTime));
					return false;
				}
				if (kLottoPrice > actor.Household.FamilyFunds)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NotEnoughFund"));
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, Grocery target, InteractionObjectPair iop)
			{
				if (mIsWinningLotto)
				{
					return LocalizeString("BuyWinningLottoTicket", kLottoPrice);
				}
				return LocalizeString("BuyLottoTicket", kLottoPrice);
			}
		}

		[TunableComment("Duration in Sim Minutes that a Sim takes to buy a lotto ticket")]
		[Tunable]
		private static float kDurationToBuyLotto = 30f;

		[TunableComment("Buy Lotto period start")]
		[Tunable]
		private static float kBuyLottoStart = 20f;

		[Tunable]
		[TunableComment("Buy Lotto period end")]
		private static float kBuyLottoEnd = 18f;

		[TunableComment("Lotto ticket price")]
		[Tunable]
		private static int kLottoPrice = 10;

		private uint mLoopingAudio;

		public static readonly InteractionDefinition BuyLottoSingleton = new Definition(winningLotto: false);

		public static readonly InteractionDefinition BuyWinningLottoSingleton = new Definition(winningLotto: true);

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kDurationToBuyLotto, showCompletionTime: false, selectable: false, visibleProgress: true);
			Stages = new List<Stage>(new Stage[1] { timedStage });
			base.ConfigureInteraction();
		}

		protected override bool InRabbitHole()
		{
			BeginCommodityUpdates();
			mLoopingAudio = Audio.StartObjectSound(Target.ObjectId, "rhole_city_hall_future_lp", loop: true);
			StartStages();
			bool flag = DoLoop(ExitReason.Default);
			EndCommodityUpdates(flag);
			if (mLoopingAudio != 0)
			{
				Audio.StopObjectSound(Target.ObjectId, mLoopingAudio);
				mLoopingAudio = 0u;
			}
			if (flag)
			{
				Actor.Household.ModifyFamilyFunds(-kLottoPrice);
				Actor.BuyLottoTicket();
				Audio.StartObjectSound(Target.ObjectId, "rhole_grocery_oneshot", loop: false);
			}
			return true;
		}

		public override void Cleanup()
		{
			if (mLoopingAudio != 0)
			{
				Audio.StopObjectSound(Target.ObjectId, mLoopingAudio);
				mLoopingAudio = 0u;
			}
			base.Cleanup();
		}
	}

	private const string sLocalizationKey = "Gameplay/Objects/RabbitHoles/ShoppingRabbitHole/Grocery";

	public static Dictionary<string, List<StoreItem>> mItemDictionary = new Dictionary<string, List<StoreItem>>();

	public static Dictionary<IngredientData, StoreItem> mRecipeIngredientMap = new Dictionary<IngredientData, StoreItem>();

	public static List<StoreItem> NectarRegisterList = new List<StoreItem>();

	private static string mDataTabName = "Grocery";

	private EventListener mOnSeasonTransitionEvent;

	[Tunable]
	private static RabbitHoleTuningClass kRabbitHoleTuning = new RabbitHoleTuningClass();

	[Tunable]
	private static Tuning kShoppingTuning = new Tuning();

	[TunableComment("Price modifier to apply to items you sell back to the store. moneyback = curValue * kSellbackPriceModifier")]
	[Tunable]
	private static float kSellBackPriceModifier = 1.5f;

	[Tunable]
	[TunableComment("How much a Fishing class costs, in Simoleons")]
	private static int kClassFishingCost = 300;

	[TunableComment("How much a Fishing class lasts, in Sim minutes")]
	[Tunable]
	private static float kClassFishingDuration = 120f;

	[Tunable]
	[TunableComment("Quality to assign to created ingredients bought at the store.")]
	private static Quality kQualityOfPurchesdIngredients = Quality.Neutral;

	[Tunable]
	[TunableComment("Tuning for the Vampire Raid interaction.")]
	private static RaidRabbitHoleTuningClass kRaidRabbitHoleTuning = new RaidRabbitHoleTuningClass();

	public override Dictionary<string, List<StoreItem>> ItemDictionary => mItemDictionary;

	public override Dictionary<IngredientData, StoreItem> RecipeIngredientMap => mRecipeIngredientMap;

	public override string DataTableName => mDataTabName;

	public override string StoreName => Localization.LocalizeString("CatalogObjects/Name:Grocery");

	public override RabbitHoleTuningClass RabbitHoleTuning => kRabbitHoleTuning;

	public override Tuning TuningShopping => kShoppingTuning;

	public RaidRabbitHoleTuningClass RaidRabbitHoleTuning => kRaidRabbitHoleTuning;

	public Quality QualityOfIngredients => kQualityOfPurchesdIngredients;

	public override ResourceKey RabbitHoleMapTagIconKey => ResourceKey.CreatePNGKey("hud_icon_grocery_r2", 0u);

	private static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Objects/RabbitHoles/ShoppingRabbitHole/Grocery:" + name, parameters);
	}

	private static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, "Gameplay/Objects/RabbitHoles/ShoppingRabbitHole/Grocery:" + name, parameters);
	}

	public Grocery()
		: base(RabbitHoleType.Grocery)
	{
		RabbitHoleProxy = this;
	}

	public override void OnPick(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
		Tutorialette.TriggerLesson(Lessons.Groceries, null);
		base.OnPick(eventArgs, gameObjectHit);
	}

	public override void OnStartupShoppingRabbitHole()
	{
		RemoveInteractionByType(ShopInRabbitHole.Singleton);
		AddInteractionToFront(ShopByRecipe.Singleton);
		AddInteraction(SellFish.Singleton);
		AddInteraction(SellFruitsAndVegetables.Singleton);
		AddInteraction(new AttendClassInRabbitHole.Definition(SkillNames.Fishing, kClassFishingCost, kClassFishingDuration));
		AddInteraction(BuyLottoTicket.BuyLottoSingleton);
		AddInteraction(BuyLottoTicket.BuyWinningLottoSingleton);
		if (GameUtils.IsInstalled(ProductVersion.EP3 | ProductVersion.EP7))
		{
			AddInteraction(new RaidRabbitHole.Definition(RaidRabbitHoleTuning));
		}
		if (SeasonsManager.Enabled)
		{
			mOnSeasonTransitionEvent = EventTracker.AddListener(EventTypeId.kSeasonTransition, OnSeasonTransitioned);
		}
		Career staticCareer = CareerManager.GetStaticCareer(OccupationNames.PTGroceryStoreClerk);
		CareerLocations.Add((ulong)staticCareer.Guid, new CareerLocation(this, staticCareer));
		AddAmbientSound("rhole_grocery_loop");
		AddAmbientSound("rhole_grocery_oneshot");
	}

	public override void Dispose()
	{
		if (mOnSeasonTransitionEvent != null)
		{
			EventTracker.RemoveListener(mOnSeasonTransitionEvent);
			mOnSeasonTransitionEvent = null;
		}
		base.Dispose();
	}

	public static ObjectGuid CreateIngredient(object customData, ref Simulator.ObjectInitParameters initData, Quality quality)
	{
		IngredientData data = (IngredientData)customData;
		return Ingredient.CreateID(data, quality, ref initData);
	}

	public static void ProcessIngredient(object customData, IGameObject item)
	{
	}

	public static void LoadData()
	{
		ShoppingRabbitHole.CreateItemDictionary(mDataTabName, mItemDictionary);
		if (GameUtils.IsInstalled(ProductVersion.EP4))
		{
			Flowers.CreateStoreItems(mItemDictionary);
		}
		FireworksBundle.LoadFireworkBundleData(mItemDictionary);
		LoadIngredientData();
	}

	public static void LoadIngredientData()
	{
		StoreItem storeItem = null;
		Dictionary<string, List<StoreItem>> dictionary = null;
		dictionary = new Dictionary<string, List<StoreItem>>();
		foreach (IngredientData ingredientData in IngredientData.IngredientDataList)
		{
			if (ingredientData.IsAbstract || (!ingredientData.CanBuyFromStore && !ingredientData.CanBuyFromNectarRegister) || !GameUtils.IsInstalled(ingredientData.RequiredCodeVersion) || !GameUtils.IsInstalled(ingredientData.RequiredDataVersion))
			{
				continue;
			}
			List<WorldName> list = null;
			if (ingredientData.mRequiredWorld != WorldName.Undefined)
			{
				list = new List<WorldName>();
				list.Add(ingredientData.mRequiredWorld);
			}
			ThumbnailKey thumbnailKey = ingredientData.GetThumbnailKey();
			float num = ingredientData.Price;
			if (!string.IsNullOrEmpty(ingredientData.PlantName))
			{
				num *= HarvestPlant.CostMultiplierForPlantables[(int)kQualityOfPurchesdIngredients];
			}
			storeItem = new StoreItem(ingredientData.Name, num, ingredientData, thumbnailKey, GenerateUIStoreItemID(ingredientData), CreateIngredient, ProcessIngredient, list);
			if (ingredientData.CanBuyFromStore)
			{
				List<StoreItem> list2 = null;
				string uiTab = ingredientData.UiTab;
				if (!dictionary.ContainsKey(uiTab))
				{
					list2 = new List<StoreItem>();
					dictionary.Add(uiTab, list2);
				}
				else
				{
					list2 = dictionary[uiTab];
				}
				list2.Add(storeItem);
				if (!mRecipeIngredientMap.ContainsKey(ingredientData))
				{
					mRecipeIngredientMap.Add(ingredientData, storeItem);
				}
			}
			if (ingredientData.CanBuyFromNectarRegister && !NectarRegisterList.Contains(storeItem))
			{
				NectarRegisterList.Add(storeItem);
			}
		}
		foreach (KeyValuePair<string, List<StoreItem>> item in dictionary)
		{
			string key = item.Key;
			List<StoreItem> value = item.Value;
			if (key != null && !mItemDictionary.ContainsKey(key))
			{
				mItemDictionary.Add(key, value);
			}
			if (!mItemDictionary.ContainsKey("All"))
			{
				continue;
			}
			List<StoreItem> list3 = mItemDictionary["All"];
			foreach (StoreItem item2 in value)
			{
				bool flag = false;
				foreach (StoreItem item3 in list3)
				{
					if (item3.StoreUIItemID == item2.StoreUIItemID)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list3.Add(item2);
				}
			}
		}
	}

	private static string GenerateUIStoreItemID(IngredientData data)
	{
		return "Ingredient_" + data.Key;
	}

	public static void Shutdown()
	{
		mItemDictionary.Clear();
		mRecipeIngredientMap.Clear();
		NectarRegisterList.Clear();
		FireworksBundle.CleanupFireworksBundleData();
	}

	private ListenerAction OnSeasonTransitioned(Event e)
	{
		if (SeasonsManager.Enabled && e is SeasonTransitionEvent { CurrentSeason: Season.Summer })
		{
			NotificationSystem.Show(TNSNames.FireworksBundlesOnSale);
		}
		return ListenerAction.Keep;
	}

	private static int GetValue<T>(IActor actor) where T : GameObject
	{
		return GetValue<T>(actor, null);
	}

	private static int GetValue<T>(IActor actor, ItemTestFunction test) where T : GameObject
	{
		return GetValueAndSell<T>(actor, test, shouldSell: false);
	}

	private static void SellObjects<T>(IActor actor) where T : GameObject
	{
		SellObjects<T>(actor, null);
	}

	private static void SellObjects<T>(IActor actor, ItemTestFunction test) where T : GameObject
	{
		GetValueAndSell<T>(actor, test, shouldSell: true);
	}

	private static int GetValueAndSell<T>(IActor actor, ItemTestFunction test, bool shouldSell) where T : GameObject
	{
		if (shouldSell)
		{
			return ProcessObjects(actor, actor.Inventory.FindAll<T>(checkInUse: true, test), (T obj, int value) =>
			{
				obj.SellBase(value);
			});
		}
		return ProcessObjects(actor, actor.Inventory.FindAll<T>(checkInUse: true, test), null);
	}

	private static int ProcessObjects<T>(IActor actor, IEnumerable<T> items, ProcessObjectFunction<T> process) where T : GameObject
	{
		int num = 0;
		bool flag = actor.TraitManager.HasElement(TraitNames.SuaveSeller);
		foreach (T item in items)
		{
			T current = item;
			int num2 = (int)((float)current.Value * kSellBackPriceModifier);
			if (flag)
			{
				num2 += Math.Max(1, (int)((float)num2 * (TraitTuning.SuaveSellerSellMultiplierStore - 1f)));
			}
			process?.Invoke(current, num2);
			num += num2;
		}
		return num;
	}

	public override List<ISellableUIItem> CreateSellableObjectsList(Sim customer)
	{
		return CreateSellableUIItemList(customer);
	}

	public static List<ISellableUIItem> CreateSellableUIItemList(Sim customer)
	{
		List<ISellableUIItem> sellList = new List<ISellableUIItem>();
		List<Ingredient> items = customer.Inventory.FindAll<Ingredient>(checkInUse: true);
		ProcessObjects(customer, items, (Ingredient ingredient, int value) =>
		{
			if (ingredient.Data != null)
			{
				switch (ingredient.Key)
				{
				default:
					sellList.Add(new SellableUIItem(ingredient, ingredient.Key, value));
					break;
				case "horseGranola":
					break;
				case "horseFertilizer":
					break;
				case "unicornFertilizer":
					break;
				}
			}
		});
		return sellList;
	}

	public static List<ISellableUIItem> CreateSellableGroceriesList(Sim customer)
	{
		List<ISellableUIItem> sellList = new List<ISellableUIItem>();
		if (customer.Household != null && customer.Household.SharedFridgeInventory != null && customer.Household.SharedFridgeInventory.Inventory != null)
		{
			ProcessObjects(customer, customer.Household.SharedFridgeInventory.Inventory.FindAll<Ingredient>(checkInUse: true), (Ingredient ingredient, int value) =>
			{
				sellList.Add(new SellableUIItem(ingredient, ingredient.Key, value));
			});
		}
		return sellList;
	}

	public override bool SimHasItemsToSell(Sim customer)
	{
		Ingredient ingredient = customer.Inventory.Find<Ingredient>();
		return ingredient != null;
	}

	public override InteractionDefinition GetShoppingInteraction()
	{
		return ShopByRecipe.Singleton;
	}
}
