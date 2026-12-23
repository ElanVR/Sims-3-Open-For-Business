using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Vehicles;

public abstract class Car : Vehicle, IUsesParkingSpace, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	protected class FxSlots
	{
		public static Slot _FX_0 = (Slot)921948771u;

		public static Slot _FX_1 = (Slot)921948770u;

		public static Slot _FX_2 = (Slot)921948769u;

		public static Slot front_R_wheelStructure = (Slot)1555134312u;

		public static Slot front_L_wheelStructure = (Slot)3631128618u;

		public static Slot rear_R_wheelStructure = (Slot)3181359127u;

		public static Slot rear_L_wheelStructure = (Slot)330729201u;
	}

	[Persistable(false)]
	private static AlarmHandle sCarHeadlightOffAlarm;

	[Persistable(false)]
	private static AlarmHandle sCarHeadlightOnAlarm;

	protected VisualEffect mHeadlightEffect0;

	protected VisualEffect mHeadlightEffect1;

	protected List<Sim> mPassengers = new List<Sim>();

	[Tunable]
	[TunableComment("Distance threshold to a sim's destination before he will drive.")]
	public static float kDistanceToDestinationSoSimWillDrive = 30f;

	[TunableComment("Distance threshold to a sim's destination before he will drive in Egypt.")]
	[Tunable]
	public static float kDistanceToDestinationSoSimWillDriveInEgypt = 30f;

	[Tunable]
	[TunableComment("Distance threshold to a sim's destination before he will drive in China.")]
	public static float kDistanceToDestinationSoSimWillDriveInChina = 30f;

	[Tunable]
	[TunableComment("Distance threshold to a sim's destination before he will drive in France.")]
	public static float kDistanceToDestinationSoSimWillDriveInFrance = 30f;

	[Tunable]
	[TunableComment("Distance threshold to a sim's destination before he will drive in a Downtown World.")]
	public static float kDistanceToDestinationSoSimWillDriveInDowntownWorld = 30f;

	[TunableComment("Car speed multiplier applied to all cars.")]
	[Tunable]
	private static float kGlobalCarSpeedMultiplier = 1f;

	[Tunable]
	[TunableComment("Hour delta from world defined sunrise at which car headlights turn off.")]
	public static float kCarHeadlightOffSunriseTimeDelta = 1f;

	[TunableComment("Hour delta from world defined sunset at which car headlights turn on.")]
	[Tunable]
	public static float kCarHeadlightOnSunsetTimeDelta = -1f;

	public Sim[] Passengers => mPassengers.ToArray();

	public override Sim[] Occupants
	{
		get
		{
			if (Driver != null)
			{
				Sim[] array = new Sim[mPassengers.Count + 1];
				array[0] = Driver;
				mPassengers.CopyTo(array, 1);
				return array;
			}
			return Passengers;
		}
	}

	protected virtual string HeadlightEffectName => "vehicleHeadLight";

	protected override string IdleAudioName => "veh_idleloop_" + CarAudioSuffix;

	protected override bool HasTireEffects => true;

	protected override string[] SnowEffectNames => new string[4] { "ep8TireSnowFrontRight", "ep8TireSnowFrontLeft", "ep8TireSnowRearRight", "ep8TireSnowRearLeft" };

	protected override string[] RainEffectNames => new string[4] { "ep8TireRainFrontRight", "ep8TireRainFrontLeft", "ep8TireRainRearRight", "ep8TireRainRearLeft" };

	protected override Slot[] TireEffectSlots => new Slot[4]
	{
		FxSlots.front_R_wheelStructure,
		FxSlots.front_L_wheelStructure,
		FxSlots.rear_R_wheelStructure,
		FxSlots.rear_L_wheelStructure
	};

	public override bool AddWastingNaturalResourcesBuff => true;

	protected abstract string CarAudioSuffix { get; }

	public virtual uint NumParkingSpotsOccupied => 1u;

	public static void Startup()
	{
		Route.SetMinimumDistanceForCarTravel(GetWorldDrivingMinimumDistance());
		Route.SetCarSpeedGlobalMultiplier(kGlobalCarSpeedMultiplier);
		float hourOfDay = World.GetSunriseTime() + kCarHeadlightOffSunriseTimeDelta;
		float hourOfDay2 = World.GetSunsetTime() + kCarHeadlightOnSunsetTimeDelta;
		sCarHeadlightOffAlarm = AlarmManager.Global.AddAlarmDay(hourOfDay, DaysOfTheWeek.All, TurnAllCarHeadlightsOff, "TurnAllCarHeadlightsOff", AlarmType.NeverPersisted, null);
		sCarHeadlightOnAlarm = AlarmManager.Global.AddAlarmDay(hourOfDay2, DaysOfTheWeek.All, TurnAllCarHeadlightsOn, "TurnAllCarHeadlightsOn", AlarmType.NeverPersisted, null);
	}

	public static void Shutdown()
	{
		AlarmManager.Global.RemoveAlarm(sCarHeadlightOffAlarm);
		AlarmManager.Global.RemoveAlarm(sCarHeadlightOnAlarm);
	}

	public override void OnStartup()
	{
		base.OnStartup();
		CreateSound();
		UpdateFadePriority();
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		CreateSound();
		UpdateFadePriority();
		return result;
	}

	private void CreateSound()
	{
		if (Sims3.SimIFace.Objects.IsValid(ObjectId))
		{
			UpdateCarSoundSpec();
		}
	}

	public void UpdateCarSoundSpec()
	{
		string carAudioSuffix = CarAudioSuffix;
		string rCruise = "veh_start_loop_" + carAudioSuffix;
		string rDecelerate = "veh_stop_" + carAudioSuffix;
		RouteSoundSpec carSoundSpec = new RouteSoundSpec(rCruise, rDecelerate);
		SetCarSoundSpec(carSoundSpec);
	}

	public override bool IsPermittedForNPCUseInCurrentWorld()
	{
		if (GameUtils.GetCurrentWorld() == WorldName.FutureWorld && HoverEffectTuning == null)
		{
			return false;
		}
		return !Vehicle.WorldHasSpecialCarRules(GameUtils.GetCurrentWorld());
	}

	public virtual void EnterParkingSpace()
	{
	}

	public virtual void ExitParkingSpace()
	{
	}

	private static void TurnAllCarHeadlightsOff()
	{
		Vehicle[] objects = Queries.GetObjects<Vehicle>();
		Vehicle[] array = objects;
		foreach (Vehicle vehicle in array)
		{
			vehicle.UpdateHeadlights();
		}
	}

	private static void TurnAllCarHeadlightsOn()
	{
		Vehicle[] objects = Queries.GetObjects<Vehicle>();
		Vehicle[] array = objects;
		foreach (Vehicle vehicle in array)
		{
			vehicle.UpdateHeadlights();
		}
	}

	protected override bool ShouldTurnHeadlightsOn()
	{
		if (!(Parent is ParkingSpace))
		{
			return base.ShouldTurnHeadlightsOn();
		}
		return false;
	}

	protected override void TurnHeadlightsOff()
	{
		SetMaterial("carLightsOff");
		if (mHeadlightEffect0 != null)
		{
			mHeadlightEffect0.Dispose();
			mHeadlightEffect0 = null;
		}
		if (mHeadlightEffect1 != null)
		{
			mHeadlightEffect1.Dispose();
			mHeadlightEffect1 = null;
		}
	}

	protected override void TurnHeadlightsOn()
	{
		SetMaterial("Default");
		string headlightEffectName = HeadlightEffectName;
		if (mHeadlightEffect0 == null)
		{
			mHeadlightEffect0 = VisualEffect.Create(headlightEffectName);
			mHeadlightEffect0.ParentTo(this, FxSlots._FX_0);
			mHeadlightEffect0.Start();
		}
		if (mHeadlightEffect1 == null)
		{
			mHeadlightEffect1 = VisualEffect.Create(headlightEffectName);
			mHeadlightEffect1.ParentTo(this, FxSlots._FX_1);
			mHeadlightEffect1.Start();
		}
	}

	protected override bool ValidAgeToUse(SimDescription desc, bool bIgnoreCanDrive)
	{
		if (!bIgnoreCanDrive && !desc.CanDrive)
		{
			return false;
		}
		return desc.TeenOrAbove;
	}

	public override string GetObjectStateMachineName()
	{
		return "enterCar";
	}

	public override AnimationPriority GetObjectStateMachineAnimationPriority(Sim sim, Slot seatSlot)
	{
		if (seatSlot == DriverSlot)
		{
			return AnimationPriority.kAPUltra;
		}
		return AnimationPriority.kAPNormalPlus;
	}

	public override void SetStateMachineParameters(Sim sim, StateMachineClient smc, Slot seatSlot)
	{
		smc.SetParameter("IsDriver", seatSlot == DriverSlot);
		int num = SeatIndexFromSlot(seatSlot);
		if (num == 2)
		{
			smc.SetParameter("carSeatSuffix", "");
		}
		else
		{
			smc.SetParameter("carSeatSuffix", $"_{num:0#}");
		}
	}

	public static int SeatIndexFromSlot(Slot slot)
	{
		string text = "ContainmentSlot_";
		int num = 1000;
		for (int i = 0; i < num; i++)
		{
			if (Slots.Hash(text + i) == slot)
			{
				return i;
			}
		}
		return -1;
	}

	public abstract Slot[] GetPassengerSlots();

	private Slot FindFreePassengerSlot()
	{
		Slot[] passengerSlots = GetPassengerSlots();
		Slot[] array = passengerSlots;
		foreach (Slot slot in array)
		{
			if (GetContainedObject(slot) == null)
			{
				return slot;
			}
		}
		return Slot.None;
	}

	protected override Slot AddToVehicleDriver(Sim a)
	{
		Driver = a;
		OnSimAddedToCar(a);
		return DriverSlot;
	}

	protected override Slot AddToVehiclePassenger(Sim a)
	{
		mPassengers.Add(a);
		OnSimAddedToCar(a);
		return FindFreePassengerSlot();
	}

	private void OnSimAddedToCar(Sim a)
	{
		if (a.IsInActiveHousehold && PlayerSimCount() == 1)
		{
			Route.SetIsPlayerObject(ObjectId, bState: true);
		}
		UpdateFadePriority();
	}

	protected override string GetVehiclePostureNameKey()
	{
		return "Gameplay/Actors/Postures:SittingInCar";
	}

	public override void PlaceAt(Vector3 carPos, Vector3 carFwd, Sim sim)
	{
		base.PlaceAt(carPos, carFwd, sim);
		IdleAudio(enable: true);
	}

	public static float GetWorldDrivingMinimumDistance()
	{
		switch (GameUtils.GetCurrentWorld())
		{
		case WorldName.Egypt:
			return kDistanceToDestinationSoSimWillDriveInEgypt;
		case WorldName.China:
			return kDistanceToDestinationSoSimWillDriveInChina;
		case WorldName.France:
			return kDistanceToDestinationSoSimWillDriveInFrance;
		case WorldName.NewDowntownWorld:
		case WorldName.Ep3FocusTestWorld:
		case WorldName.Ep3PerformanceTestWorld:
			return kDistanceToDestinationSoSimWillDriveInDowntownWorld;
		default:
			return kDistanceToDestinationSoSimWillDrive;
		}
	}

	public override void GetOut(Sim a, bool bOnReset)
	{
		if (a != null)
		{
			GetSidewalkPositions(a, 1, out var outMatrices);
			Matrix44 getOutMatrix = outMatrices[0];
			GetOut(a, ref getOutMatrix, bOnReset);
		}
	}

	public override void GetOut(Sim[] sims, bool bOnReset)
	{
		int num = sims.Length;
		if (num <= 0)
		{
			return;
		}
		GetSidewalkPositions(sims[0], num, out var outMatrices);
		int num2 = -1;
		for (int i = 0; i < num; i++)
		{
			Sim sim = sims[i];
			if (num2 == -1 && sim.ObjectId == Simulator.CurrentTask)
			{
				num2 = i;
				continue;
			}
			Matrix44 getOutMatrix = outMatrices[i];
			GetOut(sims[i], ref getOutMatrix, bOnReset);
		}
		if (num2 != -1)
		{
			Matrix44 getOutMatrix2 = outMatrices[num2];
			GetOut(sims[num2], ref getOutMatrix2, bOnReset);
		}
	}

	protected void GetOut(Sim a, ref Matrix44 getOutMatrix, bool bOnReset)
	{
		bool flag = false;
		try
		{
			if (a == null || a.Posture == null || a.Posture.Container != this)
			{
				return;
			}
			bool flag2 = a.ObjectId == Simulator.CurrentTask && !bOnReset;
			a.RoutingComponent.RoutingParent = null;
			a.FadeOut(yield: false, 0f, null);
			a.UnParent();
			if (Sims3.SimIFace.Objects.IsValid(a.ObjectId))
			{
				Vector3 pos = getOutMatrix.pos.V3;
				World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(pos);
				fglParams.PlacementCheckFunc = IsValidGetOutPosition;
				fglParams.BooleanConstraints |= FindGoodLocationBooleans.AllowOnStreets | FindGoodLocationBooleans.AllowOnSideWalks | FindGoodLocationBooleans.AllowOnBridges;
				if (GlobalFunctions.FindGoodLocationOnWorld(a, fglParams, out pos, out var _) && pos != getOutMatrix.pos.V3)
				{
					getOutMatrix.pos.V3 = pos;
					if (a.RoutingComponent.GetCurrentRouteAction() is VehicleFollowSubPathRouteAction vehicleFollowSubPathRouteAction)
					{
						vehicleFollowSubPathRouteAction.ReplanWhenFinished = true;
					}
				}
				a.SetPosition(getOutMatrix.pos.V3);
				Vector3 forwardVector = a.ForwardVector;
				forwardVector.y = 0f;
				a.SetForward(forwardVector);
				a.AddToWorld();
			}
			ReleaseSim(a, bOnReset);
			flag = true;
			a.PopPosture();
			if (flag2)
			{
				a.LoopIdle();
			}
			if (PlumbBob.SelectedActor == a)
			{
				Simulator.AddObject(new OneShotFunctionTask(SelectTheSelectedActor));
			}
			PlayGetOutFXOnActor(a);
			a.FadeIn(yield: false);
		}
		finally
		{
			if (a != null && !flag)
			{
				ReleaseSim(a, bOnReset);
			}
			else if (ShouldRelease())
			{
				Release(!bOnReset);
			}
		}
	}

	protected void SelectTheSelectedActor()
	{
		PlumbBob.SelectActor(PlumbBob.SelectedActor);
	}

	protected override void ReleaseSim(Sim s, bool immediate)
	{
		uint num = PlayerSimCount();
		ReleaseSimRef(s);
		OnRemoveSimFromVehicle(s);
		if (num != 0 && PlayerSimCount() == 0)
		{
			Route.SetIsPlayerObject(ObjectId, bState: false);
		}
		if (ShouldRelease())
		{
			Release(!immediate);
		}
	}

	public override void ReleaseSimRef(Sim s)
	{
		if (s == Driver)
		{
			Driver = null;
		}
		else
		{
			mPassengers.Remove(s);
		}
	}

	protected override void OnRemoveSimFromVehicle(Sim s)
	{
		if (IsActorUsingMe(s))
		{
			RemoveFromUseList(s);
		}
		if (CarNpcManager.Singleton != null && CarNpcManager.Singleton.NpcDriversManager.IsNpcDriver(s))
		{
			CarNpcManager.Singleton.NpcDriversManager.ReleaseNpcDriver(s);
			s.Destroy();
		}
		if (Sim.ActiveActor != null && Sim.ActiveActor.Household != null && Sim.ActiveActor.Household.AllActors != null)
		{
			foreach (Sim allActor in Sim.ActiveActor.Household.AllActors)
			{
				if (allActor != null && allActor.MapTagManager != null && allActor.MapTagManager.HasTag(this))
				{
					if (PlayerSimCount() != 0)
					{
						allActor.MapTagManager.RefreshTag(this);
					}
					else
					{
						allActor.MapTagManager.RemoveTag(this);
					}
				}
			}
		}
		UpdateFadePriority();
	}

	protected override uint BaseFadePriority()
	{
		return base.BaseFadePriority() + 10;
	}

	protected void UpdateFadePriority()
	{
		uint num = BaseFadePriority();
		if (PlayerSimCount() != 0)
		{
			num += 100;
		}
		if (HasActiveSim())
		{
			num += 100;
		}
		Route.SetFadePriority(ObjectId, num);
	}

	protected uint PlayerSimCount()
	{
		uint num = 0u;
		if (Driver != null && Driver.IsInActiveHousehold)
		{
			num++;
		}
		if (mPassengers != null)
		{
			foreach (Sim mPassenger in mPassengers)
			{
				if (mPassenger.IsInActiveHousehold)
				{
					num++;
				}
			}
		}
		return num;
	}

	private bool HasActiveSim()
	{
		if (Driver != null && Driver == Sim.ActiveActor)
		{
			return true;
		}
		if (mPassengers != null)
		{
			foreach (Sim mPassenger in mPassengers)
			{
				if (mPassenger == Sim.ActiveActor)
				{
					return true;
				}
			}
		}
		return false;
	}

	public override bool DoRoute(Route r)
	{
		return CarRoutingComponent.DoRoute(r);
	}
}
