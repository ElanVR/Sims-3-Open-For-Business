using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Misc;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Miscellaneous.Shopping
{
	public class ClothingPedestal : ShoppingPedestal, IClothingPedestal, IBuildBuyListener, IHasWorldBuilderData, IOverrideHandToolCloneObject, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public sealed class OutfitNameVersion
		{
			public string outfitName;

			public ProductVersion DataVersion;

			public OutfitNameVersion(string theoutfitName, ProductVersion pVer)
			{
				outfitName = theoutfitName;
				DataVersion = pVer;
			}
		}

		public sealed class MannequinRowInfo
		{
			public string mNakedOutfitName;

			public Dictionary<OutfitCategories, int> mOutfitCost = new Dictionary<OutfitCategories, int>();

			public Dictionary<OutfitCategories, List<OutfitNameVersion>> sDefaultOutfitsForCategory = new Dictionary<OutfitCategories, List<OutfitNameVersion>>();
		}

		private sealed class DisplayOutfit : Interaction<Sim, ClothingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ClothingPedestal, DisplayOutfit>
			{
				public string MenuText = string.Empty;

				public OutfitCategories mClothingCat = OutfitCategories.Everyday;

				public Definition()
				{
				}

				public Definition(string text, OutfitCategories cat)
				{
					MenuText = text;
					mClothingCat = cat;
				}

				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.InUse)
					{
						return false;
					}
					return true;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/ScriptObject/DisplayOutfit:InteractionName") + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ClothingPedestal target, List<InteractionObjectPair> results)
				{
					foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
					{
						CASAgeGenderFlags ags = ((actor != null) ? actor.SimDescription.AgeGenderSpecies : CASAgeGenderFlags.None);
						if (target.IsAvailableDisplayCategory(ags, value))
						{
							results.Add(new InteractionObjectPair(new Definition(value.ToString(), value), iop.Target));
						}
					}
				}

				protected override string GetInteractionName(Sim a, ClothingPedestal target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Abstracts/ScriptObject/DisplayOutfit:" + MenuText);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				Definition definition = InteractionDefinition as Definition;
				if (!Autonomous && !AutoSolve)
				{
					return;
				}
				List<OutfitCategories> list = new List<OutfitCategories>();
				foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
				{
					CASAgeGenderFlags ags = ((Actor != null) ? Actor.SimDescription.AgeGenderSpecies : CASAgeGenderFlags.None);
					if (Target.IsAvailableDisplayCategory(ags, value))
					{
						list.Add(value);
					}
				}
				definition.mClothingCat = RandomUtil.GetRandomObjectFromList(list);
				definition.MenuText = definition.mClothingCat.ToString();
			}

			protected override bool Run()
			{
				bool flag = Target.RouteToPedestal(Actor, true);
				if (flag)
				{
					StandardEntry();
					BeginCommodityUpdates();
					Definition definition = InteractionDefinition as Definition;
					EnterStateMachine("ShoppingPedestal", "Enter", "x");
					SetParameter("x:Age", Actor.SimDescription.Age);
					AnimateSim("Change Item");
					Target.RefreshProductIfNecessary(Actor.SimDescription);
					Target.DisplayCategory = definition.mClothingCat;
					Target.ChangeOutfit();
					AnimateSim("Exit");
					EndCommodityUpdates(flag);
					StandardExit();
				}
				return flag;
			}
		}

		private sealed class PlanOutfit : Interaction<Sim, ClothingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ClothingPedestal, PlanOutfit>
			{
				public string mAgeText = string.Empty;

				public string mGenderText = string.Empty;

				public string mClothingCatText = string.Empty;

				public CASAgeGenderFlags mAge = CASAgeGenderFlags.Adult;

				public CASAgeGenderFlags mGender = CASAgeGenderFlags.Female;

				public OutfitCategories mClothingCat = OutfitCategories.Formalwear;

				public Definition()
				{
				}

				public Definition(string ageText, CASAgeGenderFlags age, string genderText, CASAgeGenderFlags gender)
				{
					mAgeText = ageText;
					mGenderText = genderText;
					mGender = gender;
					mAge = age;
				}

				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.LotCurrent == a.LotHome || (a.Household != null && a.Household.RealEstateManager != null && a.Household.RealEstateManager.FindProperty(target.LotCurrent) != null))
					{
						return true;
					}
					return false;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim sim, ClothingPedestal target, List<InteractionObjectPair> results)
				{
					string[] array = new string[5] { "Child", "Teen", "YoungAdult", "Adult", "Elder" };
					CASAgeGenderFlags[] array2 = new CASAgeGenderFlags[5]
					{
						CASAgeGenderFlags.Child,
						CASAgeGenderFlags.Teen,
						CASAgeGenderFlags.YoungAdult,
						CASAgeGenderFlags.Adult,
						CASAgeGenderFlags.Elder
					};
					string[] array3 = new string[2] { "Male", "Female" };
					CASAgeGenderFlags[] array4 = new CASAgeGenderFlags[2]
					{
						CASAgeGenderFlags.Male,
						CASAgeGenderFlags.Female
					};
					for (int i = 0; i < array2.Length; i++)
					{
						for (int j = 0; j < array4.Length; j++)
						{
							results.Add(new InteractionObjectPair(new Definition(Localization.LocalizeString("UI/Feedback/CAS:" + array[i]), array2[i], Localization.LocalizeString("Ui/Tooltip/CAS/Basics:" + array3[j]), array4[j]), iop.Target));
						}
					}
				}

				public override string[] GetPath(bool isFemale)
				{
					string text = Localization.LocalizeString(isFemale, "Gameplay/Objects/ShelvesStorage/Dresser/CreateAnOutfit:InteractionName");
					return new string[2]
					{
						text + Localization.Ellipsis,
						mAgeText + Localization.Ellipsis
					};
				}

				protected override string GetInteractionName(Sim a, ClothingPedestal target, InteractionObjectPair interaction)
				{
					return mGenderText;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				bool result = true;
				if (!Target.RouteToPedestal(Actor, true))
				{
					return false;
				}
				Definition definition = InteractionDefinition as Definition;
				if (Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress)
				{
					return false;
				}
				Target.DisplayAge = definition.mAge;
				Target.DisplayGender = definition.mGender;
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("ShoppingPedestal", "Enter", "x");
				SetParameter("x:Age", Actor.SimDescription.Age);
				AnimateSim("Change Item");
				SimDescription simDescription = new SimDescription();
				if (simDescription == null)
				{
					throw new Exception("ChangeOutfit:  sim doesn't have a description!");
				}
				Target.PedestalOutfitsSaveTo(simDescription);
				Household.CreateTouristHousehold();
				Household.TouristHousehold.AddTemporary(simDescription);
				GameStates.TransitionToCASDresserMode();
				CASLogic singleton = CASLogic.GetSingleton();
				try
				{
					singleton.IsEditingMannequin = true;
					singleton.LoadSim(simDescription, Target.DisplayCategory, 0);
					while (GameStates.NextInWorldStateId != InWorldState.SubState.LiveMode)
					{
						Simulator.Sleep(0u);
					}
					Actor.InteractionQueue.CancelAllInteractionsByType(Singleton);
				}
				finally
				{
					singleton.IsEditingMannequin = false;
					Household.TouristHousehold.RemoveTemporary(simDescription);
				}
				Target.PedestalOutfitsLoadFrom(simDescription, Actor);
				Target.ChangeOutfit();
				AnimateSim("Exit");
				EndCommodityUpdates(true);
				StandardExit();
				return result;
			}
		}

		private sealed class PurchaseCustomOutfit : Interaction<Sim, ClothingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ClothingPedestal, PurchaseCustomOutfit>
			{
				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.SimDescription.IsUsingMaternityOutfits)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Objects/ShelvesStorage/Dresser/ChangeClothes:PregnantTooltip"));
						return false;
					}
					if (a.FamilyFunds < kCostToPlanPurchaseOutfit)
					{
						string localizedString = LocalizeString(a.IsFemale, "LackTheSimoleans");
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(localizedString);
						return false;
					}
					return true;
				}

				protected override string GetInteractionName(Sim actor, ClothingPedestal target, InteractionObjectPair iop)
				{
					if (actor.IsOnHomeLot(target))
					{
						return LocalizeString("PurchaseCustomNoCost");
					}
					return LocalizeString("PurchaseCustom", kCostToPlanPurchaseOutfit);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private bool mTookSemaphore;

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
				bool result = true;
				if (!Target.RouteToPedestal(Actor, true))
				{
					return false;
				}
				if (Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress)
				{
					return false;
				}
				mTookSemaphore = GameStates.WaitForInteractionStateChangeSemaphore(Actor, ExitReason.Default);
				if (!mTookSemaphore)
				{
					return false;
				}
				if (!Actor.IsSelectable)
				{
					return false;
				}
				while (Gameflow.CurrentGameSpeed == Sims3.SimIFace.Gameflow.GameSpeed.Pause || MoveDialog.InProgress())
				{
					Simulator.Sleep(0u);
				}
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("ShoppingPedestal", "Enter", "x");
				SetParameter("x:Age", Actor.SimDescription.Age);
				AnimateSim("Change Item");
				SimDescription simDescription = null;
				simDescription = Actor.SimDescription;
				if (Actor.FamilyFunds >= kCostToPlanPurchaseOutfit)
				{
					simDescription = Actor.SimDescription;
					if (simDescription == null)
					{
						throw new Exception("ChangeOutfit:  sim doesn't have a description!");
					}
					CASChangeReporter.Instance.ClearChanges();
					GameStates.TransitionToCASDresserMode();
					CASLogic singleton = CASLogic.GetSingleton();
					float agingYearsSinceLastAgeTransition = simDescription.AgingYearsSinceLastAgeTransition;
					try
					{
						singleton.LoadSim(simDescription, Target.DisplayCategory, 0);
						while (GameStates.NextInWorldStateId != InWorldState.SubState.LiveMode)
						{
							Simulator.Sleep(0u);
						}
						CASChangeReporter.Instance.SendChangedEvents(Actor);
						if (!CASChangeReporter.Instance.CasCancelled && !Actor.IsOnHomeLot(Target))
						{
							simDescription.Household.ModifyFamilyFunds(-kCostToPlanPurchaseOutfit);
						}
						CASChangeReporter.Instance.ClearChanges();
						Actor.InteractionQueue.CancelAllInteractionsByType(Singleton);
					}
					finally
					{
						simDescription.AgingYearsSinceLastAgeTransition = agingYearsSinceLastAgeTransition;
					}
				}
				AnimateSim("Exit");
				EndCommodityUpdates(true);
				StandardExit();
				if (Actor.CurrentOutfitIndex > simDescription.GetOutfitCount(Actor.CurrentOutfitCategory))
				{
					Actor.UpdateOutfitInfo();
				}
				Actor.RecreateOccupationOutfits();
				HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
				hudModel.NotifySimChanged(Actor.ObjectId);
				EventTracker.SendEvent(EventTypeId.kBoughtOutfitFromPedestal, Actor, Target);
				return result;
			}
		}

		public sealed class DEBUG_SetDefaultGender : ImmediateInteraction<Sim, ClothingPedestal>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, ClothingPedestal, DEBUG_SetDefaultGender>
			{
				public string mMenuText = string.Empty;

				public CASAgeGenderFlags mGender = CASAgeGenderFlags.Female;

				public Definition()
				{
				}

				public Definition(string text, CASAgeGenderFlags gender)
				{
					mMenuText = text;
					mGender = gender;
				}

				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!Cheats.sTestingCheatsEnabled)
					{
						return false;
					}
					return true;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { "DEBUG: Set Default Gender" + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ClothingPedestal target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(new Definition("Male", CASAgeGenderFlags.Male), iop.Target));
					results.Add(new InteractionObjectPair(new Definition("Female", CASAgeGenderFlags.Female), iop.Target));
				}

				protected override string GetInteractionName(Sim a, ClothingPedestal target, InteractionObjectPair interaction)
				{
					return mMenuText;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				Target.DisplayGender = definition.mGender;
				return true;
			}
		}

		public sealed class DEBUG_SetDefaultAge : ImmediateInteraction<Sim, ClothingPedestal>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, ClothingPedestal, DEBUG_SetDefaultAge>
			{
				public string mMenuText = string.Empty;

				public CASAgeGenderFlags mAge = CASAgeGenderFlags.Female;

				public Definition()
				{
				}

				public Definition(string text, CASAgeGenderFlags age)
				{
					mMenuText = text;
					mAge = age;
				}

				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!Cheats.sTestingCheatsEnabled)
					{
						return false;
					}
					return true;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { "DEBUG: Set Default Age" + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ClothingPedestal target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(new Definition("Child", CASAgeGenderFlags.Child), iop.Target));
					results.Add(new InteractionObjectPair(new Definition("Teen", CASAgeGenderFlags.Teen), iop.Target));
					results.Add(new InteractionObjectPair(new Definition("Young Adult", CASAgeGenderFlags.YoungAdult), iop.Target));
					results.Add(new InteractionObjectPair(new Definition("Adult", CASAgeGenderFlags.Adult), iop.Target));
					results.Add(new InteractionObjectPair(new Definition("Elder", CASAgeGenderFlags.Elder), iop.Target));
				}

				protected override string GetInteractionName(Sim a, ClothingPedestal target, InteractionObjectPair interaction)
				{
					return mMenuText;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				Target.DisplayAge = definition.mAge;
				return true;
			}
		}

		public sealed class DEBUG_SetDefaultCategory : ImmediateInteraction<Sim, ClothingPedestal>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, ClothingPedestal, DEBUG_SetDefaultCategory>
			{
				public string MenuText = string.Empty;

				public OutfitCategories mClothingCat = OutfitCategories.Everyday;

				public Definition()
				{
				}

				public Definition(string text, OutfitCategories cat)
				{
					MenuText = text;
					mClothingCat = cat;
				}

				protected override bool Test(Sim a, ClothingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!Cheats.sTestingCheatsEnabled)
					{
						return false;
					}
					return true;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { "DEBUG: Set Default Clothing Category" + Localization.Ellipsis };
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, ClothingPedestal target, List<InteractionObjectPair> results)
				{
					foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
					{
						CASAgeGenderFlags ags = ((actor != null) ? actor.SimDescription.AgeGenderSpecies : CASAgeGenderFlags.None);
						if (target.IsAvailableDisplayCategory(ags, value))
						{
							results.Add(new InteractionObjectPair(new Definition(value.ToString(), value), iop.Target));
						}
					}
				}

				protected override string GetInteractionName(Sim a, ClothingPedestal target, InteractionObjectPair interaction)
				{
					return MenuText;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				Target.DisplayCategory = definition.mClothingCat;
				Target.ChangeOutfit();
				return true;
			}
		}

		private const string kWorldBuilderDataName = "Clothing Pedestal";

		private const uint kHashOutfitCategoryKeyNumber = 1481885306u;

		private static readonly string sLocalizationKey;

		private OutfitCategories mDisplayCategory;

		public CASAgeGenderFlags mDisplayType;

		private int mDisplayIdx;

		private Dictionary<CASAgeGenderFlags, OutfitCategoryMap> mPedestalOutfits = new Dictionary<CASAgeGenderFlags, OutfitCategoryMap>();

		private ulong mPlannerSimId;

		[Persistable(false)]
		private Mannequin mMannequin;

		[Tunable]
		[TunableComment("Tuning class for routing.")]
		public static PedestalRoutingTuningClass kPedestalRoutingTuningClass;

		[Tunable]
		[TunableComment("Name of the VFX effect to play at specified location.")]
		private static string kObjectSwapEffectName;

		[TunableComment("Description: The cost to purchase a custom outfit from the pedestal.")]
		[Tunable]
		private static int kCostToPlanPurchaseOutfit;

		[Tunable]
		[TunableComment("Description: The number of poses that are supported by animation gallery show pedestal clothing poses.")]
		private static int kNumPoses;

		protected static Dictionary<CASAgeGenderFlags, MannequinRowInfo> sDefaultOutfitInfo;

		private static ulong sUniformComponents;

		private static OutfitCategories[] kOutfitCategories;

		public Mannequin Mannequin
		{
			get
			{
				if (mMannequin == null)
				{
					mMannequin = GetContainedObject(ObjectSlot) as Mannequin;
				}
				return mMannequin;
			}
		}

		public CASAgeGenderFlags DisplayAge
		{
			get
			{
				return mDisplayType & CASAgeGenderFlags.AgeMask;
			}
			set
			{
				mDisplayType &= ~CASAgeGenderFlags.AgeMask;
				mDisplayType |= CASAgeGenderFlags.AgeMask & value;
				CreateMannequin();
			}
		}

		public CASAgeGenderFlags DisplayGender
		{
			get
			{
				return mDisplayType & CASAgeGenderFlags.GenderMask;
			}
			set
			{
				mDisplayType &= ~CASAgeGenderFlags.GenderMask;
				mDisplayType |= CASAgeGenderFlags.GenderMask & value;
				CreateMannequin();
			}
		}

		public OutfitCategories DisplayCategory
		{
			get
			{
				return mDisplayCategory;
			}
			set
			{
				if (value != mDisplayCategory)
				{
					mDisplayCategory = value;
					mDisplayIdx = 0;
				}
			}
		}

		public Dictionary<CASAgeGenderFlags, OutfitCategoryMap> PedestalOutfts
		{
			get
			{
				return mPedestalOutfits;
			}
			set
			{
				mPedestalOutfits = value;
			}
		}

		public int DisplayIndex
		{
			get
			{
				return mDisplayIdx;
			}
			set
			{
				mDisplayIdx = value;
			}
		}

		public ulong PlannerSimId
		{
			get
			{
				return mPlannerSimId;
			}
			set
			{
				mPlannerSimId = value;
			}
		}

		public override Slot ObjectSlot
		{
			get
			{
				return Slot.ContainmentSlot_0;
			}
		}

		public override int ObjectCost
		{
			get
			{
				int fullPrice = 0;
				if (Mannequin != null)
				{
					MannequinRowInfo value = null;
					sDefaultOutfitInfo.TryGetValue(mDisplayType, out value);
					if (value != null)
					{
						fullPrice = value.mOutfitCost[mDisplayCategory];
					}
				}
				return GetSalePrice(fullPrice);
			}
		}

		public override string ObjectName
		{
			get
			{
				return LocalizeString("DisplayedObject");
			}
		}

		public override PedestalRoutingTuningClass PedestalRoutingTuning
		{
			get
			{
				return kPedestalRoutingTuningClass;
			}
		}

		public override string ObjectSwapVfxName
		{
			get
			{
				return kObjectSwapEffectName;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString(sLocalizationKey + ":" + name, parameters);
		}

		private static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, sLocalizationKey + ":" + name, parameters);
		}

		static ClothingPedestal()
		{
			sLocalizationKey = "Gameplay/Objects/Miscellaneous/Shopping/ClothingPedestal";
			kPedestalRoutingTuningClass = new PedestalRoutingTuningClass();
			kObjectSwapEffectName = "ep11ShopClothes_main";
			kCostToPlanPurchaseOutfit = 500;
			kNumPoses = 4;
			sDefaultOutfitInfo = new Dictionary<CASAgeGenderFlags, MannequinRowInfo>();
			sUniformComponents = 0uL;
			kOutfitCategories = new OutfitCategories[6]
			{
				OutfitCategories.Everyday,
				OutfitCategories.Formalwear,
				OutfitCategories.Sleepwear,
				OutfitCategories.Swimwear,
				OutfitCategories.Athletic,
				OutfitCategories.Outerwear
			};
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				if (BodyTypeCategoryUtils.IsTypeClothing(value) || BodyTypeCategoryUtils.IsTypeAccessory(value) || value == BodyTypes.Shoes)
				{
					sUniformComponents |= (ulong)(1L << (int)value);
				}
			}
		}

		public void OnLoadFixup()
		{
			if (DisplayCategory == OutfitCategories.Outerwear && !GameUtils.IsInstalled(ProductVersion.EP8))
			{
				DisplayCategory = kOutfitCategories[RandomUtil.GetInt(kOutfitCategories.Length - 2)];
				ChangeOutfit();
			}
		}

		private void SetRandomPose()
		{
			if (Mannequin != null)
			{
				string text = null;
				string text2 = "a2o_";
				if ((mDisplayType & CASAgeGenderFlags.Child) != 0)
				{
					text2 = "c2o_";
				}
				text = text2 + "galleryPedestal_clothingPose" + RandomUtil.GetInt(1, kNumPoses) + "_x";
				Mannequin.PlayPose(text, ProductVersion.EP11, mDisplayType);
			}
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			debugInteractions.Add(DEBUG_SetDefaultGender.Singleton);
			debugInteractions.Add(DEBUG_SetDefaultAge.Singleton);
			debugInteractions.Add(DEBUG_SetDefaultCategory.Singleton);
			base.AddDebugInteractions(debugInteractions);
		}

		protected override void AddBuildBuyInteractions(List<InteractionDefinition> buildBuyInteractions)
		{
			buildBuyInteractions.Add(DEBUG_SetDefaultGender.Singleton);
			buildBuyInteractions.Add(DEBUG_SetDefaultAge.Singleton);
			buildBuyInteractions.Add(DEBUG_SetDefaultCategory.Singleton);
			base.AddBuildBuyInteractions(buildBuyInteractions);
		}

		private void CreateMannequin()
		{
			DestroyMannequin();
			ResourceKey baseOutfitKey = GetBaseOutfitKey();
			mMannequin = Mannequin.CreateMannequin(this, baseOutfitKey);
			if (Mannequin != null)
			{
				Mannequin.SetHiddenFlags(HiddenFlags.Nothing);
				Mannequin.ParentToSlot(this, ObjectSlot);
				ChangeOutfit();
			}
		}

		private void DestroyMannequin()
		{
			if (Mannequin != null)
			{
				Mannequin.UnParent();
				Mannequin.Destroy();
			}
			IGameObject containedObject = GetContainedObject(ObjectSlot);
			if (containedObject != null)
			{
				containedObject.UnParent();
			}
			mMannequin = null;
		}

		private ResourceKey GetBaseOutfitKey()
		{
			ResourceKey resourceKey = ResourceKey.kInvalidResourceKey;
			MannequinRowInfo value = null;
			sDefaultOutfitInfo.TryGetValue(mDisplayType, out value);
			if (value != null)
			{
				resourceKey = GetPedestalOutfitKey(value.mNakedOutfitName, ProductVersion.EP11);
				ValidatePedestalOutfit(resourceKey, value.mNakedOutfitName, true);
			}
			return resourceKey;
		}

		private ResourceKey GetPedestalOutfitKey(string outfitName, ProductVersion version)
		{
			return ResourceKey.CreateOutfitKeyFromProductVersion(outfitName, version);
		}

		private void AddPedestalOutfit(CASAgeGenderFlags ags, OutfitCategories category, string outfitName, ProductVersion version)
		{
			ResourceKey pedestalOutfitKey = GetPedestalOutfitKey(outfitName, version);
			if (ValidatePedestalOutfit(pedestalOutfitKey, outfitName, false))
			{
				SimOutfit outfit = new SimOutfit(pedestalOutfitKey, true);
				AddPedestalOutfit(ags, category, outfit, 0);
			}
		}

		private void AddPedestalOutfit(CASAgeGenderFlags ags, OutfitCategories category, SimOutfit outfit, int index)
		{
			CASAgeGenderFlags key = ags & ~CASAgeGenderFlags.SpeciesMask;
			OutfitCategoryMap value;
			mPedestalOutfits.TryGetValue(key, out value);
			ArrayList arrayList = value[category] as ArrayList;
			if (arrayList == null)
			{
				arrayList = (ArrayList)(value[category] = new ArrayList());
			}
			arrayList.Insert(index, outfit);
		}

		private bool ValidatePedestalOutfit(ResourceKey outfitKey, string outfitName, bool isNakedOutfit)
		{
			return true;
		}

		private OutfitCategoryMap AddPedestalOutfits(CASAgeGenderFlags ags)
		{
			CASAgeGenderFlags cASAgeGenderFlags = ags & ~CASAgeGenderFlags.SpeciesMask;
			OutfitCategoryMap value;
			mPedestalOutfits.TryGetValue(cASAgeGenderFlags, out value);
			if (value == null)
			{
				value = new OutfitCategoryMap();
				mPedestalOutfits.Add(cASAgeGenderFlags, value);
			}
			if (value.Count == 0)
			{
				OutfitCategories[] array = kOutfitCategories;
				foreach (OutfitCategories outfitCategories in array)
				{
					MannequinRowInfo value2 = null;
					sDefaultOutfitInfo.TryGetValue(cASAgeGenderFlags, out value2);
					if (value2 == null)
					{
						continue;
					}
					List<OutfitNameVersion> value3 = null;
					value2.sDefaultOutfitsForCategory.TryGetValue(outfitCategories, out value3);
					if (value3 == null)
					{
						continue;
					}
					foreach (OutfitNameVersion item in value3)
					{
						AddPedestalOutfit(cASAgeGenderFlags, outfitCategories, item.outfitName, item.DataVersion);
					}
				}
			}
			return value;
		}

		private void RemoveAllPedestalsOutfits()
		{
			Dictionary<CASAgeGenderFlags, OutfitCategoryMap>.KeyCollection keys = mPedestalOutfits.Keys;
			foreach (CASAgeGenderFlags item in keys)
			{
				OutfitCategoryMap outfitCategoryMap = mPedestalOutfits[item];
				RemovePedestalOutfits(outfitCategoryMap);
				outfitCategoryMap.Clear();
			}
			mPedestalOutfits.Clear();
		}

		private OutfitCategoryMap GetPedestalOutfits(CASAgeGenderFlags ags)
		{
			CASAgeGenderFlags cASAgeGenderFlags = ags & ~CASAgeGenderFlags.SpeciesMask;
			OutfitCategoryMap value;
			mPedestalOutfits.TryGetValue(cASAgeGenderFlags, out value);
			if (value == null)
			{
				return AddPedestalOutfits(cASAgeGenderFlags);
			}
			return value;
		}

		private SimOutfit GetDisplayOutfit()
		{
			SimOutfit result = null;
			OutfitCategoryMap value;
			mPedestalOutfits.TryGetValue(mDisplayType, out value);
			if (value != null)
			{
				ArrayList arrayList = value[mDisplayCategory] as ArrayList;
				if (arrayList != null && mDisplayIdx < arrayList.Count)
				{
					result = (SimOutfit)arrayList[mDisplayIdx];
				}
			}
			return result;
		}

		public void PedestalOutfitsSaveTo(SimDescription simDesc)
		{
			simDesc.ClearOutfits(false);
			SimOutfit defaultOutfit = new SimOutfit(GetBaseOutfitKey());
			simDesc.Init(defaultOutfit);
			OutfitCategoryMap pedestalOutfits = GetPedestalOutfits(mDisplayType);
			foreach (OutfitCategories key in pedestalOutfits.Keys)
			{
				ArrayList arrayList = pedestalOutfits[key] as ArrayList;
				for (int i = 0; i < arrayList.Count; i++)
				{
					simDesc.AddOutfit((SimOutfit)arrayList[i], key);
				}
			}
		}

		public void PedestalOutfitsLoadFrom(SimDescription simDesc, Sim planner)
		{
			PedestalOutfitsLoadFrom(simDesc, planner.SimDescription.SimDescriptionId);
		}

		public void PedestalOutfitsLoadFrom(SimDescription simDesc, ulong plannerSimId)
		{
			mPlannerSimId = plannerSimId;
			OutfitCategoryMap pedestalOutfits = GetPedestalOutfits(mDisplayType);
			RemovePedestalOutfits(pedestalOutfits);
			OutfitCategories[] array = kOutfitCategories;
			foreach (OutfitCategories category in array)
			{
				ArrayList outfits = simDesc.GetOutfits(category);
				for (int j = 0; j < outfits.Count; j++)
				{
					SimOutfit outfit = outfits[j] as SimOutfit;
					AddPedestalOutfit(simDesc.AgeGenderSpecies, category, outfit, j);
				}
			}
		}

		public void ChangeOutfit()
		{
			if (Mannequin != null)
			{
				OutfitCategoryMap pedestalOutfits = GetPedestalOutfits(mDisplayType);
				ArrayList arrayList = pedestalOutfits[mDisplayCategory] as ArrayList;
				int num = ((arrayList != null) ? arrayList.Count : 0);
				if (++mDisplayIdx >= num)
				{
					mDisplayIdx = 0;
				}
				SimOutfit displayOutfit = GetDisplayOutfit();
				if (displayOutfit != null && displayOutfit.IsValid)
				{
					VisualEffect.FireOneShotEffect(kObjectSwapEffectName, this, Slot.FXJoint_0, VisualEffect.TransitionType.SoftTransition);
					Mannequin.ApplyUniform(displayOutfit);
					SetRandomPose();
				}
			}
		}

		public bool IsAvailableDisplayCategory(CASAgeGenderFlags ags, OutfitCategories category)
		{
			bool flag = false;
			if (ags != CASAgeGenderFlags.None)
			{
				CASAgeGenderFlags cASAgeGenderFlags = ags & ~CASAgeGenderFlags.SpeciesMask;
				OutfitCategoryMap pedestalOutfits = GetPedestalOutfits(cASAgeGenderFlags);
				if (pedestalOutfits != null)
				{
					int num = 0;
					if (mDisplayCategory == category && mDisplayType == cASAgeGenderFlags)
					{
						num = 1;
					}
					ArrayList arrayList = pedestalOutfits[category] as ArrayList;
					flag = arrayList != null && arrayList.Count > num;
				}
				flag &= category != OutfitCategories.Outerwear || GameUtils.IsInstalled(ProductVersion.EP8);
			}
			else
			{
				OutfitCategories[] array = kOutfitCategories;
				foreach (OutfitCategories outfitCategories in array)
				{
					if (outfitCategories == category)
					{
						flag = true;
						break;
					}
				}
			}
			return flag;
		}

		public ulong GetPlannerSimId()
		{
			return mPlannerSimId;
		}

		public void CloneOutfitsFrom(ClothingPedestal other)
		{
			SimDescription simDescription = new SimDescription();
			if (simDescription == null)
			{
				throw new Exception("ChangeOutfit:  sim doesn't have a description!");
			}
			other.PedestalOutfitsSaveTo(simDescription);
			PedestalOutfitsLoadFrom(simDescription, other.PlannerSimId);
			ChangeOutfit();
		}

		public override void OnCreation()
		{
			base.OnCreation();
			CASAgeGenderFlags bitfield = CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder;
			CASAgeGenderFlags bitfield2 = CASAgeGenderFlags.GenderMask;
			mDisplayType = (CASAgeGenderFlags)(RandomUtil.SelectOneRandomBit((uint)bitfield) | RandomUtil.SelectOneRandomBit((uint)bitfield2));
			mDisplayCategory = kOutfitCategories[RandomUtil.GetInt(kOutfitCategories.Length - 2)];
		}

		public override void OnStartup()
		{
			base.OnStartup();
			AddInteraction(DisplayOutfit.Singleton);
			AddInteraction(PlanOutfit.Singleton);
			AddInteraction(PurchaseCustomOutfit.Singleton);
		}

		public override void Dispose()
		{
			DestroyMannequin();
		}

		public override void OnHandToolDeleted()
		{
			DestroyMannequin();
			base.OnHandToolDeleted();
		}

		protected override void DoReset(ResetInformation resetInformation)
		{
			base.DoReset(resetInformation);
			if (!Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
			{
				CreateMannequin();
			}
		}

		public override List<InteractionObjectPair> GetProxyInteractions(Sim actor, IShoppingPedestal pedestal)
		{
			ClothingPedestal clothingPedestal = pedestal as ClothingPedestal;
			List<InteractionObjectPair> list = new List<InteractionObjectPair>();
			if (clothingPedestal != null)
			{
				list.AddRange(base.GetProxyInteractions(actor, clothingPedestal));
				InteractionObjectPair iop = new InteractionObjectPair(DisplayOutfit.Singleton, this);
				DisplayOutfit.Singleton.AddInteractions(iop, actor, list);
				iop = new InteractionObjectPair(PlanOutfit.Singleton, this);
				PlanOutfit.Singleton.AddInteractions(iop, actor, list);
				list.Add(new InteractionObjectPair(PurchaseCustomOutfit.Singleton, clothingPedestal));
			}
			return list;
		}

		protected override int GetObjectCostForSim(Sim sim)
		{
			if (sim.IsOnHomeLot(this))
			{
				return 0;
			}
			return ObjectCost;
		}

		public override IGameObject Copy(bool movingOut)
		{
			ClothingPedestal clothingPedestal = GlobalFunctions.CreateObject(GetResourceKey(), Vector3.OutOfWorld, 0, Vector3.UnitZ) as ClothingPedestal;
			clothingPedestal.DisplayCategory = DisplayCategory;
			clothingPedestal.mDisplayType = mDisplayType;
			clothingPedestal.DisplayIndex = mDisplayIdx;
			clothingPedestal.CloneOutfitsFrom(this);
			clothingPedestal.PlannerSimId = mPlannerSimId;
			return clothingPedestal;
		}

		public static void ParseMannequinClothingData()
		{
			string[] array = new string[6] { "Everyday", "Formalwear", "Sleepwear", "Swimwear", "Athletic", "Outerwear" };
			string[] array2 = new string[6] { "CostEV", "CostFO", "CostSL", "CostSW", "CostAT", "CostOU" };
			XmlDbData xmlDbData = XmlDbData.ReadData("Mannequins");
			sDefaultOutfitInfo.Clear();
			XmlDbTable value = null;
			xmlDbData.Tables.TryGetValue("General", out value);
			MannequinRowInfo mannequinRowInfo = null;
			CASAgeGenderFlags key = CASAgeGenderFlags.None;
			foreach (XmlDbRow row in value.Rows)
			{
				string text = row.GetString("NakedUniform");
				if (!string.IsNullOrEmpty(text))
				{
					if (mannequinRowInfo != null)
					{
						sDefaultOutfitInfo.Add(key, mannequinRowInfo);
					}
					mannequinRowInfo = new MannequinRowInfo();
					string ageGenderFlagString = row.GetString("UniformAgeGender");
					key = ParserFunctions.ParseAgeGenderFlags(ageGenderFlagString);
					mannequinRowInfo.mNakedOutfitName = text;
					int num = 0;
					string[] array3 = array2;
					foreach (string column in array3)
					{
						mannequinRowInfo.mOutfitCost.Add(kOutfitCategories[num++], row.GetInt(column));
					}
				}
				if (mannequinRowInfo == null)
				{
					continue;
				}
				int num2 = -1;
				string[] array4 = array;
				foreach (string column2 in array4)
				{
					num2++;
					List<string> stringList = row.GetStringList(column2, ',');
					if (stringList.Count <= 0 || string.IsNullOrEmpty(stringList[0]))
					{
						continue;
					}
					OutfitNameVersion outfitNameVersion = new OutfitNameVersion(stringList[0], ProductVersion.BaseGame);
					if (stringList.Count > 1 && !string.IsNullOrEmpty(stringList[1]))
					{
						ProductVersion value2;
						ParserFunctions.TryParseEnum(stringList[1], out value2, ProductVersion.BaseGame);
						if (!GameUtils.IsInstalled(value2))
						{
							continue;
						}
						outfitNameVersion.DataVersion = value2;
					}
					List<OutfitNameVersion> value3;
					mannequinRowInfo.sDefaultOutfitsForCategory.TryGetValue(kOutfitCategories[num2], out value3);
					if (value3 == null)
					{
						value3 = new List<OutfitNameVersion>();
						mannequinRowInfo.sDefaultOutfitsForCategory.Add(kOutfitCategories[num2], value3);
					}
					value3.Add(outfitNameVersion);
				}
			}
			if (mannequinRowInfo != null)
			{
				sDefaultOutfitInfo.Add(key, mannequinRowInfo);
			}
		}

		public static void PostLoadFixup()
		{
			ClothingPedestal[] objects = Queries.GetObjects<ClothingPedestal>();
			foreach (ClothingPedestal clothingPedestal in objects)
			{
				clothingPedestal.OnLoadFixup();
			}
		}

		private static void RemovePedestalOutfits(OutfitCategoryMap outfitsMap)
		{
			foreach (OutfitCategories key in outfitsMap.Keys)
			{
				ArrayList arrayList = outfitsMap[key] as ArrayList;
				if (arrayList != null)
				{
					for (int num = arrayList.Count - 1; num >= 0; num--)
					{
						SimOutfit simOutfit = (SimOutfit)arrayList[num];
						arrayList.RemoveAt(num);
						simOutfit.Uncache();
					}
				}
			}
			outfitsMap.Clear();
		}

		public void SaveWorldBuilderData()
		{
			WorldBuilderData.Set("Clothing Pedestal", ObjectId, "AgeGender", mDisplayType, CASAgeGenderFlags.Adult | CASAgeGenderFlags.Female);
			WorldBuilderData.Set("Clothing Pedestal", ObjectId, "ClothingCategory", mDisplayCategory, OutfitCategories.Everyday);
		}

		public void LoadWorldBuilderData()
		{
			mDisplayType = WorldBuilderData.Get("Clothing Pedestal", ObjectId, "AgeGender", CASAgeGenderFlags.Adult | CASAgeGenderFlags.Female);
			mDisplayCategory = WorldBuilderData.Get("Clothing Pedestal", ObjectId, "ClothingCategory", OutfitCategories.Everyday);
			if (Mannequin == null)
			{
				CreateMannequin();
			}
		}

		public IGameObject HandToolGetObjectForClone()
		{
			return this;
		}

		public IGameObject HandToolCloneObject()
		{
			return Copy();
		}

		public void OnEnterBuildBuyMode()
		{
			if (Mannequin != null)
			{
				Mannequin.SetHiddenFlags(HiddenFlags.Everything);
				Mannequin.UnParent();
			}
		}

		public void OnExitBuildBuyMode()
		{
			if (Mannequin == null)
			{
				CreateMannequin();
				return;
			}
			Mannequin.SetHiddenFlags(HiddenFlags.Nothing);
			Mannequin.ParentToSlot(this, Slot.ContainmentSlot_0);
			if (!Mannequin.RefreshPose())
			{
				SetRandomPose();
			}
		}

		public override void ProcessMovingOnPedestal()
		{
			OnEnterBuildBuyMode();
		}

		public override bool CustomPurchaseTest(Sim Actor, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (Actor.SimDescription.IsUsingMaternityOutfits)
			{
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Objects/ShelvesStorage/Dresser/ChangeClothes:PregnantTooltip"));
				return false;
			}
			if (Actor.IsRobot || Actor.SimDescription.IsMummy || Actor.SimDescription.IsFrankenstein || Actor.SimDescription.IsImaginaryFriend || Actor.SimDescription.IsUnicorn)
			{
				return false;
			}
			if (Actor.TraitManager != null && Actor.TraitManager.HasElement(TraitNames.RobotHiddenTrait))
			{
				return false;
			}
			if (mDisplayType != (Actor.SimDescription.Age | Actor.SimDescription.Gender))
			{
				string localizedString = LocalizeString(Actor.IsFemale, "DisplayDoesntMatch", Actor);
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(localizedString);
				return false;
			}
			if (Actor.BuffManager.HasElement(BuffNames.RobotForm))
			{
				string localizedString2 = LocalizeString(Actor.IsFemale, "NotWhileRobotMode");
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(localizedString2);
				return false;
			}
			return base.CustomPurchaseTest(Actor, isAutonomous, ref greyedOutTooltipCallback);
		}

		public override bool RefreshProductIfNecessary(SimDescription simDesc)
		{
			if (Mannequin != null && mDisplayType == (simDesc.Age | simDesc.Gender))
			{
				return false;
			}
			mDisplayType = simDesc.Age | simDesc.Gender;
			CreateMannequin();
			return true;
		}

		public override bool PurchaseCurrentObjectOnPedestal(Sim Actor)
		{
			SimOutfit displayOutfit = GetDisplayOutfit();
			if (displayOutfit == null || !displayOutfit.IsValid)
			{
				return false;
			}
			SimDescription simDescription = Actor.SimDescription;
			SimOutfit outfit = simDescription.GetOutfit(mDisplayCategory, 0);
			if (outfit == null || !outfit.IsValid)
			{
				return false;
			}
			SimBuilder simBuilder = new SimBuilder();
			OutfitUtils.SetOutfit(simBuilder, outfit, simDescription);
			OutfitUtils.SetOutfit(simBuilder, displayOutfit, null, sUniformComponents);
			SimOutfit outfit2 = new SimOutfit(simBuilder.CacheOutfit("ClothingPedestal.Outfit"));
			simDescription.AddOutfit(outfit2, mDisplayCategory, true);
			Actor.SwitchToOutfitWithSpin(mDisplayCategory, 0);
			if (Actor.IsSelectable && !Actor.IsOnHomeLot(this))
			{
				Actor.ModifyFunds(-ObjectCost);
			}
			EventTracker.SendEvent(EventTypeId.kBoughtOutfitFromPedestal, Actor, this);
			return true;
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			writer.WriteInt32(1481885306u, mPedestalOutfits.Keys.Count);
			uint num = 0u;
			foreach (CASAgeGenderFlags key in mPedestalOutfits.Keys)
			{
				writer.WriteUint32(num, (uint)key);
				IPropertyStreamWriter writer2 = writer.CreateChild((uint)key);
				mPedestalOutfits[key].ExportContent(resKeyTable, objIdTable, writer2);
				writer.CommitChild();
				writer2 = null;
				num++;
			}
			return base.ExportContent(resKeyTable, objIdTable, writer);
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			if (mPedestalOutfits == null)
			{
				mPedestalOutfits = new Dictionary<CASAgeGenderFlags, OutfitCategoryMap>();
			}
			int value = 0;
			reader.ReadInt32(1481885306u, out value, 0);
			for (uint num = 0u; num < value; num++)
			{
				uint value2 = 0u;
				reader.ReadUint32(num, out value2, 0u);
				CASAgeGenderFlags cASAgeGenderFlags = (CASAgeGenderFlags)value2;
				if (cASAgeGenderFlags != CASAgeGenderFlags.None)
				{
					IPropertyStreamReader child = reader.GetChild(value2);
					if (child != null)
					{
						OutfitCategoryMap outfitCategoryMap = new OutfitCategoryMap();
						outfitCategoryMap.ImportContent(resKeyTable, objIdTable, child);
						mPedestalOutfits.Add(cASAgeGenderFlags, outfitCategoryMap);
					}
				}
			}
			CreateMannequin();
			return base.ImportContent(resKeyTable, objIdTable, reader);
		}
	}
}
