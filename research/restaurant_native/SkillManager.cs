using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Skills;

public class SkillManager : GenericManager<SkillNames, Skill, Skill>, IExportableContent
{
	[Persistable(false)]
	public delegate void SkillsChangedCallback(SkillNames guid);

	private const string kStoreObjectsAssembly = ",Sims3StoreObjects";

	private const uint kHashSkillClassName = 2483428109u;

	private const uint kHashSkillGuid = 886895363u;

	private const uint kHashNOfSkills = 3402253836u;

	private const uint kHashSkillModifiers = 167835000u;

	private const uint kHashSkillModifiersCount = 167835005u;

	private const uint kHashSkillRobotOverrides = 231295518u;

	[TunableComment("Duration in seconds of real time of the influence skill gain VFX")]
	[Tunable]
	private static float kInfluenceSkillGainEffectDuration = 1f;

	[Persistable(false)]
	public float mOverallModifier;

	[Persistable(false)]
	public float mMoodModifier;

	public static Dictionary<CommodityKind, SkillNames> SkillCommodityMap = new Dictionary<CommodityKind, SkillNames>();

	private SkillMeter mSkillMeter;

	private Dictionary<SkillNames, bool> mSkillClassTracking = new Dictionary<SkillNames, bool>();

	private Dictionary<SkillNames, float> mSkillModifiers;

	private Dictionary<ulong, Skill> mRobotLearnedSkills;

	private SimDescription mSimDescription;

	public static SuperSetEnum<SkillNames> sSkillEnumValues = new SuperSetEnum<SkillNames>();

	private static Dictionary<SkillNames, Dictionary<CASAgeGenderFlags, float>> sPetSkillFatigueTuning = new Dictionary<SkillNames, Dictionary<CASAgeGenderFlags, float>>();

	private float mLastInfluenceEffectTime;

	private static StopWatch mStopWatch = null;

	private float mBuffModifier;

	private float mRobotLearningModifier;

	public static IEnumerable<Skill> SkillDictionary => GenericManager<SkillNames, Skill, Skill>.sDictionary.Values;

	public int NumSkillsSimHas => mValues.Count;

	public SimDescription ActorDescription => mSimDescription;

	private Sim Actor
	{
		get
		{
			if (mSimDescription != null)
			{
				return mSimDescription.CreatedSim;
			}
			return null;
		}
	}

	public List<ISkillJournalEntry> SkillPanelEntries
	{
		get
		{
			List<ISkillJournalEntry> list = new List<ISkillJournalEntry>(mValues.Count);
			foreach (Skill item in List)
			{
				if (item.IsVisibleInUI())
				{
					list.Add(item);
				}
			}
			return list;
		}
	}

	public List<ISkillJournalEntry> SkillJournalEntries
	{
		get
		{
			List<ISkillJournalEntry> list = new List<ISkillJournalEntry>(mValues.Count);
			foreach (Skill item in List)
			{
				if (item.IsVisibleInJournal())
				{
					list.Add(item);
				}
			}
			return list;
		}
	}

	public float OverallModifier => mOverallModifier;

	public float MoodModifier
	{
		get
		{
			return mMoodModifier;
		}
		set
		{
			if (value != mMoodModifier)
			{
				mOverallModifier -= mMoodModifier;
				mMoodModifier = value;
				mOverallModifier += mMoodModifier;
				GainRateChanged();
			}
		}
	}

	public float BuffModifier
	{
		get
		{
			return mBuffModifier;
		}
		set
		{
			if (value != mBuffModifier)
			{
				mOverallModifier -= mBuffModifier;
				mBuffModifier = value;
				mOverallModifier += mBuffModifier;
				GainRateChanged();
			}
		}
	}

	public float RobotLearningModifier
	{
		get
		{
			return mRobotLearningModifier;
		}
		set
		{
			if (value != mRobotLearningModifier)
			{
				mOverallModifier -= mRobotLearningModifier;
				mRobotLearningModifier = value;
				mOverallModifier += mRobotLearningModifier;
				GainRateChanged();
			}
		}
	}

	public SkillMeter SkillMeter => mSkillMeter;

	public event SkillsChangedCallback SkillsChanged;

	protected SkillManager()
	{
	}

	public SkillManager(SimDescription description)
	{
		mSimDescription = description;
		if (mStopWatch == null)
		{
			mStopWatch = StopWatch.Create(StopWatch.TickStyles.Seconds);
			mStopWatch.Restart();
		}
	}

	public void AddAutomaticSkill(SkillNames skillNames)
	{
		Skill skill = GetElement(skillNames);
		if (skill == null)
		{
			skill = GenericManager<SkillNames, Skill, Skill>.sDictionary[(ulong)skillNames].Clone(ActorDescription);
			if (skill == null)
			{
				return;
			}
			skill.InitSkill();
			mValues.Add((ulong)skillNames, skill);
			skill.OnSkillAddition(suppressTNS: true);
		}
		if (skill.SkillLevel == 0)
		{
			skill.ForceGainPointsForLevelUp();
		}
	}

	public void SetPaidForClass(SkillNames skill)
	{
		mSkillClassTracking.Add(skill, value: false);
	}

	public void SetTakenClass(SkillNames skill)
	{
		mSkillClassTracking[skill] = true;
		Skill element = GetElement(skill);
		if (element == null)
		{
			AddAutomaticSkill(skill);
		}
		else
		{
			element.AddPoints(element.PointsForNextLevel[0]);
		}
	}

	public bool HasPaidForClass(SkillNames skill)
	{
		return mSkillClassTracking.ContainsKey(skill);
	}

	public bool HasTakenClass(SkillNames skill)
	{
		mSkillClassTracking.TryGetValue(skill, out var value);
		return value;
	}

	public bool CanTakeClass(SkillNames skill)
	{
		if (!HasTakenClass(skill))
		{
			Skill staticSkill = GetStaticSkill(skill);
			if (staticSkill != null)
			{
				return (staticSkill.AvailableAgeSpecies & Actor.SimDescription.GetCASAGSAvailabilityFlags()) != 0;
			}
		}
		return false;
	}

	public void SetDebugOverallSkillModifier(float value)
	{
		if (mOverallModifier != value)
		{
			mOverallModifier = value;
			GainRateChanged();
		}
	}

	public void SetSkillModifierFromProtestReward(float value)
	{
		if (BuffModifier != value)
		{
			BuffModifier = value;
			GainRateChanged();
		}
	}

	public void SetOverallSkillModifierFromTraitChips(float value)
	{
		if (mOverallModifier != value)
		{
			mOverallModifier = value;
			GainRateChanged();
		}
	}

	public void OnLoadFixup()
	{
		List<Skill> list = new List<Skill>();
		foreach (Skill item in List)
		{
			if (!item.OnLoadFixup())
			{
				list.Add(item);
			}
		}
		foreach (Skill item2 in list)
		{
			RemoveElement(item2.Guid);
		}
		list.Clear();
		if (mRobotLearnedSkills != null)
		{
			foreach (Skill value in mRobotLearnedSkills.Values)
			{
				if (!value.OnLoadFixup())
				{
					list.Add(value);
				}
			}
			foreach (Skill item3 in list)
			{
				mRobotLearnedSkills.Remove((ulong)item3.Guid);
			}
			list.Clear();
		}
		if (mSkillModifiers == null)
		{
			TraitManager traitManager = mSimDescription.TraitManager;
			if (traitManager != null)
			{
				mSkillModifiers = new Dictionary<SkillNames, float>();
				foreach (Trait item4 in traitManager.List)
				{
					traitManager.AddTraitSkillGainModifiers(mSimDescription, item4.Guid);
				}
			}
		}
		mOverallModifier = 0f;
		if (mBuffModifier != 0f)
		{
			mOverallModifier += mBuffModifier;
		}
		if (mRobotLearningModifier != 0f)
		{
			mOverallModifier += mRobotLearningModifier;
		}
	}

	public void AddDesires(Sim s)
	{
		foreach (Skill item in List)
		{
			AddDesireIfNecessary(s, item);
		}
	}

	public void RemoveDesire(Sim Actor, SkillNames guid)
	{
		Skill value = null;
		GenericManager<SkillNames, Skill, Skill>.sDictionary.TryGetValue((ulong)guid, out value);
		if (value != null && Actor != null && value.Commodity != CommodityKind.None)
		{
			Actor?.Autonomy.Motives.RemoveMotive(value.Commodity);
		}
	}

	private void AddDesireIfNecessary(Sim s, Skill newSkill)
	{
		if (s != null && newSkill != null && newSkill.NonPersistableData != null && newSkill.Commodity != CommodityKind.None)
		{
			s.Autonomy.Motives.CreateMotive(s, s.Autonomy.InteractionScorer, newSkill.Commodity);
		}
	}

	public static void CreateSkillTable()
	{
		ParseSkillData(XmlDbData.ReadData("Skills"), bStore: false);
		ResourceKey key = new ResourceKey(ResourceUtils.HashString64("skills_store"), 2832567269u, ResourceUtils.kStoreGroupId);
		XmlDbData xmlDbData = XmlDbData.ReadData(key, bSuppressLogs: false);
		if (xmlDbData != null)
		{
			ParseSkillData(xmlDbData, bStore: true);
		}
		UIManager.NewHotInstallStoreSkillsData += LoadNewlyAddedSkillRecords;
	}

	public static void LoadNewlyAddedSkillRecords(ResourceKey[] keys)
	{
		ResourceKey key = new ResourceKey(ResourceUtils.HashString64("skills_store"), 2832567269u, ResourceUtils.kStoreGroupId);
		XmlDbData xmlDbData = XmlDbData.ReadData(key, bSuppressLogs: false);
		if (xmlDbData != null)
		{
			ParseSkillData(xmlDbData, bStore: true);
		}
	}

	private static ulong GetGuid(ref string guid_key, bool isStore)
	{
		if (!isStore)
		{
			return (ulong)GenericManager<SkillNames, Skill, Skill>.ParseGuid(guid_key);
		}
		string[] array = guid_key.Split('=');
		if (array.Length == 2)
		{
			guid_key = array[0];
			return Convert.ToUInt64(array[1], 16);
		}
		return 0uL;
	}

	private static int GetCommodity(string commodityString, bool isStore)
	{
		if (!isStore)
		{
			return (int)(CommodityKind)Enum.Parse(typeof(CommodityKind), commodityString);
		}
		string[] array = commodityString.Split('=');
		if (array.Length == 2)
		{
			return Convert.ToInt32(array[1], 16);
		}
		return 0;
	}

	public static void ParseSkillData(XmlDbData data, bool bStore)
	{
		if (data == null || data.Tables == null)
		{
			return;
		}
		XmlDbTable value = null;
		data.Tables.TryGetValue("SkillList", out value);
		if (value == null)
		{
			return;
		}
		foreach (XmlDbRow row in value.Rows)
		{
			bool flag = false;
			string guid_key = row.GetString("Hex");
			SkillNames guid = (SkillNames)GetGuid(ref guid_key, bStore);
			if (guid == SkillNames.None)
			{
				flag = true;
			}
			if (!row.TryGetEnum("CodeVersion", out var value2, ProductVersion.BaseGame))
			{
				flag = true;
			}
			else if (!GameUtils.IsInstalled(value2))
			{
				flag = true;
			}
			double skillVersion = 0.0;
			if (flag)
			{
				continue;
			}
			Skill skill = null;
			string text = row.GetString("CustomClassName");
			bool flag2 = text.Length > 0;
			if (flag2)
			{
				Type type = null;
				if (bStore)
				{
					string[] array = text.Split(',');
					if (array.Length < 2)
					{
						flag = true;
					}
					else
					{
						type = Type.GetType(array[0] + ",Sims3StoreObjects");
					}
				}
				if (type == null)
				{
					type = Type.GetType(text);
				}
				if (type == null)
				{
					flag = true;
				}
				else
				{
					object[] array2 = new object[1] { guid };
					ConstructorInfo constructor = type.GetConstructor(Type.GetTypeArray(array2));
					if (constructor == null)
					{
						flag = true;
					}
					else
					{
						skill = constructor.Invoke(array2) as Skill;
						if (skill == null)
						{
							flag = true;
						}
					}
				}
			}
			else
			{
				skill = new Skill(guid);
			}
			if (flag)
			{
				continue;
			}
			Skill.NonPersistableSkillData nonPersistableSkillData = (skill.NonPersistableData = new Skill.NonPersistableSkillData());
			uint num = ResourceUtils.ProductVersionToGroupId(value2);
			nonPersistableSkillData.SkillProductVersion = value2;
			nonPersistableSkillData.Name = "Gameplay/Excel/Skills/SkillList:" + row.GetString("SkillName");
			if (bStore && !Localization.HasLocalizationString(nonPersistableSkillData.Name))
			{
				continue;
			}
			string text2 = row.GetString("SkillDescription");
			nonPersistableSkillData.Description = (string.IsNullOrEmpty(text2) ? "" : ("Gameplay/Excel/Skills/SkillList:" + text2));
			nonPersistableSkillData.MaxSkillLevel = row.GetInt("MaxSkillLevel", 0);
			skill.Guid = guid;
			nonPersistableSkillData.ThoughtBalloonTopicString = row.GetString("ThoughtBalloonTopic");
			string name = row.GetString("IconKey");
			nonPersistableSkillData.IconKey = ResourceKey.CreatePNGKey(name, num);
			nonPersistableSkillData.SkillUIIconKey = ResourceKey.CreatePNGKey(row.GetString("SkillUIIcon"), num);
			string commodityString = row.GetString("Commodity");
			CommodityKind commodityKind = (nonPersistableSkillData.Commodity = (CommodityKind)GetCommodity(commodityString, bStore));
			if (commodityKind != CommodityKind.None)
			{
				SkillCommodityMap[commodityKind] = guid;
			}
			if (bStore)
			{
				skillVersion = Convert.ToDouble(row.GetString("Version"));
			}
			nonPersistableSkillData.SkillVersion = skillVersion;
			if (row.GetBool("Physical"))
			{
				skill.AddCategoryToSkill(SkillCategory.Physical);
			}
			if (row.GetBool("Mental"))
			{
				skill.AddCategoryToSkill(SkillCategory.Mental);
			}
			if (row.GetBool("Musical"))
			{
				skill.AddCategoryToSkill(SkillCategory.Musical);
			}
			if (row.GetBool("Creative"))
			{
				skill.AddCategoryToSkill(SkillCategory.Creative);
			}
			if (row.GetBool("Artistic"))
			{
				skill.AddCategoryToSkill(SkillCategory.Artistic);
			}
			if (row.GetBool("Hidden"))
			{
				skill.AddCategoryToSkill(SkillCategory.Hidden);
			}
			if (row.GetBool("Certificate"))
			{
				skill.AddCategoryToSkill(SkillCategory.Certificate);
			}
			if (row.Exists("HiddenWithSkillProgress") && row.GetBool("HiddenWithSkillProgress") && skill.HasCategory(SkillCategory.Hidden))
			{
				skill.AddCategoryToSkill(SkillCategory.HiddenWithSkillProgress);
			}
			if (row.GetBool("CanDecay"))
			{
				skill.AddCategoryToSkill(SkillCategory.CanDecay);
			}
			int[] array3 = new int[skill.MaxSkillLevel];
			int num2 = 0;
			for (int i = 1; i <= skill.MaxSkillLevel; i++)
			{
				string column = "Level_" + i;
				num2 = (array3[i - 1] = num2 + row.GetInt(column, 0));
			}
			nonPersistableSkillData.PointsForNextLevel = array3;
			nonPersistableSkillData.AlwaysDisplayLevelUpTns = row.GetBool("AlwaysDisplayTNS");
			string[] array4 = new string[skill.MaxSkillLevel + 1];
			for (int j = 2; j <= skill.MaxSkillLevel; j++)
			{
				string column2 = "Level_" + j + "_Text";
				array4[j - 1] = row.GetString(column2);
				if (array4[j - 1] != string.Empty)
				{
					array4[j - 1] = "Gameplay/Excel/Skills/SkillList:" + array4[j - 1];
				}
			}
			array4[skill.MaxSkillLevel] = row.GetString("Level_10_Text_Alternate");
			if (array4[skill.MaxSkillLevel] != string.Empty)
			{
				array4[skill.MaxSkillLevel] = "Gameplay/Excel/Skills/SkillList:" + array4[skill.MaxSkillLevel];
			}
			nonPersistableSkillData.LevelUpStrings = array4;
			if (flag2)
			{
				XmlDbTable value3 = null;
				string text3 = row.GetString("CustomDataSheet");
				data.Tables.TryGetValue(text3, out value3);
				if (value3 == null && text3.Length > 0)
				{
					flag = true;
					skill = null;
				}
				else if (!skill.ParseSkillData(value3))
				{
					flag = true;
					skill = null;
				}
			}
			nonPersistableSkillData.AvailableAgeSpecies = ParserFunctions.ParseAllowableAgeSpecies(row, "AvailableAgeSpecies");
			nonPersistableSkillData.DreamsAndPromisesIcon = row.GetString("DreamsAndPromisesIcon");
			nonPersistableSkillData.DreamsAndPromisesIconKey = ResourceKey.CreatePNGKey(nonPersistableSkillData.DreamsAndPromisesIcon, num);
			nonPersistableSkillData.LogicSkillBoost = row.GetBool("LogicSkillBoost");
			if (flag)
			{
				continue;
			}
			if (GenericManager<SkillNames, Skill, Skill>.sDictionary.ContainsKey((ulong)guid))
			{
				if (GenericManager<SkillNames, Skill, Skill>.sDictionary[(ulong)guid].SkillVersion < skill.SkillVersion)
				{
					GenericManager<SkillNames, Skill, Skill>.sDictionary[(ulong)guid] = skill;
				}
			}
			else
			{
				GenericManager<SkillNames, Skill, Skill>.sDictionary.Add((ulong)guid, skill);
				sSkillEnumValues.AddNewEnumValue(guid_key, guid);
			}
		}
		if (!bStore)
		{
			ParsePetSkillFatigueRates(data);
		}
	}

	public static void ParsePetSkillFatigueRates(XmlDbData data)
	{
		sPetSkillFatigueTuning.Clear();
		if (!GameUtils.IsInstalled(ProductVersion.EP5))
		{
			return;
		}
		XmlDbTable value = null;
		data.Tables.TryGetValue("PetSkillFatigue", out value);
		if (value == null)
		{
			return;
		}
		CASAgeGenderFlags[] array = new CASAgeGenderFlags[4]
		{
			CASAgeGenderFlags.Cat,
			CASAgeGenderFlags.Dog,
			CASAgeGenderFlags.LittleDog,
			CASAgeGenderFlags.Horse
		};
		foreach (XmlDbRow row in value.Rows)
		{
			string text = row.GetString("SkillName");
			SkillNames value2;
			if (text == "DefaultTuning")
			{
				value2 = SkillNames.None;
			}
			else
			{
				ParserFunctions.TryParseEnum(text, out value2, SkillNames.None);
			}
			Dictionary<CASAgeGenderFlags, float> dictionary = new Dictionary<CASAgeGenderFlags, float>();
			CASAgeGenderFlags[] array2 = array;
			foreach (CASAgeGenderFlags cASAgeGenderFlags in array2)
			{
				CASAgeGenderFlags cagFlags = cASAgeGenderFlags | CASAgeGenderFlags.Adult;
				CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(cagFlags);
				if (value2 != SkillNames.None && (cASAGSAvailabilityFlags & GetStaticSkill(value2).AvailableAgeSpecies) != 0)
				{
					string column = cASAGSAvailabilityFlags.ToString().Replace("Adult", "");
					float value3 = row.GetFloat(column);
					dictionary.Add(cASAgeGenderFlags, value3);
				}
			}
			sPetSkillFatigueTuning.Add(value2, dictionary);
		}
	}

	public T GetSkill<T>(SkillNames name) where T : class
	{
		return GetElement(name) as T;
	}

	public Skill AddElement(SkillNames guid)
	{
		Skill element = GetElement(guid);
		if (element != null)
		{
			return element;
		}
		element = GetStaticSkillClone((ulong)guid);
		if (element != null)
		{
			element.InitSkill();
			InternalAddElement(guid, element);
			element.OnSkillAddition(suppressTNS: false);
			if (element.SkillLevel > 0)
			{
				element.SkillLeveledUp();
			}
		}
		return element;
	}

	private Skill GetStaticSkillClone(ulong guid)
	{
		if (!GenericManager<SkillNames, Skill, Skill>.sDictionary.TryGetValue(guid, out var value))
		{
			return null;
		}
		return value.Clone(ActorDescription);
	}

	private void InternalAddElement(SkillNames guid, Skill ret)
	{
		AddDesireIfNecessary(Actor, ret);
		mValues.Add((ulong)guid, ret);
		UpdateSkillUI(guid);
		if (!CharacterImportOnGameLoad.InProgress)
		{
			MetaAutonomyManager.UpdatePreferredVenuesForSim(Actor);
		}
	}

	protected override void OnRemoved(Skill value)
	{
	}

	public bool HasElement(SkillNames guid)
	{
		return HasElement((ulong)guid);
	}

	public Skill GetElement(SkillNames guid)
	{
		return GetElement((ulong)guid);
	}

	public void RemoveElement(SkillNames guid)
	{
		RemoveDesire(Actor, guid);
		RemoveElement((ulong)guid);
		if (!CharacterImportOnGameLoad.InProgress)
		{
			MetaAutonomyManager.UpdatePreferredVenuesForSim(Actor);
		}
	}

	public bool StartSkillGain(SkillNames name, float rate)
	{
		Skill element = GetElement(name);
		if (element != null)
		{
			element.StartSkillGain(rate);
			return true;
		}
		return false;
	}

	public void StartGainAndAddSkillIfNeeded(SkillNames name, float rate)
	{
		Skill skill = AddElement(name);
		skill.StartSkillGain(rate);
	}

	public bool StartGainWithoutSkillMeter(SkillNames name, float rate, bool addSkillIfNeeded)
	{
		Skill skill = null;
		skill = ((!addSkillIfNeeded) ? GetElement(name) : AddElement(name));
		if (skill != null)
		{
			skill.StartSkillGain(rate, showSkillMeterEvenForNpc: false, hideSkillMeter: true);
			return true;
		}
		return false;
	}

	public bool StopSkillGain(SkillNames name)
	{
		Skill element = GetElement(name);
		if (element != null)
		{
			element.StopSkillGain();
			return true;
		}
		return false;
	}

	public bool StopSkillGain(SkillNames name, float rate)
	{
		Skill element = GetElement(name);
		if (element != null)
		{
			element.StopSkillGain(rate);
			return true;
		}
		return false;
	}

	public void AddSkillPoints(SkillNames name, float numPoints)
	{
		GetElement(name)?.AddPoints(numPoints);
	}

	public void AddSkillPointsLevelClamped(SkillNames name, float numPoints, int skillLevelClamp)
	{
		GetElement(name)?.AddSkillPointsLevelClamped(numPoints, skillLevelClamp);
	}

	public void AddToSkillGainModifier(SkillNames name, float amount)
	{
		ChangeSkillGainModifier(name, amount);
	}

	public void SubtractFromSkillGainModifier(SkillNames name, float amount)
	{
		ChangeSkillGainModifier(name, 0f - amount);
	}

	public void ChangeSkillGainModifier(SkillNames skill, float amount)
	{
		if (mSkillModifiers == null)
		{
			mSkillModifiers = new Dictionary<SkillNames, float>();
		}
		if (mSkillModifiers.ContainsKey(skill))
		{
			mSkillModifiers[skill] += amount;
		}
		else
		{
			mSkillModifiers.Add(skill, amount);
		}
	}

	public float GetSkillGainModifier(SkillNames skill)
	{
		if (mSkillModifiers != null)
		{
			float value = 0f;
			if (mSkillModifiers.TryGetValue(skill, out value))
			{
				return value;
			}
		}
		return 0f;
	}

	public void DebugSetSkillGainModifier(SkillNames skill, float amount)
	{
		if (mSkillModifiers == null)
		{
			mSkillModifiers = new Dictionary<SkillNames, float>();
		}
		if (mSkillModifiers.ContainsKey(skill))
		{
			mSkillModifiers[skill] = amount;
		}
		else
		{
			mSkillModifiers.Add(skill, amount);
		}
	}

	public void AddToCategoryGainModifier(SkillCategory cat, float amount)
	{
		foreach (SkillNames value in sSkillEnumValues.GetValues())
		{
			Skill staticSkill = GetStaticSkill(value);
			if (staticSkill != null && staticSkill.HasCategory(cat))
			{
				ChangeSkillGainModifier(value, amount);
			}
		}
	}

	public void SubtractFromCategoryGainModifier(SkillCategory cat, float amount)
	{
		AddToCategoryGainModifier(cat, 0f - amount);
	}

	public void UpdateSkills(float simMinutesPassed)
	{
		foreach (Skill item in List)
		{
			item.UpdateSkill(simMinutesPassed, OverallModifier);
		}
	}

	public void UpdateSkillProgress(SkillNames name)
	{
		GetElement(name)?.UpdateProgress();
	}

	public static Skill GetStaticSkill(SkillNames skillName)
	{
		Skill value = null;
		GenericManager<SkillNames, Skill, Skill>.sDictionary.TryGetValue((ulong)skillName, out value);
		return value;
	}

	public static int GetMaximumSupportedSkillLevel(SkillNames skillName)
	{
		Skill value = null;
		if (GenericManager<SkillNames, Skill, Skill>.sDictionary.TryGetValue((ulong)skillName, out value))
		{
			return value.MaxSkillLevel;
		}
		return -1;
	}

	public static bool SimCanLearnSkill(SkillNames skillName, SimDescription simDesc)
	{
		Skill value = null;
		if (GenericManager<SkillNames, Skill, Skill>.sDictionary.TryGetValue((ulong)skillName, out value))
		{
			return SimCanLearnSkill(value, simDesc);
		}
		return false;
	}

	public static bool SimCanLearnSkill(Skill skill, SimDescription simDesc)
	{
		return (simDesc.GetCASAGSAvailabilityFlags() & skill.AvailableAgeSpecies) != 0;
	}

	public int GetSkillLevel(SkillNames skill)
	{
		return GetElement(skill)?.SkillLevel ?? (-1);
	}

	public SkillLevel GetSkillLevelParameterForJazzGraph(SkillNames skill)
	{
		return GetElement(skill)?.GetSkillLevelParameterForJazzGraph() ?? SkillLevel.poor;
	}

	public float TimeToGainLevel(SkillNames skill, float estimatedRatePerHour)
	{
		Skill skill2 = GetElement(skill);
		if (skill2 == null)
		{
			skill2 = GetStaticSkill(skill);
		}
		if (estimatedRatePerHour > 0f && !skill2.ReachedMaxLevel())
		{
			float num = skill2.ComputeSkillGainMod();
			if (num > 0f)
			{
				float num2 = (float)skill2.PointsForNextLevel[skill2.SkillLevel] - skill2.SkillPoints;
				return num2 * 60f / (estimatedRatePerHour * num);
			}
		}
		return -1f;
	}

	public Skill GetTopElement()
	{
		IEnumerator<Skill> enumerator = mValues.Values.GetEnumerator();
		if (enumerator.MoveNext())
		{
			return enumerator.Current;
		}
		return null;
	}

	public void UpdateSkillUI(SkillNames guid)
	{
		if (mSkillMeter != null)
		{
			mSkillMeter.UpdateProgress(fromShowMeter: false);
		}
		if (Actor != null && Actor.IsSelectable && SkillsChanged != null)
		{
			Skill element = GetElement(guid);
			if (element.IsVisibleInUI())
			{
				SkillsChanged(guid);
			}
		}
	}

	public void ForceGainPointsForLevelUp(SkillNames name)
	{
		GetElement(name)?.ForceGainPointsForLevelUp();
	}

	public bool ForceLevelUpRequirementsComplete(SkillNames name)
	{
		return GetElement(name)?.ForceLevelUpRequirementsComplete() ?? false;
	}

	public void ForceDecayPointsForLevelDown(SkillNames name)
	{
		GetElement(name)?.ForceDecayPointsForLevelDown();
	}

	public static float GetHousholdBuildDiscount(List<Sim> famMembers)
	{
		foreach (Sim famMember in famMembers)
		{
			if (famMember.SkillManager.GetElement(SkillNames.Handiness) is Handiness handiness && handiness.ReachedMaxLevel())
			{
				return handiness.MaxSkillBuildDiscount;
			}
		}
		return 0f;
	}

	public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		if (Actor == null)
		{
			if (mSimDescription.IsVampire && SimClock.IsNightTime())
			{
				OccultVampire.RemoveVampireSkillModifiers(this);
			}
		}
		else if (Actor.BuffManager.HasElement(BuffNames.VampiricVigor))
		{
			OccultVampire.RemoveVampireSkillModifiers(this);
		}
		ExportSkillsHelper(resKeyTable, objIdTable, writer, mValues.Values);
		if (mRobotLearnedSkills != null)
		{
			IPropertyStreamWriter writer2 = writer.CreateChild(231295518u);
			ExportSkillsHelper(resKeyTable, objIdTable, writer2, mRobotLearnedSkills.Values);
			writer.CommitChild();
		}
		ExportSkillGainMods(writer);
		return true;
	}

	public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		ImportSkillsHelper(resKeyTable, objIdTable, reader, mValues);
		IPropertyStreamReader child = reader.GetChild(231295518u);
		if (child != null)
		{
			if (mRobotLearnedSkills == null)
			{
				mRobotLearnedSkills = new Dictionary<ulong, Skill>();
			}
			ImportSkillsHelper(resKeyTable, objIdTable, child, mRobotLearnedSkills);
		}
		ImportSkillGainMods(reader);
		return true;
	}

	private void ExportSkillsHelper(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer, ICollection<Skill> skills)
	{
		if (skills == null)
		{
			return;
		}
		writer.WriteUint32(3402253836u, (uint)skills.Count);
		foreach (Skill skill in skills)
		{
			uint key = (uint)(886895363 + (int)skill.Guid);
			if (skill.GetSkillHash() != 0)
			{
				IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(key);
				string value = skill.GetType().AssemblyQualifiedName.ToString();
				propertyStreamWriter.WriteString(2483428109u, value);
				propertyStreamWriter.WriteUint32(886895363u, (uint)skill.Guid);
				skill.ExportContent(resKeyTable, objIdTable, propertyStreamWriter);
				writer.CommitChild();
			}
		}
	}

	private void ImportSkillsHelper(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader, IDictionary<ulong, Skill> skills)
	{
		if (skills == null)
		{
			return;
		}
		uint value = 0u;
		reader.ReadUint32(3402253836u, out value, 0u);
		int num = 0;
		foreach (SkillNames value4 in sSkillEnumValues.GetValues())
		{
			Skill skill = null;
			uint key = (uint)(886895363 + (int)value4);
			IPropertyStreamReader child = reader.GetChild(key);
			if (child == null)
			{
				continue;
			}
			child.ReadString(2483428109u, out var value2, typeof(Skill).AssemblyQualifiedName.ToString());
			child.ReadUint32(886895363u, out var value3, 0u);
			Type type = Type.GetType(value2);
			if (type != null)
			{
				object[] array = new object[1] { (SkillNames)value3 };
				ConstructorInfo constructor = type.GetConstructor(Type.GetTypeArray(array));
				if (constructor != null)
				{
					skill = constructor.Invoke(array) as Skill;
				}
			}
			if (skill == null && value3 != 0)
			{
				skill = new Skill((SkillNames)value3);
			}
			if (skill != null && skill.ImportContent(resKeyTable, objIdTable, child))
			{
				skill.SkillOwner = mSimDescription;
				skill.CreateSkillJournalInfo();
				skills.Add(value3, skill);
				num++;
			}
		}
		_ = num;
		_ = value;
	}

	private bool ExportSkillGainMods(IPropertyStreamWriter writer)
	{
		if (mSkillModifiers == null)
		{
			return true;
		}
		ushort[] array = new ushort[mSkillModifiers.Count];
		float[] array2 = new float[mSkillModifiers.Count];
		int num = 0;
		foreach (KeyValuePair<SkillNames, float> mSkillModifier in mSkillModifiers)
		{
			array[num] = (ushort)mSkillModifier.Key;
			array2[num] = mSkillModifier.Value;
			num++;
		}
		writer.WriteUint16(167835000u, array);
		writer.WriteFloat(167835005u, array2);
		return true;
	}

	private bool ImportSkillGainMods(IPropertyStreamReader reader)
	{
		if (mSkillModifiers == null)
		{
			mSkillModifiers = new Dictionary<SkillNames, float>();
		}
		reader.ReadUint16(167835000u, out var values);
		reader.ReadFloat(167835005u, out var values2);
		for (int i = 0; i < values.Length; i++)
		{
			float amount = values2[i];
			SkillNames name = (SkillNames)values[i];
			AddToSkillGainModifier(name, amount);
		}
		return true;
	}

	internal void ShowSkillMeter(Skill skill, bool showSkillMeterEvenForNpc)
	{
		if ((Actor == null || !Actor.IsEP11Bot || Actor.SimDescription == null || Actor.SimDescription.TraitChipManager == null || Actor.SimDescription.TraitChipManager.HasElement(7uL)) && (mSkillMeter == null || !(mSkillMeter.SkillBeingGainedName == skill.Name)) && Actor != null && skill.OwnerCanAcquireSkill())
		{
			SkillMeter skillMeter = SkillMeter.StartSkillGain(Actor, skill, OverallModifier, showSkillMeterEvenForNpc);
			_ = mSkillMeter;
			mSkillMeter = skillMeter;
		}
	}

	internal void GainRateChanged()
	{
		if (mSkillMeter != null)
		{
			mSkillMeter.UpdateGainRateGlow(OverallModifier);
		}
	}

	internal void HideSkillMeter()
	{
		if (mSkillMeter != null)
		{
			mSkillMeter.HideMeter();
			mSkillMeter = null;
		}
	}

	public void DnPExport(CustomXmlWriter writer)
	{
		writer.WriteStartElement("Skills");
		foreach (Skill item in List)
		{
			item.DnPExport(writer);
		}
		writer.WriteEndElement();
	}

	public bool IsHiddenSkill(SkillNames skill)
	{
		return GetStaticSkill(skill)?.IsHiddenSkill(ActorDescription.GetCASAGSAvailabilityFlags()) ?? true;
	}

	public bool IsRobotOverrideSkill(Skill skill)
	{
		bool flag = skill.Guid != SkillNames.Future;
		flag &= skill.SkillLevel == skill.MaxSkillLevel && skill.SkillPoints == 0f;
		return flag & mSimDescription.IsEP11Bot;
	}

	public bool IsRobotLearnedSkill(Skill skill)
	{
		bool flag = skill.SkillLevel > 0 && skill.SkillPoints > 0f;
		if (mRobotLearnedSkills != null)
		{
			flag = mRobotLearnedSkills.ContainsKey((ulong)skill.Guid);
		}
		return flag & mSimDescription.IsEP11Bot;
	}

	public static bool IsValidDnPSkill(SkillNames skill, CASAgeGenderFlags skillOwnerSpecies)
	{
		return IsValidDnPSkill(skill, skillOwnerSpecies, includeHidden: false);
	}

	public static bool IsValidDnPSkill(SkillNames skill, CASAgeGenderFlags skillOwnerSpecies, bool includeHidden)
	{
		Skill staticSkill = GetStaticSkill(skill);
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.None;
		switch (skillOwnerSpecies)
		{
		case CASAgeGenderFlags.Human:
			cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.HumanTeen | CASAGSAvailabilityFlags.HumanYoungAdult | CASAGSAvailabilityFlags.HumanAdult | CASAGSAvailabilityFlags.HumanElder;
			break;
		case CASAgeGenderFlags.Cat:
			cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.CatAdult | CASAGSAvailabilityFlags.CatElder;
			break;
		case CASAgeGenderFlags.Dog:
			cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.DogAdult | CASAGSAvailabilityFlags.DogElder;
			break;
		case CASAgeGenderFlags.LittleDog:
			cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.LittleDogAdult | CASAGSAvailabilityFlags.LittleDogElder;
			break;
		case CASAgeGenderFlags.Horse:
			cASAGSAvailabilityFlags = CASAGSAvailabilityFlags.HorseAdult | CASAGSAvailabilityFlags.HorseElder;
			break;
		}
		if (staticSkill != null && (!staticSkill.HasCategory(SkillCategory.Hidden) || includeHidden) && 0 != (staticSkill.AvailableAgeSpecies & cASAGSAvailabilityFlags))
		{
			return true;
		}
		return false;
	}

	public bool IsPlayerVisible(SkillNames skillName)
	{
		Skill element = GetElement(skillName);
		if (element != null)
		{
			return element.SkillLevel >= 1;
		}
		return false;
	}

	public void DoReset()
	{
		foreach (Skill value in mValues.Values)
		{
			value.DoReset();
		}
		if (mRobotLearnedSkills == null)
		{
			return;
		}
		foreach (Skill value2 in mRobotLearnedSkills.Values)
		{
			value2.DoReset();
		}
	}

	public void MergeTravelData(SkillManager skillManager)
	{
		foreach (KeyValuePair<ulong, Skill> mValue in skillManager.mValues)
		{
			Skill skill = GetElement(mValue.Key);
			if (skill == null)
			{
				skill = GetStaticSkillClone(mValue.Key);
				InternalAddElement((SkillNames)mValue.Key, skill);
			}
			skill.MergeTravelData(mValue.Value);
		}
		mSkillModifiers = skillManager.mSkillModifiers;
	}

	public bool IsGainingAnyVisibleNonMaxedSkill()
	{
		foreach (Skill item in List)
		{
			if (!item.IsHiddenSkill() && item.SkillGainRate > 0f && item.SkillLevel < item.MaxSkillLevel)
			{
				return true;
			}
		}
		return false;
	}

	public float GetPetSkillFatigueRate()
	{
		float num = 0f;
		foreach (Skill item in List)
		{
			if (!item.IsHiddenSkill() && item.SkillGainRate > 0f)
			{
				float value = 0f;
				if (!sPetSkillFatigueTuning.TryGetValue(item.Guid, out var value2))
				{
					sPetSkillFatigueTuning.TryGetValue(SkillNames.None, out value2);
				}
				value2.TryGetValue(Actor.SimDescription.Species, out value);
				if (item is Racing racing)
				{
					value = ((!racing.IsEnduranceEquine()) ? (value * Racing.GetMotiveDecayMultiplier(racing.SkillLevel)) : 0f);
				}
				if (value != 0f)
				{
					num += 1f / value;
				}
			}
		}
		if (num != 0f)
		{
			num = 1f / num;
		}
		if (Actor.InteractionQueue.RunningInteraction is IProvidesPetSkillFatigueMultiplier providesPetSkillFatigueMultiplier)
		{
			num *= providesPetSkillFatigueMultiplier.GetPetSkillFatigueMultiplier();
		}
		return num;
	}

	public Skill GetRandomSkillSimHas()
	{
		int numSkillsSimHas = NumSkillsSimHas;
		if (numSkillsSimHas == 0)
		{
			return null;
		}
		int num = 0;
		if (numSkillsSimHas > 1)
		{
			num = RandomUtil.GetInt(numSkillsSimHas);
		}
		int num2 = 0;
		foreach (Skill value in mValues.Values)
		{
			if (num2 == num)
			{
				return value;
			}
			num2++;
		}
		return null;
	}

	public Skill GetRandomVisibleSkillSimHas()
	{
		return GetRandomVisibleSkillSimHas(new List<SkillNames>());
	}

	public Skill GetRandomVisibleSkillSimHas(SkillNames skillToOmit)
	{
		List<SkillNames> list = new List<SkillNames>();
		list.Add(skillToOmit);
		return GetRandomVisibleSkillSimHas(list);
	}

	public Skill GetRandomVisibleSkillSimHas(List<SkillNames> skillsToOmit)
	{
		if (NumSkillsSimHas == 0)
		{
			return null;
		}
		List<Skill> list = new List<Skill>();
		foreach (Skill value in mValues.Values)
		{
			if (!value.IsHiddenSkill() && !skillsToOmit.Contains(value.Guid))
			{
				list.Add(value);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		int index = 0;
		if (list.Count > 1)
		{
			index = RandomUtil.GetInt(list.Count - 1);
		}
		return list[index];
	}

	public Skill AddRandomVisibleSkill()
	{
		List<Skill> list = new List<Skill>();
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = mSimDescription.GetCASAGSAvailabilityFlags();
		foreach (Skill item in SkillDictionary)
		{
			if (!HasElement(item.Guid) && (item.AvailableAgeSpecies & cASAGSAvailabilityFlags) != 0 && !item.IsHiddenSkill(cASAGSAvailabilityFlags))
			{
				list.Add(item);
			}
		}
		int count = list.Count;
		if (count == 0)
		{
			return null;
		}
		int index = RandomUtil.GetInt(count - 1);
		Skill skill = list[index];
		SkillNames guid = skill.Guid;
		return AddElement(guid);
	}

	public bool CanFireAnotherInfluenceSkillGainEffect()
	{
		if (mStopWatch == null)
		{
			mStopWatch = StopWatch.Create(StopWatch.TickStyles.Seconds);
			mStopWatch.Restart();
		}
		float elapsedTimeFloat = mStopWatch.GetElapsedTimeFloat();
		if (elapsedTimeFloat - mLastInfluenceEffectTime > kInfluenceSkillGainEffectDuration)
		{
			return true;
		}
		return false;
	}

	public void SetInfluenceSkillGainEffectFired()
	{
		if (mStopWatch == null)
		{
			mStopWatch = StopWatch.Create(StopWatch.TickStyles.Seconds);
			mStopWatch.Restart();
		}
		mLastInfluenceEffectTime = mStopWatch.GetElapsedTimeFloat();
	}

	private bool TryAddRobotLearnedSkill(Skill skill)
	{
		bool result = false;
		if (skill != null && skill.SkillPoints > 0f)
		{
			if (mRobotLearnedSkills == null)
			{
				mRobotLearnedSkills = new Dictionary<ulong, Skill>();
			}
			mRobotLearnedSkills.Remove((ulong)skill.Guid);
			mRobotLearnedSkills.Add((ulong)skill.Guid, skill);
			result = true;
		}
		return result;
	}

	public void AddRobotOverrideSkill(SkillNames skillName)
	{
		Skill element = GetElement(skillName);
		TryAddRobotLearnedSkill(element);
		element = GetStaticSkillClone((ulong)skillName);
		if (element != null)
		{
			RemoveElement(skillName);
			element.InitSkill();
			element.SkillLevel = element.MaxSkillLevel;
			InternalAddElement(skillName, element);
			element.OnSkillAddition(suppressTNS: true);
			if (skillName == SkillNames.Future)
			{
				element.SkillLeveledUp();
			}
		}
	}

	public void RemoveRobotOverrideSkill(SkillNames skillName)
	{
		RemoveElement(skillName);
		if (mSimDescription.TraitManager.HasElement(1433270944659617904uL) && mRobotLearnedSkills != null && mRobotLearnedSkills.TryGetValue((ulong)skillName, out var value))
		{
			InternalAddElement(skillName, value);
		}
	}

	public void AddRobotLearnedSkills()
	{
		if (mRobotLearnedSkills == null)
		{
			return;
		}
		List<Skill> list = new List<Skill>();
		foreach (Skill value2 in mRobotLearnedSkills.Values)
		{
			Skill element = GetElement(value2.Guid);
			if ((element == null || element.SkillLevel == 0) && mRobotLearnedSkills.TryGetValue((ulong)value2.Guid, out var value))
			{
				list.Add(value);
			}
		}
		foreach (Skill item in list)
		{
			RemoveElement(item.Guid);
			InternalAddElement(item.Guid, item);
		}
	}

	public void RemoveRobotLearnedSkills()
	{
		List<Skill> list = new List<Skill>();
		foreach (Skill item in List)
		{
			if (TryAddRobotLearnedSkill(item))
			{
				list.Add(item);
			}
		}
		foreach (Skill item2 in list)
		{
			RemoveElement(item2.Guid);
		}
	}

	public void RobotSkillsChanged()
	{
		if (SkillsChanged != null)
		{
			SkillsChanged(SkillNames.None);
		}
		if (mSimDescription.CreatedSim != null && mSimDescription.CreatedSim == PlumbBob.SelectedActor)
		{
			PlumbBob.SelectActor(mSimDescription.CreatedSim);
		}
	}
}
