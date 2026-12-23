using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Electronics;

public class PhoneCell : Phone, IPhoneCell, IPhone, ICamera, INonPurgeableFromNPCInventory, IHiddenInInventory, INotTransferableOnDeath, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private sealed class MemorizeScene : Interaction<Sim, PhoneCell>
	{
		private sealed class Definition : InteractionDefinition<Sim, PhoneCell, MemorizeScene>
		{
			protected override bool Test(Sim a, PhoneCell target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private bool mTookSemaphore;

		protected override bool Run()
		{
			mTookSemaphore = GameStates.WaitForInteractionStateChangeSemaphore(Actor, ExitReason.Default);
			if (!mTookSemaphore)
			{
				return false;
			}
			if (!UIUtils.IsOkayToStartModalDialog())
			{
				return false;
			}
			StandardEntry();
			BeginCommodityUpdates();
			Actor.FadeOut();
			ScreenGrab grab;
			bool flag = ScreenGrabHelper.GrabScreen(out grab, Actor, PaintingStyle.PaintBasic, Skill.GetSkillLevel(Actor, SkillNames.Painting), 0u, ScreenGrabType.Painting, tetherCamera: true);
			Actor.FadeIn();
			EndCommodityUpdates(flag);
			if (flag)
			{
				Actor.MemorizedScene = grab;
			}
			StandardExit();
			return flag;
		}

		protected override bool RunFromInventory()
		{
			return Run();
		}

		public override void Cleanup()
		{
			if (mTookSemaphore)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
			}
			base.Cleanup();
		}
	}

	public class TakePhoto : Interaction<Sim, ICamera>, ITakePhotoInteraction
	{
		public class Definition : InteractionDefinition<Sim, ICamera, TakePhoto>, IUsableDuringFire
		{
			private bool mUnderwater;

			public bool Underwater => mUnderwater;

			public Definition()
			{
			}

			protected Definition(bool underwater)
			{
				mUnderwater = underwater;
			}

			protected override bool Test(Sim actor, ICamera target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (mUnderwater && !(actor.Posture is ScubaDiving))
				{
					return false;
				}
				if (isAutonomous)
				{
					return false;
				}
				if (target is Phone phone && !phone.IsUsableBy(actor))
				{
					return false;
				}
				if (actor.Inventory.AmountIn<Photograph>() >= Photography.kMaxPhotosInSimInventory)
				{
					greyedOutTooltipCallback = MessageTooManyPhotos;
					return false;
				}
				if (CameraController.IsMapViewModeEnabled())
				{
					greyedOutTooltipCallback = MapViewGreyedTooltip;
					return false;
				}
				return true;
			}

			private string MapViewGreyedTooltip()
			{
				return LocalizeString("MapViewGreyedOutTooltip");
			}

			public bool TestHelper(Sim actor, ICamera target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return Test(actor, target, isAutonomous, ref greyedOutTooltipCallback);
			}
		}

		public class UnderwaterDefinition : Definition, IScubaDivingInteractionDefinition
		{
			public UnderwaterDefinition()
				: base(underwater: true)
			{
			}

			protected override string GetInteractionName(Sim actor, ICamera target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString(actor.IsFemale, "Gameplay/Skills/ICamera/TakePhoto:InteractionName");
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Electronics/PhoneCell/TakePhoto";

		[Tunable]
		[TunableComment("Units: sim meters; This is the offset in the Y direction added to a sim's position when taking a picture with the underwater camera.")]
		private static float kUnderwaterOffset = 1.3f;

		private bool mFromBlogApp;

		public static readonly InteractionDefinition Singleton = new Definition();

		private bool mFadedOut;

		private bool mTookSemaphore;

		private IGameObject mPhotoDestinationObject;

		private TakePhotoDelegate mOnPhotoTaken;

		private OccupationNames mOccupation;

		private JobId mCompletedJobId;

		private bool mCanFail = true;

		public bool FromBlogApp
		{
			set
			{
				mFromBlogApp = value;
			}
		}

		public bool CanFail
		{
			get
			{
				return mCanFail;
			}
			set
			{
				mCanFail = value;
			}
		}

		public IGameObject PhotoDestinationGameObject
		{
			set
			{
				mPhotoDestinationObject = value;
			}
		}

		public TakePhotoDelegate OnPhotoTakenCallback
		{
			set
			{
				mOnPhotoTaken = value;
			}
		}

		public OccupationNames OccupationName
		{
			set
			{
				mOccupation = value;
			}
		}

		public JobId CompletedJobId
		{
			set
			{
				mCompletedJobId = value;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/Electronics/PhoneCell/TakePhoto:" + name, parameters);
		}

		private static string MessageTooManyPhotos()
		{
			return Photography.LocalizeString(false, "MessageTooManyPhotos");
		}

		private void FadeOut()
		{
			Actor.SetHiddenFlags(HiddenFlags.Everything);
			PlumbBob.HidePlumbBob();
			mFadedOut = true;
		}

		private void FadeIn()
		{
			PlumbBob.ShowPlumbBob();
			Actor.SetHiddenFlags(HiddenFlags.Nothing);
			mFadedOut = false;
		}

		public override void ConfigureInteraction()
		{
			Sim instanceActor = base.InstanceActor;
			if (instanceActor == null)
			{
				return;
			}
			VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(instanceActor);
			if (visitSituation == null)
			{
				return;
			}
			PortfolioActiveCareer.PortfolioPhotoData portfolioPhotoData = visitSituation.PortfolioPhotoData;
			if (portfolioPhotoData != null)
			{
				PortfolioActiveCareer portfolioActiveCareer = portfolioPhotoData.PortfolioActiveCareer;
				if (portfolioActiveCareer != null)
				{
					PhotoDestinationGameObject = portfolioActiveCareer.Portfolio;
					OnPhotoTakenCallback = portfolioPhotoData.OnPhotoTakenCallback;
					OccupationName = portfolioActiveCareer.Guid;
					CompletedJobId = portfolioPhotoData.CompletedJobId;
				}
			}
		}

		public override void Cleanup()
		{
			if (mTookSemaphore)
			{
				GameStates.ReleaseInteractionStateChangeSemaphore();
			}
			if (mFadedOut)
			{
				FadeIn();
			}
			base.Cleanup();
		}

		protected override bool Run()
		{
			uint skillLevel = Skill.GetSkillLevel(Actor, SkillNames.Photography);
			bool flag = base.InteractionDefinition is Definition definition && definition.Underwater;
			mTookSemaphore = GameStates.WaitForInteractionStateChangeSemaphore(Actor, ExitReason.Default);
			if (!mTookSemaphore)
			{
				return false;
			}
			if (!UIUtils.IsOkayToStartModalDialog())
			{
				return false;
			}
			StandardEntry();
			Photography photography = ((Target.CameraTuning.SkillGainMultiplier == 0f) ? null : Actor.SkillManager.GetSkill<Photography>(SkillNames.Photography));
			PaintingStyle defaultStyle = Target.DefaultStyle;
			PhotographSize defaultSize = Target.DefaultSize;
			PaintingStyle paintingStyle = (CanFail ? Photography.FlipCoinForPhotoFailure(photography) : PaintingStyle.Normal);
			bool flag2 = paintingStyle != PaintingStyle.Normal;
			BeginCommodityUpdates();
			FadeOut();
			uint wallsViewMode = LotManager.GetWallsViewMode();
			LotManager.SetWallsViewMode(300u);
			if (flag)
			{
				Actor.SetPosition(Actor.Position + new Vector3(0f, kUnderwaterOffset, 0f));
			}
			bool flag3 = false;
			flag3 = ((!(Target is PhoneFuture) || GameUtils.IsInstalled(ProductVersion.EP9)) ? ScreenGrabHelper.GrabScreen(out var grab, Actor, defaultStyle, skillLevel, ScreenGrabHelper.SizeToFrame(defaultSize), ScreenGrabHelper.SizeToFrame(Target.CameraTuning.MinimumSize), ScreenGrabHelper.SizeToFrame(Target.CameraTuning.MaximumSize), (photography != null || flag) ? ScreenGrabType.Photography : ScreenGrabType.CellPhonePhotography, tetherCamera: true, lockCamera: false, paintingStyle, bForMemory: false) : ScreenGrabHelper.GrabScreen(out grab, Actor, defaultStyle, skillLevel, ScreenGrabHelper.SizeToFrame(PhotographSize.Small), ScreenGrabHelper.SizeToFrame(PhotographSize.Small), ScreenGrabHelper.SizeToFrame(PhotographSize.Small), (photography != null || flag) ? ScreenGrabType.Photography : ScreenGrabType.CellPhonePhotography, tetherCamera: true, lockCamera: false, paintingStyle, bForMemory: false));
			if (flag)
			{
				Actor.SetPosition(Actor.Position - new Vector3(0f, kUnderwaterOffset, 0f));
			}
			LotManager.SetWallsViewMode(wallsViewMode);
			CameraController.FinishTimeLerp();
			FadeIn();
			EndCommodityUpdates(flag3);
			StandardExit();
			if (flag3 && flag2)
			{
				AlarmManager.Global.AddAlarm(0.5f, TimeUnit.Minutes, PlayFailSting, "PlayFailSting", AlarmType.NeverPersisted, null);
			}
			Sim[] objects = Queries.GetObjects<Sim>(Actor.Position, 2f * Photography.Pose.kMaxWaitDistance);
			foreach (Sim sim in objects)
			{
				if (sim.CurrentInteraction is Photography.Pose pose && pose.mPosingForSim == Actor)
				{
					sim.AddExitReason(ExitReason.Finished);
				}
			}
			if (flag3)
			{
				PhotographSize photographSize = ((photography != null || flag) ? Photography.GetPhotographSizeForScreenGrab(grab) : PhotographSize.Tiny);
				SubjectScoringFunctionResult scoreResult = new SubjectScoringFunctionResult();
				SubjectDefinition subject = null;
				int value = 0;
				if (photography != null)
				{
					foreach (ScreenGrabEntity visibleObject in grab.VisibleObjects)
					{
						visibleObject.GetObject();
					}
					ScreenGrabHelper.GetBestSubjectMatchForScreenGrab(Actor, grab, out subject, out scoreResult, yield: true, log: true);
					photography.OnPhotoTakenPreInstantiate(Actor, Target, grab, subject, scoreResult, flag2, out value, out var newSubject, out var firstShotTodayOfSubject);
					if (subject != null && subject.Key != "Nothing")
					{
						CollectionDefinition collection = subject.Collection;
						string name = collection.Name;
						int num = 0;
						int num2 = collection.Subjects.Count;
						int count = collection.Subjects.Count;
						List<SubjectDefinition> list = new List<SubjectDefinition>();
						foreach (SubjectDefinition subject3 in collection.Subjects)
						{
							if (photography.HasCapturedSubject(subject3.Key))
							{
								num++;
								num2--;
							}
							else
							{
								list.Add(subject3);
							}
						}
						string text = null;
						bool flag4 = num2 == 0 && newSubject;
						if (list.Count > 0)
						{
							text = RandomUtil.GetRandomObjectFromList(list).Name;
						}
						string text2 = null;
						string key;
						if (!flag4)
						{
							key = ((newSubject && num2 == 1) ? "PhotoTakenNewSubjectOneSubjectLeft" : ((newSubject && subject.Bonus) ? "PhotoTakenNewSubjectBonus" : (newSubject ? "PhotoTakenNewSubject" : ((!firstShotTodayOfSubject) ? "PhotoTakenNormal" : "PhotoTakenNewToday"))));
						}
						else
						{
							key = "PhotoTakenCompletingCollection";
							text2 = "sting_obj_collect_piece_final";
						}
						string text3 = Photography.LocalizeExcelString("Strings", key, subject.Name, value, name, num, num2, count, text, Photography.kAncientCoinsPerBonusSubjectCaptured);
						if (!string.IsNullOrEmpty(text3))
						{
							if (!string.IsNullOrEmpty(text2))
							{
								Actor.Play3dStingIfSelectable(text2);
							}
							Actor.ShowTNSIfSelectable(text3, StyledNotification.NotificationStyle.kGameMessagePositive, Target.ObjectId);
						}
					}
				}
				string subject2 = null;
				if (subject != null)
				{
					subject2 = subject.Key;
				}
				PhotographInitParameters initData = new PhotographInitParameters(Actor, grab.Key, value, photographSize, grab.Style, subject2, scoreResult, GameUtils.GetCurrentWorld(), mOccupation, mCompletedJobId);
				string instanceNameForPhotographSize = Photograph.GetInstanceNameForPhotographSize(photographSize);
				ProductVersion version = ProductVersion.BaseGame;
				if (photographSize == PhotographSize.SmartPhone || photographSize == PhotographSize.SmartPhoneHorizontal)
				{
					version = ProductVersion.EP9;
				}
				if (GlobalFunctions.CreateObjectOutOfWorld(instanceNameForPhotographSize, version, null, initData) is Photograph photograph)
				{
					if (flag)
					{
						photograph.ShowPhotographTooltip = false;
					}
					if (photography != null)
					{
						photograph.SetPaintingName(subject.Title(scoreResult));
						photography.OnPhotoTakenPostInstantiate(Actor, photograph);
					}
					int costToTakePhoto = Photography.GetCostToTakePhoto(photography, Target, photographSize, grab.Style);
					if (Actor.FamilyFunds >= costToTakePhoto)
					{
						Actor.ModifyFunds(-costToTakePhoto);
					}
					else
					{
						int num3 = costToTakePhoto - Actor.FamilyFunds;
						Actor.ModifyFunds(costToTakePhoto - num3);
						Actor.UnpaidBills += num3;
					}
					photography?.SpentMoneyOnPhotography((uint)costToTakePhoto);
					if (mPhotoDestinationObject != null && mPhotoDestinationObject.HasInventory)
					{
						mPhotoDestinationObject.Inventory.TryToAdd(photograph);
					}
					else if (Target.HasInventory && (!(Target is PhoneFuture) || GameUtils.IsInstalled(ProductVersion.EP9)))
					{
						Target.Inventory.TryToAdd(photograph);
					}
					else
					{
						Actor.Inventory.TryToAdd(photograph);
						if (Actor.Inventory.AmountIn<Photograph>() >= Photography.kMaxPhotosInSimInventory)
						{
							Actor.ShowTNSIfSelectable(MessageTooManyPhotos(), StyledNotification.NotificationStyle.kSystemMessage, Target.ObjectId, Actor.ObjectId);
						}
					}
					EventTracker.SendEvent(new PhotoEvent(Actor, photograph));
					if (mOnPhotoTaken != null)
					{
						mOnPhotoTaken(mPhotoDestinationObject, mCompletedJobId);
					}
					SocialNetworkingSkill socialNetworkingSkill = Actor.SkillManager.GetElement(SkillNames.SocialNetworking) as SocialNetworkingSkill;
					if (mFromBlogApp && socialNetworkingSkill != null && socialNetworkingSkill.HasABlogApp())
					{
						bool flag5 = true;
						if (Actor.Inventory.Contains(photograph) && !Actor.Inventory.TryToRemove(photograph))
						{
							flag5 = false;
						}
						if (flag5)
						{
							ResourceKey pictureKey = photograph.PictureKey;
							socialNetworkingSkill.AddPhotoToBlog(pictureKey, photograph.Size, photograph.ObjectId);
							BlogAppModel.ShowBlogAppDialog(Actor);
						}
					}
				}
				if (flag)
				{
					EventTracker.SendEvent(EventTypeId.kTakenUnderwaterCamera, Actor, Target);
				}
			}
			return flag3;
		}

		private void PlayFailSting()
		{
			if (!(Target is PhoneSmart))
			{
				Actor.Play3dStingIfSelectable("ui_photo_sting_bad");
			}
		}

		protected override bool RunFromInventory()
		{
			return Run();
		}
	}

	protected const uint kInvalidRingtoneKey = uint.MaxValue;

	private const uint kCellPhoneRingtoneIdKey = 163509886u;

	private const uint kCellPhoneSilencedKey = 163511539u;

	[Tunable]
	private static CameraTuning kCameraTuning = new CameraTuning();

	protected PhotographSize mDefaultSize = PhotographSize.Small;

	protected PaintingStyle mDefaultStyle = PaintingStyle.PhotoPlain;

	public bool Silenced;

	public uint RingtoneId = uint.MaxValue;

	public virtual CameraTuning CameraTuning => kCameraTuning;

	public override PhoneType PhoneType => PhoneType.CellPhone;

	public override ProductVersion ProductVersion => ProductVersion.BaseGame;

	public override string HandsetObjectName => "PhoneCell";

	public override string InteractionEffect => "";

	public override string RepairEffect => "";

	public override string TextingEffect => "";

	public override string TextingReceiveEffect => "";

	public override string TextingSendEffect => "";

	public IGameObject Owner
	{
		get
		{
			ItemComponent itemComp = base.ItemComp;
			if (itemComp != null && itemComp.InventoryParent != null)
			{
				return itemComp.InventoryParent.Owner;
			}
			return null;
		}
	}

	public override Lot LotPhoneIsOn => Owner?.LotCurrent;

	public override Vector3 Position => Owner?.Position ?? base.Position;

	public InteractionDefinition TakePhotoSingleton => TakePhoto.Singleton;

	public PaintingStyle DefaultStyle
	{
		get
		{
			return mDefaultStyle;
		}
		set
		{
			mDefaultStyle = value;
		}
	}

	public PhotographSize DefaultSize
	{
		get
		{
			return mDefaultSize;
		}
		set
		{
			mDefaultSize = value;
		}
	}

	public override string GetTextingEffect()
	{
		return "";
	}

	public override string GetInteractionEffect()
	{
		return "";
	}

	public override void OnStartup()
	{
		if (RingtoneId == uint.MaxValue)
		{
			RingtoneId = 0u;
			if (Phone.sRingtones != null && Phone.sRingtones.Count > 1)
			{
				int num = RandomUtil.GetInt(Phone.sRingtones.Count - 2);
				foreach (KeyValuePair<uint, RingtoneData> sRingtone in Phone.sRingtones)
				{
					if (sRingtone.Key != 0)
					{
						if (num == 0)
						{
							RingtoneId = sRingtone.Key;
							break;
						}
						num--;
					}
				}
			}
		}
		AddComponent<ItemComponent>(new object[1] { ItemComponent.SimInventoryItem });
		AddFlags(FlagField.DoesNotStack);
		AddPhoneSpecificInteractions();
		AddInventoryInteraction(CallTurnInOpportunity.Singleton);
		AddInventoryInteraction(AnswerPhone.Singleton);
		AddInventoryInteraction(CallChat.Singleton);
		AddInventoryInteraction(CallInviteOver.Singleton);
		AddInventoryInteraction(CallInviteToLot.DateSingleton);
		AddInventoryInteraction(CallInviteToLot.Singleton);
		AddInventoryInteraction(CallInviteOverChessOpponent.Singleton);
		AddInventoryInteraction(CallInviteOverSparTournamentChallenger.Singleton);
		AddInventoryInteraction(CallInviteOverSoccerOpponent.Singleton);
		AddInventoryInteraction(CallEverybodyHome.Singleton);
		AddInventoryInteraction(CallCheckUpOnWork.Singleton);
		AddInventoryInteraction(CallPolice.Singleton);
		AddInventoryInteraction(CallFirefighters.Singleton);
		AddInventoryInteraction(CallForServices.Singleton);
		AddInventoryInteraction(CallThrowParty.Singleton);
		AddInventoryInteraction(CallThrowOffLotParty.OffLotSingleton);
		if (GameUtils.IsInstalled(ProductVersion.EP9))
		{
			AddInventoryInteraction(SendChatText.Singleton);
			AddInventoryInteraction(SendInsultText.Singleton);
			AddInventoryInteraction(SendPictureText.Singleton);
			AddInventoryInteraction(SendSecretAdmirerText.Singleton);
			AddInventoryInteraction(SendBreakUpText.Singleton);
			AddInventoryInteraction(SendWooHootyText.Singleton);
			AddInventoryInteraction(CallInviteOverVisitorsToGraduation.Singleton);
		}
		AddInventoryInteraction(CallToQuitWork.Singleton);
		AddInventoryInteraction(CallToRetire.Singleton);
		AddInventoryInteraction(CallToTakeUnpaidTimeOff.Singleton);
		AddInventoryInteraction(IgnoreCall.Singleton);
		AddInventoryInteraction(CallToMove.Singleton);
		AddInventoryInteraction(CallTravel.Singleton);
		AddInventoryInteraction(CallReturnHome.Singleton);
		AddInventoryInteraction(CallCheckRealEstate.Singleton);
		AddInventoryInteraction(CallMoveVacationHomeLot.Singleton);
		AddInventoryInteraction(CallSellVacationHomeLot.Singleton);
		AddInventoryInteraction(CallInviteOver.InviteHouseholdFromPhone);
		AddInventoryInteraction(ChangeRingtone.Singleton);
		AddInventoryInteraction(SilenceUnsilenceCellPhone.Singleton);
		AddInventoryInteraction(MemorizeScene.Singleton);
		AddInventoryInteraction(TeleportHome.Singleton);
		AddInventoryInteraction(CallPurchaseLocationHome.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP1))
		{
			AddInventoryInteraction(CallChatForeign.Singleton);
			AddInventoryInteraction(CallInviteOverForeignVisitors.Singleton);
		}
		AddInventoryInteraction(CallRegisterAsSelfEmployed.Singleton);
		AddInventoryInteraction(CallFollowUpByPhone.Singleton);
		AddInventoryInteraction(CallFollowUpInPerson.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP3))
		{
			AddInventoryInteraction(CallBandToLocation.Singleton);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP4))
		{
			AddInventoryInteraction(CallEnrollBoardingSchool.Singleton);
			AddInventoryInteraction(CallRemoveFromBoardingSchool.Singleton);
			AddInventoryInteraction(CallPrank.Singleton);
		}
		AddInventoryInteraction(CallToAdoptPet.Singleton);
		AddInventoryInteraction(CallToPutPetUp.Singleton);
		AddInventoryInteraction(CallPassport.Singleton);
		AddInventoryInteraction(CallForSingAGram.Singleton);
		AddInventoryInteraction(CallToCancelSteadyGig.Singleton);
		AddInventoryInteraction(CallChallengePerformanceDuel.Singleton);
		AddInventoryInteraction(CallOnlineGift.Singleton);
		AddInventoryInteraction(CallProtector.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP9))
		{
			AddInventoryInteraction(CallEnrollForUniversityTerm.Singleton);
			AddInventoryInteraction(CallLeaveUniversity.Singleton);
			AddInventoryInteraction(CallToggleRoommateServices.Singleton);
			AddInventoryInteraction(CallChangeRoommateType.Singleton);
			AddInventoryInteraction(CallChangeRoommateCount.Singleton);
		}
		AddInventoryInteraction(CallBecomeResortOwner.Singleton);
		AddInventoryInteraction(CallPurchaseAdditionalHome.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP11))
		{
			AddInventoryInteraction(ChangePhoneType.Singleton);
		}
		PhoneService.RegisterPhone(this);
	}

	protected virtual void AddPhoneSpecificInteractions()
	{
		AddInventoryInteraction(TakePhoto.Singleton);
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		writer.WriteBool(163511539u, Silenced);
		writer.WriteUint32(163509886u, RingtoneId);
		return result;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadBool(163511539u, out Silenced, defaultValue: false);
		reader.ReadUint32(163509886u, out RingtoneId, 0u);
		return result;
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(DEBUG_CreateIncomingCall.Singleton);
	}

	public override void Destroy()
	{
		base.Destroy();
	}

	public virtual void SetRingtoneWithoutAudio(uint key)
	{
		SetRingtone(key, triggerAudio: false);
	}

	public virtual void SetRingtone(uint key)
	{
		SetRingtone(key, triggerAudio: true);
	}

	private void SetRingtone(uint key, bool triggerAudio)
	{
		RingtoneId = key;
		RingtoneData ringtone = Phone.GetRingtone(RingtoneId);
		if (ringtone != null && triggerAudio)
		{
			Audio.StartSound(ringtone.Sound + "_ui", null);
		}
	}

	public virtual uint GetRingtone()
	{
		return RingtoneId;
	}

	protected override SurfaceHeight GetSurfaceHeight()
	{
		return SurfaceHeight.SimInventory;
	}

	protected override void SetHandsetState(bool bHandsetPickedUp)
	{
	}

	protected override bool GetMirrored()
	{
		if (Owner is Sim sim)
		{
			return sim.SimDescription.Handedness == CASAgeGenderFlags.LeftHanded;
		}
		return base.GetMirrored();
	}

	protected override void OnStartRinging()
	{
		RingtoneData ringtone = Phone.GetRingtone(RingtoneId);
		Sim sim = Owner as Sim;
		Tutorialette.TriggerLesson(Lessons.CellPhone, sim);
		if (mRingingEffect == null && ringtone != null)
		{
			mRingingEffect = VisualEffect.Create(ringtone.Vfx);
			if (sim != null)
			{
				mRingingEffect.ParentTo(sim, GetMirrored() ? Sim.FXJoints.LeftThigh : Sim.FXJoints.RightThigh);
			}
			mRingingEffect.Start();
		}
		if (!Silenced)
		{
			if (mRingSound == null && sim != null && ringtone != null)
			{
				mRingSound = new ObjectSound(sim.ObjectId, ringtone.Sound);
				mRingSound.StartLoop();
			}
			NotifyNearbyBirds(Owner.Position);
		}
	}

	public void NotifyOfTextMessage(string szVFX, string szAudioSting)
	{
		if (!(Owner is Sim sim))
		{
			return;
		}
		if (!HandsetPickedUp)
		{
			VisualEffect.FireOneShotEffect(szVFX, sim, GetMirrored() ? Sim.FXJoints.LeftThigh : Sim.FXJoints.RightThigh, VisualEffect.TransitionType.SoftTransition);
		}
		if (!Silenced)
		{
			if (mTextNotifySound == null)
			{
				mTextNotifySound = new ObjectSound(sim.ObjectId, szAudioSting);
				mTextNotifySound.Start(OnStingComplete);
			}
			NotifyNearbyBirds(Owner.Position);
		}
	}

	private void OnStingComplete(uint soundHandle, ulong objId, uint stopReason)
	{
		if (mTextNotifySound != null)
		{
			mTextNotifySound.Stop();
			mTextNotifySound.Dispose();
			mTextNotifySound = null;
		}
	}

	protected override bool RouteToPhone(Sim actor)
	{
		return true;
	}

	public override bool IsUsableBy(Sim a)
	{
		if (Owner is Sim { Posture: var posture } sim && !(posture is ScubaDiving) && !(posture is SittingInBoat))
		{
			return sim == a;
		}
		return false;
	}

	protected override bool IsValid(PhoneCall call)
	{
		Sim targetSim = call.TargetSim;
		if (IsUsableBy(targetSim))
		{
			if (targetSim.SimInRabbitHolePosture)
			{
				return false;
			}
			if (Occupation.SimIsWorkingAtJobOnLot(targetSim, targetSim.LotCurrent))
			{
				return false;
			}
			return true;
		}
		return false;
	}

	public override bool CanBeSold()
	{
		return false;
	}

	protected override bool ShouldSimMoveBeforeUsing()
	{
		return true;
	}

	protected override InteractionTestResult TestPerPhone(ref InteractionInstanceParameters parameters, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (parameters.Actor.LotCurrent != null && parameters.Actor.LotCurrent.IsFireOnLot() && !(parameters.InteractionDefinition is IUsableDuringFire))
		{
			return InteractionTestResult.Common_OnFire;
		}
		return InteractionTestResult.Pass;
	}

	public List<InteractionObjectPair> GetAllInteractionsForSelfInteraction(Sim s)
	{
		int num = -1;
		List<InteractionObjectPair> allInventoryInteractionsForActor = GetAllInventoryInteractionsForActor(s);
		if (allInventoryInteractionsForActor != null)
		{
			for (int i = 0; i < allInventoryInteractionsForActor.Count; i++)
			{
				if (allInventoryInteractionsForActor[i].InteractionDefinition == AnswerPhone.Singleton)
				{
					num = i;
					break;
				}
			}
		}
		if (num != -1)
		{
			allInventoryInteractionsForActor.RemoveAt(num);
		}
		return allInventoryInteractionsForActor;
	}

	public InteractionObjectPair GetCheckSocialStatusInteraction()
	{
		return new InteractionObjectPair(CheckSocialGroups.Singleton, this);
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
