using System.Collections.Generic;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.CAS;

namespace Sims3.Gameplay.Roles;

[Persistable]
public class Role : IAlarmOwner
{
	public enum RoleType
	{
		None = 0,
		Tourist = 140790009,
		Explorer = 140790010,
		LocationMerchant = 140790011,
		SpecialMerchant = 140790012,
		TattooArtist = 140790013,
		Stylist = 140790014,
		GenericMerchant = 140790015,
		Bartender = 140790016,
		Paparazzi = 140790017,
		Bouncer = 140790018,
		Pianist = 172329157,
		Deer = 201876620,
		Raccoon = 201876628,
		PetStoreMerchant = 209840865,
		Proprietor = 198933463,
		KissingBoothAttendantFemale = 218737203,
		KissingBoothAttendantMale = 218737204,
		ConcessionsStandMerchant = 224015883,
		PotionShopMerchant = 230743240,
		BaristaBarTender = 241533374,
		UniversityMascot = 246624153,
		HobbyShopMerchant = 246634757,
		CafeteriaWaiter = 262097558,
		BotShopMerchant = 262097559,
		FutureHobo = 263292014,
		TimeTraveler = 266934599
	}

	public enum RoleFillFrom
	{
		None,
		Residents,
		Townies,
		PeopleWhoDontLiveInThisWorld,
		CustomCreatedSim
	}

	public static RoleType[] RoleTypes = new RoleType[26]
	{
		RoleType.Tourist,
		RoleType.Explorer,
		RoleType.LocationMerchant,
		RoleType.SpecialMerchant,
		RoleType.TattooArtist,
		RoleType.Stylist,
		RoleType.GenericMerchant,
		RoleType.Bartender,
		RoleType.Paparazzi,
		RoleType.Bouncer,
		RoleType.Pianist,
		RoleType.Deer,
		RoleType.Raccoon,
		RoleType.PetStoreMerchant,
		RoleType.Proprietor,
		RoleType.KissingBoothAttendantFemale,
		RoleType.KissingBoothAttendantMale,
		RoleType.ConcessionsStandMerchant,
		RoleType.PotionShopMerchant,
		RoleType.BaristaBarTender,
		RoleType.UniversityMascot,
		RoleType.HobbyShopMerchant,
		RoleType.CafeteriaWaiter,
		RoleType.BotShopMerchant,
		RoleType.FutureHobo,
		RoleType.TimeTraveler
	};

	private bool mIsStoryProgressionProtected;

	protected WorldName mWorld;

	protected RoleType mType;

	protected SimDescription mSim;

	protected IRoleGiver mRoleGivingObject;

	protected ulong mFulfillingLotId;

	protected float mMinInLot;

	protected bool mIsActive;

	private List<AlarmHandle> mAlarmHandles;

	private OneShotFunction mStartRoleOneShot;

	private SimOutfit mOutfit;

	private int mOutfitIndex;

	public RoleData Data => RoleData.GetData(mType, mWorld, returnDefaultIfNull: true);

	public bool IsActive => mIsActive;

	public RoleType Type => mType;

	public IRoleGiver RoleGivingObject => mRoleGivingObject;

	public Sim SimInRole => mSim.CreatedSim;

	public bool IsTryingToStartRole
	{
		get
		{
			if (mStartRoleOneShot != null)
			{
				return mStartRoleOneShot.ObjectId.IsValid;
			}
			return false;
		}
	}

	public virtual string CareerTitleKey => null;

	public virtual string TooltipTitleKey => null;

	public virtual bool IsStoryProgressionProtected => false;

	[LoadField("mStartAlarm")]
	private void LoadFieldStartAlarmHandle(AlarmHandle startAlarm)
	{
		if (startAlarm != AlarmHandle.kInvalidHandle)
		{
			Lazy.Add(ref mAlarmHandles, startAlarm);
		}
	}

	[LoadField("mEndAlarm")]
	private void LoadFieldEndAlarmHandle(AlarmHandle endAlarm)
	{
		if (endAlarm != AlarmHandle.kInvalidHandle)
		{
			Lazy.Add(ref mAlarmHandles, endAlarm);
		}
	}

	protected Role()
	{
	}

	public Role(RoleData data, SimDescription s, IRoleGiver roleGiver)
	{
		mWorld = GameUtils.GetCurrentWorld();
		mType = data.Type;
		mSim = s;
		mRoleGivingObject = roleGiver;
		mSim.AssignedRole = this;
		SetupAlarms();
		ValidateAndSetupOutfit();
	}

	public static bool IsSimValidForAnyRole(SimDescription s)
	{
		if (!s.IsValidDescription || s.IsServicePerson || s.DeathStyle != SimDescription.DeathType.None || s.IsPlayableGhost || s.Household == null || (s.Household.IsSpecialHousehold && !s.Household.IsTouristHousehold && !s.Household.IsServobotHousehold) || s.Household.IsActive || s.Occupation != null || !s.Contactable || (s.CreatedSim != null && !s.CreatedSim.Autonomy.SituationComponent.InSituationsThatAllowRoles()))
		{
			return false;
		}
		return true;
	}

	public static bool IsSimValidForAnyRole(MiniSimDescription s)
	{
		if (s.IsServicePerson || s.IsDead || s.IsPlayableGhost || !s.IsContactable || s.HasAssignedRole)
		{
			return false;
		}
		return true;
	}

	public virtual bool IsSimGood()
	{
		return IsSimGoodForRole(mSim, Data, mRoleGivingObject);
	}

	public static bool IsSimGoodForRole(MiniSimDescription msd, RoleData data, IRoleGiver roleGiver)
	{
		if (!IsSimValidForAnyRole(msd) || !IsSimGoodForRoleCommonTest(msd, data, roleGiver))
		{
			return false;
		}
		return true;
	}

	public static bool IsSimGoodForRole(SimDescription s, RoleData data, IRoleGiver roleGiver)
	{
		if (!IsSimValidForAnyRole(s))
		{
			return false;
		}
		if (!IsSimGoodForRoleCommonTest(s, data, roleGiver))
		{
			return false;
		}
		if (data.Type == RoleType.Proprietor && s.OccultManager.HasAnyOccultType())
		{
			return false;
		}
		return true;
	}

	private static bool IsSimGoodForRoleCommonTest(IMiniSimDescription desc, RoleData data, IRoleGiver roleGiver)
	{
		WorldName homeWorld = desc.HomeWorld;
		bool isCelebrity = desc.IsCelebrity;
		if (!data.CanBeCelebrity && isCelebrity)
		{
			return false;
		}
		if ((CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(desc.Age | desc.Species) & data.AvailableAgeSpecies) == 0)
		{
			return false;
		}
		if (desc is SimDescription { CreatedSim: null, WillAgeUpOnInstantiation: not false })
		{
			CASAgeGenderFlags nextOlderAge = AgingState.GetNextOlderAge(desc.Age, desc.Species);
			if ((CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(nextOlderAge | desc.Species) & data.AvailableAgeSpecies) == 0)
			{
				return false;
			}
		}
		if (data.FillRoleFrom == RoleFillFrom.PeopleWhoDontLiveInThisWorld)
		{
			if (homeWorld != WorldName.TouristWorld && GameUtils.GetWorldType(homeWorld) != WorldType.Vacation)
			{
				return false;
			}
			if (homeWorld == GameUtils.GetCurrentWorld())
			{
				return false;
			}
		}
		else if (data.FillRoleFrom == RoleFillFrom.CustomCreatedSim)
		{
			return false;
		}
		if (roleGiver is IRoleGiverCustomIsSimGoodTest roleGiverCustomIsSimGoodTest && !roleGiverCustomIsSimGoodTest.IsSimGoodForRole(desc))
		{
			return false;
		}
		return true;
	}

	public virtual bool TestForUserDirectedOnly()
	{
		return true;
	}

	private void SetupAlarms()
	{
		if (mRoleGivingObject is IRoleGiverExtended roleGiverExtended)
		{
			roleGiverExtended.GetRoleTimes(out var startTime, out var endTime);
			Lazy.Allocate(ref mAlarmHandles);
			AlarmHandle alarmHandle = AlarmManager.Global.AddAlarmDay(startTime, DaysOfTheWeek.All, StartRoleAlarmHandler, "Start NPC Role alarm", AlarmType.AlwaysPersisted, this);
			AlarmManager.Global.AlarmWillYield(alarmHandle);
			mAlarmHandles.Add(alarmHandle);
			mAlarmHandles.Add(AlarmManager.Global.AddAlarmDay(endTime, DaysOfTheWeek.All, EndRole, "End NPC Role alarm", AlarmType.AlwaysPersisted, this));
			return;
		}
		int num = Data.StartTime.Length;
		for (int i = 0; i < num; i++)
		{
			float num2 = Data.StartTime[i];
			float num3 = Data.EndTime[i];
			if (num2 != num3)
			{
				Lazy.Allocate(ref mAlarmHandles);
				AlarmHandle alarmHandle2 = AlarmManager.Global.AddAlarmDay(num2, DaysOfTheWeek.All, StartRoleAlarmHandler, "Start NPC Role alarm index: " + i, AlarmType.AlwaysPersisted, this);
				AlarmManager.Global.AlarmWillYield(alarmHandle2);
				mAlarmHandles.Add(alarmHandle2);
				mAlarmHandles.Add(AlarmManager.Global.AddAlarmDay(num3, DaysOfTheWeek.All, EndRole, "End NPC Role alarm index: " + i, AlarmType.AlwaysPersisted, this));
			}
		}
	}

	private void StartRoleAlarmHandler()
	{
		if (mStartRoleOneShot == null)
		{
			mStartRoleOneShot = new OneShotFunction(StartRoleWrapper);
			Simulator.AddObject(mStartRoleOneShot);
		}
	}

	private void StartRoleWrapper()
	{
		try
		{
			StartRole();
		}
		finally
		{
			mStartRoleOneShot = null;
		}
	}

	private void RemoveAlarms()
	{
		if (mAlarmHandles != null)
		{
			foreach (AlarmHandle mAlarmHandle in mAlarmHandles)
			{
				AlarmManager.Global.RemoveAlarm(mAlarmHandle);
			}
			mAlarmHandles.Clear();
			mAlarmHandles = null;
		}
		if (mStartRoleOneShot != null)
		{
			Simulator.DestroyObject(mStartRoleOneShot.ObjectId);
			mStartRoleOneShot = null;
		}
	}

	protected void InvalidateOutfit()
	{
		if (mOutfit != null && !mSim.IsEP11Bot)
		{
			mSim.RemoveOutfit(OutfitCategories.Career, mOutfitIndex, release: true);
		}
		mOutfit = null;
	}

	private void ValidateAndSetupOutfit()
	{
		if ((mOutfit == null || !mOutfit.IsValid) && !mSim.IsEP11Bot)
		{
			ResourceKey resourceKey = UniformKey();
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				mOutfit = OutfitUtils.CreateOutfitForSim(mSim, resourceKey, OutfitCategories.Career, addOutfit: true);
				mOutfitIndex = mSim.GetOutfitCount(OutfitCategories.Career) - 1;
			}
		}
	}

	private void ProtectSimFromStoryProgression()
	{
		if (SimInRole != null && !mIsStoryProgressionProtected)
		{
			MiniSimDescription miniSimForProtection = mSim.GetMiniSimForProtection();
			miniSimForProtection.AddProtection(MiniSimDescription.ProtectionFlag.FullFromOccupationJob);
			mIsStoryProgressionProtected = true;
		}
	}

	private void UnprotectSimFromStoryProgression()
	{
		if (SimInRole != null && mIsStoryProgressionProtected && !GameStates.IsGameShuttingDown)
		{
			MiniSimDescription miniSimForProtection = mSim.GetMiniSimForProtection();
			miniSimForProtection.RemoveProtection(MiniSimDescription.ProtectionFlag.FullFromOccupationJob);
			mIsStoryProgressionProtected = false;
		}
	}

	public void OnLoadFixUp()
	{
		if (Data == null || !GameUtils.IsInstalled(Data.ValidProductVersion))
		{
			RemoveSimFromRole();
		}
		else if (mRoleGivingObject != null && !mRoleGivingObject.ObjectId.IsValid)
		{
			RemoveSimFromRole();
		}
		else
		{
			RestoreRoleOnLoad();
		}
	}

	protected virtual void RestoreRoleOnLoad()
	{
		if (mRoleGivingObject != null)
		{
			mRoleGivingObject.AddRoleGivingInteraction(mSim.CreatedSim);
		}
	}

	protected virtual void StartRole()
	{
		if (mIsActive || !mSim.IsValidDescription || (RoleGivingObject != null && !RoleGivingObject.InWorld))
		{
			return;
		}
		ValidateAndSetupOutfit();
		if (mSim.CreatedSim == null)
		{
			Lot lot = LotManager.SelectRandomLotForNPCMoveIn(null);
			mSim.Instantiate(lot);
		}
		SwitchIntoOutfit();
		if (mSim.CreatedSim == null)
		{
			return;
		}
		foreach (CommodityKind motive in Data.Motives)
		{
			mSim.CreatedSim.Motives.CreateMotive(motive);
		}
		foreach (CommodityKind item in Data.MotivesToFreeze)
		{
			mSim.CreatedSim.Motives.SetMax(item);
			mSim.CreatedSim.Motives.SetDecay(item, decay: false);
		}
		mIsActive = true;
		if (mSim.CreatedSim.LotCurrent == null || !mSim.CreatedSim.LotCurrent.IsCommunityLot)
		{
			mSim.CreatedSim.InteractionQueue.Add(Sim.GoToLotThatSatisfiesMyRole.Singleton.CreateInstance(mSim.CreatedSim, mSim.CreatedSim, new InteractionPriority(InteractionPriorityLevel.High), isAutonomous: true, cancellableByPlayer: true));
		}
		if (IsStoryProgressionProtected)
		{
			ProtectSimFromStoryProgression();
		}
		if (RoleGivingObject != null)
		{
			RoleGivingObject.PushRoleStartingInteraction(mSim.CreatedSim);
		}
	}

	protected virtual void SwitchIntoOutfit()
	{
		Sim createdSim = mSim.CreatedSim;
		if (createdSim != null)
		{
			createdSim.InteractionQueue.CancelAllInteractions();
			if (mOutfit != null && createdSim.SimDescription != null && !createdSim.SimDescription.IsEP11Bot)
			{
				createdSim.SwitchToOutfitWithoutSpin(OutfitCategories.Career, mOutfitIndex);
			}
		}
	}

	protected virtual void EndRole()
	{
		if (!mIsActive)
		{
			return;
		}
		mIsActive = false;
		if (mSim.CreatedSim == null)
		{
			return;
		}
		foreach (CommodityKind motive in Data.Motives)
		{
			mSim.CreatedSim.Motives.RemoveMotive(motive);
		}
		if (mOutfit != null)
		{
			mSim.CreatedSim.InteractionQueue.CancelAllInteractions();
			mSim.CreatedSim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
		}
		mSim.CreatedSim.Motives.RestoreDecays();
		if (IsStoryProgressionProtected)
		{
			UnprotectSimFromStoryProgression();
		}
	}

	public void RemoveSimFromRole()
	{
		EndRole();
		RemoveAlarms();
		if (mSim != null)
		{
			mSim.AssignedRole = null;
			mSim.RemoveOutfits(OutfitCategories.Career, release: true);
		}
		mOutfit = null;
		if (RoleGivingObject != null)
		{
			RoleGivingObject.CurrentRole = null;
		}
		if (RoleManager.sRoleManager != null)
		{
			RoleManager.sRoleManager.RemoveRole(this);
		}
	}

	public virtual void SimulateRole(float minPassed)
	{
	}

	public void UpdateFulfillingLot(ulong lotID)
	{
		if (lotID != ulong.MaxValue && lotID != 0)
		{
			mFulfillingLotId = lotID;
			mMinInLot = 0f;
		}
	}

	public virtual bool AllowToGoToOtherLots()
	{
		return false;
	}

	protected virtual ResourceKey UniformKey()
	{
		if (mSim != null && Data != null)
		{
			List<ResourceKey> list = (GameUtils.IsFutureWorld() ? ((!mSim.IsFemale) ? (mSim.Elder ? Data.FutureWorldMaleUniformElder : Data.FutureWorldMaleUniform) : (mSim.Elder ? Data.FutureWorldFemaleUniformElder : Data.FutureWorldFemaleUniform)) : ((!mSim.IsFemale) ? (mSim.Elder ? Data.MaleUniformElder : Data.MaleUniform) : (mSim.Elder ? Data.FemaleUniformElder : Data.FemaleUniform)));
			if (list.Count > 1)
			{
				return RandomUtil.GetRandomObjectFromList(list);
			}
			if (list.Count > 0)
			{
				return list[0];
			}
		}
		return ResourceKey.kInvalidResourceKey;
	}

	internal static SimDescription GetCustomRoleSimDescription(RoleData data)
	{
		return data.Type switch
		{
			RoleType.Deer => Deer.GetDeerSimDescription(), 
			RoleType.Raccoon => Raccoon.GetRaccoonSimDescription(), 
			RoleType.TimeTraveler => TimeTravelerRole.GetTimeTravelerSimDescription(), 
			_ => null, 
		};
	}

	internal static Role CreateRole(RoleData data, SimDescription s, IRoleGiver roleGiver)
	{
		Role role = null;
		switch (data.Type)
		{
		case RoleType.Tourist:
			role = new RoleTourist(data, s, roleGiver);
			break;
		case RoleType.Explorer:
			role = new RoleExplorer(data, s, roleGiver);
			break;
		case RoleType.LocationMerchant:
		case RoleType.GenericMerchant:
		case RoleType.PetStoreMerchant:
		case RoleType.PotionShopMerchant:
		case RoleType.HobbyShopMerchant:
		case RoleType.BotShopMerchant:
			role = new RoleLocationMerchant(data, s, roleGiver);
			break;
		case RoleType.ConcessionsStandMerchant:
			role = new RoleConcessionsStandMerchant(data, s, roleGiver);
			break;
		case RoleType.SpecialMerchant:
			role = new RoleSpecialMerchant(data, s, roleGiver);
			break;
		case RoleType.TattooArtist:
			role = new Tattooing.TattooArtist(data, s, roleGiver);
			break;
		case RoleType.Stylist:
			role = new Styling.StylistRole(data, s, roleGiver);
			break;
		case RoleType.Bartender:
			role = new Bartending.Bartender(data, s, roleGiver);
			break;
		case RoleType.Paparazzi:
			role = new RolePaparazzi(data, s, roleGiver);
			break;
		case RoleType.Bouncer:
			role = new Bouncer(data, s, roleGiver);
			break;
		case RoleType.Pianist:
			role = new Pianist(data, s, roleGiver);
			break;
		case RoleType.Deer:
			role = new Deer(data, s, roleGiver);
			break;
		case RoleType.Raccoon:
			role = new Raccoon(data, s, roleGiver);
			break;
		case RoleType.Proprietor:
			role = new Proprietor(data, s, roleGiver);
			break;
		case RoleType.KissingBoothAttendantFemale:
		case RoleType.KissingBoothAttendantMale:
			role = new KissingBoothAttendant(data, s, roleGiver);
			break;
		case RoleType.BaristaBarTender:
			role = new BaristaBarTender(data, s, roleGiver);
			break;
		case RoleType.UniversityMascot:
			role = new UniversityMascotRole(data, s, roleGiver);
			break;
		case RoleType.CafeteriaWaiter:
			role = new CafeteriaWaiter(data, s, roleGiver);
			break;
		case RoleType.FutureHobo:
			role = new FutureHobo(data, s, roleGiver);
			break;
		case RoleType.TimeTraveler:
			role = new TimeTravelerRole(data, s, roleGiver);
			break;
		default:
			role = new Role(data, s, roleGiver);
			break;
		}
		role.StartRole();
		return role;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
