using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.DynamicChallenges;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.OnlineGiftingSystem;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Visa;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;
using Sims3.UI.Store;

namespace Sims3.Gameplay.UI;

public class Responder : IResponder
{
	public delegate ProductVersion StereoDelegate(FavoriteMusicType type);

	public delegate void SpawnWeatherStone();

	public delegate void SpawnTimePortal();

	private static Responder gResponder;

	private BuildBuyModel mBuildBuyModel;

	private IServicesModel mServicesModel;

	private UiLocalizationModel mLocalizationModel;

	private ShoppingModel mShoppingModel;

	private CameraModel mCameraModel;

	private TutorialModel mTutorialManagerModel;

	private StoreUIModel mStoreUIModel;

	private HudModel mHudModel;

	private OptionsModel mOptionsModel;

	private PhotographyModel mPhotographyModel;

	private MainMenuModel mMainMenuModel;

	private EditTownModel mEditTownModel;

	private bool mPieMenuSupressed;

	private static AlarmHandle sOnceAMinuteAlarmHandle = AlarmHandle.kInvalidHandle;

	private ExpenseDialogModel mExpenseDialogModel;

	public ICASModel CASModel => CASLogic.Instance;

	public BuildBuyModel BuildBuyModel
	{
		get
		{
			if (mBuildBuyModel == null)
			{
				mBuildBuyModel = new BuildBuyModel();
			}
			return mBuildBuyModel;
		}
	}

	public IShoppingModel ShoppingModel
	{
		get
		{
			if (mShoppingModel == null)
			{
				mShoppingModel = new ShoppingModel();
			}
			return mShoppingModel;
		}
	}

	public ICareerSelectionModel CareerSelectionModel => Sims3.Gameplay.Careers.CareerSelectionModel.Singleton;

	public IDreamsAndPromisesModel DreamsAndPromisesModel => Sims3.Gameplay.DreamsAndPromises.DreamsAndPromisesModel.Singleton;

	public IServicesModel ServicesModel
	{
		get
		{
			if (mServicesModel == null)
			{
				mServicesModel = new ServicesModel();
			}
			return mServicesModel;
		}
	}

	public UiLocalizationModel UiLocalizationModel
	{
		get
		{
			if (mLocalizationModel == null)
			{
				mLocalizationModel = new UiLocalizationModel();
			}
			return mLocalizationModel;
		}
	}

	public StoreUIModel StoreUIModel
	{
		get
		{
			if (mStoreUIModel == null)
			{
				mStoreUIModel = new StoreUIModel();
			}
			return mStoreUIModel;
		}
	}

	public IOpportunityTrackerModel OpportunityTrackerModel => Sims3.Gameplay.Opportunities.OpportunityTrackerModel.Singleton;

	public ITutorialModel TutorialModel
	{
		get
		{
			if (mTutorialManagerModel == null)
			{
				mTutorialManagerModel = new TutorialModel();
			}
			return mTutorialManagerModel;
		}
	}

	public static Responder Instance => gResponder;

	public ISimClockSpeedModel ClockSpeedModel => Gameflow.SimClockSpeedModel;

	public IBuildModel BuildModel => BuildBuyModel;

	public IBuyModel BuyModel => BuildBuyModel;

	public ILocalizationModel LocalizationModel => UiLocalizationModel;

	public IStoreUIModel StoreUI => StoreUIModel;

	public IContentManagerModel ContentManagerModel => ContentManagerModelImpl.Instance;

	public IMapTagsModel MapTagsModel => Sims3.Gameplay.MapTags.MapTagsModel.Singleton;

	public ICameraModel CameraModel
	{
		get
		{
			if (mCameraModel == null)
			{
				mCameraModel = new CameraModel();
			}
			return mCameraModel;
		}
	}

	public IHudModel HudModel
	{
		get
		{
			if (mHudModel == null)
			{
				mHudModel = new HudModel();
			}
			return mHudModel;
		}
	}

	public IExpenseDialogModel ExpenseDialogModel
	{
		get
		{
			if (mExpenseDialogModel == null)
			{
				mExpenseDialogModel = new ExpenseDialogModel();
			}
			return mExpenseDialogModel;
		}
	}

	public IPlayFlowModel PlayFlowModel => Sims3.Gameplay.PlayFlowModel.Singleton;

	public IBinModel BinModel => Sims3.Gameplay.BinModel.Singleton;

	public IMainMenuModel MainMenuModel
	{
		get
		{
			if (mMainMenuModel == null)
			{
				mMainMenuModel = new MainMenuModel();
			}
			return mMainMenuModel;
		}
	}

	public IEditTownModel EditTownModel
	{
		get
		{
			if (mEditTownModel == null)
			{
				mEditTownModel = new EditTownModel();
			}
			return mEditTownModel;
		}
	}

	public IOptionsModel OptionsModel
	{
		get
		{
			if (mOptionsModel == null)
			{
				mOptionsModel = new OptionsModel();
			}
			return mOptionsModel;
		}
	}

	public ILiveDragHelperModel LiveDragHelperModel => Sims3.Gameplay.UI.LiveDragHelperModel.Singleton;

	public IPhotographyModel PhotographyModel
	{
		get
		{
			if (mPhotographyModel == null)
			{
				mPhotographyModel = new PhotographyModel();
			}
			return mPhotographyModel;
		}
	}

	public IRealEstateModel RealEstateModel => Sims3.Gameplay.UI.RealEstateModel.Instance;

	public IPassportModel PassportModel => Sims3.Gameplay.Passport.PassportModel.Instance;

	public IPassportWizardModel PassportWizard => PassportWizardModel.Instance;

	public IOnlineGiftingWizardModel OnlineGiftingWizardModel => Sims3.Gameplay.OnlineGiftingSystem.OnlineGiftingWizardModel.Instance;

	public IOnlineGiftingModel OnlineGiftingModel => Sims3.Gameplay.OnlineGiftingSystem.OnlineGiftingModel.Instance;

	public IConnectedDialogModel ConnectedDialogModel => Sims3.Gameplay.Passport.ConnectedDialogModel.Instance;

	public IChallengesTabModel ChallengesTabModel => Sims3.Gameplay.DynamicChallenges.ChallengesTabModel.Instance;

	public IAdjustTraitChipModel AdjustTraitChipModel => Sims3.Gameplay.UI.AdjustTraitChipModel.Instance;

	public ISmartphoneModel SmartphoneModel => Sims3.Gameplay.SmartphoneModel.Instance;

	public IBlogAppModel BlogAppModel => Sims3.Gameplay.BlogAppModel.Instance;

	public ITransmorgrifierAppModel TransmorgrifierAppModel => Sims3.Gameplay.TransmorgrifierAppModel.Instance;

	public ISimFinderAppModel SimFinderAppModel => Sims3.Gameplay.SimFinderAppModel.Instance;

	public ICustomizeBabyDNAModel CustomizeBabyDNAModel => Sims3.Gameplay.UI.CustomizeBabyDNAModel.Instance;

	public bool InLiveMode => GameStates.GetInWorldSubState() is LiveModeState;

	public bool IsInMainMenuState => GameStates.IsInMainMenuState;

	public bool InBuildMode => GameStates.IsBuildState;

	public bool InBuyMode => GameStates.IsBuyState;

	public bool InBlueprintMode => GameStates.IsBlueprintState;

	public bool InCasMode => GameStates.IsCasState;

	public bool InEditTownMode => GameStates.IsEditTownState;

	public bool IsGameStatePending => GameStates.IsCurrentlySwitchingSubStates;

	public bool IsGameStateShuttingDown => GameStates.IsGameShuttingDown;

	public bool IsTravelInProgress
	{
		get
		{
			if (!TravelUtil.PlayerMadeTravelRequest)
			{
				return GameStates.IsTravelling;
			}
			return true;
		}
	}

	public bool IsVideoGrabInProgress => VideoGrabHelper.InUse;

	public bool IsQuitting => GameStates.mQuitting;

	public bool SuppressPieMenu
	{
		get
		{
			return mPieMenuSupressed;
		}
		set
		{
			mPieMenuSupressed = value;
		}
	}

	public bool QuitDisabled => GameStates.QuitDisabled;

	public event GameSpeedChangedCallback GameSpeedChanged
	{
		add
		{
			Gameflow.GameSpeedChanged += value;
		}
		remove
		{
			Gameflow.GameSpeedChanged -= value;
		}
	}

	public event VoidEventHandler SimMinuteChanged;

	public event GameStateChangingDelegate GameStateChanging;

	public static void Initialize()
	{
		gResponder = new Responder();
		Sims3.UI.Responder.Instance = gResponder;
	}

	public static void GameStartup()
	{
		InWorldState.InWorldSubStateChanging += InWorldSubStateChanging;
	}

	public static void GameShutdown()
	{
		InWorldState.InWorldSubStateChanging -= InWorldSubStateChanging;
		gResponder.Shutdown();
	}

	private void Shutdown()
	{
		mBuildBuyModel = null;
		mServicesModel = null;
		mShoppingModel = null;
		mCameraModel = null;
		mTutorialManagerModel = null;
		mHudModel = null;
	}

	public static void InitAlarm()
	{
		if (sOnceAMinuteAlarmHandle == AlarmHandle.kInvalidHandle)
		{
			sOnceAMinuteAlarmHandle = AlarmManager.Global.AddAlarmRepeating(1f, TimeUnit.Minutes, FireSimMinuteChanged, 1f, TimeUnit.Minutes, "UI: Once a minute tick.", AlarmType.NeverPersisted, null);
		}
	}

	public static void ShutdownAlarm()
	{
		if (sOnceAMinuteAlarmHandle != AlarmHandle.kInvalidHandle)
		{
			AlarmManager.Global.RemoveAlarm(sOnceAMinuteAlarmHandle);
			sOnceAMinuteAlarmHandle = AlarmHandle.kInvalidHandle;
		}
	}

	public IDreamsAndPromisesModel CreateDreamsAndPromisesModel()
	{
		return Sims3.Gameplay.DreamsAndPromises.DreamsAndPromisesModel.CreateSingleton();
	}

	public void DestroyDreamsAndPromisesModel()
	{
		Sims3.Gameplay.DreamsAndPromises.DreamsAndPromisesModel.DestroySingleton();
	}

	public IMapTagsModel CreateMapTagsModel()
	{
		return Sims3.Gameplay.MapTags.MapTagsModel.CreateSingleton();
	}

	public void DestroyMapTagsModel()
	{
		Sims3.Gameplay.MapTags.MapTagsModel.DestroySingleton();
	}

	public E GetRandomObjectFromList<E>(List<E> list)
	{
		return RandomUtil.GetRandomObjectFromList(list);
	}

	public ProductVersion GetProductVersionForStereoStation(FavoriteMusicType type)
	{
		Type type2 = Type.GetType("Sims3.Gameplay.Objects.Electronics.Stereo,Sims3GameplayObjects");
		string method = "GetProductVersionForMusicType";
		if (!(Delegate.CreateDelegate(typeof(StereoDelegate), type2, method, ignoreCase: false, throwOnBindFailure: false) is StereoDelegate stereoDelegate))
		{
			return ProductVersion.BaseGame;
		}
		return stereoDelegate(type);
	}

	public string GetRelationshipTextForPhonePickerDialog(IMiniSimDescription actorDesc, IMiniSimDescription otherDesc, LongTermRelationshipTypes currentLTR)
	{
		LTRData lTRData = LTRData.Get(currentLTR);
		return lTRData.GetName(actorDesc, otherDesc);
	}

	private static void FireSimMinuteChanged()
	{
		if (Instance.SimMinuteChanged != null)
		{
			Instance.SimMinuteChanged();
		}
	}

	private static void InWorldSubStateChanging(InWorldState.SubState previousState, InWorldState.SubState newState)
	{
		FireGameStateChanging(previousState, newState);
	}

	private static void FireGameStateChanging(InWorldState.SubState previousState, InWorldState.SubState newState)
	{
		if (Instance.GameStateChanging != null)
		{
			Instance.GameStateChanging((Sims3.UI.Responder.GameSubState)previousState, (Sims3.UI.Responder.GameSubState)newState);
		}
	}

	public void DisableQuit()
	{
		GameStates.DisableQuit();
	}

	public void EnableQuit()
	{
		GameStates.EnableQuit();
	}

	public void SendFeaturedItemClickedEvent(IFeaturedStoreItem item)
	{
		EventTracker.SendEvent(new FeaturedItemEvent(EventTypeId.kFeaturedItemClicked, item));
	}

	public void SendFeaturedItemViewedEvent(IFeaturedStoreItem item)
	{
		EventTracker.SendEvent(new FeaturedItemEvent(EventTypeId.kFeaturedItemViewed, item));
	}

	public void SendSharedHolidayGreetingCardPhotoEvent()
	{
		EventTracker.SendEvent(EventTypeId.kSharedHolidayGreetingCardPhoto);
	}

	public void SendBlueprintPlacedEvent()
	{
		EventTracker.SendEvent(EventTypeId.kPlacedBlueprint);
	}

	public void TrySpawnWeatherStone()
	{
		Type type = Type.GetType("Sims3.Gameplay.Objects.Environment.WeatherStone,Sims3GameplayObjects");
		string method = "TrySpawnWeatherStone";
		if (Delegate.CreateDelegate(typeof(SpawnWeatherStone), type, method, ignoreCase: false, throwOnBindFailure: false) is SpawnWeatherStone spawnWeatherStone)
		{
			spawnWeatherStone();
		}
	}

	public void TrySpawnTimePortal()
	{
		Type type = Type.GetType("Sims3.Gameplay.Objects.Miscellaneous.TimePortal,Sims3GameplayObjects");
		string method = "TrySpawnTimePortal";
		if (Delegate.CreateDelegate(typeof(SpawnTimePortal), type, method, ignoreCase: false, throwOnBindFailure: false) is SpawnTimePortal spawnTimePortal)
		{
			spawnTimePortal();
		}
	}
}
