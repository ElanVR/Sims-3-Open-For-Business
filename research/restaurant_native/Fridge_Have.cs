using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.Appliances
{
	public class Fridge_Have : Interaction<Sim, Fridge>, ICookingInteraction, IPetWatchableFoodInteraction
	{
		public class Definition : FoodMenuInteractionDefinition<Fridge, Fridge_Have>
		{
			public Definition()
			{
			}

			public Definition(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool bWasHaveSomething, int cost)
				: base(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, bWasHaveSomething, cost)
			{
			}

			protected override FoodMenuInteractionDefinition<Fridge, Fridge_Have> Create(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool bWasHaveSomething, int cost)
			{
				return new Definition(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, bWasHaveSomething, cost);
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim sim, Fridge fridge, List<InteractionObjectPair> results)
			{
				if (sim == null)
				{
					return;
				}
				bool lotHasCounter = Food.LotHasUsableCounter(fridge.LotCurrent);
				bool lotHasStove = Food.LotHasUsableStove(fridge.LotCurrent);
				bool lotHasMicrowave = Food.LotHasUsableMicrowave(fridge.LotCurrent);
				bool lotHasGrill = Food.LotHasUsableGrill(fridge.LotCurrent);
				Lot lotCurrent = fridge.LotCurrent;
				if (lotCurrent == sim.LotHome || (lotCurrent.IsResidentialLot && sim.Household.IsGreetedOnLot(lotCurrent, ObjectGuid.InvalidObjectGuid)))
				{
					AddFoodPrepInteractions(iop, sim, results, null);
				}
				Food.StringIndices stringIndex;
				if ((sim.HasTrait(TraitNames.PartyAnimal) || sim.BuffManager.HasElement(BuffNames.Blizzard)) && Party.IsInvolvedInAnyTypeOfParty(sim))
				{
					stringIndex = Food.StringIndices.PartySnack;
				}
				else if (sim.HasTrait(TraitNames.Evil))
				{
					stringIndex = Food.StringIndices.EvilSnack;
				}
				else if (sim.HasTrait(TraitNames.EnvironmentallyConscious))
				{
					stringIndex = Food.StringIndices.OrganicSnack;
				}
				else if (sim.HasTrait(TraitNames.Good))
				{
					stringIndex = Food.StringIndices.GoodSnack;
				}
				else
				{
					stringIndex = ((!sim.TraitManager.HasElement(TraitNames.Mooch) || lotCurrent == sim.LotHome) ? Food.StringIndices.HaveSnack : Food.StringIndices.MoochSnack);
				}
				string[] menuPath = new string[1] { Food.GetString(stringIndex) + Localization.Ellipsis };
				InteractionObjectPair interactionObjectPair = null;
				foreach (Recipe snack in Recipe.Snacks)
				{
					if ((snack.CookingProcessData.UsesAMicrowave && sim.SimDescription.ChildOrBelow) || (snack.AdultOnly && (sim.SimDescription.TeenOrBelow || sim.SimDescription.IsPregnant)) || Fridge.sExcludeList.Contains(snack.Key))
					{
						continue;
					}
					switch (snack.Key)
					{
					case "VampireJuice":
					case "VampireJuiceEP7":
						if (!sim.SimDescription.IsVampire)
						{
							continue;
						}
						break;
					case "PineappleJuice":
					case "VirginPineappleJuice":
					case "CoconutJuice":
					case "VirginCoconutJuice":
						continue;
					}
					if (snack.DoesLotHaveRightTech(lotHasCounter, lotHasStove, lotHasMicrowave, lotHasGrill, Recipe.MealQuantity.Single) == Recipe.CanMakeFoodTestResult.Pass)
					{
						interactionObjectPair = new InteractionObjectPair(Create(snack.GenericName, snack, menuPath, null, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, 0), iop.Target);
						results.Add(interactionObjectPair);
					}
				}
			}

			protected override bool SpecificTest(Sim a, Fridge target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.FridgeInventory == null && target.LotCurrent != null && !target.LotCurrent.IsCommunityLot)
				{
					return false;
				}
				if (isAutonomous && a.SimDescription.IsRobot)
				{
					return false;
				}
				if (ChosenRecipe != null)
				{
					Recipe.CanMakeFoodTestResult result = Food.CanMake(ChosenRecipe, true, true, Recipe.MealTime.DO_NOT_CHECK, Repetition, target.LotCurrent, a, Quantity, Cost, ObjectClickedOn);
					return Food.PrepareTestResultCheckAndGrayedOutPieMenuSet(a, ChosenRecipe, result, ref greyedOutTooltipCallback);
				}
				return !target.InUse;
			}

			static Definition()
			{
				Maid.AddInappropriateAction(TryFindSnack, false);
			}

			private static InteractionObjectPair TryFindSnack(MaidSituation situation)
			{
				Fridge[] objects = Queries.GetObjects<Fridge>(situation.Lot);
				if (objects == null || objects.Length == 0)
				{
					return null;
				}
				List<InteractionObjectPair> list = new List<InteractionObjectPair>();
				Fridge randomObjectFromList = RandomUtil.GetRandomObjectFromList(objects);
				if (randomObjectFromList != null)
				{
					bool lotHasCounter = Food.LotHasUsableCounter(randomObjectFromList.LotCurrent);
					bool lotHasStove = Food.LotHasUsableStove(randomObjectFromList.LotCurrent);
					bool lotHasMicrowave = Food.LotHasUsableMicrowave(randomObjectFromList.LotCurrent);
					bool lotHasGrill = Food.LotHasUsableGrill(randomObjectFromList.LotCurrent);
					foreach (Recipe snack in Recipe.Snacks)
					{
						if ((!snack.CookingProcessData.UsesAMicrowave || !situation.Worker.SimDescription.ChildOrBelow) && snack.DoesLotHaveRightTech(lotHasCounter, lotHasStove, lotHasMicrowave, lotHasGrill, Recipe.MealQuantity.Single) == Recipe.CanMakeFoodTestResult.Pass)
						{
							InteractionObjectPair item = new InteractionObjectPair((Singleton as Definition).Create(snack.GenericName, snack, null, null, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, 0), randomObjectFromList);
							list.Add(item);
						}
					}
				}
				if (list.Count == 0)
				{
					return null;
				}
				return RandomUtil.GetRandomObjectFromList(list);
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Appliances/Fridge_Have";

		public Recipe ChosenRecipe;

		public GameObject ObjectClickedOn;

		public Recipe.MealDestination Destination;

		public Recipe.MealQuantity Quantity = Recipe.MealQuantity.Single;

		public Recipe.MealRepetition Repetition;

		public string MenuText;

		public string[] MenuPath;

		protected ImpassableRegion mImpassableRegion = new ImpassableRegion();

		protected bool mbWasHaveSomething;

		private IPartOfCookingProcess mThingToPrepareOrEat;

		public static readonly InteractionDefinition Singleton = new Definition();

		public bool IsPreparingGroupServing
		{
			get
			{
				return Quantity == Recipe.MealQuantity.Group;
			}
		}

		public bool Watchable
		{
			get
			{
				PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
				if (petWatchableCookingHelper != null)
				{
					return petWatchableCookingHelper.Watchable;
				}
				return false;
			}
		}

		public bool AllowsThrowScrap
		{
			get
			{
				return false;
			}
		}

		public bool IsCooking
		{
			get
			{
				return true;
			}
		}

		public int NumWatchingPets
		{
			get
			{
				PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
				if (petWatchableCookingHelper != null)
				{
					return petWatchableCookingHelper.NumWatchingPets;
				}
				return 0;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/Appliances/Fridge_Have:" + name, parameters);
		}

		private bool ShouldCookFor(Sim sim)
		{
			if (sim.Household == Actor.Household)
			{
				return true;
			}
			return sim.IsGreetedOnLot(Actor.LotHome);
		}

		protected virtual void Initialize(ref InteractionInstanceParameters parameters)
		{
			Definition definition = parameters.InteractionDefinition as Definition;
			MenuText = definition.MenuText;
			MenuPath = definition.MenuPath;
			mbWasHaveSomething = definition.WasHaveSomething;
			Destination = definition.Destination;
			Quantity = definition.Quantity;
			if (definition.ChosenRecipe == null)
			{
				if (Autonomous && Actor.SimDescription.IsVampire)
				{
					if (GameUtils.IsInstalled(ProductVersion.EP7))
					{
						ChosenRecipe = Recipe.NameToRecipeHash["VampireJuiceEP7"];
					}
					else
					{
						ChosenRecipe = Recipe.NameToRecipeHash["VampireJuice"];
					}
				}
				else if (Autonomous && Actor.SimDescription.IsZombie)
				{
					ChosenRecipe = Recipe.NameToRecipeHash["BrainFreeze"];
				}
				else
				{
					Lot lotCurrent = parameters.Actor.LotCurrent;
					if (lotCurrent != null && lotCurrent.GetSims(ShouldCookFor).Count > 1)
					{
						Quantity = Recipe.MealQuantity.Group;
					}
					ChosenRecipe = Food.ChooseRecipeRandomly(parameters.Target.LotCurrent, parameters.Actor as Sim, parameters.Autonomous, null, Quantity);
					if (!ChosenRecipe.CanMakeGroupServing && Quantity == Recipe.MealQuantity.Group)
					{
						Quantity = Recipe.MealQuantity.Single;
					}
				}
				ObjectClickedOn = parameters.Target as GameObject;
			}
			else
			{
				ChosenRecipe = definition.ChosenRecipe;
				ObjectClickedOn = definition.ObjectClickedOn;
				Repetition = definition.Repetition;
			}
		}

		public override void Init(ref InteractionInstanceParameters parameters)
		{
			base.Init(ref parameters);
			Initialize(ref parameters);
		}

		public override bool OnLoadFixup()
		{
			bool flag = base.OnLoadFixup();
			if (flag && ChosenRecipe != null)
			{
				flag = ChosenRecipe.OnLoadFixup();
			}
			return flag;
		}

		public override string GetInteractionName()
		{
			return LocalizeString("HaveInteractionName", Actor.HasTrait(TraitNames.Vegetarian) ? ChosenRecipe.GenericVegetarianName : ChosenRecipe.GenericName);
		}

		protected override void CleanupAfterExitReason()
		{
			if (Actor.IsHoldingAnything())
			{
				if (Actor.CarryStateMachine == null)
				{
					CarrySystem.EnterWhileHolding(Actor, Actor.GetObjectInRightHand() as ICarryable);
				}
				Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
			}
			base.CleanupAfterExitReason();
		}

		public override void Cleanup()
		{
			mImpassableRegion.Cleanup();
			mImpassableRegion = null;
			base.Cleanup();
		}

		protected override bool Run()
		{
			if (CheckForCancelAndCleanup())
			{
				return false;
			}
			if (!Target.RouteToOpen(this, true))
			{
				return false;
			}
			if (Target.InUse)
			{
				Actor.AddExitReason(ExitReason.RouteFailed);
				return false;
			}
			mImpassableRegion.AddMember(Actor);
			mImpassableRegion.AddMember(Target);
			mImpassableRegion.UpdateFootprint();
			StandardEntry();
			if (Actor.SimDescription.TeenOrAbove && !ChosenRecipe.IsSnack)
			{
				Actor.SkillManager.AddElement(SkillNames.Cooking);
			}
			bool flag = true;
			List<Ingredient> chosenIngredients = new List<Ingredient>();
			if (ChosenRecipe.UseUpIngredientsFrom(Actor, ref chosenIngredients, Quantity) || Actor.IsNPC)
			{
				Fridge.EnterStateMachine(this);
				IRemovableFromFridgeAsInitialRecipeStep removableFromFridgeAsInitialRecipeStep = GlobalFunctions.CreateObjectOutOfWorld(ChosenRecipe.ObjectToCreateInFridge, ChosenRecipe.ModelCodeVersion) as IRemovableFromFridgeAsInitialRecipeStep;
				if (removableFromFridgeAsInitialRecipeStep == null)
				{
					return false;
				}
				GameObject gameObject = removableFromFridgeAsInitialRecipeStep as GameObject;
				gameObject.AddToUseList(Actor);
				try
				{
					Target.PutOnFridgeShelf(gameObject);
					mThingToPrepareOrEat = removableFromFridgeAsInitialRecipeStep as IPartOfCookingProcess;
					mThingToPrepareOrEat.CookingProcess = new CookingProcess(ChosenRecipe, chosenIngredients, ObjectClickedOn, Target.LotCurrent, Destination, Quantity, Repetition, MenuText, MenuPath, removableFromFridgeAsInitialRecipeStep as IPartOfCookingProcess, Actor);
					removableFromFridgeAsInitialRecipeStep.InitializeForRecipe(ChosenRecipe, false);
					CookingProcess.MoveToNextStep(removableFromFridgeAsInitialRecipeStep as IPartOfCookingProcess, Actor);
					SetActor(removableFromFridgeAsInitialRecipeStep.ActorNameForFridge, gameObject);
					if (mbWasHaveSomething)
					{
						AnimateSim("Ponder");
					}
					AnimateSim("Remove - " + removableFromFridgeAsInitialRecipeStep.ActorNameForFridge);
					TriggerWatchCookingReactionBroadcaster();
				}
				catch
				{
					gameObject.Destroy();
					throw;
				}
				CarrySystem.EnterWhileHolding(Actor, removableFromFridgeAsInitialRecipeStep, false);
				if (CheckForCancelAndCleanup())
				{
					return false;
				}
				if (Actor.HasTrait(TraitNames.NaturalCook))
				{
					TraitTipsManager.ShowTraitTip(13271263770231522448uL, Actor, TraitTipsManager.TraitTipCounterIndex.NaturalCook, TraitTipsManager.kNaturalCookCountOfMealsCooked);
				}
				if (Actor.HasTrait(TraitNames.Vegetarian))
				{
					TraitTipsManager.ShowTraitTip(13271263770231522928uL, Actor, TraitTipsManager.TraitTipCounterIndex.Vegetarian, TraitTipsManager.kVegetarianCountOfMealsCooked);
				}
				PushNextInteraction(removableFromFridgeAsInitialRecipeStep, gameObject);
				AnimateSim("Exit - Standing");
			}
			else
			{
				flag = false;
			}
			StandardExit();
			if (flag)
			{
				ActiveTopic.AddToSim(Actor, "Has Made Food");
			}
			return flag;
		}

		private PetWatchableFoodInteractionHelper GetPetWatchableCookingHelper()
		{
			if (mThingToPrepareOrEat != null && mThingToPrepareOrEat.CookingProcess != null)
			{
				return mThingToPrepareOrEat.CookingProcess.PetWatchableCookingHelper;
			}
			return null;
		}

		public void RegisterPetWatching(Sim pet)
		{
			PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
			if (petWatchableCookingHelper != null)
			{
				petWatchableCookingHelper.RegisterPetWatching(pet);
			}
		}

		public void UnregisterPetWatching(Sim pet)
		{
			PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
			if (petWatchableCookingHelper != null)
			{
				petWatchableCookingHelper.UnregisterPetWatching(pet);
			}
		}

		protected void TriggerWatchCookingReactionBroadcaster()
		{
			PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
			if (petWatchableCookingHelper != null)
			{
				petWatchableCookingHelper.TriggerReactionBroadcaster(Actor);
			}
		}

		public void RegisterUserDirectedThrowScrap(Sim pet)
		{
			PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
			if (petWatchableCookingHelper != null)
			{
				petWatchableCookingHelper.RegisterUserDirectedThrowScrap(pet);
			}
		}

		public List<Sim> GetWatchingPets()
		{
			PetWatchableFoodInteractionHelper petWatchableCookingHelper = GetPetWatchableCookingHelper();
			if (petWatchableCookingHelper != null)
			{
				return petWatchableCookingHelper.GetWatchingPets();
			}
			return new List<Sim>();
		}

		protected virtual void PushNextInteraction(IRemovableFromFridgeAsInitialRecipeStep thingToEatOrPrepare, GameObject thingToEatOrPrepareAsScriptObject)
		{
			Actor.InteractionQueue.PushAsContinuation(thingToEatOrPrepare.FollowupInteraction, thingToEatOrPrepareAsScriptObject, true);
		}
	}
}
