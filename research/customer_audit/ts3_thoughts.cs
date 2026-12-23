using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.Gameplay.ThoughtBalloons
{
	[Persistable]
	public class ThoughtBalloonManager
	{
		public delegate void SkewerBalloonEventDelegte(string thumbnailName, ObjectGuid sim, bool show);

		public class CoolDownInfo
		{
			public float time;

			public object key;
		}

		public class WeightedBalloon : IWeightable
		{
			public string mBalloonName;

			public readonly MethodInfo mBalloonFunction;

			public ThoughtBalloonAxis mBalloonAxis;

			public string mDoubleBalloonName;

			public ThoughtBalloonAxis mDoubleBalloonAxis;

			public float mWeight;

			public float Weight
			{
				get
				{
					return mWeight;
				}
			}

			private WeightedBalloon()
			{
			}

			public WeightedBalloon(string balloonName, ThoughtBalloonAxis balloonAxis, string doubleBalloonName, ThoughtBalloonAxis doubleBalloonAxis, float weight)
			{
				if (balloonName.Contains("GetSpeechBalloon"))
				{
					Type typeFromHandle = typeof(Conversation);
					mBalloonFunction = typeFromHandle.GetMethod(balloonName);
					mBalloonName = "";
				}
				else
				{
					mBalloonName = balloonName;
				}
				mBalloonAxis = balloonAxis;
				mDoubleBalloonName = doubleBalloonName;
				mDoubleBalloonAxis = doubleBalloonAxis;
				mWeight = weight;
			}
		}

		[Persistable]
		public class BalloonData : IComparable
		{
			private ThoughtBalloonTypes mBalloonType;

			public string mEffectName;

			public DateAndTime mEnqueueTime;

			public float mDuration;

			public ThoughtBalloonPriority mPriority;

			public ThoughtBallonNumBubbles mNumBubbles;

			public bool mUseThumbnailKey;

			public ThumbnailKey mThumbnailKey;

			public Vector3 mOffset = Vector3.Zero;

			public ThoughtBalloonCooldown mCoolDown = ThoughtBalloonCooldown.Short;

			public ThoughtBalloonFlags mFlags;

			private ThoughtBalloonAxis mAxis;

			private string mIcon = "";

			protected bool mValidBalloon = true;

			public bool IsValid
			{
				get
				{
					return mValidBalloon;
				}
				set
				{
					mValidBalloon = value;
				}
			}

			public string Icon
			{
				get
				{
					return mIcon;
				}
			}

			public ThoughtBalloonTypes BalloonType
			{
				get
				{
					return mBalloonType;
				}
				set
				{
					mBalloonType = value;
					mEffectName = GetEffectName(this);
				}
			}

			public ThoughtBalloonDuration Duration
			{
				set
				{
					mDuration = GetDuration(value);
				}
			}

			public virtual string LowIcon
			{
				get
				{
					return mIcon;
				}
				set
				{
					mIcon = value;
				}
			}

			public virtual ThoughtBalloonAxis LowAxis
			{
				get
				{
					return mAxis;
				}
				set
				{
					mAxis = value;
					mEffectName = GetEffectName(this);
				}
			}

			public virtual ThumbnailKey HighThumbKey
			{
				get
				{
					return default(ThumbnailKey);
				}
			}

			public virtual bool UseHighThumbKey
			{
				get
				{
					return false;
				}
			}

			public virtual string HighIcon
			{
				get
				{
					return "";
				}
			}

			public virtual ThoughtBalloonAxis HighAxis
			{
				get
				{
					return ThoughtBalloonAxis.kInternalCodeDoNotUse;
				}
				set
				{
				}
			}

			public BalloonData()
			{
				mValidBalloon = false;
			}

			public BalloonData(string icon)
				: this(ThoughtBalloonTypes.kThoughtBalloon, ThoughtBalloonPriority.Medium, ThoughtBalloonDuration.Short, ThoughtBalloonCooldown.Short, ThoughtBalloonAxis.kNeutral, icon, ThumbnailKey.kInvalidThumbnailKey, false, ThoughtBalloonFlags.None, Vector3.Zero)
			{
			}

			public BalloonData(ThumbnailKey thumbnailKey)
				: this(ThoughtBalloonTypes.kThoughtBalloon, ThoughtBalloonPriority.Medium, ThoughtBalloonDuration.Short, ThoughtBalloonCooldown.Short, ThoughtBalloonAxis.kNeutral, "", thumbnailKey, true, ThoughtBalloonFlags.None, Vector3.Zero)
			{
			}

			protected BalloonData(ThoughtBalloonTypes type, ThoughtBalloonPriority priority, ThoughtBalloonDuration duration, ThoughtBalloonCooldown coolDown, ThoughtBalloonAxis axis, string icon, ThumbnailKey thumbnailKey, bool useThumbnailKey, ThoughtBalloonFlags thoughtBalloonFlags, Vector3 offSet)
			{
				mEnqueueTime = SimClock.CurrentTime();
				mIcon = icon;
				mDuration = GetDuration(duration);
				mPriority = priority;
				mNumBubbles = ThoughtBallonNumBubbles.kSingleBalloon;
				BalloonType = type;
				mAxis = axis;
				mThumbnailKey = thumbnailKey;
				mUseThumbnailKey = useThumbnailKey;
				mFlags = thoughtBalloonFlags;
				mCoolDown = coolDown;
				mEffectName = GetEffectName(this);
				mOffset = offSet;
				if (!mUseThumbnailKey && string.IsNullOrEmpty(mIcon))
				{
					mValidBalloon = false;
				}
				if (mUseThumbnailKey && mThumbnailKey.mDescKey == ResourceKey.kInvalidResourceKey && !mThumbnailKey.mTemplateObjectId.IsValid)
				{
					mValidBalloon = false;
				}
			}

			public int CompareTo(object o)
			{
				BalloonData balloonData = (BalloonData)o;
				int num = balloonData.mPriority.CompareTo(mPriority);
				if (num == 0)
				{
					if (!(mEnqueueTime > balloonData.mEnqueueTime))
					{
						return -1;
					}
					return 1;
				}
				return num;
			}
		}

		public class DoubleBalloonData : BalloonData
		{
			private ThoughtBalloonAxis mHighBallonAxis;

			private ThumbnailKey mHighBallonThumbKey = default(ThumbnailKey);

			private bool mHighUseThumbKey;

			private string mHighBallonIcon = "";

			public override ThumbnailKey HighThumbKey
			{
				get
				{
					return mHighBallonThumbKey;
				}
			}

			public override bool UseHighThumbKey
			{
				get
				{
					return mHighUseThumbKey;
				}
			}

			public override string HighIcon
			{
				get
				{
					return mHighBallonIcon;
				}
			}

			public override ThoughtBalloonAxis HighAxis
			{
				get
				{
					return mHighBallonAxis;
				}
				set
				{
					mHighBallonAxis = value;
					mEffectName = GetEffectName(this);
				}
			}

			public DoubleBalloonData()
			{
			}

			public DoubleBalloonData(string lowBallonIcon, string highBalloonIcon)
				: this(lowBallonIcon, ThumbnailKey.kInvalidThumbnailKey, false, highBalloonIcon, ThumbnailKey.kInvalidThumbnailKey, false)
			{
			}

			public DoubleBalloonData(ThumbnailKey lowThumbnailKey, string highBalloonIcon)
				: this("", lowThumbnailKey, true, highBalloonIcon, ThumbnailKey.kInvalidThumbnailKey, false)
			{
			}

			public DoubleBalloonData(string lowBallonIcon, ThumbnailKey highThumbnailKey)
				: this(lowBallonIcon, ThumbnailKey.kInvalidThumbnailKey, false, "", highThumbnailKey, true)
			{
			}

			public DoubleBalloonData(ThumbnailKey lowThumbnailKey, ThumbnailKey highThumbnailKey)
				: this("", lowThumbnailKey, true, "", highThumbnailKey, true)
			{
			}

			protected DoubleBalloonData(string lowBalloonIcon, ThumbnailKey lowThumbKey, bool useLowKey, string highBalloonIcon, ThumbnailKey highThumbKey, bool useHighKey)
				: this(ThoughtBalloonTypes.kThoughtBalloon, ThoughtBalloonPriority.Medium, ThoughtBalloonDuration.Short, ThoughtBalloonCooldown.Short, ThoughtBalloonAxis.kNeutral, lowBalloonIcon, lowThumbKey, useLowKey, ThoughtBalloonAxis.kNeutral, highBalloonIcon, highThumbKey, useHighKey, ThoughtBalloonFlags.None)
			{
			}

			protected DoubleBalloonData(ThoughtBalloonTypes type, ThoughtBalloonPriority priority, ThoughtBalloonDuration duration, ThoughtBalloonCooldown coolDown, ThoughtBalloonAxis lowBalloonAxis, string lowBallonIcon, ThumbnailKey lowThumbKey, bool lowUseThumbKey, ThoughtBalloonAxis highBalloonAxis, string highBallonIcon, ThumbnailKey highThumbKey, bool highUseThumbKey, ThoughtBalloonFlags thoughtBalloonFlags)
				: base(type, priority, duration, coolDown, lowBalloonAxis, lowBallonIcon, lowThumbKey, lowUseThumbKey, thoughtBalloonFlags, Vector3.Zero)
			{
				mHighBallonIcon = highBallonIcon;
				mNumBubbles = ThoughtBallonNumBubbles.kDoubleBalloon;
				mHighBallonAxis = highBalloonAxis;
				mHighUseThumbKey = highUseThumbKey;
				mHighBallonThumbKey = highThumbKey;
				mEffectName = GetEffectName(this);
				if (!mHighUseThumbKey && string.IsNullOrEmpty(mHighBallonIcon))
				{
					mValidBalloon = false;
				}
				if (mHighUseThumbKey && mHighBallonThumbKey.mDescKey == ResourceKey.kInvalidResourceKey && !mHighBallonThumbKey.mTemplateObjectId.IsValid)
				{
					mValidBalloon = false;
				}
			}
		}

		private const int kLowOverrideIndex = 2;

		private const int kHighOverrideIndex = 4;

		private const int kMaxNumberOfBalloonsToQueue = 20;

		[Tunable]
		[TunableComment("Duration of short thought balloons")]
		private static float kDurationShort = 5f;

		[TunableComment("Duration of short thought balloons")]
		[Tunable]
		private static float kDurationMedium = 10f;

		[TunableComment("Duration of short thought balloons")]
		[Tunable]
		private static float kDurationLong = 30f;

		[TunableComment("None cooldown of thought balloons")]
		[Tunable]
		private static float kCooldownNone = 0f;

		[Tunable]
		[TunableComment("Short cooldown of thought balloons")]
		private static float kCooldownShort = 10f;

		[Tunable]
		[TunableComment("Medium cooldown of thought balloons")]
		private static float kCooldownMedium = 30f;

		[TunableComment("Long cooldown of thought balloons")]
		[Tunable]
		private static float kCooldownLong = 100f;

		[Persistable(false)]
		private VisualEffect mEffect;

		[Persistable(false)]
		private BalloonData mCurrentBalloon;

		private GameObject mParent;

		[Persistable(false)]
		private List<BalloonData> mPendingBalloons = new List<BalloonData>();

		[Persistable(false)]
		private List<CoolDownInfo> mCoolDownList = new List<CoolDownInfo>();

		private List<ulong> mBalloonBlockers = new List<ulong>();

		public static Dictionary<string, List<WeightedBalloon>> sBalloons = new Dictionary<string, List<WeightedBalloon>>();

		private static Dictionary<string, ThoughtBalloonReferenceKey> mReferencedKeys = new Dictionary<string, ThoughtBalloonReferenceKey>();

		public BalloonData CurrentBalloon
		{
			get
			{
				return mCurrentBalloon;
			}
		}

		public bool AllowBalloons
		{
			get
			{
				return mBalloonBlockers.Count == 0;
			}
		}

		public bool HasBallon
		{
			get
			{
				if (mCurrentBalloon == null)
				{
					return mPendingBalloons.Count > 0;
				}
				return true;
			}
		}

		public bool NeedsToUpdate
		{
			get
			{
				if (mCoolDownList.Count <= 0)
				{
					return HasBallon;
				}
				return true;
			}
		}

		public static event SkewerBalloonEventDelegte sShowSkewerBalloon;

		public ThoughtBalloonManager()
		{
		}

		public ThoughtBalloonManager(GameObject parent)
		{
			mParent = parent;
		}

		public void Dispose()
		{
			RemoveActiveBalloon(false);
		}

		public bool KillBalloon(BalloonData balloon)
		{
			if (mCurrentBalloon == balloon)
			{
				RemoveActiveBalloon(true);
				mCurrentBalloon = null;
				return true;
			}
			if (mPendingBalloons.Remove(balloon))
			{
				return true;
			}
			return false;
		}

		public static void CreateBalloonTable()
		{
			ParseBalloonData(XmlDbData.ReadData("Balloons"));
		}

		public static void ParseBalloonData(XmlDbData data)
		{
			ParseBalloonListData(data, "Idle", "IdleKey", sBalloons);
			ParseBalloonListData(data, "Topic", "Key", sBalloons);
			ParseBalloonListData(data, "Social", "ActionKey", sBalloons);
			ParseBalloonListData(data, "Random", "Key", sBalloons);
			UpdateReferences();
		}

		public static void ParseBalloonListData(XmlDbData data, string tableName, string keyName, Dictionary<string, List<WeightedBalloon>> balloonDictionary)
		{
			XmlDbTable value = null;
			data.Tables.TryGetValue(tableName, out value);
			string text = string.Empty;
			foreach (XmlDbRow row in value.Rows)
			{
				string text2 = row.GetString(keyName);
				if (text2 != string.Empty)
				{
					string text3 = row.GetString("ReferencedKey");
					if (text3 != string.Empty)
					{
						string name = row.GetString("BalloonAxis");
						ThoughtBalloonAxis value2;
						ParserFunctions.TryParseEnum(name, out value2, ThoughtBalloonAxis.kNeutral);
						mReferencedKeys.Add(text2, new ThoughtBalloonReferenceKey(text3, value2));
					}
					else if (!balloonDictionary.ContainsKey(text2))
					{
						string balloonName = row.GetString("BalloonName");
						string name2 = row.GetString("BalloonAxis");
						ThoughtBalloonAxis value3;
						ParserFunctions.TryParseEnum(name2, out value3, ThoughtBalloonAxis.kNeutral);
						string doubleBalloonName = row.GetString("DoubleBalloonName");
						string name3 = row.GetString("DoubleBalloonAxis");
						ThoughtBalloonAxis value4;
						ParserFunctions.TryParseEnum(name3, out value4, ThoughtBalloonAxis.kNeutral);
						float weight = row.GetFloat("Weight");
						List<WeightedBalloon> list = new List<WeightedBalloon>();
						list.Add(new WeightedBalloon(balloonName, value3, doubleBalloonName, value4, weight));
						balloonDictionary.Add(text2, list);
					}
					text = text2;
				}
				else if (text != string.Empty && balloonDictionary.ContainsKey(text))
				{
					List<WeightedBalloon> value5;
					balloonDictionary.TryGetValue(text, out value5);
					string balloonName2 = row.GetString("BalloonName");
					string name4 = row.GetString("BalloonAxis");
					ThoughtBalloonAxis value6;
					ParserFunctions.TryParseEnum(name4, out value6, ThoughtBalloonAxis.kNeutral);
					string doubleBalloonName2 = row.GetString("DoubleBalloonName");
					string name5 = row.GetString("DoubleBalloonAxis");
					ThoughtBalloonAxis value7;
					ParserFunctions.TryParseEnum(name5, out value7, ThoughtBalloonAxis.kNeutral);
					float weight2 = row.GetFloat("Weight");
					value5.Add(new WeightedBalloon(balloonName2, value6, doubleBalloonName2, value7, weight2));
				}
			}
		}

		private static void UpdateReferences()
		{
			foreach (string key in mReferencedKeys.Keys)
			{
				ThoughtBalloonReferenceKey thoughtBalloonReferenceKey = mReferencedKeys[key];
				List<WeightedBalloon> value;
				if (!sBalloons.TryGetValue(thoughtBalloonReferenceKey.ReferenceKey, out value))
				{
					continue;
				}
				List<WeightedBalloon> list = new List<WeightedBalloon>();
				if (thoughtBalloonReferenceKey.Axis != ThoughtBalloonAxis.kNeutral)
				{
					foreach (WeightedBalloon item in value)
					{
						list.Add(new WeightedBalloon(item.mBalloonName, thoughtBalloonReferenceKey.Axis, item.mDoubleBalloonName, item.mDoubleBalloonAxis, item.mWeight));
					}
				}
				else
				{
					list.AddRange(value);
				}
				sBalloons.Add(key, list);
			}
		}

		public static BalloonData GetBalloonData(string actionKey, Sim actor)
		{
			if (actionKey != null && sBalloons.ContainsKey(actionKey))
			{
				BalloonData balloonData = null;
				List<WeightedBalloon> list = sBalloons[actionKey];
				WeightedBalloon weightedBalloon = RandomUtil.GetWeightedRandomObjectFromList(list.ToArray()) as WeightedBalloon;
				if (weightedBalloon.mBalloonFunction != null)
				{
					object[] parameters = new object[1] { actor };
					string text = (string)weightedBalloon.mBalloonFunction.Invoke(null, parameters);
					if (string.IsNullOrEmpty(text))
					{
						return new BalloonData();
					}
					if (actionKey == "Favorite Music")
					{
						FavoriteMusicType value = FavoriteMusicType.None;
						string text2 = text.Replace("cas_favorites_music_i_", string.Empty);
						text2 = text2.Replace("cas_favs_music_i_", string.Empty);
						string[] array = text2.Split('_');
						string[] array2 = array;
						foreach (string name in array2)
						{
							if (ParserFunctions.TryParseEnum(name, out value, FavoriteMusicType.None))
							{
								break;
							}
						}
						if (value == FavoriteMusicType.None)
						{
							value = FavoriteMusicType.Electronica;
						}
						ProductVersion productVersionForStereoStation = Responder.Instance.GetProductVersionForStereoStation(value);
						uint num = ResourceUtils.ProductVersionToGroupId(productVersionForStereoStation);
						ResourceKey objectDescKey = ResourceKey.CreatePNGKey(text, num);
						balloonData = new BalloonData(new ThumbnailKey(objectDescKey, ThumbnailSize.Large));
					}
					else
					{
						balloonData = new BalloonData(text);
					}
					if (balloonData != null && balloonData.IsValid && sBalloons.ContainsKey(balloonData.LowIcon))
					{
						List<WeightedBalloon> list2 = sBalloons[balloonData.LowIcon];
						weightedBalloon = RandomUtil.GetWeightedRandomObjectFromList(list2.ToArray()) as WeightedBalloon;
						balloonData.LowIcon = weightedBalloon.mBalloonName;
					}
				}
				if (weightedBalloon.mDoubleBalloonName != "")
				{
					balloonData = ((!(weightedBalloon.mBalloonName == "")) ? new DoubleBalloonData(weightedBalloon.mBalloonName, weightedBalloon.mDoubleBalloonName) : new DoubleBalloonData(balloonData.LowIcon, weightedBalloon.mDoubleBalloonName));
					balloonData.LowAxis = weightedBalloon.mBalloonAxis;
					balloonData.HighAxis = weightedBalloon.mDoubleBalloonAxis;
					return balloonData;
				}
				if (weightedBalloon.mBalloonName != "")
				{
					balloonData = new BalloonData(weightedBalloon.mBalloonName);
				}
				if (balloonData != null && balloonData.IsValid)
				{
					balloonData.LowAxis = weightedBalloon.mBalloonAxis;
				}
				else
				{
					balloonData = new BalloonData();
				}
				return balloonData;
			}
			return new BalloonData();
		}

		public static BalloonData GetRandomBalloon(Sim actor)
		{
			return GetBalloonData("Random", actor);
		}

		private void ActiveBalloonUpdate()
		{
			if (mCurrentBalloon != null)
			{
				bool flag = SimClock.ElapsedTime(TimeUnit.Minutes, mCurrentBalloon.mEnqueueTime) >= mCurrentBalloon.mDuration;
				if (flag || (mPendingBalloons.Count > 0 && mPendingBalloons[0].mPriority > mCurrentBalloon.mPriority))
				{
					RemoveActiveBalloon(true);
					if (!flag)
					{
						mCurrentBalloon.mCoolDown = ThoughtBalloonCooldown.Ignore;
						AddToQueue(mCurrentBalloon);
					}
					mCurrentBalloon = null;
				}
			}
			if (!AllowBalloons || mEffect != null || mPendingBalloons.Count <= 0)
			{
				return;
			}
			if (SimClock.ElapsedTime(TimeUnit.Minutes, mPendingBalloons[0].mEnqueueTime) < mPendingBalloons[0].mDuration)
			{
				BalloonData balloonData = mPendingBalloons[0];
				mPendingBalloons.Remove(balloonData);
				if (CheckIfAddOrShow(balloonData))
				{
					MakeBalloonActive(balloonData);
				}
				else if (mPendingBalloons.Count > 0)
				{
					ActiveBalloonUpdate();
				}
			}
			else
			{
				mPendingBalloons.Remove(mPendingBalloons[0]);
				if (mPendingBalloons.Count > 0)
				{
					ActiveBalloonUpdate();
				}
			}
		}

		public void Update(float delta)
		{
			ArrayList arrayList = new ArrayList();
			foreach (BalloonData mPendingBalloon in mPendingBalloons)
			{
				if (SimClock.ElapsedTime(TimeUnit.Minutes, mPendingBalloon.mEnqueueTime) >= mPendingBalloon.mDuration)
				{
					arrayList.Add(mPendingBalloon);
				}
			}
			foreach (BalloonData item3 in arrayList)
			{
				mPendingBalloons.Remove(item3);
			}
			arrayList.Clear();
			foreach (CoolDownInfo mCoolDown in mCoolDownList)
			{
				mCoolDown.time -= delta;
				if (mCoolDown.time <= 0f || mCoolDown.key == null)
				{
					arrayList.Add(mCoolDown);
				}
			}
			foreach (CoolDownInfo item4 in arrayList)
			{
				mCoolDownList.Remove(item4);
			}
			ActiveBalloonUpdate();
		}

		private void RemoveActiveBalloon(bool softTransition)
		{
			if (mEffect != null)
			{
				VisualEffect.TransitionType transitionType = ((!softTransition) ? VisualEffect.TransitionType.HardTransition : VisualEffect.TransitionType.SoftTransition);
				mEffect.Stop(transitionType);
				mEffect.Dispose();
				mEffect = null;
			}
			if (sShowSkewerBalloon != null)
			{
				Sim sim = mParent as Sim;
				if (sim != null)
				{
					sShowSkewerBalloon(string.Empty, sim.ObjectId, false);
				}
			}
		}

		private void MakeBalloonActive(BalloonData bData)
		{
			mCurrentBalloon = bData;
			mEffect = VisualEffect.Create(bData.mEffectName);
			ParentEffectToSim();
			bool flag = false;
			bool flag2 = false;
			ulong num = 0uL;
			ulong num2 = 0uL;
			uint num3 = 0u;
			uint num4 = 0u;
			if (bData.mUseThumbnailKey && bData.mThumbnailKey.mDescKey.TypeId == 796721156)
			{
				flag = true;
				num = bData.mThumbnailKey.mDescKey.InstanceId;
				num3 = bData.mThumbnailKey.mDescKey.GroupId;
			}
			else if (bData.LowIcon != "")
			{
				flag = true;
				num = ResourceUtils.HashString64(bData.LowIcon);
			}
			if (bData.mNumBubbles == ThoughtBallonNumBubbles.kDoubleBalloon)
			{
				if (bData.UseHighThumbKey && bData.HighThumbKey.mDescKey.TypeId == 796721156)
				{
					flag2 = true;
					num2 = bData.HighThumbKey.mDescKey.InstanceId;
					num4 = bData.HighThumbKey.mDescKey.GroupId;
				}
				else if (bData.HighIcon != "")
				{
					flag2 = true;
					num2 = ResourceUtils.HashString64(bData.HighIcon);
				}
			}
			if (flag && flag2)
			{
				mEffect.SetEffectDoubleTextureOverride(num, 2, num3, num2, 4, num4);
			}
			else
			{
				if (bData.mPriority == ThoughtBalloonPriority.Extreme_ShowInSkewer && sShowSkewerBalloon != null)
				{
					Sim sim = mParent as Sim;
					if (sim != null && !World.IsObjectOnScreen(sim.ObjectId))
					{
						sShowSkewerBalloon(bData.LowIcon, sim.ObjectId, true);
					}
				}
				SetBalloonEffects(!flag, bData.mThumbnailKey, num, false, num3);
				if (bData.mNumBubbles == ThoughtBallonNumBubbles.kDoubleBalloon)
				{
					SetBalloonEffects(!flag2, bData.HighThumbKey, num2, true, num4);
				}
			}
			mEffect.Start();
		}

		public void ParentEffectToSim()
		{
			if (mEffect == null)
			{
				return;
			}
			Sim sim = mParent as Sim;
			if (sim == null)
			{
				Slot slotName = Slot.FXJoint_1;
				if (mParent.GetSlotPosition(Sim.FXJoints.HatGrip) != Vector3.Empty)
				{
					slotName = Sim.FXJoints.HatGrip;
				}
				if (mCurrentBalloon.mOffset != Vector3.Zero)
				{
					Vector3 positionOfSlot = mParent.GetPositionOfSlot(slotName);
					Vector3 pos = positionOfSlot + mCurrentBalloon.mOffset;
					mEffect.SetPosAndOrient(pos, mParent.ForwardVector, mParent.UpVector);
				}
				else
				{
					mEffect.ParentTo(mParent, slotName);
				}
			}
			else if (mCurrentBalloon.mOffset != Vector3.Zero)
			{
				sim.ParentHeadlineFx(mEffect, Sim.FXJoints.HatGrip, mCurrentBalloon.mOffset);
			}
			else
			{
				sim.ParentHeadlineFx(mEffect);
			}
		}

		private bool SetBalloonEffects(bool useThumbnailKey, ThumbnailKey key, ulong iconHash, bool isHighBalloon, uint groupId)
		{
			if (mEffect == null)
			{
				return false;
			}
			int num = (isHighBalloon ? 4 : 2);
			if (useThumbnailKey)
			{
				key.mSize = ThumbnailSize.Large;
				mEffect.SetEffectThumbnailTextureOverride(key, num);
			}
			else
			{
				if (iconHash == 0)
				{
					mEffect.Dispose();
					mEffect = null;
					return false;
				}
				mEffect.SetEffectTextureOverride(iconHash, num, groupId);
			}
			return true;
		}

		public void AddBlocker(GameObject blocker)
		{
			if (!mBalloonBlockers.Contains(blocker.ObjectId.Value))
			{
				mBalloonBlockers.Add(blocker.ObjectId.Value);
			}
			if (mCurrentBalloon != null)
			{
				bool flag = SimClock.ElapsedTime(TimeUnit.Minutes, mCurrentBalloon.mEnqueueTime) >= mCurrentBalloon.mDuration;
				RemoveActiveBalloon(true);
				if (!flag)
				{
					mCurrentBalloon.mCoolDown = ThoughtBalloonCooldown.Ignore;
					AddToQueue(mCurrentBalloon);
				}
				mCurrentBalloon = null;
			}
		}

		public void RemoveBlocker(GameObject blocker)
		{
			mBalloonBlockers.Remove(blocker.ObjectId.Value);
		}

		public void ShowBalloon(BalloonData bd)
		{
			if (CheckIfAddOrShow(bd) && bd.IsValid)
			{
				AddToQueue(bd);
				ActiveBalloonUpdate();
			}
		}

		private bool CheckIfAddOrShow(BalloonData balloonData)
		{
			Sim sim = mParent as Sim;
			if (sim != null)
			{
				if ((balloonData.mFlags & ThoughtBalloonFlags.ShowIfSleeping) == 0 && sim.IsSleeping)
				{
					return false;
				}
				if (balloonData.BalloonType != ThoughtBalloonTypes.kScreamBalloon && !sim.Posture.AllowNonScreamThoughBalloons)
				{
					return false;
				}
			}
			return true;
		}

		private void AddToQueue(BalloonData bData)
		{
			if (Cheats.sHeadlineEffectsHidden)
			{
				return;
			}
			Sim sim = mParent as Sim;
			if ((sim != null && (!sim.Autonomy.IsRunningHighLODSimulation || ((!sim.SimDescription.IsGhost || sim.InteractionQueue.GetCurrentInteraction() is Urnstone.KillSim) && sim.SimDescription.DeathStyle != SimDescription.DeathType.None))) || (mPendingBalloons.Count >= 20 && bData.mPriority != ThoughtBalloonPriority.Extreme_ShowInSkewer && bData.mPriority != ThoughtBalloonPriority.High))
			{
				return;
			}
			if (bData.mCoolDown != ThoughtBalloonCooldown.Ignore)
			{
				object key;
				if (!string.IsNullOrEmpty(bData.LowIcon))
				{
					if (IsInCoolDownList(bData.LowIcon))
					{
						return;
					}
					key = bData.LowIcon;
				}
				else if (bData.mThumbnailKey.mTemplateObjectId != ObjectGuid.InvalidObjectGuid)
				{
					if (IsInCoolDownList(bData.mThumbnailKey.mTemplateObjectId))
					{
						return;
					}
					key = bData.mThumbnailKey;
				}
				else if (bData.mUseThumbnailKey && bData.mThumbnailKey.mDescKey == ResourceKey.kInvalidResourceKey)
				{
					if (IsInCoolDownList(bData.mThumbnailKey.mDescKey))
					{
						return;
					}
					key = bData.mThumbnailKey;
				}
				else
				{
					if (!bData.mUseThumbnailKey || !(bData.mThumbnailKey != ThumbnailKey.kInvalidThumbnailKey))
					{
						return;
					}
					key = bData.mThumbnailKey;
				}
				CoolDownInfo coolDownInfo = new CoolDownInfo();
				coolDownInfo.key = key;
				coolDownInfo.time = GetCooldown(bData.mCoolDown);
				mCoolDownList.Add(coolDownInfo);
			}
			InsertToQueue(bData);
		}

		private void InsertToQueue(BalloonData bData)
		{
			int i;
			for (i = 0; i != mPendingBalloons.Count && bData.CompareTo(mPendingBalloons[i]) >= 0; i++)
			{
			}
			mPendingBalloons.Insert(i, bData);
		}

		private static float GetDuration(ThoughtBalloonDuration duration)
		{
			switch (duration)
			{
			case ThoughtBalloonDuration.Short:
				return kDurationShort;
			case ThoughtBalloonDuration.Medium:
				return kDurationMedium;
			case ThoughtBalloonDuration.Long:
				return kDurationLong;
			default:
				return kDurationShort;
			}
		}

		private static float GetCooldown(ThoughtBalloonCooldown cooldown)
		{
			switch (cooldown)
			{
			case ThoughtBalloonCooldown.None:
				return kCooldownNone;
			case ThoughtBalloonCooldown.Short:
				return kCooldownShort;
			case ThoughtBalloonCooldown.Medium:
				return kCooldownMedium;
			case ThoughtBalloonCooldown.Long:
				return kCooldownLong;
			default:
				return kCooldownNone;
			}
		}

		private bool IsInCoolDownList(ObjectGuid guid)
		{
			foreach (CoolDownInfo mCoolDown in mCoolDownList)
			{
				if (mCoolDown.key != null && mCoolDown.key.GetType() == typeof(ObjectGuid) && (ObjectGuid)mCoolDown.key == guid)
				{
					return true;
				}
			}
			return false;
		}

		private bool IsInCoolDownList(string icon)
		{
			foreach (CoolDownInfo mCoolDown in mCoolDownList)
			{
				if (mCoolDown.key != null && mCoolDown.key.GetType() == typeof(string) && (string)mCoolDown.key == icon)
				{
					return true;
				}
			}
			return false;
		}

		private bool IsInCoolDownList(ResourceKey resourceKey)
		{
			foreach (CoolDownInfo mCoolDown in mCoolDownList)
			{
				if (mCoolDown.key != null && mCoolDown.key.GetType() == typeof(ResourceKey) && (ResourceKey)mCoolDown.key == resourceKey)
				{
					return true;
				}
			}
			return false;
		}

		private static string GetEffectName(BalloonData bData)
		{
			StringBuilder stringBuilder = new StringBuilder();
			switch (bData.BalloonType)
			{
			case ThoughtBalloonTypes.kSpeechBalloon:
				stringBuilder.Append("speech");
				break;
			case ThoughtBalloonTypes.kThoughtBalloon:
				stringBuilder.Append("thought");
				break;
			case ThoughtBalloonTypes.kScreamBalloon:
				stringBuilder.Append("scream");
				break;
			default:
				return "";
			}
			stringBuilder.Append("BalloonThumbnail");
			stringBuilder.Append(GetAxisString(bData.LowAxis));
			stringBuilder.Append(GetAxisString(bData.HighAxis));
			stringBuilder.Append("Fx");
			return stringBuilder.ToString();
		}

		private static string GetAxisString(ThoughtBalloonAxis axis)
		{
			string result = "";
			switch (axis)
			{
			case ThoughtBalloonAxis.kLike:
				result = "Like";
				break;
			case ThoughtBalloonAxis.kDislike:
				result = "Dislike";
				break;
			case ThoughtBalloonAxis.kNeutral:
				result = "Neutral";
				break;
			}
			return result;
		}

		public void DoReset()
		{
			mBalloonBlockers.Clear();
		}
	}
}
