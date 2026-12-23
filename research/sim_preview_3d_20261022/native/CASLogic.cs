using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.CAS.CAP;
using Sims3.UI.Controller;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.CAS
{
	public class CASLogic : IScriptLogic, IHasScriptProxy, IPersistable, ICASModel
	{
		public struct FacialBlendChange
		{
			public FacialBlend mBlend;

			public float mAmount;

			public uint mRegion;

			public FacialBlendChange(FacialBlend blend, float amount, uint region)
			{
				mBlend = blend;
				mAmount = amount;
				mRegion = region;
			}
		}

		public class CASException : Exception
		{
			private CASErrorCode mCASErrorCode;

			public CASErrorCode CASErrorCode
			{
				get
				{
					return mCASErrorCode;
				}
			}

			public CASException(CASErrorCode errorCode)
			{
				mCASErrorCode = errorCode;
			}
		}

		private abstract class Operation
		{
			public abstract class Step
			{
				public virtual void Undo()
				{
				}

				public abstract void Apply();
			}

			private List<Step> mUndoSteps;

			private List<Step> mApplySteps;

			protected bool mInitialized;

			protected bool mUndoable = true;

			protected bool mClearsStack;

			public bool Initialized
			{
				get
				{
					return mInitialized;
				}
			}

			public bool Undoable
			{
				get
				{
					return mUndoable;
				}
			}

			public bool ClearsStack
			{
				get
				{
					return mClearsStack;
				}
			}

			public void Undo()
			{
				List<Step> list = new List<Step>(mUndoSteps);
				list.Reverse();
				foreach (Step item in list)
				{
					item.Undo();
				}
			}

			public void Apply()
			{
				try
				{
					if (!mInitialized)
					{
						mInitialized = true;
						if (mApplySteps == null)
						{
							mApplySteps = (mUndoSteps = new List<Step>());
						}
						else
						{
							mApplySteps = new List<Step>();
						}
						Initialize();
					}
					foreach (Step mApplyStep in mApplySteps)
					{
						mApplyStep.Apply();
					}
					OperationComplete();
				}
				catch (CASException ex)
				{
					if (!OperationFailed(ex))
					{
						GetSingleton().OnCASError(ex.CASErrorCode);
					}
				}
			}

			public virtual uint GetChangeReportFlags()
			{
				return 0u;
			}

			protected virtual void OperationComplete()
			{
			}

			protected virtual bool OperationFailed(CASException e)
			{
				return false;
			}

			protected abstract void Initialize();

			public void AddStep(Step step)
			{
				mApplySteps.Add(step);
			}

			public void RequestReapply()
			{
				mInitialized = false;
			}

			public Step Top()
			{
				if (mApplySteps.Count > 0)
				{
					return mApplySteps[mApplySteps.Count - 1];
				}
				return null;
			}
		}

		private class UpdateThumbnailsOperation : Operation
		{
			protected override void Initialize()
			{
			}

			protected override void OperationComplete()
			{
				GetSingleton().OnUpdateThumbnails();
			}
		}

		private class UpdateSingleThumbnailOperation : Operation
		{
			private int mIndex = -1;

			public UpdateSingleThumbnailOperation(int index)
			{
				mIndex = index;
			}

			protected override void Initialize()
			{
				AddStep(new UpdateSingleThumbnailStep(mIndex));
			}

			protected override void OperationComplete()
			{
			}
		}

		private class UpdateSingleThumbnailStep : Operation.Step
		{
			private int mIndex;

			public UpdateSingleThumbnailStep(int simIndex)
			{
				mIndex = simIndex;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (singleton.OnUpdateSingleThumbnail != null)
				{
					singleton.OnUpdateSingleThumbnail(mIndex);
				}
			}

			public override void Undo()
			{
			}
		}

		private class ClearStackOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new ClearStackStep());
			}
		}

		private class ClearStackStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().ClearOperationStack();
			}

			public override void Undo()
			{
			}
		}

		private class AddSimToHouseholdOperation : Operation
		{
			private bool mClearNameAndTraits;

			public AddSimToHouseholdOperation(bool clearNameAndTraits)
			{
				mClearNameAndTraits = clearNameAndTraits;
			}

			protected override void Initialize()
			{
				if (mClearNameAndTraits)
				{
					AddStep(new ClearNameAndTraitsStep());
				}
				AddStep(new AddSimToHouseholdStep());
				AddStep(new ClearStackStep());
			}

			protected override void OperationComplete()
			{
				int num = GetSingleton().NumInHousehold - 1;
				GetSingleton().OnSimAddedToHousehold(num);
				CASOperationStack.Instance.Push(new UpdateSingleThumbnailOperation(num));
			}
		}

		private class AddSimToHouseholdStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().AddSimToHousehold();
				GetSingleton().ValidateCurrentSim();
			}

			public override void Undo()
			{
			}
		}

		private class CreateNewSimOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().PreviewSimIndex));
				AddStep(new ChooseRandomSimStep());
				AddStep(new ClearNameAndTraitsStep());
				AddStep(new AddSimToHouseholdStep());
				AddStep(new ClearStackStep());
			}

			protected override void OperationComplete()
			{
				GetSingleton().OnSimAddedToHousehold(GetSingleton().PreviewSimIndex);
				CASOperationStack.Instance.Push(new UpdateSingleThumbnailOperation(GetSingleton().PreviewSimIndex));
			}
		}

		private class CreateNewPetOperation : Operation
		{
			private CASAgeGenderFlags mAgeGenderSpecies;

			public CreateNewPetOperation(CASAgeGenderFlags ageGenderSpecies)
			{
				mAgeGenderSpecies = ageGenderSpecies;
				if ((mAgeGenderSpecies & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Dog && RandomUtil.CoinFlip())
				{
					mAgeGenderSpecies &= ~CASAgeGenderFlags.Dog;
					mAgeGenderSpecies |= CASAgeGenderFlags.LittleDog;
				}
			}

			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().PreviewSimIndex));
				AddStep(new ChooseRandomPetStep(mAgeGenderSpecies));
				AddStep(new ClearNameAndTraitsStep());
				AddStep(new AddSimToHouseholdStep());
				AddStep(new ClearStackStep());
			}

			protected override void OperationComplete()
			{
				GetSingleton().OnSimAddedToHousehold(GetSingleton().PreviewSimIndex);
				CASOperationStack.Instance.Push(new UpdateSingleThumbnailOperation(GetSingleton().PreviewSimIndex));
			}
		}

		private class RenameSimStep : Operation.Step
		{
			private string mFirstName;

			private string mLastName;

			public RenameSimStep(string firstName, string lastName)
			{
				mFirstName = firstName;
				mLastName = lastName;
			}

			public override void Apply()
			{
				GetSingleton().FirstName = mFirstName;
				GetSingleton().LastName = mLastName;
			}
		}

		private class CloneSimOperation : Operation
		{
			private int mIndex = -1;

			public CloneSimOperation(int index)
			{
				mIndex = index;
			}

			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().PreviewSimIndex));
				AddStep(new SetPreviewSimStep(mIndex, true));
				AddStep(new ClearStackStep());
			}

			protected override void OperationComplete()
			{
				GetSingleton().RequestAddSimToHousehold(false);
			}
		}

		private class CloneSimStep : Operation.Step
		{
			private int mIndex = -1;

			public CloneSimStep(int index)
			{
				mIndex = index;
			}

			public override void Apply()
			{
				GetSingleton().AddSimToHousehold();
			}

			public override void Undo()
			{
			}
		}

		private class UpdateCurrentSimOperation : Operation
		{
			private int mSimIndex = -1;

			private bool mbAllCategories = true;

			public UpdateCurrentSimOperation(bool bAllCategories)
			{
				mbAllCategories = bAllCategories;
			}

			protected override void Initialize()
			{
				mSimIndex = GetSingleton().PreviewSimIndex;
				AddStep(new UpdateCurrentSimStep(mbAllCategories));
				AddStep(new UpdateSingleThumbnailStep(mSimIndex));
			}

			protected override void OperationComplete()
			{
				if (GetSingleton().OnSimUpdated != null)
				{
					GetSingleton().OnSimUpdated(mSimIndex);
				}
			}
		}

		private class UpdateCurrentSimStep : Operation.Step
		{
			private bool mbAllCategories = true;

			public UpdateCurrentSimStep(bool allCategories)
			{
				mbAllCategories = allCategories;
			}

			public override void Apply()
			{
				GetSingleton().UpdateCurrentSim(mbAllCategories);
			}

			public override void Undo()
			{
			}
		}

		private class SaveSimToWorldOperation : Operation
		{
			private int mSimIndex = -1;

			protected override void Initialize()
			{
				AddStep(new SaveSimToWorldStep());
			}

			protected override void OperationComplete()
			{
				if (GetSingleton().OnSimUpdated != null)
				{
					GetSingleton().OnSimUpdated(mSimIndex);
				}
			}
		}

		private class SaveSimToWorldStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().SaveSimToWorld();
			}
		}

		private class DeleteSimFromHouseholdOperation : Operation
		{
			private int mIndexToDelete = -1;

			private int mNewSimToSelect = -1;

			private SetPreviewSimStep mSetNextPreviewStep;

			public int NewSimToSelect
			{
				set
				{
					mNewSimToSelect = value;
					mSetNextPreviewStep.PreviewIndex = value;
				}
			}

			public DeleteSimFromHouseholdOperation(int index)
			{
				mIndexToDelete = index;
			}

			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().PreviewSimIndex));
				AddStep(new DeleteSimFromHouseholdStep(mIndexToDelete, this));
				mSetNextPreviewStep = new SetPreviewSimStep(-1, false);
				AddStep(mSetNextPreviewStep);
			}

			protected override void OperationComplete()
			{
				GetSingleton().OnSimDeleted(mIndexToDelete);
				GetSingleton().PreviewSimIndex = mNewSimToSelect;
				GetSingleton().OnSimPreviewChange(mNewSimToSelect);
				CASOperationStack.Instance.Push(new UpdateThumbnailsOperation());
			}
		}

		private class DeleteSimFromHouseholdStep : Operation.Step
		{
			private int mIndex = -1;

			private DeleteSimFromHouseholdOperation mOperation;

			public DeleteSimFromHouseholdStep(int index, DeleteSimFromHouseholdOperation op)
			{
				mIndex = index;
				mOperation = op;
			}

			public override void Apply()
			{
				int newSimToSelect = GetSingleton().DeleteSimFromHousehold(mIndex);
				mOperation.NewSimToSelect = newSimToSelect;
			}

			public override void Undo()
			{
			}
		}

		private class SaveSimOperation : Operation
		{
			private int mIndex;

			protected override void Initialize()
			{
				mIndex = GetSingleton().mEditSimIndex;
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().PreviewSimIndex));
				AddStep(new SaveSimStep());
			}

			protected override void OperationComplete()
			{
			}
		}

		private class SaveSimStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().SaveSim();
			}

			public override void Undo()
			{
			}
		}

		private class ReplaceSimOperation : Operation
		{
			private int mIndex;

			public ReplaceSimOperation(int index)
			{
				mIndex = index;
			}

			protected override void Initialize()
			{
				AddStep(new ReplaceSimStep(mIndex));
				AddStep(new UpdateSingleThumbnailStep(mIndex));
			}

			protected override void OperationComplete()
			{
				if (GetSingleton().OnSimReplaced != null)
				{
					GetSingleton().OnSimReplaced(mIndex);
				}
			}
		}

		private class ReplaceSimStep : Operation.Step
		{
			protected int mIndex;

			protected SimDescription mNewSimDesc;

			protected SimDescription mPreviousSimDesc;

			public ReplaceSimStep(int index)
			{
				mIndex = index;
				mNewSimDesc = GetSingleton().CurrentSimDescription as SimDescription;
				mPreviousSimDesc = GetSingleton().GetSimDescription(mIndex);
			}

			public override void Apply()
			{
				GetSingleton().ReplaceSim(mIndex, mNewSimDesc);
			}

			public override void Undo()
			{
				GetSingleton().ReplaceSim(mIndex, mPreviousSimDesc);
			}
		}

		private class SetPreviewSimOperation : Operation
		{
			protected int mIndex;

			protected bool mToClone;

			public SetPreviewSimOperation(int index, bool toClone)
			{
				mIndex = index;
				mToClone = toClone;
			}

			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new UpdateSingleThumbnailStep(GetSingleton().mEditSimIndex));
				AddStep(new SetPreviewSimStep(mIndex, mToClone));
				AddStep(new ClearStackStep());
			}

			protected override void OperationComplete()
			{
				GetSingleton().PreviewSimIndex = mIndex;
				GetSingleton().OnSimPreviewChange(mIndex);
			}
		}

		private class SetPreviewSimOperationNoSave : SetPreviewSimOperation
		{
			public SetPreviewSimOperationNoSave(int index)
				: base(index, false)
			{
			}

			protected override void Initialize()
			{
				AddStep(new SetPreviewSimStep(mIndex, mToClone));
			}
		}

		private class SetPreviewSimStep : Operation.Step
		{
			private int mIndex;

			private bool mToClone;

			public int PreviewIndex
			{
				set
				{
					mIndex = value;
				}
			}

			public SetPreviewSimStep(int index, bool toClone)
			{
				mIndex = index;
				mToClone = toClone;
			}

			public override void Apply()
			{
				if (mIndex != -1)
				{
					GetSingleton().SetPreviewSim(mIndex, mToClone);
				}
			}

			public override void Undo()
			{
			}
		}

		private class SaveHouseholdOperation : Operation
		{
			private string mHouseholdName;

			public SaveHouseholdOperation(string householdName)
			{
				mHouseholdName = householdName;
			}

			protected override void Initialize()
			{
				AddStep(new SaveHouseholdStep());
			}

			protected override void OperationComplete()
			{
				if (GetSingleton().OnHouseholdSaved != null)
				{
					GetSingleton().OnHouseholdSaved(mHouseholdName);
				}
			}
		}

		private class SaveHouseholdStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().SaveHousehold();
			}

			public override void Undo()
			{
			}
		}

		private class SetSimDescOperation : Operation
		{
			private ResourceKey mNewSimDescKey = ResourceKey.kInvalidResourceKey;

			private SimDescription mNewSimDesc;

			private bool mInHousehold = true;

			private bool mIsRobotRestore;

			public SetSimDescOperation(ResourceKey newSimDescKey)
			{
				mNewSimDescKey = newSimDescKey;
				mInHousehold = true;
				mIsRobotRestore = false;
			}

			public SetSimDescOperation(SimDescription newSimDesc, bool inHousehold)
			{
				mNewSimDesc = newSimDesc;
				mInHousehold = inHousehold;
				mIsRobotRestore = false;
			}

			public SetSimDescOperation(SimDescription newSimDesc, bool inHousehold, bool isRobotRestore)
			{
				mNewSimDesc = newSimDesc;
				mInHousehold = inHousehold;
				mIsRobotRestore = isRobotRestore;
			}

			protected override void Initialize()
			{
				if (mNewSimDescKey != ResourceKey.kInvalidResourceKey)
				{
					AddStep(new SetSimDescStep(mNewSimDescKey));
				}
				else if (mNewSimDesc != null)
				{
					AddStep(new SetSimDescStep(mNewSimDesc));
					OccultTypes value = OccultTypes.None;
					if (mNewSimDesc.SupernaturalData != null)
					{
						value = mNewSimDesc.SupernaturalData.OccultType;
					}
					AddStep(new SetOccultTypeStep(value, mInHousehold));
				}
				if (mIsRobotRestore && GetSingleton().RestoreOutfit != null)
				{
					AddStep(new SetOutfitStep(GetSingleton().RestoreOutfit));
				}
			}

			protected override void OperationComplete()
			{
				if (mNewSimDescKey != ResourceKey.kInvalidResourceKey)
				{
					GetSingleton().OnSimLoaded(mNewSimDescKey);
				}
				else if (mNewSimDesc != null)
				{
					GetSingleton().OnSimLoaded(ResourceKey.kInvalidResourceKey);
				}
			}
		}

		private class ChooseRandomSimStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().ChooseRandomSim();
			}

			public override void Undo()
			{
			}
		}

		private class ChooseRandomPetStep : Operation.Step
		{
			private CASAgeGenderFlags mAgeGenderSpecies;

			public ChooseRandomPetStep(CASAgeGenderFlags ageGenderSpecies)
			{
				mAgeGenderSpecies = ageGenderSpecies;
			}

			public override void Apply()
			{
				GetSingleton().ChooseRandomPet(mAgeGenderSpecies);
			}

			public override void Undo()
			{
			}
		}

		private class ChooseRandomRobotStep : Operation.Step
		{
			private CASAgeGenderFlags mAgeGenderSpecies;

			public ChooseRandomRobotStep(CASAgeGenderFlags ageGenderSpecies)
			{
				mAgeGenderSpecies = ageGenderSpecies;
			}

			public override void Apply()
			{
				GetSingleton().ChooseRandomRobot(mAgeGenderSpecies);
			}

			public override void Undo()
			{
			}
		}

		private class SetSimDescStep : Operation.Step
		{
			private bool mFirstTime = true;

			private ResourceKey mNewSimDescKey = ResourceKey.kInvalidResourceKey;

			private SimDescription mNewSimDesc;

			private SimDescription mOldSimDesc;

			public SetSimDescStep(ResourceKey newSimDescKey)
			{
				mNewSimDescKey = newSimDescKey;
			}

			public SetSimDescStep(SimDescription newSimDesc)
			{
				mNewSimDesc = newSimDesc;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldSimDesc = GetSingleton().CurrentSimDescription as SimDescription;
				}
				if (mNewSimDescKey != ResourceKey.kInvalidResourceKey)
				{
					GetSingleton().LoadSim(mNewSimDescKey);
				}
				else if (mNewSimDesc != null)
				{
					GetSingleton().SetSimDescription(mNewSimDesc);
				}
			}

			public override void Undo()
			{
				GetSingleton().SetSimDescription(mOldSimDesc);
			}
		}

		private class ClearNameAndTraitsStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().ClearIdentity();
			}

			public override void Undo()
			{
			}
		}

		private class AddTraitOperation : Operation
		{
			private TraitNames mTrait;

			protected override void Initialize()
			{
				AddStep(new AddTraitStep(mTrait));
			}

			public AddTraitOperation(TraitNames trait)
			{
				mTrait = trait;
			}
		}

		private class RemoveTraitOperation : Operation
		{
			private TraitNames mTrait;

			protected override void Initialize()
			{
				AddStep(new RemoveTraitStep(mTrait));
			}

			public RemoveTraitOperation(TraitNames trait)
			{
				mTrait = trait;
			}
		}

		private class SetTraitsOperation : Operation
		{
			private List<TraitNames> mTraits;

			private bool mPlayTraitAnimation;

			protected override void Initialize()
			{
				AddStep(new SetTraitsStep(mTraits, mPlayTraitAnimation));
			}

			public SetTraitsOperation(List<TraitNames> traits, bool playTraitAnimation)
			{
				mTraits = traits;
				mPlayTraitAnimation = playTraitAnimation;
			}
		}

		private class RandomizeTraitsOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new SetTraitsStep());
			}
		}

		private class SetTraitsStep : Operation.Step
		{
			private List<TraitNames> mNewTraits;

			private List<TraitNames> mOldTraits;

			private bool mPlayTraitAnimation;

			private void SetupOldTraits()
			{
				mOldTraits = new List<TraitNames>();
				List<Trait> traits = GetSingleton().GetTraits();
				foreach (Trait item in traits)
				{
					mOldTraits.Add((TraitNames)item.TraitGuid);
				}
			}

			public SetTraitsStep(List<TraitNames> traits, bool playTraitAnimation)
			{
				mNewTraits = traits;
				mPlayTraitAnimation = playTraitAnimation;
				SetupOldTraits();
			}

			public SetTraitsStep()
			{
				mNewTraits = GetSingleton().GetRandomTraits();
				SetupOldTraits();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetTraits(mNewTraits, mPlayTraitAnimation, true);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetTraits(mOldTraits, mPlayTraitAnimation, true);
			}
		}

		private class RemoveTraitStep : Operation.Step
		{
			private TraitNames mTrait;

			public RemoveTraitStep(TraitNames trait)
			{
				mTrait = trait;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteRemoveTrait(mTrait);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteAddTrait(mTrait);
			}
		}

		private class AddTraitStep : Operation.Step
		{
			private TraitNames mTrait;

			public AddTraitStep(TraitNames trait)
			{
				mTrait = trait;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteAddTrait(mTrait);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteRemoveTrait(mTrait);
			}
		}

		private class RandomizeFavoriteOperation : Operation
		{
			private FavoriteFoodType mFood;

			private FavoriteMusicType mMusic;

			private Color mColor = Color.Preset.None;

			protected override void Initialize()
			{
				AddStep(new SetFavoriteFoodStep(mFood));
				AddStep(new SetFavoriteMusicStep(mMusic));
				AddStep(new SetFavoriteColorStep(mColor));
			}

			public RandomizeFavoriteOperation(FavoriteFoodType food, FavoriteMusicType music, Color color)
			{
				mFood = food;
				mMusic = music;
				mColor = color;
			}
		}

		private class SetFavoriteFoodOperation : Operation
		{
			private FavoriteFoodType mFavFood;

			protected override void Initialize()
			{
				AddStep(new SetFavoriteFoodStep(mFavFood));
			}

			public SetFavoriteFoodOperation(FavoriteFoodType food)
			{
				mFavFood = food;
			}
		}

		private class SetFavoriteFoodStep : Operation.Step
		{
			private FavoriteFoodType mNewFavoriteFood;

			private FavoriteFoodType mOldFavoriteFood;

			public SetFavoriteFoodStep(FavoriteFoodType food)
			{
				mNewFavoriteFood = food;
				mOldFavoriteFood = GetSingleton().mCurrentSimData.mFavouriteFoodType;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetFavoriteFood(mNewFavoriteFood);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetFavoriteFood(mOldFavoriteFood);
			}
		}

		private class SetFavoriteMusicOperation : Operation
		{
			private FavoriteMusicType mFavMusic;

			protected override void Initialize()
			{
				AddStep(new SetFavoriteMusicStep(mFavMusic));
			}

			public SetFavoriteMusicOperation(FavoriteMusicType music)
			{
				mFavMusic = music;
			}
		}

		private class SetFavoriteMusicStep : Operation.Step
		{
			private FavoriteMusicType mNewFavoriteMusic;

			private FavoriteMusicType mOldFavoriteMusic;

			public SetFavoriteMusicStep(FavoriteMusicType music)
			{
				mNewFavoriteMusic = music;
				mOldFavoriteMusic = GetSingleton().mCurrentSimData.mFavouriteMusicType;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetFavoriteMusic(mNewFavoriteMusic);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetFavoriteMusic(mOldFavoriteMusic);
			}
		}

		private class SetFavoriteColorOperation : Operation
		{
			private Color mFavColor;

			protected override void Initialize()
			{
				AddStep(new SetFavoriteColorStep(mFavColor));
			}

			public SetFavoriteColorOperation(Color color)
			{
				mFavColor = color;
			}
		}

		private class SetFavoriteColorStep : Operation.Step
		{
			private Color mNewFavoriteColor = Color.Preset.None;

			private Color mOldFavoriteColor = Color.Preset.None;

			public SetFavoriteColorStep(Color color)
			{
				mNewFavoriteColor = color;
				mOldFavoriteColor = GetSingleton().mCurrentSimData.mFavouriteColor;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetFavoriteColor(mNewFavoriteColor);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetFavoriteColor(mOldFavoriteColor);
			}
		}

		private class SetSignOperation : Operation
		{
			private Zodiac mZodiac;

			protected override void Initialize()
			{
				AddStep(new SetSignStep(mZodiac));
			}

			public SetSignOperation(Zodiac zodiac)
			{
				mZodiac = zodiac;
			}
		}

		private class SetSignStep : Operation.Step
		{
			private Zodiac mNewZodiac = Zodiac.Unset;

			private Zodiac mOldZodiac = Zodiac.Unset;

			public SetSignStep(Zodiac zodiac)
			{
				mNewZodiac = zodiac;
				mOldZodiac = GetSingleton().mCurrentSimData.Zodiac;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetSign(mNewZodiac);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetSign(mOldZodiac);
			}
		}

		private class SetVoiceVariationOperation : Operation
		{
			private VoiceVariationType mVoiceVariation;

			protected override void Initialize()
			{
				AddStep(new SetVoiceVariationStep(mVoiceVariation));
			}

			public SetVoiceVariationOperation(VoiceVariationType voice)
			{
				mVoiceVariation = voice;
			}
		}

		private class SetVoiceVariationStep : Operation.Step
		{
			private VoiceVariationType mNewVoiceVariation;

			private VoiceVariationType mOldVoiceVariation;

			public SetVoiceVariationStep(VoiceVariationType voice)
			{
				mOldVoiceVariation = voice;
				mNewVoiceVariation = GetSingleton().mCurrentSimData.VoiceVariation;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteVoiceVariation(mNewVoiceVariation);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteVoiceVariation(mOldVoiceVariation);
			}
		}

		private class SetPitchOperation : Operation
		{
			private float mValue;

			protected override void Initialize()
			{
				AddStep(new SetPitchStep(mValue));
			}

			public SetPitchOperation(float value)
			{
				mValue = value;
			}
		}

		private class SetPitchStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public SetPitchStep(float value)
			{
				mOldValue = value;
				mNewValue = GetSingleton().VoicePitchModifier;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetPitch(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetPitch(mOldValue);
			}
		}

		private class SetOccultTypeOperation : Operation
		{
			private OccultTypes mType;

			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new SetOccultTypeStep(mType));
				AddStep(new RemoveOldOccultParts(GetSingleton().CurrentOccultType));
				switch (mType)
				{
				case OccultTypes.Vampire:
				{
					SimOutfit newOccultOutfitByAgeAndGender = OutfitUtils.GetOldOccultOutfitByAgeAndGender(OccultTypes.Vampire.ToString(), GetSingleton().Age, GetSingleton().Gender, ProductVersion.BaseGame);
					List<BodyTypes> list = new List<BodyTypes>();
					list.Add(BodyTypes.Dental);
					list.Add(BodyTypes.BirthMark);
					AddStep(new AddOccultSpecificParts(newOccultOutfitByAgeAndGender, list));
					break;
				}
				case OccultTypes.Werewolf:
				{
					SimOutfit newOccultOutfitByAgeAndGender = OutfitUtils.GetNewOccultOutfitByAgeAndGender("Werewolf_Human", GetSingleton().Age, GetSingleton().Gender, ProductVersion.EP7);
					List<BodyTypes> list = new List<BodyTypes>();
					list.Add(BodyTypes.EyeColor);
					AddStep(new AddOccultSpecificParts(newOccultOutfitByAgeAndGender, list));
					break;
				}
				case OccultTypes.Genie:
				{
					if (GetSingleton().Age >= CASAgeGenderFlags.YoungAdult)
					{
						SimOutfit genieOutfitByAgeAndGender = OutfitUtils.GetGenieOutfitByAgeAndGender(OccultTypes.Genie.ToString(), GetSingleton().Age, GetSingleton().Gender);
						List<BodyTypes> list = new List<BodyTypes>();
						list.Add(BodyTypes.FullBody);
						list.Add(BodyTypes.Hair);
						list.Add(BodyTypes.Shoes);
						AddStep(new AddOccultSpecificParts(genieOutfitByAgeAndGender, list));
					}
					ResourceKey skinToneKey = ResourceKey.kInvalidResourceKey;
					List<ResourceKey> skinToneRamps = GetSingleton().GetSkinToneRamps();
					foreach (ResourceKey item in skinToneRamps)
					{
						if (item.InstanceId == 8416617411484438068L)
						{
							skinToneKey = item;
							break;
						}
					}
					AddStep(new SkinTonePresetStep(skinToneKey, GetSingleton().GetSkinTone()));
					break;
				}
				}
				AddStep(new ClearStackStep());
			}

			public SetOccultTypeOperation(OccultTypes type)
			{
				mType = type;
			}
		}

		private class AddOccultSpecificParts : Operation.Step
		{
			private bool mSwitchToCurrent = true;

			private bool mFirstTime = true;

			private SimOutfit mOverlayUniform;

			private SimOutfit mOldOutfit;

			private List<BodyTypes> mPartsToApply;

			public AddOccultSpecificParts(SimOutfit uniform, List<BodyTypes> bodyTypesToApply)
			{
				mOverlayUniform = uniform;
				mPartsToApply = bodyTypesToApply;
			}

			public AddOccultSpecificParts(SimOutfit uniform, List<BodyTypes> bodyTypesToApply, bool switchToCurrent)
				: this(uniform, bodyTypesToApply)
			{
				mSwitchToCurrent = switchToCurrent;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = GetSingleton().GetCurrentOutfit();
				}
				ulong num = 0uL;
				foreach (BodyTypes item in mPartsToApply)
				{
					num |= MakeFlagFromBodyTypes(item);
				}
				GetSingleton().mCurrentSimData.ApplyBodyTypeToAllOutfits(mOverlayUniform, num, "NewOccultParts");
				if (mSwitchToCurrent)
				{
					OutfitCategories outfitCategory = GetSingleton().OutfitCategory;
					int outfitIndex = GetSingleton().OutfitIndex;
					SimOutfit outfit = GetSingleton().mCurrentSimData.GetOutfit(outfitCategory, outfitIndex);
					GetSingleton().ExecuteSetOutfit(outfit);
				}
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfit(mOldOutfit);
			}
		}

		private class RemoveOldOccultParts : Operation.Step
		{
			private bool mFirstTime = true;

			private OccultTypes mOldOccultType;

			private SimOutfit mOldOutfit;

			public RemoveOldOccultParts(OccultTypes typeToRemove)
			{
				mOldOccultType = typeToRemove;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = GetSingleton().GetCurrentOutfit();
				}
				switch (mOldOccultType)
				{
				case OccultTypes.Vampire:
					GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.Dental, GetSingleton().mBuilder);
					GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BirthMark, GetSingleton().mBuilder);
					break;
				case OccultTypes.Werewolf:
					GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.EyeColor, GetSingleton().mBuilder);
					if (GetSingleton().Age < CASAgeGenderFlags.YoungAdult || GetSingleton().Gender == CASAgeGenderFlags.Female)
					{
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairUpperChest, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairStomach, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairLowerBack, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairUpperBack, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairFullBack, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairForearms, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairCalves, GetSingleton().mBuilder);
						GetSingleton().mCurrentSimData.RemoveBodyTypeOnAllOutfits(BodyTypes.BodyHairFeet, GetSingleton().mBuilder);
					}
					break;
				}
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfit(mOldOutfit);
			}
		}

		private class SetOccultTypeStep : Operation.Step
		{
			private OccultTypes mNewValue;

			private OccultTypes mOldValue;

			private bool mIsInHousehold;

			public SetOccultTypeStep(OccultTypes value)
			{
				mOldValue = GetSingleton().CurrentOccultType;
				mNewValue = value;
				mIsInHousehold = true;
			}

			public SetOccultTypeStep(OccultTypes value, bool isInHousehold)
			{
				mOldValue = GetSingleton().CurrentOccultType;
				mNewValue = value;
				mIsInHousehold = isInHousehold;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetOccultType(mNewValue, mIsInHousehold);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOccultType(mOldValue, mIsInHousehold);
			}
		}

		private class SetFairyWingOperation : Operation
		{
			private WingTypes mType;

			private Vector3 mColor;

			private Vector3 mOldColor;

			private bool mHasOldColor;

			public SetFairyWingOperation(WingTypes type, Vector3 color)
			{
				mType = type;
				mColor = color;
			}

			public SetFairyWingOperation(WingTypes type, Vector3 color, Vector3 oldColor)
			{
				mType = type;
				mColor = color;
				mOldColor = oldColor;
				mHasOldColor = true;
			}

			protected override void Initialize()
			{
				if (mHasOldColor)
				{
					AddStep(new SetFairyWingStep(mType, mColor, mOldColor));
				}
				else
				{
					AddStep(new SetFairyWingStep(mType, mColor));
				}
			}
		}

		private class SetFairyWingStep : Operation.Step
		{
			private WingTypes mNewType;

			private Vector3 mNewColor;

			private WingTypes mOldType;

			private Vector3 mOldColor;

			public SetFairyWingStep(WingTypes type, Vector3 color)
			{
				mOldType = GetSingleton().CurrentWingType;
				mOldColor = GetSingleton().CurrentWingColor;
				mNewType = type;
				mNewColor = color;
			}

			public SetFairyWingStep(WingTypes type, Vector3 color, Vector3 oldColor)
			{
				mOldType = GetSingleton().CurrentWingType;
				mOldColor = oldColor;
				mNewType = type;
				mNewColor = color;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetFairyWings(mNewType, mNewColor);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetFairyWings(mOldType, mOldColor);
			}
		}

		private class TransformToWerewolfOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new UpdateCurrentSimStep(true));
				AddStep(new TransformStep(true));
				AddStep(new ClearStackStep());
			}
		}

		private class TransformToHumanOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new TransformStep(false));
				AddStep(new ClearStackStep());
			}
		}

		private class TransformStep : Operation.Step
		{
			private bool mWasTransformed;

			private bool mWillBeTransformed;

			public TransformStep(bool toWerewolf)
			{
				mWasTransformed = GetSingleton().CurrentlyEditingTransformedWerewolf();
				mWillBeTransformed = toWerewolf;
			}

			public override void Apply()
			{
				if (mWasTransformed != mWillBeTransformed)
				{
					if (mWillBeTransformed)
					{
						GetSingleton().DoSetupEditWerewolfMode();
					}
					else
					{
						GetSingleton().DoExitEditWerewolfMode();
					}
				}
			}

			public override void Undo()
			{
				if (mWasTransformed != mWillBeTransformed)
				{
					if (mWillBeTransformed)
					{
						GetSingleton().DoExitEditWerewolfMode();
					}
					else
					{
						GetSingleton().DoSetupEditWerewolfMode();
					}
				}
			}
		}

		private class ReapplyWerewolfOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new ReapplyWerewolfStep());
			}
		}

		private class ReapplyWerewolfStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().DoSetupEditWerewolfMode();
			}
		}

		private class ExportSupernaturalDataToXMLOperation : Operation
		{
			private int mSimSpreadsheetID;

			protected override void Initialize()
			{
				AddStep(new ExportSupernaturalDataToXMLStep(mSimSpreadsheetID));
			}

			public ExportSupernaturalDataToXMLOperation(int simSpreadsheetID)
			{
				mSimSpreadsheetID = simSpreadsheetID;
			}
		}

		private class ExportSupernaturalDataToXMLStep : Operation.Step
		{
			private int mSimSpreadsheetID;

			public ExportSupernaturalDataToXMLStep(int simSpreadsheetID)
			{
				mSimSpreadsheetID = simSpreadsheetID;
			}

			public override void Apply()
			{
				GetSingleton().ExportSupernaturalDataToXML(mSimSpreadsheetID);
			}

			public override void Undo()
			{
			}
		}

		private class CacheRobotForRestoreOp : Operation
		{
			protected override void Initialize()
			{
				AddStep(new CacheRobotForRestoreStep());
				AddStep(new ClearStackStep());
			}
		}

		private class CacheRobotForRestoreStep : Operation.Step
		{
			public override void Apply()
			{
				GetSingleton().OriginalRobot = GetSingleton().CurrentSimDescription;
				GetSingleton().RestoreOutfit = GetSingleton().GetCurrentOutfit();
			}
		}

		private class CASPartBodyIndexCompare : IComparer
		{
			public int Compare(object x, object y)
			{
				CASPart cASPart = (CASPart)x;
				CASPart cASPart2 = (CASPart)y;
				if (cASPart.DisplayIndex > cASPart2.DisplayIndex)
				{
					return -1;
				}
				if (cASPart.DisplayIndex < cASPart2.DisplayIndex)
				{
					return 1;
				}
				return 0;
			}
		}

		public delegate void EditPartDelegate();

		public struct BlendAmount
		{
			public FacialBlend blend;

			public float amount;

			public BlendAmount(FacialBlend b, float a)
			{
				blend = b;
				amount = a;
			}
		}

		public class CachedWerewolfData
		{
			public bool mBeardUsesHair;

			public bool mEyeUsesHair;

			public bool mBodyUsesHair;

			public GeneticColor[] mHairColors = new GeneticColor[4]
			{
				new GeneticColor(),
				new GeneticColor(),
				new GeneticColor(),
				new GeneticColor()
			};

			public GeneticColor mEyebrowColor = new GeneticColor();

			public GeneticColor[] mFacialHairColors = new GeneticColor[4]
			{
				new GeneticColor(),
				new GeneticColor(),
				new GeneticColor(),
				new GeneticColor()
			};

			public GeneticColor mBodyHairColor = new GeneticColor();
		}

		private abstract class OneShotOperation : Operation
		{
			public OneShotOperation()
			{
				mUndoable = false;
			}
		}

		private abstract class BaselineOperation : Operation
		{
			public BaselineOperation()
			{
				mUndoable = false;
				mClearsStack = true;
			}
		}

		private class CASOperationStack
		{
			public enum SyncResult
			{
				UndoOccurred = 1,
				RedoOccurred = 2,
				ApplyOccurred = 4
			}

			private static CASOperationStack gSingleton = new CASOperationStack();

			private List<Operation> mStack = new List<Operation>();

			private int mCurrentIndex;

			private int mRequestedIndex;

			private int mUndoBlockIndex;

			private Operation mActive;

			private bool mIsRedo;

			private bool mClearRedoStackAfterUndo;

			private bool mClearStackPending;

			public static CASOperationStack Instance
			{
				get
				{
					return gSingleton;
				}
			}

			public Operation Active
			{
				get
				{
					return mActive;
				}
				set
				{
					mActive = value;
				}
			}

			private void NotifyCallbacks()
			{
				if (GetSingleton().OnUndoRedoStackChanged != null)
				{
					if (mUndoBlockIndex != 0)
					{
						GetSingleton().OnUndoRedoStackChanged(mCurrentIndex - mUndoBlockIndex, mStack.Count - mUndoBlockIndex);
					}
					else
					{
						GetSingleton().OnUndoRedoStackChanged(mCurrentIndex, mStack.Count);
					}
				}
			}

			private void RemovePreviousOperationFromStack()
			{
				mCurrentIndex--;
				if (mRequestedIndex > mCurrentIndex)
				{
					mRequestedIndex--;
				}
				mStack.RemoveAt(mCurrentIndex);
			}

			private void ClearStackToCurrentOperation()
			{
				mStack.RemoveRange(0, mCurrentIndex - 1);
				if (mRequestedIndex >= mCurrentIndex)
				{
					mRequestedIndex -= mCurrentIndex;
				}
				else
				{
					mCurrentIndex = 0;
				}
				mCurrentIndex = 0;
			}

			private bool Undo()
			{
				if (mCurrentIndex <= 0)
				{
					return false;
				}
				Active = mStack[--mCurrentIndex];
				Active.Undo();
				NotifyCallbacks();
				return true;
			}

			private bool Apply()
			{
				if (mCurrentIndex >= mStack.Count)
				{
					return false;
				}
				Active = mStack[mCurrentIndex++];
				Active.Apply();
				if (Active.ClearsStack)
				{
					ClearStackToCurrentOperation();
				}
				else if (!Active.Undoable)
				{
					RemovePreviousOperationFromStack();
				}
				NotifyCallbacks();
				return true;
			}

			private void UpdateChangeReporter()
			{
				uint num = 0u;
				for (int i = 0; i < mCurrentIndex; i++)
				{
					num |= mStack[i].GetChangeReportFlags();
				}
				if (num != 0)
				{
					num |= 1;
				}
				CASChangeReporter.Instance.SetCurrentOutfitChanges(num);
			}

			public bool UpToDate()
			{
				return mRequestedIndex == mCurrentIndex;
			}

			public uint Sync()
			{
				uint num = 0u;
				if (mRequestedIndex < mCurrentIndex)
				{
					while (mRequestedIndex < mCurrentIndex)
					{
						Undo();
					}
					num |= 1;
					if (mClearRedoStackAfterUndo)
					{
						mStack.RemoveRange(mRequestedIndex, mStack.Count - mRequestedIndex);
						NotifyCallbacks();
						mClearRedoStackAfterUndo = false;
					}
					UpdateChangeReporter();
				}
				if (mRequestedIndex > mCurrentIndex)
				{
					if (mIsRedo)
					{
						num |= 2;
						mIsRedo = false;
					}
					else
					{
						num |= 4;
					}
					while (mRequestedIndex > mCurrentIndex)
					{
						Apply();
					}
					if (mClearStackPending)
					{
						Reset();
						mClearStackPending = false;
					}
					UpdateChangeReporter();
				}
				return num;
			}

			public Operation Top()
			{
				if (mStack.Count == 0)
				{
					return null;
				}
				return mStack[mStack.Count - 1];
			}

			public void Push(Operation op)
			{
				if (mRequestedIndex == mCurrentIndex)
				{
					mStack.RemoveRange(mRequestedIndex, mStack.Count - mRequestedIndex);
				}
				else if (mRequestedIndex > mCurrentIndex)
				{
					mStack.RemoveRange(mRequestedIndex, mStack.Count - mRequestedIndex);
				}
				else
				{
					mStack.RemoveRange(mCurrentIndex, mStack.Count - mCurrentIndex);
				}
				mStack.Add(op);
				mRequestedIndex = mStack.Count;
			}

			public bool RequestUndo()
			{
				if (mRequestedIndex == 0 || mRequestedIndex == mUndoBlockIndex)
				{
					return false;
				}
				mRequestedIndex--;
				return true;
			}

			public void RequestRedo()
			{
				mIsRedo = RequestApply();
			}

			public bool RequestApply()
			{
				if (mRequestedIndex >= mStack.Count)
				{
					return false;
				}
				mRequestedIndex++;
				return true;
			}

			public bool RequestReapply()
			{
				if (mCurrentIndex >= mStack.Count)
				{
					mCurrentIndex = mStack.Count - 1;
				}
				mRequestedIndex = mStack.Count;
				mStack[mStack.Count - 1].RequestReapply();
				return true;
			}

			public void RequestApplyAll()
			{
				mRequestedIndex = mStack.Count;
			}

			public void RequestUndoAll()
			{
				mRequestedIndex = mUndoBlockIndex;
			}

			public void RequestClearRedo()
			{
				if (mRequestedIndex == mCurrentIndex)
				{
					mStack.RemoveRange(mRequestedIndex, mStack.Count - mRequestedIndex);
					NotifyCallbacks();
					mClearRedoStackAfterUndo = false;
				}
				else
				{
					mClearRedoStackAfterUndo = mRequestedIndex < mCurrentIndex;
				}
			}

			public void RequestClearStack()
			{
				mClearStackPending = true;
			}

			public void Reset()
			{
				mStack.Clear();
				mCurrentIndex = 0;
				mRequestedIndex = 0;
				mUndoBlockIndex = 0;
				mActive = null;
				NotifyCallbacks();
			}

			public bool IsEmpty()
			{
				return mStack.Count == 0;
			}

			public bool IsSingleEntry()
			{
				return mStack.Count == 1;
			}

			public void RequestSetUndoBlock()
			{
				mUndoBlockIndex = mRequestedIndex;
				NotifyCallbacks();
			}

			public void RequestClearUndoBlock()
			{
				mUndoBlockIndex = 0;
				NotifyCallbacks();
			}
		}

		private class ClearBuilderOperation : Operation
		{
			protected override void Initialize()
			{
				GetSingleton().ClearBuilder();
			}
		}

		private class AddPartAndCommitPresetEntryOperation : Operation
		{
			private CASPart mPart;

			private KeyValuePair<string, Dictionary<string, Complate>> mPreset;

			protected override void Initialize()
			{
				string designPreset = GetSingleton().GetDesignPreset(mPart);
				GetSingleton().ReplacePart(mPart, designPreset);
				AddStep(new ReplacePresetEntryForPartStep(mPart, mPreset, null));
			}

			public AddPartAndCommitPresetEntryOperation(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> presetEntry)
			{
				mPart = part;
				mPreset = presetEntry;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, false);
			}
		}

		private class CommitPresetEntryToPartOperation : Operation
		{
			private CASPart mPart;

			private KeyValuePair<string, Dictionary<string, Complate>> mPreset;

			private string mOldPreset;

			public bool mFinalize;

			public CASPart Part
			{
				get
				{
					return mPart;
				}
				set
				{
					mPart = value;
				}
			}

			public KeyValuePair<string, Dictionary<string, Complate>> Preset
			{
				get
				{
					return mPreset;
				}
				set
				{
					mPreset = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new ReplacePresetEntryForPartStep(mPart, mPreset, mOldPreset));
			}

			public CommitPresetEntryToPartOperation(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset)
			{
				mPart = part;
				mPreset = preset;
				mOldPreset = GetSingleton().mBuilder.GetDesignPresetString(part);
				mFinalize = true;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, true);
			}
		}

		private class CommitPresetStringToPartOperation : Operation
		{
			private CASPart mPart;

			private string mPreset;

			private string mOldPreset;

			public bool mFinalize;

			public CASPart Part
			{
				get
				{
					return mPart;
				}
				set
				{
					mPart = value;
				}
			}

			public string Preset
			{
				get
				{
					return mPreset;
				}
				set
				{
					mPreset = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new ReplacePresetStringForPartStep(mPart, mPreset, mOldPreset));
			}

			public CommitPresetStringToPartOperation(CASPart part, string preset)
			{
				mPart = part;
				mPreset = (string)preset.Clone();
				mOldPreset = GetSingleton().mBuilder.GetDesignPresetString(part);
				mFinalize = true;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, true);
			}
		}

		private class HueShiftPeltOperation : Operation
		{
			private CASPart mBasePart;

			private Vector3 mTargetHSV;

			private Vector3 mInitialHSVShift;

			private Dictionary<ResourceKey, Vector3[]> mSourceHSVs;

			public bool mFinalize;

			public Dictionary<ResourceKey, Vector3[]> SourceHSVs
			{
				get
				{
					return mSourceHSVs;
				}
				set
				{
					mSourceHSVs = value;
				}
			}

			public Vector3 TargetHSV
			{
				get
				{
					return mTargetHSV;
				}
				set
				{
					mTargetHSV = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new HueShiftPeltStep(mTargetHSV, mBasePart, mSourceHSVs, mInitialHSVShift));
			}

			public HueShiftPeltOperation(Vector3 targetHSV, CASPart basePart, List<CASPart> partsToShift, Dictionary<ResourceKey, Vector3[]> sourceHSVs, Vector3 initialHSVShift)
			{
				GetSingleton();
				mTargetHSV = targetHSV;
				mSourceHSVs = sourceHSVs;
				mBasePart = basePart;
				mInitialHSVShift = initialHSVShift;
				mFinalize = true;
				if (mSourceHSVs == null)
				{
					PopulateHSVs(partsToShift);
					return;
				}
				if (basePart.Key != mBasePart.Key)
				{
					PopulateHSVs(partsToShift);
					return;
				}
				if (partsToShift.Contains(basePart))
				{
					if (partsToShift.Count != sourceHSVs.Count)
					{
						PopulateHSVs(partsToShift);
						return;
					}
				}
				else if (partsToShift.Count != sourceHSVs.Count - 1)
				{
					PopulateHSVs(partsToShift);
					return;
				}
				foreach (CASPart item in partsToShift)
				{
					if (!sourceHSVs.ContainsKey(item.Key))
					{
						PopulateHSVs(partsToShift);
						break;
					}
				}
			}

			private void PopulateHSVs(List<CASPart> partsToShift)
			{
				mSourceHSVs = new Dictionary<ResourceKey, Vector3[]>();
				Vector3[] array = ExtractPeltColors(mBasePart);
				mSourceHSVs.Add(mBasePart.Key, array);
				mInitialHSVShift = array[0];
				foreach (CASPart item in partsToShift)
				{
					if (item.Key != mBasePart.Key)
					{
						mSourceHSVs.Add(item.Key, ExtractPeltColors(item));
					}
				}
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mBasePart, true);
			}
		}

		private class SetPeltLayersOpacityOperation : Operation
		{
			private CASPart mPart;

			private Dictionary<CASPart, float> mLinkedPartOpacities;

			private float mOldOpacity;

			private float mNewOpacity;

			public bool mFinalize;

			public CASPart Part
			{
				get
				{
					return mPart;
				}
				set
				{
					mPart = value;
				}
			}

			public float Opacity
			{
				get
				{
					return mNewOpacity;
				}
				set
				{
					mNewOpacity = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetPeltLayersOpacityStep(mPart, mLinkedPartOpacities, mOldOpacity, mNewOpacity));
			}

			public SetPeltLayersOpacityOperation(CASPart part, List<CASPart> linkedParts, float newOpacity)
			{
				mPart = part;
				mNewOpacity = newOpacity;
				mOldOpacity = GetOpacity(mPart);
				foreach (CASPart linkedPart in linkedParts)
				{
					if (!(linkedPart.Key == mPart.Key))
					{
						if (mLinkedPartOpacities == null)
						{
							mLinkedPartOpacities = new Dictionary<CASPart, float>();
						}
						mLinkedPartOpacities.Add(linkedPart, GetOpacity(linkedPart));
					}
				}
				mFinalize = true;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, true);
			}

			private float GetOpacity(CASPart part)
			{
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
				Complate value = null;
				if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					Complate.Variable variable = value.FindVariable("Opacity");
					if (variable != null)
					{
						return float.Parse(variable.Value);
					}
				}
				return 1f;
			}
		}

		private class SetPeltLayersRotationOperation : Operation
		{
			private CASPart mPart;

			private Dictionary<CASPart, Vector3> mLinkedPartRotations;

			private Vector3 mOldRotation;

			private Vector2 mCenterPoint;

			private float mNewRotation;

			public bool mFinalize;

			public CASPart Part
			{
				get
				{
					return mPart;
				}
				set
				{
					mPart = value;
				}
			}

			public float Rotation
			{
				get
				{
					return mNewRotation;
				}
				set
				{
					mNewRotation = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetPeltLayersRotationStep(mPart, mLinkedPartRotations, mCenterPoint, mOldRotation, mNewRotation));
			}

			public SetPeltLayersRotationOperation(CASPart part, List<CASPart> linkedParts, Vector2 centerPoint, float newRotation)
			{
				mPart = part;
				mNewRotation = newRotation;
				mOldRotation = GetRotation(mPart);
				foreach (CASPart linkedPart in linkedParts)
				{
					if (linkedPart.Key == mPart.Key)
					{
						continue;
					}
					Vector3 rotation = GetRotation(linkedPart);
					if (rotation != Vector3.Invalid)
					{
						if (mLinkedPartRotations == null)
						{
							mLinkedPartRotations = new Dictionary<CASPart, Vector3>();
						}
						mLinkedPartRotations.Add(linkedPart, rotation);
					}
				}
				mCenterPoint = centerPoint;
				mFinalize = true;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, true);
			}

			private Vector3 GetRotation(CASPart part)
			{
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
				Complate value = null;
				if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					Complate.Variable variable = value.FindVariable("Rotation");
					if (variable != null)
					{
						float z = float.Parse(variable.Value);
						variable = value.FindVariable("Translation");
						if (variable != null)
						{
							string[] array = variable.Value.Split(',');
							float x = float.Parse(array[0]);
							float y = float.Parse(array[1]);
							return new Vector3(x, y, z);
						}
					}
				}
				return Vector3.Invalid;
			}
		}

		private class SetPeltLayersTranslationScaleOperation : Operation
		{
			public class TranslationScaleInfo
			{
				public CASPart Part;

				public float ScaleX;

				public float ScaleY;

				public Vector2 Position;
			}

			private TranslationScaleInfo mMainTranslation;

			private List<TranslationScaleInfo> mTranslationScaleInfos;

			private float mScaleScaleX;

			private float mScaleScaleY;

			private Vector2 mNewCenterPoint;

			private Vector2 mOldCenterPoint;

			public bool mFinalize;

			private float mRotation;

			public CASPart Part
			{
				get
				{
					return mMainTranslation.Part;
				}
			}

			public float ScaleScaleX
			{
				get
				{
					return mScaleScaleX;
				}
				set
				{
					mScaleScaleX = value;
				}
			}

			public float ScaleScaleY
			{
				get
				{
					return mScaleScaleY;
				}
				set
				{
					mScaleScaleY = value;
				}
			}

			public Vector2 NewCenterPoint
			{
				get
				{
					return mNewCenterPoint;
				}
				set
				{
					mNewCenterPoint = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetPeltLayersTranslationScaleStep(mMainTranslation, mTranslationScaleInfos, mScaleScaleX, mScaleScaleY, mNewCenterPoint, mOldCenterPoint, mRotation));
			}

			public SetPeltLayersTranslationScaleOperation(CASPart part, List<CASPart> linkedParts, float scaleScaleX, float scaleScaleY, Vector2 newCenterPoint, Vector2 oldCenterPoint)
			{
				mScaleScaleX = scaleScaleX;
				mScaleScaleY = scaleScaleY;
				mNewCenterPoint = newCenterPoint;
				mOldCenterPoint = oldCenterPoint;
				mMainTranslation = GetTranslationScaleInfo(part, out mRotation);
				foreach (CASPart linkedPart in linkedParts)
				{
					if (linkedPart.Key == part.Key)
					{
						continue;
					}
					float rotation;
					TranslationScaleInfo translationScaleInfo = GetTranslationScaleInfo(linkedPart, out rotation);
					if (translationScaleInfo != null)
					{
						if (mTranslationScaleInfos == null)
						{
							mTranslationScaleInfos = new List<TranslationScaleInfo>();
						}
						mTranslationScaleInfos.Add(translationScaleInfo);
					}
				}
				mFinalize = true;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mMainTranslation.Part, true);
			}

			private TranslationScaleInfo GetTranslationScaleInfo(CASPart part, out float rotation)
			{
				TranslationScaleInfo translationScaleInfo = new TranslationScaleInfo();
				translationScaleInfo.Part = part;
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
				Complate value = null;
				rotation = 0f;
				if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					Complate.Variable variable = value.FindVariable("Rotation");
					if (variable != null)
					{
						rotation = float.Parse(variable.Value);
					}
					variable = value.FindVariable("ScaleX");
					if (variable != null)
					{
						translationScaleInfo.ScaleX = float.Parse(variable.Value);
						variable = value.FindVariable("ScaleY");
						if (variable != null)
						{
							translationScaleInfo.ScaleY = float.Parse(variable.Value);
							variable = value.FindVariable("Translation");
							if (variable != null)
							{
								string[] array = variable.Value.Split(',');
								translationScaleInfo.Position = new Vector2(float.Parse(array[0]), float.Parse(array[1]));
								return translationScaleInfo;
							}
						}
					}
				}
				return null;
			}
		}

		private class SkinToneOperation : Operation
		{
			private float mValue;

			public float Value
			{
				get
				{
					return mValue;
				}
				set
				{
					mValue = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SkinToneStep(mValue));
			}

			public SkinToneOperation(float value)
			{
				mValue = value;
			}
		}

		private class SetSecondaryNormalMapWeightOperation : Operation
		{
			private float mValue;

			private uint mIndex;

			public float Value
			{
				get
				{
					return mValue;
				}
				set
				{
					mValue = value;
				}
			}

			public float Index
			{
				get
				{
					return mIndex;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetSecondaryNormalMapWeightStep(mIndex, mValue));
			}

			public SetSecondaryNormalMapWeightOperation(uint index, float value)
			{
				mValue = value;
				mIndex = index;
			}
		}

		private class SetAllHairColorOperation : Operation
		{
			private bool mFinalize;

			private BodyTypes mBodyType;

			private Color[] mColors;

			private bool mIncludeBrows;

			private Color mColor;

			private bool mbBeardUseHairColor;

			private bool mbOldBeardUseHairColor;

			public BodyTypes BodyType
			{
				get
				{
					return mBodyType;
				}
			}

			public bool includeBrows
			{
				get
				{
					return mIncludeBrows;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			public Color Color
			{
				get
				{
					return mColor;
				}
				set
				{
					mColor = value;
				}
			}

			public Color[] Colors
			{
				get
				{
					return mColors;
				}
				set
				{
					mColors = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetAllHairColorStep(mBodyType, mColors, mIncludeBrows, mColor, mbOldBeardUseHairColor, mbBeardUseHairColor));
			}

			public SetAllHairColorOperation(BodyTypes bodyType, Color[] colors, bool includeBrows, Color color)
			{
				mBodyType = bodyType;
				mIncludeBrows = includeBrows;
				mColors = colors;
				mColor = color;
				mbBeardUseHairColor = GetSingleton().mCurrentSimData.BeardUsesHairColor;
				mbOldBeardUseHairColor = mbBeardUseHairColor;
				if (bodyType == BodyTypes.Beard && mbBeardUseHairColor)
				{
					mbBeardUseHairColor = false;
				}
			}

			public override uint GetChangeReportFlags()
			{
				return 4u;
			}
		}

		private class SetHairColorOperation : Operation
		{
			private bool mFinalize;

			private BodyTypes mBodyType;

			private int mIndex;

			private Color mColor;

			public BodyTypes BodyType
			{
				get
				{
					return mBodyType;
				}
			}

			public int Index
			{
				get
				{
					return mIndex;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			public Color Color
			{
				get
				{
					return mColor;
				}
				set
				{
					mColor = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetHairColorStep(mBodyType, mIndex, mColor));
			}

			public SetHairColorOperation(BodyTypes bodyType, int index, Color color)
			{
				mBodyType = bodyType;
				mColor = color;
				mIndex = index;
			}

			public override uint GetChangeReportFlags()
			{
				return 4u;
			}
		}

		private class SetBeardUseHairColorOperation : Operation
		{
			private bool mNewStatus;

			public SetBeardUseHairColorOperation(bool newStatus)
			{
				mNewStatus = newStatus;
			}

			protected override void Initialize()
			{
				AddStep(new SetBeardUseHairColorStep(mNewStatus));
			}
		}

		private class SetEyebrowsUseHairColorOperation : Operation
		{
			private bool mNewStatus;

			public SetEyebrowsUseHairColorOperation(bool newStatus)
			{
				mNewStatus = newStatus;
			}

			protected override void Initialize()
			{
				AddStep(new SetEyebrowsUseHairColorStep(mNewStatus));
			}
		}

		private class SetBodyHairUseHairColorOperation : Operation
		{
			private bool mNewStatus;

			public SetBodyHairUseHairColorOperation(bool newStatus)
			{
				mNewStatus = newStatus;
			}

			protected override void Initialize()
			{
				AddStep(new SetBodyHairUseHairColorStep(mNewStatus));
			}
		}

		private class SkinTonePresetOperation : Operation
		{
			private float mIndex;

			private ResourceKey mSkinTone;

			protected override void Initialize()
			{
				AddStep(new SkinTonePresetStep(mSkinTone, mIndex));
			}

			public SkinTonePresetOperation(ResourceKey skinTone, float index, bool bUndoable)
			{
				mIndex = index;
				mSkinTone = skinTone;
				mUndoable = bUndoable;
			}
		}

		private class FatOperation : Operation
		{
			private float mValue;

			public float Value
			{
				get
				{
					return mValue;
				}
				set
				{
					mValue = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new FatStep(mValue));
			}

			public FatOperation(float value)
			{
				mValue = value;
			}
		}

		private class ThinOperation : Operation
		{
			private float mValue;

			public float Value
			{
				get
				{
					return mValue;
				}
				set
				{
					mValue = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new ThinStep(mValue));
			}

			public ThinOperation(float value)
			{
				mValue = value;
			}
		}

		private class ThinFatOperation : Operation
		{
			private float mFat;

			private float mThin;

			public float Thin
			{
				get
				{
					return mThin;
				}
				set
				{
					mThin = value;
				}
			}

			public float Fat
			{
				get
				{
					return mFat;
				}
				set
				{
					mFat = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new ThinFatStep(mThin, mFat));
			}

			public ThinFatOperation(float thin, float fat)
			{
				mThin = thin;
				mFat = fat;
			}
		}

		private class FitOperation : Operation
		{
			private float mValue;

			public float Value
			{
				get
				{
					return mValue;
				}
				set
				{
					mValue = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new FitStep(mValue));
			}

			public FitOperation(float value)
			{
				mValue = value;
			}
		}

		private class SetFurMapOperation : Operation
		{
			private ResourceKey mFurMap;

			private ResourceKey mOldFurMap;

			private bool mFinalize;

			public ResourceKey FurMap
			{
				get
				{
					return mFurMap;
				}
				set
				{
					mFurMap = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetFurMapStep(mFurMap, mOldFurMap));
			}

			public SetFurMapOperation(ResourceKey furMap, bool finalize)
			{
				mFurMap = furMap;
				mOldFurMap = GetSingleton().GetFurMap();
				mFinalize = finalize;
			}
		}

		private class SetNumCurlsOperation : Operation
		{
			private float mNumCurls;

			private float mOldNumCurls;

			private bool mFinalize;

			public float NumCurls
			{
				get
				{
					return mNumCurls;
				}
				set
				{
					mNumCurls = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetNumCurlsStep(mNumCurls, mOldNumCurls));
			}

			public SetNumCurlsOperation(float numCurls, bool finalize)
			{
				mNumCurls = numCurls;
				mOldNumCurls = GetSingleton().GetNumCurls();
				mFinalize = finalize;
			}
		}

		private class SetCurlSizeOperation : Operation
		{
			private float mSize;

			private float mOldSize;

			private bool mFinalize;

			public float Size
			{
				get
				{
					return mSize;
				}
				set
				{
					mSize = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetCurlSizeStep(mSize, mOldSize));
			}

			public SetCurlSizeOperation(float size, bool finalize)
			{
				mSize = size;
				mOldSize = GetSingleton().GetCurlSize();
				mFinalize = finalize;
			}
		}

		private class SetBlendAmountsOperation : Operation
		{
			private Dictionary<FacialBlend, float> mBlends = new Dictionary<FacialBlend, float>();

			private Dictionary<FacialBlend, float> mOldBlends = new Dictionary<FacialBlend, float>();

			private bool mFinalize;

			public Dictionary<FacialBlend, float> Blends
			{
				get
				{
					return mBlends;
				}
				set
				{
					mBlends = value;
					foreach (FacialBlend key in mBlends.Keys)
					{
						if (!mOldBlends.ContainsKey(key))
						{
							mOldBlends.Add(key, GetSingleton().GetBlendAmount(key));
						}
					}
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetBlendAmountsStep(mBlends, mOldBlends));
			}

			public SetBlendAmountsOperation(Dictionary<FacialBlend, float> blends, bool finalize)
			{
				Blends = blends;
				mFinalize = finalize;
			}
		}

		private class RandomizeDesignOperation : Operation
		{
			private CASPart mPart;

			protected override void Initialize()
			{
				GetSingleton().RandomizeDesign(mPart);
			}

			public RandomizeDesignOperation(CASPart part)
			{
				mPart = part;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, true);
			}
		}

		private class AddCASPartOperation : Operation
		{
			private CASPart mPart;

			private bool mRandomizeDesign;

			private string mPreset;

			private BaseBlend mBlend;

			private float mBlendAmount;

			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				if ((singleton.Age & mPart.Age) != 0 && (singleton.Gender & mPart.Gender) != 0)
				{
					GetSingleton().ReplacePart(mPart, mPreset);
					if (mRandomizeDesign)
					{
						GetSingleton().RandomizeDesign(mPart);
					}
					if (mBlend != null)
					{
						if (mBlend is CompoundBlend)
						{
							AddStep(new TriggerCompoundBlendUpdateStep());
						}
						GetSingleton().SetBlendAmount(mBlend, mBlendAmount, false);
					}
				}
				else
				{
					CASOperationStack.Instance.RequestUndo();
					CASOperationStack.Instance.RequestClearRedo();
				}
			}

			public AddCASPartOperation(CASPart part, bool randomizeDesign)
			{
				mPart = part;
				mRandomizeDesign = randomizeDesign;
				mPreset = null;
				mBlend = null;
			}

			public AddCASPartOperation(CASPart part, string presetStr)
			{
				mPart = part;
				mRandomizeDesign = false;
				mPreset = presetStr;
				mBlend = null;
			}

			public AddCASPartOperation(CASPart part, BaseBlend blend, float blendAmount)
			{
				mPart = part;
				mRandomizeDesign = false;
				mPreset = null;
				mBlend = blend;
				mBlendAmount = blendAmount;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, false);
			}
		}

		private class AddPeltLayerOperation : Operation
		{
			private CASPart mPart;

			private string mPreset;

			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				if ((singleton.Age & mPart.Age) != 0 && (singleton.Gender & mPart.Gender) != 0)
				{
					AddStep(new ShiftCasPartLayerStep(16777214u, OutfitUtils.GetCASPartLayer(mPart)));
					GetSingleton().RequestAddPart(mPart, mPreset);
				}
				else
				{
					CASOperationStack.Instance.RequestUndo();
					CASOperationStack.Instance.RequestClearRedo();
				}
			}

			public AddPeltLayerOperation(CASPart part, string presetStr)
			{
				mPart = part;
				mPreset = presetStr;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, false);
			}
		}

		private class MovePeltLayerOperation : Operation
		{
			private CASPart mPart;

			private CASPart mNewPart;

			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				if ((singleton.Age & mNewPart.Age) != 0 && (singleton.Gender & mNewPart.Gender) != 0)
				{
					string designPresetString = singleton.mBuilder.GetDesignPresetString(mPart);
					singleton.RequestRemovePart(mPart);
					AddStep(new ShiftCasPartLayerStep(OutfitUtils.GetCASPartLayer(mPart), OutfitUtils.GetCASPartLayer(mNewPart)));
					singleton.RequestAddPart(mNewPart, designPresetString);
				}
				else
				{
					CASOperationStack.Instance.RequestUndo();
					CASOperationStack.Instance.RequestClearRedo();
				}
			}

			public MovePeltLayerOperation(CASPart part, CASPart newPart)
			{
				mPart = part;
				mNewPart = newPart;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mPart, false);
			}
		}

		private class ShiftCasPartLayerStep : Operation.Step
		{
			private uint mToLayer;

			private uint mFromLayer;

			[CompilerGenerated]
			private static Comparison<CASPart> <>9__CachedAnonymousMethodDelegated;

			[CompilerGenerated]
			private static Comparison<CASPart> <>9__CachedAnonymousMethodDelegatee;

			public override void Undo()
			{
				ShiftCasPartLayer(mFromLayer, mToLayer);
			}

			public override void Apply()
			{
				ShiftCasPartLayer(mToLayer, mFromLayer);
			}

			public ShiftCasPartLayerStep(uint toLayer, uint fromLayer)
			{
				mToLayer = toLayer;
				mFromLayer = fromLayer;
			}

			private void ShiftCasPartLayer(uint toLayer, uint fromLayer)
			{
				uint num = Math.Min(toLayer, fromLayer);
				uint num2 = Math.Max(toLayer, fromLayer);
				CASLogic singleton = GetSingleton();
				List<CASPart> list = new List<CASPart>();
				foreach (CASPart wornPart in singleton.GetWornParts(BodyTypes.PeltLayer))
				{
					uint num3 = OutfitUtils.LayerFromResourceKey(wornPart.Key);
					if (num3 <= num2 && num3 >= num)
					{
						list.Add(wornPart);
					}
				}
				if (toLayer > fromLayer)
				{
					list.Sort((CASPart x, CASPart y) =>
					{
						uint num5 = OutfitUtils.LayerFromResourceKey(x.Key);
						uint num6 = OutfitUtils.LayerFromResourceKey(y.Key);
						if (num5 == num6)
						{
							return 0;
						}
						return (num5 < num6) ? 1 : (-1);
					});
				}
				else
				{
					list.Sort((CASPart x, CASPart y) =>
					{
						uint num5 = OutfitUtils.LayerFromResourceKey(x.Key);
						uint num6 = OutfitUtils.LayerFromResourceKey(y.Key);
						if (num5 == num6)
						{
							return 0;
						}
						return (num5 > num6) ? 1 : (-1);
					});
				}
				foreach (CASPart item in list)
				{
					string designPresetString = singleton.mBuilder.GetDesignPresetString(item);
					GetSingleton().ExecuteRemovePart(item);
					uint num4 = OutfitUtils.LayerFromResourceKey(item.Key);
					ResourceKey baseKey = OutfitUtils.BaseKeyFromResourceKey(item.Key);
					num4 = ((toLayer <= fromLayer) ? (num4 - 1) : (num4 + 1));
					CASPart part = new CASPart(OutfitUtils.ResourceKeyFromBaseKeyAndLayer(baseKey, num4));
					GetSingleton().ExecuteAddPart(part);
					GetSingleton().ExecuteApplyPresetStringToPart(part, designPresetString);
				}
			}
		}

		private class ChangePeltLayerPartOperation : Operation
		{
			private CASPart mNewPart;

			private CASPart mOldPart;

			private string mPreset;

			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				if ((singleton.Age & mNewPart.Age) != 0 && (singleton.Gender & mNewPart.Gender) != 0)
				{
					GetSingleton().RequestRemovePart(mOldPart);
					GetSingleton().RequestAddPart(mNewPart, mPreset);
				}
				else
				{
					CASOperationStack.Instance.RequestUndo();
					CASOperationStack.Instance.RequestClearRedo();
				}
			}

			public ChangePeltLayerPartOperation(CASPart newPart, CASPart oldPart, string newPreset)
			{
				mNewPart = newPart;
				mOldPart = oldPart;
				mPreset = newPreset;
			}

			public override uint GetChangeReportFlags()
			{
				return CASChangeReporter.GetChangeFlagsFromCASPart(mNewPart, false);
			}
		}

		private class RemoveCASPartOperation : Operation
		{
			private CASPart mPart;

			protected override void Initialize()
			{
				GetSingleton().RequestRemovePart(mPart);
			}

			public RemoveCASPartOperation(CASPart part)
			{
				mPart = part;
			}
		}

		private class RemoveCASPartsOperation : Operation
		{
			private CASPart[] mParts;

			protected override void Initialize()
			{
				GetSingleton().RequestRemoveParts(mParts);
			}

			public RemoveCASPartsOperation(CASPart[] parts)
			{
				mParts = parts;
			}
		}

		private class SetBlendAmountOperation : Operation
		{
			private float mAmount;

			private BaseBlend mBlend;

			private bool mFinalize;

			public float Amount
			{
				get
				{
					return mAmount;
				}
				set
				{
					mAmount = value;
				}
			}

			public BaseBlend Blend
			{
				get
				{
					return mBlend;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				if (mBlend is CompoundBlend)
				{
					AddStep(new TriggerCompoundBlendUpdateStep());
				}
				GetSingleton().SetBlendAmount(mBlend, mAmount, false);
			}

			public SetBlendAmountOperation(BaseBlend blend, float amount)
			{
				mBlend = blend;
				mAmount = amount;
			}
		}

		private class DualSetBlendAmountOperation : Operation
		{
			private float mAmount1;

			private BaseBlend mBlend1;

			private float mAmount2;

			private BaseBlend mBlend2;

			private bool mFinalize;

			private uint mNormalMapIndex;

			private float mNormalMapValue;

			public float Amount1
			{
				get
				{
					return mAmount1;
				}
				set
				{
					mAmount1 = value;
				}
			}

			public float Amount2
			{
				get
				{
					return mAmount2;
				}
				set
				{
					mAmount2 = value;
				}
			}

			public BaseBlend Blend1
			{
				get
				{
					return mBlend1;
				}
				set
				{
					mBlend1 = value;
				}
			}

			public BaseBlend Blend2
			{
				get
				{
					return mBlend2;
				}
				set
				{
					mBlend2 = value;
				}
			}

			public new bool Finalize
			{
				get
				{
					return mFinalize;
				}
				set
				{
					mFinalize = value;
				}
			}

			protected override void Initialize()
			{
				if (mBlend1 is CompoundBlend || mBlend2 is CompoundBlend)
				{
					AddStep(new TriggerCompoundBlendUpdateStep());
				}
				if (mNormalMapValue >= 0f)
				{
					AddStep(new SetSecondaryNormalMapWeightStep(mNormalMapIndex, mNormalMapValue));
				}
				if (mBlend1 != null)
				{
					GetSingleton().SetBlendAmount(mBlend1, mAmount1, false);
				}
				if (mBlend2 != null)
				{
					GetSingleton().SetBlendAmount(mBlend2, mAmount2, false);
				}
			}

			public DualSetBlendAmountOperation(BaseBlend blend1, float amount1, BaseBlend blend2, float amount2)
			{
				mBlend1 = blend1;
				mAmount1 = amount1;
				mBlend2 = blend2;
				mAmount2 = amount2;
				mNormalMapValue = -1f;
				mNormalMapIndex = 0u;
			}

			public void SetupNormalMapTweak(uint index, float value)
			{
				mNormalMapIndex = index;
				mNormalMapValue = value;
			}
		}

		private class SetAgeOperation : Operation
		{
			private CASAgeGenderFlags mNewAge;

			public SetAgeOperation(CASAgeGenderFlags newAge)
			{
				mNewAge = newAge;
			}

			protected override void Initialize()
			{
				AddStep(new SetAgeStep(mNewAge));
				OccultTypes currentOccultType = Sims3.Gameplay.UI.Responder.Instance.CASModel.CurrentOccultType;
				if (currentOccultType == OccultTypes.None)
				{
					return;
				}
				switch (currentOccultType)
				{
				case OccultTypes.Werewolf:
					if (GetSingleton().mCurrentSimData.GetOutfitCount(OutfitCategories.Supernatural) > 0)
					{
						AddStep(new SetWerewolfAge(mNewAge));
					}
					break;
				case OccultTypes.Vampire:
				{
					SimOutfit oldOccultOutfitByAgeAndGender = OutfitUtils.GetOldOccultOutfitByAgeAndGender(OccultTypes.Vampire.ToString(), mNewAge, GetSingleton().Gender, ProductVersion.BaseGame);
					if (oldOccultOutfitByAgeAndGender != null && oldOccultOutfitByAgeAndGender.IsValid)
					{
						List<BodyTypes> list = new List<BodyTypes>();
						list.Add(BodyTypes.Dental);
						list.Add(BodyTypes.BirthMark);
						AddStep(new AddOccultSpecificParts(oldOccultOutfitByAgeAndGender, list, false));
					}
					break;
				}
				}
			}
		}

		private class SetGenderOperation : Operation
		{
			private CASAgeGenderFlags mNewGender;

			public SetGenderOperation(CASAgeGenderFlags newGender)
			{
				mNewGender = newGender;
			}

			protected override void Initialize()
			{
				AddStep(new SetGenderStep(mNewGender));
				OccultTypes currentOccultType = Sims3.Gameplay.UI.Responder.Instance.CASModel.CurrentOccultType;
				if (currentOccultType == OccultTypes.None)
				{
					return;
				}
				switch (currentOccultType)
				{
				case OccultTypes.Vampire:
				{
					SimOutfit oldOccultOutfitByAgeAndGender = OutfitUtils.GetOldOccultOutfitByAgeAndGender(OccultTypes.Vampire.ToString(), GetSingleton().Age, mNewGender, ProductVersion.BaseGame);
					List<BodyTypes> list = new List<BodyTypes>();
					list.Add(BodyTypes.Dental);
					list.Add(BodyTypes.BirthMark);
					AddStep(new AddOccultSpecificParts(oldOccultOutfitByAgeAndGender, list, false));
					break;
				}
				case OccultTypes.Genie:
					if (GetSingleton().Age >= CASAgeGenderFlags.YoungAdult)
					{
						AddStep(new SetOutfitStep(OutfitUtils.GetGenieOutfitByAgeAndGender(OccultTypes.Genie.ToString(), GetSingleton().Age, mNewGender)));
					}
					break;
				}
			}
		}

		private class SetSpeciesOperation : Operation
		{
			private CASAgeGenderFlags mNewSpecies;

			public SetSpeciesOperation(CASAgeGenderFlags newSpecies)
			{
				mNewSpecies = newSpecies;
			}

			protected override void Initialize()
			{
				AddStep(new SetSpeciesStep(mNewSpecies));
			}
		}

		private class SetSpeciesAndBreedOperation : Operation
		{
			private CASAgeGenderFlags mNewSpecies;

			private SimOutfit mNewOutfit;

			public SetSpeciesAndBreedOperation(CASAgeGenderFlags newSpecies, SimOutfit newOutfit)
			{
				mNewSpecies = newSpecies;
				mNewOutfit = newOutfit;
			}

			protected override void Initialize()
			{
				AddStep(new SetSpeciesStep(mNewSpecies));
				AddStep(new SetOutfitStep(mNewOutfit, BodyTypes.PeltLayer, BodyTypes.PetHooves));
			}
		}

		private class SetBreedOperation : Operation
		{
			private SimOutfit mNewOutfit;

			public SetBreedOperation(SimOutfit outfit)
			{
				mNewOutfit = outfit;
			}

			protected override void Initialize()
			{
				AddStep(new SetOutfitStep(mNewOutfit, BodyTypes.PeltLayer, BodyTypes.PetHooves));
			}
		}

		private class SetOutfitOperation : Operation
		{
			private SimOutfit mNewOutfit;

			public SetOutfitOperation(SimOutfit outfit)
			{
				mNewOutfit = outfit;
			}

			protected override void Initialize()
			{
				AddStep(new SetOutfitStep(mNewOutfit));
			}
		}

		private class SetOutfitStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			private BodyTypes[] mBodyTypes;

			public SetOutfitStep(SimOutfit newOutfit)
			{
				mNewOutfit = newOutfit;
				mBodyTypes = null;
			}

			public SetOutfitStep(SimOutfit newOutfit, params BodyTypes[] typesToRemove)
			{
				mNewOutfit = newOutfit;
				mBodyTypes = typesToRemove;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = GetSingleton().GetCurrentOutfit();
				}
				if (mBodyTypes != null)
				{
					singleton.mBuilder.RemoveParts(mBodyTypes);
				}
				if (singleton.Age == CASAgeGenderFlags.Elder)
				{
					MakePetElder(singleton.mBuilder);
				}
				singleton.ExecuteSetOutfitWithEvent(mNewOutfit);
				SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
				HorseManager horseManager = null;
				if (simDescription != null)
				{
					horseManager = simDescription.PetManager as HorseManager;
					if (horseManager != null)
					{
						horseManager.ActiveManeHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetMane, ref horseManager.GeneticManeKey);
						horseManager.ActiveHoofHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetHooves, ref horseManager.GeneticHoofKey);
						horseManager.ActiveTailHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetTail, ref horseManager.GeneticTailKey);
						horseManager.ActiveUnicornBeardHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetBeard);
					}
				}
				OutfitUtils.ValidatePetCoat(singleton.mBuilder, "SetOutfitStep");
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetOutfitWithEvent(mOldOutfit);
				SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
				HorseManager horseManager = null;
				if (simDescription != null)
				{
					horseManager = simDescription.PetManager as HorseManager;
					if (horseManager != null)
					{
						horseManager.ActiveManeHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetMane, ref horseManager.GeneticManeKey);
						horseManager.ActiveHoofHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetHooves, ref horseManager.GeneticHoofKey);
						horseManager.ActiveTailHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetTail, ref horseManager.GeneticTailKey);
						horseManager.ActiveUnicornBeardHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetBeard);
					}
				}
			}
		}

		private class SetStateOutfitOperation : Operation
		{
			private SimOutfit mNewOutfit;

			private OutfitCategories mCategory;

			private int mIndex;

			public SetStateOutfitOperation(OutfitCategories category, int index, SimOutfit newOutfit)
			{
				mNewOutfit = newOutfit;
				mCategory = category;
				mIndex = index;
				mUndoable = false;
			}

			protected override void Initialize()
			{
				AddStep(new SetCategoryIndexStep(mCategory, mIndex));
				if (mNewOutfit != null)
				{
					AddStep(new SetOutfitStep(mNewOutfit));
				}
			}
		}

		private class SetCoatOperation : Operation
		{
			private SimOutfit mNewCoat;

			private bool mColorationOnly;

			public SetCoatOperation(SimOutfit coat, bool colorationOnly)
			{
				mNewCoat = coat;
				mColorationOnly = colorationOnly;
			}

			protected override void Initialize()
			{
				AddStep(new SetCoatStep(mNewCoat, mColorationOnly));
			}
		}

		private class SetCoatStep : Operation.Step
		{
			private bool mFirstTime = true;

			private bool mColorationOnly;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			private SimOutfit mNewCoat;

			public SetCoatStep(SimOutfit newCoat, bool colorationOnly)
			{
				mNewCoat = newCoat;
				mColorationOnly = colorationOnly;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					SimBuilder mBuilder = singleton.mBuilder;
					ExecuteSetCoat(singleton.mBuilder, mNewCoat, mColorationOnly);
					mNewOutfit = singleton.GetCurrentOutfit();
					if (singleton.OnSimOutfitIndexChanged != null)
					{
						singleton.OnSimOutfitIndexChanged(0);
					}
				}
				else
				{
					singleton.ExecuteSetOutfitWithEvent(mNewOutfit);
				}
				List<CASPart> wornParts = singleton.GetWornParts(BodyTypes.BasePeltLayer);
				if (wornParts.Count == 0)
				{
					wornParts = singleton.GetWornParts(BodyTypes.PeltLayer);
				}
				if (wornParts.Count > 0 && singleton.OnCASPartAdded != null)
				{
					singleton.OnCASPartAdded(wornParts[0]);
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetOutfitWithEvent(mOldOutfit);
				List<CASPart> wornParts = singleton.GetWornParts(BodyTypes.BasePeltLayer);
				if (wornParts.Count == 0)
				{
					wornParts = singleton.GetWornParts(BodyTypes.PeltLayer);
				}
				if (wornParts.Count > 0 && singleton.OnCASPartAdded != null)
				{
					singleton.OnCASPartAdded(wornParts[0]);
				}
			}
		}

		private class SetHairColorStep : Operation.Step
		{
			private BodyTypes mBodyType;

			private Color[] mOldHairColors;

			private Color[] mNewHairColors;

			private Color mOldSingleColor;

			private int mIndex;

			private Color mColor;

			private bool mOldEyebrowsUseHairColor;

			private bool mOldBodyHairUseHairColor;

			private bool mFirstTime;

			public SetHairColorStep(BodyTypes bodyType, int index, Color color)
			{
				mBodyType = bodyType;
				mIndex = index;
				mColor = color;
				mFirstTime = true;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mOldEyebrowsUseHairColor = GetSingleton().EyebrowsUseHairColor;
					mOldBodyHairUseHairColor = GetSingleton().BodyHairUseHairColor;
					switch (mBodyType)
					{
					case BodyTypes.Hair:
						mOldHairColors = GetSingleton().mCurrentSimData.ActiveHairColors;
						mNewHairColors = GetSingleton().mCurrentSimData.ActiveHairColors;
						mNewHairColors[mIndex] = mColor;
						break;
					case BodyTypes.Beard:
						mOldHairColors = GetSingleton().mCurrentSimData.ActiveFacialHairColors;
						mNewHairColors = GetSingleton().mCurrentSimData.ActiveFacialHairColors;
						mNewHairColors[mIndex] = mColor;
						break;
					case BodyTypes.Eyebrows:
						mOldSingleColor = GetSingleton().mCurrentSimData.ActiveEyebrowColor;
						break;
					case BodyTypes.BodyHairUpperChest:
					case BodyTypes.BodyHairStomach:
					case BodyTypes.BodyHairLowerBack:
					case BodyTypes.BodyHairUpperBack:
					case BodyTypes.BodyHairFullBack:
					case BodyTypes.BodyHairForearms:
					case BodyTypes.BodyHairCalves:
					case BodyTypes.BodyHairFeet:
						mOldSingleColor = GetSingleton().mCurrentSimData.ActiveBodyHairColor;
						break;
					}
				}
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mNewHairColors;
					break;
				case BodyTypes.Beard:
					singleton.mCurrentSimData.ActiveFacialHairColors = mNewHairColors;
					break;
				case BodyTypes.Eyebrows:
					singleton.mCurrentSimData.ActiveEyebrowColor = mColor;
					break;
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
					singleton.mCurrentSimData.ActiveBodyHairColor = mColor;
					break;
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mOldHairColors;
					break;
				case BodyTypes.Beard:
					singleton.mCurrentSimData.ActiveFacialHairColors = mOldHairColors;
					break;
				case BodyTypes.Eyebrows:
					singleton.mCurrentSimData.ActiveEyebrowColor = mOldSingleColor;
					singleton.mCurrentSimData.EyebrowsUseHairColor = mOldEyebrowsUseHairColor;
					break;
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
					singleton.mCurrentSimData.ActiveBodyHairColor = mOldSingleColor;
					singleton.mCurrentSimData.BodyHairUsesHairColor = mOldBodyHairUseHairColor;
					break;
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
			}
		}

		private class SetAllHairColorStep : Operation.Step
		{
			private BodyTypes mBodyType;

			private Color[] mOldHairColors;

			private Color mOldSingleColor;

			private Color[] mColors;

			private Color mSingleColor;

			private bool mIncludeEyebrows;

			private bool mbBeardUseHairColor;

			private bool mbOldBeardUseHairColor;

			private bool mFirstTime;

			public SetAllHairColorStep(BodyTypes bodyType, Color[] color, bool includeEyebrows, Color eyebrowColor, bool oldBeardUseHairColor, bool newBeardUseHairColor)
			{
				mBodyType = bodyType;
				mIncludeEyebrows = includeEyebrows;
				mColors = (Color[])color.Clone();
				mSingleColor = eyebrowColor;
				mbBeardUseHairColor = newBeardUseHairColor;
				mbOldBeardUseHairColor = oldBeardUseHairColor;
				mFirstTime = true;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
				HorseManager horseManager = null;
				if (simDescription != null)
				{
					horseManager = simDescription.PetManager as HorseManager;
				}
				if (mFirstTime)
				{
					switch (mBodyType)
					{
					case BodyTypes.Hair:
						mOldHairColors = GetSingleton().mCurrentSimData.ActiveHairColors;
						if (mIncludeEyebrows)
						{
							mOldSingleColor = GetSingleton().mCurrentSimData.ActiveEyebrowColor;
						}
						break;
					case BodyTypes.Beard:
						mOldHairColors = GetSingleton().mCurrentSimData.ActiveFacialHairColors;
						break;
					case BodyTypes.Eyebrows:
						mOldSingleColor = GetSingleton().mCurrentSimData.ActiveEyebrowColor;
						break;
					case BodyTypes.BodyHairUpperChest:
					case BodyTypes.BodyHairStomach:
					case BodyTypes.BodyHairLowerBack:
					case BodyTypes.BodyHairUpperBack:
					case BodyTypes.BodyHairFullBack:
					case BodyTypes.BodyHairForearms:
					case BodyTypes.BodyHairCalves:
					case BodyTypes.BodyHairFeet:
						mOldSingleColor = GetSingleton().mCurrentSimData.ActiveBodyHairColor;
						break;
					case BodyTypes.PetMane:
						if (horseManager != null)
						{
							mOldHairColors = horseManager.ActiveManeHairColors;
						}
						break;
					case BodyTypes.PetTail:
						if (horseManager != null)
						{
							mOldHairColors = horseManager.ActiveTailHairColors;
						}
						break;
					case BodyTypes.PetHooves:
						if (horseManager != null)
						{
							mOldHairColors = horseManager.ActiveHoofHairColors;
						}
						break;
					case BodyTypes.PetBeard:
						if (horseManager != null && singleton.IsUnicorn())
						{
							mOldHairColors = horseManager.ActiveUnicornBeardHairColors;
						}
						break;
					}
					mFirstTime = false;
				}
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mColors;
					break;
				case BodyTypes.Beard:
					if (mbBeardUseHairColor)
					{
						singleton.mCurrentSimData.BeardUsesHairColor = true;
					}
					else
					{
						singleton.mCurrentSimData.ActiveFacialHairColors = mColors;
					}
					break;
				case BodyTypes.Eyebrows:
					singleton.mCurrentSimData.ActiveEyebrowColor = mSingleColor;
					break;
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
					singleton.mCurrentSimData.ActiveBodyHairColor = mSingleColor;
					break;
				case BodyTypes.PetMane:
					if (horseManager != null)
					{
						horseManager.ActiveManeHairColors = mColors;
					}
					break;
				case BodyTypes.PetTail:
					if (horseManager != null)
					{
						horseManager.ActiveTailHairColors = mColors;
					}
					break;
				case BodyTypes.PetHooves:
					if (horseManager != null)
					{
						horseManager.ActiveHoofHairColors = mColors;
					}
					break;
				case BodyTypes.PetBeard:
					if (horseManager != null && singleton.IsUnicorn())
					{
						horseManager.ActiveUnicornBeardHairColors = mColors;
					}
					break;
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
				if (mIncludeEyebrows)
				{
					singleton.ExecuteUpdateHairColors(BodyTypes.Eyebrows);
				}
				if (singleton.OnSetHairColor != null)
				{
					singleton.OnSetHairColor(mBodyType);
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mOldHairColors;
					if (mIncludeEyebrows)
					{
						singleton.mCurrentSimData.ActiveEyebrowColor = mOldSingleColor;
					}
					break;
				case BodyTypes.Beard:
					singleton.mCurrentSimData.ActiveFacialHairColors = mOldHairColors;
					singleton.mCurrentSimData.BeardUsesHairColor = mbOldBeardUseHairColor;
					break;
				case BodyTypes.Eyebrows:
					singleton.mCurrentSimData.ActiveEyebrowColor = mOldSingleColor;
					break;
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
					singleton.mCurrentSimData.ActiveBodyHairColor = mOldSingleColor;
					break;
				case BodyTypes.PetMane:
				{
					SimDescription simDescription2 = singleton.CurrentSimDescription as SimDescription;
					if (simDescription2 != null)
					{
						HorseManager horseManager2 = simDescription2.PetManager as HorseManager;
						if (horseManager2 != null)
						{
							horseManager2.ActiveManeHairColors = mOldHairColors;
						}
					}
					break;
				}
				case BodyTypes.PetTail:
				{
					SimDescription simDescription4 = singleton.CurrentSimDescription as SimDescription;
					if (simDescription4 != null)
					{
						HorseManager horseManager4 = simDescription4.PetManager as HorseManager;
						if (horseManager4 != null)
						{
							horseManager4.ActiveTailHairColors = mOldHairColors;
						}
					}
					break;
				}
				case BodyTypes.PetHooves:
				{
					SimDescription simDescription3 = singleton.CurrentSimDescription as SimDescription;
					if (simDescription3 != null)
					{
						HorseManager horseManager3 = simDescription3.PetManager as HorseManager;
						if (horseManager3 != null)
						{
							horseManager3.ActiveHoofHairColors = mOldHairColors;
						}
					}
					break;
				}
				case BodyTypes.PetBeard:
				{
					SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
					if (simDescription != null)
					{
						HorseManager horseManager = simDescription.PetManager as HorseManager;
						if (horseManager != null)
						{
							horseManager.ActiveUnicornBeardHairColors = mOldHairColors;
						}
					}
					break;
				}
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
				if (mIncludeEyebrows)
				{
					singleton.ExecuteUpdateHairColors(BodyTypes.Eyebrows);
				}
				if (singleton.OnSetHairColor != null)
				{
					singleton.OnSetHairColor(mBodyType);
				}
			}
		}

		private class SetBeardUseHairColorStep : Operation.Step
		{
			private bool mFirstTime = true;

			private bool mNewValue;

			private bool mOldValue;

			public SetBeardUseHairColorStep(bool value)
			{
				mNewValue = value;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldValue = GetSingleton().mCurrentSimData.BeardUsesHairColor;
					mFirstTime = false;
				}
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.BeardUsesHairColor = mNewValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.Beard);
				}
			}

			public override void Undo()
			{
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.BeardUsesHairColor = mOldValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.Beard);
				}
			}
		}

		private class SetEyebrowsUseHairColorStep : Operation.Step
		{
			private bool mNewValue;

			private bool mOldValue;

			private bool mFirstTime = true;

			public SetEyebrowsUseHairColorStep(bool value)
			{
				mNewValue = value;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldValue = GetSingleton().mCurrentSimData.EyebrowsUseHairColor;
					mFirstTime = false;
				}
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.EyebrowsUseHairColor = mNewValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.Eyebrows);
				}
			}

			public override void Undo()
			{
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.EyebrowsUseHairColor = mOldValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.Eyebrows);
				}
			}
		}

		private class SetBodyHairUseHairColorStep : Operation.Step
		{
			private bool mNewValue;

			private bool mOldValue;

			private bool mFirstTime = true;

			public SetBodyHairUseHairColorStep(bool value)
			{
				mNewValue = value;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldValue = GetSingleton().mCurrentSimData.BodyHairUsesHairColor;
					mFirstTime = false;
				}
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.BodyHairUsesHairColor = mNewValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.BodyHairCalves);
				}
			}

			public override void Undo()
			{
				if (mNewValue != mOldValue)
				{
					CASLogic singleton = GetSingleton();
					singleton.mCurrentSimData.BodyHairUsesHairColor = mOldValue;
					singleton.ExecuteUpdateHairColors(BodyTypes.BodyHairCalves);
				}
			}
		}

		private class SkinTonePresetStep : Operation.Step
		{
			private float mNewIndex;

			private float mOldIndex;

			private ResourceKey mNewKey;

			private ResourceKey mOldKey;

			public SkinTonePresetStep(ResourceKey skinToneKey, float index)
			{
				mNewKey = skinToneKey;
				mNewIndex = index;
				mOldKey = GetSingleton().GetSkinToneResource();
				mOldIndex = GetSingleton().GetSkinTone();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetSkinToneIndex(mNewIndex);
				GetSingleton().ExecuteSetSkinTone(mNewKey);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetSkinToneIndex(mOldIndex);
				GetSingleton().ExecuteSetSkinTone(mOldKey);
			}
		}

		private class SkinToneStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public SkinToneStep(float value)
			{
				mNewValue = value;
				mOldValue = GetSingleton().GetSkinTone();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetSkinToneIndex(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetSkinToneIndex(mOldValue);
			}
		}

		private class SetSecondaryNormalMapWeightStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			private uint mIndex;

			public SetSecondaryNormalMapWeightStep(uint index, float value)
			{
				mNewValue = value;
				mOldValue = GetSingleton().SecondaryNormalMapWeights[index];
				mIndex = index;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetSecondaryNormalMapWeight(mIndex, mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetSecondaryNormalMapWeight(mIndex, mOldValue);
			}
		}

		private class ThinStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public ThinStep(float value)
			{
				mNewValue = value;
				mOldValue = GetSingleton().GetMorphThin();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetMorphThin(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetMorphThin(mOldValue);
			}
		}

		private class FatStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public FatStep(float value)
			{
				mNewValue = value;
				mOldValue = GetSingleton().GetMorphFat();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetMorphFat(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetMorphFat(mOldValue);
			}
		}

		private class ThinFatStep : Operation.Step
		{
			private float mNewThinValue;

			private float mOldThinValue;

			private float mNewFatValue;

			private float mOldFatValue;

			private bool mFirstTime;

			public ThinFatStep(float thin, float fat)
			{
				mNewThinValue = thin;
				mNewFatValue = fat;
				mFirstTime = true;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldThinValue = GetSingleton().GetMorphThin();
					mOldFatValue = GetSingleton().GetMorphFat();
					mFirstTime = false;
				}
				GetSingleton().ExecuteSetMorphThin(mNewThinValue);
				GetSingleton().ExecuteSetMorphFat(mNewFatValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetMorphThin(mOldThinValue);
				GetSingleton().ExecuteSetMorphFat(mOldFatValue);
			}
		}

		private class FitStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public FitStep(float value)
			{
				mNewValue = value;
				mOldValue = GetSingleton().GetMorphFit();
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetMorphFit(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetMorphFit(mOldValue);
			}
		}

		private class TriggerCompoundBlendUpdateStep : Operation.Step
		{
			public override void Undo()
			{
				GetSingleton().TriggerCompoundBlendChange();
			}

			public override void Apply()
			{
				GetSingleton().TriggerCompoundBlendChange();
			}
		}

		private class SetFurMapStep : Operation.Step
		{
			private ResourceKey mNewValue;

			private ResourceKey mOldValue;

			public SetFurMapStep(ResourceKey value, ResourceKey oldValue)
			{
				mNewValue = value;
				mOldValue = oldValue;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetFurMap(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetFurMap(mOldValue);
			}
		}

		private class SetNumCurlsStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public SetNumCurlsStep(float value, float oldValue)
			{
				mNewValue = value;
				mOldValue = oldValue;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetNumCurls(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetNumCurls(mOldValue);
			}
		}

		private class SetCurlSizeStep : Operation.Step
		{
			private float mNewValue;

			private float mOldValue;

			public SetCurlSizeStep(float value, float oldValue)
			{
				mNewValue = value;
				mOldValue = oldValue;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetCurlSize(mNewValue);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetCurlSize(mOldValue);
			}
		}

		private class SetBlendAmountsStep : Operation.Step
		{
			private Dictionary<FacialBlend, float> mBlends;

			private Dictionary<FacialBlend, float> mOldBlends;

			public SetBlendAmountsStep(Dictionary<FacialBlend, float> blends, Dictionary<FacialBlend, float> oldBlends)
			{
				mBlends = blends;
				mOldBlends = oldBlends;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				foreach (KeyValuePair<FacialBlend, float> mBlend in mBlends)
				{
					GetSingleton().ExecuteSetBlendAmount(mBlend.Key, mBlend.Value);
				}
				if (singleton.OnFacialBlendApplied != null)
				{
					singleton.OnFacialBlendApplied();
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				foreach (KeyValuePair<FacialBlend, float> mOldBlend in mOldBlends)
				{
					GetSingleton().ExecuteSetBlendAmount(mOldBlend.Key, mOldBlend.Value);
				}
				if (singleton.OnFacialBlendApplied != null)
				{
					singleton.OnFacialBlendApplied();
				}
			}
		}

		private class ReplacePresetEntryForPartStep : Operation.Step
		{
			private CASPart mPart;

			private KeyValuePair<string, Dictionary<string, Complate>> mNewPreset;

			private string mOldPreset;

			public override void Undo()
			{
				GetSingleton().ExecuteApplyPresetStringToPart(mPart, mOldPreset);
			}

			public override void Apply()
			{
				GetSingleton().ExecuteApplyPresetEntryToPart(mPart, mNewPreset);
			}

			public ReplacePresetEntryForPartStep(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset, string oldPreset)
			{
				mPart = part;
				mNewPreset = preset;
				mOldPreset = oldPreset;
			}

			public void SetPreset(KeyValuePair<string, Dictionary<string, Complate>> preset)
			{
				mNewPreset = preset;
			}
		}

		private class ReplacePresetStringForPartStep : Operation.Step
		{
			private CASPart mPart;

			private string mNewPreset;

			private string mOldPreset;

			public override void Undo()
			{
				GetSingleton().ExecuteApplyPresetStringToPart(mPart, mOldPreset);
			}

			public override void Apply()
			{
				GetSingleton().ExecuteApplyPresetStringToPart(mPart, mNewPreset);
			}

			public ReplacePresetStringForPartStep(CASPart part, string preset, string oldPreset)
			{
				mPart = part;
				mNewPreset = preset;
				mOldPreset = oldPreset;
			}

			public void SetPreset(string preset)
			{
				mNewPreset = preset;
			}
		}

		private class ApplyPresetStringToPartStep : Operation.Step
		{
			private CASPart mPart;

			private string mNewPreset;

			private string mOldPreset;

			private bool mFirstTime;

			public override void Undo()
			{
				if (!string.IsNullOrEmpty(mNewPreset))
				{
					GetSingleton().ExecuteApplyPresetStringToPart(mPart, mOldPreset);
				}
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldPreset = GetSingleton().mBuilder.GetDesignPresetString(mPart);
				}
				GetSingleton().ExecuteApplyPresetStringToPart(mPart, mNewPreset);
			}

			public ApplyPresetStringToPartStep(CASPart part, string preset)
			{
				mPart = part;
				mNewPreset = preset;
				mFirstTime = true;
			}
		}

		private class HueShiftPeltStep : Operation.Step
		{
			private CASPart mBasePart;

			private Vector3 mTargetHSV;

			private Vector3 mInitialHSVShift;

			private Dictionary<ResourceKey, Vector3[]> mSourceHSVs;

			public override void Undo()
			{
				GetSingleton().ExecuteApplyHueShiftPelt(mSourceHSVs, mBasePart, mInitialHSVShift);
			}

			public override void Apply()
			{
				GetSingleton().ExecuteApplyHueShiftPelt(mSourceHSVs, mBasePart, mTargetHSV);
			}

			public HueShiftPeltStep(Vector3 targetHSV, CASPart basePart, Dictionary<ResourceKey, Vector3[]> sourceHSVs, Vector3 initialHSVShift)
			{
				mTargetHSV = targetHSV;
				mSourceHSVs = sourceHSVs;
				mInitialHSVShift = initialHSVShift;
				mBasePart = basePart;
			}
		}

		private class SetPeltLayersOpacityStep : Operation.Step
		{
			private CASPart mPart;

			private Dictionary<CASPart, float> mLinkedPartOpacities;

			private float mOldOpacity;

			private float mNewOpacity;

			public override void Undo()
			{
				SetPartOpacity(mPart, mOldOpacity);
				if (mLinkedPartOpacities == null)
				{
					return;
				}
				foreach (KeyValuePair<CASPart, float> mLinkedPartOpacity in mLinkedPartOpacities)
				{
					SetPartOpacity(mLinkedPartOpacity.Key, mLinkedPartOpacity.Value);
				}
			}

			public override void Apply()
			{
				SetPartOpacity(mPart, mNewOpacity);
				if (mLinkedPartOpacities == null)
				{
					return;
				}
				float num = mNewOpacity - mOldOpacity;
				foreach (KeyValuePair<CASPart, float> mLinkedPartOpacity in mLinkedPartOpacities)
				{
					SetPartOpacity(mLinkedPartOpacity.Key, mLinkedPartOpacity.Value + num);
				}
			}

			public SetPeltLayersOpacityStep(CASPart part, Dictionary<CASPart, float> linkedPartOpacities, float oldOpacity, float newOpacity)
			{
				mPart = part;
				mLinkedPartOpacities = linkedPartOpacities;
				mOldOpacity = oldOpacity;
				mNewOpacity = newOpacity;
			}

			private void SetPartOpacity(CASPart part, float opacity)
			{
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
				Complate value = null;
				if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					Complate.Variable variable = value.FindVariable("Opacity");
					if (variable != null)
					{
						variable.Value = opacity.ToString();
						value.Process();
						string presetString = CompositorUtil.GetPresetString(patternsFromCASPart);
						GetSingleton().ExecuteApplyPresetStringToPart(part, presetString);
					}
				}
			}
		}

		private class SetPeltLayersRotationStep : Operation.Step
		{
			private CASPart mPart;

			private Dictionary<CASPart, Vector3> mLinkedPartRotations;

			private Vector3 mOldRotation;

			private float mNewRotation;

			private Vector2 mCenterPoint;

			public override void Undo()
			{
				SetPartRotation(mPart, mOldRotation, 0f);
				if (mLinkedPartRotations == null)
				{
					return;
				}
				foreach (KeyValuePair<CASPart, Vector3> mLinkedPartRotation in mLinkedPartRotations)
				{
					SetPartRotation(mLinkedPartRotation.Key, mLinkedPartRotation.Value, 0f);
				}
			}

			public override void Apply()
			{
				float delta = mNewRotation - mOldRotation.z;
				SetPartRotation(mPart, mOldRotation, delta);
				if (mLinkedPartRotations == null)
				{
					return;
				}
				foreach (KeyValuePair<CASPart, Vector3> mLinkedPartRotation in mLinkedPartRotations)
				{
					SetPartRotation(mLinkedPartRotation.Key, mLinkedPartRotation.Value, delta);
				}
			}

			public SetPeltLayersRotationStep(CASPart part, Dictionary<CASPart, Vector3> linkedPartRotations, Vector2 centerPoint, Vector3 oldRotation, float newRotation)
			{
				mPart = part;
				mLinkedPartRotations = linkedPartRotations;
				mOldRotation = oldRotation;
				mNewRotation = newRotation;
				mCenterPoint = centerPoint;
			}

			private void SetPartRotation(CASPart part, Vector3 initRotationInfo, float delta)
			{
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
				Complate value = null;
				if (!patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					return;
				}
				Complate.Variable variable = value.FindVariable("Rotation");
				if (variable != null)
				{
					float num = initRotationInfo.z + delta;
					if (num >= 360f)
					{
						num -= 360f;
					}
					if (num < 0f)
					{
						num += 360f;
					}
					variable.Value = MakeRenderSafeFloatString(num);
					variable = value.FindVariable("Translation");
					if (variable != null)
					{
						Vector2 point = new Vector2(initRotationInfo.x, initRotationInfo.y);
						point = RotatePoint(point, mCenterPoint, (double)(delta / 360f) * 2.0 * Math.PI);
						variable.Value = MakeRenderSafeFloatString(point.x) + "," + MakeRenderSafeFloatString(point.y);
						value.Process();
						string presetString = CompositorUtil.GetPresetString(patternsFromCASPart);
						GetSingleton().ExecuteApplyPresetStringToPart(part, presetString);
					}
				}
			}
		}

		private class SetPeltLayersTranslationScaleStep : Operation.Step
		{
			private SetPeltLayersTranslationScaleOperation.TranslationScaleInfo mMainTranslation;

			private List<SetPeltLayersTranslationScaleOperation.TranslationScaleInfo> mTranslationScaleInfos;

			private float mScaleScaleX;

			private float mScaleScaleY;

			private Vector2 mNewCenterPoint;

			private Vector2 mOldCenterPoint;

			private float mRotation;

			public override void Undo()
			{
				DoTranslationScale(mMainTranslation, 1f, 1f, mOldCenterPoint);
				if (mTranslationScaleInfos == null)
				{
					return;
				}
				foreach (SetPeltLayersTranslationScaleOperation.TranslationScaleInfo mTranslationScaleInfo in mTranslationScaleInfos)
				{
					DoTranslationScale(mTranslationScaleInfo, 1f, 1f, mOldCenterPoint);
				}
			}

			public override void Apply()
			{
				DoTranslationScale(mMainTranslation, mScaleScaleX, mScaleScaleY, mNewCenterPoint);
				if (mTranslationScaleInfos == null)
				{
					return;
				}
				foreach (SetPeltLayersTranslationScaleOperation.TranslationScaleInfo mTranslationScaleInfo in mTranslationScaleInfos)
				{
					DoTranslationScale(mTranslationScaleInfo, mScaleScaleX, mScaleScaleY, mNewCenterPoint);
				}
			}

			public SetPeltLayersTranslationScaleStep(SetPeltLayersTranslationScaleOperation.TranslationScaleInfo mainTranslationInfo, List<SetPeltLayersTranslationScaleOperation.TranslationScaleInfo> TranslationScaleInfos, float scaleScaleX, float scaleScaleY, Vector2 newCenterPoint, Vector2 oldCenterPoint, float rotation)
			{
				mMainTranslation = mainTranslationInfo;
				mTranslationScaleInfos = TranslationScaleInfos;
				mScaleScaleX = scaleScaleX;
				mScaleScaleY = scaleScaleY;
				mNewCenterPoint = newCenterPoint;
				mOldCenterPoint = oldCenterPoint;
				mRotation = rotation;
			}

			private void DoTranslationScale(SetPeltLayersTranslationScaleOperation.TranslationScaleInfo info, float scaleScaleX, float scaleScaleY, Vector2 centerPoint)
			{
				KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(info.Part);
				Complate value = null;
				if (!patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
				{
					return;
				}
				Complate.Variable variable = value.FindVariable("Rotation");
				if (variable != null)
				{
					float.Parse(variable.Value);
				}
				variable = value.FindVariable("ScaleX");
				if (variable == null)
				{
					return;
				}
				float number = info.ScaleX * scaleScaleX;
				variable.Value = MakeRenderSafeFloatString(number);
				variable = value.FindVariable("ScaleY");
				if (variable != null)
				{
					number = info.ScaleY * scaleScaleY;
					variable.Value = MakeRenderSafeFloatString(number);
					variable = value.FindVariable("Translation");
					if (variable != null)
					{
						double num = MathUtils.Degree2Radian(mRotation);
						Vector2 vector = RotatePoint(info.Position, mOldCenterPoint, 0.0 - num);
						float num2 = vector.x - mOldCenterPoint.x;
						float num3 = vector.y - mOldCenterPoint.y;
						float x = num2 * scaleScaleX + centerPoint.x;
						float y = num3 * scaleScaleY + centerPoint.y;
						vector = new Vector2(x, y);
						vector = RotatePoint(vector, centerPoint, num);
						variable.Value = MakeRenderSafeFloatString(vector.x) + "," + MakeRenderSafeFloatString(vector.y);
						value.Process();
						string presetString = CompositorUtil.GetPresetString(patternsFromCASPart);
						GetSingleton().ExecuteApplyPresetStringToPart(info.Part, presetString);
					}
				}
			}
		}

		private class SetGenderStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mNewOutfit;

			private SimOutfit mOldOutfit;

			private CASAgeGenderFlags mOldGender;

			private CASAgeGenderFlags mNewGender;

			public SetGenderStep(CASAgeGenderFlags newGender)
			{
				mNewGender = newGender;
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetGender(mOldGender);
				singleton.ExecuteSetOutfit(mOldOutfit);
				singleton.UpdateCurrentSim(false);
				if (singleton.OnSimAgeGenderChanged != null)
				{
					singleton.OnSimAgeGenderChanged(singleton.Age, mOldGender);
				}
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = GetSingleton().GetCurrentOutfit();
					mOldGender = GetSingleton().Gender;
					SimBuilder mBuilder = GetSingleton().mBuilder;
					OutfitUtils.PreserveUniform(singleton.mBuilder, sDefaultPreserveComponents, singleton.mCurrentOutfitCategory, mOldGender, singleton.Age, singleton.Species);
					singleton.ExecuteSetGender(mNewGender);
					ArrayList arrayList = new ArrayList(new BodyTypes[15]
					{
						BodyTypes.FirstFace,
						BodyTypes.EyeShadow,
						BodyTypes.EyeLiner,
						BodyTypes.Blush,
						BodyTypes.CostumeMakeup,
						BodyTypes.Eyebrows,
						BodyTypes.Mascara,
						BodyTypes.BodyHairUpperChest,
						BodyTypes.BodyHairStomach,
						BodyTypes.BodyHairLowerBack,
						BodyTypes.BodyHairUpperBack,
						BodyTypes.BodyHairFullBack,
						BodyTypes.BodyHairForearms,
						BodyTypes.BodyHairCalves,
						BodyTypes.BodyHairFeet
					});
					foreach (BodyTypes item in arrayList)
					{
						mBuilder.RemoveParts(item);
					}
					OutfitUtils.ApplyPreservedUniform(singleton.mBuilder, singleton.mCurrentSimData, singleton.mCurrentOutfitCategory, mNewGender, singleton.Age, singleton.Species);
					if (singleton.CASMode == CASMode.CreateABot)
					{
						GetSingleton().MakeGenderAppropriate(GetSingleton().mCurrentSimData, OutfitCategories.Supernatural);
					}
					else
					{
						GetSingleton().MakeGenderAppropriate(GetSingleton().mCurrentSimData);
					}
					mNewOutfit = GetSingleton().GetCurrentOutfit();
					mBuilder.Clear(false);
					OutfitUtils.SetOutfit(mBuilder, mNewOutfit, singleton.mCurrentSimData);
				}
				else
				{
					singleton.ExecuteSetGender(mNewGender);
					singleton.ExecuteSetOutfit(mNewOutfit);
				}
				singleton.UpdateCurrentSim(false);
				if (singleton.OnSimAgeGenderChanged != null)
				{
					singleton.OnSimAgeGenderChanged(singleton.Age, mNewGender);
				}
			}
		}

		private class SetWerewolfAge : Operation.Step
		{
			private SimDescriptionCore mSimDescCore;

			private SimBuilder mSimBuilder;

			private SimOutfit mOldTransformedOutfit;

			private bool mFirstTime = true;

			private CASAgeGenderFlags mNewAge;

			public SetWerewolfAge(CASAgeGenderFlags newAge)
			{
				mNewAge = newAge;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldTransformedOutfit = singleton.mCurrentSimData.GetOutfit(OutfitCategories.Supernatural, 0);
				}
				if (mOldTransformedOutfit != null)
				{
					mSimBuilder = new SimBuilder();
					mSimDescCore = new SimDescriptionCore(singleton.mCurrentSimData);
					CachedWerewolfData data = new CachedWerewolfData();
					singleton.CacheWerewolfData(ref data, singleton.mCurrentSimData);
					AgeChangeWerewolfOutfit(mOldTransformedOutfit);
					singleton.RestoreCachedWerewolfData(data, ref singleton.mCurrentSimData);
					mSimBuilder.Dispose();
					mSimDescCore = null;
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.mCurrentSimData.RemoveOutfit(OutfitCategories.Supernatural, 0, true);
				singleton.mCurrentSimData.AddOutfit(mOldTransformedOutfit, OutfitCategories.Supernatural, 0);
			}

			private void AgeChangeWerewolfOutfit(SimOutfit sourceOutfit)
			{
				try
				{
					Dictionary<BodyTypes, ColorInfo> colorInfos = OutfitUtils.ExtractPatterns(sourceOutfit);
					mSimDescCore.InitHairColors(sourceOutfit);
					OutfitUtils.SetOutfit(mSimBuilder, sourceOutfit, mSimDescCore);
					mSimBuilder.Age = mNewAge;
					ResourceKey requiredNakedHairKey = ResourceKey.kInvalidResourceKey;
					List<CASPart> wornParts = mSimBuilder.GetWornParts(BodyTypes.Hair);
					if (wornParts.Count != 0)
					{
						requiredNakedHairKey = OutfitUtils.GetNakedKey(wornParts[0]);
					}
					CASLogic singleton = GetSingleton();
					CASAgeGenderFlags cASAgeGenderFlags = sourceOutfit.AgeGenderSpecies & CASAgeGenderFlags.AgeMask;
					OutfitUtils.PreserveUniform(mSimBuilder, sWerewolfPreserveComponents, OutfitCategories.Supernatural, singleton.Gender, cASAgeGenderFlags, singleton.Species);
					OutfitUtils.MakeAgeAppropriate(mSimBuilder, singleton.OutfitCategory, requiredNakedHairKey, mSimDescCore);
					List<CASPart> wornParts2 = mSimBuilder.GetWornParts(BodyTypes.Hair);
					OutfitUtils.ApplyPreservedUniformSpecific(mSimBuilder, mSimDescCore, OutfitCategories.Supernatural, singleton.Gender, mNewAge, singleton.Species);
					if (wornParts2.Count != 0)
					{
						List<CASPart> wornParts3 = mSimBuilder.GetWornParts(BodyTypes.Hair);
						if (wornParts3.Count != 0)
						{
							bool flag = cASAgeGenderFlags < mSimBuilder.Age;
							CASPart descendant = (flag ? wornParts3[0] : wornParts2[0]);
							CASPart ancestor = (flag ? wornParts2[0] : wornParts3[0]);
							if (!OutfitUtils.IsAncestorPart(ancestor, descendant))
							{
								mSimBuilder.RemovePart(wornParts3[0]);
								mSimBuilder.AddPart(wornParts2[0]);
							}
						}
					}
					OutfitUtils.InjectPatterns(mSimBuilder, colorInfos);
					singleton.StoreWerewolfOutfitToSupernaturalData(mSimBuilder);
					singleton.SynchronizeSimAndBuilderHairColorToOutfit(singleton.GetCurrentOutfit());
				}
				catch (Exception)
				{
				}
			}
		}

		private class SetAgeStep : Operation.Step
		{
			private bool mFirstTime = true;

			private CASAgeGenderFlags mNewAge;

			private CASAgeGenderFlags mOldAge;

			private SimOutfit mNewOutfit;

			private SimOutfit mOldOutfit;

			private List<Trait> mOldTraits;

			private List<ITraitEntryInfo> mRemovedTraits;

			private int mNumInvalidTraits;

			private int mTraitsOverLimit;

			public SetAgeStep(CASAgeGenderFlags newAge)
			{
				mNewAge = newAge;
				ValidateTraitsForAge(newAge);
			}

			private void ValidateTraitsForAge(CASAgeGenderFlags newAge)
			{
				CASLogic singleton = GetSingleton();
				mOldTraits = singleton.GetTraits();
				mRemovedTraits = new List<ITraitEntryInfo>();
				int maxTraitsFor = singleton.GetMaxTraitsFor(newAge);
				CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(newAge | singleton.Species);
				mNumInvalidTraits = 0;
				int num = 0;
				foreach (Trait mOldTrait in mOldTraits)
				{
					if (!mOldTrait.TraitValidForAgeSpecies(cASAGSAvailabilityFlags))
					{
						mNumInvalidTraits++;
					}
					if (mOldTrait.IsVisible)
					{
						num++;
					}
				}
				mTraitsOverLimit = num - maxTraitsFor - mNumInvalidTraits;
				int num2 = 0;
				foreach (Trait mOldTrait2 in mOldTraits)
				{
					if (!((ITraitEntryInfo)mOldTrait2).TraitValidForAgeSpecies(cASAGSAvailabilityFlags))
					{
						mRemovedTraits.Add(mOldTrait2);
						continue;
					}
					Trait traitFromDictionary = TraitManager.GetTraitFromDictionary((TraitNames)((ITraitEntryInfo)mOldTrait2).TraitGuid);
					if (traitFromDictionary.IsVisible)
					{
						if (num2 >= num - mNumInvalidTraits - mTraitsOverLimit)
						{
							mRemovedTraits.Add(mOldTrait2);
						}
						num2++;
					}
				}
			}

			private void UpdateTraitManager()
			{
				SimDescription simDescription = GetSingleton().mCurrentSimData as SimDescription;
				if (simDescription != null && simDescription.TraitManager != null)
				{
					simDescription.TraitManager.SetSimDescription(simDescription);
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetAge(mOldAge);
				singleton.ExecuteSetOutfit(mOldOutfit);
				singleton.UpdateCurrentSim(false);
				UpdateTraitManager();
				if (singleton.OnSimAgeGenderChanged != null)
				{
					singleton.OnSimAgeGenderChanged(mOldAge, singleton.Gender);
				}
				List<TraitNames> list = new List<TraitNames>();
				foreach (Trait mOldTrait in mOldTraits)
				{
					list.Add((TraitNames)mOldTrait.TraitGuid);
				}
				GetSingleton().ExecuteSetTraits(list, false, true);
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					SimBuilder mBuilder = singleton.mBuilder;
					mOldAge = singleton.Age;
					mOldOutfit = singleton.GetCurrentOutfit();
					CASAgeGenderFlags species = singleton.Species;
					OutfitUtils.PreserveUniform(mBuilder, sDefaultPreserveComponents, singleton.mCurrentOutfitCategory, singleton.Gender, mOldAge, species);
					singleton.ExecuteSetAge(mNewAge);
					if (mNewAge == CASAgeGenderFlags.Elder)
					{
						MakePetElder(mBuilder);
					}
					List<CASPart> wornParts = mBuilder.GetWornParts(BodyTypes.Hair);
					OutfitUtils.ApplyPreservedUniform(mBuilder, singleton.mCurrentSimData, singleton.mCurrentOutfitCategory, singleton.Gender, mNewAge, species);
					if (wornParts.Count != 0)
					{
						List<CASPart> wornParts2 = mBuilder.GetWornParts(BodyTypes.Hair);
						if (wornParts2.Count != 0)
						{
							bool flag = mOldAge < mBuilder.Age;
							CASPart descendant = (flag ? wornParts2[0] : wornParts[0]);
							CASPart ancestor = (flag ? wornParts[0] : wornParts2[0]);
							if (!OutfitUtils.IsAncestorPart(ancestor, descendant))
							{
								mBuilder.RemovePart(wornParts2[0]);
								mBuilder.AddPart(wornParts[0]);
							}
						}
					}
					singleton.MakeAgeAppropriate();
					mNewOutfit = singleton.GetCurrentOutfit();
					mBuilder.Clear(false);
					OutfitUtils.SetOutfit(mBuilder, mNewOutfit, singleton.mCurrentSimData);
				}
				else
				{
					singleton.ExecuteSetAge(mNewAge);
					singleton.ExecuteSetOutfit(mNewOutfit);
				}
				singleton.UpdateCurrentSim(false);
				UpdateTraitManager();
				if (singleton.OnSimAgeGenderChanged != null)
				{
					singleton.OnSimAgeGenderChanged(mNewAge, singleton.Gender);
				}
				foreach (Trait mRemovedTrait in mRemovedTraits)
				{
					GetSingleton().ExecuteRemoveTrait((TraitNames)mRemovedTrait.TraitGuid);
				}
				if (mRemovedTraits.Count > 0 && singleton.TraitsValidatedOnAgeChange != null)
				{
					singleton.TraitsValidatedOnAgeChange(mRemovedTraits, mTraitsOverLimit, mNumInvalidTraits);
				}
			}
		}

		private class SetSpeciesStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mNewOutfit;

			private SimOutfit mOldOutfit;

			private CASAgeGenderFlags mOldSpecies;

			private CASAgeGenderFlags mNewSpecies;

			public SetSpeciesStep(CASAgeGenderFlags newSpecies)
			{
				mNewSpecies = newSpecies;
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetSpecies(mOldSpecies);
				singleton.ExecuteSetOutfit(mOldOutfit);
				singleton.UpdateCurrentSim(false);
				if (singleton.OnSimSpeciesChanged != null)
				{
					singleton.OnSimSpeciesChanged(mOldSpecies);
				}
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					mOldSpecies = singleton.Species;
					SimBuilder mBuilder = singleton.mBuilder;
					OutfitUtils.PreserveUniform(singleton.mBuilder, sDefaultPreserveComponents, singleton.mCurrentOutfitCategory, singleton.Gender, singleton.Age, mOldSpecies);
					singleton.ExecuteSetSpecies(mNewSpecies);
					OutfitUtils.ApplyPreservedUniform(singleton.mBuilder, singleton.mCurrentSimData, singleton.mCurrentOutfitCategory, singleton.Gender, singleton.Age, mNewSpecies);
					singleton.MakeSpeciesAppropriate(singleton.mCurrentSimData);
					mNewOutfit = singleton.GetCurrentOutfit();
				}
				else
				{
					singleton.ExecuteSetSpecies(mNewSpecies);
					singleton.ExecuteSetOutfit(mNewOutfit);
				}
				singleton.UpdateCurrentSim(false);
				if (singleton.OnSimSpeciesChanged != null)
				{
					singleton.OnSimSpeciesChanged(mNewSpecies);
				}
			}
		}

		private class AddCASPartStep : Operation.Step
		{
			private CASPart mPart;

			public override void Undo()
			{
				GetSingleton().ExecuteRemovePart(mPart);
			}

			public override void Apply()
			{
				GetSingleton().ExecuteAddPart(mPart);
			}

			public AddCASPartStep(CASPart part)
			{
				mPart = part;
			}
		}

		private class BlendChangeStep : Operation.Step
		{
			private FacialBlend mBlend;

			private float mNewAmount;

			private float mOldAmount;

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetBlendAmount(mBlend, mOldAmount);
				if (singleton.OnFacialBlendApplied != null)
				{
					singleton.OnFacialBlendApplied();
				}
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetBlendAmount(mBlend, mNewAmount);
				if (singleton.OnFacialBlendApplied != null)
				{
					singleton.OnFacialBlendApplied();
				}
			}

			public BlendChangeStep(FacialBlend facialBlend, float newAmount, float oldAmount)
			{
				mBlend = facialBlend;
				mNewAmount = newAmount;
				mOldAmount = oldAmount;
			}
		}

		private class RemoveCASPartStep : Operation.Step
		{
			private bool mFirstTime = true;

			private CASPart mPart;

			private string mPreset;

			public override void Undo()
			{
				GetSingleton().ExecuteAddPart(mPart);
				GetSingleton().ExecuteApplyPresetStringToPart(mPart, mPreset);
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mPreset = GetSingleton().mBuilder.GetDesignPresetString(mPart);
					mFirstTime = false;
				}
				GetSingleton().ExecuteRemovePart(mPart);
			}

			public RemoveCASPartStep(CASPart part)
			{
				mPart = part;
			}
		}

		private class RemoveCASPartsStep : Operation.Step
		{
			private bool mFirstTime = true;

			private CASPart[] mParts;

			private string[] mPresets;

			public override void Undo()
			{
				for (int i = 0; i < mParts.Length; i++)
				{
					GetSingleton().ExecuteAddPart(mParts[i]);
					GetSingleton().ExecuteApplyPresetStringToPart(mParts[i], mPresets[i]);
				}
			}

			public override void Apply()
			{
				for (int i = 0; i < mParts.Length; i++)
				{
					if (mFirstTime)
					{
						mPresets[i] = GetSingleton().mBuilder.GetDesignPresetString(mParts[i]);
					}
					GetSingleton().ExecuteRemovePart(mParts[i]);
				}
				mFirstTime = false;
			}

			public RemoveCASPartsStep(CASPart[] parts)
			{
				mParts = parts;
				mPresets = new string[mParts.Length];
			}
		}

		private class SetCategoryOperation : Operation
		{
			private OutfitCategories mCategory;

			public OutfitCategories Category
			{
				get
				{
					return mCategory;
				}
				set
				{
					mCategory = value;
				}
			}

			protected override void Initialize()
			{
				AddStep(new SetCategoryStep(mCategory));
			}

			public SetCategoryOperation(OutfitCategories category)
			{
				mCategory = category;
			}
		}

		private class SetCategoryStep : Operation.Step
		{
			private OutfitCategories mCategory;

			private OutfitCategories mOldCategory;

			private int mOldIndex;

			public SetCategoryStep(OutfitCategories category)
			{
				mCategory = category;
				mOldCategory = GetSingleton().OutfitCategory;
				mOldIndex = GetSingleton().OutfitIndex;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetCategory(mCategory);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetCategory(mOldCategory, mOldIndex);
			}
		}

		private class SetCategoryIndexStep : Operation.Step
		{
			private OutfitCategories mCategory;

			private OutfitCategories mOldCategory;

			private int mIndex;

			private int mOldIndex;

			public SetCategoryIndexStep(OutfitCategories category, int index)
			{
				mIndex = index;
				mCategory = category;
				mOldCategory = GetSingleton().OutfitCategory;
				mOldIndex = GetSingleton().OutfitIndex;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetCategory(mCategory, mIndex);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetCategory(mOldCategory, mOldIndex);
			}
		}

		private class SetOutfitIndexOperation : Operation
		{
			private int mIndex;

			protected override void Initialize()
			{
				AddStep(new SetOutfitIndexStep(mIndex));
			}

			public SetOutfitIndexOperation(int index)
			{
				mIndex = index;
			}
		}

		private class SetOutfitIndexStep : Operation.Step
		{
			private int mIndex;

			private int mOldIndex;

			public SetOutfitIndexStep(int index)
			{
				mIndex = index;
				mOldIndex = GetSingleton().OutfitIndex;
			}

			public override void Apply()
			{
				GetSingleton().ExecuteSetOutfitIndex(mIndex);
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfitIndex(mOldIndex);
			}
		}

		private class RemoveOutfitOperation : Operation
		{
			private int mIndex;

			private OutfitCategories mCategory;

			protected override void Initialize()
			{
				AddStep(new RemoveOutfitStep(mCategory, mIndex));
			}

			public RemoveOutfitOperation(OutfitCategories category, int index, bool undoable)
			{
				mIndex = index;
				mCategory = category;
				mUndoable = undoable;
			}
		}

		private class RemoveOutfitStep : Operation.Step
		{
			private int mIndex;

			private int mOldIndex;

			private SimOutfit mOldOutfit;

			private bool mFirstTime = true;

			private OutfitCategories mCategory;

			public RemoveOutfitStep(OutfitCategories category, int index)
			{
				mIndex = index;
				mCategory = category;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					mOldIndex = singleton.OutfitIndex;
				}
				int num = mOldIndex;
				if (mCategory == singleton.OutfitCategory && mIndex <= mOldIndex)
				{
					num = mOldIndex - 1;
					singleton.ExecuteSetOutfitIndex(num);
				}
				SimDescriptionCore simDescriptionCore = singleton.CurrentSimDescription as SimDescriptionCore;
				if (simDescriptionCore != null)
				{
					simDescriptionCore.RemoveOutfit(mCategory, mIndex, false);
					singleton.CallRemoveOutfitEvent();
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				SimDescriptionCore simDescriptionCore = singleton.CurrentSimDescription as SimDescriptionCore;
				if (simDescriptionCore != null)
				{
					simDescriptionCore.AddOutfit(mOldOutfit, mCategory, mIndex);
				}
				singleton.ExecuteSetOutfitIndex(mOldIndex);
			}
		}

		private class AddSelectOutfitOperation : Operation
		{
			private OutfitCategories mCategory;

			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				AddStep(new AddOutfitStep(mCategory));
				AddStep(new SetOutfitIndexStep(singleton.GetOutfits(mCategory).Count));
			}

			public AddSelectOutfitOperation(OutfitCategories category)
			{
				mCategory = category;
			}
		}

		private class AddOutfitStep : Operation.Step
		{
			private int mIndex;

			private OutfitCategories mCategory;

			public AddOutfitStep(OutfitCategories category)
			{
				mCategory = category;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				singleton.AddOutfit(mCategory);
				mIndex = singleton.GetOutfits(mCategory).Count - 1;
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.RemoveOutfit(mCategory, mIndex);
			}
		}

		private class SaveUniformOperation : Operation
		{
			private ulong mComponents;

			private string mTitle;

			protected override void Initialize()
			{
				AddStep(new SaveUniformStep(mTitle, mComponents));
			}

			public SaveUniformOperation(string title, ulong components)
			{
				mComponents = components;
				mTitle = title;
			}
		}

		private class SaveUniformStep : Operation.Step
		{
			private string mTitle;

			private ulong mComponents;

			private bool mFirstTime = true;

			public SaveUniformStep(string title, ulong components)
			{
				mTitle = title;
				mComponents = components;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					GetSingleton().SaveOutfit(mTitle, mComponents);
				}
			}

			public override void Undo()
			{
			}
		}

		private class DeleteUserUniformOperation : Operation
		{
			private ResourceKey mKey;

			protected override void Initialize()
			{
				AddStep(new DeleteUserUniformStep(mKey));
			}

			public DeleteUserUniformOperation(ResourceKey key)
			{
				mKey = key;
				mUndoable = false;
			}
		}

		private class DeleteUserUniformStep : Operation.Step
		{
			private ResourceKey mKey;

			private bool mFirstTime = true;

			public DeleteUserUniformStep(ResourceKey key)
			{
				mKey = key;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					GetSingleton().DeleteUserOutfit(mKey);
				}
			}

			public override void Undo()
			{
			}
		}

		private class SaveUserUniformOperation : Operation
		{
			private ulong mComponents;

			protected override void Initialize()
			{
				AddStep(new SaveUserUniformStep(mComponents));
			}

			public SaveUserUniformOperation(ulong components)
			{
				mComponents = components;
				mUndoable = false;
			}
		}

		private class SaveUserUniformStep : Operation.Step
		{
			private ulong mComponents;

			private bool mFirstTime = true;

			public SaveUserUniformStep(ulong components)
			{
				mComponents = components;
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mFirstTime = false;
					GetSingleton().SaveUserOutfit(mComponents);
				}
			}

			public override void Undo()
			{
			}
		}

		private class RandomizeSimOperation : Operation
		{
			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				AddStep(new RandomizeSimStep());
				List<object> hairColorPresets = singleton.GetHairColorPresets();
				int count = hairColorPresets.Count;
				bool flag = RandomUtil.GetFloat(1f) <= kRandomUseHairForBeard;
				bool flag2 = flag || RandomUtil.GetFloat(1f) <= kRandomEyeBrowMatchesHair;
				if (count <= 0)
				{
					return;
				}
				int index = RandomUtil.GetInt(count - 1);
				Color[] array = ColorInfo.FromResourceKey((ResourceKey)hairColorPresets[index]).Colors;
				if (singleton.Age == CASAgeGenderFlags.Elder)
				{
					if (RandomUtil.GetFloat(1f) <= kRandomElderGrayHair)
					{
						array = Genetics.GetRandomElderHairColor();
					}
				}
				else
				{
					while (array[0].Red >= 175 && Math.Abs(array[0].Red - array[0].Green) <= 2 && Math.Abs(array[0].Red - array[0].Blue) <= 2)
					{
						index = RandomUtil.GetInt(count - 1);
						array = ColorInfo.FromResourceKey((ResourceKey)hairColorPresets[index]).Colors;
					}
				}
				Color[] array2 = (flag ? ColorInfo.FromResourceKey((ResourceKey)hairColorPresets[index]).Colors : ColorInfo.FromResourceKey((ResourceKey)hairColorPresets[RandomUtil.GetInt(count - 1)]).Colors);
				Color[] array3 = (flag2 ? array : array2);
				AddStep(new SetAllHairColorStep(BodyTypes.Hair, array, flag2, array[2], true, true));
				AddStep(new SetAllHairColorStep(BodyTypes.Beard, array2, !flag2, array2[2], singleton.mCurrentSimData.BeardUsesHairColor, flag));
				AddStep(new SetAllHairColorStep(BodyTypes.Eyebrows, array3, false, array3[2], true, true));
				AddStep(new SetEyebrowsUseHairColorStep(flag2));
				Random random = new Random();
				Array installedFavoriteFoodList = CASCharacter.GetInstalledFavoriteFoodList();
				FavoriteFoodType food = (FavoriteFoodType)installedFavoriteFoodList.GetValue(random.Next(1, installedFavoriteFoodList.Length));
				if (singleton.IsVegetarian())
				{
					IRecipe recipe = singleton.GetRecipe(food);
					while (!recipe.IsVegetarian && !recipe.HasVegetarianAlternative)
					{
						food = (FavoriteFoodType)installedFavoriteFoodList.GetValue(random.Next(1, installedFavoriteFoodList.Length));
						recipe = singleton.GetRecipe(food);
					}
				}
				AddStep(new SetFavoriteFoodStep(food));
				Array installedFavoriteMusicList = CASCharacter.GetInstalledFavoriteMusicList();
				FavoriteMusicType favoriteMusicType = FavoriteMusicType.Custom;
				do
				{
					favoriteMusicType = (FavoriteMusicType)installedFavoriteMusicList.GetValue(random.Next(1, installedFavoriteMusicList.Length));
				}
				while (favoriteMusicType == FavoriteMusicType.Custom);
				AddStep(new SetFavoriteMusicStep(favoriteMusicType));
				AddStep(new SetFavoriteColorStep(CASCharacter.kColors[random.Next(0, CASCharacter.kColors.Length)].mColor));
				AddStep(new SetSignStep((Zodiac)random.Next(0, 12)));
				VoiceVariationType voiceVariation = singleton.VoiceVariation;
				singleton.VoiceVariation = (VoiceVariationType)random.Next(0, CASCharacter.GetNumVoiceTypes(singleton.Age));
				AddStep(new SetVoiceVariationStep(voiceVariation));
				float voicePitchModifier = singleton.VoicePitchModifier;
				singleton.VoicePitchModifier = RandomUtil.GetFloat(1f);
				AddStep(new SetPitchStep(voicePitchModifier));
			}
		}

		private class RandomizePetOperation : Operation
		{
			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				if (singleton.Species == CASAgeGenderFlags.Dog && RandomUtil.CoinFlip())
				{
					AddStep(new SetSpeciesStep(CASAgeGenderFlags.LittleDog));
				}
				else if (singleton.Species == CASAgeGenderFlags.LittleDog && RandomUtil.CoinFlip())
				{
					AddStep(new SetSpeciesStep(CASAgeGenderFlags.Dog));
				}
				AddStep(new RandomizePetStep());
				float voicePitchModifier = singleton.VoicePitchModifier;
				singleton.VoicePitchModifier = RandomUtil.GetFloat(1f);
				AddStep(new SetPitchStep(voicePitchModifier));
			}
		}

		private class RandomizeRobotOperation : Operation
		{
			protected override void Initialize()
			{
				CASLogic singleton = GetSingleton();
				AddStep(new RandomizeRobotStep());
				Random random = new Random();
				VoiceVariationType voiceVariation = singleton.VoiceVariation;
				singleton.VoiceVariation = (VoiceVariationType)random.Next(0, CASCharacter.GetNumVoiceTypes(singleton.Age));
				AddStep(new SetVoiceVariationStep(voiceVariation));
				float voicePitchModifier = singleton.VoicePitchModifier;
				singleton.VoicePitchModifier = RandomUtil.GetFloat(1f);
				AddStep(new SetPitchStep(voicePitchModifier));
			}
		}

		private class RandomizeFaceOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new RandomizeFaceStep());
			}
		}

		private class RandomizeFaceStep : Operation.Step
		{
			private List<BlendAmount> mOldBlends;

			private List<BlendAmount> mNewBlends;

			private string mOldEyeColorPreset;

			private string mNewEyeColorPreset;

			private CASPart mEyePart;

			public RandomizeFaceStep()
			{
				mNewBlends = GetSingleton().GetRandomBlendAmounts();
				mOldBlends = new List<BlendAmount>();
				Hashtable facialBlends = GetSingleton().mBuilder.GetFacialBlends();
				foreach (DictionaryEntry item in facialBlends)
				{
					FacialBlend facialBlend = new FacialBlend((ResourceKey)item.Key);
					mOldBlends.Add(new BlendAmount(facialBlend, (float)item.Value));
					if (facialBlend.IsBodyBlend())
					{
						mNewBlends.Add(new BlendAmount(facialBlend, (float)item.Value));
					}
				}
				List<CASPart> wornParts = GetSingleton().GetWornParts(BodyTypes.EyeColor);
				mEyePart = wornParts[0];
				uint num = CASUtils.PartDataNumPresets(mEyePart.Key);
				mNewEyeColorPreset = CASUtils.PartDataGetPreset(mEyePart.Key, (uint)RandomUtil.GetInt((int)(num - 1)));
				mOldEyeColorPreset = GetSingleton().mBuilder.GetDesignPresetString(mEyePart);
			}

			public override void Apply()
			{
				GetSingleton().mBuilder.ClearBlends();
				GetSingleton().ClearCurrentCompoundBlend();
				foreach (BlendAmount mNewBlend in mNewBlends)
				{
					GetSingleton().mBuilder.SetFacialBlend(mNewBlend.blend.GetKey(), mNewBlend.amount);
				}
				OutfitUtils.ApplyPresetStringToPart(GetSingleton().mBuilder, mEyePart, mNewEyeColorPreset);
				CASLogic singleton = GetSingleton();
				if (singleton.OnSimFaceRandomized != null)
				{
					singleton.OnSimFaceRandomized();
				}
				singleton.mbRandomizeDirty = true;
			}

			public override void Undo()
			{
				GetSingleton().mBuilder.ClearBlends();
				GetSingleton().ClearCurrentCompoundBlend();
				foreach (BlendAmount mOldBlend in mOldBlends)
				{
					GetSingleton().mBuilder.SetFacialBlend(mOldBlend.blend.GetKey(), mOldBlend.amount);
				}
				OutfitUtils.ApplyPresetStringToPart(GetSingleton().mBuilder, mEyePart, mOldEyeColorPreset);
				CASLogic singleton = GetSingleton();
				if (singleton.OnSimFaceRandomized != null)
				{
					singleton.OnSimFaceRandomized();
				}
			}
		}

		private class RandomizeSimStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			private List<TraitNames> mOldTraits;

			private List<TraitNames> mNewTraits;

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					mOldTraits = new List<TraitNames>();
					List<Trait> traits = singleton.GetTraits();
					foreach (Trait item in traits)
					{
						mOldTraits.Add((TraitNames)item.TraitGuid);
					}
					mNewTraits = singleton.GetRandomTraits();
					singleton.ExecuteSetTraits(mNewTraits, false, true);
					singleton.RandomizeOutfit();
					mNewOutfit = singleton.GetCurrentOutfit();
				}
				else
				{
					singleton.ExecuteSetOutfit(mNewOutfit);
					singleton.ExecuteSetTraits(mNewTraits, false, true);
				}
				if (singleton.OnSimRandomized != null)
				{
					singleton.OnSimRandomized();
				}
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfit(mOldOutfit);
				GetSingleton().ExecuteSetTraits(mOldTraits, false, true);
				if (GetSingleton().OnSimRandomized != null)
				{
					GetSingleton().OnSimRandomized();
				}
			}
		}

		private class RandomizePetStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			private List<TraitNames> mOldTraits;

			private List<TraitNames> mNewTraits;

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					mOldTraits = new List<TraitNames>();
					List<Trait> traits = singleton.GetTraits();
					foreach (Trait item in traits)
					{
						mOldTraits.Add((TraitNames)item.TraitGuid);
					}
					mNewTraits = singleton.GetRandomTraits();
					singleton.ExecuteSetTraits(mNewTraits, false, true);
					singleton.RandomizePet();
					SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
					HorseManager horseManager = null;
					if (simDescription != null)
					{
						horseManager = simDescription.PetManager as HorseManager;
						if (horseManager != null)
						{
							horseManager.ActiveManeHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetMane, ref horseManager.GeneticManeKey);
							horseManager.ActiveHoofHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetHooves, ref horseManager.GeneticHoofKey);
							horseManager.ActiveTailHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetTail, ref horseManager.GeneticTailKey);
							horseManager.ActiveUnicornBeardHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetBeard);
						}
					}
					mNewOutfit = singleton.GetCurrentOutfit();
				}
				else
				{
					singleton.ExecuteSetOutfit(mNewOutfit);
					singleton.ExecuteSetTraits(mNewTraits, false, true);
					SimDescription simDescription2 = singleton.CurrentSimDescription as SimDescription;
					HorseManager horseManager2 = null;
					if (simDescription2 != null)
					{
						horseManager2 = simDescription2.PetManager as HorseManager;
						if (horseManager2 != null)
						{
							horseManager2.ActiveManeHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetMane, ref horseManager2.GeneticManeKey);
							horseManager2.ActiveHoofHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetHooves, ref horseManager2.GeneticHoofKey);
							horseManager2.ActiveTailHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetTail, ref horseManager2.GeneticTailKey);
							horseManager2.ActiveUnicornBeardHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetBeard);
						}
					}
				}
				if (singleton.OnSimRandomized != null)
				{
					singleton.OnSimRandomized();
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.ExecuteSetOutfit(mOldOutfit);
				singleton.ExecuteSetTraits(mOldTraits, false, false);
				SimDescription simDescription = singleton.CurrentSimDescription as SimDescription;
				HorseManager horseManager = null;
				if (simDescription != null)
				{
					horseManager = simDescription.PetManager as HorseManager;
					if (horseManager != null)
					{
						horseManager.ActiveManeHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetMane);
						horseManager.ActiveHoofHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetHooves);
						horseManager.ActiveTailHairColors = OutfitUtils.ExtractHairColor(singleton.mBuilder, BodyTypes.PetTail);
					}
				}
				if (singleton.OnSimRandomized != null)
				{
					singleton.OnSimRandomized();
				}
			}
		}

		private class RandomizeRobotStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					singleton.RandomizeOutfit();
					mNewOutfit = singleton.GetCurrentOutfit();
				}
				else
				{
					singleton.ExecuteSetOutfit(mNewOutfit);
				}
				if (singleton.OnSimRandomized != null)
				{
					singleton.OnSimRandomized();
				}
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfit(mOldOutfit);
				if (GetSingleton().OnSimRandomized != null)
				{
					GetSingleton().OnSimRandomized();
				}
			}
		}

		private class RandomizePetShapeOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new RandomizePetShapeStep());
			}
		}

		private class RandomizePetShapeStep : Operation.Step
		{
			private List<BlendAmount> mOldBlends;

			private List<BlendAmount> mNewBlends;

			private string mOldEyeColorPreset;

			private string mNewEyeColorPreset;

			private CASPart mOldEyePart;

			private CASPart mNewEyePart;

			private CASPart mOldEarPart;

			private CASPart mNewEarPart;

			public RandomizePetShapeStep()
			{
				mNewBlends = GetSingleton().GetRandomPetBlendAmounts();
				mOldBlends = new List<BlendAmount>();
				Hashtable facialBlends = GetSingleton().mBuilder.GetFacialBlends();
				foreach (DictionaryEntry item in facialBlends)
				{
					FacialBlend facialBlend = new FacialBlend((ResourceKey)item.Key);
					mOldBlends.Add(new BlendAmount(facialBlend, (float)item.Value));
					if (facialBlend.GetKey().TypeId == 2480425025u)
					{
						mNewBlends.Add(new BlendAmount(facialBlend, (float)item.Value));
					}
				}
				List<CASPart> wornParts = GetSingleton().GetWornParts(BodyTypes.EyeColor);
				mOldEyePart = wornParts[0];
				ArrayList visibleCASParts = GetSingleton().GetVisibleCASParts(BodyTypes.EyeColor);
				mNewEyePart = (CASPart)visibleCASParts[RandomUtil.GetInt(visibleCASParts.Count - 1)];
				List<CASPart> wornParts2 = GetSingleton().GetWornParts(BodyTypes.PetEars);
				if (wornParts2.Count > 0)
				{
					mOldEarPart = wornParts2[0];
					visibleCASParts = GetSingleton().GetVisibleCASParts(BodyTypes.PetEars);
					mNewEarPart = (CASPart)visibleCASParts[RandomUtil.GetInt(visibleCASParts.Count - 1)];
				}
				uint num = CASUtils.PartDataNumPresets(mNewEyePart.Key);
				mNewEyeColorPreset = CASUtils.PartDataGetPreset(mNewEyePart.Key, (uint)RandomUtil.GetInt((int)(num - 1)));
				mOldEyeColorPreset = GetSingleton().mBuilder.GetDesignPresetString(mOldEyePart);
			}

			public override void Apply()
			{
				GetSingleton().mBuilder.ClearBlends();
				GetSingleton().ClearCurrentCompoundBlend();
				foreach (BlendAmount mNewBlend in mNewBlends)
				{
					GetSingleton().mBuilder.SetFacialBlend(mNewBlend.blend.GetKey(), mNewBlend.amount);
				}
				GetSingleton().ExecuteRemovePart(mOldEyePart);
				GetSingleton().ExecuteAddPart(mNewEyePart);
				GetSingleton().ExecuteApplyPresetStringToPart(mNewEyePart, mNewEyeColorPreset);
				if (mOldEarPart.Key != default(CASPart).Key)
				{
					GetSingleton().ExecuteRemovePart(mOldEarPart);
					GetSingleton().ExecuteAddPart(mNewEarPart);
				}
				CASLogic singleton = GetSingleton();
				if (singleton.OnSimFaceRandomized != null)
				{
					singleton.OnSimFaceRandomized();
				}
				singleton.mbRandomizeDirty = true;
			}

			public override void Undo()
			{
				GetSingleton().mBuilder.ClearBlends();
				GetSingleton().ClearCurrentCompoundBlend();
				foreach (BlendAmount mOldBlend in mOldBlends)
				{
					GetSingleton().mBuilder.SetFacialBlend(mOldBlend.blend.GetKey(), mOldBlend.amount);
				}
				GetSingleton().ExecuteRemovePart(mNewEyePart);
				GetSingleton().ExecuteAddPart(mOldEyePart);
				GetSingleton().ExecuteApplyPresetStringToPart(mOldEyePart, mOldEyeColorPreset);
				if (mOldEarPart.Key != default(CASPart).Key)
				{
					GetSingleton().ExecuteRemovePart(mNewEarPart);
					GetSingleton().ExecuteAddPart(mOldEarPart);
				}
				CASLogic singleton = GetSingleton();
				if (singleton.OnSimFaceRandomized != null)
				{
					singleton.OnSimFaceRandomized();
				}
			}
		}

		private class RandomizePetCoatOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new RandomizePetCoatStep());
			}
		}

		private class RandomizePetCoatStep : Operation.Step
		{
			private bool mFirstTime = true;

			private SimOutfit mOldOutfit;

			private SimOutfit mNewOutfit;

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mFirstTime)
				{
					mFirstTime = false;
					mOldOutfit = singleton.GetCurrentOutfit();
					ExecuteRandomizeCoat(singleton.mBuilder, new Random());
					mNewOutfit = singleton.GetCurrentOutfit();
				}
				else
				{
					singleton.ExecuteSetOutfit(mNewOutfit);
				}
				if (singleton.OnSimFaceRandomized != null)
				{
					singleton.OnSimFaceRandomized();
				}
			}

			public override void Undo()
			{
				GetSingleton().ExecuteSetOutfit(mOldOutfit);
				if (GetSingleton().OnSimFaceRandomized != null)
				{
					GetSingleton().OnSimFaceRandomized();
				}
			}
		}

		private class RandomizeNameOperation : Operation
		{
			protected override void Initialize()
			{
				AddStep(new RandomizeNameStep());
			}
		}

		private class RandomizeNameStep : Operation.Step
		{
			private string mOldFirstName;

			private string mOldLastName;

			private string mNewFirstName;

			private string mNewLastName;

			private bool mbFirstTime;

			public RandomizeNameStep()
			{
				mbFirstTime = true;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				if (mbFirstTime)
				{
					mOldFirstName = singleton.FirstName;
					mOldLastName = singleton.LastName;
					singleton.RandomizeName();
					mNewFirstName = singleton.FirstName;
					mNewLastName = singleton.LastName;
					mbFirstTime = false;
				}
				else
				{
					singleton.FirstName = mNewFirstName;
					singleton.LastName = mNewLastName;
				}
				if (CASController.Singleton.OnSimFirstNameChanged != null)
				{
					CASController.Singleton.OnSimFirstNameChanged(mNewFirstName, mNewLastName, singleton.Age, singleton.Gender, singleton.Zodiac.ToString());
				}
				if (CASController.Singleton.OnSimLastNameChanged != null)
				{
					CASController.Singleton.OnSimLastNameChanged(mNewFirstName, mNewLastName, singleton.Age, singleton.Gender, singleton.Zodiac.ToString());
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				singleton.FirstName = mOldFirstName;
				singleton.LastName = mOldLastName;
				if (CASController.Singleton.OnSimFirstNameChanged != null)
				{
					CASController.Singleton.OnSimFirstNameChanged(mNewFirstName, mNewLastName, singleton.Age, singleton.Gender, singleton.Zodiac.ToString());
				}
				if (CASController.Singleton.OnSimLastNameChanged != null)
				{
					CASController.Singleton.OnSimLastNameChanged(mNewFirstName, mNewLastName, singleton.Age, singleton.Gender, singleton.Zodiac.ToString());
				}
			}
		}

		private class SetHairColorPresetOperation : Operation
		{
			protected const int kColorsLength = 4;

			private BodyTypes mBodyType;

			private ResourceKey mKey;

			private ColorInfo mNewHairColorInfo;

			public SetHairColorPresetOperation(BodyTypes bodyType, ResourceKey key)
			{
				mBodyType = bodyType;
				mKey = key;
			}

			protected override void Initialize()
			{
				ColorInfo colorInfo = ColorInfoAccess.GetColorInfo(mKey);
				if (colorInfo != null && colorInfo.Usage == ColorInfo.PreferredUse.Hair && colorInfo.Colors.Length >= 4)
				{
					mNewHairColorInfo = colorInfo;
					Color[] array = new Color[4];
					for (int i = 0; i < 4; i++)
					{
						array[i] = colorInfo.Colors[i];
					}
					AddStep(new SetHairColorPresetStep(mBodyType, array));
				}
			}

			protected override void OperationComplete()
			{
				CASLogic singleton = GetSingleton();
				if (singleton.OnHairPresetApplied != null)
				{
					singleton.OnHairPresetApplied(mBodyType, mNewHairColorInfo);
				}
			}

			public override uint GetChangeReportFlags()
			{
				return 4u;
			}
		}

		private class SetHairColorPresetStep : Operation.Step
		{
			private BodyTypes mBodyType;

			private Color[] mOldHairColors;

			private Color[] mNewHairColors;

			private bool mbOldBeardUseHairColor;

			private bool mFirstTime;

			public SetHairColorPresetStep(BodyTypes bodyType, Color[] newHairColors)
			{
				mBodyType = bodyType;
				mNewHairColors = newHairColors;
				mFirstTime = true;
			}

			public override void Apply()
			{
				CASLogic singleton = GetSingleton();
				mbOldBeardUseHairColor = GetSingleton().mCurrentSimData.BeardUsesHairColor;
				if (mFirstTime)
				{
					switch (mBodyType)
					{
					case BodyTypes.Hair:
						mOldHairColors = singleton.mCurrentSimData.ActiveHairColors;
						break;
					case BodyTypes.Beard:
						mOldHairColors = singleton.mCurrentSimData.ActiveFacialHairColors;
						break;
					}
					mFirstTime = false;
				}
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mNewHairColors;
					break;
				case BodyTypes.Beard:
					singleton.mCurrentSimData.ActiveFacialHairColors = mNewHairColors;
					break;
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
				if (singleton.OnSetHairColor != null)
				{
					singleton.OnSetHairColor(mBodyType);
				}
			}

			public override void Undo()
			{
				CASLogic singleton = GetSingleton();
				switch (mBodyType)
				{
				case BodyTypes.Hair:
					singleton.mCurrentSimData.ActiveHairColors = mOldHairColors;
					break;
				case BodyTypes.Beard:
					singleton.mCurrentSimData.ActiveFacialHairColors = mOldHairColors;
					singleton.mCurrentSimData.BeardUsesHairColor = mbOldBeardUseHairColor;
					break;
				}
				singleton.ExecuteUpdateHairColors(mBodyType);
				if (singleton.OnSetHairColor != null)
				{
					singleton.OnSetHairColor(mBodyType);
				}
			}
		}

		private class PropagateHairStyleOperation : Operation
		{
			private bool mToPropagate;

			private PropagateHairStyleOperation(bool toPropagate)
			{
				mToPropagate = toPropagate;
			}

			protected override void Initialize()
			{
				AddStep(new PropagateHairStyleStep(mToPropagate));
			}
		}

		private class PropagateHairStyleStep : Operation.Step
		{
			private CASLogic mLogic;

			private bool mToPropagate;

			private bool mOldValue;

			private bool mFirstTime = true;

			public PropagateHairStyleStep(bool toPropagate)
			{
				mToPropagate = toPropagate;
				mLogic = GetSingleton();
			}

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOldValue = mLogic.mCurrentSimData.PropagateHairStyle;
					mFirstTime = false;
				}
				mLogic.mCurrentSimData.PropagateHairStyle = mToPropagate;
			}

			public override void Undo()
			{
				mLogic.mCurrentSimData.PropagateHairStyle = mOldValue;
			}
		}

		private class RandomizeFairyWingsStep : Operation.Step
		{
			private bool mFirstTime = true;

			private WingTypes mOriginalType;

			private WingTypes mRandomizedType;

			public override void Apply()
			{
				if (mFirstTime)
				{
					mOriginalType = Instance.CurrentWingType;
					mRandomizedType = (WingTypes)RandomUtil.GetInt(5);
					mFirstTime = false;
				}
				Instance.CurrentWingType = mRandomizedType;
			}

			public override void Undo()
			{
				Instance.CurrentWingType = mOriginalType;
			}
		}

		private class SetUpRobotFacialVFXStep : Operation.Step
		{
			private CASPart mOldPart;

			public SetUpRobotFacialVFXStep(CASPart oldHeadPart)
			{
				mOldPart = oldHeadPart;
			}

			public override void Apply()
			{
				List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.Hair);
				if (wornParts != null && wornParts.Count > 0)
				{
					string robotFacialVFXIdle = Instance.GetRobotFacialVFXIdle(wornParts[0]);
					Instance.PreviewSim.SetRobotFaceVFX(robotFacialVFXIdle);
				}
			}

			public override void Undo()
			{
				string robotFacialVFXIdle = Instance.GetRobotFacialVFXIdle(mOldPart);
				Instance.PreviewSim.SetRobotFaceVFX(robotFacialVFXIdle);
			}
		}

		private class SetUpRobotHoverVFXStep : Operation.Step
		{
			private CASPart mOldPart;

			public SetUpRobotHoverVFXStep(CASPart oldPart)
			{
				mOldPart = oldPart;
			}

			public override void Apply()
			{
				List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.LowerBody);
				if (wornParts != null && wornParts.Count > 0)
				{
					string robotHoverVFX = Instance.GetRobotHoverVFX(wornParts[0]);
					Instance.PreviewSim.SetRobotHoverVFX(robotHoverVFX);
				}
			}

			public override void Undo()
			{
				string robotHoverVFX = Instance.GetRobotHoverVFX(mOldPart);
				Instance.PreviewSim.SetRobotHoverVFX(robotHoverVFX);
			}
		}

		public const uint BlitOpID = 2706505905u;

		public const uint ChannelSelectOpID = 506870683u;

		public const uint ClearOpID = 2630952605u;

		public const uint FabricOpID = 54661285u;

		public const uint HSVToRGBOPID = 3691611321u;

		private const int kMaxHouseholdSize = 10;

		private const int kMaxHouseholdSimsSize = 8;

		private const int kMaxHouseholdPetsSize = 6;

		public const uint NO_BLEND_INDEX = uint.MaxValue;

		public const uint NO_TEXTURE_STEP = uint.MaxValue;

		private const string kOutfitFolder = "x:\\InGame\\Sims\\SimOutfits\\";

		private const string kOutfitExtension = ".outfit.xml";

		private const string kBinSimPrefix = "simbin_";

		private const string kOutfitTag = "<outfit />";

		private const string kBinSimAttribute = "binsim";

		private const string kNameAttribute = "name";

		private const string kAgeAttribute = "age";

		private const string kGenderAttribute = "gender";

		private const string kSpeciesAttribute = "species";

		private const string kFatAttribute = "fat";

		private const string kFitAttribute = "fit";

		private const string kThinAttribute = "thin";

		private const string kHairToneIndexAttribute = "hairtoneindex";

		private const string kSkinToneIndexAttribute = "skintoneindex";

		private const string kHairToneAttribute = "hairtone";

		private const string kSkinToneAttribute = "skintone";

		private const string kCASPartElement = "caspart";

		private const string kFacialBlendElement = "facialblend";

		private const string kValueAttribute = "value";

		public const string sSpecialOutfitKey = "AppropriateOccultOutfit";

		private SimOutfit mLastBuiltSimOutfit;

		private OccultTypes mLastOccultType;

		private bool mIsEditingTransformedWerewolf;

		protected IScriptProxy mParent;

		protected bool mActive;

		protected bool mbFirstTimeAfterInit;

		protected bool mUIInitialized;

		protected CASMode mCASMode;

		protected SimBuilder mBuilder;

		protected ArrayList mCasParts = new ArrayList();

		protected ulong mCurrentCompoundBlendInstance;

		protected float mCurrentCompoundBlendAmount;

		protected Hashtable mComponentBlendBaseValues = new Hashtable();

		protected bool mBlendComponentsUpdated;

		protected ResourceKey mSkinToneKey = default(ResourceKey);

		protected string mBaseCameraPose = "adultbase";

		protected string mCloseUpCameraPose = "adultbelt";

		protected float mZoom;

		protected CASCameraLerp mLerp;

		protected bool mToLerpCamera;

		protected string mCameraBasePose;

		protected string mCameraCloseUpPose;

		protected float mCameraLerpFraction;

		protected float mCameraLerpZoomDelta;

		protected float mZoomLevel;

		private float mCurrentSimOffset;

		public bool mbToLerpPositionOffset;

		private float mTargetSimOffset;

		private float mSimOffsetDelta;

		private StopWatch mTargetSimOffsetStopWatch = StopWatch.Create(StopWatch.TickStyles.Seconds);

		protected bool mbUseSitPosture;

		protected Vector3 mPosition;

		protected Layout mOldCASLayout;

		protected OutfitCategories mCurrentOutfitCategory = OutfitCategories.Everyday;

		protected int mCurrentOutfitIndex;

		protected OutfitCategories mLoadedSimOutfitCategory;

		protected int mLoadedSimOutfitIndex;

		protected uint mLoadedSpecialOutfitKey;

		protected OutfitCategories mInWorldSimOverrideOutfitCategory;

		protected int mInWorldSimOverrideOutfitIndex;

		protected bool mbHiddenInCAS = true;

		protected Hashtable mRegisteredBlends = new Hashtable();

		protected string mHouseholdNameToSave;

		protected bool mToQuit;

		protected bool mDoneMakingSims;

		protected bool mTraitUpdate;

		protected bool mShuttingDown;

		protected bool mRequestModelDirty;

		protected int mEditSimIndex = -1;

		protected bool mbRandomizeDirty;

		protected bool mbSimAddedToHousehold;

		protected bool mHighlightModeDirty;

		protected bool mHighlightIndexDirty;

		protected bool mbHairNeedsPropagation;

		protected bool mbMakeUpNeedsPropagation;

		protected CASPart mSelectedHairPart = new CASPart(ResourceKey.kInvalidResourceKey);

		protected string mSelectedHairPartPreset;

		protected ObjectGuid mPreviewSimScriptHandle = Simulator.kBadObjectGuid;

		protected IGameObject mCASRoom;

		private VisualEffect mCABRoomVFX;

		protected ObjectGuid mHouseholdScriptHandle = Simulator.kBadObjectGuid;

		protected StopWatch mAnimationClock;

		protected List<FacialBlendChange> mFacialBlendChangesToApply = new List<FacialBlendChange>();

		protected List<KeyValuePair<string, Dictionary<string, Complate>>> mPresets = new List<KeyValuePair<string, Dictionary<string, Complate>>>();

		protected CASAgeGenderFlags mDefaultAge = CASAgeGenderFlags.YoungAdult;

		protected CASAgeGenderFlags mDefaultGender = CASAgeGenderFlags.Female;

		protected CASAgeGenderFlags mDefaultSpecies = CASAgeGenderFlags.Human;

		protected CASAgeGenderFlags mDefaultSimBinGender = CASAgeGenderFlags.GenderMask;

		protected CASHighlightModes mHighlightMode = CASHighlightModes.Parts;

		protected uint mHighlightIndex;

		protected uint mSelectionIndex;

		protected ArrayList mFacialBlends = new ArrayList();

		protected ArrayList mFurBlends = new ArrayList();

		protected ArrayList mSkinTonePresets = new ArrayList();

		protected List<ResourceKey> mSkinToneRamps = new List<ResourceKey>();

		protected CommandHandler mSetHairColorHandler;

		protected SimDescriptionCore mCurrentSimData;

		protected SimDescription mSimDescEditExisting;

		protected bool mUseTempSimDesc;

		protected string mCASRoomGeoState = "CASRoom";

		private bool mIsEditingUniform;

		private bool mIsEditingMannequin;

		protected static List<PersonaInfo> sPersonasList;

		private static Dictionary<CASAgeGenderFlags, List<CASController.BreedOutfit>> sBreedOutfitDict = null;

		public static int NUM_BODY_SLOTS = Enum.GetValues(typeof(BodyTypes)).Length;

		public static int NUM_FACIAL_REGIONS = Enum.GetValues(typeof(FacialBlend.FacialRegions)).Length;

		private ISimDescription mOriginalRobot;

		private SimOutfit mRestoreOutfit;

		[TunableComment("Starting Funds for a Single Member Family")]
		[Tunable]
		private static int kStartingFundsForFamily = 20000;

		[TunableComment("Amount of Money per Young Adult/Adult/Elder when creating a Family")]
		[Tunable]
		private static int kMoneyPerAdultElder = 5000;

		[TunableComment("Amount of Money per Teen when creating a Family")]
		[Tunable]
		private static int kMoneyPerTeen = 3000;

		[TunableComment("Amount of Money per Child when creating a Family")]
		[Tunable]
		private static int kMoneyPerChild = 2000;

		[TunableComment("Amount of Money per Toddler when creating a Family")]
		[Tunable]
		private static int kMoneyPerToddler = 1000;

		[Tunable]
		[TunableComment("Amount of Money per Baby when creating a Family")]
		private static int kMoneyPerBaby = 500;

		[Tunable]
		[TunableComment("Amount of Money per Dog when creating a Family")]
		private static int kMoneyPerDog = 250;

		[TunableComment("Amount of Money per Little when creating a Family")]
		[Tunable]
		private static int kMoneyPerLittleDog = 250;

		[TunableComment("Amount of Money per Cat when creating a Family")]
		[Tunable]
		private static int kMoneyPerCat = 250;

		[TunableComment("Amount of Money per Horse when creating a Family")]
		[Tunable]
		private static int kMoneyPerHorse = 3000;

		[Tunable]
		[TunableComment("Chance of a random purebred")]
		private static float kPureBreedChance = 0.2f;

		[Tunable]
		[TunableComment("max delta change for purebred fur blends")]
		private static float kPureBreedFurBlendChangeDelta = 0.35f;

		[TunableComment("max delta change for purebred F&B blends")]
		[Tunable]
		private static float kPureBreedBlendChangeDelta = 0.05f;

		[TunableComment("max delta change for purebred number of curls")]
		[Tunable]
		private static float kPureBreedNumCurlsChangeDelta = 0.3f;

		[TunableComment("max delta change for purebred size of curls")]
		[Tunable]
		private static float kPureBreedCurlSizeChangeDelta = 0.3f;

		[Tunable]
		[TunableComment("min Num Curls for mutts")]
		private static float kMinMuttNumCurls = 0f;

		[Tunable]
		[TunableComment("max curl size for mutts")]
		private static float kMaxMuttNumCurls = 3f;

		[Tunable]
		[TunableComment("min curl size for mutts")]
		private static float kMinMuttCurlSize = 0f;

		[TunableComment("max curl size for mutts")]
		[Tunable]
		private static float kMaxMuttCurlSize = 3f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around body")]
		private static float kDogPositionOffsetBody = 0.2f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around head")]
		private static float kDogPositionOffsetHead = -0.15f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around body")]
		private static float kLittleDogPositionOffsetBody = 0.1f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around head")]
		private static float kLittleDogPositionOffsetHead = -0.1f;

		[TunableComment("position displacement for center of rotation around body")]
		[Tunable]
		private static float kCatPositionOffsetBody = 0.1f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around head")]
		private static float kCatPositionOffsetHead = -0.1f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around body")]
		private static float kHorsePositionOffsetBody = 0.5f;

		[Tunable]
		[TunableComment("position displacement for center of rotation around head")]
		private static float kHorsePositionOffsetHead = -0.5f;

		[Tunable]
		[TunableComment("perceived luminance threshold to swap to subtractive shader")]
		private static float kLuminanceThreshold = 0.25f;

		private static List<string> sCreatePetBreedOutfitNames = new List<string>(new string[4] { "breedahDelta", "breedacDelta", "breedadDelta", "breedalDelta" });

		private bool mSleep;

		private bool mSleeplessActivate;

		private static CASLogic sSingleton = null;

		public static Comparison<CASController.BreedOutfit> BreedComparison = (CASController.BreedOutfit breed1, CASController.BreedOutfit breed2) =>
		{
			if (breed1.BreedOutfitName.Contains("Delta"))
			{
				if (breed2.BreedOutfitName.Contains("Delta"))
				{
					return 0;
				}
				return -1;
			}
			if (breed2.BreedOutfitName.Contains("Delta"))
			{
				return 1;
			}
			string text = Localization.LocalizeString(breed1.BreedLocKey);
			string strB = Localization.LocalizeString(breed2.BreedLocKey);
			return text.CompareTo(strB);
		};

		private CachedWerewolfData mCachedWerewolfData = new CachedWerewolfData();

		private static SimOutfit s_OutfitToRestoreOnExit = null;

		private bool mOldPropagateHairStylesSetting;

		[TunableComment("Probability random elder has gray hair")]
		[Tunable]
		internal static float kRandomElderGrayHair = 0.8f;

		[TunableComment("Probability random sim uses hair color for beard color")]
		[Tunable]
		internal static float kRandomUseHairForBeard = 0.9f;

		[TunableComment("Probability random sim uses hair color for eyebrow color (instead of beard color)")]
		[Tunable]
		internal static float kRandomEyeBrowMatchesHair = 0.5f;

		private static ulong sDefaultPreserveComponents = 1152921504195805183uL;

		private static ulong sWerewolfPreserveComponents = 13835058054879510527uL;

		[CompilerGenerated]
		private static Comparison<CASController.BreedOutfit> <>9__CachedAnonymousMethodDelegatea;

		public ResourceKey SkinToneKey
		{
			get
			{
				if (mSkinToneKey != mBuilder.SkinTone)
				{
					mSkinToneKey = mBuilder.SkinTone;
				}
				return mSkinToneKey;
			}
		}

		public uint LoadedSpecialOutfitKey
		{
			get
			{
				return mLoadedSpecialOutfitKey;
			}
		}

		public WingTypes CurrentWingType
		{
			get
			{
				WingTypes result = WingTypes.MaxType;
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASFairyData cASFairyData = mCurrentSimData.SupernaturalData as CASFairyData;
					if (cASFairyData != null)
					{
						result = cASFairyData.WingType;
					}
				}
				return result;
			}
			set
			{
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASFairyData cASFairyData = mCurrentSimData.SupernaturalData as CASFairyData;
					if (cASFairyData != null)
					{
						cASFairyData.WingType = value;
						PreviewSim.SetWingType(value);
					}
				}
			}
		}

		public Vector3 CurrentWingColor
		{
			get
			{
				Vector3 result = Vector3.Zero;
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASFairyData cASFairyData = mCurrentSimData.SupernaturalData as CASFairyData;
					if (cASFairyData != null)
					{
						result = cASFairyData.WingColor;
					}
				}
				return result;
			}
			set
			{
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASFairyData cASFairyData = mCurrentSimData.SupernaturalData as CASFairyData;
					if (cASFairyData != null)
					{
						cASFairyData.WingColor = value;
					}
				}
			}
		}

		public bool UseTempSimDesc
		{
			get
			{
				return mUseTempSimDesc;
			}
			set
			{
				mUseTempSimDesc = value;
			}
		}

		public bool IsEditingUniform
		{
			get
			{
				return mIsEditingUniform;
			}
			set
			{
				mIsEditingUniform = value;
			}
		}

		public bool IsEditingMannequin
		{
			get
			{
				return mIsEditingMannequin;
			}
			set
			{
				mIsEditingMannequin = value;
			}
		}

		public ISimDescription CurrentSimDescription
		{
			get
			{
				return mCurrentSimData as ISimDescription;
			}
		}

		public string FirstName
		{
			get
			{
				return mCurrentSimData.FirstName;
			}
			set
			{
				if (value == null)
				{
					value = "";
				}
				CASBasics.GetMaxNameLength();
				if (EditingExistingSim() || ValidateCurrentSim())
				{
					mCurrentSimData.FirstName = value.Trim();
				}
			}
		}

		public string LastName
		{
			get
			{
				return mCurrentSimData.LastName;
			}
			set
			{
				if (value == null)
				{
					value = "";
				}
				CASBasics.GetMaxNameLength();
				if (EditingExistingSim() || ValidateCurrentSim())
				{
					mCurrentSimData.LastName = value.Trim();
				}
			}
		}

		public CASMode CASMode
		{
			get
			{
				return mCASMode;
			}
			set
			{
				mCASMode = value;
			}
		}

		public int NumSimsInHousehold
		{
			get
			{
				int result = 0;
				if (mHouseholdScriptHandle.IsValid)
				{
					IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
					Household household = proxy.Target as Household;
					result = household.CurrentMembers.SimDescriptionList.Count;
				}
				return result;
			}
		}

		public int NumInHousehold
		{
			get
			{
				int result = 0;
				if (mHouseholdScriptHandle.IsValid)
				{
					IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
					Household household = proxy.Target as Household;
					result = household.CurrentMembers.Count;
				}
				return result;
			}
		}

		public int NumPetsInHousehold
		{
			get
			{
				int result = 0;
				if (mHouseholdScriptHandle.IsValid)
				{
					IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
					Household household = proxy.Target as Household;
					result = household.CurrentMembers.PetSimDescriptionList.Count;
				}
				return result;
			}
		}

		public bool Active
		{
			get
			{
				return mActive;
			}
		}

		public OccultTypes CurrentOccultType
		{
			get
			{
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					return mCurrentSimData.SupernaturalData.OccultType;
				}
				return OccultTypes.None;
			}
		}

		public SimDescription.DeathType GhostDeathType
		{
			get
			{
				SimDescription.DeathType result = SimDescription.DeathType.None;
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASGhostData cASGhostData = mCurrentSimData.SupernaturalData as CASGhostData;
					if (cASGhostData != null)
					{
						result = cASGhostData.DeathStyle;
					}
					return result;
				}
				return SimDescription.DeathType.None;
			}
			set
			{
				if (mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					CASGhostData cASGhostData = mCurrentSimData.SupernaturalData as CASGhostData;
					if (cASGhostData != null)
					{
						cASGhostData.DeathStyle = value;
						SetVisualOverride(CurrentOccultType);
					}
				}
			}
		}

		public string GhostDeathTypeString
		{
			get
			{
				return Urnstone.DeathTypeToLocalizedString(GhostDeathType);
			}
			set
			{
				GhostDeathType = Urnstone.LocalizedStringToDeathType(value);
				OnDynamicUpdateCurrentSimThumbnail();
			}
		}

		public int GhostDeathTypeIndex
		{
			get
			{
				return (int)(GhostDeathType + 5);
			}
		}

		public int PreviewSimIndex
		{
			get
			{
				return mEditSimIndex;
			}
			set
			{
				mEditSimIndex = value;
			}
		}

		private TraitManager CurrentTraitManager
		{
			get
			{
				return mCurrentSimData.TraitManager;
			}
		}

		public FavoriteMusicType FavoriteMusicType
		{
			get
			{
				return mCurrentSimData.mFavouriteMusicType;
			}
			set
			{
				if (mCurrentSimData.mFavouriteMusicType != value)
				{
					mCurrentSimData.mFavouriteMusicType = value;
					if (FavoritesUpdated != null)
					{
						FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
					}
				}
			}
		}

		public FavoriteFoodType FavoriteFoodType
		{
			get
			{
				return mCurrentSimData.mFavouriteFoodType;
			}
			set
			{
				if (mCurrentSimData.mFavouriteFoodType != value)
				{
					mCurrentSimData.mFavouriteFoodType = value;
					if (FavoritesUpdated != null)
					{
						FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
					}
				}
			}
		}

		public Color FavoriteColor
		{
			get
			{
				return mCurrentSimData.mFavouriteColor;
			}
			set
			{
				if (mCurrentSimData.mFavouriteColor != value)
				{
					mCurrentSimData.mFavouriteColor = value;
					if (FavoritesUpdated != null)
					{
						FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
					}
				}
			}
		}

		public string Bio
		{
			get
			{
				return mCurrentSimData.mBio;
			}
			set
			{
				if (mCurrentSimData.mBio != value)
				{
					mCurrentSimData.mBio = value;
				}
			}
		}

		public Zodiac Zodiac
		{
			get
			{
				return mCurrentSimData.Zodiac;
			}
			set
			{
				mCurrentSimData.Zodiac = value;
			}
		}

		public VoiceVariationType VoiceVariation
		{
			get
			{
				return mCurrentSimData.VoiceVariation;
			}
			set
			{
				if (mCurrentSimData.VoiceVariation != value)
				{
					mCurrentSimData.VoiceVariation = value;
					if (VoiceUpdated != null)
					{
						VoiceUpdated();
					}
				}
			}
		}

		public float VoicePitchModifier
		{
			get
			{
				return mCurrentSimData.VoicePitchModifier;
			}
			set
			{
				if (mCurrentSimData.VoicePitchModifier != value)
				{
					mCurrentSimData.VoicePitchModifier = value;
					if (VoiceUpdated != null)
					{
						VoiceUpdated();
					}
				}
			}
		}

		public bool BeardUsesHairColor
		{
			get
			{
				return mCurrentSimData.BeardUsesHairColor;
			}
			set
			{
				mCurrentSimData.BeardUsesHairColor = value;
			}
		}

		public bool EyebrowsUseHairColor
		{
			get
			{
				return mCurrentSimData.EyebrowsUseHairColor;
			}
			set
			{
				mCurrentSimData.EyebrowsUseHairColor = value;
			}
		}

		public bool BodyHairUseHairColor
		{
			get
			{
				return mCurrentSimData.BodyHairUsesHairColor;
			}
			set
			{
				mCurrentSimData.BodyHairUsesHairColor = value;
			}
		}

		protected CASSim PreviewSim
		{
			get
			{
				IScriptProxy proxy = Simulator.GetProxy(mPreviewSimScriptHandle);
				if (proxy == null)
				{
					return null;
				}
				return proxy.Target as CASSim;
			}
		}

		public float[] SecondaryNormalMapWeights
		{
			get
			{
				return mBuilder.GetSecondaryNormalMapWeights();
			}
		}

		public ISimDescription OriginalRobot
		{
			get
			{
				return mOriginalRobot;
			}
			set
			{
				mOriginalRobot = value;
			}
		}

		public SimOutfit RestoreOutfit
		{
			get
			{
				return mRestoreOutfit;
			}
			set
			{
				mRestoreOutfit = value;
			}
		}

		public static CASLogic Instance
		{
			get
			{
				return sSingleton;
			}
		}

		public IScriptProxy Proxy
		{
			get
			{
				return mParent;
			}
			set
			{
				mParent = value;
			}
		}

		public float ZoomLevel
		{
			get
			{
				return mZoomLevel;
			}
		}

		public bool SimOffsetLerpInProgress
		{
			get
			{
				return mbToLerpPositionOffset;
			}
		}

		public string HouseholdName
		{
			get
			{
				if (mHouseholdScriptHandle.IsValid)
				{
					IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
					Household household = proxy.Target as Household;
					return household.Name;
				}
				return string.Empty;
			}
			set
			{
				if (mHouseholdScriptHandle.IsValid)
				{
					IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
					Household household = proxy.Target as Household;
					string text = (household.Name = value);
					mHouseholdNameToSave = text;
				}
			}
		}

		public OutfitCategories OutfitCategory
		{
			get
			{
				return mCurrentOutfitCategory;
			}
			set
			{
				RequestSetCategory(value, mCurrentOutfitCategory == value);
			}
		}

		public CASHighlightModes HighlightMode
		{
			get
			{
				return mHighlightMode;
			}
			set
			{
				if (mHighlightMode != value)
				{
					mHighlightMode = value;
					mHighlightModeDirty = true;
				}
			}
		}

		public uint HighlightIndex
		{
			get
			{
				return mHighlightIndex;
			}
			set
			{
				if (mHighlightIndex != value)
				{
					mHighlightIndex = value;
					mHighlightIndexDirty = true;
				}
			}
		}

		public uint SelectionIndex
		{
			get
			{
				return mSelectionIndex;
			}
			set
			{
				if (mSelectionIndex != value)
				{
					mSelectionIndex = value;
					mBuilder.SelectionIndex = value;
				}
			}
		}

		public bool PropagateHairStyles
		{
			get
			{
				return mCurrentSimData.PropagateHairStyle;
			}
			set
			{
				mCurrentSimData.PropagateHairStyle = value;
				if (value)
				{
					mbHairNeedsPropagation = true;
				}
			}
		}

		public bool PropagateMakeUpStyles
		{
			get
			{
				return mCurrentSimData.PropagateMakeupStyle;
			}
			set
			{
				mCurrentSimData.PropagateMakeupStyle = value;
				mbMakeUpNeedsPropagation = value;
			}
		}

		public int OutfitIndex
		{
			get
			{
				return mCurrentOutfitIndex;
			}
			set
			{
				if (mCurrentOutfitIndex != value)
				{
					RequestSetOutfitIndex(value);
				}
			}
		}

		public bool HiddenInCAS
		{
			get
			{
				return mbHiddenInCAS;
			}
			set
			{
				mbHiddenInCAS = value;
			}
		}

		public CASAgeGenderFlags Gender
		{
			get
			{
				return mBuilder.Gender;
			}
			set
			{
				if (mBuilder.Gender != value)
				{
					RequestGenderChange(value);
				}
			}
		}

		public CASAgeGenderFlags Age
		{
			get
			{
				if (mBuilder != null)
				{
					return mBuilder.Age;
				}
				return CASAgeGenderFlags.None;
			}
			set
			{
				if (mBuilder.Age != value)
				{
					RequestAgeChange(value);
				}
			}
		}

		public CASAgeGenderFlags Species
		{
			get
			{
				return mBuilder.Species;
			}
			set
			{
				if (mBuilder.Species != value)
				{
					RequestSpeciesChange(value);
				}
			}
		}

		public ResKeyTable SimDescriptions
		{
			get
			{
				return DownloadContent.GetImportedSimResourceKeys(false);
			}
		}

		public int MaxTraits
		{
			get
			{
				if (Species != CASAgeGenderFlags.Human)
				{
					return 3;
				}
				return SimDescription.GetMaxTraitsFor(Age);
			}
		}

		public uint LifetimeWish
		{
			get
			{
				return mCurrentSimData.LifetimeWish;
			}
			set
			{
				mCurrentSimData.LifetimeWish = value;
			}
		}

		public event OccultTypeChosenDelegate OccultTypeSelected;

		public event SetHairColorDelegate OnSetHairColor;

		public event ShowUIDelegate ShowUI;

		public event ClosingDownDelegate ClosingDown;

		public event FacialBlendComponentsUpdateDelegate FacialBlendComponentsUpdate;

		public event SimOutfitCategoryChanged OnSimOutfitCategoryChanged;

		public event SimOutfitIndexChanged OnSimOutfitIndexChanged;

		public event SimOutfitRemoved OnSimOutfitRemoved;

		public event PresetAppliedToPart OnPresetAppliedToPart;

		public event FacialBlendApplied OnFacialBlendApplied;

		public event CASPartAdded OnCASPartAdded;

		public event CASPartRemoved OnCASPartRemoved;

		public event SimAgeGenderChanged OnSimAgeGenderChanged;

		public event SimSpeciesChanged OnSimSpeciesChanged;

		public event SimAddedToHouseholdDelegate OnSimAddedToHousehold;

		public event SimPreviewChangeDelegate OnSimPreviewChange;

		public event SimReplacedDelegate OnSimReplaced;

		public event SimDeletedDelegate OnSimDeleted;

		public event SimLoadedDelegate OnSimLoaded;

		public event Sims3.UI.CAS.SimSavedDelegate OnSimSaved;

		public event SimUpdatedDelegate OnSimUpdated;

		public event OutfitSavedDelegate OnOutfitSavedDeleted;

		public event SimRandomizedDelegate OnSimRandomized;

		public event SimRandomizedDelegate OnSimFaceRandomized;

		public event HouseholdSavedDelegate OnHouseholdSaved;

		public event NewCASContentInstalled OnCASContentAdded;

		public event SimPreviewLoadFinished OnSimPreviewLoadFinished;

		public event DynamicUpdateCurrentSimThumbnailDelegate OnDynamicUpdateCurrentSimThumbnail;

		public event UpdateThumbnailsDelegate OnUpdateThumbnails;

		public event UpdateSingleThumbnailDelegate OnUpdateSingleThumbnail;

		public event CASErrorDelegate OnCASError;

		public event HairPresetAppliedDelegate OnHairPresetApplied;

		public static event EditPartDelegate EditPart;

		public event UndoRedoSelected UndoSelected;

		public event UndoRedoSelected RedoSelected;

		public event UndoRedoStackChangedDelegate OnUndoRedoStackChanged;

		public event TraitsUpdatedDelegate TraitsUpdated;

		public event VoiceUpdatedDelegate VoiceUpdated;

		public event FavoritesUpdatedDelegate FavoritesUpdated;

		public event SignUpdatedDelegate SignUpdated;

		public event ValidateTraitsOnAgeChangeDelegate TraitsValidatedOnAgeChange;

		public void SetCurrentOccultTypeSynchronous(OccultTypes setTo, bool isInHousehold)
		{
			try
			{
				mLastOccultType = CurrentOccultType;
				HandleOccultChangeSynchronous(setTo, isInHousehold);
			}
			catch (Exception)
			{
			}
		}

		public void SetCurrentOccultTypeWithoutUpdate(OccultTypes setTo)
		{
			mLastOccultType = CurrentOccultType;
		}

		public ObjectGuid CreateGeneticsPreviewSim(ISimDescription simDescription)
		{
			SimDescription simDescription2 = simDescription as SimDescription;
			ResourceKey key = simDescription2.GetOutfit(OutfitCategories.Everyday, 0).Key;
			Hashtable hashtable = new Hashtable(5);
			hashtable["simOutfitKey"] = key;
			hashtable["scriptClass"] = "Sims3.Gameplay.CAS.CASGeneticsPreviewSim";
			hashtable["rigKey"] = CASUtils.GetRigKeyForAgeGenderSpecies(simDescription2.AgeGenderSpecies);
			hashtable["enableSimPoseProcessing"] = 1u;
			hashtable["animationRunsInRealtime"] = 1u;
			SimInitParameters simInitParameters = new SimInitParameters(simDescription2);
			simInitParameters.AddToObjectManager = false;
			CASGeneticsPreviewSim cASGeneticsPreviewSim = GlobalFunctions.CreateObjectWithOverrides("GameSim", Vector3.Zero, 0, Vector3.UnitZ, hashtable, simInitParameters) as CASGeneticsPreviewSim;
			cASGeneticsPreviewSim.SetSpecies(simDescription2.Species);
			cASGeneticsPreviewSim.SetAge(simDescription2.Age);
			cASGeneticsPreviewSim.SetIdle();
			bool isReady = false;
			CASUtils.SwapReadyCallback finishedCallback = () =>
			{
				isReady = true;
			};
			CASUtils.SetOutfitInGameObjectDelayed(key, cASGeneticsPreviewSim.ObjectId, finishedCallback);
			while (!isReady)
			{
				Simulator.Sleep(0u);
			}
			CASUtils.CompleteDelayedModelSwap(cASGeneticsPreviewSim.ObjectId);
			CASSupernaturalData supernaturalData = simDescription2.SupernaturalData;
			if (supernaturalData != null)
			{
				switch (supernaturalData.OccultType)
				{
				case OccultTypes.Ghost:
				{
					CASGhostData cASGhostData = supernaturalData as CASGhostData;
					if (cASGhostData != null)
					{
						World.ObjectSetGhostState(cASGeneticsPreviewSim.ObjectId, (uint)cASGhostData.DeathStyle, 32u);
					}
					break;
				}
				case OccultTypes.Vampire:
					World.ObjectSetVisualOverride(cASGeneticsPreviewSim.ObjectId, eVisualOverrideTypes.Vampire, null);
					break;
				case OccultTypes.Genie:
					World.ObjectSetVisualOverride(cASGeneticsPreviewSim.ObjectId, eVisualOverrideTypes.Genie, null);
					break;
				case OccultTypes.Werewolf:
					World.ObjectSetVisualOverride(cASGeneticsPreviewSim.ObjectId, eVisualOverrideTypes.Werewolf, null);
					break;
				}
			}
			return cASGeneticsPreviewSim.ObjectId;
		}

		public ObjectGuid CreateGeneticsOffspringPreviewSim(ISimDescription simDescription)
		{
			return CreateGeneticsPreviewSim(simDescription);
		}

		public ISimDescription MakeDescendant(ISimDescription dad, ISimDescription mom, CASAgeGenderFlags age, CASAgeGenderFlags gender, float averageMood, Random pregoRandom, bool interactive, bool updateGenealogy, bool setName)
		{
			if (dad.IsHuman && mom.IsHuman)
			{
				SimDescription simDescription = mom as SimDescription;
				SimDescription simDescription2 = dad as SimDescription;
				bool flag = pregoRandom.Next(2) == 1;
				SimDescription simDescription3 = Genetics.MakeDescendant(simDescription2, simDescription, age, gender, averageMood, pregoRandom, interactive, updateGenealogy, setName);
				if (!simDescription3.OccultManager.HasAnyOccultType())
				{
					SimDescription.DeathType deathType = SimDescription.DeathType.None;
					SimDescription simDescription4 = simDescription;
					if (flag)
					{
						simDescription4 = simDescription2;
					}
					CASGhostData cASGhostData = simDescription4.SupernaturalData as CASGhostData;
					if (cASGhostData != null)
					{
						deathType = cASGhostData.DeathStyle;
					}
					if (deathType != SimDescription.DeathType.None)
					{
						simDescription3.AddSupernaturalData(OccultTypes.Ghost);
						simDescription3.SetDeathStyle(deathType, true);
					}
				}
				return simDescription3;
			}
			if ((dad.IsADogSpecies && mom.IsADogSpecies) || dad.Species == mom.Species)
			{
				CASAgeGenderFlags species = dad.Species;
				if (pregoRandom.Next(2) == 0)
				{
					species = mom.Species;
				}
				GeneticsPet.SetName setNameType = (setName ? GeneticsPet.SetName.SetNameNonInteractive : GeneticsPet.SetName.DoNotSetName);
				return GeneticsPet.MakePetDescendant(dad as SimDescription, mom as SimDescription, age, gender, species, pregoRandom, true, setNameType, 0, OccultTypes.None);
			}
			return null;
		}

		public bool HasValidName(ISimDescription desc)
		{
			string value = RemoveWhitespace(desc.FirstName);
			string value2 = RemoveWhitespace(desc.LastName);
			if (!string.IsNullOrEmpty(value))
			{
				if (string.IsNullOrEmpty(value2))
				{
					return !desc.IsHuman;
				}
				return true;
			}
			return false;
		}

		public bool ValidateCurrentSim()
		{
			if (mCurrentSimData != null && PreviewSimIndex != -1)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				if (proxy != null)
				{
					Household household = proxy.Target as Household;
					if (household != null && household.NumMembers > PreviewSimIndex)
					{
						SimDescription mSimDescription = household.CurrentMembers[PreviewSimIndex].mSimDescription;
						SimDescriptionCore simDescriptionCore = mSimDescription;
						ISimDescription simDescription = mSimDescription;
						if (mSimDescription != null && simDescriptionCore != null && simDescription != null && simDescriptionCore == mCurrentSimData)
						{
							return true;
						}
					}
				}
			}
			return false;
		}

		public CASAgeGenderFlags GetFlagsByIndex(int index)
		{
			CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			if (proxy != null)
			{
				Household household = proxy.Target as Household;
				if (household != null && household.NumMembers > index)
				{
					SimDescription mSimDescription = household.CurrentMembers[index].mSimDescription;
					SimDescriptionCore simDescriptionCore = mSimDescription;
					ISimDescription simDescription = mSimDescription;
					if (mSimDescription != null && simDescriptionCore != null && simDescription != null)
					{
						cASAgeGenderFlags |= mSimDescription.Age;
						cASAgeGenderFlags |= mSimDescription.Gender;
						cASAgeGenderFlags |= mSimDescription.Species;
					}
				}
			}
			return cASAgeGenderFlags;
		}

		public SimOutfit GetOutfitByIndex(int index)
		{
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			if (proxy != null)
			{
				Household household = proxy.Target as Household;
				if (household != null && household.NumMembers > index)
				{
					SimDescription mSimDescription = household.CurrentMembers[index].mSimDescription;
					SimDescriptionCore simDescriptionCore = mSimDescription;
					ISimDescription simDescription = mSimDescription;
					if (mSimDescription != null && simDescriptionCore != null && simDescription != null)
					{
						OutfitCategoryMap outfits = mSimDescription.Outfits;
						ArrayList arrayList = outfits[OutfitCategories.Everyday] as ArrayList;
						return arrayList[0] as SimOutfit;
					}
				}
			}
			return null;
		}

		public SimOutfit GetLastBuiltOutfit()
		{
			return mLastBuiltSimOutfit;
		}

		public SimOutfit GetCurrentOutfit()
		{
			return OutfitUtils.GetCurrentOutfit(mBuilder);
		}

		public SimOutfit GetCurrentCachedOutfit(string instanceName)
		{
			ResourceKey key = mBuilder.CacheOutfit(instanceName);
			return new SimOutfit(key);
		}

		public ArrayList GetOutfits(OutfitCategories category)
		{
			return mCurrentSimData.GetOutfits(category);
		}

		public void AddOutfit(OutfitCategories category)
		{
			ResourceKey key = mBuilder.CacheOutfit("CASCore.AddOutfit_" + GetOutfitName(mCurrentOutfitCategory, 0));
			SimOutfit outfit = new SimOutfit(key);
			mCurrentSimData.AddOutfit(outfit, category, false);
		}

		public void RemoveOutfit(OutfitCategories category, int outfitIndex)
		{
			if (category != mCurrentOutfitCategory || outfitIndex != mCurrentOutfitIndex)
			{
				mCurrentSimData.RemoveOutfit(category, outfitIndex, true);
				if (OnSimOutfitRemoved != null)
				{
					OnSimOutfitRemoved();
				}
			}
		}

		public void RemoveOutfit(OutfitCategories category, int outfitIndex, int newOutfitIndex)
		{
			mCurrentOutfitIndex = newOutfitIndex;
			mCurrentSimData.RemoveOutfit(category, outfitIndex, true);
			if (OnSimOutfitRemoved != null)
			{
				OnSimOutfitRemoved();
			}
		}

		public void InitializeEyeColor()
		{
			CASPart part = default(CASPart);
			ArrayList arrayList = new ArrayList();
			arrayList = Sims3.Gameplay.UI.Responder.Instance.CASModel.GetVisibleCASParts(BodyTypes.EyeColor);
			if (arrayList.Count > 0)
			{
				part = (CASPart)arrayList[0];
			}
			List<CASPart> wornParts = mBuilder.GetWornParts(BodyTypes.EyeColor);
			if (wornParts.Count == 0)
			{
				if (part.Key.TypeId != 0)
				{
					mBuilder.AddPart(part);
				}
			}
			else if (!CAPEyeUtils.IsValidEyeColorPart(arrayList, wornParts[0]))
			{
				mBuilder.RemoveParts(BodyTypes.EyeColor);
				if (part.Key.TypeId != 0)
				{
					mBuilder.AddPart(part);
				}
			}
		}

		public void SaveSim()
		{
			SimDescription exportSimDesc = CreateSimDescription(true);
			SaveSim(exportSimDesc);
		}

		public void RemoveRewardTraits(SimDescription desc)
		{
			Trait[] array = desc.TraitManager.RewardTraits.ToArray();
			Trait[] array2 = array;
			foreach (Trait t in array2)
			{
				desc.RemoveTrait(t);
			}
		}

		public void SaveSim(SimDescription exportSimDesc)
		{
			RemoveRewardTraits(exportSimDesc);
			List<Trait> traits = GetTraits(exportSimDesc);
			int trait = 0;
			if (traits.Count > 0)
			{
				ulong traitGuid = traits[RandomUtil.GetInt(traits.Count - 1)].TraitGuid;
				trait = TraitManager.GetIndexForTraitName(traitGuid) + 256;
			}
			DownloadContent.OnSimSaved += SimSavedCallback;
			string outputFilename = "";
			if (exportSimDesc.FirstName != "" || exportSimDesc.LastName != "")
			{
				outputFilename = exportSimDesc.FirstName + "_" + exportSimDesc.LastName;
			}
			DownloadContent.SaveCustomSim(exportSimDesc, outputFilename, exportSimDesc.GetOutfit(OutfitCategories.Everyday, 0).Key, trait, (uint)exportSimDesc.AgeGenderSpecies);
		}

		public void SimSavedCallback(ResourceKey key)
		{
			if (OnSimSaved != null)
			{
				OnSimSaved(key);
			}
			DownloadContent.OnSimSaved -= SimSavedCallback;
		}

		public void LoadSim(SimDescription simDesc, OutfitCategories category, int categoryIndex)
		{
			mSimDescEditExisting = simDesc;
			mLoadedSimOutfitCategory = category;
			mLoadedSimOutfitIndex = categoryIndex;
			if (category == OutfitCategories.Career)
			{
				mLoadedSimOutfitIndex = simDesc.CareerOutfitIndex;
			}
			if (mLoadedSimOutfitCategory == OutfitCategories.Special)
			{
				mLoadedSpecialOutfitKey = simDesc.GetSpecialOutfitKeyForIndex(simDesc.CreatedSim.CurrentOutfitIndex);
			}
			if (mLoadedSimOutfitCategory == OutfitCategories.Naked || mLoadedSimOutfitCategory == OutfitCategories.Special)
			{
				mLoadedSimOutfitIndex = 0;
				mLoadedSimOutfitCategory = OutfitCategories.Everyday;
			}
			mHouseholdScriptHandle = simDesc.Household.ObjectId;
			if (Active)
			{
				SetSimDescription(simDesc);
			}
		}

		public void SetOverrideExitOutfit(OutfitCategories category, int categoryIndex)
		{
			mInWorldSimOverrideOutfitCategory = category;
			mInWorldSimOverrideOutfitIndex = categoryIndex;
		}

		public int DeleteSimFromHousehold(int indexToDelete)
		{
			if (indexToDelete == -1)
			{
				throw new CASException(CASErrorCode.InvalidSimIndex);
			}
			int result = -1;
			if (indexToDelete != -1)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				if (proxy != null)
				{
					Household household = proxy.Target as Household;
					if (household != null)
					{
						int numInHousehold = NumInHousehold;
						if (numInHousehold == 1)
						{
							result = -1;
						}
						else if (indexToDelete == mEditSimIndex)
						{
							result = ((indexToDelete != numInHousehold - 1) ? indexToDelete : (indexToDelete - 1));
						}
						else
						{
							result = ((indexToDelete >= mEditSimIndex) ? mEditSimIndex : (mEditSimIndex - 1));
						}
						household.RemoveSimKeepHousehold(household.CurrentMembers[indexToDelete].mSimDescription);
					}
				}
			}
			return result;
		}

		public void SaveOutfit(string name, ulong uniformComponents)
		{
			mBuilder.SaveOutfit(name, uniformComponents);
		}

		public void SaveUserOutfit(ulong uniformComponents)
		{
			mBuilder.SaveUserOutfit(uniformComponents);
			if (OnOutfitSavedDeleted != null)
			{
				OnOutfitSavedDeleted();
			}
		}

		public void DeleteUserOutfit(ResourceKey key)
		{
			SimOutfit.FreeUserOutfit(key);
			if (OnOutfitSavedDeleted != null)
			{
				OnOutfitSavedDeleted();
			}
		}

		public void ClearIdentity()
		{
			mCurrentSimData.FirstName = "";
			mCurrentSimData.LastName = "";
			mCurrentSimData.TraitManager.RemoveAllNonOccultTraitsForCAS();
			mCurrentSimData.AgingYearsSinceLastAgeTransition = -1f;
		}

		public CASAgeGenderFlags GetAge()
		{
			return mBuilder.Age;
		}

		public void SetPartCompositor(CASPart part, CASPartFlags partFlags, bool isSpecular, string varName, byte[] data)
		{
			OutfitUtils.SetPartCompositor(mBuilder, part, partFlags, isSpecular, varName, data);
		}

		public string GetDesignPreset(CASPart part)
		{
			return mBuilder.GetDesignPresetString(part);
		}

		public KeyValuePair<string, Dictionary<string, Complate>> GetDesignPresetEntry(CASPart part)
		{
			KeyValuePair<string, Dictionary<string, Complate>> result = (KeyValuePair<string, Dictionary<string, Complate>>)mBuilder.GetDesignPresetEntry(part);
			string key = result.Key;
			if (key == null || key.Equals(""))
			{
				return new KeyValuePair<string, Dictionary<string, Complate>>("", null);
			}
			Complate value;
			if (!result.Value.TryGetValue(key, out value))
			{
				return result;
			}
			return new KeyValuePair<string, Dictionary<string, Complate>>(value.Name, OutfitUtils.CloneComplateLookup(result.Value));
		}

		public static Age AgeFromFlags(CASAgeGenderFlags ageGender)
		{
			switch (ageGender)
			{
			case CASAgeGenderFlags.Baby:
				return Sims3.SimIFace.Enums.Age.baby;
			case CASAgeGenderFlags.Toddler:
				return Sims3.SimIFace.Enums.Age.todler;
			case CASAgeGenderFlags.Child:
				return Sims3.SimIFace.Enums.Age.child;
			case CASAgeGenderFlags.Teen:
				return Sims3.SimIFace.Enums.Age.teen;
			case CASAgeGenderFlags.YoungAdult:
				return Sims3.SimIFace.Enums.Age.young_adult;
			case CASAgeGenderFlags.Adult:
				return Sims3.SimIFace.Enums.Age.adult;
			case CASAgeGenderFlags.Elder:
				return Sims3.SimIFace.Enums.Age.elder;
			default:
				return Sims3.SimIFace.Enums.Age.adult;
			}
		}

		public static bool IsMutuallyExclusiveRegion(BodyTypes bodyType)
		{
			switch (bodyType)
			{
			case BodyTypes.Hair:
			case BodyTypes.Scalp:
			case BodyTypes.FullBody:
			case BodyTypes.UpperBody:
			case BodyTypes.LowerBody:
			case BodyTypes.Shoes:
				return true;
			default:
				return false;
			}
		}

		protected void TriggerCompoundBlendChange()
		{
			mBlendComponentsUpdated = true;
		}

		protected void ExecuteMakeCategoryAppropriate(OutfitCategories category)
		{
			OutfitUtils.MakeCategoryAppropriate(mBuilder, category, mCurrentSimData);
		}

		protected string GetOutfitName(OutfitCategories category, int outfitIndex)
		{
			return FirstName + LastName + category.ToString() + outfitIndex;
		}

		protected bool BuilderIsDirty()
		{
			if (CASOperationStack.Instance.IsEmpty())
			{
				return false;
			}
			if (CASOperationStack.Instance.IsSingleEntry() && (CASOperationStack.Instance.Top() is SetPreviewSimOperation || CASOperationStack.Instance.Top() is UpdateCurrentSimOperation))
			{
				return false;
			}
			return true;
		}

		public void ExecuteSetCategory(OutfitCategories category)
		{
			ExecuteSetCategory(category, 0);
		}

		public void ExecuteSetCategory(OutfitCategories category, int index)
		{
			if (!mIsEditingTransformedWerewolf)
			{
				CommitBuilder(true, false);
			}
			int outfitCount = mCurrentSimData.GetOutfitCount(category);
			if (index >= outfitCount)
			{
				if (outfitCount == 0)
				{
					ExecuteMakeCategoryAppropriate(category);
				}
				else if (category != mCurrentOutfitCategory && !mIsEditingTransformedWerewolf)
				{
					SimOutfit outfit = mCurrentSimData.GetOutfit(category, outfitCount - 1);
					ExecuteSetOutfit(outfit);
				}
				for (int i = outfitCount; i <= index; i++)
				{
					SimOutfit outfit2 = new SimOutfit(mBuilder.CacheOutfit("CASCore.ExecuteSetOutfitIndex_copy_" + i));
					mCurrentSimData.AddOutfit(outfit2, category, false);
				}
			}
			mCurrentOutfitIndex = index;
			mCurrentOutfitCategory = category;
			SimOutfit outfit3 = mCurrentSimData.GetOutfit(category, mCurrentOutfitIndex);
			ExecuteSetOutfit(outfit3);
			mCurrentOutfitCategory = category;
			CASChangeReporter.Instance.SetCurrentOutfitCategoryAndIndex(mCurrentOutfitCategory, mCurrentOutfitIndex);
			if (OnSimOutfitCategoryChanged != null)
			{
				OnSimOutfitCategoryChanged(category);
			}
			if (OnSimOutfitIndexChanged != null)
			{
				OnSimOutfitIndexChanged(mCurrentOutfitIndex);
			}
		}

		protected void ExecuteSetOutfitIndex(int index)
		{
			CommitBuilder(true, false);
			int outfitCount = mCurrentSimData.GetOutfitCount(mCurrentOutfitCategory);
			if (index >= outfitCount)
			{
				for (int i = outfitCount; i <= index; i++)
				{
					SimOutfit outfit = new SimOutfit(mBuilder.CacheOutfit("CASCore.ExecuteSetOutfitIndex_copy_" + i));
					mCurrentSimData.AddOutfit(outfit, mCurrentOutfitCategory, false);
				}
			}
			mCurrentOutfitIndex = index;
			CASChangeReporter.Instance.SetCurrentOutfitCategoryAndIndex(mCurrentOutfitCategory, mCurrentOutfitIndex);
			SimOutfit outfit2 = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			ExecuteSetOutfit(outfit2);
			if (OnSimOutfitIndexChanged != null)
			{
				OnSimOutfitIndexChanged(mCurrentOutfitIndex);
			}
		}

		public void ExecuteSetAge(CASAgeGenderFlags newAge)
		{
			mBuilder.Age = newAge;
			OutfitUtils.ExtractOutfitUseDye(mCurrentSimData, mBuilder);
		}

		public void ExecuteSetGender(CASAgeGenderFlags newGender)
		{
			mBuilder.Gender = newGender;
		}

		public void ExecuteSetSpecies(CASAgeGenderFlags newSpecies)
		{
			mBuilder.Species = newSpecies;
		}

		protected void RestartIdle()
		{
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.RestartIdle();
			}
		}

		protected string GetCameraPoseFromMode(CameraMode camMode)
		{
			switch (camMode)
			{
			case CameraMode.face:
				return "Face_Camera";
			case CameraMode.feet:
				return "Shoe_Camera";
			default:
				return "Fullbody_Camera";
			}
		}

		protected ResourceKey GetKeyFromCompoundBlendName(string blendName)
		{
			ulong inst = ResourceUtils.HashString64(blendName);
			return new ResourceKey(inst, 85848797u, 0u);
		}

		protected ResourceKey GetKeyFromFacialBlendName(string blendName)
		{
			ulong inst = ResourceUtils.HashString64(blendName);
			return new ResourceKey(inst, 56144010u, 0u);
		}

		protected BaseBlend GetBlendFromName(string blendName)
		{
			BaseBlend baseBlend = null;
			ResourceKey resourceKey;
			if (blendName.LastIndexOf("Compound") == -1)
			{
				resourceKey = GetKeyFromFacialBlendName(blendName);
				baseBlend = new FacialBlend(resourceKey);
			}
			else
			{
				resourceKey = GetKeyFromCompoundBlendName(blendName);
				baseBlend = new CompoundBlend(resourceKey);
			}
			if (baseBlend.GetKey() == resourceKey)
			{
				return baseBlend;
			}
			return null;
		}

		protected float GetBlendAmount(string blendName)
		{
			BaseBlend blendFromName = GetBlendFromName(blendName);
			if (blendFromName != null)
			{
				return GetBlendAmount(blendFromName);
			}
			return 0f;
		}

		protected uint GetCompoundBlendRegions(CompoundBlend compoundBlend)
		{
			return OutfitUtils.GetCompoundBlendRegions(compoundBlend);
		}

		protected ResourceKey GetNudeUpperBodyKey()
		{
			ulong inst = ResourceUtils.HashString64("afTopNudePregnantBlendshape");
			return new ResourceKey(inst, 56144010u, 0u);
		}

		protected ResourceKey GetNudeLowerBodyKey()
		{
			ulong inst = ResourceUtils.HashString64("afBottomNudePregnantBlendshape");
			return new ResourceKey(inst, 56144010u, 0u);
		}

		protected ResourceKey GetNudeFeetKey()
		{
			ulong inst = ResourceUtils.HashString64("afFeetNudePregnantBlendshape");
			return new ResourceKey(inst, 56144010u, 0u);
		}

		public float GetSkinTone()
		{
			return mBuilder.SkinToneIndex;
		}

		public float GetMorphFit()
		{
			return mBuilder.MorphFit;
		}

		public float GetMorphFat()
		{
			return mBuilder.MorphFat;
		}

		public float GetMorphThin()
		{
			return mBuilder.MorphThin;
		}

		public float GetMorphPregnant()
		{
			return mBuilder.MorphSpecial;
		}

		public void ExecuteSetSkinToneIndex(float index)
		{
			if (index != GetSkinTone())
			{
				mBuilder.SkinToneIndex = index;
				if (OnDynamicUpdateCurrentSimThumbnail != null)
				{
					OnDynamicUpdateCurrentSimThumbnail();
				}
			}
		}

		public void ExecuteSetSecondaryNormalMapWeight(uint index, float weight)
		{
			if (weight != SecondaryNormalMapWeights[index])
			{
				mBuilder.SetSecondaryNormalMapWeight(index, weight);
			}
		}

		public void ExecuteSetSkinTone(ResourceKey key)
		{
			if (key != mBuilder.SkinTone)
			{
				mSkinToneKey = key;
				mBuilder.SkinTone = mSkinToneKey;
				if (OnDynamicUpdateCurrentSimThumbnail != null)
				{
					OnDynamicUpdateCurrentSimThumbnail();
				}
			}
		}

		public ResourceKey GetSkinToneResource()
		{
			return mBuilder.SkinTone;
		}

		public void SetRotation(uint textureBuilder, uint step, float rotation)
		{
			mBuilder.SetRotation(textureBuilder, step, rotation);
		}

		public void ExecuteSetMorphFit(float value)
		{
			if (value != GetMorphFit())
			{
				mBuilder.MorphFit = value;
				CASSim previewSim = PreviewSim;
				if (previewSim != null)
				{
					previewSim.SetFitness(value);
				}
			}
		}

		public void ExecuteSetMorphFat(float value)
		{
			if (value != GetMorphFat())
			{
				mBuilder.MorphFat = value;
				CASSim previewSim = PreviewSim;
				if (previewSim != null)
				{
					previewSim.SetWeight(value - GetMorphThin());
				}
			}
		}

		public void ExecuteSetMorphThin(float value)
		{
			if (value != GetMorphThin())
			{
				mBuilder.MorphThin = value;
				CASSim previewSim = PreviewSim;
				if (previewSim != null)
				{
					previewSim.SetWeight(GetMorphFat() - value);
				}
			}
		}

		public void SetMorphPregnant(float value)
		{
			if (value != GetMorphPregnant())
			{
				mBuilder.MorphSpecial = value;
			}
		}

		public void ExecuteSetNumCurls(float value)
		{
			if (value != GetNumCurls())
			{
				mBuilder.NumCurls = value;
			}
		}

		public void ExecuteSetFurMap(ResourceKey value)
		{
			if (value != GetFurMap())
			{
				mBuilder.FurMap = value;
			}
		}

		public void ExecuteSetCurlSize(float value)
		{
			if (value != GetCurlSize())
			{
				mBuilder.CurlPixelRadius = value;
			}
		}

		public static void FixBadName(CASPart part, XmlDocument presetDoc)
		{
			XmlElement documentElement = presetDoc.DocumentElement;
			if (documentElement == null)
			{
				return;
			}
			XmlNode xmlNode = documentElement.FirstChild;
			while (xmlNode != null)
			{
				XmlElement xmlElement = xmlNode as XmlElement;
				if (xmlElement == null || xmlElement.Name != "complate")
				{
					xmlNode = xmlNode.NextSibling;
					continue;
				}
				string attribute = xmlElement.GetAttribute(Complate.kNameAttribute);
				if (attribute == "rgbMaskStandard")
				{
					attribute = "CasRgbMask";
					xmlElement.SetAttribute(Complate.kNameAttribute, attribute);
				}
				xmlNode = xmlNode.NextSibling;
			}
		}

		public void BuildPartCompositors(CASPart part, Complate objectComplate)
		{
			OutfitUtils.BuildPartCompositors(mBuilder, part, objectComplate);
		}

		public void RegisterPatternKeys(CASPart part, Complate topComplate)
		{
			OutfitUtils.RegisterPatternKeys(mBuilder, part, topComplate);
		}

		public bool ShareOutfit(string packageName, string description, ulong uniformComponents)
		{
			return mBuilder.ShareOutfit(packageName, description, uniformComponents);
		}

		protected void ExecuteApplyPresetEntryToPart(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset)
		{
			OutfitUtils.ApplyPresetEntryToPart(mBuilder, part, preset);
			if (OnPresetAppliedToPart != null)
			{
				string presetStringFromPresetEntry = OutfitUtils.GetPresetStringFromPresetEntry(preset);
				OnPresetAppliedToPart(part, presetStringFromPresetEntry);
			}
			ExecuteUpdateHairColors(part.BodyType);
		}

		protected void ExecuteApplyPresetStringToPart(CASPart part, string preset)
		{
			OutfitUtils.ApplyPresetStringToPart(mBuilder, part, preset);
			if (OnPresetAppliedToPart != null)
			{
				OnPresetAppliedToPart(part, preset);
			}
			ExecuteUpdateHairColors(part.BodyType);
		}

		protected void ExecuteUpdateHairColors(BodyTypes bodyType)
		{
			ExecuteUpdateHairColors(bodyType, mBuilder, mCurrentSimData);
		}

		public static void ExecuteUpdateHairColors(BodyTypes bodyType, SimBuilder builder, SimDescriptionCore descCore)
		{
			switch (bodyType)
			{
			case BodyTypes.Eyebrows:
				OutfitUtils.InjectEyeBrowHairColor(builder, descCore.EyebrowColor.ActiveColor);
				return;
			case BodyTypes.BodyHairUpperChest:
			case BodyTypes.BodyHairStomach:
			case BodyTypes.BodyHairLowerBack:
			case BodyTypes.BodyHairUpperBack:
			case BodyTypes.BodyHairFullBack:
			case BodyTypes.BodyHairForearms:
			case BodyTypes.BodyHairCalves:
			case BodyTypes.BodyHairFeet:
				OutfitUtils.InjectBodyHairColor(builder, descCore.BodyHairColor.ActiveColor);
				return;
			case BodyTypes.PetTail:
			{
				SimDescription simDescription3 = descCore as SimDescription;
				if (simDescription3 != null)
				{
					HorseManager horseManager3 = simDescription3.PetManager as HorseManager;
					if (horseManager3 != null)
					{
						OutfitUtils.InjectHairColor(builder, horseManager3.ActiveTailHairColors, bodyType);
					}
				}
				return;
			}
			case BodyTypes.PetMane:
			{
				SimDescription simDescription = descCore as SimDescription;
				if (simDescription != null)
				{
					HorseManager horseManager = simDescription.PetManager as HorseManager;
					if (horseManager != null)
					{
						OutfitUtils.InjectHairColor(builder, horseManager.ActiveManeHairColors, bodyType);
					}
				}
				return;
			}
			case BodyTypes.PetHooves:
			{
				SimDescription simDescription2 = descCore as SimDescription;
				if (simDescription2 != null)
				{
					HorseManager horseManager2 = simDescription2.PetManager as HorseManager;
					if (horseManager2 != null)
					{
						OutfitUtils.InjectHairColor(builder, horseManager2.ActiveHoofHairColors, bodyType);
					}
				}
				return;
			}
			case BodyTypes.PetBeard:
			{
				SimDescription simDescription4 = descCore as SimDescription;
				if (simDescription4 != null)
				{
					HorseManager horseManager4 = simDescription4.PetManager as HorseManager;
					if (horseManager4 != null)
					{
						OutfitUtils.InjectHairColor(builder, horseManager4.ActiveUnicornBeardHairColors, bodyType);
					}
				}
				return;
			}
			case BodyTypes.PeltLayer:
				return;
			}
			Color[] array = new Color[4]
			{
				default(Color),
				default(Color),
				default(Color),
				default(Color)
			};
			GeneticColor[] array2 = ((bodyType == BodyTypes.Beard) ? descCore.FacialHairColors : descCore.HairColors);
			for (int i = 0; i < 4; i++)
			{
				array[i] = array2[i].ActiveColor;
			}
			OutfitUtils.InjectHairColor(builder, array, bodyType);
			if (bodyType == BodyTypes.Hair)
			{
				if (descCore.BeardUsesHairColor)
				{
					OutfitUtils.InjectHairColor(builder, array, BodyTypes.Beard);
				}
				if (descCore.EyebrowsUseHairColor)
				{
					OutfitUtils.InjectEyeBrowHairColor(builder, array[2]);
				}
				if (descCore.BodyHairUsesHairColor)
				{
					OutfitUtils.InjectBodyHairColor(builder, array[2]);
				}
			}
		}

		public void ExecuteAddTrait(TraitNames traitGuid)
		{
			ExecuteAddTrait(traitGuid, false);
		}

		public void ExecuteAddTrait(TraitNames traitGuid, bool isHidden)
		{
			if (CurrentTraitManager.AddElement(traitGuid, isHidden))
			{
				mTraitUpdate = true;
				CASSim previewSim = PreviewSim;
				if (previewSim != null)
				{
					previewSim.SetTrait(traitGuid, mBuilder.Gender, mBuilder.Age, mBuilder.Species);
				}
				if (IsVegetarian())
				{
					ChangeFavoriteFoodToVegetarian();
				}
			}
		}

		public void ExecuteRemoveTrait(TraitNames traitGuid)
		{
			CurrentTraitManager.RemoveElement(traitGuid);
			mTraitUpdate = true;
		}

		public void ExecuteSetTraits(List<TraitNames> traits, bool playTraitAnimation, bool keepSpecialOccultTraits)
		{
			if (keepSpecialOccultTraits)
			{
				CurrentTraitManager.RemoveAllNonOccultTraitsForCAS();
			}
			else
			{
				CurrentTraitManager.RemoveAllElements();
			}
			foreach (TraitNames trait2 in traits)
			{
				Trait traitFromDictionary = TraitManager.GetTraitFromDictionary(trait2);
				CurrentTraitManager.AddElement(trait2, traitFromDictionary.IsHidden);
			}
			if (playTraitAnimation && traits.Count > 0)
			{
				Random random = new Random();
				int index = random.Next(traits.Count);
				TraitNames trait = traits[index];
				CASSim previewSim = PreviewSim;
				if (previewSim != null)
				{
					previewSim.SetTrait(trait, mBuilder.Gender, mBuilder.Age, mBuilder.Species);
				}
			}
			mTraitUpdate = true;
			if (IsVegetarian())
			{
				ChangeFavoriteFoodToVegetarian();
			}
		}

		public void ExecuteRemoveAllTraits()
		{
			CurrentTraitManager.RemoveAllElements();
			mTraitUpdate = true;
		}

		public List<Trait> GetTraits()
		{
			return GetTraits(mCurrentSimData);
		}

		public List<Trait> GetTraits(SimDescriptionCore desc)
		{
			return new List<Trait>(desc.TraitManager.List);
		}

		private void ChangeFavoriteFoodToVegetarian()
		{
			IRecipe recipe = GetRecipe(FavoriteFoodType);
			if (recipe != null && (recipe.IsVegetarian || recipe.HasVegetarianAlternative))
			{
				return;
			}
			List<FavoriteFoodType> list = new List<FavoriteFoodType>();
			Array installedFavoriteFoodList = CASCharacter.GetInstalledFavoriteFoodList();
			for (int i = 1; i < installedFavoriteFoodList.Length - 1; i++)
			{
				FavoriteFoodType favoriteFoodType = (FavoriteFoodType)installedFavoriteFoodList.GetValue(i);
				IRecipe recipe2 = GetRecipe(favoriteFoodType);
				if (recipe2 != null && (recipe2.IsVegetarian || recipe2.HasVegetarianAlternative))
				{
					list.Add(favoriteFoodType);
				}
			}
			int index = RandomUtil.GetInt(list.Count - 1);
			ExecuteSetFavoriteFood(list[index]);
		}

		public void ExecuteSetFavoriteFood(FavoriteFoodType food)
		{
			mCurrentSimData.mFavouriteFoodType = food;
			if (FavoritesUpdated != null)
			{
				FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
			}
		}

		public void ExecuteSetFavoriteMusic(FavoriteMusicType music)
		{
			mCurrentSimData.mFavouriteMusicType = music;
			if (FavoritesUpdated != null)
			{
				FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
			}
		}

		public void ExecuteSetFavoriteColor(Color color)
		{
			mCurrentSimData.mFavouriteColor = color;
			if (FavoritesUpdated != null)
			{
				FavoritesUpdated(FavoriteMusicType, FavoriteFoodType, FavoriteColor);
			}
		}

		public void ExecuteSetSign(Zodiac zodiac)
		{
			mCurrentSimData.Zodiac = zodiac;
			if (SignUpdated != null)
			{
				SignUpdated(Zodiac);
			}
		}

		public void ExecuteVoiceVariation(VoiceVariationType voice)
		{
			mCurrentSimData.VoiceVariation = voice;
		}

		public void ExecuteSetPitch(float value)
		{
			mCurrentSimData.VoicePitchModifier = value;
		}

		public bool OutfitMatchesSim(SimOutfit outfit)
		{
			if (mBuilder.Age != (outfit.AgeGenderSpecies & mBuilder.Age))
			{
				return false;
			}
			if (mBuilder.Gender != (outfit.AgeGenderSpecies & mBuilder.Gender))
			{
				return false;
			}
			return true;
		}

		public List<CASPart> GetWornParts(BodyTypes bodyType)
		{
			if (mBuilder == null)
			{
				return new List<CASPart>();
			}
			return mBuilder.GetWornParts(bodyType);
		}

		public uint GetForgivingCategoryMask(OutfitCategories category)
		{
			if ((category & OutfitUtils.GetHumanPrimaryOutfitCategories()) != 0)
			{
				return (uint)category;
			}
			return (uint)(category | OutfitCategories.Everyday);
		}

		public void AdjustAvailableCategoriesForCASMode(ref uint categories)
		{
			if (mCASMode == CASMode.Stylist)
			{
				categories |= 1024u;
			}
		}

		public ArrayList GetVisibleCASParts(BodyTypes bodyType)
		{
			return GetVisibleCASParts(bodyType, GetForgivingCategoryMask(mCurrentOutfitCategory));
		}

		public ArrayList GetVisibleCASParts(BodyTypes bodyType, uint categories)
		{
			int count = mCasParts.Count;
			AdjustAvailableCategoriesForCASMode(ref categories);
			ArrayList arrayList = new ArrayList();
			for (int i = 0; i < count; i++)
			{
				CASPart part = (CASPart)mCasParts[i];
				if (part.BodyType == bodyType && OutfitUtils.PartMatchesSim(mBuilder, categories, part))
				{
					arrayList.Add(mCasParts[i]);
				}
			}
			return arrayList;
		}

		public ArrayList GetUnicornCASParts(BodyTypes bodyType, bool isChild)
		{
			ArrayList arrayList = new ArrayList();
			ResourceKey resourceKey = ResourceKey.kInvalidResourceKey;
			string text = (isChild ? "c" : "a");
			switch (bodyType)
			{
			case BodyTypes.PetMane:
				resourceKey = new ResourceKey(ResourceUtils.HashString64(text + "hManeLongUnicorn"), 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
				break;
			case BodyTypes.PetHooves:
				resourceKey = new ResourceKey(ResourceUtils.HashString64(text + "hUnicornHoovesHair"), 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
				break;
			case BodyTypes.PetTail:
				resourceKey = new ResourceKey(ResourceUtils.HashString64(text + "hUnicornTail"), 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
				break;
			}
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				CASPart cASPart = new CASPart(resourceKey);
				arrayList.Add(cASPart);
			}
			return arrayList;
		}

		public CASPart GetCASPartForKey(ulong instanceId)
		{
			int count = mCasParts.Count;
			for (int i = 0; i < count; i++)
			{
				CASPart result = (CASPart)mCasParts[i];
				if (result.Key.InstanceId == instanceId)
				{
					return result;
				}
			}
			return default(CASPart);
		}

		protected void ExecuteApplyHueShiftPelt(Dictionary<ResourceKey, Vector3[]> sourceHSVs, CASPart basePart, Vector3 targetHSV)
		{
			Vector3 oldHSV = sourceHSVs[basePart.Key][0];
			foreach (KeyValuePair<ResourceKey, Vector3[]> sourceHSV in sourceHSVs)
			{
				CASPart part = new CASPart(sourceHSV.Key);
				ApplyShiftPelt(part, sourceHSV.Value, oldHSV, targetHSV);
			}
			if (OnPresetAppliedToPart != null)
			{
				OnPresetAppliedToPart(basePart, "");
			}
		}

		private void ApplyShiftPelt(CASPart part, Vector3[] HSVs, Vector3 oldHSV, Vector3 targetHSV)
		{
			KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
			Complate value = null;
			if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
			{
				Vector3 clampMax = new Vector3(1f, 1f, 1f);
				for (int i = 1; i <= 4; i++)
				{
					string variableName = "Color" + i;
					Complate.Variable variable = value.FindVariable(variableName);
					if (variable != null)
					{
						Vector3 vector = HSVs[i - 1];
						Vector3 a = targetHSV - oldHSV + vector;
						if (oldHSV.y < 0.1f && vector.y > 0.1f)
						{
							a.x = vector.x + (targetHSV.x - oldHSV.x) * oldHSV.y;
						}
						if (vector.y < 0.1f && targetHSV.y > 0.1f)
						{
							a.x = targetHSV.x;
						}
						if (a.x > 1f)
						{
							a.x--;
						}
						else if (a.x < 0f)
						{
							a.x++;
						}
						Vector3 hsv = Vector3.Clamp(a, Vector3.Zero, clampMax);
						Vector3 vector2 = CompositorUtil.ColorShifter.HsvToColor(hsv);
						string value2 = vector2.x + "," + vector2.y + "," + vector2.z + ",1";
						variable.Value = value2;
					}
				}
				value.Process();
			}
			string presetString = CompositorUtil.GetPresetString(patternsFromCASPart);
			OutfitUtils.ApplyPresetStringToPart(mBuilder, part, presetString);
		}

		public static Vector3[] ExtractPeltColors(CASPart part)
		{
			KeyValuePair<string, Dictionary<string, Complate>> patternsFromCASPart = CompositorUtil.GetPatternsFromCASPart(part);
			Vector3[] array = new Vector3[4];
			Complate value = null;
			if (patternsFromCASPart.Value.TryGetValue(patternsFromCASPart.Key, out value))
			{
				for (int i = 1; i <= 4; i++)
				{
					string variableName = "Color" + i;
					Complate.Variable variable = value.FindVariable(variableName);
					if (variable != null)
					{
						string[] array2 = variable.Value.Split(',');
						Color c = new Color((int)(float.Parse(array2[0]) * 255f), (int)(float.Parse(array2[1]) * 255f), (int)(float.Parse(array2[2]) * 255f));
						array[i - 1] = CompositorUtil.ColorShifter.ColorToHsv(CompositorUtil.ColorToVector3(c));
					}
				}
			}
			return array;
		}

		public uint GetModelHandle(ref bool bBuilderExists)
		{
			if (mBuilder != null)
			{
				bBuilderExists = true;
				return mBuilder.ModelHandle;
			}
			bBuilderExists = false;
			return 0u;
		}

		public uint GetModelHandle()
		{
			bool bBuilderExists = false;
			return GetModelHandle(ref bBuilderExists);
		}

		public bool IsModelBuilt()
		{
			return !mRequestModelDirty;
		}

		public static bool BodyTypeCanHaveMultiples(BodyTypes bodyTypes)
		{
			switch (bodyTypes)
			{
			case BodyTypes.Moles:
			case BodyTypes.Freckles:
			case BodyTypes.AgeWeathering:
			case BodyTypes.Tattoo:
			case BodyTypes.TattooTemplate:
			case BodyTypes.PeltLayer:
				return true;
			default:
				return false;
			}
		}

		public uint GetSimBuilderHandle()
		{
			if (mBuilder != null)
			{
				return mBuilder.SimBuilderHandle;
			}
			return 0u;
		}

		public ArrayList GetArchetypeBlendsForRegion(FacialBlend.FacialRegions region, bool unnamedOnly)
		{
			int count = mFacialBlends.Count;
			ArrayList arrayList = new ArrayList();
			for (int i = 0; i < count; i++)
			{
				FacialBlend facialBlend = mFacialBlends[i] as FacialBlend;
				if (facialBlend != null && AffectsRegion(facialBlend, (uint)region) && facialBlend.BlendType == FacialBlend.BlendTypes.Archetype && (!unnamedOnly || !mRegisteredBlends.ContainsKey(facialBlend.GetKey())))
				{
					arrayList.Add(facialBlend);
				}
			}
			return arrayList;
		}

		public void SimsVisible(bool visible)
		{
			CASUtils.SimsVisibleInCAS(visible);
		}

		public bool EditingExistingSim()
		{
			return mSimDescEditExisting != null;
		}

		public static List<CASController.BreedOutfit> GetBreedOutfitList(CASAgeGenderFlags species)
		{
			return sBreedOutfitDict[species];
		}

		protected void DestroyHousehold()
		{
			if (mSimDescEditExisting == null && mHouseholdScriptHandle.IsValid)
			{
				Simulator.DestroyObject(mHouseholdScriptHandle);
				mHouseholdScriptHandle = Simulator.kBadObjectGuid;
			}
		}

		protected void PropagatePhysicalProperties(bool bSimSave)
		{
			if (mBuilder.Species != CASAgeGenderFlags.Human)
			{
				if (mCurrentOutfitCategory != OutfitCategories.Naked)
				{
					if (mBuilder.Species == CASAgeGenderFlags.Horse)
					{
						if ((mCurrentOutfitCategory & OutfitCategories.PrimaryHorseCategories) == 0)
						{
							return;
						}
					}
					else if (mCurrentOutfitCategory != OutfitCategories.Everyday)
					{
						return;
					}
				}
			}
			else if ((mCurrentOutfitCategory & OutfitUtils.GetHumanPrimaryOutfitCategories()) == 0)
			{
				return;
			}
			BodyTypes[] array2;
			if (mbMakeUpNeedsPropagation)
			{
				BodyTypes[] array = new BodyTypes[24]
				{
					BodyTypes.Hair,
					BodyTypes.Scalp,
					BodyTypes.Face,
					BodyTypes.FullBody,
					BodyTypes.UpperBody,
					BodyTypes.LowerBody,
					BodyTypes.Shoes,
					BodyTypes.Necklace,
					BodyTypes.Earrings,
					BodyTypes.LeftEarring,
					BodyTypes.RightEarring,
					BodyTypes.Glasses,
					BodyTypes.Bracelet,
					BodyTypes.Ring,
					BodyTypes.Gloves,
					BodyTypes.Socks,
					BodyTypes.Armband,
					BodyTypes.LeftGarter,
					BodyTypes.RightGarter,
					BodyTypes.PetBlanket,
					BodyTypes.PetBreastCollar,
					BodyTypes.PetCollar,
					BodyTypes.PetCollar,
					BodyTypes.PetSaddle
				};
				array2 = array;
			}
			else
			{
				BodyTypes[] array3 = new BodyTypes[29]
				{
					BodyTypes.Hair,
					BodyTypes.Scalp,
					BodyTypes.Face,
					BodyTypes.FullBody,
					BodyTypes.UpperBody,
					BodyTypes.LowerBody,
					BodyTypes.Shoes,
					BodyTypes.Necklace,
					BodyTypes.Earrings,
					BodyTypes.LeftEarring,
					BodyTypes.RightEarring,
					BodyTypes.Glasses,
					BodyTypes.Bracelet,
					BodyTypes.Ring,
					BodyTypes.Gloves,
					BodyTypes.Socks,
					BodyTypes.Armband,
					BodyTypes.LeftGarter,
					BodyTypes.RightGarter,
					BodyTypes.PetBlanket,
					BodyTypes.PetBreastCollar,
					BodyTypes.PetCollar,
					BodyTypes.PetCollar,
					BodyTypes.PetSaddle,
					BodyTypes.EyeShadow,
					BodyTypes.EyeLiner,
					BodyTypes.Blush,
					BodyTypes.FirstFace,
					BodyTypes.CostumeMakeup
				};
				array2 = array3;
			}
			mbMakeUpNeedsPropagation = false;
			ArrayList arrayList = ArrayList.Adapter(array2);
			CASPart part = default(CASPart);
			string presetString = "";
			bool flag = false;
			List<CASPart> wornParts = mBuilder.GetWornParts(BodyTypes.Hair);
			if (wornParts.Count > 0 && (mbHairNeedsPropagation || (mSimDescEditExisting == null && (mSelectedHairPart.Key == ResourceKey.kInvalidResourceKey || (mSelectedHairPart.Key != wornParts[0].Key && mSelectedHairPart.NakedKey != wornParts[0].Key)))))
			{
				flag = true;
				mSelectedHairPart = wornParts[0];
				mSelectedHairPartPreset = mBuilder.GetDesignPresetString(mSelectedHairPart);
				ResourceKey nakedKey = OutfitUtils.GetNakedKey(mSelectedHairPart);
				if (nakedKey == mSelectedHairPart.Key)
				{
					part = mSelectedHairPart;
					presetString = mSelectedHairPartPreset;
				}
				else
				{
					part = new CASPart(nakedKey);
					presetString = CASUtils.PartDataGetDefaultPreset(nakedKey);
				}
			}
			mbHairNeedsPropagation = false;
			OutfitCategories[] array4 = new OutfitCategories[8]
			{
				OutfitCategories.Career,
				OutfitCategories.Formalwear,
				OutfitCategories.Athletic,
				OutfitCategories.Swimwear,
				OutfitCategories.Sleepwear,
				OutfitCategories.Everyday,
				OutfitCategories.Naked,
				OutfitCategories.Outerwear
			};
			OutfitCategories[] array5 = array4;
			if (mBuilder.Species == CASAgeGenderFlags.Horse)
			{
				OutfitCategories[] array6 = new OutfitCategories[5]
				{
					OutfitCategories.Jumping,
					OutfitCategories.Racing,
					OutfitCategories.Everyday,
					OutfitCategories.Bridle,
					OutfitCategories.Naked
				};
				array5 = array6;
			}
			OutfitCategories[] array7 = array5;
			foreach (OutfitCategories outfitCategories in array7)
			{
				if (outfitCategories == OutfitCategories.Outerwear && !GameUtils.IsInstalled(ProductVersion.EP8))
				{
					continue;
				}
				int num = -1;
				object[] array8 = mCurrentSimData.GetOutfits(outfitCategories).ToArray();
				foreach (object obj in array8)
				{
					num++;
					SimOutfit simOutfit = obj as SimOutfit;
					if (!PropagateHairStyles && mBuilder.Species == CASAgeGenderFlags.Human)
					{
						CASPart[] parts = simOutfit.Parts;
						for (int k = 0; k < parts.Length; k++)
						{
							CASPart cASPart = parts[k];
							if (cASPart.BodyType == BodyTypes.Hair)
							{
								if (outfitCategories == OutfitCategories.Everyday && part.Key == ResourceKey.kInvalidResourceKey && (cASPart.CategoryFlags & 1) == 0)
								{
									part = new CASPart(OutfitUtils.GetNakedKey(cASPart));
									presetString = CASUtils.PartDataGetDefaultPreset(part.Key);
								}
								else if ((cASPart.CategoryFlags & 1) != 0 && outfitCategories != OutfitCategories.Naked)
								{
									part = cASPart;
									presetString = simOutfit.GetPartPreset(cASPart.Key);
								}
							}
						}
					}
					mCurrentSimData.RemoveOutfit(outfitCategories, 0, false);
					if (outfitCategories == mCurrentOutfitCategory && num == mCurrentOutfitIndex)
					{
						mCurrentSimData.AddOutfit(simOutfit, outfitCategories, false);
						continue;
					}
					if (mSimDescEditExisting != null && mSimDescEditExisting.OccupationAsPerformanceCareer != null && outfitCategories == OutfitCategories.Career && num == 0)
					{
						mCurrentSimData.AddOutfit(simOutfit, outfitCategories, false);
						continue;
					}
					simOutfit.Uncache();
					if (mBuilder.Age != (simOutfit.AgeGenderSpecies & CASAgeGenderFlags.AgeMask) || mBuilder.Gender != (simOutfit.AgeGenderSpecies & CASAgeGenderFlags.GenderMask))
					{
						continue;
					}
					mBuilder.RemoveParts(array2);
					CASPart[] parts2 = simOutfit.Parts;
					for (int l = 0; l < parts2.Length; l++)
					{
						CASPart part2 = parts2[l];
						if (part2.BodyType == BodyTypes.Hair)
						{
							if (flag && (mCurrentSimData.PropagateHairStyle || outfitCategories == OutfitCategories.Naked))
							{
								if (outfitCategories == OutfitCategories.Naked)
								{
									mBuilder.AddPart(part);
									mBuilder.SetPartPreset(part.Key, null, presetString);
								}
								else if (OutfitUtils.PartMatchesSim(mBuilder, (uint)outfitCategories, mSelectedHairPart))
								{
									mBuilder.AddPart(mSelectedHairPart);
									mBuilder.SetPartPreset(mSelectedHairPart.Key, null, mSelectedHairPartPreset);
								}
								else if (mSelectedHairPart.NakedKey != ResourceKey.kInvalidResourceKey)
								{
									mBuilder.AddPart(new CASPart(mSelectedHairPart.NakedKey));
									mBuilder.SetPartPreset(mSelectedHairPart.NakedKey, null, CASUtils.PartDataGetDefaultPreset(mSelectedHairPart.NakedKey));
								}
								else
								{
									mBuilder.AddPart(part2);
									string partPreset = simOutfit.GetPartPreset(part2.Key);
									if (partPreset != null)
									{
										mBuilder.SetPartPreset(part2.Key, null, partPreset);
									}
								}
							}
							else
							{
								mBuilder.AddPart(part2);
								string partPreset2 = simOutfit.GetPartPreset(part2.Key);
								if (partPreset2 != null)
								{
									mBuilder.SetPartPreset(part2.Key, null, partPreset2);
								}
							}
							ExecuteUpdateHairColors(BodyTypes.Hair);
						}
						else if (arrayList.Contains(part2.BodyType))
						{
							mBuilder.AddPart(part2);
							OutfitUtils.ApplyPresetStringToPart(mBuilder, part2, simOutfit.GetPartPreset(part2.Key));
						}
					}
					OutfitUtils.MakeCategoryAppropriate(mBuilder, outfitCategories, mCurrentSimData);
					ResourceKey key = mBuilder.CacheOutfit("CASCore.PropagatePhysicalProperties_" + GetOutfitName(outfitCategories, num), bSimSave);
					mCurrentSimData.AddOutfit(new SimOutfit(key), outfitCategories);
				}
			}
			BodyTypes[] types = Enum.GetValues(typeof(BodyTypes)) as BodyTypes[];
			mBuilder.RemoveParts(types);
			SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			if (outfit != null)
			{
				CASPart[] parts3 = outfit.Parts;
				for (int m = 0; m < parts3.Length; m++)
				{
					CASPart part3 = parts3[m];
					mBuilder.AddPart(part3);
					OutfitUtils.ApplyPresetStringToPart(mBuilder, part3, outfit.GetPartPreset(part3.Key));
				}
			}
		}

		protected string GetAgePrefix()
		{
			return OutfitUtils.GetAgePrefix(mBuilder.Age);
		}

		protected string GetGenderPrefix()
		{
			return OutfitUtils.GetGenderPrefix(mBuilder.Gender);
		}

		protected void ExecuteSetBlendAmount(FacialBlend blend, float amount)
		{
			mBuilder.SetFacialBlend(blend.GetKey(), amount);
		}

		protected void ExecuteAddPart(CASPart part)
		{
			mBuilder.AddPart(part);
			if (part.BodyType == BodyTypes.Hair)
			{
				mbHairNeedsPropagation = true;
			}
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.AddPart(part.BodyType);
			}
			if (OnCASPartAdded != null)
			{
				OnCASPartAdded(part);
			}
		}

		protected void ExecuteRemovePart(CASPart part)
		{
			mBuilder.RemovePart(part);
			if (OnCASPartRemoved != null)
			{
				OnCASPartRemoved(part);
			}
		}

		protected void CleanBuilder()
		{
			if (mBuilder != null)
			{
				mBuilder.Dispose();
				mBuilder = null;
			}
		}

		protected void SetDefaultBuilderValues()
		{
			uint value = 2048u;
			GameUtils.GetConfigValue("CASRenderTargetSize", ref value);
			mBuilder.TextureSize = value;
			mBuilder.SkinTone = mSkinToneKey;
			mBuilder.Age = mDefaultAge;
			mBuilder.Gender = mDefaultGender;
			mBuilder.Species = mDefaultSpecies;
		}

		protected bool SlotWorn(BodyTypes bodyType)
		{
			return mBuilder.GetWornParts(bodyType).Count > 0;
		}

		protected void ClearBuilder()
		{
			OutfitUtils.ClearPreservedUniforms();
			mBuilder.Clear(false);
		}

		protected void ExecuteSetOutfitWithEvent(SimOutfit outfit)
		{
			ExecuteSetOutfit(outfit);
			if (OnSimOutfitIndexChanged != null)
			{
				OnSimOutfitIndexChanged(mCurrentOutfitIndex);
			}
		}

		protected void ExecuteSetOutfit(SimOutfit outfit)
		{
			if (outfit.GetComponents() == ulong.MaxValue)
			{
				ClearBuilder();
			}
			OutfitUtils.SetOutfit(mBuilder, outfit, mCurrentSimData);
		}

		protected void MakeAgeAppropriate()
		{
			OutfitUtils.MakeAgeAppropriate(mBuilder, mCurrentOutfitCategory, mCurrentSimData);
		}

		protected void MakeGenderAppropriate(SimDescriptionCore simDesc)
		{
			OutfitUtils.MakeGenderAppropriate(mBuilder, mCurrentOutfitCategory, mCurrentSimData);
		}

		protected void MakeGenderAppropriate(SimDescriptionCore simDesc, OutfitCategories category)
		{
			OutfitUtils.MakeGenderAppropriate(mBuilder, category, mCurrentSimData);
		}

		protected void MakeSpeciesAppropriate(SimDescriptionCore simDesc)
		{
			OutfitUtils.MakeSpeciesAppropriate(mBuilder, mCurrentOutfitCategory, mCurrentSimData);
		}

		protected CASPart GetRandomPart(BodyTypes bodyRegion)
		{
			ArrayList visibleCASParts = GetVisibleCASParts(bodyRegion);
			if (visibleCASParts.Count == 0)
			{
				return default(CASPart);
			}
			CASPart result = (CASPart)visibleCASParts[0];
			for (int i = 0; i < 100; i++)
			{
				int index = RandomUtil.GetInt(visibleCASParts.Count - 1);
				result = (CASPart)visibleCASParts[index];
				if (((uint)result.BodyType & (uint)mCurrentOutfitCategory) != 0)
				{
					break;
				}
			}
			return result;
		}

		protected bool AffectsRegion(FacialBlend blend, uint regions)
		{
			return 0 != (regions & blend.GetRegionFlags());
		}

		protected float DoLerpCameraPose(string basePose, string closeUpPose, float zoom, float zoomDelta)
		{
			mToLerpCamera = false;
			uint basePoseHash = ResourceUtils.HashString32(basePose);
			uint closeUpPoseHash = ResourceUtils.HashString32(closeUpPose);
			float num = CASUtils.SetCameraPose(basePoseHash, closeUpPoseHash, zoom, zoomDelta, mLerp);
			if (num < 0f)
			{
				return num;
			}
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.UseSitPosture = mbUseSitPosture && Species != CASAgeGenderFlags.Horse;
				previewSim.Zoom = num;
			}
			return num;
		}

		protected void SetCameraOffset(float x, float y, float z)
		{
			CASUtils.SetCameraOffset(x, y, z);
		}

		protected void SaveOutfit(string name)
		{
			mBuilder.SaveOutfit(name);
		}

		protected uint GetHeadRegions()
		{
			return 640u;
		}

		protected uint GetFacialRegionFromName(string name)
		{
			string text = name.ToLower();
			foreach (FacialBlend.PresetFacialRegions value in Enum.GetValues(typeof(FacialBlend.PresetFacialRegions)))
			{
				if (text.StartsWith(value.ToString().ToLower()))
				{
					return (uint)value;
				}
			}
			return 0u;
		}

		protected void AddSimToHousehold()
		{
			string firstName = FirstName;
			if (firstName != null)
			{
				if (firstName.Length > 0 && firstName[0] == '!')
				{
					SaveOutfit(FirstName.Substring(1));
				}
				else if (firstName.Length > 0 && firstName[0] == '#')
				{
					mBuilder.SaveSkinTonePreset(FirstName.Substring(1));
				}
			}
			SimDescription simDescription = CreateSimDescription(false);
			CloneOutfits(simDescription, mCurrentSimData);
			simDescription.IsGhost = ((SimDescription)mCurrentSimData).IsGhost;
			if (simDescription == null)
			{
				return;
			}
			if (!mHouseholdScriptHandle.IsValid)
			{
				mHouseholdScriptHandle = Household.Create().ObjectId;
			}
			if (!mHouseholdScriptHandle.IsValid)
			{
				return;
			}
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			if (proxy != null)
			{
				Household household = proxy.Target as Household;
				household.Add(simDescription);
				PreviewSimIndex = household.NumMembers - 1;
				mCurrentSimData = simDescription;
				if (PreviewSim != null && mCurrentSimData != null)
				{
					SetCurrentOccultTypeWithoutUpdate(CurrentOccultType);
				}
			}
		}

		protected void UpdateCurrentSim(bool bAllCategories)
		{
			if (mIsEditingTransformedWerewolf && bAllCategories)
			{
				DoExitEditWerewolfMode();
			}
			if (!mHouseholdScriptHandle.IsValid || mEditSimIndex < 0)
			{
				return;
			}
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			if (mEditSimIndex >= household.CurrentMembers.Count)
			{
				return;
			}
			Household.Member member = household.CurrentMembers[mEditSimIndex];
			if (member.mSimDescription != null)
			{
				if (Age == CASAgeGenderFlags.Toddler && (mCurrentOutfitCategory == OutfitCategories.Athletic || mCurrentOutfitCategory == OutfitCategories.Swimwear))
				{
					ExecuteSetCategory(OutfitCategories.Everyday);
				}
				CompleteSimDescription(bAllCategories, false);
				member.mSimDescription.UpdateFromOutfit(mCurrentOutfitCategory);
				switch (CurrentOccultType)
				{
				case OccultTypes.Ghost:
					member.mSimDescription.IsGhost = true;
					member.mSimDescription.SetDeathStyle(GhostDeathType, true);
					break;
				case OccultTypes.None:
				case OccultTypes.Vampire:
				case OccultTypes.Unicorn:
				case OccultTypes.Genie:
				case OccultTypes.Werewolf:
				case OccultTypes.Fairy:
				case OccultTypes.Witch:
					member.mSimDescription.IsGhost = false;
					member.mSimDescription.SetDeathStyle(SimDescription.DeathType.None, true);
					break;
				}
			}
		}

		protected void SaveSimToWorld()
		{
			if (mSimDescEditExisting == null)
			{
				return;
			}
			bool resetIndex = true;
			if (CASMode == CASMode.Mermaid)
			{
				CommitBuilder(false, false);
				SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
				OccultMermaid.ExtractScalesColorsAndSaveToSupernaturalData(mSimDescEditExisting, outfit);
				OccultMermaid.ExtractBraTopColorsAndSaveToSupernaturalData(mSimDescEditExisting, outfit);
				OutfitCategories categoriesToSkipOver = (OutfitCategories)655360u;
				mSimDescEditExisting.ApplyBodyTypeToAllOutfits(outfit, 33554432uL, "MermaidScales", null, categoriesToSkipOver);
			}
			else
			{
				CompleteSimDescription(true, false);
				if (mUseTempSimDesc)
				{
					mSimDescEditExisting.Set(mCurrentSimData);
					CloneOutfits(mSimDescEditExisting, mCurrentSimData);
					mSimDescEditExisting.SetBodyShape(mCurrentSimData.Weight, mCurrentSimData.Fitness);
				}
				mSimDescEditExisting.UpdateFromOutfit(mCurrentOutfitCategory);
				if (mCASMode == CASMode.Stylist)
				{
					resetIndex = false;
					if (mSimDescEditExisting.CreatedSim != null)
					{
						if (mInWorldSimOverrideOutfitCategory != OutfitCategories.None)
						{
							mSimDescEditExisting.CreatedSim.SwitchToOutfitWithoutSpin(mInWorldSimOverrideOutfitCategory, mInWorldSimOverrideOutfitIndex);
						}
						else
						{
							mSimDescEditExisting.CreatedSim.SwitchToOutfitWithoutSpin(mCurrentOutfitCategory, mCurrentOutfitIndex);
						}
					}
				}
				mInWorldSimOverrideOutfitCategory = OutfitCategories.None;
				mInWorldSimOverrideOutfitIndex = 0;
			}
			Sim createdSim = mSimDescEditExisting.CreatedSim;
			if (createdSim == null)
			{
				return;
			}
			createdSim.RefreshCurrentOutfit(resetIndex);
			createdSim.FlagSet(Sim.SimFlags.CurrentOutfitCanHaveSuntan, SimTemperature.CanSimCurrentOutfitHaveSuntan(createdSim));
			DreamsAndPromisesManager dreamsAndPromisesManager = createdSim.DreamsAndPromisesManager;
			if (dreamsAndPromisesManager != null)
			{
				ActiveDreamNode lifetimeWishNode = dreamsAndPromisesManager.LifetimeWishNode;
				if (lifetimeWishNode != null && mSimDescEditExisting.LifetimeWish != lifetimeWishNode.PrimitiveId)
				{
					dreamsAndPromisesManager.TryAddLifetimeWish();
				}
			}
		}

		protected void ReplaceSim(int indexToReplace, SimDescription simDesc)
		{
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			if (indexToReplace < household.CurrentMembers.Count)
			{
				Household.Member member = household.CurrentMembers[indexToReplace];
				member.mSimDescription.Set(simDesc);
				mCurrentSimData = member.mSimDescription;
			}
			if (mCurrentSimData == null)
			{
				mCurrentSimData = new SimDescriptionCore();
			}
			if (mCurrentSimData.GetOutfitCount(OutfitCategories.Everyday) > 0)
			{
				SimOutfit outfit = mCurrentSimData.GetOutfit(OutfitCategories.Everyday, 0);
				mCurrentOutfitCategory = OutfitCategories.Everyday;
				ExecuteSetAge(outfit.AgeGenderSpecies & CASAgeGenderFlags.AgeMask);
				ExecuteSetGender(outfit.AgeGenderSpecies & CASAgeGenderFlags.GenderMask);
				ExecuteSetSpecies(outfit.AgeGenderSpecies & CASAgeGenderFlags.SpeciesMask);
				ExecuteSetOutfit(outfit);
				CASChangeReporter.Instance.SetCurrentOutfitCategoryAndIndex(mCurrentOutfitCategory, mCurrentOutfitIndex);
				InitializeHairColor();
				InitializeBeardColor();
				InitializeEyeColor();
				InitializeFavorites();
			}
			household.CurrentMembers.Update();
		}

		protected SimDescription GetSimDescription(int index)
		{
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			return household.CurrentMembers[index].mSimDescription;
		}

		protected SimDescription CreateSimDescription(bool bSimSave)
		{
			CompleteSimDescription(true, bSimSave);
			return new SimDescription(mCurrentSimData);
		}

		protected SimDescription LoadSimDescription(ResourceKey simDescKey, ref ResourceKeyContentCategory category)
		{
			SimDescription simDescription = new SimDescription();
			if (!DownloadContent.ImportSimDescription(simDescKey, simDescription, ref category))
			{
				return null;
			}
			return simDescription;
		}

		protected void LoadSim(ResourceKey simDescKey)
		{
			ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
			SimDescription simDescription = LoadSimDescription(simDescKey, ref category);
			if (simDescription != null)
			{
				SetSimDescription(simDescription);
			}
		}

		protected GeneticColor[] InitHairColors(GeneticColor[] hairColors, int index)
		{
			foreach (GeneticColor gc in hairColors)
			{
				InitHairColor(gc, index, false);
				index++;
			}
			return hairColors;
		}

		protected GeneticColor InitHairColor(GeneticColor gc, int index, bool overrideChannel)
		{
			bool flag = GetAge() == CASAgeGenderFlags.Elder;
			if (overrideChannel)
			{
				index = 4;
			}
			if (flag && mBuilder.Species == CASAgeGenderFlags.Human)
			{
				gc.DyeColor = gc.ActiveColor;
				if (!gc.UseDye)
				{
					gc.Genetic = Genetics.BrownVeryDark[index];
				}
				gc.UseDye = true;
			}
			else
			{
				gc.BaseColor = gc.ActiveColor;
				gc.DyeColor = Genetics.GrayMedium[index];
				gc.UseDye = false;
			}
			if ((gc.DyeColor.ARGB & 0xFFFFFF) == 0 && !flag)
			{
				if (overrideChannel)
				{
					gc.DyeColor = mCurrentSimData.HairColors[2].Dye;
				}
				else
				{
					gc.DyeColor = Genetics.GrayMedium[index];
				}
			}
			if ((gc.Genetic.ARGB & 0xFFFFFF) == 0 && flag)
			{
				if (overrideChannel)
				{
					gc.Genetic = mCurrentSimData.HairColors[2].Genetic;
				}
				else
				{
					gc.Genetic = Genetics.BrownVeryDark[index];
				}
			}
			return gc;
		}

		protected void InitializeHairColor()
		{
			mCurrentSimData.HairColors = InitHairColors(mCurrentSimData.HairColors, 0);
			bool eyebrowsUseHairColor = EyebrowsUseHairColor;
			EyebrowsUseHairColor = false;
			mCurrentSimData.EyebrowColor = InitHairColor(mCurrentSimData.EyebrowColor, 0, true);
			EyebrowsUseHairColor = eyebrowsUseHairColor;
			bool bodyHairUseHairColor = BodyHairUseHairColor;
			BodyHairUseHairColor = false;
			mCurrentSimData.BodyHairColor = InitHairColor(mCurrentSimData.BodyHairColor, 0, true);
			BodyHairUseHairColor = bodyHairUseHairColor;
			SimDescription simDescription = mCurrentSimData as SimDescription;
			if (simDescription != null && simDescription.IsHorse)
			{
				HorseManager horseManager = simDescription.PetManager as HorseManager;
				if (horseManager != null)
				{
					horseManager.ManeHairColors = InitHairColors(horseManager.ManeHairColors, 0);
					horseManager.TailHairColors = InitHairColors(horseManager.TailHairColors, 0);
					horseManager.HoofHairColors = InitHairColors(horseManager.HoofHairColors, 0);
				}
			}
			mSelectedHairPart.Key = ResourceKey.kInvalidResourceKey;
		}

		protected void InitializeBeardColor()
		{
			GetAge();
			bool beardUsesHairColor = BeardUsesHairColor;
			BeardUsesHairColor = false;
			mCurrentSimData.FacialHairColors = InitHairColors(mCurrentSimData.FacialHairColors, 5);
			BeardUsesHairColor = beardUsesHairColor;
		}

		protected void InitializeFavorites()
		{
			Array installedFavoriteMusicList = CASCharacter.GetInstalledFavoriteMusicList();
			bool flag = false;
			foreach (object item in installedFavoriteMusicList)
			{
				if ((FavoriteMusicType)item == mCurrentSimData.mFavouriteMusicType)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				do
				{
					mCurrentSimData.mFavouriteMusicType = (FavoriteMusicType)installedFavoriteMusicList.GetValue(RandomUtil.GetInt(0, installedFavoriteMusicList.Length - 1));
				}
				while (mCurrentSimData.mFavouriteMusicType == FavoriteMusicType.Custom);
			}
			flag = false;
			installedFavoriteMusicList = CASCharacter.GetInstalledFavoriteFoodList();
			foreach (object item2 in installedFavoriteMusicList)
			{
				if ((FavoriteFoodType)item2 == mCurrentSimData.mFavouriteFoodType)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				mCurrentSimData.mFavouriteFoodType = (FavoriteFoodType)installedFavoriteMusicList.GetValue(RandomUtil.GetInt(0, installedFavoriteMusicList.Length - 1));
			}
		}

		protected void SetCASRoom(SimDescription simDesc)
		{
			if (simDesc.IsEP11Bot)
			{
				mCASRoomGeoState = "CABRoom";
			}
			else if (simDesc.IsHuman)
			{
				mCASRoomGeoState = "CASRoom";
			}
			else
			{
				mCASRoomGeoState = "CAPRoom";
			}
		}

		protected void SetSimDescription(SimDescription simDesc)
		{
			if (mUseTempSimDesc)
			{
				mCurrentSimData = new SimDescription(simDesc);
				(mCurrentSimData as SimDescription).CopyGhostInfo(simDesc);
			}
			else
			{
				mCurrentSimData = simDesc;
			}
			if (mCurrentSimData == null)
			{
				mCurrentSimData = new SimDescriptionCore();
			}
			if (mLoadedSimOutfitCategory == OutfitCategories.None)
			{
				if (mCurrentSimData.GetOutfitCount(OutfitCategories.Everyday) > 0)
				{
					mCurrentOutfitCategory = OutfitCategories.Everyday;
					mCurrentOutfitIndex = 0;
				}
				else if (mCurrentSimData.GetOutfitCount(OutfitCategories.Formalwear) > 0)
				{
					mCurrentOutfitCategory = OutfitCategories.Formalwear;
					mCurrentOutfitIndex = 0;
				}
			}
			else
			{
				mCurrentOutfitCategory = mLoadedSimOutfitCategory;
				mCurrentOutfitIndex = mLoadedSimOutfitIndex;
			}
			if (mUseTempSimDesc)
			{
				CloneOutfits(simDesc, mCurrentSimData);
			}
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.SetBaseBodyState(mCurrentSimData.Weight, mCurrentSimData.Fitness);
			}
			ExecuteSetOutfit(mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex));
			if (CASMode == CASMode.Mermaid)
			{
				CommitBuilder(false, false);
				string text;
				switch (simDesc.Age)
				{
				case CASAgeGenderFlags.Toddler:
					text = "p";
					break;
				case CASAgeGenderFlags.Child:
					text = "c";
					break;
				case CASAgeGenderFlags.Teen:
					text = "t";
					break;
				case CASAgeGenderFlags.Elder:
					text = "e";
					break;
				default:
					text = "a";
					break;
				}
				text = ((!simDesc.IsFemale) ? (text + "m") : (text + "f"));
				text += "CASMermaid";
				SimOutfit outfit;
				if (OutfitUtils.TryGenerateSimOutfit(text, ProductVersion.EP10, out outfit))
				{
					if (simDesc.IsFemale && simDesc.TeenOrAbove)
					{
						CASMermaidData cASMermaidData = simDesc.SupernaturalData as CASMermaidData;
						if (cASMermaidData != null && cASMermaidData.BraTopColors.Length > 0)
						{
							ResourceKey key = OccultMermaid.UpdateOutfitColors(simDesc, outfit, BodyTypes.UpperBody, cASMermaidData.BraTopColors);
							outfit = new SimOutfit(key);
						}
					}
					ExecuteSetOutfit(outfit);
				}
			}
			CASChangeReporter.Instance.SetCurrentOutfitCategoryAndIndex(mCurrentOutfitCategory, mCurrentOutfitIndex);
			InitializeHairColor();
			InitializeBeardColor();
			InitializeEyeColor();
			InitializeFavorites();
			SetCASRoom(simDesc);
		}

		protected void CloneOutfits(SimDescriptionCore source, SimDescriptionCore dest)
		{
			dest.Outfits.Clear();
			dest.ClearSpecialOutfitIndices();
			foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
			{
				if (dest.SupernaturalData != null && dest.SupernaturalData.OccultType == OccultTypes.Robot && value != OutfitCategories.Everyday)
				{
					continue;
				}
				switch (value)
				{
				case OutfitCategories.Supernatural:
				{
					ArrayList outfits2 = source.GetOutfits(value);
					if (outfits2.Count > 0)
					{
						SimOutfit outfit2 = outfits2[0] as SimOutfit;
						dest.AddOutfit(outfit2, value);
					}
					break;
				}
				case OutfitCategories.Special:
				{
					int totalSpecialOutfitsIndexed = source.TotalSpecialOutfitsIndexed;
					for (int j = 0; j < totalSpecialOutfitsIndexed; j++)
					{
						uint specialOutfitKeyForIndex = source.GetSpecialOutfitKeyForIndex(j);
						SimOutfit specialOutfit = source.GetSpecialOutfit(specialOutfitKeyForIndex);
						if (specialOutfit != null && specialOutfit.IsValid)
						{
							int specialOutfitIndexFromKey = source.GetSpecialOutfitIndexFromKey(specialOutfitKeyForIndex);
							ExecuteSetOutfit(specialOutfit);
							SimOutfit outfit3 = new SimOutfit(mBuilder.CacheOutfit("CASCore.CloneOutfits_" + GetOutfitName(value, specialOutfitIndexFromKey)));
							dest.AddSpecialOutfit(outfit3, specialOutfitKeyForIndex);
						}
					}
					break;
				}
				default:
				{
					ArrayList outfits = source.GetOutfits(value);
					for (int i = 0; i < outfits.Count; i++)
					{
						ExecuteSetOutfit(outfits[i] as SimOutfit);
						SimOutfit outfit = new SimOutfit(mBuilder.CacheOutfit("CASCore.CloneOutfits_" + GetOutfitName(value, i)));
						dest.AddOutfit(outfit, value);
					}
					break;
				}
				case OutfitCategories.All:
				case OutfitCategories.None:
				case OutfitCategories.PrimaryCategories:
				case OutfitCategories.PrimaryHorseCategories:
				case OutfitCategories.CategoryMask:
					break;
				}
			}
			ExecuteSetOutfit(dest.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex));
			SimDescription simDescription = dest as SimDescription;
			if (simDescription != null)
			{
				PetManager petManager = simDescription.PetManager;
				simDescription.Init(dest.GetOutfit(OutfitCategories.Everyday, 0));
				simDescription.PetManager = petManager;
			}
		}

		protected void CommitBuilder(bool bAllCategories, bool bSimSave)
		{
			SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			if (!BuilderIsDirty() && !bSimSave && outfit != null)
			{
				return;
			}
			ResourceKey key = mBuilder.CacheOutfit("CASCore.CommitBuilder_" + GetOutfitName(mCurrentOutfitCategory, mCurrentOutfitIndex), bSimSave);
			SimOutfit outfit2 = new SimOutfit(key);
			mCurrentSimData.AddOutfit(outfit2, mCurrentOutfitCategory, true);
			if (mCurrentOutfitCategory == OutfitCategories.Career)
			{
				mCurrentSimData.CareerOutfitIndex = mCurrentOutfitIndex;
			}
			if (outfit != null)
			{
				outfit.Uncache();
				outfit = null;
				mCurrentSimData.RemoveOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex + 1, false);
				for (int i = 0; i < mCurrentOutfitIndex; i++)
				{
					SimOutfit simOutfit = mCurrentSimData.RemoveOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex, false);
					if (mCurrentOutfitCategory == OutfitCategories.Career)
					{
						simOutfit.CareerUserFlag = true;
					}
					mCurrentSimData.AddOutfit(simOutfit, mCurrentOutfitCategory, true);
				}
			}
			bool flag = bAllCategories || bSimSave;
			if (flag & !GetSingleton().IsEditingMannequin)
			{
				PropagatePhysicalProperties(bSimSave);
			}
		}

		protected void SaveHousehold()
		{
			if (mSimDescEditExisting == null && mHouseholdScriptHandle.IsValid)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				Household household = proxy.Target as Household;
				household.SetName(mHouseholdNameToSave);
				EventTracker.SendEvent(new HouseholdUpdateEvent(EventTypeId.kHouseholdCreated, household));
				ulong selectedBinContentId = BinModel.Singleton.AddToExportBin(household);
				PlayFlowModel.Singleton.SelectedBinContentId = selectedBinContentId;
				GenerateHouseholdThumbnails();
				household.Destroy();
				mHouseholdScriptHandle = ObjectGuid.InvalidObjectGuid;
			}
		}

		protected void DestroyPreviewSim()
		{
			if (mPreviewSimScriptHandle != Simulator.kBadObjectGuid)
			{
				World.RemoveObjectFromObjectManager(mPreviewSimScriptHandle);
				Simulator.DestroyObject(mPreviewSimScriptHandle);
				mPreviewSimScriptHandle = Simulator.kBadObjectGuid;
			}
			mSimDescEditExisting = null;
			mHouseholdNameToSave = null;
			mLoadedSimOutfitCategory = OutfitCategories.None;
			mLoadedSimOutfitIndex = 0;
			mInWorldSimOverrideOutfitCategory = OutfitCategories.None;
			mInWorldSimOverrideOutfitIndex = 0;
		}

		protected void DestroyCASRoom()
		{
			if (mCASRoom != null)
			{
				mCASRoom.Destroy();
				mCASRoom = null;
				if (mCABRoomVFX != null)
				{
					mCABRoomVFX.Stop(VisualEffect.TransitionType.HardTransition);
					mCABRoomVFX.Dispose();
					mCABRoomVFX = null;
				}
			}
		}

		protected void MakeCASRoom()
		{
			CASMode cASMode = mCASMode;
			if (cASMode != CASMode.Stylist)
			{
				mCASRoom = GlobalFunctions.CreateObjectOutOfWorld("CASRoom");
			}
			else if (mIsEditingUniform)
			{
				mCASRoom = GlobalFunctions.CreateObjectOutOfWorld("CASRoom");
			}
			else
			{
				mCASRoom = GlobalFunctions.CreateObjectOutOfWorld("CASRoomStylist", ProductVersion.EP2, null, null);
			}
			if (mCASRoom is FailureObject)
			{
				mCASRoom = null;
			}
			if (mCASRoom != null)
			{
				mCASRoom.SetPosition(mPosition);
				mBuilder.SetupCASRoomObject(mCASRoom.ObjectId);
				mCASRoom.AddToWorld();
				if (mCASMode == CASMode.CreateABot)
				{
					World.ObjectSetGeometryVisibilityState(mCASRoom.ObjectId, "CABRoom");
					mCABRoomVFX = VisualEffect.Create("ep11CabRoom_CAS");
					mCABRoomVFX.ParentTo(mCASRoom, Slot.FXJoint_0);
					mCABRoomVFX.Start();
				}
				else if (mCASMode != CASMode.Stylist || mIsEditingUniform)
				{
					World.ObjectSetGeometryVisibilityState(mCASRoom.ObjectId, "CASRoom");
				}
			}
		}

		protected void MakePreviewSim()
		{
			uint modelHandle = GetModelHandle();
			if (modelHandle == 0)
			{
				return;
			}
			Hashtable hashtable = new Hashtable();
			ResourceKey rigKeyForAgeGenderSpecies = CASUtils.GetRigKeyForAgeGenderSpecies(Age | Gender | Species);
			hashtable["modelPtr"] = modelHandle;
			hashtable["scriptClass"] = "Sims3.Gameplay.CAS.CASSim";
			hashtable["rigKey"] = rigKeyForAgeGenderSpecies;
			hashtable["enableSimPoseProcessing"] = 1u;
			hashtable["animationRunsInRealtime"] = 1u;
			hashtable["canHaveFur"] = 1u;
			hashtable["slotKey"] = new ResourceKey(rigKeyForAgeGenderSpecies.InstanceId, 3540272417u, 0u);
			ResourceKey prototypeKey = GlobalFunctions.CreateProductKey("CASSim");
			mPreviewSimScriptHandle = Simulator.CreateObject(prototypeKey, hashtable);
			if (!mPreviewSimScriptHandle.IsValid)
			{
				return;
			}
			IScriptProxy proxy = Simulator.GetProxy(mPreviewSimScriptHandle);
			ObjectGuid objectId = proxy.ObjectId;
			mBuilder.AttachToSceneObject(objectId);
			Sims3.SimIFace.Objects.SetPosition(objectId, mPosition);
			if (mSimDescEditExisting != null)
			{
				if (mSimDescEditExisting.IsGhost)
				{
					uint deathStyle = (uint)mSimDescEditExisting.DeathStyle;
					World.ObjectSetGhostState(objectId, deathStyle, (uint)mSimDescEditExisting.AgeGenderSpecies);
				}
				else if (mSimDescEditExisting.IsVampire)
				{
					World.ObjectSetVisualOverride(objectId, eVisualOverrideTypes.Vampire, null);
				}
				else if (mSimDescEditExisting.IsAlien)
				{
					World.ObjectSetVisualOverride(objectId, eVisualOverrideTypes.Alien, null);
				}
			}
			World.AddObjectToObjectManager(mPreviewSimScriptHandle);
		}

		protected void UpdateCASRoom()
		{
			if (mCASRoom != null && mCASMode != CASMode.Stylist && mCASMode != CASMode.CreateABot)
			{
				World.ObjectSetGeometryVisibilityState(mCASRoom.ObjectId, mCASRoomGeoState);
			}
		}

		internal void ClearOperationStack()
		{
			CASOperationStack.Instance.RequestClearStack();
		}

		public void RandomizeName()
		{
			bool flag = Gender == CASAgeGenderFlags.Male;
			WorldName currentWorld = GameUtils.GetCurrentWorld();
			if (CurrentOccultType == OccultTypes.Robot)
			{
				FirstName = SimUtils.GetRandomRobotGivenName(flag);
				LastName = SimUtils.GetRandomRobotFamilyName();
				return;
			}
			if (Species == CASAgeGenderFlags.Human || Species == CASAgeGenderFlags.None)
			{
				FirstName = SimUtils.GetRandomGivenName(flag, currentWorld);
			}
			else
			{
				FirstName = SimUtils.GetRandomPetName(flag, Species, true);
			}
			LastName = SimUtils.GetRandomFamilyName(currentWorld);
		}

		public string GetLocalizedFullName(string firstName, string lastName)
		{
			return SimDescription.GetLocalizedFullName(firstName, lastName);
		}

		protected void CompleteSimDescription(bool bAllCategories, bool bSimSave)
		{
			CommitBuilder(bAllCategories, bSimSave);
			if (bAllCategories)
			{
				mCurrentSimData.RemoveOutfits(OutfitCategories.Singed, true);
				bool flag = false;
				SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, 0);
				foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
				{
					switch (value)
					{
					case OutfitCategories.All:
					case OutfitCategories.None:
					case OutfitCategories.PrimaryCategories:
					case OutfitCategories.PrimaryHorseCategories:
					case OutfitCategories.Special:
					case OutfitCategories.Supernatural:
					case OutfitCategories.CategoryMask:
						continue;
					}
					if (((mBuilder.Species == CASAgeGenderFlags.Human && (value & OutfitUtils.GetHumanPrimaryOutfitCategories()) != 0) || (mBuilder.Species == CASAgeGenderFlags.Horse && (value & OutfitCategories.PrimaryHorseCategories) != 0) || (value & (OutfitCategories)3u) != 0) && mCurrentSimData.GetOutfitCount(value) == 0)
					{
						flag = true;
						OutfitUtils.MakeCategoryAppropriate(mBuilder, value, mCurrentSimData);
						SimOutfit outfit2 = new SimOutfit(mBuilder.CacheOutfit("CASCore.CompleteSimDescription_" + GetOutfitName(value, 0)));
						mCurrentSimData.AddOutfit(outfit2, value);
					}
				}
				if (flag)
				{
					BodyTypes[] types = Enum.GetValues(typeof(BodyTypes)) as BodyTypes[];
					mBuilder.RemoveParts(types);
					CASPart[] parts = outfit.Parts;
					for (int i = 0; i < parts.Length; i++)
					{
						CASPart part = parts[i];
						mBuilder.AddPart(part);
						OutfitUtils.ApplyPresetStringToPart(mBuilder, part, outfit.GetPartPreset(part.Key));
					}
				}
			}
			mCurrentSimData.ForceSetBodyShape(mBuilder.MorphFat, mBuilder.MorphFit, mBuilder.MorphThin, mBuilder.MorphSpecial);
		}

		protected bool SetPreviewSim(int index, bool toClone)
		{
			if (!mHouseholdScriptHandle.IsValid)
			{
				return false;
			}
			if (index == -1)
			{
				return false;
			}
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			if (index >= household.CurrentMembers.Count)
			{
				return false;
			}
			Household.Member member = household.CurrentMembers[index];
			if (toClone)
			{
				mCurrentSimData = new SimDescription(member.mSimDescription);
				CloneOutfits(member.mSimDescription, mCurrentSimData);
			}
			else
			{
				SetCASRoom(member.mSimDescription);
				mCurrentSimData = member.mSimDescription;
			}
			if (mCurrentSimData == null)
			{
				mCurrentSimData = new SimDescriptionCore();
			}
			mLastOccultType = CurrentOccultType;
			PreviewSim.StopAnimations();
			if (mCurrentSimData.GetOutfitCount(OutfitCategories.Everyday) > 0)
			{
				mCurrentOutfitCategory = OutfitCategories.Everyday;
				SimOutfit outfit = mCurrentSimData.GetOutfit(OutfitCategories.Everyday, 0);
				ExecuteSetAge(outfit.AgeGenderSpecies & CASAgeGenderFlags.AgeMask);
				ExecuteSetGender(outfit.AgeGenderSpecies & CASAgeGenderFlags.GenderMask);
				ExecuteSetSpecies(outfit.AgeGenderSpecies & CASAgeGenderFlags.SpeciesMask);
				ExecuteSetOutfit(outfit);
				CASChangeReporter.Instance.SetCurrentOutfitCategoryAndIndex(mCurrentOutfitCategory, mCurrentOutfitIndex);
				InitializeHairColor();
				InitializeBeardColor();
				RequestClearStack();
				if (CurrentOccultType == OccultTypes.Fairy && mCurrentSimData != null && mCurrentSimData.SupernaturalData != null)
				{
					PreviewSim.SetWingType(CurrentWingType);
					PreviewSim.SetWingColor(CurrentWingColor);
				}
				return true;
			}
			return false;
		}

		protected void CreatePersonasList()
		{
			if (sPersonasList != null)
			{
				return;
			}
			sPersonasList = new List<PersonaInfo>();
			XmlDbData xmlDbData = XmlDbData.ReadData("Personas");
			XmlDbTable xmlDbTable = xmlDbData.Tables["Personas"];
			foreach (XmlDbRow row in xmlDbTable.Rows)
			{
				string text = row["Name"];
				text = "Gameplay/Excel/Personas/Personas:" + text;
				string text2 = row["Description"];
				if (text2 != string.Empty)
				{
					text2 = "Gameplay/Excel/Personas/Personas:" + text2;
				}
				List<ITraitEntryInfo> list = new List<ITraitEntryInfo>();
				for (int i = 0; i < 5; i++)
				{
					string text3 = row["Trait" + (i + 1)];
					if (text3 != string.Empty)
					{
						TraitNames guid = TraitManager.sTraitEnumValues.ParseEnumValue(text3);
						Trait traitFromDictionary = TraitManager.GetTraitFromDictionary(guid);
						list.Add(traitFromDictionary);
					}
				}
				string name = row["IconFilename"];
				PersonaInfo item = new PersonaInfo(text, text2, list, ResourceKey.CreatePNGKey(name, 0u));
				sPersonasList.Add(item);
			}
		}

		private SimBuilder CreateGeneticsSimBuilder(SimDescription simDesc)
		{
			SimOutfit outfit = simDesc.GetOutfit(OutfitCategories.Everyday, 0);
			SimBuilder simBuilder = new SimBuilder();
			simBuilder.UseCompression = true;
			simBuilder.TextureSize = 256u;
			simBuilder.Clear();
			simBuilder.Age = simDesc.Age;
			simBuilder.Gender = simDesc.Gender;
			simBuilder.Species = simDesc.Species;
			simBuilder.SkinTone = simDesc.SkinToneKey;
			simBuilder.SkinToneIndex = simDesc.SkinToneIndex;
			simBuilder.SetSecondaryNormalMapWeights(simDesc.SecondaryNormalMapWeights);
			CASPart[] parts = outfit.Parts;
			CASPart[] array = parts;
			for (int i = 0; i < array.Length; i++)
			{
				CASPart cASPart = array[i];
				simBuilder.AddPart(cASPart.Key);
			}
			SimOutfit.BlendInfo[] blends = outfit.Blends;
			SimOutfit.BlendInfo[] array2 = blends;
			for (int j = 0; j < array2.Length; j++)
			{
				SimOutfit.BlendInfo blendInfo = array2[j];
				simBuilder.SetFacialBlend(blendInfo.key, blendInfo.amount);
			}
			simBuilder.BuildModel(0);
			return simBuilder;
		}

		private void CallRemoveOutfitEvent()
		{
			if (OnSimOutfitRemoved != null)
			{
				OnSimOutfitRemoved();
			}
		}

		private string RemoveWhitespace(string str)
		{
			if (str == null)
			{
				return null;
			}
			string text = (string)str.Clone();
			text.Replace(" ", "");
			text.Replace("\t", "");
			text.Replace("\n", "");
			text.Replace("\r", "");
			return text;
		}

		private void SetupSupernaturalData(OccultTypes occultType, bool isInHousehold)
		{
			if (mCurrentSimData == null)
			{
				return;
			}
			if (occultType == OccultTypes.None)
			{
				mCurrentSimData.RemoveSupernaturalData();
			}
			else if (CurrentOccultType != occultType)
			{
				mCurrentSimData.RemoveSupernaturalData();
				mCurrentSimData.AddSupernaturalData(occultType);
			}
			if (isInHousehold && mHouseholdScriptHandle.IsValid)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				Household household = proxy.Target as Household;
				if (household.CurrentMembers[PreviewSimIndex].mSimDescription != null)
				{
					household.CurrentMembers[PreviewSimIndex].mSimDescription.IsGhost = occultType == OccultTypes.Ghost;
				}
			}
			SimDescription simDescription = mCurrentSimData as SimDescription;
			if (simDescription != null)
			{
				simDescription.IsGhost = occultType == OccultTypes.Ghost;
			}
			if (occultType != OccultTypes.Werewolf)
			{
				mCurrentSimData.RemoveOutfit(OutfitCategories.Supernatural, 0, true);
			}
		}

		private void SetupSupernaturalData(bool useCurrent)
		{
			if (CurrentOccultType != CurrentOccultType)
			{
				mCurrentSimData.RemoveSupernaturalData();
				mCurrentSimData.AddSupernaturalData(CurrentOccultType);
			}
			CASGhostData cASGhostData = mCurrentSimData.SupernaturalData as CASGhostData;
		}

		public void RequestSetOriginalRobot()
		{
			RequestUpdateCurrentSim(true);
			RequestCacheRobot();
		}

		private void RequestCacheRobot()
		{
			CASOperationStack.Instance.Push(new CacheRobotForRestoreOp());
		}

		public void RequestRestoreOriginalRobot()
		{
			RequestLoadSim(mOriginalRobot, true, true);
			RequestSetOccultType(OccultTypes.Robot);
			RequestClearStack();
		}

		public void ToggleFacialAnimation()
		{
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.ToggleFacialAnimation();
			}
		}

		public void TriggerAdvancedModeAnimation()
		{
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.EnterAdvancedAnim();
			}
		}

		public static CASLogic GetSingleton()
		{
			if (sSingleton == null)
			{
				sSingleton = new CASLogic();
				Simulator.AddObject(sSingleton);
			}
			return sSingleton;
		}

		public void GenerateHouseholdThumbnails()
		{
			if (mHouseholdScriptHandle.IsValid)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				Household household = proxy.Target as Household;
				ThumbnailHelper.CacheSimAtlasesForHousehold(household);
				ThumbnailManager.GenerateHouseholdThumbnail(household.HouseholdId, household.HouseholdId, ThumbnailSizeMask.Large);
			}
		}

		public ScriptExecuteType Init(bool postLoad)
		{
			World.EnableCustomLightRigging(true);
			OutfitUtils.ParsePatternComplates();
			return ScriptExecuteType.Task;
		}

		public void Stop()
		{
			Deactivate();
		}

		public void Dispose()
		{
			if (this == sSingleton)
			{
				sSingleton = null;
			}
			CleanBuilder();
			DestroyPreviewSim();
			DestroyCASRoom();
		}

		public static void Shutdown()
		{
			if (sSingleton != null)
			{
				sSingleton.mShuttingDown = true;
				Simulator.DestroyObject(sSingleton.Proxy.ObjectId);
			}
		}

		public void Load(Stream stream)
		{
		}

		public void Save(Stream stream)
		{
		}

		public void OnReset()
		{
		}

		private void InitUI()
		{
			mCurrentSimOffset = 0f;
			CASController.LoadFullCASMode();
		}

		private void LoadDB()
		{
			mCasParts.Clear();
			PartSearch partSearch = new PartSearch();
			foreach (CASPart item2 in partSearch)
			{
				bool flag = false;
				if (!HiddenInCAS)
				{
					flag = true;
				}
				else if ((item2.CategoryFlags & 0x1000000) == 0)
				{
					flag = true;
				}
				else if (ActiveWardrobeContains(item2))
				{
					flag = true;
				}
				else if (mCASMode == CASMode.Stylist && (item2.CategoryFlags & 0x400) != 0)
				{
					flag = true;
				}
				else if (PassportChallenges.Instance.IsObjectUnlocked(item2.Key))
				{
					flag = true;
				}
				if (flag)
				{
					mCasParts.Add(item2);
				}
			}
			mCasParts.Sort(new CASPartBodyIndexCompare());
			mFacialBlends.Clear();
			KeySearch keySearch = new KeySearch(56144010u);
			foreach (ResourceKey item3 in keySearch)
			{
				mFacialBlends.Add(new FacialBlend(item3));
			}
			mFurBlends.Clear();
			KeySearch keySearch2 = new KeySearch(2480425025u);
			foreach (ResourceKey item4 in keySearch2)
			{
				mFurBlends.Add(new FacialBlend(item4));
			}
			mSkinTonePresets.Clear();
			KeySearch keySearch3 = new KeySearch(1919433749u);
			foreach (ResourceKey item5 in keySearch3)
			{
				mSkinTonePresets.Add(CASUtils.GetSkinTonePreset(item5));
			}
			mSkinToneRamps.Clear();
			KeySearch keySearch4 = new KeySearch(55867754u);
			foreach (ResourceKey item6 in keySearch4)
			{
				ResourceKey item = (mSkinToneKey = item6);
				mSkinToneRamps.Add(item);
			}
			LoadPetBreedsXML();
			partSearch.Reset();
		}

		public static void LoadPetBreedsXML()
		{
			sBreedOutfitDict = new Dictionary<CASAgeGenderFlags, List<CASController.BreedOutfit>>();
			if (!GameUtils.IsInstalled(ProductVersion.EP5))
			{
				return;
			}
			List<CASController.BreedOutfit> list = null;
			CASController.BreedOutfit breedOutfit = null;
			uint num = ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5);
			XmlReader xmlReader = Simulator.ReadXml("CAPPetBreeds");
			while (xmlReader.Read())
			{
				if (xmlReader.NodeType != XmlNodeType.Element)
				{
					continue;
				}
				switch (xmlReader.Name)
				{
				case "Species":
				{
					string attribute5 = xmlReader.GetAttribute("type");
					if (!string.IsNullOrEmpty(attribute5))
					{
						CASAgeGenderFlags key2 = (CASAgeGenderFlags)Enum.Parse(typeof(CASAgeGenderFlags), attribute5, true);
						if (list != null)
						{
							list.Sort(BreedComparison);
						}
						list = new List<CASController.BreedOutfit>();
						sBreedOutfitDict.Add(key2, list);
					}
					break;
				}
				case "Breed":
				{
					string attribute3 = xmlReader.GetAttribute("outfitName");
					string attribute4 = xmlReader.GetAttribute("localizationID");
					if (!string.IsNullOrEmpty(attribute3) && !string.IsNullOrEmpty(attribute4))
					{
						ResourceKey key = ResourceKey.CreateOutfitKey(attribute3, num);
						if (!World.ResourceExists(key))
						{
							breedOutfit = null;
							break;
						}
						breedOutfit = new CASController.BreedOutfit(attribute3, attribute4);
						list.Add(breedOutfit);
					}
					break;
				}
				case "Coat":
				{
					if (breedOutfit == null)
					{
						break;
					}
					string attribute = xmlReader.GetAttribute("coatName");
					string attribute2 = xmlReader.GetAttribute("outfit");
					bool result;
					if (string.IsNullOrEmpty(attribute) || !bool.TryParse(attribute2, out result))
					{
						break;
					}
					if (result)
					{
						ResourceKey resourceKey = ResourceKey.CreateOutfitKey(attribute, num);
						if (World.ResourceExists(resourceKey))
						{
							breedOutfit.CoatKeys.Add(resourceKey);
						}
						break;
					}
					ulong inst = ResourceUtils.HashString64(attribute);
					ResourceKey resourceKey2 = new ResourceKey(inst, 3735196956u, num);
					if (World.ResourceExists(resourceKey2))
					{
						breedOutfit.CoatKeys.Add(resourceKey2);
					}
					break;
				}
				}
			}
			if (list != null)
			{
				list.Sort(BreedComparison);
			}
		}

		public void ExtractOutfitHairColor()
		{
			OutfitUtils.ExtractOutfitHairColor(mCurrentSimData, mBuilder);
		}

		public void SaveBlendPreset(string packageName)
		{
			if (packageName != null)
			{
				uint num = GetFacialRegionFromName(packageName);
				if (num == 0)
				{
					num = uint.MaxValue;
				}
				mBuilder.SaveCompoundBlend(num, packageName);
			}
		}

		public void SavePartPreset(CASPart part, string presetName)
		{
			if (presetName != null)
			{
				mBuilder.SavePartPreset(part.Key, presetName, mBuilder.GetDesignPresetString(part));
			}
		}

		public List<CASController.BreedOutfit> GetPetBreeds(CASAgeGenderFlags species)
		{
			if (sBreedOutfitDict != null && sBreedOutfitDict.ContainsKey(species))
			{
				return new List<CASController.BreedOutfit>(sBreedOutfitDict[species]);
			}
			return null;
		}

		private bool SetPosition()
		{
			mPosition.Set(0f, -1000f, 0f);
			CASUtils.CASCamera(true);
			CASUtils.SetCameraOffset(mPosition.x, mPosition.y, mPosition.z);
			RequestLerpCamera(mBaseCameraPose, mCloseUpCameraPose, mZoom, 0f, CASCameraLerp.NoLerp, false);
			return true;
		}

		private bool Initialize()
		{
			World.SetLightingValues(LightTuning.PushValues);
			mActive = true;
			mbFirstTimeAfterInit = true;
			mLastBuiltSimOutfit = null;
			if (!SetPosition())
			{
				return false;
			}
			CASOperationStack.Instance.Reset();
			bool flag = false;
			if (mCASMode == CASMode.EditABot)
			{
				flag = true;
				mCASMode = CASMode.CreateABot;
			}
			mAnimationClock = StopWatch.Create(StopWatch.TickStyles.Seconds);
			mAnimationClock.Start();
			LoadDB();
			CleanBuilder();
			mBuilder = new SimBuilder();
			MakeCASRoom();
			SetDefaultBuilderValues();
			mCurrentOutfitIndex = 0;
			if (mSimDescEditExisting != null && mCASMode == CASMode.CreateABot)
			{
				if (!flag)
				{
					if (!SetRandomRobotSimDescription(CASAgeGenderFlags.Adult | mDefaultSimBinGender | mDefaultSpecies))
					{
						OutfitUtils.AddMissingParts(mBuilder, mCurrentOutfitCategory | (OutfitCategories)0x200000u, mCurrentSimData);
					}
				}
				else
				{
					LoadSim(mSimDescEditExisting, mLoadedSimOutfitCategory, mLoadedSimOutfitIndex);
				}
				mHouseholdNameToSave = mSimDescEditExisting.Household.Name;
			}
			else if (mSimDescEditExisting != null)
			{
				if (GetSingleton().IsEditingMannequin)
				{
					mBuilder.Age = mSimDescEditExisting.Age;
					mBuilder.Gender = mSimDescEditExisting.Gender;
					mBuilder.Species = mSimDescEditExisting.Species;
					SimOutfit outfit = new SimOutfit(mSimDescEditExisting.DefaultOutfitKey);
					OutfitUtils.SetOutfit(mBuilder, outfit, mSimDescEditExisting);
					ResourceKey skinTone = new ResourceKey(5388694181538607522uL, 55867754u, 0u);
					mBuilder.SkinTone = skinTone;
					mBuilder.SkinToneIndex = 0.28f;
				}
				LoadSim(mSimDescEditExisting, mLoadedSimOutfitCategory, mLoadedSimOutfitIndex);
				mHouseholdNameToSave = mSimDescEditExisting.Household.Name;
			}
			else
			{
				if (!SetRandomSimDescription(mDefaultAge | mDefaultSimBinGender | mDefaultSpecies))
				{
					OutfitUtils.AddMissingParts(mBuilder, mCurrentOutfitCategory | (OutfitCategories)0x200000u, mCurrentSimData);
				}
				PreviewSimIndex = -1;
				ClearIdentity();
				mHouseholdNameToSave = null;
				mHouseholdScriptHandle = Household.Create().ObjectId;
				AddSimToHousehold();
				mbSimAddedToHousehold = true;
			}
			InitUI();
			return true;
		}

		private void OnNewContentInstalled(string message)
		{
			LoadDB();
			if (OnCASContentAdded != null)
			{
				OnCASContentAdded();
			}
		}

		private void UnsetProgressVariables()
		{
			mIsEditingTransformedWerewolf = false;
		}

		public void Simulate()
		{
			if (!mActive)
			{
				mSleep = true;
				if (!mSleeplessActivate)
				{
					Simulator.Sleep(uint.MaxValue);
				}
				mSleep = false;
				mSleeplessActivate = false;
				if (mShuttingDown)
				{
					return;
				}
				mActive = Initialize();
			}
			if (!mUIInitialized || sSingleton == null)
			{
				return;
			}
			ShowUI(true);
			if (mTraitUpdate)
			{
				mTraitUpdate = false;
				if (TraitsUpdated != null)
				{
					TraitsUpdated();
				}
			}
			if (mToLerpCamera)
			{
				mZoomLevel = DoLerpCameraPose(mCameraBasePose, mCameraCloseUpPose, mCameraLerpFraction, mCameraLerpZoomDelta);
			}
			if (mbToLerpPositionOffset)
			{
				LerpSimPositionOffset();
			}
			while (true)
			{
				uint num = CASOperationStack.Instance.Sync();
				if (num == 0)
				{
					break;
				}
				if ((num & 1) != 0)
				{
					if (UndoSelected != null)
					{
						UndoSelected();
					}
				}
				else if ((num & 2) != 0 && RedoSelected != null)
				{
					RedoSelected();
				}
			}
			if (mHighlightModeDirty)
			{
				mBuilder.HighlightMode = mHighlightMode;
				mHighlightModeDirty = false;
			}
			if (mHighlightIndexDirty)
			{
				mBuilder.HighlightIndex = mHighlightIndex;
				mHighlightIndexDirty = false;
			}
			if (mBuilder != null && mBuilder.IsDirty())
			{
				if (mbRandomizeDirty || mBuilder.IsRigDirty())
				{
					OutfitUtils.SetAutomaticModifiers(mBuilder);
					mbRandomizeDirty = false;
				}
				if (mbFirstTimeAfterInit)
				{
					mBuilder.HighlightMode = mHighlightMode;
				}
				mBuilder.BuildModel(0);
				if (mbFirstTimeAfterInit)
				{
					MakePreviewSim();
					mbFirstTimeAfterInit = false;
				}
				else if (mBuilder.IsRigDirty())
				{
					AnimationUtil.SetRig(mPreviewSimScriptHandle, CASUtils.GetRigKeyForAgeGenderSpecies(Age | Gender | Species));
				}
				UpdateCASRoom();
				if (mBuilder.IsRigDirty())
				{
					while (!mBuilder.ResetAnimation())
					{
						Simulator.Sleep(0u);
					}
				}
				mBuilder.ApplyBoneDeltas();
				UpdateVisualsToCurrent();
				mRequestModelDirty = false;
				if (OnSimPreviewLoadFinished != null)
				{
					OnSimPreviewLoadFinished();
				}
				if (mbSimAddedToHousehold)
				{
					if (OnSimAddedToHousehold != null)
					{
						OnSimAddedToHousehold(GetSingleton().NumInHousehold - 1);
					}
					mbSimAddedToHousehold = false;
				}
				if (mLastBuiltSimOutfit != null)
				{
					mLastBuiltSimOutfit.Uncache();
				}
				ResourceKey key = mBuilder.CacheOutfit("mLastBuiltSimOutfit");
				mLastBuiltSimOutfit = new SimOutfit(key);
			}
			else
			{
				mRequestModelDirty = false;
			}
			if (mBlendComponentsUpdated)
			{
				mBlendComponentsUpdated = false;
				if (FacialBlendComponentsUpdate != null)
				{
					FacialBlendComponentsUpdate();
				}
			}
			if (mDoneMakingSims)
			{
				mDoneMakingSims = false;
				if (CurrentOccultType == OccultTypes.Robot)
				{
					SetupRobotSupernaturalData();
				}
				if (ClosingDown != null)
				{
					ClosingDown();
				}
				mCurrentSimData.ClearOutfits(true);
				UseTempSimDesc = false;
			}
			if (mToQuit)
			{
				UnsetProgressVariables();
				mToQuit = false;
				GameStates.ReturnFromCAS();
			}
			else
			{
				mAnimationClock.Restart();
			}
		}

		public void Activate()
		{
			if (!mActive)
			{
				if (mSleep)
				{
					Simulator.Wake(Proxy.ObjectId);
				}
				mSleeplessActivate = true;
				UIManager.NewContentInstalled += OnNewContentInstalled;
				CASChangeReporter.Instance.ClearChanges();
			}
		}

		public void Deactivate()
		{
			mActive = false;
			mbFirstTimeAfterInit = false;
			if (ShowUI != null)
			{
				ShowUI(false);
			}
			UIManager.NewContentInstalled -= OnNewContentInstalled;
			CASUtils.CASCamera(false);
			CleanBuilder();
			DestroyHousehold();
			DestroyPreviewSim();
			DestroyCASRoom();
			World.SetLightingValues(LightTuning.PopValues);
		}

		public void Read(FastStreamReader reader, IPersistReader persistReader)
		{
		}

		public void Write(FastStreamWriter writer, IPersistWriter persistWriter)
		{
		}

		public void Traverse(IPersistWriter persistWriter)
		{
		}

		public void SetUIInitialized(bool initialized)
		{
			mUIInitialized = initialized;
		}

		public void RequestLerpCamera(string basePose, string closeUpPose, float zoom, float zoomDelta, CASCameraLerp lerp, bool bUseSitPosture)
		{
			mToLerpCamera = true;
			mLerp = lerp;
			mCameraBasePose = basePose;
			mCameraCloseUpPose = closeUpPose;
			mCameraLerpFraction = zoom;
			mCameraLerpZoomDelta = zoomDelta;
			mbUseSitPosture = bUseSitPosture;
		}

		public bool OrientSimToward(float angle)
		{
			IScriptProxy proxy = Simulator.GetProxy(mPreviewSimScriptHandle);
			if (proxy != null)
			{
				Sims3.SimIFace.Objects.SetRotation(proxy.ObjectId, angle);
				if (mCurrentSimOffset != 0f)
				{
					Vector3 vector = new Vector3(0f, 0f, mCurrentSimOffset);
					Vector3 vector2 = vector * -1f;
					float x = 0f - (float)((double)vector2.x * Math.Cos(angle) - (double)vector2.z * Math.Sin(angle));
					float z = (float)((double)vector2.x * Math.Sin(angle) + (double)vector2.z * Math.Cos(angle));
					Vector3 vector3 = new Vector3(x, 0f, z);
					Vector3 vector4 = vector3 + vector;
					SetSimPosition(vector - vector4);
				}
				return true;
			}
			return false;
		}

		public void UpdateSimOffset(bool bSitPosture)
		{
			float simModelOffsetPosition = GetSimModelOffsetPosition(bSitPosture);
			if (simModelOffsetPosition == mCurrentSimOffset)
			{
				mTargetSimOffset = simModelOffsetPosition;
				CancelSimOffsetLerp();
			}
			else if (simModelOffsetPosition != mTargetSimOffset)
			{
				if (!mbToLerpPositionOffset)
				{
					mbToLerpPositionOffset = true;
					mTargetSimOffsetStopWatch.Start();
				}
				mSimOffsetDelta = simModelOffsetPosition - mCurrentSimOffset;
				mTargetSimOffset = simModelOffsetPosition;
			}
		}

		public void LerpSimPositionOffset()
		{
			float elapsedTimeFloat = mTargetSimOffsetStopWatch.GetElapsedTimeFloat();
			mTargetSimOffsetStopWatch.Restart();
			elapsedTimeFloat = Math.Min(elapsedTimeFloat, 0.1f);
			float value = mTargetSimOffset - mCurrentSimOffset;
			Math.Abs(value);
			float num = elapsedTimeFloat * mSimOffsetDelta;
			if ((mSimOffsetDelta > 0f && mCurrentSimOffset >= mTargetSimOffset) || (mSimOffsetDelta < 0f && mCurrentSimOffset <= mTargetSimOffset))
			{
				mCurrentSimOffset = mTargetSimOffset;
				CancelSimOffsetLerp();
				return;
			}
			mCurrentSimOffset += num;
			Vector3 vector = new Vector3(0f, 0f, mCurrentSimOffset);
			float simRotationAngle = CASController.Singleton.SimRotationAngle;
			float x = 0f - (float)((double)vector.x * Math.Cos(simRotationAngle) - (double)vector.z * Math.Sin(simRotationAngle));
			float z = (float)((double)vector.x * Math.Sin(simRotationAngle) + (double)vector.z * Math.Cos(simRotationAngle));
			Vector3 simPosition = new Vector3(x, 0f, z);
			SetSimPosition(simPosition);
		}

		public void CancelSimOffsetLerp()
		{
			mSimOffsetDelta = 0f;
			mbToLerpPositionOffset = false;
			mTargetSimOffsetStopWatch.Stop();
		}

		public bool SetSimPosition(Vector3 offset)
		{
			IScriptProxy proxy = Simulator.GetProxy(mPreviewSimScriptHandle);
			if (proxy != null)
			{
				Vector3 position = Sims3.SimIFace.Objects.GetPosition(proxy.ObjectId);
				position.x = offset.x;
				position.z = offset.z;
				Sims3.SimIFace.Objects.SetPosition(proxy.ObjectId, position);
				return true;
			}
			return false;
		}

		public float GetSimModelOffsetPosition(bool bSitPosture)
		{
			switch (Species)
			{
			case CASAgeGenderFlags.Dog:
				if (!bSitPosture)
				{
					return kDogPositionOffsetBody;
				}
				return kDogPositionOffsetHead;
			case CASAgeGenderFlags.LittleDog:
				if (!bSitPosture)
				{
					return kLittleDogPositionOffsetBody;
				}
				return kLittleDogPositionOffsetHead;
			case CASAgeGenderFlags.Cat:
				if (!bSitPosture)
				{
					return kCatPositionOffsetBody;
				}
				return kCatPositionOffsetHead;
			case CASAgeGenderFlags.Horse:
				if (!bSitPosture)
				{
					return kHorsePositionOffsetBody;
				}
				return kHorsePositionOffsetHead;
			default:
				return 0f;
			}
		}

		public void AttachWindowToSimRelativePosition(WindowBase win, float horizontalOffset, float height)
		{
			if (mPreviewSimScriptHandle.IsValid)
			{
				IScriptProxy proxy = Simulator.GetProxy(mPreviewSimScriptHandle);
				Vector3 position = Sims3.SimIFace.Objects.GetPosition(proxy.ObjectId);
				Vector3 vector = position + Vector3.UnitY * height;
				Vector3 worldPos = vector + Vector3.UnitX * horizontalOffset;
				UIManager.WinAttachToWorldPosition(win, worldPos, win.Area.TopLeft - win.Area.Center(), false, false, false);
				UIManager.WinAttachToWorldPosition(win, worldPos, win.Area.TopLeft - win.Area.Center(), false, true, false);
			}
		}

		public void DetachWindowFromSim(WindowBase win)
		{
			UIManager.WinDetachFromWorldPosition(win, true, false);
			UIManager.WinDetachFromWorldPosition(win, false, false);
		}

		public bool IsValidHouseholdName()
		{
			string value = RemoveWhitespace(mHouseholdNameToSave);
			return !string.IsNullOrEmpty(value);
		}

		public void UpdateHouseholdName()
		{
			HouseholdName = LastName;
		}

		private void FixSimsFunction(OutfitSources outfitSources, SimFixes simFixes)
		{
			SimBuilder simBuilder = new SimBuilder();
			if ((outfitSources & OutfitSources.WorldSims) != 0)
			{
				List<SimDescription> list = new List<SimDescription>();
				foreach (Household sHousehold in Household.sHouseholdList)
				{
					foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
					{
						list.Add(allSimDescription);
					}
				}
				foreach (SimDescription item in list)
				{
					item.FixData(simFixes);
				}
			}
			if ((outfitSources & OutfitSources.Uniforms) != 0)
			{
				KeySearch keySearch = new KeySearch(39769844u);
				foreach (ResourceKey item2 in keySearch)
				{
					string text = item2.ToString();
					SimOutfit simOutfit = new SimOutfit(item2);
					if (!(simOutfit.Key == ResourceKey.kInvalidResourceKey) && simOutfit.GetComponents() != ulong.MaxValue && OutfitUtils.FixOutfit(simOutfit, simFixes))
					{
						OutfitUtils.TestOutfit(simBuilder, simOutfit, text);
						simBuilder.Clear();
						if (simBuilder.Species == CASAgeGenderFlags.Human)
						{
							simBuilder.SkinTone = new ResourceKey(16764603368953075979uL, 55867754u, 0u);
						}
						else
						{
							simBuilder.SkinTone = new ResourceKey(3067435768076268991uL, 55867754u, 0u);
						}
						OutfitUtils.SetOutfit(simBuilder, simOutfit, null);
						simBuilder.SaveOutfit(text, simOutfit.GetComponents());
					}
				}
			}
			SimpleMessageDialog.Show("Fix Sims", "Complete!", ModalDialog.PauseMode.PauseSimulator);
		}

		public void FixSims(OutfitSources outfitSources, SimFixes simFixes)
		{
			Simulator.AddObject(new OneShotFunctionTask(() =>
			{
				FixSimsFunction(outfitSources, simFixes);
			}));
		}

		private string GetFaceThumbnailDataXmlString(List<Sims3.UI.CAS.FacialBlendData> facialBlendData, string thumbName)
		{
			XmlDocument xmlDocument = new XmlDocument();
			XmlElement xmlElement = xmlDocument.CreateElement("blendData");
			xmlElement.SetAttribute("thumbName", thumbName);
			foreach (Sims3.UI.CAS.FacialBlendData facialBlendDatum in facialBlendData)
			{
				XmlElement xmlElement2 = xmlDocument.CreateElement("blend");
				if (facialBlendDatum.mBlend1 is FacialBlend)
				{
					string name = (facialBlendDatum.mBlend1 as FacialBlend).Name;
					xmlElement2.SetAttribute("blend1", name);
				}
				if (facialBlendDatum.mBlend2 != null && facialBlendDatum.mBlend2 is FacialBlend)
				{
					string name2 = (facialBlendDatum.mBlend2 as FacialBlend).Name;
					xmlElement2.SetAttribute("blend2", name2);
				}
				xmlElement2.SetAttribute("value", facialBlendDatum.Value.ToString());
				xmlElement.AppendChild(xmlElement2);
			}
			xmlDocument.AppendChild(xmlElement);
			StringBuilder stringBuilder = new StringBuilder();
			XmlWriterSettings xmlWriterSettings = new XmlWriterSettings();
			xmlWriterSettings.Indent = true;
			xmlWriterSettings.OmitXmlDeclaration = true;
			XmlWriter xmlWriter = XmlWriter.Create(stringBuilder, xmlWriterSettings);
			if (xmlWriter != null)
			{
				xmlDocument.WriteContentTo(xmlWriter);
				xmlWriter.Flush();
				return stringBuilder.ToString();
			}
			return string.Empty;
		}

		private void GenerateFaceThumbnails(List<Sims3.UI.CAS.FacialBlendData> facialBlendData, int tryCount, string dataDirName)
		{
			foreach (Sims3.UI.CAS.FacialBlendData facialBlendDatum in facialBlendData)
			{
				facialBlendDatum.Value = 0f;
			}
			for (int i = 0; i < tryCount; i++)
			{
				foreach (Sims3.UI.CAS.FacialBlendData facialBlendDatum2 in facialBlendData)
				{
					string text = "<null>";
					if (facialBlendDatum2.mBlend1 is FacialBlend)
					{
						text = (facialBlendDatum2.mBlend1 as FacialBlend).Name;
					}
					if (facialBlendDatum2.mBlend2 != null)
					{
						if (facialBlendDatum2.mBlend2 is FacialBlend)
						{
							text = text + "_" + (facialBlendDatum2.mBlend2 as FacialBlend).Name;
						}
						facialBlendDatum2.Value = RandomUtil.GetFloat(-0.5f, 0.5f);
					}
					else
					{
						facialBlendDatum2.Value = RandomUtil.GetFloat(0.5f);
					}
					facialBlendDatum2.FinalizeBlendChanges();
					while (IsProcessing())
					{
						Simulator.Sleep(0u);
					}
					SimDescription simDescription = CreateSimDescription(true);
					if (simDescription == null)
					{
						continue;
					}
					SimOutfit outfit = simDescription.GetOutfit(OutfitCategories.Naked, 0);
					if (outfit != null)
					{
						ThumbnailManager.SetCheatSaveSimFace(true);
						ulong cacheId = DownloadContent.GenerateGUID();
						if (ThumbnailManager.GenerateHouseholdSimThumbnail(outfit.Key, cacheId, 0u, ThumbnailSizeMask.ExtraLarge, ThumbnailTechnique.Default, true, true, simDescription.AgeGenderSpecies))
						{
							string text2 = simDescription.Age.ToString().ToLower().Substring(0, 1);
							string text3 = simDescription.Gender.ToString().ToLower().Substring(0, 1);
							string thumbName = string.Format("{0}{1}_{2}_{3}", text2, text3, text, i);
							string faceThumbnailDataXmlString = GetFaceThumbnailDataXmlString(facialBlendData, thumbName);
							ThumbnailManager.SaveSimFaceThumbnail(outfit.Key, 0u, ThumbnailSize.ExtraLarge, dataDirName, thumbName, faceThumbnailDataXmlString);
							ThumbnailManager.InvalidateHouseholdSimThumbnail(outfit.Key, cacheId, 0u, ThumbnailSizeMask.ExtraLarge);
						}
						ThumbnailManager.SetCheatSaveSimFace(false);
					}
				}
			}
		}

		private void SaveSimFacesDataFunction(List<BlendUnit> blendUnits, int tryCount, string dataDirName)
		{
			List<Sims3.UI.CAS.FacialBlendData> list = new List<Sims3.UI.CAS.FacialBlendData>();
			foreach (BlendUnit blendUnit in blendUnits)
			{
				Sims3.UI.CAS.FacialBlendData facialBlendData = new Sims3.UI.CAS.FacialBlendData(blendUnit);
				if (facialBlendData != null)
				{
					list.Add(facialBlendData);
				}
			}
			Gender = CASAgeGenderFlags.Male;
			Age = CASAgeGenderFlags.Teen;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.YoungAdult;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.Adult;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.Elder;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Gender = CASAgeGenderFlags.Female;
			Age = CASAgeGenderFlags.Teen;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.YoungAdult;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.Adult;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
			Age = CASAgeGenderFlags.Elder;
			GenerateFaceThumbnails(list, tryCount, dataDirName);
		}

		public void SaveSimFacesData(List<BlendUnit> blendUnits, int tryCount, string dataDirName)
		{
			Simulator.AddObject(new OneShotFunctionTask(() =>
			{
				SaveSimFacesDataFunction(blendUnits, tryCount, dataDirName);
			}));
		}

		public void LinkMaterials(BodyTypes bodyType, int flag)
		{
		}

		public bool ActiveWardrobeContains(CASPart part)
		{
			if ((part.CategoryFlags & 0x1000000) != 0 && mSimDescEditExisting != null && mSimDescEditExisting.Household != null && mSimDescEditExisting.Household.WardrobeHasPart(part))
			{
				return true;
			}
			return false;
		}

		public void GetBodyTypeAndRegionFromPickData(int casId, ref int bodyType, ref int partRegion)
		{
			if (mBuilder != null)
			{
				mBuilder.GetBodyTypeAndRegionFromPickData(casId, ref bodyType, ref partRegion);
			}
		}

		public uint GetPickDataFromBodyTypeAndRegion(int bodyType, int partRegion)
		{
			if (mBuilder != null)
			{
				return mBuilder.GetPickDataFromBodyTypeAndRegion(bodyType, partRegion);
			}
			return 0u;
		}

		public bool ExportSim(string name, string description)
		{
			int overrideShader = -1;
			SimDescription simDescription = CreateSimDescription(true);
			simDescription.Description = description;
			RemoveRewardTraits(simDescription);
			if (simDescription != null && simDescription.SupernaturalData != null)
			{
				CASGhostData cASGhostData = simDescription.SupernaturalData as CASGhostData;
				if (cASGhostData != null)
				{
					overrideShader = (int)(cASGhostData.DeathStyle + 6 - 1);
				}
			}
			return DownloadContent.ExportContent(ExportContentType.Sim, name, 0uL, simDescription, simDescription, overrideShader);
		}

		public bool DeleteSimFromContent(ResourceKey key)
		{
			return DownloadContent.DeleteCustomSim(key);
		}

		public ISimDescription GetSimDescription(ResourceKey key, ref ResourceKeyContentCategory category)
		{
			return LoadSimDescription(key, ref category);
		}

		public OccultTypes GetOccultTypeFromKey(ResourceKey key)
		{
			ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
			SimDescription simDescription = LoadSimDescription(key, ref category);
			if (simDescription != null && simDescription.SupernaturalData != null)
			{
				return simDescription.SupernaturalData.OccultType;
			}
			return OccultTypes.None;
		}

		public SimOutfit GetSimOutfitFromSimDescriptionKey(ResourceKey key, OutfitCategories outfitCategory)
		{
			ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
			SimDescription simDescription = LoadSimDescription(key, ref category);
			if (simDescription != null)
			{
				return simDescription.GetOutfit(outfitCategory, 0);
			}
			return null;
		}

		public SimOutfit GetSimOutfitFromTitle(string title)
		{
			return Career.GetOutfitForTitle(title, Age, Gender);
		}

		public void RequestSaveUniform(string title, ulong components)
		{
			CASOperationStack.Instance.Push(new SaveUniformOperation(title, components));
		}

		public void RequestSaveUserUniform(ulong components)
		{
			CASOperationStack.Instance.Push(new SaveUserUniformOperation(components));
		}

		public void RequestDeleteUserUniform(ResourceKey key)
		{
			CASOperationStack.Instance.Push(new DeleteUserUniformOperation(key));
		}

		public void RequestExportSupernaturalData(int simSpreadsheetID)
		{
			CASOperationStack.Instance.Push(new ExportSupernaturalDataToXMLOperation(simSpreadsheetID));
		}

		public void ChooseRandomSim()
		{
			SetRandomSimDescription(mDefaultAge | mDefaultSimBinGender | mDefaultSpecies);
		}

		public void ChooseRandomPet(CASAgeGenderFlags ageGenderSpecies)
		{
			SetRandomPetDescription(CASAgeGenderFlags.Adult | mDefaultSimBinGender | ageGenderSpecies);
		}

		private void ChooseRandomRobot(CASAgeGenderFlags ageGenderSpecies)
		{
			SetRandomRobotSimDescription(CASAgeGenderFlags.Adult | ageGenderSpecies);
		}

		public List<TraitNames> GetRandomTraits()
		{
			TraitManager traitManager = new TraitManager();
			List<Trait> list = new List<Trait>();
			foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
			{
				list.Add(getDictionaryTrait);
			}
			CASAGSAvailabilityFlags cagsFlags = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(Age | Species);
			int maxTraits = GetSingleton().MaxTraits;
			int num = 0;
			while (num < maxTraits && list.Count > 0)
			{
				Trait randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
				if (randomObjectFromList.IsVisible && randomObjectFromList.TraitValidForAgeSpecies(cagsFlags) && traitManager.AddElement((TraitNames)randomObjectFromList.TraitGuid))
				{
					num++;
				}
				list.Remove(randomObjectFromList);
			}
			List<TraitNames> list2 = new List<TraitNames>();
			ICollection<Trait> list3 = traitManager.List;
			foreach (Trait item in list3)
			{
				list2.Add((TraitNames)item.TraitGuid);
			}
			return list2;
		}

		public void RandomizeOutfit()
		{
			switch (CurrentOccultType)
			{
			case OccultTypes.None:
			case OccultTypes.Witch:
				RandomizeHumanOutfit();
				break;
			case OccultTypes.Ghost:
				RandomizeHumanOutfit();
				RandomizeGhostShader();
				break;
			case OccultTypes.Vampire:
			case OccultTypes.Genie:
			case OccultTypes.Fairy:
				RandomizeOccultOutfit();
				break;
			case OccultTypes.Werewolf:
				RandomizeWerewolf();
				break;
			case OccultTypes.Robot:
				RandomizeRobot();
				break;
			}
		}

		public void RandomizeHumanOutfit()
		{
			mBuilder.RemoveParts((BodyTypes[])Enum.GetValues(typeof(BodyTypes)));
			mBuilder.ClearBlends();
			OutfitUtils.AddMissingParts(mBuilder, mCurrentOutfitCategory, true, mCurrentSimData, false);
			ExecuteSetSkinToneIndex((float)RandomGen.NextDouble());
			RandomizeBodyShape();
			RandomizeFace();
			mbHairNeedsPropagation = true;
			mbMakeUpNeedsPropagation = true;
		}

		public void RandomizeOccultOutfit()
		{
			switch (CurrentOccultType)
			{
			case OccultTypes.Vampire:
			case OccultTypes.Genie:
			case OccultTypes.Ghost:
				RandomizeHumanOutfit();
				RandomizeOccultPartOutfits();
				break;
			case OccultTypes.Fairy:
			{
				RandomizeHumanOutfit();
				RandomizeOccultPartOutfits();
				Random rand = new Random();
				RequestSetFairyWings(Genetics.GenerateRandomWingShape(rand), Genetics.GenerateRandomWingColor(rand));
				break;
			}
			}
		}

		public void RandomizePet()
		{
			RandomizePet(mBuilder, mCurrentSimData, new Random());
			mbHairNeedsPropagation = true;
			mbMakeUpNeedsPropagation = true;
		}

		public static void MakePetElder(SimBuilder builder)
		{
			string text = string.Empty;
			switch (builder.Species)
			{
			case CASAgeGenderFlags.Horse:
				text = "ehRegionsAll_oldAge";
				break;
			case CASAgeGenderFlags.Cat:
				text = "ecRegionsAll_oldAge";
				break;
			case CASAgeGenderFlags.Dog:
			case CASAgeGenderFlags.LittleDog:
				text = "edRegionsAll_oldAge";
				break;
			}
			if (!string.IsNullOrEmpty(text))
			{
				ResourceKey baseKey = new ResourceKey(ResourceUtils.HashString64(text), 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
				CASPart part = new CASPart(OutfitUtils.ResourceKeyFromBaseKeyAndLayer(baseKey, uint.MaxValue));
				builder.AddPart(part);
				OutfitUtils.ApplyPresetStringToPart(builder, part, builder.GetDesignPresetString(part));
			}
		}

		public static string RandomizePet(SimBuilder builder, SimDescriptionCore simDescription, Random random)
		{
			return RandomizePet(builder, simDescription, random, kPureBreedChance);
		}

		public static string RandomizePet(SimBuilder builder, SimDescriptionCore simDescription, Random random, float pureBreedChance)
		{
			CASAgeGenderFlags species = builder.Species;
			CASAgeGenderFlags age = builder.Age;
			List<BodyTypes> list = new List<BodyTypes>((BodyTypes[])Enum.GetValues(typeof(BodyTypes)));
			list.Remove(BodyTypes.PetHorn);
			builder.RemoveParts(list.ToArray());
			builder.ClearBlends();
			if (sBreedOutfitDict == null)
			{
				LoadPetBreedsXML();
			}
			ResourceKey skinTone = new ResourceKey(3067435768076268991uL, 55867754u, 0u);
			List<CASController.BreedOutfit> value;
			if ((float)random.NextDouble() < pureBreedChance && sBreedOutfitDict.TryGetValue(builder.Species, out value))
			{
				CASController.BreedOutfit breedOutfit = value[random.Next(value.Count)];
				if (sCreatePetBreedOutfitNames.Contains(breedOutfit.BreedOutfitName))
				{
					value.Remove(breedOutfit);
					breedOutfit = value[random.Next(value.Count)];
				}
				ResourceKey key = ResourceKey.CreateOutfitKey(breedOutfit.BreedOutfitName, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
				SimOutfit outfit = new SimOutfit(key);
				OutfitUtils.SetOutfit(builder, outfit, simDescription);
				builder.SkinTone = skinTone;
				if (builder.Species != species)
				{
					builder.Species = species;
				}
				if (builder.Age != age)
				{
					builder.Age = age;
				}
				Hashtable facialBlends = builder.GetFacialBlends();
				foreach (DictionaryEntry item in facialBlends)
				{
					ResourceKey key2 = (ResourceKey)item.Key;
					float num = (float)item.Value;
					num = ((key2.TypeId != 2480425025u) ? (num - kPureBreedBlendChangeDelta + (float)random.NextDouble() * 2f * kPureBreedBlendChangeDelta) : (num - kPureBreedFurBlendChangeDelta + (float)random.NextDouble() * 2f * kPureBreedFurBlendChangeDelta));
					num = Math.Max(num, 0f);
					builder.SetFacialBlend(key2, num);
				}
				if (builder.Species != CASAgeGenderFlags.Horse)
				{
					float numCurls = builder.NumCurls;
					numCurls = numCurls - kPureBreedNumCurlsChangeDelta + (float)random.NextDouble() * 2f * kPureBreedNumCurlsChangeDelta;
					numCurls = Math.Max(numCurls, 0f);
					builder.NumCurls = numCurls;
					numCurls = builder.CurlPixelRadius;
					numCurls = numCurls - kPureBreedCurlSizeChangeDelta + (float)random.NextDouble() * 2f * kPureBreedCurlSizeChangeDelta;
					numCurls = Math.Max(numCurls, 0f);
					builder.CurlPixelRadius = numCurls;
				}
				List<ResourceKey> coatKeys = breedOutfit.CoatKeys;
				int count = coatKeys.Count;
				if (count > 0)
				{
					ResourceKey key3 = coatKeys[random.Next(count)];
					SimOutfit coat = new SimOutfit(key3);
					ExecuteSetCoat(builder, coat);
				}
				if (age == CASAgeGenderFlags.Elder)
				{
					MakePetElder(builder);
				}
				OutfitUtils.MakeAgeAppropriate(builder, OutfitCategories.Everyday, simDescription);
				OutfitUtils.ValidatePetCoat(builder, "Random pet: purebreed: " + Localization.LocalizeString(breedOutfit.BreedLocKey));
				return breedOutfit.BreedLocKey;
			}
			builder.SkinTone = skinTone;
			builder.SkinToneIndex = (float)random.NextDouble();
			List<CASPart> list2 = new List<CASPart>();
			List<CASPart> list3 = new List<CASPart>();
			PartSearch partSearch = new PartSearch();
			foreach (CASPart item2 in partSearch)
			{
				if ((item2.CategoryFlags & 0x1000000) != 0)
				{
					SimDescription simDescription2 = simDescription as SimDescription;
					if (simDescription2 != null && (simDescription2.Household == null || !simDescription2.Household.WardrobeHasPart(item2)))
					{
						continue;
					}
				}
				if (OutfitUtils.PartMatchesSim(builder, 1u, item2))
				{
					if (item2.BodyType == BodyTypes.PetEars)
					{
						list2.Add(item2);
					}
					else if (item2.BodyType == BodyTypes.EyeColor)
					{
						list3.Add(item2);
					}
				}
			}
			if (list2.Count > 0)
			{
				OutfitUtils.AddPartAndPreset(builder, list2[random.Next(list2.Count)], true);
			}
			if (list3.Count > 0)
			{
				OutfitUtils.AddPartAndPreset(builder, list3[random.Next(list3.Count)], true);
			}
			OutfitUtils.AddMissingParts(builder, OutfitCategories.Everyday, true, simDescription, false);
			FacialBlend.PresetFacialRegions[] array = new FacialBlend.PresetFacialRegions[5]
			{
				FacialBlend.PresetFacialRegions.PetHead,
				FacialBlend.PresetFacialRegions.PetBody,
				FacialBlend.PresetFacialRegions.PetEyes,
				FacialBlend.PresetFacialRegions.PetEars,
				FacialBlend.PresetFacialRegions.PetSnout
			};
			FacialBlend.PresetFacialRegions[] array2 = array;
			foreach (FacialBlend.PresetFacialRegions region in array2)
			{
				ArrayList presetBlendsForRegion = OutfitUtils.GetPresetBlendsForRegion(region, builder.Species);
				int count2 = presetBlendsForRegion.Count;
				if (presetBlendsForRegion.Count > 0)
				{
					CompoundBlend compoundBlend = presetBlendsForRegion[random.Next(count2)] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
					for (int j = 0; j < blends.Length; j++)
					{
						CompoundBlend.BlendInfo blendInfo = blends[j];
						new FacialBlend(blendInfo.key);
						builder.SetFacialBlend(blendInfo.key, blendInfo.amount);
					}
				}
			}
			ExecuteRandomizeCoat(builder, random, true);
			if (builder.Species == CASAgeGenderFlags.Horse)
			{
				List<ColorInfo> list4 = new List<ColorInfo>();
				KeySearch keySearch = new KeySearch(979742505u);
				foreach (ResourceKey item3 in keySearch)
				{
					ColorInfo colorInfo = ColorInfo.FromResourceKey(item3);
					if (colorInfo.UsageSubCategory == ColorInfo.eUsageSubCategory.PeltColor)
					{
						list4.Add(colorInfo);
					}
				}
				int count3 = list4.Count;
				if (count3 > 0)
				{
					Color[] hairColors = list4[random.Next(count3)].Colors;
					Color[] hairColors2 = list4[random.Next(count3)].Colors;
					Color[] hairColors3 = list4[random.Next(count3)].Colors;
					if (builder.Age == CASAgeGenderFlags.Elder && (float)random.NextDouble() <= kRandomElderGrayHair)
					{
						hairColors = Genetics.GetRandomElderHairColor();
						hairColors2 = Genetics.GetRandomElderHairColor();
						hairColors3 = Genetics.GetRandomElderHairColor();
					}
					OutfitUtils.InjectHairColor(builder, hairColors, BodyTypes.PetMane);
					OutfitUtils.InjectHairColor(builder, hairColors2, BodyTypes.PetTail);
					OutfitUtils.InjectHairColor(builder, hairColors3, BodyTypes.PetHooves);
				}
			}
			else
			{
				List<FacialBlend> list5 = new List<FacialBlend>();
				KeySearch keySearch2 = new KeySearch(2480425025u);
				foreach (ResourceKey item4 in keySearch2)
				{
					FacialBlend facialBlend = new FacialBlend(item4);
					if (FurBlendFitsSpecies(facialBlend, builder.Species, builder.Age))
					{
						list5.Add(facialBlend);
					}
				}
				int count4 = list5.Count;
				if (count4 != 0)
				{
					FacialBlend facialBlend2 = list5[random.Next(count4)];
					if (facialBlend2 != null)
					{
						list5.Remove(facialBlend2);
						builder.SetFacialBlend(facialBlend2.GetKey(), (float)random.NextDouble() * 0.5f + 0.5f);
						if (count4 > 1)
						{
							FacialBlend facialBlend3 = list5[random.Next(list5.Count)];
							if (facialBlend3 != null)
							{
								builder.SetFacialBlend(facialBlend3.GetKey(), (float)random.NextDouble() * 0.5f);
							}
						}
					}
				}
				builder.NumCurls = kMinMuttNumCurls + (float)random.NextDouble() * (kMaxMuttNumCurls - kMinMuttNumCurls);
				builder.CurlPixelRadius = kMinMuttCurlSize + (float)random.NextDouble() * (kMaxMuttCurlSize - kMinMuttCurlSize);
			}
			if (age == CASAgeGenderFlags.Elder)
			{
				MakePetElder(builder);
			}
			OutfitUtils.ValidatePetCoat(builder, "Random pet: mutt");
			return string.Empty;
		}

		private static void ExecuteRandomizeCoat(SimBuilder builder, Random random)
		{
			ExecuteRandomizeCoat(builder, random, false);
		}

		private static void ExecuteRandomizeCoat(SimBuilder builder, Random random, bool colorOnly)
		{
			List<ResourceKey> list = new List<ResourceKey>();
			CASAgeGenderFlags species = builder.Species;
			List<CASController.BreedOutfit> value;
			if (colorOnly && (species == CASAgeGenderFlags.LittleDog || species == CASAgeGenderFlags.Dog))
			{
				sBreedOutfitDict.TryGetValue(CASAgeGenderFlags.Dog, out value);
				CAPCoat.AddBreedCoats(list, value);
				sBreedOutfitDict.TryGetValue(CASAgeGenderFlags.LittleDog, out value);
				CAPCoat.AddBreedCoats(list, value);
			}
			else
			{
				sBreedOutfitDict.TryGetValue(species, out value);
				CAPCoat.AddBreedCoats(list, value);
			}
			KeySearch keySearch = new KeySearch(3735196956u);
			foreach (ResourceKey item in keySearch)
			{
				if (list.Contains(item) || item.InstanceId == 1)
				{
					continue;
				}
				if (colorOnly && (species == CASAgeGenderFlags.LittleDog || species == CASAgeGenderFlags.Dog))
				{
					CASAgeGenderFlags cASAgeGenderFlags = (CASAgeGenderFlags)(item.GroupId & 0xCF00);
					if (cASAgeGenderFlags == CASAgeGenderFlags.LittleDog || cASAgeGenderFlags == CASAgeGenderFlags.Dog)
					{
						list.Add(item);
					}
				}
				else if ((item.GroupId & 0xCF00) == (uint)species)
				{
					list.Add(item);
				}
			}
			int count = list.Count;
			if (count > 0)
			{
				SimOutfit coat = new SimOutfit(list[random.Next(list.Count)]);
				ExecuteSetCoat(builder, coat, colorOnly);
			}
		}

		public static void ExecuteSetCoat(SimBuilder builder, SimOutfit coat)
		{
			ExecuteSetCoat(builder, coat, false);
		}

		public static void ExecuteSetCoat(SimBuilder builder, SimOutfit coat, bool colorationOnly)
		{
			if (!colorationOnly)
			{
				builder.NumCurls = coat.NumCurls;
				builder.CurlPixelRadius = coat.CurlPixelRadius;
				Hashtable facialBlends = builder.GetFacialBlends();
				foreach (DictionaryEntry item in facialBlends)
				{
					ResourceKey key = (ResourceKey)item.Key;
					if (key.TypeId == 2480425025u)
					{
						builder.SetFacialBlend(key, 0f);
					}
				}
				SimOutfit.BlendInfo[] blends = coat.Blends;
				SimOutfit.BlendInfo[] array = blends;
				for (int i = 0; i < array.Length; i++)
				{
					SimOutfit.BlendInfo blendInfo = array[i];
					if (blendInfo.key.TypeId == 2480425025u)
					{
						builder.SetFacialBlend(blendInfo.key, blendInfo.amount);
					}
				}
			}
			List<CASPart> list = new List<CASPart>();
			foreach (CASPart part2 in builder.Parts)
			{
				if (part2.BodyType == BodyTypes.PeltLayer && (part2.CategoryFlags & 0x1000000) == 0)
				{
					list.Add(part2);
				}
			}
			foreach (CASPart item2 in list)
			{
				builder.RemovePart(item2);
			}
			CASPart[] parts = coat.Parts;
			for (int j = 0; j < parts.Length; j++)
			{
				CASPart part = parts[j];
				if (part.BodyType != BodyTypes.BasePeltLayer && part.BodyType != BodyTypes.PeltLayer)
				{
					continue;
				}
				if (part.BodyType == BodyTypes.BasePeltLayer)
				{
					builder.RemoveParts(BodyTypes.BasePeltLayer);
				}
				if (OutfitUtils.PartMatchesSim(builder, 2u, part))
				{
					builder.AddPart(part);
					string text = coat.GetPartPreset(part.Key);
					if (text == null)
					{
						ResourceKey resourceKey = OutfitUtils.BaseKeyFromResourceKey(part.Key);
						ResourceKey resKey = new ResourceKey(resourceKey.InstanceId, 53690476u, resourceKey.GroupId);
						text = Simulator.LoadXMLString(resKey);
					}
					if (text != null && CASUtils.ApplyPresetToPart(builder, part, text))
					{
						builder.SetPartPreset(part.Key, null, text);
					}
				}
			}
			OutfitUtils.ValidatePetCoat(builder, "ExecuteSetCoat:" + coat.Key.ToString());
		}

		public void RandomizeBodyShape()
		{
			foreach (FacialBlend mFacialBlend in mFacialBlends)
			{
				if (mFacialBlend.IsBodyBlend())
				{
					mBuilder.SetFacialBlend(mFacialBlend.GetKey(), (float)RandomGen.NextDouble() * 1.5f - 0.75f);
				}
			}
			float num = (float)(RandomGen.NextDouble() * 2.0 - 1.0);
			if (num < 0f)
			{
				mBuilder.MorphFat = 0f;
				mBuilder.MorphThin = 0f - num;
			}
			else
			{
				mBuilder.MorphFat = num;
				mBuilder.MorphThin = 0f;
			}
			mBuilder.MorphFit = (float)RandomGen.NextDouble();
			for (uint num2 = 0u; num2 < 2; num2++)
			{
				mBuilder.SetSecondaryNormalMapWeight(num2, (float)RandomGen.NextDouble());
			}
			mbRandomizeDirty = true;
		}

		private float GetFilteredFloat(float min, float max)
		{
			float num = (max - min) / 2f;
			float num2 = RandomUtil.GetFloat(1f);
			if (RandomUtil.CoinFlip())
			{
				return num + (1f - num2 * num2) * (max - num);
			}
			return num + (1f - num2 * num2) * (min - num);
		}

		public List<BlendAmount> GetRandomBlendAmounts()
		{
			List<BlendAmount> list = new List<BlendAmount>();
			FacialBlend.PresetFacialRegions[] array = new FacialBlend.PresetFacialRegions[4]
			{
				FacialBlend.PresetFacialRegions.Head,
				FacialBlend.PresetFacialRegions.Mouth,
				FacialBlend.PresetFacialRegions.Eyes,
				FacialBlend.PresetFacialRegions.Nose
			};
			FacialBlend.PresetFacialRegions[] array2 = array;
			foreach (FacialBlend.PresetFacialRegions region in array2)
			{
				ArrayList presetBlendsForRegion = GetPresetBlendsForRegion(region, mBuilder.Species);
				int count = presetBlendsForRegion.Count;
				if (presetBlendsForRegion.Count > 0)
				{
					CompoundBlend compoundBlend = presetBlendsForRegion[RandomUtil.GetInt(count - 1)] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
					for (int j = 0; j < blends.Length; j++)
					{
						CompoundBlend.BlendInfo blendInfo = blends[j];
						FacialBlend b = new FacialBlend(blendInfo.key);
						BlendAmount item = new BlendAmount(b, blendInfo.amount);
						list.Add(item);
					}
				}
			}
			return list;
		}

		public void RandomizeFace()
		{
			List<BlendAmount> randomBlendAmounts = GetRandomBlendAmounts();
			foreach (BlendAmount item in randomBlendAmounts)
			{
				if (!item.blend.IsBodyBlend())
				{
					ExecuteSetBlendAmount(item.blend, item.amount);
				}
			}
			List<CASPart> wornParts = GetWornParts(BodyTypes.EyeColor);
			CASPart part = wornParts[0];
			uint num = CASUtils.PartDataNumPresets(part.Key);
			string preset = CASUtils.PartDataGetPreset(part.Key, (uint)RandomUtil.GetInt((int)(num - 1)));
			OutfitUtils.ApplyPresetStringToPart(mBuilder, part, preset);
			mbRandomizeDirty = true;
		}

		public List<BlendAmount> GetRandomPetBlendAmounts()
		{
			List<BlendAmount> list = new List<BlendAmount>();
			FacialBlend.PresetFacialRegions[] array = new FacialBlend.PresetFacialRegions[5]
			{
				FacialBlend.PresetFacialRegions.PetHead,
				FacialBlend.PresetFacialRegions.PetBody,
				FacialBlend.PresetFacialRegions.PetEyes,
				FacialBlend.PresetFacialRegions.PetEars,
				FacialBlend.PresetFacialRegions.PetSnout
			};
			FacialBlend.PresetFacialRegions[] array2 = array;
			foreach (FacialBlend.PresetFacialRegions region in array2)
			{
				ArrayList presetBlendsForRegion = GetPresetBlendsForRegion(region, mBuilder.Species);
				int count = presetBlendsForRegion.Count;
				if (presetBlendsForRegion.Count > 0)
				{
					CompoundBlend compoundBlend = presetBlendsForRegion[RandomUtil.GetInt(count - 1)] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
					for (int j = 0; j < blends.Length; j++)
					{
						CompoundBlend.BlendInfo blendInfo = blends[j];
						FacialBlend b = new FacialBlend(blendInfo.key);
						BlendAmount item = new BlendAmount(b, blendInfo.amount);
						list.Add(item);
					}
				}
			}
			return list;
		}

		public bool CurrentSimHasJumpingOutfit()
		{
			if (mSimDescEditExisting != null && mSimDescEditExisting.Species == CASAgeGenderFlags.Horse)
			{
				Jumping jumping = mSimDescEditExisting.SkillManager.GetElement(SkillNames.Jumping) as Jumping;
				if (jumping != null && jumping.HasJumpOutfit)
				{
					return true;
				}
			}
			return false;
		}

		public bool CurrentSimHasRacingOutfit()
		{
			if (mSimDescEditExisting != null && mSimDescEditExisting.Species == CASAgeGenderFlags.Horse)
			{
				Racing racing = mSimDescEditExisting.SkillManager.GetElement(SkillNames.Racing) as Racing;
				if (racing != null && racing.HasRacingSaddleOutfit)
				{
					return true;
				}
			}
			return false;
		}

		public List<ITraitEntryInfo> GetDictionaryTraits()
		{
			List<ITraitEntryInfo> list = new List<ITraitEntryInfo>();
			foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
			{
				if (getDictionaryTrait.IsVisible)
				{
					list.Add(getDictionaryTrait);
				}
			}
			return list;
		}

		public List<ITraitEntryInfo> GetTraitsOfSets(ITraitEntryInfo[] sets)
		{
			List<int> list = new List<int>();
			foreach (ITraitEntryInfo traitEntryInfo in sets)
			{
				Trait traitFromDictionary = TraitManager.GetTraitFromDictionary((TraitNames)traitEntryInfo.TraitGuid);
				if (traitFromDictionary != null && traitFromDictionary.AdditionalSetNumbers != null)
				{
					list.AddRange(traitFromDictionary.AdditionalSetNumbers);
				}
			}
			List<ITraitEntryInfo> list2 = new List<ITraitEntryInfo>();
			foreach (Trait getDictionaryTrait in TraitManager.GetDictionaryTraits)
			{
				foreach (int item2 in list)
				{
					if (getDictionaryTrait.IsSet(item2))
					{
						list2.Add(getDictionaryTrait);
						break;
					}
				}
			}
			foreach (ITraitEntryInfo item in sets)
			{
				if (!list2.Contains(item))
				{
					list2.Add(item);
				}
			}
			return list2;
		}

		public List<ITraitEntryInfo> GetCurrentTraits()
		{
			List<ITraitEntryInfo> list = new List<ITraitEntryInfo>();
			foreach (Trait item in CurrentTraitManager.List)
			{
				if (item.IsVisible)
				{
					list.Add(item);
				}
			}
			return list;
		}

		public void AddTrait(ulong traitGuid)
		{
			RequestAddTrait((TraitNames)traitGuid);
		}

		public void RemoveTrait(ulong traitGuid)
		{
			RequestRemoveTrait((TraitNames)traitGuid);
		}

		public void RandomizeTraits()
		{
			RequestRandomizeTraits();
		}

		public int GetMaxTraitsFor(CASAgeGenderFlags age)
		{
			if (Species != CASAgeGenderFlags.Human)
			{
				return 3;
			}
			return SimDescription.GetMaxTraitsFor(age);
		}

		public void PlayTraitAnimation(ulong traitGuid)
		{
			CASSim previewSim = PreviewSim;
			if (previewSim != null)
			{
				previewSim.SetTrait((TraitNames)traitGuid, Gender, Age, Species);
			}
		}

		public List<PersonaInfo> GetAvailablePersonas(CASAgeGenderFlags age)
		{
			CreatePersonasList();
			List<PersonaInfo> list = new List<PersonaInfo>();
			int maxTraitsFor = GetMaxTraitsFor(age);
			foreach (PersonaInfo sPersonas in sPersonasList)
			{
				if (sPersonas.mTraits.Count <= maxTraitsFor)
				{
					list.Add(sPersonas);
					continue;
				}
				List<ITraitEntryInfo> list2 = new List<ITraitEntryInfo>(sPersonas.mTraits);
				list2.RemoveRange(maxTraitsFor, list2.Count - maxTraitsFor);
				PersonaInfo item = new PersonaInfo(sPersonas.mName, sPersonas.mDescription, list2, sPersonas.mIconKey);
				list.Add(item);
			}
			return list;
		}

		public List<IInitialMajorWish> GetLifetimeWishes()
		{
			return DreamsAndPromisesManager.GetTopMajorDreamMatches(mCurrentSimData as SimDescription);
		}

		public List<IInitialMajorWish> GetAllLifetimeWishes()
		{
			return DreamsAndPromisesManager.GetAllMajorDreamMatches(mCurrentSimData as SimDescription);
		}

		public IInitialMajorWish GetLifetimeWish(uint nodeId)
		{
			return DreamsAndPromisesManager.GetMajorDream(nodeId);
		}

		public IRecipe GetRecipe(FavoriteFoodType food)
		{
			Recipe value = null;
			if (Recipe.NameToRecipeHash.TryGetValue(food.ToString(), out value))
			{
				return value;
			}
			return null;
		}

		public bool IsVegetarian()
		{
			return CurrentTraitManager.HasElement(TraitNames.Vegetarian);
		}

		public bool IsUnicorn()
		{
			return CurrentTraitManager.HasElement(TraitNames.UnicornHiddenTrait);
		}

		public bool IsMusicTypeInstalled(FavoriteMusicType music)
		{
			bool result = true;
			switch (music)
			{
			case FavoriteMusicType.None:
			case FavoriteMusicType.Count:
				result = false;
				break;
			case FavoriteMusicType.France:
			case FavoriteMusicType.China:
			case FavoriteMusicType.Egypt:
				result = GameUtils.IsInstalled(ProductVersion.EP1);
				break;
			case FavoriteMusicType.Roots:
			case FavoriteMusicType.Soul:
				result = GameUtils.IsInstalled(ProductVersion.EP2);
				break;
			case FavoriteMusicType.Rockabilly:
				result = GameUtils.IsInstalled(ProductVersion.SP2);
				break;
			case FavoriteMusicType.HipHop:
				result = GameUtils.IsInstalled(ProductVersion.EP3);
				break;
			case FavoriteMusicType.Country:
			case FavoriteMusicType.RnB:
			case FavoriteMusicType.Songwriter:
				result = GameUtils.IsInstalled(ProductVersion.EP5);
				break;
			case FavoriteMusicType.DarkWave:
				result = GameUtils.IsInstalled(ProductVersion.EP7);
				break;
			case FavoriteMusicType.Disco:
			case FavoriteMusicType.Rap:
			case FavoriteMusicType.Rock:
				result = GameUtils.IsInstalled(ProductVersion.SP8);
				break;
			case FavoriteMusicType.GeekRock:
				result = GameUtils.IsInstalled(ProductVersion.EP9);
				break;
			case FavoriteMusicType.BeachParty:
			case FavoriteMusicType.IslandLife:
				result = GameUtils.IsInstalled(ProductVersion.EP10);
				break;
			case FavoriteMusicType.Horror:
			case FavoriteMusicType.Epic:
			case FavoriteMusicType.Spaghetti_Western:
				result = GameUtils.IsInstalled(ProductVersion.SP9);
				break;
			case FavoriteMusicType.FutureWorld:
				result = GameUtils.IsInstalled(ProductVersion.EP11);
				break;
			}
			return result;
		}

		public void EditCASPart()
		{
			if (EditPart != null)
			{
				EditPart();
			}
		}

		public float GetBlendAmount(BaseBlend blend)
		{
			float result = 0f;
			FacialBlend facialBlend = blend as FacialBlend;
			if (facialBlend != null)
			{
				result = mBuilder.GetFacialBlend(facialBlend.GetKey());
			}
			else
			{
				CompoundBlend compoundBlend = blend as CompoundBlend;
				if (compoundBlend != null && compoundBlend.GetKey().InstanceId == mCurrentCompoundBlendInstance)
				{
					result = mCurrentCompoundBlendAmount;
				}
			}
			return result;
		}

		public void RequestSetBlendAmount(BaseBlend blend, float amount)
		{
			mRequestModelDirty = true;
			Operation operation = CASOperationStack.Instance.Top();
			SetBlendAmountOperation setBlendAmountOperation = operation as SetBlendAmountOperation;
			if (setBlendAmountOperation != null && !setBlendAmountOperation.Finalize && setBlendAmountOperation.Blend.GetKey().InstanceId == blend.GetKey().InstanceId)
			{
				setBlendAmountOperation.Amount = amount;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new SetBlendAmountOperation(blend, amount));
			}
		}

		public void RequestSetDualBlendAmount(BaseBlend blend1, BaseBlend blend2, float amount1, float amount2)
		{
			mRequestModelDirty = true;
			Operation operation = CASOperationStack.Instance.Top();
			DualSetBlendAmountOperation dualSetBlendAmountOperation = operation as DualSetBlendAmountOperation;
			bool flag = true;
			if (dualSetBlendAmountOperation != null && !dualSetBlendAmountOperation.Finalize)
			{
				ulong num = ((blend1 != null) ? blend1.GetKey().InstanceId : 0);
				ulong num2 = ((blend2 != null) ? blend2.GetKey().InstanceId : 0);
				ulong num3 = ((dualSetBlendAmountOperation.Blend1 != null) ? dualSetBlendAmountOperation.Blend1.GetKey().InstanceId : 0);
				ulong num4 = ((dualSetBlendAmountOperation.Blend2 != null) ? dualSetBlendAmountOperation.Blend2.GetKey().InstanceId : 0);
				if (num == num3 || num == num4 || num2 == num3 || num2 == num4)
				{
					flag = false;
				}
			}
			if (!flag)
			{
				dualSetBlendAmountOperation.Blend1 = blend1;
				dualSetBlendAmountOperation.Blend2 = blend2;
				dualSetBlendAmountOperation.Amount1 = amount1;
				dualSetBlendAmountOperation.Amount2 = amount2;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new DualSetBlendAmountOperation(blend1, amount1, blend2, amount2));
			}
		}

		public void RequestFinalizeBlendChanges(BaseBlend blend1, BaseBlend blend2)
		{
			Operation operation = CASOperationStack.Instance.Top();
			if (blend2 == null)
			{
				SetBlendAmountOperation setBlendAmountOperation = operation as SetBlendAmountOperation;
				if (setBlendAmountOperation != null)
				{
					setBlendAmountOperation.Finalize = true;
				}
			}
			else
			{
				DualSetBlendAmountOperation dualSetBlendAmountOperation = operation as DualSetBlendAmountOperation;
				if (dualSetBlendAmountOperation != null)
				{
					dualSetBlendAmountOperation.Finalize = true;
				}
			}
		}

		public ArrayList GetPresetBlendsForRegion(FacialBlend.PresetFacialRegions region, CASAgeGenderFlags species)
		{
			return OutfitUtils.GetPresetBlendsForRegion(region, species);
		}

		public ResourceKey MakeFacialBlendKey(string name)
		{
			ulong inst = ResourceUtils.HashString64(name);
			return new ResourceKey(inst, 56144010u, 0u);
		}

		public ResourceKey MakeCompoundBlendKey(string name)
		{
			ulong inst = ResourceUtils.HashString64(Sims3.Metadata.FacialBlendData.localizationPrefix + name);
			return new ResourceKey(inst, 85848797u, 0u);
		}

		public void RequestMorphFit(float value, bool forceNewOp)
		{
			Operation operation = CASOperationStack.Instance.Top();
			FitOperation fitOperation = operation as FitOperation;
			if (fitOperation != null && !forceNewOp)
			{
				fitOperation.Value = value;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new FitOperation(value));
			}
		}

		public void RequestMorphThin(float value, bool forceNewOp)
		{
			Operation operation = CASOperationStack.Instance.Top();
			ThinOperation thinOperation = operation as ThinOperation;
			if (thinOperation != null && !forceNewOp)
			{
				thinOperation.Value = value;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new ThinOperation(value));
			}
		}

		public void RequestMorphFat(float value, bool forceNewOp)
		{
			Operation operation = CASOperationStack.Instance.Top();
			FatOperation fatOperation = operation as FatOperation;
			if (fatOperation != null && !forceNewOp)
			{
				fatOperation.Value = value;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new FatOperation(value));
			}
		}

		public void RequestMorphThinFat(float thin, float fat, bool forceNewOp)
		{
			Operation operation = CASOperationStack.Instance.Top();
			ThinFatOperation thinFatOperation = operation as ThinFatOperation;
			if (thinFatOperation != null && !forceNewOp)
			{
				thinFatOperation.Thin = thin;
				thinFatOperation.Fat = fat;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new ThinFatOperation(thin, fat));
			}
		}

		public void RequestSetNumCurls(float numCurls, bool finalize)
		{
			SetNumCurlsOperation setNumCurlsOperation = CASOperationStack.Instance.Top() as SetNumCurlsOperation;
			if (setNumCurlsOperation != null && !setNumCurlsOperation.Finalize)
			{
				setNumCurlsOperation.NumCurls = numCurls;
				setNumCurlsOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setNumCurlsOperation = new SetNumCurlsOperation(numCurls, finalize);
				CASOperationStack.Instance.Push(setNumCurlsOperation);
			}
		}

		public float GetNumCurls()
		{
			return mBuilder.NumCurls;
		}

		public void RequestSetFurMap(ResourceKey furMap, bool finalize)
		{
			SetFurMapOperation setFurMapOperation = CASOperationStack.Instance.Top() as SetFurMapOperation;
			if (setFurMapOperation != null && !setFurMapOperation.Finalize)
			{
				setFurMapOperation.FurMap = furMap;
				setFurMapOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setFurMapOperation = new SetFurMapOperation(furMap, finalize);
				CASOperationStack.Instance.Push(setFurMapOperation);
			}
		}

		public ResourceKey GetFurMap()
		{
			return mBuilder.FurMap;
		}

		public void RequestSetCurlSize(float size, bool finalize)
		{
			SetCurlSizeOperation setCurlSizeOperation = CASOperationStack.Instance.Top() as SetCurlSizeOperation;
			if (setCurlSizeOperation != null && !setCurlSizeOperation.Finalize)
			{
				setCurlSizeOperation.Size = size;
				setCurlSizeOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setCurlSizeOperation = new SetCurlSizeOperation(size, finalize);
				CASOperationStack.Instance.Push(setCurlSizeOperation);
			}
		}

		public float GetCurlSize()
		{
			return mBuilder.CurlPixelRadius;
		}

		public ResourceKey GetSkinToneRamp()
		{
			return mBuilder.SkinToneRamp;
		}

		public ResourceKey GetSkinToneKey()
		{
			return mBuilder.SkinTone;
		}

		public List<ResourceKey> GetSkinToneRamps()
		{
			return mSkinToneRamps;
		}

		public void RequestSkinTone(float value, bool forceNewOp)
		{
			Operation operation = CASOperationStack.Instance.Top();
			SkinToneOperation skinToneOperation = operation as SkinToneOperation;
			if (skinToneOperation != null && !forceNewOp)
			{
				skinToneOperation.Value = value;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new SkinToneOperation(value));
			}
		}

		public void RequestSecondaryNormalMapWeight(uint index, float value, bool appendToFacialBlend)
		{
			Operation operation = CASOperationStack.Instance.Top();
			if (appendToFacialBlend)
			{
				DualSetBlendAmountOperation dualSetBlendAmountOperation = operation as DualSetBlendAmountOperation;
				if (dualSetBlendAmountOperation != null)
				{
					dualSetBlendAmountOperation.SetupNormalMapTweak(index, value);
				}
				return;
			}
			SetSecondaryNormalMapWeightOperation setSecondaryNormalMapWeightOperation = operation as SetSecondaryNormalMapWeightOperation;
			if (setSecondaryNormalMapWeightOperation != null && setSecondaryNormalMapWeightOperation.Index == (float)index)
			{
				setSecondaryNormalMapWeightOperation.Value = value;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new SetSecondaryNormalMapWeightOperation(index, value));
			}
		}

		public ArrayList GetSkinTonePresets()
		{
			return mSkinTonePresets;
		}

		public void RequestSetSkinTonePreset(SkinTonePreset preset)
		{
			CASOperationStack.Instance.Push(new SkinTonePresetOperation(preset.skinToneResourceKey, preset.amount, true));
		}

		public void RequestForceSetSkinTonePreset(SkinTonePreset preset)
		{
			CASOperationStack.Instance.Push(new SkinTonePresetOperation(preset.skinToneResourceKey, preset.amount, false));
		}

		public List<FacialBlend> GetFurBlends()
		{
			return GetFurBlends(Species);
		}

		private static bool FurBlendFitsSpecies(FacialBlend blend, CASAgeGenderFlags species, CASAgeGenderFlags age)
		{
			if (age == CASAgeGenderFlags.Elder)
			{
				age = CASAgeGenderFlags.Adult;
			}
			if (blend.GetKey().InstanceId == 17297204532202769992uL)
			{
				return false;
			}
			return blend.SupportsAgeGenderSpecies(species | age);
		}

		private List<FacialBlend> GetFurBlends(CASAgeGenderFlags species)
		{
			List<FacialBlend> list = new List<FacialBlend>();
			if (species != CASAgeGenderFlags.Horse)
			{
				foreach (FacialBlend mFurBlend in mFurBlends)
				{
					if (FurBlendFitsSpecies(mFurBlend, species, Age))
					{
						list.Add(mFurBlend);
					}
				}
			}
			return list;
		}

		public void RequestSetBlendAmounts(Dictionary<FacialBlend, float> blends, bool finalize)
		{
			SetBlendAmountsOperation setBlendAmountsOperation = CASOperationStack.Instance.Top() as SetBlendAmountsOperation;
			if (setBlendAmountsOperation != null && !setBlendAmountsOperation.Finalize)
			{
				setBlendAmountsOperation.Blends = blends;
				setBlendAmountsOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setBlendAmountsOperation = new SetBlendAmountsOperation(blends, finalize);
				CASOperationStack.Instance.Push(setBlendAmountsOperation);
			}
		}

		public List<object> GetHairColorPresets()
		{
			List<object> list = new List<object>();
			KeySearch keySearch = new KeySearch(103965146u);
			foreach (ResourceKey item in keySearch)
			{
				list.Add(item);
			}
			return list;
		}

		public List<ResourceKey> GetMakeupColorPresets()
		{
			List<ResourceKey> list = new List<ResourceKey>();
			KeySearch keySearch = new KeySearch(979742505u);
			foreach (ResourceKey item in keySearch)
			{
				list.Add(item);
			}
			return list;
		}

		public int FindCurrentHairColorPresetIndex(BodyTypes bodyType, bool filterUserOnly)
		{
			Color[] array = new Color[4];
			for (int i = 0; i < 4; i++)
			{
				if (bodyType == BodyTypes.Hair)
				{
					array[i] = mCurrentSimData.HairColors[i].ActiveColor;
				}
				else
				{
					array[i] = mCurrentSimData.FacialHairColors[i].ActiveColor;
				}
			}
			int num = 0;
			KeySearch keySearch = new KeySearch(103965146u);
			foreach (ResourceKey item in keySearch)
			{
				if (!filterUserOnly || (filterUserOnly && DownloadContent.IsCustomContent(item)))
				{
					ColorInfo colorInfo = ColorInfoAccess.GetColorInfo(item);
					if (colorInfo.Colors[0] == array[0] && colorInfo.Colors[1] == array[1] && colorInfo.Colors[2] == array[2] && colorInfo.Colors[3] == array[3])
					{
						return num;
					}
					num++;
				}
			}
			return -1;
		}

		public void RequestSetHairColorPreset(BodyTypes bodyType, ResourceKey key)
		{
			CASOperationStack.Instance.Push(new SetHairColorPresetOperation(bodyType, key));
		}

		public Color GetHairColor(BodyTypes bodyType, int index)
		{
			GeneticColor geneticColor;
			switch (bodyType)
			{
			case BodyTypes.Beard:
				geneticColor = mCurrentSimData.FacialHairColors[index];
				break;
			case BodyTypes.Eyebrows:
				geneticColor = mCurrentSimData.EyebrowColor;
				break;
			case BodyTypes.BodyHairUpperChest:
			case BodyTypes.BodyHairStomach:
			case BodyTypes.BodyHairLowerBack:
			case BodyTypes.BodyHairUpperBack:
			case BodyTypes.BodyHairFullBack:
			case BodyTypes.BodyHairForearms:
			case BodyTypes.BodyHairCalves:
			case BodyTypes.BodyHairFeet:
				geneticColor = mCurrentSimData.BodyHairColor;
				break;
			default:
				geneticColor = mCurrentSimData.HairColors[index];
				break;
			case BodyTypes.PetMane:
			{
				SimDescription simDescription2 = mCurrentSimData as SimDescription;
				if (simDescription2 != null)
				{
					HorseManager horseManager2 = simDescription2.PetManager as HorseManager;
					geneticColor = ((horseManager2 == null) ? mCurrentSimData.HairColors[index] : horseManager2.ManeHairColors[index]);
				}
				else
				{
					geneticColor = mCurrentSimData.HairColors[index];
				}
				break;
			}
			case BodyTypes.PetTail:
			{
				SimDescription simDescription3 = mCurrentSimData as SimDescription;
				if (simDescription3 != null)
				{
					HorseManager horseManager3 = simDescription3.PetManager as HorseManager;
					geneticColor = ((horseManager3 == null) ? mCurrentSimData.HairColors[index] : horseManager3.TailHairColors[index]);
				}
				else
				{
					geneticColor = mCurrentSimData.HairColors[index];
				}
				break;
			}
			case BodyTypes.PetHooves:
			{
				SimDescription simDescription4 = mCurrentSimData as SimDescription;
				if (simDescription4 != null)
				{
					HorseManager horseManager4 = simDescription4.PetManager as HorseManager;
					geneticColor = ((horseManager4 == null) ? mCurrentSimData.HairColors[index] : horseManager4.HoofHairColors[index]);
				}
				else
				{
					geneticColor = mCurrentSimData.HairColors[index];
				}
				break;
			}
			case BodyTypes.PetBeard:
			{
				SimDescription simDescription = mCurrentSimData as SimDescription;
				if (simDescription != null)
				{
					HorseManager horseManager = simDescription.PetManager as HorseManager;
					geneticColor = ((horseManager == null) ? mCurrentSimData.HairColors[index] : horseManager.UnicornBeardHairColors[index]);
				}
				else
				{
					geneticColor = mCurrentSimData.HairColors[index];
				}
				break;
			}
			}
			return geneticColor.ActiveColor;
		}

		public void RequestSetHairColor(BodyTypes bodyType, int index, Color color, bool finalize)
		{
			mRequestModelDirty = true;
			Operation operation = CASOperationStack.Instance.Top();
			SetHairColorOperation setHairColorOperation = operation as SetHairColorOperation;
			if (setHairColorOperation != null && setHairColorOperation.BodyType == bodyType && index == setHairColorOperation.Index && !setHairColorOperation.Finalize)
			{
				setHairColorOperation.Color = color;
				setHairColorOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new SetHairColorOperation(bodyType, index, color));
			}
		}

		public void RequestBeardUsesHairColor(bool value)
		{
			CASOperationStack.Instance.Push(new SetBeardUseHairColorOperation(value));
		}

		public void RequestEyebrowsUseHairColor(bool value)
		{
			CASOperationStack.Instance.Push(new SetEyebrowsUseHairColorOperation(value));
		}

		public void RequestBodyHairUseHairColor(bool value)
		{
			CASOperationStack.Instance.Push(new SetBodyHairUseHairColorOperation(value));
		}

		public void RequestSetAllHairColor(BodyTypes bodyType, List<Color> colors, bool includeEyeBrow, Color eyeBrowColor, bool finalize)
		{
			mRequestModelDirty = true;
			Operation operation = CASOperationStack.Instance.Top();
			SetAllHairColorOperation setAllHairColorOperation = operation as SetAllHairColorOperation;
			if (setAllHairColorOperation != null && setAllHairColorOperation.BodyType == bodyType && !setAllHairColorOperation.Finalize)
			{
				setAllHairColorOperation.Colors = colors.ToArray();
				setAllHairColorOperation.Color = eyeBrowColor;
				setAllHairColorOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new SetAllHairColorOperation(bodyType, colors.ToArray(), includeEyeBrow, eyeBrowColor));
			}
		}

		public void CreateHousehold()
		{
			if (mHouseholdScriptHandle == Simulator.kBadObjectGuid)
			{
				mHouseholdScriptHandle = Household.Create().ObjectId;
			}
		}

		public ThumbnailKey GetHouseholdThumbnailKey()
		{
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			ThumbnailManager.GenerateHouseholdThumbnail(household.HouseholdId, household.HouseholdId, ThumbnailSizeMask.Large | ThumbnailSizeMask.ExtraLarge);
			ResourceKey objectDescKey = new ResourceKey(household.HouseholdId, 188367198u, 0u);
			return new ThumbnailKey(objectDescKey, ThumbnailSize.ExtraLarge);
		}

		public List<ISimDescription> GetSimsInHousehold()
		{
			List<ISimDescription> list = new List<ISimDescription>();
			if (mHouseholdScriptHandle.IsValid)
			{
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				Household household = proxy.Target as Household;
				for (int i = 0; i < household.CurrentMembers.Count; i++)
				{
					list.Add(household.CurrentMembers[i].mSimDescription);
				}
			}
			return list;
		}

		public bool SetHouseholdStartingFunds()
		{
			if (mHouseholdScriptHandle.IsValid)
			{
				new List<ISimDescription>();
				IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
				Household household = proxy.Target as Household;
				List<ISimDescription> list = new List<ISimDescription>();
				for (int i = 0; i < household.CurrentMembers.Count; i++)
				{
					list.Add(household.CurrentMembers[i].mSimDescription);
				}
				household.SetFamilyFunds(GetHouseholdStartingFunds(list));
				return true;
			}
			return false;
		}

		public static int GetHouseholdStartingFunds(List<ISimDescription> sims)
		{
			int num = kStartingFundsForFamily - kMoneyPerAdultElder;
			foreach (ISimDescription sim in sims)
			{
				if (sim.IsHuman)
				{
					switch (sim.Age)
					{
					case CASAgeGenderFlags.Baby:
						num += kMoneyPerBaby;
						break;
					case CASAgeGenderFlags.Toddler:
						num += kMoneyPerToddler;
						break;
					case CASAgeGenderFlags.Child:
						num += kMoneyPerChild;
						break;
					case CASAgeGenderFlags.Teen:
						num += kMoneyPerTeen;
						break;
					case CASAgeGenderFlags.YoungAdult:
					case CASAgeGenderFlags.Adult:
					case CASAgeGenderFlags.Elder:
						num += kMoneyPerAdultElder;
						break;
					}
				}
				else
				{
					switch (sim.Species)
					{
					case CASAgeGenderFlags.Dog:
						num += kMoneyPerDog;
						break;
					case CASAgeGenderFlags.LittleDog:
						num += kMoneyPerLittleDog;
						break;
					case CASAgeGenderFlags.Cat:
						num += kMoneyPerCat;
						break;
					case CASAgeGenderFlags.Horse:
						num += kMoneyPerHorse;
						break;
					}
				}
			}
			return num;
		}

		public void DumpHousehold()
		{
			string text = "";
			IScriptProxy proxy = Simulator.GetProxy(mHouseholdScriptHandle);
			Household household = proxy.Target as Household;
			foreach (SimDescription allSimDescription in household.AllSimDescriptions)
			{
				SimOutfit simOutfit = allSimDescription.GetOutfits(OutfitCategories.Everyday)[0] as SimOutfit;
				string text2 = text;
				text = text2 + allSimDescription.FirstName + " " + allSimDescription.FirstName + "Outfit.EveryDay[0] : " + simOutfit.Key.ToString() + "\n";
			}
		}

		public void ResetPreviewSim()
		{
			RequestGenderChange(mBuilder.Gender);
		}

		public void ReplacePart(CASPart newPart, string preset)
		{
			List<CASPart> wornParts = mBuilder.GetWornParts(newPart.BodyType);
			if (wornParts.Count > 0 && newPart.Key == wornParts[0].Key)
			{
				CASOperationStack.Instance.Active.AddStep(new ApplyPresetStringToPartStep(newPart, preset));
				return;
			}
			if (!BodyTypeCanHaveMultiples(newPart.BodyType))
			{
				RemoveSlotParts(newPart.BodyType);
			}
			RequestAddPart(newPart, preset);
			if (CommandLine.FindSwitch("enableCABEditing") != null)
			{
				return;
			}
			switch (newPart.BodyType)
			{
			case BodyTypes.BodyHairUpperBack:
				RemoveSlotParts(BodyTypes.BodyHairFullBack);
				break;
			case BodyTypes.BodyHairLowerBack:
				RemoveSlotParts(BodyTypes.BodyHairFullBack);
				break;
			case BodyTypes.BodyHairFullBack:
				RemoveSlotParts(BodyTypes.BodyHairLowerBack);
				RemoveSlotParts(BodyTypes.BodyHairUpperBack);
				break;
			case BodyTypes.FullBody:
				RemoveSlotParts(BodyTypes.LowerBody);
				RemoveSlotParts(BodyTypes.UpperBody);
				break;
			case BodyTypes.LowerBody:
				if (mBuilder.GetWornParts(BodyTypes.UpperBody).Count == 0)
				{
					RemoveSlotParts(BodyTypes.FullBody);
					AddRandomPartAndPreset(BodyTypes.UpperBody);
				}
				break;
			case BodyTypes.UpperBody:
				if (mBuilder.GetWornParts(BodyTypes.LowerBody).Count == 0)
				{
					RemoveSlotParts(BodyTypes.FullBody);
					AddRandomPartAndPreset(BodyTypes.LowerBody);
				}
				break;
			}
		}

		public void RequestAddPartAndCommitPreset(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset)
		{
			CASOperationStack.Instance.Push(new AddPartAndCommitPresetEntryOperation(part, preset));
		}

		public void RequestCommitPresetToPart(CASPart part, string preset)
		{
			CASOperationStack.Instance.Push(new CommitPresetStringToPartOperation(part, preset));
		}

		public void RequestCommitPresetToPart(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset)
		{
			CASOperationStack.Instance.Push(new CommitPresetEntryToPartOperation(part, preset));
		}

		public void RequestCommitPresetToPart(CASPart part, string preset, bool finalize)
		{
			CASOperationStack.Instance.RequestClearRedo();
			CommitPresetStringToPartOperation commitPresetStringToPartOperation = CASOperationStack.Instance.Top() as CommitPresetStringToPartOperation;
			if (commitPresetStringToPartOperation != null && !commitPresetStringToPartOperation.Finalize && commitPresetStringToPartOperation.Part.Key == part.Key)
			{
				commitPresetStringToPartOperation.Part = part;
				commitPresetStringToPartOperation.Preset = preset;
				commitPresetStringToPartOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				commitPresetStringToPartOperation = new CommitPresetStringToPartOperation(part, preset);
				commitPresetStringToPartOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(commitPresetStringToPartOperation);
			}
		}

		public void RequestCommitPresetToPart(CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset, bool finalize)
		{
			CASOperationStack.Instance.RequestClearRedo();
			CommitPresetEntryToPartOperation commitPresetEntryToPartOperation = CASOperationStack.Instance.Top() as CommitPresetEntryToPartOperation;
			if (commitPresetEntryToPartOperation != null && !commitPresetEntryToPartOperation.Finalize && commitPresetEntryToPartOperation.Part.Key == part.Key)
			{
				commitPresetEntryToPartOperation.Part = part;
				commitPresetEntryToPartOperation.Preset = preset;
				commitPresetEntryToPartOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				commitPresetEntryToPartOperation = new CommitPresetEntryToPartOperation(part, preset);
				commitPresetEntryToPartOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(commitPresetEntryToPartOperation);
			}
		}

		public void RequestFinalizeCommitPresetToPart()
		{
			CASOperationStack.Instance.RequestClearRedo();
			CommitPresetEntryToPartOperation commitPresetEntryToPartOperation = CASOperationStack.Instance.Top() as CommitPresetEntryToPartOperation;
			if (commitPresetEntryToPartOperation != null && !commitPresetEntryToPartOperation.Finalize)
			{
				commitPresetEntryToPartOperation.Finalize = true;
			}
			commitPresetEntryToPartOperation = CASOperationStack.Instance.Active as CommitPresetEntryToPartOperation;
			if (commitPresetEntryToPartOperation != null && !commitPresetEntryToPartOperation.Finalize)
			{
				commitPresetEntryToPartOperation.Finalize = true;
			}
			CommitPresetStringToPartOperation commitPresetStringToPartOperation = CASOperationStack.Instance.Top() as CommitPresetStringToPartOperation;
			if (commitPresetStringToPartOperation != null && !commitPresetStringToPartOperation.Finalize)
			{
				commitPresetStringToPartOperation.Finalize = true;
			}
			commitPresetStringToPartOperation = CASOperationStack.Instance.Active as CommitPresetStringToPartOperation;
			if (commitPresetStringToPartOperation != null && !commitPresetStringToPartOperation.Finalize)
			{
				commitPresetStringToPartOperation.Finalize = true;
			}
		}

		public void RequestPeltHueShift(Vector3 targetHSV, CASPart basePart, List<CASPart> partsToShift, bool finalize)
		{
			CASOperationStack.Instance.RequestClearRedo();
			HueShiftPeltOperation hueShiftPeltOperation = CASOperationStack.Instance.Top() as HueShiftPeltOperation;
			if (hueShiftPeltOperation != null && !hueShiftPeltOperation.Finalize)
			{
				hueShiftPeltOperation.TargetHSV = targetHSV;
				hueShiftPeltOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				hueShiftPeltOperation = ((hueShiftPeltOperation == null) ? new HueShiftPeltOperation(targetHSV, basePart, partsToShift, null, Vector3.Invalid) : new HueShiftPeltOperation(targetHSV, basePart, partsToShift, hueShiftPeltOperation.SourceHSVs, hueShiftPeltOperation.TargetHSV));
				hueShiftPeltOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(hueShiftPeltOperation);
			}
		}

		public void RequestFinalizePeltHueShift()
		{
			CASOperationStack.Instance.RequestClearRedo();
			HueShiftPeltOperation hueShiftPeltOperation = CASOperationStack.Instance.Top() as HueShiftPeltOperation;
			if (hueShiftPeltOperation != null && !hueShiftPeltOperation.Finalize)
			{
				hueShiftPeltOperation.Finalize = true;
			}
			hueShiftPeltOperation = CASOperationStack.Instance.Active as HueShiftPeltOperation;
			if (hueShiftPeltOperation != null && !hueShiftPeltOperation.Finalize)
			{
				hueShiftPeltOperation.Finalize = true;
			}
		}

		public void RequestSetPeltLayersOpacity(CASPart part, List<CASPart> mLinkedParts, float newOpacity, bool finalize)
		{
			SetPeltLayersOpacityOperation setPeltLayersOpacityOperation = CASOperationStack.Instance.Top() as SetPeltLayersOpacityOperation;
			if (setPeltLayersOpacityOperation != null && !setPeltLayersOpacityOperation.Finalize && setPeltLayersOpacityOperation.Part.Key == part.Key)
			{
				setPeltLayersOpacityOperation.Opacity = newOpacity;
				setPeltLayersOpacityOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setPeltLayersOpacityOperation = new SetPeltLayersOpacityOperation(part, mLinkedParts, newOpacity);
				setPeltLayersOpacityOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(setPeltLayersOpacityOperation);
			}
		}

		public void RequestSetPeltLayersRotation(CASPart part, List<CASPart> mLinkedParts, Vector2 centerPoint, float newRotation, bool finalize)
		{
			SetPeltLayersRotationOperation setPeltLayersRotationOperation = CASOperationStack.Instance.Top() as SetPeltLayersRotationOperation;
			if (setPeltLayersRotationOperation != null && !setPeltLayersRotationOperation.Finalize && setPeltLayersRotationOperation.Part.Key == part.Key)
			{
				setPeltLayersRotationOperation.Rotation = newRotation;
				setPeltLayersRotationOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setPeltLayersRotationOperation = new SetPeltLayersRotationOperation(part, mLinkedParts, centerPoint, newRotation);
				setPeltLayersRotationOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(setPeltLayersRotationOperation);
			}
		}

		public void RequestSetPeltLayersTranslationScale(CASPart part, List<CASPart> mLinkedParts, float scaleScaleX, float scaleScaleY, Vector2 newCenterPoint, Vector2 oldCenterPoint, bool finalize)
		{
			SetPeltLayersTranslationScaleOperation setPeltLayersTranslationScaleOperation = CASOperationStack.Instance.Top() as SetPeltLayersTranslationScaleOperation;
			if (setPeltLayersTranslationScaleOperation != null && !setPeltLayersTranslationScaleOperation.Finalize && setPeltLayersTranslationScaleOperation.Part.Key == part.Key)
			{
				setPeltLayersTranslationScaleOperation.ScaleScaleX = scaleScaleX;
				setPeltLayersTranslationScaleOperation.ScaleScaleY = scaleScaleY;
				setPeltLayersTranslationScaleOperation.NewCenterPoint = newCenterPoint;
				setPeltLayersTranslationScaleOperation.Finalize = finalize;
				RequestReapply();
			}
			else
			{
				setPeltLayersTranslationScaleOperation = new SetPeltLayersTranslationScaleOperation(part, mLinkedParts, scaleScaleX, scaleScaleY, newCenterPoint, oldCenterPoint);
				setPeltLayersTranslationScaleOperation.Finalize = finalize;
				CASOperationStack.Instance.Push(setPeltLayersTranslationScaleOperation);
			}
		}

		public void RequestBlendChange(FacialBlend facialBlend, float amount)
		{
			float facialBlend2 = mBuilder.GetFacialBlend(facialBlend.GetKey());
			CASOperationStack.Instance.Active.AddStep(new BlendChangeStep(facialBlend, amount, facialBlend2));
		}

		public void RequestSetOutfit(SimOutfit newOutfit)
		{
			CASOperationStack.Instance.Push(new SetOutfitOperation(newOutfit));
		}

		public void RequestSetCoat(SimOutfit newOutfit, bool colorationOnly)
		{
			CASOperationStack.Instance.Push(new SetCoatOperation(newOutfit, colorationOnly));
		}

		public void RequestStateOutfit(OutfitCategories category, int index, SimOutfit newOutfit)
		{
			CASOperationStack.Instance.Push(new SetStateOutfitOperation(category, index, newOutfit));
		}

		public void DumpCASData()
		{
			if (mBuilder == null)
			{
				return;
			}
			uint fileHandle = 0u;
			string text = Simulator.CreateExportFile(ref fileHandle, "CASData");
			if (fileHandle == 0)
			{
				return;
			}
			CustomXmlWriter customXmlWriter = new CustomXmlWriter(fileHandle);
			customXmlWriter.WriteStartDocument();
			customXmlWriter.WriteStartElement("CASDataExport");
			foreach (CASPart part in mBuilder.Parts)
			{
				customXmlWriter.WriteStartElement(part.BodyType.ToString());
				customXmlWriter.WriteElementString("Asset", CASUtils.PartDataGetName(part.Key));
				if (part.BodyType == BodyTypes.PeltLayer)
				{
					customXmlWriter.WriteElementString("Layer", OutfitUtils.LayerFromResourceKey(part.Key).ToString());
				}
				string partPreset = GetCurrentOutfit().GetPartPreset(part.Key);
				if (partPreset != null)
				{
					XmlDocument xmlDocument = new XmlDocument();
					xmlDocument.InnerXml = partPreset;
					ConvertKeysToNameForNode(xmlDocument);
					customXmlWriter.WriteElementString("Preset", xmlDocument.InnerXml);
				}
				customXmlWriter.WriteEndElement();
			}
			if (mBuilder.Species == CASAgeGenderFlags.Human)
			{
				customXmlWriter.WriteStartElement("SkinTone");
				customXmlWriter.WriteElementString("Asset", CASUtils.PartDataGetName(mBuilder.SkinTone));
				customXmlWriter.WriteElementString("Ramp", CASUtils.PartDataGetName(mBuilder.SkinToneRamp));
				customXmlWriter.WriteElementString("Index", mBuilder.SkinToneIndex.ToString());
				customXmlWriter.WriteEndElement();
				customXmlWriter.WriteStartElement("HairColor");
				customXmlWriter.WriteElementString("Red", mBuilder.HairBaseColor.x.ToString());
				customXmlWriter.WriteElementString("Green", mBuilder.HairBaseColor.y.ToString());
				customXmlWriter.WriteElementString("Blue", mBuilder.HairBaseColor.z.ToString());
				customXmlWriter.WriteEndElement();
				customXmlWriter.WriteStartElement("BodyMorphs");
				customXmlWriter.WriteElementString("Fat", mBuilder.MorphFat.ToString());
				customXmlWriter.WriteElementString("Fit", mBuilder.MorphFit.ToString());
				customXmlWriter.WriteElementString("Thin", mBuilder.MorphThin.ToString());
				customXmlWriter.WriteElementString("Special", mBuilder.MorphSpecial.ToString());
				customXmlWriter.WriteEndElement();
			}
			else
			{
				customXmlWriter.WriteStartElement("ShaderParams");
				customXmlWriter.WriteElementString("CurlPixelRadius", mBuilder.CurlPixelRadius.ToString());
				customXmlWriter.WriteElementString("NumCurls", mBuilder.NumCurls.ToString());
				customXmlWriter.WriteEndElement();
			}
			customXmlWriter.WriteStartElement("FacialBlends");
			foreach (ResourceKey facialBlend in mBuilder.FacialBlends)
			{
				if (facialBlend.TypeId == 56144010)
				{
					customXmlWriter.WriteElementString(CASUtils.PartDataGetName(facialBlend), mBuilder.GetFacialBlend(facialBlend).ToString());
				}
			}
			customXmlWriter.WriteEndElement();
			customXmlWriter.WriteStartElement("FurBlends");
			foreach (ResourceKey facialBlend2 in mBuilder.FacialBlends)
			{
				if (facialBlend2.TypeId == 2480425025u)
				{
					customXmlWriter.WriteElementString(CASUtils.PartDataGetName(facialBlend2), mBuilder.GetFacialBlend(facialBlend2).ToString());
				}
			}
			customXmlWriter.WriteEndElement();
			customXmlWriter.WriteStartElement("BoneDeltas");
			uint numBones = mBuilder.GetNumBones();
			Vector3 position = default(Vector3);
			Vector3 scale = default(Vector3);
			Quaternion orientation = default(Quaternion);
			for (uint num = 0u; num < numBones; num++)
			{
				string boneDelta = mBuilder.GetBoneDelta(num, ref position, ref orientation, ref scale);
				if (boneDelta != null && boneDelta.Length > 0 && (position.LengthSqr() > 0f || orientation.n != 0f || scale.LengthSqr() > 0f))
				{
					CustomXmlAttribute[] attributes = new CustomXmlAttribute[4]
					{
						new CustomXmlAttribute("Name", boneDelta),
						new CustomXmlAttribute("Position", position.ToString()),
						new CustomXmlAttribute("Rotation", orientation.v.ToString() + ", " + orientation.n),
						new CustomXmlAttribute("Scale", scale.ToString())
					};
					customXmlWriter.WriteStartElement("BoneDelta", attributes);
					customXmlWriter.WriteEndElement();
				}
			}
			customXmlWriter.WriteEndElement();
			customXmlWriter.WriteEndElement();
			customXmlWriter.WriteEndDocument();
			StyledNotification.Format format = new StyledNotification.Format("Visible sim export written to '" + text + "'.", StyledNotification.NotificationStyle.kGameMessageNegative);
			StyledNotification.Show(format);
		}

		public void ConvertKeysToNameForNode(XmlNode node)
		{
			if (node.Attributes != null)
			{
				ResourceKey partKey = default(ResourceKey);
				foreach (XmlAttribute attribute in node.Attributes)
				{
					if (string.Compare(attribute.Value, 0, "key:", 0, 4) == 0)
					{
						string[] array = attribute.Value.Split(':');
						partKey.TypeId = uint.Parse(array[1], NumberStyles.AllowHexSpecifier);
						partKey.GroupId = uint.Parse(array[2], NumberStyles.AllowHexSpecifier);
						partKey.InstanceId = ulong.Parse(array[3], NumberStyles.AllowHexSpecifier);
						attribute.Value = CASUtils.PartDataGetName(partKey);
					}
				}
			}
			if (node.ChildNodes == null)
			{
				return;
			}
			foreach (XmlNode childNode in node.ChildNodes)
			{
				ConvertKeysToNameForNode(childNode);
			}
		}

		public void RequestRemovePart(CASPart part)
		{
			CASOperationStack.Instance.Active.AddStep(new RemoveCASPartStep(part));
		}

		public void RequestRemoveParts(CASPart[] parts)
		{
			CASOperationStack.Instance.Active.AddStep(new RemoveCASPartsStep(parts));
		}

		public void RequestAddPart(CASPart part, string preset)
		{
			CASOperationStack.Instance.Active.AddStep(new AddCASPartStep(part));
			CASOperationStack.Instance.Active.AddStep(new ApplyPresetStringToPartStep(part, preset));
			if (RobotDataManager.IsRobotPart(part.Key.InstanceId))
			{
				if (part.BodyType == BodyTypes.Hair)
				{
					List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.Hair);
					CASPart oldHeadPart = ((wornParts == null || wornParts.Count <= 0) ? default(CASPart) : wornParts[0]);
					CASOperationStack.Instance.Active.AddStep(new SetUpRobotFacialVFXStep(oldHeadPart));
				}
				if (part.BodyType == BodyTypes.LowerBody)
				{
					List<CASPart> wornParts2 = Instance.GetWornParts(BodyTypes.LowerBody);
					CASPart oldPart = ((wornParts2 == null || wornParts2.Count <= 0) ? default(CASPart) : wornParts2[0]);
					CASOperationStack.Instance.Active.AddStep(new SetUpRobotHoverVFXStep(oldPart));
				}
			}
		}

		public void RemoveSlotParts(BodyTypes bodyType)
		{
			if (SlotWorn(bodyType))
			{
				RequestRemovePart(mBuilder.GetWornParts(bodyType)[0]);
			}
		}

		public void AddRandomPartAndPreset(BodyTypes bodyRegion)
		{
			CASPart randomPart = GetRandomPart(bodyRegion);
			string preset = "";
			uint num = CASUtils.PartDataNumPresets(randomPart.Key);
			if (num != 0)
			{
				preset = CASUtils.PartDataGetPreset(randomPart.Key, (uint)RandomUtil.GetInt((int)(num - 1)));
			}
			RequestAddPart(randomPart, preset);
		}

		public void RequestClearBuilder()
		{
			CASOperationStack.Instance.Push(new ClearBuilderOperation());
		}

		public void RequestClearStack()
		{
			CASOperationStack.Instance.Push(new ClearStackOperation());
		}

		public void RequestClearChangeReport()
		{
			CASChangeReporter.Instance.ClearChanges();
			CASChangeReporter.Instance.CasCancelled = true;
		}

		public void RequestSetCategory(OutfitCategories category, bool same)
		{
			Operation active = CASOperationStack.Instance.Active;
			SetCategoryOperation setCategoryOperation = active as SetCategoryOperation;
			if (setCategoryOperation != null)
			{
				setCategoryOperation.Category = category;
				RequestReapply();
			}
			else if (!same)
			{
				CASOperationStack.Instance.Push(new SetCategoryOperation(category));
			}
		}

		public void RequestSetOutfitIndex(int index)
		{
			CASOperationStack.Instance.Push(new SetOutfitIndexOperation(index));
		}

		public void RequestRemoveOutfit(OutfitCategories category, int index, bool undoable)
		{
			CASOperationStack.Instance.Push(new RemoveOutfitOperation(category, index, undoable));
		}

		public void RequestAddSelectOutfit(OutfitCategories category)
		{
			CASOperationStack.Instance.Push(new AddSelectOutfitOperation(category));
		}

		public void RequestSetAgeGenderSpecies(CASAgeGenderFlags ageGenderSpecies)
		{
			CASAgeGenderFlags cASAgeGenderFlags = ageGenderSpecies & CASAgeGenderFlags.AgeMask;
			CASAgeGenderFlags cASAgeGenderFlags2 = ageGenderSpecies & CASAgeGenderFlags.GenderMask;
			CASAgeGenderFlags cASAgeGenderFlags3 = ageGenderSpecies & CASAgeGenderFlags.SpeciesMask;
			if (cASAgeGenderFlags != mBuilder.Age)
			{
				RequestAgeChange(cASAgeGenderFlags);
			}
			if (cASAgeGenderFlags2 != mBuilder.Gender)
			{
				RequestGenderChange(cASAgeGenderFlags2);
			}
			if (cASAgeGenderFlags3 != mBuilder.Species)
			{
				RequestSpeciesChange(cASAgeGenderFlags3);
			}
		}

		public void RequestRandomizeFace()
		{
			CASOperationStack.Instance.Push(new RandomizeFaceOperation());
		}

		public void RequestRandomizeSim()
		{
			CASOperationStack.Instance.Push(new RandomizeSimOperation());
		}

		public void RequestRandomizeRobot()
		{
			CASOperationStack.Instance.Push(new RandomizeRobotOperation());
		}

		public void RequestRandomizePetShape()
		{
			CASOperationStack.Instance.Push(new RandomizePetShapeOperation());
		}

		public void RequestRandomizePetCoat()
		{
			CASOperationStack.Instance.Push(new RandomizePetCoatOperation());
		}

		public void RequestRandomizePet()
		{
			CASOperationStack.Instance.Push(new RandomizePetOperation());
		}

		public void RequestReapply()
		{
			CASOperationStack.Instance.RequestReapply();
		}

		public void RequestRandomizeName()
		{
			CASOperationStack.Instance.Push(new RandomizeNameOperation());
		}

		private void RandomizeDesign(CASPart part)
		{
			KeyValuePair<string, Dictionary<string, Complate>> randomDesign = OutfitUtils.GetRandomDesign(mBuilder, part);
			CASOperationStack.Instance.Active.AddStep(new ReplacePresetEntryForPartStep(part, randomDesign, GetSingleton().mBuilder.GetDesignPresetString(part)));
		}

		public void RequestDualSetBlendAmount(BaseBlend blend1, float amount1, BaseBlend blend2, float amount2)
		{
			Operation operation = CASOperationStack.Instance.Top();
			DualSetBlendAmountOperation dualSetBlendAmountOperation = operation as DualSetBlendAmountOperation;
			if (dualSetBlendAmountOperation != null && dualSetBlendAmountOperation.Blend1.GetKey().InstanceId == blend1.GetKey().InstanceId && dualSetBlendAmountOperation.Blend2.GetKey().InstanceId == blend2.GetKey().InstanceId)
			{
				dualSetBlendAmountOperation.Amount1 = amount1;
				dualSetBlendAmountOperation.Amount2 = amount2;
				RequestReapply();
			}
			else
			{
				CASOperationStack.Instance.Push(new DualSetBlendAmountOperation(blend1, amount1, blend2, amount2));
			}
		}

		public void RequestGenderChange(CASAgeGenderFlags newGender)
		{
			CASOperationStack.Instance.Push(new SetGenderOperation(newGender));
		}

		public void RequestAgeChange(CASAgeGenderFlags newAge)
		{
			CASOperationStack.Instance.Push(new SetAgeOperation(newAge));
		}

		public void RequestSpeciesChange(CASAgeGenderFlags newSpecies)
		{
			CASOperationStack.Instance.Push(new SetSpeciesOperation(newSpecies));
		}

		public void RequestSpeciesAndBreed(CASAgeGenderFlags newSpecies, SimOutfit newOutfit)
		{
			CASOperationStack.Instance.Push(new SetSpeciesAndBreedOperation(newSpecies, newOutfit));
		}

		public void RequestSetBreed(SimOutfit newOutfit)
		{
			CASOperationStack.Instance.Push(new SetBreedOperation(newOutfit));
		}

		public void RequestSetBlendAmount(string blendName, float amount)
		{
			BaseBlend blendFromName = GetBlendFromName(blendName);
			RequestSetBlendAmount(blendFromName, amount);
		}

		private void ClearCurrentCompoundBlend()
		{
			mCurrentCompoundBlendInstance = 0uL;
		}

		private void SetBlendAmount(BaseBlend blend, float amount, bool fromCompound)
		{
			FacialBlend facialBlend = blend as FacialBlend;
			if (facialBlend != null)
			{
				if (!fromCompound)
				{
					mCurrentCompoundBlendInstance = 0uL;
				}
				RequestBlendChange(facialBlend, amount);
				return;
			}
			CompoundBlend compoundBlend = blend as CompoundBlend;
			CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
			mCurrentCompoundBlendAmount = amount;
			if (compoundBlend.GetKey().InstanceId != mCurrentCompoundBlendInstance)
			{
				uint compoundBlendRegions = GetCompoundBlendRegions(compoundBlend);
				mCurrentCompoundBlendInstance = compoundBlend.GetKey().InstanceId;
				mComponentBlendBaseValues.Clear();
				CompoundBlend.BlendInfo[] array = blends;
				for (int i = 0; i < array.Length; i++)
				{
					CompoundBlend.BlendInfo blendInfo = array[i];
					FacialBlend blend2 = new FacialBlend(blendInfo.key);
					mComponentBlendBaseValues[blendInfo.key.InstanceId] = GetBlendAmount(blend2);
				}
				foreach (object mFacialBlend in mFacialBlends)
				{
					FacialBlend facialBlend2 = mFacialBlend as FacialBlend;
					if (facialBlend2 != null && (double)GetBlendAmount(facialBlend2) != 0.0 && (facialBlend2.GetRegionFlags() & compoundBlendRegions) != 0)
					{
						mComponentBlendBaseValues[facialBlend2.GetKey().InstanceId] = GetBlendAmount(facialBlend2);
					}
				}
			}
			Hashtable hashtable = new Hashtable();
			foreach (DictionaryEntry mComponentBlendBaseValue in mComponentBlendBaseValues)
			{
				ulong num = (ulong)mComponentBlendBaseValue.Key;
				hashtable[num] = (1f - amount) * (float)mComponentBlendBaseValue.Value;
			}
			CompoundBlend.BlendInfo[] array2 = blends;
			for (int j = 0; j < array2.Length; j++)
			{
				CompoundBlend.BlendInfo blendInfo2 = array2[j];
				float num2 = amount * blendInfo2.amount;
				hashtable[blendInfo2.key.InstanceId] = (float)hashtable[blendInfo2.key.InstanceId] + num2;
			}
			ResourceKey key = new ResourceKey(0uL, 56144010u, blend.GetKey().GroupId);
			foreach (DictionaryEntry mComponentBlendBaseValue2 in mComponentBlendBaseValues)
			{
				key.InstanceId = (ulong)mComponentBlendBaseValue2.Key;
				SetBlendAmount(new FacialBlend(key), (float)hashtable[key.InstanceId], true);
			}
		}

		public void RequestRandomDesign(CASPart part)
		{
			CASOperationStack.Instance.Push(new RandomizeDesignOperation(part));
		}

		public void RequestRandomizeTraits()
		{
			CASOperationStack.Instance.Push(new RandomizeTraitsOperation());
		}

		public void RequestSetTraits(List<ulong> traits, bool playTraitAnimations)
		{
			List<TraitNames> list = new List<TraitNames>();
			foreach (ulong trait in traits)
			{
				list.Add((TraitNames)trait);
			}
			CASOperationStack.Instance.Push(new SetTraitsOperation(list, playTraitAnimations));
		}

		public void RequestSetTraits(List<ulong> traits)
		{
			RequestSetTraits(traits, true);
		}

		public void RequestAddTrait(TraitNames traitGuid)
		{
			CASOperationStack.Instance.Push(new AddTraitOperation(traitGuid));
		}

		public void RequestRemoveTrait(TraitNames traitGuid)
		{
			CASOperationStack.Instance.Push(new RemoveTraitOperation(traitGuid));
		}

		public void RequestSetFavoriteFood(FavoriteFoodType favoriteFood)
		{
			CASOperationStack.Instance.Push(new SetFavoriteFoodOperation(favoriteFood));
		}

		public void RequestSetFavoriteMusic(FavoriteMusicType favoriteMusic)
		{
			CASOperationStack.Instance.Push(new SetFavoriteMusicOperation(favoriteMusic));
		}

		public void RequestSetFavoriteColor(Color favoriteColor)
		{
			CASOperationStack.Instance.Push(new SetFavoriteColorOperation(favoriteColor));
		}

		public void RequestSetSign(Zodiac zodiac)
		{
			CASOperationStack.Instance.Push(new SetSignOperation(zodiac));
		}

		public void RequestRandomFavorites(FavoriteFoodType food, FavoriteMusicType music, Color color)
		{
			CASOperationStack.Instance.Push(new RandomizeFavoriteOperation(food, music, color));
		}

		public void RequestSetVoiceVariation(VoiceVariationType voice)
		{
			CASOperationStack.Instance.Push(new SetVoiceVariationOperation(voice));
		}

		public void RequestSetPitch(float value)
		{
			CASOperationStack.Instance.Push(new SetPitchOperation(value));
		}

		public void RequestAddCASPart(CASPart part, bool randomizeDesign)
		{
			mRequestModelDirty = true;
			CASOperationStack.Instance.Push(new AddCASPartOperation(part, randomizeDesign));
		}

		public void RequestAddCASPart(CASPart part, string preset)
		{
			CASOperationStack.Instance.Push(new AddCASPartOperation(part, preset));
		}

		public void RequestAddCASPartAndApplyBlend(CASPart part, BaseBlend blend, float blendAmount)
		{
			mRequestModelDirty = true;
			CASOperationStack.Instance.Push(new AddCASPartOperation(part, blend, blendAmount));
		}

		public void RequestAddPeltLayer(CASPart part, string preset)
		{
			CASOperationStack.Instance.Push(new AddPeltLayerOperation(part, preset));
		}

		public void RequestMovePeltLayer(CASPart part, CASPart newLocationPart)
		{
			CASOperationStack.Instance.Push(new MovePeltLayerOperation(part, newLocationPart));
		}

		public void RequestChangePeltLayerPart(CASPart newPart, CASPart oldPart, string preset)
		{
			CASOperationStack.Instance.Push(new ChangePeltLayerPartOperation(newPart, oldPart, preset));
		}

		public void RequestRemoveCASPart(CASPart part)
		{
			CASOperationStack.Instance.Push(new RemoveCASPartOperation(part));
		}

		public void RequestRemoveCASParts(CASPart[] parts)
		{
			CASOperationStack.Instance.Push(new RemoveCASPartsOperation(parts));
		}

		public void RequestCreateNewSim()
		{
			CASOperationStack.Instance.Push(new CreateNewSimOperation());
		}

		public void RequestCreateNewPet(CASAgeGenderFlags ageGenderSpecies)
		{
			CASOperationStack.Instance.Push(new CreateNewPetOperation(ageGenderSpecies));
		}

		public void RequestCloneSim(int index)
		{
			CASOperationStack.Instance.Push(new CloneSimOperation(index));
		}

		public void RequestDeleteSimFromHousehold(int index)
		{
			CASOperationStack.Instance.Push(new DeleteSimFromHouseholdOperation(index));
		}

		public void RequestSetPreviewSim(int index)
		{
			CASOperationStack.Instance.Push(new SetPreviewSimOperation(index, false));
		}

		public void RequestSetPreviewSimNoSave(int index)
		{
			CASOperationStack.Instance.Push(new SetPreviewSimOperationNoSave(index));
		}

		public void RequestLoadSim(ResourceKey key)
		{
			CASOperationStack.Instance.Push(new SetSimDescOperation(key));
		}

		public void RequestLoadSim(ISimDescription simDesc, bool inHousehold, bool isRobotRestore)
		{
			SimDescription simDescription = simDesc as SimDescription;
			if (simDescription.FavoriteMusic == FavoriteMusicType.Custom)
			{
				Array installedFavoriteMusicList = CASCharacter.GetInstalledFavoriteMusicList();
				while (simDescription.mFavouriteMusicType == FavoriteMusicType.Custom)
				{
					simDescription.mFavouriteMusicType = (FavoriteMusicType)installedFavoriteMusicList.GetValue(RandomUtil.GetInt(1, installedFavoriteMusicList.Length - 1));
				}
			}
			CASOperationStack.Instance.Push(new SetSimDescOperation(simDescription, inHousehold, isRobotRestore));
		}

		public void RequestLoadSim(ISimDescription simDesc, bool inHousehold)
		{
			RequestLoadSim(simDesc, inHousehold, false);
		}

		public void RequestUpdateCurrentSim(bool bAllCategories)
		{
			CASOperationStack.Instance.Push(new UpdateCurrentSimOperation(bAllCategories));
		}

		public void RequestSaveSimToWorld()
		{
			CASOperationStack.Instance.Push(new SaveSimToWorldOperation());
		}

		public void RequestAddSimToHousehold(bool clearNameAndTraits)
		{
			CASOperationStack.Instance.Push(new AddSimToHouseholdOperation(clearNameAndTraits));
		}

		public void RequestSaveSim()
		{
			CASOperationStack.Instance.Push(new SaveSimOperation());
		}

		public void RequestReplaceSim(int index)
		{
			CASOperationStack.Instance.Push(new ReplaceSimOperation(index));
		}

		public void RequestSaveHousehold()
		{
			CASOperationStack.Instance.Push(new SaveHouseholdOperation(mHouseholdNameToSave));
		}

		public void RequestUndo()
		{
			CASOperationStack.Instance.RequestUndo();
		}

		public void RequestRedo()
		{
			CASOperationStack.Instance.RequestRedo();
		}

		public void RequestClearRedoOperations()
		{
			CASOperationStack.Instance.RequestClearRedo();
		}

		public void RequestSetUndoBlock()
		{
			CASOperationStack.Instance.RequestSetUndoBlock();
		}

		public void RequestClearUndoBlock()
		{
			CASOperationStack.Instance.RequestClearUndoBlock();
		}

		public void Done()
		{
			mDoneMakingSims = true;
		}

		public void Quit()
		{
			mToQuit = true;
		}

		public CASAgeGenderFlags GetSpecies(CASAgeGenderFlags flag)
		{
			CASAgeGenderFlags cASAgeGenderFlags = flag & CASAgeGenderFlags.SpeciesMask;
			if (cASAgeGenderFlags == CASAgeGenderFlags.None)
			{
				cASAgeGenderFlags = CASAgeGenderFlags.Human;
			}
			return cASAgeGenderFlags;
		}

		public ArrayList GetSimDescriptions(CASAgeGenderFlags ageGender)
		{
			if (SimDescriptions == null)
			{
				return null;
			}
			ArrayList arrayList = new ArrayList();
			for (int i = 0; i < SimDescriptions.Count; i++)
			{
				ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
				SimDescription simDescription = LoadSimDescription(SimDescriptions[i], ref category);
				if (simDescription != null && (simDescription.Age & CASAgeGenderFlags.AgeMask & (ageGender & CASAgeGenderFlags.AgeMask)) != 0 && (simDescription.Gender & CASAgeGenderFlags.GenderMask & (ageGender & CASAgeGenderFlags.GenderMask)) != 0 && GetSpecies(simDescription.Species) == GetSpecies(ageGender))
				{
					arrayList.Add(SimDescriptions[i]);
				}
			}
			return arrayList;
		}

		private bool SetRandomSimDescription(CASAgeGenderFlags ageGender)
		{
			ArrayList simDescriptions = GetSimDescriptions(ageGender);
			if (simDescriptions == null || simDescriptions.Count == 0)
			{
				return false;
			}
			ResourceKey simDescKey = (ResourceKey)simDescriptions[RandomUtil.GetInt(simDescriptions.Count - 1)];
			LoadSim(simDescKey);
			return true;
		}

		public ArrayList GetRobotSimDescriptions(CASAgeGenderFlags ageGender)
		{
			if (SimDescriptions == null)
			{
				return null;
			}
			ArrayList arrayList = new ArrayList();
			for (int i = 0; i < SimDescriptions.Count; i++)
			{
				ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
				SimDescription simDescription = LoadSimDescription(SimDescriptions[i], ref category);
				OccultTypes occultTypeFromKey = GetOccultTypeFromKey(SimDescriptions[i]);
				if ((simDescription.Age & CASAgeGenderFlags.AgeMask & (ageGender & CASAgeGenderFlags.AgeMask)) != 0 && (simDescription.Gender & CASAgeGenderFlags.GenderMask & (ageGender & CASAgeGenderFlags.GenderMask)) != 0 && GetSpecies(simDescription.Species) == GetSpecies(ageGender) && occultTypeFromKey == OccultTypes.Robot)
				{
					arrayList.Add(SimDescriptions[i]);
				}
			}
			return arrayList;
		}

		private bool SetRandomRobotSimDescription(CASAgeGenderFlags ageGender)
		{
			ArrayList robotSimDescriptions = GetRobotSimDescriptions(ageGender);
			if (robotSimDescriptions == null || robotSimDescriptions.Count == 0)
			{
				return false;
			}
			ResourceKey simDescKey = (ResourceKey)robotSimDescriptions[RandomUtil.GetInt(robotSimDescriptions.Count - 1)];
			LoadSim(simDescKey);
			return true;
		}

		private bool SetRandomPetDescription(CASAgeGenderFlags ageGenderSpecies)
		{
			ArrayList simDescriptions = GetSimDescriptions(ageGenderSpecies);
			if (simDescriptions == null || simDescriptions.Count == 0)
			{
				List<CASAgeGenderFlags> list = new List<CASAgeGenderFlags>();
				if ((ageGenderSpecies & CASAgeGenderFlags.Female) == CASAgeGenderFlags.Female)
				{
					list.Add(CASAgeGenderFlags.Female);
				}
				if ((ageGenderSpecies & CASAgeGenderFlags.Male) == CASAgeGenderFlags.Male)
				{
					list.Add(CASAgeGenderFlags.Male);
				}
				CASAgeGenderFlags randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
				list.Clear();
				if ((ageGenderSpecies & CASAgeGenderFlags.Adult) == CASAgeGenderFlags.Adult)
				{
					list.Add(CASAgeGenderFlags.Adult);
				}
				if ((ageGenderSpecies & CASAgeGenderFlags.Elder) == CASAgeGenderFlags.Elder)
				{
					list.Add(CASAgeGenderFlags.Elder);
				}
				if ((ageGenderSpecies & CASAgeGenderFlags.Child) == CASAgeGenderFlags.Child)
				{
					list.Add(CASAgeGenderFlags.Child);
				}
				CASAgeGenderFlags randomObjectFromList2 = RandomUtil.GetRandomObjectFromList(list);
				SimDescription simDescription = GeneticsPet.MakeRandomPet(randomObjectFromList2, randomObjectFromList, ageGenderSpecies & CASAgeGenderFlags.SpeciesMask);
				SetSimDescription(simDescription);
				OutfitUtils.AddMissingParts(mBuilder, (OutfitCategories)2097154u, simDescription);
				return true;
			}
			ResourceKey simDescKey = (ResourceKey)simDescriptions[RandomUtil.GetInt(simDescriptions.Count - 1)];
			LoadSim(simDescKey);
			return true;
		}

		public ArrayList PartDataGetPresets(CASPart part)
		{
			uint num = CASUtils.PartDataNumPresets(part.Key);
			ArrayList arrayList = new ArrayList();
			for (uint num2 = 0u; num2 < num; num2++)
			{
				arrayList.Add(CASUtils.PartDataGetPreset(part.Key, num2));
			}
			return arrayList;
		}

		public bool IsProcessing()
		{
			bool flag = CASOperationStack.Instance.UpToDate();
			if (flag)
			{
				flag = mBuilder != null;
				if (flag)
				{
					flag = mBuilder.IsDirty();
				}
			}
			return flag;
		}

		public void LTRForceChangeState(ISimDescription simDesc1, ISimDescription simDesc2, LongTermRelationshipTypes relation)
		{
			Relationship relationship = Relationship.Get(simDesc1 as SimDescription, simDesc2 as SimDescription, true);
			if (relationship.LTR.CurrentLTR != relation)
			{
				if (relation == LongTermRelationshipTypes.Fiancee)
				{
					relationship.ProposerDesc = simDesc1 as SimDescription;
				}
				LTRData lTRData = LTRData.Get(relation);
				if (lTRData.SetsPartner)
				{
					simDesc1.SetPartner(simDesc2);
				}
				if (lTRData.IsRomantic)
				{
					relationship.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.Kissed);
				}
				relationship.LTR.ForceChangeState(relation);
				float liking = RandomUtil.GetFloat(lTRData.MinDefaultLikingFromCAS, lTRData.MaxDefaultLikingFromCAS);
				relationship.LTR.SetLiking(liking);
			}
		}

		public void LTRSetDefaultLiking(ISimDescription simDesc1, ISimDescription simDesc2)
		{
			Relationship relationship = Relationship.Get(simDesc1 as SimDescription, simDesc2 as SimDescription, true);
			relationship.MakeAcquaintances();
			relationship.LTR.SetLiking(Sim.InitialLikingValueForRoomies);
		}

		public void UpdateVisualsToCurrent()
		{
			bool isAlien = GameUtils.IsInstalled(ProductVersion.EP8) && mCurrentSimData.AlienDNAPercentage >= SimDescription.kMinAlienDNAPercentToBeAlien;
			PreviewSim.SetVisualOverride(CurrentOccultType, isAlien);
			if (mCurrentSimData == null || mCurrentSimData.SupernaturalData == null)
			{
				return;
			}
			CASFairyData cASFairyData = mCurrentSimData.SupernaturalData as CASFairyData;
			if (cASFairyData != null)
			{
				PreviewSim.SetWingType(cASFairyData.WingType);
				PreviewSim.SetWingColor(cASFairyData.WingColor);
			}
			CASRobotData cASRobotData = mCurrentSimData.SupernaturalData as CASRobotData;
			if (cASRobotData == null)
			{
				return;
			}
			List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.Hair);
			if (wornParts != null && wornParts.Count > 0)
			{
				string robotFacialVFXIdle = Instance.GetRobotFacialVFXIdle(wornParts[0]);
				PreviewSim.SetRobotFaceVFX(robotFacialVFXIdle);
			}
			List<CASPart> wornParts2 = Instance.GetWornParts(BodyTypes.LowerBody);
			if (wornParts2 != null && wornParts2.Count > 0)
			{
				string robotHoverVFX = Instance.GetRobotHoverVFX(wornParts2[0]);
				PreviewSim.SetRobotHoverVFX(robotHoverVFX);
				if (string.IsNullOrEmpty(robotHoverVFX))
				{
					cASRobotData.Form = RobotForms.Humanoid;
				}
				else
				{
					cASRobotData.Form = RobotForms.Hovering;
				}
			}
		}

		protected void CacheWerewolfData(ref CachedWerewolfData data, SimDescriptionCore core)
		{
			data.mBeardUsesHair = core.BeardUsesHairColor;
			data.mEyeUsesHair = core.EyebrowsUseHairColor;
			data.mBodyUsesHair = core.BodyHairUsesHairColor;
			for (int i = 0; i < 4; i++)
			{
				data.mHairColors[i] = new GeneticColor(core.HairColors[i]);
				data.mFacialHairColors[i] = new GeneticColor(core.FacialHairColors[i]);
			}
			data.mEyebrowColor = new GeneticColor(core.EyebrowColor);
			data.mBodyHairColor = new GeneticColor(core.BodyHairColor);
		}

		protected void RestoreCachedWerewolfData(CachedWerewolfData data, ref SimDescriptionCore core)
		{
			core.HairColors = data.mHairColors;
			core.FacialHairColors = data.mFacialHairColors;
			core.EyebrowColor = data.mEyebrowColor;
			core.BodyHairColor = data.mBodyHairColor;
			core.BeardUsesHairColor = data.mBeardUsesHair;
			core.EyebrowsUseHairColor = data.mEyeUsesHair;
			core.BodyHairUsesHairColor = data.mBodyUsesHair;
		}

		public void RandomizeWerewolf()
		{
			if (!mIsEditingTransformedWerewolf)
			{
				RandomizeHumanOutfit();
				RandomizeOccultPartOutfits();
				mCurrentSimData.RemoveOutfit(OutfitCategories.Supernatural, 0, true);
				return;
			}
			SimOutfit newOccultOutfitByAgeAndGender = OutfitUtils.GetNewOccultOutfitByAgeAndGender("Werewolf", Age, Gender, ProductVersion.EP7);
			ulong components = newOccultOutfitByAgeAndGender.GetComponents();
			ulong werewolfBodyTypeFlagsAsUlong = GetWerewolfBodyTypeFlagsAsUlong();
			ulong num = components & werewolfBodyTypeFlagsAsUlong;
			num |= GetWerewolfComponentFlagsAsUlong();
			OutfitUtils.SetOutfit(mBuilder, newOccultOutfitByAgeAndGender, mCurrentSimData, num);
		}

		public bool CurrentlyEditingTransformedWerewolf()
		{
			return mIsEditingTransformedWerewolf;
		}

		public static ulong MakeFlagFromBodyTypes(BodyTypes type)
		{
			ulong num = 1uL;
			return num << (int)type;
		}

		public static ulong GetWerewolfBodyTypeFlagsAsUlong()
		{
			ulong num = 0uL;
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairUpperChest);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairStomach);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairLowerBack);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairUpperBack);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairFullBack);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairForearms);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairCalves);
			num |= MakeFlagFromBodyTypes(BodyTypes.BodyHairFeet);
			num |= MakeFlagFromBodyTypes(BodyTypes.Tattoo);
			num |= MakeFlagFromBodyTypes(BodyTypes.TattooTemplate);
			num |= MakeFlagFromBodyTypes(BodyTypes.Moles);
			num |= MakeFlagFromBodyTypes(BodyTypes.Freckles);
			num |= MakeFlagFromBodyTypes(BodyTypes.AgeWeathering);
			num |= MakeFlagFromBodyTypes(BodyTypes.Beard);
			num |= MakeFlagFromBodyTypes(BodyTypes.Hair);
			num |= MakeFlagFromBodyTypes(BodyTypes.Scalp);
			num |= MakeFlagFromBodyTypes(BodyTypes.Face);
			num |= MakeFlagFromBodyTypes(BodyTypes.Dental);
			num |= MakeFlagFromBodyTypes(BodyTypes.EyeColor);
			num |= MakeFlagFromBodyTypes(BodyTypes.Eyebrows);
			num |= MakeFlagFromBodyTypes(BodyTypes.BirthMark);
			num |= MakeFlagFromBodyTypes(BodyTypes.Gloves);
			num |= MakeFlagFromBodyTypes(BodyTypes.CostumeMakeup);
			num |= MakeFlagFromBodyTypes(BodyTypes.FirstFace);
			num |= MakeFlagFromBodyTypes(BodyTypes.EyeShadow);
			num |= MakeFlagFromBodyTypes(BodyTypes.EyeLiner);
			num |= MakeFlagFromBodyTypes(BodyTypes.Blush);
			return num | MakeFlagFromBodyTypes(BodyTypes.Mascara);
		}

		public static ulong GetWerewolfComponentFlagsAsUlong()
		{
			ulong num = 1152921504606846976uL;
			num |= 0x8000000000000000uL;
			num |= 0x4000000000000000L;
			return num | 0x2000000000000000L;
		}

		public static ulong GetAllWerewolfFlagsAsUlong()
		{
			return GetWerewolfComponentFlagsAsUlong() | GetWerewolfBodyTypeFlagsAsUlong();
		}

		private void RemovePartsThatShouldNotBeDuplicated()
		{
			SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				if (!BodyTypeCanHaveMultiples(cASPart.BodyType))
				{
					mBuilder.RemoveParts(cASPart.BodyType);
				}
			}
		}

		private void RemoveWerewolfPartsThatCanBeDuplicated()
		{
			BodyTypes bodyTypes = BodyTypes.Moles;
			mBuilder.RemoveParts(bodyTypes);
			bodyTypes = BodyTypes.Freckles;
			mBuilder.RemoveParts(bodyTypes);
			bodyTypes = BodyTypes.AgeWeathering;
			mBuilder.RemoveParts(bodyTypes);
			bodyTypes = BodyTypes.TattooTemplate;
			mBuilder.RemoveParts(bodyTypes);
			bodyTypes = BodyTypes.Tattoo;
			mBuilder.RemoveParts(bodyTypes);
		}

		public void SetupEditWerewolfMode()
		{
			if (!mIsEditingTransformedWerewolf)
			{
				CASOperationStack.Instance.Push(new TransformToWerewolfOperation());
			}
		}

		public void DoSetupEditWerewolfMode()
		{
			if (!mIsEditingTransformedWerewolf)
			{
				ResourceKey key = mBuilder.CacheOutfit("StoreRestoreOutfit");
				s_OutfitToRestoreOnExit = new SimOutfit(key);
				CacheWerewolfData(ref mCachedWerewolfData, mCurrentSimData);
			}
			mIsEditingTransformedWerewolf = true;
			mOldPropagateHairStylesSetting = PropagateHairStyles;
			PropagateHairStyles = true;
			SimOutfit simOutfit = mCurrentSimData.GetOutfit(OutfitCategories.Supernatural, 0);
			SimOutfit simOutfit2 = null;
			if (simOutfit != null && simOutfit.AgeGenderSpecies != (Age | Gender | Species))
			{
				simOutfit2 = simOutfit;
				simOutfit = null;
			}
			if (simOutfit == null)
			{
				simOutfit = OutfitUtils.GetNewOccultOutfitByAgeAndGender("Werewolf", Age, Gender, ProductVersion.EP7);
				if (simOutfit2 == null)
				{
					simOutfit2 = simOutfit;
				}
			}
			else
			{
				RemoveWerewolfPartsThatCanBeDuplicated();
			}
			ulong components = simOutfit.GetComponents();
			ulong werewolfBodyTypeFlagsAsUlong = GetWerewolfBodyTypeFlagsAsUlong();
			ulong num = components & werewolfBodyTypeFlagsAsUlong;
			num |= GetWerewolfComponentFlagsAsUlong();
			OutfitUtils.SetOutfitWithSourceMask(mBuilder, simOutfit, mCurrentSimData, ~num, num);
			if (simOutfit2 != null)
			{
				SynchronizeSimAndBuilderHairColorToOutfit(simOutfit2);
			}
			else
			{
				SynchronizeSimAndBuilderHairColorToOutfit(simOutfit);
			}
		}

		public void ExitEditWerewolfMode()
		{
			if (mIsEditingTransformedWerewolf)
			{
				CASOperationStack.Instance.Push(new TransformToHumanOperation());
			}
		}

		public void DoExitEditWerewolfMode()
		{
			StoreWerewolfOutfitToSupernaturalData(mBuilder);
			mBuilder.Clear(false);
			OutfitUtils.SetOutfit(mBuilder, s_OutfitToRestoreOnExit, mCurrentSimData);
			RestoreCachedWerewolfData(mCachedWerewolfData, ref mCurrentSimData);
			s_OutfitToRestoreOnExit = null;
			PropagateHairStyles = mOldPropagateHairStylesSetting;
			mIsEditingTransformedWerewolf = false;
		}

		protected void StoreWerewolfOutfitToSupernaturalData(SimBuilder builder)
		{
			ulong allWerewolfFlagsAsUlong = GetAllWerewolfFlagsAsUlong();
			ResourceKey key = ((builder != null) ? builder.SaveUserOutfit(allWerewolfFlagsAsUlong) : mBuilder.SaveUserOutfit(allWerewolfFlagsAsUlong));
			SimOutfit outfit = new SimOutfit(key);
			mCurrentSimData.RemoveOutfit(OutfitCategories.Supernatural, 0, true);
			mCurrentSimData.AddOutfit(outfit, OutfitCategories.Supernatural, 0);
			DeleteUserOutfit(key);
		}

		public void UpdateWerewolfOutfit()
		{
			StoreWerewolfOutfitToSupernaturalData(null);
		}

		public void RequestReapplyOfWerewolfTransformedOutfit()
		{
			CASOperationStack.Instance.Push(new ReapplyWerewolfOperation());
		}

		public void SynchronizeSimAndBuilderHairColorToOutfit(SimOutfit outfit)
		{
			mCurrentSimData.InitHairColors(outfit);
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				if (BodyTypeCategoryUtils.IsTypeHair(cASPart.BodyType))
				{
					ExecuteUpdateHairColors(cASPart.BodyType);
				}
			}
		}

		public void RequestSetFairyWings(WingTypes newType, Vector3 newColor)
		{
			CASOperationStack.Instance.Push(new SetFairyWingOperation(newType, newColor));
		}

		public void RequestSetFairyWings(Vector3 newColor, Vector3 oldColor)
		{
			CASOperationStack.Instance.Push(new SetFairyWingOperation(CurrentWingType, newColor, oldColor));
		}

		public void RequestSetFairyWings(WingTypes newType)
		{
			CASOperationStack.Instance.Push(new SetFairyWingOperation(newType, CurrentWingColor));
		}

		public void ExecuteSetFairyWings(WingTypes newType, Vector3 newColor)
		{
			SetFairyWingType(newType);
			SetFairyWingColor(newColor);
		}

		public void SetFairyWingType(WingTypes newType)
		{
			CurrentWingType = newType;
		}

		public void SetFairyWingColor(Vector3 newColor)
		{
			SetFairyWingColor(newColor, Color.CalculatePerceivedLuminence(newColor));
		}

		public void SetFairyWingColor(Vector3 newColor, float perceivedLuminance)
		{
			if (newColor != CurrentWingColor)
			{
				CurrentWingColor = newColor;
				PreviewSim.SetWingColor(newColor, perceivedLuminance < kLuminanceThreshold);
			}
		}

		public static bool IsSubtractiveRange(Vector3 color)
		{
			return IsSubtractiveRange(Color.CalculatePerceivedLuminence(color));
		}

		public static bool IsSubtractiveRange(float lum)
		{
			return lum < kLuminanceThreshold;
		}

		public List<string> GetFairyWingNames()
		{
			return CASSim.GetFairyWingNames();
		}

		public List<string> GetDeathTypeNames()
		{
			List<string> list = new List<string>();
			foreach (SimDescription.DeathType value in Enum.GetValues(typeof(SimDescription.DeathType)))
			{
				if (value != SimDescription.DeathType.None && value != SimDescription.DeathType.Thirst && value != SimDescription.DeathType.InvisibleSim && value != SimDescription.DeathType.PetOldAgeGood && value != SimDescription.DeathType.PetOldAgeBad && value != SimDescription.DeathType.Robot)
				{
					list.Add(Urnstone.DeathTypeToLocalizedString(value));
				}
			}
			return list;
		}

		private void RandomizeGhostShader()
		{
			GhostDeathTypeString = RandomUtil.GetRandomObjectFromList(GetDeathTypeNames());
			SetVisualOverride(OccultTypes.Ghost);
		}

		private void RandomizeRobot()
		{
			RandomizeHumanOutfit();
		}

		private void RandomizeOccultPartOutfits()
		{
			SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			SimOutfit simOutfit = null;
			switch (CurrentOccultType)
			{
			case OccultTypes.Genie:
				simOutfit = OutfitUtils.GetGenieOutfitByAgeAndGender(CurrentOccultType.ToString(), Age, Gender);
				break;
			case OccultTypes.Werewolf:
				simOutfit = OutfitUtils.GetNewOccultOutfitByAgeAndGender("Werewolf_Human", Age, Gender, ProductVersion.EP7);
				break;
			case OccultTypes.Fairy:
				simOutfit = OutfitUtils.GetNewOccultOutfitByAgeAndGender(CurrentOccultType.ToString(), Age, Gender, ProductVersion.EP7);
				break;
			case OccultTypes.Vampire:
				simOutfit = OutfitUtils.GetOldOccultOutfitByAgeAndGender(CurrentOccultType.ToString(), Age, Gender, ProductVersion.BaseGame);
				break;
			}
			if (outfit != null && outfit.IsValid)
			{
				ulong components = outfit.GetComponents();
				foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
				{
					int num = (int)value;
					ulong num2 = 1uL;
					ulong num3 = num2 << num;
					if ((num3 & components) != 0)
					{
						mCurrentSimData.RemoveBodyTypeOnAllOutfits(value, mBuilder);
						mBuilder.RemoveParts(value);
					}
				}
			}
			if (simOutfit != null && simOutfit.IsValid)
			{
				ulong components2 = simOutfit.GetComponents();
				mCurrentSimData.ApplyBodyTypeToAllOutfits(simOutfit, components2, "NewOccultParts");
				UpdateVisibleSimsOutfitWith(simOutfit, components2);
			}
			OutfitUtils.AddMissingParts(mBuilder, mCurrentOutfitCategory, mCurrentSimData);
			ResetCurrentOutfit();
		}

		public void ReportBrokenOutfits(OutfitSources outfitSources)
		{
			OutfitUtils.ReportBrokenOutfits(outfitSources);
		}

		public void SetVisualOverride(OccultTypes type)
		{
			bool isAlien = GameUtils.IsInstalled(ProductVersion.EP8) && mCurrentSimData.AlienDNAPercentage >= SimDescription.kMinAlienDNAPercentToBeAlien;
			PreviewSim.SetVisualOverride(type, isAlien);
		}

		private void UpdateVisibleSimsOutfitWith(SimOutfit addition, ulong partFlags)
		{
			SimOutfit outfit = mCurrentSimData.GetOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex);
			OutfitUtils.SetOutfit(mBuilder, outfit, mCurrentSimData);
			OutfitUtils.SetOutfit(mBuilder, addition, mCurrentSimData, partFlags);
			ResetCurrentOutfit();
		}

		private void ResetCurrentOutfit()
		{
			ResourceKey key = mBuilder.CacheOutfit("UpdateVisibleSimsOutfitWith");
			SimOutfit simOutfit = new SimOutfit(key);
			if (simOutfit.IsValid)
			{
				mCurrentSimData.RemoveOutfit(mCurrentOutfitCategory, mCurrentOutfitIndex, true);
				mCurrentSimData.AddOutfit(simOutfit, mCurrentOutfitCategory, mCurrentOutfitIndex);
			}
		}

		public void ExportSupernaturalDataToXML(int simSpreadsheetID)
		{
			CASSupernaturalData supernaturalData = mCurrentSimData.SupernaturalData;
			if (supernaturalData == null)
			{
				return;
			}
			uint fileHandle = 0u;
			string text = Simulator.CreateExportFile(ref fileHandle, "SuperNaturalData_Sim_" + simSpreadsheetID + "_");
			if (fileHandle != 0)
			{
				CustomXmlWriter customXmlWriter = new CustomXmlWriter(fileHandle);
				customXmlWriter.WriteStartDocument();
				customXmlWriter.WriteStartElement("SupernaturalDataExport");
				customXmlWriter.WriteElementString("SpreadSheetUniqueID", "Sim_" + simSpreadsheetID);
				customXmlWriter.WriteElementString("OccultType", supernaturalData.OccultType.ToString());
				CASFairyData cASFairyData = supernaturalData as CASFairyData;
				if (cASFairyData != null)
				{
					customXmlWriter.WriteElementString("FairyWingColor_R", cASFairyData.WingColor.x.ToString());
					customXmlWriter.WriteElementString("FairyWingColor_G", cASFairyData.WingColor.y.ToString());
					customXmlWriter.WriteElementString("FairyWingColor_B", cASFairyData.WingColor.z.ToString());
					customXmlWriter.WriteElementString("FairyWingType", cASFairyData.WingType.ToString());
				}
				CASGhostData cASGhostData = supernaturalData as CASGhostData;
				if (cASGhostData != null)
				{
					customXmlWriter.WriteElementString("GhostDeathType", cASGhostData.DeathStyle.ToString());
				}
				customXmlWriter.WriteEndElement();
				customXmlWriter.WriteEndDocument();
				StyledNotification.Format format = new StyledNotification.Format("Visible sim supernatural data written to '" + text + "'.", StyledNotification.NotificationStyle.kGameMessageNegative);
				StyledNotification.Show(format);
			}
		}

		public void RequestSetOccultType(OccultTypes newType)
		{
			CASOperationStack.Instance.Push(new SetOccultTypeOperation(newType));
		}

		public void ExecuteSetOccultType(OccultTypes setTo, bool isInHousehold)
		{
			SetCurrentOccultTypeSynchronous(setTo, isInHousehold);
		}

		private void HandleOccultChangeSynchronous(OccultTypes occultType, bool isInHousehold)
		{
			if (mLastOccultType != occultType || occultType == OccultTypes.None)
			{
				SetupSupernaturalData(occultType, isInHousehold);
				PreviewSim.HandleOccultChange(mLastOccultType, occultType);
				if (OccultTypeSelected != null && isInHousehold)
				{
					OccultTypeSelected(CurrentOccultType);
				}
			}
			else
			{
				PreviewSim.HandleOccultChange(mLastOccultType, occultType);
			}
		}

		private void RemoveDuplicatedParts(SimOutfit newOutfit)
		{
			ulong components = newOutfit.GetComponents();
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				int num = (int)value;
				ulong num2 = 1uL;
				ulong num3 = num2 << num;
				if ((num3 & components) != 0)
				{
					mCurrentSimData.RemoveBodyTypeOnAllOutfits(value, mBuilder);
					mBuilder.RemoveParts(value);
				}
			}
		}

		public string GetRandomRobotName(bool isMale)
		{
			return SimUtils.GetRandomRobotGivenName(isMale);
		}

		public void StartTalkingRobotFaceVFX()
		{
			List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.Hair);
			if (wornParts != null && wornParts.Count > 0)
			{
				string robotFacialVFXTalking = Instance.GetRobotFacialVFXTalking(wornParts[0]);
				PreviewSim.PlayTalkingRobotFaceVFX(robotFacialVFXTalking);
			}
		}

		public void StopTalkingRobotFaceVFX()
		{
			PreviewSim.StopTalkingVFX();
		}

		public string GetRobotFacialVFXIdle(CASPart part)
		{
			string result = string.Empty;
			if (RobotDataManager.IsRobotPart(part.Key.InstanceId))
			{
				result = RobotDataManager.GetVFXName(part.Key.InstanceId, RobotDataManager.RobotParts.CABFaceVFX);
			}
			return result;
		}

		public string GetRobotFacialVFXTalking(CASPart part)
		{
			string result = string.Empty;
			if (RobotDataManager.IsRobotPart(part.Key.InstanceId))
			{
				result = RobotDataManager.GetVFXName(part.Key.InstanceId, RobotDataManager.RobotParts.CABTalkingVFX);
			}
			return result;
		}

		public string GetRobotHoverVFX(CASPart part)
		{
			string result = string.Empty;
			if (RobotDataManager.IsRobotPart(part.Key.InstanceId))
			{
				result = RobotDataManager.GetVFXName(part.Key.InstanceId, RobotDataManager.RobotParts.CABHoverVFX);
			}
			return result;
		}

		private void SetupRobotSupernaturalData()
		{
			CASRobotData cASRobotData = mCurrentSimData.SupernaturalData as CASRobotData;
			if (cASRobotData == null)
			{
				mCurrentSimData.AddSupernaturalData(OccultTypes.Robot);
				cASRobotData = mCurrentSimData.SupernaturalData as CASRobotData;
			}
			cASRobotData.Form = RobotForms.Humanoid;
			List<CASPart> wornParts = Instance.GetWornParts(BodyTypes.LowerBody);
			if (wornParts != null && wornParts.Count > 0)
			{
				if (RobotDataManager.HasHoverVFX(wornParts[0].Key.InstanceId))
				{
					cASRobotData.Form = RobotForms.Hovering;
					cASRobotData.HoverVFXName = RobotDataManager.GetVFXName(wornParts[0].Key.InstanceId, RobotDataManager.RobotParts.InGameHoverVFX);
				}
				else
				{
					cASRobotData.Form = RobotForms.Humanoid;
					cASRobotData.HoverVFXName = string.Empty;
				}
			}
			wornParts = Instance.GetWornParts(BodyTypes.Hair);
			if (wornParts != null && wornParts.Count > 0)
			{
				cASRobotData.HeadPartInstanceID = wornParts[0].Key.InstanceId;
				if (RobotDataManager.HasFacialVFX(cASRobotData.HeadPartInstanceID))
				{
					cASRobotData.SetupFacialVFXData(cASRobotData.HeadPartInstanceID);
				}
			}
		}

		public static string MakeRenderSafeFloatString(float number)
		{
			string text = number.ToString();
			if (text.Contains("E"))
			{
				text = "0";
			}
			return text;
		}

		private static Vector2 RotatePoint(Vector2 point, Vector2 pointOfRotation, double angleInRads)
		{
			Vector2 vector = point - pointOfRotation;
			float x = vector.x;
			float y = vector.y;
			float num = (float)Math.Cos(angleInRads);
			float num2 = (float)Math.Sin(angleInRads);
			float num3 = x * num - y * num2;
			if (MathUtils.IsSimilar(num3, 0f))
			{
				num3 = 0f;
			}
			float num4 = x * num2 + y * num;
			if (MathUtils.IsSimilar(num4, 0f))
			{
				num4 = 0f;
			}
			return new Vector2(num3 + pointOfRotation.x, num4 + pointOfRotation.y);
		}
	}
}
