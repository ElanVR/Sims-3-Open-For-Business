using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Core
{
	public class Bill : GameObject, ICarryable, IBaseCarryable, IHasRouteRadius, IAmPutInMailbox, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		private class PayBillNotification
		{
			private Bill mBill;

			private bool mbDeductFromHouseholdFunds;

			private StyledNotification mNotification;

			private StyledNotification.Format mPaymentNotificationFormat;

			private PayBillNotification(StyledNotification.Format notificationFormat, Bill bill, bool deductFromHouseholdFunds)
			{
				mBill = bill;
				mPaymentNotificationFormat = notificationFormat;
				mbDeductFromHouseholdFunds = deductFromHouseholdFunds;
			}

			public void PayBillNowCallback()
			{
				if (mBill == null || mBill.OriginatingHousehold == null || mBill.InUse || mBill.HasBeenDestroyed)
				{
					return;
				}
				if (mbDeductFromHouseholdFunds)
				{
					if ((int)mBill.Amount > mBill.OriginatingHousehold.FamilyFunds)
					{
						if (mNotification != null)
						{
							mNotification.CloseNow();
							mNotification = null;
						}
						string titleText = Localization.LocalizeString("Gameplay/Services:NotEnoughFundsTitle");
						StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kGameMessagePositive);
						StyledNotification.Show(format);
						return;
					}
					mBill.OriginatingHousehold.ModifyFamilyFunds((int)(0 - mBill.Amount));
				}
				if (mNotification != null)
				{
					mNotification.CloseNow();
					mNotification = null;
				}
				bool flag = false;
				Mailbox mailboxOnLot = Mailbox.GetMailboxOnLot(mBill.OriginatingHousehold.LotHome);
				if (mailboxOnLot != null && mailboxOnLot.TryRemoveBill(mBill))
				{
					flag = true;
					if (!mailboxOnLot.FlagUp && !mailboxOnLot.InUse)
					{
						AnimationUtil.StopAllAnimation(mailboxOnLot);
					}
				}
				if (!flag)
				{
					foreach (Sim sim in mBill.OriginatingHousehold.Sims)
					{
						Inventory inventory = sim.Inventory;
						if (inventory != null && inventory.Contains(mBill) && inventory.TryToRemove(mBill))
						{
							flag = true;
							break;
						}
					}
				}
				mBill.DestroyBill();
				Audio.StartSound("ui_object_buy");
			}

			public static void Show(StyledNotification.Format notificationFormat, Bill bill)
			{
				PayBillNotification payBillNotification = new PayBillNotification(notificationFormat, bill, true);
				payBillNotification.mPaymentNotificationFormat.mButtonPressed = payBillNotification.PayBillNowCallback;
				payBillNotification.mNotification = StyledNotification.Show(payBillNotification.mPaymentNotificationFormat);
			}
		}

		private sealed class PayBill : Interaction<Sim, Bill>
		{
			private sealed class Definition : InteractionDefinition<Sim, Bill, PayBill>
			{
				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate1;

				protected override string GetInteractionName(Sim a, Bill target, InteractionObjectPair interaction)
				{
					return LocalizeString("PayBillText", target.Amount);
				}

				protected override bool Test(Sim a, Bill target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (Household.RoommateManager.IsNPCRoommate(a))
					{
						return false;
					}
					if (!target.InUse && a.Household == target.OriginatingHousehold)
					{
						if (a.FamilyFunds >= (int)target.Amount)
						{
							return true;
						}
						greyedOutTooltipCallback = () => LocalizeString("InsufficientFamilyFunds");
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private bool TryMakingBillPayment(bool bBillPickedFromInventory)
			{
				Mailbox mailbox = null;
				if (Mailbox.RouteToMailboxOnHomeLot(Actor, ref mailbox))
				{
					return AnimatePayBillAndUpdateFamilyFunds(mailbox, bBillPickedFromInventory);
				}
				Target.PutBillAway(Actor, bBillPickedFromInventory);
				return false;
			}

			private bool AnimatePayBillAndUpdateFamilyFunds(Mailbox mailbox, bool bBillPickedFromInventory)
			{
				if (Actor.HasExitReason(ExitReason.Canceled))
				{
					Target.PutBillAway(Actor, bBillPickedFromInventory);
					return false;
				}
				MailboxDoor doorOfSim = mailbox.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(mailbox, doorOfSim.Slot))
				{
					CarrySystem.ExitAndKeepHolding(Actor);
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "bills");
					SetActor("mailbox", mailbox);
					SetActor("wallMailboxes", mailbox);
					SetParameter("IsWallMailbox", mailbox.IsWallMailboxVariant);
					doorOfSim.SetAnimParams(mCurrentStateMachine);
					bool flagUp = mailbox.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					SetParameter("IsBillInHand", true);
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s3");
					doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s4");
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills");
					if (Target.Amount > Actor.FamilyFunds)
					{
						Target.GetRidOfBillInHand(Actor, bBillPickedFromInventory);
						AnimateSim("Exit");
						StandardExit();
						return false;
					}
					Target.DestroyBill(false);
					Actor.ModifyFunds((int)(0 - Target.Amount));
					if (flagUp && !mailbox.FlagUp)
					{
						AnimateSim("Put Flag Down");
					}
					AnimateSim("Exit");
					StandardExit();
					return true;
				}
				return false;
			}

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				return TryMakingBillPayment(false);
			}

			protected override bool RunFromInventory()
			{
				if (!CarrySystem.PickUpFromSimInventory(Actor, Target))
				{
					return false;
				}
				return TryMakingBillPayment(true);
			}
		}

		private sealed class PayAllBills : Interaction<Sim, Bill>
		{
			private sealed class Definition : InteractionDefinition<Sim, Bill, PayAllBills>
			{
				private uint TotalAmountOfAllBills;

				[CompilerGenerated]
				private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate3;

				protected override string GetInteractionName(Sim a, Bill target, InteractionObjectPair interaction)
				{
					return LocalizeString("PayAllBillsText", TotalAmountOfAllBills);
				}

				protected override bool Test(Sim a, Bill target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (Household.RoommateManager.IsNPCRoommate(a))
					{
						return false;
					}
					List<Bill> list = new List<Bill>();
					List<Bill> allBillsInMailboxes = new List<Bill>();
					if (!target.InUse && a.Household == target.OriginatingHousehold)
					{
						uint totalAmountForAllBillsInHousehold = GetTotalAmountForAllBillsInHousehold(a, list, allBillsInMailboxes);
						if (list.Count > 1)
						{
							if (a.FamilyFunds >= totalAmountForAllBillsInHousehold)
							{
								TotalAmountOfAllBills = totalAmountForAllBillsInHousehold;
								return true;
							}
							greyedOutTooltipCallback = () => LocalizeString("InsufficientFamilyFundsToPayAllBills");
						}
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			private bool TryMakingPaymentOfAllBills(bool bBillPickedFromInventory)
			{
				List<Bill> allBills = new List<Bill>();
				List<Bill> allBillsInMailboxes = new List<Bill>();
				uint totalAmountForAllBillsInHousehold = GetTotalAmountForAllBillsInHousehold(Actor, allBills, allBillsInMailboxes);
				if (totalAmountForAllBillsInHousehold <= Actor.FamilyFunds)
				{
					Mailbox mailbox = null;
					if (Mailbox.RouteToMailboxOnHomeLot(Actor, ref mailbox) && mailbox != null)
					{
						return AnimatePayAllBills(mailbox, allBills, bBillPickedFromInventory);
					}
					Target.PutBillAway(Actor, bBillPickedFromInventory);
				}
				return false;
			}

			private bool AnimatePayAllBills(Mailbox mailbox, List<Bill> allBills, bool bBillPickedFromInventory)
			{
				if (Actor.HasExitReason(ExitReason.Canceled))
				{
					Target.PutBillAway(Actor, bBillPickedFromInventory);
					return false;
				}
				MailboxDoor doorOfSim = mailbox.GetDoorOfSim(Actor);
				if (doorOfSim != null && Actor.RouteToSlotAndCheckInUse(mailbox, doorOfSim.Slot))
				{
					CarrySystem.ExitAndKeepHolding(Actor);
					StandardEntry();
					EnterStateMachine("mailbox", "Enter", "x", "bills");
					SetActor("mailbox", mailbox);
					SetActor("wallMailboxes", mailbox);
					SetParameter("IsWallMailbox", mailbox.IsWallMailboxVariant);
					doorOfSim.SetAnimParams(mCurrentStateMachine);
					bool flagUp = mailbox.FlagUp;
					SetParameter("IsFlagAlreadyUp", flagUp);
					SetParameter("IsBillInHand", true);
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s3");
					doorOfSim.SetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills s4");
					doorOfSim.UnsetProductVersionForDoorAnim(mCurrentStateMachine);
					AnimateSim("Pay Bills");
					foreach (Bill allBill in allBills)
					{
						if (Target.Equals(allBill) || !allBill.InUse)
						{
							if (allBill.Amount > Actor.FamilyFunds)
							{
								Target.GetRidOfBillInHand(Actor, bBillPickedFromInventory);
								AnimateSim("Exit");
								StandardExit();
								return false;
							}
							Actor.ModifyFunds((int)(0 - allBill.Amount));
							bool playEffect = Target != allBill;
							allBill.DestroyBill(playEffect);
						}
					}
					if (flagUp && !mailbox.FlagUp)
					{
						AnimateSim("Put Flag Down");
					}
					AnimateSim("Exit");
					StandardExit();
					return true;
				}
				return false;
			}

			protected override bool Run()
			{
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				return TryMakingPaymentOfAllBills(false);
			}

			protected override bool RunFromInventory()
			{
				if (!CarrySystem.PickUpFromSimInventory(Actor, Target))
				{
					return false;
				}
				return TryMakingPaymentOfAllBills(true);
			}
		}

		private const string sLocalizationKey = "Gameplay/Core/Bill";

		private const uint kBillAge = 3040547421u;

		private const uint kBillAmount = 3040547423u;

		public uint Amount;

		public Household OriginatingHousehold;

		private ushort mBillAgeInDays;

		private AlarmHandle mBillsAgeHandle = AlarmHandle.kInvalidHandle;

		private static uint[] mMaterialStateForBillAge = new uint[2]
		{
			ResourceUtils.HashString32("BillsOrange"),
			ResourceUtils.HashString32("BillsRed")
		};

		[Tunable]
		[TunableComment("Sim minutes that the notification will stay on screen. Positive float. Initial GPE Default: 10.0f")]
		private static float kPayBillNotificationDuration = 10f;

		public float CarryRouteToObjectRadius
		{
			get
			{
				return 0.45f;
			}
		}

		public string CarryModelName
		{
			get
			{
				return "bills";
			}
		}

		public static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Core/Bill:" + name, parameters);
		}

		public override void OnStartup()
		{
			if (InWorld && Position == Vector3.OutOfWorld)
			{
				DestroyBill(false);
				return;
			}
			base.OnStartup();
			AddComponent<ItemComponent>(new object[1] { ItemComponent.SimAndMailboxInventoryItem });
			AddFlags(FlagField.DoesNotStack);
			AddInteraction(PayBill.Singleton);
			AddInteraction(PayAllBills.Singleton);
			AddInventoryInteraction(PayBill.Singleton);
			AddInventoryInteraction(PayAllBills.Singleton);
		}

		public override string ToTooltipString()
		{
			return LocalizeString("BillAmount", Amount);
		}

		public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
		{
			return new SimpleTextTooltip(ToTooltipString());
		}

		public override ThumbnailKey GetThumbnailKey()
		{
			if (mBillAgeInDays > 0 && mBillAgeInDays <= mMaterialStateForBillAge.Length)
			{
				uint matState = mMaterialStateForBillAge[mBillAgeInDays - 1];
				ResourceKey objectDescKey = new ResourceKey(ResourceUtils.XorFoldHashString32("bills"), 23466547u, 1u);
				return new ThumbnailKey(objectDescKey, ThumbnailSize.Medium, 0u, matState);
			}
			return new ThumbnailKey(GetResourceKey(), ThumbnailSize.Medium);
		}

		public override bool CanBeSold()
		{
			return false;
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			return false;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			return false;
		}

		public static uint GetTotalAmountForAllBillsInHousehold(Sim sim, List<Bill> allBills, List<Bill> allBillsInMailboxes)
		{
			return GetTotalAmountForAllBillsInHousehold(sim, allBills, allBillsInMailboxes, new List<Bill>());
		}

		public static uint GetTotalAmountForAllBillsInHousehold(Sim sim, List<Bill> allBills, List<Bill> allBillsInMailboxes, List<Bill> allBillsInSimInventory)
		{
			uint num = 0u;
			if (allBills == null)
			{
				allBills = new List<Bill>();
			}
			if (allBillsInMailboxes == null)
			{
				allBillsInMailboxes = new List<Bill>();
			}
			if (allBillsInSimInventory == null)
			{
				allBillsInSimInventory = new List<Bill>();
			}
			Bill[] objects = sim.LotHome.GetObjects<Bill>();
			foreach (Bill bill in objects)
			{
				num += bill.Amount;
				allBills.Add(bill);
			}
			Mailbox mailboxOnHomeLot = Mailbox.GetMailboxOnHomeLot(sim);
			if (mailboxOnHomeLot != null)
			{
				foreach (Bill item in mailboxOnHomeLot.Inventory.FindAll<Bill>(false))
				{
					num += item.Amount;
					allBills.Add(item);
					allBillsInMailboxes.Add(item);
				}
			}
			foreach (Sim sim2 in sim.Household.Sims)
			{
				foreach (Bill item2 in sim2.Inventory.FindAll<Bill>(false))
				{
					num += item2.Amount;
					allBills.Add(item2);
					allBillsInSimInventory.Add(item2);
				}
			}
			foreach (Bill item3 in sim.Household.SharedFamilyInventory.Inventory.FindAll<Bill>(false))
			{
				num += item3.Amount;
				allBills.Add(item3);
			}
			return num;
		}

		public static List<Bill> GetAllBillsInMailbox(Lot lot)
		{
			List<Bill> list = new List<Bill>();
			Mailbox[] objects = lot.GetObjects<Mailbox>();
			foreach (Mailbox mailbox in objects)
			{
				foreach (Bill item in mailbox.Inventory.FindAll<Bill>(false))
				{
					list.Add(item);
				}
			}
			return list;
		}

		private void BillMaterialChangeCallback()
		{
			mBillAgeInDays++;
			if (mBillAgeInDays == 1)
			{
				SetMaterial("BillsOrange");
				return;
			}
			if (mBillAgeInDays == 2)
			{
				if (OriginatingHousehold != null && OriginatingHousehold.IsActive)
				{
					if (OriginatingHousehold.FamilyFunds >= Amount)
					{
						string titleText = LocalizeString("BillDueDialogText", Amount);
						StyledNotification.Format notificationFormat = new StyledNotification.Format(titleText, LocalizeString("PayBillNow"), StyledNotification.NotificationStyle.kGameMessageNegative);
						notificationFormat.mCloseable = true;
						notificationFormat.mTimeout = kPayBillNotificationDuration;
						PayBillNotification.Show(notificationFormat, this);
					}
					else
					{
						string titleText2 = LocalizeString("BillDueDialogText", Amount);
						StyledNotification.Format format = new StyledNotification.Format(titleText2, ObjectId, StyledNotification.NotificationStyle.kGameMessageNegative);
						StyledNotification.Show(format);
					}
				}
				SetMaterial("BillsRed");
				return;
			}
			string titleText3 = LocalizeString("RepomanDialogText");
			if (OriginatingHousehold != null)
			{
				if (OriginatingHousehold.IsActive)
				{
					StyledNotification.Format format2 = new StyledNotification.Format(titleText3, ObjectId, StyledNotification.NotificationStyle.kGameMessageNegative);
					StyledNotification.Show(format2);
				}
				if (OriginatingHousehold.LotHome != null && OriginatingHousehold.IsActive)
				{
					OriginatingHousehold.DelinquentFunds += (int)Amount;
					Repoman instance = Repoman.Instance;
					if (instance != null)
					{
						instance.MakeServiceRequest(OriginatingHousehold.LotHome, true, ObjectGuid.InvalidObjectGuid);
					}
				}
			}
			DestroyBill();
		}

		public static void DestroyAllBillsForHousehold(Sim sim, Lot oldLot)
		{
			if (sim != null)
			{
				List<Bill> list = new List<Bill>();
				GetTotalAmountForAllBillsInHousehold(sim, list, null);
				foreach (Bill item in list)
				{
					item.DestroyBill(false);
				}
			}
			if (oldLot == null)
			{
				return;
			}
			List<Bill> allBillsInMailbox = GetAllBillsInMailbox(oldLot);
			Bill[] objects = oldLot.GetObjects<Bill>();
			foreach (Bill bill in objects)
			{
				bill.DestroyBill(false);
			}
			foreach (Bill item2 in allBillsInMailbox)
			{
				item2.DestroyBill(false);
			}
		}

		public void DestroyBill()
		{
			DestroyBill(true);
		}

		public void DestroyBill(bool playEffect)
		{
			if (InWorld && playEffect)
			{
				VisualEffect.FireOneShotEffect("bills", this, Slot.FXJoint_0, VisualEffect.TransitionType.SoftTransition);
			}
			RemoveAlarm(mBillsAgeHandle);
			mBillsAgeHandle = AlarmHandle.kInvalidHandle;
			if (OriginatingHousehold != null && OriginatingHousehold.Sims != null && OriginatingHousehold.Sims.Count > 0)
			{
				Mailbox mailboxOnHomeLot = Mailbox.GetMailboxOnHomeLot(OriginatingHousehold.Sims[0]);
				if (mailboxOnHomeLot != null)
				{
					mailboxOnHomeLot.TryRemoveBill(this);
				}
			}
			Destroy();
		}

		public void GetRidOfBillInHand(Sim actor, bool bPutInInventory)
		{
			if (actor != null && actor.CarryStateMachine == null)
			{
				CarrySystem.EnterWhileHolding(actor, this);
				PutBillAway(actor, bPutInInventory);
				actor.AddExitReason(ExitReason.CanceledByScript);
			}
		}

		public void PutBillAway(Sim actor, bool bPutInInventory)
		{
			if (actor.CarryStateMachine != null && (!bPutInInventory || !CarrySystem.PutInSimInventory(actor)))
			{
				CarrySystem.PutDown(actor, SurfaceType.Normal, true);
			}
		}

		public void SetAlarmOnNewBill()
		{
			mBillsAgeHandle = AddAlarmRepeating(1f, TimeUnit.Days, BillMaterialChangeCallback, 1f, TimeUnit.Days, "BillMaterialChangeAlarm", AlarmType.AlwaysPersisted);
		}

		public void OnEnteringMailbox()
		{
			SetAlarmOnNewBill();
		}

		public void OnRemovalFromMailbox(Sim actor)
		{
		}

		public void OnTransferComplete(Sim actor)
		{
		}

		public bool CanTransferToVisibleList()
		{
			return true;
		}
	}
}
