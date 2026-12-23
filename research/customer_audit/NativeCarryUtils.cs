using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems
{
	public static class CarryUtils
	{
		public static void Acquire(Sim a, IGameObject carryObject)
		{
			string graphName = GetGraphName(a);
			Acquire(a, graphName);
		}

		public static void Acquire(Sim a, string carryGraphName)
		{
			if (a.CarryStateMachine == null || a.CarryStateMachine.Name != carryGraphName)
			{
				a.CarryStateMachine = StateMachineClient.Acquire(a.Proxy.ObjectId, carryGraphName);
			}
		}

		public static void Request(Sim a, string stateName)
		{
			a.CarryStateMachine.RequestState("x", stateName);
		}

		public static void ExitCarry(Sim a)
		{
			if (a.CarryStateMachine == null)
			{
				throw new ApplicationException(string.Concat(a, " attempted to exit carry with no carry state machine."));
			}
			a.CarryStateMachine.RequestState("x", "Exit");
			a.CarryStateMachine = null;
			Slot slotName = (a.IsHuman ? Sim.ContainmentSlots.RightHand : Sim.ContainmentSlots.Mouth);
			IGameObject containedObject = a.GetContainedObject(slotName);
			if (containedObject != null)
			{
				if (containedObject.IsActorUsingMe(a))
				{
					containedObject.RemoveFromUseList(a);
				}
				Sims3.SimIFace.Objects.EnableDropShadow(containedObject.ObjectId, true);
			}
		}

		public static bool PutInSimInventory(Sim actor)
		{
			IGameObject carriedObject = GetCarriedObject(actor);
			if (carriedObject == null)
			{
				return false;
			}
			GetSystemName(actor);
			if (actor.CarryStateMachine == null)
			{
				if (carriedObject is ICarryDestroyOnPutDown)
				{
					carriedObject.RemoveFromUseList(actor);
					carriedObject.Destroy();
				}
				else
				{
					actor.Inventory.TryToAdd(carriedObject);
					carriedObject.RemoveFromUseList(actor);
				}
				return true;
			}
			if (carriedObject is ICarryDestroyOnPutDown)
			{
				if (actor.IsPet)
				{
					PetCarrySystem.AnimateIntoSimInventory(actor);
				}
				else
				{
					CarrySystem.AnimateIntoSimInventory(actor);
				}
				carriedObject.Destroy();
				return true;
			}
			if (actor.Inventory.CanAdd(carriedObject))
			{
				if (actor.IsPet)
				{
					PetCarrySystem.AnimateIntoSimInventory(actor);
				}
				else
				{
					CarrySystem.AnimateIntoSimInventory(actor);
				}
				actor.Inventory.ForceAdd(carriedObject);
				return true;
			}
			return false;
		}

		private static string GetGraphName(Sim sim)
		{
			if (!sim.IsPet)
			{
				return "CarryGeneric";
			}
			return "PetCarryGeneric";
		}

		private static string GetSystemName(Sim sim)
		{
			if (!sim.IsPet)
			{
				return "CarrySystem";
			}
			return "PetCarrySystem";
		}

		private static Slot GetCarrySlot(Sim sim)
		{
			if (!sim.IsPet)
			{
				return Sim.ContainmentSlots.RightHand;
			}
			return Sim.ContainmentSlots.Mouth;
		}

		private static IGameObject GetCarriedObject(Sim sim)
		{
			if (!sim.IsPet)
			{
				return sim.GetObjectInRightHand();
			}
			return sim.GetObjectInMouth();
		}

		private static float GetFloorRadius(Sim sim)
		{
			if (!sim.IsPet)
			{
				return 0.7f;
			}
			return 0.7f;
		}

		private static uint GetDefaultPutDownEventId(Sim sim)
		{
			if (!sim.IsPet)
			{
				return 100u;
			}
			return 100u;
		}

		private static float GetFadeTime(Sim sim)
		{
			if (!sim.IsPet)
			{
				return CarrySystem.kFadeTime;
			}
			return PetCarrySystem.kFadeTime;
		}

		public static void VerifyAnimationParent(IGameObject objectToParent, Sim newParent)
		{
			Slot carrySlot = GetCarrySlot(newParent);
			VerifyAnimationParent(objectToParent, newParent, carrySlot);
		}

		public static void VerifyAnimationParent(IGameObject objectToParent, Sim newParent, Slot slot)
		{
			GetGraphName(newParent);
			if (Slots.GetContainedObject(newParent.ObjectId, (uint)slot) != objectToParent.ObjectId)
			{
				if (objectToParent.Parent == newParent)
				{
					objectToParent.UnParent();
				}
				objectToParent.ParentToSlot(newParent, slot);
			}
		}

		public static bool VerifyAnimationUnParent(IGameObject objectToPutDown, Sim a, ISurface surface, SurfaceSlot ss)
		{
			GetSystemName(a);
			bool flag = true;
			if (objectToPutDown.Parent == a)
			{
				flag = objectToPutDown.ParentToSlot(surface, ss.ContainmentSlot);
				if (flag)
				{
					objectToPutDown.ResetBindPoseWithRotation();
				}
			}
			return flag;
		}

		public static void VerifyAnimationUnParent(IGameObject objectToPutDown, Sim a, IGameObject tempObject)
		{
			GetSystemName(a);
			if (objectToPutDown.Parent == a)
			{
				objectToPutDown.UnParent();
				objectToPutDown.SetPosition(tempObject.Position);
				objectToPutDown.ResetBindPoseWithRotation();
				tempObject.Destroy();
			}
		}

		public static bool RouteToObject(Sim sim, IGameObject gameObject, ref Vector3 position, ref Vector3 forward, float radius)
		{
			gameObject.SetPosition(position);
			gameObject.SetForward(forward);
			Route route = sim.CreateRoute();
			route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
			route.SetOption(Route.RouteOption.UserOverrideSlotObstruction, true);
			route.AddObjectToIgnoreForRoute(gameObject.ObjectId);
			route.ExitReasonsInterrupt = 0;
			route.PlanToPointRadius(gameObject.Position, radius);
			return sim.DoRoute(route);
		}
	}
}
