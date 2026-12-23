using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public class SimQueue
{
	public enum WaitLocation
	{
		DoorOutsideRoomOfTarget,
		HangAroundNearObject,
		StayAtCurrentLocation
	}

	[Flags]
	public enum WaitBehavior
	{
		BasicWaiting = 0,
		CutToHeadOfLine = 1,
		CutAheadOfLowerPrioritySims = 2,
		KickOutLowerPrioritySimInObject = 4,
		TryAnotherObjectIfLineExists = 8,
		TryAnotherObjectIfNewLineExists = 0x10,
		NeverWait = 0x20,
		OnlyWaitAtHeadOfLine = 0x40,
		RerouteWhenPlaceChanges = 0x80,
		GiveUpIfSimCannotBeKickedOut = 0x100,
		DontPlayRouteFail = 0x200,
		OrderByProximity = 0x400,
		Default = CutAheadOfLowerPrioritySims,
		DefaultAllowSubstitution = CutAheadOfLowerPrioritySims | TryAnotherObjectIfNewLineExists,
		DefaultEvict = CutAheadOfLowerPrioritySims | KickOutLowerPrioritySimInObject | OnlyWaitAtHeadOfLine | GiveUpIfSimCannotBeKickedOut
	}

	[Persistable]
	protected class QueueRecord
	{
		public Sim Sim;

		public float Timeout;

		public WaitBehavior Behavior;

		public bool IsRouting;

		public bool Evicted;

		private QueueRecord()
		{
		}

		public QueueRecord(Sim sim, float timeout, WaitBehavior behavior)
		{
			Sim = sim;
			Timeout = timeout;
			Behavior = behavior;
		}
	}

	public const int kMinQueueSize = 2;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: Minimum radial distance from door to route if using Door Routing Type.")]
	private static float kMinimumRadialDistanceFromDoor = 0.5f;

	[TunableComment("Range: Positive floats.  Description: Maximum radial distance from door to route if using Door Routing Type.")]
	[Tunable]
	private static float kMaximumRadialDistanceFromDoor = 2.5f;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: Minimum radial distance from Sim to route if using Door Routing Type.")]
	private static float kMinimumRadialDistanceFromSim = 1f;

	[TunableComment("Range: Positive floats.  Description: Maximum radial distance from Sim to route if using Door Routing Type.")]
	[Tunable]
	private static float kMaximumRadialDistanceFromSim = 2.5f;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: Minimum radial distance to route from object if hanging out by object, or no door found.")]
	private static float kMinimumRadialDistanceFromObject = 1.2f;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: Maximum radial distance to route from object if hanging out by object, or no door found.")]
	private static float kMaximumRadialDistanceFromObject = 3f;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: How long in Sim minutes the Sim should wait between line checks.")]
	private static float kCheckPeriodInMinutes = 1f;

	private int mMaxLength;

	protected List<QueueRecord> mQueue;

	private WaitLocation mWaitLocation;

	protected bool mRequireRouteFinishedBeforeMoving;

	public Sim FirstSim
	{
		get
		{
			if (mQueue.Count > 0)
			{
				return mQueue[0].Sim;
			}
			return null;
		}
	}

	public List<Sim> SimsInQueue
	{
		get
		{
			if (mQueue == null)
			{
				return null;
			}
			List<Sim> lazyList = null;
			foreach (QueueRecord item in mQueue)
			{
				Lazy.Add(ref lazyList, item.Sim);
			}
			return lazyList;
		}
	}

	protected SimQueue()
	{
	}

	public SimQueue(WaitLocation waitLocation, int maxLength)
	{
		mMaxLength = maxLength;
		mQueue = new List<QueueRecord>(maxLength);
		mWaitLocation = waitLocation;
		mRequireRouteFinishedBeforeMoving = true;
	}

	public bool WaitForTurn(InteractionInstance interaction, WaitBehavior behavior, ExitReason exitReasons, float timeoutInMinutes)
	{
		GameObject target = interaction.Target as GameObject;
		return WaitForTurn(interaction, target, behavior, exitReasons, timeoutInMinutes);
	}

	public bool WaitForTurn(InteractionInstance interaction, IGameObject target, WaitBehavior behavior, ExitReason exitReasons, float timeoutInMinutes)
	{
		if (interaction == null)
		{
			return false;
		}
		Sim instanceActor = interaction.InstanceActor;
		int num = -1;
		for (int i = 0; i < mQueue.Count; i++)
		{
			if (mQueue[i].Sim == instanceActor)
			{
				num = i;
				break;
			}
		}
		if (num == 0)
		{
			return true;
		}
		if (num > 0)
		{
			if ((behavior & WaitBehavior.DontPlayRouteFail) == 0)
			{
				instanceActor.PlayRouteFailure();
			}
			return false;
		}
		QueueRecord queueRecord = new QueueRecord(instanceActor, SimClock.ElapsedTime(TimeUnit.Minutes) + timeoutInMinutes, behavior);
		num = FindNewPlaceInLine(interaction, queueRecord, target);
		if (num >= mMaxLength)
		{
			instanceActor.AddExitReason(ExitReason.ObjectInUse);
			PlayRouteFail(behavior, target, instanceActor);
			return false;
		}
		mQueue.Insert(num, queueRecord);
		if (mQueue.Count > mMaxLength)
		{
			mQueue[mQueue.Count - 1].Evicted = true;
		}
		bool flag = false;
		int num2 = -1;
		while (num > 0 && !queueRecord.Evicted)
		{
			if (num2 == -1 || (num2 != num && (behavior & WaitBehavior.RerouteWhenPlaceChanges) != 0))
			{
				if (num == 1)
				{
					if (!RouteToHeadOfLine(queueRecord, target, exitReasons))
					{
						break;
					}
				}
				else
				{
					QueueRecord queueRecord2 = mQueue[num - 1];
					if ((!queueRecord2.IsRouting || !mRequireRouteFinishedBeforeMoving) && !RouteBehindSim(queueRecord, target, mQueue[num - 1], exitReasons))
					{
						break;
					}
				}
				if (num2 == -1)
				{
					queueRecord.Timeout = SimClock.ElapsedTime(TimeUnit.Minutes) + timeoutInMinutes;
				}
				num2 = num;
			}
			if ((behavior & WaitBehavior.OrderByProximity) != 0)
			{
				SortLineByDistance(target);
			}
			num = GetCurrentPlaceInLine(queueRecord);
			if (!flag)
			{
				flag = true;
				if (interaction.Target == target && num != 0 && (behavior & (WaitBehavior.TryAnotherObjectIfLineExists | WaitBehavior.TryAnotherObjectIfNewLineExists)) != 0 && ((behavior & WaitBehavior.TryAnotherObjectIfLineExists) != 0 || !interaction.WasInUse) && TryReplacementInteraction(interaction))
				{
					break;
				}
			}
			if (num == 0 || queueRecord.Evicted || ((behavior & WaitBehavior.NeverWait) != 0 && num > 0) || ((behavior & WaitBehavior.OnlyWaitAtHeadOfLine) != 0 && num > 1))
			{
				break;
			}
			if ((behavior & WaitBehavior.KickOutLowerPrioritySimInObject) != 0 && num == 1)
			{
				InteractionPriority priority = interaction.GetPriority();
				Sim sim = mQueue[0].Sim;
				if (PriorityExceeds(priority, sim.CurrentInteraction))
				{
					sim.AddExitReason(ExitReason.PriorityOverride);
				}
				else if ((behavior & WaitBehavior.GiveUpIfSimCannotBeKickedOut) != WaitBehavior.BasicWaiting)
				{
					break;
				}
			}
			instanceActor.LoopIdle();
			if (WaitForExitReasonOnSim(instanceActor, kCheckPeriodInMinutes, exitReasons))
			{
				break;
			}
			if ((behavior & WaitBehavior.OrderByProximity) != 0)
			{
				SortLineByDistance(target);
			}
			num = GetCurrentPlaceInLine(queueRecord);
			float num3 = SimClock.ElapsedTime(TimeUnit.Minutes);
			if (num3 > queueRecord.Timeout)
			{
				break;
			}
		}
		if (num != 0)
		{
			RemoveFromQueue(queueRecord);
			instanceActor.AddExitReason(ExitReason.ObjectInUse);
			instanceActor.AddExitReason(ExitReason.TimedOut);
			PlayRouteFail(behavior, target, instanceActor);
			return false;
		}
		return true;
	}

	protected virtual bool WaitForExitReasonOnSim(Sim sim, float minutesToWait, ExitReason exitReasons)
	{
		return sim.WaitForExitReason(minutesToWait, exitReasons);
	}

	private void PlayRouteFail(WaitBehavior behavior, IGameObject target, Sim sim)
	{
		if ((behavior & WaitBehavior.DontPlayRouteFail) == 0)
		{
			if (target is GameObject gameObject && gameObject.ActorsUsingMe.Count > 0)
			{
				sim.PlayRouteFailure(gameObject.ActorsUsingMe[0].GetThoughtBalloonThumbnailKey());
			}
			else
			{
				sim.PlayRouteFailure();
			}
		}
	}

	public bool RouteAndOnlyUseIfLineIsEmpty(InteractionInstance interaction, ExitReason exitReasons)
	{
		Sim instanceActor = interaction.InstanceActor;
		QueueRecord record = GetRecord(instanceActor);
		if (record != null)
		{
			if (GetCurrentPlaceInLine(record) == 0)
			{
				return true;
			}
			return false;
		}
		if (WaitForTurn(interaction, WaitBehavior.NeverWait, exitReasons, 0f))
		{
			RemoveFromQueue(instanceActor);
			return true;
		}
		return false;
	}

	public void RemoveFromQueue(Sim sim)
	{
		QueueRecord record = GetRecord(sim);
		if (record != null)
		{
			RemoveFromQueue(record);
		}
	}

	public bool HasMembers()
	{
		return mQueue.Count > 0;
	}

	public int MemberCount()
	{
		return mQueue.Count;
	}

	public void DoReset()
	{
		mQueue.Clear();
	}

	private void RemoveFromQueue(QueueRecord record)
	{
		mQueue.Remove(record);
	}

	private QueueRecord GetRecord(Sim sim)
	{
		foreach (QueueRecord item in mQueue)
		{
			if (item.Sim == sim)
			{
				return item;
			}
		}
		return null;
	}

	protected virtual void SortLineByDistance(IGameObject target)
	{
		mQueue.Sort((QueueRecord a, QueueRecord b) =>
		{
			float distanceToObjectSquared = a.Sim.GetDistanceToObjectSquared(target);
			float distanceToObjectSquared2 = b.Sim.GetDistanceToObjectSquared(target);
			return distanceToObjectSquared.CompareTo(distanceToObjectSquared2);
		});
	}

	private int GetCurrentPlaceInLine(QueueRecord record)
	{
		int num = 0;
		foreach (QueueRecord item in mQueue)
		{
			if (record == item)
			{
				return num;
			}
			num++;
		}
		return -1;
	}

	private QueueRecord GetEndOfLine()
	{
		if (mQueue.Count > 0)
		{
			return mQueue[mQueue.Count - 1];
		}
		return null;
	}

	private bool PriorityExceeds(InteractionPriority priority, InteractionInstance otherInteraction)
	{
		if (otherInteraction != null)
		{
			InteractionPriority priority2 = otherInteraction.GetPriority();
			return priority.CompareTo(priority2) > 0;
		}
		return false;
	}

	private int FindNewPlaceInLine(InteractionInstance interaction, QueueRecord record, IGameObject target)
	{
		int num = mQueue.Count;
		if (num == 0)
		{
			return 0;
		}
		if ((record.Behavior & WaitBehavior.CutToHeadOfLine) != 0)
		{
			return 1;
		}
		if ((record.Behavior & WaitBehavior.CutAheadOfLowerPrioritySims) != 0)
		{
			InteractionPriority priority = interaction.GetPriority();
			while (num > 1)
			{
				QueueRecord queueRecord = mQueue[num - 1];
				InteractionInstance currentInteraction = queueRecord.Sim.CurrentInteraction;
				if (currentInteraction != null && !PriorityExceeds(priority, currentInteraction))
				{
					break;
				}
				num--;
			}
		}
		else if ((record.Behavior & WaitBehavior.OrderByProximity) != 0)
		{
			float distanceToObjectSquared = record.Sim.GetDistanceToObjectSquared(target);
			while (num > 1)
			{
				QueueRecord queueRecord2 = mQueue[num - 1];
				float distanceToObject = queueRecord2.Sim.GetDistanceToObject(target);
				if (distanceToObject < distanceToObjectSquared)
				{
					break;
				}
				num--;
			}
		}
		return num;
	}

	protected virtual bool RouteToHeadOfLine(QueueRecord record, IGameObject target, ExitReason exitReasons)
	{
		bool result = false;
		try
		{
			record.IsRouting = true;
			switch (GetWaitLocation(record))
			{
			case WaitLocation.DoorOutsideRoomOfTarget:
				result = RouteNearDoorForObject(record.Sim, target, exitReasons);
				break;
			case WaitLocation.HangAroundNearObject:
				result = RouteNearObject(record.Sim, target, exitReasons);
				break;
			case WaitLocation.StayAtCurrentLocation:
				result = true;
				break;
			}
		}
		finally
		{
			record.IsRouting = false;
		}
		return result;
	}

	private WaitLocation GetWaitLocation(QueueRecord record)
	{
		WaitLocation result = mWaitLocation;
		if (!record.Sim.Posture.AllowsRouting())
		{
			result = WaitLocation.StayAtCurrentLocation;
		}
		return result;
	}

	protected virtual bool RouteBehindSim(QueueRecord record, IGameObject target, QueueRecord otherRecord, ExitReason exitReasons)
	{
		bool result = false;
		try
		{
			record.IsRouting = true;
			switch (GetWaitLocation(record))
			{
			case WaitLocation.DoorOutsideRoomOfTarget:
				result = RouteNearSim(record.Sim, otherRecord.Sim, exitReasons);
				break;
			case WaitLocation.HangAroundNearObject:
				result = RouteNearSim(record.Sim, otherRecord.Sim, exitReasons);
				break;
			case WaitLocation.StayAtCurrentLocation:
				result = true;
				break;
			}
		}
		finally
		{
			record.IsRouting = false;
		}
		return result;
	}

	private bool RouteNearSim(Sim sim, Sim target, ExitReason exitReasons)
	{
		Route route = sim.CreateRoute();
		if (route.PlanToPointRadialRange(target.Position, kMinimumRadialDistanceFromSim, kMaximumRadialDistanceFromSim, RouteDistancePreference.PreferNearestToRouteOrigin, RouteOrientationPreference.NoPreference, target.LotCurrent.LotId, new int[1] { target.RoomId }).Succeeded())
		{
			route.ExitReasonsInterrupt = (int)exitReasons;
			return sim.DoRoute(route);
		}
		return false;
	}

	private bool RouteNearObject(Sim sim, IGameObject target, ExitReason exitReasons)
	{
		Route route = sim.CreateRoute();
		if (route.PlanToPointRadialRange(target.Position, kMinimumRadialDistanceFromObject, kMaximumRadialDistanceFromObject, RouteDistancePreference.PreferNearestToRouteOrigin, RouteOrientationPreference.NoPreference, target.LotCurrent.LotId, new int[1] { target.RoomId }).Succeeded())
		{
			route.ExitReasonsInterrupt = (int)exitReasons;
			return sim.DoRoute(route);
		}
		return false;
	}

	private bool RouteNearDoorForObject(Sim sim, IGameObject target, ExitReason exitReasons)
	{
		int roomId = target.RoomId;
		List<Door> doorsEnclosingObject = Door.GetDoorsEnclosingObject(target);
		if (doorsEnclosingObject != null && doorsEnclosingObject.Count > 0)
		{
			Route route = null;
			float num = float.MaxValue;
			foreach (Door item in doorsEnclosingObject)
			{
				int adjoiningRoom = item.GetAdjoiningRoom(roomId);
				if (sim.RoomId == adjoiningRoom && GlobalFunctions.ObjectsWithinRadiusOfEachOther(sim, item, kMaximumRadialDistanceFromDoor))
				{
					return true;
				}
			}
			foreach (Door item2 in doorsEnclosingObject)
			{
				int adjoiningRoom2 = item2.GetAdjoiningRoom(roomId);
				Route route2 = sim.CreateRoute();
				RoutePlanResult routePlanResult = route2.PlanToPointRadialRange(item2.Position, kMinimumRadialDistanceFromDoor, kMaximumRadialDistanceFromDoor, RouteDistancePreference.PreferNearestToRouteOrigin, RouteOrientationPreference.NoPreference, item2.LotCurrent.LotId, new int[1] { adjoiningRoom2 });
				if (routePlanResult.Succeeded() && routePlanResult.mDistanceTotal < num)
				{
					num = routePlanResult.mDistanceTotal;
					route = route2;
				}
				else
				{
					route2.Dispose();
				}
			}
			if (route == null)
			{
				return false;
			}
			route.ExitReasonsInterrupt = (int)exitReasons;
			return sim.DoRoute(route);
		}
		return RouteNearObject(sim, target, exitReasons);
	}

	private bool TryReplacementInteraction(InteractionInstance instance)
	{
		Sim instanceActor = instance.InstanceActor;
		Tradeoff tradeoff = instance.InteractionObjectPair.Tradeoff;
		if (tradeoff != null)
		{
			CommodityKind mostPositiveMotive = tradeoff.GetMostPositiveMotive();
			if (mostPositiveMotive != CommodityKind.None)
			{
				InteractionInstance interactionInstance = instanceActor.Autonomy.FindBestActionForCommodityOnLot(mostPositiveMotive, instance.Target.LotCurrent, AutonomySearchType.TryReplacementInteraction);
				if (interactionInstance != null && interactionInstance.Target != instance.Target && (interactionInstance.Target.SimLine == null || !interactionInstance.Target.SimLine.HasMembers()))
				{
					instanceActor.InteractionQueue.PushAsContinuation(interactionInstance, mustRun: false);
					interactionInstance.WasInUse = true;
					instanceActor.AddExitReason(ExitReason.FailedToStart);
					return true;
				}
			}
		}
		return false;
	}
}
