using System;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Interactions;

public static class InteractionDefinitionUtilities
{
	public static string kInteractionNameConstant = ":InteractionName";

	public static string GetInteractionNameForUI(ref InteractionInstanceParameters parameters)
	{
		string text = parameters.InteractionDefinition.GetInteractionName(ref parameters);
		if (GameUtils.IsInstalled(ProductVersion.EP4) && Punishment.IsInteractionBanned(parameters.Actor as Sim, parameters.Target, parameters.InteractionDefinition))
		{
			text = Localization.LocalizeString("Gameplay/Excel/Punishment/BanFunObject:InteractionNameAppended", text);
		}
		return text;
	}

	public static string GetInteractionLocalizationKey(Type targetType, InteractionObjectPair iop)
	{
		InteractionTuning tuning = iop.Tuning;
		if (tuning != null)
		{
			string text = tuning.ShortInteractionName;
			if (text == null || text == string.Empty)
			{
				text = GuessShortInteractionNameFromType(iop);
			}
			string text2 = tuning.FullObjectName;
			Type type = targetType;
			string text3;
			do
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append(text2.Substring(6).Replace('.', '/'));
				stringBuilder.Append("/");
				stringBuilder.Append(text);
				stringBuilder.Append(kInteractionNameConstant);
				text3 = stringBuilder.ToString();
				if (StringTable.HasLocalizedString(text3))
				{
					return text3;
				}
				type = type.BaseType;
				text2 = type.ToString();
			}
			while (text2.IndexOf("Sims3") != -1);
			return text3;
		}
		return string.Empty;
	}

	internal static string GuessShortInteractionNameFromType(InteractionObjectPair iop)
	{
		string fullName = iop.InteractionDefinition.GetType().FullName;
		fullName = fullName.Substring(fullName.LastIndexOf(".") + 1);
		fullName = fullName.Substring(0, fullName.LastIndexOf('+'));
		if (fullName.Contains("+"))
		{
			fullName = fullName.Substring(fullName.LastIndexOf("+") + 1);
		}
		return fullName;
	}

	public static InteractionTestResult RunSpecialCaseAgeTests(ref InteractionInstanceParameters parameters, Sim actorSim, Sim targetSim, SpecialCaseAgeTests tests)
	{
		if (actorSim == null || targetSim == null)
		{
			return InteractionTestResult.GenericFail;
		}
		if (tests == SpecialCaseAgeTests.None)
		{
			return InteractionTestResult.Pass;
		}
		if ((tests & SpecialCaseAgeTests.DisallowIfHeldByOtherSim) != 0 && parameters.EffectivelyAutonomous && targetSim.Posture.Container is Sim sim && sim != targetSim && sim != actorSim)
		{
			return InteractionTestResult.Age_HeldByOtherSim;
		}
		if ((tests & SpecialCaseAgeTests.DisallowIfTargetRunningUserDirectedInteraction) != 0)
		{
			InteractionInstance headInteraction = targetSim.InteractionQueue.GetHeadInteraction();
			if (headInteraction != null && parameters.EffectivelyAutonomous && headInteraction.GetPriority().Level > parameters.Priority.Level)
			{
				return InteractionTestResult.Age_TargetRunningUserDirectedInteraction;
			}
		}
		if ((tests & SpecialCaseAgeTests.AllowIfSameHousehold) != 0 && (actorSim.Household == targetSim.Household || actorSim.SimDescription.IsBonehilda))
		{
			return InteractionTestResult.Pass;
		}
		bool flag = DaycareSituation.IsChildInDaycareSituationWithDaycareProviderOrBabysitter(targetSim, actorSim);
		if ((tests & SpecialCaseAgeTests.DisallowIfTargetIsAwayFromHome) != 0 && targetSim.LotCurrent != targetSim.LotHome && !flag)
		{
			return InteractionTestResult.Age_TargetIsAwayFromHome;
		}
		bool flag2 = 0 != (tests & SpecialCaseAgeTests.DisallowIfHouseholdRelationshipIsNotPositive);
		bool flag3 = 0 != (tests & SpecialCaseAgeTests.DisallowIfHouseholdRelationshipIsNotFriendly);
		if ((flag2 || flag3) && !actorSim.IsActiveFirefighter && !Occupation.SimIsWorkingAtJobOnLot(actorSim, targetSim.LotCurrent) && !flag)
		{
			GetHouseholdRelationship(actorSim, targetSim, out var positive, out var friendly);
			if (((flag2 && !positive) || (flag3 && !friendly)) && (!actorSim.IsPerformingAnyServiceOfType(ServiceType.ChildCareServices | ServiceType.SocialWorkerChildProtection) || actorSim.SimDescription.IsBonehilda))
			{
				return InteractionTestResult.Age_InsufficientHouseholdRelationship;
			}
		}
		return InteractionTestResult.Pass;
	}

	public static void GetHouseholdRelationship(Sim actor, Sim target, out bool positive, out bool friendly)
	{
		positive = false;
		friendly = false;
		Household household = target.Household;
		if (household == null)
		{
			return;
		}
		foreach (Sim sim in household.Sims)
		{
			Relationship relationship = Relationship.Get(actor, sim, createIfNone: false);
			if (relationship != null && relationship.LTR.Liking >= Sim.kBabyToddlerLikingThresholdToAllowInteractionsWithStrangers)
			{
				positive = true;
				if (relationship.AreFriendsOrRomantic())
				{
					friendly = true;
					break;
				}
			}
		}
	}

	public static float GetPostureCheckScore(CommodityKind condition, InteractionObjectPair iop, IGameObject target)
	{
		switch (condition)
		{
		case CommodityKind.NextToTarget:
			if (target is IActor { Posture: not null } actor && iop.Target == actor.Posture.Container)
			{
				return 1f;
			}
			return 0f;
		case CommodityKind.IsTarget:
			if (iop.Target == target)
			{
				return 1f;
			}
			return 0f;
		case CommodityKind.InFrontOfSurfaceForTarget:
			if (target.IsObjectInFrontOfMe(iop.Target))
			{
				return 1f;
			}
			return 0f;
		case CommodityKind.ChairNotScootedIntoSurface:
		case CommodityKind.ChairScootedIntoSurface:
			return 1f;
		case CommodityKind.NextToSim:
		{
			IGameObject target3 = iop.Target;
			IChairOwningEatingSurface chairOwningEatingSurface = target3 as IChairOwningEatingSurface;
			if (chairOwningEatingSurface == null)
			{
				if (!(target3 is IChairDining chairDining) || !chairDining.IsParentedToSurface())
				{
					return 0f;
				}
				if (target3 != null)
				{
					chairOwningEatingSurface = target3.Parent as IChairOwningEatingSurface;
				}
			}
			if (chairOwningEatingSurface != null)
			{
				if (chairOwningEatingSurface.HasRelativeSittingAtSurface(target.Parent as Sim))
				{
					return 1f;
				}
				if (chairOwningEatingSurface.HasFriendSittingAtSurface(target.Parent as Sim))
				{
					return 0.5f;
				}
				if (chairOwningEatingSurface.HasNoOne())
				{
					return 0.3f;
				}
			}
			return 0.1f;
		}
		case CommodityKind.ChairIsNotBarstool:
			if (iop.Target is IChairBarStool)
			{
				return 0f;
			}
			return 1f;
		case CommodityKind.MutualFacing:
			return GameObject.MutuallyFacing(iop.Target, target);
		case CommodityKind.CanGroupChat:
		{
			IGameObject gameObject = null;
			IGameObject target2 = iop.Target;
			if (target is Sim sim)
			{
				gameObject = sim.Posture.Container;
			}
			if (gameObject == target2)
			{
				return 1f;
			}
			if (target2.RoomId == target.RoomId && target2.GetDistanceToObject(target) < Sim.MaxDistanceForGroupTalk - 2f && target2.PointIsInVisionCone(target.Position) && target.PointIsInVisionCone(target2.Position))
			{
				return 1f;
			}
			return 0f;
		}
		case CommodityKind.MayCarryChild:
			return 1f;
		case CommodityKind.TargetInInventory:
			if (target is IActor { Posture: not null } actor3 && actor3.Inventory.Contains(target))
			{
				return 1f;
			}
			return 0f;
		case CommodityKind.PreferIfCurrentPosture:
			if (target is IActor actor2)
			{
				bool flag = false;
				foreach (CommodityChange mOutput in iop.Tradeoff.mOutputs)
				{
					if (actor2.Posture.Satisfies(mOutput.Commodity, target))
					{
						return 1f;
					}
					if (mOutput.Commodity == CommodityKind.Standing)
					{
						flag = true;
					}
				}
				if (flag)
				{
					return 0.5f;
				}
			}
			return 0.1f;
		case CommodityKind.ContainerParentedToTarget:
			if (target != null && iop.Target.Parent != target)
			{
				return 0f;
			}
			return 1f;
		case CommodityKind.ScoredByTargetInteraction:
			return 1f;
		case CommodityKind.FacingTarget:
			return iop.Target.ObjectFacingMe(target);
		default:
			return 0f;
		}
	}

	public static float CalculatePostureCheckScore(InteractionDefinition interactionDefinition, Sim actor, PreconditionSet set, InteractionObjectPair iop, IGameObject target)
	{
		float num = set.Value;
		IProvidesPostureCheckScore providesPostureCheckScore = interactionDefinition as IProvidesPostureCheckScore;
		IProvidesPostureCheckScore providesPostureCheckScore2 = null;
		InteractionInstance headInteraction = actor.InteractionQueue.GetHeadInteraction();
		if (headInteraction != null)
		{
			providesPostureCheckScore2 = headInteraction.InteractionDefinition as IProvidesPostureCheckScore;
		}
		foreach (CommodityKind condition in set.Conditions)
		{
			if (CommodityTest.IsPostureCheck(condition))
			{
				num = ((providesPostureCheckScore == null) ? (num * GetPostureCheckScore(condition, iop, target)) : (num * providesPostureCheckScore.GetPostureCheckScore(condition, iop, target)));
				if (providesPostureCheckScore2 != null)
				{
					num *= providesPostureCheckScore2.GetPostureCheckScore(condition, iop, target);
				}
			}
			if (num == 0f)
			{
				break;
			}
		}
		float num2 = 1f;
		if (num > 0f && set.Commodity == CommodityKind.Sitting)
		{
			GameObject gameObject = iop.Target as GameObject;
			if (gameObject.InUse)
			{
				return 0f;
			}
			num2 *= Sims3.Gameplay.Autonomy.Autonomy.SittingOnChairMultiplier(gameObject, actor);
			if (iop.Target.Parent is ISurface surface)
			{
				foreach (SurfaceSlot surfaceSlot in surface.Surface.AddOn.SurfaceSlots)
				{
					ISittable[] chairs = surface.Surface.GetChairs(surfaceSlot);
					foreach (ISittable sittable in chairs)
					{
						if (sittable != null && sittable.BeingUsed)
						{
							num2 *= Sims3.Gameplay.Autonomy.Autonomy.SittingOnChairMultiplier(sittable as GameObject, actor);
						}
					}
				}
			}
		}
		return num * num2;
	}

	internal static InteractionTestResult CommonTests(InteractionDefinition interactionDefinition, Sim actor, IGameObject target, InteractionInstanceParameters parameters)
	{
		if (parameters.Autonomous)
		{
			if (actor.Autonomy.IsCacheActive())
			{
				if (target.IsBlocked)
				{
					return InteractionTestResult.Common_Blocked;
				}
				if (target.Charred)
				{
					return InteractionTestResult.Common_Charred;
				}
				if (!target.InWorld && !target.InInventory)
				{
					return InteractionTestResult.Common_OutOfWorld;
				}
			}
			Lot lot = target.LotCurrent;
			int num = target.RoomId;
			if (lot == null)
			{
				LotLocation location = default;
				World.GetLotLocation(parameters.Hit.mPoint, ref location);
				num = location.mRoom;
				lot = LotManager.GetLotAtPoint(parameters.Hit.mPoint);
			}
			if (lot.LotId != ulong.MaxValue)
			{
				bool flag = !(interactionDefinition is IIgnoreIsAllowedInRoomCheck);
				InteractionTuning tuning = parameters.InteractionObjectPair.Tuning;
				if (flag && tuning != null)
				{
					flag = !tuning.Availability.HasFlags(Availability.FlagField.AllowEvenIfNotAllowedInRoomAutonomous);
				}
				if (flag)
				{
					Sim sim = actor;
					int roomId = num;
					ulong lotId = lot.LotId;
					if (interactionDefinition is IUseTargetForAutonomousIsAllowedInRoomCheck && target is Sim sim2)
					{
						sim = sim2;
						roomId = actor.RoomId;
						lotId = actor.LotCurrent.LotId;
					}
					if (!sim.IsAllowedInRoom(lotId, roomId))
					{
						return InteractionTestResult.Common_DisallowedInRoom;
					}
				}
			}
		}
		if (actor != null)
		{
			if (!actor.IsSelectable && actor.IsActiveSim && actor.SimDescription.DeathStyle != SimDescription.DeathType.None && actor.GetHiddenFlags() != HiddenFlags.Nothing)
			{
				return InteractionTestResult.Common_LastActiveSimDied;
			}
			switch (actor.SimDescription.Age)
			{
			case CASAgeGenderFlags.Baby:
			{
				SpecialCaseAgeTests specialCaseAgeTests2 = GetSpecialCaseAgeTests(interactionDefinition);
				if ((specialCaseAgeTests2 & SpecialCaseAgeTests.DisallowIfActorIsBaby) != 0)
				{
					return InteractionTestResult.Common_ActorIsBaby;
				}
				break;
			}
			case CASAgeGenderFlags.Toddler:
			{
				SpecialCaseAgeTests specialCaseAgeTests = GetSpecialCaseAgeTests(interactionDefinition);
				if ((specialCaseAgeTests & SpecialCaseAgeTests.DisallowIfTargetIsOnDifferentLevel) != 0 && !actor.Inventory.Contains(target))
				{
					if (target is Terrain)
					{
						LotLocation location2 = LotLocation.Invalid;
						World.GetLotLocation(parameters.Hit.mPoint, ref location2);
						if (location2.mLevel != actor.Level)
						{
							return InteractionTestResult.Common_TargetIsOnDifferentLevel;
						}
					}
					else if (target.Level != actor.Level)
					{
						return InteractionTestResult.Common_TargetIsOnDifferentLevel;
					}
				}
				if ((specialCaseAgeTests & SpecialCaseAgeTests.DisallowIfNotStanding) != 0 && parameters.Autonomous && !actor.Posture.Satisfies(CommodityKind.Standing, null) && !actor.Posture.Satisfies(CommodityKind.WalkingToddler, null) && !actor.Posture.Satisfies(CommodityKind.InFairyHouse, null))
				{
					return InteractionTestResult.Common_NotStanding;
				}
				break;
			}
			}
		}
		InteractionPriorityLevel level = parameters.Priority.Level;
		if (level < InteractionPriorityLevel.Pregnancy)
		{
			if (actor.Autonomy.BabyIsComing && !(interactionDefinition is IUsableDuringBirthSequence))
			{
				return InteractionTestResult.Common_Birth;
			}
			if (level <= InteractionPriorityLevel.Fire && !(actor.Service is GrimReaper))
			{
				if (actor.Autonomy.IsOnFire && !(interactionDefinition is IUsableWhileOnFire))
				{
					return InteractionTestResult.Common_OnFire;
				}
				if (level < InteractionPriorityLevel.Fire && actor.Autonomy.IsFireOnLot && (!target.LotCurrent.FireManager.HasFireStartedByWitch() || !actor.SimDescription.IsWitch) && !(interactionDefinition is IUsableDuringFire))
				{
					return InteractionTestResult.Common_OnFire;
				}
			}
		}
		bool flag2 = ((target is Terrain) ? TombRoomManager.IsPointInAFoggedRoom(parameters.Hit.mPoint) : TombRoomManager.IsObjectInAFoggedRoom(target, useCachedValues: true));
		if (!(interactionDefinition is IUsableInFoggedRoom) && flag2 && TombRoomManager.IsObjectFoggable(target))
		{
			return InteractionTestResult.Common_InFoggedRoom;
		}
		if (GameUtils.IsInstalled(ProductVersion.EP6))
		{
			if (actor.OccupationAsPerformanceCareer != null && actor.OccupationAsPerformanceCareer.IsPerformingAShow && !(interactionDefinition is IUsableDuringShow))
			{
				return InteractionTestResult.Special_IsPerformingShow;
			}
			if (target is Sim { OccupationAsPerformanceCareer: not null } sim3 && sim3.OccupationAsPerformanceCareer.IsPerformingAShow && !(interactionDefinition is IUsableDuringShow))
			{
				return InteractionTestResult.Special_IsPerformingShow;
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP7) && actor.SimDescription.IsZombie && target != actor && target is Sim && !(interactionDefinition is IZombieAllowedDefinition))
		{
			return InteractionTestResult.Special_IsZombieForbidden;
		}
		InteractionTestResult interactionTestResult = ScubaLotTests(interactionDefinition, actor, target, parameters);
		if (interactionTestResult != InteractionTestResult.Pass)
		{
			return interactionTestResult;
		}
		return InteractionTestResult.Pass;
	}

	internal static InteractionTestResult ScubaLotTests(InteractionDefinition interactionDefinition, Sim actor, IGameObject target, InteractionInstanceParameters parameters)
	{
		if (GameUtils.IsInstalled(ProductVersion.EP10) && target != null && actor != null && !GameStates.IsBuildBuyLikeState)
		{
			bool flag = false;
			bool flag2 = false;
			ItemComponent itemComp;
			Inventory inventoryParent;
			IGameObject owner;
			if (target.IsOnDivingFloor)
			{
				flag = true;
				if (actor.LotCurrent == target.LotCurrent && actor.Level == target.Level)
				{
					flag2 = true;
				}
			}
			else if (target is Terrain)
			{
				Lot lot = LotManager.GetLot(parameters.Hit.mId);
				if (lot != null && lot.IsDivingLot && parameters.Hit.mType == GameObjectHitType.LotTerrain)
				{
					flag = true;
					if (actor.LotCurrent == lot && actor.Level == 0)
					{
						flag2 = true;
					}
				}
			}
			else if ((itemComp = target.ItemComp) != null && (inventoryParent = itemComp.InventoryParent) != null && (owner = inventoryParent.Owner) != null)
			{
				Lot lotCurrent = owner.LotCurrent;
				if (lotCurrent != null && lotCurrent.IsDivingLot)
				{
					if (inventoryParent.Contains(target))
					{
						if (actor.LotCurrent == lotCurrent && actor.Level == 0)
						{
							flag = true;
							flag2 = true;
						}
					}
					else
					{
						flag = true;
						if (actor.LotCurrent == lotCurrent && actor.Level == 0)
						{
							flag2 = true;
						}
					}
				}
			}
			if (flag)
			{
				if (flag2)
				{
					if (!(interactionDefinition is IScubaDivingInteractionDefinition) && !(target is IScubaLotObject))
					{
						return InteractionTestResult.Special_ScubaTestsFailed;
					}
				}
				else if (!(interactionDefinition is ProxyGoToTargetsLotAndScubaDive.Definition))
				{
					return InteractionTestResult.Special_ScubaTestsFailed;
				}
			}
		}
		return InteractionTestResult.Pass;
	}

	internal static InteractionTestResult TestSpecialCaseAgeTests(InteractionDefinition interactionDefinition, ref InteractionInstanceParameters parameters, Sim actorSim, Sim targetSim)
	{
		if (parameters.Priority.Level >= InteractionPriorityLevel.ESRB)
		{
			return InteractionTestResult.Pass;
		}
		SpecialCaseAgeTests specialCaseAgeTests = GetSpecialCaseAgeTests(interactionDefinition);
		return RunSpecialCaseAgeTests(ref parameters, actorSim, targetSim, specialCaseAgeTests);
	}

	private static SpecialCaseAgeTests GetSpecialCaseAgeTests(InteractionDefinition interactionDefinition)
	{
		if (!(interactionDefinition is IOverridesAgeTests overridesAgeTests))
		{
			return SpecialCaseAgeTests.Standard;
		}
		return overridesAgeTests.GetSpecialCaseAgeTests();
	}

	internal static InteractionTestResult SpecialCaseTests(InteractionDefinition interactionDefinition, Sim actor, IGameObject target, InteractionInstanceParameters parameters)
	{
		bool autonomous = parameters.Autonomous;
		InteractionTestResult interactionTestResult = InteractionTestResult.GenericFail;
		if (actor != null)
		{
			Sim sim = target as Sim;
			if (sim != null)
			{
				switch (sim.SimDescription.Age)
				{
				case CASAgeGenderFlags.Baby:
				case CASAgeGenderFlags.Toddler:
					interactionTestResult = TestSpecialCaseAgeTests(interactionDefinition, ref parameters, actor, sim);
					if (interactionTestResult != InteractionTestResult.Pass)
					{
						return interactionTestResult;
					}
					break;
				}
				if (sim != actor && sim.IsHorse && !parameters.Continuation && parameters.Priority.Level <= InteractionPriorityLevel.UserDirected && sim.Posture is IInBoxStallPosture && !(interactionDefinition is IBoxStallAllowedInteractionDefinition))
				{
					return InteractionTestResult.Special_BoxStallProhibitedInteraction;
				}
			}
			if (target.InteractionsAreDisabled(ref parameters))
			{
				return InteractionTestResult.Special_InteractionsDisabled;
			}
			if (target != null && target.HarvestableComponent != null)
			{
				return InteractionTestResult.Special_HarvestableOnPlant;
			}
			if (autonomous && !parameters.PostureTransition && OccultImaginaryFriend.TryGetOccultFromSim(actor, out var occult) && !occult.CanInteractWith(target, interactionDefinition))
			{
				return InteractionTestResult.Special_ImaginaryFriendProhibitedTargetObject;
			}
			if ((autonomous || parameters.AutonomySearchType == AutonomySearchType.BuffAutoSolve) && OccultImaginaryFriend.TryGetOccultFromSim(sim, out var occult2) && !occult2.CanSocializeWith(actor))
			{
				return InteractionTestResult.Special_ImaginaryFriendProhibitedTargetObject;
			}
			if (parameters.AutonomySearchType != AutonomySearchType.PostureTransition && autonomous && Punishment.IsInteractionBanned(actor, target, parameters.InteractionDefinition))
			{
				return InteractionTestResult.Special_PunishmentProhibitedAutonomousInteraction;
			}
			if (target != null && !(interactionDefinition is IAllowWhileOnArtPedestal) && (interactionDefinition != ViewObjects.Singleton || !(target is IArtPedestal)) && target.GetViewable() == null)
			{
				for (IGameObject parent = target.Parent; parent != null; parent = parent.Parent)
				{
					if (parent is IArtPedestal)
					{
						return InteractionTestResult.Special_ObjectOnPedestal;
					}
				}
			}
			if (target != null && target.Parent is ITreasurePedestal && !(interactionDefinition is ITreasurePedestalAllowedInteraction))
			{
				return InteractionTestResult.Special_ObjectOnPedestal;
			}
			if (GameUtils.IsInstalled(ProductVersion.EP11) && target is Sim sim2 && sim2.SimDescription.IsEP11Bot && sim2.OccultManager.GetOccultType(OccultTypes.Robot) is OccultRobot { IsShutdown: not false } && interactionDefinition != Sim.BootUp.Singleton)
			{
				return InteractionTestResult.GenericFail;
			}
			if (target.IsOnRoof)
			{
				return InteractionTestResult.Special_ObjectOnRoof;
			}
		}
		return InteractionTestResult.Pass;
	}

	public static bool ResortTests(InteractionDefinition interactionDefinition, Sim actor, Lot ownerLot, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (ownerLot != null && ownerLot.CommercialLotSubType == CommercialLotSubType.kEP10_Resort && !(interactionDefinition is IDontNeedToBeCheckedInResort))
		{
			if (actor.IsSelectable && !ownerLot.IsControllable && !ownerLot.IsCheckedInResort(actor))
			{
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(actor.IsFemale, "Gameplay/Objects/Resort/ResortFrontDesk:CheckInFirst"));
				return false;
			}
			ResortManager resortManager = ownerLot.ResortManager;
			if (!ownerLot.IsControllable && resortManager.Closed)
			{
				return false;
			}
		}
		return true;
	}

	internal static InteractionTestResult SpecialCaseTooltipTests(InteractionDefinition interactionDefinition, Sim actor, IGameObject target, InteractionInstanceParameters parameters, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		Lot lot = (lot = target.GetOwnerLot());
		if (lot == null && interactionDefinition is IRequiresCheckinTerrainInteraction)
		{
			lot = LotManager.GetLotAtPoint(parameters.Hit.mPoint);
		}
		if (!ResortTests(interactionDefinition, actor, lot, ref greyedOutTooltipCallback))
		{
			return InteractionTestResult.Special_SimNotCheckedInResort;
		}
		if (actor.Autonomy.IsNeat)
		{
			CleanableComponent cleanable = target.Cleanable;
			if (cleanable != null && cleanable.VisuallyDirty)
			{
				if (interactionDefinition is IImmediateInteraction || interactionDefinition is CleanableComponent.INeatUsableWhileObjectIsDirty)
				{
					return InteractionTestResult.Pass;
				}
				greyedOutTooltipCallback = CleanableComponent.GreyedOutObjectDirtyText;
				return InteractionTestResult.Special_Tooltip_Dirty;
			}
		}
		return InteractionTestResult.Pass;
	}

	public static void StartInteraction(Sim actor, IGameObject target)
	{
		if (actor != null && actor.Conversation != null)
		{
			actor.SocialComponent.LeaveConversation();
		}
	}

	public static bool IsPass(InteractionTestResult result)
	{
		return result <= InteractionTestResult.Pass;
	}

	public static InteractionTestResult FromBool(bool success)
	{
		if (success)
		{
			return InteractionTestResult.Pass;
		}
		return InteractionTestResult.GenericFail;
	}

	public static Type GetTargetType(InteractionDefinition interactionDefinition)
	{
		for (Type type = interactionDefinition.GetType(); type != null; type = type.BaseType)
		{
			if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(InteractionDefinition<, , >))
			{
				return type.GetGenericArguments()[1];
			}
		}
		return typeof(IGameObject);
	}

	public static bool TargetTypeIsSim(InteractionDefinition interactionDefinition)
	{
		return GetTargetType(interactionDefinition) == typeof(Sim);
	}
}
