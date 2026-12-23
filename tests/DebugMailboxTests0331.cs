using System;using System.Collections.Generic;using System.Reflection;using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.UI;
public static class DebugMailboxTests0331
{
 static int checks;static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static bool Visible(Sim a,Mailbox m,bool auto){return (bool)typeof(DebugMailboxInteractions.Definition).GetMethod("Test",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(new DebugMailboxInteractions.Definition(),new object[]{a,m,auto,null});}
 static bool Run(Sim a,Mailbox m){return (bool)typeof(DebugMailboxInteractions).GetMethod("Run",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(new DebugMailboxInteractions{Actor=a,Target=m,InteractionDefinition=DebugMailboxInteractions.Singleton},null);}
 public static void Main(){
  Lot home=new Lot{LotId=1},shop=new Lot{LotId=2};Mailbox mailbox=new Mailbox{LotCurrent=shop};Sim actor=new Sim{LotCurrent=home};BusinessData own=new BusinessData{World=1,LotId=1,OwnerSimId=10,Name="Home"},business=new BusinessData{World=1,LotId=2,OwnerSimId=20,Name="Shop"};Registry.Data.Businesses.Add(own);Registry.Data.Businesses.Add(business);
  OFBDebug.Enabled=false;Check(!Visible(actor,mailbox,false),"debug off hides interaction");OFBDebug.Enabled=true;Check(Visible(actor,mailbox,false),"debug on exposes mailbox interaction");Check(!Visible(actor,mailbox,true),"never autonomous");Check(!Visible(null,mailbox,false),"null actor rejected");Check(!Visible(actor,null,false),"null mailbox rejected");
  Check(new DebugMailboxInteractions.Definition().GetPath(false)[0]=="OFBDEBUG","correct debug subtree");
  Mailbox empty=new Mailbox{LotCurrent=new Lot{LotId=99}};Check(!Visible(actor,empty,false),"empty lot hidden");GameUtils.World=2;Check(!Visible(actor,mailbox,false),"different world registry hidden");GameUtils.World=1;
  mailbox.HasBeenDestroyed=true;Check(!Visible(actor,mailbox,false),"destroyed mailbox hidden");mailbox.HasBeenDestroyed=false;Bootstrap.Ready=false;Check(!Visible(actor,mailbox,false),"unready world hidden");Bootstrap.Ready=true;
  VanillaDefinition vanilla=new VanillaDefinition();mailbox.AddInteraction(vanilla);mailbox.AddInteraction(DebugMailboxInteractions.Singleton);mailbox.AddInteraction(DebugMailboxInteractions.Singleton);DebugMailboxInteractions.Bind(mailbox);DebugMailboxInteractions.Bind(mailbox);Check(mailbox.Interactions.Count==2&&mailbox.Interactions[0].InteractionDefinition==vanilla,"idempotent binding preserves native interactions");
  StringInputDialog.Input=delegate(string title,string prompt,string value,bool numeric,int max){Check(numeric&&max==10&&value=="1","native numeric dialog");Check(prompt.Contains("Shop"),"popup uses clicked mailbox lot, not active actor home");return "7";};Check(Run(actor,mailbox),"positive input succeeds");Check(Registry.Talents(20).PerkPoints==7&&Registry.Talents(10).PerkPoints==0,"registered business owner receives points exclusively");Check(Bootstrap.Traces.Count==1&&Bootstrap.Traces[0].Contains("lot=2")&&Bootstrap.Traces[0].Contains("owner=20")&&Bootstrap.Traces[0].Contains("added=7"),"transaction logged");
  StringInputDialog.Input=delegate{return null;};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7,"cancel leaves points unchanged");
  foreach(string bad in new string[]{"","0","-1","1.5","1e3","abc","2147483648"}){StringInputDialog.Input=delegate{return bad;};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7,"invalid input cannot mutate points: "+bad);}
  StringInputDialog.Input=delegate{OFBDebug.Enabled=false;return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7,"debug off during dialog aborts");OFBDebug.Enabled=true;
  StringInputDialog.Input=delegate{Bootstrap.Generation++;return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7,"world transition during dialog aborts");
  StringInputDialog.Input=delegate{Registry.Data.Businesses.Remove(business);return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7,"business removed during dialog aborts");Registry.Data.Businesses.Add(business);
  StringInputDialog.Input=delegate{business.OwnerSimId=30;return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==7&&Registry.Talents(30).PerkPoints==0,"ownership changed during dialog aborts");business.OwnerSimId=20;
  StringInputDialog.Input=delegate{mailbox.LotCurrent=home;return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(10).PerkPoints==0,"mailbox moved during dialog aborts");mailbox.LotCurrent=shop;
  Registry.Talents(20).PerkPoints=int.MaxValue-2;StringInputDialog.Input=delegate{return "3";};Check(!Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==int.MaxValue-2,"addition overflow rejected");StringInputDialog.Input=delegate{return "2";};Check(Run(actor,mailbox)&&Registry.Talents(20).PerkPoints==int.MaxValue,"valid integer boundary");
  business.OwnerSimId=0;Check(!Visible(actor,mailbox,false),"ownerless business cannot contaminate shared talent ID zero");business.OwnerSimId=20;
  StringInputDialog.Input=delegate{throw new Exception("native failure");};Check(!Run(actor,mailbox)&&Bootstrap.Errors.Count==1,"native modal error logged without a grant");
  OFBDebug.Enabled=false;Check(!Visible(actor,mailbox,false),"off hides an already bound definition immediately");Console.WriteLine(checks+" mailbox debug assertions passed; native UI not executed.");
 }
}
namespace Sims3.Gameplay.Autonomy{public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.SimIFace{public class ResetException:Exception{}}
namespace Sims3.Gameplay.Core{
 public class Lot{public ulong LotId;}
 public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}
 public class Mailbox{public Lot LotCurrent;public bool HasBeenDestroyed;public List<InteractionObjectPair>Interactions=new List<InteractionObjectPair>();public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}public void RemoveInteractionByType(InteractionDefinition d){int index=Interactions.FindIndex(delegate(InteractionObjectPair p){return p.InteractionDefinition.GetType()==d.GetType();});if(index>=0)Interactions.RemoveAt(index);}}
}
namespace Sims3.Gameplay.Actors{public class Sim{public bool HasBeenDestroyed;public Lot LotCurrent;}}
namespace Sims3.Gameplay.Interactions{
 public delegate string GreyedOutTooltipCallback();public class InteractionDefinition{}public class VanillaDefinition:InteractionDefinition{}public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}
 public class ImmediateInteraction<A,T>{public A Actor;public T Target;public InteractionDefinition InteractionDefinition;protected virtual bool Run(){return false;}}
 public class ImmediateInteractionDefinition<A,T,I>:InteractionDefinition{public virtual string[]GetPath(bool female){return null;}protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return null;}protected virtual bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip){return false;}}
}
namespace Sims3.UI{public static class StringInputDialog{public delegate string Handler(string title,string prompt,string value,bool numeric,int max);public static Handler Input;public static string Show(string title,string prompt,string value,bool numeric,int max){return Input(title,prompt,value,numeric,max);}}}
namespace Elanvr.OpenForBusiness{
 public static class OFBDebug{public static bool Enabled;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static List<string>Traces=new List<string>(),Errors=new List<string>();public static void Trace(string s){Traces.Add(s);}public static void Error(string s,Exception e){Errors.Add(s);}public static void Notify(Sim a,string s,bool bad){}}
 public static class OFBLocalization{public static string Text(string s,params object[] args){return args.Length==0?s:string.Format(s,args);}}
 public class SaveData{public List<BusinessData>Businesses=new List<BusinessData>();}
 public static partial class Registry{public static SaveData Data=new SaveData();static Dictionary<ulong,TalentData>TalentsById=new Dictionary<ulong,TalentData>();public static TalentData Talents(ulong id){TalentData t;if(!TalentsById.TryGetValue(id,out t)){t=new TalentData{SimId=id};TalentsById[id]=t;}return t;}}
}
