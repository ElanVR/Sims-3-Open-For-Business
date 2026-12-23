using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.StoreSystems;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TimeTravel;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;

namespace Sims3.Gameplay.Socializing
{
	[Persistable]
	public class LongTermRelationship : IExportableContent
	{
		[Flags]
		public enum InteractionBits
		{
			None = 0,
			HasMet = 1,
			Romantic = 2,
			Date = 4,
			Propose = 8,
			Marry = 0x10,
			BreakUp = 0x20,
			Divorce = 0x40,
			WooHoo = 0x80,
			MakeCommitment = 0x100,
			BreakEngagement = 0x200,
			BreakOffFriendship = 0x400,
			MakeEnemy = 0x800,
			HaveBeenFriends = 0x1000,
			Kissed = 0x2000,
			HaveLostFriendship = 0x4000,
			CelebrityImpressed = 0x8000,
			BFF = 0x100000,
			HaveBeenPartners = 0x200000,
			DistantFriends = 0x400000,
			HaveBeenBestFriends = 0x800000,
			HaveParentsBlessed = 0x1000000,
			AreLitterMates = 0x2000000,
			HumanParentPetRel = 0x4000000
		}

		private enum CrossSpeciesType : long
		{
			None = 0L,
			Human = 6888440282150465556L,
			AllDogs = 1917988361076207745L,
			Cat = 1303796767758218250L,
			Horse = 1722750280351084703L
		}

		private class CrossSpeciesKey
		{
			private CrossSpeciesType speciesA;

			private CrossSpeciesType speciesB;

			public CrossSpeciesKey(CASAGSAvailabilityFlags a, CASAGSAvailabilityFlags b)
			{
				speciesA = GetCrossSpeciesTypeFromFlags(a);
				speciesB = GetCrossSpeciesTypeFromFlags(b);
			}

			public CrossSpeciesKey(CASAgeGenderFlags a, CASAgeGenderFlags b)
			{
				speciesA = GetCrossSpeciesTypeFromFlags(a);
				speciesB = GetCrossSpeciesTypeFromFlags(b);
			}

			private CrossSpeciesType GetCrossSpeciesTypeFromFlags(CASAGSAvailabilityFlags flags)
			{
				if ((flags & CASAGSAvailabilityFlags.HumanAgeMask) != 0)
				{
					return CrossSpeciesType.Human;
				}
				CrossSpeciesType result = CrossSpeciesType.None;
				if ((flags & CASAGSAvailabilityFlags.AllCatsMask) != 0)
				{
					result = CrossSpeciesType.Cat;
				}
				else if ((flags & CASAGSAvailabilityFlags.AllDogsMask) != 0)
				{
					result = CrossSpeciesType.AllDogs;
				}
				else if ((flags & CASAGSAvailabilityFlags.AllHorsesMask) != 0)
				{
					result = CrossSpeciesType.Horse;
				}
				return result;
			}

			private CrossSpeciesType GetCrossSpeciesTypeFromFlags(CASAgeGenderFlags flags)
			{
				switch (flags)
				{
				case CASAgeGenderFlags.Human:
					return CrossSpeciesType.Human;
				case CASAgeGenderFlags.Dog:
				case CASAgeGenderFlags.LittleDog:
					return CrossSpeciesType.AllDogs;
				case CASAgeGenderFlags.Cat:
					return CrossSpeciesType.Cat;
				case CASAgeGenderFlags.Horse:
					return CrossSpeciesType.Horse;
				default:
					return CrossSpeciesType.None;
				}
			}

			public override bool Equals(object obj)
			{
				CrossSpeciesKey crossSpeciesKey = obj as CrossSpeciesKey;
				if (crossSpeciesKey != null && ((speciesA == crossSpeciesKey.speciesA && speciesB == crossSpeciesKey.speciesB) || (speciesA == crossSpeciesKey.speciesB && speciesB == crossSpeciesKey.speciesA)))
				{
					return true;
				}
				return false;
			}

			public override int GetHashCode()
			{
				return base.GetHashCode();
			}
		}

		private const string sLocalizationKey = "Gameplay/Socializing/LongTermRelationship";

		public const float kMaxLTRLiking = 100f;

		public const float kMinLTRLiking = -100f;

		private const uint kHashLiking = 1730364821u;

		private const uint kHashLastLikingChangeWhen = 1218769037u;

		private const uint kHashLastChange = 2842422297u;

		private const uint kHashHighestLiking = 2842422304u;

		private const uint kHashWhenStateStarted = 2228626419u;

		private const uint kHashCurrentLTR = 413140402u;

		private const uint kHashInteractionBits = 1868716923u;

		[TunableComment("Range:  float  Description:  Liking Base before pet can consider sim as BFF")]
		[Tunable]
		private static float kPetBaseBFFLtrValueThreshold = 50f;

		[Tunable]
		[TunableComment("Range:  float  Description:  Delta LTR BFF liking value will be changed if sim is friendly or loyal pet to be considered as BFF")]
		private static float kPetFriendlyLoyalDeltaLtr = -20f;

		[TunableComment("Range:  float  Description:  Delta LTR val")]
		[Tunable]
		private static float kPetRequireHigherLtrThreshold = 20f;

		[Tunable]
		[TunableComment("Range:  0-1  Description:  Chance after reaching LTR threshold that Pet Becomes BFF")]
		private static float kChanceToBecomeBff = 0.25f;

		[Tunable]
		[TunableComment("Range:  Liking value.  Description:  Liking value that drops when a teen chooses a new BFF.")]
		private static float kBFFLostLikingPenalty = -20f;

		[Tunable]
		[TunableComment("Range: Liking value.  Description: Liking threshold below which a pet will consider this an enemy relationship.")]
		private static float kPetEnemyThreshold = -60f;

		private float mLiking;

		private int mLastLikingChangeWhen;

		private float mLastChange;

		private float mHighestLiking = -100f;

		private DateAndTime mWhenStateStarted;

		private LongTermRelationshipTypes mCurrentLtr;

		private InteractionBits mInteraction;

		private Relationship mParent;

		private DateAndTime mSimAWasBetrayed = new DateAndTime(0L);

		private DateAndTime mSimBWasBetrayed = new DateAndTime(0L);

		public uint ImpressCelebrityPoints;

		private static PairedListDictionary<CrossSpeciesKey, float> sCrossSpeciesPositiveModData;

		private static PairedListDictionary<CrossSpeciesKey, float> sCrossSpeciesNegativeModData;

		public int LastLikingChangeWhen
		{
			get
			{
				return mLastLikingChangeWhen;
			}
		}

		public DateAndTime WhenStateStarted
		{
			get
			{
				return mWhenStateStarted;
			}
		}

		public float LastChange
		{
			get
			{
				return mLastChange;
			}
		}

		public float HighestLiking
		{
			get
			{
				return mHighestLiking;
			}
		}

		public bool IsPositive
		{
			get
			{
				return mLiking >= 0f;
			}
		}

		public float Liking
		{
			get
			{
				return mLiking;
			}
		}

		public InteractionBits LTRInteractionBits
		{
			get
			{
				return mInteraction;
			}
		}

		public LongTermRelationshipTypes CurrentLTR
		{
			get
			{
				return mCurrentLtr;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Socializing/LongTermRelationship:" + name, parameters);
		}

		public LongTermRelationship(Relationship parent)
		{
			mParent = parent;
		}

		public LongTermRelationship(LongTermRelationship copy)
		{
			CopyLtr(copy);
			mWhenStateStarted = copy.mWhenStateStarted;
			mParent = copy.mParent;
		}

		public void UpdateLTR()
		{
			LongTermRelationshipTypes newState = UpdateState();
			ChangeState(newState);
			UpdateUI();
			if (mLiking < 0f && mParent.SimDescriptionA.Partner == mParent.SimDescriptionB)
			{
				if (mParent.SimDescriptionA.CreatedSim != null)
				{
					ActiveTopic.AddToSim(mParent.SimDescriptionA.CreatedSim, "Worry About Relationship");
				}
				if (mParent.SimDescriptionB.CreatedSim != null)
				{
					ActiveTopic.AddToSim(mParent.SimDescriptionB.CreatedSim, "Worry About Relationship");
				}
			}
			if (mLiking >= RomanceVisibilityState.kLtrLikingThresholdToReduceBetrayedTimeout)
			{
				mParent.UpdateBetrayedBuffIfNecessary(WaysToFixBetrayedBuff.ImproveLongTermRelationship);
			}
			ShouldChangeStateToBFF();
		}

		public static void UpdateLiking(SimDescription a, SimDescription b, float change)
		{
			Relationship relationship = Relationship.Get(a, b, true);
			if (relationship != null)
			{
				relationship.LTR.UpdateLiking(change);
			}
		}

		public void UpdateLiking(float change)
		{
			mParent.UpdateKnown();
			SimDescription simDescriptionA = mParent.SimDescriptionA;
			SimDescription simDescriptionB = mParent.SimDescriptionB;
			Occupation occupation = simDescriptionA.Occupation;
			bool flag = change > 0f;
			change *= GetCrossSpeciesRelationshipModifier(flag, simDescriptionA.Species, simDescriptionB.Species);
			TraitManager traitManager = simDescriptionA.TraitManager;
			TraitManager traitManager2 = simDescriptionB.TraitManager;
			if (occupation != null && traitManager.HasElement(TraitNames.OfficeHero) && occupation.Coworkers != null && occupation.Coworkers.Contains(simDescriptionB))
			{
				change = ((!flag) ? (change * TraitTuning.OfficeHeroRelationshipMultiplierLoss) : (change * TraitTuning.OfficeHeroRelationshipMultiplier));
			}
			if ((traitManager.HasElement(TraitNames.Shy) || traitManager2.HasElement(TraitNames.Shy)) && !mParent.AreFriends())
			{
				change = ((!flag) ? (change * TraitTuning.ShyTraitLtrLossMultiplier) : (change * TraitTuning.ShyTraitLtrGainMultiplier));
			}
			if (traitManager.HasElement(TraitNames.Diva) || traitManager2.HasElement(TraitNames.Diva))
			{
				change = ((!flag) ? (change * TraitTuning.DivaTraitLtrLossMultiplier) : (change * TraitTuning.DivaTraitLtrGainMultiplier));
			}
			bool bApplyNurturingMultipler = false;
			bool bApplySuperNannyMultipler = false;
			CheckForTraitSpecificMultiplers(simDescriptionA, simDescriptionB, ref bApplyNurturingMultipler, ref bApplySuperNannyMultipler);
			CheckForTraitSpecificMultiplers(simDescriptionB, simDescriptionA, ref bApplyNurturingMultipler, ref bApplySuperNannyMultipler);
			if (bApplyNurturingMultipler)
			{
				change *= TraitTuning.kNurturingTraitLtrGainMultiplier;
			}
			if (bApplySuperNannyMultipler)
			{
				change *= Daycare.kSuperNannyLikingMultipler;
			}
			if (traitManager.HasElement(TraitNames.BotFan) && simDescriptionB.IsEP11Bot)
			{
				change *= TraitTuning.BotFanRelationshipMultiplier;
			}
			Sim createdSim = simDescriptionA.CreatedSim;
			float ltrMultiplier;
			if (createdSim != null && SetObjectHelper.TryGetLTRBonusForSets(createdSim.LotCurrent, createdSim.RoomId, out ltrMultiplier))
			{
				change *= ltrMultiplier;
			}
			if (flag)
			{
				float multiplier = 1f;
				if (RidingSkill.CheckForRidingSkillMultiplier(simDescriptionA, simDescriptionB, out multiplier))
				{
					change *= multiplier;
				}
				if (OccultUnicorn.CheckForUnicornMultiplier(simDescriptionA, simDescriptionB, out multiplier))
				{
					change *= multiplier;
				}
				if (ParentOfRoboticsRecordData.CheckForRoboticistMultiplier(simDescriptionA, simDescriptionB, out multiplier))
				{
					change *= multiplier;
				}
				if (mParent.AreAttracted)
				{
					change *= Relationship.kAttractedLTRChangeMultiplier;
				}
				if (mParent.IsPetToHumanRelationship)
				{
					TraitManager traitManager3;
					TraitManager traitManager4;
					CASAgeGenderFlags species;
					if (simDescriptionA.IsHuman)
					{
						traitManager3 = traitManager;
						traitManager4 = traitManager2;
						species = simDescriptionB.Species;
					}
					else
					{
						traitManager3 = traitManager2;
						traitManager4 = traitManager;
						species = simDescriptionA.Species;
					}
					if (traitManager4.HasElement(TraitNames.FriendlyPet))
					{
						change *= TraitTuning.FriendlyPetTraitWithHumansLtrGainMultiplier;
					}
					if (traitManager3.HasElement(TraitNames.Brave) && traitManager4.HasElement(TraitNames.BravePet))
					{
						change *= TraitTuning.BravePetTraitLtrGainMultiplier;
					}
					if (traitManager3.HasElement(TraitNames.Neurotic) && traitManager4.HasElement(TraitNames.NervousPet))
					{
						change *= TraitTuning.NervousPetTraitLtrGainMultiplier;
					}
					if (traitManager3.HasAnyElement(TraitNames.AbsentMinded, TraitNames.EasilyImpressed) && traitManager4.HasElement(TraitNames.CluelessPet))
					{
						change *= TraitTuning.CluelessPetTraitLtrGainMultiplier;
					}
					if (traitManager3.HasAnyElement(TraitNames.Friendly, TraitNames.Good) && traitManager4.HasElement(TraitNames.GentlePet))
					{
						change *= TraitTuning.GentlePetTraitLtrGainMultiplier;
					}
					if (traitManager3.HasAnyElement(TraitNames.Evil, TraitNames.MeanSpirited) && traitManager4.HasElement(TraitNames.MeanPet))
					{
						change *= TraitTuning.OrneryPetTraitLtrGainMultiplier;
					}
					if (traitManager3.HasElement(TraitNames.Genius) && traitManager4.HasElement(TraitNames.GeniusPet))
					{
						change *= TraitTuning.GeniusPetTraitLtrGainMultiplier;
					}
					if (traitManager4.HasElement(TraitNames.BelovedPet))
					{
						change *= TraitTuning.BelovedPetLtrMultiplier;
					}
					if (traitManager3.HasElement(TraitNames.AnimalLover))
					{
						change *= TraitTuning.kAnimalLoverLtrMultiplier;
					}
					else
					{
						switch (species)
						{
						case CASAgeGenderFlags.Cat:
							if (traitManager3.HasElement(TraitNames.CatPerson))
							{
								change *= TraitTuning.kPreferredPetLtrMultiplier;
							}
							break;
						case CASAgeGenderFlags.Dog:
						case CASAgeGenderFlags.LittleDog:
							if (traitManager3.HasElement(TraitNames.DogPerson))
							{
								change *= TraitTuning.kPreferredPetLtrMultiplier;
							}
							break;
						case CASAgeGenderFlags.Horse:
							if (traitManager3.HasElement(TraitNames.Equestrian))
							{
								change *= TraitTuning.kPreferredPetLtrMultiplier;
							}
							break;
						}
					}
				}
				else if (mParent.IsPetToPetRelationship)
				{
					if (traitManager.HasElement(TraitNames.FriendlyPet) || traitManager2.HasElement(TraitNames.FriendlyPet))
					{
						change *= TraitTuning.FriendlyPetTraitOtherPetsLtrGainMultiplier;
					}
					if (traitManager.HasElement(TraitNames.CluelessPet) && traitManager2.HasElement(TraitNames.CluelessPet))
					{
						change *= TraitTuning.CluelessPetTraitLtrGainMultiplier;
					}
					if (traitManager.HasElement(TraitNames.GeniusPet) && traitManager2.HasElement(TraitNames.GeniusPet))
					{
						change *= TraitTuning.GeniusPetTraitLtrGainMultiplier;
					}
				}
				if (((simDescriptionA.IsADogSpecies && traitManager.HasElement(TraitNames.LoyalPet)) || (simDescriptionB.IsADogSpecies && traitManager2.HasElement(TraitNames.LoyalPet))) && simDescriptionA.Household == simDescriptionB.Household)
				{
					change *= TraitTuning.LoyalDogTraitLtrGainMultiplier;
				}
			}
			if (traitManager.HasElement(TraitNames.LycanthropyHuman) && traitManager2.HasElement(TraitNames.LycanthropyHuman) && flag)
			{
				change *= TraitTuning.LycanthropyHumanTraitSimLTRMultiplier;
			}
			mLiking += change;
			if (mLiking < -100f)
			{
				mLiking = -100f;
			}
			if (mLiking > 100f)
			{
				mLiking = 100f;
			}
			if (change != 0f)
			{
				mLastLikingChangeWhen = (int)SimClock.ElapsedTime(TimeUnit.Minutes);
			}
			if (mLiking >= 0f)
			{
				RemoveInteractionBit(InteractionBits.MakeEnemy);
			}
			mLastChange = change;
			if (mHighestLiking < mLiking)
			{
				mHighestLiking = mLiking;
			}
			UpdateLTR();
			UpdateHauntedSimGhostRelationship(simDescriptionA.CreatedSim, simDescriptionB.CreatedSim);
			if (mCurrentLtr == LongTermRelationshipTypes.Spouse && mLiking < -30f && !mParent.IsPetToPetRelationship)
			{
				EventTracker.SendEvent(EventTypeId.kMarriageOnTheRocks, mParent.SimDescriptionA.CreatedSim, simDescriptionB.CreatedSim);
			}
		}

		public void UpdateLikingAndShowLikingVFX(float change, Sim Actor1, Sim Actor2)
		{
			UpdateLiking(change);
			VisualEffect visualEffect = null;
			VisualEffect visualEffect2 = null;
			if (change > 0f)
			{
				visualEffect = VisualEffect.Create("socialPlusFx");
				visualEffect2 = VisualEffect.Create("socialPlusFx");
			}
			else if (change < 0f)
			{
				visualEffect = VisualEffect.Create("socialMinusFx");
				visualEffect.SetEffectColorScale(1f, 0f, 0f);
				visualEffect2 = VisualEffect.Create("socialMinusFx");
				visualEffect2.SetEffectColorScale(1f, 0f, 0f);
			}
			if (visualEffect != null && visualEffect2 != null)
			{
				Actor1.ParentHeadlineFx(visualEffect);
				visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
				Actor2.ParentHeadlineFx(visualEffect2);
				visualEffect2.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			}
		}

		public void UpdateLikingWithVFXForOneSim(float change, Sim vfxActor)
		{
			UpdateLiking(change);
			VisualEffect visualEffect = null;
			if (change > 0f)
			{
				visualEffect = VisualEffect.Create("socialPlusFx");
			}
			else if (change < 0f)
			{
				visualEffect = VisualEffect.Create("socialMinusFx");
				visualEffect.SetEffectColorScale(1f, 0f, 0f);
			}
			if (visualEffect != null)
			{
				vfxActor.ParentHeadlineFx(visualEffect);
				visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			}
		}

		private static void CheckForTraitSpecificMultiplers(SimDescription simA, SimDescription simB, ref bool bApplyNurturingMultipler, ref bool bApplySuperNannyMultipler)
		{
			if (simB.TeenOrBelow)
			{
				if (simA.HasTrait(15630868647917566385uL))
				{
					bApplyNurturingMultipler = true;
				}
				if (simA.HasTrait(13069727838963642403uL))
				{
					bApplySuperNannyMultipler = true;
				}
			}
		}

		public void UpdateLikingFromSTC(ShortTermContextTypes shortTermContext, float multiplier)
		{
			float change = GetLikingChange(shortTermContext) * multiplier;
			UpdateLiking(change);
		}

		public void AddInteractionBit(InteractionBits bit)
		{
			SimDescription simDescriptionA = mParent.SimDescriptionA;
			SimDescription simDescriptionB = mParent.SimDescriptionB;
			bit -= bit & mInteraction;
			if (bit == InteractionBits.None)
			{
				return;
			}
			if ((bit & InteractionBits.HumanParentPetRel) != 0 && (!mParent.IsPetRelationship || (!simDescriptionA.IsHuman && !simDescriptionB.IsHuman)))
			{
				bit &= ~InteractionBits.HumanParentPetRel;
			}
			Sim createdSim = simDescriptionA.CreatedSim;
			Sim createdSim2 = simDescriptionB.CreatedSim;
			EventTracker.SendEvent(new InteractionBitAddedEvent(EventTypeId.kRelationshipInteractionBitAdded, createdSim, createdSim2, bit));
			EventTracker.SendEvent(new InteractionBitAddedEvent(EventTypeId.kRelationshipInteractionBitAdded, createdSim2, createdSim, bit));
			mInteraction |= bit;
			if ((bit & InteractionBits.HaveBeenFriends) != 0)
			{
				simDescriptionA.CharismaStats.FriendSims++;
				Charisma.CheckForNewLifetimeOpp(simDescriptionA);
				simDescriptionB.CharismaStats.FriendSims++;
				Charisma.CheckForNewLifetimeOpp(simDescriptionB);
			}
			else if ((bit & InteractionBits.HaveBeenBestFriends) != 0)
			{
				simDescriptionA.CharismaStats.BestFriendSims++;
				Charisma.CheckForNewLifetimeOpp(simDescriptionA);
				simDescriptionB.CharismaStats.BestFriendSims++;
				Charisma.CheckForNewLifetimeOpp(simDescriptionB);
				if (simDescriptionA.IsHuman && simDescriptionB.IsHorse)
				{
					RidingSkill skill = simDescriptionA.SkillManager.GetSkill<RidingSkill>(SkillNames.Riding);
					if (skill != null)
					{
						skill.AddBestFriendHorse();
						skill.TestForNewLifetimeOpp();
					}
				}
				else if (simDescriptionB.IsHuman && simDescriptionA.IsHorse)
				{
					RidingSkill skill2 = simDescriptionB.SkillManager.GetSkill<RidingSkill>(SkillNames.Riding);
					if (skill2 != null)
					{
						skill2.AddBestFriendHorse();
						skill2.TestForNewLifetimeOpp();
					}
				}
			}
			UpdateLTR();
		}

		public bool HasInteractionBit(InteractionBits bit)
		{
			return (mInteraction & bit) != 0;
		}

		public void RemoveInteractionBit(InteractionBits bit)
		{
			if ((mInteraction & bit) != 0)
			{
				mInteraction &= ~bit;
				UpdateLTR();
			}
		}

		public void ClearAllInteractionBits()
		{
			mInteraction = InteractionBits.None;
			UpdateLTR();
		}

		public void SetLiking(float value)
		{
			mLiking = MathUtils.Clamp(value, -100f, 100f);
			UpdateLTR();
		}

		public void UndoCurrentLTR(InteractionBits bits, float LTRLiking)
		{
			mInteraction = bits;
			if (!(LTRLiking < -100f))
			{
				float num = 100f;
			}
			mLiking = MathUtils.Clamp(LTRLiking, -100f, 100f);
			UpdateLTR();
		}

		public static void ForceIncreaseState(SimDescription actor, SimDescription target, LongTermRelationshipTypes state)
		{
			Relationship relationship = Relationship.Get(actor, target, true);
			if (relationship != null && relationship.CurrentLTR < state)
			{
				relationship.ForceChangeState(state);
			}
		}

		public void ForceChangeState(LongTermRelationshipTypes newState)
		{
			LTRData lTRData = LTRData.Get(newState);
			if (!RelationshipIsInappropriate(lTRData))
			{
				mLiking = RandomUtil.GetFloat(lTRData.MinDefaultLikingFromCAS, lTRData.MaxDefaultLikingFromCAS);
				if (newState == LongTermRelationshipTypes.Stranger)
				{
					mInteraction = InteractionBits.None;
				}
				else
				{
					InteractionBits interactionBits = mInteraction;
					mInteraction = (interactionBits & InteractionBits.HasMet) | (interactionBits & InteractionBits.Kissed);
				}
				ChangeBitsForState(newState);
				ChangeState(newState);
				UpdateUI();
			}
		}

		public void ForceRomanticInterest()
		{
			ChangeState(LongTermRelationshipTypes.RomanticInterest);
			UpdateUI();
		}

		public override string ToString()
		{
			return string.Concat("LTR[", mParent.SimDescriptionA.FirstName, "/", mParent.SimDescriptionB.FirstName, ":", CurrentLTR, "]");
		}

		public bool SimWasBetrayed(Sim sim)
		{
			if (sim.SimDescription == mParent.SimDescriptionA)
			{
				if (mSimAWasBetrayed.Ticks != 0 && SimClock.ElapsedTime(TimeUnit.Hours, mSimAWasBetrayed) < SocialComponent.JealousyBetrayalMemoryDurationInHours && (sim.BuffManager.HasElement(BuffNames.HeartBroken) || sim.BuffManager.HasElement(BuffNames.Betrayed)))
				{
					return true;
				}
			}
			else if (mSimBWasBetrayed.Ticks != 0 && SimClock.ElapsedTime(TimeUnit.Hours, mSimBWasBetrayed) < SocialComponent.JealousyBetrayalMemoryDurationInHours && (sim.BuffManager.HasElement(BuffNames.HeartBroken) || sim.BuffManager.HasElement(BuffNames.Betrayed)))
			{
				return true;
			}
			return false;
		}

		public void OnIHaveBeenBetrayed(SimDescription sim)
		{
			if (sim == mParent.SimDescriptionA)
			{
				mSimAWasBetrayed = SimClock.CurrentTime();
			}
			else
			{
				mSimBWasBetrayed = SimClock.CurrentTime();
			}
		}

		internal void CopyLtr(LongTermRelationship ltr)
		{
			if (!(ltr.mLiking < -100f))
			{
				float mLiking2 = ltr.mLiking;
				float num = 100f;
			}
			mLiking = MathUtils.Clamp(ltr.mLiking, -100f, 100f);
			mLastLikingChangeWhen = ltr.mLastLikingChangeWhen;
			mLastChange = ltr.mLastChange;
			mHighestLiking = ltr.mHighestLiking;
			mCurrentLtr = ltr.mCurrentLtr;
			mInteraction = ltr.mInteraction;
		}

		internal void UpdateFromMiniRelationship(MiniRelationship mr)
		{
			if (!(mr.CurrentLTRLiking < -100f))
			{
				float currentLTRLiking = mr.CurrentLTRLiking;
				float num = 100f;
			}
			mLiking = MathUtils.Clamp(mr.CurrentLTRLiking, -100f, 100f);
			mLastChange = mr.LastChange;
			mHighestLiking = mr.HighestLtrLiking;
			if ((mr.InteractionBits & InteractionBits.Divorce) == InteractionBits.Divorce && (mInteraction & InteractionBits.Divorce) == 0)
			{
				MidlifeCrisisManager.OnHaveDivorce(mParent.SimDescriptionA, mParent.SimDescriptionB);
			}
			if ((mr.InteractionBits & InteractionBits.BreakUp) == InteractionBits.BreakUp && (mInteraction & InteractionBits.BreakUp) == 0)
			{
				MidlifeCrisisManager.OnHaveBreakup(mParent.SimDescriptionA, mParent.SimDescriptionB);
			}
			mCurrentLtr = mr.CurrentLTR;
			mInteraction = mr.InteractionBits;
		}

		public static void FindAndRemoveBFF(Sim actor, Sim newBFF, bool isPetBFF)
		{
			foreach (Relationship item in Relationship.Get(actor))
			{
				bool isPetRel = item.IsPetRel;
				if ((isPetBFF && !isPetRel) || (!isPetBFF && isPetRel))
				{
					continue;
				}
				SimDescription otherSimDescription = item.GetOtherSimDescription(actor.SimDescription);
				if ((item.LTR.LTRInteractionBits & InteractionBits.BFF) == 0 || otherSimDescription.CreatedSim == newBFF)
				{
					continue;
				}
				item.LTR.RemoveInteractionBit(InteractionBits.BFF);
				if (isPetBFF)
				{
					break;
				}
				item.LTR.UpdateLiking(kBFFLostLikingPenalty);
				otherSimDescription.HasBFF = false;
				item.STC.Update(actor.SimDescription, otherSimDescription, CommodityTypes.Insulting, 50f);
				if (otherSimDescription.CreatedSim != null)
				{
					actor.ShowTNSIfSelectable(LocalizeString("GaveUpBFF", otherSimDescription.CreatedSim, actor), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, actor.ObjectId);
					if (GlobalFunctions.ObjectsWithinRadiusOfEachOther(otherSimDescription.CreatedSim, actor, SocialComponent.BFFDistanceForJealousy) && (otherSimDescription.CreatedSim.RoomId == actor.RoomId || otherSimDescription.CreatedSim.CanSeeObject(actor)))
					{
						otherSimDescription.CreatedSim.BuffManager.AddElement(BuffNames.Betrayed, Origin.FromBFFBetrayal);
						otherSimDescription.CreatedSim.PlayReaction(ReactionTypes.JealousIntense, actor, ReactionSpeed.AfterInteraction);
					}
				}
				break;
			}
		}

		private LongTermRelationship()
		{
		}

		private void ChangeState(LongTermRelationshipTypes newState)
		{
			bool isTravelling = GameStates.IsTravelling;
			bool flag = false;
			if (newState == mCurrentLtr)
			{
				return;
			}
			SimDescription simDescriptionA = mParent.SimDescriptionA;
			SimDescription simDescriptionB = mParent.SimDescriptionB;
			SimDescription partner = simDescriptionA.Partner;
			SimDescription partner2 = simDescriptionB.Partner;
			Genealogy genealogy = simDescriptionA.Genealogy;
			Genealogy genealogy2 = simDescriptionB.Genealogy;
			ulong simDescriptionId = simDescriptionA.SimDescriptionId;
			ulong simDescriptionId2 = simDescriptionB.SimDescriptionId;
			Sim createdSim = simDescriptionA.CreatedSim;
			Sim createdSim2 = simDescriptionB.CreatedSim;
			BuffManager simABuffManager = ((createdSim != null) ? createdSim.BuffManager : null);
			BuffManager simBBuffManager = ((createdSim2 != null) ? createdSim2.BuffManager : null);
			bool flag2 = simDescriptionA.IsPet || simDescriptionB.IsPet;
			if (!flag2)
			{
				AddFianceeActiveTopics(newState, isTravelling, partner, partner2, createdSim, createdSim2);
			}
			LearnAboutRelationshipDecay(newState, isTravelling, simDescriptionA, simDescriptionB, createdSim, createdSim2);
			LongTermRelationshipTypes longTermRelationshipTypes = mCurrentLtr;
			int num = 0;
			LTRData lTRData = LTRData.Get(newState);
			LTRData lTRData2 = LTRData.Get(longTermRelationshipTypes);
			if (!isTravelling && mCurrentLtr != LongTermRelationshipTypes.Undefined)
			{
				int score = lTRData.Score;
				int score2 = lTRData2.Score;
				num = score - score2;
				if (!flag2 && mParent.EitherSimIsPlayerSim() && (float)num > 0f && newState == LongTermRelationshipTypes.GoodFriend)
				{
					Charisma skill = simDescriptionA.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
					Charisma skill2 = simDescriptionB.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
					if ((skill != null && skill.IsBestBestFriend()) || (skill2 != null && skill2.IsBestBestFriend()))
					{
						flag = true;
					}
				}
			}
			if (lTRData == null || lTRData2 == null || lTRData.Group != lTRData2.Group)
			{
				mWhenStateStarted = SimClock.CurrentTime();
			}
			if (!isTravelling)
			{
				if (lTRData.SetsPartner)
				{
					simDescriptionA.SetPartner(simDescriptionB);
				}
				else if (!flag2 && partner == simDescriptionB)
				{
					if (longTermRelationshipTypes == LongTermRelationshipTypes.Spouse)
					{
						MidlifeCrisisManager.OnHaveDivorce(simDescriptionA, simDescriptionB);
					}
					else
					{
						MidlifeCrisisManager.OnHaveBreakup(simDescriptionA, simDescriptionB);
					}
					SocialCallback.BreakUpDescriptionsShared(simDescriptionA, simDescriptionB);
				}
			}
			else if (isTravelling && lTRData.SetsPartner && GameUtils.IsFutureWorld())
			{
				simDescriptionA.SetPartner(simDescriptionB);
			}
			mCurrentLtr = newState;
			bool flag3 = false;
			if (GameStates.DestinationTravelWorld == WorldName.FutureWorld || GameStates.ReturningFromWorld == WorldType.Future)
			{
				flag3 = true;
			}
			if (isTravelling && !flag3)
			{
				return;
			}
			RomanceAndMarriageRelatedLtrUpdates(lTRData, simDescriptionA, simDescriptionB, genealogy, genealogy2, createdSim, createdSim2, simABuffManager, simBBuffManager);
			FriendlyAndNonRomanticLtrUpdates(newState, genealogy, genealogy2, simDescriptionId, simDescriptionId2, createdSim, createdSim2, simABuffManager, simBBuffManager, lTRData);
			if (!flag2 && !CharacterImportOnGameLoad.InProgress && mParent.RomanceVisibilityState != null && lTRData2 != null && lTRData != null && lTRData2.IsRomantic != lTRData.IsRomantic)
			{
				if (lTRData2.IsRomantic)
				{
					mParent.RomanceVisibilityState.CleanVisibilityPoint();
				}
				else
				{
					mParent.RomanceVisibilityState.RestartStartTime();
					mParent.UpdateRomanceVisibilityForRecreatingRomance();
				}
				RomanceVisibilityState.UpdateSimReputation(simDescriptionA, true);
				RomanceVisibilityState.UpdateSimReputation(simDescriptionB, true);
			}
			if (num > 0 && !flag2)
			{
				UpdateCharismaSkill(longTermRelationshipTypes);
			}
			SendRelationshipChangedEvents(longTermRelationshipTypes);
			if (flag)
			{
				ForceChangeState(LongTermRelationshipTypes.BestFriend);
			}
			CheckForLossOfBff(simDescriptionA, simDescriptionB, createdSim, createdSim2, lTRData);
			if (!flag2)
			{
				UpdateCelebrityPoints(simDescriptionA, simDescriptionB, createdSim, createdSim2);
			}
		}

		private void ShouldChangeStateToBFF()
		{
			if (GameStates.IsTravelling || !mParent.IsPetRelationship || mParent.IsPetToPetRelationship || HasInteractionBit(InteractionBits.BFF) || CurrentLTR == LongTermRelationshipTypes.BestFriendsForever)
			{
				return;
			}
			SimDescription simDescriptionA = mParent.SimDescriptionA;
			SimDescription simDescriptionB = mParent.SimDescriptionB;
			TraitManager traitManager;
			if (simDescriptionA.IsPet)
			{
				if (simDescriptionA.PetManager != null && simDescriptionA.PetManager.HasABFFThroughInteraction)
				{
					return;
				}
				traitManager = simDescriptionA.TraitManager;
			}
			else
			{
				if (simDescriptionB.PetManager != null && simDescriptionB.PetManager.HasABFFThroughInteraction)
				{
					return;
				}
				traitManager = simDescriptionB.TraitManager;
			}
			float num = kPetBaseBFFLtrValueThreshold;
			if (traitManager.HasElement(TraitNames.FriendlyPet))
			{
				num += kPetFriendlyLoyalDeltaLtr;
			}
			if (traitManager.HasElement(TraitNames.IndependentPet))
			{
				num += kPetRequireHigherLtrThreshold;
			}
			if (Liking > num && RandomUtil.RandomChance01(kChanceToBecomeBff))
			{
				Sim createdSim = simDescriptionA.CreatedSim;
				Sim createdSim2 = simDescriptionB.CreatedSim;
				if (createdSim != null && createdSim2 != null)
				{
					FindAndRemoveBFF(createdSim, createdSim2, true);
					createdSim.ShowTNSAndPlayStingIfSelectable("sting_pet_best_friends_forever", TNSNames.PetAutonomousBFFTNS, createdSim, createdSim2, null, null, createdSim.IsFemale, createdSim2.IsFemale, createdSim.SimDescription, createdSim2.SimDescription);
				}
				AddInteractionBit(InteractionBits.BFF);
			}
		}

		private static void AddFianceeActiveTopics(LongTermRelationshipTypes newState, bool isTravelling, SimDescription simAPartner, SimDescription simBPartner, Sim simA, Sim simB)
		{
			if (newState == LongTermRelationshipTypes.Fiancee)
			{
				if (!isTravelling)
				{
					EventTracker.SendEvent(EventTypeId.kEngaged, simA, simB);
				}
				if (simA != null)
				{
					ActiveTopic.AddToSim(simA, "Getting Married", simAPartner);
					ActiveTopic.AddToSim(simA, "Announce Engagement", simAPartner);
				}
				if (simB != null)
				{
					ActiveTopic.AddToSim(simB, "Getting Married", simBPartner);
					ActiveTopic.AddToSim(simB, "Announce Engagement", simBPartner);
				}
			}
			else if (!isTravelling)
			{
				switch (newState)
				{
				case LongTermRelationshipTypes.ExSpouse:
				case LongTermRelationshipTypes.Ex:
					EventTracker.SendEvent(EventTypeId.kSplitUp, simA, simB);
					break;
				case LongTermRelationshipTypes.Enemy:
					EventTracker.SendEvent(EventTypeId.kBecameEnemies, simA, simB);
					break;
				}
			}
		}

		private void LearnAboutRelationshipDecay(LongTermRelationshipTypes newState, bool isTravelling, SimDescription simDescriptionA, SimDescription simDescriptionB, Sim simA, Sim simB)
		{
			if (isTravelling || mCurrentLtr == LongTermRelationshipTypes.Undefined)
			{
				return;
			}
			LTRData lTRData = LTRData.Get(mCurrentLtr);
			bool flag = simA != null && simA.IsSelectable;
			bool flag2 = simB != null && simB.IsSelectable;
			bool flag3 = simA != null && simB != null && simA.IsSocializingWith(simB);
			if ((simDescriptionA.DeathStyle != SimDescription.DeathType.None && !simDescriptionA.IsPlayableGhost) || (simDescriptionB.DeathStyle != SimDescription.DeathType.None && !simDescriptionB.IsPlayableGhost))
			{
				return;
			}
			LTRData lTRData2 = LTRData.Get(newState);
			if (!lTRData.IsFriendly || mCurrentLtr == LongTermRelationshipTypes.DistantFriend || (newState != LongTermRelationshipTypes.DistantFriend && (lTRData2.IsFriendly || lTRData2.IsRomantic)))
			{
				return;
			}
			if (flag && !flag2)
			{
				if (!flag3 && !simDescriptionB.IsGhost)
				{
					StyledNotification.Format format = ((simB == null) ? new StyledNotification.Format(Localization.LocalizeString("Gameplay/Socializing/Learn:RelationshipDecayed", simDescriptionB, simDescriptionA), ObjectGuid.InvalidObjectGuid, StyledNotification.NotificationStyle.kGameMessagePositive) : new StyledNotification.Format(Localization.LocalizeString("Gameplay/Socializing/Learn:RelationshipDecayed", simDescriptionB, simDescriptionA), ObjectGuid.InvalidObjectGuid, simB.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive));
					StyledNotification.Show(format);
				}
			}
			else if (!flag && flag2 && !flag3 && !simDescriptionA.IsGhost)
			{
				StyledNotification.Format format2 = ((simA == null) ? new StyledNotification.Format(Localization.LocalizeString("Gameplay/Socializing/Learn:RelationshipDecayed", simDescriptionA, simDescriptionB), ObjectGuid.InvalidObjectGuid, StyledNotification.NotificationStyle.kGameMessagePositive) : new StyledNotification.Format(Localization.LocalizeString("Gameplay/Socializing/Learn:RelationshipDecayed", simDescriptionA, simDescriptionB), ObjectGuid.InvalidObjectGuid, simA.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive));
				StyledNotification.Show(format2);
			}
		}

		private static void PlayDramaticSimReaction(Sim simA, Sim simB)
		{
			if (simA != null && simA.HasTrait(TraitNames.Dramatic))
			{
				simA.PlayReaction(ReactionTypes.JoyousCrying, new InteractionPriority(InteractionPriorityLevel.High), simB, ThoughtBalloonAxis.kLike, ReactionSpeed.NowOrLater);
			}
			if (simB != null && simB.HasTrait(TraitNames.Dramatic))
			{
				simB.PlayReaction(ReactionTypes.JoyousCrying, new InteractionPriority(InteractionPriorityLevel.High), simA, ThoughtBalloonAxis.kLike, ReactionSpeed.NowOrLater);
			}
		}

		private void RomanceAndMarriageRelatedLtrUpdates(LTRData ltrData, SimDescription simDescriptionA, SimDescription simDescriptionB, Genealogy simAGenealogy, Genealogy simBGenealogy, Sim simA, Sim simB, BuffManager simABuffManager, BuffManager simBBuffManager)
		{
			if (ltrData.IsRomantic)
			{
				if (simDescriptionA.IsPet && simDescriptionB.IsPet)
				{
					if (simDescriptionA.AdultOrAbove && simDescriptionB.AdultOrAbove)
					{
						simAGenealogy.Marry(simDescriptionB.Genealogy);
					}
					return;
				}
				simDescriptionA.SetFirstRomance(simDescriptionB);
				simDescriptionB.SetFirstRomance(simDescriptionA);
				switch (mCurrentLtr)
				{
				case LongTermRelationshipTypes.Spouse:
					PlayDramaticSimReaction(simA, simB);
					EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kMarriage, simDescriptionA, simB));
					EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kMarriage, simDescriptionB, simA));
					EventTracker.SendEvent(new SawMarriedSimEvent(simA, simB, true));
					EventTracker.SendEvent(new SawMarriedSimEvent(simB, simA, true));
					simAGenealogy.Marry(simDescriptionB.Genealogy);
					break;
				case LongTermRelationshipTypes.Fiancee:
					PlayDramaticSimReaction(simA, simB);
					EventTracker.SendEvent(EventTypeId.kEngaged, simA, simB);
					EventTracker.SendEvent(EventTypeId.kEngaged, simB, simA);
					simAGenealogy.Marry(simBGenealogy);
					simAGenealogy.PartnerType = PartnerType.Fiance;
					break;
				case LongTermRelationshipTypes.Partner:
					if (simDescriptionA.YoungAdultOrAbove && simDescriptionB.YoungAdultOrAbove)
					{
						simAGenealogy.Marry(simBGenealogy);
						simAGenealogy.PartnerType = PartnerType.BGFriend;
					}
					break;
				}
				mParent.UpdateRomanceVisibilityForBrandNewRomance();
			}
			else
			{
				if (simABuffManager != null)
				{
					simABuffManager.RemoveElement(BuffNames.FirstRomance);
				}
				if (simBBuffManager != null)
				{
					simBBuffManager.RemoveElement(BuffNames.FirstRomance);
				}
			}
		}

		private void FriendlyAndNonRomanticLtrUpdates(LongTermRelationshipTypes newState, Genealogy simAGenealogy, Genealogy simBGenealogy, ulong simASimDescriptionId, ulong simBSimDescriptionId, Sim simA, Sim simB, BuffManager simABuffManager, BuffManager simBBuffManager, LTRData newStateLtrData)
		{
			if (newStateLtrData.IsFriendly)
			{
				if ((mInteraction & InteractionBits.HaveBeenFriends) == 0)
				{
					if (!simAGenealogy.IsBloodRelated(simBGenealogy))
					{
						if (simABuffManager != null)
						{
							simABuffManager.AddElement(BuffNames.NewFriend, Origin.FromSocialization, simBSimDescriptionId);
							Tutorialette.TriggerLesson(Lessons.Relationships, simA);
						}
						if (simBBuffManager != null)
						{
							simBBuffManager.AddElement(BuffNames.NewFriend, Origin.FromSocialization, simASimDescriptionId);
							Tutorialette.TriggerLesson(Lessons.Relationships, simB);
						}
					}
				}
				else
				{
					if (simABuffManager != null)
					{
						simABuffManager.RemoveElement(BuffNames.LostAFriend, simBSimDescriptionId);
					}
					if (simBBuffManager != null)
					{
						simBBuffManager.RemoveElement(BuffNames.LostAFriend, simASimDescriptionId);
					}
				}
				AddInteractionBit(InteractionBits.HaveBeenFriends);
				switch (newState)
				{
				case LongTermRelationshipTypes.BestFriend:
				case LongTermRelationshipTypes.BestFriendsForever:
					AddInteractionBit(InteractionBits.HaveBeenBestFriends);
					break;
				case LongTermRelationshipTypes.OldFriend:
					break;
				}
			}
			else
			{
				if (newStateLtrData.IsRomantic || (mInteraction & InteractionBits.HaveBeenFriends) == 0 || (mInteraction & InteractionBits.HaveLostFriendship) != 0)
				{
					return;
				}
				Origin origin = Origin.FromSocialization;
				if (simA != null)
				{
					if (simA.Conversation == null || !simA.Conversation.ContainsSim(simB))
					{
						origin = Origin.FromNeglect;
					}
					simABuffManager.AddElement(BuffNames.LostAFriend, origin, simBSimDescriptionId);
					simABuffManager.RemoveElement(BuffNames.NewFriend, simBSimDescriptionId);
					if (simA.TraitManager.HasElement(TraitNames.BroodingTrait))
					{
						simA.Motives.SetValue(CommodityKind.Social, TraitTuning.kBroodingSocialValueOnLoseFriend, 0.01f);
						simABuffManager.AddElement(BuffNames.Misunderstood, origin);
					}
				}
				if (simBBuffManager != null)
				{
					simBBuffManager.AddElement(BuffNames.LostAFriend, origin, simASimDescriptionId);
					simBBuffManager.RemoveElement(BuffNames.NewFriend, simASimDescriptionId);
					if (simB.TraitManager.HasElement(TraitNames.BroodingTrait))
					{
						simB.Motives.SetValue(CommodityKind.Social, TraitTuning.kBroodingSocialValueOnLoseFriend, 0.01f);
						simBBuffManager.AddElement(BuffNames.Misunderstood, origin);
					}
				}
				AddInteractionBit(InteractionBits.HaveLostFriendship);
			}
		}

		private void UpdateHauntedSimGhostRelationship(Sim simA, Sim simB)
		{
			if (simA == null || simB == null)
			{
				return;
			}
			if (simA.BuffManager.HasElement(BuffNames.Haunted))
			{
				BuffHaunted.BuffInstanceHaunted buffInstanceHaunted = simA.BuffManager.GetElement(BuffNames.Haunted) as BuffHaunted.BuffInstanceHaunted;
				if (buffInstanceHaunted != null && buffInstanceHaunted.mUrnStone != null && buffInstanceHaunted.mUrnStone.MyGhost == simB && buffInstanceHaunted.AreHauntedNewlyFriends())
				{
					simA.BuffManager.RemoveElement(BuffNames.Haunted);
				}
			}
			else if (simB.BuffManager.HasElement(BuffNames.Haunted))
			{
				BuffHaunted.BuffInstanceHaunted buffInstanceHaunted2 = simB.BuffManager.GetElement(BuffNames.Haunted) as BuffHaunted.BuffInstanceHaunted;
				if (buffInstanceHaunted2 != null && buffInstanceHaunted2.mUrnStone != null && buffInstanceHaunted2.mUrnStone.MyGhost == simA && buffInstanceHaunted2.AreHauntedNewlyFriends())
				{
					simB.BuffManager.RemoveElement(BuffNames.Haunted);
				}
			}
		}

		private void CheckForLossOfBff(SimDescription simDescriptionA, SimDescription simDescriptionB, Sim simA, Sim simB, LTRData newStateLtrData)
		{
			if ((mInteraction & InteractionBits.BFF) == 0 || (newStateLtrData.IsPositive && (newStateLtrData.IsRomantic || newStateLtrData.RelationshipClass == LTRData.RelationshipClassification.High)))
			{
				return;
			}
			RemoveInteractionBit(InteractionBits.BFF);
			bool isPet = simDescriptionA.IsPet;
			bool isPet2 = simDescriptionB.IsPet;
			if (isPet || isPet2)
			{
				if (isPet)
				{
					simDescriptionA.PetManager.HasABFFThroughInteraction = false;
				}
				if (isPet2)
				{
					simDescriptionB.PetManager.HasABFFThroughInteraction = false;
				}
				return;
			}
			simDescriptionA.HasBFF = false;
			simDescriptionB.HasBFF = false;
			if (simA != null)
			{
				simA.ShowTNSIfSelectable(LocalizeString("BFFLost", simDescriptionB, simDescriptionA), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, simA.ObjectId);
			}
			if (simB != null)
			{
				simB.ShowTNSIfSelectable(LocalizeString("BFFLost", simDescriptionA, simDescriptionB), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, simB.ObjectId);
			}
		}

		private void UpdateCelebrityPoints(SimDescription simDescriptionA, SimDescription simDescriptionB, Sim simA, Sim simB)
		{
			uint points;
			if (simA != null && simB != null && !CharacterImportOnGameLoad.InProgress && !(mLiking < mHighestLiking) && CelebrityManager.TryGetBonusCelebrityPoints(mCurrentLtr, out points))
			{
				uint effectiveCelebrityPoints;
				if (simDescriptionB.IsCelebrity && simA.IsSelectable && CelebrityManager.TryGetEffectiveCelebrityPointsForLtrUpdate(simDescriptionA, simDescriptionB, points, out effectiveCelebrityPoints))
				{
					simA.CelebrityManager.AddPoints(effectiveCelebrityPoints);
				}
				if (simDescriptionA.IsCelebrity && simB.IsSelectable && CelebrityManager.TryGetEffectiveCelebrityPointsForLtrUpdate(simDescriptionB, simDescriptionA, points, out effectiveCelebrityPoints))
				{
					simB.CelebrityManager.AddPoints(effectiveCelebrityPoints);
				}
			}
		}

		private void UpdateCharismaSkill(LongTermRelationshipTypes oldState)
		{
			SimDescription simDescriptionA = mParent.SimDescriptionA;
			SimDescription simDescriptionB = mParent.SimDescriptionB;
			switch (oldState)
			{
			case LongTermRelationshipTypes.Undefined:
			case LongTermRelationshipTypes.Stranger:
				if (mCurrentLtr == LongTermRelationshipTypes.Acquaintance)
				{
					simDescriptionA.CharismaStats.KnownSims++;
					Charisma.CheckForNewLifetimeOpp(simDescriptionA);
					simDescriptionB.CharismaStats.KnownSims++;
					Charisma.CheckForNewLifetimeOpp(simDescriptionB);
					Charisma skill = simDescriptionA.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
					Charisma skill2 = simDescriptionB.SkillManager.GetSkill<Charisma>(SkillNames.Charisma);
					if ((skill != null && skill.IsCelebrity()) || (skill2 != null && skill2.IsCelebrity()))
					{
						mLiking += Charisma.kLtrBoostForCelebrity;
					}
				}
				break;
			}
			simDescriptionA.SkillManager.UpdateSkillProgress(SkillNames.Charisma);
			simDescriptionB.SkillManager.UpdateSkillProgress(SkillNames.Charisma);
			Sim createdSim = simDescriptionA.CreatedSim;
			Sim createdSim2 = simDescriptionB.CreatedSim;
			if (createdSim != null)
			{
				createdSim.RemoveExitReason(ExitReason.MaxSkillPointsReached);
			}
			if (createdSim2 != null)
			{
				createdSim2.RemoveExitReason(ExitReason.MaxSkillPointsReached);
			}
		}

		private void SendRelationshipChangedEvents(LongTermRelationshipTypes oldState)
		{
			Sim createdSim = mParent.SimDescriptionA.CreatedSim;
			if (createdSim != null)
			{
				EventTracker.SendEvent(new RelationshipLTRChangedEvent(EventTypeId.kRelationshipLTRChanged, createdSim, mParent.SimDescriptionB, mParent, oldState));
			}
			Sim createdSim2 = mParent.SimDescriptionB.CreatedSim;
			if (createdSim2 != null)
			{
				EventTracker.SendEvent(new RelationshipLTRChangedEvent(EventTypeId.kRelationshipLTRChanged, createdSim2, mParent.SimDescriptionA, mParent, oldState));
			}
		}

		private bool RelationshipIsInappropriate(LTRData data)
		{
			return RelationshipIsInappropriate(data, mParent.SimDescriptionA, mParent.SimDescriptionB, CurrentLTR);
		}

		private static bool RelationshipIsInappropriate(LTRData data, IMiniSimDescription a, IMiniSimDescription b, LongTermRelationshipTypes currentLTR)
		{
			if (!data.IsAllowedForPets && (a.Species != CASAgeGenderFlags.Human || b.Species != CASAgeGenderFlags.Human))
			{
				return true;
			}
			if (!data.IsRomantic)
			{
				return false;
			}
			if ((a.Age == CASAgeGenderFlags.Teen && b.Age != CASAgeGenderFlags.Teen && b.Age != CASAgeGenderFlags.YoungAdult) || (b.Age == CASAgeGenderFlags.Teen && a.Age != CASAgeGenderFlags.Teen && a.Age != CASAgeGenderFlags.YoungAdult))
			{
				return true;
			}
			if ((a.Age == CASAgeGenderFlags.Teen && b.Age == CASAgeGenderFlags.YoungAdult) || (b.Age == CASAgeGenderFlags.Teen && a.Age == CASAgeGenderFlags.YoungAdult))
			{
				return currentLTR != data.Name;
			}
			if ((a.TeenOrBelow && b.YoungAdultOrAbove) || (b.TeenOrBelow && a.YoungAdultOrAbove))
			{
				return true;
			}
			if (a.ChildOrBelow || b.ChildOrBelow)
			{
				return true;
			}
			return false;
		}

		private LongTermRelationshipTypes UpdateState()
		{
			return CalculateLTRState(mInteraction, mLiking, mCurrentLtr, mWhenStateStarted, mParent.SimDescriptionA.Genealogy, mParent.SimDescriptionB.Genealogy);
		}

		public static LongTermRelationshipTypes CalculateLTRState(InteractionBits interactionBits, float currentLiking, LongTermRelationshipTypes currentLTR, DateAndTime whenStateStarted, Genealogy simAGenealogy, Genealogy simBGenealogy)
		{
			IMiniSimDescription iMiniSimDescription = simAGenealogy.IMiniSimDescription;
			IMiniSimDescription iMiniSimDescription2 = simBGenealogy.IMiniSimDescription;
			bool flag = iMiniSimDescription.Species != CASAgeGenderFlags.Human || iMiniSimDescription2.Species != CASAgeGenderFlags.Human;
			if (flag && currentLiking < kPetEnemyThreshold)
			{
				return LongTermRelationshipTypes.Enemy;
			}
			foreach (LongTermRelationshipTypes allState in LTRData.AllStates)
			{
				LTRData lTRData = LTRData.Get(allState);
				if (RelationshipIsInappropriate(lTRData, iMiniSimDescription, iMiniSimDescription2, currentLTR))
				{
					continue;
				}
				int liking = lTRData.Liking;
				if (liking != 0)
				{
					if (allState == LongTermRelationshipTypes.BestFriendsForever && flag)
					{
						LTRData lTRData2 = LTRData.Get(LongTermRelationshipTypes.Friend);
						liking = lTRData2.Liking;
					}
					if ((liking < 0 && currentLiking > (float)liking) || (liking > 0 && currentLiking < (float)liking))
					{
						continue;
					}
				}
				if (lTRData.InteractionBits != InteractionBits.None && (interactionBits & lTRData.InteractionBits) == 0)
				{
					continue;
				}
				if (lTRData.RelationshipLength != 0)
				{
					int num = (int)SimClock.ElapsedTime(TimeUnit.Days, whenStateStarted);
					if (lTRData.RelationshipLength > num)
					{
						continue;
					}
				}
				if (allState != LongTermRelationshipTypes.OldFriend || !simAGenealogy.IsBloodRelated(simBGenealogy))
				{
					return allState;
				}
			}
			return LongTermRelationshipTypes.Stranger;
		}

		private void ChangeBitsForState(LongTermRelationshipTypes newState)
		{
			LTRData lTRData = LTRData.Get(newState);
			if (lTRData.InteractionBits != InteractionBits.None)
			{
				AddInteractionBit(lTRData.InteractionBits);
			}
		}

		private float GetLikingChange(ShortTermContextTypes shortTermContext)
		{
			return STCData.GetCommodityChange(shortTermContext, mLiking);
		}

		private void UpdateUI()
		{
			mParent.UpdateSocializingUI();
		}

		public static void LoadCrossSpeciesRelationshipData()
		{
			sCrossSpeciesPositiveModData = new PairedListDictionary<CrossSpeciesKey, float>();
			sCrossSpeciesNegativeModData = new PairedListDictionary<CrossSpeciesKey, float>();
			ParseCrossSpeciesRelationshipData("Positive", sCrossSpeciesPositiveModData);
			ParseCrossSpeciesRelationshipData("Negative", sCrossSpeciesNegativeModData);
		}

		private static void ParseCrossSpeciesRelationshipData(string tabName, PairedListDictionary<CrossSpeciesKey, float> crossSpeciesDictionary)
		{
			XmlDbData xmlDbData = XmlDbData.ReadData("CrossSpeciesRelationships");
			if (xmlDbData == null)
			{
				return;
			}
			XmlDbTable value = null;
			xmlDbData.Tables.TryGetValue(tabName, out value);
			foreach (XmlDbRow row in value.Rows)
			{
				CASAGSAvailabilityFlags a = ParserFunctions.ParseAllowableAgeSpecies(row, "SpeciesA");
				CASAGSAvailabilityFlags b = ParserFunctions.ParseAllowableAgeSpecies(row, "SpeciesB");
				CrossSpeciesKey key = new CrossSpeciesKey(a, b);
				float value2 = row.GetFloat("Modifier", 1f);
				crossSpeciesDictionary.Add(new KeyValuePair<CrossSpeciesKey, float>(key, value2));
			}
		}

		public static float GetCrossSpeciesRelationshipModifier(bool isPositiveChange, CASAgeGenderFlags speciesA, CASAgeGenderFlags speciesB)
		{
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				PairedListDictionary<CrossSpeciesKey, float> pairedListDictionary = (isPositiveChange ? sCrossSpeciesPositiveModData : sCrossSpeciesNegativeModData);
				float value;
				if (pairedListDictionary.TryGetValue(new CrossSpeciesKey(speciesA, speciesB), out value))
				{
					return value;
				}
			}
			return 1f;
		}

		[LoadField("mCurrentLTR")]
		private void LoadFieldCurrentLTR(string ltr)
		{
			mCurrentLtr = Relationship.GetLtrEnumValue(ltr);
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			writer.WriteFloat(1730364821u, mLiking);
			writer.WriteInt32(1218769037u, mLastLikingChangeWhen);
			writer.WriteFloat(2842422297u, mLastChange);
			writer.WriteFloat(2842422304u, mHighestLiking);
			writer.WriteInt64(2228626419u, mWhenStateStarted.Ticks);
			writer.WriteString(413140402u, mCurrentLtr.ToString());
			writer.WriteUint32(1868716923u, (uint)mInteraction);
			return true;
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			reader.ReadFloat(1730364821u, out mLiking, 0f);
			reader.ReadInt32(1218769037u, out mLastLikingChangeWhen, 0);
			reader.ReadFloat(2842422297u, out mLastChange, 0f);
			reader.ReadFloat(2842422304u, out mHighestLiking, -100f);
			reader.ReadInt64(2228626419u, out mWhenStateStarted.Ticks, 0L);
			string value;
			reader.ReadString(413140402u, out value, "");
			mCurrentLtr = Relationship.GetLtrEnumValue(value);
			uint value2;
			reader.ReadUint32(1868716923u, out value2, 0u);
			mInteraction = (InteractionBits)value2;
			LongTermRelationshipTypes newState = UpdateState();
			mCurrentLtr = LongTermRelationshipTypes.Undefined;
			ChangeState(newState);
			return true;
		}
	}
}
