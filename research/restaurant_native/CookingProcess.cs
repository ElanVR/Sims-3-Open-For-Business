using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Resort;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI.CAS;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	[Persistable]
	public class CookingProcess : IPersistPostLoad, IExportableContent
	{
		private const uint kCookingProcessKey = 101577449u;

		private const uint kRemainingCookingProcessKey = 101577450u;

		private const uint kCurrentStepKey = 101577451u;

		private const uint kOwnerKey = 101577452u;

		private const uint kRecipeKey = 101577454u;

		private const uint kCookTimeLeftMinutesKey = 101577455u;

		private const uint kOvercookMinutesKey = 101577456u;

		private const uint kFoodPointsKey = 101577457u;

		private const uint kBuffStrengthKey = 101577458u;

		private const uint kQualityKey = 101577478u;

		private const uint kFoodStateKey = 101577479u;

		private const uint kIsSpoiledKey = 101577480u;

		private const uint kNaturalCookEnhancedKey = 101577481u;

		private const uint kSweetenedUpStrengthKey = 101511947u;

		private const uint kBornToCookEnhancedKey = 201632987u;

		private const uint kDestinationKey = 101577482u;

		private const uint kQuantityKey = 101577483u;

		private const uint kObjectClickedOnKey = 101577485u;

		private const uint kPreparedByVegetarianKey = 101577487u;

		private const uint kIsReplicatedKey = 119442431u;

		private const uint kIsDirtyKey = 119442541u;

		private const uint kIsLeftoverKey = 119442550u;

		private const uint kIsCookedOnCheapStoveKey = 119442571u;

		private const uint kPreparerSimDescriptionId = 149335920u;

		public List<CookingStep> RemainingCookingProcess;

		public CookingStep CurrentStep = CookingStep.None;

		public IPartOfCookingProcess Owner;

		private SimDescription mPreparer;

		[Persistable(false)]
		private IMiniSimDescription mPreparerCachedNonPersistable;

		private ulong mPreparerId;

		[Persistable(false)]
		public Recipe Recipe;

		private string mRecipeKey;

		public float CookTimeLeftMinutes;

		public float OvercookMinutes;

		public int FoodPoints;

		public int BuffStrength;

		public int SweetenedUpStrength = -1;

		public Quality Quality = Quality.Neutral;

		public FoodCookState FoodState;

		public bool IsDirty;

		public bool IsSpoiled;

		public bool IsLeftover;

		public bool IsCookedOnCheapStove;

		public bool NaturalCookEnhanced;

		public bool BornToCookEnhanced;

		public bool StartedByVegetarian;

		public bool IsReplicated;

		public bool IsOrganic;

		public bool IsVampireFood;

		public bool IsMermaidFood;

		public Recipe.MealDestination Destination;

		public Recipe.MealQuantity Quantity = Recipe.MealQuantity.Single;

		public Recipe.MealRepetition Repetition;

		public readonly string MenuText;

		public readonly string[] MenuPath;

		public GameObject ObjectClickedOn;

		public List<CookedIngredient> ChosenIngredients;

		public string RecipeNameFinal;

		public PetWatchableFoodInteractionHelper PetWatchableCookingHelper = new PetWatchableFoodInteractionHelper(true);

		[Tunable]
		private static float kStarChefBuffStrengthMultiplier = 1.2f;

		[Tunable]
		private static float kCookTimeMultiplierForWorldClassChef = 0.5f;

		private EventListener mStateChangedListener;

		public ulong PreparerId
		{
			get
			{
				return mPreparerId;
			}
		}

		public IMiniSimDescription Preparer
		{
			get
			{
				if (mPreparerCachedNonPersistable == null || mPreparerCachedNonPersistable.SimDescriptionId != mPreparerId)
				{
					mPreparerCachedNonPersistable = SimDescription.Find(mPreparerId);
					if (mPreparerCachedNonPersistable == null)
					{
						mPreparerCachedNonPersistable = MiniSimDescription.Find(mPreparerId);
					}
				}
				return mPreparerCachedNonPersistable;
			}
		}

		public bool IsDoneCooking
		{
			get
			{
				if (Recipe != null && Recipe.IsSnack && !(Owner is SnackMicrowaveMeal) && !(Owner is SnackMicrowaveOnlyMeal))
				{
					return true;
				}
				return CookTimeLeftMinutes <= 0f;
			}
		}

		public float CookTimeInMinutes
		{
			get
			{
				if (Quantity == Recipe.MealQuantity.Single)
				{
					return Food.BaseCookMinutesSingleServing;
				}
				return Food.BaseCookMinutesGroupServing;
			}
		}

		public string RecipeKey
		{
			get
			{
				return mRecipeKey;
			}
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(101577449u);
			if (RemainingCookingProcess != null)
			{
				int[] array = new int[RemainingCookingProcess.Count];
				for (int i = 0; i < RemainingCookingProcess.Count; i++)
				{
					array[i] = (int)RemainingCookingProcess[i];
				}
				propertyStreamWriter.WriteInt32(101577450u, array);
			}
			propertyStreamWriter.WriteInt32(101577451u, (int)CurrentStep);
			if (Owner != null)
			{
				propertyStreamWriter.WriteInt32(101577452u, objIdTable.GetIndex(Owner.ObjectId));
			}
			propertyStreamWriter.WriteString(101577454u, mRecipeKey);
			propertyStreamWriter.WriteFloat(101577455u, CookTimeLeftMinutes);
			propertyStreamWriter.WriteFloat(101577456u, OvercookMinutes);
			propertyStreamWriter.WriteInt32(101577457u, FoodPoints);
			propertyStreamWriter.WriteInt32(101577458u, BuffStrength);
			propertyStreamWriter.WriteInt32(101577478u, (int)Quality);
			propertyStreamWriter.WriteInt32(101577479u, (int)FoodState);
			propertyStreamWriter.WriteInt32(101577482u, (int)Destination);
			propertyStreamWriter.WriteInt32(101577483u, (int)Quantity);
			propertyStreamWriter.WriteInt32(101511947u, SweetenedUpStrength);
			if (ObjectClickedOn != null)
			{
				propertyStreamWriter.WriteInt32(101577485u, objIdTable.GetIndex(ObjectClickedOn.ObjectId));
			}
			propertyStreamWriter.WriteBool(101577480u, IsSpoiled);
			propertyStreamWriter.WriteBool(101577481u, NaturalCookEnhanced);
			propertyStreamWriter.WriteBool(201632987u, BornToCookEnhanced);
			propertyStreamWriter.WriteBool(101577487u, StartedByVegetarian);
			propertyStreamWriter.WriteBool(119442431u, IsReplicated);
			propertyStreamWriter.WriteBool(119442541u, IsDirty);
			propertyStreamWriter.WriteBool(119442550u, IsLeftover);
			propertyStreamWriter.WriteBool(119442571u, IsCookedOnCheapStove);
			propertyStreamWriter.WriteUint64(149335920u, mPreparerId);
			writer.CommitChild();
			return true;
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			IPropertyStreamReader child = reader.GetChild(101577449u);
			if (child == null)
			{
				return false;
			}
			bool flag = true;
			int[] values;
			child.ReadInt32(101577450u, out values);
			int value;
			child.ReadInt32(101577451u, out value, 12);
			int value2;
			child.ReadInt32(101577452u, out value2, -1);
			child.ReadString(101577454u, out mRecipeKey, "");
			child.ReadFloat(101577455u, out CookTimeLeftMinutes, 0f);
			child.ReadFloat(101577456u, out OvercookMinutes, 0f);
			child.ReadInt32(101577457u, out FoodPoints, 0);
			child.ReadInt32(101577458u, out BuffStrength, 0);
			int value3;
			child.ReadInt32(101577478u, out value3, 5);
			int value4;
			child.ReadInt32(101577479u, out value4, 1);
			int value5;
			child.ReadInt32(101577482u, out value5, 0);
			int value6;
			child.ReadInt32(101577483u, out value6, 1);
			child.ReadInt32(101511947u, out SweetenedUpStrength, -1);
			Repetition = Recipe.MealRepetition.MakeOne;
			int value7;
			child.ReadInt32(101577485u, out value7, -1);
			child.ReadBool(101577480u, out IsSpoiled, false);
			child.ReadBool(101577481u, out NaturalCookEnhanced, false);
			child.ReadBool(201632987u, out BornToCookEnhanced, false);
			child.ReadBool(101577487u, out StartedByVegetarian, false);
			child.ReadBool(119442431u, out IsReplicated, false);
			child.ReadBool(119442541u, out IsDirty, false);
			child.ReadBool(119442550u, out IsLeftover, false);
			child.ReadBool(119442571u, out IsCookedOnCheapStove, false);
			child.ReadUint64(149335920u, out mPreparerId, 0uL);
			if (flag)
			{
				if (values != null)
				{
					RemainingCookingProcess = new List<CookingStep>();
					foreach (int num in values)
					{
						if (Enum.IsDefined(typeof(CookingStep), num))
						{
							RemainingCookingProcess.Add((CookingStep)num);
						}
					}
				}
				else
				{
					RemainingCookingProcess = null;
				}
				if (Enum.IsDefined(typeof(CookingStep), value))
				{
					CurrentStep = (CookingStep)value;
				}
				if (Enum.IsDefined(typeof(Quality), value3))
				{
					Quality = (Quality)value3;
				}
				if (Enum.IsDefined(typeof(FoodCookState), value4))
				{
					FoodState = (FoodCookState)value4;
				}
				if (Enum.IsDefined(typeof(Recipe.MealDestination), value5))
				{
					Destination = (Recipe.MealDestination)value5;
				}
				if (Enum.IsDefined(typeof(Recipe.MealQuantity), value6))
				{
					Quantity = (Recipe.MealQuantity)value6;
				}
				if (value2 != -1)
				{
					ObjectGuid objID = objIdTable[value2];
					Owner = GameObject.GetObject(objID) as IPartOfCookingProcess;
				}
				if (value7 != -1)
				{
					ObjectGuid objID2 = objIdTable[value7];
					ObjectClickedOn = GameObject.GetObject(objID2);
				}
				PersistPostLoad();
				if (Recipe == null)
				{
					flag = false;
				}
				else
				{
					RecipeNameFinal = GetFinalRecipeName();
				}
			}
			return flag;
		}

		public float BuffDuration()
		{
			if (BuffStrength >= Cooking.AmazingMealBuffTuning.kBuffThreshold)
			{
				return Cooking.AmazingMealBuffTuning.kBuffDuration;
			}
			if (BuffStrength >= Cooking.GreatMealBuffTuning.kBuffThreshold)
			{
				return Cooking.GreatMealBuffTuning.kBuffDuration;
			}
			return Cooking.GoodMealBuffTuning.kBuffDuration;
		}

		public void PersistPostLoad()
		{
			Recipe value;
			if (mRecipeKey != null && Recipe.NameToRecipeHash.TryGetValue(mRecipeKey, out value))
			{
				Recipe = value;
				AddObjectListeners();
			}
			if (mPreparer != null)
			{
				mPreparerId = mPreparer.SimDescriptionId;
				mPreparer = null;
			}
		}

		public CookingProcess()
		{
		}

		public CookingProcess(Recipe recipe, List<Ingredient> ingredientsUsed, GameObject objectClickedOn, Lot lot, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, string menuText, string[] menuPath, IPartOfCookingProcess owner, Sim simWhoStartedCooking)
			: this(recipe, ingredientsUsed, objectClickedOn, lot, destination, quantity, repetition, menuText, menuPath, owner, simWhoStartedCooking, false)
		{
		}

		public CookingProcess(Recipe recipe, List<Ingredient> ingredientsUsed, GameObject objectClickedOn, Lot lot, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, string menuText, string[] menuPath, IPartOfCookingProcess owner, Sim simWhoStartedCooking, bool forceVegetarian)
		{
			ObjectClickedOn = objectClickedOn;
			AddObjectListeners();
			SetCookingProcessForObjectType(recipe, (objectClickedOn != null) ? objectClickedOn.GetType() : null, lot);
			Recipe = recipe;
			mRecipeKey = ((recipe != null) ? recipe.Key : null);
			if (ingredientsUsed != null)
			{
				ChosenIngredients = new List<CookedIngredient>();
				foreach (Ingredient item in ingredientsUsed)
				{
					ChosenIngredients.Add(item.ConvertToCookedIngredient());
					item.Destroy();
				}
			}
			Destination = destination;
			Quantity = quantity;
			Repetition = repetition;
			MenuText = menuText;
			MenuPath = menuPath;
			Owner = owner;
			StartedByVegetarian = forceVegetarian || (simWhoStartedCooking != null && simWhoStartedCooking.HasTrait(TraitNames.Vegetarian));
			IsOrganic = simWhoStartedCooking != null && simWhoStartedCooking.HasTrait(TraitNames.EnvironmentallyConscious);
			RecipeNameFinal = GetFinalRecipeName();
			if (ChosenIngredients != null)
			{
				foreach (CookedIngredient chosenIngredient in ChosenIngredients)
				{
					string ingredientKey = chosenIngredient.IngredientKey;
					if (ingredientKey == "VampireFruit")
					{
						IsVampireFood = true;
					}
					else if (ingredientKey == "Kelp")
					{
						IsMermaidFood = true;
					}
				}
			}
			Cooking cooking = ((simWhoStartedCooking != null) ? simWhoStartedCooking.SkillManager.GetSkill<Cooking>(SkillNames.Cooking) : null);
			if (cooking != null && cooking.IsWorldClassChef())
			{
				CookTimeLeftMinutes = CookTimeInMinutes * kCookTimeMultiplierForWorldClassChef;
			}
			else
			{
				CookTimeLeftMinutes = CookTimeInMinutes;
			}
		}

		private CookingProcess(CookingProcess cp, IPartOfCookingProcess owner, bool copyQuantity)
		{
			Recipe = cp.Recipe;
			mRecipeKey = ((Recipe != null) ? Recipe.Key : null);
			ChosenIngredients = cp.ChosenIngredients;
			SetFinalPreparer(cp.Preparer);
			StartedByVegetarian = cp.StartedByVegetarian;
			NaturalCookEnhanced = cp.NaturalCookEnhanced;
			SweetenedUpStrength = cp.SweetenedUpStrength;
			BornToCookEnhanced = cp.BornToCookEnhanced;
			RecipeNameFinal = cp.RecipeNameFinal;
			BuffStrength = cp.BuffStrength;
			FoodPoints = cp.FoodPoints;
			FoodState = cp.FoodState;
			IsSpoiled = cp.IsSpoiled;
			IsLeftover = cp.IsLeftover;
			IsDirty = cp.IsDirty;
			IsCookedOnCheapStove = cp.IsCookedOnCheapStove;
			IsReplicated = cp.IsReplicated;
			Quality = cp.Quality;
			Owner = owner;
			Destination = cp.Destination;
			if (copyQuantity)
			{
				Quantity = cp.Quantity;
			}
			IsVampireFood = cp.IsVampireFood;
			IsMermaidFood = cp.IsMermaidFood;
			ObjectClickedOn = cp.ObjectClickedOn;
			AddObjectListeners();
		}

		public void SetFinalPreparer(IMiniSimDescription sim)
		{
			if (sim != null)
			{
				mPreparerId = sim.SimDescriptionId;
			}
		}

		protected virtual string GetFinalRecipeName()
		{
			string entryKey = (StartedByVegetarian ? Recipe.SpecificVegetarianNameKey : Recipe.SpecificNameKey);
			string text;
			if (ChosenIngredients == null)
			{
				text = (StartedByVegetarian ? Recipe.GenericVegetarianName : Recipe.GenericName);
			}
			else
			{
				text = Localization.LocalizeString(entryKey, GetSpecificIngredientName(Recipe.Ingredient1));
			}
			if (IsOrganic)
			{
				return Localization.LocalizeString("Gameplay/Objects/CookingObjects/Food:RecipeWithOrganic", text);
			}
			return text;
		}

		private string GetSpecificIngredientName(IngredientData typeOfIngredient1)
		{
			foreach (CookedIngredient chosenIngredient in ChosenIngredients)
			{
				if (ItemTypes.IsOfType(chosenIngredient.IngredientKey, typeOfIngredient1.Key))
				{
					return chosenIngredient.Data.Name;
				}
			}
			return "";
		}

		private void SetCookingProcessForObjectType(Recipe recipe, Type typeOfObjectClickedOn, Lot lot)
		{
			if (recipe == null || lot == null)
			{
				return;
			}
			List<CookingStepsAndTargetPair> list = new List<CookingStepsAndTargetPair>();
			if (typeOfObjectClickedOn == null || Reflection.IsTypeAssignableFrom(typeof(Fridge), typeOfObjectClickedOn))
			{
				bool flag = recipe.CookingProcessData.UsesAStove && Food.LotHasUsableStove(lot);
				bool flag2 = recipe.CookingProcessData.UsesAMicrowave && Food.LotHasUsableMicrowave(lot);
				bool flag3 = recipe.CookingProcessData.UsesAGrill && Food.LotHasUsableGrill(lot);
				List<CookingStepsAndTargetPair> list2 = new List<CookingStepsAndTargetPair>();
				foreach (CookingStepsAndTargetPair orderOfSteps in recipe.CookingProcessData.OrderOfStepsList)
				{
					if (orderOfSteps.PrimaryCookObjectType == typeof(Fridge))
					{
						list.Add(orderOfSteps);
					}
					else if (recipe.CookingProcessData.UsesAStove && flag && orderOfSteps.PrimaryCookObjectType == typeof(Stove))
					{
						list.Add(orderOfSteps);
					}
					else if (recipe.CookingProcessData.UsesAGrill && flag3 && orderOfSteps.PrimaryCookObjectType == typeof(Grill) && Quantity == Recipe.MealQuantity.Group)
					{
						list.Add(orderOfSteps);
					}
					else if (recipe.CookingProcessData.UsesAMicrowave && flag2 && orderOfSteps.PrimaryCookObjectType == typeof(Microwave) && list.Count == 0)
					{
						list2.Add(orderOfSteps);
					}
				}
				if (list.Count == 0)
				{
					list.AddRange(list2);
				}
			}
			else
			{
				foreach (CookingStepsAndTargetPair orderOfSteps2 in recipe.CookingProcessData.OrderOfStepsList)
				{
					if (Reflection.IsTypeAssignableFrom(orderOfSteps2.PrimaryCookObjectType, typeOfObjectClickedOn))
					{
						list.Add(orderOfSteps2);
					}
				}
			}
			CookingStepsAndTargetPair cookingStepsAndTargetPair = null;
			if (list.Count > 0)
			{
				cookingStepsAndTargetPair = RandomUtil.GetRandomObjectFromList(list);
			}
			if (cookingStepsAndTargetPair == null)
			{
				RemainingCookingProcess = new List<CookingStep>(recipe.CookingProcessData.OrderOfStepsList[0].Steps);
			}
			else
			{
				RemainingCookingProcess = new List<CookingStep>(cookingStepsAndTargetPair.Steps);
			}
		}

		public static void PostWorldRecipeCheck()
		{
			IPartOfCookingProcess[] objects = Queries.GetObjects<IPartOfCookingProcess>();
			foreach (IPartOfCookingProcess partOfCookingProcess in objects)
			{
				if (partOfCookingProcess.CookingProcess != null && partOfCookingProcess.CookingProcess.Recipe == null)
				{
					partOfCookingProcess.OnRecipeUninstalled();
					if (Sims3.SimIFace.Objects.IsValid(partOfCookingProcess.ObjectId))
					{
						partOfCookingProcess.SetObjectToReset();
					}
				}
			}
		}

		public static void TrySetCancellationOfMakeMany(Sim actor, IPartOfCookingProcess target)
		{
			if (actor.HasExitReason() && target != null && target.CookingProcess != null)
			{
				target.CookingProcess.Repetition = Recipe.MealRepetition.MakeOne;
			}
		}

		public static void MoveToNextStep(IPartOfCookingProcess cookingObject, Sim cook)
		{
			CookingProcess cookingProcess = cookingObject.CookingProcess;
			if (cookingProcess.RemainingCookingProcess == null)
			{
				cookingProcess.CurrentStep = CookingStep.Done;
				return;
			}
			cookingProcess.CurrentStep = cookingProcess.RemainingCookingProcess[0];
			cookingProcess.RemainingCookingProcess.RemoveAt(0);
			if (cookingProcess.RemainingCookingProcess.Count == 0)
			{
				cookingProcess.RemainingCookingProcess = null;
			}
		}

		public void CompletedMakingARecipe(Sim cook, ICookingAppliance applianceUsed)
		{
			SetQualityAndFoodPoints(cook, this, applianceUsed);
			ClearObjectListeners();
		}

		private static void SetQualityAndFoodPoints(Sim cook, CookingProcess p, ICookingAppliance applianceUsed)
		{
			p.SetFinalPreparer(cook.SimDescription);
			Cooking skill = cook.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
			if (skill == null && !(applianceUsed is FutureFoodSynthesizer))
			{
				return;
			}
			if (applianceUsed is FutureFoodSynthesizer)
			{
				p.UpdateQuality();
				p.FoodPoints = 0;
				FutureFoodSynthesizer futureFoodSynthesizer = applianceUsed as FutureFoodSynthesizer;
				if (futureFoodSynthesizer.mMachineSprayed)
				{
					p.Quality = Quality.Bad;
				}
				else if (futureFoodSynthesizer.LotCurrent.IsCommunityLot)
				{
					p.Quality = Quality.Great;
				}
				else if (futureFoodSynthesizer.mImproveMealQualityIndex == 0)
				{
					p.Quality = Quality.Neutral;
				}
				else
				{
					p.Quality = FutureFoodSynthesizer.QualityLevelsForImproveQuality[futureFoodSynthesizer.mImproveMealQualityIndex - 1];
				}
				return;
			}
			if (p.FoodState != FoodCookState.Burnt)
			{
				int num = Cooking.RecipeLevelFoodPoints[p.Recipe.CookingSkillLevelRequired];
				int num2 = (int)skill.GetFoodPointsFromRecipePractice(p.Recipe);
				int num3 = 0;
				int num4 = ((applianceUsed != null) ? applianceUsed.ApplianceBonusFoodPoints : 0);
				int num5 = (p.NaturalCookEnhanced ? TraitTuning.NaturalCookTraitEnhanceFoodPoints : 0);
				int num6 = (p.BornToCookEnhanced ? TraitTuning.BornToCookTraitEnhanceFoodPoints : 0);
				int num7 = 0;
				if (cook.HasTrait(TraitNames.Perfectionist))
				{
					num7 = TraitTuning.PerfectionistTraitEnhanceFoodPoints;
					cook.PlayReaction(ReactionTypes.Mwah, ReactionSpeed.AfterInteraction);
				}
				if (p.ChosenIngredients != null)
				{
					foreach (CookedIngredient chosenIngredient in p.ChosenIngredients)
					{
						num3 += chosenIngredient.GetFoodPoints();
					}
				}
				p.FoodPoints = num2 + num + num3 + num4 + num5 + num6 + num7;
				if (applianceUsed != null)
				{
					p.FoodPoints = (int)((float)p.FoodPoints * applianceUsed.ApplianceFoodPointMultiplier);
				}
				if (cook.BuffManager.HasElement(BuffNames.SuperiorEquipment))
				{
					p.FoodPoints = (int)((float)p.FoodPoints * FridgeReward.kFridgeRewardFoodPointMultiplier);
				}
				if (p.Quantity == Recipe.MealQuantity.Group)
				{
					p.FoodPoints = (int)((float)p.FoodPoints * Food.QualityMultiplierForServedFood);
				}
			}
			else
			{
				p.FoodPoints = Food.NumFoodPointsBurnt;
			}
			p.UpdateQuality();
			if (p.FoodState != FoodCookState.Burnt)
			{
				if (skill.IsStarChef())
				{
					p.BuffStrength = (int)(kStarChefBuffStrengthMultiplier * (float)p.BuffStrength);
				}
				if (p.Quality != Quality.Perfect && skill.IsMenuMaven())
				{
					p.Quality++;
				}
				if (p.Quality != Quality.Perfect && cook.TraitManager.HasElement(TraitNames.EfficientChip))
				{
					p.Quality++;
				}
			}
			skill.SimMadeRecipe(p.Recipe, p.FoodPoints, p.Quality, (applianceUsed != null) ? applianceUsed.ApplianceCookingSkillMultiplier : 1f);
		}

		public void UpdateQuality()
		{
			Quality = Cooking.GetQualityFromFoodPoints(Recipe, FoodPoints);
			BuffStrength = Cooking.MealQualityToBuffStrengthMap[Quality];
		}

		public static void MoveCookingProcessToNextObject(IPartOfCookingProcess currentObject, IPartOfCookingProcess nextObject)
		{
			nextObject.CookingProcess = currentObject.CookingProcess;
			currentObject.CookingProcess = null;
			nextObject.CookingProcess.Owner = nextObject;
		}

		private void AddObjectListeners()
		{
			if (ObjectClickedOn != null)
			{
				ObjectClickedOn.ObjectDisposed += ObjectClickedOnDestroyed;
				mStateChangedListener = EventTracker.AddListener(EventTypeId.kObjectStateChanged, ObjectClickedOnDestroyed, null, ObjectClickedOn);
			}
		}

		private void ClearObjectListeners()
		{
			if (ObjectClickedOn != null)
			{
				ObjectClickedOn.ObjectDisposed -= ObjectClickedOnDestroyed;
			}
			EventTracker.RemoveListener(mStateChangedListener);
			mStateChangedListener = null;
		}

		private void ObjectClickedOnDestroyed(GameObject objectToDispose)
		{
			ObjectClickedOn = null;
			ClearObjectListeners();
		}

		public ListenerAction ObjectClickedOnDestroyed(Event e)
		{
			ObjectClickedOn = null;
			mStateChangedListener = null;
			return ListenerAction.Remove;
		}

		public bool CookedFor(List<Sim> actorsUsingMe, float simMinutesPassed)
		{
			Sim sim = ((actorsUsingMe.Count > 0) ? actorsUsingMe[0] : null);
			if (FoodState == FoodCookState.Uncooked)
			{
				CookTimeLeftMinutes -= simMinutesPassed;
				if (CookTimeLeftMinutes <= 0f)
				{
					CookTimeLeftMinutes = 0f;
					FoodState = FoodCookState.Cooked;
					Owner.FoodCookStateChanged(FoodState);
					return true;
				}
			}
			else
			{
				OvercookMinutes += simMinutesPassed;
				ICookingAppliance cookingAppliance = Owner.Parent as ICookingAppliance;
				if (cookingAppliance == null)
				{
					return false;
				}
				if (!Recipe.CanBurn)
				{
					return false;
				}
				if (cookingAppliance.CanBurn && FoodState != FoodCookState.Burnt && OvercookMinutes >= cookingAppliance.MinutesUntilBurning && (OvercookMinutes < cookingAppliance.MinutesUntilFire || !cookingAppliance.CanCatchFire) && (sim == null || !sim.TraitManager.HasElement(TraitNames.NaturalCook)))
				{
					FoodState = FoodCookState.Burnt;
					Owner.FoodCookStateChanged(FoodState);
					if (sim != null)
					{
						EventTracker.SendEvent(EventTypeId.kBurntMeal, sim);
						TraitFunctions.TraitReactionOnFailure(sim, ReactionSpeed.AfterInteraction, Origin.FromBurningFood);
					}
					return true;
				}
				if (cookingAppliance.CanCatchFire && OvercookMinutes >= cookingAppliance.MinutesUntilFire && (sim == null || !sim.TraitManager.HasElement(TraitNames.NaturalCook)))
				{
					FireManager.AddFire(cookingAppliance as GameObject);
					cookingAppliance.StopCooking();
				}
			}
			return false;
		}

		public bool InteractionTest(Sim cook, IGameObject target)
		{
			if ((target.InUse && target.Parent != cook) || target.LotCurrent == null)
			{
				return false;
			}
			if (!Recipe.IsSnack && (!cook.IsNPC || !(target is Grillable)))
			{
				Cooking skill = cook.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
				if ((skill == null && Recipe.CookingSkillLevelRequired > 0) || (skill != null && skill.SkillLevel < Recipe.CookingSkillLevelRequired))
				{
					return false;
				}
			}
			if ((Owner != null && Owner.Charred) || (Owner.Parent != null && !(Owner.Parent is ISurface) && Owner.Parent.Charred))
			{
				return false;
			}
			return true;
		}

		public static void ErrorInvalidStep(IPartOfCookingProcess target, string whereErrorOccurred)
		{
		}

		public string GetPieMenuNameForCooking()
		{
			if (IsDoneCooking)
			{
				return "Get " + RecipeNameFinal;
			}
			return "Continue Cooking";
		}

		public string GetDestinationObjectNameForFinishedFood()
		{
			if (Quantity == Recipe.MealQuantity.Single)
			{
				return Recipe.SingleServingContainer;
			}
			return Recipe.GroupServingContainer;
		}

		public ServingContainer CreateFinishedFood(IPartOfCookingProcess objectGeneratedFrom, bool showFoodProp)
		{
			if (objectGeneratedFrom.CookingProcess.Quantity == Recipe.MealQuantity.Single)
			{
				return CreateSingleServingOfFood(objectGeneratedFrom, showFoodProp);
			}
			return CreateGroupServingOfFood(objectGeneratedFrom, showFoodProp);
		}

		public ServingContainer CloneFood()
		{
			ServingContainer servingContainer = null;
			if (Recipe.IsSnack)
			{
				servingContainer = GlobalFunctions.CreateObject(Recipe.ObjectToCreateInFridge, Vector3.OutOfWorld, 0, Vector3.UnitZ) as ServingContainer;
			}
			else if (Quantity == Recipe.MealQuantity.Single)
			{
				servingContainer = GlobalFunctions.CreateObject(Recipe.SingleServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ) as ServingContainer;
			}
			else if (Quantity == Recipe.MealQuantity.Group)
			{
				servingContainer = GlobalFunctions.CreateObject(Recipe.GroupServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ) as ServingContainer;
			}
			if (servingContainer != null)
			{
				servingContainer.CookingProcess = new CookingProcess(this, servingContainer, true);
				servingContainer.InitializeForRecipe(Recipe, false);
				if (!IsSpoiled)
				{
					servingContainer.StartSpecialVFX();
				}
				else
				{
					servingContainer.StartSpoiledVFX();
				}
			}
			return servingContainer;
		}

		private ServingContainer CreateGroupServingOfFood(IPartOfCookingProcess objectGeneratedFrom, bool showFoodProp)
		{
			string scriptClass = null;
			if (objectGeneratedFrom != null && objectGeneratedFrom.LotCurrent != null && objectGeneratedFrom.LotCurrent.IsCommunityLot)
			{
				scriptClass = "Sims3.Gameplay.Objects.CookingObjects.PlatePaperServing";
			}
			ServingContainer servingContainer = GlobalFunctions.CreateObject(Recipe.GroupServingContainer, Vector3.Origin, 0, Vector3.UnitZ, scriptClass, null) as ServingContainer;
			servingContainer.CookingProcess = new CookingProcess(objectGeneratedFrom.CookingProcess, servingContainer, true);
			servingContainer.CreateFoodOrSetMaterial(showFoodProp);
			return servingContainer;
		}

		public ServingContainerSingle CreateSingleServingOfFood(IPartOfCookingProcess objectGeneratedFrom, bool showFoodProp)
		{
			return CreateSingleServingOfFood(objectGeneratedFrom, showFoodProp, false);
		}

		public virtual ServingContainerSingle CreateSingleServingOfFood(IPartOfCookingProcess objectGeneratedFrom, bool showFoodProp, bool bFromGroupServing)
		{
			string scriptClass = null;
			if (objectGeneratedFrom != null)
			{
				if ((objectGeneratedFrom.LotCurrent != null && objectGeneratedFrom.LotCurrent.IsCommunityLot) || objectGeneratedFrom is PlatePaperServing)
				{
					scriptClass = "Sims3.Gameplay.Objects.CookingObjects.PlatePaper";
				}
				else if (objectGeneratedFrom.CookingProcess.RecipeKey == "HorseGranola")
				{
					scriptClass = "Sims3.Gameplay.Objects.CookingObjects.HorseGranolaPlate";
				}
			}
			ServingContainerSingle servingContainerSingle = GlobalFunctions.CreateObject(Recipe.SingleServingContainer, Vector3.OutOfWorld, 0, Vector3.UnitZ, scriptClass, null) as ServingContainerSingle;
			if (bFromGroupServing)
			{
				InitSingleServingFromGroupServing(servingContainerSingle, objectGeneratedFrom as ServingContainerGroup);
			}
			else
			{
				servingContainerSingle.CookingProcess = new CookingProcess(objectGeneratedFrom.CookingProcess, servingContainerSingle, true);
			}
			servingContainerSingle.CreateFoodOrSetMaterial(showFoodProp);
			servingContainerSingle.StartSpecialVFX();
			if (objectGeneratedFrom.Parent is ResortBuffetTable)
			{
				servingContainerSingle.MakeResortFood();
			}
			return servingContainerSingle;
		}

		protected void InitSingleServingFromGroupServing(ServingContainerSingle singleContainer, ServingContainerGroup groupContainer)
		{
			singleContainer.CookingProcess = new CookingProcess(groupContainer.CookingProcess, singleContainer, false);
			singleContainer.InitSpoilageState(groupContainer);
			singleContainer.AddHerb(groupContainer.AddedHerb);
		}
	}
}
