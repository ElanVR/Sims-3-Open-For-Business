using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Socializing
{
	[Persistable]
	public class ShortTermContext : IExportableContent
	{
		public const ShortTermContextTypes InitialContext = ShortTermContextTypes.Ok;

		private const uint kHashCurrentSTC = 711047476u;

		private const uint kHashCurrentCommodity = 4280994271u;

		private const uint kHashCurrentCommodityValue = 3956195142u;

		private ShortTermContextTypes mCurrentStc;

		private CommodityTypes mCurrentCommodityType = CommodityTypes.Friendly;

		private float mCurrentCommodityValue;

		private Dictionary<CommodityTypes, Dictionary<SimDescription, float>> mAsymmetricStcProgress = new Dictionary<CommodityTypes, Dictionary<SimDescription, float>>();

		private Dictionary<CommodityTypes, float> mSymmetricStcProgress = new Dictionary<CommodityTypes, float>();

		private SimDescription mPerceivedSim;

		private SimDescription SimA;

		private SimDescription SimB;

		public bool IsPositive
		{
			get
			{
				STCData sTCData = STCData.Get(CurrentSTC);
				return sTCData.IsPositive;
			}
		}

		public bool IsRomantic
		{
			get
			{
				STCData sTCData = STCData.Get(CurrentSTC);
				return sTCData.Commodity == CommodityTypes.Amorous;
			}
		}

		public bool IsFunny
		{
			get
			{
				STCData sTCData = STCData.Get(CurrentSTC);
				return sTCData.Commodity == CommodityTypes.Funny;
			}
		}

		public SimDescription PerceivedSim
		{
			get
			{
				return mPerceivedSim;
			}
		}

		public SimDescription PerceivingSim
		{
			get
			{
				if (mPerceivedSim == SimA)
				{
					return SimB;
				}
				return SimA;
			}
		}

		public ShortTermContextTypes CurrentSTC
		{
			get
			{
				return mCurrentStc;
			}
		}

		public CommodityTypes CurrentCommodity
		{
			get
			{
				return mCurrentCommodityType;
			}
		}

		public float CurrentCommodityValue
		{
			get
			{
				return mCurrentCommodityValue;
			}
		}

		public bool InNegativeContext
		{
			get
			{
				switch (mCurrentCommodityType)
				{
				case CommodityTypes.Boring:
				case CommodityTypes.Creepy:
				case CommodityTypes.Insulting:
				case CommodityTypes.Awkward:
				case CommodityTypes.Steamed:
					return true;
				default:
					return false;
				}
			}
		}

		public ShortTermContext(SimDescription a, SimDescription b)
		{
			mCurrentStc = ShortTermContextTypes.Ok;
			mPerceivedSim = a;
			SimA = a;
			SimB = b;
			if (b.CreatedSim != null && b.CreatedSim.IsActiveSim)
			{
				mPerceivedSim = b;
			}
			Initialize(a, b);
		}

		public ShortTermContext(ShortTermContext copy)
		{
			mCurrentStc = copy.CurrentSTC;
			mCurrentCommodityType = copy.CurrentCommodity;
			mCurrentCommodityValue = copy.CurrentCommodityValue;
			mPerceivedSim = copy.mPerceivedSim;
			SimA = copy.SimA;
			SimB = copy.SimB;
		}

		private ShortTermContext()
		{
		}

		private void Initialize(SimDescription a, SimDescription b)
		{
			foreach (CommodityTypes allPlayableCommodity in CommodityData.AllPlayableCommodities)
			{
				if (CommodityData.IsSymmetric(allPlayableCommodity))
				{
					SetSTC(allPlayableCommodity, null, 0f);
					continue;
				}
				SetSTC(allPlayableCommodity, a, 0f);
				SetSTC(allPlayableCommodity, b, 0f);
			}
			UpdateCurrentSTC(a, b);
		}

		public float GetNewValue(SimDescription sim, CommodityTypes commodity, float change)
		{
			float sTC = GetSTC(commodity, sim);
			sTC += change;
			float num = CommodityData.GetMin(commodity);
			if (sTC < num)
			{
				sTC = num;
			}
			float num2 = CommodityData.GetMax(commodity);
			if (sTC > num2)
			{
				sTC = num2;
			}
			return sTC;
		}

		public void Update(Sim perceivedSim, Sim perceivingSim, CommodityTypes commodity, float amount)
		{
			Update(perceivedSim.SimDescription, perceivingSim.SimDescription, commodity, amount);
		}

		public void Set(Sim perceivedSim, Sim perceivingSim, CommodityTypes commodity, float newValue)
		{
			Set(perceivedSim.SimDescription, perceivingSim.SimDescription, commodity, newValue);
		}

		public void Set(SimDescription perceivedSim, SimDescription perceivingSim, CommodityTypes commodity, float newValue)
		{
			if (commodity != CommodityTypes.Undefined)
			{
				SetSTC(commodity, perceivedSim, newValue);
				OnUpdate(perceivedSim, perceivingSim, commodity);
			}
		}

		public void Update(SimDescription perceivedSim, SimDescription perceivingSim, CommodityTypes commodity, float amount)
		{
			bool flag = true;
			switch (commodity)
			{
			case CommodityTypes.Undefined:
				return;
			case CommodityTypes.Neutral:
			{
				CommodityTypes currentCommodity = CurrentCommodity;
				if (CommodityData.IsPositive(currentCommodity))
				{
					float currentCommodityValue = CurrentCommodityValue;
					SetSTC(currentCommodity, mPerceivedSim, currentCommodityValue * 0.5f);
				}
				commodity = currentCommodity;
				flag = false;
				break;
			}
			case CommodityTypes.Amorous:
				if (amount > 0f && perceivedSim.Reputation == Reputation.DonJuan)
				{
					amount *= RomanceVisibilityState.kStcUpdateMultiplerForAmorousContexts;
				}
				if (perceivingSim.HasTrait(TraitNames.WishedForBeauty))
				{
					amount *= OccultGenie.kStcUpdateMultiplerForAmorousContextsFromWishForBeauty;
				}
				if (perceivedSim.HasTrait(TraitNames.Irresistible))
				{
					amount *= TraitTuning.STCUpdateMultiplerIrresistibleTrait;
				}
				break;
			}
			if (flag)
			{
				float newValue = GetNewValue(perceivedSim, commodity, amount);
				SetSTC(commodity, perceivedSim, newValue);
			}
			OnUpdate(perceivedSim, perceivingSim, commodity);
		}

		public void UpdateOnApologize(SimDescription perceivedSim, SimDescription perceivingSim)
		{
			CommodityTypes commodity = CurrentCommodity;
			float currentCommodityValue = CurrentCommodityValue;
			if (currentCommodityValue >= 100f)
			{
				SetSTC(commodity, perceivedSim, currentCommodityValue * 0.5f);
			}
			else
			{
				commodity = CommodityTypes.Friendly;
				SetSTC(commodity, perceivedSim, 10f);
			}
			OnUpdate(perceivedSim, perceivingSim, commodity);
		}

		private void OnUpdate(SimDescription perceivedSim, SimDescription perceivingSim, CommodityTypes commodity)
		{
			foreach (CommodityTypes allPlayableCommodity in CommodityData.AllPlayableCommodities)
			{
				if (CommodityData.IsSymmetric(allPlayableCommodity))
				{
					ConsiderDecayingSTCProgress(allPlayableCommodity, null, commodity, null);
					continue;
				}
				ConsiderDecayingSTCProgress(allPlayableCommodity, perceivedSim, commodity, perceivedSim);
				ConsiderDecayingSTCProgress(allPlayableCommodity, perceivingSim, commodity, perceivedSim);
			}
			UpdateCurrentSTC(perceivedSim, perceivingSim);
		}

		public ShortTermContextTypes GetSTCForCommodity(CommodityTypes commodity, float value)
		{
			foreach (KeyValuePair<ShortTermContextTypes, STCData> allDatum in STCData.AllData)
			{
				STCData value2 = allDatum.Value;
				if (value2.Commodity == commodity && (float)value2.RangeMin <= value && (float)value2.RangeMax > value)
				{
					return allDatum.Key;
				}
			}
			return ShortTermContextTypes.Undefined;
		}

		public bool IsMaximumSTCForCommodity(ShortTermContextTypes stc, float value)
		{
			STCData sTCData = STCData.Get(stc);
			if ((float)sTCData.RangeMin <= value && (float)sTCData.RangeMax >= value && stc == STCData.NextSTC(stc))
			{
				return true;
			}
			return false;
		}

		public float GetDeltaForDesiredSTC(SimDescription sim, ShortTermContextTypes stc, out CommodityTypes commodity)
		{
			STCData sTCData = STCData.Get(stc);
			commodity = sTCData.Commodity;
			float sTC = GetSTC(commodity, sim);
			return (float)((sTCData.RangeMax + sTCData.RangeMin) / 2) - sTC;
		}

		public int GetRangeOfSTC(ShortTermContextTypes stc)
		{
			STCData sTCData = STCData.Get(stc);
			return sTCData.RangeMax - sTCData.RangeMin;
		}

		public void ChangeToPreviousSTC()
		{
			mCurrentStc = STCData.PreviousSTC(mCurrentStc);
			mCurrentCommodityValue = (float)(STCData.Get(mCurrentStc).RangeMin + STCData.Get(mCurrentStc).RangeMax) * 0.5f;
		}

		public void DecayCurrentCommodityValue(float decayRate)
		{
			float num = 1f / decayRate;
			if (mCurrentCommodityValue > num)
			{
				mCurrentCommodityValue *= decayRate;
			}
			if (mCurrentCommodityValue < 100f)
			{
				mCurrentCommodityValue = 0f;
				mPerceivedSim = SimA;
				SimDescription perceivingSim = SimB;
				if (SimB.CreatedSim != null && SimB.CreatedSim.IsActiveSim)
				{
					mPerceivedSim = SimB;
					perceivingSim = SimA;
				}
				Set(mPerceivedSim, perceivingSim, CommodityTypes.Friendly, 1f);
			}
			else
			{
				mPerceivedSim = SimA;
				SimDescription perceivingSim2 = SimB;
				if (SimB.CreatedSim != null && SimB.CreatedSim.IsActiveSim)
				{
					mPerceivedSim = SimB;
					perceivingSim2 = SimA;
				}
				Set(mPerceivedSim, perceivingSim2, mCurrentCommodityType, mCurrentCommodityValue);
			}
		}

		public void UndoCurrentSTC(CommodityTypes commodity, SimDescription sim, float value)
		{
			SetSTC(commodity, sim, value);
			mCurrentCommodityType = commodity;
			mCurrentCommodityValue = value;
			mCurrentStc = GetSTCForCommodity(commodity, value);
		}

		public bool IsPerceivingSim(Sim sim)
		{
			return mPerceivedSim != sim.SimDescription;
		}

		public bool IsPerceivedSim(Sim sim)
		{
			return mPerceivedSim == sim.SimDescription;
		}

		public bool IsPerceivedSim(SimDescription simDesc)
		{
			return mPerceivedSim == simDesc;
		}

		private void UpdateCurrentSTC(SimDescription actor, SimDescription target)
		{
			UpdateCurrentSTCForDnP(actor, target);
			float num = 0f;
			SimDescription sim = null;
			CommodityTypes commodityTypes = CommodityTypes.Undefined;
			foreach (KeyValuePair<CommodityTypes, Dictionary<SimDescription, float>> item in mAsymmetricStcProgress)
			{
				CommodityTypes key = item.Key;
				Dictionary<SimDescription, float> value = item.Value;
				foreach (KeyValuePair<SimDescription, float> item2 in value)
				{
					float value2 = item2.Value;
					if (value2 > num)
					{
						num = value2;
						commodityTypes = key;
						sim = item2.Key;
					}
				}
			}
			foreach (KeyValuePair<CommodityTypes, float> item3 in mSymmetricStcProgress)
			{
				CommodityTypes key2 = item3.Key;
				float value3 = item3.Value;
				if (value3 > num)
				{
					num = value3;
					commodityTypes = key2;
					sim = null;
				}
			}
			if (commodityTypes != CommodityTypes.Undefined)
			{
				ShortTermContextTypes sTCForCommodity = GetSTCForCommodity(commodityTypes, sim);
				STCData sTCData = STCData.Get(sTCForCommodity);
				if (sTCData.Commodity == CommodityTypes.Amorous && !GroupingSituation.ContinueRomanticSTC(actor, target, sTCForCommodity))
				{
					mCurrentStc = ShortTermContextTypes.Friendly;
					sTCData = STCData.Get(mCurrentStc);
					mCurrentCommodityValue = sTCData.RangeMin;
					mCurrentCommodityType = sTCData.Commodity;
					SetSTC(CommodityTypes.Amorous, target, 1f);
					return;
				}
				mCurrentCommodityType = commodityTypes;
				mCurrentCommodityValue = num;
				mPerceivedSim = sim;
				if (CommodityData.IsSymmetric(commodityTypes))
				{
					SimDescription simDescription = ((Sim.ActiveActor == null) ? null : Sim.ActiveActor.SimDescription);
					if (SimA == simDescription || SimB == simDescription)
					{
						mPerceivedSim = simDescription;
					}
					else
					{
						mPerceivedSim = SimA;
					}
				}
				if (mCurrentStc != sTCForCommodity)
				{
					mCurrentStc = sTCForCommodity;
					UpdateCurrentSTCForDnP(actor, target);
					if (actor.CreatedSim != null && target.CreatedSim != null)
					{
						switch (mCurrentCommodityType)
						{
						case CommodityTypes.Insulting:
							EventTracker.SendEvent(EventTypeId.kInsulting, actor.CreatedSim, target.CreatedSim);
							break;
						case CommodityTypes.Amorous:
							EventTracker.SendEvent(EventTypeId.kFlirting, actor.CreatedSim, target.CreatedSim);
							break;
						case CommodityTypes.Steamed:
							EventTracker.SendEvent(EventTypeId.kFighting, actor.CreatedSim, target.CreatedSim);
							break;
						}
						EventTracker.SendEvent(EventTypeId.kRelationshipChanged, actor.CreatedSim, target.CreatedSim);
						EventTracker.SendEvent(EventTypeId.kRelationshipChanged, target.CreatedSim, actor.CreatedSim);
					}
				}
			}
			else
			{
				mCurrentCommodityType = CommodityTypes.Friendly;
				mCurrentStc = ShortTermContextTypes.Ok;
			}
			if (actor.IsEP11Bot)
			{
				UpdateRobotSTC(actor);
			}
			if (target.IsEP11Bot)
			{
				UpdateRobotSTC(target);
			}
		}

		private void UpdateRobotSTC(SimDescription robot)
		{
			OccultRobot occultRobot = robot.OccultManager.GetOccultType(OccultTypes.Robot) as OccultRobot;
			if (occultRobot != null)
			{
				occultRobot.UpdateFaceVFXStateFromSTC(mCurrentCommodityType);
			}
		}

		private void UpdateCurrentSTCForDnP(SimDescription actor, SimDescription target)
		{
			if (mCurrentStc == ShortTermContextTypes.Flirty)
			{
				Relationship.Get(actor, target, true).LastDayFlirty = SimClock.ElapsedCalendarDays();
			}
		}

		private void ConsiderDecayingSTCProgress(CommodityTypes commodity, SimDescription sim, CommodityTypes increasedCommodity, SimDescription perceivedSim)
		{
			if (commodity != increasedCommodity || (!CommodityData.IsSymmetric(increasedCommodity) && sim != perceivedSim))
			{
				float sTC = GetSTC(commodity, sim);
				sTC = 0f;
				SetSTC(commodity, sim, sTC);
			}
		}

		private ShortTermContextTypes GetSTCForCommodity(CommodityTypes commodity, SimDescription sim)
		{
			float sTC = GetSTC(commodity, sim);
			return GetSTCForCommodity(commodity, sTC);
		}

		public float GetSTC(CommodityTypes commodity, SimDescription sim)
		{
			float value = 0f;
			Dictionary<SimDescription, float> value2;
			if (CommodityData.IsSymmetric(commodity))
			{
				value = mSymmetricStcProgress[commodity];
			}
			else if (mAsymmetricStcProgress.TryGetValue(commodity, out value2))
			{
				value2.TryGetValue(sim, out value);
			}
			return value;
		}

		private void SetSTC(CommodityTypes commodity, SimDescription perceivedSim, float value)
		{
			if (value > 0f)
			{
				value = MathUtils.Clamp(value, 1f, 1000f);
			}
			if (CommodityData.IsSymmetric(commodity))
			{
				mSymmetricStcProgress[commodity] = value;
				return;
			}
			Dictionary<SimDescription, float> value2;
			if (!mAsymmetricStcProgress.TryGetValue(commodity, out value2))
			{
				value2 = new Dictionary<SimDescription, float>();
				mAsymmetricStcProgress.Add(commodity, value2);
			}
			value2[perceivedSim] = value;
		}

		[LoadField("mCurrentSTC")]
		private void LoadFieldCurrentSTC(string currentStc)
		{
			mCurrentStc = Relationship.GetStcEnumValue(currentStc);
		}

		[LoadField("mCurrentCommodity")]
		private void LoadFieldCurrentCommodity(string commodity)
		{
			mCurrentCommodityType = Relationship.GetCommodityEnumValue(commodity);
		}

		[LoadField("mAsymmetricSTCProgress")]
		private void LoadFieldAsymmetricSTCProgress(Dictionary<string, Dictionary<SimDescription, float>> asymmetricStcProgress)
		{
			foreach (KeyValuePair<string, Dictionary<SimDescription, float>> item in asymmetricStcProgress)
			{
				CommodityTypes commodityEnumValue = Relationship.GetCommodityEnumValue(item.Key);
				mAsymmetricStcProgress.Add(commodityEnumValue, item.Value);
			}
		}

		[LoadField("mSymmetricSTCProgress")]
		private void LoadFieldSymmetricSTCProgress(Dictionary<string, float> symmetricStcProgress)
		{
			foreach (KeyValuePair<string, float> item in symmetricStcProgress)
			{
				CommodityTypes commodityEnumValue = Relationship.GetCommodityEnumValue(item.Key);
				mSymmetricStcProgress.Add(commodityEnumValue, item.Value);
			}
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			writer.WriteString(711047476u, mCurrentStc.ToString());
			writer.WriteString(4280994271u, mCurrentCommodityType.ToString());
			writer.WriteFloat(3956195142u, mCurrentCommodityValue);
			return true;
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			string value;
			reader.ReadString(711047476u, out value, "");
			if (!string.IsNullOrEmpty(value))
			{
				mCurrentStc = Relationship.GetStcEnumValue(value);
			}
			reader.ReadString(4280994271u, out value, "Friendly");
			mCurrentCommodityType = Relationship.GetCommodityEnumValue(value);
			reader.ReadFloat(3956195142u, out mCurrentCommodityValue, 0f);
			return true;
		}

		internal void CopyStc(ShortTermContext stc)
		{
			mCurrentStc = stc.mCurrentStc;
			mCurrentCommodityType = stc.mCurrentCommodityType;
			mCurrentCommodityValue = stc.mCurrentCommodityValue;
			mSymmetricStcProgress = stc.mSymmetricStcProgress;
		}
	}
}
