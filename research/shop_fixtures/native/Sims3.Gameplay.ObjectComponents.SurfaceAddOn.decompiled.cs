using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ObjectComponents;

[Persistable]
public class SurfaceAddOn
{
	public enum Action
	{
		ItemPlaced,
		ItemRemoved
	}

	public delegate void Callback(SurfaceSlot slot, IGameObject item, Action action);

	public List<SurfaceSlot> SurfaceSlots = new List<SurfaceSlot>();

	public event Callback SlotUsed;

	public bool HasSurfaceType(SurfaceType sType)
	{
		foreach (SurfaceSlot surfaceSlot in SurfaceSlots)
		{
			if (surfaceSlot.IsOfSurfaceType(sType))
			{
				return true;
			}
		}
		return false;
	}

	public void AddSurface(string containmentSlotName, Slot routingSlotForContainmentSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlotName, new Slot[1] { routingSlotForContainmentSlot }, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot);
	}

	public void AddSurface(string containmentSlotName, Slot[] routingSlotsForContainmentSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		Slot containmentSlot = Slots.Hash(containmentSlotName);
		AddSurface(containmentSlot, routingSlotsForContainmentSlot, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, isChildOnlySlot: false);
	}

	public void AddSurface(Slot containmentSlot, Slot[] routingSlotsForContainmentSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlot, routingSlotsForContainmentSlot, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, isChildOnlySlot: false);
	}

	public void AddSurface(Slot containmentSlot, Slot[] routingSlotsForContainmentSlot, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot, bool isChildOnlySlot)
	{
		SurfaceSlot item = new SurfaceSlotWithRoutingSlots(containmentSlot, routingSlotsForContainmentSlot, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, isChildOnlySlot);
		SurfaceSlots.Add(item);
	}

	public void AddSurface(string containmentSlotName, float routeRadius, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlotName, routeRadius, 360f, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots: false);
	}

	public void AddSurface(Slot containmentSlot, float routeRadius, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlot, routeRadius, 360f, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots: false);
	}

	public void AddSurface(string containmentSlotName, float routeRadius, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot, bool bUseChairRoutingSlots)
	{
		AddSurface(containmentSlotName, routeRadius, 360f, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots);
	}

	public void AddSurface(Slot containmentSlot, float routeRadius, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot, bool bUseChairRoutingSlots)
	{
		AddSurface(containmentSlot, routeRadius, 360f, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots);
	}

	public void AddSurface(string containmentSlotName, float routeRadius, float routeAngleInDegrees, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlotName, routeRadius, routeAngleInDegrees, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots: false);
	}

	public void AddSurface(Slot containmentSlot, float routeRadius, float routeAngleInDegrees, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot)
	{
		AddSurface(containmentSlot, routeRadius, routeAngleInDegrees, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots: false);
	}

	public void AddSurface(string containmentSlotName, float routeRadius, float routeAngleInDegrees, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot, bool bUseChairRoutingSlots)
	{
		Slot containmentSlot = Slots.Hash(containmentSlotName);
		AddSurface(containmentSlot, routeRadius, routeAngleInDegrees, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot, bUseChairRoutingSlots);
	}

	public void AddSurface(Slot containmentSlot, float routeRadius, float routeAngleInDegrees, SurfaceType surfaceType, SurfaceHeight sHeight, CarrySystemPutDownRule putDownType, Slot[] chairSlotsForContainmentSlot, bool bUseChairRoutingSlots)
	{
		SurfaceSlot surfaceSlot = null;
		surfaceSlot = (bUseChairRoutingSlots ? new SurfaceSlotWithChairRouting(containmentSlot, routeRadius, routeAngleInDegrees, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot) : new SurfaceSlotWithRadialRouting(containmentSlot, routeRadius, routeAngleInDegrees, surfaceType, sHeight, putDownType, chairSlotsForContainmentSlot));
		SurfaceSlots.Add(surfaceSlot);
	}

	internal void TriggerSlotUsed(SurfaceSlot slot, IGameObject item, Action action)
	{
		if (SlotUsed != null)
		{
			SlotUsed(slot, item, action);
		}
	}
}
