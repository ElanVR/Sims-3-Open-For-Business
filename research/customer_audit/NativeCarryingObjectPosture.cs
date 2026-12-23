using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ActorSystems
{
	public class SimCarryingObjectPosture : Posture
	{
		protected Sim mActor;

		protected IGameObject mObjectBeingCarried;

		public IGameObject ObjectBeingCarried
		{
			get
			{
				return mObjectBeingCarried;
			}
		}

		public override bool PerformIdleLogic
		{
			get
			{
				return true;
			}
		}

		public override bool Implicit
		{
			get
			{
				return true;
			}
		}

		public override IGameObject Container
		{
			get
			{
				return mActor;
			}
		}

		public override string Name
		{
			get
			{
				return "**Sim Carrying Object**";
			}
		}

		protected SimCarryingObjectPosture()
		{
		}

		public SimCarryingObjectPosture(Sim actor, IGameObject carriedObject)
			: base(null)
		{
			mActor = actor;
			mObjectBeingCarried = carriedObject;
		}

		protected override void PopulateInteractions()
		{
		}

		public override float Satisfaction(CommodityKind condition, IGameObject target)
		{
			if (condition == CommodityKind.CarryingObject)
			{
				return 1f;
			}
			return 0f;
		}

		public override InteractionInstance GetStandingTransition()
		{
			if (ObjectBeingCarried == null)
			{
				return null;
			}
			return CarrySystem.PutDownHeldObject.Singleton.CreateInstance(ObjectBeingCarried, mActor, mActor.InheritedPriority(), false, false);
		}

		public override BridgeOrigin Idle()
		{
			base.Idle();
			return mActor.Standing.Idle();
		}

		public override ScriptPosture GetSacsPostureParameter()
		{
			return ScriptPosture.Standing;
		}

		public override void Shoo(bool yield, List<Sim> shooedSims)
		{
		}

		public override Posture OnReset(IGameObject objectBeingReset)
		{
			if (ObjectBeingCarried != null)
			{
				ObjectBeingCarried.Destroy();
			}
			return null;
		}

		public override bool AllowsReactionOverlay()
		{
			return true;
		}

		public override bool AllowsNormalSocials()
		{
			return true;
		}

		public override bool AllowsRouting()
		{
			return mActor.SimDescription.ToddlerOrAbove;
		}

		public override string ToString()
		{
			return "Sim Carrying Object Posture";
		}
	}
}
