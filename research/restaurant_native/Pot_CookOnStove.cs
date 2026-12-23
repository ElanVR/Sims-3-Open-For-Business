using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	internal sealed class Pot_CookOnStove : CookingInteraction<Pot, Pot_CookOnStove>, IGroupTalk
	{
		private sealed class Definition : InteractionDefinition<Sim, Pot, Pot_CookOnStove>
		{
			protected override bool Test(Sim a, Pot target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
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

		public static readonly InteractionDefinition Singleton = new Definition();

		public bool WasInterruped = true;

		public override void Cleanup()
		{
			if (Target != null)
			{
				Target.InteractionCleanup(Actor);
			}
			base.Cleanup();
		}

		public override void DetachFromTarget()
		{
			if (Target != null)
			{
				Target.DestroySpoon();
			}
			base.DetachFromTarget();
		}

		protected override bool Run()
		{
			Stove stove = Target.Parent as Stove;
			if (!Actor.RouteToSlotAndCheckInUse(stove, Slot.RoutingSlot_1))
			{
				Target.DestroySpoon();
				return false;
			}
			float waitMinutes = 0.5f;
			StandardEntry();
			stove.SimStartedCooking(Actor, Target);
			BeginCommodityUpdates();
			if (WasInterruped)
			{
				Target.SpoonHandle = GlobalFunctions.CreateProp("WoodenSpoon", Vector3.OutOfWorld, 0, Vector3.UnitZ);
			}
			AcquireStateMachine("Stove");
			UseAutoParameter(TraitNames.Clumsy);
			SetActor("x", InstanceActor);
			SetActor(Target.ActorName, Target);
			EnterState("x", "Enter - Pot");
			EnterState(Target.ActorName, "Enter - Pot");
			stove.SetBurnerVFX(mCurrentStateMachine);
			SetParameter("interrupted", WasInterruped);
			SetActor("Stove", stove);
			SetActor(Target.ActorName, Target);
			AddOneShotScriptEventHandler(1002u, stove.StopBurnerSound);
			AddOneShotScriptEventHandler(1003u, stove.StopBurnerSound);
			mCurrentStateMachine.SetPropActor("spoon", Target.SpoonHandle);
			mCurrentStateMachine.SetParameter("Skill Level", Actor.SkillManager.GetSkillLevelParameterForJazzGraph(SkillNames.Cooking));
			bool flag = PotOnStoveSequence(stove, waitMinutes);
			if (Target.CookingProcess.IsDoneCooking && flag)
			{
				flag &= Stove.DoneCookingWithStove_CreateContainerWithFood(stove, Actor, Target, mCurrentStateMachine);
				SetParameter("interrupted", !flag);
			}
			else
			{
				SetParameter("interrupted", true);
			}
			stove.SimStoppedCooking(Actor);
			AnimateSim("Exit - Pot");
			if (Target != null)
			{
				Target.DestroySpoon();
			}
			StandardExit();
			CookingProcess.TrySetCancellationOfMakeMany(Actor, Target);
			EndCommodityUpdates(flag);
			return flag;
		}

		private bool PotOnStoveSequence(Stove stove, float waitMinutes)
		{
			AnimateSim("Pot - Loop");
			float lastTime = SimClock.ElapsedTime(TimeUnit.Minutes);
			float num = GetTimeUntilNextAddIngredient();
			Actor.RegisterGroupTalk();
			while (!Actor.WaitForExitReason(waitMinutes, ExitReason.Default) && !Target.CookingProcess.IsDoneCooking)
			{
				Actor.TryGroupTalk();
				Actor.TrySinging();
				num -= SimClock.ElapsedTimeInMinutes(ref lastTime);
				if (num <= 0f)
				{
					AddRandomIngredientFromRecipeToPot();
					num = GetTimeUntilNextAddIngredient();
				}
			}
			Actor.UnregisterGroupTalk();
			if (Actor.HasExitReason())
			{
				return false;
			}
			if (Target.CookingProcess.IsDoneCooking)
			{
				stove.Cleanable.DirtyInc(Actor);
			}
			return true;
		}

		private void AddRandomIngredientFromRecipeToPot()
		{
			if (Target.CookingProcess.ChosenIngredients != null && Target.CookingProcess.ChosenIngredients.Count != 0)
			{
				CookedIngredient randomObjectFromList = RandomUtil.GetRandomObjectFromList(Target.CookingProcess.ChosenIngredients);
				FoodProp foodProp = FoodProp.Create(randomObjectFromList.Data.ModelName);
				SetActor("Ingredient", foodProp);
				AnimateSim("Pot - Put Ingredient In Pot");
				foodProp.Destroy();
				AnimateSim("Pot - Loop");
			}
		}

		private float GetTimeUntilNextAddIngredient()
		{
			return (float)(RandomGen.NextDouble() * (double)(Food.PotMaxSimMinutesUntilAddIngredient - Food.PotMinSimMinutesUntilAddIngredient) + (double)Food.PotMinSimMinutesUntilAddIngredient);
		}
	}
}
