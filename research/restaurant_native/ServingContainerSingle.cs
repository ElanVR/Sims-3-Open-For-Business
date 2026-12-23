using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Resort;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public abstract class ServingContainerSingle : ServingContainer, IEdible, ICantUseAnimatedSittingSocialsWhenUsing, IRemovableFromFridgeAsInitialRecipeStep, ICarryable, IBaseCarryable, IHasRouteRadius, ISingleServingContainer, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public class LickClean : Interaction<Sim, ServingContainerSingle>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainerSingle, LickClean>
			{
				protected override bool Test(Sim a, ServingContainerSingle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.InUse)
					{
						return false;
					}
					if ((a.TraitManager.HasElement(TraitNames.Slob) || a.TraitManager.HasElement(TraitNames.StinkySim)) && target.CookingProcess != null && target.IsEmpty)
					{
						return !target.HasBeenLicked;
					}
					return false;
				}
			}

			private sealed class ForceDefinition : InteractionDefinition<Sim, ServingContainerSingle, LickClean>
			{
				protected override bool Test(Sim a, ServingContainerSingle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.InUse)
					{
						return false;
					}
					if (target.CookingProcess != null && target.IsEmpty)
					{
						return !target.HasBeenLicked;
					}
					return false;
				}

				static ForceDefinition()
				{
					Maid.AddInappropriateAction(new ForceDefinition(), false);
				}
			}

			private const string kLickVFXName = "foodSloppyLicking";

			public static readonly InteractionDefinition Singleton = new Definition();

			private VisualEffect mLickVFX;

			private void StartLickVFX(StateMachineClient smc, IEvent evt)
			{
				mLickVFX = VisualEffect.Create("foodSloppyLicking" + Target.CookingProcess.Recipe.NameForVFX);
				mLickVFX.ParentTo(Actor, Sim.FXJoints.LowerLip);
				mLickVFX.Start();
			}

			private void StopLickVFX(StateMachineClient smc, IEvent evt)
			{
				if (mLickVFX != null)
				{
					mLickVFX.Stop();
					mLickVFX.Dispose();
				}
			}

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				StandardEntry(false);
				BeginCommodityUpdates();
				ReactionBroadcaster reactionBroadcaster = new ReactionBroadcaster(Actor, kLickDishBroadcastParams, BuffSmelly.OnEnterBroadcastCallback, BuffSmelly.OnExitBroadcastCallback);
				EnterStateMachine("LickDishClean", "Enter", "x", "dish");
				SetParameter("isBowl", Target is Bowl);
				AddOneShotScriptEventHandler(601u, StartLickVFX);
				AddOneShotScriptEventHandler(602u, StopLickVFX);
				AnimateSim("Lick");
				AnimateSim("Exit");
				EndCommodityUpdates(true);
				if (Target.IsSpoiled && RandomUtil.RandomChance01(TraitTuning.SlobTraitChanceToThrowUpSpoiledFood))
				{
					Actor.PlayReaction(ReactionTypes.Retch, ReactionSpeed.ImmediateWithoutOverlay);
				}
				CarrySystem.PutDown(Actor, SurfaceType.Normal);
				Target.HasBeenLicked = true;
				reactionBroadcaster.Dispose();
				StandardExit(false);
				return true;
			}
		}

		private sealed class FeedToPet : Interaction<Sim, ServingContainerSingle>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainerSingle, FeedToPet>
			{
				private Sim mPetToFeed;

				public Sim PetToFeed
				{
					get
					{
						return mPetToFeed;
					}
				}

				public Definition()
				{
				}

				private Definition(Sim petToFeed)
				{
					mPetToFeed = petToFeed;
				}

				protected override bool Test(Sim a, ServingContainerSingle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!ReserructFromAmbrosia.IsEdibleAmbrosiaFood(target))
					{
						return false;
					}
					if (GetPetGhosts(a, target).Count >= 1)
					{
						return true;
					}
					return false;
				}

				protected override string GetInteractionName(Sim actor, ServingContainerSingle target, InteractionObjectPair iop)
				{
					if (PetToFeed != null)
					{
						return LocalizeString("FeedAmbrosiaTo", PetToFeed);
					}
					return LocalizeString("AmbrosiaMany");
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim a, ServingContainerSingle target, List<InteractionObjectPair> results)
				{
					List<Sim> petGhosts = GetPetGhosts(a, target);
					if (petGhosts.Count == 1)
					{
						results.Add(new InteractionObjectPair(new Definition(petGhosts[0]), target));
					}
					else if (petGhosts.Count > 1)
					{
						results.Add(iop);
					}
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					listObjs = null;
					headers = null;
					NumSelectableRows = 0;
					List<Sim> petGhosts = GetPetGhosts(parameters.Actor, parameters.Target);
					if (petGhosts.Count == 1)
					{
						base.PopulatePieMenuPicker(ref parameters, out listObjs, out headers, out NumSelectableRows);
					}
					else if (petGhosts.Count > 1)
					{
						NumSelectableRows = 1;
						PopulateSimPicker(ref parameters, out listObjs, out headers, petGhosts, false);
					}
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/ServingContainerSingle/FeedToPet";

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/ServingContainerSingle/FeedToPet:" + name, parameters);
			}

			public static List<Sim> GetPetGhosts(IActor actor, IGameObject target)
			{
				Lot lot = ((!target.InInventory) ? target.LotCurrent : actor.LotCurrent);
				List<Sim> list = new List<Sim>();
				foreach (Sim animal in lot.GetAnimals())
				{
					if (animal.SimDescription.IsGhost)
					{
						list.Add(animal);
					}
				}
				return list;
			}

			protected override bool Run()
			{
				Sim sim = null;
				if (SelectedObjects != null && SelectedObjects.Count > 0)
				{
					sim = SelectedObjects[0] as Sim;
				}
				if (sim == null)
				{
					Definition definition = InteractionDefinition as Definition;
					if (definition != null)
					{
						sim = definition.PetToFeed;
					}
				}
				if (sim == null)
				{
					return false;
				}
				if (Target.InInventory)
				{
					if (!CarrySystem.PickUpFromSimInventory(Actor, Target))
					{
						return false;
					}
					CarrySystem.PutDownOnFloor(Actor);
				}
				else if (Target.Parent != null)
				{
					if (!CarrySystem.PickUp(Actor, Target))
					{
						return false;
					}
					CarrySystem.PutDownOnFloor(Actor);
				}
				else if (!Actor.RouteToObjectRadius(Target, 1f))
				{
					return false;
				}
				Actor.RouteTurnToFace(sim.Position);
				Actor.PlaySoloAnimation("a_soc_callOver_x");
				InteractionInstance entry = ReserructFromAmbrosia.Singleton.CreateInstance(Target, sim, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), false, true);
				return sim.InteractionQueue.AddNext(entry);
			}

			protected override bool RunFromInventory()
			{
				return Run();
			}
		}

		private sealed class ReserructFromAmbrosia : Interaction<Sim, ServingContainerSingle>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainerSingle, ReserructFromAmbrosia>
			{
				protected override bool Test(Sim a, ServingContainerSingle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.SimDescription.IsGhost)
					{
						return IsEdibleAmbrosiaFood(target);
					}
					return false;
				}
			}

			private const float kHorseRouteRadius = 0.99f;

			private const float kFoalRouteRadius = 0.7f;

			private const float kPetRouteRadius = 0.5f;

			private const float kSmallPetRouteRadius = 0.2f;

			public static readonly InteractionDefinition Singleton = new Definition();

			public static bool IsEdibleAmbrosiaFood(ServingContainerSingle target)
			{
				if (target.IsEmpty)
				{
					return false;
				}
				if (target.Spoiled)
				{
					return false;
				}
				CookingProcess cookingProcess = target.CookingProcess;
				if (cookingProcess == null || cookingProcess.RecipeKey != "Ambrosia")
				{
					return false;
				}
				return true;
			}

			protected override bool Run()
			{
				float radius;
				switch (Actor.SimDescription.GetCASAGSAvailabilityFlags())
				{
				case CASAGSAvailabilityFlags.CatChild:
				case CASAGSAvailabilityFlags.DogChild:
				case CASAGSAvailabilityFlags.LittleDogChild:
					radius = 0.2f;
					break;
				case CASAGSAvailabilityFlags.HorseChild:
					radius = 0.7f;
					break;
				case CASAGSAvailabilityFlags.HorseAdult:
				case CASAGSAvailabilityFlags.HorseElder:
					radius = 0.99f;
					break;
				default:
					radius = 0.5f;
					break;
				}
				if (!Actor.RouteToObjectRadiusAndCheckInUse(Target, radius))
				{
					return false;
				}
				if (!IsEdibleAmbrosiaFood(Target))
				{
					return false;
				}
				StandardEntry();
				BeginCommodityUpdates();
				Actor.PlaySoloAnimation("ad2o_eat_ambrosia_x", ProductVersion.EP5);
				while (!Target.IsEmpty)
				{
					Target.DecrementFoodUnits();
				}
				Target.FinishedEatingCallback(Actor);
				EndCommodityUpdates(true);
				StandardExit();
				return true;
			}
		}

		private const string kVFXSteamName = "plateSteam";

		private const string kVFXSmokeName = "plateSmoke";

		private const uint kFoodUnitsLeftKey = 101589867u;

		private const uint kHasBeenLickedKey = 101589868u;

		private bool mFromResortBuffetTable;

		protected int FoodUnitsLeft = Food.FoodUnitsFullServing;

		protected bool HasBeenLicked;

		protected bool mbFromFoodTruck;

		[TunableComment("Broadcaster for slobs licking dishes clean and disgusting other non-slob sims.")]
		[Tunable]
		private static ReactionBroadcasterParams kLickDishBroadcastParams = new ReactionBroadcasterParams();

		[Tunable]
		[TunableComment("Range: Sim minutes.  Description:  Minutes after a Sim finishes a meal that the empty plate is considered dirty.")]
		private static float kMinutesUntilDirty = 45f;

		public virtual string ActorNameForTakeAServing
		{
			get
			{
				return "Plate";
			}
		}

		public string FoodName
		{
			get
			{
				if (CookingProcess != null)
				{
					return CookingProcess.RecipeNameFinal;
				}
				return string.Empty;
			}
		}

		public Recipe Recipe
		{
			get
			{
				if (CookingProcess != null)
				{
					return CookingProcess.Recipe;
				}
				return null;
			}
		}

		public bool IsEmpty
		{
			get
			{
				return !HasFoodLeft();
			}
		}

		public bool IsDrinkable
		{
			get
			{
				return false;
			}
		}

		public bool Spoiled
		{
			get
			{
				return IsSpoiled;
			}
		}

		public bool CountsAsFood
		{
			get
			{
				return true;
			}
		}

		public virtual bool CanPutDownToEat
		{
			get
			{
				return true;
			}
		}

		public virtual bool CanBeCleanedUp
		{
			get
			{
				return true;
			}
		}

		public virtual string UtensilName
		{
			get
			{
				if (CookingProcess != null)
				{
					return CookingProcess.Recipe.Utensil;
				}
				return null;
			}
		}

		public virtual UtensilType UtensilType
		{
			get
			{
				if (CookingProcess != null)
				{
					if (CookingProcess.Recipe.Utensil == "hand")
					{
						return UtensilType.hand;
					}
					return UtensilType.fork;
				}
				return UtensilType.fork;
			}
		}

		public virtual string EatLoopStateName
		{
			get
			{
				return "Loop Eat";
			}
		}

		public GameObject ThingToEat
		{
			get
			{
				GameObject containedFood = GetContainedFood();
				if (containedFood != null)
				{
					return containedFood;
				}
				return this;
			}
		}

		public virtual InteractionDefinition CleanUpInteraction
		{
			get
			{
				if (!CanBeCleanedUp)
				{
					return null;
				}
				return ServingContainer_CleanUp.Singleton;
			}
		}

		public bool IsVampireFood
		{
			get
			{
				if (CookingProcess != null)
				{
					return CookingProcess.IsVampireFood;
				}
				return false;
			}
		}

		public bool IsMermaidFood
		{
			get
			{
				if (CookingProcess != null)
				{
					return CookingProcess.IsMermaidFood;
				}
				return false;
			}
		}

		public bool FromResortBuffetTable
		{
			get
			{
				return mFromResortBuffetTable;
			}
		}

		public bool FromFoodTruck
		{
			get
			{
				return mbFromFoodTruck;
			}
		}

		public InteractionDefinition FollowupInteraction
		{
			get
			{
				if (CookingProcess != null && CookingProcess.Destination == Recipe.MealDestination.SurfaceOnly)
				{
					return CarrySystem.PutDownHeldObject.Singleton;
				}
				return EatHeldFood.Singleton;
			}
		}

		public override string SteamVFXName
		{
			get
			{
				return "plateSteam";
			}
		}

		public override string SmokeVFXName
		{
			get
			{
				return "plateSmoke";
			}
		}

		public virtual void AddEatingBuffs(Sim sim)
		{
			if (CookingProcess.Recipe.Key == "Ambrosia")
			{
				sim.BuffManager.AddElement(BuffNames.DivineMeal, Origin.FromAmbrosia);
			}
			else if (CookingProcess.IsLeftover && RandomUtil.RandomChance01(BuffTastesLikeFridge.Chance))
			{
				sim.BuffManager.AddElement(BuffNames.TastesLikeFridge, Origin.FromLeftovers);
			}
			else if (CookingProcess.IsCookedOnCheapStove && RandomUtil.RandomChance01(BuffUnevenCooking.Chance))
			{
				sim.BuffManager.AddElement(BuffNames.UnevenCooking, Origin.FromCheapStove);
			}
			else if (CookingProcess.Recipe.Key == "Cake")
			{
				sim.BuffManager.AddElement(BuffNames.Meal, Cooking.GoodMealBuffTuning.kBuffThreshold, Cooking.GoodMealBuffTuning.kBuffDuration, Origin.FromBirthdayCake);
			}
			else if (CookingProcess.BuffStrength > 0 && CookingProcess.FoodPoints > 0 && (!sim.HasTrait(TraitNames.Vegetarian) || (CookingProcess.StartedByVegetarian && CookingProcess.Recipe.HasVegetarianAlternative) || CookingProcess.Recipe.IsVegetarian))
			{
				sim.BuffManager.AddElement(BuffNames.Meal, CookingProcess.BuffStrength, CookingProcess.BuffDuration(), Origin.FromGoodMeal);
			}
			if (CookingProcess.SweetenedUpStrength >= 0)
			{
				sim.BuffManager.AddElement(BuffNames.LifeIsSweet, CookingProcess.SweetenedUpStrength, Origin.FromSweetenedFood);
			}
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			bool result = base.ExportContent(resKeyTable, objIdTable, writer);
			writer.WriteInt32(101589867u, FoodUnitsLeft);
			writer.WriteBool(101589868u, HasBeenLicked);
			return result;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			bool result = base.ImportContent(resKeyTable, objIdTable, reader);
			reader.ReadInt32(101589867u, out FoodUnitsLeft, 0);
			reader.ReadBool(101589868u, out HasBeenLicked, false);
			return result;
		}

		public override bool IsObjectInFrontOfMe(IGameObject gameObject)
		{
			IEatingSurface eatingSurface = Parent as IEatingSurface;
			if (eatingSurface != null)
			{
				SitData chairInFrontOfFood = eatingSurface.GetChairInFrontOfFood(this);
				if (chairInFrontOfFood == null)
				{
					return false;
				}
				if (chairInFrontOfFood.Container == gameObject)
				{
					return chairInFrontOfFood.Container.PartComponent.GetOtherPart(chairInFrontOfFood) == null;
				}
				return false;
			}
			return base.IsObjectInFrontOfMe(gameObject);
		}

		public void MakeResortFood()
		{
			mFromResortBuffetTable = true;
			FoodUnitsLeft = (int)((float)FoodUnitsLeft * ResortBuffetTable.kPercentOfFoodUnits);
		}

		public void DecrementFoodUnits()
		{
			DecrementFoodUnits(false);
		}

		public void DecrementFoodUnits(bool forceFinish)
		{
			DecrementFoodUnits(forceFinish, true);
		}

		public void DecrementFoodUnits(bool forceFinish, bool isHuman)
		{
			if (forceFinish)
			{
				FoodUnitsLeft = 0;
			}
			else
			{
				FoodUnitsLeft--;
			}
			if (FoodUnitsLeft == Food.FoodUnitsLeftForHalfFull)
			{
				AmountLeft = AmountLeftState.Half;
				CreateFoodOrSetMaterial();
				StartSpecialVFX();
			}
			else if (FoodUnitsLeft == 0)
			{
				AmountLeft = AmountLeftState.Empty;
				if (UtensilType != UtensilType.hand || !isHuman)
				{
					CreateFoodOrSetMaterial();
				}
				CreateDirtyReactionBroadcaster();
				StopVFX();
			}
		}

		public void DecrementFoodUnitsAndSatisfyHunger(Sim sim)
		{
			DecrementFoodUnits(false, sim.IsHuman);
			if (!sim.SimDescription.IsVampire)
			{
				float value = sim.Motives.GetValue(CommodityKind.Hunger);
				float max = sim.Motives.GetMax(CommodityKind.Hunger);
				sim.Motives.ChangeValue(CommodityKind.Hunger, (max - value) / (float)(FoodUnitsLeft + 1));
			}
		}

		public int FoodUnitsTotal()
		{
			return Food.FoodUnitsFullServing;
		}

		public bool GetAddedHerb(ref Herb.HerbData herbData)
		{
			herbData = AddedHerb;
			return true;
		}

		public void BeforeEatingCallback(Sim sim)
		{
			if (sim.HasTrait(TraitNames.Vegetarian) && CookingProcess.Recipe != null && (!CookingProcess.Recipe.IsVegetarian || !CookingProcess.StartedByVegetarian))
			{
				sim.PlayReaction(ReactionTypes.Retch, this, ReactionSpeed.ImmediateWithoutOverlay);
			}
		}

		public void FinishedEatingCallback(Sim sim)
		{
			EventTracker.SendEvent(EventTypeId.kAteMeal, sim, this);
			if (CookingProcess.ObjectClickedOn is IFutureFoodSynthesizer)
			{
				sim.BuffManager.AddElement(BuffNames.HungerResolved, Origin.FromFoodSynthesizer);
				EventTracker.SendEvent(EventTypeId.kAteSynthMeal, sim, this);
			}
			if (CookingProcess.Recipe != null && CookingProcess.Recipe.IsSnack)
			{
				CheckForEatSpoiledFoodBuffs(sim);
				if (CookingProcess.Recipe.Key == "BrainFreeze")
				{
					sim.BuffManager.AddElement(BuffNames.ZombieFreeze, Origin.FromEatingBrainFreeze);
				}
				return;
			}
			if (CookingProcess != null && CookingProcess.Recipe != null && (CookingProcess.Recipe.Key == "ChiliConCarne" || CookingProcess.Recipe.Key == "FirecrackerShrimp" || CookingProcess.Recipe.Key == "AlooMasalaCurry" || CookingProcess.Recipe.Key == "Ceviche" || CookingProcess.Recipe.Key == "FirecrackerTofu" || CookingProcess.Recipe.Key == "HotAndSourSoup" || CookingProcess.Recipe.Key == "VegetarianChili"))
			{
				if (RandomUtil.CoinFlip())
				{
					sim.BuffManager.AddElement(BuffNames.Spicy, Origin.FromEatingGhostChili);
				}
				else
				{
					sim.BuffManager.AddElement(BuffNames.TooSpicy, Origin.FromEatingGhostChili);
				}
			}
			if (!IsSpoiled)
			{
				AddEatingBuffs(sim);
			}
			mDirtyAlarm = AddAlarm(kMinutesUntilDirty, TimeUnit.Minutes, AddDirtyCallback, "Serving Container: Make Dirty", AlarmType.DeleteOnReset);
			if (CookingProcess.Recipe != null)
			{
				if (CookingProcess.Recipe.Key == "Ambrosia")
				{
					if (sim.SimDescription.IsGhost)
					{
						Urnstone.ResurrectSim resurrectSim = Urnstone.ResurrectSim.Singleton.CreateInstance(sim, sim, sim.InheritedPriority(), false, false) as Urnstone.ResurrectSim;
						resurrectSim.ResetAge = true;
						resurrectSim.MustRun = true;
						sim.InteractionQueue.AddNext(resurrectSim);
					}
					else if (sim.SimDescription.AgingState != null)
					{
						sim.SimDescription.AgingState.ResetAndExtendAgingStage(Recipe.AmbrosiaAgingRewindPercentage);
						HudModel hudModel = (HudModel)Sims3.UI.Responder.Instance.HudModel;
						if (hudModel != null)
						{
							hudModel.OnSimAgeChanged(sim.ObjectId);
						}
						Audio.StartObjectSound(sim.ObjectId, "ghost_ambrosia_trans", false);
						VisualEffect.FireOneShotEffect("ambrosiaGhost", sim, Sim.FXJoints.Pelvis, VisualEffect.TransitionType.SoftTransition);
						VisualEffect.FireOneShotEffect("ambrosiaGhost", sim, Sim.FXJoints.Spine2, VisualEffect.TransitionType.SoftTransition);
					}
				}
				else if (CookingProcess.Recipe.Key == "BakedAngelFoodCake")
				{
					sim.BuffManager.AddElement(BuffNames.FlameOn, Origin.FromAngelFoodCake);
				}
			}
			CheckForEatSpoiledFoodBuffs(sim);
			if (CookingProcess.Recipe != null && !CookingProcess.Recipe.IsVegetarian)
			{
				foreach (Sim sim2 in sim.LotCurrent.GetSims())
				{
					if (sim2.RoomId == sim.RoomId && sim2.TraitManager.HasElement(TraitNames.Vegetarian))
					{
						ActiveTopic.AddToSim(sim2, "Disgusted By Meat");
					}
				}
			}
			TraitFunctions.VegetarianTraitEatingMeatCallback(sim, CookingProcess.StartedByVegetarian, CookingProcess.Recipe);
		}

		public bool PushEatFromFoodTruck(Sim sim, InteractionPriority priority, bool autonomous, bool cancellableByPlayer)
		{
			mbFromFoodTruck = true;
			return sim.InteractionQueue.PushAsContinuation(EatHeldFood.Singleton.CreateInstance(this, sim, priority, autonomous, cancellableByPlayer), true);
		}

		public void InitSpoilageState(ServingContainerGroup groupContainer)
		{
			float timeToNextSpoilageState = groupContainer.GetTimeToNextSpoilageState();
			if (timeToNextSpoilageState != PreparedFood.kInvalidSpoilageTime)
			{
				AddSpoilageAlarm(timeToNextSpoilageState);
			}
			if (CookingProcess.IsSpoiled)
			{
				StartSpoiledVFX();
			}
		}

		public ServingContainerSingle()
		{
		}

		public override void OnStartup()
		{
			base.OnStartup();
			AddInteraction(Eat.Singleton);
			AddInventoryInteraction(Eat.Singleton);
			AddInteraction(LickClean.Singleton);
			AddInteraction(BringTo.Singleton);
			AddInventoryInteraction(BringTo.Singleton);
			AddInteraction(FeedToPet.Singleton);
			AddInventoryInteraction(FeedToPet.Singleton);
			AddInteraction(ReserructFromAmbrosia.Singleton);
			AddInteraction(StealFoodPet.Singleton);
			AddInteraction(EatOffFloor.Singleton);
		}

		public override bool HasFoodLeft()
		{
			if (CookingProcess != null)
			{
				return FoodUnitsLeft > 0;
			}
			return false;
		}

		protected override string GetCurrentlyNeededState()
		{
			if (CookingProcess.FoodState == FoodCookState.Burnt)
			{
				if (AmountLeft == AmountLeftState.Full)
				{
					return CookingProcess.Recipe.ModelsAndMaterials.SingleServingFullBurnt;
				}
				if (AmountLeft == AmountLeftState.Half)
				{
					return CookingProcess.Recipe.ModelsAndMaterials.SingleServingHalfBurnt;
				}
				return CookingProcess.Recipe.ModelsAndMaterials.SingleServingEmptyBurnt;
			}
			if (AmountLeft == AmountLeftState.Full)
			{
				return CookingProcess.Recipe.ModelsAndMaterials.SingleServingFull;
			}
			if (AmountLeft == AmountLeftState.Half)
			{
				return CookingProcess.Recipe.ModelsAndMaterials.SingleServingHalf;
			}
			return CookingProcess.Recipe.ModelsAndMaterials.SingleServingEmpty;
		}

		public override void PushFollowUpEatOrPutDownAfterFinishedPreparation(Sim sim)
		{
			bool flag = sim.BuffManager.HasElement(BuffNames.Hungry) || sim.BuffManager.HasElement(BuffNames.VeryHungry) || sim.BuffManager.HasElement(BuffNames.Starving);
			if (sim.HasExitReason(ExitReason.Canceled) || !flag || CookingProcess.Destination == Recipe.MealDestination.SurfaceOnly || CookingProcess.FoodState == FoodCookState.Burnt)
			{
				sim.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, this, false, sim.InheritedPriority(), true);
			}
			else if (Parent == sim)
			{
				sim.InteractionQueue.PushAsContinuation(EatHeldFood.Singleton, this, false);
			}
			else
			{
				sim.InteractionQueue.PushAsContinuation(Eat.Singleton, this, false);
			}
		}
	}
}
