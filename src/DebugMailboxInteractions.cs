using System;
using System.Collections.Generic;
using System.Globalization;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    public sealed class DebugMailboxInteractions:ImmediateInteraction<Sim,Mailbox>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,Mailbox,DebugMailboxInteractions>
        {
            public override string[] GetPath(bool female){return new string[]{"OFBDEBUG"};}
            protected override string GetInteractionName(Sim actor,Mailbox target,InteractionObjectPair pair)
            {return OFBLocalization.Text("Añadir puntos de extras de negocio");}
            protected override bool Test(Sim actor,Mailbox target,bool autonomous,ref GreyedOutTooltipCallback tip)
            {return !autonomous&&actor!=null&&!actor.HasBeenDestroyed&&Context(target)!=null;}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        public static void Bind(Mailbox mailbox)
        {
            if(mailbox==null||mailbox.HasBeenDestroyed)return;
            if(mailbox.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(mailbox.Interactions))
                if(pair!=null&&pair.InteractionDefinition is Definition)mailbox.RemoveInteractionByType(Singleton);
            mailbox.AddInteraction(Singleton);
        }
        public static BusinessData Context(Mailbox mailbox)
        {
            if(!Bootstrap.Ready||!OFBDebug.Enabled||mailbox==null||mailbox.HasBeenDestroyed)return null;
            // Perks and their unspent points belong to the registered owner.
            // Never use the active Sim/camera lot, or the shared owner ID zero.
            BusinessData business=Registry.At(mailbox.LotCurrent);
            return business!=null&&business.OwnerSimId!=0?business:null;
        }
        public static bool TryAdd(Mailbox mailbox,BusinessData expected,ulong owner,int generation,string input,out int added,out int total)
        {
            added=total=0;int amount;
            if(generation!=Bootstrap.Generation||expected==null||Context(mailbox)!=expected||expected.OwnerSimId!=owner||
                !int.TryParse(input,NumberStyles.Integer,CultureInfo.InvariantCulture,out amount)||amount<=0)return false;
            TalentData talents=Registry.Talents(owner);long sum=(long)talents.PerkPoints+amount;
            if(sum>int.MaxValue)return false;
            talents.PerkPoints=(int)sum;added=amount;total=talents.PerkPoints;
            Bootstrap.Trace("DEBUG_ADD_BUSINESS_PERK_POINTS; world="+expected.World+"; lot="+expected.LotId+"; owner="+owner+"; added="+added+"; total="+total);
            return true;
        }
        protected override bool Run()
        {
            try{
                BusinessData business=Context(Target);if(business==null||Actor==null||Actor.HasBeenDestroyed)return false;
                int generation=Bootstrap.Generation;ulong owner=business.OwnerSimId;
                string value=StringInputDialog.Show(OFBLocalization.Text("Añadir puntos de extras de negocio"),
                    OFBLocalization.Text("¿Cuántos puntos de extras de negocio quieres añadir a «{0}»?",business.Name),"1",true,10);
                if(value==null)return false;
                int added,total;if(!TryAdd(Target,business,owner,generation,value,out added,out total)){
                    if(generation==Bootstrap.Generation&&Context(Target)==business&&business.OwnerSimId==owner)
                        Bootstrap.Notify(Actor,OFBLocalization.Text("Introduce un número entero positivo que no supere {0}.",Math.Max(0,(long)int.MaxValue-Registry.Talents(owner).PerkPoints)),true);
                    return false;
                }
                Bootstrap.Notify(Actor,OFBLocalization.Text("Se han añadido {0} puntos de extras de negocio a «{1}». Total disponible: {2}.",added,business.Name,total),false);
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("DebugMailboxInteractions",ex);return false;}
        }
    }
}
