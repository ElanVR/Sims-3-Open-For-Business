using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.HobbiesSkills;

public class StylingStation : GameObject, IStylingStation, IRoleGiverOneNpcPerLot, IRoleGiver, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public abstract class MakeoverHalf : Interaction<Sim, StylingStation>
	{
		public bool ShouldPushOtherHalf;

		public Styling.OnMakeoverCompletedCallback OnMakeoverCompleted;

		protected abstract Sim OtherSim { set; }

		protected bool PushOtherHalf(InteractionDefinition defToPush, Sim stylee, Sim styler, Styling.OnMakeoverCompletedCallback callback)
		{
			if (!SafeToSync())
			{
				return false;
			}
			AcquireStateMachine("StylingStation");
			mCurrentStateMachine.SetActor("x", stylee);
			mCurrentStateMachine.SetActor("y", styler);
			mCurrentStateMachine.SetActor("stylistStation", Target);
			EnterState("x", "Enter");
			EnterState("y", "Enter Stylist");
			Sim sim = ((Actor == styler) ? stylee : styler);
			MakeoverHalf makeoverHalf = defToPush.CreateInstance(Target, sim, GetPriority(), Autonomous, CancellableByPlayer) as MakeoverHalf;
			makeoverHalf.LinkedInteractionInstance = this;
			makeoverHalf.mCurrentStateMachine = mCurrentStateMachine;
			makeoverHalf.OtherSim = Actor;
			makeoverHalf.OnMakeoverCompleted = callback;
			if (sim.InteractionQueue == null || !sim.InteractionQueue.Add(makeoverHalf))
			{
				return false;
			}
			return true;
		}
	}

	public class GetMakeover : MakeoverHalf, ICanSatisfyMakeoverJob
	{
		private sealed class Definition : InteractionDefinition<Sim, StylingStation, GetMakeover>
		{
			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.BuffManager.HasElement(BuffNames.EmbarrassedClothesHidden) || a.CurrentOutfitCategory == OutfitCategories.SkinnyDippingTowel)
				{
					return false;
				}
				return true;
			}
		}

		private const uint kCustomerThoughtBalloonEventId = 31338u;

		private const uint kStylerThoughtBalloonEventId = 31337u;

		public Sim Styler;

		private bool mTookSemaphore;

		private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override Sim OtherSim
		{
			set
			{
				Styler = value;
			}
		}

		protected override bool Run()
		{
			bool flag = false;
			if (Styler == null)
			{
				return false;
			}
			if (Actor.LotCurrent != Styler.LotCurrent && !RouteActorToTargetLot())
			{
				return false;
			}
			if (ShouldPushOtherHalf && !PushOtherHalf(GiveMakeover.Singleton, Actor, Styler, null))
			{
				return false;
			}
			if (!Actor.RouteToSlot(Target, kPlatformRoutingSlot))
			{
				return false;
			}
			if (!Styling.CanSimReceiveMakeover(Actor, Styler, Autonomous))
			{
				return false;
			}
			if (Target.UseCount > 1)
			{
				return false;
			}
			if (Target.UseCount == 1)
			{
				if (!Target.IsActorUsingMe(Styler))
				{
					return false;
				}
				if (Styler.InteractionQueue.GetHeadInteraction() != LinkedInteractionInstance)
				{
					return false;
				}
			}
			StandardEntry();
			Styling.PreMakeover(Actor, Styler);
			AddSynchronousOneShotScriptEventHandler(900u, SnapSimToPlatform);
			AddSynchronousOneShotScriptEventHandler(901u, SnapSimToGround);
			Animate("x", "Get On Platform");
			Actor.LoopIdle();
			if (!StartSync(shouldBeMaster: true))
			{
				Animate("x", "Get Off Platform");
				Animate("x", "Exit");
				StandardExit(removeFromUseList: true, validateUseList: false);
				return false;
			}
			BeginCommodityUpdates();
			AddPersistentScriptEventHandler(31338u, DisplayThoughtBalloon);
			AddPersistentScriptEventHandler(31337u, DisplayThoughtBalloon);
			bool flag2 = false;
			int num = 0;
			do
			{
				num++;
				flag2 = false;
				AnimateJoinSims("Customer and Stylist Loop");
				float duration = ((Styler.IsNPC && Actor.IsNPC) ? kNPCMakeoverDurationInMinutes : kMakeoverDurationInMinutes);
				flag = DoTimedLoop(duration);
				AnimateNoYield("y", "Stylist Idle");
				GiveMakeover giveMakeover = LinkedInteractionInstance as GiveMakeover;
				giveMakeover.DoStylistIdle = true;
				if (!flag)
				{
					continue;
				}
				bool flag3 = giveMakeover.SimInCAS != null;
				Styling.MakeoverOutcome makeoverOutcome = Styling.GetMakeoverOutcome(Actor, Styler, flag3);
				bool flag4 = makeoverOutcome == Styling.MakeoverOutcome.EpicFailure;
				if (!flag3)
				{
					Sim.SwitchOutfitHelper switchOutfitHelper = null;
					Styling.LoadMakeoverOutfitForClothesSpin(Actor, flag4, Autonomous, ref switchOutfitHelper);
					mSwitchOutfitHelper = switchOutfitHelper;
				}
				else if (flag4)
				{
					Styling.LoadMakeoverEpicFailureOutfitForCasOverride(Actor);
				}
				Animate("x", "Gussy Anims Done");
				if (!flag3 && mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Wait(idleIfNecessary: true);
					mSwitchOutfitHelper.AddScriptEventHandler(this);
				}
				if (flag3)
				{
					bool tookSemaphore = mTookSemaphore;
					flag3 = Styling.DisplayCAS(giveMakeover.SimInCAS, Styler, ref tookSemaphore, flag4);
					mTookSemaphore = tookSemaphore;
					ReleaseSemaphore();
					flag = CASChangeReporter.Instance.GetPropertyChanged(CASChangeReporter.ChangeFlags.Any);
				}
				if (flag)
				{
					float[] reactionWeightsBonus = (Target.UpgradableComponent.LookGoodMirrors ? kUpgradeReactionWeightsBonus : null);
					SkillLevel customerReactionType = Styling.GetCustomerReactionType(Actor, Styler, makeoverOutcome, num >= 2, reactionWeightsBonus);
					SetParameter("doClothesSpin", !flag3);
					SetParameter("customerReactionType", customerReactionType);
					Animate("x", "Customer Reaction");
					Styling.PostMakeover(Actor, Styler, makeoverOutcome, intentionallyEpicFailure: false, customerReactionType, flag3, flag3, OnMakeoverCompleted);
					SkillLevel stylerReactionType = Styling.GetStylerReactionType(customerReactionType);
					SetParameter("stylistReactionType", stylerReactionType);
					AnimateNoYield("y", "Stylist Reaction");
					(LinkedInteractionInstance as GiveMakeover).DoStylistIdle = true;
					Actor.LoopIdle();
					if (Actor.IsNPC && Styler.IsNPC && customerReactionType == SkillLevel.poor && num <= 1 && Actor.HasNoExitReason())
					{
						flag2 = true;
					}
				}
				else
				{
					(LinkedInteractionInstance as GiveMakeover).MakeoverCancelled = true;
				}
			}
			while (flag2);
			Animate("x", "Get Off Platform");
			AnimateNoYield("y", "Exit Stylist");
			Animate("x", "Exit");
			FinishLinkedInteraction(isMaster: true);
			EndCommodityUpdates(flag);
			StandardExit(removeFromUseList: true, validateUseList: false);
			WaitForSyncComplete();
			return flag;
		}

		public override void Cleanup()
		{
			if (mSwitchOutfitHelper != null)
			{
				mSwitchOutfitHelper.Dispose();
				mSwitchOutfitHelper = null;
			}
			ReleaseSemaphore();
			base.Cleanup();
		}

		private bool RouteActorToTargetLot()
		{
			InteractionDefinition interactionDefinition = (Styler.LotCurrent.IsCommunityLot ? VisitCommunityLot.Singleton : GoToLot.Singleton);
			InteractionInstance interactionInstance = interactionDefinition.CreateInstance(Styler.LotCurrent, Actor, GetPriority(), Autonomous, cancellableByPlayer: true);
			return interactionInstance.RunInteraction();
		}

		private void ReleaseSemaphore()
		{
			if (mTookSemaphore || GameStates.IsGameShuttingDown)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
				mTookSemaphore = false;
			}
		}

		private void SnapSimToPlatform(StateMachineClient sender, IEvent evt)
		{
			Actor.StartDefaultPose();
			Actor.SnapToSlot(Target, kPlatformContainmentSlot);
		}

		private void SnapSimToGround(StateMachineClient sender, IEvent evt)
		{
			Actor.SnapToSlot(Target, kPlatformRoutingSlot);
		}

		private void DisplayThoughtBalloon(StateMachineClient sender, IEvent evt)
		{
			Sim sim = null;
			switch (evt.EventId)
			{
			case 31338u:
				sim = Actor;
				break;
			case 31337u:
				sim = Styler;
				break;
			}
			if (sim != null)
			{
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("Makeover", sim);
				balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
				sim.ThoughtBalloonManager.ShowBalloon(balloonData);
			}
		}
	}

	private class GiveMakeover : MakeoverHalf
	{
		private sealed class Definition : InteractionDefinition<Sim, StylingStation, GiveMakeover>
		{
			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public Sim Stylee;

		public bool DoStylistIdle;

		public Sim SimInCAS;

		public bool MakeoverCancelled;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override Sim OtherSim
		{
			set
			{
				Stylee = value;
			}
		}

		protected override bool Run()
		{
			bool flag = false;
			if (Stylee == null)
			{
				return false;
			}
			if (ShouldPushOtherHalf && !PushOtherHalf(GetMakeover.Singleton, Stylee, Actor, OnMakeoverCompleted))
			{
				return false;
			}
			if (!Actor.RouteToSlotList(Target, kStylistRoutingSlots, out var slotIndex))
			{
				return false;
			}
			SetParameter("stylistOnLeftSide", slotIndex == (int)kStylistRoutingSlots[0]);
			StandardEntry();
			Actor.LoopIdle();
			if (!StartSync(shouldBeMaster: false))
			{
				StandardExit(removeFromUseList: true, validateUseList: false);
				return false;
			}
			BeginCommodityUpdates();
			DoLoop(ExitReason.Default, StylistLoop, mCurrentStateMachine);
			flag = Actor.HasExitReason(ExitReason.Finished) && !MakeoverCancelled;
			FinishLinkedInteraction(isMaster: false);
			if (flag)
			{
				Actor.SkillManager.AddElement(SkillNames.Styling);
			}
			EndCommodityUpdates(flag);
			StandardExit(removeFromUseList: true, validateUseList: false);
			WaitForSyncComplete();
			return flag;
		}

		private void StylistLoop(StateMachineClient smc, LoopData loopData)
		{
			if (DoStylistIdle)
			{
				Actor.LoopIdle();
				DoStylistIdle = false;
			}
		}
	}

	private sealed class GetMakeoverFromSim : Interaction<Sim, StylingStation>
	{
		public sealed class Definition : InteractionDefinition<Sim, StylingStation, GetMakeoverFromSim>
		{
			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!Styling.CanSimReceiveMakeover(a, null, isAutonomous, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return GetValidStylers(a, target.LotCurrent, isAutonomous).Count > 0;
			}

			public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
			{
				listObjs = null;
				headers = null;
				NumSelectableRows = 1;
				List<Sim> validStylers = GetValidStylers(parameters.Actor as Sim, parameters.Target.LotCurrent, isAutonomous: false);
				if (validStylers.Count > 0)
				{
					PopulateSimPicker(ref parameters, out listObjs, out headers, validStylers, includeActor: false);
				}
			}

			public static List<Sim> GetValidStylers(Sim stylee, Lot lot, bool isAutonomous)
			{
				List<Sim> list = new List<Sim>();
				IEnumerable<Sim> sims = lot.GetSims();
				Sim onDutyNpcStylistOnLot = Styling.StylistRole.GetOnDutyNpcStylistOnLot(lot);
				foreach (Sim item in sims)
				{
					if (!item.SimDescription.ChildOrBelow && !item.SimDescription.IsRobot && item != stylee && item != onDutyNpcStylistOnLot && (!isAutonomous || item.SimDescription == null || ((item.SimDescription.AssignedRole == null || !item.SimDescription.AssignedRole.IsActive) && !item.SimDescription.IsServicePerson)) && (!isAutonomous || item != PlumbBob.SelectedActor || item.LotCurrent.CommercialLotSubType != CommercialLotSubType.kEP2_Salon || !(item.Occupation is Stylist)) && (!isAutonomous || !Styling.ShouldDoRelationshipCheck(stylee, item) || Styling.IsRelationshipHighEnough(stylee, item)) && (!isAutonomous || !item.IsSelectable || AutonomyRestrictions.GetLevel() > AutonomyLevel.One))
					{
						list.Add(item);
					}
				}
				return list;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private Sim GetStyler()
		{
			Sim result = null;
			if (!Autonomous)
			{
				result = GetSelectedObject() as Sim;
			}
			else
			{
				List<Sim> validStylers = Definition.GetValidStylers(Actor, Target.LotCurrent, Autonomous);
				if (validStylers.Count > 0)
				{
					int index = RandomUtil.GetInt(validStylers.Count - 1);
					result = validStylers[index];
				}
			}
			return result;
		}

		protected override bool Run()
		{
			Sim styler = GetStyler();
			if (styler == null)
			{
				return false;
			}
			GetMakeover getMakeover = GetMakeover.Singleton.CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as GetMakeover;
			getMakeover.Styler = styler;
			getMakeover.ShouldPushOtherHalf = true;
			return Actor.InteractionQueue.PushAsContinuation(getMakeover, mustRun: true);
		}
	}

	public sealed class GetMakeoverFromStylist : Interaction<Sim, StylingStation>
	{
		public sealed class Definition : InteractionDefinition<Sim, StylingStation, GetMakeoverFromStylist>
		{
			protected override string GetInteractionName(Sim actor, StylingStation target, InteractionObjectPair iop)
			{
				return GetStylistMakeoverLocalizedPieMenuName(actor);
			}

			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.LotCurrent.CommercialLotSubType != CommercialLotSubType.kEP2_Salon)
				{
					return false;
				}
				Sim onDutyNpcStylistOnLot = Styling.StylistRole.GetOnDutyNpcStylistOnLot(target.LotCurrent);
				if (onDutyNpcStylistOnLot == null)
				{
					return false;
				}
				if (!Styling.CanSimReceiveMakeover(a, onDutyNpcStylistOnLot, isAutonomous, ref greyedOutTooltipCallback))
				{
					return false;
				}
				if (a.FamilyFunds < kNpcStylistMakeoverCost)
				{
					greyedOutTooltipCallback = LocalizedInsufficientFundsText;
					return false;
				}
				return true;
			}

			public static string LocalizedInsufficientFundsText()
			{
				return Localization.LocalizeString("Ui/Feedback/BuildBuy/Errors:CantAfford");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Sim onDutyNpcStylistOnLot = Styling.StylistRole.GetOnDutyNpcStylistOnLot(Target.LotCurrent);
			if (onDutyNpcStylistOnLot == null)
			{
				return false;
			}
			return Target.PushStylistMakeover(Actor, onDutyNpcStylistOnLot, GetPriority(), Autonomous, CancellableByPlayer);
		}
	}

	private sealed class OfferMakeoverTo : Interaction<Sim, StylingStation>
	{
		private sealed class Definition : InteractionDefinition<Sim, StylingStation, OfferMakeoverTo>
		{
			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.LotCurrent.LotType != LotType.Residential && !(a.Occupation is Stylist))
				{
					return false;
				}
				if (GetValidStylees(a, target.LotCurrent, isAutonomous).Count <= 0)
				{
					return false;
				}
				return true;
			}

			public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
			{
				listObjs = null;
				headers = null;
				NumSelectableRows = 1;
				List<Sim> validStylees = GetValidStylees(parameters.Actor as Sim, parameters.Target.LotCurrent, parameters.Autonomous);
				if (validStylees.Count > 0)
				{
					PopulateSimPicker(ref parameters, out listObjs, out headers, validStylees, includeActor: false);
				}
			}

			private List<Sim> GetValidStylees(Sim actor, Lot lot, bool isAutonomous)
			{
				List<Sim> list = new List<Sim>();
				IEnumerable<Sim> sims = lot.GetSims();
				foreach (Sim item in sims)
				{
					if (item != actor && Styling.CanSimReceiveMakeover(item, actor, isAutonomous))
					{
						list.Add(item);
					}
				}
				return list;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!(GetSelectedObject() is Sim sim))
			{
				return false;
			}
			GiveMakeover giveMakeover = GiveMakeover.Singleton.CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as GiveMakeover;
			giveMakeover.Stylee = sim;
			giveMakeover.SimInCAS = sim;
			giveMakeover.ShouldPushOtherHalf = true;
			giveMakeover.OnMakeoverCompleted = OnOfferMakeoverCompleted;
			return Actor.InteractionQueue.PushAsContinuation(giveMakeover, mustRun: true);
		}

		private void OnOfferMakeoverCompleted(Sim stylee, Sim styler, SkillLevel styleeReactionType, Styling.MakeoverOutcome makeoverOutcome, out float relationshipChange, out bool showedJobIncompleteTns)
		{
			Styling.OnMakeoverCompletedByUserDirectedStyler(stylee, styler, styleeReactionType, makeoverOutcome, out relationshipChange, out showedJobIncompleteTns);
		}
	}

	private sealed class GetNpcStylistMakeover : Interaction<Sim, Sim>
	{
		private sealed class Definition : InteractionDefinition<Sim, Sim, GetNpcStylistMakeover>
		{
			protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
			{
				return GetStylistMakeoverLocalizedPieMenuName(actor);
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.LotCurrent.CommercialLotSubType != CommercialLotSubType.kEP2_Salon)
				{
					return false;
				}
				if (a == target)
				{
					return false;
				}
				if (Styling.StylistRole.GetOnDutyNpcStylistOnLot(target.LotCurrent) != target)
				{
					return false;
				}
				if (!Styling.CanSimReceiveMakeover(a, target, isAutonomous, ref greyedOutTooltipCallback))
				{
					return false;
				}
				if (a.FamilyFunds < kNpcStylistMakeoverCost)
				{
					greyedOutTooltipCallback = GetMakeoverFromStylist.Definition.LocalizedInsufficientFundsText;
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			StylingStation[] objects = Queries.GetObjects<StylingStation>(Target.LotCurrent);
			if (objects.Length <= 0)
			{
				return false;
			}
			StylingStation closestObject = GlobalFunctions.GetClosestObject(objects, Target);
			return closestObject.PushStylistMakeover(Actor, Target, GetPriority(), Autonomous, CancellableByPlayer);
		}
	}

	private sealed class MakeoverSelf : Interaction<Sim, StylingStation>
	{
		private sealed class Definition : InteractionDefinition<Sim, StylingStation, MakeoverSelf>
		{
			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!Styling.CanSimReceiveMakeover(a, null, isAutonomous, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return true;
			}
		}

		private bool mTookSemaphore;

		private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToSlotAndCheckInUse(Target, kPlatformRoutingSlot))
			{
				return false;
			}
			StandardEntry();
			Styling.PreMakeover(Actor, Actor);
			EnterStateMachine("StylingStation", "Enter", "x", "stylistStation");
			AddSynchronousOneShotScriptEventHandler(900u, SnapSimToPlatform);
			AddSynchronousOneShotScriptEventHandler(901u, SnapSimToGround);
			AnimateSim("Get On Platform");
			if (Actor.HasExitReason())
			{
				AnimateSim("Get Off Platform");
				AnimateSim("Exit");
				StandardExit();
				return false;
			}
			BeginCommodityUpdates();
			AnimateSim("Customer Alone Loop");
			float duration = (Actor.IsNPC ? kNPCMakeoverDurationInMinutes : kMakeoverDurationInMinutes);
			bool flag = DoTimedLoop(duration);
			if (flag)
			{
				Styling.MakeoverOutcome makeoverOutcome = Styling.MakeoverOutcome.Success;
				bool flag2 = Actor.IsSelectable;
				if (!flag2)
				{
					Sim.SwitchOutfitHelper switchOutfitHelper = null;
					Styling.LoadMakeoverOutfitForClothesSpin(Actor, epicMakeoverFailure: false, Autonomous, ref switchOutfitHelper);
					mSwitchOutfitHelper = switchOutfitHelper;
				}
				Animate("x", "Gussy Anims Done");
				if (!flag2 && mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Wait(idleIfNecessary: true);
					mSwitchOutfitHelper.AddScriptEventHandler(this);
				}
				if (flag2)
				{
					bool tookSemaphore = mTookSemaphore;
					flag2 = Styling.DisplayCAS(Actor, null, ref tookSemaphore, forceFailureOutfit: false);
					mTookSemaphore = tookSemaphore;
				}
				SkillLevel skillLevel = SkillLevel.expert;
				SetParameter("doClothesSpin", !flag2);
				SetParameter("customerReactionType", skillLevel);
				Animate("x", "Customer Reaction");
				ReleaseSemaphore();
				Styling.PostMakeover(Actor, Actor, makeoverOutcome, intentionallyEpicFailure: false, skillLevel, flag2, flag2, null);
			}
			if (flag)
			{
				Actor.SkillManager.AddElement(SkillNames.Styling);
			}
			EndCommodityUpdates(flag);
			AnimateSim("Get Off Platform");
			AnimateSim("Exit");
			StandardExit();
			return flag;
		}

		public override void Cleanup()
		{
			if (mSwitchOutfitHelper != null)
			{
				mSwitchOutfitHelper.Dispose();
				mSwitchOutfitHelper = null;
			}
			ReleaseSemaphore();
			base.Cleanup();
		}

		private void ReleaseSemaphore()
		{
			if (mTookSemaphore || GameStates.IsGameShuttingDown)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
				mTookSemaphore = false;
			}
		}

		private void SnapSimToPlatform(StateMachineClient sender, IEvent evt)
		{
			Actor.StartDefaultPose();
			Actor.SnapToSlot(Target, kPlatformContainmentSlot);
		}

		private void SnapSimToGround(StateMachineClient sender, IEvent evt)
		{
			Actor.SnapToSlot(Target, kPlatformRoutingSlot);
		}
	}

	private sealed class UpgradeLookGoodMirrors : Interaction<Sim, StylingStation>
	{
		private sealed class Definition : InteractionDefinition<Sim, StylingStation, UpgradeLookGoodMirrors>
		{
			protected override string GetInteractionName(Sim a, StylingStation target, InteractionObjectPair interaction)
			{
				return target.Upgradable.GetInteractionName(Upgrade.LookGoodMirrors);
			}

			protected override bool Test(Sim a, StylingStation target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return !target.Upgradable.LookGoodMirrors;
			}
		}

		private const string kOnUpgradedVfxName = "ep2StylingStationUpgrade";

		private VisualEffect mUpgradeVfx;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override string GetInteractionName()
		{
			return Target.Upgradable.GetInteractionQueueName(Upgrade.LookGoodMirrors);
		}

		public override void ConfigureInteraction()
		{
			Target.Upgradable.ConfigureStages(this, kLookGoodMirrosUpgradeTuning, Upgrade.LookGoodMirrors);
		}

		protected override bool Run()
		{
			if (!Actor.RouteToSlotAndCheckInUse(Target, kUpgradeRoutingSlot))
			{
				return false;
			}
			UpgradableComponent upgradable = Target.Upgradable;
			if (upgradable.LookGoodMirrors)
			{
				return false;
			}
			StandardEntry();
			EnterStateMachine("StylingStation", "Enter", "x", "stylistStation");
			AnimateSim("Upgrade Loop");
			upgradable.StartUpgrade(Upgrade.LookGoodMirrors, this, kLookGoodMirrosUpgradeTuning);
			BeginCommodityUpdates();
			bool flag = DoLoop(ExitReason.Default);
			EndCommodityUpdates(flag);
			AnimateSim("Exit");
			upgradable.StopUpgrade(this, kLookGoodMirrosUpgradeTuning);
			UpdateAppearance();
			StandardExit();
			return flag;
		}

		private void UpdateAppearance()
		{
			mUpgradeVfx = VisualEffect.Create("ep2StylingStationUpgrade");
			mUpgradeVfx.ParentTo(Target, Slot.FXJoint_0);
			mUpgradeVfx.Start();
			Target.UpdateAppearance();
		}
	}

	private class HangAround : RoleHangAround.Definition
	{
		public static readonly InteractionDefinition Singleton = new HangAround();
	}

	private const string kLookGoodMirrorsMaterialName = "LightsOn";

	private const string kSparkleVfxName = "ep2StylingStation";

	private const uint kSnapToPlatformScriptEventId = 900u;

	private const uint kSnapToGroundScriptEventId = 901u;

	private const string kLocalizationKey = "Gameplay/Objects/HobbiesSkills/StylingStation";

	private static Slot kPlatformRoutingSlot = Slot.RoutingSlot_0;

	private static Slot kUpgradeRoutingSlot = Slot.RoutingSlot_3;

	private static Slot[] kStylistRoutingSlots = new Slot[2]
	{
		Slot.RoutingSlot_1,
		Slot.RoutingSlot_2
	};

	private static Slot kPlatformContainmentSlot = Slot.ContainmentSlot_0;

	[Persistable(false)]
	private AlarmHandle mSparkleVfxTimer = AlarmHandle.kInvalidHandle;

	[TunableComment("Look-Good Mirrors Handiness upgrade tuning.")]
	[Tunable]
	private static Handiness.UpgradeTuning kLookGoodMirrosUpgradeTuning = new Handiness.UpgradeTuning();

	[Tunable]
	[TunableComment("Number of Sim minutes the makeover loop animations are played for.")]
	private static float kMakeoverDurationInMinutes = 5f;

	[TunableComment("Number of Sim minutes the makeover loop animations are played when an NPC is makingover another NPC.")]
	[Tunable]
	private static float kNPCMakeoverDurationInMinutes = 20f;

	[TunableComment("Number of Simoleons that NPC Stylists charge for a makeover.")]
	[Tunable]
	private static int kNpcStylistMakeoverCost = 50;

	[Tunable]
	[TunableComment("Additional weighting values for customers' reactions when using a Styling Station with Look-Good Mirrors Upgrade.  Use positive numbers to increase weighting, negative numbers to decrease weighting, or zero to leave weighting unaffected.  Format: (bonusWeightPositiveReaction, bonusWeightNeutralReaction, bonusWeightNegativeReaction).")]
	private static float[] kUpgradeReactionWeightsBonus = new float[3] { 25f, 0f, -10f };

	[Tunable]
	[TunableComment("Number of Sim minutes between sparkle VFX (when the Styling Station has the Look Good Mirrors upgrade).")]
	private static float kSparkleVfxFrequency = 30f;

	private Role mCurrentRole;

	public Role CurrentRole
	{
		get
		{
			return mCurrentRole;
		}
		set
		{
			mCurrentRole = value;
		}
	}

	public Role.RoleType RoleType => Role.RoleType.Stylist;

	private static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Objects/HobbiesSkills/StylingStation:" + name, parameters);
	}

	private static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, "Gameplay/Objects/HobbiesSkills/StylingStation:" + name, parameters);
	}

	public override void OnStartup()
	{
		base.OnStartup();
		AddComponent<UpgradableComponent>(new object[1]
		{
			new List<Upgrade>(new Upgrade[1] { Upgrade.LookGoodMirrors })
		});
		AddInteraction(GetMakeoverFromSim.Singleton);
		AddInteraction(GetMakeoverFromStylist.Singleton);
		AddInteraction(OfferMakeoverTo.Singleton);
		AddInteraction(MakeoverSelf.Singleton);
		AddInteraction(UpgradeLookGoodMirrors.Singleton);
		AddInteraction(HangAround.Singleton);
		UpdateAppearance();
	}

	public override void Dispose()
	{
		if (mSparkleVfxTimer != AlarmHandle.kInvalidHandle)
		{
			RemoveAlarm(mSparkleVfxTimer);
			mSparkleVfxTimer = AlarmHandle.kInvalidHandle;
		}
		base.Dispose();
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		base.DoReset(resetInformation);
		UpgradableComponent upgradable = Upgradable;
		if (upgradable.LookGoodMirrors)
		{
			AddRepeatingSparkleAlarm();
		}
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		if (!base.ImportContent(resKeyTable, objIdTable, reader))
		{
			return false;
		}
		UpdateAppearance();
		return true;
	}

	public string RoleName(bool isFemale)
	{
		return LocalizeString(isFemale, "Stylist");
	}

	public bool DoesRoleLotTypeMatch(Lot lot)
	{
		return lot.CommercialLotSubType == CommercialLotSubType.kEP2_Salon;
	}

	public void AddRoleGivingInteraction(Sim sim)
	{
		if (sim != null)
		{
			sim.RemoveInteractionByType(GetNpcStylistMakeover.Singleton);
			sim.AddInteraction(GetNpcStylistMakeover.Singleton);
			sim.RemoveInteractionByType(Styling.StylistRole.JoinActiveCareerStylistSocial.Singleton);
			sim.AddInteraction(Styling.StylistRole.JoinActiveCareerStylistSocial.Singleton);
		}
	}

	public void RemoveRoleGivingInteraction(Sim sim)
	{
		if (sim != null)
		{
			sim.RemoveInteractionByType(GetNpcStylistMakeover.Singleton);
			sim.RemoveInteractionByType(Styling.StylistRole.JoinActiveCareerStylistSocial.Singleton);
		}
	}

	public void PushRoleStartingInteraction(Sim sim)
	{
	}

	private void UpdateAppearance()
	{
		UpgradableComponent upgradable = Upgradable;
		if (upgradable.LookGoodMirrors)
		{
			SetMaterial("LightsOn");
			AddRepeatingSparkleAlarm();
		}
	}

	private void AddRepeatingSparkleAlarm()
	{
		if (mSparkleVfxTimer != AlarmHandle.kInvalidHandle)
		{
			RemoveAlarm(mSparkleVfxTimer);
		}
		mSparkleVfxTimer = AddAlarmRepeating(kSparkleVfxFrequency, TimeUnit.Minutes, PlaySparkleVfx, kSparkleVfxFrequency, TimeUnit.Minutes, "Styling Station Look Good Mirrors VFX alarm", AlarmType.NeverPersisted);
	}

	private void PlaySparkleVfx()
	{
		VisualEffect visualEffect = VisualEffect.Create("ep2StylingStation");
		visualEffect.SetPosAndOrient(Slots.GetPositionOfSlot(ObjectId, 831137836u), ForwardVector, UpVector);
		visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
	}

	private static string GetStylistMakeoverLocalizedPieMenuName(Sim actor)
	{
		return LocalizeString(actor.IsFemale, "GetMakeoverFromStylist", kNpcStylistMakeoverCost);
	}

	private bool PushStylistMakeover(Sim customer, Sim stylist, InteractionPriority priority, bool autonomous, bool cancellableByPlayer)
	{
		GetMakeover getMakeover = GetMakeover.Singleton.CreateInstance(this, customer, priority, autonomous, cancellableByPlayer) as GetMakeover;
		getMakeover.Styler = stylist;
		getMakeover.ShouldPushOtherHalf = true;
		getMakeover.OnMakeoverCompleted = OnNpcStylistMakeoverCompleted;
		return customer.InteractionQueue.PushAsContinuation(getMakeover, mustRun: true);
	}

	private static void OnNpcStylistMakeoverCompleted(Sim stylee, Sim styler, SkillLevel styleeReactionType, Styling.MakeoverOutcome makeoverOutcome, out float relationshipChange, out bool showedJobIncompleteTns)
	{
		relationshipChange = 0f;
		showedJobIncompleteTns = false;
		if (stylee.Household != null && !stylee.IsNPC)
		{
			int cost = Math.Min(kNpcStylistMakeoverCost, stylee.FamilyFunds);
			CelebrityManager.TryModifyFundsWithCelebrityDiscount(stylee, styler, cost, forceReaction: true);
		}
	}
}
