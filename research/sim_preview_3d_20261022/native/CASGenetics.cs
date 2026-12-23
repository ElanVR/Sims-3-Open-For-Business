using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.UI.CAS
{
	public class CASGenetics : Window, ICASUINode
	{
		public enum ControlIDs : uint
		{
			SceneWindow1 = 4096u,
			SceneWindow2 = 4097u,
			SceneWindow3 = 4098u,
			TempIcon1 = 4099u,
			TempIcon2 = 4100u,
			TempIcon3 = 4101u,
			FathersButton1 = 8448u,
			FathersButton2 = 8449u,
			FathersButton3 = 8450u,
			FathersButton4 = 8451u,
			FathersButton5 = 8452u,
			FathersButton6 = 8453u,
			FathersButton7 = 8454u,
			FathersButton8 = 8455u,
			MothersButton1 = 8704u,
			MothersButton2 = 8705u,
			MothersButton3 = 8706u,
			MothersButton4 = 8707u,
			MothersButton5 = 8708u,
			MothersButton6 = 8709u,
			MothersButton7 = 8710u,
			MothersButton8 = 8711u,
			NoPetFatherPanel = 12544u,
			PetFatherPanel = 12545u,
			NoPetMotherPanel = 12546u,
			PetMotherPanel = 12547u,
			GenderMaleButton = 98277123u,
			GenderFemaleButton = 98277124u,
			AgeHumanPanel = 207674720u,
			AgeDogPanel = 207674721u,
			AgeCatPanel = 207674722u,
			AgeHorsePanel = 207674723u,
			AgeToddlerButton = 98277125u,
			AgeChildButton = 98277126u,
			AgeTeenButton = 98277127u,
			AgeYoungAdultButton = 98277128u,
			AgeAdultButton = 98277129u,
			AgeElderButton = 98277136u,
			AcceptButton = 98191616u,
			CancelButton = 98191617u,
			CloseButton = 98211839u,
			CreateBabyButton = 98191618u,
			ChildCover = 202575440u
		}

		private BabyMakerSceneWindow[] mSceneWindows = new BabyMakerSceneWindow[3];

		private WindowBase[] mTempIcons = new WindowBase[3];

		private CASGeneticsTask mCASGeneticsTask;

		private bool mHourglassVisible;

		private Button[] mFathersButtons = new Button[8];

		private Button[] mMothersButtons = new Button[8];

		private Button mGenderMaleButton;

		private Button mGenderFemaleButton;

		private Window mAgeHumanPanel;

		private Window mAgeDogPanel;

		private Window mAgeCatPanel;

		private Window mAgeHorsePanel;

		private Button mCreateBabyButton;

		private Button mAcceptButton;

		private WindowBase mChildCover;

		private bool mAddSimToHousehold;

		private bool mCancelingSim;

		private int mLastRandomSeed;

		private Dictionary<CASAgeGenderFlags, ISimDescription> mCachedSims = new Dictionary<CASAgeGenderFlags, ISimDescription>();

		private CASAgeGenderFlags mAge = CASAgeGenderFlags.Toddler;

		private CASAgeGenderFlags mGender = CASAgeGenderFlags.Female;

		private CASAgeGenderFlags mSpecies = CASAgeGenderFlags.Human;

		private ISimDescription[] mSelectedParents = new ISimDescription[2];

		private ISimDescription mSelectedOffspring;

		private ISimDescription mOldFather;

		private ISimDescription mOldMother;

		private FadeEffect mFadeEffect;

		private float mFadeTime;

		private CASState mReturnState = CASState.Summary;

		private static Layout sGeneticsLayout;

		internal static CASGenetics gSingleton;

		public CASState ReturnState
		{
			get
			{
				return mReturnState;
			}
			set
			{
				mReturnState = value;
			}
		}

		public event UINodeShutdownCallback UINodeShutdown;

		internal static void Load()
		{
			ResourceKey resKey = ResourceKey.CreateUILayoutKey("CASGenetics", 0u);
			sGeneticsLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.CAS);
			gSingleton = sGeneticsLayout.GetWindowByExportID(1) as CASGenetics;
		}

		private static void Unload()
		{
			gSingleton = null;
			if (sGeneticsLayout != null)
			{
				sGeneticsLayout.Shutdown();
				sGeneticsLayout.Dispose();
				sGeneticsLayout = null;
			}
		}

		public CASGenetics(uint winHandle)
			: base(winHandle)
		{
		}

		public override void Init()
		{
			foreach (object effect in EffectList)
			{
				mFadeEffect = effect as FadeEffect;
				if (mFadeEffect != null)
				{
					mFadeTime = mFadeEffect.Duration;
					break;
				}
			}
			FadeTransitionFinished += OnFadeFinished;
			mSceneWindows[0] = GetChildByID(4096u, true) as BabyMakerSceneWindow;
			mSceneWindows[1] = GetChildByID(4097u, true) as BabyMakerSceneWindow;
			mSceneWindows[2] = GetChildByID(4098u, true) as BabyMakerSceneWindow;
			mTempIcons[0] = GetChildByID(4099u, true);
			mTempIcons[1] = GetChildByID(4100u, true);
			mTempIcons[2] = GetChildByID(4101u, true);
			PopulateThumbnailImages();
			mAgeHumanPanel = GetChildByID(207674720u, true) as Window;
			InitializeAgePanel(mAgeHumanPanel);
			mAgeDogPanel = GetChildByID(207674721u, true) as Window;
			InitializeAgePanel(mAgeDogPanel);
			mAgeCatPanel = GetChildByID(207674722u, true) as Window;
			InitializeAgePanel(mAgeCatPanel);
			mAgeHorsePanel = GetChildByID(207674723u, true) as Window;
			InitializeAgePanel(mAgeHorsePanel);
			mGenderMaleButton = GetChildByID(98277123u, true) as Button;
			mGenderFemaleButton = GetChildByID(98277124u, true) as Button;
			mGenderMaleButton.Click += OnGenderButtonClick;
			mGenderFemaleButton.Click += OnGenderButtonClick;
			mGenderMaleButton.MouseDown += OnButtonMouseDown;
			mGenderFemaleButton.MouseDown += OnButtonMouseDown;
			mAcceptButton = GetChildByID(98191616u, true) as Button;
			mAcceptButton.Enabled = false;
			mAcceptButton.Click += OnAcceptButtonClick;
			Button button = GetChildByID(98191617u, true) as Button;
			button.Click += OnCancelButtonClick;
			button = GetChildByID(98211839u, true) as Button;
			button.Click += OnCancelButtonClick;
			mCreateBabyButton = GetChildByID(98191618u, true) as Button;
			mCreateBabyButton.Click += OnCreateBabyButtonClick;
			mChildCover = GetChildByID(202575440u, true) as Window;
			Responder.Instance.CASModel.OnSimLoaded += OnSimLoaded;
			Responder.Instance.CASModel.OnSimPreviewChange += OnSimPreviewChange;
			Simulator.AddObject(new OneShotFunctionTask(InitSceneWindowsTask));
		}

		public override void Dispose()
		{
			Responder.Instance.CASModel.OnSimLoaded -= OnSimLoaded;
			Responder.Instance.CASModel.OnSimPreviewChange -= OnSimPreviewChange;
			Simulator.DestroyObject(mCASGeneticsTask.ObjectId);
			mCASGeneticsTask.Dispose();
			base.Dispose();
		}

		private void OnSimLoaded(ResourceKey key)
		{
			if (mAddSimToHousehold)
			{
				Responder.Instance.CASModel.RequestAddSimToHousehold(false);
			}
		}

		private void OnSimPreviewChange(int index)
		{
			if (mCancelingSim)
			{
				mCancelingSim = false;
				Simulator.AddObject(new OneShotFunctionTask(CancelGeneticsWaitForSimBuilderTask));
			}
		}

		private void OnAcceptButtonClick(WindowBase sender, UIButtonClickEventArgs args)
		{
			if (!mHourglassVisible)
			{
				args.Handled = true;
				if (mSelectedOffspring != null)
				{
					mReturnState = (mSelectedOffspring.IsPet ? CASState.PetSummary : CASState.Summary);
					CASPuck.Instance.AttemptingToAdd = true;
					CASPuck.ShowInputBlocker();
					Responder.Instance.CASModel.RequestLoadSim(mSelectedOffspring, false);
					Responder.Instance.CASModel.RequestAddSimToHousehold(false);
					Responder.Instance.CASModel.RequestClearStack();
					CASController.Singleton.SetCurrentState(mReturnState);
				}
			}
		}

		private void OnCancelButtonClick(WindowBase sender, UIButtonClickEventArgs args)
		{
			if (mHourglassVisible)
			{
				return;
			}
			args.Handled = true;
			mReturnState = (Responder.Instance.CASModel.CurrentSimDescription.IsPet ? CASState.PetSummary : CASState.Summary);
			if (mSelectedOffspring == null)
			{
				CASController.Singleton.SetCurrentState(mReturnState);
				return;
			}
			int currentPreviewSim = CASPuck.gSingleton.CurrentPreviewSim;
			if (currentPreviewSim != -1)
			{
				mCancelingSim = true;
				Responder.Instance.CASModel.RequestSetPreviewSim(currentPreviewSim);
			}
			else
			{
				CASController.Singleton.SetCurrentState(mReturnState);
			}
		}

		private void OnFatherThumbnailClick(WindowBase sender, UIButtonClickEventArgs args)
		{
			if (!mHourglassVisible)
			{
				ISimDescription simDescription = sender.Tag as ISimDescription;
				mSelectedParents[0] = simDescription;
				CheckSpecies();
				Simulator.AddObject(new OneShotFunctionTask(UpdateFatherPreviewTask));
			}
		}

		private void OnMotherThumbnailClick(WindowBase sender, UIButtonClickEventArgs args)
		{
			if (!mHourglassVisible)
			{
				ISimDescription simDescription = sender.Tag as ISimDescription;
				mSelectedParents[1] = simDescription;
				CheckSpecies();
				Simulator.AddObject(new OneShotFunctionTask(UpdateMotherPreviewTask));
			}
		}

		private void OnCreateBabyButtonClick(WindowBase sender, UIButtonClickEventArgs args)
		{
			if (!mHourglassVisible)
			{
				CreateChild(true);
			}
		}

		private void OnAgeButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			if (!mHourglassVisible)
			{
				CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
				switch ((ControlIDs)sender.ID)
				{
				case ControlIDs.AgeToddlerButton:
					cASAgeGenderFlags = CASAgeGenderFlags.Toddler;
					break;
				case ControlIDs.AgeChildButton:
					cASAgeGenderFlags = CASAgeGenderFlags.Child;
					break;
				case ControlIDs.AgeTeenButton:
					cASAgeGenderFlags = CASAgeGenderFlags.Teen;
					break;
				case ControlIDs.AgeYoungAdultButton:
					cASAgeGenderFlags = CASAgeGenderFlags.YoungAdult;
					break;
				case ControlIDs.AgeAdultButton:
					cASAgeGenderFlags = CASAgeGenderFlags.Adult;
					break;
				case ControlIDs.AgeElderButton:
					cASAgeGenderFlags = CASAgeGenderFlags.Elder;
					break;
				}
				if (mAge != cASAgeGenderFlags)
				{
					mAge = cASAgeGenderFlags;
					CreateChild(false);
				}
			}
		}

		private void OnGenderButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			if (mHourglassVisible)
			{
				return;
			}
			if (sender.ID == 98277123)
			{
				if (mGender != CASAgeGenderFlags.Male)
				{
					mGender = CASAgeGenderFlags.Male;
					CreateChild(false);
				}
			}
			else if (mGender != CASAgeGenderFlags.Female)
			{
				mGender = CASAgeGenderFlags.Female;
				CreateChild(false);
			}
		}

		private void OnButtonMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			if (mHourglassVisible)
			{
				eventArgs.Handled = true;
			}
		}

		private void OnFadeFinished(WindowBase sender, UIHandledEventArgs args)
		{
			if (!Visible)
			{
				CASController.Singleton.Activate(false);
				Simulator.AddObject(new OneShotFunctionTask(Unload));
			}
			else
			{
				mFadeEffect.Duration = mFadeTime;
			}
		}

		private void CheckSpecies()
		{
			ISimDescription simDescription = mSelectedParents[0];
			ISimDescription simDescription2 = mSelectedParents[1];
			bool flag = IsCompatibleSpecies(simDescription2, simDescription);
			if (flag)
			{
				if (simDescription.IsADogSpecies)
				{
					mSpecies = CASAgeGenderFlags.Dog;
				}
				else
				{
					mSpecies = simDescription.Species;
				}
			}
			UpdateGeneticPanel(flag, mSpecies);
			if (simDescription == mOldFather && simDescription2 == mOldMother)
			{
				mChildCover.Visible = false;
				EnableAcceptButton();
			}
			else
			{
				mChildCover.Visible = true;
				DisableAcceptButton();
			}
		}

		private void EnableAcceptButton()
		{
			if (mSpecies == CASAgeGenderFlags.Human)
			{
				mAcceptButton.Enabled = Responder.Instance.CASModel.NumSimsInHousehold < CASPuck.kMaxSimsPerHousehold;
				if (!mAcceptButton.Enabled)
				{
					mAcceptButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/CAS/Global:AtSimCapacity");
				}
				else
				{
					mAcceptButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/CAS/Global:Accept");
				}
			}
			else
			{
				mAcceptButton.Enabled = Responder.Instance.CASModel.NumPetsInHousehold < CASPuck.kMaxPetsPerHousehold;
				if (!mAcceptButton.Enabled)
				{
					mAcceptButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/CAS/Global:AtPetCapacity");
				}
				else
				{
					mAcceptButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/CAS/Global:Accept");
				}
			}
		}

		private void DisableAcceptButton()
		{
			mAcceptButton.Enabled = false;
			mAcceptButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/CAS/Global:Accept");
		}

		private void InitializeAgePanel(Window panel)
		{
			for (uint num = 98277125u; num <= 98277136; num++)
			{
				Button button = panel.GetChildByID(num, true) as Button;
				if (button != null)
				{
					button.Click += OnAgeButtonClick;
					button.MouseDown += OnButtonMouseDown;
				}
			}
		}

		private void UpdateAgePanel(bool enable, CASAgeGenderFlags species, out Window currentPanel)
		{
			mAgeHumanPanel.Visible = false;
			mAgeDogPanel.Visible = false;
			mAgeCatPanel.Visible = false;
			mAgeHorsePanel.Visible = false;
			currentPanel = null;
			if (enable)
			{
				switch (species)
				{
				case CASAgeGenderFlags.Human:
					currentPanel = mAgeHumanPanel;
					break;
				case CASAgeGenderFlags.Dog:
				case CASAgeGenderFlags.LittleDog:
					currentPanel = mAgeDogPanel;
					break;
				case CASAgeGenderFlags.Cat:
					currentPanel = mAgeCatPanel;
					break;
				case CASAgeGenderFlags.Horse:
					currentPanel = mAgeHorsePanel;
					break;
				}
			}
		}

		private void UpdateGeneticPanel(bool enable, CASAgeGenderFlags species)
		{
			mCreateBabyButton.Enabled = enable;
			mGenderMaleButton.Enabled = enable;
			mGenderFemaleButton.Enabled = enable;
			Window currentPanel = null;
			UpdateAgePanel(enable, species, out currentPanel);
			if (currentPanel != null)
			{
				currentPanel.Visible = true;
				if (enable && species != CASAgeGenderFlags.Human && mAge != CASAgeGenderFlags.Adult && mAge != CASAgeGenderFlags.Elder)
				{
					mAge = CASAgeGenderFlags.Adult;
					Button button = currentPanel.GetChildByID(98277129u, true) as Button;
					button.Selected = true;
				}
			}
		}

		private void CreateChild(bool useNewSeed)
		{
			ICASModel cASModel = Responder.Instance.CASModel;
			if (useNewSeed)
			{
				mCachedSims.Clear();
				mLastRandomSeed = (int)DateTime.Now.Ticks;
			}
			mOldFather = mSelectedParents[0];
			mOldMother = mSelectedParents[1];
			CASAgeGenderFlags key = mAge | mGender | mSpecies;
			if (mCachedSims.ContainsKey(key))
			{
				mSelectedOffspring = mCachedSims[key];
			}
			else
			{
				mSelectedOffspring = cASModel.MakeDescendant(mOldFather, mOldMother, mAge, mGender, 0.5f, new Random(mLastRandomSeed), false, false, false);
				if (mSelectedOffspring != null)
				{
					mCachedSims[key] = mSelectedOffspring;
				}
			}
			if (mCreateBabyButton.Enabled)
			{
				EnableAcceptButton();
			}
			else
			{
				DisableAcceptButton();
			}
			Simulator.AddObject(new OneShotFunctionTask(UpdateBabyPreviewTask));
		}

		private void UpdatePreviewWindow(int index, ISimDescription sim)
		{
			mTempIcons[index].Visible = true;
			UpdateHourglass();
			mSceneWindows[index].FrameHead();
			ICASModel cASModel = Responder.Instance.CASModel;
			ObjectGuid objectGuid = cASModel.CreateGeneticsPreviewSim(sim);
			ObjectGuid objectGuid2 = mCASGeneticsTask.SimGuids[index];
			if (objectGuid2 != objectGuid)
			{
				if (objectGuid2.IsValid)
				{
					mSceneWindows[index].RemoveObject(objectGuid2);
					Simulator.DestroyObject(objectGuid2);
				}
				mSceneWindows[index].AddObject(objectGuid);
			}
			mCASGeneticsTask.SimGuids[index] = objectGuid;
			mTempIcons[index].Visible = false;
			UpdateHourglass();
		}

		private void UpdateOffspringPreviewWindow(ISimDescription sim)
		{
			int num = 2;
			mTempIcons[num].Visible = true;
			UpdateHourglass();
			mSceneWindows[num].FrameHead();
			if (sim == null)
			{
				mChildCover.Visible = true;
				DisableAcceptButton();
			}
			else
			{
				ICASModel cASModel = Responder.Instance.CASModel;
				ObjectGuid objectGuid = cASModel.CreateGeneticsOffspringPreviewSim(sim);
				ObjectGuid objectGuid2 = mCASGeneticsTask.SimGuids[num];
				if (objectGuid2 != objectGuid)
				{
					if (objectGuid2.IsValid)
					{
						mSceneWindows[num].RemoveObject(objectGuid2);
						Simulator.DestroyObject(objectGuid2);
					}
					mChildCover.Visible = true;
					mSceneWindows[num].AddObject(objectGuid);
					Simulator.Sleep(0u);
					mSceneWindows[num].FrameHead();
					Simulator.Sleep(0u);
				}
				mCASGeneticsTask.SimGuids[num] = objectGuid;
				mChildCover.Visible = false;
				EnableAcceptButton();
			}
			mTempIcons[num].Visible = false;
			UpdateHourglass();
		}

		private void UpdateHourglass()
		{
			mHourglassVisible = mTempIcons[0].Visible || mTempIcons[1].Visible || mTempIcons[2].Visible;
			UIManager.SetOverrideCursor(mHourglassVisible ? 4099u : 0u);
		}

		private void InitSceneWindowsTask()
		{
			CheckSpecies();
			ICASModel cASModel = Responder.Instance.CASModel;
			ISimDescription currentSimDescription = cASModel.CurrentSimDescription;
			mCASGeneticsTask = new CASGeneticsTask(mSceneWindows);
			Simulator.AddObject(mCASGeneticsTask);
			for (int i = 0; i < 3; i++)
			{
				mSceneWindows[i].InitScene();
			}
			for (int j = 0; j < 2; j++)
			{
				if (mSelectedParents[j] != null)
				{
					UpdatePreviewWindow(j, mSelectedParents[j]);
				}
			}
			UpdateOffspringPreviewWindow(mSelectedOffspring);
			mCASGeneticsTask.SetSceneCameras();
			CreateChild(true);
		}

		private void UpdateFatherPreviewTask()
		{
			UpdatePreviewWindow(0, mSelectedParents[0]);
		}

		private void UpdateMotherPreviewTask()
		{
			UpdatePreviewWindow(1, mSelectedParents[1]);
		}

		private void UpdateBabyPreviewTask()
		{
			UpdateOffspringPreviewWindow(mSelectedOffspring);
		}

		private void SetThumbnailImage(Button b, ISimDescription sim)
		{
			Window window = b.GetChildByIndex(0u) as Window;
			ImageDrawable imageDrawable = window.Drawable as ImageDrawable;
			SimOutfit outfit = sim.GetOutfit(OutfitCategories.Everyday, 0);
			if (outfit != null)
			{
				int index = 0;
				if (sim.IsGhost)
				{
					index = sim.DeathStyleVal + 5;
				}
				ThumbnailKey key = new ThumbnailKey(outfit, index, ThumbnailSize.Small, ThumbnailCamera.Default);
				imageDrawable.Image = UIManager.GetThumbnailImage(key);
				window.Invalidate();
			}
		}

		private void PopulateThumbnailImages()
		{
			mSelectedParents[0] = null;
			mSelectedParents[1] = null;
			List<ISimDescription> simsInHousehold = Responder.Instance.CASModel.GetSimsInHousehold();
			ArrayList arrayList = new ArrayList();
			ArrayList arrayList2 = new ArrayList();
			foreach (ISimDescription item in simsInHousehold)
			{
				if (item.YoungAdultOrAbove)
				{
					if (item.Gender == CASAgeGenderFlags.Male)
					{
						arrayList.Add(item);
					}
					else
					{
						arrayList2.Add(item);
					}
				}
			}
			ICASModel cASModel = Responder.Instance.CASModel;
			WindowBase windowBase = null;
			windowBase = ((!GameUtils.IsInstalled(ProductVersion.EP5)) ? GetChildByID(12544u, true) : GetChildByID(12545u, true));
			windowBase.Visible = true;
			for (int i = 0; i < mFathersButtons.Length; i++)
			{
				Button button = windowBase.GetChildByID((uint)(8448 + i), true) as Button;
				if (button == null)
				{
					break;
				}
				mFathersButtons[i] = button;
				button.Click += OnFatherThumbnailClick;
				if (i < arrayList.Count)
				{
					ISimDescription simDescription = (ISimDescription)(button.Tag = arrayList[i] as ISimDescription);
					if (cASModel.HasValidName(simDescription))
					{
						button.TooltipText = simDescription.FullName;
					}
					else
					{
						button.TooltipText = CASController.Singleton.NoNameString;
					}
					SetThumbnailImage(button, simDescription);
					if (mSelectedParents[0] != null)
					{
						continue;
					}
					foreach (ISimDescription item2 in arrayList2)
					{
						if (IsCompatibleSpecies(item2, simDescription))
						{
							button.Selected = true;
							mSelectedParents[0] = simDescription;
						}
					}
				}
				else
				{
					button.Tag = null;
					button.Enabled = false;
				}
			}
			windowBase = ((!GameUtils.IsInstalled(ProductVersion.EP5)) ? GetChildByID(12546u, true) : GetChildByID(12547u, true));
			windowBase.Visible = true;
			for (int j = 0; j < mMothersButtons.Length; j++)
			{
				Button button2 = windowBase.GetChildByID((uint)(8704 + j), true) as Button;
				if (button2 == null)
				{
					break;
				}
				mMothersButtons[j] = button2;
				button2.Click += OnMotherThumbnailClick;
				if (j < arrayList2.Count)
				{
					ISimDescription simDescription2 = (ISimDescription)(button2.Tag = arrayList2[j] as ISimDescription);
					if (cASModel.HasValidName(simDescription2))
					{
						button2.TooltipText = simDescription2.FullName;
					}
					else
					{
						button2.TooltipText = CASController.Singleton.NoNameString;
					}
					SetThumbnailImage(button2, simDescription2);
					if (mSelectedParents[1] == null && IsCompatibleSpecies(simDescription2, mSelectedParents[0]))
					{
						button2.Selected = true;
						mSelectedParents[1] = simDescription2;
					}
				}
				else
				{
					button2.Tag = null;
					button2.Enabled = false;
				}
			}
		}

		private bool IsCompatibleSpecies(ISimDescription mother, ISimDescription father)
		{
			if (father != null && mother != null)
			{
				if (!father.IsADogSpecies || !mother.IsADogSpecies)
				{
					return father.Species == mother.Species;
				}
				return true;
			}
			return false;
		}

		private void CancelGeneticsWaitForSimBuilderTask()
		{
			ICASModel cASModel = Responder.Instance.CASModel;
			while (cASModel.IsProcessing())
			{
				Simulator.Sleep(0u);
			}
			for (int i = 0; i < 5; i++)
			{
				Simulator.Sleep(0u);
			}
			CASController.Singleton.SetCurrentState(mReturnState);
		}

		public void SetState(CASState state)
		{
			CASTopState mTopState = state.mTopState;
			if (mTopState == CASTopState.Genetics)
			{
				CASController.Singleton.mCurrUINode = this;
				Responder.Instance.CASModel.SimsVisible(false);
				CASPuck.Instance.ShowSkewer(false, false);
				return;
			}
			WindowBase captureTarget = UIManager.GetCaptureTarget(InputContext.kICMouse);
			if (captureTarget != null)
			{
				UIManager.ReleaseCapture(InputContext.kICMouse, captureTarget);
				UIManager.SetOverrideCursor(0u);
			}
			Responder.Instance.CASModel.SimsVisible(true);
			if (UINodeShutdown != null)
			{
				UINodeShutdown(state);
			}
			CASController.Singleton.Activate(false);
			Unload();
		}

		public void Activate(bool fastTransition)
		{
			if (mFadeEffect != null)
			{
				if (fastTransition)
				{
					mFadeEffect.Duration = 0f;
				}
				else
				{
					mFadeEffect.Duration = mFadeTime;
				}
			}
			Visible = true;
		}
	}
}
