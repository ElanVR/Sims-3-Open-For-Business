using System;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	internal sealed class Pot_Prepare : CookingInteraction<Pot, Pot_Prepare>
	{
		private sealed class Definition : CookingDefinition
		{
			protected override bool SpecificTest(Sim a, Pot target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.Parent == a)
				{
					return true;
				}
				if (target.Parent is Stove)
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

		[Persistable]
		internal class StartCookingHelper
		{
			private Stove mStove;

			private Pot mPot;

			private Sim mActor;

			private StartCookingHelper()
			{
			}

			public StartCookingHelper(Stove stove, Pot pot, Sim actor)
			{
				mStove = stove;
				mPot = pot;
				mActor = actor;
			}

			public void Callback(StateMachineClient sender, IEvent evt)
			{
				mPot.StartVFX(Pot.kSteamEffect);
				mStove.StartCooking(mActor);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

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
			try
			{
				if (CheckForCancelAndCleanup())
				{
					return false;
				}
				if (Target.Parent == Actor)
				{
					CarrySystem.EnterWhileHolding(Actor, Target);
					if (Target.CookingProcess.CurrentStep == CookingStep.CookOnStove)
					{
						CookingProcess.MoveToNextStep(Target, Actor);
						if (!PutPotOnStove())
						{
							return false;
						}
					}
					else
					{
						CookingProcess.ErrorInvalidStep(Target, "Pot_Prepare");
					}
				}
				else
				{
					if (Target.Parent != null && !(Target.Parent is ISurface))
					{
						Actor.AddExitReason(ExitReason.FailedToStart);
						return false;
					}
					if (!CarrySystem.PickUp(Actor, Target))
					{
						if (Target.Parent == Actor)
						{
							Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
						}
					}
					else if (!PutPotOnStove())
					{
						return false;
					}
				}
				CookingProcess.TrySetCancellationOfMakeMany(Actor, Target);
				return true;
			}
			catch (Exception)
			{
				if (Target != null)
				{
					Target.InteractionCleanup(Actor);
				}
				throw;
			}
		}

		private bool PutPotOnStove()
		{
			Stove stove = Target.CookingProcess.ObjectClickedOn as Stove;
			if (stove == null)
			{
				stove = Stove.GetToStoveToPutHeldObjectOnOrDrop(Actor);
			}
			else
			{
				if (!stove.RouteAndCheckInUse(Actor, Slot.ContainmentSlot_3, Stove.sStoveTopUseTestDelegate))
				{
					Food.PutHeldObjectDownOnCounterTableOrFloor(Actor, SurfaceType.Normal);
					Target.CookingProcess.ObjectClickedOn = null;
					return false;
				}
				CarrySystem.ExitAndKeepHolding(Actor);
			}
			if (stove == null || CheckForCancelAndCleanup())
			{
				return false;
			}
			stove.AddToUseList(Actor);
			try
			{
				Target.SpoonHandle = GlobalFunctions.CreateProp("WoodenSpoon", Vector3.OutOfWorld, 0, Vector3.UnitZ);
				AcquireStateMachine("Stove");
				UseAutoParameter(TraitNames.Clumsy);
				SetActor("x", InstanceActor);
				SetActor(Target.ActorName, Target);
				EnterState("x", "Enter - Holding Pot");
				EnterState(Target.ActorName, "Enter - Holding Pot");
				stove.SetBurnerVFX(mCurrentStateMachine);
				StartCookingHelper startCookingHelper = new StartCookingHelper(stove, Target, Actor);
				AddOneShotScriptEventHandler(304u, startCookingHelper.Callback);
				AddOneShotScriptEventHandler(1001u, stove.StartBurnerSound);
				AddOneShotScriptEventHandler(306u, stove.StartBurnerVFX);
				mCurrentStateMachine.SetPropActor("spoon", Target.SpoonHandle);
				SetActor("Stove", stove);
				AnimateSim("Pot - Put On Burner");
				AnimateSim("Exit - Pot");
			}
			finally
			{
				stove.RemoveFromUseList(Actor);
			}
			if (CheckForCancelAndCleanup())
			{
				Target.DestroySpoon();
				return false;
			}
			Pot_CookOnStove pot_CookOnStove = Actor.InteractionQueue.PushAsContinuation(Pot_CookOnStove.Singleton, Target, true) as Pot_CookOnStove;
			pot_CookOnStove.WasInterruped = false;
			return true;
		}
	}
}
