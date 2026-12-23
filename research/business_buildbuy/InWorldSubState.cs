using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Moving;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Visa;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.GameEntry;

namespace Sims3.Gameplay;

public abstract class InWorldSubState : StateMachineState
{
	public class AutoVenuPlacementData
	{
		private CommercialLotSubType mVenueType;

		private string mLotAddress;

		private ulong mLotId;

		private LotRotationAngle mLotAngle = LotRotationAngle.kLotRotateAuto;

		private ProductVersion mProductVersion = ProductVersion.EP2;

		public static Dictionary<string, List<AutoVenuPlacementData>> sAutoVenuPlacementData;

		private string mPackageName;

		public CommercialLotSubType VenuType => mVenueType;

		public string LotAddress => mLotAddress;

		public ulong LotId => mLotId;

		public LotRotationAngle LotAngle => mLotAngle;

		public ProductVersion ProductVersion => mProductVersion;

		public string PackageName => mPackageName;

		public AutoVenuPlacementData(XmlDbRow row)
		{
			string typeName = row.GetString("Venu_Name");
			mVenueType = ConvertVenuNameToType(typeName);
			mLotAddress = row.GetString("Lot_Address");
			string angleString = row.GetString("Lot_Rotation");
			mLotAngle = ConvertRotateStrToAngle(angleString);
			string text = row.GetString("Lot_Id");
			text.Trim();
			if (text.Length > 0)
			{
				if (text.StartsWith("0x"))
				{
					mLotId = Convert.ToUInt64(text.Substring(2), 16);
				}
				else
				{
					mLotId = Convert.ToUInt64(text, 10);
				}
			}
			mProductVersion = row.GetEnum("ProductVersion", ProductVersion.EP2);
			mPackageName = row.GetString("PackageName");
		}

		public static void Parse()
		{
			XmlDbData xmlDbData = XmlDbData.ReadData("AutoVenuePlacement");
			foreach (KeyValuePair<string, XmlDbTable> table in xmlDbData.Tables)
			{
				string key = table.Key.ToLower();
				XmlDbTable value = table.Value;
				bool flag = true;
				foreach (XmlDbRow row in value.Rows)
				{
					if (flag)
					{
						flag = false;
						continue;
					}
					if (sAutoVenuPlacementData == null)
					{
						sAutoVenuPlacementData = new Dictionary<string, List<AutoVenuPlacementData>>();
					}
					if (!sAutoVenuPlacementData.ContainsKey(key))
					{
						sAutoVenuPlacementData.Add(key, new List<AutoVenuPlacementData>());
					}
					sAutoVenuPlacementData[key].Add(new AutoVenuPlacementData(row));
				}
			}
		}

		public static void Shutdown()
		{
			sAutoVenuPlacementData = null;
		}

		public static bool HasPlacementDataForWorldName(string worldName)
		{
			if (GetPlacementDataListForWorldName(worldName, out var dataList))
			{
				return dataList.Count > 0;
			}
			return false;
		}

		public static bool GetPlacementDataListForWorldName(string worldName, out List<AutoVenuPlacementData> dataList)
		{
			dataList = null;
			if (sAutoVenuPlacementData == null)
			{
				return false;
			}
			string text = worldName;
			if (worldName.Contains("."))
			{
				text = worldName.Split('.')[0];
			}
			if (text.Contains(" "))
			{
				text = text.Replace(" ", "");
			}
			return sAutoVenuPlacementData.TryGetValue(text.ToLower(), out dataList);
		}

		public static AutoVenuPlacementData GetPlacementDataByWorldName(string worldName, CommercialLotSubType venueType)
		{
			ProductVersion productVersion = ProductVersion.BaseGame;
			AutoVenuPlacementData result = null;
			if (GetPlacementDataListForWorldName(worldName, out var dataList))
			{
				foreach (AutoVenuPlacementData item in dataList)
				{
					if (item.VenuType == venueType && GameUtils.IsInstalled(item.ProductVersion) && item.ProductVersion > productVersion)
					{
						result = item;
						productVersion = item.ProductVersion;
					}
				}
			}
			return result;
		}

		private CommercialLotSubType ConvertVenuNameToType(string typeName)
		{
			CommercialLotSubType value = CommercialLotSubType.kCommercialUndefined;
			ParserFunctions.TryParseEnum(typeName, out value, value);
			return value;
		}

		private LotRotationAngle ConvertRotateStrToAngle(string angleString)
		{
			return angleString.ToLower() switch
			{
				"0" => LotRotationAngle.kLotRotateNone, 
				"90" => LotRotationAngle.kLotRotate90, 
				"180" => LotRotationAngle.kLotRotate180, 
				"270" => LotRotationAngle.kLotRotate270, 
				_ => LotRotationAngle.kLotRotateAuto, 
			};
		}
	}

	protected InWorldState.SubState mReturnState;

	private static int sDelayNextStateStartupCount;

	public InWorldState.SubState ReturnState => mReturnState;

	public virtual bool WillExit => true;

	public InWorldSubState(int stateID, string stateName)
		: base(stateID, stateName)
	{
	}

	public abstract void LoadUI();

	public abstract void UnloadUI();

	public abstract bool OnTriggerDown(UITriggerEventArgs eventArgs);

	public virtual void UpdateReturnState(InWorldState.SubState stateID)
	{
	}

	public static bool IsBuildBuyValid(Lot lot, ref string failReason, bool forEditTown)
	{
		if (lot == null)
		{
			return false;
		}
		if (GameStates.sAlwaysAllowBuildBuy)
		{
			return true;
		}
		if (lot.IsFireOnLot())
		{
			failReason = "Fire";
			return false;
		}
		if (!lot.BuildBuyEnabledOnLot && !World.IsEditInGameFromWBMode() && !forEditTown && !lot.BuildBuyOnThisLotCheatEnabled && !GameObject.IsBuildBuyRestrictedForStageSetup())
		{
			return false;
		}
		if (Burglar.Instance != null)
		{
			Sim simActiveOnLot = Burglar.Instance.GetSimActiveOnLot(lot);
			if (simActiveOnLot != null && ServiceSituation.FindServiceSituationInvolving(simActiveOnLot) is BurglarSituation burglarSituation && !(burglarSituation.Child is BurglarSituation.Leave))
			{
				failReason = "Burglar";
				return false;
			}
		}
		Repoman instance = Repoman.Instance;
		if (instance != null)
		{
			Sim simActiveOnLot2 = instance.GetSimActiveOnLot(lot);
			if (simActiveOnLot2 != null && simActiveOnLot2.LotCurrent == lot && !instance.IsMoveInService)
			{
				failReason = "Repoman";
				return false;
			}
		}
		if (MovingSituation.MovingInProgress)
		{
			failReason = "MoveInProgress";
			return false;
		}
		if (lot.IsMeteorFallingOnLot())
		{
			failReason = "Meteor";
			return false;
		}
		return true;
	}

	public static bool IsEditTownValid(Lot lot, ref string failReason)
	{
		if (MovingSituation.MovingInProgress)
		{
			failReason = "MoveInProgress";
			return false;
		}
		if (ServiceSituation.LeavingToFamilySelection == ServiceSituation.FamilySelectionReason.Reaper)
		{
			failReason = "Death";
			return false;
		}
		if (ServiceSituation.LeavingToFamilySelection == ServiceSituation.FamilySelectionReason.SocialWorker)
		{
			failReason = "SocialWorker";
			return false;
		}
		if (lot == null)
		{
			return true;
		}
		if (Household.IsSomeActiveSimAging || AgeUp.ActiveAgingInteraction)
		{
			failReason = "Aging";
			return false;
		}
		if (OccultImaginaryFriend.AnImaginaryFriendIsTurningReal())
		{
			failReason = "ImaginaryFriend";
			return false;
		}
		if (GrimReaper.Instance != null && (GrimReaper.Instance.IsAnySimActiveOnLot(lot) || GrimReaper.Instance.IsServiceRequested(lot)))
		{
			failReason = "Death";
			return false;
		}
		if (UFOInvasionSituation.DoesUFOInvasionSituationExist())
		{
			failReason = "UFOInvasion";
			return false;
		}
		if (lot.Household != null)
		{
			foreach (SimDescription allSimDescription in lot.Household.AllSimDescriptions)
			{
				if (!allSimDescription.IsEnrolledInBoardingSchool() || allSimDescription.CreatedSim != null)
				{
					if (allSimDescription.CreatedSim != null && allSimDescription.CreatedSim.BuffManager.HasElement(BuffNames.Ensorcelled))
					{
						failReason = "Ensorceled";
						return false;
					}
					if (allSimDescription.DeathStyle != SimDescription.DeathType.None && (!allSimDescription.IsGhost || !allSimDescription.IsPlayableGhost))
					{
						failReason = "Death";
						return false;
					}
				}
			}
		}
		if (SocialWorkerChildAbuse.Instance != null && (SocialWorkerChildAbuse.Instance.IsAnySimActiveOnLot(lot) || SocialWorkerChildAbuse.Instance.IsServiceRequested(lot)))
		{
			Sim simActiveOnLot = SocialWorkerChildAbuse.Instance.GetSimActiveOnLot(lot);
			if (simActiveOnLot != null)
			{
				SocialWorkerChildAbuseSituation situationOfType = simActiveOnLot.GetSituationOfType<SocialWorkerChildAbuseSituation>();
				if (situationOfType != null && situationOfType.OnlyPetsCollected())
				{
					failReason = "SocialWorkerPetPutUp";
					return false;
				}
			}
			failReason = "SocialWorker";
			return false;
		}
		if (SocialWorkerAdoption.Instance != null && (SocialWorkerAdoption.Instance.IsAnySimActiveOnLot(lot) || SocialWorkerAdoption.Instance.IsServiceRequested(lot)))
		{
			failReason = "SocialWorkerAdoption";
			return false;
		}
		if (SocialWorkerPetAdoption.Instance != null && (SocialWorkerPetAdoption.Instance.IsAnySimActiveOnLot(lot) || SocialWorkerPetAdoption.Instance.IsServiceRequested(lot)))
		{
			failReason = "SocialWorkerPetAdoption";
			return false;
		}
		if (SocialWorkerPetPutUp.Instance != null && (SocialWorkerPetPutUp.Instance.IsAnySimActiveOnLot(lot) || SocialWorkerPetPutUp.Instance.IsServiceRequested(lot)))
		{
			failReason = "SocialWorkerPetPutUp";
			return false;
		}
		if (TravelUtil.PlayerMadeTravelRequest)
		{
			failReason = "TravelInProgress";
			return false;
		}
		if (!IsBuildBuyValid(lot, ref failReason, forEditTown: true))
		{
			return false;
		}
		return true;
	}

	public static void DelayNextStateStartup()
	{
		sDelayNextStateStartupCount++;
	}

	public static void UnDelayNextStateStartup()
	{
		if (--sDelayNextStateStartupCount < 0)
		{
			sDelayNextStateStartupCount = 0;
		}
	}

	public override void Startup()
	{
		base.Startup();
		while (sDelayNextStateStartupCount > 0)
		{
			Simulator.Sleep(0u);
		}
		EventTracker.SendEvent(new InWorldSubStateEvent(this, enteringState: true));
	}

	public override void Shutdown()
	{
		EventTracker.SendEvent(new InWorldSubStateEvent(this, enteringState: false));
		base.Shutdown();
	}

	public static void OpportunityDialogCheck()
	{
		DeviceConfig.GetOption("SuppressOpportunityDialogsWarningProducts", out var value);
		uint productFlags = GameUtils.GetProductFlags();
		uint num = productFlags;
		num &= 0xFFF6CAABu;
		if ((num & ~value) != 0)
		{
			uint value2 = 0u;
			DeviceConfig.GetOption("SupressOpportunityDialogs", out value2);
			if (value2 == 0)
			{
				DeviceConfig.SetOption("SuppressOpportunityDialogsWarningProducts", productFlags);
				DeviceConfig.SaveOptions();
			}
			else
			{
				Simulator.AddObject(new OneShotFunctionTask(OpportunityDialogCheckTask));
			}
		}
	}

	public static void OpportunityDialogCheckTask()
	{
		string promptText = Localization.LocalizeString("Ui/Caption/OnLoadWarning/DisableOpportunityDialogs:DisableOpportunityDialogsText");
		string buttonTrue = Localization.LocalizeString("Ui/Caption/OnLoadWarning/DisableOpportunityDialogs:DisableText");
		string buttonFalse = Localization.LocalizeString("Ui/Caption/OnLoadWarning/DisableOpportunityDialogs:EnableText");
		if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
		{
			DeviceConfig.SetOption("SupressOpportunityDialogs", 1u);
		}
		else
		{
			DeviceConfig.SetOption("SupressOpportunityDialogs", 0u);
		}
		DeviceConfig.SetOption("SuppressOpportunityDialogsWarningProducts", GameUtils.GetProductFlags());
		DeviceConfig.SaveOptions();
	}

	public static void EdgeScrollCheck()
	{
		DeviceConfig.GetOption("EdgeScrollingWarning", out var value);
		if (value == 0)
		{
			return;
		}
		DeviceConfig.GetCurrentResolution(out var fullScreen);
		if (fullScreen)
		{
			DeviceConfig.GetOption("EdgeScrolling", out value);
			if (value == 0)
			{
				Simulator.AddObject(new OneShotFunctionTask(EdgeScrollCheckTask));
				return;
			}
			DeviceConfig.SetOption("EdgeScrollingWarning", 0u);
			DeviceConfig.SaveOptions();
		}
	}

	public static void EdgeScrollCheckTask()
	{
		string promptText = Localization.LocalizeString("Ui/Caption/OnLoadWarning/EdgeScroll:EdgeScrollingText");
		string buttonTrue = Localization.LocalizeString("Ui/Caption/OnLoadWarning/EdgeScroll:TurnOnText");
		string buttonFalse = Localization.LocalizeString("Ui/Caption/OnLoadWarning/EdgeScroll:TurnOffText");
		if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
		{
			DeviceConfig.SetOption("EdgeScrolling", 1u);
		}
		else
		{
			DeviceConfig.SetOption("EdgeScrolling", 0u);
		}
		DeviceConfig.SetOption("EdgeScrollingWarning", 0u);
		DeviceConfig.SaveOptions();
	}

	protected void MovingWorldsWizardCheck()
	{
		if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			return;
		}
		Sim sim = PlumbBob.SelectedActor;
		if (sim == null)
		{
			return;
		}
		WorldType currentWorldType = GameUtils.GetCurrentWorldType();
		GreyedOutTooltipCallback callback = InteractionInstance.CreateTooltipCallback(string.Empty);
		if (GameStates.HasNewWorldBeenInstalled() && !GameStates.IsAFreshGame && !GameStates.EnteredInWorldStateFromTravelling && (currentWorldType == WorldType.Base || currentWorldType == WorldType.Downtown) && GameStates.FindValidAdultSim(ref sim) && MovingWorldDialog.AvaliableWorlds() && MovingWorldsModel.ValidateHouseholdFundsForMove(sim) && TravelUtil.CanMoveWorlds(sim, testFamilyPregnancy: true, ref callback))
		{
			string promptText = Localization.LocalizeString("Ui/Caption/MovingDialog:MoveNewWorldNewGameText");
			string buttonTrue = Localization.LocalizeString("Ui/Caption/Global:Yes");
			string buttonFalse = Localization.LocalizeString("Ui/Caption/Global:No");
			if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
			{
				MovingWorldsModel movingWorldsModel = new MovingWorldsModel(sim);
				if (MovingWorldDialog.Show(movingWorldsModel) && movingWorldsModel.WorldName != null && MovingWorldUtil.VerifyWorldMove())
				{
					bool gameSaved = MovingWorldUtil.SaveGameForWorldMove();
					GameStates.WorldMoveRequested = true;
					MovingWorldUtil.TriggerTravelToOtherWorld(sim, movingWorldsModel, gameSaved);
				}
			}
		}
		GameStates.UpdateInstalledWorldList();
	}

	protected void PlaceLotWizardCheck()
	{
		WorldType currentWorldType = GameUtils.GetCurrentWorldType();
		if (GameStates.IsNewGame || (currentWorldType != WorldType.Base && currentWorldType != WorldType.Downtown) || GameStates.PrevInWorldStateId != InWorldState.SubState.None || GameStates.WorldMoveRequested)
		{
			return;
		}
		BinModel.Singleton.PopulateExportBin();
		Dictionary<CommercialLotSubType, string> lotTypesToPrompt = EditTownModel.LotTypesToPrompt;
		if (lotTypesToPrompt.Count == 0)
		{
			return;
		}
		if (BinModel.Singleton.IsClear())
		{
			BinModel.Singleton.PopulateExportBin();
		}
		AutoVenuPlacementData.Parse();
		string text = Localization.LocalizeString("Ui/Caption/GameEntry/PlaceEPLotsWizard:EnterPrompt");
		text += '\n';
		foreach (KeyValuePair<CommercialLotSubType, string> item in lotTypesToPrompt)
		{
			text = text + '\n' + item.Value;
			if (AutoVenuPlacementData.HasPlacementDataForWorldName(World.GetWorldFileName()))
			{
				UIBinInfo lotToPlaceInfo = null;
				UIBinInfo targetLotInfo = null;
				LotRotationAngle lotAngle = LotRotationAngle.kLotRotateAuto;
				List<IExportBinContents> exportBinContents = BinModel.Singleton.ExportBinContents;
				if (FindRequiredEPVenuePlacementInfo(item.Key, exportBinContents, out lotToPlaceInfo, out targetLotInfo, out lotAngle))
				{
					EditTownModel.AddForcedLocationLotToPlace(item.Key, lotToPlaceInfo, targetLotInfo, lotAngle);
				}
			}
		}
		AutoVenuPlacementData.Shutdown();
		if (TwoButtonDialog.Show(text, Localization.LocalizeString("Ui/Caption/GameEntry/PlaceEPLotsWizard:Accept"), Localization.LocalizeString("Ui/Caption/GameEntry/PlaceEPLotsWizard:Decline")))
		{
			EditTownModel.PlaceLotsWizardFlow = true;
			if (!GameStates.IsEditTownState)
			{
				GameStates.TransitionToEditTown();
			}
		}
		else
		{
			EditTownModel.PlaceLotsWizardFlow = false;
			if (!GameStates.IsEditTownState)
			{
				BinModel.Singleton.ClearExportBin();
			}
		}
	}

	private bool FindRequiredEPVenuePlacementInfo(CommercialLotSubType lotSubType, List<IExportBinContents> exportBin, out UIBinInfo lotToPlaceInfo, out UIBinInfo targetLotInfo, out LotRotationAngle lotAngle)
	{
		lotToPlaceInfo = null;
		targetLotInfo = null;
		lotAngle = LotRotationAngle.kLotRotateAuto;
		IEditTownModel editTownModel = Sims3.UI.Responder.Instance.EditTownModel;
		if (editTownModel == null)
		{
			return false;
		}
		AutoVenuPlacementData placementDataByWorldName = AutoVenuPlacementData.GetPlacementDataByWorldName(World.GetWorldFileName(), lotSubType);
		if (placementDataByWorldName == null)
		{
			return false;
		}
		UIBinInfo uIBinInfo = null;
		string packageName = placementDataByWorldName.PackageName;
		foreach (IExportBinContents item in exportBin)
		{
			ExportBinContents exportBinContents = item as ExportBinContents;
			if (exportBinContents.LotType == LotType.Commercial && exportBinContents.CommercialLotSubType == lotSubType && !UIUtils.IsCustomFiltered((ResourceKeyContentCategory)exportBinContents.DownloadType))
			{
				string text = exportBinContents.PackageName.Replace(".package", "");
				if (string.IsNullOrEmpty(packageName) || packageName == text)
				{
					uIBinInfo = exportBinContents.BinInfo;
					break;
				}
			}
		}
		if (uIBinInfo == null)
		{
			return false;
		}
		ulong lotId = placementDataByWorldName.LotId;
		if (lotId == 0)
		{
			return false;
		}
		UIBinInfo uIBinInfo2 = editTownModel.FindHouseholdBinInfo(lotId);
		if (uIBinInfo2 == null)
		{
			uIBinInfo2 = editTownModel.FindLotBinInfo(lotId);
		}
		if (uIBinInfo2 == null)
		{
			uIBinInfo2 = editTownModel.FindCommunityLotBinInfo(lotId);
		}
		if (uIBinInfo2 != null)
		{
			lotToPlaceInfo = uIBinInfo;
			targetLotInfo = uIBinInfo2;
			lotAngle = placementDataByWorldName.LotAngle;
			return true;
		}
		return false;
	}

	public static bool ShouldPlaceRequiredEPVenues()
	{
		if (!GameStates.IsNewGame || GameStates.IsTravelling || World.IsEditInGameFromWBMode() || GameStates.PrevInWorldStateId != InWorldState.SubState.None)
		{
			return false;
		}
		return true;
	}

	private bool CanVenueBePlacedOnLot(UIBinInfo lotToPlace, UIBinInfo targetLot)
	{
		if (lotToPlace == null || targetLot == null)
		{
			return false;
		}
		float num = Math.Max(lotToPlace.LotSizeX, lotToPlace.LotSizeY);
		float num2 = Math.Min(lotToPlace.LotSizeX, lotToPlace.LotSizeY);
		float num3 = Math.Max(targetLot.LotSizeX, targetLot.LotSizeY);
		float num4 = Math.Min(targetLot.LotSizeX, targetLot.LotSizeY);
		if (Math.Round(num) > Math.Round(num3))
		{
			return false;
		}
		if (Math.Round(num2) > Math.Round(num4))
		{
			return false;
		}
		return true;
	}

	protected void PlaceRequiredEPVenues()
	{
		if (!(Sims3.UI.Responder.Instance.EditTownModel is EditTownModel editTownModel))
		{
			return;
		}
		if (!ShouldPlaceRequiredEPVenues())
		{
			EditTownModel.PlaceLotsWizardFlow = false;
			return;
		}
		List<IExportBinContents> list = null;
		if (GameStates.IsMovingWorlds)
		{
			if (GameStates.MovingBinID != 0)
			{
				list = BinModel.Singleton.ExportBinContents;
				BinModel.Singleton.ClearWithoutContentDestroy();
			}
			editTownModel.DirtyWorldBins();
		}
		bool flag = BinModel.Singleton.IsClear();
		if (BinModel.Singleton.IsClear())
		{
			BinModel.Singleton.PopulateExportBin();
		}
		Dictionary<CommercialLotSubType, string> dictionary = new Dictionary<CommercialLotSubType, string>(EditTownModel.LotTypesToPrompt);
		EditTownModel.PlaceLotsWizardFlow = false;
		if (dictionary.Count == 0)
		{
			if (flag)
			{
				BinModel.Singleton.ClearExportBin();
			}
			if (list != null)
			{
				BinModel.Singleton.ExportBinContents = list;
			}
			return;
		}
		AutoVenuPlacementData.Parse();
		if (!AutoVenuPlacementData.HasPlacementDataForWorldName(World.GetWorldFileName()))
		{
			EditTownModel.PlaceLotsWizardFlow = false;
			if (list != null)
			{
				BinModel.Singleton.ExportBinContents = list;
			}
			return;
		}
		editTownModel.SetDelayDirtyLotThumbnails(b: true);
		List<IExportBinContents> exportBinContents = BinModel.Singleton.ExportBinContents;
		foreach (KeyValuePair<CommercialLotSubType, string> item in dictionary)
		{
			UIBinInfo lotToPlaceInfo = null;
			UIBinInfo targetLotInfo = null;
			LotRotationAngle lotAngle = LotRotationAngle.kLotRotateAuto;
			LotPosition position = LotPosition.kLotPositionCenter;
			try
			{
				if (!FindRequiredEPVenuePlacementInfo(item.Key, exportBinContents, out lotToPlaceInfo, out targetLotInfo, out lotAngle))
				{
					continue;
				}
				int rotationCount = 0;
				if (!CanVenueBePlacedOnLot(lotToPlaceInfo, targetLotInfo) || !editTownModel.BeginPlaceLotContents(lotToPlaceInfo, targetLotInfo.LotId, out rotationCount))
				{
					continue;
				}
				if (editTownModel.PlaceLotContents(ref lotAngle, ref position, bShowProgressDialog: false, forceBulldozeSpawners: true))
				{
					if (lotToPlaceInfo.HouseholdId != ulong.MaxValue)
					{
						editTownModel.PlaceFromExportBin(lotToPlaceInfo, targetLotInfo.LotId, PlaceAction.MoveIn);
					}
					editTownModel.EndPlaceLotContents();
				}
				else
				{
					editTownModel.CancelPlaceLotContents();
				}
			}
			catch (Exception)
			{
			}
		}
		AutoVenuPlacementData.Shutdown();
		editTownModel.SetDelayDirtyLotThumbnails(b: false);
		if (flag)
		{
			BinModel.Singleton.ClearExportBin();
		}
		if (list != null)
		{
			BinModel.Singleton.ExportBinContents = list;
		}
		ProgressDialog.Close();
	}
}
