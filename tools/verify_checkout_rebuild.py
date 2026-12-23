"""Native-source/production contract audit. No CPP engine or rendering claims."""
import hashlib,json,re,sys
from pathlib import Path
BASE=Path(__file__).resolve().parents[1]
NATIVE=Path('D:/TS3_Modding_Diagnostics/trade_0_10_6/native_pairs/InteractionInstance_native.cs')
NATIVE_QUEUE=Path('D:/TS3_Modding_Diagnostics/checkout_queue_native.cs')
NATIVE_REGISTER=BASE/'research/object_clone/ShoppingRegister.cs'

def member(text,declaration):
    a=text.index(declaration);p=text.index('{',a);z=p+1;depth=1
    while depth:
        depth+=(text[z]=='{')-(text[z]=='}');z+=1
    return text[a:z]

def verify():
    checks=0
    def check(value,label):
        nonlocal checks
        if not value:raise AssertionError(label)
        checks+=1
    source=(BASE/'src/Checkout.cs').read_text()
    scene=(BASE/'src/CheckoutScene.cs').read_text()
    native=NATIVE.read_text(encoding='utf-8-sig')
    join=member(native,'public void AnimateJoinSims(string state)')
    check('RequestState(yield: false, "x", state)'in join and 'RequestState(yield: true, "y", state)'in join,'native two actor request order')
    insertion=member(NATIVE_QUEUE.read_text(encoding='utf-8-sig'),'private bool InsertInteraction(InteractionInstance entry, int index)')
    check(insertion.index('entry.Test()')<insertion.index('mInteractionList.Insert(index, entry)'),'native queue tests before insertion')
    dispatch=member(source,'public static bool Dispatch(VisitData visit,Sim cashier,BusinessRegister register)')
    check(dispatch.index('cycle.CustomerAction=action')<dispatch.index('visit.NativeAction=action')<dispatch.index('buyer.InteractionQueue.Add(action)'),'publish action identity before native queue test')
    check(dispatch.index('visit.Pending=true')<dispatch.index('buyer.InteractionQueue.Add(action)'),'publish reservation before native queue test')
    check('if(!Target.InteractionQueue.AddNext(receiver))'in source and 'Clerk queue rejected linked checkout'in source,'rejected clerk insertion cannot enter choreography')
    play=member(scene,'public bool Play(string state)')
    check('RequestState(true,"x",state)' in play and 'RequestState(true,"y",state)' not in play and 'RequestState(false,"x",state)' not in play,'production object choreography uses one controlling-actor request')
    check('RequestState(true,null'not in scene and 'RequestState(false,null'not in scene,'no global checkout request')
    check('DoTimedLoop'not in source,'no independent item timer')
    check('Simulator.Sleep(' not in scene and 'while(Ready&&!CashComplete' not in scene,'native animation completion has no additional cash callback wait')
    check(scene.count('mDriver.RequestState(true,"x",state)')==1,'cash visibility never replays a Money request')
    check('mMoneyFinished=Ready;' in scene and 'visualCashComplete=' in scene,'visual cash events recorded without becoming transaction authorization')
    check('mCycle==null||mCycle.OwnsVisit&&mCycle.SameBasket' in scene and 'cycle.Register,badge,cycle' in source,'late events still authenticate original ticket and basket without a callback closure')
    check('ref bool' not in source and 'ref entered' not in source and 'private bool mEntered,mCommodities,mLinked' in source,'suspended payment methods keep cleanup state off caller local references')
    check('CHECKOUT_STAGE' in source,'payment entry and phases leave checkpoints even when observer has expired')
    constructor=member(scene,'public CheckoutScene(Sim buyer,Sim cashier,BusinessRegister register,int badge,CheckoutCycle cycle)')
    check(not any(call in constructor for call in ('Acquire(', 'EnterState(', 'RequestState(', 'Cash(', 'Initialize(', 'Simulator.')),'scene allocation never enters native calls or suspends construction')
    initialize=member(scene,'public void Initialize(StateMachineClient driver)')
    check(source.index('try{using(scene)')<source.index('AcquireStateMachine(scene.GraphName)')<source.index('scene.Initialize(mCurrentStateMachine)')<source.index('played=scene.Play("Start")'),'native initialization owned by master and cleanup before graph entry')
    check('OnCustomerCashShown' in scene and 'OnCashierCashHidden' in scene and 'delegate(' not in initialize,'native scene handlers reference session fields rather than constructor closures')
    check('CHECKOUT_SCENE' in scene and 'adopt interaction driver complete' in scene and 'create customer cash begin' in scene,'scene entry checkpoints survive observer completion')
    check('Checkout:ShoppingRegister.BuyWithRegister' in source and 'CheckoutClerk' not in source,'native BuyWithRegister base and same concrete master/receiver type restored')
    native_register=NATIVE_REGISTER.read_text(encoding='utf-8-sig')
    native_run=member(native_register[native_register.index('public abstract class BuyWithRegister'):],'protected override bool Run()')
    check('InteractionDefinition.CreateInstance' in native_run and 'buyWithRegister.IsMaster = false;' in native_run and 'RouteMerchantToRegister()' in native_run,'primary native register creates same-definition inverse receiver and routes cashier')
    check('Checkout receiver=InteractionDefinition.CreateInstance(Actor,Target' in source and 'receiver.IsMaster=false' in source and 'RouteMerchantToRegister()' in source,'production follows native factory inversion and receiver route')
    check('Actor.SynchronizationLevel=Sim.SyncLevel.Started;Actor.SynchronizationTarget=Target;Actor.SynchronizationRole=Sim.SyncRole.Initiator;' in source,'master publishes native synchronization target and role before StartSync')
    check('FinishLinkedInteraction(IsMaster);WaitForSyncComplete();' in source and 'FinishLinkedInteraction(IsMaster);' in native_run and 'WaitForSyncComplete();' in native_run,'both roles use native finishing handshake')
    show=member(scene,'private void Show(');hide=member(scene,'private void Hide(')
    check('ParentToSlot' not in show and 'UnParent' not in hide,'visual events do not change cash transform parenting during CLIP playback')
    check(initialize.index('mBuyerCashAttached=AttachHiddenCash')<initialize.index('mDriver.SetActor("customerCash"')<initialize.index('mDriver.EnterState("x"'),'hidden cash attaches before actor binding and graph entry')
    check(initialize.index('mDriver=driver')<initialize.index('create customer cash begin') and 'StateMachineClient.Acquire' not in scene,'scene adopts sole native driver before any partial prop allocation')
    check('scene.Stop()'in source and source.index('scene.Stop()')<source.index('Market.SettleCheckout'),'stop scene before settlement and bag cleanup')
    check(source.count('Market.SettleCheckout(')==1,'single settlement owner')
    # Enumerate all lexical finally bodies, including nested cleanup handlers.
    count=0
    for hit in re.finditer(r'\bfinally\s*\{',source):
        body=member(source[hit.start():],'finally')
        check(not any(call in body for call in ('WaitForSyncComplete(', 'FinishLinkedInteraction(', 'scene.Play(', 'scene.Stop(', 'Simulator.Sleep(', 'RequestState(')),'no yielding in CLR cleanup handler')
        count+=1
    check(count>=3,'both roles share native cleanup with separate scene ownership')
    dispose=member(scene,'public void Dispose()')
    check(dispose.index('driver.Dispose()')<dispose.index('prop.UnParent()')<dispose.index('prop.Destroy()'),'native driver disposed before cash detach/destruction')
    check(source.index('finally{mCurrentStateMachine=null;}')<source.index('finally{cycle.Evidence=scene.Evidence;}')<source.index('Market.SettleCheckout') and 'ClearSynchronizationData' not in source.replace('// As in 0.9.6, the native queue owns synchronization cleanup after Run.',''),'master clears driver reference and lets native queue clean synchronization')
    check('Visit.CheckoutCycle==this' in source and 'Visit.Receipt==Receipt' in source,'cleanup authenticates ticket and receipt identity')
    check('CheckoutFailures>=3' in source,'persistent refusal cannot produce infinite payment replay')
    check('AllowsPartner' in source and 'a==Buyer&&b==Cashier' in source and 'a==Cashier&&b==Buyer' in source,'presync protection admits exact reserved pair')
    sync=member(native,'public bool StartSync(bool shouldBeMaster, bool ignoreExitReasons, SyncLoopCallbackFunction loopCallback, float notifySimMinutes, bool performSocializeWithTest)')
    check('IPreventSocialization' in sync and '!preventSocialization.SocializationAllowed(InstanceActor, syncTarget)' in sync,'native presync checks protection independently of social test flag')
    client=(BASE/'research/animations/StateMachineClient.cs').read_text(encoding='utf-8-sig')
    check('case 4294967289u:\n\t\t\treturn null;' in client,'native SACS acquisition can return null')
    check('if(mDriver==null)throw' in scene and 'World.ResourceExists(key)' in scene,'nullable native acquisition and resource availability checked before actor binding')
    diagnostic=(BASE/'src/CheckoutDiagnostics.cs').read_text()
    check('sLedger.Paid>=sLedger.Required' in diagnostic and 'if(sLedger.Failed>0||' not in diagnostic,'observer stays active after first refusal without clearing failed ledger evidence')
    market=(BASE/'src/Market.cs').read_text(encoding='utf-8-sig')
    shared=(BASE/'research/customer_audit/NativeFamilyInventory.cs').read_text(encoding='utf-8-sig')
    check('Inventory.IgnoreInventoryValidation = true;' in shared and 'inventory.IgnoreInventoryValidation=true' in market,'checkout restores the native shared-family startup validation invariant')
    check('shared.OwnerHousehold!=household' in market and 'CheckoutInventoryState(Family,obj)' in market,'family transfer authenticates household container and reports its actual acceptance state')
    check('private static void Observe' in diagnostic and 'catch(Exception ex){sFault=true;' in diagnostic,'observer errors contained and disqualify pass')
    check('sFault&&sLedger.Failed==0?"INCONCLUSIVE"' in diagnostic,'diagnostic fault cannot produce runtime pass')
    check('sRegistered=CommandSystem.RegisterCommand' in diagnostic,'registration acknowledged only when native console accepts handler')
    check('COMMAND_START_ACCEPTED' in diagnostic and 'USER_DUMP' in diagnostic,'console start receipt and immediate diagnostic snapshot')
    check(dispatch.index('CheckoutDiagnostics.Begin(cycle)')<dispatch.index('buyer.InteractionQueue.Add(action)'),'observer includes native queue rejection')
    report=dict(assertions=checks,native_method=join,native_source=str(NATIVE),
        native_sha256=hashlib.sha256(NATIVE.read_bytes()).hexdigest(),
        native_queue_source=str(NATIVE_QUEUE),native_queue_sha256=hashlib.sha256(NATIVE_QUEUE.read_bytes()).hexdigest(),
        native_register_source=str(NATIVE_REGISTER),native_register_sha256=hashlib.sha256(NATIVE_REGISTER.read_bytes()).hexdigest(),
        source_sha256={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest()for p in [BASE/'src'/name for name in ('Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','Market.cs','BusinessSession.cs','CheckoutDiagnostics.cs','CheckoutRunLedger.cs','CustomerBehaviour.cs','Bootstrap.cs')]},
        superseded='0.10.0 replaced the 0.9.6 native animation with ported choreography and an added visual cash event authorization gate; 0.11.0 also split the native pair into different concrete classes. These differences do not prove a unique cause for every historical refusal or crash.',
        in_game_tested=False,limitation='Native managed source and production class contracts audited; the CPP scheduler, route engine, inventories and rendering still require TS3 runtime testing.')
    return report

if __name__=='__main__':
    report=verify();(BASE/'build/checkout_rebuild_report.json').write_text(json.dumps(report,indent=2))
    print(str(report['assertions'])+' checkout native-source assertions passed (structural audit; no TS3 simulator executed)')
