using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Misc;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Core
{
	public class Mailbox : GameObject, IMailbox, ICanNotAddToFamilyInventory, ICannotBeDestroyedByMeteor, ICannotBeEyedropperPicked, IFairyBoobyTrap, IBoobyTrapExtended, IBoobyTrap, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public class GetMailInteractionApartmentUnitData
		{
			public string mText;

			public string[] mPath;

			public bool mIsVirtual;

			public GetMailInteractionApartmentUnitData(string text, string[] path, bool isVirtual)
			{
				mText = text;
				mPath = path;
				mIsVirtual = isVirtual;
			}
		}

		internal sealed class GetMail : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, GetMail>
			{
				private GetMailInteractionApartmentUnitData mUnitData;

				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate1;

				public Definition()
				{
				}

				public Definition(GetMailInteractionApartmentUnitData data)
				{
					mUnitData = data;
				}

				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return mUnitData.mText;
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.LotHome == target.mLotCurrent)
					{
						if (!target.FlagUp)
						{
							return false;
						}
						if (mUnitData.mIsVirtual)
						{
							greyedOutTooltipCallback = () => LocalizeString("WrongUnitGreyedOutTooltip");
							return false;
						}
						return true;
					}
					return false;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Mailbox target, List<InteractionObjectPair> results)
				{
					foreach (GetMailInteractionApartmentUnitData unitDatum in target.GetUnitData())
					{
						results.Add(new InteractionObjectPair(new Definition(unitDatum), target));
					}
				}

				public override string[] GetPath(bool isFemale)
				{
					return mUnitData.mPath;
				}
			}

			private sealed class FakeGetMailDefinition : InteractionDefinition<Sim, Mailbox, GetMail>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return LocalizeString("GetBills");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			private GameObject mObjectInHand;

			public static readonly InteractionDefinition Singleton = new Definition();

			public static readonly InteractionDefinition FakeSingleton = new FakeGetMailDefinition();

			protected override bool Run()
			{
				MailboxDoor doorOfSim = Target.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(Target, doorOfSim.Slot))
				{
					bool result = false;
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "mailbox");
					SetActor("wallMailboxes", Target);
					SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
					doorOfSim.SetAnimParams(mCurrentStateMachine);
					string instanceName = ((Target.Inventory.AmountIn<Bill>() > 0) ? "Bill" : "Package");
					mObjectInHand = GlobalFunctions.CreateObjectOutOfWorld(instanceName, "Sims3.Gameplay.Core.Null", null) as GameObject;
					SetActor("bills", mObjectInHand);
					bool flagUp = Target.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
					if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription) && Target.TriggerTrap(Actor))
					{
						EnterState("x", "Get Mail");
					}
					else
					{
						AnimateSim("Get Mail");
						result = Target.GrabMail(Actor);
						doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
						AnimateSim("Put Flag Down");
					}
					RemoveActor("bills");
					mObjectInHand.Destroy();
					mObjectInHand = null;
					AnimateSim("Exit");
					StandardExit();
					return result;
				}
				return false;
			}

			public override void Cleanup()
			{
				base.Cleanup();
				if (mObjectInHand != null)
				{
					mObjectInHand.Destroy();
					mObjectInHand = null;
				}
			}
		}

		public sealed class PutMail : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, PutMail>
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (a.Service != null && a.Service.ServiceType == ServiceType.MailCarrier)
					{
						return target.HasInvisibleMail;
					}
					return false;
				}
			}

			public bool AngryMailmanDay;

			private IGameObject mProp;

			private Bill mBillToSnapToGround;

			private IGameObject mBillToSnapToGroundPlaceholder;

			public static readonly InteractionDefinition Singleton = new Definition();

			[Tunable]
			[TunableComment("Broadcaster for making dogs chase after the mailman.")]
			private static ReactionBroadcasterParams kDogChaseReactionBroadcasterParams = new ReactionBroadcasterParams();

			[Tunable]
			[TunableComment("The base chance of a non-friendly dog chasing the mailman.")]
			private static float kDogChaseChanceBase = 0.1f;

			[TunableComment("If the dog is aggresive, this amount is added to the base chance.")]
			[Tunable]
			private static float kDogChaseChanceAggressiveBonus = 0.15f;

			private ReactionBroadcaster mDogChaseBroadcaster;

			private bool mFoundDogChaser;

			protected override bool Run()
			{
				mDogChaseBroadcaster = new ReactionBroadcaster(Actor, kDogChaseReactionBroadcasterParams, OnEnterDogChaseBroadcaster);
				bool result = true;
				Target.PutMailPreTasks();
				bool flag = Target.InvisibleListHasAtLeastOneBill();
				bool flag2 = AngryMailmanDay && Target.InvisibleListHasOneBill();
				MailboxDoor[] doors = Target.GetDoors();
				foreach (MailboxDoor mailboxDoor in doors)
				{
					if (!mailboxDoor.IsDeliverable)
					{
						continue;
					}
					bool flag3 = false;
					if (StandardEntryCalled)
					{
						flag3 = Actor.RouteToSlot(Target, mailboxDoor.Slot);
					}
					else
					{
						flag3 = Actor.RouteToSlotAndCheckInUse(Target, mailboxDoor.Slot);
						StandardEntry();
					}
					if (flag3)
					{
						EnterStateMachine("mailbox", "Enter", "x");
						SetActor("wallMailboxes", Target);
						SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
						mailboxDoor.SetAnimParams(mCurrentStateMachine);
						SetActor("mailbox", Target);
						bool flag4 = flag2;
						if (!flag4)
						{
							flag4 = (mailboxDoor.IsVirtual ? RandomUtil.CoinFlip() : flag);
						}
						string instanceName = (flag4 ? "Bill" : "Package");
						mProp = GlobalFunctions.CreateObjectOutOfWorld(instanceName, "Sims3.Gameplay.Core.Null", null);
						SetActor("bills", mProp);
						bool flagUp = Target.FlagUp;
						SetParameter("IsFlagAlreadyUp", flagUp);
						bool flag5 = true;
						if (flag2)
						{
							flag5 = !RageOfTheMailman();
						}
						if (flag5)
						{
							mailboxDoor.SetProductVersionForDoorAnim(mCurrentStateMachine);
							AnimateSim("Put Mail s1");
							mailboxDoor.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
							AnimateSim("Put Mail");
							DestroyProp();
							if (!mailboxDoor.IsVirtual)
							{
								Target.TransferToVisibleMail();
							}
						}
						AnimateSim("Exit");
						if (!flag5)
						{
							break;
						}
						continue;
					}
					if (!GlobalFunctions.ObjectsWithinRadiusOfEachOther(Actor, Target, 5f))
					{
						Actor.RouteToObjectRadius(Target, 5f);
					}
					Actor.ShowTNSIfSelectable(LocalizeString("CantReachMailbox"), StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid);
					ThoughtBalloonManager.BalloonData bd = new ThoughtBalloonManager.BalloonData(Target.GetThoughtBalloonThumbnailKey());
					Actor.ThoughtBalloonManager.ShowBalloon(bd);
					result = false;
					break;
				}
				Target.TransferToVisibleMail();
				if (flag)
				{
					Tutorialette.TriggerLesson(Lessons.PayingBills, null);
				}
				if (StandardEntryCalled)
				{
					StandardExit();
				}
				return result;
			}

			public override void Cleanup()
			{
				if (mDogChaseBroadcaster != null)
				{
					mDogChaseBroadcaster.Dispose();
				}
				DestroyProp();
				DestroyPlaceholder();
				base.Cleanup();
			}

			private void OnEnterDogChaseBroadcaster(Sim s, ReactionBroadcaster rb)
			{
				if (mFoundDogChaser || s.TraitManager.HasElement(TraitNames.FriendlyPet))
				{
					return;
				}
				float num = kDogChaseChanceBase;
				if (s.TraitManager.HasElement(TraitNames.AggressivePet))
				{
					num += kDogChaseChanceAggressiveBonus;
				}
				if (!RandomUtil.RandomChance01(num))
				{
					return;
				}
				Sim sim = rb.BroadcastingObject as Sim;
				if (sim != null)
				{
					IMailCarrier mailCarrier = sim.Service as IMailCarrier;
					if (mailCarrier != null)
					{
						mailCarrier.DogChaser = s;
						mFoundDogChaser = true;
					}
				}
			}

			private void DestroyProp()
			{
				if (mProp != null)
				{
					mProp.Destroy();
					mProp = null;
				}
			}

			private void DestroyPlaceholder()
			{
				if (mBillToSnapToGroundPlaceholder != null)
				{
					mBillToSnapToGroundPlaceholder.Destroy();
					mBillToSnapToGroundPlaceholder = null;
				}
			}

			private bool RageOfTheMailman()
			{
				foreach (IGameObject mInvisibleObject in Target.mInvisibleObjectList)
				{
					mBillToSnapToGround = mInvisibleObject as Bill;
					if (mBillToSnapToGround != null)
					{
						break;
					}
				}
				if (mBillToSnapToGround == null)
				{
					return false;
				}
				mBillToSnapToGroundPlaceholder = GlobalFunctions.CreateJigFromObject(mBillToSnapToGround);
				World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(Target.Position);
				fglParams.BooleanConstraints |= FindGoodLocationBooleans.StayInRoom;
				if (!GlobalFunctions.PlaceAtGoodLocation(mBillToSnapToGroundPlaceholder, fglParams, false))
				{
					return false;
				}
				mBillToSnapToGroundPlaceholder.AddToWorld();
				if (!Actor.RouteToObjectRadius(mBillToSnapToGroundPlaceholder, 1f))
				{
					return false;
				}
				AddOneShotScriptEventHandler(101u, SnapBillToGround);
				AnimateSim("Throw Mail");
				switch (RandomUtil.GetInt(0, 2))
				{
				default:
				{
					TrashcanOutside[] objects2 = Queries.GetObjects<TrashcanOutside>(Target.Position, kRadiusAroundMailboxToKickTrashCan);
					if (objects2.Length > 0)
					{
						InteractionInstance entry = TrashcanOutside.KnockOver.Singleton.CreateInstance(objects2[0], Actor, Actor.InheritedPriority(), Autonomous, false);
						Actor.InteractionQueue.Add(entry);
					}
					break;
				}
				case 1:
				{
					IAmGnome[] objects3 = Queries.GetObjects<IAmGnome>(Target.Position, kRadiusAroundMailboxToKickGnomes);
					for (int j = 0; j < objects3.Length; j++)
					{
						objects3[j].KickOverGnome(Actor);
					}
					break;
				}
				case 2:
				{
					IAmFlamingo[] objects = Queries.GetObjects<IAmFlamingo>(Target.Position, kRadiusAroundMailboxToKickFlamingos);
					for (int i = 0; i < objects.Length; i++)
					{
						objects[i].KickOverFlamingo(Actor);
					}
					break;
				}
				}
				return true;
			}

			private void SnapBillToGround(StateMachineClient smc, IEvent evt)
			{
				Target.mInvisibleObjectList.Remove(mBillToSnapToGround);
				mBillToSnapToGround.SetPosition(mBillToSnapToGroundPlaceholder.Position);
				mBillToSnapToGround.AddToWorld();
				mBillToSnapToGround.SetAlarmOnNewBill();
				DestroyPlaceholder();
				DestroyProp();
			}
		}

		private sealed class DonateToCharity : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, DonateToCharity>
			{
				public string MenuText = string.Empty;

				public string[] MenuPath;

				public string CharityName = string.Empty;

				public int Simoleons;

				public int MoodStrength;

				public Definition()
				{
				}

				public Definition(string menuText, string[] menuPath, string charityName, int simoleons, int moodStrength)
				{
					MenuText = menuText;
					MenuPath = menuPath;
					CharityName = charityName;
					MoodStrength = moodStrength;
					Simoleons = simoleons;
				}

				public override string[] GetPath(bool isFemale)
				{
					return MenuPath;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Mailbox target, List<InteractionObjectPair> results)
				{
					int familyFunds = actor.FamilyFunds;
					if (familyFunds < kLowSimoleonsToDonate)
					{
						return;
					}
					string name = ((!actor.HasTrait(TraitNames.Good)) ? "EvilInteractionName" : "InteractionName");
					string[] charityName = Charity.GetCharityName(actor);
					string[] array = charityName;
					foreach (string entryKey in array)
					{
						string text = Localization.LocalizeString(actor.IsFemale, entryKey);
						if (familyFunds > kHighSimoleonsToDonate)
						{
							results.Add(new InteractionObjectPair(new Definition(LocalizeString("DonationAmount", kHighSimoleonsToDonate), new string[1] { LocalizeString(name, text) }, text, kHighSimoleonsToDonate, kHighCharitableBuffMood), iop.Target));
						}
						if (familyFunds > kMediumSimoleonsToDonate)
						{
							results.Add(new InteractionObjectPair(new Definition(LocalizeString("DonationAmount", kMediumSimoleonsToDonate), new string[1] { LocalizeString(name, text) }, text, kMediumSimoleonsToDonate, kMediumCharitableBuffMood), iop.Target));
						}
						if (familyFunds > kLowSimoleonsToDonate)
						{
							results.Add(new InteractionObjectPair(new Definition(LocalizeString("DonationAmount", kLowSimoleonsToDonate), new string[1] { LocalizeString(name, text) }, text, kLowSimoleonsToDonate, kLowCharitableBuffMood), iop.Target));
						}
					}
				}

				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					if (string.IsNullOrEmpty(MenuText))
					{
						return LocalizeString("DefaultInteractionName");
					}
					return MenuText;
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if ((a.TraitManager.HasElement(TraitNames.Good) || a.HasTrait(TraitNames.Evil)) && (int)SimClock.ElapsedTime(TimeUnit.Days) > a.DonatedToCharityTime)
					{
						return a.FamilyFunds > kLowSimoleonsToDonate;
					}
					return false;
				}
			}

			private const string sLocalizationKey = "Gameplay/Core/Mailbox/DonateToCharity";

			[TunableComment("Range: Simoleons.  Description:  Tunable amount to donate to charity.  There are three total options.")]
			[Tunable]
			private static int kLowSimoleonsToDonate = 100;

			[Tunable]
			[TunableComment("Range: Positive integers.  Description:  Mood benefit for a low donation.")]
			private static int kLowCharitableBuffMood = 10;

			[TunableComment("Range: Simoleons.  Description:  Tunable amount to donate to charity.  There are three total options.")]
			[Tunable]
			private static int kMediumSimoleonsToDonate = 250;

			[Tunable]
			[TunableComment("Range: Positive integers.  Description:  Mood benefit for a medium donation.")]
			private static int kMediumCharitableBuffMood = 20;

			[TunableComment("Range: Simoleons.  Description:  Tunable amount to donate to charity.  There are three total options.")]
			[Tunable]
			private static int kHighSimoleonsToDonate = 500;

			[Tunable]
			[TunableComment("Range: Positive integers.  Description:  Mood benefit for a high donation.")]
			private static int kHighCharitableBuffMood = 30;

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Core/Mailbox/DonateToCharity:" + name, parameters);
			}

			public override string GetInteractionName()
			{
				Definition definition = InteractionDefinition as Definition;
				return LocalizeString("InteractionInstanceName", definition.CharityName);
			}

			protected override bool Run()
			{
				MailboxDoor mailboxDoor = Target.GetDoorOfSim(Actor) ?? Target.GetAnyDoor();
				if (mailboxDoor != null && Actor.RouteToSlotAndCheckInUse(Target, mailboxDoor.Slot) && !Actor.HasExitReason(ExitReason.Canceled))
				{
					int simoleons = (InteractionDefinition as Definition).Simoleons;
					if (simoleons > Actor.FamilyFunds)
					{
						Actor.AddExitReason(ExitReason.CanceledByScript);
						return false;
					}
					bool flag = true;
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "mailbox");
					SetActor("wallMailboxes", Target);
					SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
					mailboxDoor.SetAnimParams(mCurrentStateMachine);
					bool flagUp = Target.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					BeginCommodityUpdates();
					if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription) && Target.TriggerTrap(Actor))
					{
						flag = false;
					}
					else
					{
						mailboxDoor.SetProductVersionForDoorAnim(mCurrentStateMachine);
						AnimateSim("Put Mail s1");
						mailboxDoor.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
						AnimateSim("Put Mail");
						if (simoleons > Actor.FamilyFunds)
						{
							Actor.UnpaidBills += simoleons;
							string titleText = LocalizeString("NotEnoughMoneyUnpaidBills", Actor);
							StyledNotification.Format format = new StyledNotification.Format(titleText, Target.ObjectId, Actor.ObjectId, StyledNotification.NotificationStyle.kGameMessageNegative);
							StyledNotification.Show(format);
							flag = false;
						}
						else
						{
							Actor.ModifyFunds(-simoleons);
						}
						if (Actor.HasTrait(TraitNames.Good))
						{
							EventTracker.SendEvent(new IncrementalEvent(EventTypeId.kDonatedToCharity, Actor, null, simoleons));
							Actor.BuffManager.AddElement(BuffNames.Charitable, (InteractionDefinition as Definition).MoodStrength, Origin.FromCharity);
						}
						else if (Actor.HasTrait(TraitNames.Evil))
						{
							EventTracker.SendEvent(new IncrementalEvent(EventTypeId.kDonatedToUndermineCharity, Actor, null, simoleons));
							Actor.BuffManager.AddElement(BuffNames.FiendishlyDelighted, (InteractionDefinition as Definition).MoodStrength, Origin.FromEvilCharity);
							Actor.PlayReaction(ReactionTypes.EvilLaugh, ReactionSpeed.AfterInteraction);
						}
						Actor.DonatedToCharityTime = (int)SimClock.ElapsedTime(TimeUnit.Days);
						Audio.StartSound("ui_object_buy");
					}
					EndCommodityUpdates(flag);
					AnimateSim("Exit");
					StandardExit();
					return flag;
				}
				return false;
			}
		}

		private sealed class PayAllBills : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, PayAllBills>
			{
				[Persistable]
				private class GreyedOutTooltipHelper
				{
					private Sim mBillPossessor;

					private GreyedOutTooltipHelper()
					{
					}

					public GreyedOutTooltipHelper(Sim billPossessor)
					{
						mBillPossessor = billPossessor;
					}

					public string OneOtherSimHoldsBills()
					{
						return Localization.LocalizeString(mBillPossessor.IsFemale, "Gameplay/Core/Bill:OneOtherSimHoldsBills", mBillPossessor);
					}
				}

				private uint mTotalDueAmount;

				private List<Bill> mAllBills = new List<Bill>();

				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					string text = ((mAllBills.Count > 1) ? LocalizeString("PayAllBills") : LocalizeString("PayBill"));
					return LocalizeString("PayBillText", text, mTotalDueAmount);
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (Household.RoommateManager.IsNPCRoommate(a))
					{
						return false;
					}
					if (a.LotHome == target.mLotCurrent)
					{
						mAllBills = new List<Bill>();
						List<Bill> allBillsInMailboxes = new List<Bill>();
						List<Bill> list = new List<Bill>();
						mTotalDueAmount = Bill.GetTotalAmountForAllBillsInHousehold(a, mAllBills, allBillsInMailboxes, list);
						if (mAllBills.Count > 0 && mTotalDueAmount != 0)
						{
							bool flag = true;
							List<Sim> list2 = new List<Sim>();
							if (mAllBills.Count == list.Count)
							{
								flag = false;
								foreach (Sim sim in a.Household.Sims)
								{
									if (SimInventoryContainsBill(sim, list))
									{
										list2.Add(sim);
									}
								}
							}
							if (flag || list2.Contains(a))
							{
								if (a.FamilyFunds >= mTotalDueAmount)
								{
									return true;
								}
								greyedOutTooltipCallback = InsufficientFunds;
							}
							else if (list2.Count == 1)
							{
								GreyedOutTooltipHelper greyedOutTooltipHelper = new GreyedOutTooltipHelper(list2[0]);
								greyedOutTooltipCallback = greyedOutTooltipHelper.OneOtherSimHoldsBills;
							}
							else
							{
								greyedOutTooltipCallback = MoreThanOneOtherSimHoldsBills;
							}
						}
					}
					return false;
				}

				private bool SimInventoryContainsBill(Sim actor, List<Bill> bills)
				{
					foreach (Bill bill in bills)
					{
						if (actor.Inventory.Contains(bill))
						{
							return true;
						}
					}
					return false;
				}

				private string InsufficientFunds()
				{
					return Localization.LocalizeString("Gameplay/Core/Bill:InsufficientFamilyFundsToPayAllBills");
				}

				private string MoreThanOneOtherSimHoldsBills()
				{
					return Localization.LocalizeString("Gameplay/Core/Bill:MoreThanOneOtherSimHoldsBills");
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private IGameObject mTemporaryBillProp;

			private bool PayAllBillsUsingBillInInventory(List<Bill> allBills, int totalOfAllBills, bool bBillPickedFromInventory)
			{
				Bill bill = Actor.Inventory.Find<Bill>();
				if (bill != null && CarrySystem.PickUpFromSimInventory(Actor, bill))
				{
					if (Actor.RouteToSlotAndCheckInUse(Target, Target.GetRoutingSlotOfSim(Actor)))
					{
						return PayBillsAnimationAndFundsUpdate(allBills, totalOfAllBills, bill);
					}
					bill.PutBillAway(Actor, bBillPickedFromInventory);
				}
				return false;
			}

			private bool PayAllBillsUsingBillLyingOnLot(List<Bill> billsLyingInLot, List<Bill> allBills, int totalOfAllBills, bool bBillPickedFromInventory)
			{
				float num = float.MaxValue;
				Bill bill = billsLyingInLot[0];
				foreach (Bill item in billsLyingInLot)
				{
					float distanceToObject = Actor.GetDistanceToObject(item);
					if (distanceToObject < num)
					{
						num = distanceToObject;
						bill = item;
					}
				}
				if (CarrySystem.PickUp(Actor, bill))
				{
					Mailbox mailbox = null;
					if (RouteToMailboxOnHomeLot(Actor, ref mailbox))
					{
						return PayBillsAnimationAndFundsUpdate(allBills, totalOfAllBills, bill);
					}
					bill.PutBillAway(Actor, bBillPickedFromInventory);
				}
				return false;
			}

			private bool PayAllBillsUsingBillInMailbox(List<Bill> allBills, int totalOfAllBills)
			{
				return PayBillsAnimationAndFundsUpdate(allBills, totalOfAllBills, null);
			}

			private bool PayBillsAnimationAndFundsUpdate(List<Bill> allBills, int totalOfAllBills, Bill theCarriedBill)
			{
				if (Actor.HasExitReason(ExitReason.Canceled))
				{
					if (theCarriedBill != null)
					{
						theCarriedBill.PutBillAway(Actor, false);
					}
					return false;
				}
				bool flag = false;
				if (theCarriedBill != null)
				{
					CarrySystem.ExitAndKeepHolding(Actor);
					flag = true;
				}
				MailboxDoor doorOfSim = Target.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(Target, doorOfSim.Slot))
				{
					bool flag2 = true;
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "mailbox");
					SetActor("wallMailboxes", Target);
					SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
					doorOfSim.SetAnimParams(mCurrentStateMachine);
					bool flagUp = Target.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					if (theCarriedBill == null)
					{
						mTemporaryBillProp = GlobalFunctions.CreateObjectOutOfWorld("Bill", "Sims3.Gameplay.Core.Null", null);
					}
					SetActor("bills", (theCarriedBill != null) ? theCarriedBill : mTemporaryBillProp);
					SetParameter("IsBillInHand", flag);
					bool flag3 = false;
					if (theCarriedBill == null)
					{
						flag3 = Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription);
					}
					if (flag3 && Target.TriggerTrap(Actor))
					{
						StandardExit();
						return false;
					}
					if (!flag)
					{
						doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
						AnimateSim("Pay Bills s1");
						doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
						AnimateSim("Pay Bills s2");
					}
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s3");
					doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s4");
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills");
					foreach (Bill allBill in allBills)
					{
						if (allBill.InUse && allBill != theCarriedBill)
						{
							continue;
						}
						if (allBill.Amount > Actor.FamilyFunds)
						{
							if (theCarriedBill != null && !theCarriedBill.HasBeenDestroyed && flag)
							{
								theCarriedBill.GetRidOfBillInHand(Actor, flag);
							}
							AnimateSim("Exit");
							StandardExit();
							return false;
						}
						Actor.ModifyFunds((int)(0 - allBill.Amount));
						bool playEffect = theCarriedBill != null && allBill != theCarriedBill;
						allBill.DestroyBill(playEffect);
					}
					if (mTemporaryBillProp != null)
					{
						mTemporaryBillProp.Destroy();
						mTemporaryBillProp = null;
					}
					if (flagUp && !Target.FlagUp && flag2)
					{
						AnimateSim("Put Flag Down");
					}
					AnimateSim("Exit");
					StandardExit();
					return flag2;
				}
				return false;
			}

			protected override bool Run()
			{
				bool result = false;
				List<Bill> list = new List<Bill>();
				List<Bill> list2 = new List<Bill>();
				int totalAmountForAllBillsInHousehold = (int)Bill.GetTotalAmountForAllBillsInHousehold(Actor, list, list2);
				if (totalAmountForAllBillsInHousehold <= Actor.FamilyFunds)
				{
					if (list2.Count > 0)
					{
						if (Actor.RouteToSlotAndCheckInUse(Target, Target.GetRoutingSlotOfSim(Actor)))
						{
							list.Clear();
							list2.Clear();
							totalAmountForAllBillsInHousehold = (int)Bill.GetTotalAmountForAllBillsInHousehold(Actor, list, list2);
							if (totalAmountForAllBillsInHousehold > 0)
							{
								result = PayAllBillsUsingBillInMailbox(list, totalAmountForAllBillsInHousehold);
							}
						}
					}
					else
					{
						List<Bill> list3 = new List<Bill>(Actor.LotHome.GetObjects<Bill>());
						result = ((list3.Count <= 0) ? PayAllBillsUsingBillInInventory(list, totalAmountForAllBillsInHousehold, true) : PayAllBillsUsingBillLyingOnLot(list3, list, totalAmountForAllBillsInHousehold, false));
					}
				}
				return result;
			}

			public override void Cleanup()
			{
				if (mTemporaryBillProp != null)
				{
					mTemporaryBillProp.Destroy();
					mTemporaryBillProp = null;
				}
				base.Cleanup();
			}
		}

		private sealed class OrderOmniPlantSeeds : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, OrderOmniPlantSeeds>
			{
				private string OrderPending()
				{
					return LocalizeString("OrderPending");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
					{
						return false;
					}
					if (a.OpportunityManager == null)
					{
						return false;
					}
					if (a.OpportunityManager.HasCompletedOpportunity(OmniPlant.OrderOmniSeedsFromMailboxPrerequisite))
					{
						foreach (IGameObject mInvisibleObject in target.mInvisibleObjectList)
						{
							if (mInvisibleObject is OmniPlantSeed)
							{
								greyedOutTooltipCallback = OrderPending;
								return false;
							}
						}
						return true;
					}
					return false;
				}
			}

			private const string sLocalizationKey = "Gameplay/Core/Mailbox/OrderOmniPlantSeeds";

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Core/Mailbox/OrderOmniPlantSeeds:" + name, parameters);
			}

			protected override bool Run()
			{
				MailboxDoor doorOfSim = Target.GetDoorOfSim(Actor);
				if (doorOfSim == null || !Actor.RouteToSlotAndCheckInUse(Target, doorOfSim.Slot))
				{
					return false;
				}
				if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription) && Target.TriggerTrap(Actor))
				{
					return false;
				}
				StandardEntry();
				PlantableNonIngredientData seedDataForName = PlantableNonIngredientData.GetSeedDataForName("Omni Plant");
				if (seedDataForName == null)
				{
					StandardExit();
					return false;
				}
				bool flag = false;
				for (int i = 0; i < OmniPlant.NumOmniSeedsPerMailboxOrder; i++)
				{
					IGameObject gameObject = PlantableNonIngredient.Create(seedDataForName, Quality.Neutral, true, PlayerDisclosure.Exposed);
					if (Target.AddMail(gameObject, false))
					{
						flag = true;
						continue;
					}
					gameObject.Destroy();
					break;
				}
				if (!flag)
				{
					StandardExit();
					return false;
				}
				EnterStateMachine("mailbox", "Enter", "x", "mailbox");
				SetActor("wallMailboxes", Target);
				SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
				doorOfSim.SetAnimParams(mCurrentStateMachine);
				bool flagUp = Target.FlagUp;
				SetParameter("IsFlagAlreadyUp", flagUp);
				doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
				AnimateSim("Put Mail s1");
				doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
				AnimateSim("Put Mail");
				AnimateSim("Exit");
				StandardExit();
				return true;
			}
		}

		private sealed class ReturnStolenItem : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, ReturnStolenItem>
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					List<GameObject> list = a.Inventory.FindAll<GameObject>(true);
					foreach (GameObject item in list)
					{
						if (item.Thief == a)
						{
							return true;
						}
					}
					List<GameObject> list2 = a.Household.SharedFamilyInventory.Inventory.FindAll<GameObject>(true);
					foreach (GameObject item2 in list2)
					{
						if (item2.Thief == a)
						{
							return true;
						}
					}
					return false;
				}

				public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
				{
					NumSelectableRows = 1;
					headers = new List<ObjectPicker.HeaderInfo>();
					listObjs = new List<ObjectPicker.TabInfo>();
					headers.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:ObjectName", "Ui/Tooltip/ObjectPicker:Name", 250));
					List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
					Sim sim = parameters.Actor as Sim;
					if (sim != null)
					{
						List<GameObject> list2 = sim.Inventory.FindAll<GameObject>(true);
						foreach (GameObject item4 in list2)
						{
							if (item4.Thief == sim)
							{
								List<ObjectPicker.ColumnInfo> list3 = new List<ObjectPicker.ColumnInfo>();
								ThumbnailKey thumbnailKey = item4.GetThumbnailKey();
								list3.Add(new ObjectPicker.ThumbAndTextColumn(thumbnailKey, item4.GetLocalizedName()));
								ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(item4, list3);
								list.Add(item);
							}
						}
						List<GameObject> list4 = sim.Household.SharedFamilyInventory.Inventory.FindAll<GameObject>(true);
						foreach (GameObject item5 in list4)
						{
							if (item5.Thief == sim)
							{
								List<ObjectPicker.ColumnInfo> list5 = new List<ObjectPicker.ColumnInfo>();
								ThumbnailKey thumbnailKey2 = item5.GetThumbnailKey();
								list5.Add(new ObjectPicker.ThumbAndTextColumn(thumbnailKey2, item5.GetLocalizedName()));
								ObjectPicker.RowInfo item2 = new ObjectPicker.RowInfo(item5, list5);
								list.Add(item2);
							}
						}
					}
					ObjectPicker.TabInfo item3 = new ObjectPicker.TabInfo("all", "", list);
					listObjs.Add(item3);
				}
			}

			private GameObject mStolenObject;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				MailboxDoor doorOfSim = Target.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(Target, doorOfSim.Slot))
				{
					if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription) && Target.TriggerTrap(Actor))
					{
						return false;
					}
					mStolenObject = GetSelectedObject() as GameObject;
					if (!mStolenObject.InUse)
					{
						mStolenObject.AddToUseList(Actor);
						Sim sim = mStolenObject.GameObjectStolenFrom as Sim;
						BeginCommodityUpdates();
						StateMachineClient stateMachineClient = StateMachineClient.Acquire(Actor.Proxy.ObjectId, "mailbox");
						stateMachineClient.SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
						doorOfSim.SetAnimParams(stateMachineClient);
						stateMachineClient.SetActor("x", Actor);
						stateMachineClient.SetActor("mailbox", Target);
						stateMachineClient.EnterState("x", "Enter");
						stateMachineClient.EnterState("mailbox", "Enter");
						bool flagUp = Target.FlagUp;
						stateMachineClient.SetParameter("IsFlagAlreadyUp", flagUp);
						doorOfSim.SetProductVersionForDoorAnim(stateMachineClient);
						stateMachineClient.RequestState("x", "Put Mail s1");
						doorOfSim.UnsetProductVersionForDoorAnim(stateMachineClient);
						stateMachineClient.RequestState("x", "Put Mail");
						EventTracker.SendEvent(EventTypeId.kReturnedStolenObject, Actor, mStolenObject);
						stateMachineClient.RequestState("x", "Exit");
						EndCommodityUpdates(true);
						mStolenObject.RemoveFromUseList(Actor);
						if (Actor.Inventory.Contains(mStolenObject))
						{
							Actor.Inventory.RemoveByForce(mStolenObject);
						}
						else if (Actor.Household.SharedFamilyInventory.Inventory.Contains(mStolenObject))
						{
							Actor.Household.SharedFamilyInventory.Inventory.RemoveByForce(mStolenObject);
						}
						mStolenObject.Destroy();
						Actor.BuffManager.AddElement(BuffNames.ReturnedStolenObject, Origin.FromReturningStolenObject);
						if (sim != null)
						{
							sim.BuffManager.RemoveElement(BuffNames.StuffTaken);
						}
						return true;
					}
				}
				return false;
			}

			public override void Cleanup()
			{
				if (mStolenObject != null && Actor != null && mStolenObject.ActorsUsingMe.Contains(Actor))
				{
					mStolenObject.RemoveFromUseList(Actor);
				}
				base.Cleanup();
			}
		}

		public class PlaceItemInMailbox : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, PlaceItemInMailbox>
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private IGameObject mPackage;

			public IGameObject mObjectToMoveIntoVisibleList;

			protected override bool Run()
			{
				if (mObjectToMoveIntoVisibleList == null)
				{
					return false;
				}
				MailboxDoor doorOfSim = Target.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(Target, doorOfSim.Slot))
				{
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "mailbox");
					SetActor("wallMailboxes", Target);
					SetParameter("IsWallMailbox", Target.IsWallMailboxVariant);
					doorOfSim.SetAnimParams(mCurrentStateMachine);
					mPackage = GlobalFunctions.CreateObjectOutOfWorld("Package");
					SetActor("bills", mPackage);
					bool flagUp = Target.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Put Mail s1");
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Put Mail");
					if (!Target.TransferItemToVisibleMail(mObjectToMoveIntoVisibleList))
					{
						Target.AddMail(mObjectToMoveIntoVisibleList, true);
					}
					DestroyProp();
					AnimateSim("Exit");
					StandardExit();
				}
				else if (!Target.TransferItemToVisibleMail(mObjectToMoveIntoVisibleList))
				{
					Target.AddMail(mObjectToMoveIntoVisibleList, true);
				}
				return true;
			}

			public override void Cleanup()
			{
				base.Cleanup();
				DestroyProp();
			}

			private void DestroyProp()
			{
				if (mPackage != null)
				{
					mPackage.Destroy();
					mPackage = null;
				}
			}
		}

		private sealed class WriteThankYouNotes : Interaction<Sim, Mailbox>
		{
			public sealed class Definition : InteractionDefinition<Sim, Mailbox, WriteThankYouNotes>, IProvidesPostureCheckScore
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!AreThereCardsToWrite(a))
					{
						return false;
					}
					if (!DoesWritingSurfaceExist(a.LotCurrent, a))
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NoWritingSurface"));
						return false;
					}
					return true;
				}

				public float GetPostureCheckScore(CommodityKind condition, InteractionObjectPair iop, IGameObject target)
				{
					if (condition == CommodityKind.ChairScootedIntoSurface)
					{
						GameObject gameObject = iop.Target as GameObject;
						ISurface surface = gameObject.Parent as ISurface;
						if (surface != null)
						{
							foreach (SurfaceSlot surfaceSlot in surface.Surface.AddOn.SurfaceSlots)
							{
								if (surfaceSlot.IsOfSurfaceType(SurfaceType.Homework) && surface.Surface.IsSlotEmpty(surfaceSlot.ContainmentSlot) && surface.Surface.GetAvailableChairFromSurfaceSlot(surfaceSlot) == gameObject)
								{
									return 1f;
								}
							}
						}
						return 0f;
					}
					return 1f;
				}

				public static bool DoesWritingSurfaceExist(Lot lot, Sim actor)
				{
					IGameObject gameObject = null;
					try
					{
						gameObject = GlobalFunctions.CreateJigFromObject("Homework");
						if (actor.Posture is SittingPosture)
						{
							IGameObject container = actor.Posture.Container;
							ISurface surface = container.Parent as ISurface;
							if (surface != null && surface.Surface.DoesChairHaveFreeSurfaceSlot(container, SurfaceType.Homework, gameObject))
							{
								return true;
							}
						}
						ISurface[] objects = lot.GetObjects<ISurface>();
						foreach (ISurface surface2 in objects)
						{
							if (surface2.Surface.HasFreeSurfaceSlotWithAvailableChair(SurfaceType.Homework, gameObject))
							{
								return true;
							}
						}
					}
					finally
					{
						if (gameObject != null)
						{
							gameObject.Destroy();
							gameObject = null;
						}
					}
					return false;
				}
			}

			private List<SimDescription> mPeopleWroteLettersTo = new List<SimDescription>();

			private Relationship mCouplesRel;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!AreThereCardsToWrite(Actor))
				{
					return false;
				}
				StandardEntry();
				bool flag = false;
				mCouplesRel = Actor.GetRelationship(Actor.Partner, false);
				GameObject gameObject = Actor.Posture.Container as GameObject;
				GameObject actor = gameObject.Parent as GameObject;
				EnterStateMachine("WriteThankYouNotes", "Enter", "x");
				SetActor("diningchair", gameObject);
				SetActor("table", actor);
				AddPersistentScriptEventHandler(101u, OnCardComplete);
				AnimateSim("Loop");
				BeginCommodityUpdates();
				flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				AnimateSim("Exit");
				if (mPeopleWroteLettersTo.Count > 0)
				{
					string message = ((mPeopleWroteLettersTo.Count != 1) ? GetTNSForMultiplePeople() : GetTNSForSinglePerson());
					Actor.ShowTNSIfSelectable(message, StyledNotification.NotificationStyle.kSystemMessage, ObjectGuid.InvalidObjectGuid, Actor.ObjectId);
				}
				StandardExit();
				return flag;
			}

			private string GetTNSForSinglePerson()
			{
				return LocalizeString(Actor.IsFemale, "WriteTYNFinishedTNSSingle", Actor, mPeopleWroteLettersTo[0]);
			}

			private string GetTNSForMultiplePeople()
			{
				string text = "";
				int count = mPeopleWroteLettersTo.Count;
				for (int i = 0; i < count - 1; i++)
				{
					text += LocalizeString("WriteTYNName", mPeopleWroteLettersTo[i]);
				}
				text += LocalizeString("WriteTYNLastName", mPeopleWroteLettersTo[count - 1]);
				return LocalizeString(Actor.IsFemale, "WriteTYNFinishedTNS", Actor, text);
			}

			private void OnCardComplete(StateMachineClient smc, IEvent evt)
			{
				EventTracker.SendEvent(EventTypeId.kWroteThankYouNote, Actor);
				List<ulong> simsNeedingThankyouLetters = mCouplesRel.SimsNeedingThankyouLetters;
				if (simsNeedingThankyouLetters == null)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ulong num = simsNeedingThankyouLetters[0];
				simsNeedingThankyouLetters.Remove(num);
				SimDescription simDescription = SimDescription.Find(num);
				mPeopleWroteLettersTo.Add(simDescription);
				Relationship relationship = mCouplesRel.SimDescriptionA.GetRelationship(simDescription, true);
				relationship.LTR.UpdateLiking(WeddingGift.kLTRGainForThankYouCard);
				relationship = mCouplesRel.SimDescriptionB.GetRelationship(simDescription, true);
				relationship.LTR.UpdateLiking(WeddingGift.kLTRGainForThankYouCard);
				if (simsNeedingThankyouLetters.Count == 0)
				{
					mCouplesRel.SimsNeedingThankyouLetters = null;
					Actor.AddExitReason(ExitReason.Finished);
				}
			}

			private static bool AreThereCardsToWrite(Sim actor)
			{
				if (actor.Partner != null)
				{
					Relationship relationship = actor.GetRelationship(actor.Partner, false);
					if (relationship != null && relationship.SimsNeedingThankyouLetters != null && relationship.SimsNeedingThankyouLetters.Count > 0)
					{
						return true;
					}
				}
				return false;
			}
		}

		internal sealed class SendOnlineGift : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, SendOnlineGift>, IOnlineInteraction
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (SocialFeatures.Accounts.IsLoggedIn())
					{
						return true;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Target.GetRoutingSlotOfSim(Actor)))
				{
					return false;
				}
				StandardEntry();
				bool flag = false;
				if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription) && Target.TriggerTrap(Actor))
				{
					flag = false;
				}
				else
				{
					Responder.Instance.OnlineGiftingWizardModel.LaunchWizard();
					flag = true;
				}
				StandardExit();
				return flag;
			}

			public override void Cleanup()
			{
				base.Cleanup();
			}
		}

		internal sealed class ClaimGifts : Interaction<Sim, Mailbox>
		{
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, ClaimGifts>, IOnlineInteraction
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (SocialFeatures.Accounts.IsLoggedIn() && SocialFeatures.Wall.GetNumberOfGiftPosts(SocialFeatures.Accounts.GetID()) != 0)
					{
						return true;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Actor.RouteToSlotAndCheckInUse(Target, Target.GetRoutingSlotOfSim(Actor)))
				{
					return false;
				}
				StandardEntry();
				bool result = false;
				if (Target.BoobyTrapComponent != null && Target.BoobyTrapComponent.CanTriggerTrap(Actor.SimDescription))
				{
					Target.TriggerTrap(Actor);
				}
				else
				{
					InGameWallController.Show(InGameWallController.InGameWallState.Gifts);
					result = true;
				}
				StandardExit();
				return result;
			}

			public override void Cleanup()
			{
				base.Cleanup();
			}
		}

		public class WriteLoveLetter : Interaction<Sim, Sim>
		{
			public sealed class Definition : InteractionDefinition<Sim, Sim, WriteLoveLetter>, IProvidesPostureCheckScore
			{
				public ulong TargetSimID;

				public Definition()
				{
				}

				public Definition(ulong targetSimID)
				{
					TargetSimID = targetSimID;
				}

				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					IMiniSimDescription iMiniSimDescription = SimDescription.GetIMiniSimDescription(TargetSimID);
					if (iMiniSimDescription == null)
					{
						return false;
					}
					if (!WriteLoveLetterMailboxInteraction.Definition.CanWriteLetterTo(a.SimDescription, iMiniSimDescription))
					{
						return false;
					}
					if (!WriteThankYouNotes.Definition.DoesWritingSurfaceExist(a.LotCurrent, a))
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NoWritingSurface"));
						return false;
					}
					return true;
				}

				public float GetPostureCheckScore(CommodityKind condition, InteractionObjectPair iop, IGameObject target)
				{
					if (condition == CommodityKind.ChairScootedIntoSurface)
					{
						GameObject gameObject = iop.Target as GameObject;
						ISurface surface = gameObject.Parent as ISurface;
						if (surface != null)
						{
							foreach (SurfaceSlot surfaceSlot in surface.Surface.AddOn.SurfaceSlots)
							{
								if (surfaceSlot.IsOfSurfaceType(SurfaceType.Homework) && surface.Surface.IsSlotEmpty(surfaceSlot.ContainmentSlot) && surface.Surface.GetAvailableChairFromSurfaceSlot(surfaceSlot) == gameObject)
								{
									return 1f;
								}
							}
						}
						return 0f;
					}
					return 1f;
				}
			}

			private ulong mTargetSimID;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				mTargetSimID = definition.TargetSimID;
				StandardEntry();
				GameObject gameObject = Actor.Posture.Container as GameObject;
				GameObject actor = gameObject.Parent as GameObject;
				EnterStateMachine("WriteLoveLetter", "Enter", "x");
				SetActor("diningchair", gameObject);
				SetActor("table", actor);
				BeginCommodityUpdates();
				AnimateSim("Exit");
				EndCommodityUpdates(true);
				LoveLetter.CreateLetterAndPlaceInMailbox(Actor, mTargetSimID, true);
				IMiniSimDescription iMiniSimDescription = SimDescription.GetIMiniSimDescription(mTargetSimID);
				EventTracker.SendEvent(new MiniSimDescriptionTargetEvent(EventTypeId.kSendLoveLetterToSim, Actor, iMiniSimDescription));
				StandardExit();
				return true;
			}
		}

		public class WriteLoveLetterMailboxInteraction : Interaction<Sim, Mailbox>
		{
			public sealed class Definition : InteractionDefinition<Sim, Mailbox, WriteLoveLetterMailboxInteraction>
			{
				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!DoesSimExistToWriteLetterTo(a))
					{
						return false;
					}
					if (!WriteThankYouNotes.Definition.DoesWritingSurfaceExist(a.LotCurrent, a))
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(LocalizeString("NoWritingSurface"));
						return false;
					}
					return true;
				}

				private static bool DoesSimExistToWriteLetterTo(Sim actor)
				{
					SimDescription simDescription = actor.SimDescription;
					foreach (IMiniRelationship item in Relationship.GetAllInAndOutOfWorld(simDescription))
					{
						IMiniSimDescription iMiniSimDescription = SimDescription.GetIMiniSimDescription(item.GetOtherSimDescriptionId(simDescription));
						if (iMiniSimDescription != null && CanWriteLetterTo(simDescription, iMiniSimDescription))
						{
							return true;
						}
					}
					return false;
				}

				public static bool CanWriteLetterTo(SimDescription actorSD, IMiniSimDescription targetMSD)
				{
					if (!targetMSD.TeenOrAbove)
					{
						return false;
					}
					if (actorSD.Teen ^ targetMSD.Teen)
					{
						return false;
					}
					if (!targetMSD.IsHuman)
					{
						return false;
					}
					if (targetMSD.IsDead)
					{
						return false;
					}
					if (targetMSD.IsMemberOfMyHousehold(actorSD))
					{
						return false;
					}
					SimDescription simDescription = targetMSD as SimDescription;
					Household household = ((simDescription == null) ? null : simDescription.Household);
					if (household != null && household.IsAlienHousehold)
					{
						return false;
					}
					if (actorSD.Genealogy.IsSufficientlyRelatedToRuleOutRomance(targetMSD.CASGenealogy as Genealogy))
					{
						return false;
					}
					if (simDescription != null && Household.RoommateManager.IsNPCRoommate(simDescription))
					{
						return false;
					}
					if (simDescription != null && simDescription.OccultManager.HasOccultType(OccultTypes.TimeTraveler))
					{
						return false;
					}
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				List<PhoneSimPicker.SimPickerInfo> simsCanWriteLetterTo = GetSimsCanWriteLetterTo();
				if (simsCanWriteLetterTo.Count == 0)
				{
					return false;
				}
				string interactionName = GetInteractionName();
				List<object> list = PhoneSimPicker.Show(true, ModalDialog.PauseMode.PauseSimulator, simsCanWriteLetterTo, interactionName, interactionName, Localization.LocalizeString("Ui/Caption/ObjectPicker:Cancel"), 1, true);
				if (list == null || list.Count == 0)
				{
					return false;
				}
				IMiniSimDescription miniSimDescription = list[0] as IMiniSimDescription;
				if (miniSimDescription != null)
				{
					InteractionDefinition continuationDefinition = new WriteLoveLetter.Definition(miniSimDescription.SimDescriptionId);
					return Actor.InteractionQueue.TryPushAsContinuation(this, continuationDefinition, Actor);
				}
				return false;
			}

			private List<PhoneSimPicker.SimPickerInfo> GetSimsCanWriteLetterTo()
			{
				SimDescription simDescription = Actor.SimDescription;
				List<PhoneSimPicker.SimPickerInfo> list = new List<PhoneSimPicker.SimPickerInfo>();
				foreach (IMiniRelationship item2 in Relationship.GetAllInAndOutOfWorld(simDescription))
				{
					IMiniSimDescription iMiniSimDescription = SimDescription.GetIMiniSimDescription(item2.GetOtherSimDescriptionId(simDescription));
					if (iMiniSimDescription != null && Definition.CanWriteLetterTo(simDescription, iMiniSimDescription))
					{
						PhoneSimPicker.SimPickerInfo item = PhoneSimPicker.CreateForeignSimPickerInfo(simDescription, iMiniSimDescription, item2);
						list.Add(item);
					}
				}
				return list;
			}
		}

		private sealed class PurchaseVenueProxy : Interaction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : InteractionDefinition<Sim, Mailbox, PurchaseVenueProxy>
			{
				protected override bool Test(Sim actor, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Mailbox target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(PurchaseVenue.Singleton, target.LotCurrent));
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();
		}

		private sealed class DEBUGAddBill : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, DEBUGAddBill>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "DEBUG: Add Bill";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				CreateRegularBillForHousehold();
				return true;
			}
		}

		private sealed class DEBUGAddMail : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, DEBUGAddMail>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "DEBUG: Add Mail";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				IGameObject obj = GlobalFunctions.CreateObjectOutOfWorld("Newspaper");
				return Target.AddMail(obj, false);
			}
		}

		private sealed class DEBUGTransferToVisible : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, DEBUGTransferToVisible>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "DEBUG: Transfer To Visible List";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.mInvisibleObjectList.Count > 0;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Target.TransferToVisibleMail();
				return true;
			}
		}

		private sealed class DEBUG_TriggerWelcomeWagon : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, Mailbox, DEBUG_TriggerWelcomeWagon>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "Trigger Welcome Wagon";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				WelcomeWagonSituation.Create(Target.LotCurrent);
				return true;
			}
		}

		public class DEBUG_MakeAllObjectsUnbreakable : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, Mailbox, DEBUG_MakeAllObjectsUnbreakable>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "Upgrade Breakable Objects to Unbreakable";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.LotCurrent != null && target.LotCurrent.Household != null)
					{
						return target.LotCurrent.Household == Household.ActiveHousehold;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				int num = 0;
				GameObject[] objects = Target.LotCurrent.GetObjects<GameObject>();
				foreach (GameObject gameObject in objects)
				{
					if (gameObject.UpgradableComponent != null && gameObject.UpgradableComponent.PossibleUpgrades != null && gameObject.UpgradableComponent.PossibleUpgrades.Contains(Upgrade.Unbreakable) && gameObject.UpgradableComponent.CurrentUpgrade != Upgrade.Unbreakable)
					{
						gameObject.UpgradableComponent.CurrentUpgrade = Upgrade.Unbreakable;
						num++;
					}
				}
				string titleText = string.Format("You upgraded {0} objects to be unbreakable.", num);
				StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format);
				return true;
			}
		}

		public class DEBUG_DoRoommateValidation : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, Mailbox, DEBUG_DoRoommateValidation>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return "Force Roommate Validation";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.LotCurrent != null && target.LotCurrent.Household == Household.ActiveHousehold)
					{
						return Household.RoommateManager.AcceptingRoommates;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Household.RoommateManager.RoommateValidation();
				return true;
			}
		}

		public class DEBUG_AutoPayBills : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, Mailbox, DEBUG_AutoPayBills>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					if (!sAutoPayBills)
					{
						return "AutoPay Bills";
					}
					return "Disable AutoPay Bills";
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.LotCurrent != null && target.LotCurrent.Household != null)
					{
						return target.LotCurrent.Household == Household.ActiveHousehold;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				sAutoPayBills = !sAutoPayBills;
				return true;
			}
		}

		private sealed class DEBUG_ShowGiftTuning : ImmediateInteraction<Sim, Mailbox>
		{
			private enum GiftTuningType
			{
				Wedding,
				DayCare,
				Attraction
			}

			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, DEBUG_ShowGiftTuning>
			{
				public GiftTuningType ChosenType;

				public Definition()
				{
				}

				public Definition(GiftTuningType chosenType)
				{
					ChosenType = chosenType;
				}

				public override string[] GetPath(bool isFemale)
				{
					return new string[1] { LocalizeString("DEBUGShowGiftTuning") };
				}

				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return LocalizeString("DEBUG" + ChosenType.ToString() + "Gift");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Mailbox target, List<InteractionObjectPair> results)
				{
					results.Add(new InteractionObjectPair(new Definition(GiftTuningType.Wedding), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(GiftTuningType.DayCare), iop.Target));
					results.Add(new InteractionObjectPair(new Definition(GiftTuningType.Attraction), iop.Target));
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				string text = "";
				GiftTuning tuningForChosenType = GetTuningForChosenType();
				if (tuningForChosenType != null)
				{
					List<object> possibleGifts = Gift.GetPossibleGifts(tuningForChosenType);
					possibleGifts.RemoveAll(IsHidden);
					foreach (object item in possibleGifts)
					{
						BuildBuyProduct buildBuyProduct = item as BuildBuyProduct;
						if (!(buildBuyProduct == null))
						{
							text = text + buildBuyProduct.ObjectInstanceName + "\n";
						}
					}
					Actor.ShowTNSIfSelectable(text, StyledNotification.NotificationStyle.kSystemMessage);
				}
				return true;
			}

			private GiftTuning GetTuningForChosenType()
			{
				Definition definition = InteractionDefinition as Definition;
				switch (definition.ChosenType)
				{
				case GiftTuningType.Wedding:
					return WeddingGift.kWeddingGiftTuning;
				case GiftTuningType.DayCare:
					return DaycareCustomerGift.kDaycareCustomerGift;
				case GiftTuningType.Attraction:
					return AttractionGift.kAttractionGift;
				default:
					return null;
				}
			}

			private static bool IsHidden(object bbp)
			{
				BuildBuyProduct buildBuyProduct = bbp as BuildBuyProduct;
				if (!(buildBuyProduct == null))
				{
					return !buildBuyProduct.ShowInCatalog;
				}
				return true;
			}
		}

		private sealed class DEBUG_ShowLotMaxElevation : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, DEBUG_ShowLotMaxElevation>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return LocalizeString("ShowLotMaxElevation");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				string text = "";
				float highestPointOnLot = World.GetHighestPointOnLot(Target.LotCurrent.LotId);
				text = text + "Max Ht on this Lot is " + highestPointOnLot;
				Actor.ShowTNSIfSelectable(text, StyledNotification.NotificationStyle.kSystemMessage);
				return true;
			}
		}

		public class Debug_ScheduleStray : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, Debug_ScheduleStray>
			{
				private string[] mMenuPath;

				private string mName;

				public CASAgeGenderFlags Species;

				public Definition()
				{
				}

				private Definition(CASAgeGenderFlags species, string[] path, string name)
				{
					mMenuPath = path;
					mName = name;
					Species = species;
				}

				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return mName;
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (StrayPets.GetStrayPets(true).Count == 0)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Objects/Core/Mailbox/TriggerStray:NoStraysAvailable"));
						return false;
					}
					return true;
				}

				protected override void AddInteractions(InteractionObjectPair iop, Sim actor, Mailbox target, List<InteractionObjectPair> results)
				{
					string[] path = new string[1] { Localization.LocalizeString("Gameplay/Objects/Core/Mailbox/TriggerStray:InteractionName") + Localization.Ellipsis };
					Definition interaction = new Definition(CASAgeGenderFlags.Cat, path, Localization.LocalizeString("Gameplay/Objects/Core/Mailbox/TriggerStray:Cat"));
					results.Add(new InteractionObjectPair(interaction, target));
					interaction = new Definition(CASAgeGenderFlags.Dog, path, Localization.LocalizeString("Gameplay/Objects/Core/Mailbox/TriggerStray:Dog"));
					results.Add(new InteractionObjectPair(interaction, target));
				}

				public override string[] GetPath(bool isFemale)
				{
					return mMenuPath;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private float mVisitLength = 30f;

			protected override bool Run()
			{
				Definition definition = InteractionDefinition as Definition;
				List<SimDescription> list = new List<SimDescription>(StrayPets.GetStrayPets(true));
				List<SimDescription> list2 = new List<SimDescription>();
				List<SimDescription> list3 = new List<SimDescription>();
				foreach (SimDescription item in list)
				{
					if (item.IsCat)
					{
						list2.Add(item);
					}
					else
					{
						list3.Add(item);
					}
				}
				SimDescription simDescription = ((definition.Species != CASAgeGenderFlags.Cat) ? RandomUtil.GetRandomObjectFromList(list3) : RandomUtil.GetRandomObjectFromList(list2));
				string text = Localization.LocalizeString("Gameplay/Objects/Core/Mailbox/TriggerStray:VisitLength");
				mVisitLength = ParserFunctions.ParseFloat(StringInputDialog.Show(text, text, "30", true), 30f);
				if (simDescription != null)
				{
					StrayPets.SendStrayToLot(simDescription, Target.LotCurrent, mVisitLength);
				}
				return true;
			}

			private void OnGoToLotSuccess(Sim sim, float x)
			{
				sim.BuffManager.AddElement(BuffNames.StrayPet, mVisitLength, Origin.None);
			}

			private void OnGoToLotFailure(Sim sim, float x)
			{
				Sim.MakeSimGoHome(sim, false);
			}
		}

		private sealed class Debug_TriggerAlienVisit : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<Sim, Mailbox, Debug_TriggerAlienVisit>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/ActorSystems/Alien:TriggerAlienVisitation");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (GameUtils.IsInstalled(ProductVersion.EP8))
					{
						Household alienHousehold = Household.AlienHousehold;
						if (alienHousehold == null || alienHousehold.NumMembers <= 1)
						{
							return false;
						}
						return true;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				Household alienHousehold = Household.AlienHousehold;
				List<SimDescription> list = new List<SimDescription>();
				foreach (SimDescription simDescription in alienHousehold.SimDescriptions)
				{
					if (simDescription.CreatedSim == null)
					{
						list.Add(simDescription);
					}
				}
				if (list.Count == 0)
				{
					return false;
				}
				SimDescription randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
				Sim alien = randomObjectFromList.InstantiateOffScreen(Target.LotCurrent);
				AlienSituation.Create(alien, Target.LotCurrent);
				return true;
			}
		}

		private sealed class Debug_TriggerAlienAbduction : ImmediateInteraction<Sim, Mailbox>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ImmediateInteractionDefinition<Sim, Mailbox, Debug_TriggerAlienAbduction>
			{
				protected override string GetInteractionName(Sim a, Mailbox target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/ActorSystems/Alien:TriggerAlienAbduction");
				}

				protected override bool Test(Sim a, Mailbox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (GameUtils.IsInstalled(ProductVersion.EP8))
					{
						if (a.SimDescription.TeenOrAbove && a.LotHome == target.LotCurrent)
						{
							return AlienUtils.GetValidAlienVisitors().Count > 0;
						}
						return false;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				AlienAbductionSituation.Create(Actor.LotHome);
				return true;
			}
		}

		private sealed class Debug_TriggerNPCTrickOrTreating : ImmediateInteraction<IActor, IGameObject>
		{
			[DoesntRequireTuning]
			private sealed class Definition : ActorlessInteractionDefinition<IActor, IGameObject, Debug_TriggerNPCTrickOrTreating>
			{
				protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
				{
					return Localization.LocalizeString("Gameplay/Situation/TrickorTreat:DebugTriggerNPCTrickOrTreating");
				}

				protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				TrickOrTreatSituation.SendNPCTrickOrTreaters();
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Core/Mailbox:";

		private List<IGameObject> mInvisibleObjectList;

		private static AlarmHandle mRegularHouseholdBillingAlarm;

		private static AlarmHandle mBookClubAlarm;

		private static AlarmHandle mBlogDonationAlarm;

		private static AlarmHandle mBlogBuyoutAlarm;

		private static AlarmHandle mRoommatesTutorialAlarm;

		private static MailboxDoor[] sMailboxDoors = new MailboxDoor[1]
		{
			new MailboxDoor(Slots.Hash("Front"))
		};

		public static bool sAutoPayBills = false;

		public VisualEffect mFailedTrapVFX;

		[Tunable]
		[TunableComment("Percentage of the total assets - used for billing the Sim's household. To be used when mailman would bring the regular weekly bills.")]
		private static float kPercentageOfWealthBilled = 0.045f;

		[Tunable]
		[TunableComment("Added to tune look-at threshold.  Also used to tune interestingness.")]
		private static LookAtTuning kLookAtTuning = LookAtTuning.DefaultHighThreshold();

		[Tunable]
		[TunableComment("Days of week to bill the active household.")]
		private static DaysOfTheWeek[] kBillingDaysOfWeek = new DaysOfTheWeek[2]
		{
			DaysOfTheWeek.Monday,
			DaysOfTheWeek.Thursday
		};

		[TunableComment("Day of week that the book club book arrives.")]
		[Tunable]
		private static DaysOfTheWeek kBookClubDay = DaysOfTheWeek.Monday;

		[Tunable]
		[TunableComment("Days of week that we may get donations or buyout offers for our blog apps.")]
		private static DaysOfTheWeek[] kBlogDonationsBuyoutDaysOfWeek = new DaysOfTheWeek[6]
		{
			DaysOfTheWeek.Monday,
			DaysOfTheWeek.Tuesday,
			DaysOfTheWeek.Wednesday,
			DaysOfTheWeek.Thursday,
			DaysOfTheWeek.Friday,
			DaysOfTheWeek.Saturday
		};

		[Tunable]
		[TunableComment("Radius around mailbox to knock over trashcans. Positive float. Initial GPE default 5f.")]
		private static float kRadiusAroundMailboxToKickTrashCan = 5f;

		[Tunable]
		[TunableComment("Radius around mailbox to knock over gnomes. Positive float. Initial GPE default 5f.")]
		private static float kRadiusAroundMailboxToKickGnomes = 5f;

		[TunableComment("Radius around mailbox to knock over flamingos. Positive float. Initial GPE default 5f.")]
		[Tunable]
		private static float kRadiusAroundMailboxToKickFlamingos = 5f;

		[TunableComment("Chance of getting junk mail. Positive float. Range [0, 1]. Initial GPE default 0.1f")]
		[Tunable]
		private static float kChanceOfGettignJunkMail = 0.1f;

		[Tunable]
		[TunableComment("Booby Trap Component Tuning.")]
		private static BoobyTrapComponent.BoobyTrapTuning kBoobyTrapTuning = new BoobyTrapComponent.BoobyTrapTuning();

		[TunableComment("Minimum fairy skill level requirement for the fairy booby trap interaction")]
		[Tunable]
		public static int kRequiredFairySkillLevel = 3;

		[Tunable]
		[TunableComment("Unit - Sim minutes. Time after which roommates tutorial should be enabled")]
		private static int kTriggerRoommateTutorialTime = 10;

		[Tunable]
		[TunableComment("Unit - Sim Hour (24 Hour format). Time that a blog buy out may become available.")]
		private static float kBlogBuyoutTime = 17f;

		public virtual bool IsWallMailboxVariant
		{
			get
			{
				return false;
			}
		}

		public int VisibleMailboxContentCount
		{
			get
			{
				return Inventory.NumItemsStored;
			}
		}

		public bool FlagUp
		{
			get
			{
				return !Inventory.IsEmpty;
			}
		}

		public List<IGameObject> InvisibleObjectList
		{
			get
			{
				return mInvisibleObjectList;
			}
			set
			{
				mInvisibleObjectList = value;
			}
		}

		public static DaysOfTheWeek BookClubDay
		{
			get
			{
				return kBookClubDay;
			}
		}

		public override LookAtTuning LookAtTuning
		{
			get
			{
				return kLookAtTuning;
			}
		}

		public BoobyTrapComponent.BoobyTrapTuning BoobyTrapTuning
		{
			get
			{
				return kBoobyTrapTuning;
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
				return Origin.FromFairy;
			}
		}

		public bool HasInvisibleMail
		{
			get
			{
				return mInvisibleObjectList.Count > 0;
			}
		}

		public static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, "Gameplay/Objects/Core/Mailbox:" + name, parameters);
		}

		public static string LocalizeString(string name, params object[] parameters)
		{
			return LocalizeString(false, name, parameters);
		}

		public Mailbox()
		{
			mInvisibleObjectList = new List<IGameObject>();
			mRegularHouseholdBillingAlarm = AlarmHandle.kInvalidHandle;
			mBookClubAlarm = AlarmHandle.kInvalidHandle;
			mBlogDonationAlarm = AlarmHandle.kInvalidHandle;
			mBlogBuyoutAlarm = AlarmHandle.kInvalidHandle;
			mRoommatesTutorialAlarm = AlarmHandle.kInvalidHandle;
		}

		public override void OnStartup()
		{
			AddInteraction(GetMail.Singleton);
			AddInteraction(PayAllBills.Singleton);
			AddInteraction(DonateToCharity.Singleton);
			AddInteraction(OrderOmniPlantSeeds.Singleton);
			AddInteraction(ReturnStolenItem.Singleton);
			AddInteraction(WriteThankYouNotes.Singleton);
			AddInteraction(SendOnlineGift.Singleton);
			AddInteraction(ClaimGifts.Singleton);
			AddInteraction(WriteLoveLetterMailboxInteraction.Singleton);
			AddInteraction(PurchaseVenueProxy.Singleton);
			AddComponent<InventoryComponent>(new object[1] { false });
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddComponent<BoobyTrapComponent>(new object[1] { kBoobyTrapTuning });
			}
			else
			{
				RemoveComponent<BoobyTrapComponent>();
			}
		}

		public override void Dispose()
		{
			GameStates.PreReturnHome -= PreReturnHome;
			base.Dispose();
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
			debugInteractions.Add(DEBUGAddMail.Singleton);
			debugInteractions.Add(DEBUGAddBill.Singleton);
			debugInteractions.Add(DEBUGTransferToVisible.Singleton);
			debugInteractions.Add(DEBUG_TriggerWelcomeWagon.Singleton);
			debugInteractions.Add(DEBUG_MakeAllObjectsUnbreakable.Singleton);
			debugInteractions.Add(DEBUG_AutoPayBills.Singleton);
			debugInteractions.Add(DEBUG_ShowGiftTuning.Singleton);
			debugInteractions.Add(DEBUG_ShowLotMaxElevation.Singleton);
			debugInteractions.Add(Debug_ScheduleStray.Singleton);
			debugInteractions.Add(OccultUnicorn.DEBUGSpawnUnicorn.Singleton);
			debugInteractions.Add(OccultUnicorn.DEBUGDespawnUnicorn.Singleton);
			debugInteractions.Add(PetAdoption.DEBUG_AddNeighborBabyPet.Singleton);
			debugInteractions.Add(Debug_TriggerAlienVisit.Singleton);
			debugInteractions.Add(Debug_TriggerAlienAbduction.Singleton);
			debugInteractions.Add(Debug_TriggerNPCTrickOrTreating.Singleton);
			debugInteractions.Add(DEBUG_DoRoommateValidation.Singleton);
		}

		protected override void AddCheatInteractions(List<InteractionDefinition> cheatInteractions)
		{
			base.AddCheatInteractions(cheatInteractions);
			Cheats.AddMailboxCheatInteractions(cheatInteractions);
		}

		public static void OnPostWorldLoad()
		{
			DaysOfTheWeek daysOfTheWeek = DaysOfTheWeek.None;
			DaysOfTheWeek[] array = kBillingDaysOfWeek;
			foreach (DaysOfTheWeek daysOfTheWeek2 in array)
			{
				daysOfTheWeek |= daysOfTheWeek2;
			}
			DaysOfTheWeek daysOfTheWeek3 = DaysOfTheWeek.None;
			DaysOfTheWeek[] array2 = kBlogDonationsBuyoutDaysOfWeek;
			foreach (DaysOfTheWeek daysOfTheWeek4 in array2)
			{
				daysOfTheWeek3 |= daysOfTheWeek4;
			}
			mRegularHouseholdBillingAlarm = AlarmManager.Global.AddAlarmDay(0.01f, daysOfTheWeek, CreateRegularBillForHousehold, "WeeklyBillsToActiveHousehold", AlarmType.NeverPersisted, null);
			mBookClubAlarm = AlarmManager.Global.AddAlarmDay(0.01f, kBookClubDay, SendBookClubBooks, "Mailbox:  Book Club Books", AlarmType.NeverPersisted, null);
			if (GameUtils.IsInstalled(ProductVersion.EP9))
			{
				mBlogDonationAlarm = AlarmManager.Global.AddAlarmDay(0.01f, daysOfTheWeek3, SendBlogDonation, "Mailbox:  Send Blog Donation", AlarmType.NeverPersisted, null);
				mBlogBuyoutAlarm = AlarmManager.Global.AddAlarmDay(kBlogBuyoutTime, daysOfTheWeek3, SendBlogBuyout, "Mailbox:  Send Blog Buyout", AlarmType.NeverPersisted, null);
			}
			Sim activeActor = Sim.ActiveActor;
			if ((GameUtils.GetCurrentWorldType() == WorldType.Vacation || GameUtils.GetCurrentWorldType() == WorldType.University) && activeActor != null)
			{
				Mailbox mailboxOnHomeLot = GetMailboxOnHomeLot(Sim.ActiveActor);
				if (mailboxOnHomeLot != null)
				{
					mailboxOnHomeLot.StopListenToReturnFromWorld();
					mailboxOnHomeLot.ListenToReturnFromWorld();
				}
			}
			List<IGameObject> list = new List<IGameObject>();
			Mailbox[] objects = Queries.GetObjects<Mailbox>();
			foreach (Mailbox mailbox in objects)
			{
				list.Clear();
				foreach (IGameObject invisibleObject in mailbox.InvisibleObjectList)
				{
					if (!Sims3.SimIFace.Objects.IsValid(invisibleObject.ObjectId) || invisibleObject.HasBeenDestroyed)
					{
						list.Add(invisibleObject);
					}
				}
				foreach (IGameObject item in list)
				{
					mailbox.InvisibleObjectList.Remove(item);
				}
			}
		}

		public static void OnWorldShutdown()
		{
			AlarmManager.Global.RemoveAlarm(mRegularHouseholdBillingAlarm);
			mRegularHouseholdBillingAlarm = AlarmHandle.kInvalidHandle;
			AlarmManager.Global.RemoveAlarm(mBookClubAlarm);
			mBookClubAlarm = AlarmHandle.kInvalidHandle;
			AlarmManager.Global.RemoveAlarm(mBlogDonationAlarm);
			mBlogDonationAlarm = AlarmHandle.kInvalidHandle;
			AlarmManager.Global.RemoveAlarm(mBlogBuyoutAlarm);
			mBlogBuyoutAlarm = AlarmHandle.kInvalidHandle;
			AlarmManager.Global.RemoveAlarm(mRoommatesTutorialAlarm);
			mRoommatesTutorialAlarm = AlarmHandle.kInvalidHandle;
		}

		public virtual void PutMailPreTasks()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP8) && !GameUtils.IsOnVacation() && mOwnerLot != null)
			{
				Household household = mOwnerLot.Household;
				if (household != null && household.HouseholdId == Household.ActiveHousehold.HouseholdId)
				{
					LoveLetter.TryCreateLoveLetterForHousehold(household);
				}
			}
		}

		public virtual void MoveIn(Household household, bool isVirtual)
		{
		}

		public virtual void MoveOut(Household household)
		{
		}

		public virtual MailboxDoor[] GetDoors()
		{
			return sMailboxDoors;
		}

		public virtual MailboxDoor GetDoorOfSim(Sim sim)
		{
			return sMailboxDoors[0];
		}

		public Slot GetRoutingSlotOfSim(Sim sim)
		{
			MailboxDoor doorOfSim = GetDoorOfSim(sim);
			if (doorOfSim == null)
			{
				return Slot.None;
			}
			return doorOfSim.Slot;
		}

		public MailboxDoor GetAnyDoor()
		{
			MailboxDoor[] doors = GetDoors();
			if (doors.Length < 1)
			{
				return null;
			}
			return doors[RandomUtil.GetInt(doors.Length - 1)];
		}

		public Slot GetAnyRoutingSlot()
		{
			return GetAnyDoor().Slot;
		}

		public override bool HandToolAllowPlacement(ref string errorStr)
		{
			Mailbox[] objects = mLotCurrent.GetObjects<Mailbox>();
			bool flag = objects.Length <= 1;
			if (!flag)
			{
				errorStr = LocalizeString("OnlyOneMailboxPerLotError");
			}
			return flag;
		}

		public static bool RouteToMailboxOnHomeLot(Sim actor, ref Mailbox mailbox)
		{
			mailbox = GetMailboxOnHomeLot(actor);
			return RouteToMailbox(actor, mailbox);
		}

		public static bool RouteToMailboxOnHomeLot(Sim actor)
		{
			Mailbox mailbox = null;
			return RouteToMailboxOnHomeLot(actor, ref mailbox);
		}

		public static Mailbox GetMailboxOnHomeLot(Sim actor)
		{
			if (actor != null)
			{
				return GetMailboxOnLot(actor.LotHome);
			}
			return null;
		}

		public static Mailbox GetMailboxOnLot(Lot lot)
		{
			if (lot != null && (lot.IsResidentialLot || lot.LotType == LotType.Tutorial || lot.IsBaseCampLotType || lot.IsDormitoryLot))
			{
				Mailbox[] objects = lot.GetObjects<Mailbox>();
				if (objects.Length >= 1)
				{
					return objects[0];
				}
			}
			return null;
		}

		public static bool RouteToMailboxOnLot(Sim actor, Lot lot)
		{
			Mailbox mailboxOnLot = GetMailboxOnLot(lot);
			return RouteToMailbox(actor, mailboxOnLot);
		}

		private static bool RouteToMailbox(Sim actor, Mailbox mailbox)
		{
			if (mailbox != null)
			{
				MailboxDoor doorOfSim = mailbox.GetDoorOfSim(actor);
				return actor.RouteToSlotAndCheckInUse(mailbox, (doorOfSim == null) ? mailbox.GetAnyRoutingSlot() : doorOfSim.Slot);
			}
			return false;
		}

		private static void SendBookClubBooks()
		{
			if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch || GameUtils.IsOnVacation())
			{
				return;
			}
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold == null)
			{
				return;
			}
			Mailbox mailboxOnLot = GetMailboxOnLot(activeHousehold.LotHome);
			if (mailboxOnLot == null)
			{
				return;
			}
			foreach (Sim sim in activeHousehold.Sims)
			{
				if (sim.TraitManager.InBookClub)
				{
					Book randomBookOfRandomAvailableGenre = BookGeneralData.GetRandomBookOfRandomAvailableGenre();
					if (randomBookOfRandomAvailableGenre != null)
					{
						(randomBookOfRandomAvailableGenre.Data as BookGeneralData).FromBookClub = true;
						mailboxOnLot.AddMail(randomBookOfRandomAvailableGenre, false);
					}
				}
			}
		}

		private static void CreateRegularBillForHousehold()
		{
			if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch || GameUtils.IsAnyTravelBasedWorld())
			{
				return;
			}
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold == null)
			{
				return;
			}
			foreach (Sim sim in activeHousehold.Sims)
			{
				if (sim.HasTrait(TraitNames.NoBillsEver))
				{
					return;
				}
			}
			uint num = ((Household.ActiveHouseholdLot == null || !Household.ActiveHouseholdLot.IsApartmentLot) ? ((uint)((float)activeHousehold.ComputeNetWorthOfObjectsInHousehold(true) * kPercentageOfWealthBilled)) : 0u);
			num += (uint)activeHousehold.UnpaidBills;
			int valueOfAllVacationHomes = activeHousehold.RealEstateManager.GetValueOfAllVacationHomes();
			num += (uint)Math.Round((float)valueOfAllVacationHomes * RealEstateManager.kPercentageOfVacationHomeValueBilled);
			if (num == 0)
			{
				return;
			}
			Dictionary<int, List<float>> dictionary = new Dictionary<int, List<float>>();
			IReduceBills[] objects = activeHousehold.LotHome.GetObjects<IReduceBills>();
			IReduceBills[] array = objects;
			foreach (IReduceBills reduceBills in array)
			{
				int key = reduceBills.ReductionArrayIndex();
				float item = reduceBills.PercentageReduction();
				List<float> value;
				if (dictionary.TryGetValue(key, out value))
				{
					value.Add(item);
					continue;
				}
				List<float> list = new List<float>();
				list.Add(reduceBills.MaxNumberContributions());
				list.Add(item);
				dictionary.Add(key, list);
			}
			foreach (KeyValuePair<int, List<float>> item2 in dictionary)
			{
				int val = (int)item2.Value[0];
				item2.Value.RemoveAt(0);
				item2.Value.Sort();
				int count = item2.Value.Count;
				val = Math.Min(val, count);
				float num2 = 0f;
				for (int j = 1; j <= val; j++)
				{
					num2 += item2.Value[count - j];
				}
				uint num3 = (uint)((float)num * num2);
				activeHousehold.MoneySaved(item2.Key, num3);
				num -= num3;
			}
			Bill bill = GlobalFunctions.CreateObjectOutOfWorld("Bill") as Bill;
			List<Sim> sims = activeHousehold.Sims;
			if (bill != null && sims != null && sims.Count > 0)
			{
				bill.Amount = num;
				activeHousehold.UnpaidBills = 0;
				Mailbox mailboxOnLot = GetMailboxOnLot(activeHousehold.LotHome);
				if (mailboxOnLot != null)
				{
					mailboxOnLot.AddMail(bill, false);
					bill.OriginatingHousehold = activeHousehold;
					AddJunkMail(mailboxOnLot);
				}
			}
			if (!Tutorialette.HasLessonBeenTriggered(Lessons.Roommates))
			{
				mRoommatesTutorialAlarm = AlarmManager.Global.AddAlarm(kTriggerRoommateTutorialTime, TimeUnit.Minutes, CreateRoommatesTutorial, "Roommates tutorial", AlarmType.NeverPersisted, null);
			}
		}

		private static void CreateRoommatesTutorial()
		{
			Tutorialette.TriggerLesson(Lessons.Roommates, null);
			AlarmManager.Global.RemoveAlarm(mRoommatesTutorialAlarm);
			mRoommatesTutorialAlarm = AlarmHandle.kInvalidHandle;
		}

		private static void AddJunkMail(Mailbox mailbox)
		{
			if (RandomUtil.RandomChance01(kChanceOfGettignJunkMail))
			{
				JunkMail junkMail = GlobalFunctions.CreateObjectOutOfWorld("JunkMail") as JunkMail;
				if (junkMail != null)
				{
					mailbox.AddMail(junkMail, false);
				}
			}
		}

		private static void SendBlogDonation()
		{
			if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch || GameUtils.IsOnVacation())
			{
				return;
			}
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold == null)
			{
				return;
			}
			Mailbox mailboxOnLot = GetMailboxOnLot(activeHousehold.LotHome);
			if (mailboxOnLot == null)
			{
				return;
			}
			foreach (Sim sim in activeHousehold.Sims)
			{
				SocialNetworkingSkill socialNetworkingSkill = sim.SkillManager.GetElement(SkillNames.SocialNetworking) as SocialNetworkingSkill;
				if (socialNetworkingSkill != null && socialNetworkingSkill.HasABlogApp() && socialNetworkingSkill.MailADonation())
				{
					BlogMoneyMail blogMoneyMail = GlobalFunctions.CreateObjectOutOfWorld("JunkMail", "Sims3.Gameplay.Core.BlogMoneyMail", null) as BlogMoneyMail;
					if (blogMoneyMail != null)
					{
						mailboxOnLot.AddMail(blogMoneyMail, false);
					}
				}
			}
		}

		private static void SendBlogBuyout()
		{
			if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch || GameUtils.IsOnVacation())
			{
				return;
			}
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold == null)
			{
				return;
			}
			Mailbox mailboxOnLot = GetMailboxOnLot(activeHousehold.LotHome);
			if (mailboxOnLot == null)
			{
				return;
			}
			foreach (Sim sim in activeHousehold.Sims)
			{
				SocialNetworkingSkill socialNetworkingSkill = sim.SkillManager.GetElement(SkillNames.SocialNetworking) as SocialNetworkingSkill;
				if (socialNetworkingSkill != null && socialNetworkingSkill.HasABlogApp())
				{
					socialNetworkingSkill.MailABuyoutOffer();
				}
			}
		}

		public bool CanSetTrap(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			return false;
		}

		public bool CanSetFairyTrap(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (IsWallMailboxVariant)
			{
				return false;
			}
			if (sim != null && GameUtils.IsInstalled(ProductVersion.EP7))
			{
				if (sim.SkillManager.GetSkillLevel(SkillNames.FairyMagic) < kRequiredFairySkillLevel)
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

		public bool TriggerTrap(Sim sim)
		{
			if (sim != null && !sim.IsPet && !sim.BuffManager.HasElement(BuffNames.TrickedByAFairy))
			{
				sim.BuffManager.AddElement(BuffNames.BeeAttack, Origin.FromBeingAttackedByBees);
				AnimateTrapTriggeringSim(sim);
				BoobyTrapComponent.OnTrapTriggered(sim);
				BuffNames guid = (sim.TraitManager.HasAnyElement(BoobyTrapComponent.TrapTuning.PositivePrankTraits) ? BuffNames.Amused : BuffNames.Scared);
				sim.BuffManager.AddElement(guid, Origin.FromFairy);
				sim.BuffManager.AddElement(BuffNames.TrickedByAFairy, Origin.FromFairy);
				return true;
			}
			return false;
		}

		public void AnimateTrapTriggeringSim(Sim sim)
		{
			if (sim != null)
			{
				StateMachineClient stateMachineClient = StateMachineClient.Acquire(sim.Proxy.ObjectId, "mailbox");
				MailboxDoor anyDoor = GetAnyDoor();
				if (stateMachineClient != null && anyDoor != null)
				{
					stateMachineClient.SetParameter("IsWallMailbox", IsWallMailboxVariant);
					stateMachineClient.SetParameter("IsFlagAlreadyUp", FlagUp);
					anyDoor.SetAnimParams(stateMachineClient);
					stateMachineClient.SetActor("x", sim);
					stateMachineClient.SetActor("mailbox", this);
					stateMachineClient.EnterState("x", "Enter");
					stateMachineClient.EnterState("mailbox", "Enter");
					stateMachineClient.RequestState("x", "TriggerBoobyTrap");
				}
			}
		}

		public StateMachineClient GetSetTrapStateMachine(Sim sim)
		{
			StateMachineClient stateMachineClient = null;
			if (sim != null)
			{
				stateMachineClient = StateMachineClient.Acquire(sim.Proxy.ObjectId, "mailbox");
				MailboxDoor anyDoor = GetAnyDoor();
				if (stateMachineClient != null && anyDoor != null)
				{
					stateMachineClient.SetParameter("IsWallMailbox", IsWallMailboxVariant);
					stateMachineClient.SetParameter("IsFlagAlreadyUp", FlagUp);
					anyDoor.SetAnimParams(stateMachineClient);
					stateMachineClient.SetActor("x", sim);
					stateMachineClient.SetActor("mailbox", this);
					stateMachineClient.EnterState("x", "Enter");
					stateMachineClient.EnterState("mailbox", "Enter");
				}
			}
			return stateMachineClient;
		}

		public InteractionInstance GetSetTrapInteraction(Sim sim)
		{
			return null;
		}

		public InteractionInstance GetSetTrapForInteraction(Sim sim)
		{
			return null;
		}

		public bool PreSetTrap(Sim sim, StateMachineClient smc)
		{
			if (sim != null)
			{
				MailboxDoor anyDoor = GetAnyDoor();
				if (anyDoor != null && sim.RouteToSlotAndCheckInUse(this, anyDoor.Slot))
				{
					AddToUseList(sim);
					return true;
				}
			}
			return false;
		}

		public bool SetTrap(Sim sim, StateMachineClient smc)
		{
			smc.RequestState("x", "SetBoobyTrap");
			return true;
		}

		public void PostSetTrap(Sim sim, StateMachineClient smc)
		{
			smc.RequestState("x", "Exit");
			RemoveFromUseList(sim);
			if (mFailedTrapVFX != null)
			{
				mFailedTrapVFX.Stop();
				mFailedTrapVFX.Dispose();
				mFailedTrapVFX = null;
			}
		}

		public void FailSettingTrap(Sim sim, StateMachineClient smc)
		{
			mFailedTrapVFX = VisualEffect.Create("ep7BeesAggressiveMail_main");
			smc.AddOneShotScriptEventHandler(101u, EventCallbackFailedTrapping);
			smc.RequestState("x", "FailSetBoobyTrap");
			sim.BuffManager.AddElement(BuffNames.BeeAttack, Origin.FromFailedFairyTrap);
		}

		public void EventCallbackFailedTrapping(StateMachineClient sender, IEvent evt)
		{
			if (mFailedTrapVFX != null)
			{
				mFailedTrapVFX.ParentTo(this, Slot.FXJoint_0);
				mFailedTrapVFX.Start();
			}
		}

		public bool InvisibleListHasAtLeastOneBill()
		{
			foreach (GameObject mInvisibleObject in mInvisibleObjectList)
			{
				if (mInvisibleObject is Bill)
				{
					return true;
				}
			}
			return false;
		}

		public bool InvisibleListHasOneBill()
		{
			if (mInvisibleObjectList.Count == 1)
			{
				return mInvisibleObjectList[0] is Bill;
			}
			return false;
		}

		public bool AddMail(IGameObject obj, bool isImmediatelyVisible)
		{
			if (Inventory.Contains(obj) || mInvisibleObjectList.Contains(obj))
			{
				return false;
			}
			if (!Inventory.ValidForThisInventory(obj))
			{
				throw new ApplicationException(string.Concat(obj, " is not valid for the Mailbox's inventory."));
			}
			if (isImmediatelyVisible)
			{
				if (Inventory.TryToAdd(obj))
				{
				}
			}
			else
			{
				mInvisibleObjectList.Add(obj);
			}
			obj.RemoveFromWorld();
			return true;
		}

		private void TransferToVisibleMail()
		{
			IGameObject[] array = new IGameObject[mInvisibleObjectList.Count];
			mInvisibleObjectList.CopyTo(array);
			mInvisibleObjectList.Clear();
			IGameObject[] array2 = array;
			foreach (IGameObject gameObject in array2)
			{
				IAmPutInMailbox amPutInMailbox = gameObject as IAmPutInMailbox;
				if (amPutInMailbox != null)
				{
					if (!amPutInMailbox.CanTransferToVisibleList())
					{
						mInvisibleObjectList.Add(gameObject);
						continue;
					}
					amPutInMailbox.OnEnteringMailbox();
				}
				Inventory.TryToAdd(gameObject);
			}
		}

		public bool TransferItemToVisibleMail(IGameObject obj)
		{
			IAmPutInMailbox amPutInMailbox = obj as IAmPutInMailbox;
			if ((amPutInMailbox != null) & !amPutInMailbox.CanTransferToVisibleList())
			{
				return false;
			}
			if (mInvisibleObjectList.Remove(obj) && Inventory.TryToAdd(obj))
			{
				return true;
			}
			return false;
		}

		private bool GrabMail(IActor a)
		{
			bool result = true;
			List<IAmPutInMailbox> list = new List<IAmPutInMailbox>();
			List<IGameObject> list2 = Inventory.FindAll<IGameObject>(false);
			foreach (GameObject item in list2)
			{
				IAmPutInMailbox amPutInMailbox = item as IAmPutInMailbox;
				if (amPutInMailbox != null)
				{
					amPutInMailbox.OnRemovalFromMailbox(a as Sim);
					list.Add(amPutInMailbox);
				}
				if (Inventory.TryToRemove(item))
				{
					if (!a.Inventory.TryToAdd(item))
					{
						result = false;
					}
				}
				else
				{
					result = false;
				}
			}
			foreach (IAmPutInMailbox item2 in list)
			{
				item2.OnTransferComplete(a as Sim);
			}
			return result;
		}

		public bool TryRemoveBill(Bill bill)
		{
			if (Inventory == null || bill == null)
			{
				return false;
			}
			if (Inventory.Contains(bill))
			{
				return Inventory.TryToRemove(bill);
			}
			return false;
		}

		public virtual List<GetMailInteractionApartmentUnitData> GetUnitData()
		{
			int num = Inventory.AmountIn<Bill>();
			string text;
			if (num != VisibleMailboxContentCount)
			{
				text = LocalizeString("GetMail");
			}
			else
			{
				text = ((num == 1) ? LocalizeString("GetBill") : LocalizeString("GetBills"));
			}
			List<GetMailInteractionApartmentUnitData> list = new List<GetMailInteractionApartmentUnitData>();
			list.Add(new GetMailInteractionApartmentUnitData(text, new string[0], false));
			return list;
		}

		public void TransferDataToNewMailbox(Mailbox newMailbox)
		{
			foreach (IGameObject mInvisibleObject in mInvisibleObjectList)
			{
				newMailbox.InvisibleObjectList.Add(mInvisibleObject);
			}
			mInvisibleObjectList.Clear();
			List<IGameObject> list = Inventory.FindAll<IGameObject>(false);
			foreach (GameObject item in list)
			{
				if (Inventory.TryToRemove(item))
				{
					newMailbox.Inventory.TryToAdd(item);
				}
			}
		}

		public void ListenToReturnFromWorld()
		{
			GameStates.PreReturnHome += PreReturnHome;
		}

		public void StopListenToReturnFromWorld()
		{
			GameStates.PreReturnHome -= PreReturnHome;
		}

		private void PreReturnHome()
		{
			GameStates.PreReturnHome -= PreReturnHome;
			Sim activeActor = Sim.ActiveActor;
			List<IGameObject> list = Inventory.FindAll<IGameObject>(false);
			bool itemsAddedToTraveller = list.Count > 0 || mInvisibleObjectList.Count > 0;
			foreach (GameObject item in list)
			{
				if (!Inventory.TryToRemove(item) || item is LoveLetter)
				{
					continue;
				}
				if (item is AttractionGift)
				{
					IAmPutInMailbox amPutInMailbox = item as IAmPutInMailbox;
					if (amPutInMailbox != null)
					{
						amPutInMailbox.OnRemovalFromMailbox(activeActor);
					}
				}
				else
				{
					activeActor.Inventory.TryToAdd(item);
				}
			}
			foreach (IGameObject mInvisibleObject in mInvisibleObjectList)
			{
				if (!(mInvisibleObject is LoveLetter))
				{
					activeActor.Inventory.TryToAdd(mInvisibleObject);
				}
			}
			GameStates.ItemsAddedToTraveller = itemsAddedToTraveller;
		}
	}
}
