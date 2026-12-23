using System;
using System.Collections.Generic;
#if GAME
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.RabbitHoles;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.Gameplay.Utilities;
#endif
namespace Elanvr.OpenForBusiness
{
    public static class RecruitmentRules
    {
        public const int CandidateLimit=5;
        public delegate int RandomBelow(int exclusiveMax);
        // Original 7F544EEA:1004 / BCON 1001: budget 0..5,
        // bronze/silver/gold cost 1/2/3 and caps 5/2/1.
        // 1003 draws 0..6 then adds one: the seven original token types.
        private static readonly int[] KindMap={5,4,6,0,1,2,3};
        public static int[] InitialBadges(RandomBelow random)
        {
            int[] points=new int[7];int budget=random(6),bronze=0,silver=0,gold=0;
            while(budget>0){
                int choice=random(3),level;
                if(choice==2&&budget>=3&&gold<1){budget-=3;gold++;level=3;}
                else if(choice>=1&&budget>=2&&silver<2){budget-=2;silver++;level=2;}
                else if(budget>=1&&bronze<5){budget--;bronze++;level=1;}
                else break;
                int kind=random(7);
                // A repeated type follows the original inventory field write.
                if(kind<7)points[KindMap[kind]]=level==3?1000:level==2?666:333;
            }
            return points;
        }
    }
#if GAME
    public static class EmployeeRecruitment
    {
        public static bool Eligible(BusinessData business,SimDescription sim)
        {
            Lot home=sim==null?null:sim.LotHome;
            return business!=null&&sim!=null&&sim.IsHuman&&!sim.IsDead&&sim.TeenOrAbove&&sim.IsValidDescription&&sim.IsContactable&&sim.ShowSocialsOnSim&&!sim.IsServicePerson&&sim.Household!=null
                &&home!=null&&home.LotId!=0&&home.IsResidentialLot
                &&sim.Household.HouseholdId!=business.OwnerHouseholdId&&!sim.Household.IsSpecialHousehold&&!sim.Household.IsServiceNpcHousehold
                &&!sim.Household.IsTouristHousehold&&!sim.Household.IsPreviousTravelerHousehold
                &&sim.AssignedRole==null&&!Market.IsEmployeeAnywhere(sim.SimDescriptionId);
        }
        // Invoked only after the new staff entry reserves its slot. The native
        // virtual API dispatches to career/profession-specific cleanup. A career
        // in WorkInRabbitHole completes its quit on the native work exit.
        public static bool ReleaseOccupation(SimDescription description)
        {
            Occupation previous=description.Occupation;if(previous==null)return true;
            bool requested=false;
            try{previous.LeaveJob(false,Career.LeaveJobReason.kQuit);requested=true;}
            catch(ResetException){throw;}
            catch(Exception ex){Bootstrap.Error("Hire.LeaveOccupation",ex);}
            if(description.Occupation==null)return true;
            Sim sim=description.CreatedSim;
            bool pending=requested&&object.ReferenceEquals(description.Occupation,previous)&&previous is Career&&sim!=null&&sim.CurrentInteraction is WorkInRabbitHole;
            if(pending)Bootstrap.Trace("HIRE_JOB_EXIT_PENDING; sim="+description.SimDescriptionId);
            else Bootstrap.Trace("HIRE_JOB_RELEASE_FAILED; sim="+description.SimDescriptionId);
            return pending;
        }
        private static int Random(int exclusiveMax){return RandomUtil.GetInt(0,exclusiveMax-1);}
        public static void PrepareBadges(SimDescription sim)
        {
            if(sim==null||!sim.IsHuman||sim.IsDead||!sim.TeenOrAbove)return;
            TalentData talents=Registry.Talents(sim.SimDescriptionId);talents.EnsureBadges();
            if(talents.RecruitmentBadgesInitialized)return;
            // Existing training, including a partial practice tick, is authoritative.
            for(int n=0;n<7;n++)if(talents.Experience[n]>0||talents.BadgeTicks[n]>0){talents.RecruitmentBadgesInitialized=true;return;}
            int[] initial=RecruitmentRules.InitialBadges(Random);
            for(int n=0;n<7;n++)talents.Experience[n]=initial[n];
            talents.RecruitmentBadgesInitialized=true;
        }
        public static List<SimDescription> Candidates(BusinessData business)
        {
            List<SimDescription> result=new List<SimDescription>();if(business==null)return result;
            int world=(int)GameUtils.GetCurrentWorld();
            List<SimDescription> available=new List<SimDescription>();List<ulong> seen=new List<ulong>();
            foreach(SimDescription sim in SimDescription.GetSimDescriptionsInWorld())if(Eligible(business,sim)&&!seen.Contains(sim.SimDescriptionId)){seen.Add(sim.SimDescriptionId);available.Add(sim);}
            int eligible=available.Count;
            // Each opening draws a fresh, ordered sample without replacement.
            // Keep the draw order; no alphabetical, skill or badge sorting.
            while(result.Count<RecruitmentRules.CandidateLimit&&available.Count>0){int n=Random(available.Count);result.Add(available[n]);available.RemoveAt(n);}
            Bootstrap.Trace("HIRE_POOL; world="+world+"; household="+business.OwnerHouseholdId+"; selection=per_open; eligible="+eligible+"; offered="+result.Count);
            // Lazy migration for already hired, untrained Sims from old versions.
            foreach(BusinessData b in Registry.Data.Businesses)if(b.World==world)foreach(StaffData worker in b.Employees){
                if(worker.Quit)continue;SimDescription sim=SimDescription.Find(worker.SimId);
                if(sim!=null&&sim.Household!=null&&sim.Household.HouseholdId!=b.OwnerHouseholdId)PrepareBadges(sim);
            }
            foreach(SimDescription sim in result)PrepareBadges(sim);
            return result;
        }
    }
#endif
}
