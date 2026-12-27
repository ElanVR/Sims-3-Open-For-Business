using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.PerformanceObjects;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Fixed posts on native TS3 objects: the bar (native tending), the barista bar and the DJ booth (native set).
 // The post is kept on the employee (StaffData.VenuePostId) because the game's own objects hold no mod data.
 internal static class VenuePosts
 {
  private static int sGeneration=-1;
  private static readonly Dictionary<ulong,double> NextTick=new Dictionary<ulong,double>(),Served=new Dictionary<ulong,double>();
  private static readonly Dictionary<ulong,Sim> Attendants=new Dictionary<ulong,Sim>();
  private static readonly List<string> Reported=new List<string>();
  private static void Fresh(){if(sGeneration==Bootstrap.Generation)return;sGeneration=Bootstrap.Generation;NextTick.Clear();Served.Clear();Attendants.Clear();Reported.Clear();}

  internal static bool Job(object post,out StaffJob job)
  {job=post is BarAdvanced?StaffJob.Bartender:post is BaristaBar?StaffJob.Barista:StaffJob.DJ;return post is BarAdvanced||post is BaristaBar||post is DJTurntable;}
  internal static bool Holds(object keep,StaffJob job){StaffJob own;return Job(keep,out own)&&own==job;}
  internal static bool Usable(GameObject post){return post!=null&&!post.HasBeenDestroyed&&post.InWorld&&!post.IsOnHandTool;}
  internal static string Label(StaffJob job){return job==StaffJob.Bartender?OFBLocalization.Text("Barman"):job==StaffJob.Barista?OFBLocalization.Text("Barista"):OFBLocalization.Text("DJ");}
  internal static string AssignLabel(StaffJob job){return job==StaffJob.Bartender?OFBLocalization.Text("Asignar barman"):job==StaffJob.Barista?OFBLocalization.Text("Asignar barista"):OFBLocalization.Text("Asignar DJ");}
  internal static GameObject Post(BusinessData b,StaffData e)
  {
   if(b==null||e==null||e.VenuePostId==0||!VenueRules.Is(e.Job))return null;Lot lot=Registry.Lot(b);
   GameObject post=GameObject.GetObject(new ObjectGuid(e.VenuePostId));
   return lot!=null&&Usable(post)&&post.LotCurrent==lot&&Holds(post,e.Job)?post:null;
  }
  internal static StaffData Assignee(BusinessData b,GameObject post)
  {if(b!=null&&post!=null)foreach(StaffData e in b.Employees)if(!e.Quit&&VenueRules.Is(e.Job)&&e.VenuePostId==post.ObjectId.Value)return e;return null;}
  internal static Sim SimOf(ulong id){SimDescription d=SimDescription.Find(id);return d==null?null:d.CreatedSim;}
  internal static bool Allowed(SimDescription d,StaffJob job){return d!=null&&d.IsHuman&&(job==StaffJob.Bartender?d.YoungAdultOrAbove:d.TeenOrAbove);}
  internal static void Bind(GameObject obj)
  {
   StaffJob job;if(!Job(obj,out job))return;
   obj.RemoveInteractionByType(VenueAssign.Singleton);obj.AddInteraction(VenueAssign.Singleton);
   if(job==StaffJob.Barista){obj.RemoveInteractionByType(VenueAttend.Singleton);obj.AddInteraction(VenueAttend.Singleton);obj.RemoveInteractionByType(VenueCoffee.Singleton);obj.AddInteraction(VenueCoffee.Singleton);}
  }

  // ------------------------------------------------------------------ the shift
  // Native bars ask for a level of Mixology by venue; TS2 has no such rule, but the native bar refuses the Sim.
  internal static bool Skilled(Sim sim,BarAdvanced bar)
  {if(sim==null||sim.SkillManager==null)return false;sim.SkillManager.AddElement(SkillNames.Bartending);return Bartending.IsSimAllowedToBartend(sim,bar.LotCurrent.GetMetaAutonomyType);}
  // So the post teaches what the venue asks for (user decision, 26/12/2026). A level already reached is kept.
  internal static bool Train(Sim sim,BarAdvanced bar)
  {
   if(Skilled(sim,bar))return true;Bartending.BarData data;if(sim==null||sim.SkillManager==null||!Bartending.TryGetBarData(bar.LotCurrent.GetMetaAutonomyType,out data))return false;
   Skill skill=sim.SkillManager.AddElement(SkillNames.Bartending);if(skill==null)return false;int before=skill.SkillLevel;
   if(before<data.SkillLevelRequired)skill.ForceSkillLevelUp(data.SkillLevelRequired);
   Bootstrap.Trace("VENUE_BARTENDER_TRAINED; sim="+sim.SimDescription.SimDescriptionId+"; before="+before+"; after="+skill.SkillLevel+"; required="+data.SkillLevelRequired);return Skilled(sim,bar);
  }
  internal static void SayUnskilled(Sim listener,Sim worker)
  {Bootstrap.Notify(listener,Localization.LocalizeString(worker.IsFemale,"Gameplay/Objects/Counters/BarProfessional:BartendTakeOverFail"),true);}
  private static bool ReportOnce(string what){if(Reported.Contains(what))return false;Reported.Add(what);Bootstrap.Trace("VENUE_POST_WAIT; "+what);return true;}
  // The game staffs bars with its own role Sims; the assigned employee takes their place.
  private static void Dismiss(GameObject post)
  {IRoleGiver giver=post as IRoleGiver;Role role=giver==null?null:giver.CurrentRole;if(role==null)return;Bootstrap.Trace("VENUE_ROLE_DISMISS; post="+post.ObjectId+"; role="+role.GetType().Name);role.RemoveSimFromRole();}
  // Called from the worker tick, only when the employee is on the lot with an empty queue.
  internal static void Work(BusinessData b,StaffData e,Sim sim)
  {
   try{
    Fresh();GameObject post=Post(b,e);if(post==null||sim==null||sim.InteractionQueue==null||!Allowed(sim.SimDescription,e.Job)||BusinessUI.Called(sim))return;
    if(b.PublicCommunity)return;Dismiss(post);
    BarAdvanced bar=post as BarAdvanced;
    if(bar!=null){
     if(sim.Posture is ITendingPosture&&sim.Posture.HasBeenCanceled){StepAway(sim);return;}
     if(bar.Bartender!=null&&bar.Bartender!=sim){ReportOnce("bar="+bar.ObjectId+"; occupied="+bar.Bartender.SimDescription.SimDescriptionId);return;}
     if(!Train(sim,bar)){if(ReportOnce("bar="+bar.ObjectId+"; unskilled="+e.SimId))SayUnskilled(Registry.Owner(b),sim);return;}
     if(Tending(sim,bar))sim.InteractionQueue.Add(BarAdvanced.GetIdleTendInteraction(bar,sim,new InteractionPriority(InteractionPriorityLevel.High),true,true));
     else bar.PushRoleStartingInteraction(sim);
     return;
    }
    BaristaBar cafe=post as BaristaBar;if(cafe!=null){if(Attendant(cafe)==null)Attend(cafe,sim);return;}
    DJTurntable booth=post as DJTurntable;
    if(booth==null||booth.DJOwnerSim!=null||booth.IsPlayingMusic())return;
    // The native set ends at once in a club outside its hours.
    if(booth.LotCurrent.IsCommunityLot&&!booth.LotCurrent.IsOpenVenue()){ReportOnce("booth="+booth.ObjectId+"; venue=closed");return;}
    InteractionInstance play=new DJTurntable.DoPlay.Definition(string.Empty,DJTurntable.DoPlays.PlayTrack,Genre(booth,sim)).CreateInstance(booth,sim,new InteractionPriority(InteractionPriorityLevel.High),false,true);
    sim.InteractionQueue.Add(play);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenuePosts.Work",ex);}
  }
  private static int Genre(DJTurntable booth,Sim sim)
  {
   int level=booth.GetDJLevel(sim);List<int> genres=new List<int>();int[] unlock=DJTurntable.kGenreUnlockLevels;
   for(int n=0;n<unlock.Length&&n<booth.RandomGenreIndex;n++)if(unlock[n]<=Math.Max(0,level))genres.Add(n);
   return genres.Count==0?0:RandomUtil.GetRandomObjectFromList(genres);
  }
  internal static bool Tending(Sim sim,BarAdvanced bar){return bar!=null&&sim!=null&&bar.Bartender==sim&&sim.Posture is ITendingPosture&&sim.Posture.Container==bar&&!sim.Posture.HasBeenCanceled;}
  private static bool Stepping(InteractionInstance action){return action!=null&&action.GetType().Name=="StopTending";}
  // The native way out of the bar runs once per canceled posture: if it was lost, nothing else frees the Sim.
  private static bool StepAway(Sim sim)
  {
   Posture posture=sim.Posture;if(!(posture is ITendingPosture))return false;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(Stepping(action))return true;
   if(!posture.HasBeenCanceled){posture.CancelPosture(sim);return true;}
   InteractionInstance leave=posture.GetStandingTransition();if(leave==null)return false;leave.Hidden=true;Bootstrap.Trace("VENUE_STEP_AWAY; sim="+sim.SimDescription.SimDescriptionId);return sim.InteractionQueue.AddNext(leave);
  }
  // Native duty actions of the post that must survive the distraction sweep (they count as autonomous).
  internal static bool Duty(Sim sim,InteractionInstance action)
  {
   if(sim==null||action==null)return false;BarAdvanced bar=action.Target as BarAdvanced;
   if(bar!=null)return bar.Bartender==sim||action.GetType().Name=="Tend";
   return action is DJTurntable.DoPlay;
  }
  // The post only waits for customers: an order from the owner may take the employee now.
  internal static bool Waiting(Sim sim)
  {
   InteractionInstance action=sim==null?null:sim.CurrentInteraction;if(action==null)return false;
   return action is VenueAttend||action is DJTurntable.DoPlay||action.Target is BarAdvanced&&action.GetType().Name=="IdleTend";
  }
  // An order or a social from the player takes the DJ out of the set (bar and barista stop by themselves).
  internal static void Yield(Sim sim)
  {DJTurntable.DoPlay play=sim==null?null:sim.CurrentInteraction as DJTurntable.DoPlay;if(play!=null&&BusinessUI.Called(sim,typeof(DJTurntable.DoPlay)))sim.InteractionQueue.CancelInteraction(play,false);}
  // Break, end of the shift, other task: the employee leaves the post.
  internal static void Leave(Sim sim)
  {
   try{
    if(sim==null||sim.HasBeenDestroyed||sim.InteractionQueue==null)return;
    foreach(InteractionInstance action in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(!Stepping(action)&&(action is VenueAttend||Duty(sim,action)))sim.InteractionQueue.CancelInteraction(action,false);
    StepAway(sim);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenuePosts.Leave",ex);}
  }

  // ------------------------------------------------------------------ customers
  internal static void Tick(BusinessSession session)
  {
   try{
    Fresh();BusinessData b=session==null?null:session.Business;if(b==null||!b.Open||b.PublicCommunity||session.Lot==null)return;double next;double now=Bootstrap.Now;
    foreach(StaffData e in b.Employees)if(VenueRules.Is(e.Job)&&e.VenuePostId!=0)Yield(SimOf(e.SimId));
    if(NextTick.TryGetValue(b.LotId,out next)&&now<next&&next-now<=VenueRules.TickMinutes)return;NextTick[b.LotId]=now+VenueRules.TickMinutes;
    foreach(StaffData e in b.Employees){
     if(e.Quit||e.OnBreak||e.SentHome||e.Unassigned||!VenueRules.Serves(e.Job))continue;GameObject post=Post(b,e);Sim worker=SimOf(e.SimId);if(post==null||worker==null)continue;
     BarAdvanced bar=post as BarAdvanced;BaristaBar cafe=post as BaristaBar;
     if(bar!=null?!Tending(worker,bar):Attendant(cafe)!=worker)continue;Invite(session,b,post,worker,e.Job,now);
    }
    // TS2 "Work as Barista": the owner's family serves customers too, without holding the post.
    foreach(Sim self in new List<Sim>(Attendants.Values)){
     VenueAttend action=self==null||self.HasBeenDestroyed?null:self.CurrentInteraction as VenueAttend;if(action==null||action.Target.LotCurrent!=session.Lot)continue;
     StaffData hired=Assignee(b,action.Target);if(hired==null||hired.SimId!=self.SimDescription.SimDescriptionId)Invite(session,b,action.Target,self,StaffJob.Barista,now);
    }
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("VenuePosts.Tick",ex);}
  }
  // Watching the DJ outranks anything a Sim does on their own and never ends: without this nobody in front of
  // the booth would ever order. A customer busy with one of the mod's own actions finishes it first.
  private static InteractionPriority Thirst(BusinessData b,Sim customer)
  {
   InteractionInstance action=customer.CurrentInteraction;bool music=action is DJTurntable.WatchDJForTips;
   if(!music&&(action==null||action.GetType().Namespace!=typeof(VenuePosts).Namespace))foreach(StaffData e in b.Employees)if(e.Job==StaffJob.DJ){DJTurntable booth=Post(b,e)as DJTurntable;if(booth!=null&&booth.IsPlayingMusic())music=true;}
   return music?new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior,100f):new InteractionPriority(InteractionPriorityLevel.Autonomous);
  }
  private static void Invite(BusinessSession session,BusinessData b,GameObject post,Sim worker,StaffJob job,double now)
  {
     BarAdvanced bar=post as BarAdvanced;BaristaBar cafe=post as BaristaBar;if(RandomUtil.GetInt(0,99)>=VenueRules.CustomerChance)return;
     Sim customer=Customer(session,b,worker,cafe!=null,now);if(customer==null)return;
     InteractionInstance order;
     if(cafe!=null)order=VenueCoffee.Order(cafe,customer,null,Thirst(b,customer),true);
     else order=(bar.LotCurrent.IsResidentialLot?BarAdvanced.OrderDrinkOnResidentalLot.Singleton:BarAdvanced.OrderDrink.Singleton).CreateInstance(bar,customer,Thirst(b,customer),true,true);
     bool added=order!=null&&customer.InteractionQueue.Add(order);if(added)Served[customer.SimDescription.SimDescriptionId]=now;
     Bootstrap.Trace("VENUE_CUSTOMER; post="+post.ObjectId+"; job="+job+"; customer="+customer.SimDescription.SimDescriptionId+"; added="+added);
  }
  private static Sim Customer(BusinessSession session,BusinessData b,Sim worker,bool pays,double now)
  {
   List<Sim> found=new List<Sim>();
   foreach(VisitData v in session.Customers){
    Sim sim=v.Sim;if(sim==null||sim==worker||sim.HasBeenDestroyed||v.Phase!=VisitPhase.Browsing||v.DiningParty!=null||CustomerDuty.Protected(v)||sim.IsSelectable||sim.LotCurrent!=session.Lot||sim.InteractionQueue==null||sim.InteractionQueue.Count>1||!sim.SimDescription.IsHuman||!sim.SimDescription.TeenOrAbove)continue;
    InteractionInstance action=sim.CurrentInteraction;if(action!=null&&(action.Target is BarAdvanced||action.Target is BaristaBar))continue;
    double last;if(Served.TryGetValue(v.SimId,out last)&&!VenueRules.Due(last,now,VenueRules.RestMinutes))continue;
    if(pays&&!Affords(sim,b))continue;found.Add(sim);
   }
   return found.Count==0?null:RandomUtil.GetRandomObjectFromList(found);
  }

  // ------------------------------------------------------------------ barista
  internal static Sim Attendant(BaristaBar bar)
  {
   Fresh();Sim sim;if(bar==null||!Attendants.TryGetValue(bar.ObjectId.Value,out sim))return null;
   VenueAttend action=sim==null||sim.HasBeenDestroyed?null:sim.CurrentInteraction as VenueAttend;
   if(action!=null&&action.Target==bar)return sim;Attendants.Remove(bar.ObjectId.Value);return null;
  }
  internal static void Enter(BaristaBar bar,Sim sim){Fresh();Attendants[bar.ObjectId.Value]=sim;}
  internal static void Exit(BaristaBar bar,Sim sim){Sim now;if(bar!=null&&Attendants.TryGetValue(bar.ObjectId.Value,out now)&&now==sim)Attendants.Remove(bar.ObjectId.Value);}
  internal static bool Attend(BaristaBar bar,Sim sim)
  {InteractionInstance attend=VenueAttend.Singleton.CreateInstance(bar,sim,new InteractionPriority(sim.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.High),false,true);return attend!=null&&sim.InteractionQueue.Add(attend);}
  // The owner's family works at any time; an employee during the shift (TS2 "Work as Barista").
  internal static bool MayAttend(BaristaBar bar,Sim sim)
  {
   if(!Usable(bar)||sim==null||sim.SimDescription==null||!Allowed(sim.SimDescription,StaffJob.Barista)||sim.LotCurrent!=bar.LotCurrent)return false;
   BusinessData b=Registry.At(bar.LotCurrent);if(b==null||b.PublicCommunity)return false;
   StaffData e=b.Employee(sim.SimDescription.SimDescriptionId);if(e==null||e.Quit)return Registry.Owns(sim,b);
   return sim.IsSelectable||(b.Open||b.StaffOnDuty)&&!e.OnBreak&&!e.SentHome&&!e.Unassigned&&e.Job==StaffJob.Barista&&e.VenuePostId==bar.ObjectId.Value;
  }
  private static bool Family(Sim customer,BusinessData b){Household owner=b==null?null:Registry.Household(b);return owner!=null&&customer.Household==owner;}
  internal static bool Affords(Sim customer,BusinessData b){return customer!=null&&customer.Household!=null&&VenueRules.CanBuy(Family(customer,b),customer.Household.FamilyFunds);}
  internal static bool Pay(Sim customer,BaristaBar bar)
  {
   BusinessData b=Registry.At(bar.LotCurrent);Household receiver=b==null?null:Registry.Household(b);if(receiver==null||!Affords(customer,b))return false;
   int amount=VenueRules.Charge(Family(customer,b),customer.Household.FamilyFunds);if(amount==0)return true;
   customer.Household.ModifyFamilyFunds(-amount);receiver.ModifyFamilyFunds(amount);b.Revenue+=amount;b.Sales++;
   b.Record(Bootstrap.Now,new LedgerText("Cuenta: {0}",OFBLocalization.Text("Pedir café")),amount);b.Customer(customer.SimDescription.SimDescriptionId).Purchases++;
   Bootstrap.Trace("VENUE_COFFEE_PAID; bar="+bar.ObjectId+"; customer="+customer.SimDescription.SimDescriptionId+"; amount="+amount);return true;
  }
  // BaristaBar.CreateDrink is protected; the cup, its contents and its effects stay the native ones.
  private static MethodInfo sCreate;
  internal static BaristaBarGlass Glass(BaristaBar bar,BaristaBar.DrinkInfo drink)
  {
   if(sCreate==null)sCreate=typeof(BaristaBar).GetMethod("CreateDrink",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
   return sCreate==null?null:sCreate.Invoke(bar,new object[]{drink.mDrinkType,drink.mDrinkRecipe,drink.mDrinkIngredient,drink.mDrinkIngredientName,drink.mDrinkCustomRecipe})as BaristaBarGlass;
  }
 }
}
