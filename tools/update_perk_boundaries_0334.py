"""Update simulated native surfaces for newly approved perk acceptance rules."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new):
 p=B/rel;s=p.read_text(encoding='utf8')
 if new in s:return
 assert old in s,rel;p.write_text(s.replace(old,new),encoding='utf8')
edit('tests/PerkNativeBoundary0330.cs','IsHuman=true,IsDead,TeenOrAbove=true','IsHuman=true,IsDead,TeenOrAbove=true,ChildOrAbove=true')
edit('tests/PerkNativeBoundary0330.cs','public bool IsSelectable;public string FullName="Sim";','public bool IsSelectable;public MoodManager MoodManager=new MoodManager();public string FullName="Sim";')
edit('tests/PerkNativeBoundary0330.cs',' public class Sim:Sims3.Gameplay.Abstracts.GameObject',' public class MoodManager{public float MoodValue;}\n public class Sim:Sims3.Gameplay.Abstracts.GameObject')
edit('tests/PerksRuntimeTests0330.cs','Bootstrap.Now=100;TalentData tb=', 'Relationship.Get(a,b,false).LTR.Liking=26;Bootstrap.Now=100;TalentData tb=')
edit('tests/PerksRuntimeTests0330.cs','a.Interactions.Count==2,"idempotent Sim binding"','a.Interactions.Count==3,"idempotent three-definition Sim binding"')
edit('tests/PerksRuntimeTests0330.cs','public class CustomerBrain{public int BargainPrice;}','public class CustomerBrain{public bool NeedsHelp;public int BargainPrice;}')
edit('tests/PerksRuntimeTests0330.cs',' public static class BusinessPerkSelf{',' public static class BusinessPerkLesson{public sealed class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}\n public static class BusinessPerkSelf{')
edit('tests/BootstrapTests.cs',' public static class BusinessSocial{',' public static class BusinessPerkRallyScene{public static void Shutdown(){}}\n public static class BusinessSocial{')
edit('modules/shared/perks/BusinessPerkRuntime.cs','   if(!accepted){Bootstrap.Trace("PERK_SOCIAL_REJECTED;', '   if(!CanSocial(actor,target,mode))return;\n   if(!accepted){Bootstrap.Trace("PERK_SOCIAL_REJECTED;')
edit('modules/core/diagnostics/OFBDebug.cs','                Row("PERK_STATE; sim="+talent.SimId', '                if(talent.PerkStudies!=null)foreach(PerkStudyData study in talent.PerkStudies)if(study!=null)Row("PERK_STUDY; learner="+talent.SimId+"; teacher="+study.Teacher+"; track="+study.Track,"level="+study.Level+"; exchanges="+study.CompletedExchanges,full,seen);\n                Row("PERK_STATE; sim="+talent.SimId')
