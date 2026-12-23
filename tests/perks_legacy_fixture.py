"""New perk collaborators at the older Bootstrap harness boundary only.

Actual perk effects run separately in PerksRuntimeTests0330; these no-op
collaborators do not count as evidence for perks or native game execution.
"""
def generate(base,name):
 if name!='BootstrapTests':return None
 p=base/'build/BootstrapPerksBoundary.cs'
 p.write_text('namespace Elanvr.OpenForBusiness{public static class DebugMailboxInteractions{public static int Binds;public static void Bind(object o){Binds++;}}public static class BusinessPerkRuntime{public static void Start(){}public static void Stop(){}public static void Tick(){}}public static class BusinessPerkBinding{public static void Bind(object o){}public static void BindPhone(object o){}}}namespace Sims3.Gameplay.Core{public class Mailbox:Sims3.Gameplay.Abstracts.GameObject{}}',encoding='utf8')
 return p
