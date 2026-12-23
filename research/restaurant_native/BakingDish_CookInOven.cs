using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	internal sealed class BakingDish_CookInOven : CookingInteraction<BakingDish, BakingDish_CookInOven>, IGroupTalk
	{
		private sealed class Definition : CookingDefinition
		{
			protected override bool SpecificTest(Sim a, BakingDish target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!(target.Parent is Stove))
				{
					return false;
				}
				if (target.CookingProcess == null)
				{
					return false;
				}
				return target.CookingProcess.InteractionTest(a, target);
			}
		}

		private ImpassableRegion mImpassableRegion = new ImpassableRegion();

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void Cleanup()
		{
			if (Target != null)
			{
				Target.InteractionCleanup(Actor);
			}
			mImpassableRegion.Cleanup();
			mImpassableRegion = null;
			base.Cleanup();
		}

		protected override void CleanupAfterExitReason()
		{
			if (Actor.IsHoldingAnything())
			{
				if (Actor.CarryStateMachine == null)
				{
					CarrySystem.EnterWhileHolding(Actor, Actor.GetObjectInRightHand() as ICarryable);
				}
				Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
			}
			base.CleanupAfterExitReason();
		}

		protected override bool Run()
		{
			if (CheckForCancelAndCleanup())
			{
				return false;
			}
			Stove stove = Target.Parent as Stove;
			if (!Actor.RouteToSlotAndCheckInUse(stove, Slot.RoutingSlot_0))
			{
				return false;
			}
			if (CheckForCancelAndCleanup())
			{
				return false;
			}
			mImpassableRegion.AddMember(Actor);
			mImpassableRegion.AddMember(stove);
			mImpassableRegion.UpdateFootprint();
			float waitMinutes = 0.5f;
			StandardEntry();
			stove.SimStartedCooking(Actor, Target);
			AcquireStateMachine("Stove");
			UseAutoParameter(TraitNames.Clumsy);
			SetActor("x", InstanceActor);
			SetActor(Target.ActorName, Target);
			EnterState("x", "Enter - BakingDish");
			EnterState(Target.ActorName, "Enter - BakingDish");
			SetActor("Stove", stove);
			mCurrentStateMachine.SetParameter("Skill Level", Actor.SkillManager.GetSkillLevelParameterForJazzGraph(SkillNames.Cooking));
			BeginCommodityUpdates();
			if (!BakingDishInOvenSequence(stove, waitMinutes))
			{
				stove.SimStoppedCooking(Actor);
				AnimateSim("Exit - BakingDish");
				EndCommodityUpdates(false);
				return false;
			}
			bool flag = true;
			if (Target.CookingProcess.IsDoneCooking)
			{
				flag = Stove.DoneCookingWithStove_CreateContainerWithFood(stove, Actor, Target, mCurrentStateMachine, true);
			}
			stove.SimStoppedCooking(Actor);
			AnimateSim("Exit - BakingDish");
			StandardExit();
			CookingProcess.TrySetCancellationOfMakeMany(Actor, Target);
			EndCommodityUpdates(flag);
			return flag;
		}

		private bool BakingDishInOvenSequence(Stove stove, float waitMinutes)
		{
			AnimateSim("BakingDish - In Oven - Loop");
			Actor.RegisterGroupTalk();
			while (!Actor.WaitForExitReason(waitMinutes, ExitReason.Default) && !Target.CookingProcess.IsDoneCooking)
			{
				Actor.TryGroupTalk();
				Actor.TrySinging();
			}
			Actor.UnregisterGroupTalk();
			if (Target.CookingProcess.IsDoneCooking)
			{
				stove.Cleanable.DirtyInc(Actor);
			}
			if (CheckForCancelAndCleanup())
			{
				return false;
			}
			return true;
		}
	}
}
