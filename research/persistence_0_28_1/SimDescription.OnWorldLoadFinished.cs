		public static void OnWorldLoadFinished()
		{
			bool flag = false;
			int num = 0;
			while (num < sLoadedSimDescriptions.Count)
			{
				SimDescription simDescription = sLoadedSimDescriptions[num];
				if (GameStates.IsIdTravelling(simDescription.SimDescriptionId))
				{
					num++;
					continue;
				}
				flag = false;
				if (simDescription.Household == null)
				{
					if (simDescription.DeathStyle == DeathType.None)
					{
						flag = true;
					}
				}
				else if (!simDescription.Household.AllSimDescriptions.Contains(simDescription))
				{
					flag = true;
				}
				if (flag)
				{
					sLoadedSimDescriptions.RemoveAt(num);
					bool flag2 = true;
					foreach (SimDescription sLoadedSimDescription in sLoadedSimDescriptions)
					{
						if (sLoadedSimDescription.SimDescriptionId == simDescription.SimDescriptionId)
						{
							flag2 = false;
							break;
						}
					}
					MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
					bool flag3 = flag2 && miniSimDescription == null && !GameStates.IsTravelling && !GameStates.IsEditingOtherTown && simDescription.Genealogy != null && simDescription.Genealogy.HasAnyGenealogyRelations();
					if (flag3)
					{
						simDescription.Fixup();
					}
					simDescription.Dispose(flag2, false, flag3, true, true);
				}
				else
				{
					num++;
				}
			}
			FixDataSimBuilder = null;
			GameStates.CleanupEarlyDepatures();
		}

