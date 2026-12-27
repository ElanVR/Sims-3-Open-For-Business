using System;
using System.Collections.Generic;
using System.Globalization;
#if GAME
using Sims3.SimIFace;
#endif

namespace Elanvr.OpenForBusiness
{
    public enum BusinessKind { Retail, Restaurant, Salon, Venue }
    // 0.38.31 (user: «Opción A»): the lemonade stand and the massage table are tasks of their own, appended so saved values keep their meaning.
    public enum StaffJob { Sales, Cashier, Restock, Clean, Craft, Chef, Stylist, Manager, Waiter, Host, Lemonade, Masseuse, Bartender, Barista, DJ }
    // 0.38.31: employees the owner is walking up to with an order (EmployeeOrder.Run). Their posts must not take
    // them back meanwhile, and their duty interactions let the owner's order through.
    public static class StaffOrders
    {
        public static readonly List<ulong> Pending=new List<ulong>();
        public static bool Contains(ulong id){return id!=0&&Pending.Contains(id);}
    }
    public enum BadgeKind { Sales, Cashier, Restock, Cosmetology, Flowers, Toys, Robotics }
    public enum PerkTrack { Cash, Connections, Perception, Motivation, Wholesale }
    public enum VisitPhase { Arriving, Browsing, WaitingForCheckout, Served, Leaving }

#if GAME
    [Persistable]
#endif
    public sealed class TalentData
    {
        public ulong SimId;
        public float[] Experience = new float[7];
        public int BadgeSchema;
        public bool RecruitmentBadgesInitialized;
        public double[] BadgeTicks = new double[7];
        public int[] Perks = new int[5];
        public int PerkPoints;
        public List<PerkStudyData> PerkStudies=new List<PerkStudyData>();
        public int InfluencePoints;
        public double BadgeBoostUntil;
        public double MoodBoostUntil;
        public bool ReputationSeeded;
        public bool FirstBusinessRemembered;
        public List<ulong> KnownRelationships=new List<ulong>();
        // TS2 massage tokens (Acupressure/Deep Tissue/Hot Stone learned): bit 1<<MassageKind.
        public int MassageKnown;
        // Last massage received (Massage Business Mod motive 0, adapted 6/12/2026 as a 24-hour pause).
        public double LastMassage;
        public void EnsureBadges()
        {
            if(Experience==null)Experience=new float[7];
            if(Experience.Length!=7){float[] copy=new float[7];Array.Copy(Experience,copy,Math.Min(7,Experience.Length));Experience=copy;}
            if(BadgeTicks==null||BadgeTicks.Length!=7)BadgeTicks=new double[7];
            for(int n=0;n<7;n++){
                if(BadgeSchema==0)Experience[n]=BadgeRules.FromLegacy(Experience[n]);
                Experience[n]=BadgeRules.ValidPoints(Experience[n]);
                if(double.IsNaN(BadgeTicks[n])||double.IsInfinity(BadgeTicks[n])||BadgeTicks[n]<0)BadgeTicks[n]=0;
            }
            BadgeSchema=1;
        }
        public int BaseBadge(BadgeKind kind) { EnsureBadges();return BusinessRules.BadgeLevel(Experience[(int)kind]); }
        public int EffectiveBadge(BadgeKind kind,double now) { return Math.Min(3,BaseBadge(kind)+(BadgeBoostUntil>now?1:0)); }
        public int Badge(BadgeKind kind) {
#if GAME
            return EffectiveBadge(kind,Bootstrap.Now);
#else
            return BaseBadge(kind);
#endif
        }
        public bool CanManage { get { int total=0; for(int i=0;i<7;i++) total+=Badge((BadgeKind)i); return total>=5; } }
        public void Gain(BadgeKind kind,float minutes,int skill)
        {
            Practice(kind,minutes*30.0,100,skill);
        }
        public int AddPoints(BadgeKind kind,int points)
        {
            EnsureBadges();if(points<=0)return 0;int n=(int)kind;float before=Experience[n];
            Experience[n]=Math.Min(1000,before+points);return (int)(Experience[n]-before);
        }
        public int Practice(BadgeKind kind,double ticks,int rate,int skill)
        {
            EnsureBadges();if(ticks<=0||double.IsNaN(ticks)||double.IsInfinity(ticks))return 0;
            int n=(int)kind,added=0;double remaining=ticks;
            while(Experience[n]<1000&&remaining>0){
                int cost=BadgeRules.TickCost(BaseBadge(kind),rate,skill);
                double needed=Math.Max(0,cost-BadgeTicks[n]);
                if(remaining<needed){BadgeTicks[n]+=remaining;break;}
                remaining-=needed;BadgeTicks[n]=0;added+=AddPoints(kind,1);
            }
            if(Experience[n]>=1000)BadgeTicks[n]=0;return added;
        }
        public bool Spend(PerkTrack track)
        {
            int n=(int)track;
            if(n<0||n>=5||Perks==null||Perks.Length!=5||PerkPoints<=0 || Perks[n]>=5) return false;
            PerkPoints--; Perks[n]++; return true;
        }
    }
#if GAME
    [Persistable]
#endif
    public sealed class PerkStudyData
    {
        public ulong Teacher;public PerkTrack Track;public int Level,CompletedExchanges;
    }
    public static class PerkStudyRules
    {
        public const int ExchangesPerLevel=100;
        public static bool Teachable(PerkTrack track){return track>=PerkTrack.Connections&&track<=PerkTrack.Wholesale;}
        public static bool CanLearn(TalentData teacher,TalentData learner,PerkTrack track)
        {int n=(int)track;return Teachable(track)&&teacher!=null&&learner!=null&&teacher!=learner&&teacher.SimId!=learner.SimId&&teacher.SimId!=0&&learner.SimId!=0&&teacher.Perks!=null&&learner.Perks!=null&&teacher.Perks.Length==5&&learner.Perks.Length==5&&learner.Perks[n]>=0&&learner.Perks[n]<5&&teacher.Perks[n]>learner.Perks[n];}
        public static PerkStudyData Find(TalentData learner,ulong teacher,PerkTrack track,bool create)
        {
            if(learner==null||learner.Perks==null||learner.Perks.Length!=5||!Teachable(track))return null;if(learner.PerkStudies==null){if(!create)return null;learner.PerkStudies=new List<PerkStudyData>();}
            int rank=learner.Perks[(int)track];foreach(PerkStudyData study in learner.PerkStudies)if(study!=null&&study.Teacher==teacher&&study.Track==track){if(study.Level!=rank){if(!create)return null;study.Level=rank;study.CompletedExchanges=0;}if(create)study.CompletedExchanges=Math.Max(0,Math.Min(ExchangesPerLevel-1,study.CompletedExchanges));return study;}
            if(!create)return null;PerkStudyData next=new PerkStudyData{Teacher=teacher,Track=track,Level=rank};learner.PerkStudies.Add(next);return next;
        }
        public static bool Complete(TalentData teacher,TalentData learner,PerkTrack track,int expectedLevel)
        {
            if(!CanLearn(teacher,learner,track)||learner.Perks[(int)track]!=expectedLevel)return false;
            PerkStudyData study=Find(learner,teacher.SimId,track,true);study.CompletedExchanges++;
            if(study.CompletedExchanges<ExchangesPerLevel)return false;
            learner.Perks[(int)track]++;learner.PerkStudies.RemoveAll(delegate(PerkStudyData p){return p!=null&&p.Track==track;});return true;
        }
    }
#if GAME
    [Persistable]
#endif
    public sealed class HiringPoolData
    {
        public int World;
        public ulong HouseholdId;
        public long Day;
        public List<ulong> Candidates=new List<ulong>();
    }
#if GAME
    [Persistable]
#endif
    public sealed class CustomerData
    {
        public ulong SimId;
        public int Loyalty, Purchases, Visits;
        public double LastVisitMinutes, LastNetwork=-1440;
        public double LoyaltyLockUntil;
        // 0.40.10: TS2 "Be Seated Lockout", until when this customer does not ask for a table again.
        public double DiningLockUntil;
        public List<CustomerProduct> OwnedProducts=new List<CustomerProduct>();
        public List<ulong> ConsideredProducts=new List<ulong>();
        public int Stars { get { return BusinessRules.LoyaltyStars(Loyalty); } }
        public delegate void LoyaltyChange(ulong id,int before,int after);
        public static event LoyaltyChange LoyaltyChanged;
        public void Change(int delta) { int before=Loyalty;Loyalty=(int)Math.Max(-1000,Math.Min(1000,(long)Loyalty+delta));
#if GAME
            LoyaltyLockUntil=Bootstrap.Now+60; // global 04CF: relationship variable 0, NOT variable 1
#endif
            // UI observers cannot roll back or interrupt a committed transaction.
            LoyaltyChange changed=LoyaltyChanged;
            if(before!=Loyalty&&changed!=null)foreach(LoyaltyChange observer in changed.GetInvocationList())try{observer(SimId,before,Loyalty);}catch{}
        }
        public void ChangeAt(int delta,double now){Change(delta);LoyaltyLockUntil=now+60;}
    }
#if GAME
    [Persistable]
#endif
    public sealed class CustomerProduct
    {public ulong Key;public string Category;public int Value,Count;}
#if GAME
    [Persistable]
#endif
    public sealed class StaffData
    {
        public ulong SimId;
        public StaffJob Job;
        public bool Manager, ManagerMindStore;
        public int ManagerSchema;
        public bool IsManager { get { return Manager || Job==StaffJob.Manager; } }
        // Legacy releases stored the rank in the task and lost its old value.
        public void EnsureManagerRank()
        {
            if(ManagerSchema>0)return;
            if(Job==StaffJob.Manager){Manager=true;ManagerMindStore=true;Job=StaffJob.Sales;}
            ManagerSchema=1;
        }
        public bool PublicSkillsPrepared,PublicUniformAssigned;public int PublicUniformJob;
        public ulong PreferredRegisterId;
        // 0.40.10: the bar, barista bar or DJ booth of a bartender, barista or DJ (native objects hold no mod data).
        public ulong VenuePostId;
        public int HourlyWage=15, Satisfaction=80;
        public double UnpaidWages, WorkedMinutes, BreakUntil;
        public double ShiftWorkedMinutes, LastSentHomeMinutes;
        public double WorkPressureUntil, NextConditionsReview;public bool PaymentShortfall;
        // 0.38.39: convinced to stay after a dream-job offer; until then the offer is taken back silently.
        public double DreamLoyalUntil;
        // 0.40.10: one roll per day of an employee unhappy with the wage and the owner (TS2 7F028F29:1058).
        public int ContentDay;public bool StaysHome;
        // 0.40.10: called to work from another lot; the motives are set when the shift starts here.
        public bool Arriving;
        public ulong BusinessUniformId, UniformOutfitInstance;public uint UniformOutfitType,UniformOutfitGroup;
        public int RestDurationMinutes;
        public bool RestRecorded;
        public bool OnBreak, Quit, SentHome, AutomaticNeedBreak, Unassigned;
        public bool HasUniform, UniformApplied;
        public int UniformCategory, UniformIndex, OriginalOutfitCategory, OriginalOutfitIndex;
        public void Accrue(double minutes)
        { if(!Quit && minutes>0 && !double.IsNaN(minutes) && !double.IsInfinity(minutes)) { WorkedMinutes+=minutes;ShiftWorkedMinutes+=minutes; UnpaidWages+=HourlyWage*minutes/60.0; } }
    }
#if GAME
    [Persistable]
#endif
    public sealed class BusinessUniformData
    {
        public ulong Id;public string Name;public uint AgeGenderSpecies;
#if GAME
        public List<ClothingGarment> Parts=new List<ClothingGarment>();
#endif
    }
#if GAME
    [Persistable]
#endif
    public sealed class LedgerEntry
    {
        public double Minutes;
        public string Description;
        // Optional fields keep old saves readable. Description remains invariant
        // for cash-session sentinels and diagnostics; only display is localized.
        public string Template;
        public string[] Arguments;
        public int Amount;
        public LedgerEntry() { }
        public LedgerEntry(double time,string text,int amount) { Minutes=time; Description=text; Amount=amount; }
        public string DisplayDescription
        { get { return Template==null?OFBLocalization.Text(Description):OFBLocalization.Text(Template,Arguments); } }
    }
    // Transient value: capture only text before recording, never Sim/object refs.
    // The persistent entry receives copies of the source and string arguments.
    public sealed class LedgerText
    {
        public readonly string Template;
        private readonly string[] mArguments;
        public LedgerText(string template,params object[] arguments)
        {
            Template=template??string.Empty;
            int count=arguments==null?0:arguments.Length;mArguments=new string[count];
            for(int n=0;n<count;n++)mArguments[n]=arguments[n]==null?string.Empty:Convert.ToString(arguments[n],CultureInfo.InvariantCulture);
        }
        public string[] Arguments { get { return (string[])mArguments.Clone(); } }
        public string RawDescription
        {
            get { if(mArguments.Length==0)return Template;
                try{return string.Format(CultureInfo.InvariantCulture,Template,mArguments);}
                catch(FormatException){return Template;} }
        }
    }
#if GAME
    [Persistable]
#endif
    public sealed class CashFlowSession
    {
        public double Started;public long Total;
        public CashFlowSession(){}public CashFlowSession(double started,long total){Started=started;Total=total;}
    }
#if GAME
    [Persistable]
#endif
    public sealed class BusinessDayHours
    {
        // One weekday of the opening schedule, minutes after midnight; Open==Close means 24 hours.
        public bool Closed;public int Open=540, Close=1080;
        public BusinessDayHours(){}public BusinessDayHours(bool closed,int open,int close){Closed=closed;Open=open;Close=close;}
    }
#if GAME
    [Persistable]
#endif
    public sealed class BusinessData
    {
        public int Schema=1, World;
        public ulong LotId, OwnerHouseholdId, OwnerSimId;
        public string Name="Mi negocio";
        public BusinessKind Kind;
        public int MixedServicesVersion;
        public bool AdmissionEnabled;
        public int AdmissionPriceMode;public bool TicketAdmissionEnabled;public int AdmissionBaseRate=10;public List<ulong> AdmissionFreeList=new List<ulong>();public List<ulong> AdmissionRefusals=new List<ulong>();
        public bool StaffOnDuty;
        public bool PublicClothing;public bool PublicRetail;
        public bool PublicRestaurant;
        public bool PublicSalon;
        public bool PublicCommunity { get { return PublicClothing||PublicRestaurant||PublicSalon||PublicRetail; } }
        public bool Open, RemoteManagement, AutoRestock, FirstSaleAwarded;
        public int ManagementSchema;
        public double LastManagerScan=-1, LastManagerCheck=-1, LastManagerOwnerVisit=-1;
        public long LastManagerReportProfit;
        public int PricePercent=100, AdmissionHourly=10, ServicePrice=50, HighestRank;
        public int OpenHour=9, CloseHour=18;
        public bool AutomaticHours;
        public List<BusinessDayHours> WeekSchedule;public long ScheduleWindow, ScheduleStaffWindow;public bool ScheduleDismiss;
        public long Revenue, StockExpenses, WageExpenses;
        public int Sales, ReviewScore;
        public bool BestOfTheBest;
        public bool AwardDelivered;
        // 0.38.41 TS2 First Simoleon Award (FirstSimoleonReward): delivered once to the owner's inventory.
        public bool FirstSimoleonDelivered;
#if GAME
        public Sims3.Gameplay.Abstracts.GameObject AwardObject;
        public Sims3.Gameplay.Abstracts.GameObject FirstSimoleonObject;
#endif
        public bool ReviewIssuedThisSession; // before 0.40.10; kept for older saves
        // 0.40.10: day (plus one) of the last critic roll, critic due with the next arrival, minutes until that arrival.
        public int CriticDay;public bool CriticPending;public int RecruitDelay;
        public double LastTick, LastRecruit, LastReview, LastMotivation;
        public double LastLoyaltyPoll=-1;
        public double SessionStarted;
        public int CashHistoryVersion;public bool CashHome;public double CashStarted=-1;public long CashTotal;
        public List<CashFlowSession> CashSessions=new List<CashFlowSession>();
        public List<CustomerData> Customers=new List<CustomerData>();
        public List<StaffData> Employees=new List<StaffData>();
        public ulong UniformSerial;public List<BusinessUniformData> Uniforms=new List<BusinessUniformData>();
        public List<LedgerEntry> Ledger=new List<LedgerEntry>();
        public List<string> Menu=new List<string>();
        public int RestaurantSettingsVersion,RestaurantPricePercent=100;
        public long NextRestaurantPartyId=1;
        public List<uint> RestaurantMenuGuids=new List<uint>();
#if GAME
        public List<RestaurantDebt> RestaurantDebts=new List<RestaurantDebt>();
#endif
        public int TotalStars { get { int stars=0; foreach(CustomerData c in Customers) stars+=c.Stars; return stars; } }
        public int Rank { get { return BusinessRules.Rank(TotalStars); } }
        public long Profit { get { return Revenue-StockExpenses-WageExpenses; } }
        public CustomerData Customer(ulong id)
        { foreach(CustomerData c in Customers) if(c.SimId==id) return c; CustomerData added=new CustomerData(); added.SimId=id; Customers.Add(added); return added; }
        public StaffData Employee(ulong id)
        { foreach(StaffData s in Employees) if(s.SimId==id && !s.Quit) return s; return null; }
        public void Record(double time,string text,int value)
        {
#if GAME
          Bootstrap.Trace("BUSINESS_LEDGER; world="+World+"; lot="+LotId+"; description="+text+"; amount="+value+"; revenue="+Revenue+"; stockExpenses="+StockExpenses+"; wages="+WageExpenses);
#endif
          if(CashHistoryVersion>0)RecordCash(time,text,value);Ledger.Add(new LedgerEntry(time,text,value)); while(Ledger.Count>120) Ledger.RemoveAt(0); }
        public void Record(double time,LedgerText text,int value)
        {
            if(text==null){Record(time,(string)null,value);return;}
            Record(time,text.RawDescription,value);
            LedgerEntry entry=Ledger[Ledger.Count-1];entry.Template=text.Template;entry.Arguments=text.Arguments;
        }
        // Separate cash history survives the bounded diagnostic ledger and save/load.
        // Home sessions are calendar days; community sessions begin on opening.
        public void EnsureCashHistory(double now,bool home)
        {
            if(CashSessions==null)CashSessions=new List<CashFlowSession>();
            if(CashHistoryVersion==0){CashHome=home;CashStarted=-1;CashTotal=0;CashSessions.Clear();
                foreach(LedgerEntry entry in Ledger)if(entry.Minutes<=now)RecordCash(entry.Minutes,entry.Description,entry.Amount);
                CashHistoryVersion=1;
            }
            if(CashHome)AdvanceCashDay(now);
        }
        private void PushCashSession(double started)
        {if(CashStarted>=0){CashSessions.Add(new CashFlowSession(CashStarted,CashTotal));while(CashSessions.Count>5)CashSessions.RemoveAt(0);}CashStarted=started;CashTotal=0;}
        private void AdvanceCashDay(double now)
        {
            double day=Math.Floor(now/1440)*1440;
            if(CashStarted<0){CashStarted=day;return;}
            if(day<=CashStarted)return;
            if(day-CashStarted>6*1440){CashSessions.Clear();CashStarted=day-5*1440;CashTotal=0;}
            while(CashStarted<day)PushCashSession(CashStarted+1440);
        }
        private void RecordCash(double time,string text,int amount)
        {
            if(CashHome)AdvanceCashDay(time);
            else if(CashStarted<0)CashStarted=time;
            else if(text=="Apertura"&&time>CashStarted)PushCashSession(time);
            CashTotal+=amount;
        }
        public long[] CashBars()
        {long[] bars=new long[6];int count=Math.Min(5,CashSessions.Count);for(int n=0;n<count;n++)bars[5-count+n]=CashSessions[CashSessions.Count-count+n].Total;bars[5]=CashTotal;return bars;}
        public void AwardRank(TalentData owner)
        { int rank=Rank; if(rank<=HighestRank)return; int before=HighestRank; owner.PerkPoints+=rank-HighestRank; HighestRank=rank;
#if GAME
          if(before<10&&rank>=10)BusinessMemories.TopRank(this);
#endif
        }
    }

    // These small arrays are tuning numbers, not copied SimAntics bytecode.
    // Original global BCON0143/0156 and social BCON1003. TS3 wishes are the
    // explicitly approved substitute for TS2 wants, with a separate currency.
    public static class OriginalPerkRules
    {
        public static readonly int[] FriendThresholds={0,1,3,6,12};
        public static int InfluenceCapacity(int friends,int motivation)
        {int count=Math.Max(0,friends)+(motivation>=1?3:0),level=1;for(int n=1;n<5;n++)if(count>=FriendThresholds[n])level=n+1;return level*2000;}
        public static int WishInfluence(double reward,int motivation)
        {if(double.IsNaN(reward)||double.IsInfinity(reward)||reward<=0)return 0;return (int)Math.Min(10000,Math.Max(1,Math.Floor(reward/5))*(motivation>=4?2:1));}
        public static int Reputation(int connections){return connections<1?0:connections<2?5:10;}
        public static int NetworkBonus(int connections){return connections>=5?15:connections>=3?5:0;}
        public static double ScopeScore(double shopping,double loyalty,double mood){return -shopping+loyalty+mood;}
        public static int MoodBand(double mood){return mood<-50?0:mood<-15?1:mood<15?2:mood<50?3:4;}
        public const int BoostMinutes=180,MoodBoost=50,RallyCycles=3,RallyRange=5;
        public static readonly int[] PerkUpCosts={0,25,0,0,25,0};
        public static readonly int[] SpeechCosts={0,35,0,0,20,0};
        // 0.40.10 (user, TS2 difference 48): BCON 1000 and 1004 of 7F182A83, 7F629EAA, 7F182A34 and 7FCECBBD.
        // The first pair is a contact or a lesson; the second, cheering up or a motivational speech.
        public static int TalkRelationship(bool encouraging,bool accepted){return encouraging?(accepted?3:-5):(accepted?5:-7);}
        public static int NetworkSocial(bool accepted){return accepted?20:-10;}
        public static int LessonSocial(bool accepted){return accepted?15:0;}
        public static readonly int[] ManipulationCosts={35,35,35,35,35,35};
    }
    // EP3 global BCON 0x157: loyalty bounds and rank thresholds;
    // 0x159: wholesale percentages; 0x15F: wage multipliers.
    public static class BusinessRules
    {
        public static string[][] PerkNames {get{return new string[][]{new string[]{OFBLocalization.Text("Premio LeTourneau"),OFBLocalization.Text("Descuento al apreciado cliente"),OFBLocalization.Text("Premio de la C\u00e1mara de Comercio"),OFBLocalization.Text("Premio de la Asociaci\u00f3n de Propietarios"),OFBLocalization.Text("Beca Will Wright")},new string[]{OFBLocalization.Text("Reputaci\u00f3n notable"),OFBLocalization.Text("Reputaci\u00f3n excelente"),OFBLocalization.Text("Red social"),OFBLocalization.Text("Memoria num\u00e9rica"),OFBLocalization.Text("Red supersocial")},new string[]{OFBLocalization.Text("Evaluar humor"),OFBLocalization.Text("Evaluar deseo"),OFBLocalization.Text("Buscar objetivo"),OFBLocalization.Text("Personalidad convincente"),OFBLocalization.Text("Manipulaci\u00f3n")},new string[]{OFBLocalization.Text("Simplemente influyente"),OFBLocalization.Text("Animar"),OFBLocalization.Text("Discurso motivacional"),OFBLocalization.Text("Influencia ilimitada"),OFBLocalization.Text("\u00a1Somos una pi\u00f1a!")},new string[]{OFBLocalization.Text("Descuento al por mayor"),OFBLocalization.Text("Asociaci\u00f3n de proveedores"),OFBLocalization.Text("Al por mayor 3"),OFBLocalization.Text("Negociador serio"),OFBLocalization.Text("Tibur\u00f3n de tiburones")}};}}
        public static string[][] PerkDescriptions {get{return new string[][]{new string[]{OFBLocalization.Text("\u00a1Buen trabajo! \u00a1Por recomendaci\u00f3n de algunos de tus clientes, has ganado el premio LeTourneau, concedido a los empresarios noveles!"),OFBLocalization.Text("\u00a1Bien hecho! \u00a1La creciente fama de tu comercio te ha reportado esta bonificaci\u00f3n por parte de tus proveedores!"),OFBLocalization.Text("\u00a1Bestial! \u00a1Tu astucia empresarial te ha hecho ganar este premio en efectivo de la C\u00e1mara Local de Comercio!"),OFBLocalization.Text("\u00a1Felicidades! Tu reputaci\u00f3n como magnate se est\u00e1 extendiendo y, gracias a ella, \u00a1has ganado este premio en met\u00e1lico de la Asociaci\u00f3n Sim de Empresarios!"),OFBLocalization.Text("\u00a1Sobresaliente! La popularidad de tu negocio se ha disparado hasta hacerte ganar esta subvenci\u00f3n de la Fundaci\u00f3n Will Wright por el Progreso Econ\u00f3mico.")},new string[]{OFBLocalization.Text("La gente comienza a saber qui\u00e9n eres... \u00a1y les gusta lo que oyen! Ahora disfrutar\u00e1s de una ventaja inicial en todas tus nuevas relaciones."),OFBLocalization.Text("\u00a1Se est\u00e1 corriendo la voz sobre la continua mejora de tus dotes empresariales! \u00a1Ahora disfrutar\u00e1s de una mayor ventaja inicial en todas tus nuevas relaciones!"),OFBLocalization.Text("\u00a1Te has dado cuenta de lo importante que es conocer a la gente que otros conocen! Ahora puedes usar la interacci\u00f3n \"Hablar...Red social\" para conocer instant\u00e1neamente a todos los conocidos de otro Sim... \u00a1Y, adem\u00e1s, con una bonificaci\u00f3n inicial en esas relaciones!"),OFBLocalization.Text("Pasar tanto tiempo complaciendo a los clientes te ha proporcionado una memoria incre\u00edble. Ahora puedes llamar por tel\u00e9fono a cualquier ciudadano, \u00a1tanto si lo conoces como si no!"),OFBLocalization.Text("\u00a1Tus dotes sociales han llegado a ser fabulosas! Ahora puedes usar la interacci\u00f3n \"Hablar...Red supersocial\" para conocer instant\u00e1neamente a todos los conocidos de otro Sim... \u00a1Y, adem\u00e1s, con una superbonificaci\u00f3n inicial en esas relaciones!")},new string[]{OFBLocalization.Text("Tienes una idea bastante aproximada del aspecto que tiene un cliente feliz. Ahora podr\u00e1s utilizar \"Evaluar.../Humor\" para evaluar lo contento o malhumorado que est\u00e1 otro Sim, \u00a1lo que te convertir\u00e1 a ti en un Sim feliz!"),OFBLocalization.Text("Has descubierto que algunos Sims desean en secreto poseer algo nuevo. \u00bfUn sill\u00f3n de cuero? \u00bfUn coche por control remoto? Tu Sim conoce la forma de interpretar las se\u00f1ales que delatan a los clientes, y utilizar \"Evaluar... Deseo\" para averiguar qu\u00e9 es lo que desean exactamente."),OFBLocalization.Text("Te has dado cuenta de que venderle algo a un gru\u00f1\u00f3n que odia tu tienda puede resultar complicado. Ahora, si activas \"Buscar objetivo\" sobre ti mismo, \u00a1detectar\u00e1s qui\u00e9n es el mejor candidato para comprarte algo!"),OFBLocalization.Text("Ya has visto muchas ventas y conoces los secretos que hacen que la gente se lleve la mano al bolsillo. \u00a1Ahora disfrutar\u00e1s de una mejora en la eficacia de tus interacciones de ventas sobre los clientes!"),OFBLocalization.Text("\u00a1Hurra! \u00a1Has alcanzado un nivel de dominio de las ventas que casi parece cosa de brujas! Ahora puedes utilizar la interacci\u00f3n \"Ventas... Manipular\" para que tus clientes compren como si les fuese la vida en ello.")},new string[]{OFBLocalization.Text("Mientras que la mayor\u00eda de la gente necesita un cargamento de amigos para ser realmente influyente, \u00a1a ti te basta con ser como eres! Con este extra, tu capacidad para influir recibir\u00e1 un empujoncito."),OFBLocalization.Text("Has comprendido que los bienes y servicios no se venden sin una sonrisa. \u00bfMal humor? \u00a1No pasa nada! Has aprendido a pintarle una sonrisa en la cara a todo el mundo usando la interacci\u00f3n \"Hablar...Animar\"."),OFBLocalization.Text("\u00a1Eres capaz de hacer que la gente d\u00e9 lo mejor de s\u00ed misma tan s\u00f3lo con un discurso enardecedor! \"Hablar.../Discurso motivacional\" dotar\u00e1 a otros Sims del potencial necesario para aumentar su talento durante un intervalo de tiempo. \"\u00a1Gente, hag\u00e1moslo!\""),OFBLocalization.Text("\u00a1Tu capacidad para acumular influencia es asombrosa! Llevas el liderazgo en la sangre: cuando consigas influencia por realizar deseos, obtendr\u00e1s m\u00e1s que nunca. \u00a1Empieza a dar \u00f3rdenes a tus subordinados!"),OFBLocalization.Text("Cuando se trata de mentalizar a la gente, \u00a1nadie te gana! Ahora, cuando actives \"\u00a1Somos una pi\u00f1a!\" sobre ti mismo, despertar\u00e1s el entusiasmo de quienes te observen, sacrificando tus propias necesidades para aumentar las suyas. Utiliza esta poderosa habilidad con precauci\u00f3n.")},new string[]{OFBLocalization.Text("\u00a1Ta-ch\u00e1n! \u00a1Tu creciente fama como propietario de un negocio ha llevado a tus proveedores a ofrecerte un descuento en futuras compras!"),OFBLocalization.Text("\u00a1A tus proveedores les encanta presumir de que eres cliente suyo! Disfruta de este descuento adicional sobre el coste de tus compras al por mayor."),OFBLocalization.Text("\u00a1La popularidad de tu negocio est\u00e1 en alza, lo que te da ventaja en el trato con los mayoristas! \u00a1Ahora puedes comprar a precios mucho m\u00e1s reducidos!"),OFBLocalization.Text("\u00a1Vivan los beneficios! \u00a1Gracias a tu talento comercial, eres capaz de negociar costes de compra al por mayor todav\u00eda menores!"),OFBLocalization.Text("Eres el tibur\u00f3n de los tiburones. \u00a1Tu talento para cerrar los mejores tratos con mayoristas es legendario!")}};}}
        public static bool TeachBadge(TalentData teacher,TalentData student,BadgeKind badge,float minutes)
        {if(teacher==null||student==null||teacher==student||minutes<=0||float.IsNaN(minutes)||float.IsInfinity(minutes))return false;teacher.EnsureBadges();student.EnsureBadges();int n=(int)badge;if(teacher.Experience[n]<=student.Experience[n])return false;student.Practice(badge,minutes*30,200,0);student.Experience[n]=Math.Min(teacher.Experience[n],student.Experience[n]);return true;}
        public static readonly int[] LoyaltyThresholds={100,250,450,700,950};
        public static readonly int[] RankThresholds={0,3,7,12,20,30,45,60,75,100,125};
        public static readonly int[] WholesaleDiscount={10,12,15,19,24,30};
        public static readonly int[] CustomerCaps={3,3,4,4,5,6,7,7,8,9,10};
        public static readonly int[] CashRewards={1000,2500,10000,20000,50000};
        public static int LoyaltyStars(int value)
        { int stars=0; foreach(int threshold in LoyaltyThresholds) if(Math.Abs((long)value)>=threshold) stars++; return value<0?-stars:stars; }
        public static int Rank(int stars)
        { if(stars<0) { int[] losses={5,12,20,30,50}; int rank=0;foreach(int n in losses)if(-(long)stars>=n)rank--;return rank; }
          int result=0; for(int n=1;n<RankThresholds.Length;n++) if(stars>=RankThresholds[n])result=n; return result; }
        // EP3 global 04CC: integer points / 333; badge tracker caps at 1000.
        public static int BadgeLevel(float points) { return Math.Max(0,Math.Min(3,(int)(BadgeRules.ValidPoints(points)/333))); }
        public static int Price(int value,int percent)
        { return (int)Math.Max(1,Math.Min(1000000,Math.Round((double)Math.Max(1,value)*Math.Max(25,Math.Min(500,percent))/100))); }
        public static int RestockCost(int value,int wholesaleLevel)
        { int level=Math.Max(0,Math.Min(5,wholesaleLevel)); return (int)Math.Max(1,Math.Min(1000000,Math.Ceiling(Math.Max(1,value)*(100.0-WholesaleDiscount[level])/100))); }
        public static int FairWage(int skillLevels,TalentData talents)
        { int points=0;for(int n=0;n<7;n++) points+=talents.Badge((BadgeKind)n); return Math.Max(15,15+Math.Min(100,Math.Max(0,skillLevels))+points*5); }
        public static double PurchaseChance(int percent,int stars,int salesBadge,int perception,int connections,int review)
        { return Math.Max(0.03,Math.Min(0.98,0.72+(100-percent)*0.003+stars*0.035+salesBadge*0.04+perception*0.02+connections*0.01+review*0.002)); }
        public static double TickElapsed(double now,double previous)
        { return now<previous?0:Math.Min(5,Math.Max(0,now-previous)); }
        public static bool IsOpenAt(int hour,int open,int close)
        { return open==close?true:open<close?hour>=open&&hour<close:hour>=open||hour<close; }
        public static int WageDue(double accrued) { if(double.IsNaN(accrued)||accrued<=0)return 0;return (int)Math.Max(0,Math.Min(1000000,Math.Floor(accrued+0.0000001))); }
        public static int ClampWage(int value) { return Math.Max(1,Math.Min(1000,value)); }
    }
    public static class BusinessScheduleRules
    {
        // Weekly opening schedule. Index 0 is Sunday, as SimClock.IntToDay counts days.
        // A window belongs to the day it starts on and may run past midnight. Window ids are
        // absolute start minute + 1, so 0 always means "no window".
        public const int Day=1440, Step=30, StaffLead=30;
        public const int OpenNow=1, CallNow=2, CloseNow=4;
        public static int Clamp(int minute){int m=Math.Max(0,Math.Min(Day-Step,minute));return m-m%Step;}
        public static List<BusinessDayHours> Week(BusinessData b)
        {
            List<BusinessDayHours> week=new List<BusinessDayHours>();bool stored=b!=null&&b.WeekSchedule!=null&&b.WeekSchedule.Count==7;
            int open=Clamp((b==null?9:Math.Max(0,Math.Min(23,b.OpenHour)))*60),close=Clamp((b==null?18:Math.Max(0,Math.Min(23,b.CloseHour)))*60);
            // 0.38.36: a community business with no hours of its own is open 24 hours every day (open == close).
            if(!stored&&b!=null&&b.PublicCommunity){open=0;close=0;}
            for(int day=0;day<7;day++){BusinessDayHours h=stored?b.WeekSchedule[day]:null;week.Add(h!=null?new BusinessDayHours(h.Closed,Clamp(h.Open),Clamp(h.Close)):new BusinessDayHours(false,open,close));}
            return week;
        }
        public static void Store(BusinessData b,List<BusinessDayHours> week)
        {
            if(b==null||week==null||week.Count!=7)return;List<BusinessDayHours> copy=new List<BusinessDayHours>();
            foreach(BusinessDayHours h in week)copy.Add(h==null?new BusinessDayHours(true,540,1080):new BusinessDayHours(h.Closed,Clamp(h.Open),Clamp(h.Close)));
            b.WeekSchedule=copy;foreach(BusinessDayHours h in copy)if(!h.Closed){b.OpenHour=h.Open/60;b.CloseHour=h.Close/60;break;}
        }
        public static void SetAllHours(BusinessData b,int openHour,int closeHour)
        {
            if(b==null)return;List<BusinessDayHours> week=Week(b);foreach(BusinessDayHours h in week){if(openHour>=0)h.Open=Clamp(openHour*60);if(closeHour>=0)h.Close=Clamp(closeHour*60);}
            if(openHour>=0)b.OpenHour=Math.Min(23,openHour);if(closeHour>=0)b.CloseHour=Math.Min(23,closeHour);if(b.WeekSchedule!=null)Store(b,week);
        }
        public static int Length(BusinessDayHours h){if(h==null||h.Closed)return 0;return h.Open==h.Close?Day:((h.Close-h.Open)%Day+Day)%Day;}
        public static int WeeklyMinutes(List<BusinessDayHours> week){int total=0;if(week!=null)foreach(BusinessDayHours h in week)total+=Length(h);return total;}
        public static int OpenDays(List<BusinessDayHours> week){int days=0;if(week!=null)foreach(BusinessDayHours h in week)if(!h.Closed)days++;return days;}
        public static long Active(BusinessData b,double now)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||now<0)return 0;List<BusinessDayHours> week=Week(b);long minute=(long)Math.Floor(now),day=minute/Day;
            for(long d=day;d>=Math.Max(0,day-1);d--){BusinessDayHours h=week[(int)(d%7)];int length=Length(h);if(length==0)continue;long start=d*Day+h.Open;if(minute>=start&&minute<start+length)return start+1;}
            return 0;
        }
        public static long Upcoming(BusinessData b,double now,int lead)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||now<0)return 0;List<BusinessDayHours> week=Week(b);long minute=(long)Math.Floor(now),day=minute/Day;
            for(long d=day;d<=day+1;d++){BusinessDayHours h=week[(int)(d%7)];if(Length(h)==0)continue;long start=d*Day+h.Open;if(start>minute&&start-minute<=lead)return start+1;}
            return 0;
        }
        // Edge-triggered: opens once when a window starts (or when the owner/manager arrives during it),
        // calls staff StaffLead minutes early, closes once when the window ends. A manual close inside a
        // window and a manual open outside every window are respected.
        public static int Decide(BusinessData b,double now,bool attended)
        {
            if(b==null||!b.AutomaticHours)return 0;int result=0;long active=Active(b,now),next=Upcoming(b,now,StaffLead);
            if(active!=0){if(active!=b.ScheduleWindow&&attended){b.ScheduleWindow=active;b.ScheduleDismiss=false;if(!b.Open)result|=OpenNow;if(active!=b.ScheduleStaffWindow){b.ScheduleStaffWindow=active;result|=CallNow;}}}
            else if(b.ScheduleWindow!=0){b.ScheduleWindow=0;if(b.Open)result|=CloseNow;if(b.Open||b.StaffOnDuty)b.ScheduleDismiss=true;}
            if(next!=0&&next!=b.ScheduleStaffWindow&&attended){b.ScheduleStaffWindow=next;b.ScheduleDismiss=false;result|=CallNow;}
            return result;
        }
    }
    public static class ManagerRules
    {
        public const int ManagerWageBonus=70, ScanMinutes=30;
        // A manager's Assign Job scene that never starts (route, busy manager) gives way
        // to the plain duty change after this many simulated minutes.
        public const double OrderFallbackMinutes=20;
        // EP3/EP9 getJobSeverity "Sell Lemonade" (BCON0162 1/75/50): a usable stand, then
        // the average hunger of the Sims on the lot.
        public static int LemonadeSeverity(int stands,int averageHunger){return stands<=0?0:averageHunger<=50?3:averageHunger<=75?2:1;}
        public static int LemonadePriority(int severity){return severity<=0?0:new int[]{280,350,440}[Math.Min(3,severity)-1];}
        // EP3/EP9 getJobSeverity Make Toys / Arrange Flowers / Build Robots (10/0/2).
        public static int CraftSeverity(int inventory,int soldOut){return inventory<=2?3:inventory<soldOut?2:inventory<=10?1:0;}
        public static int CheckInMinutes(int rank){return rank<0?35:new int[]{70,70,60,55,50,45,35,25,17,12,7}[Math.Min(10,rank)];}
        // EP3/EP9 global BCON 0162: low / medium / urgent need.
        public static int Priority(StaffJob job,int severity)
        {
            if(severity<=0)return 0;severity=Math.Min(3,severity)-1;
            switch(job){
                case StaffJob.Chef:return new int[]{1,370,480}[severity];
                case StaffJob.Host:return new int[]{1,390,490}[severity];
                case StaffJob.Waiter:return new int[]{1,380,470}[severity];
                case StaffJob.Cashier:return new int[]{1,465,500}[severity];
                case StaffJob.Stylist:return new int[]{20,300,399}[severity];
                case StaffJob.Clean:return new int[]{290,395,495}[severity];
                case StaffJob.Restock:return new int[]{100,340,405}[severity];
                case StaffJob.Sales:return new int[]{1,190,375}[severity];
                case StaffJob.Craft:return new int[]{1,430,330}[severity];
            }return 0;
        }
        public static BadgeKind BadgeFor(StaffJob job)
        {return job==StaffJob.Cashier?BadgeKind.Cashier:job==StaffJob.Restock?BadgeKind.Restock:job==StaffJob.Stylist?BadgeKind.Cosmetology:job==StaffJob.Craft?BadgeKind.Robotics:BadgeKind.Sales;}
        public static bool Prefer(bool free,bool manager,int badge,int mood,int currentPriority,bool otherFree,bool otherManager,int otherBadge,int otherMood,int otherPriority)
        {if(free!=otherFree)return free;if(manager!=otherManager)return !manager;if(!free&&currentPriority!=otherPriority)return currentPriority<otherPriority;if(badge!=otherBadge)return badge>otherBadge;return mood>otherMood;}
    }
    public static class BadgeRules
    {
        public static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja registradora"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reposición"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cosmetología"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Arreglos florales"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricación de juguetes"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Robótica")}; } }
        public static string[] Levels { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin insignia"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bronce"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Plata"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Oro")}; } }
        public static readonly int[] DisplayOrder={5,4,6,0,1,2,3};
        public static float ValidPoints(float points){return float.IsNaN(points)||points<0?0:Math.Min(1000,points);}
        public static float FromLegacy(float old)
        {
            if(float.IsNaN(old)||old<=0)return 0;if(old>=720)return old>=1800?1000:999;
            if(old>=420)return 666+(old-420)*333/300;
            if(old>=180)return 333+(old-180)*333/240;
            return old*333/180;
        }
        // EP3 04CD + original Lua "Badges - Calc Skill Mod": skill / 10 * 100.
        public static int Speed(int rate,int skill)
        {int speed=((100+Math.Max(0,Math.Min(10,skill))*10)/10)*Math.Max(1,rate)/10;return speed<=31?32:speed;}
        // 04CB stores 10000 / speed. Tracker 1004 scales BCON 1001 (64/128/256).
        // Keep original integer truncation at each expression, including the remainder.
        public static int TickCost(int level,int rate,int skill)
        {int basis=level<=0?64:level==1?128:level==2?256:0,modifier=10000/Speed(rate,skill);return (basis/100)*modifier+(basis%100)*modifier/100;}
        public static int CashierPoints(int level){return level==0?20:level==1?10:5;}
        public static int RestockPoints(int level){return level==0?12:level==1?6:level==2?3:0;}
        // Original seven business socials: BCON 1006/1007/1008, then
        // SocialGlobals 2098 adds the Charisma lookup (not a percentage).
        public static int SalesPoints(int technique,int level,bool accepted,int charisma)
        {
            if(level>=3||technique<0||technique>6)return 0;level=Math.Max(0,level);
            int[][] success={new int[]{24,12,6},new int[]{0,0,24},new int[]{10,10,10},new int[]{0,0,0},new int[]{0,24,12},new int[]{12,12,12},new int[]{12,12,12}};
            int[][] failure={new int[]{12,6,3},new int[]{0,0,12},new int[]{5,5,5},new int[]{0,0,0},new int[]{0,12,6},new int[]{6,6,6},new int[]{6,6,6}};
            int[] regular={0,2,3,4,5,6,8,10,12,15,18},show={0,1,2,3,4,5,6,7,8,10,12};
            charisma=Math.Max(0,Math.Min(10,charisma));int bonus=technique==3?0:technique==2?charisma:technique>=5?show[charisma]:regular[charisma];
            return (accepted?success:failure)[technique][level]+bonus;
        }
        // Tracker 1017: headline cadence falls from 10 points to 5 and 2.
        public static int HeadlineStep(int level){return level<=0?10:level==1?5:2;}
    }
}
