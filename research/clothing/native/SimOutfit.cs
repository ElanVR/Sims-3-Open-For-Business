using System;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace.CAS
{
	[Persistable]
	[ComVisible(false)]
	public class SimOutfit
	{
		[ComVisible(false)]
		public struct BlendInfo
		{
			public ResourceKey key;

			public float amount;
		}

		public static uint kUserFlag;

		public static bool mCareerUserFlag;

		private static ICASUtils gUtils;

		private uint mHandle;

		private ResourceKey mKey = default(ResourceKey);

		private bool mIsLoaded;

		public bool IsValid
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return mHandle != 0;
			}
		}

		public ResourceKey Key
		{
			get
			{
				return mKey;
			}
		}

		public bool CareerUserFlag
		{
			get
			{
				return mCareerUserFlag;
			}
			set
			{
				mCareerUserFlag = value;
			}
		}

		public CASAgeGenderFlags AgeGenderSpecies
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return (CASAgeGenderFlags)gUtils.SimOutfitGetAgeGenderSpecies(mHandle);
			}
		}

		public ResourceKey SkinToneKey
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetSkinToneKey(mHandle);
			}
		}

		public float SkinToneIndex
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetSkinToneIndex(mHandle);
			}
		}

		public float[] SecondaryNormalMapWeights
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				float[] array = new float[2];
				for (uint num = 0u; num < 2; num++)
				{
					array[num] = gUtils.SimOutfitGetSecondaryNormalMapWeight(mHandle, num);
				}
				return array;
			}
		}

		public ResourceKey RigKey
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetRigKey(mHandle);
			}
		}

		public Vector3 HairBaseColor
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetHairBaseColor(mHandle);
			}
		}

		public Vector3 HairHaloLowColor
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetHairHaloLowColor(mHandle);
			}
		}

		public Vector3 HairHaloHighColor
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetHairHaloHighColor(mHandle);
			}
		}

		public float MorphWeightA
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetMorphWeightA(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetMorphWeightA(mHandle, value);
			}
		}

		public float MorphWeightB
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetMorphWeightB(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetMorphWeightB(mHandle, value);
			}
		}

		public float MorphWeightC
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetMorphWeightC(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetMorphWeightC(mHandle, value);
			}
		}

		public float MorphWeightD
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetMorphWeightD(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetMorphWeightD(mHandle, value);
			}
		}

		public float NumCurls
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetNumCurls(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetNumCurls(mHandle, value);
			}
		}

		public float CurlPixelRadius
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetCurlPixelRadius(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetCurlPixelRadius(mHandle, value);
			}
		}

		public ResourceKey FurMap
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				return gUtils.SimOutfitGetFurMap(mHandle);
			}
			set
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				gUtils.SimOutfitSetFurMap(mHandle, value);
			}
		}

		public BlendInfo[] Blends
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				uint num = gUtils.SimOutfitGetNumBlends(mHandle);
				BlendInfo[] array = new BlendInfo[num];
				for (uint num2 = 0u; num2 < num; num2++)
				{
					array[num2] = gUtils.SimOutfitGetBlendInfo(mHandle, num2);
				}
				return array;
			}
		}

		public CASPart[] Parts
		{
			get
			{
				if (!mIsLoaded)
				{
					LoadSimoutfit();
				}
				uint num = gUtils.SimOutfitGetNumParts(mHandle);
				CASPart[] array = new CASPart[num];
				for (uint num2 = 0u; num2 < num; num2++)
				{
					array[num2] = gUtils.SimOutfitGetPart(mHandle, num2);
				}
				return array;
			}
		}

		static SimOutfit()
		{
			kUserFlag = 2u;
			mCareerUserFlag = false;
			gUtils = null;
			gUtils = (ICASUtils)AppDomain.CurrentDomain.GetData("CASUtils");
		}

		protected SimOutfit()
		{
		}

		public SimOutfit(ResourceKey key)
		{
			mKey = key;
			LoadSimoutfit();
		}

		public SimOutfit(ResourceKey key, bool delayLoad)
		{
			mKey = key;
			if (!delayLoad)
			{
				LoadSimoutfit();
			}
		}

		~SimOutfit()
		{
			if (mHandle != 0)
			{
				gUtils.SimOutfitFree(mHandle);
				mHandle = 0u;
			}
		}

		private void LoadSimoutfit()
		{
			if (!mIsLoaded)
			{
				mHandle = gUtils.SimOutfitLoad(mKey);
				mIsLoaded = true;
			}
		}

		public bool Uncache()
		{
			if (mHandle != 0)
			{
				return gUtils.SimOutfitUncache(mKey);
			}
			return false;
		}

		public void Dump()
		{
			gUtils.SimOutfitDump(mHandle);
		}

		public string GetPartPreset(ResourceKey key)
		{
			if (!mIsLoaded)
			{
				LoadSimoutfit();
			}
			return gUtils.SimOutfitGetPartPreset(mHandle, key);
		}

		public void SetPartPreset(ResourceKey key, string presetString)
		{
			if (!mIsLoaded)
			{
				LoadSimoutfit();
			}
			gUtils.SimOutfitSetPartPreset(mHandle, key, presetString);
		}

		public ulong GetComponents()
		{
			if (!mIsLoaded)
			{
				LoadSimoutfit();
			}
			return gUtils.SimOutfitGetUniformComponents(mHandle);
		}

		public void BuildSimForTCC()
		{
			if (!mIsLoaded)
			{
				LoadSimoutfit();
			}
			gUtils.BuildSimForTCC(mHandle);
		}

		public static bool FreeUserOutfit(ResourceKey key)
		{
			if ((key.GroupId & kUserFlag) != 0)
			{
				return gUtils.SimOutfitFreeUserOutfit(key);
			}
			return false;
		}

		public ulong GetPartsAsFlags()
		{
			ulong num = 0uL;
			CASPart[] parts = Parts;
			CASPart[] array = parts;
			for (int i = 0; i < array.Length; i++)
			{
				CASPart cASPart = array[i];
				int bodyType = (int)cASPart.BodyType;
				ulong num2 = 1uL;
				num |= num2 << bodyType;
			}
			return num;
		}
	}
}
