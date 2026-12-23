using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;

namespace Sims3.Gameplay.Objects.FoodObjects
{
	[Persistable]
	public class Recipe : IRecipe
	{
		public enum MealTime
		{
			DO_NOT_CHECK = -1,
			Breakfast,
			Brunch,
			Lunch,
			Dinner
		}

		public enum MealDestination
		{
			SurfaceOrEat,
			Inventory,
			SurfaceOnly,
			SurfaceAndCallToMeal
		}

		public enum MealQuantity
		{
			DoNotCheck,
			Single,
			Group
		}

		public enum MealRepetition
		{
			MakeOne,
			MakeMany
		}

		public enum CanMakeFoodTestResult
		{
			Pass,
			Fail_NeedIngredients,
			Fail_NeedIngredientsForMany,
			Fail_NeedCounter,
			Fail_NeedCookingTech,
			Fail_CannotMakeGrillSingleServing,
			Fail_NotEnoughMoney,
			Fail_Other
		}

		public enum DessertType
		{
			Undefined,
			Chocolate,
			Vanilla,
			Other
		}

		[Persistable(false)]
		private class NonPersistableData
		{
			public string mSpecificName;

			public string mRecipeClass;

			public string mGenericVegetarianName;

			public string mSpecificVegetarianName;

			public string mObjectToCreateInFridge;

			public string mSingleServingContainer;

			public string mGroupServingContainer;

			public bool mCanMakeSingleServing;

			public bool mCanMakeGroupServing;

			public int mCookingSkillLevelRequired;

			public bool mLearnWhenReachCorrectLevel;

			public bool mLearnable;

			public FavoriteFoodType mFavorite;

			public float mSkillChunk;

			public bool mCanBurn;

			public bool mCanSpoil;

			public bool mAdultOnly;

			public RecipeMakeTestDelegate mMakeTestDelegate;

			public Dictionary<IngredientData, int> mIngredients;

			public IngredientData mIngredient1;

			public List<IngredientData> mIngredientsAll;

			public Dictionary<Slot, string> mFoodTrayArrangement;

			public List<CuttingBoardPrepStep> mCuttingBoardPrepSteps;

			public CookingProcessData mCookingProcessData;

			public RecipeModelAndMaterialSet mModelsAndMaterials;

			public bool mIsVegetarian;

			public bool mHasVegetarianAlternative;

			public bool mAllowFoodProcessor;

			public bool mAvailableForBreakfast;

			public bool mAvailableForBrunch;

			public bool mAvailableForLunch;

			public bool mAvailableForDinner;

			public bool mIsDessert;

			public bool mIsPetFood;

			public bool mIsHarvestable;

			public string mHarvestableName;

			public int mNumberPetFoodCreated;

			public bool mIsSnack;

			public bool mCanBuyAllIngredientsFromStore;

			public string mUtensil;

			public string mVFXNameFull;

			public string mVFXNameHalf;

			public int mRegisterCost;

			public int mVenueCost;

			public WorldName mRequiredWorld;

			public ProductVersion mCodeVersion;

			public ProductVersion mModelCodeVersion;

			public float mStoreVersion;
		}

		public const uint kRecipeThumbGeoState = 900885707u;

		public const uint kRecipeThumbMaterialState = 782826392u;

		public const uint kRecipeThumbMaterialStateBurnt = 3280370738u;

		public const int kMaxNumberIngredientsForRecipe = 3;

		public const string kServingBowlMedatorName = "BowlLarge";

		public const string kServingPlateMedatorName = "PlateServing";

		[Tunable]
		[TunableComment("The cooking skill level required to make Ambrosia.")]
		private static int kCookingSkillForAmbrosia = 10;

		[TunableComment("The gardening skill level required to make Ambrosia.")]
		[Tunable]
		private static int kGardeningSkillForAmbrosia = 10;

		[Tunable]
		[TunableComment("The fishing skill level required to make Ambrosia.")]
		private static int kFishingSkillForAmbrosia = 10;

		[TunableComment("The percentage of the sim's current aging state the sim will win back after their age state is reset. Should be between 0 and 1.")]
		[Tunable]
		private static float kAmbrosiaAgingRewindPercentage = 0.1f;

		[TunableComment("The scoring multiplier for Ambrosia for ghosts.")]
		[Tunable]
		private static float kAmbrosiaGhostEatScore = 2.5f;

		[Tunable]
		[TunableComment("The scoring multiplier for non-Ambrosia foods for ghosts.")]
		private static float kNonAmbrosiaGhostEatScore = 0.5f;

		[TunableComment("This is the markup items are if you buy them through the fridge restocking interface rather than at the store.")]
		[Tunable]
		public static int kFridgeRestockingPriceMarkupPercentage = 50;

		[TunableComment("Quality to assign to created ingredients bought through the Fridge.")]
		[Tunable]
		public static Quality kFridgeQualityOfIngredientsPurchased = Quality.Neutral;

		public static List<Recipe> Recipes = new List<Recipe>();

		public static List<Recipe> Snacks = new List<Recipe>();

		public static List<Recipe> IntroRecipes = new List<Recipe>();

		public static List<Recipe> BakeSaleRecipes = new List<Recipe>();

		public static Dictionary<string, Recipe> NameToRecipeHash = new Dictionary<string, Recipe>();

		public static int NumLearnableRecipes = 0;

		private static XmlDbData mDefaultRecipeSpreadsheet;

		private static XmlDbData mDefaultSnackSpreadsheet;

		public static readonly string[] kFoodTraySlotNames = new string[11]
		{
			"Slot_0", "Slot_1", "Slot_2", "Slot_3", "Slot_4", "Slot_5", "Slot_6", "Slot_7", "Slot_8", "Slot_9",
			"Slot_10"
		};

		private string mGenericName = string.Empty;

		public string Key;

		[Persistable(false)]
		private NonPersistableData mNonPersistableData;

		public static int CookingSkillForAmbrosia
		{
			get
			{
				return kCookingSkillForAmbrosia;
			}
		}

		public static int GardeningSkillForAmbrosia
		{
			get
			{
				return kGardeningSkillForAmbrosia;
			}
		}

		public static int FishingSkillForAmbrosia
		{
			get
			{
				return kFishingSkillForAmbrosia;
			}
		}

		public static float AmbrosiaAgingRewindPercentage
		{
			get
			{
				return kAmbrosiaAgingRewindPercentage;
			}
		}

		public static float AmbrosiaGhostEatScore
		{
			get
			{
				return kAmbrosiaGhostEatScore;
			}
		}

		public static float NonAmbrosiaGhostEatScore
		{
			get
			{
				return kNonAmbrosiaGhostEatScore;
			}
		}

		public string GenericName
		{
			get
			{
				return Localization.LocalizeString(mGenericName);
			}
		}

		public string NameForVFX
		{
			get
			{
				return Key;
			}
		}

		public string SpecificNameKey
		{
			get
			{
				return mNonPersistableData.mSpecificName;
			}
		}

		public string RecipeClassName
		{
			get
			{
				return mNonPersistableData.mRecipeClass;
			}
		}

		public string SpecificVegetarianNameKey
		{
			get
			{
				return mNonPersistableData.mSpecificVegetarianName;
			}
		}

		public string GenericVegetarianName
		{
			get
			{
				return Localization.LocalizeString(mNonPersistableData.mGenericVegetarianName);
			}
		}

		public string ObjectToCreateInFridge
		{
			get
			{
				return mNonPersistableData.mObjectToCreateInFridge;
			}
		}

		public string SingleServingContainer
		{
			get
			{
				return mNonPersistableData.mSingleServingContainer;
			}
		}

		public string GroupServingContainer
		{
			get
			{
				return mNonPersistableData.mGroupServingContainer;
			}
		}

		public bool CanMakeSingleServing
		{
			get
			{
				return mNonPersistableData.mCanMakeSingleServing;
			}
		}

		public bool CanMakeGroupServing
		{
			get
			{
				return mNonPersistableData.mCanMakeGroupServing;
			}
		}

		public int CookingSkillLevelRequired
		{
			get
			{
				return mNonPersistableData.mCookingSkillLevelRequired;
			}
		}

		public bool LearnWhenReachCorrectLevel
		{
			get
			{
				return mNonPersistableData.mLearnWhenReachCorrectLevel;
			}
		}

		public bool Learnable
		{
			get
			{
				return mNonPersistableData.mLearnable;
			}
		}

		public FavoriteFoodType Favorite
		{
			get
			{
				return mNonPersistableData.mFavorite;
			}
		}

		public float SkillChunk
		{
			get
			{
				return mNonPersistableData.mSkillChunk;
			}
		}

		public Dictionary<IngredientData, int> Ingredients
		{
			get
			{
				return mNonPersistableData.mIngredients;
			}
		}

		public IngredientData Ingredient1
		{
			get
			{
				return mNonPersistableData.mIngredient1;
			}
		}

		public List<IngredientData> IngredientsAll
		{
			get
			{
				return mNonPersistableData.mIngredientsAll;
			}
		}

		public Dictionary<Slot, string> FoodTrayArrangement
		{
			get
			{
				return mNonPersistableData.mFoodTrayArrangement;
			}
		}

		public List<CuttingBoardPrepStep> CuttingBoardPrepSteps
		{
			get
			{
				return mNonPersistableData.mCuttingBoardPrepSteps;
			}
		}

		public CookingProcessData CookingProcessData
		{
			get
			{
				return mNonPersistableData.mCookingProcessData;
			}
		}

		public RecipeModelAndMaterialSet ModelsAndMaterials
		{
			get
			{
				return mNonPersistableData.mModelsAndMaterials;
			}
		}

		public bool IsVegetarian
		{
			get
			{
				return mNonPersistableData.mIsVegetarian;
			}
		}

		public bool HasVegetarianAlternative
		{
			get
			{
				return mNonPersistableData.mHasVegetarianAlternative;
			}
		}

		public bool AllowFoodProcessor
		{
			get
			{
				return mNonPersistableData.mAllowFoodProcessor;
			}
		}

		public bool AvailableForBreakfast
		{
			get
			{
				return mNonPersistableData.mAvailableForBreakfast;
			}
		}

		public bool AvailableForBrunch
		{
			get
			{
				return mNonPersistableData.mAvailableForBrunch;
			}
		}

		public bool AvailableForLunch
		{
			get
			{
				return mNonPersistableData.mAvailableForLunch;
			}
		}

		public bool AvailableForDinner
		{
			get
			{
				return mNonPersistableData.mAvailableForDinner;
			}
		}

		public bool IsDessert
		{
			get
			{
				return mNonPersistableData.mIsDessert;
			}
		}

		public bool IsPetFood
		{
			get
			{
				return mNonPersistableData.mIsPetFood;
			}
		}

		public bool IsHarvestable
		{
			get
			{
				return mNonPersistableData.mIsHarvestable;
			}
		}

		public int NumberPetFoodCreated
		{
			get
			{
				return mNonPersistableData.mNumberPetFoodCreated;
			}
		}

		public string HarvestableName
		{
			get
			{
				return mNonPersistableData.mHarvestableName;
			}
		}

		public bool IsSnack
		{
			get
			{
				return mNonPersistableData.mIsSnack;
			}
		}

		public bool CanBuyAllIngredientsFromStore
		{
			get
			{
				return mNonPersistableData.mCanBuyAllIngredientsFromStore;
			}
		}

		public string Utensil
		{
			get
			{
				return mNonPersistableData.mUtensil;
			}
		}

		public string VFXNameFull
		{
			get
			{
				return mNonPersistableData.mVFXNameFull;
			}
		}

		public string VFXNameHalf
		{
			get
			{
				return mNonPersistableData.mVFXNameHalf;
			}
		}

		public bool CanBurn
		{
			get
			{
				return mNonPersistableData.mCanBurn;
			}
		}

		public bool CanSpoil
		{
			get
			{
				return mNonPersistableData.mCanSpoil;
			}
		}

		public bool AdultOnly
		{
			get
			{
				return mNonPersistableData.mAdultOnly;
			}
		}

		public RecipeMakeTestDelegate MakeTestDelegate
		{
			get
			{
				return mNonPersistableData.mMakeTestDelegate;
			}
		}

		public bool IsValidForVegetarianDreamsAndPromises
		{
			get
			{
				if (!IsVegetarian)
				{
					return HasVegetarianAlternative;
				}
				return true;
			}
		}

		public int RegisterValue
		{
			get
			{
				return mNonPersistableData.mRegisterCost;
			}
		}

		public int VenueValue
		{
			get
			{
				return mNonPersistableData.mVenueCost;
			}
		}

		public WorldName RequiredWorld
		{
			get
			{
				return mNonPersistableData.mRequiredWorld;
			}
		}

		public ProductVersion CodeVersion
		{
			get
			{
				return mNonPersistableData.mCodeVersion;
			}
		}

		public ProductVersion ModelCodeVersion
		{
			get
			{
				return mNonPersistableData.mModelCodeVersion;
			}
		}

		public float StoreVersion
		{
			get
			{
				return mNonPersistableData.mStoreVersion;
			}
		}

		private Recipe(XmlDbRow row)
		{
			mNonPersistableData = new NonPersistableData();
			mNonPersistableData.mIngredients = new Dictionary<IngredientData, int>();
			mNonPersistableData.mIngredientsAll = new List<IngredientData>();
			mNonPersistableData.mModelsAndMaterials = new RecipeModelAndMaterialSet();
			mNonPersistableData.mCanBuyAllIngredientsFromStore = true;
			Key = row.GetString("Recipe_Key");
			if (row.GetIsNonEmpty("Can_Be_Favorite"))
			{
				ParserFunctions.TryParseEnum(Key, out mNonPersistableData.mFavorite, FavoriteFoodType.None);
			}
			mNonPersistableData.mSpecificName = row.GetString("Recipe_Name");
			mNonPersistableData.mSpecificName = "Gameplay/Excel/RecipeMasterList/Data:" + mNonPersistableData.mSpecificName;
			mNonPersistableData.mRecipeClass = row.GetString("Recipe_Class");
			string text = row.GetString("Recipe_MakeTest_Function");
			if (!string.IsNullOrEmpty(text))
			{
				Type typeFromHandle = typeof(RecipeMakeTest);
				if (typeFromHandle != null)
				{
					MethodInfo method = typeFromHandle.GetMethod(text, BindingFlags.Static | BindingFlags.Public);
					if (method != null)
					{
						mNonPersistableData.mMakeTestDelegate = (RecipeMakeTestDelegate)Delegate.CreateDelegate(typeof(RecipeMakeTestDelegate), method);
					}
				}
			}
			else
			{
				mNonPersistableData.mMakeTestDelegate = null;
			}
			mNonPersistableData.mIsVegetarian = row.GetIsNonEmpty("Is_Vegetarian");
			mNonPersistableData.mHasVegetarianAlternative = row.GetIsNonEmpty("Generic_Vegetarian_Name");
			mNonPersistableData.mGenericVegetarianName = row.GetString("Generic_Vegetarian_Name");
			mNonPersistableData.mAllowFoodProcessor = row.GetIsNonEmpty("Allows_Food_Processor");
			mNonPersistableData.mCanBurn = row.GetIsNonEmpty("Can_Burn");
			mNonPersistableData.mCanSpoil = row.GetIsNonEmpty("Can_Spoil");
			mNonPersistableData.mAdultOnly = row.GetIsNonEmpty("AdultOnly");
			mNonPersistableData.mCookingSkillLevelRequired = row.GetInt("Level");
			mNonPersistableData.mLearnWhenReachCorrectLevel = row.GetIsNonEmpty("Auto_Learn");
			mNonPersistableData.mLearnable = row.GetBool("Learnable");
			if (mNonPersistableData.mLearnable)
			{
				NumLearnableRecipes++;
			}
			mNonPersistableData.mObjectToCreateInFridge = row.GetString("Create_In_Fridge");
			mNonPersistableData.mSkillChunk = row.GetFloat("Skill_Chunk");
			string text2 = row.GetString("Container_Type");
			mNonPersistableData.mSingleServingContainer = text2;
			mNonPersistableData.mGroupServingContainer = (text2.Contains("Plate") ? "PlateServing" : "BowlLarge");
			mNonPersistableData.mCanMakeSingleServing = row.GetIsNonEmpty("Can_Make_Single");
			mNonPersistableData.mCanMakeGroupServing = row.GetIsNonEmpty("Can_Make_Group");
			mNonPersistableData.mModelsAndMaterials.SingleServingFull = row.GetString("Single_Full");
			mNonPersistableData.mModelsAndMaterials.SingleServingFullBurnt = row.GetString("Single_Full_Burnt");
			mNonPersistableData.mModelsAndMaterials.SingleServingHalf = row.GetString("Single_Half");
			mNonPersistableData.mModelsAndMaterials.SingleServingHalfBurnt = row.GetString("Single_Half_Burnt");
			mNonPersistableData.mModelsAndMaterials.SingleServingEmpty = row.GetString("Single_Empty");
			mNonPersistableData.mModelsAndMaterials.SingleServingEmptyBurnt = row.GetString("Single_Empty_Burnt");
			mNonPersistableData.mModelsAndMaterials.GroupServingFull = row.GetString("Group_Full");
			mNonPersistableData.mModelsAndMaterials.GroupServingFullBurnt = row.GetString("Group_Full_Burnt");
			mNonPersistableData.mModelsAndMaterials.GroupServingHalf = row.GetString("Group_Half");
			mNonPersistableData.mModelsAndMaterials.GroupServingHalfBurnt = row.GetString("Group_Half_Burnt");
			mNonPersistableData.mModelsAndMaterials.GroupServingEmpty = row.GetString("Group_Empty");
			mNonPersistableData.mModelsAndMaterials.GroupServingEmptyBurnt = row.GetString("Group_Empty_Burnt");
			mNonPersistableData.mUtensil = row.GetString("Utensil");
			mNonPersistableData.mVFXNameFull = row.GetString("VFXName_Full");
			mNonPersistableData.mVFXNameHalf = row.GetString("VFXName_Half");
			mNonPersistableData.mAvailableForBreakfast = row.GetIsNonEmpty("Breakfast");
			mNonPersistableData.mAvailableForBrunch = row.GetIsNonEmpty("Brunch");
			mNonPersistableData.mAvailableForLunch = row.GetIsNonEmpty("Lunch");
			mNonPersistableData.mAvailableForDinner = row.GetIsNonEmpty("Dinner");
			mNonPersistableData.mIsDessert = row.GetIsNonEmpty("Dessert");
			mNonPersistableData.mIsPetFood = row.GetIsNonEmpty("PetFood");
			mNonPersistableData.mIsHarvestable = row.GetIsNonEmpty("Is_Harvestable");
			mNonPersistableData.mNumberPetFoodCreated = row.GetInt("Number_PetFood_Created");
			mNonPersistableData.mHarvestableName = row.GetString("Harvestable_Name");
			mNonPersistableData.mIsSnack = row.GetIsNonEmpty("Snack");
			mNonPersistableData.mIngredient1 = InitIngredient(row.GetString("Ingredient_1"));
			InitIngredient(row.GetString("Ingredient_2"));
			InitIngredient(row.GetString("Ingredient_3"));
			if (row.GetIsNonEmpty("Generic_Recipe_Name"))
			{
				mGenericName = row.GetString("Generic_Recipe_Name");
				mGenericName = "Gameplay/Excel/RecipeMasterList/Data:" + mGenericName;
			}
			else
			{
				mGenericName = mNonPersistableData.mSpecificName;
			}
			if (mNonPersistableData.mGenericVegetarianName == string.Empty)
			{
				mNonPersistableData.mGenericVegetarianName = mGenericName;
			}
			else
			{
				mNonPersistableData.mGenericVegetarianName = "Gameplay/Excel/RecipeMasterList/Data:" + mNonPersistableData.mGenericVegetarianName;
			}
			if (row.GetIsNonEmpty("Specific_Vegetarian_Name"))
			{
				mNonPersistableData.mSpecificVegetarianName = row.GetString("Specific_Vegetarian_Name");
				mNonPersistableData.mSpecificVegetarianName = "Gameplay/Excel/RecipeMasterList/Data:" + mNonPersistableData.mSpecificVegetarianName;
			}
			else
			{
				mNonPersistableData.mSpecificVegetarianName = mNonPersistableData.mGenericVegetarianName;
			}
			mNonPersistableData.mRegisterCost = row.GetInt("RegisterCost");
			mNonPersistableData.mVenueCost = row.GetInt("VenueCost");
			WorldName value = WorldName.Undefined;
			ParserFunctions.TryParseEnum(row["RequiredWorld"], out value, WorldName.Undefined);
			mNonPersistableData.mRequiredWorld = value;
			ProductVersion value2 = ProductVersion.Undefined;
			ParserFunctions.TryParseEnum(row["ModelCodeVersion"], out value2, ProductVersion.Undefined);
			mNonPersistableData.mModelCodeVersion = value2;
			ParserFunctions.TryParseEnum(row["CodeVersion"], out value2, ProductVersion.Undefined);
			if (value2 == ProductVersion.Undefined)
			{
				mNonPersistableData.mCodeVersion = mNonPersistableData.mModelCodeVersion;
			}
			else
			{
				mNonPersistableData.mCodeVersion = value2;
			}
			mNonPersistableData.mStoreVersion = ParserFunctions.ParseFloat(row["Version"], 1f);
			XmlDbData xmlDbData = LoadThisRecipesData();
			if (xmlDbData != null)
			{
				if (!IsSnack)
				{
					mNonPersistableData.mFoodTrayArrangement = LoadFoodTrayArrangement(xmlDbData);
					mNonPersistableData.mCuttingBoardPrepSteps = LoadCuttingBoardPrepSteps(xmlDbData);
				}
				mNonPersistableData.mCookingProcessData = LoadCookingProcess(xmlDbData, ModelsAndMaterials);
			}
		}

		private Recipe()
		{
		}

		private IngredientData InitIngredient(string ingredient)
		{
			if (ingredient == string.Empty)
			{
				return null;
			}
			IngredientData value = null;
			if (IngredientData.NameToDataMap.TryGetValue(ingredient, out value))
			{
				if (!Ingredients.ContainsKey(value))
				{
					Ingredients.Add(value, 0);
				}
				Ingredients[value] += 1;
				if (!value.CanBuyFromStore && !value.IsAbstract)
				{
					mNonPersistableData.mCanBuyAllIngredientsFromStore = false;
				}
				mNonPersistableData.mIngredientsAll.Add(value);
			}
			return value;
		}

		private static void AddNewRecipe(XmlDbRow row, bool isStore)
		{
			ProductVersion value;
			if ((!row.TryGetEnum("CodeVersion", out value, ProductVersion.BaseGame) && !row.TryGetEnum("ModelCodeVersion", out value, ProductVersion.BaseGame)) || !GameUtils.IsInstalled(value))
			{
				return;
			}
			if (isStore)
			{
				string text = row.GetString("Recipe_Name");
				text = "Gameplay/Excel/RecipeMasterList/Data:" + text;
				if (!Localization.HasLocalizationString(text))
				{
					return;
				}
			}
			Recipe recipe = new Recipe(row);
			if (!NameToRecipeHash.ContainsKey(recipe.Key))
			{
				Recipes.Add(recipe);
				if (recipe.IsSnack)
				{
					Snacks.Add(recipe);
				}
				else if (recipe.CookingSkillLevelRequired == 0 && recipe.Learnable)
				{
					IntroRecipes.Add(recipe);
				}
				if (recipe.GetDessertType() != DessertType.Undefined && recipe.Key != "Wedding Cake")
				{
					BakeSaleRecipes.Add(recipe);
				}
				NameToRecipeHash.Add(recipe.Key, recipe);
			}
		}

		public static void LoadRecipeData()
		{
			LoadRecipeData(XmlDbData.ReadData("RecipeMasterList"), false);
			LoadStoreResources();
			UIManager.NewHotInstallStoreRecipeMasterListData += LoadNewlyAddedRecipeRecord;
		}

		public static void LoadNewlyAddedRecipeRecord(ResourceKey[] keys)
		{
			LoadStoreResources();
		}

		private static void LoadStoreResources()
		{
			ResourceKey key = new ResourceKey(ResourceUtils.HashString64("RecipeMasterList_store"), 3843051623u, ResourceUtils.kStoreGroupId);
			XmlDbData xmlDbData = XmlDbData.ReadData(key, true);
			if (xmlDbData != null)
			{
				LoadRecipeData(xmlDbData, true);
			}
		}

		public static void LoadRecipeData(XmlDbData masterListData, bool isStore)
		{
			if (masterListData == null || masterListData.Tables == null || !masterListData.Tables.ContainsKey("Data"))
			{
				return;
			}
			XmlDbTable xmlDbTable = masterListData.Tables["Data"];
			foreach (XmlDbRow row in xmlDbTable.Rows)
			{
				AddNewRecipe(row, isStore);
			}
		}

		public static void Shutdown()
		{
			Recipes.Clear();
			Snacks.Clear();
			NameToRecipeHash.Clear();
		}

		private XmlDbData LoadThisRecipesData()
		{
			string mRecipeClass = mNonPersistableData.mRecipeClass;
			XmlDbData xmlDbData = null;
			if (!string.IsNullOrEmpty(mRecipeClass))
			{
				xmlDbData = XmlDbData.ReadData(mRecipeClass);
			}
			if (xmlDbData == null || xmlDbData.Tables == null)
			{
				if (IsSnack)
				{
					if (mDefaultSnackSpreadsheet == null)
					{
						mDefaultSnackSpreadsheet = XmlDbData.ReadData("SnackDefault");
					}
					xmlDbData = mDefaultSnackSpreadsheet;
				}
				else
				{
					if (mDefaultRecipeSpreadsheet == null)
					{
						mDefaultRecipeSpreadsheet = XmlDbData.ReadData("FoodDefault");
					}
					xmlDbData = mDefaultRecipeSpreadsheet;
				}
			}
			return xmlDbData;
		}

		private Dictionary<Slot, string> LoadFoodTrayArrangement(XmlDbData recipeSpreadsheet)
		{
			Dictionary<Slot, string> dictionary = null;
			if (!recipeSpreadsheet.Tables.ContainsKey("FoodTray"))
			{
				return null;
			}
			dictionary = new Dictionary<Slot, string>();
			XmlDbTable xmlDbTable = recipeSpreadsheet.Tables["FoodTray"];
			XmlDbRow xmlDbRow = xmlDbTable.Rows[0];
			string[] array = kFoodTraySlotNames;
			foreach (string text in array)
			{
				string text2 = xmlDbRow.GetString(text);
				if (text2 != string.Empty)
				{
					dictionary.Add(Slots.Hash(text), text2);
				}
			}
			return dictionary;
		}

		private List<CuttingBoardPrepStep> LoadCuttingBoardPrepSteps(XmlDbData recipeSpreadsheet)
		{
			List<CuttingBoardPrepStep> list = null;
			if (!recipeSpreadsheet.Tables.ContainsKey("CuttingBoard"))
			{
				return null;
			}
			list = new List<CuttingBoardPrepStep>();
			XmlDbTable xmlDbTable = recipeSpreadsheet.Tables["CuttingBoard"];
			foreach (XmlDbRow row in xmlDbTable.Rows)
			{
				CuttingBoardPrepStep cuttingBoardPrepStep = new CuttingBoardPrepStep(row);
				if (!cuttingBoardPrepStep.IsEmptyStep())
				{
					list.Add(cuttingBoardPrepStep);
					continue;
				}
				break;
			}
			return list;
		}

		private CookingProcessData LoadCookingProcess(XmlDbData recipeSpreadsheet, RecipeModelAndMaterialSet modelsAndMaterials)
		{
			if (!recipeSpreadsheet.Tables.ContainsKey("CookingProcess"))
			{
				return null;
			}
			return new CookingProcessData(recipeSpreadsheet.Tables["CookingProcess"], modelsAndMaterials);
		}

		public bool OnLoadFixup()
		{
			Recipe value;
			if (NameToRecipeHash.TryGetValue(Key, out value))
			{
				mNonPersistableData = value.mNonPersistableData;
				return true;
			}
			return false;
		}

		public static Recipe RandomRecipeOfSkillLevelRange(int skillLevelMin, int skillLevelMax)
		{
			return RandomRecipeOfSkillLevelRange(skillLevelMin, skillLevelMax, null);
		}

		public static Recipe RandomRecipeOfSkillLevelRange(int skillLevelMin, int skillLevelMax, Sim sim)
		{
			if (skillLevelMin > skillLevelMax)
			{
				return null;
			}
			Cooking cooking = ((sim != null) ? (sim.SkillManager.GetElement(SkillNames.Cooking) as Cooking) : null);
			List<Recipe> list = new List<Recipe>();
			foreach (Recipe recipe in Recipes)
			{
				if (recipe.CookingSkillLevelRequired >= skillLevelMin && recipe.CookingSkillLevelRequired <= skillLevelMax && recipe.Learnable && (cooking == null || !cooking.KnownRecipes.Contains(recipe.Key)))
				{
					list.Add(recipe);
				}
			}
			if (list.Count > 0)
			{
				return RandomUtil.GetRandomObjectFromList(list);
			}
			return null;
		}

		public bool Learn(Sim learner)
		{
			return Learn(learner, learner.SkillManager.GetSkill<Cooking>(SkillNames.Cooking));
		}

		public bool Learn(Sim learner, Cooking cookingSkill)
		{
			if (!IsSnack && Learnable && cookingSkill != null && cookingSkill.SkillLevel >= CookingSkillLevelRequired)
			{
				return cookingSkill.AddRecipe(this);
			}
			return false;
		}

		public void LearnFromEating(Sim learner)
		{
			if (learner.TraitManager.HasElement(TraitNames.NaturalCook))
			{
				Cooking skill = learner.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
				if (skill != null && RandomUtil.RandomChance01(1f - TraitTuning.NaturalCookTraitChanceToLearnRecipe * (float)CookingSkillLevelRequired))
				{
					Learn(learner, skill);
				}
			}
		}

		public bool IsAvailableFor(MealTime mealTime)
		{
			if (IsSnack || IsDessert || IsPetFood)
			{
				return true;
			}
			switch (mealTime)
			{
			case MealTime.DO_NOT_CHECK:
				return true;
			case MealTime.Breakfast:
				return AvailableForBreakfast;
			case MealTime.Brunch:
				return AvailableForBrunch;
			case MealTime.Lunch:
				return AvailableForLunch;
			case MealTime.Dinner:
				return AvailableForDinner;
			default:
				return false;
			}
		}

		public CanMakeFoodTestResult DoesLotHaveRightTech(bool lotHasCounter, bool lotHasStove, bool lotHasMicrowave, bool lotHasGrill, MealQuantity quantity)
		{
			if (CookingProcessData.UsesACounter && !lotHasCounter)
			{
				return CanMakeFoodTestResult.Fail_NeedCounter;
			}
			if (CookingProcessData.UsesAMicrowave || CookingProcessData.UsesAStove || CookingProcessData.UsesAGrill)
			{
				bool flag = false;
				if (CookingProcessData.UsesAMicrowave && lotHasMicrowave)
				{
					flag = true;
				}
				if (CookingProcessData.UsesAStove && lotHasStove)
				{
					flag = true;
				}
				if (CookingProcessData.UsesAGrill && lotHasGrill)
				{
					if (quantity != MealQuantity.Single)
					{
						flag = true;
					}
					else if (!flag)
					{
						return CanMakeFoodTestResult.Fail_CannotMakeGrillSingleServing;
					}
				}
				if (flag)
				{
					return CanMakeFoodTestResult.Pass;
				}
				return CanMakeFoodTestResult.Fail_NeedCookingTech;
			}
			return CanMakeFoodTestResult.Pass;
		}

		private bool RemoveIngredientFromList(List<Ingredient> list, IngredientData data, ref List<Ingredient> returnList)
		{
			foreach (Ingredient item in list)
			{
				if (data.IsIngredientMeOrAChildOfMe(item, null))
				{
					list.Remove(item);
					if (returnList != null)
					{
						returnList.Add(item);
					}
					return true;
				}
			}
			return false;
		}

		public static List<Ingredient> GetCookableIngredients(Inventory inventory)
		{
			SharedFridgeInventory sharedFridgeInventory = inventory.Owner as SharedFridgeInventory;
			if (sharedFridgeInventory != null && sharedFridgeInventory.OwnerHousehold != null && sharedFridgeInventory.OwnerHousehold.LotHome != null && sharedFridgeInventory.OwnerHousehold.LotHome.CountObjects<IFridge>() == 0)
			{
				return new List<Ingredient>();
			}
			return inventory.GetCookableIngredients();
		}

		public int CalculateCost(Sim sim)
		{
			if (!sim.IsSelectable)
			{
				return 0;
			}
			if (sim.Household == null || sim.Household.SharedFridgeInventory == null || sim.Household.SharedFridgeInventory.Inventory == null)
			{
				return 0;
			}
			Inventory inventory = sim.Inventory;
			Inventory inventory2 = sim.Household.SharedFridgeInventory.Inventory;
			return CalculateCost(GetCookableIngredients(inventory), GetCookableIngredients(inventory2));
		}

		public int CalculateCost(List<Ingredient> simIngredients, List<Ingredient> lotIngredients)
		{
			List<Ingredient> toRemoveFromSim = null;
			List<Ingredient> toRemoveFromFridge = null;
			List<IngredientData> remainingIngredients = null;
			return CalculateCost(simIngredients, lotIngredients, ref toRemoveFromSim, ref toRemoveFromFridge, out remainingIngredients);
		}

		public int CalculateCost(List<Ingredient> simIngredients, List<Ingredient> lotIngredients, ref List<Ingredient> toRemoveFromSim, ref List<Ingredient> toRemoveFromFridge, out List<IngredientData> remainingIngredients)
		{
			if (simIngredients == null || lotIngredients == null)
			{
				remainingIngredients = null;
				return 0;
			}
			remainingIngredients = BuildIngredientList(simIngredients, lotIngredients, ref toRemoveFromSim, ref toRemoveFromFridge);
			int num = 0;
			foreach (IngredientData remainingIngredient in remainingIngredients)
			{
				if (!remainingIngredient.IsAbstract)
				{
					if (!remainingIngredient.CanBuyFromStore)
					{
						return int.MinValue;
					}
					num += remainingIngredient.Price;
				}
				else
				{
					IngredientData cheapestIngredientOfAbstractType = IngredientData.GetCheapestIngredientOfAbstractType(remainingIngredient.Key, false);
					if (cheapestIngredientOfAbstractType != null)
					{
						num += cheapestIngredientOfAbstractType.Price;
					}
				}
			}
			return num + (int)Math.Ceiling((float)(num * kFridgeRestockingPriceMarkupPercentage) / 100f);
		}

		private List<IngredientData> BuildIngredientList(List<Ingredient> simIngredients, List<Ingredient> lotIngredients, ref List<Ingredient> toRemoveFromSim, ref List<Ingredient> toRemoveFromFridge)
		{
			List<Ingredient> list = new List<Ingredient>(simIngredients);
			List<Ingredient> list2 = new List<Ingredient>(lotIngredients);
			List<IngredientData> list3 = new List<IngredientData>(IngredientsAll);
			for (int i = 0; i < list3.Count; i++)
			{
				IngredientData data = list3[i];
				if (RemoveIngredientFromList(list, data, ref toRemoveFromSim) || RemoveIngredientFromList(list2, data, ref toRemoveFromFridge))
				{
					list3.RemoveAt(i);
					i--;
				}
			}
			return list3;
		}

		public bool CanMake(Sim cook)
		{
			if (MakeTestDelegate != null)
			{
				return MakeTestDelegate(cook);
			}
			return true;
		}

		public bool UseUpIngredientsFrom(Sim sim, ref List<Ingredient> chosenIngredients, MealQuantity quantity)
		{
			int num = 1;
			for (int i = 0; i < num; i++)
			{
				if (!UseUpIngredientsForOneServing(sim, ref chosenIngredients))
				{
					return false;
				}
			}
			return true;
		}

		private bool UseUpIngredientsForOneServing(Sim sim, ref List<Ingredient> chosenIngredients)
		{
			if (sim.Household == null || sim.Household.SharedFridgeInventory == null)
			{
				return false;
			}
			Inventory inventory = sim.Household.SharedFridgeInventory.Inventory;
			Inventory inventory2 = sim.Inventory;
			List<Ingredient> toRemoveFromFridge = new List<Ingredient>();
			List<Ingredient> toRemoveFromSim = new List<Ingredient>();
			List<IngredientData> remainingIngredients;
			int num = CalculateCost(GetCookableIngredients(inventory2), GetCookableIngredients(inventory), ref toRemoveFromSim, ref toRemoveFromFridge, out remainingIngredients);
			if (num == int.MinValue)
			{
				return false;
			}
			foreach (Ingredient item in toRemoveFromSim)
			{
				inventory2.RemoveByForce(item);
			}
			foreach (Ingredient item2 in toRemoveFromFridge)
			{
				inventory.RemoveByForce(item2);
			}
			chosenIngredients.AddRange(toRemoveFromSim);
			chosenIngredients.AddRange(toRemoveFromFridge);
			if (num > 0)
			{
				foreach (IngredientData item3 in remainingIngredients)
				{
					IngredientData data = item3;
					if (item3.IsAbstract)
					{
						data = IngredientData.GetCheapestIngredientOfAbstractType(item3.Key, true);
					}
					Ingredient ingredient = Ingredient.Create(data, kFridgeQualityOfIngredientsPurchased, false, false, PlayerDisclosure.Exposed);
					if (ingredient != null)
					{
						chosenIngredients.Add(ingredient);
					}
				}
				if (sim.Service is Butler)
				{
					Household household = sim.Household;
					if (sim.LotCurrent.Household != null)
					{
						household = sim.LotCurrent.Household;
					}
					if (num > household.FamilyFunds)
					{
						household.UnpaidBills += num;
						sim.ShowTNSIfSelectable(Localization.LocalizeString("Gameplay/Objects/CookingObjects/Food:NotEnoughMoneyUnpaidBills", sim, num), StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid, sim.ObjectId);
					}
					else
					{
						household.ModifyFamilyFunds(-num);
						Tutorialette.TriggerLesson(Lessons.Groceries, sim);
					}
				}
				else if (num > sim.FamilyFunds)
				{
					sim.UnpaidBills += num;
					sim.ShowTNSIfSelectable(Localization.LocalizeString("Gameplay/Objects/CookingObjects/Food:NotEnoughMoneyUnpaidBills", sim, num), StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid, sim.ObjectId);
				}
				else
				{
					sim.ModifyFunds(-num);
					Tutorialette.TriggerLesson(Lessons.Groceries, sim);
				}
			}
			return true;
		}

		public static IFoodContainer CreateRandomSnackAndPutInInventory(Sim sim)
		{
			List<Recipe> list = new List<Recipe>();
			foreach (Recipe snack in Snacks)
			{
				if (snack.Key != "Juice" && snack.Key != "IceCream")
				{
					list.Add(snack);
				}
			}
			return CreateRandomFoodAndPutInInventory(sim, list);
		}

		public static List<Recipe> GetListOfKnownGroupMeals(Sim sim, int defaultCookingSkill)
		{
			Cooking skill = sim.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
			int num = defaultCookingSkill;
			if (skill != null)
			{
				num = skill.SkillLevel;
			}
			List<Recipe> list = new List<Recipe>();
			foreach (Recipe recipe in Recipes)
			{
				if (recipe.CanMakeGroupServing && recipe.CookingSkillLevelRequired <= num)
				{
					list.Add(recipe);
				}
			}
			return list;
		}

		public static IFoodContainer CreateRandomGroupMealAndPutInInventory(Sim sim)
		{
			List<Recipe> listOfKnownGroupMeals = GetListOfKnownGroupMeals(sim, 1);
			return CreateRandomFoodAndPutInInventory(sim, listOfKnownGroupMeals, true);
		}

		public static IFoodContainer CreateRandomFoodAndPutInInventory(Sim sim)
		{
			Cooking skill = sim.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
			if (skill != null)
			{
				List<Recipe> list = new List<Recipe>();
				foreach (Recipe recipe in Recipes)
				{
					if (skill.KnownRecipes.Contains(recipe.Key))
					{
						list.Add(recipe);
					}
				}
				return CreateRandomFoodAndPutInInventory(sim, list);
			}
			return CreateRandomFoodAndPutInInventory(sim, Snacks);
		}

		public static IFoodContainer CreateRandomFoodAndPutInInventory(Sim sim, List<Recipe> recipes)
		{
			return CreateRandomFoodAndPutInInventory(sim, recipes, false);
		}

		public static IFoodContainer CreateRandomFood(Sim sim, List<Recipe> recipes, bool bGroupMeal)
		{
			Recipe randomObjectFromList = RandomUtil.GetRandomObjectFromList(recipes);
			IFoodContainer result = null;
			if (randomObjectFromList != null)
			{
				bool flag = bGroupMeal && randomObjectFromList.CanMakeGroupServing;
				result = randomObjectFromList.CreateFinishedFood((!flag) ? MealQuantity.Single : MealQuantity.Group, Quality.Neutral);
			}
			return result;
		}

		public static IFoodContainer CreateRandomFoodAndPutInInventory(Sim sim, List<Recipe> recipes, bool bGroupMeal)
		{
			IFoodContainer foodContainer = CreateRandomFood(sim, recipes, bGroupMeal);
			if (foodContainer != null)
			{
				sim.Inventory.TryToAdd(foodContainer);
			}
			return foodContainer;
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality)
		{
			return CreateFinishedFood(quantity, quality, null);
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality, bool forceVegetarian)
		{
			return CreateFinishedFood(quantity, quality, null, forceVegetarian);
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality, Sim preparer)
		{
			return CreateFinishedFood(quantity, quality, preparer, Math.Max(5, Cooking.RecipeLevelFoodPoints[CookingSkillLevelRequired]), false);
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality, Sim preparer, bool forceVegetarian)
		{
			return CreateFinishedFood(quantity, quality, preparer, Math.Max(5, Cooking.RecipeLevelFoodPoints[CookingSkillLevelRequired]), forceVegetarian);
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality, Sim preparer, int foodPoints)
		{
			return CreateFinishedFood(quantity, quality, preparer, foodPoints, false);
		}

		public IFoodContainer CreateFinishedFood(MealQuantity quantity, Quality quality, Sim preparer, int foodPoints, bool forceVegetarian)
		{
			IFoodContainer foodContainer = null;
			if (!Snacks.Contains(this))
			{
				if (quantity == MealQuantity.Single)
				{
					foodContainer = GlobalFunctions.CreateObject(SingleServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ) as IFoodContainer;
				}
				else if (quantity == MealQuantity.Group && SingleServingContainer == "PlateChild")
				{
					foodContainer = GlobalFunctions.CreateObject(SingleServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ, "Sims3.Gameplay.Objects.CookingObjects.PlateServing", null) as IFoodContainer;
				}
				else if (quantity == MealQuantity.Group)
				{
					foodContainer = GlobalFunctions.CreateObject(GroupServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ) as IFoodContainer;
					if (preparer != null)
					{
						Punishment.ApplyAbsolvingActionToSim(preparer, Punishment.AbsolvingActionType.CookingGroupServingOfFood);
					}
				}
			}
			else
			{
				foodContainer = GlobalFunctions.CreateObject(ObjectToCreateInFridge, ModelCodeVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) as IFoodContainer;
			}
			if (foodContainer != null)
			{
				foodContainer.CreateFinishedFoodFromRecipe(this, quantity, quality, foodPoints, preparer, forceVegetarian);
			}
			return foodContainer;
		}

		public IFoodContainer CreateFinishedFoodOnSilverPlatterEP10(MealQuantity quantity, Quality quality, Sim preparer, int foodPoints, bool forceVegetarian)
		{
			IFoodContainer foodContainer = null;
			foodContainer = (Snacks.Contains(this) ? (GlobalFunctions.CreateObject(ObjectToCreateInFridge, ModelCodeVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) as IFoodContainer) : (GlobalFunctions.CreateObjectOutOfWorld("platterServingSilver", ProductVersion.EP10) as IFoodContainer));
			if (foodContainer != null)
			{
				foodContainer.CreateFinishedFoodFromRecipe(this, quantity, quality, foodPoints, preparer, forceVegetarian);
			}
			return foodContainer;
		}

		public DessertType GetDessertType()
		{
			DessertType result = DessertType.Undefined;
			if (SingleServingContainer == "PlateChild")
			{
				result = (Key.Contains("Chocolate") ? DessertType.Chocolate : ((!Key.Contains("Vanilla")) ? DessertType.Other : DessertType.Vanilla));
			}
			return result;
		}

		public override string ToString()
		{
			return GenericName;
		}

		public ThumbnailKey GetThumbnailKey(ThumbnailSize size)
		{
			return GetThumbnailKey(size, false);
		}

		public ThumbnailKey GetThumbnailKey(ThumbnailSize size, bool bIsBurnt)
		{
			string modelName;
			string geometryState;
			string materialName;
			ProductVersion productVersion;
			ParserFunctions.ParseModelGeoStateMaterialNames(ModelsAndMaterials.SingleServingFull, out modelName, out geometryState, out materialName, out productVersion);
			return new ThumbnailKey(UIUtils.GetModelResourceKey(modelName, productVersion), size, 900885707u, bIsBurnt ? 3280370738u : 782826392u);
		}

		public ThumbnailKey GetThumbnailKey()
		{
			string modelName;
			string geometryState;
			string materialName;
			ProductVersion productVersion;
			ParserFunctions.ParseModelGeoStateMaterialNames(ModelsAndMaterials.SingleServingFull, out modelName, out geometryState, out materialName, out productVersion);
			return new ThumbnailKey(UIUtils.GetModelResourceKey(modelName, productVersion), ThumbnailSize.Medium, 900885707u, (materialName != null) ? ResourceUtils.HashString32(materialName) : 0u);
		}
	}
}
