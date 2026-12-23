using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.FoodObjects;

public class IngredientData
{
	public delegate void IngredientDelegate();

	public const string kIngredientTypeVegetable = "Vegetable";

	public const string kIngredientTypeFruit = "Fruit";

	public const string kIngredientTypeMeat = "Meat";

	public static List<IngredientData> IngredientDataList = new List<IngredientData>();

	public static Dictionary<string, IngredientData> NameToDataMap = new Dictionary<string, IngredientData>();

	public static Dictionary<WorldName, List<IngredientData>> NativeIngredients = new Dictionary<WorldName, List<IngredientData>>();

	private static int sTotalNumberMushrooms;

	public readonly string Key = string.Empty;

	public readonly string mName = string.Empty;

	public readonly string mStringKey = string.Empty;

	public readonly WorldName mRequiredWorld = WorldName.Undefined;

	public readonly int Depth;

	public readonly string UiTab;

	public readonly bool IsAbstract;

	public readonly string PlantName;

	public readonly string MedatorName;

	public readonly string ModelName;

	public readonly string ThumbnailModelName;

	public readonly float FertilizerValue;

	public readonly int FertilizerDays;

	public readonly float DrinkQualityMin;

	public readonly float DrinkQualityMax;

	public readonly int NectarValue;

	public readonly float AncientNectarWeightValue;

	public readonly int Price;

	public readonly bool CanBuyFromStore;

	public ItemTestFunction IsIngredientMeOrAChildOfMeDelegate;

	public readonly bool CanBuyFromNectarRegister;

	public readonly CASAGSAvailabilityFlags PetSpeciesThatCanEatOffGround;

	public readonly CASAGSAvailabilityFlags PetSpeciesThatCanEatOffPlant;

	public readonly bool IsMushrooms;

	public readonly bool SpawnAtNightOnly;

	public readonly string SpawnInLunarCycle;

	public readonly bool IsEdible;

	public readonly bool WerewolfEdibleRaw;

	public readonly BuffNames PostIngestionBuff;

	public readonly Origin PostIngestionBuffOrigin;

	public readonly ProductVersion RequiredCodeVersion;

	public readonly ProductVersion RequiredDataVersion;

	public readonly float StoreVersion;

	public static int TotalNumberMushrooms => sTotalNumberMushrooms;

	public string Name => Localization.LocalizeString(mName);

	private IngredientData(XmlDbRow row)
		: this(row, isStore: false)
	{
	}

	private IngredientData(XmlDbRow row, bool isStore)
	{
		mName = row.GetString("Ingredient_Name");
		mStringKey = mName;
		mName = "Gameplay/Excel/Ingredients/Data:" + mName;
		if (ParserFunctions.TryParseEnum(row["DataVersion"], out var value, ProductVersion.Undefined))
		{
			RequiredDataVersion = value;
		}
		if (isStore && !Localization.HasLocalizationString(mName))
		{
			return;
		}
		Key = row.GetString("Ingredient_Key");
		IsAbstract = row.GetIsNonEmpty("Abstract");
		Price = row.GetInt("Price", 0);
		CanBuyFromStore = row.GetBool("CanBuyFromStore");
		CanBuyFromNectarRegister = row.GetBool("CanBeSoldInNectarRegister");
		MedatorName = row.GetString("Medator_Name");
		ModelName = row.GetString("Model_Name");
		ThumbnailModelName = row.GetString("Thumbnail_Model_Name");
		Depth = ItemTypes.InsertItem(Key, row.GetString("Parent"));
		UiTab = row.GetString("UiTab");
		PlantName = row.GetString("Plant_Name");
		FertilizerValue = row.GetFloat("Fertilizer_Value", float.MinValue);
		FertilizerDays = row.GetInt("Fertilizer_Days", -1);
		DrinkQualityMin = row.GetFloat("DrinkQuality_Min");
		DrinkQualityMax = row.GetFloat("DrinkQuality_Max");
		NectarValue = row.GetInt("Nectar_Value", 0);
		AncientNectarWeightValue = row.GetFloat("AncientNectarWeight", 0f);
		List<string> stringList = row.GetStringList("PetSpeciesThatCanEatOffGround", ',');
		List<string> stringList2 = row.GetStringList("PetSpeciesThatCanEatOffPlant", ',');
		IsMushrooms = row.GetBool("IsMushrooms");
		if (IsMushrooms)
		{
			IncrementTotalNumberMushrooms();
		}
		SpawnAtNightOnly = row.GetBool("SpawnAtNightOnly");
		SpawnInLunarCycle = row.GetString("SpawnInLunarCycle");
		IsEdible = row.GetBool("IsEdible");
		WerewolfEdibleRaw = row.GetBool("WerewolfEdibleRaw");
		ParserFunctions.TryParseEnum(row.GetString("PostIngestionBuff"), out PostIngestionBuff, BuffNames.Undefined);
		ParserFunctions.TryParseEnum(row.GetString("PostIngestionBuffOrigin"), out PostIngestionBuffOrigin, Origin.None);
		foreach (string item in stringList)
		{
			if (item == "AllAvailable")
			{
				PetSpeciesThatCanEatOffGround = CASAGSAvailabilityFlags.AllHorsesMask | CASAGSAvailabilityFlags.AllCatsMask | CASAGSAvailabilityFlags.AllDogsMask | CASAGSAvailabilityFlags.AllLittleDogsMask | CASAGSAvailabilityFlags.Deer;
				break;
			}
			PetSpeciesThatCanEatOffGround |= ParserFunctions.ParseAllowableAgeSpecies(item);
		}
		foreach (string item2 in stringList2)
		{
			if (item2 == "AllAvailable")
			{
				PetSpeciesThatCanEatOffPlant = CASAGSAvailabilityFlags.AllHorsesMask | CASAGSAvailabilityFlags.AllDogsMask | CASAGSAvailabilityFlags.AllLittleDogsMask | CASAGSAvailabilityFlags.Deer;
				break;
			}
			PetSpeciesThatCanEatOffPlant |= ParserFunctions.ParseAllowableAgeSpecies(item2);
		}
		if (!IsAbstract && ParserFunctions.TryParseEnum(row["RequiredWorld"], out var value2, WorldName.Undefined, ignoreCase: true))
		{
			mRequiredWorld = value2;
		}
		if (ParserFunctions.TryParseEnum(row["CodeVersion"], out value, ProductVersion.Undefined))
		{
			RequiredCodeVersion = value;
		}
		StoreVersion = ParserFunctions.ParseFloat(row["Version"], 1f);
		AddToMap();
		if (mRequiredWorld != WorldName.Undefined)
		{
			if (!NativeIngredients.TryGetValue(mRequiredWorld, out var value3))
			{
				value3 = new List<IngredientData>();
				NativeIngredients.Add(mRequiredWorld, value3);
			}
			value3.Add(this);
		}
	}

	public IngredientData(string key, string name, string modelName, float fertValue, int fertDays, int price, WorldName requiredWorldName, ProductVersion version, ProductVersion dataVersion)
	{
		Key = key;
		mName = name;
		IsAbstract = false;
		UiTab = "Fish";
		Depth = ItemTypes.InsertItem(key, "Fish");
		ModelName = modelName;
		ThumbnailModelName = "";
		FertilizerValue = fertValue;
		FertilizerDays = fertDays;
		Price = price;
		CanBuyFromStore = price != -1;
		mRequiredWorld = requiredWorldName;
		RequiredCodeVersion = version;
		RequiredDataVersion = dataVersion;
		StoreVersion = 1f;
		AddToMap();
	}

	private void AddToMap()
	{
		NameToDataMap.Add(Key, this);
		IsIngredientMeOrAChildOfMeDelegate = IsIngredientMeOrAChildOfMe;
		IngredientDataList.Add(this);
	}

	private static void AddNewIngredient(XmlDbRow row, bool isStore)
	{
		new IngredientData(row, isStore);
	}

	public void IncrementTotalNumberMushrooms()
	{
		sTotalNumberMushrooms++;
	}

	public static void LoadNewlyAddedIngredientRecord(ResourceKey[] keys)
	{
		LoadStoreResources();
		InvokeGroceryStoreLoadData();
	}

	private static void LoadStoreResources()
	{
		ResourceKey key = new ResourceKey(ResourceUtils.HashString64("Ingredients_store"), 3843051622u, ResourceUtils.kStoreGroupId);
		XmlDbData xmlDbData = XmlDbData.ReadData(key, bSuppressLogs: true);
		if (xmlDbData != null)
		{
			LoadIngredientData(xmlDbData, isStore: true);
		}
	}

	private static void InvokeGroceryStoreLoadData()
	{
		Type type = Type.GetType("Sims3.Gameplay.Objects.RabbitHoles.Grocery,Sims3GameplayObjects");
		string method = "LoadIngredientData";
		if (Delegate.CreateDelegate(typeof(IngredientDelegate), type, method, ignoreCase: false, throwOnBindFailure: false) is IngredientDelegate ingredientDelegate)
		{
			ingredientDelegate();
		}
	}

	public static void LoadIngredientData()
	{
		LoadIngredientData(XmlDbData.ReadData("Ingredients"), isStore: false);
		LoadStoreResources();
		UIManager.NewHotInstallStoreIngredientsData += LoadNewlyAddedIngredientRecord;
	}

	public static void LoadIngredientData(XmlDbData spreadsheet, bool isStore)
	{
		if (spreadsheet == null || spreadsheet.Tables == null || !spreadsheet.Tables.ContainsKey("Data"))
		{
			return;
		}
		XmlDbTable xmlDbTable = spreadsheet.Tables["Data"];
		foreach (XmlDbRow row in xmlDbTable.Rows)
		{
			if (ParserFunctions.TryParseEnum(row["CodeVersion"], out var value, ProductVersion.Undefined) && ParserFunctions.TryParseEnum(row["DataVersion"], out var value2, ProductVersion.Undefined) && GameUtils.IsInstalled(value) && GameUtils.IsInstalled(value2))
			{
				AddNewIngredient(row, isStore);
			}
		}
	}

	public static void Shutdown()
	{
		IngredientDataList.Clear();
		NameToDataMap.Clear();
		ItemTypes.ClearTable();
	}

	public static IngredientData GetCheapestIngredientOfAbstractType(string type, bool bRandom)
	{
		int num = int.MaxValue;
		IngredientData result = null;
		foreach (IngredientData ingredientData in IngredientDataList)
		{
			if (!ingredientData.IsAbstract && ingredientData.CanBuyFromStore && ItemTypes.IsOfType(ingredientData.Key, type) && ingredientData.Price < num)
			{
				num = ingredientData.Price;
				result = ingredientData;
			}
		}
		if (!bRandom)
		{
			return result;
		}
		List<IngredientData> list = new List<IngredientData>();
		foreach (IngredientData ingredientData2 in IngredientDataList)
		{
			if (ingredientData2.Price == num && !ingredientData2.IsAbstract && ingredientData2.CanBuyFromStore && ItemTypes.IsOfType(ingredientData2.Key, type))
			{
				list.Add(ingredientData2);
			}
		}
		return RandomUtil.GetRandomObjectFromList(list);
	}

	public bool IsSeedCreationPermittedInCurrentWorld()
	{
		if (mRequiredWorld == WorldName.Undefined)
		{
			return true;
		}
		return GameUtils.GetCurrentWorld() == mRequiredWorld;
	}

	public bool IsIngredientMeOrAChildOfMe(IGameObject candidateObject, object customData)
	{
		if (!(candidateObject is Ingredient { Data: var data }))
		{
			return false;
		}
		if (data == null)
		{
			return false;
		}
		if (data.Key == Key)
		{
			return true;
		}
		return ItemTypes.IsOfType(data.Key, Key);
	}

	public bool IsIngredientMeOrAChildOfMe_IgnoreSpecificIngredientsFromRecipe(IGameObject candidateObject, object customData)
	{
		IngredientData data = ((Ingredient)candidateObject).Data;
		List<IngredientData> list = (List<IngredientData>)customData;
		if (data == null || list == null)
		{
			return false;
		}
		foreach (IngredientData item in list)
		{
			if (item.Key == data.Key)
			{
				return false;
			}
		}
		return ItemTypes.IsOfType(data.Key, Key);
	}

	public static List<IngredientData> GetSeeds(PlantRarity rarityType)
	{
		List<IngredientData> list = new List<IngredientData>();
		foreach (IngredientData ingredientData in IngredientDataList)
		{
			if (!string.IsNullOrEmpty(ingredientData.PlantName))
			{
				PlantDefinition plantDefinition = PlantDefinition.GetPlantDefinition(ingredientData.PlantName);
				if (plantDefinition != null && plantDefinition.Rarity == rarityType && !plantDefinition.LimitedAvailability && ingredientData.IsSeedCreationPermittedInCurrentWorld())
				{
					list.Add(ingredientData);
				}
			}
		}
		return list;
	}

	public static List<IngredientData> GetSeeds()
	{
		List<IngredientData> list = new List<IngredientData>();
		foreach (IngredientData ingredientData in IngredientDataList)
		{
			if (!string.IsNullOrEmpty(ingredientData.PlantName))
			{
				PlantDefinition plantDefinition = PlantDefinition.GetPlantDefinition(ingredientData.PlantName);
				if (plantDefinition != null && !plantDefinition.LimitedAvailability && ingredientData.IsSeedCreationPermittedInCurrentWorld())
				{
					list.Add(ingredientData);
				}
			}
		}
		return list;
	}

	public static List<IngredientData> GetAllSeedsUnlimited()
	{
		List<IngredientData> list = new List<IngredientData>();
		foreach (IngredientData ingredientData in IngredientDataList)
		{
			if (!string.IsNullOrEmpty(ingredientData.PlantName))
			{
				PlantDefinition plantDefinition = PlantDefinition.GetPlantDefinition(ingredientData.PlantName);
				if (plantDefinition != null)
				{
					list.Add(ingredientData);
				}
			}
		}
		return list;
	}

	public static List<IngredientData> GetSeeds(ProductVersion productVersion)
	{
		List<IngredientData> list = new List<IngredientData>();
		foreach (IngredientData seed in GetSeeds())
		{
			bool flag = GameUtils.IsInstalled(seed.RequiredDataVersion);
			if (flag & (productVersion == ProductVersion.Undefined || (seed.RequiredDataVersion & productVersion) != 0))
			{
				list.Add(seed);
			}
		}
		return list;
	}

	public static Dictionary<PlantRarity, List<IngredientData>> GetIngredientsForWorld(WorldName world)
	{
		Dictionary<PlantRarity, List<IngredientData>> dictionary = new Dictionary<PlantRarity, List<IngredientData>>();
		if (NativeIngredients.TryGetValue(world, out var value))
		{
			foreach (IngredientData item in value)
			{
				PlantDefinition plantDefinition = PlantDefinition.GetPlantDefinition(item.PlantName);
				if (!dictionary.TryGetValue(plantDefinition.Rarity, out var value2))
				{
					value2 = new List<IngredientData>();
					dictionary.Add(plantDefinition.Rarity, value2);
				}
				value2.Add(item);
			}
		}
		return dictionary;
	}

	public ThumbnailKey GetThumbnailKey()
	{
		return GetThumbnailKey(ThumbnailSize.Medium);
	}

	public ThumbnailKey GetThumbnailKey(ThumbnailSize size)
	{
		string assetResourceKey = ((!string.IsNullOrEmpty(ThumbnailModelName)) ? ThumbnailModelName : ModelName);
		ParserFunctions.ParseModelGeoStateMaterialNames(assetResourceKey, out var modelName, out var geometryState, out var materialName);
		uint geoState = ((geometryState != null) ? ResourceUtils.HashString32(geometryState) : 0u);
		uint matState = ((materialName != null) ? ResourceUtils.HashString32(materialName) : 0u);
		return new ThumbnailKey(UIUtils.GetModelResourceKey(modelName, RequiredDataVersion), size, geoState, matState);
	}

	public bool CanBeEatenOffGroundBySim(CASAGSAvailabilityFlags species)
	{
		return (species & PetSpeciesThatCanEatOffGround) == species;
	}

	public bool CanBeEatenOffPlantBySim(CASAGSAvailabilityFlags species)
	{
		return (species & PetSpeciesThatCanEatOffPlant) == species;
	}
}
