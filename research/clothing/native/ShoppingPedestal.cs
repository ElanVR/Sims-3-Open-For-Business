using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Misc;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Miscellaneous.Shopping
{
	public abstract class ShoppingPedestal : GameObject, IShoppingPedestal, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		[Persistable]
		public class PedestalRoutingTuningClass
		{
			[TunableComment("Description:  The min range that a Sim will route toward the Pedestal.  Used as a param in the radial route code.")]
			public float kMinRouteRange = 0.5f;

			[TunableComment("Description:  The max range that a Sim will route toward the Pedestal.  Used as a param in the radial route code.")]
			public float kMaxRouteRange = 2f;
		}

		public class View : Interaction<Sim, ShoppingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ShoppingPedestal, View>
			{
				protected override bool Test(Sim a, ShoppingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					IGameObject gameObject = target.CurrentObject();
					if (gameObject == null)
					{
						return false;
					}
					return true;
				}
			}

			[Tunable]
			[TunableComment("Description:  The weighted chance of playing a specific browse reaction. Each number relates to a reaction.  Curious, Agreeable, Disgusted")]
			private static float[] kBrowseReactionWeighting = new float[3] { 1f, 1f, 1f };

			[Tunable]
			[TunableComment("Description:  The duration in Sim minutes a Sim will view the object on a single ShoppingPedestals.")]
			private static float kTimeToSpendViewingSingleObject = 5f;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override ThumbnailKey GetIconKey()
			{
				if (Target.CurrentObject() != null && !(Target.CurrentObject() is Mannequin))
				{
					ThumbnailKey thumbnailKey = Target.CurrentObject().GetThumbnailKey();
					thumbnailKey.mSize = ThumbnailSize.Large;
					return thumbnailKey;
				}
				return base.GetIconKey();
			}

			protected override bool Run()
			{
				bool flag = Target.RouteToPedestal(Actor, false);
				if (flag)
				{
					StandardEntry();
					BeginCommodityUpdates();
					Target.RefreshProductIfNecessary(Actor.SimDescription);
					EnterStateMachine("ShoppingPedestal", "Enter", "x");
					SetParameter("x:Age", Actor.SimDescription.Age);
					flag = PlayBrowseReaction();
					AnimateSim("Exit");
					if (!Actor.IsSelectable)
					{
						PushContinueBrowsingInteraction();
					}
					EndCommodityUpdates(flag);
					StandardExit();
				}
				return flag;
			}

			private bool PlayBrowseReaction()
			{
				bool result = false;
				try
				{
					Actor.LookAtManager.DisableLookAts();
					switch (RandomUtil.GetWeightedIndex(kBrowseReactionWeighting))
					{
					case 0:
						PlayCuriousReaction(null, default(LoopData));
						AnimateSim("Browse Curious");
						result = DoLoop(ExitReason.Default, PlayCuriousReaction, null);
						break;
					case 1:
						PlayAgreeableReaction(null, default(LoopData));
						AnimateSim("Browse Agreeable");
						result = DoLoop(ExitReason.Default, PlayAgreeableReaction, null);
						break;
					case 2:
						PlayDisgustedReaction(null, default(LoopData));
						AnimateSim("Browse Disgusted");
						result = DoLoop(ExitReason.Default, PlayDisgustedReaction, null);
						break;
					}
					if (Actor.HasExitReason(ExitReason.Finished))
					{
						Actor.ClearExitReasons();
					}
				}
				finally
				{
					Actor.LookAtManager.EnableLookAts();
				}
				return result;
			}

			private void PlayCuriousReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingCurious", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private void PlayAgreeableReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingAgreeable", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private void PlayDisgustedReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingDisgusted", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private bool PushContinueBrowsingInteraction()
			{
				ShoppingPedestal[] objects = Queries.GetObjects<ShoppingPedestal>(Target.LotCurrent);
				if (objects == null || objects.Length == 0)
				{
					return false;
				}
				ShoppingPedestal target = objects[RandomUtil.GetInt(objects.Length - 1)];
				Browse continuation = Browse.Singleton.CreateInstance(target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as Browse;
				return Actor.InteractionQueue.TryPushAsContinuation(this, continuation);
			}
		}

		public class Browse : Interaction<Sim, ShoppingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ShoppingPedestal, Browse>
			{
				protected override bool Test(Sim a, ShoppingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					IGameObject gameObject = target.CurrentObject();
					if (gameObject == null)
					{
						return false;
					}
					if (target.InUse)
					{
						return false;
					}
					return true;
				}
			}

			[TunableComment("Description:  The duration in Sim minutes a Sim will continue browsing ShoppingPedestals.")]
			[Tunable]
			private static float kDurationSimWillBrowseShoppingPedestals = 45f;

			[Tunable]
			[TunableComment("Description:  The chance an NPC Sim will purchase an item after finish browsing ShoppingPedestals.")]
			private static float kChanceSimWillPurchaseFromShoppingPedestal = 15f;

			[TunableComment("Description:  The weighted chance of playing a specific browse reaction. Each number relates to a reaction.  Curious, Agreeable, Disgusted")]
			[Tunable]
			private static float[] kBrowseReactionWeighting = new float[3] { 1f, 1f, 1f };

			[Tunable]
			[TunableComment("Description:  The duration in Sim minutes a Sim will view the object on a single ShoppingPedestals.")]
			private static float kTimeToSpendViewingSingleObject = 5f;

			private DateAndTime mTimeSimStartedBrowsing;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				bool flag = Target.RouteToPedestal(Actor, true);
				if (flag)
				{
					if (!PushedAsContinuation)
					{
						mTimeSimStartedBrowsing = SimClock.CurrentTime();
					}
					StandardEntry();
					BeginCommodityUpdates();
					Target.RefreshProductIfNecessary(Actor.SimDescription);
					EnterStateMachine("ShoppingPedestal", "Enter", "x");
					SetParameter("x:Age", Actor.SimDescription.Age);
					flag = PlayBrowseReaction();
					AnimateSim("Exit");
					float num = SimClock.ElapsedTime(TimeUnit.Minutes, mTimeSimStartedBrowsing);
					if (num < kDurationSimWillBrowseShoppingPedestals)
					{
						flag = PushContinueBrowsingInteraction();
					}
					else if (!Actor.IsSelectable)
					{
						TryPushPurchaseFromShoppingPedestal();
					}
					EndCommodityUpdates(flag);
					StandardExit();
				}
				return flag;
			}

			private bool PlayBrowseReaction()
			{
				bool result = false;
				try
				{
					Actor.LookAtManager.DisableLookAts();
					switch (RandomUtil.GetWeightedIndex(kBrowseReactionWeighting))
					{
					case 0:
						PlayCuriousReaction(null, default(LoopData));
						AnimateSim("Browse Curious");
						result = DoLoop(ExitReason.Default, PlayCuriousReaction, null);
						break;
					case 1:
						PlayAgreeableReaction(null, default(LoopData));
						AnimateSim("Browse Agreeable");
						result = DoLoop(ExitReason.Default, PlayAgreeableReaction, null);
						break;
					case 2:
						PlayDisgustedReaction(null, default(LoopData));
						AnimateSim("Browse Disgusted");
						result = DoLoop(ExitReason.Default, PlayDisgustedReaction, null);
						break;
					}
					if (Actor.HasExitReason(ExitReason.Finished))
					{
						Actor.ClearExitReasons();
					}
				}
				finally
				{
					Actor.LookAtManager.EnableLookAts();
				}
				return result;
			}

			private void PlayCuriousReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingCurious", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private void PlayAgreeableReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingAgreeable", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private void PlayDisgustedReaction(StateMachineClient smc, LoopData loopData)
			{
				if (loopData.mLifeTime >= kTimeToSpendViewingSingleObject)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData("ShoppingDisgusted", Actor);
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}

			private bool PushContinueBrowsingInteraction()
			{
				ShoppingPedestal[] objects = Queries.GetObjects<ShoppingPedestal>(Target.LotCurrent);
				if (objects == null || objects.Length == 0)
				{
					return false;
				}
				ShoppingPedestal target = objects[RandomUtil.GetInt(objects.Length - 1)];
				Browse browse = Singleton.CreateInstance(target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as Browse;
				browse.mTimeSimStartedBrowsing = mTimeSimStartedBrowsing;
				return Actor.InteractionQueue.TryPushAsContinuation(this, browse);
			}

			private void TryPushPurchaseFromShoppingPedestal()
			{
				if (RandomUtil.RandomChance(kChanceSimWillPurchaseFromShoppingPedestal) && !(Target is ServoBotPedestal))
				{
					Purchase continuation = Purchase.Singleton.CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer) as Purchase;
					Actor.InteractionQueue.TryPushAsContinuation(this, continuation);
				}
			}
		}

		public class Purchase : Interaction<Sim, ShoppingPedestal>
		{
			private sealed class Definition : InteractionDefinition<Sim, ShoppingPedestal, Purchase>
			{
				protected override bool Test(Sim a, ShoppingPedestal target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					ObjectPedestal objectPedestal = target as ObjectPedestal;
					if (objectPedestal != null)
					{
						IGameObject gameObject = target.CurrentObject();
						if (gameObject != null)
						{
							ItemComponent itemComp = gameObject.ItemComp;
							if (itemComp != null && !itemComp.CanAddToInventory(a.Inventory))
							{
								string localizedString = LocalizeString(a.IsFemale, "CantAddToInventory");
								greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(localizedString);
								return false;
							}
						}
					}
					return target.CustomPurchaseTest(a, isAutonomous, ref greyedOutTooltipCallback);
				}

				protected override string GetInteractionName(Sim actor, ShoppingPedestal target, InteractionObjectPair interaction)
				{
					int objectCostForSim = target.GetObjectCostForSim(actor);
					if (objectCostForSim == 0)
					{
						return LocalizeString("PurchaseNoCost", target.ObjectName);
					}
					return LocalizeString("Purchase", target.ObjectName, objectCostForSim);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			public override ThumbnailKey GetIconKey()
			{
				if (Target.CurrentObject() != null && !(Target.CurrentObject() is Mannequin))
				{
					ThumbnailKey thumbnailKey = Target.CurrentObject().GetThumbnailKey();
					thumbnailKey.mSize = ThumbnailSize.Large;
					return thumbnailKey;
				}
				return base.GetIconKey();
			}

			protected override bool Run()
			{
				if (!Target.RouteToPedestal(Actor, true))
				{
					return false;
				}
				StandardEntry();
				BeginCommodityUpdates();
				EnterStateMachine("ShoppingPedestal", "Enter", "x");
				SetParameter("x:Age", Actor.SimDescription.Age);
				AnimateSim("Purchase");
				bool flag = Target.PurchaseCurrentObjectOnPedestal(Actor);
				if (flag)
				{
					VisualEffect visualEffect = VisualEffect.Create("ep11ShopPurchase_main");
					visualEffect.ParentTo(Target, Target.ObjectSlot);
					visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
				}
				AnimateSim("Exit");
				EndCommodityUpdates(flag);
				StandardExit();
				return true;
			}

			public override void Cleanup()
			{
				base.Cleanup();
			}
		}

		private const string kDefaultGeoState = "pedestal";

		private const string kOnSaleGeoState = "onSale";

		private const string kPurchaseVFXName = "ep11ShopPurchase_main";

		private static readonly string sLocalizationKey = "Gameplay/Objects/Miscellaneous/Shopping/ShoppingPedestal";

		private AlarmHandle mOnSaleAlarmHandle;

		private AlarmHandle mEndSaleAlarmHandle;

		private bool mIsSaleActive;

		[TunableComment("Range: 0-100.  Description: Chance that a sale will happen today.")]
		[Tunable]
		public static float kChanceOfSale = 50f;

		[TunableComment("Range: Sim Minutes.  Description: Time between which the pedestal checks to start a sale may begin.")]
		[Tunable]
		public static int kSaleStartHour = 14;

		[Tunable]
		[TunableComment("Range: Positive Int.  Description: Hours that the sale will be active.")]
		public static int kDurationOfSale = 2;

		[TunableComment("Range: 0-100.  Description: Price discount as a percentage while the sale is active.")]
		[Tunable]
		public static float kPriceDiscountPercentage = 30f;

		public abstract PedestalRoutingTuningClass PedestalRoutingTuning { get; }

		public abstract string ObjectSwapVfxName { get; }

		public abstract Slot ObjectSlot { get; }

		public abstract int ObjectCost { get; }

		public abstract string ObjectName { get; }

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString(sLocalizationKey + ":" + name, parameters);
		}

		private static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, sLocalizationKey + ":" + name, parameters);
		}

		public ShoppingPedestal()
		{
		}

		public override void OnCreation()
		{
			base.OnCreation();
		}

		public override void OnStartup()
		{
			SetupSaleAlarms();
			AddInteraction(View.Singleton);
			AddInteraction(Browse.Singleton);
			AddInteraction(Purchase.Singleton);
		}

		public override void Dispose()
		{
			CleanupSaleAlarms();
			base.Dispose();
		}

		private void SetupSaleAlarms()
		{
			if (!Sims3.SimIFace.Environment.HasEditInGameModeSwitch && mOnSaleAlarmHandle == AlarmHandle.kInvalidHandle)
			{
				mOnSaleAlarmHandle = AddAlarmRepeating(kSaleStartHour, TimeUnit.Minutes, OnSaleCallback, "ShoppingPedestal-OnSale", AlarmType.AlwaysPersisted);
			}
		}

		private void CleanupSaleAlarms()
		{
			RemoveAlarm(mOnSaleAlarmHandle);
			RemoveAlarm(mEndSaleAlarmHandle);
			mOnSaleAlarmHandle = AlarmHandle.kInvalidHandle;
			mEndSaleAlarmHandle = AlarmHandle.kInvalidHandle;
		}

		private void OnSaleCallback()
		{
			if (!mIsSaleActive && RandomUtil.RandomChance(kChanceOfSale))
			{
				SetGeometryState("onSale");
				mIsSaleActive = true;
				if (mEndSaleAlarmHandle == AlarmHandle.kInvalidHandle)
				{
					mEndSaleAlarmHandle = AddAlarm(kDurationOfSale, TimeUnit.Hours, EndSaleCallback, "ShoppingPedestal-EndSale", AlarmType.AlwaysPersisted);
				}
			}
		}

		private void EndSaleCallback()
		{
			RemoveAlarm(mEndSaleAlarmHandle);
			mEndSaleAlarmHandle = AlarmHandle.kInvalidHandle;
			if (mIsSaleActive)
			{
				SetGeometryState("pedestal");
				mIsSaleActive = false;
			}
		}

		public int GetSalePrice(int fullPrice)
		{
			if (!mIsSaleActive)
			{
				return fullPrice;
			}
			return (int)((float)fullPrice * ((100f - kPriceDiscountPercentage) / 100f));
		}

		public virtual bool CustomPurchaseTest(Sim Actor, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (CurrentObject() == null)
			{
				return false;
			}
			if (Actor.IsSelectable && isAutonomous)
			{
				return false;
			}
			if (Actor.FamilyFunds < ObjectCost)
			{
				string localizedString = LocalizeString(Actor.IsFemale, "LackTheSimoleans");
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(localizedString);
				return false;
			}
			return true;
		}

		public virtual bool RefreshProductIfNecessary(SimDescription simDesc)
		{
			return false;
		}

		public virtual IGameObject CurrentObject()
		{
			return GetContainedObject(ObjectSlot);
		}

		public virtual bool PurchaseCurrentObjectOnPedestal(Sim Actor)
		{
			return false;
		}

		protected virtual int GetObjectCostForSim(Sim sim)
		{
			return ObjectCost;
		}

		public virtual void ProcessMovingOnPedestal()
		{
		}

		public virtual bool RouteToPedestal(Sim Actor, bool checkInUse)
		{
			bool flag = true;
			flag = ((!checkInUse) ? Actor.RouteToObjectRadialRange(this, PedestalRoutingTuning.kMinRouteRange, PedestalRoutingTuning.kMaxRouteRange) : Actor.RouteToObjectRadialRangeAndCheckInUse(this, PedestalRoutingTuning.kMinRouteRange, PedestalRoutingTuning.kMaxRouteRange));
			if (flag)
			{
				flag = Actor.RouteTurnToFace(Position);
			}
			return flag;
		}

		public virtual List<InteractionObjectPair> GetProxyInteractions(Sim Actor, IShoppingPedestal pedestal)
		{
			ShoppingPedestal shoppingPedestal = pedestal as ShoppingPedestal;
			List<InteractionObjectPair> list = new List<InteractionObjectPair>();
			if (shoppingPedestal != null)
			{
				list.Add(new InteractionObjectPair(View.Singleton, shoppingPedestal));
				list.Add(new InteractionObjectPair(Browse.Singleton, shoppingPedestal));
				list.Add(new InteractionObjectPair(Purchase.Singleton, shoppingPedestal));
			}
			return list;
		}

		public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
		{
			return false;
		}

		public override bool CanObjBePackedOrSold()
		{
			return true;
		}
	}
}
