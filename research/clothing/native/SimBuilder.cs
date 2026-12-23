using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace.CAS
{
	[ComVisible(false)]
	[Persistable]
	public class SimBuilder : IDisposable, IPersistPostLoad
	{
		private ICASUtils mUtils;

		private uint mHandle = uint.MaxValue;

		private CASAgeGenderFlags mAgeGenderSpecies;

		private Dictionary<ResourceKey, CASPart> mCASParts = new Dictionary<ResourceKey, CASPart>();

		private Hashtable mPartPresetEntries = new Hashtable();

		private Hashtable mPartPresetStrings = new Hashtable();

		private Hashtable mFacialBlends = new Hashtable();

		private ResourceKey mSkinToneKey = new ResourceKey(0uL, 0u, 0u);

		private float mSkinToneIndex;

		private float[] mSecondaryNormalMapWeights = new float[2];

		private Vector3 mHairBaseColor = new Vector3(0.95f, 0.93f, 0.72f);

		private Vector3 mHairHaloLowColor = new Vector3(0.86f, 0.82f, 0.71f);

		private Vector3 mHairHaloHighColor = new Vector3(0.86f, 0.87f, 0.76f);

		public CASAgeGenderFlags Age
		{
			get
			{
				return mAgeGenderSpecies & CASAgeGenderFlags.AgeMask;
			}
			set
			{
				mAgeGenderSpecies &= ~CASAgeGenderFlags.AgeMask;
				mAgeGenderSpecies |= value;
				mUtils.SimBuilderSetAgeGenderSpecies(mHandle, mAgeGenderSpecies);
			}
		}

		public CASAgeGenderFlags Gender
		{
			get
			{
				return mAgeGenderSpecies & CASAgeGenderFlags.GenderMask;
			}
			set
			{
				mAgeGenderSpecies &= ~CASAgeGenderFlags.GenderMask;
				mAgeGenderSpecies |= value;
				mUtils.SimBuilderSetAgeGenderSpecies(mHandle, mAgeGenderSpecies);
			}
		}

		public CASAgeGenderFlags Species
		{
			get
			{
				return mAgeGenderSpecies & CASAgeGenderFlags.SpeciesMask;
			}
			set
			{
				mAgeGenderSpecies &= ~CASAgeGenderFlags.SpeciesMask;
				mAgeGenderSpecies |= value;
				mUtils.SimBuilderSetAgeGenderSpecies(mHandle, mAgeGenderSpecies);
			}
		}

		public ResourceKey SkinTone
		{
			get
			{
				return mSkinToneKey;
			}
			set
			{
				mSkinToneKey = value;
				mUtils.SimBuilderSetSkinTone(mHandle, mSkinToneKey);
			}
		}

		public ResourceKey SkinToneRamp
		{
			get
			{
				return mUtils.SimBuilderGetSkinToneRampKey(mHandle);
			}
		}

		public float SkinToneIndex
		{
			get
			{
				return mSkinToneIndex;
			}
			set
			{
				mSkinToneIndex = Math.Max(0f, Math.Min(1f, value));
				mUtils.SimBuilderSetSkinToneIndex(mHandle, mSkinToneIndex);
			}
		}

		public Vector3 HairBaseColor
		{
			get
			{
				return mHairBaseColor;
			}
			set
			{
				mHairBaseColor = value;
				mUtils.SimBuilderSetHairBaseColor(mHandle, mHairBaseColor);
			}
		}

		public Vector3 HairHaloLowColor
		{
			get
			{
				return mHairHaloLowColor;
			}
			set
			{
				mHairHaloLowColor = value;
				mUtils.SimBuilderSetHairHaloLowColor(mHandle, mHairHaloLowColor);
			}
		}

		public Vector3 HairHaloHighColor
		{
			get
			{
				return mHairHaloHighColor;
			}
			set
			{
				mHairHaloHighColor = value;
				mUtils.SimBuilderSetHairHaloHighColor(mHandle, mHairHaloHighColor);
			}
		}

		public uint TextureSize
		{
			get
			{
				return mUtils.SimBuilderGetTextureSize(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetTextureSize(mHandle, value);
			}
		}

		public float MorphFat
		{
			get
			{
				return mUtils.SimBuilderGetMorphWeightA(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetMorphWeightA(mHandle, value);
			}
		}

		public float MorphFit
		{
			get
			{
				return mUtils.SimBuilderGetMorphWeightB(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetMorphWeightB(mHandle, value);
			}
		}

		public float MorphThin
		{
			get
			{
				return mUtils.SimBuilderGetMorphWeightC(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetMorphWeightC(mHandle, value);
			}
		}

		public float MorphSpecial
		{
			get
			{
				return mUtils.SimBuilderGetMorphWeightD(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetMorphWeightD(mHandle, value);
			}
		}

		public float NumCurls
		{
			get
			{
				return mUtils.SimBuilderGetNumCurls(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetNumCurls(mHandle, value);
			}
		}

		public float CurlPixelRadius
		{
			get
			{
				return mUtils.SimBuilderGetCurlPixelRadius(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetCurlPixelRadius(mHandle, value);
			}
		}

		public ResourceKey FurMap
		{
			get
			{
				return mUtils.SimBuilderGetFurMap(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetFurMap(mHandle, value);
			}
		}

		public CASHighlightModes HighlightMode
		{
			set
			{
				mUtils.SimBuilderSetHighlightMode(mHandle, (uint)value);
			}
		}

		public uint HighlightIndex
		{
			set
			{
				mUtils.SimBuilderSetHighlightIndex(mHandle, value);
			}
		}

		public uint SelectionIndex
		{
			set
			{
				mUtils.SimBuilderSetSelectionIndex(mHandle, value);
			}
		}

		public bool UseCompression
		{
			get
			{
				return mUtils.SimBuilderGetUseCompression(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetUseCompression(mHandle, value);
			}
		}

		public bool CacheAtlases
		{
			set
			{
				mUtils.SimBuilderSetCacheAtlases(mHandle, value);
			}
		}

		public bool WaitForTextures
		{
			get
			{
				return mUtils.SimBuilderGetWaitForTextures(mHandle);
			}
			set
			{
				mUtils.SimBuilderSetWaitForTextures(mHandle, value);
			}
		}

		public Dictionary<ResourceKey, CASPart>.KeyCollection PartKeys
		{
			get
			{
				return mCASParts.Keys;
			}
		}

		public Dictionary<ResourceKey, CASPart>.ValueCollection Parts
		{
			get
			{
				return mCASParts.Values;
			}
		}

		public ArrayList WornParts
		{
			get
			{
				return new ArrayList(mCASParts.Values);
			}
		}

		public ArrayList FacialBlends
		{
			get
			{
				return new ArrayList(mFacialBlends.Keys);
			}
		}

		public uint ModelHandle
		{
			get
			{
				return mUtils.SimBuilderGetModelHandle(mHandle);
			}
		}

		public uint SimBuilderHandle
		{
			get
			{
				return mHandle;
			}
		}

		public static event PresetStringFromPresetEntryDelegate PresetStringFromPresetEntry;

		public static event PresetEntryFromPresetStringDelegate PresetEntryFromPresetString;

		public SimBuilder()
		{
			mUtils = (ICASUtils)AppDomain.CurrentDomain.GetData("CASUtils");
			mHandle = mUtils.SimBuilderCreate();
		}

		~SimBuilder()
		{
			Dispose(true);
		}

		public float[] GetSecondaryNormalMapWeights()
		{
			return mSecondaryNormalMapWeights;
		}

		public void SetSecondaryNormalMapWeight(uint index, float value)
		{
			mSecondaryNormalMapWeights[index] = Math.Max(0f, Math.Min(1f, value));
			mUtils.SimBuilderSetSecondaryNormalMapWeight(mHandle, index, mSecondaryNormalMapWeights[index]);
		}

		public void SetSecondaryNormalMapWeights(float[] values)
		{
			for (uint num = 0u; num < 2; num++)
			{
				mSecondaryNormalMapWeights[num] = Math.Max(0f, Math.Min(1f, values[num]));
				mUtils.SimBuilderSetSecondaryNormalMapWeight(mHandle, num, mSecondaryNormalMapWeights[num]);
			}
		}

		public void PersistPostLoad()
		{
			mUtils = (ICASUtils)AppDomain.CurrentDomain.GetData("CASUtils");
		}

		private void Dispose(bool fromDtor)
		{
			if (mHandle != uint.MaxValue)
			{
				mUtils.SimBuilderFree(mHandle);
				mHandle = uint.MaxValue;
			}
			if (!fromDtor)
			{
				GC.SuppressFinalize(this);
			}
		}

		public string GetPartName(ResourceKey partKey)
		{
			return mUtils.PartDataGetName(partKey);
		}

		public string[] GetPartPresets(ResourceKey partKey)
		{
			uint num = mUtils.PartDataNumPresets(partKey);
			if (num == 0)
			{
				return new string[0];
			}
			string[] array = new string[num];
			for (uint num2 = 0u; num2 < num; num2++)
			{
				array[num2] = mUtils.PartDataGetPreset(partKey, num2);
			}
			return array;
		}

		public void Clear()
		{
			Clear(true);
		}

		public void Clear(bool bClearObjectId)
		{
			mCASParts.Clear();
			mFacialBlends.Clear();
			mUtils.SimBuilderClearParts(mHandle, bClearObjectId);
		}

		public ResourceKey SaveOutfit(string packageName)
		{
			return SaveOutfit(packageName, false, ulong.MaxValue);
		}

		public ResourceKey SaveOutfit(string packageName, ulong uniformComponents)
		{
			return SaveOutfit(packageName, false, uniformComponents);
		}

		public ResourceKey SaveOutfit(string packageName, bool cacheLODs)
		{
			return SaveOutfit(packageName, cacheLODs, ulong.MaxValue);
		}

		public ResourceKey SaveUserOutfit(ulong uniformComponents)
		{
			foreach (CASPart value in mCASParts.Values)
			{
				SetPresetStringFromPresetEntry(value.Key);
			}
			return mUtils.SimBuilderSaveUserOutfit(mHandle, uniformComponents);
		}

		public bool ShareOutfit(string packageName, string description, ulong uniformComponents)
		{
			foreach (CASPart value in mCASParts.Values)
			{
				SetPresetStringFromPresetEntry(value.Key);
			}
			return mUtils.SimBuilderShareOutfit(mHandle, packageName, description, uniformComponents);
		}

		private void SetPresetStringFromPresetEntry(ResourceKey partKey)
		{
			object obj = mPartPresetEntries[partKey];
			if (obj != null && mPartPresetStrings[partKey] == null)
			{
				string text = PresetStringFromPresetEntry(obj);
				mPartPresetStrings[partKey] = text;
				mUtils.SimBuilderSetPartPreset(mHandle, partKey, text);
			}
		}

		public ResourceKey SaveOutfit(string packageName, bool cacheLODs, ulong uniformComponents)
		{
			foreach (CASPart value in mCASParts.Values)
			{
				SetPresetStringFromPresetEntry(value.Key);
			}
			return mUtils.SimBuilderSaveOutfit(mHandle, packageName, cacheLODs, uniformComponents);
		}

		public ResourceKey SaveSkinTonePreset(string packageName)
		{
			return mUtils.SimBuilderSaveSkinTonePreset(mHandle, packageName);
		}

		public ResourceKey SaveCompoundBlend(uint region, string packageName)
		{
			return mUtils.SimBuilderSaveCompoundBlend(mHandle, region, packageName);
		}

		public void SavePartPreset(ResourceKey partKey, string presetName, string preset)
		{
			SetPresetStringFromPresetEntry(partKey);
			mUtils.SimBuilderSavePartPreset(mHandle, partKey, presetName, preset);
		}

		public ResourceKey CacheOutfit(string instanceName)
		{
			return CacheOutfit(instanceName, ulong.MaxValue, false);
		}

		public ResourceKey CacheOutfit(string instanceName, ulong uniformComponents, bool bSimSave)
		{
			foreach (CASPart value in mCASParts.Values)
			{
				SetPresetStringFromPresetEntry(value.Key);
			}
			return mUtils.SimBuilderCacheOutfit(mHandle, instanceName, uniformComponents, bSimSave);
		}

		public ResourceKey CacheOutfit(string instanceName, bool bSimSave)
		{
			return CacheOutfit(instanceName, ulong.MaxValue, bSimSave);
		}

		public bool AddPart(ResourceKey partKey)
		{
			CASPart value = new CASPart(partKey);
			if (value.Key == ResourceKey.kInvalidResourceKey)
			{
				return false;
			}
			bool result = mUtils.SimBuilderAddPart(mHandle, partKey);
			mCASParts[value.Key] = value;
			return result;
		}

		public bool AddPart(CASPart part)
		{
			bool result = true;
			if (!mCASParts.ContainsKey(part.Key))
			{
				result = mUtils.SimBuilderAddPart(mHandle, part, 0);
			}
			mCASParts[part.Key] = part;
			return result;
		}

		public void SetPartCompositor(CASPart part, CASPartFlags partType, bool isSpecular, string paramName, byte[] data)
		{
			uint compositorHash = ResourceUtils.HashString32(paramName);
			mUtils.SimBuilderSetPartCompositor(mHandle, part, (uint)partType, isSpecular, compositorHash, data);
		}

		private void SetPartPresetString(ResourceKey key, string presetString)
		{
			if (presetString == string.Empty)
			{
				mPartPresetStrings.Remove(key);
			}
			else
			{
				mPartPresetStrings[key] = presetString;
			}
			if (presetString != string.Empty)
			{
				mUtils.SimBuilderSetPartPreset(mHandle, key, presetString);
			}
		}

		public void SetPartPreset(ResourceKey key, object presetEntry, string presetString)
		{
			SetPartPresetString(key, presetString);
			mPartPresetEntries[key] = presetEntry;
		}

		public string GetDesignPresetString(CASPart part)
		{
			object obj = mPartPresetStrings[part.Key];
			string text;
			if (obj != null)
			{
				text = obj as string;
			}
			else
			{
				obj = mPartPresetEntries[part.Key];
				if (obj != null && PresetStringFromPresetEntry != null)
				{
					return PresetStringFromPresetEntry(obj);
				}
				ResourceKey resKey = new ResourceKey(part.Key.InstanceId, 53690476u, (uint)(part.Key.GroupId & -16777216));
				text = Simulator.LoadXMLString(resKey);
				if (string.IsNullOrEmpty(text))
				{
					if (!ObjectDesigner.SetCASPart(part.Key))
					{
						return string.Empty;
					}
					uint designPresetIndexFromId = ObjectDesigner.GetDesignPresetIndexFromId(ObjectDesigner.DefaultPresetId);
					text = ObjectDesigner.GetDesignPreset(designPresetIndexFromId);
					if (string.IsNullOrEmpty(text))
					{
						return string.Empty;
					}
				}
				mPartPresetStrings[part.Key] = text;
			}
			return text;
		}

		public object GetDesignPresetEntry(CASPart part)
		{
			object obj = mPartPresetEntries[part.Key];
			if (obj != null)
			{
				return obj;
			}
			if (PresetEntryFromPresetString != null)
			{
				string designPresetString = GetDesignPresetString(part);
				object obj2 = (mPartPresetEntries[part.Key] = PresetEntryFromPresetString(designPresetString));
				obj = obj2;
			}
			return obj;
		}

		public static string GetPresetStringFromPresetEntry(object presetEntry)
		{
			if (PresetStringFromPresetEntry != null)
			{
				return PresetStringFromPresetEntry(presetEntry);
			}
			return null;
		}

		public static object GetPresetEntryFromPresetString(string presetString)
		{
			if (PresetEntryFromPresetString != null)
			{
				return PresetEntryFromPresetString(presetString);
			}
			return null;
		}

		public ResourceKey GetPatternKey(CASPart part, string paramName)
		{
			uint compositorHash = ResourceUtils.HashString32(paramName);
			return mUtils.SimBuilderGetPatternKey(mHandle, part, compositorHash);
		}

		public float GetFacialBlend(ResourceKey key)
		{
			return mUtils.SimBuilderGetFacialBlend(mHandle, key);
		}

		public uint GetNumBones()
		{
			return mUtils.SimBuilderGetNumBones(mHandle);
		}

		public string GetBoneDelta(uint index, ref Vector3 position, ref Quaternion orientation, ref Vector3 scale)
		{
			return mUtils.SimBuilderGetBoneDelta(mHandle, index, ref position, ref orientation, ref scale);
		}

		public bool SetFacialBlend(ResourceKey key, float amount)
		{
			if (amount == 0f)
			{
				mFacialBlends.Remove(key);
			}
			else
			{
				mFacialBlends[key] = amount;
			}
			return mUtils.SimBuilderSetFacialBlend(mHandle, key, amount);
		}

		public void AttachToSceneObject(ObjectGuid objectId)
		{
			mUtils.SimBuilderAttachToSceneObject(mHandle, objectId);
		}

		public void SetupCASRoomObject(ObjectGuid objectId)
		{
			mUtils.SimBuilderSetupCASRoomObject(mHandle, objectId);
		}

		public void ApplyBoneDeltas()
		{
			mUtils.SimBuilderApplyBoneDeltas(mHandle);
		}

		public List<CASPart> GetWornParts(params BodyTypes[] types)
		{
			List<CASPart> list = new List<CASPart>();
			foreach (CASPart value in mCASParts.Values)
			{
				foreach (BodyTypes bodyTypes in types)
				{
					if (bodyTypes == value.BodyType)
					{
						list.Add(value);
						break;
					}
				}
			}
			return list;
		}

		public Hashtable GetFacialBlends()
		{
			return mFacialBlends.Clone() as Hashtable;
		}

		public void ClearBlends()
		{
			mFacialBlends.Clear();
			mUtils.SimBuilderClearFacialBlends(mHandle);
		}

		public void RemoveParts(params BodyTypes[] types)
		{
			List<CASPart> list = new List<CASPart>(mCASParts.Count);
			foreach (CASPart value in mCASParts.Values)
			{
				foreach (BodyTypes bodyTypes in types)
				{
					if (bodyTypes == value.BodyType)
					{
						list.Add(value);
						break;
					}
				}
			}
			foreach (CASPart item in list)
			{
				mUtils.SimBuilderRemovePart(mHandle, item);
				mCASParts.Remove(item.Key);
			}
		}

		public void RemovePart(CASPart part)
		{
			if (mCASParts.Remove(part.Key))
			{
				mUtils.SimBuilderRemovePart(mHandle, part);
			}
		}

		public uint GetDiffuseTextureBuilder(ResourceKey key)
		{
			return mUtils.SimBuilderGetDiffuseTextureBuilder(mHandle, key);
		}

		public uint GetFabricTextureBuilder(uint tbHandle, uint stepNum)
		{
			return mUtils.SimBuilderGetFabricTextureBuilder(mHandle, tbHandle, stepNum);
		}

		public int GetNumTextureBlenderSteps(uint tbHandle)
		{
			return mUtils.SimBuilderGetNumTextureBlenderSteps(mHandle, tbHandle);
		}

		public uint GetTextureBlenderType(uint tbHandle, uint stepNum)
		{
			return mUtils.SimBuilderGetTextureBlenderType(mHandle, tbHandle, stepNum);
		}

		public void SetRotation(uint tbHandle, uint stepNum, float rotation)
		{
			mUtils.SimBuilderSetRotation(mHandle, tbHandle, stepNum, rotation);
		}

		public void SetColor(uint tbHandle, uint stepNum, uint color)
		{
			mUtils.SimBuilderSetColor(mHandle, tbHandle, stepNum, color);
		}

		public uint GetColor(uint tbHandle, uint stepNum)
		{
			return mUtils.SimBuilderGetColor(mHandle, tbHandle, stepNum);
		}

		public void SetHSVToRGB(uint tbHandle, uint stepNum, float shift0, float shift1, float shift2)
		{
			mUtils.SimBuilderSetHSVToRGB(mHandle, tbHandle, stepNum, shift0, shift1, shift2);
		}

		public void GetHSVToRGB(uint tbHandle, uint stepNum, ref float shift0, ref float shift1, ref float shift2)
		{
			mUtils.SimBuilderGetHSVToRGB(mHandle, tbHandle, stepNum, ref shift0, ref shift1, ref shift2);
		}

		public void GetBodyTypeAndRegionFromPickData(int pickId, ref int bodyType, ref int partRegion)
		{
			mUtils.SimBuilderGetBodyTypeAndRegionFromPickData(mHandle, pickId, ref bodyType, ref partRegion);
		}

		public uint GetPickDataFromBodyTypeAndRegion(int bodyType, int partRegion)
		{
			return mUtils.SimBuilderGetPickDataFromBodyTypeAndRegion(mHandle, bodyType, partRegion);
		}

		public void SetFabric(uint tbHandle, uint stepNum, ResourceKey key)
		{
			mUtils.SimBuilderSetFabric(mHandle, tbHandle, stepNum, key);
		}

		public ResourceKey GetFabric(uint tbHandle, uint stepNum)
		{
			return mUtils.SimBuilderGetFabric(mHandle, tbHandle, stepNum);
		}

		public bool TextureBlenderStepIsVisible(uint tbHandle, uint stepNum)
		{
			return mUtils.SimBuilderTextureBlenderStepIsVisible(mHandle, tbHandle, stepNum);
		}

		public bool IsDirty()
		{
			return mUtils.SimBuilderIsDirty(mHandle);
		}

		public bool IsRigDirty()
		{
			return mUtils.SimBuilderIsRigDirty(mHandle);
		}

		public void BuildModel(int detailLevel)
		{
			Simulator.CheckYieldingContext();
			mUtils.SimBuilderBuildModel(mHandle, detailLevel, 0u);
		}

		public void BuildModel(int detailLevel, uint processLimit)
		{
			Simulator.CheckYieldingContext();
			mUtils.SimBuilderBuildModel(mHandle, detailLevel, processLimit);
		}

		public bool CachePart(ResourceKey key)
		{
			Simulator.CheckYieldingContext();
			return mUtils.SimBuilderCachePart(mHandle, key);
		}

		public void UncachePart(ResourceKey key)
		{
			Simulator.CheckYieldingContext();
			mUtils.SimBuilderUncachePart(mHandle, key);
		}

		public bool ResetAnimation()
		{
			return mUtils.SimBuilderResetAnimation(mHandle);
		}

		public void Dispose()
		{
			Dispose(false);
		}
	}
}
