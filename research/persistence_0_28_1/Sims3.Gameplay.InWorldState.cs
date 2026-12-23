using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.StoryProgression;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.VideoRecording;
using Sims3.UI;
using Sims3.UI.Dialogs;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;

namespace Sims3.Gameplay
{
	public class InWorldState : StateMachineState, ISocialFeaturesEventListener
	{
		public enum SubState
		{
			LiveMode,
			BuildMode,
			BuyMode,
			CASFullMode,
			CASDresserMode,
			CASMirrorMode,
			CASTattooMode,
			CASStylistMode,
			CASTackMode,
			CASCollarMode,
			CASSurgeryFaceMode,
			CASSurgeryBodyMode,
			ShoppingMode,
			CareerSelectionMode,
			EditTown,
			PlayFlow,
			BlueprintMode,
			CASMermaidMode,
			CABotMode,
			CABEditMode,
			Count,
			None
		}

		public delegate void InWorldSubStateChangingCallback(SubState previousState, SubState newState);

		public delegate void UpdateDebugDisplayPanelTextCallback();

		private const string sLocalizationKey = "Gameplay/InWorldState";

		private const uint kNumStates = 4u;

		private const uint kHUDUiNoDebugging = 1u;

		private const uint KNoHudWithExceptions = 4u;

		private SubState mPrevStateId = SubState.None;

		private SubState mNextStateId = SubState.None;

		private bool mHasNotification;

		private Layout mDebugDisplayPanelLayout;

		private Initializers mPostWorldInitializers;

		private StateMachine mStateMachine;

		private InWorldSubState[] mSubStates = new InWorldSubState[20];

		private bool mEnteredFromTravelling;

		private static bool sStateChangeDialogUp;

		private bool mEnableBuildMode = true;

		private bool mEnableBuyMode = true;

		private uint mToggleState = 1u;

		private OneShotFunctionTask mPostZoomTask;

		private Function mPostZoomFunction;

		public SubState PrevStateId
		{
			get
			{
				return mPrevStateId;
			}
		}

		public SubState NextSubState
		{
			get
			{
				return mNextStateId;
			}
		}

		public bool EnteredFromTravelling
		{
			get
			{
				return mEnteredFromTravelling;
			}
		}

		internal bool IsCurrentlySwitchingSubStates
		{
			get
			{
				if (!sStateChangeDialogUp)
				{
					return mStateMachine.PendingStateId != -1;
				}
				return true;
			}
		}

		internal bool WillExit
		{
			get
			{
				InWorldSubState inWorldSubState = mStateMachine.CurState as InWorldSubState;
				if (inWorldSubState != null)
				{
					return inWorldSubState.WillExit;
				}
				return true;
			}
		}

		internal SubState ReturnState
		{
			get
			{
				if (mStateMachine.CurStateId != 21)
				{
					InWorldSubState inWorldSubState = mStateMachine.CurState as InWorldSubState;
					if (inWorldSubState != null)
					{
						return inWorldSubState.ReturnState;
					}
				}
				return SubState.None;
			}
		}

		public bool EnableBuildMode
		{
			set
			{
				mEnableBuildMode = value;
				HudController.EnableBuildMode = value;
			}
		}

		public bool EnableBuyMode
		{
			set
			{
				mEnableBuyMode = value;
				HudController.EnableBuyMode = value;
			}
		}

		internal InWorldSubState CurrentSubState
		{
			get
			{
				if (mStateMachine.CurStateId >= 0 && mStateMachine.CurStateId < mSubStates.Length)
				{
					return mSubStates[mStateMachine.CurStateId];
				}
				return null;
			}
		}

		public static event InWorldSubStateChangingCallback InWorldSubStateChanging;

		public static event UpdateDebugDisplayPanelTextCallback UpdateDebugDisplayPanelText;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/InWorldState:" + name, parameters);
		}

		public InWorldState()
			: base(4, "In World")
		{
		}

		public override void Startup()
		{
			try
			{
				base.Startup();
				Sims3.Gameplay.UI.Responder.GameStartup();
				mEnteredFromTravelling = GameStates.IsTravelling;
				if (World.IsEditInGameFromWBMode())
				{
					Sims3.Gameplay.Autonomy.Autonomy.DisableMoodContributors = true;
				}
				mStateMachine = StateMachine.Create(1, "InWorld");
				mSubStates[0] = new LiveModeState(GameStates.IsMovingWorlds);
				mSubStates[1] = new BuildModeState();
				mSubStates[2] = new BuyModeState();
				mSubStates[12] = new ShoppingModeState();
				mSubStates[3] = new CASFullModeState();
				mSubStates[4] = new CASDresserModeState();
				mSubStates[5] = new CASMirrorModeState();
				mSubStates[6] = new CASTattooModeState();
				mSubStates[7] = new CASStylistModeState();
				mSubStates[8] = new CASTackModeState();
				mSubStates[9] = new CASCollarModeState();
				mSubStates[10] = new CASSurgeryFaceModeState();
				mSubStates[11] = new CASSurgeryBodyModeState();
				mSubStates[15] = new PlayFlowState();
				mSubStates[14] = new EditTownState();
				mSubStates[16] = new BlueprintModeState();
				mSubStates[17] = new CASMermaidModeState();
				mSubStates[18] = new CABModeState();
				mSubStates[19] = new CABModeEditState();
				InWorldSubState[] array = mSubStates;
				foreach (InWorldSubState state in array)
				{
					mStateMachine.AddState(state);
				}
				StateMachineManager.AddMachine(mStateMachine);
				List<SimDescription> list = null;
				if (GameStates.IsTravelling || GameStates.IsEditingOtherTown)
				{
					try
					{
						CharacterImportOnGameLoad.RemapSimDescriptionIds();
					}
					catch (Exception)
					{
					}
				}
				if (GameStates.IsTravelling)
				{
					GameStates.ImportTravellingHousehold();
				}
				else if (!GameStates.IsEditingOtherTown && GameUtils.GetCurrentWorldType() == WorldType.Base && GameStates.HasTravelData)
				{
					GameStates.ClearTravelStatics();
				}
				mPostWorldInitializers = new Initializers("PostWorldInitializers", this);
				mPostWorldInitializers.Initialize();
				if (GameStates.IsTravelling)
				{
					list = GameStates.PostTravelingFixUp();
				}
				if (GameStates.IsEditingOtherTown)
				{
					GameStates.PostLoadEditTownFixup();
				}
				GameStates.NullEditTownDataDataIfEditingOriginalStartingWorld();
				try
				{
					if (GameUtils.IsAnyTravelBasedWorld())
					{
						if (list != null && AgingManager.NumberAgingYearsElapsed != -1f)
						{
							float yearsGone = GameStates.NumberAgingYearsElapsed - AgingManager.NumberAgingYearsElapsed;
							StoryProgressionService.FixUpAfterTravel(yearsGone, list);
						}
						AgingManager.NumberAgingYearsElapsed = GameStates.NumberAgingYearsElapsed;
					}
				}
				catch (Exception)
				{
				}
				Sims3.SimIFace.Gameflow.GameSpeed value = Sims3.SimIFace.Gameflow.GameSpeed.Pause;
				bool flag = false;
				if (GameStates.StartupState == SubState.LiveMode)
				{
					flag = !GameStates.IsEditingOtherTown && (GameStates.ForceStateChange || !PlayFlowModel.Singleton.GameEntryLive || PlumbBob.SelectedActor != null || GameStates.IsTravelling);
					if (flag)
					{
						value = (Gameflow.sGameLoadedFromWorldFile ? Sims3.SimIFace.Gameflow.GameSpeed.Normal : Gameflow.sPersistedGameSpeed);
					}
				}
				Gameflow.sGameLoadedFromWorldFile = false;
				string text = CommandLine.FindSwitch("speed");
				if (text != null)
				{
					int result;
					if (int.TryParse(text, out result))
					{
						value = (Sims3.SimIFace.Gameflow.GameSpeed)result;
					}
					else
					{
						ParserFunctions.TryParseEnum(text, out value, Sims3.SimIFace.Gameflow.GameSpeed.Normal);
					}
				}
				Gameflow.SetGameSpeed(value, Gameflow.SetGameSpeedContext.GameStates);
				NotificationManager.Load();
				MainMenu.TriggerPendingFsiWorldNotifications();
				if (SocialFeatures.Accounts.IsLoggedIn())
				{
					Notify(0u, 0u, 0L);
				}
				switch (GameStates.StartupState)
				{
				case SubState.LiveMode:
					if (((GameUtils.IsOnVacation() || GameUtils.IsFutureWorld()) && !EditTownModel.IsAnyLotBaseCampStatic()) || !flag)
					{
						GameUtils.EnableSceneDraw(true);
						LoadingScreenController.Unload();
						GotoEditTown();
					}
					else if (flag)
					{
						GotoLiveMode();
					}
					else
					{
						GameUtils.EnableSceneDraw(true);
						LoadingScreenController.Unload();
						GotoPlayFlow();
					}
					break;
				case SubState.EditTown:
					GameUtils.EnableSceneDraw(true);
					LoadingScreenController.Unload();
					GotoEditTown();
					break;
				case SubState.PlayFlow:
					if (!World.IsEditInGameFromWBMode())
					{
						if (PlayFlowModel.PlayFlowEnabled && PlayFlowModel.Singleton.GameEntryLive)
						{
							GotoPlayFlow();
							break;
						}
						GameUtils.EnableSceneDraw(true);
						LoadingScreenController.Unload();
						GotoLiveMode();
					}
					else
					{
						GameUtils.EnableSceneDraw(true);
						LoadingScreenController.Unload();
						GotoLiveMode();
					}
					break;
				}
				if (Gameflow.sShowObjectReplacedWarning)
				{
					SimpleMessageDialog.Show(LocalizeString("Ui/Warning/LoadGame:Warning"), LocalizeString("Ui/Warning/LoadGame:ReplacedObjects"), ModalDialog.PauseMode.PauseSimulator);
					Gameflow.sShowObjectReplacedWarning = false;
				}
			}
			catch (Exception)
			{
			}
		}

		public override void Shutdown()
		{
			base.Shutdown();
			UIManager.SetOverrideCursor(4099u);
			UIManager.BlackBackground(true);
			if (mPostZoomTask != null)
			{
				Simulator.DestroyObject(mPostZoomTask.ObjectId);
				mPostZoomTask = null;
				DoPostZoomFunction();
				mPostZoomFunction = null;
			}
			mToggleState = 1u;
			UpdateUI();
			Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Pause, Gameflow.SetGameSpeedContext.GameStates);
			GameUtils.EnableSceneDraw(false);
			NotificationManager.Unload();
			mHasNotification = false;
			mPostWorldInitializers.Shutdown();
			mPostWorldInitializers = null;
			StateMachineManager.RemoveMachine(mStateMachine);
			Sims3.Gameplay.UI.Responder.GameShutdown();
		}

		public static bool HomeTNSShouldShowInThisState(int state)
		{
			bool result = false;
			switch ((SubState)state)
			{
			case SubState.LiveMode:
			case SubState.BuildMode:
			case SubState.BuyMode:
				result = true;
				break;
			}
			return result;
		}

		public void Notify(uint functionID, uint result, long param)
		{
			try
			{
				switch ((CR_FUNC_ID)functionID)
				{
				case CR_FUNC_ID.CR_FUNC_ID_LOGIN:
					if (SocialFeatures.Accounts.IsLoggedIn() && Sims3.Gameplay.UI.Responder.Instance.OptionsModel.CanShowConnectedTNS())
					{
						NotificationManager instance2 = NotificationManager.Instance;
						if (instance2 != null)
						{
							mHasNotification = true;
							ConnectHomeNotification.Create();
							InGameWallController.SendOfflineTNSMessages();
						}
					}
					break;
				case CR_FUNC_ID.CR_FUNC_ID_LOGOUT:
				{
					NotificationManager instance = NotificationManager.Instance;
					if (instance != null && mHasNotification)
					{
						instance.ClearAllInCategory(NotificationManager.TNSCategory.Connected);
						mHasNotification = false;
					}
					break;
				}
				}
			}
			catch (Exception)
			{
			}
		}

		internal void GotoSubState(SubState stateID)
		{
			mPrevStateId = ((mStateMachine.CurState != null) ? ((SubState)mStateMachine.CurStateId) : SubState.None);
			mNextStateId = stateID;
			if (mStateMachine.CurStateId != 21)
			{
				InWorldSubState inWorldSubState = mStateMachine.CurState as InWorldSubState;
				if (inWorldSubState != null && !inWorldSubState.WillExit)
				{
					mNextStateId = SubState.None;
					return;
				}
			}
			if (SocialFeatures.Accounts.IsLoggedIn())
			{
				uint value = 0u;
				DeviceConfig.GetOption("ReceiveConnectTNS", out value);
				if (HomeTNSShouldShowInThisState((int)mNextStateId) && value != 0)
				{
					NotificationManager instance = NotificationManager.Instance;
					if (instance != null && !mHasNotification)
					{
						mHasNotification = true;
						ConnectHomeNotification.Create();
						InGameWallController.SendOfflineTNSMessages();
					}
				}
				else
				{
					NotificationManager instance2 = NotificationManager.Instance;
					if (instance2 != null && mHasNotification)
					{
						instance2.ClearAllInCategory(NotificationManager.TNSCategory.Connected);
						mHasNotification = false;
					}
				}
			}
			bool flag = mPrevStateId == SubState.BuildMode || mPrevStateId == SubState.BuyMode;
			bool flag2 = mNextStateId == SubState.BuildMode || mNextStateId == SubState.BuyMode;
			if (flag && !flag2)
			{
				Sims3.Gameplay.UI.Responder.Instance.BuildBuyModel.ClearStoreTNSMessages();
			}
			InWorldSubState[] array = mSubStates;
			foreach (InWorldSubState inWorldSubState2 in array)
			{
				if (inWorldSubState2 != null)
				{
					inWorldSubState2.UpdateReturnState(stateID);
				}
			}
			UIManager.GetSceneWindow().CursorID = 0u;
			if (mPrevStateId == SubState.LiveMode)
			{
				mToggleState = 1u;
				UpdateUI();
			}
			if (InWorldSubStateChanging != null)
			{
				InWorldSubStateChanging(mPrevStateId, stateID);
			}
			mStateMachine.SetNextState((int)stateID);
		}

		internal void GotoReturnState()
		{
			if (!IsCurrentlySwitchingSubStates && mStateMachine.CurStateId != 21)
			{
				InWorldSubState inWorldSubState = mStateMachine.CurState as InWorldSubState;
				if (inWorldSubState != null)
				{
					GotoSubState(inWorldSubState.ReturnState);
				}
			}
		}

		internal void GotoBuildMode(Lot lot, EventArgs optionalArgs)
		{
			if (IsCurrentlySwitchingSubStates || !mEnableBuildMode)
			{
				return;
			}
			if (mStateMachine.CurStateId == 2)
			{
				BuyModeState buyModeState = mSubStates[2] as BuyModeState;
				if (buyModeState != null)
				{
					buyModeState.TransitionToBuildMode = true;
				}
			}
			else if (mStateMachine.CurStateId == 16)
			{
				BlueprintModeState blueprintModeState = mSubStates[16] as BlueprintModeState;
				if (blueprintModeState != null)
				{
					blueprintModeState.TransitionToBuildBuyMode = true;
				}
			}
			BuildModeState buildModeState = mSubStates[1] as BuildModeState;
			if (buildModeState != null)
			{
				buildModeState.Lot = lot;
				buildModeState.OptionalArgs = optionalArgs;
			}
			GotoSubState(SubState.BuildMode);
		}

		internal void GotoBuyMode(Lot lot, EventArgs optionalArgs)
		{
			if (IsCurrentlySwitchingSubStates || !mEnableBuyMode)
			{
				return;
			}
			if (mStateMachine.CurStateId == 1)
			{
				BuildModeState buildModeState = mSubStates[1] as BuildModeState;
				if (buildModeState != null)
				{
					buildModeState.TransitionToBuyMode = true;
				}
			}
			else if (mStateMachine.CurStateId == 16)
			{
				BlueprintModeState blueprintModeState = mSubStates[16] as BlueprintModeState;
				if (blueprintModeState != null)
				{
					blueprintModeState.TransitionToBuildBuyMode = true;
				}
			}
			BuyModeState buyModeState = mSubStates[2] as BuyModeState;
			if (buyModeState != null)
			{
				buyModeState.Lot = lot;
				buyModeState.OptionalArgs = optionalArgs;
			}
			GotoSubState(SubState.BuyMode);
		}

		public static bool CanEnableBuildBuy()
		{
			if (GameStates.IsBuildBuyLikeState)
			{
				return true;
			}
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				Lot lotHome = selectedActor.LotHome;
				if (lotHome != null && lotHome.LotType == LotType.Commercial && lotHome.CommercialLotSubType == CommercialLotSubType.kEP1_BaseCamp)
				{
					return false;
				}
			}
			return true;
		}

		internal void GotoBlueprintMode(Lot lot, bool isBuyMode)
		{
			if (IsCurrentlySwitchingSubStates || !mEnableBuyMode || !mEnableBuildMode)
			{
				return;
			}
			BlueprintModeState blueprintModeState = mSubStates[16] as BlueprintModeState;
			if (blueprintModeState != null)
			{
				blueprintModeState.Lot = lot;
				blueprintModeState.IsBuyMode = isBuyMode;
			}
			if (mStateMachine.CurStateId == 1)
			{
				BuildModeState buildModeState = mSubStates[1] as BuildModeState;
				if (buildModeState != null)
				{
					buildModeState.TransitionToBuyMode = true;
				}
				blueprintModeState.UpdateReturnState(buildModeState.ReturnState);
			}
			else if (mStateMachine.CurStateId == 2)
			{
				BuyModeState buyModeState = mSubStates[2] as BuyModeState;
				if (buyModeState != null)
				{
					buyModeState.TransitionToBuildMode = true;
				}
				blueprintModeState.UpdateReturnState(buyModeState.ReturnState);
			}
			GotoSubState(SubState.BlueprintMode);
		}

		internal void GotoPlayFlow()
		{
			GotoSubState(SubState.PlayFlow);
		}

		internal void GotoEditTown()
		{
			switch (mStateMachine.CurStateId)
			{
			case -1:
			case 3:
			case 15:
				GotoSubState(SubState.EditTown);
				break;
			case 1:
				if (Sims3.Gameplay.UI.Responder.Instance.BuildModel.FromGameEntry || PromptedSave())
				{
					GotoSubState(SubState.EditTown);
				}
				break;
			case 2:
				if (Sims3.Gameplay.UI.Responder.Instance.BuildModel.FromGameEntry || PromptedSave())
				{
					GotoSubState(SubState.EditTown);
				}
				break;
			default:
				if (PromptedSave())
				{
					GotoSubState(SubState.EditTown);
				}
				break;
			}
		}

		internal void GotoLiveMode()
		{
			if (IsCurrentlySwitchingSubStates)
			{
				return;
			}
			if (mStateMachine.CurStateId == 14)
			{
				if (PromptedSave())
				{
					GotoSubState(SubState.LiveMode);
				}
			}
			else
			{
				GotoSubState(SubState.LiveMode);
			}
		}

		internal void GotoShoppingMode(Dictionary<string, List<IShoppingUIItem>> storeItemDictionary, List<IShoppingUIRecipe> recipeList, ShoppingRabbitHole.ShoppingFinished finishedCallback, ShoppingRabbitHole.CreateSellableCallback createSellableCallback, Sim curCustomer, Inventory inventory, List<IShopItem> loadedShoppingCart, List<string> savedCart, IShopItem couponItem, bool sortedByDefault)
		{
			ShoppingModeState shoppingModeState = mSubStates[12] as ShoppingModeState;
			if (shoppingModeState != null)
			{
				shoppingModeState.Populate(storeItemDictionary, recipeList, finishedCallback, createSellableCallback, curCustomer, inventory, loadedShoppingCart, savedCart, couponItem, sortedByDefault);
			}
			GotoSubState(SubState.ShoppingMode);
		}

		internal void GotoCASMode(SubState casState)
		{
			GotoSubState(casState);
		}

		public void RegisterEventHandlers()
		{
			World.OnWorldQuitEventHandler += OnWorldQuit;
			SocialFeaturesEventSystem.Instance.RegisterListener(this);
		}

		public void UnregisterEventHandlers()
		{
			World.OnWorldQuitEventHandler -= OnWorldQuit;
		}

		public void InitSceneWindow()
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.TriggerDown += OnTriggerDown;
			}
		}

		public void ShutdownSceneWindow()
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.StopForwardingAllEvents();
			}
		}

		public void LoadUI()
		{
			UpdateUI();
			ResourceKey resKey = ResourceKey.CreateUILayoutKey("DebugDisplayPanel", 0u);
			mDebugDisplayPanelLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.Debug);
			InWorldSubState[] array = mSubStates;
			foreach (InWorldSubState inWorldSubState in array)
			{
				if (inWorldSubState != null)
				{
					inWorldSubState.LoadUI();
				}
			}
			AnimationDebugWindow.Load();
		}

		public void UnloadUI()
		{
			InWorldSubState[] array = mSubStates;
			foreach (InWorldSubState inWorldSubState in array)
			{
				if (inWorldSubState != null)
				{
					inWorldSubState.UnloadUI();
				}
			}
			if (mDebugDisplayPanelLayout != null)
			{
				mDebugDisplayPanelLayout.Shutdown();
				mDebugDisplayPanelLayout.Dispose();
				mDebugDisplayPanelLayout = null;
			}
			AnimationDebugWindow.Unload();
		}

		public static void OnWorldQuit(object sender, EventArgs args)
		{
			GameStates.GotoState(GameState.LeaveInWorld);
		}

		private void MockTriggerDown(WindowBase sender, UITriggerEventArgs eventArgs)
		{
			if (eventArgs.Context == InputContext.kICKeyboard && eventArgs.TriggerCode == 66387968)
			{
				sender.Visible = !sender.Visible;
			}
		}

		internal static void TriggerUpdateDebugDisplayPanelText()
		{
			if (UpdateDebugDisplayPanelText != null)
			{
				UpdateDebugDisplayPanelText();
			}
		}

		internal static bool PromptedSave()
		{
			sStateChangeDialogUp = true;
			if (GameStates.IsBuildBuyLikeState)
			{
				string promptText = Localization.LocalizeString("Ui/Caption/QuitDialog:PromptEditTownNoSave");
				string buttonTrue = Localization.LocalizeString("Ui/Caption/PromptedSave:Continue");
				string buttonFalse = Localization.LocalizeString("Ui/Caption/PromptedSave:Cancel");
				if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
				{
					sStateChangeDialogUp = false;
					return true;
				}
			}
			else
			{
				string promptText2 = Localization.LocalizeString("Ui/Caption/PromptedSave:PromptEditTown");
				string firstButton = Localization.LocalizeString("Ui/Caption/PromptedSave:SaveAndContinue");
				string secondButton = Localization.LocalizeString("Ui/Caption/PromptedSave:Continue");
				string thirdButton = Localization.LocalizeString("Ui/Caption/PromptedSave:Cancel");
				switch (ThreeButtonDialog.Show(promptText2, firstButton, secondButton, thirdButton))
				{
				case ThreeButtonDialog.ButtonPressed.FirstButton:
				{
					OptionsModel optionsModel = Sims3.Gameplay.UI.Responder.Instance.OptionsModel as OptionsModel;
					if (optionsModel.SaveGame(true))
					{
						sStateChangeDialogUp = false;
						return true;
					}
					break;
				}
				case ThreeButtonDialog.ButtonPressed.SecondButton:
					sStateChangeDialogUp = false;
					return true;
				}
			}
			sStateChangeDialogUp = false;
			return false;
		}

		internal static bool PromptedQuit()
		{
			if (GameStates.IsBuildBuyLikeState || Sims3.Gameplay.Passport.Passport.Instance.IsCurrentlyHosting())
			{
				string promptText = Localization.LocalizeString("Ui/Caption/QuitDialog:PromptMainMenuNoSave");
				string buttonTrue = Localization.LocalizeString("Ui/Caption/Global:Exit");
				string buttonFalse = Localization.LocalizeString("Ui/Caption/QuitDialog:Cancel");
				if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
				{
					return true;
				}
			}
			else
			{
				string promptText2 = Localization.LocalizeString("Ui/Caption/QuitDialog:Prompt");
				string firstButton = Localization.LocalizeString("Ui/Caption/QuitDialog:SaveAndQuit");
				string secondButton = Localization.LocalizeString("Ui/Caption/QuitDialog:QuitWithoutSaving");
				string thirdButton = Localization.LocalizeString("Ui/Caption/QuitDialog:Cancel");
				switch (ThreeButtonDialog.Show(promptText2, firstButton, secondButton, thirdButton))
				{
				case ThreeButtonDialog.ButtonPressed.FirstButton:
				{
					OptionsModel optionsModel = Sims3.Gameplay.UI.Responder.Instance.OptionsModel as OptionsModel;
					string promptText3 = Localization.LocalizeString("Ui/Caption/QuitDialog:PromptPassport");
					string buttonTrue2 = Localization.LocalizeString("Ui/Caption/QuitDialog:Continue");
					string buttonFalse2 = Localization.LocalizeString("Ui/Caption/QuitDialog:SendSimViaPassport");
					if (GameUtils.IsInstalled(ProductVersion.EP6) && Sims3.Gameplay.Passport.Passport.AreSimsAvailable() && !Sims3.Gameplay.Passport.Passport.HasSimBeenSentToPassport)
					{
						if (TwoButtonDialog.Show(promptText3, buttonTrue2, buttonFalse2))
						{
							if (optionsModel.SaveGame(true))
							{
								return true;
							}
						}
						else
						{
							LoginDialog.PromptIfSuccessCall(PassportBookController.Show);
						}
					}
					if (optionsModel.SaveGame(true))
					{
						return true;
					}
					return false;
				}
				case ThreeButtonDialog.ButtonPressed.SecondButton:
					return true;
				}
			}
			return false;
		}

		public void ForwardTrigger(WindowBase sender, UITriggerEventArgs eventArgs)
		{
			switch ((GameStateTriggerCode)eventArgs.TriggerCode)
			{
			case GameStateTriggerCode.CommandConsoleDialog:
				Simulator.AddObject(new OneShotFunctionTask(RunCommandConsole));
				break;
			case GameStateTriggerCode.QuitApplication:
				GameStates.TransitionToGameStateQuit();
				break;
			case GameStateTriggerCode.ToggleFullScreen:
				UIManager.ToggleFullScreen();
				break;
			case GameStateTriggerCode.ExitWorld:
				GameStates.mQuitting = true;
				Simulator.AddObject(new OneShotFunctionTask(ExitToMainMenu));
				break;
			}
		}

		private static void RunCommandConsole()
		{
			CommandConsoleDialog.Show();
		}

		private void OnTriggerDown(WindowBase sender, UITriggerEventArgs eventArgs)
		{
			if (LoadingScreenController.Instance != null)
			{
				return;
			}
			InWorldSubState currentSubState = CurrentSubState;
			if (currentSubState != null && currentSubState.OnTriggerDown(eventArgs))
			{
				return;
			}
			switch ((GameStateTriggerCode)eventArgs.TriggerCode)
			{
			case GameStateTriggerCode.ToggleUI:
				if (mStateMachine.CurState == mSubStates[0])
				{
					ToggleUI();
				}
				break;
			case GameStateTriggerCode.Inventory:
				if (TutorialControlMask.IsVisible(TutorialControlMask.ControlIds.HudOpen))
				{
					Audio.StartSound("ui_secondary_button");
					if (HudController.InfoState != InfoState.Inventory)
					{
						HudController.SetInfoState(InfoState.Inventory);
						break;
					}
					Audio.StartSound("ui_hud_panel_open");
					HudController.SetInfoState(InfoState.None);
				}
				break;
			case GameStateTriggerCode.CenterOnSelectedSim:
				Camera.FocusOnSelectedSim();
				break;
			case GameStateTriggerCode.CenterOnSelectedSimLotCurrent:
				Audio.StartSound("ui_button_zoom_home");
				Sims3.UI.Responder.Instance.CameraModel.SetCameraView(CameraView.HouseView, true);
				break;
			case GameStateTriggerCode.SelectNextSim:
				LotManager.SelectNextSim();
				Camera.FocusOnSelectedSim();
				break;
			case GameStateTriggerCode.ExitWorld:
				GameStates.mQuitting = true;
				Simulator.AddObject(new OneShotFunctionTask(ExitToMainMenu));
				break;
			case GameStateTriggerCode.ToggleVideoRecorder:
			{
				Audio.StartSound("ui_primary_button");
				Status status = VideoRecorder.Status;
				if (status == Status.Running)
				{
					UIUtils.StopVideoRecorder();
				}
				else
				{
					UIUtils.StartVideoRecorder();
				}
				break;
			}
			case GameStateTriggerCode.TakeSnapshot:
				Audio.StartSound("ui_camera_photo");
				VideoRecorder.SnapshotFileName = "Screenshot";
				CameraFlash.Flash();
				VideoRecorder.TakeSnapshot();
				break;
			case GameStateTriggerCode.TakePhotograph:
				Photography.OnTriggerTakePhotograph();
				break;
			case GameStateTriggerCode.MapViewChange:
				Camera.ToggleMapView();
				break;
			}
		}

		private static GameObject ConvertToGameObject(object o)
		{
			return o as GameObject;
		}

		public static bool ExplorerExitToMainMenu(WindowBase win)
		{
			GameStates.mQuitting = true;
			Simulator.AddObject(new OneShotFunctionTask(ExitToMainMenu));
			return false;
		}

		public static bool ExplorerExitToMainMenuNoCancelLogout(WindowBase win)
		{
			GameStates.mQuitting = true;
			Simulator.AddObject(new OneShotFunctionTask(ExitToMainMenuNoCancelLogout));
			return false;
		}

		public static void ExplorerExitToLauncher()
		{
			Simulator.AddObject(new OneShotFunctionTask(ExitToLauncher));
		}

		public static bool IsInSaveGameState()
		{
			bool flag = GameStates.IsCasState || GameStates.IsBuildBuyLikeState;
			return !flag;
		}

		public static bool CanSaveGame()
		{
			if (IsInSaveGameState())
			{
				if (!GameStates.IsCurrentlySwitchingSubStates && !GameStates.mQuittingTaskStarted)
				{
					return !GameStates.QuitDisabled;
				}
				return false;
			}
			return false;
		}

		public static bool InMainMenuState()
		{
			return GameStates.IsInMainMenuState;
		}

		private static void ExitToMainMenuNoCancelLogout()
		{
			if (GameStates.IsCurrentlySwitchingSubStates || GameStates.mQuittingTaskStarted || GameStates.QuitDisabled || GameStates.IsCasState || GameStates.IsBuildBuyLikeState)
			{
				return;
			}
			GameStates.mQuittingTaskStarted = true;
			string promptText = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:Prompt");
			string buttonTrue = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:SaveAndQuit");
			string buttonFalse = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:QuitWinhoutSaving");
			if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
			{
				OptionsModel optionsModel = Sims3.Gameplay.UI.Responder.Instance.OptionsModel as OptionsModel;
				if (optionsModel.SaveGame(true))
				{
					GameStates.TransitionToLeaveInWorld();
				}
			}
			else
			{
				GameStates.TransitionToLeaveInWorld();
			}
			SocialFeaturesUIManager.Logout();
			GameStates.mQuitting = false;
			GameStates.mQuittingTaskStarted = false;
		}

		private static void ExitToMainMenu()
		{
			if (GameStates.IsCurrentlySwitchingSubStates || GameStates.mQuittingTaskStarted || GameStates.QuitDisabled)
			{
				return;
			}
			GameStates.mQuittingTaskStarted = true;
			if (GameStates.IsCasState || GameStates.IsBuildBuyLikeState || Sims3.Gameplay.Passport.Passport.Instance.IsCurrentlyHosting())
			{
				string promptText = Localization.LocalizeString("Ui/Caption/QuitDialog:PromptMainMenuNoSave");
				string buttonTrue = Localization.LocalizeString("Ui/Caption/Global:Exit");
				string buttonFalse = Localization.LocalizeString("Ui/Caption/QuitDialog:Cancel");
				if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
				{
					GameStates.TransitionToLeaveInWorld();
				}
			}
			else
			{
				string promptText2 = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:Prompt");
				string firstButton = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:SaveAndQuit");
				string secondButton = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:QuitWinhoutSaving");
				string thirdButton = Localization.LocalizeString("Ui/Caption/QuitToMainMenuDialog:Cancel");
				switch (ThreeButtonDialog.Show(promptText2, firstButton, secondButton, thirdButton))
				{
				case ThreeButtonDialog.ButtonPressed.FirstButton:
				{
					OptionsModel optionsModel = Sims3.Gameplay.UI.Responder.Instance.OptionsModel as OptionsModel;
					if (optionsModel.SaveGame(true))
					{
						GameStates.TransitionToLeaveInWorld();
					}
					break;
				}
				case ThreeButtonDialog.ButtonPressed.SecondButton:
					GameStates.TransitionToLeaveInWorld();
					break;
				}
			}
			GameStates.mQuitting = false;
			GameStates.mQuittingTaskStarted = false;
		}

		private static void ExitToLauncher()
		{
			GameUtils.StartLauncher();
			Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Pause, Gameflow.SetGameSpeedContext.GameStates);
		}

		public static bool ExplorerExitToMainMenuNoCheck(WindowBase win)
		{
			Simulator.AddObject(new OneShotFunctionTask(ExitToMainMenuNoCheck));
			return false;
		}

		private static void ExitToMainMenuNoCheck()
		{
			GameStates.TransitionToLeaveInWorld();
		}

		private static void ReloadLastWorld()
		{
			SubState startupState = SubState.LiveMode;
			SaveGameMetadata info = new SaveGameMetadata();
			info.mSaveFile = GameStates.LoadFileName;
			Sims3.UI.Responder.Instance.MainMenuModel.GetSaveFileDetails(ref info);
			GameStates.TransitionToGameStateReloadWorld(GameStates.LoadFileName, info, startupState, true);
		}

		private void ToggleUI()
		{
			if (!IntroTutorial.IsRunning)
			{
				mToggleState = ((mToggleState != 1) ? 1u : 4u);
				UpdateUI();
			}
		}

		public void RestoreUIVisibility()
		{
			mToggleState = 1u;
			UpdateUI();
		}

		internal bool PostZoomFunction(Function function, float delay)
		{
			if (mPostZoomTask == null && mPostZoomFunction == null)
			{
				mPostZoomFunction = function;
				mPostZoomTask = new OneShotFunctionTask(DoPostZoomFunction, StopWatch.TickStyles.Seconds, delay);
				Simulator.AddObject(mPostZoomTask);
				return true;
			}
			return false;
		}

		private void DoPostZoomFunction()
		{
			Function function = mPostZoomFunction;
			if (mPostZoomTask != null)
			{
				mPostZoomFunction = null;
			}
			mPostZoomTask = null;
			if (function != null)
			{
				function();
			}
		}

		private void UpdateUI()
		{
			WindowBase uITopWindow = UIManager.GetUITopWindow();
			if (!(uITopWindow != null))
			{
				return;
			}
			WindowBase childByID = uITopWindow.GetChildByID(57857284u, true);
			WindowBase childByID2 = uITopWindow.GetChildByID(57857283u, true);
			WindowBase childByID3 = uITopWindow.GetChildByID(57857282u, true);
			WindowBase childByID4 = uITopWindow.GetChildByID(57857281u, true);
			WindowBase childByID5 = uITopWindow.GetChildByID(57857285u, true);
			WindowBase childByID6 = uITopWindow.GetChildByID(57857290u, true);
			WindowBase childByID7 = uITopWindow.GetChildByID(57857287u, true);
			WindowBase childByID8 = uITopWindow.GetChildByID(57857286u, true);
			WindowBase childByID9 = uITopWindow.GetChildByID(57857288u, true);
			WindowBase childByID10 = uITopWindow.GetChildByID(57857289u, true);
			WindowBase childByID11 = uITopWindow.GetChildByID(57857293u, true);
			WindowBase childByID12 = uITopWindow.GetChildByID(57857292u, true);
			WindowBase childByID13 = uITopWindow.GetChildByID(57857296u, true);
			WindowBase childByID14 = uITopWindow.GetChildByID(57857295u, true);
			WindowBase childByID15 = uITopWindow.GetChildByID(57857297u, true);
			InWorldSubState inWorldSubState = mSubStates[0];
			switch (mToggleState)
			{
			case 0u:
			{
				if (LoadingScreenController.Instance == null)
				{
					Audio.StartSound("ui_hardwindow_open");
				}
				bool flag = (childByID15.Visible = true);
				bool flag43 = (childByID10.Visible = flag);
				bool flag45 = (childByID14.Visible = flag43);
				bool flag47 = (childByID13.Visible = flag45);
				bool flag49 = (childByID3.Visible = flag47);
				bool flag51 = (childByID12.Visible = flag49);
				bool flag53 = (childByID4.Visible = flag51);
				bool flag55 = (childByID9.Visible = flag53);
				bool flag57 = (childByID8.Visible = flag55);
				bool flag59 = (childByID7.Visible = flag57);
				bool flag61 = (childByID5.Visible = flag59);
				bool visible3 = (childByID11.Visible = flag61);
				childByID.Visible = visible3;
				GameUtils.ToggleDebugInfo(true);
				bool visible4 = (childByID6.Visible = false);
				childByID2.Visible = visible4;
				break;
			}
			case 1u:
			{
				if (LoadingScreenController.Instance == null)
				{
					Audio.StartSound("ui_hardwindow_close");
				}
				bool flag82 = (childByID15.Visible = true);
				bool flag84 = (childByID10.Visible = flag82);
				bool flag86 = (childByID14.Visible = flag84);
				bool flag88 = (childByID13.Visible = flag86);
				bool flag90 = (childByID3.Visible = flag88);
				bool flag92 = (childByID12.Visible = flag90);
				bool flag94 = (childByID9.Visible = flag92);
				bool flag96 = (childByID8.Visible = flag94);
				bool flag98 = (childByID7.Visible = flag96);
				bool flag100 = (childByID5.Visible = flag98);
				bool visible5 = (childByID11.Visible = flag100);
				childByID.Visible = visible5;
				GameUtils.ToggleDebugInfo(false);
				bool flag103 = (childByID6.Visible = false);
				bool visible6 = (childByID4.Visible = flag103);
				childByID2.Visible = visible6;
				break;
			}
			case 2u:
			{
				if (LoadingScreenController.Instance == null)
				{
					Audio.StartSound("ui_hardwindow_close");
				}
				bool flag16 = (childByID10.Visible = false);
				bool flag18 = (childByID12.Visible = flag16);
				bool flag20 = (childByID8.Visible = flag18);
				bool flag22 = (childByID6.Visible = flag20);
				bool flag24 = (childByID5.Visible = flag22);
				bool flag26 = (childByID4.Visible = flag24);
				bool flag28 = (childByID3.Visible = flag26);
				bool flag30 = (childByID11.Visible = flag28);
				bool visible = (childByID2.Visible = flag30);
				childByID.Visible = visible;
				bool flag33 = (childByID7.Visible = true);
				bool flag35 = (childByID15.Visible = flag33);
				bool flag37 = (childByID14.Visible = flag35);
				bool flag39 = (childByID9.Visible = flag37);
				bool visible2 = (childByID13.Visible = flag39);
				childByID3.Visible = visible2;
				GameUtils.ToggleDebugInfo(false);
				break;
			}
			case 3u:
			{
				if (LoadingScreenController.Instance == null)
				{
					Audio.StartSound("ui_hardwindow_close");
				}
				bool flag65 = (childByID15.Visible = false);
				bool flag67 = (childByID10.Visible = flag65);
				bool flag69 = (childByID14.Visible = flag67);
				bool flag71 = (childByID12.Visible = flag69);
				bool flag = (childByID9.Visible = flag71);
				flag = (childByID8.Visible = flag);
				flag = (childByID6.Visible = flag);
				flag = (childByID5.Visible = flag);
				flag = (childByID4.Visible = flag);
				flag = (childByID3.Visible = flag);
				flag = (childByID11.Visible = flag);
				flag = (childByID2.Visible = flag);
				childByID.Visible = flag;
				flag = (childByID13.Visible = true);
				childByID7.Visible = flag;
				GameUtils.ToggleDebugInfo(false);
				break;
			}
			case 4u:
			{
				if (LoadingScreenController.Instance == null)
				{
					Audio.StartSound("ui_hardwindow_close");
				}
				bool flag = (childByID10.Visible = false);
				flag = (childByID15.Visible = flag);
				flag = (childByID14.Visible = flag);
				flag = (childByID12.Visible = flag);
				flag = (childByID8.Visible = flag);
				flag = (childByID6.Visible = flag);
				flag = (childByID5.Visible = flag);
				flag = (childByID4.Visible = flag);
				flag = (childByID3.Visible = flag);
				flag = (childByID11.Visible = flag);
				flag = (childByID2.Visible = flag);
				childByID.Visible = flag;
				flag = (childByID7.Visible = true);
				flag = (childByID9.Visible = flag);
				flag = (childByID13.Visible = flag);
				childByID3.Visible = flag;
				GameUtils.ToggleDebugInfo(false);
				break;
			}
			}
		}
	}
}
