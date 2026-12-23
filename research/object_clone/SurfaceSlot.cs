using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ObjectComponents;

[Persistable]
public abstract class SurfaceSlot
{
	public SurfaceType TypeOfSurface = SurfaceType.Normal;

	public SurfaceHeight Height;

	public Slot ContainmentSlot;

	public Slot[] ChairSlots;

	protected CarrySystemPutDownRule mPutDownType;

	[TunableComment("Range: Positive floats.  Description: Amount of Sim minutes a Sim will wait in line before timing out and exiting.")]
	[Tunable]
	protected static float kDefaultSurfaceWaitTime = 15f;

	public CarrySystemPutDownRule PutDownType => mPutDownType;

	protected SurfaceSlot()
	{
	}

	public SurfaceSlot(Slot containmentSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlots)
	{
		TypeOfSurface = surfaceType;
		ContainmentSlot = containmentSlot;
		Height = sHeight;
		ChairSlots = chairSlots;
		mPutDownType = putDownType;
	}

	public abstract bool CanRouteToSurfaceSlot(Sim a, ISurface surface);

	public abstract bool RouteToSurfaceSlot(Sim a, ISurface surface);

	public abstract bool RouteToSurfaceSlot(Sim a, ISurface surface, bool forceRoute);

	public abstract bool RouteToSurfaceSlot(Sim a, ISurface surface, bool forceRoute, bool playRouteFail);

	public bool IsOfSurfaceType(SurfaceType sType)
	{
		return (TypeOfSurface & sType) != 0;
	}

	public bool IsPutDownForbidden()
	{
		return mPutDownType == CarrySystemPutDownRule.NoPut;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
