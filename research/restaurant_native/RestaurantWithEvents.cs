using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.RabbitHoles;

public abstract class RestaurantWithEvents : Restaurant
{
	[Persistable(false)]
	protected struct ChosenEvent
	{
		public AlarmHandle mAlarmHandle;

		public EventRestaurant mEvent;
	}

	[Persistable(false)]
	private class RestaurantEventCallbackHelper
	{
		private Sim mSim;

		private RestaurantWithEvents mRestaurant;

		public RestaurantEventCallbackHelper(Sim sim, RestaurantWithEvents restaurant)
		{
			mSim = sim;
			mRestaurant = restaurant;
		}

		public void Callback()
		{
			if (mRestaurant.ChosenEvents.ContainsKey(mSim.ObjectId))
			{
				mRestaurant.ChosenEvents[mSim.ObjectId].mEvent.RunRestaurantEvent(mSim);
				mRestaurant.ChosenEvents.Remove(mSim.ObjectId);
			}
		}
	}

	protected abstract Dictionary<ObjectGuid, ChosenEvent> ChosenEvents { get; }

	protected abstract List<EventRestaurant> EventsList { get; }

	protected static void LoadRestaurantEvents(string tabName, List<EventRestaurant> eventsList)
	{
		XmlDbData xmlDbData = XmlDbData.ReadData("RestaurantEvents");
		XmlDbTable value = null;
		xmlDbData.Tables.TryGetValue(tabName, out value);
		Type type = Type.GetType("Sims3.Gameplay.Objects.RabbitHoles.Restaurant+EventRestaurant,Sims3GameplayObjects");
		if (type == null)
		{
			return;
		}
		Type[] types = new Type[2]
		{
			typeof(XmlDbRow),
			typeof(string)
		};
		ConstructorInfo constructor = type.GetConstructor(types);
		foreach (XmlDbRow row in value.Rows)
		{
			row.GetString("EventName");
			object obj = constructor.Invoke(new object[2] { row, value.Name });
			eventsList.Add((EventRestaurant)obj);
		}
	}

	public override void OnStartedEating(Sim sim, bool bAutonomous, ref bool isSufficientlyFullForStuffed, ref bool hasFatDelta)
	{
		Food.PreEat(sim, this, ref isSufficientlyFullForStuffed, ref hasFatDelta);
		if (bAutonomous)
		{
			return;
		}
		if (!ChosenEvents.ContainsKey(sim.ObjectId))
		{
			List<EventRestaurant> list = new List<EventRestaurant>();
			foreach (EventRestaurant events in EventsList)
			{
				if (events.IsEligible(sim))
				{
					list.Add(events);
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			float num = 0f;
			float num2 = 1f;
			foreach (EventRestaurant item in list)
			{
				float num3 = item.Likelihood(null);
				num += num3;
				num2 *= 1f - num3;
			}
			if (RandomUtil.GetFloat(1f) < num2)
			{
				return;
			}
			float num4 = RandomUtil.GetFloat(num);
			float num5 = 0f;
			ChosenEvent value = default;
			foreach (EventRestaurant item2 in list)
			{
				num5 += item2.Likelihood(null);
				if (num4 <= num5)
				{
					float maxValue = ((sim.CurrentInteraction is EatHere) ? RestaurantTuning.EatLength : RestaurantTuning.DrinkLength);
					float time = RandomUtil.GetFloat(maxValue);
					value.mEvent = item2;
					RestaurantEventCallbackHelper restaurantEventCallbackHelper = new RestaurantEventCallbackHelper(sim, this);
					value.mAlarmHandle = sim.AddAlarm(time, TimeUnit.Minutes, restaurantEventCallbackHelper.Callback, "Restaurant Event", AlarmType.NeverPersisted);
					ChosenEvents.Add(sim.ObjectId, value);
					return;
				}
			}
		}
		base.OnStartedEating(sim, bAutonomous, ref isSufficientlyFullForStuffed, ref hasFatDelta);
	}

	public override void OnFinishedEating(Sim sim, bool isSufficientlyFullForStuffed, bool hasFatDelta)
	{
		Food.PostEat(sim, this, isSufficientlyFullForStuffed, tookABite: true, hasFatDelta);
		if (ChosenEvents.TryGetValue(sim.ObjectId, out var value))
		{
			ChosenEvents.Remove(sim.ObjectId);
			sim.RemoveAlarm(value.mAlarmHandle);
		}
		base.OnFinishedEating(sim, isSufficientlyFullForStuffed, hasFatDelta);
	}
}
