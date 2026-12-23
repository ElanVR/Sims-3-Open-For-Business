using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Core
{
	public class ProgressMeter : GameObject, INotHauntable, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public enum GlowType
		{
			None,
			Weak,
			Strong
		}

		private const string kBoneName = "_capsule_liquid_increases_";

		private const float kMaxFluidHeight = 0.29f;

		private StateMachineClient mSmc;

		private VisualEffect mGlowFx;

		private VisualEffect mProgressBarFx;

		private GlowType mCurrentGlowType;

		private Sim mSim;

		private InteractionInstance mOwnerInteraction;

		public static void ShowProgressMeter(Sim sim, float currentProgress, GlowType glowType)
		{
			ShowProgressMeter(sim, currentProgress, glowType, false);
		}

		public static void ShowProgressMeter(Sim sim, float currentProgress, GlowType glowType, bool showEvenIfNPC)
		{
			if (!sim.IsNPC || showEvenIfNPC)
			{
				ShowProgressMeterBase(sim, currentProgress, glowType, null);
			}
		}

		public static void ShowProgressMeterBase(Sim sim, float currentProgress, GlowType glowType, string customClass)
		{
			if (!Cheats.sHeadlineEffectsHidden)
			{
				if (sim.ProgressMeter == null)
				{
					ProgressMeter progressMeter = ((!string.IsNullOrEmpty(customClass)) ? (GlobalFunctions.CreateObject("ProgressMeter", Vector3.OutOfWorld, 1, Vector3.UnitZ, customClass, null) as ProgressMeter) : (GlobalFunctions.CreateObject("ProgressMeter", Vector3.OutOfWorld, 1, Vector3.UnitZ) as ProgressMeter));
					progressMeter.mCurrentGlowType = glowType;
					progressMeter.ShowMeter(sim);
					sim.ProgressMeter = progressMeter;
				}
				sim.ProgressMeter.Update(currentProgress, glowType);
			}
		}

		public static void ShowProgressMeter(Sim sim, float currentProgress, GlowType glowType, float timeToComplete)
		{
			if ((!sim.IsEP11Bot || sim.SimDescription == null || sim.SimDescription.TraitChipManager == null || sim.SimDescription.TraitChipManager.HasElement(7uL)) && !Cheats.sHeadlineEffectsHidden && !sim.IsNPC)
			{
				if (sim.ProgressMeter == null)
				{
					ProgressMeter progressMeter = GlobalFunctions.CreateObject("ProgressMeter", Vector3.OutOfWorld, 1, Vector3.UnitZ) as ProgressMeter;
					progressMeter.mCurrentGlowType = glowType;
					progressMeter.ShowMeter(sim);
					sim.ProgressMeter = progressMeter;
				}
				sim.ProgressMeter.Update(currentProgress, glowType);
				sim.ProgressMeter.MoveBones(currentProgress, timeToComplete);
			}
		}

		public static void UpdateProgressMeter(Sim sim, float currentProgress, GlowType glowType)
		{
			UpdateProgressMeter(sim, currentProgress, glowType, false);
		}

		public static void UpdateProgressMeter(Sim sim, float currentProgress, GlowType glowType, bool updateEvenIfNPC)
		{
			if (updateEvenIfNPC || !sim.IsNPC)
			{
				UpdateProgressMeterBase(sim, currentProgress, glowType);
			}
		}

		public static void UpdateProgressMeterBase(Sim sim, float currentProgress, GlowType glowType)
		{
			if (!Cheats.sHeadlineEffectsHidden && sim.ProgressMeter != null)
			{
				sim.ProgressMeter.Update(currentProgress, glowType);
			}
		}

		public static void HideProgressMeter(Sim sim, bool playFilledEffect)
		{
			if (sim.ProgressMeter != null)
			{
				sim.ProgressMeter.HideMeter(playFilledEffect);
				sim.ProgressMeter = null;
			}
		}

		public static void CleanupProgressMeter(Sim sim, InteractionInstance instBeingCleaned)
		{
			if (sim != null)
			{
				ProgressMeter progressMeter = sim.ProgressMeter;
				if (progressMeter != null && !(progressMeter is CelebrityImpressProgressMeter) && progressMeter.mOwnerInteraction == instBeingCleaned)
				{
					progressMeter.HideMeter(false);
					sim.ProgressMeter = null;
				}
			}
		}

		public override void Dispose()
		{
			mSim = null;
			if (mGlowFx != null)
			{
				mGlowFx.Dispose();
				mGlowFx = null;
			}
			base.Dispose();
		}

		private void ShowMeter(Sim sim)
		{
			mOwnerInteraction = sim.CurrentInteraction;
			Animation.CreateTransformController(ObjectId);
			mSmc = StateMachineClient.Acquire(sim, "SkillMeter");
			mSmc.SetActor("x", sim);
			mSmc.SetActor("SkillMeter", this);
			mSmc.EnterState("SkillMeter", "Enter");
			mSmc.AddOneShotScriptEventHandler(100u, StartGlow);
			mSmc.AddOneShotScriptEventHandler(101u, StopGlow);
			mSmc.RequestState(false, "SkillMeter", "Open");
			mSim = sim;
		}

		private void StartGlow(StateMachineClient sender, IEvent evt)
		{
			switch (mCurrentGlowType)
			{
			case GlowType.Strong:
				mGlowFx = VisualEffect.Create("progressMeterGlowStrong");
				break;
			case GlowType.Weak:
				mGlowFx = VisualEffect.Create("progressMeterGlowWeak");
				break;
			}
			if (mGlowFx != null)
			{
				mGlowFx.ParentTo(this, Slot.FXJoint_0);
				mGlowFx.Start();
			}
			if (mProgressBarFx == null && mSim.SimDescription.IsVampire && mOwnerInteraction.Target is Homework)
			{
				mProgressBarFx = VisualEffect.Create("ep3VampireSkillBar");
				mProgressBarFx.ParentTo(this, Slot.FXJoint_0);
				mProgressBarFx.Start();
			}
		}

		private void StopGlow(StateMachineClient sender, IEvent evt)
		{
			if (mGlowFx != null)
			{
				mGlowFx.Stop();
				mGlowFx.Dispose();
				mGlowFx = null;
			}
			if (mProgressBarFx != null)
			{
				mProgressBarFx.Stop();
				mProgressBarFx.Dispose();
				mProgressBarFx = null;
			}
		}

		public void HideMeter(bool playFilledEffect)
		{
			if (playFilledEffect)
			{
				VisualEffect.FireOneShotEffect("progressMeterGlowGrow", mSim, Sim.ContainmentSlots.RightCarry, VisualEffect.TransitionType.SoftTransition);
			}
			if (mSmc.IsValid)
			{
				mSmc.RequestState(false, "SkillMeter", "Exit");
			}
			Destroy();
		}

		public void Update(float currentProgress, GlowType glowType)
		{
			MoveBones(currentProgress);
			if (mCurrentGlowType != glowType)
			{
				StopGlow(null, null);
				mCurrentGlowType = glowType;
				StartGlow(null, null);
			}
		}

		private void MoveBones(float currentProgress)
		{
			SkillMeter.NormalizeProgress(ref currentProgress, 0.29f);
			Vector3 pos = new Vector3(0f, currentProgress, 0f);
			Animation.SetBonePosition(ObjectId, "_capsule_liquid_increases_", pos, 0f);
		}

		private void MoveBones(float currentProgress, float timeToComplete)
		{
			SkillMeter.NormalizeProgress(ref currentProgress, 0.29f);
			Vector3 pos = new Vector3(0f, currentProgress, 0f);
			Animation.SetBonePosition(ObjectId, "_capsule_liquid_increases_", pos, 0f);
			pos.y = 0.29f;
			Animation.SetBonePosition(ObjectId, "_capsule_liquid_increases_", pos, timeToComplete);
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			return false;
		}

		protected override void DoReset(ResetInformation resetInformation)
		{
			Destroy();
		}
	}
}
