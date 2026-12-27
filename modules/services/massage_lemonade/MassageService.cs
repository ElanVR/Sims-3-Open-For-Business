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
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // TS2 'Massage Types' (BCON 7F514EE5:2000); Swedish is known by every Sim.
 public enum MassageKind{None=0,Acupressure=1,DeepTissue=2,HotStone=3,Swedish=4}
 public static class MassageRules
 {
  // Tuning - Massage (7F514EE5:2001): [7] price, [8] learning cost (teacher keeps half), [5]/[6] loops.
  public const int DefaultPrice=100,LearnCost=500,TeacherShare=LearnCost/2,Loops=12,MaxPrice=100000;
  // Tuning - Purchase Decision (7FEEB375:1003): always buys up to 60, never above 220, random in between.
  public const int AlwaysBuy=60,NeverBuy=220;
  // Accept/Reject Soc. & Rel. (7FEEB375:1000/1004): LTR +3/-2 each way, one shared TS3 liking.
  public const float AcceptLiking=3f+3f,RejectLiking=-2f-2f,SocialPerHour=50f;
  public const float AlarmMinutes=10f;public const int CustomerChance=15;public const double NpcLeaveMinutes=120;
  public static readonly MassageKind[] Kinds={MassageKind.Swedish,MassageKind.Acupressure,MassageKind.DeepTissue,MassageKind.HotStone};
  // Sub - Start Motive Increase (2015): comfort / energy / fun per hour for the massagee.
  public static float Comfort(MassageKind k){return k==MassageKind.Swedish?100f:k==MassageKind.Acupressure?25f:50f;}
  public static float Energy(MassageKind k){return k==MassageKind.Acupressure?100f:k==MassageKind.DeepTissue?50f:25f;}
  public static float Fun(MassageKind k){return k==MassageKind.HotStone?75f:k==MassageKind.DeepTissue?50f:25f;}
  // Sub - Set Result - Purchase Decision (1008).
  public static bool Buys(int price,out bool tooExpensive)
  {tooExpensive=price>NeverBuy;if(price<=AlwaysBuy)return true;if(tooExpensive)return false;return price<=RandomUtil.GetInt(AlwaysBuy,NeverBuy);}
  // Massage Business Mod (simler90, TS2): a customer only buys when hunger and bladder are
  // above -80 (Purchase Massage TEST / Set Result); a massage stops when either partner's
  // hunger or bladder reaches -90 (CT - Get/Give Massage). TS2 Comfort < 90 has no TS3 motive.
  public const float BuyNeedFloor=-80f,StopNeedFloor=-90f;
  // The mod's hidden motive 0 (+20 per massage, buys below 95, never decays in TS2): adapted (user,
  // 6/12/2026) as a 24 sim-hour pause before the same Sim buys another massage on its own or when sold one.
  public const double PauseMinutes=24*60;
  public static bool Rested(double last,double now){return last<=0||now<last||now-last>=PauseMinutes;}
  public static bool NeedsAllow(float hunger,float bladder){return hunger>BuyNeedFloor&&bladder>BuyNeedFloor;}
  public static bool NeedsStop(float hunger,float bladder){return hunger<=StopNeedFloor||bladder<=StopNeedFloor;}
 }
}
namespace Elanvr.OpenForBusiness
{
 public enum MassageMode{Purchase,Learn,LearnFrom,Ask,Give,Sell,Price,Assign}
 // One massage between a massagee (lead, drives the original graph) and a masseuse (linked follower).
 public sealed class MassageSession
 {
  public MassageTable Table;public Sim Massagee,Masseuse;public MassageKind Kind;public MassageMode Mode;public bool Teach;public int Charge;
  public int Generation=Bootstrap.Generation;public double Created=Bootstrap.Now;public bool Started,Done,Success;public MassageWork Lead,Follower;
  public bool Current{get{return Generation==Bootstrap.Generation&&Bootstrap.Ready&&Table!=null&&!Table.HasBeenDestroyed&&Table.Session==this&&Massagee!=null&&!Massagee.HasBeenDestroyed&&Masseuse!=null&&!Masseuse.HasBeenDestroyed;}}
  public void Release(){if(Table!=null&&Table.Session==this){Table.Session=null;Table.Massagee=null;Table.Masseuse=null;}}
 }
 internal static class MassageService
 {
  private static readonly Dictionary<ulong,AlarmHandle> Alarms=new Dictionary<ulong,AlarmHandle>();
  private static readonly Dictionary<ulong,bool> Creating=new Dictionary<ulong,bool>();
  internal static readonly Slot MassageeSlot=Slots.Hash("RoutingSlot_0"),MasseuseSlot=Slots.Hash("RoutingSlot_1");
  private static readonly ulong[] PurchaseKeys={0,MassageLemonadeText.PurchaseAcupressure,MassageLemonadeText.PurchaseDeepTissue,MassageLemonadeText.PurchaseHotStone,MassageLemonadeText.PurchaseSwedish};
  private static readonly ulong[] LearnKeys={0,MassageLemonadeText.LearnAcupressure,MassageLemonadeText.LearnDeepTissue,MassageLemonadeText.LearnHotStone,0};
  private static readonly ulong[] LearnFromKeys={0,MassageLemonadeText.LearnFromAcupressure,MassageLemonadeText.LearnFromDeepTissue,MassageLemonadeText.LearnFromHotStone,0};
  private static readonly ulong[] AskKeys={0,MassageLemonadeText.AskAcupressure,MassageLemonadeText.AskDeepTissue,MassageLemonadeText.AskHotStone,MassageLemonadeText.AskSwedish};
  private static readonly ulong[] GiveKeys={0,MassageLemonadeText.GiveAcupressure,MassageLemonadeText.GiveDeepTissue,MassageLemonadeText.GiveHotStone,MassageLemonadeText.GiveSwedish};
  private static readonly ulong[] SellKeys={0,MassageLemonadeText.SellAcupressure,MassageLemonadeText.SellDeepTissue,MassageLemonadeText.SellHotStone,MassageLemonadeText.SellSwedish};
  internal static string Menu(MassageMode mode,MassageKind kind,string name,int price)
  {
   int k=(int)kind;string n=name??string.Empty;
   switch(mode){
    case MassageMode.Purchase:return MassageLemonadeText.Text(PurchaseKeys[k],n,price);
    case MassageMode.Learn:return MassageLemonadeText.Text(LearnKeys[k],n,price);
    case MassageMode.LearnFrom:return MassageLemonadeText.Text(LearnFromKeys[k],n,price);
    case MassageMode.Ask:return MassageLemonadeText.Text(AskKeys[k],n);
    case MassageMode.Give:return MassageLemonadeText.Text(GiveKeys[k],n);
    case MassageMode.Sell:return MassageLemonadeText.Text(SellKeys[k],n);
    case MassageMode.Assign:return MassageLemonadeText.Text(MassageLemonadeText.AssignMasseuse,n);
    default:return MassageLemonadeText.Text(MassageLemonadeText.MassagePriceTitle);
   }
  }
  // Original graph state prefix: hot stone has male/female variants for the massagee.
  internal static string Prefix(MassageKind kind,Sim massagee,bool teach)
  {string p=kind==MassageKind.HotStone?(massagee.SimDescription.IsFemale?"HotStoneFemale":"HotStoneMale"):kind.ToString();return teach?p+"Teach":p;}

  // ---------------------------------------------------------------- eligibility
  internal static Sim Sim(ulong id){SimDescription d=SimDescription.Find(id);return d==null?null:d.CreatedSim;}
  internal static bool Adult(Sim sim)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&sim.SimDescription.IsHuman&&sim.SimDescription.YoungAdultOrAbove;}
  // 0.38.29 (user, 10/12/2026: «Permitir adolescentes»): a teen employee may give massages; receiving one stays adult.
  internal static bool Giver(Sim sim)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&sim.SimDescription.IsHuman&&sim.SimDescription.TeenOrAbove;}
  internal static bool Massageable(Sim sim){return Adult(sim)&&!sim.SimDescription.IsVisuallyPregnant;}
  internal static bool Usable(MassageTable table){return table!=null&&!table.HasBeenDestroyed&&table.InWorld&&!table.IsOnHandTool;}
  // A pending order that never started within an hour, or a dead session, frees the table.
  internal static bool Free(MassageTable table)
  {if(!Usable(table))return false;MassageSession s=table.Session;if(s==null)return true;if(s.Current&&(s.Started||Bootstrap.Now-s.Created<60))return false;s.Release();table.Session=null;return true;}
  // 0.39.2: an unowned business lot (register, stove, salon chair...) is still a community lot for the NPC masseuse.
  internal static bool Community(MassageTable table){Lot lot=table.LotCurrent;if(lot==null||!lot.IsCommunityLot)return false;BusinessData b=Registry.At(lot);return b==null||b.PublicCommunity&&ClothingCommunity.Unowned(lot);}
  internal static bool Residential(MassageTable table){Lot lot=table.LotCurrent;return lot!=null&&!lot.IsCommunityLot;}

  // ---------------------------------------------------------------- knowledge
  // Learning tokens per Sim (TS2 inventory tokens 43E4E952/6F59D392/4CE4E932).
  internal static bool Knows(SimDescription d,MassageKind kind)
  {
   if(kind==MassageKind.Swedish)return true;if(d==null||kind==MassageKind.None)return false;
   foreach(TalentData t in Registry.Data.Talents)if(t.SimId==d.SimDescriptionId)return(t.MassageKnown&(1<<(int)kind))!=0;
   return false;
  }
  internal static void Learn(Sim sim,MassageKind kind)
  {
   if(sim==null||kind==MassageKind.None||kind==MassageKind.Swedish)return;TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);t.MassageKnown|=1<<(int)kind;
   Bootstrap.Notify(sim,MassageLemonadeText.Text(MassageLemonadeText.LearnedMassage),false);Bootstrap.Trace("MASSAGE_LEARNED; sim="+sim.SimDescription.SimDescriptionId+"; kind="+kind);
  }
  // List - Masseuses/Teachers (Community Lot): the NPC masseuse gives Swedish and the
  // vacation destination's own massage (TS2 neighbourhood types 5/6/7).
  internal static MassageKind LocalKind()
  {
   WorldName world=GameUtils.GetCurrentWorld();
   if(world==WorldName.China)return MassageKind.Acupressure;if(world==WorldName.France)return MassageKind.DeepTissue;if(world==WorldName.Egypt)return MassageKind.HotStone;
   return MassageKind.None;
  }
  internal static bool IsNpc(MassageTable table,Sim sim){return sim!=null&&table.NpcMasseuseId!=0&&sim.SimDescription.SimDescriptionId==table.NpcMasseuseId;}
  internal static bool Gives(MassageTable table,Sim masseuse,MassageKind kind)
  {if(IsNpc(table,masseuse))return kind==MassageKind.Swedish||kind!=MassageKind.None&&kind==LocalKind();return masseuse!=null&&Knows(masseuse.SimDescription,kind);}
  // The table's working masseuse (TS2 attribute 9): the NPC masseuse or the assigned employee on duty.
  internal static Sim Attendant(MassageTable table)
  {Sim sim=table.Attendant;if(sim==null||sim.HasBeenDestroyed||sim.LotCurrent!=table.LotCurrent||!(sim.CurrentInteraction is MassageAttend)){table.Attendant=null;return null;}return sim;}

  // ---------------------------------------------------------------- business roles
  internal static bool OwnerFamily(Sim actor,MassageTable table)
  {
   BusinessData b=Registry.At(table.LotCurrent);if(b!=null)return actor.Household!=null&&actor.Household==Registry.Household(b);
   return table.LotCurrent!=null&&table.LotCurrent.Household!=null&&table.LotCurrent.Household==actor.Household;
  }
  internal static bool Staff(Sim sim,MassageTable table){BusinessData b=Registry.At(table.LotCurrent);return b!=null&&b.Employee(sim.SimDescription.SimDescriptionId)!=null;}
  // Massage Business Mod 'Be Employee - TEST': the owner, the owner's family or an employee.
  internal static bool MayWork(Sim actor,MassageTable table)
  {BusinessData b=Registry.At(table.LotCurrent);return b!=null&&(Adult(actor)&&(OwnerFamily(actor,table)||Registry.Owns(actor,b))||Giver(actor)&&b.Employee(actor.SimDescription.SimDescriptionId)!=null);}
  internal static bool Wants(Sim sim){return sim!=null&&sim.Motives!=null&&Rested(sim)&&MassageRules.NeedsAllow(sim.Motives.GetValue(CommodityKind.Hunger),sim.Motives.GetValue(CommodityKind.Bladder));}
  internal static bool Rested(Sim sim)
  {ulong id=sim.SimDescription.SimDescriptionId;foreach(TalentData t in Registry.Data.Talents)if(t.SimId==id)return MassageRules.Rested(t.LastMassage,Bootstrap.Now);return true;}
  internal static void Massaged(Sim sim){if(sim!=null&&sim.SimDescription!=null)Registry.Talents(sim.SimDescription.SimDescriptionId).LastMassage=Bootstrap.Now;}
  internal static bool Exhausted(Sim sim){return sim!=null&&sim.Motives!=null&&MassageRules.NeedsStop(sim.Motives.GetValue(CommodityKind.Hunger),sim.Motives.GetValue(CommodityKind.Bladder));}
  internal static bool MayAssign(Sim actor,MassageTable table)
  {
   BusinessData b=Registry.At(table.LotCurrent);if(b==null||!actor.SimDescription.TeenOrAbove)return false;if(OwnerFamily(actor,table)||Registry.Owns(actor,b))return true;
   StaffData e=b.Employee(actor.SimDescription.SimDescriptionId);return e!=null&&e.IsManager;
  }

  // ---------------------------------------------------------------- lifecycle
  internal static void AddInteractions(MassageTable table){table.AddInteraction(MassageOrder.Singleton);}
  internal static void Bind(MassageTable table)
  {
   if(table==null||table.HasBeenDestroyed||!Bootstrap.Ready)return;if(table.Price<0||table.Price>MassageRules.MaxPrice)table.Price=MassageRules.DefaultPrice;
   ulong id=table.ObjectId.Value;if(Alarms.ContainsKey(id))return;
   Alarms[id]=AlarmManager.Global.AddAlarmRepeating(1f,TimeUnit.Minutes,delegate{Tick(table);},MassageRules.AlarmMinutes,TimeUnit.Minutes,"Elanvr OFB massage table",AlarmType.NeverPersisted,null);
  }
  internal static void Release(MassageTable table)
  {
   if(table==null)return;AlarmHandle alarm;ulong id=table.ObjectId.Value;if(Alarms.TryGetValue(id,out alarm)){Alarms.Remove(id);AlarmManager.Global.RemoveAlarm(alarm);}
   MassageSession s=table.Session;table.Session=null;
   if(s!=null){foreach(Sim sim in new Sim[]{s.Massagee,s.Masseuse})if(sim!=null&&!sim.HasBeenDestroyed&&sim.CurrentInteraction is MassageWork)sim.AddExitReason(ExitReason.ObjectStateChanged);}
   Sim attendant=table.Attendant;table.Attendant=null;if(attendant!=null&&!attendant.HasBeenDestroyed&&attendant.CurrentInteraction is MassageAttend)attendant.AddExitReason(ExitReason.ObjectStateChanged);
  }

  // ---------------------------------------------------------------- sessions
  internal static void Interrupt(Sim sim,InteractionInstance keep)
  {
   InteractionInstance busy=sim==null||sim.InteractionQueue==null?null:sim.CurrentInteraction;
   // Terrain.RouteAway clears another Sim's path (often the partner's way to the table): never cut it.
   if(busy==null||busy==keep||busy is MassageWork||busy is MassageAttend||busy is Terrain.RouteAway||!busy.Autonomous)return;
   Bootstrap.Trace("MASSAGE_INTERRUPT; sim="+sim.SimDescription.SimDescriptionId+"; action="+busy.GetType().Name);
   sim.InteractionQueue.CancelInteraction(busy,false);
  }
  internal static bool Start(MassageSession s,InteractionPriorityLevel priority)
  {
   if(s==null||!Free(s.Table)||!Massageable(s.Massagee)||!Giver(s.Masseuse)||s.Massagee==s.Masseuse||s.Massagee.InteractionQueue==null||s.Masseuse.InteractionQueue==null)return false;
   s.Table.Session=s;s.Table.Massagee=s.Massagee;s.Table.Masseuse=s.Masseuse;
   MassageWork lead=new MassageWork.Definition(s).CreateInstance(s.Table,s.Massagee,new InteractionPriority(priority),false,true)as MassageWork;
   if(lead==null||!s.Massagee.InteractionQueue.Add(lead)){s.Release();return false;}
   // Only a player-controlled massagee drops an autonomous action for the massage: an NPC that
   // bought one on its own must still leave when its visit ends (seen in game: a townie whose
   // massage was cut short by going home re-bought it and never left).
   s.Lead=lead;if(s.Massagee.IsSelectable)Interrupt(s.Massagee,lead);Bootstrap.Trace("MASSAGE_ORDER; table="+s.Table.ObjectId+"; mode="+s.Mode+"; kind="+s.Kind+"; massagee="+s.Massagee.SimDescription.SimDescriptionId+"; masseuse="+s.Masseuse.SimDescription.SimDescriptionId+"; charge="+s.Charge);
   return true;
  }
  // CT - Get Massaged: the working masseuse charges the price (or 500 to learn,
  // half to the teacher); business sales are credited to the owner.
  internal static bool Pay(MassageSession s)
  {
   if(s.Charge<=0)return true;Household payer=s.Massagee.Household;BusinessData b=Registry.At(s.Table.LotCurrent);
   Household receiver=s.Teach?null:b==null?null:Registry.Household(b);
   if(payer==null)return false;if(receiver==payer)return true;
   if(payer.FamilyFunds<s.Charge){Bootstrap.Notify(s.Massagee,MassageLemonadeText.Text(MassageLemonadeText.CantAffordMassage,s.Massagee.FullName),true);return false;}
   payer.ModifyFamilyFunds(-s.Charge);
   if(s.Teach){Household teacher=s.Masseuse.Household;if(teacher!=null&&teacher!=payer)teacher.ModifyFamilyFunds(MassageRules.TeacherShare);}
   else if(receiver!=null){receiver.ModifyFamilyFunds(s.Charge);if(!b.PublicCommunity){b.Revenue+=s.Charge;b.Sales++;b.Record(Bootstrap.Now,new LedgerText("Cuenta: {0}",Path(Menu(MassageMode.Give,s.Kind,string.Empty,0))),s.Charge);b.Customer(s.Massagee.SimDescription.SimDescriptionId).Purchases++;}}
   Bootstrap.Trace("MASSAGE_PAID; table="+s.Table.ObjectId+"; amount="+s.Charge+"; teach="+s.Teach);return true;
  }
  internal static string Path(string menu){string[] parts=MassageLemonadeText.Path(menu);string text=parts.Length>0?parts[0]:MassageLemonadeText.Leaf(menu);return text.TrimEnd('.',' ','…');}
  // Social acceptance (Set Result, Tuning - Decision [0,-50]) for Give/Ask: household or non-negative liking.
  internal static bool Accepts(Sim actor,Sim other)
  {
   if(actor.Household!=null&&actor.Household==other.Household)return true;
   Sims3.Gameplay.Socializing.Relationship r=Sims3.Gameplay.Socializing.Relationship.Get(actor,other,false);return r!=null&&r.LTR!=null&&r.LTR.Liking>=0f;
  }

  // ---------------------------------------------------------------- tick: NPC masseuse and customers
  private static void Tick(MassageTable table)
  {
   try{
    if(!Bootstrap.Ready||!Usable(table))return;Lot lot=table.LotCurrent;bool visited=false;
    foreach(Sim sim in lot.GetObjects<Sim>())if(sim!=null&&sim.IsSelectable){visited=true;break;}
    if(visited)table.LastVisited=Bootstrap.Now;
    if(Community(table))Npc(table,visited);else Assigned(table);
    Sim attendant=Attendant(table);if(attendant==null||!Free(table)||RandomUtil.GetInt(0,99)>=MassageRules.CustomerChance)return;
    List<Sim> customers=new List<Sim>();
    foreach(Sim sim in lot.GetObjects<Sim>())if(Massageable(sim)&&sim!=attendant&&!sim.IsSelectable&&!Staff(sim,table)&&!OwnerFamily(sim,table)&&!IsNpc(table,sim)&&Wants(sim)&&sim.Household!=null&&sim.Household.FamilyFunds>=table.Price&&sim.InteractionQueue!=null&&!(sim.CurrentInteraction is MassageWork)&&!(sim.CurrentInteraction is GoToLot)&&sim.InteractionQueue.Count<=1)customers.Add(sim);
    if(customers.Count==0)return;List<MassageKind> kinds=new List<MassageKind>();foreach(MassageKind k in MassageRules.Kinds)if(Gives(table,attendant,k))kinds.Add(k);
    Sim customer=RandomUtil.GetRandomObjectFromList(customers);MassageKind kind=RandomUtil.GetRandomObjectFromList(kinds);
    bool expensive;if(!MassageRules.Buys(table.Price,out expensive)){Bootstrap.Trace("MASSAGE_CUSTOMER_DECLINE; table="+table.ObjectId+"; customer="+customer.SimDescription.SimDescriptionId+"; price="+table.Price+"; tooExpensive="+expensive);return;}
    Start(new MassageSession{Table=table,Massagee=customer,Masseuse=attendant,Kind=kind,Mode=MassageMode.Purchase,Charge=table.Price},InteractionPriorityLevel.Autonomous);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage table tick",ex);}
  }
  internal static bool OnDuty(MassageTable table,Sim sim)
  {
   BusinessData b=Registry.At(table.LotCurrent);if(b==null||sim==null||sim.LotCurrent!=table.LotCurrent)return false;
   if(b.Employee(sim.SimDescription.SimDescriptionId)!=null)return b.Open||b.StaffOnDuty;
   // Be Masseuse - Core (mod): the owner's family keeps working while the lot has a business.
   return OwnerFamily(sim,table)||Registry.Owns(sim,b);
  }
  // EP3 'Do NPC Job' -> Be Masseuse - Core: the assigned employee returns to the table while on duty.
  private static void Assigned(MassageTable table)
  {
   if(table.AssignedMasseuseId==0)return;BusinessData b=Registry.At(table.LotCurrent);if(b==null){table.AssignedMasseuseId=0;return;}
   if(b.Employee(table.AssignedMasseuseId)==null){Sim self=Sim(table.AssignedMasseuseId);if(self==null||!MayWork(self,table))table.AssignedMasseuseId=0;return;}
   Sim sim=Sim(table.AssignedMasseuseId);StaffData e=b.Employee(table.AssignedMasseuseId);
   // 0.38.31: saves from 0.38.30 and older keep the masseuse under "Ventas"; the table is her task.
   if(e.Job==StaffJob.Sales&&!e.Unassigned&&!e.Quit){e.Job=StaffJob.Masseuse;Bootstrap.Trace("STAFF_POST_HEALED; employee="+e.SimId+"; job=Masseuse");}
   if(sim==null||sim.IsSelectable||e.OnBreak||e.SentHome||e.Quit)return;
   if(Attendant(table)!=null||!Free(table)||!OnDuty(table,sim)||sim.InteractionQueue==null||sim.InteractionQueue.HasInteractionOfType(MassageAttend.Singleton)||sim.CurrentInteraction is MassageWork)return;
   // 0.38.31: an order or social from the player runs first (High priority would cancel it).
   if(BusinessUI.Called(sim,typeof(MassageAttend),typeof(MassageWork)))return;
   Attend(table,sim);
  }
  // CT - Create Masseuse: community lots without a business keep one NPC masseuse.
  private static void Npc(MassageTable table,bool visited)
  {
   SimDescription d=table.NpcMasseuseId==0?null:SimDescription.Find(table.NpcMasseuseId);Sim sim=d==null?null:d.CreatedSim;
   if(!visited){
    if(sim!=null&&Bootstrap.Now-table.LastVisited>MassageRules.NpcLeaveMinutes&&table.Session==null&&sim.LotCurrent==table.LotCurrent){Bootstrap.Trace("MASSAGE_NPC_LEAVE; table="+table.ObjectId);sim.Destroy();}
    return;
   }
   if(sim!=null){if(Attendant(table)==null&&table.Session==null&&sim.InteractionQueue!=null&&!sim.InteractionQueue.HasInteractionOfType(MassageAttend.Singleton)&&!(sim.CurrentInteraction is MassageAttend)&&!(sim.CurrentInteraction is MassageWork))Attend(table,sim);return;}
   ulong key=table.ObjectId.Value;if(Creating.ContainsKey(key))return;Creating[key]=true;int generation=Bootstrap.Generation;
   Bootstrap.Defer(delegate{
    try{
     if(generation!=Bootstrap.Generation||!Usable(table)||!Community(table))return;
     SimDescription description=table.NpcMasseuseId==0?null:SimDescription.Find(table.NpcMasseuseId);bool created=false;
     if(description==null){description=Genetics.MakeSim(CASAgeGenderFlags.YoungAdult);if(description==null)return;CommunityStaff.Name(description);Household.CreateNpcHousehold();Household.NpcHousehold.Add(description);description.AgingEnabled=false;table.NpcMasseuseId=description.SimDescriptionId;created=true;}
     Sim npc=StaffArrival.Instantiate(description,table.LotCurrent);if(npc==null||generation!=Bootstrap.Generation)return;
     Uniform(npc);Attend(table,npc);Bootstrap.Trace("MASSAGE_NPC; table="+table.ObjectId+"; sim="+description.SimDescriptionId+"; created="+created+"; local="+LocalKind());
    }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage NPC masseuse",ex);}
    finally{Creating.Remove(key);}
   });
  }
  // The TS2 masseuse NPC wears a spa uniform; TS3 day spa / stylist role workwear.
  private static void Uniform(Sim sim)
  {
   try{
    foreach(ResourceKey key in CommunityStaff.UniformKeys(sim.SimDescription,StaffJob.Stylist)){
     SimOutfit outfit=OutfitUtils.CreateOutfitForSim(sim.SimDescription,key,OutfitCategories.Career,false);if(outfit==null||!outfit.IsValid)continue;
     int index=sim.SimDescription.GetOutfitCount(OutfitCategories.Career);sim.SimDescription.AddOutfit(outfit,OutfitCategories.Career);sim.SwitchToOutfitWithoutSpin(OutfitCategories.Career,index);return;
    }
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Massage NPC uniform",ex);}
  }
  internal static bool Attend(MassageTable table,Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;InteractionInstance attend=MassageAttend.Singleton.CreateInstance(table,sim,new InteractionPriority(InteractionPriorityLevel.High),false,true);
   return attend!=null&&sim.InteractionQueue.Add(attend);
  }
 }
 // Massage Business Mod 'Manager Behavior': the manager never reassigns an employee who works
 // as the masseuse (TS2 job 0x11); here, the table's assigned masseuse or one at the table.
 internal static class ManagerMassage
 {
  // 0.40.10: giving a massage right now (or about to): orders wait for it, as for a salon or checkout service.
  public static bool Serving(ulong id)
  {
   SimDescription d=SimDescription.Find(id);Sim sim=d==null?null:d.CreatedSim;if(sim==null||sim.HasBeenDestroyed||sim.LotCurrent==null)return false;
   foreach(MassageTable t in sim.LotCurrent.GetObjects<MassageTable>()){MassageSession s=t==null||t.HasBeenDestroyed?null:t.Session;if(s!=null&&s.Current&&!s.Done&&s.Masseuse==sim&&(s.Started||Bootstrap.Now-s.Created<60))return true;}
   return false;
  }
  public static bool Working(Sim sim)
  {
   if(sim==null||sim.HasBeenDestroyed||sim.LotCurrent==null)return false;
   if(sim.CurrentInteraction is MassageAttend)return true;MassageWork work=sim.CurrentInteraction as MassageWork;if(work!=null&&!work.IsLead)return true;
   ulong id=sim.SimDescription.SimDescriptionId;foreach(MassageTable t in sim.LotCurrent.GetObjects<MassageTable>())if(t!=null&&!t.HasBeenDestroyed&&t.AssignedMasseuseId==id)return true;
   return false;
  }
 }
}
