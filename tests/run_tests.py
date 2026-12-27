from pathlib import Path
import subprocess,json,re,sys,argparse,hashlib
BASE=Path(__file__).resolve().parents[1];OUT=BASE/'build'
parser=argparse.ArgumentParser();parser.add_argument('--refs',type=Path,default=BASE/'local_refs');options=parser.parse_args();OUT.mkdir(exist_ok=True)
CSC=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
cases=[('RulesTests',['BusinessModel']),('TransactionTests',['Transaction']),('PresentationTests',['BusinessModel','BusinessPresentation']),('PerkSelectionTests',['BusinessModel','PerkSelection']),('RegisterRulesTests',['RegisterRules']),('RegisterRoutingTests',['RegisterRouting']),('EmployeeDutyTests',['EmployeeDuty']),('BootstrapTests',['Bootstrap','PurchaseInterestDiagnostics']),('RetailFlowTests',['BasketItem','Transaction','CheckoutResult']),('UiRuntimeTests',['Ts2Skin','UiFontGuard']),('MetadataChecks',[])]
cases.append(('BadgeRulesTests',['BusinessModel']))
cases.append(('BadgeRuntimeTests',['BusinessModel','TalentBadges','BadgeHeadlines','BadgeSkillsPanel','SalonRules']))
cases.append(('CheckoutRebuildTests',['Checkout','CheckoutScene','CheckoutResult','Transaction','BadgeServiceRules']))
cases.append(('CheckoutRunLedgerTests',['CheckoutRunLedger']))
cases.append(('CheckoutDiagnosticCommandTests',['CheckoutDiagnosticCommand']))
cases.append(('DiagnosticTransferTests',[]))
cases.append(('RestaurantRegistrationTests',[]))
cases.append(('RestaurantDiagnosticsTests',['RestaurantDiagnostics','RestaurantModel','RestaurantRunLedger','RestaurantTableDiagnostics']))
cases.append(('RestaurantTableTests',['RestaurantTableDiagnostics']))
cases.append(('RestaurantHandoffTests',[]))
cases.append(('RestaurantChefDutyTests',['RestaurantChefDuty']))
cases.append(('RestaurantSeatedTests',['RestaurantSeatedPosture','RestaurantMealCleanup','RestaurantBatchRules']))
cases.append(('RestaurantReceptionRouteTests',[]))
cases.append(('RestaurantCustomerTests',['RestaurantCustomers','RestaurantModel','CustomerRules','OriginalCustomerTuning','CustomerSalesRules','RestaurantRules','CustomerIndicators','PurchaseInterestDiagnostics','CustomerReview']))
cases.append(('RestaurantRulesTests',['RestaurantRules']))
cases.append(('RestaurantInvoiceTests',['RestaurantInvoices','Transaction']))
cases.append(('RestaurantFlowTests',['RestaurantRules','RestaurantModel','RestaurantFlow','RestaurantAccounting','RestaurantRunLedger','Transaction']))
cases.append(('SignFlowTests',['BusinessModel','SignRules','OpenClosedSign']))
cases.append(('EmployeeFeelingsTests',['BusinessModel','OriginalCustomerTuning','CustomerRules','CustomerSalesRules','EmployeeNeedsRules','SignRules','EmployeeFeelings','CustomerComplaint']))
cases.append(('EmployeeManagementTests',['BusinessModel','EmployeePresentation','EmployeeManagement']))
cases.append(('PortraitPaginationTests',['BusinessModel','BusinessPresentation']))
cases.append(('BusinessLotScopeTests',['BusinessModel','BusinessPresentation','Registry','BusinessContext']))
cases.append(('BusinessBuildToolsTests',['BusinessContext','BusinessBuildTools','WholesaleCatalog','BusinessBuildModelProxy']))
cases.insert(0,('CustomerRulesTests',['BusinessModel','OriginalCustomerTuning','CustomerRules','CustomerSalesRules','CustomerQueueRules','CustomerReview','CustomerLoyalty']))
cases.append(('CustomerRuntimeTests',['BusinessModel','OriginalCustomerTuning','CustomerRules','CustomerQueueRules','CustomerLoyalty']))
cases.append(('CustomerProductTests',['CustomerProductRules']))
cases.append(('CustomerBasketTests',['CustomerBasket','CustomerBagModels','CustomerRules','OriginalCustomerTuning']))
cases.append(('CustomerWindowTests',['CustomerWindowRules']))
cases.append(('CustomerAwardTests',[]))
cases.append(('BrowseFlowTests',['CustomerRules','OriginalCustomerTuning']))
cases.append(('CustomerDutyTests',['CustomerDuty','EmployeeDuty']))
cases.append(('CustomerQueueFlowTests',[]))
cases.append(('ShoppingBagPostureTests',['ShoppingBagPosture']))
cases.append(('BusinessSocialFlowTests',[]))
cases.append(('MerchandiseEligibilityTests',[]))
cases.append(('SoloTradeAnimationTests',['TradeAnimationSession','BadgeServiceRules']))
cases.append(('PurchaseInterestTests',['CustomerIndicators','PurchaseInterestMeter','PurchaseInterestDiagnostics']))
cases.append(('ClothingRulesTests',['ClothingRules']))
cases.append(('ClothingRomanceRulesTests',['ClothingRomanceRules']))
cases.append(('ClothingRuntimeTests',['ClothingAnimationSession','ClothingRetail','ClothingObjects','ClothingRules','ClothingModels','ClothingAnimationInfo']))

reports=[]
for name,models in cases:
    exe=OUT/f'{name}.exe'
    sources=[BASE/'tests'/f'{name}.cs']+[BASE/'src'/f'{s}.cs'for s in models]
    from mixed_legacy_fixture import generate as mixed_boundary
    boundary=mixed_boundary(BASE,name)
    if boundary:sources.append(boundary)
    from perks_legacy_fixture import generate as perks_boundary
    boundary=perks_boundary(BASE,name)
    if boundary:sources.append(boundary)
    from shop_fixture_boundary import generate as fixture_boundary
    boundary=fixture_boundary(BASE,name)
    if boundary:sources.append(boundary)
    from commercial_extension_fixture import generate as commercial_boundary
    boundary=commercial_boundary(BASE,name)
    if boundary:sources.append(boundary)
    from clothing_extension_fixture import generate as clothing_boundary
    boundary=clothing_boundary(BASE,name)
    if boundary:sources.append(boundary)
    from salon_legacy_fixture import generate as salon_boundary
    boundary=salon_boundary(BASE,name)
    if boundary:sources.append(boundary)
    if name=='ClothingRuntimeTests':sources += [BASE/'src'/n for n in ['ClothingExtensionInfo.cs','ClothingAnimationHandoff.cs','RestaurantAnimationBridge.cs']]
    if name in ('BusinessLotScopeTests','SignFlowTests','CustomerRuntimeTests'):sources.append(BASE/'src/MixedBusinessRules.cs')
    if name=='BadgeRuntimeTests':
        from badge_native_fixture import generate
        sources.append(generate())
    if name=='RestaurantFlowTests':sources.append(BASE/'tests/RestaurantLegacyAdapters.cs')
    if name=='RestaurantDiagnosticsTests':sources.append(BASE/'tests/RestaurantDiagnosticNewActions.cs')
    if name=='RetailFlowTests':sources += [BASE/'src/ClothingDelivery.cs',BASE/'src/ClothingRules.cs']
    if name=='BusinessBuildToolsTests':sources.append(BASE/'tests/BuildToolsNativeContracts.cs')
    if name=='BusinessLotScopeTests':
        def method(text,declaration):
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                depth+=(text[end]=='{')-(text[end]=='}');end+=1
            return text[start:end]
        parts=[]
        for file,klass,decls in [('Market.cs','Market',['public static BusinessData Create(','public static BusinessSession Session(','public static VisitData Visit(Sim customer)','public static VisitData Visit(Sim customer,BusinessData business)','public static bool SetOpen(','public static void SetPriceBand(','public static BusinessRegister Register(BusinessData b)']),('BusinessUI.cs','BusinessUI',['public static string LotName(','public static bool Valid(','public static bool ValidLocal(','public static BusinessData Local(','private static void OpenManagement(','private static void RemoteManagement(','public static void Show(']),('BusinessHud.cs','BusinessHud',['public static void Show(','private static bool BindLocal(','private static void Refresh(','private static void Run(','private static void Hook(','private static void EnsureLayer(','private static void Position(','private static float HudTop(','private static void SelectView(','private static void OpenSaleTools(','public static void TaggingStopped(','private static bool TrackerHit(','private static void SelectPerson(','private static bool Visiting(']),('SaleTool.cs','SaleTool',['private static bool Pick(','private static bool ToggleContents('])]:
            text=(BASE/'src'/file).read_text(encoding='utf8');parts.append('public static partial class '+klass+'{'+''.join(method(text,d)for d in decls)+'}')
        generated=OUT/'BusinessLotScopeHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.Counters;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;namespace Elanvr.OpenForBusiness{'+''.join(parts)+'}',encoding='utf8');sources.append(generated)
    if name=='RestaurantHandoffTests':
        text=(BASE/'src/RestaurantNative.cs').read_text(encoding='utf8');parts=[]
        for klass,declarations in [('RestaurantNative',['public static bool QueuePass','public static bool ReadyForService','public static bool QueueServe','public static bool QueueClean','internal static void PostponeClean','private static bool CleanPostponed','public static void FinishWait']),('RestaurantNativeAction',['private bool Pass','private bool Serve','private bool RunNative'])]:
            methods=[]
            for declaration in declarations:
                start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
                while depth:
                    if text[end]=='{':depth+=1
                    if text[end]=='}':depth-=1
                    end+=1
                methods.append(text[start:end])
            if klass=='RestaurantNative':methods+=[next(l for l in text.splitlines()if mark in l)for mark in ('const double WasherRetryMinutes','Dictionary<RestaurantDiner,double> WasherRetry=')]
            parts.append(('public static partial class 'if klass=='RestaurantNative'else'public partial class ')+klass+'{'+''.join(methods)+'}')
        generated=OUT/'RestaurantHandoffHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Objects.FoodObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'+''.join(parts)+'}',encoding='utf8');sources.append(generated)
    if name=='RestaurantSeatedTests':
        text=(BASE/'src/RestaurantNative.cs').read_text(encoding='utf8')
        def method(text,declaration):
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                depth+=(text[end]=='{')-(text[end]=='}');end+=1
            return text[start:end]
        native=method(text,'  public static bool IsSeated')+method(text,'  public static bool QueueEat')
        outer=text[text.index(' public sealed class RestaurantNativeAction'):];wait=text[text.index(' public sealed class RestaurantDiningWait'):]
        generated=OUT/'RestaurantSeatedHost.cs';generated.write_text('using System.Collections.Generic;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.CookingObjects;namespace Elanvr.OpenForBusiness{public static partial class RestaurantNative{'+native+'}public partial class RestaurantNativeAction{'+method(outer,'public override void Init')+method(outer,'  private bool Eat()')+'}public partial class RestaurantDiningWait{'+method(wait,'public override void Init')+'}}',encoding='utf8');sources.append(generated)
        # Original decompiled native algorithms, with property syntax adapted
        # to C# 3.5 only. No transition/precondition algorithm is reimplemented.
        options=(BASE/'research/restaurant_native/PreconditionOptions.cs').read_text(encoding='utf8').replace('namespace Sims3.Gameplay.ActorSystems;','namespace Sims3.Gameplay.ActorSystems{').replace('public IEnumerable<PreconditionSet> Sets => mOptions;','public IEnumerable<PreconditionSet> Sets {get{return mOptions;}}')+'}'
        sets=(BASE/'research/restaurant_native/PreconditionSet.cs').read_text(encoding='utf8').replace('namespace Sims3.Gameplay.ActorSystems;','namespace Sims3.Gameplay.ActorSystems{')+'}'
        for typ,property_name,value in [('CommodityKind','Commodity','mData.Commodity'),('IEnumerable<CommodityKind>','Conditions','mData.Conditions'),('float','Value','mData.Value')]:sets=sets.replace('public '+typ+' '+property_name+' => '+value+';','public '+typ+' '+property_name+' {get{return '+value+';}}')
        for native_label,source_text in [('NativeDiningOptions',options),('NativeDiningSets',sets)]:
            path=OUT/(native_label+'.cs');path.write_text(source_text,encoding='utf8');sources.append(path)
        transition=method((BASE/'research/restaurant_native/Posture.cs').read_text(encoding='utf8'),'public virtual InteractionInstance GetTransition(')
        path=OUT/'NativeDiningTransition.cs';path.write_text('using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Autonomy;namespace Sims3.Gameplay.ActorSystems{public partial class Posture{'+transition+'}}',encoding='utf8');sources.append(path)
    if name=='RestaurantReceptionRouteTests':
        text=(BASE/'src/RestaurantReception.cs').read_text(encoding='utf8');start=text.index('  public static bool Follow(');end=text.index(' internal sealed class RestaurantMenuScene',start)
        generated=OUT/'RestaurantReceptionRouteHost.cs';generated.write_text('using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Routing;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static class RestaurantReception{public delegate bool Validator();'+text[start:end]+'}',encoding='utf8');sources.append(generated)
    if name=='PurchaseInterestTests':
        text=(BASE/'src/BusinessSession.cs').read_text(encoding='utf8');start=text.index('public void BeginCheckout(');body=text.index('{',start);end=body+1;depth=1
        while depth:
            depth+=(text[end]=='{')-(text[end]=='}');end+=1
        generated=OUT/'PurchaseInterestCheckoutHost.cs';generated.write_text('namespace Elanvr.OpenForBusiness{public partial class BusinessSession{'+text[start:end]+'}}',encoding='utf8');sources.append(generated)
    if name=='RestaurantCustomerTests':
        from restaurant_choice_fixture import generate as generate_choice
        sources.append(generate_choice())
        text=(BASE/'src/CustomerReview.cs').read_text(encoding='utf8');start=text.index(' public static class CustomerReview\n');end=text.index('#endif',start)
        generated=OUT/'RestaurantReviewHost.cs';generated.write_text('using System;namespace Elanvr.OpenForBusiness{'+text[start:end]+'}',encoding='utf8');sources.append(generated)
        text=(BASE/'src/RestaurantReception.cs').read_text(encoding='utf8');start=text.index('  public static bool Browse(');end=text.index('  public static bool Escort',start)
        generated=OUT/'RestaurantCustomerReceptionHost.cs';generated.write_text('using Sims3.Gameplay.Actors;namespace Elanvr.OpenForBusiness{public static class RestaurantReception{public delegate bool Validator();'+text[start:end]+'}}',encoding='utf8');sources.append(generated)

    if name=='RestaurantFlowTests':
        text=(BASE/'src/RestaurantReception.cs').read_text(encoding='utf8');start=text.index('  public static bool Tick');end=text.index('  public static bool Arrive',start)
        generated=OUT/'RestaurantReceptionHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{public static class RestaurantReception{'+text[start:end]+'}}',encoding='utf8');sources.append(generated)
    if name=='RestaurantTableTests':
        text=(BASE/'src/RestaurantNative.cs').read_text(encoding='utf8');start=text.index('  public static List<RestaurantTableInfo> FindTables');end=text.index('  public static bool IsSeated',start)
        generated=OUT/'RestaurantTableHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.ObjectComponents;using Sims3.Gameplay.ActorSystems;namespace Elanvr.OpenForBusiness{public static class RestaurantNative{'+text[start:end]+'}}',encoding='utf8');sources.append(generated)
    if name=='RestaurantRegistrationTests':
        text=(BASE/'src/BusinessUI.cs').read_text(encoding='utf8');methods=[]
        for declaration in ['public static string LotName','public static bool AgeAllows','public static bool CanCreate','public static bool ConfirmCreation','public static bool StartBusiness','public static void PhoneAction(Sim actor,int command)','public static void PhoneAction(Sim actor,int command,Lot lot)']:
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                if text[end]=='{':depth+=1
                if text[end]=='}':depth-=1
                end+=1
            methods.append(text[start:end])
        generated=OUT/'RestaurantRegistrationHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.UI;namespace Elanvr.OpenForBusiness{public static partial class BusinessUI{'+''.join(methods)+'}}',encoding='utf8');sources.append(generated)
    if name=='CheckoutRetryTests':
        text=(BASE/'src/Interactions.cs').read_text(encoding='utf8');text=text[text.index('public sealed class Checkout:'):text.index('public sealed class WorkRegister:')]
        start=text.index('protected override bool Run()');body=text.index('{',start);end=body+1;depth=1
        while depth:
            if text[end]=='{':depth+=1
            if text[end]=='}':depth-=1
            end+=1
        generated=OUT/'CheckoutRetryHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Interactions;namespace Elanvr.OpenForBusiness{public partial class Checkout{'+text[start:end].replace('protected override bool Run()','private bool Run()')+'}}',encoding='utf8');sources.append(generated)
    if name=='TradeAnimationTests':
        text=(BASE/'src/Interactions.cs').read_text(encoding='utf8');start=text.index('public override void PostAnimation()');body=text.index('{',start);end=body+1;depth=1
        while depth:
            if text[end]=='{':depth+=1
            if text[end]=='}':depth-=1
            end+=1
        generated=OUT/'CheckoutAnimationHost.cs';generated.write_text('using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;public partial class CheckoutAnimationHost{'+text[start:end].replace('public override void','public void')+'}');sources.append(generated)
    if name=='MerchandiseEligibilityTests':
        text=(BASE/'src/Market.cs').read_text(encoding='utf8');methods=[]
        for declaration in ['public static bool CanMark','public static bool IsCrafted','public static StockData Mark']:
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                if text[end]=='{':depth+=1
                if text[end]=='}':depth-=1
                end+=1
            methods.append(text[start:end])
        generated=OUT/'MerchandiseEligibilityHost.cs';generated.write_text('using System;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Objects.Register;using Sims3.Gameplay.Objects.RabbitHoles;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class Market{'+''.join(methods)+'}}');sources.append(generated)
    if name=='BusinessSocialFlowTests':
        text=(BASE/'src/BusinessSocial.cs').read_text();methods=[]
        for declaration in ['protected override SocialInteractionB CreateSocialB','protected override bool OnBeginSocialInteractionDone','private bool PrepareCustomer']:
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                if text[end]=='{':depth+=1
                if text[end]=='}':depth-=1
                end+=1
            methods.append(text[start:end])
        generated=OUT/'BusinessSocialFlowHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public partial class BusinessSocial{'+''.join(methods)+'}}');sources.append(generated)
    if name=='CustomerQueueFlowTests':
        source=(BASE/'src/CustomerBehaviour.cs').read_text();source=source[source.index('public sealed class WaitForCheckout:'):];source=source[:source.rfind('}')]
        generated=OUT/'CustomerQueueFlowHost.cs';generated.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness {'+source+'}');sources.append(generated)
    if name=='BrowseFlowTests':
        source=(BASE/'src/Interactions.cs').read_text(encoding='utf8');source=source[source.index('public sealed class Browse:'):source.index('public sealed class WorkRegister:')];start=source.index('protected override bool Run()');body=source.index('{',start);end=body+1;depth=1
        while depth:
            if source[end]=='{':depth+=1
            if source[end]=='}':depth-=1
            end+=1
        generated=OUT/'BrowseFlowTestHost.cs';generated.write_text('using System;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness {public partial class Browse {'+source[start:end].replace('protected override bool Run','private bool Run')+'}}',encoding='utf8');sources.append(generated)
    if name=='CustomerAwardTests':
        source=(BASE/'src/CustomerAward.cs').read_text(encoding='utf8');start=source.index('public static void Deliver');body=source.index('{',start);end=body+1;depth=1
        while depth:
            if source[end]=='{':depth+=1
            if source[end]=='}':depth-=1
            end+=1
        generated=OUT/'CustomerAwardTestHost.cs';generated.write_text('using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness {public static class CustomerAward {'+source[start:end]+'}}',encoding='utf8');sources.append(generated)
    if name=='CustomerRuntimeTests':
        chunks=[]
        for file,klass,declarations in [('CustomerBehaviour.cs','CustomerBehaviour',['public static CustomerBrain Brain','public static int Budget','public static void Decision','public static void TickQueue','public static bool ResumeShopping']),('BusinessSession.cs','BusinessSession',['public void RecoverOnLoad']),('CustomerOffer.cs','CustomerOffer',['public static bool SelectForCustomer'])]:
            text=(BASE/'src'/file).read_text(encoding='utf8');methods=[]
            for declaration in declarations:
                start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
                while depth:
                    if text[end]=='{':depth+=1
                    if text[end]=='}':depth-=1
                    end+=1
                methods.append(text[start:end])
            chunks.append('public '+('static 'if klass in ('CustomerBehaviour','CustomerOffer')else '')+'partial class '+klass+' {\n'+'\n'.join(methods)+'\n}')
        text=(BASE/'src/CustomerLoyalty.cs').read_text(encoding='utf8');start=text.index('public static class CustomerLoyalty\n');end=text.rindex('#endif');chunks.append(text[start:end])
        generated=OUT/'CustomerRuntimeTestHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Utilities;namespace Elanvr.OpenForBusiness {\n'+'\n'.join(chunks)+'\n}',encoding='utf8');sources.append(generated)
    if name=='PortraitPaginationTests':
        text=(BASE/'src/BusinessHud.cs').read_text(encoding='utf8');start=text.index('private static void DrawPeople()');end=text.index('for(uint n=0;n<3;n++){Visible(0x170',start);people=text[start:end]+'}';start=text.index('private static void Photo(');end=text.index('private static void Hide()',start);photo=text[start:end];generated=OUT/'PortraitPaginationTestHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.CAS;using Sims3.UI;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness { public static partial class PortraitHost {'+people+photo+'}}',encoding='utf8');sources.append(generated)
    if name=='DiagnosticTransferTests':
        text=(BASE/'src/CheckoutDiagnostics.cs').read_text(encoding='utf8')
        start=text.index('private static bool GoodsArrived(');body=text.index('{',start);end=body+1;depth=1
        while depth:
            depth+=(text[end]=='{')-(text[end]=='}');end+=1
        generated=OUT/'DiagnosticTransferHost.cs'
        generated.write_text('using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class CheckoutDiagnostics{'+text[start:end]+'}}',encoding='utf8');sources.append(generated)
    if name=='RetailFlowTests':
        text=(BASE/'src/Market.cs').read_text(encoding='utf8')
        declarations=['public static int CostToRestock','public static bool Restock','private static bool Place','private static GameObject CloneTemplateForRestock','public static bool TakeForBasket','public static void ReturnBasket','private static void QueueReturn','public static void ProcessReturns','public static void MakeSign','private static string stockVariant','public static bool Sell','public static CheckoutResult PreflightCheckout','private static Inventory CheckoutFamilyInventory','private static string CheckoutInventoryState','private static CheckoutResult PrepareCheckout','public static CheckoutResult SettleCheckout','private sealed class BasketTrade']
        chunks=[]
        for declaration in declarations:
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                if text[end]=='{':depth+=1
                if text[end]=='}':depth-=1
                end+=1
            chunks.append(text[start:end])
        generated=OUT/'MarketRetailTestHost.cs';generated.write_text(text[:text.index('namespace Elanvr.OpenForBusiness')]+ '\nnamespace Elanvr.OpenForBusiness { public static partial class Market {\n'+ '\n'.join(chunks)+'\n}}',encoding='utf8');sources.append(generated)
    if name=='CheckoutFlowTests':
        text=(BASE/'src/Interactions.cs').read_text(encoding='utf8')
        start=text.index('private bool RunAuthorizedCheckout()');body=text.index('{',start);end=body+1;depth=1
        while depth:
            if text[end]=='{':depth+=1
            if text[end]=='}':depth-=1
            end+=1
        generated=OUT/'CheckoutFlowTestHost.cs';generated.write_text('using System;\nusing Checkout=CheckoutHost;\npublic partial class CheckoutHost {\n'+text[start:end]+'\n}',encoding='utf8');sources.append(generated)
    if name=='SignFlowTests':
        chunks=[]
        for file,klass,declarations in [('Market.cs','Market',['public static bool SetOpen','public static void SendEmployeeHome','public static void DismissStaff','public static int CallStaff']),('BusinessSession.cs','BusinessSession',['public void CloseToCustomers'])]:
            text=(BASE/'src'/file).read_text(encoding='utf8');methods=[]
            for declaration in declarations:
                start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
                while depth:
                    if text[end]=='{':depth+=1
                    if text[end]=='}':depth-=1
                    end+=1
                methods.append(text[start:end])
            chunks.append('public '+('static 'if klass=='Market'else '')+'partial class '+klass+' {\n'+'\n'.join(methods)+'\n}')
        text=(BASE/'src/Interactions.cs').read_text(encoding='utf8');text=text[text.index('public sealed class BusinessSign:'):text.index('public sealed class Manage:')];methods=[]
        for declaration in ['public static bool Authorized','protected override bool Run']:
            start=text.index(declaration);body=text.index('{',start);end=body+1;depth=1
            while depth:
                if text[end]=='{':depth+=1
                if text[end]=='}':depth-=1
                end+=1
            # Remote travel (BusinessTravel) is native-only; the sign flow is tested on its lot.
            methods.append(text[start:end].replace('protected override bool Run','protected bool Run').replace('if(!BusinessTravel.Arrive(Actor,Target,Autonomous))return false;',''))
        chunks.append('public partial class SignInteractionHost {\n'+'\n'.join(methods)+'\n}')
        generated=OUT/'SignFlowTestHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Interactions;\nnamespace Elanvr.OpenForBusiness {\n'+'\n'.join(chunks)+'\n}',encoding='utf8');sources.append(generated)
    # Production files that offer remote business travel compile here without src/Interactions.cs:
    # a local stub (same lot = actor's own lot; travel is native-only and never simulated).
    texts=[Path(s).read_text(encoding='utf8',errors='ignore') for s in sources]
    if any('BusinessTravel.' in t for t in texts) and not any('class BusinessTravel' in t for t in texts):
        travel=OUT/'BusinessTravelTestStub.cs';travel.write_text('namespace Elanvr.OpenForBusiness{public static class BusinessTravel{public static Sims3.Gameplay.Core.Lot LotOf(Sims3.Gameplay.Actors.Sim s){return s==null?null:s.LotCurrent;}public static bool SameLot(Sims3.Gameplay.Actors.Sim s,Sims3.Gameplay.Abstracts.GameObject o){return s!=null&&o!=null&&o.LotCurrent!=null&&s.LotCurrent==o.LotCurrent;}public static System.IDisposable Assume(object a,object t,bool auto){return new NoScope();}public static bool Arrive(object a,object t,bool auto){return true;}public static bool Defer(object a,object t,object d,bool auto){return false;}private sealed class NoScope:System.IDisposable{public void Dispose(){}}}}',encoding='utf8');sources=list(sources)+[travel]
    p=subprocess.run([CSC,'/nologo','/optimize+','/target:exe',f'/out:{exe}']+list(map(str,sources)),capture_output=True,text=True)
    if p.returncode:print(p.stdout,p.stderr);raise SystemExit(1)
    args=[str(exe)]
    if name=='BadgeRulesTests':args.append(str(BASE/'tests/badge_oracle.tsv'))
    if name=='CustomerRulesTests':args.append(str(BASE/'tests/customer_oracle.tsv'))
    if name=='ClothingRulesTests':args.append(str(BASE/'research/clothing/rules_oracle.tsv'))
    if name=='ClothingRomanceRulesTests':args.append(str(BASE/'research/clothing/romance_oracle.tsv'))
    if name=='CustomerProductTests':args.append(str(BASE/'tests/customer_products.tsv'))
    if name=='CustomerWindowTests':args.append(str(BASE/'tests/customer_windows.tsv'))
    if name=='MetadataChecks':args+=[str(OUT/'Elanvr_OpenForBusiness.dll'),str(options.refs.resolve())]
    p=subprocess.run(args,capture_output=True,text=True)
    print(name,p.returncode,p.stdout,p.stderr,flush=True)
    reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')],capture_output=True,text=True)
print('NativeSacsRequestContractTests',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='NativeSacsRequestContractTests',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/run_clothing_booth_tests.py')],capture_output=True,text=True)
print('ClothingBoothFlowTests',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='ClothingBoothFlowTests',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/verify_clothing_native_lifecycle.py')],capture_output=True,text=True)
print('ClothingNativeLifecycleAudit',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='ClothingNativeLifecycleAudit',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/run_clothing_diagnostic_episode_tests.py')],capture_output=True,text=True)
print('ClothingDiagnosticEpisodeTests',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='ClothingDiagnosticEpisodeTests',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/run_clothing_category_picker_tests.py')],capture_output=True,text=True)
print('ClothingCategoryPickerTests',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='ClothingCategoryPickerTests',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tools/verify_checkout_rebuild.py')],capture_output=True,text=True)
print('CheckoutNativeSourceAudit',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='CheckoutNativeSourceAudit',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
p=subprocess.run([sys.executable,str(BASE/'tests/verify_checkout_object_graphs.py')],capture_output=True,text=True)
print('CheckoutObjectGraphAudit',p.returncode,p.stdout,p.stderr,flush=True)
reports.append(dict(name='CheckoutObjectGraphAudit',exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
for name,script in [('BadgeAssetAudit',BASE/'tests/badge_asset_audit.py'),('PurchaseGlyphAudit',BASE/'tests/purchase_glyph_audit.py'),('UiTrackerAudit',BASE/'tests/ui_tracker_audit.py'),('RestaurantNativeAudit',BASE/'tests/verify_restaurant_native.py'),('RestaurantObjectUiAudit',BASE/'research/restaurant_objects/verify_assets.py'),('RestaurantModelAudit',BASE/'tools/verify_restaurant_models.py'),('RestaurantReceptionAudit',BASE/'tests/verify_restaurant_reception.py'),('RestaurantPassAudit',BASE/'tests/verify_restaurant_pass.py'),('RestaurantMotionAudit',BASE/'tests/verify_restaurant_motion.py'),('ClothingObjectAudit',BASE/'tools/verify_clothing_objects.py'),('ClothingAnimationAudit',BASE/'tests/verify_clothing_animations.py')]:
    p=subprocess.run([sys.executable,str(script)],capture_output=True,text=True)
    print(name,p.returncode,p.stdout,p.stderr,flush=True)
    reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
for label,script in [('RestaurantBatchProductionTests','run_restaurant_batch_tests.py'),('RestaurantTipProductionTests','run_restaurant_tip_tests.py'),('RestaurantCourseProductionTests','run_restaurant_course_tests.py'),('RestaurantCompletionResourceAudit','verify_restaurant_completion.py'),('RestaurantPropLinkTests','verify_restaurant_prop_links.py'),('RestaurantServiceCycleTests','run_restaurant_service_cycle_tests.py'),('RestaurantGripContactTests','verify_restaurant_grip_contact.py')]:
    p=subprocess.run([sys.executable,str(BASE/'tests'/script)],capture_output=True,text=True)
    print(label,p.returncode,p.stdout,p.stderr,flush=True);reports.append(dict(name=label,exit_code=p.returncode,output=p.stdout,stderr=p.stderr))
(OUT/'test_report.json').write_text(json.dumps(reports,indent=2),encoding='utf8')
if any(r['exit_code']for r in reports):raise SystemExit(1)
(OUT/'verification_stamp.json').write_text(json.dumps(dict(assembly_sha256=hashlib.sha256((OUT/'Elanvr_OpenForBusiness.dll').read_bytes()).hexdigest(),tests={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sorted((BASE/'tests').glob('*'))if p.suffix in ('.cs','.py','.tsv')},report_sha256=hashlib.sha256((OUT/'test_report.json').read_bytes()).hexdigest()),indent=2),encoding='utf8')
