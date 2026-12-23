using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Decorations;

public abstract class Mirror : GameObject, IMirror, INotHauntable, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private sealed class AdmireSelf : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, AdmireSelf>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			AnimateSim("AdmireSelf");
			StartStages();
			bool flag = DoLoop(ExitReason.Default);
			Actor.BuffManager.AddElement(BuffNames.IAmBeautiful, Origin.FromAdmiringSelf);
			EndCommodityUpdates(flag);
			AnimateSim("LeaveMirror");
			StandardExit();
			return flag;
		}
	}

	private sealed class PracticeSpeech : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, PracticeSpeech>
		{
			protected override string GetInteractionName(Sim actor, IMirror target, InteractionObjectPair iop)
			{
				if (actor.HasTrait(TraitNames.NaturalBornPerformer))
				{
					return LocalizeString("NBPInteractionName");
				}
				if (actor.TraitManager.HasElement(TraitNames.Daredevil) || actor.BuffManager.HasElement(BuffNames.Blizzard))
				{
					return LocalizeString(actor.IsFemale, "DaredevilInteractionName");
				}
				if (actor.HasTrait(TraitNames.Evil))
				{
					return LocalizeString("EvilInteractionName");
				}
				if (actor.HasTrait(TraitNames.Good))
				{
					return LocalizeString("GoodInteractionName");
				}
				return LocalizeString(actor.IsFemale, "InteractionName");
			}

			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Decorations/Mirror/PracticeSpeech";

		public static readonly InteractionDefinition Singleton = new Definition();

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/Decorations/Mirror/PracticeSpeech:" + name, parameters);
		}

		private static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, "Gameplay/Objects/Decorations/Mirror/PracticeSpeech:" + name, parameters);
		}

		public override void ConfigureInteraction()
		{
			string name;
			if (Actor.HasTrait(TraitNames.Good))
			{
				name = LocalizeString("GoodSkillStage");
			}
			else if (Actor.HasTrait(TraitNames.Evil))
			{
				name = LocalizeString("EvilSkillStage");
			}
			else
			{
				name = ((!Actor.HasTrait(TraitNames.Daredevil) && !Actor.BuffManager.HasElement(BuffNames.Blizzard)) ? LocalizeString("SkillStage") : LocalizeString("DaredevilSkillStage"));
			}
			Stages = new List<Stage>(new Stage[2]
			{
				new IndefiniteStage(GetInteractionName(), selectable: true),
				new SkillStage(name, SkillNames.Charisma, Actor, GetCommodityUpdate(CommodityKind.SkillCharisma), showCompletionTime: false, selectable: true)
			});
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Actor.SkillManager.AddElement(SkillNames.Charisma);
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			AnimateSim("PracticeSpeechInFrontOfMirror");
			EventTracker.SendEvent(EventTypeId.kPracticedSpeech, Actor, Target);
			StartStages();
			bool flag = DoLoop(ExitReason.Default | ExitReason.MaxSkillPointsReached);
			EndCommodityUpdates(flag);
			AnimateSim("LeaveMirror");
			StandardExit();
			return flag;
		}
	}

	private sealed class ChangeAppearance : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, ChangeAppearance>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.CurrentOutfitCategory == OutfitCategories.Singed || a.SimDescription.IsUsingMaternityOutfits || a.SimDescription.Age == CASAgeGenderFlags.Baby || a.OccultManager.DisallowClothesChange())
				{
					return false;
				}
				if (a.BuffManager.HasTransformBuff())
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(a.IsFemale, "Gameplay/Buffs/BuffTransformation:CantChangeClothesTooltip", a));
					return false;
				}
				if (a.OccupationAsPerformanceCareer != null && a.CurrentOutfitCategory == OutfitCategories.Career && a.CurrentOutfitIndex == 0)
				{
					greyedOutTooltipCallback = () => Localization.LocalizeString(a.IsFemale, "Gameplay/Objects/Dressers:UnableToModify", a);
					return false;
				}
				return true;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		private bool mTookSemaphore;

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		public override void Cleanup()
		{
			if (mTookSemaphore)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
			}
			base.Cleanup();
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			AnimateSim("ChangeAppearance");
			StartStages();
			if (Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress)
			{
				StandardExit();
				return false;
			}
			mTookSemaphore = GameStates.WaitForInteractionStateChangeSemaphore(Actor, ExitReason.Default);
			if (!mTookSemaphore)
			{
				StandardExit();
				return false;
			}
			if (!Actor.IsSelectable)
			{
				StandardExit();
				return false;
			}
			if (IntroTutorial.IsRunning && !IntroTutorial.AreYouExitingTutorial())
			{
				StandardExit();
				return false;
			}
			while (Gameflow.CurrentGameSpeed == Sims3.SimIFace.Gameflow.GameSpeed.Pause || MoveDialog.InProgress())
			{
				Simulator.Sleep(0u);
			}
			int careerOutfitIndex = Actor.SimDescription.CareerOutfitIndex;
			if (Actor.CurrentOutfitCategory == OutfitCategories.Career)
			{
				ArrayList outfits = Actor.SimDescription.GetOutfits(Actor.CurrentOutfitCategory);
				for (int i = 0; i < outfits.Count; i++)
				{
					if (Actor.CurrentOutfit.Key == (outfits[i] as SimOutfit).Key)
					{
						Actor.SimDescription.CareerOutfitIndex = i;
						break;
					}
				}
			}
			CASChangeReporter.Instance.ClearChanges();
			GameStates.TransitionToCASMirrorMode();
			CASLogic singleton = CASLogic.GetSingleton();
			SimDescription simDescription = Actor.SimDescription;
			float agingYearsSinceLastAgeTransition = simDescription.AgingYearsSinceLastAgeTransition;
			try
			{
				singleton.LoadSim(simDescription, Actor.CurrentOutfitCategory, 0);
				while (GameStates.NextInWorldStateId != InWorldState.SubState.LiveMode)
				{
					Simulator.Sleep(0u);
				}
				CASChangeReporter.Instance.SendChangedEvents(Actor);
				CASChangeReporter.Instance.ClearChanges();
				AnimateSim("NodAsApproval");
				AnimateSim("LeaveMirror");
			}
			finally
			{
				simDescription.AgingYearsSinceLastAgeTransition = agingYearsSinceLastAgeTransition;
			}
			if (Actor.CurrentOutfitCategory == OutfitCategories.Career)
			{
				Actor.SimDescription.CareerOutfitIndex = careerOutfitIndex;
			}
			StandardExit();
			Actor.RecreateOccupationOutfits();
			HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
			hudModel.NotifySimChanged(Actor.ObjectId);
			return true;
		}
	}

	private sealed class ChangeScaleColor : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, ChangeScaleColor>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.CurrentOutfitCategory == OutfitCategories.Singed || !a.SimDescription.IsMermaid || a.SimDescription.IsUsingMaternityOutfits || a.SimDescription.Age == CASAgeGenderFlags.Baby || a.OccultManager.DisallowClothesChange())
				{
					return false;
				}
				if (a.BuffManager.HasTransformBuff())
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(a.IsFemale, "Gameplay/Buffs/BuffTransformation:CantChangeClothesTooltip", a));
					return false;
				}
				if (a.OccupationAsPerformanceCareer != null && a.CurrentOutfitCategory == OutfitCategories.Career && a.CurrentOutfitIndex == 0)
				{
					greyedOutTooltipCallback = () => Localization.LocalizeString(a.IsFemale, "Gameplay/Objects/Dressers:UnableToModify", a);
					return false;
				}
				return true;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		private bool mTookSemaphore;

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		public override void Cleanup()
		{
			if (mTookSemaphore)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
			}
			base.Cleanup();
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			AnimateSim("ChangeAppearance");
			StartStages();
			if (Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress)
			{
				StandardExit();
				return false;
			}
			mTookSemaphore = GameStates.WaitForInteractionStateChangeSemaphore(Actor, ExitReason.Default);
			if (!mTookSemaphore)
			{
				StandardExit();
				return false;
			}
			if (!Actor.IsSelectable)
			{
				StandardExit();
				return false;
			}
			if (IntroTutorial.IsRunning && !IntroTutorial.AreYouExitingTutorial())
			{
				StandardExit();
				return false;
			}
			while (Gameflow.CurrentGameSpeed == Sims3.SimIFace.Gameflow.GameSpeed.Pause || MoveDialog.InProgress())
			{
				Simulator.Sleep(0u);
			}
			int careerOutfitIndex = Actor.SimDescription.CareerOutfitIndex;
			if (Actor.CurrentOutfitCategory == OutfitCategories.Career)
			{
				ArrayList outfits = Actor.SimDescription.GetOutfits(Actor.CurrentOutfitCategory);
				for (int i = 0; i < outfits.Count; i++)
				{
					if (Actor.CurrentOutfit.Key == (outfits[i] as SimOutfit).Key)
					{
						Actor.SimDescription.CareerOutfitIndex = i;
						break;
					}
				}
			}
			CASChangeReporter.Instance.ClearChanges();
			GameStates.TransitionToCASMermaidMode();
			CASLogic singleton = CASLogic.GetSingleton();
			SimDescription simDescription = Actor.SimDescription;
			float agingYearsSinceLastAgeTransition = simDescription.AgingYearsSinceLastAgeTransition;
			try
			{
				singleton.LoadSim(simDescription, Actor.CurrentOutfitCategory, 0);
				while (GameStates.NextInWorldStateId != InWorldState.SubState.LiveMode)
				{
					Simulator.Sleep(0u);
				}
				CASChangeReporter.Instance.SendChangedEvents(Actor);
				CASChangeReporter.Instance.ClearChanges();
				AnimateSim("NodAsApproval");
				AnimateSim("LeaveMirror");
			}
			finally
			{
				simDescription.AgingYearsSinceLastAgeTransition = agingYearsSinceLastAgeTransition;
			}
			if (Actor.CurrentOutfitCategory == OutfitCategories.Career)
			{
				Actor.SimDescription.CareerOutfitIndex = careerOutfitIndex;
			}
			StandardExit();
			Actor.RecreateOccupationOutfits();
			HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
			hudModel.NotifySimChanged(Actor.ObjectId);
			return true;
		}
	}

	private sealed class GussyUp : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, GussyUp>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.SimDescription.Child)
				{
					return !target.FaceMirror;
				}
				return true;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			AnimateSim("GussyUp");
			StartStages();
			bool flag = DoLoop(ExitReason.Default);
			AnimateSim("LeaveMirror");
			if (flag)
			{
				Actor.BuffManager.AddElement(BuffNames.Attractive, Origin.FromGussyUp);
			}
			EndCommodityUpdates(flag);
			StandardExit();
			return true;
		}
	}

	private sealed class PlayWithMirror : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, PlayWithMirror>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.SimDescription.Child)
				{
					return !target.FaceMirror;
				}
				if (a.SimDescription.TeenOrAbove)
				{
					return a.TraitManager.HasElement(TraitNames.Childish);
				}
				return false;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 8f;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			Actor.LookAtManager.DisableLookAts();
			AnimateSim("PlayWithMirror");
			StartStages();
			bool flag = DoLoop(ExitReason.Default);
			Actor.LookAtManager.EnableLookAts();
			EndCommodityUpdates(flag);
			AnimateSim("LeaveMirror");
			StandardExit();
			return flag;
		}

		public override void Cleanup()
		{
			if (!Actor.HasBeenDestroyed)
			{
				Actor.LookAtManager.EnableLookAts();
			}
			base.Cleanup();
		}
	}

	public class CheckSelfOutInMirror : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, CheckSelfOutInMirror>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (isAutonomous && Bartending.IsVenueNightlifeVenue(target.LotCurrent.GetMetaAutonomyType))
				{
					return false;
				}
				return true;
			}
		}

		[Tunable]
		private static float kInteractionTimeLength = 10f;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, showCompletionTime: false, selectable: true, visibleProgress: false);
			Stages = new List<Stage>(new Stage[1] { timedStage });
		}

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Actor.LookAtManager.DisableLookAts();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			AnimateSim("CheckSelfOutInMirror");
			StartStages();
			EventTracker.SendEvent(EventTypeId.kCheckedSelfOutInMirror, Actor, Target);
			bool succeeded = DoLoop(ExitReason.Default);
			EndCommodityUpdates(succeeded);
			AnimateSim("LeaveMirror");
			Actor.LookAtManager.EnableLookAts();
			StandardExit();
			return true;
		}

		public override void Cleanup()
		{
			if (!Actor.HasBeenDestroyed)
			{
				Actor.LookAtManager.EnableLookAts();
			}
			base.Cleanup();
		}
	}

	private sealed class CheckOutWrinkles : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, CheckOutWrinkles>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return MidlifeCrisisManager.IsHavingMidlifeCrisis(a.SimDescription);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Mirror.EnterStateMachine((Interaction<Sim, IMirror>)this);
			BeginCommodityUpdates();
			AnimateSim("CheckOutWrinkles");
			EndCommodityUpdates(succeeded: true);
			AnimateSim("LeaveMirror");
			StandardExit();
			return true;
		}
	}

	private sealed class StrangeReflection : Interaction<Sim, IMirror>
	{
		private sealed class Definition : InteractionDefinition<Sim, IMirror, StrangeReflection>
		{
			protected override bool Test(Sim a, IMirror target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Target.Route(this))
			{
				return false;
			}
			StandardEntry();
			Actor.PlaySoloAnimation("a_Buff_disgusted_repel_x", yield: true);
			StandardExit();
			return true;
		}
	}

	public SimQueue Line = new SimQueue(SimQueue.WaitLocation.HangAroundNearObject, 2);

	[Tunable]
	[TunableComment("Range: Positive floats.  Description: Amount of Sim minutes a Sim will wait in line before timing out and exiting.")]
	public static float kTimeToWaitInLine = 15f;

	[Tunable]
	private static LookAtTuning sLookAtTuning = new LookAtTuning();

	public abstract bool FaceMirror { get; }

	public override SimQueue SimLine => Line;

	public override LookAtTuning LookAtTuning => sLookAtTuning;

	public Mirror()
	{
	}

	public override void OnStartup()
	{
		AddInteraction(AdmireSelf.Singleton);
		AddInteraction(ChangeAppearance.Singleton);
		AddInteraction(PracticeSpeech.Singleton);
		AddInteraction(GussyUp.Singleton);
		AddInteraction(PlayWithMirror.Singleton);
		AddInteraction(CheckSelfOutInMirror.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP4))
		{
			AddInteraction(CheckOutWrinkles.Singleton);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP7))
		{
			AddInteraction(StrangeReflection.Singleton);
		}
		AddInteraction(ChangeScaleColor.Singleton);
	}

	public bool Route(InteractionInstance instance)
	{
		if (!Line.WaitForTurn(instance, SimQueue.WaitBehavior.DefaultEvict, ExitReason.Default, kTimeToWaitInLine))
		{
			return false;
		}
		Sim instanceActor = instance.InstanceActor;
		if (instanceActor.RouteToSlotAndCheckInUse(this, Slots.Hash("RoutingSlot_0")))
		{
			if (InUse)
			{
				instanceActor.AddExitReason(ExitReason.ObjectInUse);
				return false;
			}
			return true;
		}
		return false;
	}

	internal static void EnterStateMachine(Interaction<Sim, IMirror> ii)
	{
		ii.AcquireStateMachine("Mirror");
		ii.UseAutoParameter(TraitNames.Insane);
		ii.SetActorAndEnter("x", ii.Actor, "StepInFrontOfMirror");
		ii.SetActor("Mirror", ii.Target);
		ii.SetParameter("IsFaceMirror", ii.Target.FaceMirror);
	}

	public override float GetEnvironmentScore(Sim mSim)
	{
		if (mSim.TraitManager.HasElement(TraitNames.Snob))
		{
			return base.GetEnvironmentScore(mSim) + TraitTuning.SnobTraitEnvironmentBonusForMirror;
		}
		if (mSim.TraitManager.HasElement(TraitNames.Diva))
		{
			return base.GetEnvironmentScore(mSim) + TraitTuning.DivaTraitEnvironmentBonusForMirror;
		}
		return base.GetEnvironmentScore(mSim);
	}
}
