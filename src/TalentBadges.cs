using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.HobbiesSkills.Inventing;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // Gameplay clocks run here. UI callbacks only project the queued artwork.
    // No animations, queue edits, money transfers or simulator yields occur here.
    public static class TalentBadges
    {
        private static AlarmHandle sAlarm=AlarmHandle.kInvalidHandle;
        private static readonly List<BadgePractice> Active=new List<BadgePractice>();
        private static readonly Dictionary<ulong,BadgePractice> Native=new Dictionary<ulong,BadgePractice>();
        private static readonly List<string> History=new List<string>();
        public static readonly SkillNames[] Skills={SkillNames.Charisma,SkillNames.Logic,SkillNames.Athletic,SkillNames.Styling,SkillNames.Painting,SkillNames.Handiness,SkillNames.Handiness};
        public static bool Eligible(Sim sim){return sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&sim.SimDescription.TeenOrAbove&&!sim.SimDescription.IsPet&&!sim.SimDescription.IsDead;}
        public static void Start()
        {
            foreach(TalentData t in Registry.Data.Talents)t.EnsureBadges();
            sAlarm=AlarmManager.Global.AddAlarmRepeating(.5f,TimeUnit.Minutes,Tick,.5f,TimeUnit.Minutes,"Abren Negocios: práctica de insignias",AlarmType.NeverPersisted,null);
            BadgeSkillsPanel.Start();BadgeHeadlines.Start();TownBusinessBar.Start();
        }
        public static BadgePractice Begin(Sim sim,BadgeKind kind,int rate)
        {return Begin(sim,kind,rate,true);}
        public static BadgePractice Begin(Sim sim,BadgeKind kind,int rate,bool skillBonus)
        {
            BadgePractice result=new BadgePractice(sim,kind,rate);
            result.SkillBonus=skillBonus;
            if(Bootstrap.Ready&&Eligible(sim)){result.Enabled=true;Registry.Talents(result.Id).BadgeTicks[(int)kind]=0;Active.Add(result);}
            return result;
        }
        internal static void Finish(BadgePractice practice)
        {if(practice==null)return;try{practice.Poll();}catch(Exception ex){Bootstrap.Error("BadgePractice.End",ex);}Active.Remove(practice);if(practice.Enabled&&practice.Generation==Bootstrap.Generation)Registry.Talents(practice.Id).BadgeTicks[(int)practice.Kind]=0;practice.Enabled=false;}
        internal static void Changed(Sim sim,BadgeKind kind,int before,int oldLevel,bool discrete)
        {
            TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);int after=(int)t.Experience[(int)kind],level=t.Badge(kind);
            if(after<=before)return;
            bool headline=discrete||level>oldLevel||before/BadgeRules.HeadlineStep(oldLevel)!=after/BadgeRules.HeadlineStep(level);
            if(headline)BadgeHeadlines.Enqueue(t.SimId,kind,level>oldLevel?level:0,!discrete);
            string line="BADGE_GAIN; sim="+sim.FullName+"; id="+t.SimId+"; kind="+kind+"; before="+before+"; points="+after+"; level="+level+"; source="+(discrete?"completed transaction":"active practice");
            if(OFBDebug.Enabled){History.Add(line);while(History.Count>80)History.RemoveAt(0);Bootstrap.Trace(line);}
            if(level>oldLevel){Bootstrap.Notify(sim,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Insignia de {0}: {1}.",BadgeRules.Names[(int)kind],BadgeRules.Levels[level]),false);}
            BusinessMemories.Badge(sim,kind,before,after);BadgeSkillsPanel.Dirty();
        }
        public static void Cosmetology(Sim sim,int serviceBadge)
        {
            try{if(!Bootstrap.Ready||!Eligible(sim))return;TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);int old=t.Badge(BadgeKind.Cosmetology),before=(int)t.Experience[(int)BadgeKind.Cosmetology];t.AddPoints(BadgeKind.Cosmetology,SalonRules.TrainingPoints(serviceBadge));Changed(sim,BadgeKind.Cosmetology,before,old,true);}catch(Exception ex){Bootstrap.Error("Badge.Cosmetology",ex);}
        }
        public static void Completed(Sim sim,BadgeKind kind)
        {
            // Called only after the existing committed checkout/restock. Presentation
            // failures must never invalidate, repeat or interrupt that transaction.
            try{if(!Bootstrap.Ready||!Eligible(sim))return;TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);int old=t.Badge(kind),before=(int)t.Experience[(int)kind];
                int points=kind==BadgeKind.Cashier?BadgeRules.CashierPoints(old):kind==BadgeKind.Restock?BadgeRules.RestockPoints(old):0;
                t.AddPoints(kind,points);Changed(sim,kind,before,old,true);
            }catch(Exception ex){Bootstrap.Error("Badge.Completed",ex);}
        }
        public static void Sale(Sim sim,int technique,bool accepted)
        {
            try{if(!Bootstrap.Ready||!Eligible(sim))return;TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);int old=t.Badge(BadgeKind.Sales),before=(int)t.Experience[0];
                t.AddPoints(BadgeKind.Sales,BadgeRules.SalesPoints(technique,old,accepted,Market.SkillLevel(sim,SkillNames.Charisma)));Changed(sim,BadgeKind.Sales,before,old,true);
            }catch(Exception ex){Bootstrap.Error("Badge.Sale",ex);}
        }
        private static bool IdleSales(Sim sim)
        {
            BusinessData b=Registry.At(sim.LotCurrent);if(b==null||!b.Open||!b.StaffOnDuty)return false;
            StaffData staff=b.Employee(sim.SimDescription.SimDescriptionId);BusinessSession session=Market.Session(b,false);
            return staff!=null&&staff.Job==StaffJob.Sales&&!staff.Quit&&!staff.OnBreak&&!staff.SentHome&&!staff.Unassigned&&session!=null&&sim.Autonomy.SituationComponent.Situations.Contains(session)&&!EmployeeDuty.UrgentNeed(sim);
        }
        private static bool NativeKind(Sim sim,InteractionInstance action,out BadgeKind kind,out int rate)
        {
            kind=BadgeKind.Robotics;rate=100;if(action==null){kind=BadgeKind.Sales;return IdleSales(sim);}
            Checkout.Definition payment=action.InteractionDefinition as Checkout.Definition;
            if(payment!=null&&payment.Cycle!=null&&payment.Cycle.Cashier==sim&&!payment.Cycle.Released){kind=BadgeKind.Cashier;return true;}
            string name=action.GetType().FullName;
            if(action.Target is StylingStation&&name.IndexOf("GiveMakeover",StringComparison.Ordinal)>=0){kind=BadgeKind.Cosmetology;return true;}
            InventionWorkbench.MakeInvention.Definition invention=action.InteractionDefinition as InventionWorkbench.MakeInvention.Definition;
            if(invention!=null&&invention.ChosenData!=null){kind=invention.ChosenData.InventType==InventionType.Toy?BadgeKind.Toys:BadgeKind.Robotics;rate=new int[]{100,75,50,25}[Registry.Talents(sim.SimDescription.SimDescriptionId).Badge(kind)];return true;}
            if(action.Target is BotMakingStation&&name.IndexOf("DEBUG",StringComparison.OrdinalIgnoreCase)<0&&(name.IndexOf("CreateServobot",StringComparison.Ordinal)>=0||name.IndexOf("CreateNanites",StringComparison.Ordinal)>=0||name.IndexOf("CreateTraitChip",StringComparison.Ordinal)>=0)){kind=BadgeKind.Robotics;rate=new int[]{100,75,50,25}[Registry.Talents(sim.SimDescription.SimDescriptionId).Badge(kind)];return true;}
            if(name.IndexOf("Wildflower",StringComparison.OrdinalIgnoreCase)>=0&&(name.IndexOf("Pick",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Collect",StringComparison.OrdinalIgnoreCase)>=0)){kind=BadgeKind.Flowers;return true;}
            return false;
        }
        private static void Tick()
        {
            if(!Bootstrap.Ready)return;
            try{
                List<ulong> keep=new List<ulong>();
                foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>()){
                    if(!Eligible(sim))continue;ulong id=sim.SimDescription.SimDescriptionId;InteractionInstance current=sim.CurrentInteraction;
                    BadgeKind kind;int rate;BadgePractice old;bool exists=Native.TryGetValue(id,out old);
                    bool valid=NativeKind(sim,current,out kind,out rate);
                    if(exists&&(!valid||old.Action!=current||old.Kind!=kind)){old.Dispose();Native.Remove(id);exists=false;}
                    if(!valid)continue;keep.Add(id);if(!exists){BadgePractice added=Begin(sim,kind,rate);added.Action=current;Native.Add(id,added);}
                }
                foreach(ulong id in new List<ulong>(Native.Keys))if(!keep.Contains(id)){Native[id].Dispose();Native.Remove(id);}
                foreach(BadgePractice practice in new List<BadgePractice>(Active))practice.Poll();
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Badges.Tick",ex);}
        }


        public static string Dump()
        {
            StringBuilder text=new StringBuilder("BADGES_DIAGNOSTIC; version=0.17.3; passive=true\n");text.AppendLine(BadgeSkillsPanel.Status);text.AppendLine(BadgeHeadlines.Status);
            // Reporting must not migrate or normalize the saved row. Display the
            // effective level with pure rules while retaining every raw field.
            foreach(TalentData t in Registry.Data.Talents){
                if(t==null){text.AppendLine("SIM; missingTalentRow=true");continue;}
                text.Append("SIM; id="+t.SimId+"; schema="+t.BadgeSchema+"; experienceSlots="+(t.Experience==null?-1:t.Experience.Length)+"; tickSlots="+(t.BadgeTicks==null?-1:t.BadgeTicks.Length));
                for(int n=0;n<7;n++){
                    bool stored=t.Experience!=null&&n<t.Experience.Length;float raw=stored?t.Experience[n]:0;
                    float points=BadgeRules.ValidPoints(t.BadgeSchema==0?BadgeRules.FromLegacy(raw):raw);
                    text.Append("; "+((BadgeKind)n)+"="+(int)points+"/"+BusinessRules.BadgeLevel(points)+"; raw["+n+"]="+(stored?raw.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"missing"));
                    text.Append("; ticks["+n+"]="+(t.BadgeTicks!=null&&n<t.BadgeTicks.Length?t.BadgeTicks[n].ToString("R",System.Globalization.CultureInfo.InvariantCulture):"missing"));
                }text.AppendLine();
            }
            foreach(BadgePractice p in Active)text.AppendLine("PRACTICE; sim="+p.Id+"; kind="+p.Kind+"; rate="+p.Rate+"; generation="+p.Generation);
            text.AppendLine(string.Join("\n",History.ToArray()));return text.ToString();
        }
        public static void Stop()
        {
            if(sAlarm!=AlarmHandle.kInvalidHandle&&AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(sAlarm);sAlarm=AlarmHandle.kInvalidHandle;
            foreach(BadgePractice p in Active)p.Enabled=false;Active.Clear();Native.Clear();History.Clear();
            BadgeSkillsPanel.Stop();BadgeHeadlines.Stop();
        }
    }
    public sealed class BadgePractice:IDisposable
    {
        internal Sim Actor;internal bool Enabled;internal double Last;internal bool SkillBonus=true;
        public readonly ulong Id;public readonly BadgeKind Kind;public readonly int Rate,Generation;
        internal InteractionInstance Action;
        internal BadgePractice(Sim actor,BadgeKind kind,int rate){Actor=actor;Id=actor==null||actor.SimDescription==null?0:actor.SimDescription.SimDescriptionId;Kind=kind;Rate=rate;Generation=Bootstrap.Generation;Last=Bootstrap.Now;}
        internal void Poll()
        {
            if(!Enabled||!Bootstrap.Ready||Generation!=Bootstrap.Generation||!TalentBadges.Eligible(Actor))return;
            double now=Bootstrap.Now,minutes=Math.Max(0,now-Last);Last=now;if(minutes<=0)return;
            TalentData t=Registry.Talents(Id);int level=t.Badge(Kind),before=(int)t.Experience[(int)Kind];
            t.Practice(Kind,minutes*30,Rate,SkillBonus?Market.SkillLevel(Actor,TalentBadges.Skills[(int)Kind]):0);TalentBadges.Changed(Actor,Kind,before,level,false);
        }
        public void Dispose(){TalentBadges.Finish(this);}
    }
}
