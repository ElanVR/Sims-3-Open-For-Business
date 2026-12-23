using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public class Eat : Interaction<Sim, IEdible>, IPushAsContinuationCanFail
	{
		public class Definition : InteractionDefinition<Sim, IEdible, Eat>
		{
			protected override string GetInteractionName(Sim a, IEdible target, InteractionObjectPair interaction)
			{
				if (target != null)
				{
					if (target.IsDrinkable)
					{
						return LocalizeString("Drink", target.FoodName);
					}
					return LocalizeString("Eat", target.FoodName);
				}
				return string.Empty;
			}

			protected override bool Test(Sim a, IEdible target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.InUse || target.IsEmpty)
				{
					return false;
				}
				if (isAutonomous)
				{
					if (a.SimDescription.IsRobot)
					{
						return false;
					}
					if (a.SimDescription.IsVampire)
					{
						if (!target.IsVampireFood)
						{
							return false;
						}
					}
					else if (target is SnackVampireJuice)
					{
						return false;
					}
				}
				if (target.Recipe != null && target.Recipe.AdultOnly && a.SimDescription.TeenOrBelow)
				{
					return false;
				}
				if (target.Parent is BakeSaleTable)
				{
					return false;
				}
				if (a.SimDescription.IsGhost && target.Recipe != null && target.Recipe.Key == "Ambrosia")
				{
					Urnstone urnstone = Urnstone.FindGhostsGrave(a);
					if (urnstone != null)
					{
						Household originalHousehold = urnstone.OriginalHousehold;
						if (originalHousehold != null && originalHousehold != Household.NpcHousehold && !originalHousehold.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human))
						{
							return false;
						}
					}
				}
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/IEdible/Eat";

		public static readonly InteractionDefinition Singleton = new Definition();

		public bool DestroyTargetOnRouteFail;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/CookingObjects/IEdible/Eat:" + name, parameters);
		}

		public override void Cleanup()
		{
			if (DestroyTargetOnRouteFail && !StandardEntryCalled && Target != null && !(Target.Parent is Sim))
			{
				DestroyObject(Target);
			}
			base.Cleanup();
		}

		protected override void CleanupAfterExitReason()
		{
			if (Actor.IsHoldingAnything())
			{
				IEdible edible = Actor.GetObjectInRightHand() as IEdible;
				if (Actor.CarryStateMachine == null)
				{
					CarrySystem.EnterWhileHolding(Actor, edible);
				}
				if (!edible.CanBeCleanedUp)
				{
					CarrySystem.ExitCarry(Actor);
					edible.Destroy();
				}
				else
				{
					Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
				}
			}
			base.CleanupAfterExitReason();
		}

		protected override bool RunFromInventory()
		{
			return RunBodyForEat(true);
		}

		protected override bool Run()
		{
			return RunBodyForEat(false);
		}

		private bool RunBodyForEat(bool bInInventory)
		{
			bool flag = true;
			if (Target is FutureBar.FutureBarGlass)
			{
				if (Target.Parent is FutureBar)
				{
					FutureBar futureBar = Target.Parent as FutureBar;
					if (!futureBar.RouteAndCheckInUse(Actor))
					{
						return false;
					}
					IGameObject containedObject = futureBar.GetContainedObject(Slot.ContainmentSlot_0);
					if (containedObject == null)
					{
						return false;
					}
					if (!CarrySystem.PickUpWithoutRouting(Actor, containedObject as ICarryable, true))
					{
						return false;
					}
					flag = false;
				}
			}
			else if (Target.Parent is IEatingSurface)
			{
				IEatingSurface eatingSurface = Target.Parent as IEatingSurface;
				if (eatingSurface != null && eatingSurface.IsFoodInFoodSlot(Target))
				{
					if (eatingSurface.IsSimInFrontOfFood(Actor, Target) && Target.CanPutDownToEat)
					{
						flag = false;
					}
					else
					{
						SitData chairInFrontOfFood = eatingSurface.GetChairInFrontOfFood(Target);
						if (chairInFrontOfFood == null || chairInFrontOfFood.InUse || !Target.CanPutDownToEat)
						{
							flag = true;
						}
						else
						{
							flag = false;
							SlotPair result;
							EatingSurfaceImpl.GetSlotPairFoodIsIn(eatingSurface, Target, out result);
							InteractionInstance sitHereForEatingTransition = eatingSurface.GetSitHereForEatingTransition(Actor, chairInFrontOfFood.Sittable, result, GetPriority(), Autonomous, CancellableByPlayer);
							if (!sitHereForEatingTransition.RunInteraction())
							{
								return false;
							}
						}
					}
				}
			}
			if (flag)
			{
				bool flag2 = false;
				if (!((!bInInventory) ? CarrySystem.PickUp(Actor, Target) : CarrySystem.PickUpFromSimInventory(Actor, Target)))
				{
					return false;
				}
			}
			bool flag3 = Target.Parent != Actor;
			StandardEntry(flag3);
			if (CheckForCancelAndCleanup())
			{
				StandardExit(flag3, flag3);
				return false;
			}
			InteractionInstance instance = EatHeldFood.Singleton.CreateInstance(Target, Actor, Actor.InheritedPriority(), Autonomous, CancellableByPlayer);
			bool result2 = Actor.InteractionQueue.PushAsContinuation(instance, false);
			StandardExit(flag3, flag3);
			return result2;
		}
	}
}
