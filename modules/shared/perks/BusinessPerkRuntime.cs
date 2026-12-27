using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;
using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.DreamsAndPromises;using Sims3.Gameplay.Socializing;using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Only native completed promised wishes feed this separate currency. Neither
 // lifetime happiness nor unpromised condition-satisfied events are consumed.
 public static class BusinessPerkRuntime
 {
  public const ulong MoodGuid=0xD0FC033000000001UL;
  private static readonly List<EventListener> Listeners=new List<EventListener>();
  private static readonly List<WeakReference> Wishes=new List<WeakReference>();
  private static bool Relating;
  public static readonly CommodityKind[] Motives={CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Fun,CommodityKind.Social,CommodityKind.Hygiene};
  public static int Level(Sim sim,PerkTrack track){return sim==null||sim.SimDescription==null?0:Registry.Talents(sim.SimDescription.SimDescriptionId).Perks[(int)track];}
  public static void Start()
  {
   Stop();RegisterMood();BusinessInfluence.Recover();
   foreach(TalentData t in new List<TalentData>(Registry.Data.Talents)){SimDescription d=SimDescription.Find(t.SimId);if(d!=null){Seed(d,t);RestoreBuff(d.CreatedSim);}}
   Listeners.Add(EventTracker.AddListener(EventTypeId.kPromisedDreamCompleted,Wish));
   Listeners.Add(EventTracker.AddListener(EventTypeId.kRelationshipChanged,RelationshipChanged));
   Listeners.Add(EventTracker.AddListener(EventTypeId.kRelationshipLTRChanged,RelationshipChanged));
  }
  public static void Stop(){foreach(EventListener listener in Listeners)EventTracker.RemoveListener(listener);Listeners.Clear();Wishes.Clear();Relating=false;}
  public static void RestoreBuff(Sim sim){if(sim==null||sim.BuffManager==null)return;TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);if(t.MoodBoostUntil>Bootstrap.Now){RegisterMood();if(!sim.BuffManager.HasElement((BuffNames)MoodGuid))sim.BuffManager.AddElement((BuffNames)MoodGuid,(float)(t.MoodBoostUntil-Bootstrap.Now),MoodAxis.Happy,Origin.None);}else if(sim.BuffManager.HasElement((BuffNames)MoodGuid))sim.BuffManager.RemoveElement((BuffNames)MoodGuid);}
  public static void RegisterMood()
  {
   if(BuffManager.BuffDictionary.ContainsKey(MoodGuid))return;
   Buff.BuffData info=new Buff.BuffData();info.mBuffGuid=(BuffNames)MoodGuid;info.mBuffName="ElanvrOFBPerkUp";info.mDescription="ElanvrOFBPerkUpDescription";
   info.mAvailabilityFlags=Sims3.SimIFace.CAS.CASAGSAvailabilityFlags.HumanAgeMask;info.mNeededTraitList=new List<TraitNames>();info.mIncreasedEffectivenessList=new List<SocialManager.SocialEffectiveness>();info.mReducedEffectivenessList=new List<SocialManager.SocialEffectiveness>();info.mFacialIdles=new string[0];
   info.mEffectValue=50;info.mTimeoutSimMinutes=180;info.mAxisEffected=MoodAxis.Happy;info.mProductVersion=ProductVersion.BaseGame;
   // Reuse a real positive native moodlet's icon, not a guessed resource name.
   foreach(BuffInstance native in BuffManager.BuffDictionary.Values)if(native!=null&&native.mBuff!=null&&native.mBuff.EffectValue>0){info.mThumbKey=native.mBuff.ThumbKey;info.mThumbString=native.mBuff.ThumbString;break;}
   BuffManager.BuffDictionary.Add(MoodGuid,new Buff(info).CreateBuffInstance());
  }
  private static ListenerAction Wish(Event e)
  {
   DreamEvent dream=e as DreamEvent;Sim sim=e.Actor as Sim;
   if(!Bootstrap.Ready||dream==null||!dream.IsFullfilled||dream.ActiveDreamNode==null||sim==null||!sim.SimDescription.IsHuman||SeenWish(dream.ActiveDreamNode))return ListenerAction.Keep;
   Wishes.Add(new WeakReference(dream.ActiveDreamNode));TalentData state=Registry.Talents(sim.SimDescription.SimDescriptionId);int gain=OriginalPerkRules.WishInfluence(dream.ActiveDreamNode.AchievementPoints,state.Perks[(int)PerkTrack.Motivation]);
   state.InfluencePoints=Math.Min(Capacity(sim.SimDescription),Math.Max(0,state.InfluencePoints)+gain);
   Bootstrap.Trace("PERK_INFLUENCE_WISH; sim="+state.SimId+"; gain="+gain+"; points="+state.InfluencePoints);return ListenerAction.Keep;
  }
  private static bool SeenWish(ActiveDreamNode node){for(int n=Wishes.Count-1;n>=0;n--){object prior=Wishes[n].Target;if(prior==null)Wishes.RemoveAt(n);else if(Object.ReferenceEquals(prior,node))return true;}return false;}
  public static void Tick(){BusinessInfluence.Tick();foreach(TalentData state in new List<TalentData>(Registry.Data.Talents))if(state.ReputationSeeded&&state.Perks[(int)PerkTrack.Connections]>0){SimDescription d=SimDescription.Find(state.SimId);if(d!=null)foreach(Relationship r in new List<Relationship>(Relationship.GetRelationships(d)))Observe(d,r);}}
  public static int Capacity(SimDescription sim)
  {
   int friends=0;foreach(Relationship relation in Relationship.GetRelationships(sim))if(relation.AreFriendsOrRomantic()){SimDescription other=relation.GetOtherSimDescription(sim);if(other!=null&&other.IsHuman&&!other.IsDead)friends++;}
   return OriginalPerkRules.InfluenceCapacity(friends,Registry.Talents(sim.SimDescriptionId).Perks[(int)PerkTrack.Motivation]);
  }
  public static int Points(Sim sim){TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);t.InfluencePoints=Math.Max(0,Math.Min(Capacity(sim.SimDescription),t.InfluencePoints));return t.InfluencePoints;}
  public static bool Spend(Sim sim,int cost){if(cost<0||Points(sim)<cost)return false;Registry.Talents(sim.SimDescription.SimDescriptionId).InfluencePoints-=cost;return true;}
  public static void Refund(Sim sim,int cost){TalentData t=Registry.Talents(sim.SimDescription.SimDescriptionId);t.InfluencePoints=Math.Min(Capacity(sim.SimDescription),t.InfluencePoints+Math.Max(0,cost));}
  private static void Seed(SimDescription sim,TalentData state)
  {
   if(state.KnownRelationships==null)state.KnownRelationships=new List<ulong>();if(state.ReputationSeeded)return;
   // Existing acquaintances are never retroactively rewarded on installing,
   // loading or purchasing a perk. Persistent identities prevent revisit bonuses.
   foreach(Relationship r in Relationship.GetRelationships(sim)){SimDescription other=r.GetOtherSimDescription(sim);if(other!=null&&!Relationship.AreStrangers(sim,other)&&!state.KnownRelationships.Contains(other.SimDescriptionId))state.KnownRelationships.Add(other.SimDescriptionId);}
   state.ReputationSeeded=true;
  }
  public static void Acquired(SimDescription sim){if(sim==null)return;Seed(sim,Registry.Talents(sim.SimDescriptionId));}
  private static ListenerAction RelationshipChanged(Event e)
  {
   if(!Bootstrap.Ready||Relating)return ListenerAction.Keep;RelationshipEvent change=e as RelationshipEvent;
   if(change==null||change.Relationship==null)return ListenerAction.Keep;
   Sim actor=e.Actor as Sim;if(actor==null)return ListenerAction.Keep;
   Observe(actor.SimDescription,change.Relationship);SimDescription other=change.Relationship.GetOtherSimDescription(actor.SimDescription);if(other!=null)Observe(other,change.Relationship);return ListenerAction.Keep;
  }
  private static void Observe(SimDescription sim,Relationship r)
  {
   TalentData state=Registry.Talents(sim.SimDescriptionId);if(state.Perks[(int)PerkTrack.Connections]<1)return;
   if(!state.ReputationSeeded){Seed(sim,state);return;}SimDescription other=r.GetOtherSimDescription(sim);
   if(other==null||Relationship.AreStrangers(sim,other)||state.KnownRelationships.Contains(other.SimDescriptionId))return;
   state.KnownRelationships.Add(other.SimDescriptionId);int bonus=OriginalPerkRules.Reputation(state.Perks[(int)PerkTrack.Connections]);TalentData peer=Registry.Talents(other.SimDescriptionId);if(peer.ReputationSeeded&&peer.Perks[(int)PerkTrack.Connections]>0){if(!peer.KnownRelationships.Contains(sim.SimDescriptionId))peer.KnownRelationships.Add(sim.SimDescriptionId);bonus=Math.Max(bonus,OriginalPerkRules.Reputation(peer.Perks[(int)PerkTrack.Connections]));}Relating=true;try{r.LTR.UpdateLiking(bonus);}finally{Relating=false;}
   Bootstrap.Trace("PERK_REPUTATION; sim="+state.SimId+"; other="+other.SimDescriptionId+"; bonus="+bonus);
  }
  public static int Network(Sim actor,Sim target)
  {
   TalentData state=Registry.Talents(actor.SimDescription.SimDescriptionId);Seed(actor.SimDescription,state);int count=0,bonus=OriginalPerkRules.NetworkBonus(state.Perks[(int)PerkTrack.Connections]);
   if(bonus==0)return 0;
   foreach(Relationship r in new List<Relationship>(Relationship.GetRelationships(target.SimDescription))){SimDescription other=r.GetOtherSimDescription(target.SimDescription);
    if(other==null||other==actor.SimDescription||other.IsDead||!other.IsHuman||Relationship.AreStrangers(target.SimDescription,other)||!Relationship.AreStrangers(actor.SimDescription,other))continue;
    // Mark before creating the relation: native callbacks must not also grant
    // the passive reputation bonus to this explicitly rewarded introduction.
    if(!state.KnownRelationships.Contains(other.SimDescriptionId))state.KnownRelationships.Add(other.SimDescriptionId);
    TalentData peer=Registry.Talents(other.SimDescriptionId);if(peer.KnownRelationships==null)peer.KnownRelationships=new List<ulong>();if(!peer.KnownRelationships.Contains(actor.SimDescription.SimDescriptionId))peer.KnownRelationships.Add(actor.SimDescription.SimDescriptionId);
    Relationship linked=Relationship.Get(actor.SimDescription,other,true);if(linked!=null){linked.MakeAcquaintances();linked.LTR.UpdateLiking(bonus);count++;}
   }
   return count;
  }
  public static bool CanSocial(Sim a,Sim t,BusinessSocial.Mode mode)
  {
   if(a==null||t==null||a==t||a.LotCurrent==null||a.LotCurrent!=t.LotCurrent||!a.SimDescription.IsHuman||!a.SimDescription.TeenOrAbove||!t.SimDescription.ChildOrAbove||!t.SimDescription.IsHuman)return false;
   if(mode==BusinessSocial.Mode.Network)return Level(a,PerkTrack.Connections)>=3;
   if(mode==BusinessSocial.Mode.Encourage||mode==BusinessSocial.Mode.Speech){return Level(a,PerkTrack.Motivation)>=(mode==BusinessSocial.Mode.Speech?3:2);}
   return false;
  }
  public static bool AcceptsSocial(Sim actor,Sim target,BusinessSocial.Mode mode)
  {
   if(!CanSocial(actor,target,mode))return false;Relationship relation=Relationship.Get(actor,target,false);double liking=relation==null?0:relation.LTR.Liking;
   if(mode==BusinessSocial.Mode.Encourage)return liking>25;
   if(mode==BusinessSocial.Mode.Speech)return liking>0&&target.MoodManager.MoodValue>-20;
   return mode==BusinessSocial.Mode.Network&&liking>25&&target.MoodManager.MoodValue>-20;
  }
  public static bool CanPayMotives(Sim sim,int[] costs){for(int n=0;n<6;n++)if(costs[n]>0&&sim.Motives.GetValue(Motives[n])-costs[n]<=-100)return false;return true;}
  public static void Cost(Sim sim,int[] costs){for(int n=0;n<6;n++)if(costs[n]!=0)sim.Motives.SetValue(Motives[n],Math.Max(-100,sim.Motives.GetValue(Motives[n])-costs[n]));}
  public static void PrepareRemoval(){Stop();BusinessInfluence.PrepareRemoval();foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim.BuffManager!=null)sim.BuffManager.RemoveElement((BuffNames)MoodGuid);foreach(TalentData t in Registry.Data.Talents){t.BadgeBoostUntil=0;t.MoodBoostUntil=0;}}
  public static void Social(Sim actor,Sim target,BusinessSocial.Mode mode){Social(actor,target,mode,AcceptsSocial(actor,target,mode));}
  public static void Social(Sim actor,Sim target,BusinessSocial.Mode mode,bool accepted)
  {
   if(!CanSocial(actor,target,mode))return;
   EmployeeFeelings.Bond(actor,target,OriginalPerkRules.TalkRelationship(mode!=BusinessSocial.Mode.Network,accepted),mode==BusinessSocial.Mode.Network?OriginalPerkRules.NetworkSocial(accepted):0);
   if(!accepted){Bootstrap.Trace("PERK_SOCIAL_REJECTED; action="+mode+"; actor="+actor.SimDescription.SimDescriptionId+"; target="+target.SimDescription.SimDescriptionId);Bootstrap.Notify(actor,OFBLocalization.Text("{0} ha rechazado la sugerencia.",target.FullName),false);return;}
   if(mode==BusinessSocial.Mode.Network){int n=Network(actor,target);Bootstrap.Trace("PERK_NETWORK; actor="+actor.SimDescription.SimDescriptionId+"; target="+target.SimDescription.SimDescriptionId+"; added="+n+"; bonus="+OriginalPerkRules.NetworkBonus(Level(actor,PerkTrack.Connections)));Bootstrap.Notify(actor,OFBLocalization.Text("Has ampliado tu red con {0} contactos de {1}.",n,target.FullName),false);return;}
   if(mode==BusinessSocial.Mode.Encourage){RegisterMood();Registry.Talents(target.SimDescription.SimDescriptionId).MoodBoostUntil=Bootstrap.Now+180;target.BuffManager.AddElement((BuffNames)MoodGuid,180f,MoodAxis.Happy,Origin.None);Cost(actor,OriginalPerkRules.PerkUpCosts);}
   else if(mode==BusinessSocial.Mode.Speech){TalentData state=Registry.Talents(target.SimDescription.SimDescriptionId);state.BadgeBoostUntil=Bootstrap.Now+180;Cost(actor,OriginalPerkRules.SpeechCosts);}
   Bootstrap.Trace("PERK_SOCIAL; action="+mode+"; actor="+actor.ObjectId+"; target="+target.ObjectId);
  }
 }
}
