using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.CAS;

[Persistable]
public class SimDescriptionCore
{
	public struct BodyShape : IExportableContent
	{
		private const uint kHashFat = 1183803290u;

		private const uint kHashFit = 1049582370u;

		private const uint kHashThin = 3191397080u;

		public SimDescription Owner;

		public float Fat;

		public float Thin;

		private float mFit;

		public float Pregnant;

		public float Fit
		{
			get
			{
				return mFit;
			}
			set
			{
				float num = value - Fit;
				mFit = value;
				if (num != 0f && Owner != null && Owner.CreatedSim != null)
				{
					EventTracker.SendEvent(new IncrementalEvent(EventTypeId.kFitnessChanged, Owner.CreatedSim, null, num));
				}
			}
		}

		public float Weight
		{
			get
			{
				return Fat - Thin;
			}
			set
			{
				float num = value - Weight;
				if (value > 0f)
				{
					Fat = value;
					Thin = 0f;
				}
				else
				{
					Fat = 0f;
					Thin = 0f - value;
				}
				if (num != 0f && Owner != null && Owner.CreatedSim != null)
				{
					EventTracker.SendEvent(new IncrementalEvent(EventTypeId.kWeightChanged, Owner.CreatedSim, null, num));
				}
			}
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			writer.WriteFloat(1183803290u, Fat);
			writer.WriteFloat(1049582370u, Fit);
			writer.WriteFloat(3191397080u, Thin);
			return true;
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			reader.ReadFloat(1183803290u, out Fat, 0f);
			reader.ReadFloat(1049582370u, out mFit, 0f);
			reader.ReadFloat(3191397080u, out Thin, 0f);
			return true;
		}
	}

	private const uint kPreSurgeryFacialBlendsKey = 196858499u;

	private const uint kPreSurgeryBodyFitnessKey = 196861156u;

	private const uint kPreSurgeryBodyWeightKey = 196861157u;

	public const int kLastOutfitIndex = -1;

	protected Household mHousehold;

	protected string mFirstName;

	protected string mLastName;

	protected string mDescription = "";

	protected CASSupernaturalData mSupernaturalData;

	protected VoiceVariationType mVoiceVariation;

	protected float mVoicePitchModifier = 0.5f;

	protected TraitManager mTraitManager = new TraitManager();

	protected OutfitCategoryMap mOutfits = new OutfitCategoryMap();

	protected Dictionary<uint, int> mSpecialOutfitIndices;

	protected OutfitCategoryMap mMaternityOutfits = new OutfitCategoryMap();

	protected BodyShape mInitialShape;

	protected BodyShape mCurrentShape;

	protected BodyShape mDisplayedShape;

	public SimOutfit.BlendInfo[] PreSurgeryFacialBlends;

	public float PreSurgeryBodyWeight = -1f;

	public float PreSurgeryBodyFitness = -1f;

	protected Zodiac mZodiacSign = Zodiac.Unset;

	public FavoriteMusicType mFavouriteMusicType;

	public FavoriteFoodType mFavouriteFoodType;

	public Color mFavouriteColor = Color.Preset.None;

	public string mBio = "";

	protected Genealogy mGenealogy;

	protected GeneticColor[] mHairColors = new GeneticColor[4]
	{
		new GeneticColor(),
		new GeneticColor(),
		new GeneticColor(),
		new GeneticColor()
	};

	protected GeneticColor mEyebrowColor = new GeneticColor();

	protected GeneticColor[] mFacialHairColors = new GeneticColor[4]
	{
		new GeneticColor(),
		new GeneticColor(),
		new GeneticColor(),
		new GeneticColor()
	};

	protected GeneticColor mBodyHairColor = new GeneticColor();

	protected bool mBeardUsesHairColor = true;

	protected bool mEyebrowsUseHairColor = true;

	protected bool mBodyHairUsesHairColor = true;

	public bool PropagateHairStyle = true;

	public bool PropagateMakeupStyle = true;

	protected ResourceKey mGeneticHairstyleKey;

	protected ResourceKey[] mGeneticBodyhairStyleKeys = new ResourceKey[8]
	{
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey,
		ResourceKey.kInvalidResourceKey
	};

	public float AgingYearsSinceLastAgeTransition = -1f;

	public uint LifetimeWish;

	public WorldName mHomeWorld = WorldName.Undefined;

	private int mCurrentCareerOutfitIndex;

	protected float mAlienDNAPercentage;

	public GeneticColor[] HairColors
	{
		get
		{
			GeneticColor[] array = new GeneticColor[4];
			for (int i = 0; i < 4; i++)
			{
				array[i] = new GeneticColor(mHairColors[i]);
			}
			return array;
		}
		set
		{
			for (int i = 0; i < 4; i++)
			{
				mHairColors[i] = new GeneticColor(value[i]);
			}
		}
	}

	public GeneticColor EyebrowColor
	{
		get
		{
			return new GeneticColor(EyebrowsUseHairColor ? HairColors[2] : mEyebrowColor);
		}
		set
		{
			mEyebrowColor = new GeneticColor(value);
			mEyebrowsUseHairColor = false;
		}
	}

	public GeneticColor BodyHairColor
	{
		get
		{
			return new GeneticColor(BodyHairUsesHairColor ? HairColors[2] : mBodyHairColor);
		}
		set
		{
			mBodyHairColor = new GeneticColor(value);
			mBodyHairUsesHairColor = false;
		}
	}

	public GeneticColor[] FacialHairColors
	{
		get
		{
			GeneticColor[] array = new GeneticColor[4];
			for (int i = 0; i < 4; i++)
			{
				array[i] = new GeneticColor(BeardUsesHairColor ? HairColors[i] : mFacialHairColors[i]);
			}
			return array;
		}
		set
		{
			for (int i = 0; i < 4; i++)
			{
				mFacialHairColors[i] = new GeneticColor(value[i]);
			}
			mBeardUsesHairColor = false;
		}
	}

	public bool BeardUsesHairColor
	{
		get
		{
			return mBeardUsesHairColor;
		}
		set
		{
			mBeardUsesHairColor = value;
		}
	}

	public bool EyebrowsUseHairColor
	{
		get
		{
			return mEyebrowsUseHairColor;
		}
		set
		{
			mEyebrowsUseHairColor = value;
		}
	}

	public bool BodyHairUsesHairColor
	{
		get
		{
			return mBodyHairUsesHairColor;
		}
		set
		{
			mBodyHairUsesHairColor = value;
		}
	}

	public Color[] ActiveHairColors
	{
		get
		{
			Color[] array = new Color[4];
			for (int i = 0; i < 4; i++)
			{
				ref Color reference = ref array[i];
				reference = HairColors[i].ActiveColor;
			}
			return array;
		}
		set
		{
			if (value.Length >= 4)
			{
				for (int i = 0; i < 4; i++)
				{
					mHairColors[i].ActiveColor = value[i];
				}
			}
		}
	}

	public Color[] ActiveFacialHairColors
	{
		get
		{
			Color[] array = new Color[4];
			for (int i = 0; i < 4; i++)
			{
				ref Color reference = ref array[i];
				reference = FacialHairColors[i].ActiveColor;
			}
			return array;
		}
		set
		{
			BeardUsesHairColor = false;
			if (value.Length >= 4)
			{
				for (int i = 0; i < 4; i++)
				{
					mFacialHairColors[i].ActiveColor = value[i];
				}
			}
		}
	}

	public Color ActiveEyebrowColor
	{
		get
		{
			return EyebrowColor.ActiveColor;
		}
		set
		{
			EyebrowsUseHairColor = false;
			mEyebrowColor.ActiveColor = value;
		}
	}

	public Color ActiveBodyHairColor
	{
		get
		{
			return BodyHairColor.ActiveColor;
		}
		set
		{
			BodyHairUsesHairColor = false;
			mBodyHairColor.ActiveColor = value;
		}
	}

	public bool IsUsingRegularOutfits => !IsUsingMaternityOutfits;

	public bool IsUsingMaternityOutfits => mCurrentShape.Pregnant > 0f;

	protected OutfitCategories[] ListOfCategories
	{
		get
		{
			OutfitCategories[] array = new OutfitCategories[mOutfits.Keys.Count];
			int num = 0;
			foreach (OutfitCategories key in mOutfits.Keys)
			{
				array[num++] = key;
			}
			return array;
		}
	}

	public CASSupernaturalData SupernaturalData => mSupernaturalData;

	public int TotalSpecialOutfitsIndexed
	{
		get
		{
			if (mSpecialOutfitIndices == null)
			{
				return 0;
			}
			return mSpecialOutfitIndices.Count;
		}
	}

	public Genealogy Genealogy => mGenealogy;

	public IGenealogy CASGenealogy
	{
		get
		{
			return mGenealogy;
		}
		set
		{
			if (value != null)
			{
				mGenealogy = value as Genealogy;
			}
		}
	}

	public Zodiac Zodiac
	{
		get
		{
			if (mZodiacSign == Zodiac.Unset)
			{
				mZodiacSign = (Zodiac)RandomUtil.GetInt(0, 11);
			}
			return mZodiacSign;
		}
		set
		{
			if (value == Zodiac.Unset)
			{
				if (mZodiacSign == Zodiac.Unset)
				{
					mZodiacSign = (Zodiac)RandomUtil.GetInt(0, 11);
				}
			}
			else if (mZodiacSign != value)
			{
				mZodiacSign = value;
			}
		}
	}

	public string FirstName
	{
		get
		{
			if (Localization.HasLocalizationString(mFirstName))
			{
				return Localization.LocalizeString(mFirstName);
			}
			return mFirstName;
		}
		set
		{
			mFirstName = value;
			if (mGenealogy != null)
			{
				mGenealogy.Name = FullName;
			}
		}
	}

	public string LastName
	{
		get
		{
			if (Localization.HasLocalizationString(mLastName))
			{
				return Localization.LocalizeString(mLastName);
			}
			return mLastName;
		}
		set
		{
			mLastName = value;
			if (mGenealogy != null)
			{
				mGenealogy.Name = FullName;
			}
		}
	}

	public string FirstNameUnlocalized => mFirstName;

	public string LastNameUnlocalized => mLastName;

	public string FullName
	{
		get
		{
			if (mSupernaturalData != null && mSupernaturalData.OccultType == OccultTypes.Robot)
			{
				return FirstName;
			}
			return SimDescription.GetLocalizedFullName(FirstName, LastName);
		}
	}

	public string FullNameUnlocalized
	{
		get
		{
			string text = mFirstName + mLastName;
			return text.Replace(" ", "");
		}
	}

	public string Description
	{
		get
		{
			return mDescription;
		}
		set
		{
			mDescription = value;
		}
	}

	public VoiceVariationType VoiceVariation
	{
		get
		{
			return mVoiceVariation;
		}
		set
		{
			mVoiceVariation = value;
		}
	}

	public float VoicePitchModifier
	{
		get
		{
			return mVoicePitchModifier;
		}
		set
		{
			mVoicePitchModifier = value;
		}
	}

	public TraitManager TraitManager
	{
		get
		{
			return mTraitManager;
		}
		set
		{
			mTraitManager = value;
		}
	}

	public ITraitManager ITraitManager => mTraitManager;

	public OutfitCategoryMap Outfits
	{
		get
		{
			return mOutfits;
		}
		set
		{
			mOutfits = value;
		}
	}

	public virtual float Weight
	{
		get
		{
			return mCurrentShape.Weight;
		}
		set
		{
			mCurrentShape.Weight = value;
		}
	}

	public virtual float Fitness
	{
		get
		{
			return mCurrentShape.Fit;
		}
		set
		{
			mCurrentShape.Fit = value;
		}
	}

	public uint SimLifetimeWish
	{
		get
		{
			return LifetimeWish;
		}
		set
		{
			LifetimeWish = value;
		}
	}

	public virtual IDreamAndPromise LifetimeWishNode => null;

	public ResourceKey GeneticHairstyleKey
	{
		get
		{
			return mGeneticHairstyleKey;
		}
		set
		{
			mGeneticHairstyleKey = value;
		}
	}

	public ResourceKey[] GeneticBodyhairStyleKeys
	{
		get
		{
			return mGeneticBodyhairStyleKeys;
		}
		set
		{
			mGeneticBodyhairStyleKeys = value;
		}
	}

	public WorldName HomeWorld
	{
		get
		{
			return mHomeWorld;
		}
		set
		{
			mHomeWorld = value;
		}
	}

	public int CareerOutfitIndex
	{
		get
		{
			return mCurrentCareerOutfitIndex;
		}
		set
		{
			mCurrentCareerOutfitIndex = value;
		}
	}

	public float AlienDNAPercentage => mAlienDNAPercentage;

	public SimDescriptionCore()
	{
		mHomeWorld = GameUtils.GetCurrentWorld();
	}

	public SimDescriptionCore(SimDescriptionCore sdCore)
	{
		Set(sdCore);
		mHomeWorld = GameUtils.GetCurrentWorld();
	}

	public virtual void Set(SimDescriptionCore sdCore)
	{
		FirstName = sdCore.FirstNameUnlocalized;
		LastName = sdCore.LastNameUnlocalized;
		TraitManager = new TraitManager(sdCore.TraitManager);
		ClearOutfits(safeUncache: true);
		CopyAllOutfits(sdCore);
		mHairColors = sdCore.mHairColors;
		mEyebrowColor = sdCore.mEyebrowColor;
		mBodyHairColor = sdCore.mBodyHairColor;
		mFacialHairColors = sdCore.mFacialHairColors;
		mBeardUsesHairColor = sdCore.mBeardUsesHairColor;
		mEyebrowsUseHairColor = sdCore.mEyebrowsUseHairColor;
		mBodyHairUsesHairColor = sdCore.mBodyHairUsesHairColor;
		PropagateHairStyle = sdCore.PropagateHairStyle;
		AgingYearsSinceLastAgeTransition = sdCore.AgingYearsSinceLastAgeTransition;
		LifetimeWish = sdCore.LifetimeWish;
		Zodiac = sdCore.Zodiac;
		mFavouriteColor = sdCore.mFavouriteColor;
		mFavouriteFoodType = sdCore.mFavouriteFoodType;
		mFavouriteMusicType = sdCore.mFavouriteMusicType;
		mBio = sdCore.mBio;
		mVoiceVariation = sdCore.VoiceVariation;
		mVoicePitchModifier = sdCore.VoicePitchModifier;
		mCurrentCareerOutfitIndex = sdCore.CareerOutfitIndex;
		mSupernaturalData = sdCore.SupernaturalData;
	}

	protected void CopyAllOutfits(SimDescriptionCore sdCore)
	{
		foreach (OutfitCategories key in sdCore.Outfits.Keys)
		{
			bool flag = sdCore.Outfits[key] != null;
			if (!(flag & (sdCore.SupernaturalData == null || sdCore.SupernaturalData.OccultType != OccultTypes.Robot || key == OutfitCategories.Everyday)))
			{
				continue;
			}
			if (key == OutfitCategories.Special)
			{
				int totalSpecialOutfitsIndexed = sdCore.TotalSpecialOutfitsIndexed;
				for (int i = 0; i < totalSpecialOutfitsIndexed; i++)
				{
					uint specialOutfitKeyForIndex = sdCore.GetSpecialOutfitKeyForIndex(i);
					SimOutfit specialOutfit = sdCore.GetSpecialOutfit(specialOutfitKeyForIndex);
					if (specialOutfit != null && specialOutfit.IsValid)
					{
						AddSpecialOutfit(specialOutfit, specialOutfitKeyForIndex);
					}
				}
				continue;
			}
			foreach (SimOutfit item in sdCore.Outfits[key] as ArrayList)
			{
				if (item.IsValid)
				{
					AddOutfit(item, key);
				}
			}
		}
		CareerOutfitIndex = sdCore.CareerOutfitIndex;
	}

	public void ImportSurgeryBlends(IPropertyStreamReader reader)
	{
		if (reader.ReadInt32(196858499u, out var value, 0) && value != 0)
		{
			PreSurgeryFacialBlends = new SimOutfit.BlendInfo[value];
			for (int i = 0; i < value; i++)
			{
				uint num = (uint)(196858500 + i * 4);
				reader.ReadUint32(num, out PreSurgeryFacialBlends[i].key.GroupId, 0u);
				reader.ReadUint32(num + 1, out PreSurgeryFacialBlends[i].key.TypeId, 0u);
				reader.ReadUint64(num + 2, out PreSurgeryFacialBlends[i].key.InstanceId, 0uL);
				reader.ReadFloat(num + 3, out PreSurgeryFacialBlends[i].amount, 0f);
			}
		}
		reader.ReadFloat(196861156u, out PreSurgeryBodyFitness, -1f);
		reader.ReadFloat(196861157u, out PreSurgeryBodyWeight, -1f);
	}

	public void ExportSurgeryBlends(IPropertyStreamWriter writer)
	{
		if (PreSurgeryFacialBlends != null)
		{
			writer.WriteInt32(196858499u, PreSurgeryFacialBlends.Length);
			for (int i = 0; i < PreSurgeryFacialBlends.Length; i++)
			{
				uint num = (uint)(196858500 + i * 4);
				writer.WriteUint32(num, PreSurgeryFacialBlends[i].key.GroupId);
				writer.WriteUint32(num + 1, PreSurgeryFacialBlends[i].key.TypeId);
				writer.WriteUint64(num + 2, PreSurgeryFacialBlends[i].key.InstanceId);
				writer.WriteFloat(num + 3, PreSurgeryFacialBlends[i].amount);
			}
		}
		writer.WriteFloat(196861156u, PreSurgeryBodyFitness);
		writer.WriteFloat(196861157u, PreSurgeryBodyWeight);
	}

	public void InitHairColors(SimOutfit outfit)
	{
		CASPart[] parts = outfit.Parts;
		for (int i = 0; i < parts.Length; i++)
		{
			CASPart cASPart = parts[i];
			switch (cASPart.BodyType)
			{
			case BodyTypes.Hair:
			case BodyTypes.Beard:
			case BodyTypes.Eyebrows:
			case BodyTypes.BodyHairUpperChest:
			case BodyTypes.BodyHairStomach:
			case BodyTypes.BodyHairLowerBack:
			case BodyTypes.BodyHairUpperBack:
			case BodyTypes.BodyHairFullBack:
			case BodyTypes.BodyHairForearms:
			case BodyTypes.BodyHairCalves:
			case BodyTypes.BodyHairFeet:
			{
				string partPreset = outfit.GetPartPreset(cASPart.Key);
				if (string.IsNullOrEmpty(partPreset))
				{
					break;
				}
				switch (cASPart.BodyType)
				{
				case BodyTypes.Hair:
					ActiveHairColors = CASUtils.ExtractHairColor(partPreset);
					break;
				case BodyTypes.Beard:
					ActiveFacialHairColors = CASUtils.ExtractHairColor(partPreset);
					break;
				case BodyTypes.Eyebrows:
				{
					Color[] array2 = CASUtils.ExtractEyebrowColor(partPreset);
					if (array2 != null)
					{
						ActiveEyebrowColor = array2[0];
					}
					break;
				}
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
				{
					Color[] array = CASUtils.ExtractEyebrowColor(partPreset);
					if (array != null)
					{
						ActiveBodyHairColor = array[0];
					}
					break;
				}
				}
				break;
			}
			}
		}
	}

	public Hashtable GetCurrentOutfits()
	{
		if (IsUsingMaternityOutfits)
		{
			return mMaternityOutfits;
		}
		return mOutfits;
	}

	public OutfitCategories GetOutfitCategoryFromResKey(ResourceKey outfitKey, out int outfitIndex)
	{
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			if (mOutfits[key] == null)
			{
				continue;
			}
			int num = 0;
			foreach (SimOutfit item in mOutfits[key] as ArrayList)
			{
				if (item.Key == outfitKey)
				{
					outfitIndex = num;
					return key;
				}
				num++;
			}
		}
		foreach (OutfitCategories key2 in mMaternityOutfits.Keys)
		{
			if (mMaternityOutfits[key2] == null)
			{
				continue;
			}
			int num2 = 0;
			foreach (SimOutfit item2 in mMaternityOutfits[key2] as ArrayList)
			{
				if (item2.Key == outfitKey)
				{
					outfitIndex = num2;
					return key2;
				}
				num2++;
			}
		}
		outfitIndex = 0;
		return OutfitCategories.None;
	}

	public OutfitCategories GetOutfitCategoryFromResKey(ResourceKey outfitKey)
	{
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			if (mOutfits[key] == null)
			{
				continue;
			}
			foreach (SimOutfit item in mOutfits[key] as ArrayList)
			{
				if (item.Key == outfitKey)
				{
					return key;
				}
			}
		}
		foreach (OutfitCategories key2 in mMaternityOutfits.Keys)
		{
			if (mMaternityOutfits[key2] == null)
			{
				continue;
			}
			foreach (SimOutfit item2 in mMaternityOutfits[key2] as ArrayList)
			{
				if (item2.Key == outfitKey)
				{
					return key2;
				}
			}
		}
		return OutfitCategories.None;
	}

	public bool ReplaceHiddenCasParts()
	{
		bool flag = ReplaceHiddenCasPartsForOutifts(mOutfits);
		return flag | ReplaceHiddenCasPartsForOutifts(mMaternityOutfits);
	}

	private bool ReplaceHiddenCasPartsForOutifts(OutfitCategoryMap outfits)
	{
		bool result = false;
		if (outfits == null)
		{
			return result;
		}
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			if (!(mOutfits[key] is ArrayList arrayList))
			{
				continue;
			}
			SimBuilder simBuilder = new SimBuilder();
			for (int i = 0; i < arrayList.Count; i++)
			{
				bool flag = false;
				SimOutfit simOutfit = arrayList[i] as SimOutfit;
				OutfitUtils.SetOutfit(simBuilder, simOutfit, this);
				CASPart[] parts = simOutfit.Parts;
				for (int j = 0; j < parts.Length; j++)
				{
					CASPart part = parts[j];
					if ((part.CategoryFlags & 0x1000000) != 0)
					{
						flag = true;
						simBuilder.RemovePart(part);
					}
				}
				if (flag)
				{
					OutfitUtils.AddMissingParts(simBuilder, key, this);
					RemoveOutfit(key, i, release: true);
					ResourceKey resourceKey = simBuilder.CacheOutfit("ReplaceHiddenCasParts_" + FullName + "_" + key.ToString() + "_" + i);
					if (resourceKey != ResourceKey.kInvalidResourceKey)
					{
						SimOutfit outfit = new SimOutfit(resourceKey);
						AddOutfit(outfit, key, i);
						result = true;
					}
				}
				simBuilder.Clear();
			}
		}
		return result;
	}

	public void AddOutfit(SimOutfit outfit)
	{
		AddOutfit(outfit, OutfitCategories.Everyday, isDefault: false);
	}

	public void AddOutfit(SimOutfit outfit, OutfitCategories category)
	{
		AddOutfit(outfit, category, isDefault: false);
	}

	public void AddOutfit(SimOutfit outfit, OutfitCategories category, bool isDefault)
	{
		AddOutfit(outfit, category, (!isDefault) ? (-1) : 0);
	}

	public void AddOutfit(SimOutfit outfit, OutfitCategories category, int index)
	{
		AddOutfitInternal(outfit, category, index, IsUsingMaternityOutfits, ignoreInvalid: false);
	}

	public void AddOutfit(SimOutfit outfit, OutfitCategories category, int index, bool bMaternity)
	{
		AddOutfitInternal(outfit, category, index, bMaternity, ignoreInvalid: false);
	}

	private void AddOutfitInternal(SimOutfit outfit, OutfitCategories category, int index, bool bMaternity, bool ignoreInvalid)
	{
		switch (category)
		{
		case OutfitCategories.All:
		case OutfitCategories.None:
		case OutfitCategories.PrimaryCategories:
		case OutfitCategories.CategoryMask:
			return;
		}
		if (!outfit.IsValid && !ignoreInvalid)
		{
			return;
		}
		ArrayList arrayList = ((!bMaternity) ? (mOutfits[category] as ArrayList) : (mMaternityOutfits[category] as ArrayList));
		if (arrayList == null)
		{
			arrayList = new ArrayList();
			if (bMaternity)
			{
				mMaternityOutfits[category] = arrayList;
			}
			else
			{
				mOutfits[category] = arrayList;
			}
		}
		if (index == -1)
		{
			arrayList.Add(outfit);
		}
		else
		{
			arrayList.Insert(index, outfit);
		}
	}

	public int GetOutfitCount(OutfitCategories category)
	{
		if (!(GetCurrentOutfits()[category] is ArrayList arrayList))
		{
			return 0;
		}
		return arrayList.Count;
	}

	public void RemoveOutfits(OutfitCategories category, bool release, bool lookInBothMaternityAndRegularOutfits)
	{
		if (lookInBothMaternityAndRegularOutfits)
		{
			ArrayList outfits = GetOutfits(category, maternity: false);
			for (int num = outfits.Count - 1; num >= 0; num--)
			{
				RemoveOutfit(category, num, release, bMaternity: false);
			}
			ArrayList outfits2 = GetOutfits(category, maternity: true);
			for (int num2 = outfits2.Count - 1; num2 >= 0; num2--)
			{
				RemoveOutfit(category, num2, release, bMaternity: true);
			}
		}
		else
		{
			RemoveOutfits(category, release);
		}
	}

	public void RemoveOutfits(OutfitCategories category, bool release)
	{
		ArrayList outfits = GetOutfits(category);
		for (int num = outfits.Count - 1; num >= 0; num--)
		{
			RemoveOutfit(category, num, release);
		}
	}

	public SimOutfit RemoveOutfit(OutfitCategories category, int index, bool release)
	{
		return RemoveOutfitInternal(category, index, release, IsUsingMaternityOutfits);
	}

	public SimOutfit RemoveOutfit(OutfitCategories category, int index, bool release, bool bMaternity)
	{
		return RemoveOutfitInternal(category, index, release, bMaternity);
	}

	private SimOutfit RemoveOutfitInternal(OutfitCategories category, int index, bool release, bool bMaternity)
	{
		ArrayList arrayList = ((!bMaternity) ? (mOutfits[category] as ArrayList) : (mMaternityOutfits[category] as ArrayList));
		if (arrayList == null)
		{
			return null;
		}
		SimOutfit simOutfit = null;
		if (index >= arrayList.Count && index == arrayList.Count && category == OutfitCategories.Special)
		{
			index = arrayList.Count - 1;
		}
		if (index < arrayList.Count)
		{
			simOutfit = (SimOutfit)arrayList[index];
			arrayList.RemoveAt(index);
			if (release)
			{
				bool flag = true;
				foreach (OutfitCategories key in mOutfits.Keys)
				{
					if (!(mOutfits[key] is ArrayList arrayList2))
					{
						continue;
					}
					foreach (SimOutfit item in arrayList2)
					{
						SimOutfit simOutfit3 = item;
						if (simOutfit3.Key == simOutfit.Key)
						{
							flag = false;
							break;
						}
					}
				}
				if (flag)
				{
					simOutfit.Uncache();
				}
			}
		}
		return simOutfit;
	}

	public ArrayList GetOutfits(OutfitCategories category, bool maternity)
	{
		ArrayList arrayList = ((!maternity) ? (mOutfits[category] as ArrayList) : (mMaternityOutfits[category] as ArrayList));
		if (arrayList == null)
		{
			return new ArrayList();
		}
		return arrayList;
	}

	public ArrayList GetOutfits(OutfitCategories category)
	{
		return GetOutfits(category, IsUsingMaternityOutfits);
	}

	public SimOutfit GetOutfit(OutfitCategories category, int index)
	{
		ArrayList arrayList = null;
		if (IsUsingMaternityOutfits && AllowOutfitCategoryForPregnancy(category))
		{
			index = 0;
			BuildPregnantOutfit(category);
			arrayList = mMaternityOutfits[category] as ArrayList;
			if (arrayList != null && arrayList.Count == 0)
			{
				arrayList = null;
			}
		}
		if (arrayList == null)
		{
			arrayList = mOutfits[category] as ArrayList;
		}
		if (arrayList == null || index < 0 || arrayList.Count <= index)
		{
			return null;
		}
		return (SimOutfit)arrayList[index];
	}

	public int HasOutfit(OutfitCategories category, ResourceKey outfitKey)
	{
		if (!(mOutfits[category] is ArrayList arrayList))
		{
			return -1;
		}
		for (int i = 0; i < arrayList.Count; i++)
		{
			SimOutfit simOutfit = arrayList[i] as SimOutfit;
			if (simOutfit.Key == outfitKey)
			{
				return i;
			}
		}
		return -1;
	}

	private void BuildPregnantOutfit(OutfitCategories category)
	{
		if (AllowOutfitCategoryForPregnancy(category) && mOutfits[category] is ArrayList { Count: >0 } arrayList)
		{
			SimOutfit outfit = (SimOutfit)arrayList[0];
			BuildPregnantOutfit(outfit, category);
		}
	}

	protected void BuildPregnantOutfit(SimOutfit outfit, OutfitCategories category)
	{
		if (AllowOutfitCategoryForPregnancy(category))
		{
			if (mMaternityOutfits[category] == null)
			{
				mMaternityOutfits[category] = new ArrayList();
			}
			ArrayList arrayList = mMaternityOutfits[category] as ArrayList;
			if (arrayList.Count == 0)
			{
				SimBuilder simBuilder = new SimBuilder();
				simBuilder.UseCompression = true;
				OutfitUtils.SetOutfit(simBuilder, outfit, this);
				OutfitUtils.MakePartsCategoryAppropriateForMaternity(simBuilder, category, this);
				ResourceKey key = simBuilder.CacheOutfit("maternity" + category.ToString() + "_" + outfit.Key.ToString());
				arrayList.Add(new SimOutfit(key));
			}
		}
	}

	public void BuildOutfitWithMaternityIfNecessary(SimOutfit sourceOutfit, OutfitCategories category, bool forceAddRegularOutfit)
	{
		bool flag = false;
		if (IsUsingMaternityOutfits)
		{
			flag = true;
			BuildPregnantOutfit(sourceOutfit, category);
		}
		if (!flag || (flag && forceAddRegularOutfit))
		{
			SimBuilder simBuilder = new SimBuilder();
			simBuilder.TextureSize = 1024u;
			simBuilder.UseCompression = true;
			if (sourceOutfit.IsValid)
			{
				OutfitUtils.SetOutfit(simBuilder, sourceOutfit, this);
				OutfitUtils.MakeCategoryAppropriate(simBuilder, category, this);
				ResourceKey key = simBuilder.CacheOutfit($"BuildOutfitWithMaternityIfNcessary_{simBuilder.Age}_{Simulator.TicksElapsed()}_{category}");
				SimOutfit outfit = new SimOutfit(key);
				AddOutfit(outfit, category, 0, bMaternity: false);
			}
			simBuilder.Dispose();
		}
	}

	public void ClearOutfits(OutfitCategories category, bool safeUncache)
	{
		if (mOutfits[category] is ArrayList arrayList)
		{
			for (int num = arrayList.Count - 1; num >= 0; num--)
			{
				SimOutfit simOutfit = (SimOutfit)arrayList[num];
				arrayList.RemoveAt(num);
				if (safeUncache)
				{
					SimDescription.SafeUncacheOutfit(simOutfit);
				}
				else
				{
					simOutfit.Uncache();
				}
			}
		}
		if (category == OutfitCategories.Special)
		{
			ClearSpecialOutfitIndices();
		}
	}

	public void AssertClearOutfitsUnsafeWorks()
	{
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			if (mOutfits[key] is ArrayList arrayList)
			{
				for (int num = arrayList.Count - 1; num >= 0; num--)
				{
					SimOutfit outfit = (SimOutfit)arrayList[num];
					arrayList.RemoveAt(num);
					SimDescription.SafeUncacheOutfit(outfit);
				}
			}
		}
		mOutfits.Clear();
	}

	public void ClearOutfits(bool safeUncache)
	{
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			ClearOutfits(key, safeUncache);
		}
		mOutfits.Clear();
	}

	public void ClearOutfitsExcept(OutfitCategories categoryToKeep, bool safeUncache)
	{
		OutfitCategoryMap outfitCategoryMap = new OutfitCategoryMap();
		foreach (OutfitCategories key in mOutfits.Keys)
		{
			if (key != categoryToKeep)
			{
				ClearOutfits(key, safeUncache);
			}
			else
			{
				outfitCategoryMap[key] = mOutfits[key];
			}
		}
		mOutfits = outfitCategoryMap;
	}

	public void ClearMaternityOutfits()
	{
		if (mMaternityOutfits == null)
		{
			return;
		}
		OutfitCategoryMap outfitCategoryMap = mMaternityOutfits;
		mMaternityOutfits = new OutfitCategoryMap();
		foreach (OutfitCategories key in outfitCategoryMap.Keys)
		{
			if (!(outfitCategoryMap[key] is ArrayList arrayList))
			{
				continue;
			}
			foreach (SimOutfit item in arrayList)
			{
				SimDescription.SafeUncacheOutfit(item);
			}
		}
	}

	public int AddSpecialOutfit(SimOutfit outfit, string key)
	{
		uint key2 = ResourceUtils.HashString32(key);
		return AddSpecialOutfit(outfit, key2, ignoreInvalid: false);
	}

	public int AddSpecialOutfitAndIgnoreInvalid(SimOutfit outfit, string key)
	{
		uint key2 = ResourceUtils.HashString32(key);
		return AddSpecialOutfit(outfit, key2, ignoreInvalid: true);
	}

	public int AddSpecialOutfitAndIgnoreInvalid(SimOutfit outfit, uint key)
	{
		return AddSpecialOutfit(outfit, key, ignoreInvalid: true);
	}

	public int AddSpecialOutfit(SimOutfit outfit, uint key)
	{
		return AddSpecialOutfit(outfit, key, ignoreInvalid: false);
	}

	public int AddSpecialOutfit(SimOutfit outfit, uint key, bool ignoreInvalid)
	{
		int num = GetOutfitCount(OutfitCategories.Special);
		if (mSpecialOutfitIndices == null)
		{
			mSpecialOutfitIndices = new Dictionary<uint, int>();
		}
		if (mSpecialOutfitIndices.ContainsKey(key))
		{
			num = mSpecialOutfitIndices[key];
		}
		else
		{
			mSpecialOutfitIndices.Add(key, num);
			AddOutfitInternal(outfit, OutfitCategories.Special, -1, IsUsingMaternityOutfits, ignoreInvalid);
		}
		return num;
	}

	public SimOutfit GetSpecialOutfit(string key)
	{
		return GetSpecialOutfit(ResourceUtils.HashString32(key));
	}

	public SimOutfit GetSpecialOutfit(uint key)
	{
		return GetOutfit(OutfitCategories.Special, GetSpecialOutfitIndexFromKey(key));
	}

	public void RemoveSpecialOutfit(string key)
	{
		RemoveSpecialOutfit(ResourceUtils.HashString32(key));
	}

	public void RemoveSpecialOutfit(uint key)
	{
		if (!HasSpecialOutfit(key))
		{
			return;
		}
		int num = mSpecialOutfitIndices[key];
		mSpecialOutfitIndices.Remove(key);
		foreach (uint item in new List<uint>(mSpecialOutfitIndices.Keys))
		{
			if (mSpecialOutfitIndices[item] > num)
			{
				mSpecialOutfitIndices[item]--;
			}
		}
		RemoveOutfitInternal(OutfitCategories.Special, num, release: true, IsUsingMaternityOutfits);
	}

	public void RemoveSpecialOutfitAtIndex(int index)
	{
		List<uint> list = new List<uint>();
		foreach (uint key in mSpecialOutfitIndices.Keys)
		{
			if (mSpecialOutfitIndices[key] == index)
			{
				list.Add(key);
			}
		}
		foreach (uint item in list)
		{
			mSpecialOutfitIndices.Remove(item);
		}
		RemoveOutfitInternal(OutfitCategories.Special, index, release: true, IsUsingMaternityOutfits);
	}

	public void ClearSpecialOutfitIndices()
	{
		if (mSpecialOutfitIndices != null)
		{
			mSpecialOutfitIndices.Clear();
		}
	}

	public bool HasSpecialOutfit(string key)
	{
		return HasSpecialOutfit(ResourceUtils.HashString32(key));
	}

	public bool HasSpecialOutfit(uint key)
	{
		if (mSpecialOutfitIndices != null)
		{
			return mSpecialOutfitIndices.ContainsKey(key);
		}
		return false;
	}

	public bool HasSupernaturalOutfit(ResourceKey outfitKey)
	{
		if (mOutfits.ContainsKey(OutfitCategories.Supernatural) && mOutfits[OutfitCategories.Supernatural] is ArrayList arrayList)
		{
			foreach (SimOutfit item in arrayList)
			{
				if (item.Key == outfitKey)
				{
					return true;
				}
			}
		}
		return false;
	}

	public uint GetSpecialOutfitKeyForIndex(int index)
	{
		if (mSpecialOutfitIndices != null)
		{
			foreach (KeyValuePair<uint, int> mSpecialOutfitIndex in mSpecialOutfitIndices)
			{
				if (mSpecialOutfitIndex.Value == index)
				{
					return mSpecialOutfitIndex.Key;
				}
			}
		}
		return 0u;
	}

	public int GetSpecialOutfitIndexFromKey(uint key)
	{
		if (mSpecialOutfitIndices != null && mSpecialOutfitIndices.TryGetValue(key, out var value))
		{
			return value;
		}
		return -1;
	}

	public void ForceSetBodyShape(float weight, float fitness)
	{
		mCurrentShape.Weight = weight;
		mInitialShape.Weight = weight;
		mCurrentShape.Fit = fitness;
		mInitialShape.Fit = fitness;
	}

	public void ForceSetBodyShape(float morphFat, float morphFit, float morphThin, float morphPregnant)
	{
		mInitialShape.Fat = (mCurrentShape.Fat = morphFat);
		ref BodyShape reference = ref mInitialShape;
		float fit = (mCurrentShape.Fit = morphFit);
		reference.Fit = fit;
		mInitialShape.Thin = (mCurrentShape.Thin = morphThin);
		mInitialShape.Pregnant = (mCurrentShape.Pregnant = morphPregnant);
	}

	public bool AllowOutfitCategoryForPregnancy(OutfitCategories category)
	{
		switch (category)
		{
		case OutfitCategories.MartialArts:
		case OutfitCategories.AuxCareer:
		case OutfitCategories.Makeover:
		case OutfitCategories.SkinnyDippingTowel:
		case OutfitCategories.Special:
		case OutfitCategories.Supernatural:
			return false;
		default:
			return true;
		}
	}

	public void ApplyBodyTypeToAllOutfits(SimOutfit uniformToApply, BodyTypes bodyType, string uniformTag)
	{
		OutfitCategories categoriesToSkipOver = OutfitCategories.Supernatural;
		ApplyBodyTypeToAllOutfits(uniformToApply, (ulong)(1L << (int)bodyType), uniformTag, null, categoriesToSkipOver);
	}

	public void ApplyBodyTypeToAllOutfits(SimOutfit uniformToApply, ulong uniformComponents, string uniformTag)
	{
		OutfitCategories categoriesToSkipOver = OutfitCategories.Supernatural;
		ApplyBodyTypeToAllOutfits(uniformToApply, uniformComponents, uniformTag, null, categoriesToSkipOver);
	}

	public void ApplyBodyTypeToAllOutfits(SimOutfit uniformToApply, BodyTypes bodyType, string uniformTag, SimBuilder builder)
	{
		OutfitCategories categoriesToSkipOver = OutfitCategories.Supernatural;
		ApplyBodyTypeToAllOutfits(uniformToApply, (ulong)(1L << (int)bodyType), uniformTag, builder, categoriesToSkipOver);
	}

	public void ApplyBodyTypeToAllOutfits(SimOutfit uniformToApply, ulong uniformComponents, string uniformTag, SimBuilder builder, OutfitCategories categoriesToSkipOver)
	{
		bool flag = this is SimDescription simDescription && simDescription.IsMermaid;
		OutfitCategories[] listOfCategories = ListOfCategories;
		foreach (OutfitCategories outfitCategories in listOfCategories)
		{
			if ((outfitCategories & categoriesToSkipOver) != 0)
			{
				continue;
			}
			if (outfitCategories == OutfitCategories.Special && flag)
			{
				if (!(mOutfits[outfitCategories] is ArrayList arrayList))
				{
					continue;
				}
				List<uint> list = new List<uint>();
				for (int j = 0; j < arrayList.Count; j++)
				{
					list.Add(GetSpecialOutfitKeyForIndex(j));
				}
				foreach (uint item in list)
				{
					SimOutfit specialOutfit = GetSpecialOutfit(item);
					ResourceKey key = OutfitUtils.ApplyUniformToOutfit(specialOutfit, uniformToApply, this, uniformComponents, "ApplyBodyTypeToAllOutfits_" + outfitCategories.ToString() + "_" + item + "_" + uniformTag, builder);
					SimOutfit simOutfit = new SimOutfit(key);
					if (simOutfit.IsValid)
					{
						RemoveSpecialOutfit(item);
						AddSpecialOutfit(simOutfit, item);
					}
				}
			}
			else
			{
				if (!(mOutfits[outfitCategories] is ArrayList arrayList2))
				{
					continue;
				}
				for (int k = 0; k < arrayList2.Count; k++)
				{
					SimOutfit source = arrayList2[k] as SimOutfit;
					ResourceKey key2 = OutfitUtils.ApplyUniformToOutfit(source, uniformToApply, this, uniformComponents, "ApplyBodyTypeToAllOutfits_" + outfitCategories.ToString() + "_" + k + "_" + uniformTag, builder);
					SimOutfit simOutfit2 = new SimOutfit(key2);
					if (simOutfit2.IsValid)
					{
						RemoveOutfit(outfitCategories, k, release: true);
						AddOutfit(simOutfit2, outfitCategories, k);
					}
				}
			}
		}
	}

	public void RemoveBodyTypeOnAllOutfits(BodyTypes bodyType, SimBuilder builder)
	{
		OutfitCategories[] listOfCategories = ListOfCategories;
		foreach (OutfitCategories outfitCategories in listOfCategories)
		{
			if (outfitCategories == OutfitCategories.Supernatural || !(mOutfits[outfitCategories] is ArrayList arrayList))
			{
				continue;
			}
			for (int j = 0; j < arrayList.Count; j++)
			{
				SimOutfit simOutfit = arrayList[j] as SimOutfit;
				CASPart[] parts = simOutfit.Parts;
				for (int k = 0; k < parts.Length; k++)
				{
					CASPart part = parts[k];
					if (part.BodyType == bodyType)
					{
						builder.RemovePart(part);
					}
				}
				ResourceKey key = builder.CacheOutfit("ApplyBodyTypeToAllOutfits_" + outfitCategories.ToString() + j);
				SimOutfit outfit = new SimOutfit(key);
				RemoveOutfit(outfitCategories, j, release: true);
				AddOutfit(outfit, outfitCategories, j);
			}
		}
	}

	public void SetSkinAndHairForAllOutfits(CASAgeGenderFlags simsAge, ResourceKey skinToneKey, float skinToneIndex, ResourceKey hairKey, bool randomHair, Color[] hairColors)
	{
		OutfitCategories[] listOfCategories = ListOfCategories;
		foreach (OutfitCategories outfitCategories in listOfCategories)
		{
			if (outfitCategories == OutfitCategories.Supernatural)
			{
				continue;
			}
			ArrayList arrayList = Outfits[outfitCategories] as ArrayList;
			for (int j = 0; j < arrayList.Count; j++)
			{
				SimOutfit outfit = (SimOutfit)arrayList[j];
				SimBuilder simBuilder = new SimBuilder();
				simBuilder.Clear();
				simBuilder.UseCompression = true;
				simBuilder.Age = simsAge;
				OutfitUtils.SetAutomaticModifiers(simBuilder);
				OutfitUtils.SetOutfit(simBuilder, outfit, null);
				if (randomHair)
				{
					simBuilder.RemoveParts(BodyTypes.Hair);
					OutfitUtils.AddMissingParts(simBuilder, OutfitCategories.Naked, randomize: true, this, isAlien: false);
				}
				else if (hairKey != ResourceKey.kInvalidResourceKey)
				{
					simBuilder.RemoveParts(BodyTypes.Hair);
					simBuilder.AddPart(hairKey);
				}
				if (hairColors != null)
				{
					OutfitUtils.InjectHairColor(simBuilder, hairColors, BodyTypes.Hair);
				}
				simBuilder.SkinTone = skinToneKey;
				simBuilder.SkinToneIndex = skinToneIndex;
				ResourceKey key = simBuilder.CacheOutfit($"RebuiltOccult_{outfitCategories}_{j}");
				SimOutfit outfit2 = new SimOutfit(key);
				if (outfitCategories == OutfitCategories.Special)
				{
					uint specialOutfitKeyForIndex = GetSpecialOutfitKeyForIndex(j);
					RemoveSpecialOutfitAtIndex(j);
					AddSpecialOutfit(outfit2, specialOutfitKeyForIndex);
				}
				else
				{
					RemoveOutfit(outfitCategories, j, release: true);
					AddOutfit(outfit2, outfitCategories, j);
				}
			}
		}
	}

	public void SetSkinToneForAllOutfits(CASAgeGenderFlags simsAge, ResourceKey skinToneKey, float skinToneIndex)
	{
		SetSkinAndHairForAllOutfits(simsAge, skinToneKey, skinToneIndex, ResourceKey.kInvalidResourceKey, randomHair: false, null);
	}

	public void SetSkinToneForAllOutfits(CASAgeGenderFlags simsAge, CASSkinTones skinTone, float skinToneIndex)
	{
		ResourceKey skinToneKey = new ResourceKey((ulong)skinTone, 55867754u, 0u);
		SetSkinToneForAllOutfits(simsAge, skinToneKey, skinToneIndex);
	}

	public void AddSupernaturalData(OccultTypes occultType)
	{
		if (mSupernaturalData != null)
		{
			RemoveSupernaturalData();
		}
		mSupernaturalData = CASSupernaturalData.Create(occultType);
	}

	public void RemoveSupernaturalData()
	{
		if (mSupernaturalData != null)
		{
			mSupernaturalData = null;
		}
	}

	public bool ExportSpecialOutfitIndicies(IPropertyStreamWriter writer)
	{
		int value = ((mSpecialOutfitIndices != null) ? mSpecialOutfitIndices.Count : 0);
		writer.WriteInt32(0u, value);
		if (mSpecialOutfitIndices != null)
		{
			uint num = 0u;
			foreach (KeyValuePair<uint, int> mSpecialOutfitIndex in mSpecialOutfitIndices)
			{
				writer.WriteUint32(++num, mSpecialOutfitIndex.Key);
				writer.WriteInt32(++num, mSpecialOutfitIndex.Value);
			}
		}
		return true;
	}

	public bool ImportSpecialOutfitIndicies(IPropertyStreamReader reader)
	{
		if (mSpecialOutfitIndices != null)
		{
			mSpecialOutfitIndices.Clear();
		}
		reader.ReadInt32(0u, out var value, 0);
		if (value > 0)
		{
			if (mSpecialOutfitIndices == null)
			{
				mSpecialOutfitIndices = new Dictionary<uint, int>();
			}
			for (uint num = 0u; num < value; num++)
			{
				uint num2 = num * 2;
				if (reader.ReadUint32(num2 + 1, out var value2, 0u) && reader.ReadInt32(num2 + 2, out var value3, 0))
				{
					mSpecialOutfitIndices.Add(value2, value3);
				}
			}
		}
		return true;
	}
}
