using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ActorSystems
{
	[Persistable]
	public class MoodManager
	{
		[Persistable(false)]
		public delegate void MoodChangedCallback();

		[Persistable(false)]
		public delegate void MoodFlavorChangedCallback(Sim actor);

		private const int kNumMoodAxis = 6;

		private int mMoodValue;

		private MoodFlavor mMoodFlavor;

		[Persistable(false)]
		private int[] mTargetMoodAxis = new int[6];

		private float[] mUIMoodAxis = new float[6];

		public Sim Actor;

		private CommodityKind mPreviousMotiveToTank;

		private static IdleAnimationPriority DistressIdlePriorityForReallyBadMoodFlavors = IdleAnimationPriority.LowestDistressPriority;

		public static MoodFlavor[] MoodExitFlavors = new MoodFlavor[4]
		{
			MoodFlavor.Furious,
			MoodFlavor.Depressed,
			MoodFlavor.Miserable,
			MoodFlavor.Stressed
		};

		public static string[] MoodString = new string[13]
		{
			"Fair", "Sad", "Depressed", "Tense", "Stressed", "Uncomfortable", "Miserable", "Angry", "Furious", "Happy",
			"VeryHappy", "Elated", "Fulfilled"
		};

		[Tunable]
		public static int kMoodMinValue = -100;

		[Tunable]
		private static int kMoodStrongNegativeValue = -50;

		[Tunable]
		public static int kMoodWeakNegativeValue = -10;

		[Tunable]
		private static int kMoodFairValue = 10;

		[Tunable]
		private static int kMoodHappyValue = 40;

		[Tunable]
		private static int kMoodVeryHappyValue = 75;

		[Tunable]
		[TunableComment("Range:  Mood value.  Description:  Mood value at which the super mood bar starts.")]
		public static int kMoodSuperBarStart = 100;

		[TunableComment("Range:  Mood value.  Description:  Mood value at which the super mood bar ends. This is the maximum Mood value.")]
		[Tunable]
		public static int kMoodSuperBarEnd = 200;

		[Tunable]
		[TunableComment("Range: Positive float values.  Description:  Percentage skill gain rate increase for each mood point in the super mood bar.  If mood is currently 50, then super mood = 50 - 25 == 25.  That means if you tune this to 0.1, 25 * 0.1 = 2.5 which translates to 250% increase skill gain.")]
		private static float kMoodSkillModifierInSuperMood = 0.05f;

		[TunableComment("Range: Positive float values.  Description:  Percentage skill gain rate decrease for each mood point below 0.  If mood is currently -50 and this tunable is 0.01 then 0.01 * -50 = -.5 which means a 50% reduction in skill gain rate.")]
		[Tunable]
		private static float kMoodSkillModifierInNegativeMood = 0.01f;

		[Tunable]
		[TunableComment("Base amount lifetime happiness increases per Sim minute when mood is >= kMoodMaxValue")]
		private static float kBaseLifetimeHappinessIncrement = 1f;

		[TunableComment("Extra amount lifetime happiness increases per Sim minute per mood unit above kMoodMaxValue")]
		[Tunable]
		private static float kExtraLifetimeHappinessIncrement = 0.1f;

		[TunableComment("Range:  RGB value.  Description:  RGB color for when the Sim is in the worst possible mood.  Keep in mind that color interpolation will be done in HSV space.")]
		[Tunable]
		private static Vector3 kColorForWorstMood = new Vector3(1f, 0f, 0f);

		[Tunable]
		[TunableComment("Range:  Mood ranges.  Description:  [Back] Mood ranges that correspond with color linear interpolation changes for the right-hand side of the mood bar.")]
		private static float[] kRHSMoodRanges = new float[3] { -100f, -25f, 0f };

		[Tunable]
		[TunableComment("Range:  Mood color ranges.  Description:  Mood colors that correspond with the mood ranges specified for the right hand side of the mood bar.  Must be specified as triplets of HSV values.  Please don't specify one that can't convert back into RGB, that will make me sad.")]
		private static float[] kRHSMoodColorRanges = new float[9] { 0f, 1f, 1f, 0.169f, 1f, 1f, 0.169f, 1f, 0.15f };

		[Tunable]
		[TunableComment("Range:  Mood alpha ranges.  Description:  [Back] Alpha ranges that correspond with alpha linear interpolation changes for the background fill of the mood bar.")]
		private static float[] kRHSAlphaRanges = new float[2] { 10f, 100f };

		[TunableComment("Range:  Mood alpha values.  Description:  [Back] Alpha values that correspond with alpha linear interpolation changes for the background fill of the mood bar.")]
		[Tunable]
		private static float[] kRHSAlphaValueRanges = new float[2] { 1f, 0.25f };

		[TunableComment("Range:  Mood ranges.  Description:  [Fill] Mood ranges that correspond with color linear interpolation changes for the left-hand side of the mood bar.")]
		[Tunable]
		private static float[] kLHSMoodRanges = new float[2] { -25f, 150f };

		[Tunable]
		[TunableComment("Range:  Mood color ranges.  Description:  Mood colors that correspond with the mood ranges specified for the left hand side of the mood bar.  Must be specified as triplets of HSV values.  Please don't specify one that can't convert back into RGB, that will make me sad.")]
		private static float[] kLHSMoodColorRanges = new float[6] { 0.3889f, 1f, 0.3f, 0.3333f, 1f, 1f };

		[Tunable]
		[TunableComment("Range:  Mood alpha ranges.  Description:  [Fill] Alpha ranges that correspond with alpha linear interpolation changes for the foreground fill of the mood bar.")]
		private static float[] kLHSAlphaRanges = new float[2] { 50f, 100f };

		[Tunable]
		[TunableComment("Range:  Mood alpha values.  Description:  [Fill] Alpha values that correspond with alpha linear interpolation changes for the foreground fill of the mood bar.")]
		private static float[] kLHSAlphaValueRanges = new float[2] { 1f, 0.25f };

		[TunableComment("Range:  Mood value.  Description:  Mood value at which we start using the background color instead of the fill color.")]
		[Tunable]
		private static float kBackOrFillMoodValue = -35f;

		[Tunable]
		[TunableComment("Range:  Mood value.  Description:  Maximal amount of mood change that can happen per Sim minute.  This is so buffs cause the mood bar to lerp up and down.")]
		private static float kMoodBarLerpPerSimMinute = 10f;

		[TunableComment("Range:  RGB value.  Description:  RGB color for the Sim skewer portrait when the Sim is in motive distress (exhausted, starving, really has to pee).")]
		[Tunable]
		private static float[] kSkewerColorForMotiveDistress = new float[3] { 1f, 0f, 0f };

		[TunableComment("Range:  Alpha value.  Description:  Alpha value for the Sim skewer portrait when the Sim is in motive distress (exhausted, starving, really has to pee).")]
		[Tunable]
		private static float kSkewerAlphaForMotiveDistress = 1f;

		[Tunable]
		[TunableComment("Range:  RGB value.  Description:  RGB color for the Sim skewer portrait when the Sim is in motive problems (tired, very hungry, has to pee).")]
		private static float[] kSkewerColorForMotiveProblems = new float[3] { 0.7f, 0f, 0f };

		[TunableComment("Range:  Alpha value.  Description:  Alpha value for the Sim skewer portrait when the Sim is in motive problems (tired, very hungry, has to pee).")]
		[Tunable]
		private static float kSkewerAlphaForMotiveProblems = 1f;

		[Tunable]
		[TunableComment("Range:  RGB value.  Description:  RGB color for the Sim skewer portrait when the Sim is Ensorcelled")]
		private static float[] kSkewerColorForEnsorcelled = new float[3] { 0.9f, 0.7f, 1f };

		[TunableComment("Range:  Mood ranges.  Description:  Plumbbob mood value ranges which will correspond with distinct colors.")]
		[Tunable]
		private static float[] kPlumbbobMoodRanges = new float[3] { -70f, -50f, -30f };

		[Tunable]
		[TunableComment("Range:  RGB values.  Description:  Plumbbob RGB color values for the ranges specified.")]
		private static float[] kPlumbbobColorRanges = new float[12]
		{
			1f, 0f, 0f, 1f, 0.64f, 0f, 1f, 1f, 0.88f, 0f,
			1f, 0f
		};

		[TunableComment("Range:  Real-time seconds.  Description:  Number of real-time seconds it takes for the plumbbob to change color.  Tuning to 0.5f = 500ms.")]
		[Tunable]
		private static float kPlumbbobColorChangeTime = 0.5f;

		[TunableComment("Range:  RGB value.  Description: Plumbbob RGB color for an Ensorcelled Sim")]
		[Tunable]
		private static float[] kPlumbbobEnsorcelledColor = new float[3] { 0.666f, 0f, 1f };

		[Tunable]
		private static float[] kLookAtInterestingnessForMood = new float[13]
		{
			0f, 5f, 20f, 5f, 20f, 5f, 20f, 20f, 40f, 0f,
			0f, 0f, 0f
		};

		private static CommodityKind[] kMotiveMoods = new CommodityKind[1] { CommodityKind.MoodAngry };

		public int MoodValue
		{
			get
			{
				return mMoodValue;
			}
		}

		public MoodFlavor MoodFlavor
		{
			get
			{
				return mMoodFlavor;
			}
		}

		public string FacialIdleForMood
		{
			get
			{
				switch (mMoodFlavor)
				{
				case MoodFlavor.Fair:
				case MoodFlavor.Happy:
				case MoodFlavor.VeryHappy:
				case MoodFlavor.Elated:
				case MoodFlavor.Fulfilled:
					return "FacialHappy";
				case MoodFlavor.Sad:
				case MoodFlavor.Depressed:
				case MoodFlavor.Uncomfortable:
				case MoodFlavor.Miserable:
					return "FacialSad";
				case MoodFlavor.Tense:
				case MoodFlavor.Stressed:
				case MoodFlavor.Angry:
				case MoodFlavor.Furious:
					return "FacialAnger";
				default:
					return "";
				}
			}
		}

		public MoodAxis GetMoodAxis
		{
			get
			{
				switch (mMoodFlavor)
				{
				case MoodFlavor.Fair:
				case MoodFlavor.Sad:
				case MoodFlavor.Depressed:
				case MoodFlavor.Happy:
				case MoodFlavor.VeryHappy:
				case MoodFlavor.Elated:
					return MoodAxis.Happy;
				case MoodFlavor.Tense:
				case MoodFlavor.Stressed:
					return MoodAxis.Stressed;
				case MoodFlavor.Uncomfortable:
				case MoodFlavor.Miserable:
					return MoodAxis.Uncomfortable;
				case MoodFlavor.Angry:
				case MoodFlavor.Furious:
					return MoodAxis.Angry;
				case MoodFlavor.Fulfilled:
					return MoodAxis.Fulfilled;
				default:
					return MoodAxis.Happy;
				}
			}
		}

		public bool IsInNegativeMood
		{
			get
			{
				return mMoodValue <= kMoodWeakNegativeValue;
			}
		}

		public bool IsInStrongNegativeMood
		{
			get
			{
				return mMoodValue <= kMoodStrongNegativeValue;
			}
		}

		public static float MoodStrongNegativeValue
		{
			get
			{
				return kMoodStrongNegativeValue;
			}
		}

		public event MoodChangedCallback MoodChanged;

		public event MoodFlavorChangedCallback MoodFlavorChanged;

		[Persistable(false)]
		public event MoodChangedCallback RobotMoodChanged;

		public static float LookAtInterestingnessForMood(MoodFlavor mood)
		{
			return kLookAtInterestingnessForMood[(int)mood];
		}

		public static IdleAnimationPriority GetDistressIdlePriority(MoodFlavor mf)
		{
			switch (mf)
			{
			case MoodFlavor.Depressed:
			case MoodFlavor.Stressed:
			case MoodFlavor.Miserable:
			case MoodFlavor.Furious:
				return DistressIdlePriorityForReallyBadMoodFlavors;
			default:
				return IdleAnimationPriority.Undefined;
			}
		}

		private MoodManager()
		{
		}

		public MoodManager(Sim actor)
		{
			Actor = actor;
		}

		public int AddEffect(MoodAxis moodAxis, int value)
		{
			mTargetMoodAxis[(int)moodAxis] += value;
			return value;
		}

		public void RemoveEffect(MoodAxis moodAxis, int value)
		{
			mTargetMoodAxis[(int)moodAxis] -= value;
		}

		public Vector3 GetMoodSingleColor(ref float alpha)
		{
			Vector3 zero = Vector3.Zero;
			Vector3 motiveColor = Vector3.Zero;
			Vector3 zero2 = Vector3.Zero;
			float alpha2 = 0f;
			float motiveAlpha = 0f;
			zero = ((!((float)mMoodValue <= kBackOrFillMoodValue)) ? GetMoodFillColor(ref alpha2) : GetMoodBackColor(ref alpha2));
			alpha = alpha2;
			zero2 = zero;
			if (GetMotiveSingleColor(ref motiveColor, ref motiveAlpha) && motiveColor.x > zero2.x)
			{
				alpha = motiveAlpha;
				zero2 = motiveColor;
			}
			if (Actor.SimDescription.ToddlerOrBelow && Actor.IdleManager != null)
			{
				if (Actor.IdleManager.IsCryingOnRoom && kSkewerColorForMotiveProblems[0] > zero2.x)
				{
					alpha = kSkewerAlphaForMotiveProblems;
					zero2 = new Vector3(kSkewerColorForMotiveProblems[0], kSkewerColorForMotiveProblems[1], kSkewerColorForMotiveProblems[2]);
				}
				if (Actor.IdleManager.IsCryingOnLot && kSkewerColorForMotiveDistress[0] > zero2.x)
				{
					alpha = kSkewerAlphaForMotiveDistress;
					zero2 = new Vector3(kSkewerColorForMotiveDistress[0], kSkewerColorForMotiveDistress[1], kSkewerColorForMotiveDistress[2]);
				}
			}
			if (Actor.BuffManager.HasElement(BuffNames.Ensorcelled))
			{
				alpha = 1f;
				zero2 = new Vector3(kSkewerColorForEnsorcelled[0], kSkewerColorForEnsorcelled[1], kSkewerColorForEnsorcelled[2]);
			}
			return zero2;
		}

		private bool GetMotiveSingleColor(ref Vector3 motiveColor, ref float motiveAlpha)
		{
			if (Actor.BuffManager.HasAnyElement(BuffNames.Exhausted, BuffNames.ExhaustedPet, BuffNames.Starving, BuffNames.StarvingPet))
			{
				motiveColor = new Vector3(kSkewerColorForMotiveDistress[0], kSkewerColorForMotiveDistress[1], kSkewerColorForMotiveDistress[2]);
				motiveAlpha = kSkewerAlphaForMotiveDistress;
				return true;
			}
			if (Actor.BuffManager.HasAnyElement(BuffNames.Tired, BuffNames.TiredPet, BuffNames.ReallyHasToPee, BuffNames.ReallyHasToPeePet, BuffNames.VeryHungry, BuffNames.VeryHungryPet))
			{
				motiveColor = new Vector3(kSkewerColorForMotiveProblems[0], kSkewerColorForMotiveProblems[1], kSkewerColorForMotiveProblems[2]);
				motiveAlpha = kSkewerAlphaForMotiveProblems;
				return true;
			}
			return false;
		}

		public Vector3 GetMoodFillColor(ref float alpha)
		{
			if (Actor.SimDescription.TraitChipManager != null && !Responder.Instance.HudModel.IsRobotMoodEnabled(Actor.SimDescription.SimDescriptionId))
			{
				alpha = 1f;
				return new Vector3(139f, 137f, 137f);
			}
			return ComputeMoodColor(kLHSMoodColorRanges, kLHSMoodRanges, kLHSAlphaRanges, kLHSAlphaValueRanges, ref alpha);
		}

		public Vector3 GetMoodBackColor(ref float alpha)
		{
			if (Actor.SimDescription.TraitChipManager != null && !Responder.Instance.HudModel.IsRobotMoodEnabled(Actor.SimDescription.SimDescriptionId))
			{
				alpha = 1f;
				return new Vector3(139f, 137f, 137f);
			}
			return ComputeMoodColor(kRHSMoodColorRanges, kRHSMoodRanges, kRHSAlphaRanges, kRHSAlphaValueRanges, ref alpha);
		}

		private Vector3 ComputeMoodColor(float[] colorRange, float[] moodRange, float[] alphaRange, float[] alphaValues, ref float alpha)
		{
			Vector3 vector = Vector3.Invalid;
			int num = moodRange.Length;
			for (int i = 0; i < num; i++)
			{
				if ((float)mMoodValue <= moodRange[i])
				{
					if (i == 0)
					{
						vector = new Vector3(colorRange[0], colorRange[1], colorRange[2]);
						break;
					}
					float num2 = ((float)mMoodValue - moodRange[i - 1]) / (moodRange[i] - moodRange[i - 1]);
					float num3 = colorRange[(i - 1) * 3];
					float num4 = colorRange[(i - 1) * 3 + 1];
					float num5 = colorRange[(i - 1) * 3 + 2];
					float num6 = colorRange[i * 3];
					float num7 = colorRange[i * 3 + 1];
					float num8 = colorRange[i * 3 + 2];
					vector = new Vector3(num3 + (num6 - num3) * num2, num4 + (num7 - num4) * num2, num5 + (num8 - num5) * num2);
					break;
				}
			}
			if (vector == Vector3.Invalid)
			{
				vector = new Vector3(colorRange[(num - 1) * 3], colorRange[(num - 1) * 3 + 1], colorRange[(num - 1) * 3 + 2]);
			}
			int num9 = alphaRange.Length;
			for (int j = 0; j < num9; j++)
			{
				if ((float)mMoodValue <= alphaRange[j])
				{
					if (j == 0)
					{
						alpha = alphaValues[0];
						break;
					}
					float num10 = ((float)mMoodValue - alphaRange[j - 1]) / (alphaRange[j] - alphaRange[j - 1]);
					float num11 = alphaValues[j - 1];
					float num12 = alphaValues[j];
					alpha = num11 + (num12 - num11) * num10;
					break;
				}
			}
			if ((float)mMoodValue > alphaRange[alphaRange.Length - 1])
			{
				alpha = alphaValues[alphaValues.Length - 1];
			}
			return Pattern.HsvToColor(vector);
		}

		public void UpdateMoodLerp(float dt, bool shouldUpdateUI)
		{
			if (dt <= 0f)
			{
				return;
			}
			float num = kMoodBarLerpPerSimMinute * dt;
			float num2 = 0f;
			float num3 = 0f;
			int moodValue = mMoodValue;
			int num4 = (Actor.HasTrait(TraitNames.MeanSpirited) ? ((int)TraitFunctions.MeanTraitMoodPenaltyForEnemies(Actor)) : 0);
			mTargetMoodAxis[4] += num4;
			for (int i = 0; i < 5; i++)
			{
				num2 += Math.Abs((float)mTargetMoodAxis[i] - mUIMoodAxis[i]);
			}
			for (int j = 0; j < 5; j++)
			{
				if (num2 > 0f)
				{
					if (num2 <= num)
					{
						mUIMoodAxis[j] = mTargetMoodAxis[j];
					}
					else
					{
						mUIMoodAxis[j] += ((float)mTargetMoodAxis[j] - mUIMoodAxis[j]) / num2 * num;
					}
				}
				num3 += mUIMoodAxis[j];
			}
			if (Actor.SimDescription.TraitChipManager != null && !Responder.Instance.HudModel.IsRobotMoodEnabled(Actor.SimDescription.SimDescriptionId))
			{
				mMoodValue = 0;
			}
			else
			{
				mMoodValue = (int)num3;
			}
			if (mMoodValue > kMoodSuperBarEnd)
			{
				mMoodValue = kMoodSuperBarEnd;
			}
			if (mMoodValue < kMoodMinValue)
			{
				mMoodValue = kMoodMinValue;
			}
			mTargetMoodAxis[4] -= num4;
			if (shouldUpdateUI && MoodChanged != null)
			{
				MoodChanged();
			}
			if (RobotMoodChanged != null)
			{
				RobotMoodChanged();
			}
			if ((float)mMoodValue < TraitTuning.LycanWerewolfFeralMoodMin && Actor.BuffManager != null && !Actor.BuffManager.HasElement(BuffNames.WhatJustHappened))
			{
				EventTracker.SendEvent(EventTypeId.kMoodTransformation, Actor);
				OccultWerewolf.ForceTransformation(Actor);
			}
			if (PlumbBob.SelectedActor == Actor)
			{
				UpdatePlumbbobColorTransition(FindPlumbbobColorIndex(moodValue), FindPlumbbobColorIndex(mMoodValue));
			}
		}

		public void UpdateMood(float dt, bool delayUpdate)
		{
			int num = mMoodValue;
			MoodFlavor moodFlavor = mMoodFlavor;
			if (mMoodFlavor != MoodFlavor.Fair && mMoodFlavor != MoodFlavor.Fulfilled && Actor.Standing != null && Actor.Standing.CurrentStateMachine != null)
			{
				Actor.Standing.CurrentStateMachine.SetParameter("x", typeof(MoodFlavor), (ulong)mMoodFlavor, YesOrNo.no);
			}
			if (!delayUpdate)
			{
				UpdateMoodLerp(dt, false);
			}
			float num2 = 0f;
			MoodAxis moodAxis = MoodAxis.Happy;
			for (int i = 1; i < 5; i++)
			{
				if (mUIMoodAxis[i] < num2)
				{
					num2 = mUIMoodAxis[i];
					moodAxis = (MoodAxis)i;
				}
			}
			if (mMoodValue >= kMoodSuperBarStart)
			{
				float num3 = mMoodValue - kMoodSuperBarStart;
				float delta = dt * (kBaseLifetimeHappinessIncrement + num3 * kExtraLifetimeHappinessIncrement);
				Actor.SimDescription.IncrementLifetimeHappiness(delta);
			}
			MoodFlavor moodFlavor2 = mMoodFlavor;
			if (mMoodValue < kMoodStrongNegativeValue)
			{
				switch (moodAxis)
				{
				case MoodAxis.Happy:
					mMoodFlavor = MoodFlavor.Depressed;
					break;
				case MoodAxis.Stressed:
					mMoodFlavor = MoodFlavor.Stressed;
					break;
				case MoodAxis.Uncomfortable:
					mMoodFlavor = MoodFlavor.Miserable;
					break;
				case MoodAxis.Angry:
					mMoodFlavor = MoodFlavor.Furious;
					break;
				}
			}
			else if (mMoodValue < kMoodWeakNegativeValue)
			{
				switch (moodAxis)
				{
				case MoodAxis.Happy:
					mMoodFlavor = MoodFlavor.Sad;
					break;
				case MoodAxis.Stressed:
					mMoodFlavor = MoodFlavor.Tense;
					break;
				case MoodAxis.Uncomfortable:
					mMoodFlavor = MoodFlavor.Uncomfortable;
					break;
				case MoodAxis.Angry:
					mMoodFlavor = MoodFlavor.Angry;
					break;
				}
			}
			else if (mMoodValue < kMoodFairValue)
			{
				mMoodFlavor = MoodFlavor.Fair;
			}
			else if (mMoodValue < kMoodHappyValue)
			{
				mMoodFlavor = MoodFlavor.Happy;
			}
			else if (mMoodValue < kMoodVeryHappyValue)
			{
				mMoodFlavor = MoodFlavor.VeryHappy;
			}
			else if (mMoodValue <= kMoodSuperBarEnd)
			{
				mMoodFlavor = MoodFlavor.Elated;
			}
			else
			{
				mMoodFlavor = MoodFlavor.Fulfilled;
			}
			if (moodFlavor2 != mMoodFlavor && MoodFlavorChanged != null)
			{
				MoodFlavorChanged(Actor);
			}
			if (moodFlavor2 != mMoodFlavor && mMoodFlavor != MoodFlavor.Fair && mMoodFlavor != MoodFlavor.Fulfilled && Actor != null && Actor.IdleManager != null)
			{
				Actor.IdleManager.NotifyMoodFlavorChanged(moodFlavor2, mMoodFlavor);
			}
			if (mMoodFlavor == MoodFlavor.Angry && Actor.HasTrait(TraitNames.HotHeaded))
			{
				TraitTipsManager.ShowTraitTip(13271263770231522256uL, Actor, TraitTipsManager.TraitTipCounterIndex.HotHeaded, TraitTipsManager.kHotHeadedCountOfAngryMoodflavorTransition);
			}
			CommodityKind commodityKind = CommodityKind.None;
			if (IsInNegativeMood)
			{
				MoodAxis moodAxis2 = moodAxis;
				if (moodAxis2 == MoodAxis.Angry)
				{
					commodityKind = CommodityKind.MoodAngry;
				}
				if (commodityKind != mPreviousMotiveToTank)
				{
					mPreviousMotiveToTank = commodityKind;
					Actor.Motives.SetValue(commodityKind, -100f);
				}
			}
			for (int j = 0; j < kMotiveMoods.Length; j++)
			{
				CommodityKind commodityKind2 = kMotiveMoods[j];
				if (commodityKind != commodityKind2)
				{
					Actor.Motives.SetValue(commodityKind2, 100f);
				}
			}
			if (MoodChanged != null && (mMoodValue != num || mMoodFlavor != moodFlavor))
			{
				MoodChanged();
			}
			if (mMoodValue < 0)
			{
				Actor.SkillManager.MoodModifier = (float)mMoodValue * kMoodSkillModifierInNegativeMood;
			}
			else if (mMoodValue > kMoodSuperBarStart)
			{
				Actor.SkillManager.MoodModifier = (float)(mMoodValue - kMoodSuperBarStart) * kMoodSkillModifierInSuperMood;
			}
			else
			{
				Actor.SkillManager.MoodModifier = 0f;
			}
			if (Actor.Standing != null && Actor.Standing.CurrentStateMachine != null)
			{
				if (mMoodFlavor != MoodFlavor.Fair && mMoodFlavor != MoodFlavor.Fulfilled)
				{
					Actor.Standing.CurrentStateMachine.SetParameter("x", typeof(MoodFlavor), (ulong)mMoodFlavor, YesOrNo.yes);
				}
				Actor.Standing.CurrentStateMachine.SetParameter(3485968198u, IsInNegativeMood ? 979470758u : 1668749452u);
			}
		}

		private int FindPlumbbobColorIndex(int moodValue)
		{
			for (int i = 0; i < kPlumbbobMoodRanges.Length; i++)
			{
				if ((float)moodValue <= kPlumbbobMoodRanges[i])
				{
					return i;
				}
			}
			return kPlumbbobMoodRanges.Length;
		}

		private void UpdatePlumbbobColorTransition(int curIndex, int targetIndex)
		{
			if (!Actor.BuffManager.HasElement(BuffNames.Ensorcelled))
			{
				Vector3 vector = new Vector3(kPlumbbobColorRanges[3 * targetIndex], kPlumbbobColorRanges[3 * targetIndex + 1], kPlumbbobColorRanges[3 * targetIndex + 2]);
				World.UpdateMoodState(0u, PlumbBob.IsInWorld(), vector.x, vector.y, vector.z, mMoodValue);
				if (curIndex == targetIndex)
				{
					PlumbBob.Vfx.SetEffectColorScale(vector.x, vector.y, vector.z);
					PlumbBob.Singleton.SetColorTint(vector.x, vector.y, vector.z, 0f);
				}
				else
				{
					PlumbBob.Vfx.SetEffectColorScale(vector.x, vector.y, vector.z);
					PlumbBob.Singleton.SetColorTint(vector.x, vector.y, vector.z, kPlumbbobColorChangeTime);
				}
			}
		}

		public void UpdatePlumbbobColor()
		{
			if (Actor.BuffManager.HasElement(BuffNames.Ensorcelled))
			{
				PlumbBob.Vfx.SetEffectColorScale(kPlumbbobEnsorcelledColor[0], kPlumbbobEnsorcelledColor[1], kPlumbbobEnsorcelledColor[2]);
				PlumbBob.Singleton.SetColorTint(kPlumbbobEnsorcelledColor[0], kPlumbbobEnsorcelledColor[1], kPlumbbobEnsorcelledColor[2], 0f);
				return;
			}
			int num = FindPlumbbobColorIndex(mMoodValue);
			Vector3 vector = new Vector3(kPlumbbobColorRanges[3 * num], kPlumbbobColorRanges[3 * num + 1], kPlumbbobColorRanges[3 * num + 2]);
			PlumbBob.Vfx.SetEffectColorScale(vector.x, vector.y, vector.z);
			PlumbBob.Singleton.SetColorTint(vector.x, vector.y, vector.z, 0f);
			World.UpdateMoodState(0u, PlumbBob.IsInWorld(), vector.x, vector.y, vector.z, mMoodValue);
		}

		public void TriggerMoodChanged()
		{
			if (MoodChanged != null)
			{
				MoodChanged();
			}
		}

		public void SetMoodValue(int value)
		{
			mMoodValue = value;
		}

		public bool StressInteractionTest()
		{
			return StressInteractionTestPrivate();
		}

		public bool StressInteractionTest(ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (StressInteractionTestPrivate())
			{
				greyedOutTooltipCallback = () => Localization.LocalizeString(Actor.IsFemale, "Gameplay/Actors/Sim:StressFailure");
				return true;
			}
			return false;
		}

		private bool StressInteractionTestPrivate()
		{
			MoodFlavor[] moodExitFlavors = MoodExitFlavors;
			foreach (MoodFlavor moodFlavor in moodExitFlavors)
			{
				if (moodFlavor == MoodFlavor)
				{
					return true;
				}
			}
			return false;
		}

		public void DnPExport(CustomXmlWriter writer)
		{
			writer.WriteStartElement("Mood");
			writer.WriteElementString("MoodAxis", GetMoodAxis.ToString());
			writer.WriteElementString("MoodFlavor", MoodFlavor.ToString());
			writer.WriteElementString("MoodValue", MoodValue.ToString());
			writer.WriteEndElement();
		}
	}
}
