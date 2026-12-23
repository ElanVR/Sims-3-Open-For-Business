using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Alchemy;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.FoodObjects;

public class Ingredient : GameObject, ICarryable, IBaseCarryable, IHasRouteRadius, IAlchemyIngredient, IOmniPlantFeedable, IFishBait, IHarvestable, IComparable, ITreasureSpawnableObject, IDataDrivenObject, IPlaySpecialAcquisitionBehavior, ICraft, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private const string kMedatorName = "Ingredient";

	private const uint kFootprintHash = 3787698046u;

	private const uint kIngredientKey = 101492817u;

	private const uint kExportGuidIsOnSpawner = 148568118u;

	private const uint kExportGuidHasBeenCollected = 149282420u;

	public static Dictionary<Quality, int> QualityToIngredientPointMap;

	protected string mIngredientKey;

	public IngredientData Data;

	public bool IsFresh;

	private bool mIsOnSpawner;

	private bool mHasBeenCollected;

	private Quality mQuality = Quality.Neutral;

	private VisualEffect mMushroomVfx;

	[Tunable]
	[TunableComment("Number of Sim days that a Sim's life is extended by for each Life Fruit they eat.")]
	private static float kLifeFruitEatenLifetimeExtensionDays;

	[TunableComment("modification to hunger when horse eating a carrot")]
	[Tunable]
	public static float kEatingCarrotMod;

	[TunableComment("modification to scoring advertising for eatting a carrot for horses")]
	[Tunable]
	public static float kEatingCarrotScoringMod;

	[TunableComment("Range:  0.0 - 1.0  Description: Chance of pet getting aditional days added to their age from eating gourmet food.")]
	[Tunable]
	private static float kAddedLifeFromGourmetFoodChance;

	[TunableComment("Maximum number of aditional days pets get added to their age from eating gourmet food. Will give pet (%quality * maxDays) more days to their current age.")]
	[Tunable]
	private static float kAddedLifeDaysFromGourmetFood;

	public virtual CraftType CraftType => CraftType.Fruit;

	public string Key => mIngredientKey;

	public bool IsSeed => PlantHelper.IsSeed(this);

	public virtual bool IsEdible => Data.IsEdible;

	public virtual bool IsLiveBait => false;

	public string ModelName => Data.ModelName;

	public string IngredientKey => mIngredientKey;

	public ProductVersion RequiredProductVersion => Data.RequiredCodeVersion;

	public float CarryRouteToObjectRadius => 0.7f;

	public virtual string CarryModelName => "harvestable";

	public bool HasBeenCollected => mHasBeenCollected;

	public bool IsOnSpawner
	{
		get
		{
			return mIsOnSpawner;
		}
		set
		{
			mIsOnSpawner = value;
		}
	}

	public string IngredientTypeName => Data.Key;

	public virtual AlchemyRecipe.AlchemyIngredientType AlchemyIngredientType => AlchemyRecipe.AlchemyIngredientType.Ingredient;

	public override string CatalogName => GetLocalizedName();

	public override int Cost
	{
		get
		{
			if (Data == null)
			{
				return 0;
			}
			float num = Data.Price;
			PlantableComponent plantable = Plantable;
			if (plantable != null)
			{
				float qualityLevel = plantable.QualityLevel;
				Quality quality = Plant.GetQuality(qualityLevel);
				float num2 = HarvestPlant.CostMultiplierForPlantables[(int)(quality - 1)];
				num *= num2;
			}
			else if (Key == "Honey" || Key == "BeesWax")
			{
				float num3 = HarvestPlant.CostMultiplierForPlantables[(int)(mQuality - 1)];
				num *= num3;
			}
			return (int)num;
		}
	}

	public void SetQuality(Quality quality)
	{
		mQuality = quality;
	}

	public virtual Quality GetQuality()
	{
		Quality quality = mQuality;
		if (Plantable != null)
		{
			quality = Plant.GetQuality(Plantable.QualityLevel);
		}
		return quality;
	}

	static Ingredient()
	{
		QualityToIngredientPointMap = new Dictionary<Quality, int>();
		kLifeFruitEatenLifetimeExtensionDays = 1f;
		kEatingCarrotMod = 1.2f;
		kEatingCarrotScoringMod = 1.2f;
		kAddedLifeFromGourmetFoodChance = 0.25f;
		kAddedLifeDaysFromGourmetFood = 2f;
		QualityToIngredientPointMap.Add(Quality.Horrifying, -50);
		QualityToIngredientPointMap.Add(Quality.Putrid, -25);
		QualityToIngredientPointMap.Add(Quality.Foul, -15);
		QualityToIngredientPointMap.Add(Quality.Bad, -5);
		QualityToIngredientPointMap.Add(Quality.Neutral, 0);
		QualityToIngredientPointMap.Add(Quality.Nice, 5);
		QualityToIngredientPointMap.Add(Quality.VeryNice, 10);
		QualityToIngredientPointMap.Add(Quality.Great, 15);
		QualityToIngredientPointMap.Add(Quality.Excellent, 20);
		QualityToIngredientPointMap.Add(Quality.Outstanding, 25);
		QualityToIngredientPointMap.Add(Quality.Perfect, 30);
	}

	private void LoadData()
	{
		if (mIngredientKey != null)
		{
			IngredientData.NameToDataMap.TryGetValue(mIngredientKey, out Data);
		}
	}

	protected virtual bool ShouldDeleteDuringPostLoadFixup()
	{
		if (Data != null)
		{
			return !IngredientData.NameToDataMap.ContainsKey(Data.Key);
		}
		return true;
	}

	public override void OnLoad()
	{
		base.OnLoad();
		LoadData();
		if (ShouldDeleteDuringPostLoadFixup())
		{
			GameObject.RegisterForDeletePostWorldLoad(this);
		}
	}

	protected virtual List<Type> GetValidInventories()
	{
		return new List<Type>(new Type[6]
		{
			typeof(Sim),
			typeof(SharedFridgeInventory),
			typeof(TrashcanOutside),
			typeof(Mailbox),
			typeof(INectarMaker),
			typeof(IBarAdvanced)
		});
	}

	protected virtual void AddItemComponent()
	{
		AddComponent<IngredientItemComponent>(new object[1] { GetValidInventories() });
	}

	public void StartMushroomVFX()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP7) && Data != null && Data.PlantName == "Spotlight Mushrooms" && mMushroomVfx == null)
		{
			mMushroomVfx = VisualEffect.Create("ep7EnvMushroomLight_main");
			mMushroomVfx.ParentTo(this, Slot.FXJoint_0);
			mMushroomVfx.Start();
		}
	}

	public void StopMushroomVFX()
	{
		if (mMushroomVfx != null)
		{
			mMushroomVfx.Stop();
			mMushroomVfx.Dispose();
			mMushroomVfx = null;
		}
	}

	public override void OnStartup()
	{
		base.OnStartup();
		Simulator.ObjectInitParameters objectInitParameters = Simulator.GetObjectInitParameters(ObjectId);
		bool trySetModelToDefault = objectInitParameters != null;
		IngredientInitParameters ingredientInitParameters = objectInitParameters as IngredientInitParameters;
		if (ingredientInitParameters != null)
		{
			mIngredientKey = (Data = ingredientInitParameters.IngredientData).Key;
		}
		AddItemComponent();
		PostConfiguration(trySetModelToDefault, onImport: false);
		if (Data != null && !string.IsNullOrEmpty(Data.PlantName))
		{
			Quality quality;
			bool flag;
			PlayerDisclosure playerDisclosure;
			if (ingredientInitParameters != null)
			{
				quality = ingredientInitParameters.PlantableQuality;
				flag = ingredientInitParameters.IsSeed;
				playerDisclosure = ingredientInitParameters.PlayerKnowledgeOfPlantableType;
			}
			else if (Plantable != null)
			{
				quality = Plant.GetQuality(Plantable.QualityLevel);
				flag = Plantable.IsSeed;
				playerDisclosure = Plantable.PlayerKnowledgeOfPlantableType;
			}
			else
			{
				quality = Quality.Neutral;
				flag = false;
				playerDisclosure = PlayerDisclosure.Exposed;
			}
			AddComponent<PlantableComponent>(new object[4] { Data.PlantName, quality, flag, playerDisclosure });
		}
		if (InInventory)
		{
			mIsOnSpawner = false;
		}
		else
		{
			StartMushroomVFX();
		}
	}

	public override void Dispose()
	{
		if (mMushroomVfx != null)
		{
			mMushroomVfx.Stop(VisualEffect.TransitionType.HardTransition);
			mMushroomVfx.Dispose();
			mMushroomVfx = null;
		}
		base.Dispose();
	}

	protected virtual void PostConfiguration(bool trySetModelToDefault, bool onImport)
	{
		if (Data != null)
		{
			if (trySetModelToDefault && !string.IsNullOrEmpty(Data.ModelName))
			{
				ParserFunctions.ParseModelGeoStateMaterialNames(Data.ModelName, out var modelName, out var _, out var materialName);
				SetModel(modelName, Data.RequiredDataVersion);
				if (materialName != null)
				{
					SetMaterial(materialName);
				}
			}
			if (Data.FertilizerValue != float.MinValue && Data.FertilizerDays > 0)
			{
				if (onImport)
				{
					AddComponentFromImport<FertilizerComponent>(new object[2] { Data.FertilizerValue, Data.FertilizerDays });
				}
				else
				{
					AddComponent<FertilizerComponent>(new object[2] { Data.FertilizerValue, Data.FertilizerDays });
				}
			}
		}
		if (IsDirectlyEdible())
		{
			AddInteraction(TraitFunctions.PyromaniacTransmogrifyFruit.Singleton);
			AddInteraction(Eat.Singleton);
			AddInventoryInteraction(Eat.Singleton);
			AddInventoryInteraction(TraitFunctions.PyromaniacTransmogrifyFruit.Singleton);
		}
		if (Data != null)
		{
			AddInteraction(EatRaw.Singleton);
			AddInventoryInteraction(EatRaw.Singleton);
			AddInteraction(EatHarvestablePet.Singleton);
			AddInteraction(PetGuardSitutation.GuardObject.Singleton);
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddInteraction(MagicWand.CastConvert.Singleton);
				AddInventoryInteraction(MagicWand.CastConvert.Singleton);
			}
			if (GameUtils.IsInstalled(ProductVersion.EP9))
			{
				AddInteraction(GeneSplicingExperiment.Singleton);
				AddInventoryInteraction(GeneSplicingExperiment.Singleton);
				AddInteraction(HorticultureExperiment.Singleton);
				AddInventoryInteraction(HorticultureExperiment.Singleton);
			}
		}
	}

	public static Ingredient Create(IngredientData data)
	{
		return Create(data, Quality.Neutral, isSeed: false, isMushroom: false, PlayerDisclosure.Exposed);
	}

	public static Ingredient Create(IngredientData data, Quality quality, bool isSeed, PlayerDisclosure playerKnowledgeOfPlantableType)
	{
		return Create(data, quality, isSeed, isMushroom: false, playerKnowledgeOfPlantableType);
	}

	public static Ingredient Create(IngredientData data, Quality quality, bool isSeed, bool isMushroom, PlayerDisclosure playerKnowledgeOfPlantableType)
	{
		if (data.IsAbstract)
		{
			return null;
		}
		if (ItemTypes.IsOfType(data.Key, "Fish"))
		{
			ParserFunctions.TryParseEnum(data.Key, out var value, FishType.None, ignoreCase: true);
			if (value == FishType.None)
			{
				return null;
			}
			FishInitParameters initData = new FishInitParameters(value);
			return GlobalFunctions.CreateObject("Fish", Vector3.Origin, 0, Vector3.UnitZ, null, initData) as Ingredient;
		}
		IngredientInitParameters initData2 = new IngredientInitParameters(data, quality, isSeed, isMushroom, playerKnowledgeOfPlantableType);
		return GlobalFunctions.CreateObject((data.MedatorName.Length > 0) ? data.MedatorName : "Ingredient", data.RequiredCodeVersion, Vector3.Origin, 0, Vector3.UnitZ, null, initData2) as Ingredient;
	}

	private static string GetMedatorNameFromKey(string key)
	{
		return key switch
		{
			"Flame Fruit" => "FlameFruit", 
			"Lifefruit" => "LifeFruit", 
			"VampireFruit" => "VampireFruit", 
			"horseFertilizer" => "horseFertilizer", 
			"unicornFertilizer" => "unicornFertilizer", 
			"Honey" => "honeyObject", 
			"Pumpkin" => "Pumpkin", 
			"Kelp" => "KelpIngredient", 
			_ => "Ingredient", 
		};
	}

	public static ObjectGuid CreateID(IngredientData data, ref Simulator.ObjectInitParameters initData)
	{
		return CreateID(data, Quality.Neutral, ref initData);
	}

	public static ObjectGuid CreateID(IngredientData data, Quality quality, ref Simulator.ObjectInitParameters initData)
	{
		if (data.IsAbstract)
		{
			return default;
		}
		if (ItemTypes.IsOfType(data.Key, "Fish"))
		{
			ParserFunctions.TryParseEnum(data.Key, out var value, FishType.None, ignoreCase: true);
			if (value == FishType.None)
			{
				return default;
			}
			initData = new FishInitParameters(value);
			return GlobalFunctions.CreateObjectOutOfWorld("Fish", null, initData)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
		}
		initData = new IngredientInitParameters(data, quality, isSeed: false, isMushroom: false, PlayerDisclosure.Exposed);
		return GlobalFunctions.CreateObjectOutOfWorld((data.MedatorName.Length > 0) ? data.MedatorName : "Ingredient", data.RequiredCodeVersion, null, initData)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		writer.WriteString(101492817u, mIngredientKey);
		writer.WriteBool(148568118u, mIsOnSpawner);
		writer.WriteBool(149282420u, mHasBeenCollected);
		return result;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool flag = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadString(101492817u, out mIngredientKey, "");
		reader.ReadBool(148568118u, out mIsOnSpawner, defaultValue: false);
		reader.ReadBool(149282420u, out mHasBeenCollected, defaultValue: false);
		LoadData();
		PostConfiguration(trySetModelToDefault: false, onImport: true);
		if (flag && Data != null && !string.IsNullOrEmpty(Data.PlantName) && AddComponentFromImport<PlantableComponent>(new object[4]
		{
			Data.PlantName,
			Quality.Neutral,
			false,
			PlayerDisclosure.Exposed
		}))
		{
			PlantableComponent plantable = Plantable;
			if (plantable != null)
			{
				plantable.OnStartup();
				flag = plantable.ImportContent(resKeyTable, objIdTable, reader);
			}
		}
		if (Parent is Plant)
		{
			SetGeometryState("plantHarvest");
		}
		if (Data == null)
		{
			flag = false;
		}
		return flag;
	}

	public bool IsDataValid()
	{
		if (mIngredientKey == null || Data == null)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(Data.PlantName) && Plantable == null)
		{
			return false;
		}
		return true;
	}

	public GameObject GetObjectToDeleteOnInvalidData()
	{
		GameObject gameObject = Parent as Plant;
		if (gameObject != null)
		{
			return gameObject;
		}
		return this;
	}

	public virtual bool IsFeedable()
	{
		return !PlantHelper.IsSeed(this);
	}

	public virtual IGameObject CloneForOmniPlant()
	{
		IGameObject gameObject = Copy();
		gameObject.SetGeometryState("plantHarvest");
		return gameObject;
	}

	public void OnTreasureCollected(Sim s, bool playCollectionBehavior)
	{
		if (playCollectionBehavior)
		{
			PlayAcquisitionBehavior(s);
		}
		mHasBeenCollected = true;
	}

	public void PlayAcquisitionBehavior(Sim actor)
	{
		string message = Localization.LocalizeString(actor.IsFemale, "Gameplay/Objects/Gardening/SeedSpawnerRarity:IngredientCollectedTNS", actor, this);
		actor.ShowTNSAndPlayStingIfSelectable(message, StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, actor.ObjectId, "sting_treasure_med");
	}

	public bool IsMatchingCut(string cutName)
	{
		return false;
	}

	public int CompareTo(object obj)
	{
		if (obj is Ingredient ingredient && mIngredientKey != null)
		{
			return mIngredientKey.CompareTo(ingredient.mIngredientKey);
		}
		return -1;
	}

	public virtual CookedIngredient ConvertToCookedIngredient()
	{
		return new CookedIngredient(this);
	}

	public bool IsDirectlyEdible()
	{
		if (Data != null)
		{
			if (!ItemTypes.IsOfType(Data.Key, "Fruit"))
			{
				return ItemTypes.IsOfType(Data.Key, "Vegetable");
			}
			return true;
		}
		return false;
	}

	private void HideIngredient(StateMachineClient smc, IEvent evt)
	{
		SetHiddenFlags(HiddenFlags.Model);
	}

	public static bool IsFruitOrVegetable(IGameObject obj, object customData)
	{
		if (obj is Ingredient ingredient)
		{
			if (ingredient.IsDirectlyEdible())
			{
				if (ingredient.Plantable != null)
				{
					return !ingredient.Plantable.IsSeed;
				}
				return true;
			}
			return false;
		}
		return false;
	}

	public static bool EatIngredientTest(Ingredient ingredient, Sim sim, bool autonomous)
	{
		if (!ingredient.IsEdible)
		{
			return false;
		}
		if (ingredient.InUse)
		{
			return false;
		}
		if (PlantHelper.IsSeed(ingredient))
		{
			return false;
		}
		if (autonomous)
		{
			if (sim.SimDescription.IsRobot)
			{
				return false;
			}
			if (sim.SimDescription.IsVampire)
			{
				return ingredient is VampireFruit;
			}
			if (sim.SimDescription.IsImaginaryFriend)
			{
				return true;
			}
			PlantDefinition plantDefinition = PlantHelper.GetPlantDefinition(ingredient);
			if (plantDefinition != null && plantDefinition.Rarity == PlantRarity.Special && !sim.BuffManager.HasElement(BuffNames.Starving))
			{
				return false;
			}
		}
		return true;
	}

	public static StateMachineClient GetDrinkIngredientSMC(IActor actor, IGameObject ingredient)
	{
		StateMachineClient stateMachineClient = StateMachineClient.Acquire(actor, "DrinkIngredient");
		bool flag = false;
		IGameObject gameObject = null;
		bool flag2 = false;
		if (actor.Posture != null)
		{
			gameObject = actor.Posture.Container;
			flag = actor.Posture.Satisfies(CommodityKind.Sitting, gameObject);
			flag2 = gameObject is IChairBarStool;
		}
		stateMachineClient.SetActor("x", actor);
		stateMachineClient.SetActor("ingredient", ingredient);
		stateMachineClient.SetActor("seat", flag ? gameObject : null);
		stateMachineClient.SetParameter("standing", actor.Posture.Satisfies(CommodityKind.Standing, actor.Posture.Container));
		stateMachineClient.SetParameter("diningChair", flag && !flag2);
		stateMachineClient.SetParameter("barStool", flag && flag2);
		string paramValue = "";
		if (actor.Posture is SittingPosture sittingPosture)
		{
			paramValue = sittingPosture.Part.Target.IKSuffix;
		}
		stateMachineClient.SetParameter("sitTemplateSuffix", paramValue);
		return stateMachineClient;
	}

	public static StateMachineClient GetEatIngredientSMC(IActor actor, IGameObject ingredient)
	{
		StateMachineClient stateMachineClient = StateMachineClient.Acquire(actor, "EatIngredient");
		bool flag = false;
		IGameObject gameObject = null;
		bool flag2 = false;
		if (actor.Posture != null)
		{
			gameObject = actor.Posture.Container;
			flag = actor.Posture.Satisfies(CommodityKind.Sitting, gameObject);
			flag2 = gameObject is IChairBarStool;
		}
		stateMachineClient.SetActor("x", actor);
		stateMachineClient.SetActor("ingredient", ingredient);
		stateMachineClient.SetActor("seat", flag ? gameObject : null);
		stateMachineClient.SetParameter("standing", actor.Posture.Satisfies(CommodityKind.Standing, actor.Posture.Container));
		stateMachineClient.SetParameter("diningChair", flag && !flag2);
		stateMachineClient.SetParameter("barStool", flag && flag2);
		string paramValue = "";
		if (actor.Posture is SittingPosture sittingPosture)
		{
			paramValue = sittingPosture.Part.Target.IKSuffix;
		}
		stateMachineClient.SetParameter("sitTemplateSuffix", paramValue);
		return stateMachineClient;
	}

	private static void PostEatIngredient(Sim sim, Ingredient ingredient)
	{
		sim.BuffManager.RemoveElement(BuffNames.MintyBreath);
		if (ingredient == null || ingredient.Data == null)
		{
			return;
		}
		switch (ingredient.Data.Key)
		{
		case "Watermelon":
			if (sim.SimDescription.IsPregnant)
			{
				sim.SimDescription.Pregnancy.IncreaseFemaleChance();
			}
			break;
		case "Apple":
			if (sim.SimDescription.IsPregnant)
			{
				sim.SimDescription.Pregnancy.IncreaseMaleChance();
			}
			break;
		case "Garlic":
			if (sim.SimDescription.IsVampire)
			{
				OccultVampire.GarlicEffects(sim, Origin.FromEatingGarlic);
			}
			break;
		case "Lifefruit":
			EventTracker.SendEvent(EventTypeId.kAteLifefruit, sim);
			LifeFruitEatEffects(sim);
			break;
		case "VampireFruit":
			VampireFruit.EatEffects(sim, ingredient.GetQuality());
			break;
		case "Ghost Chili":
			EventTracker.SendEvent(EventTypeId.kEatAGhostChili, sim);
			break;
		case "KonaBean":
		case "BlackBean":
		case "ElderSwan":
		case "ExpensiveBerry":
		case "MauiBean":
			sim.BuffManager.AddElement(BuffNames.CoffeeBreath, Origin.FromEatingCoffeeBean);
			break;
		}
		if (ingredient.Data.PostIngestionBuff != BuffNames.Undefined)
		{
			sim.BuffManager.AddElement(ingredient.Data.PostIngestionBuff, ingredient.Data.PostIngestionBuffOrigin);
		}
		ingredient.StopMushroomVFX();
	}

	public static void LifeFruitEatEffects(Sim sim)
	{
		AgingManager.Singleton.CancelAgingAlarmsForSim(sim);
		if (sim.SimDescription.Elder)
		{
			sim.SimDescription.AgingState.ExtendElderLifeSpan(kLifeFruitEatenLifetimeExtensionDays);
		}
		else
		{
			sim.SimDescription.AgingState.ExtendAgingState(kLifeFruitEatenLifetimeExtensionDays);
		}
		string message = Localization.LocalizeString(sim.IsFemale, "Gameplay/Excel/Ingredients/Data:LifefruitTNS", sim);
		sim.ShowTNSIfSelectable(message, StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, sim.ObjectId);
		((HudModel)Sims3.UI.Responder.Instance.HudModel)?.OnSimAgeChanged(sim.ObjectId);
	}

	public static void EatIngredientInHand(InteractionInstance ii)
	{
		Sim instanceActor = ii.InstanceActor;
		Ingredient ingredient = ii.Target as Ingredient;
		ii.mCurrentStateMachine = GetEatIngredientSMC(instanceActor, ingredient);
		ii.AddMotiveArrow(CommodityKind.Hunger, isPositive: true);
		ii.BeginCommodityUpdates();
		ingredient.PreEatIngredient(instanceActor, out var isSufficientlyFullForStuffed);
		ii.mCurrentStateMachine.AddOneShotScriptEventHandler(100u, ingredient.HideIngredient);
		ii.mCurrentStateMachine.EnterState("x", "Enter");
		ii.mCurrentStateMachine.RequestState("x", "Eat");
		ii.mCurrentStateMachine.RequestState("x", "Exit");
		ingredient.PostEatIngredient(instanceActor, isSufficientlyFullForStuffed);
		ii.EndCommodityUpdates(succeeded: true);
		if (instanceActor.HasTrait(TraitNames.Pyromaniac) && ingredient.Key == "Flame Fruit")
		{
			instanceActor.Motives.ChangeValue(CommodityKind.Energy, TraitTuning.PyromaniacTraitEnergyGainFromFlameFruit);
			instanceActor.Motives.ChangeValue(CommodityKind.Fun, TraitTuning.PyromaniacTraitFunGainFromFlameFruit);
		}
		if (ingredient is Herb)
		{
			(ingredient as Herb).ApplyHerbEffects(instanceActor, Herb.IngestionType.EatRaw);
		}
	}

	public void PreEatIngredient(Sim sim, out bool isSufficientlyFullForStuffed)
	{
		isSufficientlyFullForStuffed = sim.Motives.IsFullEnoughForStuffedBuff();
	}

	public void PostEatIngredient(Sim sim, bool isSufficientlyFullForStuffed)
	{
		if (isSufficientlyFullForStuffed)
		{
			sim.BuffManager.AddElement(BuffNames.Stuffed, Origin.FromOvereating);
		}
		if (IngredientTypeName == "Ghost Chili")
		{
			if (GetQuality() == Quality.Horrifying || GetQuality() == Quality.Putrid || GetQuality() == Quality.Foul || GetQuality() == Quality.Neutral || GetQuality() == Quality.Bad)
			{
				sim.BuffManager.AddElement(BuffNames.TooSpicy, Origin.FromEatingGhostChili);
			}
			else
			{
				sim.BuffManager.AddElement(BuffNames.Spicy, Origin.FromEatingGhostChili);
			}
		}
		PostEatIngredient(sim, this);
	}

	public static bool AddIngredientsToSimInventory(Sim sim, int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure)
	{
		List<IGameObject> ingredients = null;
		return AddIngredientsToSimInventory(sim, number, key, quality, bIsSeed, disclosure, ref ingredients);
	}

	public static bool AddIngredientsToSimInventory(Sim sim, int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure, ref List<IGameObject> ingredients)
	{
		return AddIngredientsToInventory(sim.Inventory, number, key, quality, bIsSeed, disclosure, ref ingredients);
	}

	public static bool AddIngredientsToTreasureSpawner(Sim sim, int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure, GameObject obj)
	{
		bool flag = false;
		List<IGameObject> ingredientStack = GetIngredientStack(number, key, quality, bIsSeed, disclosure);
		if (ingredientStack.Count > 0)
		{
			flag = obj.TreasureComponent.PlaceAdventureTreasure(ingredientStack);
			if (!flag)
			{
				foreach (IGameObject item in ingredientStack)
				{
					item.Destroy();
					Ingredient ingredient = item as Ingredient;
					ingredient.StopMushroomVFX();
				}
			}
		}
		return flag;
	}

	public static bool AddIngredientsToInventory(Inventory inventory, int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure)
	{
		List<IGameObject> ingredientStack = null;
		return AddIngredientsToInventory(inventory, number, key, quality, bIsSeed, disclosure, ref ingredientStack);
	}

	public static bool AddIngredientsToInventory(Inventory inventory, int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure, ref List<IGameObject> ingredientStack)
	{
		bool flag = false;
		ingredientStack = GetIngredientStack(number, key, quality, bIsSeed, disclosure);
		if (ingredientStack.Count > 0)
		{
			flag = inventory.TryToAddStack(ingredientStack);
			if (!flag)
			{
				foreach (Ingredient item in ingredientStack)
				{
					item.Destroy();
					item.StopMushroomVFX();
				}
			}
		}
		return flag;
	}

	private static List<IGameObject> GetIngredientStack(int number, string key, Quality quality, bool bIsSeed, PlayerDisclosure disclosure)
	{
		List<IGameObject> list = new List<IGameObject>();
		for (int i = 0; i < number; i++)
		{
			IngredientData value = null;
			if (!IngredientData.NameToDataMap.TryGetValue(key, out value))
			{
				value = IngredientData.GetCheapestIngredientOfAbstractType(key, bRandom: true);
			}
			if (value != null)
			{
				Ingredient ingredient = Create(value, quality, bIsSeed, isMushroom: false, disclosure);
				if (ingredient != null)
				{
					list.Add(ingredient);
				}
			}
		}
		return list;
	}

	protected virtual string GetMedatorName()
	{
		return "Ingredient";
	}

	protected virtual uint GetFootprintHash()
	{
		return 3787698046u;
	}

	public bool EnableFootprint()
	{
		return EnableFootprint(GetFootprintHash());
	}

	public bool DisableFootprint()
	{
		return DisableFootprint(GetFootprintHash());
	}

	public void SetGeoStateInHandOnSurface()
	{
		PlantableComponent plantable = Plantable;
		if (plantable != null && !plantable.IsSeed)
		{
			SetGeometryState("plantSurface");
		}
	}

	public bool IsCarrot()
	{
		return mIngredientKey == "Carrot";
	}

	public override void AppreciateDepreciateDailyUpdate()
	{
	}

	public override string GetLocalizedName()
	{
		if (Data == null)
		{
			return string.Empty;
		}
		if (PlantHelper.IsSeed(this))
		{
			return PlantHelper.GetSeedName(this);
		}
		return Data.Name;
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		string localizedName = GetLocalizedName();
		Tooltip tooltip = null;
		PlantableComponent plantable = Plantable;
		if (plantable == null)
		{
			return new PlantableObjectInfoTooltip(GetThumbnailKey(), localizedName, GetQuality(), PlantRarity.Common, null);
		}
		Quality quality = Plant.GetQuality(plantable.QualityLevel);
		PlantRarity rarity = plantable.PlantDef.Rarity;
		if (PlantHelper.GetPlayerKnowledgeOfPlantableObject(this) == PlayerDisclosure.Concealed)
		{
			return new PlantableObjectInfoTooltip(GetThumbnailKey(), localizedName, rarity);
		}
		return new PlantableObjectInfoTooltip(GetThumbnailKey(), localizedName, quality, rarity, FertilizerComponent.GetLocalizedFertilizerEffectiveness(FertilizerComponent.GetFertilizerEffectiveness(this)));
	}

	public override IGameObject Copy(bool movingOut)
	{
		Quality quality = Quality.Neutral;
		PlantableComponent plantable = Plantable;
		if (plantable != null)
		{
			quality = Plant.GetQuality(plantable.QualityLevel);
		}
		Ingredient ingredient = Create(Data, quality, isSeed: false, isMushroom: false, PlayerDisclosure.Exposed);
		if (ingredient != null)
		{
			ingredient.Data = Data;
		}
		return ingredient;
	}

	public ThumbnailKey GetThumbnailKey(ThumbnailSize thumbnailSize)
	{
		if (PlantHelper.IsSeed(this) && PlantHelper.GetPlayerKnowledgeOfPlantableObject(this) == PlayerDisclosure.Concealed)
		{
			return new ThumbnailKey(UIUtils.GetModelResourceKey("seed"), ThumbnailSize.Medium);
		}
		if (Data == null)
		{
			return ThumbnailKey.kInvalidThumbnailKey;
		}
		return Data.GetThumbnailKey(thumbnailSize);
	}

	public override ThumbnailKey GetThumbnailKey()
	{
		return GetThumbnailKey(ThumbnailSize.Medium);
	}

	public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
	{
		base.OnHandToolPickup(pickupType);
		if (Parent == null || !(Parent is Plant))
		{
			SetGeoStateInHandOnSurface();
		}
	}

	public override bool HandToolAllowUserPickup()
	{
		if (mIsOnSpawner)
		{
			return false;
		}
		return base.HandToolAllowUserPickup();
	}

	public override void SoldFor(int value)
	{
		if (IsFresh && Sim.ActiveActor != null)
		{
			EventTracker.SendEvent(new GotPaidEvent(Sim.ActiveActor, value, GotPaidEvent.PayType.kSoldIngredient));
		}
	}

	public override bool StacksWith(IGameObject other)
	{
		switch (PlantHelper.ShouldStack(this, other))
		{
		case PlantHelper.ShouldStackResult.ReturnFalse:
			return false;
		case PlantHelper.ShouldStackResult.ReturnTrue:
			return true;
		default:
			if (other is Ingredient ingredient)
			{
				return IngredientKey == ingredient.IngredientKey;
			}
			return false;
		}
	}

	public void OnEatenByPet(Sim pet)
	{
		if (pet.IsHorse)
		{
			switch (mIngredientKey)
			{
			case "Carrot":
				pet.BuffManager.AddElement(BuffNames.MMMCarrots, Origin.FromEatingACarrot);
				break;
			case "Apple":
				pet.BuffManager.AddElement(BuffNames.MMMApples, Origin.FromEatingAnApple);
				break;
			case "horseGranola":
				AteGourmetFood(pet, Quality.Nice, BuffNames.GourmetHorse);
				break;
			}
		}
		if (mIngredientKey == "Lifefruit")
		{
			EventTracker.SendEvent(EventTypeId.kAteLifefruit, pet);
			LifeFruitEatEffects(pet);
		}
	}

	public static void AteGourmetFood(Sim eater, Quality foodQuality, BuffNames buffName)
	{
		if (!eater.BuffManager.HasElement(buffName) && RandomUtil.RandomChance01(kAddedLifeFromGourmetFoodChance))
		{
			float qualityValue = QualityHelper.GetQualityValue(foodQuality);
			if (qualityValue > 0f)
			{
				float agingBoostFromGourmetFood = eater.SimDescription.GetAgingBoostFromGourmetFood(kAddedLifeDaysFromGourmetFood * qualityValue);
				if (agingBoostFromGourmetFood > 0f)
				{
					eater.SimDescription.AgingState.ExtendAgingState(agingBoostFromGourmetFood);
				}
			}
		}
		eater.BuffManager.AddElement(buffName, Origin.FromEatingGourmetFood);
	}
}
