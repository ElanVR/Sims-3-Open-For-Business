// Production Run/Definition/claim/scene classes, with native engine and CAS
// boundaries replaced. This verifies managed flow; it does not render TS3 or
// reproduce its concurrent simulator, routing collision solver or SACS engine.
using System;using System.Collections;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
public static class ClothingBoothFlowTests
{
 static int checks;
 static void Check(bool value,string text){checks++;if(!value)throw new Exception(text);}
 static Sim Actor(Lot lot){Sim actor=new Sim();actor.LotCurrent=lot;actor.ForwardVector=new Vector3(0,0,1);lot.Items.Add(actor);return actor;}
 static void Reset(){Fake.Reset();Engine.Reset();ClothingDiagnostics.Lines.Clear();}
 static FittingBooth Booth(Lot lot,bool modern){FittingBooth booth=modern?new FittingBoothModern():new FittingBooth();booth.LotCurrent=lot;booth.ForwardVector=new Vector3(0,0,1);lot.Items.Add(booth);return booth;}
 static bool Activate(InteractionDefinition def,Sim actor,GameObject target){return def.Allowed(actor,target,false);}
 static void SceneEvents(StateMachineClient driver,string phase){if(ClothingAnimationSession.OtherActorsOnly(driver.Graph,phase)){int ends=ClothingAnimationInfo.EndMarkers(driver.Graph,phase);Fake.Schedule(6,delegate{for(int i=0;i<ends;i++)driver.Emit(49000);});}if(phase=="GetClothes"){driver.Emit(100);driver.Emit(101);}if(phase=="GetIn"&&driver.Actors["x"].GetType()==typeof(Sim)){Sim entrant=(Sim)driver.Actors["x"];if(entrant.Right is ClothingParcel)Check(entrant.CarryStateMachine!=null&&entrant.CarryStateMachine.DisposeCalls==0&&entrant.Right.GetHiddenFlags()==HiddenFlags.Nothing,"Garment mask stays active throughout booth entry");}if(phase=="Carry"||phase=="PutBack")Fake.Schedule(3,delegate{driver.Emit(49002);});if(phase=="PutBack")Fake.Schedule(45,delegate{driver.Emit(101);});if(phase=="GetOut"||phase=="FirstOut"||phase=="SecondOut"||phase=="RejectedOut")Fake.Schedule(3,delegate{driver.Emit(49001);});if(phase=="Change"){driver.Emit(101);Fake.Schedule(60,delegate{driver.Emit(49000);});}}
 static void Single(bool modern,bool child){
  Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;FittingBooth booth=Booth(lot,modern);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);Fake.OnRequest=SceneEvents;
  Check(Activate(ClothingTryOn.Singleton,actor,booth),"Free booth/rack offers try on");
  InteractionInstance action=ClothingTryOn.Singleton.CreateInstance(booth,actor,null,false,true);Check(action.Execute(),"Try on must continue from rack pickup through booth and finish");
  Check(!booth.Busy&&booth.HiddenActors.Count==0&&actor.GetHiddenFlags()==HiddenFlags.Nothing&&actor.SimRoutingComponent.Enabled,"Try on releases visibility/footprint/claim");
  Check(actor.Right==null&&actor.Left==null&&actor.CarryStateMachine==null,"Try on releases garments and carry driver");Check(rack.Quantity==10&&rack.UseCount==0,"Trying does not buy stock or retain rack claim");Check(actor.CurrentOutfitCategory==OutfitCategories.Everyday&&actor.SimDescription.GetOutfitCount(OutfitCategories.Special)==0,"Preview outfit restored and removed");
  foreach(StateMachineClient d in Fake.Drivers)Check(d.ResetCalls==1&&d.DisposeCalls==1,"Every scene/carry driver disposed exactly once");
 }
 static void SingleFailure(string phase,bool route){
  Reset();Lot lot=new Lot();Sim actor=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);Engine.RouteWorks=route;
  Fake.OnRequest=delegate(StateMachineClient d,string p){SceneEvents(d,p);if(p==phase)actor.Reasons=ExitReason.Canceled;};
  Check(!ClothingTryOn.Singleton.CreateInstance(booth,actor,null,false,true).Execute(),"Failure must cancel try on");Engine.RunDeferred();
  Check(!booth.Busy&&booth.UseCount==0&&booth.HiddenActors.Count==0&&actor.GetHiddenFlags()==HiddenFlags.Nothing&&actor.SimRoutingComponent.Enabled,"Failed preview must release booth and visibility");
  Check(actor.Right==null&&actor.CarryStateMachine==null&&rack.Quantity==10,"Failed preview preserves stock and frees hand");Check(actor.CurrentOutfitCategory==OutfitCategories.Everyday&&actor.SimDescription.GetOutfitCount(OutfitCategories.Special)==0,"Failed preview restores outfit outside finally");
 }
 static void Wardrobe(bool modern,bool plan){
  Reset();ClothingCollection.Enabled=!plan;Lot lot=new Lot();Sim actor=Actor(lot);FittingBooth booth=Booth(lot,modern);actor.SimDescription.AddOutfit(new Sims3.Gameplay.CAS.SimOutfit(new ResourceKey(22,1,0)),OutfitCategories.Everyday);Engine.Pick=1;Fake.OnRequest=SceneEvents;
  ClothingWardrobe.Definition def=new ClothingWardrobe.Definition(plan);Check(Activate(def,actor,booth),"Existing outfit eligible");Check(def.CreateInstance(booth,actor,null,false,true).Execute(),"Wardrobe action completes");
  Check(actor.CurrentOutfitIndex==0&&!booth.Busy&&booth.HiddenActors.Count==0&&actor.SimRoutingComponent.Enabled,"Wardrobe result and booth cleanup");Check(actor.SimDescription.GetOutfitCount(OutfitCategories.Everyday)==2,"No free outfit created");Check(Engine.PickerCalls==(plan?1:0),"Only planning opens a picker; acquired quick change uses default directly");ClothingCollection.Enabled=false;
 }
 static void Ticket(){
  Reset();Lot lot=new Lot();Sim lead=Actor(lot),partner=Actor(lot),outsider=Actor(lot);FittingBooth booth=Booth(lot,false);Check(booth.Claim(lead,partner),"Reserve pair");BoothPair pair=new BoothPair(booth,lead,partner,false,false);ClothingBoothSocials.Registered(pair);
  BoothRomance.Definition ticket=new BoothRomance.Definition(pair);Check(Activate(ticket,partner,booth)&&Activate(ticket,lead,booth),"Native queue re-test admits exact reserved pair");Check(!Activate(ticket,outsider,booth),"Ticket excludes outsiders");Check(!Activate(new BoothRomance.Definition(false),outsider,booth),"Ordinary menu cannot seize reserved booth");
  Check(new BoothPublicReaction.Definition(pair).Allowed(outsider,booth,true),"Internal public reaction survives queue re-test");Check(!new BoothPublicReaction.Definition().Allowed(outsider,booth,true),"Unticketed public action cannot run");
  Bootstrap.Generation++;Check(!Activate(ticket,partner,booth),"Old world ticket cannot activate");pair.Release();Check(!booth.Busy&&booth.UseCount==0,"Release reserved pair");
  Reset();lead=Actor(lot);partner=Actor(lot);booth=Booth(lot,true);booth.Claim(lead,null);booth.Occupant=lead;pair=new BoothPair(booth,lead,partner,false,true);ticket=new BoothRomance.Definition(pair);
  Check(Activate(ticket,lead,booth)&&!Activate(ticket,partner,booth),"Inside handoff admits lead before partner adopted");Check(booth.AdoptPartner(lead,partner)&&Activate(ticket,partner,booth),"Receiver activates after adoption");pair.Release();
 }
 static void Romance(bool modern,bool baby,bool accept){
  Reset();Lot lot=new Lot();Sim lead=Actor(lot),partner=Actor(lot);if(baby)lead.SimDescription.Gender=1;FittingBooth booth=Booth(lot,modern);Engine.Accept=accept;Fake.OnRequest=SceneEvents;
  Check(!Activate(new BoothRomance.Definition(baby),partner,booth),"No booth woohoo on an empty booth (TS2 PlayIn TEST)");booth.Claim(lead,null);booth.Occupant=lead;booth.HideActor(lead);
  Check(!Activate(new BoothRomance.Definition(baby),partner,booth),"No sneak-in until the occupant is trying clothes on");booth.AcceptingJoin=true;
  Check(Activate(new BoothRomance.Definition(baby),partner,booth),"Sneak-in offered while the occupant tries clothes on");Check(!new BoothRomance.Definition(baby).Allowed(partner,booth,true),"Booth woohoo is never autonomous");
  Check(new BoothRomance.Definition(baby).CreateInstance(booth,partner,null,false,true).Execute()&&booth.RequestedPartner==partner&&!booth.RequestedAccepted,"Sneak-in posts an undecided request to the fitting");
  Sims3.Gameplay.Socializing.LTR.Changed=0;Check(ClothingBoothSocials.QueueFromInside(booth,lead,partner,baby,booth.RequestedAccepted),"Fitting hands the booth to the pair");InteractionInstance action=lead.InteractionQueue.Next;Check(action.Execute(),"Master romance phase sequence completes");
  Check(Engine.SyncChecks==1&&Engine.ReceiverAccepted,"Reserved receiver passes native activation check");Check(Engine.FinishCalls==1,"Master performs linked completion");Check(Engine.PostWoohoo==(accept?1:0)&&Engine.Pregnancies==(accept&&baby?1:0),"Effects committed once only for accepted scene");Check(Sims3.Gameplay.Socializing.LTR.Changed==(accept?0:-5),"Being turned away costs 5 of relationship, once");
  Check(Engine.RelationshipQueries.Count>0&&Engine.RelationshipQueries[0]==lead,"The occupant inside decides (7F48AF7A:2007 param0)");
  Check(!booth.Busy&&booth.HiddenActors.Count==0&&booth.UseCount==0&&lead.SimRoutingComponent.Enabled&&partner.SimRoutingComponent.Enabled,"Pair restores both actors and booth");
  Check(Engine.Routes.Contains("front-hidden-lead")&&!Engine.Routes.Contains("front"),"Only the newcomer approaches; the occupant is already inside");
  StateMachineClient driver=null;List<string> phases=new List<string>();foreach(StateMachineClient d in Fake.Drivers)if(d.Graph.Contains("Pair")){driver=d;phases.AddRange(d.Requests);}Check(driver!=null&&driver.Actors.ContainsKey("y"),"Common driver includes second Sim");Check(phases.Contains(accept?"SecondOut":"RejectedOut")&&driver.Requests.Contains("Exit"),"Correct exit phases completed");Check(!phases.Contains("FirstIn")&&phases.Contains("SecondIn"),"Occupant never re-enters; newcomer sneaks in");
 }
 // TS2 rack "Ask To Join..." -> booth Join: the joiner decides at the entrance.
 static void AskToJoin(bool accept){
  Reset();Lot lot=new Lot();Sim a=Actor(lot),b=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);ClothingRack other=new ClothingRack();other.LotCurrent=lot;lot.Items.Add(other);Fake.OnRequest=SceneEvents;
  booth.Claim(a,null);booth.Occupant=a;booth.HideActor(a);Check(!Activate(new BoothAskToJoin.Definition(false),b,rack),"Ask To Join needs a Sim trying on clothes from this rack");booth.TrialRack=rack;booth.AcceptingJoin=true;
  Check(Activate(new BoothAskToJoin.Definition(false),b,rack)&&!Activate(new BoothAskToJoin.Definition(false),b,other),"Ask To Join only on the rack the garments came from");Check(!new BoothAskToJoin.Definition(false).Allowed(b,rack,true),"Ask To Join is never autonomous");
  Check(!Activate(new BoothAskToJoin.Definition(false),a,rack),"The occupant cannot join itself");
  Sims3.Gameplay.Socializing.LTR.Changed=0;Engine.Accept=accept;Check(new BoothAskToJoin.Definition(false).CreateInstance(rack,b,null,false,true).Execute(),"Joiner walks to the booth and decides");
  Check(Engine.Routes.Count>=1&&Engine.RelationshipQueries.Count==1&&Engine.RelationshipQueries[0]==b,"Joiner routes first, then decides himself (7F48AF7A:200F)");Check(Sims3.Gameplay.Socializing.LTR.Changed==(accept?0:-5),"A refused joiner costs 5 of relationship, once");
  if(!accept){Check(booth.RequestedPartner==null&&Engine.PostWoohoo==0&&booth.Busy,"Refusal leaves the occupant trying clothes on");bool refused=false;foreach(StateMachineClient d in Fake.Drivers)if(d.Graph.Contains("Extras"))foreach(string r in d.Requests)if(r.StartsWith("Reject"))refused=true;Check(refused,"Refusal gesture outside the booth");booth.Release(a);return;}
  Check(booth.RequestedPartner==b&&booth.RequestedAccepted,"Accepted join is posted as already decided");
  Engine.Accept=false;Engine.RelationshipQueries.Clear();Check(ClothingBoothSocials.QueueFromInside(booth,a,b,false,booth.RequestedAccepted)&&a.InteractionQueue.Next.Execute(),"Pre-accepted pair plays in");
  Check(Engine.PostWoohoo==1&&!booth.Busy&&Engine.RelationshipQueries.Count==0,"The occupant is not asked again (Join passes already accepted)");
 }
 static void JoinWindow(){
  Reset();Lot lot=new Lot();Sim a=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);Fake.OnRequest=SceneEvents;bool window=false;
  Engine.TimedLoop=delegate(Sim actor){if(booth.AcceptingJoin&&booth.TrialRack==rack&&booth.Occupant==actor&&booth.HiddenActors.Contains(actor.SimDescription.SimDescriptionId))window=true;};
  Check(ClothingTryOn.Singleton.CreateInstance(booth,a,null,false,true).Execute(),"Try on completes");Check(window,"The join window opens only while trying clothes on inside");Check(!booth.AcceptingJoin&&booth.TrialRack==null&&booth.RequestedPartner==null,"The join window closes when the fitting ends");
 }
 static void Facing(){
  foreach(bool modern in new[]{false,true})foreach(bool stale in new[]{false,true})foreach(Vector3 forward in new[]{new Vector3(0,0,1),new Vector3(1,0,0),new Vector3(0,0,-1),new Vector3(-1,0,0)}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);FittingBooth booth=Booth(lot,modern);booth.SetPosition(new Vector3(20,3,15));booth.SetForward(forward);booth.SlotFacesOutwards=stale;
   Check(ClothingBoothRouting.Front(actor,booth,null),"Rotated booth approach succeeds");Check((actor.ForwardVector-booth.GetForwardOfSlot(Slot.RoutingSlot_0)).Length()<.0001f,"Both models retain serialized native heading without a post-route reversal");Check((actor.Position-booth.GetSlotPosition(Slot.RoutingSlot_0)).Length()<.0001f,"Facing correction does not move original approach point");
   Check(ClothingBoothRouting.Stage(actor,booth,null)&& (actor.ForwardVector-booth.GetForwardOfSlot(Slot.RoutingSlot_0)).Length()<.0001f,"Staging and entrance share the same serialized facing basis");
  }
  Reset();Lot failedLot=new Lot();Sim failedActor=Actor(failedLot);failedActor.SetForward(new Vector3(1,0,0));FittingBooth failedBooth=Booth(failedLot,false);Engine.RouteWorks=false;
  Check(!ClothingBoothRouting.Front(failedActor,failedBooth,null)&&failedActor.ForwardVector.x==1,"Failed approach never forces a new pose or position");
 }
 static void JourneyMirror(bool cancel,bool autonomous){
  Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.IsSelectable=!autonomous;FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);MirrorBoundary mirror=new MirrorBoundary();mirror.LotCurrent=lot;lot.Items.Add(mirror);
  Fake.OnRequest=delegate(StateMachineClient driver,string phase){SceneEvents(driver,phase);if(cancel&&driver.Graph=="ElanvrOFBClothingMirror")actor.Reasons=ExitReason.Canceled;};
  bool result=ClothingTryOn.Singleton.CreateInstance(booth,actor,null,autonomous,true).Execute();Engine.RunDeferred();Check(result!=cancel,"Mirror journey reports completion or cancellation");Check(mirror.Calls==1&&mirror.SawCategory==OutfitCategories.Special,"Manual and autonomous mirrors see a temporary preview");
  Check(mirror.UseCount==0&&actor.CurrentOutfitCategory==OutfitCategories.Everyday&&actor.SimDescription.GetOutfitCount(OutfitCategories.Special)==0&&!booth.Busy&&rack.Quantity==10&&actor.Right==null,"Both mirror results restore outfit, prop, claim and unchanged stock");
  int ins=0,outs=0,returns=0,looks=0;foreach(StateMachineClient driver in Fake.Drivers){foreach(string phase in driver.Requests){if(phase=="GetIn")ins++;if(phase=="GetOut")outs++;if(phase=="PutBack")returns++;if(phase=="Casual"||phase=="Teeth"||phase=="Twist")looks++;}Check(driver.DisposeCalls==1,"Mirror path releases every native animation handle");}
  if(!cancel)Check(ins==2&&outs==2&&returns==1&&looks==3,"Complete journey enters twice, inspects three times and physically returns clothes once");else Check(returns==0,"Cancelled preview cannot continue returning via invalid scene");
 }
 static void MirrorLifecycle(){
  Reset();Lot lot=new Lot();FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);MirrorBoundary mirror=new MirrorBoundary();mirror.LotCurrent=lot;mirror.Position=new Vector3(1,0,0);lot.Items.Add(mirror);Fake.OnRequest=SceneEvents;
  for(int i=0;i<4;i++){Sim actor=Actor(lot);Check(new ClothingTryOn.Definition(ClothingCategory.Formal).CreateInstance(rack,actor,null,false,true).Execute(),"Sequential customer finishes exact-category mirror journey "+i);Check(mirror.UseCount==0&&rack.UseCount==0&&!booth.Busy,"Every customer releases mirror, rack and booth");Check(!actor.HasExitReason(ExitReason.ObjectInUse|ExitReason.TimedOut),"No native mirror queue timeout accumulated");Check(actor.Right==null&&actor.CarryStateMachine==null,"Returning an already parented parcel completes");}
  Check(mirror.Calls==4,"Same mirror remains usable by later customers");Sim first=Actor(lot),second=Actor(lot);using(ClothingMirrorUse lease=ClothingMirrorUse.Claim(first,mirror)){Check(lease!=null&&ClothingMirrorUse.Claim(second,mirror)==null,"Mirror is reserved before the route can yield");}Check(mirror.UseCount==0,"Reservation scope releases native use list");
  MirrorBoundary alternative=new MirrorBoundary();alternative.LotCurrent=lot;alternative.Position=new Vector3(5,0,0);lot.Items.Add(alternative);Engine.RackRoute=delegate(Sim actor,GameObject target,Slot slot){if(target==mirror){Engine.RouteWorks=false;actor.Reasons|=ExitReason.ObjectInUse|ExitReason.TimedOut|ExitReason.RouteFailed;}else if(target==alternative){Engine.RouteWorks=true;Check(!actor.HasExitReason(ExitReason.ObjectInUse|ExitReason.TimedOut|ExitReason.RouteFailed),"Only failed attempt exit reasons are cleared before alternative");}else Engine.RouteWorks=true;};
  Check(ClothingTryOn.Singleton.CreateInstance(rack,second,null,false,true).Execute(),"Failed closest mirror falls back to another mirror");Check(mirror.UseCount==0&&alternative.UseCount==0,"Failed route releases both reservations");
 }
 static void ExitVisibility(){
  foreach(bool modern in new[]{false,true})foreach(bool child in new[]{false,true})foreach(Vector3 facing in new[]{new Vector3(0,0,1),new Vector3(1,0,0),new Vector3(0,0,-1),new Vector3(-1,0,0)}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;actor.SetForward(facing);FittingBooth booth=Booth(lot,modern);booth.Claim(actor,null);booth.HideActor(actor);
   using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(actor,booth,null)){
    Check(motion.Phase("GetIn",true),"Exit test enters through the native state contract");
    Fake.OnRequest=delegate(StateMachineClient d,string phase){if(phase!="GetOut")return;Check(actor.GetHiddenFlags()==HiddenFlags.Model,"Exit request still hidden before first clip pose");Check((actor.ForwardVector+facing).Length()<.0001f,"Outward frame is committed only while hidden");Fake.Schedule(3,delegate{Check(actor.GetHiddenFlags()==HiddenFlags.Model,"Simulator can yield with no outside flash");d.Emit(49001);Check(actor.GetHiddenFlags()==HiddenFlags.Nothing,"CLIP marker reveals the prepared pose");});};
    Check(motion.LeaveBooth("GetOut",actor),"Prepared-pose exit completes for both models/ages/headings");Check((actor.ForwardVector+facing).Length()<.0001f,"No end-of-exit direction reversal");motion.Stop();
   }booth.Release(actor);Check(booth.HiddenActors.Count==0&&actor.SimRoutingComponent.Enabled,"Prepared-pose exit releases footprint and ledger");
  }
  foreach(bool cancel in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);Vector3 facing=actor.ForwardVector;FittingBooth booth=Booth(lot,false);booth.Claim(actor,null);booth.HideActor(actor);
   using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(actor,booth,null)){
    Check(motion.Phase("GetIn",true),"Exit test enters through the native state contract");
    Fake.OnRequest=delegate(StateMachineClient d,string phase){if(phase=="GetOut"&&cancel){actor.Reasons=ExitReason.Canceled;Fake.Schedule(3,delegate{d.Emit(49001);});}};
    Check(!motion.LeaveBooth("GetOut",actor),"Missing or canceled reveal marker cannot report success");Check(actor.GetHiddenFlags()==HiddenFlags.Model,"Failed reveal keeps actor hidden until recovery");Check((actor.ForwardVector-facing).Length()<.0001f,"Failure before reveal restores original actor frame");
   }booth.Release(actor);Check(actor.GetHiddenFlags()==HiddenFlags.Nothing&&actor.SimRoutingComponent.Enabled,"Failure recovery restores visibility and footprint");
  }
 }
 static void StandingHandoff(){
  Reset();Sim actor=Actor(new Lot());StateMachineClient native=StateMachineClient.Acquire(actor,"NativeStanding");actor.Standing.CurrentStateMachine=native;
  Fake.OnRequest=SceneEvents;using(ClothingAnimationSession motion=ClothingAnimationSession.Rack(actor,new ClothingRack(),null)){Check(actor.BridgeOrigin!=null&&actor.BridgeOrigin.Driver==native&&actor.Standing.Calls==1,"Scene starts from native standing origin");Check(motion.Phase("Start",true),"Body phase completes before pause");Check(motion.IdleBetweenPhases()&&actor.Standing.Calls==1,"Finite gesture retains native scene pose during scripted wait");Check(actor.Standing.Calls==1,"Pause does not start a competing standing graph");actor.BridgeOrigin=null;Check(motion.Phase("End",true),"Original phase contract remains valid after pause");motion.Stop();Check(actor.Standing.Calls==2,"Scene stop hands off while driver is alive");Check(actor.BridgeOrigin!=null&&actor.BridgeOrigin.Driver==native,"Scene disposal leaves standing origin alive");}
  Check(native.DisposeCalls==0&&native.ResetCalls==0,"Clothing never owns native standing driver");StateMachineClient outgoing=StateMachineClient.Acquire(actor,"OwnedCarry");actor.BridgeOrigin=new BridgeOrigin(outgoing,"x",Sims3.SimIFace.SACS.DriverRequestFlags.kNone,"Exit");ClothingAnimationHandoff.Forget(actor,native);Check(actor.BridgeOrigin.Driver==outgoing,"Cleanup preserves an unrelated animation origin");ClothingAnimationHandoff.Forget(actor,outgoing);outgoing.Dispose();Check(actor.BridgeOrigin==null,"Disposed owned driver leaves no dangling bridge");int calls=actor.Standing.Calls;Bootstrap.Generation++;Check(!ClothingAnimationHandoff.Idle(actor,Bootstrap.Generation-1)&&actor.Standing.Calls==calls,"World transition cannot idle stale actor");Bootstrap.Generation--;
 }
 static void RackContention(bool allBusy){
  Reset();Lot lot=new Lot();Sim first=Actor(lot),other=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack(),alternative=new ClothingRack();rack.LotCurrent=alternative.LotCurrent=lot;lot.Items.Add(rack);lot.Items.Add(alternative);rack.Position=new Vector3(1,0,0);alternative.Position=new Vector3(3,0,0);Fake.OnRequest=SceneEvents;
  using(ClothingRackUse lease=ClothingRackUse.Claim(other,rack)){Check(lease!=null&&ClothingBoothInteractions.Rack(first)==alternative,"Booth selects a free rack instead of waiting on the occupied nearest rack");Check(ClothingRackUse.Claim(first,rack)==null,"Second actor cannot claim a reserved rack");}
  Engine.RackRoute=delegate(Sim actor,GameObject target,Slot slot){Check(target.UseCount==1&&target.ActorsUsingMe.Contains(actor),"Rack claim is already held when native routing yields");Check(slot==(actor.SimDescription.Child?Slot.RoutingSlot_3:Slot.RoutingSlot_1),"Adult and child use original south garment contact");};
  bool occupied=false;Engine.TimedLoop=delegate(Sim actor){if(!occupied){occupied=true;rack.AddToUseList(other);if(allBusy)alternative.AddToUseList(other);}};
  Check(ClothingTryOn.Singleton.CreateInstance(booth,first,null,true,true).Execute(),"Fitting completes even when original rack is occupied during mirror visit");Engine.RunDeferred();
  Check(rack.UseCount==1&&rack.ActorsUsingMe.Contains(other),"Returning customer preserves the other actor's rack use");Check(alternative.UseCount==(allBusy?1:0)&&rack.Quantity==10&&alternative.Quantity==10,"Return does not consume stock or keep a free rack reserved");Check(first.Right==null&&first.CarryStateMachine==null&&!booth.Busy&&first.CurrentOutfitCategory==OutfitCategories.Everyday,"Busy rack return still restores outfit, hands and booth");
  int returns=0;foreach(StateMachineClient driver in Fake.Drivers)if(driver.Requests.Contains("PutBack")){returns++;Check(driver.Actors["rack"]==alternative,"Garments are animated at a free alternate rack");}Check(returns==(allBusy?0:1),"No animation or wait starts on an occupied return rack");
 }
 static void NativeRackFacing(){
  foreach(Type type in new[]{typeof(ClothingRack),typeof(ClothingRackPremium),typeof(ClothingDressRack),typeof(ClothingDressRackPremium)})foreach(bool child in new[]{false,true})foreach(Vector3 forward in new[]{new Vector3(0,0,1),new Vector3(1,0,0),new Vector3(0,0,-1),new Vector3(-1,0,0)}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;actor.SetPosition(new Vector3(6,2,3));actor.SetForward(-forward);ClothingRack rack=(ClothingRack)Activator.CreateInstance(type);rack.LotCurrent=lot;rack.SetPosition(new Vector3(20,2,15));rack.SetForward(forward);lot.Items.Add(rack);Slot slot=child?Slot.RoutingSlot_3:Slot.RoutingSlot_1;
   using(ClothingRackUse lease=ClothingRackUse.Claim(actor,rack)){Check(lease!=null&&ClothingRackUse.Route(actor,rack),"Every rack variant and age reaches its native contact");Check((actor.Position-rack.GetSlotPosition(slot)).Length()<.0001f,"Routing finishes at the serialized garment contact");Check((actor.ForwardVector-rack.GetForwardOfSlot(slot)).Length()<.0001f,"Native route heading remains authoritative when the animation starts");Check((rack.Position-actor.Position).x*actor.ForwardVector.x+(rack.Position-actor.Position).z*actor.ForwardVector.z>0,"Approach already faces garment before any clip");}
   Check(rack.UseCount==0,"Orientation check releases only its reservation");
  }
 }
 static void CarryBoundaries(){
  foreach(bool modern in new[]{false,true})foreach(bool child in new[]{false,true})foreach(bool autonomous in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;actor.IsSelectable=!autonomous;FittingBooth booth=Booth(lot,modern);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);MirrorBoundary mirror=new MirrorBoundary();mirror.LotCurrent=lot;lot.Items.Add(mirror);int carries=0,entries=0,exits=0,changes=0,returns=0;
   Engine.RackRoute=delegate(Sim a,GameObject target,Slot slot){if(carries==4)Check(a.CarryStateMachine!=null&&a.CarryStateMachine.DisposeCalls==0,"Return route keeps the garment mask active");};
   Fake.OnRequest=delegate(StateMachineClient d,string phase){
    if(phase=="Carry"){
     Check(CarryRequests(d)==1&&d.Entries.Count==1&&d.Entries[0]=="x:Enter","Each carry driver follows native Enter to Carry exactly once");
     carries++;Check(actor.CarryStateMachine==d&&actor.Right is ClothingParcel,"Carry owns the held garments before requesting its pose");
     if(carries==3)Check(actor.GetHiddenFlags()==HiddenFlags.Model&&booth.HiddenActors.Contains(actor.SimDescription.SimDescriptionId),"Return mask is enabled inside the booth");
     Fake.Schedule(3,delegate{d.Emit(49002);Check(actor.Right.GetHiddenFlags()==(carries==3?HiddenFlags.Everything:HiddenFlags.Nothing),"Prepared return prop stays hidden until the exit reveal");});return;
    }
    if(phase=="GetIn"){
     entries++;Check((actor.CarryStateMachine!=null)==(entries==1),"First entry retains carry; mirror re-entry has no garment mask");
     if(entries==1)Check(actor.Right!=null&&actor.CarryStateMachine.ResetCalls==0,"Entry never resets the live carry driver");
    }
    if(phase=="Change"){changes++;Check(actor.CarryStateMachine==null&&actor.Right==null&&actor.GetHiddenFlags()==HiddenFlags.Model,"Both outfit changes run inside without garment mask or prop");}
    if(d.Graph=="ElanvrOFBClothingMirror")Check(actor.CarryStateMachine==null&&actor.Right==null,"Mirror gestures have no garment mask");
    if(phase=="GetOut"){
     exits++;bool returning=exits==2;Check((actor.CarryStateMachine!=null)==returning,"Only the return exit starts with its mask already active");
     if(returning)Check(actor.Right!=null&&actor.Right.GetHiddenFlags()==HiddenFlags.Everything,"No prop appears before the prepared exit pose");
     Fake.Schedule(3,delegate{d.Emit(49001);if(returning)Check(actor.GetHiddenFlags()==HiddenFlags.Nothing&&actor.Right.GetHiddenFlags()==HiddenFlags.Nothing&&actor.CarryStateMachine!=null,"Exit marker reveals Sim and held clothes with the mask active");});return;
    }
    if(phase=="PutBack"){
     returns++;StateMachineClient carry=actor.CarryStateMachine;Check(carry!=null&&carry.ResetCalls==0,"Returning starts with the garment mask intact");
     Fake.Schedule(3,delegate{d.Emit(49002);Check(actor.CarryStateMachine==carry&&actor.Right.GetHiddenFlags()==HiddenFlags.Nothing,"Prepared return pose retains its grip");});
     Fake.Schedule(45,delegate{Check(actor.CarryStateMachine==carry&&carry.ResetCalls==0,"Mask survives until the actual garment release marker");d.Emit(101);Check(actor.CarryStateMachine==null&&carry.ResetCalls==1&&carry.DisposeCalls==1&&actor.Right.GetHiddenFlags()==HiddenFlags.Everything,"Release marker hides garments and removes the mask exactly once");d.Emit(101);d.Emit(49002);Check(carry.ResetCalls==1&&carry.DisposeCalls==1&&actor.Right.GetHiddenFlags()==HiddenFlags.Everything,"Repeated release/pose events cannot revive the prop or remove the mask twice");});return;
    }
    SceneEvents(d,phase);
   };
   Check(ClothingTryOn.Singleton.CreateInstance(rack,actor,null,autonomous,true).Execute(),"Complete carry boundary journey succeeds for both booths, ages and selection modes");
   Check(carries==4&&entries==2&&exits==2&&changes==2&&returns==1,"Early pickup and inside-booth masks plus two freshly entered walking drivers complete the journey");
   Check(actor.CarryStateMachine==null&&actor.Right==null&&actor.Left==null&&!booth.Busy&&booth.HiddenActors.Count==0&&rack.Quantity==10&&rack.UseCount==0,"Completed carry boundary journey restores hands, booth, rack and stock");
   foreach(StateMachineClient d in Fake.Drivers)Check(d.ResetCalls==1&&d.DisposeCalls==1,"All carry and scene drivers are released once");
  }
  foreach(bool cancel in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);bool reached=false;
   Fake.OnRequest=delegate(StateMachineClient d,string phase){if(phase!="PutBack"){SceneEvents(d,phase);return;}reached=true;Check(actor.CarryStateMachine!=null,"Failed return still reaches the rack carrying its clothes");Fake.Schedule(3,delegate{d.Emit(49002);});if(cancel)Fake.Schedule(30,delegate{actor.Reasons=ExitReason.Canceled;d.Emit(101);});};
   Check(!ClothingTryOn.Singleton.CreateInstance(rack,actor,null,false,true).Execute()&&reached,"Canceled or missing release marker cannot report a completed return");Engine.RunDeferred();
   Check(actor.CarryStateMachine==null&&actor.Right==null&&!booth.Busy&&actor.GetHiddenFlags()==HiddenFlags.Nothing&&rack.Quantity==10&&rack.UseCount==0,"Failure cleanup removes its carry mask and preserves stock and visibility");
   foreach(StateMachineClient d in Fake.Drivers)Check(d.ResetCalls==1&&d.DisposeCalls==1,"Failed return releases every scene and mask once");
  }
 }
 // Native C++ drawing is not emulated: this checks the packed transition
 // contract, source ownership, and prop continuity at both scene boundaries.
 static void NativeCarryStateContract(){
  Reset();Lot lot=new Lot();Sim actor=Actor(lot);ClothingParcel parcel=new ClothingParcel();parcel.ParentToSlot(actor,Sim.ContainmentSlots.RightHand);
  Dictionary<string,string[]> states=Fake.GraphTransitions["ElanvrOFBClothingParcelCarry"];
  Check(Array.IndexOf(states["Enter"],"Carry")>=0&&Array.IndexOf(states["Carry"],"Carry")<0,"Actual packed native carry graph has Enter to Carry and no Carry self transition");
  StateMachineClient driver=StateMachineClient.Acquire(actor,"ElanvrOFBClothingParcelCarry");driver.SetActor("x",actor);driver.SetActor("trashbag",parcel);driver.EnterState("x","Enter");driver.RequestState(true,"x","Carry");
  bool rejected=false;try{driver.RequestState(true,"x","Carry",Sims3.SimIFace.SACS.DriverRequestFlags.kNoRedundancyProtection|Sims3.SimIFace.SACS.DriverRequestFlags.kRequestEnsureAnimation);}catch(SacsErrorException){rejected=true;}
  Check(rejected&&CarryRequests(driver)==1,"0.26.12 repeated Carry fails the packed transition contract even with EnsureAnimation and NoRedundancy");driver.Reset();driver.Dispose();parcel.UnParent();parcel.Destroy();
 }
 static void WalkingCarryBridge(){
  foreach(bool modern in new[]{false,true})foreach(bool child in new[]{false,true})foreach(bool auto in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;actor.IsSelectable=!auto;FittingBooth booth=Booth(lot,modern);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);int starts=0,walks=0,parentCalls=0,unparents=0,hiddenChanges=0;bool armPlay=false;StateMachineClient grip=null,retired=null;GameObject held=null;
   Fake.OnReset=delegate(StateMachineClient d){
    if(d.Graph!="ElanvrOFBClothingParcelCarry"){armPlay=false;return;}
    if(d==grip&&starts%2==1){
     foreach(StateMachineClient finite in Fake.Drivers)if(finite.Graph!="ElanvrOFBClothingParcelCarry")Check(finite.DisposeCalls==1,"Early mask is retired only after finite body/stool scene disposal");
     held=actor.Right;Check(held!=null&&held.Parent==actor&&held.GetHiddenFlags()==HiddenFlags.Nothing,"Boundary replacement retains the visible held parcel");parentCalls=held.ParentCalls;unparents=held.UnParentCalls;hiddenChanges=held.HiddenChanges;retired=d;
    }
   };
   Engine.Walking=delegate(Sim a,string destination){
    if(a.Right==null)return;walks++;
    Check(armPlay,"Walking requires a freshly scheduled arm command after body-scene teardown, not a live carry pointer");
    Check(starts==walks*2&&a.CarryStateMachine==grip&&grip.ResetCalls==0&&grip.DisposeCalls==0&&CarryRequests(grip)==1,"Each walking leg uses its own fresh Enter to Carry driver");
    Check(!grip.UseActorBridgeOrigins&&a.BridgeOrigin==null,"Walking consumes completed standing origin and restores partial-layer body isolation");
    Check(a.Right==held&&a.Right.Parent==a&&a.Right.ParentCalls==parentCalls&&a.Right.UnParentCalls==unparents&&a.Right.HiddenChanges==hiddenChanges,"Carry replacement never reparents, drops, or changes prop visibility");
    Check(a.Right.UseCount==1&&a.Right.IsActorUsingMe(a),"Rebuilt native carry registers the same parcel exactly once");
    Check(a.Right.GetHiddenFlags()==HiddenFlags.Nothing&&(walks==1?destination=="booth":destination=="rack"),"Visible garments remain held on both walking legs");
   };
   Fake.OnRequest=delegate(StateMachineClient d,string phase){
    if(phase=="Carry"){
     starts++;Check(CarryRequests(d)==1&&d.Entries.Count==1&&d.Entries[0]=="x:Enter","Every new carry follows actual native Enter to Carry once");
     if(starts%2==0){
      Check(retired!=null&&retired!=d&&retired.ResetCalls==1&&retired.DisposeCalls==1,"Walking adopts a new driver after releasing the interrupted early mask");
      Check(d.UseActorBridgeOrigins&&actor.BridgeOrigin==null,"Only the newly entered walking driver adopts the completed standing origin");
      Check(d.RequestFlags[0]==Sims3.SimIFace.SACS.DriverRequestFlags.kNone,"Walking uses ordinary native EnterWhileHolding flags without forcing loop reentry");
      Check(actor.Right==held&&held.Parent==actor&&held.ParentCalls==parentCalls&&held.UnParentCalls==unparents&&held.HiddenChanges==hiddenChanges,"Fresh carry leaves parcel parent and visibility untouched before its pose marker");
     }else Check(!d.UseActorBridgeOrigins,"Early arm overlay preserves the pending full-body scene bridge");
     grip=d;armPlay=true;
    }
    SceneEvents(d,phase);
   };
   Check(ClothingTryOn.Singleton.CreateInstance(rack,actor,null,auto,true).Execute(),"Fresh native carry boundaries complete the fitting journey");
   Check(walks==2&&starts==4,"Two early masks and two fresh walking masks cover both directions");
   Check(actor.CarryStateMachine==null&&actor.Right==null&&!booth.Busy,"Fresh driver replacement preserves release at final rack event");
  }
  foreach(int failedAt in new[]{2,4})foreach(bool cancel in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);FittingBooth booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);int carries=0;bool rebuilt=false;
   Fake.OnRequest=delegate(StateMachineClient d,string p){if(p=="Carry"&&++carries==failedAt){rebuilt=true;if(cancel)actor.Reasons=ExitReason.Canceled;return;}SceneEvents(d,p);};
   Check(!ClothingTryOn.Singleton.CreateInstance(rack,actor,null,false,true).Execute()&&rebuilt,"Canceled or unprepared new walking mask aborts through bounded readiness wait");Engine.RunDeferred();
   Check(actor.CarryStateMachine==null&&actor.Right==null&&!booth.Busy&&rack.Quantity==10&&actor.GetHiddenFlags()==HiddenFlags.Nothing,"Failed walking mask cleans up without consuming stock or losing visibility");
   foreach(StateMachineClient d in Fake.Drivers)Check(d.ResetCalls==1&&d.DisposeCalls==1,"Every failed fresh walking and body driver is released once");
  }
 }
 static int CarryRequests(StateMachineClient d){int n=0;foreach(string p in d.Requests)if(p=="Carry")n++;return n;}
 static void BodyAndCarryHandoff(){
  foreach(bool modern in new[]{false,true})foreach(bool child in new[]{false,true}){
   Reset();Lot lot=new Lot();Sim actor=Actor(lot);actor.SimDescription.Child=child;FittingBooth booth=Booth(lot,modern);booth.Claim(actor,null);Fake.OnRequest=SceneEvents;
   using(ClothingAnimationSession motion=ClothingAnimationSession.Booth(actor,booth,null)){
    Check(motion.Phase("GetIn",true),"Handoff test enters booth");booth.HideActor(actor);Check(motion.Change(delegate{}),"Handoff test completes outfit replacement");Check(motion.LeaveBooth("GetOut",actor),"Handoff test completes prepared exit");
    actor.Standing.CurrentStateMachine=null;motion.Stop();StateMachineClient idle=actor.Standing.CurrentStateMachine;
    Check(idle!=null&&actor.BridgeOrigin!=null&&actor.BridgeOrigin.Driver==idle,"Missing post-outfit idle is prepared before disposing the body scene");Check(idle.DisposeCalls==0&&idle.ResetCalls==0,"Clothing leaves restored game-owned idle alive");
   }booth.Release(actor);
  }
  Reset();Lot carryLot=new Lot();Sim carrier=Actor(carryLot);FittingBooth carryBooth=Booth(carryLot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=carryLot;carryLot.Items.Add(rack);int carries=0;BridgeOrigin offered=null;
  Fake.OnRequest=delegate(StateMachineClient d,string phase){
   if(phase=="GetClothes"||phase=="Change"){
    SceneEvents(d,phase);Fake.Schedule(55,delegate{offered=new BridgeOrigin(d,"x",Sims3.SimIFace.SACS.DriverRequestFlags.kNone,phase=="GetClothes"?"Exit":"GetOut");carrier.BridgeOrigin=offered;});return;
   }
   if(phase=="Carry"){
    carries++;if(carries%2==1){Check(!d.UseActorBridgeOrigins,"Early right-arm overlay never consumes a whole-body bridge");Check(offered!=null&&carrier.BridgeOrigin==offered,"Pickup and inside-booth carry preserve the pending full-body origin");}else Check(d.UseActorBridgeOrigins&&carrier.BridgeOrigin==null,"Fresh walking carry consumes only completed standing origin");Fake.Schedule(3,delegate{d.Emit(49002);});return;
   }
   SceneEvents(d,phase);
  };
  Check(ClothingTryOn.Singleton.CreateInstance(rack,carrier,null,false,true).Execute(),"Full journey completes with a pending body bridge at both carry starts");Check(carries==4,"Both early body handoffs stay isolated and both walking masks are fresh");
 }
 public static int Main(){try{NativeCarryStateContract();WalkingCarryBridge();BodyAndCarryHandoff();NativeRackFacing();CarryBoundaries();
  RackContention(false);RackContention(true);
  JourneyMirror(false,false);JourneyMirror(false,true);JourneyMirror(true,false);MirrorLifecycle();StandingHandoff();
  Facing();Single(false,false);Single(true,false);Single(false,true);Single(true,true);
  ExitVisibility();SingleFailure("GetIn",true);SingleFailure("Change",true);SingleFailure("none",false);
  Wardrobe(false,false);Wardrobe(true,false);Wardrobe(false,true);Wardrobe(true,true);Ticket();
  Reset();Lot carryLot=new Lot();Sim carrier=Actor(carryLot);FittingBooth carryBooth=Booth(carryLot,false);ClothingRack carryRack=new ClothingRack();carryRack.LotCurrent=carryLot;carryLot.Items.Add(carryRack);Fake.OnRequest=SceneEvents;
  uint[] oldActors=(uint[])Fake.GraphActors["ElanvrOFBClothingParcelCarry"].Clone();for(int i=0;i<oldActors.Length;i++)if(oldActors[i]==Fake.HashActor("trashbag"))oldActors[i]=Fake.HashActor("trashpile");Fake.GraphActors["ElanvrOFBClothingParcelCarry"]=oldActors;
  Check(!ClothingTryOn.Singleton.CreateInstance(carryBooth,carrier,null,false,true).Execute(),"Original mismatched carry actor must reproduce native binding failure");
  Check(carrier.CarryStateMachine==null&&carrier.Right==null&&!carryBooth.Busy,"Partial native carry allocation cleaned on binding failure");Check(Bootstrap.Errors.Count==1,"Absent actor diagnosed as native carry failure");
  Romance(false,false,true);Romance(true,false,true);Romance(false,true,true);Romance(true,true,true);Romance(false,false,false);AskToJoin(true);AskToJoin(false);JoinWindow();
  Reset();Lot routeLot=new Lot();Sim routeLead=Actor(routeLot),routePartner=Actor(routeLot);FittingBooth routeBooth=Booth(routeLot,false);routeBooth.Claim(routeLead,null);routeBooth.Occupant=routeLead;routeBooth.HideActor(routeLead);Fake.OnRequest=SceneEvents;Engine.RouteWorks=false;
  Check(ClothingBoothSocials.QueueFromInside(routeBooth,routeLead,routePartner,false,false)&&!routeLead.InteractionQueue.Next.Execute(),"Failed receiver route is acknowledged and cancels the paired action");Check(!routeBooth.Busy&&routeBooth.HiddenActors.Count==0&&routeLead.SimRoutingComponent.Enabled&&Engine.PostWoohoo==0,"Route failure restores visible actors and does not grant effects");foreach(StateMachineClient d in Fake.Drivers)Check(d.DisposeCalls==1,"Failed receiver route releases animation handles");
  Reset();Lot stoolLot=new Lot();Sim child=Actor(stoolLot);child.SimDescription.Child=true;child.SetPosition(new Vector3(2,3,4));ClothingRack childRack=new ClothingRack();childRack.LotCurrent=stoolLot;Fake.OnRequest=SceneEvents;
  ClothingChildStool childScope=ClothingChildStool.Entrance(child,childRack);Check(childScope!=null&&child.Position.y>3.2f,"Real child stool helper steps up before browsing");Fake.GraphTransitions["ElanvrOFBClothingStepStoolChild"]["Enter"]=new string[]{"StepOn","Exit"};bool oldStepFailed=false;try{childScope.Finish();}catch(SacsErrorException){oldStepFailed=true;}
  Check(oldStepFailed,"Old serialized stool entry reproduces the direct StepOff rejection");Check(child.Position.x==2&&child.Position.y==3&&child.Position.z==4,"Rejected step down still restores original location");foreach(StateMachineClient d in Fake.Drivers)Check(d.DisposeCalls==1,"Rejected step down still disposes both native scenes");
  Reset();Lot lot=new Lot();Sim a=Actor(lot),b=Actor(lot);FittingBooth booth=Booth(lot,false);booth.Claim(a,null);booth.Occupant=a;booth.AcceptingJoin=true;Check(Activate(new BoothRomance.Definition(false),b,booth),"Sneak-in offered for occupant");b.Genealogy.Relatives.Add(a.Genealogy);Check(!Activate(new BoothRomance.Definition(false),b,booth),"TS2 PlayIn TEST excludes family");b.Genealogy.Relatives.Clear();b.SimDescription.Child=true;Check(!Activate(new BoothRomance.Definition(false),b,booth),"Adults only");b.SimDescription.Child=false;Check(!Activate(new BoothRomance.Definition(true),b,booth),"Same-sex pair cannot try for baby");b.SimDescription.Gender=1;Check(Activate(new BoothRomance.Definition(true),b,booth),"Baby offered without the TS3 liking gate");b.SimDescription.IsPregnant=true;Check(!Activate(new BoothRomance.Definition(true),b,booth),"Pregnant mother cannot try for baby");b.SimDescription.IsPregnant=false;b.SimDescription.Gender=0;Engine.Accept=false;Check(Activate(new BoothRomance.Definition(false),b,booth),"No relationship gate on the menu: the occupant decides");Engine.Accept=true;Check(new BoothRomance.Definition(false).CreateInstance(booth,b,null,false,true).Execute()&&booth.RequestedPartner==b,"Sneak-in posts request to current fitting action");Check(!Activate(new BoothRomance.Definition(false),Actor(lot),booth),"Second place already requested");Check(ClothingBoothSocials.QueueFromInside(booth,a,b,false,false),"Inside fitting action hands off ticketed romance");Check(a.InteractionQueue.Next.InteractionDefinition.Allowed(a,booth,false),"Handoff queue retest survives occupied booth");a.InteractionQueue.Next.Cleanup();Check(!booth.Busy,"Cancel queued handoff releases existing booth");
  Reset();lot=new Lot();a=Actor(lot);b=Actor(lot);booth=Booth(lot,true);b.SimDescription.Gender=1;booth.Claim(a,null);booth.Occupant=a;booth.HideActor(a);Fake.OnRequest=SceneEvents;Check(ClothingBoothSocials.QueueFromInside(booth,a,b,true,false),"Inside baby handoff queues");Check(a.InteractionQueue.Next.Execute(),"Inside handoff completes without re-entering first Sim");Check(!Fake.Drivers[0].Requests.Contains("FirstIn")&&Fake.Drivers[0].Requests.Contains("SecondIn")&&Engine.PostWoohoo==1&&!booth.Busy,"Already-inside sequence and cleanup");
  Reset();lot=new Lot();a=Actor(lot);booth=Booth(lot,false);ClothingRack rack=new ClothingRack();rack.LotCurrent=lot;lot.Items.Add(rack);Fake.OnRequest=SceneEvents;FittingBooth owned=booth;
  Engine.TimedLoop=delegate(Sim actor){Engine.TimedLoop=null;Check(Activate(EndFitting.Singleton,actor,owned),"End fitting only for current owner preview");Check(EndFitting.Singleton.CreateInstance(owned,actor,null,false,true).Execute(),"End fitting cancels current preview");};
  Check(!ClothingTryOn.Singleton.CreateInstance(booth,a,null,false,true).Execute(),"End fitting interrupts preview");Engine.RunDeferred();Check(!booth.Busy&&a.SimRoutingComponent.Enabled&&a.GetHiddenFlags()==HiddenFlags.Nothing&&a.CurrentOutfitCategory==OutfitCategories.Everyday,"End fitting restores outfit and visibility");Check(!Activate(EndFitting.Singleton,b,booth),"An outsider cannot end fitting");
  Vector3 staging=ClothingBoothRouting.StagingPoint(new Vector3(3,4,5),new Vector3(0,0,2));Check(Math.Abs(staging.x-3.8)<.0001&&staging.y==4&&staging.z==5,"Staging uses normalized local side, retaining floor height");
  Console.WriteLine("Clothing booth managed flow PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);foreach(Exception e in Bootstrap.Errors)Console.Error.WriteLine(e);foreach(string line in ClothingDiagnostics.Lines)Console.Error.WriteLine(line);return 1;}finally{ClothingAnimationSession.Shutdown();ClothingBoothSocials.Shutdown();}}
}
class MirrorBoundary:GameObject,Sims3.Gameplay.Interfaces.IMirror{public int Calls;public OutfitCategories SawCategory;public bool Route(InteractionInstance action){throw new Exception("Fitting must not enter a native mirror queue with a rack/booth interaction");}}
