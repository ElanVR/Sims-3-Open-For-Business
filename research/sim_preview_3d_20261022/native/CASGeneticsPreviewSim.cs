using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.SACS;

namespace Sims3.Gameplay.CAS
{
	public class CASGeneticsPreviewSim : GameObject
	{
		private CASAgeGenderFlags mSimAge;

		private CASAgeGenderFlags mSimSpecies;

		private StateMachineClient smc;

		public void SetAge(CASAgeGenderFlags age)
		{
			mSimAge = age;
		}

		public void SetSpecies(CASAgeGenderFlags species)
		{
			mSimSpecies = species;
		}

		public void SetIdle()
		{
			if (smc == null)
			{
				smc = StateMachineClient.Acquire(Proxy.ObjectId, "cas");
				smc.AddInterest<TraitNames>();
				smc.AddInterest<BuffNames>();
				smc.AddInterest<MoodFlavor>();
				smc.SetActor("x", this);
				smc.EnterState("x", "standing");
			}
			Species species = Species.human;
			switch (mSimSpecies)
			{
			case CASAgeGenderFlags.Horse:
				species = Species.horse;
				break;
			case CASAgeGenderFlags.Dog:
				species = Species.dog;
				break;
			case CASAgeGenderFlags.Cat:
				species = Species.cat;
				break;
			case CASAgeGenderFlags.LittleDog:
				species = Species.littleDog;
				break;
			case CASAgeGenderFlags.Deer:
				species = Species.deer;
				break;
			case CASAgeGenderFlags.Raccoon:
				species = Species.raccoon;
				break;
			default:
				species = Species.human;
				break;
			}
			smc.SetParameter("x:Species", species);
			smc.SetParameter("x:age", CASLogic.AgeFromFlags(mSimAge));
			smc.RequestState(false, "x", "standing", DriverRequestFlags.kInterrupt);
		}
	}
}
