"""Visitor coverage corrections, preserving editable source hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1];changes={}
def edit(n,a,z):
 p=B/n;t=changes.get(p,p.read_text(encoding='utf8'));assert t.count(a)==1,(n,a[:90],t.count(a));changes[p]=t.replace(a,z,1)
M='modules/restaurant/logic/RestaurantModel.cs';F='modules/restaurant/logic/RestaurantFlow.cs';R='modules/restaurant/objects/host_stand/scripts/RestaurantReception.cs';I='modules/restaurant/logic/RestaurantInteractions.cs';C='modules/restaurant/logic/RestaurantCourses.cs'
edit(M,'public bool VisitorFlow,HostWelcomed,OrderTaking,OrderSubmitted;','public bool VisitorFlow,HostWelcomed,OrderTaking,OrderSubmitted;\n  public bool VisitorBarSeating,VisitorNextCourse,CouponUsed;')
edit(F,'public static bool Reserve(BusinessSession session,RestaurantParty p)\n  {','''public static bool Reserve(BusinessSession session,RestaurantParty p){return ReserveCore(session,p,false);}
  public static bool ReserveReception(BusinessSession session,RestaurantParty p){return ReserveCore(session,p,true);}
  public static void StartEscort(RestaurantParty p){Stage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);}
  private static bool ReserveCore(BusinessSession session,RestaurantParty p,bool reception)
  {''')
edit(F,'foreach(RestaurantTableInfo table in tables){','foreach(RestaurantTableInfo table in tables){\n    if(p.VisitorFlow&&table.Island!=p.VisitorBarSeating)continue;')
edit(F,'RestaurantSeating.Hold(p);Stage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);return true;','RestaurantSeating.Hold(p);if(!reception)Stage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);return true;')
edit(F,'if(party.VisitorFlow&&!party.HostWelcomed){','if(party.VisitorFlow&&!party.HostWelcomed){') if False else None
edit(R,'if(party.VisitorFlow&&!party.HostWelcomed){','''if(party.VisitorFlow&&!party.SeatingReserved&&!RestaurantFlow.ReserveReception(session,party)){
     RestaurantDiner leader=RestaurantFlow.Member(party,party.LeaderId);if(leader!=null&&leader.Sim!=null)Bootstrap.Notify(leader.Sim,OFBLocalization.Text("No hay mesas disponibles para este grupo."),false);
     RestaurantDiagnostics.Event(party,"VISITOR_NO_SEATS",leader);RestaurantFlow.Release(session,party,false);return true;
    }
    if(party.VisitorFlow&&!party.HostWelcomed){''')
edit(R,'if(!RestaurantFlow.Reserve(session,party))return true;','if(party.VisitorFlow)RestaurantFlow.StartEscort(party);else if(!RestaurantFlow.Reserve(session,party))return true;')
edit(F,'party.Generation=Bootstrap.Generation;party.OrderTaking=false;','party.Generation=Bootstrap.Generation;if(party.VisitorFlow&&party.SeatingReserved&&party.Table is Sims3.Gameplay.Objects.Counters.Counter)party.VisitorBarSeating=true;party.OrderTaking=false;')
edit(F,'if(party.Stage==RestaurantStage.WaitingBill&&(!party.PlayerParty||party.Bill==0))','if(party.Stage==RestaurantStage.WaitingBill&&(!party.PlayerParty||party.Bill==0&&!party.VisitorFlow))')
edit(F,'||party.Bill<=0||HasTask(party,null,RestaurantTask.Bill))return false;party.ManualBill=true;return RestaurantNative.QueueBill(payer,party);','||party.Bill<=0&&!(party.VisitorFlow&&party.AllEaten)||HasTask(party,null,RestaurantTask.Bill))return false;party.ManualBill=true;if(party.VisitorFlow){RestaurantAccounting.Manual(party,payer);return party.Receipt.Completed;}return RestaurantNative.QueueBill(payer,party);')
edit(C,'public static bool Order(Sim actor,RestaurantParty p,bool group,bool water)','''public static bool RequestVisitor(Sim actor,RestaurantParty p)
  {
   RestaurantDiner member=actor==null?null:RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId);
   if(!CanOrder(p)||!p.VisitorFlow||member==null||!RestaurantNative.IsSeated(member))return false;
   p.VisitorNextCourse=true;RestaurantService.SetStage(p,RestaurantStage.ClearingCourse,RestaurantRules.FinalState);RestaurantDiagnostics.Event(p,"VISITOR_ORDER_MORE_REQUESTED",member);return true;
  }
  public static bool Order(Sim actor,RestaurantParty p,bool group,bool water)''')
edit(C,'d.SkipCurrentCourse=d.NextCourseGuid==0;','d.SkipCurrentCourse=!p.VisitorNextCourse&&d.NextCourseGuid==0;')
edit(C,'if(guid==1000)RestaurantMenu.QuoteWater(p,d);else RestaurantMenu.Quote(p,d,guid);','if(guid==1000)RestaurantMenu.QuoteWater(p,d);else if(guid!=0)RestaurantMenu.Quote(p,d,guid);')
edit(C,'p.OrderSubmitted=false;p.OrderTaking=false;','p.VisitorNextCourse=false;p.OrderSubmitted=false;p.OrderTaking=false;')
edit(I,'DoneOrdering,OrderFor,WaterFor}','DoneOrdering,OrderFor,WaterFor,BeSeatedBar,OrderMore,UseCoupon}')
edit(I,'if(Action==Command.WaterFor)return OFBLocalization.Text("Solo agua");','if(Action==Command.BeSeatedBar)return OFBLocalization.Text("Pedir sitio en la barra");if(Action==Command.OrderMore)return OFBLocalization.Text("Pedir más");if(Action==Command.UseCoupon)return OFBLocalization.Text("Utilizar cupón");if(Action==Command.WaterFor)return OFBLocalization.Text("Solo agua");')
edit(I,'return OFBLocalization.Text("Pedir para {0}",d==null?"":d.FullName);}return Names','RestaurantDiner member=RestaurantFlow.Member(RestaurantFlow.Find(a),DinerId);return OFBLocalization.Text(member!=null&&member.FoodGuid!=0?"Cambiar pedido para {0}":"Pedir para {0}",d==null?"":d.FullName);}return Names')
edit(I,'if(Action==Command.BeSeated||Action==Command.BeSeatedGroup){','if(Action==Command.BeSeated||Action==Command.BeSeatedGroup||Action==Command.BeSeatedBar){')
edit(I,'if(Action==Command.ViewMenu)return','''if(Action==Command.OrderMore)return party!=null&&party.VisitorFlow&&RestaurantCourses.CanOrder(party)&&RestaurantNative.IsSeated(RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId))&&(t is RestaurantHostStand||t is Sim&&RestaurantFlow.AssignedTo(b,((Sim)t).SimDescription.SimDescriptionId,StaffJob.Waiter));
#if GAME
    if(Action==Command.UseCoupon)return party!=null&&party.VisitorFlow&&RestaurantCoupons.CanRedeem(a,party)&&(t is RestaurantHostStand||t is Sim&&RestaurantFlow.AssignedTo(b,((Sim)t).SimDescription.SimDescriptionId,StaffJob.Host));
#endif
    if(Action==Command.UseCoupon)return false;
    if(Action==Command.ViewMenu)return''')
edit(I,'if(RestaurantCourses.CanOrder(party)&&(Action==Command.Order||Action==Command.OrderGroup||Action==Command.Water))return t is Sim&&((Sim)t).SimDescription.SimDescriptionId==party.WaiterId;','if(RestaurantCourses.CanOrder(party))return false;')
edit(I,'&&party.Bill>0&&!party.Receipt.Completed;','&&(party.Bill>0||party.VisitorFlow&&party.AllEaten)&&!party.Receipt.Completed;')
edit(I,'Command.CallStaff,Command.Order,Command.OrderGroup}','Command.CallStaff,Command.Order,Command.OrderGroup,Command.BeSeatedBar,Command.OrderMore,Command.UseCoupon}')
edit(I,'obj.AddInteraction(new Definition(Command.WaterFor));','obj.AddInteraction(new Definition(Command.WaterFor));obj.AddInteraction(new Definition(Command.BeSeatedBar));obj.AddInteraction(new Definition(Command.OrderMore));obj.AddInteraction(new Definition(Command.UseCoupon));')
edit(I,'if(action==Command.BeSeated||action==Command.BeSeatedGroup){','if(action==Command.BeSeated||action==Command.BeSeatedGroup||action==Command.BeSeatedBar){')
edit(I,'if(action==Command.BeSeatedGroup){IEnumerable<Sim> pack=Actor.GetPack();','if(action==Command.BeSeatedGroup||!Registry.Owns(Actor,b)){IEnumerable<Sim> pack=Actor.GetPack();')
edit(I,'if(group.Count==0){List<ObjectPicker.RowInfo> rows=','if(group.Count==0&&action==Command.BeSeatedGroup){List<ObjectPicker.RowInfo> rows=')
edit(I,'return RestaurantFlow.Join(session,Actor,group,true)!=null;','RestaurantParty joined=RestaurantFlow.Join(session,Actor,group,true);if(joined!=null&&joined.VisitorFlow)joined.VisitorBarSeating=action==Command.BeSeatedBar;return joined!=null;')
edit(I,'if(party==null)return false;\n    if(party.VisitorFlow','''if(party==null)return false;
    if(action==Command.OrderMore)return RestaurantCourses.RequestVisitor(Actor,party);
#if GAME
    if(action==Command.UseCoupon)return RestaurantCoupons.Redeem(Actor,party);
#endif
    if(party.VisitorFlow''')
edit(I,'if(RestaurantCourses.CanOrder(party)&&(action==Command.Order||action==Command.OrderGroup||action==Command.Water))return RestaurantCourses.Order(actor,party,action==Command.OrderGroup,action==Command.Water);','if(RestaurantCourses.CanOrder(party))return false;')
edit('modules/core/lifecycle/Bootstrap.cs','0.36.0.0','0.36.1.0')
if __name__=='__main__':
 for p,t in changes.items():p.write_text(t,encoding='utf8',newline='')
 print('Updated in place:',len(changes),'files')
