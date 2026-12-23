using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;
using Sims3.UI.Controller;
using Sims3.UI.View;

namespace Sims3.Gameplay.Abstracts;

public abstract class CommonDoor : RoomConnectionObject, IPortalConnectionObject, IHasWorldBuilderData, IHasCustomCauseEffectBehavior, ICanHasTombObjectComponent, INotHauntable, IStayInCommonSeason, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public enum tLock : uint
	{
		Nobody,
		SelectedActor,
		SelectedHousehold,
		Anybody,
		Pets,
		OwnerList,
		VIPRoom
	}

	public enum tSide : uint
	{
		Front,
		Back
	}

	private sealed class LockTombDoor : ImmediateInteraction<IActor, CommonDoor>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<IActor, CommonDoor, LockTombDoor>
		{
			private tLock mLockType;

			public tLock LockType => mLockType;

			public Definition()
			{
			}

			private Definition(tLock lockType)
			{
				mLockType = lockType;
			}

			protected override string GetInteractionName(IActor a, CommonDoor target, InteractionObjectPair interaction)
			{
				if (mLockType == tLock.Anybody)
				{
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:Unlock");
				}
				return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:Lock");
			}

			protected override bool Test(IActor a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.LockType != mLockType;
			}

			protected override void AddInteractions(InteractionObjectPair iop, IActor actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				results.Add(new InteractionObjectPair(new Definition(tLock.Anybody), target));
				results.Add(new InteractionObjectPair(new Definition(tLock.Nobody), target));
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			Target.SetLockType(definition.LockType);
			return true;
		}
	}

	private sealed class SwitchVIPDoor : ImmediateInteraction<Sim, CommonDoor>
	{
		private enum VIPLockType
		{
			CreateVIPPass,
			ChangeVIPPass,
			RemoveVIPPass
		}

		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, CommonDoor, SwitchVIPDoor>
		{
			private VIPLockType mVIPLockType;

			private ulong mVIPGroupId;

			public VIPLockType GetVIPLockType => mVIPLockType;

			public ulong GetVIPGroupId => mVIPGroupId;

			public Definition()
			{
			}

			private Definition(VIPLockType vipLockType, ulong groupId)
			{
				mVIPLockType = vipLockType;
				mVIPGroupId = groupId;
			}

			protected override string GetInteractionName(Sim actor, CommonDoor target, InteractionObjectPair iop)
			{
				switch (mVIPLockType)
				{
				case VIPLockType.CreateVIPPass:
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CreateVIPDoor");
				case VIPLockType.ChangeVIPPass:
				{
					ResortManager resortManager = target.LotCurrent.ResortManager;
					if (resortManager != null)
					{
						int num = target.LotCurrent.ResortManager.VIPRooms.FindIndex((ResortManager.VIPRoomData roomData) => roomData.GroupId == mVIPGroupId);
						return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:ChangeVIPDoor", num);
					}
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CannotChangeVIPDoor");
				}
				case VIPLockType.RemoveVIPPass:
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:RemoveVIPDoor");
				default:
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CreateVIPDoor");
				}
			}

			protected override bool Test(Sim a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!GameUtils.IsInstalled(ProductVersion.EP10))
				{
					return false;
				}
				if (!target.CanBeLocked || (!GameStates.IsBuildBuyLikeState && target.IsInPublicResidentialRoom))
				{
					return false;
				}
				if (target.GetContainedObject(Slot.ContainmentSlot_0) is IVelvetRopes)
				{
					return false;
				}
				if (!(target is Door { IsNPCDoor: false } door))
				{
					return false;
				}
				if (target.LotCurrent.CommercialLotSubType != CommercialLotSubType.kEP10_Resort)
				{
					return false;
				}
				ulong currVipGroupId = 0uL;
				ResortManager resortManager = target.LotCurrent.ResortManager;
				if (resortManager != null)
				{
					currVipGroupId = resortManager.GetVIPIdContiansDoor(target.ObjectId);
					int num = resortManager.VIPRooms.FindIndex((ResortManager.VIPRoomData roomData) => roomData.GroupId == currVipGroupId);
					if (!GameStates.IsBuildBuyLikeState && Household.ActiveHousehold.RealEstateManager.FindProperty(target.LotCurrent) == null)
					{
						return false;
					}
					if (door.LockOwner != null)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:ThisRoomHasBeenCheckedIn", num));
						return false;
					}
					switch (mVIPLockType)
					{
					case VIPLockType.CreateVIPPass:
						if (currVipGroupId == 0)
						{
							return true;
						}
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:AlreadyHasVIPPass", num));
						break;
					case VIPLockType.ChangeVIPPass:
						if (resortManager.VIPRooms.Count > 0 && mVIPGroupId != currVipGroupId)
						{
							return true;
						}
						break;
					case VIPLockType.RemoveVIPPass:
						if (currVipGroupId != 0)
						{
							return true;
						}
						break;
					}
					return false;
				}
				return false;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				results.Add(new InteractionObjectPair(new Definition(VIPLockType.CreateVIPPass, 0uL), target));
				ResortManager resortManager = target.LotCurrent.ResortManager;
				if (resortManager != null)
				{
					foreach (ResortManager.VIPRoomData vIPRoom in resortManager.VIPRooms)
					{
						results.Add(new InteractionObjectPair(new Definition(VIPLockType.ChangeVIPPass, vIPRoom.GroupId), target));
					}
				}
				results.Add(new InteractionObjectPair(new Definition(VIPLockType.RemoveVIPPass, 0uL), target));
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:SetVIP") };
			}
		}

		private const string kLocalizationKey = "Gameplay/Abstracts/Doors/Locking:";

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			Lot lotCurrent = Target.LotCurrent;
			_ = lotCurrent.ResortManager.VIPRooms;
			switch (definition.GetVIPLockType)
			{
			case VIPLockType.CreateVIPPass:
			{
				Target.SetLockType(tLock.VIPRoom);
				lotCurrent.ResortManager.CreateNewVIPDoorGroup(0uL, Target.ObjectId);
				List<Sim> allActors3 = lotCurrent.GetAllActors();
				foreach (Sim item in allActors3)
				{
					lotCurrent.ResortManager.ForceSimToLeaveInaccessibleRoom(item);
				}
				break;
			}
			case VIPLockType.RemoveVIPPass:
				lotCurrent.ResortManager.RemoveDoorFromVIPRoom(Target.ObjectId);
				Target.SetLockType(tLock.Anybody);
				break;
			case VIPLockType.ChangeVIPPass:
			{
				lotCurrent.ResortManager.RemoveDoorFromVIPRoom(Target.ObjectId);
				lotCurrent.ResortManager.AddDoorToVIPRoom(Target.ObjectId, definition.GetVIPGroupId);
				ResortManager.VIPRoomData vIPRoomData = lotCurrent.ResortManager.FindVIPRoomData(definition.GetVIPGroupId);
				ulong simDescriptionId = vIPRoomData.SimDescriptionId;
				if (simDescriptionId != 0)
				{
					SimDescription simDescription = SimDescription.Find(simDescriptionId);
					if (simDescription == null)
					{
						break;
					}
					Target.SetLockTypeAndOwner(tLock.VIPRoom, simDescription);
					List<Sim> allActors = lotCurrent.GetAllActors();
					foreach (Sim item2 in allActors)
					{
						lotCurrent.ResortManager.ForceSimToLeaveInaccessibleRoom(item2);
					}
					break;
				}
				Target.SetLockType(tLock.VIPRoom);
				List<Sim> allActors2 = lotCurrent.GetAllActors();
				foreach (Sim item3 in allActors2)
				{
					lotCurrent.ResortManager.ForceSimToLeaveInaccessibleRoom(item3);
				}
				break;
			}
			}
			foreach (Sim sim in lotCurrent.GetSims())
			{
				sim.RecalculateAllowedRooms();
			}
			return true;
		}
	}

	private sealed class LockDoor : ImmediateInteraction<Sim, CommonDoor>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, CommonDoor, LockDoor>
		{
			private tLock mLockType;

			public tLock LockType => mLockType;

			public Definition()
			{
			}

			private Definition(tLock lockType)
			{
				mLockType = lockType;
			}

			public override string[] GetPath(bool isFemale)
			{
				if (mLockType != tLock.Anybody)
				{
					return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:Lock") + Localization.Ellipsis };
				}
				return base.GetPath(isFemale);
			}

			protected override string GetInteractionName(Sim a, CommonDoor target, InteractionObjectPair interaction)
			{
				return mLockType switch
				{
					tLock.Anybody => Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:Unlock"), 
					tLock.Nobody => Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:Nobody"), 
					tLock.SelectedActor => Localization.LocalizeString(a.IsFemale, "Gameplay/Abstracts/Doors/Locking:SelectedActor"), 
					tLock.SelectedHousehold => Localization.LocalizeString(a.IsFemale, "Gameplay/Abstracts/Doors/Locking:SelectedHousehold"), 
					tLock.Pets => Localization.LocalizeString(a.IsFemale, "Gameplay/Abstracts/Doors/Locking:Pets"), 
					tLock.OwnerList => Localization.LocalizeString(a.IsFemale, "Gameplay/Abstracts/Doors/Locking:OwnerList"), 
					_ => string.Empty, 
				};
			}

			protected override bool Test(Sim a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!target.CanBeLocked || target.IsInPublicResidentialRoom)
				{
					return false;
				}
				if (target.GetContainedObject(Slot.ContainmentSlot_0) is IVelvetRopes)
				{
					return false;
				}
				if (!(target is Door { IsNPCDoor: false }))
				{
					return false;
				}
				if (mLockType == tLock.Anybody && target.LockType == tLock.Anybody)
				{
					return false;
				}
				if (target.LotCurrent.CommercialLotSubType == CommercialLotSubType.kEP10_Resort)
				{
					_ = target.LotCurrent.LotId;
				}
				if (mLockType == tLock.Pets && (!GameUtils.IsInstalled(ProductVersion.EP5) || target.LotCurrent.IsOwned))
				{
					return false;
				}
				if (a.LotHome == target.LotCurrent)
				{
					if (!a.LotHome.IsResidentialLot)
					{
						return a.LotHome.IsDormitoryLot;
					}
					return true;
				}
				return false;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				foreach (tLock value in Enum.GetValues(typeof(tLock)))
				{
					if ((value != tLock.Pets || (!GameUtils.IsUniversityWorld() && !GameUtils.IsFutureWorld())) && value != tLock.VIPRoom && (target.LockType != value || value == tLock.OwnerList))
					{
						results.Add(new InteractionObjectPair(new Definition(value), target));
					}
				}
			}
		}

		private const string kLocalizationKey = "Gameplay/Abstracts/Doors/Locking:";

		public static readonly InteractionDefinition Singleton = new Definition();

		public static PhoneSimPicker.SimPickerInfo CreateSimPickerInfo(SimDescription referenceSim, SimDescription targetSim)
		{
			PhoneSimPicker.SimPickerInfo result = new PhoneSimPicker.SimPickerInfo
			{
				SimDescription = targetSim,
				FirstName = targetSim.FirstName,
				LastName = targetSim.LastName,
				Thumbnail = targetSim.GetThumbnailKey(ThumbnailSize.Large, 0)
			};
			Relationship relationship = Relationship.Get(targetSim, referenceSim, createIfNone: false);
			if (relationship != null)
			{
				LTRData lTRData = LTRData.Get(relationship.LTR.CurrentLTR);
				string name = lTRData.GetName(referenceSim, targetSim);
				result.RelationShip = relationship.LTR.Liking;
				result.RelationshipText = name;
				result.LtrType = relationship.LTR.CurrentLTR;
				result.IsPetToPetRel = relationship.IsPetToPetRelationship;
				result.CoWorker = false;
				result.Friend = relationship.AreFriends();
				result.RelationshipWithFirstName = referenceSim.FirstName;
			}
			else
			{
				LTRData lTRData2 = LTRData.Get(LongTermRelationshipTypes.Stranger);
				result.RelationshipText = lTRData2.GetName(referenceSim, targetSim);
				result.LtrType = LongTermRelationshipTypes.Stranger;
				result.RelationShip = 0f;
			}
			if (referenceSim.CareerManager != null && referenceSim.CareerManager.Occupation != null)
			{
				if (targetSim == referenceSim.CareerManager.Occupation.Boss)
				{
					result.CoWorker = true;
				}
				else if (referenceSim.CareerManager.Occupation.Coworkers != null)
				{
					foreach (SimDescription coworker in referenceSim.CareerManager.Occupation.Coworkers)
					{
						if (coworker == targetSim)
						{
							result.CoWorker = true;
							break;
						}
					}
				}
			}
			result.PreSelected = false;
			return result;
		}

		public static SimDescription SimPickerInfoToSimDescription(PhoneSimPicker.SimPickerInfo info)
		{
			return info.SimDescription as SimDescription;
		}

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			if (definition.LockType == tLock.OwnerList)
			{
				List<PhoneSimPicker.SimPickerInfo> list = new List<PhoneSimPicker.SimPickerInfo>();
				foreach (SimDescription simDescription in Actor.Household.SimDescriptions)
				{
					PhoneSimPicker.SimPickerInfo item = CreateSimPickerInfo(Actor.SimDescription, simDescription);
					list.Add(item);
				}
				List<PhoneSimPicker.SimPickerInfo> list2 = new List<PhoneSimPicker.SimPickerInfo>();
				switch (Target.LockType)
				{
				case tLock.Anybody:
					list2.AddRange(list);
					break;
				case tLock.Pets:
					foreach (PhoneSimPicker.SimPickerInfo item2 in list)
					{
						if ((item2.SimDescription as SimDescription).IsPet)
						{
							list2.Add(item2);
						}
					}
					break;
				case tLock.SelectedActor:
					foreach (PhoneSimPicker.SimPickerInfo item3 in list)
					{
						if (item3.SimDescription == Target.mLockOwner)
						{
							list2.Add(item3);
						}
					}
					break;
				case tLock.SelectedHousehold:
					foreach (PhoneSimPicker.SimPickerInfo item4 in list)
					{
						if ((item4.SimDescription as SimDescription).Household == Target.mLockOwner.Household)
						{
							list2.Add(item4);
						}
					}
					break;
				case tLock.OwnerList:
					foreach (PhoneSimPicker.SimPickerInfo item5 in list)
					{
						if (Target.mOwnerList.Contains((item5.SimDescription as SimDescription).SimDescriptionId))
						{
							list2.Add(item5);
						}
					}
					break;
				}
				List<PhoneSimPicker.SimPickerInfo> list3 = DualPaneSimPicker.Show(list, list2, Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CanOpen"), Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CannotOpen"));
				if (list3 != null)
				{
					Target.SetLockTypeOwnerList(list3.ConvertAll<SimDescription>(SimPickerInfoToSimDescription));
				}
			}
			else
			{
				Target.SetLockTypeAndOwner(definition.LockType, Actor.SimDescription);
			}
			return true;
		}
	}

	public sealed class EnterDoor : Interaction<Sim, CommonDoor>
	{
		private sealed class Definition : InteractionDefinition<Sim, CommonDoor, EnterDoor>
		{
			protected override bool Test(Sim actor, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!target.CanGoThrough)
				{
					return false;
				}
				if (target.LotCurrent == null || target.LotCurrent.TombRoomManager == null || !target.LotCurrent.TombRoomManager.DoesObjectConnectAnyTombRooms(target))
				{
					return false;
				}
				if (!target.IsAllowedThrough(actor))
				{
					greyedOutTooltipCallback = LockedDoorGreyedOutTooltip;
					return false;
				}
				return true;
			}

			private string LockedDoorGreyedOutTooltip()
			{
				return Localization.LocalizeString("Gameplay/Abstracts/Doors/Locking:CannotGoThrough");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		[Tunable]
		[TunableComment("Range: Negative integer. If a Sim has a fear buff with a greater strength than this value, they will not enter doors.")]
		private static int kFearBuffThresholdEnterDoor = -45;

		public override bool Test()
		{
			if (!base.Test())
			{
				Actor.PlayRouteFailure(Target);
				return false;
			}
			return true;
		}

		protected override bool Run()
		{
			if (!BuffFear.CanSimDoFearGatingAction(Actor, kFearBuffThresholdEnterDoor))
			{
				Actor.ShowTNSIfSelectable(Localization.LocalizeString(Actor.IsFemale, "Gameplay/Objects/Door:FearRefuseTNS", Actor), StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid, Actor.ObjectId);
				Actor.PlaySoloAnimation("a_fearModdlet_refuse_x", yield: true);
				return false;
			}
			return Target.RouteThroughDoor(Actor);
		}
	}

	private sealed class GoToSideOfDoor : Interaction<Sim, CommonDoor>
	{
		[DoesntRequireTuning]
		public sealed class Definition : InteractionDefinition<Sim, CommonDoor, GoToSideOfDoor>
		{
			private tSide mDoorSide;

			public tSide DoorSide => mDoorSide;

			private Definition()
			{
			}

			public Definition(tSide doorSide)
			{
				mDoorSide = doorSide;
			}

			protected override bool Test(Sim a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override string GetInteractionName(Sim a, CommonDoor target, InteractionObjectPair interaction)
			{
				GetPointAndRoomOnSideOfDoor(target, out var _, out var roomId, eRoomDefinition.LightBlocking);
				if (roomId != 0)
				{
					return Localization.LocalizeString("Gameplay/Abstracts/Doors:GoInside");
				}
				return Localization.LocalizeString("Gameplay/Abstracts/Doors:GoOutside");
			}

			public void GetPointAndRoomOnSideOfDoor(CommonDoor door, out Vector3 pos, out int roomId, eRoomDefinition roomDef)
			{
				List<Slot> routingSlotsOnSide = door.GetRoutingSlotsOnSide(DoorSide);
				if (routingSlotsOnSide.Count > 0)
				{
					pos = door.GetPositionOfSlot(routingSlotsOnSide[0]);
					roomId = door.GetRoomIdOfSlot(routingSlotsOnSide[0], roomDef);
				}
				else
				{
					pos = Vector3.Invalid;
					roomId = 36863;
				}
			}
		}

		private const string kLocalizationKey = "Gameplay/Abstracts/Doors:";

		public bool IgnoreDoorLocks;

		private bool mActorWasPreviouslyIgnoringDoorLocks;

		protected override bool Run()
		{
			mActorWasPreviouslyIgnoringDoorLocks = Actor.FlagIsSet(Sim.SimFlags.IgnoreDoorLocks);
			if (IgnoreDoorLocks && !mActorWasPreviouslyIgnoringDoorLocks)
			{
				Actor.FlagSet(Sim.SimFlags.IgnoreDoorLocks, bValue: true);
			}
			Definition definition = InteractionDefinition as Definition;
			definition.GetPointAndRoomOnSideOfDoor(Target, out var pos, out var _, eRoomDefinition.LightBlocking);
			definition.GetPointAndRoomOnSideOfDoor(Target, out var _, out var roomId2, eRoomDefinition.PlacementBlocking);
			Route route = Actor.CreateRoute();
			route.PlanToPointRadialRange(pos, 1f, 3f, RouteDistancePreference.PreferFurthestFromRouteDestination, RouteOrientationPreference.NoPreference, Target.LotCurrent.LotId, new int[1] { roomId2 });
			return Actor.DoRoute(route);
		}

		public override void Cleanup()
		{
			if (IgnoreDoorLocks)
			{
				Actor.FlagSet(Sim.SimFlags.IgnoreDoorLocks, mActorWasPreviouslyIgnoringDoorLocks);
			}
			base.Cleanup();
		}
	}

	private sealed class PetGoToSideOfDoor : ImmediateInteraction<Sim, CommonDoor>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, CommonDoor, PetGoToSideOfDoor>
		{
			private const string kLocalizationKey = "Gameplay/Abstracts/Doors/Pets:";

			private ObjectGuid mPetGuid;

			private bool mGoOutside;

			public ObjectGuid PetGuid => mPetGuid;

			public bool GoOutside => mGoOutside;

			private Definition()
			{
			}

			public Definition(ObjectGuid petToGoOutside, bool goOutside)
			{
				mPetGuid = petToGoOutside;
				mGoOutside = goOutside;
			}

			public override string[] GetPath(bool isFemale)
			{
				if (mGoOutside)
				{
					return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:PetGoOutsidePath") + Localization.Ellipsis };
				}
				return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:PetCallInsidePath") + Localization.Ellipsis };
			}

			protected override string GetInteractionName(Sim a, CommonDoor target, InteractionObjectPair interaction)
			{
				if (mPetGuid.IsValid)
				{
					Sim sim = GameObject.GetObject<Sim>(mPetGuid);
					string text = ((!mGoOutside) ? "PetCallInside" : "PetGoOutside");
					return Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:" + text, sim.SimDescription);
				}
				string text2 = ((!mGoOutside) ? "PetCallInsideAll" : "PetGoOutsideAll");
				return Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:" + text2);
			}

			protected override bool Test(Sim a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.IsPet)
				{
					return false;
				}
				bool flag;
				if (mPetGuid.IsValid)
				{
					flag = SharedPetValidityChecks(mPetGuid, target is IBarnDoor);
				}
				else
				{
					List<Sim> validPetsToCommandForLot = GetValidPetsToCommandForLot(a, target.LotCurrent, target is IBarnDoor);
					flag = validPetsToCommandForLot.Count > 0;
				}
				int[] roomConnections = target.GetRoomConnections(eRoomDefinition.LightBlocking);
				bool bValue = a.FlagIsSet(Sim.SimFlags.IgnoreDoorLocks);
				a.FlagSet(Sim.SimFlags.IgnoreDoorLocks, bValue: true);
				bool flag2 = target.IsAllowedThrough(a);
				a.FlagSet(Sim.SimFlags.IgnoreDoorLocks, bValue);
				if (flag && flag2 && (roomConnections[0] == 0 || roomConnections[1] == 0) && roomConnections[0] != roomConnections[1] && a.LotHome == target.LotCurrent)
				{
					return a.LotHome.IsResidentialLot;
				}
				return false;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				mGoOutside = true;
				AddInteractionsLocal(actor, target, results);
				mGoOutside = false;
				AddInteractionsLocal(actor, target, results);
			}

			private void AddInteractionsLocal(Sim actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				List<Sim> validPetsToCommandForLot = GetValidPetsToCommandForLot(actor, target.LotCurrent, target is IBarnDoor);
				foreach (Sim item in validPetsToCommandForLot)
				{
					results.Add(new InteractionObjectPair(new Definition(item.ObjectId, mGoOutside), target));
				}
				if (validPetsToCommandForLot.Count > 1)
				{
					results.Add(new InteractionObjectPair(new Definition(ObjectGuid.InvalidObjectGuid, mGoOutside), target));
				}
			}

			private bool SharedPetValidityChecks(ObjectGuid petGuid, bool bAllowHorses)
			{
				Sim sim = GameObject.GetObject<Sim>(petGuid);
				if (sim != null)
				{
					return SharedPetValidityChecks(sim, bAllowHorses);
				}
				return false;
			}

			private bool SharedPetValidityChecks(Sim pet, bool bAllowHorses)
			{
				if (!bAllowHorses && pet.IsHorse)
				{
					return false;
				}
				int roomId = pet.GetRoomId(eRoomDefinition.LightBlocking);
				if (mGoOutside)
				{
					if (roomId == 0)
					{
						return false;
					}
				}
				else if (roomId != 0)
				{
					return false;
				}
				if (pet.Household != null && pet.Household.IsActive)
				{
					return pet.SimDescription != null;
				}
				return false;
			}

			public List<Sim> GetValidPetsToCommandForLot(Sim actor, Lot lot, bool bAllowHorses)
			{
				List<Sim> list = new List<Sim>();
				foreach (Sim animal in lot.GetAnimals())
				{
					if (SharedPetValidityChecks(animal, bAllowHorses))
					{
						list.Add(animal);
					}
				}
				return list;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition(ObjectGuid.InvalidObjectGuid, goOutside: false);

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			if (definition.PetGuid.IsValid)
			{
				Sim sim = GameObject.GetObject<Sim>(definition.PetGuid);
				sim.InteractionQueue.Add(CreatePetInstance(sim));
			}
			else
			{
				List<Sim> validPetsToCommandForLot = definition.GetValidPetsToCommandForLot(Actor, Target.LotCurrent, Target is IBarnDoor);
				foreach (Sim item in validPetsToCommandForLot)
				{
					item.InteractionQueue.Add(CreatePetInstance(item));
				}
			}
			return true;
		}

		private tSide GetSideOfDoorToRouteTo()
		{
			Definition definition = InteractionDefinition as Definition;
			int[] roomConnections = Target.GetRoomConnections(eRoomDefinition.LightBlocking);
			if (definition.GoOutside)
			{
				if (roomConnections[0] == 0)
				{
					return tSide.Front;
				}
				return tSide.Back;
			}
			if (roomConnections[0] == 0)
			{
				return tSide.Back;
			}
			return tSide.Front;
		}

		private InteractionInstance CreatePetInstance(Sim pet)
		{
			tSide sideOfDoorToRouteTo = GetSideOfDoorToRouteTo();
			InteractionDefinition interactionDefinition = new GoToSideOfDoor.Definition(sideOfDoorToRouteTo);
			GoToSideOfDoor goToSideOfDoor = interactionDefinition.CreateInstance(Target, pet, GetPriority(), Autonomous, CancellableByPlayer) as GoToSideOfDoor;
			goToSideOfDoor.IgnoreDoorLocks = true;
			return goToSideOfDoor;
		}
	}

	private sealed class PetLetThroughDoor : ImmediateInteraction<Sim, CommonDoor>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, CommonDoor, PetLetThroughDoor>
		{
			private const string kLocalizationKey = "Gameplay/Abstracts/Doors/Pets:";

			private ObjectGuid mPetGuid;

			public ObjectGuid PetGuid => mPetGuid;

			private Definition()
			{
			}

			public Definition(ObjectGuid petGuid)
			{
				mPetGuid = petGuid;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:PetLetThroughPath") + Localization.Ellipsis };
			}

			protected override string GetInteractionName(Sim a, CommonDoor target, InteractionObjectPair interaction)
			{
				Sim sim = GameObject.GetObject<Sim>(mPetGuid);
				return Localization.LocalizeString("Gameplay/Abstracts/Doors/Pets:PetLetThrough", sim.SimDescription);
			}

			protected override bool Test(Sim a, CommonDoor target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.IsPet)
				{
					return false;
				}
				Sim sim = GameObject.GetObject<Sim>(mPetGuid);
				if (sim == null)
				{
					return false;
				}
				if (!SharedPetValidityChecks(sim, target is IBarnDoor))
				{
					return false;
				}
				bool bValue = a.FlagIsSet(Sim.SimFlags.IgnoreDoorLocks);
				a.FlagSet(Sim.SimFlags.IgnoreDoorLocks, bValue: true);
				bool flag = target.IsAllowedThrough(a);
				a.FlagSet(Sim.SimFlags.IgnoreDoorLocks, bValue);
				int roomId = sim.GetRoomId(eRoomDefinition.LightBlocking);
				int[] roomConnections = target.GetRoomConnections(eRoomDefinition.LightBlocking);
				if (flag && (roomConnections[0] == roomId || roomConnections[1] == roomId) && roomConnections[0] != roomConnections[1] && a.LotHome == target.LotCurrent)
				{
					return a.LotHome.IsResidentialLot;
				}
				return false;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, CommonDoor target, List<InteractionObjectPair> results)
			{
				List<Sim> validPetsToCommandForLot = GetValidPetsToCommandForLot(actor, target.LotCurrent, target is IBarnDoor);
				foreach (Sim item in validPetsToCommandForLot)
				{
					results.Add(new InteractionObjectPair(new Definition(item.ObjectId), target));
				}
			}

			public List<Sim> GetValidPetsToCommandForLot(Sim actor, Lot lot, bool bAllowHorses)
			{
				List<Sim> list = new List<Sim>();
				foreach (Sim animal in lot.GetAnimals())
				{
					if (SharedPetValidityChecks(animal, bAllowHorses))
					{
						list.Add(animal);
					}
				}
				return list;
			}

			private bool SharedPetValidityChecks(Sim pet, bool bAllowHorses)
			{
				if (!bAllowHorses && pet.IsHorse)
				{
					return false;
				}
				if (pet.Household == null)
				{
					return false;
				}
				return pet.Household.IsActive;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition(ObjectGuid.InvalidObjectGuid);

		protected override bool Run()
		{
			Definition definition = InteractionDefinition as Definition;
			if (definition.PetGuid.IsValid)
			{
				Sim sim = GameObject.GetObject<Sim>(definition.PetGuid);
				sim.InteractionQueue.Add(CreatePetInstance(sim));
				return true;
			}
			return false;
		}

		private tSide GetSideOfDoorToRouteTo(Sim pet)
		{
			_ = InteractionDefinition;
			int roomId = pet.GetRoomId(eRoomDefinition.LightBlocking);
			int[] roomConnections = Target.GetRoomConnections(eRoomDefinition.LightBlocking);
			if (roomConnections[0] != roomId)
			{
				return tSide.Front;
			}
			return tSide.Back;
		}

		private InteractionInstance CreatePetInstance(Sim pet)
		{
			tSide sideOfDoorToRouteTo = GetSideOfDoorToRouteTo(pet);
			InteractionDefinition interactionDefinition = new GoToSideOfDoor.Definition(sideOfDoorToRouteTo);
			GoToSideOfDoor goToSideOfDoor = interactionDefinition.CreateInstance(Target, pet, GetPriority(), Autonomous, CancellableByPlayer) as GoToSideOfDoor;
			goToSideOfDoor.IgnoreDoorLocks = true;
			return goToSideOfDoor;
		}
	}

	public const string kSystemName = "SecretDoor";

	private const uint kCommonDoorLockType = 1168332911u;

	private const uint kVIPGroupIdHash = 261062184u;

	private tLock mLockType = tLock.Anybody;

	private SimDescription mLockOwner;

	private List<ulong> mOwnerList = new List<ulong>();

	private int mOneWayDestinationRoomId = 36863;

	public bool PlayOpenAnimation = true;

	private static InteractionDefinition[] sInteractionDefinitions = new InteractionDefinition[2]
	{
		LockDoor.Singleton,
		SwitchVIPDoor.Singleton
	};

	private static readonly string[] kWorldBuilderDataKeyRemap = new string[4]
	{
		1168332911u.ToString(),
		"LockType",
		261062184u.ToString(),
		"VIPGroupId"
	};

	public tLock LockType => mLockType;

	public SimDescription LockOwner => mLockOwner;

	public List<ulong> OwnerList => mOwnerList;

	public int OneWayRoomDestinationId => mOneWayDestinationRoomId;

	protected abstract bool CanGoThrough { get; }

	protected virtual bool CanBeLocked => true;

	public bool IsLocked => LockType != tLock.Anybody;

	protected virtual bool HasLockedGeostate => false;

	protected virtual string LockingVfxName => string.Empty;

	protected virtual string UnlockingVfxName => "ep1DoorUnlockLock";

	public Vector3 CauseEffectTargetPosition
	{
		get
		{
			Quaternion q = Quaternion.MakeFromForwardVector(ForwardVector);
			BoundingBox boundingBox = BoundingBox;
			return (Quaternion.VRotate(q, boundingBox.min) + Quaternion.VRotate(q, boundingBox.max)) * 0.5f + Position;
		}
	}

	public override bool InUse
	{
		get
		{
			if (mLockType == tLock.VIPRoom && mLockOwner != null)
			{
				return true;
			}
			return base.InUse;
		}
	}

	public override bool IsInPublicResidentialRoom
	{
		get
		{
			int[] roomConnections = GetRoomConnections();
			Lot lotCurrent = LotCurrent;
			int[] array = roomConnections;
			foreach (int roomId in array)
			{
				if (!lotCurrent.IsRoomPublic(roomId))
				{
					return false;
				}
				if (lotCurrent.IsRoomHidden(roomId))
				{
					return false;
				}
			}
			return true;
		}
	}

	public override void OnStartup()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP5) && sInteractionDefinitions.Length == 1)
		{
			sInteractionDefinitions = new InteractionDefinition[3]
			{
				LockDoor.Singleton,
				PetGoToSideOfDoor.Singleton,
				PetLetThroughDoor.Singleton
			};
		}
		base.OnStartup();
	}

	protected override void AddBuildBuyInteractions(List<InteractionDefinition> buildBuyInteractions)
	{
		buildBuyInteractions.Add(LockTombDoor.Singleton);
		buildBuyInteractions.Add(SwitchVIPDoor.Singleton);
		base.AddBuildBuyInteractions(buildBuyInteractions);
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		debugInteractions.Add(LockTombDoor.Singleton);
		base.AddDebugInteractions(debugInteractions);
	}

	public virtual void OnAddTombObjectComponent(ITombObjectComponent tombObjectComponent)
	{
		tombObjectComponent.RegisterBehavior(ActivatedBehavior.Lock, OnLockBehavior);
		tombObjectComponent.RegisterBehavior(ActivatedBehavior.Unlock, OnUnlockBehavior);
		tombObjectComponent.RegisterTrigger(Trigger.WalkThrough);
	}

	public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
	{
		return BuildInteractions(s, base.GetAllInteractionsForActor(s), sInteractionDefinitions);
	}

	public override bool HasAnyInteraction(IActor actor, ref InteractionInstanceParameters parameters)
	{
		if (TestInteractions(actor, ref parameters, sInteractionDefinitions))
		{
			return true;
		}
		return base.HasAnyInteraction(actor, ref parameters);
	}

	public override void OnHandToolDeleted()
	{
		if (mLockType == tLock.VIPRoom && LotCurrent.ResortManager != null)
		{
			LotCurrent.ResortManager.RemoveDoorFromVIPRoom(ObjectId);
		}
		base.OnHandToolDeleted();
	}

	public override void Dispose()
	{
		if (mLockType == tLock.VIPRoom && LotCurrent.ResortManager != null)
		{
			LotCurrent.ResortManager.RemoveDoorFromVIPRoom(ObjectId);
		}
		base.Dispose();
	}

	private bool CanServiceIgnoreLock(ServiceType serviceType)
	{
		if (serviceType != ServiceType.Firefighter && serviceType != ServiceType.GrimReaper && serviceType != ServiceType.Police && serviceType != ServiceType.SocialWorkerChildProtection && serviceType != ServiceType.Burglar)
		{
			return serviceType == ServiceType.Repoman;
		}
		return true;
	}

	public bool IsAllowedThrough(Sim actor)
	{
		int[] roomConnections = GetRoomConnections();
		PortalRestriction portalRestriction = IsAllowedThrough(roomConnections[0], roomConnections[1], actor) | IsAllowedThrough(roomConnections[1], roomConnections[0], actor);
		return (portalRestriction & PortalRestriction.DoorRestriction) != PortalRestriction.DoorRestriction;
	}

	public virtual PortalRestriction IsAllowedThrough(int srcRoomId, int destRoomId, Sim actor)
	{
		Lot lotCurrent = LotCurrent;
		if (lotCurrent.IsRoomHidden(srcRoomId) || lotCurrent.IsRoomHidden(destRoomId))
		{
			return PortalRestriction.DoorRestriction;
		}
		if (actor.Service != null && CanServiceIgnoreLock(actor.Service.ServiceType))
		{
			return PortalRestriction.None;
		}
		if (actor.IsStray && !actor.IsGreetedOnLot(lotCurrent))
		{
			return PortalRestriction.DoorRestriction;
		}
		if (mOneWayDestinationRoomId != 36863 && destRoomId != mOneWayDestinationRoomId)
		{
			return PortalRestriction.DoorRestriction;
		}
		bool flag = this is IBarnDoor;
		if (actor.IsHorse && !flag && ((!(this is GateDouble) && !(this is IElectronicGate)) || !CanLargeAnimalUse))
		{
			return PortalRestriction.DoorRestriction;
		}
		bool flag2 = (flag || actor.IsPet) && LotCurrent.IsFireOnLot();
		if (!actor.FlagIsSet(Sim.SimFlags.IgnoreDoorLocks) && !flag2)
		{
			switch (mLockType)
			{
			case tLock.Anybody:
				return PortalRestriction.None;
			case tLock.Nobody:
				return PortalRestriction.DoorRestriction;
			case tLock.SelectedActor:
				if (actor.SimDescription != mLockOwner)
				{
					return PortalRestriction.DoorRestriction;
				}
				break;
			case tLock.SelectedHousehold:
				if (actor.SimDescription.Household != mLockOwner.Household)
				{
					return PortalRestriction.DoorRestriction;
				}
				break;
			case tLock.VIPRoom:
			{
				if (LotCurrent.CommercialLotSubType != CommercialLotSubType.kEP10_Resort || ResortManager.IsResortWorker(actor) || actor.SimDescription.IsBonehilda)
				{
					break;
				}
				ResortManager resortManager = LotCurrent.ResortManager;
				if (mLockOwner != null)
				{
					if (mLockOwner == actor.SimDescription)
					{
						return PortalRestriction.None;
					}
					if (resortManager != null)
					{
						ResortManager.VIPRoomData vIPRoomData = resortManager.FindVIPRoomDataBySimId(mLockOwner.SimDescriptionId);
						if (vIPRoomData != null && vIPRoomData.IsGuest(actor.SimDescription.SimDescriptionId))
						{
							return PortalRestriction.None;
						}
					}
				}
				if (resortManager.Closed && LotCurrent.IsControllable)
				{
					return PortalRestriction.None;
				}
				return PortalRestriction.DoorRestriction;
			}
			case tLock.Pets:
				if (actor.SimDescription.IsPet)
				{
					return PortalRestriction.DoorRestriction;
				}
				break;
			case tLock.OwnerList:
				if (!mOwnerList.Contains(actor.SimDescription.SimDescriptionId))
				{
					return PortalRestriction.DoorRestriction;
				}
				break;
			}
		}
		return PortalRestriction.None;
	}

	protected virtual void OnLockChanged(tLock previousLockType)
	{
		if (HasLockedGeostate)
		{
			UpdateLockVisualState();
			if (previousLockType != LockType && TombRoomManager.IsObjectInATombRoom(this))
			{
				if (!IsLocked && !string.IsNullOrEmpty(LockingVfxName))
				{
					VisualEffect.FireOneShotEffect(LockingVfxName, this, Slot.FXJoint_0, VisualEffect.TransitionType.SoftTransition);
				}
				else if (IsLocked && !string.IsNullOrEmpty(UnlockingVfxName))
				{
					VisualEffect.FireOneShotEffect(UnlockingVfxName, this, Slot.FXJoint_0, VisualEffect.TransitionType.SoftTransition);
				}
			}
		}
		TombRoomManager.UpdateTombMusic();
		World.DoorLockStateChanged(ObjectId, IsLocked);
		if (mLockType != tLock.OwnerList)
		{
			RemoveHouseholdCallback();
		}
	}

	protected virtual bool OnLockBehavior(Sim sim)
	{
		bool result = mLockType != tLock.Nobody;
		SetLockType(tLock.Nobody);
		return result;
	}

	protected virtual bool OnUnlockBehavior(Sim sim)
	{
		bool result = mLockType != tLock.Anybody;
		SetLockType(tLock.Anybody);
		return result;
	}

	protected void OnPortalRestrictionChanged()
	{
		if (LotCurrent != null)
		{
			LotCurrent.RefreshObjectCacheUsers();
		}
	}

	public void SetLockType(tLock lockType)
	{
		SetLockTypeAndOwner(lockType, null);
	}

	public void SetLockTypeAndOwner(tLock lockType, SimDescription lockOwner)
	{
		SetLockTypeAndOwner(lockType, lockOwner, 36863);
	}

	public void SetLockTypeOwnerList(List<SimDescription> ownerList)
	{
		SetLockType(tLock.OwnerList);
		mOwnerList.Clear();
		foreach (SimDescription owner in ownerList)
		{
			mOwnerList.Add(owner.SimDescriptionId);
		}
		SetHouseholdCallback();
	}

	public void AddToOwnerList(Sim sim)
	{
		mOwnerList.Add(sim.SimDescription.SimDescriptionId);
	}

	public void RemoveFromOwnerList(Sim sim)
	{
		mOwnerList.Remove(sim.SimDescription.SimDescriptionId);
	}

	private void SetHouseholdCallback()
	{
		if (LotCurrent != null && LotCurrent.Household != null)
		{
			LotCurrent.Household.HouseholdSimsChanged -= HouseholdSimChanged;
			LotCurrent.Household.HouseholdSimsChanged += HouseholdSimChanged;
		}
	}

	private void RemoveHouseholdCallback()
	{
		if (LotCurrent != null && LotCurrent.Household != null)
		{
			LotCurrent.Household.HouseholdSimsChanged -= HouseholdSimChanged;
		}
	}

	private void HouseholdSimChanged(HouseholdEvent householdEvent, IActor member, Household oldHousehold)
	{
		if (member != null && householdEvent == HouseholdEvent.kSimRemoved)
		{
			mOwnerList.Remove(member.SimDescription.SimDescriptionId);
		}
	}

	public void SetLockTypeAndOwner(tLock lockType, SimDescription lockOwner, int oneWayDestinationRoomId)
	{
		tLock previousLockType = mLockType;
		mLockType = lockType;
		mLockOwner = lockOwner;
		mOneWayDestinationRoomId = oneWayDestinationRoomId;
		OnPortalRestrictionChanged();
		OnLockChanged(previousLockType);
	}

	private void UpdateLockVisualState()
	{
		if (HasLockedGeostate)
		{
			if (LockType == tLock.Nobody && TombRoomManager.IsObjectInATombRoom(this))
			{
				SetGeometryState("locked");
			}
			else
			{
				SetGeometryState("unlocked");
			}
		}
	}

	public abstract bool GetSideOfDoorInRoom(int roomId, out tSide side);

	public abstract List<Slot> GetRoutingSlotsOnSide(tSide side);

	public bool RouteThroughDoor(Sim actor)
	{
		return actor.DoRoute(GetRouteThroughDoor(actor));
	}

	public virtual Route GetRouteThroughDoor(Sim actor)
	{
		Route route = actor.CreateRoute();
		route.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
		foreach (Slot item in GetRoutingSlotsOnSide(tSide.Front))
		{
			PointDestination pointDestination = new PointDestination();
			pointDestination.mPoint = GetPositionOfSlot(item) + GetForwardOfSlot(item) * -0.2f;
			route.AddDestination(pointDestination);
		}
		route.SetPreferredPortal(ObjectId);
		route.Plan();
		Route route2 = actor.CreateRoute();
		foreach (Slot item2 in GetRoutingSlotsOnSide(tSide.Back))
		{
			PointDestination pointDestination2 = new PointDestination();
			pointDestination2.mPoint = GetPositionOfSlot(item2) + GetForwardOfSlot(item2) * -0.2f;
			route2.AddDestination(pointDestination2);
		}
		route2.SetPreferredPortal(ObjectId);
		route2.Plan();
		Route route3 = route2;
		Vector3 mConeVector = -ForwardVector;
		if (route.GetDistanceRemaining() > route2.GetDistanceRemaining())
		{
			mConeVector = ForwardVector;
			route3 = route;
		}
		route3.CanPlayReactionsAtEndOfRoute = true;
		Route route4 = actor.CreateRoute();
		RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
		RadialRangeDestination radialRangeDestination2 = new RadialRangeDestination();
		radialRangeDestination2.mCenterPoint = (radialRangeDestination.mCenterPoint = route3.GetDestPoint());
		radialRangeDestination2.mConeVector = (radialRangeDestination.mConeVector = mConeVector);
		radialRangeDestination2.mfMinRadius = (radialRangeDestination.mfMinRadius = 0.7f);
		radialRangeDestination2.mfMaxRadius = (radialRangeDestination.mfMaxRadius = 1f);
		radialRangeDestination2.mfPreferredRadius = (radialRangeDestination.mfPreferredRadius = 1f);
		radialRangeDestination2.mfPreferredSpacing = (radialRangeDestination.mfPreferredSpacing = 0.2f);
		radialRangeDestination.mfConeAngle = (float)Math.PI;
		radialRangeDestination.Weight = 1f;
		radialRangeDestination2.mfConeAngle = (float)Math.PI / 8f;
		radialRangeDestination2.Weight = 100f;
		route4.CanPlayReactionsAtEndOfRoute = true;
		route4.AddDestination(radialRangeDestination2);
		route4.AddDestination(radialRangeDestination);
		route4.SetValidRooms(LotCurrent.LotId, GetRoomConnections());
		route4.SetPreferredPortal(ObjectId);
		if (route4.Plan().Succeeded())
		{
			return route4;
		}
		return route3;
	}

	public bool RouteSimToSlotWithoutPassingThroughDoor(Sim actor, Slot slot)
	{
		Route route = actor.CreateRoute();
		tLock lockType = LockType;
		SetLockType(tLock.Pets);
		route.PlanToSlot(this, slot);
		SetLockType(lockType);
		return actor.DoRoute(route);
	}

	public bool RouteSimAwayFromDoor(Sim actor)
	{
		Route r = actor.CreateRoute();
		return RouteSimAwayFromDoor(actor, r);
	}

	public bool RouteSimAwayFromDoor(Sim actor, Route r)
	{
		r.PlanToPointRadius(Position, 2f, RouteOrientationPreference.NoPreference, LotCurrent.LotId, null);
		return actor.DoRoute(r);
	}

	protected virtual void OnWalkedThrough(Sim actor)
	{
		TombObjectComponent.ActivateTrigger(Trigger.WalkThrough, actor);
	}

	public virtual bool IsVisibleInTombRoom()
	{
		if (LotCurrent != null && LotCurrent.TombRoomManager != null && LotCurrent.TombRoomManager.DoesObjectConnectAFoggedRoomToAnUnfoggedRoom(this, allowHiddenRooms: true))
		{
			return true;
		}
		return IsLocked;
	}

	public abstract Vector3[] GetPortalOpenings();

	public virtual void LoadWorldBuilderData()
	{
		SetLockType(WorldBuilderData.Get("SecretDoor", ObjectId, "LockType", tLock.Anybody));
		if (LockType != tLock.VIPRoom)
		{
			return;
		}
		Lot lotCurrent = LotCurrent;
		if (lotCurrent != null && lotCurrent.CommercialLotSubType == CommercialLotSubType.kEP10_Resort)
		{
			ResortManager resortManager = lotCurrent.ResortManager;
			if (resortManager == null)
			{
				resortManager = (lotCurrent.ResortManager = new ResortManager(lotCurrent));
			}
			ulong num = WorldBuilderData.Get("SecretDoor", ObjectId, "VIPGroupId", 0uL);
			if (num == 0)
			{
				SetLockType(tLock.Anybody);
				return;
			}
			resortManager.FindVIPRoomData(num, createIfNotFound: true);
			resortManager.AddDoorToVIPRoom(ObjectId, num);
		}
	}

	public virtual void SaveWorldBuilderData()
	{
		WorldBuilderData.SetKeyRemap(kWorldBuilderDataKeyRemap);
		WorldBuilderData.Set("SecretDoor", ObjectId, "LockType", LockType, tLock.Anybody);
		if (LockType == tLock.VIPRoom)
		{
			ResortManager resortManager = LotCurrent.ResortManager;
			if (resortManager != null)
			{
				ulong vIPIdContiansDoor = resortManager.GetVIPIdContiansDoor(ObjectId);
				WorldBuilderData.Set("SecretDoor", ObjectId, "VIPGroupId", vIPIdContiansDoor, 0uL);
			}
		}
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadUint32(1168332911u, out var value, 3u);
		if (Enum.IsDefined(typeof(tLock), value))
		{
			mLockType = (tLock)value;
		}
		UpdateLockVisualState();
		return result;
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		if (mLockType == tLock.Anybody || mLockType == tLock.Nobody || mLockType == tLock.VIPRoom)
		{
			writer.WriteUint32(1168332911u, (uint)mLockType);
		}
		return result;
	}
}
