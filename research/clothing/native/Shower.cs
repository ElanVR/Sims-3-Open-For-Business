using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Alchemy;
using Sims3.Gameplay.Objects.Beds;
using Sims3.Gameplay.Scenarios;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Plumbing
{
	public abstract class Shower : GameObject, IShowerable, IFloodWhenBroken, IShower, IFairyBoobyTrap, IBoobyTrapExtended, IBoobyTrap, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IFairyRepairable
	{
		public class Tuning
		{
			[TunableComment("Percent chance 0-100 of the sim getting the ExhileratingShowerBuff when taking a shower")]
			public int ChanceOfExhileratingShowerBuff = 50;

			[TunableComment("Percent chance 0-100 of a sim without virtuoso or outgoing trait singing in the shower")]
			public int ChanceOfSinging = 50;
		}

		private class ShowerPrivacySituation : GenericPrivacySituation
		{
			internal StateMachineClient StateMachine;

			private ShowerPrivacySituation()
			{
			}

			public ShowerPrivacySituation(InteractionInstance takeShowerInteraction)
				: base(takeShowerInteraction.InstanceActor.LotCurrent, takeShowerInteraction.InstanceActor)
			{
			}

			public override bool OtherSimCanIgnorePrivacy(Sim sim)
			{
				if (base.OtherSimCanIgnorePrivacy(sim))
				{
					return true;
				}
				return SyncTarget.CanIgnoreNormalPrivacySituationsWith(sim);
			}

			public override void ReactToIntruder(Sim participant, Sim intruder)
			{
				if (StateMachine != null)
				{
					participant.AddExitReason(ExitReason.CanceledByScript);
				}
				if (participant.InteractionQueue != null)
				{
					TakeShower takeShower = participant.InteractionQueue.GetCurrentInteraction() as TakeShower;
					if (takeShower != null && takeShower.HavingWooHoo)
					{
						return;
					}
				}
				base.ReactToIntruder(participant, intruder);
			}
		}

		public class CleanShower : CleanableComponent.Clean<Shower>
		{
			private new sealed class Definition : Definition<CleanShower>, IProvidesTraitShortcutName
			{
				public string GetTraitShortcutName(Sim actor, IGameObject target, InteractionObjectPair iop)
				{
					if (actor.HasTrait(TraitNames.Neat))
					{
						return LocalizeString("NeatInteractionName");
					}
					return LocalizeString("TraitInteractionName");
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Plumbing/Shower/CleanShower";

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Plumbing/Shower/CleanShower:" + name, parameters);
			}

			protected override bool Run()
			{
				if (!Target.RouteToShower(Actor))
				{
					return false;
				}
				CleanableComponent cleanable = Target.Cleanable;
				if (!cleanable.NeedsToBeCleaned)
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("Shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				AnimateSim("Loop Clean");
				cleanable.CleanStart(this);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				cleanable.CleanStop(this);
				AnimateSim("Exit Working");
				StandardExit();
				return flag;
			}
		}

		public class RepairShower : Interaction<Sim, Shower>
		{
			private sealed class Definition : InteractionDefinition<Sim, Shower, RepairShower>, CleanableComponent.INeatUsableWhileObjectIsDirty, RepairableComponent.IRepairingInteractionDefinition
			{
				protected override bool Test(Sim a, Shower target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (isAutonomous && !a.BuffManager.HasElement(BuffNames.Servitude) && !a.IsPerformingAService && !a.SimDescription.IsBonehilda)
					{
						return false;
					}
					if (!target.IsServiceableBySim(a))
					{
						return false;
					}
					return target.Repairable.Broken;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				Target.Repairable.ConfigureStages(this);
			}

			protected override bool Run()
			{
				if (!Target.RouteToShower(Actor))
				{
					return false;
				}
				RepairableComponent repairable = Target.Repairable;
				if (!repairable.Broken)
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("Shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				AnimateSim("Loop Repair");
				repairable.StartRepair(this);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				repairable.StopRepair(Actor);
				if (repairable.Broken)
				{
					AnimateSim("Exit Broken");
				}
				else
				{
					Target.StopBrokenFXInAnim(mCurrentStateMachine);
					AnimateSim("Exit Working");
					PuddleManager.RemoveFlowingPuddle(Target);
				}
				StandardExit();
				return flag;
			}
		}

		public class PutOutSelf : Interaction<Sim, IShowerable>
		{
			private sealed class Definition : InteractionDefinition<Sim, IShowerable, PutOutSelf>, IUsableWhileOnFire, IUsableDuringFire
			{
				protected override bool Test(Sim a, IShowerable target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (FirefighterSituation.IsSimOnFire(a))
					{
						return !target.Repairable.Broken;
					}
					return false;
				}
			}

			private ObjectSound mShoweringSound;

			public static readonly InteractionDefinition Singleton = new Definition();

			public void EventCallbackStartShoweringSound(StateMachineClient sender, IEvent evt)
			{
				if (mShoweringSound == null)
				{
					mShoweringSound = new ObjectSound(Target.ObjectId, "shower_running_lp");
					mShoweringSound.StartLoop();
				}
			}

			public void EventCallbackStopShoweringSound(StateMachineClient sender, IEvent evt)
			{
				StopShoweringSound();
			}

			private void StopShoweringSound()
			{
				if (mShoweringSound != null)
				{
					mShoweringSound.Stop();
					mShoweringSound.Dispose();
					mShoweringSound = null;
				}
			}

			public override void Init(ref InteractionInstanceParameters parameters)
			{
				parameters.Priority = new InteractionPriority(InteractionPriorityLevel.Fire, 10f);
				base.Init(ref parameters);
			}

			protected override bool Run()
			{
				if (!Target.SimLine.WaitForTurn(this, SimQueue.WaitBehavior.DefaultEvict, ExitReason.Default, kTimeToWaitToEvict))
				{
					return false;
				}
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("Shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				AddOneShotScriptEventHandler(1001u, EventCallbackStartShoweringSound);
				AddOneShotScriptEventHandler(1002u, EventCallbackStopShoweringSound);
				BeginCommodityUpdates();
				AnimateSim("PutOutSelf");
				EndCommodityUpdates(true);
				FirefighterSituation.PutFireOnSimOut(Actor);
				bool flag = Actor.BuffManager.HasElement(BuffNames.Singed) || Actor.BuffManager.HasElement(BuffNames.SingedElectricity);
				Actor.BuffManager.RemoveElement(BuffNames.Singed);
				Actor.BuffManager.RemoveElement(BuffNames.SingedElectricity);
				Target.Cleanable.DirtyInc(Actor);
				if (Target.Repairable.UpdateBreakage(Actor))
				{
					Target.StartBrokenFXInAnim(mCurrentStateMachine);
					AnimateSim("Exit Broken");
				}
				else
				{
					AnimateSim("Exit Working");
				}
				if (!Actor.HasTrait(TraitNames.MakesNoMesses) && Actor.HasTrait(TraitNames.Slob) && RandomUtil.RandomChance01(TraitTuning.SlobTraitChanceToLeavePuddle))
				{
					PuddleManager.AddPuddle(Actor.Position);
					TraitTipsManager.ShowTraitTip(13271263770231522784uL, Actor, TraitTipsManager.TraitTipCounterIndex.Slob, TraitTipsManager.kSlobTraitCountOfPuddles);
				}
				if (flag)
				{
					Actor.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.GettingOutOfBath);
				}
				StandardExit();
				return true;
			}

			public override void Cleanup()
			{
				StopShoweringSound();
				base.Cleanup();
			}
		}

		public class TakeShower : Interaction<Sim, IShowerable>
		{
			private sealed class Definition : InteractionDefinition<Sim, IShowerable, TakeShower>
			{
				protected override string GetInteractionName(Sim actor, IShowerable target, InteractionObjectPair iop)
				{
					if (actor.HasTrait(TraitNames.NaturalBornPerformer))
					{
						return LocalizeString("NBPInteractionName");
					}
					if (actor.HasTrait(TraitNames.Evil))
					{
						return LocalizeString("EvilInteractionName");
					}
					if (actor.HasTrait(TraitNames.EnvironmentallyConscious))
					{
						return LocalizeString("EnvironmentallyConsciousInteractionName");
					}
					if (actor.HasTrait(TraitNames.Good))
					{
						return LocalizeString("GoodInteractionName");
					}
					if (actor.TraitManager.HasElement(TraitNames.Daredevil) || actor.BuffManager.HasElement(BuffNames.Blizzard))
					{
						return LocalizeString(actor.IsFemale, "DaredevilInteractionName");
					}
					if (actor.TraitManager.HasElement(TraitNames.BroodingTrait))
					{
						return LocalizeString("BroodingInteractionName");
					}
					return LocalizeString(actor.IsFemale, "InteractionName");
				}

				protected override bool Test(Sim a, IShowerable target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (isAutonomous && (a.Autonomy.Motives.GetValue(CommodityKind.Hygiene) >= 100f || a.SimDescription.IsRobot))
					{
						return false;
					}
					ShowerTub showerTub = target as ShowerTub;
					if (showerTub != null && showerTub.IsCatPlaying())
					{
						greyedOutTooltipCallback = () => LocalizeString(a.IsFemale, "CatNeedShoo", a);
						return false;
					}
					return !target.Repairable.Broken;
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Plumbing/Shower/TakeShower";

			private ObjectSound mSingInShowerSound;

			private ObjectSound mShoweringSound;

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			private ShowerPrivacySituation mSituation;

			private TimedStage mShowerStage;

			private SimOutfit mSourceOutfif;

			private OutfitCategories mSourceOutfitCategory;

			private int mSourceOutfitIndex;

			private GeneticColor mOriginalEyebrowColor;

			private GeneticColor[] mOriginalHairColor;

			private GeneticColor mOriginalBodyHairColor;

			public bool HavingWooHoo;

			public static readonly InteractionDefinition Singleton = new Definition();

			public static string TransformationBuffInUseDelegate()
			{
				return Localization.LocalizeString("Gameplay/Objects/TransformBuffs:TransformationBuffActive");
			}

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Plumbing/Shower/TakeShower:" + name, parameters);
			}

			private static string LocalizeString(bool isFemale, string name, params object[] parameters)
			{
				return Localization.LocalizeString(isFemale, "Gameplay/Objects/Plumbing/Shower/TakeShower:" + name, parameters);
			}

			public void EventCallbackStartSinging(StateMachineClient sender, IEvent evt)
			{
				string name = (Actor.SimDescription.ChildOrBelow ? "vo_shower_singC" : "vo_shower_singA");
				mSingInShowerSound = new ObjectSound(Actor.ObjectId, name);
				mSingInShowerSound.StartLoop();
			}

			public void EventCallbackStopSinging(StateMachineClient sender, IEvent evt)
			{
				StopSingInShowerSound();
			}

			private void StopSingInShowerSound()
			{
				if (mSingInShowerSound != null)
				{
					mSingInShowerSound.Stop();
					mSingInShowerSound.Dispose();
					mSingInShowerSound = null;
				}
			}

			public void EventCallbackStartShoweringSound(StateMachineClient sender, IEvent evt)
			{
				if (mShoweringSound == null)
				{
					mShoweringSound = new ObjectSound(Target.ObjectId, "shower_running_lp");
					mShoweringSound.StartLoop();
				}
			}

			public void EventCallbackStopShoweringSound(StateMachineClient sender, IEvent evt)
			{
				StopShoweringSound();
			}

			private void StopShoweringSound()
			{
				if (mShoweringSound != null)
				{
					mShoweringSound.Stop();
					mShoweringSound.Dispose();
					mShoweringSound = null;
				}
			}

			public float GetShowerTime()
			{
				float num = 0f;
				SimDescription simDescription = Actor.SimDescription;
				if (simDescription.IsMatureMermaid)
				{
					float commodityUpdate = GetCommodityUpdate(CommodityKind.MermaidDermalHydration);
					num = (Actor.Motives.GetMax(CommodityKind.MermaidDermalHydration) - Actor.Motives.GetValue(CommodityKind.MermaidDermalHydration)) / commodityUpdate;
					num *= 60f;
					num = Math.Max(kMinShowerTime, num);
				}
				else
				{
					float num2 = GetCommodityUpdate(CommodityKind.Hygiene);
					if (Actor.HasTrait(TraitNames.EnvironmentallyConscious))
					{
						num2 *= kEnvironmentallyConsciousShowerSpeedMultiplier;
					}
					num = (Actor.Motives.GetMax(CommodityKind.Hygiene) - Actor.Motives.GetValue(CommodityKind.Hygiene)) / num2;
					num *= 60f;
					num = Math.Max(kMinShowerTime, num);
					if (Actor.TraitManager.HasElement(TraitNames.BroodingTrait))
					{
						num *= kBroodingShowerTimeMultiplier;
					}
				}
				return num;
			}

			public override void ConfigureInteraction()
			{
				float showerTime = GetShowerTime();
				mShowerStage = new TimedStage(GetInteractionName(), showerTime, false, true, true);
				Stages = new List<Stage>(new Stage[1] { mShowerStage });
			}

			public override string GetInteractionName()
			{
				if (HavingWooHoo)
				{
					GameObject gameObject = Target as GameObject;
					foreach (Sim item in gameObject.ActorsUsingMe)
					{
						if (item != Actor)
						{
							return Localization.LocalizeString(Actor.IsFemale, "Gameplay/Objects/Plumbing/Shower:WooHooInteractionName", item);
						}
					}
				}
				return base.GetInteractionName();
			}

			public override ThumbnailKey GetIconKey()
			{
				if (HavingWooHoo)
				{
					GameObject gameObject = Target as GameObject;
					foreach (Sim item in gameObject.ActorsUsingMe)
					{
						if (item != Actor)
						{
							return item.GetThumbnailKey();
						}
					}
				}
				return base.GetIconKey();
			}

			private void ApplyBoobyTrapOutfit()
			{
				SimDescription simDescription = Actor.SimDescription;
				mSourceOutfitCategory = Actor.CurrentOutfitCategory;
				mSourceOutfitIndex = Actor.CurrentOutfitIndex;
				mSourceOutfif = simDescription.GetOutfit(mSourceOutfitCategory, mSourceOutfitIndex);
				mOriginalEyebrowColor = simDescription.EyebrowColor;
				mOriginalHairColor = simDescription.HairColors;
				mOriginalBodyHairColor = simDescription.BodyHairColor;
				if (mSourceOutfif.IsValid)
				{
					SimBuilder simBuilder = new SimBuilder();
					simBuilder.UseCompression = true;
					simBuilder.Age = simDescription.Age;
					OutfitUtils.SetOutfit(simBuilder, mSourceOutfif, simDescription);
					int num = RandomUtil.GetInt(0, kShowerDyeHairColors.Length - 1);
					Color color = new Color(kShowerDyeHairColors[num][0], kShowerDyeHairColors[num][1], kShowerDyeHairColors[num][2]);
					OutfitUtils.InjectHairColor(simBuilder, new Color[4] { color, color, color, color }, BodyTypes.Hair);
					OutfitUtils.InjectEyeBrowHairColor(simBuilder, new Color(kShowerDyeHairColors[num][0], kShowerDyeHairColors[num][1], kShowerDyeHairColors[num][2]));
					OutfitUtils.InjectBodyHairColor(simBuilder, new Color(kShowerDyeHairColors[num][0], kShowerDyeHairColors[num][1], kShowerDyeHairColors[num][2]));
					ResourceKey key = simBuilder.CacheOutfit(string.Format("MakeCategoryOutfitUsingEveryday_{0}_{1}_{2}", simBuilder.Age, Simulator.TicksElapsed(), OutfitCategories.Everyday));
					SimOutfit outfit = new SimOutfit(key);
					simDescription.RemoveOutfit(mSourceOutfitCategory, mSourceOutfitIndex, true);
					simDescription.AddOutfit(outfit, mSourceOutfitCategory, mSourceOutfitIndex);
					Actor.SwitchToOutfitWithoutSpin(Sim.ClothesChangeReason.Force, mSourceOutfitCategory, true);
					simBuilder.Dispose();
				}
				Target.BoobyTrapComponent.OnTrapTriggered(Actor);
			}

			private void RemoveBoobyTrapOutfit()
			{
				SimDescription simDescription = Actor.SimDescription;
				SimBuilder simBuilder = new SimBuilder();
				simBuilder.UseCompression = true;
				simBuilder.Age = simDescription.Age;
				mSourceOutfif = simDescription.GetOutfit(mSourceOutfitCategory, mSourceOutfitIndex);
				OutfitUtils.SetOutfit(simBuilder, mSourceOutfif, simDescription);
				OutfitUtils.InjectHairColor(simBuilder, new Color[4]
				{
					mOriginalHairColor[0].ActiveColor,
					mOriginalHairColor[1].ActiveColor,
					mOriginalHairColor[2].ActiveColor,
					mOriginalHairColor[3].ActiveColor
				}, BodyTypes.Hair);
				OutfitUtils.InjectEyeBrowHairColor(simBuilder, mOriginalEyebrowColor.ActiveColor);
				OutfitUtils.InjectBodyHairColor(simBuilder, mOriginalBodyHairColor.ActiveColor);
				ResourceKey key = simBuilder.CacheOutfit(string.Format("MakeCategoryOutfitUsingEveryday_{0}_{1}_{2}", simBuilder.Age, Simulator.TicksElapsed(), OutfitCategories.Everyday));
				SimOutfit outfit = new SimOutfit(key);
				simDescription.RemoveOutfit(mSourceOutfitCategory, mSourceOutfitIndex, true);
				simDescription.AddOutfit(outfit, mSourceOutfitCategory, mSourceOutfitIndex);
				Actor.SwitchToOutfitWithoutSpin(Sim.ClothesChangeReason.Force, mSourceOutfitCategory, true);
				simBuilder.Dispose();
			}

			protected override bool Run()
			{
				if (!Target.SimLine.WaitForTurn(this, SimQueue.WaitBehavior.DefaultEvict, ExitReason.Default, kTimeToWaitToEvict))
				{
					return false;
				}
				mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GoingToBathe);
				mSwitchOutfitHelper.Start();
				if (Actor.HasTrait(TraitNames.Hydrophobic))
				{
					Actor.PlayReaction(ReactionTypes.WhyMe, Target as GameObject, ReactionSpeed.ImmediateWithoutOverlay);
				}
				if (Actor.HasTrait(TraitNames.Daredevil))
				{
					TraitTipsManager.ShowTraitTip(13271263770231521888uL, Actor, TraitTipsManager.TraitTipCounterIndex.Daredevil, TraitTipsManager.kDaredevilCountOfShowersTaken);
				}
				if (!Actor.RouteToSlotAndCheckInUse(Target, Slot.RoutingSlot_0))
				{
					return false;
				}
				mSituation = new ShowerPrivacySituation(this);
				if (!mSituation.Start())
				{
					return false;
				}
				StandardEntry();
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_0))
				{
					mSituation.Exit();
					StandardExit();
					return false;
				}
				if (Autonomous)
				{
					mPriority = new InteractionPriority(InteractionPriorityLevel.UserDirected);
				}
				mSwitchOutfitHelper.Wait(true);
				bool daredevilPerforming = Actor.DaredevilPerforming;
				bool flag = Actor.GetCurrentOutfitCategoryFromOutfitInGameObject() == OutfitCategories.Singed;
				EnterStateMachine("Shower", "Enter", "x");
				SetActor("Shower", Target);
				mSituation.StateMachine = mCurrentStateMachine;
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", true);
				SetParameter("SimShouldClothesChange", !daredevilPerforming && !flag && !Actor.OccultManager.DisallowClothesChange() && !Actor.BuffManager.DisallowClothesChange());
				bool flag2 = false;
				if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription))
				{
					flag2 = !Actor.OccultManager.DisallowClothesChange() && !Actor.BuffManager.DisallowClothesChange();
				}
				SimDescription simDescription = ((Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.TrapSetter != 0) ? SimDescription.Find(Target.BoobyTrapComponent.TrapSetter) : null);
				if (simDescription != null && simDescription.IsFairy && Actor.BuffManager.HasElement(BuffNames.TrickedByAFairy))
				{
					flag2 = false;
				}
				SetParameter("isBoobyTrapped", flag2);
				mSwitchOutfitHelper.AddScriptEventHandler(this);
				AddOneShotScriptEventHandler(1001u, EventCallbackStartShoweringSound);
				if (Actor.HasTrait(TraitNames.Virtuoso) || RandomUtil.RandomChance(Target.TuningShower.ChanceOfSinging))
				{
					AddOneShotScriptEventHandler(200u, EventCallbackStartSinging);
				}
				PetStartleBehavior.CheckForStartle(Target as GameObject, StartleType.ShowerOn);
				AnimateSim("Loop Shower");
				Actor.BuffManager.AddElement(BuffNames.SavingWater, Origin.FromShower, ProductVersion.EP2, TraitNames.EnvironmentallyConscious);
				mShowerStage.ResetCompletionTime(GetShowerTime());
				StartStages();
				if (Actor.HasTrait(TraitNames.EnvironmentallyConscious))
				{
					BeginCommodityUpdate(CommodityKind.Hygiene, kEnvironmentallyConsciousShowerSpeedMultiplier);
				}
				if (Actor.SimDescription.IsPlantSim)
				{
					ModifyCommodityUpdate(CommodityKind.Hygiene, kPlantSimHygieneModifier);
				}
				BeginCommodityUpdates();
				if (flag2)
				{
					ApplyBoobyTrapOutfit();
					if (simDescription != null && simDescription.IsFairy)
					{
						Actor.BuffManager.AddElement(BuffNames.TrickedByAFairy, Origin.FromFairy);
					}
				}
				bool flag3 = false;
				try
				{
					Target.SimInShower = Actor;
					flag3 = DoLoop(ExitReason.Default, DuringShower, null);
					if (HavingWooHoo && Actor.HasExitReason(ExitReason.StageComplete))
					{
						flag3 = DoLoop(~(ExitReason.StageComplete | ExitReason.MaxSkillPointsReached | ExitReason.PlayIdle | ExitReason.ObjectStateChanged | ExitReason.MidRoutePushRequested | ExitReason.Replan), DuringShower, null);
					}
				}
				finally
				{
					Target.SimInShower = null;
				}
				while (HavingWooHoo)
				{
					Simulator.Sleep(10u);
				}
				EndCommodityUpdates(flag3);
				WaitToLeaveShower(Actor, Target);
				if (flag3)
				{
					ApplyPostShowerEffects(Actor, Target);
				}
				if (flag2)
				{
					SetParameter("isBoobyTrapped", false);
					AddOneShotScriptEventHandler(201u, EventCallbackStopSinging);
					AddOneShotScriptEventHandler(1002u, EventCallbackStopShoweringSound);
					if (simDescription != null && simDescription.IsFairy)
					{
						AnimateSim("TriggerFairyTrap");
					}
					else
					{
						AnimateSim("Booby Trap Reaction");
					}
					AddOneShotScriptEventHandler(1001u, EventCallbackStartShoweringSound);
					AnimateSim("Loop Shower");
					RemoveBoobyTrapOutfit();
					Simulator.Sleep(60u);
				}
				if (flag && flag3)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GoingToBathe);
					mSwitchOutfitHelper.Start();
					mSwitchOutfitHelper.Wait(false);
					mSwitchOutfitHelper.ChangeOutfit();
				}
				bool flag4 = false;
				if ((flag && flag3) || (!flag && !daredevilPerforming))
				{
					SetParameter("SimShouldClothesChange", !Actor.OccultManager.DisallowClothesChange() && !Actor.BuffManager.DisallowClothesChange());
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GettingOutOfBath);
					mSwitchOutfitHelper.Start();
					mSwitchOutfitHelper.AddScriptEventHandler(this);
					mSwitchOutfitHelper.Wait(false);
					flag4 = true;
				}
				Target.Cleanable.DirtyInc(Actor);
				AddOneShotScriptEventHandler(201u, EventCallbackStopSinging);
				AddOneShotScriptEventHandler(1002u, EventCallbackStopShoweringSound);
				if (flag4 && InventingSkill.IsBeingDetonated(Target as GameObject))
				{
					SetParameter("SimShouldClothesChange", false);
					mSwitchOutfitHelper.Abort();
					mSwitchOutfitHelper.Dispose();
				}
				if (Target.Repairable.UpdateBreakage(Actor))
				{
					Target.StartBrokenFXInAnim(mCurrentStateMachine);
					AnimateSim("Exit Broken");
				}
				else
				{
					AnimateSim("Exit Working");
				}
				if (Actor.SimDescription.IsMummy || Actor.DaredevilPerforming || (Actor.TraitManager.HasElement(TraitNames.Slob) && RandomUtil.RandomChance01(TraitTuning.SlobTraitChanceToLeavePuddle)))
				{
					PuddleManager.AddPuddle(Actor.Position);
				}
				if (flag3)
				{
					Actor.BuffManager.RemoveElement(BuffNames.GotFleasHuman);
				}
				StandardExit();
				return flag3;
			}

			private void DuringShower(StateMachineClient smc, LoopData loopData)
			{
				if (Actor.SimDescription.IsFrankenstein)
				{
					OccultFrankenstein.PushFrankensteinShortOut(Actor);
				}
				if (HavingWooHoo)
				{
					return;
				}
				if (Actor.SimDescription.IsMatureMermaid)
				{
					if (Actor.Motives.IsMax(CommodityKind.MermaidDermalHydration))
					{
						Actor.AddExitReason(ExitReason.Finished);
					}
				}
				else if (Actor.Motives.IsMax(CommodityKind.Hygiene))
				{
					Actor.AddExitReason(ExitReason.Finished);
				}
				Actor.TrySinging();
				EventTracker.SendEvent(EventTypeId.kEventTakeBath, Actor, Target);
				EventTracker.SendEvent(EventTypeId.kEventTakeShower, Actor, Target);
			}

			protected override void AddExcludedDreams(ICollection<DreamNames> excludedDreams)
			{
				base.AddExcludedDreams(excludedDreams);
				AddExcludedDream(DreamNames.bathe);
			}

			public override void Cleanup()
			{
				GameObject gameObject = Target as GameObject;
				if (gameObject != null)
				{
					gameObject.DisableFootprint(824351308u);
				}
				StopShoweringSound();
				StopSingInShowerSound();
				if (mSituation != null)
				{
					mSituation.Exit();
					mSituation = null;
				}
				if (mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = null;
				}
				base.Cleanup();
			}
		}

		public class UpgradePreventBreakage : RepairableComponent.UpgradeUnbreakable<Shower>
		{
			private new sealed class Definition : Definition<UpgradePreventBreakage>
			{
				protected override string GetInteractionName(Sim a, Shower target, InteractionObjectPair interaction)
				{
					return target.Upgradable.GetInteractionName(Upgrade.Unbreakable);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public override string GetInteractionName()
			{
				return Target.Upgradable.GetInteractionQueueName(Upgrade.Unbreakable);
			}

			protected override bool Run()
			{
				if (!Target.RouteToShower(Actor))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				if (upgradable.Unbreakable)
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				SetParameter("SimShouldClothesChange", false);
				AnimateSim("Upgrade");
				upgradable.StartUpgrade(Upgrade.Unbreakable, this, UpgradeTuning);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				AnimateSim("Exit Working");
				UpgradeResult upgradeResult = upgradable.StopUpgrade(this, UpgradeTuning);
				if (upgradeResult == UpgradeResult.BadFailure)
				{
					Target.Repairable.BreakObject(Actor, true);
				}
				StandardExit();
				return flag;
			}
		}

		public sealed class UpgradeSelfCleaning : CleanableComponent.UpgradeSelfCleaning<Shower>
		{
			private new sealed class Definition : Definition<UpgradeSelfCleaning>
			{
				protected override string GetInteractionName(Sim a, Shower target, InteractionObjectPair interaction)
				{
					return target.Upgradable.GetInteractionName(Upgrade.SelfCleaning);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public override string GetInteractionName()
			{
				return Target.Upgradable.GetInteractionQueueName(Upgrade.SelfCleaning);
			}

			protected override bool Run()
			{
				if (!Target.RouteToShower(Actor))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				if (upgradable.SelfCleaning)
				{
					return false;
				}
				StandardEntry();
				EnterStateMachine("shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				SetParameter("SimShouldClothesChange", false);
				AnimateSim("Upgrade");
				upgradable.StartUpgrade(Upgrade.SelfCleaning, this, UpgradeTuning);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				AnimateSim("Exit Working");
				switch (upgradable.StopUpgrade(this, UpgradeTuning))
				{
				case UpgradeResult.Success:
					Target.Cleanable.SelfClean();
					break;
				case UpgradeResult.BadFailure:
					Target.Cleanable.ForceDirty();
					break;
				}
				StandardExit();
				return flag;
			}
		}

		public class Tinker : UpgradableComponent.TinkerBaseInteraction<Shower>
		{
			private new sealed class Definition : Definition<Tinker>
			{
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Target.RouteToShower(Actor))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				StandardEntry();
				EnterStateMachine("shower", "Enter", "x");
				SetActor("Shower", Target);
				SetParameter("IsShowerTub", Target.IsShowerTub);
				SetParameter("SimShouldCloseDoor", false);
				SetParameter("SimShouldClothesChange", false);
				AnimateSim("Upgrade");
				StartTinkering(Actor);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default, TinkerLoopCallback, mCurrentStateMachine, Handiness.kMinutesPerTinkerDiceRoll);
				EndCommodityUpdates(flag);
				AnimateSim("Exit Working");
				StopTinkering();
				StandardExit();
				return flag;
			}
		}

		public class WooHooInShower : Interaction<Sim, IShowerable>
		{
			private class Definition : InteractionDefinition<Sim, IShowerable, WooHooInShower>
			{
				public bool TryForBaby;

				public Definition()
				{
				}

				public Definition(bool tryForBaby)
				{
					TryForBaby = tryForBaby;
				}

				protected override bool Test(Sim a, IShowerable target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Repairable.Broken)
					{
						return false;
					}
					if (target.BoobyTrapComponent != null && target.BoobyTrapComponent.TrapSet)
					{
						return false;
					}
					if (a.SimDescription.IsRobot || a.TraitManager.HasElement(TraitNames.Hydrophobic))
					{
						return false;
					}
					if (target.SimInShower != null)
					{
						if (target.SimInShower.SimDescription.IsRobot)
						{
							return false;
						}
						if (a.CanGetRomantic(target.SimInShower, true) && (!TryForBaby || Pregnancy.CanTryForBaby(a, target.SimInShower, ref greyedOutTooltipCallback)))
						{
							if (a.TraitManager.HasElement(TraitNames.Neat) && target.Cleanable.NeedsToBeCleaned)
							{
								greyedOutTooltipCallback = CleanableComponent.GreyedOutObjectDirtyText;
								return false;
							}
							return true;
						}
						return false;
					}
					List<Sim> potentialLovers = GetPotentialLovers(a, target.LotCurrent, TryForBaby, target.Cleanable.NeedsToBeCleaned);
					if (potentialLovers.Count == 0)
					{
						if (!TryForBaby)
						{
							greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NoValidLovers", a));
						}
						return false;
					}
					ShowerTub showerTub = target as ShowerTub;
					if (showerTub != null && showerTub.IsCatPlaying())
					{
						greyedOutTooltipCallback = () => LocalizeString("WooHooCatNeedShoo", a);
						return false;
					}
					return true;
				}

				protected override string GetInteractionName(Sim actor, IShowerable target, InteractionObjectPair iop)
				{
					if (target.SimInShower != null)
					{
						if (TryForBaby)
						{
							return LocalizeString("TryForBabyWithX", actor, target.SimInShower);
						}
						return LocalizeString("WooHooWithX", actor, target.SimInShower);
					}
					if (TryForBaby)
					{
						return LocalizeString("TryForBabyWith", actor);
					}
					return LocalizeString("WooHooWith", actor);
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					IShowerable showerable = parameters.Target as IShowerable;
					if (showerable.SimInShower == null)
					{
						NumSelectableRows = 1;
						PopulateSimPicker(ref parameters, out listObjs, out headers, GetPotentialLovers(parameters.Actor as Sim, showerable.LotCurrent, TryForBaby, showerable.Cleanable.NeedsToBeCleaned), false);
					}
					else
					{
						base.PopulatePieMenuPicker(ref parameters, out listObjs, out headers, out NumSelectableRows);
					}
				}
			}

			private class TryForBabyDefinition : Definition
			{
				public TryForBabyDefinition()
					: base(true)
				{
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public static readonly InteractionDefinition TryForBabySingleton = new TryForBabyDefinition();

			protected override bool Run()
			{
				if (Target.SimInShower != null)
				{
					WooHoo wooHoo = WooHoo.Singleton.CreateInstance(Target.SimInShower, Actor, GetPriority(), Autonomous, CancellableByPlayer) as WooHoo;
					wooHoo.TryForBaby = ((Definition)InteractionDefinition).TryForBaby;
					if (Actor.InteractionQueue.Add(wooHoo))
					{
						TakeShower takeShower = Target.SimInShower.InteractionQueue.GetCurrentInteraction() as TakeShower;
						if (takeShower != null)
						{
							takeShower.HavingWooHoo = true;
							wooHoo.TakeShowerInst = takeShower;
							wooHoo.Shower = Target;
						}
					}
					return true;
				}
				Sim sim = GetSelectedObject() as Sim;
				if (sim != null)
				{
					InteractionDefinition interactionDefinition = WooHooSocialInteraction.SingletonWooHoo;
					if (((Definition)InteractionDefinition).TryForBaby)
					{
						interactionDefinition = WooHooSocialInteraction.SingletonTryForBaby;
					}
					WooHooSocialInteraction wooHooSocialInteraction = interactionDefinition.CreateInstance(sim, Actor, GetPriority(), Autonomous, CancellableByPlayer) as WooHooSocialInteraction;
					wooHooSocialInteraction.ShowerToUse = Target;
					return Actor.InteractionQueue.Add(wooHooSocialInteraction);
				}
				return false;
			}
		}

		public class WooHooSocialInteraction : SocialInteractionA, IWooHooSocialInteraction
		{
			[DoesntRequireTuning]
			public new class Definition : SocialInteractionA.Definition
			{
				private Definition()
				{
				}

				public Definition(string social)
					: base(social, new string[0], null, false)
				{
					ChecksToSkip |= ActionData.ChecksToSkip.ProceduralTests;
				}

				protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters)
				{
					InteractionInstance interactionInstance = new WooHooSocialInteraction();
					interactionInstance.Init(ref parameters);
					return interactionInstance;
				}
			}

			public IShowerable ShowerToUse;

			public static readonly Definition SingletonWooHoo = new Definition("WooHoo");

			public static readonly Definition SingletonTryForBaby = new Definition("Try For Baby");

			public void PushWooHoo(Sim actor, Sim target)
			{
				PushWooHooOrTryForBaby(actor, target, false);
			}

			public void PushTryForBaby(Sim actor, Sim target)
			{
				PushWooHooOrTryForBaby(actor, target, true);
			}

			private void PushWooHooOrTryForBaby(Sim actor, Sim target, bool tryForBaby)
			{
				if (!ShowerToUse.HasBeenDestroyed)
				{
					TakeShower takeShower = TakeShower.Singleton.CreateInstance(ShowerToUse, Target, GetPriority(), Autonomous, CancellableByPlayer) as TakeShower;
					takeShower.HavingWooHoo = true;
					WooHoo wooHoo = WooHoo.Singleton.CreateInstance(target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as WooHoo;
					wooHoo.TryForBaby = tryForBaby;
					wooHoo.WaitForBToEnterShower = true;
					wooHoo.Shower = ShowerToUse;
					wooHoo.TakeShowerInst = takeShower;
					Actor.InteractionQueue.PushAsContinuation(wooHoo, true);
					Target.InteractionQueue.PushAsContinuation(takeShower, true);
					wooHoo.LinkedInteractionInstance = takeShower;
				}
			}
		}

		public class WooHoo : Interaction<Sim, Sim>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, Sim, WooHoo>
			{
				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			private Sims3.Gameplay.Objects.Beds.WooHoo.WooHooPrivacySituation mSituation;

			private ReactionBroadcaster mReactToSocialBroadcasterActor;

			private ReactionBroadcaster mReactToSocialBroadcasterTarget;

			public IShowerable Shower;

			public bool TryForBaby;

			public bool WaitForBToEnterShower;

			private bool mInUseList;

			public TakeShower TakeShowerInst;

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			private VisualEffect mSteamVfx;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override string GetInteractionName()
			{
				if (TryForBaby)
				{
					return LocalizeString("TryForBabyWithX", Actor, Target);
				}
				return LocalizeString("WooHooWithX", Actor, Target);
			}

			protected override bool Run()
			{
				Actor.BuffManager.RemoveElement(BuffNames.RobotForm);
				mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GoingToBathe);
				mSwitchOutfitHelper.Start();
				if (WaitForBToEnterShower)
				{
					Actor.RouteToObjectRadialRange(Shower, 1.5f, 4f);
					while (Shower.SimInShower != Target)
					{
						if (Target.InteractionQueue.GetCurrentInteraction() != TakeShowerInst || Target.HasExitReason(ExitReason.Canceled))
						{
							mSwitchOutfitHelper.Dispose();
							return false;
						}
						Simulator.Sleep(10u);
					}
				}
				if (!Actor.RouteToSlot(Shower, Slot.RoutingSlot_0))
				{
					mSwitchOutfitHelper.Dispose();
					return false;
				}
				mSwitchOutfitHelper.Wait(true);
				bool flag = Actor.GetCurrentOutfitCategoryFromOutfitInGameObject() == OutfitCategories.Singed;
				Shower.AddToUseList(Actor);
				mInUseList = true;
				mCurrentStateMachine = TakeShowerInst.mCurrentStateMachine;
				SetActorAndEnter("y", Actor, "Enter");
				if (!WaitForBToEnterShower)
				{
					mCurrentStateMachine.RequestState("y", "Ask");
				}
				string socialName = (TryForBaby ? "Try For Baby" : "WooHoo");
				StartSocial(socialName);
				if (WaitForBToEnterShower)
				{
					Rejected = false;
				}
				InitiateSocialUI(Actor, Target);
				bool flag2 = true;
				if (Rejected)
				{
					flag2 = false;
					mCurrentStateMachine.RequestState("y", "Reject");
					mCurrentStateMachine.RemoveActor(Actor);
					FinishSocial(socialName, true);
					Actor.BuffManager.AddElement(BuffNames.WalkOfShame, Origin.FromRejectedWooHooOffHome);
				}
				else
				{
					mCurrentStateMachine.RequestState("y", "ShooSims");
					SetParameter("SimShouldClothesChange", !flag && !Actor.OccultManager.DisallowClothesChange() && !Actor.BuffManager.DisallowClothesChange());
					mSwitchOutfitHelper.AddScriptEventHandler(this);
					Actor.LoopIdle();
					mSituation = new Sims3.Gameplay.Objects.Beds.WooHoo.WooHooPrivacySituation(this);
					if (mSituation.Start())
					{
						if (Actor.RouteToSlot(Shower, Slot.RoutingSlot_0))
						{
							MotiveDelta[] array = new MotiveDelta[5]
							{
								AddMotiveDelta(CommodityKind.Fun, 1500f),
								TakeShowerInst.AddMotiveDelta(CommodityKind.Fun, 1500f),
								AddMotiveDelta(CommodityKind.Social, 50f),
								TakeShowerInst.AddMotiveDelta(CommodityKind.Social, 50f),
								null
							};
							if (Actor.SimDescription.IsPlantSim)
							{
								array[4] = AddMotiveDelta(CommodityKind.Hygiene, 800f * kPlantSimHygieneModifier);
							}
							else
							{
								array[4] = AddMotiveDelta(CommodityKind.Hygiene, 800f);
							}
							Target.EnableCensor(Sim.CensorType.FullHeight);
							RockGemMetalBase.HandleNearbyWoohoo(Actor, RockGemMetalBase.HowMuchWooHoo.MoreWoohoo);
							mCurrentStateMachine.AddOneShotScriptEventHandler(101u, OnAnimationEvent);
							mCurrentStateMachine.AddOneShotScriptEventHandler(102u, OnAnimationEvent);
							if (TryForBaby)
							{
								mCurrentStateMachine.AddOneShotScriptEventHandler(103u, OnAnimationEvent);
							}
							mSteamVfx = VisualEffect.Create(Shower.SteamVfxName);
							mSteamVfx.ParentTo(Shower, Shower.IsShowerTub ? Slot.FXJoint_2 : Slot.FXJoint_0);
							mSteamVfx.Start();
							mCurrentStateMachine.RequestState(null, "BreatheIdle");
							RockGemMetalBase.HandleNearbyWoohoo(Actor, RockGemMetalBase.HowMuchWooHoo.LessWoohoo);
							SocialCallback.RunPostWoohoo(Actor, Target, Shower);
							if (Shower.LotCurrent.LotType == LotType.Commercial)
							{
								Actor.BuffManager.AddElement(BuffNames.PublicWooHoo, Origin.FromWooHooInPublic);
								Target.BuffManager.AddElement(BuffNames.PublicWooHoo, Origin.FromWooHooInPublic);
							}
							WaitToLeaveShower(Actor, Shower);
							ApplyPostShowerEffects(Actor, Shower);
							if (flag)
							{
								mSwitchOutfitHelper.Dispose();
								mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GoingToBathe);
								mSwitchOutfitHelper.Start();
								mSwitchOutfitHelper.Wait(false);
								mSwitchOutfitHelper.ChangeOutfit();
							}
							mSwitchOutfitHelper.Dispose();
							mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, Sim.ClothesChangeReason.GettingOutOfBath);
							mSwitchOutfitHelper.Start();
							mSwitchOutfitHelper.AddScriptEventHandler(this);
							mSwitchOutfitHelper.Wait(false);
							RemoveMotiveDelta(array[0]);
							TakeShowerInst.RemoveMotiveDelta(array[1]);
							RemoveMotiveDelta(array[2]);
							TakeShowerInst.RemoveMotiveDelta(array[3]);
							RemoveMotiveDelta(array[4]);
							mCurrentStateMachine.RequestState("y", "Exit Working Y");
							Target.AutoEnableCensor();
						}
					}
					else
					{
						mSwitchOutfitHelper.Dispose();
						flag2 = false;
					}
					mCurrentStateMachine.RemoveActor(Actor);
					FinishSocial(socialName, true);
				}
				Shower.RemoveFromUseList(Actor);
				mInUseList = false;
				Actor.RouteAway(kMinDistanceToMoveAwayFromShower, kMaxDistanceToMoveAwayFromShower, false, GetPriority(), true, true, true, RouteDistancePreference.PreferFurthestFromRouteOrigin);
				TakeShowerInst.HavingWooHoo = false;
				if (mSteamVfx != null)
				{
					mSteamVfx.Stop();
					mSteamVfx = null;
				}
				EndCommodityUpdates(flag2);
				if (flag2)
				{
					Actor.SimDescription.SetFirstWooHoo();
					Target.SimDescription.SetFirstWooHoo();
				}
				return flag2;
			}

			private void OnAnimationEvent(StateMachineClient smc, IEvent evt)
			{
				switch (evt.EventId)
				{
				case 101u:
					if (mReactToSocialBroadcasterActor == null)
					{
						mReactToSocialBroadcasterActor = new ReactionBroadcaster(Actor, Conversation.ReactToSocialParams, SocialComponent.ReactToJealousEventHigh);
						SocialComponent.SendCheatingEvents(Actor, Target, !Rejected);
					}
					if (mReactToSocialBroadcasterTarget == null)
					{
						mReactToSocialBroadcasterTarget = new ReactionBroadcaster(Target, Conversation.ReactToSocialParams, SocialComponent.ReactToJealousEventHigh);
						SocialComponent.SendCheatingEvents(Target, Actor, !Rejected);
					}
					break;
				case 103u:
					if (Pregnancy.ShouldImpregnate(Actor, Target, kBabyMadeChance) && Pregnancy.Start(Actor, Target))
					{
						Sim sim = Actor;
						if (Target.SimDescription.Pregnancy != null)
						{
							sim = Target;
						}
						if (RandomUtil.RandomChance(kChanceOfHydrophobic))
						{
							sim.SimDescription.Pregnancy.SetForcedBabyTrait(TraitNames.Hydrophobic);
						}
						Audio.StartSound("sting_baby_conception");
					}
					break;
				case 102u:
					break;
				}
			}

			public override void Cleanup()
			{
				if (TakeShowerInst != null)
				{
					TakeShowerInst.HavingWooHoo = false;
				}
				if (mSteamVfx != null)
				{
					mSteamVfx.Stop();
					mSteamVfx = null;
				}
				if (mReactToSocialBroadcasterActor != null)
				{
					mReactToSocialBroadcasterActor.Dispose();
					mReactToSocialBroadcasterActor = null;
				}
				if (mReactToSocialBroadcasterTarget != null)
				{
					mReactToSocialBroadcasterTarget.Dispose();
					mReactToSocialBroadcasterTarget = null;
				}
				if (mSituation != null)
				{
					mSituation.Exit();
					mSituation = null;
				}
				if (mInUseList)
				{
					Shower.RemoveFromUseList(Actor);
				}
				base.Cleanup();
			}
		}

		public class DEBUG_GiveOnFireBuff : ImmediateInteraction<Sim, IShowerable>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, IShowerable, DEBUG_GiveOnFireBuff>
			{
				protected override string GetInteractionName(Sim a, IShowerable target, InteractionObjectPair interaction)
				{
					return "Give OnFire Buff";
				}

				protected override bool Test(Sim a, IShowerable target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return !a.BuffManager.HasElement(BuffNames.OnFire);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Actor.BuffManager.AddElement(BuffNames.OnFire, Origin.None);
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Plumbing/Shower";

		protected VisualEffect mBrokenShowerFX;

		public SimQueue Line = new SimQueue(SimQueue.WaitLocation.DoorOutsideRoomOfTarget, 2);

		private Sim mSimInShower;

		[Tunable]
		[TunableComment("Minimum fairy skill level requirement for the fairy repair interaction")]
		public static int kRequiredFairySkillLevelRepair = 3;

		[TunableComment("Time to wait to evict a lower priority Sim from this object, in Sim minutes")]
		[Tunable]
		public static float kTimeToWaitToEvict = 15f;

		[TunableComment("Minimum amount of time in sim min's sim stays in teh shower regardless of if their hygine is at max.")]
		[Tunable]
		public static float kMinShowerTime = 0.1f;

		[Tunable]
		[TunableComment("How many times faster Environmentally Conscious Sims shower compared to normal Sims.")]
		public static float kEnvironmentallyConsciousShowerSpeedMultiplier = 2f;

		[TunableComment("Range: 0-100. Chance of Sim getting Pregnant on TryForBaby.")]
		[Tunable]
		private static float kBabyMadeChance = 20f;

		[TunableComment("Range:  0 - 100  Description:  Chance of baby being born with the hydrophobic trait.")]
		[Tunable]
		private static float kChanceOfHydrophobic = 30f;

		[TunableComment("The minimum distance a sim will move away when rejected")]
		[Tunable]
		public static float kMinDistanceToMoveAwayFromShower = 1f;

		[Tunable]
		[TunableComment("The maximum distance a sim will move away when rejected")]
		public static float kMaxDistanceToMoveAwayFromShower = 3f;

		[Tunable]
		[TunableComment("Booby Trap Component Tuning.")]
		private static BoobyTrapComponent.BoobyTrapTuning kBoobyTrapTuning = new BoobyTrapComponent.BoobyTrapTuning();

		[TunableComment("Minimum fairy skill level requirement for the fairy booby trap interaction")]
		[Tunable]
		public static int kRequiredFairySkillLevel = 3;

		[TunableComment("Booby Trap Dye Shower Hair Color ")]
		[Tunable]
		private static int[] kShowerDyeHairColor1 = new int[3] { 255, 255, 0 };

		[Tunable]
		[TunableComment("Booby Trap Dye Shower Hair Color ")]
		private static int[] kShowerDyeHairColor2 = new int[3] { 0, 255, 255 };

		[Tunable]
		[TunableComment("Booby Trap Dye Shower Hair Color ")]
		private static int[] kShowerDyeHairColor3 = new int[3] { 255, 0, 255 };

		[Tunable]
		[TunableComment("This value is multiplied by the shower time if the showering sim has the brooding trait. (deafult 1.14)")]
		public static float kBroodingShowerTimeMultiplier = 1.15f;

		[Tunable]
		[TunableComment("Hygiene motive modifier for PlantSim taking a shower")]
		private static float kPlantSimHygieneModifier = 1.5f;

		private static int[][] kShowerDyeHairColors = new int[3][] { kShowerDyeHairColor1, kShowerDyeHairColor2, kShowerDyeHairColor3 };

		public abstract CleanableComponent.Tuning CleanableTuning { get; }

		public abstract RepairableComponent.Tuning RepairableTuning { get; }

		public abstract PuddleManager.FlowingPuddleTuning PuddleTuning { get; }

		public BoobyTrapComponent.BoobyTrapTuning BoobyTrapTuning
		{
			get
			{
				return kBoobyTrapTuning;
			}
		}

		public abstract Tuning TuningShower { get; }

		public bool IsShowerTub
		{
			get
			{
				return false;
			}
		}

		public VisualEffect BrokenFX
		{
			get
			{
				return mBrokenShowerFX;
			}
			set
			{
				mBrokenShowerFX = value;
			}
		}

		public override SimQueue SimLine
		{
			get
			{
				return Line;
			}
		}

		public virtual bool ShouldGetColdShower
		{
			get
			{
				return false;
			}
		}

		public Sim SimInShower
		{
			get
			{
				return mSimInShower;
			}
			set
			{
				mSimInShower = value;
			}
		}

		public virtual string SteamVfxName
		{
			get
			{
				return "ep4ShowerSteam";
			}
		}

		public string SetTrapInteractionName
		{
			get
			{
				return LocalizeString("SetBoobyTrap");
			}
		}

		public string SetTrapInteractionTooltip
		{
			get
			{
				return LocalizeString("SetBoobyTrapTooltip");
			}
		}

		public Slot TrapFxSlot
		{
			get
			{
				return Slot.FXJoint_0;
			}
		}

		public Origin PrankedBuffOrigin
		{
			get
			{
				SimDescription simDescription = ((BoobyTrapComponent.TrapSetter != 0) ? SimDescription.Find(BoobyTrapComponent.TrapSetter) : null);
				if (simDescription != null && simDescription.IsFairy)
				{
					return Origin.FromFairy;
				}
				return Origin.FromPrankShower;
			}
		}

		public static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/Plumbing/Shower:" + name, parameters);
		}

		public Shower()
		{
		}

		public override void OnStartup()
		{
			AddComponent<ShowerCleanable>(new object[1] { CleanableTuning });
			AddComponent<ShowerRepairable>(new object[2]
			{
				RepairableComponent.RepairableType.Plumbing,
				RepairableTuning
			});
			if (GameUtils.IsInstalled(ProductVersion.EP4) || GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddComponent<BoobyTrapComponent>(new object[1] { kBoobyTrapTuning });
			}
			else
			{
				RemoveComponent<BoobyTrapComponent>();
			}
			List<Upgrade> list = new List<Upgrade>();
			list.Add(Upgrade.Unbreakable);
			list.Add(Upgrade.SelfCleaning);
			AddComponent<UpgradableComponent>(new object[1] { list });
			AddInteraction(CleanShower.Singleton);
			AddInteraction(RepairShower.Singleton);
			AddInteraction(PutOutSelf.Singleton);
			AddInteraction(TakeShower.Singleton);
			AddInteraction(UpgradePreventBreakage.Singleton);
			AddInteraction(UpgradeSelfCleaning.Singleton);
			AddInteraction(Tinker.Singleton);
			AddInteraction(WooHooInShower.Singleton);
			AddInteraction(WooHooInShower.TryForBabySingleton);
			AddInteraction(MagicWand.CastIceBlastPlumbing.Singleton);
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
			debugInteractions.Add(DEBUG_GiveOnFireBuff.Singleton);
		}

		public override void Dispose()
		{
			if (mBrokenShowerFX != null)
			{
				mBrokenShowerFX.Stop();
				mBrokenShowerFX.Dispose();
				mBrokenShowerFX = null;
			}
			base.Dispose();
		}

		public bool CanSetTrap(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			return !Repairable.Broken;
		}

		public bool CanSetFairyTrap(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (sim != null && GameUtils.IsInstalled(ProductVersion.EP7))
			{
				if (sim.SkillManager.GetSkillLevel(SkillNames.FairyMagic) < kRequiredFairySkillLevel)
				{
					return false;
				}
				if (Repairable != null && Repairable.Broken)
				{
					return false;
				}
				if (ActorsUsingMe.Count == 0 && sim.SimDescription.IsFairy)
				{
					return true;
				}
			}
			return false;
		}

		public StateMachineClient GetSetTrapStateMachine(Sim sim)
		{
			string stateName = "Enter";
			if (sim.CurrentInteraction is FairySetBoobyTrap)
			{
				stateName = "EnterFairy";
			}
			StateMachineClient stateMachineClient = StateMachineClient.Acquire(this, "Shower");
			stateMachineClient.SetActor("x", sim);
			stateMachineClient.SetActor("Shower", this);
			stateMachineClient.EnterState("x", stateName);
			stateMachineClient.SetParameter("IsShowerTub", IsShowerTub);
			stateMachineClient.SetParameter("SimShouldCloseDoor", false);
			return stateMachineClient;
		}

		public bool PreSetTrap(Sim sim, StateMachineClient smc)
		{
			if (!RouteToShower(sim))
			{
				return false;
			}
			AddToUseList(sim);
			return true;
		}

		public bool SetTrap(Sim sim, StateMachineClient smc)
		{
			if (sim.CurrentInteraction is FairySetBoobyTrap)
			{
				smc.RequestState("x", "SetFairyTrap");
			}
			else
			{
				smc.RequestState("x", "Set Booby Trap");
			}
			return true;
		}

		public void PostSetTrap(Sim sim, StateMachineClient smc)
		{
			if (sim.CurrentInteraction is FairySetBoobyTrap)
			{
				smc.RequestState("x", "ExitFairy");
			}
			else
			{
				smc.RequestState("x", "Exit Working");
			}
			RemoveFromUseList(sim);
		}

		public bool TriggerTrap(Sim sim)
		{
			return true;
		}

		public InteractionInstance GetSetTrapInteraction(Sim sim)
		{
			if (!BoobyTrapComponent.IsValidToSetTrapForAnotherSimByThisSim(sim))
			{
				return null;
			}
			return SetBoobyTrap.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), false, true);
		}

		public InteractionInstance GetSetTrapForInteraction(Sim sim)
		{
			SimDescription simDescription = ((BoobyTrapComponent.TrapSetter != 0) ? SimDescription.Find(BoobyTrapComponent.TrapSetter) : null);
			if (simDescription != null && !BoobyTrapComponent.IsValidToSetTrapForAnotherSimByThisSim(simDescription.CreatedSim))
			{
				return null;
			}
			return TakeShower.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), false, false);
		}

		public void FailSettingTrap(Sim sim, StateMachineClient smc)
		{
			smc.RequestState("x", "FailSetBoobyTrap");
			sim.BuffManager.AddElement(BuffNames.Soaked, Origin.FromFailedFairyTrap);
		}

		public bool repairCheck(Sim Actor, IGameObject Target, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (Actor.SkillManager.GetSkillLevel(SkillNames.FairyMagic) < kRequiredFairySkillLevelRepair)
			{
				return false;
			}
			return true;
		}

		public string JazzStateMachineName()
		{
			return "Shower";
		}

		public string JazzEnterState()
		{
			return "Enter";
		}

		public string JazzLoopState()
		{
			return "Loop Repair";
		}

		public string JazzExitState()
		{
			return "Exit Working";
		}

		public void JazzSetParam(StateMachineClient smc, Sim Actor, IGameObject Target)
		{
			Shower shower = Target as Shower;
			smc.SetActor("x", Actor);
			smc.EnterState("x", JazzEnterState());
			smc.SetActor("Shower", shower);
			smc.SetParameter("IsShowerTub", shower.IsShowerTub);
			smc.SetParameter("SimShouldCloseDoor", false);
			smc.SetParameter("SimShouldClothesChange", false);
			smc.SetEffectActor("showerWaterBreak", shower.BrokenFX);
			smc.SetParameter("Age", Actor.SimDescription.Age);
		}

		public Slot[] RepairRountingSlots()
		{
			return new Slot[1] { Slot.RoutingSlot_0 };
		}

		public void StartRepairVFX()
		{
		}

		public void StopRepairVFX()
		{
			StopBrokenFXImmediate();
			PuddleManager.RemoveFlowingPuddle(this);
		}

		public bool IsLeftHanded()
		{
			return true;
		}

		protected bool RouteToShower(Sim s)
		{
			return s.RouteToSlotAndCheckInUse(this, Slot.RoutingSlot_0);
		}

		public void ScriptEventCallback(StateMachineClient sender, IEvent evt)
		{
			if (BrokenFX != null)
			{
				BrokenFX.Start();
			}
		}

		public void StartBrokenFXInAnim(StateMachineClient smc)
		{
			BrokenFX = VisualEffect.Create("showerWaterBreak");
			BrokenFX.ParentTo(this, Slot.FXJoint_0);
			smc.AddOneShotScriptEventHandler(100u, ScriptEventCallback);
		}

		public void StartBrokenFXImmediate()
		{
			BrokenFX = VisualEffect.Create("showerWaterBreak");
			BrokenFX.ParentTo(this, Slot.FXJoint_0);
			BrokenFX.Start();
		}

		public void StopBrokenFXInAnim(StateMachineClient smc)
		{
			if (BrokenFX != null)
			{
				smc.SetEffectActor("showerWaterBreak", BrokenFX);
			}
			BrokenFX = null;
		}

		public void StopBrokenFXImmediate()
		{
			if (BrokenFX != null)
			{
				BrokenFX.Stop();
				BrokenFX = null;
			}
		}

		private static void WaitToLeaveShower(Sim actor, IShowerable shower)
		{
			GameObject gameObject = shower as GameObject;
			if (gameObject != null)
			{
				gameObject.EnableFootprintAndPushSims(824351308u, actor);
				while (gameObject.IsRoutingSlotObstructed(actor, Slot.RoutingSlot_0))
				{
					Simulator.Sleep(5u);
				}
			}
		}

		private static void ApplyPostShowerEffects(Sim actor, IShowerable shower)
		{
			BuffManager buffManager = actor.BuffManager;
			buffManager.RemoveElement(BuffNames.Singed);
			buffManager.RemoveElement(BuffNames.SingedElectricity);
			buffManager.RemoveElement(BuffNames.GarlicBreath);
			buffManager.RemoveElement(BuffNames.MosquitoDefense);
			SimDescription simDescription = actor.SimDescription;
			simDescription.RemoveFacePaint();
			if (simDescription.IsMummy)
			{
				buffManager.AddElement(BuffNames.Soaked, Origin.FromShower);
			}
			if (RandomUtil.RandomChance(shower.TuningShower.ChanceOfExhileratingShowerBuff))
			{
				buffManager.AddElement(BuffNames.ExhilaratingShower, Origin.FromNiceShower);
			}
			if (actor.HasTrait(TraitNames.Hydrophobic))
			{
				actor.PlayReaction(ReactionTypes.Cry, shower as GameObject, ReactionSpeed.AfterInteraction);
			}
			else if (shower.ShouldGetColdShower)
			{
				actor.BuffManager.AddElement(BuffNames.ColdShower, Origin.FromCheapShower);
				EventTracker.SendEvent(EventTypeId.kGotColdShowerBuff, actor, shower);
			}
			else if (shower.Cleanable.NeedsToBeCleaned)
			{
				actor.PlayReaction(ReactionTypes.Retch, shower as GameObject, ReactionSpeed.AfterInteraction);
			}
			actor.Motives.SetMax(CommodityKind.Hygiene);
		}

		public static List<Sim> GetPotentialLovers(Sim Actor, Lot targetLot, bool tryForBaby, bool isShowerDirty)
		{
			List<Sim> list = new List<Sim>();
			GreyedOutTooltipCallback greyedOutTooltipCallback = null;
			foreach (Sim sim in targetLot.GetSims())
			{
				if (!sim.IsSleeping && !sim.SimDescription.IsRobot && !sim.TraitManager.HasElement(TraitNames.Hydrophobic) && (!isShowerDirty || !sim.TraitManager.HasElement(TraitNames.Neat)) && Actor.CanGetRomantic(sim, true) && (!tryForBaby || Pregnancy.CanTryForBaby(Actor, sim, ref greyedOutTooltipCallback)))
				{
					list.Add(sim);
				}
			}
			return list;
		}
	}
}
