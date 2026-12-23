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
 // A session owns only its animation driver and temporary accessories. Goods
 // and funds remain with Market until every required phase has succeeded.
 public sealed class TradeAnimationSession:IDisposable
 {
  private StateMachineClient mDriver;
  private readonly List<BusinessAnimationProp> mProps=new List<BusinessAnimationProp>();
  private readonly int mGeneration=Bootstrap.Generation;
  private readonly Sim mCustomer,mCashier;
  private bool mFailed;
  private string mGraphName,mPhase="Enter";

  private readonly List<uint> mEvents=new List<uint>();

  private readonly double mBegan=Bootstrap.Now;
  private readonly List<string> mTimeline=new List<string>();
  private void Record(string source,string detail)
  {if(mTimeline.Count==64)mTimeline.RemoveAt(0);mTimeline.Add(source+":"+detail+"@"+(Bootstrap.Now-mBegan).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"["+mPhase+"]");}
  private TradeAnimationSession(Sim customer,Sim cashier){mCustomer=customer;mCashier=cashier;}
  public static void RecoverProps()
  {foreach(BusinessAnimationProp prop in Sims3.Gameplay.Queries.GetObjects<BusinessAnimationProp>())if(!prop.HasBeenDestroyed){if(prop.Parent!=null)prop.UnParent();prop.Destroy();}}
  private static bool Valid(Sim sim){return sim!=null&&!sim.HasBeenDestroyed&&!sim.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}
  public bool Ready{get{return !mFailed&&Bootstrap.Ready&&Bootstrap.Generation==mGeneration&&Valid(mCustomer)&&(mCashier==null||Valid(mCashier));}}
  private BusinessAnimationProp Prop(string kind)
  {
   BusinessAnimationProp prop=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBProp"+kind,ProductVersion.BaseGame) as BusinessAnimationProp;
   if(prop==null)throw new InvalidOperationException("No se pudo crear el accesorio de negocio: "+kind);
   mProps.Add(prop);prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();return prop;
  }
  private void Bind(string name,IHasScriptProxy actor){mDriver.SetActor(name,actor);}
  private void Enter(){mDriver.EnterState("x","Enter");if(mCashier!=null)mDriver.EnterState("y","Enter");}
  private void Show(BusinessAnimationProp prop,Sim sim,Slot slot,uint id)
  {
   Record("sync-script",id.ToString());
   if(!Ready||prop.HasBeenDestroyed||!prop.ParentToSlot(sim,slot)){mFailed=true;return;}
   prop.SetHiddenFlags(HiddenFlags.Nothing);mEvents.Add(id);
  }
  private void Hide(BusinessAnimationProp prop,uint id)
  {Record("sync-script",id.ToString());if(prop.HasBeenDestroyed){mFailed=true;return;}prop.SetHiddenFlags(HiddenFlags.Everything);if(prop.Parent!=null)prop.UnParent();mEvents.Add(id);}
  
  
  public static TradeAnimationSession Restock(Sim worker)
  {
   TradeAnimationSession session=new TradeAnimationSession(worker,null);
   try{
    if(worker.GetObjectInLeftHand()!=null||worker.GetObjectInRightHand()!=null)throw new InvalidOperationException("Las manos para reponer están ocupadas.");
    BusinessAnimationProp clipboard=session.Prop("Clipboard"),pen=session.Prop("Pen");
    session.mGraphName="ElanvrOFBRestockOriginal";session.mDriver=StateMachineClient.Acquire(worker,session.mGraphName);session.Bind("x",worker);session.Bind("clipboard",clipboard);session.Bind("pen",pen);
    // Original ANIM snapObjectRoot events: 101/102 pen, 103/104 pad.
    session.mDriver.AddPersistentSynchronousScriptEventHandler(101,delegate(StateMachineClient sm,IEvent e){session.Show(pen,worker,Sim.ContainmentSlots.RightHand,101);});
    session.mDriver.AddPersistentSynchronousScriptEventHandler(102,delegate(StateMachineClient sm,IEvent e){session.Hide(pen,102);});
    session.mDriver.AddPersistentSynchronousScriptEventHandler(103,delegate(StateMachineClient sm,IEvent e){session.Show(clipboard,worker,Sim.ContainmentSlots.LeftHand,103);});
    session.mDriver.AddPersistentSynchronousScriptEventHandler(104,delegate(StateMachineClient sm,IEvent e){session.Hide(clipboard,104);});
    session.Enter();return session;
   }catch{session.Dispose();throw;}
  }
  public bool RestockWork(int loops)
  {
   if(loops<1||loops>100)return false;
   for(int n=0;n<loops;n++)if(!Phase(BadgeServiceRules.LoopState(BadgeServiceRules.RestockVariant(Sims3.Gameplay.Core.RandomUtil.GetInt(0,12344)),n),true))return false;
   return Ready;
  }
  public static TradeAnimationSession CashierIdle(Sim worker)
  {
   TradeAnimationSession session=new TradeAnimationSession(worker,null);
   try{session.mGraphName="ElanvrOFBCashierIdle";session.mDriver=StateMachineClient.Acquire(worker,session.mGraphName);session.Bind("x",worker);session.Enter();return session;}
   catch{session.Dispose();throw;}
  }
  public bool Phase(string state,bool wait)
  {
   if(!Ready||mDriver==null)return false;
   mPhase=state;
   Record("request",state+(wait?" wait":" async"));
   mDriver.RequestState(wait,"x",state);
   Record("return",state);
   if(!Ready)Bootstrap.Trace("Trade animation stopped: phase="+state+"; generation="+mGeneration+"; failed="+mFailed);
   return Ready;
  }
  
  // Run the graph's real Stop nodes before disposing its handle. Reset alone
  // can discard queued transitions and leave the last held pose as a bridge
  // for the next interaction. This yielding method must not run in finally.
  public void Stop()
  {
   if(mDriver==null||!Bootstrap.Ready||Bootstrap.Generation!=mGeneration)return;
   try{
    mDriver.RequestState(true,mCashier==null?"x":null,"Exit");
   }catch(SacsErrorException ex){Bootstrap.Error("TradeAnimation.Exit",ex);}
  }
  public string EventSummary{get{return String.Join(",",mEvents.ConvertAll<string>(delegate(uint id){return id.ToString();}).ToArray())+"; graph="+mGraphName+"; phase="+mPhase+"; timeline="+String.Join("|",mTimeline.ToArray());}}
  public bool RestockEventsComplete{get{return Ready&&mEvents.Contains(101)&&mEvents.Contains(102)&&mEvents.Contains(103)&&mEvents.Contains(104);}}
  public void Dispose()
  {
   StateMachineClient driver=mDriver;mDriver=null;
   try{if(driver!=null)driver.Reset();}catch(SacsErrorException ex){Bootstrap.Error("TradeAnimation.Reset",ex);}
   finally{
    try{if(driver!=null)driver.Dispose();}
    finally{foreach(BusinessAnimationProp prop in mProps){if(prop.HasBeenDestroyed)continue;try{if(prop.Parent!=null)prop.UnParent();}finally{prop.Destroy();}}mProps.Clear();}
   }
  }
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public sealed class BusinessAnimationProp:GameObject
 {
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Accesorio de negocio");}
 }
}

