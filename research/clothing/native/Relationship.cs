using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;

namespace Sims3.Gameplay.Socializing;

[Persistable]
public class Relationship : IExportableContent, IMiniRelationship
{
	[Persistable]
	public class PreviousRelationship
	{
		public bool WasPreviousSocialPositive;

		public ShortTermContextTypes Stc;

		public float STCLiking;

		public float LTRLiking;

		public LongTermRelationship.InteractionBits LTRInteractionBits;

		[LoadField("STC")]
		private void LoadFieldSTC(string stc)
		{
			Stc = GetStcEnumValue(stc);
		}

		public PreviousRelationship(bool positiveSocial, ShortTermContextTypes STC, float sTCLiking, float lTRLiking, LongTermRelationship.InteractionBits interactionBits)
		{
			WasPreviousSocialPositive = positiveSocial;
			Stc = STC;
			STCLiking = sTCLiking;
			LTRLiking = lTRLiking;
			LTRInteractionBits = interactionBits;
		}

		private PreviousRelationship()
		{
		}
	}

	private enum AttractionType
	{
		None,
		Physical,
		Trait,
		Career,
		Skill,
		Occult,
		Celebrity,
		Astro,
		Money,
		Attractive,
		Buffs
	}

	private const string sLocalizationKey = "Gameplay/Socializing/Relationship";

	private const uint kHashWhatBHasLearnedAboutA = 93664374u;

	private const uint kHashWhatAHasLearnedAboutB = 1630689554u;

	private const uint kHashSTC = 628126515u;

	private const uint kHashLTR = 931256501u;

	private const uint kHashRomanceVisibilityState = 931256502u;

	private const uint kHashPRWasPreviousSocialPositive = 112342798u;

	private const uint kHashPRSTC = 1168650201u;

	private const uint kHashPRSTCLiking = 848988673u;

	private const uint kHashPRLTRLiking = 56231355u;

	private const uint kHashPRLTRInteractionBits = 2499957253u;

	private const uint kHashProposerID = 156269391u;

	private const uint kHasSavedFromDeath = 4096026229u;

	private const uint kHashAttractionScore = 3161435687u;

	[Tunable]
	[TunableComment("Range:  0 - 100  Description:  Number of minutes before social action can be pruned and allowed to be used again")]
	private static float kNumMinutesForPruningSocialAction = 30f;

	[Tunable]
	[TunableComment("Range: Any float values where max > min  Description: [Min,Max] The range for the initial random value of attraction score.")]
	private static float[] kBaseRandomAttraction = new float[2] { -50f, 50f };

	[Tunable]
	[TunableComment("Range: float Description: Modifier to attraction score. Bonus if matching traits, penalty if opposing traits.")]
	private static float kTraitModifier = 10f;

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus multiplier per career level. i.e. level 7 would be 7 times this value. (Applies for each sim)")]
	private static float kCareerBonusPerLevel = 1f;

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus multiplier per skill level. i.e. level 7 would be 7 times this value. (Applies for each sim)")]
	private static float kSkillBonusPerLevel = 0.5f;

	[TunableComment("Range: positive float Description: Bonus to attraction score when both sims have the same occult type.")]
	[Tunable]
	private static float kBonusForMatchingOccult = 15f;

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus multiplier per Celebrity level. i.e. level 7 would be 7 times this value. (Applies for each sim)")]
	private static float kCelebrityBonusPerLevel = 2f;

	[TunableComment("Range: positive float Description: Bonus for matching zodiac signs.")]
	[Tunable]
	private static float kMatchingSignsBonus = 20f;

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus for having a buff in the bonus list (this is per sim, so if both sims have it, it gets applied twice)")]
	private static BuffNames[] kPositiveBuffList = new BuffNames[2]
	{
		BuffNames.Suntanned,
		BuffNames.Attractive
	};

	[Tunable]
	[TunableComment("Range: positive float Description: Penalty for having a buff in the bonus list (this is per sim, so if both sims have it, it gets applied twice)")]
	private static BuffNames[] kNegativeBuffList = new BuffNames[1] { BuffNames.GarlicBreath };

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus/Penalty for having a buff in the bonus list (this is per sim, so if both sims have it, it gets applied twice)")]
	private static float kPerBuffModifier = 10f;

	[TunableComment("Range: positive float Description: Multiplier to LTR gains for attracted sims.")]
	[Tunable]
	public static float kAttractedLTRChangeMultiplier = 1.5f;

	[Tunable]
	[TunableComment("Range: positive float Description: AttractionScore threshold for these two sims being considered attracted to one another.")]
	public static float kAttractionThreshold = 70f;

	[Tunable]
	[TunableComment("Range: positive float Description: Multiplier to LTR gains for attracted sims.")]
	public static float kAttractedRomanticSocialChanceMultiplier = 1.3f;

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus added to the relationship's liking value when calculating the suitability of a romantic social.")]
	public static float kLikingBonusForAttractedSimsInRomanticSocials = 20f;

	[Tunable]
	[TunableComment("Range: positive ints Description: Thresholds for [low,med,high] attraction based on family funds.")]
	public static int[] kAttractedMoneyAmounts = new int[3] { 20000, 70000, 200000 };

	[Tunable]
	[TunableComment("Range: positive float Description: Bonuses for having a certain amount of family funds, determined by kAttractedMoneyAmounts.")]
	public static float[] kAttractedMoneyBonuses = new float[3] { 5f, 10f, 20f };

	[Tunable]
	[TunableComment("Range: positive float Description: Bonus for having the Attractive lifetime reward from base game.")]
	public static float kAttractionLifetimeRewardBonus = 40f;

	public readonly SimDescription SimDescriptionA;

	public readonly SimDescription SimDescriptionB;

	public readonly bool IsPetRel;

	private bool mIsGenieWishRelationship;

	public WeddingAnniversary WeddingAnniversary;

	private SimDescription mProposerDesc;

	private InformationLearnedAboutSim mWhatBHasLearnedAboutA;

	private InformationLearnedAboutSim mWhatAHasLearnedAboutB;

	private ShortTermContext mSTC;

	private LongTermRelationship mLTR;

	private DateAndTime mWhenLastTalked;

	public DateAndTime mWhenAllowedToStayOverSimA;

	public DateAndTime mWhenAllowedToStayOverSimB;

	public PreviousRelationship mPreviousRelationship;

	private bool mMarriedInGame;

	private DateAndTime mWhenStartedBeingZero = new DateAndTime(0L);

	public DateAndTime WhenLastGreeted = new DateAndTime(0L);

	public DateAndTime WhenLastTriedToDispelRumor = new DateAndTime(0L);

	public DateAndTime WhenLastTriedToAskAutograph = new DateAndTime(0L);

	public DateAndTime WhenLastHadBadDate = new DateAndTime(0L);

	public DateAndTime[] mSnubStartTime = new DateAndTime[2];

	public bool[] mHasGivenSnubTNS = new bool[2];

	internal RomanceVisibilityState RomanceVisibilityState;

	public List<ulong> SimsNeedingThankyouLetters;

	public bool HasSavedFromDeath;

	public float AttractionScore = float.PositiveInfinity;

	public AttractionNPCBehaviorController AttractionNPCController;

	public bool Roommates;

	public uint NumberOfDates;

	public int LastDayFlirty = -1;

	private PairedListDictionary<string, List<DateAndTime>> mSocialActionMemory;

	[PersistableStatic]
	public static Dictionary<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationships = new Dictionary<SimDescription, Dictionary<SimDescription, Relationship>>();

	public SimDescription ProposerDesc
	{
		get
		{
			return mProposerDesc;
		}
		set
		{
			mProposerDesc = value;
		}
	}

	public ShortTermContext STC => mSTC;

	public ShortTermContextTypes CurrentSTC
	{
		get
		{
			if (mSTC != null)
			{
				return mSTC.CurrentSTC;
			}
			return ShortTermContextTypes.Ok;
		}
	}

	public LongTermRelationship LTR => mLTR;

	public DateAndTime WhenLastTalked
	{
		get
		{
			return mWhenLastTalked;
		}
		set
		{
			mWhenLastTalked = value;
		}
	}

	public PreviousRelationship PreviousRelationshipAttributes => mPreviousRelationship;

	public bool MarriedInGame => mMarriedInGame;

	public LongTermRelationshipTypes CurrentLTR
	{
		get
		{
			if (LTR != null)
			{
				return LTR.CurrentLTR;
			}
			return LongTermRelationshipTypes.Undefined;
		}
	}

	public float CurrentLTRLiking
	{
		get
		{
			if (LTR != null)
			{
				return LTR.Liking;
			}
			return 0f;
		}
	}

	public bool AreAttracted
	{
		get
		{
			if (AttractionScore != float.PositiveInfinity)
			{
				return AttractionScore >= kAttractionThreshold;
			}
			return false;
		}
	}

	public float RomanceVisibilityPoints
	{
		get
		{
			if (RomanceVisibilityState == null)
			{
				return 0f;
			}
			return RomanceVisibilityState.Points;
		}
	}

	public bool IsPetRelationship => IsPetRel;

	public bool IsPetToPetRelationship
	{
		get
		{
			if (SimDescriptionA.IsPet)
			{
				return SimDescriptionB.IsPet;
			}
			return false;
		}
	}

	public bool IsPetToHumanRelationship
	{
		get
		{
			if (IsPetRelationship)
			{
				return !IsPetToPetRelationship;
			}
			return false;
		}
	}

	public static LongTermRelationshipTypes GetLtrEnumValue(string ltr)
	{
		if (string.IsNullOrEmpty(ltr))
		{
			return LongTermRelationshipTypes.Undefined;
		}
		switch (ltr)
		{
		case "All":
			return LongTermRelationshipTypes.All;
		case "Stranger":
			return LongTermRelationshipTypes.Stranger;
		case "Acquaintance":
			return LongTermRelationshipTypes.Acquaintance;
		case "Disliked":
			return LongTermRelationshipTypes.Disliked;
		case "DistantFriend":
		case "Distant Friend":
			return LongTermRelationshipTypes.DistantFriend;
		case "Date":
		case "Friend":
			return LongTermRelationshipTypes.Friend;
		case "GoodFriend":
		case "Good Friend":
			return LongTermRelationshipTypes.GoodFriend;
		case "BestFriend":
		case "Best Friend":
			return LongTermRelationshipTypes.BestFriend;
		case "OldFriend":
		case "Old Friend":
			return LongTermRelationshipTypes.OldFriend;
		case "BestFriendsForever":
		case "Best Friends Forever":
			return LongTermRelationshipTypes.BestFriendsForever;
		case "PetRomanticInterest":
		case "RomanticInterest":
		case "Romantic Interest":
			return LongTermRelationshipTypes.RomanticInterest;
		case "ExSpouse":
		case "Ex Spouse":
			return LongTermRelationshipTypes.ExSpouse;
		case "Ex":
			return LongTermRelationshipTypes.Ex;
		case "Enemy":
			return LongTermRelationshipTypes.Enemy;
		case "OldEnemies":
		case "Old Enemies":
			return LongTermRelationshipTypes.OldEnemies;
		case "Partner":
			return LongTermRelationshipTypes.Partner;
		case "Fiancee":
			return LongTermRelationshipTypes.Fiancee;
		case "Spouse":
			return LongTermRelationshipTypes.Spouse;
		case "Default":
			return LongTermRelationshipTypes.Default;
		default:
			return LongTermRelationshipTypes.Undefined;
		}
	}

	public static CommodityTypes GetCommodityEnumValue(string commodity)
	{
		if (string.IsNullOrEmpty(commodity))
		{
			return CommodityTypes.Undefined;
		}
		return commodity switch
		{
			"Neutral" => CommodityTypes.Neutral, 
			"Boring" => CommodityTypes.Boring, 
			"Creepy" => CommodityTypes.Creepy, 
			"Insulting" => CommodityTypes.Insulting, 
			"Friendly" => CommodityTypes.Friendly, 
			"Funny" => CommodityTypes.Funny, 
			"Amorous" => CommodityTypes.Amorous, 
			"Awkward" => CommodityTypes.Awkward, 
			"Steamed" => CommodityTypes.Steamed, 
			_ => CommodityTypes.Undefined, 
		};
	}

	public static ShortTermContextTypes GetStcEnumValue(string stc)
	{
		if (string.IsNullOrEmpty(stc))
		{
			return ShortTermContextTypes.Undefined;
		}
		switch (stc)
		{
		case "Undefined":
			return ShortTermContextTypes.Undefined;
		case "Dull":
			return ShortTermContextTypes.Dull;
		case "Drab":
			return ShortTermContextTypes.Drab;
		case "InsufferablyTedious":
		case "Insufferably Tedious":
		case "Insufferably tedious":
			return ShortTermContextTypes.InsufferablyTedious;
		case "Odd":
			return ShortTermContextTypes.Odd;
		case "Creepy":
			return ShortTermContextTypes.Creepy;
		case "Frightening":
			return ShortTermContextTypes.Frightening;
		case "VeryScary":
		case "Very Scary":
		case "Very scary":
			return ShortTermContextTypes.VeryScary;
		case "Impolite":
			return ShortTermContextTypes.Impolite;
		case "Insulting":
			return ShortTermContextTypes.Insulting;
		case "UnforgivablyRude":
		case "Unforgivably Rude":
		case "Unforgivably rude":
			return ShortTermContextTypes.UnforgivablyRude;
		case "OK":
		case "Ok":
			return ShortTermContextTypes.Ok;
		case "Friendly":
			return ShortTermContextTypes.Friendly;
		case "VeryFriendly":
		case "Very Friendly":
		case "Very friendly":
			return ShortTermContextTypes.VeryFriendly;
		case "Amusing":
			return ShortTermContextTypes.Amusing;
		case "Funny":
			return ShortTermContextTypes.Funny;
		case "Hilarious":
			return ShortTermContextTypes.Hilarious;
		case "Flirty":
			return ShortTermContextTypes.Flirty;
		case "Seductive":
			return ShortTermContextTypes.Seductive;
		case "Hot":
			return ShortTermContextTypes.Hot;
		case "Awkward":
			return ShortTermContextTypes.Awkward;
		case "VeryAwkward":
		case "Very Awkward":
		case "Very awkward":
			return ShortTermContextTypes.VeryAwkward;
		case "Steamed":
			return ShortTermContextTypes.Steamed;
		default:
			return ShortTermContextTypes.Undefined;
		}
	}

	private static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Socializing/Relationship:" + name, parameters);
	}

	public Relationship(SimDescription simDescriptionA, SimDescription simDescriptionB)
	{
		SimDescriptionA = simDescriptionA;
		SimDescriptionB = simDescriptionB;
		mSTC = new ShortTermContext(simDescriptionA, simDescriptionB);
		mLTR = new LongTermRelationship(this);
		if (simDescriptionA.CreatedSim != null)
		{
			simDescriptionA.CreatedSim.SocialComponent.AddRelationship(this);
		}
		if (simDescriptionB.CreatedSim != null)
		{
			simDescriptionB.CreatedSim.SocialComponent.AddRelationship(this);
		}
		mWhatBHasLearnedAboutA = new InformationLearnedAboutSim(simDescriptionB, this);
		mWhatAHasLearnedAboutB = new InformationLearnedAboutSim(simDescriptionA, this);
		if (simDescriptionA.CreatedSim != null && simDescriptionB.CreatedSim != null && (Occupation.HaveCoworkerRelation(simDescriptionA.CreatedSim, simDescriptionB.CreatedSim) || Occupation.HaveBossRelation(simDescriptionA.CreatedSim, simDescriptionB.CreatedSim)))
		{
			mWhatBHasLearnedAboutA.CareerKnown = true;
			mWhatAHasLearnedAboutB.CareerKnown = true;
		}
		if (HasInteractionBitSet(LongTermRelationship.InteractionBits.CelebrityImpressed))
		{
			mWhatBHasLearnedAboutA.KnowsCelebrityLevel = true;
			mWhatAHasLearnedAboutB.KnowsCelebrityLevel = true;
		}
		if (Household.RoommateManager != null)
		{
			Roommates = Household.RoommateManager.IsNPCRoommate(simDescriptionA) || Household.RoommateManager.IsNPCRoommate(simDescriptionB);
		}
		else
		{
			Roommates = false;
		}
		IsPetRel = !simDescriptionA.IsHuman || !simDescriptionB.IsHuman;
		mPreviousRelationship = new PreviousRelationship(positiveSocial: true, ShortTermContextTypes.Ok, 0f, 0f, LongTermRelationship.InteractionBits.None);
		mLTR.UpdateLTR();
	}

	private Relationship()
	{
	}

	public void UpdateLearnedInfoForBoss()
	{
		if ((SimDescriptionA.CareerManager.Occupation != null && SimDescriptionA.CareerManager.Occupation.Boss == SimDescriptionB) || (SimDescriptionB.CareerManager.Occupation != null && SimDescriptionB.CareerManager.Occupation.Boss == SimDescriptionA))
		{
			mWhatAHasLearnedAboutB.CareerKnown = true;
			mWhatBHasLearnedAboutA.CareerKnown = true;
		}
	}

	public Sim GetOtherSim(Sim s)
	{
		Sim createdSim = SimDescriptionA.CreatedSim;
		Sim createdSim2 = SimDescriptionB.CreatedSim;
		if (createdSim == s)
		{
			return createdSim2;
		}
		if (createdSim2 == s)
		{
			return createdSim;
		}
		return null;
	}

	public SimDescription GetOtherSimDescription(SimDescription d)
	{
		if (SimDescriptionA == d)
		{
			return SimDescriptionB;
		}
		return SimDescriptionA;
	}

	public SimDescription GetOtherSimDescription(ulong simDescriptionId)
	{
		if (SimDescriptionA.SimDescriptionId == simDescriptionId)
		{
			return SimDescriptionB;
		}
		return SimDescriptionA;
	}

	public ulong GetOtherSimDescriptionId(IMiniSimDescription d)
	{
		return GetOtherSimDescription(d.SimDescriptionId).SimDescriptionId;
	}

	public void UpdateSocializingUI()
	{
		Sim createdSim = SimDescriptionA.CreatedSim;
		Sim createdSim2 = SimDescriptionB.CreatedSim;
		createdSim?.SocialComponent.UpdateSocializingUI();
		createdSim2?.SocialComponent.UpdateSocializingUI();
	}

	public bool EitherSimIsPlayerSim()
	{
		Sim createdSim = SimDescriptionA.CreatedSim;
		Sim createdSim2 = SimDescriptionB.CreatedSim;
		if (createdSim == null || !createdSim.IsActiveSim)
		{
			return createdSim2?.IsActiveSim ?? false;
		}
		return true;
	}

	public Sim GetASelectableSimIfAny()
	{
		Sim createdSim = SimDescriptionA.CreatedSim;
		if (createdSim != null && createdSim.IsSelectable)
		{
			return createdSim;
		}
		createdSim = SimDescriptionB.CreatedSim;
		if (createdSim != null && createdSim.IsSelectable)
		{
			return createdSim;
		}
		return null;
	}

	public bool AreFriendsOrRomantic()
	{
		if (!AreFriends())
		{
			return AreRomantic();
		}
		return true;
	}

	public bool AreFriends()
	{
		return LTRData.Get(LTR.CurrentLTR).IsFriendly;
	}

	public bool AreEnemies()
	{
		return LTRData.Get(LTR.CurrentLTR).IsEnemy;
	}

	public bool AreRomantic()
	{
		if (RomanceVisibilityState != null)
		{
			return RomanceVisibilityState.IsActive;
		}
		return false;
	}

	public bool WasRomantic()
	{
		if (RomanceVisibilityState != null)
		{
			return !RomanceVisibilityState.IsActive;
		}
		return false;
	}

	public float GetCareerRating()
	{
		return mLTR.Liking;
	}

	public float GetVisitorPriveleges()
	{
		return LTRData.Get(mLTR.CurrentLTR).VisitorPriveleges;
	}

	public void UpdateKnown()
	{
		bool flag = (mLTR.LTRInteractionBits & LongTermRelationship.InteractionBits.HasMet) == 0;
		mLTR.AddInteractionBit(LongTermRelationship.InteractionBits.HasMet);
		if (flag)
		{
			Sim createdSim = SimDescriptionA.CreatedSim;
			if (createdSim != null)
			{
				EventTracker.SendEvent(new SimDescriptionTargetEvent(EventTypeId.kMetSim, createdSim, SimDescriptionB));
			}
			Sim createdSim2 = SimDescriptionB.CreatedSim;
			if (createdSim2 != null)
			{
				EventTracker.SendEvent(new SimDescriptionTargetEvent(EventTypeId.kMetSim, createdSim2, SimDescriptionA));
			}
		}
	}

	public void ForceChangeState(LongTermRelationshipTypes ltr)
	{
		MakeAcquaintances();
		mLTR.ForceChangeState(ltr);
	}

	public void MakeAcquaintances()
	{
		if ((mLTR.LTRInteractionBits & LongTermRelationship.InteractionBits.HasMet) != 0)
		{
			return;
		}
		UpdateKnown();
		Sim createdSim = SimDescriptionA.CreatedSim;
		Sim createdSim2 = SimDescriptionB.CreatedSim;
		if (createdSim != null && createdSim2 != null)
		{
			Lot lotHome = createdSim.LotHome;
			Lot lotHome2 = createdSim2.LotHome;
			if (lotHome != lotHome2)
			{
				createdSim.Autonomy.AddLotKnownAbout(lotHome2);
				createdSim2.Autonomy.AddLotKnownAbout(lotHome);
			}
			AddMapTags(createdSim, createdSim2);
		}
	}

	public InformationLearnedAboutSim InformationAbout(Sim target)
	{
		if (target.SimDescription == SimDescriptionA)
		{
			return mWhatBHasLearnedAboutA;
		}
		return mWhatAHasLearnedAboutB;
	}

	public InformationLearnedAboutSim InformationAbout(SimDescription targetDesc)
	{
		if (targetDesc == SimDescriptionA)
		{
			return mWhatBHasLearnedAboutA;
		}
		return mWhatAHasLearnedAboutB;
	}

	public bool ConsiderLearningAboutTargetSim(Sim sim, Sim targetSim)
	{
		InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(targetSim);
		bool flag = false;
		if (sim.HasTrait(TraitNames.Observant) && !informationLearnedAboutSim.HasBeenObserved)
		{
			informationLearnedAboutSim.LearnXTraits(sim, targetSim, TraitTuning.ObservantNumTraitsToLearn);
		}
		if (!informationLearnedAboutSim.PartnerKnown && targetSim.SimDescription.TeenOrAbove && RandomUtil.CoinFlip())
		{
			informationLearnedAboutSim.PartnerKnown = true;
			return true;
		}
		return informationLearnedAboutSim.LearnRandomTrait(sim.SimDescription, targetSim.SimDescription, 100, playAnimations: false, shouldShowTNS: true);
	}

	public bool CanLearnAnythingAboutTargetSim(SimDescription targetSim)
	{
		InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(targetSim);
		if (((!GameUtils.IsInstalled(ProductVersion.EP4) && !GameUtils.IsInstalled(ProductVersion.EP9)) || informationLearnedAboutSim.AlmaMaterKnown) && informationLearnedAboutSim.CareerKnown && informationLearnedAboutSim.PartnerKnown && (targetSim.IsEP11Bot || informationLearnedAboutSim.SignKnown) && (informationLearnedAboutSim.IsRichKnown || !targetSim.IsRich) && !informationLearnedAboutSim.CanSimLearnAnyMoreTraits(targetSim) && (!GameUtils.IsInstalled(ProductVersion.EP9) || informationLearnedAboutSim.KnowsAllDegrees(targetSim)))
		{
			return false;
		}
		return true;
	}

	public bool LearnAnythingAboutTargetSim(SimDescription sim, SimDescription targetSim)
	{
		InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(targetSim);
		List<LearnableInformationType> list = new List<LearnableInformationType>();
		if ((GameUtils.IsInstalled(ProductVersion.EP4) || GameUtils.IsInstalled(ProductVersion.EP9)) && !informationLearnedAboutSim.AlmaMaterKnown)
		{
			list.Add(LearnableInformationType.AlmaMater);
		}
		if (!informationLearnedAboutSim.CareerKnown)
		{
			list.Add(LearnableInformationType.Career);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP9) && !informationLearnedAboutSim.KnowsAllDegrees(targetSim))
		{
			list.Add(LearnableInformationType.Degrees);
		}
		if (!informationLearnedAboutSim.PartnerKnown)
		{
			list.Add(LearnableInformationType.Relationships);
		}
		if (!targetSim.IsEP11Bot && !informationLearnedAboutSim.SignKnown)
		{
			list.Add(LearnableInformationType.Sign);
		}
		if (informationLearnedAboutSim.CanSimLearnAnyMoreTraits(targetSim))
		{
			list.Add(LearnableInformationType.Traits);
		}
		if (!informationLearnedAboutSim.IsRichKnown && targetSim.IsRich)
		{
			list.Add(LearnableInformationType.Wealth);
		}
		if (list.Count > 0)
		{
			switch (RandomUtil.GetRandomObjectFromList(list))
			{
			case LearnableInformationType.AlmaMater:
				informationLearnedAboutSim.AlmaMaterKnown = true;
				break;
			case LearnableInformationType.Career:
				informationLearnedAboutSim.CareerKnown = true;
				break;
			case LearnableInformationType.CelebrityLevel:
				informationLearnedAboutSim.KnowsCelebrityLevel = true;
				break;
			case LearnableInformationType.Degrees:
				informationLearnedAboutSim.LearnAboutRandomDegree(targetSim);
				break;
			case LearnableInformationType.Relationships:
				informationLearnedAboutSim.PartnerKnown = true;
				break;
			case LearnableInformationType.Sign:
				informationLearnedAboutSim.SignKnown = true;
				break;
			case LearnableInformationType.Traits:
				informationLearnedAboutSim.LearnRandomTrait(sim, targetSim, 100, playAnimations: false, shouldShowTNS: true);
				break;
			case LearnableInformationType.Wealth:
				informationLearnedAboutSim.IsRichKnown = true;
				break;
			}
			return true;
		}
		return false;
	}

	public void ConsiderLearningAboutTargetSim(Sim sim, Sim targetSim, SocialRule bestEffect)
	{
		InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(targetSim);
		if (!sim.IsActiveSim)
		{
			return;
		}
		if (sim.HasTrait(TraitNames.Observant) && !informationLearnedAboutSim.HasBeenObserved)
		{
			informationLearnedAboutSim.LearnXTraits(sim, targetSim, TraitTuning.ObservantNumTraitsToLearn);
		}
		if (bestEffect.LHS.TargetMood != -101 && bestEffect.LHS.TargetMood < 0)
		{
			string titleText = LocalizeString("Mood", targetSim);
			StyledNotification.Format format = new StyledNotification.Format(titleText, ObjectGuid.InvalidObjectGuid, targetSim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
			StyledNotification.Show(format);
		}
		if (bestEffect.LHS.Partner == MaybeBool.True)
		{
			if (!informationLearnedAboutSim.PartnerKnown)
			{
				string titleText2 = LocalizeString("LearnedPartnerText", sim, targetSim);
				StyledNotification.Format format2 = new StyledNotification.Format(titleText2, ObjectGuid.InvalidObjectGuid, targetSim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format2);
				informationLearnedAboutSim.PartnerKnown = true;
			}
		}
		else if (bestEffect.LHS.TargetTraits != null)
		{
			foreach (Pair<TraitNames, bool> targetTrait in bestEffect.LHS.TargetTraits)
			{
				TraitNames first = targetTrait.First;
				if (targetTrait.Second && targetSim.TraitManager.HasElement(first) && !informationLearnedAboutSim.KnowsTrait(first))
				{
					informationLearnedAboutSim.LearnTrait(first, sim.SimDescription, targetSim.SimDescription);
					break;
				}
			}
		}
		else if (bestEffect.LHS.TargetIncreasedEffectiveness != SocialManager.SocialEffectiveness.None)
		{
			foreach (Trait item in targetSim.TraitManager.List)
			{
				if (item.IncreasedEffectiveness != null && item.IncreasedEffectiveness.Contains(bestEffect.LHS.TargetIncreasedEffectiveness) && !informationLearnedAboutSim.KnowsTrait(item.Guid))
				{
					informationLearnedAboutSim.LearnTrait(item.Guid, sim.SimDescription, targetSim.SimDescription);
					break;
				}
			}
		}
		else if (bestEffect.LHS.TargetReducedEffectiveness != SocialManager.SocialEffectiveness.None)
		{
			foreach (Trait item2 in targetSim.TraitManager.List)
			{
				if (item2.ReducedEffectiveness != null && item2.ReducedEffectiveness.Contains(bestEffect.LHS.TargetReducedEffectiveness) && !informationLearnedAboutSim.KnowsTrait(item2.Guid))
				{
					informationLearnedAboutSim.LearnTrait(item2.Guid, sim.SimDescription, targetSim.SimDescription);
					break;
				}
			}
		}
		else if (bestEffect.RHS.LearnRandomTrait && sim.IsActiveSim && !informationLearnedAboutSim.ConsiderLearningWhetherSimIsRich(sim.SimDescription, targetSim.SimDescription, bestEffect.RHS.IntimacyLevel))
		{
			informationLearnedAboutSim.ConsiderLearningRandomTrait(sim.SimDescription, targetSim.SimDescription, bestEffect.RHS.IntimacyLevel);
		}
		List<TraitNames> actorTraitsLearned = bestEffect.RHS.ActorTraitsLearned;
		if (actorTraitsLearned != null && actorTraitsLearned.Count > 0)
		{
			InformationAbout(sim);
			foreach (TraitNames item3 in actorTraitsLearned)
			{
				if (sim.TraitManager.HasElement(item3))
				{
					informationLearnedAboutSim.LearnTrait(item3, targetSim.SimDescription, sim.SimDescription);
				}
			}
		}
		actorTraitsLearned = bestEffect.RHS.TargetTraitsLearned;
		if (actorTraitsLearned == null || actorTraitsLearned.Count <= 0)
		{
			return;
		}
		foreach (TraitNames item4 in actorTraitsLearned)
		{
			if (targetSim.TraitManager.HasElement(item4))
			{
				informationLearnedAboutSim.LearnTrait(item4, sim.SimDescription, targetSim.SimDescription);
			}
		}
	}

	public void ConsiderLearningAboutTargetSim(Sim sim, Sim targetSim, int intimacyLevel)
	{
		InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(targetSim);
		if (sim.IsActiveSim && !informationLearnedAboutSim.ConsiderLearningRandomTrait(sim.SimDescription, targetSim.SimDescription, intimacyLevel) && !informationLearnedAboutSim.PartnerKnown && targetSim.SimDescription.TeenOrAbove)
		{
			if (targetSim.Partner != null)
			{
				string titleText = LocalizeString("LearnedPartnerText", sim, targetSim);
				StyledNotification.Format format = new StyledNotification.Format(titleText, ObjectGuid.InvalidObjectGuid, targetSim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
				informationLearnedAboutSim.PartnerKnown = true;
			}
			else
			{
				informationLearnedAboutSim.PartnerKnown = true;
			}
		}
	}

	public override string ToString()
	{
		return "<" + SimDescriptionA.ToString() + ", " + SimDescriptionB.ToString() + ">";
	}

	public void UpdateSTCAndLTR(Sim sim, Sim targetSim, CommodityTypes commodity, float amount)
	{
		mSTC.Update(sim, targetSim, commodity, amount);
		mLTR.UpdateLikingFromSTC(mSTC.CurrentSTC, 1f);
		WhenLastTalked = SimClock.CurrentTime();
	}

	public void UpdateSTCFromOutsideConversation(SimDescription perceivedSim, SimDescription perceivingSim, CommodityTypes commodity, float amount)
	{
		mSTC.Update(perceivedSim, perceivingSim, commodity, amount);
		WhenLastTalked = SimClock.CurrentTime();
	}

	public void UpdateSTCFromOutsideConversation(Sim perceivedSim, Sim perceivingSim, CommodityTypes commodity, float amount)
	{
		UpdateSTCFromOutsideConversation(perceivedSim.SimDescription, perceivingSim.SimDescription, commodity, amount);
	}

	public float GetMoodThresholdToAcceptRequest(Sim requestee)
	{
		float moodThresholdForAcceptRequest = STCData.Get(STC.CurrentSTC).MoodThresholdForAcceptRequest;
		float moodThresholdForAcceptRequest2 = LTRData.Get(LTR.CurrentLTR).MoodThresholdForAcceptRequest;
		float num = requestee.SocialComponent.MoodThresholdBasedOnNumFavorsAlreadyRequested();
		return moodThresholdForAcceptRequest + moodThresholdForAcceptRequest2 + num;
	}

	public static void ValidateRelationships(SimDescription d)
	{
		IEnumerable<Relationship> enumerable = Get(d);
		foreach (Relationship item in enumerable)
		{
			SimDescription simDescriptionA = item.SimDescriptionA;
			SimDescription simDescriptionB = item.SimDescriptionB;
			if (!simDescriptionA.IsValidDescription || !simDescriptionB.IsValidDescription)
			{
				string text = "Trying to get a relationship where one Sim is Invalid. Sims:";
				text = text + "\n" + simDescriptionA.FullName;
				text = ((!simDescriptionA.IsValidDescription) ? (text + ": (Invalid)") : (text + ": (Valid)"));
				text = text + "\n" + simDescriptionB.FullName;
				if (simDescriptionB.IsValidDescription)
				{
					text += ": (Valid)";
				}
				else
				{
					text += ": (Invalid)";
				}
			}
		}
	}

	public List<TraitNames> KnownTraits(IMiniSimDescription s)
	{
		SimDescription otherSimDescription = GetOtherSimDescription(s.SimDescriptionId);
		if (otherSimDescription != null)
		{
			InformationLearnedAboutSim informationLearnedAboutSim = InformationAbout(otherSimDescription);
			if (informationLearnedAboutSim != null)
			{
				return new List<TraitNames>(informationLearnedAboutSim.Traits);
			}
		}
		return new List<TraitNames>();
	}

	public bool HasInteractionBitSet(LongTermRelationship.InteractionBits bit)
	{
		if (LTR != null)
		{
			return LTR.HasInteractionBit(bit);
		}
		return false;
	}

	public void GenieWishForLove()
	{
		mIsGenieWishRelationship = true;
		if (mLTR.CurrentLTR != LongTermRelationshipTypes.Spouse && mLTR.CurrentLTR != LongTermRelationshipTypes.Fiancee && mLTR.CurrentLTR != LongTermRelationshipTypes.Partner)
		{
			ForceChangeState(LongTermRelationshipTypes.RomanticInterest);
		}
		LTR.SetLiking(100f);
	}

	[LoadField("mProposer")]
	private void LoadFieldHiddenFlags(Sim proposer)
	{
		if (proposer != null)
		{
			SimDescription simDescription = proposer.SimDescription;
			if (simDescription != mProposerDesc && (simDescription == SimDescriptionA || simDescription == SimDescriptionB))
			{
				ProposerDesc = simDescription;
			}
		}
	}

	public static DateAndTime GetWhenLastTalked(Sim a, Sim b)
	{
		return Get(a, b, createIfNone: false)?.WhenLastTalked ?? (SimClock.CurrentTime() - new DateAndTime(48, 0, 0));
	}

	public void SetMarriedInGame()
	{
		mMarriedInGame = true;
	}

	public static bool AreStrangers(Sim simA, Sim simB)
	{
		return AreStrangers(simA.SimDescription, simB.SimDescription);
	}

	public static bool AreStrangers(SimDescription simA, SimDescription simB)
	{
		Relationship relationship = Get(simA, simB, createIfNone: false);
		if (relationship != null)
		{
			return relationship.LTR.CurrentLTR == LongTermRelationshipTypes.Stranger;
		}
		return true;
	}

	public static bool AreAcquaintedOrBetter(Sim simA, Sim simB)
	{
		Relationship relationship = Get(simA, simB, createIfNone: false);
		if (relationship != null && !relationship.AreEnemies())
		{
			return relationship.LTR.CurrentLTR != LongTermRelationshipTypes.Stranger;
		}
		return false;
	}

	public static bool AreFianceeOrSpouse(Sim simA, Sim simB)
	{
		Relationship relationship = Get(simA, simB, createIfNone: false);
		if (relationship != null)
		{
			switch (relationship.LTR.CurrentLTR)
			{
			case LongTermRelationshipTypes.Fiancee:
			case LongTermRelationshipTypes.Spouse:
				return true;
			}
		}
		return false;
	}

	public static LongTermRelationshipTypes GetLongTermRelationship(Sim simA, Sim simB)
	{
		return GetLongTermRelationship(simA.SimDescription, simB.SimDescription);
	}

	public static LongTermRelationshipTypes GetLongTermRelationship(SimDescription simA, SimDescription simB)
	{
		return Get(simA, simB, createIfNone: false)?.LTR.CurrentLTR ?? LongTermRelationshipTypes.Stranger;
	}

	public static void LearnInfoAboutHouseholdsAndRelatives()
	{
		new List<Relationship>();
		foreach (KeyValuePair<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationship in sAllRelationships)
		{
			SimDescription key = sAllRelationship.Key;
			List<SimDescription> list = new List<SimDescription>(sAllRelationship.Value.Keys);
			foreach (SimDescription item in list)
			{
				if (key.SimDescriptionId < item.SimDescriptionId)
				{
					Relationship relationship = sAllRelationship.Value[item];
					if (relationship.SimDescriptionA.Household == relationship.SimDescriptionB.Household || relationship.SimDescriptionA.Genealogy.IsBloodRelated(relationship.SimDescriptionB.Genealogy))
					{
						LearnInfoAboutEachOther(relationship);
					}
				}
			}
		}
	}

	public static void DecayAll()
	{
		List<Relationship> list = new List<Relationship>();
		foreach (KeyValuePair<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationship in sAllRelationships)
		{
			SimDescription key = sAllRelationship.Key;
			Charisma skill = key.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
			bool flag = true;
			if (skill != null && skill.IsSuperFriendly())
			{
				flag = false;
			}
			if (key.TraitManager.HasElement(TraitNames.LongDistanceFriend))
			{
				continue;
			}
			List<SimDescription> list2 = new List<SimDescription>(sAllRelationship.Value.Keys);
			foreach (SimDescription item in list2)
			{
				if (key.SimDescriptionId >= item.SimDescriptionId)
				{
					continue;
				}
				Relationship relationship = sAllRelationship.Value[item];
				if (relationship.SimDescriptionA.Household == relationship.SimDescriptionB.Household || relationship.SimDescriptionA.Genealogy.IsBloodRelated(relationship.SimDescriptionB.Genealogy))
				{
					LearnInfoAboutEachOther(relationship);
				}
				if (relationship.mIsGenieWishRelationship || item.TraitManager.HasElement(TraitNames.LongDistanceFriend) || item.IsEnrolledInBoardingSchool())
				{
					continue;
				}
				relationship.RomanceVisibilityState?.DecayVisibility();
				if (SimClock.ElapsedTime(TimeUnit.Hours, relationship.LTR.WhenStateStarted) < SocialComponent.MinHoursToHoldRelationshipState)
				{
					continue;
				}
				LTRData lTRData = LTRData.Get(relationship.LTR.CurrentLTR);
				if (lTRData.IsFriendly)
				{
					if (!flag)
					{
						continue;
					}
					Charisma skill2 = item.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
					if (skill2 != null && skill2.IsSuperFriendly())
					{
						continue;
					}
				}
				STCData sTCData = STCData.Get(relationship.STC.CurrentSTC);
				float num = 1f;
				bool flag2 = relationship.SimDescriptionA.CreatedSim == null || relationship.SimDescriptionA.CreatedSim.IsNPC;
				bool flag3 = relationship.SimDescriptionB.CreatedSim == null || relationship.SimDescriptionB.CreatedSim.IsNPC;
				if (flag2 && flag3)
				{
					num = SocialComponent.NPCRelationshipDecayMultiplier;
				}
				if (relationship.LTR.Liking > 0f)
				{
					float num2 = sTCData.LTRDecayFromAbove + lTRData.LTRDecayFromAbove;
					num2 *= num;
					float liking = relationship.LTR.Liking;
					relationship.LTR.UpdateLiking(num2);
					if (relationship.LTR.Liking < 0f)
					{
						relationship.LTR.SetLiking(0f);
					}
					relationship.mWhenStartedBeingZero.Ticks = 0L;
					float num3 = LTRData.Get(LongTermRelationshipTypes.Friend).Liking;
					if (!relationship.IsPetRel && relationship.LTR.Liking < num3 && liking >= num3)
					{
						relationship.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.DistantFriends);
					}
				}
				else if (relationship.LTR.Liking < 0f)
				{
					float num4 = sTCData.LTRDecayFromBelow + lTRData.LTRDecayFromBelow;
					num4 *= num;
					relationship.LTR.UpdateLiking(num4);
					if (relationship.LTR.Liking > 0f)
					{
						relationship.LTR.SetLiking(0f);
					}
					relationship.mWhenStartedBeingZero.Ticks = 0L;
				}
				relationship.STC.DecayCurrentCommodityValue(SocialComponent.kSTCDecayRateMultiplier);
				if (!(Math.Abs(relationship.LTR.Liking) < 1E-05f) || !relationship.CanRelationshipDecayAway())
				{
					continue;
				}
				if (relationship.mWhenStartedBeingZero.Ticks == 0)
				{
					relationship.mWhenStartedBeingZero = SimClock.CurrentTime();
					continue;
				}
				float num5 = SimClock.ElapsedTime(TimeUnit.Days, relationship.mWhenStartedBeingZero);
				if (num5 >= SocialComponent.NumDaysAfterWhichZeroRelationshipIsDropped)
				{
					list.Add(relationship);
				}
			}
		}
		foreach (Relationship item2 in list)
		{
			sAllRelationships[item2.SimDescriptionA].Remove(item2.SimDescriptionB);
			sAllRelationships[item2.SimDescriptionB].Remove(item2.SimDescriptionA);
		}
	}

	public static void LearnInfoAboutEachOther(Relationship r)
	{
		bool sSuppressTNS = InformationLearnedAboutSim.sSuppressTNS;
		InformationLearnedAboutSim.sSuppressTNS = true;
		InformationLearnedAboutSim informationLearnedAboutSim = r.InformationAbout(r.SimDescriptionA);
		informationLearnedAboutSim.LearnInfoAboutHouseholdMember(r.SimDescriptionB, r.SimDescriptionA, suppressTNS: true);
		InformationLearnedAboutSim informationLearnedAboutSim2 = r.InformationAbout(r.SimDescriptionB);
		informationLearnedAboutSim2.LearnInfoAboutHouseholdMember(r.SimDescriptionA, r.SimDescriptionB, suppressTNS: true);
		InformationLearnedAboutSim.sSuppressTNS = sSuppressTNS;
	}

	private bool CanRelationshipDecayAway()
	{
		switch (LTR.CurrentLTR)
		{
		case LongTermRelationshipTypes.Stranger:
		case LongTermRelationshipTypes.Acquaintance:
			if (SimDescriptionA.Household != SimDescriptionB.Household && !SimDescriptionA.Genealogy.IsBloodRelated(SimDescriptionB.Genealogy) && !Occupation.HaveWorkingRelation(SimDescriptionA, SimDescriptionB))
			{
				return true;
			}
			break;
		}
		return false;
	}

	public static ShortTermContext GetSTC(Sim a, Sim b)
	{
		Relationship relationship = Get(a, b, createIfNone: true);
		return relationship.mSTC;
	}

	public static IEnumerable<Relationship> Get(Sim x)
	{
		return Get(x.SimDescription);
	}

	public static IEnumerable<Relationship> Get(SimDescription d)
	{
		if (!sAllRelationships.ContainsKey(d))
		{
			sAllRelationships[d] = new Dictionary<SimDescription, Relationship>();
		}
		return sAllRelationships[d]?.Values;
	}

	public static Relationship Get(Sim s1, Sim s2, bool createIfNone)
	{
		return Get(s1.SimDescription, s2.SimDescription, createIfNone, checkForAttraction: true);
	}

	public static Relationship Get(Sim s1, Sim s2, bool createIfNone, bool checkForAttraction)
	{
		return Get(s1.SimDescription, s2.SimDescription, createIfNone, checkForAttraction);
	}

	public static Relationship Get(SimDescription x, SimDescription y, bool createIfNone)
	{
		return Get(x, y, createIfNone, checkForAttraction: true);
	}

	public static Relationship Get(SimDescription x, SimDescription y, bool createIfNone, bool checkForAttraction)
	{
		if (x == null || y == null)
		{
			return null;
		}
		if (x == y)
		{
			return null;
		}
		if (!x.IsValidDescription || !y.IsValidDescription)
		{
			return null;
		}
		return GetInternal(x, y, createIfNone, checkForAttraction);
	}

	public static IEnumerable<IMiniRelationship> GetAllInAndOutOfWorld(SimDescription simDescription)
	{
		List<IMiniRelationship> list = new List<IMiniRelationship>();
		foreach (Relationship item in Get(simDescription))
		{
			list.Add(item);
		}
		MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
		if (miniSimDescription != null)
		{
			foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
			{
				MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(miniRelationship.SimDescriptionId);
				if (miniSimDescription2 != null && !miniSimDescription2.Instantiated)
				{
					list.Add(miniRelationship);
				}
			}
		}
		return list;
	}

	internal static Relationship GetUnsafely(SimDescription x, SimDescription y)
	{
		return GetInternal(x, y, createIfNone: true, checkForAttraction: false);
	}

	private static Relationship GetInternal(SimDescription x, SimDescription y, bool createIfNone, bool checkForAttraction)
	{
		Relationship value2;
		if (sAllRelationships.TryGetValue(x, out var value))
		{
			if (value.TryGetValue(y, out value2))
			{
				return value2;
			}
			if (!createIfNone)
			{
				return null;
			}
		}
		else
		{
			if (!createIfNone)
			{
				return null;
			}
			value = new Dictionary<SimDescription, Relationship>();
			sAllRelationships.Add(x, value);
		}
		if (!sAllRelationships.TryGetValue(y, out var value3))
		{
			value3 = new Dictionary<SimDescription, Relationship>();
			sAllRelationships.Add(y, value3);
		}
		value2 = new Relationship(x, y);
		if (checkForAttraction)
		{
			value2.CalculateAttractionScore();
		}
		if (x.TraitManager.HasElement(TraitNames.Attractive) || y.TraitManager.HasElement(TraitNames.Attractive))
		{
			value2.LTR.UpdateLiking(TraitTuning.AttractiveInitialRelationship);
		}
		if (x.NotOpposedToRomanceWithGender(y.Gender) && y.NotOpposedToRomanceWithGender(x.Gender))
		{
			if (x.Reputation == Reputation.Casanova || y.Reputation == Reputation.Casanova)
			{
				value2.LTR.UpdateLiking(RomanceVisibilityState.kCasanovaReputationNewRelationshipLtrLikingBoost);
			}
			else if (x.Reputation == Reputation.Slimeball || y.Reputation == Reputation.Slimeball)
			{
				value2.LTR.UpdateLiking(0f - RomanceVisibilityState.kSlimeballReputationNewRelationshipLtrLikingHit);
			}
		}
		value.Add(y, value2);
		value3.Add(x, value2);
		return value2;
	}

	public static Relationship[] GetRelationships(SimDescription s)
	{
		if (sAllRelationships.ContainsKey(s))
		{
			Dictionary<SimDescription, Relationship> dictionary = sAllRelationships[s];
			Relationship[] array = new Relationship[dictionary.Values.Count];
			dictionary.Values.CopyTo(array, 0);
			return array;
		}
		return new Relationship[0];
	}

	public static Relationship[] GetRelationships(Sim s)
	{
		return GetRelationships(s.SimDescription);
	}

	public static List<IMiniRelationship> GetMiniRelationships(SimDescription s)
	{
		List<IMiniRelationship> list = new List<IMiniRelationship>();
		Dictionary<ulong, bool> dictionary = new Dictionary<ulong, bool>();
		if (sAllRelationships.ContainsKey(s))
		{
			Dictionary<SimDescription, Relationship> dictionary2 = sAllRelationships[s];
			foreach (SimDescription key in dictionary2.Keys)
			{
				if (!dictionary.ContainsKey(key.SimDescriptionId))
				{
					dictionary.Add(key.SimDescriptionId, value: true);
				}
				if (!list.Contains(dictionary2[key]))
				{
					list.Add(dictionary2[key]);
				}
			}
		}
		MiniSimDescription miniSimDescription = MiniSimDescription.Find(s.SimDescriptionId);
		if (miniSimDescription != null)
		{
			foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
			{
				if (!dictionary.ContainsKey(miniRelationship.SimDescriptionId))
				{
					list.Add(miniRelationship);
				}
			}
		}
		return list;
	}

	public static void RemoveSimDescriptionRelationships(SimDescription x)
	{
		if (x.CreatedSim != null)
		{
			RemoveReferencesToSim(x.CreatedSim);
		}
		IEnumerable<Relationship> enumerable = Get(x);
		if (enumerable == null)
		{
			return;
		}
		foreach (Relationship item in enumerable)
		{
			SimDescription otherSimDescription = item.GetOtherSimDescription(x);
			if (x != otherSimDescription)
			{
				sAllRelationships[otherSimDescription].Remove(x);
			}
		}
		sAllRelationships.Remove(x);
	}

	public static void RemoveReferencesToSim(Sim sim)
	{
		if (!sAllRelationships.TryGetValue(sim.SimDescription, out var value))
		{
			return;
		}
		IEnumerable<Relationship> values = value.Values;
		if (values == null)
		{
			return;
		}
		foreach (Relationship item in values)
		{
			SimDescription otherSimDescription = item.GetOtherSimDescription(sim.SimDescription);
			Sim createdSim = otherSimDescription.CreatedSim;
			if (createdSim != null)
			{
				createdSim.SocialComponent.RemoveReferencesTo(sim);
				createdSim.SocialComponent.OnRemoveRelationship(item);
				if (createdSim.Conversation != null && createdSim.Conversation.ContainsSim(sim))
				{
					createdSim.Conversation.RemoveSim(sim);
				}
			}
		}
	}

	public static void AddMapTags(Sim simA, Sim simB)
	{
		if (simA == null || simA.IsPerformingAService || simB == null || simB.IsPerformingAService)
		{
			return;
		}
		MapTagManager mapTagManager = simA.MapTagManager;
		MapTagManager mapTagManager2 = simB.MapTagManager;
		Lot lotHome = simA.LotHome;
		Lot lotHome2 = simB.LotHome;
		if (mapTagManager != null && !mapTagManager.HasTag(simB))
		{
			mapTagManager.AddTag(simB);
			if (lotHome2 != null)
			{
				MapTag tag = mapTagManager.GetTag(lotHome2);
				if (tag == null)
				{
					mapTagManager.AddTag(lotHome2);
				}
				else if (tag is UnknownCelebrityLotMapTag)
				{
					mapTagManager.RemoveTag(lotHome2);
					mapTagManager.AddTag(lotHome2);
				}
			}
		}
		if (mapTagManager2 == null || mapTagManager2.HasTag(simA))
		{
			return;
		}
		mapTagManager2.AddTag(simA);
		if (lotHome != null)
		{
			MapTag tag2 = mapTagManager2.GetTag(lotHome);
			if (tag2 == null)
			{
				mapTagManager2.AddTag(lotHome);
			}
			else if (tag2 is UnknownCelebrityLotMapTag)
			{
				mapTagManager2.RemoveTag(lotHome);
				mapTagManager2.AddTag(lotHome);
			}
		}
	}

	public static ReactionTypes UpdateRelationshipForGroupTalk(SimDescription sim, SimDescription sim_2)
	{
		Relationship relationship = Get(sim, sim_2, createIfNone: true);
		if (relationship == null)
		{
			return ReactionTypes.None;
		}
		STCData.Get(relationship.STC.CurrentSTC);
		bool flag = relationship.STC.InNegativeContext;
		if (RandomUtil.RandomChance(Sim.GroupTalkPercentageChanceOfResponseFlip))
		{
			flag = !flag;
			if (flag)
			{
				STCData.Get(ShortTermContextTypes.Insulting);
			}
		}
		if (flag)
		{
			if (sim_2.CreatedSim != null)
			{
				SocialComponent.SetSocialFeedback(CommodityTypes.Boring, sim_2.CreatedSim, isPositive: false, 0, LongTermRelationshipTypes.Undefined, LongTermRelationshipTypes.Undefined);
			}
			relationship.LTR.UpdateLiking(Sim.GroupTalkLTRDecreaseInNegativeContext);
			return ReactionTypes.GroupListenReject;
		}
		if (sim_2.CreatedSim != null)
		{
			SocialComponent.SetSocialFeedback(CommodityTypes.Friendly, sim_2.CreatedSim, isPositive: true, 0, LongTermRelationshipTypes.Undefined, LongTermRelationshipTypes.Undefined);
		}
		float change = ((sim.IsEnrolledInBoardingSchool() || sim_2.IsEnrolledInBoardingSchool()) ? Sim.BoardingSchoolLTRIncreaseInPositiveContext : Sim.GroupTalkLTRIncreaseInPositiveContext);
		relationship.LTR.UpdateLiking(change);
		return ReactionTypes.GroupListenAccept;
	}

	public static void RemoveRelationship(Relationship r)
	{
		sAllRelationships[r.SimDescriptionA].Remove(r.SimDescriptionB);
		sAllRelationships[r.SimDescriptionB].Remove(r.SimDescriptionA);
	}

	public static int GetNumberOfEnemiesOf(SimDescription simA)
	{
		int num = 0;
		Relationship[] relationships = GetRelationships(simA);
		Relationship[] array = relationships;
		foreach (Relationship relationship in array)
		{
			if (relationship.AreEnemies())
			{
				num++;
			}
		}
		return num;
	}

	public static Sim GetBFFForPet(Sim pet)
	{
		foreach (Relationship item in Get(pet))
		{
			if (!item.IsPetToHumanRelationship || (item.LTR.LTRInteractionBits & LongTermRelationship.InteractionBits.BFF) == 0)
			{
				continue;
			}
			SimDescription otherSimDescription = item.GetOtherSimDescription(pet.SimDescription);
			if (otherSimDescription != null)
			{
				Sim createdSim = otherSimDescription.CreatedSim;
				if (createdSim != null)
				{
					return createdSim;
				}
			}
		}
		return null;
	}

	public static Sim GetHighestRelationshipSimForPet(Sim pet)
	{
		List<Sim> list = new List<Sim>();
		float num = -100f;
		foreach (Relationship item in Get(pet))
		{
			if (!item.IsPetToHumanRelationship)
			{
				continue;
			}
			float liking = item.LTR.Liking;
			if (!(liking >= num))
			{
				continue;
			}
			SimDescription otherSimDescription = item.GetOtherSimDescription(pet.SimDescription);
			if (otherSimDescription == null)
			{
				continue;
			}
			Sim createdSim = otherSimDescription.CreatedSim;
			if (createdSim != null)
			{
				if (liking > num)
				{
					list.Clear();
					num = liking;
				}
				list.Add(createdSim);
			}
		}
		return list.Count switch
		{
			0 => null, 
			1 => list[0], 
			_ => RandomUtil.GetRandomObjectFromList(list), 
		};
	}

	public static Sim GetBFFOrSimWithHighestLikingForPet(Sim pet)
	{
		Sim sim = GetBFFForPet(pet);
		if (sim == null)
		{
			sim = GetHighestRelationshipSimForPet(pet);
		}
		return sim;
	}

	public static void RemoveAllPetMateFlags(Sim pet)
	{
		foreach (Relationship item in Get(pet))
		{
			if (item.IsPetToPetRelationship)
			{
				item.LTR.RemoveInteractionBit(LongTermRelationship.InteractionBits.Marry);
			}
		}
	}

	public static void CheckAddHumanParentFlagOnAdoption(Sim human, Sim pet)
	{
		if (pet.SimDescription.Child)
		{
			TraitManager traitManager = human.TraitManager;
			if (traitManager.HasElement(TraitNames.AnimalLover) || (pet.IsCat && traitManager.HasElement(TraitNames.CatPerson)) || (pet.IsADogSpecies && traitManager.HasElement(TraitNames.DogPerson)))
			{
				Get(human, pet, createIfNone: true)?.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.HumanParentPetRel);
			}
		}
	}

	public static void ClearStatics()
	{
		sAllRelationships = new Dictionary<SimDescription, Dictionary<SimDescription, Relationship>>();
	}

	public static void ClearRelationships()
	{
		ClearStatics();
	}

	public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		writer.WriteBool(93664374u, mWhatBHasLearnedAboutA.PartnerKnown);
		writer.WriteBool(1630689554u, mWhatAHasLearnedAboutB.PartnerKnown);
		IPropertyStreamWriter writer2 = writer.CreateChild(628126515u);
		mSTC.ExportContent(resKeyTable, objIdTable, writer2);
		writer.CommitChild();
		writer2 = null;
		writer2 = writer.CreateChild(931256501u);
		mLTR.ExportContent(resKeyTable, objIdTable, writer2);
		writer.CommitChild();
		writer2 = null;
		if (RomanceVisibilityState != null)
		{
			writer2 = writer.CreateChild(931256502u);
			RomanceVisibilityState.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
		}
		writer.WriteBool(112342798u, mPreviousRelationship.WasPreviousSocialPositive);
		writer.WriteString(1168650201u, mPreviousRelationship.Stc.ToString());
		writer.WriteFloat(848988673u, mPreviousRelationship.STCLiking);
		writer.WriteFloat(56231355u, mPreviousRelationship.LTRLiking);
		writer.WriteUint32(2499957253u, (uint)mPreviousRelationship.LTRInteractionBits);
		if (ProposerDesc != null)
		{
			writer.WriteUint64(156269391u, ProposerDesc.SimDescriptionId);
		}
		writer.WriteBool(4096026229u, HasSavedFromDeath);
		writer.WriteFloat(3161435687u, AttractionScore);
		return true;
	}

	public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		reader.ReadBool(93664374u, out var value, defaultValue: false);
		mWhatBHasLearnedAboutA.PartnerKnown = value;
		reader.ReadBool(1630689554u, out value, defaultValue: false);
		mWhatAHasLearnedAboutB.PartnerKnown = value;
		IPropertyStreamReader child = reader.GetChild(628126515u);
		if (child != null)
		{
			mSTC.ImportContent(resKeyTable, objIdTable, child);
		}
		child = reader.GetChild(931256501u);
		if (child != null)
		{
			mLTR.ImportContent(resKeyTable, objIdTable, child);
		}
		child = reader.GetChild(931256502u);
		if (child != null && LTRData.Get(CurrentLTR).IsRomantic)
		{
			if (RomanceVisibilityState == null)
			{
				RomanceVisibilityState = new RomanceVisibilityState(this);
			}
			RomanceVisibilityState.ImportContent(resKeyTable, objIdTable, child);
		}
		reader.ReadBool(112342798u, out mPreviousRelationship.WasPreviousSocialPositive, defaultValue: false);
		reader.ReadString(1168650201u, out var value2, "");
		mPreviousRelationship.Stc = GetStcEnumValue(value2);
		reader.ReadFloat(848988673u, out mPreviousRelationship.STCLiking, 0f);
		reader.ReadFloat(56231355u, out mPreviousRelationship.LTRLiking, 0f);
		uint value3 = 0u;
		reader.ReadUint32(2499957253u, out value3, 0u);
		mPreviousRelationship.LTRInteractionBits = (LongTermRelationship.InteractionBits)value3;
		ulong value4 = ulong.MaxValue;
		reader.ReadUint64(156269391u, out value4, ulong.MaxValue);
		if (value4 != ulong.MaxValue)
		{
			if (Household.sOldIdToNewSimDescriptionMap == null || !Household.sOldIdToNewSimDescriptionMap.TryGetValue(value4, out var value5))
			{
				value5 = SimDescription.Find(value4);
			}
			ProposerDesc = value5;
		}
		reader.ReadBool(4096026229u, out HasSavedFromDeath, defaultValue: false);
		reader.ReadFloat(3161435687u, out AttractionScore, float.PositiveInfinity);
		return true;
	}

	public void DnPExport(Sim s, CustomXmlWriter writer)
	{
		SimDescription otherSimDescription = GetOtherSimDescription(s.SimDescription);
		writer.WriteStartElement("Relationship");
		writer.WriteElementString("OtherSim", otherSimDescription.FullName);
		writer.WriteElementString("LTR", LTR.CurrentLTR.ToString());
		writer.WriteElementString("Liking", LTR.Liking.ToString());
		writer.WriteElementString("STC", STC.CurrentSTC.ToString());
		writer.WriteEndElement();
	}

	public void SetInteractionBitsAfterBreakup()
	{
		bool flag = LTR.HasInteractionBit(LongTermRelationship.InteractionBits.Marry);
		bool flag2 = LTR.HasInteractionBit(LongTermRelationship.InteractionBits.Propose) || LTR.HasInteractionBit(LongTermRelationship.InteractionBits.MakeCommitment);
		LTR.RemoveInteractionBit(LongTermRelationship.InteractionBits.Propose);
		LTR.RemoveInteractionBit(LongTermRelationship.InteractionBits.MakeCommitment);
		LTR.RemoveInteractionBit(LongTermRelationship.InteractionBits.Marry);
		LTR.RemoveInteractionBit(LongTermRelationship.InteractionBits.HaveParentsBlessed);
		if (flag)
		{
			LTR.AddInteractionBit(LongTermRelationship.InteractionBits.Divorce);
			if (WeddingAnniversary != null)
			{
				AlarmManager.Global.RemoveAlarm(WeddingAnniversary.AnniversaryAlarm);
				WeddingAnniversary = null;
			}
		}
		else if (flag2)
		{
			LTR.AddInteractionBit(LongTermRelationship.InteractionBits.BreakUp);
		}
	}

	public void AddImpressCelebrityPoints(uint pointsToAdd, Sim simThatShowsVfx)
	{
		if (pointsToAdd != 0)
		{
			string text = null;
			mLTR.ImpressCelebrityPoints += pointsToAdd;
			if (mLTR.ImpressCelebrityPoints >= CelebrityManager.kAbsoluteCelebrityImpressThreshold)
			{
				SimDescriptionA.CelebrityManager.AddImpressedBy(SimDescriptionB, addPointsAndSendEvents: true);
				text = "ep3CelebrityImpressFull";
			}
			else
			{
				text = (((float)pointsToAdd >= CelebrityManager.kCelebrityImpressSocialAcceptThreshold) ? "ep3CelebrityImpressHigh" : "ep3CelebrityImpressLow");
			}
			VisualEffect visualEffect = VisualEffect.Create(text);
			simThatShowsVfx.ParentHeadlineFx(visualEffect);
			visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
		}
	}

	internal void SubtractImpressCelebrityPoints(uint pointsToSubtract)
	{
		if (mLTR.ImpressCelebrityPoints <= pointsToSubtract)
		{
			mLTR.ImpressCelebrityPoints = 0u;
		}
		else
		{
			mLTR.ImpressCelebrityPoints -= pointsToSubtract;
		}
	}

	private bool TestWasNewHighScore(AttractionType type, float newScore, ref float highScore)
	{
		if (newScore > highScore)
		{
			highScore = newScore;
			return true;
		}
		return false;
	}

	private TNSNames GetReasonTNS(AttractionType type)
	{
		TNSNames result = TNSNames.None;
		switch (type)
		{
		case AttractionType.Astro:
			result = TNSNames.AttractiveAstro;
			break;
		case AttractionType.Attractive:
			result = TNSNames.AttractiveAttractive;
			break;
		case AttractionType.Buffs:
			result = TNSNames.AttractiveBuffs;
			break;
		case AttractionType.Career:
			result = TNSNames.AttractiveCareer;
			break;
		case AttractionType.Celebrity:
			result = TNSNames.AttractiveCelebrity;
			break;
		case AttractionType.Money:
			result = TNSNames.AttractiveMoney;
			break;
		case AttractionType.Occult:
			result = TNSNames.AttractiveOccult;
			break;
		case AttractionType.Physical:
			result = TNSNames.AttractivePhysical;
			break;
		case AttractionType.Skill:
			result = TNSNames.AttractiveSkill;
			break;
		case AttractionType.Trait:
			result = TNSNames.AttractiveTrait;
			break;
		}
		return result;
	}

	public void CalculateAttractionScore()
	{
		if (AttractionScore != float.PositiveInfinity)
		{
			return;
		}
		Sim createdSim = SimDescriptionA.CreatedSim;
		Sim createdSim2 = SimDescriptionB.CreatedSim;
		if (createdSim == null || createdSim2 == null || (!createdSim.IsSelectable && !createdSim2.IsSelectable) || !createdSim.IsHuman || !createdSim2.IsHuman)
		{
			return;
		}
		if (createdSim.SimDescription.IsEP11Bot || createdSim2.SimDescription.IsEP11Bot)
		{
			AttractionScore = 0f;
			return;
		}
		if (createdSim.Service is GrimReaper || createdSim2.Service is GrimReaper)
		{
			AttractionScore = 0f;
			return;
		}
		LongTermRelationshipTypes currentLTR = LTR.CurrentLTR;
		if (currentLTR == LongTermRelationshipTypes.Spouse || currentLTR == LongTermRelationshipTypes.Fiancee || !SimDescriptionA.CanHaveRomanceWith(SimDescriptionB) || !SimDescriptionA.CheckAutonomousGenderPreference(SimDescriptionB))
		{
			return;
		}
		float num = RandomUtil.GetFloat(kBaseRandomAttraction[0], kBaseRandomAttraction[1]);
		float num2 = num;
		float highScore = 0f;
		float num3 = 0f;
		AttractionType type = AttractionType.None;
		foreach (Trait item in createdSim.TraitManager.List)
		{
			foreach (Trait item2 in createdSim2.TraitManager.List)
			{
				if (item.TraitGuid == item2.TraitGuid)
				{
					num += kTraitModifier;
				}
				else if (TraitManager.DoTraitsConflict(item.Guid, item2.Guid))
				{
					num -= kTraitModifier;
				}
			}
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Trait, num3, ref highScore))
		{
			type = AttractionType.Trait;
		}
		Occupation occupation = createdSim.Occupation;
		if (occupation != null)
		{
			num += (float)occupation.CareerLevel * kCareerBonusPerLevel;
		}
		Occupation occupation2 = createdSim2.Occupation;
		if (occupation2 != null)
		{
			num += (float)occupation2.CareerLevel * kCareerBonusPerLevel;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Career, num3, ref highScore))
		{
			type = AttractionType.Career;
		}
		foreach (Skill item3 in createdSim.SkillManager.List)
		{
			num += (float)item3.SkillLevel * kSkillBonusPerLevel;
		}
		foreach (Skill item4 in createdSim2.SkillManager.List)
		{
			num += (float)item4.SkillLevel * kSkillBonusPerLevel;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Skill, num3, ref highScore))
		{
			type = AttractionType.Skill;
		}
		if ((createdSim.IsGhostOrHasGhostBuff && createdSim2.IsGhostOrHasGhostBuff) || (SimDescriptionA.IsMummy && SimDescriptionB.IsMummy) || (SimDescriptionA.IsVampire && SimDescriptionB.IsVampire) || (SimDescriptionA.IsMummy && SimDescriptionB.IsMummy))
		{
			num += kBonusForMatchingOccult;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Occult, num3, ref highScore))
		{
			type = AttractionType.Occult;
		}
		CelebrityManager celebrityManager = createdSim.CelebrityManager;
		if (celebrityManager != null)
		{
			num += (float)celebrityManager.Level * kCelebrityBonusPerLevel;
		}
		CelebrityManager celebrityManager2 = createdSim2.CelebrityManager;
		if (celebrityManager2 != null)
		{
			num += (float)celebrityManager2.Level * kCelebrityBonusPerLevel;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Celebrity, num3, ref highScore))
		{
			type = AttractionType.Celebrity;
		}
		if (SimDescriptionA.Zodiac == SimDescriptionB.Zodiac)
		{
			num += kMatchingSignsBonus;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Astro, num3, ref highScore))
		{
			type = AttractionType.Astro;
		}
		int familyFunds = createdSim.FamilyFunds;
		if (familyFunds >= kAttractedMoneyAmounts[2])
		{
			num += kAttractedMoneyBonuses[2];
		}
		else if (familyFunds >= kAttractedMoneyAmounts[1])
		{
			num += kAttractedMoneyBonuses[1];
		}
		else if (familyFunds >= kAttractedMoneyAmounts[0])
		{
			num += kAttractedMoneyBonuses[0];
		}
		int familyFunds2 = createdSim2.FamilyFunds;
		if (familyFunds2 >= kAttractedMoneyAmounts[2])
		{
			num += kAttractedMoneyBonuses[2];
		}
		else if (familyFunds2 >= kAttractedMoneyAmounts[1])
		{
			num += kAttractedMoneyBonuses[1];
		}
		else if (familyFunds2 >= kAttractedMoneyAmounts[0])
		{
			num += kAttractedMoneyBonuses[0];
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Money, num3, ref highScore))
		{
			type = AttractionType.Money;
		}
		if (createdSim.HasTrait(TraitNames.Attractive))
		{
			num += kAttractionLifetimeRewardBonus;
		}
		if (createdSim2.HasTrait(TraitNames.Attractive))
		{
			num += kAttractionLifetimeRewardBonus;
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Attractive, num3, ref highScore))
		{
			type = AttractionType.Attractive;
		}
		BuffManager buffManager = createdSim.BuffManager;
		BuffManager buffManager2 = createdSim2.BuffManager;
		BuffNames[] array = kPositiveBuffList;
		foreach (BuffNames guid in array)
		{
			if (buffManager.HasElement(guid))
			{
				num += kPerBuffModifier;
			}
			if (buffManager2.HasElement(guid))
			{
				num += kPerBuffModifier;
			}
		}
		BuffNames[] array2 = kNegativeBuffList;
		foreach (BuffNames guid2 in array2)
		{
			if (buffManager.HasElement(guid2))
			{
				num -= kPerBuffModifier;
			}
			if (buffManager2.HasElement(guid2))
			{
				num -= kPerBuffModifier;
			}
		}
		num3 = num - num2;
		num2 = num;
		if (TestWasNewHighScore(AttractionType.Buffs, num3, ref highScore))
		{
			type = AttractionType.Buffs;
		}
		AttractionScore = num;
		if (AreAttracted)
		{
			AttractionNPCController = new AttractionNPCBehaviorController(this);
			VisualEffect visualEffect = VisualEffect.Create("ep8AttractionSystem");
			createdSim.ParentHeadlineFx(visualEffect);
			visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			VisualEffect visualEffect2 = VisualEffect.Create("ep8AttractionSystem");
			createdSim2.ParentHeadlineFx(visualEffect2);
			visualEffect2.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(createdSim2.GetThumbnailKey());
			balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
			createdSim.ThoughtBalloonManager.ShowBalloon(balloonData);
			ThoughtBalloonManager.BalloonData balloonData2 = new ThoughtBalloonManager.BalloonData(createdSim.GetThumbnailKey());
			balloonData2.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
			createdSim2.ThoughtBalloonManager.ShowBalloon(balloonData2);
			TNSNames reasonTNS = GetReasonTNS(type);
			if (reasonTNS != TNSNames.None)
			{
				Sim sim = (createdSim.IsSelectable ? createdSim : createdSim2);
				Sim sim2 = ((createdSim == sim) ? createdSim2 : createdSim);
				sim.ShowTNSIfSelectable(reasonTNS, sim2, sim, sim2, sim);
			}
			EventTracker.SendEvent(EventTypeId.kMeetAttractiveSim, createdSim);
			EventTracker.SendEvent(EventTypeId.kMeetAttractiveSim, createdSim2);
			Audio.StartObjectSound(createdSim.IsSelectable ? createdSim.ObjectId : createdSim2.ObjectId, "sting_attraction", loop: false);
		}
	}

	public int KnownTraitsCount(IMiniSimDescription s)
	{
		return KnownTraits(s).Count;
	}

	public bool KnownTraitsContains(IMiniSimDescription s, ulong traitName)
	{
		return KnownTraits(s).Contains((TraitNames)traitName);
	}

	public bool HasInteractionBitSet(ulong bit)
	{
		return HasInteractionBitSet((LongTermRelationship.InteractionBits)bit);
	}

	public string GetDebugTextForRomanceVisibility(ulong simDescriptionId)
	{
		if (RomanceVisibilityState != null)
		{
			return RomanceVisibilityState.ToString();
		}
		return null;
	}

	public void SetRomanceToCheating(ulong cheaterSimDescriptionId)
	{
		if (RomanceVisibilityState != null)
		{
			RomanceVisibilityState.SetRomanceToCheating(SimDescriptionA.SimDescriptionId == cheaterSimDescriptionId);
		}
	}

	public bool TryGetActiveRomanceStartTime(out long startTime)
	{
		if (RomanceVisibilityState != null && RomanceVisibilityState.IsActive)
		{
			startTime = RomanceVisibilityState.StartTime.Ticks;
			return true;
		}
		startTime = 0L;
		return false;
	}

	public void CleanSlate(ulong simDescriptionId)
	{
		LTRData lTRData = LTRData.Get(CurrentLTR);
		if (lTRData != null && lTRData.IsRomantic)
		{
			ForceChangeState(LongTermRelationshipTypes.Friend);
		}
		RomanceVisibilityState.Cleanup();
		RomanceVisibilityState = null;
	}

	public bool AreRoommates()
	{
		return Roommates;
	}

	internal void CopyRelationship(Relationship relationship)
	{
		LastDayFlirty = relationship.LastDayFlirty;
		mMarriedInGame = relationship.mMarriedInGame;
		mPreviousRelationship = relationship.mPreviousRelationship;
		NumberOfDates = relationship.NumberOfDates;
		mIsGenieWishRelationship = relationship.mIsGenieWishRelationship;
		AttractionScore = relationship.AttractionScore;
		if (relationship.SimDescriptionA.SimDescriptionId == SimDescriptionA.SimDescriptionId)
		{
			mWhenAllowedToStayOverSimA = relationship.mWhenAllowedToStayOverSimA;
			mWhenAllowedToStayOverSimB = relationship.mWhenAllowedToStayOverSimB;
			mWhatAHasLearnedAboutB.CopyInfo(relationship.mWhatAHasLearnedAboutB);
			mWhatBHasLearnedAboutA.CopyInfo(relationship.mWhatBHasLearnedAboutA);
		}
		else
		{
			mWhenAllowedToStayOverSimA = relationship.mWhenAllowedToStayOverSimB;
			mWhenAllowedToStayOverSimB = relationship.mWhenAllowedToStayOverSimA;
			mWhatAHasLearnedAboutB.CopyInfo(relationship.mWhatBHasLearnedAboutA);
			mWhatBHasLearnedAboutA.CopyInfo(relationship.mWhatAHasLearnedAboutB);
		}
		mLTR.CopyLtr(relationship.mLTR);
		mSTC.CopyStc(relationship.mSTC);
		switch (mLTR.CurrentLTR)
		{
		case LongTermRelationshipTypes.Partner:
		case LongTermRelationshipTypes.Fiancee:
		case LongTermRelationshipTypes.Spouse:
			if (SimDescriptionA.Partner != SimDescriptionB)
			{
				SimDescriptionA.Partner = SimDescriptionB;
				SimDescriptionB.Partner = SimDescriptionA;
			}
			break;
		default:
			if (SimDescriptionA.Partner == SimDescriptionB)
			{
				SimDescriptionA.ClearPartner();
			}
			break;
		}
		if (relationship.mProposerDesc != null)
		{
			if (relationship.mProposerDesc.SimDescriptionId == SimDescriptionA.SimDescriptionId)
			{
				mProposerDesc = SimDescriptionA;
			}
			else
			{
				mProposerDesc = SimDescriptionB;
			}
		}
		if (relationship.RomanceVisibilityState != null)
		{
			if (RomanceVisibilityState == null)
			{
				RomanceVisibilityState = new RomanceVisibilityState(this);
			}
			RomanceVisibilityState.CopyRomanceVisibilityState(relationship.RomanceVisibilityState);
		}
	}

	internal void UpdateFromMiniRelationship(MiniRelationship mrA, MiniRelationship mrB)
	{
		LTR.UpdateFromMiniRelationship(mrA);
		if (mrA.SimDescriptionId == SimDescriptionB.SimDescriptionId)
		{
			mWhatAHasLearnedAboutB.UpdateFromMiniRelationship(mrA);
			mWhatBHasLearnedAboutA.UpdateFromMiniRelationship(mrB);
		}
		else
		{
			mWhatAHasLearnedAboutB.UpdateFromMiniRelationship(mrB);
			mWhatBHasLearnedAboutA.UpdateFromMiniRelationship(mrA);
		}
		if (mrA.HasFlags(MiniRelationship.FlagField.IsRomanceActive) && mrB.HasFlags(MiniRelationship.FlagField.IsRomanceActive) && RomanceVisibilityState == null)
		{
			RomanceVisibilityState = new RomanceVisibilityState(this);
		}
		if (RomanceVisibilityState != null)
		{
			RomanceVisibilityState.UpdateFromMiniRelationships(mrA, mrB);
		}
	}

	internal void UpdateRomanceVisibilityForPdaIfNecessary(Sim pdaActor, Sim pdaTarget, JealousyLevel jealousyLevel)
	{
		if (RomanceVisibilityState == null)
		{
			return;
		}
		int roomId = pdaActor.RoomId;
		float num = 0f;
		Sim[] objects = Queries.GetObjects<Sim>(pdaActor.Position, RomanceVisibilityState.kRomanceVisibilityRadius);
		foreach (Sim sim in objects)
		{
			if (sim != pdaActor && sim != pdaTarget && sim.RoomId == roomId && (sim.LotCurrent.IsWorldLot || sim.CanSeeObject(pdaActor) || sim.CanSeeObject(pdaTarget)))
			{
				float romanceVisibilityForPda = RomanceVisibilityState.GetRomanceVisibilityForPda(sim, out var bAudienceRomanticWithA, out var bAudienceRomanticWithB);
				if (romanceVisibilityForPda > num)
				{
					num = romanceVisibilityForPda;
				}
				switch (jealousyLevel)
				{
				case JealousyLevel.Medium:
				case JealousyLevel.High:
					RomanceVisibilityState.AccuseSimForPda(sim, SimDescriptionA, bAudienceRomanticWithA, SimDescriptionB, bAudienceRomanticWithB);
					break;
				}
			}
		}
		RomanceVisibilityState.UpdateVisibilityPoints(RomanceVisibilityState, null, null, num, bTriggerReputationNotification: true);
	}

	public void UpdateRomanceVisibilityForPhoneCallIfNecessary(Sim caller, Sim receiver)
	{
		if (RomanceVisibilityState == null)
		{
			return;
		}
		bool flag = false;
		Lot lotCurrent = caller.LotCurrent;
		foreach (Sim sim in caller.Household.Sims)
		{
			if (sim != caller && sim.LotCurrent == lotCurrent)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			Lot lotCurrent2 = receiver.LotCurrent;
			foreach (Sim sim2 in receiver.Household.Sims)
			{
				if (sim2 != receiver && sim2.LotCurrent == lotCurrent2)
				{
					flag = true;
					break;
				}
			}
		}
		if (flag)
		{
			RomanceVisibilityState.UpdateRomanceVisibilityForPhoneCalls();
		}
	}

	internal void UpdateRomanceVisibilityForBrandNewRomance()
	{
		if (RomanceVisibilityState == null)
		{
			UpdateRomanceStateIfSimIsCheating(SimDescriptionA, 0uL, out var brandNewRomanceType);
			UpdateRomanceStateIfSimIsCheating(SimDescriptionB, 0uL, out var brandNewRomanceType2);
			RomanceVisibilityState = new RomanceVisibilityState(this, brandNewRomanceType, brandNewRomanceType2);
			if (brandNewRomanceType == RomanceVisibilityStateType.Cheating)
			{
				SimDescriptionA.IncrementNumberOfCheatingRelationships();
			}
			if (brandNewRomanceType2 == RomanceVisibilityStateType.Cheating)
			{
				SimDescriptionB.IncrementNumberOfCheatingRelationships();
			}
			RomanceVisibilityState.UpdateSimReputation(SimDescriptionA, bTriggerReputationNotification: true);
			RomanceVisibilityState.UpdateSimReputation(SimDescriptionB, bTriggerReputationNotification: true);
			Tutorialette.TriggerLesson(Lessons.RomanticMoments, null);
		}
	}

	internal void UpdateRomanceVisibilityForRecreatingRomance()
	{
		ulong simDescriptionId = SimDescriptionA.SimDescriptionId;
		ulong simDescriptionId2 = SimDescriptionB.SimDescriptionId;
		UpdateRomanceStateIfSimIsCheating(SimDescriptionA, simDescriptionId2, out var brandNewRomanceType);
		UpdateRomanceStateIfSimIsCheating(SimDescriptionB, simDescriptionId, out var brandNewRomanceType2);
		if (brandNewRomanceType == RomanceVisibilityStateType.Cheating)
		{
			SetRomanceToCheating(simDescriptionId);
		}
		if (brandNewRomanceType2 == RomanceVisibilityStateType.Cheating)
		{
			SetRomanceToCheating(simDescriptionId2);
		}
	}

	private void UpdateRomanceStateIfSimIsCheating(SimDescription sim, ulong ignoringSimId, out RomanceVisibilityStateType brandNewRomanceType)
	{
		brandNewRomanceType = RomanceVisibilityStateType.Virtuous;
		List<IMiniRelationship> miniRelationships = GetMiniRelationships(sim);
		foreach (IMiniRelationship item in miniRelationships)
		{
			if (item.GetOtherSimDescriptionId(sim) == ignoringSimId)
			{
				continue;
			}
			bool flag = false;
			if (item is Relationship relationship)
			{
				if (relationship.RomanceVisibilityState != null)
				{
					LTRData lTRData = LTRData.Get(relationship.LTR.CurrentLTR);
					if (lTRData != null && lTRData.IsRomantic)
					{
						flag = true;
					}
				}
			}
			else if (item.AreRomantic())
			{
				flag = true;
			}
			if (flag)
			{
				brandNewRomanceType = RomanceVisibilityStateType.Cheating;
				item.SetRomanceToCheating(sim.SimDescriptionId);
			}
		}
	}

	internal void UpdateBetrayedBuffIfNecessary(WaysToFixBetrayedBuff type)
	{
		RomanceVisibilityState.RemoveBetrayedBuffInNecessary(SimDescriptionA.CreatedSim, SimDescriptionB, type);
		RomanceVisibilityState.RemoveBetrayedBuffInNecessary(SimDescriptionB.CreatedSim, SimDescriptionA, type);
	}

	public bool NumActionPerform(string actionKey, out int chances)
	{
		chances = 0;
		if (IsPetRel)
		{
			ActionData actionData = ActionData.Get(actionKey);
			if (actionData != null)
			{
				chances = actionData.NumChances;
			}
			if (Lazy.TryGetValue<PairedListDictionary<string, List<DateAndTime>>, string, List<DateAndTime>>(mSocialActionMemory, actionKey, out var value) && actionData != null)
			{
				chances -= value.Count;
			}
			return true;
		}
		return false;
	}

	private void RegisterActionPerformed(string actionKey)
	{
		if (!Lazy.TryGetValue<PairedListDictionary<string, List<DateAndTime>>, string, List<DateAndTime>>(mSocialActionMemory, actionKey, out var value))
		{
			value = new List<DateAndTime>();
		}
		value.Add(SimClock.CurrentTime());
		Lazy.Set(ref mSocialActionMemory, actionKey, value);
	}

	public void PruneInvalidActionMemory(string actionKey)
	{
		if (!Lazy.TryGetValue<PairedListDictionary<string, List<DateAndTime>>, string, List<DateAndTime>>(mSocialActionMemory, actionKey, out var value))
		{
			return;
		}
		int num = 0;
		foreach (DateAndTime item in value)
		{
			if (SimClock.ElapsedTime(TimeUnit.Minutes, item) >= kNumMinutesForPruningSocialAction)
			{
				num++;
				continue;
			}
			break;
		}
		if (num <= 0)
		{
			return;
		}
		if (num != value.Count)
		{
			value.RemoveRange(0, num);
			Lazy.Set(ref mSocialActionMemory, actionKey, value);
			return;
		}
		mSocialActionMemory.Remove(actionKey);
		if (mSocialActionMemory.Count == 0)
		{
			mSocialActionMemory = null;
		}
	}

	public void ClearInvalidActionMemory()
	{
		if (mSocialActionMemory == null)
		{
			return;
		}
		List<string> list = new List<string>(mSocialActionMemory.Keys);
		foreach (string item in list)
		{
			PruneInvalidActionMemory(item);
		}
	}

	public void ClearAllActionMemory()
	{
		if (mSocialActionMemory != null)
		{
			mSocialActionMemory.Clear();
			mSocialActionMemory = null;
		}
	}

	public static void ClearAllRelationShipActionMemory(SimDescription description)
	{
		Relationship[] relationships = GetRelationships(description);
		Relationship[] array = relationships;
		foreach (Relationship relationship in array)
		{
			relationship.ClearAllActionMemory();
		}
	}

	public static void RegisterActionMemory(Sim actor, Sim target, string actionkey)
	{
		Relationship relationship = Get(actor, target, createIfNone: false);
		if (relationship != null && relationship.IsPetRelationship)
		{
			relationship.RegisterActionPerformed(actionkey);
		}
	}

	public static void PostWorldInit()
	{
		foreach (KeyValuePair<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationship in sAllRelationships)
		{
			foreach (Relationship value in sAllRelationship.Value.Values)
			{
				value?.WeddingAnniversary?.CreateAlarm();
			}
		}
	}

	public static void PostWorldShutdown()
	{
		foreach (KeyValuePair<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationship in sAllRelationships)
		{
			foreach (Relationship value in sAllRelationship.Value.Values)
			{
				value?.AttractionNPCController?.Dispose();
			}
		}
	}
}
