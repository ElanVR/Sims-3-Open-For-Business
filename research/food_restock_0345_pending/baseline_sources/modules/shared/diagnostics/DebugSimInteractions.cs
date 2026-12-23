using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    // Definitions stay bound while disabled; Test removes them from the visible
    // pie menu immediately, including already-instantiated Sims.
    public sealed class DebugSimInteractions:ImmediateInteraction<Sim,Sim>
    {
        public enum Command { Bronze=1, Silver=2, Gold=3, ForceManager=4 }
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,Sim,DebugSimInteractions>
        {
            public Command Action;
            public Definition(){} public Definition(Command action){Action=action;}
            public override string[] GetPath(bool female)
            {return Action==Command.ForceManager?new string[]{"OFBDEBUG"}:new string[]{"OFBDEBUG",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir todas las insignias a este sim")};}
            protected override string GetInteractionName(Sim actor,Sim target,InteractionObjectPair pair)
            {return Action==Command.ForceManager?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Forzar Convertir en Gerente"):Action==Command.Bronze?global::Elanvr.OpenForBusiness.OFBLocalization.Text("nivel bronce"):Action==Command.Silver?global::Elanvr.OpenForBusiness.OFBLocalization.Text("nivel plata"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("nivel oro");}
            public bool Available(Sim actor,Sim target)
            {GreyedOutTooltipCallback tip=null;return Test(actor,target,false,ref tip);}
            protected override bool Test(Sim actor,Sim target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {
                if(autonomous||actor==null||actor.HasBeenDestroyed||!EnabledTarget(target))return false;
                if(Action==Command.ForceManager){BusinessData b;StaffData employee;return FindEmployment(target,out b,out employee)&&!BusinessManagers.IsManager(employee);}
                return Action>=Command.Bronze&&Action<=Command.Gold;
            }
        }
        public static void Bind(Sim sim)
        {
            if(sim==null||sim.HasBeenDestroyed)return;
            if(sim.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(sim.Interactions))
                if(pair!=null&&pair.InteractionDefinition is Definition)sim.RemoveInteractionByType(new Definition());
            foreach(Command command in Enum.GetValues(typeof(Command)))sim.AddInteraction(new Definition(command));
        }
        private static bool EnabledTarget(Sim sim)
        {return OFBDebug.Enabled&&Bootstrap.Ready&&TalentBadges.Eligible(sim);}
        public static bool ApplyBadges(Sim sim,int level)
        {
            if(!EnabledTarget(sim)||level<1||level>3)return false;
            TalentData talents=Registry.Talents(sim.SimDescription.SimDescriptionId);talents.EnsureBadges();
            // 04CC levels use integer division by333, rather than the older
            // practice-minute thresholds. Keep subsequent migration idempotent.
            int[] before=new int[7],old=new int[7];
            for(int n=0;n<7;n++){before[n]=(int)talents.Experience[n];old[n]=talents.Badge((BadgeKind)n);talents.Experience[n]=333*level;talents.BadgeTicks[n]=0;}
            for(int n=0;n<7;n++)try{TalentBadges.Changed(sim,(BadgeKind)n,before[n],old[n],true);}catch(Exception ex){Bootstrap.Error("DebugBadges.Presentation",ex);}
            talents.RecruitmentBadgesInitialized=true;BadgeSkillsPanel.Dirty();
            Bootstrap.Trace("DEBUG_BADGES; sim="+talents.SimId+"; name="+sim.FullName+"; level="+level+"; points="+(333*level)+"; kinds=7");return true;
        }
        public static bool FindEmployment(Sim sim,out BusinessData business,out StaffData employee)
        {
            business=null;employee=null;if(!EnabledTarget(sim)||sim.SimDescription.Household==null)return false;
            foreach(BusinessData candidate in Registry.Data.Businesses){
                if(candidate==null||candidate.World!=(int)GameUtils.GetCurrentWorld()||!Market.OwnsBusinessProperty(candidate))continue;
                StaffData row=candidate.Employee(sim.SimDescription.SimDescriptionId);if(row==null||row.Quit)continue;
                if(business==null||Registry.Lot(candidate)==sim.LotCurrent){business=candidate;employee=row;}
                if(Registry.Lot(candidate)==sim.LotCurrent)break;
            }
            return business!=null;
        }
        public static bool ForceManager(Sim sim)
        {
            BusinessData business;StaffData employee;if(!FindEmployment(sim,out business,out employee)||BusinessManagers.IsManager(employee))return false;
            if(!BusinessManagers.ForcePromote(business,employee))return false;
            Bootstrap.Trace("DEBUG_FORCE_MANAGER; sim="+employee.SimId+"; name="+sim.FullName+"; lot="+business.LotId+"; task="+employee.Job+"; wage="+employee.HourlyWage);return true;
        }
        protected override bool Run()
        {
            try{Definition definition=InteractionDefinition as Definition;if(definition==null||!definition.Available(Actor,Target))return false;return definition.Action==Command.ForceManager?ForceManager(Target):ApplyBadges(Target,(int)definition.Action);}
            catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("DebugSimInteractions",ex);return false;}
        }
    }
}
