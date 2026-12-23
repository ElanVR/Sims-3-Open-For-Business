using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS.Locale;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.CAS
{
	public static class OutfitUtils
	{
		private class BlendSortOrderCompare : IComparer
		{
			public int Compare(object x, object y)
			{
				CompoundBlend compoundBlend = (CompoundBlend)x;
				CompoundBlend compoundBlend2 = (CompoundBlend)y;
				object obj = sBlendPresetsInfoList[compoundBlend.GetKey().InstanceId];
				object obj2 = sBlendPresetsInfoList[compoundBlend2.GetKey().InstanceId];
				float num = ((obj != null) ? ((float)obj) : 0f);
				float num2 = ((obj2 != null) ? ((float)obj2) : 0f);
				if (num > num2)
				{
					return -1;
				}
				if (num < num2)
				{
					return 1;
				}
				return 0;
			}
		}

		[Persistable(false)]
		private struct QueryKey
		{
			private CASAgeGenderFlags ageGenderSpecies;

			private BodyTypes type;

			private uint categories;

			public QueryKey(CASAgeGenderFlags a, BodyTypes b, uint c)
			{
				ageGenderSpecies = a;
				type = b;
				categories = c;
			}
		}

		public delegate bool GreyedOutOutfitCallback();

		private const int kIncrementalWidth = 50;

		public const uint kLayerMask = 16777215u;

		private const uint kGroupIdMask = 4278190080u;

		private static string sTeenHeightModiferName;

		public static ResourceKey sTeenHeightModifierKey;

		private static BodyTypes[] sExtractPatternsParts;

		private static List<string> sPatternNames;

		private static ArrayList sCompoundBlends;

		private static Hashtable sBlendPresetsInfoList;

		[Persistable(false)]
		private static Dictionary<QueryKey, List<CASPart>> sCachedParts;

		private static Hashtable sPreservedUniforms;

		private static readonly BodyTypes[] sBodyTypesThatCountAsHair;

		private static BodyTypes[] sRequiredDogCASParts;

		private static BodyTypes[] sRequiredCatCASParts;

		private static BodyTypes[] sRequiredHorseCASParts;

		private static BodyTypes[] sRequiredDeerCASParts;

		private static BodyTypes[] sRequiredRaccoonCASParts;

		private static ArrayList CompoundBlends
		{
			get
			{
				if (sCompoundBlends.Count == 0)
				{
					LoadBlendPresetsInfo();
					KeySearch keySearch = new KeySearch(85848797u);
					foreach (ResourceKey item in keySearch)
					{
						sCompoundBlends.Add(new CompoundBlend(item));
					}
					sCompoundBlends.Sort(new BlendSortOrderCompare());
				}
				return sCompoundBlends;
			}
		}

		public static List<string> PatternNames
		{
			get
			{
				if (sPatternNames.Count == 0)
				{
					ParsePatternComplates();
				}
				return sPatternNames;
			}
		}

		private static void LoadBlendPresetsInfo()
		{
			XmlDbData xmlDbData = XmlDbData.ReadData("BlendPresets");
			XmlDbTable xmlDbTable = xmlDbData.Tables["BlendPresets"];
			foreach (XmlDbRow row in xmlDbTable.Rows)
			{
				string str = row["BlendName"];
				float num = ParserFunctions.ParseFloat(row["SortOrder"], 0f);
				sBlendPresetsInfoList[ResourceUtils.HashString64(str)] = num;
			}
		}

		static OutfitUtils()
		{
			sTeenHeightModiferName = "bodyTeen";
			sTeenHeightModifierKey = new ResourceKey(ResourceUtils.HashString64(sTeenHeightModiferName), 56144010u, 0u);
			sExtractPatternsParts = new BodyTypes[5]
			{
				BodyTypes.Hair,
				BodyTypes.UpperBody,
				BodyTypes.LowerBody,
				BodyTypes.FullBody,
				BodyTypes.Shoes
			};
			sPatternNames = new List<string>();
			sCompoundBlends = new ArrayList();
			sBlendPresetsInfoList = new Hashtable();
			sCachedParts = new Dictionary<QueryKey, List<CASPart>>();
			sPreservedUniforms = new Hashtable();
			sBodyTypesThatCountAsHair = new BodyTypes[5]
			{
				BodyTypes.Hair,
				BodyTypes.PetMane,
				BodyTypes.PetTail,
				BodyTypes.PetHooves,
				BodyTypes.PetBeard
			};
			sRequiredDogCASParts = new BodyTypes[5]
			{
				BodyTypes.PetBody,
				BodyTypes.PetTail,
				BodyTypes.PetEars,
				BodyTypes.BasePeltLayer,
				BodyTypes.EyeColor
			};
			sRequiredCatCASParts = new BodyTypes[4]
			{
				BodyTypes.PetBody,
				BodyTypes.PetTail,
				BodyTypes.BasePeltLayer,
				BodyTypes.EyeColor
			};
			sRequiredHorseCASParts = new BodyTypes[7]
			{
				BodyTypes.PetBody,
				BodyTypes.PetTail,
				BodyTypes.PetMane,
				BodyTypes.BasePeltLayer,
				BodyTypes.EyeColor,
				BodyTypes.PetCollar,
				BodyTypes.PetSaddle
			};
			sRequiredDeerCASParts = new BodyTypes[1] { BodyTypes.PetBody };
			sRequiredRaccoonCASParts = new BodyTypes[2]
			{
				BodyTypes.PetBody,
				BodyTypes.PetTail
			};
			SimBuilder.PresetEntryFromPresetString += GetPresetEntryObjectFromPresetString;
			SimBuilder.PresetStringFromPresetEntry += GetPresetStringFromPresetEntryObject;
		}

		public static void ClearCachedParts()
		{
			sCachedParts.Clear();
		}

		public static void ClearPreservedUniforms()
		{
			sPreservedUniforms.Clear();
		}

		private static bool CASAGS_Subset(CASAgeGenderFlags flags1, CASAgeGenderFlags flags2)
		{
			if ((flags1 & CASAgeGenderFlags.SpeciesMask) == 0)
			{
				flags1 |= CASAgeGenderFlags.Human;
			}
			if ((flags2 & CASAgeGenderFlags.SpeciesMask) == 0)
			{
				flags2 |= CASAgeGenderFlags.Human;
			}
			if ((flags1 & flags2 & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.GenderMask)) == (flags2 & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.GenderMask)))
			{
				return (flags1 & CASAgeGenderFlags.SpeciesMask) == (flags2 & CASAgeGenderFlags.SpeciesMask);
			}
			return false;
		}

		private static CASPart[] GetCachedParts(CASAgeGenderFlags ageGenderSpecies, BodyTypes type, uint category)
		{
			QueryKey key = new QueryKey(ageGenderSpecies, type, category);
			List<CASPart> value;
			if (sCachedParts.TryGetValue(key, out value))
			{
				return value.ToArray();
			}
			value = new List<CASPart>();
			PartSearch partSearch = new PartSearch();
			foreach (CASPart item in partSearch)
			{
				if (CASAGS_Subset(item.AgeGenderSpecies, ageGenderSpecies) && item.BodyType == type && (item.CategoryFlags == uint.MaxValue || (item.CategoryFlags & (int)category) == (int)category))
				{
					value.Add(item);
				}
			}
			sCachedParts.Add(key, value);
			return value.ToArray();
		}

		public static CASPart[] GetCachedParts(CASAgeGenderFlags ageGenderSpecies, BodyTypes type, uint category, uint maxTimeSliceInMilliseconds)
		{
			QueryKey key = new QueryKey(ageGenderSpecies, type, category);
			List<CASPart> value;
			if (sCachedParts.TryGetValue(key, out value))
			{
				return value.ToArray();
			}
			value = new List<CASPart>();
			StopWatch stopWatch = StopWatch.Create(StopWatch.TickStyles.Milliseconds);
			stopWatch.Start();
			PartSearch partSearch = new PartSearch();
			CASAgeGenderFlags testSpecies = ageGenderSpecies & CASAgeGenderFlags.SpeciesMask;
			eCASPeltLayerRegionFlags eCASPeltLayerRegionFlags2 = (eCASPeltLayerRegionFlags)(category & 0x1E000000);
			foreach (CASPart item in partSearch)
			{
				if (type == BodyTypes.PeltLayer)
				{
					if (item.BodyType == type && (item.CategoryFlags & category) == category && IsCompatiblePeltLayerSpecies(item.Species, testSpecies) && (eCASPeltLayerRegionFlags2 == eCASPeltLayerRegionFlags.PeltRegionMask || item.PeltRegion == eCASPeltLayerRegionFlags2))
					{
						value.Add(item);
					}
				}
				else if (CASAGS_Subset(item.AgeGenderSpecies, ageGenderSpecies) && item.BodyType == type && (item.CategoryFlags & category) == category)
				{
					value.Add(item);
				}
				if (stopWatch.GetElapsedTime() > maxTimeSliceInMilliseconds)
				{
					Simulator.Sleep(0u);
					stopWatch.Restart();
				}
			}
			sCachedParts.Add(key, value);
			return value.ToArray();
		}

		private static bool IsCompatiblePeltLayerSpecies(CASAgeGenderFlags partSpecies, CASAgeGenderFlags testSpecies)
		{
			if (testSpecies == partSpecies)
			{
				return true;
			}
			switch (partSpecies)
			{
			case CASAgeGenderFlags.SpeciesMask:
				return true;
			case CASAgeGenderFlags.LittleDog:
				return testSpecies == CASAgeGenderFlags.Dog;
			case CASAgeGenderFlags.Dog:
				return testSpecies == CASAgeGenderFlags.LittleDog;
			default:
				return false;
			}
		}

		public static void ParsePatternComplates()
		{
			sPatternNames.Clear();
			ResourceKey key = new ResourceKey(ResourceUtils.HashString64("patternList"), 3571055589u, 0u);
			XmlDocument xmlDocument = Simulator.LoadFromResourceKey(key);
			if (xmlDocument == null)
			{
				return;
			}
			for (XmlNode xmlNode = xmlDocument.DocumentElement.FirstChild; xmlNode != null; xmlNode = xmlNode.NextSibling)
			{
				if (xmlNode.Name == "category" && xmlNode.Attributes["name"].Value != "Old")
				{
					for (XmlNode xmlNode2 = xmlNode.FirstChild; xmlNode2 != null; xmlNode2 = xmlNode2.NextSibling)
					{
						if (xmlNode2.Name == "pattern")
						{
							new Complate();
							sPatternNames.Add(xmlNode2.Attributes["name"].Value);
						}
					}
				}
			}
		}

		public static string GetAgePrefix(CASAgeGenderFlags ageFlags, bool ignoreYoungAdult)
		{
			string agePrefix = GetAgePrefix(ageFlags);
			if (ignoreYoungAdult && agePrefix == "y")
			{
				return "a";
			}
			return agePrefix;
		}

		public static string GetAgePrefix(CASAgeGenderFlags ageFlags)
		{
			switch (ageFlags)
			{
			case CASAgeGenderFlags.Baby:
				return "b";
			case CASAgeGenderFlags.Toddler:
				return "p";
			case CASAgeGenderFlags.Child:
				return "c";
			case CASAgeGenderFlags.Teen:
				return "t";
			case CASAgeGenderFlags.YoungAdult:
				return "y";
			case CASAgeGenderFlags.Adult:
				return "a";
			case CASAgeGenderFlags.Elder:
				return "e";
			default:
				if ((ageFlags & CASAgeGenderFlags.Adult) != 0)
				{
					return "a";
				}
				if ((ageFlags & CASAgeGenderFlags.Baby) != 0)
				{
					return "b";
				}
				if ((ageFlags & CASAgeGenderFlags.Toddler) != 0)
				{
					return "p";
				}
				if ((ageFlags & CASAgeGenderFlags.Child) != 0)
				{
					return "c";
				}
				if ((ageFlags & CASAgeGenderFlags.Teen) != 0)
				{
					return "t";
				}
				if ((ageFlags & CASAgeGenderFlags.YoungAdult) != 0)
				{
					return "y";
				}
				if ((ageFlags & CASAgeGenderFlags.Elder) != 0)
				{
					return "e";
				}
				return "a";
			}
		}

		public static string GetAgePrefixAdultAgesMerged(CASAgeGenderFlags ageFlags)
		{
			switch (ageFlags)
			{
			case CASAgeGenderFlags.Baby:
				return "b";
			case CASAgeGenderFlags.Toddler:
				return "p";
			case CASAgeGenderFlags.Child:
				return "c";
			case CASAgeGenderFlags.Teen:
			case CASAgeGenderFlags.YoungAdult:
			case CASAgeGenderFlags.Adult:
			case CASAgeGenderFlags.Elder:
				return "a";
			default:
				if ((ageFlags & CASAgeGenderFlags.Adult) != 0)
				{
					return "a";
				}
				if ((ageFlags & CASAgeGenderFlags.Baby) != 0)
				{
					return "b";
				}
				if ((ageFlags & CASAgeGenderFlags.Toddler) != 0)
				{
					return "p";
				}
				if ((ageFlags & CASAgeGenderFlags.Child) != 0)
				{
					return "c";
				}
				if ((ageFlags & CASAgeGenderFlags.Teen) != 0)
				{
					return "a";
				}
				if ((ageFlags & CASAgeGenderFlags.YoungAdult) != 0)
				{
					return "a";
				}
				if ((ageFlags & CASAgeGenderFlags.Elder) != 0)
				{
					return "a";
				}
				return "a";
			}
		}

		public static string GetGenderPrefix(CASAgeGenderFlags genderFlags)
		{
			if (genderFlags != CASAgeGenderFlags.Female)
			{
				return "m";
			}
			return "f";
		}

		public static string GetSingedOutfit(Sim sim)
		{
			string empty = string.Empty;
			switch (sim.SimDescription.Age)
			{
			case CASAgeGenderFlags.Child:
				empty += "C";
				break;
			case CASAgeGenderFlags.Teen:
				empty += "T";
				break;
			case CASAgeGenderFlags.YoungAdult:
				empty += "Y";
				break;
			case CASAgeGenderFlags.Adult:
				empty += "A";
				break;
			case CASAgeGenderFlags.Elder:
				empty += "E";
				break;
			default:
				return null;
			}
			if (sim.IsFemale)
			{
				return empty + "fSinged";
			}
			return empty + "mSinged";
		}

		public static string ComposeNewOccultOutfitName(string baseKey, CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags)
		{
			string format = "{0}{1}OccultOutfit_" + baseKey + "_{2}";
			return string.Format(format, GetAgePrefix(ageFlags, true), GetGenderPrefix(genderFlags), RandomUtil.GetInt(2) + 1);
		}

		public static SimOutfit GetNewOccultOutfitByAgeAndGender(string occultName, CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags, ProductVersion version)
		{
			string name = ComposeNewOccultOutfitName(occultName, ageFlags, genderFlags);
			ResourceKey resourceKey = ResourceKey.CreateOutfitKeyFromProductVersion(name, version);
			SimOutfit simOutfit = null;
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				simOutfit = new SimOutfit(resourceKey);
				if (simOutfit != null)
				{
					bool isValid = simOutfit.IsValid;
				}
			}
			return simOutfit;
		}

		public static SimOutfit GetGenieOutfitByAgeAndGender(string occultName, CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags)
		{
			string format = "{0}{1}" + occultName + "{2}";
			string name = string.Format(format, GetAgePrefix(ageFlags, true), GetGenderPrefix(genderFlags), RandomUtil.GetInt(4) + 1);
			ResourceKey resourceKey = ResourceKey.CreateOutfitKeyFromProductVersion(name, ProductVersion.EP6);
			SimOutfit simOutfit = null;
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				simOutfit = new SimOutfit(resourceKey);
				if (simOutfit != null)
				{
					bool isValid = simOutfit.IsValid;
				}
			}
			return simOutfit;
		}

		public static SimOutfit GetRandomRobotOutfitByAgeAndGender(CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags)
		{
			RobotForms form = ((!RandomUtil.CoinFlip()) ? RobotForms.Hovering : RobotForms.Humanoid);
			string robotRandomOutfitName = OccultRobot.GetRobotRandomOutfitName(ageFlags, genderFlags, form);
			ResourceKey resourceKey = ResourceKey.CreateOutfitKeyFromProductVersion(robotRandomOutfitName, ProductVersion.EP11);
			SimOutfit simOutfit = null;
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				simOutfit = new SimOutfit(resourceKey);
				if (simOutfit != null)
				{
					bool isValid = simOutfit.IsValid;
				}
			}
			return simOutfit;
		}

		public static string ComposeOldOccultOutfitName(string baseKey, CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags)
		{
			string format = "{0}{1}" + baseKey;
			return string.Format(format, GetAgePrefix(ageFlags, true), GetGenderPrefix(genderFlags), RandomUtil.GetInt(2) + 1);
		}

		public static SimOutfit GetOldOccultOutfitByAgeAndGender(string occultName, CASAgeGenderFlags ageFlags, CASAgeGenderFlags genderFlags, ProductVersion version)
		{
			string name = ComposeOldOccultOutfitName(occultName, ageFlags, genderFlags);
			ResourceKey resourceKey = ResourceKey.CreateOutfitKeyFromProductVersion(name, version);
			SimOutfit simOutfit = null;
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				simOutfit = new SimOutfit(resourceKey);
				if (simOutfit != null)
				{
					bool isValid = simOutfit.IsValid;
				}
			}
			return simOutfit;
		}

		public static void PreserveUniform(SimBuilder simBuilder, ulong components, OutfitCategories category, CASAgeGenderFlags gender, CASAgeGenderFlags age, CASAgeGenderFlags species)
		{
			if (species == CASAgeGenderFlags.Human)
			{
				uint num = ((uint)category << 16) | (uint)gender | (uint)age | (uint)species;
				if (sPreservedUniforms[num] != null)
				{
					CASUtils.sSimOutfitUncache((ResourceKey)sPreservedUniforms[num]);
				}
				sPreservedUniforms[num] = simBuilder.CacheOutfit("PreserveUniform", components, false);
			}
		}

		public static bool ApplyPreservedUniformSpecific(SimBuilder simBuilder, SimDescriptionCore simDescCore, OutfitCategories category, CASAgeGenderFlags gender, CASAgeGenderFlags age, CASAgeGenderFlags species)
		{
			uint num = ((uint)category << 16) | (uint)gender | (uint)age | (uint)species;
			if (sPreservedUniforms[num] != null)
			{
				SimOutfit simOutfit = new SimOutfit((ResourceKey)sPreservedUniforms[num]);
				if (simOutfit.GetComponents() == ulong.MaxValue)
				{
					ClearPreservedUniforms();
					simBuilder.Clear(false);
				}
				SetOutfit(simBuilder, simOutfit, simDescCore);
				return true;
			}
			return false;
		}

		public static bool ApplyPreservedUniform(SimBuilder simBuilder, SimDescriptionCore simDescCore, OutfitCategories category, CASAgeGenderFlags gender, CASAgeGenderFlags age, CASAgeGenderFlags species)
		{
			CASAgeGenderFlags[] array = new CASAgeGenderFlags[3]
			{
				CASAgeGenderFlags.YoungAdult,
				CASAgeGenderFlags.Adult,
				CASAgeGenderFlags.Elder
			};
			CASAgeGenderFlags[] array2 = new CASAgeGenderFlags[3]
			{
				CASAgeGenderFlags.Adult,
				CASAgeGenderFlags.YoungAdult,
				CASAgeGenderFlags.Elder
			};
			CASAgeGenderFlags[] array3 = new CASAgeGenderFlags[3]
			{
				CASAgeGenderFlags.Elder,
				CASAgeGenderFlags.Adult,
				CASAgeGenderFlags.YoungAdult
			};
			uint num = 112u;
			if (((uint)age & num) == 0)
			{
				return ApplyPreservedUniformSpecific(simBuilder, simDescCore, category, gender, age, species);
			}
			CASAgeGenderFlags[] array4;
			switch (age)
			{
			case CASAgeGenderFlags.YoungAdult:
				array4 = array;
				break;
			case CASAgeGenderFlags.Adult:
				array4 = array2;
				break;
			default:
				array4 = array3;
				break;
			}
			CASAgeGenderFlags[] array5 = array4;
			foreach (CASAgeGenderFlags age2 in array5)
			{
				if (ApplyPreservedUniformSpecific(simBuilder, simDescCore, category, gender, age2, species))
				{
					return true;
				}
			}
			return false;
		}

		public static ResourceKey GetNakedKey(CASPart part)
		{
			if (part.NakedKey == ResourceKey.kInvalidResourceKey)
			{
				return part.Key;
			}
			return part.NakedKey;
		}

		public static ResourceKey ApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescription simDesc, string uniformLogName)
		{
			return ApplyUniformToOutfit(source, uniform, simDesc, ulong.MaxValue, uniformLogName, null);
		}

		public static ResourceKey ApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescription simDesc, string uniformLogName, SimBuilder builder)
		{
			return ApplyUniformToOutfit(source, uniform, simDesc, ulong.MaxValue, uniformLogName, builder);
		}

		public static ResourceKey ApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescription simDesc, ulong uniformComponentMask, string uniformLogName, SimBuilder builder)
		{
			if (!uniform.IsValid || (simDesc != null && simDesc.OccultManager.DisallowClothesChange()))
			{
				return source.Key;
			}
			if (builder == null)
			{
				builder = new SimBuilder();
			}
			builder.UseCompression = true;
			SetOutfit(builder, source, null);
			SetOutfit(builder, uniform, simDesc, uniformComponentMask);
			string text = ((simDesc != null) ? simDesc.FullName : "");
			return builder.CacheOutfit("ApplyUniformToOutfit_" + uniformLogName + "_" + text);
		}

		public static bool TryApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescription simDescription, string uniformLogName, out SimOutfit resultOutfit)
		{
			return TryApplyUniformToOutfit(source, uniform, simDescription, uniformLogName, out resultOutfit, null);
		}

		public static bool TryApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescription simDescription, string uniformLogName, out SimOutfit resultOutfit, SimBuilder builder)
		{
			if (simDescription == null || !simDescription.OccultManager.DisallowClothesChange())
			{
				ResourceKey key = ApplyUniformToOutfit(source, uniform, simDescription, uniformLogName);
				return TryGenerateSimOutfit(key, out resultOutfit);
			}
			resultOutfit = null;
			return false;
		}

		public static ResourceKey ApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescriptionCore simDesc, string uniformLogName, SimBuilder builder)
		{
			return ApplyUniformToOutfit(source, uniform, simDesc, ulong.MaxValue, uniformLogName, builder);
		}

		public static ResourceKey ApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescriptionCore simDesc, ulong uniformComponentMask, string uniformLogName, SimBuilder builder)
		{
			if (!uniform.IsValid)
			{
				return source.Key;
			}
			if (builder == null)
			{
				builder = new SimBuilder();
			}
			builder.UseCompression = true;
			SetOutfit(builder, source, null);
			SetOutfit(builder, uniform, simDesc, uniformComponentMask);
			return builder.CacheOutfit("ApplyUniformToOutfit_" + uniformLogName + "_" + simDesc.FullName);
		}

		public static bool TryApplyUniformToOutfit(SimOutfit source, SimOutfit uniform, SimDescriptionCore simDescription, string uniformLogName, out SimOutfit resultOutfit, SimBuilder builder)
		{
			ResourceKey key = ApplyUniformToOutfit(source, uniform, simDescription, uniformLogName, builder);
			return TryGenerateSimOutfit(key, out resultOutfit);
		}

		public static bool TryGenerateSimOutfit(ResourceKey key, out SimOutfit outfit)
		{
			outfit = new SimOutfit(key);
			return outfit.IsValid;
		}

		public static bool TryGenerateSimOutfit(string outfitName, ProductVersion productVersion, out SimOutfit outfit)
		{
			outfit = null;
			uint num = ResourceUtils.ProductVersionToGroupId(productVersion);
			ResourceKey key = ResourceKey.CreateOutfitKey(outfitName, num);
			return TryGenerateSimOutfit(key, out outfit);
		}

		public static ResourceKey GenerateSimOutfitKey(string outfitName, ProductVersion productVersion)
		{
			uint num = ResourceUtils.ProductVersionToGroupId(productVersion);
			return ResourceKey.CreateOutfitKey(outfitName, num);
		}

		public static SimOutfit CreateOutfitForSim(SimDescription sim, ResourceKey key, OutfitCategories category, OutfitCategories outfitToApplyUniformTo, bool addOutfit)
		{
			SimOutfit outfit = sim.GetOutfit(outfitToApplyUniformTo, 0);
			if (outfit == null)
			{
				outfit = sim.GetOutfit(OutfitCategories.Everyday, 0);
			}
			SimOutfit simOutfit = new SimOutfit(key);
			SimOutfit resultOutfit;
			if (simOutfit.IsValid && TryApplyUniformToOutfit(outfit, simOutfit, sim, "CreateOutfitForSim", out resultOutfit))
			{
				if (addOutfit)
				{
					sim.AddOutfit(resultOutfit, category, false);
				}
				return resultOutfit;
			}
			return null;
		}

		public static SimOutfit CreateOutfitForSim(SimDescription sim, ResourceKey key, OutfitCategories category, bool addOutfit)
		{
			return CreateOutfitForSim(sim, key, category, OutfitCategories.Everyday, addOutfit);
		}

		public static void ValidateParsedSimUniforms()
		{
		}

		public static Dictionary<BodyTypes, ColorInfo> ExtractPatterns(SimOutfit outfit)
		{
			Dictionary<BodyTypes, ColorInfo> dictionary = new Dictionary<BodyTypes, ColorInfo>();
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				BodyTypes bodyType = cASPart.BodyType;
				if (dictionary.ContainsKey(bodyType) || Array.IndexOf(sExtractPatternsParts, bodyType) == -1)
				{
					continue;
				}
				Dictionary<string, Complate> dictionary2 = new Dictionary<string, Complate>();
				string text = outfit.GetPartPreset(cASPart.Key);
				if (text == null || text == string.Empty)
				{
					text = CASUtils.PartDataGetMedatorPreset(cASPart.Key);
					if (text == null || text == string.Empty)
					{
						continue;
					}
				}
				string text2 = Complate.ProcessPreset(text, dictionary2);
				if (text2 != null && !(text2 == string.Empty))
				{
					ColorInfo colorInfo = ColorInfo.ExtractColorInfo(dictionary2);
					if (colorInfo != null && colorInfo.Fabrics.Length != 0)
					{
						dictionary[bodyType] = colorInfo;
					}
				}
			}
			return dictionary;
		}

		public static ColorInfo ExtractPatterns(SimOutfit outfit, ResourceKey partKey)
		{
			Dictionary<string, Complate> dictionary = new Dictionary<string, Complate>();
			string text = outfit.GetPartPreset(partKey);
			if (text == null || text == string.Empty)
			{
				text = CASUtils.PartDataGetMedatorPreset(partKey);
				if (text == null || text == string.Empty)
				{
					return null;
				}
			}
			string text2 = Complate.ProcessPreset(text, dictionary);
			if (text2 == null || text2 == string.Empty)
			{
				return null;
			}
			ColorInfo colorInfo = ColorInfo.ExtractColorInfo(dictionary);
			if (colorInfo == null || colorInfo.Fabrics.Length == 0)
			{
				return null;
			}
			return colorInfo;
		}

		public static SimOutfit GetCurrentOutfit(SimBuilder builder)
		{
			ResourceKey key = builder.CacheOutfit("SimBuilder_GetCurrentOutfit");
			SimOutfit simOutfit = new SimOutfit(key);
			simOutfit.Uncache();
			return simOutfit;
		}

		public static bool PartMatchesSim(SimBuilder builder, uint categories, CASPart part)
		{
			return PartMatchesSim(builder, categories, part, true);
		}

		private static bool PartMatchesSpecies(CASAgeGenderFlags builderSpecies, CASAgeGenderFlags partSpecies)
		{
			if (builderSpecies == partSpecies)
			{
				return true;
			}
			if (builderSpecies == CASAgeGenderFlags.Raccoon && partSpecies == CASAgeGenderFlags.Cat)
			{
				return true;
			}
			return false;
		}

		public static bool PartMatchesSim(SimBuilder builder, uint categories, CASPart part, bool inclusive)
		{
			CASAgeGenderFlags species = part.Species;
			CASAgeGenderFlags species2 = builder.Species;
			if (builder.Age != (part.AgeGenderSpecies & builder.Age))
			{
				return false;
			}
			if (builder.Gender != (part.AgeGenderSpecies & builder.Gender))
			{
				return false;
			}
			if (part.BodyType == BodyTypes.BasePeltLayer && (species == CASAgeGenderFlags.LittleDog || species == CASAgeGenderFlags.Dog) && (species2 == CASAgeGenderFlags.Dog || species2 == CASAgeGenderFlags.LittleDog))
			{
				return true;
			}
			uint num = 262144u;
			if ((categories & num) != 0 && (categories & 2) == 0 && (part.CategoryFlags & 0xFFFFF) != num)
			{
				switch (part.BodyType)
				{
				default:
					if (!inclusive)
					{
						categories &= ~num;
					}
					categories |= 2;
					break;
				case BodyTypes.FullBody:
				case BodyTypes.UpperBody:
				case BodyTypes.LowerBody:
				case BodyTypes.Shoes:
					break;
				}
			}
			if (part.BodyType == BodyTypes.PeltLayer)
			{
				if (species2 == CASAgeGenderFlags.Human)
				{
					return false;
				}
				if (part.PeltRegion != eCASPeltLayerRegionFlags.PeltRegionNone && species2 != species)
				{
					switch (species2)
					{
					case CASAgeGenderFlags.Dog:
					case CASAgeGenderFlags.LittleDog:
						if (species != CASAgeGenderFlags.LittleDog && species != CASAgeGenderFlags.Dog)
						{
							return false;
						}
						break;
					case CASAgeGenderFlags.Raccoon:
						if (species != CASAgeGenderFlags.Cat)
						{
							return false;
						}
						break;
					default:
						return false;
					}
				}
			}
			else if (!PartMatchesSpecies(species2, species))
			{
				return false;
			}
			if (inclusive)
			{
				if ((part.CategoryFlags & categories) == 0)
				{
					return false;
				}
			}
			else if ((part.CategoryFlags & categories) != categories)
			{
				return false;
			}
			return true;
		}

		public static void SetPartCompositor(SimBuilder builder, CASPart part, CASPartFlags partFlags, bool isSpecular, string varName, byte[] data)
		{
			builder.SetPartCompositor(part, partFlags, isSpecular, varName, data);
		}

		public static void BuildPartCompositors(SimBuilder builder, CASPart part, Complate objectComplate)
		{
			objectComplate.Process();
			Hashtable hashtable = objectComplate.CreateTextureCompositors(0u);
			foreach (DictionaryEntry item in hashtable)
			{
				string text = (item.Key as string).ToLower();
				if (text.Contains("diffuse"))
				{
					TextureCompositor textureCompositor = item.Value as TextureCompositor;
					byte[] data = textureCompositor.ExportData(null, null, null);
					SetPartCompositor(builder, part, textureCompositor.PartType, false, text, data);
				}
				else if (text.Contains("specular"))
				{
					TextureCompositor textureCompositor2 = item.Value as TextureCompositor;
					byte[] data2 = textureCompositor2.ExportData(null, null, null);
					SetPartCompositor(builder, part, textureCompositor2.PartType, true, text, data2);
				}
			}
		}

		public static ResourceKey GetPatternKey(SimBuilder builder, CASPart part, string varName)
		{
			return builder.GetPatternKey(part, varName);
		}

		public static void RegisterPatternKeys(SimBuilder builder, CASPart part, Complate topComplate)
		{
			Complate.TexturePart[] parts = topComplate.Parts;
			foreach (Complate.TexturePart texturePart in parts)
			{
				Complate.TextureDestination[] destinations = texturePart.Destinations;
				foreach (Complate.TextureDestination textureDestination in destinations)
				{
					Complate.TextureStep[] steps = textureDestination.Steps;
					foreach (Complate.TextureStep textureStep in steps)
					{
						if (textureStep[Complate.kTypeAttribute] == "DrawFabric")
						{
							string text = textureStep["pattern"];
							if (text.StartsWith("($daeFileName)"))
							{
								text = text.Remove(0, 14);
							}
							textureStep["patternkey"] = GetPatternKey(builder, part, text).ToString();
						}
					}
				}
			}
		}

		public static void ApplyComplateToPart(SimBuilder builder, CASPart part, Complate topComplate, Dictionary<string, Complate> complateLookup)
		{
			ApplyComplateToPart(builder, part, topComplate, complateLookup, string.Empty);
		}

		public static void ApplyComplateToPart(SimBuilder builder, CASPart part, Complate topComplate, Dictionary<string, Complate> complateLookup, string preset)
		{
			RegisterPatternKeys(builder, part, topComplate);
			Complate.Variable[] variables = topComplate.Variables;
			foreach (Complate.Variable variable in variables)
			{
				if (!(variable.Type == Complate.Variable.Types.Pattern) || !complateLookup.ContainsKey(variable.Name))
				{
					continue;
				}
				Complate complate = complateLookup[variable.Name];
				if (complate != null)
				{
					complate.Process();
					TextureCompositor textureCompositor = complate.CreateTextureCompositor(null, null, 0u);
					if (textureCompositor != null)
					{
						byte[] data = textureCompositor.ExportData(null, null, null);
						SetPartCompositor(builder, part, CASPartFlags.None, false, variable.Name, data);
					}
				}
			}
			BuildPartCompositors(builder, part, topComplate);
			builder.SetPartPreset(part.Key, new KeyValuePair<string, Dictionary<string, Complate>>(topComplate.Name, CloneComplateLookup(complateLookup)), preset);
		}

		public static string GetPresetStringFromPresetEntry(KeyValuePair<string, Dictionary<string, Complate>> presetEntry)
		{
			Complate value = null;
			if (presetEntry.Value == null || !presetEntry.Value.TryGetValue(presetEntry.Key, out value))
			{
				return "";
			}
			XmlDocument xmlDocument = new XmlDocument();
			xmlDocument.LoadXml("<preset />");
			value.AddToPreset(xmlDocument, presetEntry.Value);
			Complate.ConvertPresetToResourceKeys(xmlDocument, null);
			return xmlDocument.OuterXml;
		}

		public static KeyValuePair<string, Dictionary<string, Complate>> GetPresetEntryFromPresetString(string preset)
		{
			if (preset == null || preset.Equals(""))
			{
				return new KeyValuePair<string, Dictionary<string, Complate>>("", null);
			}
			Dictionary<string, Complate> dictionary = new Dictionary<string, Complate>();
			XmlDocument xmlDocument = new XmlDocument();
			xmlDocument.LoadXml(preset);
			string key = Complate.ProcessPreset(xmlDocument, dictionary);
			return new KeyValuePair<string, Dictionary<string, Complate>>(key, dictionary);
		}

		public static object GetPresetEntryObjectFromPresetString(string preset)
		{
			return GetPresetEntryFromPresetString(preset);
		}

		public static string GetPresetStringFromPresetEntryObject(object presetEntryObject)
		{
			return GetPresetStringFromPresetEntry((KeyValuePair<string, Dictionary<string, Complate>>)presetEntryObject);
		}

		public static void ApplyPresetEntryToPart(SimBuilder builder, CASPart part, KeyValuePair<string, Dictionary<string, Complate>> preset)
		{
			string key = preset.Key;
			Complate value;
			if (preset.Value.TryGetValue(key, out value))
			{
				ApplyComplateToPart(builder, part, value, preset.Value);
			}
		}

		public static void ApplyPresetStringToPart(SimBuilder builder, CASPart part, string preset)
		{
			if (preset != null && preset.Length != 0 && CASUtils.ApplyPresetToPart(builder, part, preset))
			{
				builder.SetPartPreset(part.Key, null, preset);
			}
		}

		public static bool AddPartAndPreset(SimBuilder builder, CASPart part, bool randomizePreset)
		{
			if (!builder.AddPart(part))
			{
				return false;
			}
			uint num = CASUtils.PartDataNumPresets(part.Key);
			if (num != 0)
			{
				uint index = (randomizePreset ? ((uint)RandomUtil.GetInt((int)(num - 1))) : 0u);
				ApplyPresetStringToPart(builder, part, CASUtils.PartDataGetPreset(part.Key, index));
				return true;
			}
			return false;
		}

		public static bool AddPartAndPreset(SimBuilder builder, CASPart part, uint presetIndex)
		{
			if (!builder.AddPart(part))
			{
				return false;
			}
			if (presetIndex >= CASUtils.PartDataNumPresets(part.Key))
			{
				return false;
			}
			string preset = CASUtils.PartDataGetPreset(part.Key, presetIndex);
			ApplyPresetStringToPart(builder, part, preset);
			return true;
		}

		public static Dictionary<string, Complate> CloneComplateLookup(Dictionary<string, Complate> lookup)
		{
			Dictionary<string, Complate> dictionary = new Dictionary<string, Complate>();
			foreach (KeyValuePair<string, Complate> item in lookup)
			{
				dictionary.Add(item.Key.Clone() as string, item.Value.Clone() as Complate);
			}
			return dictionary;
		}

		private static bool AppliesToBodyType(ulong uniformComponents, BodyTypes bodyType)
		{
			return 0 != (uniformComponents & (ulong)(1L << (int)bodyType));
		}

		public static Vector3 GetRandomColor()
		{
			float x = RandomUtil.GetFloat(0.5f) + 0.25f;
			float y = RandomUtil.GetFloat(0.5f) + 0.25f;
			float z = RandomUtil.GetFloat(0.5f) + 0.25f;
			return new Vector3(x, y, z);
		}

		public static string VectorToColorVarValue(Vector3 color)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(color.x);
			stringBuilder.Append(",");
			stringBuilder.Append(color.y);
			stringBuilder.Append(",");
			stringBuilder.Append(color.z);
			stringBuilder.Append(",1.0");
			return stringBuilder.ToString();
		}

		public static Vector3[] RandomizeColors()
		{
			Vector3[] array = new Vector3[5];
			float hue = (float)RandomGen.NextDouble();
			float lightness = (float)RandomGen.NextDouble();
			float saturation = 0.25f + RandomUtil.GetFloat(0.25f);
			Vector2[] dirs = null;
			return ColorWheelSelector.GetAnalogousColors(hue, saturation, lightness, ref dirs);
		}

		public static Complate GetComplateByName(string patternName)
		{
			Complate complate = new Complate();
			XmlDocument xmlDocument = Simulator.LoadXML(patternName);
			if (xmlDocument == null)
			{
				return complate;
			}
			complate["assetRoot"] = "X:";
			complate.Parse(xmlDocument);
			complate.Process();
			return complate;
		}

		public static KeyValuePair<string, Dictionary<string, Complate>> GetRandomDesign(SimBuilder builder, CASPart part)
		{
			Complate complate = null;
			KeyValuePair<string, Dictionary<string, Complate>> result = (KeyValuePair<string, Dictionary<string, Complate>>)builder.GetDesignPresetEntry(part);
			Complate value;
			if (!result.Value.TryGetValue(result.Key, out value))
			{
				return result;
			}
			RegisterPatternKeys(builder, part, value);
			Vector3[] array = RandomizeColors();
			int num = 0;
			Complate.Variable[] variables = value.Variables;
			foreach (Complate.Variable variable in variables)
			{
				if (variable.Type == Complate.Variable.Types.Color)
				{
					variable.Value = VectorToColorVarValue(array[num++]);
				}
				if (variable.Type == Complate.Variable.Types.Float)
				{
					variable.Value = RandomGen.NextDouble().ToString();
				}
				else
				{
					if (!(variable.Type == Complate.Variable.Types.Pattern))
					{
						continue;
					}
					string text = variable[Complate.kEnabledAttribute];
					if (text != string.Empty)
					{
						text = value[text];
						bool result2 = false;
						if (!bool.TryParse(text, out result2) || !result2)
						{
							continue;
						}
					}
					bool result3 = false;
					string text2 = variable[Complate.kLinkedAttribute];
					if (text2 != string.Empty)
					{
						text2 = value[text2];
						bool.TryParse(text2, out result3);
					}
					Complate complate2;
					if (result3 && complate != null)
					{
						complate2 = complate.Clone() as Complate;
					}
					else if (variable.Name == "Logo")
					{
						complate2 = result.Value[variable.Name];
						complate2.Process();
					}
					else
					{
						Vector3[] array2 = RandomizeColors();
						int num2 = 0;
						complate2 = GetComplateByName(PatternNames[RandomUtil.GetInt(PatternNames.Count - 1)]);
						variable.Value = complate2.Name;
						Complate.Variable[] variables2 = complate2.Variables;
						foreach (Complate.Variable variable2 in variables2)
						{
							if (variable2.Type == Complate.Variable.Types.Color)
							{
								variable2.Value = VectorToColorVarValue(array2[num2++]);
							}
						}
						if (result3)
						{
							complate = complate2;
						}
					}
					result.Value[variable.Name] = complate2;
					if (result3 && complate == null)
					{
						complate = complate2;
					}
					complate2.Process();
				}
			}
			value.Process();
			return result;
		}

		public static void SetOutfit(SimBuilder builder, SimOutfit outfit, SimDescriptionCore simDesc)
		{
			SetOutfit(builder, outfit, simDesc, ulong.MaxValue, true);
		}

		public static void SetOutfit(SimBuilder builder, SimOutfit outfit, SimDescriptionCore simDesc, bool allowYield)
		{
			SetOutfit(builder, outfit, simDesc, ulong.MaxValue, allowYield);
		}

		public static void SetOutfit(SimBuilder builder, SimOutfit outfit, SimDescriptionCore simDesc, ulong uniformComponentMask)
		{
			SetOutfit(builder, outfit, simDesc, uniformComponentMask, true);
		}

		public static void SetOutfit(SimBuilder builder, SimOutfit outfit, SimDescriptionCore simDesc, ulong uniformComponentMask, bool allowYield)
		{
			ulong num = outfit.GetComponents() & uniformComponentMask;
			bool flag = false;
			bool flag2 = Simulator.CheckYieldingContext(false) && allowYield;
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart part = parts[i];
				if (!AppliesToBodyType(num, part.BodyType))
				{
					continue;
				}
				if (num != ulong.MaxValue)
				{
					if (!CASLogic.BodyTypeCanHaveMultiples(part.BodyType))
					{
						builder.RemoveParts(part.BodyType);
					}
					switch (part.BodyType)
					{
					case BodyTypes.UpperBody:
					case BodyTypes.LowerBody:
						builder.RemoveParts(BodyTypes.FullBody);
						flag = true;
						break;
					case BodyTypes.FullBody:
						builder.RemoveParts(BodyTypes.UpperBody, BodyTypes.LowerBody);
						break;
					}
				}
				builder.AddPart(part);
				string partPreset = outfit.GetPartPreset(part.Key);
				if (partPreset != null)
				{
					if (CASUtils.ApplyPresetToPart(builder, part, partPreset))
					{
						builder.SetPartPreset(part.Key, null, partPreset);
					}
					if (flag2)
					{
						Simulator.Sleep(0u);
					}
				}
				else
				{
					builder.SetPartPreset(part.Key, null, string.Empty);
				}
				if (0 == (num & 0x8000000000000000uL))
				{
					AdjustPresetForHairColor(builder, part, simDesc);
				}
			}
			if (builder.Age == CASAgeGenderFlags.None || builder.Gender == CASAgeGenderFlags.None || builder.Species == CASAgeGenderFlags.None || num == ulong.MaxValue)
			{
				CASAgeGenderFlags ageGenderSpecies = outfit.AgeGenderSpecies;
				builder.Age = ageGenderSpecies & CASAgeGenderFlags.AgeMask;
				builder.Gender = ageGenderSpecies & CASAgeGenderFlags.GenderMask;
				builder.Species = ageGenderSpecies & CASAgeGenderFlags.SpeciesMask;
			}
			if (0 != (num & 0x4000000000000000L))
			{
				builder.SkinTone = outfit.SkinToneKey;
				builder.SkinToneIndex = outfit.SkinToneIndex;
			}
			if (0 != (num & 0x8000000000000000uL))
			{
				builder.HairBaseColor = outfit.HairBaseColor;
				builder.HairHaloLowColor = outfit.HairHaloLowColor;
				builder.HairHaloHighColor = outfit.HairHaloHighColor;
			}
			if (0 != (num & 0x2000000000000000L))
			{
				builder.MorphFat = outfit.MorphWeightA;
				builder.MorphFit = outfit.MorphWeightB;
				builder.MorphThin = outfit.MorphWeightC;
				builder.SetSecondaryNormalMapWeights(outfit.SecondaryNormalMapWeights);
			}
			if (0 != (num & 0x1000000000000000L))
			{
				builder.ClearBlends();
				SimOutfit.BlendInfo[] blends = outfit.Blends;
				for (int j = 0; j < blends.Length; j++)
				{
					SimOutfit.BlendInfo blendInfo = blends[j];
					if (builder.Age != CASAgeGenderFlags.Teen && blendInfo.key == sTeenHeightModifierKey)
					{
						builder.SetFacialBlend(blendInfo.key, 0f);
					}
					else
					{
						builder.SetFacialBlend(blendInfo.key, blendInfo.amount);
					}
				}
			}
			if (num != ulong.MaxValue && flag)
			{
				AddMissingParts(builder, (OutfitCategories)2097154u, simDesc);
			}
			builder.NumCurls = outfit.NumCurls;
			builder.CurlPixelRadius = outfit.CurlPixelRadius;
			builder.FurMap = outfit.FurMap;
		}

		private static CASPart FindReplacementPartForCategory(SimBuilder builder, OutfitCategories category, CASPart previousPart, SimDescriptionCore simDesc)
		{
			if (PartMatchesSim(builder, (uint)category, previousPart, false))
			{
				return previousPart;
			}
			if (previousPart.BodyType == BodyTypes.Face)
			{
				return GetFacePart(builder);
			}
			WorldName homeWorld = ((simDesc == null) ? WorldName.Undefined : simDesc.HomeWorld);
			ResourceKey nakedKey = previousPart.NakedKey;
			if (previousPart.BodyType == BodyTypes.Hair)
			{
				nakedKey = GetNakedKey(previousPart);
			}
			CASPart part = default(CASPart);
			if (LocaleConstraints.GetCASPart(ref part, homeWorld, builder.Age, builder.Gender, category, previousPart.BodyType))
			{
				return part;
			}
			return CASUtils.FindReplacementPartForCategory(nakedKey, (uint)(builder.Age | builder.Gender | builder.Species), (uint)category, (uint)previousPart.BodyType);
		}

		public static CASPart FindReplacementPartForGender(SimBuilder builder, OutfitCategories category, CASPart previousPart, SimDescriptionCore simDesc)
		{
			if (PartMatchesSim(builder, (uint)category, previousPart))
			{
				return previousPart;
			}
			if (previousPart.BodyType == BodyTypes.Face)
			{
				return GetFacePart(builder);
			}
			WorldName homeWorld = ((simDesc == null) ? WorldName.Undefined : simDesc.HomeWorld);
			CASPart part = default(CASPart);
			if (!LocaleConstraints.GetCASPart(ref part, homeWorld, builder.Age, builder.Gender, category, previousPart.BodyType))
			{
				CASPart[] cachedParts = GetCachedParts(builder.Age | builder.Gender | builder.Species, previousPart.BodyType, (uint)(category | (OutfitCategories)0x200000u));
				if (cachedParts.Length > 0)
				{
					return cachedParts[RandomUtil.GetInt(cachedParts.Length - 1)];
				}
			}
			return part;
		}

		public static bool HasPart(Sim sim, BodyTypes type)
		{
			foreach (ArrayList value in sim.SimDescription.Outfits.Values)
			{
				for (int i = 0; i < value.Count; i++)
				{
					SimOutfit simOutfit = value[i] as SimOutfit;
					CASPart[] parts = simOutfit.Parts;
					for (int j = 0; j < parts.Length; j++)
					{
						CASPart cASPart = parts[j];
						if (cASPart.BodyType == type)
						{
							return true;
						}
					}
				}
			}
			return false;
		}

		public static bool HasBodyHair(Sim sim)
		{
			ArrayList arrayList = sim.SimDescription.Outfits[OutfitCategories.Special] as ArrayList;
			foreach (ArrayList value in sim.SimDescription.Outfits.Values)
			{
				if (value == arrayList)
				{
					continue;
				}
				for (int i = 0; i < value.Count; i++)
				{
					SimOutfit simOutfit = value[i] as SimOutfit;
					CASPart[] parts = simOutfit.Parts;
					foreach (CASPart part in parts)
					{
						if (IsBodyHairPart(part))
						{
							return true;
						}
					}
				}
			}
			return false;
		}

		public static bool IsBodyHairPart(CASPart part)
		{
			BodyTypes[] kHairBodyTypes = Sim.kHairBodyTypes;
			foreach (BodyTypes bodyTypes in kHairBodyTypes)
			{
				if (part.BodyType == bodyTypes)
				{
					return true;
				}
			}
			return false;
		}

		public static bool IsAncestorPart(CASPart ancestor, CASPart descendant)
		{
			if ((descendant.CategoryFlags & 0x1000000) != 0 && (ancestor.CategoryFlags & 0x1000000) == 0)
			{
				return false;
			}
			CASPart cASPart = descendant;
			do
			{
				ResourceKey parentKey = cASPart.ParentKey;
				if (parentKey == ResourceKey.kInvalidResourceKey)
				{
					break;
				}
				if (parentKey == ancestor.Key)
				{
					return true;
				}
				CASPart cASPart2 = new CASPart(parentKey);
				if (cASPart2.Age >= cASPart.Age)
				{
					break;
				}
				cASPart = cASPart2;
			}
			while (cASPart.Age > ancestor.Age);
			return false;
		}

		public static bool IsBotPart(CASPart part)
		{
			bool result = false;
			if (part.Key.GroupId == ResourceUtils.ProductVersionToGroupId(ProductVersion.EP11))
			{
				result = (part.CategoryFlags & 0x80000) != 0;
			}
			return result;
		}

		private static CASPart FindReplacementPartForAgePet(SimBuilder builder, OutfitCategories category, CASPart previousPart, ResourceKey nakedKey, SimDescriptionCore simDesc)
		{
			if (PartMatchesSim(builder, (uint)category, previousPart))
			{
				return previousPart;
			}
			if (builder.Species == CASAgeGenderFlags.Horse)
			{
				if (previousPart.BodyType == BodyTypes.PetHorn)
				{
					return FindReplacementPetHorn();
				}
				return FindReplacementHairPart(builder, category, previousPart, nakedKey, simDesc);
			}
			switch (previousPart.BodyType)
			{
			case BodyTypes.PetEars:
				return GeneticsPet.GetAgeAppropriateEars(builder, previousPart);
			case BodyTypes.PetTail:
				return GeneticsPet.GetAgeAppropriateTail(builder, previousPart);
			default:
				return default(CASPart);
			}
		}

		private static CASPart FindReplacementHairPart(SimBuilder builder, OutfitCategories category, CASPart previousPart, ResourceKey nakedKey, SimDescriptionCore simDesc)
		{
			CASPart result = default(CASPart);
			List<CASPart> list = new List<CASPart>();
			uint num = (uint)category;
			bool flag = (previousPart.CategoryFlags & 0x80000) != 0;
			bool flag2 = Array.IndexOf(sBodyTypesThatCountAsHair, previousPart.BodyType) < 0;
			if (flag2 & !flag)
			{
				num |= 0x200000;
			}
			CASPart[] cachedParts = GetCachedParts(builder.Age | builder.Gender | builder.Species, previousPart.BodyType, num);
			List<CASPart> list2 = new List<CASPart>();
			CASPart[] array = cachedParts;
			foreach (CASPart cASPart in array)
			{
				if (nakedKey == ResourceKey.kInvalidResourceKey || GetNakedKey(cASPart) == nakedKey)
				{
					list2.Add(cASPart);
				}
			}
			foreach (CASPart item in list2)
			{
				if (IsAncestorPart(previousPart, item))
				{
					list.Add(item);
				}
			}
			if (list.Count > 0)
			{
				return list[RandomUtil.GetInt(list.Count - 1)];
			}
			return result;
		}

		private static CASPart FindReplacementPetHorn()
		{
			ResourceKey resourceKey = new ResourceKey(OccultUnicorn.AdultHornHash, 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				return new CASPart(resourceKey);
			}
			return default(CASPart);
		}

		private static CASPart FindReplacementPartForAge(SimBuilder builder, OutfitCategories category, CASPart previousPart, ResourceKey nakedKey, SimDescriptionCore simDesc)
		{
			if (PartMatchesSim(builder, (uint)category, previousPart))
			{
				return previousPart;
			}
			if (previousPart.BodyType == BodyTypes.Face)
			{
				return GetFacePart(builder);
			}
			WorldName homeWorld = ((simDesc == null) ? WorldName.Undefined : simDesc.HomeWorld);
			CASPart part = default(CASPart);
			if ((previousPart.AgeGenderSpecies & builder.Age) != 0)
			{
				return part;
			}
			if ((previousPart.AgeGenderSpecies & CASAgeGenderFlags.AgeMask) < builder.Age)
			{
				part = FindReplacementHairPart(builder, category, previousPart, nakedKey, simDesc);
			}
			else
			{
				if (previousPart.ParentKey == ResourceKey.kInvalidResourceKey)
				{
					return part;
				}
				CASPart cASPart = new CASPart(previousPart.ParentKey);
				while (cASPart.Key != ResourceKey.kInvalidResourceKey)
				{
					if ((cASPart.AgeGenderSpecies & builder.Age) != 0 && (cASPart.AgeGenderSpecies & builder.Gender) != 0 && (cASPart.AgeGenderSpecies & builder.Species) != 0)
					{
						if ((cASPart.CategoryFlags & (uint)category) != 0)
						{
							part = cASPart;
							break;
						}
						cASPart = FindReplacementPartForCategory(builder, category, cASPart, simDesc);
						if (cASPart.Key != ResourceKey.kInvalidResourceKey)
						{
							part = cASPart;
							break;
						}
					}
					CASPart cASPart2 = new CASPart(cASPart.ParentKey);
					if (cASPart2.Age >= cASPart.Age)
					{
						break;
					}
					cASPart = cASPart2;
				}
			}
			if (!LocaleConstraints.ValidPartForLocale(part, homeWorld, builder.Age, builder.Gender, category))
			{
				LocaleConstraints.GetCASPart(ref part, homeWorld, builder.Age, builder.Gender, category, part.BodyType);
			}
			return part;
		}

		public static CASPart GetDogEarsPart(CASAgeGenderFlags ageGenderSpecies, bool up)
		{
			string text = "d";
			string text2 = "a";
			if (CASAgeGenderFlags.Child == (ageGenderSpecies & CASAgeGenderFlags.AgeMask))
			{
				text2 = "c";
			}
			if (CASAgeGenderFlags.LittleDog == (ageGenderSpecies & CASAgeGenderFlags.SpeciesMask))
			{
				text = "l";
			}
			string str = text2 + text + "ears" + (up ? "Up" : "Down");
			ResourceKey key = new ResourceKey(ResourceUtils.HashString64(str), 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
			return new CASPart(key);
		}

		private static CASPart GetFacePart(SimBuilder builder)
		{
			string str = GetAgePrefix(builder.Age) + GetGenderPrefix(builder.Gender) + "Face";
			string str2 = GetAgePrefix(builder.Age) + "uFace";
			ResourceKey key = new ResourceKey(ResourceUtils.HashString64(str), 55242443u, 0u);
			ResourceKey key2 = new ResourceKey(ResourceUtils.HashString64(str2), 55242443u, 0u);
			CASPart result = new CASPart(key);
			if (result.Key.InstanceId != 0)
			{
				return result;
			}
			result = new CASPart(key2);
			if (result.Key.InstanceId != 0)
			{
				return result;
			}
			return default(CASPart);
		}

		private static int GetPartIndex(int maxLength, bool randomizeParts)
		{
			return randomizeParts ? RandomUtil.GetInt(maxLength - 1) : 0;
		}

		private static CASPart GetPart(CASPart[] partList, CASAgeGenderFlags ageGenderSpecies, OutfitCategories category, BodyTypes bodyType, bool randomize)
		{
			if (!randomize)
			{
				ResourceKey defaultThumbnailCASPartKey = CASUtils.GetDefaultThumbnailCASPartKey((uint)(ageGenderSpecies & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.GenderMask)), (uint)category, (uint)bodyType);
				if (defaultThumbnailCASPartKey.InstanceId == 0)
				{
					defaultThumbnailCASPartKey = CASUtils.GetDefaultThumbnailCASPartKey((uint)(ageGenderSpecies & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.GenderMask)), 2u, (uint)bodyType);
				}
				if (defaultThumbnailCASPartKey.InstanceId == 0)
				{
					defaultThumbnailCASPartKey = CASUtils.GetDefaultThumbnailCASPartKey((uint)(ageGenderSpecies & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.GenderMask)), 0u, (uint)bodyType);
				}
				if (defaultThumbnailCASPartKey.InstanceId != 0)
				{
					return new CASPart(defaultThumbnailCASPartKey);
				}
			}
			return partList[GetPartIndex(partList.Length, randomize)];
		}

		private static CASPart GetCASPart(uint ageGenderSpecies, OutfitCategories category, BodyTypes bodyType, WorldName homeWorld, bool randomize)
		{
			CASPart part = default(CASPart);
			if (LocaleConstraints.GetCASPart(ref part, homeWorld, (CASAgeGenderFlags)(ageGenderSpecies & 0x7F), (CASAgeGenderFlags)(ageGenderSpecies & 0x3000), category, bodyType))
			{
				return part;
			}
			return CASUtils.GetCASPart(ageGenderSpecies, (uint)category, (uint)bodyType, randomize);
		}

		private static CASPart GetHairCASPart(uint ageGenderSpecies, OutfitCategories category, BodyTypes bodyType, WorldName homeWorld, bool randomize)
		{
			CASPart part = default(CASPart);
			if (LocaleConstraints.GetHair(ref part, homeWorld, (CASAgeGenderFlags)(ageGenderSpecies & 0x7F), (CASAgeGenderFlags)(ageGenderSpecies & 0x3000)))
			{
				if (((uint)category & part.CategoryFlags) != (uint)category)
				{
					return new CASPart(GetNakedKey(part));
				}
				return part;
			}
			return CASUtils.GetCASPart(ageGenderSpecies, (uint)category, (uint)bodyType, randomize);
		}

		public static void AddMissingParts(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			AddMissingParts(builder, category, true, simDesc, false);
		}

		public static void AddMissingParts(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc, bool isAlien)
		{
			List<CASPart> wornParts = builder.GetWornParts(BodyTypes.Shoes);
			if ((simDesc != null && simDesc.SupernaturalData != null && simDesc.SupernaturalData.OccultType == OccultTypes.Robot) || (wornParts.Count > 0 && IsBotPart(wornParts[0])))
			{
				AddMissingPartsBots(builder, category, randomize, simDesc);
			}
			else if (builder.Species == CASAgeGenderFlags.Human)
			{
				AddMissingPartsHuman(builder, category, randomize, simDesc, isAlien);
			}
			else
			{
				AddMissingPartsPet(builder, category, randomize, simDesc);
			}
		}

		public static void AddMissingPartsBots(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc)
		{
			BodyTypes[] requiredParts = new BodyTypes[4]
			{
				BodyTypes.UpperBody,
				BodyTypes.LowerBody,
				BodyTypes.Hair,
				BodyTypes.Shoes
			};
			AddMissingPartsBots(builder, category, randomize, simDesc, requiredParts);
		}

		public static void AddMissingPartsBots(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc, BodyTypes[] requiredParts)
		{
			uint ageGenderSpecies = (uint)(builder.Age | builder.Gender | builder.Species);
			WorldName homeWorld = ((simDesc == null) ? WorldName.Undefined : simDesc.HomeWorld);
			builder.RemoveParts(BodyTypes.Face, BodyTypes.Scalp);
			CASPart part = new CASPart(new ResourceKey(ResourceUtils.HashString64("amFaceEyeColor"), 55242443u, 0u));
			List<CASPart> wornParts = builder.GetWornParts(BodyTypes.EyeColor);
			if (wornParts.Count == 0)
			{
				if (part.Key.TypeId != 0)
				{
					uint presetIndex = 0u;
					if (LocaleConstraints.GetEyeColor(ref presetIndex, homeWorld))
					{
						AddPartAndPreset(builder, part, presetIndex);
					}
					else
					{
						AddPartAndPreset(builder, part, randomize);
					}
				}
			}
			else if (wornParts[0].Key != part.Key)
			{
				builder.RemoveParts(BodyTypes.EyeColor);
				if (part.Key.TypeId != 0)
				{
					AddPartAndPreset(builder, part, randomize);
				}
			}
			if (requiredParts == null)
			{
				return;
			}
			foreach (BodyTypes bodyTypes in requiredParts)
			{
				if (builder.GetWornParts(bodyTypes).Count == 0)
				{
					CASPart cASPart = CASUtils.GetCASPart(ageGenderSpecies, 524288u, (uint)bodyTypes, randomize);
					if (cASPart.Key.TypeId != 0)
					{
						AddPartAndPreset(builder, cASPart, true);
					}
				}
			}
		}

		private static void AddMissingPartsHuman(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc, bool isAlien)
		{
			uint num = (uint)(builder.Age | builder.Gender | builder.Species);
			WorldName worldName = ((simDesc == null) ? WorldName.Undefined : simDesc.HomeWorld);
			if (CASLogic.GetSingleton().IsEditingMannequin)
			{
				return;
			}
			if ((builder.Species & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Human)
			{
				CASPart facePart = GetFacePart(builder);
				if (facePart.Key.InstanceId != 0 && builder.GetWornParts(BodyTypes.Face).Count == 0)
				{
					builder.AddPart(facePart);
				}
			}
			if (builder.GetWornParts(BodyTypes.Scalp).Count == 0)
			{
				CASPart cASPart = CASUtils.GetCASPart(num, (uint)category, 2u, randomize);
				if (cASPart.Key.TypeId != 0)
				{
					builder.AddPart(cASPart);
				}
			}
			if (builder.GetWornParts(BodyTypes.Hair).Count == 0)
			{
				CASPart part;
				if (isAlien)
				{
					string str = ((builder.Age == CASAgeGenderFlags.Toddler) ? "puHairNone" : (GetAgePrefixAdultAgesMerged(builder.Age) + GetGenderPrefix(builder.Gender) + "HairEP08Hairless"));
					part = new CASPart(new ResourceKey(ResourceUtils.HashString64(str), 55242443u, 0u));
				}
				else
				{
					part = GetHairCASPart(num, category & OutfitCategories.CategoryMask, BodyTypes.Hair, worldName, randomize);
				}
				if (part.Key.TypeId != 0)
				{
					builder.AddPart(part);
					AdjustPresetForHairColor(builder, part, simDesc);
				}
			}
			bool flag = LocaleConstraints.IsConstainedLocale(worldName);
			bool flag2 = builder.GetWornParts(BodyTypes.FullBody).Count > 0;
			bool flag3 = builder.GetWornParts(BodyTypes.UpperBody).Count > 0;
			bool flag4 = builder.GetWornParts(BodyTypes.LowerBody).Count > 0;
			if (randomize && !flag2 && !flag3 && !flag4)
			{
				CASPart part2 = default(CASPart);
				if (flag)
				{
					if (LocaleConstraints.GetCASPart(ref part2, worldName, (CASAgeGenderFlags)(num & 0x7F), (CASAgeGenderFlags)(num & 0x3000), category, BodyTypes.FullBody))
					{
						AddPartAndPreset(builder, part2, true);
						flag2 = true;
					}
				}
				else if (RandomUtil.GetInt(3) == 0)
				{
					part2 = CASUtils.GetCASPart(num, (uint)category, 4u, randomize);
					if (part2.Key.TypeId != 0)
					{
						AddPartAndPreset(builder, part2, true);
						flag2 = true;
					}
				}
			}
			if (!flag2)
			{
				if (!flag4)
				{
					CASPart cASPart2 = GetCASPart(num, category, BodyTypes.LowerBody, worldName, randomize);
					if (cASPart2.Key.TypeId != 0)
					{
						AddPartAndPreset(builder, cASPart2, true);
						flag4 = true;
					}
					else
					{
						CASPart cASPart3 = CASUtils.GetCASPart(num, (uint)category, 4u, randomize);
						if (cASPart3.Key.TypeId != 0)
						{
							if (flag3)
							{
								builder.RemoveParts(BodyTypes.UpperBody);
								flag3 = false;
							}
							AddPartAndPreset(builder, cASPart3, true);
							flag2 = true;
						}
					}
				}
				if (!flag3 && !flag2)
				{
					CASPart cASPart4 = GetCASPart(num, category, BodyTypes.UpperBody, worldName, randomize);
					if (cASPart4.Key.TypeId != 0)
					{
						AddPartAndPreset(builder, cASPart4, true);
						flag3 = true;
					}
					else
					{
						CASPart cASPart5 = CASUtils.GetCASPart(num, (uint)category, 4u, randomize);
						if (cASPart5.Key.TypeId != 0)
						{
							if (flag4)
							{
								builder.RemoveParts(BodyTypes.LowerBody);
								flag4 = false;
							}
							AddPartAndPreset(builder, cASPart5, true);
							flag2 = true;
						}
					}
				}
			}
			if (builder.GetWornParts(BodyTypes.Shoes).Count == 0)
			{
				bool flag5 = simDesc != null && simDesc.SupernaturalData != null && simDesc.SupernaturalData.OccultType == OccultTypes.Mermaid;
				bool flag6 = false;
				if (flag5)
				{
					OutfitCategories outfitCategories = category & OutfitCategories.CategoryMask;
					if (outfitCategories == OutfitCategories.Special)
					{
						flag6 = true;
					}
				}
				if (!flag6)
				{
					CASPart cASPart6 = GetCASPart(num, category, BodyTypes.Shoes, worldName, randomize);
					if (cASPart6.Key.TypeId != 0)
					{
						AddPartAndPreset(builder, cASPart6, randomize);
					}
				}
			}
			CASPart part3 = new CASPart(new ResourceKey(ResourceUtils.HashString64("amFaceEyeColor"), 55242443u, 0u));
			List<CASPart> wornParts = builder.GetWornParts(BodyTypes.EyeColor);
			if (wornParts.Count == 0)
			{
				if (part3.Key.TypeId != 0)
				{
					uint presetIndex = 0u;
					if (LocaleConstraints.GetEyeColor(ref presetIndex, worldName))
					{
						AddPartAndPreset(builder, part3, presetIndex);
					}
					else
					{
						AddPartAndPreset(builder, part3, randomize);
					}
				}
			}
			else if (wornParts[0].Key != part3.Key)
			{
				builder.RemoveParts(BodyTypes.EyeColor);
				if (part3.Key.TypeId != 0)
				{
					AddPartAndPreset(builder, part3, randomize);
				}
			}
			if (builder.GetWornParts(BodyTypes.Eyebrows).Count == 0)
			{
				CASPart part4;
				if (isAlien)
				{
					string str2 = GetAgePrefixAdultAgesMerged(builder.Age) + GetGenderPrefix(builder.Gender) + "MakeupEyebrowsEP08Hairless";
					part4 = new CASPart(new ResourceKey(ResourceUtils.HashString64(str2), 55242443u, 0u));
				}
				else
				{
					part4 = CASUtils.GetCASPart(num, (uint)category, 22u, randomize);
				}
				builder.AddPart(part4);
				if (!isAlien)
				{
					AdjustPresetForHairColor(builder, part4, simDesc);
				}
			}
			if (randomize && SeasonsManager.Enabled && (category & OutfitCategories.CategoryMask) == OutfitCategories.Outerwear && builder.GetWornParts(BodyTypes.Gloves).Count == 0 && RandomUtil.RandomChance(Sim.kChanceRandomGenOuterwearHasWinterGloves))
			{
				CASPart cASPart7 = GetCASPart(num, category, BodyTypes.Gloves, worldName, true);
				if (cASPart7.Key.TypeId != 0)
				{
					AddPartAndPreset(builder, cASPart7, true);
				}
			}
		}

		private static GeneticsPet.SpeciesSpecificData GetSpeciesSpecificData(SimDescriptionCore simDesc)
		{
			SimDescription simDescription = simDesc as SimDescription;
			GeneticsPet.SpeciesSpecificData speciesSpecificData = null;
			if (simDescription != null)
			{
				speciesSpecificData = new GeneticsPet.SpeciesSpecificData();
				HorseManager horseManager = simDescription.PetManager as HorseManager;
				if (horseManager != null)
				{
					speciesSpecificData.HorseManeHairColors = horseManager.ActiveManeHairColors;
					speciesSpecificData.HorseTailHairColors = horseManager.ActiveTailHairColors;
					speciesSpecificData.HorseHoofHairColors = horseManager.ActiveHoofHairColors;
					speciesSpecificData.HorseGeneticManeKey = horseManager.GeneticManeKey;
					speciesSpecificData.HorseGeneticTailKey = horseManager.GeneticTailKey;
					speciesSpecificData.HorseGeneticHoofKey = horseManager.GeneticHoofKey;
					if (simDescription.IsUnicorn)
					{
						speciesSpecificData.UnicornBeardHairColors = horseManager.ActiveUnicornBeardHairColors;
					}
				}
			}
			return speciesSpecificData;
		}

		private static void AddMissingPartsPet(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc)
		{
			AddMissingPartsPet(builder, category, randomize, simDesc, GetSpeciesSpecificData(simDesc));
		}

		public static void AddMissingPartsPet(SimBuilder builder, OutfitCategories category, bool randomize, SimDescriptionCore simDesc, GeneticsPet.SpeciesSpecificData speciesData)
		{
			uint ageGenderSpecies = (uint)(builder.Age | builder.Gender | builder.Species);
			BodyTypes[] array = null;
			switch (builder.Species)
			{
			default:
				return;
			case CASAgeGenderFlags.Dog:
			case CASAgeGenderFlags.LittleDog:
				array = sRequiredDogCASParts;
				break;
			case CASAgeGenderFlags.Cat:
				array = sRequiredCatCASParts;
				break;
			case CASAgeGenderFlags.Horse:
				array = sRequiredHorseCASParts;
				break;
			case CASAgeGenderFlags.Deer:
				array = sRequiredDeerCASParts;
				break;
			case CASAgeGenderFlags.Raccoon:
				array = sRequiredRaccoonCASParts;
				ageGenderSpecies = (uint)(builder.Age | builder.Gender | CASAgeGenderFlags.Cat);
				break;
			}
			BodyTypes[] array2 = array;
			foreach (BodyTypes bodyTypes in array2)
			{
				if (builder.GetWornParts(bodyTypes).Count != 0)
				{
					continue;
				}
				CASPart cASPart = CASUtils.GetCASPart(ageGenderSpecies, (uint)category, (uint)bodyTypes, randomize);
				if (cASPart.Key.TypeId != 0)
				{
					builder.AddPart(cASPart);
					if (builder.Species == CASAgeGenderFlags.Horse && speciesData != null)
					{
						AdjustPresetForHorseHairColor(builder, cASPart, speciesData);
					}
				}
				else
				{
					switch (bodyTypes)
					{
					}
				}
			}
		}

		private static void MakePartsAgeAppropriatePet(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			GeneticsPet.SpeciesSpecificData speciesSpecificData = GetSpeciesSpecificData(simDesc);
			bool flag = simDesc.PropagateHairStyle && builder.Species == CASAgeGenderFlags.Horse && speciesSpecificData != null;
			if (builder.Species == CASAgeGenderFlags.Horse && builder.Age == CASAgeGenderFlags.Adult)
			{
				SimDescription simDescription = simDesc as SimDescription;
				if (simDescription != null && simDescription.IsUnicorn)
				{
					ResourceKey resourceKey = new ResourceKey(OccultUnicorn.UnicornBeardHash, 55242443u, ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));
					if (resourceKey != ResourceKey.kInvalidResourceKey)
					{
						CASPart part = new CASPart(resourceKey);
						AddPartAndPreset(builder, part, false);
					}
				}
			}
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				List<CASPart> wornParts = builder.GetWornParts(value);
				foreach (CASPart item in wornParts)
				{
					ResourceKey nakedKey = ResourceKey.kInvalidResourceKey;
					if (flag)
					{
						switch (item.BodyType)
						{
						case BodyTypes.PetMane:
							nakedKey = speciesSpecificData.HorseGeneticManeKey;
							break;
						case BodyTypes.PetTail:
							nakedKey = speciesSpecificData.HorseGeneticTailKey;
							break;
						case BodyTypes.PetHooves:
							nakedKey = speciesSpecificData.HorseGeneticHoofKey;
							break;
						}
					}
					CASPart part2 = FindReplacementPartForAgePet(builder, category, item, nakedKey, simDesc);
					if (item.Key != part2.Key)
					{
						builder.RemovePart(item);
						if (part2.Key != ResourceKey.kInvalidResourceKey)
						{
							if (item.BodyType == BodyTypes.PetHorn)
							{
								if (builder.AddPart(part2))
								{
									AdjustPresetForUnicornHornColor(builder, item, part2);
								}
							}
							else
							{
								AddPartAndPreset(builder, part2, true);
							}
						}
					}
					if (flag)
					{
						AdjustPresetForHorseHairColor(builder, part2, speciesSpecificData);
					}
				}
			}
			OutfitCategories category2 = category | (OutfitCategories)0x200000u;
			AddMissingPartsPet(builder, category2, true, simDesc, speciesSpecificData);
			AddMissingPartsPet(builder, category, true, simDesc, speciesSpecificData);
		}

		private static void MakePartsAgeAppropriate(SimBuilder builder, OutfitCategories category, ResourceKey requiredNakedHairKey, SimDescriptionCore simDesc)
		{
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				List<CASPart> wornParts = builder.GetWornParts(value);
				foreach (CASPart item in wornParts)
				{
					bool flag = value == BodyTypes.Hair && simDesc.PropagateHairStyle;
					ResourceKey nakedKey = ResourceKey.kInvalidResourceKey;
					if (flag)
					{
						nakedKey = requiredNakedHairKey;
					}
					CASPart part = FindReplacementPartForAge(builder, category, item, nakedKey, simDesc);
					if (item.Key != part.Key)
					{
						builder.RemovePart(item);
						if (part.Key != ResourceKey.kInvalidResourceKey)
						{
							AddPartAndPreset(builder, part, true);
						}
					}
					AdjustPresetForHairColor(builder, part, simDesc);
				}
			}
			OutfitCategories category2 = category | (OutfitCategories)0x200000u;
			bool isAlien = simDesc.AlienDNAPercentage >= SimDescription.kMinAlienDNAPercentToBeAlien;
			AddMissingParts(builder, category2, true, simDesc, isAlien);
			AddMissingParts(builder, category, true, simDesc, isAlien);
		}

		public static void MakePartsCategoryAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			List<CASPart> list = new List<CASPart>();
			List<CASPart> list2 = new List<CASPart>();
			foreach (CASPart part in builder.Parts)
			{
				CASPart item = FindReplacementPartForCategory(builder, category, part, simDesc);
				if (!(item.Key == part.Key))
				{
					if (part.BodyType == BodyTypes.PeltLayer)
					{
						CASAgeGenderFlags age = builder.Age;
						CASAgeGenderFlags cASAgeGenderFlag = part.AgeGenderSpecies & builder.Age;
					}
					list.Add(part);
					if (item.Key.TypeId != 0)
					{
						list2.Add(item);
					}
				}
			}
			foreach (CASPart item2 in list)
			{
				builder.RemovePart(item2);
			}
			foreach (CASPart item3 in list2)
			{
				AddPartAndPreset(builder, item3, true);
				AdjustPresetForHairColor(builder, item3, simDesc);
			}
			OutfitCategories category2 = category | (OutfitCategories)0x200000u;
			AddMissingParts(builder, category2, true, simDesc, false);
		}

		public static void MakePartsGenderAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				List<CASPart> wornParts = builder.GetWornParts(value);
				foreach (CASPart item in wornParts)
				{
					CASPart part = FindReplacementPartForGender(builder, category, item, simDesc);
					if (item.Key != part.Key)
					{
						builder.RemovePart(item);
						if (part.Key.InstanceId != 0)
						{
							AddPartAndPreset(builder, part, true);
							AdjustPresetForHairColor(builder, part, simDesc);
						}
					}
				}
			}
			AddMissingParts(builder, category | (OutfitCategories)0x200000u, simDesc);
			AddMissingParts(builder, category, simDesc);
		}

		public static void MakePartsCategoryAppropriateForMaternity(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			OutfitCategories outfitCategories = (OutfitCategories)0x100000u | category;
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				if (value != BodyTypes.FullBody && value != BodyTypes.UpperBody && value != BodyTypes.LowerBody)
				{
					continue;
				}
				List<CASPart> wornParts = builder.GetWornParts(value);
				foreach (CASPart item in wornParts)
				{
					CASPart part = FindReplacementPartForCategory(builder, outfitCategories, item, simDesc);
					if (item.Key != part.Key)
					{
						builder.RemovePart(item);
						if (part.Key.InstanceId != 0)
						{
							AddPartAndPreset(builder, part, true);
							AdjustPresetForHairColor(builder, part, simDesc);
						}
					}
				}
			}
			AddMissingParts(builder, outfitCategories | (OutfitCategories)0x200000u, simDesc);
		}

		public static void AdjustPresetForHorseHairColor(SimBuilder builder, CASPart part, GeneticsPet.SpeciesSpecificData speciesData)
		{
			if (speciesData == null || builder.Species != CASAgeGenderFlags.Horse)
			{
				return;
			}
			string text = null;
			Color[] array = null;
			switch (part.BodyType)
			{
			case BodyTypes.PetMane:
				array = speciesData.HorseManeHairColors;
				break;
			case BodyTypes.PetTail:
				array = speciesData.HorseTailHairColors;
				break;
			case BodyTypes.PetHooves:
				array = speciesData.HorseHoofHairColors;
				break;
			case BodyTypes.PetBeard:
				array = speciesData.UnicornBeardHairColors;
				break;
			}
			if (array != null)
			{
				text = builder.GetDesignPresetString(part);
				if (!string.IsNullOrEmpty(text))
				{
					text = CASUtils.InjectHairColors(builder, part, text, array);
					ApplyPresetStringToPart(builder, part, text);
				}
			}
		}

		public static void AdjustPresetForUnicornHornColor(SimBuilder builder, CASPart parentPart, CASPart part)
		{
			if (builder.Species == CASAgeGenderFlags.Horse)
			{
				string text = null;
				text = builder.GetDesignPresetString(parentPart);
				if (!string.IsNullOrEmpty(text))
				{
					ApplyPresetStringToPart(builder, part, text);
				}
			}
		}

		public static void AdjustPresetForHairColor(SimBuilder builder, CASPart part, SimDescriptionCore simDesc)
		{
			bool flag = IsBodyHairPart(part);
			bool flag2 = flag || part.BodyType == BodyTypes.Hair || part.BodyType == BodyTypes.Eyebrows || part.BodyType == BodyTypes.Beard;
			if (simDesc == null || !flag2)
			{
				return;
			}
			if (flag)
			{
				builder.SetPartPreset(part.Key, null, string.Empty);
			}
			string text = builder.GetDesignPresetString(part);
			if (text != string.Empty)
			{
				switch (part.BodyType)
				{
				case BodyTypes.Hair:
					text = CASUtils.InjectHairColors(builder, part, text, simDesc.ActiveHairColors);
					break;
				case BodyTypes.Beard:
					text = CASUtils.InjectHairColors(builder, part, text, simDesc.ActiveFacialHairColors);
					break;
				case BodyTypes.Eyebrows:
					text = CASUtils.InjectEyebrowColor(builder, part, text, simDesc.ActiveEyebrowColor);
					break;
				case BodyTypes.BodyHairUpperChest:
				case BodyTypes.BodyHairStomach:
				case BodyTypes.BodyHairLowerBack:
				case BodyTypes.BodyHairUpperBack:
				case BodyTypes.BodyHairFullBack:
				case BodyTypes.BodyHairForearms:
				case BodyTypes.BodyHairCalves:
				case BodyTypes.BodyHairFeet:
					text = CASUtils.InjectEyebrowColor(builder, part, text, simDesc.ActiveBodyHairColor);
					break;
				}
				ApplyPresetStringToPart(builder, part, text);
			}
		}

		public static void SetAutomaticModifiers(SimBuilder builder)
		{
			builder.SetFacialBlend(sTeenHeightModifierKey, (builder.Age == CASAgeGenderFlags.Teen) ? 1f : 0f);
		}

		public static void MakeAgeAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			MakeAgeAppropriate(builder, category, ResourceKey.kInvalidResourceKey, simDesc);
		}

		public static void MakeAgeAppropriate(SimBuilder builder, OutfitCategories category, ResourceKey requiredNakedHairKey, SimDescriptionCore simDesc)
		{
			if (builder.Species == CASAgeGenderFlags.Human)
			{
				SetAutomaticModifiers(builder);
				MakePartsAgeAppropriate(builder, category, requiredNakedHairKey, simDesc);
			}
			else
			{
				MakePartsAgeAppropriatePet(builder, category, simDesc);
			}
		}

		public static void MakeCategoryAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			MakePartsCategoryAppropriate(builder, category, simDesc);
		}

		public static void MakeGenderAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			MakePartsGenderAppropriate(builder, category, simDesc);
		}

		public static void MakeSpeciesAppropriate(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc)
		{
			if (builder.Species == CASAgeGenderFlags.Human || builder.Species == CASAgeGenderFlags.None)
			{
				MakePartsAgeAppropriate(builder, category, ResourceKey.kInvalidResourceKey, simDesc);
				SetAutomaticModifiers(builder);
			}
			else
			{
				MakePartsAgeAppropriatePet(builder, category, simDesc);
			}
		}

		public static bool MakeCategoryOutfitUsingEveryday(SimBuilder builder, OutfitCategories category, SimDescriptionCore simDesc, ref SimOutfit newOutfit)
		{
			SimOutfit outfit = simDesc.GetOutfit(OutfitCategories.Everyday, 0);
			if (outfit.IsValid)
			{
				SetOutfit(builder, outfit, simDesc);
				MakeCategoryAppropriate(builder, category, simDesc);
				ResourceKey key = builder.CacheOutfit(string.Format("MakeCategoryOutfitUsingEveryday_{0}_{1}_{2}", builder.Age, Simulator.TicksElapsed(), category));
				newOutfit = new SimOutfit(key);
				simDesc.AddOutfit(newOutfit, category);
				return true;
			}
			return false;
		}

		public static Color[] ExtractHairColor(SimBuilder builder, BodyTypes bodyType)
		{
			ResourceKey key = ResourceKey.kInvalidResourceKey;
			return ExtractHairColor(builder, bodyType, ref key);
		}

		public static Color[] ExtractHairColor(SimBuilder builder, BodyTypes bodyType, ref ResourceKey key)
		{
			List<CASPart> wornParts = builder.GetWornParts(bodyType);
			if (wornParts.Count < 1)
			{
				return null;
			}
			CASPart part = wornParts[0];
			key = part.Key;
			string designPresetString = builder.GetDesignPresetString(part);
			if (designPresetString == string.Empty)
			{
				return null;
			}
			return CASUtils.ExtractHairColor(designPresetString);
		}

		public static Color[] ExtractEyebrowColor(SimBuilder builder)
		{
			List<CASPart> wornParts = builder.GetWornParts(BodyTypes.Eyebrows);
			if (wornParts.Count < 1)
			{
				return null;
			}
			CASPart part = wornParts[0];
			string designPresetString = builder.GetDesignPresetString(part);
			if (designPresetString == string.Empty)
			{
				return null;
			}
			return CASUtils.ExtractEyebrowColor(designPresetString);
		}

		public static Color[] ExtractBodyHairColor(SimBuilder builder)
		{
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				if (!BodyTypeCategoryUtils.IsTypeBodyHair(value))
				{
					continue;
				}
				List<CASPart> wornParts = builder.GetWornParts(value);
				if (wornParts.Count != 0)
				{
					CASPart part = wornParts[0];
					string designPresetString = builder.GetDesignPresetString(part);
					if (!(designPresetString == string.Empty))
					{
						return CASUtils.ExtractEyebrowColor(designPresetString);
					}
				}
			}
			return null;
		}

		public static void InjectPatterns(SimBuilder builder, Dictionary<BodyTypes, ColorInfo> colorInfos)
		{
			foreach (KeyValuePair<BodyTypes, ColorInfo> colorInfo in colorInfos)
			{
				BodyTypes key = colorInfo.Key;
				List<CASPart> wornParts = builder.GetWornParts(key);
				if (wornParts.Count == 0)
				{
					if (key != BodyTypes.UpperBody)
					{
						continue;
					}
					key = BodyTypes.FullBody;
					wornParts = builder.GetWornParts(key);
					if (wornParts.Count == 0)
					{
						continue;
					}
				}
				for (int i = 0; i < wornParts.Count; i++)
				{
					CASPart part = wornParts[i];
					string designPresetString = builder.GetDesignPresetString(part);
					if (designPresetString == string.Empty)
					{
						continue;
					}
					Dictionary<string, Complate> dictionary = new Dictionary<string, Complate>();
					string text = Complate.ProcessPreset(designPresetString, dictionary);
					if (text != null && !(text == string.Empty))
					{
						Complate complate = ColorInfo.ApplyColorInfo(dictionary, colorInfo.Value);
						if (complate != null)
						{
							BuildPartCompositors(builder, part, complate);
							ApplyComplateToPart(builder, part, complate, dictionary);
						}
					}
				}
			}
		}

		private static void ComputeHairHaloColors(Vector3 diffuse, out Vector3 haloLow, out Vector3 haloHigh)
		{
			Vector3 vector = Pattern.ColorToHsv(diffuse);
			float num = 0.5f;
			float num2 = 0.3f;
			haloLow = vector;
			haloLow.y = 0f;
			haloLow.z -= num;
			if (haloLow.z < num2)
			{
				haloLow.z = num2;
			}
			haloHigh = vector;
			haloHigh.z += num;
			if (haloHigh.z - haloLow.z < num)
			{
				haloHigh.z = haloLow.z + num;
			}
			if (haloHigh.z > 1f)
			{
				haloHigh.z = 1f;
			}
			haloLow = Pattern.HsvToColor(haloLow);
			haloHigh = Pattern.HsvToColor(haloHigh);
		}

		public static void InjectEyeBrowHairColor(SimBuilder builder, Color hairColor)
		{
			List<CASPart> wornParts = builder.GetWornParts(BodyTypes.Eyebrows);
			for (int i = 0; i < wornParts.Count; i++)
			{
				CASPart part = wornParts[i];
				string designPresetString = builder.GetDesignPresetString(part);
				if (!(designPresetString == string.Empty))
				{
					string text = CASUtils.InjectEyebrowColor(builder, part, designPresetString, hairColor);
					bool flag = text == string.Empty;
					ApplyPresetStringToPart(builder, part, text);
				}
			}
		}

		public static void InjectBodyHairColor(SimBuilder builder, Color hairColor)
		{
			List<CASPart> list = null;
			foreach (BodyTypes value in Enum.GetValues(typeof(BodyTypes)))
			{
				if (!BodyTypeCategoryUtils.IsTypeBodyHair(value))
				{
					continue;
				}
				List<CASPart> wornParts = builder.GetWornParts(value);
				if (wornParts.Count > 0)
				{
					if (list == null)
					{
						list = new List<CASPart>();
					}
					list.AddRange(wornParts);
				}
			}
			if (list == null)
			{
				return;
			}
			foreach (CASPart item in list)
			{
				string designPresetString = builder.GetDesignPresetString(item);
				if (!(designPresetString == string.Empty))
				{
					string text = CASUtils.InjectEyebrowColor(builder, item, designPresetString, hairColor);
					if (!(text == string.Empty))
					{
						ApplyPresetStringToPart(builder, item, text);
					}
				}
			}
		}

		public static void InjectHairColor(SimBuilder builder, Color[] hairColors, BodyTypes bodyType)
		{
			Color color = hairColors[0];
			Vector3 vector = new Vector3((float)(int)color.Red / 255f, (float)(int)color.Green / 255f, (float)(int)color.Blue / 255f);
			if (bodyType == BodyTypes.Hair)
			{
				builder.HairBaseColor = vector;
				Vector3 haloLow;
				Vector3 haloHigh;
				ComputeHairHaloColors(vector, out haloLow, out haloHigh);
				builder.HairHaloLowColor = haloLow;
				builder.HairHaloHighColor = haloHigh;
			}
			List<CASPart> wornParts = builder.GetWornParts(bodyType);
			for (int i = 0; i < wornParts.Count; i++)
			{
				CASPart part = wornParts[i];
				string designPresetString = builder.GetDesignPresetString(part);
				if (!(designPresetString == string.Empty))
				{
					string text = CASUtils.InjectHairColors(builder, part, designPresetString, hairColors);
					bool flag = text == string.Empty;
					ApplyPresetStringToPart(builder, part, text);
				}
			}
		}

		public static void PopulatePieMenuPickerWithCategoryOutfits(SimDescription simDesc, ResourceKey currentOutfitKey, ObjectPicker.TabInfo allTab, OutfitCategories category, string textLabel, ObjectPicker.TabInfo tab, GreyedOutOutfitCallback greyed)
		{
			if (tab == null)
			{
				return;
			}
			int num = 1;
			foreach (SimOutfit outfit in simDesc.GetOutfits(category))
			{
				if (outfit.Key != currentOutfitKey)
				{
					ObjectPicker.RowInfo rowInfo = new ObjectPicker.RowInfo(outfit.Key, new List<ObjectPicker.ColumnInfo>());
					ThumbnailKey thumbnail = new ThumbnailKey(outfit, -4, ThumbnailSize.Medium, simDesc.IsHorse ? ThumbnailCamera.Side : ThumbnailCamera.Body, (uint)simDesc.AgeGenderSpecies);
					rowInfo.ColumnInfo.Add(new ObjectPicker.ThumbAndTextColumn(thumbnail, textLabel + " " + num));
					allTab.RowInfo.Add(rowInfo);
					tab.RowInfo.Add(rowInfo);
				}
				num++;
			}
		}

		public static void PopulatePieMenuPickerWithOutfits(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
		{
			PopulatePieMenuPickerWithOutfits(parameters.Actor as Sim, out listObjs, out headers, out NumSelectableRows, null);
		}

		public static void PopulatePieMenuPickerWithOutfits(Sim actor, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows, GreyedOutOutfitCallback greyed)
		{
			NumSelectableRows = 1;
			headers = new List<ObjectPicker.HeaderInfo>();
			listObjs = new List<ObjectPicker.TabInfo>();
			headers.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:Outfit", "Ui/Tooltip/ObjectPicker:Outfit"));
			headers[0].Width = 250;
			if (actor == null)
			{
				return;
			}
			SimDescription simDescription = actor.SimDescription;
			ResourceKey resourceKey = CASUtils.GetOutfitInGameObject(actor.ObjectId);
			if (simDescription.HasSupernaturalOutfit(resourceKey) && simDescription.CreatedSim != null)
			{
				OutfitCategories currentOutfitCategory = simDescription.CreatedSim.CurrentOutfitCategory;
				int currentOutfitIndex = simDescription.CreatedSim.CurrentOutfitIndex;
				SimOutfit outfit = simDescription.GetOutfit(currentOutfitCategory, currentOutfitIndex);
				if (outfit != null && outfit.Key != ResourceKey.kInvalidResourceKey)
				{
					resourceKey = outfit.Key;
				}
			}
			ObjectPicker.TabInfo tabInfo = new ObjectPicker.TabInfo("glb_all_r2", Localization.LocalizeString("Ui/Caption/ObjectPicker:All"), new List<ObjectPicker.RowInfo>());
			string text = Localization.LocalizeString("Ui/Caption/ObjectPicker:Everyday");
			string text2 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Formalwear");
			string text3 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Sleepwear");
			string text4 = null;
			string text5 = null;
			string text6 = null;
			string text7 = null;
			string text8 = null;
			string text9 = null;
			string text10 = null;
			string text11 = null;
			ObjectPicker.TabInfo tabInfo2 = new ObjectPicker.TabInfo(actor.IsHorse ? "cas_acc_riding" : "shopping_clothing_everyday_r2", text, new List<ObjectPicker.RowInfo>());
			ObjectPicker.TabInfo tabInfo3 = new ObjectPicker.TabInfo("shopping_clothing_formal_r2", text2, new List<ObjectPicker.RowInfo>());
			ObjectPicker.TabInfo tabInfo4 = new ObjectPicker.TabInfo("shopping_clothing_sleepwear_r2", text3, new List<ObjectPicker.RowInfo>());
			ObjectPicker.TabInfo tabInfo5 = null;
			ObjectPicker.TabInfo tabInfo6 = null;
			ObjectPicker.TabInfo tabInfo7 = null;
			ObjectPicker.TabInfo tabInfo8 = null;
			ObjectPicker.TabInfo tabInfo9 = null;
			ObjectPicker.TabInfo tabInfo10 = null;
			ObjectPicker.TabInfo tabInfo11 = null;
			ObjectPicker.TabInfo tabInfo12 = null;
			if (simDescription.ToddlerOrAbove)
			{
				if (!simDescription.Toddler)
				{
					text4 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Swimwear");
					text5 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Athletic");
					tabInfo5 = new ObjectPicker.TabInfo("shopping_clothing_swimwear_r2", text4, new List<ObjectPicker.RowInfo>());
					tabInfo6 = new ObjectPicker.TabInfo("shopping_clothing_athletic_r2", text5, new List<ObjectPicker.RowInfo>());
				}
				if (GameUtils.IsInstalled(ProductVersion.EP8))
				{
					text11 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Outerwear");
					tabInfo12 = new ObjectPicker.TabInfo("cas_clothing_i_outerwear", text11, new List<ObjectPicker.RowInfo>());
				}
			}
			if (simDescription.IsHorse)
			{
				text8 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Racing");
				tabInfo9 = new ObjectPicker.TabInfo("cas_acc_racing", text8, new List<ObjectPicker.RowInfo>());
				text9 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Jumping");
				tabInfo10 = new ObjectPicker.TabInfo("cas_acc_jumping", text9, new List<ObjectPicker.RowInfo>());
				text10 = Localization.LocalizeString("Ui/Caption/ObjectPicker:BridleOnly");
				tabInfo11 = new ObjectPicker.TabInfo("cas_acc_horse_bridles", text10, new List<ObjectPicker.RowInfo>());
			}
			SkillManager skillManager = actor.SkillManager;
			if (skillManager != null && skillManager.HasElement(SkillNames.MartialArts) && !simDescription.IsVisuallyPregnant)
			{
				headers[0].Width += 50;
				text6 = Localization.LocalizeString("Ui/Caption/ObjectPicker:MartialArts");
				tabInfo7 = new ObjectPicker.TabInfo("w_simple_martialarts_skill_s", text6, new List<ObjectPicker.RowInfo>());
			}
			if (actor.Occupation != null)
			{
				SimOutfit outfit2 = simDescription.GetOutfit(OutfitCategories.Career, 0);
				if (outfit2 != null)
				{
					headers[0].Width += 50;
					text7 = Localization.LocalizeString("Ui/Caption/ObjectPicker:Miscellaneous");
					tabInfo8 = new ObjectPicker.TabInfo("glb_i_options32", text7, new List<ObjectPicker.RowInfo>());
				}
			}
			string textLabel = Localization.LocalizeString("Ui/Caption/ObjectPicker:Career");
			if (!actor.IsFoal)
			{
				PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Everyday, text, tabInfo2, greyed);
			}
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Formalwear, text2, tabInfo3, greyed);
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Sleepwear, text3, tabInfo4, greyed);
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Swimwear, text4, tabInfo5, greyed);
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Athletic, text5, tabInfo6, greyed);
			if (tabInfo12 != null)
			{
				PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Outerwear, text11, tabInfo12, greyed);
			}
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.MartialArts, text6, tabInfo7, greyed);
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Career, textLabel, tabInfo8, greyed);
			PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Bridle, text10, tabInfo11, greyed);
			Racing racing = skillManager.GetElement(SkillNames.Racing) as Racing;
			if (racing != null && racing.HasRacingSaddleOutfit)
			{
				PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Racing, text8, tabInfo9, greyed);
			}
			Jumping jumping = skillManager.GetElement(SkillNames.Jumping) as Jumping;
			if (jumping != null && jumping.HasJumpOutfit)
			{
				PopulatePieMenuPickerWithCategoryOutfits(simDescription, resourceKey, tabInfo, OutfitCategories.Jumping, text9, tabInfo10, greyed);
			}
			listObjs.Add(tabInfo);
			if (tabInfo2.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo2);
			}
			if (tabInfo3.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo3);
			}
			if (tabInfo4.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo4);
			}
			if (tabInfo5 != null && tabInfo5.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo5);
			}
			if (tabInfo6 != null && tabInfo6.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo6);
			}
			if (tabInfo12 != null && tabInfo12.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo12);
			}
			if (tabInfo7 != null && tabInfo7.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo7);
			}
			if (tabInfo11 != null && tabInfo11.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo11);
			}
			if (tabInfo9 != null && tabInfo9.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo9);
			}
			if (tabInfo10 != null && tabInfo10.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo10);
			}
			if (tabInfo8 != null && tabInfo8.RowInfo.Count > 0)
			{
				listObjs.Add(tabInfo8);
			}
		}

		public static string GetChangeClothesInteractionName(Sim actor)
		{
			return Localization.LocalizeString(actor.IsFemale, "Gameplay/Objects/ShelvesStorage/Dresser/ChangeClothes:InteractionName");
		}

		public static int CountRevealingParts(SimOutfit outfit)
		{
			int num = 0;
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				if ((0x800000 & cASPart.CategoryFlags) != 0)
				{
					num++;
				}
			}
			return num;
		}

		public static bool ExtractOutfitUseDye(SimDescriptionCore description, SimBuilder builder)
		{
			bool flag = builder.Age == CASAgeGenderFlags.Elder;
			bool flag2 = false;
			GeneticColor[] hairColors = description.HairColors;
			GeneticColor[] facialHairColors = description.FacialHairColors;
			for (int i = 0; i < 4; i++)
			{
				if (description.HairColors[i].UseDye != flag)
				{
					hairColors[i].UseDye = flag;
					flag2 = true;
				}
				if (description.FacialHairColors[i].UseDye != flag)
				{
					facialHairColors[i].UseDye = flag;
					flag2 = true;
				}
			}
			if (flag2)
			{
				description.HairColors = hairColors;
				description.FacialHairColors = facialHairColors;
			}
			GeneticColor eyebrowColor = description.EyebrowColor;
			if (eyebrowColor.UseDye != flag)
			{
				eyebrowColor.UseDye = flag;
				description.EyebrowColor = eyebrowColor;
				flag2 = true;
			}
			return flag2;
		}

		public static bool ExtractOutfitHairColor(SimDescriptionCore description, SimBuilder builder)
		{
			bool result = false;
			Color[] array = ExtractHairColor(builder, BodyTypes.Hair);
			if (array != null && description.ActiveHairColors != array)
			{
				description.ActiveHairColors = array;
				result = true;
			}
			Color[] array2 = ExtractHairColor(builder, BodyTypes.Beard);
			if (array2 != null && description.ActiveFacialHairColors != array2)
			{
				description.ActiveFacialHairColors = array2;
				result = true;
			}
			Color[] array3 = ExtractEyebrowColor(builder);
			if (array3 != null && description.ActiveEyebrowColor != array3[0])
			{
				description.ActiveEyebrowColor = array3[0];
				result = true;
			}
			Color[] array4 = ExtractBodyHairColor(builder);
			if (array4 != null && description.ActiveBodyHairColor != array4[0])
			{
				description.ActiveBodyHairColor = array4[0];
				result = true;
			}
			SimDescription simDescription = description as SimDescription;
			if (simDescription != null)
			{
				HorseManager horseManager = simDescription.PetManager as HorseManager;
				if (horseManager != null)
				{
					Color[] array5 = ExtractHairColor(builder, BodyTypes.PetMane);
					if (array5 != null && horseManager.ActiveManeHairColors != array5)
					{
						horseManager.ActiveManeHairColors = array5;
						result = true;
					}
					Color[] array6 = ExtractHairColor(builder, BodyTypes.PetHooves);
					if (array6 != null && horseManager.ActiveHoofHairColors != array6)
					{
						horseManager.ActiveHoofHairColors = array6;
						result = true;
					}
					Color[] array7 = ExtractHairColor(builder, BodyTypes.PetTail);
					if (array7 != null && horseManager.ActiveTailHairColors != array7)
					{
						horseManager.ActiveTailHairColors = array7;
						result = true;
					}
					if (simDescription.IsUnicorn)
					{
						Color[] array8 = ExtractHairColor(builder, BodyTypes.PetBeard);
						if (array8 != null && horseManager.ActiveUnicornBeardHairColors != array8)
						{
							horseManager.ActiveUnicornBeardHairColors = array8;
							result = true;
						}
					}
				}
			}
			return result;
		}

		public static bool ExtractOutfitHairColorAndDyeUsage(SimDescriptionCore description, SimBuilder builder)
		{
			bool flag = false;
			flag |= ExtractOutfitUseDye(description, builder);
			return flag | ExtractOutfitHairColor(description, builder);
		}

		public static uint GetCompoundBlendRegions(CompoundBlend compoundBlend)
		{
			uint num = compoundBlend.Region;
			CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
			for (int i = 0; i < blends.Length; i++)
			{
				CompoundBlend.BlendInfo blendInfo = blends[i];
				FacialBlend facialBlend = new FacialBlend(blendInfo.key);
				if (facialBlend != null && blendInfo.amount != 0f)
				{
					num |= facialBlend.GetRegionFlags();
				}
			}
			return num;
		}

		public static ArrayList GetPresetBlendsForRegion(FacialBlend.PresetFacialRegions region, CASAgeGenderFlags species)
		{
			int count = CompoundBlends.Count;
			ArrayList arrayList = new ArrayList();
			for (int i = 0; i < count; i++)
			{
				CompoundBlend compoundBlend = CompoundBlends[i] as CompoundBlend;
				if (compoundBlend == null)
				{
					continue;
				}
				bool flag = true;
				if (GameUtils.IsInstalled(ProductVersion.EP5))
				{
					CASAgeGenderFlags cASAgeGenderFlags = (CASAgeGenderFlags)(compoundBlend.AgeGender & 0xCF00);
					flag = cASAgeGenderFlags == species;
					if (!flag && (species == CASAgeGenderFlags.Human || species == CASAgeGenderFlags.None))
					{
						flag = cASAgeGenderFlags == CASAgeGenderFlags.Human || cASAgeGenderFlags == CASAgeGenderFlags.None;
					}
				}
				if (region == (FacialBlend.PresetFacialRegions)compoundBlend.Region && flag)
				{
					arrayList.Add(compoundBlend);
				}
			}
			return arrayList;
		}

		public static void RandomizeFace(Sim sim)
		{
			SimOutfit.BlendInfo[] preSurgeryFacialBlends = sim.SimDescription.PreSurgeryFacialBlends;
			if (preSurgeryFacialBlends == null)
			{
				SaveFacialBlends(sim);
			}
			List<CASLogic.BlendAmount> randomFacialBlends = GetRandomFacialBlends();
			InjectBlends(sim, randomFacialBlends);
		}

		public static void RandomizeBody(Sim sim)
		{
			SimDescription simDescription = sim.SimDescription;
			if (simDescription.PreSurgeryBodyFitness == -1f)
			{
				simDescription.PreSurgeryBodyWeight = simDescription.Weight;
				simDescription.PreSurgeryBodyFitness = simDescription.Fitness;
			}
			simDescription.SetBodyShape(GetRandomExtremeValue(simDescription.Weight), GetRandomExtremeValue(simDescription.Fitness));
		}

		private static float GetRandomExtremeValue(float value)
		{
			if ((double)value > 0.9)
			{
				return RandomUtil.GetFloat(0f, 0.1f);
			}
			if ((double)value < 0.1)
			{
				return RandomUtil.GetFloat(0.9f, 1f);
			}
			if (RandomUtil.CoinFlip())
			{
				return RandomUtil.GetFloat(0.9f, 1f);
			}
			return RandomUtil.GetFloat(0f, 0.1f);
		}

		public static void SaveFacialBlends(Sim sim)
		{
			SimDescription simDescription = sim.SimDescription;
			SimBuilder simBuilder = new SimBuilder();
			simBuilder.UseCompression = true;
			simBuilder.Age = simDescription.Age;
			SetOutfit(simBuilder, sim.CurrentOutfit, simDescription);
			int num = 0;
			FacialBlend.PresetFacialRegions[] array = new FacialBlend.PresetFacialRegions[4]
			{
				FacialBlend.PresetFacialRegions.Eyes,
				FacialBlend.PresetFacialRegions.Nose,
				FacialBlend.PresetFacialRegions.Mouth,
				FacialBlend.PresetFacialRegions.Head
			};
			FacialBlend.PresetFacialRegions[] array2 = array;
			foreach (FacialBlend.PresetFacialRegions region in array2)
			{
				ArrayList presetBlendsForRegion = GetPresetBlendsForRegion(region, simDescription.AgeGenderSpecies);
				int count = presetBlendsForRegion.Count;
				for (int j = 0; j < count; j++)
				{
					CompoundBlend compoundBlend = presetBlendsForRegion[j] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
					for (int k = 0; k < blends.Length; k++)
					{
						CompoundBlend.BlendInfo blendInfo2 = blends[k];
						num++;
					}
				}
			}
			SimOutfit.BlendInfo[] array3 = new SimOutfit.BlendInfo[num];
			num = 0;
			FacialBlend.PresetFacialRegions[] array4 = array;
			foreach (FacialBlend.PresetFacialRegions region2 in array4)
			{
				ArrayList presetBlendsForRegion2 = GetPresetBlendsForRegion(region2, simDescription.AgeGenderSpecies);
				int count2 = presetBlendsForRegion2.Count;
				for (int m = 0; m < count2; m++)
				{
					CompoundBlend compoundBlend2 = presetBlendsForRegion2[m] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends2 = compoundBlend2.Blends;
					for (int n = 0; n < blends2.Length; n++)
					{
						CompoundBlend.BlendInfo blendInfo = blends2[n];
						array3[num].key = blendInfo.key;
						array3[num].amount = simBuilder.GetFacialBlend(blendInfo.key);
					}
				}
			}
			sim.SimDescription.PreSurgeryFacialBlends = array3;
		}

		public static void RestoreFace(Sim sim)
		{
			SimOutfit.BlendInfo[] preSurgeryFacialBlends = sim.SimDescription.PreSurgeryFacialBlends;
			if (preSurgeryFacialBlends != null)
			{
				List<CASLogic.BlendAmount> list = new List<CASLogic.BlendAmount>();
				int num = preSurgeryFacialBlends.Length;
				for (int i = 0; i < num; i++)
				{
					FacialBlend b = new FacialBlend(preSurgeryFacialBlends[i].key);
					CASLogic.BlendAmount item = new CASLogic.BlendAmount(b, preSurgeryFacialBlends[i].amount);
					list.Add(item);
				}
				InjectBlends(sim, list);
				sim.SimDescription.PreSurgeryFacialBlends = null;
			}
		}

		public static void RestoreBody(Sim sim)
		{
			SimDescription simDescription = sim.SimDescription;
			simDescription.SetBodyShape(simDescription.PreSurgeryBodyWeight, simDescription.PreSurgeryBodyFitness);
			simDescription.PreSurgeryBodyFitness = -1f;
			simDescription.PreSurgeryBodyWeight = -1f;
		}

		public static List<CASLogic.BlendAmount> GetRandomFacialBlends()
		{
			List<CASLogic.BlendAmount> list = new List<CASLogic.BlendAmount>();
			FacialBlend.PresetFacialRegions[] array = new FacialBlend.PresetFacialRegions[4]
			{
				FacialBlend.PresetFacialRegions.Eyes,
				FacialBlend.PresetFacialRegions.Nose,
				FacialBlend.PresetFacialRegions.Mouth,
				FacialBlend.PresetFacialRegions.Head
			};
			FacialBlend.PresetFacialRegions[] array2 = array;
			foreach (FacialBlend.PresetFacialRegions region in array2)
			{
				ArrayList presetBlendsForRegion = GetPresetBlendsForRegion(region, CASAgeGenderFlags.Human);
				int count = presetBlendsForRegion.Count;
				for (int j = 0; j < count; j++)
				{
					CompoundBlend compoundBlend = presetBlendsForRegion[j] as CompoundBlend;
					CompoundBlend.BlendInfo[] blends = compoundBlend.Blends;
					for (int k = 0; k < blends.Length; k++)
					{
						CompoundBlend.BlendInfo blendInfo = blends[k];
						FacialBlend b = new FacialBlend(blendInfo.key);
						float num = 0f;
						num = ((!(RandomUtil.GetFloat(0f, 1f) >= 0.5f)) ? RandomUtil.GetFloat(0f, 0.2f) : RandomUtil.GetFloat(0.8f, 1f));
						CASLogic.BlendAmount item = new CASLogic.BlendAmount(b, num);
						list.Add(item);
					}
				}
			}
			return list;
		}

		public static void InjectBlends(Sim sim, List<CASLogic.BlendAmount> blends)
		{
			SimDescription simDescription = sim.SimDescription;
			SimBuilder simBuilder = new SimBuilder();
			Dictionary<OutfitCategories, List<SimOutfit>> dictionary = new Dictionary<OutfitCategories, List<SimOutfit>>();
			simBuilder.UseCompression = true;
			simBuilder.Age = simDescription.Age;
			SetOutfit(simBuilder, sim.CurrentOutfit, simDescription);
			foreach (OutfitCategories value3 in Enum.GetValues(typeof(OutfitCategories)))
			{
				if ((value3 & OutfitCategories.CategoryMask) == 0)
				{
					continue;
				}
				dictionary[value3] = new List<SimOutfit>();
				foreach (SimOutfit outfit2 in simDescription.GetOutfits(value3))
				{
					SimOutfit simOutfit2 = outfit2;
					if (simDescription.IsMummy && outfit2.Parts.Length < 3)
					{
						simOutfit2 = OccultMummy.CreateMummyUniform(simDescription.Age, simDescription.Gender);
					}
					else
					{
						simBuilder.Clear();
						simBuilder.UseCompression = true;
						simBuilder.Age = simDescription.Age;
						SetOutfit(simBuilder, outfit2, simDescription);
						simBuilder.ClearBlends();
						foreach (CASLogic.BlendAmount blend in blends)
						{
							simBuilder.SetFacialBlend(blend.blend.GetKey(), blend.amount);
						}
						simBuilder.BuildModel(0);
						ResourceKey key = simBuilder.CacheOutfit("Surgery_" + simDescription.FullName + value3);
						simOutfit2 = new SimOutfit(key);
					}
					dictionary[value3].Add(simOutfit2);
				}
			}
			foreach (OutfitCategories value4 in Enum.GetValues(typeof(OutfitCategories)))
			{
				if ((value4 & OutfitCategories.CategoryMask) == 0)
				{
					continue;
				}
				int outfitCount = simDescription.GetOutfitCount(value4);
				if (value4 == OutfitCategories.Special)
				{
					uint[] array = new uint[outfitCount];
					for (int i = 0; i < outfitCount; i++)
					{
						array[i] = simDescription.GetSpecialOutfitKeyForIndex(i);
						if (array[i] != 0)
						{
							simDescription.RemoveSpecialOutfit(array[i]);
						}
					}
					List<SimOutfit> value;
					if (!dictionary.TryGetValue(value4, out value))
					{
						continue;
					}
					int num = 0;
					foreach (SimOutfit item in value)
					{
						if (array[num] != 0)
						{
							simDescription.AddSpecialOutfit(item, array[num]);
							Simulator.Sleep(0u);
						}
						num++;
					}
					continue;
				}
				for (int j = 0; j < outfitCount; j++)
				{
					simDescription.GetOutfit(value4, 0);
					simDescription.RemoveOutfit(value4, 0, true);
				}
				List<SimOutfit> value2;
				if (!dictionary.TryGetValue(value4, out value2))
				{
					continue;
				}
				foreach (SimOutfit item2 in value2)
				{
					simDescription.AddOutfit(item2, value4, false);
					Simulator.Sleep(0u);
				}
			}
			SimOutfit outfit = simDescription.GetOutfit(OutfitCategories.Everyday, 0);
			simBuilder.Clear();
			simBuilder.UseCompression = true;
			simBuilder.Age = simDescription.Age;
			SetOutfit(simBuilder, outfit, simDescription);
			Simulator.Sleep(0u);
			simBuilder.BuildModel(0);
			Simulator.Sleep(0u);
			simBuilder.Dispose();
			sim.SwitchToOutfitWithoutSpin(Sim.ClothesChangeReason.Force, OutfitCategories.Everyday, true);
		}

		public static bool FixOutfit(SimOutfit outfit, SimFixes simFixes)
		{
			Hashtable hashtable = new Hashtable();
			bool result = false;
			if ((simFixes & SimFixes.FacialBlends) == SimFixes.FacialBlends)
			{
				SimOutfit.BlendInfo[] blends = outfit.Blends;
				for (int i = 0; i < blends.Length; i++)
				{
					SimOutfit.BlendInfo blendInfo = blends[i];
					FacialBlend facialBlend = new FacialBlend(blendInfo.key);
					if (facialBlend.GetKey() != ResourceKey.kInvalidResourceKey && (!hashtable.Contains(blendInfo.key) || Math.Abs((float)hashtable[blendInfo.key]) < Math.Abs(blendInfo.amount)))
					{
						hashtable[blendInfo.key] = blendInfo.amount;
					}
					else
					{
						result = true;
					}
				}
			}
			CASPart[] parts = outfit.Parts;
			for (int j = 0; j < parts.Length; j++)
			{
				CASPart cASPart = parts[j];
				string text = outfit.GetPartPreset(cASPart.Key);
				bool flag = false;
				if (string.IsNullOrEmpty(text))
				{
					text = CASUtils.PartDataGetMedatorPreset(cASPart.Key);
				}
				KeyValuePair<string, Dictionary<string, Complate>> presetEntryFromPresetString = GetPresetEntryFromPresetString(text);
				if (presetEntryFromPresetString.Value == null)
				{
					continue;
				}
				foreach (KeyValuePair<string, Complate> item in presetEntryFromPresetString.Value)
				{
					Complate value = item.Value;
					if ((simFixes & SimFixes.FlatColor) == SimFixes.FlatColor)
					{
						if (value.Name == "Flat Color" || value.Key == ResourceKey.CreateXMLKey("Flat Color", 0u))
						{
							value.SetFilename("Materials\\Miscellaneous\\solidColor_1");
							flag = true;
						}
						Complate.Variable[] variables = value.Variables;
						foreach (Complate.Variable variable in variables)
						{
							if (!(variable.Type != Complate.Variable.Types.Pattern))
							{
								string text2 = variable.Value.Substring(variable.Value.LastIndexOf('\\') + 1);
								if (text2 == "Flat Color")
								{
									value[variable.Name] = "Materials\\Miscellaneous\\solidColor_1";
									flag = true;
								}
							}
						}
					}
					if ((simFixes & SimFixes.ChannelCount) != SimFixes.ChannelCount)
					{
						continue;
					}
					string preset = CASUtils.PartDataGetDefaultPreset(cASPart.Key);
					KeyValuePair<string, Dictionary<string, Complate>> presetEntryFromPresetString2 = GetPresetEntryFromPresetString(preset);
					int numPatternsInPart = CompositorUtil.GetNumPatternsInPart(presetEntryFromPresetString2);
					int l = 0;
					char c = 'A';
					for (; l < 4; l++)
					{
						string index = "Pattern " + c + " Enabled";
						string text3 = value[index];
						if (!string.IsNullOrEmpty(text3))
						{
							if (text3.ToLower() == "true")
							{
								if (l >= numPatternsInPart)
								{
									value[index] = "False";
									flag = true;
								}
							}
							else if (l < numPatternsInPart)
							{
								value[index] = "True";
								flag = true;
							}
						}
						c = (char)(c + 1);
					}
				}
				if (flag)
				{
					result = true;
					string presetStringFromPresetEntry = GetPresetStringFromPresetEntry(presetEntryFromPresetString);
					outfit.SetPartPreset(cASPart.Key, presetStringFromPresetEntry);
				}
			}
			return result;
		}

		public static bool TestOutfit(SimBuilder builder, SimOutfit outfit, string name)
		{
			builder.Clear();
			SetOutfit(builder, outfit, null);
			Hashtable hashtable = new Hashtable();
			SimOutfit.BlendInfo[] blends = outfit.Blends;
			for (int i = 0; i < blends.Length; i++)
			{
				SimOutfit.BlendInfo blendInfo = blends[i];
				FacialBlend facialBlend = new FacialBlend(blendInfo.key);
				if (!(facialBlend.GetKey() == ResourceKey.kInvalidResourceKey) && !hashtable.Contains(blendInfo.key))
				{
					hashtable.Add(blendInfo.key, null);
				}
			}
			CASPart[] parts = outfit.Parts;
			for (int j = 0; j < parts.Length; j++)
			{
				CASPart part = parts[j];
				if (part.Key == ResourceKey.kInvalidResourceKey)
				{
					continue;
				}
				CASAgeGenderFlags cASAgeGenderFlags = outfit.AgeGenderSpecies & CASAgeGenderFlags.AgeMask;
				CASAgeGenderFlags cASAgeGenderFlags2 = outfit.AgeGenderSpecies & CASAgeGenderFlags.GenderMask;
				CASUtils.PartDataGetName(part.Key);
				CASAgeGenderFlags cASAgeGenderFlag = part.Age & cASAgeGenderFlags;
				CASAgeGenderFlags cASAgeGenderFlag2 = part.Gender & cASAgeGenderFlags2;
				KeyValuePair<string, Dictionary<string, Complate>> preset = (KeyValuePair<string, Dictionary<string, Complate>>)builder.GetDesignPresetEntry(part);
				int numPatternsInPart = CompositorUtil.GetNumPatternsInPart(preset);
				Complate value;
				if (!preset.Value.TryGetValue(preset.Key, out value))
				{
					continue;
				}
				foreach (KeyValuePair<string, Complate> item in preset.Value)
				{
					Complate value2 = item.Value;
					string value3 = value[item.Key + " Enabled"];
					bool result = false;
					if (bool.TryParse(value3, out result) && result && value2.Name != preset.Key && value2.Name.ToLower() != "none")
					{
						PatternNames.Contains(value2.Name);
					}
				}
				Complate.Variable[] variables = value.Variables;
				foreach (Complate.Variable variable in variables)
				{
					if (variable.Type != Complate.Variable.Types.Pattern)
					{
						continue;
					}
					string text = variable[Complate.kEnabledAttribute];
					if (!(text != string.Empty))
					{
						continue;
					}
					text = value[text];
					bool result2 = false;
					if (bool.TryParse(text, out result2) && result2)
					{
						string text2 = variable.Value.Substring(variable.Value.LastIndexOf('\\') + 1);
						if (text2.ToLower() != "none")
						{
							PatternNames.Contains(text2);
						}
					}
				}
				if (part.BodyType == BodyTypes.Hair)
				{
					preset.Key.ToLower().Contains("hairuniversal");
				}
				if (part.BodyType == BodyTypes.Glasses)
				{
					preset.Key.ToLower().Contains("glasses");
				}
				string preset2 = CASUtils.PartDataGetDefaultPreset(part.Key);
				KeyValuePair<string, Dictionary<string, Complate>> presetEntryFromPresetString = GetPresetEntryFromPresetString(preset2);
				int numPatternsInPart2 = CompositorUtil.GetNumPatternsInPart(presetEntryFromPresetString);
			}
			return true;
		}

		private static bool TestForProperNakedHair(SimDescription desc, string descName)
		{
			CASPart cASPart = default(CASPart);
			CASPart cASPart2 = default(CASPart);
			CASPart part = default(CASPart);
			object[] array = desc.GetOutfits(OutfitCategories.Naked).ToArray();
			if (array == null || array.Length == 0)
			{
				return false;
			}
			object[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				SimOutfit simOutfit = (SimOutfit)array2[i];
				CASPart[] parts = simOutfit.Parts;
				for (int j = 0; j < parts.Length; j++)
				{
					CASPart cASPart3 = parts[j];
					if (cASPart3.BodyType == BodyTypes.Hair)
					{
						cASPart = cASPart3;
					}
				}
			}
			if (desc.PropagateHairStyle)
			{
				ArrayList outfits = desc.GetOutfits(OutfitCategories.Everyday);
				foreach (SimOutfit item in outfits)
				{
					CASPart[] parts2 = item.Parts;
					for (int k = 0; k < parts2.Length; k++)
					{
						CASPart part2 = parts2[k];
						if (part2.BodyType == BodyTypes.Hair)
						{
							cASPart2 = new CASPart(GetNakedKey(part2));
							break;
						}
					}
				}
			}
			else
			{
				OutfitCategories[] array3 = new OutfitCategories[6]
				{
					OutfitCategories.Career,
					OutfitCategories.Formalwear,
					OutfitCategories.Athletic,
					OutfitCategories.Swimwear,
					OutfitCategories.Sleepwear,
					OutfitCategories.Everyday
				};
				OutfitCategories[] array4 = array3;
				foreach (OutfitCategories category in array4)
				{
					object[] array5 = desc.GetOutfits(category).ToArray();
					foreach (object obj in array5)
					{
						SimOutfit simOutfit3 = obj as SimOutfit;
						CASPart[] parts3 = simOutfit3.Parts;
						for (int n = 0; n < parts3.Length; n++)
						{
							CASPart cASPart4 = parts3[n];
							if (cASPart4.BodyType == BodyTypes.Hair)
							{
								part = cASPart4;
								if ((cASPart4.CategoryFlags & 1) != 0)
								{
									cASPart2 = cASPart4;
									break;
								}
							}
						}
					}
				}
			}
			if (cASPart2.Key == ResourceKey.kInvalidResourceKey)
			{
				cASPart2 = new CASPart(GetNakedKey(part));
			}
			if (cASPart2.Key != cASPart.Key)
			{
				cASPart.Key.ToString();
				cASPart2.Key.ToString();
				return false;
			}
			return true;
		}

		private static bool TestSimDescription(SimBuilder builder, SimDescription desc, string descName)
		{
			TestForProperNakedHair(desc, descName);
			foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
			{
				int num = 0;
				object obj = desc.GetCurrentOutfits()[value];
				if (obj == null)
				{
					switch (value)
					{
					}
					continue;
				}
				foreach (SimOutfit item in obj as ArrayList)
				{
					string name = descName + "." + value.ToString() + "#" + num;
					int num2 = 2;
					if (item != null)
					{
						CASAgeGenderFlags cASAgeGenderFlags = item.AgeGenderSpecies & CASAgeGenderFlags.AgeMask;
						CASAgeGenderFlags cASAgeGenderFlags2 = item.AgeGenderSpecies & CASAgeGenderFlags.GenderMask;
						CASAgeGenderFlags cASAgeGenderFlag = cASAgeGenderFlags & desc.Age;
						CASAgeGenderFlags age = desc.Age;
						CASAgeGenderFlags cASAgeGenderFlag2 = cASAgeGenderFlags2 & desc.Gender;
						CASAgeGenderFlags gender = desc.Gender;
						if (!(Math.Abs(item.HairBaseColor.x * 255f - (float)(int)desc.ActiveHairColors[0].Red) > 0.1f) && !(Math.Abs(item.HairBaseColor.y * 255f - (float)(int)desc.ActiveHairColors[0].Green) > 0.1f))
						{
							Math.Abs(item.HairBaseColor.z * 255f - (float)(int)desc.ActiveHairColors[0].Blue);
							float num3 = 0.1f;
						}
						TestOutfit(builder, item, name);
					}
					num++;
				}
			}
			return true;
		}

		public static void ReportBrokenOutfits(OutfitSources outfitSources)
		{
			Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(() =>
			{
				SimBuilder builder = new SimBuilder();
				if ((outfitSources & OutfitSources.Uniforms) != 0)
				{
					KeySearch keySearch = new KeySearch(39769844u);
					foreach (ResourceKey item in keySearch)
					{
						string name = item.ToString();
						SimOutfit simOutfit = new SimOutfit(item);
						if (!(simOutfit.Key == ResourceKey.kInvalidResourceKey) && simOutfit.GetComponents() != ulong.MaxValue)
						{
							TestOutfit(builder, simOutfit, name);
						}
					}
				}
				if ((outfitSources & OutfitSources.WorldSims) != 0)
				{
					foreach (Household sHousehold in Household.sHouseholdList)
					{
						foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
						{
							TestSimDescription(builder, allSimDescription, allSimDescription.FullName);
						}
					}
				}
				if ((outfitSources & OutfitSources.HouseholdBinSims) != 0)
				{
					foreach (IExportBinContents exportBinContent in BinModel.Singleton.ExportBinContents)
					{
						ExportBinContents exportBinContents = exportBinContent as ExportBinContents;
						if (exportBinContents != null)
						{
							switch (exportBinContents.Type)
							{
							case ExportBinType.Household:
							case ExportBinType.HouseholdLot:
							{
								if (!exportBinContents.IsLoaded())
								{
									exportBinContents.Import(true);
								}
								Household household = exportBinContents.Household;
								if (household != null)
								{
									foreach (SimDescription allSimDescription2 in household.AllSimDescriptions)
									{
										TestSimDescription(builder, allSimDescription2, allSimDescription2.FullName);
									}
								}
								break;
							}
							}
						}
					}
				}
				if ((outfitSources & OutfitSources.SimBinSims) != 0)
				{
					ResKeyTable importedSimResourceKeys = DownloadContent.GetImportedSimResourceKeys(false);
					SimDescription simDescription = new SimDescription();
					foreach (ResourceKey item2 in importedSimResourceKeys)
					{
						ResourceKeyContentCategory category = ResourceKeyContentCategory.kInstalled;
						if (DownloadContent.ImportSimDescription(item2, simDescription, ref category) && simDescription != null)
						{
							string descName = (string.IsNullOrEmpty(simDescription.FirstName) ? item2.ToString() : simDescription.FullName);
							TestSimDescription(builder, simDescription, descName);
						}
					}
				}
				SimpleMessageDialog.Show("ReportBroken Outfits", "Complete!", ModalDialog.PauseMode.PauseSimulator);
			}));
		}

		public static void ValidatePetCoat(SimBuilder builder, string location)
		{
		}

		public static ResourceKey ResourceKeyFromBaseKeyAndLayer(ResourceKey baseKey, uint layer)
		{
			uint num = (baseKey.GroupId & 0xFF000000u) | (layer & 0xFFFFFF);
			return new ResourceKey(baseKey.InstanceId, baseKey.TypeId, num);
		}

		public static ResourceKey BaseKeyFromResourceKey(ResourceKey key)
		{
			uint num = key.GroupId & 0xFF000000u;
			return new ResourceKey(key.InstanceId, key.TypeId, num);
		}

		public static uint LayerFromResourceKey(ResourceKey key)
		{
			return key.GroupId & 0xFFFFFF;
		}

		public static uint GetCASPartLayer(CASPart part)
		{
			return LayerFromResourceKey(part.Key);
		}

		public static void SetCASPartLayer(ref CASPart part, uint layer)
		{
			part.Key = ResourceKeyFromBaseKeyAndLayer(BaseKeyFromResourceKey(part.Key), layer);
		}

		public static void SetOutfitWithSourceMask(SimBuilder builder, SimOutfit outfit, SimDescriptionCore simDesc, ulong sourceComponentMask, ulong uniformComponentMask)
		{
			CASPart[] array = new CASPart[builder.Parts.Count];
			builder.Parts.CopyTo(array, 0);
			CASPart[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				CASPart part = array2[i];
				if ((sourceComponentMask & (ulong)(1L << (int)part.BodyType)) == 0 && sourceComponentMask != ulong.MaxValue)
				{
					builder.RemovePart(part);
				}
			}
			SetOutfit(builder, outfit, simDesc, uniformComponentMask);
		}

		public static void SynchronizeSimAndBuilderHairColorToOutfit(SimOutfit outfit, SimDescriptionCore descCore, SimBuilder builder)
		{
			descCore.InitHairColors(outfit);
			CASPart[] parts = outfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				if (BodyTypeCategoryUtils.IsTypeHair(cASPart.BodyType))
				{
					CASLogic.ExecuteUpdateHairColors(cASPart.BodyType, builder, descCore);
				}
			}
		}

		public static OutfitCategories GetHumanPrimaryOutfitCategories()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP8))
			{
				return (OutfitCategories)262462u;
			}
			return OutfitCategories.PrimaryCategories;
		}
	}
}
