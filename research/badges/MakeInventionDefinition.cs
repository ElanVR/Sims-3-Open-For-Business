using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Spawners;
using Sims3.Gameplay.Objects.Toys;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Objects.HobbiesSkills.Inventing;

public class InventionWorkbench : GameObject, IInventionWorkbench, IDoNotAllowViewOnContainedObjects, IPetGuardable
{
	public enum InventResult
	{
		Nothing,
		Fire,
		Electrocution,
		Discovery
	}

	private sealed class Invent : Interaction<Sim, InventionWorkbench>, IOutfitChangeInteraction, IInteractionInstance
	{
		private sealed class Definition : InteractionDefinition<Sim, InventionWorkbench, Invent>
		{
			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.InUse)
				{
					return false;
				}
				if (target.mInventionProgress > 0f)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("UnableToInventWhileInProgress"));
					return false;
				}
				if (!target.HasEnoughScrap(kNumScrapsPerDiceRoll, a))
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NotEnoughScrapToInvent"));
					return false;
				}
				InventingSkill skill = a.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
				if (skill != null && skill.GetUndiscoveredInventions().Count == 0 && skill.ReachedMaxLevel())
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString(a.IsFemale, "NothingLeftToDiscover", a.SimDescription));
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				if (actor.SkillManager.GetSkillLevel(SkillNames.Inventing) > 0)
				{
					return LocalizeString("InventInteractionName");
				}
				return LocalizeString("DabbleInteractionName");
			}
		}

		private class InventIndefiniteStage : IndefiniteStage
		{
			public InventIndefiniteStage()
			{
			}

			public InventIndefiniteStage(string name, bool selectable)
				: base(name, selectable)
			{
			}

			public override ResourceKey GetIconKey()
			{
				return ResourceKey.CreatePNGKey("hud_interactions_stage_xall", 0u);
			}
		}

		private class InventUntilDiscoveryStage : SimpleStage
		{
			public bool bDiscoveryMade;

			public InventUntilDiscoveryStage()
			{
			}

			public InventUntilDiscoveryStage(string name)
				: base(name, float.MaxValue, null, showCompletionTime: false, selectable: true, visibleProgress: false)
			{
			}

			public override bool IsComplete(InteractionInstance instance)
			{
				return bDiscoveryMade;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private InventingSkill mInventSkill;

		private InventResult mInventResult;

		private InventionData mChosenInventionData;

		private Stage mIndefiniteStage;

		private InventUntilDiscoveryStage mInventUntilDiscoveryStage;

		private bool mDiscoverMagicGnome;

		private GameObject mStool;

		private List<Scrap> mScrapList = new List<Scrap>();

		private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

		public Sim.SwitchOutfitHelper SwitchOutfitHelper
		{
			get
			{
				return mSwitchOutfitHelper;
			}
			set
			{
				if (mSwitchOutfitHelper != value)
				{
					if (mSwitchOutfitHelper != null)
					{
						mSwitchOutfitHelper.Dispose();
					}
					mSwitchOutfitHelper = value;
				}
			}
		}

		public InventResult RollDiceForInventResult()
		{
			int skillLevel = mInventSkill.SkillLevel;
			int num = (Actor.HasTrait(TraitNames.Eccentric) ? kInventNumTicketsDiscoveryEccentric[skillLevel] : kInventNumTicketsDiscovery[skillLevel]);
			int num2 = ((!Actor.SimDescription.ChildOrBelow) ? kInventNumTicketsElectrocution[skillLevel] : 0);
			float[] randomList = new float[4]
			{
				kInventNumTicketsNothing[skillLevel],
				kInventNumTicketsFire[skillLevel],
				num2,
				num
			};
			InventResult inventResult = (InventResult)RandomUtil.GetWeightedIndex(randomList);
			if (inventResult == InventResult.Fire && Actor.SimDescription.IsPregnant)
			{
				inventResult = InventResult.Nothing;
			}
			return inventResult;
		}

		public void InventLoopCallback(StateMachineClient smc, LoopData ld)
		{
			mInventResult = RollDiceForInventResult();
			if (mInventResult == InventResult.Electrocution || mInventResult == InventResult.Fire)
			{
				Actor.AddExitReason(ExitReason.Finished);
				return;
			}
			if (mInventResult == InventResult.Nothing && !Target.ConsumeScrap(kNumScrapsPerDiceRoll, Actor))
			{
				ShowOutOfScrapTNSAndAddExitReason();
			}
			if (mInventResult == InventResult.Discovery)
			{
				mChosenInventionData = mInventSkill.PickInvention();
				if (mChosenInventionData == null)
				{
					if (mInventSkill.ReachedMaxLevel())
					{
						ShowHaveDiscoveredEverythingTNSAndAddExitReason();
						return;
					}
					if (!Target.ConsumeScrap(kNumScrapsPerDiceRoll, Actor))
					{
						ShowOutOfScrapTNSAndAddExitReason();
					}
				}
				else
				{
					if (RandomUtil.RandomChance01(kChanceOfGnomeDuringInvent))
					{
						mDiscoverMagicGnome = true;
					}
					AddSynchronousOneShotScriptEventHandler(104u, OnDiscoverEvents);
					AddSynchronousOneShotScriptEventHandler(101u, OnDiscoverEvents);
					AnimateSim("Discovered");
					if (mInventSkill.GetUndiscoveredInventions().Count == 0 && mInventSkill.ReachedMaxLevel())
					{
						ShowHaveDiscoveredEverythingTNSAndAddExitReason();
						return;
					}
					if (ActiveStage == mInventUntilDiscoveryStage)
					{
						return;
					}
					if (!Target.ConsumeScrap(kNumScrapsPerDiceRoll, Actor))
					{
						ShowOutOfScrapTNSAndAddExitReason();
					}
					else
					{
						AddSynchronousOneShotScriptEventHandler(103u, OnAnimationEvent);
						AnimateSim("Loop Invent");
					}
				}
			}
			Target.SwapToRandomDummyGeoState(isFrankensim: false);
		}

		private void OnDiscoverEvents(StateMachineClient smc, IEvent evt)
		{
			if (evt.EventId == 101)
			{
				Target.mDummyModel.UnParent();
				Target.mDummyModel.Destroy();
				Target.mDummyModel = null;
				if (mDiscoverMagicGnome)
				{
					MagicGnomeInventing gnome = Target.CreateMagicGnomeAndPutInInventory(null, Actor);
					ShowHaveDiscoveredGnomeTNSAndAddExitReason(gnome);
				}
				else if (mChosenInventionData != null)
				{
					GameObject invention = null;
					Target.CreateInventionAndAddToInventory(mChosenInventionData, Actor, isCheapToy: false, out invention);
					if (invention != null)
					{
						Actor.ShowTNSIfSelectable(TNSNames.inventDiscoveredSomething, invention, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription, invention.CatalogName);
						mInventSkill.KnownInventions.Add(mChosenInventionData.MedatorName);
						EventTracker.SendEvent(EventTypeId.kDiscoveredNewInvention, Actor, invention);
					}
				}
				if (ActiveStage == mInventUntilDiscoveryStage)
				{
					mInventUntilDiscoveryStage.bDiscoveryMade = true;
				}
				mChosenInventionData = null;
			}
			else if (evt.EventId == 104)
			{
				if (mDiscoverMagicGnome)
				{
					Target.mDummyModel.SetModel("magicGnomeInventorWalk", ProductVersion.EP2);
				}
				else if (mChosenInventionData != null)
				{
					Target.mDummyModel.SetModel(mChosenInventionData.MiniModelName, mChosenInventionData.ProdVersion);
				}
			}
		}

		public override void ConfigureInteraction()
		{
			List<Stage> list = new List<Stage>();
			string name;
			string name2;
			if (Actor.SkillManager.GetSkillLevel(SkillNames.Inventing) > 0)
			{
				name = LocalizeString("InventIndefiniteStage");
				name2 = LocalizeString("UntilDiscoveryStage");
			}
			else
			{
				name = LocalizeString("DabbleIndefiniteStage");
				name2 = LocalizeString("DabbleInteractionName");
			}
			mIndefiniteStage = new InventIndefiniteStage(name, selectable: true);
			mInventUntilDiscoveryStage = new InventUntilDiscoveryStage(name2);
			list.Add(mInventUntilDiscoveryStage);
			list.Add(mIndefiniteStage);
			SetStages(list);
		}

		protected override bool Run()
		{
			if (!Target.ReserveScrap(kNumScrapsPerDiceRoll, Actor, mScrapList))
			{
				return false;
			}
			if (!Target.RouteToWorkbench(Actor))
			{
				return false;
			}
			if (Target.mInventionProgress > 0f)
			{
				return false;
			}
			if (!Target.ConsumeScrap(mScrapList))
			{
				return false;
			}
			StandardEntry();
			mInventSkill = Actor.SkillManager.AddElement(SkillNames.Inventing) as InventingSkill;
			StartStages();
			EnterStateMachine("WorkbenchInvention", "Enter", "x", "workstation");
			if (Actor.SimDescription.Child)
			{
				mStool = GlobalFunctions.CreateObjectOutOfWorld("ChildStool") as GameObject;
				SetActor("stool", mStool);
			}
			AddSynchronousOneShotScriptEventHandler(103u, OnAnimationEvent);
			SetParameter("skillLevel", GetSkillLevelParam(mInventSkill));
			AnimateSim("Loop Invent");
			BeginCommodityUpdates();
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StartGainWithoutSkillMeter(SkillNames.Handiness, kHandinessSkillGainRateDuringInvent, addSkillIfNeeded: true);
			}
			bool flag = DoLoop(ExitReason.Default, InventLoopCallback, mCurrentStateMachine, kMinutesPerInventDiceRoll);
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StopSkillGain(SkillNames.Handiness);
			}
			EndCommodityUpdates(flag);
			if (mInventResult == InventResult.Electrocution)
			{
				if (Actor.SimDescription.IsRobot)
				{
					Actor.BuffManager.AddElement(BuffNames.Energized, Origin.FromInventionWorkbench);
				}
				else
				{
					BuffSinged.SingeViaInteraction(this, Origin.FromInventionWorkbench);
					FireManager.SimShockedBy(Actor, Target);
				}
				AnimateSim("Exit Electrocute");
			}
			else if (mInventResult == InventResult.Fire)
			{
				AddSynchronousOneShotScriptEventHandler(102u, OnAnimationEvent);
				AnimateSim("Exit Explode");
			}
			else
			{
				AnimateSim("Exit");
			}
			Target.CleanupDummyModel();
			StandardExit();
			return flag;
		}

		private void OnAnimationEvent(StateMachineClient smc, IEvent evt)
		{
			if (evt.EventId != 101)
			{
				if (evt.EventId == 102)
				{
					Actor.BuffManager.AddElement(BuffNames.OnFire, Origin.FromInventionWorkbench);
				}
				else if (evt.EventId == 103)
				{
					Target.mDummyModel = GlobalFunctions.CreateObject("genericInvention", ProductVersion.EP2, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) as GameObject;
					Target.mDummyModel.ParentToSlot(Target, Slot.ContainmentSlot_0);
				}
			}
		}

		public override void Cleanup()
		{
			if (StandardEntryCalled)
			{
				if (Actor.SimDescription.TeenOrAbove)
				{
					Actor.SkillManager.StopSkillGain(SkillNames.Handiness);
				}
				Target.CleanupDummyModel();
				if (Target.GetContainedObject(Slot.ContainmentSlot_0) is GameObject gameObject)
				{
					gameObject.UnParent();
					gameObject.Destroy();
					GameObject gameObject2 = null;
				}
			}
			if (mStool != null)
			{
				mStool.Destroy();
				mStool = null;
			}
			if (mScrapList != null && mScrapList.Count > 0)
			{
				Target.UnReserveScrap(mScrapList, Actor);
			}
			base.Cleanup();
		}

		private void ShowOutOfScrapTNSAndAddExitReason()
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventOutOfScrap, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription);
			Actor.AddExitReason(ExitReason.Finished);
		}

		private void ShowHaveDiscoveredEverythingTNSAndAddExitReason()
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventEverythingDiscovered, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription);
			Actor.AddExitReason(ExitReason.Finished);
		}

		private void ShowHaveDiscoveredGnomeTNSAndAddExitReason(MagicGnomeInventing gnome)
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventGnomeMadeDuringInvent, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription, gnome);
			Actor.AddExitReason(ExitReason.Finished);
		}
	}

	public abstract class MakeInventionBase : Interaction<Sim, InventionWorkbench>
	{
		public class MakeInventionStage : Stage
		{
			private MakeInventionBase mInteractionInstance;

			public override string Name => mInteractionInstance.GetInteractionName();

			public override bool Selectable => false;

			public override bool VisibleProgress => true;

			public MakeInventionStage()
			{
			}

			public MakeInventionStage(MakeInventionBase instance)
			{
				mInteractionInstance = instance;
			}

			public override float TotalTime()
			{
				return mInteractionInstance.mTotalTime;
			}

			public override float TimeRemaining(InteractionInstance instance)
			{
				return TotalTime() * (1f - PortionComplete(instance));
			}

			public override bool IsComplete(InteractionInstance instance)
			{
				return false;
			}

			public override float PortionComplete(InteractionInstance instance)
			{
				return mInteractionInstance.Target.mInventionProgress;
			}

			public override void Start()
			{
			}
		}

		protected float mTotalTime;

		protected MakeInventionStage mMakeInventionStage;

		protected float mTimeUntilModelSwap;

		protected InventingSkill mInventSkill;

		protected float GetTimeForNextModelChange()
		{
			return RandomUtil.GetFloat(kMinTimeForModelSwapDuringMakeInteraction, kMaxTimeForModelSwapDuringMakeInteraction);
		}
	}

	public class MakeInvention : MakeInventionBase
	{
		public class Definition : InteractionDefinition<Sim, InventionWorkbench, MakeInvention>
		{
			public InventionData ChosenData;

			public bool MakeMany;

			public bool IsContinuation;

			public bool IsCheapToy;

			public Definition()
			{
			}

			public Definition(InventionData data, bool makeMany, bool isContinuation, bool isCheapToy)
			{
				ChosenData = data;
				MakeMany = makeMany;
				IsContinuation = isContinuation;
				IsCheapToy = isCheapToy;
			}

			public override string[] GetPath(bool isFemale)
			{
				if (IsContinuation)
				{
					return new string[0];
				}
				return new string[2]
				{
					GetMakePath(),
					GetInventionTypePath()
				};
			}

			private string GetMakePath()
			{
				if (!MakeMany)
				{
					return LocalizeString("MakeInteractionPath");
				}
				return LocalizeString("MakeManyInteractionPath");
			}

			protected virtual string GetInventionTypePath()
			{
				string text = ((!IsCheapToy) ? kInventionTypePathKeys[(int)ChosenData.InventType] : "CheapToy");
				return LocalizeString("MakeInteractionPath" + text);
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				if (IsContinuation)
				{
					return LocalizeString("Continue", ChosenData.GetCatalogName(), target.GetRoundedPercentComplete());
				}
				return LocalizeString("MakeInteractionName", ChosenData.GetCatalogName(), ChosenData.GetScrapCost(actor, IsCheapToy));
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, InventionWorkbench target, List<InteractionObjectPair> results)
			{
				InventingSkill skill = actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
				if (skill == null || target.mIsMakingFrankensim)
				{
					return;
				}
				InventionData value = null;
				if (target.mInventionProgress > 0f && !target.mIsMakingFrankensim)
				{
					if (InventingSkill.kInventionDataMap.TryGetValue(target.mInventionKey, out value))
					{
						results.Add(new InteractionObjectPair(new Definition(value, makeMany: false, isContinuation: true, target.mIsMakingCheapToy), iop.Target));
					}
					return;
				}
				foreach (string knownInvention in skill.KnownInventions)
				{
					if (InventingSkill.kInventionDataMap.TryGetValue(knownInvention, out value))
					{
						results.Add(new InteractionObjectPair(new Definition(value, makeMany: true, isContinuation: false, isCheapToy: false), iop.Target));
						results.Add(new InteractionObjectPair(new Definition(value, makeMany: false, isContinuation: false, isCheapToy: false), iop.Target));
						if (value.InventType == InventionType.Toy)
						{
							results.Add(new InteractionObjectPair(new Definition(value, makeMany: true, isContinuation: false, isCheapToy: true), iop.Target));
							results.Add(new InteractionObjectPair(new Definition(value, makeMany: false, isContinuation: false, isCheapToy: true), iop.Target));
						}
					}
				}
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.InUse || target.mIsMakingFrankensim)
				{
					return false;
				}
				if (IsContinuation)
				{
					if (target.mIsMakingFrankensim)
					{
						return false;
					}
					InventingSkill skill = a.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
					if (!skill.KnownInventions.Contains(target.mInventionKey))
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("DoNotKnowHowToMake", a.SimDescription));
						return false;
					}
				}
				else if (!target.HasEnoughScrap(ChosenData.GetScrapCost(a, IsCheapToy), a))
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NotEnoughScrapToInvent"));
					return false;
				}
				return true;
			}
		}

		public static readonly string[] kInventionTypePathKeys = new string[3] { "Widget", "Toy", "Invention" };

		protected InventionData mCurData;

		protected bool mMakeMany;

		protected bool mFinalModelShown;

		protected bool mMakingGnome;

		protected bool mIsCheapToy;

		private GameObject mStool;

		private List<Scrap> mScrapList = new List<Scrap>();

		public static readonly InteractionDefinition Singleton = new Definition();

		public override void ConfigureInteraction()
		{
			Definition definition = InteractionDefinition as Definition;
			mCurData = definition.ChosenData;
			mMakeMany = definition.MakeMany;
			mIsCheapToy = definition.IsCheapToy;
			List<Stage> list = new List<Stage>();
			mMakeInventionStage = new MakeInventionStage(this);
			list.Add(mMakeInventionStage);
			SetStages(list);
		}

		public override string GetInteractionName()
		{
			if (mCurData != null)
			{
				if (mMakeMany)
				{
					return LocalizeString("MakeManyInteractionQueue", mCurData.GetCatalogName());
				}
				return LocalizeString("MakeInteractionQueue", mCurData.GetCatalogName());
			}
			InteractionInstanceParameters parameters = GetInteractionParameters();
			return InteractionDefinition.GetInteractionName(ref parameters);
		}

		protected override bool Run()
		{
			if (Target.mInventionProgress == 0f && !Target.ReserveScrap(mCurData.GetScrapCost(Actor, mIsCheapToy), Actor, mScrapList))
			{
				return false;
			}
			if (!Target.RouteToWorkbench(Actor))
			{
				return false;
			}
			mInventSkill = Actor.SkillManager.AddElement(SkillNames.Inventing) as InventingSkill;
			bool flag = Target.mInventionProgress > 0f;
			Definition definition = InteractionDefinition as Definition;
			mMakeMany = definition.MakeMany;
			if (flag)
			{
				string mInventionKey = Target.mInventionKey;
				mMakeMany = false;
				if (!InventingSkill.kInventionDataMap.TryGetValue(mInventionKey, out mCurData))
				{
					return false;
				}
				if (Target.mDummyModel == null)
				{
					return false;
				}
			}
			else
			{
				if (Target.mDummyModel != null)
				{
					Target.CleanupDummyModel();
				}
				mCurData = definition.ChosenData;
				Target.mInventionKey = mCurData.MedatorName;
				Target.mInventionProgress = 0f;
				Target.mIsMakingCheapToy = mIsCheapToy;
				if (!Target.ConsumeScrap(mScrapList))
				{
					ShowOutOfScrapTNS();
					return false;
				}
			}
			if (Target.mWasFinishedByGnome)
			{
				ShowGnomeFinishedInventionTNS();
			}
			StandardEntry();
			StartStages();
			mTimeUntilModelSwap = GetTimeForNextModelChange();
			EnterStateMachine("WorkbenchInvention", "Enter", "x", "workstation");
			if (Actor.SimDescription.Child)
			{
				mStool = GlobalFunctions.CreateObjectOutOfWorld("ChildStool") as GameObject;
				SetActor("stool", mStool);
			}
			SetParameter("shouldSwipe", !flag);
			SetParameter("skillLevel", GetSkillLevelParam(mInventSkill));
			if (!flag)
			{
				AddSynchronousOneShotScriptEventHandler(103u, OnAnimationEvent);
			}
			mTotalTime = GetTimeToCompletion();
			AnimateSim("Loop Invent");
			BeginCommodityUpdates();
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StartGainWithoutSkillMeter(SkillNames.Handiness, kHandinessSkillGainRateDuringMake, addSkillIfNeeded: true);
			}
			bool flag2 = DoLoop(ExitReason.Default, MakeLoopCallback, mCurrentStateMachine);
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StopSkillGain(SkillNames.Handiness);
			}
			EndCommodityUpdates(flag2);
			if (Target.mInventionProgress == 0f && Target.mDummyModel != null)
			{
				Target.mDummyModel.FadeOut(yield: false, destroyObject: true);
				Target.mDummyModel = null;
			}
			AnimateSim("Exit");
			StandardExit();
			return flag2;
		}

		public void MakeLoopCallback(StateMachineClient smc, LoopData ld)
		{
			Target.mInventionProgress += ld.mDeltaTime / mTotalTime;
			if (Target.mInventionProgress >= 1f)
			{
				AddSynchronousOneShotScriptEventHandler(101u, OnAnimationEvent);
				AnimateSim("Swipe");
				if (mMakeMany && !mMakingGnome)
				{
					if (!Target.ConsumeScrap(mCurData.GetScrapCost(Actor, mIsCheapToy), Actor))
					{
						ShowOutOfScrapTNS();
						Actor.AddExitReason(ExitReason.Finished);
						return;
					}
					AddSynchronousOneShotScriptEventHandler(103u, OnAnimationEvent);
					SetParameter("skillLevel", GetSkillLevelParam(mInventSkill));
					AnimateSim("Loop Invent");
					mFinalModelShown = false;
					mTimeUntilModelSwap = GetTimeForNextModelChange();
				}
				else
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
			}
			else
			{
				if (mFinalModelShown)
				{
					return;
				}
				if (Target.mInventionProgress >= kShowFinalModelPercent)
				{
					string modelName = mCurData.MiniModelName;
					ProductVersion version = mCurData.ProdVersion;
					Slot slotName = mCurData.FinalModelSlot;
					if (RandomUtil.RandomChance01(kChanceOfGnomeDuringMake))
					{
						mMakingGnome = true;
						modelName = "magicGnomeInventorWalk";
						version = ProductVersion.EP2;
						slotName = Slot.ContainmentSlot_0;
					}
					Target.mDummyModel.UnParent();
					Target.mDummyModel.ParentToSlot(Target, slotName);
					Target.mDummyModel.SetModel(modelName, version);
					mFinalModelShown = true;
				}
				else
				{
					mTimeUntilModelSwap -= ld.mDeltaTime;
					if (mTimeUntilModelSwap <= 0f)
					{
						Target.SwapToRandomDummyGeoState(isFrankensim: false);
						mTimeUntilModelSwap = GetTimeForNextModelChange();
					}
				}
			}
		}

		private void OnAnimationEvent(StateMachineClient smc, IEvent evt)
		{
			if (evt.EventId == 101)
			{
				Target.mDummyModel.UnParent();
				Target.mDummyModel.Destroy();
				Target.mDummyModel = null;
				Target.mInventionProgress = 0f;
				Target.mWasFinishedByGnome = false;
				if (mMakingGnome)
				{
					MagicGnomeInventing magicGnomeInventing = Target.CreateMagicGnomeAndPutInInventory(mCurData, Actor);
					if (magicGnomeInventing != null)
					{
						ShowGnomeMadeTNS(magicGnomeInventing);
					}
					return;
				}
				GameObject invention = null;
				Target.CreateInventionAndAddToInventory(mCurData, Actor, mIsCheapToy, out invention);
				if (invention != null)
				{
					Actor.ShowTNSIfSelectable(TNSNames.InventMakeInventionMade, Actor, invention, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription, invention.CatalogName);
				}
			}
			else if (evt.EventId == 103)
			{
				Target.mDummyModel = GlobalFunctions.CreateObject("genericInvention", ProductVersion.EP2, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) as GameObject;
				Target.mDummyModel.ParentToSlot(Target, Slot.ContainmentSlot_0);
			}
		}

		private void ShowOutOfScrapTNS()
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventMakeOutOfScrap, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription);
		}

		private void ShowGnomeFinishedInventionTNS()
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventGnomeFinishedInvention, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription);
		}

		private void ShowGnomeMadeTNS(MagicGnomeInventing gnome)
		{
			Actor.ShowTNSIfSelectable(TNSNames.InventGnomeMadeDuringMake, Target, Actor, null, Actor.IsFemale, Actor.IsFemale, Actor.SimDescription, gnome);
		}

		private float GetTimeToCompletion()
		{
			InventingSkill skill = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
			float num = MathHelpers.LinearInterpolate(mCurData.SkillLevelRequired, skill.MaxSkillLevel, mCurData.MaxTimeToMake, mCurData.MinTimeToMake, skill.SkillLevel);
			float num2 = 0f;
			if (mCurData.InventType == InventionType.Widget && skill.OppWidgetWonderCompleted)
			{
				num2 += num * kWidgetWonderTimeBoost;
			}
			if (skill.OppMasterInventorCompleted)
			{
				num2 += num * kMasterInventorTimeBoost;
			}
			if (Actor.HasTrait(TraitNames.Eccentric))
			{
				num2 += num * kEccentricTraitTimeBoost;
			}
			if (mIsCheapToy)
			{
				num2 += num * kCheapToyTimeBoost;
			}
			num -= num2;
			if (num <= 0f)
			{
				num = mCurData.MinTimeToMake;
			}
			return num;
		}

		public override void Cleanup()
		{
			if (StandardEntryCalled && Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StopSkillGain(SkillNames.Handiness);
			}
			if (mStool != null)
			{
				mStool.Destroy();
				mStool = null;
			}
			if (mScrapList != null && mScrapList.Count > 0)
			{
				Target.UnReserveScrap(mScrapList, Actor);
			}
			base.Cleanup();
		}
	}

	private sealed class MakeFrankensim : MakeInventionBase
	{
		private sealed class Definition : InteractionDefinition<Sim, InventionWorkbench, MakeFrankensim>
		{
			public bool MakeFemale;

			public bool RecipeKnown;

			public bool IsContinuation;

			public Definition()
			{
			}

			public Definition(bool recipeKnown, bool makeFemale, bool isContinuation)
			{
				MakeFemale = makeFemale;
				RecipeKnown = recipeKnown;
				IsContinuation = isContinuation;
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.InUse)
				{
					return false;
				}
				bool flag = a.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing)?.OppKnowFrankensimRecipeCompleted ?? false;
				if (target.mInventionProgress > 0f)
				{
					if (target.mIsMakingFrankensim)
					{
						if (a.SimDescription.SimDescriptionId == target.mFrankenSimInventorSimId)
						{
							return true;
						}
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("CantContinueOtherSimsMysteryInvention"));
						return false;
					}
					return false;
				}
				if (flag)
				{
					if (HasFrankensimIngredients(a, target))
					{
						return true;
					}
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("MissingFrankensimIngredients"));
					return false;
				}
				if (SimHasMysteryInventionIngredients(a))
				{
					return true;
				}
				return false;
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				bool flag = actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing)?.OppKnowFrankensimRecipeCompleted ?? false;
				if (target.mInventionProgress > 0f)
				{
					if (flag)
					{
						string text = LocalizeString("MakeFrankensim");
						return LocalizeString("Continue", text, target.GetRoundedPercentComplete());
					}
					return LocalizeString("ContinueMysteryObject", target.GetRoundedPercentComplete());
				}
				if (flag)
				{
					if (!MakeFemale)
					{
						return Localization.LocalizeString("Ui/Tooltip/CAS/Basics:Male");
					}
					return Localization.LocalizeString("Ui/Tooltip/CAS/Basics:Female");
				}
				return LocalizeString("MakeMysteryInvention");
			}

			public override string[] GetPath(bool isFemale)
			{
				if (IsContinuation || !RecipeKnown)
				{
					return new string[0];
				}
				return new string[3]
				{
					LocalizeString("MakeInteractionPath"),
					LocalizeString("MakeInteractionPath" + MakeInvention.kInventionTypePathKeys[2]),
					LocalizeString("MakeFrankensim")
				};
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, InventionWorkbench target, List<InteractionObjectPair> results)
			{
				bool flag = actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing)?.OppKnowFrankensimRecipeCompleted ?? false;
				if (target.mInventionProgress > 0f && target.mIsMakingFrankensim)
				{
					results.Add(new InteractionObjectPair(new Definition(flag, target.mIsMakingFemaleFrankensim, isContinuation: true), iop.Target));
				}
				else if (flag)
				{
					results.Add(new InteractionObjectPair(new Definition(recipeKnown: true, makeFemale: false, isContinuation: false), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(recipeKnown: true, makeFemale: true, isContinuation: false), iop.Target));
				}
				else if (SimHasMysteryInventionIngredients(actor))
				{
					results.Add(new InteractionObjectPair(new Definition(recipeKnown: false, RandomUtil.CoinFlip(), isContinuation: false), iop.Target));
				}
			}
		}

		private bool mMakeFemale;

		private Sim mFrankensim;

		private bool mRecipeKnown;

		private string mOpportunityName;

		[Tunable]
		[TunableComment("Amount of time it takes to make Frankensim")]
		private static int kTimeToMakeFrankensim = 60;

		public static readonly InteractionDefinition Singleton = new Definition();

		public override string GetInteractionName()
		{
			InventingSkill skill = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
			if (skill != null && skill.OppKnowFrankensimRecipeCompleted)
			{
				string text = LocalizeString("MakeFrankensim");
				return LocalizeString("MakeInteractionQueue", text);
			}
			return LocalizeString("MakeMysteryInvention");
		}

		public override void ConfigureInteraction()
		{
			mRecipeKnown = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing)?.OppKnowFrankensimRecipeCompleted ?? false;
			if (!mRecipeKnown)
			{
				Opportunity opportunity = Actor.OpportunityManager.GetOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4);
				if (opportunity != null)
				{
					mOpportunityName = opportunity.Name;
				}
			}
			List<Stage> list = new List<Stage>();
			mMakeInventionStage = new MakeInventionStage(this);
			list.Add(mMakeInventionStage);
			SetStages(list);
		}

		protected override bool Run()
		{
			if (!Target.RouteToWorkbench(Actor))
			{
				return false;
			}
			mMakeFemale = Target.mIsMakingFemaleFrankensim;
			mInventSkill = Actor.SkillManager.AddElement(SkillNames.Inventing) as InventingSkill;
			bool flag = Target.mInventionProgress > 0f;
			if (!flag)
			{
				Definition definition = InteractionDefinition as Definition;
				mMakeFemale = definition.MakeFemale;
				Target.mIsMakingFemaleFrankensim = mMakeFemale;
				ConsumeIngredients();
			}
			StandardEntry();
			Target.mIsMakingFrankensim = true;
			Target.mFrankenSimInventorSimId = Actor.SimDescription.SimDescriptionId;
			StartStages();
			mTimeUntilModelSwap = GetTimeForNextModelChange();
			EnterStateMachine("WorkbenchInvention", "Enter", "x", "workstation");
			SetParameter("shouldSwipe", !flag);
			SetParameter("skillLevel", GetSkillLevelParam(mInventSkill));
			if (!flag)
			{
				AddSynchronousOneShotScriptEventHandler(103u, OnAnimationEvent);
			}
			mTotalTime = GetTimeToCompletion();
			AnimateSim("Loop Invent");
			BeginCommodityUpdates();
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StartGainWithoutSkillMeter(SkillNames.Handiness, kHandinessSkillGainRateDuringMake, addSkillIfNeeded: true);
			}
			bool flag2 = DoLoop(ExitReason.Default, MakeLoopCallback, mCurrentStateMachine);
			if (Actor.SimDescription.TeenOrAbove)
			{
				Actor.SkillManager.StopSkillGain(SkillNames.Handiness);
			}
			EndCommodityUpdates(flag2);
			AnimateSim("Exit");
			if (!mRecipeKnown && !Actor.OpportunityManager.HasOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4))
			{
				Target.ScrapCurrentInvention();
			}
			if (Target.mInventionProgress >= 1f)
			{
				Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal, Gameflow.SetGameSpeedContext.Gameplay);
				RouteAwayFromTable();
				Target.mDummyModel.UnParent();
				Target.mDummyModel.Destroy();
				Target.mDummyModel = null;
				Target.mInventionProgress = 0f;
				Target.mIsMakingFrankensim = false;
				Target.mFrankenSimInventorSimId = 0uL;
				Target.mIsMakingFemaleFrankensim = false;
				Target.mWasFinishedByGnome = false;
				Target.mIsMakingCheapToy = false;
				CASAgeGenderFlags gender = (mMakeFemale ? CASAgeGenderFlags.Female : CASAgeGenderFlags.Male);
				mFrankensim = OccultFrankenstein.CreateFrankenStein(Actor, gender);
				mFrankensim.FadeOut(yield: false, destroyObject: false, 0f);
				mFrankensim.GreetSimOnLot(Target.LotCurrent);
				mFrankensim.SetPosition(Target, Slot.RoutingSlot_1);
				mFrankensim.SetForward(Slots.GetForwardOfSlot(Target.ObjectId, Slot.RoutingSlot_1) * -1f);
				mFrankensim.AddToWorld();
				InventingSkill skill = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
				if (!skill.OppKnowFrankensimRecipeCompleted)
				{
					EventTracker.SendEvent(EventTypeId.kDiscoveredNewInvention, Actor, mFrankensim);
				}
				mCurrentStateMachine = StateMachineClient.Acquire(mFrankensim, "WorkbenchFrankensim", AnimationPriority.kAPDefault);
				SetActor("workstation", Target);
				SetActor("x", mFrankensim);
				SetActor("y", Actor);
				AddSynchronousOneShotScriptEventHandler(101u, OnAnimationEvent);
				EnterState("x", "Enter");
				AnimateSim("Exit");
				OccultFrankenstein.AdoptFrankenSim(Actor, mFrankensim);
				skill.KnowsFrankensimRecipe = true;
				skill.TestForNewLifetimeOpp();
				EventTracker.SendEvent(EventTypeId.kFrankensimLearned, Actor);
			}
			StandardExit();
			return flag2;
		}

		private void OnAnimationEvent(StateMachineClient smc, IEvent evt)
		{
			if (evt.EventId == 101)
			{
				if (mFrankensim != null)
				{
					mFrankensim.FadeIn(yield: false, 2f);
				}
			}
			else if (evt.EventId == 103)
			{
				Target.mDummyModel = GlobalFunctions.CreateObject("frankensimInvention", ProductVersion.EP2, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, null) as GameObject;
				Target.mDummyModel.ParentToSlot(Target, Slot.ContainmentSlot_0);
				Target.SwapToRandomDummyGeoState(isFrankensim: true);
			}
		}

		public void MakeLoopCallback(StateMachineClient smc, LoopData ld)
		{
			Target.mInventionProgress += ld.mDeltaTime / mTotalTime;
			if (!mRecipeKnown && !Actor.OpportunityManager.HasOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4))
			{
				Actor.AddExitReason(ExitReason.CanceledByScript);
				Actor.ShowTNSIfSelectable(TNSNames.ExitMakeMysteryInventionDueToOpportunityCanceled, Actor, Target, Actor.SimDescription, mOpportunityName);
			}
			if (Target.mInventionProgress >= 1f)
			{
				Actor.AddExitReason(ExitReason.Finished);
				return;
			}
			mTimeUntilModelSwap -= ld.mDeltaTime;
			if (mTimeUntilModelSwap <= 0f)
			{
				Target.SwapToRandomDummyGeoState(isFrankensim: true);
				mTimeUntilModelSwap = GetTimeForNextModelChange();
			}
		}

		private float GetTimeToCompletion()
		{
			InventingSkill skill = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
			float num = kTimeToMakeFrankensim;
			float num2 = 0f;
			if (skill.OppMasterInventorCompleted)
			{
				num2 += num * kMasterInventorTimeBoost;
			}
			num -= num2;
			if (num <= 0f)
			{
				num = kTimeToMakeFrankensim;
			}
			return num;
		}

		private static bool HasFrankensimIngredients(Sim s, InventionWorkbench target)
		{
			int num = s.Inventory.AmountIn<Metal>(PalladiumTestFunction);
			if (num < InventingSkill.kNumFrankensimIngredients_Palladium)
			{
				return false;
			}
			num = s.Inventory.AmountIn<Gem>(DiamondTestFunction);
			if (num < InventingSkill.kNumFrankensimIngredients_Diamonds)
			{
				return false;
			}
			num = s.Inventory.AmountIn<LifeFruit>();
			if (num < InventingSkill.kNumFrankensimIngredients_LifeFruit)
			{
				return false;
			}
			if (target.HasEnoughScrap(InventingSkill.kNumFrankensimIngredients_Scrap, s))
			{
				return true;
			}
			return false;
		}

		public static bool PalladiumTestFunction(IGameObject obj, object customData)
		{
			Metal metal = obj as Metal;
			return metal.Guid == RockGemMetal.Palladium;
		}

		public static bool DiamondTestFunction(IGameObject obj, object customData)
		{
			Gem gem = obj as Gem;
			if (gem.Guid == RockGemMetal.Pink)
			{
				return gem.CutName == "Heart";
			}
			return false;
		}

		public bool ConsumeIngredients()
		{
			if (mRecipeKnown)
			{
				if (!HasFrankensimIngredients(Actor, Target))
				{
					return false;
				}
				Actor.Inventory.RemoveUpToNumberOfType(typeof(Metal), InventingSkill.kNumFrankensimIngredients_Palladium, PalladiumTestFunction, null, null, bDoDelete: true);
				Actor.Inventory.RemoveUpToNumberOfType(typeof(Gem), InventingSkill.kNumFrankensimIngredients_Diamonds, DiamondTestFunction, null, null, bDoDelete: true);
				Actor.Inventory.RemoveUpToNumberOfType(typeof(LifeFruit), InventingSkill.kNumFrankensimIngredients_LifeFruit, null, null, null, bDoDelete: true);
				Target.ConsumeScrap(InventingSkill.kNumFrankensimIngredients_Scrap, Actor);
				return true;
			}
			return true;
		}

		private static bool SimHasMysteryInventionIngredients(Sim a)
		{
			if (a.OpportunityManager == null)
			{
				return false;
			}
			return a.OpportunityManager.HasOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4);
		}

		private bool RouteAwayFromTable()
		{
			ExitReason exitReason = Actor.ExitReason;
			Actor.ClearExitReasons();
			Route route = Actor.CreateRoute();
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mCenterPoint = Target.Position;
			radialRangeDestination.mFacingPreference = RouteOrientationPreference.TowardsObject;
			radialRangeDestination.mfMinRadius = 2f;
			radialRangeDestination.mfMaxRadius = 4f;
			radialRangeDestination.mConeVector = Target.ForwardVector;
			radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(30f);
			radialRangeDestination.mTargetObject = Target;
			radialRangeDestination.ScoreFunctionWeights[2] = 1f;
			radialRangeDestination.Weight = 100f;
			route.AddDestination(radialRangeDestination);
			RadialRangeDestination radialRangeDestination2 = new RadialRangeDestination();
			radialRangeDestination2.mCenterPoint = Target.Position;
			radialRangeDestination2.mFacingPreference = RouteOrientationPreference.TowardsObject;
			radialRangeDestination2.mfMinRadius = 2f;
			radialRangeDestination2.mfMaxRadius = 10f;
			radialRangeDestination2.mConeVector = Target.ForwardVector;
			radialRangeDestination2.mTargetObject = Target;
			radialRangeDestination2.ScoreFunctionWeights[2] = 1f;
			radialRangeDestination2.Weight = 1f;
			route.AddDestination(radialRangeDestination2);
			route.SetValidRooms(Target.LotCurrent.LotId, new int[1] { Target.RoomId });
			route.Plan();
			bool result = Actor.DoRoute(route);
			Actor.AddExitReason(exitReason);
			return result;
		}
	}

	private sealed class Workbench_OpenInventory : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, InventionWorkbench, Workbench_OpenInventory>
		{
			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
				if (hudModel.SecondaryInventory != null && hudModel.SecondaryInventory == target.InventoryComp.InventoryUIModel)
				{
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				return LocalizeString("OpenInteractionName");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			HudModel.OpenObjectInventoryForOwner(Target);
			return true;
		}
	}

	public class Restock : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, Restock>
		{
			public int NumScraps = 1;

			public Definition()
			{
			}

			public Definition(int numScraps)
			{
				NumScraps = numScraps;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { LocalizeString("RestockInteractionPath") };
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, InventionWorkbench target, List<InteractionObjectPair> results)
			{
				for (int i = 0; i < kRestockNumScraps.Length; i++)
				{
					results.Add(new InteractionObjectPair(new Definition(kRestockNumScraps[i]), iop.Target));
				}
			}

			protected override string GetInteractionName(Sim a, InventionWorkbench target, InteractionObjectPair interaction)
			{
				return LocalizeString("RestockSubPieMenu", NumScraps, GetScrapCost(NumScraps));
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (GetScrapCost(NumScraps) > a.FamilyFunds)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NotEnoughMoney"));
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			if (Scrap.CreateAndAddToInventory(Target, definition.NumScraps, countTowardsNumCollected: false))
			{
				Actor.ModifyFunds(-GetScrapCost(definition.NumScraps));
			}
			return true;
		}

		protected static int GetScrapCost(int numUnits)
		{
			return (int)Math.Floor((float)numUnits * (float)Scrap.kScrapUnitValue * kScrapCostMultiplyer);
		}
	}

	private sealed class ScrapInvention : ImmediateInteraction<Sim, InventionWorkbench>
	{
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, ScrapInvention>
		{
			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.mInventionProgress > 0f && !target.InUse)
				{
					if (target.mIsMakingFrankensim && a.SimDescription.SimDescriptionId != target.mFrankenSimInventorSimId)
					{
						SimDescription simDescription = SimDescription.Find(target.mFrankenSimInventorSimId);
						if (simDescription != null && simDescription.DeathStyle == SimDescription.DeathType.None && simDescription.CreatedSim != null && simDescription.CreatedSim.OpportunityManager != null && simDescription.CreatedSim.OpportunityManager.HasOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4))
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("CantScrapOtherPersonsFrankensim", a.SimDescription));
							return false;
						}
					}
					return true;
				}
				return false;
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				if (target.mIsMakingFrankensim)
				{
					InventingSkill skill = actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
					if (skill != null && !skill.OppKnowFrankensimRecipeCompleted)
					{
						return LocalizeString("ScrapMysteryInvention");
					}
				}
				return LocalizeString("ScrapInventionInteractionName");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.mIsMakingFrankensim)
			{
				Opportunity opportunity = Actor.OpportunityManager.GetOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4);
				if (opportunity != null)
				{
					if (!TwoButtonDialog.Show(LocalizeString(Actor.IsFemale, "ConfirmScrapMysteryInvention", Actor.SimDescription, opportunity.Name), LocalizationHelper.Yes, LocalizationHelper.No))
					{
						return false;
					}
					Actor.OpportunityManager.CancelOpportunity(OpportunityNames.EP2_SkillInventing_Frankensim4);
				}
			}
			Target.ScrapCurrentInvention();
			return true;
		}
	}

	private sealed class DEBUGSpawnInvention : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, DEBUGSpawnInvention>
		{
			public InventionData ChosenData;

			public Definition()
			{
			}

			public Definition(InventionData data)
			{
				ChosenData = data;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					GetMakePath(),
					GetInventionTypePath()
				};
			}

			private string GetMakePath()
			{
				return LocalizeString("DebugSpawnInteractionPath");
			}

			private string GetInventionTypePath()
			{
				return LocalizeString("MakeInteractionPath" + kInventionTypePathKeys[(int)ChosenData.InventType]);
			}

			protected override string GetInteractionName(Sim actor, InventionWorkbench target, InteractionObjectPair iop)
			{
				return LocalizeString("MakeInteractionName", ChosenData.MedatorName, ChosenData.GetScrapCost(actor, isCheapToy: false));
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, InventionWorkbench target, List<InteractionObjectPair> results)
			{
				foreach (InventionData value in InventingSkill.kInventionDataMap.Values)
				{
					results.Add(new InteractionObjectPair(new Definition(value), iop.Target));
				}
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		private static readonly string[] kInventionTypePathKeys = new string[3] { "Widget", "Toy", "Invention" };

		private InventionData mCurData;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			mCurData = definition.ChosenData;
			Actor.SkillManager.AddElement(SkillNames.Inventing);
			GameObject invention = null;
			Target.CreateInventionAndAddToInventory(mCurData, Actor, isCheapToy: false, out invention);
			return true;
		}
	}

	private sealed class DEBUG_LearnAllInventions : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, DEBUG_LearnAllInventions>
		{
			protected override string GetInteractionName(Sim a, InventionWorkbench target, InteractionObjectPair interaction)
			{
				return LocalizeString("DebugLearnAllInventions");
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			InventingSkill inventingSkill = Actor.SkillManager.AddElement(SkillNames.Inventing) as InventingSkill;
			while (inventingSkill.SkillLevel < inventingSkill.MaxSkillLevel)
			{
				inventingSkill.ForceGainPointsForLevelUp();
			}
			foreach (InventionData value in InventingSkill.kInventionDataMap.Values)
			{
				if (!inventingSkill.KnownInventions.Contains(value.MedatorName))
				{
					inventingSkill.KnownInventions.Add(value.MedatorName);
				}
			}
			return true;
		}
	}

	private sealed class DEBUG_ForceFinishedByGnome : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, DEBUG_ForceFinishedByGnome>
		{
			protected override string GetInteractionName(Sim a, InventionWorkbench target, InteractionObjectPair interaction)
			{
				return LocalizeString("DEBUGForceFinishedByGnome");
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.HasUnfinishedInventionGnomeCanFinish();
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.ForceFinishInventionByGnome();
			return true;
		}
	}

	private sealed class DEBUG_GiveFrankensimIngredients : ImmediateInteraction<Sim, InventionWorkbench>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, InventionWorkbench, DEBUG_GiveFrankensimIngredients>
		{
			protected override string GetInteractionName(Sim a, InventionWorkbench target, InteractionObjectPair interaction)
			{
				return LocalizeString("DebugGifeFrankensimIngredients");
			}

			protected override bool Test(Sim a, InventionWorkbench target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			InventingSkill inventingSkill = Actor.SkillManager.AddElement(SkillNames.Inventing) as InventingSkill;
			inventingSkill.KnowsFrankensimRecipe = true;
			inventingSkill.TestForNewLifetimeOpp();
			int num = 0;
			for (num = 0; num < InventingSkill.kNumFrankensimIngredients_Palladium; num++)
			{
				IGameObject gameObject = RockGemMetalBase.Make(RockGemMetal.Palladium, setCollected: true);
				if (gameObject != null)
				{
					Actor.Inventory.TryToAdd(gameObject);
				}
			}
			for (num = 0; num < InventingSkill.kNumFrankensimIngredients_Diamonds; num++)
			{
				if (RockGemMetalBase.Make(RockGemMetal.Pink, setCollected: true) is Gem gem)
				{
					gem.CutGem("Heart");
					Actor.Inventory.TryToAdd(gem);
				}
			}
			for (num = 0; num < InventingSkill.kNumFrankensimIngredients_LifeFruit; num++)
			{
				Ingredient obj = Ingredient.Create(IngredientData.NameToDataMap["Lifefruit"]);
				Actor.Inventory.TryToAdd(obj);
			}
			Scrap.CreateAndAddToInventory(Target, InventingSkill.kNumFrankensimIngredients_Scrap, countTowardsNumCollected: false);
			return true;
		}
	}

	private const uint kExportGuidInventionKey = 159633582u;

	private const uint kExportGuidInventionProgress = 159633576u;

	private const uint kExportGuidIsMakingFrankensim = 159633578u;

	private const uint kExportGuidIsMakingFemaleFrankensim = 159633579u;

	private const uint kExportGuidWasFinishedByGnome = 159633580u;

	private const uint kExportGuidCurDummyGeoState = 159633581u;

	private const uint kExportGuidIsMakingCheapToy = 160154968u;

	private const uint kExportGuidFrankensimInventorID = 162325703u;

	private const uint kExportGuidHasInitialScrap = 163873342u;

	private const uint kExportGuidHasHadInitialDepreciation = 164906541u;

	private static readonly string sLocalizationKey = "Sims3.Gameplay.Objects.HobbiesSkills.Inventing".Substring(6).Replace('.', '/') + "/InventionWorkBench";

	private string mInventionKey;

	private float mInventionProgress;

	private GameObject mDummyModel;

	private bool mIsMakingFrankensim;

	private bool mIsMakingFemaleFrankensim;

	private ulong mFrankenSimInventorSimId;

	private bool mWasFinishedByGnome;

	private bool mIsMakingCheapToy;

	private string mCurDummyGeoState = kDummyModelGeoStates[0];

	private static readonly string[] kDummyModelGeoStates = new string[3] { "genericInvention1", "genericInvention2", "genericInvention3" };

	private static readonly string[] kDummyFrankensimModelGeoStates = new string[3] { "frankensimInvention1", "frankensimInvention2", "frankensimInvention3" };

	private bool mHasInitialScrap;

	private bool mMoveObjectsToFamilyInventoryWhenDisposed;

	[TunableComment("Number of scraps the workbench must have to show the 'Full' visual state")]
	[Tunable]
	private static int kNumScrapsForFull = 10;

	[TunableComment("Each restock sub pie menu option for restocking N scraps. You can have as many as you like")]
	[Tunable]
	private static int[] kRestockNumScraps = new int[3] { 5, 10, 100 };

	[Tunable]
	[TunableComment("Number of scraps a brand new invention workebench should start with")]
	private static int kNumScrapToStartWith = 50;

	[TunableComment("Range: 0-1 Desc: Completion percent at which to show the real invention model")]
	[Tunable]
	private static float kShowFinalModelPercent = 0.9f;

	[TunableComment("Handiness skill gain rate During Make/Make Many interaction in Points per Sim Min")]
	[Tunable]
	private static float kHandinessSkillGainRateDuringMake = 3f;

	[Tunable]
	[TunableComment("Min amount of time between model swaps when doing the make/make many interaction")]
	private static float kMinTimeForModelSwapDuringMakeInteraction = 10f;

	[Tunable]
	[TunableComment("Max amount of time between model swaps when doing the make/make many interaction")]
	private static float kMaxTimeForModelSwapDuringMakeInteraction = 30f;

	[Tunable]
	[TunableComment("Handiness skill gain rate During Dabble/Invent interaction in Points per Sim Min")]
	private static float kHandinessSkillGainRateDuringInvent = 3f;

	[TunableComment("Number of Sim minutes between checks for a invent result")]
	[Tunable]
	public static int kMinutesPerInventDiceRoll = 30;

	[Tunable]
	[TunableComment("Number of units of scrap to consume each time we check for invent result")]
	public static int kNumScrapsPerDiceRoll = 1;

	[Tunable]
	[TunableComment("Number of tickets the 'Nothing Happens' result has for each Inventing skill level 0-10")]
	public static int[] kInventNumTicketsNothing = new int[11]
	{
		85, 85, 85, 85, 85, 85, 85, 85, 85, 85,
		85
	};

	[Tunable]
	[TunableComment("Number of tickets the 'Fire' result has for each Inventing skill level 0-10")]
	public static int[] kInventNumTicketsFire = new int[11]
	{
		2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
		2
	};

	[TunableComment("Number of tickets the 'Electrocution' result has for each Inventing skill level 0-10")]
	[Tunable]
	public static int[] kInventNumTicketsElectrocution = new int[11]
	{
		4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
		4
	};

	[TunableComment("Number of tickets the 'Discover something' result has for each Inventing skill level 0-10")]
	[Tunable]
	public static int[] kInventNumTicketsDiscovery = new int[11]
	{
		13, 18, 27, 40, 57, 78, 103, 132, 165, 202,
		250
	};

	[TunableComment("IfEccentric: Number of tickets the 'Discover something' result has for each Inventing skill level 0-10")]
	[Tunable]
	public static int[] kInventNumTicketsDiscoveryEccentric = new int[11]
	{
		18, 23, 32, 45, 62, 83, 108, 137, 170, 208,
		255
	};

	[Tunable]
	[TunableComment("Skill level at which sim has a chance to create an 'improved' widget")]
	private static int kLevelCanMakeImprovedWidget = 5;

	[Tunable]
	[TunableComment("Once tuned level is reached: Chance of Sim making a widget with quality 'Improved'.")]
	private static float kChanceOfImprovedWidget = 0.5f;

	[Tunable]
	[TunableComment("Additive Chance of an Eccentric Sim making a widget with quality 'Improved'.")]
	private static float kChanceOfImprovedWidgetEccentric = 0.2f;

	[TunableComment("Range:  0 - 1 Additive Description:  Percent of total time you want to reduce when a widget wonder is making a widget")]
	[Tunable]
	private static float kWidgetWonderTimeBoost = 0.2f;

	[Tunable]
	[TunableComment("Range:  0 - 1 Additive Description:  Percent of total time you want to reduce when a master inventor sim makes something")]
	private static float kMasterInventorTimeBoost = 0.2f;

	[TunableComment("Range:  0 - 1 Additive Description:  Percent of total time you want to reduce when an eccentric sim makes something")]
	[Tunable]
	private static float kEccentricTraitTimeBoost = 0.2f;

	[TunableComment("Range:  0 - 1 Additive Description:  Percent of total time you want to reduce when making a cheap toy")]
	[Tunable]
	private static float kCheapToyTimeBoost = 0.2f;

	[Tunable]
	[TunableComment("During Make/MakeMany interaction Chance of Magic Gnome showing up instead of regular item.")]
	private static float kChanceOfGnomeDuringMake = 0.1f;

	[TunableComment("During Invent interaction Chance of Magic Gnome showing up instead of making a new discovery.")]
	[Tunable]
	private static float kChanceOfGnomeDuringInvent = 0.1f;

	[TunableComment("Cost Multiplier for restock interaction.  N units cost N * kScrapUnitValue * kScrapCostMultiplyer")]
	[Tunable]
	private static float kScrapCostMultiplyer = 5f;

	public static string LocalizeString(string name, params object[] parameters)
	{
		return LocalizeString(isFemale: false, name, parameters);
	}

	private static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, sLocalizationKey + ":" + name, parameters);
	}

	public override void OnCreation()
	{
		base.OnCreation();
		if (Gameflow.sGameLoadedFromWorldFile)
		{
			mMoveObjectsToFamilyInventoryWhenDisposed = true;
		}
	}

	public override void OnLoad()
	{
		mHasInitialScrap = true;
		base.OnLoad();
	}

	public override void OnStartup()
	{
		AddComponent<InventoryComponent>(new object[0]);
		if (!mHasInitialScrap && !Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			Scrap.CreateAndAddToInventory(this, kNumScrapToStartWith, countTowardsNumCollected: false);
			mHasInitialScrap = true;
		}
		AddInteraction(Invent.Singleton);
		AddInteraction(Workbench_OpenInventory.Singleton);
		AddInteraction(Restock.Singleton);
		AddInteraction(MakeInvention.Singleton);
		AddInteraction(MakeFrankensim.Singleton);
		AddInteraction(ScrapInvention.Singleton);
		Inventory inventory = Inventory;
		inventory.EventCallback = (InventoryEventCallback)Delegate.Combine(inventory.EventCallback, new InventoryEventCallback(InventoryEventCallback));
		UpdateVisualState();
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(DEBUGSpawnInvention.Singleton);
		debugInteractions.Add(DEBUG_LearnAllInventions.Singleton);
		debugInteractions.Add(DEBUG_ForceFinishedByGnome.Singleton);
		debugInteractions.Add(DEBUG_GiveFrankensimIngredients.Singleton);
	}

	public override void Dispose()
	{
		Inventory inventory = Inventory;
		inventory.EventCallback = (InventoryEventCallback)Delegate.Remove(inventory.EventCallback, new InventoryEventCallback(InventoryEventCallback));
		if (Inventory != null)
		{
			if (mMoveObjectsToFamilyInventoryWhenDisposed && LotManager.sIsBuildBuyModeOn && PlumbBob.SelectedActor != null && GetOwnerLot() == PlumbBob.SelectedActor.LotHome)
			{
				List<Scrap> list = Inventory.FindAll<Scrap>(checkInUse: true);
				if (list.Count > 0)
				{
					new PostBuildBuyScrapCreator(list.Count, PlumbBob.SelectedActor.Household);
				}
			}
			else
			{
				Inventory.DestroyItems();
			}
		}
		base.Dispose();
	}

	protected bool RouteToWorkbench(Sim actor)
	{
		Slot slotName = (actor.SimDescription.Child ? Slot.RoutingSlot_1 : Slot.RoutingSlot_0);
		return actor.RouteToSlotAndCheckInUse(this, slotName);
	}

	public override void OnHandToolPlacement()
	{
		Tutorialette.TriggerLesson(Lessons.InventingSkill, Sim.ActiveActor);
	}

	public void UpdateVisualState()
	{
		if (Inventory.NumItemsStored == 0)
		{
			SetGeometryState("scrapNone");
		}
		else if (Inventory.NumItemsStored < kNumScrapsForFull)
		{
			SetGeometryState("scrapSome");
		}
		else
		{
			SetGeometryState("scrapFull");
		}
	}

	public void InventoryEventCallback(uint stackNumber, InventoryEvent inventoryEvent, IGameObject obj)
	{
		if (inventoryEvent == InventoryEvent.kStackAddedTo || inventoryEvent == InventoryEvent.kStackRemovedFrom || inventoryEvent == InventoryEvent.kStackCreated || inventoryEvent == InventoryEvent.kStackDeleted)
		{
			UpdateVisualState();
		}
	}

	public bool ReserveScrap(int n, Sim actor, List<Scrap> reservedList)
	{
		if (reservedList == null)
		{
			return false;
		}
		List<Scrap> list = new List<Scrap>();
		List<Scrap> list2 = new List<Scrap>();
		CreateAvailableScrapLists(actor, list, list2);
		if (list2.Count + list.Count < n)
		{
			return false;
		}
		for (int i = 0; i < n; i++)
		{
			if (list2.Count > 0)
			{
				Scrap scrap = list2[0];
				list2.Remove(scrap);
				Inventory.SetInUse(scrap);
				reservedList.Add(scrap);
			}
			else if (list.Count > 0)
			{
				Scrap scrap = list[0];
				list.Remove(scrap);
				actor.Inventory.SetInUse(scrap);
				reservedList.Add(scrap);
			}
		}
		return true;
	}

	public void UnReserveScrap(List<Scrap> scrapList, Sim actor)
	{
		if (Inventory == null)
		{
			return;
		}
		foreach (Scrap scrap in scrapList)
		{
			if (!Inventory.SetNotInUse(scrap))
			{
				actor.Inventory.SetNotInUse(scrap);
			}
		}
	}

	public bool ConsumeScrap(List<Scrap> scrapList)
	{
		if (scrapList == null)
		{
			return false;
		}
		while (scrapList.Count > 0)
		{
			Scrap scrap = scrapList[0];
			scrapList.Remove(scrap);
			scrap.Destroy();
		}
		return true;
	}

	public bool ConsumeScrap(int n, Sim actor)
	{
		List<Scrap> list = new List<Scrap>();
		List<Scrap> list2 = new List<Scrap>();
		CreateAvailableScrapLists(actor, list, list2);
		if (list2.Count + list.Count < n)
		{
			return false;
		}
		for (int i = 0; i < n; i++)
		{
			if (list2.Count > 0)
			{
				Scrap scrap = list2[0];
				list2.Remove(scrap);
				scrap.Destroy();
			}
			else if (list.Count > 0)
			{
				Scrap scrap = list[0];
				list.Remove(scrap);
				scrap.Destroy();
			}
		}
		return true;
	}

	private void CreateAvailableScrapLists(Sim actor, List<Scrap> actorScrapList, List<Scrap> workbenchScrapList)
	{
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		List<ObjectGuid> draggedObjects = sceneWindow.DraggedObjects;
		foreach (Scrap item in actor.Inventory.FindAll<Scrap>(checkInUse: true))
		{
			if (!item.InUse && !draggedObjects.Contains(item.ObjectId))
			{
				actorScrapList.Add(item);
			}
		}
		foreach (Scrap item2 in Inventory.FindAll<Scrap>(checkInUse: true))
		{
			if (!item2.InUse && !draggedObjects.Contains(item2.ObjectId))
			{
				workbenchScrapList.Add(item2);
			}
		}
	}

	public bool HasEnoughScrap(int n, Sim actor)
	{
		List<Scrap> list = actor.Inventory.FindAll<Scrap>(checkInUse: true);
		List<Scrap> list2 = Inventory.FindAll<Scrap>(checkInUse: true);
		if (list2.Count + list.Count < n)
		{
			return false;
		}
		return true;
	}

	public int GetRoundedPercentComplete()
	{
		return (int)Math.Ceiling(mInventionProgress * 100f);
	}

	public static SkillLevel GetSkillLevelParam(InventingSkill inventSkill)
	{
		if (inventSkill.SkillLevel < 4)
		{
			return SkillLevel.novice;
		}
		if (inventSkill.SkillLevel < 7)
		{
			return SkillLevel.skilled;
		}
		return SkillLevel.expert;
	}

	private void CleanupDummyModel()
	{
		if (mDummyModel != null)
		{
			mDummyModel.UnParent();
			mDummyModel.Destroy();
			mDummyModel = null;
		}
	}

	private void CreateInventionAndAddToInventory(InventionData data, Sim Actor, bool isCheapToy, out GameObject invention)
	{
		Simulator.ObjectInitParameters initData = null;
		InventingSkill skill = Actor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing);
		bool isImprovedWidget = false;
		if (data.InventType == InventionType.Widget)
		{
			Widget.Awesomeness awesomeness = Widget.Awesomeness.Standard;
			if (skill.OppMasterInventorCompleted)
			{
				awesomeness = Widget.Awesomeness.Masterful;
			}
			else if (skill.OppWidgetWonderCompleted)
			{
				awesomeness = Widget.Awesomeness.Improved;
			}
			else
			{
				float num = 0f;
				if (skill.SkillLevel >= kLevelCanMakeImprovedWidget)
				{
					num += kChanceOfImprovedWidget;
					if (Actor.HasTrait(TraitNames.Eccentric))
					{
						num += kChanceOfImprovedWidgetEccentric;
					}
					if (RandomUtil.RandomChance01(num))
					{
						awesomeness = Widget.Awesomeness.Improved;
					}
				}
			}
			isImprovedWidget = awesomeness == Widget.Awesomeness.Improved;
			initData = new WidgetInitParameters(awesomeness, Actor.SimDescription, data.InventType, data.MedatorName);
		}
		if (data.InventType == InventionType.Invention || data.InventType == InventionType.Toy)
		{
			initData = new CraftedToyInitParameters(skill.OppMasterInventorCompleted, Actor.SimDescription, data.InventType, isCheapToy);
		}
		invention = GlobalFunctions.CreateObject(data.MedatorName, data.ProdVersion, Vector3.OutOfWorld, 0, Vector3.UnitZ, null, initData) as GameObject;
		if (invention == null)
		{
			return;
		}
		skill.RegisterInventionMade(data);
		if (data.PutInFamilyInventory)
		{
			if (!Actor.Household.SharedFamilyInventory.Inventory.TryToAdd(invention))
			{
				invention.Destroy();
				invention = null;
			}
		}
		else if (!Actor.TryAddObjectToInventory(invention))
		{
			invention.Destroy();
			invention = null;
		}
		if (invention != null)
		{
			EventTracker.SendEvent(new CreatedInventionEvent(EventTypeId.kCreatedInvention, Actor, invention, data.InventType, isImprovedWidget));
			if (data.InventType == InventionType.Widget)
			{
				EventTracker.SendEvent(EventTypeId.kInventorMadeWidget, Actor);
			}
			if (invention is TimeMachine)
			{
				EventTracker.SendEvent(EventTypeId.kInventorMadeTimeMachine, Actor);
			}
		}
	}

	private MagicGnomeInventing CreateMagicGnomeAndPutInInventory(InventionData data, Sim actor)
	{
		MagicGnomeInventing.MagicGnomeInventingInitParams initData = null;
		if (data != null)
		{
			ResourceKey resKey = GlobalFunctions.CreateProductKey(data.MedatorName, ProductVersion.EP2);
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, resKey);
			initData = new MagicGnomeInventing.MagicGnomeInventingInitParams(product.EnvironmentScore, (int)product.Price);
		}
		MagicGnomeInventing magicGnomeInventing = GlobalFunctions.CreateObjectOutOfWorld("magicGnomeInventor", ProductVersion.EP2, null, initData) as MagicGnomeInventing;
		if (!actor.TryAddObjectToInventory(magicGnomeInventing))
		{
			magicGnomeInventing.Destroy();
			magicGnomeInventing = null;
		}
		return magicGnomeInventing;
	}

	private void SwapToRandomDummyGeoState(bool isFrankensim)
	{
		if (mDummyModel != null)
		{
			List<string> list = ((!isFrankensim) ? new List<string>(kDummyModelGeoStates) : new List<string>(kDummyFrankensimModelGeoStates));
			list.Remove(mCurDummyGeoState);
			string randomStringFromList = RandomUtil.GetRandomStringFromList(list.ToArray());
			mDummyModel.SetGeometryState(randomStringFromList);
			mCurDummyGeoState = randomStringFromList;
		}
	}

	private void ScrapCurrentInvention()
	{
		CleanupDummyModel();
		mInventionProgress = 0f;
		mInventionKey = null;
		mIsMakingFrankensim = false;
		mIsMakingFemaleFrankensim = false;
		mFrankenSimInventorSimId = 0uL;
		mWasFinishedByGnome = false;
		mIsMakingCheapToy = false;
	}

	public bool HasUnfinishedInventionGnomeCanFinish()
	{
		if (mIsMakingFrankensim)
		{
			return false;
		}
		return mInventionProgress > 0f;
	}

	public void ForceFinishInventionByGnome()
	{
		if (mInventionProgress > 0f && !InUse)
		{
			InventingSkill.kInventionDataMap.TryGetValue(mInventionKey, out var value);
			mDummyModel.SetModel(value.MiniModelName, value.ProdVersion);
			mInventionProgress = 0.99f;
			mWasFinishedByGnome = true;
		}
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		writer.WriteString(159633582u, mInventionKey);
		writer.WriteFloat(159633576u, mInventionProgress);
		writer.WriteBool(159633578u, mIsMakingFrankensim);
		writer.WriteBool(159633579u, mIsMakingFemaleFrankensim);
		writer.WriteUint64(162325703u, mFrankenSimInventorSimId);
		writer.WriteBool(159633580u, mWasFinishedByGnome);
		writer.WriteBool(160154968u, mIsMakingCheapToy);
		writer.WriteString(159633581u, mCurDummyGeoState);
		writer.WriteBool(163873342u, mHasInitialScrap);
		writer.WriteBool(164906541u, mMoveObjectsToFamilyInventoryWhenDisposed);
		return result;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadString(159633582u, out mInventionKey, "");
		reader.ReadFloat(159633576u, out mInventionProgress, 0f);
		reader.ReadBool(159633578u, out mIsMakingFrankensim, defaultValue: false);
		reader.ReadBool(159633579u, out mIsMakingFemaleFrankensim, defaultValue: false);
		reader.ReadUint64(162325703u, out mFrankenSimInventorSimId, 0uL);
		reader.ReadBool(159633580u, out mWasFinishedByGnome, defaultValue: false);
		reader.ReadBool(160154968u, out mIsMakingCheapToy, defaultValue: false);
		reader.ReadString(159633581u, out mCurDummyGeoState, "");
		reader.ReadBool(163873342u, out mHasInitialScrap, defaultValue: false);
		reader.ReadBool(164906541u, out mMoveObjectsToFamilyInventoryWhenDisposed, defaultValue: false);
		if (mInventionProgress > 0f && GetContainedObject(Slot.ContainmentSlot_0) is GameObject gameObject)
		{
			mDummyModel = gameObject;
		}
		return result;
	}

	public override void InitialDepreciation()
	{
		mMoveObjectsToFamilyInventoryWhenDisposed = true;
		base.InitialDepreciation();
	}
}
