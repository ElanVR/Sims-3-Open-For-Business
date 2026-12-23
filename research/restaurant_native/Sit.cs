using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Seating;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.InteractionsShared
{
	public class Sit : Interaction<Sim, GameObject>, IPopCaneAndUmbrellaPostureOnInteractionRouteEnd, IPopCanePostureOnInteractionRouteEnd
	{
		private sealed class Definition : InteractionDefinition<Sim, GameObject, Sit>
		{
			protected override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
			{
				if (target.Sittable != null)
				{
					return Localization.LocalizeString(actor.IsFemale, target.Sittable.InteractionName);
				}
				return base.GetInteractionName(actor, target, iop);
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				ISittable sittable = SittingHelpers.CastToSittable(target);
				if (sittable == null)
				{
					return false;
				}
				if (isAutonomous)
				{
					return true;
				}
				if (sittable == a.Posture.Container)
				{
					return false;
				}
				if (Posture.TestForRunningDuplicateInteraction(this, a, target))
				{
					return false;
				}
				if (sittable.PartComponent.PartDataList.Count == 0)
				{
					return false;
				}
				IBandInstrument bandInstrument = target as IBandInstrument;
				if (bandInstrument != null && target.InUse)
				{
					return false;
				}
				return true;
			}
		}

		[Tunable]
		[TunableComment("Range: Positive floats.  Description: Amount of time a Sim will wait for another Sim to stand, in minutes.")]
		public static float kTimeToWait = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		private Vector3 Point;

		public override bool ShouldReplace(InteractionInstance interaction)
		{
			return Posture.TestForShouldReplace(this, interaction);
		}

		public override void Init(ref InteractionInstanceParameters parameters)
		{
			base.Init(ref parameters);
			Point = parameters.Hit.mPoint;
		}

		private Slot GetContainmentSlotClosestToHit()
		{
			ObjectGuid objectId = Target.ObjectId;
			Vector3 vector = ((Point == Vector3.Zero) ? Actor.Position : Point);
			uint result = 0u;
			float num = float.MaxValue;
			IHasSeatingGroup hasSeatingGroup = Target as IHasSeatingGroup;
			IEnumerable<Slot> enumerable;
			if (hasSeatingGroup != null)
			{
				enumerable = new List<Slot>();
				SitData[] sitDataArray = hasSeatingGroup.SeatingGroup.SitDataArray;
				foreach (SitData sitData in sitDataArray)
				{
					if (sitData.Container == Target)
					{
						((List<Slot>)enumerable).Add(sitData.ContainmentSlot);
					}
				}
			}
			else
			{
				enumerable = Slots.GetContainmentSlotNames(objectId);
			}
			foreach (Slot item in enumerable)
			{
				float num2 = (Slots.GetPositionOfSlot(objectId, (uint)item) - vector).LengthSqr();
				if (num2 < num && Slots.GetContainedObject(objectId, (uint)item) == ObjectGuid.InvalidObjectGuid)
				{
					result = (uint)item;
					num = num2;
				}
			}
			return (Slot)result;
		}

		protected override bool Run()
		{
			ISittable sittable = SittingHelpers.CastToSittable(Target);
			if (sittable == null)
			{
				Actor.AddExitReason(ExitReason.FailedToStart);
				return false;
			}
			Slot containmentSlotClosestToHit = GetContainmentSlotClosestToHit();
			if (Actor.Posture.Container == Target)
			{
				SittingPosture sittingPosture = Actor.Posture as SittingPosture;
				if (sittingPosture != null)
				{
					SitData target = sittingPosture.Part.Target;
					if (containmentSlotClosestToHit == target.ContainmentSlot)
					{
						return true;
					}
					InteractionInstance interactionInstance = Stand.Singleton.CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer);
					if (!interactionInstance.RunInteraction())
					{
						return false;
					}
				}
			}
			SimQueue simLine = Target.SimLine;
			if (simLine != null && !simLine.WaitForTurn(this, SimQueue.WaitBehavior.NeverWait | SimQueue.WaitBehavior.DontPlayRouteFail, ExitReason.Default, 0f))
			{
				Sim firstSim = simLine.FirstSim;
				if (firstSim != null && firstSim.InteractionQueue.TransitionInteraction is Stand)
				{
					Actor.RemoveExitReason(ExitReason.ObjectInUse);
					simLine.WaitForTurn(this, SimQueue.WaitBehavior.OnlyWaitAtHeadOfLine | SimQueue.WaitBehavior.DontPlayRouteFail, ExitReason.Default, kTimeToWait);
				}
			}
			SitData partToSitDownIn;
			Slot routingSlot;
			object sitContext;
			if (!sittable.RouteToForSitting(Actor, containmentSlotClosestToHit, true, out partToSitDownIn, out routingSlot, out sitContext))
			{
				return false;
			}
			sittable = SittingHelpers.CastToSittable(partToSitDownIn.Container);
			if (!SittingHelpers.ReserveSittable(this, Actor, sittable, partToSitDownIn))
			{
				return false;
			}
			StateMachineClient stateMachineClient = sittable.StateMachineAcquireAndInit(Actor);
			if (stateMachineClient == null)
			{
				Actor.AddExitReason(ExitReason.NullValueFound);
				SittingHelpers.UnreserveSittable(this, sittable, partToSitDownIn);
				return false;
			}
			ISittingPostureCreator sittingPostureCreator = partToSitDownIn.Container.Parent as ISittingPostureCreator;
			SittingPosture sittingPosture2 = ((sittingPostureCreator == null) ? new SittingPosture(partToSitDownIn.Container, Actor, stateMachineClient, partToSitDownIn) : sittingPostureCreator.CreatePosture(partToSitDownIn.Container, Actor, stateMachineClient, partToSitDownIn));
			if (stateMachineClient.HasActorDefinition("surface"))
			{
				stateMachineClient.SetActor("surface", partToSitDownIn.Container);
			}
			BeginCommodityUpdates();
			Actor.LookAtManager.DisableLookAts();
			bool flag = Actor.CarryStateMachine != null && Actor.GetObjectInRightHand() is IUseCarrySitTransitions;
			if (flag)
			{
				Actor.CarryStateMachine.RequestState(false, "x", "CarrySitting");
			}
			if (!sittable.StateMachineEnterAndSit(stateMachineClient, sittingPosture2, routingSlot, sitContext))
			{
				if (flag)
				{
					Actor.CarryStateMachine.RequestState(false, "x", "Carry");
				}
				Actor.LookAtManager.EnableLookAts();
				Actor.AddExitReason(ExitReason.NullValueFound);
				SittingHelpers.UnreserveSittable(this, sittable, partToSitDownIn);
				EndCommodityUpdates(false);
				return false;
			}
			Actor.LookAtManager.EnableLookAts();
			Actor.Posture = sittingPosture2;
			if (sittable.ComfyScore > 0)
			{
				Actor.BuffManager.AddElement(BuffNames.Comfy, sittable.ComfyScore, Origin.FromComfyObject);
			}
			EndCommodityUpdates(true);
			StandardExit(false, false);
			if (Actor.HasExitReason(ExitReason.UserCanceled))
			{
				Actor.AddExitReason(ExitReason.CancelledByPosture);
			}
			return !Actor.HasExitReason();
		}
	}
}
