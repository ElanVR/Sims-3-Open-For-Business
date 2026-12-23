using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Store.Objects
{
	[RuntimeExport]
	public class IndustrialOven : GameObject, ICantBeDetonated, INotHauntable, ICabinetryExtender, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		[Persistable]
		public class MenuRecipeInfo
		{
			public string Key;

			public int Cost;

			public int Level;

			public FavoriteFoodType Favorite;

			public bool IsVegetarian;

			public MenuRecipeInfo()
			{
			}

			public MenuRecipeInfo(string key, int cost, int level, FavoriteFoodType favorite, bool isVegetarian)
			{
				Key = key;
				Cost = cost;
				Level = level;
				Favorite = favorite;
				IsVegetarian = isVegetarian;
			}

			public Recipe FindRecipe()
			{
				List<Recipe> recipes = Recipe.Recipes;
				for (int i = 0; i < recipes.Count; i++)
				{
					if (recipes[i].Key == Key)
					{
						return recipes[i];
					}
				}
				return null;
			}

			public override string ToString()
			{
				return Key + " $" + Cost;
			}
		}

		public enum ChefQuality
		{
			LineCook,
			SousChef,
			ExecutiveChef
		}

		public enum FoodMarkup
		{
			VeryLow,
			Low,
			Regular,
			High,
			VeryHigh
		}

		public class DoingChefStuffPosture : Posture
		{
			public Sim Actor;

			public IndustrialOven Target;

			public override bool PerformIdleLogic
			{
				get
				{
					return false;
				}
			}

			public override IGameObject Container
			{
				get
				{
					return Target;
				}
			}

			public override string Name
			{
				get
				{
					return LocalizeString(Actor.IsFemale, "CookingPosture");
				}
			}

			private DoingChefStuffPosture()
			{
			}

			public DoingChefStuffPosture(Sim actor, IndustrialOven target, StateMachineClient swingStateMachine)
				: base(swingStateMachine)
			{
				Actor = actor;
				Target = target;
				if (Target != null)
				{
					target.AddToUseList(Actor);
				}
			}

			public override bool AllowsReactionOverlay()
			{
				return true;
			}

			public override bool AllowsNormalSocials()
			{
				return false;
			}

			public override bool AllowsRouting()
			{
				return true;
			}

			public override void OnInteractionQueueEmpty()
			{
				if (Actor != null)
				{
					Actor.GreetSimOnLot(Target.LotCurrent);
					InteractionInstance interactionInstance = PostureIdle.Singleton.CreateInstance(Target, Actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, false);
					if (interactionInstance != null)
					{
						Actor.InteractionQueue.Add(interactionInstance);
					}
				}
			}

			protected override void PopulateInteractions()
			{
			}

			public override float Satisfaction(CommodityKind condition, IGameObject target)
			{
				if ((condition == CommodityKind.Standing || condition == CommodityKind.IsTarget) && (target == Actor || target == Container))
				{
					return 1f;
				}
				return 0f;
			}

			public override InteractionInstance GetStandingTransition()
			{
				InteractionInstance headInteraction = Actor.InteractionQueue.GetHeadInteraction();
				if (headInteraction is PostureIdle || headInteraction is PrepFood || headInteraction is CollectOrders || headInteraction is ServeFood || headInteraction is CancelBeingAChef)
				{
					return null;
				}
				return CancelBeingAChef.Singleton.CreateInstance(Target, Actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, false);
			}

			public override InteractionInstance GetCancelTransition()
			{
				InteractionInstance headInteraction = Actor.InteractionQueue.GetHeadInteraction();
				if (headInteraction is PostureIdle || headInteraction is PrepFood || headInteraction is CollectOrders || headInteraction is ServeFood || headInteraction is CancelBeingAChef)
				{
					return null;
				}
				return CancelBeingAChef.Singleton.CreateInstance(Target, Actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, false);
			}

			public override void Shoo(bool yield, List<Sim> shooedSims)
			{
				throw new Exception("The method or operation is not implemented.");
			}

			public override ScriptPosture GetSacsPostureParameter()
			{
				return ScriptPosture.NoAnimation;
			}

			public override void OnExitPosture()
			{
				if (Target != null)
				{
					Target.ChangeSimToPreviousOutfit(Actor);
					if (Target.IsActorUsingMe(Actor))
					{
						Target.RemoveFromUseList(Actor);
					}
				}
				base.OnExitPosture();
			}

			public override Posture OnReset(IGameObject objectBeingReset)
			{
				if (Container == Target && Target.ActorsUsingMe.Contains(Actor))
				{
					Target.RemoveFromUseList(Actor);
				}
				if (CurrentStateMachine != null)
				{
					CurrentStateMachine.Dispose();
					CurrentStateMachine = null;
				}
				Target.mOriginalOutfitCategory = OutfitCategories.None;
				Target.mOriginalSimOutfit = null;
				return null;
			}

			public override void AddInteractions(IActor actor, IActor target, List<InteractionObjectPair> results)
			{
				base.AddInteractions(actor, target, results);
			}
		}

		private sealed class PostureIdle : Interaction<Sim, IndustrialOven>
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, PostureIdle>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "PrepFood", actor);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Simulator.Sleep(0u);
				Target.RestartAlarms();
				Actor.Motives.MaxEverything();
				Target.RetestHoursOfOperation();
				if (Target.LotCurrent.FireManager.FireCount > 0 || Actor.SimDescription.SimDescriptionId != Target.mPreferredChef || !SimClock.IsTimeBetweenTimes(Target.mOvenHoursStart - kChefHoursBeforeWorkToHeadToWork, Target.mOvenHoursEnd) || !Target.InWorld || Target.InInventory)
				{
					Actor.PopPosture();
					Sim.MakeSimGoHome(Actor, false);
					return true;
				}
				if (!(Actor.Posture is DoingChefStuffPosture))
				{
					DoingChefStuffPosture posture = new DoingChefStuffPosture(Actor, Target, null);
					Actor.Posture = posture;
				}
				Target.ChangeSimToChefOutfit(Actor);
				Actor.GreetSimOnLot(Target.LotCurrent);
				if (Target.PeopleWaitingForFood(Actor) != null && TryPushAsContinuation(ServeFood.Singleton))
				{
					return true;
				}
				if (Target.FindBestMenuToGetOrder() != null && TryPushAsContinuation(CollectOrders.Singleton))
				{
					return true;
				}
				TryPushAsContinuation(PrepFood.Singleton);
				return true;
			}
		}

		private sealed class PrepFood : Interaction<Sim, IndustrialOven>, IInteractionPreventsRoutingWithUmbrellaSometimes
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, PrepFood>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "PrepFood", actor);
				}
			}

			private const int kBowlToPotEvent = 305;

			public static readonly InteractionDefinition Singleton = new Definition();

			private ObjectGuid mGuidPot = ObjectGuid.InvalidObjectGuid;

			private ObjectGuid mGuidBowl = ObjectGuid.InvalidObjectGuid;

			private ObjectGuid mGuidBoard = ObjectGuid.InvalidObjectGuid;

			protected override bool Run()
			{
				if (Actor.LotCurrent != Target.LotCurrent && SimClock.IsTimeBetweenTimes(Target.mOvenHoursStart + kChefHoursBeforeWorkToHeadToWork, Target.mOvenHoursEnd))
				{
					World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(Target.GetSlotPosition(Slot.RoutingSlot_1));
					Vector3 pos;
					Vector3 fwd;
					if (GlobalFunctions.FindGoodLocation(Actor, fglParams, out pos, out fwd))
					{
						Terrain.Teleport(Actor, pos);
					}
				}
				Cabinet[] objects = Sims3.Gameplay.Queries.GetObjects<Cabinet>(Target.GetSlotPosition(Slot.RoutingSlot_1) + Target.GetForwardOfSlot(Slot.RoutingSlot_1), 3f);
				Route route = Actor.CreateRoute();
				for (int i = 0; i < objects.Length; i++)
				{
					route.AddObjectToIgnoreForRoute(objects[i].ObjectId);
				}
				route.PlanToSlot(Target, Slot.RoutingSlot_1);
				if (!Actor.DoRoute(route))
				{
					return false;
				}
				StandardEntry(false);
				BeginCommodityUpdates();
				Target.PayChefForTodayIfHaventAlready(Actor);
				EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "oven");
				AddPersistentScriptEventHandler(305u, OnAnimationEvent);
				mGuidPot = GlobalFunctions.CreateProp("Pot", ProductVersion.BaseGame, Vector3.OutOfWorld, 0, Vector3.UnitZ);
				mGuidBowl = GlobalFunctions.CreateProp("BowlLarge", ProductVersion.BaseGame, Vector3.OutOfWorld, 0, Vector3.UnitZ);
				mGuidBoard = GlobalFunctions.CreateProp("CuttingBoard", ProductVersion.BaseGame, Vector3.OutOfWorld, 0, Vector3.UnitZ);
				GameObject gameObject = GlobalFunctions.ConvertGuidToObject<GameObject>(mGuidPot);
				if (gameObject != null)
				{
					gameObject.AddToUseList(Actor);
					SetActor("pot", gameObject);
				}
				BowlLarge bowlLarge = GlobalFunctions.ConvertGuidToObject<BowlLarge>(mGuidBowl);
				if (bowlLarge != null)
				{
					FoodProp foodProp = FoodProp.Create("foodPrepBowlSalad");
					foodProp.ParentToSlot(bowlLarge, Slot.ContainmentSlot_0);
					bowlLarge.AddToUseList(Actor);
					SetActor("mixingBowl", bowlLarge);
				}
				GameObject gameObject2 = GlobalFunctions.ConvertGuidToObject<GameObject>(mGuidBoard);
				if (gameObject2 != null)
				{
					gameObject2.SetGeometryState("withFood");
					FoodProp foodProp2 = FoodProp.Create("lettuce#lettuce_half");
					foodProp2.ParentToSlot(gameObject2, "Chop_Slot");
					gameObject2.AddToUseList(Actor);
					SetActor("cuttingBoard", gameObject2);
				}
				AnimateSim("PrepFood");
				bool flag = DoLoop(ExitReason.Default, LoopDelegate, mCurrentStateMachine);
				AnimateSim("SimExit");
				EndCommodityUpdates(flag);
				StandardExit(false, false);
				return flag;
			}

			private void OnAnimationEvent(StateMachineClient sender, IEvent evt)
			{
				if (evt != null)
				{
					uint eventId = evt.EventId;
					if (eventId == 305)
					{
					}
				}
			}

			private void LoopDelegate(StateMachineClient smc, LoopData ld)
			{
				Actor.Motives.MaxEverything();
				if (Target.PeopleNeedToOrder())
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				if (Actor.SimDescription.SimDescriptionId != Target.mPreferredChef || !SimClock.IsTimeBetweenTimes(Target.mOvenHoursStart, Target.mOvenHoursEnd))
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}

			public override void Cleanup()
			{
				if (mGuidBowl != ObjectGuid.InvalidObjectGuid)
				{
					GameObject gameObject = GlobalFunctions.ConvertGuidToObject<GameObject>(mGuidBowl);
					gameObject.UnParent();
					gameObject.SetOpacity(0f, 0f);
					gameObject.Destroy();
					mGuidBowl = ObjectGuid.InvalidObjectGuid;
				}
				if (mGuidPot != ObjectGuid.InvalidObjectGuid)
				{
					GameObject gameObject2 = GlobalFunctions.ConvertGuidToObject<GameObject>(mGuidPot);
					gameObject2.UnParent();
					gameObject2.SetOpacity(0f, 0f);
					gameObject2.Destroy();
					mGuidBowl = ObjectGuid.InvalidObjectGuid;
				}
				if (mGuidBoard != ObjectGuid.InvalidObjectGuid)
				{
					GameObject gameObject3 = GlobalFunctions.ConvertGuidToObject<GameObject>(mGuidBoard);
					gameObject3.UnParent();
					gameObject3.SetOpacity(0f, 0f);
					gameObject3.Destroy();
					mGuidBoard = ObjectGuid.InvalidObjectGuid;
				}
				base.Cleanup();
			}

			public bool CanStartUsingUmbrella()
			{
				return false;
			}
		}

		private sealed class CollectOrders : Interaction<Sim, IndustrialOven>, IInteractionPreventsRoutingWithUmbrellaSometimes
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, CollectOrders>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "CollectOrders", actor);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Menu menu = Target.FindBestMenuToGetOrder();
				if (menu == null)
				{
					return false;
				}
				Target.MarkAllTableMenusAsChefEnRoute(menu, Actor);
				if (!Actor.RouteToObjectRadius(menu, kChefDistanceFromSimToTakeOrder))
				{
					Target.ClearAllTableMenusAsChefEnRoute(menu, Actor);
					Actor.PlayRouteFailure();
					return false;
				}
				if (menu.mOrderingState != Menu.OrderingState.Deciding)
				{
					return false;
				}
				StandardEntry(false);
				BeginCommodityUpdates();
				EnterStateMachine("IndustrialOven_store", "SimEnter", "x");
				AnimateSim("TakeOrders");
				int num = Target.MarkAllTableMenusAsOrdered(menu, Actor);
				DoTimedLoop(kTimeToWaitPerSimOrderingFood * (float)num);
				AnimateSim("SimExit");
				EndCommodityUpdates(true);
				StandardExit(false, false);
				return true;
			}

			public bool CanStartUsingUmbrella()
			{
				return false;
			}
		}

		private sealed class ServeFood : Interaction<Sim, IndustrialOven>, IInteractionPreventsRoutingWithUmbrellaSometimes
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, ServeFood>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "ServeFood", actor);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private TrayProp mTray;

			protected override bool Run()
			{
				Menu menu = Target.PeopleWaitingForFood(Actor);
				if (menu == null)
				{
					return false;
				}
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_0))
				{
					Target.ClearAllTableMenusAsChefEnRoute(menu, Actor);
					Actor.PlayRouteFailure();
					return false;
				}
				menu = Target.PeopleWaitingForFood(Actor);
				if (menu == null)
				{
					return false;
				}
				StandardEntry(false);
				BeginCommodityUpdates();
				EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "oven");
				mTray = GlobalFunctions.CreateObjectOutOfWorld("accessoryServingTray", ProductVersion.Store, "Sims3.Store.Objects.IndustrialOven+TrayProp", null) as TrayProp;
				SetActor("tray", mTray);
				AnimateSim("GetFoodFromOven");
				AnimateSim("SimExit");
				CarrySystem.EnterWhileHolding(Actor, mTray);
				menu = Target.PeopleWaitingForFood(Actor);
				if (menu == null || !Actor.RouteToObjectRadius(menu, kChefDistanceFromSimToTakeOrder))
				{
					CarrySystem.ExitAndKeepHolding(Actor);
					EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "oven");
					SetActor("tray", mTray);
					AnimateSim("PutAwayTray");
					AnimateSim("SimExit");
					Target.ClearAllTableMenusAsChefEnRoute(menu, Actor);
					Actor.PlayRouteFailure();
				}
				else
				{
					CarrySystem.ExitAndKeepHolding(Actor);
					EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "oven");
					SetActor("tray", mTray);
					AnimateSim("ServeFoodToTable");
					Target.DeliverFoodToMenuTable(menu, Actor);
					AnimateSim("SimExit");
				}
				EndCommodityUpdates(true);
				StandardExit(false, false);
				return true;
			}

			public override void Cleanup()
			{
				if (mTray != null)
				{
					mTray.UnParent();
					mTray.SetOpacity(0f, 0f);
					mTray.Destroy();
					mTray = null;
				}
				base.Cleanup();
			}

			public bool CanStartUsingUmbrella()
			{
				return false;
			}
		}

		private sealed class CancelBeingAChef : Interaction<Sim, IndustrialOven>
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, CancelBeingAChef>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "PrepFood", actor);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				DoingChefStuffPosture doingChefStuffPosture = Actor.Posture as DoingChefStuffPosture;
				if (doingChefStuffPosture != null)
				{
					Actor.PopPosture();
				}
				return true;
			}
		}

		private sealed class FixQuickMeal : Interaction<Sim, IndustrialOven>
		{
			private sealed class Definition : InteractionDefinition<Sim, IndustrialOven, FixQuickMeal>
			{
				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.IsEP11Bot)
					{
						return false;
					}
					if (target.mPreferredChef != 0 && SimClock.IsTimeBetweenTimes(target.mOvenHoursStart - kChefHoursBeforeWorkToHeadToWork, target.mOvenHoursEnd))
					{
						return false;
					}
					bool flag = false;
					int familyFunds = a.FamilyFunds;
					List<Recipe> availableRecipes = target.GetAvailableRecipes(kChefSkillExecutiveChef);
					for (int i = 0; i < availableRecipes.Count; i++)
					{
						if (ComputeFoodCost(availableRecipes[i]) <= familyFunds)
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "CannotAfford", a));
						return false;
					}
					return true;
				}

				protected override string GetInteractionName(Sim actor, IndustrialOven target, InteractionObjectPair iop)
				{
					return LocalizeString(actor.IsFemale, "MakeQuickMeal", actor);
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					NumSelectableRows = 1;
					headers = new List<ObjectPicker.HeaderInfo>();
					listObjs = new List<ObjectPicker.TabInfo>();
					IndustrialOven industrialOven = parameters.Target as IndustrialOven;
					if (industrialOven == null)
					{
						return;
					}
					List<Recipe> availableRecipes = industrialOven.GetAvailableRecipes(kChefSkillExecutiveChef);
					headers.Add(new ObjectPicker.HeaderInfo("Store/Objects/IndustrialOven:SetRecipeHeader", "Store/Objects/IndustrialOven:SetRecipeHeaderTooltip", 500));
					List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
					int familyFunds = parameters.Actor.FamilyFunds;
					for (int i = 0; i < availableRecipes.Count; i++)
					{
						if (ComputeFoodCost(availableRecipes[i]) <= familyFunds)
						{
							List<ObjectPicker.ColumnInfo> list2 = new List<ObjectPicker.ColumnInfo>();
							list2.Add(new ObjectPicker.ThumbAndTextColumn(availableRecipes[i].GetThumbnailKey(ThumbnailSize.Large), availableRecipes[i].GenericName));
							ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(availableRecipes[i].Key, list2);
							list.Add(item);
						}
					}
					ObjectPicker.TabInfo item2 = new ObjectPicker.TabInfo("recipeRowImageName", StringTable.GetLocalizedString("Store/Objects/IndustrialOven/SetMenu:TabText"), list);
					listObjs.Add(item2);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private TrayProp mTray;

			protected override bool Run()
			{
				string text = GetSelectedObject() as string;
				if (text == null && Autonomous)
				{
					List<Recipe> availableRecipes = Target.GetAvailableRecipes(kChefSkillExecutiveChef);
					int familyFunds = Actor.FamilyFunds;
					List<Recipe> list = new List<Recipe>(availableRecipes.Count);
					for (int i = 0; i < availableRecipes.Count; i++)
					{
						if (ComputeFoodCost(availableRecipes[i]) <= familyFunds)
						{
							list.Add(availableRecipes[i]);
						}
					}
					if (list.Count > 0)
					{
						Recipe randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
						if (randomObjectFromList != null)
						{
							text = randomObjectFromList.Key;
						}
					}
				}
				if (text == null)
				{
					return false;
				}
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				Actor.SkillManager.AddElement(SkillNames.Cooking);
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "oven");
				mTray = GlobalFunctions.CreateObjectOutOfWorld("accessoryServingTray", ProductVersion.Store, "Sims3.Store.Objects.IndustrialOven+TrayProp", null) as TrayProp;
				SetActor("tray", mTray);
				AnimateSim("GetFoodFromOven");
				AnimateSim("SimExit");
				EndCommodityUpdates(true);
				Recipe recipe = Recipe.NameToRecipeHash[text];
				if (recipe == null)
				{
					return false;
				}
				Quality randomObjectFromList2 = RandomUtil.GetRandomObjectFromList(kQualityQuickMeal);
				IFoodContainer foodContainer = recipe.CreateFinishedFood(Recipe.MealQuantity.Single, randomObjectFromList2);
				int num = ComputeFoodCost(recipe);
				Actor.ModifyFunds(-num);
				mTray.UnParent();
				mTray.SetOpacity(0f, 0f);
				foodContainer.ParentToSlot(Actor, Sim.ContainmentSlots.RightHand);
				VisualEffect visualEffect = VisualEffect.Create("store_industrialOven_foodplace");
				visualEffect.ParentTo(foodContainer, Slot.FXJoint_0);
				visualEffect.SetAutoDestroy(true);
				visualEffect.Start();
				CarrySystem.EnterWhileHolding(Actor, foodContainer as ICarryable);
				StandardExit();
				InteractionInstance interactionInstance = EatHeldFood.Singleton.CreateInstance(foodContainer, Actor, GetPriority(), Autonomous, CancellableByPlayer);
				if (interactionInstance != null)
				{
					TryPushAsContinuation(interactionInstance);
				}
				return true;
			}

			public override void Cleanup()
			{
				if (mTray != null)
				{
					mTray.UnParent();
					mTray.SetOpacity(0f, 0f);
					mTray.Destroy();
					mTray = null;
				}
				base.Cleanup();
			}
		}

		private sealed class SetMenuChoices : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, SetMenuChoices>
			{
				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return LocalizeString(false, "SetMenuChoices");
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					NumSelectableRows = 1;
					headers = new List<ObjectPicker.HeaderInfo>();
					listObjs = new List<ObjectPicker.TabInfo>();
					IndustrialOven industrialOven = parameters.Target as IndustrialOven;
					if (industrialOven != null)
					{
						List<Recipe> availableRecipes = industrialOven.GetAvailableRecipes(industrialOven.GetChefSkill());
						headers.Add(new ObjectPicker.HeaderInfo("Store/Objects/IndustrialOven:SetRecipeHeader", "Store/Objects/IndustrialOven:SetRecipeHeaderTooltip", 500));
						List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
						for (int i = 0; i < availableRecipes.Count; i++)
						{
							List<ObjectPicker.ColumnInfo> list2 = new List<ObjectPicker.ColumnInfo>();
							list2.Add(new ObjectPicker.ThumbAndTextColumn(availableRecipes[i].GetThumbnailKey(ThumbnailSize.Large), availableRecipes[i].GenericName));
							ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(availableRecipes[i], list2);
							list.Add(item);
						}
						ObjectPicker.TabInfo item2 = new ObjectPicker.TabInfo("recipeRowImageName", StringTable.GetLocalizedString("Store/Objects/IndustrialOven/SetMenu:TabText"), list);
						listObjs.Add(item2);
						NumSelectableRows = list.Count;
					}
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (SelectedObjects != null)
				{
					List<MenuRecipeInfo> list = new List<MenuRecipeInfo>(SelectedObjects.Count);
					for (int i = 0; i < SelectedObjects.Count; i++)
					{
						Recipe recipe = SelectedObjects[i] as Recipe;
						if (recipe != null)
						{
							int cost = ComputeFoodCost(recipe);
							MenuRecipeInfo item = new MenuRecipeInfo(recipe.Key, cost, recipe.CookingSkillLevelRequired, recipe.Favorite, recipe.IsVegetarian);
							list.Add(item);
						}
					}
					Target.SetMenusForAllOvens(list);
				}
				return true;
			}
		}

		private sealed class SetChefQuality : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, SetChefQuality>
			{
				public ChefQuality mQuality;

				private int mCost;

				public Definition()
				{
				}

				public Definition(ChefQuality quality, int cost)
				{
					mQuality = quality;
					mCost = cost;
				}

				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return LocalizeString(false, "Hire" + mQuality, mCost);
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { LocalizeString(isFemale, "SetChefQuality") + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, IActor actor, IndustrialOven target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(new Definition(ChefQuality.LineCook, kChefCostLineCook), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(ChefQuality.SousChef, kChefCostSousChef), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(ChefQuality.ExecutiveChef, kChefCostExecutiveChef), iop.Target));
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.mChefQuality == mQuality)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(false, "AlreadyAtThisQuality"));
						return false;
					}
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				if (definition == null)
				{
					return false;
				}
				IndustrialOven[] objects = Target.LotCurrent.GetObjects<IndustrialOven>();
				for (int i = 0; i < objects.Length; i++)
				{
					if (objects[i] != null)
					{
						if (objects[i].mChefQuality > definition.mQuality)
						{
							objects[i].mDailyQuitChance += kQuitChanceAfterPayDecreaseBump;
						}
						else
						{
							objects[i].mDailyQuitChance = 0f;
						}
						objects[i].mChefQuality = definition.mQuality;
					}
				}
				Target.VerifyMenuFoodLevelAndUpdateAllOvens();
				StyledNotification.Format format = new StyledNotification.Format(LocalizeString(false, "ChefQualityNow" + Target.mChefQuality), Target.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
				return true;
			}
		}

		private sealed class SetFoodMarkup : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, SetFoodMarkup>
			{
				public FoodMarkup mMarkup;

				public float mRate;

				public Definition()
				{
				}

				public Definition(FoodMarkup markup, float rate)
				{
					mMarkup = markup;
					mRate = rate;
				}

				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return LocalizeString(false, "Markup" + mMarkup, mRate * 100f);
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { LocalizeString(isFemale, "SetFoodMarkup") + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, IActor actor, IndustrialOven target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(new Definition(FoodMarkup.VeryLow, kMarkupVeryLow), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(FoodMarkup.Low, kMarkupLow), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(FoodMarkup.Regular, kMarkupRegular), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(FoodMarkup.High, kMarkupHigh), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(FoodMarkup.VeryHigh, kMarkupVeryHigh), iop.Target));
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.mFoodMarkup == mMarkup)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(false, "AlreadyAtThisMarkup"));
						return false;
					}
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				if (definition == null)
				{
					return false;
				}
				IndustrialOven[] objects = Target.LotCurrent.GetObjects<IndustrialOven>();
				for (int i = 0; i < objects.Length; i++)
				{
					if (objects[i] != null)
					{
						objects[i].mFoodMarkup = definition.mMarkup;
					}
				}
				StyledNotification.Format format = new StyledNotification.Format(LocalizeString(false, "FoodMarkupNow" + Target.mFoodMarkup, definition.mRate * 100f), Target.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
				return true;
			}
		}

		private sealed class HireChef : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, HireChef>
			{
				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return LocalizeString(false, "HireNewChef");
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.mPreferredChef == 0;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				SimDescription simDescription = Target.HireNewChef();
				Target.SummonChef();
				StyledNotification.Format format = new StyledNotification.Format(LocalizeString(false, "ChefHired", simDescription.GetNameProxy()), Target.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
				return true;
			}
		}

		private sealed class FireChef : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, FireChef>
			{
				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					SimDescription simDescription = SimDescription.Find(target.mPreferredChef);
					if (simDescription == null)
					{
						return LocalizeString(false, "FireChefNoName");
					}
					return LocalizeString(simDescription.IsFemale, "FireChef", simDescription.GetNameProxy());
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.mPreferredChef != 0;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				SimDescription simDescription = SimDescription.Find(Target.mPreferredChef);
				if (simDescription != null)
				{
					Target.mRecentlyFired = Target.mPreferredChef;
				}
				Target.mPreferredChef = 0uL;
				StyledNotification.Format format = ((simDescription != null) ? new StyledNotification.Format(LocalizeString(simDescription.IsFemale, "ChefFired", simDescription.GetNameProxy()), Target.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive) : new StyledNotification.Format(LocalizeString(false, "ChefFiredNoName"), Target.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive));
				StyledNotification.Show(format);
				return true;
			}
		}

		private sealed class SetWorkingHours : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, SetWorkingHours>
			{
				public float mStart;

				public float mEnd;

				public Definition()
				{
				}

				public Definition(float start, float end)
				{
					mStart = start;
					mEnd = end;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { LocalizeString(false, "SetHoursPath") + Localization.Ellipsis };
				}

				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return LocalizeString(false, "WorkHours", mStart, mEnd);
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					float openHour = 0f;
					float closingHour = 0f;
					if (target.LotCurrent.GetHoursOfOperation(ref openHour, ref closingHour))
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(false, "UsingLotHours"));
						return false;
					}
					if (mStart == target.mOvenHoursStart && mEnd == target.mOvenHoursEnd)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(false, "AlreadyCurrentHours"));
						return false;
					}
					return true;
				}

				protected override void AddInteractions(InteractionObjectPair iop, IActor actor, IndustrialOven target, List<InteractionObjectPair> results)
				{
					for (int i = 0; i < kWorkHourStart.Length; i++)
					{
						float num = kWorkHourStart[i];
						float num2;
						for (num2 = num + kWorkHourDuration; num2 > 24f; num2 -= 24f)
						{
						}
						results.Add(new InteractionObjectPair(new Definition(num, num2), iop.Target));
					}
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				if (definition == null)
				{
					return false;
				}
				IndustrialOven[] objects = Target.LotCurrent.GetObjects<IndustrialOven>();
				for (int i = 0; i < objects.Length; i++)
				{
					if (objects[i] != null)
					{
						objects[i].mOvenHoursStart = definition.mStart;
						objects[i].mOvenHoursEnd = definition.mEnd;
						objects[i].SummonChef();
					}
				}
				return true;
			}
		}

		private sealed class DEBUG_MakeMeTheChef : ImmediateInteraction<IActor, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IndustrialOven, DEBUG_MakeMeTheChef>
			{
				protected override string GetInteractionName(IActor a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return "DEBUG_MakeMeTheChef";
				}

				protected override bool Test(IActor a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Sim selectedActor = PlumbBob.SelectedActor;
				Target.mPreferredChef = selectedActor.SimDescription.SimDescriptionId;
				DoingChefStuffPosture posture = new DoingChefStuffPosture(selectedActor, Target, null);
				selectedActor.Posture = posture;
				InteractionInstance entry = PostureIdle.Singleton.CreateInstance(Target, selectedActor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, false);
				selectedActor.InteractionQueue.Add(entry);
				return true;
			}
		}

		private sealed class DEBUG_FocusOnChef : ImmediateInteraction<Sim, IndustrialOven>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, IndustrialOven, DEBUG_FocusOnChef>
			{
				protected override string GetInteractionName(Sim a, IndustrialOven target, InteractionObjectPair interaction)
				{
					return "DEBUG_FocusOnChef";
				}

				protected override bool Test(Sim a, IndustrialOven target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					Sim sim = null;
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback("No Chef");
					if (target.mPreferredChef != 0)
					{
						SimDescription simDescription = SimDescription.Find(target.mPreferredChef);
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback("Chef sim description is not found");
						if (simDescription != null)
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback("Chef not created in world right now");
							sim = simDescription.CreatedSim;
						}
					}
					return sim != null;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (Target.mPreferredChef != 0)
				{
					SimDescription simDescription = SimDescription.Find(Target.mPreferredChef);
					if (simDescription != null)
					{
						Sim createdSim = simDescription.CreatedSim;
						Camera.FocusOnSim(createdSim, 7f, -30f);
					}
				}
				return true;
			}
		}

		[RuntimeExport]
		public class Menu : GameObject
		{
			public enum OrderingState
			{
				Idle,
				Deciding,
				WaitingForFood,
				Delivered
			}

			private sealed class OrderFood : Interaction<Sim, Menu>
			{
				private sealed class Definition : InteractionDefinition<Sim, Menu, OrderFood>
				{
					protected override bool Test(Sim a, Menu target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
					{
						if (a.IsEP11Bot)
						{
							return false;
						}
						if (target.GetFoodList() == null)
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "NoMenuSet", a));
							return false;
						}
						if (!target.IsAnySimWorking())
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "NoChefWorking", a));
							return false;
						}
						int cost = a.FamilyFunds;
						if (a.TraitManager.HasElement(TraitNames.DiscountDiner))
						{
							cost = int.MaxValue;
						}
						if (target.GetFoodsAtOrBelowCost(cost) == null)
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "CannotAfford", a));
							return false;
						}
						SitData sitData = target.GetSitData();
						if (sitData == null)
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "NotUsable", a));
							return false;
						}
						return true;
					}

					protected override string GetInteractionName(Sim actor, Menu target, InteractionObjectPair iop)
					{
						return LocalizeString(actor.IsFemale, "OrderFood", actor);
					}

					public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
					{
						NumSelectableRows = 1;
						headers = new List<ObjectPicker.HeaderInfo>();
						listObjs = new List<ObjectPicker.TabInfo>();
						Menu menu = parameters.Target as Menu;
						if (menu == null)
						{
							return;
						}
						int cost = parameters.Actor.FamilyFunds;
						if (parameters.Actor.TraitManager.HasElement(TraitNames.DiscountDiner))
						{
							cost = int.MaxValue;
						}
						List<MenuRecipeInfo> foodsAtOrBelowCost = menu.GetFoodsAtOrBelowCost(cost);
						if (foodsAtOrBelowCost == null)
						{
							return;
						}
						headers.Add(new ObjectPicker.HeaderInfo("Store/Objects/IndustrialOven:SelectRecipeHeader", "Store/Objects/IndustrialOven:SelectRecipeHeaderTooltip", 500));
						List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
						for (int i = 0; i < foodsAtOrBelowCost.Count; i++)
						{
							Recipe recipe = foodsAtOrBelowCost[i].FindRecipe();
							if (recipe != null)
							{
								List<ObjectPicker.ColumnInfo> list2 = new List<ObjectPicker.ColumnInfo>();
								list2.Add(new ObjectPicker.ThumbAndTextColumn(recipe.GetThumbnailKey(ThumbnailSize.Large), recipe.GenericName));
								ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(foodsAtOrBelowCost[i], list2);
								list.Add(item);
							}
						}
						ObjectPicker.TabInfo item2 = new ObjectPicker.TabInfo("recipeRowImageName", StringTable.GetLocalizedString("Store/Objects/IndustrialOven/SetMenu:TabText"), list);
						listObjs.Add(item2);
					}
				}

				public static readonly InteractionDefinition Singleton = new Definition();

				private IFoodContainer mCreatedFood;

				private IGameObject mTable;

				private SlotPair mSlotpair;

				private GameObject mFakeMenu;

				protected override bool Run()
				{
					if (!Target.IsSimSittingBeforeMenu(Actor))
					{
						return false;
					}
					mTable = Target.Parent;
					mSlotpair = Target.GetFoodSlotPair();
					if (mTable == null)
					{
						return false;
					}
					StandardEntry();
					BeginCommodityUpdates();
					Actor.RegisterGroupTalk();
					EnterStateMachine("IndustrialOven_store", "SimEnter", "x", "menu01");
					SitData sitData = Target.GetSitData();
					if (sitData != null)
					{
						IHasScriptProxy hasScriptProxy = sitData.Sittable as IHasScriptProxy;
						if (hasScriptProxy != null)
						{
							SetActor("diningchair", hasScriptProxy);
						}
						SetParameter("EatingPosture", (sitData.SitStyle == SitStyle.Stool) ? EatingPosture.barstoolIn : EatingPosture.diningIn);
					}
					mFakeMenu = (GameObject)GlobalFunctions.CreateObjectOutOfWorld("industrialOvenMenuClassic", ProductVersion.Store);
					mFakeMenu.AddToUseList(Actor);
					SetActor("menu", mFakeMenu);
					AnimateSim("LookAtMenu");
					Target.mOrderingState = OrderingState.Deciding;
					Target.mTimeStartedWaiting = SimClock.CurrentTime();
					bool flag = DoLoop(ExitReason.Default, LookAtMenuLoop, mCurrentStateMachine);
					AnimateSim("SimExit");
					if (flag)
					{
						Actor.ClearExitReasons();
						Actor.LoopIdle();
						flag = DoLoop(ExitReason.Default, WaitForFoodLoop, mCurrentStateMachine);
					}
					if (flag)
					{
						MenuRecipeInfo menuRecipeInfo = Target.PickGoodFoodForMe(Actor);
						if (SelectedObjects != null && SelectedObjects.Count == 1)
						{
							menuRecipeInfo = (SelectedObjects[0] as MenuRecipeInfo) ?? menuRecipeInfo;
						}
						Recipe recipe = null;
						if (menuRecipeInfo != null)
						{
							recipe = menuRecipeInfo.FindRecipe();
						}
						if (recipe != null)
						{
							Quality foodQuality = Target.GetFoodQuality();
							mCreatedFood = recipe.CreateFinishedFood(Recipe.MealQuantity.Single, foodQuality);
							if (mCreatedFood != null)
							{
								List<InteractionObjectPair> list = new List<InteractionObjectPair>();
								for (int i = 0; i < mCreatedFood.Interactions.Count; i++)
								{
									if (mCreatedFood.Interactions[i].InteractionDefinition.GetType().ToString().Contains("ServingContainer_CleanUp") || mCreatedFood.Interactions[i].InteractionDefinition.GetType().ToString().Contains("PutAwayLeftovers") || mCreatedFood.Interactions[i].InteractionDefinition.GetType().ToString().Contains("EnhanceFood"))
									{
										list.Add(mCreatedFood.Interactions[i]);
									}
								}
								for (int j = 0; j < list.Count; j++)
								{
									mCreatedFood.Interactions.Remove(list[j]);
								}
								Target.UnParent();
								Target.SetOpacity(0f, 0f);
								mCreatedFood.ParentToSlot(mTable, mSlotpair.FoodSlot);
								VisualEffect visualEffect = VisualEffect.Create("store_industrialOven_foodplace");
								visualEffect.ParentTo(mCreatedFood, Slot.FXJoint_0);
								visualEffect.SetAutoDestroy(true);
								visualEffect.Start();
								Target.GiveFoodCostBuffAndDeductMoney(Actor, recipe, foodQuality);
								Actor.UnregisterGroupTalk();
								Actor.ClearExitReasons();
								InteractionInstance interactionInstance = EatHeldFood.Singleton.CreateInstance(mCreatedFood, Actor, GetPriority(), Autonomous, CancellableByPlayer);
								if (interactionInstance != null)
								{
									interactionInstance.RunInteraction();
								}
								mCreatedFood.UnParent();
								mCreatedFood.SetOpacity(0f, 0f);
								mCreatedFood.Destroy();
								mCreatedFood = null;
								Target.ParentToSlot(mTable, mSlotpair.FoodSlot);
								Target.SetOpacity(1f, 0f);
							}
						}
					}
					Actor.UnregisterGroupTalk();
					EndCommodityUpdates(flag);
					StandardExit();
					return flag;
				}

				private void LookAtMenuLoop(StateMachineClient smc, LoopData ld)
				{
					if (Target.mOrderingState == OrderingState.WaitingForFood)
					{
						Actor.AddExitReason(ExitReason.StageComplete);
					}
					bool flag = false;
					if (Target.mServingChefSimId == 0)
					{
						if (Target.IsAnySimWorking())
						{
							flag = true;
						}
					}
					else
					{
						SimDescription simDescription = SimDescription.Find(Target.mServingChefSimId);
						if (simDescription != null)
						{
							Sim createdSim = simDescription.CreatedSim;
							if (createdSim != null && createdSim.Posture is DoingChefStuffPosture)
							{
								flag = true;
							}
						}
					}
					if (!flag)
					{
						Actor.AddExitReason(ExitReason.CanceledByScript);
					}
					if (Actor.ShouldDoGroupTalk())
					{
						Actor.DoGroupTalk(null, null, false);
					}
				}

				private void WaitForFoodLoop(StateMachineClient smc, LoopData ld)
				{
					if (Target.mOrderingState == OrderingState.Delivered)
					{
						Actor.AddExitReason(ExitReason.StageComplete);
					}
					bool flag = false;
					SimDescription simDescription = SimDescription.Find(Target.mServingChefSimId);
					if (simDescription != null)
					{
						Sim createdSim = simDescription.CreatedSim;
						if (createdSim != null && createdSim.Posture is DoingChefStuffPosture)
						{
							flag = true;
						}
					}
					if (!flag)
					{
						Actor.AddExitReason(ExitReason.CanceledByScript);
					}
					if (Actor.ShouldDoGroupTalk())
					{
						Actor.DoGroupTalk(null, null, false);
					}
				}

				public override void Cleanup()
				{
					if (mCreatedFood != null)
					{
						mCreatedFood.UnParent();
						mCreatedFood.SetOpacity(0f, 0f);
						mCreatedFood.Destroy();
						mCreatedFood = null;
					}
					if (mFakeMenu != null)
					{
						mFakeMenu.UnParent();
						mFakeMenu.SetOpacity(0f, 0f);
						mFakeMenu.Destroy();
						mFakeMenu = null;
					}
					if (Target != null && mTable != null && mSlotpair != null)
					{
						if (Target.Parent != mTable)
						{
							Target.UnParent();
							Target.ParentToSlot(mTable, mSlotpair.FoodSlot);
						}
						Target.SetHiddenFlags(HiddenFlags.Nothing);
						Target.SetOpacity(1f, 0f);
					}
					if (StandardEntryCalled)
					{
						Target.mOrderingState = OrderingState.Idle;
						Target.mTimeStartedWaiting = DateAndTime.Invalid;
						Target.mServingChefSimId = 0uL;
					}
					base.Cleanup();
				}
			}

			public OrderingState mOrderingState;

			public DateAndTime mTimeStartedWaiting = DateAndTime.Invalid;

			public ulong mServingChefSimId;

			public override void OnCreation()
			{
				base.OnCreation();
			}

			public override void OnStartup()
			{
				AddInteraction(OrderFood.Singleton);
			}

			public void ReplaceMenuWithFood()
			{
				if (ActorsUsingMe.Count == 1)
				{
					ActorsUsingMe[0].AddExitReason(ExitReason.StageComplete);
				}
			}

			public override bool HandToolChildAllowPlacementInSlot(IGameObject objectWithSlot, Slot slot)
			{
				IEatingSurface eatingSurface = objectWithSlot as IEatingSurface;
				if (eatingSurface != null)
				{
					SlotPair[] foodSlotPairs = eatingSurface.FoodSlotPairs;
					if (foodSlotPairs != null)
					{
						for (int i = 0; i < foodSlotPairs.Length; i++)
						{
							if (foodSlotPairs[i].FoodSlot == slot)
							{
								return true;
							}
						}
					}
				}
				return false;
			}

			public override bool HandToolAllowPlacement(ref string errorStr)
			{
				if (Parent != null && base.HandToolAllowPlacement(ref errorStr))
				{
					return true;
				}
				errorStr = LocalizeString(false, "MustPlaceOnTableOrBar");
				return false;
			}

			public override bool IsObjectInFrontOfMe(IGameObject gameObject)
			{
				IEatingSurface eatingSurface = Parent as IEatingSurface;
				if (eatingSurface != null)
				{
					SitData sitData = GetSitData();
					if (sitData == null)
					{
						return false;
					}
					if (sitData.Container == gameObject)
					{
						return sitData.Container.PartComponent.GetOtherPart(sitData) == null;
					}
					return false;
				}
				return base.IsObjectInFrontOfMe(gameObject);
			}

			private SlotPair GetFoodSlotPair()
			{
				IEatingSurface eatingSurface = Parent as IEatingSurface;
				if (eatingSurface != null)
				{
					SlotPair[] foodSlotPairs = eatingSurface.FoodSlotPairs;
					if (foodSlotPairs != null)
					{
						for (int i = 0; i < foodSlotPairs.Length; i++)
						{
							if (eatingSurface.GetContainedObject(foodSlotPairs[i].FoodSlot) == this)
							{
								return foodSlotPairs[i];
							}
						}
					}
				}
				return null;
			}

			private SitData GetSitData()
			{
				SlotPair foodSlotPair = GetFoodSlotPair();
				if (foodSlotPair == null)
				{
					return null;
				}
				IEatingSurface eatingSurface = Parent as IEatingSurface;
				if (eatingSurface != null)
				{
					ISittable sittable = eatingSurface.GetContainedObject(foodSlotPair.ChairSlot) as ISittable;
					if (sittable != null && (sittable as IGameObject).InWorld)
					{
						using (Dictionary<PartArea, PartData>.ValueCollection.Enumerator enumerator = sittable.PartComponent.PartDataList.Values.GetEnumerator())
						{
							if (enumerator.MoveNext())
							{
								return (SitData)enumerator.Current;
							}
						}
					}
				}
				return null;
			}

			private bool IsSimSittingBeforeMenu(Sim actor)
			{
				SitData sitData = GetSitData();
				if (sitData != null)
				{
					return sitData.ContainedSim == actor;
				}
				return false;
			}

			private List<MenuRecipeInfo> GetFoodList()
			{
				IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
				if (objects == null || objects.Length < 1 || objects[0].mSelectedRecipes == null || objects[0].mSelectedRecipes.Count == 0)
				{
					return null;
				}
				return objects[0].mSelectedRecipes;
			}

			private List<MenuRecipeInfo> GetFoodsAtOrBelowCost(int cost)
			{
				List<MenuRecipeInfo> foodList = GetFoodList();
				if (foodList == null || foodList.Count == 0)
				{
					return null;
				}
				List<MenuRecipeInfo> list = new List<MenuRecipeInfo>(foodList.Count);
				for (int i = 0; i < foodList.Count; i++)
				{
					if (foodList[i].Cost <= cost)
					{
						list.Add(foodList[i]);
					}
				}
				if (list.Count == 0)
				{
					return null;
				}
				return list;
			}

			private MenuRecipeInfo PickGoodFoodForMe(Sim actor)
			{
				int cost = actor.FamilyFunds;
				if (actor.TraitManager.HasElement(TraitNames.DiscountDiner))
				{
					cost = int.MaxValue;
				}
				List<MenuRecipeInfo> foodsAtOrBelowCost = GetFoodsAtOrBelowCost(cost);
				FavoriteFoodType favoriteFood = actor.SimDescription.FavoriteFood;
				if (favoriteFood != FavoriteFoodType.None)
				{
					for (int i = 0; i < foodsAtOrBelowCost.Count; i++)
					{
						if (foodsAtOrBelowCost[i].Favorite == favoriteFood)
						{
							return foodsAtOrBelowCost[i];
						}
					}
				}
				if (actor.SimDescription.IsVegetarian)
				{
					List<MenuRecipeInfo> list = new List<MenuRecipeInfo>(foodsAtOrBelowCost.Count);
					for (int j = 0; j < foodsAtOrBelowCost.Count; j++)
					{
						if (foodsAtOrBelowCost[j].IsVegetarian)
						{
							list.Add(foodsAtOrBelowCost[j]);
						}
					}
					if (list.Count > 0)
					{
						return RandomUtil.GetRandomObjectFromList(list);
					}
				}
				return RandomUtil.GetRandomObjectFromList(foodsAtOrBelowCost);
			}

			private void GiveFoodCostBuffAndDeductMoney(Sim actor, Recipe recipe, Quality quality)
			{
				IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
				if (objects == null || objects.Length < 1)
				{
					return;
				}
				bool flag = actor.TraitManager.HasElement(TraitNames.Frugal);
				float num = ComputeFoodCost(recipe);
				Household household = objects[0].FindMoneyGetter();
				int num2 = (int)num;
				switch (objects[0].mFoodMarkup)
				{
				case FoodMarkup.VeryLow:
					if (quality >= Quality.Nice)
					{
						actor.BuffManager.AddElement((BuffNames)5462585240442848368uL, flag ? 25 : 15, Origin.None);
					}
					num2 = (int)(num * kMarkupVeryLow);
					break;
				case FoodMarkup.Low:
					if (quality >= Quality.Nice)
					{
						actor.BuffManager.AddElement((BuffNames)5462585240442848369uL, flag ? 15 : 5, Origin.None);
					}
					num2 = (int)(num * kMarkupLow);
					break;
				case FoodMarkup.Regular:
					num2 = (int)(num * kMarkupRegular);
					break;
				case FoodMarkup.High:
					if (quality <= Quality.Excellent)
					{
						actor.BuffManager.AddElement((BuffNames)5462585240442848370uL, flag ? (-15) : (-5), Origin.None);
					}
					num2 = (int)(num * kMarkupHigh);
					break;
				case FoodMarkup.VeryHigh:
					if (quality <= Quality.Excellent)
					{
						actor.BuffManager.AddElement((BuffNames)5462585240442848371uL, flag ? (-25) : (-15), Origin.None);
					}
					num2 = (int)(num * kMarkupVeryHigh);
					break;
				}
				if (num2 > actor.FamilyFunds)
				{
					num2 = actor.FamilyFunds;
				}
				if (!actor.TraitManager.HasElement(TraitNames.DiscountDiner))
				{
					actor.ModifyFunds(-num2);
				}
				if (household != null && actor.Household != household)
				{
					household.ModifyFamilyFunds(num2);
				}
			}

			private bool IsAnySimWorking()
			{
				IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
				if (objects == null || objects.Length < 1)
				{
					return false;
				}
				for (int i = 0; i < objects.Length; i++)
				{
					if (objects[i].mPreferredChef == 0)
					{
						continue;
					}
					SimDescription simDescription = SimDescription.Find(objects[i].mPreferredChef);
					if (simDescription == null)
					{
						continue;
					}
					Sim createdSim = simDescription.CreatedSim;
					if (createdSim != null)
					{
						DoingChefStuffPosture doingChefStuffPosture = createdSim.Posture as DoingChefStuffPosture;
						if (doingChefStuffPosture != null && doingChefStuffPosture.Target == objects[i] && createdSim.LotCurrent == LotCurrent)
						{
							return true;
						}
					}
				}
				return false;
			}

			private Quality GetFoodQuality()
			{
				IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
				if (objects == null || objects.Length < 1)
				{
					return Quality.Neutral;
				}
				switch (objects[0].mChefQuality)
				{
				case ChefQuality.LineCook:
					return RandomUtil.GetRandomObjectFromList(kQualityLineCook);
				case ChefQuality.SousChef:
					return RandomUtil.GetRandomObjectFromList(kQualitySousChef);
				case ChefQuality.ExecutiveChef:
					return RandomUtil.GetRandomObjectFromList(kQualityExecutiveChef);
				default:
					return Quality.Neutral;
				}
			}
		}

		[RuntimeExport]
		public class TrayProp : GameObject, ICarryable, IBaseCarryable, IHasRouteRadius, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
		{
			public float CarryRouteToObjectRadius
			{
				get
				{
					return 0.45f;
				}
			}

			public string CarryModelName
			{
				get
				{
					return "accessoryTray";
				}
			}

			public override void OnCreation()
			{
				base.OnCreation();
			}

			public override void OnStartup()
			{
			}
		}

		private const ulong kGuidIndustrialOven_Value = 5462585240442848368uL;

		private const ulong kGuidIndustrialOven_GoodDeal = 5462585240442848369uL;

		private const ulong kGuidIndustrialOven_Expensive = 5462585240442848370uL;

		private const ulong kGuidIndustrialOven_Pricey = 5462585240442848371uL;

		private static readonly string sLocalizationKey = "Sims3.Store.Objects".Substring(6).Replace('.', '/') + "/IndustrialOven";

		private ulong mPreferredChef;

		private ulong mRecentlyFired;

		private ChefQuality mChefQuality;

		public List<MenuRecipeInfo> mSelectedRecipes;

		private FoodMarkup mFoodMarkup = FoodMarkup.Regular;

		private float mOvenHoursStart = 8f;

		private float mOvenHoursEnd = 18f;

		private float kOneMinuteInHours = 0.017f;

		private AlarmHandle mChefJobAlarmEarly = AlarmHandle.kInvalidHandle;

		private AlarmHandle mChefJobAlarmLate = AlarmHandle.kInvalidHandle;

		private AlarmHandle mChefJobFetchMidJobAlarm = AlarmHandle.kInvalidHandle;

		private float mDailyQuitChance;

		private OutfitCategories mOriginalOutfitCategory;

		private SimOutfit mOriginalSimOutfit;

		private DateAndTime mLastPaid = DateAndTime.Invalid;

		[TunableComment("Cooking skill level equivalent for line cook chefs")]
		[Tunable]
		private static int kChefSkillLineCook = 4;

		[Tunable]
		[TunableComment("Cooking skill level equivalent for the sous chefs")]
		private static int kChefSkillSousChef = 6;

		[Tunable]
		[TunableComment("Cooking skill level equivalent for the executive chefs")]
		private static int kChefSkillExecutiveChef = 99;

		[Tunable]
		[TunableComment("Cost of this cook per day")]
		private static int kChefCostLineCook = 25;

		[Tunable]
		[TunableComment("Cost of this cook per day")]
		private static int kChefCostSousChef = 50;

		[Tunable]
		[TunableComment("Cost of this cook per day")]
		private static int kChefCostExecutiveChef = 100;

		[TunableComment("Distance of the chef from the menu when taking the orders")]
		[Tunable]
		private static float kChefDistanceFromSimToTakeOrder = 3f;

		[Tunable]
		[TunableComment("Minimum time to spend playing the loop, per sim getting their order taken.  More sims at the table take this many extra sim minutes.")]
		private static float kTimeToWaitPerSimOrderingFood = 1f;

		[Tunable]
		[TunableComment("Markup for very low qualify food, default 0.5 (50%)")]
		private static float kMarkupVeryLow = 0.5f;

		[Tunable]
		[TunableComment("Markup for low qualify food, default 0.75 (75%)")]
		private static float kMarkupLow = 0.75f;

		[Tunable]
		[TunableComment("Markup for medium qualify food, default 1.0 (100%)")]
		private static float kMarkupRegular = 1f;

		[TunableComment("Markup for high qualify food, default 1.25 (125%)")]
		[Tunable]
		private static float kMarkupHigh = 1.25f;

		[TunableComment("Markup for very high qualify food, default 1.5 (150%)")]
		[Tunable]
		private static float kMarkupVeryHigh = 1.5f;

		[Tunable]
		[TunableComment("Hours before the venue hours to send the chef to work")]
		private static float kChefHoursBeforeWorkToHeadToWork = 0.5f;

		[TunableComment("Hours in the day a shift can start")]
		[Tunable]
		private static float[] kWorkHourStart = new float[3] { 8f, 11f, 15f };

		[TunableComment("Number of hours to work in a shift, if not a venue")]
		[Tunable]
		private static float kWorkHourDuration = 10f;

		[Tunable]
		[TunableComment("Quality of food range for this level of chef")]
		private static Quality[] kQualityLineCook = new Quality[3]
		{
			Quality.Neutral,
			Quality.Nice,
			Quality.VeryNice
		};

		[TunableComment("Quality of food range for this level of chef")]
		[Tunable]
		private static Quality[] kQualitySousChef = new Quality[3]
		{
			Quality.VeryNice,
			Quality.Great,
			Quality.Excellent
		};

		[TunableComment("Quality of food range for this level of chef")]
		[Tunable]
		private static Quality[] kQualityExecutiveChef = new Quality[3]
		{
			Quality.Excellent,
			Quality.Outstanding,
			Quality.Perfect
		};

		[TunableComment("Quality of food you cook on the quick meal")]
		[Tunable]
		private static Quality[] kQualityQuickMeal = new Quality[3]
		{
			Quality.Great,
			Quality.Excellent,
			Quality.Outstanding
		};

		[Tunable]
		[TunableComment("Additional daily chance a chef will quit if they don't get a raise.  This accumulates daily.")]
		private static float kQuitChanceDailyBump = 5f;

		[TunableComment("Additional chance a chef will quit if their pay is cut.")]
		[Tunable]
		private static float kQuitChanceAfterPayDecreaseBump = 20f;

		[Tunable]
		[TunableComment("Keep verifying that the chef is actually doing chef things this many minutes.  Probably shouldn't be modified.")]
		private static float kChefAlarmContinuousSummonFrequncy = 15f;

		private List<Cabinetry> mCounterUtilsList;

		private static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, sLocalizationKey + ":" + name, parameters);
		}

		public override void OnCreation()
		{
			base.OnCreation();
		}

		public override void OnStartup()
		{
			World.OnObjectPlacedInLotEventHandler -= LoadSettingsToMatchLot;
			World.OnObjectPlacedInLotEventHandler += LoadSettingsToMatchLot;
			AddInteraction(SetMenuChoices.Singleton);
			AddInteraction(FireChef.Singleton);
			AddInteraction(HireChef.Singleton);
			AddInteraction(SetFoodMarkup.Singleton);
			AddInteraction(SetChefQuality.Singleton);
			AddInteraction(SetWorkingHours.Singleton);
			AddInteraction(FixQuickMeal.Singleton);
			RestartAlarms();
			ValidateRecipeList();
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			debugInteractions.Add(DEBUG_MakeMeTheChef.Singleton);
			debugInteractions.Add(DEBUG_FocusOnChef.Singleton);
			base.AddDebugInteractions(debugInteractions);
		}

		private void Cleanup()
		{
			World.OnObjectPlacedInLotEventHandler -= LoadSettingsToMatchLot;
			DeleteAlarms();
		}

		public override void Destroy()
		{
			Cleanup();
			base.Destroy();
		}

		public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
		{
			CounterUtils.OnHandToolPickup(this, ref mCounterUtilsList);
		}

		public override void OnHandToolMovement()
		{
			CounterUtils.OnHandToolMovement(this, ref mCounterUtilsList);
		}

		public override void OnHandToolPlacement()
		{
			CounterUtils.OnHandToolPlacement(this, ref mCounterUtilsList);
		}

		public override void OnHandToolDeleted()
		{
			Cleanup();
			CounterUtils.OnHandToolDeleted(this, ref mCounterUtilsList);
		}

		public override void OnHandToolHidden()
		{
			CounterUtils.OnHandToolHidden(this, ref mCounterUtilsList);
		}

		public void RetestHoursOfOperation()
		{
			if (LotCurrent.IsCommunityLot)
			{
				float openHour = mOvenHoursStart;
				float closingHour = mOvenHoursEnd;
				if (LotCurrent.GetHoursOfOperation(ref openHour, ref closingHour) && (openHour != mOvenHoursStart || closingHour != mOvenHoursEnd))
				{
					mOvenHoursStart = openHour;
					mOvenHoursEnd = closingHour;
					RestartAlarms();
				}
			}
		}

		private void DeleteAlarms()
		{
			if (mChefJobAlarmEarly != AlarmHandle.kInvalidHandle)
			{
				RemoveAlarm(mChefJobAlarmEarly);
				mChefJobAlarmEarly = AlarmHandle.kInvalidHandle;
			}
			if (mChefJobAlarmLate != AlarmHandle.kInvalidHandle)
			{
				RemoveAlarm(mChefJobAlarmLate);
				mChefJobAlarmLate = AlarmHandle.kInvalidHandle;
			}
			if (mChefJobFetchMidJobAlarm != AlarmHandle.kInvalidHandle)
			{
				RemoveAlarm(mChefJobFetchMidJobAlarm);
				mChefJobFetchMidJobAlarm = AlarmHandle.kInvalidHandle;
			}
		}

		private void RestartAlarms()
		{
			DeleteAlarms();
			float hour = SimClock.CurrentTime().Hour;
			float num = mOvenHoursStart;
			float num2 = num - hour - kChefHoursBeforeWorkToHeadToWork;
			float num3 = num - hour + kOneMinuteInHours;
			for (; num2 < 0f; num2 += 24f)
			{
			}
			for (; num3 < 0f; num3 += 24f)
			{
			}
			mChefJobAlarmEarly = AddAlarm(num2, TimeUnit.Hours, SummonChef, "Oven chef-summon alarm", AlarmType.AlwaysPersisted);
			mChefJobAlarmLate = AddAlarm(num3, TimeUnit.Hours, SummonChef, "Oven chef-summon alarm", AlarmType.AlwaysPersisted);
			if (SimClock.IsTimeBetweenTimes(mOvenHoursStart, mOvenHoursEnd))
			{
				mChefJobFetchMidJobAlarm = AddAlarm(kChefAlarmContinuousSummonFrequncy, TimeUnit.Minutes, SummonChef, "Oven chef-summon alarm", AlarmType.AlwaysPersisted);
			}
		}

		private void PayChefForTodayIfHaventAlready(Sim actor)
		{
			bool flag = true;
			if (mLastPaid != DateAndTime.Invalid && SimClock.ElapsedTime(TimeUnit.Hours, mLastPaid) < 2f * kWorkHourDuration)
			{
				flag = false;
			}
			Household household = FindMoneyGetter();
			if (flag && household != null)
			{
				int num = kChefCostLineCook;
				switch (mChefQuality)
				{
				case ChefQuality.LineCook:
					num = kChefCostLineCook;
					break;
				case ChefQuality.SousChef:
					num = kChefCostSousChef;
					break;
				case ChefQuality.ExecutiveChef:
					num = kChefCostExecutiveChef;
					break;
				}
				int familyFunds = household.FamilyFunds;
				if (num > familyFunds)
				{
					num = familyFunds;
					StyledNotification.Format format = new StyledNotification.Format(LocalizeString(false, "CannotPayChef", actor, num), actor.ObjectId, ObjectId, StyledNotification.NotificationStyle.kGameMessageNegative);
					StyledNotification.Show(format);
					mRecentlyFired = mPreferredChef;
					mPreferredChef = 0uL;
				}
				household.ModifyFamilyFunds(-num);
				actor.ModifyFunds(num);
				mLastPaid = SimClock.CurrentTime();
			}
		}

		private Household FindMoneyGetter()
		{
			Household household = LotCurrent.Household;
			if (household == null)
			{
				List<PropertyData> list = RealEstateManager.AllPropertiesFromAllHouseholds();
				for (int i = 0; i < list.Count; i++)
				{
					if (list[i] != null && LotCurrent.LotId == list[i].LotId && list[i].Owner != null && list[i].Owner.OwningHousehold != null)
					{
						household = list[i].Owner.OwningHousehold;
						break;
					}
				}
			}
			return household;
		}

		public void ChangeSimToChefOutfit(Sim s)
		{
			if (mOriginalSimOutfit != null || s.CurrentOutfitCategory == OutfitCategories.Singed || s.Service is GrimReaper || s.SimDescription.TeenOrBelow)
			{
				return;
			}
			SimOutfit simOutfit = null;
			SimDescription simDescription = s.SimDescription;
			string name = "career_execchef_" + (s.IsFemale ? "female" : "male") + (simDescription.Elder ? "elder" : "");
			ResourceKey key = ResourceKey.CreateOutfitKeyFromProductVersion(name, ProductVersion.BaseGame);
			simOutfit = OutfitUtils.CreateOutfitForSim(simDescription, key, OutfitCategories.Career, true);
			if (simOutfit != null && !(s.CurrentOutfit.Key == simOutfit.Key))
			{
				mOriginalSimOutfit = s.CurrentOutfit;
				mOriginalOutfitCategory = s.CurrentOutfitCategory;
				Sim.SwitchOutfitHelper switchOutfitHelper = new Sim.SwitchOutfitHelper(s, simOutfit.Key);
				if (switchOutfitHelper != null)
				{
					switchOutfitHelper.Start();
					switchOutfitHelper.Wait(true);
					s.SwitchToOutfitWithSpin(simOutfit.Key);
					switchOutfitHelper.Dispose();
				}
			}
		}

		public void ChangeSimToPreviousOutfit(Sim s)
		{
			if (mOriginalSimOutfit == null || s.CurrentOutfitCategory == OutfitCategories.Singed)
			{
				return;
			}
			if (s.CurrentOutfitCategory == OutfitCategories.Career)
			{
				s.SimDescription.RemoveOutfit(OutfitCategories.Career, s.CurrentOutfitIndex, true);
				if (s.SimDescription.HasOutfit(mOriginalOutfitCategory, mOriginalSimOutfit.Key) >= 0)
				{
					Sim.SwitchOutfitHelper switchOutfitHelper = new Sim.SwitchOutfitHelper(s, mOriginalSimOutfit.Key);
					if (switchOutfitHelper != null)
					{
						switchOutfitHelper.Start();
						switchOutfitHelper.Wait(true);
						s.SwitchToOutfitWithSpin(mOriginalSimOutfit.Key);
						switchOutfitHelper.Dispose();
						mOriginalSimOutfit = null;
						return;
					}
				}
			}
			Sim.SwitchOutfitHelper switchOutfitHelper2 = new Sim.SwitchOutfitHelper(s, Sim.ClothesChangeReason.Force, OutfitCategories.Everyday);
			if (switchOutfitHelper2 != null)
			{
				switchOutfitHelper2.Start();
				switchOutfitHelper2.Wait(true);
				s.SwitchToOutfitWithoutSpin(Sim.ClothesChangeReason.Force, OutfitCategories.Everyday);
				switchOutfitHelper2.Dispose();
			}
			mOriginalSimOutfit = null;
		}

		private bool CanBeActiveChef(SimDescription desc)
		{
			if (desc != null)
			{
				Sim activeActor = Sim.ActiveActor;
				if (activeActor != null && activeActor.Household == desc.Household)
				{
					return false;
				}
				if (desc.CreatedSim != null && desc.CreatedSim.Posture is DoingChefStuffPosture)
				{
					return true;
				}
				if (!desc.IsHuman || desc.TeenOrBelow || desc.Elder || desc.IsServicePerson || desc.HasActiveRole || desc.AssignedRole != null || desc.Occupation != null || desc.OccultManager.HasAnyOccultType() || desc.IsZombie || desc.IsGhost)
				{
					return false;
				}
				return true;
			}
			return false;
		}

		private bool AnyOneHome(SimDescription desc)
		{
			if (LotCurrent.IsResidentialLot)
			{
				if (desc.LotHome == LotCurrent)
				{
					return true;
				}
				Household household = LotCurrent.Household;
				if (household != null)
				{
					foreach (Sim sim in household.Sims)
					{
						if (sim.IsAtHome)
						{
							return true;
						}
					}
				}
				return false;
			}
			return true;
		}

		private void SummonChef()
		{
			RetestHoursOfOperation();
			RestartAlarms();
			if (!InWorld || InInventory || mPreferredChef == 0)
			{
				return;
			}
			SimDescription simDescription = SimDescription.Find(mPreferredChef);
			if (!CanBeActiveChef(simDescription))
			{
				simDescription = null;
			}
			if (simDescription == null)
			{
				simDescription = HireNewChef();
				StyledNotification.Format format = new StyledNotification.Format(LocalizeString(simDescription.IsFemale, "ChefSwitched", simDescription.GetNameProxy()), ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
			}
			if (!AnyOneHome(simDescription))
			{
				return;
			}
			Sim sim = simDescription.CreatedSim;
			if (sim == null)
			{
				sim = simDescription.Instantiate(LotCurrent);
				DoingChefStuffPosture posture = new DoingChefStuffPosture(sim, this, null);
				sim.Posture = posture;
			}
			if (sim == null || sim.Posture is DoingChefStuffPosture)
			{
				return;
			}
			if (mChefQuality != ChefQuality.ExecutiveChef)
			{
				if (RandomUtil.RandomChance(mDailyQuitChance))
				{
					StyledNotification.Format format2 = new StyledNotification.Format(LocalizeString(simDescription.IsFemale, "ChefQuit", simDescription.GetNameProxy()), ObjectId, sim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
					Audio.StartObjectSound(ObjectId, "sting_oven_chef_quit", false);
					StyledNotification.Show(format2);
					Sim.MakeSimGoHome(sim, false);
					mRecentlyFired = mPreferredChef;
					mPreferredChef = 0uL;
					return;
				}
				mDailyQuitChance += kQuitChanceDailyBump;
				if (RandomUtil.RandomChance(mDailyQuitChance))
				{
					StyledNotification.Format format3 = new StyledNotification.Format(LocalizeString(simDescription.IsFemale, "ChefWantsRaise", simDescription.GetNameProxy()), ObjectId, sim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
					StyledNotification.Show(format3);
				}
			}
			mOriginalOutfitCategory = OutfitCategories.None;
			mOriginalSimOutfit = null;
			sim.GreetSimOnLot(LotCurrent);
			InteractionInstance entry = PostureIdle.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), false, false);
			sim.InteractionQueue.AddNext(entry);
		}

		private int GetChefSkill()
		{
			switch (mChefQuality)
			{
			case ChefQuality.LineCook:
				return kChefSkillLineCook;
			case ChefQuality.SousChef:
				return kChefSkillSousChef;
			case ChefQuality.ExecutiveChef:
				return kChefSkillExecutiveChef;
			default:
				return kChefSkillLineCook;
			}
		}

		private List<Recipe> GetAvailableRecipes(int chefSkill)
		{
			List<Recipe> recipes = Recipe.Recipes;
			List<Recipe> list = new List<Recipe>();
			for (int i = 0; i < recipes.Count; i++)
			{
				if (!recipes[i].IsPetFood && (recipes[i].AvailableForBreakfast || recipes[i].AvailableForBrunch || recipes[i].AvailableForLunch || recipes[i].AvailableForDinner || recipes[i].Key.Equals("EP9KeyLimePie") || recipes[i].Key.Equals("EP9CheeseDanish") || recipes[i].Key.Equals("GrasshopperPie") || recipes[i].Key.Equals("PulledPork")) && !(recipes[i].Key == "Ambrosia") && !(recipes[i].Key == "VampireFood") && !(recipes[i].Key == "Wedding Cake") && !(recipes[i].Key == "AlooMasalaCurry") && !(recipes[i].Key == "Ceviche") && !(recipes[i].Key == "ChiliConCarne") && !(recipes[i].Key == "VegetarianChili") && !(recipes[i].Key == "FirecrackerShrimp") && !(recipes[i].Key == "FirecrackerTofu") && !(recipes[i].Key == "HotAndSourSoup") && recipes[i].CookingSkillLevelRequired <= chefSkill)
				{
					list.Add(recipes[i]);
				}
			}
			return list;
		}

		private static int ComputeFoodCost(Recipe r)
		{
			int registerValue = r.RegisterValue;
			int result = r.CalculateCost(new List<Ingredient>(), new List<Ingredient>());
			if (registerValue != 0)
			{
				result = registerValue;
			}
			return result;
		}

		private void LoadSettingsToMatchLot(object sender, EventArgs e)
		{
			World.OnObjectPlacedInLotEventArgs e2 = e as World.OnObjectPlacedInLotEventArgs;
			if (e2 == null || e2.ObjectId != ObjectId)
			{
				return;
			}
			float openHour = mOvenHoursStart;
			float closingHour = mOvenHoursEnd;
			if (LotCurrent.GetHoursOfOperation(ref openHour, ref closingHour))
			{
				mOvenHoursStart = openHour;
				mOvenHoursEnd = closingHour;
			}
			IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null && this != objects[i])
				{
					mChefQuality = objects[i].mChefQuality;
					mFoodMarkup = objects[i].mFoodMarkup;
					mOvenHoursStart = objects[i].mOvenHoursStart;
					mOvenHoursEnd = objects[i].mOvenHoursEnd;
					if (objects[i].mSelectedRecipes != null)
					{
						mSelectedRecipes = new List<MenuRecipeInfo>(objects[i].mSelectedRecipes);
					}
				}
			}
		}

		private bool PeopleNeedToOrder()
		{
			Menu[] objects = LotCurrent.GetObjects<Menu>();
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null && objects[i].mOrderingState == Menu.OrderingState.Deciding && objects[i].mServingChefSimId == 0)
				{
					return true;
				}
			}
			return false;
		}

		private Menu PeopleWaitingForFood(Sim actor)
		{
			Menu[] objects = LotCurrent.GetObjects<Menu>();
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null && objects[i].mServingChefSimId == actor.SimDescription.SimDescriptionId)
				{
					return objects[i];
				}
			}
			return null;
		}

		private Menu FindBestMenuToGetOrder()
		{
			Menu[] objects = LotCurrent.GetObjects<Menu>();
			List<Menu> list = new List<Menu>(objects.Length);
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null && objects[i].mOrderingState == Menu.OrderingState.Deciding && objects[i].mServingChefSimId == 0)
				{
					list.Add(objects[i]);
				}
			}
			if (list.Count != 0)
			{
				list.Sort(MenuSortByWaitTime);
				return list[0];
			}
			return null;
		}

		private int MenuSortByWaitTime(Menu a, Menu b)
		{
			return a.mTimeStartedWaiting.CompareTo(b.mTimeStartedWaiting);
		}

		private int MarkAllTableMenusAsChefEnRoute(Menu target, Sim actor)
		{
			if (target == null)
			{
				return 0;
			}
			List<Menu> list = new List<Menu>();
			GameObject gameObject = target.Parent as GameObject;
			if (gameObject != null)
			{
				List<Menu> containedObjectList = gameObject.GetContainedObjectList<Menu>(gameObject.GetContainmentSlots());
				for (int i = 0; i < containedObjectList.Count; i++)
				{
					if (containedObjectList[i].mOrderingState == Menu.OrderingState.Deciding && containedObjectList[i].mServingChefSimId == 0)
					{
						list.Add(containedObjectList[i]);
					}
				}
			}
			else
			{
				list.Add(target);
			}
			for (int j = 0; j < list.Count; j++)
			{
				list[j].mServingChefSimId = actor.SimDescription.SimDescriptionId;
			}
			return list.Count;
		}

		private int ClearAllTableMenusAsChefEnRoute(Menu target, Sim actor)
		{
			if (target == null)
			{
				return 0;
			}
			List<Menu> list = new List<Menu>();
			GameObject gameObject = target.Parent as GameObject;
			if (gameObject != null)
			{
				List<Menu> containedObjectList = gameObject.GetContainedObjectList<Menu>(gameObject.GetContainmentSlots());
				for (int i = 0; i < containedObjectList.Count; i++)
				{
					if (containedObjectList[i].mOrderingState == Menu.OrderingState.Deciding && containedObjectList[i].mServingChefSimId == actor.SimDescription.SimDescriptionId)
					{
						list.Add(containedObjectList[i]);
					}
				}
			}
			else
			{
				list.Add(target);
			}
			for (int j = 0; j < list.Count; j++)
			{
				list[j].mServingChefSimId = 0uL;
			}
			return list.Count;
		}

		private int MarkAllTableMenusAsOrdered(Menu target, Sim actor)
		{
			List<Menu> list = new List<Menu>();
			GameObject gameObject = target.Parent as GameObject;
			if (gameObject != null)
			{
				List<Menu> containedObjectList = gameObject.GetContainedObjectList<Menu>(gameObject.GetContainmentSlots());
				for (int i = 0; i < containedObjectList.Count; i++)
				{
					if (containedObjectList[i].mOrderingState == Menu.OrderingState.Deciding)
					{
						list.Add(containedObjectList[i]);
					}
				}
			}
			else
			{
				list.Add(target);
			}
			for (int j = 0; j < list.Count; j++)
			{
				list[j].mOrderingState = Menu.OrderingState.WaitingForFood;
				list[j].mServingChefSimId = actor.SimDescription.SimDescriptionId;
			}
			return list.Count;
		}

		private void DeliverFoodToMenuTable(Menu target, Sim actor)
		{
			List<Menu> list = new List<Menu>();
			GameObject gameObject = target.Parent as GameObject;
			if (gameObject != null)
			{
				List<Menu> containedObjectList = gameObject.GetContainedObjectList<Menu>(gameObject.GetContainmentSlots());
				for (int i = 0; i < containedObjectList.Count; i++)
				{
					if (containedObjectList[i].mOrderingState == Menu.OrderingState.WaitingForFood && containedObjectList[i].mServingChefSimId == actor.SimDescription.SimDescriptionId)
					{
						list.Add(containedObjectList[i]);
					}
				}
			}
			else
			{
				list.Add(target);
			}
			for (int j = 0; j < list.Count; j++)
			{
				list[j].mOrderingState = Menu.OrderingState.Delivered;
				list[j].mServingChefSimId = 0uL;
				list[j].mTimeStartedWaiting = DateAndTime.Invalid;
				list[j].ReplaceMenuWithFood();
			}
		}

		private SimDescription HireNewChef()
		{
			mLastPaid = DateAndTime.Invalid;
			mDailyQuitChance = 0f;
			List<SimDescription> list = new List<SimDescription>();
			List<SimDescription> list2 = new List<SimDescription>(Household.AllTownieSimDescriptions());
			IndustrialOven[] objects = Sims3.Gameplay.Queries.GetObjects<IndustrialOven>();
			List<ulong> list3 = new List<ulong>();
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null && objects[i].mPreferredChef != 0)
				{
					list3.Add(objects[i].mPreferredChef);
				}
			}
			for (int j = 0; j < list2.Count; j++)
			{
				if (CanBeActiveChef(list2[j]) && list2[j].SimDescriptionId != mRecentlyFired && !list3.Contains(list2[j].SimDescriptionId))
				{
					list.Add(list2[j]);
				}
			}
			if (list.Count == 0)
			{
				CASAgeGenderFlags age = (RandomUtil.CoinFlip() ? CASAgeGenderFlags.YoungAdult : CASAgeGenderFlags.Adult);
				CASAgeGenderFlags gender = (RandomUtil.CoinFlip() ? CASAgeGenderFlags.Male : CASAgeGenderFlags.Female);
				SimDescription simDescription = Genetics.MakeSim(age, gender, GameUtils.GetCurrentWorld(), uint.MaxValue);
				Genetics.AssignRandomTraits(simDescription);
				WorldName currentWorld = GameUtils.GetCurrentWorld();
				simDescription.FirstName = SimUtils.GetRandomGivenName(simDescription.IsMale, currentWorld);
				simDescription.LastName = SimUtils.GetRandomFamilyName(currentWorld);
				List<Household> townieHouseholds = Household.GetTownieHouseholds();
				if (townieHouseholds.Count > 0)
				{
					Household randomObjectFromList = RandomUtil.GetRandomObjectFromList(townieHouseholds);
					if (randomObjectFromList != null)
					{
						randomObjectFromList.Add(simDescription);
					}
				}
				if (simDescription.Household == null)
				{
					Household.NpcHousehold.Add(simDescription);
				}
				list.Add(simDescription);
			}
			SimDescription randomObjectFromList2 = RandomUtil.GetRandomObjectFromList(list);
			mPreferredChef = randomObjectFromList2.SimDescriptionId;
			return randomObjectFromList2;
		}

		private void SetMenusForAllOvens(List<MenuRecipeInfo> recipeStrings)
		{
			IndustrialOven[] objects = LotCurrent.GetObjects<IndustrialOven>();
			for (int i = 0; i < objects.Length; i++)
			{
				if (objects[i] != null)
				{
					if (objects[i].mSelectedRecipes != null)
					{
						objects[i].mSelectedRecipes.Clear();
					}
					objects[i].mSelectedRecipes = new List<MenuRecipeInfo>(recipeStrings);
				}
			}
		}

		private void VerifyMenuFoodLevelAndUpdateAllOvens()
		{
			if (mSelectedRecipes == null)
			{
				return;
			}
			int num = 0;
			switch (mChefQuality)
			{
			case ChefQuality.LineCook:
				num = kChefSkillLineCook;
				break;
			case ChefQuality.SousChef:
				num = kChefSkillSousChef;
				break;
			case ChefQuality.ExecutiveChef:
				num = kChefSkillExecutiveChef;
				break;
			}
			List<MenuRecipeInfo> list = new List<MenuRecipeInfo>();
			for (int i = 0; i < mSelectedRecipes.Count; i++)
			{
				if (mSelectedRecipes[i].Level <= num)
				{
					list.Add(mSelectedRecipes[i]);
				}
			}
			SetMenusForAllOvens(list);
		}

		private void ValidateRecipeList()
		{
			if (mSelectedRecipes == null)
			{
				return;
			}
			List<MenuRecipeInfo> list = new List<MenuRecipeInfo>(mSelectedRecipes.Count);
			for (int i = 0; i < mSelectedRecipes.Count; i++)
			{
				if (mSelectedRecipes[i].FindRecipe() != null)
				{
					list.Add(mSelectedRecipes[i]);
				}
			}
			mSelectedRecipes = list;
		}
	}
}
