using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.UI;
using Sims3.SimIFace;
using Sims3.UI;

namespace Sims3.Gameplay;

public class BuildModeState : BuildBuyModeStateBase
{
	private Lot mLot;

	private bool mbTransitioningToBuyMode;

	private bool mbFailedToEnter;

	private EventArgs mOptionalArgs;

	public Lot Lot
	{
		get
		{
			return mLot;
		}
		set
		{
			mLot = value;
		}
	}

	public EventArgs OptionalArgs
	{
		get
		{
			return mOptionalArgs;
		}
		set
		{
			mOptionalArgs = value;
		}
	}

	public bool TransitionToBuyMode
	{
		get
		{
			return mbTransitioningToBuyMode;
		}
		set
		{
			mbTransitioningToBuyMode = value;
		}
	}

	public BuildModeState()
		: base(1, "Build Mode")
	{
	}

	public override void Startup()
	{
		base.Startup();
		mbTransitioningToBuyMode = false;
		mbFailedToEnter = false;
		Lot lot = mLot;
		if (lot != null)
		{
			LotManager.ActiveLot = lot;
		}
		if (lot == null)
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				lot = LotManager.GetBuildBuyLot(selectedActor);
			}
		}
		if (lot == null)
		{
			foreach (Lot allLot in LotManager.AllLots)
			{
				if (allLot.IsEditable)
				{
					lot = allLot;
					break;
				}
			}
		}
		string failReason = null;
		if (!InWorldSubState.IsBuildBuyValid(lot, ref failReason, forEditTown: false))
		{
			if (failReason != null)
			{
				Simulator.AddObject(new OneShotFunctionTask(() =>
				{
					SimpleMessageDialog.Show(null, Sims3.Gameplay.UI.Responder.Instance.LocalizationModel.LocalizeString("Ui/Feedback/BuildBuy/Errors:EntryFailed" + failReason));
				}));
			}
			GameStates.TransitionToLiveMode();
			mbFailedToEnter = true;
			return;
		}
		UIManager.SetOverrideCursor(4099u);
		AudioManager.MusicMode = MusicMode.Build;
		BuildController.Load(lot.LotId);
		BuildController.Show();
		if (mOptionalArgs != null)
		{
			BuildController.ProcessOptionalSetupArg(mOptionalArgs);
		}
		mLot = lot;
		WindowBase uITopWindow = UIManager.GetUITopWindow();
		if (uITopWindow != null)
		{
			WindowBase childByID = uITopWindow.GetChildByID(57857296u, recursive: true);
			childByID.Visible = true;
		}
	}

	public override void Shutdown()
	{
		if (mLot == null)
		{
			LotManager.GetBuildBuyLot(PlumbBob.SelectedActor);
		}
		if (!mbFailedToEnter)
		{
			if (!mbTransitioningToBuyMode)
			{
				ProgressDialog.ShowCursorOnly();
				UserToolUtils.OnClose();
				LotManager.ExitBuildBuyMode();
				ProgressDialog.Close();
			}
			BuildController.Hide();
			BuildController.Unload();
			UserToolUtils.SetBuildModePriceScale(1f);
			UserToolUtils.SetBuyModePriceScale(1f);
			UserToolUtils.SetElectronicsPriceScale(1f);
		}
		if (mLot != null && !mbTransitioningToBuyMode)
		{
			mLot.BuildBuyOnThisLotCheatEnabled = false;
		}
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		if (sceneWindow != null)
		{
			sceneWindow.StartForwardingEventsToGame();
		}
		mLot = null;
		WindowBase uITopWindow = UIManager.GetUITopWindow();
		if (uITopWindow != null)
		{
			WindowBase childByID = uITopWindow.GetChildByID(57857296u, recursive: true);
			childByID.Visible = false;
		}
		base.Shutdown();
	}

	public override void LoadUI()
	{
	}

	public override void UnloadUI()
	{
	}

	public override void UpdateReturnState(InWorldState.SubState stateID)
	{
		switch (stateID)
		{
		case InWorldState.SubState.EditTown:
			mReturnState = InWorldState.SubState.EditTown;
			break;
		case InWorldState.SubState.LiveMode:
			mReturnState = InWorldState.SubState.LiveMode;
			break;
		}
	}
}
