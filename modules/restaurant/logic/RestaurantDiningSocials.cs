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
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 public enum RestaurantDiningSocialKind{BlowKiss,ThrowDrink,FeedBite,StealBite,ThrowFood,CaressHands,Toast,Propose,Cuddle,LoveTalk,HotSmooch}
 // D1: original seated table socials (FoodSocial 6F4D7D09 on the EP2 dining
 // chair 7F1FCAC0) run as a paired subqueue inside every participant's
 // persistent Dining wait (7FDFFE55:206C node 6 "Subqueue - Check"). A pending
 // social belongs to one party, one generation and its Sims; effects apply
 // once and only after the scene confirms the original action. Cancel/Stop
 // release ownership only: nothing animates from Dispose/finally.
 public static class RestaurantDiningSocials
 {
  public delegate bool Validator();
  internal sealed class Pending
  {
   public RestaurantParty Party;public RestaurantDiningSocialKind Kind;public Sim Actor,Target;public List<Sim> Others=new List<Sim>();
   public int Generation;public bool Running,Done;public double Heartbeat;public List<Sim> Parked=new List<Sim>();
   public bool Involves(Sim s){return s!=null&&(Actor==s||Target==s||Others.Contains(s));}
  }
  private static readonly List<Pending> Queue=new List<Pending>();
  private static bool Live(Pending p)
  {return p!=null&&!p.Done&&p.Generation==Bootstrap.Generation&&RestaurantFlow.IsLive(p.Party)&&p.Actor!=null&&!p.Actor.HasBeenDestroyed&&p.Target!=null&&!p.Target.HasBeenDestroyed;}
  private static Pending Find(RestaurantParty party,Sim sim)
  {foreach(Pending p in Queue)if(p.Party==party&&Live(p)&&p.Involves(sim))return p;return null;}
  public static bool HasPending(RestaurantParty party)
  {foreach(Pending p in Queue)if(p.Party==party&&Live(p))return true;return false;}
  public static bool HasPendingFor(RestaurantParty party,Sim sim){return sim!=null&&Find(party,sim)!=null;}
  public static bool IsParticipant(RestaurantParty party,Sim sim){return HasPendingFor(party,sim);}
  public static void Cancel(RestaurantParty party)
  {foreach(Pending p in new List<Pending>(Queue))if(p.Party==party){p.Done=true;Queue.Remove(p);}}
  public static void Stop(){foreach(Pending p in Queue)p.Done=true;Queue.Clear();}

  public static bool Position(Sim actor,Sim target,out string position,out bool mirror)
  {
   position=null;mirror=false;if(actor==null||target==null)return false;
   Vector3 f=actor.ForwardVector;Vector3 v=target.Position-actor.Position;
   return RestaurantDiningSocialRules.Classify(f.x,f.z,v.x,v.z,out position,out mirror);
  }
  private static bool Bar(RestaurantDiner d)
  {
#if GAME
   return d!=null&&d.Table is Sims3.Gameplay.Objects.Counters.Counter;
#else
   return false;
#endif
  }
  private static bool Has(Sim s,TraitNames t){return s!=null&&s.TraitManager!=null&&s.TraitManager.HasElement(t);}
  public static int Neat(Sim s){return RestaurantDiningSocialRules.NeatValue(Has(s,TraitNames.Neat),Has(s,TraitNames.Slob));}
  public static int Nice(Sim s){return RestaurantDiningSocialRules.NiceValue(Has(s,TraitNames.Good),Has(s,TraitNames.Friendly),Has(s,TraitNames.Evil),Has(s,TraitNames.MeanSpirited));}
  public static int Liking(Sim a,Sim b){Relationship r=a==null||b==null?null:Relationship.Get(a,b,false);return r==null?0:(int)r.LTR.Liking;}
  public static int Mood(Sim s){return s==null||s.MoodManager==null?0:s.MoodManager.MoodValue;}
  private static void SocialMotive(Sim s,int delta)
  {if(s==null||s.Motives==null||delta==0)return;float v=s.Motives.GetValue(CommodityKind.Social);s.Motives.SetValue(CommodityKind.Social,Math.Max(-100f,Math.Min(100f,v+delta)));}
  private static void Relate(Sim a,Sim b,float delta){if(delta==0||a==null||b==null)return;Relationship r=Relationship.Get(a,b,true);if(r!=null)r.LTR.UpdateLiking(delta);}
  private static void Apply(Sim a,Sim b,int[] e){SocialMotive(a,e[0]);SocialMotive(b,e[2]);Relate(a,b,RestaurantDiningSocialRules.SharedRelationship(e));}

  // ---- Native TS3 social rules (approved romance/Flirt acceptance) --------
  private static string Key(params string[] candidates)
  {foreach(string k in candidates)if(ActionData.Get(k)!=null)return k;return null;}
  public static string BlowKissKey{get{return Key("Blow A Kiss","Blow Kiss","Blow a Kiss");}}
  public static string HoldHandsKey{get{return Key("Hold Hands");}}
  public static string ProposeKey{get{return Key("Propose Marriage","Propose");}}
  // Approved booth mapping: Cuddle, Whisper in Ear (Love Talk), Make Out (Hot Smooch).
  public static string CuddleKey{get{return Key("Cuddle");}}
  public static string WhisperKey{get{return Key("Whisper In Ear","Whisper in Ear","Whisper");}}
  public static string MakeOutKey{get{return Key("Make Out");}}
  private static bool Booth(RestaurantDiningSocialKind k){return k==RestaurantDiningSocialKind.Cuddle||k==RestaurantDiningSocialKind.LoveTalk||k==RestaurantDiningSocialKind.HotSmooch;}
  // Approved booth adaptation: both diners on ONE TS3 seat object with several SitData parts.
  private static bool SharedDoubleSeat(RestaurantDiner a,RestaurantDiner b){return a!=null&&b!=null&&a.Chair!=null&&a.Chair==b.Chair;}
  private static bool NativeAccepts(Sim a,Sim b,string key)
  {if(key==null)return false;SocialRuleLHS rule=Conversation.FindMostSuitableRule(a,b,b,key,null);return rule!=null&&rule.IsSocialAccepted();}
  private static SocialRule BeginNative(Sim a,Sim b,string key)
  {
   if(key==null)return null;
   if(a.Conversation==null||!a.Conversation.Members.Contains(b))a.SocialComponent.StartSocializingWith(b);
   if(a.Conversation==null)return null;
   return a.Conversation.UpdateOnSelectingInteraction(a,b,false,key,null,null,new Dictionary<Sim,SocialRule>());
  }
  private static void FinishNative(Sim a,Sim b,string key,SocialRule rule,string name)
  {
   Conversation.UpdateSimAfterInteraction(a,b,rule);
   if(a.Conversation!=null)a.Conversation.UpdateConversationAfterInteraction(a,b,key,null,rule,name,false);
  }

  // ---- Queueing -----------------------------------------------------------
  private static bool GraphExists(string graph){return World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(graph),0x02d5df13,0));}
  private static string Ages(Sim a,Sim b)
  {bool ca=a.SimDescription.Child,cb=b.SimDescription.Child;return ca||cb?(ca?"C":"A")+(cb?"C":"A"):"";}
  private static string Social(RestaurantDiningSocialKind kind){return kind==RestaurantDiningSocialKind.CaressHands?"HoldHands":kind.ToString();}
  private static List<Sim> Observers(RestaurantParty p,Sim actor,Sim target)
  {
   List<Sim> list=new List<Sim>();
   foreach(RestaurantDiner d in p.Diners){Sim s=d.Sim;if(d.Removed||s==null||s==actor||s==target||!s.SimDescription.TeenOrAbove||!RestaurantNative.IsSeated(d)||HasPendingFor(p,s))continue;if(list.Count<2)list.Add(s);}
   return list;
  }
  private static string ExpectedGraph(RestaurantParty p,Sim actor,Sim target,RestaurantDiningSocialKind kind,RestaurantDiner a)
  {
   string position;bool mirror;if(!Position(actor,target,out position,out mirror))return null;
   bool bar=Bar(a);if(bar&&position=="Across")return null;
   if(Booth(kind)){if(position!="Side")return null;bar=false;}
   string result=kind==RestaurantDiningSocialKind.ThrowDrink?"":"Accept";
   string ages=kind==RestaurantDiningSocialKind.ThrowFood?Ages(actor,target):kind==RestaurantDiningSocialKind.Toast?"L"+(1+Observers(p,actor,target).Count):"";
   return RestaurantDiningSocialRules.Graph(Social(kind),position,mirror,bar,result,ages);
  }
  public static bool CanQueue(Sim actor,Sim target,RestaurantDiningSocialKind kind)
  {
   RestaurantParty p=RestaurantFlow.Find(actor);if(p==null||RestaurantFlow.Find(target)!=p||!RestaurantFlow.IsLive(p))return false;
   RestaurantDiner a=RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId),b=RestaurantFlow.Member(p,target.SimDescription.SimDescriptionId);
   if(a==null||b==null||a==b||a.Removed||b.Removed||!RestaurantNative.IsSeated(a)||!RestaurantNative.IsSeated(b))return false;
   if(p.Stage==RestaurantStage.Paid||p.Stage==RestaurantStage.Leaving||p.Receipt.Completed||p.DashStarted>=0||p.OriginalDiningState==RestaurantRules.CancelledState)return false;
   if(HasPendingFor(p,actor)||HasPendingFor(p,target))return false;
   bool adults=actor.SimDescription.TeenOrAbove&&target.SimDescription.TeenOrAbove;
   switch(kind){
    case RestaurantDiningSocialKind.BlowKiss:if(!adults||BlowKissKey==null)return false;break;
    case RestaurantDiningSocialKind.CaressHands:if(!adults||HoldHandsKey==null)return false;break;
    case RestaurantDiningSocialKind.Propose:if(!adults||ProposeKey==null)return false;break;
    case RestaurantDiningSocialKind.ThrowDrink:case RestaurantDiningSocialKind.Toast:if(!adults)return false;break;
    case RestaurantDiningSocialKind.Cuddle:if(!adults||!SharedDoubleSeat(a,b)||CuddleKey==null)return false;break;
    case RestaurantDiningSocialKind.LoveTalk:if(!adults||!SharedDoubleSeat(a,b)||WhisperKey==null)return false;break;
    case RestaurantDiningSocialKind.HotSmooch:if(!adults||!SharedDoubleSeat(a,b)||MakeOutKey==null)return false;break;
    case RestaurantDiningSocialKind.FeedBite:if(!adults||!a.Served||a.Eaten||ActionData.Get("Flirt")==null)return false;break;
    case RestaurantDiningSocialKind.StealBite:if(!adults||!b.Served||b.Eaten)return false;break;
    case RestaurantDiningSocialKind.ThrowFood:if(!actor.SimDescription.ChildOrAbove||!target.SimDescription.ChildOrAbove||!a.Served||a.Eaten)return false;break;
   }
   string graph=ExpectedGraph(p,actor,target,kind,a);return graph!=null&&GraphExists(graph);
  }
  public static bool Request(Sim actor,Sim target,RestaurantDiningSocialKind kind)
  {
   if(!CanQueue(actor,target,kind))return false;RestaurantParty p=RestaurantFlow.Find(actor);
   Pending q=new Pending{Party=p,Kind=kind,Actor=actor,Target=target,Generation=Bootstrap.Generation,Heartbeat=Bootstrap.Now};
   if(kind==RestaurantDiningSocialKind.Toast)q.Others=Observers(p,actor,target);
   Queue.Add(q);
   // Participants leave Eat/Water for the subqueue; the real plate is kept.
   RestaurantFlow.PauseForDiningSocial(p,actor,target);foreach(Sim o in q.Others)RestaurantFlow.PauseForDiningSocial(p,o,o);
   RestaurantDiagnostics.Event(p,"DINING_SOCIAL_QUEUED "+kind,RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId));return true;
  }

  // ---- Paired run from every participant's persistent Dining wait --------
  // Returns true only when the social ran to its confirmed end.
  public static bool TryRunPending(RestaurantParty party,RestaurantDiner diner,Sim sim,Validator current)
  {
   Pending p=Find(party,sim);if(p==null)return false;
   foreach(Sim s in Participants(p)){RestaurantDiner d=RestaurantFlow.Member(party,s.SimDescription.SimDescriptionId);if(d==null||!RestaurantNative.IsSeated(d)){Drop(p,"PARTICIPANT_NOT_SEATED");return false;}}
   if(sim!=p.Actor){
    // Receivers suspend menu/water and wait seated for the master.
    if(!p.Parked.Contains(sim))p.Parked.Add(sim);
    try{while(Live(p)&&current()){if(Bootstrap.Now-p.Heartbeat>5){Drop(p,"MASTER_GONE");break;}if(sim.WaitForExitReason(.5f,ExitReason.Default))break;}}
    finally{p.Parked.Remove(sim);}
    return p.Done;
   }
   if(p.Running)return false;
   while(Live(p)&&!AllParked(p)&&current()){
    p.Heartbeat=Bootstrap.Now;if(sim.WaitForExitReason(.5f,ExitReason.Default))return false;
    foreach(Sim s in Participants(p)){RestaurantDiner d=RestaurantFlow.Member(party,s.SimDescription.SimDescriptionId);if(d==null||!RestaurantNative.IsSeated(d)){Drop(p,"PARTICIPANT_LEFT_SEAT");return false;}}
   }
   if(!Live(p)||!AllParked(p)||!current())return false;
   p.Running=true;p.Heartbeat=Bootstrap.Now;bool ok=false;
   try{ok=Run(p,current);}finally{p.Done=true;Queue.Remove(p);}
   return ok;
  }
  private static List<Sim> Participants(Pending p){List<Sim> l=new List<Sim>{p.Actor,p.Target};l.AddRange(p.Others);return l;}
  private static bool AllParked(Pending p){if(!p.Parked.Contains(p.Target))return false;foreach(Sim o in p.Others)if(!p.Parked.Contains(o))return false;return true;}
  private static void Drop(Pending p,string reason){p.Done=true;Queue.Remove(p);RestaurantDiagnostics.Event(p.Party,"DINING_SOCIAL_DROPPED "+p.Kind+"; "+reason,null);}

  private static string Utensil(RestaurantDiner d)
  {
   // 7F1FCAC0:102F Find Utensil by Eat Type (101A): plate=fork, bowl=spoon.
   GameObject plate=d==null?null:d.Plate;if(plate==null)return "fork";
   string name=plate.GetType().Name+" "+plate.ToString();return name.IndexOf("Bowl",StringComparison.OrdinalIgnoreCase)>=0?"spoon":"fork";
  }
  private static bool Run(Pending p,Validator current)
  {
   Sim a=p.Actor,b=p.Target;RestaurantParty party=p.Party;
   RestaurantDiner master=RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId);
   string position;bool mirror;
   if(!Position(a,b,out position,out mirror)){RestaurantDiagnostics.Event(party,"DINING_SOCIAL_POSITION_INVALID "+p.Kind,master);return false;}
   bool bar=Bar(master),accepted=true;string nativeKey=null;SocialRule nativeRule=null;
   List<string> actors=new List<string>(),labels=new List<string>();uint[] watch=null;RestaurantScene.SocialEvent handler=null;
   List<string> phases=new List<string>{"Start"};
   Sim[] roles={b};string[] roleNames={"y"};
   switch(p.Kind){
    case RestaurantDiningSocialKind.BlowKiss:
    case RestaurantDiningSocialKind.CaressHands:
    case RestaurantDiningSocialKind.Propose:
    case RestaurantDiningSocialKind.Cuddle:case RestaurantDiningSocialKind.LoveTalk:case RestaurantDiningSocialKind.HotSmooch:
     nativeKey=p.Kind==RestaurantDiningSocialKind.BlowKiss?BlowKissKey:p.Kind==RestaurantDiningSocialKind.CaressHands?HoldHandsKey:p.Kind==RestaurantDiningSocialKind.Propose?ProposeKey:p.Kind==RestaurantDiningSocialKind.Cuddle?CuddleKey:p.Kind==RestaurantDiningSocialKind.LoveTalk?WhisperKey:MakeOutKey;
     if(Booth(p.Kind)){bar=false;if(position!="Side")return false;}
     nativeRule=BeginNative(a,b,nativeKey);if(nativeRule==null)return false;accepted=nativeRule.LHS.IsSocialAccepted();
     if(p.Kind==RestaurantDiningSocialKind.CaressHands&&accepted){
      int previous=0;
      for(int i=0;i<RestaurantDiningSocialRules.HoldHandsLoops;i++){int v;do{v=RestaurantDiningSocialRules.HoldHandsCandidate(RandomUtil.GetInt(0,2));}while(RestaurantDiningSocialRules.HoldHandsRepeat(previous,v));phases.Add("Loop"+v+"A");previous=v;} // never equal to the previous loop
      phases.Add("End");
     }
     if(p.Kind==RestaurantDiningSocialKind.Cuddle&&accepted){for(int i=0;i<RestaurantDiningSocialRules.HoldHandsLoops;i++)phases.Add("Loop"+RestaurantDiningSocialRules.HoldHandsCandidate(RandomUtil.GetInt(0,2))+"A");phases.Add("End");}
     if(p.Kind==RestaurantDiningSocialKind.LoveTalk&&accepted)phases.Add("Loop1A");
     if(p.Kind==RestaurantDiningSocialKind.Propose){
      bool rej=!accepted;
      if(accepted){actors.AddRange(new string[]{"boxHand","boxTable","boxTarget","ringR","ringL"});labels.AddRange(new string[]{"RestaurantRingBox","RestaurantRingBox","RestaurantRingBox","RestaurantRing","RestaurantRing"});}
      else{actors.AddRange(new string[]{"boxHand","boxHand2","boxTable"});labels.AddRange(new string[]{"RestaurantRingBox","RestaurantRingBox","RestaurantRingBox"});}
      watch=new uint[]{101,102,103,104,201,202,301,302,401};
      handler=delegate(RestaurantScene s,uint id){
       if(id==101)s.ShowInHand("boxHand",mirror);
       else if(id==102){s.HideProp("boxHand");s.ShowAtOrigin("boxTable");}
       else if(id==103&&rej){s.HideProp("boxTable");s.ShowInHand("boxHand2",mirror);}
       else if(id==104&&rej)s.HideProp("boxHand2");
       else if(id==201&&!rej){s.HideProp("boxTable");s.ShowInHandOf(b,"boxTarget",!mirror);}
       else if(id==301&&!rej)s.ShowInHandOf(b,"ringR",mirror);
       else if(id==202&&!rej)s.HideProp("boxTarget");
       else if(id==401&&!rej)s.ShowInHandOf(b,"ringL",!mirror);
       else if(id==302&&!rej)s.HideProp("ringR");
      };
     }
     break;
    case RestaurantDiningSocialKind.ThrowDrink:
     actors.Add("tumbler");labels.Add("RestaurantTumbler");watch=new uint[]{101,102};
     handler=delegate(RestaurantScene s,uint id){if(id==101)s.ShowInHand("tumbler",mirror);else if(id==102)s.HideProp("tumbler");};break;
    case RestaurantDiningSocialKind.FeedBite:
    case RestaurantDiningSocialKind.StealBite:{
     bool feed=p.Kind==RestaurantDiningSocialKind.FeedBite;
     accepted=feed?NativeAccepts(a,b,"Flirt"):RestaurantDiningSocialRules.StealAccepted(Liking(b,a),Mood(b),Neat(b));
     string utensil=Utensil(master);actors.AddRange(new string[]{"fork","spoon"});labels.AddRange(new string[]{"RestaurantFork","RestaurantSpoonEat"});watch=new uint[]{101,102};
     handler=delegate(RestaurantScene s,uint id){if(id==101)s.ShowInHand(utensil,mirror);else if(id==102)s.HideProp(utensil);};break;}
    case RestaurantDiningSocialKind.Toast:{
     int l=Liking(b,a);accepted=RestaurantDiningSocialRules.ToastAccepted(l,l,Mood(b),Nice(b));
     List<Sim> sims=new List<Sim>{b};sims.AddRange(p.Others);roles=sims.ToArray();
     string[] names={"y","z","w"};roleNames=new string[roles.Length];for(int i=0;i<roles.Length;i++)roleNames[i]=names[i];
     actors.Add("fluteX");labels.Add("RestaurantFlute");for(int i=0;i<roles.Length;i++){actors.Add("flute"+names[i].ToUpper());labels.Add("RestaurantFlute");}
     bool toasterShown=false,toasterHidden=false;Sim[] listeners=roles;
     watch=new uint[]{101,102};
     // Toaster 101 @1000 ms precedes the listeners' 101 @1800 ms; its 102 @7833
     // precedes theirs @8034 ms (original listen start/loop1/loop2/stop).
     handler=delegate(RestaurantScene s,uint id){
      if(id==101){if(!toasterShown){toasterShown=true;s.ShowInHand("fluteX",mirror);}else for(int i=0;i<listeners.Length;i++){GameObject f=s.Prop("flute"+names[i].ToUpper());if(f!=null&&f.Parent==null)s.ShowInHandOf(listeners[i],"flute"+names[i].ToUpper(),false);}}
      else if(id==102){if(!toasterHidden){toasterHidden=true;s.HideProp("fluteX");}else for(int i=0;i<listeners.Length;i++)s.HideProp("flute"+names[i].ToUpper());}
     };break;}
    default:
     accepted=RestaurantDiningSocialRules.ThrowFoodAccepted(Liking(b,a),Mood(b),Neat(b));break;
   }
   string result=p.Kind==RestaurantDiningSocialKind.ThrowDrink?"":accepted?"Accept":"Reject";
   string ages=p.Kind==RestaurantDiningSocialKind.ThrowFood?Ages(a,b):p.Kind==RestaurantDiningSocialKind.Toast?"L"+roles.Length:"";
   string graph=RestaurantDiningSocialRules.Graph(Social(p.Kind),position,mirror,bar,result,ages);
   RestaurantDiagnostics.Event(party,"DINING_SOCIAL_RUN "+graph,master);
   bool done;
   using(RestaurantScene scene=new RestaurantScene(a,party,delegate{if(!current()||!Live(p))return false;foreach(Sim s in roles){RestaurantDiner d=RestaurantFlow.Member(party,s.SimDescription.SimDescriptionId);if(d==null||!RestaurantNative.IsSeated(d))return false;}return true;})){
    done=scene.DiningSocialGroup(graph,roles,roleNames,actors.ToArray(),labels.ToArray(),watch,handler,phases.ToArray());
   }
   if(!done)return false;
   // Effects exactly once, after the original action completed.
   string name=OFBLocalization.Text(p.Kind==RestaurantDiningSocialKind.BlowKiss?"Soplar beso":p.Kind==RestaurantDiningSocialKind.CaressHands?"Acariciar manos":p.Kind==RestaurantDiningSocialKind.Cuddle?"Acurrucarse":p.Kind==RestaurantDiningSocialKind.LoveTalk?"Charla amorosa":p.Kind==RestaurantDiningSocialKind.HotSmooch?"Besuqueo ardiente":"Compromiso por sorpresa");
   switch(p.Kind){
    case RestaurantDiningSocialKind.BlowKiss:case RestaurantDiningSocialKind.CaressHands:case RestaurantDiningSocialKind.Propose:
    case RestaurantDiningSocialKind.Cuddle:case RestaurantDiningSocialKind.LoveTalk:case RestaurantDiningSocialKind.HotSmooch:FinishNative(a,b,nativeKey,nativeRule,name);break;
    case RestaurantDiningSocialKind.ThrowDrink:Apply(a,b,RestaurantDiningSocialRules.ThrowDrinkEffect);break;
    case RestaurantDiningSocialKind.FeedBite:Apply(a,b,accepted?RestaurantDiningSocialRules.FeedAccept:RestaurantDiningSocialRules.FeedReject);break;
    case RestaurantDiningSocialKind.StealBite:Apply(a,b,accepted?RestaurantDiningSocialRules.StealAccept:RestaurantDiningSocialRules.StealReject);break;
    case RestaurantDiningSocialKind.Toast:{
     Apply(a,b,accepted?RestaurantDiningSocialRules.ToastAccept:RestaurantDiningSocialRules.ToastReject);
     int[] obs=accepted?RestaurantDiningSocialRules.ToastObserverAccept:RestaurantDiningSocialRules.ToastObserverReject;
     foreach(Sim o in p.Others){SocialMotive(o,obs[0]);Relate(o,b,RestaurantDiningSocialRules.ObserverRelationship(obs));}
     break;}
    default:Apply(a,b,accepted?RestaurantDiningSocialRules.ThrowFoodAccept:RestaurantDiningSocialRules.ThrowFoodReject);break;
   }
   RestaurantDiagnostics.Event(party,"DINING_SOCIAL_DONE "+graph+"; accepted="+accepted,master);return true;
  }

  // ---- Pie menu on the other diner (TS2 TTAs 7F1FCAC0:0080) ---------------
  public static readonly RestaurantDiningSocialKind[] Kinds={RestaurantDiningSocialKind.BlowKiss,RestaurantDiningSocialKind.ThrowDrink,RestaurantDiningSocialKind.FeedBite,RestaurantDiningSocialKind.StealBite,RestaurantDiningSocialKind.Propose,RestaurantDiningSocialKind.CaressHands,RestaurantDiningSocialKind.Toast,RestaurantDiningSocialKind.ThrowFood,RestaurantDiningSocialKind.Cuddle,RestaurantDiningSocialKind.LoveTalk,RestaurantDiningSocialKind.HotSmooch};
  public static void Bind(GameObject obj)
  {
   Sim sim=obj as Sim;if(sim==null)return;
   // RemoveInteractionByType removes one match per call: clear every copy.
   if(sim.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(sim.Interactions))if(pair!=null&&pair.InteractionDefinition is RestaurantDiningSocialInteraction.Definition)sim.RemoveInteractionByType(new RestaurantDiningSocialInteraction.Definition());
   foreach(RestaurantDiningSocialKind kind in Kinds)sim.AddInteraction(new RestaurantDiningSocialInteraction.Definition(kind));
  }
 }

 public sealed class RestaurantDiningSocialInteraction:ImmediateInteraction<Sim,Sim>
 {
  [DoesntRequireTuning]
  public sealed class Definition:ImmediateInteractionDefinition<Sim,Sim,RestaurantDiningSocialInteraction>
  {
   public RestaurantDiningSocialKind Kind;public Definition(){}public Definition(RestaurantDiningSocialKind kind){Kind=kind;}
   public override string[] GetPath(bool female)
   {
    switch(Kind){
     case RestaurantDiningSocialKind.BlowKiss:return new string[]{OFBLocalization.Text("Besar...")};
     case RestaurantDiningSocialKind.ThrowDrink:return new string[]{OFBLocalization.Text("Irritar...")};
     case RestaurantDiningSocialKind.FeedBite:case RestaurantDiningSocialKind.CaressHands:return new string[]{OFBLocalization.Text("Coquetear...")};
     case RestaurantDiningSocialKind.Propose:return new string[]{OFBLocalization.Text("Proponer...")};
     case RestaurantDiningSocialKind.Toast:return new string[]{OFBLocalization.Text("Entretener...")};
     case RestaurantDiningSocialKind.Cuddle:case RestaurantDiningSocialKind.LoveTalk:case RestaurantDiningSocialKind.HotSmooch:return new string[0];
     default:return new string[]{OFBLocalization.Text("Jugar...")};
    }
   }
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p)
   {
    switch(Kind){
     case RestaurantDiningSocialKind.BlowKiss:return OFBLocalization.Text("Soplar beso");
     case RestaurantDiningSocialKind.ThrowDrink:return OFBLocalization.Text("Arrojar la bebida");
     case RestaurantDiningSocialKind.FeedBite:return OFBLocalization.Text("Dar un bocadito");
     case RestaurantDiningSocialKind.StealBite:return OFBLocalization.Text("Robar un bocadito");
     case RestaurantDiningSocialKind.Propose:return OFBLocalization.Text("Compromiso por sorpresa");
     case RestaurantDiningSocialKind.CaressHands:return OFBLocalization.Text("Acariciar manos");
     case RestaurantDiningSocialKind.Toast:return OFBLocalization.Text("Brindar");
     case RestaurantDiningSocialKind.Cuddle:return OFBLocalization.Text("Acurrucarse");
     case RestaurantDiningSocialKind.LoveTalk:return OFBLocalization.Text("Charla amorosa");
     case RestaurantDiningSocialKind.HotSmooch:return OFBLocalization.Text("Besuqueo ardiente");
     default:return OFBLocalization.Text("Arrojar la comida");
    }
   }
   protected override bool Test(Sim a,Sim t,bool autonomous,ref GreyedOutTooltipCallback tooltip)
   {return !autonomous&&Bootstrap.Ready&&a!=null&&t!=null&&a!=t&&RestaurantDiningSocials.CanQueue(a,t,Kind);}
  }
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null)return false;
   try{return RestaurantDiningSocials.Request(Actor,Target,d.Kind);}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("RestaurantDiningSocial",ex);return false;}
  }
 }
}
