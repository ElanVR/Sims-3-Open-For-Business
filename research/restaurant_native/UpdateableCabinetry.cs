using Sims3.Gameplay.Abstracts;

namespace Sims3.Gameplay.Objects.Counters
{
	public class UpdateableCabinetry : GameObject
	{
		private bool mbUpdatingNeighboursOnWorldAddRemove;

		public override void AddToWorld()
		{
			if (!mbUpdatingNeighboursOnWorldAddRemove)
			{
				base.AddToWorld();
				mbUpdatingNeighboursOnWorldAddRemove = true;
				OnHandToolMovement();
				mbUpdatingNeighboursOnWorldAddRemove = false;
			}
		}

		public override void RemoveFromWorld()
		{
			if (!mbUpdatingNeighboursOnWorldAddRemove)
			{
				base.RemoveFromWorld();
				mbUpdatingNeighboursOnWorldAddRemove = true;
				OnHandToolMovement();
				mbUpdatingNeighboursOnWorldAddRemove = false;
			}
		}
	}
}
