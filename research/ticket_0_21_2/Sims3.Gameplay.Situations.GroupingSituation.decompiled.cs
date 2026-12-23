using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Controller;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Situations;

public class GroupingSituation : RootSituation
{
	[Persistable]
	private class GroupingInfo
	{
		public VisualEffect Effect;

		public DateAndTime StartTime;

		public GroupingInfo()
		{
		}

		public GroupingInfo(VisualEffect effect, DateAndTime startTime)
		{
			Effect = effect;
			StartTime = startTime;
		}
	}

	public enum SoftRejectReasons
	{
		None,
		OccupationStartSoon,
		EnergyTooLow,
		PrevBadTimeOut,
		TooManySims
	}

	public enum LeavingReasons
	{
		CleanUp,
		Disband,
		SimDestoyed,
		UserDirected,
		Mood,
		Work,
		Energy,
		MemberConflict,
		TooRomantic,
		TooManyPeople,
		AskToLeave,
		AskToStayOver,
		PdaWithOther
	}

	public enum HappinessLevel
	{
		Unhappy = -1,
		Neutral,
		Happy,
		UnSet
	}

	public class QuitGroup : ImmediateInteraction<Sim, Sim>
	{
		private sealed class Definition : SoloSimInteractionDefinition<QuitGroup>
		{
			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				bool isPack = false;
				if (actor.IsInGroupOrPackSituation(out isPack) && isPack)
				{
					return LocalizeString(actor.IsFemale, "QuitPack");
				}
				return base.GetInteractionName(actor, target, iop);
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				GroupingSituation situationOfType = target.GetSituationOfType<GroupingSituation>();
				if (situationOfType != null)
				{
					return situationOfType.Count > 2;
				}
				return false;
			}
		}

		public static readonly ISoloInteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.GetSituationOfType<GroupingSituation>()?.LeaveGroup(Target);
			return true;
		}
	}

	public class DisbandGroup : ImmediateInteraction<Sim, Sim>
	{
		private sealed class Definition : SoloSimInteractionDefinition<DisbandGroup>
		{
			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				bool isDate = false;
				bool isPack = false;
				actor.IsInGroupOrDateSituation(out isDate);
				if (actor.IsInGroupOrPackSituation(out isPack))
				{
					if (isDate)
					{
						return LocalizeString(actor.IsFemale, "EndDate");
					}
					if (isPack)
					{
						return LocalizeString(actor.IsFemale, "EndPack");
					}
				}
				return base.GetInteractionName(actor, target, iop);
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				GroupingSituation situationOfType = target.GetSituationOfType<GroupingSituation>();
				if (situationOfType != null)
				{
					return true;
				}
				return false;
			}
		}

		public static readonly ISoloInteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			GroupingSituation situationOfType = Target.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null)
			{
				if (situationOfType.RomanticGrouping)
				{
					situationOfType.DisbandDateSituation();
				}
				else
				{
					situationOfType.DisbandGroupingSituation();
				}
				return true;
			}
			return false;
		}
	}

	private sealed class FollowLeader : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, FollowLeader>
		{
			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "FollowLeader");
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.IsRouting)
			{
				SimRoutingComponent simRoutingComponent = Target.SimRoutingComponent;
				if (simRoutingComponent != null && simRoutingComponent.GetDestination(out var dest) && dest != Vector3.Invalid)
				{
					try
					{
						simRoutingComponent.OnRouteActionsFinished += OnRouteActionsFinished;
						Actor.RouteToPointRadialRange(dest, 1f, kRadiusToFollowLeader);
					}
					finally
					{
						simRoutingComponent.OnRouteActionsFinished -= OnRouteActionsFinished;
					}
				}
			}
			if (Actor.LotCurrent != Target.LotCurrent)
			{
				if (Actor.HasExitReason(ExitReason.CancelExternal))
				{
					Actor.ClearExitReasons();
				}
				Actor.RouteToPointRadialRange(Target.Position, 1f, kRadiusToFollowLeader);
			}
			return true;
		}

		private void OnRouteActionsFinished(GameObject routingObject, bool routeSuccess)
		{
			if (!routeSuccess)
			{
				Actor.AddExitReason(ExitReason.CancelExternal);
			}
		}
	}

	public class JoinGroup : ImmediateInteraction<Sim, Sim>
	{
		private sealed class Definition : InteractionDefinition<Sim, Sim, JoinGroup>
		{
			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Career..." };
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.LotCurrent == target.LotCurrent)
				{
					GroupingSituation situationOfType = a.GetSituationOfType<GroupingSituation>();
					if (situationOfType != null)
					{
						if (situationOfType.IsSimInGroup(target))
						{
							return false;
						}
						if (situationOfType.RomanticGrouping && situationOfType.Count >= 2)
						{
							return false;
						}
						return true;
					}
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Actor.LotCurrent == Target.LotCurrent)
			{
				Actor.GetSituationOfType<GroupingSituation>()?.AddParticpant(Target);
			}
			return true;
		}
	}

	private const string sLocalizationKey = "Gameplay/Situations/GroupingSituation";

	public const string kGoWithGroupSuffix = "_Group";

	public const string kGoWithPackSuffix = "_Pack";

	public const string kGoWithDateSuffix = "_Date";

	private const float kMinutesBetweenChecks = 15f;

	private const string kParticpantEffect = "ep3Grouping";

	private const string kDateParticipantEffect = "ep4Dating";

	[Tunable]
	[TunableComment("Range:  2-8  Description:  The max number of sims allowed in group")]
	public static int kMaxNumberSims = 8;

	[Tunable]
	[TunableComment("Range:  50-100  Description:  Max value set for motive (hunger,bladder)")]
	private static float kMaxMotiveValue = 0f;

	[Tunable]
	[TunableComment("Range:  -100 to -1 Description:  This is min mood threshhold for exiting group")]
	private static float kMinMoodLevelForUnHappyExit = -30f;

	[Tunable]
	[TunableComment("Range:  0 - 100  Description:  This is the min threshhold for a happy exit")]
	private static float kkMinMoodLevelForHappyExit = 50f;

	[Tunable]
	[TunableComment("Range:    Description:  LTR value active sims will lose when npc leaves unhappy")]
	private static float kLTRLoss = -5f;

	[Tunable]
	[TunableComment("Range:    Description:  LTR value active sims will gain when npc leaves happy")]
	private static float kLTRGain = 10f;

	[Tunable]
	[TunableComment("Range:  -100 to 100  Description:  Max value for a core motive that will result in unhappy exit")]
	private static float kMaxMotiveForUnhappyExit = -50f;

	[TunableComment("Description:  STC to be considered to show too romantic dialog")]
	[Tunable]
	private static ShortTermContextTypes[] kSTCConsideredTooRomantic = new ShortTermContextTypes[2]
	{
		ShortTermContextTypes.Hot,
		ShortTermContextTypes.Seductive
	};

	[TunableComment("Short Term Commodity that sims have with relationship with each other will force sim to leave group..Look at CommodityTable tab in Socializing.xls for valid types")]
	[Tunable]
	public static CommodityTypes[] kShortTermCommoditiesToExit = new CommodityTypes[4]
	{
		CommodityTypes.Creepy,
		CommodityTypes.Insulting,
		CommodityTypes.Awkward,
		CommodityTypes.Steamed
	};

	[Tunable]
	[TunableComment("Range:  0 - 10  Description:  Multiplier added to Autonomy scoring")]
	public static float kScoringMulitplierForGroup = 2f;

	[TunableComment("Range:  float  Description:  Number Hours until work beofe sim leaves group")]
	[Tunable]
	public static float kNumHoursBeforeWorkToLeaveGroup = 4f;

	[TunableComment("Range:  float  Description:  Min Energy level before sim leaves group")]
	[Tunable]
	public static float kMinEnergyBeforeLeavingGroup = -40f;

	[TunableComment("Range:  float  Description:  Radius sim will follow leader")]
	[Tunable]
	private static float kRadiusToFollowLeader = 2f;

	[Tunable]
	[TunableComment("Range:  float (minutes)  Description:  if sim leaves the group before this time, sim will leave unhappy")]
	private static float kMinMustRemainInGroup = 45f;

	[Tunable]
	[TunableComment("Range:  Greater than 0  Description:  Minutes before showing tns when joining")]
	private static float kMinTillShowingTnsAgain = 30f;

	[Tunable]
	[TunableComment("Range:  In Minutes  Description:  How much time must pass before sim a can group with another sim Bif sim B had left unhappy")]
	public static float kMinTillUnhappySimCanGroupAgain = 60f;

	[TunableComment("Range:  int  Description:  Number of sims before loner sim quits group")]
	[Tunable]
	public static int kNumSimBeforeLonerQuits = 4;

	[Tunable]
	[TunableComment("Range:  int  (hours) Description:  Hours required since the date started to have a succesful date")]
	public static float kMinimumTimeForSuccessfulDate = 3f;

	[Tunable]
	[TunableComment("Range:  int (hours)  Description:  Hours required for cooldown to ask for date after a bad date")]
	public static float kBadDateCooldownTime = 6f;

	[TunableComment("Multiplier: 1 - x : Multiplier for advertising romantic socials to be added when on a date")]
	[Tunable]
	public static float kDateRomanticSocialMultiplier = 1.6f;

	[Tunable]
	[TunableComment("This is the range around the PDA-ing sims that is used for finding the other sim as the audience for a PDA with someone while being on a date. Positive float. Initial GPE default: 10f.")]
	internal static float kPdaVisibilityRadius = 10f;

	[TunableComment("Range: 0 - 100  Description: Chance that a Sim with the Irresistible trait will be have data proposal accepted.")]
	[Tunable]
	public static float kIrresistibleTraitDateAcceptanceChance = 95f;

	[Tunable]
	[TunableComment("Range:  -100 to -1 Description:  This is min mood threshhold for exiting group")]
	private static float kMinDateMoodLevelForUnHappyExit = -30f;

	[TunableComment("Range:  0 - 100  Description:  This is the min threshhold for a happy exit")]
	[Tunable]
	private static float kMinDateMoodLevelForHappyExit = 50f;

	[TunableComment("Range:  -100 to 100  Description:  Max value for a core motive that will result in unhappy exit")]
	[Tunable]
	private static float kMaxDateMotiveForUnhappyExit = -50f;

	[TunableComment("Range:  50-100  Description:  Max value set for motive (hunger,bladder)")]
	[Tunable]
	private static float kMaxDateMotiveValue = 0f;

	[Tunable]
	[TunableComment("Range:    Description:  LTR value active sims will lose when npc leaves unhappy")]
	private static float kDateLTRLoss = -5f;

	[TunableComment("Range:    Description:  LTR value active sims will gain when npc leaves happy")]
	[Tunable]
	private static float kDateLTRGain = 10f;

	private Sim mLeader;

	private ulong mExcellentGroupieId;

	private PairedListDictionary<Sim, GroupingInfo> mParticipants;

	private PairedListDictionary<ulong, HappinessLevel> mNPCLeavingResult;

	private AlarmHandle mValidationAlarmHandle = AlarmHandle.kInvalidHandle;

	private DateAndTime mTimeSinceShowingLastTns = new DateAndTime(0L);

	[Persistable(false)]
	private EventListener mSimMovedToLotEventListener;

	private bool mbSkipValidation;

	private bool mbConfirmLeaveGroupDisplayed;

	public bool RomanticGrouping;

	private DateAndTime mTimeSinceRomanticGroup = new DateAndTime(0L);

	private SimDescription[] mSimsInDate;

	private bool mCantBeRomanticTNSShown;

	public IEnumerable<Sim> Participants
	{
		get
		{
			if (mParticipants == null)
			{
				return null;
			}
			return mParticipants.Keys;
		}
	}

	public int Count
	{
		get
		{
			if (mParticipants != null)
			{
				return mParticipants.Count;
			}
			return 0;
		}
	}

	public Sim Leader => mLeader;

	public static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Situations/GroupingSituation:" + name, parameters);
	}

	public static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, "Gameplay/Situations/GroupingSituation:" + name, parameters);
	}

	public static GroupingSituation StartGroupingSituation(Sim initiator, Sim receiver, bool askedForADate)
	{
		if (!CanStartGroupingSituation(initiator, receiver))
		{
			return null;
		}
		GroupingSituation situationOfType = initiator.GetSituationOfType<GroupingSituation>();
		if (situationOfType == null)
		{
			if (receiver.IsSelectable)
			{
				situationOfType = receiver.GetSituationOfType<GroupingSituation>();
				if (situationOfType != null)
				{
					if (!situationOfType.ConfirmRemovingRomanticGrouping(receiver))
					{
						return null;
					}
					situationOfType.AddParticpant(initiator);
					return situationOfType;
				}
			}
			if (situationOfType == null)
			{
				foreach (Sim sim in initiator.Household.Sims)
				{
					if (sim != initiator && sim != receiver)
					{
						GroupingSituation situationOfType2 = sim.GetSituationOfType<GroupingSituation>();
						if (situationOfType2 != null && situationOfType2.Leader == sim)
						{
							initiator.ShowTNSIfSelectable(TNSNames.GroupingAlreadyStarted, null, sim, sim);
							return null;
						}
					}
				}
				RemoveSimFromGroupSituation(receiver);
				return new GroupingSituation(initiator, receiver, askedForADate);
			}
		}
		else if (!situationOfType.IsSimInGroup(receiver) && !situationOfType.ConfirmRemovingRomanticGrouping(receiver))
		{
			return null;
		}
		if (!situationOfType.IsSimInGroup(receiver))
		{
			RemoveSimFromGroupSituation(receiver);
			situationOfType.AddParticpant(receiver);
		}
		return situationOfType;
	}

	public static bool DoesGroupingSituationExistForFamily(Sim actor)
	{
		List<Sim> sims = actor.Household.Sims;
		foreach (Sim item in sims)
		{
			if (item != actor)
			{
				GroupingSituation situationOfType = item.GetSituationOfType<GroupingSituation>();
				if (situationOfType != null && situationOfType.Leader == item)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static void StartGroupingSitatuationWithFollowers(Sim actor, List<Sim> followers)
	{
		if (!actor.IsSelectable)
		{
			return;
		}
		Lot lotCurrent = actor.LotCurrent;
		foreach (Sim follower in followers)
		{
			if (follower.LotCurrent == lotCurrent)
			{
				StartGroupingSituation(actor, follower, askedForADate: false);
			}
		}
	}

	public static bool ShouldSoftReject(Sim actor, Sim target)
	{
		if (GetSoftRejectReasons(actor, target) == SoftRejectReasons.None)
		{
			return false;
		}
		return true;
	}

	public static void SoftReject(Sim actor, Sim target)
	{
		if (target.HasTrait(TraitNames.Loner))
		{
			actor.ShowTNSIfSelectable(TNSNames.GroupingLonerSoftRejectTns, target, null);
			return;
		}
		switch (GetSoftRejectReasons(actor, target))
		{
		case SoftRejectReasons.OccupationStartSoon:
			actor.ShowTNSIfSelectable(TNSNames.GroupingSoftRejectWork, target, null);
			break;
		case SoftRejectReasons.EnergyTooLow:
			actor.ShowTNSIfSelectable(TNSNames.GroupingSoftRejectEnergy, target, null);
			break;
		case SoftRejectReasons.PrevBadTimeOut:
			actor.ShowTNSIfSelectable(TNSNames.GroupingBadTimeOutBefore, target, null);
			break;
		default:
			actor.ShowTNSIfSelectable(TNSNames.GroupingSoftRejectDefault, target, null);
			break;
		}
	}

	private static SoftRejectReasons GetSoftRejectReasons(Sim actor, Sim target)
	{
		if (target.IsSelectable)
		{
			return SoftRejectReasons.None;
		}
		Occupation occupation = target.Occupation;
		if (occupation != null && occupation.HoursUntilWork <= kNumHoursBeforeWorkToLeaveGroup)
		{
			return SoftRejectReasons.OccupationStartSoon;
		}
		if (target.Motives != null && target.Motives.GetValue(CommodityKind.Energy) <= kMinEnergyBeforeLeavingGroup)
		{
			return SoftRejectReasons.EnergyTooLow;
		}
		GroupingSituation situationOfType = actor.GetSituationOfType<GroupingSituation>();
		if (situationOfType != null && situationOfType.MaxGroupSizedReached())
		{
			return SoftRejectReasons.TooManySims;
		}
		if (actor.Household == target.Household)
		{
			situationOfType = target.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null && situationOfType.MaxGroupSizedReached())
			{
				return SoftRejectReasons.TooManySims;
			}
		}
		return SoftRejectReasons.None;
	}

	public static bool ShouldHardReject(Sim actor, Sim target)
	{
		Relationship relationship = Relationship.Get(actor, target, createIfNone: false);
		if (relationship != null && (relationship.STC.InNegativeContext || relationship.AreEnemies()))
		{
			return true;
		}
		return false;
	}

	public static void HardReject(Sim actor, Sim target)
	{
		Relationship relationship = Relationship.Get(actor, target, createIfNone: false);
		if (relationship == null)
		{
			actor.ShowTNSIfSelectable(TNSNames.GroupingHardRejectNegativeSTC, target, null);
		}
		else if (relationship.AreEnemies())
		{
			actor.ShowTNSIfSelectable(TNSNames.GroupingHardRejectEnemy, target, null);
		}
		else if (relationship.STC.InNegativeContext)
		{
			actor.ShowTNSIfSelectable(TNSNames.GroupingHardRejectNegativeSTC, target, null);
		}
	}

	public static bool ContinueRomanticSTC(SimDescription actor, SimDescription target, ShortTermContextTypes currentSTC)
	{
		Sim createdSim = actor.CreatedSim;
		if (createdSim == null)
		{
			return true;
		}
		Sim createdSim2 = target.CreatedSim;
		if (createdSim2 == null)
		{
			return true;
		}
		if (createdSim.IsNPC && createdSim2.IsNPC)
		{
			return true;
		}
		GroupingSituation situationOfType = createdSim.GetSituationOfType<GroupingSituation>();
		if (situationOfType != null && situationOfType.IsSimInGroup(createdSim2) && !situationOfType.RomanticGrouping)
		{
			if (situationOfType.Count > 2)
			{
				ShortTermContextTypes[] array = kSTCConsideredTooRomantic;
				foreach (ShortTermContextTypes shortTermContextTypes in array)
				{
					if (currentSTC == shortTermContextTypes)
					{
						Relationship relationship = Relationship.Get(createdSim, createdSim2, createIfNone: false);
						if (relationship != null && SimClock.ElapsedTime(TimeUnit.Minutes, relationship.WhenLastHadBadDate, SimClock.CurrentTime()) < kBadDateCooldownTime)
						{
							situationOfType.ShowTNSForNotBeingAbleToHaveDate(createdSim, createdSim2);
							return false;
						}
						if (AcceptCancelDialog.Show(LocalizeString(actor.IsFemale, "BeingRomantic", createdSim, createdSim2)))
						{
							ShowTNSForTransitionToDate(createdSim, createdSim2);
							situationOfType.RomanceOccurringFor(createdSim, createdSim2);
							return true;
						}
						if (createdSim.IsSelectable)
						{
							createdSim.ShowTNSIfSelectable(TNSNames.GroupingLookAtRomanceLater, createdSim, createdSim2);
						}
						else if (createdSim2.IsSelectable)
						{
							createdSim2.ShowTNSIfSelectable(TNSNames.GroupingLookAtRomanceLater, createdSim2, createdSim);
						}
						return false;
					}
				}
			}
			else
			{
				Relationship relationship2 = Relationship.Get(createdSim, createdSim2, createIfNone: false);
				if (relationship2 != null && SimClock.ElapsedTime(TimeUnit.Hours, relationship2.WhenLastHadBadDate, SimClock.CurrentTime()) < kBadDateCooldownTime)
				{
					situationOfType.ShowTNSForNotBeingAbleToHaveDate(createdSim, createdSim2);
					return false;
				}
				ShowTNSForTransitionToDate(createdSim, createdSim2);
				situationOfType.ChangeEffectAndSkewerToRomanticForAllParticipants();
				situationOfType.SetGroupAsRomantic(createdSim, createdSim2);
			}
		}
		return true;
	}

	public static void ShowTNSForTransitionToDate(Sim simA, Sim simB)
	{
		if (simA.IsSelectable)
		{
			simA.ShowTNSIfSelectable(TNSNames.GroupingChangedToDate, null, null, simA, simB);
		}
		else if (simB.IsSelectable)
		{
			simB.ShowTNSIfSelectable(TNSNames.GroupingChangedToDate, null, null, simB, simA);
		}
	}

	public void ShowTNSForNotBeingAbleToHaveDate(Sim simA, Sim simB)
	{
		if (!mCantBeRomanticTNSShown)
		{
			simA.ShowTNSIfSelectable(TNSNames.DateDisabledForCooldown, null, null, simB, simA);
			mCantBeRomanticTNSShown = true;
		}
	}

	public static void RemoveSimFromGroupSituation(Sim s)
	{
		RemoveSimFromGroupSituation(s, LeavingReasons.UserDirected);
	}

	public static void RemoveSimFromGroupSituation(Sim s, LeavingReasons reason)
	{
		s.GetSituationOfType<GroupingSituation>()?.LeaveGroup(s, reason);
	}

	public static bool CanStartGroupingSituation(Sim simA, Sim simB)
	{
		SimDescription simDescription = simB.SimDescription;
		if (simA.SimDescription.ChildOrBelow || simDescription.ChildOrBelow)
		{
			return false;
		}
		if (simDescription.IsPet || simA.IsPet)
		{
			return false;
		}
		if (simB.IsNPC && simDescription.IsGhost)
		{
			return false;
		}
		if (ShouldSoftReject(simA, simB) || ShouldHardReject(simA, simB))
		{
			return false;
		}
		if ((simA.SimDescription.HasActiveRole && simA.SimDescription.AssignedRole.Type == Role.RoleType.Proprietor) || (simDescription.HasActiveRole && simDescription.AssignedRole.Type == Role.RoleType.Proprietor))
		{
			return false;
		}
		return true;
	}

	public static bool CanGoOnDate(Sim a, Sim b)
	{
		SimDescription simDescription = a.SimDescription;
		SimDescription simDescription2 = b.SimDescription;
		return CanGoOnDate(simDescription, simDescription2);
	}

	public static bool CanGoOnDate(SimDescription a, SimDescription b)
	{
		if ((!a.YoungAdultOrAbove || !b.YoungAdultOrAbove) && (!a.Teen || !b.Teen))
		{
			return false;
		}
		if (a.TraitManager.HasElement(TraitNames.Irresistible) && RandomUtil.RandomChance(kIrresistibleTraitDateAcceptanceChance))
		{
			return true;
		}
		Relationship relationship = Relationship.Get(a, b, createIfNone: false);
		if (relationship != null && (relationship.AreRomantic() || (relationship.STC != null && relationship.STC.IsRomantic)))
		{
			return true;
		}
		return false;
	}

	public static bool IsInRomanticContext(Sim a, Sim b)
	{
		Relationship relationship = Relationship.Get(a, b, createIfNone: false);
		if (relationship != null && relationship.STC != null && relationship.STC.IsRomantic)
		{
			return true;
		}
		return false;
	}

	public static void EndDateIfPdaIsNotWithDatingSim(Sim actor, Sim target)
	{
		GroupingSituation situationOfType = actor.GetSituationOfType<GroupingSituation>();
		Sim otherSim = null;
		if (situationOfType == null || !situationOfType.RomanticGrouping || !situationOfType.IsSimInDate(actor, out otherSim) || otherSim == target)
		{
			return;
		}
		int roomId = actor.RoomId;
		Sim[] objects = Queries.GetObjects<Sim>(actor.Position, kPdaVisibilityRadius);
		foreach (Sim sim in objects)
		{
			if (sim == otherSim && sim.RoomId == roomId && (sim.CanSeeObject(actor) || sim.CanSeeObject(target)))
			{
				situationOfType.LeaveGroup(sim, LeavingReasons.PdaWithOther);
				break;
			}
		}
	}

	public GroupingSituation()
	{
	}

	public GroupingSituation(Sim leader, Sim other, bool goOnDate)
		: base(null)
	{
		mLeader = leader;
		if (goOnDate || IsInRomanticContext(leader, other))
		{
			SetGroupAsRomantic(leader, other);
		}
		AddParticpant(leader);
		StartValidationAlarm();
		StartListenToMovedEvent();
		AddParticpant(other);
		if (!RomanticGrouping)
		{
			Tutorialette.TriggerLesson(Lessons.Grouping, leader);
		}
	}

	public override void PostLoad()
	{
		base.PostLoad();
		RemoveAlarmHandle();
		StartValidationAlarm();
		StartListenToMovedEvent();
	}

	protected override void CleanUp()
	{
		RemoveEventLister();
		if (mParticipants != null)
		{
			foreach (Sim key in mParticipants.Keys)
			{
				OnParticipantRemoved(key, LeavingReasons.CleanUp);
			}
			mParticipants = null;
		}
		RemoveAlarmHandle();
		base.CleanUp();
	}

	public bool MaxGroupSizedReached()
	{
		return Count >= kMaxNumberSims;
	}

	public int NumSpaceLeft()
	{
		return kMaxNumberSims - Count;
	}

	public void AddParticpant(Sim participant)
	{
		if (mbSkipValidation)
		{
			return;
		}
		if (mParticipants == null)
		{
			mParticipants = new PairedListDictionary<Sim, GroupingInfo>();
		}
		if (!mParticipants.ContainsKey(participant))
		{
			VisualEffect effect = null;
			if (mLeader.IsSelectable)
			{
				effect = VisualEffect.Create(RomanticGrouping ? "ep4Dating" : "ep3Grouping");
			}
			mParticipants.Add(participant, new GroupingInfo(effect, SimClock.CurrentTime()));
			OnParticpantAdded(participant, effect);
		}
	}

	private void OnParticpantAdded(Sim participant, VisualEffect effect)
	{
		participant.AssignRole(this);
		if (GameUtils.IsInstalled(ProductVersion.EP5))
		{
			BorrowHorseSituation.OnAddedToGroupingSituation(participant, mLeader);
		}
		if (effect != null)
		{
			participant.ParentHeadlineFx(effect, Sim.FXJoints.Spine1);
			effect.Start();
		}
		if (mLeader != null && (!mLeader.IsSelectable || participant.Household != mLeader.Household))
		{
			Motives motives = participant.Motives;
			UpdateMotiveIfNecessary(motives, CommodityKind.Bladder);
			UpdateMotiveIfNecessary(motives, CommodityKind.Hunger);
			UpdateMotiveIfNecessary(motives, CommodityKind.Energy);
			UpdateMotiveIfNecessary(motives, CommodityKind.Hygiene);
			Motive motive = motives.GetMotive(CommodityKind.Fun);
			float num = (RomanticGrouping ? kMaxDateMotiveValue : kMaxMotiveValue);
			if (motive != null)
			{
				bool hasDecay = motive.HasDecay;
				motive.SetDecay(x: true);
				motive.SetValue(participant, num, 1f);
				motive.SetDecay(hasDecay);
			}
			motives.SetValue(CommodityKind.Social, num);
			Lot lotHome = mLeader.LotHome;
			if (participant.LotCurrent == lotHome)
			{
				participant.GreetSimOnLot(lotHome);
			}
		}
		Household household = mLeader.Household;
		if (mLeader.IsSelectable)
		{
			Responder.Instance.HudModel.SendSkewerNotfication((!RomanticGrouping) ? SkewerNotificationType.GroupingNotfication : SkewerNotificationType.DatingNotification, participant.ObjectId, bShow: true);
		}
		foreach (Sim key in mParticipants.Keys)
		{
			if (key != participant)
			{
				SituationSocial.Definition definition = null;
				definition = ((!participant.IsHuman) ? new NotAutonomousForSelectableSims("Ask Pet to Leave", new string[0], null, initialGreet: false) : new NotAutonomousForSelectableSims("Ask to Leave", new string[0], null, initialGreet: false));
				definition.DisallowInteractionNameCaching = true;
				if (key.Household == household)
				{
					AddSituationSpecificInteraction(participant, key, definition, null, null, null, "Sims3.Gameplay.Autonomy.RefuseEntrance+Definition");
				}
				if (participant.Household == household)
				{
					AddSituationSpecificInteraction(key, participant, definition, null, null, null, "Sims3.Gameplay.Autonomy.RefuseEntrance+Definition");
				}
				if (!RomanticGrouping)
				{
					EventTracker.SendEvent(EventTypeId.kGroupingWithSim, participant, key);
					EventTracker.SendEvent(EventTypeId.kGroupingWithSim, key, participant);
				}
			}
		}
	}

	private void UpdateMotiveIfNecessary(Motives motives, CommodityKind commodity)
	{
		float num = (RomanticGrouping ? kMaxDateMotiveValue : kMaxMotiveValue);
		if (motives.GetValue(commodity) < num)
		{
			motives.SetValue(commodity, num);
		}
	}

	public void LeaveGroup(Sim participant)
	{
		LeaveGroup(participant, LeavingReasons.UserDirected);
	}

	public void LeaveGroup(Sim participant, LeavingReasons reason)
	{
		ParticpantExited(participant, reason);
		ExitingGroupingSituation();
	}

	protected override void OnParticipantDeleted(Sim participant)
	{
		ParticpantExited(participant, LeavingReasons.SimDestoyed);
		ExitingGroupingSituation();
	}

	private void ParticpantExited(Sim participant, LeavingReasons reason)
	{
		if (participant == mLeader)
		{
			RemoveAndReplaceLeader(reason);
			return;
		}
		if (RomanticGrouping && Count > 2)
		{
			Sim otherSim = null;
			List<Sim> list = new List<Sim>();
			if (IsSimInDate(participant, out otherSim))
			{
				foreach (Sim key in mParticipants.Keys)
				{
					if (key != otherSim && key != participant)
					{
						list.Add(key);
					}
				}
				foreach (Sim item in list)
				{
					RemoveFromParticipantList(item, LeavingReasons.Disband);
				}
			}
		}
		RemoveFromParticipantList(participant, reason);
	}

	private void OnParticipantRemoved(Sim participant, LeavingReasons reason)
	{
		participant.RemoveRole(this);
		if (GameUtils.IsInstalled(ProductVersion.EP5))
		{
			BorrowHorseSituation.OnRemovedFromGroupingSituation(participant, mLeader);
		}
		StopEffectForParticipant(participant);
		if (mLeader.IsSelectable)
		{
			Responder.Instance.HudModel.SendSkewerNotfication(SkewerNotificationType.GroupingNotfication, participant.ObjectId, bShow: false);
		}
		if (RomanticGrouping)
		{
			ScoreDateParticipant(participant, reason, showGroupResult: true);
		}
		else
		{
			ScoreNPCParticipant(participant, reason, showGroupResult: true);
		}
		if (Participants == null)
		{
			return;
		}
		if (participant.Household == mLeader.Household)
		{
			foreach (Sim participant2 in Participants)
			{
				participant.RemoveSituationSpecificInteractions(participant2);
			}
			return;
		}
		foreach (Sim participant3 in Participants)
		{
			participant3.RemoveSituationSpecificInteractions(participant);
		}
	}

	private bool RemoveFromParticipantList(Sim participant, LeavingReasons reason)
	{
		OnParticipantRemoved(participant, reason);
		if (mParticipants != null && mParticipants.Remove(participant))
		{
			if (mParticipants.Count == 0)
			{
				mParticipants = null;
			}
			return true;
		}
		return false;
	}

	public void StartListenToMovedEvent()
	{
		if (mSimMovedToLotEventListener == null && mLeader.IsSelectable)
		{
			mSimMovedToLotEventListener = EventTracker.AddListener(EventTypeId.kEventSimMovedToLot, OnSimMovedToLot, mLeader);
		}
	}

	private void RemoveEventLister()
	{
		if (mSimMovedToLotEventListener != null)
		{
			EventTracker.RemoveListener(mSimMovedToLotEventListener);
			mSimMovedToLotEventListener = null;
		}
	}

	public ListenerAction OnSimMovedToLot(Event e)
	{
		if (e.Id == EventTypeId.kEventSimMovedToLot)
		{
			if (Boat.AreSimsUsingTheSameBoat(Participants))
			{
				return ListenerAction.Keep;
			}
			if (Participants != null)
			{
				if (e.Actor is Sim { Posture: SittingInBoat { Container: Boat { Occupants: var occupants } } })
				{
					foreach (Sim sim2 in occupants)
					{
						if (mParticipants.Keys.Contains(sim2))
						{
							LeaveGroup(sim2);
						}
					}
					return ListenerAction.Keep;
				}
				Lot lot = null;
				InteractionInstance currentInteraction = mLeader.CurrentInteraction;
				if (currentInteraction != null)
				{
					lot = currentInteraction.GetTargetLot();
				}
				foreach (Sim participant in Participants)
				{
					if (participant != Leader)
					{
						InteractionInstance currentInteraction2 = participant.CurrentInteraction;
						if ((currentInteraction2 == null || currentInteraction2.GetTargetLot() != lot) && !participant.InteractionQueue.HasInteractionOfType(FollowLeader.Singleton))
						{
							ForceSituationSpecificInteraction(Leader, participant, FollowLeader.Singleton, null, null, null, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior));
						}
					}
				}
			}
		}
		return ListenerAction.Keep;
	}

	private void ValidateGroupCallback()
	{
		if (mbSkipValidation || ExitingGroupingSituation())
		{
			return;
		}
		PairedListDictionary<Sim, LeavingReasons> pairedListDictionary = new PairedListDictionary<Sim, LeavingReasons>();
		List<Sim> list = new List<Sim>(Participants);
		int count = list.Count;
		foreach (Sim item in list)
		{
			if (item.HasTrait(TraitNames.Loner) && count > kNumSimBeforeLonerQuits)
			{
				pairedListDictionary.Add(item, LeavingReasons.TooManyPeople);
				continue;
			}
			if (mExcellentGroupieId == 0 && item.HasTrait(TraitNames.ExcellentGroupie))
			{
				mExcellentGroupieId = item.SimDescription.SimDescriptionId;
			}
			if (item.IsNPC)
			{
				Occupation occupation = item.Occupation;
				if (occupation != null && !item.HasTrait(TraitNames.PartyAnimal) && !item.BuffManager.HasElement(BuffNames.Blizzard) && occupation.HoursUntilWork <= kNumHoursBeforeWorkToLeaveGroup)
				{
					pairedListDictionary.Add(item, LeavingReasons.Work);
					continue;
				}
				VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(item);
				if (visitSituation == null || !visitSituation.AllowedToStayOver)
				{
					Motives motives = item.Motives;
					if (motives != null && motives.GetValue(CommodityKind.Energy) <= kMinEnergyBeforeLeavingGroup)
					{
						pairedListDictionary.Add(item, LeavingReasons.Energy);
						continue;
					}
				}
				bool flag = false;
				if (RomanticGrouping)
				{
					Sim otherSim = null;
					flag = IsSimInDate(item, out otherSim);
				}
				if ((float)item.MoodManager.MoodValue <= (flag ? kMinDateMoodLevelForUnHappyExit : kMinMoodLevelForUnHappyExit))
				{
					pairedListDictionary.Add(item, LeavingReasons.Mood);
					continue;
				}
			}
			if (item == mLeader)
			{
				continue;
			}
			LeavingReasons leavingReasons = LeavingReasons.CleanUp;
			foreach (Sim item2 in list)
			{
				if (item == item2 || pairedListDictionary.ContainsKey(item2) || item2.HasBeenDestroyed)
				{
					continue;
				}
				Relationship relationship = Relationship.Get(item, item2, createIfNone: false);
				if (relationship == null)
				{
					continue;
				}
				CommodityTypes[] array = kShortTermCommoditiesToExit;
				foreach (CommodityTypes commodityTypes in array)
				{
					if (relationship.STC.CurrentCommodity == commodityTypes)
					{
						leavingReasons = LeavingReasons.MemberConflict;
						break;
					}
				}
				if (leavingReasons != LeavingReasons.CleanUp)
				{
					pairedListDictionary.Add(item, leavingReasons);
					break;
				}
			}
		}
		foreach (KeyValuePair<Sim, LeavingReasons> item3 in pairedListDictionary)
		{
			ParticpantExited(item3.Key, item3.Value);
			if (mParticipants == null)
			{
				break;
			}
		}
		ExitingGroupingSituation();
	}

	private void RemoveAlarmHandle()
	{
		if (mValidationAlarmHandle != AlarmHandle.kInvalidHandle)
		{
			AlarmManager.RemoveAlarm(mValidationAlarmHandle);
			mValidationAlarmHandle = AlarmHandle.kInvalidHandle;
		}
	}

	private void StartValidationAlarm()
	{
		if (mValidationAlarmHandle == AlarmHandle.kInvalidHandle)
		{
			mValidationAlarmHandle = AlarmManager.AddAlarmRepeating(15f, TimeUnit.Minutes, ValidateGroupCallback, 15f, TimeUnit.Minutes, "Grouping Situation Validation", AlarmType.NeverPersisted, mLeader);
		}
	}

	private bool RemoveAndReplaceLeader(LeavingReasons reason)
	{
		Household household = mLeader.Household;
		RemoveFromParticipantList(mLeader, reason);
		if (ExitingGroupingSituation())
		{
			return false;
		}
		List<Sim> list = new List<Sim>();
		foreach (Sim key in mParticipants.Keys)
		{
			if (household == key.Household)
			{
				list.Add(key);
			}
		}
		if (list.Count == 0)
		{
			Exit();
			return false;
		}
		mLeader = RandomUtil.GetRandomObjectFromList(list);
		RemoveAlarmHandle();
		StartValidationAlarm();
		RemoveEventLister();
		StartListenToMovedEvent();
		return true;
	}

	private bool ExitingGroupingSituation()
	{
		if (mParticipants == null || mParticipants.Count == 1)
		{
			Exit();
			return true;
		}
		return false;
	}

	private void StopEffectForParticipant(Sim participant)
	{
		GroupingInfo value = null;
		if (mParticipants != null && mParticipants.TryGetValue(participant, out value) && value.Effect != null)
		{
			value.Effect.Stop();
			value.Effect.Dispose();
			value.Effect = null;
			mParticipants[participant] = value;
		}
	}

	private HappinessLevel GetLeavingHappiness(Sim participant, bool isDate)
	{
		Motives motives = participant.Motives;
		if (motives != null)
		{
			float num = (isDate ? kMaxDateMotiveForUnhappyExit : kMaxMotiveForUnhappyExit);
			if (mExcellentGroupieId != 0)
			{
				num += TraitTuning.ExcellentGroupieMaxMotiveForUnhappyExitModifier;
			}
			if (motives.GetValue(CommodityKind.Fun) <= num || motives.GetValue(CommodityKind.Social) <= num || motives.GetValue(CommodityKind.Hunger) <= num)
			{
				return HappinessLevel.Unhappy;
			}
		}
		float num2 = (isDate ? kMinDateMoodLevelForUnHappyExit : kMinMoodLevelForUnHappyExit);
		float num3 = (isDate ? kMinDateMoodLevelForHappyExit : kkMinMoodLevelForHappyExit);
		if (!isDate && mExcellentGroupieId != 0)
		{
			num2 += TraitTuning.ExcellentGroupieMinMoodForUnhappyExitModifier;
			num3 += TraitTuning.ExcellentGroupieMinMoodForHappyExitModifier;
		}
		int moodValue = participant.MoodManager.MoodValue;
		if ((float)moodValue <= num2)
		{
			return HappinessLevel.Unhappy;
		}
		if ((float)moodValue >= num3)
		{
			return HappinessLevel.Happy;
		}
		return HappinessLevel.Neutral;
	}

	private string GetLeavingHappinessText(bool isFemale, HappinessLevel level)
	{
		return level switch
		{
			HappinessLevel.Unhappy => LocalizeString(isFemale, "UnhappyExit"), 
			HappinessLevel.Neutral => LocalizeString(isFemale, "NeutralExit"), 
			HappinessLevel.Happy => LocalizeString(isFemale, "HappyExit"), 
			_ => string.Empty, 
		};
	}

	private string GetDateLeavingHappinessText(bool isFemale, HappinessLevel level)
	{
		return level switch
		{
			HappinessLevel.Unhappy => LocalizeString(isFemale, "UnhappyDateExit"), 
			HappinessLevel.Neutral => LocalizeString(isFemale, "NeutralDateExit"), 
			HappinessLevel.Happy => LocalizeString(isFemale, "HappyDateExit"), 
			_ => string.Empty, 
		};
	}

	private void StoreNPCGroupResult(Sim participant, HappinessLevel level)
	{
		if (mNPCLeavingResult == null)
		{
			mNPCLeavingResult = new PairedListDictionary<ulong, HappinessLevel>();
			mNPCLeavingResult.Add(participant.SimDescription.SimDescriptionId, level);
			return;
		}
		ulong simDescriptionId = participant.SimDescription.SimDescriptionId;
		if (mNPCLeavingResult.ContainsKey(simDescriptionId))
		{
			mNPCLeavingResult[simDescriptionId] = level;
		}
		else
		{
			mNPCLeavingResult.Add(simDescriptionId, level);
		}
	}

	private void ShowNPCGroupResult(IEnumerable<Sim> participantsLeft)
	{
		if (mNPCLeavingResult == null)
		{
			return;
		}
		HappinessLevel happinessLevel = HappinessLevel.UnSet;
		foreach (HappinessLevel value in mNPCLeavingResult.Values)
		{
			if (happinessLevel == HappinessLevel.UnSet)
			{
				happinessLevel = value;
			}
			else if (happinessLevel != value)
			{
				happinessLevel = HappinessLevel.Neutral;
				break;
			}
		}
		mNPCLeavingResult = null;
		if (happinessLevel == HappinessLevel.Neutral)
		{
			return;
		}
		string text = null;
		BuffNames guid = BuffNames.Undefined;
		bool flag = false;
		SimDescription simDescription = ((mExcellentGroupieId == 0) ? null : SimDescription.Find(mExcellentGroupieId));
		switch (happinessLevel)
		{
		case HappinessLevel.Unhappy:
			text = LocalizeString(mLeader.IsFemale, "GroupEpicFail");
			if (simDescription != null)
			{
				text += LocalizeString(mLeader.IsFemale, "GroupEpicFailAppend", simDescription);
			}
			guid = BuffNames.BadTimeOut;
			break;
		case HappinessLevel.Happy:
			text = LocalizeString(mLeader.IsFemale, "GroupEpicSuccess");
			if (simDescription != null)
			{
				text += LocalizeString(mLeader.IsFemale, "GroupEpicSuccessAppend", simDescription);
			}
			guid = BuffNames.GreatTimeOut;
			flag = true;
			break;
		default:
			text = LocalizeString(mLeader.IsFemale, "GroupNeutralEnd");
			if (simDescription != null)
			{
				text += LocalizeString(mLeader.IsFemale, "GroupNeutralEndAppend", simDescription);
			}
			break;
		}
		if (string.IsNullOrEmpty(text) || !mLeader.IsSelectable)
		{
			return;
		}
		StyledNotification.Format format = new StyledNotification.Format(text, StyledNotification.NotificationStyle.kSystemMessage);
		StyledNotification.Show(format, "w_form_a_group");
		foreach (Sim item in participantsLeft)
		{
			if (item.IsSelectable)
			{
				item.BuffManager.AddElement(guid, Origin.FromGroup);
				if (flag)
				{
					EventTracker.SendEvent(EventTypeId.kHaveGreatGrouping, item);
				}
			}
		}
	}

	private void ShowDateGroupResult(IEnumerable<Sim> participantsLeft, HappinessLevel overallLevel, bool showTNS)
	{
		if (overallLevel == HappinessLevel.Neutral)
		{
			return;
		}
		string text = null;
		BuffNames guid = BuffNames.Undefined;
		switch (overallLevel)
		{
		case HappinessLevel.Unhappy:
			text = LocalizeString(mLeader.IsFemale, "DateEpicFail");
			guid = BuffNames.BadDate;
			break;
		case HappinessLevel.Happy:
			text = LocalizeString(mLeader.IsFemale, "DateEpicSuccess");
			guid = BuffNames.GreatDate;
			break;
		}
		if (!string.IsNullOrEmpty(text) && mLeader.IsSelectable && showTNS)
		{
			StyledNotification.Format format = new StyledNotification.Format(text, StyledNotification.NotificationStyle.kSystemMessage);
			StyledNotification.Show(format, (overallLevel == HappinessLevel.Happy) ? "w_have_great_date" : "w_have_bad_date");
		}
		foreach (Sim item in participantsLeft)
		{
			if (item.IsSelectable)
			{
				item.BuffManager.AddElement(guid, Origin.FromDate);
			}
		}
	}

	private bool CheckForScoreReason(LeavingReasons reason, Sim participant)
	{
		switch (reason)
		{
		case LeavingReasons.CleanUp:
			return false;
		case LeavingReasons.SimDestoyed:
			return false;
		default:
			if (participant.IsSelectable)
			{
				switch (reason)
				{
				case LeavingReasons.UserDirected:
					return false;
				case LeavingReasons.Disband:
					if (participant == mLeader)
					{
						return false;
					}
					break;
				}
			}
			return true;
		}
	}

	private void ScoreNPCParticipant(Sim participant, LeavingReasons reason, bool showGroupResult)
	{
		if (!CheckForScoreReason(reason, participant) || mLeader == null || !mLeader.IsSelectable)
		{
			return;
		}
		string text = null;
		string text2 = null;
		HappinessLevel happinessLevel = GetLeavingHappiness(participant, isDate: false);
		switch (reason)
		{
		case LeavingReasons.Disband:
		case LeavingReasons.AskToLeave:
			text = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			break;
		case LeavingReasons.SimDestoyed:
			happinessLevel = HappinessLevel.Neutral;
			break;
		case LeavingReasons.UserDirected:
		{
			happinessLevel = HappinessLevel.Happy;
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			GroupingInfo value = null;
			if (mParticipants != null && mParticipants.TryGetValue(participant, out value))
			{
				float num = SimClock.ElapsedTime(TimeUnit.Minutes, value.StartTime);
				if (num < kMinMustRemainInGroup)
				{
					happinessLevel = HappinessLevel.Unhappy;
					text = LocalizeString(participant.IsFemale, "LeftEarly", text2);
				}
				else
				{
					text = text2;
				}
			}
			break;
		}
		case LeavingReasons.Mood:
			happinessLevel = HappinessLevel.Unhappy;
			text = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			break;
		case LeavingReasons.Work:
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			text = LocalizeString(participant.IsFemale, "AlmostWorkTime", text2);
			break;
		case LeavingReasons.Energy:
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			text = LocalizeString(participant.IsFemale, "TooTired", text2);
			break;
		case LeavingReasons.TooRomantic:
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			text = LocalizeString(participant.IsFemale, "GroupTurnedRomantic", text2);
			break;
		case LeavingReasons.TooManyPeople:
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			text = LocalizeString(participant.IsFemale, "LeavingTooManyPeople", text2);
			break;
		case LeavingReasons.MemberConflict:
			text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			text = LocalizeString(participant.IsFemale, "MemberConflict", text2);
			break;
		}
		if (!string.IsNullOrEmpty(text))
		{
			mLeader.ShowTNSIfSelectable(text, StyledNotification.NotificationStyle.kSimTalking, participant.ObjectId);
		}
		if (!participant.IsNPC)
		{
			return;
		}
		StoreNPCGroupResult(participant, happinessLevel);
		float num2 = 0f;
		switch (happinessLevel)
		{
		case HappinessLevel.Unhappy:
			num2 = kLTRLoss;
			break;
		case HappinessLevel.Happy:
			num2 = kLTRGain;
			break;
		}
		if (num2 != 0f)
		{
			bool flag = false;
			List<Sim> list = new List<Sim>(mParticipants.Keys);
			foreach (Sim item in list)
			{
				if (item != participant)
				{
					if (item.IsSelectable)
					{
						Relationship relationship = Relationship.Get(item, participant, createIfNone: true);
						relationship.LTR.UpdateLiking(num2);
					}
					else
					{
						flag = true;
					}
				}
			}
			if (!flag && showGroupResult)
			{
				ShowNPCGroupResult(list);
			}
		}
		switch (reason)
		{
		case LeavingReasons.Mood:
		case LeavingReasons.Work:
		case LeavingReasons.Energy:
		case LeavingReasons.MemberConflict:
		case LeavingReasons.TooRomantic:
		case LeavingReasons.TooManyPeople:
		{
			VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(participant);
			if (visitSituation == null || !visitSituation.AllowedToStayOver)
			{
				participant.InteractionQueue.CancelAllInteractions();
				Sim.MakeSimGoHome(participant, drivenSimsGoHomeWith: false);
			}
			break;
		}
		}
	}

	private void ScoreDateParticipant(Sim participant, LeavingReasons reason, bool showGroupResult)
	{
		if (!CheckForScoreReason(reason, participant))
		{
			return;
		}
		bool flag = false;
		if (mLeader == null || !mLeader.IsSelectable)
		{
			return;
		}
		string text = null;
		string text2 = null;
		Sim otherSim = null;
		bool flag2 = IsSimInDate(participant, out otherSim);
		HappinessLevel happinessLevel = GetLeavingHappiness(participant, flag2);
		if (flag2)
		{
			float num = SimClock.ElapsedTime(TimeUnit.Hours, mTimeSinceRomanticGroup);
			if (num < kMinimumTimeForSuccessfulDate)
			{
				flag = true;
				switch (happinessLevel)
				{
				case HappinessLevel.Neutral:
					happinessLevel = HappinessLevel.Unhappy;
					break;
				case HappinessLevel.Happy:
					happinessLevel = HappinessLevel.Neutral;
					break;
				}
			}
			else if (Count > 2 && happinessLevel == HappinessLevel.Happy)
			{
				happinessLevel = HappinessLevel.Neutral;
			}
		}
		switch (reason)
		{
		case LeavingReasons.SimDestoyed:
			happinessLevel = HappinessLevel.Neutral;
			break;
		case LeavingReasons.AskToStayOver:
			if (flag2)
			{
				happinessLevel = HappinessLevel.Happy;
				text = GetDateLeavingHappinessText(participant.IsFemale, happinessLevel);
			}
			else
			{
				text = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			}
			break;
		case LeavingReasons.PdaWithOther:
			if (flag2)
			{
				happinessLevel = HappinessLevel.Unhappy;
				text = GetDateLeavingHappinessText(participant.IsFemale, happinessLevel);
			}
			else
			{
				text = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
			}
			break;
		case LeavingReasons.Disband:
		case LeavingReasons.UserDirected:
		case LeavingReasons.AskToLeave:
		{
			GroupingInfo value = null;
			if (flag2)
			{
				if (flag)
				{
					switch (happinessLevel)
					{
					case HappinessLevel.Neutral:
						text = LocalizeString(participant.IsFemale, "LeftDateEarlyNeutral");
						break;
					case HappinessLevel.Unhappy:
						text = ((!participant.SimDescription.Teen) ? LocalizeString(participant.IsFemale, "LeftDateEarlyUnhappy") : LocalizeString(participant.IsFemale, "LeftDateEarly", ""));
						break;
					}
				}
				else
				{
					text = GetDateLeavingHappinessText(participant.IsFemale, happinessLevel);
				}
			}
			else
			{
				float num2 = SimClock.ElapsedTime(TimeUnit.Minutes, value.StartTime);
				if (num2 < kMinMustRemainInGroup)
				{
					happinessLevel = HappinessLevel.Unhappy;
				}
				text2 = GetLeavingHappinessText(participant.IsFemale, happinessLevel);
				if (mParticipants != null && mParticipants.TryGetValue(participant, out value))
				{
					text = text2;
				}
			}
			break;
		}
		case LeavingReasons.Mood:
			happinessLevel = HappinessLevel.Unhappy;
			text = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			break;
		case LeavingReasons.Work:
			text2 = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			text = LocalizeString(participant.IsFemale, "AlmostWorkTime", "\n\n" + text2);
			break;
		case LeavingReasons.Energy:
			text2 = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			text = LocalizeString(participant.IsFemale, "TooTired", "\n\n" + text2);
			break;
		case LeavingReasons.TooRomantic:
			text2 = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			text = LocalizeString(participant.IsFemale, "GroupTurnedRomantic", "\n\n" + text2);
			break;
		case LeavingReasons.TooManyPeople:
			text2 = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			text = LocalizeString(participant.IsFemale, "LeavingTooManyPeople", "\n\n" + text2);
			break;
		case LeavingReasons.MemberConflict:
			text2 = (flag2 ? GetDateLeavingHappinessText(participant.IsFemale, happinessLevel) : GetLeavingHappinessText(participant.IsFemale, happinessLevel));
			text = LocalizeString(participant.IsFemale, flag2 ? "DateMemberConflict" : "MemberConflict", "\n\n" + text2);
			break;
		}
		if (!string.IsNullOrEmpty(text) && reason != LeavingReasons.AskToStayOver)
		{
			mLeader.ShowTNSIfSelectable(text, StyledNotification.NotificationStyle.kSimTalking, participant.ObjectId);
		}
		if (happinessLevel == HappinessLevel.Unhappy || reason == LeavingReasons.MemberConflict)
		{
			SetCooldownForBadDate(participant, otherSim);
		}
		if (!flag2)
		{
			return;
		}
		EventTracker.SendEvent(new FinishDateEvent(participant, otherSim, happinessLevel));
		EventTracker.SendEvent(new FinishDateEvent(otherSim, participant, happinessLevel));
		float num3 = 0f;
		switch (happinessLevel)
		{
		case HappinessLevel.Unhappy:
			num3 = kDateLTRLoss;
			break;
		case HappinessLevel.Happy:
			num3 = kDateLTRGain;
			break;
		}
		if (num3 != 0f)
		{
			List<Sim> list = new List<Sim>(mParticipants.Keys);
			foreach (Sim item in list)
			{
				if (item != participant)
				{
					Relationship relationship = Relationship.Get(item, participant, createIfNone: true);
					relationship.LTR.UpdateLiking(num3);
					if (num3 > 0f && relationship.STC.CurrentCommodity != CommodityTypes.Amorous)
					{
						relationship.STC.Set(item, participant, CommodityTypes.Amorous, 150f);
					}
					CommodityTypes currentCommodity = relationship.STC.CurrentCommodity;
					SocialComponent.SetSocialFeedback(currentCommodity, item, num3 > 0f, 0, LongTermRelationshipTypes.Undefined, LongTermRelationshipTypes.Undefined);
					SocialComponent.SetSocialFeedback(currentCommodity, participant, num3 > 0f, 0, LongTermRelationshipTypes.Undefined, LongTermRelationshipTypes.Undefined);
				}
			}
		}
		if (participant.IsSelectable)
		{
			return;
		}
		_ = mLeader;
		if (showGroupResult && otherSim.IsSelectable)
		{
			ShowDateGroupResult(new List<Sim>(mParticipants.Keys), happinessLevel, reason != LeavingReasons.AskToStayOver || !flag);
		}
		switch (reason)
		{
		case LeavingReasons.Mood:
		case LeavingReasons.Work:
		case LeavingReasons.Energy:
		case LeavingReasons.MemberConflict:
		case LeavingReasons.TooRomantic:
		case LeavingReasons.TooManyPeople:
		{
			VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(participant);
			if (visitSituation == null || !visitSituation.AllowedToStayOver)
			{
				participant.InteractionQueue.CancelAllInteractions();
				Sim.MakeSimGoHome(participant, drivenSimsGoHomeWith: false);
			}
			break;
		}
		}
	}

	private static void SetCooldownForBadDate(Sim simA, Sim simB)
	{
		Relationship relationship = Relationship.Get(simA, simB, createIfNone: false);
		if (relationship != null)
		{
			relationship.WhenLastHadBadDate = SimClock.CurrentTime();
		}
	}

	public bool IsSimInDate(Sim participant, out Sim otherSim)
	{
		bool flag = false;
		otherSim = null;
		if (!RomanticGrouping)
		{
			return false;
		}
		if (mSimsInDate != null)
		{
			_ = mSimsInDate.Length;
			_ = 2;
		}
		SimDescription simDescription = participant.SimDescription;
		SimDescription[] array = mSimsInDate;
		foreach (SimDescription simDescription2 in array)
		{
			if (simDescription2 == simDescription)
			{
				flag = true;
			}
			else
			{
				otherSim = simDescription2.CreatedSim;
			}
		}
		if (!flag || otherSim == null)
		{
			flag = false;
			otherSim = null;
		}
		return flag;
	}

	public bool AreBothSimsInDate(Sim simA, Sim simB)
	{
		if (simA != null && simB != null)
		{
			Sim otherSim = null;
			if (IsSimInDate(simA, out otherSim))
			{
				return otherSim == simB;
			}
			return false;
		}
		return false;
	}

	private void RomanceOccurringFor(Sim simA, Sim simB)
	{
		mbSkipValidation = true;
		try
		{
			if (mParticipants != null)
			{
				List<Sim> list = new List<Sim>(mParticipants.Keys);
				foreach (Sim item in list)
				{
					if (item != simA && item != simB)
					{
						if (!item.HasTrait(TraitNames.Inappropriate))
						{
							ParticpantExited(item, LeavingReasons.TooRomantic);
							continue;
						}
						simA.ShowTNSIfSelectable(TNSNames.InappropriateNotLeaving, item, null);
						ChangeVisualEffectToRomantic(mParticipants[item], item);
						if (simA.IsSelectable)
						{
							Responder.Instance.HudModel.SendSkewerNotfication(SkewerNotificationType.DatingNotification, simA.ObjectId, bShow: true);
						}
					}
					else
					{
						ChangeVisualEffectToRomantic(mParticipants[item], item);
						if (item.IsSelectable)
						{
							Responder.Instance.HudModel.SendSkewerNotfication(SkewerNotificationType.DatingNotification, item.ObjectId, bShow: true);
						}
					}
				}
			}
			SetGroupAsRomantic(simA, simB);
		}
		finally
		{
			mbSkipValidation = false;
		}
	}

	private void ChangeVisualEffectToRomantic(GroupingInfo info, Sim sim)
	{
		if (info.Effect != null)
		{
			info.Effect.Stop();
			info.Effect.Dispose();
			info.Effect = VisualEffect.Create("ep4Dating");
			sim.ParentHeadlineFx(info.Effect, Sim.FXJoints.Spine1);
			info.Effect.Start();
		}
	}

	private void ChangeVisualEffectToGrouping(GroupingInfo info, Sim sim)
	{
		if (info.Effect != null)
		{
			info.Effect.Stop();
			info.Effect.Dispose();
			info.Effect = VisualEffect.Create("ep3Grouping");
			sim.ParentHeadlineFx(info.Effect, Sim.FXJoints.Spine1);
			info.Effect.Start();
		}
	}

	public void ChangeEffectAndSkewerToRomanticForAllParticipants()
	{
		foreach (Sim key in mParticipants.Keys)
		{
			if (key.IsSelectable)
			{
				Responder.Instance.HudModel.SendSkewerNotfication(SkewerNotificationType.DatingNotification, key.ObjectId, bShow: true);
			}
			ChangeVisualEffectToRomantic(mParticipants[key], key);
		}
	}

	private bool ConfirmRemovingRomanticGrouping(Sim sim)
	{
		if (!RomanticGrouping)
		{
			return true;
		}
		if (AcceptCancelDialog.Show(LocalizeString(sim.IsFemale, "IsInRomanticGroup", sim)))
		{
			RomanticGrouping = false;
			IEnumerable<Sim> participants = Participants;
			foreach (Sim participant in Participants)
			{
				ChangeVisualEffectToGrouping(mParticipants[participant], participant);
				if (participant.IsSelectable)
				{
					Responder.Instance.HudModel.SendSkewerNotfication(SkewerNotificationType.GroupingNotfication, participant.ObjectId, bShow: true);
				}
				foreach (Sim item in participants)
				{
					if (participant != item)
					{
						Relationship relationship = Relationship.Get(participant, item, createIfNone: false);
						if (relationship != null && relationship.STC.IsRomantic)
						{
							relationship.STC.UndoCurrentSTC(CommodityTypes.Friendly, participant.SimDescription, 10f);
						}
					}
				}
			}
			return true;
		}
		return false;
	}

	private void HandleDreamComeTrue(Sim sim)
	{
		SleepDreamManager.GetSleepDreamManagerForSim(sim)?.TryForDreamComeTrue(SleepDreamManager.DreamType.GoingOnDate);
	}

	public void SetGroupAsRomantic(Sim a, Sim b)
	{
		RomanticGrouping = true;
		mTimeSinceRomanticGroup = SimClock.CurrentTime();
		if (mSimsInDate == null)
		{
			mSimsInDate = new SimDescription[2] { a.SimDescription, b.SimDescription };
		}
		else
		{
			mSimsInDate[0] = a.SimDescription;
			mSimsInDate[1] = b.SimDescription;
		}
		EventTracker.SendEvent(EventTypeId.kStartedDate, a, b);
		EventTracker.SendEvent(EventTypeId.kStartedDate, b, a);
		Relationship relationship = Relationship.Get(a, b, createIfNone: true);
		if (relationship != null)
		{
			relationship.NumberOfDates++;
		}
		if (a.IsSelectable)
		{
			HandleDreamComeTrue(a);
		}
		if (b.IsSelectable)
		{
			HandleDreamComeTrue(b);
		}
	}

	public void LeaderHasBecomeSelectable()
	{
		if (mParticipants != null && mParticipants.TryGetValue(Leader, out var value) && value.Effect == null)
		{
			Exit();
		}
	}

	public void LeaderHasBecomeUnselectable()
	{
		Exit();
	}

	public bool IsSimInGroup(Sim s)
	{
		if (mParticipants != null)
		{
			return mParticipants.ContainsKey(s);
		}
		return false;
	}

	public void DisbandGroupingSituation()
	{
		mbSkipValidation = true;
		if (mParticipants != null)
		{
			foreach (Sim key in mParticipants.Keys)
			{
				ScoreNPCParticipant(key, LeavingReasons.Disband, showGroupResult: false);
			}
			ShowNPCGroupResult(mParticipants.Keys);
		}
		Exit();
	}

	public void DisbandDateSituation()
	{
		mbSkipValidation = true;
		if (mParticipants != null)
		{
			foreach (Sim key in mParticipants.Keys)
			{
				ScoreDateParticipant(key, LeavingReasons.Disband, showGroupResult: true);
			}
		}
		Exit();
	}

	public bool ConfirmLeaveGroup(Sim s)
	{
		return ConfirmLeaveGroup(s, "Gameplay/Situations/GroupingSituation:ContinueExclusiveInteraction");
	}

	public bool ConfirmLeaveGroup(Sim s, string key)
	{
		if (s.IsSelectable)
		{
			while (mbConfirmLeaveGroupDisplayed)
			{
				Simulator.Sleep(0u);
				if (mParticipants == null || !mParticipants.ContainsKey(s))
				{
					return true;
				}
			}
			mbConfirmLeaveGroupDisplayed = true;
			bool flag = false;
			try
			{
				string promptText = Localization.LocalizeString(s.IsFemale, key, s);
				flag = AcceptCancelDialog.Show(promptText);
				if (flag)
				{
					LeaveGroup(s);
				}
			}
			finally
			{
				mbConfirmLeaveGroupDisplayed = false;
			}
			return flag;
		}
		LeaveGroup(s);
		return true;
	}

	public void ShowJoinTns(Sim actor, Sim target)
	{
		if (mTimeSinceShowingLastTns.Ticks == 0 || SimClock.ElapsedTime(TimeUnit.Minutes, mTimeSinceShowingLastTns) > kMinTillShowingTnsAgain)
		{
			actor.ShowTNSIfSelectable(TNSNames.GroupingAccepted, target, actor);
			mTimeSinceShowingLastTns = SimClock.CurrentTime();
		}
	}
}
