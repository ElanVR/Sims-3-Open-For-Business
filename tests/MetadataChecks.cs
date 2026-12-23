using System;
using System.IO;
using System.Reflection;
class MetadataChecks
{
    static string refs;static int checks;
    static Assembly Resolve(object sender,ResolveEventArgs args){string name=new AssemblyName(args.Name).Name;string path=Path.Combine(refs,name+".dll");return File.Exists(path)?Assembly.ReflectionOnlyLoadFrom(path):Assembly.ReflectionOnlyLoad(args.Name);}
    static void Check(bool value,string label){if(!value)throw new Exception("FAIL: "+label);checks++;}
    static bool Attribute(MemberInfo item,string name){foreach(CustomAttributeData attr in CustomAttributeData.GetCustomAttributes(item))if(attr.Constructor.DeclaringType.FullName==name)return true;return false;}
    static void Main(string[] args){
        refs=args[1];AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=Resolve;
        Assembly mod=Assembly.ReflectionOnlyLoadFrom(args[0]);
        foreach(string field in new string[]{"MixedServicesVersion","AdmissionEnabled"})Check(mod.GetType("Elanvr.OpenForBusiness.BusinessData",true).GetField(field)!=null,"mixed business persisted field "+field);
        foreach(string field in new string[]{"MixedServicesVersion","Activity","CompletedActivities","AdmissionAccepted"})Check(mod.GetType("Elanvr.OpenForBusiness.VisitData",true).GetField(field)!=null,"mixed visit persisted field "+field);
        Check(mod.GetType("Elanvr.OpenForBusiness.BusinessData",true).GetField("Kind")!=null,"legacy Kind retained for old-save migration");
        foreach(string field in new string[]{"ClothingSystemChoice","ClothingOutfitSerial","ClothingCollections","ClothingMemories"})Check(mod.GetType("Elanvr.OpenForBusiness.SaveData",true).GetField(field)!=null,"persisted clothing extension "+field);
        foreach(string name in new string[]{"ClothingGarment","ClothingDefault","HouseholdClothing","ClothingBoothMemory"})Check(Attribute(mod.GetType("Elanvr.OpenForBusiness."+name,true),"Sims3.SimIFace.PersistableAttribute"),"persistable clothing type "+name);
        Type nativeSkills=Assembly.ReflectionOnlyLoadFrom(Path.Combine(refs,"UI.dll")).GetType("Sims3.UI.Hud.SkillsPanel",true);
        Check(nativeSkills.GetMethod("PopulateSkills",BindingFlags.Instance|BindingFlags.NonPublic,null,Type.EmptyTypes,null)!=null,"Installed native skills panel exposes the exact private population method used by the badge adapter");
        Check(mod.GetType("Elanvr.OFBAutomation.Driver")==null,"regular candidate contains no automatic fixture driver or automatic game exit");
        bool tunable=false,persistentAssembly=false;foreach(CustomAttributeData attr in CustomAttributeData.GetCustomAttributes(mod)){if(attr.Constructor.DeclaringType.FullName=="Sims3.SimIFace.TunableAttribute")tunable=true;if(attr.Constructor.DeclaringType.FullName=="Sims3.SimIFace.PersistableStaticAttribute")persistentAssembly=true;}Check(tunable,"assembly tuning activation");Check(persistentAssembly,"native PersistStatic scanner admits the assembly before scanning its registry field");
        Type bootstrap=mod.GetType("Elanvr.OpenForBusiness.Bootstrap",true);Check(Attribute(bootstrap.GetField("kInstantiator",BindingFlags.Static|BindingFlags.NonPublic),"Sims3.SimIFace.TunableAttribute"),"bootstrap XML field");
        Type decisionMeter=mod.GetType("Sims3.Gameplay.Core.ElanvrBusinessDecisionMeter",true),glyph=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph",true);
        Check(decisionMeter.BaseType.FullName=="Sims3.Gameplay.Core.ProgressMeter"&&decisionMeter.BaseType.Assembly!=mod,"purchase meter retains native binding and automatic interaction cleanup");
        Check(decisionMeter.GetMethod("Dispose").DeclaringType==decisionMeter,"glyph shares native meter disposal lifetime");
        Check(glyph.BaseType.FullName=="Sims3.Gameplay.Abstracts.GameObject"&&glyph.GetMethod("Dispose").DeclaringType!=glyph,"glyph inherits native object disposal; renderer rotation owns no SACS");
        Check(glyph.GetMethod("OnStartup").DeclaringType==glyph,"purchase glyph removes native footprint and ground shadow");
        Type registry=mod.GetType("Elanvr.OpenForBusiness.Registry",true);Check(Attribute(registry.GetField("sData",BindingFlags.Static|BindingFlags.NonPublic),"Sims3.SimIFace.PersistableStaticAttribute"),"persistent registry");
        foreach(string n in new string[]{"Receipt","SaveData","BusinessData","StockData","BasketItem","StaffData","TalentData","CustomerData","VisitData","WorkerHold","BusinessSession","CustomerBrain","SalesHistory","CustomerProduct","BusinessDayHours"})Check(Attribute(mod.GetType("Elanvr.OpenForBusiness."+n,true),"Sims3.SimIFace.PersistableAttribute"),"persisted type "+n);
        Check(Attribute(mod.GetType("Elanvr.OpenForBusiness.Receipt").GetField("InFlight"),"Sims3.SimIFace.PersistableAttribute"),"transient transaction lock");
        Type checkout=mod.GetType("Elanvr.OpenForBusiness.Checkout",true);
        Check(checkout.BaseType.FullName=="Sims3.Gameplay.Objects.Register.ShoppingRegister+BuyWithRegister","checkout retains the 0.9.6 native register interaction");
        Check(mod.GetType("Elanvr.OpenForBusiness.CheckoutClerk")==null,"cashier receiver uses the same native Checkout class");
        Check(mod.GetType("Elanvr.OpenForBusiness.CheckoutCycle",true).GetField("ClerkAction").FieldType==checkout,"cycle retains a same-class native receiver");
        foreach(MethodInfo method in checkout.GetMethods(BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly))foreach(ParameterInfo parameter in method.GetParameters())Check(!parameter.ParameterType.IsByRef,"checkout suspension methods retain no pointers to caller stack locals");
        Type scene=mod.GetType("Elanvr.OpenForBusiness.CheckoutScene",true);
        MethodInfo sceneInit=scene.GetMethod("Initialize");
        Check(sceneInit!=null&&sceneInit.GetParameters().Length==1&&sceneInit.GetParameters()[0].ParameterType.FullName=="Sims3.SimIFace.StateMachineClient","scene receives the interaction-owned native state machine");
        Type social=mod.GetType("Elanvr.OpenForBusiness.BusinessSocial",true),receiver=mod.GetType("Elanvr.OpenForBusiness.BusinessSocialReceiver",true);
        Check(receiver.BaseType.FullName=="Sims3.Gameplay.Socializing.SocialInteractionB","business receiver retains native paired social engine");
        Check(social.GetMethod("CreateSocialB",BindingFlags.NonPublic|BindingFlags.Instance).DeclaringType==social,"seller owns native linked receiver creation");
        Check(social.GetMethod("OnBeginSocialInteractionDone",BindingFlags.NonPublic|BindingFlags.Instance).DeclaringType==social,"conversation duration starts after native synchronization");
        Type bag=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag",true);Check(Attribute(bag,"Sims3.SimIFace.PersistableAttribute"),"abandoned shopping bag persists");bool carry=false;foreach(Type contract in bag.GetInterfaces())if(contract.Name=="ICustomCarryable"&&contract.Assembly!=mod)carry=true;Check(carry,"bag implements native carry contract");Check(bag.GetField("Items")!=null,"unpaid escrow belongs to persisted physical bag");
        Type award=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAward",true);Check(Attribute(award,"Sims3.SimIFace.PersistableAttribute"),"critic award persists");Check(award.GetMethod("OnStartup").DeclaringType==award,"award startup configures native inventory components");Check(mod.GetType("Elanvr.OpenForBusiness.BusinessData").GetField("AwardObject")!=null,"undelivered award keeps a persistent reference");Check(mod.GetType("Elanvr.OpenForBusiness.WindowShop").BaseType.GetGenericArguments()[1].FullName=="Sims3.Gameplay.Abstracts.Windows","window shopping targets native windows");
        Type register=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.BusinessRegister",true);
        Check(register.BaseType.FullName=="Sims3.Gameplay.Objects.Register.ShoppingRegister","custom script factory class uses native register");
        Check(Attribute(register,"Sims3.SimIFace.PersistableAttribute"),"custom register persists");
        Check(register.GetMethod("OnStartup").DeclaringType==register,"exclusive startup overrides vanilla merchandise");
        Check(register.GetProperty("RoleType").GetGetMethod().DeclaringType==register,"no automatic merchant role");
        Type openSign=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.OpenClosedSign",true);Check(Attribute(openSign,"Sims3.SimIFace.PersistableAttribute"),"open/closed sign persists");Check(openSign.BaseType.FullName=="Sims3.Gameplay.Abstracts.GameObject","open/closed sign custom object factory");Check(openSign.GetMethod("RefreshState")!=null,"open/closed render synchronization");Check(mod.GetType("Elanvr.OpenForBusiness.StaffData").GetField("RestRecorded")!=null,"rest between shifts persists");
        Type sign=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.RestockSign",true);Check(Attribute(sign,"Sims3.SimIFace.PersistableAttribute"),"exclusive out-of-stock object persists");Check(sign.BaseType.FullName=="Sims3.Gameplay.Abstracts.GameObject","sign uses custom factory with generic native object components");Check(mod.GetType("Elanvr.OpenForBusiness.SaveData").GetField("PendingReturns")!=null,"abandoned goods retain persistent references");Check(mod.GetType("Elanvr.OpenForBusiness.WorkRegister").GetInterface("Sims3.Gameplay.Socializing.IPreventSocialization")!=null,"native social prevention contract");Check(mod.GetType("Elanvr.OpenForBusiness.StaffData").GetField("AutomaticNeedBreak")!=null,"needs break distinct from manual break");
        Check(mod.GetType("Elanvr.OpenForBusiness.StaffData").GetField("PreferredRegisterId")!=null,"cashier assignment persists");
        Check(mod.GetType("Elanvr.OpenForBusiness.WorkRegister").GetMethod("DutyLoop",BindingFlags.Instance|BindingFlags.NonPublic)!=null,"cashier yields to pending payments");
        Check(mod.GetType("Elanvr.OpenForBusiness.BusinessCook").BaseType.FullName=="Sims3.Gameplay.Objects.Appliances.Fridge_Have","native cooking pipeline");
        Check(mod.GetType("Elanvr.OpenForBusiness.BusinessSession").BaseType.FullName=="Sims3.Gameplay.Autonomy.RootSituation","native situation lifecycle");
        Check(mod.GetType("Elanvr.OpenForBusiness.HandMeal").BaseType.FullName=="Sims3.Gameplay.Socializing.SocialInteractionA","native food handover");
        Assembly objects=Assembly.ReflectionOnlyLoadFrom(Path.Combine(refs,"Sims3GameplayObjects.dll"));
        Type merchant=objects.GetType("Sims3.Gameplay.Objects.Register.ShoppingRegister+BuyWithRegister",true);Check(merchant.GetMethod("TryGetRegister",BindingFlags.Instance|BindingFlags.NonPublic).IsVirtual,"role lookup may be overridden without touching NPC roles");Check(merchant.GetMethod("PostAnimation").IsVirtual,"transaction at checkout animation");
        Type station=objects.GetType("Sims3.Gameplay.Objects.HobbiesSkills.StylingStation+MakeoverHalf",true);Check(station.GetField("OnMakeoverCompleted")!=null,"native makeover callback");
        Type group=objects.GetType("Sims3.Gameplay.Objects.CookingObjects.ServingContainerGroup",true);Check(group.GetMethod("RunBodyForGrabAServing")!=null,"native portion generation");
        foreach(AssemblyName dependency in mod.GetReferencedAssemblies())Check(dependency.Name!="System.Core"&&dependency.Name!="PresentationFramework"&&dependency.Name!="System.Windows.Forms","no desktop UI or extra CLR library dependency");
        Assembly ui=Assembly.ReflectionOnlyLoadFrom(Path.Combine(refs,"UI.dll"));
        foreach(string n in new string[]{"Sims3.UI.BuyController","Sims3.UI.BuildController"}){
            Type controller=ui.GetType(n,true);Check(controller.GetField("sController",BindingFlags.NonPublic|BindingFlags.Static)!=null,"native catalogue singleton "+n);
            bool buy=n.Contains("BuyController");FieldInfo field=controller.GetField(buy?"mBuyModel":"mBuildModel",BindingFlags.NonPublic|BindingFlags.Instance);Check(field!=null&&field.FieldType.FullName==(buy?"Sims3.UI.IBuyModel":"Sims3.UI.IBuildModel"),"native catalogue interface slot "+n);
            Check(controller.GetField(buy?"mCatalogGrid":"mCurrentCatalogGrid",BindingFlags.NonPublic|BindingFlags.Instance).FieldType.FullName=="Sims3.UI.ItemGrid","native active grid "+n);
            Type tooltip=controller.GetNestedType(buy?"BuyItemTooltip":"BuildItemTooltip",BindingFlags.Public|BindingFlags.NonPublic);bool found=false;if(tooltip!=null)foreach(ConstructorInfo ctor in tooltip.GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)){ParameterInfo[] parameters=ctor.GetParameters();if(parameters.Length==3&&parameters[0].ParameterType.FullName=="System.String"&&parameters[1].ParameterType.FullName=="System.Single"&&parameters[2].ParameterType.FullName=="System.Boolean")found=true;}Check(found,"original native tooltip constructor "+n);
        }
        Type proxy=mod.GetType("Elanvr.OpenForBusiness.BusinessBuildModelProxy",true);Check(proxy.GetInterface("Sims3.UI.IBuyModel")!=null&&proxy.GetInterface("Sims3.UI.IBuildModel")!=null,"proxy uses both actual UI contracts");
        Check(mod.GetType("Elanvr.OpenForBusiness.BuildToolTask",true).BaseType.FullName=="Sims3.SimIFace.Task","paused editing operations use simulator tasks");
        Type nativeWindow=ui.GetType("Sims3.UI.WindowBase",true);PropertyInfo tooltipCallback=nativeWindow.GetProperty("CreateTooltipCallbackFunction");Check(tooltipCallback.GetGetMethod(true)!=null&&tooltipCallback.GetSetMethod()!=null,"native tooltip callback can be read reflectively and set publicly");
        Type uiManager=ui.GetType("Sims3.UI.UIManager",true);bool categoryLoader=false;foreach(MethodInfo method in uiManager.GetMethods()){if(method.Name!="LoadLayoutAndAddToWindow")continue;ParameterInfo[] parameters=method.GetParameters();if(parameters.Length==2&&parameters[1].ParameterType.FullName=="Sims3.UI.UICategory")categoryLoader=true;}Check(categoryLoader,"tracker can attach inside native HUD/BuildBuy categories");
        Check(nativeWindow.GetProperty("Parent").GetGetMethod()!=null,"native parent coordinate conversion available");Check(nativeWindow.GetMethod("WindowToScreen")!=null&&nativeWindow.GetMethod("ScreenToWindow")!=null,"native layer transformations available");
        Check(ui.GetType("Sims3.UI.Hud.IHudModel",true).GetMethod("CenterCameraOnSim")!=null,"native portrait focus contract");
        Console.WriteLine(checks+" native metadata assertions passed (reflection only; no game methods executed)");
    }
}
