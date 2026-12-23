using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.UI.CAS;
using Sims3.UI.Controller.HUD;
using Sims3.UI.HUD;

namespace Sims3.UI.Hud;

public interface IHudModel
{
	bool CheatsEnabled { get; }

	bool CanEnableBuildBuy { get; }

	Gameflow.GameSpeed CurrentGameSpeed { get; set; }

	string TimeString { get; }

	int TimeStringChangeCounter { get; }

	int CurrentDay { get; }

	float CurrentTime { get; }

	string TimeTooltipString { get; }

	WallMode WallMode { get; set; }

	int LotLevel { get; }

	int RoofLevel { get; }

	FloorGridMode FloorGridMode { get; set; }

	BuildBuyDayNightMode BuildBuyDayNightMode { get; set; }

	bool CurrentHouseholdExists { get; }

	int HouseholdFunds { get; set; }

	int MoodValueMin { get; }

	int MoodValueMax { get; }

	int MoodValueLifetimeRewards { get; }

	float[] MotiveValueMins { get; }

	float[] MotiveValueMaxs { get; }

	string GoHomeButtonTooltip { get; }

	string ViewHomeButtonTooltip { get; }

	ObjectGuid TerrainObjectGuid { get; }

	CASAgeGenderFlags SimAge { get; }

	Zodiac SimZodiacSign { get; }

	List<string> SimFavorites { get; }

	List<UIImage> SimFavoritesImages { get; }

	List<ITraitEntryInfo> SimTraits { get; }

	ITraitEntryInfo SimUniversityGraduateTrait { get; }

	ITraitEntryInfo SimSocialGroupTrait { get; }

	List<ITraitEntryInfo> RobotChips { get; }

	bool RobotSkillsEnabled { get; }

	bool RobotCareerEnabled { get; }

	bool RobotOpportunitiesEnabled { get; }

	bool RobotSocialMotiveEnabled { get; }

	bool RobotFunMotiveEnabled { get; }

	float SimDaysTillAgeUp { get; }

	float SimDaysRemainingInAge { get; }

	string DaysTillAgingUp { get; }

	ulong SimCurrentActiveTrait { get; }

	List<ISkillJournalEntry> SkillPanelEntries { get; }

	List<ISkillJournalEntry> SkillJournalEntries { get; }

	ICelebrityJournalEntry CelebrityJournalEntry { get; }

	uint LowestVisibleCelebrityLevel { get; }

	bool ShowCelebrityButtonGlow { get; }

	Dictionary<IMiniSimDescription, IRelationship> CurrentRelationships { get; }

	ISimDescription TalkedToSimDesc { get; }

	ThumbnailKey TalkedToSimThumbnail { get; }

	List<IUIRewardTrait> CurrentSimsRewardTraits { get; }

	Dictionary<string, List<IUIRewardTrait>> AllAvailableRewardTraits { get; }

	int CurrentLifetimePoints { get; set; }

	int TotalLifetimePoints { get; }

	int kAdditionalInteractionsDisplayed { get; }

	string PostureName { get; }

	bool PostureImplicit { get; }

	UIImage PostureIcon { get; }

	bool IsPostureSocializing { get; }

	bool IsSocializing { get; }

	bool HasPostureBeenCanceled { get; }

	float CareerLastPerformanceChange { get; }

	IOccupationEntry CurrentOccupation { get; }

	IOccupationEntry CurrentSchool { get; }

	GraduationType GraduationType { get; }

	List<IOccupationEntry> CareerHistoryEntries { get; }

	bool SimOnJobLot { get; }

	float CareerHoursTillWork { get; }

	bool ActiveCareerInstalled { get; }

	string RandomStageName { get; }

	List<IDegreeEntry> DegreeHistoryEntries { get; }

	IInventory CurrentSimInventory { get; }

	IInventory SecondaryInventory { get; }

	IInventory FamilyInventory { get; }

	int MaxTripDays { get; }

	int CurrentTripDay { get; }

	int CurrentAncientCoins { get; set; }

	AdventureJournalDialog.IAdventureJournalRelicPageInfo AdventureJournalRelicPageInfo { get; }

	AdventureJournalDialog.IAdventureJournalRelicCollectionPageInfo AdventureJournalRelicCollectionPageInfo { get; }

	List<AdventureJournalDialog.IAdventureJournalAboutPageInfo> AdventureJournalAboutPages { get; }

	AdventureJournalDialog.IAdventureJournalTombStatsPageInfo AdventureJournalTombStatsPageInfo { get; }

	List<IUIAdventureReward> AllAvailableAdventureRewards { get; }

	ILifeEventManager LifeEventManager { get; }

	Dictionary<int, Season> ThisWeeksHolidays { get; }

	int CurrentFestivalTickets { get; set; }

	List<IUIFestivalTicketReward> AllAvailableFestivalTicketRewards { get; }

	event MinuteChangedCallback MinuteChanged;

	event VoidEventHandler TwelveHourClockSettingChanged;

	event LunarCycleUpdateCallback LunarUpdate;

	event LotChangedCallback LotChanged;

	event WallModeChangedCallback WallModeChanged;

	event SimChangedCallback SimChanged;

	event SimChangedCallback SimAppearanceChanged;

	event HouseholdChangedCallback HouseholdChanged;

	event VisitorsChangedCallback VisitorsChanged;

	event SimStateChangedCallback SimMoodChanged;

	event SimStateChangedCallback SimMoodValueChanged;

	event SimStateChangedCallback SimMotivesChanged;

	event SimStateChangedCallback SimCelebrityInfoChanged;

	event SimChangedCallback SimAgeChanged;

	event SimChangedCallback SimNameChanged;

	event RefreshCurrentSimInfoSkewerCallback RefreshCurrentSimInfoSkewer;

	event SimWorldChangedCallback SimCurrentWorldChanged;

	event VoidEventHandler SimDaysPerAgingYearChanged;

	event SimStateChangedCallback SimBuffsChanged;

	event HouseholdFundsChangedCallback HouseholdFundsChanged;

	event HouseholdFundsChangedCallback HouseholdAncientCoinCountChanged;

	event SimLotChangedCallback SimLotChanged;

	event SimRoomChangedCallback SimRoomChanged;

	event SimChangedCallback SimFavoritesChanged;

	event SimChangedCallback LifeEventUpdate;

	event UpdatePhoneIconCallback UpdatePhoneIcon;

	event UpdateTimeAlmanacCallback UpdateTimeAlmanac;

	event SkewerEventChangedCallback SkewerNotificationChanged;

	event TraitsChangedCallback TraitsChanged;

	event TraitUseUpdatedCallback TraitUseUpdated;

	event SkillChangedCallback SkillChanged;

	event SimRelationshipsChangedCallback RelationshipsChanged;

	event RewardTraitsChangedCallback RewardTraitsChanged;

	event LifetimePointsChangedCallback LifetimePointsChanged;

	event InteractionQueueDirtyCallback InteractionQueueDirtied;

	event PostureChangeCallback PostureChanged;

	event AutonomousInteractionCancelledFromUICallback AutonomousInteractionCancelledFromUI;

	event CareerPerformanceCallback CareerPerformanceChanged;

	event CareerUpdatedCallback CareerUpdated;

	event CareerUpdatedCallback JobTrackingUpdated;

	event OccultUpdatedCallback OccultUpdated;

	event OccultUpdatedCallback MagicMotiveChanged;

	event InventoryOwnerChangedCallback CurrentSimInventoryOwnerChanged;

	event InventoryOwnerChangedCallback SecondaryInventoryOwnerChanged;

	event VoidEventHandler ShowCompetitionPanelEvent;

	event VoidEventHandler ShowBotCompetitionPanelEvent;

	event VoidEventHandler HideCompetitionPanelEvent;

	event VoidEventHandler HideBotCompetitionPanelEvent;

	event CompetitionStandingsChanged CompetitionStandingEvent;

	event BotCompetitionStandingsChanged BotCompetitionStandingEvent;

	event CompetitionStandingsChanged TriggerCompetitionProgressBarGlowEvent;

	event BotCompetitionStandingsChanged TriggerBotCompetitionProgressBarGlowEvent;

	event TemperatureWaveChanged TemperatureWaveChanged;

	event VoidEventHandler SeasonTransitioned;

	void Initialize();

	void Shutdown();

	void TransitionToLiveMode();

	void TransitionToBuildMode();

	bool IsGameSpeedLocked();

	bool IsBuildBuyMode();

	void TransitionToBuyMode();

	void TransitionToCASMode();

	bool IsCasState();

	bool IsGameEntryState();

	bool IsPlayFlowState();

	void DisableQuit();

	void EnableQuit();

	void RestoreUIVisibility();

	void DelayNextStateStartup();

	void UnDelayNextStateStartup();

	void LotLevelUp(bool all, bool noRoof);

	void LotLevelDown(bool all);

	void SetBestDisplayLevelForSelectedSim();

	bool CanLevelDown(bool fogEnabled);

	bool CanLevelUp(bool fogEnabled);

	bool CanChangeWallMode();

	void InitializeSimInfo();

	SimInfo GetSimInfo(ObjectGuid objectGuid);

	void UpdateSimInfo(SimInfo info, SimUpdateContext context);

	void RequestRefreshCurrentSimInfoSkewer();

	SimInfo GetCurrentSimInfo();

	bool IsValidFutureWorldCareer();

	bool isSelectedSimAnEP11Robot();

	void GetCurrentSimInfluence(SimInfo info, ref int nerdLevel, ref int rebelLevel, ref int socialiteLevel);

	void SetMotiveValue(MotiveID motive, float value);

	bool SelectSim(ObjectGuid objectGuid);

	string GetCurrentMotiveName(uint motive);

	string GetCurrentMotiveDescription(uint motive);

	void PickGameObject(UIMouseEventArgs eventArgs, ObjectGuid objectGuid);

	void MoveCameraToSim(ObjectGuid objectGuid);

	bool CheckAndMoveCameraToSim(ObjectGuid objectGuid);

	void CenterCameraOnSim(ObjectGuid objectGuid);

	void ChangeVisibilityToSimsLevel(ObjectGuid objectGuid);

	void AttachCameraToSim(ObjectGuid objectGuid);

	void MoveCameraToLot(ObjectGuid objectGuid);

	void MoveCameraToLot(ulong lotId);

	List<SimInfo> GetHouseholdSims();

	List<SimInfo> GetHouseholdHumanSims();

	List<SimInfo> GetHouseholdPets();

	List<SimInfo> GetHouseholdVisitors();

	ISimDescription GetSimDescription();

	PushInteractionErrorCode PushGoHome();

	bool PushGoWork(Vector2 postion);

	bool PushGoSchool(Vector2 postion);

	bool PushGoToActiveJob(Vector2 position);

	Route CreateEmptyRouteForCurrentSim();

	bool IsObjectTerrainMimic(ObjectGuid objectGuid);

	void ShowCellPhoneInteractions(UIMouseEventArgs eventArgs);

	void UpdateCellPhoneIcon(PhoneType phoneType, int colorNum, bool isBroken);

	bool CheckForEmergency(ref string emergencyWarning);

	void ShowGreyedOutTooltip(string textKey, Vector2 position);

	void ShowGreyedOutTooltip(string textKey, Vector2 position, bool overridePieMenuLayerVisibility);

	bool ShouldShowGoHomeButtonForSim(ObjectGuid sim);

	bool ShouldShowFollowNotificationForSim(ObjectGuid sim);

	float GetSimCurrentAgeInDays(ObjectGuid simGuid);

	bool ShouldShowGroupButton(ObjectGuid simGuid);

	bool ShouldShowDateButton(ObjectGuid simGuid);

	void GroupingButtonClicked(ObjectGuid simGuid, UIMouseEventArgs eventArgs);

	bool IsResidentialLotID(ulong lotID);

	bool IsLotUnoccupied(ulong lotID);

	bool IsCelebrityLot(ulong lotID);

	bool LotHasValidInteractions(ulong lotID, ScenePickArgs eventArgs);

	void IncreaseMotiveState(uint motive);

	void DecreaseMotiveState(uint motive);

	void MaxMotiveStates();

	void NextMoodState();

	string GetBuffName(IBuff inBuff);

	string GetBuffDescription(IBuff inBuff);

	IBuff CurrentMotiveBuff(IBuff inBuff);

	void RemoveBuff(IBuff inBuff);

	bool TrySolveBuff(IBuff buff);

	void IncreaseLifetimeHappiness();

	void ChangeRelationship(ISimDescription simDesc, float value);

	void SendSkewerNotfication(SkewerNotificationType type, ObjectGuid simGuid, bool bShow);

	HUDSimImageCache SimImageCache();

	void SimTraitsChanged(ObjectGuid simGuid);

	int GetSimSkillLevel(ObjectGuid simGuid, ulong SkillGuid);

	string GetLocalizedSkillName(ObjectGuid simGuid, ulong SkillGuid);

	List<CollectionRowInfo> GetCollectingInfo(CollectionType type);

	bool HasActiveSimStartedCollections();

	int GetCollectionSkillGuid();

	void GlowClicked();

	void AcceptOpportunity(ObjectGuid simID, ulong oppID);

	void RejectOpportunity(ObjectGuid simID, ulong oppID);

	List<KnownInfo> GetKnownInfo(IMiniSimDescription simDesc);

	List<KnownInfo> GetKnownInfo(IMiniSimDescription curSimDesc, IMiniSimDescription otherSimDesc);

	List<KnownInfo> GetKnownInfoAboutSelf(IMiniSimDescription simDescription);

	string GetLTRRelationshipString(IMiniSimDescription curSimDesc, IMiniSimDescription otherSimDesc);

	IRelationship GetRelationshipWith(ISimDescription simDesc);

	RewardTraitAdditionResult AddRewardTraits(IUIRewardTrait traitsToAdd);

	RewardTraitAdditionResult AddRewardTraits(IUIRewardTrait traitsToAdd, int traitCost);

	bool IsTraitReinforced(ITraitEntryInfo traitInfo);

	bool IsUniversityGraduateTrait(ITraitEntryInfo traitInfo);

	bool IsSocialGroupTrait(ITraitEntryInfo traitInfo);

	bool IsInteractionCancellableByPlayer(ulong interactionID);

	bool CancelInteraction(ulong interactionID);

	void CancelPosture();

	void CancelSocializing();

	List<IInteractionInstance> GetInteractionList();

	IInteractionInstance GetCurrentInteraction();

	bool IsNestedInteractionForCurrentPosture(IInteractionInstance instance);

	bool CurrentSimHasValidInteractionsOn(ObjectGuid objGuid, ScenePickArgs eventArgs);

	bool CurrentSimScubaLotTest(Vector3 worldPos);

	bool CurrentSimHasValidInventoryInteractionsOn(ObjectGuid objGuid, bool isStack);

	void ForwardGameplayClickEvent(ScenePickArgs eventArgs);

	void OnPostureChanged();

	void OnAutonomousInteractionCancelledFromUI();

	void ShowClassScheduleWindow();

	List<UIAcademicCourseInfo> GetClassScheduleForActiveSim();

	void ShowGigScheduleButtonWindow();

	List<UiGigInfo> GetScheduledGigsForActiveSim();

	ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid);

	ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, bool bForceUseSimDescription);

	ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, ThumbnailSize size, int index);

	ThumbnailKey GetThumbnailForGameObject(ObjectGuid objGuid, ThumbnailSize size, int index, bool bForceUseSimDescription);

	ThumbnailKey GetThumbnailForSimDescriptionId(ulong simDescriptionId, ThumbnailSize size, int index);

	Tooltip GetTooltipForInventoryItem(Vector2 mousePosition, WindowBase currMousedOverWindow, ObjectGuid obj, ref Vector2 tooltipPosition);

	void NotifyTooltipHidden(ObjectGuid objGuid);

	void CloseSecondaryInventory();

	void PickObjectFromInventory(UIMouseEventArgs eventArgs, ObjectGuid objGuid, bool isStackOfItems);

	bool CanSellObjs(List<ObjectGuid> objGuids, out int price);

	IInventory GetInventoryForObject(ObjectGuid objGuid);

	IInventory GetInventoryContainingObject(ObjectGuid objGuid);

	bool OpenInventoryContainingObject(ObjectGuid objGuid);

	void RefreshMapTags();

	string LocationIconName(WorldName world);

	string SmallLocationIconName(WorldName world);

	string LocationName(WorldName world);

	string LocationName(WorldName world, bool fullName);

	bool PurchaseAdventureReward(IUIAdventureReward reward, ref ObjectGuid guid);

	int GetVisaLevel(WorldName world);

	void PlayLoadLoopAudio(WorldName world);

	void StopLoadLoopAudio();

	int StartInGameStoreMusicLoopAudio();

	void StopInGameStoreMusicLoopAudio(int prevMusicMode);

	void CaptureLifeEvent();

	List<ITraitEntryInfo> GetAdoptPetTraits(IMiniSimDescription petDesc);

	string GetPetBreedName(IMiniSimDescription petDesc);

	int GetBuyHorseCost(IMiniSimDescription petDesc);

	int GetBreedCost(IMiniSimDescription petDesc);

	void CheckPassportForRecall(SimInfo info);

	void CheckPassportForRecallFromBook(SimInfo info, PASSPORTSLOT slot, bool wasPaused);

	bool HasSimsAvailableForPassport();

	void SendTNSComment(long nucleusId, long postId, string commentText);

	void SendTNSPost(long nucleusId, string commentText);

	void SendTNSPassportMsg(long msgId, string postText);

	string GetPassportPerformTrickText(int trick);

	string GetPassportRespondToShowText(int respondToShowAction);

	string GetPassportGivenGiftText(int gift);

	void ShowIGMTutorial();

	ICompetitionInteractionInstance GetCurrentSimCompetitionInteraction();

	IBotCompetitionInteractionInstance GetCurrentBotCompetitionInteraction();

	void ShowCompetitionPanel();

	void ShowBotCompetitionPanel();

	void HideCompetitionPanel();

	void HideBotCompetitionPanel();

	void UpdateCompetitionStanding(ICompetitionInteractionInstance competitionInstance);

	void UpdateBotCompetitionStanding(IBotCompetitionInteractionInstance competitionInstance);

	void TriggerProgressBarGlow(ICompetitionInteractionInstance competitionInstance);

	void TriggerBotProgressBarGlow(IBotCompetitionInteractionInstance competitionInstance);

	string[,] GetPacesText(string location);

	void ValidateThumbnail(ThumbnailKey thumbKey);

	bool TryParseProductVersion(string name, out ProductVersion value, ProductVersion defaultValue);

	void LoadingScreenDisposed();

	void OnLunarUpdate();

	bool GetIsShareableFromObjectGuid(ObjectGuid guid);

	SimDisplay.WaveTypes GetTemperatureWaveType();

	string GetTemperatureString();

	string GetSeasonDaysLeftString();

	string GetSeasonName(Season season, bool isLower);

	Season GetCurrentSeason();

	bool PurchaseFestivalTicketReward(IUIFestivalTicketReward reward, ref ObjectGuid guid);

	float GradeAPercent();

	float GradeBPercent();

	float GradeCPercent();

	float GradeDPercent();

	bool ShouldShowTimeAlmanacButton();

	void ShowTimeAlmanacDialog();

	void PauseMusic();

	void RestartMusic();

	bool IsRobotMoodEnabled(ulong SimID);

	bool IsRobotMoodEnabled(ObjectGuid guid);

	int GetRobotCurrentQualityLevelInt(ObjectGuid simGuid);

	string GetRobotCurrentQualityLevelString(int botLevel);

	string GetRobotCurrentQualityLevelString(ObjectGuid simGuid);
}
