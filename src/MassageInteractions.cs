using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Table menu (CT - Object Menu and the Purchase/Learn/Ask/Give/Sell/Set Price/Assign TESTs).
 public sealed class MassageOrder:ImmediateInteraction<Sim,MassageTable>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,MassageTable,MassageOrder>
  {
   public bool Bound;public MassageMode Mode;public MassageKind Kind;public ulong OtherId;public string Name;public int Price;
   public Definition(){}
   private string Text(){return MassageService.Menu(Mode,Kind,Name,Price);}
   public override string[] GetPath(bool female){return Bound&&Mode!=MassageMode.Assign?MassageLemonadeText.Path(Text()):new string[0];}
   // 'Assign Masseuse...' is one entry that opens the shared staff picker (0.38.27).
   internal static string AssignName(){string[] path=MassageLemonadeText.Path(MassageService.Menu(MassageMode.Assign,MassageKind.None,string.Empty,0));return path.Length>0?path[0]:string.Empty;}
   protected override string GetInteractionName(Sim a,MassageTable t,InteractionObjectPair p){return Bound?(Mode==MassageMode.Assign?AssignName():MassageLemonadeText.Leaf(Text())):MassageService.Menu(MassageMode.Price,MassageKind.None,null,0);}
   private static void Add(List<InteractionObjectPair> results,MassageTable t,MassageMode mode,MassageKind kind,Sim other,int price)
   {results.Add(new InteractionObjectPair(new Definition{Bound=true,Mode=mode,Kind=kind,OtherId=other==null?0:other.SimDescription.SimDescriptionId,Name=other==null?string.Empty:other.FullName,Price=price},t));}
   protected override void AddInteractions(InteractionObjectPair pair,Sim a,MassageTable t,List<InteractionObjectPair> results){using(BusinessTravel.Assume(a,t,false))AddHere(pair,a,t,results);}private void AddHere(InteractionObjectPair pair,Sim a,MassageTable t,List<InteractionObjectPair> results)
   {
    if(Bound){results.Add(pair);return;}if(!MassageService.Usable(t)||!MassageService.Adult(a)||BusinessTravel.LotOf(a)!=t.LotCurrent)return;
    BusinessData b=Registry.At(t.LotCurrent);bool community=MassageService.Community(t);
    if(MassageService.OwnerFamily(a,t))Add(results,t,MassageMode.Price,MassageKind.None,null,0);
    // Massage Business Mod 'Be Masseuse': the owner, the family or an employee assigns itself.
    // Always offered to whoever may assign or be the masseuse, whether the staff is on the lot or not.
    if(b!=null&&(MassageService.MayAssign(a,t)||MassageService.MayWork(a,t)&&!MassageService.IsNpc(t,a)))Add(results,t,MassageMode.Assign,MassageKind.None,null,0);
    if(!MassageService.Free(t))return;
    List<Sim> others=new List<Sim>();foreach(Sim sim in t.LotCurrent.GetObjects<Sim>())if(sim!=a&&MassageService.Adult(sim))others.Add(sim);
    Sim attendant=MassageService.Attendant(t);bool massageable=MassageService.Massageable(a);
    if(massageable&&attendant!=null&&attendant!=a&&(community||b!=null))foreach(MassageKind k in MassageRules.Kinds)if(MassageService.Gives(t,attendant,k))Add(results,t,MassageMode.Purchase,k,null,t.Price);
    if(massageable&&community&&MassageService.IsNpc(t,attendant)){MassageKind local=MassageService.LocalKind();if(local!=MassageKind.None&&!MassageService.Knows(a.SimDescription,local))Add(results,t,MassageMode.Learn,local,null,MassageRules.LearnCost);}
    if(!t.LotCurrent.IsCommunityLot){
     foreach(Sim other in others){
      if(MassageService.IsNpc(t,other)||other==attendant)continue;
      foreach(MassageKind k in MassageRules.Kinds){
       bool known=MassageService.Knows(other.SimDescription,k);
       if(massageable&&known)Add(results,t,MassageMode.Ask,k,other,0);
       if(massageable&&known&&k!=MassageKind.Swedish&&!MassageService.Knows(a.SimDescription,k))Add(results,t,MassageMode.LearnFrom,k,other,0);
       if(MassageService.Massageable(other)&&MassageService.Knows(a.SimDescription,k))Add(results,t,MassageMode.Give,k,other,0);
      }
     }
    }
    if(b!=null&&(MassageService.OwnerFamily(a,t)||MassageService.Staff(a,t)))
     foreach(Sim other in others)if(MassageService.Massageable(other)&&!MassageService.Staff(other,t)&&!MassageService.OwnerFamily(other,t)&&!MassageService.IsNpc(t,other))
      foreach(MassageKind k in MassageRules.Kinds)if(MassageService.Knows(a.SimDescription,k))Add(results,t,MassageMode.Sell,k,other,t.Price);
   }
   protected override bool Test(Sim a,MassageTable t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,MassageTable t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!MassageService.Usable(t)||!MassageService.Adult(a))return false;if(!Bound)return true;
    if(Mode==MassageMode.Price)return MassageService.OwnerFamily(a,t);
    if(Mode==MassageMode.Assign)return Registry.At(t.LotCurrent)!=null&&(MassageService.MayAssign(a,t)||MassageService.MayWork(a,t)&&!MassageService.IsNpc(t,a));
    if(!MassageService.Free(t))return false;
    if(Mode==MassageMode.Purchase||Mode==MassageMode.Learn){Sim attendant=MassageService.Attendant(t);return attendant!=null&&attendant!=a&&MassageService.Massageable(a)&&(Mode==MassageMode.Learn||MassageService.Gives(t,attendant,Kind));}
    Sim other=MassageService.Sim(OtherId);return other!=null&&other.LotCurrent==t.LotCurrent&&MassageService.Adult(other);
   }
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{
    Definition d=InteractionDefinition as Definition;if(d==null||!d.Bound)return false;MassageTable t=Target;Sim other=MassageService.Sim(d.OtherId);
    switch(d.Mode){
     case MassageMode.Price:{
      // Interaction - Set Price (2024) -> Interaction - Shops - Sell Price: the OFB Set Price dialog.
      Sim actor=Actor;int price,mode;ServicePriceValid valid=delegate{return MassageService.Usable(t)&&actor.LotCurrent==t.LotCurrent&&MassageService.OwnerFamily(actor,t);};
      if(ServicePriceDialog.Show(t,MassageRules.DefaultPrice,t.Price,t.PriceMode,MassageRules.MaxPrice,valid,out price,out mode)){t.Price=price;t.PriceMode=mode;Bootstrap.Trace("MASSAGE_PRICE; table="+t.ObjectId+"; price="+price+"; mode="+mode);}
      return true;}
     case MassageMode.Assign:{
      // Shared staff picker: every employee, teens included (0.38.29), a non-manager employee only himself; present or
      // not. Only hired staff are listed (0.38.29, user: «Solo empleados»), as at the register, chair and workbench. An absent masseuse takes the table when on duty (MassageService.Assigned).
      BusinessData b=Registry.At(t.LotCurrent);if(b==null)return false;Sim actor=Actor;ulong self=actor.SimDescription.SimDescriptionId;bool manager=MassageService.MayAssign(actor,t);
      object picked=BusinessUI.AssignStaff(actor,BusinessUI.Title(Definition.AssignName()),b,delegate(SimDescription s){return s.IsHuman&&s.TeenOrAbove&&(manager||s.SimDescriptionId==self);},delegate(ulong id){return id==t.AssignedMasseuseId;},manager||t.AssignedMasseuseId==self?OFBLocalization.Text("Quitar asignación"):null,null,false);
      if(picked==null||!MassageService.Usable(t)||Registry.At(t.LotCurrent)!=b)return false;
      if(picked==BusinessUI.ClearAssignment){Bootstrap.Trace("MASSAGE_UNASSIGN; table="+t.ObjectId+"; was="+t.AssignedMasseuseId);BusinessUI.PostCleared(b,t.AssignedMasseuseId,StaffJob.Masseuse);t.AssignedMasseuseId=0;return true;}
      ulong chosen=(ulong)picked;other=MassageService.Sim(chosen);BusinessUI.ReleasePosts(b,chosen,t);t.AssignedMasseuseId=chosen;Bootstrap.Trace("MASSAGE_ASSIGN; table="+t.ObjectId+"; employee="+chosen+"; was="+(other==null?"absent":other.CurrentInteraction==null?"idle":other.CurrentInteraction.GetType().Name));
      if(other==null||other.LotCurrent!=t.LotCurrent||!MassageService.OnDuty(t,other))return true;
      // The employee leaves what he was doing (e.g. the lemonade stand a manager sent him to) and
      // goes to the table now; a queued attend behind a long job would never start (0.38.3 bench).
      if(MassageService.Attendant(t)==null&&MassageService.Free(t)){if(other!=Actor&&!other.IsSelectable&&other.InteractionQueue!=null&&!(other.CurrentInteraction is MassageWork)&&!(other.CurrentInteraction is MassageAttend))other.InteractionQueue.CancelAllInteractions();MassageService.Attend(t,other);}return true;}
     case MassageMode.Purchase:case MassageMode.Learn:{
      Sim attendant=MassageService.Attendant(t);if(attendant==null)return false;bool learn=d.Mode==MassageMode.Learn;
      bool ok=MassageService.Start(new MassageSession{Table=t,Massagee=Actor,Masseuse=attendant,Kind=d.Kind,Mode=d.Mode,Teach=learn,Charge=learn?MassageRules.LearnCost:t.Price},InteractionPriorityLevel.UserDirected);
      if(ok)LemonadeService.Liking(Actor,attendant,MassageRules.AcceptLiking);return ok;}
     case MassageMode.LearnFrom:
      if(other==null)return false;
      if(MassageService.Start(new MassageSession{Table=t,Massagee=Actor,Masseuse=other,Kind=d.Kind,Mode=d.Mode,Teach=true,Charge=Registry.At(t.LotCurrent)!=null?MassageRules.LearnCost:0},InteractionPriorityLevel.UserDirected)){LemonadeService.Liking(Actor,other,MassageRules.AcceptLiking);return true;}
      return false;
     case MassageMode.Ask:case MassageMode.Give:{
      if(other==null)return false;bool ask=d.Mode==MassageMode.Ask;Sim massagee=ask?Actor:other,masseuse=ask?other:Actor;
      if(!MassageService.Accepts(other,Actor)){LemonadeService.Liking(Actor,other,MassageRules.RejectLiking);Bootstrap.Trace("MASSAGE_REJECT; mode="+d.Mode+"; by="+d.OtherId);return false;}
      bool ok=MassageService.Start(new MassageSession{Table=t,Massagee=massagee,Masseuse=masseuse,Kind=d.Kind,Mode=d.Mode,Charge=Registry.At(t.LotCurrent)!=null?t.Price:0},ask?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.High);
      if(ok)LemonadeService.Liking(Actor,other,MassageRules.AcceptLiking);return ok;}
     case MassageMode.Sell:{
      if(other==null)return false;bool expensive;
      if(other.Household!=null&&other.Household!=Actor.Household&&other.Household.FamilyFunds<t.Price){LemonadeService.Liking(Actor,other,MassageRules.RejectLiking);Bootstrap.Notify(other,MassageLemonadeText.Text(MassageLemonadeText.CantAffordMassage,other.FullName),true);return false;}
      if(!MassageService.Wants(other)){LemonadeService.Liking(Actor,other,MassageRules.RejectLiking);Bootstrap.Notify(other,MassageLemonadeText.Text(MassageLemonadeText.NotWorth),true);return false;}
      if(!MassageRules.Buys(t.Price,out expensive)){LemonadeService.Liking(Actor,other,MassageRules.RejectLiking);Bootstrap.Notify(other,MassageLemonadeText.Text(expensive?MassageLemonadeText.TooExpensive:MassageLemonadeText.NotWorth),true);return false;}
      bool ok=MassageService.Start(new MassageSession{Table=t,Massagee=other,Masseuse=Actor,Kind=d.Kind,Mode=d.Mode,Charge=t.Price},InteractionPriorityLevel.High);
      if(ok)LemonadeService.Liking(Actor,other,MassageRules.AcceptLiking);return ok;}
    }
    return false;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage.Order",ex);return false;}
  }
 }

 // CT - Get Massaged (lead, massagee) / CT - Give Massage (linked follower, masseuse).
 public sealed class MassageWork:Interaction<Sim,MassageTable>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,MassageTable,MassageWork>
  {
   [Persistable(false)]internal MassageSession Session;
   public Definition(){}internal Definition(MassageSession session){Session=session;}
   protected override string GetInteractionName(Sim a,MassageTable t,InteractionObjectPair p)
   {
    MassageSession s=Session;if(s==null)return string.Empty;
    if(a==s.Masseuse)return MassageService.Path(MassageService.Menu(MassageMode.Give,s.Kind,string.Empty,0));
    return s.Mode==MassageMode.Purchase||s.Mode==MassageMode.Learn?MassageService.Menu(s.Mode,s.Kind,string.Empty,s.Charge):MassageService.Path(MassageService.Menu(MassageMode.Ask,s.Kind,string.Empty,0));
   }
   protected override bool Test(Sim a,MassageTable t,bool auto,ref GreyedOutTooltipCallback tip){return Session!=null&&Session.Current&&(a==Session.Massagee||a==Session.Masseuse);}
  }
  private MassageSession Session{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Session;}}
  internal bool IsLead=true;private bool mLinked,mSynced,mEntered;private GameObject Bottle,StoneL,StoneR;
  protected override bool Run()
  {
   MassageSession s=Session;bool result=false;MassageLemonadeScene scene=null;ulong postAtStart=Target==null?0:Target.AssignedMasseuseId;
   StaffData staff=IsLead?null:Staff();StaffJob jobAtStart=staff==null?StaffJob.Sales:staff.Job;bool freeAtStart=staff!=null&&staff.Unassigned;
   try{
    try{if(s!=null&&s.Current){if(IsLead)s.Started=true;result=RunPair(s,ref scene);}}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage "+(IsLead?"massagee":"masseuse"),ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);}
    if(IsLead&&s!=null){if(scene!=null){try{scene.Stop();}catch(Exception ex){Bootstrap.Error("Massage animation exit",ex);}}s.Success=result;s.Done=true;}
    if(mSynced&&s!=null&&Bootstrap.Ready&&s.Generation==Bootstrap.Generation){FinishLinkedInteraction(IsLead);WaitForSyncComplete();}
    return result;
   }finally{
    if(scene!=null)scene.Dispose();
    if(mLinked&&s!=null&&s.Generation==Bootstrap.Generation){if(IsLead)Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}
    if(mEntered)StandardExit(false,false);LinkedInteractionInstance=null;
    if(s!=null){if(IsLead){s.Done=true;s.Release();}else if(Target!=null&&!Target.HasBeenDestroyed&&s.Generation==Bootstrap.Generation&&Bootstrap.Ready){
     // CT - Give Massage (mod): the owner's family or an employee who gave it becomes the table's masseuse again.
     // 0.38.38: unless the owner changed the post during the massage (assigned someone else or cleared it): the
     // finishing masseuse took the table back from the newly assigned Sim (bench massage_business, teen hire).
     // 0.40.10: nor when the owner gave the masseuse another job meanwhile (bench 20261226 post_swap: the new cashier went back to the table).
     ulong id=Actor.SimDescription.SimDescriptionId;StaffData after=Staff();bool moved=after!=null&&staff!=null&&(after.Job!=jobAtStart||after.Unassigned!=freeAtStart);
     if(moved)Bootstrap.Trace("MASSAGE_POST_CHANGED; table="+Target.ObjectId+"; employee="+id+"; job="+jobAtStart+">"+after.Job);
     if(!moved&&!MassageService.IsNpc(Target,Actor)&&Target.AssignedMasseuseId!=id&&Target.AssignedMasseuseId==postAtStart&&MassageService.MayWork(Actor,Target)&&MassageService.Attendant(Target)==null){BusinessUI.ReleasePosts(Registry.At(Target.LotCurrent),id,Target);Target.AssignedMasseuseId=id;Bootstrap.Trace("MASSAGE_ASSIGN; table="+Target.ObjectId+"; employee="+id+"; after=give");}
     if(MassageService.IsNpc(Target,Actor)||Target.AssignedMasseuseId==id)MassageService.Attend(Target,Actor);}}
   }
  }
  private StaffData Staff(){BusinessData b=Target==null||Target.HasBeenDestroyed||Target.LotCurrent==null?null:Registry.At(Target.LotCurrent);return b==null||Actor==null||Actor.SimDescription==null?null:b.Employee(Actor.SimDescription.SimDescriptionId);}
  private bool PairFail(string stage){Bootstrap.Trace("MASSAGE_PAIR_FAIL; role="+(IsLead?"massagee":"masseuse")+"; stage="+stage+"; sim="+(Actor==null?0:Actor.SimDescription.SimDescriptionId)+"; table="+(Target==null?"none":Target.ObjectId.ToString()));return false;}
  private bool RunPair(MassageSession s,ref MassageLemonadeScene scene)
  {
   if(Actor!=(IsLead?s.Massagee:s.Masseuse))return PairFail("actor");
   // An NPC customer that walked off the lot before its turn came does not come back for it.
   if(IsLead&&!Actor.IsSelectable&&Actor.LotCurrent!=Target.LotCurrent)return PairFail("left_lot");
   // An NPC customer queues the purchase as an autonomous action; once it runs, an autonomous
   // whim or a social reaction must not cut the paid massage (bench 20261206_230529: stopped in
   // the start animation). The masseuse's follower is already CriticalNPCBehavior. A visit that
   // ends meanwhile sends the customer home after the massage. The same holds for a massage the
   // player asked for (bench 20261226: a social reaction cut it while getting on the table).
   if(IsLead&&GetPriority().Level<InteractionPriorityLevel.High)SetPriority(new InteractionPriority(InteractionPriorityLevel.High));
   if(IsLead){
    // The masseuse stops an autonomous action first and the follower is queued once she is free
    // (seen in game: browsing the phone, then the cancel dropped a follower queued behind it).
    double free=Bootstrap.Now+15;InteractionInstance cancelled=null;
    while(s.Current&&Bootstrap.Now<free){InteractionInstance busy=s.Masseuse.CurrentInteraction;if(busy==null||!busy.Autonomous||busy is MassageWork||busy is MassageAttend)break;
     if(busy!=cancelled){MassageService.Interrupt(s.Masseuse,null);cancelled=busy;}Simulator.Sleep(10u);}
    MassageWork follower=new Definition(s).CreateInstance(Target,s.Masseuse,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as MassageWork;if(follower==null)return PairFail("follower");
    follower.IsLead=false;follower.LinkedInteractionInstance=this;s.Follower=follower;
    if(!s.Masseuse.InteractionQueue.AddNext(follower)){follower.LinkedInteractionInstance=null;return PairFail("queue");}mLinked=true;
   }else{mLinked=LinkedInteractionInstance==s.Lead;Bootstrap.Trace("MASSAGE_FOLLOWER_RUN; sim="+Actor.SimDescription.SimDescriptionId+"; linked="+mLinked);}
   if(!mLinked||!s.Current)return PairFail("link(linked="+mLinked+"; current="+s.Current+")");
   // Sub - Route - Get On Table Position / Masseuse Position (north side, original choreography).
   // Both Sims route at the same time; when one stands in the other's path the route fails
   // (seen in game, bench 20261205_094400: MidRoutePushRequested). Retried as the booth route does.
   bool routed=false;int attempts=0;
   while(!routed&&attempts<3&&s.Current&&!Actor.HasExitReason(ExitReason.Canceled|ExitReason.InterruptionRequested)){
    if(attempts++>0){Actor.RemoveExitReason(ExitReason.RouteFailed);Simulator.Sleep(30u);}
    routed=Actor.RouteToSlot(Target,IsLead?MassageService.MassageeSlot:MassageService.MasseuseSlot);}
   if(!routed){Bootstrap.Trace("MASSAGE_ROUTE_REJECT; role="+(IsLead?"massagee":"masseuse")+"; table="+Target.ObjectId+"; attempts="+attempts);Actor.AddExitReason(ExitReason.RouteFailed);return false;}
   if(attempts>1)Bootstrap.Trace("MASSAGE_ROUTE_RETRIED; role="+(IsLead?"massagee":"masseuse")+"; attempts="+attempts);
   StandardEntry(false);mEntered=true;Actor.LoopIdle();
   if(!StartSync(IsLead,false,null,0f,false)){Actor.AddExitReason(ExitReason.SynchronizationFailed);return PairFail("sync");}mSynced=true;
   if(IsLead)return Perform(s,ref scene);
   double deadline=Bootstrap.Now+360;
   while(s.Current&&!s.Done&&Bootstrap.Now<deadline)Simulator.Sleep(10u);
   return s.Done&&s.Success;
  }
  private bool Perform(MassageSession s,ref MassageLemonadeScene scene)
  {
   Sim masseuse=s.Masseuse;int generation=s.Generation;
   if(!MassageService.Pay(s))return false;MassageService.Massaged(Actor);
   // Sub - Spin Into Towel: the approved TS3 swimwear replaces the TS2 towel.
   Actor.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.GoingToSwim,OutfitCategories.Swimwear);
   scene=new MassageLemonadeScene(this,Actor,"ElanvrOFBMassage");Dictionary<string,IGameObject> objects=new Dictionary<string,IGameObject>();objects["table"]=Target;
   if(s.Kind==MassageKind.Swedish||s.Kind==MassageKind.DeepTissue){Bottle=scene.Prop("ElanvrOFBMassageOilBottle",masseuse,Sim.ContainmentSlots.RightHand);objects["bottle"]=Bottle;}
   if(s.Kind==MassageKind.HotStone){StoneL=scene.Prop("ElanvrOFBMassageStone",masseuse,Sim.ContainmentSlots.LeftHand);StoneR=scene.Prop("ElanvrOFBMassageStone",masseuse,Sim.ContainmentSlots.RightHand);objects["stoneL"]=StoneL;objects["stoneR"]=StoneR;}
   scene.Start(objects);
   // Event - Start Massage (2014): oil bottle 102 in hand / 103 away; stones 103/105/107 in hand, 104/106/108 away.
   if(Bottle!=null){scene.On(102,delegate{MassageLemonadeScene.Show(Bottle,true);});scene.On(103,delegate{MassageLemonadeScene.Show(Bottle,false);});}
   if(StoneL!=null){foreach(uint id in new uint[]{103,105,107})scene.On(id,delegate{MassageLemonadeScene.Show(StoneL,true);MassageLemonadeScene.Show(StoneR,true);});
    foreach(uint id in new uint[]{104,106,108})scene.On(id,delegate{MassageLemonadeScene.Show(StoneL,false);MassageLemonadeScene.Show(StoneR,false);});}
   // The game may dress an NPC customer back for the weather while it lies on the table (bench
   // 20261206_232730, rain): the swimwear (the approved TS2 towel) is kept until the massage ends.
   bool towel=false;
   SceneValid valid=delegate{
    if(Actor.CurrentOutfitCategory!=OutfitCategories.Swimwear&&s.Current){Actor.SwitchToOutfitWithoutSpin(OutfitCategories.Swimwear);if(!towel){towel=true;Bootstrap.Trace("MASSAGE_TOWEL_KEPT; table="+Target.ObjectId+"; sim="+Actor.SimDescription.SimDescriptionId);}}
    return s.Current&&generation==Bootstrap.Generation&&!Actor.HasExitReason(ExitReason.Default)&&!masseuse.HasExitReason(ExitReason.Default);};
   bool ok=false;int loops=0;
   try{
    if(!scene.Phase("GetOn",false,valid)){Bootstrap.Trace("MASSAGE_GETON_STOPPED; table="+Target.ObjectId+"; massagee="+Exits(Actor)+"; masseuse="+Exits(masseuse));if(!Actor.HasBeenDestroyed&&Actor.CurrentOutfitCategory==OutfitCategories.Swimwear)Actor.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);return false;}
    scene.BindSim("y",masseuse);string prefix=MassageService.Prefix(s.Kind,Actor,s.Teach);
    if(scene.Phase(prefix+"Start",true,valid)){
     int last=0;
     while(loops<MassageRules.Loops&&valid()){
      int n=RandomUtil.GetInt(1,3);if(n==last)n=n%3+1;last=n;double before=Bootstrap.Now;
      if(!scene.Phase(prefix+"Loop"+n,true,valid))break;loops++;Motives(s,(float)Math.Max(0,Bootstrap.Now-before)/60f);
      // Massage Business Mod: either partner stops at hunger or bladder -90 (TS2 'Motive Failing' at 0 replaced).
      if(MassageService.Exhausted(Actor)||MassageService.Exhausted(masseuse))break;
     }
    }
    if(loops==0)Bootstrap.Trace("MASSAGE_STOPPED; table="+Target.ObjectId+"; current="+s.Current+"; generation="+(generation==Bootstrap.Generation)+"; massagee="+Exits(Actor)+"; masseuse="+Exits(masseuse));
    MassageLemonadeScene.Show(Bottle,false);MassageLemonadeScene.Show(StoneL,false);MassageLemonadeScene.Show(StoneR,false);
    scene.Phase(prefix+"Stop",true,null);
   }finally{scene.Unbind("y");scene.ReleaseProps();Bottle=StoneL=StoneR=null;}
   scene.Phase("GetOff",false,null);ok=scene.Phase("Stretch",false,null);
   Actor.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.Force,OutfitCategories.Everyday);
   // Sub - Give Massage Learned Token after the full twelve loops.
   if(s.Teach&&loops>=MassageRules.Loops)MassageService.Learn(Actor,s.Kind);
   Bootstrap.Trace("MASSAGE_DONE; table="+Target.ObjectId+"; kind="+s.Kind+"; teach="+s.Teach+"; loops="+loops);
   return ok&&loops>0;
  }
  // Diagnostics: which exit reasons ended a massage before its first loop.
  private static string Exits(Sim sim)
  {
   if(sim==null)return "none";string text="";
   foreach(ExitReason r in new ExitReason[]{ExitReason.Finished,ExitReason.UserCanceled,ExitReason.Canceled,ExitReason.CanceledByScript,ExitReason.HigherPriorityNext,ExitReason.InterruptionRequested,ExitReason.ObjectStateChanged,ExitReason.SynchronizationFailed,ExitReason.RouteFailed,ExitReason.MoodFailure,ExitReason.Default})if(sim.HasExitReason(r))text+=r+",";
   return (text.Length==0?"-":text)+"/"+(sim.CurrentInteraction==null?"idle":sim.CurrentInteraction.GetType().Name)+"/q="+(sim.InteractionQueue==null?0:sim.InteractionQueue.Count);
  }
  private void Motives(MassageSession s,float hours)
  {
   // TS2 Comfort (MassageRules.Comfort) has no TS3 motive.
   Actor.Motives.ChangeValue(CommodityKind.Energy,MassageRules.Energy(s.Kind)*hours);
   Actor.Motives.ChangeValue(CommodityKind.Fun,MassageRules.Fun(s.Kind)*hours);Actor.Motives.ChangeValue(CommodityKind.Social,MassageRules.SocialPerHour*hours);
   if(s.Masseuse.Motives!=null)s.Masseuse.Motives.ChangeValue(CommodityKind.Social,MassageRules.SocialPerHour*hours);
  }
  public override void Cleanup(){MassageSession s=Session;if(IsLead&&s!=null&&!s.Started)s.Release();base.Cleanup();}
 }

 // Be Masseuse - Core (2029): the NPC masseuse or the assigned employee waits at the table.
 public sealed class MassageAttend:Interaction<Sim,MassageTable>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,MassageTable,MassageAttend>
  {
   public bool Available(Sim a,MassageTable t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}
   protected override string GetInteractionName(Sim a,MassageTable t,InteractionObjectPair p){return MassageService.Path(MassageService.Menu(MassageMode.Give,MassageKind.Swedish,string.Empty,0));}
   protected override bool Test(Sim a,MassageTable t,bool auto,ref GreyedOutTooltipCallback tip)
   // The NPC masseuse arrives on the street (StaffArrival) and routes to the table itself.
   {return MassageService.Giver(a)&&MassageService.Usable(t)&&(MassageService.IsNpc(t,a)&&MassageService.Community(t)||a.LotCurrent==t.LotCurrent&&t.AssignedMasseuseId==a.SimDescription.SimDescriptionId&&MassageService.OnDuty(t,a));}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;bool entered=false;
   try{
    if(!Actor.RouteToSlot(Target,MassageService.MasseuseSlot))return false;
    if(generation!=Bootstrap.Generation||!((Definition)InteractionDefinition).Available(Actor,Target)||MassageService.Attendant(Target)!=null&&Target.Attendant!=Actor)return false;
    StandardEntry();entered=true;Target.Attendant=Actor;Actor.LoopIdle();
    bool npc=MassageService.IsNpc(Target,Actor);
    while(generation==Bootstrap.Generation&&Bootstrap.Ready&&MassageService.Usable(Target)&&!Actor.HasExitReason(ExitReason.Default)){
     MassageSession s=Target.Session;if(s!=null&&s.Masseuse==Actor)return true;
     if(!npc&&!MassageService.OnDuty(Target,Actor)){Target.AssignedMasseuseId=0;break;}
     // 0.38.31: reassigned elsewhere, or called by the player (an order, a social): stop waiting here.
     if(!npc&&(Target.AssignedMasseuseId!=Actor.SimDescription.SimDescriptionId||BusinessUI.Called(Actor,typeof(MassageAttend),typeof(MassageWork))))break;
     Simulator.Sleep(30u);
    }
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage.Attend",ex);return false;}
   finally{if(Target!=null&&Target.Attendant==Actor)Target.Attendant=null;if(entered)StandardExit();}
  }
 }
}
