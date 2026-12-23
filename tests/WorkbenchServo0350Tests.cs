using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Autonomy;using Sims3.SimIFace;
public static class WorkbenchServo0350Tests
{
 static int Count;static void Check(bool value,string label){Count++;if(!value)throw new Exception("FAIL: "+label);}static void Near(float a,float b,string label){Check(Math.Abs(a-b)<.002,label+" ("+a+"/"+b+")");}
 static void Reset(){WorkbenchServoNeeds.Stop();Registry.Data=new SaveData();SimDescription.All.Clear();Bootstrap.Ready=true;Bootstrap.Now=0;Bootstrap.Generation++;ModRemoval.InProgress=false;GameUtils.World=1;WorkbenchServoCommand.Queued.Clear();}
 static Sim Add(ulong id,bool commit){Sim sim=new Sim();sim.SimDescription=new SimDescription{SimDescriptionId=id,CreatedSim=sim};SimDescription.All[id]=sim.SimDescription;Registry.Data.Servos.Add(new WorkbenchServoState{Committed=commit,SimId=id,World=1});return sim;}
 static WorkbenchServoState State(Sim sim){return WorkbenchServoNeeds.Find(sim);}static void Minute(int n){Bootstrap.Now=n;WorkbenchServoNeeds.Tick();}
 public static int Main(){try{Rules();Clock();Isolation();Water();Recovery();Faults();Console.WriteLine("PASS: "+Count+" Servo rules/controller assertions (native boundaries simulated)");return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
 static void Rules(){
  for(int p=-100;p<=100;p++){
   Near(WorkbenchServoRules.Power(p,false,false,false,false,false),Math.Max(-100,p-1),"original normal power drain");
   Near(WorkbenchServoRules.Power(p,true,false,false,false,false),Math.Min(100,p+15),"original recharge");
   Near(WorkbenchServoRules.Power(p,false,true,true,false,false),p,"power down preserves power");
   Near(WorkbenchServoRules.Power(p,false,false,true,true,false),p,"vampire night");
   Near(WorkbenchServoRules.Power(p,false,false,true,false,true),Math.Max(-100,p-3),"vampire indoors day");
   Near(WorkbenchServoRules.Power(p,false,false,true,false,false),Math.Max(-100,p-40),"vampire outside day");
   Check(WorkbenchServoRules.RechargeNeeded(p)==(p< -80),"strict low power boundary");Check(WorkbenchServoRules.EmergencyShutdown(p)==(p<= -100),"shutdown boundary");
  }
  for(int positive=0;positive<=100;positive+=5)for(int dirty=-100;dirty<=0;dirty+=5)Near(WorkbenchServoRules.Environment(positive,dirty),positive+dirty,"native decoration and dirtiness");
  Near(WorkbenchServoRules.Environment(100,100),100,"room clamp high");Near(WorkbenchServoRules.Environment(-100,-100),-100,"room clamp low");
  Check(WorkbenchServoRules.PowerBucket(9.999)==0&&WorkbenchServoRules.PowerBucket(10)==1&&WorkbenchServoRules.PowerBucket(19.99)==1&&WorkbenchServoRules.PowerBucket(20)==2,"original ten minute cadence");
  Check(WorkbenchServoRules.PowerBucket(double.NaN)==-1&&WorkbenchServoRules.PowerBucket(-1)==-1,"invalid clock");
 }
 static void Clock(){
  Reset();Sim sim=Add(1,true);Check(WorkbenchServoNeeds.Bind(sim),"registered Servo binds");
  for(int n=0;n<=19;n++){Minute(n);Near(State(sim).Power,n<10?100:99,"minute clock "+n);Near(sim.Motives.GetValue(CommodityKind.Energy),State(sim).Power,"HUD power is controller power");for(int j=0;j<3;j++){WorkbenchServoNeeds.Tick();Near(State(sim).Power,n<10?100:99,"same minute is idempotent");}}
  Minute(20);Near(State(sim).Power,98,"next boundary");State(sim).Recharging=true;Minute(30);Near(State(sim).Power,100,"recharge clamps");Near(sim.Motives.GetValue(CommodityKind.Fun),-8f/60,"original recharge fun rate");Near(sim.Motives.GetValue(CommodityKind.Social),-20f/60,"original recharge social rate");
  State(sim).Recharging=false;Minute(3);Near(State(sim).Power,100,"clock rollback does not drain");Minute(10);Near(State(sim).Power,99,"cadence after rollback");
  State(sim).Power=-81;Minute(11);Check(WorkbenchServoCommand.Queued.Contains(WorkbenchServoCommand.Command.Recharge),"low power requests recharge");State(sim).Power=-100;Minute(12);Check(WorkbenchServoCommand.Queued.Contains(WorkbenchServoCommand.Command.PowerDown),"empty requests shutdown");
  sim.Motives.GetMotive(CommodityKind.Decoration).Value=37;sim.Motives.GetMotive(CommodityKind.Dirtiness).Value=-20;Minute(13);Near(State(sim).Environment,17,"reads native room result");
 }
 static void Isolation(){
  Reset();Sim sim=Add(1,false);Check(!WorkbenchServoNeeds.Bind(sim)&&!WorkbenchServoNeeds.IsServo(sim),"provisional description is not playable Servo");Check(sim.Motives.GetMotive(CommodityKind.Energy).HasDecay,"provisional untouched");
  Registry.Data.Servos[0].Committed=true;sim.InWorld=false;Check(!WorkbenchServoNeeds.Bind(sim),"out of world preview rejected");sim.InWorld=true;sim.SimDescription.CreatedSim=new Sim();Check(!WorkbenchServoNeeds.Bind(sim),"preview sharing description rejected");sim.SimDescription.CreatedSim=sim;
  State(sim).World=9;sim.SimDescription.MatchesServo=false;Check(!WorkbenchServoNeeds.Bind(sim)&&State(sim).World==9,"foreign world without private parts untouched");sim.SimDescription.MatchesServo=true;Check(WorkbenchServoNeeds.Bind(sim)&&State(sim).World==1,"actual travelling Servo rebinds");
  Sim stranger=new Sim{SimDescription=new SimDescription{SimDescriptionId=99}};Check(!WorkbenchServoNeeds.Bind(stranger),"ordinary Sim untouched");Check(stranger.Motives.GetMotive(CommodityKind.Hunger).HasDecay,"ordinary hunger decay kept");
  WorkbenchServoNeeds.Stop();sim.Motives.GetMotive(CommodityKind.Hygiene).HasDecay=false;Check(WorkbenchServoNeeds.Bind(sim),"preexisting freeze binds");WorkbenchServoNeeds.Stop();Check(!sim.Motives.GetMotive(CommodityKind.Hygiene).HasDecay,"preexisting freeze restored");Check(sim.Motives.GetMotive(CommodityKind.Energy).HasDecay,"owned power freeze restored");
  Check(WorkbenchServoNeeds.Bind(sim),"bind for motive recreation");Motive replacement=new Motive{Value=25};sim.Motives.Values[CommodityKind.Energy]=replacement;Check(WorkbenchServoNeeds.Bind(sim)&&!replacement.HasDecay,"recreated native motives rebound");WorkbenchServoNeeds.Stop();Check(replacement.HasDecay,"new motive lease restored");
  Check(WorkbenchServoNeeds.Bind(sim),"bind for soft motive recreation");State(sim).PoweredDown=true;Minute(1);Motive social=new Motive{Value=31};sim.Motives.Values[CommodityKind.Social]=social;Check(WorkbenchServoNeeds.Bind(sim)&&!social.HasDecay,"recreated Social uses a new power-down lease");sim.SimDescription.AgingEnabled=true;Check(WorkbenchServoNeeds.Bind(sim)&&!sim.SimDescription.AgingEnabled,"native aging toggle cannot age a registered Servo");WorkbenchServoNeeds.Stop();Check(social.HasDecay,"new Social lease restores its original decay");
  Bootstrap.Ready=false;Check(!WorkbenchServoNeeds.Bind(sim),"world cleanup rejects binding");Bootstrap.Ready=true;ModRemoval.InProgress=true;Check(!WorkbenchServoNeeds.Bind(sim),"removal rejects binding");
 }
 static void Water(){
  Reset();Sim sim=Add(1,true);Check(WorkbenchServoNeeds.Bind(sim),"water bind");sim.BuffManager.Wet=true;Minute(1);Near(State(sim).Power,70,"soaked power damage per minute");Near(sim.Motives.GetValue(CommodityKind.Fun),-15,"soaked fun");Near(sim.Motives.GetValue(CommodityKind.Social),-15,"soaked social");
  WorkbenchServoNeeds.Tick();Near(State(sim).Power,70,"same minute water idempotence");State(sim).PoweredDown=true;Minute(2);Near(State(sim).Power,70,"powered down protected from water");Check(!sim.Motives.GetMotive(CommodityKind.Fun).HasDecay&&!sim.Motives.GetMotive(CommodityKind.Social).HasDecay,"power down freezes original social and fun");
  State(sim).PoweredDown=false;sim.BuffManager.Wet=false;Minute(3);Check(sim.Motives.GetMotive(CommodityKind.Fun).HasDecay&&sim.Motives.GetMotive(CommodityKind.Social).HasDecay,"wake restores social fun");
  sim.Posture=new Sims3.Gameplay.Pools.SwimmingInPool();Minute(4);Near(State(sim).Power,40,"pool counts as water");Minute(100);Near(State(sim).Power,9,"unloaded interval is not burst damage");
 }
 static void Recovery(){
  Reset();Sim pending=Add(1,false),servo=Add(2,true),foreign=Add(3,false);foreign.SimDescription.Household.HouseholdId=44;Registry.Data.Servos[2].HouseholdId=11;Registry.Data.Servos[0].HouseholdId=1;State(servo).Recharging=true;
  WorkbenchServoNeeds.Recover();Check(pending.SimDescription.Disposed&&pending.HasBeenDestroyed,"own provisional actor rolls back");Check(!foreign.SimDescription.Disposed&&!foreign.HasBeenDestroyed,"foreign resident never removed");Check(!State(servo).Recharging,"in-progress recharge not persisted");Check(!servo.SimDescription.AgingEnabled,"original Servo does not age");
  Reset();Sim sim=Add(1,true);sim.Motives.GetMotive(CommodityKind.Social).HasDecay=false;WorkbenchServoNeeds.Bind(sim);State(sim).PoweredDown=true;Minute(1);WorkbenchServoNeeds.Stop();Check(!sim.Motives.GetMotive(CommodityKind.Social).HasDecay,"third-party social freeze kept on stop");
 }
 static void Faults(){
  for(int mood=-100;mood<=100;mood++){
   int eligible=0;for(int draw=0;draw<70;draw++)if(WorkbenchServoRules.StartsMalfunction(mood,draw))eligible++;
   Check(eligible==Math.Max(0,Math.Min(70,-mood)),"per-minute malfunction probability for motive "+mood);
  }
  for(int skill=0;skill<=1000;skill++){
   Check(WorkbenchServoRules.ServoRepairStep(skill)==skill/5,"integer mechanical progress "+skill);
   Check(WorkbenchServoRules.ServoRepairShock(skill,false)==(1000-skill)/10/20,"dry shock threshold "+skill);
   Check(WorkbenchServoRules.ServoRepairShock(skill,true)==(1000-skill)/10/4,"puddle shock threshold "+skill);
  }
  Reset();Sim sim=Add(1,true);WorkbenchServoNeeds.Bind(sim);
  WorkbenchServoChores.Checks=0;WorkbenchServoFault.Checks=0;WorkbenchServoFault.QueueResult=true;Minute(60);
  Check(WorkbenchServoFault.Checks==1&&WorkbenchServoChores.Checks==0,"malfunction gets the first queued action");
  WorkbenchServoFault.QueueResult=false;Minute(61);
  Check(WorkbenchServoFault.Checks==2&&WorkbenchServoChores.Checks==1,"healthy idle Servo may take a chore");
  WorkbenchServoFault.QueueResult=true;State(sim).Power=-100;WorkbenchServoCommand.Queued.Clear();Minute(62);
  Check(!WorkbenchServoCommand.Queued.Contains(WorkbenchServoCommand.Command.PowerDown),"malfunction admission cannot be bypassed by emergency power-down");
  State(sim).Malfunctioning=true;int checks=WorkbenchServoFault.Checks;Minute(63);Check(WorkbenchServoFault.Checks==checks,"running malfunction is not requeued or interrupted by needs");State(sim).Malfunctioning=false;
  State(sim).MalfunctionPending=true;Minute(64);Check(WorkbenchServoFault.Checks==checks+1,"persisted pending episode is retried before ordinary needs");State(sim).MalfunctionPending=false;
  State(sim).MalfunctionPending=true;State(sim).Recharging=true;State(sim).Power=-100;Minute(70);Near(State(sim).Power,-85,"pending amok never freezes an active recharge");Minute(80);Near(State(sim).Power,-70,"recharge keeps its ten-minute cadence while pending");
  WorkbenchServoNeeds.Tick();Near(State(sim).Power,-70,"pending recharge remains idempotent within one minute");State(sim).MalfunctionPending=false;
  WorkbenchServoFault.QueueResult=false;
  State(sim).Broken=true;State(sim).RepairRemaining=100;State(sim).Recharging=true;State(sim).Power=17;
  Minute(90);
  Check(State(sim).PoweredDown&&!State(sim).Recharging&&State(sim).RepairRemaining==100,"breakdown remains powered down with stable repair progress");
  Near(State(sim).Power,17,"a broken Servo does not charge or drain");
  Check(WorkbenchServoChores.Checks==1&&WorkbenchServoCommand.Queued.Contains(WorkbenchServoCommand.Command.Wait),"broken Servo waits rather than taking chores");
 }
}
