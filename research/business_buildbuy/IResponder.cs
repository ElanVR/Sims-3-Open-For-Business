using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;
using Sims3.UI.Store;

namespace Sims3.UI;

public interface IResponder
{
	IContentManagerModel ContentManagerModel { get; }

	ISimClockSpeedModel ClockSpeedModel { get; }

	IBuildModel BuildModel { get; }

	IBuyModel BuyModel { get; }

	IShoppingModel ShoppingModel { get; }

	ICareerSelectionModel CareerSelectionModel { get; }

	ICASModel CASModel { get; }

	IServicesModel ServicesModel { get; }

	IOpportunityTrackerModel OpportunityTrackerModel { get; }

	ILocalizationModel LocalizationModel { get; }

	IStoreUIModel StoreUI { get; }

	IMapTagsModel MapTagsModel { get; }

	ICameraModel CameraModel { get; }

	ITutorialModel TutorialModel { get; }

	IHudModel HudModel { get; }

	IDreamsAndPromisesModel DreamsAndPromisesModel { get; }

	IPlayFlowModel PlayFlowModel { get; }

	IMainMenuModel MainMenuModel { get; }

	IEditTownModel EditTownModel { get; }

	IBinModel BinModel { get; }

	IOptionsModel OptionsModel { get; }

	ILiveDragHelperModel LiveDragHelperModel { get; }

	IPhotographyModel PhotographyModel { get; }

	IRealEstateModel RealEstateModel { get; }

	IPassportModel PassportModel { get; }

	IOnlineGiftingWizardModel OnlineGiftingWizardModel { get; }

	IOnlineGiftingModel OnlineGiftingModel { get; }

	IPassportWizardModel PassportWizard { get; }

	IConnectedDialogModel ConnectedDialogModel { get; }

	IChallengesTabModel ChallengesTabModel { get; }

	IAdjustTraitChipModel AdjustTraitChipModel { get; }

	ISmartphoneModel SmartphoneModel { get; }

	IBlogAppModel BlogAppModel { get; }

	ITransmorgrifierAppModel TransmorgrifierAppModel { get; }

	ISimFinderAppModel SimFinderAppModel { get; }

	IExpenseDialogModel ExpenseDialogModel { get; }

	ICustomizeBabyDNAModel CustomizeBabyDNAModel { get; }

	bool InLiveMode { get; }

	bool IsInMainMenuState { get; }

	bool InBuildMode { get; }

	bool InBuyMode { get; }

	bool InBlueprintMode { get; }

	bool InCasMode { get; }

	bool InEditTownMode { get; }

	bool IsGameStatePending { get; }

	bool IsGameStateShuttingDown { get; }

	bool IsTravelInProgress { get; }

	bool IsVideoGrabInProgress { get; }

	bool IsQuitting { get; }

	bool SuppressPieMenu { get; set; }

	bool QuitDisabled { get; }

	event GameSpeedChangedCallback GameSpeedChanged;

	event VoidEventHandler SimMinuteChanged;

	event GameStateChangingDelegate GameStateChanging;

	IMapTagsModel CreateMapTagsModel();

	void DestroyMapTagsModel();

	IDreamsAndPromisesModel CreateDreamsAndPromisesModel();

	void DestroyDreamsAndPromisesModel();

	E GetRandomObjectFromList<E>(List<E> list);

	ProductVersion GetProductVersionForStereoStation(FavoriteMusicType type);

	string GetRelationshipTextForPhonePickerDialog(IMiniSimDescription actorDesc, IMiniSimDescription otherDesc, LongTermRelationshipTypes currentLTR);

	void DisableQuit();

	void EnableQuit();

	void SendFeaturedItemClickedEvent(IFeaturedStoreItem itemName);

	void SendFeaturedItemViewedEvent(IFeaturedStoreItem itemName);

	void SendSharedHolidayGreetingCardPhotoEvent();

	void SendBlueprintPlacedEvent();

	void TrySpawnWeatherStone();
}
