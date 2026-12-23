using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Plumbing;
using Sims3.Gameplay.Objects.Rewards;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public abstract class ServingContainer : PreparedFood, IPartOfCookingProcess, IStackingCarryable, ICarryable, IBaseCarryable, IHasRouteRadius, IMicrowavable, IFishBait, IDish, ISpoilable, IFoodContainer, IHandleObjectEnviorenmentEvents, ISuctionable, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public class PreparedMealInfoTooltip : Tooltip
		{
			private enum ControlID
			{
				kMealNameID = 78249728,
				kMealQualityID,
				kPreparerNameID,
				kImageID
			}

			private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/ServingContainer/PreparedMealInfoTooltip";

			private const string kLayoutName = "PreparedMealInfoTooltip";

			private const int kTooltipWinExportID = 1;

			private const int BOTTOM_BORDER = 10;

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/CookingObjects/ServingContainer/PreparedMealInfoTooltip:" + name, parameters);
			}

			public PreparedMealInfoTooltip(ThumbnailKey thumbKey, string mealName, Quality mealQuality, string preparerName, bool bIsSpoiled)
				: base("PreparedMealInfoTooltip", 1)
			{
				if (mTooltipWindow == null)
				{
					return;
				}
				Sims3.UI.Window window = mTooltipWindow.GetChildByID(78249731u, true) as Sims3.UI.Window;
				if (window != null)
				{
					(window.Drawable as ImageDrawable).Image = UIManager.GetThumbnailImage(thumbKey);
					window.Invalidate();
				}
				Text text = mTooltipWindow.GetChildByID(78249728u, true) as Text;
				if (text != null)
				{
					if (bIsSpoiled)
					{
						mealName = LocalizeString("SpoiledFood", mealName);
					}
					text.Caption = mealName;
				}
				float num = 0f;
				float num2 = 0f;
				float num3 = 0f;
				Text text2 = mTooltipWindow.GetChildByID(78249730u, true) as Text;
				if (text2 != null)
				{
					num2 = text2.Area.Height;
					if (preparerName != null)
					{
						text2.Caption = LocalizeString("PreparedBy", preparerName);
						text2.AutoSize(true);
						if (text2.Area.Height > num2)
						{
							num += text2.Area.Height - num2;
						}
					}
					else
					{
						text2.Caption = "";
						num3 = text2.Area.Height + text2.Area.TopLeft.y;
						num -= num3;
						text2.Position = new Vector2(text2.Position.x, text2.Position.y - num3);
					}
				}
				Text text3 = mTooltipWindow.GetChildByID(78249729u, true) as Text;
				if (text3 != null)
				{
					num2 = text3.Area.Height;
					text3.Caption = Localization.LocalizeString("Gameplay/Objects/Gardening/Plant:QualityTooltipText", QualityHelper.GetQualityLocalizedString(mealQuality));
					text3.TextColor = QualityHelper.sQualityToTooltipColorHash[mealQuality];
					text3.AutoSize(true);
					if (text3.Area.Height > num2)
					{
						num += text3.Area.Height - num2;
					}
				}
				Rect area = mTooltipWindow.Area;
				area.Height += num;
				mTooltipWindow.Area = area;
			}
		}

		public class EnhanceFood : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, EnhanceFood>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Parent is PicnicBlanket)
					{
						return false;
					}
					if (target.CookingProcess == null || target.CookingProcess.Quality == Quality.Perfect)
					{
						return false;
					}
					if (!target.CookingProcess.NaturalCookEnhanced && !target.IsSpoiled && target.HasFood)
					{
						return target.ObjectSpecificEnhanceFoodTest();
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				BeginCommodityUpdates();
				StandardEntry(false);
				bool flag = Target is Plate || Target is PlateServing || Target is Bowl;
				string targetName = (flag ? "plate" : "bowlserving");
				EnterStateMachine("EnhanceFood", "Enter", "x", targetName);
				SetParameter("isPlateServing", flag);
				AnimateSim("EnhanceFood");
				Target.CookingProcess.NaturalCookEnhanced = true;
				Target.CookingProcess.FoodPoints += TraitTuning.NaturalCookTraitEnhanceFoodPoints;
				Target.CookingProcess.UpdateQuality();
				AnimateSim("Exit");
				CarrySystem.PutDown(Actor, SurfaceType.Normal, true);
				EndCommodityUpdates(true);
				StandardExit(false);
				return true;
			}
		}

		public class SpiceEnhanceFood : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, SpiceEnhanceFood>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Parent is PicnicBlanket)
					{
						return false;
					}
					if (target.CookingProcess == null || target.CookingProcess.Quality == Quality.Perfect)
					{
						return false;
					}
					if (!a.Inventory.ContainsType(typeof(SuperSpiceBottle), 1))
					{
						return false;
					}
					if (target.HasFood)
					{
						return target.ObjectSpecificEnhanceFoodTest();
					}
					return false;
				}
			}

			private SuperSpiceBottle mBottleToUse;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				mBottleToUse = Actor.Inventory.Find<SuperSpiceBottle>();
				if (mBottleToUse != null)
				{
					BeginCommodityUpdates();
					StandardEntry(false);
					EnterStateMachine("SuperSpice_SpiceFood", "Enter", "x");
					SetActor("plate", Target);
					SetActor("spiceBottle", mBottleToUse);
					AnimateSim("Exit");
					if (Target.IsSpoiled)
					{
						Target.Unspoil();
					}
					else
					{
						Target.CookingProcess.FoodPoints += SuperSpiceBottle.kSpiceFoodEnhancePoints;
					}
					Target.CookingProcess.UpdateQuality();
					AnimateSim("Exit");
					CarrySystem.PutDown(Actor, SurfaceType.Normal, true);
					EndCommodityUpdates(true);
					StandardExit(false);
					return true;
				}
				return false;
			}

			public override void Cleanup()
			{
				if (StandardEntryCalled)
				{
					mBottleToUse.Destroy();
				}
				base.Cleanup();
			}
		}

		public class AddAnHerb : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, AddAnHerb>
			{
				protected override bool Test(Sim actor, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Parent is PicnicBlanket)
					{
						return false;
					}
					if (!target.HasFood || target.HasHerb)
					{
						return false;
					}
					if (!Herb.HasHerbs(actor))
					{
						return false;
					}
					return true;
				}

				protected override string GetInteractionName(Sim actor, ServingContainer target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Abstracts/ScriptObject/AddAnHerb:InteractionName") + Localization.Ellipsis;
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					Herb.PopulatePickerWithHerbs(ref parameters, out listObjs, out headers, out NumSelectableRows);
				}
			}

			[Tunable]
			[TunableComment("Range: Cooking points.  Description: Bonus this food will receive when AddAnHerb is performed upon it.")]
			private static int kHerbFoodPoints = 15;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				Herb herb = GetSelectedObject() as Herb;
				if (herb == null)
				{
					return false;
				}
				if (Target.HasHerb)
				{
					return false;
				}
				if (!Actor.Inventory.TryToRemove(herb))
				{
					Actor.AddExitReason(ExitReason.FailedToRemoveFromInventory);
					return false;
				}
				BeginCommodityUpdates();
				StandardEntry(false);
				string targetName = "plate";
				EnterStateMachine("EnhanceFood", "Enter", "x", targetName);
				SetParameter("isPlateServing", true);
				AnimateSim("EnhanceFood");
				Target.AddHerb(herb);
				if (Target.IsSpoiled)
				{
					Target.Unspoil();
				}
				else
				{
					Target.CookingProcess.FoodPoints += kHerbFoodPoints;
				}
				Target.CookingProcess.UpdateQuality();
				EventTracker.SendEvent(EventTypeId.kAddedHerbToFood, Actor, herb);
				AnimateSim("Exit");
				CarrySystem.PutDown(Actor, SurfaceType.Normal, true);
				EndCommodityUpdates(true);
				DestroyObject(herb);
				StandardExit(false);
				return true;
			}
		}

		private sealed class SweetenItUp : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, SweetenItUp>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target is Cake)
					{
						return false;
					}
					if (!a.Inventory.ContainsType(typeof(Honey), 1))
					{
						return false;
					}
					if (target.CookingProcess != null && target.CookingProcess.SweetenedUpStrength >= 0)
					{
						return false;
					}
					if (target.CookingProcess != null && target.CookingProcess.Recipe != null && !target.CookingProcess.Recipe.IsDessert)
					{
						return false;
					}
					if (target.Parent is PicnicBlanket)
					{
						return false;
					}
					if (!target.IsSpoiled)
					{
						return target.HasFood;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				Honey highestQualityHoneyFromInventory = GetHighestQualityHoneyFromInventory();
				BeginCommodityUpdates();
				StandardEntry(false);
				string targetName = ((Target is Plate || Target is PlateServing || Target is Bowl) ? "plate" : "bowl");
				EnterStateMachine("SweetenItUp", "Enter", "x", targetName);
				mCurrentStateMachine.SetActor("honey", highestQualityHoneyFromInventory);
				AnimateSim("Exit");
				Target.CookingProcess.SweetenedUpStrength = BuffLifeIsSweet.GetBuffValueForQuality(highestQualityHoneyFromInventory.GetQuality());
				Target.CookingProcess.FoodPoints += (int)Honey.GetFoodPointBonusForHoneyQuality(highestQualityHoneyFromInventory.GetQuality());
				Target.CookingProcess.UpdateQuality();
				highestQualityHoneyFromInventory.Destroy();
				CarrySystem.PutDown(Actor, SurfaceType.Normal, true);
				EndCommodityUpdates(true);
				StandardExit(false);
				EventTracker.SendEvent(EventTypeId.kSweetenedDessert, Actor, Target);
				return true;
			}

			public override void Cleanup()
			{
				base.Cleanup();
			}

			private Honey GetHighestQualityHoneyFromInventory()
			{
				List<IGameObject> list = Actor.Inventory.FindAllOfType(typeof(Honey));
				Honey honey = null;
				foreach (Honey item in list)
				{
					if (item != null && (honey == null || item.GetQuality() > honey.GetQuality()))
					{
						honey = item;
					}
				}
				return honey;
			}
		}

		public class PutAwayLeftovers : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, PutAwayLeftovers>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Parent is PicnicBlanket || target.Parent is BakeSaleTable)
					{
						return false;
					}
					if (target.LotCurrent != null && target.LotCurrent.GetObjects<Fridge>().Length == 0)
					{
						return false;
					}
					if (target is Cake)
					{
						Cake cake = target as Cake;
						if (!cake.CakeStarted && !cake.IsSpoiled)
						{
							return false;
						}
					}
					if (!target.IsServiceableBySim(a))
					{
						return false;
					}
					return CanContainerBePutAway(target);
				}
			}

			private Fridge FridgeUsed;

			private ImpassableRegion mImpassableRegion = new ImpassableRegion();

			private bool mbAddedToUseList;

			public static readonly InteractionDefinition Singleton = new Definition();

			public static bool CanContainerBePutAway(ServingContainer container)
			{
				if (!container.InUse && container.CookingProcess != null && (container.CookingProcess.CurrentStep == CookingStep.None || container.CookingProcess.CurrentStep == CookingStep.Done) && container.HasFoodLeft() && !container.IsSpoiled)
				{
					return container.ObjectSpecificPutAwayLeftoverTest();
				}
				return false;
			}

			public override void Cleanup()
			{
				base.Cleanup();
				if (FridgeUsed != null && FridgeUsed.SimLine != null)
				{
					if (mbAddedToUseList)
					{
						FridgeUsed.RemoveFromUseList(Actor);
					}
					mImpassableRegion.Cleanup();
					mImpassableRegion = null;
					FridgeUsed.SimLine.RemoveFromQueue(Actor);
				}
			}

			protected override bool Run()
			{
				bool flag = false;
				if (Target.Parent != Actor)
				{
					flag = CarrySystem.PickUp(Actor, Target);
				}
				if (!flag || Actor.HasExitReason())
				{
					if (Actor.IsHoldingAnything())
					{
						Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
					}
					return false;
				}
				bool flag2 = false;
				if (Target.HasFoodLeft())
				{
					int num = 3;
					while (num > 0 && !flag2)
					{
						FridgeUsed = GlobalFunctions.GetClosestObject<Fridge>(Actor, false, true, null, null);
						if (FridgeUsed == null || FridgeUsed.LotCurrent == null || (FridgeUsed.LotCurrent.Household == null && Household.ActiveHousehold.RealEstateManager.FindProperty(FridgeUsed.LotCurrent) == null))
						{
							break;
						}
						if (FridgeUsed.RouteToOpen(this, false))
						{
							mImpassableRegion.AddMember(Actor);
							mImpassableRegion.AddMember(FridgeUsed);
							mImpassableRegion.UpdateFootprint();
							FridgeUsed.AddToUseList(Actor);
							mbAddedToUseList = true;
							BeginCommodityUpdates();
							flag2 = FridgeUsed.PutServingContainerInFridge(this, Target);
							EndCommodityUpdates(flag2);
						}
						else if (Actor.ExitReason == ExitReason.ObjectStateChanged)
						{
							Actor.RemoveExitReason(ExitReason.ObjectStateChanged);
						}
						num--;
					}
				}
				if (!flag2)
				{
					Actor.ClearExitReasons();
					if (Actor.IsHoldingAnything())
					{
						Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
					}
					return false;
				}
				return true;
			}
		}

		private sealed class StoreRecipe : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, StoreRecipe>
			{
				public string[] MenuPath;

				public string MenuText;

				public FoodReplicator Replicator;

				public int SlotIndex = -1;

				public bool ReplicatorSlotBlocked;

				public Definition()
				{
				}

				public Definition(FoodReplicator replicator, int slotIndex, string[] menuPath, string menuText, bool bSlotBlocked)
				{
					Replicator = replicator;
					SlotIndex = slotIndex;
					MenuPath = menuPath;
					MenuText = menuText;
					ReplicatorSlotBlocked = bSlotBlocked;
				}

				protected override string GetInteractionName(Sim a, ServingContainer target, InteractionObjectPair interaction)
				{
					return MenuText;
				}

				public override string[] GetPath(bool isFemale)
				{
					return MenuPath;
				}

				private string CannotBeReplicated()
				{
					return LocalizeString("CannotBeReplicated");
				}

				private string CantReplicateReplicatedFood()
				{
					return LocalizeString("CantReplicateReplicatedFood");
				}

				private string SlotBlocked()
				{
					return LocalizeString("SlotBlocked");
				}

				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.InUse || target.CookingProcess == null)
					{
						return false;
					}
					if (!target.HasFoodLeft())
					{
						return false;
					}
					if (ReplicatorSlotBlocked)
					{
						greyedOutTooltipCallback = SlotBlocked;
						return false;
					}
					if (!target.Replicatable)
					{
						greyedOutTooltipCallback = CannotBeReplicated;
						return false;
					}
					if (target.CookingProcess.IsReplicated)
					{
						greyedOutTooltipCallback = CantReplicateReplicatedFood;
						return false;
					}
					return true;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ServingContainer target, List<InteractionObjectPair> results)
				{
					FoodReplicator[] objects = Queries.GetObjects<FoodReplicator>(target.LotCurrent);
					bool flag = objects.Length > 1;
					int num = 1;
					FoodReplicator[] array = objects;
					foreach (FoodReplicator foodReplicator in array)
					{
						IGameObject containedObject = foodReplicator.GetContainedObject(FoodReplicator.kPlateSlot);
						bool bSlotBlocked = containedObject != null && containedObject != target;
						if (foodReplicator.HasEmptySlots)
						{
							string[] menuPath = ((!flag) ? new string[0] : new string[1] { LocalizeString("FoodReplicatorPath", num) });
							results.Add(new InteractionObjectPair(new Definition(foodReplicator, -1, menuPath, LocalizeString("Store", target.CookingProcess.RecipeNameFinal), bSlotBlocked), target));
						}
						else
						{
							string[] menuPath2 = ((!flag) ? new string[1] { LocalizeString("StoreOverPath") } : new string[2]
							{
								LocalizeString("FoodReplicatorPath", num),
								LocalizeString("StoreOverPath")
							});
							for (int j = 0; j < foodReplicator.StoredRecipes.Count; j++)
							{
								FoodReplicator.ReplicationRecord replicationRecord = foodReplicator.StoredRecipes[j];
								results.Add(new InteractionObjectPair(new Definition(foodReplicator, j, menuPath2, LocalizeString("StoreOver", replicationRecord.CookingProcess.RecipeNameFinal), bSlotBlocked), target));
							}
						}
						num++;
					}
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/ServingContainer/StoreRecipe";

			private FoodReplicator mReplicator;

			private int mSlotIndex = -1;

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/CookingObjects/ServingContainer/StoreRecipe:" + name, parameters);
			}

			public override void ConfigureInteraction()
			{
				base.ConfigureInteraction();
				Definition definition = (Definition)InteractionDefinition;
				mReplicator = definition.Replicator;
				mSlotIndex = definition.SlotIndex;
			}

			protected override bool Run()
			{
				if (Target.Parent != mReplicator && !CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				return mReplicator.PushStoreRecipe(Actor, mSlotIndex, Target.Parent == mReplicator);
			}
		}

		public class ServingContainer_CleanUp : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, ServingContainer_CleanUp>, IProvidesTraitShortcutName
			{
				public bool CleanAllDishesOnLot;

				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate1;

				public Definition()
				{
				}

				public Definition(bool bAllDishes)
				{
					CleanAllDishesOnLot = bAllDishes;
				}

				private static bool CheckDishwasher(Dishwasher obj)
				{
					if (!obj.Repairable.Broken)
					{
						return !obj.Charred;
					}
					return false;
				}

				private static bool CheckSink(Sink obj)
				{
					if (!obj.Repairable.Broken)
					{
						return !obj.Charred;
					}
					return false;
				}

				private static bool CheckFutureFoodSynthesizer(FutureFoodSynthesizer obj)
				{
					return !obj.Charred;
				}

				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!CanCleanUpOrRecycleTest(a, target, isAutonomous))
					{
						return false;
					}
					Lot lotCurrent = target.LotCurrent;
					if (a.Inventory != null && a.Inventory.Contains(target))
					{
						lotCurrent = a.LotCurrent;
					}
					if (lotCurrent != null && lotCurrent.GetObjects<Dishwasher>(CheckDishwasher).Count == 0 && lotCurrent.GetObjects<Sink>(CheckSink).Count == 0 && lotCurrent.GetObjects<FutureFoodSynthesizer>(CheckFutureFoodSynthesizer).Count == 0)
					{
						greyedOutTooltipCallback = () => LocalizeString("CleanUpGrayedOutTooltip");
						return false;
					}
					if (!target.IsServiceableBySim(a))
					{
						return false;
					}
					return true;
				}

				public string GetTraitShortcutName(Sim actor, IGameObject target, InteractionObjectPair iop)
				{
					return LocalizeString("TraitInteractionName");
				}
			}

			[Persistable]
			internal class FindObjectHelperClass
			{
				private ServingContainer mTargetContainer;

				private int mTargetRoomId = -1;

				public int TargetRoomId
				{
					get
					{
						return mTargetRoomId;
					}
				}

				private FindObjectHelperClass()
				{
				}

				public FindObjectHelperClass(ServingContainer container)
				{
					mTargetContainer = container;
					mTargetRoomId = mTargetContainer.RoomId;
				}

				public static bool CanBeCleaned(ServingContainer container)
				{
					if (container == null || (!container.IsSpoiled && container.HasFood) || !container.Washable)
					{
						return false;
					}
					if (container.Parent is IBuffetTable)
					{
						return false;
					}
					return true;
				}

				public bool ValidityTest(IGameObject candidate, ref float score)
				{
					if (candidate.GetType() != mTargetContainer.GetType())
					{
						return false;
					}
					return CanBeCleaned(candidate as ServingContainer);
				}

				public static bool ValidityTestNoTypeCheck(IGameObject candidate, ref float score)
				{
					return CanBeCleaned(candidate as ServingContainer);
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/ServingContainer/ServingContainer_CleanUp";

			[Tunable]
			[TunableComment("How long the wash dishes in room stage appears to be. Will not actually affect the length of the interaction.")]
			private static int kWashDishesInRoomStageLength = 10;

			[TunableComment("How long the wash dishes on lot stage appears to be. Will not actually affect the length of the interaction.")]
			[Tunable]
			private static int kWashDishesOnLotStageLength = 15;

			[Tunable]
			[TunableComment("The maximum number of dishes a sim can carry in a stack.")]
			private static int kMaxDishStackSize = 8;

			private FindObjectHelperClass mHelperClass;

			private SimpleStage mCleanDishesInRoomStage;

			private SimpleStage mCleanDishesOnLotStage;

			private List<ServingContainer> mIgnoreList;

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/CookingObjects/ServingContainer/ServingContainer_CleanUp:" + name, parameters);
			}

			public override void ConfigureInteraction()
			{
				mIgnoreList = new List<ServingContainer>();
				mHelperClass = new FindObjectHelperClass(Target);
				mCleanDishesInRoomStage = new SimpleStage(LocalizeString("WashDishesInRoom"), kWashDishesInRoomStageLength, CleanDishesInRoomTest, false, true, false);
				mCleanDishesOnLotStage = new SimpleStage(LocalizeString("WashDishesOnLot"), kWashDishesOnLotStageLength, CleanDishesOnLotTest, false, true, false);
				if (!mCleanDishesInRoomStage.IsComplete(this) || !mCleanDishesOnLotStage.IsComplete(this))
				{
					Stages = new List<Stage>(new Stage[2] { mCleanDishesInRoomStage, mCleanDishesOnLotStage });
					ActiveStage = (((Definition)InteractionDefinition).CleanAllDishesOnLot ? mCleanDishesOnLotStage : mCleanDishesInRoomStage);
				}
			}

			public float CleanDishesInRoomTest(InteractionInstance instance)
			{
				ServingContainer closestObject = GlobalFunctions.GetClosestObject(instance.InstanceActor, true, false, mHelperClass.TargetRoomId, mIgnoreList, mHelperClass.ValidityTest);
				if (closestObject == null)
				{
					return 1f;
				}
				return 0f;
			}

			public float CleanDishesOnLotTest(InteractionInstance instance)
			{
				ServingContainer closestObject = GlobalFunctions.GetClosestObject(instance.InstanceActor, true, true, mIgnoreList, mHelperClass.ValidityTest);
				if (closestObject == null)
				{
					return 1f;
				}
				return 0f;
			}

			protected override void CleanupAfterExitReason()
			{
				if (Actor.IsHoldingAnything())
				{
					Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
				}
				StandardExit(false);
				base.CleanupAfterExitReason();
			}

			protected override bool RunFromInventory()
			{
				return DoCleanUp(true);
			}

			protected override bool Run()
			{
				return DoCleanUp(false);
			}

			private bool DoCleanUp(bool bFromInventory)
			{
				StandardEntry(false);
				bool flag = true;
				if (!bFromInventory && Target.Parent != Actor)
				{
					flag = CarrySystem.PickUp(Actor, Target);
				}
				else if (bFromInventory)
				{
					flag = CarrySystem.PickUpFromSimInventory(Actor, Target);
				}
				if (!flag)
				{
					CleanupAfterExitReason();
					return false;
				}
				bool flag2 = false;
				bool flag3 = true;
				int num = Target.StackList.Count;
				ServingContainer servingContainer = null;
				if (num < kMaxDishStackSize)
				{
					do
					{
						if (ActiveStage == mCleanDishesInRoomStage)
						{
							flag3 = true;
							servingContainer = GlobalFunctions.GetClosestObject(Actor, true, false, mHelperClass.TargetRoomId, mIgnoreList, mHelperClass.ValidityTest);
						}
						else
						{
							flag3 = false;
							servingContainer = GlobalFunctions.GetClosestObject(Actor, true, true, mIgnoreList, mHelperClass.ValidityTest);
						}
						if (servingContainer != null)
						{
							List<IStackingCarryable> stackList = servingContainer.StackList;
							servingContainer = stackList[0] as ServingContainer;
							int count = stackList.Count;
							if (count + num <= kMaxDishStackSize && CarrySystem.PickUpAnother(Actor, servingContainer))
							{
								num += count;
							}
							else
							{
								Actor.RemoveExitReason(ExitReason.RouteFailed);
								Actor.RemoveExitReason(ExitReason.ObjectInUse);
								foreach (IStackingCarryable item in stackList)
								{
									mIgnoreList.Add(item as ServingContainer);
								}
							}
						}
						UpdateLoop();
						if (num == kMaxDishStackSize)
						{
							flag2 = true;
						}
					}
					while (num < kMaxDishStackSize && servingContainer != null && !Actor.HasExitReason(ExitReason.Default));
				}
				if (Actor.HasExitReason() && !Actor.OnlyHasExitReason(ExitReason.StageComplete))
				{
					CleanupAfterExitReason();
					return false;
				}
				bool flag4 = true;
				GameObject bestObjectToWashDishes = GetBestObjectToWashDishes();
				if (bestObjectToWashDishes is Sink)
				{
					InteractionInstance inst = Actor.InteractionQueue.PushAsContinuation(Sink.WashDishes.Singleton, bestObjectToWashDishes, true);
					if (!Actor.InteractionQueue.HasInteraction(inst))
					{
						StandardExit(false, false);
						return false;
					}
				}
				else if (bestObjectToWashDishes is Dishwasher)
				{
					InteractionInstance inst2 = Actor.InteractionQueue.PushAsContinuation(Dishwasher.UseDishwasher.Singleton, bestObjectToWashDishes, true);
					if (!Actor.InteractionQueue.HasInteraction(inst2))
					{
						StandardExit(false, false);
						return false;
					}
				}
				else if (bestObjectToWashDishes is FutureFoodSynthesizer)
				{
					InteractionInstance inst3 = Actor.InteractionQueue.PushAsContinuation(FutureFoodSynthesizer.WashDishes.Singleton, bestObjectToWashDishes, true);
					if (!Actor.InteractionQueue.HasInteraction(inst3))
					{
						StandardExit(false, false);
						return false;
					}
				}
				else
				{
					Actor.PlayRouteFailure();
					Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
					flag4 = false;
				}
				servingContainer = null;
				if (flag2 && flag4)
				{
					servingContainer = ((!flag3) ? GlobalFunctions.GetClosestObject(Actor, true, true, mIgnoreList, mHelperClass.ValidityTest) : GlobalFunctions.GetClosestObject(Actor, true, false, mHelperClass.TargetRoomId, mIgnoreList, mHelperClass.ValidityTest));
				}
				if (flag4 && servingContainer == null)
				{
					servingContainer = ((!flag3) ? GlobalFunctions.GetClosestObject(Actor, true, true, mIgnoreList, FindObjectHelperClass.ValidityTestNoTypeCheck) : GlobalFunctions.GetClosestObject(Actor, true, false, mHelperClass.TargetRoomId, mIgnoreList, FindObjectHelperClass.ValidityTestNoTypeCheck));
				}
				if (servingContainer != null)
				{
					InteractionInstance interactionInstance = new Definition(!flag3).CreateInstance(servingContainer, Actor, GetPriority(), Autonomous, CancellableByPlayer);
					if (interactionInstance != null)
					{
						Actor.InteractionQueue.Add(interactionInstance);
					}
				}
				StandardExit(false, false);
				return flag4;
			}

			public GameObject GetBestObjectToWashDishes()
			{
				int roomId = Actor.RoomId;
				Sink closestObject = GlobalFunctions.GetClosestObject<Sink>(Actor, false, false, roomId, null, CheckInUseAndRoutable);
				Dishwasher closestObject2 = GlobalFunctions.GetClosestObject<Dishwasher>(Actor, false, false, roomId, null, CheckInUseAndRoutable);
				FutureFoodSynthesizer closestObject3 = GlobalFunctions.GetClosestObject<FutureFoodSynthesizer>(Actor, false, false, roomId, null, CheckInUseAndRoutable);
				GameObject gameObject = PickBetweenSinkAndDishwasherAndSynthesizer(closestObject, closestObject2, closestObject3);
				if (gameObject != null)
				{
					return gameObject;
				}
				closestObject = GlobalFunctions.GetClosestObject<Sink>(Actor, false, true, null, CheckInUseAndRoutable);
				closestObject2 = GlobalFunctions.GetClosestObject<Dishwasher>(Actor, false, true, null, CheckInUseAndRoutable);
				closestObject3 = GlobalFunctions.GetClosestObject<FutureFoodSynthesizer>(Actor, false, true, null, CheckInUseAndRoutable);
				gameObject = PickBetweenSinkAndDishwasherAndSynthesizer(closestObject, closestObject2, closestObject3);
				if (gameObject != null)
				{
					return gameObject;
				}
				return null;
			}

			private GameObject PickBetweenSinkAndDishwasherAndSynthesizer(Sink sink, Dishwasher dishwasher, FutureFoodSynthesizer synthesizer)
			{
				if (synthesizer != null)
				{
					return synthesizer;
				}
				if (sink == null && dishwasher != null)
				{
					return dishwasher;
				}
				if (dishwasher == null && sink != null)
				{
					return sink;
				}
				if (sink != null && dishwasher != null)
				{
					float distanceToObject = Actor.GetDistanceToObject(sink);
					float distanceToObject2 = Actor.GetDistanceToObject(dishwasher);
					if (distanceToObject2 <= distanceToObject)
					{
						return dishwasher;
					}
					float num = distanceToObject2 - distanceToObject;
					if (num <= kDistanceToPickDishwasherOverSink)
					{
						return dishwasher;
					}
					return sink;
				}
				return null;
			}

			private bool CheckInUseAndRoutable(IGameObject obj, ref float score)
			{
				if (obj.Repairable != null && obj.Repairable.Broken)
				{
					return false;
				}
				Dishwasher dishwasher = obj as Dishwasher;
				if (dishwasher != null && !dishwasher.CanRouteToDishwasher(Actor))
				{
					return false;
				}
				Sink sink = obj as Sink;
				if (sink != null && !sink.CanRouteToSink(Actor))
				{
					return false;
				}
				if (obj.InUse)
				{
					score *= kCleanupScoreModifierForInUse;
				}
				return true;
			}
		}

		private sealed class RecycleFood : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, RecycleFood>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (CanCleanUpOrRecycleTest(a, target, isAutonomous) && !isAutonomous && target.HasFood && target.LotCurrent != null && target.LotCurrent.CountObjects<RecycleBin>() != 0)
					{
						return true;
					}
					return false;
				}

				protected override string GetInteractionName(Sim actor, ServingContainer target, InteractionObjectPair iop)
				{
					return Localization.LocalizeString("Gameplay/Objects/Miscellaneous/TrashPile/DisposeTrash:RecycleInteractionName");
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				return DoRecycle(false);
			}

			protected override bool RunFromInventory()
			{
				return DoRecycle(true);
			}

			private bool DoRecycle(bool bFromInventory)
			{
				StandardEntry(false);
				bool flag = true;
				if (!bFromInventory && Target.Parent != Actor)
				{
					flag = CarrySystem.PickUp(Actor, Target);
				}
				else if (bFromInventory)
				{
					flag = CarrySystem.PickUpFromSimInventory(Actor, Target);
				}
				if (!flag)
				{
					CleanupAfterExitReason();
					return false;
				}
				if (Actor.HasExitReason() && !Actor.OnlyHasExitReason(ExitReason.StageComplete))
				{
					CleanupAfterExitReason();
					return false;
				}
				bool result = true;
				RecycleBin recycleBin = RecycleBin.FindBestRecycleBin(Actor, new List<RecycleBin>());
				if (recycleBin != null)
				{
					TrashPile.PutHeldTrashInCan(this, false, 1);
				}
				else
				{
					Actor.PlayRouteFailure();
					Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
					result = false;
				}
				StandardExit(false, false);
				return result;
			}
		}

		private sealed class PicnicBasketInteractionProxy : Interaction<Sim, ServingContainer>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, PicnicBasketInteractionProxy>
			{
				protected override string GetInteractionName(Sim a, ServingContainer target, InteractionObjectPair interaction)
				{
					return "Never Displayed: PicnicBasketInteractionProxy";
				}

				protected override bool Test(Sim Actor, ServingContainer Target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return Target.Parent is PicnicBlanket;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim Actor, ServingContainer Target, List<InteractionObjectPair> results)
				{
					PicnicBlanket picnicBlanket = Target.Parent as PicnicBlanket;
					if (picnicBlanket != null)
					{
						PicnicBasket basket = picnicBlanket.Basket;
						if (basket != null)
						{
							results.AddRange(basket.GetAllInteractionsForActor(Actor));
						}
					}
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				throw new NotImplementedException("This interaction should never be run");
			}
		}

		private sealed class DEBUG_PicnicBasketInteractionProxy : Interaction<Sim, ServingContainer>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, DEBUG_PicnicBasketInteractionProxy>
			{
				protected override string GetInteractionName(Sim a, ServingContainer target, InteractionObjectPair interaction)
				{
					return "Never Displayed: DEBUG_PicnicBasketInteractionProxy";
				}

				protected override bool Test(Sim Actor, ServingContainer Target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return Target.Parent is PicnicBlanket;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim Actor, ServingContainer Target, List<InteractionObjectPair> results)
				{
					PicnicBlanket picnicBlanket = Target.Parent as PicnicBlanket;
					if (picnicBlanket != null)
					{
						PicnicBasket basket = picnicBlanket.Basket;
						if (basket != null)
						{
							results.AddRange(basket.GetAllDebugInteractionsForActor(Actor));
						}
					}
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				throw new NotImplementedException("This interaction should never be run");
			}
		}

		public class BakeSalePurchase : Interaction<Sim, ServingContainer>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, BakeSalePurchase>
			{
				private bool mAppendPath;

				public Definition()
				{
				}

				public Definition(bool append)
				{
					mAppendPath = append;
				}

				protected override string GetInteractionName(Sim a, ServingContainer target, InteractionObjectPair interaction)
				{
					int num = 0;
					BakeSaleTable bakeSaleTable = target.Parent as BakeSaleTable;
					if (bakeSaleTable != null)
					{
						Recipe.DessertType dessertType = target.CookingProcess.Recipe.GetDessertType();
						num = bakeSaleTable.GetPriceForType(dessertType);
						return target.GetLocalizedName() + " " + EAText.GetMoneyString(num);
					}
					return target.GetLocalizedName();
				}

				protected override bool Test(Sim Actor, ServingContainer Target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (isAutonomous)
					{
						return false;
					}
					BakeSaleTable bakeSaleTable = Target.Parent as BakeSaleTable;
					if (bakeSaleTable == null)
					{
						return false;
					}
					if (bakeSaleTable.GetSeller == Actor)
					{
						return false;
					}
					if (bakeSaleTable.SimIsInOwnerHousehold(Actor))
					{
						return false;
					}
					if (!bakeSaleTable.CurrentlyStocked())
					{
						return false;
					}
					if (!bakeSaleTable.HasSeller)
					{
						return false;
					}
					if (bakeSaleTable.GetPriceForType(Target.CookingProcess.Recipe.GetDessertType()) > Actor.FamilyFunds)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Sims3/Gameplay/Objects/Miscellaneous/BakeSaleTable:NotEnoughMoney"));
						return false;
					}
					return true;
				}

				public override string[] GetPath(bool isFemale)
				{
					if (mAppendPath)
					{
						string text = Localization.LocalizeString("Sims3.Gameplay.Objects.Miscellaneous".Substring(6).Replace('.', '/') + "/BakeSaleTable:Purchase");
						return new string[1] { text + Localization.Ellipsis };
					}
					return base.GetPath(isFemale);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public static readonly InteractionDefinition SingletonWithPath = new Definition(true);

			protected override bool Run()
			{
				BakeSaleTable bakeSaleTable = Target.Parent as BakeSaleTable;
				if (bakeSaleTable == null)
				{
					return false;
				}
				Sim getSeller = bakeSaleTable.GetSeller;
				if (getSeller == null)
				{
					return false;
				}
				Sim actor = Actor;
				if (!Actor.RouteToSlot(bakeSaleTable, BakeSaleTable.kBuyerRoutingSlot))
				{
					return false;
				}
				if (!Test())
				{
					return false;
				}
				BakeSaleTable.BrowseOrPurchaseFromSim browseOrPurchaseFromSim = BakeSaleTable.BrowseOrPurchaseFromSim.Singleton.CreateInstance(actor, getSeller, GetPriority(), Autonomous, CancellableByPlayer) as BakeSaleTable.BrowseOrPurchaseFromSim;
				browseOrPurchaseFromSim.IsMaster = true;
				browseOrPurchaseFromSim.Table = bakeSaleTable;
				browseOrPurchaseFromSim.BakedGood = Target;
				BakeSaleTable.BrowseOrPurchaseFromSim browseOrPurchaseFromSim2 = BakeSaleTable.BrowseOrPurchaseFromSim.Singleton.CreateInstance(getSeller, actor, GetPriority(), Autonomous, CancellableByPlayer) as BakeSaleTable.BrowseOrPurchaseFromSim;
				browseOrPurchaseFromSim2.LinkedInteractionInstance = browseOrPurchaseFromSim;
				browseOrPurchaseFromSim2.IsMaster = false;
				browseOrPurchaseFromSim2.Table = bakeSaleTable;
				if (!actor.InteractionQueue.PushAsContinuation(browseOrPurchaseFromSim2, true) || !getSeller.InteractionQueue.AddNext(browseOrPurchaseFromSim))
				{
					return false;
				}
				getSeller.AddExitReason(ExitReason.Finished);
				return true;
			}
		}

		public class StealFoodPet : Interaction<Sim, ServingContainer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainer, StealFoodPet>
			{
				protected override bool Test(Sim a, ServingContainer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target is WeddingCake)
					{
						return false;
					}
					if (!IsInValidSlot(target))
					{
						return false;
					}
					if (target.HasFood)
					{
						if (!(target.Parent is TableDining))
						{
							return target.Parent is Counter;
						}
						return true;
					}
					return false;
				}
			}

			[TunableComment("Counter steal food: amount of sim minutes pet should eat food")]
			[Tunable]
			public static float kTimeToStealFoodPet = 30f;

			public static readonly InteractionDefinition Singleton = new Definition();

			private StealFoodJig mStealFoodJig;

			private StealFoodJig mStealFoodRoutingJig;

			public StealFoodJig Jig
			{
				get
				{
					return mStealFoodJig;
				}
			}

			public static bool IsInValidSlot(ServingContainer target)
			{
				Counter counter = target.Parent as Counter;
				if (counter != null)
				{
					if (counter.Section == Section.InsideCorner || counter.Section == Section.OutsideCorner)
					{
						Slot[] containmentSlots = counter.ContainmentSlots;
						foreach (Slot slot in containmentSlots)
						{
							if (counter.GetContainedObject(slot) == target)
							{
								return slot == Cabinetry.kContainmentSlotCenterCorner;
							}
						}
					}
					else if (counter.Section == Section.WestCap || counter.Section == Section.EastCap || counter.Section == Section.Base)
					{
						Slot[] containmentSlots2 = counter.ContainmentSlots;
						foreach (Slot slot2 in containmentSlots2)
						{
							if (counter.GetContainedObject(slot2) == target)
							{
								return slot2 == Cabinetry.kContainmentSlotCenterBase;
							}
						}
					}
				}
				else
				{
					TableDining tableDining = target.Parent as TableDining;
					if (tableDining != null)
					{
						Slot[] stealFoodSlots = tableDining.StealFoodSlots;
						foreach (Slot slotName in stealFoodSlots)
						{
							if (tableDining.GetContainedObject(slotName) == target)
							{
								return true;
							}
						}
					}
				}
				return false;
			}

			public static Route CreateRoute(Sim actor, Jig jig)
			{
				if (actor == null || jig == null)
				{
					return null;
				}
				Route route = actor.CreateRoute();
				ObjectGuid objectId = jig.ObjectId;
				route.AddObjectToIgnoreForRoute(objectId);
				return route;
			}

			protected override bool Run()
			{
				Vector3 position = Target.Position;
				string text = "";
				Counter counter = Target.Parent as Counter;
				if (counter != null)
				{
					switch (counter.Section)
					{
					case Section.InsideCorner:
					case Section.OutsideCorner:
						text = " Corner";
						break;
					case Section.Base:
					case Section.WestCap:
						text = "";
						break;
					default:
						text = " East";
						break;
					}
				}
				bool flag = RandomUtil.CoinFlip();
				CardinalDirections cardinalDirections = CardinalDirections.None;
				if (Target.Parent is TableDining)
				{
					mStealFoodJig = GlobalFunctions.CreateObjectOutOfWorld("catSurfaceTableDiningFtp", ProductVersion.EP5) as StealFoodJig;
					if (mStealFoodJig == null)
					{
						return false;
					}
					mStealFoodJig.mPet = Actor;
					mStealFoodJig.mFood = Target;
					Vector3 position2 = Target.Position;
					Vector3 forwardVector = Target.ForwardVector;
					mStealFoodJig.SetPosition(position2);
					mStealFoodJig.SetForward(forwardVector);
					if (!World.TestObjectPlacement(mStealFoodJig.ObjectId, TestObjectPlacementBooleans.Routable, position2))
					{
						return false;
					}
					mStealFoodRoutingJig = GlobalFunctions.CreateObjectOutOfWorld("catSurfaceTableDiningJig", ProductVersion.EP5) as StealFoodJig;
					mStealFoodRoutingJig.mPet = Actor;
					mStealFoodRoutingJig.mFood = Target;
					Slot slot = Slot.None;
					TableDining tableDining = Target.Parent as TableDining;
					if (tableDining != null)
					{
						for (int i = 0; i < tableDining.PetJumpData.Length; i++)
						{
							Slot foodSlot = tableDining.FoodSlotPairs[i].FoodSlot;
							if (tableDining.GetContainedObject(foodSlot) == Target)
							{
								slot = tableDining.FoodSlotPairs[i].ChairSlot;
								break;
							}
						}
					}
					if (slot == Slot.None)
					{
						return false;
					}
					IGameObject containedObject = tableDining.GetContainedObject(slot);
					position2 = tableDining.GetSlotPosition(slot);
					forwardVector = tableDining.GetForwardOfSlot(slot);
					mStealFoodRoutingJig.SetPosition(position2);
					mStealFoodRoutingJig.SetForward(forwardVector);
					if (!World.TestObjectPlacement(mStealFoodRoutingJig.ObjectId, TestObjectPlacementBooleans.Routable, position2))
					{
						return false;
					}
					mStealFoodJig.AddToWorld();
					mStealFoodRoutingJig.AddToWorld();
					Route route = CreateRoute(Actor, mStealFoodRoutingJig);
					route.AddObjectToIgnoreForRoute(Target.Parent.ObjectId);
					if (containedObject != null && containedObject is ISittable)
					{
						route.AddObjectToIgnoreForRoute(containedObject.ObjectId);
					}
					route.PlanToSlot(mStealFoodRoutingJig, flag ? Slot.RoutingSlot_0 : Slot.RoutingSlot_1);
					if (!Actor.DoRoute(route))
					{
						return false;
					}
				}
				else
				{
					if (!Actor.RoutingComponent.RouteToSlot(Target.Parent, GetPetRoutingSlot(counter)))
					{
						return false;
					}
					switch (counter.Section)
					{
					case Section.InsideCorner:
					case Section.OutsideCorner:
						cardinalDirections = CardinalDirections.N;
						break;
					case Section.TopOnly:
					case Section.EastCap:
						cardinalDirections = CardinalDirections.E;
						break;
					}
				}
				if (Target.InUse || Target.Position != position || Target.GetNumServingsLeft() == 0)
				{
					return false;
				}
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("StealFood", "Enter" + text, "x");
				mCurrentStateMachine.SetParameter("IsMirrored", flag);
				mCurrentStateMachine.SetParameter("IsBowl", Target is Bowl || Target is BowlLarge);
				mCurrentStateMachine.SetParameter("cardinalDirection", cardinalDirections);
				mCurrentStateMachine.SetParameter("IsPiggy", Actor.TraitManager.HasElement(TraitNames.PiggyPet));
				mCurrentStateMachine.SetParameter("height", (Target.Parent is TableDining) ? SurfaceHeight.Table : SurfaceHeight.Counter);
				EventTracker.SendEvent(EventTypeId.kStealFoodPet, Actor, Target);
				mCurrentStateMachine.RequestState("x", "loop");
				bool flag2 = false;
				if (!(Target is ServingContainerGroup))
				{
					flag2 = Target is ServingContainerSingle && DoLoop(ExitReason.Default, StealFoodLoop, mCurrentStateMachine, kTimeToStealFoodPet / (float)Food.FoodUnitsFullServing);
				}
				else
				{
					flag2 = DoTimedLoop(kTimeToStealFoodPet);
					(Target as ServingContainerGroup).DecrementServings();
					Actor.Motives.ChangeValue(CommodityKind.Hunger, Actor.Motives.GetMax(CommodityKind.Hunger));
				}
				mCurrentStateMachine.RequestState("x", "Exit" + text);
				EndCommodityUpdates(flag2);
				StandardExit();
				return flag2;
			}

			public void StealFoodLoop(StateMachineClient smc, LoopData ld)
			{
				ServingContainerSingle servingContainerSingle = Target as ServingContainerSingle;
				if (servingContainerSingle.HasFoodLeft())
				{
					servingContainerSingle.DecrementFoodUnitsAndSatisfyHunger(Actor);
				}
				if (!servingContainerSingle.HasFoodLeft())
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}

			public override void Cleanup()
			{
				if (mStealFoodJig != null)
				{
					mStealFoodJig.Destroy();
					mStealFoodJig = null;
				}
				if (mStealFoodRoutingJig != null)
				{
					mStealFoodRoutingJig.Destroy();
					mStealFoodRoutingJig = null;
				}
				base.Cleanup();
			}

			public static Slot GetPetRoutingSlot(Counter counter)
			{
				switch (counter.Section)
				{
				case Section.Base:
				case Section.TopOnly:
				case Section.WestCap:
				case Section.EastCap:
					return Slots.Hash("RoutingSlotBase");
				case Section.InsideCorner:
				case Section.OutsideCorner:
					return Slots.Hash("RoutingSlotCorner");
				default:
					return Slots.Hash("RoutingSlotBase");
				}
			}
		}

		public class EatOffFloor : Interaction<Sim, ServingContainerSingle>
		{
			private sealed class Definition : InteractionDefinition<Sim, ServingContainerSingle, EatOffFloor>
			{
				protected override bool Test(Sim a, ServingContainerSingle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.HasFood && !target.InUse)
					{
						return target.HeightAboveFloor == 0f;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			[Tunable]
			[TunableComment("Range:  -100-100  Description:  Tunable at which hungry pet will run")]
			private static float kHungryLevelToRun = 0f;

			[Tunable]
			[TunableComment("Range: Positive Float. Description: Distance away from the food this type of pet will route to, while eating off the floor.")]
			private static float kLargeDogEatOfFloorRoutingDistance = 0f;

			[TunableComment("Range: Positive Float. Description: Distance away from the food this type of pet will route to, while eating off the floor.")]
			[Tunable]
			private static float kLittleDogEatOfFloorRoutingDistance = 0.1f;

			[Tunable]
			[TunableComment("Range: Positive Float. Description: Distance away from the food this type of pet will route to, while eating off the floor.")]
			private static float kPuppyEatOfFloorRoutingDistance = 0.2f;

			[Tunable]
			[TunableComment("Range: Positive Float. Description: Distance away from the food this type of pet will route to, while eating off the floor.")]
			private static float kCatEatOfFloorRoutingDistance = 0.1f;

			[Tunable]
			[TunableComment("Range: Positive Float. Description: Distance away from the food this type of pet will route to, while eating off the floor.")]
			private static float kKittenEatOfFloorRoutingDistance = 0.2f;

			protected override bool Run()
			{
				bool flag = false;
				bool flag2 = Actor.HasTrait(TraitNames.PiggyPet);
				if (Actor.Motives.GetValue(CommodityKind.Hunger) < kHungryLevelToRun || (flag2 && !Actor.HasTrait(TraitNames.LazyPet)))
				{
					RequestWalkStyle(Sim.WalkStyle.Run);
					flag = true;
				}
				SimDescription simDescription = Actor.SimDescription;
				float radius = 0f;
				switch (simDescription.Species)
				{
				case CASAgeGenderFlags.Dog:
					radius = (simDescription.Child ? kPuppyEatOfFloorRoutingDistance : kLargeDogEatOfFloorRoutingDistance);
					break;
				case CASAgeGenderFlags.LittleDog:
					radius = (simDescription.Child ? kPuppyEatOfFloorRoutingDistance : kLittleDogEatOfFloorRoutingDistance);
					break;
				case CASAgeGenderFlags.Cat:
				case CASAgeGenderFlags.Raccoon:
					radius = (simDescription.Child ? kKittenEatOfFloorRoutingDistance : kCatEatOfFloorRoutingDistance);
					break;
				}
				Target.AddToUseList(Actor);
				if (!Actor.RouteToObjectRadius(Target, radius))
				{
					return false;
				}
				if (flag)
				{
					UnrequestWalkStyle(Sim.WalkStyle.Run);
				}
				Actor.RouteTurnToFace(Target.Position);
				Actor.PlayReaction(ReactionTypes.Sniff, ReactionSpeed.ImmediateWithoutOverlay);
				bool paramValue = false;
				bool flag3 = false;
				CookingProcess cookingProcess = Target.CookingProcess;
				if (cookingProcess != null)
				{
					Recipe recipe = cookingProcess.Recipe;
					if (recipe != null)
					{
						paramValue = recipe.GroupServingContainer == "BowlLarge" && recipe.NameForVFX != "BreadAndJam";
						if (recipe.Key == "Ambrosia")
						{
							flag3 = true;
						}
					}
				}
				Actor.AddInteraction(ShooFromFood.Singleton);
				StandardEntry(false);
				EnterStateMachine("eatOffFloor", "Enter", "x");
				BeginCommodityUpdates();
				bool flag4 = true;
				if (flag3)
				{
					SetParameter("isAmbrosia", true);
					AddOneShotScriptEventHandler(103u, AteAmbrosiaEvent);
					AnimateSim("Exit");
				}
				else
				{
					SetParameter("isBowl", paramValue);
					AddPersistentSynchronousScriptEventHandler(101u, SpitUpEvent);
					AddPersistentSynchronousScriptEventHandler(102u, DroolEvent);
					AnimateSim("EatOffFloorLoop");
					flag4 = DoLoop(ExitReason.Default, LoopCallback, null);
					AnimateSim("Exit");
				}
				if (flag4 && flag2)
				{
					EventTracker.SendEvent(EventTypeId.kPiggyPetAteSomething, Actor);
				}
				EndCommodityUpdates(flag4);
				StandardExit();
				return flag4;
			}

			private void LoopCallback(StateMachineClient smc, LoopData ld)
			{
				Target.DecrementFoodUnits();
				if (!Target.HasFood)
				{
					if (Target.UtensilType == UtensilType.hand)
					{
						Target.CreateFoodOrSetMaterial();
					}
					Actor.AddExitReason(ExitReason.Finished);
				}
			}

			public override void Cleanup()
			{
				Actor.RemoveInteractionByType(ShooFromFood.Singleton);
				if (Target.IsActorUsingMe(Actor))
				{
					Target.RemoveFromUseList(Actor);
				}
				base.Cleanup();
			}

			protected void DroolEvent(StateMachineClient smc, IEvent evt)
			{
				if (Actor.HasTrait(TraitNames.PiggyPet))
				{
					string text = string.Empty;
					switch (Actor.SimDescription.Species)
					{
					case CASAgeGenderFlags.Dog:
						text = "ep5DogDroolJaw";
						break;
					case CASAgeGenderFlags.LittleDog:
						text = "ep5DogLittleDroolJaw";
						break;
					}
					if (!string.IsNullOrEmpty(text))
					{
						VisualEffect visualEffect = VisualEffect.Create(text);
						visualEffect.ParentTo(Actor, Sim.FXJoints.JawMid);
						visualEffect.Start();
					}
				}
			}

			protected void SpitUpEvent(StateMachineClient smc, IEvent evt)
			{
				if (Actor.HasTrait(TraitNames.PiggyPet))
				{
					VisualEffect visualEffect = VisualEffect.Create("ep5DogDroolSpitUp");
					visualEffect.ParentTo(Actor, Sim.FXJoints.Tongue);
					visualEffect.Start();
				}
			}

			protected void AteAmbrosiaEvent(StateMachineClient smc, IEvent evt)
			{
				Target.DecrementFoodUnits(true);
			}
		}

		private const uint kAmountLeftKey = 101638280u;

		private const uint kFoodPropKey = 101835314u;

		public static readonly Slot kContainmentSlot = Slot.ContainmentSlot_0;

		public static readonly Slot kStackingContainmentSlot = Slot.ContainmentSlot_1;

		public AmountLeftState AmountLeft;

		private FoodProp mFoodProp;

		protected AlarmHandle mDirtyAlarm = AlarmHandle.kInvalidHandle;

		private AlarmHandle mAutoDestroyAlarm = AlarmHandle.kInvalidHandle;

		private Herb.HerbData mAddedHerb;

		private VisualEffect mHerbFX;

		[TunableComment("Environment score hit if this serving container has spoiled food. Should be negative.")]
		[Tunable]
		public static float kEnvironmentScoreHitIfSpoiled = -5f;

		[TunableComment("Environment score hit if this serving container is empty, but not spoiled. Should be negative.")]
		[Tunable]
		private static float kEnvironmentScoreHitIfEmpty = -2f;

		[TunableComment("How much farther away a dishwasher can be than a sink that we still pick the dishwasher when picking an object to wash dishes.")]
		[Tunable]
		private static float kDistanceToPickDishwasherOverSink = 4f;

		[TunableComment("Broadcaster for dirty broadcaster")]
		[Tunable]
		private static ReactionBroadcasterParams kDirtyBroadcasterParams = new ReactionBroadcasterParams();

		[TunableComment("Broadcaster for dirty broadcaster for pets")]
		[Tunable]
		private static ReactionBroadcasterParams kDirtyPetBroadcasterParams = new ReactionBroadcasterParams();

		[TunableComment("Range: [0, 1] Modifier on the score for a sink or dishwasher when cleaning up if the object is in use")]
		[Tunable]
		public static float kCleanupScoreModifierForInUse = 0.5f;

		[Tunable]
		[TunableComment("Range:  0+  Description:  The time it takes, in Sim minutes, for serving containers to self-destruct, e.g. at bars")]
		private static float kTimeToAutoDestroy = 45f;

		public static string kPlateStinkFXName = "plateStink";

		public static string kPlatterStinkFXName = "platterStink";

		public static string kPlateFliesFXName = "plateStinkNFlies";

		public static string kPlatterFliesFXName = "platterStinkNFlies";

		public static string kPlateFliesHeavyFXName = "plateStinkNManyFlies";

		public static string kPlatterFliesHeavyFXName = "platterStinkNManyFlies";

		private VisualEffect mSteamSmokeSpecialEffectHandle;

		private ReactionBroadcaster mDirtyBroadcaster;

		private ReactionBroadcaster mDirtyPetBroadcaster;

		public static float EnvironmentScoreHitIfEmpty
		{
			get
			{
				return kEnvironmentScoreHitIfEmpty;
			}
		}

		public abstract string ActorName { get; }

		public virtual string ActorNameForMicrowave
		{
			get
			{
				return "Plate";
			}
		}

		public bool HasFood
		{
			get
			{
				return HasFoodLeft();
			}
		}

		public Quality FoodQuality
		{
			get
			{
				if (HasFoodLeft())
				{
					return CookingProcess.Quality;
				}
				return Quality.Neutral;
			}
		}

		public virtual string ActorNameForFridge
		{
			get
			{
				return "Plate";
			}
		}

		public virtual bool Washable
		{
			get
			{
				return true;
			}
		}

		public virtual bool Replicatable
		{
			get
			{
				return true;
			}
		}

		public bool IsVegetarian
		{
			get
			{
				if (CookingProcess == null || CookingProcess.Recipe == null)
				{
					return false;
				}
				if (CookingProcess.Recipe.IsVegetarian || (CookingProcess.Recipe.HasVegetarianAlternative && CookingProcess.StartedByVegetarian))
				{
					return true;
				}
				return false;
			}
		}

		public Herb.HerbData AddedHerb
		{
			get
			{
				return mAddedHerb;
			}
			set
			{
				mAddedHerb = value;
			}
		}

		public bool HasHerb
		{
			get
			{
				return mAddedHerb.Initialized;
			}
		}

		public abstract string SteamVFXName { get; }

		public abstract string SmokeVFXName { get; }

		public abstract float CarryRouteToObjectRadius { get; }

		public abstract string CarryModelName { get; }

		public List<IStackingCarryable> StackList
		{
			get
			{
				List<IStackingCarryable> list = new List<IStackingCarryable>();
				IStackingCarryable stackingCarryable = GetBottomOfStack();
				IStackingCarryable stackingCarryable2 = null;
				list.Add(stackingCarryable);
				do
				{
					stackingCarryable2 = stackingCarryable.GetContainedObject(kStackingContainmentSlot) as IStackingCarryable;
					if (stackingCarryable2 != null)
					{
						list.Add(stackingCarryable2);
						stackingCarryable = stackingCarryable2;
					}
				}
				while (stackingCarryable2 != null);
				return list;
			}
		}

		public bool IsLiveBait
		{
			get
			{
				return false;
			}
		}

		public string ModelName
		{
			get
			{
				if (mCookingProcess == null)
				{
					return "";
				}
				string modelName;
				string geometryState;
				string materialName;
				ParserFunctions.ParseModelGeoStateMaterialNames(mCookingProcess.Recipe.ModelsAndMaterials.SingleServingFull, out modelName, out geometryState, out materialName);
				return modelName;
			}
		}

		public ServingContainer()
		{
		}

		public override void OnStartup()
		{
			World.ObjectSetPropagateFade(ObjectId, true);
			AddComponent<ServingContainerItemComponent>(new object[1]
			{
				new List<Type>(new Type[3]
				{
					typeof(Sim),
					typeof(SharedFridgeInventory),
					typeof(TrashcanOutside)
				})
			});
			AddInteraction(PutAwayLeftovers.Singleton);
			AddInteraction(EnhanceFood.Singleton);
			AddInteraction(SweetenItUp.Singleton);
			AddInteraction(PicnicBasketInteractionProxy.Singleton);
			if (Washable)
			{
				AddInteraction(ServingContainer_CleanUp.Singleton);
				AddInventoryInteraction(ServingContainer_CleanUp.Singleton);
				AddInteraction(RecycleFood.Singleton);
				AddInventoryInteraction(RecycleFood.Singleton);
			}
			AddInteraction(StoreRecipe.Singleton);
			AddInteraction(BakeSalePurchase.Singleton);
			AddInteraction(CatchFlies.Singleton);
			AddInteraction(FeastParty.CallPartyToEat.Singleton);
			if (GameUtils.IsInstalled(ProductVersion.EP9))
			{
				AddInteraction(AddAnHerb.Singleton);
				AddInteraction(SpiceEnhanceFood.Singleton);
			}
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
			debugInteractions.Add(DEBUG_SetQuality.Singleton);
			debugInteractions.Add(DEBUG_PicnicBasketInteractionProxy.Singleton);
			debugInteractions.Add(Debug_SpoilNow.Singleton);
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			bool result = base.ExportContent(resKeyTable, objIdTable, writer);
			writer.WriteInt32(101638280u, (int)AmountLeft);
			if (mFoodProp != null)
			{
				writer.WriteInt32(101835314u, objIdTable.GetIndex(mFoodProp.ObjectId));
			}
			return result;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			bool flag = base.ImportContent(resKeyTable, objIdTable, reader);
			int value;
			reader.ReadInt32(101638280u, out value, 0);
			int value2;
			reader.ReadInt32(101835314u, out value2, -1);
			if (Enum.IsDefined(typeof(AmountLeftState), value))
			{
				AmountLeft = (AmountLeftState)value;
			}
			if (value2 != -1)
			{
				ObjectGuid objID = objIdTable[value2];
				mFoodProp = GameObject.GetObject(objID) as FoodProp;
			}
			if (flag && CookingProcess != null)
			{
				CreateFoodOrSetMaterial();
			}
			return flag;
		}

		public override void Dispose()
		{
			base.Dispose();
			StopVFX();
			if (mDirtyAlarm != AlarmHandle.kInvalidHandle)
			{
				RemoveAlarm(mDirtyAlarm);
				mDirtyAlarm = AlarmHandle.kInvalidHandle;
			}
			if (mFoodProp != null && !mFoodProp.HasBeenDestroyed)
			{
				mFoodProp.Destroy();
			}
		}

		public abstract void FoodCookStateChanged(FoodCookState newState);

		public override void StopVFX()
		{
			if (mSteamSmokeSpecialEffectHandle != null)
			{
				mSteamSmokeSpecialEffectHandle.Stop();
				mSteamSmokeSpecialEffectHandle.Dispose();
				mSteamSmokeSpecialEffectHandle = null;
			}
			if (mHerbFX != null)
			{
				mHerbFX.Stop();
				mHerbFX.Dispose();
				mHerbFX = null;
			}
		}

		public override void InitializeForRecipe(Recipe recipe, bool dontSpoil)
		{
			CreateFoodOrSetMaterial();
			base.InitializeForRecipe(recipe, dontSpoil);
		}

		public void CreateFinishedFoodFromRecipe(Recipe recipe, Recipe.MealQuantity quantity, Quality quality, int foodPoints, Sim preparer, bool forceVegetarian)
		{
			CookingProcess = new CookingProcess(recipe, null, null, null, Recipe.MealDestination.Inventory, quantity, Recipe.MealRepetition.MakeOne, null, null, this, preparer, forceVegetarian);
			CookingProcess.Quality = quality;
			CookingProcess.FoodPoints = foodPoints;
			CookingProcess.BuffStrength = Cooking.MealQualityToBuffStrengthMap[quality];
			CookingProcess.CookTimeLeftMinutes = 0f;
			if (preparer != null)
			{
				CookingProcess.SetFinalPreparer(preparer.SimDescription);
			}
			IngredientData ingredient = recipe.Ingredient1;
			if (ingredient != null)
			{
				string key = ingredient.Key;
				if (key == "VampireFruit")
				{
					CookingProcess.IsVampireFood = true;
				}
				else if (key == "Kelp")
				{
					CookingProcess.IsMermaidFood = true;
				}
			}
			InitializeForRecipe(recipe, false);
			StartSpecialVFX();
		}

		public bool IsEdible()
		{
			if (!InUse && CookingProcess != null && (CookingProcess.CurrentStep == CookingStep.None || CookingProcess.CurrentStep == CookingStep.Done) && HasFoodLeft())
			{
				return !IsSpoiled;
			}
			return false;
		}

		public int GetNumServingsLeft()
		{
			ServingContainerGroup servingContainerGroup = this as ServingContainerGroup;
			if (servingContainerGroup != null)
			{
				return servingContainerGroup.NumServingsLeft;
			}
			if (HasFoodLeft())
			{
				return 1;
			}
			return 0;
		}

		public void PushEatInteraction(Sim sim)
		{
			sim.InteractionQueue.PushAsContinuation(Eat.Singleton, this, false);
		}

		public void PushEatHeldFoodInteraction(Sim sim)
		{
			sim.InteractionQueue.PushAsContinuation(EatHeldFood.Singleton, this, false);
		}

		public virtual bool ObjectSpecificPutAwayLeftoverTest()
		{
			return true;
		}

		public virtual bool ObjectSpecificEnhanceFoodTest()
		{
			return true;
		}

		public void AddHerb(Herb herb)
		{
			if (herb != null)
			{
				mAddedHerb.Initialize(herb);
				AddHerbVFX();
			}
		}

		public void AddHerb(Herb.HerbData herbData)
		{
			if (herbData.Initialized)
			{
				mAddedHerb = herbData;
				AddHerbVFX();
			}
		}

		private void AddHerbVFX()
		{
			mHerbFX = VisualEffect.Create(Herb.GetFoodVFX(mAddedHerb));
			if (mHerbFX != null)
			{
				mHerbFX.ParentTo(this, Slot.FXJoint_0);
				mHerbFX.Start();
			}
		}

		public override float GetEnvironmentScore(Sim sim)
		{
			float environmentScore = base.GetEnvironmentScore(sim);
			float num = 0f;
			if (IsSpoiled)
			{
				num = kEnvironmentScoreHitIfSpoiled;
			}
			else if (CookingProcess != null && CookingProcess.IsDirty)
			{
				num = kEnvironmentScoreHitIfEmpty;
			}
			if (sim.TraitManager.HasElement(TraitNames.Neat))
			{
				num *= EnvironmentScore.NeatTraitDirtyPenaltyScalar;
			}
			else if (sim.TraitManager.HasElement(TraitNames.Slob) || sim.TraitManager.HasElement(TraitNames.StinkySim))
			{
				num = 0f;
			}
			return environmentScore + num;
		}

		public override void AddToUseList(Sim actor)
		{
			GameObject gameObject = this;
			GameObject gameObject2 = null;
			do
			{
				gameObject.ActorsUsingMe.Add(actor);
				gameObject2 = gameObject.GetContainedObject(kStackingContainmentSlot) as GameObject;
				if (gameObject2 is ServingContainer)
				{
					gameObject = gameObject2;
				}
			}
			while (gameObject2 is ServingContainer);
		}

		public override void RemoveFromUseList(Sim actor)
		{
			GameObject gameObject = this;
			GameObject gameObject2 = null;
			do
			{
				gameObject.ActorsUsingMe.Remove(actor);
				gameObject2 = gameObject.GetContainedObject(kStackingContainmentSlot) as GameObject;
				if (gameObject2 is ServingContainer)
				{
					gameObject = gameObject2;
				}
			}
			while (gameObject2 is ServingContainer);
		}

		public override bool HandToolAllowUserPickup()
		{
			if (Parent is FutureFoodSynthesizer)
			{
				return false;
			}
			return !(Parent is IBuffetTable);
		}

		public override ThumbnailKey GetThumbnailKey()
		{
			if (CookingProcess != null && CookingProcess.Recipe != null && CookingProcess.IsDoneCooking)
			{
				return CookingProcess.Recipe.GetThumbnailKey(ThumbnailSize.Medium, CookingProcess.FoodState == FoodCookState.Burnt);
			}
			return base.GetThumbnailKey();
		}

		public override bool StacksWith(IGameObject other)
		{
			ServingContainer servingContainer = other as ServingContainer;
			if (servingContainer != null && ActorName == servingContainer.ActorName)
			{
				if (CookingProcess == null)
				{
					return servingContainer.CookingProcess == null;
				}
				if (servingContainer.CookingProcess != null)
				{
					return CookingProcess.Recipe == servingContainer.CookingProcess.Recipe;
				}
			}
			return false;
		}

		protected void AddDirtyCallback()
		{
			CookingProcess.IsDirty = true;
		}

		public bool IsWastedFood()
		{
			if (CookingProcess != null && !CookingProcess.IsSpoiled && CookingProcess.FoodPoints > 0 && HasFoodLeft())
			{
				return true;
			}
			return false;
		}

		protected abstract string GetCurrentlyNeededState();

		public void CreateFoodOrSetMaterial()
		{
			CreateFoodOrSetMaterial(true);
		}

		public virtual void CreateFoodOrSetMaterial(bool show)
		{
			string currentlyNeededState = GetCurrentlyNeededState();
			if (mFoodProp == null)
			{
				Recipe recipe = CookingProcess.Recipe;
				mFoodProp = FoodProp.Create(currentlyNeededState, (recipe == null) ? ProductVersion.BaseGame : recipe.ModelCodeVersion);
				mFoodProp.ParentToSlot(this, kContainmentSlot);
			}
			else
			{
				mFoodProp.InitToModelAndMaterial(currentlyNeededState);
			}
			if (!show)
			{
				mFoodProp.SetHiddenFlags(HiddenFlags.Everything);
			}
		}

		public FoodProp GetContainedFood()
		{
			return mFoodProp;
		}

		public void DestroyContainedFood()
		{
			if (mFoodProp != null)
			{
				mFoodProp.Destroy();
				mFoodProp = null;
			}
		}

		public void PushFollowUpInteractionFinishedPreparation(Sim simToPushOnto, bool justFinishedMealPreparation)
		{
			PushFollowUpInteractionFinishedPreparation(simToPushOnto, justFinishedMealPreparation, null);
		}

		public void PushFollowUpInteractionFinishedPreparation(Sim simToPushOnto, bool justFinishedMealPreparation, ICookingAppliance applianceUsed)
		{
			if (justFinishedMealPreparation)
			{
				if (this is ServingContainerGroup)
				{
					foreach (Sim sim in simToPushOnto.LotCurrent.GetSims())
					{
						if (sim != simToPushOnto)
						{
							ActiveTopic.AddToSim(sim, "Thank For Cooking", simToPushOnto.SimDescription);
						}
					}
				}
				CookingProcess.CompletedMakingARecipe(simToPushOnto, applianceUsed);
				AddSpoilageAlarm();
				EventTracker.SendEvent(new CookedMealEvent(simToPushOnto, this, mCookingProcess.Quality, mCookingProcess.Recipe));
				if (CookingProcess.Destination == Recipe.MealDestination.Inventory && CarrySystem.PutInSimInventory(simToPushOnto))
				{
					if (CookingProcess.Repetition == Recipe.MealRepetition.MakeMany)
					{
						Fridge.ForcePushFridgeHave(simToPushOnto, simToPushOnto, CookingProcess.Recipe, CookingProcess.MenuText, CookingProcess.MenuPath, CookingProcess.ObjectClickedOn, CookingProcess.Destination, CookingProcess.Quantity, CookingProcess.Repetition, false);
					}
					return;
				}
			}
			PushFollowUpEatOrPutDownAfterFinishedPreparation(simToPushOnto);
		}

		public void StartSmokeSteamVFX()
		{
			if (CookingProcess == null)
			{
				return;
			}
			if (CookingProcess.FoodState != FoodCookState.Burnt)
			{
				if (!string.IsNullOrEmpty(CookingProcess.Recipe.VFXNameFull))
				{
					mSteamSmokeSpecialEffectHandle = VisualEffect.Create(CookingProcess.Recipe.VFXNameFull);
				}
				else
				{
					mSteamSmokeSpecialEffectHandle = VisualEffect.Create(SteamVFXName);
				}
			}
			else
			{
				mSteamSmokeSpecialEffectHandle = VisualEffect.Create(SmokeVFXName);
			}
			if (mSteamSmokeSpecialEffectHandle != null)
			{
				mSteamSmokeSpecialEffectHandle.ParentTo(this, Slot.FXJoint_0);
				mSteamSmokeSpecialEffectHandle.Start();
			}
		}

		public void StartSpecialVFX()
		{
			if (CookingProcess == null || CookingProcess.Recipe == null)
			{
				return;
			}
			string text = ((AmountLeft == AmountLeftState.Full) ? CookingProcess.Recipe.VFXNameFull : CookingProcess.Recipe.VFXNameHalf);
			if (!string.IsNullOrEmpty(text))
			{
				if (mSteamSmokeSpecialEffectHandle != null)
				{
					mSteamSmokeSpecialEffectHandle.Stop();
				}
				mSteamSmokeSpecialEffectHandle = VisualEffect.Create(text);
				mSteamSmokeSpecialEffectHandle.ParentTo(this, Slot.FXJoint_0);
				mSteamSmokeSpecialEffectHandle.Start();
			}
		}

		public void CreateDirtyReactionBroadcaster()
		{
			if (mDirtyBroadcaster == null)
			{
				mDirtyBroadcaster = new ReactionBroadcaster(this, kDirtyBroadcasterParams, AddDirtyTopic);
			}
			if (mDirtyPetBroadcaster == null)
			{
				mDirtyPetBroadcaster = new ReactionBroadcaster(this, kDirtyPetBroadcasterParams, PetReactions.ReactNegativePet.Singleton);
			}
		}

		private void AddDirtyTopic(Sim sim, ReactionBroadcaster broadcaster)
		{
			IGameObject broadcastingObject = broadcaster.BroadcastingObject;
			string type = "Complain About Dirty Dishes";
			ActiveTopic.AddToSim(sim, type, null);
		}

		public void RemoveDirtyReactionBroadcaster()
		{
			if (mDirtyBroadcaster != null)
			{
				mDirtyBroadcaster.Dispose();
				mDirtyBroadcaster = null;
			}
			if (mDirtyPetBroadcaster != null)
			{
				mDirtyPetBroadcaster.Dispose();
				mDirtyPetBroadcaster = null;
			}
		}

		public abstract void PushFollowUpEatOrPutDownAfterFinishedPreparation(Sim simToPushOnto);

		public virtual bool ShouldUseFoodTooltip()
		{
			return CookingProcess != null;
		}

		public virtual bool CanAddToInventory(Inventory inventory)
		{
			if (inventory.Owner is SharedFridgeInventory)
			{
				return PutAwayLeftovers.CanContainerBePutAway(this);
			}
			return true;
		}

		public bool StackWith(IStackingCarryable otherObj)
		{
			if (otherObj == null)
			{
				return false;
			}
			GameObject objectWithSlot = GetTopOfStack() as GameObject;
			ServingContainer servingContainer = GetTopOfStack() as ServingContainer;
			if (servingContainer != null)
			{
				FoodProp containedFood = servingContainer.GetContainedFood();
				if (containedFood != null)
				{
					containedFood.Destroy();
				}
			}
			return otherObj.ParentToSlot(objectWithSlot, kStackingContainmentSlot);
		}

		public IStackingCarryable GetBottomOfStack()
		{
			IStackingCarryable stackingCarryable = this;
			IStackingCarryable stackingCarryable2 = null;
			do
			{
				stackingCarryable2 = stackingCarryable.Parent as IStackingCarryable;
				if (stackingCarryable2 != null)
				{
					stackingCarryable = stackingCarryable2;
				}
			}
			while (stackingCarryable2 != null);
			return stackingCarryable;
		}

		public IStackingCarryable GetTopOfStack()
		{
			IStackingCarryable stackingCarryable = this;
			IStackingCarryable stackingCarryable2 = null;
			do
			{
				stackingCarryable2 = stackingCarryable.GetContainedObject(kStackingContainmentSlot) as IStackingCarryable;
				if (stackingCarryable2 != null)
				{
					stackingCarryable = stackingCarryable2;
				}
			}
			while (stackingCarryable2 != null);
			return stackingCarryable;
		}

		public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
		{
			if (ShouldUseFoodTooltip())
			{
				ThumbnailKey thumbnailKey = GetThumbnailKey();
				if (CookingProcess != null && CookingProcess.Recipe != null)
				{
					thumbnailKey = CookingProcess.Recipe.GetThumbnailKey(ThumbnailSize.Medium, CookingProcess.FoodState == FoodCookState.Burnt);
				}
				return new PreparedMealInfoTooltip(thumbnailKey, CookingProcess.RecipeNameFinal, CookingProcess.Quality, (CookingProcess.Preparer != null) ? CookingProcess.Preparer.FullName : null, CookingProcess.IsSpoiled);
			}
			return base.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
		}

		protected bool HasAutoDestroyAlarm()
		{
			return mAutoDestroyAlarm != AlarmHandle.kInvalidHandle;
		}

		public void StartAutoDestroyAlarm()
		{
			mAutoDestroyAlarm = AddAlarm(kTimeToAutoDestroy, TimeUnit.Minutes, OnAutoDestroy, "Serving Container - Auto Destroy", AlarmType.AlwaysPersisted);
		}

		private void OnAutoDestroy()
		{
			if (!InUse && (RoutingReferenceList == null || RoutingReferenceList.Count == 0))
			{
				FadeOut(false, true);
				mAutoDestroyAlarm = AlarmHandle.kInvalidHandle;
			}
			else
			{
				mAutoDestroyAlarm = AddAlarm(5f, TimeUnit.Minutes, OnAutoDestroy, "Serving Container - Auto Destroy", AlarmType.AlwaysPersisted);
			}
		}

		public static bool CanCleanUpOrRecycleTest(Sim a, ServingContainer target, bool isAutonomous)
		{
			if (target.Parent is PicnicBlanket || target.Parent is IBuffetTable || target.Parent is BakeSaleTable)
			{
				return false;
			}
			if (target.InUse && target.Parent != a && !target.ActorsUsingMe.Contains(a))
			{
				return false;
			}
			if (isAutonomous && ((!target.IsSpoiled && target.HasFood) || a.HasTrait(TraitNames.Slob)))
			{
				return false;
			}
			if (Bartending.IsBarVenue(target.LotCurrent))
			{
				return false;
			}
			IGameObject objectToPickUp = target;
			if (target != null)
			{
				objectToPickUp = ((IStackingCarryable)target).GetBottomOfStack();
			}
			if (target.Parent != a)
			{
				return CarrySystem.CouldPickUp(objectToPickUp);
			}
			return true;
		}

		public override string GetLocalizedName()
		{
			if (mCookingProcess == null)
			{
				return CatalogName;
			}
			return mCookingProcess.RecipeNameFinal;
		}

		public Quality GetQuality()
		{
			if (mCookingProcess == null)
			{
				return Quality.Neutral;
			}
			return mCookingProcess.Quality;
		}

		public bool OnSuctioned(Sim actor, bool isOutOfControl)
		{
			if (!isOutOfControl && HasFood && !IsSpoiled)
			{
				return false;
			}
			return true;
		}

		public void SendEventIfNeeded(Sim sim)
		{
			if (!HasFood || IsSpoiled)
			{
				EventTracker.SendEvent(EventTypeId.kSawEmptyOrDirtyDishes, sim, this);
			}
		}
	}
}
