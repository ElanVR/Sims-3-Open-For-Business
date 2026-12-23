using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace.CAS
{
	[ComVisible(false)]
	public sealed class CASUtils
	{
		public delegate void SwapReadyCallback();

		private delegate void NativeSwapReadyCallback(ulong objectId);

		private static Dictionary<ulong, SwapReadyCallback> sClothingSwapDelegates;

		private static NativeSwapReadyCallback sNativeSwapReadyCallback;

		private static ICASUtils gUtils;

		public static CASAGSAvailabilityFlags CASAGSAvailabilityFlagsFromCASAgeGenderFlags(CASAgeGenderFlags cagFlags)
		{
			CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.None;
			uint num = (uint)(cagFlags & CASAgeGenderFlags.GenderMask) / 4096u;
			CASAGSAvailabilityFlags cASAGSAvailabilityFlags2 = (CASAGSAvailabilityFlags)(num * 128);
			cASAGSAvailabilityFlags |= cASAGSAvailabilityFlags2;
			uint num2 = (uint)(cagFlags & CASAgeGenderFlags.HandednessMask) / 1048576u;
			CASAGSAvailabilityFlags cASAGSAvailabilityFlags3 = (CASAGSAvailabilityFlags)(num2 * 512);
			cASAGSAvailabilityFlags |= cASAGSAvailabilityFlags3;
			CASAgeGenderFlags cASAgeGenderFlags = cagFlags & CASAgeGenderFlags.AgeMask;
			switch (cagFlags & CASAgeGenderFlags.SpeciesMask)
			{
			case CASAgeGenderFlags.Horse:
				if (cASAgeGenderFlags == CASAgeGenderFlags.Child)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseChild;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Adult)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseAdult;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Elder)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseElder;
				}
				break;
			case CASAgeGenderFlags.Cat:
				if (cASAgeGenderFlags == CASAgeGenderFlags.Child)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatChild;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Adult)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatAdult;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Elder)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatElder;
				}
				break;
			case CASAgeGenderFlags.Dog:
				if (cASAgeGenderFlags == CASAgeGenderFlags.Child)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogChild;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Adult)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogAdult;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Elder)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogElder;
				}
				break;
			case CASAgeGenderFlags.LittleDog:
				if (cASAgeGenderFlags == CASAgeGenderFlags.Child)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogChild;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Adult)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogAdult;
				}
				if (cASAgeGenderFlags == CASAgeGenderFlags.Elder)
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogElder;
				}
				break;
			case CASAgeGenderFlags.Deer:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Deer;
				break;
			case CASAgeGenderFlags.Raccoon:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Raccoon;
				break;
			case CASAgeGenderFlags.LargeBird:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LargeBird;
				break;
			case CASAgeGenderFlags.SimWalkingDog:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.SimWalkingDog;
				break;
			case CASAgeGenderFlags.SimWalkingLittleDog:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.SimWalkingLittleDog;
				break;
			case CASAgeGenderFlags.SimLeadingHorse:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.SimLeadingHorse;
				break;
			case CASAgeGenderFlags.Paddleboat:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Paddleboat;
				break;
			case CASAgeGenderFlags.WaterScooter:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.WaterScooter;
				break;
			case CASAgeGenderFlags.Speedboat:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Speedboat;
				break;
			case CASAgeGenderFlags.Rowboat:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Rowboat;
				break;
			case CASAgeGenderFlags.HouseboatSmall:
				switch (cASAgeGenderFlags)
				{
				case CASAgeGenderFlags.Child:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Houseboat6x20;
					break;
				case CASAgeGenderFlags.Teen:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Houseboat6x20Curved;
					break;
				case CASAgeGenderFlags.Elder:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Houseboat8x18Curved;
					break;
				default:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HouseboatSmall;
					break;
				}
				break;
			case CASAgeGenderFlags.HouseboatMedium:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HouseboatMedium;
				break;
			case CASAgeGenderFlags.HouseboatLarge:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HouseboatLarge;
				break;
			case CASAgeGenderFlags.Sailboat:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Sailboat;
				break;
			case CASAgeGenderFlags.WindsurfBoard:
				switch (cASAgeGenderFlags)
				{
				case CASAgeGenderFlags.Child:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.WindsurfBoardChild;
					break;
				case CASAgeGenderFlags.Adult:
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.WindsurfBoatAdult;
					break;
				}
				break;
			case CASAgeGenderFlags.Shark:
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Shark;
				break;
			case CASAgeGenderFlags.Human:
			{
				uint num3 = (uint)cASAgeGenderFlags / 1u;
				CASAGSAvailabilityFlags cASAGSAvailabilityFlags4 = (CASAGSAvailabilityFlags)num3;
				cASAGSAvailabilityFlags |= cASAGSAvailabilityFlags4;
				break;
			}
			}
			return cASAGSAvailabilityFlags;
		}

		private static void OnNativeSwapReady(ulong objectId)
		{
			SwapReadyCallback value;
			if (sClothingSwapDelegates.TryGetValue(objectId, out value))
			{
				sClothingSwapDelegates.Remove(objectId);
				value();
			}
		}

		private static void RegisterCallback(ObjectGuid objectId, SwapReadyCallback finishedCallback)
		{
			if (!sClothingSwapDelegates.ContainsKey(objectId.Value))
			{
				sClothingSwapDelegates.Add(objectId.Value, finishedCallback);
			}
		}

		public static void ClearSwapReadyCallbacks()
		{
			sClothingSwapDelegates.Clear();
		}

		static CASUtils()
		{
			sClothingSwapDelegates = new Dictionary<ulong, SwapReadyCallback>();
			sNativeSwapReadyCallback = OnNativeSwapReady;
			gUtils = null;
			gUtils = (ICASUtils)AppDomain.CurrentDomain.GetData("CASUtils");
		}

		public static string PartDataGetName(ResourceKey partKey)
		{
			return gUtils.PartDataGetName(partKey);
		}

		public static uint PartDataNumPresets(ResourceKey partKey)
		{
			return gUtils.PartDataNumPresets(partKey);
		}

		public static string PartDataGetMedatorPreset(ResourceKey partKey)
		{
			ResourceKey resKey = new ResourceKey(partKey.InstanceId, 53690476u, partKey.GroupId);
			string text = Simulator.LoadXMLString(resKey);
			if (text == null || text == string.Empty)
			{
				return "";
			}
			return text;
		}

		public static string PartDataGetDefaultPreset(ResourceKey partKey)
		{
			if (PartDataNumPresets(partKey) != 0)
			{
				return PartDataGetPreset(partKey, 0u);
			}
			return PartDataGetMedatorPreset(partKey);
		}

		public static string PartDataGetPreset(ResourceKey partKey, uint index)
		{
			return gUtils.PartDataGetPreset(partKey, index);
		}

		public static uint PartDataGetPresetId(ResourceKey partKey, uint index)
		{
			return gUtils.PartDataGetPresetId(partKey, index);
		}

		public static bool PartDataIsUserPreset(ResourceKey partKey, uint presetId)
		{
			return gUtils.PartDataIsUserPreset(partKey, presetId);
		}

		public static uint PartDataAddDesignPreset(ResourceKey partKey, string preset)
		{
			return gUtils.PartDataAddDesignPreset(partKey, preset);
		}

		public static void PartDataRemoveDesignPreset(ResourceKey partKey, uint presetId)
		{
			gUtils.PartDataRemoveDesignPreset(partKey, presetId);
		}

		public static void SetModelInGameObject(uint modelHandle, ObjectGuid scriptHandle)
		{
			gUtils.CASUtilsSetModelInGameObject(modelHandle, scriptHandle);
		}

		public static void SetModelInGameObjectDelayed(uint modelHandle, ObjectGuid scriptHandle, SwapReadyCallback finishedCallback)
		{
			RegisterCallback(scriptHandle, finishedCallback);
			gUtils.CASUtilsSetModelInGameObjectDelayed(modelHandle, scriptHandle, sNativeSwapReadyCallback);
		}

		public static ResourceKey GetOutfitInGameObject(ObjectGuid scriptHandle)
		{
			return gUtils.CASUtilsGetOutfitInGameObject(scriptHandle);
		}

		public static void SetPieMenuHeadScale(float headScale)
		{
			gUtils.SetPieMenuHeadScale(headScale);
		}

		public static void SetOutfitInGameObject(ResourceKey resKey, ObjectGuid scriptHandle)
		{
			gUtils.CASUtilsSetOutfitInGameObject(resKey, scriptHandle);
		}

		public static void SetOutfitInGameObjectDelayed(ResourceKey resKey, ObjectGuid scriptHandle, SwapReadyCallback finishedCallback)
		{
			RegisterCallback(scriptHandle, finishedCallback);
			gUtils.CASUtilsSetOutfitInGameObjectDelayed(resKey, scriptHandle, sNativeSwapReadyCallback);
		}

		public static void CompleteDelayedModelSwap(ObjectGuid scriptHandle)
		{
			sClothingSwapDelegates.Remove(scriptHandle.Value);
			gUtils.CASUtilsCompleteDelayedModelSwap(scriptHandle);
		}

		public static void ResetTexture(ObjectGuid scriptHandle, bool bAllOfType)
		{
			gUtils.ResetTexture(scriptHandle, bAllOfType);
		}

		public static void AbortDelayedModelSwap(ObjectGuid scriptHandle)
		{
			sClothingSwapDelegates.Remove(scriptHandle.Value);
			gUtils.CASUtilsAbortDelayedModelSwap(scriptHandle);
		}

		public static void SetBodyShapeInGameObject(float fat, float fit, float thin, float pregnant, ObjectGuid scriptHandle)
		{
			Simulator.CheckYieldingContext();
			gUtils.CASUtilsSetBodyShapeInGameObject(fat, fit, thin, pregnant, scriptHandle);
		}

		public static void SimsVisibleInCAS(bool visible)
		{
			gUtils.SimsVisibleInCAS(visible);
		}

		public static void CASCamera(bool activate)
		{
			gUtils.CASCameraMode(activate);
		}

		public static float SetCameraPose(uint basePoseHash, uint closeUpPoseHash, float zoom, float zoomDelta, CASCameraLerp lerp)
		{
			return gUtils.SetCameraPose(basePoseHash, closeUpPoseHash, zoom, zoomDelta, lerp);
		}

		public static void SetCameraOffset(float x, float y, float z)
		{
			gUtils.SetCameraOffset(x, y, z);
		}

		public static SkinTonePreset GetSkinTonePreset(ResourceKey key)
		{
			return gUtils.GetSkinTonePreset(key);
		}

		public static string GetSkinToneRampName(ResourceKey key)
		{
			return key.ToString();
		}

		public static ResourceKey GetSkinToneRampKey(ResourceKey skintoneKey)
		{
			return gUtils.GetSkinToneRampKey(skintoneKey);
		}

		public static bool GetSkinColorDominant(ResourceKey key)
		{
			return gUtils.GetSkinColorDominant(key);
		}

		public static uint GetNumSkinColors(ResourceKey key, uint flags)
		{
			return gUtils.GetNumSkinColors(key, flags);
		}

		public static bool GetSkinColorGenetic(ResourceKey key, uint flags, uint index)
		{
			return gUtils.GetSkinColorGenetic(key, flags, index);
		}

		public static ResourceKey GetRigKeyForAgeGenderSpecies(CASAgeGenderFlags ageGenderSpecies)
		{
			return gUtils.GetRigKey((uint)ageGenderSpecies);
		}

		public static bool ApplyPresetToPart(SimBuilder builder, CASPart part, string designPreset)
		{
			return gUtils.ApplyPresetToPart(builder.SimBuilderHandle, part, designPreset);
		}

		public static string ReplaceHairColors(string designPreset, Color[] colors)
		{
			int num = ((colors != null) ? colors.Length : 0);
			if (num < 4)
			{
				return string.Empty;
			}
			uint[] array = new uint[colors.Length];
			for (int i = 0; i < num; i++)
			{
				array[i] = colors[i].ARGB;
			}
			return gUtils.ReplaceHairColors(designPreset, array);
		}

		public static string MergeTattooTemplates(string baseTattooPreset, string[] templatePresets)
		{
			return gUtils.MergeTattooTemplates(baseTattooPreset, templatePresets);
		}

		public static string ExtractTattooTemplate(string baseTattooPreset, string compositeTattooPreset, uint index)
		{
			return gUtils.ExtractTattooTemplate(baseTattooPreset, compositeTattooPreset, index);
		}

		public static bool CompareCompositeTattooPresets(string preset1, string preset2)
		{
			return gUtils.CompareCompositeTattooPresets(preset1, preset2);
		}

		public static int GetTattooTemplateIndex(string compositePreset, string templatePreset, bool matchColors)
		{
			return gUtils.GetTattooTemplateIndex(compositePreset, templatePreset, matchColors);
		}

		public static string InjectTattooColors(string preset, uint[] colors, uint colorIndex)
		{
			return gUtils.InjectTattooColors(preset, colors, colorIndex);
		}

		public static uint[] ExtractTattooColors(string preset, uint colorIndex)
		{
			return gUtils.ExtractTattooColors(preset, colorIndex);
		}

		public static uint[] ExtractEnabledLayerIndices(string preset)
		{
			return gUtils.ExtractEnabledLayerIndices(preset);
		}

		public static string InjectTattooOpacity(string preset, uint color)
		{
			return gUtils.InjectTattooOpacity(preset, color);
		}

		public static uint ExtractTattooOpacity(string preset)
		{
			return gUtils.ExtractTattooOpacity(preset);
		}

		public static string InjectTattooDimensions(string preset, float[] dimensions)
		{
			return gUtils.InjectTattooDimensions(preset, dimensions);
		}

		public static float[] ExtractTattooDimensions(string preset, bool getPrimary)
		{
			return gUtils.ExtractTattooDimensions(preset, getPrimary);
		}

		public static string InjectHairColors(SimBuilder builder, CASPart part, string designPreset, Color[] colors)
		{
			int num = ((colors != null) ? colors.Length : 0);
			if (num < 4)
			{
				return string.Empty;
			}
			uint[] array = new uint[colors.Length];
			for (int i = 0; i < num; i++)
			{
				array[i] = colors[i].ARGB;
			}
			return gUtils.InjectHairColors(builder.SimBuilderHandle, part, designPreset, array);
		}

		public static string InjectEyebrowColor(SimBuilder builder, CASPart part, string designPreset, Color color)
		{
			return gUtils.InjectEyebrowColor(builder.SimBuilderHandle, part, designPreset, color.ARGB);
		}

		public static CASPart GetCASPart(uint ageGenderSpecies, uint category, uint bodyType, bool randomize)
		{
			return gUtils.GetCASPart(ageGenderSpecies, category, bodyType, randomize);
		}

		public static Color[] ExtractHairColor(string designPreset)
		{
			uint[] array = gUtils.ExtractHairColor(designPreset);
			if (array == null)
			{
				return null;
			}
			int num = array.Length;
			Color[] array2 = new Color[num];
			int i = 0;
			for (int num2 = num; i < num2; i++)
			{
				array2[i] = new Color(array[i]);
			}
			return array2;
		}

		public static Color[] ExtractEyebrowColor(string designPreset)
		{
			uint[] array = gUtils.ExtractEyebrowColor(designPreset);
			if (array == null)
			{
				return null;
			}
			return new Color[1]
			{
				new Color(array[0])
			};
		}

		public static CASPart FindReplacementPartForCategory(ResourceKey nakedKey, uint ageGenderSpecies, uint category, uint bodyType)
		{
			return gUtils.FindReplacementPartForCategory(nakedKey, ageGenderSpecies, category, bodyType);
		}

		public static ResourceKey GetDefaultThumbnailCASPartKey(uint ageGenderFlags, uint category, uint bodyType)
		{
			return gUtils.GetDefaultThumbnailCASPartKey(ageGenderFlags, category, bodyType);
		}

		public static bool sSimOutfitUncache(ResourceKey outfitKey)
		{
			return gUtils.SimOutfitUncache(outfitKey);
		}

		public static void sSimOutfitAddRef(ResourceKey outfitKey)
		{
			gUtils.SimOutfitAddRef(outfitKey);
		}

		public static bool DesignPresetCompare(string designPreset1, string designPreset2)
		{
			return gUtils.DesignPresetCompare(designPreset1, designPreset2);
		}

		public static void BuildSimForTCC(uint handle)
		{
			gUtils.BuildSimForTCC(handle);
		}

		public static void GenerateLowResTexturesFromTCC()
		{
			gUtils.GenerateLowResTexturesFromTCC();
		}

		public static void SimServiceEnableTimeSlicing(bool bEnable)
		{
			gUtils.SimServiceEnableTimeSlicing(bEnable);
		}

		public static bool CalculateAgeGenderSpeciesFromAssetName(string assetName, out CASAgeGenderFlags age, out CASAgeGenderFlags gender, out CASAgeGenderFlags species, bool bDefaultToAll)
		{
			age = (bDefaultToAll ? CASAgeGenderFlags.AgeMask : CASAgeGenderFlags.None);
			gender = (bDefaultToAll ? CASAgeGenderFlags.GenderMask : CASAgeGenderFlags.None);
			species = (bDefaultToAll ? CASAgeGenderFlags.SpeciesMask : CASAgeGenderFlags.None);
			bool flag = true;
			if (assetName.Length >= 2)
			{
				switch (assetName[0])
				{
				case 'u':
					age = CASAgeGenderFlags.AgeMask;
					break;
				case 'b':
					age = CASAgeGenderFlags.Baby;
					break;
				case 'p':
					age = CASAgeGenderFlags.Toddler;
					break;
				case 'c':
					age = CASAgeGenderFlags.Child;
					break;
				case 't':
					age = CASAgeGenderFlags.Teen;
					break;
				case 'y':
					age = CASAgeGenderFlags.YoungAdult;
					break;
				case 'a':
					age = CASAgeGenderFlags.Adult;
					break;
				case 'e':
					age = CASAgeGenderFlags.Elder;
					break;
				default:
					flag = false;
					break;
				}
				if (flag || bDefaultToAll)
				{
					switch (assetName[1])
					{
					case '_':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Human;
						break;
					case 'u':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Human;
						break;
					case 'm':
						gender = CASAgeGenderFlags.Male;
						species = CASAgeGenderFlags.Human;
						break;
					case 'f':
						gender = CASAgeGenderFlags.Female;
						species = CASAgeGenderFlags.Human;
						break;
					case 'h':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Horse;
						break;
					case 'd':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Dog;
						break;
					case 'c':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Cat;
						break;
					case 'l':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.LittleDog;
						break;
					case 'b':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Deer;
						break;
					case 'r':
						gender = CASAgeGenderFlags.GenderMask;
						species = CASAgeGenderFlags.Raccoon;
						break;
					default:
						flag = false;
						break;
					}
				}
			}
			else
			{
				flag = false;
			}
			return flag;
		}
	}
}
