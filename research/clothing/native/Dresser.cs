using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActiveCareer;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.ShelvesStorage
{
	public abstract class Dresser : GameObject, ICanBeDusted, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IPetGuardable
	{
		public sealed class CreateAnOutfit : Interaction<Sim, Dresser>
		{
			private sealed class Definition : InteractionDefinition<Sim, Dresser, CreateAnOutfit>
			{
				protected override bool Test(Sim a, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!ChangeClothes.Test(a, target, ref greyedOutTooltipCallback))
					{
						return false;
					}
					if (a.BuffManager != null && a.BuffManager.HasTransformBuff())
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(a.IsFemale, "Gameplay/Buffs/BuffTransformation:CantChangeClothesTooltip", a));
						return false;
					}
					if (a.BuffManager.HasElement(BuffNames.EmbarrassedClothesHidden) || a.CurrentOutfitCategory == OutfitCategories.SkinnyDippingTowel)
					{
						greyedOutTooltipCallback = ChangeClothes.ClothesHiddenCallback;
						return false;
					}
					return a.SimDescription.IsUsingRegularOutfits;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private bool mTookSemaphore;

			private static string CareerOutfitCallback()
			{
				return ChangeClothes.LocalizeString("CareerOutfitTooltip");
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
				if (IntroTutorial.IsRunning && !IntroTutorial.AreYouExitingTutorial())
				{
					return false;
				}
				if (!Target.RouteAndOpenDrawer(this, Actor))
				{
					return false;
				}
				if (Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress)
				{
					BeginCommodityUpdates();
					bool flag = Target.CloseDrawerAndExit(this, Actor);
					EndCommodityUpdates(flag);
					return flag;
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
				while (Gameflow.CurrentGameSpeed == Sims3.SimIFace.Gameflow.GameSpeed.Pause || MoveDialog.InProgress())
				{
					Simulator.Sleep(0u);
				}
				BeginCommodityUpdates();
				SimDescription simDescription = Actor.SimDescription;
				if (simDescription == null)
				{
					throw new Exception("ChangeOutfit:  sim doesn't have a description!");
				}
				CASChangeReporter.Instance.ClearChanges();
				GameStates.TransitionToCASDresserMode();
				CASLogic singleton = CASLogic.GetSingleton();
				bool flag2 = false;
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
					EventTracker.SendEvent(EventTypeId.kPlannedOutfit, Actor, Target);
					flag2 = Target.CloseDrawerAndExit(this, Actor);
					Actor.InteractionQueue.CancelAllInteractionsByType(ChangeClothes.Singleton);
				}
				finally
				{
					simDescription.AgingYearsSinceLastAgeTransition = agingYearsSinceLastAgeTransition;
				}
				EndCommodityUpdates(flag2);
				if (Actor.CurrentOutfitIndex > simDescription.GetOutfitCount(Actor.CurrentOutfitCategory))
				{
					Actor.UpdateOutfitInfo();
				}
				Actor.RecreateOccupationOutfits();
				HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
				hudModel.NotifySimChanged(Actor.ObjectId);
				return flag2;
			}
		}

		public class ChangeClothes : Interaction<Sim, Dresser>
		{
			private sealed class Definition : InteractionDefinition<Sim, Dresser, ChangeClothes>
			{
				protected override string GetInteractionName(Sim actor, Dresser target, InteractionObjectPair iop)
				{
					return OutfitUtils.GetChangeClothesInteractionName(actor);
				}

				protected override bool Test(Sim a, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return ChangeClothes.Test(a, target, ref greyedOutTooltipCallback);
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					OutfitUtils.PopulatePieMenuPickerWithOutfits(ref parameters, out listObjs, out headers, out NumSelectableRows);
				}
			}

			[DoesntRequireTuning]
			private sealed class ForceDefinition : InteractionDefinition<Sim, Dresser, ChangeClothes>
			{
				protected override bool Test(Sim a, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.BuffManager.HasElement(BuffNames.Singed) || a.BuffManager.HasElement(BuffNames.SingedElectricity))
					{
						return false;
					}
					return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/ShelvesStorage/Dresser/ChangeClothes";

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			public static readonly InteractionDefinition Singleton = new Definition();

			public static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/ShelvesStorage/Dresser/ChangeClothes:" + name, parameters);
			}

			private static string SingedCallback()
			{
				return LocalizeString("SingedTooltip");
			}

			public static string PregnantCallback()
			{
				return LocalizeString("PregnantTooltip");
			}

			public static string ClothesHiddenCallback()
			{
				return LocalizeString("ClothesHiddenTooltip");
			}

			public static bool Test(Sim a, Dresser target, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.BuffManager != null && a.BuffManager.DisallowClothesChange())
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(a.IsFemale, "Gameplay/Buffs/BuffTransformation:CantChangeClothesTooltip", a));
					return false;
				}
				if (a.SimDescription.Age == CASAgeGenderFlags.Baby || a.OccultManager.DisallowClothesChange())
				{
					return false;
				}
				if (a.BuffManager.HasElement(BuffNames.Singed) || a.BuffManager.HasElement(BuffNames.SingedElectricity) || a.CurrentOutfitCategory == OutfitCategories.Singed)
				{
					greyedOutTooltipCallback = SingedCallback;
					return false;
				}
				return target.InteractionCommonTest(a, ref greyedOutTooltipCallback);
			}

			protected override bool Run()
			{
				ResourceKey kInvalidResourceKey = ResourceKey.kInvalidResourceKey;
				if (InteractionDefinition is ForceDefinition)
				{
					kInvalidResourceKey = Actor.ChooseValidKeyForRandomOutfitCategoryOtherThanCurrent();
				}
				else
				{
					if (SelectedObjects == null || SelectedObjects.Count != 1)
					{
						return false;
					}
					kInvalidResourceKey = (ResourceKey)SelectedObjects[0];
				}
				mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, kInvalidResourceKey);
				mSwitchOutfitHelper.Start();
				if (!Target.RouteAndOpenDrawer(this, Actor))
				{
					return false;
				}
				BeginCommodityUpdates();
				if (Target.IsActorTrailerVariant)
				{
					mSwitchOutfitHelper.ChangeOutfit();
				}
				else
				{
					mSwitchOutfitHelper.Wait(true);
					mSwitchOutfitHelper.AddScriptEventHandler(this);
					AnimateSim("ClothesSpin");
				}
				Actor.MarkUserDirectedClothingChange();
				bool flag = Target.CloseDrawerAndExit(this, Actor);
				EndCommodityUpdates(flag);
				HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
				hudModel.NotifySimChanged(Actor.ObjectId);
				return flag;
			}

			public override void Cleanup()
			{
				if (mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = null;
				}
				base.Cleanup();
			}
		}

		protected class PutOnUniform : Interaction<Sim, Dresser>
		{
			private sealed class Definition : InteractionDefinition<Sim, Dresser, PutOnUniform>
			{
				protected override bool Test(Sim actor, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (actor.SimDescription.IsUsingMaternityOutfits)
					{
						greyedOutTooltipCallback = ChangeClothes.PregnantCallback;
						return false;
					}
					if (target.IsActorTrailerVariant)
					{
						return false;
					}
					return ChangeClothes.Test(actor, target, ref greyedOutTooltipCallback);
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Dresser target, List<InteractionObjectPair> results)
				{
					GreyedOutTooltipCallback greyedOutTooltipCallback = null;
					if (!Test(actor, target, false, ref greyedOutTooltipCallback))
					{
						results.Add(iop);
						return;
					}
					string interactionName = Singleton.GetInteractionName(actor, target, iop);
					int num = 0;
					foreach (Career allCareer in actor.CareerManager.AllCareers)
					{
						List<CareerLevel> uniqueUniforms = GetUniqueUniforms(actor, allCareer);
						if (uniqueUniforms.Count > 0)
						{
							num++;
						}
						string text = Occupation.GetLocalizedCareerName(allCareer.Guid, actor.SimDescription) + Localization.Ellipsis;
						foreach (CareerLevel item in uniqueUniforms)
						{
							ItemDefinition itemDefinition = new ItemDefinition();
							itemDefinition.mMenuPath = new string[2] { interactionName, text };
							itemDefinition.mMenuText = item.GetLocalizedName(actor.SimDescription);
							itemDefinition.mUniformKey = GetUniformKey(actor, item);
							results.Add(new InteractionObjectPair(itemDefinition, target));
						}
					}
					foreach (Sims3.Gameplay.ActiveCareer.ActiveCareer allActiveCareer in actor.CareerManager.AllActiveCareers)
					{
						List<int> uniqueUniforms2 = GetUniqueUniforms(actor, allActiveCareer);
						if (uniqueUniforms2.Count > 0)
						{
							num++;
						}
						string careerName = allActiveCareer.CareerName;
						foreach (int item2 in uniqueUniforms2)
						{
							ItemDefinition itemDefinition2 = new ItemDefinition();
							itemDefinition2.mMenuPath = new string[2] { interactionName, careerName };
							itemDefinition2.mMenuText = allActiveCareer.LevelJobTitle(item2);
							itemDefinition2.mUniformKey = allActiveCareer.GetUniformKeyForLevel(item2);
							results.Add(new InteractionObjectPair(itemDefinition2, target));
						}
					}
					if (results.Count >= 10 && num != 1)
					{
						return;
					}
					foreach (InteractionObjectPair result in results)
					{
						ItemDefinition itemDefinition3 = result.InteractionDefinition as ItemDefinition;
						if (itemDefinition3 != null)
						{
							itemDefinition3.mMenuPath = new string[1] { itemDefinition3.mMenuPath[0] };
						}
					}
				}

				private static List<CareerLevel> GetUniqueUniforms(Sim actor, Career career)
				{
					CareerLevel careerLevel = career.CurLevel;
					ResourceKey[] array = new ResourceKey[careerLevel.Level + 2];
					CareerLevel[] array2 = new CareerLevel[careerLevel.Level + 2];
					do
					{
						int level = careerLevel.Level;
						array2[level] = careerLevel;
						array[level] = GetUniformKey(actor, careerLevel);
						careerLevel = careerLevel.LastLevel;
					}
					while (careerLevel != null);
					List<CareerLevel> list = new List<CareerLevel>();
					for (int i = career.Level1.Level; array2[i] != null; i++)
					{
						ResourceKey resourceKey = array[i];
						ResourceKey resourceKey2 = array[i + 1];
						if (resourceKey != ResourceKey.kInvalidResourceKey && resourceKey != resourceKey2)
						{
							list.Add(array2[i]);
						}
					}
					list.Reverse();
					return list;
				}

				private static List<int> GetUniqueUniforms(Sim actor, Sims3.Gameplay.ActiveCareer.ActiveCareer career)
				{
					List<ResourceKey> list = new List<ResourceKey>();
					List<int> list2 = new List<int>();
					for (int num = career.Level; num >= 0; num--)
					{
						ResourceKey uniformKeyForLevel = career.GetUniformKeyForLevel(num);
						if (uniformKeyForLevel != ResourceKey.kInvalidResourceKey && !list.Contains(uniformKeyForLevel))
						{
							list.Add(uniformKeyForLevel);
							list2.Add(num);
						}
					}
					List<int> list3 = new List<int>();
					int num2 = 0;
					foreach (ResourceKey item in list)
					{
						if (World.ResourceExists(item))
						{
							list3.Add(list2[num2]);
						}
						num2++;
					}
					list3.Reverse();
					return list3;
				}

				private static ResourceKey GetUniformKey(Sim actor, CareerLevel level)
				{
					return level.GetCareerUniformKey(actor.SimDescription.Age, actor.SimDescription.Gender);
				}
			}

			[DoesntRequireTuning]
			private sealed class ItemDefinition : InteractionDefinition<Sim, Dresser, PutOnUniform>
			{
				public string[] mMenuPath;

				public string mMenuText;

				public ResourceKey mUniformKey;

				protected override string GetInteractionName(Sim actor, Dresser target, InteractionObjectPair iop)
				{
					return mMenuText;
				}

				public override string[] GetPath(bool isFemale)
				{
					return mMenuPath;
				}

				protected override bool Test(Sim a, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.IsActorTrailerVariant)
					{
						return false;
					}
					return ChangeClothes.Test(a, target, ref greyedOutTooltipCallback);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			protected override bool Run()
			{
				ItemDefinition itemDefinition = InteractionDefinition as ItemDefinition;
				return StaticRun(Actor, itemDefinition.mUniformKey, this, mSwitchOutfitHelper, Target);
			}

			public static bool StaticRun(Sim actor, ResourceKey uniformKey, InteractionInstance instance, Sim.SwitchOutfitHelper switchOutfitHelper, Dresser target)
			{
				ResourceKey resourceKey = ResourceKey.CreateOutfitKey(UniversityMascot.GenerateMascotOutfitName(actor.IsFemale, MascotOutfitType.Llama), ResourceUtils.ProductVersionToGroupId(ProductVersion.EP9));
				ResourceKey kInvalidResourceKey = ResourceKey.kInvalidResourceKey;
				kInvalidResourceKey = ((!(uniformKey == resourceKey)) ? Sim.CreateAndAddTempOutfit(actor, uniformKey) : UniversityMascot.AddMascotUniform(actor.SimDescription, MascotOutfitType.Llama));
				if (kInvalidResourceKey != ResourceKey.kInvalidResourceKey)
				{
					switchOutfitHelper = new Sim.SwitchOutfitHelper(actor, kInvalidResourceKey);
					switchOutfitHelper.Start();
					if (!target.RouteAndOpenDrawer(instance, actor))
					{
						return false;
					}
					instance.BeginCommodityUpdates();
					switchOutfitHelper.Wait(true);
					switchOutfitHelper.AddScriptEventHandler(instance);
					instance.AnimateSim("ClothesSpin");
					actor.MarkUserDirectedClothingChange();
					bool flag = target.CloseDrawerAndExit(instance, actor);
					instance.EndCommodityUpdates(flag);
					if (uniformKey == resourceKey && actor.TraitManager.HasElement(TraitNames.JuniorMascotHiddenTrait))
					{
						actor.BuffManager.AddElement(BuffNames.JuniorMascot, Origin.FromWearingMascotUniform);
					}
					return flag;
				}
				return false;
			}

			public override void Cleanup()
			{
				if (mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = null;
				}
				base.Cleanup();
			}
		}

		protected class PutOnGraduationRobes : Interaction<Sim, Dresser>
		{
			private sealed class Definition : InteractionDefinition<Sim, Dresser, PutOnGraduationRobes>
			{
				protected override bool Test(Sim actor, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (actor.SimDescription.AlmaMater == AlmaMater.None || actor.CurrentOutfit.Key == actor.GraduationOutfitKey)
					{
						return false;
					}
					if (actor.SimDescription.IsUsingMaternityOutfits)
					{
						greyedOutTooltipCallback = ChangeClothes.PregnantCallback;
						return false;
					}
					if (target.IsActorTrailerVariant)
					{
						return false;
					}
					return ChangeClothes.Test(actor, target, ref greyedOutTooltipCallback);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			protected override bool Run()
			{
				ResourceKey resourceKey = School.GraduationUniform(Actor.SimDescription);
				mSwitchOutfitHelper = new Sim.SwitchOutfitHelper(Actor, resourceKey);
				mSwitchOutfitHelper.Start();
				if (!Target.RouteAndOpenDrawer(this, Actor))
				{
					return false;
				}
				BeginCommodityUpdates();
				mSwitchOutfitHelper.Wait(true);
				mSwitchOutfitHelper.AddScriptEventHandler(this);
				AnimateSim("ClothesSpin");
				Actor.GraduationOutfitKey = resourceKey;
				Actor.MarkUserDirectedClothingChange();
				bool flag = Target.CloseDrawerAndExit(this, Actor);
				EndCommodityUpdates(flag);
				return flag;
			}

			public override void Cleanup()
			{
				if (mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = null;
				}
				base.Cleanup();
			}
		}

		protected sealed class WearSpecialUniform : Interaction<Sim, Dresser>
		{
			private sealed class Definition : InteractionDefinition<Sim, Dresser, WearSpecialUniform>
			{
				protected override bool Test(Sim actor, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (actor.SimDescription.IsUsingMaternityOutfits)
					{
						greyedOutTooltipCallback = ChangeClothes.PregnantCallback;
						return false;
					}
					if (target.IsActorTrailerVariant)
					{
						return false;
					}
					if (actor.IsPet)
					{
						return false;
					}
					return ChangeClothes.Test(actor, target, ref greyedOutTooltipCallback);
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Dresser target, List<InteractionObjectPair> results)
				{
					GreyedOutTooltipCallback greyedOutTooltipCallback = null;
					if (!Test(actor, target, false, ref greyedOutTooltipCallback))
					{
						results.Add(iop);
						return;
					}
					string interactionName = Singleton.GetInteractionName(actor, target, iop);
					bool flag = false;
					foreach (ulong value in Enum.GetValues(typeof(ServiceType)))
					{
						ServiceType serviceType = (ServiceType)value;
						if ((int)(serviceType & actor.Household.ServiceUniforms) == 0)
						{
							continue;
						}
						string text = serviceType.ToString();
						if ((ServiceNPCSpecifications.GetAppropriateAges(text) & actor.SimDescription.Age) != 0)
						{
							ItemDefinition itemDefinition = new ItemDefinition();
							itemDefinition.mMenuPath = new string[1] { interactionName };
							itemDefinition.mMenuText = Localization.LocalizeString("Ui/Caption/Services/Service:" + text);
							string uniformName;
							if (ServiceNPCSpecifications.TryGetUniform(text, actor.SimDescription.Gender, out itemDefinition.mUniformKey, out uniformName))
							{
								results.Add(new InteractionObjectPair(itemDefinition, target));
								flag = true;
							}
						}
					}
					if (actor.Household.ServiceUniforms != ServiceType.None && !flag)
					{
						ItemDefinition itemDefinition2 = new ItemDefinition();
						itemDefinition2.mMenuPath = null;
						itemDefinition2.mMenuText = interactionName;
						itemDefinition2.mUniformKey = ResourceKey.kInvalidResourceKey;
						results.Add(new InteractionObjectPair(itemDefinition2, target));
					}
				}
			}

			[DoesntRequireTuning]
			private sealed class ItemDefinition : InteractionDefinition<Sim, Dresser, WearSpecialUniform>
			{
				private const string sLocalizationKey = "Gameplay/Objects/ShelvesStorage/Dresser/WearSpecialUniform/ItemDefinition";

				public string[] mMenuPath;

				public string mMenuText;

				public ResourceKey mUniformKey;

				private static string LocalizeString(string name, params object[] parameters)
				{
					return Localization.LocalizeString("Gameplay/Objects/ShelvesStorage/Dresser/WearSpecialUniform/ItemDefinition:" + name, parameters);
				}

				protected override string GetInteractionName(Sim actor, Dresser target, InteractionObjectPair iop)
				{
					return mMenuText;
				}

				public override string[] GetPath(bool isFemale)
				{
					if (mMenuPath == null)
					{
						return base.GetPath(isFemale);
					}
					return mMenuPath;
				}

				protected override bool Test(Sim a, Dresser target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (mUniformKey == ResourceKey.kInvalidResourceKey)
					{
						greyedOutTooltipCallback = WrongAgeCallback;
						return false;
					}
					if (target.IsActorTrailerVariant)
					{
						return false;
					}
					return ChangeClothes.Test(a, target, ref greyedOutTooltipCallback);
				}

				private string WrongAgeCallback()
				{
					return LocalizeString("WrongAgeText");
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			protected override bool Run()
			{
				ItemDefinition itemDefinition = InteractionDefinition as ItemDefinition;
				return PutOnUniform.StaticRun(Actor, itemDefinition.mUniformKey, this, mSwitchOutfitHelper, Target);
			}

			public override void Cleanup()
			{
				if (mSwitchOutfitHelper != null)
				{
					mSwitchOutfitHelper.Dispose();
					mSwitchOutfitHelper = null;
				}
				base.Cleanup();
			}
		}

		protected sealed class DEBUGSwitchToPrevious : Interaction<Sim, IGameObject>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, IGameObject, DEBUGSwitchToPrevious>
			{
				protected override string GetInteractionName(Sim a, IGameObject target, InteractionObjectPair interaction)
				{
					return "DEBUG: Previous Outfit";
				}

				protected override bool Test(Sim a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Actor.SwitchToPreviousOutfitWithSpin();
				return true;
			}
		}

		[Tunable]
		[TunableComment("Range: Positive integers.  Description:  Maximum number of Sims that can wait in line.")]
		private static int kMaximumNumberOfSimsInLine = 3;

		[TunableComment("Range: Positive floats.  Description: Amount of Sim minutes a Sim will wait in line before timing out and exiting.")]
		[Tunable]
		public static float kTimeToWaitInLine = 15f;

		public static readonly string k1x1FootprintClosed = "dresser1x1_ftp_pathingShape";

		public static readonly string k1x1FootprintOpen = "dresser1x1_ftp_pathing_drwrOpenShape";

		public static readonly string k2x1FootprintClosed = "dresser2x1_ftp_pathingShape";

		public static readonly string k2x1FootprintOpen = "dresser2x1_ftp_pathing_drwrOpenShape";

		protected static Slot[] sRouteSlotsAll = new Slot[1] { Slots.Hash("Routing") };

		protected static SitDirection[] sDirectionsAll;

		public SimQueue Line = new SimQueue(SimQueue.WaitLocation.HangAroundNearObject, kMaximumNumberOfSimsInLine);

		public override SimQueue SimLine
		{
			get
			{
				return Line;
			}
		}

		public virtual bool IsActorTrailerVariant
		{
			get
			{
				return false;
			}
		}

		public PrivateEyeInteractions.DustingLoopState AnimationStateName
		{
			get
			{
				return PrivateEyeInteractions.DustingLoopState.DustCounterLoop;
			}
		}

		public SurfaceHeight HeightForDusting
		{
			get
			{
				return SurfaceHeight.Counter;
			}
		}

		public Dresser()
		{
		}

		public override void OnStartup()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				List<PetSurfaceData> list = new List<PetSurfaceData>();
				list.Add(new PetSurfaceData(PartArea.Right, Slot.None, Slot.ContainmentSlot_4, PetSurfaceData.JumpStyle.RadialRoute));
				list.Add(new PetSurfaceData(PartArea.Left, Slot.None, Slot.ContainmentSlot_5, PetSurfaceData.JumpStyle.RadialRoute));
				AddComponent<PetSurfaceComponent>(new object[2]
				{
					list,
					PetSurfaceComponent.kAdultAndElderCats
				});
			}
			if (GameUtils.IsInstalled(ProductVersion.EP5) || GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddComponent<ScratchableRepairable>(new object[0]);
			}
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddInteraction(MidasTouch.Singleton);
			}
			AddInteraction(ChangeClothes.Singleton);
			AddInteraction(CreateAnOutfit.Singleton);
			AddInteraction(PutOnUniform.Singleton);
			AddInteraction(WearSpecialUniform.Singleton);
			AddInteraction(PutOnGraduationRobes.Singleton);
			AddInteraction(Sim.FreakOutAtObject.Singleton);
		}

		public override void OnLoad()
		{
			RemoveComponent<PetSurfaceComponent>();
			base.OnLoad();
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
			debugInteractions.Add(DEBUGSwitchToPrevious.Singleton);
		}

		public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
		{
			if (objectToPlaceInSlot is FishBowlBase)
			{
				return false;
			}
			if (!IsSlotUseable(slot))
			{
				return false;
			}
			return base.HandToolAllowPlacementInSlot(objectToPlaceInSlot, slot, checks);
		}

		public abstract void UpdateFootprint(bool drawerOpen, Sim actor);

		public abstract bool IsSlotUseable(Slot slot);

		public virtual bool RouteAndOpenDrawer(InteractionInstance interaction, Sim Actor)
		{
			if (!Line.WaitForTurn(interaction, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, kTimeToWaitInLine))
			{
				return false;
			}
			if (!Actor.RouteToSlot(this, Slots.Hash("Routing")))
			{
				return false;
			}
			foreach (Sim item in ActorsUsingMe)
			{
				if (PetSurfaceComponent == null || PetSurfaceComponent.GetPartSimIsIn(item) == null)
				{
					return false;
				}
			}
			interaction.StandardEntry();
			UpdateFootprint(true, Actor);
			if (Actor.SimDescription.ChildOrAbove)
			{
				interaction.AcquireStateMachine("dresser");
				interaction.UseAutoParameters(TraitNames.Clumsy, TraitNames.HotHeaded, TraitNames.Unlucky);
				interaction.SetActor("x", Actor);
				interaction.SetActor("dresser", this);
				interaction.EnterSim("Enter");
				interaction.AnimateSim("Open");
			}
			return true;
		}

		public virtual bool CloseDrawerAndExit(InteractionInstance interaction, Sim Actor)
		{
			if (Actor.SimDescription.ChildOrAbove)
			{
				interaction.AnimateSim("Close");
				UpdateFootprint(false, interaction.InstanceActor);
				interaction.AnimateSim("Exit");
			}
			interaction.StandardExit();
			return true;
		}

		protected virtual bool InteractionCommonTest(Sim a, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			foreach (Sim item in ActorsUsingMe)
			{
				if (PetSurfaceComponent == null || PetSurfaceComponent.GetPartSimIsIn(item) == null)
				{
					return false;
				}
			}
			return true;
		}

		public bool RouteToObjectForDusting(InteractionInstance ii)
		{
			if (!Line.WaitForTurn(ii, SimQueue.WaitBehavior.CutAheadOfLowerPrioritySims, ExitReason.Default, kTimeToWaitInLine))
			{
				return false;
			}
			return ii.InstanceActor.RouteToSlotAndCheckInUse(this, Slots.Hash("Routing"));
		}

		static Dresser()
		{
			SitDirection[] array = new SitDirection[1];
			sDirectionsAll = array;
		}
	}
}
