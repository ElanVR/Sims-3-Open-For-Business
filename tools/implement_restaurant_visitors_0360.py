"""Scoped visitor dining flow; edit canonical files in place to preserve hardlinks."""
from pathlib import Path
import json, hashlib, shutil
B=Path(__file__).resolve().parents[1]
S=Path('D:/TS3_Modding_Build/OFB/restaurant_visitors_0_36_0')
changes={}
def edit(name, old, new):
 p=B/name; text=changes.get(p,p.read_text(encoding='utf8'))
 assert text.count(old)==1,(name,old[:100],text.count(old))
 changes[p]=text.replace(old,new,1)

M='modules/restaurant/logic/RestaurantModel.cs'
edit(M,'CatchDiner,DropTray}','CatchDiner,DropTray,Greet}')
edit(M,'public bool ReceptionFlow,ReceptionComplete,','// Opt-in only for new player visits to a business owned by another household.\n  public bool VisitorFlow,HostWelcomed,OrderTaking,OrderSubmitted;\n  public bool ReceptionFlow,ReceptionComplete,')
F='modules/restaurant/logic/RestaurantFlow.cs'
edit(F,'PlayerParty=manual,ReceptionFlow=true,','PlayerParty=manual,VisitorFlow=manual&&!Registry.Owns(leader,session.Business),ReceptionFlow=true,')
edit(F,'if(task==RestaurantTask.Host){','if(task==RestaurantTask.Greet){party.HostWelcomed=true;RestaurantDiagnostics.Event(party,"VISITOR_WELCOMED",diner);}\n   else if(task==RestaurantTask.Host){')
edit(F,'foreach(RestaurantDiner member in party.Diners)if(!member.Removed&&member.FoodGuid!=0)member.Ordered=true;','foreach(RestaurantDiner member in party.Diners)if(!member.Removed&&!member.SkipCurrentCourse&&member.FoodGuid!=0)member.Ordered=true;')
edit(F,'if(ready&&!HasTask(party,null,RestaurantTask.TakeOrder))','if((ready||party.VisitorFlow)&&!HasTask(party,null,RestaurantTask.TakeOrder))')
# A transient waiter cannot survive load. The chosen food and submitted order can.
edit(F,'party.Generation=Bootstrap.Generation;party.NextAction=Bootstrap.Now+2;','party.Generation=Bootstrap.Generation;party.OrderTaking=false;party.NextAction=Bootstrap.Now+2;')
R='modules/restaurant/objects/host_stand/scripts/RestaurantReception.cs'
edit(R,'if(!d.MenuReviewed){decided=false;','if(party.VisitorFlow)continue;\n     if(!d.MenuReviewed){decided=false;')
edit(R,'if(!decided)return true;\n    if(!RestaurantFlow.Reserve(session,party))','if(!decided)return true;\n    if(party.VisitorFlow&&!party.HostWelcomed){\n     RestaurantDiner leader=RestaurantFlow.Member(party,party.LeaderId);\n     if(leader==null){foreach(RestaurantDiner member in party.Diners)if(!member.Removed){leader=member;break;}}\n     if(leader!=null&&!RestaurantPeers.HasPending(party)&&Bootstrap.Now>=party.NextAction){RestaurantHostDuty.Release(host);RestaurantPeers.Greet(party,leader,host);}return true;\n    }\n    if(!RestaurantFlow.Reserve(session,party))')
N='modules/restaurant/logic/RestaurantNative.cs'
edit(N,'bool any=false;foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.Ordered)','bool any=false;foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.Ordered)')
edit(N,'try{using(RestaurantOrderScene scene=new RestaurantOrderScene(Actor,RandomUtil.RandomChance(50)))','try{\n    if(Data.Party.VisitorFlow){\n     Data.Party.WaiterId=Actor.SimDescription.SimDescriptionId;Data.Party.OrderTaking=true;\n     RestaurantDiagnostics.Event(Data.Party,"VISITOR_WAITER_READY",null);\n     Actor.LoopIdle();\n     while(Current&&Data.Party.Stage==RestaurantStage.WaitingOrder&&!Data.Party.OrderSubmitted){\n      bool selected=true;foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&d.FoodGuid==0)selected=false;\n      if(selected){Data.Party.OrderSubmitted=true;break;}\n      if(Actor.WaitForExitReason(.5f,ExitReason.Default))break;\n     }\n     if(!Current||Data.Party.Stage!=RestaurantStage.WaitingOrder||!Data.Party.OrderSubmitted)return false;\n     foreach(RestaurantDiner d in Data.Party.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&(!RestaurantNative.IsSeated(d)||d.FoodGuid==0))return false;\n    }\n    using(RestaurantOrderScene scene=new RestaurantOrderScene(Actor,RandomUtil.RandomChance(50)))')
edit(N,'finally{EndCommodityUpdates(done);StandardExit(false,false);}\n  }\n  private bool Cook()','finally{if(Data.Party.VisitorFlow)Data.Party.OrderTaking=false;EndCommodityUpdates(done);StandardExit(false,false);}\n  }\n  private bool Cook()')
P='modules/restaurant/logic/RestaurantPeers.cs'
edit(P,'public static bool Catch(RestaurantParty','public static bool Greet(RestaurantParty p,RestaurantDiner d,Sim host){return Dispatch(p,d,host,d==null?null:d.Sim,RestaurantTask.Greet,StaffJob.Host);}\n  public static bool Catch(RestaurantParty')
edit(P,'return Cycle!=null&&Cycle.Task==RestaurantTask.DropTray?','return Cycle!=null&&Cycle.Task==RestaurantTask.Greet?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa"):Cycle!=null&&Cycle.Task==RestaurantTask.DropTray?')
edit(P,'c.Task==RestaurantTask.TipServer?(Actor.SimDescription.Child?.7336f:.66015f):.85f','c.Task==RestaurantTask.TipServer?(Actor.SimDescription.Child?.7336f:.66015f):c.Task==RestaurantTask.Greet?1f:.85f')
edit(P,'if(c.Task==RestaurantTask.DropTray)c.Success=scene.Drop','if(c.Task==RestaurantTask.Greet)c.Success=scene.Greet(Target)&&Current();\n    else if(c.Task==RestaurantTask.DropTray)c.Success=scene.Drop')
C='modules/restaurant/logic/RestaurantServiceScenes.cs'
edit(C,'public bool Welcome(){Acquire','public bool Greet(Sim diner)\n  {\n   if(diner==null||Worker.IsHoldingAnything()||diner.IsHoldingAnything())return false;\n   if(!BusinessAnimationHandoff.Idle(Worker,Generation)||!BusinessAnimationHandoff.Idle(diner,Generation)||!Current)return false;\n   Acquire("ElanvrOFB0340Handshake"+(diner.SimDescription.Child?"Child":"Adult"));Driver.UseActorBridgeOrigins=false;Bind("y",diner);\n   Driver.EnterState("x","Enter");Driver.EnterState("y","Enter");Driver.RequestState(true,"x","Start");Driver.FlushEventQueue();\n   if(!Current)return false;\n   if(!BusinessAnimationHandoff.Idle(Worker,Generation)||!BusinessAnimationHandoff.Idle(diner,Generation)||!Current)return false;\n   Driver.RequestState(true,null,"Exit");return Current;\n  }\n  public bool Welcome(){Acquire')
I='modules/restaurant/logic/RestaurantInteractions.cs'
edit(I,'Register,CallStaff,Water}','Register,CallStaff,Water,DoneOrdering,OrderFor}')
edit(I,'public Command Action;public Definition(){}','public Command Action;public ulong DinerId;public Definition(){}')
edit(I,'protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return Names[(int)Action];}','''protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){if(Action==Command.DoneOrdering)return OFBLocalization.Text("Terminar de pedir");if(Action==Command.OrderFor){SimDescription d=SimDescription.Find(DinerId);return OFBLocalization.Text("Pedir para {0}",d==null?"":d.FullName);}return Names[(int)Action];}
   protected override void AddInteractions(InteractionObjectPair pair,Sim a,GameObject t,List<InteractionObjectPair> rows)
   {
    if(Action!=Command.OrderFor||DinerId!=0){rows.Add(pair);return;}
    RestaurantParty p=RestaurantFlow.Find(a);if(p==null||!p.VisitorFlow)return;
    foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Sim!=null&&d.Sim!=a){Definition choice=new Definition(Command.OrderFor){DinerId=d.SimId};GreyedOutTooltipCallback tip=null;if(choice.Test(a,t,false,ref tip))rows.Add(new InteractionObjectPair(choice,t));}
   }''')
edit(I,'if(Action==Command.Water){','''if(party!=null&&party.VisitorFlow&&(Action==Command.Order||Action==Command.OrderGroup||Action==Command.Water||Action==Command.DoneOrdering||Action==Command.OrderFor)){
     if(!CanVisitOrder(a,t,party))return false;
     if(Action==Command.OrderFor){RestaurantDiner other=RestaurantFlow.Member(party,DinerId);return other!=null&&!other.Ordered;}
     if(Action==Command.DoneOrdering){foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.FoodGuid!=0)return true;return false;}return true;
    }
    if(Action==Command.DoneOrdering||Action==Command.OrderFor)return false;
    if(Action==Command.Water){''')
edit(I,'else if(obj is Sim||obj is IEatingSurface){','else if(obj is Sim||obj is IEatingSurface){') # Keep this anchor audited; additions below only attach to Sims.
edit(I,'if(obj is RestaurantHostStand||obj is Sim||obj is IEatingSurface)obj.AddInteraction(new Definition(Command.Water));','if(obj is RestaurantHostStand||obj is Sim||obj is IEatingSurface)obj.AddInteraction(new Definition(Command.Water));\n   if(obj is Sim){obj.AddInteraction(new Definition(Command.DoneOrdering));obj.AddInteraction(new Definition(Command.OrderFor));}')
edit(I,'if(action==Command.Water)return RestaurantCourses.CanOrder(party)?','''if(party.VisitorFlow&&(action==Command.Water||action==Command.Order||action==Command.OrderGroup||action==Command.OrderFor||action==Command.DoneOrdering)){
     if(!CanVisitOrder(Actor,Target,party))return false;
     if(action==Command.DoneOrdering){
      bool any=false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.FoodGuid!=0)any=true;if(!any)return false;
      foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.FoodGuid==0&&!RestaurantMenu.ChooseAutomatic(party,d,0))return false;
      if(!CanVisitOrder(Actor,Target,party))return false;party.OrderSubmitted=true;RestaurantDiagnostics.Event(party,"VISITOR_ORDER_SUBMITTED",null);return true;
     }
     RestaurantDiner choice=RestaurantFlow.Member(party,action==Command.OrderFor?definition.DinerId:Actor.SimDescription.SimDescriptionId);if(choice==null)return false;
     if(action==Command.Water)return RestaurantMenu.QuoteWater(party,choice);
     return RestaurantMenuDialog.Choose(Actor,party,choice,action==Command.OrderGroup);
    }
    if(action==Command.Water)return RestaurantCourses.CanOrder(party)?''')
edit(I,'private void AssignEmployee(BusinessData b,StaffJob job)','''public static bool CanVisitOrder(Sim actor,GameObject target,RestaurantParty party)
  {
   Sim waiter=target as Sim;if(actor==null||waiter==null||!RestaurantFlow.IsLive(party)||!party.VisitorFlow||!party.PlayerParty||!RestaurantNative.IsSeated(RestaurantFlow.Member(party,actor.SimDescription.SimDescriptionId)))return false;
   if(party.Stage!=RestaurantStage.WaitingOrder||!party.OrderTaking||party.OrderSubmitted||waiter.SimDescription.SimDescriptionId!=party.WaiterId||!RestaurantFlow.AssignedTo(party.Business,party.WaiterId,StaffJob.Waiter))return false;
   RestaurantNativeAction action=waiter.CurrentInteraction as RestaurantNativeAction;
   return action!=null&&RestaurantFlow.OwnsAction(party,action)&&waiter.LotCurrent==actor.LotCurrent;
  }
  private void AssignEmployee(BusinessData b,StaffJob job)''')
# Preserve the later-course branch: it already opens only from the seated visit.
edit(I,'if(!CanVisitOrder(a,t,party))return false;','if(RestaurantCourses.CanOrder(party)&&(Action==Command.Order||Action==Command.OrderGroup||Action==Command.Water))return t is Sim&&((Sim)t).SimDescription.SimDescriptionId==party.WaiterId;\n     if(!CanVisitOrder(a,t,party))return false;')
edit(I,'if(!CanVisitOrder(Actor,Target,party))return false;\n     if(action==Command.DoneOrdering)','if(RestaurantCourses.CanOrder(party)&&(action==Command.Order||action==Command.OrderGroup||action==Command.Water))return RestaurantCourses.Order(Actor,party,action==Command.OrderGroup,action==Command.Water);\n     if(!CanVisitOrder(Actor,Target,party))return false;\n     if(action==Command.DoneOrdering)')
# Recovery of a partially selected table and later rounds must ask the server again.
edit('modules/restaurant/logic/RestaurantCourses.cs','p.WaitStarted=Bootstrap.Now;RestaurantService.SetStage','p.OrderSubmitted=false;p.OrderTaking=false;p.WaitStarted=Bootstrap.Now;RestaurantService.SetStage')
edit('modules/core/lifecycle/Bootstrap.cs','0.35.38','0.36.0')

if __name__=='__main__':
 S.mkdir(exist_ok=True); baseline={}
 for p in changes:
  rel=p.relative_to(B); backup=S/'baseline_sources'/rel; backup.parent.mkdir(parents=True,exist_ok=True);assert not backup.exists();shutil.copy2(p,backup);baseline[rel.as_posix()]=hashlib.sha256(p.read_bytes()).hexdigest()
 (S/'baseline_sources.json').write_text(json.dumps(baseline,indent=2),encoding='utf8')
 for p,text in changes.items():p.write_text(text,encoding='utf8',newline='')
 print('Changed in place:',len(changes),'source files')
