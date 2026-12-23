using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.ShelvesStorage;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Miscellaneous
{
	public class ActorTrailer : Dresser, IPlaceableObject, IHasRouteRadius, IUsesParkingSpace, ICanCountAsBeingIndoors, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		private class Enter : Interaction<Sim, ActorTrailer>, ICountsAsIndoorInteraction
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, Enter>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.SimIsInside(a))
					{
						return false;
					}
					return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				return Target.RouteToAndEnterActorTrailer(Actor, this);
			}
		}

		public class Exit : Interaction<Sim, ActorTrailer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, Exit>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.SimIsInside(a);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				return Target.RouteOutOfActorTrailer(Actor, this);
			}
		}

		private class InviteIn : Interaction<Sim, ActorTrailer>
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, InviteIn>
			{
				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate6;

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					Sim sim = parameters.Actor as Sim;
					ActorTrailer actorTrailer = parameters.Target as ActorTrailer;
					NumSelectableRows = Capacity - actorTrailer.UseCount;
					PopulateSimPicker(ref parameters, out listObjs, out headers, GetValidSims(actorTrailer, sim, sim.LotCurrent), false);
				}

				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!target.SimIsInside(a))
					{
						return false;
					}
					if (target.NumOccupants() >= Capacity)
					{
						greyedOutTooltipCallback = () => LocalizeString("AtMaxCapacity");
						return false;
					}
					return GetValidSims(target, a, target.LotCurrent).Count > 0;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				foreach (Sim selectedObject in SelectedObjects)
				{
					if (selectedObject != null)
					{
						selectedObject.InteractionQueue.AddNext(Enter.Singleton.CreateInstance(Target, selectedObject, GetPriority(), false, true));
					}
				}
				return true;
			}
		}

		private class AskAllToLeave : ImmediateInteraction<Sim, ActorTrailer>
		{
			private sealed class Definition : ImmediateInteractionDefinition<Sim, ActorTrailer, AskAllToLeave>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!target.SimIsInside(a))
					{
						return target.NumOccupants() > 0;
					}
					return target.NumOccupants() > 1;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Target.RemoveSimsExceptFor(Actor);
				return true;
			}
		}

		private class Sleep : Interaction<Sim, ActorTrailer>, ISleeping, ICountsAsIndoorInteraction
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, Sleep>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
				}
			}

			[TunableComment("Range: Positive floats.  Description:  Energy multiplier for the bed.")]
			[Tunable]
			private static float kEnergyMultiplier = 4f;

			[Tunable]
			[TunableComment("Range: Positive floats.  Description:  The minimum number of Sim hours a Sim must sleep to have a chance of getting the 'Bad Night's Sleep' buff when waking up.")]
			private static float kBadNightSleepHoursToGainBuff = 4f;

			[TunableComment("Range: Positive float values.  Description:  The chance that a Sim will get the 'Bad Night's Sleep' buff if he or she has slept enough hours to gain the buff.")]
			[Tunable]
			private static float kBadNightSleepBuffChance = 0.8f;

			[Tunable]
			[TunableComment("Range: Positive floats.  Description:  The minimum number of Sim hours an Unlucky Sim must sleep to have a chance of getting the 'Feeling Unlucky' buff when waking up.")]
			private static float kUnluckyTraitHoursToGainBuff = 4f;

			[TunableComment("Range: Positive float values.  Description:  The chance that an Unlucky Sim will get the 'Feeling Unlucky' buff if he or she has slept enough hours to gain the buff.")]
			[Tunable]
			private static float kFeelingUnluckySleepBuffChance = 0.8f;

			[Tunable]
			[TunableComment("Range: Positive floats.  Description:  The minimum number of Sim hours a Lucky Sim must sleep to have a chance of getting the 'Feeling Lucky' buff when waking up.")]
			private static float kLuckyTraitHoursToGainBuff = 4f;

			[TunableComment("Range: Positive floats.  Description:  The minimum number of Sim hours a Grmpy Sim must sleep to have a chance of getting the 'Out Of Sorts' buff when waking up.")]
			[Tunable]
			private static float kGrumpyTraitHoursToGainBuff = 4f;

			[Tunable]
			[TunableComment("Range: Positive float values.  Description:  The chance that a Lucky Sim will get the 'Feeling Lucky' buff if he or she has slept enough hours to gain the buff.")]
			private static float kFeelingLuckySleepBuffChance = 0.8f;

			[Tunable]
			[TunableComment("Range: Positive float values.  Description:  The chance that a Grumpy Sim will get the 'Out Of Sorts' buff if he or she has slept enough hours to gain the buff.")]
			private static float kOutOfSortsSleepBuffChance = 0.8f;

			[TunableComment("Range: Positive float values.  Description:  The chance that sleeping in an actor trailer will give Sim the 'Slept Like a Star' buff.")]
			[Tunable]
			private static float kSleptLikeAStarBuffChance = 0.8f;

			[TunableComment("Range: Positive floats.  Description:  The minimum number of Sim hours a Sim must sleep in an actor trailer to have a chance of getting the 'Slept Like a Star' buff when waking up.")]
			[Tunable]
			private static float kSleptLikeAStarHoursToGainBuff = 4f;

			private DateAndTime mInteractionStartTime;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				SleepStage sleepStage = new SleepStage(LocalizeString("starSleptStage"), Actor, GetCommodityUpdate(CommodityKind.Energy), true, true, true);
				TimeOfDayStage timeOfDayStage = new TimeOfDayStage(LocalizeString("Sleep"), Actor.WakeupTime, 24f);
				List<Stage> stages = ((!(sleepStage.TotalTime() < timeOfDayStage.TotalTime())) ? new List<Stage>(new Stage[2] { timeOfDayStage, sleepStage }) : new List<Stage>(new Stage[2] { sleepStage, timeOfDayStage }));
				Stages = stages;
				Occupation nextWakeupCareer = Actor.GetNextWakeupCareer();
				if (nextWakeupCareer == null || nextWakeupCareer.HoursUntilWork >= 24f || nextWakeupCareer.HoursUntilWakeupTime >= sleepStage.TotalTime() / 60f)
				{
					ActiveStage = sleepStage;
				}
				else
				{
					ActiveStage = timeOfDayStage;
				}
			}

			protected override bool Run()
			{
				if (!Target.RouteToAndEnterActorTrailer(Actor, this))
				{
					return false;
				}
				StandardEntry(false);
				mInteractionStartTime = SimClock.CurrentTime();
				SleepStage sleepStage = ActiveStage as SleepStage;
				if (sleepStage != null)
				{
					sleepStage.UpdateOversleepTime();
				}
				StartStages();
				Actor.DoPreSleepRoutine(Target);
				float num = 1f;
				if (Actor.HasTrait(TraitNames.MeditativeTranceSleep))
				{
					num = TraitTuning.MeditativeTranceSleepEnergyGainMultiplier;
				}
				float num2 = 1f;
				if (Actor.BuffManager.HasElement(BuffNames.TurboSleep))
				{
					num2 = SleepingElixirPotion.kSleepPotionEnergyGainMultiplier;
				}
				if (Actor.BuffManager.HasElement(BuffNames.HerbLavender))
				{
					num2 *= Lavender.EnergyRateWhileSleepingMultiplier;
				}
				BeginCommodityUpdate(CommodityKind.Energy, kEnergyMultiplier * num * num2);
				BeginCommodityUpdates();
				Actor.SetIsSleeping(true);
				VisualEffect visualEffect = VisualEffect.Create(Actor.OccultManager.GetSleepFXName());
				int effectsOffsetToken = Target.GetEffectsOffsetToken(Actor);
				Vector3 trans = Target.GetEffectsOffsetFromToken(effectsOffsetToken);
				if (visualEffect != null && visualEffect.ParentTo(Target, Slot.FXJoint_0, ref trans))
				{
					visualEffect.Start();
				}
				bool succeeded = DoLoop(ExitReason.Default);
				if (visualEffect != null)
				{
					visualEffect.Stop();
					visualEffect.Dispose();
					visualEffect = null;
				}
				Target.ReturnEffectsOffsetToken(Actor);
				Actor.SetIsSleeping(false);
				EndCommodityUpdates(succeeded);
				float hoursSlept = SimClock.ElapsedTime(TimeUnit.Minutes, mInteractionStartTime);
				GrantBuffChance[] buffsToGrant = new GrantBuffChance[5]
				{
					new GrantBuffChance(BuffNames.BadNightSleep, Origin.None, kBadNightSleepHoursToGainBuff, kBadNightSleepBuffChance, new BuffNames[3]
					{
						BuffNames.SleptLikeAStar,
						BuffNames.WellRested,
						BuffNames.BadNightSleep
					}),
					new GrantBuffChance(TraitNames.Unlucky, BuffNames.FeelingUnlucky, Origin.FromUnluckyTrait, kUnluckyTraitHoursToGainBuff, kFeelingUnluckySleepBuffChance),
					new GrantBuffChance(TraitNames.Lucky, BuffNames.FeelingLucky, Origin.FromLuckyTrait, kLuckyTraitHoursToGainBuff, kFeelingLuckySleepBuffChance),
					new GrantBuffChance(TraitNames.Grumpy, BuffNames.OutOfSorts, Origin.FromGrumpyTrait, kGrumpyTraitHoursToGainBuff, kOutOfSortsSleepBuffChance),
					new GrantBuffChance(BuffNames.SleptLikeAStar, Origin.FromActorTrailer, kSleptLikeAStarHoursToGainBuff, kSleptLikeAStarBuffChance)
				};
				Actor.GrantBuffsAfterSleeping(hoursSlept, buffsToGrant);
				buffsToGrant = null;
				StandardExit(false, false);
				InteractionInstance nextInteraction = Actor.InteractionQueue.GetNextInteraction();
				if (nextInteraction != null && nextInteraction.PosturePreconditions != null && nextInteraction.PosturePreconditions.ContainsPosture(CommodityKind.InActorTrailerPosture))
				{
					return true;
				}
				return Target.RouteOutOfActorTrailer(Actor, this);
			}
		}

		private class Relax : Interaction<Sim, ActorTrailer>, ICountsAsIndoorInteraction
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, Relax>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
				}
			}

			[TunableComment("Min minutes between random TNSes appearing when relaxing in actor trailer.")]
			[Tunable]
			private static float kMinTnsTime = 60f;

			[Tunable]
			[TunableComment("Min minutes between random TNSes appearing when relaxing in actor trailer.")]
			private static float kMaxTnsTime = 240f;

			private float mTimeSinceLastTns;

			private float mTimeBetweenTns;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Target.RouteToAndEnterActorTrailer(Actor, this))
				{
					return false;
				}
				LowerPriority();
				StandardEntry(false);
				BeginCommodityUpdates();
				mTimeBetweenTns = RandomUtil.GetFloat(kMinTnsTime, kMaxTnsTime);
				bool succeeded = DoLoop(ExitReason.Default, TnsDoLoop, null);
				EndCommodityUpdates(succeeded);
				StandardExit(false, false);
				InteractionInstance nextInteraction = Actor.InteractionQueue.GetNextInteraction();
				if (nextInteraction != null && nextInteraction.PosturePreconditions != null && nextInteraction.PosturePreconditions.ContainsPosture(CommodityKind.InActorTrailerPosture))
				{
					return true;
				}
				return Target.RouteOutOfActorTrailer(Actor, this);
			}

			private void TnsDoLoop(StateMachineClient smc, LoopData loopData)
			{
				mTimeSinceLastTns += loopData.mDeltaTime;
				if (mTimeSinceLastTns > mTimeBetweenTns)
				{
					Actor.ShowTNSIfSelectable(LocalizeString("RelaxTNS", Actor), StyledNotification.NotificationStyle.kGameMessagePositive);
					mTimeSinceLastTns = 0f;
					mTimeBetweenTns = RandomUtil.GetFloat(kMinTnsTime, kMaxTnsTime);
				}
			}
		}

		private class ThrowTantrum : Interaction<Sim, ActorTrailer>, ICountsAsIndoorInteraction
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, ThrowTantrum>
			{
				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Target.mEnterLine.WaitForTurn(this, Actor, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, 30f))
				{
					return false;
				}
				if (!Target.RouteToAndEnterActorTrailer(Actor, this, false))
				{
					Target.mEnterLine.RemoveFromQueue(Actor);
					return false;
				}
				StandardEntry(false);
				bool flag = true;
				Target.RemoveSimsExceptFor(Actor);
				InActorTrailerPosture inActorTrailerPosture = Actor.Posture as InActorTrailerPosture;
				if (inActorTrailerPosture != null)
				{
					inActorTrailerPosture.CurrentStateMachine.RequestState("x", "ThrowTantrum");
					Actor.BuffManager.AddElement(BuffNames.HadStarTantrum, Origin.FromStarTantrum);
				}
				else
				{
					flag = false;
				}
				Target.mEnterLine.RemoveFromQueue(Actor);
				StandardExit(false, false);
				if (flag)
				{
					return Target.RouteOutOfActorTrailer(Actor, this);
				}
				return false;
			}
		}

		private sealed class WooHoo : Interaction<Sim, ActorTrailer>, ICountsAsIndoorInteraction
		{
			private sealed class Definition : InteractionDefinition<Sim, ActorTrailer, WooHoo>
			{
				public string MenuText = string.Empty;

				public bool TryForBaby;

				public Definition()
				{
				}

				public Definition(string text, bool tryForBaby)
				{
					MenuText = text;
					TryForBaby = tryForBaby;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ActorTrailer target, List<InteractionObjectPair> results)
				{
					bool flag = GetSimsValidForTryForBaby(actor).Count > 0;
					results.Add(new InteractionObjectPair(new Definition(LocalizeString("WooHooInteractionName"), false), iop.Target));
					if (flag)
					{
						results.Add(new InteractionObjectPair(new Definition(LocalizeString("TryForBabyInteractionName"), true), iop.Target));
					}
				}

				protected override string GetInteractionName(Sim actor, ActorTrailer target, InteractionObjectPair iop)
				{
					return MenuText;
				}

				protected override bool Test(Sim a, ActorTrailer target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (isAutonomous)
					{
						return false;
					}
					return GetPotentialLovers(a).Count > 0;
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					NumSelectableRows = 1;
					Sim sim = parameters.Actor as Sim;
					PopulateSimPicker(ref parameters, out listObjs, out headers, TryForBaby ? GetSimsValidForTryForBaby(sim) : GetPotentialLovers(sim), false);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public Sim WooHooer;

			public Sim WooHooee;

			private bool isWooHooing;

			private ReactionBroadcaster mWooHooReactionBroadcast;

			public override string GetInteractionName()
			{
				if (WooHooer != null && WooHooee != null)
				{
					Sim sim = ((Actor == WooHooer) ? WooHooee : WooHooer);
					Definition definition = InteractionDefinition as Definition;
					string name = (definition.TryForBaby ? "TryForBabyWith" : "WooHooWith");
					return LocalizeString(name, sim);
				}
				return base.GetInteractionName();
			}

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				bool flag = false;
				if (WooHooer == null)
				{
					WooHooer = Actor;
					WooHooee = GetSelectedObject() as Sim;
					flag = true;
				}
				if (flag && !Actor.HasExitReason())
				{
					if (!Target.mEnterLine.WaitForTurn(this, Actor, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, 30f))
					{
						return false;
					}
					List<Sim> list = new List<Sim>();
					list.Add(WooHooer);
					list.Add(WooHooee);
					Target.RemoveSimsExceptFor(list);
					WooHoo wooHoo = Singleton.CreateInstance(Target, WooHooee, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true) as WooHoo;
					wooHoo.LinkedInteractionInstance = this;
					wooHoo.WooHooer = WooHooer;
					wooHoo.WooHooee = WooHooee;
					WooHooee.InteractionQueue.AddNext(wooHoo);
				}
				if (!SafeToSync())
				{
					return false;
				}
				if (!Target.RouteToAndEnterActorTrailer(Actor, this, false))
				{
					return false;
				}
				StandardEntry(false);
				Actor.LoopIdle();
				if (!StartSync(flag))
				{
					StandardExit(false, false);
					return false;
				}
				BeginCommodityUpdates();
				if (flag)
				{
					AcquireStateMachine("ActorTrailerSocials");
					SetActorAndEnter("x", Actor, "FromRestOrSleep");
					SetActorAndEnter("y", WooHooee, "FromRestOrSleep");
					SetActor("Trailer", Target);
					isWooHooing = true;
					mWooHooReactionBroadcast = new ReactionBroadcaster(Target, kWooHooReactionBroadcastParams, PublicWooHooReactionCallback);
					RockGemMetalBase.HandleNearbyWoohoo(Target, RockGemMetalBase.HowMuchWooHoo.MoreWoohoo);
					AnimateJoinSims("WooHoo");
					SocialCallback.RunPostWoohoo(Actor, WooHooee, Target);
					if (definition.TryForBaby && Pregnancy.ShouldImpregnate(WooHooee, Actor, kBabyMadeChance))
					{
						Pregnancy.Start(WooHooee, Actor);
					}
					RockGemMetalBase.HandleNearbyWoohoo(Actor, RockGemMetalBase.HowMuchWooHoo.LessWoohoo);
					isWooHooing = false;
					AnimateNoYield("y", "ToRestOrSleep");
					AnimateSim("ToRestOrSleep");
				}
				FinishLinkedInteraction(flag);
				WaitForSyncComplete();
				EndCommodityUpdates(true);
				StandardExit(false, false);
				if (flag)
				{
					Target.RemoveSims();
					WooHooer.BuffManager.AddElement(BuffNames.PublicWooHoo, Origin.FromWooHooInPublic);
					WooHooee.BuffManager.AddElement(BuffNames.PublicWooHoo, Origin.FromWooHooInPublic);
					if (mWooHooReactionBroadcast != null)
					{
						mWooHooReactionBroadcast.Dispose();
						mWooHooReactionBroadcast = null;
					}
					Sim[] objects = Queries.GetObjects<Sim>(Target.Position, kWooHooReactionBroadcastParams.PulseRadius);
					Sim[] array = objects;
					foreach (Sim sim in array)
					{
						if (sim.RoomId == Target.RoomId)
						{
							sim.PlayReaction(ReactionTypes.Cheer, Target, ReactionSpeed.NowOrLater);
						}
					}
				}
				return true;
			}

			public override void Cleanup()
			{
				if (StandardEntryCalled && isWooHooing)
				{
					RockGemMetalBase.HandleNearbyWoohoo(Target, RockGemMetalBase.HowMuchWooHoo.LessWoohoo);
					isWooHooing = false;
				}
				Target.mEnterLine.RemoveFromQueue(Actor);
				base.Cleanup();
			}

			private void PublicWooHooReactionCallback(Sim s, ReactionBroadcaster rb)
			{
				if (s.RoomId == Target.RoomId)
				{
					s.PlayReaction(ReactionTypes.Surprise, Target, ReactionSpeed.NowOrLater);
				}
			}
		}

		private static readonly string sLocalizationKey = "Sims3.Gameplay.Objects.Miscellaneous".Substring(6).Replace('.', '/') + "/ActorTrailer";

		public static readonly Slot RoutingSlot = Slot.RoutingSlot_0;

		public static readonly Slot PlumbBobFxSlot = Slot.FXJoint_0;

		private bool mPlaced;

		private bool mBeingPlaced;

		protected SimQueue mDoorLine;

		private SimQueue mEnterLine;

		private ulong[] mSleepEffectOffsetIndices = new ulong[4];

		[Tunable]
		[TunableComment("Range: Integer > 0. Description: How many sims can fit in the actor trailer.")]
		private static int kActorTrailerCapacity = 4;

		[TunableComment("Range: 0-100. Chance of Sim getting Pregnant on TryForBaby.")]
		[Tunable]
		private static float kBabyMadeChance = 20f;

		[Tunable]
		[TunableComment("Assuming the two Sims can be romantic, if the LTR is >= than this value this, the Sim will be in the Sim Picker for WooHoo.")]
		private static float kWooHooLTRAcceptRegardlessofMood = 80f;

		[TunableComment("Assuming the two Sims can be romantic, if the LTR is >= than this value this, the Sim will be in the Sim Picker for WooHoo if their mood is >= kWooHooMinMood.")]
		[Tunable]
		private static float kWooHooLTRAcceptIfInGoodMood = 60f;

		[TunableComment("This is the mood requirement for kWooHooLTRAcceptIfInGoodMood.")]
		[Tunable]
		private static int kWooHooMinMood = 40;

		[TunableComment("Reaction Broadcaster for woohooing.")]
		[Tunable]
		private static ReactionBroadcasterParams kWooHooReactionBroadcastParams = new ReactionBroadcasterParams();

		[TunableComment("Offsets for Zzz sleep effects 0.")]
		[Tunable]
		private static float[] kSleepEffectOffset0;

		[Tunable]
		[TunableComment("Offsets for Zzz sleep effects 1.")]
		private static float[] kSleepEffectOffset1;

		[TunableComment("Offsets for Zzz sleep effects 2.")]
		[Tunable]
		private static float[] kSleepEffectOffset2;

		[TunableComment("Offsets for Zzz sleep effects 3.")]
		[Tunable]
		private static float[] kSleepEffectOffset3;

		[CompilerGenerated]
		private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate1;

		public static int Capacity
		{
			get
			{
				return kActorTrailerCapacity;
			}
		}

		public override SimQueue SimLine
		{
			get
			{
				return mDoorLine;
			}
		}

		public bool CanBeStowedInWorld
		{
			get
			{
				return true;
			}
		}

		public bool BeingPlaced
		{
			get
			{
				return mBeingPlaced;
			}
			set
			{
				mBeingPlaced = value;
			}
		}

		public bool Placed
		{
			get
			{
				return false;
			}
			set
			{
				mPlaced = value;
			}
		}

		public bool CanBePutInInventory
		{
			get
			{
				return UseCount == 0;
			}
		}

		public bool CanBePlacedOnOtherResidentialLots
		{
			get
			{
				return true;
			}
		}

		public float CarryRouteToObjectRadius
		{
			get
			{
				if (!Placed)
				{
					return 1f;
				}
				return 2f;
			}
		}

		public uint NumParkingSpotsOccupied
		{
			get
			{
				return 1u;
			}
		}

		public override bool IsActorTrailerVariant
		{
			get
			{
				return true;
			}
		}

		public static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString(sLocalizationKey + ":" + name, parameters);
		}

		public override void OnStartup()
		{
			base.OnStartup();
			AddComponent<ItemComponent>(new object[1] { ItemComponent.SimInventoryItem });
			AddFlags(FlagField.DoesNotStack);
			AddInteraction(Enter.Singleton);
			AddInteraction(Exit.Singleton);
			AddInteraction(InviteIn.Singleton);
			AddInteraction(AskAllToLeave.Singleton);
			AddInteraction(Sleep.Singleton);
			AddInteraction(Relax.Singleton);
			AddInteraction(ThrowTantrum.Singleton);
			AddInteraction(WooHoo.Singleton);
			AddInteraction(PutInInventory.Singleton);
			AddInventoryInteraction(IPlaceableObject_Place.Singleton);
			PlaceableObjectUtil.OnStartup(this);
			if (mDoorLine == null)
			{
				mDoorLine = new SimQueue(SimQueue.WaitLocation.HangAroundNearObject, kActorTrailerCapacity * 2);
			}
			if (mEnterLine == null)
			{
				mEnterLine = new SimQueue(SimQueue.WaitLocation.HangAroundNearObject, kActorTrailerCapacity);
			}
			RemoveComponent<PetSurfaceComponent>();
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
		}

		public override bool HandToolAllowUserPickup()
		{
			if (PlaceableObjectUtil.HandToolAllowUserPickup(this))
			{
				return UseCount == 0;
			}
			return false;
		}

		public override bool PackForMovingOverride()
		{
			return true;
		}

		public bool IsInteractionConsideredIndoors(InteractionInstance instance)
		{
			if (instance is ICountsAsIndoorInteraction || instance is ChangeClothes)
			{
				return true;
			}
			return false;
		}

		public void PostPlacedBehavior(Sim actor)
		{
		}

		public void EnterParkingSpace()
		{
		}

		public void ExitParkingSpace()
		{
		}

		public override void UpdateFootprint(bool drawerOpen, Sim actor)
		{
		}

		public override bool IsSlotUseable(Slot slot)
		{
			return true;
		}

		public override bool RouteAndOpenDrawer(InteractionInstance interaction, Sim Actor)
		{
			if (RouteToAndEnterActorTrailer(Actor, interaction))
			{
				InActorTrailerPosture inActorTrailerPosture = Actor.Posture as InActorTrailerPosture;
				interaction.mCurrentStateMachine = inActorTrailerPosture.CurrentStateMachine;
				return true;
			}
			return false;
		}

		public override bool CloseDrawerAndExit(InteractionInstance interaction, Sim Actor)
		{
			if (RouteOutOfActorTrailer(Actor, interaction))
			{
				interaction.mCurrentStateMachine = null;
				return true;
			}
			return false;
		}

		protected override bool InteractionCommonTest(Sim a, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (a.SimDescription.ChildOrBelow)
			{
				return false;
			}
			if (!SimIsInside(a) && !HasSpaceFor(a))
			{
				greyedOutTooltipCallback = () => LocalizeString("AtMaxCapacity");
				return false;
			}
			return true;
		}

		private static List<Sim> GetValidSims(ActorTrailer trailer, Sim actor, Lot lot)
		{
			return lot.GetSims((Sim sim) => sim != actor && IsValidSim(sim) && !trailer.IsActorUsingMe(sim));
		}

		private static bool IsValidSim(Sim sim)
		{
			return sim.SimDescription.YoungAdultOrAbove;
		}

		public static List<Sim> GetPotentialLovers(Sim sim)
		{
			List<Sim> list = new List<Sim>();
			foreach (Sim sim2 in sim.LotCurrent.GetSims())
			{
				if (sim.CanGetRomantic(sim2, true) && DoSimsMeetWooHooRequirements(sim, sim2))
				{
					list.Add(sim2);
				}
			}
			return list;
		}

		public static List<Sim> GetSimsValidForTryForBaby(Sim sim)
		{
			GreyedOutTooltipCallback greyedOutTooltipCallback = null;
			List<Sim> list = new List<Sim>();
			foreach (Sim sim2 in sim.LotCurrent.GetSims())
			{
				if (sim.CanGetRomantic(sim2, true) && Pregnancy.CanTryForBaby(sim, sim2, ref greyedOutTooltipCallback) && DoSimsMeetWooHooRequirements(sim, sim2))
				{
					list.Add(sim2);
				}
			}
			return list;
		}

		private static bool DoSimsMeetWooHooRequirements(Sim actor, Sim target)
		{
			Relationship relationship = Relationship.Get(actor, target, false);
			if (relationship != null && (relationship.LTR.Liking >= kWooHooLTRAcceptRegardlessofMood || (relationship.LTR.Liking >= kWooHooLTRAcceptIfInGoodMood && target.MoodManager.MoodValue >= kWooHooMinMood && actor.MoodManager.MoodValue >= kWooHooMinMood)))
			{
				return true;
			}
			return false;
		}

		public bool RouteToAndEnterActorTrailer(Sim actor, InteractionInstance ii)
		{
			return RouteToAndEnterActorTrailer(actor, ii, true);
		}

		public bool RouteToAndEnterActorTrailer(Sim actor, InteractionInstance ii, bool checkDoorLock)
		{
			if (IsActorUsingMe(actor))
			{
				return true;
			}
			InActorTrailerPosture inActorTrailerPosture = actor.Posture as InActorTrailerPosture;
			if (inActorTrailerPosture != null)
			{
				inActorTrailerPosture.Trailer.RouteOutOfActorTrailer(actor, ii);
			}
			if (checkDoorLock && !mEnterLine.WaitForTurn(ii, this, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, 30f))
			{
				return false;
			}
			bool result = false;
			if (SimLine.WaitForTurn(ii, this, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, 30f))
			{
				if (actor.RouteToSlot(this, RoutingSlot) && HasSpaceFor(actor))
				{
					StateMachineClient stateMachineClient = StateMachineClient.Acquire(actor, "ActorTrailer", AnimationPriority.kAPDefault);
					stateMachineClient.SetActor("x", actor);
					stateMachineClient.SetActor("actorTrailer", this);
					actor.Posture = new InActorTrailerPosture(actor, this, stateMachineClient);
					actor.SimRoutingComponent.DisableDynamicFootprint();
					AddToUseList(actor);
					stateMachineClient.EnterState("x", "Enter");
					stateMachineClient.RequestState("x", "RelaxOrSleep");
					actor.FadeOut(true, false, 0f);
					result = true;
				}
				SimLine.RemoveFromQueue(actor);
			}
			if (checkDoorLock)
			{
				mEnterLine.RemoveFromQueue(actor);
			}
			return result;
		}

		public bool RouteOutOfActorTrailer(Sim actor, InteractionInstance ii)
		{
			if (!IsActorUsingMe(actor))
			{
				return true;
			}
			InActorTrailerPosture inActorTrailerPosture = actor.Posture as InActorTrailerPosture;
			if (inActorTrailerPosture == null)
			{
				return true;
			}
			bool flag = SimLine.WaitForTurn(ii, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, 30f);
			Vector3 slotPosition = GetSlotPosition(RoutingSlot);
			Vector3 forwardOfSlot = GetForwardOfSlot(RoutingSlot);
			GameObject gameObject = GlobalFunctions.CreateObject("DynamicFootprintPlacement", slotPosition, 0, forwardOfSlot) as GameObject;
			if (gameObject != null)
			{
				uint[] footprintNameHashes = gameObject.GetFootprintNameHashes();
				foreach (uint footprintNameHash in footprintNameHashes)
				{
					gameObject.PushSimsFromFootprint(footprintNameHash, actor, null, true);
				}
				gameObject.Destroy();
			}
			actor.SimRoutingComponent.EnableDynamicFootprint();
			actor.FadeIn(true, 0f);
			inActorTrailerPosture.CurrentStateMachine.RequestState("x", "Exit");
			actor.PopPosture();
			if (IsActorUsingMe(actor))
			{
				RemoveFromUseList(actor);
			}
			if (flag)
			{
				SimLine.RemoveFromQueue(actor);
			}
			return true;
		}

		public int RemoveSims()
		{
			return RemoveSimsExceptFor(new List<Sim>());
		}

		public int RemoveSimsExceptFor(Sim sim)
		{
			List<Sim> list = new List<Sim>();
			list.Add(sim);
			return RemoveSimsExceptFor(list);
		}

		public int RemoveSimsExceptFor(List<Sim> exceptionsList)
		{
			int result = 0;
			foreach (Sim item in ActorsUsingMe)
			{
				if (exceptionsList == null || !exceptionsList.Contains(item))
				{
					item.InteractionQueue.AddNext(Exit.Singleton.CreateInstance(this, item, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, false));
				}
			}
			return result;
		}

		private int NumOccupants()
		{
			return UseCount;
		}

		private bool SimIsInside(Sim sim)
		{
			return IsActorUsingMe(sim);
		}

		private bool HasSpaceFor(Sim sim)
		{
			return UseCount < Capacity;
		}

		private int GetEffectsOffsetToken(Sim sim)
		{
			int num = 0;
			while (num < mSleepEffectOffsetIndices.Length)
			{
				ulong num2 = mSleepEffectOffsetIndices[num];
				if (num2 != 0)
				{
					SimDescription simDescription = SimDescription.Find(num2);
					if (simDescription != null && simDescription.CreatedSim != null)
					{
						num++;
						continue;
					}
				}
				mSleepEffectOffsetIndices[num] = sim.SimDescription.SimDescriptionId;
				return num;
			}
			return 0;
		}

		private void ReturnEffectsOffsetToken(Sim sim)
		{
			ulong simDescriptionId = sim.SimDescription.SimDescriptionId;
			for (int i = 0; i < mSleepEffectOffsetIndices.Length; i++)
			{
				if (mSleepEffectOffsetIndices[i] == simDescriptionId)
				{
					mSleepEffectOffsetIndices[i] = 0uL;
					break;
				}
			}
		}

		private Vector3 GetEffectsOffsetFromToken(int token)
		{
			switch (token)
			{
			case 0:
				return new Vector3(kSleepEffectOffset0[0], kSleepEffectOffset0[1], kSleepEffectOffset0[2]);
			case 1:
				return new Vector3(kSleepEffectOffset1[0], kSleepEffectOffset1[1], kSleepEffectOffset1[2]);
			case 2:
				return new Vector3(kSleepEffectOffset2[0], kSleepEffectOffset2[1], kSleepEffectOffset2[2]);
			case 3:
				return new Vector3(kSleepEffectOffset3[0], kSleepEffectOffset3[1], kSleepEffectOffset3[2]);
			default:
				return new Vector3(kSleepEffectOffset0[0], kSleepEffectOffset0[1], kSleepEffectOffset0[2]);
			}
		}

		static ActorTrailer()
		{
			float[] array = new float[3];
			kSleepEffectOffset0 = array;
			kSleepEffectOffset1 = new float[3] { -0.7f, 0f, 4f };
			kSleepEffectOffset2 = new float[3] { -0.5f, 0f, 3.3f };
			kSleepEffectOffset3 = new float[3] { 0.25f, 0f, 2f };
		}
	}
}
