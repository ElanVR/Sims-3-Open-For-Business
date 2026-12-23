using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.Dialogs;

namespace Sims3.Gameplay.Objects.HobbiesSkills
{
	public class Podium : GameObject, IPodium, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public enum PodiumProtestState
		{
			Idle,
			ImpassionedSpeech,
			RileTheCrowd,
			LeadAChant
		}

		private sealed class PracticeSpeech : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, PracticeSpeech>
			{
				protected override string GetInteractionName(Sim actor, Podium target, InteractionObjectPair iop)
				{
					if (actor.HasTrait(TraitNames.NaturalBornPerformer))
					{
						return LocalizeString("NBPInteractionName");
					}
					if (actor.TraitManager.HasElement(TraitNames.Daredevil))
					{
						return LocalizeString(actor.IsFemale, "DaredevilInteractionName");
					}
					if (actor.HasTrait(TraitNames.Evil))
					{
						return LocalizeString("EvilInteractionName");
					}
					if (actor.HasTrait(TraitNames.Good))
					{
						return LocalizeString("GoodInteractionName");
					}
					return LocalizeString(actor.IsFemale, "InteractionName");
				}

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return !target.IsInUseAtProtest;
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/HobbiesSkills/Podium/PracticeSpeech";

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/HobbiesSkills/Podium/PracticeSpeech:" + name, parameters);
			}

			private static string LocalizeString(bool isFemale, string name, params object[] parameters)
			{
				return Localization.LocalizeString(isFemale, "Gameplay/Objects/HobbiesSkills/Podium/PracticeSpeech:" + name, parameters);
			}

			public override void ConfigureInteraction()
			{
				string name;
				if (Actor.HasTrait(TraitNames.Good))
				{
					name = LocalizeString("GoodSkillStage");
				}
				else if (Actor.HasTrait(TraitNames.Evil))
				{
					name = LocalizeString("EvilSkillStage");
				}
				else
				{
					name = ((!Actor.HasTrait(TraitNames.Daredevil)) ? LocalizeString("SkillStage") : LocalizeString("DaredevilSkillStage"));
				}
				Stages = new List<Stage>(new Stage[2]
				{
					new IndefiniteStage(GetInteractionName(), true),
					new SkillStage(name, SkillNames.Charisma, Actor, GetCommodityUpdate(CommodityKind.SkillCharisma), false, true)
				});
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				Actor.SkillManager.AddElement(SkillNames.Charisma);
				EnterStateMachine("podium", "Enter", "x");
				BeginCommodityUpdates();
				AnimateSim("PracticeSpeech");
				EventTracker.SendEvent(EventTypeId.kPracticedSpeech, Actor, Target);
				StartStages();
				bool flag = DoLoop(ExitReason.Default | ExitReason.MaxSkillPointsReached, PracticeLoop, mCurrentStateMachine);
				flag |= Actor.HasExitReason(ExitReason.MaxSkillPointsReached);
				EndCommodityUpdates(flag);
				AnimateSim("Exit");
				StandardExit();
				return flag;
			}

			public void PracticeLoop(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime > kMaxTimeToDoPracticeSpeech)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}
		}

		private sealed class GiveLecture : Interaction<Sim, Podium>, IInteractionNameCanBeOverriden
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, GiveLecture>
			{
				public SkillNames lectureTopic;

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return !target.IsInUseAtProtest;
				}

				protected override string GetInteractionName(Sim actor, Podium target, InteractionObjectPair iop)
				{
					return SkillManager.GetStaticSkill(lectureTopic).Name;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { LocalizeString("GiveLecture", null) + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Podium target, List<InteractionObjectPair> results)
				{
					List<SkillNames> listKnownSkills = GetListKnownSkills(actor);
					if (listKnownSkills.Count <= 0)
					{
						return;
					}
					foreach (SkillNames item in listKnownSkills)
					{
						Definition definition = new Definition();
						definition.lectureTopic = item;
						results.Add(new InteractionObjectPair(definition, target));
					}
				}

				public static List<SkillNames> GetListKnownSkills(Sim actor)
				{
					Array values = SkillManager.sSkillEnumValues.GetValues();
					List<SkillNames> list = new List<SkillNames>();
					foreach (object item in values)
					{
						SkillNames skillNames = (SkillNames)item;
						Skill staticSkill = SkillManager.GetStaticSkill(skillNames);
						bool flag = staticSkill != null;
						if ((staticSkill != null && staticSkill.HasCategory(SkillCategory.Hidden)) || actor.SkillManager.GetSkillLevel(skillNames) <= 0)
						{
							flag = false;
						}
						if (flag)
						{
							list.Add(skillNames);
						}
					}
					return list;
				}
			}

			private ReactionBroadcaster mReactionBroadcaster;

			private SkillNames mLectureTopic;

			private string mOverrideInteractionName;

			private float mLectureDuration;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				mLectureDuration = RandomUtil.GetFloat(kLectureDurationMinimum, kLectureDurationMaximum);
				TimedStage timedStage = new TimedStage(GetInteractionName(), mLectureDuration, false, false, true);
				Stages = new List<Stage>(new Stage[1] { timedStage });
				base.ConfigureInteraction();
			}

			public override void Init(ref InteractionInstanceParameters parameters)
			{
				base.Init(ref parameters);
				Definition definition = parameters.InteractionDefinition as Definition;
				if (definition != null)
				{
					mLectureTopic = definition.lectureTopic;
				}
				if (mLectureTopic == SkillNames.None)
				{
					mLectureTopic = PickRandomKnownSkill();
				}
				if (mLectureTopic != SkillNames.None)
				{
					SetInteractionName(LocalizeString("GiveLectureTooltip", SkillManager.GetStaticSkill(mLectureTopic).Name));
				}
				else
				{
					SetInteractionName(LocalizeString("GiveLecture"));
				}
			}

			protected override bool Run()
			{
				if (mLectureTopic == SkillNames.None)
				{
					return false;
				}
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				Target.mCurrentLectureTopic = mLectureTopic;
				int num = Actor.SkillManager.GetSkillLevel(mLectureTopic);
				if (num < 0)
				{
					num = 0;
				}
				Target.mCurrentLectureSkillGain = kRateOfSkillGainForLecture[num];
				EnterStateMachine("podium", "Enter", "x");
				BeginCommodityUpdates();
				AnimateSim("GiveLecture");
				mReactionBroadcaster = new ReactionBroadcaster(Actor, SpeechListenBroadcaster, OnLectureEnter);
				StartStages();
				bool flag = DoLoop(ExitReason.Default, LectureLoop, mCurrentStateMachine);
				EndCommodityUpdates(flag);
				AnimateSim("Exit");
				Target.mCurrentLectureTopic = SkillNames.None;
				Target.mCurrentLectureSkillGain = 0f;
				StandardExit();
				return flag;
			}

			public override void Cleanup()
			{
				if (mReactionBroadcaster != null)
				{
					mReactionBroadcaster.Dispose();
					mReactionBroadcaster = null;
				}
				base.Cleanup();
			}

			public void LectureLoop(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime > mLectureDuration)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				int num = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
				if (num < 0)
				{
					num = 0;
				}
				if (!RandomUtil.RandomChance01(kMicrophoneFeedbackChance[num]))
				{
					return;
				}
				AnimateSim("feedback");
				foreach (Sim mWatcher in Target.mWatchers)
				{
					if (RandomUtil.RandomChance01(kFeedbackEpicFailChance))
					{
						mWatcher.AddExitReason(ExitReason.Canceled);
					}
				}
			}

			public void OnLectureEnter(Sim s, ReactionBroadcaster broadcaster)
			{
				if (s != Actor && s.SimDescription.AssignedRole == null)
				{
					int num = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
					if (num < 0)
					{
						num = 0;
					}
					if (RandomUtil.RandomChance01(kChanceToListenToSpeech[num]))
					{
						s.InteractionQueue.AddAfterCheckingForDuplicates(WatchLecture.Singleton.CreateInstance(Target, s, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), false, true));
					}
				}
			}

			private SkillNames PickRandomKnownSkill()
			{
				List<SkillNames> listKnownSkills = Definition.GetListKnownSkills(Actor);
				if (listKnownSkills.Count > 0)
				{
					return RandomUtil.GetRandomObjectFromList(listKnownSkills);
				}
				return SkillNames.None;
			}

			public override string GetInteractionName()
			{
				if (!string.IsNullOrEmpty(mOverrideInteractionName))
				{
					return mOverrideInteractionName;
				}
				return base.GetInteractionName();
			}

			public void SetInteractionName(string interactionName)
			{
				mOverrideInteractionName = interactionName;
			}
		}

		private sealed class WatchLecture : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, WatchLecture>
			{
				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			private SkillNames mLectureTopic;

			private float mSkillGain;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Target.RouteToWatch(Actor))
				{
					return false;
				}
				if (Target.mCurrentLectureTopic != SkillNames.None)
				{
					mLectureTopic = Target.mCurrentLectureTopic;
					mSkillGain = Target.mCurrentLectureSkillGain;
					StandardEntry(false);
					Target.RegisterWatcher(Actor);
					EnterStateMachine("GenericWatch", "Enter", "x");
					AnimateSim("NeutralWatchLoop");
					Actor.RegisterGroupTalk();
					BeginCommodityUpdates();
					Actor.SkillManager.StartGainAndAddSkillIfNeeded(mLectureTopic, mSkillGain);
					bool flag = DoLoop(ExitReason.Default, WatchLoop, null);
					Actor.SkillManager.StopSkillGain(mLectureTopic);
					EndCommodityUpdates(flag);
					Actor.UnregisterGroupTalk();
					AnimateSim("Exit");
					Target.UnregisterWatcher(Actor);
					StandardExit(false, false);
					return flag;
				}
				return false;
			}

			private void WatchLoop(StateMachineClient smc, LoopData data)
			{
				if (!Target.InUse)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}
		}

		public sealed class ComplainAboutWorld : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, ComplainAboutWorld>
			{
				protected override bool Test(Sim actor, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.IsInUseAtProtest)
					{
						return false;
					}
					InfluenceSkillRebel skill = actor.SkillManager.GetSkill<InfluenceSkillRebel>(SkillNames.InfluenceRebel);
					if (skill == null || (float)skill.CurrentUnlockLevel < kRebelUnlockLevelRequired)
					{
						return false;
					}
					return true;
				}

				protected override string GetInteractionName(Sim actor, Podium target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:ComplainAboutWorld");
				}
			}

			[Tunable]
			[TunableComment("Range: Int.  Description: Rebel influence unlock level required to use this social.")]
			private static float kRebelUnlockLevelRequired = 2f;

			[TunableComment("Input: Strings.  Description: Names of icons that will be used in the LHS of an equation.")]
			[Tunable]
			private static string[] kObjectIcons = new string[33]
			{
				"balloon_bait", "balloon_bandaid", "balloon_baseball", "balloon_beetles", "balloon_bodysculptor", "balloon_boxinggloves", "balloon_burglar", "balloon_cash", "balloon_clown", "balloon_dishes",
				"balloon_flies", "balloon_football", "balloon_ghost", "balloon_meat", "balloon_missle", "balloon_moodlet_betrayed", "balloon_moodlet_buzzCrash", "balloon_moodlet_drowning", "balloon_moodlet_fired", "balloon_moodlet_heartbroken",
				"balloon_moodlet_intrigued", "balloon_moodlet_mourning", "balloon_moodlet_singed", "balloon_moodlet_throwLameParty", "balloon_planet", "balloon_pumped", "balloon_rain", "balloon_siren", "balloon_smelly", "balloon_tank",
				"balloon_trait_meanspirited", "balloon_trash", "balloon_vote"
			};

			[Tunable]
			[TunableComment("Range: Float.  Description: How long, in minutes, a single icon remains visible.")]
			private static float kTimeIntervalBetweenIcons = 2f;

			private int mNextIcon = -1;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("podium", "Enter", "x");
				AnimateSimNoYield("RileCrowd");
				mNextIcon = RandomUtil.GetInt(kObjectIcons.Length - 1);
				bool flag = DoLoop(ExitReason.Default | ExitReason.MaxSkillPointsReached, MyLoop, null, kTimeIntervalBetweenIcons);
				EndCommodityUpdates(flag);
				AnimateSim("Exit");
				StandardExit();
				return flag;
			}

			private void MyLoop(StateMachineClient smc, LoopData data)
			{
				ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(kObjectIcons[mNextIcon]);
				balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
				mNextIcon = (mNextIcon + RandomUtil.GetInt(kObjectIcons.Length - 2)) % kObjectIcons.Length;
				if (data.mLifeTime > kMaxTimeToDoProtestInteractions)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}
		}

		private sealed class GiveLesson : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, GiveLesson>
			{
				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			[Tunable]
			private static float kLectureDuration = 15f;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				TimedStage timedStage = new TimedStage(GetInteractionName(), kLectureDuration, false, false, true);
				Stages = new List<Stage>(new Stage[1] { timedStage });
				base.ConfigureInteraction();
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("podium", "Enter", "x");
				BeginCommodityUpdates();
				AnimateSim("GiveLecture");
				StartStages();
				bool flag = DoLoop(ExitReason.Default, LectureLoop, mCurrentStateMachine);
				EndCommodityUpdates(flag);
				AnimateSim("Exit");
				StandardExit();
				return flag;
			}

			public void LectureLoop(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime > kLectureDuration)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				int num = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
				if (num < 0)
				{
					num = 0;
				}
				if (RandomUtil.RandomChance01(kMicrophoneFeedbackChance[num]))
				{
					AnimateSim("feedback");
				}
			}
		}

		private sealed class AnnounceProtest : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, AnnounceProtest>
			{
				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate2;

				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate3;

				protected override string GetInteractionName(Sim actor, Podium target, InteractionObjectPair iop)
				{
					return LocalizeString("AnnounceProtest") + Localization.Ellipsis;
				}

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (ImprovedProtestSituation.FindProtestByOrganizer(a) != null)
					{
						greyedOutTooltipCallback = () => LocalizeString("OnePerSimDisabledText");
						return false;
					}
					List<IMapTagPickerInfo> list = ImprovedProtestHelperObject.FindMapTagPickerInfo();
					if (list.Count == 0)
					{
						greyedOutTooltipCallback = () => LocalizeString("NoMoreValidLotsDisabledText");
						return false;
					}
					return !target.IsInUseAtProtest;
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/HobbiesSkills/Podium";

			private int mInitialPulseCount;

			private bool mScheduledProtest;

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/HobbiesSkills/Podium:" + name, parameters);
			}

			private static string LocalizeString(bool isFemale, string name, params object[] parameters)
			{
				return Localization.LocalizeString(isFemale, "Gameplay/Objects/HobbiesSkills/Podium:" + name, parameters);
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("AnnounceProtest", "Enter", "x");
				AddPersistentScriptEventHandler(101u, ShowDialog);
				BeginCommodityUpdates();
				mCurrentStateMachine.RequestState("x", "Announce");
				mCurrentStateMachine.RequestState("x", "Exit");
				EndCommodityUpdates(mScheduledProtest);
				StandardExit();
				return mScheduledProtest;
			}

			public void ShowDialog(StateMachineClient sender, IEvent evt)
			{
				List<IMapTagPickerInfo> list = ImprovedProtestHelperObject.FindMapTagPickerInfo();
				if (list.Count == 0)
				{
					return;
				}
				string titleText = LocalizeString("ChooseProtestLocation");
				string confirmText = LocalizeString("ConfirmProtestLocation");
				IMapTagPickerInfo mapTagPickerInfo = MapTagPickerDialog.Show(list, titleText, confirmText);
				if (mapTagPickerInfo == null)
				{
					return;
				}
				List<ImprovedProtestSituationType> list2 = new List<ImprovedProtestSituationType>();
				list2.Add(ImprovedProtestSituationType.StandardProtest);
				InfluenceSkillRebel skill = Actor.SkillManager.GetSkill<InfluenceSkillRebel>(SkillNames.InfluenceRebel);
				int num = (int)((skill != null) ? skill.CurrentUnlockLevel : 0);
				if (num >= ImprovedProtestSituation.HungerStrike.kRebelScoreToUnlock)
				{
					list2.Add(ImprovedProtestSituationType.HungerStrike);
				}
				if (num >= ImprovedProtestSituation.Riot.kRebelScoreToUnlock)
				{
					list2.Add(ImprovedProtestSituationType.Riot);
				}
				List<AnnounceProtestDialog.ProtestOptionData> list3 = new List<AnnounceProtestDialog.ProtestOptionData>();
				foreach (ImprovedProtestCauses value in Enum.GetValues(typeof(ImprovedProtestCauses)))
				{
					if (value == ImprovedProtestCauses.Invalid || value == ImprovedProtestCauses.Count)
					{
						continue;
					}
					AnnounceProtestDialog.ProtestOptionData protestOptionData = new AnnounceProtestDialog.ProtestOptionData();
					protestOptionData.mCause = value;
					protestOptionData.mDifficulty = ImprovedProtestSituation.kCauseDifficulty[(int)value];
					protestOptionData.mCauseIconName = ImprovedProtestSituation.kCauseIconNames[(int)value];
					switch (value)
					{
					case ImprovedProtestCauses.PeopleAreNotHappyEnough:
						if (num >= ImprovedProtestSituation.kRebelUnlockLevelToProtestHappiness)
						{
							list3.Add(protestOptionData);
						}
						break;
					case ImprovedProtestCauses.PeopleAreTooPoor:
						if (num >= ImprovedProtestSituation.kRebelUnlockLevelToProtestMoney)
						{
							list3.Add(protestOptionData);
						}
						break;
					case ImprovedProtestCauses.WorldResourcesTooLow:
						if (num >= ImprovedProtestSituation.kRebelUnlockLevelToProtestSpawners)
						{
							list3.Add(protestOptionData);
						}
						break;
					case ImprovedProtestCauses.Underskilled:
						if (num >= ImprovedProtestSituation.kRebelUnlockLevelToProtestSkills)
						{
							list3.Add(protestOptionData);
						}
						break;
					case ImprovedProtestCauses.HarshGradingAtUniversity:
						if (num >= ImprovedProtestSituation.kRebelUnlockLevelToProtestGrades && GameUtils.IsUniversityWorld())
						{
							list3.Add(protestOptionData);
						}
						break;
					default:
						list3.Add(protestOptionData);
						break;
					}
				}
				AnnounceProtestDialog.ProtestData protestData = AnnounceProtestDialog.Show(Actor.SimDescription, list2, list3);
				if (protestData != null)
				{
					mScheduledProtest = true;
					Lot lot = LotManager.GetLot(mapTagPickerInfo.LotId);
					float hoursPassedOfDay = SimClock.HoursPassedOfDay;
					float num2 = 0f;
					num2 = ((!(hoursPassedOfDay > (float)protestData.mTime)) ? ((float)protestData.mTime - hoursPassedOfDay) : (24f - (hoursPassedOfDay - (float)protestData.mTime)));
					long ticks = SimClock.ConvertToTicks(num2, TimeUnit.Hours);
					DateAndTime dateAndTime = SimClock.CurrentTime() + new DateAndTime(ticks);
					ReactionBroadcaster.CreateOneShotPulse(Actor, kProtestAnnounceBroadcastParams, AnnounceBroadcastCallback);
					int initialScore = (int)((float)mInitialPulseCount * kScorePerPersonWhoHeardAnnounce);
					ImprovedProtestSituation.CancelNPCProtest(lot);
					ImprovedProtestSituation.Create(Actor, lot, dateAndTime, initialScore, protestData.mType, protestData.mCause);
					ActiveTopic.AddToSim(Actor, "ProtestOrganizer");
					Actor.ShowTNSIfSelectable(TNSNames.ScheduledAnImprovedProtest, Actor, lot, Actor, lot.Name, dateAndTime);
				}
			}

			public void AnnounceBroadcastCallback(Sim s, ReactionBroadcaster broadcaster)
			{
				if (s != Actor)
				{
					mInitialPulseCount++;
				}
			}
		}

		public sealed class GiveImpassionedSpeech : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, GiveImpassionedSpeech>
			{
				protected override string GetInteractionName(Sim a, Podium target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:GiveImpassionedSpeech");
				}

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtestByProtestor(a);
					if (improvedProtestSituation == null || improvedProtestSituation.Podium != target)
					{
						return false;
					}
					return target.IsInUseAtProtest;
				}
			}

			private int mSkillLevel;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					Route route = Target.CreateRouteToPodium(Actor);
					if (route == null)
					{
						return false;
					}
					if (!Actor.DoRoute(route))
					{
						return false;
					}
					mSkillLevel = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
					if (mSkillLevel < 0)
					{
						mSkillLevel = 0;
					}
					StandardEntry();
					BeginCommodityUpdates();
					EnterStateMachine("podium", "Enter", "x");
					ReactionBroadcasterParams reactionBroadcasterParams = kProtestInteractionReactionBroadcastParams.Clone();
					reactionBroadcasterParams.PulseRadius *= kRangeScaleBasedOnCharisma[mSkillLevel];
					ReactionBroadcaster.CreateOneShotPulse(Actor, reactionBroadcasterParams, Target.ReactLoopingToPodiumInteractions);
					mCurrentStateMachine.RequestState("x", "ImpassionedSpeech");
					bool succeeded = DoLoop(ExitReason.Default, SpeechLoop, mCurrentStateMachine);
					ReactionBroadcaster.CreateOneShotPulse(Actor, kProtestInteractionReactionBroadcastParams, Target.ReactToPodiumInteractions);
					mCurrentStateMachine.RequestState("x", "Exit");
					EndCommodityUpdates(succeeded);
					StandardExit();
					improvedProtestSituation.AddToProtestScore(ImprovedProtestSituation.kBonusFromGiveImpassionedSpeech);
					return true;
				}
				return false;
			}

			private void SpeechLoop(StateMachineClient smc, LoopData data)
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(improvedProtestSituation.GetSpeechBalloon());
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
				}
				if (data.mLifeTime > kMaxTimeToDoProtestInteractions)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				if (RandomUtil.RandomChance01(kMicrophoneFeedbackChance[mSkillLevel]))
				{
					AnimateSim("feedback");
				}
			}

			public override void Cleanup()
			{
				if (Target.mSelfDestroy)
				{
					Simulator.DestroyObject(Target.ObjectId);
				}
				base.Cleanup();
			}
		}

		public sealed class RileTheCrowd : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, RileTheCrowd>
			{
				protected override string GetInteractionName(Sim a, Podium target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:RileTheCrowd");
				}

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtestByProtestor(a);
					if (improvedProtestSituation == null || improvedProtestSituation.Podium != target)
					{
						return false;
					}
					return target.IsInUseAtProtest;
				}
			}

			private int mSkillLevel;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					Route route = Target.CreateRouteToPodium(Actor);
					if (route == null)
					{
						return false;
					}
					if (!Actor.DoRoute(route))
					{
						return false;
					}
					mSkillLevel = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
					if (mSkillLevel < 0)
					{
						mSkillLevel = 0;
					}
					StandardEntry();
					EnterStateMachine("podium", "Enter", "x");
					BeginCommodityUpdates();
					mCurrentStateMachine.RequestState("x", "RileCrowd");
					ReactionBroadcasterParams reactionBroadcasterParams = kProtestInteractionReactionBroadcastParams.Clone();
					reactionBroadcasterParams.PulseRadius *= kRangeScaleBasedOnCharisma[mSkillLevel];
					ReactionBroadcaster.CreateOneShotPulse(Actor, reactionBroadcasterParams, Target.ReactLoopingToPodiumInteractions);
					bool succeeded = DoLoop(ExitReason.Default, SpeechLoop, mCurrentStateMachine);
					mCurrentStateMachine.RequestState("x", "Exit");
					EndCommodityUpdates(succeeded);
					StandardExit();
					improvedProtestSituation.AddToProtestScore(ImprovedProtestSituation.kBonusFromRileTheCrowd);
					return true;
				}
				return false;
			}

			private void SpeechLoop(StateMachineClient smc, LoopData data)
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(improvedProtestSituation.GetSpeechBalloon());
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
				}
				if (data.mLifeTime > kMaxTimeToDoProtestInteractions)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				if (RandomUtil.RandomChance01(kMicrophoneFeedbackChance[mSkillLevel]))
				{
					AnimateSim("feedback");
				}
			}

			public override void Cleanup()
			{
				if (Target.mSelfDestroy)
				{
					Simulator.DestroyObject(Target.ObjectId);
				}
				base.Cleanup();
			}
		}

		public sealed class LeadAChant : Interaction<Sim, Podium>
		{
			private sealed class Definition : InteractionDefinition<Sim, Podium, LeadAChant>
			{
				protected override string GetInteractionName(Sim a, Podium target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:LeadAChant");
				}

				protected override bool Test(Sim a, Podium target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtestByProtestor(a);
					if (improvedProtestSituation == null || improvedProtestSituation.Podium != target)
					{
						return false;
					}
					return target.IsInUseAtProtest;
				}
			}

			private const string kSoundEffectName = "crowd_chant_response";

			private ObjectSound mChantSound;

			private int mSkillLevel;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					Route route = Target.CreateRouteToPodium(Actor);
					if (route == null)
					{
						return false;
					}
					if (!Actor.DoRoute(route))
					{
						return false;
					}
					mSkillLevel = Actor.SkillManager.GetSkillLevel(SkillNames.Charisma);
					if (mSkillLevel < 0)
					{
						mSkillLevel = 0;
					}
					StandardEntry();
					EnterStateMachine("podium", "Enter", "x");
					BeginCommodityUpdates();
					ReactionBroadcasterParams reactionBroadcasterParams = kProtestInteractionReactionBroadcastParams.Clone();
					reactionBroadcasterParams.PulseRadius *= kRangeScaleBasedOnCharisma[mSkillLevel];
					ReactionBroadcaster.CreateOneShotPulse(Actor, reactionBroadcasterParams, Target.ReactLoopingToPodiumInteractions);
					mCurrentStateMachine.AddPersistentScriptEventHandler(1001u, ChantCallback);
					mCurrentStateMachine.RequestState("x", "LeadChant");
					bool succeeded = DoLoop(ExitReason.Default, SpeechLoop, mCurrentStateMachine);
					ReactionBroadcaster.CreateOneShotPulse(Actor, kProtestInteractionReactionBroadcastParams, Target.ReactToPodiumInteractions);
					mCurrentStateMachine.RequestState("x", "Exit");
					EndCommodityUpdates(succeeded);
					StandardExit();
					improvedProtestSituation.AddToProtestScore(ImprovedProtestSituation.kBonusFromLeadAChant);
					return true;
				}
				return false;
			}

			private void SpeechLoop(StateMachineClient smc, LoopData data)
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null)
				{
					ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(improvedProtestSituation.GetSpeechBalloon());
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
				}
				if (data.mLifeTime > kMaxTimeToDoProtestInteractions)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				if (RandomUtil.RandomChance01(kMicrophoneFeedbackChance[mSkillLevel]))
				{
					AnimateSim("feedback");
				}
			}

			public void ChantCallback(StateMachineClient smc, IEvent evt)
			{
				ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(Target.LotCurrent);
				if (improvedProtestSituation != null && RandomUtil.CoinFlip() && mChantSound == null && improvedProtestSituation.Protesters.Count >= 8)
				{
					mChantSound = new ObjectSound(Target.ObjectId, "crowd_chant_response");
					mChantSound.Start(SoundFinished);
				}
			}

			public void SoundFinished(uint soundHandle, ulong objectId, uint stopReason)
			{
				mChantSound.Stop();
				mChantSound.Dispose();
				mChantSound = null;
			}

			public override void Cleanup()
			{
				if (Target.mSelfDestroy)
				{
					Simulator.DestroyObject(Target.ObjectId);
				}
				base.Cleanup();
			}
		}

		public sealed class RespondToPodium : Interaction<Sim, Sim>
		{
			private sealed class Definition : InteractionDefinition<Sim, Sim, RespondToPodium>
			{
				protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:RespondToPodium");
				}

				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Actor.RouteTurnToFace(Target.Position);
				Actor.LookAtManager.SetInteractionLookAt(Target, 200, LookAtJointFilter.HeadBones);
				StandardEntry();
				EnterStateMachine("ReactToPodium", "Enter", "x");
				if (RandomUtil.CoinFlip())
				{
					mCurrentStateMachine.RequestState("x", "SpiritFingers");
				}
				else
				{
					mCurrentStateMachine.RequestState("x", "Cheer");
				}
				mCurrentStateMachine.RequestState("x", "Exit");
				StandardExit();
				return true;
			}
		}

		public sealed class RespondToPodiumLooping : Interaction<Sim, Sim>
		{
			private sealed class Definition : InteractionDefinition<Sim, Sim, RespondToPodiumLooping>
			{
				protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:RespondToPodium");
				}

				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Route route = Actor.CreateRoute();
				route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
				route.PlanToPointRadialRange(Target.Position, kMinWatchDistance, kMaxWatchDistance);
				if (!Actor.DoRoute(route))
				{
					return false;
				}
				Actor.RouteTurnToFace(Target.Position);
				Actor.LookAtManager.SetInteractionLookAt(Target, 200, LookAtJointFilter.HeadBones);
				StandardEntry();
				EnterStateMachine("ReactToPodium", "Enter", "x");
				mCurrentStateMachine.RequestState("x", "SpiritFingersLoop");
				DoLoop(ExitReason.Default, RespondLoop, mCurrentStateMachine);
				if (RandomUtil.CoinFlip())
				{
					mCurrentStateMachine.RequestState("x", "Cheer");
				}
				mCurrentStateMachine.RequestState("x", "Exit");
				StandardExit();
				return true;
			}

			private void RespondLoop(StateMachineClient smc, LoopData data)
			{
				InteractionInstance headInteraction = Target.InteractionQueue.GetHeadInteraction();
				if (headInteraction == null || (headInteraction.InteractionDefinition != LeadAChant.Singleton && headInteraction.InteractionDefinition != GiveImpassionedSpeech.Singleton))
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				else if (RandomUtil.RandomChance01(kSpiritFingerChance))
				{
					smc.RequestState("x", "fingers");
				}
			}
		}

		public sealed class BeRiledUp : Interaction<Sim, Sim>
		{
			private sealed class Definition : InteractionDefinition<Sim, Sim, BeRiledUp>
			{
				protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Systems/ImprovedProtestSituation:BeRiledUp");
				}

				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Route route = Actor.CreateRoute();
				route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
				route.PlanToPointRadialRange(Target.Position, kMinWatchDistance, kMaxWatchDistance);
				if (!Actor.DoRoute(route))
				{
					return false;
				}
				Actor.RouteTurnToFace(Target.Position);
				Actor.LookAtManager.SetInteractionLookAt(Target, 200, LookAtJointFilter.HeadBones);
				StandardEntry();
				EnterStateMachine("ReactToPodium", "Enter", "x");
				mCurrentStateMachine.RequestState("x", "BeRiledUp");
				DoLoop(ExitReason.Default, RespondLoop, mCurrentStateMachine);
				mCurrentStateMachine.RequestState("x", "Exit");
				StandardExit();
				return true;
			}

			private void RespondLoop(StateMachineClient smc, LoopData data)
			{
				InteractionInstance headInteraction = Target.InteractionQueue.GetHeadInteraction();
				if (headInteraction == null || headInteraction.InteractionDefinition != RileTheCrowd.Singleton)
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}
		}

		private static readonly string sLocalizationKey = "Sims3.Gameplay.Objects.HobbiesSkills".Substring(6).Replace('.', '/') + "/Podium";

		public SkillNames mCurrentLectureTopic;

		public float mCurrentLectureSkillGain;

		private ImprovedProtestSituationType mCurrentProtestType;

		public List<Sim> mWatchers = new List<Sim>();

		protected bool mSelfDestroy;

		[Tunable]
		[TunableComment("Broadcaster params for drawing Sims in while giving a speech.")]
		private static ReactionBroadcasterParams kSpeechListenBroadcaster = new ReactionBroadcasterParams();

		[Tunable]
		[TunableComment("Chance per Charisma skill level to catch sims caught in the podium's broadcaster")]
		private static float[] kChanceToListenToSpeech = new float[11]
		{
			0.2f, 0.25f, 0.3f, 0.35f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f,
			1f
		};

		[Tunable]
		[TunableComment("Rate of skill gain of Sims listening to a lecture per Skill level of lecturer (Levels 1-10)")]
		private static float[] kRateOfSkillGainForLecture = new float[11]
		{
			0f, 0.2f, 0.3f, 0.4f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f,
			2f
		};

		[TunableComment("Range:  0+  Description:  The minimum time to lecture")]
		[Tunable]
		private static float kLectureDurationMinimum = 60f;

		[Tunable]
		[TunableComment("Range:  0+  Description:  The maximum time to lecture")]
		private static float kLectureDurationMaximum = 120f;

		[TunableComment("Minimum distance a sim will stand away from the podium to watch.")]
		[Tunable]
		private static float kMinWatchDistance = 3f;

		[TunableComment("Maximum distance a sim will stand away from the podium to watch.")]
		[Tunable]
		private static float kMaxWatchDistance = 6f;

		[Tunable]
		[TunableComment("Protest score multiplier for each sim who 'heard' the announce.")]
		private static float kScorePerPersonWhoHeardAnnounce = 5f;

		[TunableComment("Protest announcement broadcaster.")]
		[Tunable]
		private static ReactionBroadcasterParams kProtestAnnounceBroadcastParams = new ReactionBroadcasterParams();

		[TunableComment("Chance per Charisma level per loop to cause microphone feedback.  Float 0-1.")]
		[Tunable]
		private static float[] kMicrophoneFeedbackChance = new float[11]
		{
			0.2f, 0.18f, 0.15f, 0.13f, 0.1f, 0.06f, 0.04f, 0.02f, 0f, 0f,
			0f
		};

		[Tunable]
		[TunableComment("Chance on microphone feedback to cause the crowd to leave.")]
		private static float kFeedbackEpicFailChance = 0.05f;

		[Tunable]
		[TunableComment("Protest announcement broadcaster.")]
		private static ReactionBroadcasterParams kProtestInteractionReactionBroadcastParams = new ReactionBroadcasterParams();

		[Tunable]
		[TunableComment("Amount to scale range of broadcaster based on Charisma.  Float 1+.")]
		private static float[] kRangeScaleBasedOnCharisma = new float[11]
		{
			1f, 1f, 1f, 1f, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.75f,
			2f
		};

		[Tunable]
		[TunableComment("Chance to be lame while watching give impassioned speech or lead a chant.")]
		private static float kSpiritFingerChance = 0.25f;

		[Tunable]
		[TunableComment("Longest time to do a protest interaction.  Sim Minutes")]
		private static float kMaxTimeToDoProtestInteractions = 15f;

		[Tunable]
		[TunableComment("Longest time to do a practice speech interaction.  Sim Minutes")]
		private static float kMaxTimeToDoPracticeSpeech = 120f;

		public static ReactionBroadcasterParams SpeechListenBroadcaster
		{
			get
			{
				return kSpeechListenBroadcaster;
			}
		}

		public bool IsInUseAtProtest
		{
			get
			{
				return mCurrentProtestType != ImprovedProtestSituationType.Invalid;
			}
		}

		public ImprovedProtestSituationType CurrentProtestType
		{
			get
			{
				return mCurrentProtestType;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString(sLocalizationKey + ":" + name, parameters);
		}

		public override void OnCreation()
		{
			base.OnCreation();
		}

		public override void OnStartup()
		{
			AddInteraction(PracticeSpeech.Singleton);
			AddInteraction(GiveLecture.Singleton);
			AddInteraction(LeadAChant.Singleton);
			AddInteraction(RileTheCrowd.Singleton);
			AddInteraction(GiveImpassionedSpeech.Singleton);
			AddInteraction(ComplainAboutWorld.Singleton);
			AddInteraction(AnnounceProtest.Singleton);
		}

		public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
		{
			if (slot == Slot.ContainmentSlot_0)
			{
				return false;
			}
			return base.HandToolAllowPlacementInSlot(objectToPlaceInSlot, slot, checks);
		}

		public bool RouteToWatch(Sim actor)
		{
			bool flag = true;
			float num = (actor.Position - Position).Length();
			if (num > kMinWatchDistance && num < kMaxWatchDistance)
			{
				flag = !actor.CouldSeeObject(this, actor.Position);
			}
			if (flag)
			{
				Route route = actor.CreateRoute();
				route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
				route.PlanToPointRadialRange(Position, kMinWatchDistance, kMaxWatchDistance);
				if (!actor.DoRoute(route))
				{
					return false;
				}
			}
			else
			{
				actor.RouteTurnToFace(Position);
			}
			return true;
		}

		public Route CreateRouteToPodium(Sim actor)
		{
			if (actor == null)
			{
				return null;
			}
			ImprovedProtestSituation improvedProtestSituation = ImprovedProtestSituation.FindProtest(LotCurrent);
			Jig setupJig = improvedProtestSituation.SetupJig;
			Route route = actor.CreateRoute();
			ulong[] array = new ulong[1];
			ObjectGuid objectId = setupJig.ObjectId;
			array[0] = objectId.mValue;
			route.SetLockKeys(array);
			route.AddObjectToIgnoreForRoute(objectId);
			route.AddObjectToIgnoreForRoute(actor.ObjectId);
			route.PlanToSlot(this, Slot.RoutingSlot_0);
			return route;
		}

		private void DoReactionLogic(Sim potentialReactor, List<InteractionDefinition> toCheck, InteractionDefinition toPush)
		{
			Sim sim = null;
			foreach (Sim item in mActorsUsingMe)
			{
				if (item == null || item.InteractionQueue == null)
				{
					continue;
				}
				foreach (InteractionDefinition item2 in toCheck)
				{
					if (item.InteractionQueue.HasInteractionOfType(item2))
					{
						sim = item;
					}
				}
			}
			if (sim != null)
			{
				int num = sim.SkillManager.GetSkillLevel(SkillNames.Charisma);
				if (num < 0)
				{
					num = 0;
				}
				if (RandomUtil.RandomChance01(kChanceToListenToSpeech[num]))
				{
					InteractionInstance entry = toPush.CreateInstance(sim, potentialReactor, new InteractionPriority(InteractionPriorityLevel.High), true, true);
					potentialReactor.InteractionQueue.AddNext(entry);
				}
			}
		}

		public void ReactToPodiumInteractions(Sim s, ReactionBroadcaster broadcaster)
		{
			List<InteractionDefinition> list = new List<InteractionDefinition>();
			list.Add(LeadAChant.Singleton);
			list.Add(GiveImpassionedSpeech.Singleton);
			list.Add(RileTheCrowd.Singleton);
			DoReactionLogic(s, list, RespondToPodium.Singleton);
		}

		public void ReactLoopingToPodiumInteractions(Sim s, ReactionBroadcaster broadcaster)
		{
			List<InteractionDefinition> list = new List<InteractionDefinition>();
			list.Add(LeadAChant.Singleton);
			list.Add(GiveImpassionedSpeech.Singleton);
			DoReactionLogic(s, list, RespondToPodiumLooping.Singleton);
		}

		public void ReactToPodiumBeRiledUp(Sim s, ReactionBroadcaster broadcaster)
		{
			List<InteractionDefinition> list = new List<InteractionDefinition>();
			list.Add(RileTheCrowd.Singleton);
			DoReactionLogic(s, list, BeRiledUp.Singleton);
		}

		public void SetInUseAtProtest(ImprovedProtestSituationType setTo)
		{
			mCurrentProtestType = setTo;
		}

		public InteractionDefinition GetRandomLectureInteraction()
		{
			return GiveLesson.Singleton;
		}

		public void SetToSelfDestroy()
		{
			mSelfDestroy = true;
		}

		public void RegisterWatcher(Sim watcher)
		{
			mWatchers.Add(watcher);
		}

		public void UnregisterWatcher(Sim watcher)
		{
			mWatchers.Remove(watcher);
		}
	}
}
