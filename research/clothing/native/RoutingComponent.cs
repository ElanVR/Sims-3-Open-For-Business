using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.Gameplay.ObjectComponents;

public abstract class RoutingComponent : StaticObjectComponent
{
	public delegate void RouteActionsFinishedDelegate(GameObject routingObject, bool routeSuccess);

	public delegate void PrePlanProfileDelegate(Route r, Vector3 point, Sim planner, string moveMode, Lot currentLot, Lot destinationLot);

	public delegate void PostPlanProfileDelegate(Route r, string routeType, string result);

	public class RouteEventScriptSimulated : RouteEvent
	{
		protected tEventType mEventType;

		protected Vector3 mEventPos;

		protected Vector3 mEventSrc;

		protected Vector3 mEventDir;

		protected float mDistanceTraveled;

		protected float mDistanceRemaining;

		protected ObjectGuid mObjectId;

		protected uint mData;

		protected uint mData2;

		public override tEventType EventType => mEventType;

		public override Vector3 EventPosition => mEventPos;

		public override Vector3 EventSource => mEventSrc;

		public override Vector3 EventDirection => mEventDir;

		public override float DistanceTravelled => mDistanceTraveled;

		public override float DistanceRemaining => mDistanceRemaining;

		public override ObjectGuid ObjectID => mObjectId;

		public override uint Data => mData;

		public override uint Data2 => mData2;

		private RouteEventScriptSimulated()
		{
		}

		public RouteEventScriptSimulated(tEventType type, Vector3 eventPos, Vector3 eventSrc, Vector3 eventDir, float distTraveled, float distRemaining, ObjectGuid objId, uint data, uint data2)
		{
			Init(type, eventPos, eventSrc, eventDir, distTraveled, distRemaining, objId, data, data2);
		}

		public RouteEventScriptSimulated(tEventType type, RouteEvent routeEventToClone)
		{
			Init(type, routeEventToClone.EventPosition, routeEventToClone.EventSource, routeEventToClone.EventDirection, routeEventToClone.DistanceTravelled, routeEventToClone.DistanceRemaining, routeEventToClone.ObjectID, routeEventToClone.Data, routeEventToClone.Data2);
		}

		private void Init(tEventType type, Vector3 eventPos, Vector3 eventSrc, Vector3 eventDir, float distTraveled, float distRemaining, ObjectGuid objId, uint data, uint data2)
		{
			mEventType = type;
			mEventPos = eventPos;
			mEventSrc = eventSrc;
			mEventDir = eventDir;
			mDistanceTraveled = distTraveled;
			mDistanceRemaining = distRemaining;
			mObjectId = objId;
			mData = data;
			mData2 = data2;
		}

		public override void Dispose()
		{
		}
	}

	public delegate void RouteEventCallback(RouteEvent re);

	public delegate void RouteTravelingEventCallback(RouteEvent re, Sim.WalkStyle style);

	public delegate bool RouteEventObstaclesEncounteredCallback(ref List<ObjectGuid> obstacles, bool bForceReplan);

	private const int kMaxActionCount = 30;

	public const float kDestMovedTooFar = 0.175f;

	private const int kMaxWaterEntries = 10;

	private static bool mbLogFailures;

	private static ulong mnNumDoRouteCalls;

	private static ulong mnNumDoRouteFailures;

	private static ulong mnNumMidRouteCancellations;

	private int mNumWaterEntriesThisRoute;

	protected ObjectGuid mRoutingParentGuid;

	protected List<RouteAction> mRouteActions = new List<RouteAction>();

	protected RouteAction mPreviousRouteAction;

	public static PrePlanProfileDelegate sPrePlanProfileCallback;

	public static PostPlanProfileDelegate sPostPlanProfileCallback;

	public override Type BaseType => typeof(RoutingComponent);

	public virtual bool IsRouting => mRouteActions.Count > 0;

	public IGameObject RoutingParent
	{
		get
		{
			return GameObject.GetObject(mRoutingParentGuid);
		}
		set
		{
			if (value != null)
			{
				mRoutingParentGuid = value.ObjectId;
			}
			else
			{
				mRoutingParentGuid = ObjectGuid.InvalidObjectGuid;
			}
		}
	}

	public event RouteActionsFinishedDelegate OnRouteActionsFinished;

	public event RouteEventCallback OnRoutingEvent;

	private event RouteTravelingEventCallback mOnRoutingTravellingEvent;

	public event RouteEventObstaclesEncounteredCallback OnRoutingObstaclesEncounteredEvent;

	public static void LogFailure(GameObject routingObject, RouteAction.FailureExplanation explanation, RoutePlanResult planResult, string errorText)
	{
		mnNumDoRouteFailures++;
		if (!mbLogFailures)
		{
			return;
		}
		if (routingObject.LotCurrent != null)
		{
			_ = routingObject.LotCurrent.Address;
		}
		if (routingObject is Sim { CurrentInteraction: var currentInteraction } sim)
		{
			InteractionInstance nextInteraction = sim.InteractionQueue.GetNextInteraction();
			if (currentInteraction != null && currentInteraction.Target != null && currentInteraction.Target.LotCurrent != null)
			{
				_ = currentInteraction.Target.LotCurrent.Address;
			}
			if (nextInteraction != null && nextInteraction.Target != null && nextInteraction.Target.LotCurrent != null)
			{
				_ = nextInteraction.Target.LotCurrent.Address;
			}
		}
	}

	public static void LogCancellation(GameObject routingObject, ExitReason exitReasons, string errorText)
	{
		mnNumMidRouteCancellations++;
		if (!mbLogFailures)
		{
			return;
		}
		if (routingObject != null && routingObject.LotCurrent != null)
		{
			_ = routingObject.LotCurrent.Address;
		}
		if (routingObject is Sim { CurrentInteraction: var currentInteraction } sim)
		{
			InteractionInstance nextInteraction = sim.InteractionQueue.GetNextInteraction();
			if (currentInteraction != null && currentInteraction.Target != null && currentInteraction.Target.LotCurrent != null)
			{
				_ = currentInteraction.Target.LotCurrent.Address;
			}
			if (nextInteraction != null && nextInteraction.Target != null && nextInteraction.Target.LotCurrent != null)
			{
				_ = nextInteraction.Target.LotCurrent.Address;
			}
		}
	}

	public static void LogTotals()
	{
		_ = mbLogFailures;
	}

	public static void Startup()
	{
		SimRoutingComponent.SimStartup();
		CarRoutingComponent.CarStartup();
		if (EATrace.ShouldLog(LogLevel.kDebug, "RoutingFailures"))
		{
			mbLogFailures = true;
		}
	}

	public static void Shutdown()
	{
		LogTotals();
		SimRoutingComponent.SimShutdown();
		CarRoutingComponent.CarShutdown();
	}

	public RoutingComponent()
	{
	}

	public RoutingComponent(GameObject o)
		: base(o)
	{
	}

	public override void OnReset()
	{
		mNumWaterEntriesThisRoute = 0;
		if (mRouteActions.Count > 0)
		{
			mRouteActions[0]?.OnReset();
			mRouteActions.Clear();
		}
		mPreviousRouteAction = null;
		Route.ResetSteering(Owner.ObjectId);
		if (RoutingParent != null && RoutingParent is IBoat)
		{
			UpdateDynamicFootprint(RoutingParent as GameObject, bEnable: false);
		}
		else
		{
			UpdateDynamicFootprint(Owner, bEnable: false);
		}
		if (Owner is Sim sim)
		{
			sim.RestoreUsedHoverboard();
		}
		base.OnReset();
	}

	public bool GetDestination(out Vector3 dest)
	{
		if (GetBottomMostRouteAction() is FollowRouteAction { RouteToBeFollowed: not null } followRouteAction)
		{
			return followRouteAction.RouteToBeFollowed.GetDestPoint(out dest);
		}
		dest = Owner.Position;
		return false;
	}

	public Lot GetDestinationLot()
	{
		if (GetDestination(out var dest))
		{
			return LotManager.GetLotAtPoint(dest);
		}
		return null;
	}

	public float GetDistanceRemainingOnRoute()
	{
		if (GetBottomMostRouteAction() is FollowRouteAction { RouteToBeFollowed: not null } followRouteAction)
		{
			return followRouteAction.RouteToBeFollowed.GetDistanceRemaining();
		}
		return 0f;
	}

	private RouteAction GetBottomMostRouteAction()
	{
		int count = mRouteActions.Count;
		if (count > 0)
		{
			return mRouteActions[count - 1];
		}
		return null;
	}

	public Route GetCurrentRoute()
	{
		if (GetBottomMostRouteAction() is FollowRouteAction followRouteAction)
		{
			return followRouteAction.RouteToBeFollowed;
		}
		return null;
	}

	public void SimulateRoutingEvent(RouteEvent.tEventType type, Vector3 eventPos, Vector3 eventSrc, Vector3 eventDir, float distTraveled, float distRemaining, ObjectGuid objId, uint data, uint data2)
	{
		RouteEventScriptSimulated ress = new RouteEventScriptSimulated(type, eventPos, eventSrc, eventDir, distTraveled, distRemaining, objId, data, data2);
		SimulateRoutingEvent(ress);
	}

	public void SimulateRoutingEvent(RouteEventScriptSimulated ress)
	{
		RoutingDelegate(ress);
	}

	public abstract Route CreateRoute();

	protected virtual void OnAboutToStartFollowingRoute(Route r)
	{
	}

	public static bool PlannedRouteHasNonBoatSubpath(Route r)
	{
		if (r != null && r.PlanResult.Succeeded())
		{
			for (uint num = 0u; num < r.GetNumPaths(); num++)
			{
				if (r.GetPathData(num).PathType != PathType.BoatPath)
				{
					return true;
				}
			}
		}
		return false;
	}

	public void UpdateDynamicFootprint(GameObject owner, bool bEnable)
	{
		if (owner is Sim sim)
		{
			if (bEnable)
			{
				sim.SimRoutingComponent.EnableDynamicFootprint();
			}
			else
			{
				sim.SimRoutingComponent.DisableDynamicFootprint();
			}
			List<GameObject> slaveObjs = null;
			bool bSlavesRoute = false;
			if (!sim.Posture.HasSlaveRouteObjects(out slaveObjs, out bSlavesRoute) || !bSlavesRoute)
			{
				return;
			}
			{
				foreach (GameObject item in slaveObjs)
				{
					if (item is Sim { SimRoutingComponent: { } } sim2)
					{
						if (bEnable)
						{
							sim2.SimRoutingComponent.EnableDynamicFootprint();
						}
						else
						{
							sim2.SimRoutingComponent.DisableDynamicFootprint();
						}
					}
				}
				return;
			}
		}
		if (owner.RoutingComponent is BoatRoutingComponent boatRoutingComponent)
		{
			if (bEnable)
			{
				boatRoutingComponent.EnableDynamicFootprint();
			}
			else
			{
				boatRoutingComponent.DisableDynamicFootprint();
			}
		}
	}

	public virtual bool DoRoute(Route r)
	{
		Sim sim = Owner as Sim;
		if (!r.ExecutionFromNonSimTaskIsSafe && sim != null && Simulator.CurrentTask != Owner.ObjectId)
		{
			Simulator.CurrentTask.ObjectFromId<GameObject>();
			return false;
		}
		IBoat boat = Owner as IBoat;
		if (RoutingParent != null)
		{
			if (!(RoutingParent is IBoat) || (r.GetOption2(Route.RouteOption2.EndAsBoat) && (!r.PlanResult.Succeeded() || !PlannedRouteHasNonBoatSubpath(r))))
			{
				return RoutingParent.RoutingComponent.DoRoute(r);
			}
		}
		else if (boat != null && r.PlanResult.Succeeded() && (!r.GetOption2(Route.RouteOption2.EndAsBoat) || PlannedRouteHasNonBoatSubpath(r)))
		{
			Sim driver = boat.GetDriver();
			if (driver != null)
			{
				return driver.RoutingComponent.DoRoute(r);
			}
		}
		mRouteActions.Clear();
		bool flag = true;
		try
		{
			RouteAction.FailureExplanation failureExplanation = RouteAction.FailureExplanation.None;
			mnNumDoRouteCalls++;
			if (r.PlanResult.Succeeded())
			{
				OnAboutToStartFollowingRoute(r);
				if (r.PlanResult.Succeeded())
				{
					PushActionsForRoute(r, r);
					if (sim != null)
					{
						sim.PushBackpackPostureIfNecessary();
						sim.PushCanePostureIfNecessary();
						sim.PushJetpackPostureIfNecessary();
					}
				}
				else
				{
					flag = false;
				}
			}
			else
			{
				flag = false;
			}
			if (!flag)
			{
				failureExplanation |= RouteAction.FailureExplanation.InitialPlanFailure;
				LogFailure(Owner, RouteAction.FailureExplanation.InitialPlanFailure, r.PlanResult, "Initial Path Plan Failure (WILL NOT play route fail)");
				r.SetRouteActionResult(2u);
				return false;
			}
			if (RoutingParent != null && RoutingParent is IBoat)
			{
				UpdateDynamicFootprint(RoutingParent as GameObject, bEnable: false);
			}
			else
			{
				UpdateDynamicFootprint(Owner, bEnable: false);
			}
			bool flag2 = true;
			bool isOutside = Owner.IsOutside;
			mNumWaterEntriesThisRoute = 0;
			while (mRouteActions.Count != 0)
			{
				if (mRouteActions.Count > 30)
				{
					flag2 = false;
					mRouteActions.Clear();
					break;
				}
				if (mRouteActions[0] is GetInBoatRouteAction)
				{
					mNumWaterEntriesThisRoute++;
					if (mNumWaterEntriesThisRoute > 10)
					{
						if (sim != null)
						{
							sim.SetToResetAndSendHome();
						}
						else
						{
							Owner.SetObjectToReset();
						}
						return false;
					}
				}
				if (sim != null && sim.IsOutside)
				{
					sim.PushHoverboardPostureIfNecessary();
				}
				RouteAction.ActionResult actionResult = mRouteActions[0].PerformAction();
				if (mRouteActions[0].ForciblyReplanned && actionResult == RouteAction.ActionResult.ContinueAndPopPath)
				{
					actionResult = RouteAction.ActionResult.ContinueAndFollowPath;
				}
				if (mRouteActions.Count == 0)
				{
					failureExplanation |= RouteAction.FailureExplanation.InternalPlanFailure;
					flag2 = false;
					if (mPreviousRouteAction != null)
					{
					}
					break;
				}
				mPreviousRouteAction = mRouteActions[0];
				if (actionResult == RouteAction.ActionResult.Continue || actionResult == RouteAction.ActionResult.ContinueAndPopPath || actionResult == RouteAction.ActionResult.ContinueAndPopPathAndReplan || actionResult == RouteAction.ActionResult.ContinueAndPopPathAndRestart || actionResult == RouteAction.ActionResult.ContinueAndFollowPath)
				{
					mRouteActions.RemoveAt(0);
					bool flag3 = r.GetNumPaths() > 1 || r.IsLoop();
					if (actionResult != RouteAction.ActionResult.ContinueAndPopPath || !flag3)
					{
						switch (actionResult)
						{
						case RouteAction.ActionResult.ContinueAndPopPathAndReplan:
						case RouteAction.ActionResult.ContinueAndPopPathAndRestart:
							break;
						case RouteAction.ActionResult.ContinueAndFollowPath:
							if (r.GetNumPaths() != 0)
							{
								if (r.PlanResult.Succeeded())
								{
									PushActionsForRoute(r, r);
									continue;
								}
								failureExplanation |= RouteAction.FailureExplanation.InternalPlanFailure;
								flag2 = false;
								mRouteActions.Clear();
							}
							continue;
						default:
							continue;
						}
					}
					if (flag3)
					{
						r.PopPath();
					}
					if (actionResult == RouteAction.ActionResult.ContinueAndPopPathAndReplan)
					{
						Vector3 outPosition = default;
						if (RoutingParent != null && RoutingParent is IBoat)
						{
							outPosition = RoutingParent.PositionOnFloor;
						}
						else if (Owner != null)
						{
							outPosition = ((sim == null || !(sim.Posture is SwimmingInPool)) ? Owner.PositionOnFloor : Owner.Position);
						}
						else
						{
							r.GetPathStartPoint(0u, ref outPosition);
						}
						r.ReplanFromPoint(outPosition);
					}
					if (actionResult == RouteAction.ActionResult.ContinueAndPopPathAndRestart)
					{
						Vector3 outPosition2 = default;
						if (Owner != null)
						{
							outPosition2 = Owner.PositionOnFloor;
						}
						else
						{
							r.GetPathStartPoint(0u, ref outPosition2);
						}
						r.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
						r.SetOption(Route.RouteOption.EnableSubwayPlanning, value: false);
						r.SetOption2(Route.RouteOption2.EnableHoverTrainPlanning, value: false);
						r.ReplanFromPoint(outPosition2);
						failureExplanation |= RouteAction.FailureExplanation.CancelledByScript;
						flag2 = false;
						mRouteActions.Clear();
					}
					else if (r.PlanResult.Succeeded())
					{
						PushActionsForRoute(r, r);
					}
					else
					{
						failureExplanation |= RouteAction.FailureExplanation.ReplanFailure;
						flag2 = false;
						mRouteActions.Clear();
					}
				}
				else
				{
					failureExplanation |= mPreviousRouteAction.FailureExplanations;
					flag2 = false;
					mRouteActions.Clear();
				}
			}
			mRouteActions.Clear();
			r.SetRouteActionResult((uint)failureExplanation);
			if (!flag2)
			{
				if (mPreviousRouteAction == null)
				{
					LogFailure(Owner, failureExplanation, r.PlanResult, "(Null mPreviousRouteAction failure)");
				}
				else
				{
					LogFailure(Owner, failureExplanation, r.PlanResult, "(failure in " + mPreviousRouteAction.ToString() + ")");
				}
			}
			if (RoutingParent != null && RoutingParent is IBoat)
			{
				UpdateDynamicFootprint(RoutingParent as GameObject, bEnable: true);
			}
			else
			{
				UpdateDynamicFootprint(Owner, bEnable: true);
			}
			flag = flag2 && r == r && r.PlanResult.Succeeded();
			mPreviousRouteAction = null;
			if (OnRouteActionsFinished != null)
			{
				OnRouteActionsFinished(Owner, flag);
			}
			if (SeasonsManager.Enabled && flag && isOutside && sim != null && sim.IsHuman && sim.SimDescription.ChildOrAbove && !sim.IsOutside && sim.CurrentOutfitCategory == OutfitCategories.Outerwear)
			{
				sim.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.RemovingOuterwear);
			}
			if (sim != null && sim.Posture is SwimmingInPool { UsedShortEntryAnimation: not false } swimmingInPool)
			{
				swimmingInPool.UsedShortEntryAnimation = false;
				if (sim.SimDescription.IsMatureMermaid)
				{
					OccultMermaid.PutOnTailWithSpin(sim.SimDescription);
				}
			}
		}
		catch (ResetException)
		{
			flag = false;
			if (mRouteActions.Count > 0)
			{
				mRouteActions[0]?.OnReset();
			}
			mRouteActions.Clear();
			throw;
		}
		catch (Exception)
		{
			flag = false;
			throw;
		}
		finally
		{
			mRouteActions.Clear();
			sim?.RestoreUsedHoverboard();
		}
		return flag;
	}

	public bool SubstitutePathsFromRoute(Route r)
	{
		if (mRouteActions.Count > 0 && mRouteActions[0] is FollowRouteAction followRouteAction)
		{
			return followRouteAction.SubstitutePathsFromRoute(r);
		}
		return false;
	}

	private void PushActionsForRoute(Route r, Route processedPath)
	{
		RouteAction routeActionForSubPath = GetRouteActionForSubPath(r, 0u, processedPath);
		_ = Owner;
		if (routeActionForSubPath != null)
		{
			InsertRouteActionNext(routeActionForSubPath);
		}
	}

	protected bool IsSlaveRoute(Sim masterRoutingSim, ref List<GameObject> slaveObjects, ref bool bSlavesRoute, Route processedPath)
	{
		if (masterRoutingSim != null)
		{
			List<GameObject> slaveObjs = null;
			if (masterRoutingSim.Posture.HasSlaveRouteObjects(out slaveObjs, out bSlavesRoute))
			{
				foreach (GameObject item in slaveObjs)
				{
					slaveObjects.Add(item);
					processedPath?.AddObjectToIgnoreForRoute(item.ObjectId);
				}
				return true;
			}
			if (masterRoutingSim.CarryingChildPosture != null && masterRoutingSim.CarryingChildPosture.Stroller != null)
			{
				slaveObjects.Add(masterRoutingSim.CarryingChildPosture.Stroller);
				if (processedPath != null)
				{
					processedPath.AddObjectToIgnoreForRoute(masterRoutingSim.CarryingChildPosture.Stroller.ObjectId);
					processedPath.AddObjectToIgnoreForRoute(masterRoutingSim.CarryingChildPosture.Child.ObjectId);
				}
				bSlavesRoute = true;
				return true;
			}
			if (masterRoutingSim.CurrentInteraction is Sim.GoForWalkWithDog { ReadyForSlaveRoute: not false } goForWalkWithDog)
			{
				slaveObjects.Add(goForWalkWithDog.Target);
				processedPath?.AddObjectToIgnoreForRoute(goForWalkWithDog.Target.ObjectId);
				bSlavesRoute = true;
				return true;
			}
		}
		return false;
	}

	public RouteAction GetRouteActionForSubPath(Route r, uint subPathIndex, Route processedPath)
	{
		if (subPathIndex >= processedPath.GetNumPaths())
		{
			return null;
		}
		PathData pathData = processedPath.GetPathData(subPathIndex);
		if (Owner is Sim sim)
		{
			List<GameObject> slaveObjects = new List<GameObject>();
			bool bSlavesRoute = false;
			bool flag = IsSlaveRoute(sim, ref slaveObjects, ref bSlavesRoute, processedPath);
			sim.SimRoutingComponent.UpdateWalkStyle();
			SimWalkStyleRules simWalkStyleRules = new SimWalkStyleRules(sim);
			Sim.WalkStyle adjustedWalkStyleForRoute = simWalkStyleRules.GetAdjustedWalkStyleForRoute(processedPath);
			bool flag2 = pathData.PathType == PathType.kStrollerPath && SimWalkStyleRules.CanUseStrollerForRequestedWalkStyle(sim.SimRoutingComponent.SimWalkStyle);
			if (flag2)
			{
				flag2 = SimWalkStyleRules.IsWalking(adjustedWalkStyleForRoute);
			}
			if (!flag2 && sim.SimRoutingComponent.UsingStroller)
			{
				return new GetOutOfStrollerRouteAction(sim, processedPath);
			}
			if (sim.Posture is Ocean.PondAndOceanRoutingPosture { WalkStyleToUse: var walkStyleToUse })
			{
				switch (walkStyleToUse)
				{
				case Sim.WalkStyle.Wade:
					if (pathData.PathType != PathType.WadePath && pathData.PathType != PathType.OceanPath && pathData.PathType != PathType.PortalPath)
					{
						return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
					}
					break;
				case Sim.WalkStyle.Run:
				case Sim.WalkStyle.IceSkate:
				case Sim.WalkStyle.IceSkateSlow:
				case Sim.WalkStyle.IceSkateSlowPostStumble:
				case Sim.WalkStyle.IceSkateSlowPostStumble2:
				case Sim.WalkStyle.CautiousWalkPond:
					if (pathData.PathType != PathType.FrozenPondPath)
					{
						return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
					}
					break;
				}
			}
			if (Umbrella.ShouldPutAwayUmbrella(sim, pathData.PathType, adjustedWalkStyleForRoute))
			{
				return new Umbrella.PutAwayUmbrellaRouteAction(sim, processedPath);
			}
			switch (pathData.PathType)
			{
			case PathType.SimPath:
			case PathType.HorseLanePath:
				if (processedPath.GetDistanceRemaining() > 1.5f && Umbrella.ShouldStartUsingUmbrella(sim, adjustedWalkStyleForRoute))
				{
					return new Umbrella.PullOutUmbrellaRouteAction(sim, processedPath);
				}
				if (mPreviousRouteAction != null && mPreviousRouteAction is Ocean.FollowOceanPathAction)
				{
					return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
				}
				if (!flag)
				{
					return new FollowSubPathRouteAction(Owner, processedPath);
				}
				return new FollowSubPathRouteAction(Owner, processedPath, slaveObjects, bSlavesRoute);
			case PathType.OceanPath:
				return new Ocean.FollowOceanPathAction(sim, processedPath);
			case PathType.WadePath:
				return new Ocean.StartWadingRouteAction(sim, processedPath);
			case PathType.FrozenPondPath:
				return new PondManager.StartRoutingOnPondRouteAction(sim, processedPath);
			case PathType.kStrollerPath:
				if (flag2 && sim.CarryingChildPosture != null)
				{
					if (sim.CarryingChildPosture.Stroller != null)
					{
						return new FollowSubPathRouteAction(sim, processedPath, slaveObjects, bSlavesRoute);
					}
					Stroller stroller = Stroller.GetStroller(sim, LotManager.GetLotAtPoint(r.GetCurrentStartPoint()));
					if (stroller != null)
					{
						processedPath.AddObjectToIgnoreForRoute(stroller.ObjectId);
						return new GetInStrollerRouteAction(Owner as Sim, processedPath);
					}
				}
				return new FollowSubPathRouteAction(Owner, processedPath);
			case PathType.VehiclePath:
				return new GetInVehicleRouteAction(Owner as Sim, processedPath);
			case PathType.BoatPath:
				if (sim.Posture is SittingInBoat { Container: IBoat container })
				{
					if (container.IsSlaveRoute(ref slaveObjects, ref bSlavesRoute, processedPath))
					{
						return new BoatFollowSubPathRouteAction(container as GameObject, processedPath, slaveObjects, bSlavesRoute);
					}
					return new BoatFollowSubPathRouteAction(container as GameObject, processedPath);
				}
				return new GetInBoatRouteAction(Owner as Sim, processedPath);
			case PathType.kUFOPath:
				return new GetInUFORouteAction(Owner as Sim, processedPath);
			case PathType.PortalPath:
			{
				GameObject gameObject2 = GameObject.GetObject(pathData.ObjectId);
				if (gameObject2 == null || gameObject2.PortalComponent == null)
				{
					break;
				}
				if (gameObject2.PortalComponent.GetPortalObjectType() == PortalObjectType.RouteThroughPortalObject)
				{
					if (!flag)
					{
						return new PortalRouteThroughAction(Owner as Sim, processedPath, gameObject2, pathData.PortalStartPos);
					}
					return new PortalRouteThroughAction(Owner as Sim, processedPath, gameObject2, pathData.PortalStartPos, slaveObjects, bSlavesRoute);
				}
				return new PortalAnimateThroughAction(Owner as Sim, processedPath, gameObject2, pathData.PortalStartPos);
			}
			case PathType.PortalTraversalPath:
			{
				bool preferredLaneSelected = mPreviousRouteAction is PortalRouteThroughAction portalRouteThroughAction && portalRouteThroughAction.PreferredLaneSelected;
				GameObject gameObject = GameObject.GetObject(pathData.ObjectId);
				if (gameObject != null && gameObject.PortalComponent != null)
				{
					if (!flag)
					{
						return new PortalTraversalAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos, preferredLaneSelected);
					}
					return new PortalTraversalAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos, preferredLaneSelected, slaveObjects, bSlavesRoute);
				}
				break;
			}
			case PathType.ElevatedTrainPath:
				return new GetInHoverTrainRouteAction(Owner as Sim, processedPath, pathData.ObjectId);
			}
		}
		else
		{
			if (Owner is IBoat)
			{
				IBoat boat = Owner as IBoat;
				List<GameObject> slaveRiders = new List<GameObject>();
				bool bSlavesRoute2 = false;
				if (boat.IsSlaveRoute(ref slaveRiders, ref bSlavesRoute2, processedPath))
				{
					return new BoatFollowSubPathRouteAction(Owner, processedPath, slaveRiders, bSlavesRoute2);
				}
				return new BoatFollowSubPathRouteAction(Owner, processedPath);
			}
			if (Owner is Vehicle)
			{
				_ = Owner;
				switch (pathData.PathType)
				{
				case PathType.SimPath:
					return new VehicleFollowSubPathRouteAction(Owner, processedPath);
				case PathType.VehiclePath:
					return new VehicleFollowSubPathRouteAction(Owner, processedPath);
				case PathType.BoatPath:
					return new BoatFollowSubPathRouteAction(Owner, processedPath);
				case PathType.PortalPath:
					return new VehicleFollowSubPathRouteAction(Owner, processedPath);
				case PathType.HorseLanePath:
					return new VehicleFollowSubPathRouteAction(Owner, processedPath);
				}
			}
			else if (Owner is ILargeBird || Owner is MarineLifeBase)
			{
				return new FollowSubPathRouteAction(Owner, processedPath);
			}
		}
		return null;
	}

	public RouteAction GetCurrentRouteAction()
	{
		if (mRouteActions.Count > 0)
		{
			return mRouteActions[0];
		}
		return null;
	}

	public RouteAction GetPreviousRouteAction()
	{
		return mPreviousRouteAction;
	}

	public RouteAction GetRouteActionBefore(RouteAction routeAction)
	{
		int num = mRouteActions.IndexOf(routeAction);
		if (num >= 1 && num < mRouteActions.Count)
		{
			return mRouteActions[num - 1];
		}
		return null;
	}

	public RouteAction GetRouteActionAfter(RouteAction routeAction)
	{
		int num = mRouteActions.IndexOf(routeAction);
		if (num >= 0 && num < mRouteActions.Count - 1)
		{
			return mRouteActions[num + 1];
		}
		return null;
	}

	public void InsertRouteActionAfter(RouteAction routeActionToInsertAfter, RouteAction routeActionToInsert)
	{
		int num = mRouteActions.IndexOf(routeActionToInsertAfter);
		if (num >= 0 && num < mRouteActions.Count)
		{
			InsertRouteActionAtIndex(num + 1, routeActionToInsert);
		}
	}

	public void InsertRouteActionNext(RouteAction routeAction)
	{
		if (mRouteActions.Count > 0)
		{
			InsertRouteActionAtIndex(1, routeAction);
		}
		else
		{
			InsertRouteActionAtIndex(0, routeAction);
		}
	}

	public bool ContainsRouteAction(RouteAction action)
	{
		if (mRouteActions != null)
		{
			return mRouteActions.Contains(action);
		}
		return false;
	}

	public bool IsCurrentRouteActionOfType<T>() where T : RouteAction
	{
		if (mRouteActions.Count > 0)
		{
			return mRouteActions[0] is T;
		}
		return false;
	}

	public T FindFirstRouteActionOfType<T>() where T : RouteAction
	{
		foreach (RouteAction mRouteAction in mRouteActions)
		{
			if (mRouteAction is T)
			{
				return mRouteAction as T;
			}
		}
		return null;
	}

	private void InsertRouteActionAtIndex(int index, RouteAction routeActionToInsert)
	{
		mRouteActions.Insert(index, routeActionToInsert);
		routeActionToInsert.OnEnqueue();
	}

	protected bool HasTravelingEventCallback(RouteTravelingEventCallback cb)
	{
		bool result = false;
		if (mOnRoutingTravellingEvent != null)
		{
			Delegate[] invocationList = mOnRoutingTravellingEvent.GetInvocationList();
			foreach (Delegate obj in invocationList)
			{
				if (obj == cb)
				{
					result = true;
					break;
				}
			}
		}
		return result;
	}

	public void AddTravellingEventCallback(RouteTravelingEventCallback cb, float interval)
	{
		if (!HasTravelingEventCallback(cb))
		{
			mOnRoutingTravellingEvent = (RouteTravelingEventCallback)Delegate.Combine(mOnRoutingTravellingEvent, cb);
		}
		Route.SetTravellingEventInterval(Owner.ObjectId, interval);
	}

	public void SetAvoidanceFieldRangeScale(float scale)
	{
		Route.SetAvoidanceFieldRangeScale(Owner.ObjectId, scale);
	}

	public void SetAvoidanceFieldSmoothing(float s)
	{
		Route.SetAvoidanceFieldSmoothing(Owner.ObjectId, s);
	}

	public void SetAvoidanceFieldForSnorkeling()
	{
		Route.SetAvoidanceFieldForSnorkeling(Owner.ObjectId);
	}

	public void ResetAvoidanceFieldForSnorkeling()
	{
		Route.ResetAvoidanceFieldForSnorkeling(Owner.ObjectId);
	}

	public void ForcePlayWeatherEffectForTerrainType(WeatherTerrainType weatherTerrainType)
	{
		Route.ForcePlayWeatherEffectForTerrainType(Owner.ObjectId, weatherTerrainType);
	}

	public void SetShouldHandleObstructionsEncountered(bool setOption)
	{
		Route.SetShouldHandleObstructionsEncountered(Owner.ObjectId, setOption);
	}

	public void SetAvoidanceFieldUseAdvancedAvoidance(bool useAdvancedAvoidance)
	{
		Route.SetAvoidanceFieldUseAdvancedAvoidance(Owner.ObjectId, useAdvancedAvoidance);
	}

	public void SetSteeringOption(Route.SteeringOptions steeringOption, bool isOn)
	{
		Route.SetSteeringOption(Owner.ObjectId, steeringOption, isOn);
	}

	public void RemoveTravellingEventCallback(RouteTravelingEventCallback cb)
	{
		if (HasTravelingEventCallback(cb))
		{
			mOnRoutingTravellingEvent = (RouteTravelingEventCallback)Delegate.Remove(mOnRoutingTravellingEvent, cb);
			if (mOnRoutingTravellingEvent == null || mOnRoutingTravellingEvent.GetInvocationList().Length == 0)
			{
				Route.SetTravellingEventInterval(Owner.ObjectId, 0f);
			}
		}
	}

	public bool RoutingDelegate(RouteEvent re)
	{
		if (OnRoutingEvent != null)
		{
			OnRoutingEvent(re);
		}
		if (mOnRoutingTravellingEvent != null && re != null && re.EventType == RouteEvent.tEventType.EventTravelling && mRouteActions.Count > 0)
		{
			RouteAction routeAction = mRouteActions[0];
			mOnRoutingTravellingEvent(re, (routeAction as FollowRouteAction)?.mWalkStyle ?? Sim.WalkStyle.AutoSelect);
		}
		return true;
	}

	public bool RoutingEncounteredObstaclesDelegate(ref List<ObjectGuid> obstacles, bool bForceReplan)
	{
		if (OnRoutingObstaclesEncounteredEvent != null)
		{
			return OnRoutingObstaclesEncounteredEvent(ref obstacles, bForceReplan);
		}
		return false;
	}

	private void ForceRouteReplan(bool load)
	{
		if (mRouteActions.Count <= 0)
		{
			return;
		}
		FollowRouteAction followRouteAction = null;
		int num = -1;
		for (int i = 0; i < mRouteActions.Count; i++)
		{
			followRouteAction = mRouteActions[i] as FollowRouteAction;
			if (followRouteAction != null)
			{
				num = i;
				break;
			}
		}
		if (num >= 0 && followRouteAction != null)
		{
			if (followRouteAction.RouteToBeFollowed != null && !followRouteAction.RouteToBeFollowed.ReplanAllowed && !load && Owner is Sim sim)
			{
				sim.AddExitReason(ExitReason.Replan);
				return;
			}
			if (num < mRouteActions.Count - 1)
			{
				mRouteActions.RemoveRange(num + 1, mRouteActions.Count - (num + 1));
			}
			followRouteAction.ForceReplan(load);
		}
		if (!load)
		{
			return;
		}
		List<RouteAction> list = new List<RouteAction>(mRouteActions);
		foreach (RouteAction item in list)
		{
			item?.OnLoad();
		}
	}

	public void ClearQueuedActions()
	{
		if (mRouteActions.Count > 1)
		{
			mRouteActions.RemoveRange(1, mRouteActions.Count - 1);
		}
	}

	public void OnBuildBuyExit()
	{
		ForceRouteReplan(load: false);
	}

	public void OnRoutingDataChanged()
	{
		ForceRouteReplan(load: false);
	}

	public static void PostWorldLoad()
	{
		GameObject[] objects = Queries.GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (gameObject.RoutingComponent != null)
			{
				gameObject.RoutingComponent.ForceRouteReplan(load: true);
			}
		}
	}

	public void KillRoute(bool success)
	{
		if (mRouteActions.Count > 0 && mRouteActions[0] is FollowRouteAction followRouteAction)
		{
			if (success)
			{
				followRouteAction.Kill(FollowRouteAction.KillType.Success, StopMode.kStop_Hard);
			}
			else
			{
				followRouteAction.Kill(FollowRouteAction.KillType.Cancel, StopMode.kStop_Hard);
			}
		}
	}

	public bool RouteToSlot(IGameObject destObj, Slot slotName)
	{
		return RouteToSlot(destObj, slotName, ignorePetFacingTest: false);
	}

	public bool RouteToSlot(IGameObject destObj, Slot slotName, bool ignorePetFacingTest)
	{
		return RouteToSlot(destObj, slotName, ignorePetFacingTest, ObjectGuid.InvalidObjectGuid);
	}

	public bool RouteToSlot(IGameObject destObj, Slot slotName, bool ignorePetFacingTest, ObjectGuid objectToIgnoreForRoute)
	{
		Route route = CreateRoute();
		route.SetOption(Route.RouteOption.IgnoreFaceToDestinationTestForPets, ignorePetFacingTest);
		if (objectToIgnoreForRoute != ObjectGuid.InvalidObjectGuid)
		{
			route.AddObjectToIgnoreForRoute(objectToIgnoreForRoute);
		}
		route.PlanToSlot(destObj, slotName);
		return DoRoute(route);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames)
	{
		int chosenSlotIndex;
		return RouteToSlot(destObj, slotNames, out chosenSlotIndex);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, bool ignorePetFacingTest)
	{
		int chosenSlotIndex;
		return RouteToSlot(destObj, slotNames, out chosenSlotIndex, ignorePetFacingTest);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, out int chosenSlotIndex)
	{
		return RouteToSlot(destObj, slotNames, Slot.None, out chosenSlotIndex);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, out int chosenSlotIndex, bool ignorePetFacingTest)
	{
		return RouteToSlot(destObj, slotNames, Slot.None, out chosenSlotIndex, ignorePetFacingTest);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, Slot preferredSlot, out int chosenSlotIndex)
	{
		return RouteToSlot(destObj, slotNames, preferredSlot, out chosenSlotIndex, ignorePetFacingTest: false);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, Slot preferredSlot, out int chosenSlotIndex, bool ignorePetFacingTest)
	{
		return RouteToSlot(destObj, slotNames, preferredSlot, out chosenSlotIndex, ignorePetFacingTest, ObjectGuid.InvalidObjectGuid);
	}

	public bool RouteToSlot(IGameObject destObj, Slot[] slotNames, Slot preferredSlot, out int chosenSlotIndex, bool ignorePetFacingTest, ObjectGuid objectToIgnoreForRoute)
	{
		Route route = CreateRoute();
		route.SetOption(Route.RouteOption.IgnoreFaceToDestinationTestForPets, ignorePetFacingTest);
		if (objectToIgnoreForRoute != ObjectGuid.InvalidObjectGuid)
		{
			route.AddObjectToIgnoreForRoute(objectToIgnoreForRoute);
		}
		if (preferredSlot != Slot.None)
		{
			float[] array = Array.CreateInstance(typeof(float), slotNames.Length) as float[];
			for (int i = 0; i < slotNames.Length; i++)
			{
				if (slotNames[i] == preferredSlot)
				{
					array[i] = 1f;
				}
				else
				{
					array[i] = 0f;
				}
			}
			route.PlanToSlot(destObj, slotNames, array);
		}
		else
		{
			route.PlanToSlot(destObj, slotNames);
		}
		bool flag = DoRoute(route);
		Slot mDestSlotNameHash = (Slot)route.PlanResult.mDestSlotNameHash;
		chosenSlotIndex = -1;
		for (int j = 0; j < slotNames.Length; j++)
		{
			if (mDestSlotNameHash == slotNames[j])
			{
				chosenSlotIndex = j;
				break;
			}
		}
		if (flag)
		{
			return chosenSlotIndex >= 0;
		}
		return false;
	}

	public bool RouteToPoint(Vector3 v)
	{
		Route route = CreateRoute();
		route.PlanToPoint(v);
		return DoRoute(route);
	}

	public bool RouteToMatrix(ref Matrix44 mat)
	{
		Route route = CreateRoute();
		route.PlanToMatrix(ref mat);
		return DoRoute(route);
	}

	public bool RouteToObjectRadius(IGameObject destObj, float radius)
	{
		return RouteToObjectRadialRange(destObj, radius, -1f);
	}

	public bool RouteToObjectRadialRange(IGameObject destObj, float minRadius, float maxRadius)
	{
		return RouteToObjectRadialRange(destObj, minRadius, maxRadius, null);
	}

	public bool RouteToObjectRadialRange(IGameObject destObj, float minRadius, float maxRadius, Route.RouteOption[] additionalRouteOptions)
	{
		if (destObj != null)
		{
			Route route = CreateRoute();
			ulong lotId = 0uL;
			if (destObj.LotCurrent != null)
			{
				lotId = destObj.LotCurrent.LotId;
			}
			Vector3 position = destObj.Position;
			route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, value: true);
			route.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, value: false);
			if (additionalRouteOptions != null)
			{
				foreach (Route.RouteOption optionType in additionalRouteOptions)
				{
					route.SetOption(optionType, value: true);
				}
			}
			route.PlanToPointRadialRange(destObj, position, minRadius, maxRadius, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, lotId, new int[1] { destObj.RoomId });
			bool flag = DoRoute(route);
			if (flag && position != destObj.Position)
			{
				if (route.DoRouteFail && mScriptObject is Sim sim)
				{
					sim.PlayRouteFailure(destObj.GetThoughtBalloonThumbnailKey());
				}
				return false;
			}
			return flag;
		}
		return false;
	}

	public bool RouteTurnToFace(Vector3 point)
	{
		return RouteTurnToFace(point, 0uL, 0uL);
	}

	public bool RouteTurnToFace(Vector3 point, ulong routeOptionAddFlags, ulong routeOptionRemoveFlags)
	{
		Route route = CreateRoute();
		while (routeOptionAddFlags != 0)
		{
			ulong num = MathUtils.IsolateLowestBit(routeOptionAddFlags);
			route.SetOption((Route.RouteOption)routeOptionAddFlags, value: true);
			routeOptionAddFlags &= ~num;
		}
		while (routeOptionRemoveFlags != 0)
		{
			ulong num2 = MathUtils.IsolateLowestBit(routeOptionRemoveFlags);
			route.SetOption((Route.RouteOption)routeOptionRemoveFlags, value: false);
			routeOptionRemoveFlags &= ~num2;
		}
		route = PlanRouteTurnToFace(route, point);
		route.SetOption(Route.RouteOption.PushSimsAtDestination, value: false);
		return DoRoute(route);
	}

	public Route CreateRouteTurnToFace(Vector3 target)
	{
		Route retRoute = CreateRoute();
		return PlanRouteTurnToFace(retRoute, target);
	}

	public Route PlanRouteTurnToFace(Route retRoute, Vector3 target)
	{
		Vector3 vector = target - Owner.Position;
		vector.y = 0f;
		Matrix44 destMat = default;
		if (vector.IsSimilarTo(Vector3.Zero))
		{
			destMat = Owner.Transform;
		}
		else
		{
			vector.Normalize();
			destMat.up = Vector4.UnitY;
			destMat.at = vector.V4;
			destMat.pos = Owner.Position.P4;
			destMat.right = Vector4.CrossProduct(destMat.up, destMat.at);
			if (destMat.right.IsSimilarTo(Vector4.Zero))
			{
				destMat.up = Vector4.UnitX;
				destMat.right = Vector4.UnitZ;
			}
			else
			{
				destMat.right.Normalize();
			}
		}
		retRoute.SetOption(Route.RouteOption.PassThroughObjects, value: true);
		retRoute.PlanToMatrix(ref destMat);
		return retRoute;
	}

	public bool RouteToLot(ulong lotId)
	{
		Route route = CreateRoute();
		Lot.PlanToLot(lotId, route);
		return DoRoute(route);
	}

	public bool RouteToPointRadius(Vector3 point, float radius)
	{
		Route route = CreateRoute();
		route.PlanToPointRadius(point, radius);
		return DoRoute(route);
	}

	public bool RouteToPointRadialRange(Vector3 point, float minRadius, float maxRadius)
	{
		Route route = CreateRoute();
		route.PlanToPointRadialRange(point, minRadius, maxRadius);
		return DoRoute(route);
	}

	public bool RouteToDynamicObjectRadius(IGameObject destObj, float radius, RouteCallback callback, params Route.RouteOption[] initRouteOptions)
	{
		return RouteToDynamicObjectRadius(destObj, radius, radius, callback, initRouteOptions);
	}

	public bool RouteToDynamicObjectRadius(IGameObject destObj, float minRadius, float maxRadius, RouteCallback callback, params Route.RouteOption[] initRouteOptions)
	{
		return RouteToDynamicObjectRadiusWithCondition(canFail: true, destObj, minRadius, maxRadius, callback, RouteCallbackConditions.LessThan(3f), initRouteOptions);
	}

	public bool RouteToDynamicObjectRadiusWithCondition(IGameObject destObj, float minRadius, float maxRadius, RouteCallback callback, RouteCallbackCondition condition, params Route.RouteOption[] initRouteOptions)
	{
		return RouteToDynamicObjectRadiusWithCondition(canFail: true, destObj, minRadius, maxRadius, callback, condition, initRouteOptions);
	}

	public bool RouteToDynamicObjectRadiusWithCondition(bool canFail, IGameObject destObj, float minRadius, float maxRadius, RouteCallback callback, RouteCallbackCondition condition, params Route.RouteOption[] initRouteOptions)
	{
		return RouteToDynamicObjectRadiusWithCondition(canFail, destObj, minRadius, maxRadius, callback, condition, RouteCallbackType.TriggerOnce, initRouteOptions);
	}

	public bool RouteToDynamicObjectRadiusWithCondition(bool canFail, IGameObject destObj, float minRadius, float maxRadius, RouteCallback callback, RouteCallbackCondition condition, RouteCallbackType routeCallbackType, params Route.RouteOption[] initRouteOptions)
	{
		Route route = CreateRoute();
		if (initRouteOptions != null)
		{
			foreach (Route.RouteOption optionType in initRouteOptions)
			{
				route.SetOption(optionType, value: true);
			}
		}
		route.DoRouteFail = canFail;
		route.SetOption(Route.RouteOption.MakeDynamicObjectAdjustments, value: true);
		if (callback != null)
		{
			route.RegisterCallback(callback, routeCallbackType, condition);
		}
		route.PlanToPointRadialRange(destObj, destObj.Position, minRadius, maxRadius, Vector3.UnitZ, 360f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, destObj.LotCurrent.LotId, new int[1] { destObj.RoomId });
		bool flag = DoRoute(route);
		if (flag)
		{
			route.SetOption(Route.RouteOption.MakeDynamicObjectAdjustments, value: false);
			route.PlanToPointRadialRange(destObj, destObj.Position, minRadius, maxRadius, Vector3.UnitZ, 360f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, destObj.LotCurrent.LotId, new int[1] { destObj.RoomId });
			flag = DoRoute(route);
		}
		return flag;
	}

	public bool PushSims(Vector3 pos, float radius)
	{
		List<Sim> sims = new List<Sim>(Queries.GetObjects<Sim>(pos, radius));
		return PushSims(sims, SimRoutingComponent.PushSimsAwayDistanceMin, SimRoutingComponent.PushSimsAwayDistanceMax);
	}

	public bool PushSims(List<Sim> sims, bool bWait)
	{
		return PushSimsStatic(Owner as Sim, sims, SimRoutingComponent.PushSimsAwayDistanceMin, SimRoutingComponent.PushSimsAwayDistanceMax, allowPushOutOfConversation: false, bWait);
	}

	public bool PushSims(List<Sim> sims, float minPushAwayDist, float maxPushAwayDist)
	{
		return PushSimsStatic(Owner as Sim, sims, minPushAwayDist, maxPushAwayDist, allowPushOutOfConversation: false, waitForPushes: true);
	}

	public bool PushSims(Vector3 pos, float radius, bool waitForPushes)
	{
		List<Sim> sims = new List<Sim>(Queries.GetObjects<Sim>(pos, radius));
		return PushSimsStatic(Owner as Sim, sims, SimRoutingComponent.PushSimsAwayDistanceMin, SimRoutingComponent.PushSimsAwayDistanceMax, allowPushOutOfConversation: false, waitForPushes);
	}

	public static bool PushSimsStatic(Sim actor, List<Sim> sims, float minPushAwayDist, float maxPushAwayDist, bool allowPushOutOfConversation, bool waitForPushes)
	{
		InteractionPriority priority = actor?.InheritedPriority() ?? default(InteractionPriority);
		return PushSimsStatic(actor, sims, minPushAwayDist, maxPushAwayDist, allowPushOutOfConversation, waitForPushes, priority, bForceAllowPushOutOfInteraction: false);
	}

	public static InteractionInstance GetPushRelevantInteractionForSim(Sim s)
	{
		if (s.InteractionQueue.TransitionInteraction != null)
		{
			return s.InteractionQueue.TransitionInteraction;
		}
		return s.CurrentInteraction;
	}

	public static bool PushSimsStatic(Sim actor, List<Sim> sims, float minPushAwayDist, float maxPushAwayDist, bool allowPushOutOfConversation, bool waitForPushes, InteractionPriority priority, bool bForceAllowPushOutOfInteraction)
	{
		int num = 0;
		List<Sim> list = new List<Sim>(sims);
		if (actor != null)
		{
			list.Remove(actor);
		}
		int count = list.Count;
		RemoveNonPushableSims(actor, list);
		if (!allowPushOutOfConversation)
		{
			int num2 = 0;
			while (num2 < list.Count)
			{
				if (list[num2] == null || list[num2].Conversation != null)
				{
					list.RemoveAt(num2);
				}
				else
				{
					num2++;
				}
			}
		}
		int count2 = list.Count;
		if (count2 > 0)
		{
			foreach (Sim item in list)
			{
				InteractionInstance pushRelevantInteractionForSim = GetPushRelevantInteractionForSim(item);
				SimRoutingComponent.BePushed bePushed = pushRelevantInteractionForSim as SimRoutingComponent.BePushed;
				if (item.IsRouting && bePushed == null)
				{
					if (item.SimRoutingComponent.RequestMidRoutePush(actor, minPushAwayDist, maxPushAwayDist))
					{
						num++;
					}
					continue;
				}
				BePushedCanCancelResult bePushedCanCancelResult = BePushedCanCancelResult.Disallow;
				IBePushedCanCancel bePushedCanCancel = pushRelevantInteractionForSim as IBePushedCanCancel;
				if (pushRelevantInteractionForSim == null)
				{
					bePushedCanCancelResult = BePushedCanCancelResult.Allow;
				}
				else
				{
					if (bePushed != null && bePushed.Pusher == actor)
					{
						num++;
						continue;
					}
					if (bePushedCanCancel != null)
					{
						bePushedCanCancelResult = bePushedCanCancel.CanBePushedCancel(actor);
					}
					else if (bForceAllowPushOutOfInteraction)
					{
						bePushedCanCancelResult = BePushedCanCancelResult.AllowForHigherPriority;
					}
				}
				if (bePushedCanCancelResult == BePushedCanCancelResult.Disallow || !(SimRoutingComponent.BePushed.Singleton.CreateInstance(item, item, priority, isAutonomous: false, cancellableByPlayer: false) is SimRoutingComponent.BePushed bePushed2))
				{
					continue;
				}
				bePushed2.Pusher = actor;
				bePushed2.Hidden = true;
				bePushed2.PushAwayDistanceMin = minPushAwayDist;
				bePushed2.PushAwayDistanceMax = maxPushAwayDist;
				switch (bePushedCanCancelResult)
				{
				case BePushedCanCancelResult.Allow:
					item.InteractionQueue.AddNext(bePushed2);
					num++;
					break;
				case BePushedCanCancelResult.AllowForHigherPriority:
					if (item.InteractionQueue.AddNextIfPossible(bePushed2) && item.HasExitReason(ExitReason.HigherPriorityNext))
					{
						num++;
					}
					break;
				}
			}
			if (waitForPushes)
			{
				actor?.LoopIdle();
				float num3 = SimRoutingComponent.TotalSimMinutesToWaitForSimsToBePushed;
				uint num4 = 10u;
				bool flag = false;
				do
				{
					for (int i = 0; i < list.Count; i++)
					{
						Sim sim = list[i];
						if (sim.HasBeenDestroyed || (!sim.InteractionQueue.HasInteractionOfType(SimRoutingComponent.BePushed.Singleton) && !sim.SimRoutingComponent.IsInvolvedInPush))
						{
							list.RemoveAt(i);
						}
						else
						{
							i++;
						}
					}
					flag = list.Count == 0 || num3 < 0f;
					if (flag)
					{
						continue;
					}
					DateAndTime previousDateAndTime = SimClock.CurrentTime();
					if (actor != null)
					{
						actor.WaitForExitReason(SimClock.ConvertFromTicks(num4, TimeUnit.Minutes), ExitReason.Canceled | ExitReason.TimedOut);
						if (actor.HasExitReason(ExitReason.Canceled))
						{
							flag = true;
						}
					}
					else
					{
						Simulator.Sleep(num4);
					}
					num3 -= SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime);
				}
				while (!flag);
			}
		}
		bool flag2 = true;
		if (actor != null)
		{
			flag2 &= !actor.HasExitReason(ExitReason.Canceled | ExitReason.TimedOut);
		}
		return flag2 & (num == count);
	}

	public static bool PushSimsOutOfRectStatic(Sim actor, List<Sim> exceptions, ref Vector3 v0, ref Vector3 v1)
	{
		return PushSimsOutOfRectStatic(actor, exceptions, ref v0, ref v1, allowPushOutOfConversation: false, default);
	}

	public static bool PushSimsOutOfRectStatic(Sim actor, List<Sim> exceptions, ref Vector3 v0, ref Vector3 v1, bool allowPushOutOfConversation, InteractionPriority priority)
	{
		Vector3 center = (v0 + v1) / 2f;
		Vector3 vector = v1 - v0;
		vector.y = 0f;
		float num = vector.Length() / 2f;
		List<Sim> list = new List<Sim>(Queries.GetObjects<Sim>(center, num));
		if (exceptions != null)
		{
			foreach (Sim exception in exceptions)
			{
				list.Remove(exception);
			}
		}
		int num2 = 0;
		while (num2 < list.Count)
		{
			Sim sim = list[num2];
			if (sim.Position.x < v0.x || sim.Position.x > v1.x || sim.Position.z < v0.z || sim.Position.z > v1.z)
			{
				list.RemoveAt(num2);
			}
			else
			{
				num2++;
			}
		}
		return PushSimsStatic(actor, list, num + 0.5f, 2f * num + 1f, allowPushOutOfConversation, waitForPushes: true, priority, bForceAllowPushOutOfInteraction: false);
	}

	public static bool IsSimPushable(Sim pushingSim, Sim pushedSim)
	{
		SimRoutingComponent.BePushed bePushed = pushedSim.CurrentInteraction as SimRoutingComponent.BePushed;
		if (bePushed != null && bePushed.Pusher == pushingSim)
		{
			return true;
		}
		if (bePushed == null && pushedSim.SimDescription.ToddlerOrAbove && pushedSim.SimRoutingComponent.CanBePushed)
		{
			return true;
		}
		return false;
	}

	public static void RemoveNonPushableSims(Sim actor, List<Sim> sims)
	{
		int num = 0;
		while (num < sims.Count)
		{
			Sim pushedSim = sims[num];
			if (!IsSimPushable(actor, pushedSim))
			{
				sims.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
	}

	public List<Sim> GetPushableSimsAtPos(Vector3 pos, float radius)
	{
		List<Sim> list = new List<Sim>(Queries.GetObjects<Sim>(pos, radius));
		list.Remove(Owner as Sim);
		RemoveNonPushableSims(Owner as Sim, list);
		return list;
	}

	public bool IsTherePushableSimAtPos(Vector3 pos, float radius)
	{
		return GetPushableSimsAtPos(pos, radius).Count > 0;
	}
}
