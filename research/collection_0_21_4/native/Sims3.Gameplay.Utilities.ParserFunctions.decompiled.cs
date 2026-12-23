using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Utilities;

public class ParserFunctions
{
	private const string kMaterialDelimiter = ":";

	private const string kGeometryStateDelimiter = "#";

	private const string kProductVersionDelimiter = ";";

	public static readonly char[] kDelimiterArray = new char[2] { '#', ':' };

	private static Dictionary<Type, EnumParser> sCaseSensitiveEnumParsers = new Dictionary<Type, EnumParser>();

	private static Dictionary<Type, EnumParser> sCaseInsensitiveEnumParsers = new Dictionary<Type, EnumParser>();

	public static ulong ParseHex(string entry)
	{
		ulong result = 0uL;
		if (GetHexChars(entry, out var result2))
		{
			result = ulong.Parse(result2, NumberStyles.HexNumber);
		}
		else
		{
			string.IsNullOrEmpty(entry);
		}
		return result;
	}

	private static bool GetHexChars(string value, out string result)
	{
		bool flag = false;
		if (value.StartsWith("0x"))
		{
			result = value.Remove(0, 2);
			char[] array = result.ToCharArray();
			foreach (char value2 in array)
			{
				if ("0123456789abcdefABCDEF".IndexOf(value2) == -1)
				{
					flag = true;
					break;
				}
			}
		}
		else
		{
			result = null;
			flag = true;
		}
		return !flag;
	}

	public static int ParseInt(string entry, int failureValue)
	{
		if (!int.TryParse(entry, out var result))
		{
			string.IsNullOrEmpty(entry);
			return failureValue;
		}
		return result;
	}

	public static uint ParseUInt(string entry, uint failureValue)
	{
		if (!uint.TryParse(entry, out var result))
		{
			if (GetHexChars(entry, out var result2))
			{
				result = uint.Parse(result2, NumberStyles.HexNumber);
			}
			else
			{
				result = failureValue;
				string.IsNullOrEmpty(entry);
			}
		}
		return result;
	}

	public static ulong ParseUlong(string entry, ulong failureValue)
	{
		if (!ulong.TryParse(entry, out var result))
		{
			if (GetHexChars(entry, out var result2))
			{
				return ulong.Parse(result2, NumberStyles.HexNumber);
			}
			string.IsNullOrEmpty(entry);
			return failureValue;
		}
		return result;
	}

	public static long ParseLong(string entry, long failureValue)
	{
		if (!long.TryParse(entry, out var result))
		{
			string.IsNullOrEmpty(entry);
			return failureValue;
		}
		return result;
	}

	public static float ParseFloat(string entry, float failureValue)
	{
		if (!float.TryParse(entry, out var result))
		{
			result = failureValue;
			string.IsNullOrEmpty(entry);
		}
		return result;
	}

	public static ushort ParseUShort(string entry, ushort failureValue)
	{
		if (!ushort.TryParse(entry, out var result))
		{
			if (GetHexChars(entry, out var result2))
			{
				result = ushort.Parse(result2, NumberStyles.HexNumber);
			}
			else
			{
				result = failureValue;
				string.IsNullOrEmpty(entry);
			}
		}
		return result;
	}

	public static bool ParseBool(string entry)
	{
		if (!bool.TryParse(entry, out var result))
		{
			string.IsNullOrEmpty(entry);
		}
		return result;
	}

	public static bool TryParseCommaSeparatedList<T>(string names, out List<T> list, T defaultParameter) where T : struct
	{
		bool result = true;
		list = new List<T>();
		if (names == null)
		{
			return true;
		}
		names = names.Replace(" ", string.Empty);
		string[] array = names.Split(',');
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (!string.IsNullOrEmpty(text))
			{
				if (!TryParseEnum(text, out var value, defaultParameter, ignoreCase: true))
				{
					result = false;
				}
				list.Add(value);
			}
		}
		return result;
	}

	public static bool TryParseCommaSeparatedListContainingNegations<T>(string names, out List<Pair<T, bool>> list, T defaultParameter) where T : struct
	{
		bool result = true;
		list = new List<Pair<T, bool>>();
		if (names == null)
		{
			return true;
		}
		names = names.Replace(" ", "");
		string[] array = names.Split(',');
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (!(text == ""))
			{
				bool b = true;
				string text2 = text;
				if (text2[0] == '~')
				{
					b = false;
					text2 = text2.Substring(1);
				}
				if (!TryParseEnum(text2, out var value, defaultParameter, ignoreCase: true))
				{
					result = false;
				}
				list.Add(new Pair<T, bool>(value, b));
			}
		}
		return result;
	}

	public static bool ParseDelimitedInt(string csl, char delimiter, out List<int> list)
	{
		list = new List<int>();
		if (csl == null || csl.Length == 0)
		{
			return false;
		}
		csl = csl.Replace(" ", "");
		string[] array = csl.Split(delimiter);
		string[] array2 = array;
		foreach (string entry in array2)
		{
			list.Add(ParseInt(entry, 0));
		}
		return true;
	}

	public static bool ParseSemicolonSeparatedInt(string scsl, out List<int> list)
	{
		return ParseDelimitedInt(scsl, ';', out list);
	}

	public static bool ParseCommaSeperatedInt(string csl, out List<int> list)
	{
		return ParseDelimitedInt(csl, ',', out list);
	}

	public static bool ParseCommaSeperatedFloat(string csl, out List<float> list)
	{
		list = new List<float>();
		if (csl == null || csl.Length == 0)
		{
			return false;
		}
		csl = csl.Replace(" ", "");
		string[] array = csl.Split(',');
		string[] array2 = array;
		foreach (string entry in array2)
		{
			list.Add(ParseFloat(entry, 0f));
		}
		return true;
	}

	public static bool ParseDelimitedString(string names, char delimiter, out string[] list, bool removeWhiteSpaces)
	{
		if (!string.IsNullOrEmpty(names))
		{
			if (removeWhiteSpaces)
			{
				names = names.Replace(" ", "");
				names = names.Replace("\n", "");
				names = names.Replace("\t", "");
				names = names.Replace("\r", "");
			}
			list = names.Split(delimiter);
			return true;
		}
		list = null;
		return false;
	}

	public static bool ParseCommaSeparatedString(string names, out string[] list)
	{
		return ParseCommaSeparatedString(names, out list, removeWhiteSpaces: true);
	}

	public static bool ParseCommaSeparatedString(string names, out string[] list, bool removeWhiteSpaces)
	{
		return ParseDelimitedString(names, ',', out list, removeWhiteSpaces);
	}

	public static bool ParseSemicolonSeparatedString(string names, out string[] list)
	{
		return ParseSemicolonSeparatedString(names, out list, removeWhiteSpaces: true);
	}

	public static bool ParseSemicolonSeparatedString(string names, out string[] list, bool removeWhiteSpaces)
	{
		return ParseDelimitedString(names, ';', out list, removeWhiteSpaces);
	}

	public static bool TryParseEnum<T>(string name, out T value, T defaultValue) where T : struct
	{
		if (TryParseEnumType(typeof(T), name, out var value2, ignoreCase: false))
		{
			value = (T)value2;
			return true;
		}
		string.IsNullOrEmpty(name);
		value = defaultValue;
		return false;
	}

	public static bool TryParseEnum<T>(string name, out T value, T defaultValue, bool ignoreCase) where T : struct
	{
		if (TryParseEnumType(typeof(T), name, out var value2, ignoreCase))
		{
			value = (T)value2;
			return true;
		}
		string.IsNullOrEmpty(name);
		value = defaultValue;
		return false;
	}

	public static bool TryParseEnumType(Type type, string name, out object value, bool ignoreCase)
	{
		Dictionary<Type, EnumParser> dictionary = (ignoreCase ? sCaseInsensitiveEnumParsers : sCaseSensitiveEnumParsers);
		if (!dictionary.TryGetValue(type, out var value2))
		{
			value2 = new EnumParser(type, ignoreCase);
			dictionary.Add(type, value2);
		}
		return value2.TryParse(name, out value);
	}

	public static bool EnumContainsValueType(Type type, object value, bool ignoreCase)
	{
		Dictionary<Type, EnumParser> dictionary = (ignoreCase ? sCaseInsensitiveEnumParsers : sCaseSensitiveEnumParsers);
		if (!dictionary.TryGetValue(type, out var value2))
		{
			value2 = new EnumParser(type, ignoreCase);
			dictionary.Add(type, value2);
		}
		return value2.ContainsValue(value);
	}

	public static float ParseTime(string text)
	{
		string[] array = text.Split(':');
		float num = float.Parse(array[0]);
		if (array.Length == 2)
		{
			array[1] = array[1].ToUpper();
			num += float.Parse(array[1].Substring(0, 2)) / 60f;
			if (array[1].Length == 4)
			{
				if (array[1].Substring(2).Equals("PM") && num != 12f)
				{
					num += 12f;
				}
				else if (array[1].Substring(2).Equals("AM"))
				{
					num %= 12f;
				}
			}
		}
		if (num < 0f || num >= 24f)
		{
			return 0f;
		}
		return num;
	}

	public static CASAgeGenderFlags ParseAgeRestrictions(XmlDbRow dr, string ageColumn)
	{
		CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
		string text = dr.GetString(ageColumn);
		if (!text.Contains("B"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Baby;
		}
		if (!text.Contains("P"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Toddler;
		}
		if (!text.Contains("C"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Child;
		}
		if (!text.Contains("T"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Teen;
		}
		if (!text.Contains("Y"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.YoungAdult;
		}
		if (!text.Contains("A"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Adult;
		}
		if (!text.Contains("E"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Elder;
		}
		return cASAgeGenderFlags;
	}

	public static CASAgeGenderFlags ParseAllowableAges(XmlDbRow dr, string ageColumn)
	{
		string text = dr.GetString(ageColumn);
		CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
		if (text.Contains("B"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Baby;
		}
		if (text.Contains("P"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Toddler;
		}
		if (text.Contains("C"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Child;
		}
		if (text.Contains("T"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Teen;
		}
		if (text.Contains("Y"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.YoungAdult;
		}
		if (text.Contains("A"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Adult;
		}
		if (text.Contains("E"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Elder;
		}
		return cASAgeGenderFlags;
	}

	public static CASAgeGenderFlags ParseAgeFromStringArray(string[] agesAllowed)
	{
		CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
		for (int i = 0; i < agesAllowed.Length; i++)
		{
			switch (agesAllowed[i])
			{
			case "B":
				cASAgeGenderFlags |= CASAgeGenderFlags.Baby;
				break;
			case "P":
				cASAgeGenderFlags |= CASAgeGenderFlags.Toddler;
				break;
			case "C":
				cASAgeGenderFlags |= CASAgeGenderFlags.Child;
				break;
			case "T":
				cASAgeGenderFlags |= CASAgeGenderFlags.Teen;
				break;
			case "Y":
				cASAgeGenderFlags |= CASAgeGenderFlags.YoungAdult;
				break;
			case "A":
				cASAgeGenderFlags |= CASAgeGenderFlags.Adult;
				break;
			case "E":
				cASAgeGenderFlags |= CASAgeGenderFlags.Elder;
				break;
			}
		}
		return cASAgeGenderFlags;
	}

	public static CASAgeGenderFlags ParseAgeGenderFlags(string ageGenderFlagString)
	{
		CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.None;
		if (ageGenderFlagString.Contains("B"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Baby;
		}
		if (ageGenderFlagString.Contains("P"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Toddler;
		}
		if (ageGenderFlagString.Contains("C"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Child;
		}
		if (ageGenderFlagString.Contains("T"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Teen;
		}
		if (ageGenderFlagString.Contains("Y"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.YoungAdult;
		}
		if (ageGenderFlagString.Contains("A"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Adult;
		}
		if (ageGenderFlagString.Contains("E"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Elder;
		}
		if (ageGenderFlagString.Contains("M"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Male;
		}
		if (ageGenderFlagString.Contains("F"))
		{
			cASAgeGenderFlags |= CASAgeGenderFlags.Female;
		}
		return cASAgeGenderFlags;
	}

	public static CASAGSAvailabilityFlags ParseAgeSpeciesRestrictions(XmlDbRow dr, string ageSpeciesColumn)
	{
		string ageSpeciesAllowedCSVs = dr.GetString(ageSpeciesColumn);
		return ParseAgeSpeciesRestrictions(ageSpeciesAllowedCSVs);
	}

	public static CASAGSAvailabilityFlags ParseAgeSpeciesRestrictions(string ageSpeciesAllowedCSVs)
	{
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.None;
		if (!ParseCommaSeparatedString(ageSpeciesAllowedCSVs, out var list, removeWhiteSpaces: true))
		{
			return cASAGSAvailabilityFlags;
		}
		List<string> list2 = new List<string>(list);
		if (!list2.Contains("Human"))
		{
			if (!list2.Contains("B"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanBaby;
			}
			if (!list2.Contains("P"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanToddler;
			}
			if (!list2.Contains("C"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanChild;
			}
			if (!list2.Contains("T"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanTeen;
			}
			if (!list2.Contains("Y"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanYoungAdult;
			}
			if (!list2.Contains("A"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanAdult;
			}
			if (!list2.Contains("E"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanElder;
			}
		}
		if (!list2.Contains("Animals"))
		{
			if (!list2.Contains("Horses"))
			{
				if (!list2.Contains("CH"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseChild;
				}
				if (!list2.Contains("AH"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseAdult;
				}
				if (!list2.Contains("EH"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseElder;
				}
			}
			if (!list2.Contains("Cats"))
			{
				if (!list2.Contains("CC"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatChild;
				}
				if (!list2.Contains("AC"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatAdult;
				}
				if (!list2.Contains("EC"))
				{
					cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatElder;
				}
			}
			if (!list2.Contains("AllDogs"))
			{
				if (!list2.Contains("Dogs"))
				{
					if (!list2.Contains("CD"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogChild;
					}
					if (!list2.Contains("AD"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogAdult;
					}
					if (!list2.Contains("ED"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogElder;
					}
				}
				if (!list2.Contains("LittleDogs"))
				{
					if (!list2.Contains("CL"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogChild;
					}
					if (!list2.Contains("AL"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogAdult;
					}
					if (!list2.Contains("EL"))
					{
						cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogElder;
					}
				}
			}
			if (!list2.Contains("Raccoons") && !list2.Contains("AR"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Raccoon;
			}
			if (!list2.Contains("Deer") && !list2.Contains("AB"))
			{
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Deer;
			}
		}
		return cASAGSAvailabilityFlags;
	}

	public static CASAGSAvailabilityFlags ParseAllowableAgeSpecies(XmlDbRow dr, string ageSpeciesColumn)
	{
		string ageSpeciesAllowedCSVs = dr.GetString(ageSpeciesColumn);
		return ParseAllowableAgeSpecies(ageSpeciesAllowedCSVs);
	}

	public static CASAGSAvailabilityFlags ParseAllowableAgeSpecies(string ageSpeciesAllowedCSVs)
	{
		if (!ParseCommaSeparatedString(ageSpeciesAllowedCSVs, out var list, removeWhiteSpaces: true))
		{
			return CASAGSAvailabilityFlags.None;
		}
		return ParseAllowableAgeSpecies(list);
	}

	public static CASAGSAvailabilityFlags ParseAllowableAgeSpecies(string[] ageSpeciesAllowedArray)
	{
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.None;
		List<string> list = new List<string>(ageSpeciesAllowedArray);
		foreach (string item in list)
		{
			switch (item)
			{
			case "B":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanBaby;
				break;
			case "P":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanToddler;
				break;
			case "C":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanChild;
				break;
			case "T":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanTeen;
				break;
			case "Y":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanYoungAdult;
				break;
			case "A":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanAdult;
				break;
			case "E":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanElder;
				break;
			case "CH":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseChild;
				break;
			case "AH":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseAdult;
				break;
			case "EH":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HorseElder;
				break;
			case "CC":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatChild;
				break;
			case "AC":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatAdult;
				break;
			case "EC":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.CatElder;
				break;
			case "CD":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogChild;
				break;
			case "AD":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogAdult;
				break;
			case "ED":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.DogElder;
				break;
			case "CL":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogChild;
				break;
			case "AL":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogAdult;
				break;
			case "EL":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.LittleDogElder;
				break;
			case "AB":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Deer;
				break;
			case "AR":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.Raccoon;
				break;
			case "Horses":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllHorsesMask;
				break;
			case "Cats":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllCatsMask;
				break;
			case "Dogs":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllDogsMask;
				break;
			case "LittleDogs":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllLittleDogsMask;
				break;
			case "AllDogs":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllDogsMask | CASAGSAvailabilityFlags.AllLittleDogsMask;
				break;
			case "Animals":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllAnimalsMask;
				break;
			case "Human":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.HumanAgeMask;
				break;
			case "Pet":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.AllDomesticAnimalsMask;
				break;
			case "All":
				cASAGSAvailabilityFlags |= CASAGSAvailabilityFlags.All;
				break;
			}
		}
		return cASAGSAvailabilityFlags;
	}

	public static string AGSAvailabilityFlagToString(CASAGSAvailabilityFlags cagsFlag)
	{
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanBaby) != 0)
		{
			return "B";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanToddler) != 0)
		{
			return "P";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanChild) != 0)
		{
			return "C";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanTeen) != 0)
		{
			return "T";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanYoungAdult) != 0)
		{
			return "Y";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanAdult) != 0)
		{
			return "A";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanElder) != 0)
		{
			return "E";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseChild) != 0)
		{
			return "CH";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseAdult) != 0)
		{
			return "AH";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseElder) != 0)
		{
			return "EH";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatChild) != 0)
		{
			return "CC";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatAdult) != 0)
		{
			return "AC";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatElder) != 0)
		{
			return "EC";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogChild) != 0)
		{
			return "CD";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogAdult) != 0)
		{
			return "AD";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogElder) != 0)
		{
			return "ED";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogChild) != 0)
		{
			return "CL";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogAdult) != 0)
		{
			return "AL";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogElder) != 0)
		{
			return "EL";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.Deer) != 0)
		{
			return "AB";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.Raccoon) != 0)
		{
			return "AR";
		}
		return string.Empty;
	}

	public static string AGSAvailabilityFlagToCommaSeparatedString(CASAGSAvailabilityFlags cagsFlag)
	{
		string text = string.Empty;
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanBaby) != 0)
		{
			text += "B,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanToddler) != 0)
		{
			text += "P,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanChild) != 0)
		{
			text += "C,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanTeen) != 0)
		{
			text += "T,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanYoungAdult) != 0)
		{
			text += "Y,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanAdult) != 0)
		{
			text += "A,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HumanElder) != 0)
		{
			text += "E,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseChild) != 0)
		{
			text += "CH,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseAdult) != 0)
		{
			text += "AH,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.HorseElder) != 0)
		{
			text += "EH,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatChild) != 0)
		{
			text += "CC,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatAdult) != 0)
		{
			text += "AC,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.CatElder) != 0)
		{
			text += "EC,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogChild) != 0)
		{
			text += "CD,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogAdult) != 0)
		{
			text += "AD,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.DogElder) != 0)
		{
			text += "ED,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogChild) != 0)
		{
			text += "CL,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogAdult) != 0)
		{
			text += "AL,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.LittleDogElder) != 0)
		{
			text += "EL,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.Deer) != 0)
		{
			text += "AB,";
		}
		if ((cagsFlag & CASAGSAvailabilityFlags.Raccoon) != 0)
		{
			text += "AR,";
		}
		if (text != string.Empty)
		{
			text = text.Remove(text.Length - 1);
		}
		return text;
	}

	public static OccultTypes ParseOccultTypes(XmlDbRow dr, string occultAvaliablityColumn)
	{
		string names = dr.GetString(occultAvaliablityColumn);
		OccultTypes occultTypes = OccultTypes.None;
		if (!ParseCommaSeparatedString(names, out var list, removeWhiteSpaces: true))
		{
			return occultTypes;
		}
		List<string> list2 = new List<string>(list);
		if (list2.Contains("All"))
		{
			return (OccultTypes)uint.MaxValue;
		}
		if (list2.Contains("Mummy"))
		{
			occultTypes |= OccultTypes.Mummy;
		}
		if (list2.Contains("Frankenstein"))
		{
			occultTypes |= OccultTypes.Frankenstein;
		}
		if (list2.Contains("Vampire"))
		{
			occultTypes |= OccultTypes.Vampire;
		}
		if (list2.Contains("ImaginaryFriend"))
		{
			occultTypes |= OccultTypes.ImaginaryFriend;
		}
		if (list2.Contains("Unicorn"))
		{
			occultTypes |= OccultTypes.Unicorn;
		}
		if (list2.Contains("Genie"))
		{
			occultTypes |= OccultTypes.Genie;
		}
		if (list2.Contains("Werewolf"))
		{
			occultTypes |= OccultTypes.Werewolf;
		}
		if (list2.Contains("Fairy"))
		{
			occultTypes |= OccultTypes.Fairy;
		}
		if (list2.Contains("Witch"))
		{
			occultTypes |= OccultTypes.Witch;
		}
		if (list2.Contains("Mermaid"))
		{
			occultTypes |= OccultTypes.Mermaid;
		}
		if (list2.Contains("Robot"))
		{
			occultTypes |= OccultTypes.Robot;
		}
		return occultTypes;
	}

	public static void ParseModelGeoStateMaterialNames(string assetResourceKey, out string modelName, out string geometryState, out string materialName)
	{
		ProductVersion productVersion = ProductVersion.Undefined;
		ParseModelGeoStateMaterialNames(assetResourceKey, out modelName, out geometryState, out materialName, out productVersion);
	}

	public static void ParseModelGeoStateMaterialNames(string assetResourceKeyWithProductVersion, out string modelName, out string geometryState, out string materialName, out ProductVersion productVersion)
	{
		string text = assetResourceKeyWithProductVersion;
		productVersion = ProductVersion.Undefined;
		int num = assetResourceKeyWithProductVersion.IndexOf(";");
		if (num >= 0)
		{
			string name = assetResourceKeyWithProductVersion.Substring(num + 1);
			text = assetResourceKeyWithProductVersion.Substring(0, num);
			TryParseEnum(name, out productVersion, ProductVersion.Undefined);
		}
		geometryState = null;
		materialName = null;
		modelName = null;
		if (text.Contains("#") && text.Contains(":"))
		{
			string[] array = text.Split(kDelimiterArray);
			modelName = array[0];
			geometryState = array[1];
			materialName = array[2];
		}
		else if (text.Contains(":"))
		{
			string[] array2 = text.Split(kDelimiterArray);
			modelName = array2[0];
			materialName = array2[1];
		}
		else if (text.Contains("#"))
		{
			string[] array3 = text.Split(kDelimiterArray);
			modelName = array3[0];
			geometryState = array3[1];
		}
		else
		{
			modelName = text;
		}
	}

	internal static string MakeCommaSeparatedList(IEnumerable list)
	{
		string text = "";
		bool flag = false;
		foreach (object item in list)
		{
			text = string.Concat(text, item, ",");
			flag = true;
		}
		if (flag)
		{
			text = text.Substring(0, text.Length - 1);
		}
		return text;
	}

	public static string ProductVersionFlagToCommaSeparatedString(ProductVersion codeVersions)
	{
		string text = string.Empty;
		string[] names = Enum.GetNames(typeof(ProductVersion));
		int num = 0;
		foreach (ProductVersion value in Enum.GetValues(typeof(ProductVersion)))
		{
			if (value != ProductVersion.CurrentTip && value != ProductVersion.Store)
			{
				if ((value & codeVersions) != 0)
				{
					text = text + names[num] + ",";
				}
				num++;
			}
		}
		if (text != string.Empty)
		{
			text = text.Remove(text.Length - 1);
		}
		return text;
	}

	public static List<DaysOfTheWeek> ParseDayList(string csl)
	{
		string text = csl.Replace(" ", "");
		text = text.Replace(",", "");
		text = text.ToUpper();
		List<DaysOfTheWeek> list = new List<DaysOfTheWeek>(text.Length);
		char[] array = text.ToCharArray();
		foreach (char day in array)
		{
			list.Add(CharToDay(day));
		}
		return list;
	}

	public static DaysOfTheWeek ParseDayListToEnum(string csl)
	{
		string text = csl.Replace(" ", "");
		text = text.Replace(",", "");
		text = text.ToUpper();
		DaysOfTheWeek daysOfTheWeek = DaysOfTheWeek.None;
		char[] array = text.ToCharArray();
		foreach (char day in array)
		{
			daysOfTheWeek |= CharToDay(day);
		}
		return daysOfTheWeek;
	}

	public static List<DaysOfTheWeek> ParseDayFlagFieldToDayList(DaysOfTheWeek days)
	{
		List<DaysOfTheWeek> list = new List<DaysOfTheWeek>();
		for (uint num = 1u; num <= 64; num <<= 1)
		{
			DaysOfTheWeek daysOfTheWeek = (DaysOfTheWeek)((int)num & (int)days);
			if (daysOfTheWeek != DaysOfTheWeek.None)
			{
				list.Add(daysOfTheWeek);
			}
		}
		return list;
	}

	public static string ParseDaysFlagFieldToString(DaysOfTheWeek days)
	{
		return ParseListOfDaysToString(ParseDayFlagFieldToDayList(days));
	}

	public static string ParseListOfDaysToString(List<DaysOfTheWeek> list)
	{
		string text = "";
		foreach (DaysOfTheWeek item in list)
		{
			text += DayToChar(item);
		}
		return text;
	}

	public static DaysOfTheWeek ParseListOfDaysToFlagEnum(List<DaysOfTheWeek> list)
	{
		DaysOfTheWeek daysOfTheWeek = DaysOfTheWeek.None;
		foreach (DaysOfTheWeek item in list)
		{
			daysOfTheWeek |= item;
		}
		return daysOfTheWeek;
	}

	public static string ParseDayEnumToString(DaysOfTheWeek days)
	{
		if (days == DaysOfTheWeek.All || days == (DaysOfTheWeek.Sunday | DaysOfTheWeek.Monday | DaysOfTheWeek.Tuesday | DaysOfTheWeek.Wednesday | DaysOfTheWeek.Thursday | DaysOfTheWeek.Friday | DaysOfTheWeek.Saturday))
		{
			return Localization.LocalizeString("Gameplay/Utilities/SimClock:AnyDay");
		}
		StringBuilder stringBuilder = new StringBuilder();
		bool flag = false;
		if (days == (DaysOfTheWeek.Sunday | DaysOfTheWeek.Saturday))
		{
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Saturday));
			stringBuilder.Append("/");
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Sunday));
			return stringBuilder.ToString();
		}
		if ((days & DaysOfTheWeek.Sunday) != 0)
		{
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Sunday));
			flag = true;
		}
		if ((days & DaysOfTheWeek.Monday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Monday));
		}
		if ((days & DaysOfTheWeek.Tuesday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Tuesday));
		}
		if ((days & DaysOfTheWeek.Wednesday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Wednesday));
		}
		if ((days & DaysOfTheWeek.Thursday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Thursday));
		}
		if ((days & DaysOfTheWeek.Friday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Friday));
		}
		if ((days & DaysOfTheWeek.Saturday) != 0)
		{
			if (flag)
			{
				stringBuilder.Append("/");
			}
			flag = true;
			stringBuilder.Append(SimClockUtils.GetDayAsText(DaysOfTheWeek.Saturday));
		}
		return stringBuilder.ToString();
	}

	private static DaysOfTheWeek CharToDay(char day)
	{
		return day switch
		{
			'U' => DaysOfTheWeek.Sunday, 
			'M' => DaysOfTheWeek.Monday, 
			'T' => DaysOfTheWeek.Tuesday, 
			'W' => DaysOfTheWeek.Wednesday, 
			'R' => DaysOfTheWeek.Thursday, 
			'F' => DaysOfTheWeek.Friday, 
			'S' => DaysOfTheWeek.Saturday, 
			_ => DaysOfTheWeek.None, 
		};
	}

	private static char DayToChar(DaysOfTheWeek day)
	{
		return day switch
		{
			DaysOfTheWeek.Sunday => 'U', 
			DaysOfTheWeek.Monday => 'M', 
			DaysOfTheWeek.Tuesday => 'T', 
			DaysOfTheWeek.Wednesday => 'W', 
			DaysOfTheWeek.Thursday => 'R', 
			DaysOfTheWeek.Friday => 'F', 
			DaysOfTheWeek.Saturday => 'S', 
			_ => '#', 
		};
	}
}
