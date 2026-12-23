using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Vehicles;

public class ParkingSpace : GameObject, INotHauntable, IVehicleContainer, ISupportsBuyingVehicles, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private const Slot kParkingSlot = Slot.ContainmentSlot_0;

	private const int kFillsNumSpaces = 1;

	public static List<Vehicle.VehicleInfo> sPurchasableVehicleInfo = new List<Vehicle.VehicleInfo>();

	private IUsesParkingSpace mReservedVehicle;

	public virtual int FillsNumSpaces => 1;

	public IUsesParkingSpace ReservedVehicle => mReservedVehicle;

	public static void PostWorldLoadFixup()
	{
		ParkingSpace[] objects = Queries.GetObjects<ParkingSpace>();
		ParkingSpace[] array = objects;
		foreach (ParkingSpace parkingSpace in array)
		{
			IUsesParkingSpace parkedVehicle = parkingSpace.GetParkedVehicle();
			if (parkedVehicle != null && parkedVehicle != parkingSpace.mReservedVehicle)
			{
				parkingSpace.mReservedVehicle = parkedVehicle;
			}
		}
	}

	public List<Vehicle.VehicleInfo> GetPurchasableVehicleInfo()
	{
		return sPurchasableVehicleInfo;
	}

	public Vehicle GetContainedVehicle()
	{
		return GetParkedVehicle() as Vehicle;
	}

	public bool TryParkVehicle(Vehicle vehicle)
	{
		if (vehicle is IUsesParkingSpace vehicle2)
		{
			ParkVehicle(vehicle2, doFade: false);
			return true;
		}
		return false;
	}

	public virtual IUsesParkingSpace GetParkedVehicle()
	{
		return GetContainedObject(Slot.ContainmentSlot_0) as IUsesParkingSpace;
	}

	public override void OnStartup()
	{
		base.OnStartup();
		AddInteraction(Vehicle.BuyVehicleFromISupportsBuyingVehicles.Singleton);
	}

	public void ParkVehicle(IUsesParkingSpace vehicle)
	{
		ParkVehicle(vehicle, doFade: true);
	}

	public void ParkVehicle(IUsesParkingSpace vehicle, bool doFade)
	{
		IUsesParkingSpace parkedVehicle = GetParkedVehicle();
		if (parkedVehicle == null)
		{
			if (doFade)
			{
				vehicle.FadeOut(yield: false);
			}
			mReservedVehicle = vehicle;
			vehicle.ParentToSlot(this, GetSlot(vehicle));
			PushSimsFromFootprint(GetFootprintNameHashes()[0], null, new List<Sim>(), waitForPushes: false);
			if (doFade)
			{
				AddAlarm(GameObject.kGlobalObjectFadeTime, TimeUnit.Minutes, FadeCarIn, "Fade Car In", AlarmType.AlwaysPersisted);
			}
		}
	}

	public void UnReserveSpot(IUsesParkingSpace vehicle)
	{
		if (mReservedVehicle == vehicle)
		{
			mReservedVehicle = null;
		}
	}

	protected virtual Slot GetSlot(IUsesParkingSpace vehicle)
	{
		return Slot.ContainmentSlot_0;
	}

	private void FadeCarIn()
	{
		IUsesParkingSpace usesParkingSpace = mReservedVehicle;
		if (usesParkingSpace != null)
		{
			usesParkingSpace.FadeIn(yield: false);
			usesParkingSpace.EnterParkingSpace();
			if (!(usesParkingSpace is CarOwnable carOwnable) || carOwnable.LotHome != LotCurrent)
			{
				mReservedVehicle = null;
			}
		}
	}

	public virtual IOwnableVehicle GetContainedOwnableCar()
	{
		return GetContainedObject(Slot.ContainmentSlot_0) as IOwnableVehicle;
	}

	public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
	{
		bool flag = false;
		if (objectToPlaceInSlot is IUsesParkingSpace usesParkingSpace && usesParkingSpace.NumParkingSpotsOccupied <= FillsNumSpaces)
		{
			flag = true;
		}
		checks.IgnoreSlotPlacementFlags = flag;
		return flag & Vehicle.IsValidLotToPlace(GetOwnerLot());
	}

	public override void OnHandToolChildSlotted(IGameObject objectPlacedInSlot, Slot slot)
	{
		(mReservedVehicle = objectPlacedInSlot as IUsesParkingSpace).EnterParkingSpace();
	}

	public override void OnHandToolChildUnslotted(IGameObject objectRemovedFromSlot, Slot slot)
	{
		mReservedVehicle = null;
		IUsesParkingSpace usesParkingSpace = objectRemovedFromSlot as IUsesParkingSpace;
		usesParkingSpace.ExitParkingSpace();
	}
}
