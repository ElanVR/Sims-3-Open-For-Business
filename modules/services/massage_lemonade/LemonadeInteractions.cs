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
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // TS2 'Make and sell lemonade' / 'Sell Lemonade' / EP3 'Do NPC Job'
 // (7F9C13A1:1008, 1015, 102D): sit, make when empty, then the sell loop
 // (Stand - Sell, Check Commands, Get Smashed, Exit Skill Object).
 public sealed class LemonadeOperate:Interaction<Sim,LemonadeStand>
 {
  public enum Command{MakeSell,MakeFresh,Sell,Assigned}
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,LemonadeStand,LemonadeOperate>
  {
   public bool Available(Sim a,LemonadeStand t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}
   public Command Action;public Definition(){}public Definition(Command action){Action=action;}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p)
   {return MassageLemonadeText.Text(Action==Command.MakeFresh?MassageLemonadeText.MakeFresh:Action==Command.Sell||Action==Command.Assigned?MassageLemonadeText.SellLemonade:MassageLemonadeText.MakeSell);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(!LemonadeService.Near(a,t)||!LemonadeService.Usable(t)||t.Operator!=null&&t.Operator!=a)return false;
    if(Action==Command.Assigned){BusinessData b=Registry.At(t.LotCurrent);return b!=null&&b.Employee(a.SimDescription.SimDescriptionId)!=null;}
    if(auto||!LemonadeService.MayOperate(a,t))return false;
    int cups=LemonadeService.CupCount(t);if(Action==Command.Sell)return cups>0;
    return cups==0&&(Action!=Command.MakeFresh||LemonadeService.HasLemons(a));
   }
  }
  public static readonly InteractionDefinition MakeSell=new Definition(Command.MakeSell),MakeFresh=new Definition(Command.MakeFresh),Sell=new Definition(Command.Sell);
  private GameObject Spoon;private string Current;private LemonadeCup Pending;private LemonadeBuy PendingBuyer;private bool Skill;
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   Definition d=InteractionDefinition as Definition;if(d==null)return false;
   int generation=Bootstrap.Generation;bool entered=false;MassageLemonadeScene scene=null;
   try{
    bool result=Work(d,generation,ref entered,ref scene);
    // SACS requests yield: finish the scene in the body, never in finally.
    if(scene!=null)scene.Stop();
    return result;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Operate",ex);return false;}
   finally{
    StopSkill();if(scene!=null)scene.Dispose();Unstick();
    if(Target!=null&&Target.Operator==Actor){Target.Operator=null;Target.Making=false;Target.MakeRequest=0;Target.CleanRequested=false;LemonadeBuy waiting=Target.Waiting;if(waiting!=null){Target.Waiting=null;waiting.Fail();}}
    if(entered)StandardExit();
   }
  }
  private bool Live(int generation){return generation==Bootstrap.Generation&&Bootstrap.Ready&&Target!=null&&!Target.HasBeenDestroyed&&Target.Operator==Actor&&!Actor.HasExitReason(ExitReason.Default);}
  private bool Work(Definition d,int generation,ref bool entered,ref MassageLemonadeScene scene)
  {
   bool assigned=d.Action==Command.Assigned;
   if(!Actor.RouteToSlotAndCheckInUse(Target,LemonadeService.Operator))return false;
   if(generation!=Bootstrap.Generation||Target.Operator!=null||!d.Available(Actor,Target))return false;
   Target.Operator=Actor;StandardEntry();entered=true;mSlot=Actor.Position;mFacing=Actor.ForwardVector;
   scene=new MassageLemonadeScene(this,Actor,"ElanvrOFBLemonadeStand"+LemonadeService.Tag(Actor));
   Spoon=scene.Prop("ElanvrOFBLemonadeSpoon",Actor,Sim.ContainmentSlots.RightHand);
   Dictionary<string,IGameObject> objects=new Dictionary<string,IGameObject>();objects["stand"]=Target;objects["spoon"]=Spoon;scene.Start(objects);
   // Lemonade - Make - Events (1009): adult 101 spoon in hand / 102 spoon away; child reversed.
   // Cup - Grab Cup - Events (1007): the sellee's 102/302 takes a stand cup into its hand.
   bool child=Actor.SimDescription.Child;
   scene.On(101,delegate{if(Current=="Make")MassageLemonadeScene.Show(Spoon,!child);});
   scene.On(102,delegate{if(Current=="Make")MassageLemonadeScene.Show(Spoon,child);else if(Current!=null&&Current.StartsWith("Sell"))HandOver();});
   scene.On(302,delegate{if(Current!=null&&Current.StartsWith("Sell"))HandOver();});
   SceneValid valid=delegate{return Live(generation);};
   mInside=true;Current="GetIn";if(!scene.Phase("GetIn",false,valid)){if(generation==Bootstrap.Generation&&Bootstrap.Ready)Leave(scene);return false;}
   if(d.Action==Command.MakeSell||d.Action==Command.MakeFresh){if(!Make(scene,d.Action==Command.MakeFresh,valid))return Leave(scene);}
   while(Live(generation)){
    if(Target.SmashRequested){Smashed(scene);return true;}
    if(assigned?!OnDuty()||Released():Exhausted())break;
    if(Target.CleanRequested){Target.CleanRequested=false;Current="Clean";if(!scene.Phase("Clean",false,valid))break;LemonadeService.RemoveCups(Target);continue;}
    int cups=LemonadeService.CupCount(Target);int request=Target.MakeRequest;Target.MakeRequest=0;
    if(cups==0&&(request>0||assigned)){if(!Make(scene,request==2,valid)&&assigned)break;continue;}
    LemonadeBuy buyer=Target.Waiting;
    if(buyer!=null&&cups==0){Target.Waiting=null;buyer.Fail();continue;}
    if(buyer!=null&&buyer.Ready){SellTo(scene,buyer,valid);continue;}
    // Waiting seated (TS2 sell loop): the seated neutral pose is played, otherwise the
    // operator stands up on his routing slot beside the stand until the next clip.
    // 0.38.31: the waiting clip ends as soon as the assigned operator is reassigned or called by the player.
    SceneValid waiting=assigned?(SceneValid)delegate{return valid()&&!Released();}:valid;
    Current="Seated";bool seated=scene.Phase("Seated",false,waiting);Current=null;
    if(!seated&&!(assigned&&Released()))scene.Hold(1f,waiting);
   }
   if(Target.SmashRequested&&!Target.HasBeenDestroyed){Smashed(scene);return true;}
   return Leave(scene);
  }
  // 0.38.38: a manager's order (ManagerLemonade.Send) holds no fixed post. Measured against the post it was
  // released at once (GetIn, GetOut) and the manager re-ordered every scan, never reaching other duties.
  internal bool ByManager;
  private bool Released(){ulong post=Target.AssignedOperatorId;return (ByManager?post!=0&&post!=Actor.SimDescription.SimDescriptionId:post!=Actor.SimDescription.SimDescriptionId)||BusinessUI.Called(Actor,typeof(LemonadeOperate));}
  private bool Leave(MassageLemonadeScene scene)
  {
   if(Target==null||Target.HasBeenDestroyed||Target.SmashRequested)return false;Current="GetOut";
   // 0.38.31 (bench 20261211_002901): after a Make cut short by a reassignment the GetOut end event never
   // came and the operator sat 45 s at the stand. The clip lasts a few seconds; 8 real seconds are the cap
   // (simulator ticks follow the game speed: bench 20261211_015646 still waited 30 s with a tick cap).
   DateTime until=DateTime.UtcNow.AddSeconds(8);
   bool ok=scene.Phase("GetOut",false,delegate{return DateTime.UtcNow<until;});if(!ok)scene.SkipExit=true;else mInside=false;return ok;
  }
  // 0.38.31 (bench 20261211_052840, frames 806-812 s): an order that cut GetIn short left the operator standing
  // inside the stand, where nobody could route to her. Without a completed GetOut she returns to her slot.
  private Vector3 mSlot,mFacing;private bool mInside;
  private void Unstick()
  {
   if(!mInside||Actor==null||Actor.HasBeenDestroyed||Target==null||Target.HasBeenDestroyed||Target.SmashRequested)return;mInside=false;
   Bootstrap.Trace("LEMONADE_UNSTICK; employee="+Actor.SimDescription.SimDescriptionId+"; from="+Actor.Position+"; to="+mSlot);
   Actor.SetPosition(mSlot);Actor.SetForward(mFacing);
  }
  // Skill - Exit Skill Object? with BCON 1002[2]=0: leave once a physical motive is negative.
  private bool Exhausted()
  {Motives m=Actor.Motives;return m!=null&&(m.GetValue(CommodityKind.Hunger)<0f||m.GetValue(CommodityKind.Bladder)<0f||m.GetValue(CommodityKind.Energy)<0f||m.GetValue(CommodityKind.Hygiene)<0f);}
  // Work Object Exit? for the assigned employee.
  private bool OnDuty()
  {BusinessData b=Registry.At(Target.LotCurrent);return b!=null&&b.Employee(Actor.SimDescription.SimDescriptionId)!=null&&(b.Open||b.StaffOnDuty);}
  // Lemonade - Make (1006): supplies (or two lemons), cooking skill, eight cups.
  private bool Make(MassageLemonadeScene scene,bool fresh,SceneValid valid)
  {
   if(!LemonadeService.CanSupply(Target,Actor,fresh))return false;
   Target.Making=true;
   try{
    StartSkill();Current="Make";bool ok=scene.Phase("Make",false,valid);StopSkill();MassageLemonadeScene.Show(Spoon,false);Current=null;
    if(!ok||Target.HasBeenDestroyed||Target.SmashRequested)return false;
    if(fresh?!LemonadeService.TakeLemons(Actor):!LemonadeService.PaySupplies(Target,Actor))return false;
    return LemonadeService.CreateCups(Target,Actor,fresh);
   }finally{Target.Making=false;}
  }
  private void StartSkill(){if(!Skill&&Actor.SimDescription.TeenOrAbove&&Actor.SkillManager!=null){Actor.SkillManager.StartGainAndAddSkillIfNeeded(SkillNames.Cooking,LemonadeRules.CookingPointsPerHour);Skill=true;}}
  private void StopSkill(){if(Skill){Skill=false;if(Actor!=null&&Actor.SkillManager!=null)Actor.SkillManager.StopSkillGain(SkillNames.Cooking);}}
  // Stand - Sell (100E): payment, seller/sellee pair by buyer age, owner credit.
  private void SellTo(MassageLemonadeScene scene,LemonadeBuy buyer,SceneValid valid)
  {
   LemonadeCup cup=LemonadeService.TopCup(Target);Sim customer=buyer.Actor;
   if(cup==null||customer==null||customer.HasBeenDestroyed||!LemonadeService.Charge(Target,Actor,customer)){Target.Waiting=null;buyer.Fail();return;}
   Pending=cup;PendingBuyer=buyer;string state="Sell"+LemonadeService.Tag(customer);
   bool ok=false;
   // The sellee's cup takes the TS2 grip (snapObjectPose o2a-lemonadeStand-rhCup-pose on R_Hand_grip).
   try{scene.BindSim("y",customer);scene.BindObject("cup",buyer.Cup);Current=state;ok=scene.Phase(state,true,delegate{return valid()&&buyer.Ready;});}
   finally{scene.Unbind("cup");scene.Unbind("y");Current=null;}
   // The cup is paid for: hand it over even if the event was missed.
   if(Pending!=null)HandOver();
   Target.Waiting=null;buyer.Complete(true);
   Bootstrap.Trace("LEMONADE_SOLD; stand="+Target.ObjectId+"; buyer="+customer.SimDescription.SimDescriptionId+"; animated="+ok);
  }
  private void HandOver()
  {
   LemonadeCup cup=Pending;LemonadeBuy buyer=PendingBuyer;Pending=null;PendingBuyer=null;if(cup==null||buyer==null)return;
   buyer.Receive(cup.Fresh,cup.MadeAt,cup.SellerId);
   if(!cup.HasBeenDestroyed){try{cup.UnParent();}finally{cup.Destroy();}}
  }
  // Stand - Get Smashed (1018): the seated operator reacts, then is snapped out.
  private void Smashed(MassageLemonadeScene scene)
  {
   scene.Unbind("stand");Target.SmashAcknowledged=true;Current="Smashed";scene.Phase("Smashed",false,null);Current=null;
  }
 }

 // Seated commands (Interaction - ... Sitting, Stand - Check Commands) and the price dialog.
 public sealed class LemonadeCommand:ImmediateInteraction<Sim,LemonadeStand>
 {
  public enum Kind{MakeMore,MakeMoreFresh,CleanSeated,Price}
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,LemonadeStand,LemonadeCommand>
  {
   public Kind Action;public Definition(){}public Definition(Kind action){Action=action;}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p)
   {return MassageLemonadeText.Text(Action==Kind.MakeMore?MassageLemonadeText.MakeMore:Action==Kind.MakeMoreFresh?MassageLemonadeText.MakeMoreFresh:Action==Kind.CleanSeated?MassageLemonadeText.CleanUp:MassageLemonadeText.SetLemonadePrice);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!LemonadeService.Near(a,t)||!LemonadeService.Usable(t))return false;
    if(Action==Kind.Price)return(t.Operator==null||t.Operator==a)&&LemonadeService.MayPrice(a,t);
    if(t.Operator!=a||t.Making||t.SmashRequested)return false;int cups=LemonadeService.CupCount(t);
    if(Action==Kind.CleanSeated)return cups>0&&!t.CleanRequested;
    return cups==0&&t.MakeRequest==0&&(Action==Kind.MakeMore||LemonadeService.HasLemons(a));
   }
  }
  public static readonly InteractionDefinition MakeMore=new Definition(Kind.MakeMore),MakeMoreFresh=new Definition(Kind.MakeMoreFresh),CleanSeated=new Definition(Kind.CleanSeated),Price=new Definition(Kind.Price);
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{
    Definition d=InteractionDefinition as Definition;if(d==null)return false;
    if(d.Action==Kind.MakeMore){Target.MakeRequest=1;return true;}
    if(d.Action==Kind.MakeMoreFresh){Target.MakeRequest=2;return true;}
    if(d.Action==Kind.CleanSeated){Target.CleanRequested=true;return true;}
    // Stand - Change Price (101E): the OFB Set Price dialog (TS2 Dialog type 0x28).
    LemonadeStand stand=Target;Sim actor=Actor;int price,mode;
    ServicePriceValid valid=delegate{return LemonadeService.Usable(stand)&&actor.LotCurrent==stand.LotCurrent&&(stand.Operator==null||stand.Operator==actor)&&LemonadeService.MayPrice(actor,stand);};
    if(ServicePriceDialog.Show(stand,LemonadeRules.DefaultPrice,stand.Price,stand.PriceMode,LemonadeRules.MaxPrice,valid,out price,out mode)){stand.Price=price;stand.PriceMode=mode;Bootstrap.Trace("LEMONADE_PRICE; stand="+stand.ObjectId+"; price="+price+"; mode="+mode);}
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Command",ex);return false;}
  }
 }

 // Interaction - Buy Lemonade (100D) and the cup's drink (Sip / icky lemonade).
 public sealed class LemonadeBuy:Interaction<Sim,LemonadeStand>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,LemonadeStand,LemonadeBuy>
  {
   public bool Available(Sim a,LemonadeStand t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p){return MassageLemonadeText.Text(MassageLemonadeText.BuyLemonade);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip)
   {return LemonadeService.Near(a,t)&&LemonadeService.Usable(t)&&t.Operator!=null&&t.Operator!=a&&!t.SmashRequested&&(t.Waiting==null||t.Waiting.Actor==a)&&LemonadeService.CupCount(t)>0;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  internal bool Ready,Done,Failed,HasCup;private GameObject HandCup;private bool CupFresh;private double CupMadeAt;private ulong CupSeller;
  internal void Fail(){Failed=true;Ready=false;}
  internal void Complete(bool ok){if(ok)Done=true;else Fail();}
  internal GameObject Cup{get{return HandCup;}}
  internal void Receive(bool fresh,double madeAt,ulong seller){CupFresh=fresh;CupMadeAt=madeAt;CupSeller=seller;HasCup=true;MassageLemonadeScene.Show(HandCup,true);}
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   int generation=Bootstrap.Generation;bool entered=false;MassageLemonadeScene drink=null;
   try{
    if(!LemonadeService.RouteToCustomer(Actor,Target))return false;
    if(generation!=Bootstrap.Generation||Target.Waiting!=null||!((Definition)InteractionDefinition).Available(Actor,Target))return false;
    StandardEntry();entered=true;
    drink=new MassageLemonadeScene(this,Actor,"ElanvrOFBLemonadeDrink"+LemonadeService.Tag(Actor));
    HandCup=drink.Prop("ElanvrOFBLemonadeCup",Actor,Sim.ContainmentSlots.RightHand);
    Target.Waiting=this;Actor.LoopIdle();Ready=true;
    double deadline=Bootstrap.Now+60;
    while(!Done&&!Failed&&generation==Bootstrap.Generation&&Bootstrap.Now<deadline&&!Target.HasBeenDestroyed&&Target.Operator!=null&&Target.Waiting==this){
     if(Actor.HasExitReason(ExitReason.Default))Ready=false;
     Simulator.Sleep(10u);
    }
    if(!Done||!HasCup||generation!=Bootstrap.Generation)return false;
    bool result=Drink(drink,generation);drink.Stop();return result;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Buy",ex);return false;}
   finally{
    Ready=false;if(!Done)Failed=true;
    if(Target!=null&&Target.Waiting==this)Target.Waiting=null;
    if(drink!=null)drink.Dispose();if(entered)StandardExit();
   }
  }
  // TS2 cup: 'Am I Spoiled' after 8 hours -> icky lemonade, nausea and a relationship hit
  // with the seller; otherwise sips add hunger (fresh more) and cost bladder.
  private bool Drink(MassageLemonadeScene drink,int generation)
  {
   Dictionary<string,IGameObject> objects=new Dictionary<string,IGameObject>();objects["cup"]=HandCup;drink.Start(objects);
   if(Bootstrap.Now-CupMadeAt>=LemonadeRules.SpoilMinutes){
    drink.On(102,delegate{MassageLemonadeScene.Show(HandCup,false);});
    bool ok=drink.Phase("Icky",false,null);
    Actor.BuffManager.AddElement(BuffNames.Nauseous,Origin.FromDisgustingFood);
    LemonadeService.Liking(Actor,LemonadeService.Sim(CupSeller),LemonadeRules.SpoiledLiking);
    return ok;
   }
   float hunger=CupFresh?LemonadeRules.FreshHungerPerHour:LemonadeRules.HungerPerHour;
   for(int n=0;n<LemonadeRules.Sips;n++){
    double before=Bootstrap.Now;
    if(!drink.Phase("Sip",false,delegate{return generation==Bootstrap.Generation&&!Actor.HasExitReason(ExitReason.Default);}))break;
    float hours=(float)Math.Max(LemonadeRules.SipMinutes,Bootstrap.Now-before)/60f;
    Actor.Motives.ChangeValue(CommodityKind.Hunger,hunger*hours);Actor.Motives.ChangeValue(CommodityKind.Bladder,LemonadeRules.BladderPerHour*hours);
   }
   return true;
  }
 }

 // Interaction - Clean Up (100B), standing at the customer side without an operator.
 public sealed class LemonadeClean:Interaction<Sim,LemonadeStand>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,LemonadeStand,LemonadeClean>
  {
   public bool Available(Sim a,LemonadeStand t){GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p){return MassageLemonadeText.Text(MassageLemonadeText.CleanUp);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&LemonadeService.Near(a,t)&&LemonadeService.Usable(t)&&t.Operator==null&&t.Waiting==null&&LemonadeService.CupCount(t)>0;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;
   int generation=Bootstrap.Generation;bool entered=false;MassageLemonadeScene scene=null;
   try{
    if(!LemonadeService.RouteToCustomer(Actor,Target))return false;
    if(generation!=Bootstrap.Generation||!((Definition)InteractionDefinition).Available(Actor,Target))return false;
    StandardEntry();entered=true;Target.AddToUseList(Actor);
    scene=new MassageLemonadeScene(this,Actor,"ElanvrOFBLemonadeCustomer"+LemonadeService.Tag(Actor));scene.Start(null);
    bool ok=scene.Phase("Clean",false,delegate{return generation==Bootstrap.Generation&&!Target.HasBeenDestroyed&&Target.Operator==null&&!Actor.HasExitReason(ExitReason.Default);});
    if(ok)LemonadeService.RemoveCups(Target);
    scene.Stop();return ok;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Clean",ex);return false;}
   finally{if(scene!=null)scene.Dispose();if(Target!=null&&!Target.HasBeenDestroyed)Target.RemoveFromUseList(Actor);if(entered)StandardExit();}
  }
 }

 // Interaction - Smash (1017) with 'Stand - Get Smashed - Events' (101A).
 public sealed class LemonadeSmash:Interaction<Sim,LemonadeStand>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,LemonadeStand,LemonadeSmash>
  {
   public bool Available(Sim a,LemonadeStand t){return Available(a,t,false);}
   public bool Available(Sim a,LemonadeStand t,bool auto){GreyedOutTooltipCallback tip=null;return Test(a,t,auto,ref tip);}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p){return MassageLemonadeText.Text(MassageLemonadeText.Smash);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip)
   {return (!auto||LemonadeService.Mean(a))&&LemonadeService.Near(a,t)&&LemonadeService.Usable(t)&&t.Operator!=a&&!t.SmashRequested&&(t.Operator!=null||!t.Making);}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   int generation=Bootstrap.Generation;bool entered=false,claimed=false;MassageLemonadeScene scene=null;LemonadeStandCrashed crashed=null;bool finished=false;
   try{
    if(!LemonadeService.RouteToCustomer(Actor,Target))return false;
    if(generation!=Bootstrap.Generation||!((Definition)InteractionDefinition).Available(Actor,Target))return false;
    Target.Smasher=Actor;claimed=true;StandardEntry();entered=true;
    Sim op=Target.Operator;LemonadeBuy waiting=Target.Waiting;if(waiting!=null){Target.Waiting=null;waiting.Fail();}
    if(op!=null){
     Target.SmashAcknowledged=false;Target.SmashRequested=true;double until=Bootstrap.Now+30;
     while(!Target.SmashAcknowledged&&Target.Operator!=null&&Bootstrap.Now<until&&generation==Bootstrap.Generation)Simulator.Sleep(10u);
    }
    crashed=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBLemonadeStandCrashed",ProductVersion.BaseGame)as LemonadeStandCrashed;
    if(crashed==null)throw new InvalidOperationException("Missing original smashed lemonade stand");
    crashed.SetPosition(Target.Position);crashed.SetForward(Target.ForwardVector);crashed.SetHiddenFlags(HiddenFlags.Everything);crashed.AddToWorld();
    scene=new MassageLemonadeScene(this,Actor,"ElanvrOFBLemonadeCustomer"+LemonadeService.Tag(Actor));
    Dictionary<string,IGameObject> objects=new Dictionary<string,IGameObject>();objects["stand"]=Target;objects["crashed"]=crashed;scene.Start(objects);
    LemonadeStand stand=Target;LemonadeStandCrashed wreck=crashed;
    scene.On(101,delegate{MassageLemonadeScene.Show(stand,false);LemonadeService.RemoveCups(stand);});
    scene.On(102,delegate{MassageLemonadeScene.Show(wreck,true);});
    bool ok=scene.Phase("Smash",false,null);
    MassageLemonadeScene.Show(crashed,true);MassageLemonadeScene.Show(Target,false);LemonadeService.RemoveCups(Target);finished=true;
    if(op!=null)LemonadeService.Liking(Actor,op,LemonadeRules.SmashLiking);
    scene.Stop();scene.Dispose();scene=null;
    double release=Bootstrap.Now+30;while(Target.Operator!=null&&Bootstrap.Now<release&&generation==Bootstrap.Generation)Simulator.Sleep(10u);
    Bootstrap.Trace("LEMONADE_SMASHED; stand="+Target.ObjectId+"; smasher="+Actor.SimDescription.SimDescriptionId+"; operator="+(op==null?"none":op.SimDescription.SimDescriptionId.ToString())+"; animated="+ok);
    return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Smash",ex);return false;}
   finally{
    if(scene!=null)scene.Dispose();
    if(finished){if(Target!=null&&!Target.HasBeenDestroyed)Target.Destroy();}
    else{if(crashed!=null&&!crashed.HasBeenDestroyed)crashed.Destroy();if(claimed&&Target!=null&&!Target.HasBeenDestroyed){Target.Smasher=null;Target.SmashRequested=false;}}
    if(entered)StandardExit();
   }
  }
 }

 // EP3 'Assign Job' (1036/1037): the owner or a manager sends an employee to run the stand.
 public sealed class LemonadeAssign:ImmediateInteraction<Sim,LemonadeStand>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,LemonadeStand,LemonadeAssign>
  {
   public Definition(){}
   // 0.38.27: one entry that opens the shared staff picker; the choice is a fixed post (user, 10/12/2026:
   // «Puesto fijo como en la caja»), run by LemonadeService.Assigned whenever that employee is on duty.
   internal static string Name(){return BusinessUI.LemonadeAssign;}
   protected override string GetInteractionName(Sim a,LemonadeStand t,InteractionObjectPair p){return Name();}
   private static bool Available(Sim a,LemonadeStand t){return LemonadeService.Near(a,t)&&LemonadeService.Usable(t)&&LemonadeService.MayAssign(a,t);}
   protected override bool Test(Sim a,LemonadeStand t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return !auto&&Available(a,t);}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   try{
    LemonadeStand stand=Target;BusinessData b=Registry.At(stand.LotCurrent);if(b==null||!LemonadeService.MayAssign(Actor,stand))return false;
    object picked=BusinessUI.AssignStaff(Actor,BusinessUI.Title(Definition.Name()),b,delegate(SimDescription s){return s.IsHuman&&s.TeenOrAbove;},delegate(ulong id){return id==stand.AssignedOperatorId;},OFBLocalization.Text("Quitar asignación"),null,false);
    if(picked==null||!LemonadeService.Usable(stand)||Registry.At(stand.LotCurrent)!=b)return false;
    if(picked==BusinessUI.ClearAssignment){Bootstrap.Trace("LEMONADE_UNASSIGN; stand="+stand.ObjectId+"; was="+stand.AssignedOperatorId);BusinessUI.PostCleared(b,stand.AssignedOperatorId,StaffJob.Lemonade);stand.AssignedOperatorId=0;return true;}
    BusinessUI.ReleasePosts(b,(ulong)picked,stand);stand.AssignedOperatorId=(ulong)picked;bool queued=LemonadeService.Assigned(stand);Bootstrap.Trace("LEMONADE_ASSIGN; stand="+stand.ObjectId+"; employee="+stand.AssignedOperatorId+"; queued="+queued);return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Assign",ex);return false;}
  }
 }

 // Interaction - Dispose (1025): removes the smashed stand.
 public sealed class LemonadeDispose:Interaction<Sim,LemonadeStandCrashed>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,LemonadeStandCrashed,LemonadeDispose>
  {
   protected override string GetInteractionName(Sim a,LemonadeStandCrashed t,InteractionObjectPair p){return MassageLemonadeText.Text(MassageLemonadeText.Dispose);}
   protected override bool Test(Sim a,LemonadeStandCrashed t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&LemonadeService.Near(a,t)&&t.InWorld&&!t.InUse;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   try{
    if(!Actor.RouteToObjectRadialRange(Target,1f,2f)||Target.HasBeenDestroyed||Target.InUse)return false;
    Actor.RouteTurnToFace(Target.Position);Target.Destroy();return true;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade.Dispose",ex);return false;}
  }
 }
}
