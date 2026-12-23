from pathlib import Path
B=Path(__file__).resolve().parents[1]
def replace(p,a,b):
 t=p.read_text(encoding='utf8');assert t.count(a)==1,(p,a[:60]);p.write_text(t.replace(a,b,1),encoding='utf8',newline='')
p=B/'tests/RestaurantLegacyAdapters.cs'
replace(p,'public static class RestaurantPeers{','public static class RestaurantPeers{public static bool Greet(RestaurantParty p,RestaurantDiner d,Sims3.Gameplay.Actors.Sim host){return RestaurantNative.QueueReception(host,p.Podium,p,d,RestaurantTask.Greet);}')
p=B/'tests/RestaurantFlowTests.cs'
replace(p,'static void Main(){','''static void VisitorReceptionCase(){
  Setup();Table(2,false);var p=Party(2,true);p.VisitorFlow=p.ReceptionFlow=true;p.Stage=RestaurantStage.Reception;p.HostReserved=true;p.HostId=host.SimDescription.SimDescriptionId;
  foreach(var d in p.Diners){d.AtPodium=true;d.FoodGuid=0;d.MenuReviewed=false;}
  Tick();Check(!p.SeatingReserved&&!p.HostWelcomed,"visitor waits for physical handshake before escort");
  Check(RestaurantNative.Actions.Exists(delegate(RestaurantAction a){return a.Task==RestaurantTask.Greet;}),"visitor queues paired host greeting");
  Check(!RestaurantNative.Actions.Exists(delegate(RestaurantAction a){return a.Task==RestaurantTask.BrowseMenu;}),"no visitor menu at podium");
  Finish(RestaurantTask.Greet,false);Check(!p.HostWelcomed&&!p.SeatingReserved,"cancelled greeting cannot reserve table or mark welcome");Bootstrap.Now+=3;Tick();Finish(RestaurantTask.Greet,true);Tick();
  Check(p.Stage==RestaurantStage.Seating&&p.SeatingReserved&&p.ReceptionComplete,"visitor proceeds to table without choosing any food");
  foreach(var d in p.Diners)Check(d.FoodGuid==0&&!d.Ordered,"escort never chooses or orders a dish");
  p.HostCompleted=true;p.EscortStarted=p.EscortArrived=true;p.HostReturned=true;p.HostReserved=false;
  foreach(var d in p.Diners){d.Followed=d.Seated=true;d.Sim.Posture=new SittingPosture{Container=d.Chair};}
  // Finish the registered escort before switching to the table phase.
  Finish(RestaurantTask.Host,true);Tick();Tick();
  Check(p.Stage==RestaurantStage.WaitingOrder,"seated visitor awaits ordering");
  Check(RestaurantNative.Actions.Exists(delegate(RestaurantAction a){return a.Task==RestaurantTask.TakeOrder;}),"server comes to table before visitor selects food");
  p.OrderTaking=true;RestaurantFlow.Recover(session);Check(!p.OrderTaking&&p.VisitorFlow&&p.HostWelcomed,"reload clears transient server but retains visit/greeting identity");
 }
 static void Main(){VisitorReceptionCase();''')
print('Visitor reception regression added; existing owner/NPC cases retained.')
