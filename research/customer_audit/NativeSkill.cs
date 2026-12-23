using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Rewards;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Skills
{
	[Persistable]
	public class Skill : IHasGuid<SkillNames>, IExportableContent, ISkillJournalEntry
	{
		[Persistable(false)]
		public class NonPersistableSkillData
		{
			public string Name;

			public string ThoughtBalloonTopicString;

			public int MaxSkillLevel;

			public int[] PointsForNextLevel;

			public SkillCategory SkillCategory;

			public CommodityKind Commodity;

			public bool AlwaysDisplayLevelUpTns;

			public string[] LevelUpStrings;

			public string Description;

			public CASAGSAvailabilityFlags AvailableAgeSpecies;

			public string DreamsAndPromisesIcon;

			public ResourceKey DreamsAndPromisesIconKey;

			public ResourceKey IconKey;

			public ResourceKey SkillUIIconKey;

			public bool LogicSkillBoost;

			public ProductVersion SkillProductVersion;

			public double SkillVersion;
		}

		[Persistable(false)]
		public delegate void SkillLevelUpCallback(int skillLevel);

		private const string sLocalizationKey = "Gameplay/Skills/Skill";

		private const uint kHashSkillLevel = 1501738158u;

		private const uint kHashSkillPoints = 2627064505u;

		private const uint kHashSkillGainRate = 3502711471u;

		private const uint kHashGenericSkill = 2557388559u;

		private const uint kHashOppsShown = 4108196078u;

		[TunableComment("Range: (0-10).  Description:  Skill level at which a Sim is doing 'Expert' animations.")]
		[Tunable]
		private static int kSkillLevelForExpertAnimations = 10;

		[Tunable]
		[TunableComment("Range: (0-10).  Description:  Skill level at which a Sim is doing 'Skilled' animations.")]
		private static int kSkillLevelForSkilledAnimations = 8;

		[TunableComment("Range: (0-10).  Description:  Skill level at which a Sim is doing 'Normal' animations.")]
		[Tunable]
		private static int kSkillLevelForNormalAnimations = 5;

		[Tunable]
		[TunableComment("Range: (0-10).  Description:  Skill level at which a Sim is doing 'Novice' animations.")]
		private static int kSkillLevelForNoviceAnimations = 2;

		[Tunable]
		[TunableComment("Range: (0 ...).  Description:  Fairy acquiring 'Fairy skills' speed multiplier.")]
		private static int kSkillLevelBumpMultiplierForFairies = 2;

		[TunableComment("Modifier for bot making skill when Vgnome is nearby (0.25 = 25% faster) - PAB")]
		[Tunable]
		private static float kVGnomeBotSkillMultiplierBoost = 0.25f;

		[Tunable]
		[TunableComment("Modifier for future skill when Vgnome is nearby (0.25 = 25% faster) - PAB")]
		private static float kVGnomeFutureSkillMultiplierBoost = 0.25f;

		[Tunable]
		[TunableComment("Max distance for a Vgnome nearby to have an effect on the sim's skill multipliers - PAB")]
		private static float kMaxGnomeDistance = 1f;

		[TunableComment("Fairy Skills that have multiplier.")]
		[Tunable]
		private static SkillNames[] kFairySkills = new SkillNames[9]
		{
			SkillNames.Gardening,
			SkillNames.Painting,
			SkillNames.Sculpting,
			SkillNames.Dancing,
			SkillNames.Entertainer,
			SkillNames.Guitar,
			SkillNames.BassGuitar,
			SkillNames.Drums,
			SkillNames.Piano
		};

		protected SkillNames mSkillGuid;

		protected SimDescription mSkillOwner;

		public int SkillLevel;

		public float SkillPoints;

		public float SkillGainRate;

		[Persistable(false)]
		protected NonPersistableSkillData mNonPersistableData;

		private List<bool> mLifetimeOppsShown;

		private List<ISkillCallbackUser> callbackObjects = new List<ISkillCallbackUser>();

		public SkillNames Guid
		{
			get
			{
				return mSkillGuid;
			}
			set
			{
				mSkillGuid = value;
			}
		}

		public static int SkillLevelBumpMultiplierForFairies
		{
			get
			{
				return kSkillLevelBumpMultiplierForFairies;
			}
		}

		public static float VGnomeBotSkillMultiplierBoost
		{
			get
			{
				return kVGnomeBotSkillMultiplierBoost;
			}
		}

		public static float VGnomeFutureSkillMultiplierBoost
		{
			get
			{
				return kVGnomeFutureSkillMultiplierBoost;
			}
		}

		public NonPersistableSkillData NonPersistableData
		{
			get
			{
				return mNonPersistableData;
			}
			set
			{
				mNonPersistableData = value;
			}
		}

		public string Name
		{
			get
			{
				if (mNonPersistableData == null)
				{
					return string.Format("[bad skill data] {0}", mSkillGuid.ToString());
				}
				if (SkillOwner != null)
				{
					return Localization.LocalizeString(SkillOwner.IsFemale, mNonPersistableData.Name);
				}
				return Localization.LocalizeString(mNonPersistableData.Name);
			}
		}

		public string Description
		{
			get
			{
				if (IsRobotOverride())
				{
					return Localization.LocalizeString(SkillOwner.IsFemale, "Ui/Caption/HUD/SkillJournal:TraitChipSkillMessage", Name, TraitChip.GetTraitChipNameForSkill((int)Guid));
				}
				return Localization.LocalizeString(SkillOwner.IsFemale, mNonPersistableData.Description, SkillOwner);
			}
		}

		public virtual string AdditionalDescription
		{
			get
			{
				return string.Empty;
			}
		}

		public string ThoughtBalloonTopicString
		{
			get
			{
				return mNonPersistableData.ThoughtBalloonTopicString;
			}
		}

		public double SkillVersion
		{
			get
			{
				return mNonPersistableData.SkillVersion;
			}
		}

		public ResourceKey IconKey
		{
			get
			{
				return mNonPersistableData.IconKey;
			}
		}

		public ResourceKey SkillUIIconKey
		{
			get
			{
				return NonPersistableData.SkillUIIconKey;
			}
		}

		public int MaxSkillLevel
		{
			get
			{
				return mNonPersistableData.MaxSkillLevel;
			}
		}

		public int[] PointsForNextLevel
		{
			get
			{
				return mNonPersistableData.PointsForNextLevel;
			}
		}

		public string[] LevelUpStrings
		{
			get
			{
				return mNonPersistableData.LevelUpStrings;
			}
		}

		public SkillCategory SkillCategory
		{
			get
			{
				return mNonPersistableData.SkillCategory;
			}
		}

		public CommodityKind Commodity
		{
			get
			{
				return mNonPersistableData.Commodity;
			}
		}

		public CASAGSAvailabilityFlags AvailableAgeSpecies
		{
			get
			{
				return mNonPersistableData.AvailableAgeSpecies;
			}
		}

		public ResourceKey DreamsAndPromisesIconKey
		{
			get
			{
				return mNonPersistableData.DreamsAndPromisesIconKey;
			}
		}

		public SimDescription SkillOwner
		{
			get
			{
				return mSkillOwner;
			}
			set
			{
				if (mSkillOwner == null)
				{
					mSkillOwner = value;
				}
			}
		}

		public bool GatedFromLevelingUp
		{
			get
			{
				if (SkillLevel < mNonPersistableData.PointsForNextLevel.Length)
				{
					return SkillPoints >= (float)mNonPersistableData.PointsForNextLevel[SkillLevel];
				}
				return false;
			}
		}

		public bool SkillGetUpdates
		{
			get
			{
				return SkillGainRate > 0f;
			}
		}

		public bool IsHiddenWithSkillProgress
		{
			get
			{
				return HasCategory(SkillCategory.HiddenWithSkillProgress);
			}
		}

		public string ImageName
		{
			get
			{
				return "w_generic_skill_r2";
			}
		}

		int ISkillJournalEntry.SkillGuid
		{
			get
			{
				return (int)mSkillGuid;
			}
		}

		int ISkillJournalEntry.SkillLevel
		{
			get
			{
				return SkillLevel;
			}
		}

		int ISkillJournalEntry.MaxSkillLevel
		{
			get
			{
				return mNonPersistableData.MaxSkillLevel;
			}
		}

		public virtual string HintText
		{
			get
			{
				return null;
			}
		}

		public float Progress
		{
			get
			{
				if (SkillLevel != mNonPersistableData.MaxSkillLevel)
				{
					int num = mNonPersistableData.PointsForNextLevel[SkillLevel];
					if (SkillLevel > 0)
					{
						int num2 = mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
						return (SkillPoints - (float)num2) / (float)(num - num2);
					}
					if (num > 0)
					{
						return SkillPoints / (float)num;
					}
				}
				return 0f;
			}
		}

		public virtual List<ITrackedStat> TrackedStats
		{
			get
			{
				return null;
			}
		}

		public virtual List<ILifetimeOpportunity> LifetimeOpportunities
		{
			get
			{
				return null;
			}
		}

		public virtual List<ObjectPicker.TabInfo> SecondaryTabs
		{
			get
			{
				return null;
			}
		}

		public event SkillLevelUpCallback SkillLevelUpEvent;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Skills/Skill:" + name, parameters);
		}

		private static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, "Gameplay/Skills/Skill:" + name, parameters);
		}

		public static string GetLocalizedSkillName(SkillNames skill, ISimDescription actor)
		{
			Skill staticSkill = SkillManager.GetStaticSkill(skill);
			return Localization.LocalizeString(actor.IsFemale, staticSkill.mNonPersistableData.Name, actor);
		}

		public void ChangeSkillProgress(float progress)
		{
			float num = 0f;
			if (SkillLevel != mNonPersistableData.MaxSkillLevel)
			{
				int num2 = mNonPersistableData.PointsForNextLevel[SkillLevel];
				if (SkillLevel > 0)
				{
					int num3 = mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
					num = (float)num3 + progress * (float)(num2 - num3) - SkillPoints;
				}
				else if (num2 > 0)
				{
					num = progress * (float)num2 - SkillPoints;
				}
			}
			if (num != 0f)
			{
				AddPoints(num / ComputeSkillGainMod());
			}
		}

		public virtual List<ObjectPicker.HeaderInfo> HeaderInfo(int page)
		{
			return null;
		}

		public virtual void CreateSkillJournalInfo()
		{
		}

		public bool TestForNewLifetimeOpp()
		{
			bool result = false;
			Sim createdSim = mSkillOwner.CreatedSim;
			if (createdSim != null && createdSim.IsSelectable)
			{
				if (createdSim.IsEP11Bot && createdSim.SimDescription.TraitChipManager != null && !createdSim.SimDescription.TraitChipManager.HasElement(7uL))
				{
					return false;
				}
				List<ILifetimeOpportunity> lifetimeOpportunities = LifetimeOpportunities;
				int count = lifetimeOpportunities.Count;
				if (mLifetimeOppsShown == null)
				{
					mLifetimeOppsShown = new List<bool>(count);
					for (int i = 0; i < count; i++)
					{
						mLifetimeOppsShown.Add(false);
					}
				}
				else
				{
					int count2 = mLifetimeOppsShown.Count;
					if (count2 < count)
					{
						for (int j = count2; j < count; j++)
						{
							mLifetimeOppsShown.Add(false);
						}
					}
					else if (count2 > count)
					{
						mLifetimeOppsShown.RemoveRange(count, count2 - count);
					}
				}
				for (int k = 0; k < count; k++)
				{
					if (mLifetimeOppsShown[k] || !lifetimeOpportunities[k].Completed)
					{
						continue;
					}
					mLifetimeOppsShown[k] = true;
					if (IsVisibleInUI())
					{
						ObjectGuid objectId = createdSim.ObjectId;
						StyledNotification.Format format = new StyledNotification.Format(lifetimeOpportunities[k].AchievedDescription, ObjectGuid.InvalidObjectGuid, objectId, StyledNotification.NotificationStyle.kGameMessagePositive);
						StyledNotification.Show(format);
						Audio.StartObjectSound(objectId, GetLifetimeOpportunityAudioStingName(), false);
						Sim createdSim2 = SkillOwner.CreatedSim;
						if (createdSim2 != null)
						{
							EventTracker.SendEvent(new HasGuidEvent<SkillNames>(EventTypeId.kCompletedSkillAchievement, createdSim2, this));
						}
					}
					result = true;
				}
			}
			return result;
		}

		protected virtual string GetLifetimeOpportunityAudioStingName()
		{
			return "sting_lifetime_opp_success";
		}

		protected Skill()
		{
			CreateSkillJournalInfo();
		}

		public Skill(SkillNames guid)
		{
			mSkillGuid = guid;
		}

		public void RegisterForSkillLevelUpEvent(SkillLevelUpCallback callback, ISkillCallbackUser callbackOwner)
		{
			SkillLevelUpEvent = (SkillLevelUpCallback)Delegate.Combine(SkillLevelUpEvent, callback);
			callbackObjects.Contains(callbackOwner);
			callbackObjects.Add(callbackOwner);
		}

		public void UnRegisterForSkillLevelUpEvent(SkillLevelUpCallback callback, ISkillCallbackUser callbackOwner)
		{
			SkillLevelUpEvent = (SkillLevelUpCallback)Delegate.Remove(SkillLevelUpEvent, callback);
			callbackObjects.Remove(callbackOwner);
		}

		public virtual void InitSkill()
		{
		}

		protected bool DoSkillBoostFromPreviousSkill(SkillNames skillName)
		{
			int initialSkillLevel = 0;
			if (SkillBoostFromPreviousSkill(skillName, out initialSkillLevel))
			{
				SkillLevel = initialSkillLevel;
				SkillPoints = mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
				return true;
			}
			return false;
		}

		protected bool DoAdditionalSkillBoostFromPreviousSkill(SkillNames skillName)
		{
			int initialSkillLevel = 0;
			if (SkillBoostFromPreviousSkill(skillName, out initialSkillLevel))
			{
				SkillLevel += initialSkillLevel;
				SkillPoints += mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
				return true;
			}
			return false;
		}

		protected bool SkillBoostFromPreviousSkill(SkillNames skillName, out int initialSkillLevel)
		{
			initialSkillLevel = SkillOwner.SkillManager.GetSkillLevel(skillName);
			return initialSkillLevel > 0;
		}

		public virtual void OnSkillAddition(bool suppressTNS)
		{
			if (!IsRobotOverride())
			{
				EventTracker.SendEvent(new HasGuidEvent<SkillNames>(EventTypeId.kSkillLearnedSkill, SkillOwner.CreatedSim, this));
			}
		}

		public virtual bool OnLoadFixup()
		{
			Skill staticSkill = SkillManager.GetStaticSkill(mSkillGuid);
			if (staticSkill != null)
			{
				mNonPersistableData = staticSkill.mNonPersistableData;
				if (!GameUtils.IsInstalled(mNonPersistableData.SkillProductVersion))
				{
					return false;
				}
				if (Guid == SkillNames.Diving && SkillLevel > MaxSkillLevel)
				{
					return false;
				}
				if (SkillLevel < MaxSkillLevel)
				{
					int num = 0;
					int num2 = 0;
					num2 = mNonPersistableData.PointsForNextLevel[SkillLevel];
					if (SkillLevel > 0)
					{
						num = mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
					}
					if (SkillPoints < (float)num)
					{
						SkillPoints = num;
					}
					if (SkillPoints >= (float)num2)
					{
						SkillPoints = num2 - 1;
					}
				}
				for (int num3 = callbackObjects.Count - 1; num3 >= 0; num3--)
				{
					ISkillCallbackUser skillCallbackUser = callbackObjects[num3];
					if (skillCallbackUser == null)
					{
						callbackObjects.RemoveAt(num3);
					}
					else
					{
						SkillLevelUpCallback skillCallback = skillCallbackUser.GetSkillCallback();
						if (skillCallback == null)
						{
							callbackObjects.RemoveAt(num3);
						}
						else
						{
							SkillLevelUpEvent = (SkillLevelUpCallback)Delegate.Remove(SkillLevelUpEvent, skillCallback);
							SkillLevelUpEvent = (SkillLevelUpCallback)Delegate.Combine(SkillLevelUpEvent, skillCallback);
						}
					}
				}
				return true;
			}
			return false;
		}

		public virtual bool ParseSkillData(XmlDbTable skillData)
		{
			return true;
		}

		public virtual Skill Clone(SimDescription owner)
		{
			Skill skill = MemberwiseClone() as Skill;
			skill.mSkillOwner = owner;
			skill.CreateSkillJournalInfo();
			return skill;
		}

		public virtual void OnInstantiated()
		{
		}

		public void ClearCategories()
		{
			NonPersistableSkillData nonPersistableSkillData = mNonPersistableData;
			SkillCategory skillCategory = nonPersistableSkillData.SkillCategory;
			nonPersistableSkillData.SkillCategory = SkillCategory.None;
		}

		public void AddCategoryToSkill(SkillCategory cat)
		{
			mNonPersistableData.SkillCategory |= cat;
		}

		public void RemoveCategoryFromSkill(SkillCategory cat)
		{
			mNonPersistableData.SkillCategory &= ~cat;
		}

		public bool HasCategory(SkillCategory cat)
		{
			return (mNonPersistableData.SkillCategory & cat) != 0;
		}

		public bool IsHiddenSkill()
		{
			return IsHiddenSkill(mSkillOwner.GetCASAGSAvailabilityFlags());
		}

		public virtual bool IsHiddenSkill(CASAGSAvailabilityFlags ageSpecies)
		{
			if (ageSpecies != (ageSpecies & AvailableAgeSpecies))
			{
				return true;
			}
			return HasCategory(SkillCategory.Hidden);
		}

		public virtual bool IsVisibleInUI()
		{
			if (!IsHiddenSkill())
			{
				return SkillLevel >= 1;
			}
			return false;
		}

		public virtual bool IsVisibleInJournal()
		{
			return IsVisibleInUI();
		}

		public bool IsRobotOverride()
		{
			bool flag = mSkillOwner.IsEP11Bot && mSkillOwner.SkillManager.IsRobotOverrideSkill(this);
			if (mSkillOwner.TraitChipManager != null && mSkillOwner.TraitChipManager.HasElement(7uL))
			{
				flag &= !mSkillOwner.SkillManager.IsRobotLearnedSkill(this);
			}
			return flag;
		}

		public bool AddPoints(float points)
		{
			return AddPoints(points, true, true);
		}

		public bool AddPoints(float points, bool isChunkGain)
		{
			return AddPoints(points, isChunkGain, true);
		}

		public virtual bool AddPoints(float points, bool isChunkGain, bool showSkillMeter)
		{
			if (points != 0f)
			{
				if (!mSkillOwner.IsHuman && mSkillOwner.CreatedSim != null)
				{
					mSkillOwner.CreatedSim.BuffManager.HasElement(BuffNames.PetSkillFatigue);
				}
				if (points > 0f)
				{
					if (ReachedMaxLevel() || !OwnerCanAcquireSkill())
					{
						return false;
					}
					float num = points * ComputeSkillGainMod();
					if (showSkillMeter && isChunkGain && (!IsHiddenSkill() || IsHiddenWithSkillProgress) && SkillPoints < (float)mNonPersistableData.PointsForNextLevel[SkillLevel])
					{
						SkillMeter.ShowChunkGain(mSkillOwner.CreatedSim, this, num, mSkillOwner.SkillManager.SkillMeter);
					}
					SkillPoints += num;
					XpBasedCareer xpBasedCareer = mSkillOwner.Occupation as XpBasedCareer;
					if (xpBasedCareer != null)
					{
						xpBasedCareer.UpdateXpForSkill(mSkillGuid, num);
					}
					UpdateProgress();
					return true;
				}
				if (mSkillOwner.CreatedSim != null && mSkillOwner.CreatedSim.IsSelectable && HasCategory(SkillCategory.CanDecay))
				{
					if (ReachedMinLevel() || !OwnerCanAcquireSkill() || SkillPoints <= 0f)
					{
						return false;
					}
					if (!BufferInUse(ref points))
					{
						if (SkillPoints > 0f)
						{
							SkillPoints += points;
							if (SkillPoints <= 0f)
							{
								SkillPoints = 0f;
							}
						}
						SkillDecay();
					}
					return true;
				}
			}
			return false;
		}

		public virtual float ComputeSkillGainMod()
		{
			if (mSkillOwner == null)
			{
				return 1f;
			}
			float num = mSkillOwner.SkillManager.OverallModifier + mSkillOwner.SkillManager.GetSkillGainModifier(mSkillGuid);
			if (mNonPersistableData.LogicSkillBoost)
			{
				LogicSkill skill = mSkillOwner.SkillManager.GetSkill<LogicSkill>(SkillNames.Logic);
				if (skill != null)
				{
					float num2 = LogicSkill.BaseSkillGainMod + LogicSkill.SkillGainModPerLevelUp * (float)skill.SkillLevel;
					num += num2;
				}
			}
			TraitManager traitManager = mSkillOwner.TraitManager;
			if (traitManager.HasElement(TraitNames.FastLearner))
			{
				num += TraitTuning.FastLearnerSkillGainMod;
			}
			if (mSkillOwner.IsADogSpecies && traitManager.HasElement(TraitNames.LoyalPet))
			{
				num += TraitTuning.LoyalDogSkillGainMod;
			}
			if (traitManager.HasElement(TraitNames.GeniusPet))
			{
				num += TraitTuning.GeniusPetSkillGainMod;
			}
			if (traitManager.HasElement(TraitNames.SuperSmartPet))
			{
				num += TraitTuning.SuperSmartPetSkillGainMod;
			}
			if (traitManager.HasElement(TraitNames.SociallyAwkward))
			{
				ScienceSkill skill2 = mSkillOwner.SkillManager.GetSkill<ScienceSkill>(SkillNames.Science);
				if (skill2 != null)
				{
					num += TraitTuning.SociallyAwkwardScienceSkillGainMod;
				}
			}
			if (mSkillOwner.IsUnicorn)
			{
				num += OccultUnicorn.SkillGainRateModifier;
			}
			Sim createdSim = mSkillOwner.CreatedSim;
			if (createdSim != null)
			{
				BuffManager buffManager = createdSim.BuffManager;
				if (buffManager != null)
				{
					if (buffManager.HasElement(BuffNames.MeditativeFocus))
					{
						num += MartialArts.kMeditativeFocusSkillGainModifier;
					}
					if (buffManager.HasElement(BuffNames.NeuronicSynergy))
					{
						num += BuffNeuronicSynergy.SkillGainRateModifier;
					}
					if (buffManager.HasElement(BuffNames.UnicornsBlessing))
					{
						num += BuffUnicornsBlessing.SkillGain;
					}
					if (buffManager.HasElement(BuffNames.UnicornsIre))
					{
						num += BuffUnicornsIre.SkillGain;
					}
					if (buffManager.HasElement(BuffNames.ExtraNutritious))
					{
						num += HorseManager.kExtraNutritiousSkillGainRateModifier;
					}
				}
			}
			if (num < -1f)
			{
				num = -1f;
			}
			return 1f + num;
		}

		public void AddSkillPointsLevelClamped(float numPoints, int skillLevelClamp)
		{
			int num = skillLevelClamp - 1;
			float num2 = (float)mNonPersistableData.PointsForNextLevel[num] - SkillPoints;
			if (numPoints > num2)
			{
				numPoints = num2;
			}
			AddPoints(numPoints);
		}

		public bool ForceSkillLevelUp(int targetLevel)
		{
			targetLevel = Math.Min(targetLevel, MaxSkillLevel);
			for (int skillLevel = SkillLevel; skillLevel < targetLevel; skillLevel = SkillLevel)
			{
				ForceGainPointsForLevelUp();
				if (GatedFromLevelingUp && !ForceLevelUpRequirementsComplete())
				{
					return false;
				}
				if (skillLevel == SkillLevel)
				{
					return false;
				}
			}
			return true;
		}

		public void UpdateProgress()
		{
			if (SkillLevel >= MaxSkillLevel)
			{
				return;
			}
			while (SkillLevel < MaxSkillLevel && SkillPoints >= (float)mNonPersistableData.PointsForNextLevel[SkillLevel])
			{
				if (GateRequirementsSatisfied())
				{
					SkillLevel++;
					if (SkillLevelUpEvent != null)
					{
						SkillLevelUpEvent(SkillLevel);
					}
					SkillLeveledUp();
					continue;
				}
				OnGateRequirementsPending();
				break;
			}
			mSkillOwner.SkillManager.UpdateSkillUI(mSkillGuid);
		}

		public float GetSkillPointsProgress()
		{
			return SkillPoints / (float)mNonPersistableData.PointsForNextLevel[SkillLevel];
		}

		public virtual bool GateRequirementsSatisfied()
		{
			return true;
		}

		protected virtual void OnGateRequirementsPending()
		{
			SkillPoints = mNonPersistableData.PointsForNextLevel[SkillLevel];
			if (SkillOwner.CreatedSim != null)
			{
				SkillOwner.CreatedSim.AddExitReason(ExitReason.MaxSkillPointsReached);
			}
		}

		public virtual string GateRequirementsNotSatisfiedDelegate()
		{
			return "";
		}

		protected void PlayLevelUpSting(bool reachedMaxLevel)
		{
			if (IsHiddenSkill())
			{
				return;
			}
			Sim createdSim = SkillOwner.CreatedSim;
			if (createdSim != null)
			{
				if (reachedMaxLevel)
				{
					Audio.StartObjectSound(createdSim.ObjectId, "sting_lifetime_achievement", false);
				}
				else
				{
					Audio.StartObjectSound(createdSim.ObjectId, "sting_collect_collection", false);
				}
			}
		}

		public virtual void SkillLeveledUp()
		{
			Sim createdSim = SkillOwner.CreatedSim;
			bool flag = ReachedMaxLevel();
			bool flag2 = false;
			if (createdSim != null)
			{
				if (createdSim.AmbitiousToAdvanceHandle != AlarmHandle.kInvalidHandle)
				{
					createdSim.SetNewAlarmTime(createdSim.AmbitiousToAdvanceHandle, TraitTuning.AmbitiousTraitAnxietyDays, TimeUnit.Days);
					createdSim.BuffManager.RemoveElement(BuffNames.AnxiousToAdvance);
				}
				if (flag && !HasCategory(SkillCategory.CanDecay))
				{
					SkillOwner.SkillManager.RemoveDesire(createdSim, Guid);
				}
				string text = "Acquired " + Guid.ToString() + " Skill";
				if (ActiveTopicData.Exists(text) && createdSim != null)
				{
					ActiveTopic.AddToSim(createdSim, text);
				}
				flag2 = createdSim.IsSelectable;
				if (flag2)
				{
					PlayLevelUpSting(flag);
				}
			}
			EventTracker.SendEvent(new HasGuidEvent<SkillNames>(EventTypeId.kSkillLevelUp, createdSim, this));
			if (flag2 && flag && HasCategory(SkillCategory.Certificate))
			{
				Lot lotHome = SkillOwner.Household.LotHome;
				if (lotHome != null)
				{
					Mailbox mailbox = lotHome.FindMailbox();
					if (mailbox != null)
					{
						Certificate certificate = GlobalFunctions.CreateObjectOutOfWorld("CertificateReward") as Certificate;
						certificate.OwnerSimDescription = SkillOwner;
						certificate.SkillName = Guid;
						mailbox.AddMail(certificate, false);
					}
				}
			}
			if (!CharacterImportOnGameLoad.InProgress)
			{
				SkillLevelUpText();
			}
		}

		protected virtual void SkillLevelUpText()
		{
			DisplayTextForLevel(SkillLevel - 1);
		}

		protected void SkillLevelUpToMasterText()
		{
			DisplayTextForLevel(MaxSkillLevel);
		}

		private void DisplayTextForLevel(int level)
		{
			if (IsHiddenSkill() && !mNonPersistableData.AlwaysDisplayLevelUpTns && !IsHiddenWithSkillProgress)
			{
				return;
			}
			if (level == 0)
			{
				if (!string.IsNullOrEmpty(mNonPersistableData.Description))
				{
					ShowTNSWindow(Description);
				}
				return;
			}
			string text = mNonPersistableData.LevelUpStrings[level];
			if (IsHiddenWithSkillProgress || mNonPersistableData.AlwaysDisplayLevelUpTns)
			{
				if (text != string.Empty)
				{
					ShowTNSWindow(Localization.LocalizeString(mSkillOwner.IsFemale, text, mSkillOwner));
				}
			}
			else if (text != string.Empty)
			{
				ShowTNSWindow(LocalizeString(mSkillOwner.IsFemale, "SkillLevelIncreasedDialogText", mSkillOwner, Name, SkillLevel) + "\n\n" + Localization.LocalizeString(mSkillOwner.IsFemale, text, mSkillOwner));
			}
			else
			{
				ShowTNSWindow(LocalizeString(mSkillOwner.IsFemale, "SkillLevelIncreasedDialogText", mSkillOwner, Name, SkillLevel));
			}
		}

		protected virtual bool BufferInUse(ref float points)
		{
			return false;
		}

		public virtual float GetDecayRate()
		{
			return 0f;
		}

		public virtual float GetCommodityMod()
		{
			return 1f;
		}

		public void SkillDecay()
		{
			if (SkillLevel > 0)
			{
				while (SkillLevel > 0 && SkillPoints < (float)mNonPersistableData.PointsForNextLevel[SkillLevel - 1])
				{
					SkillLevel--;
					SkillLevelDecayed();
				}
				mSkillOwner.SkillManager.UpdateSkillUI(mSkillGuid);
			}
		}

		public virtual void SkillLevelDecayed()
		{
			Sim createdSim = SkillOwner.CreatedSim;
			ReachedMinLevel();
			bool flag = false;
			if (createdSim != null && createdSim.IsSelectable)
			{
				PlayLevelDecaySting(ReachedMinLevel());
			}
			if (!CharacterImportOnGameLoad.InProgress)
			{
				SkillLevelDecayedText();
			}
		}

		protected void PlayLevelDecaySting(bool reachedMinLevel)
		{
			if (IsHiddenSkill())
			{
				return;
			}
			Sim createdSim = SkillOwner.CreatedSim;
			if (createdSim != null)
			{
				if (reachedMinLevel)
				{
					Audio.StartObjectSound(createdSim.ObjectId, "sting_collect_collection", false);
				}
				else
				{
					Audio.StartObjectSound(createdSim.ObjectId, "sting_collect_collection", false);
				}
			}
		}

		protected virtual void SkillLevelDecayedText()
		{
		}

		public void ForceGainPointsForLevelUp()
		{
			if (!ReachedMaxLevel())
			{
				int num = mNonPersistableData.PointsForNextLevel[SkillLevel];
				float num2 = (float)num - SkillPoints;
				SkillPoints += num2;
				UpdateProgress();
			}
		}

		public virtual bool ForceLevelUpRequirementsComplete()
		{
			return true;
		}

		public void ForceDecayPointsForLevelDown()
		{
			if (SkillLevel > 0)
			{
				int num = mNonPersistableData.PointsForNextLevel[SkillLevel - 1];
				float num2 = (float)num - SkillPoints;
				SkillPoints += num2;
			}
			else
			{
				SkillPoints = 0f;
			}
			SkillDecay();
		}

		public void StartSkillGain(float rate)
		{
			StartSkillGain(rate, false, false);
		}

		public void StartSkillGain(float rate, bool showSkillMeterEvenForNpc)
		{
			StartSkillGain(rate, showSkillMeterEvenForNpc, false);
		}

		public virtual void StartSkillGain(float rate, bool showSkillMeterEvenForNpc, bool hideSkillMeter)
		{
			if (!IsHiddenSkill())
			{
				Tutorialette.TriggerLesson(Lessons.SkillBuilding, mSkillOwner.CreatedSim);
				if (mSkillOwner.IsAlien)
				{
					Sim createdSim = mSkillOwner.CreatedSim;
					if (createdSim != null && createdSim.CurrentInteraction != null)
					{
						AlienUtils.ApplyABPDeltaForSkillGain(createdSim, this);
					}
				}
			}
			SkillGainRate += rate;
			if (SkillGainRate < 0f)
			{
				SkillGainRate = 0f;
			}
			if (SkillGainRate != 0f && (!HasCategory(SkillCategory.Hidden) || IsHiddenWithSkillProgress) && !hideSkillMeter)
			{
				mSkillOwner.SkillManager.ShowSkillMeter(this, showSkillMeterEvenForNpc);
			}
		}

		public void StopSkillGain(float rate)
		{
			SkillGainRate -= rate;
			if (SkillGainRate <= 0f)
			{
				StopSkillGain();
			}
		}

		public virtual void StopSkillGain()
		{
			SkillGainRate = 0f;
			if (!HasCategory(SkillCategory.Hidden) || IsHiddenWithSkillProgress)
			{
				mSkillOwner.SkillManager.HideSkillMeter();
			}
		}

		public void UpdateSkill(float simMinutesPassed, float overallMod)
		{
			float num = 0f;
			if (!SkillGetUpdates || ReachedMaxLevel())
			{
				if (HasCategory(SkillCategory.CanDecay))
				{
					num = GetDecayRate() * simMinutesPassed;
					AddPoints(num, false, true);
				}
				return;
			}
			num = SkillGainRate * simMinutesPassed;
			if (SkillOwner.IsFairy && IsFairySkill() && !SkillOwner.CreatedSim.BuffManager.HasElement(BuffNames.StarvingForMoonlight))
			{
				num *= (float)kSkillLevelBumpMultiplierForFairies;
			}
			AddPoints(num, false, true);
			EventTracker.SendEvent(new GuidEvent<SkillNames>(EventTypeId.kPracticedSkill, SkillOwner.CreatedSim, Guid));
		}

		public float GetVGnomeSkillModifier(Sim sim)
		{
			float result = 0f;
			if ((Guid != SkillNames.Future && Guid != SkillNames.BotBuilding) || sim == null)
			{
				return result;
			}
			bool flag = sim.Inventory.ContainsType(typeof(IVGnome), 1);
			bool flag2 = false;
			Lot lotCurrent = sim.LotCurrent;
			if (lotCurrent != null)
			{
				IVGnome[] objects = lotCurrent.GetObjects<IVGnome>();
				IVGnome[] array = objects;
				foreach (IVGnome iVGnome in array)
				{
					float distanceToObjectSquared = sim.GetDistanceToObjectSquared(iVGnome as IGameObject);
					if (distanceToObjectSquared < kMaxGnomeDistance)
					{
						flag2 = true;
						break;
					}
				}
			}
			if (flag || flag2)
			{
				result = ((Guid != SkillNames.Future) ? kVGnomeBotSkillMultiplierBoost : kVGnomeFutureSkillMultiplierBoost);
			}
			return result;
		}

		public bool IsFairySkill()
		{
			SkillNames[] array = kFairySkills;
			foreach (SkillNames skillNames in array)
			{
				if (skillNames == Guid)
				{
					return true;
				}
			}
			return false;
		}

		public virtual void ResetStats()
		{
			SkillLevel = 0;
			SkillPoints = 0f;
			mSkillOwner.SkillManager.DebugSetSkillGainModifier(mSkillGuid, 0f);
			mSkillOwner.SkillManager.UpdateSkillUI(mSkillGuid);
		}

		public void UpdateXpForEarningMoney(int simoleons)
		{
			SkillBasedCareer occupationAsSkillBasedCareer = SkillOwner.OccupationAsSkillBasedCareer;
			if (occupationAsSkillBasedCareer != null)
			{
				occupationAsSkillBasedCareer.UpdateXpForEarningMoneyFromSkill(Guid, simoleons);
			}
		}

		public bool SkillCheck(int skillLevelRangeMin, int skillLevelRangeMax)
		{
			return RandomUtil.RandomChance(GetSuccessChance(skillLevelRangeMin, skillLevelRangeMax));
		}

		public float GetSuccessChance(int skillLevelRangeMin, int skillLevelRangeMax)
		{
			return GetSuccessChance(skillLevelRangeMin, skillLevelRangeMax, SkillLevel);
		}

		public static float GetSuccessChance(int skillLevelRangeMin, int skillLevelRangeMax, int currentSkillLevel)
		{
			if (skillLevelRangeMax > skillLevelRangeMin && currentSkillLevel > skillLevelRangeMin && currentSkillLevel >= 0 && (skillLevelRangeMin >= 0 || skillLevelRangeMax >= 0))
			{
				if (currentSkillLevel >= skillLevelRangeMax)
				{
					return 100f;
				}
				return 100f / (float)((skillLevelRangeMax - skillLevelRangeMin) / (currentSkillLevel + Math.Abs(skillLevelRangeMin)));
			}
			return 0f;
		}

		public float InterpolateSkillValue(float min, float max, float complexity)
		{
			return InterpolateSkillValue(min, max, complexity, SkillLevel);
		}

		public static float InterpolateSkillValue(float min, float max, float complexity, int skillLevel)
		{
			return MathHelpers.LinearInterpolate(0f, complexity, max, min, skillLevel);
		}

		public bool ReachedMaxLevel()
		{
			return SkillLevel == MaxSkillLevel;
		}

		public bool ReachedMinLevel()
		{
			return SkillLevel == 0;
		}

		public virtual bool OwnerCanAcquireSkill()
		{
			bool result = mSkillOwner.SupernaturalData == null || mSkillOwner.SupernaturalData.OccultType != OccultTypes.Robot;
			if (mSkillOwner.TraitChipManager != null)
			{
				result = mSkillOwner.TraitChipManager.HasElement(7uL);
			}
			return result;
		}

		public virtual SkillLevel GetSkillLevelParameterForJazzGraph()
		{
			return GetSkillLevelParameterForJazzGraph(SkillLevel);
		}

		protected static SkillLevel GetSkillLevelParameterForJazzGraph(int skillLevel)
		{
			if (skillLevel >= kSkillLevelForExpertAnimations)
			{
				return Sims3.SimIFace.Enums.SkillLevel.expert;
			}
			if (skillLevel >= kSkillLevelForSkilledAnimations)
			{
				return Sims3.SimIFace.Enums.SkillLevel.skilled;
			}
			if (skillLevel >= kSkillLevelForNormalAnimations)
			{
				return Sims3.SimIFace.Enums.SkillLevel.normal;
			}
			if (skillLevel >= kSkillLevelForNoviceAnimations)
			{
				return Sims3.SimIFace.Enums.SkillLevel.novice;
			}
			return Sims3.SimIFace.Enums.SkillLevel.poor;
		}

		public virtual void MoneyEarned(int money)
		{
		}

		public static uint GetSkillLevel(Sim actor, SkillNames skillName)
		{
			uint result = 0u;
			Skill element = actor.SkillManager.GetElement(skillName);
			if (element != null)
			{
				result = (uint)element.SkillLevel;
			}
			return result;
		}

		public static uint GetSkillLevel(SimDescription desc, SkillNames skillName)
		{
			uint result = 0u;
			Skill element = desc.SkillManager.GetElement(skillName);
			if (element != null)
			{
				result = (uint)element.SkillLevel;
			}
			return result;
		}

		protected void ShowTNSWindow(string text)
		{
			ShowTNSWindow(text, false);
		}

		protected void ShowTNSWindow(string text, bool showTNSEvenIfNotSelectable)
		{
			Sim createdSim = mSkillOwner.CreatedSim;
			if (createdSim != null && (!IsHiddenSkill() || mNonPersistableData.AlwaysDisplayLevelUpTns || IsHiddenWithSkillProgress) && (showTNSEvenIfNotSelectable || createdSim.IsSelectable))
			{
				StyledNotification.Format format = new StyledNotification.Format(text, ObjectGuid.InvalidObjectGuid, createdSim.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format, NonPersistableData.DreamsAndPromisesIcon, null, NonPersistableData.SkillProductVersion, ProductVersion.BaseGame);
			}
		}

		public override string ToString()
		{
			return Name;
		}

		public virtual uint GetSkillHash()
		{
			return 2557388559u;
		}

		public virtual bool ExportContent(IPropertyStreamWriter writer)
		{
			writer.WriteInt32(1501738158u, SkillLevel);
			writer.WriteFloat(2627064505u, SkillPoints);
			writer.WriteFloat(3502711471u, SkillGainRate);
			if (mLifetimeOppsShown != null)
			{
				writer.WriteBool(4108196078u, mLifetimeOppsShown.ToArray());
			}
			return true;
		}

		public virtual bool ImportContent(IPropertyStreamReader reader)
		{
			reader.ReadInt32(1501738158u, out SkillLevel, 0);
			reader.ReadFloat(2627064505u, out SkillPoints, 0f);
			reader.ReadFloat(3502711471u, out SkillGainRate, 0f);
			bool[] values;
			reader.ReadBool(4108196078u, out values);
			if (values.Length > 0)
			{
				mLifetimeOppsShown = new List<bool>(values);
			}
			return true;
		}

		public virtual bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			return ExportContent(writer);
		}

		public virtual bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			try
			{
				return ImportContent(reader);
			}
			catch (Exception)
			{
				return false;
			}
		}

		public virtual void SetupAmbientRabbitholeSkillClassSounds(ObjectGuid targetGuid, ref ObjectSound classSound1, ref ObjectSound classSound2)
		{
		}

		public void DnPExport(CustomXmlWriter writer)
		{
			writer.WriteStartElement("Skill");
			writer.WriteElementString("Name", Guid.ToString());
			writer.WriteElementString("Level", SkillLevel.ToString());
			writer.WriteEndElement();
		}

		public void DoReset()
		{
			StopSkillGain();
			callbackObjects.Clear();
			SkillLevelUpEvent = null;
		}

		public virtual void MergeTravelData(Skill skill)
		{
			SkillLevel = skill.SkillLevel;
			SkillPoints = skill.SkillPoints;
			SkillGainRate = skill.SkillGainRate;
			mLifetimeOppsShown = skill.mLifetimeOppsShown;
		}
	}
}
