using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ObjectComponents;

public static class SurfaceUtil
{
	public static bool RouteToObjectOnSurface(ISurface surface, Sim a, IGameObject objectToRouteTo)
	{
		SurfacePair surface2 = surface.Surface;
		ISurface scriptObjectOn = surface2.ScriptObjectOn;
		SurfaceSlot surfaceSlotFromContainedObject = surface2.GetSurfaceSlotFromContainedObject(objectToRouteTo, a);
		if (surfaceSlotFromContainedObject != null)
		{
			bool flag = false;
			Vector3 position = objectToRouteTo.Position;
			try
			{
				objectToRouteTo.AddToRoutingReferenceList(a);
				flag = surfaceSlotFromContainedObject.RouteToSurfaceSlot(a, scriptObjectOn);
			}
			finally
			{
				objectToRouteTo.RemoveFromRoutingReferenceList(a);
			}
			if (flag && objectToRouteTo.Position != position)
			{
				a.PlayRouteFailure(objectToRouteTo.GetThoughtBalloonThumbnailKey());
				return false;
			}
			return flag;
		}
		return false;
	}

	public static bool CanRouteToObjectOnSurface(ISurface surface, Sim a, IGameObject objectToRouteTo)
	{
		SurfaceSlot surfaceSlotFromContainedObject = surface.Surface.GetSurfaceSlotFromContainedObject(objectToRouteTo, a);
		return surfaceSlotFromContainedObject.CanRouteToSurfaceSlot(a, surface);
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
