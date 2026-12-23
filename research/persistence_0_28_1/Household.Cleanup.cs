		public static void Cleanup()
		{
			List<Household> list = new List<Household>();
			foreach (Household sHousehold in sHouseholdList)
			{
				if (sHousehold.LotHome != null)
				{
					if (sHousehold.LotHome.Household != sHousehold)
					{
						sHousehold.mLotHome = null;
					}
					else if (sHousehold == sNpcHousehold)
					{
						sHousehold.MoveOut();
					}
				}
				if (sHousehold.VirtualLotHome != null && !sHousehold.VirtualLotHome.VirtualSlotHouseholds.Contains(sHousehold))
				{
					sHousehold.SetVirtualLot(null);
				}
				List<SimDescription> allSimDescriptions = sHousehold.AllSimDescriptions;
				int num = 0;
				while (num < allSimDescriptions.Count)
				{
					if (allSimDescriptions[num] == null)
					{
						allSimDescriptions.RemoveAt(num);
					}
					else
					{
						num++;
					}
				}
			}
			foreach (Household sHousehold2 in sHouseholdList)
			{
				sHousehold2.LogDumpSummary();
				if (sHousehold2.IsSpecialHousehold)
				{
					continue;
				}
				if (sHousehold2.mParent == null)
				{
					list.Add(sHousehold2);
					continue;
				}
				if (sHousehold2.InWorld && sHousehold2.AllSimDescriptions.Count == 0)
				{
					list.Add(sHousehold2);
					continue;
				}
				bool flag = false;
				List<SimDescription> allSimDescriptions2 = sHousehold2.AllSimDescriptions;
				for (int i = 0; i < allSimDescriptions2.Count - 1; i++)
				{
					if (flag)
					{
						break;
					}
					for (int j = i + 1; j < allSimDescriptions2.Count; j++)
					{
						if (flag)
						{
							break;
						}
						if (allSimDescriptions2[i] == allSimDescriptions2[j])
						{
							list.Add(sHousehold2);
							flag = true;
						}
					}
				}
			}
			foreach (Household sHousehold3 in sHouseholdList)
			{
				if (list.Contains(sHousehold3) || sHousehold3.IsSpecialHousehold)
				{
					continue;
				}
				List<SimDescription> allSimDescriptions3 = sHousehold3.AllSimDescriptions;
				foreach (Household sHousehold4 in sHouseholdList)
				{
					if (list.Contains(sHousehold3) || sHousehold3.IsSpecialHousehold)
					{
						continue;
					}
					List<SimDescription> allSimDescriptions4 = sHousehold4.AllSimDescriptions;
					if (sHousehold4 == sHousehold3 || allSimDescriptions3.Count >= allSimDescriptions4.Count)
					{
						continue;
					}
					foreach (SimDescription item in allSimDescriptions3)
					{
						if (allSimDescriptions4.Contains(item))
						{
							if (sHousehold3.LotHome != null && sHousehold3.LotHome.Household == sHousehold3)
							{
								Lot lotHome = sHousehold3.LotHome;
								sHousehold3.MoveOut();
								lotHome.MoveIn(sHousehold4);
							}
							sHousehold3.AllSimDescriptions.Clear();
							list.Add(sHousehold3);
							break;
						}
					}
				}
			}
			foreach (Household sHousehold5 in sHouseholdList)
			{
				if (list.Contains(sHousehold5) || sHousehold5.IsSpecialHousehold)
				{
					continue;
				}
				int num2 = 0;
				while (num2 < sHousehold5.CurrentMembers.AllSimDescriptionList.Count)
				{
					SimDescription simDescription = sHousehold5.CurrentMembers.AllSimDescriptionList[num2];
					if (simDescription.Household == null)
					{
						simDescription.OnHouseholdChanged(sHousehold5, true);
					}
					else if (simDescription.Household != sHousehold5)
					{
						if (!list.Contains(simDescription.Household))
						{
							Household household = simDescription.Household;
							sHousehold5.Remove(simDescription);
							if (!household.Contains(simDescription))
							{
								household.Add(simDescription);
							}
							continue;
						}
						simDescription.OnHouseholdChanged(sHousehold5, true);
					}
					num2++;
				}
				if (sHousehold5.CurrentMembers.Count == 0)
				{
					list.Add(sHousehold5);
				}
			}
			bool flag2 = false;
			if (sTouristHousehold != null && !GameUtils.IsInstalled(ProductVersion.EP1))
			{
				if (!list.Contains(sTouristHousehold))
				{
					list.Add(sTouristHousehold);
				}
				flag2 = true;
			}
			foreach (Household item2 in list)
			{
				if (item2.Proxy != null)
				{
					Simulator.DestroyObject(item2.ObjectId);
					continue;
				}
				item2.Dispose();
				sHouseholdList.Remove(item2);
			}
			if (flag2)
			{
				sTouristHousehold = null;
			}
		}

