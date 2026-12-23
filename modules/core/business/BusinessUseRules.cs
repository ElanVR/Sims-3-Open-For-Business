using Sims3.UI.Hud;
using System;
using System.Reflection;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Test-time restrictions also cover dynamically expanded native menus. Queue
 // observers cover native meta interactions and actions pushed without Test.
 public static class BusinessUseRules
 {
  [Persistable]private sealed class Watch
  {
   public ulong Id;
   [Persistable(false)]public Sim Sim;
   [Persistable(false)]public InteractionQueue Queue;
   [Persistable(false)]public InteractionQueue.QueueChangedCallback Callback;
   [Persistable(false)]public bool Busy;
   [Persistable(false)]public int Generation;
   public void Changed(){Enforce(this);}
  }
  [Persistable(false)]private static readonly Dictionary<ulong,Watch> Watches=new Dictionary<ulong,Watch>();
  [Persistable(false)]private static readonly FieldInfo QueueEvent=typeof(InteractionQueue).GetField("QueueChanged",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
  private static bool OwnCallback(Delegate callback)
  {Type type=callback==null||callback.Method==null?null:callback.Method.DeclaringType;return type!=null&&type.Assembly==typeof(BusinessUseRules).Assembly&&type.FullName.StartsWith(typeof(BusinessUseRules).FullName+"+",StringComparison.Ordinal);}
  private static void RemoveCallbacks(InteractionQueue queue)
  {
   if(queue==null||QueueEvent==null)return;
   Delegate listeners=QueueEvent.GetValue(queue)as Delegate;if(listeners==null)return;
   foreach(Delegate callback in listeners.GetInvocationList())if(OwnCallback(callback))queue.QueueChanged-=(InteractionQueue.QueueChangedCallback)callback;
  }
  public static bool Restricted(InteractionDefinition definition,IGameObject target)
  {
   Guard policy=definition as Guard;if(policy!=null)definition=policy.Original;
   SaleUse.Guard sale=definition as SaleUse.Guard;if(sale!=null)definition=sale.Original;
   if(definition==null||definition.GetType().Assembly==typeof(BusinessUseRules).Assembly)return false;
   string action=definition.GetType().FullName;
   if(target is ComputerLaptop||action.IndexOf("ReadBook",StringComparison.OrdinalIgnoreCase)>=0)return true;
   if(action.IndexOf("Homework",StringComparison.OrdinalIgnoreCase)>=0)return true;
   for(Type type=target==null?null:target.GetType();type!=null;type=type.BaseType){
    if(type.Name=="Guitar")return true;
    if(type.Name=="Book"||type.Name=="Bookcase")return action.IndexOf("Read",StringComparison.OrdinalIgnoreCase)>=0||action.IndexOf("Study",StringComparison.OrdinalIgnoreCase)>=0;
   }
   return false;
  }
  // TS2 dish 7F3C9675:2003 Eat - TEST / 2005 Clean Up - TEST fail on 2066
  // 'Dish - In Use?'. The restaurant registers who may still use a reserved dish
  // (actor==null asks whether the target is a reserved dish at all).
  public delegate bool DishUse(Sim actor,IGameObject target);
  [Persistable(false)]public static DishUse ForeignDish;
  private static bool Native(InteractionDefinition definition)
  {Guard policy=definition as Guard;if(policy!=null)definition=policy.Original;SaleUse.Guard sale=definition as SaleUse.Guard;if(sale!=null)definition=sale.Original;return definition!=null&&definition.GetType().Assembly!=typeof(BusinessUseRules).Assembly;}
  // The waiter's native table cleanup is looked up by name; it stays unwrapped
  // and the queue observer still stops it for anyone but the staff.
  private static bool DishGuarded(InteractionDefinition definition,IGameObject target)
  {DishUse rule=ForeignDish;return rule!=null&&Native(definition)&&definition.GetType().FullName.IndexOf("CleanUp",StringComparison.Ordinal)<0&&rule(null,target);}
  public static bool Prohibited(Sim actor,InteractionDefinition definition,IGameObject target,bool autonomous)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||actor==null||actor.HasBeenDestroyed)return false;
   DishUse dish=ForeignDish;if(dish!=null&&Native(definition)&&dish(actor,target))return true;
   BusinessData business=Registry.At(actor.LotCurrent);
   return business!=null&&business.Open&&Restricted(definition,target)&&(actor.Household==null||actor.Household!=Household.ActiveHousehold||autonomous);
  }
  public static bool LastOwner(Sim actor)
  {
   if(actor==null||actor.Household==null||actor.Household!=Household.ActiveHousehold||actor.SimDescription==null||!actor.SimDescription.TeenOrAbove)return false;
   BusinessData b=Registry.At(actor.LotCurrent);
   if(b==null||!b.Open||b.PublicCommunity||!actor.LotCurrent.IsCommunityLot||!Registry.Owns(actor,b)||!Market.OwnsBusinessProperty(b)||BusinessManagers.HasAssignedManager(b))return false;
   foreach(SimDescription member in actor.Household.SimDescriptions){Sim other=member.CreatedSim;
    if(member.TeenOrAbove&&other!=null&&other!=actor&&!other.HasBeenDestroyed&&other.LotCurrent==actor.LotCurrent&&!Leaving(other))return false;
   }
   return true;
  }
  private static bool Leaving(Sim sim)
  {if(sim.InteractionQueue==null)return false;foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is GoHome)return true;return sim.CurrentInteraction is GoHome;}
  private static bool Cancel(Sim sim,InteractionInstance action)
  {if(action==null)return false;bool auto=action.Autonomous||!action.GetInteractionParameters().UserDirected&&action.GetPriority().Level<=InteractionPriorityLevel.Autonomous;
   return Prohibited(sim,action.InteractionDefinition,action.Target,auto)||Bootstrap.Ready&&auto&&action is GoHome&&LastOwner(sim);}
  private static void Enforce(Watch watch)
  {
   // Legacy saved anonymous delegates can restore a null captured Watch.
   // New callbacks have a persistable target and transient runtime references.
   if(watch==null||watch.Busy||!Bootstrap.Ready||watch.Generation!=Bootstrap.Generation||watch.Sim==null||watch.Queue==null)return;
   Watch current;if(!Watches.TryGetValue(watch.Id,out current)||!object.ReferenceEquals(current,watch)||watch.Sim.HasBeenDestroyed||watch.Sim.InteractionQueue!=watch.Queue)return;
   watch.Busy=true;
   try{CustomerDeparture.Observe(watch.Sim);List<InteractionInstance> actions=new List<InteractionInstance>(watch.Queue.InteractionList);InteractionInstance actionNow=watch.Sim.CurrentInteraction;if(actionNow!=null&&!actions.Contains(actionNow))actions.Add(actionNow);
    foreach(InteractionInstance action in actions)if(Cancel(watch.Sim,action)){Bootstrap.Trace("BUSINESS_USE_BLOCKED; sim="+watch.Sim.ObjectId+"; action="+action.GetType().FullName);watch.Queue.CancelInteraction(action,false);}
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessUse.Enforce",ex);}finally{watch.Busy=false;}
  }
  public static void WatchSim(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed||sim.SimDescription==null||sim.InteractionQueue==null)return;ulong id=sim.SimDescription.SimDescriptionId;Watch previous;
   if(Watches.TryGetValue(id,out previous)){if(previous!=null&&previous.Generation==Bootstrap.Generation&&previous.Sim==sim&&previous.Queue==sim.InteractionQueue){Enforce(previous);return;}if(previous!=null)RemoveCallbacks(previous.Queue);Watches.Remove(id);}
   RemoveCallbacks(sim.InteractionQueue);
   Watch watch=new Watch{Id=id,Sim=sim,Queue=sim.InteractionQueue,Generation=Bootstrap.Generation};
   // Retain the 0.31.0 generated method name for old saves, but never subscribe
   // its captured closure again. It is removed by identity from restored queues.
   watch.Callback=delegate{Enforce(watch);};watch.Callback=watch.Changed;
   Watches.Add(id,watch);watch.Queue.QueueChanged+=watch.Callback;Enforce(watch);
  }
  private static void Replace(GameObject obj,InteractionObjectPair old,InteractionObjectPair next)
  {int index=obj.Interactions.IndexOf(old);if(index<0)return;var map=obj.CurrentCommodityInteractionMap;if(map!=null)map.RemoveInteractionForObject(old);obj.Interactions[index]=next;if(map!=null)map.AddInteractionsForObject(next);}
  public static void Bind(GameObject obj)
  {
   if(obj==null||obj.HasBeenDestroyed)return;Sim sim=obj as Sim;if(sim!=null)WatchSim(sim);if(obj.Interactions==null)return;
   foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(!(pair.InteractionDefinition is Guard)&&(Restricted(pair.InteractionDefinition,pair.Target)||DishGuarded(pair.InteractionDefinition,pair.Target)))Replace(obj,pair,new InteractionObjectPair(new Guard{Original=pair.InteractionDefinition},pair.Target));
  }
  public static void Restore(GameObject obj)
  {if(obj==null||obj.HasBeenDestroyed||obj.Interactions==null)return;foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions)){Guard guard=pair.InteractionDefinition as Guard;if(guard!=null)Replace(obj,pair,new InteractionObjectPair(guard.Original,pair.Target));}}
  public static void Refresh()
  {
   foreach(ulong id in new List<ulong>(Watches.Keys)){Watch watch=Watches[id];if(watch==null||watch.Generation!=Bootstrap.Generation||watch.Sim==null||watch.Sim.HasBeenDestroyed||watch.Queue!=watch.Sim.InteractionQueue){if(watch!=null)RemoveCallbacks(watch.Queue);Watches.Remove(id);}}
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())WatchSim(sim);
  }
  public static void Stop()
  {foreach(Watch watch in Watches.Values)if(watch!=null)RemoveCallbacks(watch.Queue);Watches.Clear();foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null)RemoveCallbacks(sim.InteractionQueue);foreach(GameObject obj in Sims3.Gameplay.Queries.GetObjects<GameObject>())Restore(obj);}
  [Persistable,DoesntRequireTuning]public sealed class Guard:InteractionDefinition
  {
   public InteractionDefinition Original;
   public string GetInteractionName(IActor a,IGameObject t,InteractionObjectPair p){return Original.GetInteractionName(a,t,new InteractionObjectPair(Original,t));}
   public string GetInteractionName(ref InteractionInstanceParameters p){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);return Original.GetInteractionName(ref original);}
   public InteractionTestResult Test(ref InteractionInstanceParameters p,ref GreyedOutTooltipCallback tip){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);InteractionTestResult result=Original.Test(ref original,ref tip);if(result!=InteractionTestResult.Pass)return result;if(Prohibited(p.Actor as Sim,Original,p.Target,p.Autonomous))return InteractionTestResult.GenericFail;return result;}
   public InteractionInstance CreateInstance(IGameObject t,IActor a,InteractionPriority p,bool auto,bool cancel){return Original.CreateInstance(t,a,p,auto,cancel);}
   public InteractionInstance CreateInstanceWithCallbacks(IGameObject t,IActor a,InteractionPriority p,bool auto,bool cancel,Callback started,Callback completed,Callback failed){return Original.CreateInstanceWithCallbacks(t,a,p,auto,cancel,started,completed,failed);}
   public InteractionInstance CreateInstanceFromParameters(ref InteractionInstanceParameters p){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);return Original.CreateInstanceFromParameters(ref original);}
   public string[] GetPath(bool female){return Original.GetPath(female);}
   public void AddInteractions(InteractionObjectPair p,IActor actor,List<InteractionObjectPair> results){var expanded=new List<InteractionObjectPair>();Original.AddInteractions(new InteractionObjectPair(Original,p.Target),actor,expanded);foreach(var child in expanded)results.Add(new InteractionObjectPair(new Guard{Original=child.InteractionDefinition},child.Target));}
   public void PopulatePieMenuPicker(ref InteractionInstanceParameters p,out List<ObjectPicker.TabInfo> tabs,out List<ObjectPicker.HeaderInfo> heads,out int count){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);Original.PopulatePieMenuPicker(ref original,out tabs,out heads,out count);}
   public MenuItem.ObjectPickerTitleDelegate GetPickerTitleDelegate(){return Original.GetPickerTitleDelegate();}
  }
 }
}
