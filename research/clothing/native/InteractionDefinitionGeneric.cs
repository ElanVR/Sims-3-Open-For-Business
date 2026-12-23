using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Controller;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Interactions;

[Persistable]
public abstract class InteractionDefinition<TActor, TTarget, TInteraction> : InteractionDefinition where TActor : class, IActor where TTarget : class, IGameObject where TInteraction : InteractionInstance, new()
{
	protected delegate string CellTextCallback(SimDescription actor, SimDescription simDescription);

	protected struct SimPickerAdditionalTextColumn
	{
		public string HeaderTextId;

		public string HeaderTooltipId;

		public int Width;

		public CellTextCallback GetCellText;
	}

	protected abstract bool Test(TActor actor, TTarget target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback);

	protected virtual string GetInteractionName(TActor actor, TTarget target, InteractionObjectPair iop)
	{
		InteractionTuning tuning = iop.Tuning;
		string empty = string.Empty;
		if (tuning != null)
		{
			Type targetType = ((target == null) ? typeof(TTarget) : target.GetType());
			string interactionLocalizationKey = InteractionDefinitionUtilities.GetInteractionLocalizationKey(targetType, iop);
			bool isFemale = actor is Sim && (actor as Sim).IsFemale;
			return Localization.LocalizeString(isFemale, interactionLocalizationKey);
		}
		empty = InteractionDefinitionUtilities.GuessShortInteractionNameFromType(iop);
		Attribute.IsDefined(iop.InteractionDefinition.GetType(), typeof(DoesntRequireTuningAttribute));
		return empty;
	}

	public virtual string[] GetPath(bool isFemale)
	{
		return new string[0];
	}

	protected virtual void AddInteractions(InteractionObjectPair iop, TActor actor, TTarget target, List<InteractionObjectPair> results)
	{
		if (iop.CheckIfInteractionValid())
		{
			results.Add(iop);
		}
	}

	public virtual void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
	{
		listObjs = null;
		headers = null;
		NumSelectableRows = 0;
	}

	public virtual MenuItem.ObjectPickerTitleDelegate GetPickerTitleDelegate()
	{
		return null;
	}

	public void AddInteractions(InteractionObjectPair iop, IActor actor, List<InteractionObjectPair> results)
	{
		if (iop.Target != null && iop.CheckIfInteractionValid())
		{
			AddInteractions(iop, (TActor)actor, (TTarget)iop.Target, results);
		}
	}

	protected void PopulateSimPickerAndHideTabs(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, List<Sim> sims, bool includeActor)
	{
		PopulateSimPicker(parameters.Actor as Sim, ref parameters, out listObjs, out headers, sims, includeActor, hideTabs: true);
	}

	protected void PopulateSimPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, List<Sim> sims, bool includeActor)
	{
		PopulateSimPicker(parameters.Actor as Sim, ref parameters, out listObjs, out headers, sims, includeActor, hideTabs: false);
	}

	protected void PopulateSimPicker(Sim actor, ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, List<Sim> sims, bool includeActor, bool hideTabs)
	{
		headers = new List<ObjectPicker.HeaderInfo>();
		listObjs = new List<ObjectPicker.TabInfo>();
		headers.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:Sim", "Ui/Tooltip/ObjectPicker:LastName", 230));
		headers.Add(new ObjectPicker.HeaderInfo("glb_i_relationship_sort_r2", "Ui/Tooltip/ObjectPicker:Relationship", 40, bTextIsImage: true));
		if (actor == null)
		{
			return;
		}
		ObjectPicker.TabInfo tabInfo = new ObjectPicker.TabInfo("shop_all_r2", Localization.LocalizeString("Ui/Caption/ObjectPicker:All"), new List<ObjectPicker.RowInfo>());
		ObjectPicker.TabInfo friendsTab = new ObjectPicker.TabInfo("glb_i_friends_r2", Localization.LocalizeString("Ui/Caption/ObjectPicker:Friends"), new List<ObjectPicker.RowInfo>());
		SimDescription simDescription = actor.SimDescription;
		ulong simDescriptionId = simDescription.SimDescriptionId;
		foreach (Sim sim in sims)
		{
			if ((!includeActor && sim == actor) || sim == null)
			{
				continue;
			}
			if (OccultImaginaryFriend.TryGetOccultFromSim(sim, out var occult) && !occult.IsReal)
			{
				if (occult.OwnerSimDescriptionId != simDescriptionId)
				{
					continue;
				}
				IGameObject target = parameters.Target;
				if (target != null && target.InWorld && target.LotCurrent != sim.LotCurrent)
				{
					continue;
				}
			}
			ObjectPicker.RowInfo row = new ObjectPicker.RowInfo(sim, new List<ObjectPicker.ColumnInfo>());
			PopulateSimPickerRowInfo(ref row, simDescription, sim.SimDescription, ref friendsTab, includeActor);
			tabInfo.RowInfo.Add(row);
		}
		listObjs.Add(tabInfo);
		if (!hideTabs && friendsTab.RowInfo.Count > 0)
		{
			listObjs.Add(friendsTab);
		}
	}

	protected void PopulateSimPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, List<SimDescription> sims, bool includeActor)
	{
		PopulateSimPicker(ref parameters, out listObjs, out headers, sims, includeActor, null);
	}

	protected void PopulateSimPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, List<SimDescription> sims, bool includeActor, List<SimPickerAdditionalTextColumn> additionalColumns)
	{
		headers = new List<ObjectPicker.HeaderInfo>();
		listObjs = new List<ObjectPicker.TabInfo>();
		if (parameters.Actor != null)
		{
			headers.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:Sim", "Ui/Tooltip/ObjectPicker:LastName", 230));
			headers.Add(new ObjectPicker.HeaderInfo("glb_i_relationship_sort_r2", "Ui/Tooltip/ObjectPicker:Relationship", 40, bTextIsImage: true));
		}
		else
		{
			headers.Add(new ObjectPicker.HeaderInfo("Ui/Caption/ObjectPicker:Sim", "Ui/Tooltip/ObjectPicker:LastName", 270));
		}
		if (additionalColumns != null)
		{
			foreach (SimPickerAdditionalTextColumn additionalColumn in additionalColumns)
			{
				headers.Add(new ObjectPicker.HeaderInfo(additionalColumn.HeaderTextId, additionalColumn.HeaderTooltipId, additionalColumn.Width));
			}
		}
		Sim sim = parameters.Actor as Sim;
		SimDescription simDescription = null;
		if (sim != null)
		{
			simDescription = sim.SimDescription;
		}
		ObjectPicker.TabInfo tabInfo = new ObjectPicker.TabInfo("shop_all_r2", Localization.LocalizeString("Ui/Caption/ObjectPicker:All"), new List<ObjectPicker.RowInfo>());
		ObjectPicker.TabInfo friendsTab = new ObjectPicker.TabInfo("glb_i_friends_r2", Localization.LocalizeString("Ui/Caption/ObjectPicker:Friends"), new List<ObjectPicker.RowInfo>());
		foreach (SimDescription sim2 in sims)
		{
			if ((includeActor || sim2 != simDescription) && sim2 != null)
			{
				ObjectPicker.RowInfo row = new ObjectPicker.RowInfo(sim2, new List<ObjectPicker.ColumnInfo>());
				PopulateSimPickerRowInfo(ref row, simDescription, sim2, ref friendsTab, includeActor, additionalColumns);
				tabInfo.RowInfo.Add(row);
			}
		}
		listObjs.Add(tabInfo);
		if (friendsTab.RowInfo.Count > 0)
		{
			listObjs.Add(friendsTab);
		}
	}

	private void PopulateSimPickerRowInfo(ref ObjectPicker.RowInfo row, SimDescription Actor, SimDescription member, ref ObjectPicker.TabInfo friendsTab, bool includeActor)
	{
		PopulateSimPickerRowInfo(ref row, Actor, member, ref friendsTab, includeActor, null);
	}

	private void PopulateSimPickerRowInfo(ref ObjectPicker.RowInfo row, SimDescription Actor, SimDescription member, ref ObjectPicker.TabInfo friendsTab, bool includeActor, List<SimPickerAdditionalTextColumn> additionalColumns)
	{
		if (member == null)
		{
			return;
		}
		ThumbnailKey thumbnailKey = member.GetThumbnailKey(ThumbnailSize.Medium, 0);
		List<ObjectPicker.ColumnInfo> columnInfo = row.ColumnInfo;
		columnInfo.Add(new ObjectPicker.ThumbAndTextColumn(thumbnailKey, member.FullName));
		if (Actor != null)
		{
			Relationship relationship = Relationship.Get(member, Actor, createIfNone: false);
			if (relationship != null)
			{
				LTRData lTRData = LTRData.Get(relationship.LTR.CurrentLTR);
				string relationshipText = lTRData.GetRelationshipText(Actor, member);
				columnInfo.Add(new ObjectPicker.RelationshipColumn(relationship.LTR.Liking, relationshipText, relationship.LTR.CurrentLTR, relationship.IsPetToPetRelationship));
				if (relationship.AreFriends())
				{
					friendsTab.RowInfo.Add(row);
				}
			}
			else if (includeActor && member == Actor)
			{
				columnInfo.Add(new ObjectPicker.RelationshipColumn(member.IsPet && Actor.IsPet));
			}
			else
			{
				columnInfo.Add(new ObjectPicker.RelationshipColumn(0f, Localization.LocalizeString(Actor.IsFemale, "Gameplay/Excel/Socializing/LTR:Stranger"), LongTermRelationshipTypes.Stranger, member.IsPet && Actor.IsPet));
			}
		}
		if (additionalColumns == null)
		{
			return;
		}
		foreach (SimPickerAdditionalTextColumn additionalColumn in additionalColumns)
		{
			columnInfo.Add(new ObjectPicker.TextColumn(additionalColumn.GetCellText(Actor, member)));
		}
	}

	public virtual string GetInteractionName(ref InteractionInstanceParameters parameters)
	{
		return GetInteractionName((TActor)parameters.Actor, (TTarget)parameters.Target, parameters.InteractionObjectPair);
	}

	string InteractionDefinition.GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
	{
		return GetInteractionName((TActor)actor, (TTarget)target, iop);
	}

	public virtual InteractionTestResult Test(ref InteractionInstanceParameters parameters, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		InteractionTestResult interactionTestResult = InteractionTestResult.GenericFail;
		TActor val = parameters.Actor as TActor;
		TTarget val2 = parameters.Target as TTarget;
		if (val == null)
		{
			return InteractionTestResult.Root_Null_Actor;
		}
		if (val2 == null)
		{
			return InteractionTestResult.Root_Null_Target;
		}
		Sim actor = val as Sim;
		IGameObject target = val2;
		for (IGameObject gameObject = val2; gameObject != null; gameObject = gameObject.Parent)
		{
			if (gameObject == LiveDragHelperModel.CachedTopDraggedObject)
			{
				return InteractionTestResult.Root_TargetOnHandTool;
			}
		}
		bool flag = true;
		InteractionTuning tuning = parameters.InteractionObjectPair.Tuning;
		Tradeoff tradeoff = tuning?.mTradeoff;
		if (tuning != null)
		{
			CommodityKind workMotive = val.WorkMotive;
			if (workMotive != CommodityKind.None && tradeoff.SatisfiesCommodity(workMotive))
			{
				flag = false;
			}
			if (parameters.Autonomous)
			{
				if (tuning.HasFlags(InteractionTuning.FlagField.DisallowAutonomous) && flag)
				{
					return InteractionTestResult.Tuning_DisallowAutonomous;
				}
				if (tradeoff.FunExit && val.Motives.FunInteractionTest(funMaxed: false))
				{
					return InteractionTestResult.Tuning_FunInteractionTest;
				}
			}
			else if (tuning.HasFlags(InteractionTuning.FlagField.DisallowUserDirected))
			{
				return InteractionTestResult.Tuning_DisallowUserDirected;
			}
			if (val.IsSelectable && tuning.HasFlags(InteractionTuning.FlagField.DisallowPlayerSim))
			{
				return InteractionTestResult.Tuning_DisallowPlayerSim;
			}
			if (flag)
			{
				interactionTestResult = val.Autonomy.CheckAvailability(parameters.Autonomous, tuning.Availability, parameters.InteractionObjectPair);
				if (interactionTestResult != InteractionTestResult.Pass)
				{
					return interactionTestResult;
				}
			}
		}
		val.Autonomy.UpdateCacheIfNeeded(val2);
		interactionTestResult = InteractionDefinitionUtilities.CommonTests(this, actor, target, parameters);
		if (interactionTestResult != InteractionTestResult.Pass)
		{
			return interactionTestResult;
		}
		interactionTestResult = ((!(this is IMetaInteractionDefinition)) ? InteractionDefinitionUtilities.SpecialCaseTests(this, actor, target, parameters) : MetaInteractionDefinitionUtilities.SpecialCaseTests(actor, target, parameters));
		if (interactionTestResult != InteractionTestResult.Pass)
		{
			return interactionTestResult;
		}
		if (!Test(val, val2, parameters.Autonomous, ref greyedOutTooltipCallback))
		{
			return InteractionTestResult.Def_TestFailed;
		}
		if (tuning != null)
		{
			interactionTestResult = val.Autonomy.CheckAvailabilityTooltip(this, val2, tuning.Availability, parameters, tradeoff, ref greyedOutTooltipCallback);
			if (interactionTestResult != InteractionTestResult.Pass)
			{
				return interactionTestResult;
			}
		}
		interactionTestResult = InteractionDefinitionUtilities.SpecialCaseTooltipTests(this, actor, target, parameters, ref greyedOutTooltipCallback);
		if (interactionTestResult != InteractionTestResult.Pass)
		{
			return interactionTestResult;
		}
		return InteractionTestResult.Pass;
	}

	public InteractionInstance CreateInstance(IGameObject target, IActor actor, InteractionPriority priority, bool isAutonomous, bool cancellableByPlayer)
	{
		InteractionObjectPair iop = new InteractionObjectPair(this, target);
		InteractionInstanceParameters parameters = new InteractionInstanceParameters(iop, actor, priority, isAutonomous, cancellableByPlayer);
		InteractionInstance interactionInstance = CreateInstance(ref parameters);
		interactionInstance.ConfigureInteraction();
		return interactionInstance;
	}

	public InteractionInstance CreateInstanceWithCallbacks(IGameObject target, IActor actor, InteractionPriority priority, bool isAutonomous, bool cancellableByPlayer, Callback onStart, Callback onComplete, Callback onFailed)
	{
		IopWithCallbacks iop = new IopWithCallbacks(this, target, onStart, onComplete, onFailed);
		InteractionInstanceParameters parameters = new InteractionInstanceParameters(iop, actor, priority, isAutonomous, cancellableByPlayer);
		InteractionInstance interactionInstance = CreateInstance(ref parameters);
		interactionInstance.ConfigureInteraction();
		return interactionInstance;
	}

	InteractionInstance InteractionDefinition.CreateInstanceFromParameters(ref InteractionInstanceParameters parameters)
	{
		InteractionInstance interactionInstance = CreateInstance(ref parameters);
		interactionInstance.ConfigureInteraction();
		return interactionInstance;
	}

	protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters)
	{
		TInteraction result = new TInteraction();
		result.Init(ref parameters);
		return result;
	}
}
