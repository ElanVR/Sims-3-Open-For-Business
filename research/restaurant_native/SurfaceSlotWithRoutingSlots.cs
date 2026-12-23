using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ObjectComponents;

public class SurfaceSlotWithRoutingSlots : SurfaceSlot
{
	public Slot[] RoutingSlots;

	public bool IsChildOnlySlot;

	protected SurfaceSlotWithRoutingSlots()
	{
	}

	public SurfaceSlotWithRoutingSlots(Slot containmentSlot, Slot[] routingSlots, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlots, bool isChildOnlySlot)
		: base(containmentSlot, surfaceType, sHeight, putDownType, chairSlots)
	{
		RoutingSlots = routingSlots;
		IsChildOnlySlot = isChildOnlySlot;
	}

	public SurfaceSlotWithRoutingSlots(Slot containmentSlot, Slot routingSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlots, bool isChildOnlySlot)
		: this(containmentSlot, new Slot[1] { routingSlot }, surfaceType, sHeight, putDownType, chairSlots, isChildOnlySlot)
	{
	}

	public override bool RouteToSurfaceSlot(Sim a, ISurface surface)
	{
		return RouteToSurfaceSlot(a, surface, forceRoute: false);
	}

	public override bool RouteToSurfaceSlot(Sim a, ISurface surface, bool forceRoute)
	{
		return RouteToSurfaceSlot(a, surface, forceRoute, playRouteFail: true);
	}

	public override bool CanRouteToSurfaceSlot(Sim a, ISurface surface)
	{
		Route route;
		return CreateRouteToSurfaceSlot(a, surface, out route).Succeeded();
	}

	private RoutePlanResult CreateRouteToSurfaceSlot(Sim a, ISurface surface, out Route route)
	{
		route = a.CreateRoute();
		route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, value: false);
		route.SetOption(Route.RouteOption.DoSlotObstructionChecksUserOverride, value: false);
		route.SetOption(Route.RouteOption.UserOverrideSlotObstruction, value: true);
		return route.PlanToSlot(surface, RoutingSlots);
	}

	public override bool RouteToSurfaceSlot(Sim a, ISurface surface, bool forceRoute, bool playRouteFail)
	{
		if (surface.SimLine != null)
		{
			InteractionInstance interactionInstance = a.CurrentInteraction;
			if (interactionInstance == null)
			{
				interactionInstance = a.InteractionQueue.TransitionInteraction;
			}
			if (interactionInstance == null)
			{
				return false;
			}
			if (!surface.SimLine.WaitForTurn(interactionInstance, surface, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, SurfaceSlot.kDefaultSurfaceWaitTime))
			{
				return false;
			}
		}
		CreateRouteToSurfaceSlot(a, surface, out var route);
		route.DoRouteFail = playRouteFail;
		if (forceRoute)
		{
			route.ExitReasonsInterrupt = 0;
		}
		return a.DoRoute(route);
	}
}
