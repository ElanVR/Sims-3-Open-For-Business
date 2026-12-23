using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public class Pregnancy : IExportableContent
{
	public struct BabyCustomizeData
	{
		public bool IsBabyCustomized;

		public CASAgeGenderFlags Gender;

		public Color[] HairColor;

		public CASPartPreset EyeColorPreset;

		public List<ITraitEntryInfo> CurrentTraits;
	}

	private sealed class ShowPregnancy : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, ShowPregnancy>
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return "NeverSeen";
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return !a.SimDescription.Pregnancy.mHasShownPregnancy;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			SimDescription simDescription = Actor.SimDescription;
			simDescription.Pregnancy.mHasShownPregnancy = true;
			if (Actor.IsSelectable)
			{
				PlumbBob.SelectActor(Actor);
				Camera.FocusOnSim(Actor, kShowPregnancyCameraLerp.Zoom, kShowPregnancyCameraLerp.Pitch, kShowPregnancyCameraLerp.Time, waitForLerpToComplete: true, disallowZoom: false);
				Audio.StartSound("sting_lifetime_opp_success");
			}
			simDescription.ShowPregnancy();
			Actor.BuffManager.AddElement(BuffNames.Pregnant, Origin.FromPregnancy);
			if (Actor.BuffManager.HasElement(BuffNames.Nauseous))
			{
				Actor.BuffManager.GetElement(BuffNames.Nauseous).mBuffOrigin = Origin.FromPregnancy;
			}
			ActiveTopic.AddToSim(Actor, "Announce Pregnancy");
			Sim dad = simDescription.Pregnancy.Dad;
			if (dad != null && !dad.HasBeenDestroyed)
			{
				ActiveTopic.AddToSim(dad, "Pregnant", Actor.SimDescription);
			}
			simDescription.Pregnancy.TryToGiveLeave();
			Tutorialette.TriggerLesson(Lessons.Pregnancy, Actor);
			Actor.PlaySoloAnimation("a_pregnancy_idle_rubBelly_x", yield: true);
			Actor.Occupation?.RemoveAllJobs();
			return true;
		}
	}

	private sealed class HaveContraction : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, HaveContraction>, IUsableDuringBirthSequence, IUsableDuringFire
		{
			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				return "This should not be seen";
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			base.ConfigureInteraction();
			Hidden = true;
		}

		protected override bool Run()
		{
			if (Actor.SimDescription.Pregnancy == null)
			{
				return false;
			}
			mCurrentStateMachine = StateMachineClient.Acquire(Actor, "Pregnancy");
			mCurrentStateMachine.SetActor("x", Actor);
			mCurrentStateMachine.EnterState("x", "Enter");
			AnimateSim("Contraction");
			AnimateSim("Exit");
			return true;
		}
	}

	private sealed class ReactToContraction : Interaction<Sim, Sim>
	{
		private sealed class Definition : InteractionDefinition<Sim, Sim, ReactToContraction>
		{
			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.SimDescription.IsPregnant;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			SetPriority(new InteractionPriority(InteractionPriorityLevel.Zero));
			if (Actor.RouteToDynamicObjectRadius(Target, 1.5f, 3.5f, null, null))
			{
				SimDescription simDescription = Target.SimDescription;
				if (!simDescription.IsPregnant)
				{
					return false;
				}
				BeginCommodityUpdates();
				EnterStateMachine("ReactToFire", "Enter", "x");
				SetParameter("ReactToContraction", "yes");
				AnimateSim("Panic");
				bool flag = DoTimedLoop(kSimMinutesReactToContraction);
				AnimateSim("Exit");
				EndCommodityUpdates(succeeded: true);
				if (flag && simDescription.IsPregnant && simDescription.Pregnancy.IsDad(Actor))
				{
					InteractionInstance entry = TakeToHospital.Singleton.CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer);
					Actor.InteractionQueue.AddNext(entry);
				}
			}
			return true;
		}
	}

	public class TakeToHospital : ImmediateInteraction<Sim, Sim>
	{
		private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, TakeToHospital>, IUsableDuringBirthSequence, IUsableDuringFire
		{
			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (RabbitHole.GetRabbitHolesOfType(RabbitHoleType.Hospital).Count > 0 && target.BuffManager.HasElement(BuffNames.BabyIsComing))
				{
					return !target.InteractionQueue.HasInteractionOfType(HaveBabyHospital.Singleton);
				}
				return false;
			}

			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				if (actor == target)
				{
					return Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:GoToHospital");
				}
				return base.GetInteractionName(actor, target, iop);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			RabbitHole closestRabbitHoleOfType = RabbitHole.GetClosestRabbitHoleOfType(RabbitHoleType.Hospital, Target.Position);
			HaveBabyHospital haveBabyHospital = HaveBabyHospital.Singleton.CreateInstance(closestRabbitHoleOfType, Target, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false) as HaveBabyHospital;
			if (Actor != Target)
			{
				haveBabyHospital.AddFollower(Actor);
			}
			Target.InteractionQueue.Add(haveBabyHospital);
			return true;
		}
	}

	public class GoToHospital : RabbitHole.RabbitHoleInteraction<Sim, RabbitHole>
	{
		private sealed class Definition : InteractionDefinition<Sim, RabbitHole, GoToHospital>
		{
			protected override bool Test(Sim a, RabbitHole target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public HaveBabyHospital HaveBabyInst;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override bool Test()
		{
			if (HaveBabyInst.BabyShouldBeBorn)
			{
				return false;
			}
			return base.Test();
		}

		protected override bool Run()
		{
			RequestWalkStyle(Sim.WalkStyle.Run);
			return base.Run();
		}

		protected override bool InRabbitHole()
		{
			if (HaveBabyInst != null)
			{
				HaveBabyInst.AddFollower(Actor);
				while (!Actor.WaitForExitReason(Sim.kWaitForExitReasonDefaultTime, ExitReason.Canceled) && !HaveBabyInst.BabyBorn)
				{
				}
				return true;
			}
			return false;
		}
	}

	public class HaveBabyHospital : RabbitHole.RabbitHoleInteraction<Sim, RabbitHole>
	{
		private sealed class Definition : InteractionDefinition<Sim, RabbitHole, HaveBabyHospital>, IUsableDuringBirthSequence
		{
			protected override bool Test(Sim a, RabbitHole target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.Guid == RabbitHoleType.Hospital)
				{
					return a.BuffManager.HasElement(BuffNames.BabyIsComing);
				}
				return false;
			}
		}

		public bool BabyShouldBeBorn;

		public bool BabyBorn;

		private Sim mDad;

		private List<Sim> mNewborns;

		[Tunable]
		private static float kLikingGateToGoToHospital = 0f;

		[Tunable]
		private static float kBonusMoodPointsForHospitalBirth = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override bool Test()
		{
			if (Actor.InteractionQueue.HasInteractionOfType(HaveBabyHome.Singleton))
			{
				return false;
			}
			if (Actor.InteractionQueue.HasInteractionOfType(Singleton) && !Actor.InteractionQueue.HasInteraction(this))
			{
				return false;
			}
			return base.Test();
		}

		public override void Init(ref InteractionInstanceParameters parameters)
		{
			base.Init(ref parameters);
			CancellableByPlayer = Actor.SimDescription.Pregnancy.mHourOfPregnancy < kHoursOfPregnancy;
		}

		protected override bool BeforeEnteringRabbitHole()
		{
			CancellableByPlayer = false;
			mDad = Actor.SimDescription.Pregnancy.mDad;
			bool flag = true;
			if (mDad != null && !mDad.HasBeenDestroyed && !BabyShouldBeBorn)
			{
				Relationship relationship = Relationship.Get(Actor, mDad, createIfNone: false);
				if (relationship == null || relationship.LTR.Liking < kLikingGateToGoToHospital)
				{
					flag = false;
				}
				if (flag)
				{
					SendToHospital(mDad);
				}
			}
			if (HasFollowers())
			{
				foreach (Sim simFollower in SimFollowers)
				{
					if (simFollower != mDad || !flag)
					{
						SendToHospital(simFollower);
					}
				}
			}
			return base.BeforeEnteringRabbitHole();
		}

		private void SendToHospital(Sim s)
		{
			GoToHospital goToHospital = GoToHospital.Singleton.CreateInstance(Target, s, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: true) as GoToHospital;
			goToHospital.HaveBabyInst = this;
			s.InteractionQueue.Add(goToHospital);
		}

		protected override bool InRabbitHole()
		{
			while (!Actor.WaitForExitReason(Sim.kWaitForExitReasonDefaultTime, ExitReason.CanceledByScript) && (!BabyShouldBeBorn || (mDad != null && mDad.CurrentInteraction is GoToHospital && (SimFollowers == null || !SimFollowers.Contains(mDad)))))
			{
			}
			if (!BabyShouldBeBorn && Actor.HasExitReason(ExitReason.CanceledByScript))
			{
				return false;
			}
			Pregnancy pregnancy = Actor.SimDescription.Pregnancy;
			bool isSelectable = Actor.IsSelectable;
			if (isSelectable)
			{
				Gameflow.Singleton.DisableSave(this, "Gameplay/ActorSystems/Pregnancy:DisableSave");
				mNewborns = pregnancy.CreateNewborns(kBonusMoodPointsForHospitalBirth, isSelectable, homeBirth: false);
			}
			else
			{
				try
				{
					Simulator.YieldingDisabled = true;
					mNewborns = pregnancy.CreateNewborns(kBonusMoodPointsForHospitalBirth, isSelectable, homeBirth: false);
				}
				finally
				{
					Simulator.YieldingDisabled = false;
				}
			}
			Actor.SimDescription.SetPregnancy(0f);
			List<Sim> simFollowers = SimFollowers;
			Actor.SimDescription.Pregnancy.PregnancyComplete(mNewborns, simFollowers);
			Simulator.Sleep(0u);
			List<Sim> list = new List<Sim>();
			list.Add(Actor);
			if (simFollowers != null)
			{
				foreach (Sim item in simFollowers)
				{
					if (item.SimDescription.TeenOrAbove && item.GetObjectInRightHand() == null)
					{
						list.Add(item);
					}
				}
			}
			if (mNewborns.Count <= list.Count)
			{
				for (int i = 0; i < mNewborns.Count; i++)
				{
					Sim sim = list[i];
					Posture posture = sim.Posture;
					sim.Posture = null;
					Sim sim2 = mNewborns[i];
					InteractionInstance interactionInstance = PregnancyPlaceholderInteraction.Singleton.CreateInstance(sim, sim2, new InteractionPriority(InteractionPriorityLevel.Zero), isAutonomous: false, cancellableByPlayer: false);
					sim2.InteractionQueue.Add(interactionInstance);
					while (sim2.CurrentInteraction != interactionInstance && sim2.InteractionQueue.HasInteraction(interactionInstance))
					{
						Simulator.Sleep(0u);
					}
					ChildUtils.CarryChild(sim, sim2, startIdles: false);
					sim.Posture = posture;
					AddFollower(mNewborns[i]);
				}
			}
			else
			{
				BabyBasket babyBasket = GlobalFunctions.CreateObject("BabyBasket", Vector3.OutOfWorld, 0, Vector3.UnitZ) as BabyBasket;
				babyBasket.AddBabiesToBasket(mNewborns);
				CarrySystem.EnterWhileHolding(Actor, babyBasket);
				CarrySystem.VerifyAnimationParent(babyBasket, Actor);
			}
			if (Actor.IsSelectable)
			{
				OccultImaginaryFriend.DeliverDollToHousehold(mNewborns);
			}
			return true;
		}

		protected override bool AfterExitingRabbitHole()
		{
			BabyBasket babyBasket = Actor.GetObjectInRightHand() as BabyBasket;
			GoHome goHome = GoHome.Singleton.CreateInstance(Actor.LotHome, Actor, GetPriority(), isAutonomous: false, cancellableByPlayer: false) as GoHome;
			if (SimFollowers != null)
			{
				goHome.SimFollowers = new List<Sim>();
				foreach (Sim simFollower in SimFollowers)
				{
					if (simFollower.LotHome != Actor.LotHome)
					{
						Relationship relationship = Relationship.Get(Actor, simFollower, createIfNone: false);
						if (relationship == null || relationship.LTR.Liking < kLikingToGoHomeWithMother)
						{
							continue;
						}
						simFollower.GreetSimOnLot(Actor.LotHome);
					}
					goHome.SimFollowers.Add(simFollower);
				}
			}
			Actor.InteractionQueue.PushAsContinuation(goHome, mustRun: true);
			GoInsideLot instance = GoInsideLot.Singleton.CreateInstance(Actor.LotHome, Actor, GetPriority(), isAutonomous: false, cancellableByPlayer: false) as GoInsideLot;
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			if (babyBasket != null)
			{
				PutDownBabyBasket instance2 = PutDownBabyBasket.Singleton.CreateInstance(babyBasket, Actor, GetPriority(), isAutonomous: false, cancellableByPlayer: false) as PutDownBabyBasket;
				Actor.InteractionQueue.PushAsContinuation(instance2, mustRun: true);
				SetupPickUpBabiesInBasket(Actor, babyBasket, GetPriority(), autonomous: false, cancellableByPlayer: false);
			}
			return base.AfterExitingRabbitHole();
		}

		public override void Cleanup()
		{
			if (BabyShouldBeBorn && mNewborns == null)
			{
				Actor.AddAlarm(1f, TimeUnit.Minutes, Actor.SimDescription.Pregnancy.HaveTheBaby, "Re-have the baby.", AlarmType.AlwaysPersisted);
			}
			BabyBorn = true;
			Gameflow.Singleton.EnableSave(this);
			base.Cleanup();
		}
	}

	public class PregnancyPlaceholderInteraction : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, PregnancyPlaceholderInteraction>, IOverridesAgeTests
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return "BabyHold (Hidden)";
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			public SpecialCaseAgeTests GetSpecialCaseAgeTests()
			{
				return SpecialCaseAgeTests.None;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void Init(ref InteractionInstanceParameters parameters)
		{
			base.Init(ref parameters);
			Hidden = true;
		}

		protected override bool Run()
		{
			Actor.WaitForExitReason(SocialInteraction.kSocialSyncGiveupTime, ExitReason.Default);
			return true;
		}
	}

	public sealed class HaveLitter : Interaction<Sim, Lot>
	{
		private sealed class Definition : InteractionDefinition<Sim, Lot, HaveLitter>, IUsableDuringBirthSequence, IUsableDuringFire
		{
			protected override bool Test(Sim a, Lot target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.Household == a.Household)
				{
					return !a.IsHuman;
				}
				return false;
			}
		}

		private const string kCatPregnancyJigName = "catPregnantJig";

		private const string kLittleDogPregnancyJigName = "smallDogPregnantJig";

		private const string kLargeDogPregnancyJigName = "dogPregnantJig";

		private const string kHorsePregnancyJigName = "horsePregnantJig";

		private List<Sim> mOffspring;

		private bool bHasSpawnedOffspring;

		private SocialJigOnePerson mPetPregnancyJig;

		private static Slot[] kPregnancyJigContainmentSlots = new Slot[4]
		{
			Slot.ContainmentSlot_0,
			Slot.ContainmentSlot_1,
			Slot.ContainmentSlot_2,
			Slot.ContainmentSlot_3
		};

		[TunableComment("The range the pregnant pet will route to the highest rel sim in the household.")]
		[Tunable]
		private static float[] kRouteToHighRelSimRange = new float[2] { 1f, 5f };

		[Tunable]
		[TunableComment("A liking will be randomly selected between these two values to update the liking between newborn pet and parent.")]
		private static float[] kInitialChildParentRelLikingRange = new float[2] { 25f, 50f };

		[TunableComment("How long the mother will play the distressed animation in total before stopping being distressed. For dogs and cats, this is how long they will stay lying down.")]
		[Tunable]
		public static float kDistressTotalLength = 10f;

		[Tunable]
		[TunableComment("How long we have mother distress before we spawn the newborns. Less than kGiveBirthDistressLoopLength.")]
		public static float kDistressLengthBeforeSpawnNewborns = 4f;

		public static readonly InteractionDefinition Singleton = new Definition();

		private static readonly ulong kIconNameHash = ResourceUtils.HashString64("iq_petbaby");

		private void GiveBirthLoopFunc(StateMachineClient smc, LoopData loopData)
		{
			if (!bHasSpawnedOffspring && loopData.mLifeTime > kDistressLengthBeforeSpawnNewborns)
			{
				bHasSpawnedOffspring = true;
				SpawnOffspring();
			}
			if (loopData.mLifeTime > kDistressTotalLength)
			{
				Actor.AddExitReason(ExitReason.Finished);
			}
		}

		protected override bool Run()
		{
			if (Actor.LotCurrent != Target)
			{
				Vector3 vector = World.LotGetPtInside(Target.LotId);
				if (vector == Vector3.Invalid)
				{
					return false;
				}
				if (!Actor.RouteToPointRadius(vector, 3f) && (!GlobalFunctions.PlaceAtGoodLocation(Actor, new World.FindGoodLocationParams(vector), deleteOnFailure: false) || !Actor.IsPointInLotSafelyRoutable(Target, Actor.Position)))
				{
					Actor.AttemptToPutInSafeLocation(sendHome: true);
				}
			}
			Sim sim = null;
			float num = float.NegativeInfinity;
			foreach (Sim sim2 in Actor.Household.Sims)
			{
				if (sim2.IsHuman && sim2.IsAtHome && !sim2.IsSleeping)
				{
					Relationship relationship = Relationship.Get(Actor, sim2, createIfNone: false);
					if (relationship != null && relationship.LTR.Liking > num)
					{
						sim = sim2;
						num = relationship.LTR.Liking;
					}
				}
			}
			if (sim != null)
			{
				Actor.RouteToDynamicObjectRadius(sim, kRouteToHighRelSimRange[0], kRouteToHighRelSimRange[1], null, Route.RouteOption.DoLineOfSightCheckUserOverride);
			}
			string text = null;
			switch (Actor.SimDescription.Species)
			{
			case CASAgeGenderFlags.Cat:
				text = "catPregnantJig";
				break;
			case CASAgeGenderFlags.LittleDog:
				text = "smallDogPregnantJig";
				break;
			case CASAgeGenderFlags.Dog:
				text = "dogPregnantJig";
				break;
			case CASAgeGenderFlags.Horse:
				text = "horsePregnantJig";
				break;
			}
			if (text != null)
			{
				mPetPregnancyJig = GlobalFunctions.CreateObjectOutOfWorld(text, ProductVersion.EP5) as SocialJigOnePerson;
				if (mPetPregnancyJig != null)
				{
					mPetPregnancyJig.RegisterParticipants(Actor, null);
					Vector3 position = Actor.Position;
					Vector3 forward = Actor.ForwardVector;
					if (GlobalFunctions.FindGoodLocationNearby(mPetPregnancyJig, ref position, ref forward))
					{
						mPetPregnancyJig.SetPosition(position);
						mPetPregnancyJig.SetForward(forward);
						mPetPregnancyJig.AddToWorld();
						Route r = mPetPregnancyJig.RouteToJigA(Actor);
						if (!Actor.DoRoute(r))
						{
							mPetPregnancyJig.Destroy();
							mPetPregnancyJig = null;
						}
					}
					else
					{
						mPetPregnancyJig.Destroy();
						mPetPregnancyJig = null;
					}
				}
			}
			StandardEntry();
			BeginCommodityUpdates();
			EnterStateMachine("GiveBirth", "Enter", "x");
			AnimateSim("LieDown");
			if (Actor.IsSelectable)
			{
				Gameflow.Singleton.DisableSave(this, "Gameplay/ActorSystems/PetPregnancy:DisableSave");
				mOffspring = Actor.SimDescription.Pregnancy.CreateNewborns(0f, interactive: true, homeBirth: true);
				int num2 = 0;
				foreach (Sim item in mOffspring)
				{
					item.SimDescription.IsNeverSelectable = true;
					if (mPetPregnancyJig != null)
					{
						Slot slotName = kPregnancyJigContainmentSlots[num2++];
						item.SetPosition(mPetPregnancyJig.GetPositionOfSlot(slotName));
						item.SetForward(mPetPregnancyJig.GetForwardOfSlot(slotName));
						InteractionInstance interactionInstance = BabyPetLieDown.Singleton.CreateInstance(item, item, new InteractionPriority(InteractionPriorityLevel.Autonomous), isAutonomous: true, cancellableByPlayer: true);
						interactionInstance.Hidden = true;
						item.InteractionQueue.AddNext(interactionInstance);
					}
					else
					{
						World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(Actor.Position);
						fglParams.RequiredRoomID = Actor.RoomId;
						if ((!GlobalFunctions.PlaceAtGoodLocation(item, fglParams, deleteOnFailure: false) || !item.IsPointInLotSafelyRoutable(item.LotCurrent, item.Position)) && !item.AttemptToPutInSafeLocation(sendHome: true))
						{
							item.SetPosition(Actor.Position);
						}
					}
				}
				Gameflow.Singleton.EnableSave(this);
			}
			bool result = DoLoop(ExitReason.Finished, GiveBirthLoopFunc, mCurrentStateMachine);
			AnimateSim("Exit");
			StandardExit();
			return result;
		}

		private void SpawnOffspring()
		{
			Pregnancy pregnancy = Actor.SimDescription.Pregnancy;
			Sim dad = pregnancy.Dad;
			bool isSelectable = Actor.IsSelectable;
			if (isSelectable)
			{
				PlumbBob.SelectActor(Actor);
				Camera.LerpParams kShowPetPregnancyCameraLerp = PetPregnancy.kShowPetPregnancyCameraLerp;
				Camera.FocusOnSim(Actor, kShowPetPregnancyCameraLerp.Zoom, kShowPetPregnancyCameraLerp.Pitch, kShowPetPregnancyCameraLerp.Time, waitForLerpToComplete: true, disallowZoom: false);
				BuffNames buffToAdd = BuffNames.NewKittensHuman;
				Origin buffToAddOrigin = Origin.FromNewLitter;
				if (Actor.IsHorse)
				{
					buffToAdd = BuffNames.NewFoalHuman;
					buffToAddOrigin = Origin.FromNewFoal;
				}
				else if (Actor.IsADogSpecies)
				{
					buffToAdd = BuffNames.NewPuppiesHuman;
				}
				PetPregnancy.ReactToPetBirthHelper reactToPetBirthHelper = new PetPregnancy.ReactToPetBirthHelper(buffToAdd, buffToAddOrigin, Actor.Household.HouseholdId);
				new Sim.Celebrate.Event(Actor, null, PetPregnancy.kHadLitterCelebrationWitnessTuning, PetPregnancy.kHadLitterCelebrationBroadcasterParams, null, reactToPetBirthHelper.OnLitterCelebrationStarted);
				Audio.StartObjectSound(Actor.ObjectId, "sting_pet_baby_born", loop: false);
			}
			else
			{
				try
				{
					Simulator.YieldingDisabled = true;
					mOffspring = pregnancy.CreateNewborns(0f, isSelectable, homeBirth: true);
				}
				finally
				{
					Simulator.YieldingDisabled = false;
				}
			}
			Actor.SimDescription.SetPetPregnant(isVisuallyPregnant: false);
			string effectName = "ep5birthfoalconfetti";
			int count = mOffspring.Count;
			if (Actor.IsCat)
			{
				if (count == 1)
				{
					Actor.ShowTNSIfSelectable(TNSNames.PetPregnancyCatSingleKittenTNS, null, Actor, Actor);
				}
				else
				{
					Actor.ShowTNSIfSelectable(TNSNames.PetPregnancyCatHadLitterTNS, null, Actor, Actor, count);
				}
				effectName = "ep5birthkittenconfetti";
			}
			else if (Actor.IsADogSpecies)
			{
				if (count == 1)
				{
					Actor.ShowTNSIfSelectable(TNSNames.PetPregnancyDogSinglePuppyTNS, null, Actor, Actor);
				}
				else
				{
					Actor.ShowTNSIfSelectable(TNSNames.PetPregnancyDogHadLitterTNS, null, Actor, Actor, count);
				}
				effectName = "ep5birthpuppyconfetti";
			}
			foreach (Sim item in mOffspring)
			{
				Relationship relationship = Relationship.Get(Actor, item, createIfNone: true);
				relationship.LTR.UpdateLiking(RandomUtil.GetFloat(kInitialChildParentRelLikingRange[0], kInitialChildParentRelLikingRange[1]));
				if (dad != null)
				{
					Relationship.Get(dad, item, createIfNone: true)?.LTR.UpdateLiking(RandomUtil.GetFloat(kInitialChildParentRelLikingRange[0], kInitialChildParentRelLikingRange[1]));
				}
				if (isSelectable)
				{
					item.SimDescription.IsNeverSelectable = false;
				}
				MakeBabyVisible(item);
				VisualEffect visualEffect = VisualEffect.Create(effectName);
				visualEffect.SetPosAndOrient(Slots.GetPositionOfSlot(item.ObjectId, (uint)Sim.FXJoints.Spine0), -item.ForwardVector, Slots.GetUpOfSlot(item.ObjectId, Sim.FXJoints.Spine0));
				visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			}
		}

		public override ThumbnailKey GetIconKey()
		{
			return new ThumbnailKey(new ResourceKey(kIconNameHash, 796721156u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5)), ThumbnailSize.Medium);
		}

		public override void Cleanup()
		{
			if (mPetPregnancyJig != null)
			{
				mPetPregnancyJig.Destroy();
				mPetPregnancyJig = null;
			}
			if (mOffspring != null)
			{
				foreach (Sim item in mOffspring)
				{
					if (!item.HasBeenDestroyed)
					{
						item.SimDescription.IsNeverSelectable = false;
						MakeBabyVisible(item);
					}
				}
				if (!Actor.HasBeenDestroyed)
				{
					Actor.SimDescription.Pregnancy.PregnancyComplete(mOffspring, null);
				}
			}
			else
			{
				Actor.AddAlarm(1f, TimeUnit.Minutes, Actor.SimDescription.Pregnancy.HaveTheBaby, "Re-have a litter of animal babies.", AlarmType.AlwaysPersisted);
			}
			Gameflow.Singleton.EnableSave(this);
			base.Cleanup();
		}
	}

	private sealed class BabyPetLieDown : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : SoloSimInteractionDefinition<BabyPetLieDown>
		{
			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString(actor.IsFemale, "Gameplay/Abstracts/GameObject/LayDownHere:InteractionName");
			}
		}

		public static readonly ISoloInteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			EnterStateMachine("NewbornLieDown", "Enter", "x");
			AnimateSim("LieDown");
			bool result = DoTimedLoop(HaveLitter.kDistressTotalLength - HaveLitter.kDistressLengthBeforeSpawnNewborns);
			AnimateSim("Exit");
			return result;
		}
	}

	public class HaveBabyHome : Interaction<Sim, Lot>
	{
		private sealed class Definition : InteractionDefinition<Sim, Lot, HaveBabyHome>, IUsableDuringBirthSequence, IUsableDuringFire
		{
			protected override bool Test(Sim a, Lot target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.Household == a.Household)
				{
					return a.BuffManager.HasElement(BuffNames.BabyIsComing);
				}
				return false;
			}
		}

		public List<Sim> mNewborns;

		public static readonly InteractionDefinition Singleton = new Definition();

		private static readonly ulong kIconNameHash = ResourceUtils.HashString64("hud_interactions_baby");

		protected override bool Run()
		{
			if (Actor.LotCurrent != Target)
			{
				Vector3 vector = World.LotGetPtInside(Target.LotId);
				if (vector == Vector3.Invalid)
				{
					return false;
				}
				if (!Actor.RouteToPointRadius(vector, 3f) && (!GlobalFunctions.PlaceAtGoodLocation(Actor, new World.FindGoodLocationParams(vector), deleteOnFailure: false) || !Actor.IsPointInLotSafelyRoutable(Target, Actor.Position)))
				{
					Actor.AttemptToPutInSafeLocation(sendHome: true);
				}
			}
			if (Actor.Posture is SwimmingInPool)
			{
				SwimmingInPool swimmingInPool = Actor.Posture as SwimmingInPool;
				if (!swimmingInPool.ContainerPool.RouteToEdge(Actor))
				{
					if (Actor.BridgeOrigin != null)
					{
						Actor.BridgeOrigin.MakeRequest();
					}
					Actor.PopPosture();
					IGameObject reservedTile = null;
					Actor.FindRoutablePointInsideNearFrontDoor(Actor.Household.LotHome, out reservedTile);
					Vector3 position = reservedTile.Position;
					Terrain.TeleportMeHere teleportMeHere = Terrain.TeleportMeHere.Singleton.CreateInstance(Terrain.Singleton, Actor, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false) as Terrain.TeleportMeHere;
					teleportMeHere.SetAndReserveDestination(reservedTile);
					try
					{
						teleportMeHere.RunInteractionWithoutCleanup();
					}
					catch
					{
						Actor.SetPosition(position);
					}
					finally
					{
						teleportMeHere.Cleanup();
					}
					Actor.LoopIdle();
				}
			}
			GetNewBorns();
			AcquirePregnancyStateMachine();
			mCurrentStateMachine.SetActor("x", Actor);
			for (int i = 0; i < mNewborns.Count; i++)
			{
				Sim sim = mNewborns[i];
				Relationship relationship = Relationship.Get(Actor, sim, createIfNone: true);
				relationship.LTR.ForceChangeState(LongTermRelationshipTypes.Friend);
				if (sim.BridgeOrigin != null)
				{
					sim.BridgeOrigin.MakeRequest();
					sim.BridgeOrigin = null;
				}
				InternalHaveBabyHome internalHaveBabyHome = InternalHaveBabyHome.Singleton.CreateInstance(sim, Actor, GetPriority(), Autonomous, CancellableByPlayer) as InternalHaveBabyHome;
				internalHaveBabyHome.TotalCount = mNewborns.Count;
				internalHaveBabyHome.BabyIndex = i + 1;
				internalHaveBabyHome.mCurrentStateMachine = mCurrentStateMachine;
				Actor.InteractionQueue.PushAsContinuation(internalHaveBabyHome, mustRun: true);
			}
			TryDeliverImaginaryFriend();
			return true;
		}

		public override ThumbnailKey GetIconKey()
		{
			return new ThumbnailKey(new ResourceKey(kIconNameHash, 796721156u, 0u), ThumbnailSize.Medium);
		}

		public override void Cleanup()
		{
			if (Actor.IsMale)
			{
				if (mNewborns == null || mNewborns.Count == 0)
				{
					Actor.BuffManager.RemoveElement(BuffNames.MalePregnancy);
				}
			}
			else if (mNewborns != null)
			{
				if (!Actor.HasBeenDestroyed)
				{
					Actor.SimDescription.Pregnancy.PregnancyComplete(mNewborns, null);
				}
			}
			else
			{
				Actor.AddAlarm(1f, TimeUnit.Minutes, Actor.SimDescription.Pregnancy.HaveTheBaby, "Re-have the baby.", AlarmType.AlwaysPersisted);
			}
			Gameflow.Singleton.EnableSave(this);
			base.Cleanup();
		}

		protected virtual void GetNewBorns()
		{
			Pregnancy pregnancy = Actor.SimDescription.Pregnancy;
			bool isSelectable = Actor.IsSelectable;
			if (isSelectable)
			{
				Gameflow.Singleton.DisableSave(this, "Gameplay/ActorSystems/Pregnancy:DisableSave");
				mNewborns = pregnancy.CreateNewborns(0f, isSelectable, homeBirth: true);
				return;
			}
			try
			{
				Simulator.YieldingDisabled = true;
				mNewborns = pregnancy.CreateNewborns(0f, isSelectable, homeBirth: true);
			}
			finally
			{
				Simulator.YieldingDisabled = false;
			}
		}

		protected virtual void AcquirePregnancyStateMachine()
		{
			mCurrentStateMachine = StateMachineClient.Acquire(Actor, "Pregnancy");
		}

		protected virtual void TryDeliverImaginaryFriend()
		{
			if (Actor.IsSelectable)
			{
				OccultImaginaryFriend.DeliverDollToHousehold(mNewborns);
			}
		}
	}

	private sealed class InternalHaveBabyHome : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, InternalHaveBabyHome>
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return Localization.LocalizeString("Gameplay/Core/Lot/HaveBabyHome:InteractionName");
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public int TotalCount;

		public int BabyIndex;

		public static readonly InteractionDefinition Singleton = new Definition();

		private static readonly ulong kIconNameHash = ResourceUtils.HashString64("hud_interactions_baby");

		protected override bool Run()
		{
			if (Actor.IsMale)
			{
				Gameflow.Singleton.DisableSave(this, "Gameplay/ActorSystems/Pregnancy:DisableSave");
			}
			mCurrentStateMachine.SetActor("y", Target);
			mCurrentStateMachine.EnterState("x", "Enter");
			if (Actor.IsMale)
			{
				AddOneShotScriptEventHandler(200u, EventCallbackRemovePregnancyBuff);
			}
			AnimateSim("HaveBaby");
			Actor.SimDescription.SetPregnancy(1 - BabyIndex / TotalCount);
			AnimateSim("Exit");
			MakeBabyVisible(Target);
			ChildUtils.CarryChild(Actor, Target, startIdles: true);
			return true;
		}

		public override void Cleanup()
		{
			if (Actor.Posture != null && Actor.Posture.Container != Target)
			{
				Target.UnParent();
				Target.AttemptToPutInSafeLocation(sendHome: true);
			}
			if (Actor.IsMale)
			{
				Gameflow.Singleton.EnableSave(this);
				Actor.BuffManager.RemoveElement(BuffNames.MalePregnancy);
				Audio.StartObjectSound(Actor.ObjectId, "sting_baby_born_alien", loop: false);
				List<Sim> list = new List<Sim>();
				list.Add(Target);
				EventTracker.SendEvent(new PregnancyEvent(EventTypeId.kHadBaby, Actor, null, null, list));
				if (Actor.Household == Target.Household)
				{
					Tutorialette.TriggerLesson(Lessons.Babies, Actor);
					BuffNames guid = (Target.IsMale ? BuffNames.ItsABoy : BuffNames.ItsAGirl);
					Actor.BuffManager.AddElement(guid, Origin.FromNewBaby);
					Target.SimDescription.PushAgingEnabledToAgingManager();
				}
				else
				{
					InteractionInstance entry = PutDownChild.Singleton.CreateInstanceWithCallbacks(Target, Actor, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false, null, ReturnAlienBaby, null);
					Actor.InteractionQueue.AddNext(entry);
				}
			}
			else if (BabyIndex == TotalCount && !Actor.HasBeenDestroyed)
			{
				Actor.SimDescription.SetPregnancy(0f);
			}
			base.Cleanup();
		}

		private void ReturnAlienBaby(Sim sim, float x)
		{
			InteractionInstance entry = AlienUtils.ReturnAlienBaby.Singleton.CreateInstance(Target, Target, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false);
			Target.InteractionQueue.AddNext(entry);
		}

		public override ThumbnailKey GetIconKey()
		{
			return new ThumbnailKey(new ResourceKey(kIconNameHash, 796721156u, 0u), ThumbnailSize.Medium);
		}

		private void EventCallbackRemovePregnancyBuff(StateMachineClient sender, IEvent evt)
		{
			Actor.BuffManager.RemoveElement(BuffNames.MalePregnancy);
		}
	}

	public class PutDownBabyBasket : Interaction<Sim, BabyBasket>
	{
		private sealed class Definition : InteractionDefinition<Sim, BabyBasket, PutDownBabyBasket>
		{
			protected override bool Test(Sim a, BabyBasket target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Actor.RoomId == 0 || Actor.RoomId == -1)
			{
				Lot target;
				if (Actor.Service != null)
				{
					ServiceSituation serviceSituation = ServiceSituation.FindServiceSituationInvolving(Actor);
					target = serviceSituation.Lot;
				}
				else
				{
					target = Actor.LotHome;
				}
				GoInsideLot goInsideLot = GoInsideLot.Singleton.CreateInstance(target, Actor, GetPriority(), isAutonomous: false, cancellableByPlayer: false) as GoInsideLot;
				goInsideLot.RunInteraction();
			}
			Target.mReservedJig = GlobalFunctions.CreateObjectOutOfWorld("SocialJigBabyToddler", typeof(BabyBasketSocialJig)) as BabyBasketSocialJig;
			Target.mReservedJig.RegisterParticipants(Actor, null);
			Vector3 position = Actor.Position;
			Vector3 forward = Actor.ForwardVector;
			if (!GlobalFunctions.FindGoodLocationNearby(Target.mReservedJig, ref position, ref forward))
			{
				position = Actor.Position;
				forward = Actor.ForwardVector;
			}
			Target.mReservedJig.SetPosition(position);
			Target.mReservedJig.SetForward(forward);
			Target.mReservedJig.SetOpacity(0f, 0f);
			Target.mReservedJig.AddToWorld();
			Route route = Target.mReservedJig.RouteToJigA(Actor);
			if (route.PlanResult.Succeeded())
			{
				Actor.DoRoute(route);
			}
			Actor.CarryStateMachine.SetParameter("Height", SurfaceHeight.Floor);
			CarrySystem.FinishPutDown(Actor, Target, SnapBasket, 100u);
			if (Actor.Posture is SimCarryingObjectPosture)
			{
				Actor.Posture = null;
			}
			Target.mReservedJig.ClearParticipants();
			return true;
		}

		public override void Cleanup()
		{
			SnapBasket(null, null);
			base.Cleanup();
		}

		private void SnapBasket(StateMachineClient smc, IEvent evt)
		{
			if (Target.Parent != null)
			{
				Target.UnParent();
			}
			if (Target.mReservedJig == null)
			{
				Target.PlaceBabiesFromBasket();
				return;
			}
			Target.SetPosition(Target.mReservedJig.GetPositionOfSlot(SocialJigTwoPerson.RoutingSlots.SimB));
			Target.SetForward(RotateQuarterTurnClockwise(Target.mReservedJig.GetForwardOfSlot(SocialJigTwoPerson.RoutingSlots.SimB)));
			Target.ResetBindPoseWithRotation();
		}

		private static Vector3 RotateQuarterTurnClockwise(Vector3 a)
		{
			return Quaternion.MakeFromEulerAngles(0f, (float)Math.PI / 2f, 0f).ToMatrix().TransformVector(a);
		}
	}

	public class PickUpOneBabyFromBasket : Interaction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Sim, PickUpOneBabyFromBasket>
		{
			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/ActorSystems/Pregnancy/PickUpBabyBasket";

		public BabyBasket BabyBasket;

		public static readonly InteractionDefinition Singleton = new Definition();

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy/PickUpBabyBasket:" + name, parameters);
		}

		public override string GetInteractionName()
		{
			return LocalizeString("PickUpBaby");
		}

		protected override bool Run()
		{
			if (BabyBasket.mReservedJig != null)
			{
				bool flag = false;
				Route route = BabyBasket.mReservedJig.RouteToJigA(Actor);
				route.ExitReasonsInterrupt = 0;
				if (route.Plan().Succeeded())
				{
					flag = Actor.DoRoute(route);
				}
				if (!flag)
				{
					return false;
				}
				Target.UnParent();
				Target.SetPosition(BabyBasket.mReservedJig.GetPositionOfSlot(SocialJigTwoPerson.RoutingSlots.SimB));
				Target.SetForward(BabyBasket.mReservedJig.GetForwardOfSlot(SocialJigTwoPerson.RoutingSlots.SimB));
				if (Target.InteractionQueue.GetHeadInteraction() is BabyBasket.InBabyBasket inBabyBasket)
				{
					inBabyBasket.ExitBabyBasket = true;
				}
				ChildUtils.StartObjectInteractionWithChild(this, Target, CommodityKind.Standing, "BePickedUp");
				Target.SetOpacity(1f, 2f);
				ChildUtils.PickUpChild(Actor, Target, BabyBasket.mReservedJig, "");
				BabyBasket.BabiesInBasket.Remove(Target);
				if (BabyBasket.BabiesInBasket.Count == 0)
				{
					BabyBasket.FadeOut();
					BabyBasket.Destroy();
					Actor.InteractionQueue.PushAsContinuation(PlayWith.Singleton, Target, mustRun: false);
				}
				ChildUtils.FinishObjectInteractionWithChild(this, Target);
				return true;
			}
			return false;
		}

		public override void Cleanup()
		{
			RemoveBabyFromBasket(BabyBasket, Target);
			if (BabyBasket.BabiesInBasket.Count == 0)
			{
				BabyBasket.Destroy();
				BabyBasket = null;
			}
			base.Cleanup();
		}
	}

	public class DEBUG_GetPregnant : ImmediateInteraction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, DEBUG_GetPregnant>
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				if (a.IsFemale)
				{
					return "Get " + a.FirstName + " Pregnant";
				}
				return "Get Pregnant from " + a.FirstName;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Pregnancy..." };
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (GameUtils.IsUniversityWorld())
				{
					return false;
				}
				if (a.SimDescription.IsEP11Bot)
				{
					return false;
				}
				if (a.SimDescription.Gender == CASAgeGenderFlags.Female)
				{
					if (target.SimDescription.Gender != CASAgeGenderFlags.Female)
					{
						return !a.SimDescription.IsPregnant;
					}
					return false;
				}
				if (target.SimDescription.Gender == CASAgeGenderFlags.Female)
				{
					return !target.SimDescription.IsPregnant;
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Start(Actor, Target);
			return true;
		}
	}

	public class DEBUG_HaveBaby : ImmediateInteraction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, DEBUG_HaveBaby>
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return "Have Baby";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Pregnancy..." };
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.SimDescription.IsPregnant;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			int num = kHoursOfPregnancy;
			if (Target.IsPet)
			{
				num = PetPregnancy.kHoursOfPetPregnancy;
			}
			string text = StringInputDialog.Show("Have Baby Debug", "Current Hour = " + Target.SimDescription.Pregnancy.mHourOfPregnancy + " Requested Goal Hour", num.ToString());
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
			int num2 = ParserFunctions.ParseInt(text, num);
			if (num2 < 0)
			{
				Target.SimDescription.ClearPregnancyData();
			}
			else
			{
				int mHourOfPregnancy = Target.SimDescription.Pregnancy.mHourOfPregnancy;
				int val = num2 - mHourOfPregnancy;
				val = Math.Min(val, num - mHourOfPregnancy);
				for (int i = 0; i < val; i++)
				{
					Target.SimDescription.Pregnancy.HourlyCallback();
				}
			}
			return true;
		}
	}

	public class DEBUG_TestBabyBasket : ImmediateInteraction<Sim, Sim>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, DEBUG_TestBabyBasket>
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return "Test Baby Basket with Triplets";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Pregnancy..." };
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a != target)
				{
					return target.SimDescription.IsHuman;
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			BabyBasket babyBasket = GlobalFunctions.CreateObject("BabyBasket", Vector3.OutOfWorld, 0, Vector3.UnitZ) as BabyBasket;
			List<Sim> list = new List<Sim>();
			for (int i = 0; i < 3; i++)
			{
				SimDescription simDescription = Genetics.MakeBaby(Actor.SimDescription, Target.SimDescription, CASAgeGenderFlags.Female, 100f, new Random(), interactive: false);
				Actor.Household.Add(simDescription);
				Sim sim = simDescription.Instantiate(Vector3.OutOfWorld);
				sim.RemoveFromWorld();
				list.Add(sim);
			}
			babyBasket.AddBabiesToBasket(list);
			Actor.ParentToRightHand(babyBasket);
			CarrySystem.EnterWhileHolding(Actor, babyBasket);
			PutDownBabyBasket instance = PutDownBabyBasket.Singleton.CreateInstance(babyBasket, Actor, GetPriority(), isAutonomous: false, cancellableByPlayer: false) as PutDownBabyBasket;
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			SetupPickUpBabiesInBasket(Actor, babyBasket, GetPriority(), autonomous: false, cancellableByPlayer: false);
			return true;
		}
	}

	private const uint kHashDadDescriptionId = 135693885u;

	private const uint kHashPregnancyHour = 3460014452u;

	private const uint kHashPregnancyRandomGenSeed = 4121293880u;

	private const uint kHashPregnancyGender = 1698257125u;

	private const uint kHashPregnancyCurrentMoodScore = 3902431126u;

	private const uint kHashPregnancyScore = 443007300u;

	private const uint kHashPregnancyMultipleBabiesMultiplier = 1441136827u;

	private const uint kHashPregnancyDoctorAdviceGivenBonus = 3113218670u;

	private const uint kHashPregnancyBabySexOffset = 2232804155u;

	private const uint kHashPregnancyMomDeathType = 2512478639u;

	private const uint kHashPregnancyDadDeathType = 3023325293u;

	private const uint kHashPregnancyForcedTrait = 153574787u;

	private const uint kHashPregnancyMomWasGhost = 220677059u;

	private const uint kHashPregnancyDadWasGhost = 27352449u;

	private const uint kHashChanceOfRandomOccultMutation = 406505928u;

	public ulong DadDescriptionId;

	protected Sim mMom;

	protected Sim mDad;

	protected int mHourOfPregnancy;

	protected int mRandomGenSeed;

	protected CASAgeGenderFlags mGender;

	private DateAndTime mTimeMoodSampled;

	private int mCurrentMoodScore;

	private float mPregnancyScore;

	public AlarmHandle PreggersAlarm;

	private AlarmHandle mContractionsAlarm;

	private DateAndTime mTvStartTime;

	private DateAndTime mStereoStartTime;

	private float mMultipleBabiesMultiplier = 1f;

	private float mDoctorAdviceGivenBonus;

	private ReactionBroadcaster mContractionBroadcast;

	private float mBabySexOffset;

	private bool mHasShownPregnancy;

	protected SimDescription.DeathType mMomDeathType;

	protected SimDescription.DeathType mDadDeathType;

	[Rename("mMomWasGhost")]
	private bool mMomWasGhostFromPotion;

	[Rename("mDadWasGhost")]
	private bool mDadWasGhostFromPotion;

	private OccultTypes mMomOccultType;

	private OccultTypes mDadOccultType;

	private float mChanceOfRandomOccultMutation;

	protected bool mHasRequestedWalkStyle;

	private AlarmHandle mFixupForeignPregnancy = AlarmHandle.kInvalidHandle;

	private TraitNames mForcedTrait;

	private BabyCustomizeData mBabyCustomizeData;

	[Tunable]
	[TunableComment("(less than kHoursOfPregnancy) Which hour of pregnancy the Sim begins to have contractions. Also when they can go to hospital.")]
	private static int kHourToStartPregnantMotives = 8;

	[TunableComment("(less than kHoursOfPregnancy) Which hour of pregnancy the Sim begins to have contractions. Also when they can go to hospital.")]
	[Tunable]
	private static int kHourToShowPregnantBuff = 24;

	[Tunable]
	[TunableComment("(24-60) Which hour of pregnancy the Sim begins to use pregnant locomotion")]
	private static int kHourToStartWalkingPregnant = 32;

	[Tunable]
	[TunableComment("(less than kHoursOfPregnancy) Which hour of pregnancy the Sim begins to have contractions. Also when they can go to hospital.")]
	private static int kHourToStartContractions = 70;

	[TunableComment("Which hour of pregnancy the Sim has the baby.")]
	[Tunable]
	public static int kHoursOfPregnancy = 72;

	[Tunable]
	[TunableComment("(0-(kHoursOfPregnancy-kHourToShowPregnantBuff)) Number of hours to use when blending from no prego to fully prego visually.")]
	private static int kHoursToShowFullyPregnant = 36;

	[Tunable]
	[TunableComment("(0-1) chance of getting nausea during hour 9 to 24. This will be tried 15 times. Sim always gets it at hour 8.")]
	private static float kChanceOfNausea = 0.1f;

	[Tunable]
	[TunableComment("Number of puddles made by water break, set to 0 for no water break.")]
	private static int kNumberOfPuddlesForWaterBreak = 4;

	[Tunable]
	[TunableComment("Number of days off for the pregnant mother. The Spouse gets this many days off minus 2 once baby is born.")]
	private static int kPregnantDaysOff = 5;

	[Tunable]
	[TunableComment("(0-1) chance of getting backache during hour 24 to 72. This will be tried 48 times.")]
	private static float kChanceOfBackache = 0.2f;

	[Tunable]
	[TunableComment("Params passed to broadcaster attached to Sim who is having the baby")]
	private static ReactionBroadcasterParams kContractionBroadcasterParams = new ReactionBroadcasterParams();

	[TunableComment("Length of time in sim minutes to react to contractions.")]
	[Tunable]
	private static float kSimMinutesReactToContraction = 20f;

	[TunableComment("Parameters for the camera when it zooms in on the Sim who is pregnant.")]
	[Tunable]
	private static Camera.LerpParams kShowPregnancyCameraLerp = new Camera.LerpParams(1f, 6f, -45f);

	[TunableComment("Range:  -100 - 100  Description:  Liking threshold to go home with mother from the hospital.")]
	[Tunable]
	private static float kLikingToGoHomeWithMother = 30f;

	[TunableComment("Range:  0-kVacationSimLeavesBaseWorld  Description: Time TNS will display for foreign sims to leave the world")]
	[Tunable]
	private static int kForeignSimDisplaysTNS = 12;

	[Tunable]
	[TunableComment("Range:  0 - kHoursOfPregnancy  Description:  Time Sim not belonging to world will leave the world.  Should be less the kHoursOfPregnancy ")]
	private static int kForeignSimLeavesWorld = 18;

	[Tunable]
	[TunableComment("OccultTypes Array  Description: OccultTypes that are disallowed for randomly determining an occult for Random Occult Babies")]
	private static OccultTypes[] kOccultsDisallowedForRandomOccultBaby = new OccultTypes[5]
	{
		OccultTypes.Unicorn,
		OccultTypes.Frankenstein,
		OccultTypes.ImaginaryFriend,
		OccultTypes.Mummy,
		OccultTypes.Ghost
	};

	[Tunable]
	[TunableComment("(0-1) Chance of having a baby that receives a mutation of a randomly-assigned occult, regardless of genetics")]
	public static float kBaseChanceOfBabyHavingRandomOccultMutation = 0f;

	[Tunable]
	[TunableComment("(0-1) chance of getting twins.")]
	private static float kChanceOfTwins = 0.05f;

	[TunableComment("(0-1) chance of getting triplets, must be less than chance of twins.")]
	[Tunable]
	private static float kChanceOfTriplets = 0.01f;

	[Tunable]
	[TunableComment("Maximum multiplier used when determing the chance of multiple babies.")]
	private static float kMaxBabyMultiplier = 10f;

	[Tunable]
	[TunableComment("Multiplier added to base per hour of kid entertainment (tv or stereo).")]
	private static float kKidMultiplierPerHour = 1f;

	[TunableComment("Multiplier added to base per hour of kid entertainment (tv and stereo together).")]
	[Tunable]
	private static float kDoubleKidMultiplierPerHour = 4f;

	[Tunable]
	[TunableComment("Additive Bonus to Pregnancy Average Mood Per Pregnancy Book read by Mom")]
	private static float kPregnancyBookBonusMom = 5f;

	[TunableComment("Additive Bonus to Pregnancy Average Mood Per Pregnancy Book read by Dad")]
	[Tunable]
	private static float kPregnancyBookBonusDad = 5f;

	[Tunable]
	[TunableComment("Offset provided to gender random per food eaten (watermelon & apple).")]
	private static float kGenderOffsetPerFoodEaten = 0.05f;

	[Tunable]
	[TunableComment("(0-.5) Maximum offset from .5 allowed to be achieved.")]
	private static float kMaxGenderOffset = 0.15f;

	[TunableComment("Maximum number of days that an NPC baby will remain a baby before aging up to a toddler.")]
	[Tunable]
	private static float kMaxDaysAsNPCBaby = 1f;

	[TunableComment("Chance to get a ghost baby if either parent has The Undead buff from drinking a Ghost potion. Range 0.0 - 100.0")]
	[Tunable]
	private static float kChanceForGhostBaby = 20f;

	[Tunable]
	[TunableComment("Improved (additive) chance of pregnency during Full moon. Range 0 -1")]
	private static float kFullMoonImprovedBabyChance = 0.2f;

	public static int PregnantDaysOff => kPregnantDaysOff;

	public Sim Mom => mMom;

	public Sim Dad => mDad;

	public TraitNames ForcedTrait => mForcedTrait;

	public int HoursUntilBirth => kHoursOfPregnancy - mHourOfPregnancy;

	public bool IsMom(Sim s)
	{
		return mMom == s;
	}

	public bool IsDad(Sim s)
	{
		if (mDad == null)
		{
			return false;
		}
		return mDad == s;
	}

	public static bool CanAskToDetermineBabyGender(Sim pregnantSim, Sim doctor)
	{
		if (pregnantSim.BuffManager.HasElement(BuffNames.Pregnant) && doctor.Occupation is Medical && doctor.Occupation.Level >= Medical.LevelToDetermineGenderOfBaby)
		{
			return true;
		}
		return false;
	}

	public static void DiscoverBabyGender(Sim pregnantSim, Sim doctor)
	{
		ThoughtBalloonManager.BalloonData balloonData = null;
		string text;
		if (pregnantSim.SimDescription.Pregnancy.DetermineGenderOfBaby() == CASAgeGenderFlags.Male)
		{
			balloonData = new ThoughtBalloonManager.BalloonData("balloon_babyboy");
			text = "Boy";
		}
		else
		{
			balloonData = new ThoughtBalloonManager.BalloonData("balloon_babygirl");
			text = "Girl";
		}
		if (balloonData != null)
		{
			doctor.ThoughtBalloonManager.ShowBalloon(balloonData);
		}
		doctor.ShowTNSIfSelectable(Localization.LocalizeString(pregnantSim.IsFemale, "Gameplay/Socializing/SocialCallback:DetermineGenderOfBaby" + text, pregnantSim), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, pregnantSim.ObjectId);
		EventTracker.SendEvent(EventTypeId.kDeterminedGenderOfBaby, doctor, pregnantSim);
	}

	public void SetForcedBabyTrait(TraitNames forcedTrait)
	{
		mForcedTrait = forcedTrait;
	}

	public Pregnancy()
	{
	}

	public Pregnancy(Sim mom, SimDescription dadDesc)
	{
		mMom = mom;
		mDad = dadDesc?.CreatedSim;
		mMomDeathType = mMom.SimDescription.DeathStyle;
		mMomWasGhostFromPotion = mMom.BuffManager.HasElement(BuffNames.TheUndead);
		mMomOccultType = mMom.OccultManager.CurrentOccultTypes;
		if (dadDesc != null)
		{
			DadDescriptionId = dadDesc.SimDescriptionId;
			mDadDeathType = dadDesc.DeathStyle;
			mDadWasGhostFromPotion = mDad != null && mDad.BuffManager.HasElement(BuffNames.TheUndead);
			mDadOccultType = dadDesc.OccultManager.CurrentOccultTypes;
		}
		mChanceOfRandomOccultMutation = kBaseChanceOfBabyHavingRandomOccultMutation;
		mHourOfPregnancy = 0;
		mRandomGenSeed = RandomUtil.GetInt(int.MaxValue);
		Initialize();
	}

	protected virtual void Initialize()
	{
		mCurrentMoodScore = mMom.MoodManager.MoodValue;
		mTimeMoodSampled = SimClock.CurrentTime();
		mMom.MoodManager.MoodChanged += MoodManager_MoodChanged;
		ActiveTopic.AddToSim(mMom, "Pregnancy");
		if (mMom.Occupation is Medical medical)
		{
			if (GameStates.IsTravelling)
			{
				mFixupForeignPregnancy = AlarmManager.Global.AddAlarm(1f, TimeUnit.Seconds, PostLoadFixupForeignPregnancy, "Fixup Pregnancy attributes post load", AlarmType.NeverPersisted, mMom);
			}
			else
			{
				mDoctorAdviceGivenBonus = medical.GetValueOfMedicalAdvice();
			}
		}
	}

	public static bool Start(Sim s1, Sim s2)
	{
		if (s1.SimDescription.Gender == CASAgeGenderFlags.Female)
		{
			return StartInternal(s1, s2);
		}
		return StartInternal(s2, s1);
	}

	public static bool Start(Sim female, SimDescription maleDescription)
	{
		return StartInternal(female, maleDescription);
	}

	private static bool StartInternal(Sim woman, Sim man)
	{
		return StartInternal(woman, man.SimDescription);
	}

	private static bool StartInternal(Sim woman, SimDescription manDesc)
	{
		if (woman.SimDescription.IsPlantSim || manDesc.IsPlantSim)
		{
			IGameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld("forbiddenFruit", ProductVersion.EP9, "Sims3.Gameplay.Objects.Gardening.ForbiddenFruit", null);
			if (gameObject != null)
			{
				woman.Inventory.TryToAdd(gameObject);
				Audio.StartSound("sting_baby_conception");
				return true;
			}
			return false;
		}
		SimDescription simDescription = woman.SimDescription;
		if (simDescription.Pregnancy != null)
		{
			return false;
		}
		if (!woman.Household.IsTouristHousehold && woman.LotHome == null)
		{
			return false;
		}
		if (!woman.Household.CanAddSpeciesToHousehold(simDescription.Species, 1, includePregnancyInCount: true))
		{
			return false;
		}
		if (simDescription.AgingState != null && simDescription.AgingState.IsAgingInProgress())
		{
			return false;
		}
		if (Stylist.IsStyleeJobTargetOfAnyStyler(woman))
		{
			return false;
		}
		AgingManager.Singleton.CancelAgingAlarmsForSim(simDescription.AgingState);
		if (woman.IsHuman)
		{
			Pregnancy pregnancy = new Pregnancy(woman, manDesc);
			pregnancy.PreggersAlarm = woman.AddAlarmRepeating(1f, TimeUnit.Hours, pregnancy.HourlyCallback, 1f, TimeUnit.Hours, "Hourly Human Pregnancy Update Alarm", AlarmType.AlwaysPersisted);
			woman.SimDescription.Pregnancy = pregnancy;
			EventTracker.SendEvent(new PregnancyEvent(EventTypeId.kGotPregnant, woman, manDesc?.CreatedSim, pregnancy, null));
		}
		else
		{
			Pregnancy pregnancy2 = new PetPregnancy(woman, manDesc);
			pregnancy2.PreggersAlarm = woman.AddAlarmRepeating(1f, TimeUnit.Hours, pregnancy2.HourlyCallback, 1f, TimeUnit.Hours, "Hourly Pet Pregnancy Update Alarm", AlarmType.AlwaysPersisted);
			woman.SimDescription.Pregnancy = pregnancy2;
		}
		woman.SimDescription.Pregnancy.ApplyInitialMutationFactors();
		return true;
	}

	public static void StartFromMerge(Sim woman, Pregnancy incomingPreg)
	{
		AgingManager.Singleton.CancelAgingAlarmsForSim(woman.SimDescription.AgingState);
		Pregnancy pregnancy = new Pregnancy(woman, null);
		pregnancy.PreggersAlarm = woman.AddAlarmRepeating(1f, TimeUnit.Hours, pregnancy.HourlyCallback, 1f, TimeUnit.Hours, "Hourly Pregnancy Update Alarm", AlarmType.AlwaysPersisted);
		pregnancy.DadDescriptionId = incomingPreg.DadDescriptionId;
		pregnancy.mDadDeathType = incomingPreg.mDadDeathType;
		pregnancy.CheckForDad();
		woman.SimDescription.Pregnancy = pregnancy;
	}

	public void MergeData(Pregnancy incomingPreg)
	{
		mHourOfPregnancy = incomingPreg.mHourOfPregnancy;
		mPregnancyScore = incomingPreg.mPregnancyScore;
		mDoctorAdviceGivenBonus = incomingPreg.mDoctorAdviceGivenBonus;
		mBabySexOffset = incomingPreg.mBabySexOffset;
		mChanceOfRandomOccultMutation = incomingPreg.mChanceOfRandomOccultMutation;
	}

	private void PostLoadFixupForeignPregnancy()
	{
		if (mMom.Occupation is Medical medical)
		{
			mDoctorAdviceGivenBonus = medical.GetValueOfMedicalAdvice();
		}
	}

	public virtual bool Continue(Sim mom, bool momJustCreated)
	{
		if (mom == null)
		{
			return false;
		}
		if (momJustCreated)
		{
			mHasRequestedWalkStyle = false;
		}
		mMom = mom;
		mDad = null;
		SimDescription simDescription = SimDescription.Find(DadDescriptionId);
		if (simDescription != null && simDescription.IsMale && simDescription.YoungAdultOrAbove)
		{
			mDad = simDescription.CreatedSim;
		}
		mTimeMoodSampled = SimClock.CurrentTime();
		mMom.MoodManager.MoodChanged += MoodManager_MoodChanged;
		ActiveTopic.AddToSim(mom, "Pregnancy");
		if (momJustCreated)
		{
			PreggersAlarm = mom.AddAlarmRepeating(1f, TimeUnit.Hours, HourlyCallback, 1f, TimeUnit.Hours, "Hourly Pregnancy Update Alarm", AlarmType.AlwaysPersisted);
		}
		mom.SimDescription.Pregnancy = this;
		_ = mHourOfPregnancy;
		_ = kHourToStartPregnantMotives;
		if (mHourOfPregnancy >= kHourToShowPregnantBuff)
		{
			if (mHourOfPregnancy < kHourToStartContractions)
			{
				mMom.BuffManager.AddElement(BuffNames.Pregnant, Origin.FromPregnancy);
			}
			ActiveTopic.AddToSim(mMom, "Announce Pregnancy");
			if (mDad != null && !mDad.HasBeenDestroyed)
			{
				ActiveTopic.AddToSim(mDad, "Pregnant", mMom.SimDescription);
			}
		}
		if (mHourOfPregnancy >= kHourToStartWalkingPregnant)
		{
			ActiveTopic.AddToSim(mMom, "Pregnant", mMom.SimDescription);
			RequestPregnantWalkStyle();
		}
		if (mHourOfPregnancy >= kHourToStartContractions)
		{
			mMom.BuffManager.AddElement(BuffNames.BabyIsComing, Origin.FromPregnancy);
			if (mContractionBroadcast != null)
			{
				mContractionBroadcast.Dispose();
			}
			mContractionBroadcast = new ReactionBroadcaster(mMom, kContractionBroadcasterParams, StartReaction, CancelReaction);
			mMom.AddInteraction(TakeToHospital.Singleton);
			InteractionInstance entry = HaveContraction.Singleton.CreateInstance(mMom, mMom, new InteractionPriority(InteractionPriorityLevel.High, 10f), isAutonomous: false, cancellableByPlayer: false);
			mMom.InteractionQueue.Add(entry);
			mContractionsAlarm = mMom.AddAlarmRepeating(5f, TimeUnit.Minutes, TriggerContraction, 5f, TimeUnit.Minutes, "Trigger Contractions Alarm", AlarmType.AlwaysPersisted);
		}
		if (mHourOfPregnancy == kHoursOfPregnancy)
		{
			mMom.AddAlarm(1f, TimeUnit.Minutes, HaveTheBaby, "Re-have the baby.", AlarmType.AlwaysPersisted);
		}
		SetPregoBlendShape();
		if (mMom.SimDescription.IsVisuallyPregnant)
		{
			TryToGiveLeave();
		}
		return true;
	}

	private void ApplyInitialMutationFactors()
	{
		if (mMom.BuffManager != null && mMom.BuffManager.HasElement(BuffNames.MagicInTheAir))
		{
			mChanceOfRandomOccultMutation += BuffMagicInTheAir.kRandomOccultMutationChanceIncrease;
			mMom.BuffManager.RemoveElement(BuffNames.MagicInTheAir);
		}
		if (mDad.BuffManager != null && mDad.BuffManager.HasElement(BuffNames.MagicInTheAir))
		{
			mChanceOfRandomOccultMutation += BuffMagicInTheAir.kRandomOccultMutationChanceIncrease;
			mDad.BuffManager.RemoveElement(BuffNames.MagicInTheAir);
		}
		if (mMom.LotCurrent != null && mMom.LotCurrent.IsHouseboatLot() && RandomUtil.RandomChance(TraitTuning.kSailorChanceOfForcedTraitOnHouseboat))
		{
			SetForcedBabyTrait(TraitNames.Sailor);
		}
	}

	private void SetPregoBlendShape()
	{
		int num = mHourOfPregnancy - kHourToShowPregnantBuff;
		if (num >= 0)
		{
			num = Math.Min(num, kHoursToShowFullyPregnant);
			float num2 = (float)num / (float)kHoursToShowFullyPregnant;
			if (num2 == 0f)
			{
				num2 = 0.01f;
			}
			mMom.SimDescription.SetPregnancy(num2, playClothesSpin: false);
			if (RandomUtil.RandomChance01(kChanceOfBackache))
			{
				mMom.BuffManager.AddElement(BuffNames.Backache, Origin.FromPregnancy);
			}
		}
	}

	private void CheckForDad()
	{
		SimDescription simDescription = SimDescription.Find(DadDescriptionId);
		if (simDescription != null && simDescription.IsMale && simDescription.YoungAdultOrAbove)
		{
			mDad = simDescription.CreatedSim;
		}
	}

	protected virtual void RequestPregnantWalkStyle()
	{
		if (!mHasRequestedWalkStyle && mMom.IsHuman)
		{
			mHasRequestedWalkStyle = mMom.RequestWalkStyle(Sim.WalkStyle.Pregnant);
		}
	}

	protected virtual void UnrequestPregnantWalkStyle()
	{
		if (mHasRequestedWalkStyle && mMom.IsHuman)
		{
			mMom.UnrequestWalkStyle(Sim.WalkStyle.Pregnant);
			mHasRequestedWalkStyle = false;
		}
	}

	public static List<OccultTypes> GetAllowedOccultsForRandomOccultMutation()
	{
		List<OccultTypes> list = new List<OccultTypes>();
		foreach (OccultTypes value in Enum.GetValues(typeof(OccultTypes)))
		{
			bool flag = false;
			for (int i = 0; i < kOccultsDisallowedForRandomOccultBaby.Length; i++)
			{
				if (value == kOccultsDisallowedForRandomOccultBaby[i])
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				list.Add(value);
			}
		}
		return list;
	}

	public static OccultTypes ChooseARandomOccultMutation()
	{
		OccultTypes result = OccultTypes.None;
		List<OccultTypes> allowedOccultsForRandomOccultMutation = GetAllowedOccultsForRandomOccultMutation();
		if (allowedOccultsForRandomOccultMutation.Count > 0)
		{
			result = RandomUtil.GetRandomObjectFromList(allowedOccultsForRandomOccultMutation);
		}
		return result;
	}

	private void MoodManager_MoodChanged()
	{
		DateAndTime secondDate = SimClock.CurrentTime();
		float num = SimClock.ElapsedTime(TimeUnit.Minutes, mTimeMoodSampled, secondDate);
		mPregnancyScore += (float)mCurrentMoodScore * num;
		mCurrentMoodScore = mMom.MoodManager.MoodValue;
		mTimeMoodSampled = secondDate;
	}

	public virtual void HourlyCallback()
	{
		if (GameUtils.IsOnVacation() || GameUtils.IsUniversityWorld())
		{
			return;
		}
		mHourOfPregnancy++;
		if (mHourOfPregnancy == kHourToStartPregnantMotives)
		{
			mMom.BuffManager.AddElement(BuffNames.Nauseous, Origin.FromUnknown);
		}
		if (mHourOfPregnancy < kHourToShowPregnantBuff && mHourOfPregnancy > kHourToStartPregnantMotives && RandomUtil.RandomChance01(kChanceOfNausea))
		{
			mMom.BuffManager.AddElement(BuffNames.Nauseous, Origin.FromUnknown);
		}
		if (mMom.Household.IsTouristHousehold)
		{
			ForeignVisitorsSituation foreignVisitorsSituation = ForeignVisitorsSituation.TryGetForeignVisitorsSituation(mMom);
			if (mHourOfPregnancy == kForeignSimDisplaysTNS && foreignVisitorsSituation != null)
			{
				StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:ForeignBabyIsComingTNS", mMom), StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format, "glb_tns_baby_coming_r2");
			}
			if (mHourOfPregnancy == kForeignSimLeavesWorld)
			{
				if (foreignVisitorsSituation != null)
				{
					foreignVisitorsSituation.MakeGuestGoHome(mMom);
				}
				else if (mMom.SimDescription.AssignedRole != null)
				{
					mMom.SimDescription.AssignedRole.RemoveSimFromRole();
				}
			}
			if (mHourOfPregnancy > kForeignSimLeavesWorld)
			{
				mHourOfPregnancy--;
				return;
			}
		}
		if (mHourOfPregnancy == kHourToShowPregnantBuff)
		{
			InteractionInstance interactionInstance = ShowPregnancy.Singleton.CreateInstance(mMom, mMom, new InteractionPriority(InteractionPriorityLevel.ESRB), isAutonomous: false, cancellableByPlayer: false);
			interactionInstance.Hidden = true;
			mMom.InteractionQueue.AddNext(interactionInstance);
			return;
		}
		if (mHourOfPregnancy >= kHourToStartWalkingPregnant)
		{
			ActiveTopic.AddToSim(mMom, "Pregnant", mMom.SimDescription);
			RequestPregnantWalkStyle();
		}
		if (mHourOfPregnancy == kHourToStartContractions)
		{
			for (int i = 0; i < kNumberOfPuddlesForWaterBreak; i++)
			{
				PuddleManager.AddPuddle(mMom.PositionOnFloor);
			}
			if (mMom.IsSelectable)
			{
				StyledNotification.Format format2 = new StyledNotification.Format(Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:BabyIsComingTNS", mMom), StyledNotification.NotificationStyle.kGameMessageNegative);
				StyledNotification.Show(format2, "glb_tns_baby_coming_r2");
			}
			mMom.BuffManager.RemoveElement(BuffNames.Pregnant);
			mMom.BuffManager.AddElement(BuffNames.BabyIsComing, Origin.FromPregnancy);
			if (mContractionBroadcast != null)
			{
				mContractionBroadcast.Dispose();
			}
			mContractionBroadcast = new ReactionBroadcaster(mMom, kContractionBroadcasterParams, StartReaction, CancelReaction);
			mMom.AddInteraction(TakeToHospital.Singleton);
			InteractionInstance entry = HaveContraction.Singleton.CreateInstance(mMom, mMom, new InteractionPriority(InteractionPriorityLevel.High, 10f), isAutonomous: false, cancellableByPlayer: false);
			mMom.InteractionQueue.Add(entry);
			mContractionsAlarm = mMom.AddAlarmRepeating(5f, TimeUnit.Minutes, TriggerContraction, 5f, TimeUnit.Minutes, "Trigger Contractions Alarm", AlarmType.AlwaysPersisted);
			EventTracker.SendEvent(EventTypeId.kPregnancyContractionsStarted, mMom);
		}
		if (mHourOfPregnancy == kHoursOfPregnancy)
		{
			HaveTheBaby();
		}
		SetPregoBlendShape();
	}

	private void StartReaction(Sim s, ReactionBroadcaster broadcaster)
	{
		if (s.SimDescription.ChildOrAbove)
		{
			s.InteractionQueue.Add(ReactToContraction.Singleton.CreateInstance(mMom, s, new InteractionPriority(InteractionPriorityLevel.Pregnancy, -1f), isAutonomous: true, cancellableByPlayer: true));
		}
	}

	private void CancelReaction(Sim s, ReactionBroadcaster broadcaster)
	{
		s.InteractionQueue.CancelInteractionByType(ReactToContraction.Singleton);
	}

	public CASAgeGenderFlags DetermineGenderOfBaby()
	{
		Random gen = new Random(mRandomGenSeed);
		return DetermineGenderOfBaby(gen);
	}

	protected CASAgeGenderFlags DetermineGenderOfBaby(Random gen)
	{
		if (mGender == CASAgeGenderFlags.None)
		{
			mBabySexOffset = Math.Min(kMaxGenderOffset, Math.Max(0f - kMaxGenderOffset, mBabySexOffset));
			if (gen.NextDouble() < 0.5 + (double)mBabySexOffset)
			{
				mGender = CASAgeGenderFlags.Female;
			}
			else
			{
				mGender = CASAgeGenderFlags.Male;
			}
		}
		return mGender;
	}

	public CASAgeGenderFlags GetCurrentBabyGender()
	{
		return mGender;
	}

	protected virtual void HaveTheBaby()
	{
		if (mContractionBroadcast != null)
		{
			mContractionBroadcast.Dispose();
		}
		mMom.RemoveAlarm(PreggersAlarm);
		mMom.RemoveAlarm(mContractionsAlarm);
		bool flag = false;
		foreach (InteractionInstance interaction in mMom.InteractionQueue.InteractionList)
		{
			if (interaction is HaveBabyHospital haveBabyHospital)
			{
				haveBabyHospital.CancellableByPlayer = false;
				haveBabyHospital.BabyShouldBeBorn = true;
				flag = true;
				break;
			}
		}
		if (flag)
		{
			return;
		}
		List<RabbitHole> rabbitHolesOfType = RabbitHole.GetRabbitHolesOfType(RabbitHoleType.Hospital);
		float num = mMom.LotHome.GetDistanceToObject(mMom);
		RabbitHole rabbitHole = null;
		foreach (RabbitHole item in rabbitHolesOfType)
		{
			float distanceToObject = item.RabbitHoleProxy.GetDistanceToObject(mMom);
			if (distanceToObject < num)
			{
				num = distanceToObject;
				rabbitHole = item;
			}
		}
		InteractionInstance interactionInstance;
		if (rabbitHole != null)
		{
			interactionInstance = HaveBabyHospital.Singleton.CreateInstance(rabbitHole, mMom, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false);
			(interactionInstance as HaveBabyHospital).BabyShouldBeBorn = true;
		}
		else
		{
			interactionInstance = HaveBabyHome.Singleton.CreateInstance(mMom.LotHome, mMom, new InteractionPriority(InteractionPriorityLevel.Pregnancy), isAutonomous: false, cancellableByPlayer: false);
		}
		mMom.InteractionQueue.Add(interactionInstance);
		ActiveTopic.AddToSim(mMom, "Recently Had Baby");
	}

	protected virtual List<Sim> CreateNewborns(float bonusMoodPoints, bool interactive, bool homeBirth)
	{
		SimDescription simDescription = null;
		if (mDad != null && !mDad.HasBeenDestroyed)
		{
			simDescription = mDad.SimDescription;
		}
		MiniSimDescription miniSimDescription = null;
		if (simDescription == null)
		{
			simDescription = SimDescription.Find(DadDescriptionId);
			if (simDescription == null)
			{
				miniSimDescription = MiniSimDescription.Find(DadDescriptionId);
				if (miniSimDescription != null)
				{
					simDescription = miniSimDescription.UnpackSim();
					if (simDescription != null)
					{
						Household household = Household.Create(addToHouseholdList: false);
						if (household != null)
						{
							household.AddTemporary(simDescription);
							simDescription.Genealogy.SetSimDescription(simDescription);
						}
					}
					else
					{
						miniSimDescription = null;
					}
				}
			}
		}
		float averageMoodForBirth = GetAverageMoodForBirth(simDescription, bonusMoodPoints);
		Random pregoRandom = new Random(mRandomGenSeed);
		int simCount = 0;
		int petCount = 0;
		mMom.Household.GetNumberOfSimsAndPets(includePregnancyInCount: true, out simCount, out petCount);
		int numForBirth = GetNumForBirth(simDescription, pregoRandom, simCount, petCount);
		Random gen = new Random(mRandomGenSeed);
		List<Sim> list = new List<Sim>();
		for (int i = 0; i < numForBirth; i++)
		{
			DetermineGenderOfBaby(gen);
			CASAgeGenderFlags gender = mGender;
			mGender = CASAgeGenderFlags.None;
			SimDescription simDescription2;
			if (!mBabyCustomizeData.IsBabyCustomized)
			{
				simDescription2 = Genetics.MakeBaby(simDescription, mMom.SimDescription, gender, averageMoodForBirth, pregoRandom, interactive);
				simDescription2.WasCasCreated = false;
			}
			else
			{
				simDescription2 = Genetics.MakeCustomizedBaby(simDescription, mMom.SimDescription, gender, averageMoodForBirth, pregoRandom, interactive, mBabyCustomizeData);
				simDescription2.WasCasCreated = false;
			}
			mMom.Household.Add(simDescription2);
			Sim sim = simDescription2.Instantiate(Vector3.Empty);
			sim.SetPosition(mMom.Position);
			if (homeBirth)
			{
				TotallyHideBaby(sim);
			}
			list.Add(sim);
			CheckForGhostBaby(sim);
			if (sim.SimDescription.IsPlayableGhost)
			{
				EventTracker.SendEvent(EventTypeId.kHadGhostBaby, mMom, sim);
				if (mDad != null)
				{
					EventTracker.SendEvent(EventTypeId.kHadGhostBaby, mDad, sim);
				}
			}
			if (i == 0)
			{
				EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBaby, sim.SimDescription));
			}
			MidlifeCrisisManager.OnHadChild(mMom.SimDescription);
			MidlifeCrisisManager.OnHadChild(simDescription);
			EventTracker.SendEvent(EventTypeId.kNewOffspring, mMom, sim);
			EventTracker.SendEvent(EventTypeId.kParentAdded, sim, mMom);
			bool flag = false;
			if (simDescription == null || mMom.Partner != simDescription || mMom.SimDescription.CASGenealogy.PartnerType != PartnerType.Marriage)
			{
				flag = true;
				DisgracefulActionEvent e = new DisgracefulActionEvent(EventTypeId.kSimCommittedDisgracefulAction, mMom, DisgracefulActionType.ChildOutOfMarriage);
				EventTracker.SendEvent(e);
			}
			if (mDad != null)
			{
				if (flag)
				{
					DisgracefulActionEvent e2 = new DisgracefulActionEvent(EventTypeId.kSimCommittedDisgracefulAction, mDad, DisgracefulActionType.ChildOutOfMarriage);
					EventTracker.SendEvent(e2);
				}
				EventTracker.SendEvent(EventTypeId.kNewOffspring, mDad, sim);
				EventTracker.SendEvent(EventTypeId.kParentAdded, sim, mDad);
			}
			EventTracker.SendEvent(EventTypeId.kChildBornOrAdopted, null, sim);
			if (sim.Household.IsActive && ((mDad != null && !mDad.TraitManager.HasElement(TraitNames.FutureSim)) || mDad == null) && !mMom.TraitManager.HasElement(TraitNames.FutureSim) && sim.TraitManager.HasElement(TraitNames.FutureSim))
			{
				sim.TraitManager.RemoveElement(TraitNames.FutureSim);
			}
		}
		if (miniSimDescription != null)
		{
			simDescription.Household.Destroy();
			simDescription.Household.RemoveTemporary(simDescription);
			simDescription.Dispose(clearInstantiatedBit: true, keepPartnerGenealogy: true);
			miniSimDescription = null;
		}
		if (mMom.Household != null)
		{
			mMom.Household.InvalidateThumbnail();
		}
		switch (numForBirth)
		{
		case 1:
			EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabySingle, mMom.SimDescription));
			if (mDad != null)
			{
				EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabySingle, mDad.SimDescription));
			}
			break;
		case 2:
			EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabyTwins, mMom.SimDescription));
			if (mDad != null)
			{
				EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabyTwins, mDad.SimDescription));
			}
			break;
		case 3:
			EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabyTriplets, mMom.SimDescription));
			if (mDad != null)
			{
				EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kNewBabyTriplets, mDad.SimDescription));
			}
			break;
		}
		return list;
	}

	private List<SimDescription> CreateNewbornsBeforePacking(float bonusMoodPoints, bool bAddToFamily, int householdSimMembers, int householdPetMembers)
	{
		MiniSimDescription miniSimDescription = null;
		SimDescription simDescription;
		if (mDad == null || mDad.HasBeenDestroyed)
		{
			simDescription = SimDescription.Find(DadDescriptionId);
			if (simDescription == null)
			{
				miniSimDescription = MiniSimDescription.Find(DadDescriptionId);
				if (miniSimDescription != null)
				{
					simDescription = miniSimDescription.UnpackSim();
					simDescription.Genealogy.SetSimDescription(simDescription);
				}
			}
		}
		else
		{
			simDescription = mDad.SimDescription;
		}
		float averageMoodForBirth = GetAverageMoodForBirth(simDescription, bonusMoodPoints);
		Random pregoRandom = new Random(mRandomGenSeed);
		int numForBirth = GetNumForBirth(simDescription, pregoRandom, householdSimMembers, householdPetMembers);
		Random gen = new Random(mRandomGenSeed);
		List<SimDescription> list = new List<SimDescription>();
		for (int i = 0; i < numForBirth; i++)
		{
			DetermineGenderOfBaby(gen);
			CASAgeGenderFlags gender = mGender;
			mGender = CASAgeGenderFlags.None;
			SimDescription simDescription2 = Genetics.MakeDescendant(simDescription, mMom.SimDescription, CASAgeGenderFlags.Child, gender, averageMoodForBirth, pregoRandom, interactive: false, updateGenealogy: true, setName: true, mMom.SimDescription.HomeWorld, plantSimBaby: false);
			simDescription2.WasCasCreated = false;
			if (bAddToFamily)
			{
				mMom.Household.Add(simDescription2);
				Sim s = simDescription2.Instantiate(mMom.Position);
				CheckForGhostBaby(s);
			}
			list.Add(simDescription2);
		}
		if (miniSimDescription != null)
		{
			simDescription.Dispose(clearInstantiatedBit: true, keepPartnerGenealogy: true);
		}
		return list;
	}

	protected virtual void PregnancyComplete(List<Sim> newborns, List<Sim> followers)
	{
		if (mMom.IsSelectable)
		{
			Audio.StartObjectSound(mMom.ObjectId, "sting_baby_born", loop: false);
		}
		Tutorialette.TriggerLesson(Lessons.Babies, mMom);
		EventTracker.SendEvent(new PregnancyEvent(EventTypeId.kHadBaby, mMom, mDad, this, newborns));
		if (mDad != null)
		{
			EventTracker.SendEvent(new PregnancyEvent(EventTypeId.kHadBaby, mDad, mMom, this, newborns));
		}
		mMom.RemoveInteractionByType(TakeToHospital.Singleton);
		mMom.BuffManager.RemoveElement(BuffNames.BabyIsComing);
		UnrequestPregnantWalkStyle();
		if (!mMom.SimDescription.IsVampire)
		{
			Motive motive = mMom.Motives.GetMotive(CommodityKind.Hunger);
			if (motive != null)
			{
				motive.PregnantMotiveDecay = false;
			}
		}
		Motive motive2 = mMom.Motives.GetMotive(CommodityKind.Bladder);
		if (motive2 != null)
		{
			motive2.PregnantMotiveDecay = false;
		}
		BuffNames buffNames = BuffNames.ItsABoy;
		switch (newborns.Count)
		{
		case 3:
			buffNames = BuffNames.ItsTriplets;
			break;
		case 2:
			buffNames = BuffNames.ItsTwins;
			break;
		case 1:
			if (newborns[0].SimDescription.Gender == CASAgeGenderFlags.Female)
			{
				buffNames = BuffNames.ItsAGirl;
			}
			break;
		}
		mMom.BuffManager.AddElement(buffNames, Origin.FromNewBaby);
		if (mMom.HasTrait(TraitNames.Dramatic))
		{
			mMom.PlayReaction(ReactionTypes.JoyousCrying, ReactionSpeed.NowOrLater);
		}
		if (mDad != null && !mDad.HasBeenDestroyed && mDad.BuffManager.AddElement(buffNames, Origin.FromNewBaby))
		{
			if (mDad.HasTrait(TraitNames.Dramatic))
			{
				mDad.PlayReaction(ReactionTypes.JoyousCrying, ReactionSpeed.NowOrLater);
			}
			if (mDad.IsSelectable && !mMom.Household.Contains(mDad.SimDescription))
			{
				string titleText = null;
				switch (buffNames)
				{
				case BuffNames.ItsABoy:
					titleText = Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:DadBabyBuffBoy", mDad, mMom, newborns[0]);
					break;
				case BuffNames.ItsAGirl:
					titleText = Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:DadBabyBuffGirl", mDad, mMom, newborns[0]);
					break;
				case BuffNames.ItsTwins:
					titleText = Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:DadBabyBuffTwins", mDad, mMom, newborns[0], newborns[1]);
					break;
				case BuffNames.ItsTriplets:
					titleText = Localization.LocalizeString("Gameplay/ActorSystems/Pregnancy:DadBabyBuffTriplets", mDad, mMom, newborns[0], newborns[1], newborns[2]);
					break;
				}
				StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format, "glb_tns_baby_coming_r2");
			}
		}
		if (followers != null)
		{
			foreach (Sim follower in followers)
			{
				if (follower.SimDescription.ToddlerOrAbove)
				{
					follower.BuffManager.AddElement(buffNames, Origin.FromNewBaby);
				}
			}
		}
		bool flag = !mMom.Household.IsActive;
		foreach (Sim newborn in newborns)
		{
			if (flag)
			{
				newborn.SimDescription.AgingState.AgeUpWithinNDays(kMaxDaysAsNPCBaby);
			}
			newborn.SimDescription.PushAgingEnabledToAgingManager();
		}
		mMom.SimDescription.NullOutPregnancy();
	}

	protected virtual void CheckForGhostBaby(Sim s)
	{
		if (RandomUtil.CoinFlip())
		{
			s.SimDescription.SetDeathStyle(mMomDeathType, s.IsSelectable);
		}
		else
		{
			s.SimDescription.SetDeathStyle(mDadDeathType, s.IsSelectable);
		}
		if (s.SimDescription.DeathStyle != SimDescription.DeathType.None)
		{
			Urnstone.SimToPlayableGhost(s);
		}
		else if ((mMomWasGhostFromPotion || mDadWasGhostFromPotion) && RandomUtil.RandomChance(kChanceForGhostBaby))
		{
			s.SimDescription.SetDeathStyle(SimDescription.DeathType.OldAge, s.IsSelectable);
			Urnstone.SimToPlayableGhost(s);
		}
	}

	protected OccultTypes OccultToInherit()
	{
		OccultTypes occultTypes = (RandomUtil.CoinFlip() ? mMomOccultType : mDadOccultType);
		if (!OccultManager.DoesOccultTransferToOffspring(occultTypes))
		{
			occultTypes = OccultTypes.None;
		}
		if (RandomUtil.RandomChance01(mChanceOfRandomOccultMutation))
		{
			occultTypes = ChooseARandomOccultMutation();
		}
		return occultTypes;
	}

	private float GetAverageMoodForBirth(SimDescription dadDescription, float bonusMoodPoints)
	{
		mMom.MoodManager.MoodChanged -= MoodManager_MoodChanged;
		MoodManager_MoodChanged();
		float num = mPregnancyScore / 4320f;
		if (dadDescription != null)
		{
			num += kPregnancyBookBonusDad * (float)NumPregnancyBooksRead(dadDescription);
		}
		num += kPregnancyBookBonusMom * (float)NumPregnancyBooksRead(mMom.SimDescription);
		num += mDoctorAdviceGivenBonus;
		return num + bonusMoodPoints;
	}

	protected virtual int GetNumForBirth(SimDescription dadDescription, Random pregoRandom, int numSimMembers, int numPetMembers)
	{
		int num = 1;
		if (mMom.TraitManager.HasElement(TraitNames.WishedForLargeFamily))
		{
			mMom.TraitManager.RemoveElement(TraitNames.WishedForLargeFamily);
			num = 3;
		}
		if (dadDescription != null && dadDescription.TraitManager.HasElement(TraitNames.WishedForLargeFamily))
		{
			dadDescription.TraitManager.RemoveElement(TraitNames.WishedForLargeFamily);
			num = 3;
		}
		if (num != 3)
		{
			mMultipleBabiesMultiplier = Math.Min(mMultipleBabiesMultiplier, kMaxBabyMultiplier);
			if (mMom.HasTrait(TraitNames.FertilityTreatment) || (mMom.BuffManager != null && mMom.BuffManager.HasElement(BuffNames.ATwinkleInTheEye)))
			{
				mMultipleBabiesMultiplier *= TraitTuning.kFertilityMultipleBabiesMultiplier;
			}
			if (dadDescription != null && (dadDescription.HasTrait(2665849625804978916uL) || (dadDescription.CreatedSim != null && dadDescription.CreatedSim.BuffManager != null && dadDescription.CreatedSim.BuffManager.HasElement(BuffNames.ATwinkleInTheEye))))
			{
				mMultipleBabiesMultiplier *= TraitTuning.kFertilityMultipleBabiesMultiplier;
			}
			double num2 = pregoRandom.NextDouble();
			if (num2 < (double)(kChanceOfTwins * mMultipleBabiesMultiplier))
			{
				num++;
				if (num2 < (double)(kChanceOfTriplets * mMultipleBabiesMultiplier))
				{
					num++;
				}
			}
		}
		return Household.GetAllowableNumChildren(mMom.SimDescription, num, numSimMembers, numPetMembers);
	}

	public void IncreaseMaleChance()
	{
		mBabySexOffset -= kGenderOffsetPerFoodEaten;
	}

	public void IncreaseFemaleChance()
	{
		mBabySexOffset += kGenderOffsetPerFoodEaten;
	}

	public void StartWatchingKidsTv()
	{
		if (mTvStartTime.Ticks <= 0)
		{
			mTvStartTime = SimClock.CurrentTime();
		}
	}

	public void StopWatchingKidsTv()
	{
		if (mTvStartTime.Ticks != 0)
		{
			if (mStereoStartTime.Ticks == 0)
			{
				float num = SimClock.ElapsedTime(TimeUnit.Hours, mTvStartTime);
				mMultipleBabiesMultiplier += kKidMultiplierPerHour * num;
			}
			else
			{
				mStereoStartTime = UpdateMultiplier(mStereoStartTime, mTvStartTime);
			}
			mTvStartTime.Ticks = 0L;
		}
	}

	public void StartListeningKidsRadio()
	{
		if (mStereoStartTime.Ticks <= 0)
		{
			mStereoStartTime = SimClock.CurrentTime();
		}
	}

	public void StopListeningKidsRadio()
	{
		if (mStereoStartTime.Ticks != 0)
		{
			if (mTvStartTime.Ticks == 0)
			{
				float num = SimClock.ElapsedTime(TimeUnit.Hours, mStereoStartTime);
				mMultipleBabiesMultiplier += kKidMultiplierPerHour * num;
			}
			else
			{
				mTvStartTime = UpdateMultiplier(mTvStartTime, mStereoStartTime);
			}
			mStereoStartTime.Ticks = 0L;
		}
	}

	private DateAndTime UpdateMultiplier(DateAndTime one, DateAndTime two)
	{
		DateAndTime dateAndTime = SimClock.CurrentTime();
		if (one < two)
		{
			UpdateMultiplier(one, two, dateAndTime);
		}
		else
		{
			UpdateMultiplier(two, one, dateAndTime);
		}
		return dateAndTime;
	}

	private void UpdateMultiplier(DateAndTime first, DateAndTime second, DateAndTime currentTime)
	{
		float num = SimClock.ElapsedTime(TimeUnit.Hours, second, currentTime);
		mMultipleBabiesMultiplier += kDoubleKidMultiplierPerHour * num;
		num = SimClock.ElapsedTime(TimeUnit.Hours, first, second);
		mMultipleBabiesMultiplier += kKidMultiplierPerHour * num;
	}

	public void AdviceGiven(float score)
	{
		if (mDoctorAdviceGivenBonus == 0f)
		{
			mDoctorAdviceGivenBonus = score;
		}
	}

	public static int NumPregnancyBooksRead(SimDescription sim)
	{
		int num = 0;
		if (Book.HasBeenRead(sim, "PregnancyEricHW"))
		{
			num++;
		}
		if (Book.HasBeenRead(sim, "MorePregnancyEricHW"))
		{
			num++;
		}
		return num;
	}

	public void TriggerContraction()
	{
		if (mMom.CurrentInteraction == null)
		{
			InteractionInstance entry = HaveContraction.Singleton.CreateInstance(mMom, mMom, new InteractionPriority(InteractionPriorityLevel.High, 10f), isAutonomous: false, cancellableByPlayer: false);
			mMom.InteractionQueue.Add(entry);
		}
	}

	public static void TotallyHideBaby(Sim babyToHide)
	{
		babyToHide.RemoveFromWorld();
		babyToHide.SetHiddenFlags(HiddenFlags.Everything);
		babyToHide.SimRoutingComponent.DisableDynamicFootprint();
		if (babyToHide.DeepSnowEffectManager != null)
		{
			babyToHide.DeepSnowEffectManager.StopAllDeepSnowEffects(fromDispose: true);
		}
	}

	public static void MakeBabyVisible(Sim babyToShow)
	{
		babyToShow.AddToWorld();
		babyToShow.SetHiddenFlags(HiddenFlags.Nothing);
		babyToShow.SimRoutingComponent.EnableDynamicFootprint();
		if (GameUtils.IsInstalled(ProductVersion.EP7) && babyToShow.SimDescription.IsFairy && babyToShow.OccultManager.GetOccultType(OccultTypes.Fairy) is OccultFairy occultFairy)
		{
			occultFairy.GrantWings();
		}
	}

	public static void SetupPickUpBabiesInBasket(Sim actor, BabyBasket basket, InteractionPriority priority, bool autonomous, bool cancellableByPlayer)
	{
		foreach (Sim item in basket.BabiesInBasket)
		{
			PickUpOneBabyFromBasket pickUpOneBabyFromBasket = PickUpOneBabyFromBasket.Singleton.CreateInstance(item, actor, priority, autonomous, cancellableByPlayer) as PickUpOneBabyFromBasket;
			pickUpOneBabyFromBasket.BabyBasket = basket;
			actor.InteractionQueue.PushAsContinuation(pickUpOneBabyFromBasket, mustRun: true);
		}
	}

	public static void RemoveBabyFromBasket(BabyBasket basket, Sim baby)
	{
		if (basket == null)
		{
			return;
		}
		basket.BabiesInBasket.Remove(baby);
		if (baby.Parent == basket)
		{
			baby.UnParent();
			baby.SetPosition(basket.Position);
			baby.SetOpacity(1f, 0f);
			if (basket.BabiesInBasket.Count != 0)
			{
				baby.AttemptToPutInSafeLocation(sendHome: true);
			}
		}
		if (baby.InteractionQueue.GetHeadInteraction() is BabyBasket.InBabyBasket inBabyBasket)
		{
			inBabyBasket.ExitBabyBasket = true;
		}
	}

	public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		writer.WriteUint64(135693885u, DadDescriptionId);
		writer.WriteInt32(3460014452u, mHourOfPregnancy);
		writer.WriteInt32(4121293880u, mRandomGenSeed);
		writer.WriteUint32(1698257125u, (uint)mGender);
		writer.WriteInt32(3902431126u, mCurrentMoodScore);
		writer.WriteFloat(443007300u, mPregnancyScore);
		writer.WriteFloat(1441136827u, mMultipleBabiesMultiplier);
		writer.WriteFloat(3113218670u, mDoctorAdviceGivenBonus);
		writer.WriteFloat(2232804155u, mBabySexOffset);
		writer.WriteUint32(2512478639u, (uint)mMomDeathType);
		writer.WriteUint32(3023325293u, (uint)mDadDeathType);
		writer.WriteUint64(153574787u, (ulong)mForcedTrait);
		writer.WriteBool(220677059u, mMomWasGhostFromPotion);
		writer.WriteBool(27352449u, mDadWasGhostFromPotion);
		writer.WriteFloat(406505928u, mChanceOfRandomOccultMutation);
		return true;
	}

	public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		reader.ReadUint64(135693885u, out DadDescriptionId, 0uL);
		reader.ReadInt32(3460014452u, out mHourOfPregnancy, 0);
		reader.ReadInt32(4121293880u, out mRandomGenSeed, 0);
		uint value = 0u;
		reader.ReadUint32(1698257125u, out value, 0u);
		if (!Enum.IsDefined(typeof(CASAgeGenderFlags), value))
		{
			return false;
		}
		mGender = (CASAgeGenderFlags)value;
		reader.ReadInt32(3902431126u, out mCurrentMoodScore, 0);
		reader.ReadFloat(443007300u, out mPregnancyScore, 0f);
		reader.ReadFloat(1441136827u, out mMultipleBabiesMultiplier, 1f);
		reader.ReadFloat(3113218670u, out mDoctorAdviceGivenBonus, 0f);
		reader.ReadFloat(2232804155u, out mBabySexOffset, 0f);
		GetDeathType(reader, 3023325293u, ref mDadDeathType);
		GetDeathType(reader, 2512478639u, ref mMomDeathType);
		GetForcedTrait(reader, 153574787u, ref mForcedTrait);
		reader.ReadBool(220677059u, out mMomWasGhostFromPotion, defaultValue: false);
		reader.ReadBool(27352449u, out mDadWasGhostFromPotion, defaultValue: false);
		reader.ReadFloat(406505928u, out mChanceOfRandomOccultMutation, 0f);
		return true;
	}

	private void GetDeathType(IPropertyStreamReader reader, uint hashCode, ref SimDescription.DeathType deathType)
	{
		reader.ReadUint32(hashCode, out var value, 0u);
		if (Enum.IsDefined(typeof(SimDescription.DeathType), value))
		{
			deathType = (SimDescription.DeathType)value;
		}
		else
		{
			deathType = SimDescription.DeathType.None;
		}
	}

	private void GetForcedTrait(IPropertyStreamReader reader, uint hashCode, ref TraitNames forcedTrait)
	{
		reader.ReadUint64(hashCode, out var value, 0uL);
		if (value != 0)
		{
			forcedTrait = (TraitNames)value;
			if (!TraitManager.sTraitEnumValues.IsDefined(forcedTrait))
			{
				forcedTrait = TraitNames.Unknown;
			}
		}
	}

	public virtual void ClearPregnancyData()
	{
		if (mContractionBroadcast != null)
		{
			mContractionBroadcast.Dispose();
		}
		if (mMom == null)
		{
			return;
		}
		mMom.RemoveAlarm(PreggersAlarm);
		mMom.RemoveAlarm(mContractionsAlarm);
		mMom.SimDescription.SetPregnancy(0f);
		mMom.RemoveInteractionByType(TakeToHospital.Singleton);
		UnrequestPregnantWalkStyle();
		if (!mMom.HasBeenDestroyed)
		{
			mMom.BuffManager.RemoveElement(BuffNames.BabyIsComing);
			if (!mMom.SimDescription.IsVampire)
			{
				Motive motive = mMom.Motives.GetMotive(CommodityKind.Hunger);
				if (motive != null)
				{
					motive.PregnantMotiveDecay = false;
				}
			}
			Motive motive2 = mMom.Motives.GetMotive(CommodityKind.Bladder);
			if (motive2 != null)
			{
				motive2.PregnantMotiveDecay = false;
			}
		}
		mMom.SimDescription.NullOutPregnancy();
	}

	public virtual void SetHourOfPregnancy(int hour)
	{
		if (hour >= 0 && hour < kHoursOfPregnancy)
		{
			mHourOfPregnancy = hour;
		}
	}

	public BabyCustomizeData GetCustimizeBabyData()
	{
		return mBabyCustomizeData;
	}

	public CASAgeGenderFlags GetCustomizedBabyGender()
	{
		return mBabyCustomizeData.Gender;
	}

	public void GetCustomizedBabyHairColor(ref Color[] hairColor)
	{
		for (int i = 0; i < hairColor.Length; i++)
		{
			ref Color reference = ref hairColor[i];
			reference = mBabyCustomizeData.HairColor[i];
		}
	}

	public CASPartPreset GetCustomizedBabyEyeColorPartPreset()
	{
		return mBabyCustomizeData.EyeColorPreset;
	}

	public List<ITraitEntryInfo> GetCustomizedBabyTraits()
	{
		if (mBabyCustomizeData.CurrentTraits == null)
		{
			mBabyCustomizeData.CurrentTraits = new List<ITraitEntryInfo>();
		}
		return mBabyCustomizeData.CurrentTraits;
	}

	public void SetCustomizedBabydata(BabyCustomizeData babyCustomizeData)
	{
		if (mBabyCustomizeData.IsBabyCustomized)
		{
			if (babyCustomizeData.Gender != CASAgeGenderFlags.None)
			{
				mBabyCustomizeData.Gender = babyCustomizeData.Gender;
			}
			if (babyCustomizeData.EyeColorPreset != null)
			{
				mBabyCustomizeData.EyeColorPreset = babyCustomizeData.EyeColorPreset;
			}
			if (babyCustomizeData.HairColor != null)
			{
				mBabyCustomizeData.HairColor = babyCustomizeData.HairColor;
			}
			if (babyCustomizeData.CurrentTraits != null)
			{
				mBabyCustomizeData.CurrentTraits = babyCustomizeData.CurrentTraits;
			}
		}
		else
		{
			_ = babyCustomizeData.Gender;
			_ = babyCustomizeData.EyeColorPreset;
			_ = babyCustomizeData.HairColor;
			_ = babyCustomizeData.CurrentTraits;
			mBabyCustomizeData = babyCustomizeData;
		}
	}

	public void SetCustomizedBabyGender(CASAgeGenderFlags gender)
	{
		mBabyCustomizeData.Gender = gender;
	}

	public void SetCutomizedBabyEyeColorPart(CASPartPreset eyeColorPartPreset)
	{
		mBabyCustomizeData.EyeColorPreset = eyeColorPartPreset;
	}

	public void SetCustomizedBabyHairColor(Color[] hairColor)
	{
		for (int i = 0; i < 4; i++)
		{
			ref Color reference = ref mBabyCustomizeData.HairColor[i];
			reference = hairColor[i];
		}
	}

	public void SetCustomizedBabyTraits(List<ITraitEntryInfo> currentTraits)
	{
		if (mBabyCustomizeData.CurrentTraits == null)
		{
			mBabyCustomizeData.CurrentTraits = new List<ITraitEntryInfo>();
		}
		else
		{
			mBabyCustomizeData.CurrentTraits.Clear();
		}
		foreach (Trait currentTrait in currentTraits)
		{
			mBabyCustomizeData.CurrentTraits.Add(currentTrait);
		}
	}

	public bool IsBabyCustomized()
	{
		return mBabyCustomizeData.IsBabyCustomized;
	}

	public static bool CanTryForBaby(Sim a, Sim target, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (GameUtils.IsUniversityWorld())
		{
			return false;
		}
		if (a.SimDescription.Gender != target.SimDescription.Gender && a.CanGetRomantic(target, tryingToWooHoo: true) && !(a.Service is GrimReaper) && !(target.Service is GrimReaper) && !a.SimDescription.IsMummy && !target.SimDescription.IsMummy && !a.SimDescription.IsRobot && !target.SimDescription.IsRobot)
		{
			if (a.SimDescription.IsGenie)
			{
				OccultGenie occultGenie = a.SimDescription.OccultManager.GetOccultType(OccultTypes.Genie) as OccultGenie;
				if (occultGenie.IsTiedToLamp)
				{
					return false;
				}
			}
			if (target.SimDescription.IsGenie)
			{
				OccultGenie occultGenie2 = target.SimDescription.OccultManager.GetOccultType(OccultTypes.Genie) as OccultGenie;
				if (occultGenie2.IsTiedToLamp)
				{
					return false;
				}
			}
			if (CanGetPreggers(a, ref greyedOutTooltipCallback) || CanGetPreggers(target, ref greyedOutTooltipCallback))
			{
				return true;
			}
		}
		return false;
	}

	private static bool CanGetPreggers(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		SimDescription simDescription = sim.SimDescription;
		if (simDescription.IsFemale)
		{
			if (sim.IsHuman)
			{
				if (simDescription.Age == CASAgeGenderFlags.Elder || sim.BuffManager.HasElement(BuffNames.Pregnant))
				{
					return false;
				}
			}
			else if (sim.BuffManager.HasElement(BuffNames.PregnantPet))
			{
				return false;
			}
			if (sim.BuffManager.HasTransformBuff())
			{
				return false;
			}
			if (sim.Household.IsTouristHousehold)
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
				if (miniSimDescription == null || !Household.CanSpeciesGetAddedToHousehold(simDescription.Species, miniSimDescription.NumSimMemberIncludingPregnant, miniSimDescription.NumPetMemberIncludingPregnant))
				{
					greyedOutTooltipCallback = () => Localization.LocalizeString("Gameplay/Actors/Sim/TryForBaby:TooManySims", sim);
					return false;
				}
			}
			else if (sim.LotHome == null || !sim.Household.CanAddSpeciesToHousehold(simDescription.Species, 1, includePregnancyInCount: true))
			{
				greyedOutTooltipCallback = () => sim.Household.IsAlienHousehold ? Localization.LocalizeString("Gameplay/Actors/Sim/TryForBaby:AlienNPCs", sim) : Localization.LocalizeString("Gameplay/Actors/Sim/TryForBaby:TooManySims", sim);
				return false;
			}
			return true;
		}
		return false;
	}

	public static bool ShouldImpregnate(Sim simA, Sim simB, float baseChance)
	{
		if (GameUtils.IsUniversityWorld())
		{
			return false;
		}
		if (simA.SimDescription.IsEP11Bot || simB.SimDescription.IsEP11Bot)
		{
			return false;
		}
		if ((simA.SimDescription.Gender == CASAgeGenderFlags.Female && (simA.SimDescription.IsDueToAgeUp() || simA.BuffManager.HasElement(BuffNames.VampireBite))) || (simB.SimDescription.Gender == CASAgeGenderFlags.Female && (simB.SimDescription.IsDueToAgeUp() || simB.BuffManager.HasElement(BuffNames.VampireBite))) || simA.SimDescription.IsPregnant || simB.SimDescription.IsPregnant)
		{
			return false;
		}
		float num = baseChance;
		if (simA.TraitManager.HasElement(TraitNames.FertilityTreatment) || (simA.BuffManager != null && simA.BuffManager.HasElement(BuffNames.ATwinkleInTheEye)))
		{
			num += TraitTuning.kFertilityBabyMakingChanceIncrease;
		}
		if (simB.TraitManager.HasElement(TraitNames.FertilityTreatment) || (simB.BuffManager != null && simB.BuffManager.HasElement(BuffNames.ATwinkleInTheEye)))
		{
			num += TraitTuning.kFertilityBabyMakingChanceIncrease;
		}
		if (simA.TraitManager.HasElement(TraitNames.WishedForLargeFamily))
		{
			num = 100f;
			simA.BuffManager.RemoveElement(BuffNames.WishForLargeFamily);
		}
		if (simB.TraitManager.HasElement(TraitNames.WishedForLargeFamily))
		{
			num = 100f;
			simB.BuffManager.RemoveElement(BuffNames.WishForLargeFamily);
		}
		if (simA.BuffManager != null && simA.BuffManager.HasElement(BuffNames.MagicInTheAir))
		{
			num += BuffMagicInTheAir.kBabyMakingChanceIncrease * 100f;
		}
		if (simB.BuffManager != null && simB.BuffManager.HasElement(BuffNames.MagicInTheAir))
		{
			num += BuffMagicInTheAir.kBabyMakingChanceIncrease * 100f;
		}
		if (SimClock.IsNightTime() && SimClock.IsFullMoon())
		{
			num += kFullMoonImprovedBabyChance * 100f;
		}
		if ((simA.BuffManager != null && simA.BuffManager.HasTransformBuff()) || (simB.BuffManager != null && simB.BuffManager.HasTransformBuff()))
		{
			return false;
		}
		return RandomUtil.RandomChance(num);
	}

	public static bool ShouldImpregnatePet(Sim simA, Sim simB, float baseChance)
	{
		SimDescription simDescription = simA.SimDescription;
		SimDescription simDescription2 = simB.SimDescription;
		if ((!simDescription.IsADogSpecies || !simDescription2.IsADogSpecies) && simDescription.Species != simDescription2.Species)
		{
			return false;
		}
		if (simDescription.Gender == simDescription2.Gender)
		{
			return false;
		}
		if (!simDescription.AdultOrAbove || !simDescription2.AdultOrAbove)
		{
			return false;
		}
		if (simDescription.Gender == CASAgeGenderFlags.Female && simDescription.IsDueToAgeUp())
		{
			return false;
		}
		if (simDescription2.Gender == CASAgeGenderFlags.Female && simDescription2.IsDueToAgeUp())
		{
			return false;
		}
		if (simDescription.IsPregnant || simDescription2.IsPregnant)
		{
			return false;
		}
		float num = baseChance;
		if (simA.TraitManager.HasElement(TraitNames.FertilityTreatmentPet))
		{
			num += TraitTuning.kFertilityLitterMakingChanceIncrease;
		}
		if (simB.TraitManager.HasElement(TraitNames.FertilityTreatmentPet))
		{
			num += TraitTuning.kFertilityLitterMakingChanceIncrease;
		}
		return RandomUtil.RandomChance(num);
	}

	private void TryToGiveLeave()
	{
		Occupation occupation = mMom.CareerManager.Occupation;
		if (occupation == null)
		{
			return;
		}
		int num = Math.Max(0, kPregnantDaysOff - occupation.PaidDaysOff);
		if (num > 0)
		{
			string message = "";
			if (num == 1)
			{
				message = Localization.LocalizeString(mMom.IsFemale, "Gameplay/ActorSystems/Pregnancy:MomDaysOffSingular", mMom, num);
			}
			else if (num > 1)
			{
				message = Localization.LocalizeString(mMom.IsFemale, "Gameplay/ActorSystems/Pregnancy:MomDaysOff", mMom, num);
			}
			mMom.ShowTNSIfSelectable(message, StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid);
			occupation.TakePaidTimeOff(num);
		}
	}

	public void CreateBabyBeforePacking()
	{
		if (GameUtils.IsOnVacation() || GameUtils.IsUniversityWorld())
		{
			if (mMom.Household != null)
			{
				int simCount = 0;
				int petCount = 0;
				mMom.Household.GetNumberOfSimsAndPets(includePregnancyInCount: true, out simCount, out petCount);
				List<SimDescription> list = CreateNewbornsBeforePacking(0f, bAddToFamily: true, simCount, petCount);
				foreach (SimDescription item in list)
				{
					MiniSimDescription.AddMiniSim(item);
				}
				mMom.Household.InvalidateThumbnail();
				List<SimDescription> allSimDescriptions = mMom.Household.AllSimDescriptions;
				foreach (SimDescription item2 in allSimDescriptions)
				{
					MiniSimDescription.Find(item2.SimDescriptionId)?.UpdateHouseholdMembers(allSimDescriptions);
				}
				Simulator.Sleep(0u);
			}
		}
		else
		{
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(mMom.SimDescription.SimDescriptionId);
			if (miniSimDescription != null)
			{
				int householdSimMembers = 1;
				int householdPetMembers = 0;
				List<ulong> list2 = new List<ulong>();
				if (miniSimDescription.HouseholdMembers != null)
				{
					householdSimMembers = miniSimDescription.NumSimMemberIncludingPregnant;
					householdPetMembers = miniSimDescription.NumPetMemberIncludingPregnant;
					list2.AddRange(miniSimDescription.HouseholdMembers);
				}
				else
				{
					list2.Add(miniSimDescription.SimDescriptionId);
				}
				List<SimDescription> list3 = CreateNewbornsBeforePacking(0f, bAddToFamily: false, householdSimMembers, householdPetMembers);
				while (list3.Count > 0)
				{
					SimDescription simDescription = list3[0];
					MiniSimDescription.AddMiniSim(simDescription);
					MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(simDescription.SimDescriptionId);
					miniSimDescription2.mMotherDescId = miniSimDescription.SimDescriptionId;
					list2.Add(simDescription.SimDescriptionId);
					list3.RemoveAt(0);
					simDescription.Dispose();
				}
				foreach (ulong item3 in list2)
				{
					MiniSimDescription.Find(item3)?.UpdateHouseholdMembers(list2);
				}
			}
		}
		mMom.SimDescription.ClearPregnancyData();
		if (!mMom.HasBeenDestroyed)
		{
			mMom.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
		}
	}
}
