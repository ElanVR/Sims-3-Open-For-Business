using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.SimIFace.SACS;

namespace Elanvr.OpenForBusiness
{
 // Original particle effects of one scene (resource elanvrofb_effects). The scene
 // owns them: whatever way it ends, Dispose leaves no cloud floating behind.
 [Persistable(false)]internal sealed class SceneEffects:IDisposable
 {
  internal const string Prefix="elanvrofb_";
  // Clip event that starts each effect (the next number stops it), the actor of the
  // graph that carries it and its slot; None = the object's own origin. Same table as
  // tools/build_effects_0413.py, which already turns each effect into the slot's axes.
  internal sealed class Cue
  {
   internal readonly uint Id;internal readonly string Name,Actor;internal readonly Slot Slot;
   internal Cue(uint id,string name,string actor,Slot slot){Id=id;Name=name;Actor=actor;Slot=slot;}
   // Original effect point of a converted object, declared in its slots (build_effect_slots_0413).
   internal Cue(uint id,string name,string actor,string slot):this(id,name,actor,Point(slot)){}
  }
  internal static readonly Cue[] Cues={
   new Cue(52000,"c_ep3_salonchair_puff","x",Sim.FXJoints.Head),
   new Cue(52002,"c_ep3_salonchair_hair","x",Sim.FXJoints.Head),
   new Cue(52004,"c_ep3_salonchairhairbrushoff","chair","slot_chairsalon_hairbrushaway_fx"),
   new Cue(52010,"c_ep3_sellmanipulate","x",Sim.FXJoints.Head),
   new Cue(52012,"c_ep3_sellpops","y",Sim.FXJoints.Head),
   new Cue(52014,"c_ep3_sellpopsaccept","y",Sim.FXJoints.Head),
   new Cue(52020,"c_ep3_lemonsqueezeleft","x",Sim.FXJoints.LeftHand),
   new Cue(52022,"c_ep3_lemonsqueezeright","x",Sim.FXJoints.RightHand),
   new Cue(52024,"c_ep3_lemonsqueezerhand","x",Sim.FXJoints.RightHand),
   new Cue(52026,"c_ep3_sugarpour","stand","slot_lemonadestand_sugar_fx"),
   new Cue(52028,"c_ep3_lemonadepour","stand","slot_lemonadestand_pitcher_fx"),
   new Cue(52030,"c_ep3_lemonsqueezerchild","x",Sim.FXJoints.RightHand),
   new Cue(52032,"c_ep3_lemonadepourchild","stand","slot_lemonadestand_pitcher_fx"),
   new Cue(52034,"c_ep3_pitcherslices","stand","slot_lemonadestand_misc_fx"),
   new Cue(52040,"c_ep3_wigglerhead","product","slot_waterwiggler_head_fx"),
   new Cue(52042,"c_ep3_wigglerheadsplash","product","slot_waterwiggler_splash_fx"),
   new Cue(52044,"c_ep3_wigglersplash","x",Sim.FXJoints.Pelvis),
   new Cue(52046,"c_ep3_wigglerheaddrips","x",Sim.FXJoints.Head),
   new Cue(52048,"c_ep3_wigglerheaddripsadult","x",Sim.FXJoints.Head),
   new Cue(52050,"c_ep3_cthrowupfx","x",Sim.FXJoints.Head),
   new Cue(52052,"c_starsringchild","x",Sim.FXJoints.Head),
   new Cue(52054,"c_starsringtoddler","x",Sim.FXJoints.Head),
   new Cue(52060,"c_ep3_lightningfx","flyer","slot_kiteflyer_lightning_fx"),
   new Cue(52062,"c_ep3_lightningkite","flyer","slot_kiteflyer_lightning_fx"),
   new Cue(52064,"c_ep3_kite2ash","flyer","slot_kiteflyer_lightning_fx"),
   new Cue(52070,"c_ep3_robosuction","robot","slot_robotroverclean_clean_fx"),
   new Cue(52072,"c_ep3_roboclean","robot","slot_robotroverclean_clean_fx"),
   new Cue(52074,"c_ep3_robosniff","robot","slot_robotroverclean_clean_fx"),
   new Cue(52076,"c_ep3_robospew","robot","slot_robotroverclean_clean_fx"),
   new Cue(52080,"c_ep3_hydrowater","robot","slot_robotroverhydro_shooter_fx"),
   new Cue(52082,"c_ep3_hydrowater1","robot","slot_robotroverhydro_shooter_fx"),
   new Cue(52084,"c_ep3_hydrowatermalfunction","robot","slot_robotroverhydro_shooter_fx"),
   new Cue(52090,"c_ep3_toybenchredsiren","station","slot_toybench_warning_fx"),
   new Cue(52092,"c_ep3_servopowerup","x",Sim.FXJoints.Pelvis),
   new Cue(52094,"c_ep3_servopoweruphead","x",Sim.FXJoints.Head)};
  internal static Slot Point(string name){return (Slot)ResourceUtils.HashString32(name);}
  internal delegate GameObject Role(string actor);
  private readonly Dictionary<string,VisualEffect> Live=new Dictionary<string,VisualEffect>();
  private bool Disposed;
  internal int Count{get{return Live.Count;}}
  // Listens to the effect events of the clips; role finds the actor, or null when the
  // scene does not use it. Reads the actor when the event fires, not when binding.
  internal void Bind(StateMachineClient driver,string actors,Role role)
  {
   foreach(Cue each in Cues){
    if((","+actors+",").IndexOf(","+each.Actor+",",StringComparison.Ordinal)<0)continue;
    Cue cue=each;
    driver.AddPersistentSynchronousScriptEventHandler(cue.Id,delegate(StateMachineClient d,IEvent e){if(!Disposed)Show(cue,role(cue.Actor));});
    driver.AddPersistentSynchronousScriptEventHandler(cue.Id+1,delegate(StateMachineClient d,IEvent e){Stop(cue.Name);});
   }
  }
  internal bool Show(Cue cue,GameObject owner)
  {
   if(owner==null||owner.HasBeenDestroyed)return false;
   return Attach(cue.Name,owner,cue.Slot);
  }
  internal bool Attach(string name,GameObject owner,Slot slot)
  {
   if(Disposed||owner==null||owner.HasBeenDestroyed)return false;
   return Begin(name,delegate(VisualEffect fx){return fx.ParentTo(owner,slot);});
  }
  // Keeps a lasting effect of an object on or off; repeating the same state changes nothing.
  internal void Keep(string name,GameObject owner,string point,bool on)
  {string id="c_ep3_"+name;if(!on)Stop(id);else if(!Live.ContainsKey(id))Attach(id,owner,Point(point));}
  internal bool Place(string name,Vector3 position,Vector3 forward)
  {
   if(Disposed)return false;
   return Begin(name,delegate(VisualEffect fx){fx.SetPosAndOrient(position,forward,Vector3.UnitY);return true;});
  }
  private delegate bool Anchor(VisualEffect fx);
  // Effects are decoration: a missing one is traced and never stops the scene.
  private bool Begin(string name,Anchor anchor)
  {
   Stop(name);VisualEffect fx=null;
   try{
    fx=VisualEffect.Create(Prefix+name);
    if(fx!=null&&anchor(fx)&&fx.Start()){Live[name]=fx;Bootstrap.Trace("SCENE_FX_START; "+name);return true;}
    Bootstrap.Trace("SCENE_FX_MISSING; "+name+"; created="+(fx!=null));
   }catch(ResetException){Release(fx);throw;}catch(Exception ex){Bootstrap.Trace("SCENE_FX_ERROR; "+name+"; "+ex.Message);}
   Release(fx);return false;
  }
  // Soft stop, as in the original clips: no new particles, the live ones fade out.
  internal void Stop(string name)
  {VisualEffect fx;if(!Live.TryGetValue(name,out fx))return;Live.Remove(name);Release(fx);Bootstrap.Trace("SCENE_FX_STOP; "+name);}
  private static void Release(VisualEffect fx)
  {if(fx==null)return;try{fx.Stop();}finally{fx.Dispose();}}
  public void Dispose()
  {if(Disposed)return;Disposed=true;foreach(string name in new List<string>(Live.Keys))try{Stop(name);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("SCENE_FX_ERROR; "+name+"; "+ex.Message);}}
 }
}
