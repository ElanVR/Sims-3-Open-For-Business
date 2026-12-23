using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Original station CT - Event - All Anims events, translated explicitly.
 // No object creation, animation request or simulation yield occurs inside
 // a synchronous SACS event. Every accessory belongs to this scene only.
 internal sealed class WorkbenchSceneProps:IDisposable
 {
  private readonly Sim Actor;private readonly OFBWorkbench Station;private readonly int Generation=Bootstrap.Generation;
  private readonly Dictionary<string,BusinessAnimationProp> Props=new Dictionary<string,BusinessAnimationProp>();
  private bool Disposed,ToyMaterialVisible;public bool Failed;
  public WorkbenchSceneProps(Sim actor,OFBWorkbench station){Actor=actor;Station=station;}
  private bool Live{get{return !Disposed&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&Station!=null&&!Station.HasBeenDestroyed&&Station.Worker==Actor;}}
  private void Create(string role,string name)
  {
   if(!Live)throw new InvalidOperationException("Craft accessory scene expired");BusinessAnimationProp prop=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+name,ProductVersion.BaseGame)as BusinessAnimationProp;if(prop==null)throw new InvalidOperationException("Craft accessory factory: "+name);bool owned=false;try{if(!Live||prop.HasBeenDestroyed)throw new InvalidOperationException("Craft accessory factory expired");Props.Add(role,prop);owned=true;prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();}finally{if(!owned&&!prop.HasBeenDestroyed)prop.Destroy();}
  }
  public void Prepare(StateMachineClient driver,bool resume)
  {
   if(Station.Kind==WorkbenchKind.Toys){int recipe=Station.Order.RecipeId;string color=recipe==1?"Brick":recipe==2||recipe==5?"Wood":"Plastic";Create("toolRight","WorkbenchHammer");Create("materialRaw","WorkbenchToyRaw"+color);Create("materialWork","WorkbenchToyWork"+color);}
   else if(Station.Kind==WorkbenchKind.Flowers){Create("toolRight","WorkbenchFlowerBundle");Create("materialWork","WorkbenchFlowerWork");}
   else{Create("toolRight","WorkbenchScrewdriver");Create("toolLeft","WorkbenchWrench");Create("materialRaw","WorkbenchRobotRaw");Create("materialWork","WorkbenchRobotRaw");}
   foreach(KeyValuePair<string,BusinessAnimationProp> pair in Props){driver.SetActor(pair.Key,pair.Value);if(pair.Key.StartsWith("material",StringComparison.Ordinal)){int slot=pair.Key=="materialRaw"?11:10;if(!pair.Value.ParentToSlot(Station,(Slot)ResourceUtils.HashString32("ContainmentSlot_"+slot)))throw new InvalidOperationException("Craft material slot unavailable");}}
   foreach(int value in new[]{100,101,102,103,110,120,200,202,203,204,205,206}){int id=value;driver.AddPersistentSynchronousScriptEventHandler((uint)id,delegate(StateMachineClient sm,IEvent e){Event(id);});}
   if(resume){if(Station.Kind==WorkbenchKind.Toys){ToyMaterialVisible=true;RefreshMaterial();}else Show("materialWork",true);}
  }
  private void Hand(string role,bool left)
  {
   BusinessAnimationProp prop;if(!Live||!Props.TryGetValue(role,out prop)||prop.HasBeenDestroyed){Failed=true;return;}Slot slot=left?Sim.ContainmentSlots.LeftHand:Sim.ContainmentSlots.RightHand;IGameObject held=Actor.GetContainedObject(slot);
   if(held!=null&&held!=prop||prop.Parent!=Actor&&!prop.ParentToSlot(Actor,slot)){Failed=true;return;}prop.SetHiddenFlags(HiddenFlags.Nothing);
  }
  private void Show(string role,bool visible)
  {BusinessAnimationProp prop;if(Props.TryGetValue(role,out prop)&&prop!=null&&!prop.HasBeenDestroyed)prop.SetHiddenFlags(visible?HiddenFlags.Nothing:HiddenFlags.Everything);}
  private void HideHand(string role)
  {BusinessAnimationProp prop;if(Props.TryGetValue(role,out prop)&&prop!=null&&!prop.HasBeenDestroyed){Show(role,false);if(prop.Parent==Actor)prop.UnParent();}}
  private void Event(int id)
  {
   if(!Live)return;
   if(Station.Kind==WorkbenchKind.Toys){if(id==101){ToyMaterialVisible=true;RefreshMaterial();}else if(id==110)Hand("toolRight",false);else if(id==120)HideHand("toolRight");}
   else if(Station.Kind==WorkbenchKind.Flowers){if(id==100)Hand("toolRight",false);else if(id==101)HideHand("toolRight");else if(id==200)Show("materialWork",true);}
   else{if(id==101)Show("materialRaw",true);else if(id==102)Show("materialRaw",false);else if(id==103)Show("materialWork",true);else if(id==203)Hand("toolLeft",true);else if(id==204)Hand("toolRight",false);else if(id==205)HideHand("toolLeft");else if(id==206)HideHand("toolRight");}
   Bootstrap.Trace("CRAFT_PROP_EVENT; station="+Station.ObjectId+"; event="+id+"; failed="+Failed);
  }
  public void RefreshMaterial()
  {if(!Live||Station.Kind!=WorkbenchKind.Toys||!ToyMaterialVisible||Station.Order==null)return;bool work=Station.Order.Progress>=40;Show("materialRaw",!work);Show("materialWork",work);}
  public void Complete(){ToyMaterialVisible=false;Show("materialRaw",false);Show("materialWork",false);}
  public void Next(){ToyMaterialVisible=false;Show("materialRaw",false);Show("materialWork",false);}
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;foreach(BusinessAnimationProp prop in Props.Values)if(prop!=null&&!prop.HasBeenDestroyed){try{if(prop.Parent!=null)prop.UnParent();}finally{prop.Destroy();}}Props.Clear();
  }
 }
}
