using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // The BuyWithRegister master acquires its native interaction driver. This
 // scene adopts that handle, binds both Sims and props, and releases it once.
 // Like the native TattooChair graph, one controlling actor requests each
 // object choreography. Both Sims and all props are parallel Play roots in
 // that phase; they do not independently enqueue the same phase twice.
 public sealed class CheckoutScene:IDisposable
 {
  private StateMachineClient mDriver;
  private readonly Sim mBuyer,mCashier;
  private readonly BusinessRegister mRegister;
  private BusinessAnimationProp mBuyerCash,mCashierCash;
  private bool mInitializationStarted;
  private readonly CheckoutCycle mCycle;
  private readonly int mGeneration=Bootstrap.Generation;
  private readonly List<BusinessAnimationProp> mProps=new List<BusinessAnimationProp>();
  private readonly List<uint> mCashEvents=new List<uint>();
  private readonly List<string> mTimeline=new List<string>();
  private readonly double mStarted=Bootstrap.Now;
  private bool mPropFailure,mMoneyFinished,mBuyerCashAttached,mCashierCashAttached;
  public string FailureDetail="";
  public string PhaseName="Enter";
  public readonly string GraphName;
  public StateMachineClient Driver{get{return mDriver;}}
  private static bool Valid(Sim sim){return sim!=null&&!sim.HasBeenDestroyed&&!sim.HasExitReason(ExitReason.Canceled|ExitReason.RouteFailed|ExitReason.SynchronizationFailed|ExitReason.InterruptionRequested);}
  public bool Ready{get{return Bootstrap.Ready&&mGeneration==Bootstrap.Generation&&Valid(mBuyer)&&Valid(mCashier)&&(mCycle==null||mCycle.OwnsVisit&&mCycle.SameBasket);}}
  private void Record(string text){Record(text,false);}
  private void Record(string text,bool checkpoint){if(mTimeline.Count==256)mTimeline.RemoveAt(0);mTimeline.Add(text+"@"+(Bootstrap.Now-mStarted).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture));CheckoutDiagnostics.Scene(mBuyer,text);if(checkpoint)Bootstrap.Trace("CHECKOUT_SCENE; buyer="+mBuyer.SimDescription.SimDescriptionId+"; graph="+GraphName+"; phase="+PhaseName+"; "+text);}
  private BusinessAnimationProp Cash()
  {
   BusinessAnimationProp prop=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBPropCash",ProductVersion.BaseGame) as BusinessAnimationProp;
   if(prop==null)throw new InvalidOperationException("No se pudo crear el billete del pago.");
   mProps.Add(prop);prop.SetHiddenFlags(HiddenFlags.Everything);prop.AddToWorld();return prop;
  }
  private bool AttachHiddenCash(BusinessAnimationProp prop,Sim actor,Slot slot,string name)
  {
   bool parented=Ready&&!prop.HasBeenDestroyed&&prop.ParentToSlot(actor,slot);
   Record("cash-preparent:"+name+"; parented="+parented,true);
   if(!parented){FailureDetail="cash-attach failed: "+name;mPropFailure=true;}
   return parented;
  }
  private void Show(BusinessAnimationProp prop,bool attached,uint id)
  {
   Record("cash:"+id);
   if(!Ready||prop.HasBeenDestroyed||!attached){FailureDetail="cash-show failed: "+id;mPropFailure=true;return;}
   // Parenting is prepared while both bills are hidden, before actor binding.
   // Visibility events never rebase a prop while its CLIP is playing.
   prop.SetHiddenFlags(HiddenFlags.Nothing);mCashEvents.Add(id);
  }
  private void Hide(BusinessAnimationProp prop,uint id)
  {
   Record("cash:"+id);if(prop.HasBeenDestroyed){FailureDetail="cash prop destroyed before event "+id;mPropFailure=true;return;}
   // Retain the prop's parent while its skeletal actor is still in the live
   // Money graph. Dispose detaches it after Exit and driver disposal.
   prop.SetHiddenFlags(HiddenFlags.Everything);mCashEvents.Add(id);
  }
  public CheckoutScene(Sim buyer,Sim cashier,BusinessRegister register,int badge)
   :this(buyer,cashier,register,badge,null){}
  public CheckoutScene(Sim buyer,Sim cashier,BusinessRegister register,int badge,CheckoutCycle cycle)
  {
   // Allocation and construction contain no native calls that can suspend.
   // Initialize runs on the fully constructed, cleanup-owned session.
   mBuyer=buyer;mCashier=cashier;mCycle=cycle;mRegister=register;
   GraphName="ElanvrOFBCheckout"+(badge>=1?"Trained":"Novice")+(buyer.SimDescription.Child?"Child":"");
  }
  public void Initialize(StateMachineClient driver)
  {
    if(mInitializationStarted)throw new InvalidOperationException("La escena de pago ya se inicializó.");
    mInitializationStarted=true;
    mDriver=driver;
    if(mDriver==null)throw new InvalidOperationException("SACS no asignó el controlador nativo de "+GraphName+".");
    if(!Ready||mRegister==null||mRegister.HasBeenDestroyed)throw new InvalidOperationException("La reserva o los actores ya no están disponibles.");
    Record("hands check",true);
    if(mBuyer.GetObjectInLeftHand()!=null||mCashier.GetObjectInRightHand()!=null)throw new InvalidOperationException("Una mano necesaria para pagar está ocupada.");
    Record("create customer cash begin",true);mBuyerCash=Cash();Record("create customer cash complete",true);
    Record("create cashier cash begin",true);mCashierCash=Cash();Record("create cashier cash complete",true);
    mBuyerCashAttached=AttachHiddenCash(mBuyerCash,mBuyer,Sim.ContainmentSlots.LeftHand,"customerCash");
    mCashierCashAttached=AttachHiddenCash(mCashierCash,mCashier,Sim.ContainmentSlots.RightHand,"cashierCash");
    ResourceKey key=new ResourceKey(ResourceUtils.HashString64(GraphName),0x02D5DF13,0);
    bool exists=World.ResourceExists(key);Record("adopt interaction graph="+GraphName+"; key="+key+"; resourceExists="+exists,true);
    if(!exists)throw new InvalidOperationException("No está disponible el recurso JAZZ de pago: "+GraphName+"; key="+key);
    Record("adopt interaction driver complete",true);
    if(!Ready)throw new InvalidOperationException("La escena se canceló al asignar el controlador.");
    // Observe events already delivered by the native client. Do not add
    // filters that change which actor completes its blocking request.
    mDriver.EventFired+=OnNativeEvent;
    Record("bind x",true);mDriver.SetActor("x",mBuyer);
    Record("bind y",true);mDriver.SetActor("y",mCashier);
    Record("bind register",true);mDriver.SetActor("register",mRegister);
    Record("bind customerCash",true);mDriver.SetActor("customerCash",mBuyerCash);
    Record("bind cashierCash",true);mDriver.SetActor("cashierCash",mCashierCash);
    Record("register original cash handlers",true);
    mDriver.AddPersistentSynchronousScriptEventHandler(201,OnCustomerCashShown);
    mDriver.AddPersistentSynchronousScriptEventHandler(202,OnCustomerCashHidden);
    mDriver.AddPersistentSynchronousScriptEventHandler(301,OnCashierCashShown);
    mDriver.AddPersistentSynchronousScriptEventHandler(302,OnCashierCashHidden);
    Record("enter x",true);mDriver.EnterState("x","Enter");
    Record("enter y",true);mDriver.EnterState("y","Enter");Record("initialized",true);
  }
  private void OnNativeEvent(StateMachineClient sm,IEvent ev){if(ev!=null&&(ev.EventSubType==3||ev.EventSubType==5||ev.EventSubType==8||ev.EventSubType==9||ev.EventSubType==11))Record("native-event:"+ev.EventSubType+":"+ev.EventId+":"+ev.EventMessage);}
  private void OnCustomerCashShown(StateMachineClient sm,IEvent e){Show(mBuyerCash,mBuyerCashAttached,201);}
  private void OnCustomerCashHidden(StateMachineClient sm,IEvent e){Hide(mBuyerCash,202);}
  private void OnCashierCashShown(StateMachineClient sm,IEvent e){Show(mCashierCash,mCashierCashAttached,301);}
  private void OnCashierCashHidden(StateMachineClient sm,IEvent e){Hide(mCashierCash,302);}
  public bool Play(string state)
  {
   if(!Ready||mDriver==null)return false;
   PhaseName=state;Record("request:x:"+state,true);
   mDriver.RequestState(true,"x",state);
   mDriver.FlushEventQueue();Record("native-return:"+state+"; ready="+Ready+"; buyerExit="+mBuyer.ExitReason+"; cashierExit="+mCashier.ExitReason,true);
   if(state=="Money"){
    // TS2's 201/202/301/302 show/hide the cash accessories. They are not its
    // budget transfer, nor part of TS3's native request completion contract.
    // A normal blocking return plus live actors/ticket completes this phase;
    // Market validates the real merchandise, funds and receipt separately.
    mMoneyFinished=Ready;
    Record("Money native request complete; ready="+Ready+"; visualCashComplete="+CashComplete+"; missing="+MissingCash+"; propFailure="+mPropFailure,true);
   }
   return Ready;
  }
  private bool CashComplete{get{return mCashEvents.Contains(201)&&mCashEvents.Contains(202)&&mCashEvents.Contains(301)&&mCashEvents.Contains(302);}}
  private string MissingCash{get{List<string> missing=new List<string>();foreach(uint id in new uint[]{201,202,301,302})if(!mCashEvents.Contains(id))missing.Add(id.ToString());return String.Join(",",missing.ToArray());}}
  public bool MoneyFinished{get{return Ready&&mMoneyFinished;}}
  public void Stop()
  {
   if(mDriver==null||!Bootstrap.Ready||mGeneration!=Bootstrap.Generation)return;
   PhaseName="Exit";Record("stop",true);
   mDriver.RequestState(true,"x","Exit");
  }
  public string Evidence{get{return "graph="+GraphName+"; phase="+PhaseName+"; cash="+String.Join(",",mCashEvents.ConvertAll<string>(delegate(uint id){return id.ToString();}).ToArray())+"; missing="+MissingCash+"; visualCashComplete="+CashComplete+"; propFailure="+mPropFailure+"; moneyFinished="+mMoneyFinished+"; failure="+FailureDetail+"; buyerExit="+mBuyer.ExitReason+"; cashierExit="+mCashier.ExitReason+"; timeline="+String.Join("|",mTimeline.ToArray());}}
  public void Dispose()
  {
   StateMachineClient driver=mDriver;mDriver=null;
   try{if(driver!=null){driver.EventFired-=OnNativeEvent;driver.Reset();}}catch(SacsErrorException ex){Bootstrap.Error("CheckoutScene.Reset",ex);}
   finally{
    try{if(driver!=null)driver.Dispose();}
    finally{foreach(BusinessAnimationProp prop in mProps)if(!prop.HasBeenDestroyed){try{if(prop.Parent!=null)prop.UnParent();}finally{prop.Destroy();}}mProps.Clear();}
   }
  }
 }
}
