using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActiveCareer;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.Moving;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Island;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Rewards;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Tasks;
using Sims3.Gameplay.TimeTravel;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.Controller.HUD;
using Sims3.UI.Dialogs;
using Sims3.UI.HUD;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.UI;

public class HudModel : IHudModel
{
	public class UIRelationship : IRelationship
	{
		private string mSimName;

		private ulong mSimDescID;

		private ObjectGuid mSimGuid;

		private float mValue;

		private float mLastChange;

		private string mEntry;

		private string mSTCEntry;

		private LongTermRelationshipTypes mCurrentLTRName;

		private string mCurrentLTRNameLocalized;

		private string mFamilialString;

		private RelationshipCategory mType;

		private string mCoworkerTitle = string.Empty;

		private bool mIsPetRelationship;

		private bool mIsPetToPetRelationship;

		private bool mDisabledLook;

		private bool mAreRoommates;

		public bool AreRoommates => mAreRoommates;

		public string SimName => mSimName;

		public ulong SimDescID => mSimDescID;

		public ObjectGuid SimGuid => mSimGuid;

		public float Value => mValue;

		public float LastChange => mLastChange;

		public string Entry => mEntry;

		public string STCEntry => mSTCEntry;

		public LongTermRelationshipTypes CurrentLTRName => mCurrentLTRName;

		public string CurrentLTRNameLocalized => mCurrentLTRNameLocalized;

		public string FamilialString => mFamilialString;

		public RelationshipCategory Type => mType;

		public string CoworkerTitle => mCoworkerTitle;

		public bool IsPetRelationship => mIsPetRelationship;

		public bool IsPetToPetRelationship => mIsPetToPetRelationship;

		public bool DisabledLook => mDisabledLook;

		public UIRelationship(Relationship r, Sim ourSim)
		{
			Sim otherSim = r.GetOtherSim(ourSim);
			SimDescription otherSimDescription = r.GetOtherSimDescription(ourSim.SimDescription);
			mSimDescID = otherSimDescription.SimDescriptionId;
			mSimName = otherSimDescription.FullName;
			mSimGuid = otherSim?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
			mValue = r.LTR.Liking;
			mLastChange = r.LTR.LastChange;
			mIsPetRelationship = r.IsPetRelationship;
			mIsPetToPetRelationship = r.IsPetToPetRelationship;
			mDisabledLook = GameStates.IsEarlyDepartureSim(mSimDescID) || otherSimDescription.IsDroppingOut || ParentsLeavingTownSituation.IsSimOnFreeVacation(mSimDescID) || otherSimDescription.IsAwayForPassport || (otherSimDescription.Household != null && otherSimDescription.Household.IsAlienHousehold && (otherSim == null || otherSim.HasBeenDestroyed || otherSim.CurrentInteraction is Sim.GoToVirtualHome.GoToVirtualHomeInternal)) || (otherSimDescription.IsEnrolledInBoardingSchool() && (otherSimDescription.CreatedSim == null || otherSimDescription.CreatedSim.CurrentInteraction is PoliceSituation.Wait));
			LTRData lTRData = LTRData.Get(r.LTR.CurrentLTR);
			mCurrentLTRName = r.LTR.CurrentLTR;
			mEntry = lTRData.GetRelationshipText(ourSim.SimDescription, otherSimDescription);
			mCurrentLTRNameLocalized = lTRData.GetName(ourSim.SimDescription, otherSimDescription);
			mFamilialString = ourSim.SimDescription.GetMyFamilialDescriptionFor(otherSimDescription);
			ShortTermContext sTC = r.STC;
			STCData sTCData = STCData.Get(sTC.CurrentSTC);
			if (sTCData != null)
			{
				if (!sTC.IsPerceivedSim(otherSimDescription))
				{
					mSTCEntry = sTCData.Text(ourSim.SimDescription, otherSimDescription);
				}
				else if (sTCData.IsSymmetric)
				{
					mSTCEntry = sTCData.Text(ourSim.SimDescription, otherSimDescription);
				}
				else
				{
					mSTCEntry = sTCData.PassiveText(ourSim.SimDescription, otherSimDescription);
				}
			}
			else
			{
				mSTCEntry = string.Empty;
			}
			mType = RelationshipCategory.kJustKnown;
			if (r.AreFriendsOrRomantic())
			{
				mType |= RelationshipCategory.kFriend;
			}
			if (ourSim.CareerManager != null)
			{
				Occupation occupation = ourSim.CareerManager.Occupation;
				if (occupation != null && occupation.Coworkers != null)
				{
					foreach (SimDescription coworker in occupation.Coworkers)
					{
						if (coworker == otherSimDescription)
						{
							mType |= RelationshipCategory.kCoworker;
							mCoworkerTitle = occupation.GetCurLevelCoworkerTitle(coworker);
							break;
						}
					}
				}
				if (ourSim.CareerManager.Occupation != null && otherSimDescription == ourSim.CareerManager.Occupation.Boss)
				{
					mType |= RelationshipCategory.kBoss;
				}
				if (ourSim.CareerManager.OccupationAsAcademicCareer != null && ourSim.OccupationAsAcademicCareer.DegreeInformation != null && otherSimDescription == AcademicCareer.GetProfessorForMajor(ourSim.OccupationAsAcademicCareer.DegreeInformation.AcademicDegreeName))
				{
					mType |= RelationshipCategory.kProfessor;
				}
			}
			if (ourSim.Household != null && ourSim.Household.CurrentMembers != null && ourSim.Household.AllSimDescriptions != null)
			{
				foreach (SimDescription allSimDescription in ourSim.Household.AllSimDescriptions)
				{
					if (allSimDescription == otherSimDescription)
					{
						mType |= RelationshipCategory.kRelative;
					}
				}
			}
			if (otherSim != null && ourSim.LotHome != null)
			{
				List<SimInfo> householdVisitors = Responder.Instance.HudModel.GetHouseholdVisitors();
				foreach (SimInfo item in householdVisitors)
				{
					if (otherSim.ObjectId == item.mGuid && otherSim.LotCurrent.LotId == ourSim.LotHome.LotId)
					{
						if (!OccultImaginaryFriend.TryGetOccultFromSim(otherSim, out var occult) || occult.IsReal)
						{
							mType |= RelationshipCategory.kVisitors;
						}
						break;
					}
				}
			}
			mAreRoommates = r.AreRoommates();
			if (ourSim.SimDescription.IsVampire && ourSim.OccultManager.GetOccultType(OccultTypes.Vampire) is OccultVampire occultVampire && occultVampire.HuntedSimDescription == otherSimDescription)
			{
				mType |= RelationshipCategory.kHuntedByVampire;
			}
		}

		public UIRelationship(MiniSimDescription tsd, MiniRelationship tr)
		{
			mSimName = tsd.FullName;
			mSimDescID = tr.SimDescriptionId;
			mSimGuid = ObjectGuid.InvalidObjectGuid;
			mValue = tr.Value;
			mLastChange = tr.LastChange;
			mEntry = tr.Entry;
			mSTCEntry = tr.STCEntry;
			mCurrentLTRName = tr.CurrentLtr;
			mCurrentLTRNameLocalized = tr.CurrentLTRNameLocalized;
			mFamilialString = tr.FamilialString;
			mType = tr.Type;
			mCoworkerTitle = tr.CoworkerTitle;
			mIsPetRelationship = tr.IsPetRelationship;
			mIsPetToPetRelationship = tr.IsPetToPetRelationship;
			mDisabledLook = true;
			mAreRoommates = tr.AreRoommates();
		}

		public UIRelationship(GameObjectRelationship gor, bool ownerIsFemale, bool ownerIsHuman)
		{
			GameObjectDescription gameObjectDescription = gor.GameObjectDescription;
			mSimName = gameObjectDescription.FullName;
			mSimDescID = 0uL;
			mSimGuid = gameObjectDescription.GameObject.ObjectId;
			mValue = gor.CurrentLTRLiking;
			mLastChange = 0f;
			mSTCEntry = string.Empty;
			mFamilialString = string.Empty;
			mType = (gor.AreFriends() ? RelationshipCategory.kFriend : RelationshipCategory.kJustKnown);
			mIsPetRelationship = false;
			mIsPetToPetRelationship = false;
			mDisabledLook = false;
			mCurrentLTRName = gor.CurrentLTR;
			LTRData lTRData = LTRData.Get(mCurrentLTRName);
			mCurrentLTRNameLocalized = lTRData.GetName(ownerIsFemale, ownerIsHuman, gameObjectDescription.IsFemale, gameObjectDescription.IsHuman, gameObjectDescription.Species);
			mEntry = mCurrentLTRNameLocalized;
		}
	}

	private class RewardTrait : IUIRewardTrait
	{
		public Trait GameplayTrait;

		private Sim mOwner;

		public string Name => GameplayTrait.TraitName(mOwner);

		public string Description => GameplayTrait.TraitDescription(mOwner);

		public ResourceKey ImageKey => GameplayTrait.IconKey;

		public int Price => GameplayTrait.Score;

		public bool HideIfDisabled => GameplayTrait.HideFromUiIfDisabled;

		public LifetimeRewardCategories LifetimeRewardCategory => GameplayTrait.LifetimeRewardCategory;

		public RewardTrait(Trait trait, Sim owner)
		{
			GameplayTrait = trait;
			mOwner = owner;
		}

		public bool IsSameAs(IUIRewardTrait trait)
		{
			if (!(trait is RewardTrait rewardTrait))
			{
				return false;
			}
			return GameplayTrait.Guid == rewardTrait.GameplayTrait.Guid;
		}

		public override string ToString()
		{
			return GameplayTrait.ToString();
		}

		public bool IsTraitDisabled()
		{
			if (GameplayTrait.Guid == TraitNames.CloneMe && !Household.ActiveHousehold.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human))
			{
				return true;
			}
			if (GameplayTrait.Guid == TraitNames.CloneMePet && !Household.ActiveHousehold.CanAddSpeciesToHousehold(CASAgeGenderFlags.Dog))
			{
				return true;
			}
			if (GameplayTrait.Guid == TraitNames.LungsOfSteel && PlumbBob.SelectedActor.SimDescription.IsMermaid)
			{
				return true;
			}
			if (GameplayTrait.Guid == TraitNames.HiddenIslandMap && UnchartedIslandMarker.GetRemainingMarkerCount(UnchartedIslandMarker.DiscoveryType.TreasureHunt) == 0)
			{
				return true;
			}
			if (GameplayTrait.RequiredChip != TraitChipName.Undefined && PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.SimDescription.TraitChipManager != null && !PlumbBob.SelectedActor.SimDescription.TraitChipManager.HasElement((ulong)GameplayTrait.RequiredChip))
			{
				return true;
			}
			return false;
		}

		public bool HasRequiredChip(out string chipName)
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor.SimDescription.TraitChipManager != null && GameplayTrait.RequiredChip != TraitChipName.Undefined && !selectedActor.SimDescription.TraitChipManager.HasElement((ulong)GameplayTrait.RequiredChip))
			{
				chipName = Localization.LocalizeString(TraitChipManager.GetStaticElement(GameplayTrait.RequiredChip).TraitChipNameKey);
				return true;
			}
			chipName = string.Empty;
			return false;
		}
	}

	private class AdventureReward : IUIAdventureReward
	{
		private AdventureRewards.AdventureRewardInfo mRewardInfo;

		public string Guid => mRewardInfo.Guid;

		public string Name => Localization.LocalizeString(mRewardInfo.Name);

		public string Description => Localization.LocalizeString(mRewardInfo.Description);

		public ThumbnailKey ThumbKey => mRewardInfo.ThumbKey;

		public int AncientCoinCost => mRewardInfo.AncientCoinCost;

		public int VisaLevelRequired => mRewardInfo.VisaLevelRequired;

		public WorldName WorldRequired => mRewardInfo.WorldRequired;

		public AdventureReward(AdventureRewards.AdventureRewardInfo rewardInfo)
		{
			mRewardInfo = rewardInfo;
		}

		public override string ToString()
		{
			return Localization.LocalizeString(mRewardInfo.Name);
		}
	}

	private class AdventureTrackedStat : AdventureJournalDialog.IAdventureTrackedStat
	{
		private string mDescription;

		private string mValue;

		public string Description => mDescription;

		public string Value => mValue;

		public AdventureTrackedStat(string description, string value)
		{
			mDescription = description;
			mValue = value;
		}
	}

	private class AdventureJournalAboutPageInfoClass : AdventureJournalDialog.IAdventureJournalAboutPageInfo
	{
		private const string sLocalizationKey = "Gameplay/UI/HudModel/AdventureJournalAboutPageInfoClass";

		private WorldName mWorldName;

		private Sim mActiveActor;

		private List<AdventureJournalDialog.IAdventureTrackedStat> mStats;

		private IHudModel mHudModel;

		public string ButtonText => mWorldName switch
		{
			WorldName.China => LocalizeString("AboutChina"), 
			WorldName.Egypt => LocalizeString("AboutEgypt"), 
			_ => LocalizeString("AboutFrance"), 
		};

		public string Description => mWorldName switch
		{
			WorldName.China => LocalizeString("AboutChinaDescription"), 
			WorldName.Egypt => LocalizeString("AboutEgyptDescription"), 
			_ => LocalizeString("AboutFranceDescription"), 
		};

		public string VisaTitle => LocalizeString("AboutWorldVisaTitle", mHudModel.LocationName(mWorldName));

		public string VisaLevelText => mActiveActor.VisaManager.GetVisaLevelName(mWorldName);

		public string VisaText => LocalizeString("VisaLevelDaysAllowed", mActiveActor.VisaManager.GetMaxTripDuration(mWorldName));

		public int VisaLevel => Math.Max(0, mActiveActor.VisaManager.GetVisaLevel(mWorldName));

		public int VisaProgress => (int)Math.Max(0f, mActiveActor.VisaManager.GetVisaProgress(mWorldName) * 100f);

		public int OpportunityIndex => mWorldName switch
		{
			WorldName.China => 3, 
			WorldName.Egypt => 4, 
			_ => 5, 
		};

		public WorldName WorldName => mWorldName;

		public List<AdventureJournalDialog.IAdventureTrackedStat> Stats => mStats;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/UI/HudModel/AdventureJournalAboutPageInfoClass:" + name, parameters);
		}

		public AdventureJournalAboutPageInfoClass(WorldName worldName)
		{
			mWorldName = worldName;
			mActiveActor = Sim.ActiveActor;
			mHudModel = Responder.Instance.HudModel;
			mStats = new List<AdventureJournalDialog.IAdventureTrackedStat>();
			string text = mHudModel.LocationName(worldName);
			mStats.Add(new AdventureTrackedStat(LocalizeString("AboutWorldVisitCount", text), mActiveActor.VisaManager.GetWorldVisits(mWorldName).ToString()));
			int num = mActiveActor.VisaManager.GetDaysSpentInWorld(mWorldName);
			if (GameStates.IsOnVacation && GameUtils.GetCurrentWorld() == mWorldName)
			{
				num += GameStates.CurrentDayOfTrip - 1;
			}
			mStats.Add(new AdventureTrackedStat(LocalizeString("AboutWorldDaysSpent", text), num.ToString()));
			mStats.Add(new AdventureTrackedStat(LocalizeString("AboutWorldVacationHomesOwned", text), mActiveActor.Household.RealEstateManager.GetAllVacationHomesInWorld(worldName).Count.ToString()));
		}
	}

	private class FestivalTicketReward : IUIFestivalTicketReward
	{
		private FestivalTicketRewards.FestivalTicketRewardInfo mRewardInfo;

		public string MedatorName => mRewardInfo.MedatorName;

		public string LocName => Localization.LocalizeString(mRewardInfo.LocName);

		public string Description => Localization.LocalizeString(mRewardInfo.Description);

		public ThumbnailKey ThumbKey => mRewardInfo.ThumbKey;

		public int TicketCost => mRewardInfo.TicketCost;

		public Season SeasonAvailable => mRewardInfo.SeasonAvailable;

		public ProductVersion ProdVersion => mRewardInfo.ProdVersion;

		public FestivalTicketReward(FestivalTicketRewards.FestivalTicketRewardInfo rewardInfo)
		{
			mRewardInfo = rewardInfo;
		}

		public override string ToString()
		{
			return Localization.LocalizeString(mRewardInfo.LocName);
		}
	}

	private const float kLifetimeHappinessCheatIncrement = 500f;

	private const string sRewardLocalizationKey = "Gameplay/Objects/Rewards:";

	private Household mCurrentHousehold;

	private List<SimInfo> mSimList = new List<SimInfo>(8);

	private List<SimInfo> mVisitorList = new List<SimInfo>(8);

	private Sim mSavedCurrentSim;

	private IInventory mCurrentSecondaryInventory;

	private AlarmHandle mUpdateClockAlarm;

	private EventListener mOnHouseholdSelectedEvent;

	private EventListener mOnSelectedSimChangedEvent;

	private EventListener mOnRoomChangedEvent;

	private AlarmHandle mLunarUpdateAlram;

	private EventListener mOnSeasonTransitionEvent;

	public static List<LightGameObject> LightsToggledByDayNightMode;

	private HUDSimImageCache mSimImageCache = new HUDSimImageCache();

	private MusicMode mPausedMusicType;

	private BuildBuyDayNightMode mBuildBuyDayNightMode;

	private CommodityKind[] kMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.Hygiene,
		CommodityKind.Fun
	};

	private CommodityKind[] kVampireMotives = new CommodityKind[6]
	{
		CommodityKind.VampireThirst,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.Hygiene,
		CommodityKind.Fun
	};

	private CommodityKind[] kAlienMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.AlienBrainPower,
		CommodityKind.Social,
		CommodityKind.Hygiene,
		CommodityKind.Fun
	};

	private CommodityKind[] kMermaidMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.MermaidDermalHydration,
		CommodityKind.Fun
	};

	private CommodityKind[] kDogMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.DogDestruction,
		CommodityKind.Fun
	};

	private CommodityKind[] kCatMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.CatScratch,
		CommodityKind.Fun
	};

	private CommodityKind[] kHorseMotives = new CommodityKind[6]
	{
		CommodityKind.Hunger,
		CommodityKind.Bladder,
		CommodityKind.Energy,
		CommodityKind.Social,
		CommodityKind.HorseExercise,
		CommodityKind.HorseThirst
	};

	private CommodityKind[] kRobotMotives = new CommodityKind[6]
	{
		CommodityKind.BatteryPower,
		CommodityKind.Maintenence,
		CommodityKind.None,
		CommodityKind.Social,
		CommodityKind.Fun,
		CommodityKind.None
	};

	public bool CheatsEnabled => Cheats.sTestingCheatsEnabled;

	public bool CanEnableBuildBuy => InWorldState.CanEnableBuildBuy();

	public Sims3.SimIFace.Gameflow.GameSpeed CurrentGameSpeed
	{
		get
		{
			return Gameflow.CurrentGameSpeed;
		}
		set
		{
			Sims3.SimIFace.Gameflow.GameSpeed currentGameSpeed = Gameflow.CurrentGameSpeed;
			Gameflow.SetGameSpeed(value, Gameflow.SetGameSpeedContext.User);
			Sims3.SimIFace.Gameflow.GameSpeed currentGameSpeed2 = Gameflow.CurrentGameSpeed;
			if (currentGameSpeed2 != currentGameSpeed)
			{
				Tutorialette.TriggerLesson(Lessons.TimeControl, null);
				switch (currentGameSpeed2)
				{
				case Sims3.SimIFace.Gameflow.GameSpeed.Pause:
					Audio.StartSound("ui_button_pause");
					break;
				case Sims3.SimIFace.Gameflow.GameSpeed.Normal:
					Audio.StartSound("ui_button_play");
					break;
				case Sims3.SimIFace.Gameflow.GameSpeed.Double:
					Audio.StartSound("ui_button_fw");
					break;
				case Sims3.SimIFace.Gameflow.GameSpeed.Triple:
					Audio.StartSound("ui_button_ffw");
					break;
				case Sims3.SimIFace.Gameflow.GameSpeed.Skip:
					Audio.StartSound("ui_button_ffw_skip");
					break;
				}
			}
		}
	}

	public string TimeString
	{
		get
		{
			if (GameUtils.IsOnVacation())
			{
				return SimClockUtils.GetDisplayText();
			}
			return SimClockUtils.GetTextDayOfWeekAbrev() + " " + SimClockUtils.GetDisplayText();
		}
	}

	public int TimeStringChangeCounter => SimClock.TextChangeCounter;

	public int CurrentDay => SimClock.DayToInt(SimClock.CurrentDayOfWeek);

	public float CurrentTime => SimClock.HoursPassedOfDay;

	public string TimeTooltipString
	{
		get
		{
			if (GameUtils.IsOnVacation())
			{
				return Localization.LocalizeString("Gameplay/Utilities/SimClock:DayOfVacation", CurrentTripDay, MaxTripDays);
			}
			int num = SimClock.ElapsedCalendarWeeks() + 1;
			int num2 = SimClock.ElapsedCalendarDays() + 1 - 7 * (num - 1);
			long priorWorldTicksPlayed = GameStates.PriorWorldTicksPlayed;
			if (priorWorldTicksPlayed != 0)
			{
				int num3 = (int)SimClock.ConvertFromTicks(priorWorldTicksPlayed, TimeUnit.Weeks);
				int num4 = (int)SimClock.ConvertFromTicks(priorWorldTicksPlayed, TimeUnit.Days) - 7 * num3;
				num += num3;
				num2 += num4;
				if (num2 > 7)
				{
					num++;
					num2 -= 7;
				}
			}
			return Localization.LocalizeString("Gameplay/Utilities/SimClock:TimePlayed", num, num2);
		}
	}

	public int LotLevel => LotManager.ActiveLot?.CurrentLotDisplayLevel ?? (-1);

	public int RoofLevel => LotManager.ActiveLot?.RoofLevel ?? (-1);

	public WallMode WallMode
	{
		get
		{
			return LotManager.GetWallsViewMode() switch
			{
				301u => WallMode.WallsDown, 
				302u => WallMode.WallsCutaway, 
				_ => WallMode.WallsUp, 
			};
		}
		set
		{
			switch (value)
			{
			case WallMode.WallsUp:
				LotManager.SetWallsViewMode(300u);
				RemoveRoof();
				break;
			case WallMode.WallsCutaway:
				LotManager.SetWallsViewMode(302u);
				RemoveRoof();
				break;
			case WallMode.WallsDown:
				LotManager.SetWallsViewMode(301u);
				RemoveRoof();
				break;
			}
			IntroTutorial.StateComplete(TutorialStates.WallsChanged);
			OnWallModeChanged();
		}
	}

	public FloorGridMode FloorGridMode
	{
		get
		{
			eUIMessageID gridDisplayMode = (eUIMessageID)LotManager.GetGridDisplayMode();
			eUIMessageID eUIMessageID = gridDisplayMode;
			if (eUIMessageID == eUIMessageID.kFloorGridDisplayModeInside)
			{
				return FloorGridMode.Inside;
			}
			return FloorGridMode.Normal;
		}
		set
		{
			eUIMessageID gridDisplayMode = ((value != FloorGridMode.Inside) ? eUIMessageID.kFloorGridDisplayModeNormal : eUIMessageID.kFloorGridDisplayModeInside);
			LotManager.SetGridDisplayMode((uint)gridDisplayMode);
		}
	}

	public BuildBuyDayNightMode BuildBuyDayNightMode
	{
		get
		{
			return mBuildBuyDayNightMode;
		}
		set
		{
			mBuildBuyDayNightMode = value;
			if (value == BuildBuyDayNightMode.Flipped)
			{
				UserToolUtils.UserToolGeneric(501u, new ResourceKey(0uL, 0u, 0u));
				Lot activeLot = LotManager.ActiveLot;
				if (activeLot == null)
				{
					return;
				}
				LightGameObject[] objects = activeLot.GetObjects<LightGameObject>();
				foreach (LightGameObject lightGameObject in objects)
				{
					if (lightGameObject.RoomId >= 0 && !TombRoomManager.IsObjectInATombOrHiddenRoom(lightGameObject) && !lightGameObject.IsLightOn())
					{
						lightGameObject.SwitchLight(turnOn: true, setUserControlled: false);
						if (LightsToggledByDayNightMode == null)
						{
							LightsToggledByDayNightMode = new List<LightGameObject>();
						}
						LightsToggledByDayNightMode.Add(lightGameObject);
					}
				}
			}
			else
			{
				UserToolUtils.UserToolGeneric(500u, new ResourceKey(0uL, 0u, 0u));
			}
		}
	}

	public ObjectGuid TerrainObjectGuid => new ObjectGuid(4294967297uL);

	public bool CurrentHouseholdExists
	{
		get
		{
			if (PlumbBob.SelectedActor != null)
			{
				return PlumbBob.SelectedActor.Household != null;
			}
			return false;
		}
	}

	public int HouseholdFunds
	{
		get
		{
			if (mCurrentHousehold != null)
			{
				return mCurrentHousehold.FamilyFunds;
			}
			return 0;
		}
		set
		{
			if (mCurrentHousehold != null)
			{
				mCurrentHousehold.SetFamilyFunds(value);
			}
		}
	}

	public int MoodValueMin => MoodManager.kMoodMinValue;

	public int MoodValueMax => MoodManager.kMoodSuperBarEnd;

	public int MoodValueLifetimeRewards => MoodManager.kMoodSuperBarStart;

	public float[] MotiveValueMins
	{
		get
		{
			float[] array = new float[6];
			for (int i = 0; i < 6; i++)
			{
				array[i] = MotiveTuning.GetTuning(GetMotive(mSavedCurrentSim, (uint)i))?.Min ?? 0f;
			}
			return array;
		}
	}

	public float[] MotiveValueMaxs
	{
		get
		{
			float[] array = new float[6];
			for (int i = 0; i < 6; i++)
			{
				array[i] = MotiveTuning.GetTuning(GetMotive(mSavedCurrentSim, (uint)i))?.Max ?? 0f;
			}
			return array;
		}
	}

	public string GoHomeButtonTooltip
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			Lot lot = activeActor?.LotHome;
			if (lot != null)
			{
				if (GameUtils.IsOnVacation())
				{
					if (lot.IsBaseCampLotType)
					{
						return Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Skewer:GoToBaseCamp");
					}
					return Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Skewer:GoToVacationHome");
				}
				if (activeActor.IsHuman && activeActor.SimDescription.TeenOrAbove && activeActor.IsAtHome && Houseboat.IsHouseboatLotAndCanReturnToPort(lot))
				{
					return Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Skewer:ReturnToPort");
				}
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Skewer:GoPlaces");
		}
	}

	public string ViewHomeButtonTooltip
	{
		get
		{
			if (Sim.ActiveActor != null && Sim.ActiveActor.LotHome != null && Sim.ActiveActor.LotHome.IsBaseCampLotType)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/HUD/Puck:LotViewBaseCamp");
			}
			if (GameUtils.IsOnVacation())
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/HUD/Puck:LotViewVacationHome");
			}
			return Responder.Instance.LocalizationModel.LocalizeString(13898588515390057607uL);
		}
	}

	public CASAgeGenderFlags SimAge
	{
		get
		{
			if (mSavedCurrentSim != null && mSavedCurrentSim.SimDescription != null)
			{
				return mSavedCurrentSim.SimDescription.Age;
			}
			return CASAgeGenderFlags.None;
		}
	}

	public Zodiac SimZodiacSign
	{
		get
		{
			if (mSavedCurrentSim != null && mSavedCurrentSim.SimDescription != null)
			{
				return mSavedCurrentSim.SimDescription.Zodiac;
			}
			return Zodiac.Unset;
		}
	}

	public List<string> SimFavorites
	{
		get
		{
			List<string> list = new List<string>(3);
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null)
				{
					if (simDescription.mFavouriteMusicType != FavoriteMusicType.None)
					{
						list.Add(CASCharacter.GetFavoriteMusic(simDescription.mFavouriteMusicType));
					}
					if (simDescription.mFavouriteFoodType != FavoriteFoodType.None)
					{
						list.Add(CASCharacter.GetFavoriteFood(simDescription.mFavouriteFoodType));
					}
					if (simDescription.mFavouriteColor != Color.Preset.None)
					{
						list.Add(CASCharacter.GetFavoriteColor(simDescription.mFavouriteColor));
					}
				}
			}
			return list;
		}
	}

	public List<UIImage> SimFavoritesImages
	{
		get
		{
			List<UIImage> list = new List<UIImage>(3);
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null)
				{
					if (simDescription.mFavouriteMusicType != FavoriteMusicType.None)
					{
						list.Add(CASCharacter.GetFavoriteMusicSmallIcon(simDescription.mFavouriteMusicType));
					}
					if (simDescription.mFavouriteFoodType != FavoriteFoodType.None)
					{
						list.Add(CASCharacter.GetFavoriteFoodSmallIcon(simDescription.mFavouriteFoodType));
					}
					if (simDescription.mFavouriteColor != Color.Preset.None)
					{
						list.Add(CASCharacter.GetFavoriteColorIcon(simDescription.mFavouriteColor, bLarge: false));
					}
				}
			}
			return list;
		}
	}

	public List<ITraitEntryInfo> SimTraits
	{
		get
		{
			List<ITraitEntryInfo> list = null;
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null && simDescription.TraitManager.List.Count > 0)
				{
					list = new List<ITraitEntryInfo>(simDescription.TraitManager.List.Count);
					foreach (Trait item in simDescription.TraitManager.List)
					{
						if (item.IsVisible && !item.IsReward)
						{
							list.Add(item);
						}
					}
				}
			}
			return list;
		}
	}

	public List<ITraitEntryInfo> RobotChips
	{
		get
		{
			List<ITraitEntryInfo> list = null;
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null && simDescription.TraitChipManager != null && simDescription.TraitChipManager.Count > 0)
				{
					list = new List<ITraitEntryInfo>(simDescription.TraitChipManager.Count);
					foreach (TraitChip installedTraitChip in simDescription.TraitChipManager.GetInstalledTraitChips())
					{
						list.Add(installedTraitChip);
					}
				}
			}
			return list;
		}
	}

	public bool RobotSkillsEnabled
	{
		get
		{
			SimDescription simDescription = mSavedCurrentSim.SimDescription;
			if (simDescription != null && simDescription.TraitChipManager != null && (simDescription.TraitChipManager.HasElement(7uL) || simDescription.TraitChipManager.HasElement(1uL) || simDescription.TraitChipManager.HasElement(2uL) || simDescription.TraitChipManager.HasElement(3uL) || simDescription.TraitChipManager.HasElement(4uL) || simDescription.TraitChipManager.HasElement(5uL) || simDescription.TraitChipManager.HasElement(6uL)))
			{
				return true;
			}
			return false;
		}
	}

	public bool RobotCareerEnabled
	{
		get
		{
			if (mSavedCurrentSim.CareerManager.OccupationAsAcademicCareer != null)
			{
				return true;
			}
			SimDescription simDescription = mSavedCurrentSim.SimDescription;
			if (simDescription != null && simDescription.TraitChipManager != null && simDescription.TraitChipManager.HasElement(12uL))
			{
				return true;
			}
			return false;
		}
	}

	public bool RobotOpportunitiesEnabled
	{
		get
		{
			SimDescription simDescription = mSavedCurrentSim.SimDescription;
			if (simDescription != null && simDescription.TraitChipManager != null && simDescription.TraitChipManager.HasElement(11uL))
			{
				return true;
			}
			return false;
		}
	}

	public bool RobotSocialMotiveEnabled
	{
		get
		{
			SimDescription simDescription = mSavedCurrentSim.SimDescription;
			if (simDescription != null)
			{
				return TraitChip.HasSocialEnablingChip(simDescription);
			}
			return false;
		}
	}

	public bool RobotFunMotiveEnabled
	{
		get
		{
			SimDescription simDescription = mSavedCurrentSim.SimDescription;
			if (simDescription != null && simDescription.TraitChipManager != null && simDescription.TraitChipManager.HasElement(11uL))
			{
				return true;
			}
			return false;
		}
	}

	public ITraitEntryInfo SimUniversityGraduateTrait
	{
		get
		{
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null)
				{
					return simDescription.TraitManager.UniversityGraduateTrait;
				}
			}
			return null;
		}
	}

	public ITraitEntryInfo SimSocialGroupTrait
	{
		get
		{
			if (mSavedCurrentSim != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (simDescription != null)
				{
					return simDescription.TraitManager.SocialGroupTrait;
				}
			}
			return null;
		}
	}

	public float SimDaysTillAgeUp
	{
		get
		{
			float result = -1f;
			if (mSavedCurrentSim != null && mSavedCurrentSim.SimDescription != null)
			{
				float agingYearsSinceLastAgeTransition = mSavedCurrentSim.SimDescription.AgingYearsSinceLastAgeTransition;
				result = AgingManager.Singleton.AgingYearsToSimDays(agingYearsSinceLastAgeTransition);
			}
			return result;
		}
	}

	public float SimDaysRemainingInAge
	{
		get
		{
			float result = 1f;
			if (mSavedCurrentSim != null && mSavedCurrentSim.SimDescription != null && AgingManager.Singleton != null)
			{
				if (SimAge == CASAgeGenderFlags.Elder)
				{
					AgingState agingState = mSavedCurrentSim.SimDescription.AgingState;
					if (agingState != null)
					{
						result = agingState.MinimumElderLifeSpanInSimDays;
					}
					else
					{
						float currentAgingStageLength = AgingManager.Singleton.GetCurrentAgingStageLength(mSavedCurrentSim.SimDescription);
						result = AgingManager.Singleton.AgingYearsToSimDays(currentAgingStageLength);
					}
				}
				else
				{
					float currentAgingStageLength2 = AgingManager.Singleton.GetCurrentAgingStageLength(mSavedCurrentSim.SimDescription);
					result = AgingManager.Singleton.AgingYearsToSimDays(currentAgingStageLength2);
				}
			}
			return result;
		}
	}

	public string DaysTillAgingUp
	{
		get
		{
			string result = string.Empty;
			if (mSavedCurrentSim != null && mSavedCurrentSim.SimDescription != null)
			{
				SimDescription simDescription = mSavedCurrentSim.SimDescription;
				if (!simDescription.AgingEnabled)
				{
					result = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Simology:NeverAgeUp");
				}
				else if (simDescription.IsFrankenstein)
				{
					result = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/Simology:SimBotDaysOldText");
				}
				else if (simDescription.AdultOrBelow)
				{
					float agingYearsSinceLastAgeTransition = simDescription.AgingYearsSinceLastAgeTransition;
					if (agingYearsSinceLastAgeTransition != -1f)
					{
						agingYearsSinceLastAgeTransition = AgingManager.Singleton.AgingYearsToSimDays(agingYearsSinceLastAgeTransition);
						float currentAgingStageLength = AgingManager.Singleton.GetCurrentAgingStageLength(simDescription);
						currentAgingStageLength = AgingManager.Singleton.AgingYearsToSimDays(currentAgingStageLength);
						int num = Math.Max(0, (int)Math.Ceiling(currentAgingStageLength - agingYearsSinceLastAgeTransition));
						result = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Hud/Simology:DaysTillAgeUp", num);
					}
				}
				else
				{
					int num2 = Math.Max(0, (int)Math.Floor(AgingManager.Singleton.GetCurrentAgeInDays(simDescription)));
					result = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Hud/Simology:DaysOld", num2);
				}
			}
			return result;
		}
	}

	public ulong SimCurrentActiveTrait
	{
		get
		{
			ulong result = 0uL;
			if (mSavedCurrentSim != null && mSavedCurrentSim.Autonomy != null)
			{
				result = (ulong)mSavedCurrentSim.Autonomy.TraitToDisplay;
			}
			return result;
		}
	}

	public List<ISkillJournalEntry> SkillPanelEntries
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				return selectedActor.SkillManager.SkillPanelEntries;
			}
			return new List<ISkillJournalEntry>();
		}
	}

	public List<ISkillJournalEntry> SkillJournalEntries
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				return selectedActor.SkillManager.SkillJournalEntries;
			}
			return new List<ISkillJournalEntry>();
		}
	}

	public ICelebrityJournalEntry CelebrityJournalEntry => PlumbBob.SelectedActor?.CelebrityManager.CelebrityJournalEntry;

	public uint LowestVisibleCelebrityLevel => CelebrityManager.LowestVisibleLevel;

	public bool ShowCelebrityButtonGlow => CelebrityManager.PlayerHasObtainedCelebrityStatus == 3;

	public Dictionary<IMiniSimDescription, IRelationship> CurrentRelationships
	{
		get
		{
			Dictionary<IMiniSimDescription, IRelationship> dictionary = new Dictionary<IMiniSimDescription, IRelationship>();
			if (GameStates.IsTravelling)
			{
				return dictionary;
			}
			if (mSavedCurrentSim != null && PlumbBob.SelectedActor != null)
			{
				bool flag = GameUtils.IsInstalled(ProductVersion.EP5);
				foreach (Relationship relationship in mSavedCurrentSim.SocialComponent.Relationships)
				{
					SimDescription otherSimDescription = relationship.GetOtherSimDescription(mSavedCurrentSim.SimDescription);
					if (otherSimDescription == null || !otherSimDescription.IsValidDescription || (otherSimDescription.Household != null && otherSimDescription.Household.IsPreviousTravelerHousehold) || otherSimDescription.IsBonehilda)
					{
						continue;
					}
					if (otherSimDescription.CASGenealogy.IsAlive())
					{
						Service createdByService = otherSimDescription.CreatedByService;
						bool flag2 = false;
						if (createdByService != null)
						{
							ServiceType serviceType = createdByService.ServiceType;
							if (serviceType == ServiceType.GrimReaper)
							{
								flag2 = true;
							}
						}
						OccultGenie occultGenie = null;
						if (otherSimDescription.CreatedSim != null && otherSimDescription.CreatedSim.OccultManager != null)
						{
							occultGenie = otherSimDescription.CreatedSim.OccultManager.GetOccultType(OccultTypes.Genie) as OccultGenie;
						}
						if (flag2 || otherSimDescription.IsTombMummy)
						{
							Sim createdSim = otherSimDescription.CreatedSim;
							if (createdSim != null && createdSim.LotCurrent == mSavedCurrentSim.LotCurrent)
							{
								dictionary.Add(relationship.GetOtherSimDescription(mSavedCurrentSim.SimDescription), new UIRelationship(relationship, mSavedCurrentSim));
							}
						}
						else if (!otherSimDescription.IsWildAnimal && (!otherSimDescription.IsGenie || occultGenie != null))
						{
							dictionary.Add(relationship.GetOtherSimDescription(mSavedCurrentSim.SimDescription), new UIRelationship(relationship, mSavedCurrentSim));
						}
					}
					else if (otherSimDescription.IsGhost)
					{
						Sim createdSim2 = otherSimDescription.CreatedSim;
						if (createdSim2 != null && (createdSim2.IsSelectable || createdSim2.LotCurrent == mSavedCurrentSim.LotCurrent))
						{
							dictionary.Add(relationship.GetOtherSimDescription(mSavedCurrentSim.SimDescription), new UIRelationship(relationship, mSavedCurrentSim));
						}
					}
				}
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(mSavedCurrentSim.SimDescription.SimDescriptionId);
				if (miniSimDescription != null)
				{
					foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
					{
						MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(miniRelationship.SimDescriptionId);
						if ((flag || miniSimDescription2 != null) && (flag || !miniSimDescription2.IsPet) && miniSimDescription2 != null && miniSimDescription2.IsContactable && (miniSimDescription2.mDeathStyle == SimDescription.DeathType.None || miniSimDescription2.IsPlayableGhost) && !miniSimDescription2.Instantiated)
						{
							dictionary.Add(miniSimDescription2, new UIRelationship(miniSimDescription2, miniRelationship));
						}
					}
				}
				if (!GameUtils.IsOnVacation())
				{
					List<GameObjectRelationship> gameObjectRelationships = mSavedCurrentSim.SimDescription.GameObjectRelationships;
					if (gameObjectRelationships != null)
					{
						bool isFemale = mSavedCurrentSim.IsFemale;
						bool isHuman = mSavedCurrentSim.IsHuman;
						foreach (GameObjectRelationship item in gameObjectRelationships)
						{
							dictionary.Add(item.GameObjectDescription, new UIRelationship(item, isFemale, isHuman));
						}
					}
				}
			}
			return dictionary;
		}
	}

	public ISimDescription TalkedToSimDesc
	{
		get
		{
			if (PlumbBob.SelectedActor == null || PlumbBob.SelectedActor.SocialComponent == null)
			{
				return null;
			}
			Sim lastTalkingTo = PlumbBob.SelectedActor.LastTalkingTo;
			if (lastTalkingTo != null && !lastTalkingTo.HasBeenDestroyed && PlumbBob.SelectedActor.IsSocializing)
			{
				return lastTalkingTo.SimDescription;
			}
			return null;
		}
	}

	public ThumbnailKey TalkedToSimThumbnail
	{
		get
		{
			if (PlumbBob.SelectedActor == null || PlumbBob.SelectedActor.SocialComponent == null)
			{
				return ThumbnailKey.kInvalidThumbnailKey;
			}
			Sim lastTalkingTo = PlumbBob.SelectedActor.LastTalkingTo;
			if (lastTalkingTo != null && !lastTalkingTo.HasBeenDestroyed && PlumbBob.SelectedActor.IsSocializing)
			{
				return lastTalkingTo.GetThumbnailKey();
			}
			return ThumbnailKey.kInvalidThumbnailKey;
		}
	}

	public List<IUIRewardTrait> CurrentSimsRewardTraits
	{
		get
		{
			List<IUIRewardTrait> list = new List<IUIRewardTrait>();
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				TraitManager traitManager = selectedActor.TraitManager;
				foreach (Trait rewardTrait in traitManager.RewardTraits)
				{
					list.Add(new RewardTrait(rewardTrait, selectedActor));
				}
			}
			return list;
		}
	}

	public Dictionary<string, List<IUIRewardTrait>> AllAvailableRewardTraits
	{
		get
		{
			Dictionary<string, List<IUIRewardTrait>> dictionary = new Dictionary<string, List<IUIRewardTrait>>();
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				TraitManager traitManager = selectedActor.TraitManager;
				CASAgeGenderFlags age = selectedActor.SimDescription.Age;
				CASAGSAvailabilityFlags cagsFlags = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(age | selectedActor.SimDescription.Species);
				foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
				{
					if (!getDictionaryTrait.IsReward || !GameUtils.IsInstalled(getDictionaryTrait.ProductVersion) || selectedActor.TraitManager.IsAcademicTrait(getDictionaryTrait.Guid) || (getDictionaryTrait.Guid == TraitNames.ChangeLifetimeWish && selectedActor.SimDescription.HasCompletedLifetimeWish) || (getDictionaryTrait.Guid == TraitNames.FertilityTreatment && age == CASAgeGenderFlags.Elder) || (getDictionaryTrait.Guid == TraitNames.FastMetabolism && selectedActor.IsSimBot))
					{
						continue;
					}
					if (getDictionaryTrait.Guid == TraitNames.YoungAgain)
					{
						OccultManager occultManager = selectedActor.OccultManager;
						if (occultManager.HasAnyOccultType() && (occultManager.HasOccultType(OccultTypes.Frankenstein) || (OccultImaginaryFriend.TryGetOccultFromSim(selectedActor, out var occult) && !occult.IsReal)))
						{
							continue;
						}
					}
					if (getDictionaryTrait.TraitValidForAgeSpecies(cagsFlags) && ((getDictionaryTrait.Guid != TraitNames.CloneMe && getDictionaryTrait.Guid != TraitNames.CloneMePet) || !selectedActor.OccultManager.HasAnyOccultType()) && (selectedActor.OccultManager == null || ((getDictionaryTrait.OccultAvailabiltiyFlag != OccultTypes.None || !selectedActor.OccultManager.HasAnyOccultType()) && (getDictionaryTrait.OccultAvailabiltiyFlag == (OccultTypes)4294967295u || (getDictionaryTrait.OccultAvailabiltiyFlag & selectedActor.OccultManager.CurrentOccultTypes) != OccultTypes.None))) && (getDictionaryTrait.Guid != TraitNames.HonoraryDegree || ((selectedActor.DegreeManager == null || !selectedActor.DegreeManager.HasCompletedAllDegrees()) && !GameUtils.IsUniversityWorld() && !selectedActor.SimDescription.TeenOrBelow)) && (getDictionaryTrait.AllowOnRobots || !selectedActor.SimDescription.IsEP11Bot) && (!getDictionaryTrait.RobotOnly || selectedActor.SimDescription.IsEP11Bot) && !traitManager.HasElement(getDictionaryTrait.Guid))
					{
						string key = getDictionaryTrait.CasGroup.ToString();
						if (!dictionary.TryGetValue(key, out var value))
						{
							value = new List<IUIRewardTrait>();
							dictionary.Add(key, value);
						}
						value.Add(new RewardTrait(getDictionaryTrait, selectedActor));
					}
				}
			}
			return dictionary;
		}
	}

	public int CurrentLifetimePoints
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				return (int)selectedActor.SimDescription.SpendableHappiness;
			}
			return 0;
		}
		set
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				int num = (int)selectedActor.SimDescription.SpendableHappiness;
				float num2 = num - value;
				if (num2 > 0f)
				{
					selectedActor.SimDescription.SpendLifetimeHappiness(num2);
				}
				else
				{
					selectedActor.SimDescription.IncrementLifetimeHappiness(num2);
				}
			}
		}
	}

	public int TotalLifetimePoints
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				return (int)selectedActor.SimDescription.LifetimeHappiness;
			}
			return 0;
		}
	}

	public List<IUIAdventureReward> AllAvailableAdventureRewards
	{
		get
		{
			List<IUIAdventureReward> list = new List<IUIAdventureReward>();
			foreach (AdventureRewards.AdventureRewardInfo value in AdventureRewards.sAdventureRewardList.Values)
			{
				if (value.WorldRequired == WorldName.Undefined || value.WorldRequired == GameUtils.GetCurrentWorld())
				{
					list.Add(new AdventureReward(value));
				}
			}
			return list;
		}
	}

	public IOccupationEntry CurrentOccupation
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				if (selectedActor.CareerManager.Occupation == null && selectedActor.CareerManager.RetiredCareer != null)
				{
					return selectedActor.CareerManager.RetiredCareer;
				}
				return selectedActor.CareerManager.Occupation;
			}
			return null;
		}
	}

	public IOccupationEntry CurrentSchool
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.SimDescription.TeenOrBelow)
			{
				return selectedActor.CareerManager.School;
			}
			return null;
		}
	}

	public GraduationType GraduationType => PlumbBob.SelectedActor?.SimDescription.GraduationType ?? GraduationType.None;

	public List<IOccupationEntry> CareerHistoryEntries
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				return selectedActor.CareerManager.CareerHistoryEntries;
			}
			return new List<IOccupationEntry>();
		}
	}

	public bool SimOnJobLot
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.CareerManager != null && selectedActor.CareerManager.Occupation != null && selectedActor.CareerManager.Occupation.CurrentJob != null)
			{
				return selectedActor.LotCurrent == selectedActor.CareerManager.Occupation.CurrentJob.Lot;
			}
			return false;
		}
	}

	public float CareerHoursTillWork
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.CareerManager != null)
			{
				return selectedActor.CareerManager.CareerHoursTillWork;
			}
			return 0f;
		}
	}

	public bool ActiveCareerInstalled => Sims3.Gameplay.ActiveCareer.ActiveCareer.ActiveCareerInstalled;

	public string RandomStageName
	{
		get
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.OccupationAsPerformanceCareer != null)
			{
				return selectedActor.OccupationAsPerformanceCareer.GetRandomStageName(selectedActor.IsFemale);
			}
			return string.Empty;
		}
	}

	public List<IDegreeEntry> DegreeHistoryEntries
	{
		get
		{
			if (mSavedCurrentSim != null && mSavedCurrentSim.CareerManager != null && mSavedCurrentSim.CareerManager.DegreeManager != null)
			{
				return mSavedCurrentSim.CareerManager.DegreeManager.GetDegreeEntries();
			}
			return new List<IDegreeEntry>();
		}
	}

	public int kAdditionalInteractionsDisplayed => InteractionQueue.kUserMaxLength;

	public string PostureName
	{
		get
		{
			if (Sim.ActiveActor == null)
			{
				return string.Empty;
			}
			if (Sim.ActiveActor.Posture == null)
			{
				return string.Empty;
			}
			return Sim.ActiveActor.Posture.Name;
		}
	}

	public bool PostureImplicit
	{
		get
		{
			if (Sim.ActiveActor.Posture == null)
			{
				return false;
			}
			return Sim.ActiveActor.Posture.Implicit;
		}
	}

	public UIImage PostureIcon
	{
		get
		{
			if (Sim.ActiveActor.Posture != null)
			{
				ThumbnailKey iconKey = Sim.ActiveActor.Posture.GetIconKey();
				return UIUtils.GetUIImageFromThumbnailKey(iconKey);
			}
			return null;
		}
	}

	public bool IsPostureSocializing
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null)
			{
				Posture posture = activeActor.Posture;
				if (posture != null)
				{
					if (posture is Sim.SocializingPosture)
					{
						return true;
					}
					InteractionInstance interactionInstance = activeActor.CurrentInteraction;
					if (interactionInstance == null)
					{
						interactionInstance = activeActor.InteractionQueue.GetNextInteraction();
					}
					if (interactionInstance is SeatedSocialInteractionA || interactionInstance is Sim.GroupChatB)
					{
						return true;
					}
					return false;
				}
			}
			return false;
		}
	}

	public bool IsSocializing
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null && activeActor.IsHuman && activeActor.Posture != null)
			{
				SocialComponent socialComponent = activeActor.SocialComponent;
				if (socialComponent != null)
				{
					Sim lastTalkingTo = socialComponent.LastTalkingTo;
					if (activeActor.IsSocializing)
					{
						return lastTalkingTo?.IsHuman ?? false;
					}
					return false;
				}
			}
			return false;
		}
	}

	public bool HasPostureBeenCanceled
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null && activeActor.Posture != null)
			{
				return activeActor.Posture.HasBeenCanceled;
			}
			return false;
		}
	}

	public float CareerLastPerformanceChange
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null)
			{
				Career occupationAsCareer = activeActor.OccupationAsCareer;
				if (occupationAsCareer != null)
				{
					return occupationAsCareer.LastPerfChange;
				}
			}
			return 0f;
		}
	}

	public IInventory CurrentSimInventory
	{
		get
		{
			if (mSavedCurrentSim != null && mSavedCurrentSim.InventoryComp != null)
			{
				return mSavedCurrentSim.InventoryComp.InventoryUIModel;
			}
			return null;
		}
	}

	public IInventory SecondaryInventory => mCurrentSecondaryInventory;

	public IInventory FamilyInventory
	{
		get
		{
			Lot activeLot = LotManager.ActiveLot;
			if (activeLot != null)
			{
				Household household = activeLot.Household;
				if (household == null && Household.ActiveHousehold != null && Household.ActiveHousehold.RealEstateManager.FindProperty(activeLot) != null)
				{
					household = Household.ActiveHousehold;
				}
				if (household != null && household.SharedFamilyInventory != null)
				{
					return household.SharedFamilyInventory.InventoryComp.InventoryUIModel;
				}
			}
			return null;
		}
	}

	public static IGameObject CurrentSecondaryInventoryOwner
	{
		get
		{
			HudModel hudModel = Responder.Instance.HudModel as HudModel;
			if (hudModel.SecondaryInventory != null)
			{
				return (hudModel.SecondaryInventory as InventoryModel).Inventory.Owner;
			}
			return null;
		}
	}

	public int MaxTripDays => GameStates.TripLength;

	public int CurrentTripDay => GameStates.CurrentDayOfTrip;

	public int CurrentAncientCoins
	{
		get
		{
			if (Household.ActiveHousehold != null)
			{
				return Household.ActiveHousehold.AncientCoinCount;
			}
			return 0;
		}
		set
		{
			if (Household.ActiveHousehold != null)
			{
				Household.ActiveHousehold.SetAncientCoinCount(value);
			}
		}
	}

	public AdventureJournalDialog.IAdventureJournalRelicPageInfo AdventureJournalRelicPageInfo => new RelicStatTracking.AdventureJournalRelicPageInfoClass(Sim.ActiveActor);

	public AdventureJournalDialog.IAdventureJournalRelicCollectionPageInfo AdventureJournalRelicCollectionPageInfo => new RelicStatTracking.AdventureJournalRelicCollectionPageInfoClass(Sim.ActiveActor);

	public List<AdventureJournalDialog.IAdventureJournalAboutPageInfo> AdventureJournalAboutPages
	{
		get
		{
			List<AdventureJournalDialog.IAdventureJournalAboutPageInfo> list = new List<AdventureJournalDialog.IAdventureJournalAboutPageInfo>();
			list.Add(new AdventureJournalAboutPageInfoClass(WorldName.China));
			list.Add(new AdventureJournalAboutPageInfoClass(WorldName.Egypt));
			list.Add(new AdventureJournalAboutPageInfoClass(WorldName.France));
			return list;
		}
	}

	public AdventureJournalDialog.IAdventureJournalTombStatsPageInfo AdventureJournalTombStatsPageInfo => new TombStatTracking.AdventureJournalTombStatsPageInfoClass(Sim.ActiveActor);

	public ILifeEventManager LifeEventManager => PlumbBob.SelectedActor?.LifeEventManager;

	public Dictionary<int, Season> ThisWeeksHolidays
	{
		get
		{
			if (HolidayManager.Instance != null)
			{
				return HolidayManager.Instance.ThisWeeksHolidays;
			}
			return new Dictionary<int, Season>();
		}
	}

	public List<IUIFestivalTicketReward> AllAvailableFestivalTicketRewards
	{
		get
		{
			List<IUIFestivalTicketReward> list = new List<IUIFestivalTicketReward>();
			Season season = ((!SeasonsManager.Enabled) ? Season.Summer : SeasonsManager.CurrentSeason);
			foreach (FestivalTicketRewards.FestivalTicketRewardInfo value in FestivalTicketRewards.sFestivalTicketRewardList.Values)
			{
				if ((value.SeasonAvailable & season) != 0)
				{
					list.Add(new FestivalTicketReward(value));
				}
			}
			return list;
		}
	}

	public int CurrentFestivalTickets
	{
		get
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null)
			{
				IFestivalTicket festivalTicket = activeActor.Inventory.Find<IFestivalTicket>();
				if (festivalTicket != null)
				{
					return festivalTicket.NumTickets;
				}
			}
			return 0;
		}
		set
		{
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null)
			{
				IFestivalTicket festivalTicket = activeActor.Inventory.Find<IFestivalTicket>();
				if (festivalTicket != null)
				{
					festivalTicket.NumTickets = value;
				}
			}
		}
	}

	public event MinuteChangedCallback MinuteChanged;

	public event LunarCycleUpdateCallback LunarUpdate;

	public event VoidEventHandler TwelveHourClockSettingChanged;

	public event LotChangedCallback LotChanged;

	public event WallModeChangedCallback WallModeChanged;

	public event SimChangedCallback SimChanged;

	public event SimChangedCallback SimAppearanceChanged;

	public event HouseholdChangedCallback HouseholdChanged;

	public event Sims3.UI.Hud.VisitorsChangedCallback VisitorsChanged;

	public event SimStateChangedCallback SimMoodChanged;

	public event SimStateChangedCallback SimMoodValueChanged;

	public event SimStateChangedCallback SimMotivesChanged;

	public event SimStateChangedCallback SimCelebrityInfoChanged;

	public event SimChangedCallback SimAgeChanged;

	public event SimChangedCallback SimNameChanged;

	public event RefreshCurrentSimInfoSkewerCallback RefreshCurrentSimInfoSkewer;

	public event SimWorldChangedCallback SimCurrentWorldChanged;

	public event SimChangedCallback LifeEventUpdate;

	public event UpdatePhoneIconCallback UpdatePhoneIcon;

	public event UpdateTimeAlmanacCallback UpdateTimeAlmanac;

	public event VoidEventHandler SimDaysPerAgingYearChanged;

	public event SimStateChangedCallback SimBuffsChanged;

	public event HouseholdFundsChangedCallback HouseholdFundsChanged;

	public event HouseholdFundsChangedCallback HouseholdAncientCoinCountChanged;

	public event SimLotChangedCallback SimLotChanged;

	public event SimRoomChangedCallback SimRoomChanged;

	public event SimChangedCallback SimFavoritesChanged;

	public event SkewerEventChangedCallback SkewerNotificationChanged;

	public event TraitUseUpdatedCallback TraitUseUpdated;

	public event TraitsChangedCallback TraitsChanged;

	public event SkillChangedCallback SkillChanged;

	public event SimRelationshipsChangedCallback RelationshipsChanged;

	public event RewardTraitsChangedCallback RewardTraitsChanged;

	public event LifetimePointsChangedCallback LifetimePointsChanged;

	public event CareerPerformanceCallback CareerPerformanceChanged;

	public event CareerUpdatedCallback CareerUpdated;

	public event CareerUpdatedCallback JobTrackingUpdated;

	public event OccultUpdatedCallback OccultUpdated;

	public event OccultUpdatedCallback MagicMotiveChanged;

	public event InteractionQueueDirtyCallback InteractionQueueDirtied;

	public event PostureChangeCallback PostureChanged;

	public event AutonomousInteractionCancelledFromUICallback AutonomousInteractionCancelledFromUI;

	public event InventoryOwnerChangedCallback CurrentSimInventoryOwnerChanged;

	public event InventoryOwnerChangedCallback SecondaryInventoryOwnerChanged;

	public event VoidEventHandler ShowCompetitionPanelEvent;

	public event VoidEventHandler ShowBotCompetitionPanelEvent;

	public event VoidEventHandler HideCompetitionPanelEvent;

	public event VoidEventHandler HideBotCompetitionPanelEvent;

	public event CompetitionStandingsChanged CompetitionStandingEvent;

	public event BotCompetitionStandingsChanged BotCompetitionStandingEvent;

	public event CompetitionStandingsChanged TriggerCompetitionProgressBarGlowEvent;

	public event BotCompetitionStandingsChanged TriggerBotCompetitionProgressBarGlowEvent;

	public event TemperatureWaveChanged TemperatureWaveChanged;

	public event VoidEventHandler SeasonTransitioned;

	public void Initialize()
	{
		VisitorTracker.VisitorsChanged += OnVisitorsChanged;
		LotManager.ActiveLotChanged += OnActiveLotChanged;
		World.OnLotLevelInfoChangeCallback = (EventHandler)Delegate.Combine(World.OnLotLevelInfoChangeCallback, new EventHandler(OnLotLevelInfoChange));
		Sim.OnLotChangedEvent += OnSimLotChanged;
		CameraController.OnCameraFollowEnabledCallback = (CameraController.CameraFollowEnabledHandler)Delegate.Combine(CameraController.OnCameraFollowEnabledCallback, new CameraController.CameraFollowEnabledHandler(OnCameraFollowEnabled));
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null && !selectedActor.HasBeenDestroyed)
		{
			selectedActor.SkillManager.SkillsChanged += OnSkillChanged;
			selectedActor.SocialComponent.SocializingUICallback += OnRelationshipChanged;
			mSavedCurrentSim = selectedActor;
			selectedActor.CareerManager.CareerUpdated += OnCareerUpdated;
			selectedActor.CareerManager.CareerPerformanceChanged += OnCareerPerformanceChanged;
			selectedActor.TraitManager.OnRewardTraitsChanged += OnRewardTraitsChanged;
			selectedActor.SimDescription.OnLifetimeHappinessChanged += OnLifetimePointsChanged;
			selectedActor.SimDescription.OnTraitToDisplayUpdated += OnTraitUseUpdated;
			selectedActor.InteractionQueue.QueueChanged += OnInteractionQueueDirtied;
			selectedActor.PostureChanged += OnPostureChanged;
			selectedActor.OccultManager.OccultUpdated += OnOccultUpdated;
		}
		mOnHouseholdSelectedEvent = EventTracker.AddListener(EventTypeId.kHouseholdSelected, OnSelectedHouseholdChanged);
		mOnSelectedSimChangedEvent = EventTracker.AddListener(EventTypeId.kEventSimSelected, OnSelectedSimChanged);
		mOnRoomChangedEvent = EventTracker.AddListener(EventTypeId.kRoomChanged, OnSimRoomChanged);
		float hourOfDay = World.GetSunriseTime() + 2.5f;
		mLunarUpdateAlram = AlarmManager.Global.AddAlarmDay(hourOfDay, DaysOfTheWeek.All, OnLunarUpdate, "LunarUpdateAlarm", AlarmType.NeverPersisted, null);
		mOnSeasonTransitionEvent = EventTracker.AddListener(EventTypeId.kSeasonTransition, OnSeasonTransitioned);
		mUpdateClockAlarm = AlarmManager.Global.AddAlarmRepeating(1f, TimeUnit.Minutes, OnMinuteChanged, 1f, TimeUnit.Minutes, "Minute Changed", AlarmType.NeverPersisted, null);
	}

	public void Shutdown()
	{
		VisitorTracker.VisitorsChanged -= OnVisitorsChanged;
		LotManager.ActiveLotChanged -= OnActiveLotChanged;
		World.OnLotLevelInfoChangeCallback = (EventHandler)Delegate.Remove(World.OnLotLevelInfoChangeCallback, new EventHandler(OnLotLevelInfoChange));
		Sim.OnLotChangedEvent -= OnSimLotChanged;
		CameraController.OnCameraFollowEnabledCallback = (CameraController.CameraFollowEnabledHandler)Delegate.Remove(CameraController.OnCameraFollowEnabledCallback, new CameraController.CameraFollowEnabledHandler(OnCameraFollowEnabled));
		AlarmManager.Global.RemoveAlarm(mUpdateClockAlarm);
		AlarmManager.Global.RemoveAlarm(mLunarUpdateAlram);
		if (mOnHouseholdSelectedEvent != null)
		{
			EventTracker.RemoveListener(mOnHouseholdSelectedEvent);
			mOnHouseholdSelectedEvent = null;
		}
		if (mOnSelectedSimChangedEvent != null)
		{
			EventTracker.RemoveListener(mOnSelectedSimChangedEvent);
			mOnSelectedSimChangedEvent = null;
		}
		if (mOnRoomChangedEvent != null)
		{
			EventTracker.RemoveListener(mOnRoomChangedEvent);
			mOnRoomChangedEvent = null;
		}
		if (mOnSeasonTransitionEvent != null)
		{
			EventTracker.RemoveListener(mOnSeasonTransitionEvent);
			mOnSeasonTransitionEvent = null;
		}
		ClearSimList();
		ClearVisitorList();
		mSavedCurrentSim = null;
		mCurrentHousehold = null;
	}

	public void TransitionToLiveMode()
	{
		GameStates.TransitionToLiveMode();
	}

	public bool IsGameSpeedLocked()
	{
		return Gameflow.GameSpeedLocked;
	}

	public bool IsBuildBuyMode()
	{
		if (!(GameStates.GetInWorldSubState() is BuyModeState))
		{
			return GameStates.GetInWorldSubState() is BuildModeState;
		}
		return true;
	}

	public void TransitionToBuildMode()
	{
		if ((AudioManager.MusicMode != MusicMode.Flyby || !GameUtils.IsInstalled(ProductVersion.EP11) || !GameUtils.IsFutureWorld()) && !(GameStates.GetInWorldSubState() is BuildModeState) && !(GameStates.GetInWorldSubState() is BlueprintModeState))
		{
			if (!(GameStates.GetInWorldSubState() is BuyModeState) && !(GameStates.GetInWorldSubState() is BlueprintModeState))
			{
				BuildBuyDayNightMode = BuildBuyDayNightMode.Normal;
			}
			Lot activeLot = LotManager.ActiveLot;
			if (activeLot != null && Household.ActiveHousehold != null && Household.ActiveHousehold.RealEstateManager != null && Household.ActiveHousehold.RealEstateManager.FindProperty(activeLot) != null)
			{
				activeLot.BuildBuyOnThisLotCheatEnabled = true;
				GameStates.TransitionToBuildMode(activeLot, null);
			}
			else
			{
				GameStates.TransitionToBuildMode(LotManager.sActiveBuildBuyLot, null);
			}
		}
	}

	public void TransitionToBuyMode()
	{
		if ((AudioManager.MusicMode != MusicMode.Flyby || !GameUtils.IsInstalled(ProductVersion.EP11) || !GameUtils.IsFutureWorld()) && !(GameStates.GetInWorldSubState() is BuyModeState) && !(GameStates.GetInWorldSubState() is BlueprintModeState))
		{
			if (!(GameStates.GetInWorldSubState() is BuildModeState) && !(GameStates.GetInWorldSubState() is BlueprintModeState))
			{
				BuildBuyDayNightMode = BuildBuyDayNightMode.Normal;
			}
			Lot activeLot = LotManager.ActiveLot;
			if (activeLot != null && Household.ActiveHousehold != null && Household.ActiveHousehold.RealEstateManager != null && Household.ActiveHousehold.RealEstateManager.FindProperty(activeLot) != null)
			{
				activeLot.BuildBuyOnThisLotCheatEnabled = true;
				GameStates.TransitionToBuyMode(activeLot, null);
			}
			else
			{
				GameStates.TransitionToBuyMode(LotManager.sActiveBuildBuyLot, null);
			}
		}
	}

	public void TransitionToBlueprintMode()
	{
		if (!(GameStates.GetInWorldSubState() is BlueprintModeState))
		{
			bool isBuyMode = false;
			if (GameStates.GetInWorldSubState() is BuyModeState)
			{
				isBuyMode = true;
			}
			else if (!(GameStates.GetInWorldSubState() is BuildModeState))
			{
				BuildBuyDayNightMode = BuildBuyDayNightMode.Normal;
			}
			GameStates.TransitionToBlueprintMode(LotManager.sActiveBuildBuyLot, isBuyMode);
		}
	}

	public void TransitionToCASMode()
	{
		GameStates.TransitionToCASMode();
	}

	public bool IsCasState()
	{
		return GameStates.IsCasState;
	}

	public bool IsGameEntryState()
	{
		if (!GameStates.IsCurrentlySwitchingSubStates)
		{
			if (!GameStates.IsPlayFlowState)
			{
				return GameStates.IsEditTownState;
			}
			return true;
		}
		return false;
	}

	public bool IsPlayFlowState()
	{
		if (!GameStates.IsCurrentlySwitchingSubStates)
		{
			return GameStates.IsPlayFlowState;
		}
		return false;
	}

	public void DisableQuit()
	{
		GameStates.DisableQuit();
	}

	public void EnableQuit()
	{
		GameStates.EnableQuit();
	}

	public void RestoreUIVisibility()
	{
		GameStates.RestoreUIVisibility();
	}

	public void DelayNextStateStartup()
	{
		InWorldSubState.DelayNextStateStartup();
	}

	public void UnDelayNextStateStartup()
	{
		InWorldSubState.UnDelayNextStateStartup();
	}

	private void OnMinuteChanged()
	{
		if (this.MinuteChanged != null)
		{
			this.MinuteChanged();
		}
	}

	public void OnLunarUpdate()
	{
		EventTracker.SendEvent(new MoonRiseEvent((uint)World.GetLunarPhase()));
		if (this.LunarUpdate != null)
		{
			this.LunarUpdate((uint)World.GetLunarPhase());
		}
	}

	public void OnTwelveHourClockSettingChanged()
	{
		if (this.TwelveHourClockSettingChanged != null)
		{
			this.TwelveHourClockSettingChanged();
		}
	}

	public void OnWallModeChanged()
	{
		if (this.WallModeChanged != null)
		{
			this.WallModeChanged();
		}
	}

	public void SetBestDisplayLevelForSelectedSim()
	{
		LotManager.SetBestDisplayLevelForSim(PlumbBob.SelectedActor);
	}

	public bool CanLevelDown(bool fogEnabled)
	{
		return LotManager.ActiveLot?.CanLevelDown(fogEnabled) ?? false;
	}

	public bool CanLevelUp(bool fogEnabled)
	{
		return LotManager.ActiveLot?.CanLevelUp(fogEnabled) ?? false;
	}

	public bool CanChangeWallMode()
	{
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot != null && activeLot.CommercialLotSubType == CommercialLotSubType.kEP6_BigShow && World.IsDarkLotRenderingEnabled(activeLot.LotId))
		{
			return false;
		}
		return true;
	}

	public void LotLevelDown(bool all)
	{
		Camera.UnlockFromSim();
		if (all)
		{
			foreach (Lot lot in LotManager.Lots)
			{
				lot.ChangeDisplayLevel(-1);
			}
		}
		else
		{
			Lot activeLot = LotManager.ActiveLot;
			if (activeLot != null)
			{
				int num = activeLot.NextCameraLevelDown();
				if (num < activeLot.CurrentLotDisplayLevel)
				{
					activeLot.ChangeDisplayLevel(num - activeLot.CurrentLotDisplayLevel);
				}
			}
		}
		IntroTutorial.StateComplete(TutorialStates.FloorChanged);
	}

	public void LotLevelUp(bool all, bool noRoof)
	{
		Camera.UnlockFromSim();
		if (all)
		{
			foreach (Lot lot in LotManager.Lots)
			{
				lot.ChangeDisplayLevel(1);
			}
		}
		else
		{
			Lot activeLot = LotManager.ActiveLot;
			if (activeLot != null)
			{
				if (noRoof && activeLot.CurrentLotDisplayLevel + 1 >= activeLot.RoofLevel)
				{
					return;
				}
				int num = activeLot.NextCameraLevelUp();
				if (num > activeLot.CurrentLotDisplayLevel)
				{
					activeLot.ChangeDisplayLevel(num - activeLot.CurrentLotDisplayLevel);
				}
				else if (!noRoof)
				{
					activeLot.ChangeDisplayLevel(activeLot.RoofLevel - activeLot.CurrentLotDisplayLevel + 1);
				}
			}
		}
		IntroTutorial.StateComplete(TutorialStates.FloorChanged);
	}

	public bool IsResidentialLotID(ulong lotID)
	{
		Lot lot = LotManager.GetLot(lotID);
		Lot lot2 = ((Household.ActiveHousehold != null) ? Household.ActiveHousehold.LotHome : null);
		if (lot != null && lot.IsResidentialLot && lot != lot2 && !lot.IsResidentialOwnedBy(PlumbBob.SelectedActor))
		{
			return true;
		}
		return false;
	}

	public bool IsLotUnoccupied(ulong lotID)
	{
		Lot lot = LotManager.GetLot(lotID);
		if (lot != null)
		{
			return lot.Household == null;
		}
		return false;
	}

	public bool IsCelebrityLot(ulong lotID)
	{
		return LotManager.GetLot(lotID)?.IsCelebrityLot ?? false;
	}

	public bool LotHasValidInteractions(ulong guid, ScenePickArgs eventArgs)
	{
		ObjectGuid lotObjectGuid = LotManager.GetLotObjectGuid(guid);
		if (lotObjectGuid != ObjectGuid.InvalidObjectGuid)
		{
			if (CurrentSimHasValidInteractionsOn(lotObjectGuid, eventArgs))
			{
				return true;
			}
			IGameObject gameObject = GameObject.GetObject<IGameObject>(lotObjectGuid);
			Sim activeActor = Sim.ActiveActor;
			if (gameObject != null && activeActor != null)
			{
				InteractionObjectPair interactionObjectPair = new InteractionObjectPair(GoToCommunityLot.Singleton, gameObject);
				InteractionInstanceParameters parameters = new InteractionInstanceParameters(interactionObjectPair, activeActor, new InteractionPriority(InteractionPriorityLevel.UserDirected), autonomous: false, cancellableByPlayer: true, eventArgs.AsGameObjectHit());
				GreyedOutTooltipCallback greyedOutTooltipCallback = null;
				return interactionObjectPair.InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback) == InteractionTestResult.Pass;
			}
		}
		return false;
	}

	public void OnSimCurrentWorldChanged(bool toCurrentWorld, IMiniSimDescription simDesc)
	{
		if (this.SimCurrentWorldChanged != null)
		{
			this.SimCurrentWorldChanged(toCurrentWorld, simDesc);
		}
	}

	public void OnSimAgeChanged(ObjectGuid objectGuid)
	{
		if (mSimList == null)
		{
			return;
		}
		foreach (SimInfo mSim in mSimList)
		{
			if (mSim.mGuid == objectGuid)
			{
				mSimList.Sort();
				if (this.SimAgeChanged != null)
				{
					this.SimAgeChanged(objectGuid);
				}
				break;
			}
		}
	}

	public void OnSimDaysPerAgingYearChanged()
	{
		if (this.SimDaysPerAgingYearChanged != null)
		{
			this.SimDaysPerAgingYearChanged();
		}
	}

	public void OnSimAppearanceChanged(ObjectGuid objectGuid)
	{
		if (this.SimAppearanceChanged != null)
		{
			this.SimAppearanceChanged(objectGuid);
		}
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null && mCurrentHousehold != null && mCurrentHousehold.Contains(sim.SimDescription))
		{
			UpdateHouseholdThumb();
		}
	}

	public List<SimInfo> GetHouseholdSims()
	{
		return mSimList;
	}

	public List<SimInfo> GetHouseholdHumanSims()
	{
		List<SimInfo> list = new List<SimInfo>();
		foreach (SimInfo mSim in mSimList)
		{
			if (!mSim.mIsPet)
			{
				list.Add(mSim);
			}
		}
		return list;
	}

	public List<SimInfo> GetHouseholdPets()
	{
		List<SimInfo> list = new List<SimInfo>();
		foreach (SimInfo mSim in mSimList)
		{
			if (mSim.mIsPet)
			{
				list.Add(mSim);
			}
		}
		return list;
	}

	public List<SimInfo> GetHouseholdVisitors()
	{
		return mVisitorList;
	}

	public SimInfo GetSimInfo(ObjectGuid objectGuid)
	{
		return FindSimInfo(objectGuid);
	}

	public void UpdateSimInfo(SimInfo info, SimUpdateContext context)
	{
		if (info != null)
		{
			IActor actor = GameObject.GetObject<IActor>(info.mGuid);
			if (actor != null)
			{
				UpdateSimInfo(info, actor, context);
			}
		}
	}

	public void RequestRefreshCurrentSimInfoSkewer()
	{
		if (this.RefreshCurrentSimInfoSkewer != null)
		{
			this.RefreshCurrentSimInfoSkewer();
		}
	}

	public SimInfo GetCurrentSimInfo()
	{
		if (PlumbBob.SelectedActor != null)
		{
			return FindSimInfo(PlumbBob.SelectedActor.ObjectId);
		}
		return null;
	}

	public bool IsValidFutureWorldCareer()
	{
		if (!GameUtils.IsFutureWorld())
		{
			return true;
		}
		if (GameUtils.IsFutureWorld() && PlumbBob.SelectedActor != null)
		{
			Occupation occupation = PlumbBob.SelectedActor.Occupation;
			if (occupation != null)
			{
				return occupation.AvailableInFutureWorld;
			}
		}
		return false;
	}

	public bool isSelectedSimAnEP11Robot()
	{
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.IsEP11Bot)
		{
			return true;
		}
		return false;
	}

	public void GetCurrentSimInfluence(SimInfo info, ref int nerdLevel, ref int rebelLevel, ref int socialiteLevel)
	{
		nerdLevel = -1;
		rebelLevel = -1;
		socialiteLevel = -1;
		if (info != null)
		{
			Sim sim = GameObject.GetObject<Sim>(info.mGuid);
			if (sim != null && sim.SkillManager != null)
			{
				nerdLevel = sim.SkillManager.GetSkillLevel(SkillNames.InfluenceNerd);
				rebelLevel = sim.SkillManager.GetSkillLevel(SkillNames.InfluenceRebel);
				socialiteLevel = sim.SkillManager.GetSkillLevel(SkillNames.InfluenceSocialite);
			}
		}
	}

	public void SetMotiveValue(MotiveID motive, float value)
	{
		if (mSavedCurrentSim != null)
		{
			mSavedCurrentSim.Motives.CheatValue(GetMotive(mSavedCurrentSim, (uint)motive), value);
		}
	}

	public bool SelectSim(ObjectGuid objectGuid)
	{
		IActor actor = GameObject.GetObject<IActor>(objectGuid);
		if (actor != null)
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != actor)
			{
				return PlumbBob.SelectActor(actor as Sim);
			}
		}
		return false;
	}

	public ISimDescription GetSimDescription()
	{
		if (PlumbBob.SelectedActor != null)
		{
			return PlumbBob.SelectedActor.SimDescription;
		}
		return null;
	}

	public void PickGameObject(UIMouseEventArgs eventArgs, ObjectGuid objectGuid)
	{
		GameObject gameObject = GameObject.GetObject<GameObject>(objectGuid);
		if (gameObject != null)
		{
			PieMenu.ClearInteractions();
			GameObjectHit gameObjectHit = new GameObjectHit(GameObjectHitType.Object);
			gameObject.OnPick(eventArgs, gameObjectHit);
		}
	}

	public void MoveCameraToSim(ObjectGuid objectGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null)
		{
			Camera.FocusOnSim(sim);
			if (sim.IsRouting || sim.Posture is SittingInVehicle || sim.Posture is SittingInBoat || sim.Posture is Helm.HelmPosture)
			{
				Camera.FollowSim(sim, ShouldUseSmartFollow(sim));
			}
		}
	}

	private bool ShouldUseSmartFollow(Sim s)
	{
		if (s.CurrentInteraction is SkatingRink.Skate skate)
		{
			return !skate.IsSkating;
		}
		return true;
	}

	public bool CheckAndMoveCameraToSim(ObjectGuid objectGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null)
		{
			MoveCameraToSim(objectGuid);
			return true;
		}
		return false;
	}

	public void CenterCameraOnSim(ObjectGuid objectGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null)
		{
			Camera.FollowSim(sim, sim.IsRouting);
		}
	}

	public void ChangeVisibilityToSimsLevel(ObjectGuid objectGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null && sim.LotCurrent != null && !sim.IsOutside)
		{
			World.LotSetDisplayLevel(sim.LotCurrent.LotId, sim.Level);
		}
	}

	public void AttachCameraToSim(ObjectGuid objectGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null && sim.InWorld)
		{
			Camera.LockToSim(sim);
		}
	}

	public void MoveCameraToLot(ObjectGuid objectGuid)
	{
		Lot lot = GameObject.GetObject<Lot>(objectGuid);
		if (lot != null)
		{
			Camera.FocusOnLot(lot.LotId, 2f);
		}
	}

	public void MoveCameraToLot(ulong lotId)
	{
		Lot lot = LotManager.GetLot(lotId);
		if (lot != null)
		{
			Camera.FocusOnLot(lot.LotId, 2f);
		}
	}

	public PushInteractionErrorCode PushGoHome()
	{
		Sim sim = mSavedCurrentSim;
		EventTracker.SendEvent(EventTypeId.kGoHomeButtonClicked);
		if (sim.InteractionQueue.CanPlayerQueue())
		{
			Lot lotHome = sim.LotHome;
			if (sim.LotCurrent == lotHome)
			{
				InteractionDefinition singleton = InsideShellGoHome.Singleton;
				IGameObject target = sim.LotHome;
				if (Houseboat.IsHouseboatLotAndCanReturnToPort(lotHome))
				{
					Helm preferredHelm = Helm.GetPreferredHelm(sim, lotHome);
					if (preferredHelm != null)
					{
						singleton = Helm.ReturnToPort.Singleton;
						target = preferredHelm;
					}
				}
				foreach (InteractionInstance interaction in sim.InteractionQueue.InteractionList)
				{
					if (interaction.InteractionDefinition == singleton)
					{
						return PushInteractionErrorCode.AlreadyInQueue;
					}
				}
				InteractionInstance entry = singleton.CreateInstance(target, sim, new InteractionPriority(InteractionPriorityLevel.UserDirected), isAutonomous: false, cancellableByPlayer: true);
				sim.InteractionQueue.Add(entry);
				return PushInteractionErrorCode.NoError;
			}
			if (Sim.MakeSimGoHomeOrCarpool(sim, drivenSimsGoHomeWith: true, new InteractionPriority(InteractionPriorityLevel.UserDirected)))
			{
				return PushInteractionErrorCode.NoError;
			}
			return PushInteractionErrorCode.AlreadyInQueue;
		}
		return PushInteractionErrorCode.TooManyInteractions;
	}

	public bool PushGoWork(Vector2 position)
	{
		Sim sim = mSavedCurrentSim;
		if (sim == null)
		{
			return false;
		}
		Occupation occupation = sim.Occupation;
		if (occupation == null)
		{
			return false;
		}
		InteractionInstance interactionToTakeSimToWork = occupation.GetInteractionToTakeSimToWork();
		if (occupation.ShowFailureToGoToWorkTns(interactionToTakeSimToWork))
		{
			string textForFailureToGoToWork = sim.Occupation.GetTextForFailureToGoToWork();
			if (!string.IsNullOrEmpty(textForFailureToGoToWork))
			{
				StyledNotification.Format format = new StyledNotification.Format(textForFailureToGoToWork, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
			}
		}
		else if (!sim.InteractionQueue.CanPlayerQueue())
		{
			PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), position);
		}
		else if (interactionToTakeSimToWork != null)
		{
			return sim.InteractionQueue.Add(interactionToTakeSimToWork);
		}
		return false;
	}

	public bool PushGoSchool(Vector2 position)
	{
		Sim sim = mSavedCurrentSim;
		if (sim != null && sim.School != null)
		{
			InteractionInstance interactionInstance = sim.School.CreateWorkOrCarpoolInteractionInstance();
			if (!interactionInstance.Test())
			{
				IAfterschoolActivity afterschoolActivity = null;
				List<IAfterschoolActivity> getAfterschoolActivities = sim.SimDescription.GetAfterschoolActivities;
				if (getAfterschoolActivities != null && getAfterschoolActivities.Count > 0)
				{
					afterschoolActivity = getAfterschoolActivities[0];
				}
				string titleText = ((afterschoolActivity != null && afterschoolActivity.IsDuringActivityTime(sim.SimDescription)) ? Localization.LocalizeString("Gameplay/Careers/WorkInRabbitHole:SchoolClosedAfterschoolActivity") : ((!sim.School.IsHavingSickDay) ? Localization.LocalizeString("Gameplay/Careers/WorkInRabbitHole:SchoolClosed", sim.School.GetHoursUntilWorkStringRaw()) : Localization.LocalizeString(sim.IsFemale, "Gameplay/Excel/Notifications/Notifications:CallInSickApprovedTNS")));
				StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
			}
			else if (!sim.InteractionQueue.CanPlayerQueue())
			{
				PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), position);
			}
			else if (interactionInstance != null)
			{
				sim.InteractionQueue.Add(interactionInstance);
			}
		}
		return false;
	}

	public bool PushGoToActiveJob(Vector2 position)
	{
		return PushGoWork(position);
	}

	public Route CreateEmptyRouteForCurrentSim()
	{
		if (Sim.ActiveActor != null)
		{
			return Sim.ActiveActor.CreateRoute();
		}
		return null;
	}

	public bool IsObjectTerrainMimic(ObjectGuid objectGuid)
	{
		return objectGuid.ObjectFromId<ITerrainMimic>() != null;
	}

	public void ShowCellPhoneInteractions(UIMouseEventArgs eventArgs)
	{
		if (mCurrentHousehold == null || Sim.ActiveActor == null)
		{
			return;
		}
		if (Sim.ActiveActor.InteractionQueue.CanPlayerQueue())
		{
			IGameObject gameObject = Sim.ActiveActor.Inventory.Find<IPhoneCell>();
			if (gameObject != null)
			{
				PieMenu.ClearInteractions();
				List<InteractionObjectPair> allInventoryInteractionsForActor = gameObject.GetAllInventoryInteractionsForActor(Sim.ActiveActor);
				GameObjectHit gameObjectHit = new GameObjectHit(GameObjectHitType.Object);
				gameObjectHit.mId = gameObject.ObjectId.Value;
				PieMenu.TestAndBringUpPieMenu(Sim.ActiveActor, eventArgs, gameObjectHit, allInventoryInteractionsForActor, InteractionMenuTypes.Normal);
			}
		}
		else
		{
			PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), eventArgs.MousePosition);
		}
	}

	public void UpdateCellPhoneIcon(PhoneType phoneType, int colorNum, bool isBroken)
	{
		if (this.UpdatePhoneIcon != null)
		{
			this.UpdatePhoneIcon(phoneType, colorNum, isBroken);
		}
	}

	public bool CheckForEmergency(ref string emergencyWarning)
	{
		if (ServiceSituation.LeavingToFamilySelection == ServiceSituation.FamilySelectionReason.Reaper)
		{
			emergencyWarning = "Death";
			return true;
		}
		if (ServiceSituation.LeavingToFamilySelection == ServiceSituation.FamilySelectionReason.SocialWorker)
		{
			emergencyWarning = "SocialWorker";
			return true;
		}
		Sim activeActor = Sim.ActiveActor;
		if (activeActor == null)
		{
			return false;
		}
		Lot lotHome = activeActor.LotHome;
		if (lotHome == null)
		{
			return false;
		}
		if (GrimReaper.Instance != null && GrimReaper.Instance.IsAnySimActiveOnLot(lotHome))
		{
			emergencyWarning = "Death";
			return true;
		}
		if (lotHome.Household != null)
		{
			foreach (SimDescription allSimDescription in lotHome.Household.AllSimDescriptions)
			{
				if (allSimDescription.DeathStyle != SimDescription.DeathType.None && !allSimDescription.IsGhost)
				{
					emergencyWarning = "Death";
					return true;
				}
			}
		}
		if (MovingSituation.MovingInProgress)
		{
			emergencyWarning = "Moving";
			return true;
		}
		if (SocialWorkerChildAbuse.Instance != null && SocialWorkerChildAbuse.Instance.IsAnySimActiveOnLot(lotHome))
		{
			emergencyWarning = "SocialWorker";
			return true;
		}
		if (lotHome.IsFireOnLot())
		{
			emergencyWarning = "Fire";
			return true;
		}
		if (Burglar.Instance != null && Burglar.Instance.IsAnySimActiveOnLot(lotHome))
		{
			emergencyWarning = "Burglar";
			return true;
		}
		Repoman instance = Repoman.Instance;
		if (instance != null && instance.IsAnySimActiveOnLot(lotHome) && ServiceSituation.FindServiceSituationInvolving(instance.GetSimActiveOnLot(lotHome)) is RepomanSituation)
		{
			emergencyWarning = "Repoman";
			return true;
		}
		if (lotHome.IsMeteorFallingOnLot())
		{
			emergencyWarning = "Meteor";
			return true;
		}
		return false;
	}

	public void ShowGreyedOutTooltip(string textKey, Vector2 position)
	{
		ShowGreyedOutTooltip(textKey, position, overridePieMenuLayerVisibility: false);
	}

	public void ShowGreyedOutTooltip(string textKey, Vector2 position, bool overridePieMenuLayerVisibility)
	{
		PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString(textKey), position, overridePieMenuLayerVisibility);
	}

	public bool ShouldShowGoHomeButtonForSim(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim == null || sim != mSavedCurrentSim)
		{
			return false;
		}
		if (sim.Parent != null && sim.Parent is HoverTrain)
		{
			return false;
		}
		if ((!sim.IsAtHome || sim.IsInPublicResidentialRoom) && sim.SimDescription.ChildOrAbove && (sim.OccupationAsPerformanceCareer == null || !sim.OccupationAsPerformanceCareer.IsPerformingAShow))
		{
			return true;
		}
		if (sim.IsHuman && sim.SimDescription.TeenOrAbove)
		{
			Lot lotHome = sim.LotHome;
			if (Houseboat.IsHouseboatLotAndCanReturnToPort(lotHome))
			{
				Helm preferredHelm = Helm.GetPreferredHelm(sim, lotHome);
				if (preferredHelm != null)
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool ShouldShowFollowNotificationForSim(ObjectGuid sim)
	{
		ulong objectFollowId = CameraController.GetObjectFollowId();
		if (objectFollowId != ObjectGuid.InvalidObjectGuid.Value)
		{
			return objectFollowId == sim.Value;
		}
		return false;
	}

	public float GetSimCurrentAgeInDays(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim != null)
		{
			SimDescription simDescription = sim.SimDescription;
			if (simDescription != null && AgingManager.Singleton != null)
			{
				return Math.Max(0, (int)Math.Floor(AgingManager.Singleton.GetCurrentAgeInDays(simDescription)));
			}
		}
		return 0f;
	}

	public void NotifySimChanged(ObjectGuid simGuid)
	{
		if (this.SimAppearanceChanged != null)
		{
			this.SimAppearanceChanged(simGuid);
		}
	}

	public void NotifyLifeEventUpdate(ObjectGuid simGuid)
	{
		if (this.LifeEventUpdate != null)
		{
			this.LifeEventUpdate(simGuid);
		}
	}

	public void NotifyNameChanged(ObjectGuid simGuid)
	{
		UpdateSimInfo(FindSimInfo(simGuid), SimUpdateContext.All);
	}

	public bool ShouldShowGroupButton(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim != null)
		{
			GroupingSituation situationOfType = sim.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null)
			{
				return !situationOfType.RomanticGrouping;
			}
		}
		return false;
	}

	public bool ShouldShowDateButton(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim != null)
		{
			GroupingSituation situationOfType = sim.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null)
			{
				return situationOfType.RomanticGrouping;
			}
		}
		return false;
	}

	public void GroupingButtonClicked(ObjectGuid simGuid, UIMouseEventArgs eventArgs)
	{
		PieMenu.ClearInteractions();
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && activeActor.ObjectId == simGuid && activeActor.InteractionQueue.CanPlayerQueue())
		{
			List<InteractionObjectPair> list = new List<InteractionObjectPair>();
			list.Add(new InteractionObjectPair(GroupingSituation.QuitGroup.Singleton as InteractionDefinition, activeActor));
			list.Add(new InteractionObjectPair(GroupingSituation.DisbandGroup.Singleton as InteractionDefinition, activeActor));
			GameObjectHit gameObjectHit = new GameObjectHit(GameObjectHitType.Object);
			gameObjectHit.mId = activeActor.ObjectId.Value;
			PieMenu.TestAndBringUpPieMenu(activeActor, eventArgs, gameObjectHit, list, InteractionMenuTypes.Normal);
		}
	}

	public void IncreaseMotiveState(uint motive)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor == null)
		{
			return;
		}
		CommodityKind motive2 = GetMotive(selectedActor, motive);
		IEnumerable<MotiveTuning.MotiveBuffTrigger> buffTriggers = selectedActor.GetMotiveTuning(motive2).BuffTriggers;
		float value = selectedActor.Motives.GetValue(motive2);
		float num = 0f;
		foreach (MotiveTuning.MotiveBuffTrigger item in buffTriggers)
		{
			if (item.mAddBuff != BuffNames.Undefined)
			{
				float num2 = Math.Min(item.mTriggerValueStart, item.mTriggerValueEnd);
				float num3 = Math.Max(item.mTriggerValueStart, item.mTriggerValueEnd);
				if (num2 > value)
				{
					num = ((num3 != 100f) ? (num2 + (num3 - num2) * 0.5f - value) : (num3 - value));
					break;
				}
			}
		}
		if (num != 0f)
		{
			selectedActor.Motives.ChangeValue(motive2, num);
		}
	}

	public void DecreaseMotiveState(uint motive)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor == null)
		{
			return;
		}
		CommodityKind motive2 = GetMotive(selectedActor, motive);
		IEnumerable<MotiveTuning.MotiveBuffTrigger> buffTriggers = selectedActor.GetMotiveTuning(motive2).BuffTriggers;
		MotiveTuning.MotiveBuffTrigger motiveBuffTrigger = null;
		float value = selectedActor.Motives.GetValue(motive2);
		float num = 0f;
		foreach (MotiveTuning.MotiveBuffTrigger item in buffTriggers)
		{
			if (item.mAddBuff == BuffNames.Undefined)
			{
				continue;
			}
			float num2 = Math.Min(item.mTriggerValueStart, item.mTriggerValueEnd);
			float num3 = Math.Max(item.mTriggerValueStart, item.mTriggerValueEnd);
			if (num3 > value)
			{
				if (motiveBuffTrigger != null)
				{
					num3 = num2;
					num2 = Math.Min(motiveBuffTrigger.mTriggerValueStart, motiveBuffTrigger.mTriggerValueEnd);
					num = num2 + (num3 - num2) * 0.5f - value;
				}
				break;
			}
			motiveBuffTrigger = item;
		}
		if (num != 0f)
		{
			selectedActor.Motives.ChangeValue(motive2, num);
		}
	}

	public void MaxMotiveStates()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			CommodityKind[] motives = GetMotives(selectedActor);
			CommodityKind[] array = motives;
			foreach (CommodityKind commodity in array)
			{
				selectedActor.Motives.SetValue(commodity, 100f);
			}
		}
	}

	public void NextMoodState()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			MoodAxis getMoodAxis = selectedActor.MoodManager.GetMoodAxis;
			if (getMoodAxis == MoodAxis.Fulfilled)
			{
				getMoodAxis = MoodAxis.Happy;
			}
			else
			{
				getMoodAxis++;
			}
		}
	}

	public string GetBuffDescription(IBuff inBuff)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			BuffInstance element = selectedActor.BuffManager.GetElement(inBuff.BuffGuid);
			if (element != null)
			{
				bool[] array = null;
				array = ((element.TargetSim != null) ? new bool[2]
				{
					selectedActor.IsFemale,
					element.TargetSim.IsFemale
				} : new bool[1] { selectedActor.IsFemale });
				string text = Responder.Instance.LocalizationModel.LocalizeString(array, element.InstanceDescription, selectedActor, element.TargetSim, element.DescriptionParameter3);
				if (element.mBuffOrigin != Origin.None)
				{
					string text2 = Responder.Instance.LocalizationModel.LocalizeString(selectedActor.IsFemale, "Gameplay/Excel/buffs/BuffOrigins:" + Simulator.GetEnumSimpleName(typeof(Origin), (ulong)element.mBuffOrigin));
					return text + "\n" + text2;
				}
				return text;
			}
		}
		return string.Empty;
	}

	public string GetBuffName(IBuff inBuff)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			BuffInstance element = selectedActor.BuffManager.GetElement(inBuff.BuffGuid);
			if (element != null)
			{
				return Responder.Instance.LocalizationModel.LocalizeString(selectedActor.IsFemale, element.mBuffName, selectedActor, element.BuffNameParameter3);
			}
		}
		return string.Empty;
	}

	public IBuff CurrentMotiveBuff(IBuff inBuff)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		BuffInstance value = selectedActor.BuffManager.GetElement(inBuff.BuffGuid);
		if (value != null)
		{
			return inBuff;
		}
		if (!BuffManager.BuffDictionary.TryGetValue(inBuff.BuffGuid, out value))
		{
			return null;
		}
		return selectedActor.BuffManager.GetBuffOfSolveCommodity(value.mBuff.SolveCommodity);
	}

	public void RemoveBuff(IBuff inBuff)
	{
		BuffInstance buffInstance = inBuff as BuffInstance;
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null && buffInstance != null)
		{
			selectedActor.BuffManager.ForceRemoveBuff(buffInstance.Guid);
		}
	}

	public bool TrySolveBuff(IBuff inBuff)
	{
		if (inBuff is BuffInstance { UIBuffPolarity: not BuffPolarity.Positive } buffInstance)
		{
			return buffInstance.mBuff.SolveMe();
		}
		return false;
	}

	public void IncreaseLifetimeHappiness()
	{
		PlumbBob.SelectedActor?.SimDescription.IncrementLifetimeHappiness(500f);
	}

	public void ChangeRelationship(ISimDescription simDesc, float value)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor == null)
		{
			return;
		}
		foreach (Relationship relationship in selectedActor.SocialComponent.Relationships)
		{
			if (simDesc == relationship.GetOtherSimDescription(selectedActor.SimDescription))
			{
				relationship.LTR.SetLiking(value);
			}
		}
	}

	public void SendSkewerNotfication(SkewerNotificationType type, ObjectGuid simGuid, bool bShow)
	{
		if (this.SkewerNotificationChanged != null)
		{
			this.SkewerNotificationChanged(type, simGuid, bShow);
		}
	}

	public HUDSimImageCache SimImageCache()
	{
		return mSimImageCache;
	}

	private void OnTraitUseUpdated(TraitNames traitGuid)
	{
		if (this.TraitUseUpdated != null)
		{
			this.TraitUseUpdated((ulong)traitGuid);
		}
	}

	public bool IsRobotMoodEnabled(ObjectGuid guid)
	{
		Sim sim = GameObject.GetObject<Sim>(guid);
		if (sim != null)
		{
			return IsRobotMoodEnabled(sim.SimDescription.SimDescriptionId);
		}
		return false;
	}

	public bool IsRobotMoodEnabled(ulong simDescID)
	{
		SimDescription simDescription = SimDescription.Find(simDescID);
		if (simDescription != null && simDescription.TraitChipManager != null && (simDescription.TraitChipManager.HasElement(13uL) || simDescription.TraitChipManager.HasElement(11uL)))
		{
			return true;
		}
		return false;
	}

	public int GetRobotCurrentQualityLevelInt(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim == null)
		{
			return 0;
		}
		if (sim.SimDescription.SupernaturalData is CASRobotData cASRobotData)
		{
			return cASRobotData.BotQualityLevel;
		}
		return 0;
	}

	public string GetRobotCurrentQualityLevelString(int botLevel)
	{
		if (botLevel > 10 || botLevel < 0)
		{
			return string.Empty;
		}
		return Localization.LocalizeString("Gameplay/Skills/BotQualityLevel:Level" + botLevel);
	}

	public string GetRobotCurrentQualityLevelString(ObjectGuid simGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim == null)
		{
			return string.Empty;
		}
		if (sim.SimDescription.SupernaturalData is CASRobotData cASRobotData)
		{
			return Localization.LocalizeString("Gameplay/Skills/BotQualityLevel:Level" + cASRobotData.BotQualityLevel);
		}
		return string.Empty;
	}

	public void SimTraitsChanged(ObjectGuid simGuid)
	{
		if (this.TraitsChanged != null && mSavedCurrentSim != null && mSavedCurrentSim.ObjectId == simGuid)
		{
			this.TraitsChanged(GetSimInfo(simGuid));
		}
	}

	private void OnSkillChanged(SkillNames guid)
	{
		if (this.SkillChanged != null)
		{
			this.SkillChanged();
		}
	}

	public int GetSimSkillLevel(ObjectGuid simGuid, ulong skillGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim != null)
		{
			int num = sim.SkillManager.GetSkillLevel((SkillNames)skillGuid);
			if (num < 0)
			{
				num = 0;
			}
			return num;
		}
		return 0;
	}

	public string GetLocalizedSkillName(ObjectGuid simGuid, ulong skillGuid)
	{
		Sim sim = GameObject.GetObject<Sim>(simGuid);
		if (sim != null && sim.SimDescription != null)
		{
			return Skill.GetLocalizedSkillName((SkillNames)skillGuid, sim.SimDescription);
		}
		return string.Empty;
	}

	public List<CollectionRowInfo> GetCollectingInfo(CollectionType type)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		List<CollectionRowInfo> result = new List<CollectionRowInfo>();
		if (selectedActor != null)
		{
			switch (type)
			{
			case CollectionType.Metals:
			case CollectionType.Gems:
			case CollectionType.Insects:
			case CollectionType.Nanite:
			case CollectionType.Stats:
			{
				selectedActor.SkillManager.AddElement(SkillNames.Collecting);
				Collecting skill4 = selectedActor.SkillManager.GetSkill<Collecting>(SkillNames.Collecting);
				if (skill4 != null)
				{
					result = skill4.GetCollectionInfo(type);
				}
				break;
			}
			case CollectionType.Fish:
			{
				Fishing skill2 = selectedActor.SkillManager.GetSkill<Fishing>(SkillNames.Fishing);
				result = ((skill2 == null) ? Fish.GetFishInfo() : skill2.GetFishCollectionInfo());
				break;
			}
			case CollectionType.Flora:
			{
				Collecting skill3 = selectedActor.SkillManager.GetSkill<Collecting>(SkillNames.Collecting);
				if (skill3 != null)
				{
					result = skill3.GetCollectionInfo(type);
				}
				break;
			}
			case CollectionType.Seashell:
			{
				Collecting skill = selectedActor.SkillManager.GetSkill<Collecting>(SkillNames.Collecting);
				if (skill != null)
				{
					result = skill.GetCollectionInfo(type);
				}
				break;
			}
			}
		}
		return result;
	}

	public bool HasActiveSimStartedCollections()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		return selectedActor.SkillManager.HasElement(SkillNames.Collecting);
	}

	public int GetCollectionSkillGuid()
	{
		return Convert.ToInt32(SkillNames.Collecting);
	}

	public void GlowClicked()
	{
		CelebrityManager.PlayerHasObtainedCelebrityStatus |= 4u;
	}

	public void AcceptOpportunity(ObjectGuid simID, ulong oppID)
	{
		if (GameObject.GetObject(simID) is Sim sim)
		{
			sim.OpportunityManager.AcceptOpportunity(oppID);
		}
	}

	public void RejectOpportunity(ObjectGuid simID, ulong oppID)
	{
		if (GameObject.GetObject(simID) is Sim sim)
		{
			sim.OpportunityManager.RejectOpportunity(oppID);
		}
	}

	public void OnRelationshipChanged()
	{
		if (this.RelationshipsChanged != null)
		{
			this.RelationshipsChanged();
		}
	}

	public List<KnownInfo> GetKnownInfo(IMiniSimDescription simDesc)
	{
		if (mSavedCurrentSim != null && simDesc != null)
		{
			if (simDesc is SimDescription)
			{
				foreach (Relationship relationship in mSavedCurrentSim.SocialComponent.Relationships)
				{
					SimDescription otherSimDescription = relationship.GetOtherSimDescription(mSavedCurrentSim.SimDescription);
					if (otherSimDescription == simDesc)
					{
						InformationLearnedAboutSim learnedInfo = relationship.InformationAbout(otherSimDescription);
						return GetKnownInfoList(otherSimDescription, learnedInfo);
					}
				}
			}
			else
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(mSavedCurrentSim.SimDescription.SimDescriptionId);
				if (miniSimDescription != null)
				{
					foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
					{
						if (miniRelationship.SimDescriptionId == simDesc.SimDescriptionId)
						{
							MiniSimDescription otherTsd = MiniSimDescription.Find(miniRelationship.SimDescriptionId);
							return miniRelationship.GetKnownInfo(miniSimDescription, otherTsd);
						}
					}
				}
			}
		}
		return new List<KnownInfo>();
	}

	public List<KnownInfo> GetKnownInfo(IMiniSimDescription curSimDesc, IMiniSimDescription otherSimDesc)
	{
		SimDescription simDescription = curSimDesc as SimDescription;
		SimDescription simDescription2 = otherSimDesc as SimDescription;
		if (simDescription != null && simDescription2 != null && simDescription.IsValidDescription && simDescription2.IsValidDescription)
		{
			Relationship relationship = Relationship.Get(simDescription, simDescription2, createIfNone: false);
			if (relationship != null)
			{
				InformationLearnedAboutSim learnedInfo = relationship.InformationAbout(simDescription2);
				return GetKnownInfoList(simDescription2, learnedInfo);
			}
		}
		else
		{
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(curSimDesc.SimDescriptionId);
			if (miniSimDescription != null)
			{
				foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
				{
					if (miniRelationship.SimDescriptionId == otherSimDesc.SimDescriptionId)
					{
						MiniSimDescription otherTsd = MiniSimDescription.Find(otherSimDesc.SimDescriptionId);
						return miniRelationship.GetKnownInfo(miniSimDescription, otherTsd);
					}
				}
			}
		}
		return new List<KnownInfo>();
	}

	public List<KnownInfo> GetKnownInfoAboutSelf(IMiniSimDescription simDescription)
	{
		List<KnownInfo> list = new List<KnownInfo>();
		if (simDescription is SimDescription { IsHuman: var isHuman } simDescription2)
		{
			bool flag = (simDescription2.Age & CASAgeGenderFlags.Teen) != 0;
			bool flag2 = (simDescription2.Age & CASAgeGenderFlags.Child) != 0;
			foreach (Trait item2 in simDescription2.TraitManager.List)
			{
				if (item2.IsVisible && Localization.HasLocalizationString(item2.TraitNameInfo))
				{
					list.Add(new KnownInfo(item2.TraitName(simDescription2.IsFemale), item2.IconKey, KnownInfoType.Trait));
				}
			}
			if (simDescription2.IsEP11Bot && simDescription2.TraitChipManager != null)
			{
				if (simDescription2.TraitChipManager.Count > 0)
				{
					foreach (TraitChip installedTraitChip in simDescription2.TraitChipManager.GetInstalledTraitChips())
					{
						if (Localization.HasLocalizationString(installedTraitChip.TraitChipNameKey))
						{
							list.Add(new KnownInfo(Localization.LocalizeString(installedTraitChip.TraitChipNameKey), installedTraitChip.IconKey, KnownInfoType.TraitChip));
						}
					}
				}
				else
				{
					list.Add(new KnownInfo(Localization.LocalizeString("Ui/Caption/HUD/KnownInfoDialog:None"), ResourceKey.kInvalidResourceKey, KnownInfoType.TraitChip));
				}
			}
			if (isHuman && !flag2)
			{
				if (GameUtils.GetCurrentWorld() != simDescription2.HomeWorld)
				{
					MiniSimDescription.Find(simDescription2.SimDescriptionId)?.GetKnownJobInfo(list);
				}
				else if (simDescription2.CareerManager != null && simDescription2.CareerManager.Occupation != null)
				{
					list.Add(new KnownInfo(simDescription2.CareerManager.Occupation.CurLevelJobTitle, ResourceKey.CreatePNGKey(simDescription2.CareerManager.Occupation.CareerIcon, 0u), KnownInfoType.Career));
				}
				else if (simDescription2.CreatedByService != null)
				{
					string text = simDescription2.CreatedByService.ServiceType.ToString();
					string info = Localization.LocalizeString(simDescription2.IsFemale, "Gameplay/Services/Title:" + text);
					list.Add(new KnownInfo(info, ResourceKey.kInvalidResourceKey, KnownInfoType.Career));
				}
				else
				{
					list.Add(new KnownInfo(Localization.LocalizeString(simDescription2.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:Unemployed"), ResourceKey.kInvalidResourceKey, KnownInfoType.Career));
				}
			}
			ResourceKey iconKey = ResourceKey.kInvalidResourceKey;
			string info2;
			if (simDescription2.Partner != null)
			{
				info2 = simDescription2.Partner.FirstName;
				Relationship relationship = simDescription2.GetRelationship(simDescription2.Partner, createIfNone: false);
				iconKey = RelationshipFunctions.GetLTRRelationshipImageKey(relationship.LTR.CurrentLTR, relationship.IsPetToPetRelationship);
			}
			else
			{
				info2 = Localization.LocalizeString("Ui/Caption/HUD/KnownInfoDialog:None");
			}
			list.Add(new KnownInfo(info2, iconKey, KnownInfoType.Partner));
			if (isHuman && (flag || flag2) && simDescription2.CareerManager != null && simDescription2.CareerManager.School != null)
			{
				list.Add(new KnownInfo(simDescription2.CareerManager.School.Name, ResourceKey.CreatePNGKey(simDescription2.CareerManager.School.CareerIcon, 0u), KnownInfoType.School));
			}
			if (GameUtils.IsInstalled(ProductVersion.EP9))
			{
				List<IDegreeEntry> completedDegreeEntries = simDescription2.CareerManager.DegreeManager.GetCompletedDegreeEntries();
				if (completedDegreeEntries.Count > 0)
				{
					KnownInfo item = new KnownInfo("", ResourceKey.kInvalidResourceKey, KnownInfoType.Degree);
					foreach (IDegreeEntry item3 in completedDegreeEntries)
					{
						if (item.mDegreeIcons.Count == 5)
						{
							list.Add(item);
							item = new KnownInfo("", ResourceKey.kInvalidResourceKey, KnownInfoType.Degree);
						}
						item.mDegreeIcons.Add(ResourceKey.CreatePNGKey(item3.DegreeIcon, 0u));
					}
					list.Add(item);
				}
			}
			if (simDescription2.IsRich)
			{
				list.Add(new KnownInfo(Localization.LocalizeString(simDescription2.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:IsRich"), ResourceKey.CreatePNGKey("w_simoleon_32", 0u), KnownInfoType.Rich));
			}
		}
		else if (simDescription is MiniSimDescription miniSimDescription)
		{
			list = miniSimDescription.GetKnownInfoOfSelf();
		}
		return list;
	}

	public List<KnownInfo> GetKnownInfoList(SimDescription otherSimDesc, InformationLearnedAboutSim learnedInfo)
	{
		List<KnownInfo> list = new List<KnownInfo>();
		if (otherSimDesc != null)
		{
			bool isHuman = otherSimDesc.IsHuman;
			bool flag = (otherSimDesc.Age & CASAgeGenderFlags.Teen) != 0;
			bool flag2 = (otherSimDesc.Age & CASAgeGenderFlags.Child) != 0;
			string info = Localization.LocalizeString("Ui/Caption/HUD/RelationshipsPanel:UnknownTrait");
			foreach (Trait item3 in otherSimDesc.TraitManager.List)
			{
				if (!item3.IsVisible || !Localization.HasLocalizationString(item3.TraitNameInfo))
				{
					continue;
				}
				bool flag3 = false;
				foreach (TraitNames trait in learnedInfo.Traits)
				{
					if (item3.Guid == trait)
					{
						list.Add(new KnownInfo(item3.TraitName(otherSimDesc.IsFemale), item3.IconKey, KnownInfoType.Trait));
						flag3 = true;
						break;
					}
				}
				if (!flag3)
				{
					list.Add(new KnownInfo(info, ResourceKey.CreatePNGKey("trait_unknown", 0u), KnownInfoType.TraitUnknown));
				}
			}
			Localization.LocalizeString("Ui/Caption/HUD/RelationshipsPanel:UnknownChip");
			if (otherSimDesc.TraitChipManager != null)
			{
				if (otherSimDesc.TraitChipManager.Count > 0)
				{
					foreach (TraitChip installedTraitChip in otherSimDesc.TraitChipManager.GetInstalledTraitChips())
					{
						if (!Localization.HasLocalizationString(installedTraitChip.TraitChipNameKey))
						{
							continue;
						}
						bool flag4 = false;
						foreach (TraitChipName traitChip in learnedInfo.TraitChips)
						{
							if (installedTraitChip.TraitChipName == traitChip)
							{
								list.Add(new KnownInfo(Localization.LocalizeString(installedTraitChip.TraitChipNameKey), installedTraitChip.IconKey, KnownInfoType.TraitChip));
								flag4 = true;
								break;
							}
						}
						if (!flag4)
						{
							list.Add(new KnownInfo(info, ResourceKey.CreatePNGKey("trait_unknown", 0u), KnownInfoType.TraitChipUnknown));
						}
					}
				}
				else
				{
					list.Add(new KnownInfo(Localization.LocalizeString("Ui/Caption/HUD/KnownInfoDialog:None"), ResourceKey.kInvalidResourceKey, KnownInfoType.TraitChip));
				}
			}
			if (isHuman && learnedInfo.CareerKnown && !flag2)
			{
				bool flag5 = false;
				WorldName currentWorld = GameUtils.GetCurrentWorld();
				if (otherSimDesc.HomeWorld != currentWorld && GameUtils.GetWorldType(currentWorld) == WorldType.Vacation)
				{
					MiniSimDescription miniSimDescription = MiniSimDescription.Find(otherSimDesc.SimDescriptionId);
					if (miniSimDescription != null)
					{
						ResourceKey iconKey = (string.IsNullOrEmpty(miniSimDescription.JobIcon) ? ResourceKey.kInvalidResourceKey : ResourceKey.CreatePNGKey(miniSimDescription.JobIcon, 0u));
						string empty = string.Empty;
						empty = ((!string.IsNullOrEmpty(miniSimDescription.JobOrServiceName)) ? Localization.LocalizeString(miniSimDescription.IsFemale, miniSimDescription.JobOrServiceName) : Localization.LocalizeString(miniSimDescription.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:Unemployed"));
						list.Add(new KnownInfo(empty, iconKey, KnownInfoType.Career));
						flag5 = true;
					}
				}
				if (!flag5)
				{
					CareerManager careerManager = otherSimDesc.CareerManager;
					if (careerManager != null && careerManager.Occupation != null)
					{
						Occupation occupation = careerManager.Occupation;
						string careerIcon = occupation.CareerIcon;
						ResourceKey iconKey2 = (string.IsNullOrEmpty(careerIcon) ? ResourceKey.kInvalidResourceKey : ResourceKey.CreatePNGKey(careerIcon, 0u));
						KnownInfoType type = (occupation.IsAcademicCareer ? KnownInfoType.AcademicCareer : KnownInfoType.Career);
						list.Add(new KnownInfo(occupation.CurLevelJobTitle, iconKey2, type));
					}
					else if (otherSimDesc.CreatedByService != null && Sims3.Gameplay.Services.Services.IsSimDescriptionInAnyServicePool(otherSimDesc))
					{
						string text = otherSimDesc.CreatedByService.ServiceType.ToString();
						string info2 = Localization.LocalizeString(otherSimDesc.IsFemale, "Gameplay/Services/Title:" + text);
						list.Add(new KnownInfo(info2, ResourceKey.kInvalidResourceKey, KnownInfoType.Career));
					}
					else if (otherSimDesc.AssignedRole != null && !string.IsNullOrEmpty(otherSimDesc.AssignedRole.CareerTitleKey))
					{
						list.Add(new KnownInfo(Localization.LocalizeString(otherSimDesc.IsFemale, otherSimDesc.AssignedRole.CareerTitleKey), ResourceKey.kInvalidResourceKey, KnownInfoType.Career));
					}
					else if (careerManager != null && careerManager.Occupation == null && careerManager.RetiredCareer != null)
					{
						list.Add(new KnownInfo(Localization.LocalizeString("Ui/Caption/HUD/Career:Retired"), ResourceKey.CreatePNGKey(careerManager.RetiredCareer.CareerIcon, 0u), KnownInfoType.Career));
					}
					else
					{
						list.Add(new KnownInfo(Localization.LocalizeString(otherSimDesc.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:Unemployed"), ResourceKey.kInvalidResourceKey, KnownInfoType.Career));
					}
				}
			}
			if (learnedInfo.PartnerKnown)
			{
				string text2 = null;
				ResourceKey iconKey3 = ResourceKey.kInvalidResourceKey;
				if (otherSimDesc.Partner != null)
				{
					text2 = otherSimDesc.Partner.FirstName;
					Relationship relationship = otherSimDesc.GetRelationship(otherSimDesc.Partner, createIfNone: false);
					iconKey3 = RelationshipFunctions.GetLTRRelationshipImageKey(relationship.LTR.CurrentLTR, relationship.IsPetToPetRelationship);
				}
				else
				{
					if (otherSimDesc.HomeWorld != GameUtils.GetCurrentWorld())
					{
						MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(otherSimDesc.SimDescriptionId);
						if (miniSimDescription2 != null && miniSimDescription2.PartnerId != 0)
						{
							MiniSimDescription miniSimDescription3 = MiniSimDescription.Find(miniSimDescription2.PartnerId);
							if (miniSimDescription3 != null)
							{
								text2 = miniSimDescription3.FirstName;
								MiniRelationship miniRelationship = miniSimDescription2.GetMiniRelationship(miniSimDescription3) as MiniRelationship;
								iconKey3 = RelationshipFunctions.GetLTRRelationshipImageKey(miniRelationship.CurrentLTR, miniRelationship.IsPetToPetRelationship);
							}
						}
					}
					if (string.IsNullOrEmpty(text2))
					{
						text2 = Localization.LocalizeString("Ui/Caption/HUD/KnownInfoDialog:None");
					}
				}
				list.Add(new KnownInfo(text2, iconKey3, KnownInfoType.Partner));
			}
			if (isHuman && (flag || flag2) && otherSimDesc.CareerManager != null && otherSimDesc.CareerManager.School != null)
			{
				list.Add(new KnownInfo(otherSimDesc.CareerManager.School.Name, ResourceKey.CreatePNGKey(otherSimDesc.CareerManager.School.CareerIcon, 0u), KnownInfoType.School));
			}
			if (learnedInfo.IsRichAndKnownToBeRich)
			{
				list.Add(new KnownInfo(Localization.LocalizeString(otherSimDesc.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:IsRich"), ResourceKey.CreatePNGKey("w_simoleon_32", 0u), KnownInfoType.Rich));
			}
			if (isHuman && learnedInfo.SignKnown && !otherSimDesc.IsEP11Bot)
			{
				Zodiac zodiac = otherSimDesc.Zodiac;
				list.Add(new KnownInfo(Localization.LocalizeString(otherSimDesc.IsFemale, "Ui/Caption/HUD/KnownInfoDialog:" + zodiac), ResourceKey.CreatePNGKey("sign_" + zodiac.ToString() + "_sm", 0u), KnownInfoType.Zodiac));
			}
			if (isHuman && learnedInfo.AlmaMaterKnown)
			{
				if (otherSimDesc.AlmaMater != AlmaMater.None)
				{
					list.Add(new KnownInfo(otherSimDesc.AlmaMaterName, ResourceKey.CreatePNGKey("w_simple_school_career_s", 0u), KnownInfoType.AlmaMater));
				}
				if (otherSimDesc.CareerManager != null && otherSimDesc.CareerManager.DegreeManager != null && otherSimDesc.CareerManager.DegreeManager.GetDegreeEntries().Count > 0)
				{
					list.Add(new KnownInfo(Localization.LocalizeString("Ui/Caption/HUD/KnownInfoTooltip:UniversityAlmaMater"), ResourceKey.CreatePNGKey("moodlet_just_graduated", ResourceUtils.ProductVersionToGroupId(ProductVersion.EP9)), KnownInfoType.AlmaMater));
				}
			}
			uint celebrityLevel = otherSimDesc.CelebrityLevel;
			if (celebrityLevel != 0)
			{
				KnownInfo item = new KnownInfo(otherSimDesc.CelebrityManager.LevelName, ResourceKey.CreatePNGKey("hud_i_celebrity_page", 0u), KnownInfoType.CelebrityLevel);
				item.mCelebrityLevel = celebrityLevel;
				list.Add(item);
			}
			if (learnedInfo.IsSocialGroupsKnown)
			{
				TraitManager traitManager = otherSimDesc.TraitManager;
				SkillManager skillManager = otherSimDesc.SkillManager;
				if (traitManager != null && skillManager != null)
				{
					if (traitManager.HasElement(TraitNames.InfluenceNerd))
					{
						InfluenceSkill skill = skillManager.GetSkill<InfluenceSkill>(SkillNames.InfluenceNerd);
						if (skill != null && skill.SkillLevel > 0)
						{
							list.Add(new KnownInfo(Localization.LocalizeString("Ui/Tooltips/SocialGroup:Nerd") + "(" + skill.SkillLevel + ")", ResourceKey.CreatePNGKey("trait_SocialGroup01_s", ResourceUtils.ProductVersionToGroupId(ProductVersion.EP9)), KnownInfoType.SocialGroup));
						}
					}
					if (traitManager.HasElement(TraitNames.InfluenceSocialite))
					{
						InfluenceSkill skill2 = skillManager.GetSkill<InfluenceSkill>(SkillNames.InfluenceSocialite);
						if (skill2 != null && skill2.SkillLevel > 0)
						{
							list.Add(new KnownInfo(Localization.LocalizeString("Ui/Tooltips/SocialGroup:Jock") + "(" + skill2.SkillLevel + ")", ResourceKey.CreatePNGKey("trait_SocialGroup03_s", ResourceUtils.ProductVersionToGroupId(ProductVersion.EP9)), KnownInfoType.SocialGroup));
						}
					}
					if (traitManager.HasElement(TraitNames.InfluenceRebel))
					{
						InfluenceSkill skill3 = skillManager.GetSkill<InfluenceSkill>(SkillNames.InfluenceRebel);
						if (skill3 != null && skill3.SkillLevel > 0)
						{
							list.Add(new KnownInfo(Localization.LocalizeString("Ui/Tooltips/SocialGroup:Rebel") + "(" + skill3.SkillLevel + ")", ResourceKey.CreatePNGKey("trait_SocialGroup02_s", ResourceUtils.ProductVersionToGroupId(ProductVersion.EP9)), KnownInfoType.SocialGroup));
						}
					}
				}
			}
			if (learnedInfo.NumDegreesKnown() > 0)
			{
				KnownInfo item2 = new KnownInfo("", ResourceKey.kInvalidResourceKey, KnownInfoType.Degree);
				otherSimDesc.CareerManager.DegreeManager.GetCompletedDegreeEntries();
				foreach (AcademicDegreeNames degree in learnedInfo.Degrees)
				{
					AcademicDegree element = otherSimDesc.CareerManager.DegreeManager.GetElement(degree);
					if (element != null && element.IsDegreeCompleted)
					{
						if (item2.mDegreeIcons.Count == 5)
						{
							list.Add(item2);
							item2 = new KnownInfo("", ResourceKey.kInvalidResourceKey, KnownInfoType.Degree);
						}
						ResourceKey resourceKey = ResourceKey.CreatePNGKey(element.DegreeIcon, 0u);
						item2.mDegreeIcons.Add(resourceKey);
						item2.mIconKey = resourceKey;
						item2.mInfo = element.DegreeName;
					}
				}
				list.Add(item2);
			}
		}
		return list;
	}

	public string GetLTRRelationshipString(IMiniSimDescription curSimDesc, IMiniSimDescription otherSimDesc)
	{
		string result = string.Empty;
		SimDescription simDescription = curSimDesc as SimDescription;
		SimDescription simDescription2 = otherSimDesc as SimDescription;
		if (simDescription != null && simDescription2 != null)
		{
			Relationship relationship = null;
			if (simDescription.IsValidDescription && simDescription2.IsValidDescription)
			{
				relationship = Relationship.Get(simDescription, simDescription2, createIfNone: false);
			}
			if (relationship != null)
			{
				LTRData lTRData = LTRData.Get(relationship.LTR.CurrentLTR);
				result = lTRData.GetRelationshipText(simDescription, simDescription2);
			}
			else
			{
				result = simDescription.GetMyFamilialDescriptionFor(simDescription2);
			}
		}
		else
		{
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(curSimDesc.SimDescriptionId);
			if (miniSimDescription != null)
			{
				foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
				{
					if (miniRelationship.SimDescriptionId == otherSimDesc.SimDescriptionId)
					{
						if (!string.IsNullOrEmpty(miniRelationship.FamilialString))
						{
							return miniRelationship.FamilialString;
						}
						LTRData lTRData2 = LTRData.Get(miniRelationship.CurrentLTR);
						return lTRData2.GetName(curSimDesc, otherSimDesc);
					}
				}
			}
		}
		return result;
	}

	public IRelationship GetRelationshipWith(ISimDescription simDescription)
	{
		if (mSavedCurrentSim != null)
		{
			Relationship relationship = Relationship.Get(mSavedCurrentSim.SimDescription, simDescription as SimDescription, createIfNone: false);
			if (relationship != null)
			{
				return new UIRelationship(relationship, mSavedCurrentSim);
			}
		}
		return null;
	}

	private void OnRewardTraitsChanged()
	{
		if (this.RewardTraitsChanged != null)
		{
			this.RewardTraitsChanged();
		}
	}

	private void OnLifetimePointsChanged()
	{
		if (this.LifetimePointsChanged != null)
		{
			this.LifetimePointsChanged();
		}
	}

	public static void ShowTraitsPickerDialog(object traitCost)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		ShowTraitsPickerDialog(traitCost, selectedActor);
	}

	public static void ShowTraitsPickerDialog(object traitCost, Sim sim)
	{
		if (sim == null)
		{
			return;
		}
		sim.BuffManager.RemoveElement(BuffNames.GoingWild);
		Dictionary<ulong, ITraitEntryInfo> dictionary = new Dictionary<ulong, ITraitEntryInfo>(sim.TraitManager.List.Count);
		Dictionary<ulong, ITraitEntryInfo> dictionary2 = new Dictionary<ulong, ITraitEntryInfo>(sim.TraitManager.List.Count);
		foreach (Trait item in sim.TraitManager.List)
		{
			if (item.IsVisible && !item.RobotOnly)
			{
				if (!sim.TraitManager.IsAcademicTrait(item.Guid))
				{
					dictionary.Add((ulong)item.Guid, item);
				}
				else
				{
					dictionary2.Add((ulong)item.Guid, item);
				}
			}
		}
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = sim.SimDescription.GetCASAGSAvailabilityFlags();
		List<Trait> list = new List<Trait>();
		foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
		{
			if (getDictionaryTrait.IsVisible && (getDictionaryTrait.AgeSpeciesAvailabiltiyFlag & cASAGSAvailabilityFlags) != 0 && !sim.TraitManager.IsAcademicTrait(getDictionaryTrait.Guid))
			{
				list.Add(getDictionaryTrait);
			}
		}
		List<ITraitEntryInfo> list2 = new List<ITraitEntryInfo>(list.Count);
		foreach (Trait item2 in list)
		{
			list2.Add(item2);
		}
		int num = sim.SimDescription.MaxTraits;
		if (sim.IsPet && dictionary.Count > num)
		{
			num = dictionary.Count;
		}
		List<ulong> list3 = TraitsPickerDialog.Show(sim.SimDescription, num, dictionary, list2, dictionary2, bAllowChangeCurrent: true, bInCAS: false, center: false, (int)traitCost, isNewborn: false, 0, allowConflicting: false, TraitSlot.Normal);
		IEnumerator<Trait> enumerator4 = sim.TraitManager.List.GetEnumerator();
		SimDescription simDescription = sim.SimDescription;
		while (enumerator4.MoveNext())
		{
			if (enumerator4.Current.IsVisible && (list3 == null || !list3.Contains((ulong)enumerator4.Current.Guid)) && !sim.TraitManager.IsAcademicTrait(enumerator4.Current.Guid))
			{
				Trait traitFromDictionary = TraitManager.GetTraitFromDictionary(enumerator4.Current.Guid);
				if (traitFromDictionary != null)
				{
					simDescription.RemoveTrait(traitFromDictionary);
					PetReinforcementManager.AddedOrRemovedTraitWithPicker(simDescription, traitFromDictionary, added: false);
					enumerator4 = sim.TraitManager.List.GetEnumerator();
				}
			}
		}
		if (list3 != null)
		{
			foreach (ulong item3 in list3)
			{
				if (!sim.TraitManager.HasElement((TraitNames)item3))
				{
					Trait traitFromDictionary2 = TraitManager.GetTraitFromDictionary((TraitNames)item3);
					if (traitFromDictionary2 != null)
					{
						simDescription.AddTrait(traitFromDictionary2);
						PetReinforcementManager.AddedOrRemovedTraitWithPicker(simDescription, traitFromDictionary2, added: true);
					}
				}
			}
		}
		if (sim.SocialComponent != null)
		{
			sim.SocialComponent.UpdateTraits();
		}
	}

	public static void ShowTraitsPickerDialogForUniversityGraduateTrait()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		ShowTraitsPickerDialogForUniversityGraduateTrait(selectedActor);
	}

	public static void ShowTraitsPickerDialogForUniversityGraduateTrait(object simObject)
	{
		if (simObject is Sim sim)
		{
			ShowTraitsPickerDialogForUniversityGraduateTrait(sim);
		}
	}

	public static void ShowTraitsPickerDialogForUniversityGraduateTrait(Sim sim)
	{
		if (sim == null)
		{
			return;
		}
		sim.BuffManager.RemoveElement(BuffNames.GoingWild);
		Dictionary<ulong, ITraitEntryInfo> dictionary = null;
		TraitNames traitNames = TraitNames.Unknown;
		if (sim.TraitManager.UniversityGraduateTrait != null)
		{
			SimpleMessageDialog.Show("", Localization.LocalizeString(sim.IsFemale, "Gameplay/Objects/Rewards:ReplacingDegreeTrait", sim), ModalDialog.PauseMode.PauseSimulator);
			dictionary = new Dictionary<ulong, ITraitEntryInfo>(1);
			dictionary.Add((ulong)sim.TraitManager.UniversityGraduateTrait.Guid, sim.TraitManager.UniversityGraduateTrait);
			traitNames = sim.TraitManager.UniversityGraduateTrait.Guid;
		}
		else
		{
			SimpleMessageDialog.Show("", Localization.LocalizeString(sim.IsFemale, "Gameplay/Objects/Rewards:DegreeTraitFirstTime", sim), ModalDialog.PauseMode.PauseSimulator);
			TraitNames suggestedTrait = AcademicDegreeManager.GetSuggestedTrait(sim);
			if (suggestedTrait != TraitNames.Unknown)
			{
				Trait traitFromDictionary = TraitManager.GetTraitFromDictionary(suggestedTrait);
				dictionary = new Dictionary<ulong, ITraitEntryInfo>(1);
				dictionary.Add((ulong)suggestedTrait, traitFromDictionary);
			}
			else
			{
				dictionary = new Dictionary<ulong, ITraitEntryInfo>(0);
			}
		}
		Dictionary<ulong, ITraitEntryInfo> dictionary2 = new Dictionary<ulong, ITraitEntryInfo>(sim.TraitManager.List.Count);
		foreach (Trait item in sim.TraitManager.List)
		{
			if (item.IsVisible && !item.RobotOnly && !sim.TraitManager.IsAcademicTrait(item.Guid))
			{
				dictionary2.Add((ulong)item.Guid, item);
			}
		}
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = sim.SimDescription.GetCASAGSAvailabilityFlags();
		List<Trait> list = new List<Trait>();
		foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
		{
			if (getDictionaryTrait.IsVisible && (getDictionaryTrait.AgeSpeciesAvailabiltiyFlag & cASAGSAvailabilityFlags) != 0 && (traitNames == getDictionaryTrait.Guid || !sim.TraitManager.HasElement(getDictionaryTrait.Guid)))
			{
				list.Add(getDictionaryTrait);
			}
		}
		List<ITraitEntryInfo> list2 = new List<ITraitEntryInfo>(list.Count);
		foreach (Trait item2 in list)
		{
			list2.Add(item2);
		}
		List<ulong> list3 = TraitsPickerDialog.Show(sim.SimDescription, 1, dictionary, list2, dictionary2, bAllowChangeCurrent: true, bInCAS: false, center: false, 0, isNewborn: false, 0, allowConflicting: false, TraitSlot.UniversityGraduate);
		if (list3 != null && list3.Count > 0)
		{
			bool flag = true;
			if (sim.TraitManager.UniversityGraduateTrait != null && list3[0] == (ulong)sim.TraitManager.UniversityGraduateTrait.Guid)
			{
				flag = false;
			}
			if (flag)
			{
				Trait traitFromDictionary2 = TraitManager.GetTraitFromDictionary((TraitNames)list3[0]);
				sim.SimDescription.RemoveUniversityGraduateTrait();
				sim.SimDescription.AddUniversityGraduateTrait(traitFromDictionary2);
				if (sim.SocialComponent != null)
				{
					sim.SocialComponent.UpdateTraits();
				}
			}
		}
		else
		{
			sim.SimDescription.RemoveUniversityGraduateTrait();
		}
	}

	public static void ShowTraitsPickerDialogForSocialGroupTrait()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		ShowTraitsPickerDialogForSocialGroupTrait(selectedActor);
	}

	public static void ShowTraitsPickerDialogForSocialGroupTrait(object influenceTupleObject)
	{
		if (influenceTupleObject is InfluenceSkill.NewTraitTuple newTraitTuple)
		{
			ShowTraitsPickerDialogForSocialGroupTrait(newTraitTuple.mSim, newTraitTuple.mTrait);
		}
	}

	public static void ShowTraitsPickerDialogForSocialGroupTrait(Sim sim, Trait suggestedTrait)
	{
		if (sim == null || !sim.IsSelectable)
		{
			return;
		}
		sim.BuffManager.RemoveElement(BuffNames.GoingWild);
		Dictionary<ulong, ITraitEntryInfo> dictionary = new Dictionary<ulong, ITraitEntryInfo>(sim.TraitManager.List.Count);
		foreach (Trait item in sim.TraitManager.List)
		{
			if (item.IsVisible && !item.RobotOnly && !sim.TraitManager.IsAcademicTrait(item.Guid))
			{
				dictionary.Add((ulong)item.Guid, item);
			}
		}
		Dictionary<ulong, ITraitEntryInfo> dictionary2 = null;
		TraitNames traitNames = TraitNames.Unknown;
		if (sim.TraitManager.SocialGroupTrait != null)
		{
			SimpleMessageDialog.Show("", Localization.LocalizeString(sim.IsFemale, "Gameplay/Objects/Rewards:ReplacingSocialTrait", sim), ModalDialog.PauseMode.PauseSimulator);
			dictionary2 = new Dictionary<ulong, ITraitEntryInfo>(1);
			dictionary2.Add((ulong)sim.TraitManager.SocialGroupTrait.Guid, sim.TraitManager.SocialGroupTrait);
			traitNames = sim.TraitManager.SocialGroupTrait.Guid;
		}
		else
		{
			SimpleMessageDialog.Show("", Localization.LocalizeString(sim.IsFemale, "Gameplay/Objects/Rewards:SocialTraitFirstTime", sim), ModalDialog.PauseMode.PauseSimulator);
			if (suggestedTrait != null)
			{
				dictionary2 = new Dictionary<ulong, ITraitEntryInfo>(1);
				dictionary2.Add((ulong)suggestedTrait.Guid, suggestedTrait);
			}
			else
			{
				dictionary2 = new Dictionary<ulong, ITraitEntryInfo>(0);
			}
		}
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = sim.SimDescription.GetCASAGSAvailabilityFlags();
		List<Trait> list = new List<Trait>();
		foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
		{
			if (getDictionaryTrait.IsVisible && (getDictionaryTrait.AgeSpeciesAvailabiltiyFlag & cASAGSAvailabilityFlags) != 0 && (traitNames == getDictionaryTrait.Guid || !sim.TraitManager.HasElement(getDictionaryTrait.Guid)))
			{
				list.Add(getDictionaryTrait);
			}
		}
		List<ITraitEntryInfo> list2 = new List<ITraitEntryInfo>(list.Count);
		foreach (Trait item2 in list)
		{
			list2.Add(item2);
		}
		List<ulong> list3 = TraitsPickerDialog.Show(sim.SimDescription, 1, dictionary2, list2, dictionary, bAllowChangeCurrent: true, bInCAS: false, center: false, 0, isNewborn: false, 0, allowConflicting: false, TraitSlot.SocialGroup);
		if (list3 != null && list3.Count > 0)
		{
			bool flag = true;
			if (sim.TraitManager.SocialGroupTrait != null && list3[0] == (ulong)sim.TraitManager.SocialGroupTrait.Guid)
			{
				flag = false;
			}
			if (flag)
			{
				Trait traitFromDictionary = TraitManager.GetTraitFromDictionary((TraitNames)list3[0]);
				sim.SimDescription.RemoveSocialGroupTrait();
				sim.SimDescription.AddSocialGroupTrait(traitFromDictionary);
				if (sim.SocialComponent != null)
				{
					sim.SocialComponent.UpdateTraits();
				}
			}
		}
		else
		{
			sim.SimDescription.RemoveSocialGroupTrait();
		}
	}

	public static void ShowDegreePicker(object traitCost)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null)
		{
			ShowDegreePicker(activeActor, traitCost);
		}
	}

	public static void ShowDegreePicker(Sim sim, object traitCost)
	{
		List<ObjectPicker.HeaderInfo> list = new List<ObjectPicker.HeaderInfo>();
		List<ObjectPicker.TabInfo> list2 = new List<ObjectPicker.TabInfo>();
		list.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:Degree", "Ui/Tooltip/ObjectPicker:Name", 230));
		if (sim == null)
		{
			return;
		}
		ObjectPicker.TabInfo tabInfo = new ObjectPicker.TabInfo("shop_all_r2", string.Empty, new List<ObjectPicker.RowInfo>());
		for (int i = 1; i < 7; i++)
		{
			AcademicDegree element = sim.CareerManager.DegreeManager.GetElement((AcademicDegreeNames)i);
			if (element == null || !element.HasEarnedDegree())
			{
				ObjectPicker.RowInfo rowInfo = new ObjectPicker.RowInfo(i, new List<ObjectPicker.ColumnInfo>());
				string text = Localization.LocalizeString("Gameplay/Excel/AcademicDegrees/AcademicDegrees:" + (AcademicDegreeNames)i);
				List<ObjectPicker.ColumnInfo> columnInfo = rowInfo.ColumnInfo;
				columnInfo.Add(new ObjectPicker.TextColumn(text));
				tabInfo.RowInfo.Add(rowInfo);
			}
		}
		if (tabInfo.RowInfo.Count == 0)
		{
			return;
		}
		list2.Add(tabInfo);
		List<ObjectPicker.RowInfo> list3 = ObjectPickerDialog.Show(modal: true, ModalDialog.PauseMode.PauseSimulator, Localization.LocalizeString("Ui/Caption/ObjectPicker:Degree"), Localization.LocalizeString("Ui/Caption/ObjectPicker:OK"), Localization.LocalizeString("Ui/Caption/ObjectPicker:Cancel"), list2, list, 1, new Vector2(-1f, -1f), viewTypeToggle: false, null, showHeadersAndToggle: false, disableCloseButton: false);
		if (list3.Count == 0)
		{
			return;
		}
		ulong result = 0uL;
		ulong.TryParse(list3[0].Item.ToString(), out result);
		if (result == 0)
		{
			return;
		}
		AcademicDegree academicDegree = sim.CareerManager.DegreeManager.GetElement((AcademicDegreeNames)result);
		int num = 0;
		if (academicDegree == null)
		{
			academicDegree = sim.CareerManager.DegreeManager.AddNewDegree((AcademicDegreeNames)result);
			num = academicDegree.AcademicDegreeStaticData.RequiredNumberOfCredit;
		}
		else
		{
			num = academicDegree.AcademicDegreeStaticData.RequiredNumberOfCredit - academicDegree.EarnedNumberOfCreditsTowardDegree;
		}
		academicDegree.CommitCreditsAndGpaEarnedForTerm(num, AcademicsUtility.kGradeBPercent);
		sim.CareerManager.DegreeManager.AwardGeneralsBonusCredits();
		EventTracker.SendEvent(new AcademicEvent(EventTypeId.kCommittedDegreeProgress, sim, academicDegree, num, AcademicsUtility.CalculateGrade(AcademicsUtility.kGradeBPercent)));
		if (academicDegree.IsDegreeCompleted)
		{
			if (!sim.IsEP11Bot)
			{
				sim.TraitManager.UniversityGraduateTraitEnabled = true;
				Simulator.AddObject(new OneShotFunctionWithParams(ShowTraitsPickerDialogForUniversityGraduateTrait, sim));
			}
			academicDegree.GiveUniversityDiploma(sim, Localization.LocalizeString("Gameplay/Excel/traits/TraitList:HonoraryDegree"));
			Career.ShowUploadResumeTns(sim);
		}
		int currentLifetimePoints = Responder.Instance.HudModel.CurrentLifetimePoints - (int)traitCost;
		Responder.Instance.HudModel.CurrentLifetimePoints = currentLifetimePoints;
	}

	public static void ShowLifetimeWishDialog(object traitCost)
	{
		ShowLifetimeWishDialog(traitCost, Sim.ActiveActor, allowCancel: true);
	}

	public static void ShowLifetimeWishDialog(object traitCost, Sim sim, bool allowCancel)
	{
		if (sim == null || (sim.SimDescription.IsEP11Bot && !sim.SimDescription.TraitManager.HasElement(1433270944659617984uL)))
		{
			return;
		}
		SimDescription simDescription = sim.SimDescription;
		List<IInitialMajorWish> topMajorDreamMatches = DreamsAndPromisesManager.GetTopMajorDreamMatches(simDescription);
		List<IInitialMajorWish> allMajorDreamMatches = DreamsAndPromisesManager.GetAllMajorDreamMatches(simDescription);
		if (topMajorDreamMatches.Count > 0 || allMajorDreamMatches.Count > 0)
		{
			uint lifetimeWish = simDescription.LifetimeWish;
			uint num = LifetimeWishSelectionDialog.Show(simDescription, Localization.LocalizeString("Ui/Caption/LifetimeWishSelectionDialog:InitialCaption"), topMajorDreamMatches, allMajorDreamMatches, allowCancel);
			if (lifetimeWish != num && num != 0)
			{
				simDescription.LifetimeWish = num;
				sim.DreamsAndPromisesManager.TryAddLifetimeWish();
				int currentLifetimePoints = Responder.Instance.HudModel.CurrentLifetimePoints - (int)traitCost;
				Responder.Instance.HudModel.CurrentLifetimePoints = currentLifetimePoints;
			}
		}
	}

	public static void ShowChangeFavoritesDialog(object traitCost)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null)
		{
			FavoriteFoodType favoriteFood = activeActor.SimDescription.FavoriteFood;
			FavoriteMusicType favoriteMusic = activeActor.SimDescription.FavoriteMusic;
			Color favoriteColor = activeActor.SimDescription.FavoriteColor;
			ChangeFavoritesDialog.Result result = ChangeFavoritesDialog.Show(activeActor.SimDescription);
			if (result != null && (favoriteFood != result.mFavoriteFood || favoriteMusic != result.mFavoriteMusic || favoriteColor != result.mFavoriteColor))
			{
				activeActor.SimDescription.FavoriteFood = result.mFavoriteFood;
				activeActor.SimDescription.FavoriteMusic = result.mFavoriteMusic;
				activeActor.SimDescription.FavoriteColor = result.mFavoriteColor;
				int currentLifetimePoints = Responder.Instance.HudModel.CurrentLifetimePoints - (int)traitCost;
				Responder.Instance.HudModel.CurrentLifetimePoints = currentLifetimePoints;
				(Responder.Instance.HudModel as HudModel).OnSimFavoritesChanged(activeActor.ObjectId);
			}
		}
	}

	public static void ShowCleanedSlateTNS(object traitCost)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null)
		{
			activeActor.ShowTNSIfSelectable(TNSNames.CleanedSlateNotice, activeActor, null, activeActor);
			int currentLifetimePoints = Responder.Instance.HudModel.CurrentLifetimePoints - (int)traitCost;
			Responder.Instance.HudModel.CurrentLifetimePoints = currentLifetimePoints;
		}
	}

	public bool IsTraitReinforced(ITraitEntryInfo traitInfo)
	{
		if (mSavedCurrentSim != null)
		{
			return mSavedCurrentSim.TraitManager.HasTraitBeenTrained((TraitNames)traitInfo.TraitGuid);
		}
		return false;
	}

	public bool IsUniversityGraduateTrait(ITraitEntryInfo traitInfo)
	{
		if (mSavedCurrentSim != null && mSavedCurrentSim.TraitManager.UniversityGraduateTrait != null && mSavedCurrentSim.TraitManager.UniversityGraduateTrait.Guid == (TraitNames)traitInfo.TraitGuid)
		{
			return true;
		}
		return false;
	}

	public bool IsSocialGroupTrait(ITraitEntryInfo traitInfo)
	{
		if (mSavedCurrentSim != null && mSavedCurrentSim.TraitManager.SocialGroupTrait != null && mSavedCurrentSim.TraitManager.SocialGroupTrait.Guid == (TraitNames)traitInfo.TraitGuid)
		{
			return true;
		}
		return false;
	}

	public RewardTraitAdditionResult AddRewardTraits(IUIRewardTrait traitToAdd)
	{
		return AddRewardTraits(traitToAdd, 0);
	}

	private static string LocalizeRewardString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Objects/Rewards:" + name, parameters);
	}

	public RewardTraitAdditionResult AddRewardTraits(IUIRewardTrait traitToAdd, int traitCost)
	{
		RewardTraitAdditionResult result = RewardTraitAdditionResult.NotAdded;
		Sim selectedActor = PlumbBob.SelectedActor;
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = false;
		bool flag5 = false;
		TraitNames guid;
		BuffManager buffManager;
		if (selectedActor != null)
		{
			TraitManager traitManager = selectedActor.TraitManager;
			if (traitToAdd is RewardTrait rewardTrait)
			{
				bool flag6 = true;
				guid = rewardTrait.GameplayTrait.Guid;
				switch (guid)
				{
				case TraitNames.MidLifeCrisis:
				case TraitNames.MidlifeCrisisPet:
					flag = true;
					flag6 = false;
					break;
				case TraitNames.ChangeLifetimeWish:
					flag2 = true;
					flag6 = false;
					break;
				case TraitNames.ChangeOfTaste:
					flag3 = true;
					flag6 = false;
					break;
				case TraitNames.CleanSlate:
					flag6 = false;
					flag4 = true;
					RomanceVisibilityState.ExecuteCleanSlateBehavior(selectedActor);
					break;
				case TraitNames.HonoraryDegree:
					flag6 = false;
					flag5 = true;
					break;
				}
				bool bShowAddToInventoryTNS = true;
				bool bInHouseholdInventory = true;
				Sim rewardedSim = selectedActor;
				bool isFemale = selectedActor.IsFemale;
				if (GiveRewardObjects(selectedActor, guid, rewardTrait.GameplayTrait.ProductVersion, ref bShowAddToInventoryTNS, ref bInHouseholdInventory, ref rewardedSim))
				{
					if (bInHouseholdInventory)
					{
						if (bShowAddToInventoryTNS)
						{
							rewardedSim?.ShowTNSIfSelectable(LocalizeRewardString(isFemale, "RewardObjectPurchased"), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, rewardedSim.ObjectId);
						}
						result = RewardTraitAdditionResult.InFamilyInventory;
					}
					else
					{
						if (bShowAddToInventoryTNS)
						{
							rewardedSim?.ShowTNSIfSelectable(LocalizeRewardString(isFemale, "RewardObjectPurchasedInSimInventory"), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, rewardedSim.ObjectId);
						}
						result = RewardTraitAdditionResult.InSimInventory;
					}
					flag6 = false;
				}
				if (guid == TraitNames.NerdInfluence || guid == TraitNames.SocialiteInfluence || guid == TraitNames.RebelInfluence)
				{
					result = RewardTraitAdditionResult.AddWithoutAnimation;
				}
				if (guid == TraitNames.MyBestFriend)
				{
					if (selectedActor.Household.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human) && !GameUtils.IsOnVacation() && !GameUtils.IsUniversityWorld() && !GameUtils.IsFutureWorld())
					{
						Simulator.AddObject(new OneShotFunctionWithParams(OccultFrankenstein.CreateLifetimeRewardFrankenStein, selectedActor));
						selectedActor.ShowTNSIfSelectable(LocalizeRewardString(isFemale, "RewardObjectPurchasedFrankensim"), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, selectedActor.ObjectId);
						result = RewardTraitAdditionResult.InFamilyHousehold;
					}
					else
					{
						string name = "SimHouseholdTooLarge";
						if (GameUtils.IsOnVacation() || GameUtils.IsUniversityWorld() || GameUtils.IsFutureWorld())
						{
							name = "InVacationWorld";
						}
						SimpleMessageDialog.Show(LocalizeRewardString(isFemale, "RewardObjectNotPurchased"), LocalizeRewardString(isFemale, name), ModalDialog.PauseMode.PauseSimulator);
						result = RewardTraitAdditionResult.NotAdded;
					}
					flag6 = false;
				}
				if (guid == TraitNames.FairyQueen && selectedActor.SimDescription.IsFairy && selectedActor.OccultManager.GetOccultType(OccultTypes.Fairy) is OccultFairy occultFairy)
				{
					occultFairy.AddHoveringFairies();
				}
				if (flag6)
				{
					Trait conflictingTrait = null;
					traitManager.IsConflictingTrait(guid, out conflictingTrait);
					if (conflictingTrait != null)
					{
						traitManager.RemoveElement(conflictingTrait.TraitGuid);
						SimpleMessageDialog.Show(LocalizeRewardString(isFemale, "ConflictingTraitRefunded"), LocalizeRewardString(isFemale, "ConflictingTraitRefundedMessage", rewardTrait.GameplayTrait.TraitName(isFemale), conflictingTrait.TraitName(isFemale)), ModalDialog.PauseMode.PauseSimulator);
					}
					traitManager.AddElement(guid);
					traitManager.AddTraitEffects(selectedActor.SimDescription, guid);
					OnRewardTraitsChanged();
					result = RewardTraitAdditionResult.InRewardTraitsDialog;
					buffManager = selectedActor.BuffManager;
					TraitNames traitNames = guid;
					if ((long)traitNames <= -5502835435391930800L)
					{
						switch (traitNames)
						{
						case TraitNames.StrongStomach:
							buffManager.RemoveElement(BuffNames.Nauseous);
							buffManager.RemoveElement(BuffNames.Seasick);
							break;
						case TraitNames.PermaMermaid:
							buffManager.RemoveElement(BuffNames.DivingDeficiency);
							buffManager.RemoveElement(BuffNames.AdaptingToLand);
							break;
						case TraitNames.LungsOfSteel:
							buffManager.RemoveElement(BuffNames.BreathingComfortably);
							buffManager.RemoveElement(BuffNames.BreathingShallowly);
							buffManager.RemoveElement(BuffNames.GaspingForAir);
							break;
						}
					}
					else
					{
						if ((long)traitNames <= -1876311876124498557L)
						{
							if ((long)traitNames < -1876311876124498558L)
							{
								goto IL_0555;
							}
							switch ((long)traitNames - -1876311876124498558L)
							{
							case 0L:
								goto IL_0424;
							case 1L:
								goto IL_048f;
							}
						}
						switch (traitNames)
						{
						case TraitNames.VomitImmunityPet:
							buffManager.RemoveElement(BuffNames.Nauseous);
							buffManager.RemoveElement(BuffNames.NauseousPet);
							break;
						case TraitNames.Simmunity:
							buffManager.RemoveElement(BuffNames.Nauseous);
							buffManager.RemoveElement(BuffNames.AllergyHaze);
							buffManager.RemoveElement(BuffNames.Germy);
							break;
						}
					}
				}
				goto IL_0555;
			}
			goto IL_0568;
		}
		goto IL_0616;
		IL_0555:
		EventTracker.SendEvent(new GuidEvent<TraitNames>(EventTypeId.kRewardPurchased, null, guid));
		goto IL_0568;
		IL_0616:
		return result;
		IL_0568:
		if (flag)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(ShowTraitsPickerDialog, traitCost));
		}
		else if (flag2)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(ShowLifetimeWishDialog, traitCost));
		}
		else if (flag3)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(ShowChangeFavoritesDialog, traitCost));
		}
		else if (flag4)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(ShowCleanedSlateTNS, traitCost));
		}
		else if (flag5)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(ShowDegreePicker, traitCost));
		}
		goto IL_0616;
		IL_048f:
		buffManager.RemoveElement(BuffNames.GettingWarm);
		buffManager.RemoveElement(BuffNames.SweatingProfusely);
		buffManager.RemoveElement(BuffNames.Sunburnt);
		buffManager.RemoveElement(BuffNames.PleasantlyWarm);
		buffManager.RemoveElement(BuffNames.StartingToSweat);
		goto IL_0555;
		IL_0424:
		buffManager.RemoveElement(BuffNames.TeethChattering);
		buffManager.RemoveElement(BuffNames.Frostbitten);
		buffManager.RemoveElement(BuffNames.GettingChilly);
		buffManager.RemoveElement(BuffNames.PleasantlyChilly);
		buffManager.RemoveElement(BuffNames.StartingToShiver);
		buffManager.RemoveElement(BuffNames.FrostyFace);
		SimTemperature.ForceThaw(selectedActor);
		goto IL_0555;
	}

	private bool GiveRewardObjects(Sim activeSim, TraitNames traitAdded, ProductVersion productVersion, ref bool bShowAddToInventoryTNS, ref bool bInHouseholdInventory, ref Sim rewardedSim)
	{
		if ((long)traitAdded <= 1059472126261649920L)
		{
			if ((long)traitAdded <= -5377016234745909216L)
			{
				switch (traitAdded)
				{
				case TraitNames.WitchMagicHands:
					bInHouseholdInventory = false;
					bShowAddToInventoryTNS = false;
					AddObjToInventory(activeSim.Inventory, "magicHandsLHR", productVersion);
					return false;
				case TraitNames.YoungAgain:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "potionYoungAgain", productVersion);
				case TraitNames.Inheritance:
				{
					int num = RandomUtil.GetInt(Sim.LifeTimeRewardInheritanceMin, Sim.LifeTimeRewardInheritanceMax);
					activeSim.ShowTNSIfSelectable(Localization.LocalizeGenderString("Gameplay/Actors/Sim:LifeTimeRewardInheritanceTNS", activeSim, activeSim, num), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, activeSim.ObjectId);
					activeSim.ModifyFunds(num);
					bShowAddToInventoryTNS = false;
					return true;
				}
				case TraitNames.HoverBed:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "bedDoubleHover", productVersion);
				case TraitNames.MermadicKelp:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "MermaidicKelp", productVersion);
				case TraitNames.HiddenIslandMap:
				{
					bInHouseholdInventory = false;
					IGameObject gameObject = GlobalFunctions.CreateObject("PaintingIslandMap" + RandomUtil.GetInt(1, 3), productVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null);
					bool flag = AddObjToInventory(activeSim.Inventory, gameObject);
					if (flag)
					{
						if (UnchartedIslandMarker.DiscoverByType(activeSim, UnchartedIslandMarker.DiscoveryType.TreasureHunt))
						{
							activeSim.ShowTNSIfSelectable(Localization.LocalizeString(activeSim.IsFemale, "Gameplay/Objects/Miscellaneous/MessageInABottle:MapReconstructed", activeSim), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, gameObject.ObjectId);
						}
						else
						{
							flag = false;
							gameObject.Destroy();
						}
					}
					else
					{
						gameObject?.Destroy();
					}
					return flag;
				}
				}
			}
			else if ((long)traitAdded <= -3526036656978813019L)
			{
				switch (traitAdded)
				{
				case TraitNames.BotChipBundle:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "sculptureGiftBoxEP11", productVersion);
				case TraitNames.CERemoteControl:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "causeAndEffectRemote", productVersion);
				case TraitNames.FutureSimLHR:
					activeSim.GrantCellPhone(destroyPhone: true, ignoreTraitTestForFuturePhone: true);
					activeSim.Inventory.Find<IPhoneFuture>()?.SetPhoneSkin(PhoneSkins.SkinDefault);
					return false;
				}
			}
			else if ((long)traitAdded <= -2815875425791985232L)
			{
				switch (traitAdded)
				{
				case TraitNames.WitchHiddenTrait:
					bInHouseholdInventory = false;
					activeSim.GrantMagicWand(bForce: true);
					activeSim.GrantWitchTraitBroom(bForce: true);
					return false;
				case TraitNames.MotiveMobile:
				{
					bool result = false;
					if (GlobalFunctions.CreateObject("CarMotiveMobile", productVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) is CarMotiveMobile carMotiveMobile)
					{
						bInHouseholdInventory = false;
						activeSim.SetPreferredVehicle(carMotiveMobile);
						result = activeSim.Inventory.TryToAdd(carMotiveMobile);
					}
					return result;
				}
				}
			}
			else
			{
				if ((long)traitAdded <= -1876311876124498555L)
				{
					if ((long)traitAdded < -1876311876124498556L)
					{
						goto IL_097e;
					}
					switch ((long)traitAdded - -1876311876124498556L)
					{
					case 0L:
						bInHouseholdInventory = false;
						if (AddObjToInventory(activeSim.Inventory, "cloudRay", ProductVersion.EP8))
						{
							return true;
						}
						return false;
					case 1L:
						bInHouseholdInventory = false;
						if (AddObjToInventory(activeSim.Inventory, "WeatherMachine", ProductVersion.EP8))
						{
							EventTracker.SendEvent(EventTypeId.kBuyWeatherMachine, activeSim);
							return true;
						}
						return false;
					}
				}
				if (traitAdded == TraitNames.FlyingVacuum)
				{
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "magicBroomVacuum", productVersion);
				}
			}
		}
		else if ((long)traitAdded <= 7744221293964775456L)
		{
			if ((long)traitAdded <= 1577950071782982353L)
			{
				switch (traitAdded)
				{
				case TraitNames.ForeverYoung:
				case TraitNames.CloneMe:
					switch (traitAdded - 1577950071782982352L)
					{
					case (TraitNames)1uL:
						bInHouseholdInventory = false;
						if (activeSim.IsHuman && AddObjToInventory(activeSim.Inventory, "voucherCloneMe", ProductVersion.EP4))
						{
							activeSim.ShowTNSIfSelectable(TNSNames.CloneMeVoucherReceivedTNS);
							bShowAddToInventoryTNS = false;
							return true;
						}
						return false;
					case TraitNames.Unknown:
						bInHouseholdInventory = false;
						if (AddObjToInventory(activeSim.Inventory, "potionAgeFreeze", ProductVersion.EP4))
						{
							activeSim.ShowTNSIfSelectable(TNSNames.AgeFreezePotionReceivedTNS);
							bShowAddToInventoryTNS = false;
							return true;
						}
						return false;
					}
					break;
				case TraitNames.PhilosophersStone:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "philosopherStone", productVersion);
				case TraitNames.MapToTheStars:
				{
					Household household = activeSim.Household;
					if (household != null)
					{
						household.SetOwnedMapToTheStars();
						foreach (Sim allActor in household.AllActors)
						{
							allActor.MapTagManager?.RefreshUnknownCelebrityLotMapTags();
						}
					}
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "mapToTheStarsReward", productVersion);
				}
				}
			}
			else
			{
				switch (traitAdded)
				{
				case TraitNames.Aromainator:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "HomeAromaInator", productVersion);
				case TraitNames.GenieLamp:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "GenieLamp", productVersion);
				case TraitNames.YoungAgainPet:
				{
					bInHouseholdInventory = false;
					Sim sim = null;
					foreach (Sim sim2 in activeSim.Household.Sims)
					{
						if (sim == null)
						{
							sim = sim2;
							continue;
						}
						Relationship relationship = sim.GetRelationship(activeSim, bCreateIfNotPresent: false);
						Relationship relationship2 = sim2.GetRelationship(activeSim, bCreateIfNotPresent: false);
						if (relationship != null && relationship2 != null && relationship.LTR.Liking < relationship2.LTR.Liking)
						{
							sim = sim2;
						}
					}
					rewardedSim = sim;
					return AddObjToInventory(sim.Inventory, "youngAgainPetPotion", productVersion);
				}
				case TraitNames.CloneMePet:
					bInHouseholdInventory = false;
					if (activeSim.IsPet && AddObjToInventory(activeSim.Inventory, "voucherCloneMePet", ProductVersion.EP5))
					{
						activeSim.ShowTNSIfSelectable(TNSNames.CloneMeVoucherPetReceivedTNS);
						bShowAddToInventoryTNS = false;
						return true;
					}
					return false;
				}
			}
		}
		else if ((long)traitAdded <= 8068762026313529232L)
		{
			if ((long)traitAdded <= 7744221293964775563L)
			{
				if ((long)traitAdded < 7744221293964775559L)
				{
					goto IL_097e;
				}
				switch (traitAdded - 7744221293964775559L)
				{
				case TraitNames.Unknown:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "petbowlbottomless", productVersion);
				case (TraitNames)1uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "petbedlifetimereward", productVersion);
				case (TraitNames)2uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "pethygienator", productVersion);
				case (TraitNames)3uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "boxStallAllLifetimeReward", productVersion);
				case (TraitNames)4uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "saltlickcelestial", productVersion);
				}
			}
			switch (traitAdded)
			{
			case TraitNames.SocialiteInfluence:
				bInHouseholdInventory = false;
				bShowAddToInventoryTNS = false;
				InfluenceSkill.RewardInfluenceSkillExp(activeSim, SkillNames.InfluenceSocialite, InfluenceSkillSocialite.kSocialiteInfluenceLHRPoints);
				activeSim.ShowTNSIfSelectable(TNSNames.SocialiteInfluenceSkillBoostFromLHR, activeSim, activeSim);
				return true;
			case TraitNames.BoxStallSuperPet:
				return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "boxStallAllLifetimeReward", productVersion);
			}
		}
		else
		{
			switch (traitAdded)
			{
			case TraitNames.Teleporter:
			case TraitNames.CollectionHelper:
			case TraitNames.FoodReplicator:
			case TraitNames.MoodModifier:
			case TraitNames.BodySculptor:
				switch (traitAdded - 8118019941275608080L)
				{
				case TraitNames.Unknown:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "Teleporter", productVersion);
				case (TraitNames)1uL:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "CollectionHelper", productVersion);
				case (TraitNames)2uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "FoodReplicator", productVersion);
				case (TraitNames)3uL:
					bInHouseholdInventory = false;
					return AddObjToInventory(activeSim.Inventory, "MoodletManager", productVersion);
				case (TraitNames)4uL:
					return AddObjToInventory(activeSim.Household.SharedFamilyInventory.Inventory, "BodySculptor", productVersion);
				}
				break;
			case TraitNames.NerdInfluence:
				bInHouseholdInventory = false;
				bShowAddToInventoryTNS = false;
				InfluenceSkill.RewardInfluenceSkillExp(activeSim, SkillNames.InfluenceNerd, InfluenceSkillNerd.kNerdInfluenceLHRPoints);
				activeSim.ShowTNSIfSelectable(TNSNames.NerdInfluenceSkillBoostFromLHR, activeSim, activeSim);
				return true;
			case TraitNames.RebelInfluence:
				bInHouseholdInventory = false;
				bShowAddToInventoryTNS = false;
				InfluenceSkill.RewardInfluenceSkillExp(activeSim, SkillNames.InfluenceRebel, InfluenceSkillRebel.kRebelInfluenceLHRPoints);
				activeSim.ShowTNSIfSelectable(TNSNames.RebelInfluenceSkillBoostFromLHR, activeSim, activeSim);
				return true;
			case TraitNames.SocialGroupTrait:
				bInHouseholdInventory = false;
				bShowAddToInventoryTNS = false;
				activeSim.TraitManager.SocialGroupTraitEnabled = true;
				Simulator.AddObject(new OneShotFunctionWithParams(ShowTraitsPickerDialogForSocialGroupTrait, new InfluenceSkill.NewTraitTuple(activeSim, null)));
				return true;
			}
		}
		goto IL_097e;
		IL_097e:
		return false;
	}

	private bool AddObjToInventory(Inventory inv, string medatorName, ProductVersion productVersion)
	{
		IGameObject toAdd = GlobalFunctions.CreateObject(medatorName, productVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null);
		return AddObjToInventory(inv, toAdd);
	}

	private bool AddObjToInventory(Inventory inv, IGameObject toAdd)
	{
		if (!(toAdd is FailureObject) && toAdd != null)
		{
			return inv.TryToAdd(toAdd);
		}
		return false;
	}

	public bool PurchaseAdventureReward(IUIAdventureReward reward, ref ObjectGuid guid)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null && ParserFunctions.TryParseEnum(reward.Guid, out var value, AdventureRewardNames.Unknown))
		{
			GameObject gameObject = AdventureRewards.CreateReward(value);
			if (gameObject != null)
			{
				selectedActor.Inventory.TryToAdd(gameObject);
				guid = gameObject.ObjectId;
				return true;
			}
		}
		return false;
	}

	private void OnCareerPerformanceChanged(Occupation occupation, float performanceValue, float metricAv)
	{
		if (this.CareerPerformanceChanged != null)
		{
			this.CareerPerformanceChanged(occupation, performanceValue, metricAv);
		}
	}

	private void OnCareerUpdated()
	{
		if (this.CareerUpdated != null)
		{
			this.CareerUpdated();
		}
	}

	private void OnJobTrackingUpdate()
	{
		if (this.JobTrackingUpdated != null)
		{
			this.JobTrackingUpdated();
		}
	}

	public void ShowGigScheduleButtonWindow()
	{
		HUDPerformanceCareerGigSchedule.Show();
	}

	public List<UiGigInfo> GetScheduledGigsForActiveSim()
	{
		if (mSavedCurrentSim != null && mSavedCurrentSim.OccupationAsPerformanceCareer != null)
		{
			return mSavedCurrentSim.OccupationAsPerformanceCareer.GetAllScheduledGigs();
		}
		return null;
	}

	public void ShowClassScheduleWindow()
	{
		HUDClassSchedule.Show();
	}

	public List<UIAcademicCourseInfo> GetClassScheduleForActiveSim()
	{
		if (mSavedCurrentSim != null && mSavedCurrentSim.OccupationAsActiveCareer != null)
		{
			return mSavedCurrentSim.OccupationAsAcademicCareer.GetClassSchedule();
		}
		return null;
	}

	private void OnOccultUpdated()
	{
		if (this.OccultUpdated != null)
		{
			this.OccultUpdated();
		}
	}

	public void FlashMagicMotiveBar()
	{
		if (this.MagicMotiveChanged != null)
		{
			this.MagicMotiveChanged();
		}
	}

	public void InitializeSimInfo()
	{
		if (PlumbBob.SelectedActor != null && !PlumbBob.SelectedActor.HasBeenDestroyed)
		{
			OnSelectedSimChanged(new Event(EventTypeId.kEventSimSelected, PlumbBob.SelectedActor, null));
		}
	}

	private CommodityKind[] GetMotives(Sim sim)
	{
		if (sim != null)
		{
			if (sim.IsPet)
			{
				if (sim.IsADogSpecies)
				{
					return kDogMotives;
				}
				if (sim.IsCat)
				{
					return kCatMotives;
				}
				if (sim.IsHorse)
				{
					return kHorseMotives;
				}
			}
			if (sim.SimDescription.YoungAdultOrAbove && sim.SimDescription.IsVampire)
			{
				return kVampireMotives;
			}
			if (sim.SimDescription.IsMatureMermaid)
			{
				return kMermaidMotives;
			}
			if (sim.SimDescription.IsAlienEvolved)
			{
				return kAlienMotives;
			}
			if (sim.SimDescription.IsEP11Bot)
			{
				return kRobotMotives;
			}
		}
		return kMotives;
	}

	private CommodityKind GetMotive(Sim sim, uint motive)
	{
		CommodityKind[] motives = GetMotives(sim);
		if (motive < motives.Length)
		{
			return motives[motive];
		}
		return CommodityKind.None;
	}

	private void UpdateSimInfo(SimInfo info, IActor actor, SimUpdateContext context)
	{
		if (info == null || actor == null || PlumbBob.SelectedActor == null)
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = context == SimUpdateContext.BuffsChange || context == SimUpdateContext.All;
		bool flag5 = context == SimUpdateContext.CelebrityInfoChange || context == SimUpdateContext.All;
		info.mGuid = actor.ObjectId;
		bool flag6 = false;
		if (context != SimUpdateContext.MoodChange)
		{
			string name = actor.Name;
			if (name != info.mName)
			{
				info.mName = name;
				flag6 = true;
			}
		}
		Sim sim = actor as Sim;
		if (sim != null)
		{
			info.mIsFemale = sim.IsFemale;
			info.mAge = sim.SimDescription.Age;
			info.mIsPet = sim.IsPet;
			info.mIsFoal = sim.IsFoal;
			info.OccultInfo = sim.OccultManager.GetSimOccultInfo();
			info.mZodiac = sim.SimDescription.Zodiac;
			info.mIsEP11Bot = sim.IsEP11Bot;
			info.mIsUnselectableRoommate = sim.SimDescription.IsNeverSelectable && Household.RoommateManager.IsNPCRoommate(sim);
			if (GameUtils.IsInstalled(ProductVersion.EP3))
			{
				float mCelebrityPointsProgress = 1f;
				CelebrityManager celebrityManager = sim.SimDescription.CelebrityManager;
				uint level = celebrityManager.Level;
				if (level < CelebrityManager.HighestLevel)
				{
					mCelebrityPointsProgress = (float)celebrityManager.Points / (float)celebrityManager.GetGoalPointsForCurrentLevel();
				}
				info.mCelebrityPointsProgress = mCelebrityPointsProgress;
				info.mCelebrityLevel = level;
			}
			else
			{
				info.mCelebrityPointsProgress = 0f;
				info.mCelebrityLevel = 0u;
			}
		}
		else
		{
			info.mIsFemale = false;
			info.mAge = CASAgeGenderFlags.Adult;
			info.mIsPet = false;
			info.mIsFoal = false;
			info.mIsEP11Bot = false;
		}
		MoodManager moodManager = actor.MoodManager;
		if (moodManager != null)
		{
			MoodID moodID = TranslateMood(actor);
			int moodFlavor = (int)moodManager.MoodFlavor;
			int moodValue = moodManager.MoodValue;
			if (moodID != info.mMood)
			{
				info.mMood = moodID;
				flag = true;
			}
			if (moodFlavor != info.mActualMoodFlavor)
			{
				info.mActualMoodFlavor = moodFlavor;
				flag = true;
			}
			if (info.mMoodValue != moodValue || flag4)
			{
				float alpha = 1f;
				info.mMoodValue = moodValue;
				info.mMoodFillColor = Vector3ToColor(moodManager.GetMoodFillColor(ref alpha), alpha);
				info.mMoodBackColor = Vector3ToColor(moodManager.GetMoodBackColor(ref alpha), alpha);
				info.mMoodSingleColor = Vector3ToColor(moodManager.GetMoodSingleColor(ref alpha), alpha);
				flag2 = true;
			}
			info.mMoodPenaltyFromEnemies = TraitFunctions.MeanTraitMoodPenaltyForEnemies(sim);
		}
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			info.mIsCurrent = selectedActor.ObjectId == actor.ObjectId;
		}
		if (actor.Motives != null)
		{
			OccultTypes occultTypes = actor.CurrentOccultType;
			if (occultTypes == OccultTypes.Fairy)
			{
				Motive motive = actor.Motives.GetMotive(CommodityKind.AuraPower);
				if (motive != null)
				{
					info.OccultInfo.MagicMotiveValue = motive.UIValue;
				}
			}
			if (occultTypes == OccultTypes.Witch)
			{
				Motive motive2 = actor.Motives.GetMotive(CommodityKind.MagicFatigue);
				if (motive2 != null)
				{
					info.OccultInfo.MagicMotiveValue = 0f - motive2.UIValue;
				}
			}
			for (int i = 0; (long)i < 6L; i++)
			{
				CommodityKind motive3 = GetMotive(selectedActor, (uint)i);
				SimDescription simDescription = actor.SimDescription;
				Motives motives = actor.Motives;
				Motive motive4 = actor.Motives.GetMotive(motive3);
				if (motive4 == null)
				{
					switch (motive3)
					{
					case CommodityKind.Social:
						info.mMotives[i].mValue = -1000f;
						info.mMotives[i].mMoodlet = null;
						info.mMotives[i].mArrowValue = 0;
						info.mMotives[i].mFillColor = info.mMotives[i].mBackColor;
						info.mMotives[i].mBackColor = new Color(0u);
						break;
					case CommodityKind.Fun:
						info.mMotives[i].mValue = -1000f;
						info.mMotives[i].mMoodlet = null;
						info.mMotives[i].mArrowValue = 0;
						info.mMotives[i].mFillColor = info.mMotives[i].mBackColor;
						info.mMotives[i].mBackColor = new Color(0u);
						break;
					}
					continue;
				}
				switch (motive4.Commodity)
				{
				case CommodityKind.Energy:
					if (simDescription.IsAlienEvolved)
					{
						motive4 = motives.GetMotive(CommodityKind.AlienBrainPower);
					}
					break;
				case CommodityKind.Hygiene:
					if (simDescription.IsMatureMermaid)
					{
						motive4 = motives.GetMotive(CommodityKind.MermaidDermalHydration);
					}
					break;
				}
				if (motive4 == null)
				{
					continue;
				}
				float uIValue = motive4.UIValue;
				if (uIValue != info.mMotives[i].mValue || flag4)
				{
					info.mMotives[i].mValue = uIValue;
					float alpha2 = 1f;
					info.mMotives[i].mBackColor = Vector3ToColor(motive4.GetMotiveBackColor(ref alpha2), alpha2);
					if ((occultTypes == OccultTypes.Vampire && motives.GetMotive(CommodityKind.VampireThirst) == null) || (occultTypes == OccultTypes.Mermaid && motives.GetMotive(CommodityKind.MermaidDermalHydration) == null))
					{
						occultTypes = OccultTypes.None;
					}
					info.mMotives[i].mFillColor = Vector3ToColor(motive4.GetMotiveFillColor(ref alpha2, occultTypes), alpha2);
					BuffNames currentMoodlet = sim.Motives.GetCurrentMoodlet(GetMotive(selectedActor, (uint)i));
					if (currentMoodlet != BuffNames.Undefined)
					{
						BuffInstance element = actor.BuffManager.GetElement(currentMoodlet);
						if (element != null)
						{
							info.mMotives[i].mMoodlet = element;
						}
					}
					else
					{
						info.mMotives[i].mMoodlet = null;
					}
					flag3 = true;
				}
				info.mMotives[i].mArrowValue = (int)motive4.UIArrow;
			}
		}
		if (flag4)
		{
			info.mBuffs.Clear();
			info.mBuffValue = 0;
			BuffManager buffManager = actor.BuffManager;
			if (buffManager != null && buffManager.Buffs != null)
			{
				List<BuffInstance> list = new List<BuffInstance>(buffManager.Buffs);
				list.Sort(BuffInstanceSortPredicate);
				foreach (BuffInstance item in list)
				{
					Buff mBuff = item.mBuff;
					if (mBuff != null)
					{
						info.mBuffs.Add(item);
						info.mBuffValue += item.mEffectValue;
					}
				}
			}
		}
		if (this.SimMoodChanged != null && flag)
		{
			this.SimMoodChanged(info);
		}
		if (this.SimMoodValueChanged != null && flag2)
		{
			this.SimMoodValueChanged(info);
		}
		if (this.SimMotivesChanged != null && flag3 && info.mIsCurrent)
		{
			this.SimMotivesChanged(info);
		}
		if (this.SimBuffsChanged != null && flag4)
		{
			this.SimBuffsChanged(info);
		}
		if (this.SimNameChanged != null && flag6)
		{
			this.SimNameChanged(info.mGuid);
		}
		if (this.SimCelebrityInfoChanged != null && flag5)
		{
			this.SimCelebrityInfoChanged(info);
		}
	}

	private SimInfo CreateSimInfoFromSimDescription(SimDescription simDesc)
	{
		SimInfo simInfo = null;
		BoardingSchool.BoardingSchoolInfo boardingSchool = simDesc.BoardingSchool;
		if (boardingSchool != null && boardingSchool.IsEnrolled && BoardingSchool.BoardingSchoolData.sBoardingSchoolDataList.TryGetValue(boardingSchool.CurrentSchoolType, out var value))
		{
			simInfo = new SimInfo();
			simInfo.UninstantiatedButInHousehold = true;
			simInfo.UninstantiatedSimDescriptionId = simDesc.SimDescriptionId;
			string text = Localization.LocalizeString(value.SchoolNameKey);
			simInfo.ReasonForNotBeingInstantiated = Localization.LocalizeGenderString("Gameplay/ChildAndTeenUpdates/BoardingSchool:SkewerText", simDesc.IsFemale, simDesc.IsFemale, text);
			simInfo.mAge = simDesc.Age;
			simInfo.mIsFemale = simDesc.IsFemale;
			simInfo.mName = simDesc.FullName;
			simInfo.mZodiac = simDesc.Zodiac;
			simInfo.mMoodBackColor = new Color(139, 137, 137, 255);
			simInfo.mMoodFillColor = new Color(139, 137, 137, 255);
			simInfo.mMoodSingleColor = new Color(139, 137, 137, 255);
			return simInfo;
		}
		if (simDesc.IsAwayForPassport)
		{
			simInfo = new SimInfo();
			simInfo.UninstantiatedButInHousehold = true;
			simInfo.UninstantiatedSimDescriptionId = simDesc.SimDescriptionId;
			simInfo.ReasonForNotBeingInstantiated = Localization.LocalizeString("Gameplay/Passport:SkewerText", simDesc.GetReturnTimeFromPassport());
			simInfo.mAge = simDesc.Age;
			simInfo.mIsFemale = simDesc.IsFemale;
			simInfo.mName = simDesc.FullName;
			simInfo.mZodiac = simDesc.Zodiac;
			simInfo.mMoodBackColor = new Color(139, 137, 137, 255);
			simInfo.mMoodFillColor = new Color(139, 137, 137, 255);
			simInfo.mMoodSingleColor = new Color(139, 137, 137, 255);
			return simInfo;
		}
		if (ParentsLeavingTownSituation.Adults == null)
		{
			return null;
		}
		ulong simDescriptionId = simDesc.SimDescriptionId;
		if (!ParentsLeavingTownSituation.Adults.Contains(simDescriptionId))
		{
			return null;
		}
		simInfo = new SimInfo();
		simInfo.UninstantiatedButInHousehold = true;
		simInfo.UninstantiatedSimDescriptionId = simDesc.SimDescriptionId;
		simInfo.ReasonForNotBeingInstantiated = Localization.LocalizeGenderString("Gameplay/Situations/TeenParty/ParentsOutOfTown/OutOfTown:SkewerText", simDesc.IsFemale, simDesc.IsFemale);
		simInfo.mAge = simDesc.Age;
		simInfo.mIsPet = simDesc.IsPet;
		simInfo.mIsFoal = simDesc.IsFoal;
		simInfo.mIsFemale = simDesc.IsFemale;
		simInfo.mName = simDesc.FullName;
		simInfo.mZodiac = simDesc.Zodiac;
		simInfo.mMoodBackColor = new Color(139, 137, 137, 255);
		simInfo.mMoodFillColor = new Color(139, 137, 137, 255);
		simInfo.mMoodSingleColor = new Color(139, 137, 137, 255);
		simInfo.mIsEP11Bot = simDesc.IsEP11Bot;
		return simInfo;
	}

	private void UpdateHouseholdThumb()
	{
		if (mCurrentHousehold != null)
		{
			ThumbnailManager.InvalidateHouseholdThumbnail(mCurrentHousehold.HouseholdId, mCurrentHousehold.HouseholdId, ThumbnailSizeMask.Large);
		}
	}

	private Color Vector3ToColor(Vector3 v)
	{
		return new Color
		{
			Red = (byte)(v.x * 255f),
			Green = (byte)(v.y * 255f),
			Blue = (byte)(v.z * 255f),
			Alpha = byte.MaxValue
		};
	}

	private Color Vector3ToColor(Vector3 v, float alpha)
	{
		return new Color
		{
			Red = (byte)(v.x * 255f),
			Green = (byte)(v.y * 255f),
			Blue = (byte)(v.z * 255f),
			Alpha = (byte)(alpha * 255f)
		};
	}

	private int BuffInstanceSortPredicate(BuffInstance x, BuffInstance y)
	{
		int num = BuffInstancePriority(x);
		int num2 = BuffInstancePriority(y);
		if (num > num2)
		{
			return -1;
		}
		if (num == num2)
		{
			if (num == 2)
			{
				if (x.mAdjustedEffectValue > y.mAdjustedEffectValue)
				{
					return -1;
				}
				if (x.mAdjustedEffectValue == y.mAdjustedEffectValue)
				{
					return 0;
				}
				return 1;
			}
			if (x.mAdjustedEffectValue < y.mAdjustedEffectValue)
			{
				return -1;
			}
			if (x.mAdjustedEffectValue == y.mAdjustedEffectValue)
			{
				return 0;
			}
			return 1;
		}
		return 1;
	}

	private int BuffInstancePriority(BuffInstance x)
	{
		if (x.mAdjustedEffectValue < 0)
		{
			return 5;
		}
		if (x.mAdjustedEffectValue == 0)
		{
			switch (x.mBuff.PolarityOverride)
			{
			case Polarity.Negative:
				return 4;
			case Polarity.Warning:
				return 3;
			case Polarity.Neutral:
			case Polarity.NoOverride:
				return 0;
			case Polarity.Positive:
				return 1;
			}
		}
		return 2;
	}

	private SimInfo CreateSimInfo(SimDescription simDesc)
	{
		SimInfo simInfo = null;
		Sim createdSim = simDesc.CreatedSim;
		if (createdSim != null)
		{
			if (simDesc.IsTravelingForPassport)
			{
				simDesc.IsTravelingForPassport = false;
				createdSim.FadeOut(yield: false, destroyObject: true);
				Simulator.AddObject(new OneShotFunctionWithParams(DestroyPassportSim, simDesc));
				createdSim.DisableInteractions(InteractionsDisabledType.All);
				if (createdSim.InteractionQueue != null)
				{
					createdSim.InteractionQueue.CancelAllInteractions();
				}
				createdSim.Motives.FreezeDecayEverythingExcept();
				createdSim.Autonomy.IncrementAutonomyDisabled();
				simInfo = CreateSimInfoFromSimDescription(simDesc);
			}
			else
			{
				simInfo = new SimInfo();
				simInfo.mMoodValue = -1000;
				simInfo.mMood = MoodID.Invalid;
				simInfo.mActualMoodFlavor = -1;
				for (int i = 0; i < 6; i++)
				{
					simInfo.mMotives[i] = new MotiveInfo();
					simInfo.mMotives[i].mValue = -1000f;
					simInfo.mMotives[i].mMoodlet = null;
					simInfo.mMotives[i].mArrowValue = 0;
					simInfo.mMotives[i].mBackColor = new Color(0u);
					simInfo.mMotives[i].mFillColor = new Color(0u);
				}
				UpdateSimInfo(simInfo, createdSim, SimUpdateContext.All);
				createdSim.MoodManager.MoodChanged += simInfo.OnMoodChanged;
				createdSim.Motives.MotiveChanged += simInfo.OnMotivesChanged;
				createdSim.BuffManager.BuffsChanged += simInfo.OnBuffsChanged;
				createdSim.SocialComponent.RelationshipsChanged += simInfo.OnRelationshipChanged;
				createdSim.SocialComponent.SocializingStarted += simInfo.OnSocializingStarted;
				createdSim.CelebrityManager.CelebrityInfoChanged += simInfo.OnCelebrityInfoChanged;
			}
		}
		else
		{
			simInfo = CreateSimInfoFromSimDescription(simDesc);
		}
		return simInfo;
	}

	private void DestroyPassportSim(object simDesc)
	{
		SimDescription simDescription = (SimDescription)simDesc;
		if (simDescription.IsAwayForPassport)
		{
			simDescription.CreatedSim.OnReset();
			simDescription.CreatedSim.Destroy();
		}
	}

	private SimInfo CreateSimInfo(ObjectGuid objectGuid)
	{
		SimInfo result = null;
		Sim sim = GameObject.GetObject<Sim>(objectGuid);
		if (sim != null)
		{
			result = CreateSimInfo(sim.SimDescription);
		}
		return result;
	}

	private void RemoveSimInfo(SimInfo simInfo)
	{
		IActor actor = GameObject.GetObject<IActor>(simInfo.mGuid);
		if (actor != null)
		{
			actor.MoodManager.MoodChanged -= simInfo.OnMoodChanged;
			actor.Motives.MotiveChanged -= simInfo.OnMotivesChanged;
			actor.BuffManager.BuffsChanged -= simInfo.OnBuffsChanged;
			actor.SocialComponent.RelationshipsChanged -= simInfo.OnRelationshipChanged;
			actor.SocialComponent.SocializingStarted -= simInfo.OnSocializingStarted;
			if (actor.CelebrityManager != null)
			{
				actor.CelebrityManager.CelebrityInfoChanged -= simInfo.OnCelebrityInfoChanged;
			}
		}
	}

	private void ClearSimList()
	{
		foreach (SimInfo mSim in mSimList)
		{
			RemoveSimInfo(mSim);
		}
		mSimList.Clear();
	}

	private void ClearVisitorList()
	{
		foreach (SimInfo mVisitor in mVisitorList)
		{
			RemoveSimInfo(mVisitor);
		}
		mVisitorList.Clear();
	}

	private SimInfo FindSimInfo(ObjectGuid objectGuid)
	{
		foreach (SimInfo mSim in mSimList)
		{
			if (mSim.mGuid == objectGuid)
			{
				return mSim;
			}
		}
		foreach (SimInfo mVisitor in mVisitorList)
		{
			if (mVisitor.mGuid == objectGuid)
			{
				return mVisitor;
			}
		}
		return null;
	}

	public string GetCurrentMotiveName(uint motive)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		bool isFemale = selectedActor.IsFemale;
		CommodityKind motive2 = GetMotive(selectedActor, motive);
		BuffNames currentMoodlet = selectedActor.Motives.GetCurrentMoodlet(motive2);
		ulong key = (ulong)currentMoodlet;
		BuffInstance value = null;
		if (BuffManager.BuffDictionary.TryGetValue(key, out value) && value != null && value.mBuff != null)
		{
			return Localization.LocalizeString(isFemale, value.mBuffName);
		}
		return "";
	}

	public string GetCurrentMotiveDescription(uint motive)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		bool isFemale = selectedActor.IsFemale;
		CommodityKind motive2 = GetMotive(selectedActor, motive);
		BuffNames currentMoodlet = selectedActor.Motives.GetCurrentMoodlet(motive2);
		ulong key = (ulong)currentMoodlet;
		BuffInstance value = null;
		if (BuffManager.BuffDictionary.TryGetValue(key, out value) && value != null && value.mBuff != null)
		{
			return Localization.LocalizeString(isFemale, value.InstanceDescription, selectedActor);
		}
		return "";
	}

	public bool IsInteractionCancellableByPlayer(ulong interactionID)
	{
		return Sim.ActiveActor.InteractionQueue.IsInteractionCancellableByPlayer(interactionID);
	}

	public bool CancelInteraction(ulong interactionID)
	{
		return Sim.ActiveActor.InteractionQueue.CancelInteraction(interactionID);
	}

	public void CancelPosture()
	{
		Sim.ActiveActor.InteractionQueue.CancelPosture(Sim.ActiveActor);
	}

	public void CancelSocializing()
	{
		Sim.ActiveActor.InteractionQueue.CancelSocializing(Sim.ActiveActor);
	}

	public List<IInteractionInstance> GetInteractionList()
	{
		List<IInteractionInstance> list = new List<IInteractionInstance>();
		if (Sim.ActiveActor != null && Sim.ActiveActor.InteractionQueue != null)
		{
			foreach (InteractionInstance interaction in Sim.ActiveActor.InteractionQueue.InteractionList)
			{
				list.Add(interaction);
			}
		}
		return list;
	}

	public IInteractionInstance GetCurrentInteraction()
	{
		return Sim.ActiveActor.InteractionQueue.GetCurrentInteraction();
	}

	public bool IsNestedInteractionForCurrentPosture(IInteractionInstance iinstance)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor.Posture != null)
		{
			InteractionInstance interactionInstance = iinstance as InteractionInstance;
			bool flag = true;
			if (interactionInstance is SocialInteractionBase socialInteractionBase && activeActor.Posture is Sim.SocializingPosture)
			{
				flag &= activeActor.Conversation != null && activeActor.Conversation == socialInteractionBase.Target.Conversation;
			}
			if (flag)
			{
				return activeActor.Posture.Satisfies(interactionInstance.PosturePreconditions, interactionInstance.Target, activeActor.Posture.GetRequiredCheck());
			}
			return false;
		}
		return false;
	}

	public bool CurrentSimHasValidInteractionsOn(ObjectGuid objGuid, ScenePickArgs eventArgs)
	{
		bool result = false;
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		Sim activeActor = Sim.ActiveActor;
		if (gameObject != null && activeActor != null)
		{
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(null, activeActor, new InteractionPriority(InteractionPriorityLevel.UserDirected), autonomous: false, cancellableByPlayer: true, eventArgs.AsGameObjectHit());
			result = gameObject.HasAnyInteraction(activeActor, ref parameters);
		}
		return result;
	}

	public bool CurrentSimScubaLotTest(Vector3 worldPos)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && activeActor.Posture is ScubaDiving && worldPos.y < World.GetSeaLevel())
		{
			return activeActor.LotCurrent == LotManager.GetLotAtPoint(worldPos);
		}
		return true;
	}

	public bool CurrentSimHasValidInventoryInteractionsOn(ObjectGuid objGuid, bool isStack)
	{
		bool result = false;
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		Sim activeActor = Sim.ActiveActor;
		if (gameObject != null && activeActor != null && gameObject.ItemComp != null && gameObject.ItemComp.InventoryParent != null && (gameObject.ItemComp.InventoryParent.Owner == activeActor || gameObject.ItemComp.InventoryParent.Owner is IHasObjectInventoryInteractions))
		{
			GameObjectHit gameObjectHit = new GameObjectHit(GameObjectHitType.Object);
			gameObjectHit.mId = objGuid.Value;
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(null, activeActor, new InteractionPriority(InteractionPriorityLevel.UserDirected), autonomous: false, cancellableByPlayer: true, gameObjectHit, isStack);
			result = gameObject.HasAnyInventoryInteraction(activeActor, ref parameters);
		}
		return result;
	}

	public void ForwardGameplayClickEvent(ScenePickArgs eventArgs)
	{
		if (eventArgs.mMouseEvent.MouseKey == MouseKeys.kMouseLeft)
		{
			PickObjectTask.Singleton.RequestClickEvent(eventArgs);
		}
		else if (eventArgs.mMouseEvent.MouseKey == MouseKeys.kMouseRight)
		{
			SelectObjectTask.Singleton.RequestClickEvent(eventArgs);
		}
	}

	private void OnInteractionQueueDirtied()
	{
		if (this.InteractionQueueDirtied != null)
		{
			this.InteractionQueueDirtied();
		}
	}

	public void OnPostureChanged()
	{
		if (this.PostureChanged != null)
		{
			this.PostureChanged();
		}
	}

	public void OnAutonomousInteractionCancelledFromUI()
	{
		if (this.AutonomousInteractionCancelledFromUI != null)
		{
			this.AutonomousInteractionCancelledFromUI();
		}
	}

	public ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid)
	{
		return GetThumbnailForGameObject(objGuid, ThumbnailSize.Medium, 0);
	}

	public ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, bool bForceUseSimDescription)
	{
		return GetThumbnailForGameObject(objGuid, ThumbnailSize.Medium, 0, bForceUseSimDescription);
	}

	public ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, ThumbnailSize size, int index)
	{
		return GetThumbnailForGameObject(objGuid, size, index, bForceUseSimDescription: false);
	}

	public ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, ThumbnailSize size, int index, bool bForceUseSimDescription)
	{
		GameObject gameObject = GameObject.GetObject<GameObject>(objGuid);
		if (gameObject != null)
		{
			if (gameObject is Sim { SimDescription: not null } sim)
			{
				if (bForceUseSimDescription)
				{
					SimOutfit currentOutfit = sim.CurrentOutfit;
					ThumbnailKey result = new ThumbnailKey(currentOutfit, 0, ThumbnailSize.Large, ThumbnailCamera.Default);
					if (sim.SimDescription.IsGhost)
					{
						result.mIndex = (int)(5 + sim.SimDescription.DeathStyle);
					}
					return result;
				}
				return sim.SimDescription.GetThumbnailKey(ThumbnailSize.Large, index);
			}
			ThumbnailKey thumbnailKey = gameObject.GetThumbnailKey();
			thumbnailKey.mSize = size;
			return thumbnailKey;
		}
		return new ThumbnailKey(ResourceKey.kInvalidResourceKey, ThumbnailSize.Medium);
	}

	public ThumbnailKey GetThumbnailForSimDescriptionId(ulong simDescriptionId, ThumbnailSize size, int index)
	{
		return SimDescription.Find(simDescriptionId)?.GetThumbnailKey(size, index) ?? new ThumbnailKey(ResourceKey.kInvalidResourceKey, ThumbnailSize.Large);
	}

	public Tooltip GetTooltipForInventoryItem(Vector2 mousePosition, WindowBase mousedOverWindow, ObjectGuid objGuid, ref Vector2 tooltipPosition)
	{
		if (objGuid != ObjectGuid.InvalidObjectGuid)
		{
			GameObject gameObject = GameObject.GetObject<GameObject>(objGuid);
			if (gameObject != null)
			{
				Tooltip tooltip = gameObject.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
				if (tooltip == null)
				{
					tooltip = new SimpleTextTooltip(gameObject.ToTooltipString());
				}
				return tooltip;
			}
		}
		return null;
	}

	public void NotifyTooltipHidden(ObjectGuid objGuid)
	{
		if (objGuid != ObjectGuid.InvalidObjectGuid)
		{
			GameObject.GetObject<GameObject>(objGuid)?.NotifyTooltipHidden();
		}
	}

	public void PickObjectFromInventory(UIMouseEventArgs eventArgs, ObjectGuid objGuid, bool isStackOfItems)
	{
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		if (gameObject != null)
		{
			PieMenu.ClearInteractions();
			gameObject.OnPickFromInventory(eventArgs, isStackOfItems);
		}
	}

	public bool CanSellObjs(List<ObjectGuid> objGuids, out int price)
	{
		price = 0;
		if (objGuids.Count == 0)
		{
			return false;
		}
		bool flag = true;
		foreach (ObjectGuid objGuid in objGuids)
		{
			IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
			if (gameObject != null)
			{
				int price2 = 0;
				flag &= CanSellObject(gameObject, out price2);
				price += price2;
			}
		}
		if (!flag)
		{
			price = 0;
		}
		return flag;
	}

	public bool CanSellObject(IGameObject obj, out int price)
	{
		price = 0;
		bool flag = true;
		if (obj != null)
		{
			flag &= obj.CanBeSoldBase();
			if (obj is TraitChip)
			{
				price += (obj as TraitChip).Value;
			}
			else
			{
				price += obj.Value;
			}
			Slot[] containmentSlots = obj.GetContainmentSlots();
			Slot[] array = containmentSlots;
			foreach (Slot slotName in array)
			{
				IGameObject containedObject = obj.GetContainedObject(slotName);
				if (containedObject != null)
				{
					int price2 = 0;
					flag &= CanSellObject(containedObject, out price2);
					price += price2;
				}
			}
		}
		if (!flag)
		{
			price = 0;
		}
		return flag;
	}

	public IInventory GetInventoryForObject(ObjectGuid objGuid)
	{
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		if (gameObject != null && gameObject.InventoryComp != null)
		{
			return gameObject.InventoryComp.InventoryUIModel;
		}
		return null;
	}

	public IInventory GetInventoryContainingObject(ObjectGuid objGuid)
	{
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		if (gameObject != null)
		{
			Inventory inventory = Inventory.ParentInventory(gameObject);
			if (inventory != null)
			{
				return inventory.Owner.InventoryComp.InventoryUIModel;
			}
		}
		return null;
	}

	public bool OpenInventoryContainingObject(ObjectGuid objGuid)
	{
		IGameObject gameObject = GameObject.GetObject<IGameObject>(objGuid);
		if (gameObject != null)
		{
			Inventory inventory = Inventory.ParentInventory(gameObject);
			if (inventory != null)
			{
				IGameObject owner = inventory.Owner;
				if (owner is Sim && owner == mSavedCurrentSim)
				{
					HudController.SetInfoState(InfoState.Inventory);
					return true;
				}
				if (!(owner is Sim) && inventory != (FamilyInventory as InventoryModel).Inventory)
				{
					OpenObjectInventoryForOwner(owner);
					return true;
				}
			}
		}
		return false;
	}

	public void CloseSecondaryInventory()
	{
		OpenObjectInventoryForOwner(null);
	}

	public static void OpenObjectInventoryForOwner(IGameObject iobj)
	{
		GameObject gameObject = iobj as GameObject;
		HudModel hudModel = Responder.Instance.HudModel as HudModel;
		SharedFridgeInventory sharedFridgeInventory = gameObject as SharedFridgeInventory;
		if (hudModel.mCurrentSecondaryInventory != null)
		{
			SharedFridgeInventory sharedFridgeInventory2 = GameObject.GetObject<SharedFridgeInventory>(hudModel.mCurrentSecondaryInventory.Owner);
			if (sharedFridgeInventory2 != null)
			{
				GameObject gameObject2 = ((sharedFridgeInventory != null) ? sharedFridgeInventory2.LastOpenedFridge : sharedFridgeInventory2.CurrOpenedFridge);
				if (gameObject2 != null)
				{
					World.SetObjectHighlight(gameObject2.ObjectId, bTurnOn: false);
				}
			}
			else if (hudModel.mCurrentSecondaryInventory.Owner.ObjectFromId<ITreasureChest>() == null)
			{
				World.SetObjectHighlight(hudModel.mCurrentSecondaryInventory.Owner, bTurnOn: false);
			}
		}
		if (gameObject != null && gameObject.InventoryComp != null)
		{
			if (sharedFridgeInventory != null && sharedFridgeInventory.CurrOpenedFridge != null)
			{
				World.SetObjectHighlight(sharedFridgeInventory.CurrOpenedFridge.ObjectId, bTurnOn: true);
			}
			else if (!(gameObject is ITreasureChest))
			{
				World.SetObjectHighlight(gameObject.ObjectId, bTurnOn: true);
			}
			hudModel.mCurrentSecondaryInventory = gameObject.InventoryComp.InventoryUIModel;
			hudModel.OnSecondaryInventoryOwnerChanged(hudModel.SecondaryInventory);
		}
		else
		{
			hudModel.mCurrentSecondaryInventory = null;
			hudModel.OnSecondaryInventoryOwnerChanged(hudModel.SecondaryInventory);
		}
	}

	private void OnSecondaryInventoryOwnerChanged(IInventory inventory)
	{
		if (this.SecondaryInventoryOwnerChanged != null)
		{
			this.SecondaryInventoryOwnerChanged(inventory);
		}
	}

	public void RefreshMapTags()
	{
		MapTagsModel.Singleton.FireMapTagRefreshAll();
	}

	public string LocationIconName(WorldName world)
	{
		return world switch
		{
			WorldName.China => "glb_i_beijing", 
			WorldName.Egypt => "glb_i_cairo", 
			WorldName.France => "glb_i_paris", 
			WorldName.University => "glb_i_university", 
			WorldName.FutureWorld => "hud_mt_i_future_world", 
			_ => null, 
		};
	}

	public string SmallLocationIconName(WorldName world)
	{
		return world switch
		{
			WorldName.China => "aj_i_beijing", 
			WorldName.Egypt => "aj_i_egypt", 
			WorldName.France => "aj_i_paris", 
			_ => null, 
		};
	}

	public string LocationName(WorldName world)
	{
		return LocationName(world, fullName: false);
	}

	public string LocationName(WorldName world, bool fullName)
	{
		switch (world)
		{
		case WorldName.China:
			if (!fullName)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP01:China");
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Gameplay/Visa/TravelUtil:ChinaFull");
		case WorldName.Egypt:
			if (!fullName)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP01:Egypt");
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Gameplay/Visa/TravelUtil:EgyptFull");
		case WorldName.France:
			if (!fullName)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP01:France");
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Gameplay/Visa/TravelUtil:FranceFull");
		case WorldName.University:
			if (!fullName)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP09:University");
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP09:UniversityFull");
		case WorldName.FutureWorld:
			if (!fullName)
			{
				return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP11:Future");
			}
			return Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global/WorldName/EP11:FutureFull");
		default:
			return string.Empty;
		}
	}

	public int GetVisaLevel(WorldName world)
	{
		return Math.Max(0, mSavedCurrentSim.VisaManager.GetVisaLevel(world));
	}

	public void PlayLoadLoopAudio(WorldName world)
	{
		switch (world)
		{
		case WorldName.China:
			AudioManager.MusicMode = MusicMode.TravelChina;
			break;
		case WorldName.Egypt:
			AudioManager.MusicMode = MusicMode.TravelEgypt;
			break;
		case WorldName.France:
			AudioManager.MusicMode = MusicMode.TravelFrance;
			break;
		case WorldName.University:
			AudioManager.MusicMode = MusicMode.TravelUniversity;
			break;
		case WorldName.FutureWorld:
			AudioManager.MusicMode = MusicMode.TravelFuture;
			break;
		case WorldName.Undefined:
			AudioManager.MusicMode = MusicMode.Load;
			break;
		}
	}

	public void StopLoadLoopAudio()
	{
		if (AudioManager.MusicMode != MusicMode.Flyby)
		{
			AudioManager.MusicMode = MusicMode.None;
		}
	}

	public int StartInGameStoreMusicLoopAudio()
	{
		int musicMode = (int)AudioManager.MusicMode;
		AudioManager.MusicMode = MusicMode.InGameStore;
		return musicMode;
	}

	public void StopInGameStoreMusicLoopAudio(int previousMusicMode)
	{
		AudioManager.MusicMode = (MusicMode)previousMusicMode;
	}

	private ListenerAction OnSelectedSimChanged(Event e)
	{
		Job job = null;
		if (mSavedCurrentSim != null)
		{
			if (mSavedCurrentSim.SkillManager != null)
			{
				mSavedCurrentSim.SkillManager.SkillsChanged -= OnSkillChanged;
			}
			if (mSavedCurrentSim.SocialComponent != null)
			{
				mSavedCurrentSim.SocialComponent.SocializingUICallback -= OnRelationshipChanged;
			}
			if (mSavedCurrentSim.CareerManager != null)
			{
				mSavedCurrentSim.CareerManager.CareerUpdated -= OnCareerUpdated;
				mSavedCurrentSim.CareerManager.UpdateJobTracker -= OnJobTrackingUpdate;
				mSavedCurrentSim.CareerManager.CareerPerformanceChanged -= OnCareerPerformanceChanged;
				Occupation occupation = mSavedCurrentSim.Occupation;
				if (occupation != null)
				{
					job = occupation.CurrentJob;
				}
			}
			if (mSavedCurrentSim.OccultManager != null)
			{
				mSavedCurrentSim.OccultManager.OccultUpdated -= OnOccultUpdated;
			}
			mSavedCurrentSim.TraitManager.OnRewardTraitsChanged -= OnRewardTraitsChanged;
			mSavedCurrentSim.SimDescription.OnLifetimeHappinessChanged -= OnLifetimePointsChanged;
			mSavedCurrentSim.SimDescription.OnTraitToDisplayUpdated -= OnTraitUseUpdated;
			if (mSavedCurrentSim.InteractionQueue != null)
			{
				mSavedCurrentSim.InteractionQueue.QueueChanged -= OnInteractionQueueDirtied;
			}
			mSavedCurrentSim.PostureChanged -= OnPostureChanged;
		}
		else
		{
			HudController.EnableBuildMode = InWorldState.CanEnableBuildBuy();
			HudController.EnableBuyMode = InWorldState.CanEnableBuildBuy();
		}
		mSavedCurrentSim = e.Actor as Sim;
		if (e.Actor != null)
		{
			mSavedCurrentSim.SkillManager.SkillsChanged += OnSkillChanged;
			mSavedCurrentSim.SocialComponent.SocializingUICallback += OnRelationshipChanged;
			mSavedCurrentSim.CareerManager.CareerUpdated += OnCareerUpdated;
			mSavedCurrentSim.CareerManager.UpdateJobTracker += OnJobTrackingUpdate;
			mSavedCurrentSim.CareerManager.CareerPerformanceChanged += OnCareerPerformanceChanged;
			mSavedCurrentSim.OccultManager.OccultUpdated += OnOccultUpdated;
			Occupation occupation2 = mSavedCurrentSim.Occupation;
			if (occupation2 != null)
			{
				occupation2.UpdateJobAudio(job);
			}
			else
			{
				job?.StopMusic();
			}
			mSavedCurrentSim.TraitManager.OnRewardTraitsChanged += OnRewardTraitsChanged;
			mSavedCurrentSim.SimDescription.OnLifetimeHappinessChanged += OnLifetimePointsChanged;
			mSavedCurrentSim.SimDescription.OnTraitToDisplayUpdated += OnTraitUseUpdated;
			if (mSavedCurrentSim.InteractionQueue != null)
			{
				mSavedCurrentSim.InteractionQueue.QueueChanged += OnInteractionQueueDirtied;
			}
			mSavedCurrentSim.PostureChanged += OnPostureChanged;
			OnRewardTraitsChanged();
			OnLifetimePointsChanged();
			bool flag = false;
			Household household = e.Actor.Household;
			if (mCurrentHousehold != household)
			{
				if (mCurrentHousehold != null)
				{
					mCurrentHousehold.HouseholdSimsChanged -= OnHouseholdSimChanged;
					mCurrentHousehold.FamilyFundsChanged -= OnFamilyFundsChanged;
					mCurrentHousehold.AncientCoinCountChanged -= OnFamilyAncientCoinCountChanged;
				}
				mCurrentHousehold = household;
				flag = true;
				if (mCurrentHousehold != null)
				{
					mCurrentHousehold.HouseholdSimsChanged += OnHouseholdSimChanged;
					mCurrentHousehold.FamilyFundsChanged += OnFamilyFundsChanged;
					mCurrentHousehold.AncientCoinCountChanged += OnFamilyAncientCoinCountChanged;
				}
			}
			if (flag)
			{
				ClearSimList();
				if (mCurrentHousehold != null && mCurrentHousehold.CurrentMembers != null)
				{
					int count = mCurrentHousehold.CurrentMembers.Count;
					for (int i = 0; i < count; i++)
					{
						Household.Member member = mCurrentHousehold.CurrentMembers[i];
						if (!Household.RoommateManager.IsNPCRoommate(member.mSimDescription))
						{
							SimInfo simInfo = CreateSimInfo(member.mSimDescription);
							if (simInfo != null)
							{
								mSimList.Add(simInfo);
							}
						}
					}
					mSimList.Sort();
				}
			}
			else
			{
				foreach (SimInfo mSim in mSimList)
				{
					if (mSim != null && e.Actor != null)
					{
						mSim.mIsCurrent = mSim.mGuid == e.Actor.ObjectId;
					}
				}
			}
			if (this.SimChanged != null)
			{
				this.SimChanged(e.Actor.ObjectId);
			}
			if (this.HouseholdChanged != null && flag)
			{
				this.HouseholdChanged(Sims3.UI.Hud.HouseholdEvent.NewHousehold, ObjectGuid.InvalidObjectGuid);
			}
			if (this.CurrentSimInventoryOwnerChanged != null)
			{
				this.CurrentSimInventoryOwnerChanged(CurrentSimInventory);
			}
			IPhoneFuture phoneFuture = e.Actor.Inventory.Find<IPhoneFuture>();
			IPhoneSmart phoneSmart = e.Actor.Inventory.Find<IPhoneSmart>();
			if (phoneFuture != null)
			{
				UpdateCellPhoneIcon(PhoneType.FuturePhone, (int)phoneSmart.GetPhoneSkin(), phoneSmart.IsBroken);
			}
			else if (phoneSmart != null)
			{
				UpdateCellPhoneIcon(PhoneType.SmartPhone, (int)phoneSmart.GetPhoneSkin(), phoneSmart.IsBroken);
			}
			else
			{
				UpdateCellPhoneIcon(PhoneType.CellPhone, 0, isBroken: false);
			}
		}
		else
		{
			job = null;
			ClearSimList();
			if (this.SimChanged != null)
			{
				this.SimChanged(ObjectGuid.InvalidObjectGuid);
			}
			if (this.HouseholdChanged != null)
			{
				this.HouseholdChanged(Sims3.UI.Hud.HouseholdEvent.NewHousehold, ObjectGuid.InvalidObjectGuid);
			}
			if (this.CurrentSimInventoryOwnerChanged != null)
			{
				this.CurrentSimInventoryOwnerChanged(null);
			}
			OnRewardTraitsChanged();
			OnLifetimePointsChanged();
			if (mCurrentHousehold != null)
			{
				mCurrentHousehold.HouseholdSimsChanged -= OnHouseholdSimChanged;
				mCurrentHousehold.FamilyFundsChanged -= OnFamilyFundsChanged;
				mCurrentHousehold.AncientCoinCountChanged -= OnFamilyAncientCoinCountChanged;
			}
			mCurrentHousehold = null;
		}
		return ListenerAction.Keep;
	}

	private ListenerAction OnSelectedHouseholdChanged(Event e)
	{
		mSimImageCache.Clear();
		return ListenerAction.Keep;
	}

	private ListenerAction OnSimRoomChanged(Event e)
	{
		Sim sim = e.Actor as Sim;
		if (sim == mSavedCurrentSim && this.SimRoomChanged != null)
		{
			this.SimRoomChanged();
		}
		return ListenerAction.Keep;
	}

	private ListenerAction OnSeasonTransitioned(Event e)
	{
		if (this.SeasonTransitioned != null)
		{
			this.SeasonTransitioned();
		}
		return ListenerAction.Keep;
	}

	private void OnHouseholdSimChanged(Sims3.Gameplay.CAS.HouseholdEvent householdEvent, IActor actor, Household oldHousehold)
	{
		if (this.HouseholdChanged != null)
		{
			if (householdEvent != Sims3.Gameplay.CAS.HouseholdEvent.kNone)
			{
				ClearSimList();
				if (mCurrentHousehold != null && mCurrentHousehold.CurrentMembers != null)
				{
					int count = mCurrentHousehold.CurrentMembers.Count;
					for (int i = 0; i < count; i++)
					{
						Household.Member member = mCurrentHousehold.CurrentMembers[i];
						if (!Household.RoommateManager.IsNPCRoommate(member.mSimDescription))
						{
							SimInfo simInfo = CreateSimInfo(member.mSimDescription);
							if (simInfo != null)
							{
								mSimList.Add(simInfo);
							}
						}
					}
					mSimList.Sort();
				}
			}
			switch (householdEvent)
			{
			case Sims3.Gameplay.CAS.HouseholdEvent.kSimAdded:
				this.HouseholdChanged(Sims3.UI.Hud.HouseholdEvent.SimAdded, actor.ObjectId);
				break;
			case Sims3.Gameplay.CAS.HouseholdEvent.kSimRemoved:
				this.HouseholdChanged(Sims3.UI.Hud.HouseholdEvent.SimRemoved, actor.ObjectId);
				break;
			}
		}
		UpdateHouseholdThumb();
	}

	private void OnVisitorsChanged()
	{
		if (this.VisitorsChanged == null)
		{
			return;
		}
		VisitorTracker instance = VisitorTracker.Instance;
		bool flag = false;
		if (instance != null && instance.Visitors != null)
		{
			int count = instance.Visitors.Count;
			if (count > 0)
			{
				bool flag2 = false;
				if (count != mVisitorList.Count)
				{
					flag2 = true;
				}
				else
				{
					foreach (KeyValuePair<Sim, IVisitor> visitor in instance.Visitors)
					{
						ObjectGuid objectId = visitor.Value.ObjectId;
						bool flag3 = false;
						foreach (SimInfo mVisitor in mVisitorList)
						{
							if (mVisitor.mGuid == objectId)
							{
								flag3 = true;
								break;
							}
						}
						if (!flag3)
						{
							flag2 = true;
							break;
						}
					}
				}
				if (flag2)
				{
					ClearVisitorList();
					foreach (KeyValuePair<Sim, IVisitor> visitor2 in instance.Visitors)
					{
						SimInfo simInfo = CreateSimInfo(visitor2.Value.ObjectId);
						if (simInfo != null)
						{
							mVisitorList.Add(simInfo);
						}
					}
				}
				flag = flag2;
			}
			else if (mVisitorList.Count > 0)
			{
				ClearVisitorList();
				flag = true;
			}
		}
		if (flag)
		{
			this.VisitorsChanged();
		}
	}

	private void OnFamilyFundsChanged(int oldValue, int newValue)
	{
		if (this.HouseholdFundsChanged != null)
		{
			this.HouseholdFundsChanged(oldValue, newValue);
		}
	}

	private void OnFamilyAncientCoinCountChanged(int oldValue, int newValue)
	{
		if (this.HouseholdAncientCoinCountChanged != null)
		{
			this.HouseholdAncientCoinCountChanged(oldValue, newValue);
		}
	}

	public void OnSimLotChanged(Sim sim, Lot oldLot, Lot newLot)
	{
		if (sim == mSavedCurrentSim && this.SimLotChanged != null)
		{
			this.SimLotChanged(newLot?.LotId ?? 0, sim.IsAtHome);
		}
	}

	public void OnSimHomeLotChanged(Sim sim, Lot oldLot, Lot newLot)
	{
		if (sim == mSavedCurrentSim)
		{
			if (this.SimLotChanged != null)
			{
				this.SimLotChanged(newLot?.LotId ?? 0, sim.IsAtHome);
			}
			HudController.EnableBuildMode = InWorldState.CanEnableBuildBuy();
			HudController.EnableBuyMode = InWorldState.CanEnableBuildBuy();
		}
	}

	public void OnSimFavoritesChanged(ObjectGuid simGuid)
	{
		if (this.SimFavoritesChanged != null)
		{
			this.SimFavoritesChanged(simGuid);
		}
	}

	private void OnCameraFollowEnabled(object sender, EventArgs args)
	{
		if (args is CameraController.CameraFollowEnabledEventArgs e)
		{
			Sim sim = GameObject.GetObject<Sim>(e.ObjectId);
			if (sim != null && this.SkewerNotificationChanged != null)
			{
				this.SkewerNotificationChanged(SkewerNotificationType.FollowNotification, e.ObjectId, e.Enabled);
			}
		}
	}

	public static MoodID TranslateMood(IActor actor)
	{
		if (actor is Sim sim && sim.SimDescription.IsGhost)
		{
			return SimDescription.GetMoodIDFromDeathType(sim.SimDescription.DeathStyle);
		}
		switch (actor.MoodManager.MoodFlavor)
		{
		default:
			return MoodID.Normal;
		case MoodFlavor.Happy:
		case MoodFlavor.VeryHappy:
		case MoodFlavor.Elated:
		case MoodFlavor.Fulfilled:
			return MoodID.Happy;
		case MoodFlavor.Sad:
		case MoodFlavor.Depressed:
			return MoodID.Sad;
		case MoodFlavor.Angry:
		case MoodFlavor.Furious:
			return MoodID.Angry;
		case MoodFlavor.Tense:
		case MoodFlavor.Stressed:
			return MoodID.Tense;
		case MoodFlavor.Uncomfortable:
		case MoodFlavor.Miserable:
			return MoodID.Miserable;
		}
	}

	private void OnActiveLotChanged(object sender, LotManager.ActiveLotChangedArgs e)
	{
		if (this.LotChanged != null)
		{
			this.LotChanged((e.NewActiveLot != null) ? e.NewActiveLot.LotId : 0);
		}
	}

	public void OnLotLevelInfoChange(object sender, EventArgs e)
	{
		if (e is World.LotLevelInfoChangeEventArgs e2)
		{
			Lot lot = LotManager.GetLot(e2.LotId);
			if (lot != null && lot.IsActive)
			{
				this.LotChanged(lot.LotId);
			}
		}
	}

	private void RemoveRoof()
	{
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot != null && activeLot.CurrentLotDisplayLevel > 0)
		{
			int num = activeLot.RoofLevel - activeLot.CurrentLotDisplayLevel - 1;
			if (num < 0)
			{
				activeLot.ChangeDisplayLevel(num);
			}
		}
	}

	public void CaptureLifeEvent()
	{
		PlumbBob.SelectedActor?.LifeEventManager?.AddCustomLifeEvent();
	}

	public List<ITraitEntryInfo> GetAdoptPetTraits(IMiniSimDescription petDesc)
	{
		List<ITraitEntryInfo> list = new List<ITraitEntryInfo>();
		SimDescription simDescription = SimDescription.Find(petDesc.SimDescriptionId);
		if (simDescription == null)
		{
			return null;
		}
		TraitManager traitManager = simDescription.TraitManager;
		foreach (Trait item in traitManager.List)
		{
			if (item.IsVisible)
			{
				list.Add(item);
			}
		}
		return list;
	}

	public string GetPetBreedName(IMiniSimDescription petDesc)
	{
		SimDescription simDescription = SimDescription.Find(petDesc.SimDescriptionId);
		string breedName = simDescription.PetManager.BreedName;
		if (breedName == string.Empty)
		{
			if (petDesc.IsADogSpecies)
			{
				return StringTable.GetLocalizedString("Ui/Caption/HUD/PetAdoptionInfoTooltip:DogNoBreed");
			}
			if (petDesc.IsCat || petDesc.IsHorse)
			{
				return StringTable.GetLocalizedString("Ui/Caption/HUD/PetAdoptionInfoTooltip:CatHorseNoBreed");
			}
		}
		return StringTable.GetLocalizedString(breedName);
	}

	public int GetBuyHorseCost(IMiniSimDescription petDesc)
	{
		SimDescription simDescription = SimDescription.Find(petDesc.SimDescriptionId);
		if (simDescription == null)
		{
			return 0;
		}
		return HorseManager.GetHorseCost(simDescription, isBuy: true);
	}

	public int GetBreedCost(IMiniSimDescription petDesc)
	{
		SimDescription simDescription = SimDescription.Find(petDesc.SimDescriptionId);
		if (simDescription == null)
		{
			return 0;
		}
		return HorseManager.GetBreedCost(simDescription);
	}

	public void CheckPassportForRecall(SimInfo info)
	{
		if (GameUtils.GetGameTimeSpeedLevel() != 0 || Sims3.Gameplay.Passport.Passport.AllowRecallDuringPause(info.mName))
		{
			Simulator.AddObject(new OneShotFunctionWithParams(Sims3.Gameplay.Passport.Passport.AttemptToRecallSim, info.mName));
		}
	}

	public void CheckPassportForRecallFromBook(SimInfo info, PASSPORTSLOT slot, bool wasPaused)
	{
		if (!wasPaused || SocialFeatures.Passport.GetPassportStatus(slot) == CROSSROADSRETURNVALUE.CROSSROADSRETURNVALUE_PSSPRT_HOSTMYSIMINVITECREATED)
		{
			Simulator.AddObject(new OneShotFunctionWithParams(param: new Pair<string, PASSPORTSLOT>(info.mName, slot), f: VerifyCancel));
		}
	}

	public void VerifyCancel(object param)
	{
		string promptText = Localization.LocalizeString("Ui/Caption/SocialFeatures:CancelRequest");
		string buttonTrue = Localization.LocalizeString("Ui/Caption/SocialFeatures:Yes");
		string buttonFalse = Localization.LocalizeString("Ui/Caption/SocialFeatures:No");
		if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
		{
			Simulator.AddObject(new OneShotFunctionWithParams(Sims3.Gameplay.Passport.Passport.AttemptToRecallSimFromPassport, param));
		}
	}

	public bool HasSimsAvailableForPassport()
	{
		return Sims3.Gameplay.Passport.Passport.AreSimsAvailable();
	}

	public void SendTNSComment(long nucleusId, long postId, string commentText)
	{
		SocialFeatures.Wall.SendComment(nucleusId, postId, commentText);
	}

	public void SendTNSPost(long nucleusId, string postText)
	{
		SocialFeatures.Wall.SendPost(nucleusId, postText);
	}

	public void SendTNSPassportMsg(long msgId, string postText)
	{
		SocialFeatures.Passport.ReplyToPassportMessage((int)msgId, postText);
	}

	public string GetPassportPerformTrickText(int trick)
	{
		return Responder.Instance.LocalizationModel.LocalizeString("UI/Wall/TNS:PassportActionMsg", Responder.Instance.LocalizationModel.LocalizeString("Gameplay/Objects/Performance/ShowStage:Request" + (PerformanceTricks)trick).ToString());
	}

	public string GetPassportGivenGiftText(int gift)
	{
		if (gift == -1)
		{
			return "";
		}
		uint num = (uint)gift & Sims3.Gameplay.Passport.Passport.INDEX_MASK;
		num >>= 16;
		return Responder.Instance.LocalizationModel.LocalizeString("UI/Wall/TNS:PassportGiftMsg", Sims3.Gameplay.Passport.Passport.GetObjectNameFromIndex((int)num));
	}

	public void ShowIGMTutorial()
	{
		Tutorialette.TriggerLesson(Lessons.InGameMessages, null);
	}

	public string GetPassportRespondToShowText(int action)
	{
		if (action < 0 || action >= 18)
		{
			return string.Empty;
		}
		return Responder.Instance.LocalizationModel.LocalizeString("UI/Wall/TNS/PassportRespondToShow:" + (RespondToShowActions)action);
	}

	public ICompetitionInteractionInstance GetCurrentSimCompetitionInteraction()
	{
		ICompetitionInteractionInstance result = null;
		if (mSavedCurrentSim != null)
		{
			switch (mSavedCurrentSim.SimDescription.Species)
			{
			case CASAgeGenderFlags.None:
			case CASAgeGenderFlags.Human:
				result = mSavedCurrentSim.CurrentInteraction as ICompetitionInteractionInstance;
				break;
			case CASAgeGenderFlags.Horse:
			{
				InteractionInstance currentInteraction = mSavedCurrentSim.CurrentInteraction;
				if (currentInteraction != null)
				{
					result = currentInteraction.LinkedInteractionInstance as ICompetitionInteractionInstance;
				}
				break;
			}
			}
		}
		return result;
	}

	public IBotCompetitionInteractionInstance GetCurrentBotCompetitionInteraction()
	{
		IBotCompetitionInteractionInstance result = null;
		if (mSavedCurrentSim != null)
		{
			switch (mSavedCurrentSim.SimDescription.Species)
			{
			case CASAgeGenderFlags.None:
			case CASAgeGenderFlags.Human:
				result = mSavedCurrentSim.CurrentInteraction as IBotCompetitionInteractionInstance;
				break;
			case CASAgeGenderFlags.Horse:
			{
				InteractionInstance currentInteraction = mSavedCurrentSim.CurrentInteraction;
				if (currentInteraction != null)
				{
					result = currentInteraction.LinkedInteractionInstance as IBotCompetitionInteractionInstance;
				}
				break;
			}
			}
		}
		return result;
	}

	public void ShowCompetitionPanel()
	{
		if (this.ShowCompetitionPanelEvent != null)
		{
			this.ShowCompetitionPanelEvent();
		}
	}

	public void ShowBotCompetitionPanel()
	{
		if (this.ShowBotCompetitionPanelEvent != null)
		{
			this.ShowBotCompetitionPanelEvent();
		}
	}

	public void HideCompetitionPanel()
	{
		if (this.HideCompetitionPanelEvent != null)
		{
			this.HideCompetitionPanelEvent();
		}
	}

	public void HideBotCompetitionPanel()
	{
		if (this.HideBotCompetitionPanelEvent != null)
		{
			this.HideBotCompetitionPanelEvent();
		}
	}

	public void UpdateCompetitionStanding(ICompetitionInteractionInstance competitionInstance)
	{
		if (this.CompetitionStandingEvent != null)
		{
			this.CompetitionStandingEvent(competitionInstance);
		}
	}

	public void UpdateBotCompetitionStanding(IBotCompetitionInteractionInstance competitionInstance)
	{
		if (this.BotCompetitionStandingEvent != null)
		{
			this.BotCompetitionStandingEvent(competitionInstance);
		}
	}

	public void TriggerProgressBarGlow(ICompetitionInteractionInstance competitionInstance)
	{
		if (this.TriggerCompetitionProgressBarGlowEvent != null)
		{
			this.TriggerCompetitionProgressBarGlowEvent(competitionInstance);
		}
	}

	public void TriggerBotProgressBarGlow(IBotCompetitionInteractionInstance competitionInstance)
	{
		if (this.TriggerBotCompetitionProgressBarGlowEvent != null)
		{
			this.TriggerBotCompetitionProgressBarGlowEvent(competitionInstance);
		}
	}

	public string[,] GetPacesText(string location)
	{
		ILocalizationModel localizationModel = Responder.Instance.LocalizationModel;
		return new string[3, 2]
		{
			{
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":SteadyPaceTone"),
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":SteadyPaceToneDescription")
			},
			{
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":TakeRisksTone"),
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":TakeRisksToneDescription")
			},
			{
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":GoForBrokeTone"),
				localizationModel.LocalizeString(false, "Gameplay/Objects/RabbitHoles/" + location + ":GoForBrokeToneDescription")
			}
		};
	}

	public void ValidateThumbnail(ThumbnailKey thumbKey)
	{
		uint typeId = thumbKey.mDescKey.TypeId;
		if (typeId == 39769844 || typeId == 83169331)
		{
			SimOutfit simOutfit = new SimOutfit(thumbKey.mDescKey);
			if (simOutfit.IsValid)
			{
				_ = CASLogic.Instance.Active;
			}
		}
		ObjectGuid mTemplateObjectId = thumbKey.mTemplateObjectId;
		if (mTemplateObjectId != ObjectGuid.InvalidObjectGuid)
		{
			GameObject gameObject = GameObject.GetObject(mTemplateObjectId);
			if (gameObject != null)
			{
				Sim sim = gameObject as Sim;
			}
		}
	}

	public bool TryParseProductVersion(string name, out ProductVersion value, ProductVersion defaultValue)
	{
		return ParserFunctions.TryParseEnum(name, out value, defaultValue);
	}

	public bool GetIsShareableFromObjectGuid(ObjectGuid guid)
	{
		GameObject gameObject = guid.ObjectFromId<GameObject>();
		if (gameObject == null)
		{
			return false;
		}
		if (UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, gameObject.GetResourceKey()).IsGiftable)
		{
			return true;
		}
		return false;
	}

	public void LoadingScreenDisposed()
	{
		EventTracker.SendEvent(new Event(EventTypeId.kLoadingScreenDisposed));
	}

	public void OnTemperatureWaveChanged(SimDisplay.WaveTypes waveType)
	{
		if (this.TemperatureWaveChanged != null)
		{
			this.TemperatureWaveChanged(waveType);
		}
	}

	public SimDisplay.WaveTypes GetTemperatureWaveType()
	{
		if (SeasonsManager.Enabled)
		{
			return SeasonsManager.GetTemperatureWaveType();
		}
		return SimDisplay.WaveTypes.None;
	}

	public string GetTemperatureString()
	{
		if (SeasonsManager.Enabled)
		{
			return SeasonsManager.LocalizedTemperature;
		}
		return string.Empty;
	}

	public string GetSeasonDaysLeftString()
	{
		if (SeasonsManager.Enabled)
		{
			int num = (int)SimClock.ElapsedTime(TimeUnit.Days, SimClock.CurrentTime(), SeasonsManager.ExpectedEndTime) + 1;
			Season currentSeason = SeasonsManager.CurrentSeason;
			if (SeasonsManager.GetNextEnabledSeason(currentSeason) == currentSeason)
			{
				return Localization.LocalizeString("Ui/Tooltip/HUD/SimDisplay:SameSeasonDaysLeft", num);
			}
			return Localization.LocalizeString("Ui/Tooltip/HUD/SimDisplay:SeasonDaysLeft", num, GetSeasonName(SeasonsManager.NextSeason, isLower: false), GetSeasonName(SeasonsManager.NextSeason, isLower: true));
		}
		return string.Empty;
	}

	public string GetSeasonName(Season season, bool isLower)
	{
		return Localization.LocalizeString("Ui/Caption/Options:" + season.ToString() + (isLower ? "Lower" : ""));
	}

	public Season GetCurrentSeason()
	{
		if (SeasonsManager.Enabled)
		{
			return SeasonsManager.CurrentSeason;
		}
		return Season.Summer;
	}

	public bool PurchaseFestivalTicketReward(IUIFestivalTicketReward reward, ref ObjectGuid guid)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null)
		{
			GameObject gameObject = FestivalTicketRewards.CreateReward(reward.MedatorName);
			if (gameObject != null)
			{
				if (!selectedActor.Inventory.TryToAdd(gameObject) && !selectedActor.Household.SharedFamilyInventory.Inventory.TryToAdd(gameObject))
				{
					gameObject.Destroy();
					gameObject = null;
					return false;
				}
				guid = gameObject.ObjectId;
				EventTracker.SendEvent(EventTypeId.kRedeemFestivalTickets, selectedActor);
				if (gameObject is IHotdogEatingContestStand)
				{
					EventTracker.SendEvent(EventTypeId.kBuyHotdogEatingBooth, selectedActor);
				}
				else if (gameObject is IPieEatingContestStand)
				{
					EventTracker.SendEvent(EventTypeId.kBuyPieEatingBooth, selectedActor);
				}
				else if (gameObject is IAppleBobbingContestStand)
				{
					EventTracker.SendEvent(EventTypeId.kBuyAppleBobbingTank, selectedActor);
				}
				return true;
			}
		}
		return false;
	}

	public float GradeAPercent()
	{
		return AcademicsUtility.kGradeAPercent;
	}

	public float GradeBPercent()
	{
		return AcademicsUtility.kGradeBPercent;
	}

	public float GradeCPercent()
	{
		return AcademicsUtility.kGradeCPercent;
	}

	public float GradeDPercent()
	{
		return AcademicsUtility.kGradeDPercent;
	}

	public bool ShouldShowTimeAlmanacButton()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP11))
		{
			CauseEffectService instance = CauseEffectService.GetInstance();
			if (instance != null && instance.ShouldShowTimeAlmanacButton())
			{
				if (PlumbBob.SelectedActor != null)
				{
					if (PlumbBob.SelectedActor.SimDescription.IsHuman)
					{
						return PlumbBob.SelectedActor.SimDescription.ChildOrAbove;
					}
					return false;
				}
				return false;
			}
		}
		return false;
	}

	public void RequestUiTimeAlmanacUpdate()
	{
		if (this.UpdateTimeAlmanac != null)
		{
			this.UpdateTimeAlmanac();
		}
	}

	public void ShowTimeAlmanacDialog()
	{
		ICauseEffectUiData causeEffectData = null;
		List<ITimeStatueUiData> timeStatueData = null;
		List<IDescendantHouseholdUiData> descendantHouseholdInfo = null;
		CauseEffectService instance = CauseEffectService.GetInstance();
		if (instance != null)
		{
			causeEffectData = instance.GetTimeAlmanacCauseEffectData();
			timeStatueData = instance.GetTimeAlmanacTimeStatueData();
		}
		FutureDescendantService instance2 = FutureDescendantService.GetInstance();
		if (instance2 != null)
		{
			descendantHouseholdInfo = instance2.GetTimeAlmanacDescendantHouseholdData();
		}
		TimeAlmanacDialog.TimeAlmanacResult timeAlmanacResult = TimeAlmanacDialog.Show(mSavedCurrentSim.ObjectId, causeEffectData, descendantHouseholdInfo, timeStatueData);
		bool flag = mSavedCurrentSim.OpportunityManager.HasOpportunity(OpportunityCategory.Special);
		bool flag2 = timeAlmanacResult != TimeAlmanacDialog.TimeAlmanacResult.DoNothing;
		if (flag2 && flag)
		{
			string promptText = Localization.LocalizeString(mSavedCurrentSim.IsFemale, "Ui/Caption/TimeAlmanac:ChangeEventPrompt", mSavedCurrentSim, mSavedCurrentSim.OpportunityManager.GetActiveOpportunity(OpportunityCategory.Special).Name);
			string buttonTrue = Localization.LocalizeString("Ui/Caption/Global:Yes");
			string buttonFalse = Localization.LocalizeString("Ui/Caption/Global:No");
			flag2 = TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse);
			if (flag2)
			{
				mSavedCurrentSim.OpportunityManager.CancelOpportunityByCategory(OpportunityCategory.Special);
			}
		}
		if (!flag2)
		{
			return;
		}
		switch (timeAlmanacResult)
		{
		case TimeAlmanacDialog.TimeAlmanacResult.TrashOpportunity:
			mSavedCurrentSim.OpportunityManager.ClearLastOpportunity(OpportunityCategory.Special);
			mSavedCurrentSim.OpportunityManager.AddOpportunityNow(OpportunityNames.EP11_Trigger_DystopiaFuture, allowReject: true, allowSuppression: false);
			break;
		case TimeAlmanacDialog.TimeAlmanacResult.MeteorOpportunity:
			if (CauseEffectWorldState.kUtopiaState == instance.GetCurrentCauseEffectWorldState())
			{
				mSavedCurrentSim.OpportunityManager.ClearLastOpportunity(OpportunityCategory.Special);
				mSavedCurrentSim.OpportunityManager.AddOpportunityNow(OpportunityNames.EP11_Undo_UtopiaFuture, allowReject: true, allowSuppression: false);
			}
			else if (CauseEffectWorldState.kDystopiaState == instance.GetCurrentCauseEffectWorldState())
			{
				mSavedCurrentSim.OpportunityManager.ClearLastOpportunity(OpportunityCategory.Special);
				mSavedCurrentSim.OpportunityManager.AddOpportunityNow(OpportunityNames.EP11_Undo_DystopiaFuture, allowReject: true, allowSuppression: false);
			}
			break;
		case TimeAlmanacDialog.TimeAlmanacResult.RainbowOpportunity:
			mSavedCurrentSim.OpportunityManager.ClearLastOpportunity(OpportunityCategory.Special);
			mSavedCurrentSim.OpportunityManager.AddOpportunityNow(OpportunityNames.EP11_Trigger_UtopiaFuture, allowReject: true, allowSuppression: false);
			break;
		case TimeAlmanacDialog.TimeAlmanacResult.DoNothing:
			break;
		}
	}

	public void PauseMusic()
	{
		mPausedMusicType = AudioManager.MusicMode;
		AudioManager.MusicMode = MusicMode.None;
	}

	public void RestartMusic()
	{
		AudioManager.MusicMode = mPausedMusicType;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
