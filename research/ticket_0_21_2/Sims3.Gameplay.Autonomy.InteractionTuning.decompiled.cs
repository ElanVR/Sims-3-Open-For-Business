using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class InteractionTuning : IPersistGroupAffinity
{
	private class XmlElementLookup
	{
		private Dictionary<string, List<XmlElement>> mDatabase = new Dictionary<string, List<XmlElement>>();

		private List<XmlElement> mEmptyList = new List<XmlElement>();

		public List<XmlElement> this[string name]
		{
			get
			{
				if (mDatabase.TryGetValue(name, out var value))
				{
					return value;
				}
				return mEmptyList;
			}
		}

		public XmlElementLookup(XmlNode root)
		{
			new Dictionary<string, List<XmlElement>>();
			XmlNode firstChild = root.FirstChild;
			if (firstChild != null)
			{
				FindAllXmlElements(firstChild);
			}
		}

		private void FindAllXmlElements(XmlNode n)
		{
			while (n != null)
			{
				if (n.NodeType == XmlNodeType.Element)
				{
					string name = n.Name;
					if (!mDatabase.TryGetValue(name, out var value))
					{
						value = new List<XmlElement>();
						mDatabase[name] = value;
					}
					value.Add((XmlElement)n);
					XmlNode firstChild = n.FirstChild;
					if (firstChild != null)
					{
						FindAllXmlElements(firstChild);
					}
				}
				n = n.NextSibling;
			}
		}
	}

	public enum FieldType
	{
		FirstType = 0,
		InteractionName = FirstType,
		ObjectName = 1,
		OutputCommodity = 2,
		RequiresPosture = 3,
		InvolvesTrait = 4,
		InvolvesBuff = 5,
		Check = 6,
		RestrictsAge = 7,
		AcceptsAge = 8,
		RequiredMotive = 9,
		RequiredSkill = 10,
		RequiredCareer = 11,
		InputCommodity = 12,
		ActionTopic = 13,
		All = 14,
		LastType = 15
	}

	private enum CommodityChangeType : byte
	{
		TimeToRoute,
		Requirement,
		EvaluableChange,
		Change
	}

	[Flags]
	internal enum FlagField : byte
	{
		None = 0,
		ConsiderCodeVersion = 1,
		ActionTopicUnavailableAfterActionFinishes = 2,
		DisallowAutonomous = 4,
		DisallowUserDirected = 8,
		DisallowPlayerSim = 0x10
	}

	private FlagField mFlags;

	public readonly string FullInteractionName;

	public readonly string FullObjectName;

	public readonly string ShortInteractionName;

	public readonly string ShortObjectName;

	public ProductVersion[] CodeVersion;

	public string ScoringFunctionString;

	public string ActionTopic;

	public ScoringFunctionDelegate ScoringFunction;

	public CommodityKind ScoringFunctionOnlyAppliesToSpecificCommodity;

	public bool AlwaysChooseBest;

	public List<CheckWhat> mChecks = new List<CheckWhat>();

	public Tradeoff mTradeoff;

	public Availability Availability = new Availability();

	public PosturePreconditionOptionsData PosturePreconditions;

	public static List<CASAGSAvailabilityFlags> AgesAndSpeciesList = GetAgesAndSpeciesList();

	public static Dictionary<uint, InteractionTuning> sAllTunings = new Dictionary<uint, InteractionTuning>();

	public object PersistGroup => CacheManager.PersistGroup;

	public InteractionTuning(string fullInteractionName, string fullObjectName, string shortInteractionName, string shortObjectName, ProductVersion[] codeVersion, bool considerCodeVersion)
	{
		Availability = new Availability();
		FullInteractionName = fullInteractionName;
		FullObjectName = fullObjectName;
		ShortInteractionName = shortInteractionName;
		ShortObjectName = shortObjectName;
		CodeVersion = codeVersion;
		SetFlags(FlagField.ConsiderCodeVersion, considerCodeVersion);
		string str = FullInteractionName + FullObjectName;
		sAllTunings[ResourceUtils.HashString32(str)] = this;
	}

	public static InteractionTuning NewTuning(string fullInteractionName, string fullObjectName, string shortInteractionName, string shortObjectName, ProductVersion[] codeVersion, bool considerCodeVersion)
	{
		InteractionTuning interactionTuning = new InteractionTuning(fullInteractionName, fullObjectName, shortInteractionName, shortObjectName, codeVersion, considerCodeVersion);
		interactionTuning.mTradeoff = new Tradeoff(shortInteractionName, 1, new List<CommodityChange>(), new List<CommodityChange>(), new ArrayList());
		return interactionTuning;
	}

	public static InteractionTuning LoadTuning(string shortInteractionName, string shortObjectName, XmlDocument doc, bool inGame)
	{
		if (doc != null)
		{
			XmlElementLookup xmlElementLookup = new XmlElementLookup(doc);
			List<XmlElement> list = xmlElementLookup["Interaction"];
			XmlElement xmlElement = list[0];
			string attribute = xmlElement.GetAttribute("name");
			List<XmlElement> list2 = xmlElementLookup["Object"];
			XmlElement xmlElement2 = list2[0];
			string attribute2 = xmlElement2.GetAttribute("name");
			List<XmlElement> list3 = xmlElementLookup["CodeVersion"];
			XmlElement xmlElement3 = ((list3.Count <= 0) ? doc.CreateElement("CodeVersion") : list3[0]);
			string attribute3 = xmlElement3.GetAttribute("considerCodeVersion");
			bool flag = false;
			if (!string.IsNullOrEmpty(attribute3))
			{
				flag = ParserFunctions.ParseBool(attribute3);
			}
			List<ProductVersion> list4 = null;
			ProductVersion[] codeVersion = null;
			if (flag || !inGame)
			{
				ParserFunctions.TryParseCommaSeparatedList(xmlElement3.GetAttribute("name"), out list4, ProductVersion.Undefined);
				if (list4 == null || list4.Count == 0)
				{
					flag = false;
					codeVersion = new ProductVersion[0];
				}
				else
				{
					codeVersion = list4.ToArray();
				}
			}
			if (shortInteractionName == "" || shortObjectName == "")
			{
				shortInteractionName = attribute.Substring(attribute.LastIndexOf('.') + 1);
				if (shortInteractionName.Contains("+"))
				{
					int length = shortInteractionName.LastIndexOf('+');
					shortInteractionName = shortInteractionName.Substring(0, length);
					if (shortInteractionName.Contains("+"))
					{
						shortInteractionName = shortInteractionName.Substring(shortInteractionName.LastIndexOf('+') + 1);
					}
				}
				shortObjectName = attribute2.Substring(attribute2.LastIndexOf('.') + 1);
			}
			InteractionTuning interactionTuning = new InteractionTuning(attribute, attribute2, shortInteractionName, shortObjectName, codeVersion, flag);
			List<XmlElement> list5 = xmlElementLookup["Current_Tuning"];
			foreach (XmlElement item in list5)
			{
				XmlElement xmlElement4 = item as XmlElement;
				foreach (XmlNode childNode in xmlElement4.ChildNodes)
				{
					if (childNode.Name == "Check")
					{
						XmlElement xmlElement5 = childNode as XmlElement;
						string attribute4 = xmlElement5.GetAttribute("type");
						CheckType t = (CheckType)Enum.Parse(typeof(CheckType), attribute4);
						if (xmlElement5.HasAttribute("value"))
						{
							string attribute5 = xmlElement5.GetAttribute("value");
							float result = 0f;
							float.TryParse(attribute5, out result);
							interactionTuning.mChecks.Add(new CheckWhat(t, result));
						}
						else
						{
							interactionTuning.mChecks.Add(new CheckWhat(t, 0f));
						}
					}
				}
			}
			if (true)
			{
				LoadAvailability(xmlElementLookup, interactionTuning, doc, "BaseAvailability");
			}
			List<XmlElement> list6 = xmlElementLookup["Disallow"];
			foreach (XmlElement item2 in list6)
			{
				string attribute6 = item2.GetAttribute("DisallowAutonomous");
				if (attribute6 != "")
				{
					bool.TryParse(attribute6, out var result2);
					interactionTuning.SetFlags(FlagField.DisallowAutonomous, result2);
				}
				string attribute7 = item2.GetAttribute("DisallowUserDirected");
				if (attribute7 != "")
				{
					bool.TryParse(attribute7, out var result3);
					interactionTuning.SetFlags(FlagField.DisallowUserDirected, result3);
				}
				string attribute8 = item2.GetAttribute("DisallowPlayerSim");
				if (attribute8 != "")
				{
					bool.TryParse(attribute8, out var result4);
					interactionTuning.SetFlags(FlagField.DisallowPlayerSim, result4);
				}
			}
			List<XmlElement> list7 = xmlElementLookup["Tradeoff"];
			foreach (XmlElement item3 in list7)
			{
				XmlElementLookup xmlElementLookup2 = new XmlElementLookup(item3);
				string attribute9 = item3.GetAttribute("name");
				List<XmlElement> list8 = xmlElementLookup2["ScoringFunction"];
				Autonomy.Assert(list8.Count <= 1, "Tradeoff must contain <= 1 scoringFunctionNodes node");
				if (list8.Count > 0)
				{
					XmlElement xmlElement6 = list8[0];
					string attribute10 = xmlElement6.GetAttribute("alwaysChooseBest");
					bool alwaysChooseBest = ParserFunctions.ParseBool(attribute10);
					interactionTuning.ScoringFunction = Autonomy.GetScoringFunction(interactionTuning.ScoringFunctionString = xmlElement6.GetAttribute("name"));
					interactionTuning.AlwaysChooseBest = alwaysChooseBest;
					string attribute11 = xmlElement6.GetAttribute("specificCommodity");
					if (attribute11 != null && attribute11 != "")
					{
						ParserFunctions.TryParseEnum(attribute11, out interactionTuning.ScoringFunctionOnlyAppliesToSpecificCommodity, CommodityKind.None);
					}
				}
				List<XmlElement> list9 = xmlElementLookup2["ActionTopic"];
				Autonomy.Assert(list9.Count <= 1, "Too many action topics");
				if (list9.Count > 0)
				{
					XmlElement xmlElement7 = list9[0];
					string attribute12 = xmlElement7.GetAttribute("name");
					interactionTuning.ActionTopic = attribute12;
					string attribute13 = xmlElement7.GetAttribute("ActionTopicUnavailableAfterActionFinishes");
					interactionTuning.SetFlags(FlagField.ActionTopicUnavailableAfterActionFinishes, ParserFunctions.ParseBool(attribute13));
				}
				bool allowRouteLeadIn = true;
				List<XmlElement> list10 = xmlElementLookup2["RouteLeadIn"];
				Autonomy.Assert(list10.Count <= 1, "Tradeoff must contain <=1 route lead in node.");
				if (list10.Count > 0)
				{
					XmlElement xmlElement8 = list10[0];
					string attribute14 = xmlElement8.GetAttribute("allowed");
					allowRouteLeadIn = ParserFunctions.ParseBool(attribute14);
				}
				bool useLocalization = false;
				List<XmlElement> list11 = xmlElementLookup2["Localization"];
				Autonomy.Assert(list11.Count <= 1, "Tradeoff must contain <= 1 Localization node");
				if (list11.Count > 0)
				{
					XmlElement xmlElement9 = list11[0];
					string attribute15 = xmlElement9.GetAttribute("autoGenerate");
					useLocalization = ParserFunctions.ParseBool(attribute15);
				}
				float result5 = 0f;
				bool addRouteToTime = true;
				List<XmlElement> list12 = xmlElementLookup2["Time"];
				Autonomy.Assert(list12.Count <= 1, "Tradeoff must contain <= 1 Time node");
				if (list12.Count > 0)
				{
					XmlElement xmlElement10 = list12[0];
					string attribute16 = xmlElement10.GetAttribute("value");
					float.TryParse(attribute16, out result5);
					string attribute17 = xmlElement10.GetAttribute("addRoute");
					addRouteToTime = ParserFunctions.ParseBool(attribute17);
				}
				bool funExit = false;
				bool stressExit = false;
				bool interruptible = false;
				List<XmlElement> list13 = xmlElementLookup2["Exit"];
				Autonomy.Assert(list13.Count <= 1, "Tradeoff must contain <= 1 Exit node");
				if (list13.Count > 0)
				{
					XmlElement xmlElement11 = list13[0];
					string attribute18 = xmlElement11.GetAttribute("funExit");
					funExit = ParserFunctions.ParseBool(attribute18);
					string attribute19 = xmlElement11.GetAttribute("stressExit");
					stressExit = ParserFunctions.ParseBool(attribute19);
					string attribute20 = xmlElement11.GetAttribute("interruptible");
					interruptible = ParserFunctions.ParseBool(attribute20);
				}
				bool joinableInteraction = false;
				List<XmlElement> list14 = xmlElementLookup2["AskJoinInteraction"];
				Autonomy.Assert(list14.Count <= 1, "Tradeoff must contain <= 1 AskJoinInteraction node");
				if (list14.Count > 0)
				{
					XmlElement xmlElement12 = list14[0];
					string attribute21 = xmlElement12.GetAttribute("joinable");
					joinableInteraction = ParserFunctions.ParseBool(attribute21);
				}
				bool allowPraiseAutonomousReinforcement = false;
				bool allowScoldAutonomousReinforcement = false;
				List<XmlElement> list15 = xmlElementLookup2["AllowAutonomousReinforcement"];
				Autonomy.Assert(list15.Count <= 1, "Tradeoff must contain <= 1 AllowAutonomousReinforcement node");
				if (list15.Count > 0)
				{
					XmlElement xmlElement13 = list15[0];
					string attribute22 = xmlElement13.GetAttribute("allowPraise");
					allowPraiseAutonomousReinforcement = ParserFunctions.ParseBool(attribute22);
					attribute22 = xmlElement13.GetAttribute("allowScold");
					allowScoldAutonomousReinforcement = ParserFunctions.ParseBool(attribute22);
				}
				List<CommodityChange> list16 = new List<CommodityChange>();
				List<CommodityChange> list17 = new List<CommodityChange>();
				List<XmlElement> list18 = xmlElementLookup2["Input"];
				Autonomy.Assert(list18.Count <= 1, "Tradeoff must contain <=1 node");
				if (list18.Count > 0)
				{
					XmlElement xmlElement14 = list18[0];
					XmlNodeList elementsByTagName = xmlElement14.GetElementsByTagName("Change");
					foreach (XmlElement item4 in elementsByTagName)
					{
						CommodityChange commodityChange = ReadCommodityChange(item4);
						if (commodityChange.Commodity != CommodityKind.Time)
						{
							list16.Add(commodityChange);
						}
						else
						{
							result5 = commodityChange.ConstantChange;
						}
					}
				}
				List<XmlElement> list19 = xmlElementLookup2["Output"];
				Autonomy.Assert(list19.Count <= 1, "Tradeoff must contain <=1 node");
				if (list19.Count > 0)
				{
					XmlElement xmlElement15 = list19[0];
					XmlNodeList elementsByTagName2 = xmlElement15.GetElementsByTagName("Change");
					foreach (XmlElement item5 in elementsByTagName2)
					{
						CommodityChange commodityChange2 = ReadCommodityChange(item5);
						if (commodityChange2 != null)
						{
							list17.Add(commodityChange2);
						}
					}
				}
				Tradeoff tradeoff = Tradeoffs.New(attribute9, 0, list16, list17);
				tradeoff.UseLocalization = useLocalization;
				tradeoff.TimeEstimate = result5;
				if (tradeoff.TimeEstimate == 0f)
				{
					tradeoff.TimeEstimate = 1f;
				}
				tradeoff.AddRouteToTime = addRouteToTime;
				tradeoff.AllowRouteLeadIn = allowRouteLeadIn;
				tradeoff.Interruptible = interruptible;
				tradeoff.FunExit = funExit;
				tradeoff.StressExit = stressExit;
				tradeoff.JoinableInteraction = joinableInteraction;
				tradeoff.AllowPraiseAutonomousReinforcement = allowPraiseAutonomousReinforcement;
				tradeoff.AllowScoldAutonomousReinforcement = allowScoldAutonomousReinforcement;
				interactionTuning.mTradeoff = tradeoff;
			}
			List<XmlElement> list20 = xmlElementLookup["PosturePrecondition"];
			if (list20.Count > 0)
			{
				PosturePreconditionOptionsData posturePreconditionOptionsData = new PosturePreconditionOptionsData();
				foreach (XmlElement item6 in list20)
				{
					string attribute23 = item6.GetAttribute("name");
					float result6 = 1f;
					if (item6.HasAttribute("value"))
					{
						string attribute24 = item6.GetAttribute("value");
						if (!float.TryParse(attribute24, out result6))
						{
							Autonomy.AssertFail("InteractionTuning: " + shortInteractionName + ": Malformed value \"" + attribute24 + "\"for precondition " + attribute23);
							continue;
						}
					}
					ParserFunctions.TryParseEnum(attribute23, out var value, CommodityKind.None);
					if (!CommodityTest.IsPosture(value))
					{
						Autonomy.AssertFail("InteractionTuning: " + shortInteractionName + ": Posture precondition commodity " + attribute23 + " is not a posture");
						continue;
					}
					XmlNodeList elementsByTagName3 = item6.GetElementsByTagName("Check");
					PosturePreconditionSetData posturePreconditionSetData = new PosturePreconditionSetData(value, result6);
					if (elementsByTagName3.Count > 0)
					{
						foreach (XmlElement item7 in elementsByTagName3)
						{
							string attribute25 = item7.GetAttribute("name");
							ParserFunctions.TryParseEnum(attribute25, out var value2, CommodityKind.None);
							if (!CommodityTest.IsPostureCheck(value2))
							{
								Autonomy.AssertFail("InteractionTuning: " + shortInteractionName + ": Precondition check commodity " + attribute25 + " for " + attribute23 + " is not a precondition check");
							}
							else
							{
								posturePreconditionSetData.AddCheck(value2);
							}
						}
					}
					posturePreconditionOptionsData.AddOption(posturePreconditionSetData);
				}
				interactionTuning.PosturePreconditions = posturePreconditionOptionsData;
			}
			return interactionTuning;
		}
		return null;
	}

	private static void LoadAvailability(XmlElementLookup xmlElements, InteractionTuning tuning, XmlDocument doc, string name)
	{
		List<XmlElement> list = xmlElements[name];
		foreach (XmlElement item in list)
		{
			XmlElement xmlElement = item as XmlElement;
			foreach (XmlNode childNode in xmlElement.ChildNodes)
			{
				string name2 = childNode.Name;
				switch (name2)
				{
				case "Age":
				{
					XmlElement xmlElement13 = childNode as XmlElement;
					string attribute21 = xmlElement13.GetAttribute("Children");
					string attribute22 = xmlElement13.GetAttribute("Adults");
					string attribute23 = xmlElement13.GetAttribute("Toddlers");
					string attribute24 = xmlElement13.GetAttribute("Teens");
					string attribute25 = xmlElement13.GetAttribute("Elders");
					bool.TryParse(attribute21, out var result14);
					tuning.Availability.Children = result14;
					bool.TryParse(attribute22, out result14);
					tuning.Availability.Adults = result14;
					bool.TryParse(attribute23, out result14);
					tuning.Availability.Toddlers = result14;
					bool.TryParse(attribute24, out result14);
					tuning.Availability.Teens = result14;
					bool.TryParse(attribute25, out result14);
					tuning.Availability.Elders = result14;
					break;
				}
				case "AgeSpeciesAvail":
				case "AgeSpecies":
				{
					XmlElement xmlElement14 = childNode as XmlElement;
					string attribute26 = xmlElement14.GetAttribute("AgeSpeciesValue");
					tuning.Availability.AgeSpeciesAvailabilityFlags = ParserFunctions.ParseAllowableAgeSpecies(attribute26);
					if (name2 == "AgeSpecies" && tuning.Availability.Toddlers)
					{
						tuning.Availability.AgeSpeciesAvailabilityFlags |= CASAGSAvailabilityFlags.HumanBaby;
					}
					break;
				}
				case "MotiveThreshold":
				{
					XmlElement xmlElement11 = childNode as XmlElement;
					string attribute15 = xmlElement11.GetAttribute("MotiveThresholdType");
					string attribute16 = xmlElement11.GetAttribute("MotiveThresholdValue");
					string attribute17 = xmlElement11.GetAttribute("MotiveBelowCheck");
					ParserFunctions.TryParseEnum(attribute15, out tuning.Availability.MotiveThresholdType, CommodityKind.None);
					float.TryParse(attribute16, out tuning.Availability.MotiveThresholdValue);
					bool.TryParse(attribute17, out var result12);
					tuning.Availability.SetFlags(Availability.FlagField.MotiveBelowCheck, result12);
					break;
				}
				case "MoodThreshold":
				{
					XmlElement xmlElement5 = childNode as XmlElement;
					string attribute4 = xmlElement5.GetAttribute("MoodThresholdType");
					ParserFunctions.TryParseEnum(attribute4, out tuning.Availability.MoodThresholdType, MoodThresholdType.None);
					string attribute5 = xmlElement5.GetAttribute("MoodThresholdValue");
					float.TryParse(attribute5, out tuning.Availability.MoodThresholdValue);
					break;
				}
				case "SkillThreshold":
				{
					XmlElement xmlElement17 = childNode as XmlElement;
					string attribute28 = xmlElement17.GetAttribute("SkillThresholdType");
					string attribute29 = xmlElement17.GetAttribute("SkillThresholdValue");
					ParserFunctions.TryParseEnum(attribute28, out tuning.Availability.SkillThresholdType, SkillNames.None);
					int.TryParse(attribute29, out tuning.Availability.SkillThresholdValue);
					break;
				}
				case "ExcludingTrait":
				{
					XmlElement xmlElement4 = childNode as XmlElement;
					string attribute3 = xmlElement4.GetAttribute("type");
					TraitNames value = TraitNames.Unknown;
					if (ParserFunctions.TryParseEnum(attribute3, out value, TraitNames.Unknown))
					{
						if (tuning.Availability.ExcludingTraits == null)
						{
							tuning.Availability.ExcludingTraits = new List<TraitNames>();
						}
						tuning.Availability.ExcludingTraits.Add(value);
					}
					break;
				}
				case "RequiredTrait":
				{
					XmlElement xmlElement10 = childNode as XmlElement;
					string attribute14 = xmlElement10.GetAttribute("type");
					TraitNames value3 = TraitNames.Unknown;
					if (ParserFunctions.TryParseEnum(attribute14, out value3, TraitNames.Unknown))
					{
						if (tuning.Availability.RequiredTraits == null)
						{
							tuning.Availability.RequiredTraits = new List<TraitNames>();
						}
						tuning.Availability.RequiredTraits.Add(value3);
					}
					break;
				}
				case "CareerThreshold":
				{
					XmlElement xmlElement12 = childNode as XmlElement;
					string attribute18 = xmlElement12.GetAttribute("CareerThresholdType");
					string attribute19 = xmlElement12.GetAttribute("CareerThresholdValue");
					string attribute20 = xmlElement12.GetAttribute("IncludePastCareers");
					ParserFunctions.TryParseEnum(attribute18, out tuning.Availability.CareerThresholdType, OccupationNames.Undefined);
					int.TryParse(attribute19, out tuning.Availability.CareerThresholdValue);
					bool.TryParse(attribute20, out var result13);
					tuning.Availability.SetFlags(Availability.FlagField.IncludePastCareers, result13);
					break;
				}
				case "ExcludingBuff":
				{
					XmlElement xmlElement6 = childNode as XmlElement;
					string attribute6 = xmlElement6.GetAttribute("type");
					BuffNames value2 = BuffNames.Undefined;
					if (ParserFunctions.TryParseEnum(attribute6, out value2, BuffNames.Undefined))
					{
						if (tuning.Availability.ExcludingBuffs == null)
						{
							tuning.Availability.ExcludingBuffs = new List<BuffNames>();
						}
						tuning.Availability.ExcludingBuffs.Add(value2);
					}
					break;
				}
				case "RequiredBuff":
				{
					XmlElement xmlElement15 = childNode as XmlElement;
					string attribute27 = xmlElement15.GetAttribute("type");
					BuffNames value4 = BuffNames.Undefined;
					if (ParserFunctions.TryParseEnum(attribute27, out value4, BuffNames.Undefined))
					{
						if (tuning.Availability.RequiredBuffs == null)
						{
							tuning.Availability.RequiredBuffs = new List<BuffNames>();
						}
						tuning.Availability.RequiredBuffs.Add(value4);
					}
					break;
				}
				case "Lot":
				{
					XmlElement xmlElement9 = childNode as XmlElement;
					string attribute9 = xmlElement9.GetAttribute("AllowNonGreetedSimsIfObjectOutside");
					string attribute10 = xmlElement9.GetAttribute("AllowNonGreetedSimsIfObjectOutsideUserDirected");
					string attribute11 = xmlElement9.GetAttribute("AllowGreetedSims");
					string attribute12 = xmlElement9.GetAttribute("AllowOnCommunityLots");
					string attribute13 = xmlElement9.GetAttribute("AllowOnAllLots");
					bool.TryParse(attribute9, out var result7);
					tuning.Availability.SetFlags(Availability.FlagField.AllowNonGreetedSimsIfObjectOutsideAutonomous, result7);
					if (string.IsNullOrEmpty(attribute10))
					{
						tuning.Availability.SetFlags(Availability.FlagField.AllowNonGreetedSimsIfObjectOutsideUserDirected, add: true);
					}
					else
					{
						bool.TryParse(attribute10, out var result8);
						tuning.Availability.SetFlags(Availability.FlagField.AllowNonGreetedSimsIfObjectOutsideUserDirected, result8);
					}
					bool.TryParse(attribute11, out var result9);
					tuning.Availability.SetFlags(Availability.FlagField.AllowGreetedSims, result9);
					bool.TryParse(attribute12, out var result10);
					tuning.Availability.SetFlags(Availability.FlagField.AllowOnCommunityLots, result10);
					bool.TryParse(attribute13, out var result11);
					tuning.Availability.SetFlags(Availability.FlagField.AllowOnAllLots, result11);
					break;
				}
				case "World":
				{
					XmlElement xmlElement16 = childNode as XmlElement;
					if (ParserFunctions.TryParseEnum(xmlElement16.GetAttribute("RestrictionType"), out tuning.Availability.WorldRestrictionType, WorldRestrictionType.None) && tuning.Availability.WorldRestrictionType != WorldRestrictionType.None)
					{
						if (ParserFunctions.TryParseCommaSeparatedList(xmlElement16.GetAttribute("Types"), out var list2, WorldType.Undefined))
						{
							tuning.Availability.WorldRestrictionWorldTypes = list2;
						}
						if (ParserFunctions.TryParseCommaSeparatedList(xmlElement16.GetAttribute("Names"), out var list3, WorldName.Undefined))
						{
							tuning.Availability.WorldRestrictionWorldNames = list3;
						}
					}
					break;
				}
				case "Occult":
				{
					XmlElement xmlElement8 = childNode as XmlElement;
					ParserFunctions.TryParseEnum(xmlElement8.GetAttribute("OccultRestrictionType"), out tuning.Availability.OccultRestrictionType, OccultRestrictionType.Ignore);
					if (xmlElement8.GetAttribute("OccultTypes").StartsWith("0x"))
					{
						if (!int.TryParse(xmlElement8.GetAttribute("OccultTypes").Substring(2), NumberStyles.HexNumber, null, out var result5))
						{
							tuning.Availability.OccultRestrictions = OccultTypes.None;
						}
						else
						{
							tuning.Availability.OccultRestrictions = (OccultTypes)result5;
						}
					}
					else
					{
						tuning.Availability.OccultRestrictions = (OccultTypes)ParserFunctions.ParseInt(xmlElement8.GetAttribute("OccultTypes"), 0);
					}
					if (!bool.TryParse(xmlElement8.GetAttribute("OccultTypesHumanAllowed"), out var result6))
					{
						result6 = true;
					}
					tuning.Availability.SetFlags(Availability.FlagField.OccultRestrictionsHumanDisallowed, !result6);
					break;
				}
				case "Room":
				{
					XmlElement xmlElement7 = childNode as XmlElement;
					string attribute7 = xmlElement7.GetAttribute("AllowInTombRoomAutonomous");
					bool.TryParse(attribute7, out var result3);
					tuning.Availability.SetFlags(Availability.FlagField.AllowInTombRoomAutonomous, result3);
					string attribute8 = xmlElement7.GetAttribute("AllowEvenIfNotAllowedInRoomAutonomous");
					bool.TryParse(attribute8, out var result4);
					tuning.Availability.SetFlags(Availability.FlagField.AllowEvenIfNotAllowedInRoomAutonomous, result4);
					break;
				}
				case "Misc":
				{
					XmlElement xmlElement3 = childNode as XmlElement;
					string attribute = xmlElement3.GetAttribute("DisallowedIfPregnant");
					if (attribute != "")
					{
						bool.TryParse(attribute, out var result);
						tuning.Availability.SetFlags(Availability.FlagField.DisallowedIfPregnant, result);
					}
					string attribute2 = xmlElement3.GetAttribute("DisallowedFromInventory");
					if (attribute2 != "")
					{
						bool.TryParse(attribute2, out var result2);
						tuning.Availability.SetFlags(Availability.FlagField.DisallowedFromInventory, result2);
					}
					break;
				}
				case "Seasons":
				{
					XmlElement xmlElement2 = childNode as XmlElement;
					tuning.Availability.SnowLevelValue = (short)ParserFunctions.ParseInt(xmlElement2.GetAttribute("SnowLevelValue"), 0);
					break;
				}
				}
			}
		}
	}

	public static int GetAvailabilitySkillLevel(InteractionTuning tuning, SkillNames skillName)
	{
		Availability availability = tuning.Availability;
		if (availability.SkillThresholdType == skillName)
		{
			return availability.SkillThresholdValue;
		}
		return -1;
	}

	public bool SaveTuning(string pathName)
	{
		return true;
	}

	private void WriteAvailability(XmlTextWriter writer, string name, int type)
	{
	}

	private static List<CASAGSAvailabilityFlags> GetAgesAndSpeciesList()
	{
		List<CASAGSAvailabilityFlags> list = new List<CASAGSAvailabilityFlags>();
		foreach (CASAGSAvailabilityFlags value in Enum.GetValues(typeof(CASAGSAvailabilityFlags)))
		{
			if (((value & CASAGSAvailabilityFlags.HumanAgeMask) != 0 || (value & CASAGSAvailabilityFlags.AllAnimalsMask) != 0) && value != CASAGSAvailabilityFlags.HumanAgeMask && value != CASAGSAvailabilityFlags.AllHorsesMask && value != CASAGSAvailabilityFlags.AllCatsMask && value != CASAGSAvailabilityFlags.AllDogsMask && value != CASAGSAvailabilityFlags.AllLittleDogsMask && value != CASAGSAvailabilityFlags.AllDomesticAnimalsMask && value != CASAGSAvailabilityFlags.AllWildAnimalsMask && value != CASAGSAvailabilityFlags.AllAnimalsMask && value != CASAGSAvailabilityFlags.All)
			{
				list.Add(value);
			}
		}
		return list;
	}

	public static Dictionary<uint, InteractionTuning> FilterList(Dictionary<uint, InteractionTuning> original, FieldType type, string argument)
	{
		Dictionary<uint, InteractionTuning> dictionary = new Dictionary<uint, InteractionTuning>();
		foreach (KeyValuePair<uint, InteractionTuning> item in original)
		{
			InteractionTuning value = item.Value;
			switch (type)
			{
			case FieldType.FirstType:
				if (value.ShortInteractionName.ToLower().Contains(argument.ToLower()))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.ObjectName:
				if (value.ShortObjectName.ToLower().Contains(argument.ToLower()))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.InputCommodity:
				if (value.HasInputCommodity(argument))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.Check:
				if (value.HasCheck(argument))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.OutputCommodity:
				if (value.HasOutputCommodity(argument))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.RestrictsAge:
				if (value.RestrictsAge(argument, 0) || value.RestrictsAge(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.AcceptsAge:
				if (value.AcceptsAge(argument, 0) || value.AcceptsAge(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.RequiredMotive:
				if (value.RequiredMotive(argument, 0) || value.RequiredMotive(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.RequiredSkill:
				if (value.RequiredSkill(argument, 0) || value.RequiredSkill(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.RequiredCareer:
				if (value.RequiredCareer(argument, 0) || value.RequiredCareer(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.ActionTopic:
				if (value.ActionTopic != null && value.ActionTopic.ToLower().Contains(argument.ToLower()))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.InvolvesTrait:
				if (value.InvolvesTrait(argument, 0) || value.InvolvesTrait(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.InvolvesBuff:
				if (value.InvolvesBuff(argument, 0) || value.InvolvesBuff(argument, 1))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.RequiresPosture:
				if (value.UsesPosture(argument))
				{
					dictionary.Add(item.Key, value);
				}
				break;
			case FieldType.All:
				dictionary.Add(item.Key, value);
				break;
			}
		}
		return dictionary;
	}

	private bool UsesPosture(string argument)
	{
		if (PosturePreconditions != null)
		{
			string value = argument.ToLower();
			foreach (PosturePreconditionSetData option in PosturePreconditions.Options)
			{
				foreach (CommodityKind condition in option.Conditions)
				{
					string text = condition.ToString().ToLower();
					if (text.Contains(value))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private bool InvolvesBuff(string argument, int type)
	{
		string value = argument.ToLower();
		foreach (BuffNames requiredBuff in Availability.RequiredBuffs)
		{
			string text = requiredBuff.ToString().ToLower();
			if (text.Contains(value))
			{
				return true;
			}
		}
		foreach (BuffNames excludingBuff in Availability.ExcludingBuffs)
		{
			string text2 = excludingBuff.ToString().ToLower();
			if (text2.Contains(value))
			{
				return true;
			}
		}
		return false;
	}

	private bool InvolvesTrait(string argument, int type)
	{
		string value = argument.ToLower();
		if (Availability.RequiredTraits != null)
		{
			foreach (TraitNames requiredTrait in Availability.RequiredTraits)
			{
				string text = requiredTrait.ToString().ToLower();
				if (text.Contains(value))
				{
					return true;
				}
			}
		}
		if (Availability.ExcludingTraits != null)
		{
			foreach (TraitNames excludingTrait in Availability.ExcludingTraits)
			{
				string text2 = excludingTrait.ToString().ToLower();
				if (text2.Contains(value))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool RequiredCareer(string argument, int type)
	{
		string text = Availability.CareerThresholdType.ToString().ToLower();
		if (text.Contains(argument.ToLower()))
		{
			return true;
		}
		return false;
	}

	private bool RequiredSkill(string argument, int type)
	{
		string text = Availability.SkillThresholdType.ToString().ToLower();
		if (text.Contains(argument.ToLower()))
		{
			return true;
		}
		return false;
	}

	private bool RequiredMotive(string argument, int type)
	{
		string text = Availability.MotiveThresholdType.ToString().ToLower();
		if (text.Contains(argument.ToLower()))
		{
			return true;
		}
		return false;
	}

	private bool AcceptsAge(string argument, int type)
	{
		string text = argument.ToLower();
		foreach (CASAGSAvailabilityFlags agesAndSpecies in AgesAndSpeciesList)
		{
			if (text.Contains(agesAndSpecies.ToString().ToLower()) && (agesAndSpecies & Availability.AgeSpeciesAvailabilityFlags) != 0)
			{
				return true;
			}
		}
		return false;
	}

	private bool RestrictsAge(string argument, int type)
	{
		string text = argument.ToLower();
		foreach (CASAGSAvailabilityFlags agesAndSpecies in AgesAndSpeciesList)
		{
			if (text.Contains(agesAndSpecies.ToString().ToLower()) && (agesAndSpecies & Availability.AgeSpeciesAvailabilityFlags) == 0)
			{
				return true;
			}
		}
		return false;
	}

	private InteractionTuning()
	{
	}

	private bool HasPosture(string argument)
	{
		string value = argument.ToLower();
		foreach (PosturePreconditionSetData option in PosturePreconditions.Options)
		{
			foreach (CommodityKind condition in option.Conditions)
			{
				string text = condition.ToString().ToLower();
				if (text.Contains(value))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool HasInputCommodity(string argument)
	{
		if (mTradeoff != null)
		{
			string value = argument.ToLower();
			foreach (CommodityChange mInput in mTradeoff.mInputs)
			{
				string text = mInput.Commodity.ToString().ToLower();
				if (text.Contains(value))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool HasCheck(string argument)
	{
		string value = argument.ToLower();
		foreach (CheckWhat mCheck in mChecks)
		{
			string text = mCheck.mType.ToString().ToLower();
			if (text.Contains(value))
			{
				return true;
			}
		}
		return false;
	}

	private bool HasOutputCommodity(string argument)
	{
		if (mTradeoff != null)
		{
			string value = argument.ToLower();
			foreach (CommodityChange mOutput in mTradeoff.mOutputs)
			{
				string text = mOutput.Commodity.ToString().ToLower();
				if (text.Contains(value))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static CommodityChange ReadCommodityChange(XmlElement element)
	{
		string localName = element.LocalName;
		if (ParserFunctions.TryParseEnum(localName, out var value, CommodityChangeType.Change))
		{
			switch (value)
			{
			case CommodityChangeType.TimeToRoute:
				return ReadTimeToRoute(element);
			case CommodityChangeType.Requirement:
				return ReadRequirement(element);
			case CommodityChangeType.Change:
				return ReadChange(element);
			}
		}
		return null;
	}

	private static CommodityChange ReadTimeToRoute(XmlElement element)
	{
		float result = 0f;
		if (element.HasAttribute("extra"))
		{
			string attribute = element.GetAttribute("extra");
			float.TryParse(attribute, out result);
		}
		return Tradeoffs.TimeDistanceCommodityChange(result);
	}

	private static CommodityChange ReadRequirement(XmlElement element)
	{
		return ReadChange(element);
	}

	private static CommodityChange ReadChange(XmlElement element)
	{
		string attribute = element.GetAttribute("type");
		if (!ParserFunctions.TryParseEnum(attribute, out var value, CommodityKind.None))
		{
			return null;
		}
		string attribute2 = element.GetAttribute("advertised");
		if (!float.TryParse(attribute2, out var result))
		{
			return null;
		}
		string attribute3 = element.GetAttribute("locked");
		if (!bool.TryParse(attribute3, out var result2))
		{
			return null;
		}
		string attribute4 = element.GetAttribute("actual");
		if (!float.TryParse(attribute4, out var result3))
		{
			return null;
		}
		string attribute5 = element.GetAttribute("updateType");
		if (!ParserFunctions.TryParseEnum(attribute5, out var value2, OutputUpdateType.ImmediateDelta))
		{
			return null;
		}
		string attribute6 = element.GetAttribute("timeDependsOn");
		if (!bool.TryParse(attribute6, out var result4))
		{
			return null;
		}
		string attribute7 = element.GetAttribute("updateEvenOnFailure");
		bool result5 = false;
		bool.TryParse(attribute7, out result5);
		string attribute8 = element.GetAttribute("toReinforce");
		bool result6 = false;
		if (!string.IsNullOrEmpty(attribute8))
		{
			bool.TryParse(attribute8, out result6);
		}
		string attribute9 = element.GetAttribute("updateAboveAndBelowZero");
		UpdateAboveAndBelowZeroType value3 = UpdateAboveAndBelowZeroType.Either;
		ParserFunctions.TryParseEnum(attribute9, out value3, UpdateAboveAndBelowZeroType.Either);
		return new CommodityChange(value, result, result2, result3, value2, result4, result5, value3, result6);
	}

	internal bool HasFlags(FlagField test)
	{
		return (mFlags & test) == test;
	}

	internal void AddFlags(FlagField add)
	{
		mFlags |= add;
	}

	internal void RemoveFlags(FlagField remove)
	{
		mFlags &= (FlagField)(byte)(~(int)remove);
	}

	internal void SetFlags(FlagField flags, bool add)
	{
		if (add)
		{
			AddFlags(flags);
		}
		else
		{
			RemoveFlags(flags);
		}
	}

	[LoadField("ConsiderCodeVersion")]
	private void LoadFieldConsiderCodeVersion(bool considerCodeVersion)
	{
		if (considerCodeVersion)
		{
			AddFlags(FlagField.ConsiderCodeVersion);
		}
	}

	[LoadField("ActionTopicUnavailableAfterActionFinishes")]
	private void LoadFieldActionTopicUnavailableAfterActionFinishes(bool actionTopicUnavailableAfterActionFinishes)
	{
		if (actionTopicUnavailableAfterActionFinishes)
		{
			AddFlags(FlagField.ActionTopicUnavailableAfterActionFinishes);
		}
	}

	[LoadField("DisallowAutonomous")]
	private void LoadFieldDisallowAutonomous(bool disallowAutonomous)
	{
		if (disallowAutonomous)
		{
			AddFlags(FlagField.DisallowAutonomous);
		}
	}

	[LoadField("DisallowUserDirected")]
	private void LoadFieldDisallowUserDirected(bool disallowUserDirected)
	{
		if (disallowUserDirected)
		{
			AddFlags(FlagField.DisallowUserDirected);
		}
	}

	[LoadField("DisallowPlayerSim")]
	private void LoadFieldDisallowPlayerSim(bool disallowPlayerSim)
	{
		if (disallowPlayerSim)
		{
			AddFlags(FlagField.DisallowPlayerSim);
		}
	}
}
