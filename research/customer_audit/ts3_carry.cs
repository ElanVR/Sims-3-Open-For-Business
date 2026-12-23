using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ActorSystems
{
	public class CarrySystem
	{
		public delegate void PostStateMachineAquiredCallback(StateMachineClient smc);

		[Persistable]
		private class PutDownCallback
		{
			private Sim mSim;

			private IGameObject mObjectToPutDown;

			private IGameObject mTempObject;

			private SacsEventHandler mPutDownEvent;

			private PutDownCallback()
			{
			}

			public PutDownCallback(Sim s, IGameObject objectToPutDown, IGameObject tempObject, SacsEventHandler putDownEvent)
			{
				mSim = s;
				mObjectToPutDown = objectToPutDown;
				mTempObject = tempObject;
				mPutDownEvent = putDownEvent;
			}

			public void EventCallback(StateMachineClient smc, IEvent iEvent)
			{
				if (mPutDownEvent != null)
				{
					mPutDownEvent(smc, iEvent);
				}
				mObjectToPutDown.UnParent();
				mObjectToPutDown.SetPosition(mTempObject.Position);
				mObjectToPutDown.SetForward(mTempObject.ForwardVector);
				mObjectToPutDown.ResetBindPoseWithRotation();
				mObjectToPutDown.SetOpacityTransition(0f, kFadeTime, 1f);
				CarryUtils.VerifyAnimationUnParent(mObjectToPutDown, mSim, mTempObject);
			}
		}

		internal class ValidSurfaceHelper
		{
			private Sim mSim;

			public ValidSurfaceHelper(Sim sim)
			{
				mSim = sim;
			}

			public bool IsValidSurface(ISurface surface)
			{
				return surface.Level == mSim.Level;
			}
		}

		public class PutDownHeldObject : Interaction<Sim, IGameObject>
		{
			private sealed class Definition : InteractionDefinition<Sim, IGameObject, PutDownHeldObject>, IAllowedOnClosedVenues
			{
				protected override string GetInteractionName(Sim actor, IGameObject target, InteractionObjectPair iop)
				{
					return Localization.LocalizeString(actor.IsFemale, "Gameplay/ActorSystems/ICarryable/Food_PutCounterTableFloor:InteractionName");
				}

				protected override bool Test(Sim a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.CarryStateMachine == null)
					{
						return false;
					}
					if (a.GetObjectInRightHand() != target)
					{
						return false;
					}
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (Actor.IsRouting)
				{
					PutInSimInventory(Actor);
				}
				else
				{
					PutDown(Actor, SurfaceType.Normal);
				}
				return !Test();
			}
		}

		public const string kStateName = "CarryGeneric";

		public const string kSystemName = "CarrySystem";

		public const float kSurfaceRouteRadius = 1f;

		public const float kFloorRouteRadius = 0.7f;

		public const float kMinRadiusForNonCarrySwipe = 0.5f;

		public const float kMaxRadiusForNonCarrySwipe = 2f;

		public const uint kPutDownDefaultScriptEventId = 100u;

		[TunableComment("Look-at threshold to apply while Sim is actively picking up an object.")]
		[Tunable]
		public static int kLookAtThresholdPickUp = 140;

		[Tunable]
		[TunableComment("Look-at threshold to apply while Sim is actively putting down an object.")]
		public static int kLookAtThresholdPutDown = 140;

		[Tunable]
		[TunableComment("Look-at threshold to apply while Sim is actively using inventory animations.")]
		public static int kLookAtThresholdInventory = -1;

		[TunableComment("Fade in/out time (in real-time seconds) when putting down an object.")]
		[Tunable]
		public static float kFadeTime = 0.3f;

		[Tunable]
		[TunableComment("The maximum distance a sim will travel to a surface to put down a held object.")]
		public static float kMaxSurfaceDist = 20f;

		public static readonly string GenericCarryModelName = "carryObject";

		public static bool CouldPickUp(ICarryable objectToPickUp)
		{
			if (objectToPickUp == null)
			{
				return false;
			}
			if (objectToPickUp.Parent != null)
			{
				return objectToPickUp.Parent is ISurface;
			}
			return true;
		}

		public static bool CouldPickUp(ICustomCarryable objectToPickUp)
		{
			if (objectToPickUp == null)
			{
				return false;
			}
			if (objectToPickUp.Parent != null)
			{
				return objectToPickUp.Parent is ISurface;
			}
			return true;
		}

		public static bool CouldPickUp(IGameObject objectToPickUp)
		{
			if (objectToPickUp == null)
			{
				return false;
			}
			if (!CouldPickUp(objectToPickUp as ICarryable))
			{
				return CouldPickUp(objectToPickUp as ICustomCarryable);
			}
			return true;
		}

		public static bool PickUp(Sim Actor, IGameObject Target, bool useGenericCarry, string CustomCarryGraphName, string CustomCarryGraphObjectName, float routeToObjectRadius, SacsEventHandler pickUpEvent, uint eventID)
		{
			return PickUp(Actor, Target, useGenericCarry, CustomCarryGraphName, CustomCarryGraphObjectName, routeToObjectRadius, pickUpEvent, eventID, false, false);
		}

		private static bool PickUp(Sim Actor, IGameObject Target, bool useGenericCarry, string CustomCarryGraphName, string CustomCarryGraphObjectName, float routeToObjectRadius, SacsEventHandler pickUpEvent, uint eventID, bool doNotRoute, bool ignoreInUse)
		{
			GameObject gameObject = (GameObject)Target;
			if (Target is IStackingCarryable)
			{
				gameObject = (GameObject)(Target as IStackingCarryable).GetBottomOfStack();
			}
			bool flag = false;
			int savedThreshold = SetLookAtThreshold(Actor, kLookAtThresholdPickUp);
			ISurface surface = null;
			bool flag2 = false;
			if (gameObject.Parent is INestedContainment)
			{
				if (gameObject.Parent != null)
				{
					surface = gameObject.Parent.Parent as ISurface;
					if (surface == null)
					{
						Actor.AddExitReason(ExitReason.FailedToStart);
						return false;
					}
					flag = doNotRoute || SurfaceUtil.RouteToObjectOnSurface(surface, Actor, gameObject.Parent);
					flag2 = true;
				}
			}
			else if (gameObject.Parent == null)
			{
				flag = doNotRoute || Actor.RouteToObjectRadius(gameObject, routeToObjectRadius);
			}
			else
			{
				surface = gameObject.Parent as ISurface;
				if (surface == null)
				{
					Actor.AddExitReason(ExitReason.FailedToStart);
					return false;
				}
				flag = doNotRoute || SurfaceUtil.RouteToObjectOnSurface(surface, Actor, gameObject);
			}
			if (!flag)
			{
				return false;
			}
			if (!ignoreInUse && gameObject.InUse)
			{
				Actor.AddExitReason(ExitReason.ObjectInUse);
				return false;
			}
			bool flag3 = false;
			if (surface != null && !surface.IsActorUsingMe(Actor))
			{
				flag3 = true;
				surface.AddToUseList(Actor);
			}
			gameObject.AddToUseList(Actor);
			if (useGenericCarry)
			{
				CarryUtils.Acquire(Actor, gameObject as ICarryable);
			}
			else
			{
				CarryUtils.Acquire(Actor, CustomCarryGraphName);
			}
			SurfaceSlot surfaceSlot = null;
			if (surface != null)
			{
				surfaceSlot = ((!flag2) ? surface.Surface.GetSurfaceSlotFromContainedObject(gameObject, Actor) : surface.Surface.GetSurfaceSlotFromContainedObject(gameObject.Parent, Actor));
				Actor.CarryStateMachine.SetParameter("Height", (surfaceSlot != null) ? surfaceSlot.Height : SurfaceHeight.Table);
			}
			else if (gameObject.IsOnWall)
			{
				Actor.CarryStateMachine.SetParameter("Height", SurfaceHeight.Wall);
			}
			else
			{
				Actor.CarryStateMachine.SetParameter("Height", SurfaceHeight.Floor);
			}
			SetSeatedParameters(Actor);
			if (useGenericCarry)
			{
				Enter(Actor, gameObject as ICarryable);
			}
			else
			{
				Enter(Actor, gameObject, CustomCarryGraphObjectName);
			}
			if (pickUpEvent != null)
			{
				Actor.CarryStateMachine.AddSynchronousSacsEventHandler(6u, eventID, pickUpEvent, eventID != 0);
			}
			Actor.CarryStateMachine.SetActor("surface", surface);
			Sims3.SimIFace.Objects.EnableDropShadow(gameObject.ObjectId, false);
			CarryUtils.Request(Actor, "PickUp");
			RestoreLookAtThreshold(Actor, savedThreshold);
			CarryUtils.Request(Actor, "Carry");
			VerifyAnimationParent(gameObject, Actor);
			if (surface != null)
			{
				if (flag3)
				{
					surface.RemoveFromUseList(Actor);
				}
				surface.Surface.TriggerSlotUsed(surfaceSlot, gameObject, SurfaceAddOn.Action.ItemRemoved);
			}
			Actor.CarryStateMachine.RemoveActor("surface");
			return true;
		}

		public static bool PickUpWithoutRouting(Sim a, ICarryable target)
		{
			return PickUpWithoutRouting(a, target, false);
		}

		public static bool PickUpWithoutRouting(Sim a, ICarryable target, bool ignoreInUse)
		{
			return PickUp(a, target, true, null, null, target.CarryRouteToObjectRadius, null, 0u, true, ignoreInUse);
		}

		public static bool PickUpWithoutRouting(Sim a, ICustomCarryable target, SacsEventHandler pickUpEvent, uint eventNumber)
		{
			return PickUp(a, target, false, target.CustomCarryGraphName, target.CustomCarryGraphObjectName, target.CarryRouteToObjectRadius, pickUpEvent, eventNumber, true, false);
		}

		public static bool PickUp(Sim a, ICarryable target)
		{
			return PickUp(a, target, true, null, null, target.CarryRouteToObjectRadius, null, 0u);
		}

		public static bool PickUp(Sim a, ICarryable target, SacsEventHandler pickUpEvent, uint eventNumber)
		{
			return PickUp(a, target, true, null, null, target.CarryRouteToObjectRadius, pickUpEvent, 101u);
		}

		public static bool PickUp(Sim a, ICustomCarryable target)
		{
			return PickUp(a, target, false, target.CustomCarryGraphName, target.CustomCarryGraphObjectName, target.CarryRouteToObjectRadius, null, 0u);
		}

		public static bool PickUp(Sim a, ICustomCarryable target, SacsEventHandler pickUpEvent, uint eventNumber)
		{
			return PickUp(a, target, false, target.CustomCarryGraphName, target.CustomCarryGraphObjectName, target.CarryRouteToObjectRadius, pickUpEvent, eventNumber);
		}

		public static bool PickUp(Sim a, IGameObject target, string customCarryGraphName, string customCarryGraphObjectName, float routeRadius)
		{
			return PickUp(a, target, false, customCarryGraphName, customCarryGraphObjectName, routeRadius, null, 0u);
		}

		private static bool PickUpAnother(Sim Actor, IStackingCarryable Target, float routeToObjectRadius, SacsEventHandler pickUpEvent, uint eventID)
		{
			IStackingCarryable stackingCarryable = Actor.GetContainedObject(Sim.ContainmentSlots.RightHand) as IStackingCarryable;
			if (stackingCarryable == null)
			{
				return false;
			}
			IStackingCarryable topOfStack = stackingCarryable.GetTopOfStack();
			if (topOfStack == null)
			{
				return false;
			}
			bool flag = false;
			ISurface surface = null;
			if (Target.Parent == null)
			{
				flag = Actor.RouteToObjectRadius(Target, routeToObjectRadius);
			}
			else
			{
				surface = Target.Parent as ISurface;
				if (surface == null)
				{
					Actor.AddExitReason(ExitReason.FailedToStart);
					return false;
				}
				flag = SurfaceUtil.RouteToObjectOnSurface(surface, Actor, Target);
			}
			if (!flag)
			{
				return false;
			}
			if ((surface != null && surface.InUse) || Target.InUse)
			{
				Actor.AddExitReason(ExitReason.ObjectInUse);
				return false;
			}
			if (surface != null)
			{
				surface.AddToUseList(Actor);
			}
			Target.AddToUseList(Actor);
			SurfaceSlot surfaceSlot = null;
			if (surface != null)
			{
				surfaceSlot = surface.Surface.GetSurfaceSlotFromContainedObject(Target, Actor);
				Actor.CarryStateMachine.SetParameter("Height", surfaceSlot.Height);
			}
			else
			{
				Actor.CarryStateMachine.SetParameter("Height", SurfaceHeight.Floor);
			}
			if (pickUpEvent != null)
			{
				Actor.CarryStateMachine.AddSynchronousOneShotScriptEventHandler(eventID, pickUpEvent);
			}
			if (Actor.CarryStateMachine.HasActorDefinition("surface"))
			{
				Actor.CarryStateMachine.SetActor("surface", surface);
			}
			Sims3.SimIFace.Objects.EnableDropShadow(Target.ObjectId, false);
			CarryUtils.Request(Actor, "PickUpAnother");
			topOfStack.StackWith(Target);
			CarryUtils.Request(Actor, "Carry");
			if (surface != null)
			{
				surface.RemoveFromUseList(Actor);
				surface.Surface.TriggerSlotUsed(surfaceSlot, Target, SurfaceAddOn.Action.ItemRemoved);
				if (Actor.CarryStateMachine.HasActorDefinition("surface"))
				{
					Actor.CarryStateMachine.RemoveActor("surface");
				}
			}
			return true;
		}

		public static bool PickUpAnother(Sim a, IStackingCarryable target)
		{
			return PickUpAnother(a, target, target.CarryRouteToObjectRadius, null, 0u);
		}

		public static bool PickUpFromSimInventory(Sim a, ICarryable target)
		{
			return PickUpFromSimInventory(a, target, true);
		}

		public static bool PickUpFromSimInventory(Sim a, ICarryable target, bool removeFromInventory)
		{
			int savedThreshold = SetLookAtThreshold(a, kLookAtThresholdInventory);
			if (removeFromInventory && !a.Inventory.TryToRemove(target))
			{
				return false;
			}
			target.AddToWorld();
			target.SetHiddenFlags(HiddenFlags.Everything);
			CarryUtils.Acquire(a, target);
			Enter(a, target);
			a.CarryStateMachine.SetParameter("Height", SurfaceHeight.SimInventory);
			target.AddToUseList(a);
			Sims3.SimIFace.Objects.EnableDropShadow(target.ObjectId, false);
			CarryUtils.Request(a, "PickUp");
			target.SetHiddenFlags(HiddenFlags.Nothing);
			CarryUtils.Request(a, "Carry");
			CarryUtils.VerifyAnimationParent(target, a);
			RestoreLookAtThreshold(a, savedThreshold);
			return true;
		}

		public static bool PickUpFromSimInventory(Sim a, ICustomCarryable target)
		{
			if (!a.Inventory.TryToRemove(target))
			{
				return false;
			}
			target.AddToWorld();
			CarryUtils.Acquire(a, target.CustomCarryGraphName);
			Enter(a, target, target.CustomCarryGraphObjectName);
			a.CarryStateMachine.SetParameter("Height", SurfaceHeight.SimInventory);
			target.AddToUseList(a);
			Sims3.SimIFace.Objects.EnableDropShadow(target.ObjectId, false);
			CarryUtils.Request(a, "PickUp");
			target.SetHiddenFlags(HiddenFlags.Nothing);
			CarryUtils.Request(a, "Carry");
			VerifyAnimationParent(target, a);
			return true;
		}

		public static void Enter(Sim a, IGameObject target, string objectName)
		{
			a.CarryStateMachine.SetActor("x", a);
			a.CarryStateMachine.SetActor(objectName, target);
			a.CarryStateMachine.EnterState("x", "Enter");
		}

		private static void Enter(Sim a, IBaseCarryable target)
		{
			a.CarryStateMachine.SetActor("x", a);
			a.CarryStateMachine.SetActor("object", target);
			a.CarryStateMachine.SetParameter("model", target.CarryModelName, GetCarryProductVersion(target));
			a.CarryStateMachine.SetParameter("NamespaceMap0From", target.CarryModelName);
			a.CarryStateMachine.SetParameter("NamespaceMap0To", "object");
			a.CarryStateMachine.EnterState("x", "Enter");
		}

		public static ProductVersion GetCarryProductVersion(IBaseCarryable target)
		{
			ProductVersion productVersion = ProductVersion.BaseGame;
			ICarryableHasProductVersion carryableHasProductVersion = target as ICarryableHasProductVersion;
			if (carryableHasProductVersion != null)
			{
				return carryableHasProductVersion.CarryProductVersion;
			}
			return ResourceUtils.GroupIdToProductVersion((target as GameObject).GetResourceKey().GroupId);
		}

		public static void ExitAndKeepHolding(Sim a)
		{
			ExitAndKeepHolding(a, Sim.ContainmentSlots.RightHand);
		}

		private static void ExitAndKeepHolding(Sim a, Slot slot)
		{
			if (a.CarryStateMachine != null)
			{
				a.CarryStateMachine.RequestState("x", "ExitNoPut");
				a.CarryStateMachine = null;
				IGameObject containedObject = a.GetContainedObject(slot);
				if (containedObject != null)
				{
					containedObject.RemoveFromUseList(a);
				}
			}
		}

		public static void EnterWhileHolding(Sim a, ICarryable target, bool bAddToUseList)
		{
			CarryUtils.Acquire(a, target);
			if (a.CarryStateMachine != null)
			{
				if (bAddToUseList)
				{
					target.AddToUseList(a);
				}
				Enter(a, target);
				SetSeatedParameters(a);
				a.CarryStateMachine.RequestState("x", "Carry");
			}
			VerifyAnimationParent(target, a);
		}

		public static void EnterWhileHolding(Sim a, ICarryable target)
		{
			EnterWhileHolding(a, target, true);
		}

		public static void EnterWhileHolding(Sim a, ICustomCarryable target)
		{
			EnterWhileHolding(a, target, target.CustomCarryGraphName, target.CustomCarryGraphObjectName);
		}

		public static void EnterWhileHolding(Sim a, IGameObject target, string customCarryGraphName, string customCarryGraphObjectName)
		{
			CarryUtils.Acquire(a, customCarryGraphName);
			if (a.CarryStateMachine != null)
			{
				target.AddToUseList(a);
				Enter(a, target, customCarryGraphObjectName);
				a.CarryStateMachine.RequestState("x", "Carry");
			}
			CarryUtils.VerifyAnimationParent(target, a);
		}

		public static bool PutDownOnSpot(Sim sim, Vector3 posistion, Vector3 forward, SacsEventHandler putDownEvent, uint eventID)
		{
			IGameObject containedObject = sim.GetContainedObject(Sim.ContainmentSlots.RightHand);
			if (containedObject == null)
			{
				return false;
			}
			if (containedObject is ICarryDestroyOnPutDown)
			{
				return PutInSimInventory(sim);
			}
			float num = 0.7f;
			ICarryable carryable = containedObject as ICarryable;
			if (carryable != null)
			{
				num = carryable.CarryRouteToObjectRadius;
			}
			else
			{
				ICustomCarryable customCarryable = containedObject as ICustomCarryable;
				if (customCarryable != null)
				{
					num = customCarryable.CarryRouteToObjectRadius;
				}
			}
			IGameObject gameObject = null;
			try
			{
				sim.CarryStateMachine.SetParameter("Height", SurfaceHeight.Floor);
				gameObject = GlobalFunctions.CreateJigFromObject(containedObject);
				gameObject.AddToWorld();
				if (posistion != Vector3.Invalid)
				{
					if (!World.TestObjectPlacement(containedObject.ObjectId, TestObjectPlacementBooleans.Routable, posistion, forward))
					{
						return false;
					}
					gameObject.SetPosition(posistion);
					gameObject.SetForward(forward);
					Route route = sim.CreateRoute();
					route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
					route.SetOption(Route.RouteOption.UserOverrideSlotObstruction, true);
					route.ExitReasonsInterrupt = 0;
					route.PlanToPointRadius(gameObject.Position, num);
					if (!sim.DoRoute(route))
					{
						return false;
					}
				}
				else
				{
					bool flag = false;
					Vector3 position = sim.Position;
					Vector3 forward2 = sim.ForwardVector;
					if (GlobalFunctions.FindGoodLocationNearby(gameObject, ref position, ref forward2, Math.Max(0.7f, num), GlobalFunctions.FindGoodLocationStrategies.All, FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable))
					{
						flag = CarryUtils.RouteToObject(sim, gameObject, ref position, ref forward2, num);
					}
					Lot lotCurrent = sim.LotCurrent;
					if (gameObject.IsOutside && lotCurrent != null)
					{
						if (!flag)
						{
							Mailbox mailbox = lotCurrent.FindMailbox();
							if (mailbox != null)
							{
								position = mailbox.Position;
								forward2 = mailbox.ForwardVector;
								if (GlobalFunctions.FindGoodLocationNearby(gameObject, ref position, ref forward2))
								{
									flag = CarryUtils.RouteToObject(sim, gameObject, ref position, ref forward2, num);
								}
							}
						}
						if (!flag)
						{
							for (Corner corner = Corner.Origin; corner < Corner.Max; corner++)
							{
								position = lotCurrent.Corners[corner];
								forward2 = Vector3.UnitX;
								if (GlobalFunctions.FindGoodLocationNearby(gameObject, ref position, ref forward2))
								{
									flag = CarryUtils.RouteToObject(sim, gameObject, ref position, ref forward2, num);
									if (flag)
									{
										break;
									}
								}
							}
						}
					}
					if (!flag)
					{
						gameObject.SetPosition(sim.Position);
					}
				}
				PutDownCallback putDownCallback = new PutDownCallback(sim, containedObject, gameObject, putDownEvent);
				if (putDownEvent == null)
				{
					eventID = 100u;
				}
				FinishPutDown(sim, containedObject, putDownCallback.EventCallback, eventID);
				VerifyAnimationUnParent(containedObject, sim, gameObject);
			}
			finally
			{
				if (gameObject != null)
				{
					gameObject.Destroy();
				}
			}
			return true;
		}

		public static void PutDownOnFloor(Sim sim, SacsEventHandler putDownEvent, uint eventID)
		{
			PutDownOnSpot(sim, Vector3.Invalid, Vector3.Invalid, putDownEvent, eventID);
		}

		public static void PutDownOnFloor(Sim sim)
		{
			PutDownOnSpot(sim, Vector3.Invalid, Vector3.Invalid, null, 0u);
		}

		public static bool PutInSimInventory(Sim actor)
		{
			IGameObject objectInRightHand = actor.GetObjectInRightHand();
			if (objectInRightHand == null)
			{
				return false;
			}
			if (actor.CarryStateMachine == null)
			{
				if (objectInRightHand is ICarryDestroyOnPutDown)
				{
					objectInRightHand.RemoveFromUseList(actor);
					objectInRightHand.Destroy();
				}
				else
				{
					actor.Inventory.TryToAdd(objectInRightHand);
					objectInRightHand.RemoveFromUseList(actor);
				}
				return true;
			}
			if (objectInRightHand is ICarryDestroyOnPutDown)
			{
				AnimateIntoSimInventory(actor);
				objectInRightHand.Destroy();
				return true;
			}
			if (actor.Inventory.CanAdd(objectInRightHand))
			{
				AnimateIntoSimInventory(actor);
				actor.Inventory.ForceAdd(objectInRightHand);
				return true;
			}
			return false;
		}

		public static void AnimateIntoSimInventory(Sim actor)
		{
			int savedThreshold = SetLookAtThreshold(actor, kLookAtThresholdInventory);
			if (actor.Posture == actor.Standing || actor.Posture.Satisfies(CommodityKind.HoldingUmbrella, null) || actor.GetObjectInRightHand() is ICarryPutAwayFromSeated)
			{
				actor.CarryStateMachine.SetParameter("Height", SurfaceHeight.SimInventory);
				SetSeatedParameters(actor);
				actor.CarryStateMachine.RequestState("x", "PutDown");
			}
			ExitCarry(actor);
			RestoreLookAtThreshold(actor, savedThreshold);
		}

		public static void SetSeatedParameters(Sim actor)
		{
			Posture posture = actor.Posture;
			ICountsAsSittingForCarry countsAsSittingForCarry = posture as ICountsAsSittingForCarry;
			if (countsAsSittingForCarry != null)
			{
				actor.CarryStateMachine.SetParameter("isSitting", true);
				if (countsAsSittingForCarry.ContainerIsBarStool)
				{
					actor.CarryStateMachine.SetParameter("seatedHeight", "barStool");
					actor.CarryStateMachine.SetActor("Barstool", posture.Container);
				}
				else
				{
					actor.CarryStateMachine.SetParameter("seatedHeight", "seated");
					actor.CarryStateMachine.SetActor("Chair", posture.Container);
				}
			}
			else
			{
				actor.CarryStateMachine.SetParameter("isSitting", false);
			}
		}

		public static int SetLookAtThreshold(Sim sim, int threshold)
		{
			int result = -1;
			if (threshold >= 0)
			{
				result = sim.LookAtManager.SetInteractionLookAtThreshold(threshold);
			}
			return result;
		}

		public static void RestoreLookAtThreshold(Sim sim, int savedThreshold)
		{
			if (savedThreshold >= 0)
			{
				sim.LookAtManager.SetInteractionLookAtThreshold(savedThreshold);
			}
		}

		public static bool PutDownOnSurface(Sim sim, ISurface surface, SurfaceType surfaceSlotType)
		{
			return PutDownOnSurface(sim, surface, surfaceSlotType, false, false, true);
		}

		public static bool PutDownOnSurface(Sim sim, ISurface surface, SurfaceType surfaceSlotType, bool forceRoute, bool requireAvailableChair, bool playRouteFail)
		{
			if (surface == null)
			{
				return false;
			}
			IGameObject objectInRightHand = sim.GetObjectInRightHand();
			if (objectInRightHand == null)
			{
				return false;
			}
			if (objectInRightHand is ICarryDestroyOnPutDown)
			{
				return PutInSimInventory(sim);
			}
			SurfaceSlot surfaceSlot = null;
			surfaceSlot = surface.Surface.GetNearestEmptySurfaceSlot(surfaceSlotType, sim, requireAvailableChair, objectInRightHand);
			if (surfaceSlot == null || !surfaceSlot.RouteToSurfaceSlot(sim, surface, forceRoute, playRouteFail))
			{
				return false;
			}
			if (surface.InUse || (requireAvailableChair && !surface.Surface.DoesSurfaceSlotHaveAvailableChair(surfaceSlot)))
			{
				return false;
			}
			surface.AddToUseList(sim);
			surface.Surface.TriggerSlotUsed(surfaceSlot, objectInRightHand, SurfaceAddOn.Action.ItemRemoved);
			sim.CarryStateMachine.SetParameter("Height", surfaceSlot.Height);
			if (!FinishPutDown(sim, surface, objectInRightHand, surfaceSlot))
			{
				return false;
			}
			if (requireAvailableChair && !surface.Surface.DoesSurfaceSlotHaveAvailableChair(surfaceSlot))
			{
				return false;
			}
			return true;
		}

		public static bool PutDownOnNearestSurface(Sim sim, List<ISurface> surfaces, SurfaceType surfaceSlotType, bool forceRoute, bool requireAvailableChair, bool playRouteFail)
		{
			IGameObject objectInRightHand = sim.GetObjectInRightHand();
			if (objectInRightHand == null)
			{
				return false;
			}
			if (objectInRightHand is ICarryDestroyOnPutDown)
			{
				return PutInSimInventory(sim);
			}
			List<ISurface> list = new List<ISurface>();
			bool flag = sim.LotCurrent.IsResidentialLot && sim.LotHome != sim.LotCurrent && !sim.IsGreetedOnLot(sim.LotCurrent);
			foreach (ISurface surface2 in surfaces)
			{
				if (!surface2.InWorld)
				{
					continue;
				}
				if (flag)
				{
					if (surface2.IsOutside)
					{
						list.Add(surface2);
					}
				}
				else
				{
					list.Add(surface2);
				}
			}
			List<ISurface> list2 = new List<ISurface>();
			foreach (ISurface item in list)
			{
				if (item.LotCurrent.CountObjectsInRoom<IToiletOrUrinal>(item.RoomId) <= 0)
				{
					list2.Add(item);
				}
			}
			if (list2.Count > 0)
			{
				list = list2;
			}
			while (list.Count > 0)
			{
				ISurface surface = GlobalFunctions.FindNearestSurfaceOfType(sim, surfaceSlotType, sim.GetObjectInRightHand(), list, false, kMaxSurfaceDist);
				if (surface == null)
				{
					break;
				}
				if (PutDownOnSurface(sim, surface, surfaceSlotType, forceRoute, requireAvailableChair, false))
				{
					return true;
				}
				list.Remove(surface);
			}
			if (playRouteFail)
			{
				sim.PlayRouteFailure();
			}
			return false;
		}

		public static void PutDown(Sim sim, SurfaceType surfaceSlotType)
		{
			PutDown(sim, surfaceSlotType, false);
			if (sim.GetObjectInRightHand() == null && sim.Posture is SimCarryingObjectPosture)
			{
				sim.PopPosture();
			}
		}

		public static void PutDown(Sim sim, SurfaceType surfaceSlotType, bool forceRoute)
		{
			IGameObject objectInRightHand = sim.GetObjectInRightHand();
			if (objectInRightHand == null)
			{
				return;
			}
			if (objectInRightHand is ICarryDestroyOnPutDown)
			{
				PutInSimInventory(sim);
			}
			else
			{
				if (sim == null)
				{
					return;
				}
				Lot lotCurrent = sim.LotCurrent;
				if (lotCurrent == null)
				{
					return;
				}
				List<ISurface> objectsInRoom = lotCurrent.GetObjectsInRoom<ISurface>(sim.RoomId);
				if (!PutDownOnNearestSurface(sim, objectsInRoom, surfaceSlotType, forceRoute, false, false))
				{
					ValidSurfaceHelper validSurfaceHelper = new ValidSurfaceHelper(sim);
					objectsInRoom = new List<ISurface>(lotCurrent.GetObjects<ISurface>(validSurfaceHelper.IsValidSurface));
					validSurfaceHelper = null;
					if (!PutDownOnNearestSurface(sim, objectsInRoom, surfaceSlotType, forceRoute, false, false))
					{
						PutDownOnFloor(sim);
					}
				}
			}
		}

		public static bool PutDownInSlot(Sim sim, ISurface surface, Slot containmentSlot, bool forceRoute)
		{
			IGameObject objectInRightHand = sim.GetObjectInRightHand();
			if (objectInRightHand == null)
			{
				return false;
			}
			if (objectInRightHand is ICarryDestroyOnPutDown)
			{
				return PutInSimInventory(sim);
			}
			SurfaceSlot surfaceSlotFromContainmentSlot = surface.Surface.GetSurfaceSlotFromContainmentSlot(containmentSlot);
			if (surfaceSlotFromContainmentSlot == null)
			{
				return false;
			}
			if (!surface.Surface.PutDownTest(surfaceSlotFromContainmentSlot, objectInRightHand))
			{
				return false;
			}
			if (!surfaceSlotFromContainmentSlot.RouteToSurfaceSlot(sim, surface, forceRoute))
			{
				return false;
			}
			if (!surface.Surface.PutDownTest(surfaceSlotFromContainmentSlot, objectInRightHand))
			{
				return false;
			}
			if (!surface.IsActorUsingMe(sim))
			{
				surface.AddToUseList(sim);
			}
			sim.CarryStateMachine.SetParameter("Height", surfaceSlotFromContainmentSlot.Height);
			return FinishPutDown(sim, surface, objectInRightHand, surfaceSlotFromContainmentSlot);
		}

		private static bool FinishPutDown(Sim sim, ISurface surface, IGameObject objectToPutDown, SurfaceSlot ss)
		{
			if (sim.CarryStateMachine.HasActorDefinition("surface"))
			{
				sim.CarryStateMachine.SetActor("surface", surface);
			}
			bool bAnimEventFired = false;
			bool bPutDownSuccessful = false;
			FinishPutDown(sim, objectToPutDown, delegate
			{
				bAnimEventFired = true;
				bPutDownSuccessful = objectToPutDown.ParentToSlot(surface, ss.ContainmentSlot);
				if (bPutDownSuccessful)
				{
					objectToPutDown.ResetBindPoseWithRotation();
				}
				objectToPutDown.SetOpacityTransition(0f, kFadeTime, 1f);
			}, 100u);
			if (!bAnimEventFired)
			{
				bPutDownSuccessful = VerifyAnimationUnParent(objectToPutDown, sim, surface, ss);
			}
			if (!bPutDownSuccessful)
			{
				if (objectToPutDown is ICustomCarryable)
				{
					EnterWhileHolding(sim, objectToPutDown as ICustomCarryable);
				}
				else
				{
					EnterWhileHolding(sim, objectToPutDown as ICarryable);
				}
			}
			surface.RemoveFromUseList(sim);
			return bPutDownSuccessful;
		}

		public static void FinishPutDown(Sim sim, IGameObject objectToPutDown, SacsEventHandler putDownEvent, uint eventID)
		{
			int savedThreshold = SetLookAtThreshold(sim, kLookAtThresholdPutDown);
			sim.CarryStateMachine.AddSynchronousOneShotScriptEventHandler(eventID, putDownEvent);
			sim.CarryStateMachine.RequestState("x", "PutDown");
			ExitCarry(sim);
			if (objectToPutDown.IsActorUsingMe(sim))
			{
				objectToPutDown.RemoveFromUseList(sim);
			}
			RestoreLookAtThreshold(sim, savedThreshold);
		}

		public static bool VerifyAnimationUnParent(IGameObject objectToPutDown, Sim a, ISurface surface, SurfaceSlot ss)
		{
			return CarryUtils.VerifyAnimationUnParent(objectToPutDown, a, surface, ss);
		}

		public static void VerifyAnimationUnParent(IGameObject objectToPutDown, Sim a, IGameObject tempObject)
		{
			CarryUtils.VerifyAnimationUnParent(objectToPutDown, a, tempObject);
		}

		public static void VerifyAnimationParent(IGameObject objectToParent, Sim newParent)
		{
			VerifyAnimationParent(objectToParent, newParent, Sim.ContainmentSlots.RightHand);
		}

		public static void VerifyAnimationParent(IGameObject objectToParent, Sim newParent, Slot slot)
		{
			CarryUtils.VerifyAnimationParent(objectToParent, newParent, slot);
		}

		public static void ExitCarry(Sim a)
		{
			CarryUtils.ExitCarry(a);
		}
	}
}
