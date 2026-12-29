// OFB Test Bench (lab-only). Compiled ONLY into the disposable lab DLL by
// tools/build_test_bench.py; never part of a release. It auto-loads a named
// copied save from the main menu, spawns its own Sims/objects next to the
// active Sim, runs production scenes through real interactions, writes every
// step to the OFBDEBUG export (plus a final report), and quits without saving.
using System;
using System.Collections.Generic;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Situations;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.GameEntry;

namespace Elanvr.OFBTestBench
{
 public delegate bool BenchStep(Sim actor);
 public static class Bench
 {
  public const string SaveName="__FIXTURE__";
  public const string Scenarios="__SCENARIOS__";
  public const string RunId="__RUNID__";
  // "test": run the scenarios; "prepare": empty the copied world down to one lot
  // with the bench household and save it (the runner promotes it to the base save).
  public const string Mode="__MODE__";
  private static readonly List<string> Lines=new List<string>();
  private static bool sBooted,sStarted,sDone;
  // Called from the lab Bootstrap static constructor (tuning load, before the main menu).
  public static void Boot()
  {
   if(sBooted)return;sBooted=true;
   World.OnStartupAppEventHandler+=delegate{Progress("BOOT");Simulator.AddObject(new LoadTask());};
  }
  // Called by the lab Bootstrap right after Ready=true.
  // community_soak: the lab Bootstrap.Tick calls Mem after each subsystem; growth of the script heap per call
  // (GC.GetTotalMemory, garbage included, negative steps = a collection, ignored) is summed per subsystem.
  public static long sMemMark;public static readonly Dictionary<string,long> sMemAlloc=new Dictionary<string,long>();public static readonly Dictionary<string,int> sMemCalls=new Dictionary<string,int>();
  public static void MemStart(){sMemMark=GC.GetTotalMemory(false);}
  public static void Mem(string key){long now=GC.GetTotalMemory(false),d=now-sMemMark;sMemMark=now;if(d<0)d=0;long v;sMemAlloc.TryGetValue(key,out v);sMemAlloc[key]=v+d;int c;sMemCalls.TryGetValue(key,out c);sMemCalls[key]=c+1;}
  public static string MemReport(){List<KeyValuePair<string,long>> rows=new List<KeyValuePair<string,long>>(sMemAlloc);rows.Sort(delegate(KeyValuePair<string,long> a,KeyValuePair<string,long> b){return b.Value.CompareTo(a.Value);});string s="";foreach(KeyValuePair<string,long> kv in rows){int c;sMemCalls.TryGetValue(kv.Key,out c);s+=kv.Key+"="+(kv.Value/1048576.0).ToString("0.0")+"MB/"+c+",";}sMemAlloc.Clear();sMemCalls.Clear();return s;}
  public static void OnReady()
  {
   if(!TestWorld){Progress("OTHER_WORLD_LOADED");return;}
   if(sStarted)return;sStarted=true;
   OFBDebug.Enable();Log("READY; run="+RunId+"; fixture="+SaveName+"; scenarios="+Scenarios+"; log="+OFBDebug.LogPath);
   Simulator.AddObject(new ScenarioTask());
  }
  public static bool TestWorld
  {get{string name=GameStates.LoadFileName;if(name==null)return false;name=name.Replace('\\','/');name=name.Substring(name.LastIndexOf('/')+1);return name.Equals(SaveName,StringComparison.OrdinalIgnoreCase)||name.Equals(SaveName.Substring(0,SaveName.Length-6),StringComparison.OrdinalIgnoreCase);}}
  public static string LastPetOutfit;
  public static void PetOutfit(SimOutfit outfit,int wanted,int blends,bool replace)
  {string s="";int n=0;foreach(CASPart p in outfit.Parts)if(p.BodyType==BodyTypes.PeltLayer||p.BodyType==BodyTypes.BasePeltLayer){n++;s+=(p.BodyType==BodyTypes.BasePeltLayer?"B:":"L"+OutfitUtils.GetCASPartLayer(p)+":")+p.Key.InstanceId.ToString("x16")+" ";}
   LastPetOutfit=outfit.Key.ToString();Log("UI_BENCH_PET_OUTFIT; key="+outfit.Key+"; wanted="+wanted+"; replace="+replace+"; blends="+blends+"; pelt="+n+"; parts="+s);}
  public static void PetCached(SimOutfit cached,List<PetCoatLayer> wanted,CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender)
  {string w="";foreach(PetCoatLayer l in wanted){CASPart p=l.Part;w+=p.Key.InstanceId.ToString("x16").Substring(0,6)+"/g"+p.Key.GroupId.ToString("x8")+"/s"+((p.Species&species)!=0?1:0)+((p.Age&age)!=0?1:0)+((p.Gender&gender)!=0?1:0)+"/b"+(int)p.BodyType+"/pre"+(String.IsNullOrEmpty(l.Preset)?0:l.Preset.Length)+" ";}
   string c="";foreach(CASPart p in cached.Parts)if(p.BodyType==BodyTypes.PeltLayer)c+="L"+OutfitUtils.GetCASPartLayer(p)+":"+p.Key.InstanceId.ToString("x16").Substring(0,6)+" ";
   Log("UI_BENCH_PET_CACHED; wanted="+wanted.Count+"; layers="+w+"; cached="+c);}
  public static void Log(string line)
  {
   string row=DateTime.UtcNow.Ticks.ToString()+"; "+line;if(Lines.Count<2000)Lines.Add(row);
   OFBDebug.Write("BENCH",line);
  }
  // Tiny ScriptError file, readable even before OFBDEBUG exists (main menu).
  private static void Progress(string stage)
  {
   uint file=0;
   try{Simulator.CreateScriptErrorFile(ref file);Simulator.AppendToScriptErrorFile(file,("<?xml version=\"1.0\"?><OFB_BenchProgress run=\""+RunId+"\" fixture=\""+SaveName+"\" stage=\""+stage+"\" ticks=\""+DateTime.UtcNow.Ticks+"\" />\0").ToCharArray());}
   catch{}finally{if(file!=0)try{Simulator.CloseScriptErrorFile(file);}catch{}}
  }
  public static void Finish(string result,string detail)
  {
   if(sDone)return;sDone=true;Log("RESULT; "+result+"; "+detail);
   uint file=0;
   try{
    Simulator.CreateScriptErrorFile(ref file);
    string body=String.Join("\n",Lines.ToArray()).Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;");
    string text="<?xml version=\"1.0\"?><OFB_Bench run=\""+RunId+"\" fixture=\""+SaveName+"\" result=\""+result+"\">"+body+"</OFB_Bench>\0";
    for(int start=0;start<text.Length;start+=8000){int n=Math.Min(8000,text.Length-start);string part=text.Substring(start,n);if(!part.EndsWith("\0"))part+="\0";Simulator.AppendToScriptErrorFile(file,part.ToCharArray());}
   }catch{}finally{if(file!=0)try{Simulator.CloseScriptErrorFile(file);}catch{}}
   if(TestWorld){Log("NATIVE_QUIT_SCHEDULED; save=false");Simulator.AddObject(new QuitTask());}
  }
  [Persistable(false)] private sealed class LoadTask:Sims3.SimIFace.Task
  {
   private readonly DateTime Deadline=DateTime.UtcNow.AddMinutes(6);private DateTime Next;
   public override void Simulate()
   {
    if(sStarted||sDone){Simulator.DestroyObject(ObjectId);return;}
    if(DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddSeconds(1);
    if(DateTime.UtcNow>Deadline){Progress("LOAD_TIMEOUT");Simulator.DestroyObject(ObjectId);return;}
    try{
     PropertyInfo prop=typeof(GameStates).GetProperty("IsInMainMenuState",BindingFlags.NonPublic|BindingFlags.Static);
     if(prop==null){Progress("NO_MAIN_MENU_PROPERTY");Simulator.DestroyObject(ObjectId);return;}
     if(!(bool)prop.GetValue(null,null)||Responder.Instance==null||Responder.Instance.MainMenuModel==null)return;
     SaveGameMetadata metadata=new SaveGameMetadata();metadata.mSaveFile=SaveName;
     Responder.Instance.MainMenuModel.GetSaveFileDetails(ref metadata);
     Progress("LOAD_REQUEST");
     bool accepted=Responder.Instance.MainMenuModel.LoadAndTransitionToSaveGame(SaveName,metadata);
     Progress(accepted?"LOAD_ACCEPTED":"LOAD_REJECTED");
     Simulator.DestroyObject(ObjectId);
    }catch(Exception ex){Progress("LOAD_ERROR "+ex.GetType().Name);Simulator.DestroyObject(ObjectId);}
   }
  }
  [Persistable(false)] private sealed class QuitTask:Sims3.SimIFace.Task
  {
   // The external runner archives logs live; a short grace keeps the last writes.
   private readonly DateTime Earliest=DateTime.UtcNow.AddSeconds(8);
   public override void Simulate()
   {if(DateTime.UtcNow<Earliest)return;Simulator.DestroyObject(ObjectId);if(TestWorld){Log("NATIVE_QUIT_REQUEST");OFBDebug.Disable("bench quit");GameStates.TransitionToGameStateQuitNoCheck();}}
  }
  // ---------------------------------------------------------------- scenarios
  // TS3's mscorlib lacks what C# iterators need, so the script is an explicit
  // queue of phases polled by one task (every 250 ms of real time).
  public delegate bool Poll();
  public sealed class Phase{public string Name;public Poll Tick;public Phase(string n,Poll t){Name=n;Tick=t;}}
  private static readonly List<Phase> Plan=new List<Phase>();
  private static void Add(string name,Poll tick){Plan.Add(new Phase(name,tick));}
  private static void Wait(string name,double seconds){DateTime until=DateTime.MinValue;Add(name,delegate{if(until==DateTime.MinValue)until=DateTime.UtcNow.AddSeconds(seconds);return DateTime.UtcNow>=until;});}
  public delegate void Act();
  private static void Do(string name,Act action){Add(name,delegate{action();return true;});}
  [Persistable(false)] private sealed class ScenarioTask:Sims3.SimIFace.Task
  {
   private readonly DateTime Deadline=DateTime.UtcNow.AddMinutes(RealMinutes());
   // 12 min base; the restaurant service needs 50; each business scenario up to 18 more.
   private static double RealMinutes(){double m=Scenarios.IndexOf("restaurant")>=0?50:12;foreach(string s in Scenarios.Split(',')){string n=s.Trim();if(n=="shop"||n=="clothing"||n=="salon"||n=="owned"||n=="produce"||n=="produce_cold"||n=="ticket"||n=="pets"||n=="pets_native")m+=18;if(n=="workbench")m+=30;if(n=="venues")m+=22;if(n=="changes0410")m+=30;if(n=="gallery0410")m+=16;if(n=="food_basket"||n=="salon_pump"||n=="effects"||n=="effectscenes")m+=12;if(n=="produce")m+=25;if(n=="booth_romance")m+=30;if(n=="business_travel")m+=20;if(n=="business_devices")m+=15;if(n=="schedule")m+=15;if(n=="cas_parity")m+=12;if(n=="cas_tiles")m+=10;if(n=="cas_mouse")m+=10;if(n=="pet_cas")m+=8;if(n=="salon_native"||n=="clothing_buy_native"||n=="clothing_try_native"||n=="clothing_style_native"||n=="uniform_native")m+=10;if(n=="manager")m+=14;if(n=="massage_business")m+=20;if(n=="post_swap")m+=50;if(n=="ui_tour")m+=20;if(n=="hire_native"||n=="town_bar")m+=10;if(n=="staff_cap")m+=12;if(n=="town_community")m+=16;if(n=="massage")m+=30;if(n=="lemonade")m+=20;if(n=="employees")m+=24;if(n=="hired_salon")m+=20;if(n=="hired_restaurant")m+=10;if(n=="catalog")m+=14;if(n=="soak")m+=50;if(n=="community_soak")m+=40;if(n=="soak_load")m+=32;if(n=="estate")m+=26;if(n=="formal_job")m+=20;if(n=="servo_occult")m+=16;}return m;}private DateTime Next;private bool Planned;
   public override void Simulate()
   {
    if(sDone||!TestWorld){Simulator.DestroyObject(ObjectId);return;}
    string current=Plan.Count==0?"none":Plan[0].Name;
    if(DateTime.UtcNow>Deadline){Finish("TIMEOUT","real-time deadline; phase="+current);Simulator.DestroyObject(ObjectId);return;}
    if(DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddMilliseconds(250);
    // The grocery window is a game state of its own: only its answer runs meanwhile.
    if(Bootstrap.Ready&&!GameStates.IsLiveState&&UIManager.GetModalWindow()is ShoppingController){try{DismissModal();}catch(ResetException){throw;}catch(Exception ex){Log("HOUSEKEEPING_ERROR; "+ex.Message);}return;}
    if(!Bootstrap.Ready||(!GameStates.IsLiveState&&!sAnyState))return;
    if(DateTime.UtcNow>=sNextSweep){sNextSweep=DateTime.UtcNow.AddSeconds(1);try{DismissModal();if(F!=null&&F.Stove!=null&&!F.KitchenRetired&&!sRestaurant)F.ClearView();}catch(ResetException){throw;}catch(Exception ex){Log("HOUSEKEEPING_ERROR; "+ex.Message);}}
    try{
     if(!Planned){Planned=true;BuildPlan();}
     while(Plan.Count>0&&!sDone){Phase p=Plan[0];if(!p.Tick())return;Plan.RemoveAt(0);}
     if(Plan.Count==0||sDone)Simulator.DestroyObject(ObjectId);
    }catch(ResetException){throw;}
    catch(Exception ex){Finish("ERROR","phase="+current+"; "+ex);Simulator.DestroyObject(ObjectId);}
   }
  }
  // pet_cas keeps ticking inside full CAS (the plan normally waits for live mode).
  private static bool sAnyState;
  private static Fixture F;private static int sPassed,sFailed;private static DateTime sNextSweep,sKeepModal;
  // The restaurant scenario runs on its own lot with its own camera: no home-stove view housekeeping.
  private static bool sRestaurant;
  // The main menu's "script mods found" box (MainMenu.DoModContentCheck ->
  // ModInfoDialog) stays on top of the loaded world; tips can pop up too.
  // The copy is never saved, so the bench just takes any modal window off screen.
  private static WindowBase sSeenModal;private static DateTime sSeenModalAt;
  private static ModalDialog ModalOwner(WindowBase w)
  {
   // UI events live in UIManager.mEventRegistry[WinHandle].EventTypesAndCallbacks (glue objects holding the delegates).
   if(w==null)return null;
   try{FieldInfo reg=typeof(UIManager).GetField("mEventRegistry",BindingFlags.Static|BindingFlags.NonPublic);System.Collections.IDictionary map=reg==null?null:reg.GetValue(null)as System.Collections.IDictionary;
    FieldInfo hf=typeof(WindowBase).GetField("mWinHandle",BindingFlags.Instance|BindingFlags.NonPublic);object h=hf==null?null:hf.GetValue(w);
    if(map!=null&&h!=null&&map.Contains(h))return FindOwner(map[h],w,0);}catch(ResetException){throw;}catch(Exception ex){Log("DIALOG_OWNER_FAIL; "+ex.GetType().Name);}
   return null;
  }
  private static ModalDialog FindOwner(object o,WindowBase w,int depth)
  {
   if(o==null||depth>4)return null;
   Delegate d=o as Delegate;if(d!=null){foreach(Delegate one in d.GetInvocationList()){ModalDialog m=one.Target as ModalDialog;if(m!=null&&m.ModalDialogWindow==w)return m;}return null;}
   System.Collections.IEnumerable e=o as System.Collections.IEnumerable;if(e!=null&&!(o is string)){foreach(object x in e){object v=x;if(x is System.Collections.DictionaryEntry)v=((System.Collections.DictionaryEntry)x).Value;else{PropertyInfo vp=x==null?null:x.GetType().GetProperty("Value");if(vp!=null&&x.GetType().Name.StartsWith("KeyValuePair"))v=vp.GetValue(x,null);}ModalDialog m=FindOwner(v,w,depth+1);if(m!=null)return m;}return null;}
   if(o is WindowBase||o.GetType().IsPrimitive)return null;
   for(Type t=o.GetType();t!=null&&t!=typeof(object);t=t.BaseType)foreach(FieldInfo f in t.GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly)){if(f.FieldType.IsPrimitive||f.FieldType==typeof(string))continue;object v=null;try{v=f.GetValue(o);}catch(Exception){}ModalDialog m=FindOwner(v,w,depth+1);if(m!=null)return m;}
   return null;
  }
  // A scenario answers the next ObjectPickerDialog like a player (0.38.27 staff picker): after 4 s on screen
  // (frames for the video review) the row whose item matches is selected and Select is pressed.
  internal static Predicate<object> sPick,sNextPick;internal static string sPickName,sNextPickName;internal static int sPriceBand=-1;internal static bool sAcceptText,sAcceptOk;internal static List<object> sPickerItems=new List<object>();
  private static object Member(object o,string name)
  {
   for(Type t=o==null?null:o.GetType();t!=null;t=t.BaseType){FieldInfo f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);if(f!=null)return f.GetValue(o);PropertyInfo p=t.GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);if(p!=null&&p.GetIndexParameters().Length==0)return p.GetValue(o,null);}
   return null;
  }
  private static string Describe(ObjectPicker.RowInfo info)
  {
   string text="";if(info.ColumnInfo!=null)foreach(ObjectPicker.ColumnInfo c in info.ColumnInfo){ObjectPicker.TextColumn tc=c as ObjectPicker.TextColumn;ObjectPicker.ThumbAndTextColumn th=c as ObjectPicker.ThumbAndTextColumn;text+=(text.Length==0?"":" / ")+(th!=null?"[foto]"+th.BodyText:tc!=null?tc.BodyText:c.GetType().Name);}
   return text;
  }
  private static bool AnswerPicker(ModalDialog owner)
  {
   ObjectPickerDialog dialog=owner as ObjectPickerDialog;if(dialog==null)return false;Predicate<object> pick=sPick;string name=sPickName;sPick=null;
   try{
    ObjectPicker picker=Member(dialog,"mTable")as ObjectPicker;object table=Member(picker,"mTable");if(table==null){Log("PICKER_FAIL; no table");return false;}
    int n=(int)Member(table,"NumberRows");MethodInfo get=table.GetType().GetMethod("GetRow",new Type[]{typeof(int)});ObjectPicker.RowInfo hit=null;sPickerItems.Clear();
    for(int i=0;i<n;i++){object row=get.Invoke(table,new object[]{i});ObjectPicker.RowInfo info=Member(Member(row,"RowController"),"Item")as ObjectPicker.RowInfo;if(info==null)continue;sPickerItems.Add(info.Item);Log("PICKER_ROW; i="+i+"; "+Describe(info));if(hit==null&&pick!=null&&pick(info.Item))hit=info;}
    if(hit==null){Log("PICKER_NO_MATCH; want="+name+"; rows="+n);return false;}
    picker.Selected=new List<ObjectPicker.RowInfo>{hit};Button ok=Member(dialog,"mOkayButton")as Button;if(ok!=null)ok.Enabled=true;
    object id=Member(dialog,"OkayID");MethodInfo end=null;for(Type t=typeof(ObjectPickerDialog);t!=null&&end==null;t=t.BaseType)end=t.GetMethod("EndDialog",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly,null,new Type[]{typeof(uint)},null);
    end.Invoke(dialog,new object[]{(uint)id});Log("PICKER_CHOSEN; want="+name+"; row="+Describe(hit));return true;
   }catch(ResetException){throw;}catch(Exception ex){Log("PICKER_FAIL; "+ex.GetType().Name+": "+ex.Message);return false;}
  }
  // 0.38.28: the native staff window (StaffPickerDialog) answers like a player: select the row and accept, or cancel.
  private static bool AnswerStaff(ModalDialog owner)
  {
   StaffPickerDialog dialog=owner as StaffPickerDialog;if(dialog==null)return false;Predicate<object> pick=sPick;string name=sPickName;sPick=null;
   try{
    sPickerItems.Clear();List<object> items=dialog.Items;for(int i=0;i<items.Count;i++){sPickerItems.Add(items[i]);Log("PICKER_ROW; i="+i+"; native; "+dialog.Describe(items[i]));}
    object hit=null;if(pick!=null)foreach(object item in items)if(pick(item)){hit=item;break;}
    if(hit==null)Log("PICKER_NO_MATCH; native; want="+name+"; rows="+items.Count);else Log("PICKER_CHOSEN; native; want="+name+"; row="+dialog.Describe(hit));
    dialog.Choose(pick);if(hit!=null&&sNextPick!=null){sPick=sNextPick;sPickName=sNextPickName;sNextPick=null;}return true;
   }catch(ResetException){throw;}catch(Exception ex){Log("PICKER_FAIL; native; "+ex.GetType().Name+": "+ex.Message);return false;}
  }
  // 0.40.19: the grocery window. sShop says how many units of each row to put in the cart; five seconds later (video) Buy is pressed.
  internal static Converter<object,int> sShop;private static DateTime sShopAt=DateTime.MinValue;private static bool sShopFull;internal static string sShopLog="";
  private static object Hidden(object o,string name,params object[] args)
  {for(Type t=o.GetType();t!=null;t=t.BaseType)foreach(MethodInfo m in t.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))if(m.Name==name&&m.GetParameters().Length==args.Length)return m.Invoke(o,args);throw new MissingMethodException(name);}
  private static void AnswerShop(ShoppingController shop)
  {
   DateTime now=DateTime.UtcNow;if(sShopAt==DateTime.MinValue){sShopAt=now.AddSeconds(5);sShopFull=false;return;}if(now<sShopAt)return;
   try{
    if(!sShopFull&&sShop!=null)
    {
     sShopFull=true;sShopAt=now.AddSeconds(6);object table=Member(shop,"mStoreTable");int n=(int)Member(table,"NumberRows"),units=0;MethodInfo get=table.GetType().GetMethod("GetRow",new Type[]{typeof(int)});sShopLog="rows="+n+": ";
     for(int i=0;i<n;i++){IShopItem item=Member(Member(get.Invoke(table,new object[]{i}),"RowController"),"ShopItem")as IShopItem;if(item==null)continue;int want=sShop(item);ILimitedQuantityShopUIItem lim=item as ILimitedQuantityShopUIItem;sShopLog+=item.DisplayName+" "+item.ActualPrice+(lim==null?"":" x"+lim.Quantity)+(item.Thumbnail==ThumbnailKey.kInvalidThumbnailKey?" NOPIC":"")+(want>0?" WANT"+want:"")+", ";if(want>0){Hidden(shop,"AddItem",item,want);units+=want;}}
     sShop=null;Button buy=Member(shop,"mPurchaseListButton")as Button;Log("SHOP_WINDOW; units="+units+"; canBuy="+(buy!=null&&buy.Enabled)+"; total="+((WindowBase)Member(shop,"mTotalText")).Caption+"; "+sShopLog);return;
    }
    Button ok=Member(shop,"mPurchaseListButton")as Button;bool press=sShopFull&&ok!=null&&ok.Enabled;sShopAt=now.AddSeconds(5);sShopFull=false;Log("SHOP_WINDOW_END; buy="+press);
    Hidden(shop,press?"OnAcceptListClick":"OnClose",null,new UIButtonClickEventArgs());
   }catch(ResetException){throw;}catch(Exception ex){sShop=null;sShopAt=now.AddSeconds(5);Log("SHOP_WINDOW_FAIL; "+(ex.InnerException??ex));}
  }
  private static void DismissModal()
  {
   if(DateTime.UtcNow<sKeepModal)return;WindowBase w=UIManager.GetModalWindow();if(w==null||!w.Visible){sSeenModal=null;sShopAt=DateTime.MinValue;return;}
   if(w is ShoppingController){AnswerShop((ShoppingController)w);return;}
   // Ending a modal in the same instant it appears (bench 20261210_044011: 0.09 s) leaves its Show() waiting and the game
   // paused for good; only dismiss a modal that has been up for a moment, as a player would.
   if(w!=sSeenModal){sSeenModal=w;sSeenModalAt=DateTime.UtcNow;return;}if((DateTime.UtcNow-sSeenModalAt).TotalSeconds<(sPick!=null?4:1.5))return;sSeenModal=null;
   // Answer like a player pressing Cancel/Esc: the owning ModalDialog ends itself, resumes the simulator and returns from Show().
   // Hiding the window and calling UIManager.EndModal skipped that and left PauseSimulator dialogs paused for good (bench 20261210_045752).
   ModalDialog owner=ModalOwner(w);if(owner is ObjectPickerDialog&&AnswerPicker(owner))return;if(owner is StaffPickerDialog&&AnswerStaff(owner))return;
   if(sPriceBand>=0&&owner is PetPriceDialog){try{TicketPriceChoice choice=(TicketPriceChoice)Member(owner,"Choice");if(choice.Band!=sPriceBand){choice.Select(sPriceBand);Hidden(owner,"Draw",true);Log("PRICE_WINDOW; band="+sPriceBand+"; rate="+choice.Rate);sSeenModal=w;sSeenModalAt=DateTime.UtcNow.AddSeconds(4);return;}sPriceBand=-1;owner.OnTriggerOk();Log("PRICE_ACCEPTED");return;}catch(ResetException){throw;}catch(Exception ex){sPriceBand=-1;Log("PRICE_FAIL; "+ex);}}
   if(sAcceptOk&&(owner is TwoButtonDialog||owner is WageDialog)){try{string kind=owner.GetType().Name;if(owner is WageDialog)typeof(WageDialog).GetMethod("Accept",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(owner,null);else owner.OnTriggerOk();Log("DIALOG_ACCEPTED; dialog="+kind);return;}catch(ResetException){throw;}catch(Exception ex){Log("DIALOG_ACCEPT_FAIL; "+ex.GetType().Name);}}
   if(sAcceptText&&owner is StringInputDialog){try{owner.OnTriggerOk();Log("DIALOG_ACCEPTED; dialog=StringInputDialog");return;}catch(ResetException){throw;}catch(Exception ex){Log("DIALOG_ACCEPT_FAIL; "+ex.GetType().Name);}}
   if(owner!=null){try{owner.OnTriggerCancel();Log("DIALOG_CANCELLED; dialog="+owner.GetType().Name);return;}catch(ResetException){throw;}catch(Exception ex){Log("DIALOG_CANCEL_FAIL; "+ex.GetType().Name);}}
   w.Visible=false;bool ended=false;try{ended=UIManager.EndModal(w);}catch(Exception){}
   Log("DIALOG_DISMISSED; window="+w.GetType().Name+"; endModal="+ended);
  }
  private static void BuildPlan()
  {
   Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
   F=new Fixture();
   Wait("settle",5);
   if(Mode=="prepare"){PreparePlan();return;}
   // 0.38.37 playtest: soak / soak_load run on a real save as it is (no bench fixture, no view housekeeping).
   bool soak=Scenarios=="soak"||Scenarios=="soak_load";
   if(!soak){Add("fixture",delegate{return F.Build();});
   Wait("fixture_settle",3);}
   List<string> order=new List<string>(),later=new List<string>();string[] kitchen={"cook","cook1","cook2","cook3","simmer","prepare","pickup_carry","podium","seated"};
   foreach(string raw0 in Scenarios.Split(',')){string n0=raw0.Trim();if(n0.Length==0)continue;if(Array.IndexOf(kitchen,n0)>=0)order.Add(n0);else later.Add(n0);}
   order.AddRange(later);Do("order",delegate{Log("BENCH_ORDER; "+String.Join(",",order.ToArray()));});
   foreach(string raw in order)
   {
    string name=raw.Trim();if(name.Length==0)continue;
    ScenarioResult r=new ScenarioResult();
    Do("begin "+name,delegate{Log("SCENARIO_BEGIN; "+name);});
    if(name=="cook")F.Cook(r,0);else if(name=="cook1")F.Cook(r,1);else if(name=="cook2")F.Cook(r,2);else if(name=="cook3")F.Cook(r,3);
    else if(name=="simmer")F.Simmer(r);else if(name=="prepare")F.Prepare(r);
    else if(name=="pickup_carry")F.PickupCarry(r);
    else if(name=="podium")F.Podium(r);else if(name=="seated")F.SeatedDiner(r);
    else if(name=="restaurant")F.Restaurant(r);
    else if(name=="public_produce")F.PublicProduceScenario(r);else if(name=="storage_save")F.StorageSaveScenario(r);else if(name=="storage_load")F.StorageLoadScenario(r);else if(name=="register_choice")F.RegisterChoiceScenario(r);else if(name=="shop")F.ShopScenario(r);else if(name=="clothing")F.ClothingScenario(r);else if(name=="booth_romance")F.BoothRomanceScenario(r);else if(name=="business_travel")F.BusinessTravelScenario(r);else if(name=="estate")F.EstateScenario(r);else if(name=="ofb_gaps")F.OfbGapsScenario(r);else if(name=="servo_occult")F.ServoOccultScenario(r);else if(name=="formal_job")F.FormalJobScenario(r);else if(name=="business_devices")F.BusinessDevicesScenario(r);else if(name=="venues")F.VenuesScenario(r);else if(name=="changes0410")F.Changes0410Scenario(r);else if(name=="gallery0410")F.Gallery0410(r);else if(name=="food_basket")F.FoodBasketScenario(r);else if(name=="salon_pump")F.SalonPumpScenario(r);else if(name=="effects")F.EffectsScenario(r);else if(name=="effectscenes")F.EffectScenesScenario(r);else if(name=="salon_native")F.SalonNativeScenario(r);else if(name=="clothing_buy_native")F.ClothingBuyNativeScenario(r);else if(name=="clothing_try_native")F.ClothingPickNativeScenario(r,true);else if(name=="clothing_style_native")F.ClothingPickNativeScenario(r,false);else if(name=="uniform_native")F.UniformNativeScenario(r);else if(name=="cas_parity")F.CasParityScenario(r);else if(name=="cas_tiles")F.CasTilesScenario(r);else if(name=="cas_mouse")F.CasMouseScenario(r);else if(name=="pet_cas")F.PetCasScenario(r);else if(name=="salon")F.SalonScenario(r);else if(name=="owned")F.OwnedScenario(r);else if(name=="ticket")F.TicketScenario(r);else if(name=="pets"||name=="pets_native")F.PetsScenario(r);else if(name=="workbench")F.WorkbenchScenario(r);else if(name=="massage")F.MassageScenario(r);else if(name=="lemonade")F.LemonadeScenario(r);else if(name=="employees")F.EmployeesScenario(r);else if(name=="hired_salon")F.HiredSalonScenario(r);else if(name=="hired_restaurant")F.HiredRestaurant(r);else if(name=="catalog")F.CatalogScenario(r);else if(name=="schedule")F.ScheduleScenario(r);else if(name=="manager")F.ManagerScenario(r);else if(name=="massage_business")F.SpaScenario(r);else if(name=="post_swap")F.PostSwapScenario(r);else if(name=="ui_tour")F.UiTourScenario(r);else if(name=="ui_native")F.UiNativeScenario(r);else if(name=="hire_native")F.HireNativeScenario(r);else if(name=="town_bar")F.TownBarScenario(r);else if(name=="staff_cap")F.StaffCapScenario(r);else if(name=="town_community")F.TownCommunityScenario(r);else if(name=="soak")F.SoakScenario(r,false);else if(name=="soak_load")F.SoakScenario(r,true);
    else if(name=="awning_icons")F.AwningIconsScenario(r);else if(name=="signs")F.SignsScenario(r);else if(name=="produce"||name=="produce_cold"){Fixture.ProduceCold=name=="produce_cold";F.ProduceScenario(r);}else if(name=="produce_look")F.ProduceLookScenario(r);
    else if(name=="community_soak")F.CommunitySoakScenario(r);
    else r.Detail="unknown scenario";
    Do("end "+name,delegate{Log("SCENARIO_END; "+name+"; ok="+r.Ok+"; detail="+r.Detail);if(r.Ok)sPassed++;else sFailed++;Fixture.StandUp(Sim.ActiveActor);});
    Wait("gap "+name,2);
   }
   if(!soak)Do("cleanup",delegate{F.Cleanup();});
   Do("finish",delegate{Finish(sFailed==0&&sPassed>0?"PASS":"FAIL","passed="+sPassed+"; failed="+sFailed);});
  }
  // ------------------------------------------------------------ clean world
  private static void PreparePlan()
  {
   Do("clean world",delegate{CleanWorld.Run();});
   Wait("clean_settle",8);
   Do("save",delegate{
    // An empty OptionsModel.SaveName makes the game ask for a name (modal, game
    // paused): name the save after the copy so it is written in place.
    try{Sims3.Gameplay.UI.OptionsModel om=Responder.Instance.OptionsModel as Sims3.Gameplay.UI.OptionsModel;if(om!=null){om.SaveName=SaveName.Substring(0,SaveName.Length-6);Log("SAVE_NAME; "+om.SaveName);}}catch(Exception ex){Log("SAVE_NAME_ERROR; "+ex.Message);}
    bool ok=false;try{ok=Responder.Instance.OptionsModel.SaveGame(true,true,false);}catch(Exception ex){Log("SAVE_ERROR; "+ex.GetType().Name+"; "+ex.Message);}
    Log("SAVE_REQUEST; ok="+ok);});
   DateTime limit=DateTime.MinValue;
   Add("save_wait",delegate{
    if(limit==DateTime.MinValue)limit=DateTime.UtcNow.AddMinutes(4);
    bool busy=false;try{busy=Responder.Instance.OptionsModel.SaveGameInProgress;}catch(Exception){}
    if(busy&&DateTime.UtcNow<limit)return false;
    Log("SAVE_DONE; busy="+busy);return true;});
   Do("finish",delegate{Finish(CleanWorld.Ok?"PASS":"FAIL","prepared="+CleanWorld.Ok+"; "+CleanWorld.Summary);});
  }
  public static class CleanWorld
  {
   public static bool Ok;public static string Summary="";
   private static Sim Make(Household home,CASAgeGenderFlags gender,string role,Vector3 at)
   {
    SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,gender,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return null;
    d.FirstName="Bench";d.LastName=role;home.Add(d);Sim s=d.Instantiate(at);Log("CLEAN_SIM; role="+role+"; ok="+(s!=null));return s;
   }
   private static void Kill(SimDescription d)
   {
    if(d==null)return;
    try{if(d.CreatedSim!=null&&!d.CreatedSim.HasBeenDestroyed)d.CreatedSim.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("CLEAN_WARN; destroy sim "+d.FullName+"; "+ex.Message);}
   }
   public static void Run()
   {
    Household home=Household.ActiveHousehold;Lot lot=home==null?null:home.LotHome;
    if(home==null||lot==null){Summary="no active household with a home lot";Log("CLEAN_BLOCKED; "+Summary);return;}
    FieldInfo listField=typeof(Household).GetField("sHouseholdList",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
    List<Household> all=listField==null?new List<Household>():new List<Household>((List<Household>)listField.GetValue(null));
    int lots=0;foreach(object o in LotManager.AllLots)lots++;
    Log("CLEAN_BEGIN; households="+all.Count+"; lots="+lots+"; home="+home.Name+"; lot="+lot.LotId+"; entry="+lot.EntryPoint()+"; center="+lot.GetCenterPosition());
    // 1. The bench household: the active household keeps only "Bench chef" and
    //    "Bench waiter" (an unregistered household is culled by the game).
    Vector3 street=lot.EntryPoint();
    Sim chef=Make(home,CASAgeGenderFlags.Male,"chef",street),waiter=Make(home,CASAgeGenderFlags.Female,"waiter",street);
    if(chef==null||waiter==null){Summary="bench sims not created";return;}
    try{PlumbBob.ForceSelectActor(chef);}catch(Exception ex){Log("CLEAN_WARN; select "+ex.Message);}
    int removed=0;
    foreach(SimDescription d in new List<SimDescription>(home.SimDescriptions))
    {if(d==chef.SimDescription||d==waiter.SimDescription)continue;Kill(d);try{home.Remove(d);d.Dispose();removed++;}catch(Exception ex){Log("CLEAN_WARN; remove "+d.FullName+"; "+ex.Message);}}
    // 2. Every other non-special household goes (as Household cleanup does).
    int houses=0;
    foreach(Household h in all)
    {
     if(h==null||h==home||h.IsSpecialHousehold)continue;
     foreach(SimDescription d in new List<SimDescription>(h.SimDescriptions))Kill(d);
     try{h.Dispose();houses++;}catch(Exception ex){Log("CLEAN_WARN; household "+h.Name+"; "+ex.Message);}
    }
    // 3. Any other instantiated Sim (townies, service NPCs) leaves the world.
    int sims=0;
    foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>())
    {if(s==null||s.Household==home||s.HasBeenDestroyed)continue;try{s.Destroy();sims++;}catch(Exception ex){Log("CLEAN_WARN; sim "+s.FullName+"; "+ex.Message);}}
    // 4. Every lot except the world lot is bulldozed. The bench Sims wait on the
    //    street while their own lot is bulldozed, then return to its centre.
    int dozed=0;
    foreach(Lot l in new List<Lot>(LotManager.Lots))
    {
     if(l==null||l.IsWorldLot||l==lot)continue;
     try{l.Bulldoze(true,false);dozed++;}catch(Exception ex){Log("CLEAN_WARN; bulldoze "+l.LotId+"; "+ex.Message);}
    }
    Vector3 away=street+(street-lot.GetCenterPosition())*0.6f;
    chef.SetPosition(away);waiter.SetPosition(away+new Vector3(1,0,0));
    try{lot.Bulldoze(true,true);dozed++;}catch(Exception ex){Log("CLEAN_WARN; bulldoze home "+ex.Message);}
    Vector3 c=lot.GetCenterPosition(),to,fw;
    if(World.FindGoodLocation(chef.ObjectId,new World.FindGoodLocationParams(c),out to,out fw))chef.SetPosition(to);
    if(World.FindGoodLocation(waiter.ObjectId,new World.FindGoodLocationParams(c+new Vector3(1.2f,0,0)),out to,out fw))waiter.SetPosition(to);
    int left=0;foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>())left++;
    int remaining=listField==null?-1:((List<Household>)listField.GetValue(null)).Count;
    Ok=!chef.HasBeenDestroyed&&!waiter.HasBeenDestroyed&&home.SimDescriptions.Count==2;
    Summary="removedMembers="+removed+"; households="+houses+"; sims="+sims+"; lots="+dozed+"; simsLeft="+left+"; householdsLeft="+remaining+"; chef="+chef.Position+"; waiter="+waiter.Position;
    Log("CLEAN_END; ok="+Ok+"; "+Summary);
   }
  }
  public sealed class ScenarioResult{public bool Ok;public string Detail="";}
  // Runs one production step on the actor's own interaction thread.
  public sealed class Runner
  {
   public bool Done,Ok,Queued;public string Error;public DateTime Deadline;
   public bool Start(Sim actor,GameObject target,string label,BenchStep step)
   {
    BenchAction.Definition d=new BenchAction.Definition(label,step,this);
    InteractionInstance i=d.CreateInstance(target,actor,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,false);
    Queued=actor.InteractionQueue.AddNext(i);if(!Queued){Done=true;Error="not queued";}return Queued;
   }
  }
  // Queue "start step" + "await step" phases; result goes into r.
  private static void Step(ScenarioResult r,string label,double seconds,StartStep start,BenchStep body)
  {
   Runner run=new Runner();
   Add("start "+label,delegate{Sim a;GameObject t;start(out a,out t);run.Deadline=DateTime.UtcNow.AddSeconds(seconds);run.Start(a,t,label,body);return true;});
   Add("await "+label,delegate{
    if(!run.Done&&DateTime.UtcNow<run.Deadline)return false;
    if(!run.Done){run.Error="timeout";Log("STEP_TIMEOUT; "+label);}
    Log("STEP_DONE; "+label+"; ok="+run.Ok+(run.Error==null?"":"; error="+run.Error));
    r.Detail+=label+"="+run.Ok+(run.Error==null?"":"("+run.Error+")")+"; ";r.Ok=(r.Detail.IndexOf("=False")<0);return true;});
  }
  public delegate void StartStep(out Sim actor,out GameObject target);
  public sealed class Fixture
  {
   public Household House;public Sim Chef,Waiter;public RestaurantStove Stove;public RestaurantTray Tray;public RestaurantParty Party=new RestaurantParty();
   private readonly List<GameObject> Owned=new List<GameObject>();
   public bool Build()
   {
    Sim anchor=Sim.ActiveActor;if(anchor==null){Finish("BLOCKED","No active Sim in the copied save");return true;}
    Log("FIXTURE_ANCHOR; sim="+anchor.FullName+"; lot="+(anchor.LotCurrent==null?0:anchor.LotCurrent.LotId)+"; position="+anchor.Position);
    Stove=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x47C8C3595105F71E,0x319E4F1D,0))as RestaurantStove;
    if(Stove==null){Finish("BLOCKED","RestaurantStove OBJD 47C8C3595105F71E did not create");return true;}
    Owned.Add(Stove);
    World.FindGoodLocationParams fgl=new World.FindGoodLocationParams(anchor.Position+anchor.ForwardVector*3f);
    if(!GlobalFunctions.PlaceAtGoodLocation(Stove,fgl,false)){Finish("BLOCKED","No free spot for the stove near the active Sim");return true;}
    Stove.AddToWorld();Log("FIXTURE_STOVE; id="+Stove.ObjectId+"; position="+Stove.Position+"; forward="+Stove.ForwardVector);
    Tray=RestaurantService.CreateTray(Party);Owned.Add(Tray);if(Tray.Dome!=null)Owned.Add(Tray.Dome);
    if(!Tray.ParentToSlot(Stove,RestaurantService.TrayPass)){Finish("BLOCKED","Counter tray did not attach to TrayPass");return true;}
    Tray.AddToWorld();Tray.SetHiddenFlags(HiddenFlags.Everything);
    House=Household.ActiveHousehold;
    if(House==null||House.NumMembers>6){House=Household.Create();House.SetName("OFB Test Bench");Log("FIXTURE_HOUSEHOLD; own (unregistered: the game may cull it after ~50 s)");}
    else Log("FIXTURE_HOUSEHOLD; active="+House.Name+"; members="+House.NumMembers);
    foreach(Sim s in House.AllActors){if(s.SimDescription.FirstName=="Bench"&&s.SimDescription.LastName=="chef")Chef=s;if(s.SimDescription.FirstName=="Bench"&&s.SimDescription.LastName=="waiter")Waiter=s;}
    if(Chef!=null){Chef.SetPosition(Stove.Position+Stove.ForwardVector*1.6f-Right(Stove)*0.8f);Chef.Autonomy.IncrementAutonomyDisabled();Log("FIXTURE_SIM; role=chef; reused="+Chef.ObjectId);}
    if(Waiter!=null){Waiter.SetPosition(Stove.Position+Stove.ForwardVector*1.6f+Right(Stove)*0.8f);Waiter.Autonomy.IncrementAutonomyDisabled();Log("FIXTURE_SIM; role=waiter; reused="+Waiter.ObjectId);}
    if(Chef==null)Chef=Spawn(CASAgeGenderFlags.Male,Stove.Position+Stove.ForwardVector*1.6f-Right(Stove)*0.8f,"chef");
    if(Waiter==null)Waiter=Spawn(CASAgeGenderFlags.Female,Stove.Position+Stove.ForwardVector*1.6f+Right(Stove)*0.8f,"waiter");
    if(Chef==null||Waiter==null){Finish("BLOCKED","Bench Sims did not instantiate");return true;}
    Party.WaiterId=Waiter.SimDescription.SimDescriptionId;
    Frame();
    foreach(Sim s in Household.ActiveHousehold==null?new List<Sim>():new List<Sim>(Household.ActiveHousehold.AllActors))if(s!=Chef&&s!=Waiter)Park(s);
    ClearView();HideBlockers();BuildDining();Log("FIXTURE_READY");return true;
   }
   // ------------------------------------------------ customer fixtures
   public RestaurantHostStand Stand;public GameObject Table,Chair,Chair2;public Sim Kid;
   private static GameObject Make(string[] names)
   {
    foreach(string n in names){try{GameObject o=GlobalFunctions.CreateObjectOutOfWorld(n)as GameObject;if(o!=null){Log("FIXTURE_OBJECT; name="+n+"; type="+o.GetType().FullName);return o;}}catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_OBJECT_FAIL; name="+n+"; "+ex.Message);}}
    return null;
   }
   private bool Put(GameObject o,Vector3 near)
   {
    if(o==null)return false;Owned.Add(o);
    if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(near),false)){Log("FIXTURE_PLACE_FAIL; type="+o.GetType().Name);return false;}
    o.AddToWorld();return true;
   }
   private void BuildDining()
   {
    Vector3 p=Stove.Position,f=Stove.ForwardVector,r=Right(Stove);
    try{
     Stand=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x508CDBFFD6146595,0x319E4F1D,0))as RestaurantHostStand;
     if(Put(Stand,p+r*5f+f*1f))Log("FIXTURE_PODIUM; id="+Stand.ObjectId+"; position="+Stand.Position+"; forward="+Stand.ForwardVector);
    }catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_PODIUM_FAIL; "+ex.Message);}
    try{
     Table=Make(new string[]{"TableDiningClub","TableDiningCountryRound","TableDiningModern","TableDiningCheap"});
     if(Put(Table,p-r*5f+f*1.5f)){
      Log("FIXTURE_TABLE; id="+Table.ObjectId+"; position="+Table.Position+"; forward="+Table.ForwardVector);
      Chair=Make(new string[]{"ChairDiningModern","ChairDiningModerate","ChairDiningMission","ChairDiningClub","ChairDiningCountryCushion"});
      Chair2=Make(new string[]{"ChairDiningModern","ChairDiningModerate","ChairDiningMission","ChairDiningClub","ChairDiningCountryCushion"});
      IEatingSurface s=Table as IEatingSurface;int slotted=0;GameObject[] chairs={Chair,Chair2};
      if(s!=null&&s.FoodSlotPairs!=null)foreach(SlotPair pair in s.FoodSlotPairs){
       if(pair==null||slotted>=2)continue;GameObject c=chairs[slotted];if(c==null)break;
       if(!Owned.Contains(c)){Owned.Add(c);c.AddToWorld();}
       try{if(Table.GetContainedObject(pair.ChairSlot)==null&&c.ParentToSlot(Table,pair.ChairSlot)&&c.Parent==Table){slotted++;Log("FIXTURE_CHAIR; n="+slotted+"; slot="+pair.ChairSlot+"; position="+c.Position+"; forward="+c.ForwardVector);}}catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_CHAIR_SLOT_FAIL; "+ex.Message);}
      }
      if(slotted<2)Log("FIXTURE_CHAIR_UNSLOTTED; slotted="+slotted+"; pairs="+(s==null||s.FoodSlotPairs==null?-1:s.FoodSlotPairs.Length));
     }
    }catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_DINING_FAIL; "+ex.Message);}
    try{
     SimDescription kd=Genetics.MakeSim(CASAgeGenderFlags.Child,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);
     if(kd!=null){kd.FirstName="Bench";kd.LastName="child";House.Add(kd);Kid=kd.Instantiate(Stove.Position-Stove.ForwardVector*3f+Right(Stove)*1.5f);if(Kid!=null){Kid.Autonomy.IncrementAutonomyDisabled();Log("FIXTURE_SIM; role=child; id="+Kid.ObjectId);}}
    }catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_CHILD_FAIL; "+ex.Message);}
   }
   private void Look(Vector3 subject,Vector3 from,float height,float distance)
   {
    from.y=0;if(from.Length()<1e-3f)from=new Vector3(1,0,0);from.Normalize();
    Vector3 target=subject+new Vector3(0,height,0);Vector3 eye=subject+from*distance+new Vector3(0,height+0.6f,0);Eye=eye;Target=target;
    try{CameraController.SetPositionAndTarget(eye,target);Log("CAMERA_CUSTOMER; eye="+eye+"; target="+target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}
   }
   private void Aside(Sim keep)
   {
    foreach(Sim s in new Sim[]{Chef,Waiter,Kid}){if(s==null||s==keep||s.HasBeenDestroyed||s.Posture is Sims3.Gameplay.ActorSystems.SittingPosture)continue;Vector3 to,fw;if(World.FindGoodLocation(s.ObjectId,new World.FindGoodLocationParams(Stove.Position-Stove.ForwardVector*3f),out to,out fw))s.SetPosition(to);}
   }
   private static string Pose(Sim a){return "posture="+(a.Posture==null?"none":a.Posture.GetType().Name)+"; container="+(a.Posture==null||a.Posture.Container==null?"none":a.Posture.Container.GetType().Name)+"; holding="+a.IsHoldingAnything();}
   private static void Mark(Sim a,string what){Log("MARK; "+what+"; "+Pose(a));}
   private static void Hold(Sim a,float seconds){a.WaitForExitReason(seconds,ExitReason.Default);}
   // Production SmallLoop "Conversation - Do": native group talk + LoopIdle, then a short wait.
   private static void Converse(Sim a,string what,int rounds)
   {
    for(int i=0;i<rounds;i++){a.RegisterGroupTalk();a.LoopIdle();bool talk=a.ShouldDoGroupTalk();if(talk)a.DoGroupTalk(null,null,false);a.WaitForExitReason(1.5f,ExitReason.Default);a.UnregisterGroupTalk();Mark(a,"converse "+what+" "+i+" talk="+talk);}
   }
   // Podium: production RestaurantReception.Browse (NPC branch): Begin, Read x2, End. Adult, then child.
   public void Podium(ScenarioResult r)
   {
    foreach(string who in new string[]{"adult","child"}){
     string role=who;
     Step(r,"podium_"+role,120,delegate(out Sim a,out GameObject t){a=role=="adult"?Chef:Kid;t=Stand==null?(GameObject)Stove:Stand;},delegate(Sim a){
       if(Stand==null||a==null)throw new InvalidOperationException("no podium/actor");
       int index=role=="adult"?0:1;Vector3 front=Stand.Position+Stand.ForwardVector*(1.2f+index*.8f);
       if(!a.RouteToPointRadialRange(front,.1f,.6f))throw new InvalidOperationException("podium route failed");
       Aside(a);Hold(a,0.5f);Look(a.Position,a.ForwardVector*1.0f+Right(a)*0.8f,role=="adult"?1.05f:0.7f,role=="adult"?2.9f:2.2f);Mark(a,"podium_arrived "+role);Hold(a,1.5f);
       using(RestaurantMenuScene scene=new RestaurantMenuScene(a)){
        scene.Initialize();Mark(a,"browse_begin");if(!scene.Play("Begin"))return false;
        for(int i=1;i<=2;i++){Mark(a,"browse_read"+i);if(!scene.Play("Read"))return false;}
        // The Read loop keeps playing until End: adult side views of each elbow (the front view hides the joint behind the torso).
        if(role=="adult"){
         Look(a.Position,Right(a)*1.0f+a.ForwardVector*0.3f,1.05f,2.4f);Mark(a,"browse_side_right");Hold(a,2.5f);
         Look(a.Position,-Right(a)*1.0f+a.ForwardVector*0.3f,1.05f,2.4f);Mark(a,"browse_side_left");Hold(a,2.5f);
        }
        Mark(a,"browse_end");if(!scene.Play("End"))return false;
       }
       Mark(a,"browse_disposed");Hold(a,3f);Mark(a,"browse_after");return true;
      });
    }
   }
   // Seated diner: production SmallLoop order. Menu (2037), idle, glass sips
   // (2057 toggle) + put down (207B), idle, then the legacy Seated(water) path.
   private static bool Sit(Sim a,GameObject chair)
   {
    InteractionInstance sit=Sims3.Gameplay.InteractionsShared.Sit.Singleton.CreateInstance(chair,a,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true);
    bool sat=sit!=null&&sit.RunInteraction();Mark(a,"sat ok="+sat);return a.Posture is Sims3.Gameplay.ActorSystems.SittingPosture;
   }
   private bool PeerDiner(Sim a)
   {
    if(Chair2==null||!Sit(a,Chair2))throw new InvalidOperationException("peer not seated");
    RestaurantDiner d=new RestaurantDiner();d.SimId=a.SimDescription.SimDescriptionId;d.Table=Table;d.Chair=Chair2;Party.Diners.Add(d);
    Converse(a,"peer_start",4);
    using(RestaurantScene menu=new RestaurantScene(a,Party,Validate)){Mark(a,"peer_menu_begin");bool ok=menu.ReadMenu(d,1,null);Mark(a,"peer_menu_end ok="+ok);}
    Converse(a,"peer_menu",6);
    RestaurantScene glass=new RestaurantScene(a,Party,Validate);
    try{Mark(a,"peer_sip");glass.Sip(d,2);glass.PutGlassDown();Mark(a,"peer_glass_down");}finally{glass.Dispose();}
    Converse(a,"peer_glass",14);return true;
   }
   public void SeatedDiner(ScenarioResult r)
   {
    Runner peer=new Runner();
    Add("start seated_peer",delegate{peer.Deadline=DateTime.UtcNow.AddSeconds(300);peer.Start(Chef,Chair2==null?(GameObject)Stove:Chair2,"seated_peer",PeerDiner);return true;});
    Wait("peer_sit",8);
    Step(r,"seated",240,delegate(out Sim a,out GameObject t){a=Waiter;t=Chair==null?(GameObject)Stove:Chair;},delegate(Sim a){
      if(Chair==null||Table==null)throw new InvalidOperationException("no table/chair");
      if(!Sit(a,Chair))throw new InvalidOperationException("not seated");
      // Front view across the table (chair forward points at the table): both arms visible.
      Look(Chair.Position,Chair.ForwardVector*1.0f+Right(Chair)*0.45f,0.75f,2.6f);
      RestaurantDiner d=new RestaurantDiner();d.SimId=a.SimDescription.SimDescriptionId;d.Table=Table;d.Chair=Chair;Party.Diners.Add(d);
      Hold(a,2f);Mark(a,"seated_idle");
      // Side view for the menu read and its gap: thighs/knees against the chair front (away from the peer's chair).
      {Vector3 side=Right(Chair);if(Chair2!=null){Vector3 d2=Chair2.Position-Chair.Position;if(d2.x*side.x+d2.z*side.z>0)side=-side;}
       Look(Chair.Position,side*1.0f+Chair.ForwardVector*0.35f,0.45f,2.2f);Mark(a,"camera_side");}
      using(RestaurantScene menu=new RestaurantScene(a,Party,Validate)){Mark(a,"menu_begin");bool ok=menu.ReadMenu(d,2,null);Mark(a,"menu_end ok="+ok+"; failure="+menu.Failure);}
      // Production SmallLoop: no LoopIdle between a menu read and the next roll (log: 5-6 s gap).
      Mark(a,"menu_disposed");Hold(a,5f);Mark(a,"menu_gap_end");Look(Chair.Position,Chair.ForwardVector*1.0f+Right(Chair)*0.45f,0.75f,2.6f);Mark(a,"camera_front");Converse(a,"menu",2);Mark(a,"menu_after");
      RestaurantScene glass=new RestaurantScene(a,Party,Validate);
      try{
       for(int v=1;v<=3;v++){Mark(a,"sip"+v);if(!glass.Sip(d,v)){Mark(a,"sip_failed "+glass.Failure);break;}}
       Mark(a,"glass_down");bool down=glass.PutGlassDown();Mark(a,"glass_down_end ok="+down);
      }finally{glass.Dispose();}
      Mark(a,"glass_disposed");Hold(a,5f);Mark(a,"glass_gap_end");Converse(a,"glass",2);Mark(a,"glass_after");
      using(RestaurantScene water=new RestaurantScene(a,Party,Validate)){Mark(a,"water_begin");bool ok=water.Seated(d,true);Mark(a,"water_end ok="+ok);}
      Mark(a,"water_disposed");Hold(a,5f);Mark(a,"water_gap_end");Converse(a,"water",2);Mark(a,"water_after");
      return true;
     });
    Add("await seated_peer",delegate{if(!peer.Done&&DateTime.UtcNow<peer.Deadline)return false;Log("STEP_DONE; seated_peer; ok="+peer.Ok+(peer.Error==null?"":"; error="+peer.Error));return true;});
   }
   // ------------------------------------------------ full restaurant service
   // A public restaurant on the nearest unowned community lot: the mod discovers
   // it and generates host/chef/waiter (ClothingCommunity); NPC customers come
   // through the production visit (Admit + VisitCommunityLot) and the active Sim
   // dines with a companion through the same pie-menu commands a player clicks
   // (PieMenu.OnMenuItemSelect: parameters + ImmediateInteractionTask).
   public void Restaurant(ScenarioResult r)
   {
    Service s=new Service(this,r);
    Add("restaurant_build",delegate{return s.Build();});
    Add("restaurant_staff",delegate{return s.WaitStaff();});
    Add("restaurant_service",delegate{return s.Tick();});
    WaiterIdle idle=new WaiterIdle(this,r);
    Add("restaurant_waiter_idle",delegate{return idle.Tick();});
    Do("restaurant_report",delegate{s.Report();});
   }
   // 0.39.2: after the service, an idle waiter waits in the kitchen by the stove (TS2 'NPC - Server - Idle').
   public sealed class WaiterIdle
   {
    private readonly Fixture F;private readonly ScenarioResult R;private DateTime Deadline,NextLog;private bool Started;
    public WaiterIdle(Fixture f,ScenarioResult r){F=f;R=r;}
    public bool Tick()
    {
     DateTime now=DateTime.UtcNow;if(!Started){Started=true;Deadline=now.AddSeconds(120);}
     List<Sim> waiters=new List<Sim>();
     foreach(BusinessSession s in Market.Sessions)if(s.Business!=null)foreach(StaffData e in s.Business.Employees)if(!e.Quit&&e.Job==StaffJob.Waiter){SimDescription d=SimDescription.Find(e.SimId);if(d!=null&&d.CreatedSim!=null)waiters.Add(d.CreatedSim);}
     foreach(Sim w in waiters){
      InteractionInstance i=w.CurrentInteraction;string name=i==null?"none":i.GetType().Name;RestaurantWaiterDuty duty=i as RestaurantWaiterDuty;
      if(duty!=null&&duty.Ready||name=="WashHands"){Log("WAITER_IDLE_KITCHEN; waiter="+w.SimDescription.SimDescriptionId+"; interaction="+name+"; distanceToStove="+(duty==null||duty.Target==null?-1f:(w.Position-duty.Target.Position).Length()));F.AimAt(w,"waiter_kitchen");return true;}
     }
     if(now>=NextLog){NextLog=now.AddSeconds(10);string list="";foreach(Sim w in waiters)list+=(w.CurrentInteraction==null?"none":w.CurrentInteraction.GetType().Name)+",";Log("WAITER_IDLE_WATCH; waiters="+waiters.Count+"; current="+list);}
     if(now>Deadline){R.Detail+="waiter_idle=not_seen; ";Log("WAITER_IDLE_NOT_SEEN");return true;}
     return false;
    }
   }
   // ------------------------------------------------ public retail shop
   public void ShopScenario(ScenarioResult r){Business(r,"shop");}
   // Public clothing shop (racks, fitting booth, register) and public salon (chairs):
   // NPC visits only; the player paths open CAS-style dialogs (native validation).
   public void ClothingScenario(ScenarioResult r){Business(r,"clothing");}
   // 0.38.19 "Negocio..." on a computer / telephone answers for the DEVICE's lot; on a cell phone, for the Sim's lot.
   public void BusinessDevicesScenario(ScenarioResult r)
   {
    BizDevices b=new BizDevices(this,r);
    Add("business_devices_build",delegate{return b.Build();});
    Add("business_devices_run",delegate{return b.Tick();});
    Do("business_devices_report",delegate{b.Report();});
   }
   // Home business (owned). A community lot the household owns (bought free through the native RealEstateManager)
   // without a business, and an unowned community lot, each with a laptop. From home: the home laptop and the cell
   // phone manage the home business; the owned lot's laptop only offers "Registrar negocio en <lote>"; the unowned
   // lot's laptop offers nothing. Clicking "Registrar negocio" travels there, uses the laptop and asks to confirm.
   public sealed class BizDevices
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home,Owned,Foreign;private GameObject HomePc,OwnedPc,ForeignPc;
    private BusinessData Biz;private Sims3.Gameplay.RealEstate.PropertyData Bought;private readonly List<string> Results=new List<string>();private int OwnedStart=-1;
    private string State="menus";private DateTime At,Deadline,Follow,Watch,Idle=DateTime.MinValue,NativeAt;private bool Failed,Paused,Native,NativeLogged;private int Funds=-1;
    private void Autonomy(bool on){try{if(!on&&!Paused){Leader.Autonomy.IncrementAutonomyDisabled();Paused=true;}else if(on&&Paused){Leader.Autonomy.DecrementAutonomyDisabled();Paused=false;}}catch(ResetException){throw;}catch(Exception){}}
    public BizDevices(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="business_devices="+why+"; ";Log("BIZ_DEVICES_FAIL; "+why);sKeepModal=DateTime.MinValue;return true;}
    private GameObject Laptop(Lot lot,string what)
    {
     Vector3 c,fw,rt;float hf,hr;Service.Frame(lot,out c,out fw,out rt,out hf,out hr);
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld("ComputerLaptop",ProductVersion.BaseGame,"Sims3.Gameplay.Objects.Electronics.ComputerLaptop",null)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);
     // A laptop is used at a table with a chair, as a player would set it up.
     GameObject t=null;foreach(string tn in new string[]{"TableDiningClub","TableDiningCountryRound","TableDiningModern","TableDiningCheap"}){try{t=GlobalFunctions.CreateObjectOutOfWorld(tn)as GameObject;}catch(ResetException){throw;}catch(Exception){}if(t!=null)break;}
     bool onTable=false;int chairs=0;
     if(t!=null){F.Owned.Add(t);t.SetForward(fw);if(GlobalFunctions.PlaceAtGoodLocation(t,new World.FindGoodLocationParams(c+rt*1.5f),false)){t.AddToWorld();
       IEatingSurface es=t as IEatingSurface;if(es!=null&&es.FoodSlotPairs!=null)foreach(SlotPair pair in es.FoodSlotPairs){if(pair==null)continue;GameObject ch=null;foreach(string cn in new string[]{"ChairDiningModern","ChairDiningModerate","ChairDiningMission","ChairDiningClub"}){try{ch=GlobalFunctions.CreateObjectOutOfWorld(cn)as GameObject;}catch(ResetException){throw;}catch(Exception){}if(ch!=null)break;}
        if(ch==null)break;F.Owned.Add(ch);ch.AddToWorld();try{if(ch.ParentToSlot(t,pair.ChairSlot)&&ch.Parent==t)chairs++;}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_CHAIR_FAIL; "+ex.Message);}}
       // Every Slot the table's food slot pairs expose (other than the chair slot), then the generic containment slots.
       List<Slot> slots=new List<Slot>();string names="";
       // Native computer use matches the laptop against the surface's SurfaceSlots by ContainmentSlot (GetChairs); try those first.
       try{ISurface su=t as ISurface;if(su!=null&&su.Surface.AddOn!=null)foreach(SurfaceSlot ss in su.Surface.AddOn.SurfaceSlots){if(ss!=null&&!slots.Contains(ss.ContainmentSlot)){slots.Add(ss.ContainmentSlot);names+="surface="+ss.ContainmentSlot+"/chairs="+(ss.ChairSlots==null?0:ss.ChairSlots.Length)+",";}}}catch(ResetException){throw;}catch(Exception ex){names+="surfaceErr="+ex.GetType().Name+",";}
       if(es!=null&&es.FoodSlotPairs!=null)foreach(SlotPair pair in es.FoodSlotPairs){if(pair==null)continue;
        foreach(FieldInfo fi in pair.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))if(fi.FieldType==typeof(Slot)){Slot v=(Slot)fi.GetValue(pair);if(v!=pair.ChairSlot&&!slots.Contains(v)){slots.Add(v);names+=fi.Name+"="+v+",";}}
        foreach(PropertyInfo pi in pair.GetType().GetProperties(BindingFlags.Instance|BindingFlags.Public))if(pi.PropertyType==typeof(Slot)&&pi.GetIndexParameters().Length==0){Slot v=(Slot)pi.GetValue(pair,null);if(v!=pair.ChairSlot&&!slots.Contains(v)){slots.Add(v);names+=pi.Name+"="+v+",";}}}
       foreach(Slot v in new Slot[]{Slot.ContainmentSlot_0,Slot.ContainmentSlot_1,Slot.ContainmentSlot_2,Slot.ContainmentSlot_3})if(!slots.Contains(v))slots.Add(v);
       // Keep the first slot where the native computer check finds a chair in front (Computer.IsComputerUsable -> CheckForChair).
       Sim judge=Sims3.Gameplay.Actors.Sim.ActiveActor;Slot fallback=Slot.None;bool haveFallback=false;
       foreach(Slot sl in slots){try{if(t.GetContainedObject(sl)==null&&o.ParentToSlot(t,sl)&&o.Parent==t){bool usable=judge!=null&&o is Sims3.Gameplay.Objects.Electronics.Computer&&((Sims3.Gameplay.Objects.Electronics.Computer)o).IsComputerUsable(judge,false,false,false);names+="try("+sl+")="+usable+",";if(usable){onTable=true;names+="used="+sl;break;}if(!haveFallback){fallback=sl;haveFallback=true;}o.UnParent();}}catch(ResetException){throw;}catch(Exception ex){names+="err("+sl+")="+ex.GetType().Name+",";}}
       if(!onTable&&haveFallback){try{if(o.ParentToSlot(t,fallback)&&o.Parent==t){onTable=true;names+="fallback="+fallback;}}catch(ResetException){throw;}catch(Exception){}}
       Log("BIZ_DEVICES_SLOTS; what="+what+"; "+names);}}
     if(!onTable){if(o.Parent!=null)o.UnParent();if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(c+rt*1.5f),false)){Log("BIZ_DEVICES_PLACE_FAIL; "+what);return null;}}
     o.AddToWorld();Bootstrap.Bind(o);Log("BIZ_DEVICES_TABLE; what="+what+"; table="+(t!=null)+"; chairs="+chairs+"; onTable="+onTable);Log("BIZ_DEVICES_PLACED; what="+what+"; type="+o.GetType().Name+"; lot="+(o.LotCurrent==null?0:o.LotCurrent.LotId)+"; wanted="+lot.LotId);return o.LotCurrent==lot?o:null;
    }
    private static Predicate<InteractionDefinition> Cmd(int command,bool mobile){return delegate(InteractionDefinition d){BusinessPhone.Definition p=d as BusinessPhone.Definition;return p!=null&&p.Command==command&&p.Mobile==mobile;};}
    private string Menu(GameObject device,bool mobile)
    {string s="";for(int c=0;c<6;c++)if(BoothLove.Offered(Leader,device,typeof(BusinessPhone.Definition),Cmd(c,mobile)))s+=c;return s==""?"none":s;}
    // A Sim with a cell phone gets "Negocio..." on the phone's inventory menu, not on the Sim.
    private string CellMenu()
    {
     Sims3.Gameplay.Objects.Electronics.PhoneCell cell=Leader.Inventory==null?null:Leader.Inventory.Find<Sims3.Gameplay.Objects.Electronics.PhoneCell>();if(cell==null||cell.ItemComp==null)return "sim:"+Menu(Leader,true);
     string s="";for(int c=0;c<6;c++){List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
      foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(cell.ItemComp.InteractionsInventory)){BusinessPhone.Definition d=pair.InteractionDefinition as BusinessPhone.Definition;if(d!=null&&d.Command==c)pair.AddInteractions(Leader,rows);}
      foreach(InteractionObjectPair row in rows){InteractionInstanceParameters ip=new InteractionInstanceParameters(row,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;if(IUtil.IsPass(row.InteractionDefinition.Test(ref ip,ref tip))){s+=c;break;}}}
     return s==""?"none":s;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");OwnedStart=F.Owned.Count;F.RetireKitchen("business_devices");
     BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     Biz=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda de casa (banco)");if(Biz==null)return Fail("Market.Create refused the home lot");
     Vector3 hc=Home.GetCenterPosition();List<Lot> free=new List<Lot>();
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||Registry.At(l)!=null||l.Household!=null||l.IsBaseCampLotType)continue;if(Leader.Household.RealEstateManager!=null&&Leader.Household.RealEstateManager.FindProperty(l)!=null)continue;free.Add(l);}
     free.Sort(delegate(Lot a,Lot b){return (a.GetCenterPosition()-hc).Length().CompareTo((b.GetCenterPosition()-hc).Length());});
     if(free.Count<2)return Fail("need two free community lots; found="+free.Count);Owned=free[0];Foreign=free[1];
     Funds=Leader.Household.FamilyFunds;
     try{Bought=Leader.Household.RealEstateManager.PurchaseVenue(Owned,true)as Sims3.Gameplay.RealEstate.PropertyData;}catch(ResetException){throw;}catch(Exception ex){return Fail("PurchaseVenue: "+ex.Message);}
     if(Bought==null||!Market.OwnsLot(Leader,Owned))return Fail("venue not owned after PurchaseVenue");
     HomePc=Laptop(Home,"home_laptop");OwnedPc=Laptop(Owned,"owned_laptop");ForeignPc=Laptop(Foreign,"foreign_laptop");
     if(HomePc==null||OwnedPc==null||ForeignPc==null)return Fail("laptops home="+(HomePc!=null)+"; owned="+(OwnedPc!=null)+"; foreign="+(ForeignPc!=null));
     Log("BIZ_DEVICES_SETUP; home="+Home.LotId+"; owned="+Owned.LotId+"("+Owned.Name+"); foreign="+Foreign.LotId+"("+Foreign.Name+"); ownsOwned="+Market.OwnsLot(Leader,Owned)+"; ownsForeign="+Market.OwnsLot(Leader,Foreign));
     F.AimAt(Leader,"business_devices");At=DateTime.UtcNow.AddSeconds(3);Deadline=DateTime.UtcNow.AddSeconds(60);return true;
    }
    private void Next(string label,string result){Results.Add(label+"="+result);Log("BIZ_DEVICES_RESULT; "+label+"="+result);}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;At=now.AddMilliseconds(500);
     if(Leader==null||Leader.HasBeenDestroyed)return Fail("leader missing");
     if(now>Follow){Follow=now.AddSeconds(2);try{F.AimAt(Leader,"business_devices");}catch(ResetException){throw;}catch(Exception){}}
     if(State=="menus"){
      if(Leader.LotCurrent!=Home){if(now>Deadline)return Fail("leader not home");return false;}
      if(Leader.GetObjectInRightHand()!=null||Leader.GetObjectInLeftHand()!=null||Leader.CurrentInteraction!=null){Leader.InteractionQueue.CancelAllInteractions();if(now>Deadline)return Fail("leader busy");return false;}
      string home=Menu(HomePc,false),owned=Menu(OwnedPc,false),foreign=Menu(ForeignPc,false),mobile=CellMenu();
      Log("BIZ_DEVICES_MENUS_FROM_HOME; homeLaptop="+home+"; ownedLaptop="+owned+"; foreignLaptop="+foreign+"; cell="+mobile);
      // Expected: home laptop & cell manage the home business (no 0); owned lot laptop = only 0 (register); foreign = none.
      Next("home_laptop",home.IndexOf('0')<0&&home.IndexOf('3')>=0?"manage":"WRONG("+home+")");
      Next("owned_laptop",owned=="0"?"register_only":"WRONG("+owned+")");
      Next("foreign_laptop",foreign=="none"?"hidden":"WRONG("+foreign+")");
      Next("cell_at_home",mobile.IndexOf('0')<0&&mobile.IndexOf('3')>=0?"manage":"WRONG("+mobile+")");Leader.InteractionQueue.CancelAllInteractions();
      sKeepModal=now.AddSeconds(240);
      if(!F.ClickRow(Leader,OwnedPc,typeof(BusinessPhone.Definition),"registrar_remoto",Cmd(0,false))){Next("register_trip","not_clicked");return true;}
      State="trip";Deadline=now.AddMinutes(4);return false;
     }
     if(State=="trip"){
      if(now>Watch){Watch=now.AddSeconds(2);string q="";foreach(InteractionInstance i in Leader.InteractionQueue.InteractionList)q+=i.GetType().Name+",";Log("BIZ_DEVICES_QUEUE; lot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+"; queue="+q);}
      WindowBase w=UIManager.GetModalWindow();
      // TwoButtonDialog.Show reports its modal window as the base Dialog type (bench 20261210_035302): accept any visible modal.
      if(w!=null&&w.Visible){bool there=Leader.LotCurrent==Owned;Log("BIZ_DEVICES_CONFIRM; lot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; window="+w.GetType().Name);
       Next("register_trip",there?"arrived_confirm_shown":"confirm_elsewhere");sKeepModal=DateTime.MinValue;State="after";At=now.AddSeconds(4);return false;}
      // Comparison: if our action did not start once the Sim is there, try the native "Browse Web" on the same laptop.
      if(Leader.LotCurrent==Owned&&Leader.CurrentInteraction==null&&Leader.InteractionQueue.Count==0){if(Idle==DateTime.MinValue)Idle=now;else if(!Native&&(now-Idle).TotalSeconds>6){Native=true;NativeAt=now;
        InteractionInstance b=Sims3.Gameplay.Objects.Electronics.Computer.BrowseWeb.Singleton.CreateInstance(OwnedPc,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);Log("BIZ_DEVICES_NATIVE_BROWSE; queued="+(b!=null&&Leader.InteractionQueue.Add(b)));}}else Idle=DateTime.MinValue;
      if(Native&&(now-NativeAt).TotalSeconds>20&&!NativeLogged){NativeLogged=true;Log("BIZ_DEVICES_NATIVE_RESULT; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+"; posture="+(Leader.Posture==null?"null":Leader.Posture.GetType().Name)+"; container="+(Leader.Posture==null||Leader.Posture.Container==null?"none":Leader.Posture.Container.GetType().Name));Next("register_trip","not_started(native_posture="+(Leader.Posture==null?"null":Leader.Posture.GetType().Name)+")");sKeepModal=DateTime.MinValue;return true;}
      if(now>Deadline){Next("register_trip","timeout(lot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+")");sKeepModal=DateTime.MinValue;return true;}
      return false;
     }
     if(State=="after"){
      if(UIManager.GetModalWindow()!=null)return false;
      Leader.InteractionQueue.CancelAllInteractions();
      string owned=Menu(OwnedPc,false),mobile=CellMenu(),home=Menu(HomePc,false);
      Log("BIZ_DEVICES_MENUS_FROM_OWNED_LOT; leaderLot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; ownedLaptop="+owned+"; cell="+mobile+"; homeLaptop="+home+"; created="+(Registry.At(Owned)!=null));
      Next("cell_on_owned_lot",Registry.At(Owned)==null?(mobile=="0"?"register_only":"WRONG("+mobile+")"):"business_created");
      Next("home_laptop_remote",home.IndexOf('3')>=0&&home.IndexOf('0')<0?"manage":"WRONG("+home+")");
      return true;
     }
     return true;
    }
    public void Report()
    {
     string[] want={"home_laptop=manage","owned_laptop=register_only","foreign_laptop=hidden","cell_at_home=manage","register_trip=arrived_confirm_shown","cell_on_owned_lot=register_only","home_laptop_remote=manage"};
     bool ok=!Failed&&Results.Count==want.Length;for(int i=0;ok&&i<want.Length;i++)if(Results[i]!=want[i])ok=false;
     string text=string.Join("; ",Results.ToArray());Log("BIZ_DEVICES_REPORT; ok="+ok+"; "+text);if(!Failed){R.Ok=ok;R.Detail+="business_devices: "+text+"; ";}
     sKeepModal=DateTime.MinValue;Autonomy(true);
     try{if(Leader!=null&&!Leader.HasBeenDestroyed)Leader.InteractionQueue.CancelAllInteractions();BusinessData made=Owned==null?null:Registry.At(Owned);if(made!=null)Market.Unregister(made);if(Biz!=null&&Registry.Data.Businesses.Contains(Biz))Market.Unregister(Biz);}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Bought!=null)Leader.Household.RealEstateManager.RemoveFromProperties(Bought);}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_TEARDOWN_FAIL; "+ex.Message);}
     // PurchaseVenue spent household funds; give them back so later scenarios (business_travel purchases) see the same money.
     try{if(Funds>=0){Log("BIZ_DEVICES_FUNDS_RESTORED; before="+Leader.Household.FamilyFunds+"; after="+Funds);Leader.Household.ModifyFamilyFunds(Funds-Leader.Household.FamilyFunds);}}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_FUNDS_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_DEVICES_TEARDOWN_FAIL; "+ex.Message);}
    }
   }
   // 0.38.17 business options from another lot travel there first (TS3 native behaviour).
   public void BusinessTravelScenario(ScenarioResult r)
   {
    BizTravel b=new BizTravel(this,r);
    Add("business_travel_build",delegate{return b.Build();});
    Add("business_travel_run",delegate{return b.Tick();});
    Do("business_travel_report",delegate{b.Report();});
   }
   // The active Sim owns a home retail business (rack). Another household owns a retail business on its
   // own residential lot (rack2). From home, the active Sim must see "Mirar ropa" on rack2 (customer) but not
   // its owner options; autonomy and a non-selectable Sim must not see remote options. Clicking it travels
   // there and browses. From that lot, the owner option "Retirar de la venta" on the home rack must be offered,
   // travel home and unmark the stock.
   public sealed class BizTravel
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Owner2;private Lot Home,Away;private Vector3 HomeSpot,AwaySpot;
    private ClothingRack Rack,Rack2;private BusinessData Biz,Biz2;private readonly List<string> Results=new List<string>();private int OwnedStart=-1;
    private string State="wait_stock";private DateTime At,Deadline,Follow;private bool Failed,SawBrowse;
    public BizTravel(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="business_travel="+why+"; ";Log("BIZ_TRAVEL_FAIL; "+why);return true;}
    private ClothingRack PlaceRack(Lot lot,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x989B2F9797586185UL,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_TRAVEL_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("BIZ_TRAVEL_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("BIZ_TRAVEL_PLACED; what="+what+"; id="+o.ObjectId+"; lot="+(o.LotCurrent==null?0:o.LotCurrent.LotId)+"; wanted="+lot.LotId);return o as ClothingRack;
    }
    private static bool Unmark(InteractionDefinition d){StockControl.Definition s=d as StockControl.Definition;return s!=null&&!s.Price;}
    // The same pie-menu Test, but as an autonomous choice.
    private static bool OfferedAuto(Sim actor,GameObject target,Type type)
    {
     if(actor==null||target==null||target.Interactions==null)return false;List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&type.IsInstanceOfType(pair.InteractionDefinition))pair.AddInteractions(actor,rows);
     foreach(InteractionObjectPair row in rows){InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.Autonomous),true,true);GreyedOutTooltipCallback tip=null;if(IUtil.IsPass(row.InteractionDefinition.Test(ref ip,ref tip)))return true;}
     return false;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;F.RetireKitchen("business_travel");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("BIZ_TRAVEL_HOME_BUSINESS_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);HomeSpot=c-fw*2f;
     Rack=PlaceRack(Home,c-rt*2.5f,fw,"home_rack");if(Rack==null)return Fail("home rack");
     Biz=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda del banco (casa)");if(Biz==null)return Fail("Market.Create refused the home lot");if(Market.Mark(Biz,Rack)==null)Log("BIZ_TRAVEL_MARK_FAIL; home");
     Lot res=null;float rd=float.MaxValue;foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==Home)continue;float dd=(l.GetCenterPosition()-c).Length();if(dd<rd){rd=dd;res=l;}}
     Household k=Household.Create();k.SetName("OFB Bench Travel");SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return Fail("owner2 not created");
     d.FirstName="Bench";d.LastName="tendera";k.Add(d);if(res==null){res=Fixture.Lodge(d,c,Home);if(res==null)return Fail("no home for owner2");}else try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){return Fail("move in: "+ex.Message);}Away=res;
     Vector3 c2,fw2,rt2;Service.Frame(Away,out c2,out fw2,out rt2,out hf,out hr);Cardinal(ref fw2,ref rt2);AwaySpot=c2-fw2*2f;
     Owner2=d.Instantiate(c2+rt2*2f);if(Owner2==null)return Fail("owner2 not instantiated");Owner2.Autonomy.IncrementAutonomyDisabled();
     Rack2=PlaceRack(Away,c2,fw2,"away_rack");if(Rack2==null)return Fail("away rack");
     Biz2=Market.Create(Owner2,Away,BusinessKind.Retail,"Tienda del banco (fuera)");if(Biz2==null)return Fail("Market.Create refused the away lot");
     if(Market.Mark(Biz2,Rack2)==null)Log("BIZ_TRAVEL_MARK_FAIL; away");bool open=Market.SetOpen(Biz2,true);
     Log("BIZ_TRAVEL_SETUP; home="+Home.LotId+"; away="+Away.LotId+"; distance="+rd+"; away_open="+open+"; leader="+Leader.FullName+"; selectable="+Leader.IsSelectable+"; owner2Selectable="+Owner2.IsSelectable);
     Massage.Move(Leader,HomeSpot);F.AimAt(Leader,"business_travel");At=DateTime.UtcNow.AddSeconds(3);Deadline=DateTime.UtcNow.AddSeconds(90);return true;
    }
    private void Next(string label,string result){Results.Add(label+"="+result);Log("BIZ_TRAVEL_RESULT; "+label+"="+result);}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;At=now.AddSeconds(1);
     if(Leader==null||Leader.HasBeenDestroyed)return Fail("leader missing");
     if(now>Follow){Follow=now.AddSeconds(2);try{F.AimAt(Leader,"business_travel");}catch(ResetException){throw;}catch(Exception){}}
     if(State=="wait_stock"){
      bool ready=Registry.StockFor(Rack)!=null&&Registry.StockFor(Rack2)!=null&&Biz2.Open;
      if(!ready){if(now>Deadline)return Fail("stock home="+(Registry.StockFor(Rack)!=null)+"; away="+(Registry.StockFor(Rack2)!=null)+"; open="+Biz2.Open);return false;}
      if(Leader.LotCurrent!=Home){Massage.Move(Leader,HomeSpot);return false;}
      if(Owner2.LotCurrent!=Away)Massage.Move(Owner2,AwaySpot);
      // Every shop option needs empty hands (local or remote): let an idle phone check finish first.
      if(Leader.GetObjectInLeftHand()!=null||Leader.GetObjectInRightHand()!=null){if(Leader.CurrentInteraction!=null)Leader.InteractionQueue.CancelAllInteractions();if(now>Deadline.AddSeconds(60))return Fail("hands busy: "+(Leader.GetObjectInRightHand()==null?"left":Leader.GetObjectInRightHand().GetType().Name));return false;}
      bool browse=BoothLove.Offered(Leader,Rack2,typeof(ClothingBrowse.Definition),null),ownerWrong=BoothLove.Offered(Leader,Rack2,typeof(StockControl.Definition),Unmark);
      bool auto=OfferedAuto(Leader,Rack2,typeof(ClothingBrowse.Definition)),npc=BoothLove.Offered(Owner2,Rack,typeof(ClothingBrowse.Definition),null);
      bool localBefore=BoothLove.Offered(Leader,Rack,typeof(StockControl.Definition),Unmark);
      Log("BIZ_TRAVEL_MENUS_FROM_HOME; leaderLot="+Leader.LotCurrent.LotId+"; remoteBrowse="+browse+"; remoteOwnerOption="+ownerWrong+"; autonomous="+auto+"; npcRemote="+npc+"; localOwner="+localBefore);
      {StockData st=Registry.StockFor(Rack2);bool rackOk;using(BusinessTravel.Assume(Leader,Rack2,false))rackOk=ClothingRackUse.Available(Leader,Rack2);
       Log("BIZ_TRAVEL_SHOP_PARTS; remote="+BusinessTravel.Remote(Leader,Rack2,false)+"; rackAvailable="+rackOk+"; stock="+(st!=null)+"; clothing="+(st!=null&&st.Clothing)+"; available="+(st!=null&&st.Available)+"; soldOut="+(st!=null&&st.SoldOut)+"; quantity="+Rack2.Quantity+"; open="+Biz2.Open+"; public="+Biz2.PublicClothing+"; owns="+Registry.Owns(Leader,Biz2)+"; mixed="+MixedBusiness.CanShop(Leader,Biz2)+"; left="+(Leader.GetObjectInLeftHand()!=null)+"; right="+(Leader.GetObjectInRightHand()==null?"none":Leader.GetObjectInRightHand().GetType().Name)+"; human="+Leader.SimDescription.IsHuman);}
      Next("customer_menu",browse&&!ownerWrong&&!auto&&!npc&&localBefore?"ok":"WRONG(browse="+browse+";owner="+ownerWrong+";auto="+auto+";npc="+npc+";local="+localBefore+")");
      if(!F.ClickRow(Leader,Rack2,typeof(ClothingBrowse.Definition),"mirar_ropa_remota",null)){Next("customer_travel","not_clicked");State="owner_menu";return false;}
      State="customer_travel";Deadline=now.AddMinutes(5);return false;
     }
     if(State=="customer_travel"){
      if(Leader.LotCurrent==Away&&Leader.CurrentInteraction is ClothingBrowse)SawBrowse=true;
      bool busy=Leader.CurrentInteraction is ClothingBrowse||Leader.InteractionQueue.HasInteractionOfType(typeof(ClothingBrowse));
      if(SawBrowse&&!busy){Next("customer_travel","arrived_browsed");State="owner_menu";At=now.AddSeconds(3);return false;}
      if(now>Deadline){Next("customer_travel","timeout(lot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; sawBrowse="+SawBrowse+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+")");State="owner_menu";}
      return false;
     }
     if(State=="owner_menu"){
      Leader.InteractionQueue.CancelAllInteractions();
      if(Leader.LotCurrent!=Away){Massage.Move(Leader,AwaySpot);At=now.AddSeconds(2);return false;}
      bool owner=BoothLove.Offered(Leader,Rack,typeof(StockControl.Definition),Unmark),auto=OfferedAuto(Leader,Rack,typeof(StockControl.Definition));
      Log("BIZ_TRAVEL_MENUS_FROM_AWAY; leaderLot="+Leader.LotCurrent.LotId+"; remoteOwner="+owner+"; autonomous="+auto);
      Log("BIZ_TRAVEL_LOCAL_CUSTOMER; browseOnAwayLot="+BoothLove.Offered(Leader,Rack2,typeof(ClothingBrowse.Definition),null));
      Next("owner_menu",owner&&!auto?"ok":"WRONG(owner="+owner+";auto="+auto+")");
      if(!F.ClickRow(Leader,Rack,typeof(StockControl.Definition),"retirar_remoto",Unmark)){Next("owner_travel","not_clicked");return true;}
      State="owner_travel";Deadline=now.AddMinutes(5);return false;
     }
     if(State=="owner_travel"){
      if(Registry.StockFor(Rack)==null&&Leader.LotCurrent==Home){Next("owner_travel","arrived_unmarked");return true;}
      if(now>Deadline){Next("owner_travel","timeout(lot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; stock="+(Registry.StockFor(Rack)!=null)+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+")");return true;}
      return false;
     }
     return true;
    }
    public void Report()
    {
     string[] want={"customer_menu=ok","customer_travel=arrived_browsed","owner_menu=ok","owner_travel=arrived_unmarked"};
     bool ok=!Failed&&Results.Count==want.Length;for(int i=0;ok&&i<want.Length;i++)if(Results[i]!=want[i])ok=false;
     string text=string.Join("; ",Results.ToArray());Log("BIZ_TRAVEL_REPORT; ok="+ok+"; "+text);
     if(!Failed){R.Ok=ok;R.Detail+="business_travel: "+text+"; ";}
     try{if(Leader!=null&&!Leader.HasBeenDestroyed)Leader.InteractionQueue.CancelAllInteractions();if(Owner2!=null&&!Owner2.HasBeenDestroyed)Owner2.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_TRAVEL_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Biz2!=null&&Registry.Data.Businesses.Contains(Biz2)){Market.SetOpen(Biz2,false);Market.Unregister(Biz2);}if(Biz!=null&&Registry.Data.Businesses.Contains(Biz))Market.Unregister(Biz);}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_TRAVEL_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("BIZ_TRAVEL_TEARDOWN_FAIL; "+ex.Message);}
    }
   }
   // 0.38.13 dressing-booth WooHoo / Try For Baby / Ask To Join, as in TS2 OFB.
   public void BoothRomanceScenario(ScenarioResult r)
   {
    BoothLove b=new BoothLove(this,r);
    Add("booth_romance_build",delegate{return b.Build();});
    Add("booth_romance_run",delegate{return b.Tick();});
    Do("booth_romance_report",delegate{b.Report();});
   }
   // Home retail business with two racks and a booth. The occupant (bench waiter) tries clothes on
   // autonomously; while she is inside, the lover (bench chef, liking 100) and a stranger of another
   // household (liking 0) use the booth WooHoo (occupant decides) and the rack Ask To Join (joiner decides),
   // pushed through the same pie-menu Test path as a player click. Expected TS2 results:
   // sneak lover = accepted, sneak stranger = kicked out, ask lover (baby) = plays in, ask stranger = refusal outside.
   public sealed class BoothLove
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Occupant,Lover,Stranger;private SimDescription OccD,LovD,StrD;private Lot Home;
    private Vector3 LoverSpot,StrangerSpot,OccupantSpot,NearSpot;private FittingBooth Booth;private ClothingRack Rack,Other;private BusinessData Business;private readonly List<string> Results=new List<string>();
    private int Index=-1,OwnedStart=-1,Memories;private string State="next",Label;private DateTime At,Deadline,IdleSince=DateTime.MinValue;private bool Failed,Clicked;
    private static readonly string[] Steps={"sneak_lover","sneak_stranger","ask_lover_baby","ask_stranger"};
    private static readonly string[] Expect={"accepted","refused","accepted","refused"};
    public BoothLove(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="booth_romance="+why+"; ";Log("BOOTH_LOVE_FAIL; "+why);return true;}
    private GameObject Place(ulong key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(key,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null){Log("BOOTH_LOVE_OBJECT_FAIL; "+what);return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("BOOTH_LOVE_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("BOOTH_LOVE_PLACED; what="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; position="+o.Position);return o;
    }
    // The pie-menu Test a player click runs, without queuing anything.
    internal static bool Offered(Sim actor,GameObject target,Type type,Predicate<InteractionDefinition> want)
    {
     if(actor==null||target==null||target.HasBeenDestroyed||target.Interactions==null)return false;List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&type.IsInstanceOfType(pair.InteractionDefinition))pair.AddInteractions(actor,rows);
     foreach(InteractionObjectPair row in rows){if(want!=null&&!want(row.InteractionDefinition))continue;InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;if(IUtil.IsPass(row.InteractionDefinition.Test(ref ip,ref tip)))return true;}
     return false;
    }
    private static bool Romance(InteractionDefinition d,bool baby){BoothRomance.Definition b=d as BoothRomance.Definition;return b!=null&&b.Baby==baby;}
    private static bool Ask(InteractionDefinition d,bool baby){BoothAskToJoin.Definition b=d as BoothAskToJoin.Definition;return b!=null&&b.Baby==baby;}
    private static void Like(Sim a,Sim b,float liking){Sims3.Gameplay.Socializing.Relationship rel=Sims3.Gameplay.Socializing.Relationship.Get(a,b,true);if(rel!=null)rel.LTR.SetLiking(liking);Log("BOOTH_LOVE_LIKING; a="+a.FullName+"; b="+b.FullName+"; liking="+(rel==null?-999:rel.LTR.Liking));}
    private void Live(){if(OccD!=null)Occupant=OccD.CreatedSim;if(LovD!=null)Lover=LovD.CreatedSim;if(StrD!=null)Stranger=StrD.CreatedSim;}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     Occupant=F.Waiter;Lover=F.Chef;if(Occupant==null||Lover==null||Occupant.HasBeenDestroyed||Lover.HasBeenDestroyed)return Fail("bench waiter/chef missing");
     sRestaurant=true;OwnedStart=F.Owned.Count;F.RetireKitchen("booth_romance");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("BOOTH_LOVE_HOME_BUSINESS_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Rack=Place(0x989B2F9797586185UL,c-rt*2.5f,fw,"rack")as ClothingRack;Other=Place(0xD7101B81F3F76088UL,c+rt*2.5f,fw,"other_rack")as ClothingRack;
     Booth=Place(0x642CAF73AFC35DC3UL,c+fw*2.5f,-fw,"booth")as FittingBooth;if(Rack==null||Other==null||Booth==null)return Fail("objects rack="+(Rack!=null)+"; other="+(Other!=null)+"; booth="+(Booth!=null));
     Household k=Household.Create();k.SetName("OFB Bench Booth");SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,CASAgeGenderFlags.Male,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return Fail("stranger not created");
     d.FirstName="Bench";d.LastName="extraño";k.Add(d);
     // An unregistered household is culled after ~30 s: move it into a free residential lot (shop shoppers do the same).
     {Lot res=null;float rd=float.MaxValue;foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==Home)continue;float dd=(l.GetCenterPosition()-c).Length();if(dd<rd){rd=dd;res=l;}}
      if(res!=null){try{res.MoveIn(k);Log("BOOTH_LOVE_STRANGER_HOME; lot="+res.LotId);}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_MOVEIN_FAIL; "+ex.Message);}}else Log("BOOTH_LOVE_MOVEIN_FAIL; no free residential lot");}
     Stranger=d.Instantiate(c-fw*2f);if(Stranger==null)return Fail("stranger not instantiated");Stranger.Autonomy.IncrementAutonomyDisabled();
     Business=Market.Create(Leader,Home,BusinessKind.Retail,"Probador del banco");if(Business==null)return Fail("Market.Create refused the home lot");
     // Beside the booth: clear of its entrance and of the camera line (AimAt looks from the front-right).
     OccupantSpot=c-rt*1.2f;LoverSpot=c+fw*3f-rt*3.2f;StrangerSpot=c+fw*3f+rt*3.2f;NearSpot=c+fw*1.6f-rt*1.4f;Park();
     OccD=Occupant.SimDescription;LovD=Lover.SimDescription;StrD=Stranger.SimDescription;
     Like(Occupant,Lover,100f);Like(Occupant,Stranger,0f);
     Log("BOOTH_LOVE_SIMS; occupant="+Occupant.FullName+"; female="+OccD.IsFemale+"; lover="+Lover.FullName+"; female="+LovD.IsFemale+"; stranger="+Stranger.FullName+"; business="+Business.Name);
     bool emptyWoohoo=Offered(Lover,Booth,typeof(BoothRomance.Definition),null),emptyAsk=Offered(Lover,Rack,typeof(BoothAskToJoin.Definition),null);
     Results.Add("empty_booth_menu="+(emptyWoohoo||emptyAsk?"OFFERED":"hidden"));Log("BOOTH_LOVE_EMPTY; woohoo="+emptyWoohoo+"; ask="+emptyAsk);
     F.AimAt(Booth,"booth_romance");At=DateTime.UtcNow.AddSeconds(3);return true;
    }
    private void Park(){if(Occupant!=null&&!Occupant.HasBeenDestroyed)Massage.Move(Occupant,OccupantSpot);if(Lover!=null&&!Lover.HasBeenDestroyed)Massage.Move(Lover,LoverSpot);if(Stranger!=null&&!Stranger.HasBeenDestroyed)Massage.Move(Stranger,StrangerSpot);}
    private void Next(string result){Results.Add(Label+"="+result);Log("BOOTH_LOVE_RESULT; "+Label+"="+result);State="next";At=DateTime.UtcNow.AddSeconds(6);
     foreach(Sim s in new Sim[]{Occupant,Lover,Stranger})try{if(s!=null&&!s.HasBeenDestroyed){s.InteractionQueue.CancelAllInteractions();Rested(s);}}catch(ResetException){throw;}catch(Exception){}
     try{Park();}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_PARK_FAIL; "+ex.Message);}}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;Live();
     if(Index>=0&&Index<Steps.Length&&State!="next"){Sim need=Steps[Index].IndexOf("lover")>=0?Lover:Stranger;if(Occupant==null||Occupant.HasBeenDestroyed||need==null||need.HasBeenDestroyed){Next("sim_missing("+(Occupant==null||Occupant.HasBeenDestroyed?"occupant":"joiner")+")");return false;}}
     if(State=="next"&&(Occupant==null||Occupant.HasBeenDestroyed)){Index=Steps.Length;Results.Add("occupant_missing");return true;}
     if(State=="next"){
      if(Booth.Busy||Occupant.CurrentInteraction is ClothingTryOn||Occupant.CurrentInteraction is BoothRomance){if(now>At.AddMinutes(2)){try{Occupant.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}}return false;}
      Index++;if(Index>=Steps.Length)return true;Label=Steps[Index];{Sim need=Label.IndexOf("lover")>=0?Lover:Stranger;if(need==null||need.HasBeenDestroyed){Results.Add(Label+"=sim_missing(joiner)");Log("BOOTH_LOVE_RESULT; "+Label+"=sim_missing(joiner)");return false;}}Clicked=false;Memories=Registry.Data.ClothingMemories==null?0:Registry.Data.ClothingMemories.Count;
      foreach(Sim s in new Sim[]{Occupant,Lover,Stranger})Rested(s);
      // A sneak needs the joiner waiting near the booth (as a player would): the occupant
      // stays inside only a few seconds. Ask To Join keeps the far spot (the joiner walks).
      if(!Label.StartsWith("ask")){Sim near=Label.IndexOf("lover")>=0?Lover:Stranger;Massage.Move(near,NearSpot);}
      InteractionInstance tryOn=ClothingTryOn.Singleton.CreateInstance(Booth,Occupant,new InteractionPriority(InteractionPriorityLevel.UserDirected),true,true);
      if(tryOn==null||!Occupant.InteractionQueue.Add(tryOn)){Next("try_on_not_queued");return false;}
      Log("BOOTH_LOVE_STEP; "+Label+"; occupant tries clothes on");F.AimAt(Booth,"booth_"+Label);State="wait_window";Deadline=now.AddMinutes(4);return false;
     }
     Sim joiner=Label.IndexOf("lover")>=0?Lover:Stranger;bool baby=Label.IndexOf("baby")>=0;bool ask=Label.StartsWith("ask");
     if(State=="wait_window"){
      if(!Booth.AcceptingJoin){if(now>Deadline)Next("no_join_window(busy="+Booth.Busy+"; current="+(Occupant.CurrentInteraction==null?"none":Occupant.CurrentInteraction.GetType().Name)+")");return false;}
      bool right=Offered(joiner,Rack,typeof(BoothAskToJoin.Definition),delegate(InteractionDefinition x){return Ask(x,baby);}),wrong=Offered(joiner,Other,typeof(BoothAskToJoin.Definition),delegate(InteractionDefinition x){return Ask(x,baby);});
      bool booth=Offered(joiner,Booth,typeof(BoothRomance.Definition),delegate(InteractionDefinition x){return Romance(x,baby);}),self=Offered(Occupant,Booth,typeof(BoothRomance.Definition),null);
      Log("BOOTH_LOVE_MENUS; "+Label+"; booth="+booth+"; trialRack="+right+"; otherRack="+wrong+"; occupantSelf="+self+"; trialRackId="+(Booth.TrialRack==null?"none":Booth.TrialRack.ObjectId.ToString()));
      if(!booth||!(right^wrong)||self)Results.Add(Label+"_menus=WRONG(booth="+booth+";trial="+right+";other="+wrong+";self="+self+")");
      ClothingRack trial=Booth.TrialRack??Rack;
      Clicked=ask?F.ClickRow(joiner,trial,typeof(BoothAskToJoin.Definition),"unirse_"+Label,delegate(InteractionDefinition x){return Ask(x,baby);}):F.ClickRow(joiner,Booth,typeof(BoothRomance.Definition),"probador_"+Label,delegate(InteractionDefinition x){return Romance(x,baby);});
      if(!Clicked){Next("not_offered");return false;}
      State="watch";Deadline=now.AddMinutes(10);return false;
     }
     // watch: a memory is recorded for every outcome; then the booth must be free again.
     int count=Registry.Data.ClothingMemories==null?0:Registry.Data.ClothingMemories.Count;
     if(count>Memories&&!Booth.Busy&&!(joiner.CurrentInteraction is BoothAskToJoin)&&!(joiner.CurrentInteraction is BoothRomance)&&!(Occupant.CurrentInteraction is BoothRomance)){
      ClothingBoothMemory m=Registry.Data.ClothingMemories[count-1];bool right=m.Lead==OccD.SimDescriptionId&&m.Partner==joiner.SimDescription.SimDescriptionId;
      string got=!right?"wrong_pair":m.Accepted?"accepted":"refused";
      Log("BOOTH_LOVE_MEMORY; "+Label+"; accepted="+m.Accepted+"; baby="+m.TryForBaby+"; public="+m.Public+"; pairOk="+right+"; pregnant="+(OccD.IsPregnant||LovD.IsPregnant)+"; hidden="+Booth.HiddenActors.Count);
      Next(got==Expect[Index]?got:got+"(expected "+Expect[Index]+")");return false;
     }
     // Everyone left the booth without a memory: the scene failed; do not wait the full deadline.
     bool idle=!Booth.Busy&&!(joiner.CurrentInteraction is BoothAskToJoin)&&!(joiner.CurrentInteraction is BoothRomance)&&!(Occupant.CurrentInteraction is BoothRomance)&&joiner.InteractionQueue.Count==0;
     if(!idle)IdleSince=DateTime.MinValue;else if(IdleSince==DateTime.MinValue)IdleSince=now;else if((now-IdleSince).TotalSeconds>45){IdleSince=DateTime.MinValue;Next("ended_without_memory(memories="+(count-Memories)+")");return false;}
     if(now>Deadline)Next("timeout(memories="+(count-Memories)+"; busy="+Booth.Busy+"; occupant="+(Occupant.CurrentInteraction==null?"none":Occupant.CurrentInteraction.GetType().Name)+"; joiner="+(joiner.CurrentInteraction==null?"none":joiner.CurrentInteraction.GetType().Name)+")");
     return false;
    }
    public void Report()
    {
     bool ok=!Failed&&Results.Count==1+Steps.Length;
     foreach(string s in Results){if(s=="empty_booth_menu=hidden")continue;bool good=false;for(int i=0;i<Steps.Length;i++)if(s==Steps[i]+"="+Expect[i])good=true;if(!good)ok=false;}
     string text=string.Join("; ",Results.ToArray());Log("BOOTH_LOVE_REPORT; ok="+ok+"; "+text);
     if(!Failed){R.Ok=ok;R.Detail+="booth_romance: "+text+"; ";}
     try{foreach(Sim s in new Sim[]{Occupant,Lover,Stranger})if(s!=null&&!s.HasBeenDestroyed)s.InteractionQueue.CancelAllInteractions();if(Stranger!=null&&!Stranger.HasBeenDestroyed)Stranger.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Business!=null)Market.Unregister(Business);}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("BOOTH_LOVE_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   public void SalonScenario(ScenarioResult r){Business(r,"salon");}
   // Home business owned by the active household (TS2 OFB core): the owner puts the
   // shelf contents up for sale, opens with the sign and works the register.
   public void OwnedScenario(ScenarioResult r){Business(r,"owned");}
   public static bool ProduceCold;public void ProduceScenario(ScenarioResult r){Business(r,"produce");}
   public void TicketScenario(ScenarioResult r){Business(r,"ticket");}
   public void PetsScenario(ScenarioResult r){Business(r,"pets");}
   // Owned businesses run by HIRED staff (TS2): retail (cashier, sales, restock), salon
   // (stylists) and restaurant (host, chef, waiter), each on the owner's home lot.
   public void EmployeesScenario(ScenarioResult r){Business(r,"employees");}
   public void HiredSalonScenario(ScenarioResult r){Business(r,"hired_salon");}
   public void HiredRestaurant(ScenarioResult r)
   {
    Service s=new Service(this,r,true);
    Add("hired_restaurant_build",delegate{return s.Build();});
    Add("hired_restaurant_staff",delegate{return s.WaitStaff();});
    Add("hired_restaurant_service",delegate{return s.Tick();});
    Do("hired_restaurant_report",delegate{s.Report();});
   }
   // Hired staff of an owned business (TS2): the owner hires neighbours, calls them to work
   // from the sign, assigns each one a job from their own pie menu and opens. The bench hires
   // through the mod's Market.Hire; the job-offer and wage dialogs stay native validations.
   public sealed class Staffing
   {
    private readonly Fixture F;private readonly BusinessData B;private readonly Sim Owner;private readonly GameObject Sign;private readonly Lot Lot;private readonly StaffJob[] Jobs;
    public readonly List<ulong> Hired=new List<ulong>();public string Why="";
    private static List<SimDescription> sPool;
    private string State="call";private int Index,Clicked=-1,IdleSteps,Tries;private bool Spread;private DateTime At,Deadline=DateTime.MinValue,ClickAt,NextLog;
    private long WageBefore,FundsBefore;private readonly Dictionary<ulong,float[]> XpBefore=new Dictionary<ulong,float[]>();
    private readonly Dictionary<ulong,string> Current=new Dictionary<ulong,string>();
    private readonly Dictionary<ulong,Dictionary<string,int>> Seen=new Dictionary<ulong,Dictionary<string,int>>();
    private int CallRetries;
    public Staffing(Fixture f,BusinessData b,Sim owner,GameObject sign,Lot lot,StaffJob[] jobs){F=f;B=b;Owner=owner;Sign=sign;Lot=lot;Jobs=jobs;}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    public StaffJob JobOf(int i){return Jobs[i];}
    // Three adult neighbours in their own household and home lot, created once per run and
    // re-hired by each staffed scenario (Market.Unregister releases them).
    public bool Hire(Lot home,Vector3 near)
    {
     string[] names={"Lucia","Diego","Paula","Marcos"};CASAgeGenderFlags[] genders={CASAgeGenderFlags.Female,CASAgeGenderFlags.Male,CASAgeGenderFlags.Female,CASAgeGenderFlags.Male};
     bool reused=sPool!=null&&sPool.Count==4;if(reused)foreach(SimDescription d in sPool)if(d==null||d.Household==null||d.LotHome==null)reused=false;
     if(!reused){
      sPool=new List<SimDescription>();Lot res=null;float rd=float.MaxValue;
      foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==home)continue;float dd=(l.GetCenterPosition()-near).Length();if(dd<rd){rd=dd;res=l;}}
      Household k=Household.Create();k.SetName("OFB Bench Staff");
      for(int i=0;i<names.Length;i++){SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,genders[i],GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null){Log("EMP_MAKE_FAIL; "+names[i]);continue;}d.FirstName=names[i];d.LastName="Staff";k.Add(d);sPool.Add(d);}
      if(res!=null){try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("EMP_MOVEIN_FAIL; "+ex.Message);}}
      else{
       // 23/12/2026: the test world has no free residential lot left; the pool then lodges in the nearest NPC
       // household with room (not the active one), so the staff has a home lot and Market.Hire accepts them.
       Household host=null;float hd=float.MaxValue;
       foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l==home||l.Household==null||l.Household==Household.ActiveHousehold||l.Household.IsSpecialHousehold||l.Household.NumMembers+names.Length>8)continue;float dd=(l.GetCenterPosition()-near).Length();if(dd<hd){hd=dd;host=l.Household;}}
       if(host!=null){foreach(SimDescription d in new List<SimDescription>(sPool)){try{k.Remove(d);host.Add(d);}catch(ResetException){throw;}catch(Exception ex){Log("EMP_LODGE_FAIL; "+ex.Message);}}Log("EMP_LODGED; household="+host.Name+"; lot="+(host.LotHome==null?0:host.LotHome.LotId));}
       else Log("EMP_MOVEIN_FAIL; no free residential lot and no NPC household with room");
      }
      try{k.ModifyFamilyFunds(1000);}catch(ResetException){throw;}catch(Exception){}
     }
     for(int i=0;i<sPool.Count&&Hired.Count<Jobs.Length;i++){SimDescription d=sPool[i];
      bool ok=false;try{ok=Market.Hire(B,d);}catch(ResetException){throw;}catch(Exception ex){Log("EMP_HIRE_ERROR; "+ex.Message);}
      StaffData e=B.Employee(d.SimDescriptionId);if(ok&&e!=null){e.Unassigned=true;Hired.Add(d.SimDescriptionId);}
      Log("EMP_HIRE; sim="+d.FullName+"; ok="+ok+"; wage="+(e==null?0:e.HourlyWage)+"; home="+(d.LotHome==null?0:d.LotHome.LotId)+"; reused="+reused+"; occupation="+(d.Occupation==null?"none":d.Occupation.GetType().Name));
     }
     if(Hired.Count<Jobs.Length){Why="hired "+Hired.Count+"/"+Jobs.Length;return false;}
     return true;
    }
    public Sim Live(ulong id){SimDescription d=SimDescription.Find(id);Sim s=d==null?null:d.CreatedSim;return s==null||s.HasBeenDestroyed?null:s;}
    public string Text(out int here)
    {
     here=0;string text="";foreach(ulong id in Hired){StaffData e=B.Employee(id);Sim s=Live(id);bool at=s!=null&&s.LotCurrent==Lot;if(at)here++;
      text+=Name(id)+":"+(e==null?"gone":(e.Unassigned?"unassigned":e.Job.ToString())+(e.SentHome?"/home":"")+(e.OnBreak?"/break":"")+(e.Quit?"/quit":""))+(s==null?"@none":at?"@lot":"@street")+"("+(s==null||s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name)+") ";}
     return text;
    }
    private static float[] Xp(ulong id){TalentData t=Registry.Talents(id);float[] x=new float[7];if(t!=null&&t.Experience!=null)for(int i=0;i<x.Length&&i<t.Experience.Length;i++)x[i]=t.Experience[i];return x;}
    private static int BadgeIndex(StaffJob job){return job==StaffJob.Sales?(int)BadgeKind.Sales:job==StaffJob.Cashier?(int)BadgeKind.Cashier:job==StaffJob.Restock?(int)BadgeKind.Restock:job==StaffJob.Stylist?(int)BadgeKind.Cosmetology:-1;}
    private long Funds(){long f=0;List<Household> seen=new List<Household>();foreach(ulong id in Hired){SimDescription d=SimDescription.Find(id);if(d!=null&&d.Household!=null&&!seen.Contains(d.Household)){seen.Add(d.Household);f+=d.Household.FamilyFunds;}}return f;}
    // 0 = still setting up, 1 = open with every employee assigned, -1 = failed (Why).
    private DateTime CalledAt;
    // Places every hired employee on a free spot of a 3.5 m ring around the owner, so each one can be reached.
    private void SpreadStaff()
    {
     Vector3 c=Owner.Position;int n=Math.Max(1,Hired.Count);
     for(int i=0;i<Hired.Count;i++){Sim s=Live(Hired[i]);if(s==null)continue;
      double a=2*Math.PI*i/n;Vector3 want=c+new Vector3((float)Math.Cos(a)*3.5f,0,(float)Math.Sin(a)*3.5f);Vector3 to,fw;
      try{if(s.InteractionQueue!=null)s.InteractionQueue.CancelAllInteractions();if(World.FindGoodLocation(s.ObjectId,new World.FindGoodLocationParams(want),out to,out fw)){s.SetPosition(to);Log("EMP_SPREAD; sim="+Name(Hired[i])+"; to="+to);}else Log("EMP_SPREAD_FAIL; sim="+Name(Hired[i]));}
      catch(ResetException){throw;}catch(Exception ex){Log("EMP_SPREAD_FAIL; sim="+Name(Hired[i])+"; "+ex.Message);}}
    }
    private static bool Queued(Sim sim,Type definition){if(sim==null||sim.InteractionQueue==null)return false;foreach(InteractionInstance i in sim.InteractionQueue.InteractionList)if(i.InteractionDefinition!=null&&i.InteractionDefinition.GetType()==definition)return true;return false;}
    public int Step(DateTime now)
    {
     if(State=="working")return 1;if(now<At)return 0;if(Deadline==DateTime.MinValue)Deadline=now.AddMinutes(4);
     if(State=="call"){
      // Teleport() runs CancelAllInteractions on the owner in the same frame as
      // the build; a click queued before that cancel is processed is swallowed
      // with it (0.36.24 logs: CLICK, no BUSINESS_SIGN, then EMP_CALL_RETRY).
      // A player never clicks inside that frame: wait until the owner has been
      // idle, with an empty queue, on two steps one second apart.
      if(Owner.CurrentInteraction!=null||Owner.InteractionQueue.Count>0){IdleSteps=0;if(Owner.CurrentInteraction!=null&&Owner.CurrentInteraction.Autonomous)Owner.InteractionQueue.CancelAllInteractions();if(now>Deadline){Why="owner never idle before Convocar empleados";return -1;}At=now.AddSeconds(1);return 0;}
      if(++IdleSteps<2){At=now.AddSeconds(1);return 0;}
      // An earlier scenario (business_devices) can leave the owner on another lot: a player stands at the sign.
      if(Lot!=null&&Owner.LotCurrent!=Lot&&Sign!=null){Massage.Move(Owner,Sign.Position);Log("EMP_OWNER_TO_LOT; onLot="+(Owner.LotCurrent==Lot));IdleSteps=0;At=now.AddSeconds(2);return 0;}
      if(!F.ClickRow(Owner,Sign,typeof(BusinessSign.Definition),"convocar_empleados",delegate(InteractionDefinition d){return ((BusinessSign.Definition)d).Command==1;})){if(now>Deadline){Why="Convocar empleados not offered";return -1;}At=now.AddSeconds(3);return 0;}
      State="arrive";Deadline=now.AddMinutes(7);CalledAt=now;At=now.AddSeconds(2);return 0;}
     int here;string text=Text(out here);
     if(now>=NextLog){NextLog=now.AddSeconds(10);Log("EMP_WAIT; state="+State+"; onDuty="+B.StaffOnDuty+"; open="+B.Open+"; staff="+text);}
     if(State=="arrive"){if(!B.StaffOnDuty&&now>CalledAt.AddSeconds(60)&&!Queued(Owner,typeof(BusinessSign.Definition))){if(++CallRetries>4){Why="Convocar empleados never put the staff on duty after "+CallRetries+" calls";return -1;}Log("EMP_CALL_RETRY; owner="+(Owner.CurrentInteraction==null?"idle":Owner.CurrentInteraction.GetType().Name));State="call";IdleSteps=0;At=now;return 0;}if(!B.StaffOnDuty||here<Hired.Count){if(now>Deadline){Why="employees never arrived; onDuty="+B.StaffOnDuty+"; staff="+text;return -1;}At=now.AddSeconds(2);return 0;}
      foreach(ulong rid in Hired)Rested(Live(rid));Log("EMP_ARRIVED; staff="+text);State="assign";Index=0;Clicked=-1;Deadline=now.AddMinutes(6);At=now.AddSeconds(1);return 0;}
     if(State=="assign"){
      if(Index>=Hired.Count){State="open";Deadline=now.AddMinutes(3);At=now.AddSeconds(1);return 0;}
      ulong id=Hired[Index];StaffData e=B.Employee(id);Sim s=Live(id);StaffJob job=Jobs[Index];
      if(e==null||e.Quit){Why=Name(id)+" left the business before assignment";return -1;}
      if(!e.Unassigned&&e.Job==job){Log("EMP_ASSIGNED; sim="+Name(id)+"; job="+job+"; tries="+Tries+"; at="+Bootstrap.Now);Index++;Clicked=-1;Tries=0;At=now.AddSeconds(1);return 0;}
      // User, 10/12/2026: «si falla 3 veces ... mover a los empleados de lugar para dar espacio, estaban todos juntos».
      // An order that ended without applying (bench 20261210_165238: RouteFailed/SynchronizationFailed, the staff
      // bunched on one spot) is retried; after three failures the employees are spread out on the lot first.
      if(Clicked==Index&&now>ClickAt.AddSeconds(8)&&!Queued(Owner,typeof(EmployeeOrder.Definition))){Log("EMP_ORDER_FAILED; sim="+Name(id)+"; job="+job+"; try="+Tries);Clicked=-1;if(Tries>=3&&!Spread){SpreadStaff();Spread=true;Deadline=now.AddMinutes(4);At=now.AddSeconds(3);return 0;}}
      if(now>Deadline){Why="assignment "+job+" never applied to "+Name(id)+"; owner="+(Owner.CurrentInteraction==null?"idle":Owner.CurrentInteraction.GetType().Name);return -1;}
      if(Clicked!=Index||now>ClickAt.AddSeconds(90)){
       StaffJob want=job;
       if(s==null||!F.ClickRow(Owner,s,typeof(EmployeeManagement.Definition),"asignar_"+job,delegate(InteractionDefinition d){EmployeeManagement.Definition m=d as EmployeeManagement.Definition;return m!=null&&m.Action==EmployeeManagement.Command.Assign&&m.Job==want;})){At=now.AddSeconds(3);return 0;}
       Clicked=Index;ClickAt=now;Tries++;}
      At=now.AddSeconds(2);return 0;}
     if(State=="open"){
      if(!B.Open&&!F.ClickRow(Owner,Sign,typeof(BusinessSign.Definition),"abrir_negocio",delegate(InteractionDefinition d){return ((BusinessSign.Definition)d).Command==0;})){if(now>Deadline){Why="Abrir negocio not offered";return -1;}At=now.AddSeconds(3);return 0;}
      State="open_wait";At=now.AddSeconds(2);return 0;}
     if(State=="open_wait"){if(!B.Open){if(now>Deadline){Why="the sign never opened the business";return -1;}At=now.AddSeconds(2);return 0;}
      WageBefore=B.WageExpenses;FundsBefore=Funds();foreach(ulong id in Hired)XpBefore[id]=Xp(id);
      Log("EMP_OPEN; at="+Bootstrap.Now+"; wageExpenses="+WageBefore+"; staffFunds="+FundsBefore+"; staff="+text);State="working";return 1;}
     return 0;
    }
    // What each employee is doing, logged on change.
    public void Watch()
    {
     foreach(ulong id in Hired){Sim s=Live(id);string a=s==null||s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;string prev;
      if(Current.TryGetValue(id,out prev)&&prev==a)continue;Current[id]=a;StaffData e=B.Employee(id);
      Dictionary<string,int> seen;if(!Seen.TryGetValue(id,out seen)){seen=new Dictionary<string,int>();Seen[id]=seen;}int n;seen.TryGetValue(a,out n);seen[a]=n+1;
      Log("EMP_ACTION; sim="+Name(id)+"; job="+(e==null?"gone":e.Unassigned?"unassigned":e.Job.ToString())+"; action="+a+"; onLot="+(s!=null&&s.LotCurrent==Lot)+"; break="+(e!=null&&e.OnBreak)+"; at="+Bootstrap.Now);}
    }
    public int Count(int index,string action){Dictionary<string,int> seen;int n=0;if(index<Hired.Count&&Seen.TryGetValue(Hired[index],out seen))foreach(KeyValuePair<string,int> kv in seen)if(kv.Key.IndexOf(action)>=0)n+=kv.Value;return n;}
    public long Wages{get{return B.WageExpenses-WageBefore;}}
    // Informative only: the crew may share a household with a customer, whose purchases come out of the same funds.
    public long StaffPaid{get{return Funds()-FundsBefore;}}
    public bool Working{get{return State=="working";}}
    public string Report()
    {
     string text="";
     for(int i=0;i<Hired.Count;i++){ulong id=Hired[i];StaffData e=B.Employee(id);float[] a=Xp(id),b;if(!XpBefore.TryGetValue(id,out b))b=new float[7];int k=BadgeIndex(Jobs[i]);
      string acts="";Dictionary<string,int> seen;if(Seen.TryGetValue(id,out seen))foreach(KeyValuePair<string,int> kv in seen)if(kv.Key!="idle")acts+=kv.Key+"x"+kv.Value+",";
      text+=Name(id)+"("+Jobs[i]+(k>=0?"; xp="+b[k].ToString("0.#")+">"+a[k].ToString("0.#"):"")+"; did="+acts+(e==null?"; gone":e.Quit?"; quit":"")+(e!=null&&e.OnBreak?"; break":"")+") ";
      string xb="",xa="";for(int j=0;j<7;j++){xb+=(j==0?"":",")+b[j].ToString("0.##");xa+=(j==0?"":",")+a[j].ToString("0.##");}
      Log("EMP_FINAL; sim="+Name(id)+"; job="+Jobs[i]+"; xpBefore="+xb+"; xpAfter="+xa+"; satisfaction="+(e==null?-1:e.Satisfaction)+"; unpaid="+(e==null?0:e.UnpaidWages)+"; wage="+(e==null?0:e.HourlyWage)+"; did="+acts);}
     text+="wages="+Wages+"; staffPaid="+StaffPaid+"; ";
     Log("EMP_REPORT; state="+State+"; "+text);return text;
    }
    // Employees still on the lot go back home with the customers at teardown.
    public void SendHome()
    {
     foreach(ulong id in Hired){Sim s=Live(id);if(s==null||s.LotCurrent!=Lot)continue;
      try{s.InteractionQueue.CancelAllInteractions();SimDescription d=s.SimDescription;Lot own=d.Household==null?null:d.Household.LotHome;if(own==null)continue;Vector3 pos,fw;GlobalFunctions.FindGoodLocation(s,new World.FindGoodLocationParams(own.GetCenterPosition()),out pos,out fw);s.SetPosition(pos);}catch(ResetException){throw;}catch(Exception){}}
    }
   }
   // Same pie-menu emulation as Shop.Click, for scenarios outside the shop.
   internal bool ClickRow(Sim actor,GameObject target,Type type,string label,Predicate<InteractionDefinition> want)
   {
    if(actor==null||target==null||target.HasBeenDestroyed){Log("CLICK_FAIL; "+label+"; no actor/target");return false;}
    List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
    foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&type.IsInstanceOfType(pair.InteractionDefinition))pair.AddInteractions(actor,rows);
    string seen="";
    foreach(InteractionObjectPair row in rows){
     if(want!=null&&!want(row.InteractionDefinition))continue;
     InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
     GreyedOutTooltipCallback tip=null;InteractionTestResult res=row.InteractionDefinition.Test(ref ip,ref tip);seen+="[test="+res+"]";
     if(!IUtil.IsPass(res))continue;InteractionInstance inst=row.InteractionDefinition.CreateInstanceFromParameters(ref ip);bool immediate=inst is IImmediateInteraction;
     if(immediate)Simulator.AddObject(new ImmediateInteractionTask(actor,inst));else actor.InteractionQueue.Add(inst);
     Log("CLICK; "+label+"; actor="+actor.FullName+"; target="+target.GetType().Name+"; id="+target.ObjectId+"; immediate="+immediate);return true;
    }
    if(rows.Count==0){string have="";foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null)have+=pair.InteractionDefinition.GetType().FullName+",";seen+="[have="+have+"]";}
    Log("CLICK_FAIL; "+label+"; rows="+rows.Count+"; "+seen);return false;
   }
   // Buy mode only rotates furniture in 45/90 degree steps: lay the fixture out on the nearest cardinal axes.
   // Each scenario starts with a rested active Sim (the bench runs for many sim hours; only the disposable copy).
   // The test world has no free residential lot: a new Sim lodges in the nearest NPC household with room.
   internal static Lot Lodge(SimDescription d,Vector3 near,Lot home)
   {
    Household host=null;float hd=float.MaxValue;
    foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l==home||l.Household==null||l.Household==Household.ActiveHousehold||l.Household.IsSpecialHousehold||l.Household.NumMembers+1>8||Registry.At(l)!=null)continue;float dd=(l.GetCenterPosition()-near).Length();if(dd<hd){hd=dd;host=l.Household;}}
    if(host==null){Log("BENCH_LODGE_FAIL; sim="+d.FullName);return null;}
    if(d.Household!=null)d.Household.Remove(d);host.Add(d);Log("BENCH_LODGED; sim="+d.FullName+"; household="+host.Name+"; lot="+(host.LotHome==null?0:host.LotHome.LotId));return host.LotHome;
   }
   // A scenario may leave the player's Sim on a chair; moved away from it, the Sim keeps the sitting posture and refuses every order.
   internal static void StandUp(Sim s){if(s==null||s.HasBeenDestroyed||s.Posture==null||s.Posture is Sim.StandingPosture)return;Log("BENCH_STAND; sim="+s.FullName+"; posture="+s.Posture.GetType().Name);s.SetObjectToReset();}
   internal static void Rested(Sim s)
   {
    if(s==null||s.Motives==null)return;
    foreach(CommodityKind k in new CommodityKind[]{CommodityKind.Hunger,CommodityKind.Energy,CommodityKind.Bladder,CommodityKind.Hygiene,CommodityKind.Fun,CommodityKind.Social})try{s.Motives.SetValue(k,90f);}catch(ResetException){throw;}catch(Exception){}
    Log("BENCH_RESTED; sim="+s.FullName);
   }
   internal static void Cardinal(ref Vector3 fw,ref Vector3 rt)
   {
    Vector3 f=Math.Abs(fw.x)>Math.Abs(fw.z)?new Vector3(Math.Sign(fw.x),0,0):new Vector3(0,0,fw.z<0?-1:1);
    Vector3 r=new Vector3(-f.z,0,f.x);if(r.x*rt.x+r.z*rt.z<0)r=new Vector3(-r.x,0,-r.z);fw=f;rt=r;
   }
   internal void AimAt(GameObject o,string key)
   {
    Vector3 f=o.ForwardVector;f.y=0;if(f.Length()<1e-3f)f=new Vector3(0,0,1);f.Normalize();Vector3 r=new Vector3(-f.z,0,f.x);
    Vector3 eye=o.Position+f*3.2f+r*1.6f+new Vector3(0,2.2f,0),target=o.Position+new Vector3(0,0.8f,0);
    try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key="+key);
   }
   public void WorkbenchScenario(ScenarioResult r)
   {
    Craft c=new Craft(this,r);
    Add("workbench_build",delegate{return c.Build();});
    Add("workbench_craft",delegate{return c.Tick();});
    Do("workbench_report",delegate{c.Report();});
   }
   // Toy, flower and robot workbenches on the home lot: the active Sim makes one
   // product at each from the pie menu, as in TS2 (pay the cost, work, store it).
   public sealed class Craft
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Lot;private Vector3 C,Fw,Rt;private float HF,HR;
    private readonly List<OFBWorkbench> Benches=new List<OFBWorkbench>();private readonly List<string> Results=new List<string>();
    private int Index=-1,OwnedStart=-1;private string State="next";private DateTime At,Deadline;private bool Failed,Started,Completed;
    private WorkbenchArtifact Product;private long FundsBefore;private WorkbenchRecipeData Recipe;
    public Craft(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="workbench="+why+"; ";Log("CRAFT_BENCH_FAIL; "+why);return true;}
    private long Funds(){return Leader==null||Leader.Household==null?0:Leader.Household.FamilyFunds;}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Lot=Leader.LotHome;if(Lot==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("workbench");Service.Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
     // Workbench menus need the Sim on the bench lot; an earlier scenario (pets) can leave the Sim at the shop.
     if(Leader.LotCurrent!=Lot){try{Leader.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}Massage.Move(Leader,C-Fw*5f);Log("CRAFT_BENCH_SIM_HOME; onLot="+(Leader.LotCurrent==Lot));}
     ulong[] keys={0xD5014D35FD0C354AUL,0x87EABBDBE7263EE7UL,0xC6F0050151FC7B2AUL};string[] names={"toy","flower","robot"};
     for(int i=0;i<keys.Length;i++){
      GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(keys[i],0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("CRAFT_BENCH_OBJECT_FAIL; "+names[i]+"; "+ex.Message);}
      if(o==null){Log("CRAFT_BENCH_OBJECT_FAIL; "+names[i]);continue;}F.Owned.Add(o);o.SetForward(Fw);
      if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(C+Rt*((i-1)*3.2f)-Fw*2.5f),false)){Log("CRAFT_BENCH_PLACE_FAIL; "+names[i]);continue;}
      o.SetForward(Fw);o.AddToWorld();OFBWorkbench b=o as OFBWorkbench;if(b==null){Log("CRAFT_BENCH_TYPE; "+names[i]+"="+o.GetType().Name);continue;}
      Benches.Add(b);Log("CRAFT_BENCH_PLACED; kind="+b.Kind+"; id="+b.ObjectId+"; position="+b.Position+"; onLot="+(b.LotCurrent==Lot));
     }
     if(Benches.Count==0)return Fail("no workbench placed");
     try{if(Leader.Household!=null&&Leader.Household.FamilyFunds<5000)Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     At=DateTime.UtcNow.AddSeconds(3);return true;
    }
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(State=="next"){
      Index++;if(Index>=Benches.Count)return true;OFBWorkbench b=Benches[Index];Recipe=null;
      foreach(WorkbenchRecipeData x in WorkbenchCatalog.Recipes)if(x.Kind==b.Kind&&x.CanMake(WorkbenchService.Badge(Leader,b))){Recipe=x;break;}
      if(Recipe==null){Results.Add(b.Kind+"=no_recipe");Log("CRAFT_BENCH_NO_RECIPE; kind="+b.Kind);return false;}
      // The employee-order path reuses a stored name/description (WorkbenchAssignOrder), so no text dialog has to be typed into.
      b.AssignedEmployeeId=Leader.SimDescription.SimDescriptionId;b.AssignedRecipeId=Recipe.Id;b.AssignedPreset=0;b.AssignedName=null;b.AssignedDescription=null;
      FundsBefore=Funds();Started=Completed=false;Product=null;int id=Recipe.Id;
      if(!F.ClickRow(Leader,b,typeof(WorkbenchInteraction.Definition),"fabricar_"+b.Kind,delegate(InteractionDefinition d){WorkbenchInteraction.Definition w=(WorkbenchInteraction.Definition)d;return w.Bound&&w.Action==WorkbenchInteraction.Command.Many&&w.RecipeId==id;})){Results.Add(b.Kind+"=not_offered");return false;}
      Log("CRAFT_BENCH_CLICK; kind="+b.Kind+"; recipe="+Recipe.Product+"; cost="+Recipe.Cost+"; funds="+FundsBefore);
      State="craft";Deadline=now.AddMinutes(9);F.AimAt(b,"workbench_"+b.Kind);return false;
     }
     OFBWorkbench st=Benches[Index];WorkbenchOrder o=st.Order;
     if(o!=null&&!Started){Started=true;long charged=FundsBefore-Funds();Log("CRAFT_BENCH_STARTED; kind="+st.Kind+"; paid="+o.Paid+"; charged="+charged+"; cost="+Recipe.Cost);if(charged!=Recipe.Cost)Log("CRAFT_BENCH_CHARGE_MISMATCH; kind="+st.Kind+"; charged="+charged+"; cost="+Recipe.Cost);}
     if(st.Output!=null&&!Completed)Product=st.Output;
     if(o!=null&&o.Finished&&Product!=null&&!Completed){Completed=true;Log("CRAFT_BENCH_DONE; kind="+st.Kind+"; product="+Product.GetType().Name+"; defective="+o.Defective+"; value="+Product.Value+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));}
     if(Completed&&(st.Output!=Product||Product.HasBeenDestroyed)){
      bool inInventory=Product.Parent==null&&!Product.InWorld;Log("CRAFT_BENCH_STORED; kind="+st.Kind+"; product="+Product.GetType().Name+"; inventory="+inInventory+"; inLeader="+Leader.Inventory.Contains(Product));
      Results.Add(st.Kind+"=made("+Product.GetType().Name+")");try{Leader.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}State="next";At=now.AddSeconds(6);return false;
     }
     if(now>Deadline){Results.Add(st.Kind+"=timeout(progress="+(o==null?-1:o.Progress)+"; started="+Started+")");Log("CRAFT_BENCH_TIMEOUT; kind="+st.Kind+"; order="+(o!=null)+"; progress="+(o==null?-1:o.Progress)+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));
      try{Leader.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}State="next";At=now.AddSeconds(6);}
     return false;
    }
    public void Report()
    {
     bool ok=!Failed&&Benches.Count==3;foreach(string s in Results)if(s.IndexOf("=made(")<0)ok=false;if(Results.Count<Benches.Count)ok=false;
     string text=string.Join("; ",Results.ToArray());Log("CRAFT_BENCH_REPORT; ok="+ok+"; benches="+Benches.Count+"; "+text);
     if(!Failed){R.Ok=ok;R.Detail+="workbench: "+text+"; ";}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("CRAFT_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ 0.37 massage table (TS2 EP9)
   // Another adult of the active household for two-Sim scenarios (prefers the bench chef/waiter).
   internal Sim PartnerOf(Sim leader)
   {
    foreach(Sim c in new Sim[]{Waiter,Chef})if(c!=null&&c!=leader&&!c.HasBeenDestroyed&&c.SimDescription.YoungAdultOrAbove)return c;
    if(leader!=null&&leader.Household!=null)foreach(Sim c in leader.Household.AllActors)if(c!=null&&c!=leader&&!c.HasBeenDestroyed&&c.SimDescription.YoungAdultOrAbove&&c.SimDescription.IsHuman)return c;
    return null;
   }
   public void CatalogScenario(ScenarioResult r)
   {
    Catalog c=new Catalog(r);
    Add("catalog_build",delegate{return c.Build();});
    Add("catalog_run",delegate{return c.Tick();});
    Do("catalog_report",delegate{c.Report();});
   }
   // 0.37.4 catalog categories: the native catalog's flags of all 41 visible products, then (in Buy
   // mode, driven from a UI tick because the scenario task only runs in live mode) the collection,
   // the by-room / by-function buttons the BuyController itself matches to each product, a visual
   // tour selecting products in the catalog, and the "Abren Negocios" filter row switched on.
   public sealed class Catalog
   {
    // instance, group, room, room sub, function, function sub (tools/fix_catalog_categories_0374.py)
    private static readonly ulong[][] Expected={
     new ulong[]{0x001CEDFF9491A0F1UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0x12844A795B5E3D92UL,0x00000000UL,0UL,0UL,4096UL,35184372088832UL},
     new ulong[]{0x13993FB9F77B9468UL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0x2B7456FF2CF04CDFUL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0x47C8C3595105F71EUL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0x508CDBFFD6146595UL,0x00000000UL,0UL,0UL,4096UL,576460752303423488UL},
     new ulong[]{0x592B3C14A105E40DUL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0x5C752135784E3D00UL,0x00000000UL,0UL,0UL,512UL,288230376151711744UL},
     new ulong[]{0x606B38CF0795C54EUL,0x00000000UL,66UL,140737488355328UL,4096UL,68719476736UL},
     new ulong[]{0x642CAF73AFC35DC3UL,0x00000000UL,0UL,0UL,512UL,137438953472UL},
     new ulong[]{0x6CE7931D3AFF64DFUL,0x00000000UL,198UL,72057594037927936UL,128UL,268435456UL},
     new ulong[]{0x6F3687C3379739F3UL,0x00000000UL,0UL,0UL,4096UL,35184372088832UL},
     new ulong[]{0x76D39540C420C868UL,0x00000000UL,0UL,0UL,4096UL,576460752303423488UL},
     new ulong[]{0x8280E496DBB7DAC8UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0x835C74CFB56E28DBUL,0x00000000UL,2UL,8589934592UL,4UL,256UL},
     new ulong[]{0x869450294DC4E167UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0x87EABBDBE7263EE7UL,0x00000000UL,128UL,4096UL,8UL,4096UL},
     new ulong[]{0x882E3C34F0ADAB90UL,0x00000000UL,272UL,1125899906973696UL,256UL,36028797018963968UL},
     new ulong[]{0x8ABFC95284CD1B94UL,0x00000000UL,0UL,0UL,512UL,137438953472UL},
     new ulong[]{0xCA216BABA0CF1E4DUL,0x00000000UL,128UL,72057594037927936UL,4UL,256UL},
     new ulong[]{0x989B2F9797586185UL,0x00000000UL,0UL,0UL,512UL,288230376151711744UL},
     new ulong[]{0x9930B4B2705DA8CBUL,0x00000000UL,256UL,536870912UL,128UL,268435456UL},
     new ulong[]{0x995D9FDEBD1690B5UL,0x00000000UL,32UL,4294967296UL,2048UL,1099511627776UL},
     new ulong[]{0x9A018CEE51A28766UL,0x00000000UL,256UL,536870912UL,128UL,268435456UL},
     new ulong[]{0xB0AD40D787552ECBUL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0xB364C9DA9ED65730UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0xB907F9DFD41E37AEUL,0x00000000UL,32UL,268435456UL,8UL,262144UL},
     new ulong[]{0xBC04B514DB92531FUL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0xC6F0050151FC7B2AUL,0x00000000UL,128UL,4096UL,8UL,4096UL},
     new ulong[]{0xD494A2434108B00FUL,0x00000000UL,0UL,0UL,512UL,288230376151711744UL},
     new ulong[]{0xD5014D35FD0C354AUL,0x00000000UL,128UL,4096UL,8UL,4096UL},
     new ulong[]{0xD5776B613C30B617UL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0xD7101B81F3F76088UL,0x00000000UL,0UL,0UL,512UL,288230376151711744UL},
     new ulong[]{0xD819D1FC3B5DF808UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0xE6B9B62C776E6C61UL,0x00000000UL,4UL,72057594037927936UL,4096UL,68719476736UL},
     new ulong[]{0xE80FE87DF7A5D7C9UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0xEF019F9ABC8ECB7CUL,0x00000000UL,0UL,0UL,2UL,8UL},
     new ulong[]{0xF0DD5A40126BC0A8UL,0x00000000UL,256UL,536870912UL,128UL,268435456UL},
     new ulong[]{0xF257CFD4542F3CD0UL,0x00000000UL,130UL,140771848093696UL,4096UL,68719476736UL},
     new ulong[]{0x16C069EE5AF6AB51UL,0x48000000UL,16UL,576460752303423488UL,16384UL,4611686018427387904UL},
     new ulong[]{0xD71A2486CC90E18FUL,0x48000000UL,16UL,576460752303423488UL,16384UL,8589934592UL},
    };
    // native single-room products (instance, group, room, room sub bit) to map each room tab's sub-category buttons
    private static readonly ulong[][] Natives={
     new ulong[]{0x00000000000003E9UL,0x00000000UL,0x2UL,7UL},
     new ulong[]{0x0000000000000536UL,0x00000000UL,0x2UL,33UL},
     new ulong[]{0x000000000000037EUL,0x00000000UL,0x2UL,39UL},
     new ulong[]{0x0000000000000355UL,0x00000000UL,0x2UL,44UL},
     new ulong[]{0x0000000000000541UL,0x00000000UL,0x2UL,57UL},
     new ulong[]{0x00000000000006E7UL,0x00000000UL,0x10UL,30UL},
     new ulong[]{0x0000000000000578UL,0x00000000UL,0x10UL,49UL},
     new ulong[]{0x0000000000000555UL,0x00000000UL,0x10UL,50UL},
     new ulong[]{0x00000000000009F0UL,0x00000000UL,0x10UL,55UL},
     new ulong[]{0x000000000000079AUL,0x00000000UL,0x10UL,56UL},
     new ulong[]{0x0000000000000489UL,0x00000000UL,0x20UL,24UL},
     new ulong[]{0x000000000000035AUL,0x00000000UL,0x20UL,26UL},
     new ulong[]{0x0000000000000363UL,0x00000000UL,0x20UL,27UL},
     new ulong[]{0x000000000000057BUL,0x00000000UL,0x20UL,28UL},
     new ulong[]{0x000000000000057BUL,0x00000000UL,0x20UL,56UL},
     new ulong[]{0x000000000000036EUL,0x00000000UL,0x40UL,37UL},
     new ulong[]{0x0000000000000518UL,0x00000000UL,0x40UL,53UL},
     new ulong[]{0x0000000000000369UL,0x00000000UL,0x80UL,11UL},
     new ulong[]{0x00000000000005E4UL,0x00000000UL,0x80UL,12UL},
     new ulong[]{0x00000000000004F8UL,0x00000000UL,0x80UL,13UL},
     new ulong[]{0x0000000000000366UL,0x00000000UL,0x80UL,35UL},
     new ulong[]{0x000000000000036DUL,0x00000000UL,0x80UL,46UL}
    };
    private static readonly ulong[] Tour=BuildTour();private static ulong[] BuildTour(){List<ulong> l=new List<ulong>{0x882E3C34F0ADAB90UL,0xB907F9DFD41E37AEUL};foreach(ulong[] e in Expected)if(e[2]!=0&&!l.Contains(e[0]))l.Add(e[0]);foreach(ulong[] e in Expected)if(e[2]==0&&!l.Contains(e[0]))l.Add(e[0]);return l.ToArray();}private int TourInGrid,TourBadged,TourTry;
    private const System.Reflection.BindingFlags Any=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
    private readonly ScenarioResult R;private Lot Home;private Window Main;private bool Hooked,Done,Failed;private string State="enter";private DateTime At,Deadline,NextTick;private int Index;
    private readonly List<string> Results=new List<string>();private object FilterCell;private Delegate FilterChanged;
    public Catalog(ScenarioResult r){R=r;}
    private void Fail(string why){Failed=true;R.Ok=false;R.Detail+="catalog="+why+"; ";Log("CATALOG_BENCH_FAIL; "+why);}
    private void Note(string s){Results.Add(s);Log("CATALOG_BENCH_RESULT; "+s);}
    private static ResourceKey Key(ulong[] e){return new ResourceKey(e[0],0x319e4f1d,(uint)e[1]);}
    private static Sims3.SimIFace.BuildBuy.BuildBuyProduct Product(ulong[] e){return UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object,Key(e));}
    private static ulong[] Row(ulong inst){foreach(ulong[] e in Expected)if(e[0]==inst)return e;return null;}
    private static string Hex(ulong v){return "0x"+v.ToString("X");}
    public bool Build()
    {
     Sim leader=Sim.ActiveActor;if(leader==null){Fail("no active Sim");Done=true;return true;}Home=leader.LotHome;if(Home==null){Fail("no home lot");Done=true;return true;}
     int ok=0,missing=0,wrong=0,filter=0;
     foreach(ulong[] e in Expected)
     {
      Sims3.SimIFace.BuildBuy.BuildBuyProduct p=Product(e);if(p==null){missing++;Log("CATALOG_BENCH_PRODUCT; key="+Hex(e[0])+"; product=null");continue;}
      bool same=p.RoomTypeFlags==(e[2]==0?0x80000000u:(uint)e[2])&&p.BuyRoomSubCategoryFlags==(e[3]==0?0x8000000000000000UL:e[3])&&p.BuyCategoryFlags==(uint)e[4]&&p.BuySubCategoryFlags==e[5];if(same)ok++;else wrong++;
      bool member=BusinessCatalogProducts.Contains(Key(e));if(member)filter++;
      Log("CATALOG_BENCH_PRODUCT; key="+Hex(e[0])+"; name="+p.CatalogName+"; room="+Hex(p.RoomTypeFlags)+"; roomSub="+Hex(p.BuyRoomSubCategoryFlags)+"; buy="+Hex(p.BuyCategoryFlags)+"; buySub="+Hex(p.BuySubCategoryFlags)+"; expected="+Hex(e[2])+"/"+Hex(e[3])+"/"+Hex(e[4])+"/"+Hex(e[5])+"; match="+same+"; filter="+member+"; show="+p.ShowInCatalog);
     }
     Note("native_flags="+ok+"/"+Expected.Length+"; missing="+missing+"; wrong="+wrong);Note("filter_members="+filter+"/"+Expected.Length);
     if(ok!=Expected.Length)Fail("native flags "+ok+"/"+Expected.Length);if(filter!=Expected.Length)Fail("filter members "+filter+"/"+Expected.Length);
     Main=UIManager.GetMainWindow();if(Main==null){Fail("no main window");Done=true;return true;}Main.Tick+=OnTick;Hooked=true;
     F_Enter();return true;
    }
    private void F_Enter(){State="enter";Deadline=DateTime.UtcNow.AddMinutes(2);Log("CATALOG_BENCH_ENTER; lot="+Home.LotId);GameStates.TransitionToBuyMode(Home,null);}
    public bool Tick(){if(Done&&GameStates.IsLiveState){Unhook();return true;}if(!Done&&GameStates.IsLiveState&&State=="enter"&&DateTime.UtcNow>Deadline){Fail("buy mode not entered");Done=true;Unhook();return true;}return false;}
    private void Unhook(){if(Hooked&&Main!=null&&!Main.Disposed)Main.Tick-=OnTick;Hooked=false;}
    private static object Controller(){System.Reflection.FieldInfo f=typeof(BuyController).GetField("sController",Any);return f==null?null:f.GetValue(null);}
    private void Leave(string why){Log("CATALOG_BENCH_LEAVE; "+why);State="leave";Deadline=DateTime.UtcNow.AddMinutes(1);try{GameStates.TransitionToLiveMode();}catch(ResetException){throw;}catch(Exception ex){Fail("leave "+ex.Message);Done=true;}}
    private void OnTick(WindowBase sender,UIEventArgs args)
    {
     if(DateTime.UtcNow<NextTick)return;NextTick=DateTime.UtcNow.AddMilliseconds(250);
     try
     {
      DismissModal();object ctl=Controller();
      if(State=="enter"){if(BusinessContext.Editing&&ctl!=null){State="collection";At=DateTime.UtcNow.AddSeconds(8);Deadline=DateTime.UtcNow.AddSeconds(45);Log("CATALOG_BENCH_BUYMODE");}else if(DateTime.UtcNow>Deadline){Fail("buy mode not entered");Done=true;Unhook();}return;}
      if(State=="leave"){if(GameStates.IsLiveState||DateTime.UtcNow>Deadline){Done=true;Unhook();}return;}
      if(!BusinessContext.Editing||ctl==null){Fail("left buy mode in state "+State);Done=true;Unhook();return;}
      if(State=="collection")
      {
       if(DateTime.UtcNow<At)return;object[] fa=new object[]{0u,new ResourceKey()};ulong id=(ulong)typeof(BusinessCatalogCollection).GetMethod("Find",Any).Invoke(null,fa);int present=0;List<object> list=id==0?null:UserToolUtils.GetCollectionPresetList(id);
       if(list!=null)foreach(ulong[] e in Expected){bool found=false;foreach(object o in list){Sims3.SimIFace.BuildBuy.BuildBuyPreset pr=o as Sims3.SimIFace.BuildBuy.BuildBuyPreset;if(pr!=null&&pr.Product!=null){ResourceKey k=pr.Product.ProductResourceKey;if(k.InstanceId==e[0]&&k.GroupId==(uint)e[1]&&k.TypeId==0x319e4f1d){found=true;break;}}}if(found)present++;else if(DateTime.UtcNow>Deadline)Log("CATALOG_BENCH_COLLECTION_MISSING; key="+Hex(e[0]));}
       if(present<Expected.Length&&DateTime.UtcNow<=Deadline)return;
       Note("collection id="+id+"; present="+present+"/"+Expected.Length+"; entries="+(list==null?-1:list.Count));if(present!=Expected.Length)Fail("collection "+present+"/"+Expected.Length);
       State="buttons";return;
      }
      if(State=="buttons")
      {
       System.Reflection.MethodInfo byRoom=ctl.GetType().GetMethod("GetByRoomButtonMatchingProduct",Any),byFunc=ctl.GetType().GetMethod("GetCategoryButtonMatchingFlags",Any);int roomOk=0,funcOk=0;
       try{System.Collections.IDictionary dict=ctl.GetType().GetField("mRoomCatalogButtonInfoDict",Any).GetValue(ctl) as System.Collections.IDictionary;if(dict!=null)foreach(System.Collections.DictionaryEntry de in dict){object v=de.Value;Type vt=v.GetType();object room=vt.GetField("mRoom",Any).GetValue(v);WindowBase w=((WindowBase)ctl).GetChildByID((uint)de.Key,true);Log("CATALOG_BENCH_ROOMBUTTON; room="+room.GetType().GetField("mName",Any).GetValue(room)+"; button="+vt.GetField("mName",Any).GetValue(v)+"; id="+Hex((uint)de.Key)+"; mask="+Hex((ulong)vt.GetField("mCombinedMask",Any).GetValue(v))+"; exists="+(w!=null)+"; label="+(w==null?"-":w.TooltipText)+"; parent="+(w==null||w.Parent==null?"-":Hex(w.Parent.ID)));}}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_ROOMBUTTON_ERROR; "+ex.Message);}
       foreach(ulong[] e in Expected)
       {
        Sims3.SimIFace.BuildBuy.BuildBuyProduct p=Product(e);if(p==null)continue;object[] a=new object[]{p,null,null};bool found=(bool)byRoom.Invoke(ctl,a);WindowBase tab=a[1]as WindowBase,button=a[2]as WindowBase;
        uint func=(uint)byFunc.Invoke(ctl,new object[]{p.BuyCategoryFlags,p.BuySubCategoryFlags,p.BuySubCategory2Flags});
        bool roomRight=(e[2]==0)==!found;if(roomRight)roomOk++;funcOk++;
        Log("CATALOG_BENCH_BUTTONS; key="+Hex(e[0])+"; name="+p.CatalogName+"; byRoom="+found+"; tab="+(tab==null?"-":tab.ID+"/"+tab.TooltipText)+"; button="+(button==null?"-":button.ID+"/"+button.TooltipText)+"; byFunctionButton="+Hex(func)+"; roomExpected="+Hex(e[2])+"; ok="+(roomRight&&func!=0));
       }
       foreach(ulong[] n in Natives){Sims3.SimIFace.BuildBuy.BuildBuyProduct np=UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object,new ResourceKey(n[0],0x319e4f1d,(uint)n[1]));if(np==null)continue;object[] na=new object[]{np,null,null};bool nf=(bool)byRoom.Invoke(ctl,na);
        Log("CATALOG_BENCH_NATIVE; room="+Hex(n[2])+"; subBit="+n[3]+"; name="+np.CatalogName+"; roomSub="+Hex(np.BuyRoomSubCategoryFlags)+"; byRoom="+nf+"; tab="+(na[1]==null?"-":((WindowBase)na[1]).TooltipText)+"; button="+(na[2]==null?"-":((WindowBase)na[2]).ID+"/"+((WindowBase)na[2]).TooltipText));}
       Note("by_room_buttons="+roomOk+"/"+Expected.Length+"; by_function_buttons="+funcOk+"/"+Expected.Length);if(roomOk!=Expected.Length)Fail("buttons room="+roomOk);
       State="tour";Index=-1;At=DateTime.UtcNow;return;
      }
      if(State=="tour")
      {
       if(DateTime.UtcNow<At)return;Index++;
       if(Index>=Tour.Length){State="filter";At=DateTime.UtcNow;return;}
       ulong[] e=Row(Tour[Index]);Type t=ctl.GetType();object args0=Activator.CreateInstance(typeof(UIButtonClickEventArgs),true);
       try{t.GetMethod("OnCatalogBackButtonClick",Any).Invoke(ctl,new object[]{ctl,args0});}catch(ResetException){throw;}catch(Exception){}
       try{t.GetMethod(e[2]==0?"OpenDefaultByCategoryObject":"OpenDefaultByRoomObject",Any).Invoke(ctl,new object[0]);}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_TOUR_MODE_ERROR; "+(ex.InnerException??ex).Message);}
       State="tour_click";At=DateTime.UtcNow.AddSeconds(1.5);return;
      }
      if(State=="tour_click")
      {
       if(DateTime.UtcNow<At)return;ulong[] e=Row(Tour[Index]);Sims3.SimIFace.BuildBuy.BuildBuyProduct p=Product(e);Type t=ctl.GetType();object args0=Activator.CreateInstance(typeof(UIButtonClickEventArgs),true);string how="";
       try
       {
        if(e[2]!=0)
        {
         object[] a=new object[]{p,null,null};bool found=(bool)t.GetMethod("GetByRoomButtonMatchingProduct",Any).Invoke(ctl,a);
         if(found&&a[2]!=null){object tc=t.GetField("mTabContainerSortByRoom",Any).GetValue(ctl);if(tc!=null&&a[1]!=null)tc.GetType().GetMethod("SelectTab",Any).Invoke(tc,new object[]{a[1]});object roomTag=((WindowBase)a[1]).Tag;if(roomTag!=null&&roomTag.GetType().Name=="Room")t.GetMethod("OnRoomTabSelected",Any).Invoke(ctl,new object[]{roomTag});((Sims3.UI.Button)a[2]).Selected=true;t.GetMethod("OnByRoomObjectButtonClick",Any).Invoke(ctl,new object[]{a[2],null});how="room:"+((WindowBase)a[1]).TooltipText+"/"+((WindowBase)a[2]).TooltipText;}
         else how="room button not found";
        }
        else
        {
         System.Collections.IList cats=(System.Collections.IList)t.GetField("sCategoryList",Any).GetValue(null);object pick=null;string label="";foreach(object c in cats){Type ct=c.GetType();byte bit=(byte)ct.GetField("mFlagBit",Any).GetValue(c);if((string)ct.GetField("mName",Any).GetValue(c)!="All"&&bit<32&&((1u<<bit)&p.BuyCategoryFlags)!=0){pick=c;label=(string)ct.GetField("mLocalizedName",Any).GetValue(c);break;}}if(pick==null)how="category not found";else{t.GetMethod("OnSelectCategory",Any).Invoke(ctl,new object[]{pick});how="function:"+label;object tabs=t.GetField("mTabContainer",Any).GetValue(ctl);System.Reflection.MethodInfo child=tabs.GetType().GetMethod("GetChildByIndex",Any);for(uint i=0;;i++){WindowBase tab=child.Invoke(tabs,new object[]{i}) as WindowBase;if(tab==null)break;object tag=tab.Tag;if(tag==null||tag.GetType().Name!="SubCategory")continue;byte sb=(byte)tag.GetType().GetField("mFlagBit",Any).GetValue(tag);if(sb<64&&((1UL<<sb)&p.BuySubCategoryFlags)!=0){tabs.GetType().GetMethod("SelectTab",Any).Invoke(tabs,new object[]{tab});t.GetMethod("OnTabSelect",Any).Invoke(ctl,new object[]{null,tab});how+="/"+tag.GetType().GetField("mLocalizedName",Any).GetValue(tag);break;}}}
        }
       }
       catch(ResetException){throw;}catch(Exception ex){how+=" error "+(ex.InnerException??ex).GetType().Name+" "+(ex.InnerException??ex).Message;}
       Log("CATALOG_BENCH_TOUR_CLICK; index="+Index+"; key="+Hex(e[0])+"; via="+how);
       State="tour_select";At=DateTime.UtcNow.AddSeconds(1.5);return;
      }
      if(State=="tour_select")
      {
       if(DateTime.UtcNow<At)return;ulong[] e=Row(Tour[Index]);Sims3.SimIFace.BuildBuy.BuildBuyProduct p=Product(e);bool inGrid=false,visible=false;int count=-1;Type t=ctl.GetType();
       try{object grid=t.GetField("mCatalogGrid",Any).GetValue(ctl);if(grid!=null){visible=((WindowBase)grid).Visible;count=0;foreach(object it in (System.Collections.IEnumerable)grid.GetType().GetProperty("Items",Any).GetValue(grid,null)){count++;object tag=it.GetType().GetField("mTag",Any).GetValue(it);Sims3.SimIFace.BuildBuy.BuildBuyProduct bp=tag as Sims3.SimIFace.BuildBuy.BuildBuyProduct;if(bp==null&&tag is Sims3.SimIFace.BuildBuy.BuildBuyPreset)bp=((Sims3.SimIFace.BuildBuy.BuildBuyPreset)tag).Product;if(bp!=null&&bp.ProductResourceKey.InstanceId==e[0])inGrid=true;}}
        t.GetMethod("SelectCatalogGridItem",Any).Invoke(ctl,new object[]{p,false});}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_TOUR_ERROR; key="+Hex(e[0])+"; "+(ex.InnerException??ex).Message);}
       bool badged=false;try{if(inGrid){object grid=t.GetField("mCatalogGrid",Any).GetValue(ctl);System.Collections.IDictionary badges=typeof(BusinessCatalogIdentity).GetField("Badges",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)as System.Collections.IDictionary;foreach(object it in (System.Collections.IEnumerable)grid.GetType().GetProperty("Items",Any).GetValue(grid,null)){object tag=it.GetType().GetField("mTag",Any).GetValue(it);Sims3.SimIFace.BuildBuy.BuildBuyProduct bp=tag as Sims3.SimIFace.BuildBuy.BuildBuyProduct;if(bp==null&&tag is Sims3.SimIFace.BuildBuy.BuildBuyPreset)bp=((Sims3.SimIFace.BuildBuy.BuildBuyPreset)tag).Product;if(bp==null||bp.ProductResourceKey.InstanceId!=e[0])continue;WindowBase cell=(WindowBase)it.GetType().GetField("mWin",Any).GetValue(it);Sims3.UI.CustomContentIcon icon=cell==null?null:cell.GetChildByID(35,true)as Sims3.UI.CustomContentIcon;if(icon!=null&&badges.Contains(icon)){object lease=badges[icon];bool applied=(bool)lease.GetType().GetField("Applied",BindingFlags.Instance|BindingFlags.Public).GetValue(lease);WindowBase[] imgs=(WindowBase[])lease.GetType().GetField("Images",BindingFlags.Instance|BindingFlags.Public).GetValue(lease);bool shown=false;foreach(WindowBase im in imgs)if(im!=null&&!im.Disposed&&im.Visible)shown=true;badged=applied&&shown&&icon.Visible;}break;}}}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_BADGE_ERROR; "+ex.Message);}
       if((!inGrid||!badged)&&TourTry<5){TourTry++;if(visible&&TourTry<=3){At=DateTime.UtcNow.AddSeconds(2);return;}Index--;State="tour";At=DateTime.UtcNow.AddSeconds(0.5);return;}TourTry=0;if(inGrid)TourInGrid++;if(badged)TourBadged++;
       Log("CATALOG_BENCH_TOUR; index="+Index+"; key="+Hex(e[0])+"; name="+(p==null?"-":p.CatalogName)+"; inGrid="+inGrid+"; badge="+badged+"; gridVisible="+visible+"; gridItems="+count+"; room="+Hex(e[2])+"; buy="+Hex(e[4])+"; buySub="+Hex(e[5]));
       if(Index==Tour.Length-1){Note("tour_in_grid="+TourInGrid+"/"+Tour.Length+"; badge="+TourBadged+"/"+Tour.Length);if(TourInGrid!=Tour.Length)Fail("tour in grid "+TourInGrid);if(TourBadged!=Tour.Length)Fail("badges "+TourBadged);}
       State="tour";At=DateTime.UtcNow.AddSeconds(1.5);return;
      }
      if(State=="filter")
      {
       if(DateTime.UtcNow<At)return;
       // Re-show the displays (Living / Surfaces > Displays), then switch the mod's filter row on.
       ulong[] e=Row(0x8280E496DBB7DAC8UL);try{Type t=ctl.GetType();object[] a=new object[]{Product(e),null,null};if((bool)t.GetMethod("GetByRoomButtonMatchingProduct",Any).Invoke(ctl,a)&&a[2]!=null)t.GetMethod("OnByRoomObjectButtonClick",Any).Invoke(ctl,new object[]{a[2],Activator.CreateInstance(typeof(UIButtonClickEventArgs),true)});}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_FILTER_OPEN_ERROR; "+(ex.InnerException??ex).Message);}
       System.Collections.IList leases=typeof(BusinessCatalogIdentity).GetField("Filters",Any).GetValue(null)as System.Collections.IList;object lease=null;
       if(leases!=null)foreach(object l in leases){object c=l.GetType().GetField("Controller").GetValue(l);if(c==ctl){lease=l;break;}}
       if(lease==null){Fail("filter row not attached");Leave("no filter");return;}
       FilterCell=lease.GetType().GetField("NativeCell").GetValue(lease);FilterChanged=lease.GetType().GetField("Changed").GetValue(lease)as Delegate;
       FilterCell.GetType().GetMethod("SetChecked").Invoke(FilterCell,new object[]{true});FilterChanged.DynamicInvoke(new object[0]);Log("CATALOG_BENCH_FILTER; checked=true");
       State="filter_on";At=DateTime.UtcNow.AddSeconds(7);return;
      }
      if(State=="filter_on")
      {
       if(DateTime.UtcNow<At)return;
       try{FilterCell.GetType().GetMethod("SetChecked").Invoke(FilterCell,new object[]{false});FilterChanged.DynamicInvoke(new object[0]);}catch(ResetException){throw;}catch(Exception ex){Log("CATALOG_BENCH_FILTER_OFF_ERROR; "+ex.Message);}
       Log("CATALOG_BENCH_FILTER; checked=false");State="hold";At=DateTime.UtcNow.AddSeconds(2);return;
      }
      if(State=="hold"){if(DateTime.UtcNow>=At)Leave("done");return;}
     }
     catch(ResetException){throw;}
     catch(Exception ex){Exception x=ex is System.Reflection.TargetInvocationException&&ex.InnerException!=null?ex.InnerException:ex;Fail("state "+State+": "+x.GetType().Name+" "+x.Message);if(State!="leave")Leave("error");else{Done=true;Unhook();}}
    }
    public void Report(){Unhook();if(!Failed)R.Ok=true;R.Detail+="catalog="+(Failed?"FAIL":"PASS")+"("+String.Join(" | ",Results.ToArray())+"); ";Log("CATALOG_BENCH_REPORT; ok="+!Failed+"; "+String.Join(" | ",Results.ToArray()));}
   }
   public void MassageScenario(ScenarioResult r)
   {
    Massage m=new Massage(this,r);
    Add("massage_build",delegate{return m.Build();});
    Add("massage_run",delegate{return m.Tick();});
    Do("massage_report",delegate{m.Report();});
   }
   // Home lot: Give Hot Stone (female massagee) and Ask Hot Stone (male massagee) from the pie
   // menu; community lot: the NPC masseuse appears in uniform and sells a Swedish massage.
   public void AwningIconsScenario(ScenarioResult r)
   {
    AwningIcons a=new AwningIcons(r);
    Add("awning_icons_build",delegate{return a.Build();});
    Add("awning_icons_run",delegate{return a.Tick();});
   }
   // 0.39.1: the awning tool's button (Build mode, roof row) and its catalog, held on screen for
   // frame review. Their icons come from UI layouts that name the images by key.
   public sealed class AwningIcons
   {
    private const System.Reflection.BindingFlags Any=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
    private readonly ScenarioResult R;private Lot Home;private Window Main;private bool Hooked,Done,Failed;private string State="enter";private DateTime At,Deadline,NextTick;
    public AwningIcons(ScenarioResult r){R=r;}
    private void Fail(string why){Failed=true;R.Detail+="awning="+why+"; ";Log("AWNING_ICONS_FAIL; "+why);}
    private static object Field(string name){FieldInfo f=typeof(AwningToolUI).GetField(name,Any);return f==null?null:f.GetValue(null);}
    private static void Call(string name){MethodInfo m=typeof(AwningToolUI).GetMethod(name,Any,null,Type.EmptyTypes,null);if(m!=null)m.Invoke(null,null);}
    public bool Build()
    {
     Sim leader=Sim.ActiveActor;Home=leader==null?null:leader.LotHome;if(Home==null){Fail("no home lot");Done=true;return true;}
     Main=UIManager.GetMainWindow();if(Main==null){Fail("no main window");Done=true;return true;}Main.Tick+=OnTick;Hooked=true;
     Deadline=DateTime.UtcNow.AddMinutes(2);Log("AWNING_ICONS_ENTER; lot="+Home.LotId);GameStates.TransitionToBuildMode(Home,null);return true;
    }
    public bool Tick(){if(Done&&GameStates.IsLiveState){Unhook();R.Ok=!Failed;Log("AWNING_ICONS_REPORT; ok="+R.Ok);return true;}return false;}
    private void Unhook(){if(Hooked&&Main!=null&&!Main.Disposed)Main.Tick-=OnTick;Hooked=false;}
    private void Leave(){State="leave";try{GameStates.TransitionToLiveMode();}catch(ResetException){throw;}catch(Exception ex){Fail("leave "+ex.Message);}Done=true;}
    private void OnTick(WindowBase sender,UIEventArgs args)
    {
     if(DateTime.UtcNow<NextTick||Done)return;NextTick=DateTime.UtcNow.AddMilliseconds(250);
     try
     {
      if(State=="enter"){Button toggle=Field("Toggle")as Button;if(BuildController.Active&&toggle!=null&&toggle.Visible){State="button";At=DateTime.UtcNow.AddSeconds(8);Log("AWNING_ICONS_BUTTON; attached=True; area="+toggle.Area);}else if(DateTime.UtcNow>Deadline){Fail("awning button not attached");Leave();}return;}
      if(State=="button"){if(DateTime.UtcNow<At)return;State="open";Deadline=DateTime.UtcNow.AddSeconds(30);Call("Open");Log("AWNING_ICONS_OPEN");return;}
      if(State=="open"){if(true.Equals(Field("Active"))){State="catalog";At=DateTime.UtcNow.AddSeconds(12);ItemGrid grid=Field("Grid")as ItemGrid;Log("AWNING_ICONS_CATALOG; open=True; items="+(grid==null?-1:grid.Count));}else if(DateTime.UtcNow>Deadline){Fail("awning catalog not opened");Leave();}return;}
      if(State=="catalog"){if(DateTime.UtcNow<At)return;Call("Close");Log("AWNING_ICONS_CLOSE");Leave();}
     }
     catch(ResetException){throw;}
     catch(Exception ex){Fail(State+" "+ex.GetType().Name+" "+ex.Message);Leave();}
    }
   }
   public void SignsScenario(ScenarioResult r)
   {
    Signs s=new Signs(this,r);
    Add("signs_build",delegate{return s.Build();});
    Add("signs_run",delegate{return s.Tick();});
   }
   // 0.39.2: the three commercial signs lit, unlit, lit again and after a trip to Buy mode (their models are found
   // by a name built at run time), and the first Simoleon award live-draggable from the inventory.
   public void ProduceLookScenario(ScenarioResult r){ProduceLook s=new ProduceLook(this,r);Add("produce_look_build",delegate{return s.Build();});Add("produce_look_run",delegate{return s.Tick();});}
   // 0.39.3: an empty VeggiStuf, a VeggiStuf with the carrots pile and a GazeEase with the oranges pile, close and far.
   public sealed class ProduceLook
   {
    private readonly Fixture F;private readonly ScenarioResult R;private readonly List<GameObject> Bins=new List<GameObject>();private Window Main;private bool Hooked,Done;private int Step;private DateTime At,Deadline,NextTick;private Vector3 Mid,Face;
    public ProduceLook(Fixture f,ScenarioResult r){F=f;R=r;}
    private void Shot(string key,float d,float h){CameraController.SetPositionAndTarget(Mid+Face*d+new Vector3(0,h,0),Mid+new Vector3(0,.8f,0));Log("CAMERA_SHOT; key="+key);}
    public bool Build()
    {
     Sim leader=Sim.ActiveActor;Lot home=leader==null?null:leader.LotHome;if(home==null){R.Ok=false;R.Detail="no home";return true;}
     Vector3 c,fw,right;float hf,hr;Service.Frame(home,out c,out fw,out right,out hf,out hr);Cardinal(ref fw,ref right);Vector3 row=c+fw*Math.Max(1f,hf-2.5f);Face=fw;
     string[] states={null,"VeggiStufCarrots","GazeEaseOranges"};ulong[] objds={0x13993FB9F77B9468UL,0x13993FB9F77B9468UL,0xD5776B613C30B617UL};
     for(int n=0;n<3;n++){GameObject o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(objds[n],0x319E4F1D,0))as GameObject;if(o==null){Log("PRODUCE_LOOK_FAIL; create");continue;}F.Owned.Add(o);o.SetForward(fw);
      if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(row+right*((n-1)*1.6f)),false)){Log("PRODUCE_LOOK_FAIL; place "+n);continue;}o.SetForward(fw);o.AddToWorld();
      if(states[n]!=null){ProducePile p=ShopFixtures.CreatePile("ProducePile"+states[n]);if(p==null)Log("PRODUCE_LOOK_FAIL; pile "+states[n]);else{p.Owner=o as ShopDisplay;F.Owned.Add(p);p.SetPosition(o.Position);p.SetForward(o.ForwardVector);p.AddToWorld();Log("PRODUCE_LOOK_PILE; n="+n+"; pile="+p.ObjectId+"; menu="+p.GetAllInteractionsForActor(Sim.ActiveActor).Count);}}Bins.Add(o);Mid+=o.Position/3f;Log("PRODUCE_LOOK; n="+n+"; state="+(states[n]??"default")+"; id="+o.ObjectId+"; type="+o.GetType().Name);}
     Main=UIManager.GetMainWindow();Main.Tick+=OnTick;Hooked=true;At=DateTime.UtcNow.AddSeconds(4);Deadline=DateTime.UtcNow.AddMinutes(3);return true;
    }
    public bool Tick(){if(Done){if(Hooked&&Main!=null&&!Main.Disposed)Main.Tick-=OnTick;Hooked=false;R.Ok=Bins.Count==3;Log("PRODUCE_LOOK_REPORT; ok="+R.Ok);return true;}return false;}
    private void OnTick(WindowBase sender,UIEventArgs args)
    {
     DateTime now=DateTime.UtcNow;if(now<NextTick||Done)return;NextTick=now.AddMilliseconds(250);
     try{if(now>Deadline){Done=true;return;}if(now<At)return;
      if(Step==0)Shot("produce_look_near",4.5f,2.2f);else if(Step==1)Shot("produce_look_far",14f,5f);else if(Step==2)Shot("produce_look_mid",8f,3f);else{Done=true;return;}
      Step++;At=now.AddSeconds(8);}
     catch(ResetException){throw;}catch(Exception ex){Log("PRODUCE_LOOK_FAIL; "+ex.Message);Done=true;}
    }
   }
   public sealed class Signs
   {
    // Lit signs (CommercialSign) first, then the static catalog variants of the same signs (CommercialProp).
    private static readonly ulong[] Objds={0x9930B4B2705DA8CBUL,0xF0DD5A40126BC0A8UL,0x9A018CEE51A28766UL,0xC36BF40412DCE11AUL,0x3161FF240A156603UL,0x825A5EF19B814809UL};
    private readonly List<GameObject> All=new List<GameObject>();
    private readonly Fixture F;private readonly ScenarioResult R;private Lot Home;private Window Main;private bool Hooked,Done,Failed;private float Hour;private string State="lit";private DateTime At,Deadline,NextTick;
    private readonly List<CommercialSign> Placed=new List<CommercialSign>();
    public Signs(Fixture f,ScenarioResult r){F=f;R=r;}
    private void Fail(string why){Failed=true;R.Detail+="signs="+why+"; ";Log("SIGNS_FAIL; "+why);}
    private Vector3 Mid,Face;
    // Wide shot of the whole row from the front, high enough for wall-height signs.
    private void Aim(string key){if(All.Count==0)return;Vector3 eye=Mid+Face*12f+new Vector3(0,4f,0),target=Mid+new Vector3(0,1.4f,0);try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key="+key);}
    private void Light(bool on){foreach(CommercialSign s in Placed){s.Lit=on;s.RefreshLight();}Log("SIGNS_LIGHT; lit="+on+"; signs="+Placed.Count);}
    public bool Build()
    {
     Sim leader=Sim.ActiveActor;Home=leader==null?null:leader.LotHome;if(Home==null){Fail("no home lot");Done=true;return true;}
     // Front strip of the home lot, clear of the bench kitchen and fridge around the active Sim.
     Vector3 c,fw,right;float hf,hr;Service.Frame(Home,out c,out fw,out right,out hf,out hr);Cardinal(ref fw,ref right);Vector3 row=c+fw*Math.Max(1f,hf-2.5f);Face=fw;
     for(int n=0;n<Objds.Length;n++){
      GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(Objds[n],0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Fail("create "+n+" "+ex.Message);}
      if(o==null){Fail("create "+n);continue;}F.Owned.Add(o);o.SetForward(fw);
      if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(row+right*((n-2.5f)*1.8f)),false)){Fail("place "+n);continue;}
      // Blade signs hang perpendicular to their forward: turn them so the camera sees the face.
      o.SetForward(n==0?fw:n<3?right:fw);o.AddToWorld();// the grocery sign face lies on the other axis (edge-on to the camera otherwise)
      All.Add(o);Mid+=o.Position/Objds.Length;CommercialSign sign=o as CommercialSign;if(sign==null){Log("SIGNS_PROP; type="+o.GetType().Name+"; id="+o.ObjectId+"; objd="+Objds[n].ToString("X16"));if(n<3)Fail("not a sign "+o.GetType().Name);continue;}Placed.Add(sign);
      string label=o.GetType().Name;bool on=World.ResourceExists(CommercialBusiness.Model(label)),off=World.ResourceExists(CommercialBusiness.Model(label+"Off"));
      Log("SIGNS_PLACED; type="+label+"; id="+o.ObjectId+"; modelOn="+on+"; modelOff="+off);if(!on||!off)Fail("model missing "+label);
     }
     Log("SIGNS_MODEL; label=FirstSimoleonAward; exists="+World.ResourceExists(CommercialBusiness.Model("FirstSimoleonAward")));
     FirstSimoleonAward award=null;try{award=GlobalFunctions.CreateObjectOutOfWorld(FirstSimoleonReward.Instance,ProductVersion.BaseGame)as FirstSimoleonAward;}catch(ResetException){throw;}catch(Exception ex){Fail("award "+ex.Message);}
     if(award==null)Fail("award not created");else{F.Owned.Add(award);bool drag=award.IsLiveDraggingEnabled();bool moved=leader.Inventory!=null&&leader.Inventory.TryToMove(award);Log("SIGNS_AWARD; liveDrag="+drag+"; inInventory="+moved);if(!drag)Fail("award not live-draggable");}
     Main=UIManager.GetMainWindow();if(Main==null){Fail("no main window");Done=true;return true;}Main.Tick+=OnTick;Hooked=true;
     Aim("signs_lit");At=DateTime.UtcNow.AddSeconds(6);Deadline=DateTime.UtcNow.AddMinutes(4);return true;
    }
    public bool Tick(){if(Done&&GameStates.IsLiveState){Unhook();R.Ok=!Failed;Log("SIGNS_REPORT; ok="+R.Ok);return true;}return false;}
    private void Unhook(){if(Hooked&&Main!=null&&!Main.Disposed)Main.Tick-=OnTick;Hooked=false;}
    private void OnTick(WindowBase sender,UIEventArgs args)
    {
     DateTime now=DateTime.UtcNow;if(now<NextTick||Done)return;NextTick=now.AddMilliseconds(250);
     try
     {
      if(now>Deadline){Fail("timeout in "+State);if(!GameStates.IsLiveState)GameStates.TransitionToLiveMode();Done=true;return;}
      if(now<At)return;
      if(State=="lit"){Light(false);Aim("signs_unlit");State="unlit";At=now.AddSeconds(6);return;}
      if(State=="unlit"){Light(true);Aim("signs_relit");State="relit";At=now.AddSeconds(5);return;}
      if(State=="relit"){Log("SIGNS_BUY_ENTER");GameStates.TransitionToBuyMode(Home,null);State="buy";At=now.AddSeconds(10);return;}
      if(State=="buy"){Log("SIGNS_BUY_LEAVE; buy="+GameStates.IsBuyState);GameStates.TransitionToLiveMode();State="back";At=now.AddSeconds(6);return;}
      if(State=="back"){if(!GameStates.IsLiveState)return;int ok=0;foreach(GameObject s in All)if(!s.HasBeenDestroyed&&s.InWorld)ok++;Log("SIGNS_AFTER_BUY; present="+ok+"/"+All.Count);if(ok!=All.Count||Placed.Count!=3)Fail("signs gone after Buy mode");Aim("signs_after_buy");State="night";At=now.AddSeconds(6);return;}
      // 0.39.3: neon at night (lit parts FullBright, grocery off overlay hidden). Clock moved to 22:00, then restored.
      if(State=="night"){Hour=SimClock.HoursPassedOfDay;SimClock.SetStartTime(SimClock.CurrentDayOfWeek,22f);Log("SIGNS_NIGHT; from="+Hour+"; now="+SimClock.HoursPassedOfDay);Light(true);Aim("signs_night_lit");State="night_off";At=now.AddSeconds(10);return;}
      if(State=="night_off"){Light(false);Aim("signs_night_unlit");State="night_on";At=now.AddSeconds(8);return;}
      // Moving the clock back freezes it (seen 17/12): the night stays as the last phase; run signs on its own.
      if(State=="night_on"){Light(true);Aim("signs_night_relit");State="hold";At=now.AddSeconds(8);return;}
      if(State=="hold")Done=true;
     }
     catch(ResetException){throw;}
     catch(Exception ex){Fail(State+" "+ex.GetType().Name+" "+ex.Message);if(!GameStates.IsLiveState)GameStates.TransitionToLiveMode();Done=true;}
    }
   }
   public sealed class Massage
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Partner,Massagee;private Lot Home,Community;private SimDescription LeaderD,PartnerD;
    private MassageTable Table,HomeTable,CommunityTable;private readonly List<string> Results=new List<string>();
    private int OwnedStart=-1,Index=-1;private DateTime At,Deadline;private bool Failed,Waiting,SawSwim,Started;private MassageSession S;private long FundsBefore;private float SocialBefore;private string Label;
    public Massage(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="massage="+why+"; ";Log("MASSAGE_BENCH_FAIL; "+why);return true;}
    private long Funds(){return Leader==null||Leader.Household==null?0:Leader.Household.FamilyFunds;}
    private MassageTable Place(Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xB907F9DFD41E37AEUL,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("MASSAGE_BENCH_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null){Log("MASSAGE_BENCH_OBJECT_FAIL; "+what);return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("MASSAGE_BENCH_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();MassageTable t=o as MassageTable;Log("MASSAGE_BENCH_PLACED; where="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; position="+o.Position+"; lot="+(o.LotCurrent==null?0:o.LotCurrent.LotId));return t;
    }
    internal static void Move(Sim s,Vector3 at){Vector3 to,fw;try{s.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}if(World.FindGoodLocation(s.ObjectId,new World.FindGoodLocationParams(at),out to,out fw))s.SetPosition(to);else s.SetPosition(at);}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     Partner=F.PartnerOf(Leader);if(Partner==null)return Fail("no partner Sim (active="+Leader.FullName+"; chef="+(F.Chef==null?"null":F.Chef.FullName+"/"+F.Chef.HasBeenDestroyed)+"; waiter="+(F.Waiter==null?"null":F.Waiter.FullName+"/"+F.Waiter.HasBeenDestroyed)+")");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);Rested(Partner);F.RetireKitchen("massage");
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     HomeTable=Place(c-fw*2.5f,fw,"home");if(HomeTable==null)return Fail("home table not placed");
     if(Partner.LotCurrent!=Home)Move(Partner,c+rt*2f);if(Leader.LotCurrent!=Home)Move(Leader,c-rt*2f);
     try{if(Leader.Household.FamilyFunds<5000)Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     LeaderD=Leader.SimDescription;PartnerD=Partner.SimDescription;     MassageService.Learn(Leader,MassageKind.HotStone);MassageService.Learn(Partner,MassageKind.HotStone);
     Log("MASSAGE_BENCH_SIMS; leader="+Leader.FullName+"; female="+Leader.SimDescription.IsFemale+"; partner="+Partner.FullName+"; female="+Partner.SimDescription.IsFemale);
     At=DateTime.UtcNow.AddSeconds(4);return true;
    }
    private bool Click(MassageMode mode,MassageKind kind,Sim other,string label)
    {
     ulong id=other==null?0:other.SimDescription.SimDescriptionId;
     return F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),label,delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==mode&&m.Kind==kind&&m.OtherId==id;});
    }
    private BusinessData CommunityBiz;
    private void Next(string result){if(Label=="npc_purchase"&&CommunityBiz!=null){string jobs="";foreach(StaffData e in CommunityBiz.Employees)if(!e.Quit)jobs+=e.Job+",";Log("MASSAGE_BENCH_COMMUNITY_STAFF; jobs="+jobs+"; npcMasseuse="+(CommunityTable!=null&&CommunityTable.NpcMasseuseId!=0));if(CommunityTable!=null)F.AimAt(CommunityTable,"massage_npc_business");}Results.Add(Label+"="+result);Log("MASSAGE_BENCH_RESULT; "+Label+"="+result);Waiting=false;S=null;At=DateTime.UtcNow.AddSeconds(6);}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(Waiting)return Watch(now);
     Index++;Table=HomeTable;SawSwim=Started=false;S=null;
     // A Sim reset (e.g. a script error) replaces the Sim object: always use the live one.
     if(LeaderD!=null)Leader=LeaderD.CreatedSim;if(PartnerD!=null)Partner=PartnerD.CreatedSim;
     if(Leader==null||Partner==null||Leader.HasBeenDestroyed||Partner.HasBeenDestroyed||Partner.Motives==null){Label="step"+Index;if(Index>3)return true;Next("sim_missing");return false;}
     if(Index==0){Label="give_hotstone";Massagee=Partner;Rested(Partner);SocialBefore=Partner.Motives.GetValue(CommodityKind.Social);if(!Click(MassageMode.Give,MassageKind.HotStone,Partner,"dar_piedras_calientes")){Next("not_offered");return false;}}
     else if(Index==1){Label="ask_hotstone";Massagee=Leader;Rested(Leader);SocialBefore=Leader.Motives.GetValue(CommodityKind.Social);if(!Click(MassageMode.Ask,MassageKind.HotStone,Partner,"pedir_piedras_calientes")){Next("not_offered");return false;}}
     else if(Index==2){
      Label="npc_purchase";Lot best=null;float bestD=float.MaxValue;Vector3 origin=Home.GetCenterPosition();
      foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||Registry.At(l)!=null)continue;float d=(l.GetCenterPosition()-origin).Length();if(d<bestD){bestD=d;best=l;}}
      if(best==null){Next("no_community_lot");return false;}
      Community=best;Vector3 c,fw,rt;float hf,hr;Service.Frame(Community,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
      CommunityTable=Place(c,fw,"community");if(CommunityTable==null){Next("not_placed");return false;}
      // 0.39.2: an unowned BUSINESS lot (register on a counter) must still get the NPC masseuse, plus a cashier and a cleaner.
      CommunityBiz=ClothingCommunity.EnsureRetail(Community);GameObject counter=null;
      try{counter=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x12844A795B5E3D92,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception){}
      if(counter!=null){F.Owned.Add(counter);counter.SetForward(fw);if(GlobalFunctions.PlaceAtGoodLocation(counter,new World.FindGoodLocationParams(c-rt*3f),false)){counter.SetForward(fw);counter.AddToWorld();
       GameObject reg=null;try{reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception){}
       if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();
        // The counter's top surface slot (where Buy mode drops a register) first: on a deco slot no cashier can reach it.
        Sims3.Gameplay.Objects.Counters.Counter top=counter as Sims3.Gameplay.Objects.Counters.Counter;List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(counter.GetContainmentSlots());
        foreach(Slot sl in order){if(sl==Slot.None||counter.GetContainedObject(sl)!=null)continue;try{if(reg.ParentToSlot(counter,sl)&&reg.Parent==counter)break;}catch(ResetException){throw;}catch(Exception){}}}
       Log("MASSAGE_BENCH_COMMUNITY_BUSINESS; business="+(CommunityBiz!=null)+"; register="+(reg!=null&&reg.Parent==counter));}}
      Move(Leader,c+fw*2.5f);Rested(Leader);F.AimAt(CommunityTable,"massage_npc");Log("MASSAGE_BENCH_COMMUNITY; lot="+Community.LotId+"; name="+Community.Name);
      Table=CommunityTable;Massagee=Leader;Waiting=true;Deadline=now.AddMinutes(4);return false;
     }
     else if(Index==3){Label="give_swedish";Move(Leader,Home.GetCenterPosition());Massagee=Partner;Rested(Partner);Rested(Leader);SocialBefore=Partner.Motives.GetValue(CommodityKind.Social);if(!Click(MassageMode.Give,MassageKind.Swedish,Partner,"dar_sueco")){Next("not_offered");return false;}}
     else return true;
     F.AimAt(Table,"massage_"+Label);Waiting=true;FundsBefore=Funds();Deadline=now.AddMinutes(10);return false;
    }
    private bool Watch(DateTime now)
    {
     if(Label=="npc_purchase"&&S==null&&!Started){
      Sim npc=CommunityTable.Attendant;
      if(npc==null){if(now>Deadline){Next("no_npc_masseuse");return false;}return false;}
      Log("MASSAGE_BENCH_NPC; sim="+npc.FullName+"; outfit="+npc.CurrentOutfitCategory+"; npcHousehold="+(npc.Household==Household.NpcHousehold)+"; ageYA="+npc.SimDescription.YoungAdult);
      Results.Add("npc_outfit="+npc.CurrentOutfitCategory);
      Started=true;FundsBefore=Funds();SocialBefore=Leader.Motives.GetValue(CommodityKind.Social);
      if(!Click(MassageMode.Purchase,MassageKind.Swedish,null,"comprar_sueco")){Next("purchase_not_offered");return false;}
      Deadline=now.AddMinutes(10);return false;
     }
     if(S==null){S=Table.Session;if(S!=null)Log("MASSAGE_BENCH_SESSION; "+Label+"; mode="+S.Mode+"; kind="+S.Kind+"; massagee="+S.Massagee.FullName+"; masseuse="+S.Masseuse.FullName);}
     if(Massagee.CurrentOutfitCategory==OutfitCategories.Swimwear)SawSwim=true;
     if(S!=null&&S.Done){
      long charged=FundsBefore-Funds();float social=Massagee.Motives.GetValue(CommodityKind.Social)-SocialBefore;
      Next((S.Success?"done":"failed")+"(started="+S.Started+"; swim="+SawSwim+"; outfitAfter="+Massagee.CurrentOutfitCategory+"; charged="+charged+"; social=+"+Math.Round(social,1)+")");return false;
     }
     if(S!=null&&!S.Done&&Table.Session!=S){Next("released(started="+S.Started+"; massagee="+(Massagee.CurrentInteraction==null?"none":Massagee.CurrentInteraction.GetType().Name)+")");return false;}
     if(now>Deadline){Next("timeout(session="+(S!=null)+"; started="+(S!=null&&S.Started)+"; current="+(Massagee.CurrentInteraction==null?"none":Massagee.CurrentInteraction.GetType().Name)+")");return false;}
     return false;
    }
    public void Report()
    {
     bool ok=!Failed&&Results.Count>=5;
     foreach(string s in Results){if(s.StartsWith("npc_outfit=")){if(s!="npc_outfit=Career")ok=false;continue;}if(s.IndexOf("=done(")<0||s.IndexOf("swim=True")<0)ok=false;}
     foreach(string s in Results)if(s.StartsWith("npc_purchase=")&&s.IndexOf("charged=100)")<0&&s.IndexOf("charged=100;")<0)ok=false;
     string text=string.Join("; ",Results.ToArray());Log("MASSAGE_BENCH_REPORT; ok="+ok+"; "+text);
     if(!Failed){R.Ok=ok;R.Detail+="massage: "+text+"; ";}
     try{if(Leader!=null&&Home!=null&&Leader.LotCurrent!=Home)Move(Leader,Home.GetCenterPosition());}catch(ResetException){throw;}catch(Exception){}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("MASSAGE_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ 0.38.3 massage business (Massage Business Mod)
   // ------------------------------------------------------------ 0.40.12: the salon chair at rest, then the whole service seen from the foot pump.
   public void SalonPumpScenario(ScenarioResult r)
   {
    SalonChair chair=null;bool still=false;
    Do("pump_make",delegate{
     chair=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x995D9FDEBD1690B5UL,0x319E4F1D,0))as SalonChair;if(chair==null){Log("PUMP_MAKE_FAIL");r.Ok=false;r.Detail+="make chair=False; ";return;}Owned.Add(chair);
     chair.SetForward(Stove.ForwardVector);bool placed=GlobalFunctions.PlaceAtGoodLocation(chair,new World.FindGoodLocationParams(Stove.Position+Stove.ForwardVector*5f),false);chair.AddToWorld();Log("PUMP_CHAIR; placed="+placed+"; position="+chair.Position+"; forward="+chair.ForwardVector);
     foreach(Sim s in new Sim[]{Chef,Waiter,Kid})if(s!=null)s.SetPosition(Stove.Position-Stove.ForwardVector*4f);Look(chair.Position,-chair.ForwardVector*.87f-Right(chair)*.5f,.4f,2.8f);Log("CAMERA_SHOT; key=chair_rest");});
    Wait("pump_rest",4);
    foreach(string who in new string[]{"adult","child"})foreach(string each in new string[]{"Good","Bad"}){string role=who,end=each;
     Step(r,"pump_"+role+"_"+end,120,delegate(out Sim a,out GameObject t){a=role=="adult"?Waiter:Kid;t=Stove;},delegate(Sim a){
      Vector3 fw=chair.ForwardVector;Aside(a);Chef.InteractionQueue.CancelAllInteractions();for(int n=0;n<40&&Chef.CurrentInteraction!=null;n++)Hold(a,.5f);Chef.ClearExitReasons();if(!still){still=true;Chef.Autonomy.IncrementAutonomyDisabled();}a.SetPosition(chair.GetSlotPosition(Slot.RoutingSlot_0));a.SetForward(-fw);Chef.SetPosition(chair.GetSlotPosition(Slot.RoutingSlot_1));Chef.SetForward(fw);Hold(a,.6f);
      Look(chair.Position-fw*.2f,-fw*(end=="Good"?.5f:.1f)-Right(chair)*(end=="Good"?.87f:1f),.45f,4.4f);bool ok=true;
      using(SalonAnimation scene=new SalonAnimation(a,Chef,chair)){scene.Initialize(a.CurrentInteraction as InteractionInstance);foreach(string phase in new string[]{"Start1","Start2","Loop",end}){Mark(a,"pump "+role+" "+end+" "+phase);if(!scene.Phase(phase)){ok=false;break;}}Mark(a,"pump_end ok="+ok);if(ok)scene.Stop();}
      Hold(a,.6f);return ok;});}
    Do("pump_away",delegate{if(still)Chef.Autonomy.DecrementAutonomyDisabled();if(chair!=null&&!chair.HasBeenDestroyed){Owned.Remove(chair);chair.Destroy();}});
   }
   // ------------------------------------------------------------ 0.40.13: converted particle effects on the objects that carry their original points.
   public void EffectsScenario(ScenarioResult r)
   {
    Do("fx_stage",delegate{r.Ok=true;foreach(Sim s in new Sim[]{Chef,Kid})if(s!=null)s.SetPosition(Stove.Position-Stove.ForwardVector*4f);Waiter.SetPosition(Stove.Position-Stove.ForwardVector*5f);});
    // Every object that carries an original effect point, with the effects that leave from it.
    string[] objects={"OFB_WorkbenchHydroBody:slot_robotroverhydro_shooter_fx:hydrowater,hydrowater1,hydrowatermalfunction;slot_robotroverhydro_lmalfunction_fx:electronic_breakleft;slot_robotroverhydro_rmalfunction_fx:electronic_breakright",
     "OFB_WorkbenchCleanBody:slot_robotroverclean_clean_fx:robosuction,roboclean,robosniff,robospew;slot_robotroverclean_fmalfunction_fx:electronic_breakrev;slot_robotroverclean_rmalfunction_fx:electronic_break",
     "OFB_WorkbenchSentryBody:slot_robothoversentry_sirenlight_fx:fxrobotredsiren;slot_robothoversentry_lmalfunction_fx:electronic_breakleft;slot_robothoversentry_rmalfunction_fx:electronic_breakright",
     "OFB_WorkbenchMunchieBody:slot_robothovermunchie_malfunction_fx:electronic_break","OFB_CraftFireTruck:slot_toyfiretruck_lights_fx:firetrucksirenall",
     "OFB_CraftToyRobot:slot_robottoy_body_fx:toyrobotheart;slot_robottoy_head_fx:toyrobotbulb,toyroboteyes,toyrobotevilfx","OFB_CraftSnapdragon:slot_plant_smell_fx:pollenmeta,pollenmetabad",
     "OFB_CraftSprinkler:slot_waterwiggler_head_fx:wigglerhead;slot_waterwiggler_splash_fx:wigglerheadsplash","OFB_WorkbenchKiteFlyerEvil:slot_kiteflyer_lightning_fx:lightningfx,lightningkite,kite2ash",
     "OFB_CraftBrick::brickdone,wooddone,plasticdone,flowersdone,metaldone"};
    foreach(string row in objects){string[] part=row.Split(new char[]{':'},2);string factory=part[0];GameObject thing=null;
     Do("fxo_make "+factory,delegate{thing=GlobalFunctions.CreateObjectOutOfWorld(factory,ProductVersion.BaseGame)as GameObject;if(thing==null){Log("FXO_MAKE_FAIL; "+factory);r.Ok=false;r.Detail+=factory+"=False; ";return;}Owned.Add(thing);
      Vector3 at=Stove.Position+Stove.ForwardVector*5f;thing.SetPosition(at);thing.SetForward(Stove.ForwardVector);thing.AddToWorld();thing.SetPosition(at);thing.SetHiddenFlags(HiddenFlags.Nothing);bool large=factory.EndsWith("Body")||factory.EndsWith("Snapdragon");Look(at,Stove.ForwardVector*.8f+Right(Stove)*.6f,large?.1f:-.25f,large?2.6f:factory.EndsWith("Evil")||factory.EndsWith("Brick")?2.4f:1.5f);});
     Wait("fxo_settle",1.5f);
     foreach(string group in part[1].Split(';')){string point=group.Split(':')[0];foreach(string each in group.Split(':')[1].Split(',')){string name="c_ep3_"+each;SceneEffects set=null;
      Do("fx_"+name,delegate{if(thing==null)return;set=new SceneEffects();bool ok=point==""?set.Place(name,thing.Position,thing.ForwardVector):set.Attach(name,thing,SceneEffects.Point(point));Log("FX_SHOW; "+name+"; ok="+ok);r.Ok&=ok;if(!ok)r.Detail+=name+"=False; ";});
      Wait("fx_show_"+name,name.StartsWith("pollen")?12:2.6);Do("fx_end_"+name,delegate{if(set!=null)set.Dispose();});Wait("fx_fade_"+name,1.1);}}
     Do("fxo_away "+factory,delegate{if(thing!=null){Owned.Remove(thing);if(!thing.HasBeenDestroyed)thing.Destroy();}});}
   }
   // 0.40.13: the scenes that start effects from their clips, with the real drivers of the mod.
   private bool Phases(Sim a,string graph,string roles,SceneEffects.Role role,Dictionary<string,GameObject> actors,params string[] states)
   {
    StateMachineClient d=null;SceneEffects fx=new SceneEffects();
    try{d=StateMachineClient.Acquire(a,graph);if(d==null)return false;d.UseActorBridgeOrigins=false;foreach(KeyValuePair<string,GameObject> pair in actors)d.SetActor(pair.Key,pair.Value);fx.Bind(d,roles,role);d.EnterState("x","Enter");if(actors.ContainsKey("y"))d.EnterState("y","Enter");
     foreach(string state in states){Log("FX_SHOW; "+graph+"/"+state+"; ok=True");d.RequestState(true,"x",state);d.FlushEventQueue();}return true;
    }finally{fx.Dispose();if(d!=null){d.Reset();d.Dispose();}}
   }
   public void EffectScenesScenario(ScenarioResult r)
   {
    foreach(string who in new string[]{"Adult","Child"})foreach(string end in new string[]{"Accept","Reject"}){string label="ElanvrOFB0340Manipulate"+end+who;bool child=who=="Child";
     Step(r,"sell_"+who+end,60,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;},delegate(Sim a){
      Sim y=child?Kid:Waiter;Pair(a,y);Hold(a,.4f);Look((a.Position+y.Position)*.5f,Stove.ForwardVector*.6f+Right(Stove),child?.95f:1.15f,3f);
      Dictionary<string,GameObject> actors=new Dictionary<string,GameObject>();actors.Add("x",a);actors.Add("y",y);
      return Phases(a,label,"x,y",delegate(string n){return n=="x"?a:y;},actors,"Start");});}
    Step(r,"servo_on",60,delegate(out Sim a,out GameObject t){a=Waiter;t=Stove;},delegate(Sim a){
     Pair(a,Chef);Hold(a,.4f);Look(a.Position,a.ForwardVector*.5f+Right(a),.95f,3.4f);Dictionary<string,GameObject> actors=new Dictionary<string,GameObject>();actors.Add("x",a);
     return Phases(a,"ElanvrOFB0350Servo","x",delegate(string n){return a;},actors,"Start","PowerOn");});
    Step(r,"twirl",120,delegate(out Sim a,out GameObject t){a=Kid;t=Stove;},delegate(Sim a){
     GameObject twirl=GlobalFunctions.CreateObjectOutOfWorld("OFB_CraftTwirl",ProductVersion.BaseGame)as GameObject;if(twirl==null)return false;Owned.Add(twirl);
     Vector3 at=Stove.Position+Stove.ForwardVector*5f;twirl.SetPosition(at);twirl.AddToWorld();twirl.SetPosition(at);a.SetPosition(twirl.GetSlotPosition(Slot.RoutingSlot_0));a.SetForward(twirl.GetForwardOfSlot(Slot.RoutingSlot_0));Look(at,Stove.ForwardVector*.6f+Right(Stove),.6f,3.2f);
     Dictionary<string,GameObject> actors=new Dictionary<string,GameObject>();actors.Add("x",a);actors.Add("product",twirl);
     bool ok=Phases(a,"ElanvrOFB0350Twirl_c0","x",delegate(string n){return a;},actors,"Start","Mount","Slow","Stop","Fail","VomitStart","VomitLoop","VomitStop");Owned.Remove(twirl);twirl.Destroy();return ok;});
    foreach(string each in new string[]{"CraftSprinkler","CraftFireTruck","CraftToyRobot","CraftToyRobotBad","CraftKiteEvil"}){string name=each;bool child=name=="CraftSprinkler"||name=="CraftFireTruck";
     Step(r,"toy_"+name,120,delegate(out Sim a,out GameObject t){a=child?Kid:Chef;t=Stove;},delegate(Sim a){
      WorkbenchArtifact toy=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+name.Replace("RobotBad","Robot"),ProductVersion.BaseGame)as WorkbenchArtifact;if(toy==null)return false;Owned.Add(toy);toy.Defective=name.EndsWith("Evil")||name.EndsWith("Bad");
      Vector3 at=Stove.Position+Stove.ForwardVector*5f;toy.SetPosition(at);toy.AddToWorld();toy.SetPosition(at);Aside(a);Look(at,Stove.ForwardVector*.6f+Right(Stove),name=="CraftKiteEvil"?6f:.4f,name=="CraftKiteEvil"?16f:2.6f);toy.User=a;bool ok=false;
      using(WorkbenchOriginalToyScene scene=new WorkbenchOriginalToyScene(a,toy,a.CurrentInteraction)){
       if(scene.Route()&&scene.Start(false)){ok=true;foreach(string state in (name=="CraftKiteEvil"?"Start,Play1,Strike":name=="CraftToyRobotBad"?"Start,Bad":"Start,Play1,Play2,Stop").Split(',')){Log("FX_SHOW; "+name+"/"+state+"; ok=True");if(!scene.Phase(state)){ok=false;Log("FX_TOY_FAIL; "+name+"; "+state);break;}}scene.Finish();}else Log("FX_TOY_FAIL; "+name+"; start");}
      toy.User=null;Owned.Remove(toy);toy.Destroy();return ok;});}
    foreach(string each in new string[]{"CraftHydroBot","CraftCleanBot","CraftSentryBot","CraftMunchieBot"}){string name=each;
     Step(r,"robot_"+name,150,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;},delegate(Sim a){
      WorkbenchRobotDock dock=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+name,ProductVersion.BaseGame)as WorkbenchRobotDock;if(dock==null)return false;Owned.Add(dock);Aside(a);a.SetPosition(Stove.Position-Stove.ForwardVector*4f);
      Vector3 at=Stove.Position+Stove.ForwardVector*5f;dock.SetPosition(at);dock.SetForward(Stove.ForwardVector);dock.AddToWorld();dock.SetPosition(at);Look(at+Stove.ForwardVector*.5f,Stove.ForwardVector*.6f+Right(Stove),.45f,2.8f);bool ok=WorkbenchRobots.EnsureBody(dock);Hold(a,2f);dock.RobotBusy=true;
      ok&=WorkbenchRobots.Reframe(dock,"PowerOn",Slot.ContainmentSlot_0,false)&&WorkbenchRobots.Reframe(dock,"Undock",Slot.RoutingSlot_0,false)&&WorkbenchRobots.Reframe(dock,"On",Slot.RoutingSlot_0,true);dock.Powered=true;
      bool rover=dock.RecipeId<=15;Log("FX_SHOW; "+name+"/Work; ok="+ok);if(rover)ok&=WorkbenchRobots.Phase(dock,"Work",true);else if(dock.RecipeId==16){WorkbenchRobots.Siren(dock,true);ok&=WorkbenchRobots.Phase(dock,"LoopIdle",false);Hold(a,4f);WorkbenchRobots.Siren(dock,false);}
      dock.Defective=true;Log("FX_SHOW; "+name+"/Broken; ok="+ok);ok&=WorkbenchRobots.Phase(dock,rover?"WorkBad":"LoopWalkBad",rover);Hold(a,5f);dock.Defective=false;dock.Powered=false;dock.RobotBusy=false;Owned.Remove(dock);dock.Destroy();return ok;});}
   }
   // ------------------------------------------------------------ 0.40.11: the food basket at the freezers and produce stands, with an empty hand and with the shopping bag.
   public void FoodBasketScenario(ScenarioResult r)
   {
    ulong[] objds={0x2B7456FF2CF04CDFUL,0x592B3C14A105E40DUL,0xD5776B613C30B617UL,0x13993FB9F77B9468UL,0xEF019F9ABC8ECB7CUL};string[] names={"FoodShrine","FoodTemple","GazeEase","VeggiStuf","PoleAir"};
    for(int i=0;i<objds.Length;i++){ulong objd=objds[i];string name=names[i];Sims3.Gameplay.Objects.ElanvrBusiness.ShopDisplay shelf=null;GameObject good=null;
     Do("basket_make "+name,delegate{
      shelf=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(objd,0x319E4F1D,0))as Sims3.Gameplay.Objects.ElanvrBusiness.ShopDisplay;good=GlobalFunctions.CreateObjectOutOfWorld("TeddyBear")as GameObject;
      if(shelf==null||good==null){Log("BASKET_MAKE_FAIL; "+name);r.Ok=false;r.Detail+="make "+name+"=False; ";return;}Owned.Add(shelf);Owned.Add(good);
      shelf.SetForward(Stove.ForwardVector);bool placed=GlobalFunctions.PlaceAtGoodLocation(shelf,new World.FindGoodLocationParams(Stove.Position+Stove.ForwardVector*5f),false);shelf.AddToWorld();good.AddToWorld();
      foreach(Slot s in shelf.GetContainmentSlots())if(good.ParentToSlot(shelf,s))break;Log("BASKET_DISPLAY; "+name+"; placed="+placed+"; kind="+FixtureMotion.Kind(shelf)+"; parented="+(good.Parent==shelf));});
     Wait("basket_settle",2);
     foreach(string who in new string[]{"adult","child"})foreach(int each in new int[]{0,1,2}){string role=who;bool bagged=each==1,bin=each==2;if(each>0&&name!="FoodShrine"&&name!="VeggiStuf")continue;
      Step(r,"basket_"+name+"_"+role+(bagged?"_bag":bin?"_bin":""),75,delegate(out Sim a,out GameObject t){a=role=="adult"?Waiter:Kid;t=Stove;},delegate(Sim a){
       Aside(a);a.SetPosition(shelf.GetSlotPosition(Slot.RoutingSlot_0)+shelf.ForwardVector*.6f);Look(shelf.GetSlotPosition(Slot.RoutingSlot_0),shelf.ForwardVector*.5f+Right(shelf),role=="adult"?.95f:.75f,3.6f);
       bool ok0=true;VisitData visit=new VisitData{SimId=a.SimDescription.SimDescriptionId};
       if(bagged){visit.BasketItems.Add(new BasketItem{Price=100,Stock=new StockData{Parent=shelf,Name="bench"}});CustomerBasket.EnsureCarry(visit);Hold(a,1f);ok0=((CustomerBag)visit.ShoppingBag).BagGrade==CustomerBasket.Basket;Log("BASKET_BAG; basket="+ok0+"; held="+(visit.ShoppingBag!=null&&a.GetObjectInRightHand()==visit.ShoppingBag));}
       Mark(a,"pick_begin "+name+" "+role);bool ok=FixtureMotion.Pick(a.CurrentInteraction,visit,bin?shelf:good);object left=a.GetObjectInRightHand();Mark(a,"pick_end "+name+" "+role+" ok="+ok+" hand="+(left==null?"empty":left.GetType().Name));
       ok&=left==null&&good.Parent==shelf&&shelf.AnimationUser==0;
       if(bagged){CustomerBasket.EnsureCarry(visit);Hold(a,1f);bool back=visit.ShoppingBag!=null&&a.GetObjectInRightHand()==visit.ShoppingBag;Mark(a,"bag_back="+back);ok&=back&&ok0;CustomerBasket.RemoveCarry(visit);}
       Hold(a,.6f);return ok;});}
     Do("basket_away "+name,delegate{foreach(GameObject o in new GameObject[]{good,shelf})if(o!=null){Owned.Remove(o);if(!o.HasBeenDestroyed)o.Destroy();}});
    }
   }
   // ------------------------------------------------------------ 0.40.14: produce stands of an unowned community lot fill themselves; the active Sim buys twice and keeps the basket until paying.
   public void PublicProduceScenario(ScenarioResult r)
   {PublicProduce s=new PublicProduce(this,r);Add("public_produce_build",delegate{return s.Build();});Add("public_produce_run",delegate{return s.Tick();});}
   public sealed class PublicProduce
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Lot;private Vector3 C,Fw,Rt;private readonly List<ShopDisplay> Bins=new List<ShopDisplay>(),Cold=new List<ShopDisplay>();private ShopDisplay Mine,MineBin;private GameObject Hand,HandBin;
    private bool Failed,Placed;private string State="fill";private DateTime Deadline;private int Full;private bool Served;private string Seen="";private BusinessData Biz;private DateTime NextLog;
    public PublicProduce(Fixture f,ScenarioResult r){F=f;R=r;R.Ok=true;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+=why+"; ";Log("PUBPROD_FAIL; "+why);return true;}
    private GameObject Place(ulong key,Vector3 at,Vector3 fw,string what)
    {GameObject o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(key,0x319E4F1D,0))as GameObject;if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);bool ok=GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false);o.SetForward(fw);o.AddToWorld();Log("PUBPROD_OBJECT; what="+what+"; placed="+ok+"; onLot="+(o.LotCurrent==Lot));return ok?o:null;}
    private int Units(ShopDisplay b){int n=0;foreach(StockData s in ShopFixtures.Bulk(b))if(s.Available)n++;return n;}
    private string Kinds(ShopDisplay b){List<string> k=new List<string>();foreach(StockData s in ShopFixtures.Bulk(b))if(s.Available&&!k.Contains(s.Name))k.Add(s.Name);return string.Join(",",k.ToArray());}
    private int Offers(ShopDisplay b){return ShopStorage.Products(b).Count;}
    public bool Build()
    {
     if(Placed)return true;Leader=Sim.ActiveActor;Vector3 origin=Leader.Position;float bs=float.MaxValue;
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||!ClothingCommunity.Unowned(l)||Registry.At(l)!=null)continue;Vector3 c,f,t;float hf,hr;Service.Frame(l,out c,out f,out t,out hf,out hr);float score=(c-origin).Length()+(hf>=8f&&hr>=8f?0:10000);if(score<bs){bs=score;Lot=l;}}
     if(Lot==null)return Fail("no unowned community lot");float HF,HR;Service.Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
     Vector3 pos,fw;World.FindGoodLocationParams p=new World.FindGoodLocationParams(C+Fw*3f);if(!GlobalFunctions.FindGoodLocation(Leader,p,out pos,out fw))pos=C+Fw*3f;Leader.SetPosition(pos);
     GameObject counter=Place(0x12844A795B5E3D92,C+Fw*4f+Rt*3.5f,Fw,"counter");GameObject reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as GameObject;if(counter==null||reg==null)return Fail("counter or register");
     F.Owned.Add(reg);reg.AddToWorld();List<Slot> order=new List<Slot>();order.Add(((Sims3.Gameplay.Objects.Counters.Counter)counter).MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(counter.GetContainmentSlots());
     foreach(Slot s in order)if(s!=Slot.None&&counter.GetContainedObject(s)==null&&reg.ParentToSlot(counter,s))break;if(reg.Parent!=counter)return Fail("register not on the counter");
     ulong[] keys={0xD5776B613C30B617UL,0xD5776B613C30B617UL,0x13993FB9F77B9468UL,0x13993FB9F77B9468UL};for(int i=0;i<4;i++){ShopDisplay b=Place(keys[i],C+Rt*((i%2)*2.6f-1.3f)+Fw*(i<2?-1.6f:1f),Fw,"bin"+i)as ShopDisplay;if(b!=null)Bins.Add(b);}
     if(Bins.Count<3)return Fail("bins="+Bins.Count);
     ulong[] cold={0x2B7456FF2CF04CDFUL,0x592B3C14A105E40DUL,0xEF019F9ABC8ECB7CUL,0x2B7456FF2CF04CDFUL};for(int i=0;i<4;i++){ShopDisplay b=Place(cold[i],C-Fw*5f+Rt*(i*2.2f-3.6f),Fw,"cold"+i)as ShopDisplay;if(b==null)return Fail("cold"+i);if(i==3)Mine=b;else Cold.Add(b);}
     MineBin=Place(0x13993FB9F77B9468UL,C-Fw*2.2f+Rt*4.5f,Fw,"mineBin")as ShopDisplay;
     foreach(ShopDisplay own in new ShopDisplay[]{Mine,MineBin}){if(own==null)return Fail("own display");IngredientData lettuce=null;foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key=="Lettuce")lettuce=d;Ingredient mine=Ingredient.Create(lettuce);foreach(Slot s in own.GetContainmentSlots())if(own.GetContainedObject(s)==null&&mine.ParentToSlot(own,s))break;mine.AddToWorld();if(own==Mine)Hand=mine;else HandBin=mine;Log("PUBPROD_HAND; on="+(mine.Parent==own));}
     Placed=true;Deadline=DateTime.UtcNow.AddSeconds(90);return false;
    }
    private void Look(Vector3 at,Vector3 side,float height,float distance){CameraController.SetPositionAndTarget(at+side*distance+new Vector3(0,height+distance*.55f,0),at+new Vector3(0,height,0));}
    // "Comprar" from the menu, then two units of the first product and one of the second in the window.
    private int Asked;private void Buy(ShopDisplay bin){Leader.InteractionQueue.CancelAllInteractions();int row=0;Asked=3;sShop=delegate(object item){row++;return row==1?2:row==2?1:0;};string menu="";foreach(InteractionObjectPair p in bin.Interactions)menu+=p.InteractionDefinition.GetType().DeclaringType.Name+",";
     if(!F.ClickRow(Leader,bin,typeof(StorageControl.Definition),"comprar",delegate(InteractionDefinition d){return ((StorageControl.Definition)d).Action==StorageControl.Command.Buy;}))Fail("Comprar not offered");
     bool see=F.ClickRow(Leader,bin,typeof(StorageControl.Definition),"ver_contenido_ajeno",delegate(InteractionDefinition d){return ((StorageControl.Definition)d).Action==StorageControl.Command.Open;});if(see)Fail("Ver contenido offered to a customer");Log("PUBPROD_BUY; bin="+bin.ObjectId+"; menu="+menu);}
    private string Inside(ShopDisplay d){string t="";List<GameObject> all=ShopStorage.Items(d);all.AddRange(d.GetContainedObjectList<GameObject>(d.GetContainmentSlots()));foreach(GameObject o in all){StockData k=Registry.StockFor(o);t+=(k==null?o.GetLocalizedName():k.Name+(k.TownStock?"*":"")+(k.SoldOut?"(sold)":" "+k.Price))+",";}return t;}
    private int Count(ShopDisplay d){int n=ShopStorage.Items(d).Count;foreach(Slot s in d.GetContainmentSlots())if(d.GetContainedObject(s)!=null)n++;return n;}
    private bool Alone(string when){bool ok=Count(Mine)==1&&Mine.GetContainedObjectList<GameObject>(Mine.GetContainmentSlots())[0]==Hand&&Count(MineBin)==1&&ShopFixtures.Bulk(MineBin).Count==0;Log("PUBPROD_ALONE; "+when+"; ok="+ok+"; fridge="+Inside(Mine)+"; bin="+Inside(MineBin));if(!ok)Fail("hand-placed not alone "+when);return ok;}
    private int FullCold(){int n=0;foreach(ShopDisplay d in Cold)if(Units(d)>=(d==Cold[2]?6:8)&&d.Pile!=null&&Offers(d)>=(d==Cold[2]?3:4))n++;return n;}
    private CustomerBag Held(){return Leader.GetObjectInRightHand()as CustomerBag;}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now>Deadline)return Fail("timeout in "+State+" cold="+FullCold()+" action="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));
     Biz=Registry.At(Lot);VisitData visit=Biz==null?null:Market.Visit(Leader,Biz);
     if(now>NextLog){NextLog=now.AddSeconds(3);string u="";foreach(ShopDisplay b in Bins)u+=Units(b)+",";CustomerBag h=Held();Log("PUBPROD_STATE; "+State+"; units="+u+"; held="+(h==null?"none":h.BagGrade.ToString())+"; basket="+(visit==null?-1:visit.BasketCount)+"; phase="+(visit==null?"none":visit.Phase.ToString())+"; action="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));}
     switch(State){
      case "fill":{int full=0;foreach(ShopDisplay b in Bins)if(Units(b)>=15&&b.Pile!=null)full++;if(full<Bins.Count||FullCold()<Cold.Count)return false;foreach(ShopDisplay d in Cold)Log("PUBPROD_COLD; look="+d.ProduceLook+"; offers="+Offers(d)+"; "+Inside(d));if(!Alone("filled"))return true;
       List<string> looks=new List<string>();foreach(ShopDisplay b in Bins){Log("PUBPROD_BIN; units="+Units(b)+"; look="+b.ProduceLook+"; kinds="+Kinds(b)+"; offers="+Offers(b));if(!looks.Contains(b.ProduceLook))looks.Add(b.ProduceLook);if(Offers(b)<2)R.Ok=false;}
       R.Detail+="looks="+looks.Count+"; ";if(looks.Count<3)R.Ok=false;Full=Units(Bins[0]);Leader.Household.ModifyFamilyFunds(2000);Look(C,Fw*.8f+Rt*.4f,.6f,6f);State="photo";Deadline=now.AddSeconds(30);return false;}
      case "photo":if(now<Deadline.AddSeconds(-22))return false;Look(Bins[0].GetSlotPosition(Slot.RoutingSlot_0),Fw+Rt*.7f,.8f,3.2f);Buy(Bins[0]);State="first";Deadline=now.AddSeconds(100);return false;
      case "first":if(visit==null||visit.BasketCount<1||Held()==null)return false;if(visit.BasketCount!=Asked)return Fail("basket "+visit.BasketCount+" of "+Asked);R.Detail+="units="+Asked+"; ";Log("PUBPROD_HELD; grade="+Held().BagGrade);if(Held().BagGrade!=CustomerBasket.Basket)return Fail("held grade "+Held().BagGrade);R.Detail+="first=basket; ";State="walk";Deadline=now.AddSeconds(240);return false;
      case "walk":{if(visit!=null&&visit.Phase==VisitPhase.Served)Served=true;CustomerBag h=Held();if(h!=null){Look(Leader.Position,Leader.ForwardVector+new Vector3(-Leader.ForwardVector.z,0,Leader.ForwardVector.x)*.8f,.8f,2.6f);if(h.BagGrade!=CustomerBasket.Basket)return Fail("changed to grade "+h.BagGrade);}
       if(visit!=null&&visit.BasketCount>0)return false;if(h!=null)return false;Log("PUBPROD_PAID; revenue="+Biz.Revenue+"; inventory="+Leader.Inventory.FindAll<Sims3.Gameplay.Objects.FoodObjects.Ingredient>(false).Count);if(!Served||Leader.Inventory.FindAll<Sims3.Gameplay.Objects.FoodObjects.Ingredient>(false).Count<Asked)return Fail("basket gone without paying");R.Detail+="paid; ";State="refill";Deadline=now.AddSeconds(60);return false;}
      case "refill":Look(Bins[0].Position,Fw+Rt*.5f,.6f,3.5f);if(Units(Bins[0])<Full)return false;R.Detail+="refilled="+Units(Bins[0])+"; ";Look(Cold[1].Position,Fw,1f,5f);State="coldphoto";Deadline=now.AddSeconds(36);return false;
      case "coldphoto":{int left=(int)(Deadline-now).TotalSeconds;Look(left>28?Cold[1].Position:left>23?Cold[0].Position:left>18?Cold[1].Position:left>13?Cold[2].Position-Rt*.5f:Mine.Position,Fw+Rt*(left>28?0f:.25f),left<=18&&left>13?.5f:1.1f,left>28?5f:2.7f);if(left>10)return false;
       Served=false;Buy(Cold[0]);Look(Cold[0].Position,Fw+Rt*.6f,1f,3.2f);State="coldwalk";Deadline=now.AddSeconds(260);return false;}
      case "coldwalk":{if(visit!=null&&visit.Phase==VisitPhase.Served)Served=true;CustomerBag h=Held();if(h!=null&&h.BagGrade!=CustomerBasket.Basket)return Fail("cold grade "+h.BagGrade);if(!Served||visit!=null&&visit.BasketCount>0)return false;Log("PUBPROD_COLDPAID; "+Inside(Cold[0]));Look(Cold[0].Position,Fw,1.1f,3f);State="coldrefill";Deadline=now.AddSeconds(90);return false;}
      case "coldrefill":if(Units(Cold[0])<8)return false;R.Detail+="coldrefilled; ";if(!Alone("end"))return true;Log("PUBPROD_COLD; "+Inside(Cold[0]));
       // What Buy/Build mode does when it opens on this lot, and what the next live pass does afterwards.
       ShopFixtures.Furnishing(Lot);foreach(ShopDisplay d in Cold)if(Count(d)>0)return Fail("still "+Count(d)+" in the fridge while furnishing");foreach(ShopDisplay d in Bins)if(ShopFixtures.Bulk(d).Count>0||Count(d)>0||d.Pile!=null)return Fail("bin not free while furnishing");if(!Alone("furnishing"))return true;
       ShopFixtures.Furnishing(null);State="again";Deadline=now.AddSeconds(90);return false;
      case "again":{int full=0;foreach(ShopDisplay b in Bins)if(Units(b)>=15)full++;if(full<Bins.Count||FullCold()<Cold.Count)return false;if(!Alone("again"))return true;Biz=Registry.At(Lot);Market.Unregister(Biz);foreach(ShopDisplay d in Cold)if(Count(d)>0)return Fail("town food left after the lot changes hands");if(Count(Mine)!=1||Count(MineBin)!=1)return Fail("hand-placed lost on unregister");R.Detail+="furnish+handover; ";return true;}
     }return true;
    }
   }
   // ------------------------------------------------------------ 0.40.19: contents, sale records and window rules after saving and loading (two runs: storage_save --keep-fixture, then storage_load on that save).
   public void StorageSaveScenario(ScenarioResult r)
   {
    r.Ok=true;Lot town=null;DateTime limit=DateTime.MinValue;List<ShopDisplay> bins=new List<ShopDisplay>();
    Do("storage_place",delegate{
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l!=null&&!l.IsWorldLot&&l.IsCommunityLot&&ClothingCommunity.Unowned(l)&&Registry.At(l)==null){town=l;break;}}
     Lot home=Sim.ActiveActor.LotHome;foreach(Lot lot in new Lot[]{home,town}){if(lot==null){r.Ok=false;r.Detail+="no lot; ";continue;}Vector3 c,f,t;float hf,hr;Service.Frame(lot,out c,out f,out t,out hf,out hr);
      for(int i=0;i<2;i++){ShopDisplay b=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(i==0?0xD5776B613C30B617UL:0x2B7456FF2CF04CDFUL,0x319E4F1D,0))as ShopDisplay;b.SetForward(f);GlobalFunctions.PlaceAtGoodLocation(b,new World.FindGoodLocationParams(c+t*(i*3f)+f*8f),false);b.AddToWorld();bins.Add(b);
       if(lot==home)foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key=="Apple"||d.Key=="Cheese")for(int n=0;n<3;n++)ShopStorage.Of(b).TryToAdd(Ingredient.Create(d));ShopFixtures.Refresh(b);}}});
    Add("storage_fill",delegate{if(limit==DateTime.MinValue)limit=DateTime.UtcNow.AddSeconds(90);int ready=0;foreach(ShopDisplay b in bins)if(b.Pile!=null&&ShopStorage.Items(b).Count>0)ready++;if(ready<4&&DateTime.UtcNow<limit)return false;Log("STORAGE_SAVE_STATE; "+StorageState());if(ready<4){r.Ok=false;r.Detail+="ready="+ready+"; ";}limit=DateTime.MinValue;return true;});
    Do("storage_save",delegate{Sims3.Gameplay.UI.OptionsModel om=Responder.Instance.OptionsModel as Sims3.Gameplay.UI.OptionsModel;if(om!=null)om.SaveName=SaveName.Substring(0,SaveName.Length-6);bool ok=Responder.Instance.OptionsModel.SaveGame(true,true,false);Log("SAVE_REQUEST; ok="+ok);if(!ok){r.Ok=false;r.Detail+="save refused; ";}});
    Add("storage_save_wait",delegate{if(limit==DateTime.MinValue)limit=DateTime.UtcNow.AddMinutes(4);if(Responder.Instance.OptionsModel.SaveGameInProgress&&DateTime.UtcNow<limit)return false;r.Detail+=StorageState();Log("SAVE_DONE");return true;});
   }
   private static string StorageState()
   {
    List<string> all=new List<string>();foreach(ShopDisplay b in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>()){if(!ShopFixtures.Produce(b)||!b.InWorld)continue;int sale=0,records=0;foreach(StockData s in ShopStorage.Stock(b)){records++;if(s.Available)sale++;}
     Sims3.UI.Hud.IInventory window=b.InventoryComp.InventoryUIModel as Sims3.UI.Hud.IInventory;all.Add((b.LotCurrent.IsCommunityLot?"town":"home")+(ShopFixtures.Cold(b)?"Cold":"")+": inside="+ShopStorage.Items(b).Count+" sale="+sale+"/"+records+" look="+b.ProduceLook+" pile="+(b.Pile!=null)+" model="+window.GetType().Name+" stacks="+window.InventoryItems.Count+" space="+ShopStorage.Room(b));}
    all.Sort();return string.Join(" | ",all.ToArray());
   }
   public void StorageLoadScenario(ScenarioResult r)
   {
    r.Ok=true;Wait("storage_settle",12);Do("storage_check",delegate{string s=StorageState();Log("STORAGE_LOAD_STATE; "+s);r.Detail+=s;int bins=0;
     foreach(ShopDisplay b in Sims3.Gameplay.Queries.GetObjects<ShopDisplay>()){if(!ShopFixtures.Produce(b)||!b.InWorld)continue;bins++;int inside=ShopStorage.Items(b).Count;GameObject bear=GlobalFunctions.CreateObjectOutOfWorld("TeddyBear")as GameObject;Sims3.UI.Hud.IInventory w=(Sims3.UI.Hud.IInventory)b.InventoryComp.InventoryUIModel;bool toy=w.CanAddObjectToInventory(bear.ObjectId);bear.Destroy();
      Ingredient extra=null;foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key=="Apple")extra=Ingredient.Create(d);bool adds=ShopStorage.Of(b).TryToAdd(extra);int seen=0;foreach(object st in (System.Collections.IEnumerable)w.InventoryItems)seen++;bool takes=ShopStorage.Of(b).TryToRemove(extra);extra.Destroy();
      bool ok=inside>0&&b.Pile!=null&&!toy&&adds&&takes&&seen>0&&ShopStorage.Items(b).Count==inside;Log("STORAGE_LOAD_BIN; ok="+ok+"; inside="+inside+"; toy="+toy+"; adds="+adds+"; takes="+takes+"; stacks="+seen);if(!ok)r.Ok=false;}
     if(bins!=4)r.Ok=false;r.Detail+="; bins="+bins;});
   }
   // ------------------------------------------------------------ 0.40.17: which register a customer walks to (nearest of the free ones, the clicked one, and out of a line nobody attends).
   public void RegisterChoiceScenario(ScenarioResult r)
   {RegisterChoice s=new RegisterChoice(this,r);Add("register_choice_build",delegate{return s.Build();});Add("register_choice_run",delegate{return s.Tick();});}
   public sealed class RegisterChoice
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Lot;private Vector3 C,Fw,Rt;private readonly List<ShopDisplay> Bins=new List<ShopDisplay>();private readonly List<BusinessRegister> Tills=new List<BusinessRegister>();
    private bool Failed,Placed;private string State="staff";private int Round;private DateTime Deadline,NextLog,At;private ulong Want,PaidAt;private bool Moved,Crowded;private readonly List<Sim> Crowd=new List<Sim>();private readonly ulong[] Paid=new ulong[3];
    public RegisterChoice(Fixture f,ScenarioResult r){F=f;R=r;R.Ok=true;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+=why+"; ";Log("REGCHOICE_FAIL; "+why);return true;}
    private GameObject Place(ulong key,Vector3 at,string what)
    {GameObject o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(key,0x319E4F1D,0))as GameObject;if(o==null)return null;F.Owned.Add(o);o.SetForward(Fw);bool ok=GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false);o.SetForward(Fw);o.AddToWorld();Log("REGCHOICE_OBJECT; what="+what+"; placed="+ok+"; onLot="+(o.LotCurrent==Lot)+"; position="+o.Position);return ok?o:null;}
    private bool Till(Vector3 at,string what)
    {
     GameObject counter=Place(0x12844A795B5E3D92,at,what);BusinessRegister reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as BusinessRegister;if(counter==null||reg==null)return false;
     F.Owned.Add(reg);reg.AddToWorld();List<Slot> order=new List<Slot>();order.Add(((Sims3.Gameplay.Objects.Counters.Counter)counter).MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(counter.GetContainmentSlots());
     foreach(Slot s in order)if(s!=Slot.None&&counter.GetContainedObject(s)==null&&reg.ParentToSlot(counter,s))break;Tills.Add(reg);return reg.Parent==counter;
    }
    public bool Build()
    {
     if(Placed)return true;Leader=Sim.ActiveActor;Vector3 origin=Leader.Position;float bs=float.MaxValue;
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||!ClothingCommunity.Unowned(l)||Registry.At(l)!=null)continue;Vector3 c,f,t;float hf,hr;Service.Frame(l,out c,out f,out t,out hf,out hr);float score=(c-origin).Length()+(hf>=8f&&hr>=8f?0:10000);if(score<bs){bs=score;Lot=l;}}
     if(Lot==null)return Fail("no unowned community lot");float HF,HR;Service.Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);Leader.SetPosition(C+Fw*3f);
     if(!Till(C-Rt*6f,"till0")||!Till(C+Rt*6f,"till1"))return Fail("registers");for(int i=0;i<2;i++){ShopDisplay b=Place(0xD5776B613C30B617UL,C+Rt*(i==0?-6f:6f)-Fw*4f,"bin"+i)as ShopDisplay;if(b==null)return Fail("bin");Bins.Add(b);}
     Leader.Household.ModifyFamilyFunds(2000);Placed=true;Deadline=DateTime.UtcNow.AddSeconds(200);return false;
    }
    private void Look(Vector3 at){CameraController.SetPositionAndTarget(at+Fw*9f+new Vector3(0,8f,0),at);}
    private StockData Goods(int i){foreach(StockData s in ShopFixtures.Bulk(Bins[i]))if(s.Available)return s;return null;}
    private bool Ready(int i){BusinessRegister t=Tills[i];if(!t.HasCashier)return false;SimDescription d=SimDescription.Find(t.CashierSimId);WorkRegister w=d==null||d.CreatedSim==null?null:d.CreatedSim.CurrentInteraction as WorkRegister;return w!=null&&w.Ready;}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;BusinessData biz=Registry.At(Lot);VisitData visit=biz==null?null:Market.Visit(Leader,biz);
     string info="round="+Round+"; ready="+Ready(0)+","+Ready(1)+"; queue="+(visit==null?0:CustomerBehaviour.Brain(visit).QueueRegister)+"; paying="+(visit==null?0:visit.RegisterId)+"; basket="+(visit==null?-1:visit.BasketCount)+"; phase="+(visit==null?"none":visit.Phase.ToString())+"; action="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name);
     if(now>NextLog){NextLog=now.AddSeconds(3);Log("REGCHOICE_STATE; "+State+"; "+info);}if(now>Deadline)return Fail("timeout in "+State+" "+info);
     switch(State){
      case "staff":Look(C);if(!Ready(0)||!Ready(1)||Goods(0)==null||Goods(1)==null)return false;State="buy";return false;
      case "buy":{
       if(!Ready(0)||!Ready(1))return false;PaidAt=0;Moved=false;StockData pick=Goods(Round%2);if(pick==null)return Fail("nothing to buy");Look(C);
       if(Round<2){
        // The real thing: buy at the stand next to one register; the Sim goes to pay by itself.
        Want=Tills[Round].ObjectId.Value;Leader.InteractionQueue.CancelAllInteractions();if(!Leader.InteractionQueue.Add(new Browse.Definition(pick,true).CreateInstance(Bins[Round],Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true)))return Fail("Comprar refused");
       }else{
        if(visit==null)visit=Market.Session(biz,true).AdmitPlayer(Leader);if(visit==null||visit.Phase!=VisitPhase.Browsing)return false;CustomerBrain brain=CustomerBehaviour.Brain(visit);visit.Activity=CustomerActivity.Shopping;visit.Stock=pick;visit.Completed=false;if(!Market.TakeForBasket(visit,pick))return Fail("basket");
        if(Round==2){Want=Tills[0].ObjectId.Value;if(!F.ClickRow(Leader,Tills[0],typeof(PayAtRegister.Definition),"pagar_lejos",null))return Fail("Pagar not offered");}
        else{
         if(!Till(C+Fw*5f,"till2"))return Fail("third register");if(Tills[2].HasCashier)return Fail("third register already attended");
         // What a customer looks like who joined this line while nobody attended any register.
         Want=0;visit.Phase=VisitPhase.WaitingForCheckout;visit.QueueStarted=Bootstrap.Now;visit.NextAction=Bootstrap.Now;brain.QueuePatience=50;brain.QueueStage=0;brain.QueueNext=Bootstrap.Now+2;brain.QueueRegister=Tills[2].ObjectId.Value;
         Leader.InteractionQueue.Add(new WaitForCheckout.Definition(visit).CreateInstance(Tills[2],Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));
        }
       }
       float d0=(Tills[0].Position-Leader.Position).Length(),d1=(Tills[1].Position-Leader.Position).Length();Log("REGCHOICE_BEGIN; round="+Round+"; want="+Want+"; till0="+Tills[0].ObjectId.Value+"; till1="+Tills[1].ObjectId.Value+"; distances="+d0+","+d1);State="pay";Deadline=now.AddSeconds(200);return false;}
      case "pay":{
       if(visit!=null){ulong q=CustomerBehaviour.Brain(visit).QueueRegister;if(visit.RegisterId!=0)PaidAt=visit.RegisterId;if(Round==3&&!Moved&&q!=Tills[2].ObjectId.Value&&q!=0){Moved=true;Want=q;Log("REGCHOICE_MOVED; to="+q+"; attended="+(q==Tills[0].ObjectId.Value||q==Tills[1].ObjectId.Value));}}
       if(visit!=null&&visit.BasketCount>0&&visit.Phase!=VisitPhase.Served)return false;if(PaidAt==0)return false;
       Log("REGCHOICE_PAID; round="+Round+"; at="+PaidAt+"; want="+Want);if(PaidAt!=Want||Round==3&&!Moved)return Fail("round "+Round+" paid at "+PaidAt+" moved="+Moved);
       R.Detail+=new string[]{"near0","near1","clicked","moved"}[Round]+"=ok; ";if(++Round>3)return true;State="rest";Deadline=now.AddSeconds(90);return false;}
      case "rest":if(visit!=null&&visit.Phase!=VisitPhase.Browsing||Leader.CurrentInteraction is Checkout)return false;State=Round==3&&!Crowded?"gather":"buy";Deadline=now.AddSeconds(150);return false;
      // Three customers at the stand next to register 0: nobody ahead and one ahead stay there, two ahead go across.
      case "gather":{Crowded=true;Crowd.Clear();Crowd.Add(Leader);Crowd.Add(F.Waiter);Crowd.Add(F.Kid);int n=0;
       foreach(Sim s in Crowd){if(s==null)return Fail("no third customer");s.InteractionQueue.CancelAllInteractions();Vector3 at=Bins[0].Position+Fw*1.6f+Rt*(n++-1),free,face;if(GlobalFunctions.FindGoodLocation(s,new World.FindGoodLocationParams(at),out free,out face))at=free;s.SetPosition(at);Log("REGCHOICE_CROWD; sim="+s.SimDescription.SimDescriptionId+"; selectable="+s.IsSelectable+"; position="+s.Position);}
       State="crowdbuy";Deadline=now.AddSeconds(60);At=now.AddSeconds(4);return false;}
      case "crowdbuy":{if(now<At||!Ready(0)||!Ready(1))return false;BusinessSession session=Market.Session(biz,true);Look(C);
       for(int i=0;i<3;i++){Sim s=Crowd[i];VisitData v=Market.Visit(s,biz);if(v==null)v=s.IsSelectable?session.AdmitPlayer(s):session.Admit(s);StockData pick=Goods(0);if(v==null||pick==null)return Fail("crowd visit "+i);
        CustomerBehaviour.Brain(v);v.Phase=VisitPhase.Browsing;v.Activity=CustomerActivity.Shopping;v.Stock=pick;v.Completed=false;if(!Market.TakeForBasket(v,pick))return Fail("crowd basket "+i);session.BeginCheckout(v);
        ulong q=CustomerBehaviour.Brain(v).QueueRegister,want=Tills[i<2?0:1].ObjectId.Value;Log("REGCHOICE_CROWDCHOICE; ahead="+i+"; queue="+q+"; want="+want+"; ok="+(q==want));if(q!=want)return Fail("crowd "+i+" chose "+q);}
       State="crowdpay";Deadline=now.AddSeconds(240);return false;}
      case "crowdpay":{int done=0;string t="";
       for(int i=0;i<3;i++){VisitData v=Market.Visit(Crowd[i],biz);if(v!=null&&v.RegisterId!=0)Paid[i]=v.RegisterId;if(Paid[i]!=0&&(v==null||v.BasketCount==0||v.Phase==VisitPhase.Served))done++;t+=Paid[i]+",";}
       if(done<3)return false;Log("REGCHOICE_CROWDPAID; "+t);for(int i=0;i<3;i++)if(Paid[i]!=Tills[i<2?0:1].ObjectId.Value)return Fail("crowd "+i+" paid at "+Paid[i]);R.Detail+="crowd=ok; ";State="rest";Deadline=now.AddSeconds(90);return false;}
     }return true;
    }
   }
   // ------------------------------------------------------------ 0.40.10: every converted scene once, on the bench Sims.
   private void Pair(Sim a,Sim b)
   {Vector3 c=Stove.Position+Stove.ForwardVector*4.5f;b.SetPosition(c+Right(Stove)*.5f);a.SetPosition(c-Right(Stove)*.5f);a.SetForward(Right(Stove));b.SetForward(-Right(Stove));foreach(Sim s in new Sim[]{Chef,Waiter,Kid})if(s!=null&&s!=a&&s!=b)s.SetPosition(Stove.Position-Stove.ForwardVector*4f+Right(Stove)*(s==Kid?1.2f:0f));}
   private static bool Graph(Sim a,Sim b,string graph)
   {
    StateMachineClient d=null;
    try{d=StateMachineClient.Acquire(a,graph);if(d==null)return false;d.UseActorBridgeOrigins=false;d.SetActor("x",a);d.EnterState("x","Enter");if(b!=null){d.SetActor("y",b);d.EnterState("y","Enter");}
     Mark(a,"graph_begin "+graph);d.RequestState(true,"x","Start");d.FlushEventQueue();Mark(a,"graph_end "+graph);d.RequestState(true,null,"Exit");return true;
    }finally{if(d!=null){d.Reset();d.Dispose();}}
   }
   public void Gallery0410(ScenarioResult r)
   {
    string[] pairs={"LayOffAngryAdult","LayOffDisappointedAdult","ComplainAcceptAdult","ComplainRejectAdult","ComplainChildAcceptAdult","ComplainChildRejectAdult","CantAffordAcceptAdult","CantAffordRejectAdult","CantAffordAcceptChild","CantAffordRejectChild","TransferAskAdult","TransferYesAdult","TransferGladAdult","TuneUpAcceptAdult","TuneUpRejectAdult"};
    foreach(string each in pairs){string g=each;
     Step(r,"scene_"+g,60,delegate(out Sim a,out GameObject t){a=g.StartsWith("ComplainChild")?Kid:Chef;t=Stove;},delegate(Sim a){
      Sim b=g.StartsWith("ComplainChild")?Chef:g.EndsWith("Child")?Kid:Waiter;if(a==null||b==null)throw new InvalidOperationException("no pair");
      Pair(a,b);Hold(a,.4f);Look((a.Position+b.Position)*.5f,Stove.ForwardVector,g.IndexOf("Child")>=0?.8f:.95f,4.3f);Hold(a,.6f);bool ok=Graph(a,b,"ElanvrOFB0340"+g);Hold(a,.6f);return ok;});}
    foreach(string who in new string[]{"adult","child"}){string role=who;
     foreach(bool each in new bool[]{false,true}){bool faulty=each;
      Step(r,"watch_"+role+(faulty?"_faulty":"_good"),90,delegate(out Sim a,out GameObject t){a=role=="adult"?Waiter:Kid;t=Stove;},delegate(Sim a){
       Pair(a,Chef);Hold(a,.4f);Look(a.Position,a.ForwardVector+Right(a)*.4f,role=="adult"?.95f:.7f,4f);
       using(WorkbenchSecondaryScene scene=new WorkbenchSecondaryScene(a.CurrentInteraction,a,null,"JackWatch"+(role=="adult"?"a":"c"),delegate{return true;})){
        if(!scene.Start())return false;foreach(int nice in new int[]{100,900}){if(!faulty&&nice==900)continue;foreach(string phase in WorkbenchToyRules.WatchPhases(faulty,nice,new int[]{0,1,2,1})){Mark(a,"watch "+role+" "+phase);if(!scene.Phase(phase))return false;}}
        return scene.Finish();}});}}
    Step(r,"kite_shock",60,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;},delegate(Sim a){
     Pair(a,Waiter);Hold(a,.4f);Look(a.Position,Stove.ForwardVector,.95f,4.2f);
     using(WorkbenchSecondaryScene shock=new WorkbenchSecondaryScene(a.CurrentInteraction,a,null,"KiteShocka",delegate{return true;}))return shock.Start()&&shock.Phase("Shock")&&shock.Phase("Stop")&&shock.Finish();});
    Step(r,"host_idle",240,delegate(out Sim a,out GameObject t){a=Waiter;t=Stand==null?(GameObject)Stove:Stand;},delegate(Sim a){
     if(Stand==null)throw new InvalidOperationException("no podium");if(!a.RouteToSlot(Stand,Slot.RoutingSlot_0)){a.SetPosition(Stand.GetSlotPosition(Slot.RoutingSlot_0));a.SetForward(Stand.Position-a.Position);Mark(a,"host_placed");}
     Aside(a);Look(a.Position,a.ForwardVector*.9f+Right(a),.95f,4.2f);
     using(RestaurantHostIdle idle=new RestaurantHostIdle(a.CurrentInteraction,a,Stand,delegate{return false;})){Mark(a,"host_scan");idle.Scan();}Hold(a,.5f);
     using(RestaurantHostIdle idle=new RestaurantHostIdle(a.CurrentInteraction,a,Stand,delegate{return false;})){Mark(a,"host_call");idle.Call(3);}Mark(a,"host_done");Hold(a,1f);
     return a.GetContainedObject(Sim.ContainmentSlots.RightHand)==null;});
    foreach(string each in new string[]{"CraftJackBox","CraftJackBoxEvil","CraftKiteEvil"}){string toy=each;WorkbenchArtifact made=null;
     Do("toy_make "+toy,delegate{made=GlobalFunctions.CreateObjectOutOfWorld("OFB_"+toy,ProductVersion.BaseGame)as WorkbenchArtifact;
      if(made==null){Log("GALLERY_TOY_FAIL; "+toy);r.Detail+=toy+"=False; ";r.Ok=false;return;}made.Defective=toy.EndsWith("Evil");Owned.Add(made);
      bool placed=GlobalFunctions.PlaceAtGoodLocation(made,new World.FindGoodLocationParams(Stove.Position+Stove.ForwardVector*5f),false);made.AddToWorld();
      Rested(Chef);Chef.Motives.SetValue(CommodityKind.Fun,-60f);Waiter.Motives.SetValue(CommodityKind.Fun,-60f);if(Kid!=null)Kid.Motives.SetValue(CommodityKind.Fun,-60f);Look(made.Position,Stove.ForwardVector,.75f,4.8f);Log("GALLERY_TOY; "+toy+"; placed="+placed+"; type="+made.GetType().Name);});
     Wait("toy_settle",4);DateTime end=DateTime.MinValue;bool watched=false;int hits=0;
     Do("toy_play "+toy,delegate{end=DateTime.UtcNow.AddSeconds(100);if(made!=null&&!ClickRow(Chef,made,typeof(WorkbenchPlay.Definition),"jugar_"+toy,delegate(InteractionDefinition d){return ((WorkbenchPlay.Definition)d).Mode==WorkbenchPlay.PlayMode.Play;})){r.Ok=false;r.Detail+="play "+toy+"=False; ";end=DateTime.MinValue;}});
     Add("toy_wait "+toy,delegate{
      if(made==null||end==DateTime.MinValue)return true;WorkbenchPlay play=Chef.CurrentInteraction as WorkbenchPlay;if(play!=null){hits++;
       if(!watched&&hits>30&&toy.StartsWith("CraftJack")){watched=true;foreach(Sim s in new Sim[]{Waiter,Kid})ClickRow(s,made,typeof(WorkbenchPlay.Definition),"mirar_"+toy,delegate(InteractionDefinition d){return ((WorkbenchPlay.Definition)d).Mode==WorkbenchPlay.PlayMode.Watch;});}}
      bool busy=play!=null||Waiter.CurrentInteraction is WorkbenchPlay||Kid!=null&&Kid.CurrentInteraction is WorkbenchPlay||hits==0&&Chef.InteractionQueue.Count>0;
      if(busy&&DateTime.UtcNow<end)return false;Log("GALLERY_TOY_DONE; "+toy+"; ticks="+hits+"; timeout="+busy+"; fun="+Chef.Motives.GetValue(CommodityKind.Fun));
      foreach(Sim s in new Sim[]{Chef,Waiter,Kid})if(s!=null)s.InteractionQueue.CancelAllInteractions();if(hits==0){r.Ok=false;r.Detail+="played "+toy+"=False; ";}return true;});
     Wait("toy_stop",4);Do("toy_away",delegate{if(made!=null&&!made.HasBeenDestroyed){Owned.Remove(made);made.Destroy();}});
    }
   }
   // ------------------------------------------------------------ 0.40.10: bar, barista and DJ posts in an owned home business, and the wholesale sale.
   // ------------------------------------------------------------ 0.40.10: the new orders and socials played for real (menu, dialog, scene and result).
   public void Changes0410Scenario(ScenarioResult r)
   {
    Changes0410 c=new Changes0410(this,r);
    Add("changes_build",delegate{return c.Build();});Add("changes_run",delegate{return c.Run();});Do("changes_report",delegate{c.Report();});
   }
   private sealed class Changes0410
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Servo,Teen;private Lot Home,Shop;private BusinessData B,B2;private Staffing Staff;private GameObject Sign;
    private readonly List<string> Results=new List<string>(),Bad=new List<string>();private readonly List<Sim> Guests=new List<Sim>();private int OwnedStart=-1,Step,Index,Wage0;private bool Failed,Hired,Seen;private DateTime At,Deadline;private float Liking0;private VisitData Angry;private ulong Target;
    public Changes0410(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="changes="+why+"; ";Log("CHANGES_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("CHANGES_RESULT; "+s);}
    private void Check(string name,bool ok,string more){Note(name+"="+ok+"("+more+")");if(!ok)Bad.Add(name);}
    private static string Act(Sim s){return s==null?"none":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;}
    private static float Like(Sim a,Sim b){Sims3.Gameplay.Socializing.Relationship x=Sims3.Gameplay.Socializing.Relationship.Get(a,b,false);return x==null||x.LTR==null?0f:x.LTR.Liking;}
    private static void SetLike(Sim a,Sim b,float v){Sims3.Gameplay.Socializing.Relationship x=Sims3.Gameplay.Socializing.Relationship.Get(a,b,true);if(x!=null&&x.LTR!=null)x.LTR.UpdateLiking(v-x.LTR.Liking);}
    private void Shot(Sim a,string key){if(a!=null)try{Vector3 at=a.Position,fw=a.ForwardVector;CameraController.SetPositionAndTarget(at+new Vector3(fw.z,0,-fw.x)*3.6f+new Vector3(0,1.7f,0),at+fw*.5f+new Vector3(0,.95f,0));Log("CAMERA_SHOT; key="+key);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}}
    private bool Order(Sim worker,EmployeeManagement.Command command,string label){return F.ClickRow(Leader,worker,typeof(EmployeeManagement.Definition),label,delegate(InteractionDefinition d){return ((EmployeeManagement.Definition)d).Action==command;});}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;Rested(Leader);BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     foreach(GameObject o in Home.GetObjects<GameObject>())if(o is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantHostStand||o is Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair)o.Destroy();
     GameObject sign=null;try{sign=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("CHANGES_OBJECT_FAIL; "+ex.Message);}
     if(sign==null)return Fail("no sign");F.Owned.Add(sign);sign.SetForward(fw);if(!GlobalFunctions.PlaceAtGoodLocation(sign,new World.FindGoodLocationParams(c+fw*Math.Min(hf-1.5f,4f)),false))return Fail("sign placement");sign.AddToWorld();Sign=sign;
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Negocio de cambios");if(B==null)return Fail("Market.Create refused");
     Leader.SetPosition(c);Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Sales,StaffJob.Sales});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);e.Job=StaffJob.Sales;e.Unassigned=false;}
     Deadline=DateTime.UtcNow.AddMinutes(4);return true;
    }
    private void Next(DateTime now,double seconds){Step++;Seen=false;Deadline=now.AddSeconds(150);At=now.AddSeconds(seconds);}
    public bool Run()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;At=now.AddSeconds(1);
     if(!Hired){int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;Hired=true;foreach(ulong id in Staff.Hired){Rested(Staff.Live(id));StaffData e=B.Employee(id);e.HourlyWage=Market.FairWage(SimDescription.Find(id));}
      TalentData t=Registry.Talents(Leader.SimDescription.SimDescriptionId);Check("first_business_memory",t.FirstBusinessRemembered,"open="+B.Open);Deadline=now.AddSeconds(150);return false;}
     Sim a=Staff.Live(Staff.Hired[0]),b=Staff.Live(Staff.Hired[1]),c=Staff.Live(Staff.Hired[2]);StaffData ea=B.Employee(Staff.Hired[0]),eb=B.Employee(Staff.Hired[1]);
     switch(Step)
     {
      case 0:{Wage0=ea.HourlyWage;SetLike(Leader,a,10f);Liking0=Like(Leader,a);sAcceptOk=true;if(!Order(a,EmployeeManagement.Command.Wage,"sueldo")){if(now>Deadline){Check("wage",false,"not offered");Next(now,1);}return false;}Next(now,2);return false;}
      case 1:{if(Leader.CurrentInteraction is EmployeeOrder){if(!Seen){Seen=true;Shot(a,"wage");}return false;}if(!Seen&&now<Deadline)return false;Check("wage",Seen&&ea.HourlyWage>0,"wage "+Wage0+"->"+ea.HourlyWage+"; liking "+Liking0+"->"+Like(Leader,a));sAcceptOk=false;Next(now,2);return false;}
      case 2:{SetLike(Leader,a,45f);Liking0=Like(Leader,a);sAcceptOk=true;if(!Order(a,EmployeeManagement.Command.LayOff,"prescindir")){if(now>Deadline){Check("layoff",false,"not offered");Step++;Next(now,1);}return false;}Next(now,2);return false;}
      case 3:{if(Leader.CurrentInteraction is EmployeeOrder){if(!Seen){Seen=true;Shot(a,"layoff");}return false;}if(!Seen&&now<Deadline)return false;Check("layoff",Seen&&(ea==null||ea.Quit),"quit="+(ea==null||ea.Quit)+"; liking "+Liking0+"->"+(a==null?0:Like(Leader,a)));sAcceptOk=false;Next(now,2);return false;}
      case 4:{SetLike(Leader,b,-20f);Liking0=Like(Leader,b);sAcceptOk=true;if(!Order(b,EmployeeManagement.Command.Fire,"despedir")){if(now>Deadline){Check("fire",false,"not offered");Step++;Next(now,1);}return false;}Next(now,2);return false;}
      case 5:{if(Leader.CurrentInteraction is EmployeeOrder){if(!Seen){Seen=true;Shot(b,"fire");}return false;}if(!Seen&&now<Deadline)return false;Check("fire",Seen&&(eb==null||eb.Quit),"quit="+(eb==null||eb.Quit)+"; liking "+Liking0+"->"+(b==null?0:Like(Leader,b)));sAcceptOk=false;Next(now,2);return false;}
      case 6:{ // a customer who dislikes the employee complains to the owner
       if(Guests.Count==0)Guest();BusinessSession session=Market.Session(B,false);Angry=null;if(session!=null)foreach(VisitData v in session.Customers)if(v.Sim!=null&&v.Phase==VisitPhase.Browsing&&!v.Sim.IsSelectable)Angry=v;
       if(Angry==null){if(now>Deadline){Check("complaint",false,"no browsing customer; visits="+(session==null?-1:session.Customers.Count));Step++;Next(now,1);}return false;}
       SetLike(Angry.Sim,c,-40f);SetLike(Angry.Sim,Leader,-5f);System.Collections.IDictionary all=typeof(CustomerComplaint).GetField("Pending",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)as System.Collections.IDictionary;
       int tries=0;while(!all.Contains(Angry)&&tries++<400)CustomerComplaint.Consider(Angry,c.SimDescription);Liking0=Like(Angry.Sim,Leader);Note("complaint_rolls("+tries+")");if(!all.Contains(Angry)){Check("complaint",false,"never waiting");Step++;Next(now,1);return false;}Leader.InteractionQueue.CancelAllInteractions();Next(now,1);return false;}
      case 7:{if(Angry.Sim!=null&&Angry.Sim.CurrentInteraction is CustomerComplaint){if(!Seen){Seen=true;Shot(Angry.Sim,"complaint");}return false;}if(!Seen&&now<Deadline)return false;Check("complaint",Seen,"liking "+Liking0+"->"+(Angry.Sim==null?0:Like(Angry.Sim,Leader))+"; customer="+Act(Angry.Sim)+"; leader="+Act(Leader));Next(now,2);return false;}
      case 8:{ // Servo tune up
       if(Servo==null){CraftServo shell=GlobalFunctions.CreateObjectOutOfWorld("OFB_CraftServo",ProductVersion.BaseGame)as CraftServo;if(shell==null){Check("tune_up",false,"no shell");Step++;Next(now,1);return false;}F.Owned.Add(shell);GlobalFunctions.PlaceAtGoodLocation(shell,new World.FindGoodLocationParams(Leader.Position+Sign.ForwardVector*2f),false);shell.AddToWorld();shell.Activator=Leader;Log("SERVO_BENCH_PRE; available="+WorkbenchServoCreation.Available(Leader,shell)+"; exit="+Leader.ExitReason+"; exitDefault="+Leader.HasExitReason(ExitReason.Default)+"; room="+Leader.Household.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human)+"; size="+Leader.Household.AllActors.Count+"; actorLot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; shellLot="+(shell.LotCurrent==null?0:shell.LotCurrent.LotId)+"; pointLot="+(LotManager.GetLotAtPoint(shell.Position)==Leader.LotCurrent)+"; parent="+(shell.Parent!=null)+"; ready="+Bootstrap.Ready+"; stock="+(Registry.StockFor(shell)!=null));Leader.ClearExitReasons();Servo=WorkbenchServoCreation.Create(Leader,shell,false,"Servo");if(Servo==null){Check("tune_up",false,"no Servo");Step++;Next(now,1);}else Deadline=now.AddSeconds(150);return false;}
       WorkbenchServoState st=WorkbenchServoNeeds.Find(Servo);if(st!=null&&st.BootPending&&now<Deadline)return false;SetLike(Leader,Servo,70f);Liking0=Like(Leader,Servo);
       if(!F.ClickRow(Leader,Servo,typeof(WorkbenchServoTuneUp.Definition),"poner_a_punto",null)){if(now>Deadline){Check("tune_up",false,"not offered");Step++;Next(now,1);}At=now.AddSeconds(3);return false;}Next(now,1);return false;}
      case 9:{if(Leader.CurrentInteraction is WorkbenchServoTuneUp){if(!Seen){Seen=true;Shot(Leader,"tune_up");}return false;}if(!Seen&&now<Deadline)return false;Check("tune_up",Seen&&Leader.GetContainedObject(Sim.ContainmentSlots.RightHand)==null&&Like(Leader,Servo)!=Liking0,"liking "+Liking0+"->"+Like(Leader,Servo)+"; hand="+(Leader.GetContainedObject(Sim.ContainmentSlots.RightHand)==null?"empty":"busy"));Next(now,2);return false;}
      case 10:{ // buy a venue, open a business there and give it away
       if(Shop==null){Leader.Household.ModifyFamilyFunds(300000);foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l!=null&&!l.IsWorldLot&&l.IsCommunityLot&&ClothingCommunity.Unowned(l)&&Registry.At(l)==null){if(Shop==null)Shop=l;if(Sims3.Gameplay.RealEstate.RealEstateData.IsPurchaseableVenue(l)){Shop=l;break;}}}
        if(Shop==null||(Sims3.Gameplay.RealEstate.RealEstateData.IsPurchaseableVenue(Shop)?Leader.Household.RealEstateManager.PurchaseVenue(Shop):Leader.Household.RealEstateManager.PurchaseVenue(Shop,true))==null){Check("transfer",false,"no venue bought");Step++;Next(now,1);return false;}B2=Market.Create(Leader,Shop,BusinessKind.Retail,"Negocio regalado");if(B2==null){Check("transfer",false,"Create refused the venue");Step++;Next(now,1);return false;}return false;}
       sAcceptOk=true;if(!F.ClickRow(Leader,c,typeof(BusinessTransfer.Definition),"traspasar",null)){if(now>Deadline){Check("transfer",false,"not offered; home="+(c.LotHome!=null)+"; ya="+c.SimDescription.YoungAdultOrAbove);Step++;Next(now,1);}At=now.AddSeconds(3);return false;}Next(now,1);return false;}
      case 11:{if(Leader.CurrentInteraction is BusinessTransfer){if(!Seen){Seen=true;Shot(Leader,"transfer");}return false;}if(!Seen&&now<Deadline)return false;Sims3.Gameplay.RealEstate.PropertyData mine=Leader.Household.RealEstateManager.FindProperty(Shop),his=c.Household.RealEstateManager.FindProperty(Shop);
       Check("transfer",B2.OwnerSimId==c.SimDescription.SimDescriptionId&&mine==null&&his!=null,"owner="+(B2.OwnerSimId==c.SimDescription.SimDescriptionId)+"; oldDeed="+(mine!=null)+"; newDeed="+(his!=null)+"; stillBusiness="+(Registry.At(Shop)==B2));sAcceptOk=false;Next(now,1);return false;}
      case 12:{ // a teen may own a business at home only
       SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Teen,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);d.FirstName="Tina";d.LastName="Banco";Leader.Household.Add(d);Teen=d.Instantiate(Leader.Position+Sign.ForwardVector*1.5f);
       BusinessData mine=Registry.At(Home);bool home=BusinessUI.AgeAllows(d,Home,Home),away=BusinessUI.AgeAllows(d,Shop==null?Home:Shop,Home);Market.SetOpen(mine,false);Market.DismissStaff(mine);Market.Unregister(mine);B=Market.Create(Teen,Home,BusinessKind.Retail,"Puesto de Tina");
       Check("teen_owner",home&&(Shop==null||!away)&&B!=null&&B.OwnerSimId==d.SimDescriptionId,"home="+home+"; away="+away+"; created="+(B!=null));Shot(Teen,"teen");Next(now,4);return true;}
     }
     return true;
    }
    private void Guest()
    {
     Vector3 at=Home.GetCenterPosition();foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l==Home||l.IsWorldLot||!l.IsResidentialLot||l.Household==null||l.Household==Leader.Household)continue;foreach(SimDescription d in l.Household.AllSimDescriptions){if(Guests.Count>=5)break;if(d==null||!d.IsHuman||!d.YoungAdultOrAbove||!d.IsValidDescription||Staff.Hired.Contains(d.SimDescriptionId))continue;
      try{Sim s=d.CreatedSim;Vector3 p=at+Sign.ForwardVector*2.5f+Right(Sign)*(Guests.Count-2f)*1.2f;if(s==null||s.HasBeenDestroyed)s=d.Instantiate(p);else Massage.Move(s,p);if(s==null)continue;Rested(s);if(s.Household.FamilyFunds<2000)s.Household.ModifyFamilyFunds(2000);Guests.Add(s);}catch(ResetException){throw;}catch(Exception ex){Log("CHANGES_GUEST_FAIL; "+ex.Message);}}}
     Note("guests("+Guests.Count+")");
    }
    public void Report()
    {
     sAcceptOk=false;string text=string.Join("; ",Results.ToArray());bool ok=!Failed&&Bad.Count==0&&Results.Count>=8;Log("CHANGES_REPORT; ok="+ok+"; bad="+string.Join(",",Bad.ToArray())+"; "+text);if(!Failed)R.Ok=ok;R.Detail+="changes: bad="+string.Join(",",Bad.ToArray())+"; "+text+"; ";
     foreach(BusinessData x in new BusinessData[]{B,B2})try{if(x!=null&&Registry.Data.Businesses.Contains(x)){Market.SetOpen(x,false);Market.DismissStaff(x);Market.Unregister(x);}}catch(ResetException){throw;}catch(Exception ex){Log("CHANGES_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("CHANGES_TEARDOWN_FAIL; "+ex.Message);}
    }
   }
   public void VenuesScenario(ScenarioResult r)
   {
    Venues v=new Venues(this,r);
    Add("venues_build",delegate{return v.Build();});Add("venues_staff",delegate{return v.Staffed();});Add("venues_assign",delegate{return v.Assign();});
    Add("venues_run",delegate{return v.Run();});Add("venues_after",delegate{return v.After();});Do("venues_report",delegate{v.Report();});
   }
   private sealed class Venues
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign;
    private readonly GameObject[] Posts=new GameObject[3];private readonly bool[] At3=new bool[3];private readonly List<Sim> Guests=new List<Sim>();private WorkbenchArtifact Made;
    private long Revenue0;private int OwnedStart=-1,Step,Shot,Funds0,Sold0,Coffees,Drinks;private bool Failed,OwnerCoffee,Unassigned,Sold,BreakLeft,Back;private DateTime At,Deadline,NextLog,NextShot;private readonly List<string> Results=new List<string>();private readonly List<Household> Houses=new List<Household>();
    private static readonly StaffJob[] Jobs={StaffJob.Bartender,StaffJob.Barista,StaffJob.DJ};
    public Venues(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="venues="+why+"; ";Log("VENUES_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("VENUES_RESULT; "+s);}
    private static string Act(Sim s){return s==null?"none":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;}
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("VENUES_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null){Log("VENUES_OBJECT_FAIL; "+what+"; null");return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("VENUES_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("VENUES_OBJECT; what="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; position="+o.Position+"; onLot="+(o.LotCurrent==Home));return o;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null||Leader.LotHome==null)return Fail("no active Sim or home");Home=Leader.LotHome;sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("venues");
     BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     if(Leader.LotCurrent!=Home)Massage.Move(Leader,c-rt*1.5f);
     // Wholesale first: the home lot has no business yet.
     Made=GlobalFunctions.CreateObjectOutOfWorld("OFB_CraftJackBox",ProductVersion.BaseGame)as WorkbenchArtifact;
     if(Made!=null){F.Owned.Add(Made);GlobalFunctions.PlaceAtGoodLocation(Made,new World.FindGoodLocationParams(Leader.Position+Leader.ForwardVector*2f),false);Made.AddToWorld();}
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,5f),fw,"sign");
     Posts[0]=Place(new ResourceKey(0x98A0F0UL,0x319E4F1D,0x28000000),c-fw*3.5f-rt*4.5f,fw,"bar");
     Posts[1]=Place(new ResourceKey(0x98DB7EUL,0x319E4F1D,0x88000000),c-fw*3.5f+rt*4.5f,fw,"coffee");
     Posts[2]=Place(new ResourceKey(0x98D1BFUL,0x319E4F1D,0x58000000),c-fw*3.5f,fw,"dj");
     if(Sign==null||Posts[0]==null||Posts[1]==null||Posts[2]==null)return Fail("objects missing");
     Funds0=Leader.Household.FamilyFunds;Deadline=DateTime.UtcNow.AddSeconds(60);At=DateTime.UtcNow.AddSeconds(5);Step=0;return true;
    }
    private bool Wholesale(DateTime now)
    {
     if(Made==null){Note("wholesale(no product)");return true;}
     if(Step==0){F.AimAt(Made,"wholesale");Sold0=WorkbenchCatalog.SaleValue(Made.Value,Made.Defective);
      List<InteractionObjectPair> rows=new List<InteractionObjectPair>(Made.GetAllInteractionsForActor(Leader));foreach(InteractionObjectPair p in rows)if(p.InteractionDefinition is WorkbenchWholesale.Definition){InteractionInstance i=p.InteractionDefinition.CreateInstance(Made,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);Leader.InteractionQueue.Add(i);Log("CLICK; vender_precio_coste; value="+Sold0);Step=1;return false;}
      if(now>Deadline){Note("wholesale(not offered)");return true;}At=now.AddSeconds(2);return false;}
     if(!Made.HasBeenDestroyed&&now<Deadline)return false;int got=Leader.Household.FamilyFunds-Funds0;Sold=Made.HasBeenDestroyed&&got==Sold0;Note("wholesale(gone="+Made.HasBeenDestroyed+"; funds=+"+got+"; expected="+Sold0+")");return true;
    }
    private bool Hired;
    public bool Staffed()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(!Hired){if(!Wholesale(now))return false;
      B=Market.Create(Leader,Home,BusinessKind.Retail,"Club del banco");if(B==null)return Fail("Market.Create refused");
      Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Sales,StaffJob.Sales});if(!Staff.Hire(Home,Home.GetCenterPosition()))return Fail(Staff.Why);
      foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);e.Job=StaffJob.Sales;e.Unassigned=false;}Hired=true;return false;}
     int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
     foreach(ulong id in Staff.Hired){Rested(Staff.Live(id));StaffData e=B.Employee(id);e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(SimDescription.Find(id))*2+1);}
     {Sim lucia=Staff.Live(Staff.Hired[0]);Sims3.Gameplay.Skills.Skill mix=lucia.SkillManager.AddElement(Sims3.Gameplay.Skills.SkillNames.Bartending);Note("bartender_skill_before("+(mix==null?-1:mix.SkillLevel)+")");}
     foreach(GameObject o in Home.GetObjects<GameObject>())if(o is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantHostStand||o is Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair){Log("VENUES_BASE_REMOVED; type="+o.GetType().Name);o.Destroy();}
     Step=0;Deadline=now.AddMinutes(4);At=now.AddSeconds(2);Revenue0=B.Revenue;return true;
    }
    public bool Assign()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;if(Step>=6){Guest();Step=0;Deadline=now.AddMinutes(9);At=now;return true;}
     int n=Step/2;ulong want=Staff.Hired[n];
     if(Step%2==0){sPickName=Jobs[n].ToString();sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
      if(!F.ClickRow(Leader,Posts[n],typeof(VenueAssign.Definition),"asignar_"+Jobs[n],null)){sPick=null;if(now>Deadline)return Fail("assign "+Jobs[n]+" not offered");At=now.AddSeconds(3);return false;}Step++;At=now.AddSeconds(4);return false;}
     StaffData e=B.Employee(want);if(e.Job==Jobs[n]&&e.VenuePostId==Posts[n].ObjectId.Value){if(Jobs[n]==StaffJob.Bartender)Note("bartender_skill_after("+Staff.Live(want).SkillManager.GetSkillLevel(Sims3.Gameplay.Skills.SkillNames.Bartending)+")");Note("assigned("+Jobs[n]+"; rows="+sPickerItems.Count+")");Step++;At=now.AddSeconds(2);return false;}
     if(now>Deadline)return Fail("assign "+Jobs[n]+" never applied");At=now.AddSeconds(2);if(sPick==null)Step--;return false;
    }
    // Six neighbours with money, one household each, walk in as customers of the mod.
    private void Guest()
    {
     Vector3 c=Home.GetCenterPosition();List<SimDescription> pool=new List<SimDescription>();
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l==Home||l.IsWorldLot||!l.IsResidentialLot||l.Household==null||l.Household==Leader.Household)continue;foreach(SimDescription d in l.Household.AllSimDescriptions)if(d!=null&&d.IsHuman&&d.YoungAdultOrAbove&&d.IsValidDescription&&!Staff.Hired.Contains(d.SimDescriptionId)&&pool.Count<6)pool.Add(d);}
     foreach(SimDescription d in pool){try{Sim s=d.CreatedSim;Vector3 at=c+Sign.ForwardVector*2.5f+Right(Sign)*(Guests.Count-2.5f)*1.2f;if(s==null||s.HasBeenDestroyed)s=d.Instantiate(at);else Massage.Move(s,at);if(s==null)continue;Rested(s);if(s.Household.FamilyFunds<2000)s.Household.ModifyFamilyFunds(2000);Guests.Add(s);{VisitData busy=Market.Visit(s);BusinessSession elsewhere=busy==null||busy.Business==B?null:Market.Session(busy.Business,false);if(elsewhere!=null){elsewhere.Remove(busy,false);Log("NPC_FREED; sim="+d.FullName);}}}catch(ResetException){throw;}catch(Exception ex){Log("VENUES_GUEST_FAIL; "+ex.Message);}}
     Note("guests("+Guests.Count+")");
    }
    public bool Run()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;At=now.AddSeconds(1);
     BusinessSession session=Market.Session(B,false);if(session!=null)foreach(Sim g in Home.GetSims()){if(g==null||g.HasBeenDestroyed||g==Leader||Staff.Hired.Contains(g.SimDescription.SimDescriptionId))continue;string a=Act(g);if(a.IndexOf("VenueCoffee")>=0)Coffees++;if(a.IndexOf("OrderDrink")>=0||a.IndexOf("Order")>=0&&a.IndexOf("Bar")>=0)Drinks++;}
     Sim bar=Staff.Live(Staff.Hired[0]),cafe=Staff.Live(Staff.Hired[1]),dj=Staff.Live(Staff.Hired[2]);
     At3[0]|=VenuePosts.Tending(bar,Posts[0]as Sims3.Gameplay.Objects.Counters.BarAdvanced);At3[1]|=cafe!=null&&VenuePosts.Attendant(Posts[1]as Sims3.Gameplay.Objects.Appliances.BaristaBar)==cafe;At3[2]|=((Sims3.Gameplay.Objects.PerformanceObjects.DJTurntable)Posts[2]).IsPlayingMusic();
     if(now>=NextLog){NextLog=now.AddSeconds(5);string gs="";foreach(Sim g in Guests)gs+=Act(g)+(g!=null&&!g.HasBeenDestroyed&&g.LotCurrent==Home?"":"@out")+",";Log("VENUES_TICK; now="+Math.Round(Bootstrap.Now,1)+"; bar="+Act(bar)+"; cafe="+Act(cafe)+"; dj="+Act(dj)+"; at="+At3[0]+"/"+At3[1]+"/"+At3[2]+"; visits="+(session==null?-1:session.Customers.Count)+"; revenue="+(B.Revenue-Revenue0)+"; guests="+gs);}
     if(now>=NextShot){NextShot=now.AddSeconds(14);F.AimAt(Posts[Shot%3],"venue_"+Jobs[Shot%3]);Shot++;}
     // After three minutes the owner orders a coffee, free for the family.
     if(!OwnerCoffee&&now>Deadline.AddMinutes(-6)&&At3[1]){foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(Posts[1].Interactions)){if(!(pair.InteractionDefinition is VenueCoffee.Definition))continue;List<InteractionObjectPair> rows=new List<InteractionObjectPair>();pair.AddInteractions(Leader,rows);if(rows.Count==0)continue;
       Funds0=Leader.Household.FamilyFunds;Leader.InteractionQueue.Add(rows[0].InteractionDefinition.CreateInstance(Posts[1],Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));OwnerCoffee=true;Note("owner_coffee(rows="+rows.Count+")");NextShot=now.AddSeconds(25);F.AimAt(Posts[1],"owner_coffee");}}
     bool enough=At3[0]&&At3[1]&&At3[2]&&OwnerCoffee&&B.Revenue-Revenue0>=50&&Drinks>0&&now>Deadline.AddMinutes(-4);
     if(!enough&&now<Deadline)return false;Note("run(posts="+At3[0]+"/"+At3[1]+"/"+At3[2]+"; coffeeSeen="+Coffees+"; drinkSeen="+Drinks+"; revenue=+"+(B.Revenue-Revenue0)+"; leader="+Act(Leader)+")");Step=0;return true;
    }
    // A break takes each of them away; clearing the DJ's post stops the music for good.
    public bool After()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(Step==0){foreach(ulong id in Staff.Hired){Sim s=Staff.Live(id);if(s!=null)VenuePosts.Leave(s);StaffData w=B.Employee(id);w.OnBreak=true;w.BreakUntil=Bootstrap.Now+60;}F.AimAt(Posts[0],"venue_break");Deadline=now.AddSeconds(60);Step=1;At=now.AddSeconds(6);return false;}
     if(Step==1){Sim b=Staff.Live(Staff.Hired[0]);bool left=b==null||!(b.Posture is Sims3.Gameplay.Interfaces.ITendingPosture);bool quiet=!((Sims3.Gameplay.Objects.PerformanceObjects.DJTurntable)Posts[2]).IsPlayingMusic();bool free=VenuePosts.Attendant(Posts[1]as Sims3.Gameplay.Objects.Appliances.BaristaBar)==null;
      if(!(left&&quiet&&free)&&now<Deadline){At=now.AddSeconds(2);return false;}BreakLeft=left&&quiet&&free;Note("break(bar="+left+"; dj="+quiet+"; cafe="+free+")");
      foreach(ulong id in Staff.Hired){StaffData w=B.Employee(id);w.OnBreak=false;w.BreakUntil=0;}Step=5;Deadline=now.AddSeconds(90);At=now.AddSeconds(3);return false;}
     if(Step==5){bool back=VenuePosts.Tending(Staff.Live(Staff.Hired[0]),Posts[0]as Sims3.Gameplay.Objects.Counters.BarAdvanced)&&VenuePosts.Attendant(Posts[1]as Sims3.Gameplay.Objects.Appliances.BaristaBar)!=null;if(!back&&now<Deadline){At=now.AddSeconds(2);return false;}Back=back;Note("back("+back+")");sPickName="quitar";sPick=delegate(object i){return i==BusinessUI.ClearAssignment;};if(!F.ClickRow(Leader,Posts[2],typeof(VenueAssign.Definition),"quitar_dj",null)){sPick=null;Note("clear(not offered)");return true;}Step=2;At=now.AddSeconds(8);return false;}
     StaffData e=B.Employee(Staff.Hired[2]);Unassigned=e.VenuePostId==0;Note("cleared(post="+e.VenuePostId+"; job="+e.Job+")");return true;
    }
    public void Report()
    {
     sPick=null;bool ok=!Failed&&Sold&&At3[0]&&At3[1]&&At3[2]&&B.Revenue>Revenue0&&Drinks>0&&OwnerCoffee&&BreakLeft&&Back&&Unassigned;string text=string.Join("; ",Results.ToArray());Log("VENUES_REPORT; ok="+ok+"; "+text);if(!Failed){R.Ok=ok;R.Detail+="venues: "+text+"; ";}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("VENUES_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("VENUES_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   public void SpaScenario(ScenarioResult r)
   {
    Spa s=new Spa(this,r);
    Add("spa_build",delegate{return s.Build();});
    Add("spa_staff",delegate{return s.Staffed();});
    Add("spa_price",delegate{return s.Price();});
    Add("spa_assign",delegate{return s.Assign();});
    Add("spa_customer",delegate{return s.Customer();});
    Add("spa_pickers",delegate{return s.Pickers();});
    Do("spa_report",delegate{s.Report();});
   }
   // A business on the home lot with a massage table and a lemonade stand. The owner sets the
   // massage price with the TS2 Set Price dialog (band 50 %, accepted) and opens the lemonade one
   // (band 200 %, cancelled: price unchanged); the bench clicks the dialog with UIManager.ProcessEvent.
   // The owner assigns Lucia as the masseuse ("Asignar masajista"); Diego is the manager with
   // "encargarse del negocio" and the stand is an open duty, yet he never moves the masseuse.
   // A neighbour visiting the lot buys a massage on her own; the owner's household is paid and
   // the business ledger records the sale; afterwards the masseuse returns to the table.
   public sealed class Spa
   {
    private const uint Base=0xD0FBF000;private const uint ClickEvent=678582774u;
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign;
    private MassageTable Table;private LemonadeStand Stand;private int OwnedStart=-1,Step,Scans,Orders,LemonBefore,LemonModeBefore;private ulong Masseuse,Manager;private double LastScan=-2;
    private bool RowsChecked,TeenListed,SelfListed,BenchStill,TeenOk;private ulong Teen;private int TeenTries;private bool MenuOk,ReleaseOk;private Vector3 BenchFrom;private MassageSession TS;
    private bool Failed,PriceOk,LemonOk,AssignOk,SelfOffered,MasseuseOrdered,PurchaseOk,BackOk,DressedOk,PauseOk,LemonPostOk,ClearOk,BenchPickerOk;private object LastOrder;private OFBWorkbench Bench;private int PStep=-1;
    private static SimDescription sClient;private Sim Client;private MassageSession S;private long OwnerBefore,ClientBefore,RevenueBefore;private DateTime At,Deadline,NextLog,DoneAt;
    private readonly List<string> Results=new List<string>();
    public Spa(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="spa="+why+"; ";Log("SPA_BENCH_FAIL; "+why);sKeepModal=DateTime.MinValue;return true;}
    private void Note(string s){Results.Add(s);Log("SPA_BENCH_RESULT; "+s);}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private static string Act(Sim s){return s==null?"none":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;}
    private static WindowBase Ours(){WindowBase w=UIManager.GetModalWindow();return w!=null&&w.Visible&&w.GetChildByID(Base+0x10,true)!=null?w:null;}
    private static string Cap(WindowBase w,uint id){WindowBase c=w==null?null:w.GetChildByID(Base+id,true);return c==null?"<none>":c.Caption;}
    private static bool Click(WindowBase w,uint id)
    {
     Button b=w==null?null:w.GetChildByID(Base+id,true)as Button;if(b==null||!b.Visible||!b.Enabled)return false;
     Tour.Fire(b,ClickEvent,0);Log("SPA_BENCH_CLICK; id=0x"+id.ToString("x2"));return true;
    }
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("SPA_BENCH_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("SPA_BENCH_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("SPA_BENCH_OBJECT; what="+what+"; type="+o.GetType().Name+"; position="+o.Position+"; onLot="+(o.LotCurrent==Home));return o;
    }
    // The rows the pie menu would show the actor on the table (MassageOrder.Definition only).
    private List<MassageOrder.Definition> Rows(Sim actor)
    {
     List<InteractionObjectPair> rows=new List<InteractionObjectPair>();List<MassageOrder.Definition> list=new List<MassageOrder.Definition>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(Table.Interactions))if(pair.InteractionDefinition is MassageOrder.Definition)pair.AddInteractions(actor,rows);
     foreach(InteractionObjectPair row in rows){MassageOrder.Definition d=row.InteractionDefinition as MassageOrder.Definition;if(d!=null&&d.Bound)list.Add(d);}
     return list;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("spa");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("SPA_BENCH_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,4f),fw,"sign");
     Table=Place(new ResourceKey(0xB907F9DFD41E37AEUL,0x319E4F1D,0),c-fw*2.5f,fw,"table")as MassageTable;
     Stand=Place(new ResourceKey(0x882E3C34F0ADAB90UL,0x319E4F1D,0),c+fw*1.5f+rt*3f,fw,"stand")as LemonadeStand;
     Bench=Place(new ResourceKey(0xD5014D35FD0C354AUL,0x319E4F1D,0),c+fw*1.5f-rt*3f,fw,"workbench")as OFBWorkbench;
     if(Sign==null||Table==null||Stand==null)return Fail("objects sign="+(Sign!=null)+"; table="+(Table!=null)+"; stand="+(Stand!=null));
     if(Leader.LotCurrent!=Home)Massage.Move(Leader,c-rt*1.5f);
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Spa del banco");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Sales});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     for(int i=0;i<Staff.Hired.Count;i++){StaffData e=B.Employee(Staff.Hired[i]);if(e!=null){e.Job=StaffJob.Sales;e.Unassigned=false;}}
     Masseuse=Staff.Hired[0];Manager=Staff.Hired[1];
     // 0.38.29 (user: «Permitir adolescentes»): a teen employee is listed by the masseuse picker and gives a massage.
     {Lot res=null;float rd=float.MaxValue;foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==Home)continue;float dd=(l.GetCenterPosition()-c).Length();if(dd<rd){rd=dd;res=l;}}
      Household k=Household.Create();k.SetName("OFB Bench Teen");SimDescription td=Genetics.MakeSim(CASAgeGenderFlags.Teen,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);if(td==null)return Fail("teen not created");
      td.FirstName="Tania";td.LastName="Joven";k.Add(td);if(res!=null){try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("TEEN_MOVEIN_FAIL; "+ex.Message);}}else Fixture.Lodge(td,c,Home);
      bool hired=false;try{hired=Market.Hire(B,td);}catch(ResetException){throw;}catch(Exception ex){Log("TEEN_HIRE_ERROR; "+ex.Message);}
      StaffData te=B.Employee(td.SimDescriptionId);if(!hired||te==null)return Fail("teen hire refused (home="+(td.LotHome!=null)+")");te.Job=StaffJob.Sales;te.Unassigned=false;Teen=td.SimDescriptionId;
      Sim ts=td.CreatedSim;if(ts==null||ts.HasBeenDestroyed)ts=td.Instantiate(c+rt*2f-fw*1f);else if(ts.LotCurrent!=Home)Massage.Move(ts,c+rt*2f-fw*1f);
      Log("TEEN_HIRE; sim="+td.FullName+"; teen="+td.Teen+"; live="+(ts!=null)+"; home="+(td.LotHome==null?0:td.LotHome.LotId));}
     try{Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     Log("SPA_BENCH_SETUP; lot="+Home.LotId+"; masseuse="+Name(Masseuse)+"; manager="+Name(Manager)+"; price="+Table.Price+"; lemonade="+Stand.Price+"; funds="+Leader.Household.FamilyFunds);
     F.AimAt(Table,"spa_table_built");At=DateTime.UtcNow.AddSeconds(5);return true;
    }
    public bool Staffed()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
     StaffData boss=B.Employee(Manager);if(boss==null||B.Employee(Masseuse)==null)return Fail("staff missing");
     if(!BusinessManagers.ForcePromote(B,boss))return Fail("promote refused");if(!BusinessManagers.SetMindStore(B,boss,true))return Fail("mind store refused");
     foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);SimDescription d=SimDescription.Find(id);if(e!=null&&d!=null)e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d)*2+1);}
     foreach(ulong id in Staff.Hired)Rested(Staff.Live(id));Rested(Leader);
     Note("handover(manager="+Name(Manager)+"; mindStore="+boss.ManagerMindStore+"; masseuse="+Name(Masseuse)+")");
     Step=0;At=now.AddSeconds(2);Deadline=now.AddMinutes(2);return true;
    }
    // TS2 Set Price (Dialog 0x28) on the massage table (accept band 50 %) and the stand (cancel).
    public bool Price()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Ours();Watch();
     switch(Step){
      case 0:case 5:{
       if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0){if(now>Deadline)return Fail("owner never idle before the price row");At=now.AddSeconds(1);return false;}
       sKeepModal=now.AddSeconds(120);bool ok;
       if(Step==0)ok=F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"precio_masaje",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Price;});
       else if(Stand.Operator!=null&&Stand.Operator!=Leader){
        // 0.38.38: the manager's stand worker now stays at the stand; Change Price is not offered while another
        // Sim operates it (same rule as the owner's fixed post), so the row must be absent here.
        bool offered=false;foreach(InteractionObjectPair p in Stand.GetAllInteractionsForActor(Leader)){LemonadeCommand.Definition cd=p.InteractionDefinition as LemonadeCommand.Definition;if(cd==null||cd.Action!=LemonadeCommand.Kind.Price)continue;InteractionInstanceParameters ip=new InteractionInstanceParameters(p,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;if(cd.Test(ref ip,ref tip)==InteractionTestResult.Pass)offered=true;}
        Note("lemonade_price_while_staffed(operator="+Stand.Operator.FullName+"; offered="+offered+")");if(offered)return Fail("lemonade price offered while another Sim operates the stand");
        sKeepModal=DateTime.MinValue;LemonOk=true;Step=0;At=now.AddSeconds(2);Deadline=now.AddMinutes(2);return true;}
       else{LemonBefore=Stand.Price;LemonModeBefore=Stand.PriceMode;ok=F.ClickRow(Leader,Stand,typeof(LemonadeCommand.Definition),"precio_limonada",delegate(InteractionDefinition d){return ((LemonadeCommand.Definition)d).Action==LemonadeCommand.Kind.Price;});}
       if(!ok)return Fail((Step==0?"massage":"lemonade")+" price row not offered");
       F.AimAt(Step==0?(GameObject)Table:Stand,Step==0?"spa_price_massage":"spa_price_lemonade");Step++;Deadline=now.AddSeconds(30);At=now.AddSeconds(2);return false;}
      case 1:case 6:
       if(w==null){if(now>Deadline)return Fail("price dialog did not open");return false;}
       Note((Step==1?"massage":"lemonade")+"_dialog(title="+Cap(w,8)+"; band="+Cap(w,6)+"; rate="+Cap(w,7)+"; stored="+(Step==1?Table.Price+"/"+Table.PriceMode:Stand.Price+"/"+Stand.PriceMode)+")");
       Step++;At=now.AddSeconds(3);return false;
     }
     if(w==null&&Step!=4&&Step!=9)return Fail("price dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,0x10))return Fail("band 50 % button missing");Step=3;At=now.AddSeconds(2.5);return false;
      case 3:Note("massage_band(band="+Cap(w,6)+"; rate="+Cap(w,7)+")");if(!Cap(w,7).StartsWith("50 "))return Fail("band 50 % shows "+Cap(w,7));if(!Click(w,0x01))return Fail("accept button missing");Step=4;Deadline=now.AddSeconds(15);At=now.AddSeconds(1);return false;
      case 4:
       if(w!=null){if(now>Deadline)return Fail("dialog did not close on accept");return false;}
       PriceOk=Table.Price==50&&Table.PriceMode==1;Note("massage_accepted(price="+Table.Price+"; mode="+Table.PriceMode+")");if(!PriceOk)return Fail("accepted price not stored");
       Step=5;At=now.AddSeconds(3);Deadline=now.AddMinutes(1);return false;
      case 7:if(!Click(w,0x16))return Fail("band 200 % button missing");Step=8;At=now.AddSeconds(2.5);return false;
      case 8:Note("lemonade_band(band="+Cap(w,6)+"; rate="+Cap(w,7)+")");if(!Click(w,0x02))return Fail("cancel button missing");Step=9;Deadline=now.AddSeconds(15);At=now.AddSeconds(1);return false;
      case 9:
       if(w!=null){if(now>Deadline)return Fail("dialog did not close on cancel");return false;}
       sKeepModal=DateTime.MinValue;LemonOk=Stand.Price==LemonBefore&&Stand.PriceMode==LemonModeBefore;Note("lemonade_cancelled(price="+Stand.Price+"; mode="+Stand.PriceMode+"; unchanged="+LemonOk+")");
       if(!LemonOk)return Fail("cancel changed the lemonade price");Step=0;At=now.AddSeconds(2);Deadline=now.AddMinutes(2);return true;
     }
     return false;
    }
    // The manager's orders while the masseuse works: none may target her.
    private void Watch()
    {
     if(B==null)return;Sim m=Staff.Live(Manager);
     if(B.LastManagerScan!=LastScan&&B.LastManagerScan>=0){LastScan=B.LastManagerScan;Scans++;int h;Log("SPA_BENCH_SCAN; n="+Scans+"; at="+Math.Round(Bootstrap.Now,1)+"; staff="+Staff.Text(out h));}
     EmployeeOrder order=m==null?null:m.CurrentInteraction as EmployeeOrder;
     if(order==null&&m!=null)foreach(InteractionInstance i in m.InteractionQueue.InteractionList)if(i is EmployeeOrder){order=(EmployeeOrder)i;break;}
     if(order!=null&&!ReferenceEquals(order,LastOrder)){LastOrder=order;Orders++;ulong target=order.Target==null?0:order.Target.SimDescription.SimDescriptionId;
      Note("order(n="+Orders+"; to="+Name(target)+"; lemonade="+(order.Stand!=null)+"; assigned="+AssignOk+")");if(AssignOk&&target==Masseuse)MasseuseOrdered=true;}
    }
    public bool Assign()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;Watch();Sim lucia=Staff.Live(Masseuse);
     if(Step==0){
      if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0){if(now>Deadline)return Fail("owner never idle before Asignar masajista");At=now.AddSeconds(1);return false;}
      int entries=0;foreach(MassageOrder.Definition d in Rows(Leader))if(d.Mode==MassageMode.Assign)entries++;Note("assign_entries("+entries+")");if(entries!=1)return Fail("Asignar masajista: "+entries+" menu entries, expected one picker entry");
      ulong want=Masseuse;sPickName=Name(Masseuse);sPick=delegate(object item){return item is ulong&&(ulong)item==want;};sPickerItems.Clear();
      if(!F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"asignar_masajista",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;})){sPick=null;return Fail("Asignar masajista not offered");}
      Step=1;Deadline=now.AddMinutes(3);At=now.AddSeconds(1);return false;
     }
     if(!RowsChecked&&sPickerItems.Count>0){RowsChecked=true;SelfListed=sPickerItems.Contains(Leader.SimDescription.SimDescriptionId);TeenListed=sPickerItems.Contains(Teen);SelfOffered=!SelfListed&&TeenListed;Note("masseuse_picker_rows(n="+sPickerItems.Count+"; self="+SelfListed+"; teen="+TeenListed+")");}
     bool attending=lucia!=null&&lucia.CurrentInteraction is MassageAttend;
     if(now>=NextLog){NextLog=now.AddSeconds(5);Log("SPA_BENCH_TICK; phase=assign; assigned="+Name(Table.AssignedMasseuseId)+"; lucia="+Act(lucia)+"; diego="+Act(Staff.Live(Manager)));}
     if(Table.AssignedMasseuseId==Masseuse&&attending){
      // The masseuse has no other task now: the manager would give her the open stand duty.
      StaffData e=B.Employee(Masseuse);if(e!=null)e.Unassigned=true;AssignOk=true;
      Note("masseuse_attending("+Name(Masseuse)+"; unassigned="+(e!=null&&e.Unassigned)+"; distance="+Math.Round((lucia.Position-Table.Position).Length(),2)+")");
      F.AimAt(Table,"spa_masseuse");Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
      Step=0;At=now.AddSeconds(3);Deadline=now.AddMinutes(9);return true;
     }
     if(now>Deadline)return Fail("masseuse never attended (assigned="+Name(Table.AssignedMasseuseId)+"; lucia="+Act(lucia)+")");
     return false;
    }
    // 0.38.27 shared staff picker on the other objects (photos for the review): the stand's fixed post goes to
    // Diego and he takes the stand; the clear row empties the stand and the table; the workbench opens the same picker.
    public bool Pickers()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(PStep<0){PStep=0;Deadline=now.AddMinutes(2);At=now.AddSeconds(2);}if(now<At)return false;Sim diego=Staff.Live(Manager);
     if((PStep==0||PStep==3||PStep==5||PStep==7)&&(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null)){if(now>Deadline)return Fail("owner never idle before picker step "+PStep);At=now.AddSeconds(1);return false;}
     switch(PStep){
      case 0:{SimDescription sk=SimDescription.Find(Masseuse);if(sk!=null&&sk.SkillManager!=null){int[] lv={7,4,2};Sims3.Gameplay.Skills.SkillNames[] ks={Sims3.Gameplay.Skills.SkillNames.Cooking,Sims3.Gameplay.Skills.SkillNames.Charisma,Sims3.Gameplay.Skills.SkillNames.Handiness};for(int q=0;q<3;q++){Sims3.Gameplay.Skills.Skill x=sk.SkillManager.GetElement(ks[q])??sk.SkillManager.AddElement(ks[q]);if(x!=null&&x.SkillLevel<lv[q])x.ForceSkillLevelUp(lv[q]);}Log("PICKER_SKILLS; sim="+sk.FullName+"; cooking="+Market.DescriptionSkill(sk,Sims3.Gameplay.Skills.SkillNames.Cooking)+"; charisma="+Market.DescriptionSkill(sk,Sims3.Gameplay.Skills.SkillNames.Charisma)+"; handiness="+Market.DescriptionSkill(sk,Sims3.Gameplay.Skills.SkillNames.Handiness));}}
       {ulong want=Manager;sPickName=Name(Manager);sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Stand,typeof(LemonadeAssign.Definition),"asignar_limonada",null)){sPick=null;return Fail("lemonade assign entry not offered");}
       F.AimAt(Stand,"spa_picker_lemonade");PStep=1;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 1:if(Stand.AssignedOperatorId!=Manager){if(now>Deadline)return Fail("lemonade post not stored (assigned="+Name(Stand.AssignedOperatorId)+")");return false;}
       Note("lemonade_post(assigned="+Name(Stand.AssignedOperatorId)+"; post="+BusinessUI.StaffPost(B,B.Employee(Stand.AssignedOperatorId))+"; entry="+LemonadeAssign.Definition.Name()+"; rows="+sPickerItems.Count+"; open="+B.Open+"; onDuty="+B.StaffOnDuty+")");PStep=2;Deadline=now.AddMinutes(3);return false;
      case 2:{bool working=diego!=null&&(Stand.Operator==diego||diego.CurrentInteraction is LemonadeOperate);if(!working&&diego!=null)foreach(InteractionInstance i in diego.InteractionQueue.InteractionList)if(i is LemonadeOperate)working=true;
       if(!working){if(now>Deadline)return Fail("Diego never took the lemonade post ("+Act(diego)+")");At=now.AddSeconds(2);return false;}
       LemonPostOk=true;Note("lemonade_post_working("+Act(diego)+")");F.AimAt(Stand,"spa_lemonade_post");PStep=3;Deadline=now.AddMinutes(1);At=now.AddSeconds(4);return false;}
      case 3:sPickName="quitar";sPick=delegate(object i){return i==BusinessUI.ClearAssignment;};
       if(!F.ClickRow(Leader,Stand,typeof(LemonadeAssign.Definition),"quitar_limonada",null)){sPick=null;return Fail("lemonade assign entry gone while Diego works");}
       PStep=4;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;
      case 4:if(Stand.AssignedOperatorId!=0){if(now>Deadline)return Fail("lemonade clear row did not clear");return false;}
       Note("lemonade_cleared");if(diego!=null&&diego.InteractionQueue!=null)diego.InteractionQueue.CancelAllInteractions();PStep=5;Deadline=now.AddMinutes(1);At=now.AddSeconds(2);return false;
      case 5:sPickName="quitar";sPick=delegate(object i){return i==BusinessUI.ClearAssignment;};
       if(!F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"quitar_masajista",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;})){sPick=null;return Fail("massage assign entry gone");}
       F.AimAt(Table,"spa_picker_clear");PStep=6;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;
      case 6:if(Table.AssignedMasseuseId!=0){if(now>Deadline)return Fail("massage clear row did not clear");return false;}
       ClearOk=true;Note("massage_cleared");PStep=7;Deadline=now.AddMinutes(1);At=now.AddSeconds(2);return false;
      case 7:if(Bench==null){Note("workbench_skipped");PStep=9;return false;}
       sPickName="(solo foto)";sPick=delegate(object i){return false;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Bench,typeof(WorkbenchInteraction.WorkbenchAssign.Definition),"asignar_tarea",null)){sPick=null;return Fail("workbench assign entry not offered");}
       BenchFrom=Leader.Position;F.AimAt(Bench,"spa_picker_workbench");PStep=8;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;
      case 8:if(sPickerItems.Count==0){if(now>Deadline)return Fail("workbench picker never opened");return false;}
       {float moved=(Leader.Position-BenchFrom).Length();BenchStill=moved<0.3f&&!(Leader.CurrentInteraction is WorkbenchInteraction);
        BenchPickerOk=sPickerItems.Count>=3&&BenchStill;Note("workbench_picker(rows="+sPickerItems.Count+"; moved="+Math.Round(moved,2)+"; immediate="+BenchStill+"; current="+Act(Leader)+")");}
       PStep=9;Deadline=now.AddMinutes(1);At=now.AddSeconds(3);return false;
      case 9:{if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null){if(now>Deadline)return Fail("owner never idle before teen step");At=now.AddSeconds(1);return false;}
       {Sim tn=Staff.Live(Teen);StaffData te=B.Employee(Teen);if(te!=null){te.OnBreak=false;te.SentHome=false;}if(tn!=null)Rested(tn);
        if(tn==null||tn.LotCurrent!=Home){if(tn==null){SimDescription td=SimDescription.Find(Teen);tn=td==null?null:td.Instantiate(Table.Position+Table.ForwardVector*2f);}else{tn.InteractionQueue.CancelAllInteractions();Massage.Move(tn,Table.Position+Table.ForwardVector*2f);}
         Note("teen_returned(live="+(tn!=null)+"; onLot="+(tn!=null&&tn.LotCurrent==Home)+")");At=now.AddSeconds(3);return false;}}
       ulong want=Teen;sPickName="Tania Joven";sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"asignar_adolescente",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;})){sPick=null;return Fail("massage assign entry gone (teen)");}
       PStep=10;Deadline=now.AddMinutes(3);At=now.AddSeconds(1);return false;}
      case 10:{Sim tania=Staff.Live(Teen);bool att=tania!=null&&tania.CurrentInteraction is MassageAttend;
       if(Table.AssignedMasseuseId!=Teen||!att){if(now>Deadline)return Fail("teen never attended (assigned="+Name(Table.AssignedMasseuseId)+"; tania="+Act(tania)+")");At=now.AddSeconds(1);return false;}
       Note("teen_attending("+Act(tania)+")");F.AimAt(Table,"spa_teen_attending");
       Sim guest=null;if(sClient!=null){guest=sClient.CreatedSim;if(guest==null||guest.HasBeenDestroyed)guest=sClient.Instantiate(Table.Position+Table.ForwardVector*2.5f);else if(guest.LotCurrent!=Home)Massage.Move(guest,Table.Position+Table.ForwardVector*2.5f);}
       if(guest==null)return Fail("no NPC client for the teen massage");if(guest.InteractionQueue!=null)guest.InteractionQueue.CancelAllInteractions();
       // An NPC client (as in real play, where the selectable Sim's purchase starts inside its own MassageOrder).
       TS=new MassageSession{Table=Table,Massagee=guest,Masseuse=tania,Kind=MassageKind.Swedish,Mode=MassageMode.Ask,Charge=0};
       if(!MassageService.Start(TS,InteractionPriorityLevel.High))return Fail("teen massage refused by MassageService.Start");
       PStep=11;Deadline=now.AddMinutes(6);At=now.AddSeconds(2);return false;}
      case 11:if(TS.Started&&now>=NextLog){NextLog=now.AddSeconds(20);F.AimAt(Table,"spa_teen_massage");}
       if(!TS.Done){if(now>Deadline)return Fail("teen massage never finished (started="+TS.Started+")");return false;}
       TeenOk=TS.Success;TeenTries++;Note("teen_massage(try="+TeenTries+"; started="+TS.Started+"; success="+TS.Success+")");
       if(!TeenOk&&TeenTries<3){PStep=10;Deadline=now.AddMinutes(3);At=now.AddSeconds(8);return false;}
       PStep=12;Deadline=now.AddMinutes(1);At=now.AddSeconds(3);return false;
      // 0.38.30: the product menu opens even with one product (Diego, badge 0: one toy); the bench cancels it.
      case 12:{if(Bench==null){PStep=14;return false;}if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null){if(now>Deadline)return Fail("owner never idle before product menu");At=now.AddSeconds(1);return false;}
       ulong want=Manager;sPickName=Name(Manager);sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Bench,typeof(WorkbenchInteraction.WorkbenchAssign.Definition),"menu_productos",null)){sPick=null;BusinessData wb=Registry.At(Bench.LotCurrent);return Fail("workbench assign entry gone (product menu; eligible="+WorkbenchService.Eligible(Leader,Bench)+"; leaderLot="+(Leader.LotCurrent==null?"none":Leader.LotCurrent.Name)+"; benchLot="+(Bench.LotCurrent==null?"none":Bench.LotCurrent.Name)+"; business="+(wb!=null)+"; owns="+(wb!=null&&Registry.Owns(Leader,wb))+"; destroyed="+Bench.HasBeenDestroyed+"; inWorld="+Bench.InWorld+"; handTool="+Bench.IsOnHandTool+")");}
       F.AimAt(Bench,"spa_product_menu");PStep=13;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 13:{int products=0;foreach(object i in sPickerItems)if(i is int)products++;
       if(products==0){if(now>Deadline)return Fail("product menu never opened");return false;}
       MenuOk=true;Note("product_menu(rows="+products+")");PStep=14;Deadline=now.AddMinutes(1);At=now.AddSeconds(3);return false;}
      // 0.38.30: one post per employee. Tania (masseuse) goes to the stand: the table lets her go.
      case 14:{if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null){if(now>Deadline)return Fail("owner never idle before release test");At=now.AddSeconds(1);return false;}
       ulong want=Teen;sPickName="Tania Joven";sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Stand,typeof(LemonadeAssign.Definition),"tania_limonada",null)){sPick=null;return Fail("lemonade assign entry gone (release)");}
       PStep=15;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 15:{if(Stand.AssignedOperatorId!=Teen){if(now>Deadline)return Fail("Tania not stored at the stand");return false;}
       StaffData te=B.Employee(Teen);string post=BusinessUI.StaffPost(B,te);bool ok=Table.AssignedMasseuseId==0&&post==BusinessUI.LemonadePost&&te!=null&&te.Job==StaffJob.Lemonade&&!te.Unassigned;
       Note("release_to_stand(table="+Name(Table.AssignedMasseuseId)+"; post="+post+"; ok="+ok+")");if(!ok)return Fail("table kept Tania after the stand assignment");
       // An old workbench post (as left by 0.38.29) and a craft job: the table assignment must clear both.
       if(Bench!=null){Bench.AssignedEmployeeId=Teen;Bench.AssignedRecipeId=1;}if(te!=null)te.Job=StaffJob.Craft;
       PStep=16;Deadline=now.AddMinutes(1);At=now.AddSeconds(3);return false;}
      case 16:{if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null){if(now>Deadline)return Fail("owner never idle before table release");At=now.AddSeconds(1);return false;}
       ulong want=Teen;sPickName="Tania Joven";sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sPickerItems.Clear();
       if(!F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"tania_camilla",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;})){sPick=null;return Fail("massage assign entry gone (release)");}
       PStep=17;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 17:{if(Table.AssignedMasseuseId!=Teen){if(now>Deadline)return Fail("Tania not stored at the table");return false;}
       StaffData te=B.Employee(Teen);string post=BusinessUI.StaffPost(B,te);
       bool ok=Stand.AssignedOperatorId==0&&(Bench==null||Bench.AssignedEmployeeId==0)&&te!=null&&te.Job==StaffJob.Masseuse&&!te.Unassigned&&post==BusinessUI.MasseusePost;
       ReleaseOk=ok;Note("release_to_table(stand="+Name(Stand.AssignedOperatorId)+"; bench="+(Bench==null?"none":Name(Bench.AssignedEmployeeId))+"; job="+(te==null?"?":te.Job.ToString())+"; post="+post+"; ok="+ok+")");
       F.AimAt(Table,"spa_release");PStep=18;At=now.AddSeconds(3);return true;}
     }
     return false;
    }
    // A neighbour on the lot buys a massage by herself (Tick: needs, 24 h pause, price 50 <= 60 always buys).
    public bool Customer()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;Watch();Sim lucia=Staff.Live(Masseuse);
     if(Step==0){
      if(sClient==null||sClient.Household==null){
       Lot res=null;float rd=float.MaxValue;Vector3 near=Home.GetCenterPosition();
       foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==Home)continue;float dd=(l.GetCenterPosition()-near).Length();if(dd<rd){rd=dd;res=l;}}
       Household k=Household.Create();k.SetName("OFB Bench Spa");SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return Fail("client not created");
       d.FirstName="Clara";d.LastName="Cliente";k.Add(d);if(res!=null){try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("SPA_MOVEIN_FAIL; "+ex.Message);}}
       try{k.ModifyFamilyFunds(3000);}catch(ResetException){throw;}catch(Exception){}sClient=d;
      }
      TalentData t=Registry.Talents(sClient.SimDescriptionId);if(t!=null)t.LastMassage=0;
      Client=sClient.CreatedSim;Vector3 at=Table.Position+Table.ForwardVector*3f;
      if(Client==null||Client.HasBeenDestroyed)Client=sClient.Instantiate(at);else Massage.Move(Client,at);if(Client==null)return Fail("client not instantiated");
      Rested(Client);ClientBefore=Client.Household.FamilyFunds;OwnerBefore=Leader.Household.FamilyFunds;RevenueBefore=B.Revenue;
      Note("client(sim="+Client.FullName+"; funds="+ClientBefore+"; wants="+MassageService.Wants(Client)+")");F.AimAt(Table,"spa_client");Step=1;NextLog=now;return false;
     }
     if(Client==null||Client.HasBeenDestroyed)return Fail("client vanished");
     if(Step==1){
      if(S==null&&Table.Session!=null){S=Table.Session;// Any visitor may be the buyer (the run of 20261206_230529 picked a neighbour already on the lot).
       if(S.Massagee!=Client&&S.Massagee!=null&&S.Massagee.Household!=null){Client=S.Massagee;ClientBefore=Client.Household.FamilyFunds;}Note("session(mode="+S.Mode+"; kind="+S.Kind+"; massagee="+S.Massagee.FullName+"; masseuse="+S.Masseuse.FullName+"; charge="+S.Charge+")");F.AimAt(Table,"spa_session");}
      if(S==null&&(Client.LotCurrent!=Home||Client.CurrentInteraction is GoToLot)){Log("SPA_BENCH_CLIENT_BACK; current="+Act(Client));Massage.Move(Client,Table.Position+Table.ForwardVector*3f);Rested(Client);}
      if(now>=NextLog){NextLog=now.AddSeconds(5);Log("SPA_BENCH_TICK; phase=customer; now="+Math.Round(Bootstrap.Now,1)+"; client="+Act(Client)+"; queue="+Client.InteractionQueue.Count+"; lucia="+Act(lucia)+"; attendant="+(Table.Attendant==null?"none":Table.Attendant.FullName)+"; session="+(Table.Session!=null)+"; scans="+Scans+"; orders="+Orders);}
      // A session that ends before the massage starts (route rejected, bench 20261210_103537) charged nothing: wait for the next buyer.
      if(S!=null&&S.Done&&!S.Success&&!S.Started){Note("failed_before_start(buyer="+S.Massagee.FullName+")");S=null;return false;}
      if(S!=null&&S.Done){
       long owner=Leader.Household.FamilyFunds-OwnerBefore,client=ClientBefore-Client.Household.FamilyFunds,revenue=B.Revenue-RevenueBefore;
       bool staffHome=lucia!=null&&Client.Household==lucia.Household;PurchaseOk=S.Success&&S.Mode==MassageMode.Purchase&&S.Massagee==Client&&S.Masseuse==lucia&&S.Charge==50&&revenue>=50&&(staffHome||client>=50);
       Note("purchase("+(S.Success?"done":"failed")+"; owner=+"+owner+"; client=-"+client+"; revenue=+"+revenue+"; buyer="+Client.FullName+"; staffHousehold="+staffHome+"; outfit="+Client.CurrentOutfitCategory+")");
       Step=2;DoneAt=now;At=now.AddSeconds(2);return false;
      }
      // A customer may change her mind before the massage starts (nothing is charged): wait for the next purchase.
      if(S!=null&&!S.Done&&Table.Session!=S){if(S.Started)return Fail("session released after start (client="+Act(Client)+")");Note("released_before_start(buyer="+S.Massagee.FullName+"; now="+Act(S.Massagee)+")");S=null;return false;}
      if(now>Deadline)return Fail("no purchase (attendant="+(Table.Attendant==null?"none":Table.Attendant.FullName)+"; client="+Act(Client)+"; wants="+MassageService.Wants(Client)+"; session="+(S!=null)+")");
      return false;
     }
     // After the massage: the client dressed again, will not buy for 24 h; the masseuse is back at the table.
     if(!DressedOk&&Client.CurrentOutfitCategory==OutfitCategories.Everyday)DressedOk=true;
     if(!BackOk&&lucia!=null&&(lucia.CurrentInteraction is MassageAttend||lucia.InteractionQueue.HasInteractionOfType(MassageAttend.Singleton))&&Table.AssignedMasseuseId==Masseuse)BackOk=true;
     if((DressedOk&&BackOk&&Scans>=3)||now>DoneAt.AddMinutes(2)){
      PauseOk=!MassageService.Wants(Client);StaffData e=B.Employee(Masseuse);
      Note("after(dressed="+DressedOk+"; outfit="+Client.CurrentOutfitCategory+"; masseuse="+Act(lucia)+"; back="+BackOk+"; pause24h="+PauseOk+"; masseuseJob="+(e==null?"gone":e.Unassigned?"unassigned":e.Job.ToString())+"; scans="+Scans+"; orders="+Orders+"; masseuseOrdered="+MasseuseOrdered+")");
      F.AimAt(Table,"spa_after");return true;
     }
     return false;
    }
    public void Report()
    {
     Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);sKeepModal=DateTime.MinValue;
     bool ok=!Failed&&PriceOk&&LemonOk&&AssignOk&&SelfOffered&&LemonPostOk&&ClearOk&&(Bench==null||BenchPickerOk&&MenuOk)&&TeenOk&&ReleaseOk&&PurchaseOk&&DressedOk&&BackOk&&PauseOk&&!MasseuseOrdered&&Scans>=2;string text=string.Join("; ",Results.ToArray());
     Log("SPA_BENCH_REPORT; ok="+ok+"; "+text);if(!Failed){R.Ok=ok;R.Detail+="spa: "+text+"; ";}
     try{if(Client!=null&&!Client.HasBeenDestroyed)Client.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("SPA_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("SPA_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("SPA_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ post swap (user, 10/12/2026: «haz pruebas tu en el juego, prueba
   // intercambiar entre todos los puestos ... loguea y revisa»). One employee (Lucia) is moved through every post with the real
   // entries and the staff window: register, salon chair, lemonade stand, workbench, massage table, host, chef, waiter and the
   // employee menu. After each move, SWAP_STATE logs every employee's job, post text (HUD 'Tarea actual' = picker column), which
   // posts still name him ("Asignado aquí" in each picker) and what he is doing 20 s later.
   public void PostSwapScenario(ScenarioResult r)
   {
    PostSwap s=new PostSwap(this,r);
    Add("post_swap_build",delegate{return s.Build();});
    Add("post_swap_staff",delegate{return s.Staffed();});
    Add("post_swap_run",delegate{return s.Tick();});
    Do("post_swap_report",delegate{s.Report();});
   }
   public sealed class PostSwap
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;
    private GameObject Sign,Counter;private BusinessRegister Register;private SalonChair Chair;private LemonadeStand Stand;private OFBWorkbench Bench;private MassageTable Table;private RestaurantHostStand Podium;private RestaurantStove Stove;
    private ulong Subject;private int Index=-1,Phase,OwnedStart=-1,Mismatch,StoredCount;private DateTime At,Deadline;private bool Failed;private readonly List<string> Results=new List<string>();
    private static readonly string[] Steps={"caja","sillon","limonada","mesa","camilla","anfitrion","cocinero","camarero","camilla","menu_reposicion","limonada","menu_limpieza","caja","limonada","cocinero","camilla","mesa","sillon","camilla","quitar_camilla","caja",
     // User, 10/12/2026: «revisar tambien los cambios desde las interacciones de "Dirección" directamente en el empleado».
     "limonada","dir_caja","camilla","dir_ventas","mesa","dir_cocina","sillon","dir_reposicion","limonada","dir_limpieza","camilla","dir_fabricacion","caja","dir_estilismo","camilla","dir_camarero","limonada","dir_recepcion","camilla","dir_cancelar","dir_volver","limonada","dir_cancelar","caja"};
    public PostSwap(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="swap="+why+"; ";Log("SWAP_FAIL; "+why);sKeepModal=DateTime.MinValue;sAcceptText=false;return true;}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("SWAP_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("SWAP_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("SWAP_OBJECT; what="+what+"; type="+o.GetType().Name+"; position="+o.Position+"; onLot="+(o.LotCurrent==Home));return o;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("swap");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("SWAP_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,4f),fw,"sign");
     Counter=Place(new ResourceKey(0x12844A795B5E3D92,0x319E4F1D,0),c-fw*3f-rt*3f,fw,"counter");
     if(Counter!=null){GameObject reg=null;try{reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception){}
      if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();Sims3.Gameplay.Objects.Counters.Counter top=Counter as Sims3.Gameplay.Objects.Counters.Counter;List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(Counter.GetContainmentSlots());
       foreach(Slot sl in order){if(sl==Slot.None||Counter.GetContainedObject(sl)!=null)continue;try{if(reg.ParentToSlot(Counter,sl)&&reg.Parent==Counter)break;}catch(ResetException){throw;}catch(Exception){}}
       Register=reg.Parent==Counter?reg as BusinessRegister:null;}}
     Chair=Place(new ResourceKey(0x995D9FDEBD1690B5,0x319E4F1D,0),c-fw*3f+rt*0.5f,fw,"salon_chair")as SalonChair;
     Stand=Place(new ResourceKey(0x882E3C34F0ADAB90UL,0x319E4F1D,0),c+fw*1.5f+rt*3f,fw,"stand")as LemonadeStand;
     Bench=Place(new ResourceKey(0xD5014D35FD0C354AUL,0x319E4F1D,0),c+fw*1.5f-rt*3f,fw,"workbench")as OFBWorkbench;
     Table=Place(new ResourceKey(0xB907F9DFD41E37AEUL,0x319E4F1D,0),c-fw*3f+rt*4f,fw,"table")as MassageTable;
     Podium=Place(new ResourceKey(0x508CDBFFD6146595,0x319E4F1D,0),c+fw*1.5f,fw,"podium")as RestaurantHostStand;
     Stove=Place(new ResourceKey(0x47C8C3595105F71E,0x319E4F1D,0),c-fw*1f-rt*5f,fw,"stove")as RestaurantStove;
     if(Sign==null||Register==null||Chair==null||Stand==null||Bench==null||Table==null||Podium==null||Stove==null)return Fail("objects register="+(Register!=null)+"; chair="+(Chair!=null)+"; stand="+(Stand!=null)+"; bench="+(Bench!=null)+"; table="+(Table!=null)+"; podium="+(Podium!=null)+"; stove="+(Stove!=null));
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Negocio de puestos");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Restock,StaffJob.Clean});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     try{Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     RestaurantInteractions.Bind(Podium);RestaurantInteractions.Bind(Stove);SalonService.Bind(Chair);
     Log("SWAP_SETUP; lot="+Home.LotId+"; dining="+MixedBusiness.HasDining(B)+"; styling="+MixedBusiness.HasStyling(B)+"; register="+Register.ObjectId);
     F.AimAt(Podium,"swap_built");At=DateTime.UtcNow.AddSeconds(5);return true;
    }
    public bool Staffed()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
     Subject=Staff.Hired[0];foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);SimDescription d=SimDescription.Find(id);if(e!=null&&d!=null)e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d)*2+1);Rested(Staff.Live(id));}
     {Sim s=Staff.Live(Subject);int offered=0,posts=0;if(s!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(s.Interactions)){EmployeeManagement.Definition m=pair.InteractionDefinition as EmployeeManagement.Definition;if(m==null||m.Action!=EmployeeManagement.Command.Assign)continue;offered++;if(BusinessUI.PostJob(m.Job))posts++;}
      Log("SWAP_MENU; assign_entries="+offered+"; post_jobs="+posts);if(posts>0){Mismatch++;Results.Add("menu_offers_post_jobs="+posts);}}
     Snapshot("inicio",false);Index=0;Phase=0;Deadline=now.AddMinutes(1);At=now.AddSeconds(2);
     Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);return true;
    }
    private static bool Direction(string step,out EmployeeManagement.Command action,out StaffJob job)
    {
     action=EmployeeManagement.Command.Assign;job=StaffJob.Sales;
     switch(step){case "dir_ventas":return true;case "dir_caja":job=StaffJob.Cashier;return true;case "dir_reposicion":job=StaffJob.Restock;return true;case "dir_limpieza":job=StaffJob.Clean;return true;
      case "dir_fabricacion":job=StaffJob.Craft;return true;case "dir_cocina":job=StaffJob.Chef;return true;case "dir_estilismo":job=StaffJob.Stylist;return true;case "dir_camarero":job=StaffJob.Waiter;return true;case "dir_recepcion":job=StaffJob.Host;return true;
      case "dir_cancelar":action=EmployeeManagement.Command.Unassign;return true;case "dir_volver":action=EmployeeManagement.Command.Resume;return true;}
     return false;
    }
    private string Expected(string step)
    {
     {EmployeeManagement.Command a;StaffJob j;if(Direction(step,out a,out j))return a==EmployeeManagement.Command.Unassign?OFBLocalization.Text("Sin asignar"):a==EmployeeManagement.Command.Resume?BusinessUI.JobNames[(int)StaffJob.Sales]:BusinessUI.JobNames[(int)j];}
     switch(step){case "caja":return BusinessUI.JobNames[(int)StaffJob.Cashier];case "sillon":return BusinessUI.JobNames[(int)StaffJob.Stylist];case "limonada":return BusinessUI.LemonadePost;case "mesa":return BusinessUI.WorkbenchPost(Bench.Kind);
      case "camilla":return BusinessUI.MasseusePost;case "anfitrion":return BusinessUI.JobNames[(int)StaffJob.Host];case "cocinero":return BusinessUI.JobNames[(int)StaffJob.Chef];case "camarero":return BusinessUI.JobNames[(int)StaffJob.Waiter];case "menu_reposicion":return BusinessUI.JobNames[(int)StaffJob.Restock];case "menu_limpieza":return BusinessUI.JobNames[(int)StaffJob.Clean];case "quitar_camilla":return OFBLocalization.Text("Sin asignar");}
     return "?";
    }
    private bool Waiting;
    private bool Stored(string step)
    {
     StaffData e=B.Employee(Subject);if(e==null)return false;
     {EmployeeManagement.Command a;StaffJob j;if(Direction(step,out a,out j))return a==EmployeeManagement.Command.Unassign?e.Unassigned:a==EmployeeManagement.Command.Resume?!e.Unassigned:!e.Unassigned&&e.Job==j;}
     switch(step){case "caja":return e.PreferredRegisterId==Register.ObjectId.Value&&e.Job==StaffJob.Cashier;case "sillon":return Chair.AssignedStylist==Subject&&e.Job==StaffJob.Stylist;case "limonada":return Stand.AssignedOperatorId==Subject&&e.Job==StaffJob.Lemonade&&!e.Unassigned;case "mesa":return Bench.AssignedEmployeeId==Subject&&e.Job==StaffJob.Craft;case "camilla":return Table.AssignedMasseuseId==Subject&&e.Job==StaffJob.Masseuse&&!e.Unassigned;case "menu_limpieza":return !e.Unassigned&&e.Job==StaffJob.Clean;case "quitar_camilla":return Table.AssignedMasseuseId==0&&e.Unassigned;
      case "anfitrion":return !e.Unassigned&&e.Job==StaffJob.Host;case "cocinero":return !e.Unassigned&&e.Job==StaffJob.Chef;case "camarero":return !e.Unassigned&&e.Job==StaffJob.Waiter;case "menu_reposicion":return !e.Unassigned&&e.Job==StaffJob.Restock;}
     return false;
    }
    private bool Click(string step)
    {
     // Bench 20261211_002901: after ~3 sim hours the owner's bladder failed and native socials stopped being queued; keep both rested.
     Rested(Leader);Rested(Staff.Live(Subject));
     // Bench 20261211_040556: the 18:00 full moon turned the staff into zombies. 0.38.31 lifts it from employees
     // (EmployeeDuty.Unzombify); a zombie still seen here is a failure.
     {Sim z=Staff.Live(Subject);if(z!=null&&z.BuffManager!=null&&z.BuffManager.HasElement(BuffNames.Zombie)){Mismatch++;Results.Add("zombie_at_"+(Index+1));Log("SWAP_ZOMBIE; sim="+z.FullName);}}
     ulong want=Subject;sPickName=Name(Subject);sPick=delegate(object i){return i is ulong&&(ulong)i==want;};sNextPick=null;sAcceptText=false;sPickerItems.Clear();
     {EmployeeManagement.Command a;StaffJob j;if(Direction(step,out a,out j)){sPick=null;Sim s=Staff.Live(Subject);EmployeeManagement.Command wa=a;StaffJob wj=j;
       return s!=null&&F.ClickRow(Leader,s,typeof(EmployeeManagement.Definition),"swap_"+step,delegate(InteractionDefinition d){EmployeeManagement.Definition m=d as EmployeeManagement.Definition;return m!=null&&m.Action==wa&&(wa!=EmployeeManagement.Command.Assign||m.Job==wj);});}}
     switch(step){
      case "caja":return F.ClickRow(Leader,Register,typeof(AssignRegister.Definition),"swap_caja",null);
      case "sillon":return F.ClickRow(Leader,Chair,typeof(SalonMenu.Definition),"swap_sillon",delegate(InteractionDefinition d){return ((SalonMenu.Definition)d).Command==5;});
      case "limonada":return F.ClickRow(Leader,Stand,typeof(LemonadeAssign.Definition),"swap_limonada",null);
      case "mesa":{int recipe=0;foreach(WorkbenchRecipeData x in WorkbenchCatalog.Recipes)if(x.Kind==Bench.Kind&&x.RequiredBadge==0){recipe=x.Id;break;}sNextPick=delegate(object i){return i is int&&(int)i==recipe;};sNextPickName="receta "+recipe;sAcceptText=true;
       return F.ClickRow(Leader,Bench,typeof(WorkbenchInteraction.WorkbenchAssign.Definition),"swap_mesa",null);}
      case "camilla":return F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"swap_camilla",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;});
      case "anfitrion":return F.ClickRow(Leader,Podium,typeof(RestaurantInteractions.Definition),"swap_anfitrion",delegate(InteractionDefinition d){return ((RestaurantInteractions.Definition)d).Action==RestaurantInteractions.Command.AssignHost;});
      case "camarero":return F.ClickRow(Leader,Podium,typeof(RestaurantInteractions.Definition),"swap_camarero",delegate(InteractionDefinition d){return ((RestaurantInteractions.Definition)d).Action==RestaurantInteractions.Command.AssignWaiter;});
      case "cocinero":return F.ClickRow(Leader,Stove,typeof(RestaurantInteractions.Definition),"swap_cocinero",delegate(InteractionDefinition d){return ((RestaurantInteractions.Definition)d).Action==RestaurantInteractions.Command.AssignChef;});
      case "menu_reposicion":case "menu_limpieza":{sPick=null;StaffJob mj=step=="menu_limpieza"?StaffJob.Clean:StaffJob.Restock;Sim s=Staff.Live(Subject);return s!=null&&F.ClickRow(Leader,s,typeof(EmployeeManagement.Definition),"swap_"+step,delegate(InteractionDefinition d){EmployeeManagement.Definition m=d as EmployeeManagement.Definition;return m!=null&&m.Action==EmployeeManagement.Command.Assign&&m.Job==mj;});}
      case "quitar_camilla":sPick=delegate(object i){return i==BusinessUI.ClearAssignment;};sPickName="Quitar asignación";return F.ClickRow(Leader,Table,typeof(MassageOrder.Definition),"swap_quitar_camilla",delegate(InteractionDefinition d){MassageOrder.Definition m=(MassageOrder.Definition)d;return m.Bound&&m.Mode==MassageMode.Assign;});
     }
     return false;
    }
    // Every employee: job, post text, every post that still names him (what each picker marks "Asignado aquí"), activity.
    private void Snapshot(string step,bool after)
    {
     foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);if(e==null)continue;Sim s=Staff.Live(id);List<string> posts=new List<string>();
      if(e.PreferredRegisterId!=0)posts.Add(e.PreferredRegisterId==Register.ObjectId.Value?"caja":"caja?");if(Chair.AssignedStylist==id)posts.Add("sillon");if(Stand.AssignedOperatorId==id)posts.Add("limonada");if(Bench.AssignedEmployeeId==id)posts.Add("mesa");if(Table.AssignedMasseuseId==id)posts.Add("camilla");
      string post=BusinessUI.StaffPost(B,e);string doing=s==null?"none":s.LotCurrent!=Home?"off_lot":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;
      string line="SWAP_STATE; step="+(Index+1)+":"+step+(after?"+20s":"")+"; sim="+Name(id)+"; job="+e.Job+"; unassigned="+e.Unassigned+"; break="+e.OnBreak+"; post="+post+"; objects=["+string.Join(",",posts.ToArray())+"]; socials="+(s==null?"?":s.SimDescription.ShowSocialsOnSim.ToString())+"; doing="+doing;
      if(id==Subject&&Index>=0&&Index<Steps.Length){string want=Expected(step);bool many=posts.Count>1;bool stale=after&&s!=null&&(s.CurrentInteraction is MassageAttend&&Table.AssignedMasseuseId!=id||s.CurrentInteraction is LemonadeOperate&&Stand.AssignedOperatorId!=id);bool ok=post==want&&!many&&!stale&&(e.Job!=StaffJob.Sales||e.Unassigned||step=="dir_ventas"||step=="dir_volver");line+="; stale="+stale;line+="; expected="+want+"; ok="+ok;if(!ok){Mismatch++;Results.Add((Index+1)+":"+step+(after?"+20s":"")+"="+post+"/"+e.Job+(many?"/multi:"+string.Join("+",posts.ToArray()):"")+(stale?"/stale:"+doing:""));}}
      Log(line);}
    }
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(Index>=Steps.Length)return true;string step=Steps[Index];
     if(Phase==0){
      if(Leader.CurrentInteraction!=null||Leader.InteractionQueue.Count>0||UIManager.GetModalWindow()!=null){if(now>Deadline){object m=UIManager.GetModalWindow();Log("SWAP_OWNER_BUSY; step="+step+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().FullName)+"; queue="+Leader.InteractionQueue.Count+"; modal="+(m==null?"none":m.GetType().Name));Leader.InteractionQueue.CancelAllInteractions();Deadline=now.AddSeconds(30);}At=now.AddSeconds(1);return false;}
      Waiting=(step.StartsWith("dir_")||step.StartsWith("menu_"))&&EmployeeManagement.Busy(B,B.Employee(Subject));if(Waiting)Log("SWAP_BUSY; step="+step+"; "+EmployeeManagement.BusyText(B,B.Employee(Subject)));
      if(!Click(step)){sPick=null;sNextPick=null;sAcceptText=false;Results.Add((Index+1)+":"+step+"=not_offered");Log("SWAP_NOT_OFFERED; step="+step);Index++;Deadline=now.AddMinutes(1);At=now.AddSeconds(2);return false;}
      GameObject aim=step.StartsWith("dir_")||step.StartsWith("menu_")?(GameObject)Staff.Live(Subject):step=="caja"?(GameObject)Register:step=="sillon"?(GameObject)Chair:step=="limonada"?(GameObject)Stand:step=="mesa"?(GameObject)Bench:step=="camilla"||step=="quitar_camilla"?(GameObject)Table:step=="cocinero"?(GameObject)Stove:(GameObject)Podium;
      F.AimAt(aim,"swap_"+(Index+1)+"_"+step);Phase=1;Deadline=now.AddSeconds(Waiting?240:90);At=now.AddSeconds(1);return false;}
     if(Phase==1){
      // The mod tells the player to wait for the service to end: ask again then, as a player would.
      if(Waiting&&!Stored(step)&&Leader.CurrentInteraction==null&&Leader.InteractionQueue.Count==0&&!EmployeeManagement.Busy(B,B.Employee(Subject))){Waiting=false;Log("SWAP_ASK_AGAIN; step="+step);Click(step);Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;}
      if(!Stored(step)){if(now>Deadline){sAcceptText=false;Results.Add((Index+1)+":"+step+"=not_stored");Log("SWAP_NOT_STORED; step="+step);Snapshot(step,false);Index++;Phase=0;Deadline=now.AddMinutes(1);At=now.AddSeconds(2);}return false;}
      sAcceptText=false;StoredCount++;Snapshot(step,false);Phase=2;At=now.AddSeconds(20);return false;}
     Snapshot(step,true);Index++;Phase=0;Deadline=now.AddMinutes(1);At=now.AddSeconds(1);return false;
    }
    public void Report()
    {
     sAcceptText=false;sNextPick=null;
     string text="stored="+StoredCount+"/"+Steps.Length+"; mismatches="+Mismatch+(Results.Count>0?"; "+string.Join("; ",Results.ToArray()):"");
     Log("SWAP_REPORT; "+text);if(!Failed){R.Ok=StoredCount==Steps.Length&&Mismatch==0;R.Detail+="swap: "+text+"; ";}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("SWAP_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("SWAP_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ 0.39.6 native CAS parity (no real mouse)
   // 0.40.7: no holes in the CAS mosaics, and a Create a Style recolour on the selected tile and in the basket.
   public void CasTilesScenario(ScenarioResult r){CasParity s=new CasParity(r);s.Tiles();Add("cas_tiles_tour",delegate{return s.Run();});Do("cas_tiles_report",delegate{s.Report();});}
   public void CasParityScenario(ScenarioResult r){CasParity s=new CasParity(r);Add("cas_parity_tour",delegate{return s.Run();});Do("cas_parity_report",delegate{s.Report();});}
   // 0.39.8 the same windows with the REAL mouse (tools/bench_mouse.py, user 19/12/2026: "usa el ratón"): fabric cells,
   // saved / favourite / delete, the downloaded-content filter, colour wheel and swatches, the makeup opacity slider.
   public void CasMouseScenario(ScenarioResult r){CasParity s=new CasParity(r,true);Add("cas_mouse_tour",delegate{return s.Run();});Do("cas_mouse_report",delegate{s.Report();});}
   // Native Create a Pet reference (user 20/12/2026: compare the pet purchase window with TS3's pet CAS): a fresh adult dog is
   // loaded into full CAS exactly like the testingcheats "Edit in CAS" interaction, then every pet panel is shown in turn
   // for the video frames. Nothing is saved (the bench quits without saving).
   public void PetCasScenario(ScenarioResult r){PetCas s=new PetCas(r);Add("pet_cas_tour",delegate{return s.Run();});Do("pet_cas_report",delegate{s.Report();});}
   public sealed class PetCas
   {
    // Native navigation is driven by synthetic clicks on the CAS's own buttons (decimal ids from the decompiled CAP panels):
    // id:seconds:label. Setting CASController states directly changed the state but not the panel on screen.
    private static readonly string[] Seq={"7827456:7:basics","7827457:9:breeds","3048821009:6:breeds_small","3048821010:5:breeds_big",
     "7827460:7:coat_menu","98278403:8:coat_presets","98278406:7:fur_shapes","98278403:5:coat_presets2","98285837:12:coat_advanced",
     "199204880:6:adv_markings","199204881:6:adv_regions","199204882:6:adv_coats","199204883:6:adv_blends","199204884:7:adv_layers","2414869505:7:adv_return",
     "7827458:7:face_menu","1089610256:7:face_body","1089610257:7:face","1089610258:7:eyes","1089610259:7:snout","1089610260:7:ears","1089610261:7:body",
     "562336243:12:face_advanced","2414869505:7:face_return","7827459:10:character","7827461:10:collars"};
    private static WindowBase Find(WindowBase w,uint id,int depth){if(w==null||depth>40)return null;for(uint i=0;;i++){WindowBase c=w.GetChildByIndex(i);if(c==null)break;if(!c.Visible)continue;if(c.ID==id)return c;WindowBase r=Find(c,id,depth+1);if(r!=null)return r;}return null;}
    private static WindowBase Root(){WindowBase w=Sims3.UI.CAS.CASPuck.Instance;if(w==null)return null;for(int n=0;n<40;n++){WindowBase p=w.Parent;if(p==null)break;w=p;}return w;}
    private readonly ScenarioResult R;private int Idx=-2;private DateTime At,Deadline;private string Issues="";
    public PetCas(ScenarioResult r){R=r;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; pet_cas: "+s);}
    private static readonly System.Reflection.MethodInfo SetState=typeof(Sims3.UI.CAS.CASController).GetMethod("SetCurrentState",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
    private static string Now(){Sims3.UI.CAS.CASController c=Sims3.UI.CAS.CASController.Singleton;if(c==null)return "<no CAS>";Sims3.UI.CAS.CASState s=c.CurrentState;return s.mTopState+"/"+s.mMidState+"/"+s.mPhysicalState+"/"+s.mClothingState;}
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(now<At)return false;
     try{
      if(Idx==-2){
       List<PetBreed> breeds=PetOwnership.Breeds(CASAgeGenderFlags.Dog);PetOwnershipData pet=PetOwnership.Create(CASAgeGenderFlags.Dog,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Male,breeds.Count>0?breeds[0]:null);
       if(pet==null||pet.Pet==null){Issue("could not create the dog");return true;}
       sAnyState=true;CASLogic cas=CASLogic.GetSingleton();cas.LoadSim(pet.Pet,OutfitCategories.Everyday,0);cas.UseTempSimDesc=true;GameStates.TransitionToCASMode();
       Log("PET_CAS; entering full CAS with "+pet.Pet.FullName+" ("+pet.Pet.Species+")");Idx=-1;Deadline=now.AddMinutes(3);At=now.AddSeconds(5);return false;}
      Sims3.UI.CAS.CASController c=Sims3.UI.CAS.CASController.Singleton;
      if(Idx==-1){if(c==null||c.CurrentState.mTopState!=Sims3.UI.CAS.CASTopState.CreateAPet){if(now>Deadline){Issue("CAS never reached Create a Pet: "+Now());return true;}At=now.AddSeconds(1);return false;}
       Log("PET_CAS; ready "+Now());Idx=0;At=now.AddSeconds(15);return false;}
      if(Idx>0)Log("UI_BENCH_RESULT; pet_cas_"+Seq[Idx-1].Split(':')[2]+"(state="+Now()+")");
      if(Idx>=Seq.Length)return true;
      string[] a=Seq[Idx].Split(':');uint id=uint.Parse(a[0]);WindowBase b=Find(Root(),id,0);
      if(b==null)Issue("control "+id+" ("+a[1+1]+") not visible");else{WindowBase target=b;Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{try{Tour.Fire(target,678582774u,0);}catch(Exception ex){Log("PET_CAS; click failed: "+ex.Message);}})));Log("PET_CAS; step="+a[2]+"; click="+id+"; type="+b.GetType().Name);}
      Idx++;At=now.AddSeconds(double.Parse(a[1],System.Globalization.CultureInfo.InvariantCulture));return false;
     }catch(ResetException){throw;}catch(Exception ex){Issue("step "+Idx+": "+ex.GetType().Name+": "+ex.Message);Idx++;At=now.AddSeconds(2);return Idx>Seq.Length;}
    }
    public void Report(){R.Ok=Issues.Length==0;R.Detail+="pet_cas="+(R.Ok?"PASS":"FAIL("+Issues+")")+"; ";Log("PET_CAS_REPORT; ok="+R.Ok+"; "+Issues);}
   }
   // Opens the salon, hair colour, clothing purchase, style and uniform windows in turn and drives them with
   // synthetic clicks (Tour.Fire: our Hook handlers ignore the button id), logging every state for the video frames.
   // Step = window:id:seconds:label; id "open" opens the window, "op40" sets the makeup opacity slider to 40.
   public sealed class CasParity
   {
    private const uint Salon=0xd0fd4000,Colour=0xd0fd4c00,Buy=0xd0fd6000,Style=0xd0fd8000,Uniform=0xd0fd9000,ClickEvent=678582774u;
    private static readonly string[] MouseSeq={
     "salon:open:6:salon_open","salon:34:6:hats_on","salon:100:6:hat_tile","salon:37:9:design_open",
     "design:m8:3:calibrate","design:m8:3:calibrate2","design:m2b@.078,.07:6:fabric_cell1","design:m2b@.233,.07:6:fabric_cell2",
     "design:m30:7:save_material","design:m2d:9:favorite","design:m2b@.078,.07:6:fav_cell","design:m2e:7:delete_fav",
     "design:m2c:9:custom_on","design:m2c:7:custom_off","design:m23:4:wheel_tab","design:m29@.35,.3:5:wheel_click","design:m22:4:swatch_tab","design:m29@.5,.55:5:swatch_click",
     "design:m1:7:design_accept","salon:m34:5:hats_off",
     "salon:m41:6:makeup","salon:m105:7:blush_tile","salon:m36@.3,.5:6:opacity_click","salon:m4:6:page2","salon:m3:6:page1","salon:m1:9:salon_accept",
     "buy:open:7:buy_open","buy:m20:6:tops","buy:m101:6:top_tile","buy:m25:9:buy_design_open","design:m2b@.078,.07:7:buy_fabric","design:m1:7:buy_design_accept","buy:m32:6:add_cart","buy:m2:6:buy_cancel"};
    private string[] Seq;private readonly bool Mouse;private bool TilesOnly;
    private static readonly string[] TilesSeq={
     "buy:open:7:buy_open","buy:20:6:buy_tops","buy:4:5:buy_tops2","buy:3:5:buy_tops1","buy:101:6:buy_tile","buy:25:8:buy_design","design:pick:5:buy_recolour","design:1:7:buy_design_accept","buy:32:5:buy_add","buy:41:7:buy_male","buy:40:7:buy_female","buy:102:6:buy_tile2","buy:22:7:buy_outfits","buy:21:7:buy_bottoms","buy:23:7:buy_shoes","buy:24:7:buy_accessories","buy:2:6:buy_cancel",
     "style:open:7:style_open","style:20:6:style_tops","style:22:6:style_outfits","style:2:6:style_cancel",
     "uniform:open:7:uniform_open","uniform:20:6:uniform_tops","uniform:103:7:uniform_tile","uniform:25:8:uniform_design","design:pick:5:uniform_recolour","design:1:7:uniform_design_accept","uniform:21:6:uniform_bottoms","uniform:2:6:uniform_cancel",
     "salon:open:6:salon_open","salon:42:6:glasses","salon:101:7:glasses_tile","salon:37:8:salon_design","design:pick:5:salon_recolour","design:1:7:salon_design_accept","salon:40:6:hair","salon:34:6:hats_on","salon:100:6:hat_tile","salon:41:6:makeup","salon:43:6:costume","salon:2:6:salon_cancel"};
    public void Tiles(){Seq=TilesSeq;TilesOnly=true;}
    // A visible tile after an empty slot is a hole; a visible tile without an image drew nothing.
    private void CheckTiles(WindowBase w,string kind,string step)
    {uint b=BaseOf(kind);bool gap=false;string holes="",blank="";for(uint n=0;n<12;n++){if(!Tour.Vis(w,b,0x100+n)){gap=true;continue;}if(gap)holes+=" "+n;Window p=Tour.Get(w,b,0x120+n)as Window;ImageDrawable d=p==null?null:p.Drawable as ImageDrawable;if(d==null||d.Image==null)blank+=" "+n;}
     Log("CAS_TILES; "+step+"; holes="+holes+"; blank="+blank);if(holes.Length>0)Issue(step+" holes at"+holes);if(blank.Length>0)Issue(step+" tiles without picture"+blank);}
    private static readonly string[] TourSeq={
     "salon:open:6:salon_open","salon:101:6:hair_tile","salon:34:6:hats_on","salon:100:6:hat_tile","salon:37:8:design_open","design:60:12:design_fabrics","design:60:4:design_colour1","design:23:4:design_wheel","design:22:4:design_swatches","design:1:6:design_accept","salon:34:6:hats_off","salon:102:6:hair_tile2",
     "salon:35:7:colour_open","colour:25:4:highlights","colour:23:4:wheel_tab","colour:26:4:roots","colour:22:4:swatch_tab","colour:1:6:colour_accept",
     "salon:41:6:makeup","salon:30:5:zone_liner","salon:32:5:zone_back_blush","salon:105:7:blush_tile","salon:op40:7:opacity40","salon:4:5:page2","salon:42:6:glasses","salon:44:6:eyebrows","salon:40:6:hair_back","salon:1:8:salon_accept",
     "buy:open:7:buy_open","buy:24:7:accessories","buy:100:6:acc_tile","buy:4:6:acc_page2","buy:20:6:tops","buy:101:6:top_tile","buy:25:8:buy_design_open","design:61:4:buy_design_colour2","design:2:6:buy_design_cancel","buy:2:6:buy_cancel",
     "style:open:7:style_open","style:24:7:style_accessories","style:22:6:style_outfits","style:2:6:style_cancel",
     "uniform:open:7:uniform_open","uniform:40:7:uniform_hair","uniform:4:6:uniform_hair_page2","uniform:41:6:uniform_everyday","uniform:20:6:uniform_tops","uniform:25:8:uniform_design_open","design:1:6:uniform_design_accept","uniform:2:6:uniform_cancel"};
    private readonly Dictionary<string,bool> Pressed=new Dictionary<string,bool>();private readonly ScenarioResult R;private Sim Leader;private int Idx;private string Issues="",Error;private DateTime At,Deadline;private bool Waiting;private int Closed;
    public CasParity(ScenarioResult r):this(r,false){}
    public CasParity(ScenarioResult r,bool mouse){R=r;Mouse=mouse;Seq=mouse?MouseSeq:TourSeq;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; cas_parity: "+s);}
    private static uint BaseOf(string w){return w=="design"?0xd0fd5000u:w=="salon"?Salon:w=="colour"?Colour:w=="buy"?Buy:w=="style"?Style:Uniform;}
    private static uint Probe(string w){return w=="salon"?0x50u:w=="colour"||w=="design"?0x29u:0x800u;}
    private static WindowBase Win(string w){return Tour.Modal(BaseOf(w),Probe(w));}
    private void Catalogs()
    {
     SimDescription d=Leader.SimDescription;List<ResourceKey> worn=new List<ResourceKey>();foreach(CASPart p in Leader.CurrentOutfit.Parts)worn.Add(p.Key);
     List<ClothingGarment> hair=EmployeeUniforms.Catalog(d,ClothingCategory.Everyday,BodyTypes.Hair,false,true,worn),hats=EmployeeUniforms.Catalog(d,ClothingCategory.Everyday,BodyTypes.Hair,true,true,worn),uni=EmployeeUniforms.Catalog(d,ClothingCategory.Everyday,BodyTypes.Hair);
     Dictionary<ResourceKey,bool> parts=new Dictionary<ResourceKey,bool>();int hidden=0,hatInHair=0,notHat=0,notDefault=0;
     foreach(ClothingGarment g in hair){parts[g.Part]=true;CASPart p=new CASPart(g.Part);if(((uint)p.CategoryFlags&0x1000000)!=0&&!worn.Contains(g.Part)&&((uint)p.CategoryFlags&0x400)==0)hidden++;if(ClothingCollection.IsHat(p))hatInHair++;if(g.PresetIndex!=ClothingCollection.DefaultDesign)notDefault++;}
     foreach(ClothingGarment g in hats)if(!ClothingCollection.IsHat(new CASPart(g.Part)))notHat++;
     List<ClothingGarment> tops=ClothingCollection.Catalog(d.AgeGenderSpecies,ClothingCategory.Everyday,BodyTypes.UpperBody,d);int hiddenTops=0;foreach(ClothingGarment g in tops)if(((uint)new CASPart(g.Part).CategoryFlags&0x1000000)!=0)hiddenTops++;
     foreach(CASPart p in Leader.CurrentOutfit.Parts)if(p.BodyType==BodyTypes.Blush||p.BodyType==BodyTypes.EyeLiner||p.BodyType==BodyTypes.EyeShadow||p.BodyType==BodyTypes.Lipstick){string pr=Leader.CurrentOutfit.GetPartPreset(p.Key)??"<null>";Log("CAS_PARITY_MAKEUP; body="+p.BodyType+"; opacity="+SalonAppearanceDialog.Opacity(pr)+"; preset="+pr.Substring(0,Math.Min(500,pr.Length)).Replace('<','[').Replace('>',']'));}
     foreach(BodyTypes mb in new BodyTypes[]{BodyTypes.Blush,BodyTypes.Lipstick}){List<ClothingGarment> mk=EmployeeUniforms.Catalog(d,ClothingCategory.Everyday,mb,null,true,worn);if(mk.Count==0){Issue("no "+mb+" designs");continue;}ClothingGarment mg=mk[Math.Min(5,mk.Count-1)];string pr=mg.PresetIndex!=ClothingCollection.DefaultDesign&&Sims3.SimIFace.CAS.CASUtils.PartDataNumPresets(mg.Part)>0?Sims3.SimIFace.CAS.CASUtils.PartDataGetPreset(mg.Part,mg.PresetIndex):Sims3.SimIFace.CAS.CASUtils.PartDataGetDefaultPreset(mg.Part),w=SalonAppearanceDialog.WithOpacity(pr,.4f),c=ClothingCollection.CanonicalPreset(w);float a=SalonAppearanceDialog.Opacity(pr),b=SalonAppearanceDialog.Opacity(w),k=SalonAppearanceDialog.Opacity(c);Log("CAS_PARITY_OPACITY; body="+mb+"; rows="+mk.Count+"; base="+a+"; with40="+b+"; canonical="+k+"; preset="+(pr??"<null>").Substring(0,Math.Min(400,(pr??"").Length)).Replace('<','[').Replace('>',']'));if(a<0||Math.Abs(b-.4f)>.01f||Math.Abs(k-.4f)>.01f)Issue(mb+" opacity round trip failed");}
     foreach(KeyValuePair<string,List<ClothingGarment>> set in new KeyValuePair<string,List<ClothingGarment>>[]{new KeyValuePair<string,List<ClothingGarment>>("top",ClothingCollection.Catalog(d.AgeGenderSpecies,ClothingCategory.Everyday,BodyTypes.UpperBody,d)),new KeyValuePair<string,List<ClothingGarment>>("hat",hats),new KeyValuePair<string,List<ClothingGarment>>("necklace",ClothingCollection.Catalog(d.AgeGenderSpecies,ClothingCategory.Everyday,BodyTypes.Necklace,d))}){
      int editable=0,checkedRows=0;for(int i=0;i<set.Value.Count&&checkedRows<6;i+=Math.Max(1,set.Value.Count/6)){ClothingGarment cg=set.Value[i];checkedRows++;string pr=cg.PresetIndex!=ClothingCollection.DefaultDesign&&Sims3.SimIFace.CAS.CASUtils.PartDataNumPresets(cg.Part)>0?Sims3.SimIFace.CAS.CASUtils.PartDataGetPreset(cg.Part,cg.PresetIndex):Sims3.SimIFace.CAS.CASUtils.PartDataGetDefaultPreset(cg.Part);
       try{bool ed=SalonAppearanceDialog.DesignColorDialog.Editable(pr);if(!ed){Log("CAS_DESIGN; "+set.Key+"["+i+"] editable=False");continue;}editable++;int[] shape=SalonAppearanceDialog.DesignColorDialog.Shape(pr);string re=SalonAppearanceDialog.DesignColorDialog.Recolour(pr,0,0,new Vector3(.9f,.1f,.1f));Vector3 back=re==null?new Vector3(-1,-1,-1):SalonAppearanceDialog.DesignColorDialog.ColourOf(ClothingCollection.CanonicalPreset(re),0,0);
        Log("CAS_DESIGN; "+set.Key+"["+i+"] materials="+string.Join("/",Array.ConvertAll(shape,x=>x.ToString()))+"; recoloured="+(re!=null)+"; back="+back.x.ToString("0.00")+","+back.y.ToString("0.00")+","+back.z.ToString("0.00")+"; len="+(pr??"").Length+"->"+(re??"").Length);
        if(re==null||Math.Abs(back.x-.9f)>.02f||Math.Abs(back.y-.1f)>.02f)Issue(set.Key+" recolour round trip failed");
        string fabric,fabricBack;string rf=SalonAppearanceDialog.DesignColorDialog.Refabric(pr,0,out fabric,out fabricBack);bool still=rf!=null&&SalonAppearanceDialog.DesignColorDialog.Editable(ClothingCollection.CanonicalPreset(rf));
        Log("CAS_FABRIC; "+set.Key+"["+i+"] fabric="+fabric+"; back="+fabricBack+"; editable="+still+"; len="+(rf??"").Length);if(rf==null||fabric==null||fabric!=fabricBack)Issue(set.Key+" fabric round trip failed");}
       catch(ResetException){throw;}catch(Exception ex){Issue(set.Key+" recolour threw: "+ex.Message);}}
      Log("CAS_DESIGN_SUMMARY; "+set.Key+" editable="+editable+"/"+checkedRows);}
     Log("CAS_PARITY_CATALOG; hair="+hair.Count+"; distinct="+parts.Count+"; notDefault="+notDefault+"; hiddenShown="+hidden+"; hatsInHair="+hatInHair+"; hats="+hats.Count+"; hatsNotHat="+notHat+"; uniformHair="+uni.Count+"; tops="+tops.Count+"; hiddenTops="+hiddenTops);
     if(parts.Count!=hair.Count)Issue("duplicate hairstyles: "+hair.Count+" tiles for "+parts.Count+" styles");if(notDefault>0)Issue(notDefault+" hair tiles not on the default design");if(hidden>0)Issue(hidden+" CAS-hidden hairstyles listed");if(hatInHair>0)Issue(hatInHair+" hats among hairstyles");if(notHat>0)Issue(notHat+" non-hats among hats");if(hiddenTops>0)Issue(hiddenTops+" CAS-hidden tops in the store");
    }
    private void Open(string w)
    {
     Closed=0;Deadline=DateTime.UtcNow.AddSeconds(90);
     if(w=="salon")Bootstrap.Defer(delegate{bool c=false;SalonAppearance.Selection s=null;try{s=SalonAppearanceDialog.Show(Leader,out c);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}Closed=1;Log("CAS_PARITY_CLOSED; salon accepted="+(s!=null)+"; error="+(Error??"-"));if(s!=null)s.Dispose();});
     else if(w=="buy")Bootstrap.Defer(delegate{ClothingParcel parcel=null;bool ok=false;try{parcel=ClothingActions.Parcel();ok=ClothingCollectionDialog.ChoosePurchase(Leader,Leader.SimDescription,parcel,5,100000,60,false);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}Closed=1;Log("CAS_PARITY_CLOSED; buy accepted="+ok+"; error="+(Error??"-"));try{if(parcel!=null&&!parcel.HasBeenDestroyed)parcel.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("CAS_PARITY_TEARDOWN; "+ex.Message);}});
     else if(w=="style")Bootstrap.Defer(delegate{ClothingOutfitLine line=null;try{line=ClothingCollectionDialog.Choose(Leader,Leader.SimDescription,ClothingCategory.Everyday,false);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}Closed=1;Log("CAS_PARITY_CLOSED; style line="+(line!=null)+"; error="+(Error??"-"));try{if(line!=null)ClothingOutfits.Release(line);}catch(ResetException){throw;}catch(Exception ex){Log("CAS_PARITY_TEARDOWN; "+ex.Message);}});
     else{BusinessData b=new BusinessData{Kind=BusinessKind.Retail,Name="Banco de uniformes"};StaffData e=new StaffData{SimId=Leader.SimDescription.SimDescriptionId};Bootstrap.Defer(delegate{BusinessUniformData u=null;try{u=BusinessUniformDialog.Show(Leader,Leader,b,e);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}Closed=1;Log("CAS_PARITY_CLOSED; uniform returned="+(u!=null)+"; error="+(Error??"-"));});}
    }
    private static string State(WindowBase w,string kind)
    {
     uint b=BaseOf(kind);System.Text.StringBuilder s=new System.Text.StringBuilder();int tiles=0;string sel="";
     for(uint n=0;n<12;n++){if(Tour.Vis(w,b,0x100+n))tiles++;if(Tour.Sel(w,b,0x100+n))sel+=(sel.Length>0?",":"")+n;}
     s.Append("heading="+Tour.Cap(w,b,7)+"; page="+(kind=="buy"||kind=="style"?Tour.Cap(w,b,0x61):Tour.Cap(w,b,6))+"; tiles="+tiles+"; selected="+sel);
     if(kind=="salon"){Slider o=Tour.Get(w,b,0x36)as Slider;s.Append("; zone="+Tour.Cap(w,b,0x33)+"; hats="+Tour.Vis(w,b,0x34)+"/"+Tour.Sel(w,b,0x34)+"; colour="+Tour.Vis(w,b,0x35)+"/"+Tour.Sel(w,b,0x35)+"; opacity="+(o==null?"<none>":o.Visible+"/"+o.Enabled+"/"+o.Value));}
     if(kind=="design"){s.Length=0;s.Append("fabricApplied="+SalonAppearanceDialog.DesignColorDialog.LastFabricApplied+"; saved="+SalonAppearanceDialog.DesignColorDialog.SavedShown+"; savedKeys="+SalonAppearanceDialog.DesignColorDialog.SavedKeys.Count+"; colourChanges="+SalonAppearanceDialog.DesignColorDialog.ColourChanges+"; customFilter="+SalonAppearanceDialog.DesignColorDialog.CustomFilter+"; delete="+SalonAppearanceDialog.DesignColorDialog.DeleteEnabled+"; cursor="+Tour.Cursor()+"; ");s.Append("title="+Tour.Cap(w,b,8));string m="",cl="";for(uint n=0;n<4;n++){m+=Tour.Sel(w,b,0x50+n)?"S":Tour.Vis(w,b,0x50+n)?"o":"-";cl+=Tour.Sel(w,b,0x60+n)?"S":Tour.Vis(w,b,0x60+n)?"o":"-";}s.Append("; materials="+m+"; colours="+cl+"; swatches="+Tour.Sel(w,b,0x22)+"; wheel="+Tour.Sel(w,b,0x23)+"; fabricCategory="+SalonAppearanceDialog.DesignColorDialog.FabricCategory+"; fabrics="+SalonAppearanceDialog.DesignColorDialog.FabricsShown+"; combo="+Tour.Vis(w,b,0x2a)+"; grid="+Tour.Vis(w,b,0x2b));}
     if(kind=="colour"){s.Length=0;s.Append("title="+Tour.Cap(w,b,8));for(uint n=0;n<4;n++)s.Append("; ch"+n+"="+Tour.Sel(w,b,0x24+n)+"/"+(Tour.Get(w,b,0x44+n)==null?"-":Tour.Get(w,b,0x44+n).ShadeColor.ARGB.ToString("X8")));s.Append("; swatches="+Tour.Sel(w,b,0x22)+"; wheel="+Tour.Sel(w,b,0x23));}
     if(kind=="buy"||kind=="style"){string tabs="";for(uint n=0;n<5;n++)tabs+=Tour.Sel(w,b,0x20+n)?"1":Tour.Vis(w,b,0x20+n)?"0":"-";s.Append("; tabs="+tabs);}
     return s.ToString();
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(Leader==null){Leader=Sim.ActiveActor;if(Leader==null){Issue("no active Sim");return true;}sKeepModal=now.AddMinutes(20);if(!Mouse&&!TilesOnly)try{Catalogs();}catch(ResetException){throw;}catch(Exception ex){Issue("catalog check failed: "+ex.Message);}}
     if(Idx>0){string[] last=Seq[Idx-1].Split(':');if(last[3].StartsWith("calibrate"))Tour.Calibrate();WindowBase lw=Win(last[0]);Log("UI_BENCH_RESULT; cas_"+last[3]+"("+(lw==null?"<window closed>":State(lw,last[0]))+")");if(TilesOnly&&lw!=null&&last[0]!="design"&&last[0]!="colour")CheckTiles(lw,last[0],last[3]);}
     if(Idx>=Seq.Length){sKeepModal=DateTime.MinValue;return true;}
     string[] a=Seq[Idx].Split(':');
     if(a[1]=="open"){if(!Waiting){Error=null;Open(a[0]);Waiting=true;At=now.AddSeconds(2);return false;}
      WindowBase ow=Win(a[0]);if(ow==null){if(Closed==1||now>Deadline){Issue(a[0]+" window never opened"+(Error!=null?": "+Error:""));Waiting=false;Idx++;while(Idx<Seq.Length&&Seq[Idx].Split(':')[0]==a[0])Idx++;}At=now.AddSeconds(1);return false;}
      Waiting=false;Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));return false;}
     WindowBase w=Win(a[0]);if(w==null){Issue("step "+a[3]+": window "+a[0]+" not open"+(Error!=null?": "+Error:""));Idx++;At=now.AddSeconds(1);return false;}
     uint bs=BaseOf(a[0]);
     if(a[1]=="pick"){ColorPicker cp=Tour.Get(w,bs,0x29)as ColorPicker;int before=SalonAppearanceDialog.DesignColorDialog.ColourChanges;if(cp!=null){FieldInfo ev=typeof(ColorPicker).GetField("ColorChanged",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);ColorPicker.ColorChangedHandler raise=ev==null?null:ev.GetValue(cp)as ColorPicker.ColorChangedHandler;if(raise!=null)raise(new Vector3(1f,0f,.9f));}if(SalonAppearanceDialog.DesignColorDialog.ColourChanges==before)Issue(a[3]+": the picker did not change the colour");}
     else if(a[1].StartsWith("m")){string[] at=a[1].Substring(1).Split('@');WindowBase c=Tour.Get(w,bs,Convert.ToUInt32(at[0],16));
      if(c==null||!c.Visible)Issue("control 0x"+at[0]+" ("+a[3]+") not visible for the real mouse");else if(!c.Enabled&&!(c is Text))Issue("control 0x"+at[0]+" ("+a[3]+") disabled");
      else if(at.Length>1){string[] f=at[1].Split(',');Tour.MouseAskAt(c,a[3],float.Parse(f[0],System.Globalization.CultureInfo.InvariantCulture),float.Parse(f[1],System.Globalization.CultureInfo.InvariantCulture));}else Tour.MouseAsk(c,a[3]);}
     else if(a[1].StartsWith("op")){Slider o=Tour.Get(w,bs,0x36)as Slider;if(o==null||!o.Visible||!o.Enabled)Issue("opacity slider not usable");else o.Value=int.Parse(a[1].Substring(2));}
     else{WindowBase c=Tour.Get(w,bs,Convert.ToUInt32(a[1],16));if(c==null||!c.Visible)Issue("control 0x"+a[1]+" ("+a[3]+") missing or hidden");else if(a[1]=="25"||a[1]=="37"){foreach(string k in new List<string>(Pressed.Keys))if(k.StartsWith("design"))Pressed.Remove(k);Pressed[a[0]+a[1]]=true;Tour.Fire(c,ClickEvent,0);}else if(Pressed.ContainsKey(a[0]+a[1])){Log("CAS_PARITY_REPRESS; "+a[3]);Tour.Fire(c,6u,(int)MouseKeys.kMouseLeft);Tour.Fire(c,7u,(int)MouseKeys.kMouseLeft);}else{Pressed[a[0]+a[1]]=true;Tour.Fire(c,ClickEvent,0);}}
     Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));return false;
    }
    public void Report(){
     // Materials this run saved stay out of the player's CAS files.
     foreach(ResourceKey k in SalonAppearanceDialog.DesignColorDialog.SavedKeys)try{if(ObjectDesigner.IsUserColorInfoPreset(k)){Sims3.Metadata.ColorInfo.DeletePreset(k);Log("CAS_MOUSE_CLEANUP; deleted="+k);}}catch(ResetException){throw;}catch(Exception ex){Log("CAS_MOUSE_CLEANUP; "+ex.Message);}
     bool ok=Issues.Length==0&&Error==null;Log("UI_BENCH_REPORT; "+(Mouse?"cas_mouse":"cas_parity")+" ok="+ok+"; "+Issues);R.Ok=ok;R.Detail+=ok?"cas_parity ok; ":"cas_parity="+Issues+"; ";}
   }
   // ------------------------------------------------------------ 0.38.7 native "Cambiar apariencia" window
   public void SalonNativeScenario(ScenarioResult r)
   {
    SalonNative s=new SalonNative(r);
    Add("salon_native_open",delegate{return s.Open();});
    Add("salon_native_tour",delegate{return s.Run();});
    Do("salon_native_report",delegate{s.Report();});
   }
   // The active Sim opens SalonAppearanceDialog (native layout since 0.38.7) from a
   // task, as SalonService does. Every control is clicked with the real OS mouse (tools/bench_mouse.py)
   // and checked with a probe read before the click and after its wait (sel = ends selected, uns = ends
   // unselected, others must change; a trailing '?' skips a hidden/disabled control); then accept.
   public sealed class SalonNative
   {
    private const uint Base=0xd0fd4000;
    private static readonly string[] Seq={"m:8:3:calibrate","m:8:3:calibrate2",
     "m:101:7:hair_tile:sel.101","m:4:6:page2:cap.6?","m:3:6:page1:cap.6?","m:81:8:dye_brown:sel.81","m:83:8:dye_red:sel.83",
     "m:72:4:rotate_left:cam.yaw","m:72:4:rotate_left2:cam.yaw","m:73:4:rotate_right:cam.yaw","m:71:5:body:cam.mode","m:70:5:face:cam.mode",
     "m:41:7:makeup:cap.7","m:30:6:zone_next:cap.33","m:30:6:zone_next2:cap.33","m:32:6:zone_prev:cap.33","m:100:7:makeup_tile:sel.100?","m:31:7:remove:uns.100?",
     "m:42:7:glasses:cap.7","m:101:7:glasses_tile:sel.101?","m:43:7:costume:cap.7","m:44:7:eyebrows:cap.7","m:101:7:brow_tile:sel.101?",
     "m:45:7:body_hair:cap.7","m:30:6:zone_body:cap.33","m:46:7:beard:cap.7","m:40:7:hair:cap.7","m:1:4:accept"};
    private readonly ScenarioResult R;private Sim Leader;private int Idx;private string Before,Issues="",Error;private DateTime At,Deadline;private bool Opened,Closed,Accepted;
    public SalonNative(ScenarioResult r){R=r;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; salon: "+s);}
    private static WindowBase Win(){return Tour.Modal(Base,0x50);}
    public bool Open()
    {
     DateTime now=DateTime.UtcNow;
     if(Leader==null){
      Leader=Sim.ActiveActor;if(Leader==null){Issue("no active Sim");return true;}
      string why=SalonAppearance.EligibilityFailure(Leader,true);if(why!=null){Issue("active Sim not eligible: "+why);return true;}
      sKeepModal=now.AddMinutes(10);Deadline=now.AddSeconds(90);
      Bootstrap.Defer(delegate{bool cancelled=false;SalonAppearance.Selection s=null;try{s=SalonAppearanceDialog.Show(Leader,out cancelled);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}
       Accepted=s!=null;Closed=true;Log("UI_BENCH_SALON_CLOSED; accepted="+Accepted+"; cancelled="+cancelled+"; error="+(Error??"-"));if(s!=null)s.Dispose();});
      Log("UI_BENCH_SALON_OPEN; sim="+Leader.FullName);At=now.AddSeconds(2);return false;}
     if(now<At)return false;
     WindowBase w=Win();
     if(w!=null){Opened=true;Log("UI_BENCH_RESULT; salon_open(text="+Tour.Dump(w,Base)+")");At=now.AddSeconds(5);return true;}
     if(Closed||now>Deadline){Issue("native salon window never opened"+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     At=now.AddSeconds(1);return false;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(!Opened)return true;if(now<At)return false;WindowBase w=Win();
     if(Idx>0){string[] last=Seq[Idx-1].Split(':');
      if(last[3].StartsWith("calibrate"))Tour.Calibrate();
      if(last.Length>4&&Before!=null&&w!=null){string after=Probe(w,last[4]),k=last[4].Substring(0,3);bool ok=k=="sel"?after=="True":k=="uns"?after=="False":after!=Before;
       Log("UI_BENCH_FUNC; "+last[3]+"; probe="+last[4]+"; before="+Before+"; after="+after+"; ok="+ok);if(!ok)Issue("button "+last[3]+" had no effect ("+last[4]+": "+Before+" -> "+after+")");}
      if(w!=null)Log("UI_BENCH_RESULT; salon_"+last[3]+"(heading="+Tour.Cap(w,Base,7)+"; zone="+Tour.Cap(w,Base,0x33)+"/"+Tour.Vis(w,Base,0x33)+"; page="+Tour.Cap(w,Base,6)+"; tabs="+Tabs(w)+"; dyes="+Tour.Vis(w,Base,0x80)+"; accept="+Tour.On(w,Base,1)+"; text="+Tour.Dump(w,Base)+")");}
     if(Idx>=Seq.Length){
      if(!Closed&&now<Deadline){At=now.AddSeconds(1);return false;}
      if(!Closed)Issue("window still open after accept");else if(!Accepted)Issue("accept returned no selection"+(Error!=null?": "+Error:""));
      sKeepModal=DateTime.MinValue;return true;}
     if(w==null){Issue("window closed during step "+Idx+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     string[] a=Seq[Idx].Split(':');uint id=Convert.ToUInt32(a[1],16);Before=null;WindowBase c=Tour.Get(w,Base,id);
     if(a.Length>4){if(a[4].EndsWith("?")&&(c==null||!c.Visible||!c.Enabled)){Log("UI_BENCH_FUNC; "+a[3]+"; skipped (control disabled or hidden)");Idx++;At=now.AddSeconds(1);return false;}Before=Probe(w,a[4]);}
     if(c==null||!c.Visible)Issue("control 0x"+a[1]+" ("+a[3]+") not visible for the real mouse");else Tour.MouseAsk(c,a[3]);
     Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));if(Idx>=Seq.Length)Deadline=now.AddSeconds(60);return false;
    }
    private static string Probe(WindowBase w,string probe)
    {
     probe=probe.TrimEnd('?');string kind=probe.Substring(0,3),arg=probe.Substring(4);
     if(kind=="cam"){Type t=typeof(ClothingSimPreview);BindingFlags any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
      System.Collections.IList open=t.GetField("Open",any).GetValue(null)as System.Collections.IList;if(open==null||open.Count==0)return"<no preview>";object v=open[open.Count-1];
      if(arg=="mode")return Convert.ToString(t.GetField("mCamera",any).GetValue(v));return((float)t.GetField(arg=="yaw"?"mYaw":"mZoom",any).GetValue(v)).ToString("0.000");}
     WindowBase c=Tour.Get(w,Base,Convert.ToUInt32(arg,16));if(c==null)return"<none>";
     if(kind=="sel"||kind=="uns"){Button b=c as Button;return b==null?"<not a button>":b.Selected.ToString();}
     if(kind=="cap")return c.Caption;
     return"<bad probe>";
    }
    private static string Tabs(WindowBase w){string s="";for(uint n=0;n<7;n++)s+=Tour.Sel(w,Base,0x40+n)?"1":"0";return s;}
    public void Report(){bool ok=Issues.Length==0&&Opened&&Accepted;Log("UI_BENCH_REPORT; salon_native ok="+ok+"; "+Issues);R.Ok=ok;R.Detail+=ok?"salon_native ok; ":"salon_native="+Issues+"; ";}
   }
   // ------------------------------------------------------------ 0.38.8 native "Comprar ropa" window
   public void ClothingBuyNativeScenario(ScenarioResult r)
   {
    ClothingBuyNative s=new ClothingBuyNative(r);
    Add("clothing_buy_native_open",delegate{return s.Open();});
    Add("clothing_buy_native_tour",delegate{return s.Run();});
    Do("clothing_buy_native_report",delegate{s.Report();});
   }
   // The active Sim opens the clothing purchase window (ClothingCollectionDialog.ChoosePurchase, native
   // layout since 0.38.8) from a task with an out-of-world parcel (stock 5, price 60), as the store does. Every control is clicked with the real OS mouse (tools/bench_mouse.py)
   // and checked with a probe read before the click and after its wait (sel = ends selected, uns = ends
   // unselected, others must change; a trailing '?' skips a hidden/disabled control); then accept.
   public sealed class ClothingBuyNative
   {
    private const uint Base=0xd0fd6000;
    private static readonly string[] Seq={"m:8:3:calibrate","m:8:3:calibrate2",
     "m:100:7:tile_1:sel.100","m:32:5:add_1:cap.6","m:101:7:tile_2:sel.101","m:32:5:add_2:cap.6",
     "m:4:6:page2:cap.61?","m:3:6:page1:cap.61?",
     "m:72:4:rotate_left:cam.yaw","m:73:4:rotate_right:cam.yaw","m:70:5:face:cam.mode","m:71:5:body:cam.mode",
     "m:21:7:bottoms:sel.21","m:100:7:bottom_tile:sel.100?","m:23:7:shoes:sel.23","m:22:7:outfits:sel.22","m:20:7:tops:sel.20",
     "m:41:8:male:sel.41","m:40:8:female:sel.40","m:43:8:child:sel.43","m:45:8:adult:sel.45",
     "m:31:7:cart_tab:vis.33","m:100:6:cart_item:sel.100","m:33:5:remove:cap.6","m:30:7:store_tab:vis.32","m:1:4:accept"};
    private readonly ScenarioResult R;private Sim Leader;private int Idx;private string Before,Issues="",Error;private DateTime At,Deadline;private bool Opened,Closed,Accepted;private ClothingParcel Parcel;
    public ClothingBuyNative(ScenarioResult r){R=r;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; clothing_buy: "+s);}
    private static WindowBase Win(){return Tour.Modal(Base,0x50);}
    public bool Open()
    {
     DateTime now=DateTime.UtcNow;
     if(Leader==null){
      Leader=Sim.ActiveActor;if(Leader==null){Issue("no active Sim");return true;}
      sKeepModal=now.AddMinutes(10);Deadline=now.AddSeconds(90);
      Bootstrap.Defer(delegate{try{Parcel=ClothingActions.Parcel();Accepted=ClothingCollectionDialog.ChoosePurchase(Leader,Leader.SimDescription,Parcel,5,100000,60,false);}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}
       Closed=true;Log("UI_BENCH_CLOTHING_BUY_CLOSED; accepted="+Accepted+"; garments="+(Parcel==null?-1:Parcel.Quantity)+"; error="+(Error??"-"));
       try{if(Parcel!=null&&!Parcel.HasBeenDestroyed)Parcel.Destroy();}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_CLOTHING_BUY_TEARDOWN_FAIL; "+ex.Message);}});
      Log("UI_BENCH_CLOTHING_BUY_OPEN; sim="+Leader.FullName);At=now.AddSeconds(2);return false;}
     if(now<At)return false;
     WindowBase w=Win();
     if(w!=null){Opened=true;Log("UI_BENCH_RESULT; clothing_buy_open(text="+Tour.Dump(w,Base)+")");At=now.AddSeconds(5);return true;}
     if(Closed||now>Deadline){Issue("native clothing purchase window never opened"+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     At=now.AddSeconds(1);return false;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(!Opened)return true;if(now<At)return false;WindowBase w=Win();
     if(Idx>0){string[] last=Seq[Idx-1].Split(':');
      if(last[3].StartsWith("calibrate"))Tour.Calibrate();
      if(last.Length>4&&Before!=null&&w!=null){string after=Probe(w,last[4]),k=last[4].Substring(0,3);bool ok=k=="sel"?after=="True":k=="uns"?after=="False":after!=Before;
       Log("UI_BENCH_FUNC; "+last[3]+"; probe="+last[4]+"; before="+Before+"; after="+after+"; ok="+ok);if(!ok)Issue("button "+last[3]+" had no effect ("+last[4]+": "+Before+" -> "+after+")");}
      if(w!=null)Log("UI_BENCH_RESULT; clothing_buy_"+last[3]+"(cart="+Tour.Cap(w,Base,6)+"/"+Tour.Cap(w,Base,7)+"; page="+Tour.Cap(w,Base,0x61)+"; stock="+Tour.Cap(w,Base,0x82)+"; tabs="+Tabs(w)+"; add="+Tour.Vis(w,Base,0x32)+"/"+Tour.On(w,Base,0x32)+"; remove="+Tour.Vis(w,Base,0x33)+"/"+Tour.On(w,Base,0x33)+"; accept="+Tour.On(w,Base,1)+"; text="+Tour.Dump(w,Base)+")");}
     if(Idx>=Seq.Length){
      if(!Closed&&now<Deadline){At=now.AddSeconds(1);return false;}
      if(!Closed)Issue("window still open after accept");else if(!Accepted)Issue("accept returned no selection"+(Error!=null?": "+Error:""));
      sKeepModal=DateTime.MinValue;return true;}
     if(w==null){Issue("window closed during step "+Idx+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     string[] a=Seq[Idx].Split(':');uint id=Convert.ToUInt32(a[1],16);Before=null;WindowBase c=Tour.Get(w,Base,id);
     if(a.Length>4){if(a[4].EndsWith("?")&&(c==null||!c.Visible||!c.Enabled)){Log("UI_BENCH_FUNC; "+a[3]+"; skipped (control disabled or hidden)");Idx++;At=now.AddSeconds(1);return false;}Before=Probe(w,a[4]);}
     if(c==null||!c.Visible)Issue("control 0x"+a[1]+" ("+a[3]+") not visible for the real mouse");else Tour.MouseAsk(c,a[3]);
     Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));if(Idx>=Seq.Length)Deadline=now.AddSeconds(60);return false;
    }
    private static string Probe(WindowBase w,string probe)
    {
     probe=probe.TrimEnd('?');string kind=probe.Substring(0,3),arg=probe.Substring(4);
     if(kind=="cam"){Type t=typeof(ClothingSimPreview);BindingFlags any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
      System.Collections.IList open=t.GetField("Open",any).GetValue(null)as System.Collections.IList;if(open==null||open.Count==0)return"<no preview>";object v=open[open.Count-1];
      if(arg=="mode")return Convert.ToString(t.GetField("mCamera",any).GetValue(v));return((float)t.GetField(arg=="yaw"?"mYaw":"mZoom",any).GetValue(v)).ToString("0.000");}
     WindowBase c=Tour.Get(w,Base,Convert.ToUInt32(arg,16));if(c==null)return"<none>";
     if(kind=="sel"||kind=="uns"){Button b=c as Button;return b==null?"<not a button>":b.Selected.ToString();}
     if(kind=="cap")return c.Caption;
     if(kind=="vis")return c.Visible.ToString();
     return"<bad probe>";
    }
    private static string Tabs(WindowBase w){string s="";foreach(uint id in new uint[]{0x20,0x21,0x22,0x23,0x40,0x41,0x42,0x43,0x44,0x45,0x46})s+=Tour.Sel(w,Base,id)?"1":"0";return s;}
    public void Report(){bool ok=Issues.Length==0&&Opened&&Accepted;Log("UI_BENCH_REPORT; clothing_buy_native ok="+ok+"; "+Issues);R.Ok=ok;R.Detail+=ok?"clothing_buy_native ok; ":"clothing_buy_native="+Issues+"; ";}
   }
   // ------------------------------------------------------------ 0.38.9 native "Probarse ropa" / "Cambiar estilo de vestir"
   public void ClothingPickNativeScenario(ScenarioResult r,bool fitting)
   {
    ClothingPickNative s=new ClothingPickNative(r,fitting);string n=fitting?"clothing_try_native":"clothing_style_native";
    Add(n+"_open",delegate{return s.Open();});
    Add(n+"_tour",delegate{return s.Run();});
    Do(n+"_report",delegate{s.Report();});
   }
   // The active Sim opens the fitting window (ClothingCollectionDialog.Choose catalog=true, native layout
   // ClothingTry.NativeSelect) or the wardrobe window (catalog=false, ClothingStyle.NativeSelect) from a task,
   // as the rack / dresser interactions do. Every control is clicked with the real OS mouse
   // (tools/bench_mouse.py) and checked as in the purchase tour; then accept. The returned outfit line is
   // released at once (nothing is worn, bought or granted).
   public sealed class ClothingPickNative
   {
    private readonly uint Base;private readonly bool Fitting;private readonly string Name;private readonly string[] Seq;
    private static readonly string[] TrySeq={"m:8:3:calibrate","m:8:3:calibrate2",
     "m:100:6:tile_1:sel.100","m:101:6:tile_2:sel.101","m:4:6:page2:cap.61?","m:3:6:page1:cap.61?",
     "m:21:7:bottoms:sel.21","m:100:6:bottom_tile:sel.100?","m:23:7:shoes:sel.23","m:100:6:shoe_tile:sel.100?",
     "m:22:7:outfits:sel.22","m:101:6:outfit_tile:sel.101?","m:20:7:tops:sel.20","m:102:6:top_tile:sel.102?","m:1:4:accept"};
    private static readonly string[] StyleSeq={"m:8:3:calibrate","m:8:3:calibrate2",
     "m:20:7:tops:sel.20","m:100:7:top_tile:sel.100?","m:101:7:top_tile2:sel.101?","m:4:6:page2:cap.61?","m:3:6:page1:cap.61?",
     "m:72:4:rotate_left:cam.yaw","m:73:4:rotate_right:cam.yaw","m:70:5:face:cam.mode","m:71:5:body:cam.mode",
     "m:21:7:bottoms:sel.21","m:100:7:bottom_tile:sel.100?","m:23:7:shoes:sel.23","m:100:7:shoe_tile:sel.100?",
     "m:22:7:outfits:sel.22","m:100:7:outfit_tile:sel.100?","m:20:7:tops2:sel.20","m:1:4:accept"};
    private readonly ScenarioResult R;private Sim Leader;private int Idx;private string Before,Issues="",Error;private DateTime At,Deadline;private bool Opened,Closed,Accepted;
    public ClothingPickNative(ScenarioResult r,bool fitting){R=r;Fitting=fitting;Base=fitting?0xd0fd7000u:0xd0fd8000u;Name=fitting?"clothing_try":"clothing_style";Seq=fitting?TrySeq:StyleSeq;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; "+Name+": "+s);}
    private WindowBase Win(){return Tour.Modal(Base,0x800);}
    public bool Open()
    {
     DateTime now=DateTime.UtcNow;
     if(Leader==null){
      Leader=Sim.ActiveActor;if(Leader==null){Issue("no active Sim");return true;}
      sKeepModal=now.AddMinutes(10);Deadline=now.AddSeconds(90);
      Bootstrap.Defer(delegate{ClothingOutfitLine line=null;try{line=ClothingCollectionDialog.Choose(Leader,Leader.SimDescription,ClothingCategory.Everyday,Fitting);Accepted=line!=null;}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}
       Closed=true;Log("UI_BENCH_"+Name.ToUpperInvariant()+"_CLOSED; accepted="+Accepted+"; garments="+(line==null||line.Garments==null?-1:line.Garments.Count)+"; outfit="+(line!=null&&line.Outfit!=null)+"; error="+(Error??"-"));
       try{if(line!=null)ClothingOutfits.Release(line);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_"+Name.ToUpperInvariant()+"_TEARDOWN_FAIL; "+ex.Message);}});
      Log("UI_BENCH_"+Name.ToUpperInvariant()+"_OPEN; sim="+Leader.FullName);At=now.AddSeconds(2);return false;}
     if(now<At)return false;
     WindowBase w=Win();
     if(w!=null){Opened=true;Log("UI_BENCH_RESULT; "+Name+"_open(text="+Tour.Dump(w,Base)+")");At=now.AddSeconds(5);return true;}
     if(Closed||now>Deadline){Issue("native window never opened"+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     At=now.AddSeconds(1);return false;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(!Opened)return true;if(now<At)return false;WindowBase w=Win();
     if(Idx>0){string[] last=Seq[Idx-1].Split(':');
      if(last[3].StartsWith("calibrate"))Tour.Calibrate();
      if(last.Length>4&&Before!=null&&w!=null){string after=Probe(w,last[4]),k=last[4].Substring(0,3);bool ok=k=="sel"?after=="True":k=="uns"?after=="False":after!=Before;
       Log("UI_BENCH_FUNC; "+last[3]+"; probe="+last[4]+"; before="+Before+"; after="+after+"; ok="+ok);if(!ok)Issue("button "+last[3]+" had no effect ("+last[4]+": "+Before+" -> "+after+")");}
      if(w!=null)Log("UI_BENCH_RESULT; "+Name+"_"+last[3]+"(page="+Tour.Cap(w,Base,0x61)+"; tabs="+Tabs(w)+"; accept="+Tour.On(w,Base,1)+"; text="+Tour.Dump(w,Base)+")");}
     if(Idx>=Seq.Length){
      if(!Closed&&now<Deadline){At=now.AddSeconds(1);return false;}
      if(!Closed)Issue("window still open after accept");else if(!Accepted)Issue("accept returned no selection"+(Error!=null?": "+Error:""));
      sKeepModal=DateTime.MinValue;return true;}
     if(w==null){Issue("window closed during step "+Idx+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     string[] a=Seq[Idx].Split(':');uint id=Convert.ToUInt32(a[1],16);Before=null;WindowBase c=Tour.Get(w,Base,id);
     if(a.Length>4){if(a[4].EndsWith("?")&&(c==null||!c.Visible||!c.Enabled)){Log("UI_BENCH_FUNC; "+a[3]+"; skipped (control disabled or hidden)");Idx++;At=now.AddSeconds(1);return false;}Before=Probe(w,a[4]);}
     if(c==null||!c.Visible)Issue("control 0x"+a[1]+" ("+a[3]+") not visible for the real mouse");else Tour.MouseAsk(c,a[3]);
     Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));if(Idx>=Seq.Length)Deadline=now.AddSeconds(60);return false;
    }
    private string Probe(WindowBase w,string probe)
    {
     probe=probe.TrimEnd('?');string kind=probe.Substring(0,3),arg=probe.Substring(4);
     if(kind=="cam"){Type t=typeof(ClothingSimPreview);BindingFlags any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
      System.Collections.IList open=t.GetField("Open",any).GetValue(null)as System.Collections.IList;if(open==null||open.Count==0)return"<no preview>";object v=open[open.Count-1];
      if(arg=="mode")return Convert.ToString(t.GetField("mCamera",any).GetValue(v));return((float)t.GetField(arg=="yaw"?"mYaw":"mZoom",any).GetValue(v)).ToString("0.000");}
     WindowBase c=Tour.Get(w,Base,Convert.ToUInt32(arg,16));if(c==null)return"<none>";
     if(kind=="sel"||kind=="uns"){Button b=c as Button;return b==null?"<not a button>":b.Selected.ToString();}
     if(kind=="cap")return c.Caption;
     if(kind=="vis")return c.Visible.ToString();
     return"<bad probe>";
    }
    private string Tabs(WindowBase w){string s="";foreach(uint id in new uint[]{0x20,0x21,0x22,0x23})s+=Tour.Sel(w,Base,id)?"1":"0";return s;}
    public void Report(){bool ok=Issues.Length==0&&Opened&&Accepted;Log("UI_BENCH_REPORT; "+Name+"_native ok="+ok+"; "+Issues);R.Ok=ok;R.Detail+=ok?Name+"_native ok; ":Name+"_native="+Issues+"; ";}
   }
   // ------------------------------------------------------------ 0.38.11 native "Planificar uniforme de trabajo"
   public void UniformNativeScenario(ScenarioResult r)
   {
    UniformNative s=new UniformNative(r);
    Add("uniform_native_open",delegate{return s.Open();});
    Add("uniform_native_tour",delegate{return s.Run();});
    Do("uniform_native_report",delegate{s.Report();});
   }
   // The active Sim opens BusinessUniformDialog (native layout Uniform.NativeSelect) for itself as the
   // employee of a detached bench business (never registered: nothing is assigned or stored; Show answers
   // null after accept because the Sim is not a real employee, so "accepted" = the window closed after the
   // accept click without an error). Every control is clicked with the real OS mouse (tools/bench_mouse.py)
   // and checked as in the clothing tours: tiles, pages, camera, garment types, categories, save to the
   // library, create / saved tabs, a saved uniform, delete, then accept.
   public sealed class UniformNative
   {
    private const uint Base=0xd0fd9000;
    private static readonly string[] Seq={"m:8:3:calibrate","m:8:3:calibrate2",
     "m:20:7:tops:sel.20","m:100:7:top_tile:sel.100?","m:4:6:page2:cap.6?","m:3:6:page1:cap.6?",
     "m:72:4:rotate_left:cam.yaw","m:73:4:rotate_right:cam.yaw","m:70:5:detail:cam.mode","m:71:5:body:cam.mode",
     "m:21:7:bottoms:sel.21","m:101:7:bottom_tile:sel.101?","m:23:7:shoes:sel.23","m:100:7:shoe_tile:sel.100?","m:22:7:outfits:sel.22",
     "m:42:7:formal:sel.42","m:43:7:underwear:sel.43","m:44:7:sleep:sel.44","m:45:7:swim:sel.45","m:46:7:athletic:sel.46",
     "m:40:7:hair:sel.40","m:101:7:hair_tile:sel.101?","m:41:7:everyday:sel.41","m:100:7:outfit_tile:sel.100?",
     "m:32:7:save:vis.33","m:30:6:create_tab:vis.32","m:31:6:saved_tab:vis.33","m:100:7:saved_tile:sel.100?","m:33:6:delete:vis.100?",
     "m:30:6:create_tab2:vis.32","m:1:4:accept"};
    private readonly ScenarioResult R;private Sim Leader;private int Idx;private string Before,Issues="",Error;private DateTime At,Deadline;private bool Opened,Closed,Returned;
    public UniformNative(ScenarioResult r){R=r;}
    private void Issue(string s){Issues+=s+" | ";Log("UI_BENCH_ISSUE; uniform: "+s);}
    private static WindowBase Win(){return Tour.Modal(Base,0x800);}
    public bool Open()
    {
     DateTime now=DateTime.UtcNow;
     if(Leader==null){
      Leader=Sim.ActiveActor;if(Leader==null){Issue("no active Sim");return true;}
      sKeepModal=now.AddMinutes(10);Deadline=now.AddSeconds(90);
      BusinessData b=new BusinessData{Kind=BusinessKind.Retail,Name="Banco de uniformes"};StaffData e=new StaffData{SimId=Leader.SimDescription.SimDescriptionId};
      Bootstrap.Defer(delegate{BusinessUniformData u=null;try{u=BusinessUniformDialog.Show(Leader,Leader,b,e);Returned=u!=null;}catch(ResetException){throw;}catch(Exception ex){Error=ex.ToString();}
       Closed=true;Log("UI_BENCH_UNIFORM_CLOSED; returned="+Returned+"; library="+(b.Uniforms==null?0:b.Uniforms.Count)+"; error="+(Error??"-"));});
      Log("UI_BENCH_UNIFORM_OPEN; sim="+Leader.FullName);At=now.AddSeconds(2);return false;}
     if(now<At)return false;
     WindowBase w=Win();
     if(w!=null){Opened=true;Log("UI_BENCH_RESULT; uniform_open(text="+Tour.Dump(w,Base)+")");At=now.AddSeconds(5);return true;}
     if(Closed||now>Deadline){Issue("native uniform window never opened"+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     At=now.AddSeconds(1);return false;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(!Opened)return true;if(now<At)return false;WindowBase w=Win();
     if(Idx>0){string[] last=Seq[Idx-1].Split(':');
      if(last[3].StartsWith("calibrate"))Tour.Calibrate();
      if(last.Length>4&&Before!=null&&w!=null){string after=Probe(w,last[4]),k=last[4].Substring(0,3);bool ok=k=="sel"?after=="True":k=="uns"?after=="False":after!=Before;
       Log("UI_BENCH_FUNC; "+last[3]+"; probe="+last[4]+"; before="+Before+"; after="+after+"; ok="+ok);if(!ok)Issue("button "+last[3]+" had no effect ("+last[4]+": "+Before+" -> "+after+")");}
      if(w!=null)Log("UI_BENCH_RESULT; uniform_"+last[3]+"(name="+Tour.Cap(w,Base,7)+"; page="+Tour.Cap(w,Base,6)+"; tabs="+Tabs(w)+"; save="+Tour.Vis(w,Base,0x32)+"; delete="+Tour.Vis(w,Base,0x33)+"; accept="+Tour.On(w,Base,1)+"; text="+Tour.Dump(w,Base)+")");}
     if(Idx>=Seq.Length){
      if(!Closed&&now<Deadline){At=now.AddSeconds(1);return false;}
      if(!Closed)Issue("window still open after accept");else if(Error!=null)Issue("dialog error: "+Error);
      sKeepModal=DateTime.MinValue;return true;}
     if(w==null){Issue("window closed during step "+Idx+(Error!=null?": "+Error:""));sKeepModal=DateTime.MinValue;return true;}
     string[] a=Seq[Idx].Split(':');uint id=Convert.ToUInt32(a[1],16);Before=null;WindowBase c=Tour.Get(w,Base,id);
     if(a.Length>4){if(a[4].EndsWith("?")&&(c==null||!c.Visible||!c.Enabled)){Log("UI_BENCH_FUNC; "+a[3]+"; skipped (control disabled or hidden)");Idx++;At=now.AddSeconds(1);return false;}Before=Probe(w,a[4]);}
     if(c==null||!c.Visible)Issue("control 0x"+a[1]+" ("+a[3]+") not visible for the real mouse");else Tour.MouseAsk(c,a[3]);
     Idx++;At=now.AddSeconds(double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));if(Idx>=Seq.Length)Deadline=now.AddSeconds(60);return false;
    }
    private static string Probe(WindowBase w,string probe)
    {
     probe=probe.TrimEnd('?');string kind=probe.Substring(0,3),arg=probe.Substring(4);
     if(kind=="cam"){Type t=typeof(ClothingSimPreview);BindingFlags any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
      System.Collections.IList open=t.GetField("Open",any).GetValue(null)as System.Collections.IList;if(open==null||open.Count==0)return"<no preview>";object v=open[open.Count-1];
      if(arg=="mode")return Convert.ToString(t.GetField("mCamera",any).GetValue(v));return((float)t.GetField(arg=="yaw"?"mYaw":"mZoom",any).GetValue(v)).ToString("0.000");}
     WindowBase c=Tour.Get(w,Base,Convert.ToUInt32(arg,16));if(c==null)return"<none>";
     if(kind=="sel"||kind=="uns"){Button b=c as Button;return b==null?"<not a button>":b.Selected.ToString();}
     if(kind=="cap")return c.Caption;
     if(kind=="vis")return c.Visible.ToString();
     return"<bad probe>";
    }
    private static string Tabs(WindowBase w){string s="";foreach(uint id in new uint[]{0x20,0x21,0x22,0x23,0x40,0x41,0x42,0x43,0x44,0x45,0x46})s+=Tour.Sel(w,Base,id)?"1":"0";return s;}
    public void Report(){bool ok=Issues.Length==0&&Opened&&Closed&&Error==null;Log("UI_BENCH_REPORT; uniform_native ok="+ok+"; "+Issues);R.Ok=ok;R.Detail+=ok?"uniform_native ok; ":"uniform_native="+Issues+"; ";}
   }
   // ------------------------------------------------------------ 0.38 weekly business hours
   public void ScheduleScenario(ScenarioResult r)
   {
    Hours h=new Hours(this,r);
    Add("schedule_build",delegate{return h.Build();});
    Add("schedule_dialog",delegate{return h.Dialog();});
    Add("schedule_run",delegate{return h.Run();});
    Do("schedule_report",delegate{h.Report();});
   }
   // "Negocio... > Horario del negocio" (0.38.0): the owner opens the dialog through the real
   // pie-menu definition; the bench clicks its controls with UIManager.ProcessEvent (the native
   // click path) and accepts. Then the clock runs: staff are summoned 30 minutes before opening,
   // the business opens by itself, closes at the end of the window and the staff go home.
   public sealed class Hours
   {
    private const uint Base=0xD0FBD000;private const uint ClickEvent=678582774u;
    private static readonly int[] Order={1,2,3,4,5,6,0};
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign;
    private readonly List<string> Results=new List<string>();private int OwnedStart=-1,Step,Weekday,OpenMin,CloseMin;private bool Failed,DialogOk,SawEarly,SawArrive,SawOpen,SawClose,SawDismiss;
    private DateTime At,Deadline,NextLog;private long OpenAt;private string Before="";
    public Hours(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="schedule="+why+"; ";Log("SCHEDULE_BENCH_FAIL; "+why);sKeepModal=DateTime.MinValue;return true;}
    private void Note(string s){Results.Add(s);Log("SCHEDULE_BENCH_RESULT; "+s);}
    private static int Row(int weekday){for(int r=0;r<7;r++)if(Order[r]==weekday)return r;return 0;}
    private static WindowBase Ours(){WindowBase w=UIManager.GetModalWindow();return w!=null&&w.Visible&&w.GetChildByID(Base+0x10,true)!=null?w:null;}
    private static string Cap(WindowBase w,uint id){WindowBase c=w==null?null:w.GetChildByID(Base+id,true);return c==null?"<none>":c.Caption;}
    private static bool Vis(WindowBase w,uint id){WindowBase c=w==null?null:w.GetChildByID(Base+id,true);return c!=null&&c.Visible;}
    private static bool Click(WindowBase w,uint id)
    {
     Button b=w==null?null:w.GetChildByID(Base+id,true)as Button;if(b==null||!b.Visible)return false;
     Tour.Fire(b,ClickEvent,0);Log("SCHEDULE_BENCH_CLICK; id=0x"+id.ToString("x2"));return true;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("schedule");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("SCHEDULE_BENCH_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("SCHEDULE_BENCH_SIGN_FAIL; "+ex.Message);}
     if(o!=null){F.Owned.Add(o);o.SetForward(fw);if(GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(c+fw*Math.Min(hf-1.5f,4f)),false)){o.SetForward(fw);o.AddToWorld();Sign=o;}}
     if(Leader.LotCurrent!=Home)Massage.Move(Leader,c-rt*1.5f);
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda con horario");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Restock,StaffJob.Clean});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     for(int i=0;i<Staff.Hired.Count;i++){StaffData e=B.Employee(Staff.Hired[i]);if(e!=null){e.Job=Staff.JobOf(i);e.Unassigned=false;}}
     Market.SetOpen(B,false);Market.DismissStaff(B);
     // Today's test window starts at least 45 sim minutes from now and lasts one hour; the day
     // before and the day after are days off, the one after that runs overnight (20:00-02:00).
     long now=(long)Math.Floor(Bootstrap.Now);OpenAt=((now+45+29)/30)*30;Weekday=(int)((OpenAt/1440)%7);OpenMin=(int)(OpenAt%1440);CloseMin=(OpenMin+60)%1440;
     List<BusinessDayHours> week=new List<BusinessDayHours>();for(int d=0;d<7;d++)week.Add(new BusinessDayHours(false,540,1080));
     week[Weekday]=new BusinessDayHours(false,OpenMin,CloseMin);week[(Weekday+6)%7].Closed=true;week[(Weekday+1)%7].Closed=true;week[(Weekday+2)%7]=new BusinessDayHours(false,1200,120);
     BusinessScheduleRules.Store(B,week);B.AutomaticHours=false;
     Log("SCHEDULE_BENCH_SETUP; now="+now+"; openAt="+OpenAt+"; weekday="+Weekday+"; open="+OpenMin+"; close="+CloseMin+"; clock="+SimClock.Hours24+":"+SimClock.Minutes60+"; day="+SimClock.CurrentDayOfWeek+"; staff="+Staff.Hired.Count);
     if(Sign!=null)F.AimAt(Sign,"schedule_sign");At=DateTime.UtcNow.AddSeconds(3);return true;
    }
    public bool Dialog()
    {
     if(Failed||Step>=9)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Ours();
     int off=Row((Weekday+3)%7),edit=Row((Weekday+4)%7);uint o=(uint)off,e=(uint)edit;
     if(Step==0){
      BusinessPhone.Definition def=null;string where="none";
      foreach(InteractionObjectPair p in Leader.Interactions){BusinessPhone.Definition d=p.InteractionDefinition as BusinessPhone.Definition;if(d!=null&&d.Command==5){def=d;where="sim";}}
      Sims3.Gameplay.Objects.Electronics.PhoneCell cell=Leader.Inventory==null?null:Leader.Inventory.Find<Sims3.Gameplay.Objects.Electronics.PhoneCell>();
      if(def==null&&cell!=null&&cell.ItemComp!=null)foreach(InteractionObjectPair p in cell.ItemComp.InteractionsInventory){BusinessPhone.Definition d=p.InteractionDefinition as BusinessPhone.Definition;if(d!=null&&d.Command==5){def=d;where="phone";}}
      if(def==null)return Fail("Horario del negocio not bound to the Sim or phone");
      InteractionObjectPair pair=new InteractionObjectPair(def,Leader);InteractionInstanceParameters ip=new InteractionInstanceParameters(pair,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
      GreyedOutTooltipCallback tip=null;InteractionTestResult res=def.Test(ref ip,ref tip);string name="?";try{name=def.GetInteractionName(ref ip);}catch(Exception ex){name="error:"+ex.Message;}
      Note("menu="+String.Join("/",def.GetPath(Leader.IsFemale))+"/"+name+"(bound="+where+"; test="+res+")");
      if(!IUtil.IsPass(res))return Fail("interaction test "+res);
      sKeepModal=now.AddSeconds(120);Simulator.AddObject(new ImmediateInteractionTask(Leader,((InteractionDefinition)def).CreateInstanceFromParameters(ref ip)));
      Step=1;At=now.AddSeconds(2);Deadline=now.AddSeconds(25);return false;
     }
     if(Step==1){
      if(w==null){if(now>Deadline)return Fail("dialog did not open");return false;}
      string rows="";for(uint r=0;r<7;r++)rows+=Cap(w,0x28+r)+"="+(Vis(w,0x78+r)?Cap(w,0x78+r):Cap(w,0x48+r)+"-"+Cap(w,0x60+r)+"("+Cap(w,0x70+r)+")")+" | ";
      Note("dialog_shown(title="+Cap(w,0x01)+"; business="+Cap(w,0x02)+"; auto="+Vis(w,0x05)+"; rows="+rows+"summary="+Cap(w,0x0C)+"; hint="+Cap(w,0x0E)+"; copy="+Cap(w,0x0D)+")");
      bool shape=Cap(w,0x01).Length>0&&!Vis(w,0x05)&&Vis(w,0x04)&&!Vis(w,0x38+(uint)Row((Weekday+1)%7))&&Vis(w,0x20+(uint)Row((Weekday+1)%7))&&Vis(w,0x38+(uint)Row(Weekday))&&Vis(w,0x78+(uint)Row((Weekday+1)%7))&&Vis(w,0x78+(uint)Row((Weekday+6)%7))&&!Vis(w,0x78+(uint)Row(Weekday));
      if(!shape)return Fail("dialog rows do not match the stored week");
      Step=2;At=now.AddSeconds(3);return false;
     }
     if(w==null)return Fail("dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,0x04))return Fail("auto checkbox missing");Step=3;At=now.AddSeconds(1.5);return false;
      case 3:if(!Vis(w,0x05)||Vis(w,0x04))return Fail("auto checkbox did not toggle");Note("auto_toggle_on(hint="+Cap(w,0x0E)+")");if(!Click(w,0x38+o))return Fail("day check box missing");Step=4;At=now.AddSeconds(2.5);return false;
      case 4:if(!Vis(w,0x78+o)||Vis(w,0x48+o)||Vis(w,0x38+o)||!Vis(w,0x20+o))return Fail("day did not become a day off");Note("day_off_toggle("+Cap(w,0x28+o)+"="+Cap(w,0x78+o)+"; summary="+Cap(w,0x0C)+")");if(!Click(w,0x30+o))return Fail("day name click area missing");Step=5;At=now.AddSeconds(1.5);return false;
      case 5:if(Vis(w,0x78+o)||!Vis(w,0x48+o)||!Vis(w,0x38+o))return Fail("day did not return to working");Before=Cap(w,0x48+e);Click(w,0x50+e);Step=6;At=now.AddSeconds(1.5);return false;
      case 6:{string later=Cap(w,0x48+e);if(later==Before)return Fail("later button did not change the time");Note("time_step("+Cap(w,0x28+e)+": "+Before+" -> "+later+"; hours="+Cap(w,0x70+e)+")");Click(w,0x40+e);Step=7;At=now.AddSeconds(1.5);return false;}
      case 7:{if(Cap(w,0x48+e)!=Before)return Fail("earlier button did not restore the time");uint today=(uint)Row(Weekday);if(!Vis(w,0x98+today)||Vis(w,0x98+(uint)Row((Weekday+1)%7)))return Fail("copy button visibility");if(!Click(w,0x98+today))return Fail("row copy button missing");Step=8;At=now.AddSeconds(3);return false;}
      case 8:{uint today=(uint)Row(Weekday),night=(uint)Row((Weekday+2)%7);if(Cap(w,0x48+e)!=Cap(w,0x48+today)||Cap(w,0x60+night)!=Cap(w,0x60+today)||!Vis(w,0x78+(uint)Row((Weekday+1)%7)))return Fail("row copy did not copy the hours to the working days only");
       Note("row_copy("+Cap(w,0x28+today)+" "+Cap(w,0x48+today)+"-"+Cap(w,0x60+today)+" -> "+Cap(w,0x28+e)+" "+Cap(w,0x48+e)+"-"+Cap(w,0x60+e)+"; summary="+Cap(w,0x0C)+")");
       if(!Click(w,0x10))return Fail("accept button missing");Step=9;Deadline=now.AddSeconds(10);At=now.AddSeconds(1);return false;}
     }
     return false;
    }
    public bool Run()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;
     if(Step==9){
      if(Ours()!=null){if(now>Deadline)return Fail("dialog did not close on accept");return false;}
      sKeepModal=DateTime.MinValue;List<BusinessDayHours> wk=B.WeekSchedule;
      DialogOk=B.AutomaticHours&&wk!=null&&wk.Count==7&&wk[Weekday].Open==OpenMin&&wk[Weekday].Close==CloseMin&&wk[(Weekday+1)%7].Closed&&wk[(Weekday+6)%7].Closed&&!wk[(Weekday+3)%7].Closed&&wk[(Weekday+4)%7].Open==OpenMin&&wk[(Weekday+4)%7].Close==CloseMin&&wk[(Weekday+2)%7].Open==OpenMin&&wk[(Weekday+2)%7].Close==CloseMin;
      Note("accepted(automatic="+B.AutomaticHours+"; stored="+DialogOk+")");if(!DialogOk)return Fail("accepted schedule differs");
      Step=10;Deadline=now.AddMinutes(10);Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     }
     double t=Bootstrap.Now;int here;string staff=Staff.Text(out here);
     if(now>=NextLog){NextLog=now.AddSeconds(4);Log("SCHEDULE_BENCH_TICK; now="+Math.Round(t,1)+"; toOpen="+Math.Round(OpenAt-t,1)+"; open="+B.Open+"; onDuty="+B.StaffOnDuty+"; window="+B.ScheduleWindow+"; staffWindow="+B.ScheduleStaffWindow+"; dismiss="+B.ScheduleDismiss+"; owner="+(Leader.LotCurrent==Home)+"; staff="+staff);}
     if(!SawEarly&&B.StaffOnDuty&&!B.Open){SawEarly=true;Note("staff_called_early(minutesBefore="+Math.Round(OpenAt-t)+")");}
     if(!SawArrive&&here>0&&!B.Open&&SawEarly){SawArrive=true;Note("staff_arrived_before_open(here="+here+"; minutesBefore="+Math.Round(OpenAt-t)+")");if(Sign!=null)F.AimAt(Sign,"schedule_before_open");}
     if(!SawOpen&&B.Open){SawOpen=true;Note("opened_by_itself(minuteFromStart="+Math.Round(t-OpenAt)+"; staffHere="+here+")");if(t<OpenAt-1)return Fail("opened before the window");if(Sign!=null)F.AimAt(Sign,"schedule_open");}
     if(SawOpen&&!SawClose&&!B.Open){SawClose=true;Note("closed_by_itself(minuteFromStart="+Math.Round(t-OpenAt)+")");if(t<OpenAt+59)return Fail("closed before the window end");if(Sign!=null)F.AimAt(Sign,"schedule_closed");}
     if(SawClose&&!SawDismiss&&!B.StaffOnDuty){SawDismiss=true;Note("staff_dismissed(minuteFromStart="+Math.Round(t-OpenAt)+")");if(Sign!=null)F.AimAt(Sign,"schedule_after_close");At=now.AddSeconds(8);return false;}
     if(SawDismiss){if(B.Open)return Fail("reopened after the window");if(now<At)return false;Note("still_closed_after(minuteFromStart="+Math.Round(t-OpenAt)+")");return true;}
     if(!SawOpen&&t>OpenAt+10)return Fail("did not open by itself");
     if(SawOpen&&!SawClose&&t>OpenAt+75)return Fail("did not close by itself");
     if(now>Deadline)return Fail("timeout");
     return false;
    }
    public void Report()
    {
     sKeepModal=DateTime.MinValue;Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     bool ok=!Failed&&DialogOk&&SawEarly&&SawArrive&&SawOpen&&SawClose&&SawDismiss;string text=string.Join("; ",Results.ToArray());
     Log("SCHEDULE_BENCH_REPORT; ok="+ok+"; "+text);if(!Failed){R.Ok=ok;R.Detail+="schedule: "+text+"; ";}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("SCHEDULE_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("SCHEDULE_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ UI tour: the ported TS2 interfaces
   // ---------------------------------------------------------------- soak playtest (0.38.37)
   // Free play on a real save: the household's own autonomy at triple speed, every business of the world running as
   // it is. Samples every 5 s (stuck Sims on business lots, impossible numbers, missing staff, Sim count), films each
   // business lot in turn, then (soak) saves the copy so soak_load can reload it in a second session and compare.
   public void SoakScenario(ScenarioResult r,bool loaded)
   {
    Soak s=new Soak(r,loaded,loaded?20:34);
    Add("soak_begin",delegate{return s.Begin();});
    Add("soak_run",delegate{return s.Tick();});
    if(!loaded)Add("soak_save",delegate{return s.Save();});
    Do("soak_report",delegate{s.Report();});
   }
   public sealed class Soak
   {
    private readonly ScenarioResult R;private readonly bool Loaded;private readonly double Minutes;
    private DateTime Start=DateTime.MinValue,End,NextSample,NextCamera,SaveLimit;private int Samples,Issues,CameraIndex,SimsStart=-1,SimsMax;private bool SaveAsked;
    private readonly Dictionary<ulong,string> Doing=new Dictionary<ulong,string>();private readonly Dictionary<ulong,double> Since=new Dictionary<ulong,double>();
    private readonly List<string> Seen=new List<string>();private double SimStart;
    public Soak(ScenarioResult r,bool loaded,double minutes){R=r;Loaded=loaded;Minutes=minutes;R.Ok=true;}
    private void Issue(string what){if(Seen.Contains(what))return;Seen.Add(what);Issues++;R.Ok=false;if(R.Detail.Length<1500)R.Detail+=what+"; ";Log("SOAK_ISSUE; "+what);}
    private static int SimCount(){int n=0;foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>())if(s!=null&&!s.HasBeenDestroyed)n++;return n;}
    private void Inventory(string tag)
    {
     int n=0;
     foreach(BusinessData b in new List<BusinessData>(Registry.Data.Businesses)){n++;
      Lot lot=b.World==(int)GameUtils.GetCurrentWorld()?LotManager.GetLot(b.LotId):null;Household h=Registry.Household(b);SimDescription o=SimDescription.Find(b.OwnerSimId);int staff=0,quit=0,missing=0;
      foreach(StaffData e in b.Employees){if(e.Quit){quit++;continue;}staff++;if(SimDescription.Find(e.SimId)==null)missing++;}
      string owns="?";try{owns=Market.OwnsBusinessProperty(b).ToString();}catch(ResetException){throw;}catch(Exception ex){owns="error:"+ex.GetType().Name;}
      Log("SOAK_BIZ; tag="+tag+"; lot="+b.LotId+"; world="+b.World+"; name="+b.Name+"; kind="+b.Kind+"; community="+b.PublicCommunity+"; household="+(h==null?"none":h.Name)+"; owner="+(o==null?"none":o.FullName)+"; open="+b.Open+"; auto="+b.AutomaticHours+"; staffOnDuty="+b.StaffOnDuty+"; staff="+staff+"; quit="+quit+"; missingStaff="+missing+"; customers="+b.Customers.Count+"; stock="+Registry.StockAt(b).Count+"; revenue="+b.Revenue+"; sales="+b.Sales+"; wages="+b.WageExpenses+"; stockExp="+b.StockExpenses+"; ledger="+b.Ledger.Count+"; owns="+owns+"; lot="+(lot==null?"none":(lot.IsResidentialLot?"res":"com")+":"+lot.Name));
      if(b.Revenue<0||b.WageExpenses<0||b.StockExpenses<0||b.Sales<0)Issue("negative totals on "+b.Name+" (revenue="+b.Revenue+"; wages="+b.WageExpenses+"; stock="+b.StockExpenses+"; sales="+b.Sales+")");
      if(missing>0)Issue("employees that no longer exist on "+b.Name+": "+missing);
      {int formal=0,foreign=0,none=0;string jobs="";foreach(StaffData e in b.Employees){if(e.Quit)continue;SimDescription d=SimDescription.Find(e.SimId);if(d==null)continue;Sims3.Gameplay.Careers.Occupation job=d.Occupation;if(job is EmployeeOccupation)formal++;else if(job==null)none++;else{foreign++;jobs+=d.FullName+"="+job.GetType().Name+",";}}
       Log("SOAK_JOBS; tag="+tag+"; lot="+b.Name+"; formal="+formal+"; foreign="+foreign+"; none="+none+"; jobs="+jobs);}
     }
     Household a=Household.ActiveHousehold;
     int removed=0,deadRefs=0;foreach(StockData st in Registry.Data.Stock){if(st.Removed)removed++;if(st.Display!=null&&st.Display.HasBeenDestroyed)deadRefs++;}
      Log("SOAK_TOTALS; tag="+tag+"; businesses="+n+"; stock="+Registry.Data.Stock.Count+"; stockRemoved="+removed+"; stockDeadDisplays="+deadRefs+"; talents="+Registry.Data.Talents.Count+"; pools="+Registry.Data.HiringPools.Count+"; returns="+Registry.Data.PendingReturns.Count+"; petPurchases="+Registry.Data.PetPurchases.Count+"; clothing="+Registry.Data.ClothingCollections.Count+"; sims="+SimCount()+"; households="+Household.sHouseholdList.Count+"; active="+(a==null?"none":a.Name)+"; funds="+(a==null?0:a.FamilyFunds)+"; time="+SimClock.CurrentTime()+"; simMinutes="+(int)Bootstrap.Now);
    }
    public bool Begin()
    {
     Start=DateTime.UtcNow;End=Start.AddMinutes(Minutes);NextSample=Start;NextCamera=Start;SimStart=Bootstrap.Now;
     Inventory(Loaded?"loaded":"start");SimsStart=SimCount();SimsMax=SimsStart;
     Household a=Household.ActiveHousehold;if(a!=null)foreach(Sim s in a.Sims)Log("SOAK_ACTIVE_SIM; "+s.FullName+"; age="+s.SimDescription.Age+"; lot="+(s.LotCurrent==null?"none":s.LotCurrent.Name)+"; job="+(s.Occupation==null?"none":s.Occupation.GetType().Name));
     Speed();return true;
    }
    private static void Speed(){try{Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);}catch(ResetException){throw;}catch(Exception){}}
    public bool Tick()
    {
     DateTime now=DateTime.UtcNow;
     if(now>=NextSample){NextSample=now.AddSeconds(5);Samples++;try{Sample();}catch(ResetException){throw;}catch(Exception ex){Log("SOAK_SAMPLE_ERROR; "+ex.GetType().Name+": "+ex.Message);}if(Samples%6==0)Speed();}
     if(now>=NextCamera){NextCamera=now.AddSeconds(25);try{Camera();}catch(ResetException){throw;}catch(Exception ex){Log("SOAK_CAMERA_ERROR; "+ex.Message);}}
     return now>=End;
    }
    private void Sample()
    {
     double t=Bootstrap.Now;int sims=0;
     foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>())
     {
      if(s==null||s.HasBeenDestroyed||s.SimDescription==null)continue;sims++;BusinessData b=Registry.At(s.LotCurrent);if(b==null)continue;
      InteractionInstance i=s.CurrentInteraction;Vector3 p=s.Position;
      string key=i==null?"idle@"+(int)p.x+","+(int)p.z:i.GetType().FullName+"@"+(i.Target==null?"":i.Target.GetType().Name);
      ulong id=s.SimDescription.SimDescriptionId;string prev;
      if(!Doing.TryGetValue(id,out prev)||prev!=key){Doing[id]=key;Since[id]=t;continue;}
      double held=t-Since[id];
      if(held>=180){Since[id]=t+100000;Log("SOAK_LONG; sim="+s.FullName+"; household="+(s.Household==null?"none":s.Household.Name)+"; lot="+b.Name+"; doing="+key+"; simMinutes="+(int)held+"; time="+SimClock.CurrentTime());}
     }
     if(sims>SimsMax)SimsMax=sims;
     if(Samples%6==0)foreach(BusinessData b in Registry.Data.Businesses){Lot lot=Registry.Lot(b);if(lot==null)continue;int on=0;foreach(Sim s in lot.GetSims())on++;
      Log("SOAK_SAMPLE; lot="+b.Name+"; open="+b.Open+"; staffOnDuty="+b.StaffOnDuty+"; onLot="+on+"; revenue="+b.Revenue+"; sales="+b.Sales+"; wages="+b.WageExpenses+"; time="+SimClock.CurrentTime()+"; sims="+sims);
      if(b.Revenue<0||b.WageExpenses<0||b.StockExpenses<0)Issue("negative totals on "+b.Name);}
    }
    private void Camera()
    {
     List<Lot> lots=new List<Lot>();foreach(BusinessData b in Registry.Data.Businesses){Lot l=Registry.Lot(b);if(l!=null&&!lots.Contains(l))lots.Add(l);}
     Sim active=Sim.ActiveActor;if(lots.Count==0&&active==null)return;int k=CameraIndex++%(lots.Count+1);
     Vector3 target;string what;if(k==lots.Count||lots.Count==0){if(active==null)return;target=active.Position;what="active:"+active.FullName;}else{target=lots[k].GetCenterPosition();what="lot:"+lots[k].Name;}
     CameraController.SetPositionAndTarget(target+new Vector3(9f,11f,9f),target);Log("SOAK_CAMERA; "+what+"; time="+SimClock.CurrentTime());
    }
    public bool Save()
    {
     if(!SaveAsked){SaveAsked=true;try{Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);}catch(ResetException){throw;}catch(Exception){}
      Inventory("before_save");
      try{Sims3.Gameplay.UI.OptionsModel om=Responder.Instance.OptionsModel as Sims3.Gameplay.UI.OptionsModel;if(om!=null)om.SaveName=SaveName.Substring(0,SaveName.Length-6);}catch(ResetException){throw;}catch(Exception ex){Log("SOAK_SAVE_NAME_ERROR; "+ex.Message);}
      bool ok=false;try{ok=Responder.Instance.OptionsModel.SaveGame(true,true,false);}catch(ResetException){throw;}catch(Exception ex){Issue("save threw "+ex.GetType().Name+": "+ex.Message);}
      Log("SOAK_SAVE_REQUEST; ok="+ok);if(!ok)Issue("save request refused");SaveLimit=DateTime.UtcNow.AddMinutes(6);return false;}
     bool busy=false;try{busy=Responder.Instance.OptionsModel.SaveGameInProgress;}catch(ResetException){throw;}catch(Exception){}
     if(busy&&DateTime.UtcNow<SaveLimit)return false;
     if(busy)Issue("save still in progress after 6 min");Log("SOAK_SAVE_DONE; busy="+busy);Inventory("after_save");return true;
    }
    public void Report()
    {
     Inventory("end");int sims=SimCount();
     Log("SOAK_REPORT; loaded="+Loaded+"; samples="+Samples+"; issues="+Issues+"; simMinutes="+(int)(Bootstrap.Now-SimStart)+"; simsStart="+SimsStart+"; simsMax="+SimsMax+"; simsEnd="+sims);
     if(Samples==0)Issue("no samples");
    }
   }
   // ---------------------------------------------------------------- community clothing soak (player report)
   // A player's unowned, visitor-allowed clothing shop ran well for ~30 real minutes, then lagged hard (one
   // RoleManagerTask.FillForeignRole NRE). An unowned community lot gets counter+register, two racks and a fitting
   // booth; the mod discovers it (ClothingCommunity.Refresh) and the active Sim stays there at triple speed while
   // every 5 s logs Sims (world, lot, staff, customers, NPC/tourist households, tourist roles) and the frame gaps.
   public void CommunitySoakScenario(ScenarioResult r)
   {
    CommunitySoak s=new CommunitySoak(this,r,32);
    Add("community_soak_build",delegate{return s.Build();});
    Add("community_soak_run",delegate{return s.Tick();});
    Do("community_soak_report",delegate{s.Report();});
   }
   public sealed class CommunitySoak
   {
    private readonly Fixture F;private readonly ScenarioResult R;private readonly double Minutes;
    private Lot Lot;private BusinessData Biz;private Sim Leader;private Vector3 C,Fw,Rt;
    private DateTime Start,End,NextSample,NextCamera,NextHome,LastTick=DateTime.MinValue,LastSampleAt;private double SimStart,LastSim;
    private long HeapMax,HeapStart=-1;private int Samples,SimsStart=-1,SimsMax,StaffMax,EverMax,CustMax,NpcMax,TouristMax,TouristRoleMax,Hitches,CameraIndex;private double WorstGap,SlowRate=double.MaxValue;
    public CommunitySoak(Fixture f,ScenarioResult r,double minutes){F=f;R=r;Minutes=minutes;R.Ok=true;}
    private bool Failed,Placed;private DateTime DiscoverUntil;
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="community_soak="+why+"; ";Log("COMSOAK_FAIL; "+why);return true;}
    private GameObject Put(GameObject o,Vector3 at,Vector3 fw,string what)
    {
     if(o==null){Log("COMSOAK_OBJECT_FAIL; what="+what);return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("COMSOAK_PLACE_FAIL; what="+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("COMSOAK_OBJECT; what="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; onLot="+(o.LotCurrent==Lot));return o;
    }
    private GameObject Place(ulong key,Vector3 at,Vector3 fw,string what)
    {GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(key,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("COMSOAK_OBJECT_FAIL; what="+what+"; "+ex.Message);}return Put(o,at,fw,what);}
    private void Teleport(Sim s)
    {if(s==null||s.HasBeenDestroyed)return;try{s.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}Vector3 pos,fw;World.FindGoodLocationParams p=new World.FindGoodLocationParams(C+Fw*1.5f);if(!GlobalFunctions.FindGoodLocation(s,p,out pos,out fw))pos=C+Fw*1.5f;s.SetPosition(pos);Log("COMSOAK_TELEPORT; sim="+s.FullName+"; onLot="+(s.LotCurrent==Lot));}
    private static void Speed(){try{Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);}catch(ResetException){throw;}catch(Exception){}}
    public bool Build()
    {
     if(Placed)return Discover();
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");
     Lot home=Leader.LotHome;Vector3 origin=home!=null?home.GetCenterPosition():Leader.Position;Lot best=null;float bestScore=float.MaxValue;
     foreach(object o in LotManager.AllLots){
      Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||!ClothingCommunity.Unowned(l)||Registry.At(l)!=null)continue;
      Vector3 c,f,r;float hf,hr;Service.Frame(l,out c,out f,out r,out hf,out hr);float score=(c-origin).Length()+(hf>=8f&&hr>=8f?0:10000);if(score<bestScore){bestScore=score;best=l;}
     }
     if(best==null)return Fail("no unowned community lot");Lot=best;
     float HF,HR;Service.Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
     Log("COMSOAK_LOT; lot="+Lot.LotId+"; name="+Lot.Name+"; type="+Lot.CommercialLotSubType+"; halfDepth="+HF+"; halfWidth="+HR);
     float back=Math.Min(HF-2.5f,3.5f);
     GameObject counter=Place(0x12844A795B5E3D92,C-Fw*back,Fw,"counter");GameObject register=null;
     if(counter!=null){GameObject reg=null;try{reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception){}
      if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();Sims3.Gameplay.Objects.Counters.Counter top=counter as Sims3.Gameplay.Objects.Counters.Counter;
       List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(counter.GetContainmentSlots());
       foreach(Slot s in order){if(s==Slot.None||counter.GetContainedObject(s)!=null)continue;try{if(reg.ParentToSlot(counter,s)&&reg.Parent==counter)break;}catch(ResetException){throw;}catch(Exception){}}
       register=reg.Parent==counter?reg:null;}}
     GameObject rack=Place(0x989B2F9797586185UL,C-Rt*2.5f,Fw,"rack"),rack2=Place(0xD7101B81F3F76088UL,C+Rt*2.5f,Fw,"rack2"),booth=Place(0x642CAF73AFC35DC3UL,C+Fw*2.5f+Rt*3.5f,-Fw,"booth");
     if(register==null||rack==null||rack2==null)return Fail("objects register="+(register!=null)+"; rack="+(rack!=null)+"; rack2="+(rack2!=null)+"; booth="+(booth!=null));
     Placed=true;DiscoverUntil=DateTime.UtcNow.AddSeconds(90);return false;
    }
    // Fresh objects reach the native object queries a few frames later: retry the discovery for 90 s.
    private bool Discover()
    {
     ClothingCommunity.Refresh();Biz=Registry.At(Lot);
     if(Biz==null||!Biz.PublicCommunity||!Biz.PublicClothing){Biz=null;if(DateTime.UtcNow<DiscoverUntil)return false;return Fail("community clothing shop not discovered");}
     Log("COMSOAK_BUSINESS; name="+Biz.Name+"; open="+Biz.Open+"; waitedSeconds="+(90-(DiscoverUntil-DateTime.UtcNow).TotalSeconds).ToString("0"));
     Teleport(Leader);
     Start=DateTime.UtcNow;End=Start.AddMinutes(Minutes);NextSample=Start;NextCamera=Start;NextHome=Start.AddMinutes(2);LastSampleAt=Start;SimStart=Bootstrap.Now;LastSim=SimStart;
     SimsStart=SimCount();SimsMax=SimsStart;Speed();return true;
    }
    private static int SimCount(){int n=0;foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>())if(s!=null&&!s.HasBeenDestroyed)n++;return n;}
    public bool Tick()
    {
     if(Failed||Biz==null)return true;DateTime now=DateTime.UtcNow;
     if(LastTick!=DateTime.MinValue){double gap=(now-LastTick).TotalSeconds;if(gap>WorstGap)WorstGap=gap;if(gap>=1.5){Hitches++;if(Hitches<=60)Log("COMSOAK_HITCH; gapSeconds="+gap.ToString("0.00")+"; realMinute="+(now-Start).TotalMinutes.ToString("0.0")+"; time="+SimClock.CurrentTime());}}
     LastTick=now;
     if(now>=NextSample){NextSample=now.AddSeconds(5);Samples++;try{Sample(now);}catch(ResetException){throw;}catch(Exception ex){Log("COMSOAK_SAMPLE_ERROR; "+ex.GetType().Name+": "+ex.Message);}if(Samples%6==0)Speed();}
     if(now>=NextCamera){NextCamera=now.AddSeconds(20);try{Camera();}catch(ResetException){throw;}catch(Exception ex){Log("COMSOAK_CAMERA_ERROR; "+ex.Message);}}
     if(now>=NextHome){NextHome=now.AddMinutes(2);Household home=Household.ActiveHousehold;if(home!=null)foreach(Sim s in home.Sims)if(s!=null&&!s.HasBeenDestroyed&&s.Motives!=null)s.Motives.MaxEverything();if(Leader!=null&&!Leader.HasBeenDestroyed&&Leader.LotCurrent!=Lot)Teleport(Leader);}
     LastTick=DateTime.UtcNow;return now>=End;
    }
    private void Sample(DateTime now)
    {
     int sims=SimCount(),onLot=0,staff=0,ever=Biz.Employees.Count,cust=0,npc=0,tourist=0,touristRoles=0,roles=0;
     Dictionary<string,int> byHousehold=new Dictionary<string,int>();
     foreach(Sim s in Lot.GetSims()){if(s==null||s.HasBeenDestroyed)continue;onLot++;string h=s.Household==null?"none":s.Household==Household.NpcHousehold?"npc":s.Household.IsTouristHousehold?"tourist":s.Household==Household.ActiveHousehold?"active":"other";int c;byHousehold.TryGetValue(h,out c);byHousehold[h]=c+1;}
     foreach(StaffData e in Biz.Employees)if(!e.Quit)staff++;
     BusinessSession ses=Market.Session(Biz,false);if(ses!=null)cust=ses.Customers.Count;
     if(Household.NpcHousehold!=null)npc=Household.NpcHousehold.AllSimDescriptions.Count;
     if(Household.TouristHousehold!=null)tourist=Household.TouristHousehold.AllSimDescriptions.Count;
     foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>()){if(s==null||s.HasBeenDestroyed||s.SimDescription==null||s.SimDescription.AssignedRole==null)continue;roles++;if(s.SimDescription.AssignedRole.Type==Sims3.Gameplay.Roles.Role.RoleType.Tourist)touristRoles++;}
     double simNow=Bootstrap.Now,real=(now-LastSampleAt).TotalSeconds,rate=real>0?(simNow-LastSim)/real:0;LastSampleAt=now;LastSim=simNow;
     if(Samples>2&&rate<SlowRate)SlowRate=rate;
     if(sims>SimsMax)SimsMax=sims;if(staff>StaffMax)StaffMax=staff;if(ever>EverMax)EverMax=ever;if(cust>CustMax)CustMax=cust;if(npc>NpcMax)NpcMax=npc;if(tourist>TouristMax)TouristMax=tourist;if(touristRoles>TouristRoleMax)TouristRoleMax=touristRoles;
     string split="";foreach(KeyValuePair<string,int> kv in byHousehold)split+=kv.Key+"="+kv.Value+",";
     long heap=GC.GetTotalMemory(false)/1048576;if(heap>HeapMax)HeapMax=heap;if(HeapStart<0)HeapStart=heap;int objects=0;foreach(GameObject g in Sims3.Gameplay.Queries.GetObjects<GameObject>())objects++;int sessions=0,visits=0;foreach(BusinessSession x in Market.Sessions){sessions++;visits+=x.Customers.Count;}
     if(Samples%6==0)Log("COMSOAK_ALLOC; realMinute="+(now-Start).TotalMinutes.ToString("0.0")+"; "+Bench.MemReport());
     Log("COMSOAK_MEMORY; realMinute="+(now-Start).TotalMinutes.ToString("0.0")+"; heapMB="+heap+"; objects="+objects+"; businesses="+Registry.Data.Businesses.Count+"; stock="+Registry.Data.Stock.Count+"; talents="+Registry.Data.Talents.Count+"; sessions="+sessions+"; visits="+visits+"; customerRecords="+Biz.Customers.Count);
     Log("COMSOAK_SAMPLE; realMinute="+(now-Start).TotalMinutes.ToString("0.0")+"; simMinutes="+(int)(simNow-SimStart)+"; simMinPerSec="+rate.ToString("0.00")+"; worldSims="+sims+"; onLot="+onLot+"; split="+split+"; staff="+staff+"; staffEver="+ever+"; customers="+cust+"; npcHousehold="+npc+"; touristHousehold="+tourist+"; roles="+roles+"; touristRoles="+touristRoles+"; leaderOnLot="+(Leader!=null&&Leader.LotCurrent==Lot)+"; open="+Biz.Open+"; revenue="+Biz.Revenue+"; time="+SimClock.CurrentTime());
    }
    private void Camera()
    {
     int k=CameraIndex++%3;Vector3 target=k==2&&Leader!=null&&!Leader.HasBeenDestroyed?Leader.Position:C;Vector3 off=k==0?new Vector3(9f,11f,9f):new Vector3(-12f,16f,6f);
     CameraController.SetPositionAndTarget(target+off,target);
    }
    public void Report()
    {
     if(Biz==null){Log("COMSOAK_REPORT; built=false");return;}
     int sims=SimCount();
     Log("COMSOAK_REPORT; samples="+Samples+"; simMinutes="+(int)(Bootstrap.Now-SimStart)+"; simsStart="+SimsStart+"; simsMax="+SimsMax+"; simsEnd="+sims+"; staffMax="+StaffMax+"; staffEverMax="+EverMax+"; customersMax="+CustMax+"; npcHouseholdMax="+NpcMax+"; touristHouseholdMax="+TouristMax+"; touristRolesMax="+TouristRoleMax+"; hitches="+Hitches+"; worstGap="+WorstGap.ToString("0.00")+"; slowestSimMinPerSec="+(SlowRate==double.MaxValue?0:SlowRate).ToString("0.00")+"; heapStartMB="+HeapStart+"; heapMaxMB="+HeapMax);
     R.Detail+="community_soak: simsStart="+SimsStart+" max="+SimsMax+" staffEver="+EverMax+" customersMax="+CustMax+" hitches="+Hitches+" worstGap="+WorstGap.ToString("0.0")+"; ";
     if(Samples==0)Fail("no samples");
    }
   }
   // 0.38.37 playtest: extra properties and other households. The active household buys a community lot (venue,
   // paid) and a residential lot (native PurchasePrivateLot, paid) and registers a business on each. A second
   // household owns a community shop run only by its manager (owner at home, automatic 24 h schedule); the active
   // Sim shops there as a customer and pays its cashier. Edge cases: owner options must not reach the customer,
   // a playable Sim's hiring eligibility, the owner household selling the lot while the active Sim holds a basket,
   // the active household's manager check-in call, the owner leaving a community business with no manager, and a
   // business on the extra residential lot with a customer from the other household, then that lot sold.
   public void EstateScenario(ScenarioResult r)
   {
    Estate e=new Estate(this,r);
    Add("estate_build",delegate{return e.Build();});
    Add("estate_run",delegate{return e.Tick();});
    Do("estate_report",delegate{e.Report();});
   }
   public sealed class Estate
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Olga,Oscar;private Lot Home,L1,L2,R1,R2,R3;private Household Other,Staff;
    private BusinessData B1,B2,B3;private GameObject Reg1,Reg2,Reg3,Sign1,Sign2,Sign3;private readonly List<GameObject> Goods1=new List<GameObject>(),Goods2=new List<GameObject>(),Goods3=new List<GameObject>();
    private readonly List<string> Results=new List<string>();private readonly List<string> Issues=new List<string>();private int OwnedStart=-1;private long FundsStart=-1,FundsOther=-1;
    private long WagesBefore;private DateTime NextRest;
    private string State="wait_open";private DateTime At,Deadline,NextLog;private bool Failed;private int Step;private long FundsBefore,OtherBefore,RevenueBefore;private int InvBefore,Price;
    private ulong Carla,Sergio,Marta,Nico,Gema;private double ScanB1=-2,ScanB2=-2;private int ScansB1,ScansB2;private SimDescription OscarD;private int NotesStart;private GameObject Held;
    public Estate(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="estate="+why+"; ";Log("ESTATE_FAIL; "+why);sKeepModal=DateTime.MinValue;return true;}
    private void Note(string s){Results.Add(s);Log("ESTATE_RESULT; "+s);}
    private void Issue(string s){Issues.Add(s);Log("ESTATE_ISSUE; "+s);}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private static string Act(Sim s){return s==null?"none":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;}
    private static Sim Live(ulong id){SimDescription d=SimDescription.Find(id);Sim s=d==null?null:d.CreatedSim;return s==null||s.HasBeenDestroyed?null:s;}
    private static bool ModAct(Sim s){return s!=null&&s.CurrentInteraction!=null&&s.CurrentInteraction.GetType().Namespace!=null&&s.CurrentInteraction.GetType().Namespace.StartsWith("Elanvr");}
    private GameObject Put(Lot lot,GameObject o,Vector3 at,Vector3 fw,string what)
    {
     if(o==null){Log("ESTATE_OBJECT_FAIL; what="+what);return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("ESTATE_PLACE_FAIL; what="+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("ESTATE_OBJECT; what="+what+"; type="+o.GetType().Name+"; lot="+(o.LotCurrent==null?0:o.LotCurrent.LotId)+"; wanted="+lot.LotId);return o.LotCurrent==lot?o:null;
    }
    private static GameObject Create(ResourceKey key){try{return GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("ESTATE_CREATE_FAIL; "+ex.Message);return null;}}
    private static GameObject Named(string n){GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(n)as GameObject;}catch(ResetException){throw;}catch(Exception){}if(o is FailureObject){o.Destroy();o=null;}return o;}
    // Counter + OFB register on its top slot, one shelf with three base-game goods and the open/closed sign.
    private bool Shop(Lot lot,string tag,List<GameObject> goods,out GameObject register,out GameObject sign)
    {
     register=null;sign=null;Vector3 c,fw,rt;float hf,hr;Service.Frame(lot,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     float back=Math.Min(hf-2.5f,3.5f),side=Math.Min(hr-2f,3f);
     GameObject counter=Put(lot,Create(new ResourceKey(0x12844A795B5E3D92,0x319E4F1D,0)),c-fw*back,fw,tag+"_counter");
     if(counter!=null){GameObject reg=Create(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0));
      if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();Sims3.Gameplay.Objects.Counters.Counter top=counter as Sims3.Gameplay.Objects.Counters.Counter;
       List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(counter.GetContainmentSlots());
       foreach(Slot s in order){if(s==Slot.None||counter.GetContainedObject(s)!=null)continue;try{if(reg.ParentToSlot(counter,s)&&reg.Parent==counter)break;}catch(ResetException){throw;}catch(Exception){}}
       register=reg.Parent==counter?reg:null;}}
     GameObject shelf=Put(lot,Create(new ResourceKey(0xB364C9DA9ED65730,0x319E4F1D,0)),c+rt*side*0.6f+fw*0.5f,fw,tag+"_shelf");
     string[] names={"TeddyBear","ToyBlocks","RubberDucky","SculptureVaseDaffodil","ToyCar","BookGeneral"};int k=0;
     if(shelf!=null)foreach(Slot s in shelf.GetContainmentSlots()){if(goods.Count>=3||k>=names.Length)break;if(shelf.GetContainedObject(s)!=null)continue;GameObject g=null;while(g==null&&k<names.Length)g=Named(names[k++]);if(g==null)break;
      F.Owned.Add(g);g.AddToWorld();bool ok=false;try{ok=g.ParentToSlot(shelf,s)&&g.Parent==shelf;}catch(ResetException){throw;}catch(Exception){}if(ok)goods.Add(g);else{F.Owned.Remove(g);g.Destroy();}}
     sign=Put(lot,Create(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0)),c-rt*side*0.6f+fw*Math.Min(hf-1.5f,4f),fw,tag+"_sign");
     Log("ESTATE_SHOP; tag="+tag+"; lot="+lot.LotId+"; register="+(register!=null)+"; goods="+goods.Count+"; sign="+(sign!=null));
     return register!=null&&goods.Count>=2&&sign!=null;
    }
    private static void AllDay(BusinessData b){List<BusinessDayHours> week=new List<BusinessDayHours>();for(int i=0;i<7;i++)week.Add(new BusinessDayHours(false,0,0));BusinessScheduleRules.Store(b,week);b.AutomaticHours=true;}
    private StaffData HireAs(BusinessData b,SimDescription d,StaffJob job)
    {
     bool ok=false;try{ok=Market.Hire(b,d);}catch(ResetException){throw;}catch(Exception ex){Log("ESTATE_HIRE_ERROR; "+ex.Message);}
     StaffData e=b.Employee(d.SimDescriptionId);if(ok&&e!=null){e.Job=job;e.Unassigned=false;e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d)*2+1);}
     Log("ESTATE_HIRE; business="+b.Name+"; sim="+d.FullName+"; job="+job+"; ok="+ok);return ok?e:null;
    }
    private static SimDescription Make(Household k,string first,string last,CASAgeGenderFlags g)
    {SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,g,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return null;d.FirstName=first;d.LastName=last;k.Add(d);return d;}
    private Lot Pick(bool community,Vector3 near,List<Lot> taken)
    {
     Lot best=null;float bs=float.MaxValue;
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||taken.Contains(l)||l==Home)continue;
      if(community){if(!l.IsCommunityLot||!ClothingCommunity.Unowned(l)||Registry.At(l)!=null)continue;}else if(!l.IsResidentialLot||l.Household!=null)continue;
      Vector3 c,f,r;float hf,hr;Service.Frame(l,out c,out f,out r,out hf,out hr);if(hf<6f||hr<6f)continue;float d=(c-near).Length()+(community&&!Sims3.Gameplay.RealEstate.RealEstateData.IsPurchaseableVenue(l)?100000f:0f);if(d<bs){bs=d;best=l;}}
     if(best!=null)taken.Add(best);return best;
    }
    // Every Elanvr (mod) interaction this Sim is offered on the object, as the pie menu Test sees it.
    private string Menu(Sim actor,GameObject target)
    {
     if(actor==null||target==null||target.Interactions==null)return "none";string s="";List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&pair.InteractionDefinition.GetType().FullName.StartsWith("Elanvr"))pair.AddInteractions(actor,rows);
     foreach(InteractionObjectPair row in rows){InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;
      try{if(IUtil.IsPass(row.InteractionDefinition.Test(ref ip,ref tip))){string n=row.InteractionDefinition.GetType().FullName;n=n.Substring(n.LastIndexOf('.')+1);try{n+="("+row.InteractionDefinition.GetInteractionName(ref ip)+")";}catch(Exception){}s+=n+",";}}catch(ResetException){throw;}catch(Exception ex){s+="err:"+ex.GetType().Name+",";}}
     return s==""?"none":s;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;F.RetireKitchen("estate");Rested(Leader);NotesStart=0;
     BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     FundsStart=Leader.Household.FamilyFunds;Leader.Household.ModifyFamilyFunds(400000);
     List<Lot> taken=new List<Lot>();Vector3 near=Home.GetCenterPosition();
     L1=Pick(true,near,taken);L2=Pick(true,near,taken);R1=Pick(false,near,taken);R2=Pick(false,near,taken);R3=Pick(false,near,taken);
     if(L1==null||L2==null||R1==null||R2==null||R3==null)return Fail("lots L1="+(L1!=null)+" L2="+(L2!=null)+" R1="+(R1!=null)+" R2="+(R2!=null)+" R3="+(R3!=null));
     Sims3.Gameplay.RealEstate.RealEstateManager rem=Leader.Household.RealEstateManager;long f0=Leader.Household.FamilyFunds;
     bool buy1=Sims3.Gameplay.RealEstate.RealEstateData.IsPurchaseableVenue(L1),buy2=Sims3.Gameplay.RealEstate.RealEstateData.IsPurchaseableVenue(L2);Note("venues(purchaseable L1="+buy1+" L2="+buy2+"; type L1="+L1.CommercialLotSubType+" L2="+L2.CommercialLotSubType+")");
     object p1=buy1?rem.PurchaseVenue(L1):rem.PurchaseVenue(L1,true);long f1=Leader.Household.FamilyFunds;object p2=rem.PurchasePrivateLot(R1);long f2=Leader.Household.FamilyFunds;
     Note("bought(community="+L1.LotId+" cost="+(f0-f1)+" ok="+(p1!=null)+"; residential="+R1.LotId+" cost="+(f1-f2)+" ok="+(p2!=null)+" subtype="+R1.ResidentialLotSubType+")");
     if(p1==null||p2==null)return Fail("purchase venue="+(p1!=null)+" private="+(p2!=null));
     Note("can_create(community="+BusinessUI.CanCreate(Leader,L1)+"; residential="+BusinessUI.CanCreate(Leader,R1)+"; ownsResidential="+Market.OwnsLot(Leader,R1)+")");
     // The other household (owner Olga, partner Oscar) and a staff household, each on its own lot.
     Other=Household.Create();Other.SetName("OFB Bench Duenos");SimDescription od=Make(Other,"Olga","Duena",CASAgeGenderFlags.Female),xd=Make(Other,"Oscar","Duena",CASAgeGenderFlags.Male);
     Staff=Household.Create();Staff.SetName("OFB Bench Plantilla");SimDescription[] sd={Make(Staff,"Carla","Caja",CASAgeGenderFlags.Female),Make(Staff,"Sergio","Repone",CASAgeGenderFlags.Male),Make(Staff,"Marta","Gerente",CASAgeGenderFlags.Female),Make(Staff,"Nico","Caja",CASAgeGenderFlags.Male),Make(Staff,"Gema","Gerente",CASAgeGenderFlags.Female)};
     if(od==null||xd==null)return Fail("owners not created");foreach(SimDescription d in sd)if(d==null)return Fail("staff not created");
     try{R2.MoveIn(Other);R3.MoveIn(Staff);}catch(ResetException){throw;}catch(Exception ex){return Fail("move in: "+ex.Message);}
     Other.ModifyFamilyFunds(400000);Staff.ModifyFamilyFunds(2000);
     object p3=buy2?Other.RealEstateManager.PurchaseVenue(L2):Other.RealEstateManager.PurchaseVenue(L2,true);if(p3==null)return Fail("other household could not buy L2");
     Vector3 c2,fw2,rt2;float hf,hr;Service.Frame(R2,out c2,out fw2,out rt2,out hf,out hr);Olga=od.Instantiate(c2);if(Olga==null)return Fail("Olga not instantiated");
     // Objects and businesses.
     if(!Shop(L2,"other",Goods2,out Reg2,out Sign2))return Fail("other shop objects");
     if(!Shop(L1,"community",Goods1,out Reg1,out Sign1))return Fail("community shop objects");
     if(!Shop(R1,"residential",Goods3,out Reg3,out Sign3))return Fail("residential shop objects");
     B2=Market.Create(Olga,L2,BusinessKind.Retail,"Tienda de Olga");if(B2==null)return Fail("Market.Create refused Olga's community lot");
     B1=Market.Create(Leader,L1,BusinessKind.Retail,"Tienda comunitaria del banco");if(B1==null)return Fail("Market.Create refused the bought community lot");
     B3=Market.Create(Leader,R1,BusinessKind.Retail,"Tienda residencial del banco");if(B3==null)return Fail("Market.Create refused the bought residential lot");
     foreach(GameObject g in Goods2)Market.Mark(B2,g);foreach(GameObject g in Goods1)Market.Mark(B1,g);foreach(GameObject g in Goods3)Market.Mark(B3,g);
     StaffData carla=HireAs(B2,sd[0],StaffJob.Cashier),sergio=HireAs(B2,sd[1],StaffJob.Restock),marta=HireAs(B2,sd[2],StaffJob.Sales),nico=HireAs(B1,sd[3],StaffJob.Cashier),gema=HireAs(B1,sd[4],StaffJob.Sales);
     if(carla==null||sergio==null||marta==null||nico==null||gema==null)return Fail("hiring");
     Carla=sd[0].SimDescriptionId;Sergio=sd[1].SimDescriptionId;Marta=sd[2].SimDescriptionId;Nico=sd[3].SimDescriptionId;Gema=sd[4].SimDescriptionId;
     if(!BusinessManagers.ForcePromote(B2,marta)||!BusinessManagers.SetMindStore(B2,marta,true))return Fail("promote Marta");
     if(!BusinessManagers.ForcePromote(B1,gema)||!BusinessManagers.SetMindStore(B1,gema,true))return Fail("promote Gema");
     AllDay(B2);AllDay(B1);B2.AutoRestock=true;
     // A playable Sim may be hired by another household's business (the owner household chose it while played).
     Note("eligible(leaderAtOther="+EmployeeRecruitment.Eligible(B2,Leader.SimDescription)+"; oscarAtOwn="+EmployeeRecruitment.Eligible(B2,xd)+"; oscarAtLeader="+EmployeeRecruitment.Eligible(B1,xd)+")");
     FundsOther=Other.FamilyFunds;OscarD=xd;
     Log("ESTATE_SETUP; home="+Home.LotId+"; L1="+L1.LotId+"("+L1.Name+"); L2="+L2.LotId+"("+L2.Name+"); R1="+R1.LotId+"; R2="+R2.LotId+"; R3="+R3.LotId+"; leaderFunds="+Leader.Household.FamilyFunds+"; otherFunds="+Other.FamilyFunds);
     Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     F.AimAt(Sign2,"estate_other_shop");At=DateTime.UtcNow.AddSeconds(3);Deadline=DateTime.UtcNow.AddMinutes(5);return true;
    }
    private void Scans()
    {
     if(B2!=null&&B2.LastManagerScan>=0&&B2.LastManagerScan!=ScanB2){ScanB2=B2.LastManagerScan;ScansB2++;}
     if(B1!=null&&B1.LastManagerScan>=0&&B1.LastManagerScan!=ScanB1){ScanB1=B1.LastManagerScan;ScansB1++;}
    }
    private string Staffline(BusinessData b,ulong[] ids,Lot lot)
    {string s="";foreach(ulong id in ids){StaffData e=b==null?null:b.Employee(id);Sim x=Live(id);s+=Name(id).Split(' ')[0]+":"+(e==null?"gone":(e.Quit?"quit":e.SentHome?"home":e.Job.ToString()))+(x==null?"@none":x.LotCurrent==lot?"@lot":"@away")+"("+Act(x)+") ";}return s;}
    private void Go(Lot lot,float u,float v)
    {Vector3 c,fw,rt;float hf,hr;Service.Frame(lot,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);Massage.Move(Leader,c+rt*u+fw*v);}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;Scans();if(now>=NextRest){NextRest=now.AddSeconds(45);Rested(Leader);}
     if(now>=NextLog){NextLog=now.AddSeconds(6);
      Log("ESTATE_TICK; state="+State+"; b2(open="+(B2!=null&&B2.Open)+" duty="+(B2!=null&&B2.StaffOnDuty)+" scans="+ScansB2+" "+Staffline(B2,new ulong[]{Carla,Sergio,Marta},L2)+"); b1(open="+(B1!=null&&B1.Open)+" duty="+(B1!=null&&B1.StaffOnDuty)+" scans="+ScansB1+" "+Staffline(B1,new ulong[]{Nico,Gema},L1)+"); leader="+Act(Leader)+"@"+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId));}
     if(now<At)return false;
     if(now>Deadline){Issue("timeout in "+State);return Finish();}
     switch(State){
      case "wait_open":{
       // The manager-run schedules open both shops and call their staff without an owner on the lot.
       Sim carla=Live(Carla),marta=Live(Marta);
       if(B2.Open&&B2.StaffOnDuty&&carla!=null&&carla.LotCurrent==L2&&marta!=null&&marta.LotCurrent==L2){
        Note("manager_run_opened(other: open="+B2.Open+" ownerPresent="+BusinessManagers.OwnerPresent(B2)+" scans="+ScansB2+"; community: open="+B1.Open+" duty="+B1.StaffOnDuty+" scans="+ScansB1+")");
        Go(L2,1.5f,1f);F.AimAt(Goods2[0],"estate_customer_arrives");State="menus";At=now.AddSeconds(4);Deadline=now.AddMinutes(3);}
       return false;}
      case "menus":{
       if(Leader.LotCurrent!=L2){Go(L2,1.5f,1f);At=now.AddSeconds(2);return false;}
       string sign=Menu(Leader,Sign2),reg=Menu(Leader,Reg2),good=Menu(Leader,Goods2[0]),staff=Menu(Leader,Live(Carla));
       Note("customer_menus(sign=["+sign+"]; register=["+reg+"]; good=["+good+"]; cashier=["+staff+"])");
       foreach(string bad in new string[]{"Price","Prices","Stock","Hire","Fire","Manage","Promote","Close","Open","Assign","Sale","Unmark","Mark"}){
        foreach(string part in (sign+","+reg+","+good+","+staff).Split(','))if(part.Length>0&&part.Split('(')[0].IndexOf(bad,StringComparison.OrdinalIgnoreCase)>=0&&part.IndexOf("Browse")<0)Issue("customer offered owner-like option "+part);}
       State="buy";return false;}
      case "buy":{
       GameObject pick=null;StockData ps=null;foreach(GameObject g in Goods2){StockData s=Registry.StockFor(g);if(s!=null&&s.Available){pick=g;ps=s;break;}}
       if(pick==null)return Fail("no stock to buy at the other household's shop");
       FundsBefore=Leader.Household.FamilyFunds;WagesBefore=B1.WageExpenses;OtherBefore=Other.FamilyFunds;RevenueBefore=B2.Revenue;InvBefore=Leader.Inventory.AmountIn<GameObject>();
       if(!F.ClickRow(Leader,pick,typeof(Browse.Definition),"estate_buy",null))return Fail("Comprar not offered at the other household's shop");
       Held=pick;Log("ESTATE_BUY; item="+pick.GetType().Name+"; value="+ps.Value+"; funds="+FundsBefore);State="basket";Deadline=now.AddMinutes(3);return false;}
      case "basket":{
       VisitData v=Market.Visit(Leader,B2);if(v!=null&&v.BasketCount>0){Price=0;foreach(BasketItem b in v.BasketItems)Price+=b.Price;Log("ESTATE_BASKET; items="+v.BasketCount+"; price="+Price);F.AimAt(Reg2,"estate_checkout");State="paid";Deadline=now.AddMinutes(6);}
       return false;}
      case "paid":{
       long charged=FundsBefore-Leader.Household.FamilyFunds;VisitData v=Market.Visit(Leader,B2);
       if(charged>0&&(v==null||v.Completed||v.BasketCount==0)){
        Note("customer_paid(price="+Price+"; charged="+charged+"; ownerFundsDelta="+(Other.FamilyFunds-OtherBefore)+"; revenueDelta="+(B2.Revenue-RevenueBefore)+"; inventory="+InvBefore+"->"+Leader.Inventory.AmountIn<GameObject>()+"; cashier="+Act(Live(Carla))+")");
        long own=B1.WageExpenses-WagesBefore;if(charged-own!=Price)Issue("charged "+charged+" for a basket of "+Price+" (own wages "+own+")");if(B2.Revenue-RevenueBefore<=0)Issue("the other household's business recorded no revenue");
        State="second";At=now.AddSeconds(8);Deadline=now.AddMinutes(3);}
       return false;}
      case "second":{
       GameObject pick=null;foreach(GameObject g in Goods2){StockData s=Registry.StockFor(g);if(s!=null&&s.Available&&g!=Held){pick=g;break;}}
       if(pick==null){Issue("no second item for the sale test");State="community";return false;}
       FundsBefore=Leader.Household.FamilyFunds;InvBefore=Leader.Inventory.AmountIn<GameObject>();Held=pick;
       if(!F.ClickRow(Leader,pick,typeof(Browse.Definition),"estate_buy2",null)){Issue("second Comprar not offered");State="community";return false;}
       State="sell_wait";return false;}
      case "sell_wait":{
       VisitData v=Market.Visit(Leader,B2);if(v==null||v.BasketCount==0)return false;
       // The owner household sells the lot (native real estate sale) while the active Sim holds an unpaid basket.
       Sims3.Gameplay.RealEstate.PropertyData p=Other.RealEstateManager.FindProperty(L2);long before=Other.FamilyFunds;
       try{Other.RealEstateManager.SellProperty(p,false);}catch(ResetException){throw;}catch(Exception ex){Issue("SellProperty threw "+ex.GetType().Name+": "+ex.Message);}
       Log("ESTATE_SOLD; lot="+L2.LotId+"; proceeds="+(Other.FamilyFunds-before)+"; basket="+v.BasketCount);F.AimAt(Leader,"estate_lot_sold");State="after_sale";At=now.AddSeconds(25);Deadline=now.AddMinutes(2);return false;}
      case "after_sale":{
       VisitData v=Market.Visit(Leader,B2);int open=0;foreach(StockData s in Registry.Data.Stock)if(!s.Removed&&s.LotId==L2.LotId)open++;
       string held=Held==null?"null":Held.HasBeenDestroyed?"destroyed":(Held.Parent!=null?"on "+Held.Parent.GetType().Name:"loose")+"@"+(Held.LotCurrent==null?0:Held.LotCurrent.LotId)+(Leader.Inventory.Contains(Held)?"/inventory":"");
       Note("after_sale(registered="+(Registry.At(L2)!=null)+"; business="+Registry.Data.Businesses.Contains(B2)+"; visit="+(v!=null)+"; charged="+(FundsBefore-Leader.Household.FamilyFunds)+"; inventory="+InvBefore+"->"+Leader.Inventory.AmountIn<GameObject>()+"; item="+held+"; liveStock="+open+"; leader="+Act(Leader)+"; staff="+Staffline(B2,new ulong[]{Carla,Sergio,Marta},L2)+")");
       if(Registry.Data.Businesses.Contains(B2))Issue("business survived the sale of its lot");
       if(v!=null&&v.Receipt!=null&&v.Receipt.Completed)Issue("customer charged after the lot was sold");
       if(open>0&&(Registry.At(L2)==null||!Registry.At(L2).PublicCommunity))Issue(open+" stock entries still live on the sold lot");
       if(ModAct(Leader))Issue("active Sim still in mod interaction "+Act(Leader)+" 25 s after the sale");
       foreach(ulong id in new ulong[]{Carla,Sergio,Marta}){Sim s=Live(id);if(ModAct(s)&&!(s.CurrentInteraction is Browse)&&Market.Visit(s)==null&&!(s.CurrentInteraction!=null&&s.CurrentInteraction.GetType().Name=="BusinessSocialReceiver"))Issue(Name(id)+" still working ("+Act(s)+") after the sale");}
       State="community";At=now;Deadline=now.AddMinutes(4);return false;}
      case "community":{
       // Active household's community business run by Gema: check-in call by phone from another lot.
       Go(Home,2f,0f);Note("community_state(open="+B1.Open+"; duty="+B1.StaffOnDuty+"; manager="+BusinessManagers.HasAssignedManager(B1)+"; callAvailable="+BusinessManagers.CallAvailable(B1)+"; "+Staffline(B1,new ulong[]{Nico,Gema},L1)+")");
       bool avail=BusinessManagers.CallAvailable(B1);bool q=BusinessManagerCall.Queue(Leader,B1);Note("checkin_queued="+q+"; canCheckIn="+BusinessManagers.CanCheckIn(Leader));if(!q){if(avail)Issue("check-in call available but not queued");State="leave";return false;}
       F.AimAt(Leader,"estate_checkin");State="checkin";Deadline=now.AddMinutes(5);return false;}
      case "checkin":{
       bool calling=Leader.CurrentInteraction is BusinessManagerCall;foreach(InteractionInstance i in Leader.InteractionQueue.InteractionList)if(i is BusinessManagerCall)calling=true;
       if(!calling){Note("checkin_done(due="+BusinessManagers.CheckInDue(B1)+"; lastCheck="+B1.LastManagerCheck+")");if(BusinessManagers.CheckInDue(B1))Issue("check-in call ended without checking in");State="leave";}
       return false;}
      case "leave":{
       // Owner visits the community business, demotes the manager, then goes home: the business must close once.
       if(Step==0){Go(L1,0f,0f);Step=1;At=now.AddSeconds(6);return false;}
       if(Step==1){StaffData g=B1.Employee(Gema);Note("owner_on_community(present="+BusinessManagers.OwnerPresent(B1)+"; open="+B1.Open+"; demote="+(g!=null&&BusinessManagers.Demote(B1,g))+")");F.AimAt(Sign1,"estate_owner_on_community");Step=2;At=now.AddSeconds(6);return false;}
       if(Step==2){Go(Home,2f,0f);Log("ESTATE_MARK_OWNER_LEFT; lot="+L1.LotId);Step=3;At=now.AddSeconds(50);return false;}
       Log("ESTATE_MARK_OWNER_LEFT_END");Note("owner_left(open="+B1.Open+"; duty="+B1.StaffOnDuty+"; "+Staffline(B1,new ulong[]{Nico,Gema},L1)+")");
       if(B1.Open)Issue("community business stayed open with no owner or manager");
       Step=0;State="homeless";Deadline=now.AddMinutes(4);return false;}
      case "homeless":{
       // The staff household is evicted (no home in town); the owner reopens and calls the staff: homeless employees
       // who are not in the world quit (EMPLOYEE_HOMELESS_QUIT) instead of being instantiated from nowhere every tick.
       if(Step==0){Lot home=Staff.LotHome;if(home!=null)try{home.MoveOut(Staff);}catch(ResetException){throw;}catch(Exception ex){Issue("staff eviction threw "+ex.GetType().Name+": "+ex.Message);}
        Note("staff_evicted(home="+(Staff.LotHome==null?"none":Staff.LotHome.LotId.ToString())+"; nico="+(Live(Nico)!=null)+"; gema="+(Live(Gema)!=null)+")");Go(L1,0f,0f);Step=1;At=now.AddSeconds(6);return false;}
       if(Step==1){bool open=Market.SetOpen(B1,true);int called=Market.CallStaff(B1);Note("reopen_after_eviction(open="+open+"; called="+called+"; owns="+Market.OwnsBusinessProperty(B1)+")");Step=2;At=now.AddSeconds(45);return false;}
       StaffData n=B1.Employee(Nico),g=B1.Employee(Gema);Note("after_eviction(nico="+(n==null?"gone":n.Quit?"quit":n.SentHome?"home":"working")+"@"+(Live(Nico)==null?"none":Live(Nico).LotCurrent==L1?"lot":"away")+"; gema="+(g==null?"gone":g.Quit?"quit":g.SentHome?"home":"working")+"@"+(Live(Gema)==null?"none":Live(Gema).LotCurrent==L1?"lot":"away")+"; open="+B1.Open+")");
       Market.SetOpen(B1,false);Market.DismissStaff(B1);Go(Home,2f,0f);Step=0;State="residential";At=now.AddSeconds(4);Deadline=now.AddMinutes(5);return false;}
      case "residential":{
       if(Step==0){Go(R1,1.5f,1f);Step=1;At=now.AddSeconds(4);return false;}
       if(Step==1){bool open=Market.SetOpen(B3,true);Vector3 c,fw,rt;float hf,hr;Service.Frame(R1,out c,out fw,out rt,out hf,out hr);
        Oscar=OscarD.Instantiate(c+fw*Math.Min(hf-1f,5f));
        Note("residential_open(open="+open+"; ownerPresent="+BusinessManagers.OwnerPresent(B3)+"; home="+Market.IsHomeBusiness(B3)+"; oscar="+(Oscar!=null)+")");
        if(Oscar==null){Issue("Oscar not instantiated");State="sell_res";Step=0;return false;}
        if(!F.ClickRow(Oscar,Goods3[0],typeof(Browse.Definition),"estate_oscar_buy",null))Issue("Comprar not offered to the other household's Sim on the residential business");
        // The owner staffs the register from the start: a customer whose basket waits with nobody at the till leaves unpaid.
        if(!F.ClickRow(Leader,Reg3,typeof(WorkRegister.Definition),"estate_work_register",delegate(InteractionDefinition d){return !((WorkRegister.Definition)d).TheseCustomers;}))Issue("owner register work not offered on the residential business");
        OtherBefore=Other.FamilyFunds;RevenueBefore=B3.Revenue;F.AimAt(Goods3[0],"estate_residential_customer");Step=2;Deadline=now.AddMinutes(6);return false;}
       if(Step==2){VisitData v=null;Sim buyer=null;foreach(Sim m in Other.AllActors){VisitData x=Market.Visit(m,B3);if(x!=null&&x.BasketCount>0){v=x;buyer=m;break;}}
        if(v==null){if(B3.Revenue-RevenueBefore>0){Note("residential_basket(fast)");Step=3;}return false;}
        Note("residential_basket(buyer="+buyer.FirstName+"; items="+v.BasketCount+"; phase="+v.Phase+"; leader="+Act(Leader)+")");
        F.AimAt(Reg3,"estate_residential_register");Step=3;return false;}
       // Measured on the business: household funds also move for native reasons (Give Flowers costs 40, bills).
       if(Step==3){long rev=B3.Revenue-RevenueBefore;
        if(rev<=0){bool waiting=false;foreach(Sim m in Other.AllActors){VisitData x=Market.Visit(m,B3);if(x!=null&&x.BasketCount>0)waiting=true;}
         if(!waiting){Note("residential_checkout_abandoned(fundsDelta="+(OtherBefore-Other.FamilyFunds)+"; revenue="+rev+")");OtherBefore=Other.FamilyFunds;Step=2;}return false;}
        Note("residential_sale(revenueDelta="+rev+"; fundsDelta="+(OtherBefore-Other.FamilyFunds)+"; oscar="+Act(Oscar)+")");Step=0;State="sell_res";At=now.AddSeconds(6);return false;}
       return false;}
      case "sell_res":{
       // The active household sells its residential property with the business open and the owner on it.
       Sims3.Gameplay.RealEstate.PropertyData p=Leader.Household.RealEstateManager.FindProperty(R1);
       try{Leader.Household.RealEstateManager.SellProperty(p,false);}catch(ResetException){throw;}catch(Exception ex){Issue("residential SellProperty threw "+ex.GetType().Name+": "+ex.Message);}
       State="after_res";At=now.AddSeconds(20);return false;}
      case "after_res":{
       int open=0;foreach(StockData s in Registry.Data.Stock)if(!s.Removed&&s.LotId==R1.LotId)open++;
       Note("after_residential_sale(business="+Registry.Data.Businesses.Contains(B3)+"; liveStock="+open+"; subtype="+R1.ResidentialLotSubType+"; leader="+Act(Leader)+"; oscar="+Act(Oscar)+")");
       if(Registry.Data.Businesses.Contains(B3))Issue("residential business survived the sale of its lot");if(open>0)Issue(open+" stock entries still live on the sold residential lot");
       if(ModAct(Leader))Issue("active Sim still in "+Act(Leader)+" after the residential sale");
       return Finish();}
     }
     return false;
    }
    private bool Finish(){Log("ESTATE_DONE; issues="+Issues.Count);return true;}
    public void Report()
    {
     sKeepModal=DateTime.MinValue;Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     bool ok=!Failed&&Issues.Count==0;Log("ESTATE_REPORT; ok="+ok+"; issues="+Issues.Count+"; "+string.Join(" | ",Issues.ToArray())+"; "+string.Join("; ",Results.ToArray()));
     if(!Failed){R.Ok=ok;R.Detail+="estate: issues="+Issues.Count+" "+string.Join(" | ",Issues.ToArray())+"; ";}
     foreach(BusinessData b in new BusinessData[]{B1,B2,B3})try{if(b!=null&&Registry.Data.Businesses.Contains(b)){Market.SetOpen(b,false);Market.DismissStaff(b);Market.Unregister(b);}}catch(ResetException){throw;}catch(Exception ex){Log("ESTATE_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Leader!=null&&L1!=null){Sims3.Gameplay.RealEstate.PropertyData p=Leader.Household.RealEstateManager.FindProperty(L1);if(p!=null)Leader.Household.RealEstateManager.RemoveFromProperties(p);}}catch(ResetException){throw;}catch(Exception ex){Log("ESTATE_TEARDOWN_FAIL; "+ex.Message);}
     try{if(FundsStart>=0)Leader.Household.ModifyFamilyFunds((int)(FundsStart-Leader.Household.FamilyFunds));}catch(ResetException){throw;}catch(Exception){}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("ESTATE_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Leader!=null&&Home!=null&&Leader.LotCurrent!=Home)Go(Home,2f,0f);}catch(ResetException){throw;}catch(Exception){}
    }
   }
   // 0.38.39 formal employment (user, 13/12/2026): every employee holds EmployeeOccupation while he works for a
   // business, so story progression no longer sees him unemployed. Checks the post through hire, a native transfer
   // (what NRaas does), retirement, promotion, a Sim the player controls (career panel and native quit), firing and
   // the end of the business; the occupation must never stay in QuitCareers or as a pension.
   public void FormalJobScenario(ScenarioResult r)
   {
    Formal f=new Formal(this,r);
    Add("formal_build",delegate{return f.Build();});
    Add("formal_run",delegate{return f.Run();});
    Do("formal_report",delegate{f.Report();});
   }
   public sealed class Formal
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign;
    private int Step,OwnedStart=-1,WageBefore;private bool Failed;private DateTime Deadline,At;private ulong A,Fired,Mate,Ret,Dlg;private double LoyalBefore;private readonly List<string> Results=new List<string>();
    public Formal(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="formal="+why+"; ";Log("FORMAL_BENCH_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("FORMAL_BENCH_RESULT; "+s);}
    private static SimDescription D(ulong id){return SimDescription.Find(id);}
    private static EmployeeOccupation Job(ulong id){SimDescription d=D(id);return d==null?null:d.Occupation as EmployeeOccupation;}
    private static bool Residue(ulong id){SimDescription d=D(id);return d!=null&&d.CareerManager!=null&&(d.CareerManager.QuitCareers.ContainsKey(EmployeeOccupation.Id)||d.CareerManager.RetiredCareer is EmployeeOccupation);}
    private static string Describe(ulong id){SimDescription d=D(id);if(d==null)return id+":gone";Sims3.Gameplay.Careers.Occupation o=d.Occupation;return d.FullName+":"+(o==null?"none":o.GetType().Name+"/"+o.CareerName+"/"+o.CurLevelJobTitle+"/L"+o.CareerLevel+"/pay="+o.PayPerHourOrStipend+"/work="+o.GetHoursUntilWorkString())+(Residue(id)?"/RESIDUE":"");}
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("FORMAL_BENCH_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false))return null;o.SetForward(fw);o.AddToWorld();return o;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("formal");
     BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,4f),fw,"sign");if(Sign==null)return Fail("sign");
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda del empleo");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Sales,StaffJob.Sales,StaffJob.Sales});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     if(Staff.Hired.Count<4)return Fail("hired "+Staff.Hired.Count+" of 4");A=Staff.Hired[0];Fired=Staff.Hired[1];Ret=Staff.Hired[2];Dlg=Staff.Hired[3];
     foreach(SimDescription d in Household.ActiveHousehold.SimDescriptions)if(d!=Leader.SimDescription&&d.TeenOrAbove&&d.Occupation==null&&d.CreatedSim!=null){Mate=d.SimDescriptionId;break;}
     Step=0;Deadline=DateTime.UtcNow.AddSeconds(60);At=DateTime.UtcNow.AddSeconds(2);return true;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(Failed)return true;if(now<At)return false;
     switch(Step)
     {
      case 0:{ // hired: both hold the post of this business, with its name, title and the wage
       foreach(ulong id in Staff.Hired){EmployeeOccupation j=Job(id);StaffData e=B.Employee(id);
        if(j==null)return Fail("no formal post after hire: "+Describe(id));
        if(j.CareerName!="Tienda del empleo"||j.CurLevelJobTitle!=OFBLocalization.Text("Empleado")||e==null||(int)j.PayPerHourOrStipend!=e.HourlyWage||j.CareerLevel!=1)return Fail("post data "+Describe(id));
        if(j.IsAtWork||j.ShouldBeAtWork()||Residue(id))return Fail("post state "+Describe(id));}
       Note("hired "+Describe(A)+" | "+Describe(Fired));
       // NRaas FindJob / native AcquireOccupation: LeaveJob(kTransfered) before the new job. The post goes...
       Job(A).LeaveJob(false,Sims3.Gameplay.Careers.Career.LeaveJobReason.kTransfered);
       if(D(A).Occupation!=null||Residue(A))return Fail("transfer kept the post "+Describe(A));
       Step=1;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;}
      case 1: // ...and the business gives it back on its next tick
       if(Job(A)==null){if(now>Deadline)return Fail("post not restored after transfer "+Describe(A));At=now.AddSeconds(1);return false;}
       Note("restored "+Describe(A));
       {StaffData e=B.Employee(A);e.Manager=true;string title=Job(A).CurLevelJobTitle;int level=Job(A).CareerLevel;e.Manager=false;
        if(title!=OFBLocalization.Text("Gerente")||level!=2)return Fail("manager title "+title+" L"+level);Note("manager title "+title);}
       // Family of the owner cannot be staff (0.38.38), so the Sims the player controls never hold the post here.
       // A native quit of an employee the player does not control (NRaas, events) only drops the post: he stays on the staff and gets it back.
       Job(A).LeaveJob(true,Sims3.Gameplay.Careers.Career.LeaveJobReason.kQuit);
       if(D(A).Occupation!=null||Residue(A)||B.Employee(A)==null)return Fail("npc quit "+Describe(A)+"; staff="+(B.Employee(A)!=null));
       Mate=0;Step=7;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
       {StaffData m=new StaffData();m.SimId=Mate;m.HourlyWage=15;m.SentHome=true;m.Unassigned=true;B.Employees.Add(m);}
       Step=2;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 2: // a Sim of the owning household the player controls gets the post when he has no job
       if(Job(Mate)==null){if(now>Deadline)return Fail("housemate without post "+Describe(Mate));At=now.AddSeconds(1);return false;}
       Note("housemate "+Describe(Mate));
       try{PlumbBob.ForceSelectActor(D(Mate).CreatedSim);}catch(ResetException){throw;}catch(Exception ex){return Fail("select "+ex.Message);}
       try{Sims3.UI.Hud.HudController.SetInfoState(Sims3.UI.Hud.InfoState.Career);}catch(ResetException){throw;}catch(Exception ex){return Fail("career panel "+ex.GetType().Name+": "+ex.Message);}
       Log("FORMAL_PANEL; shown for "+D(Mate).FullName);Step=3;At=now.AddSeconds(6);return false;
      case 3: // quitting from the native UI is resigning from the business
       {Job(Mate).LeaveJob(true,Sims3.Gameplay.Careers.Career.LeaveJobReason.kQuit);bool quit=B.Employee(Mate)==null;
        try{PlumbBob.ForceSelectActor(Leader);}catch(ResetException){throw;}catch(Exception){}
        if(D(Mate).Occupation!=null||Residue(Mate)||!quit)return Fail("native quit "+Describe(Mate)+"; resigned="+quit);Note("native quit resigned "+Describe(Mate));}
       Step=4;At=now.AddSeconds(1);return false;
      case 4: // firing: the post goes on the next tick, with no residue
       {StaffData e=B.Employee(Fired);Market.SendEmployeeHome(B,e);e.Quit=true;}
       Step=5;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 5:
       if(Job(Fired)!=null||Residue(Fired)){if(now>Deadline)return Fail("fired kept the post "+Describe(Fired));At=now.AddSeconds(1);return false;}
       Note("fired "+Describe(Fired));if(Mate!=0&&(Job(Mate)!=null||Residue(Mate)))return Fail("quit housemate got the post back "+Describe(Mate));
       Market.Unregister(B);Step=6;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 7:
       if(Job(A)==null){if(now>Deadline)return Fail("post not restored after npc quit "+Describe(A));At=now.AddSeconds(1);return false;}
       Note("npc quit restored "+Describe(A));
       // 0.38.39 dream-job offer: the bench marks any foreign career as the dream job and answers the owner's dialog.
       EmployeeOffers.BenchDream=delegate(Sims3.Gameplay.Careers.Occupation j){return !(j is EmployeeOccupation);};
       EmployeeOffers.BenchChooser=delegate(int raise){Log("FORMAL_OFFER_RAISE; offered="+raise);return EmployeeOffers.Choice.Raise;};EmployeeOffers.BenchRoll=10;
       WageBefore=B.Employee(A).HourlyWage;if(!Offer(A))return Fail("no native career to offer "+Describe(A));
       Step=10;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 10: // raise, roll 10 < 70: stays with the raise, the post back and a week of loyalty
       {StaffData e=B.Employee(A);if(e==null)return Fail("raise: left the business "+Describe(A));
        if(Job(A)==null){if(now>Deadline)return Fail("raise: post not restored "+Describe(A));At=now.AddSeconds(1);return false;}
        if(e.HourlyWage<=WageBefore||e.DreamLoyalUntil<=Bootstrap.Now)return Fail("raise: wage "+WageBefore+"->"+e.HourlyWage+"; loyal="+e.DreamLoyalUntil);
        Note("raise stays "+Describe(A)+" wage "+WageBefore+"->"+e.HourlyWage);WageBefore=e.HourlyWage;LoyalBefore=e.DreamLoyalUntil;}
       EmployeeOffers.BenchChooser=delegate(int raise){Log("FORMAL_OFFER_UNEXPECTED; loyal employee was asked");return EmployeeOffers.Choice.LetGo;};
       if(!Offer(A))return Fail("no native career to offer again "+Describe(A));Step=11;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 11: // within the week: taken back silently, no question, same wage
       {StaffData e=B.Employee(A);if(e==null)return Fail("loyal: left the business "+Describe(A));
        if(Job(A)==null){if(now>Deadline)return Fail("loyal: post not restored "+Describe(A));At=now.AddSeconds(1);return false;}
        if(e.HourlyWage!=WageBefore||e.DreamLoyalUntil!=LoyalBefore)return Fail("loyal: wage/loyalty changed");Note("loyal silently restored "+Describe(A));
        e.DreamLoyalUntil=0;}
       EmployeeOffers.BenchChooser=delegate(int raise){return EmployeeOffers.Choice.Convince;};EmployeeOffers.BenchRoll=90;
       if(!Offer(A))return Fail("no native career to offer a third time "+Describe(A));Step=12;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 12: // convince, roll 90 >= 50: resigns and keeps the dream career
       if(B.Employee(A)!=null){if(now>Deadline)return Fail("convince: did not resign "+Describe(A));At=now.AddSeconds(1);return false;}
       if(D(A).Occupation==null||D(A).Occupation is EmployeeOccupation||Residue(A))return Fail("convince: career "+Describe(A));Note("convince fails, resigns "+Describe(A));
       // Retirement (MasterController / NRaas RetirementScenario): the employment ends, no pension from the post.
       Job(Ret).RetireNoConfirmation();Step=13;Deadline=now.AddSeconds(120);At=now.AddSeconds(1);return false;
      case 13:
       if(B.Employee(Ret)!=null)return Fail("retired employee still on staff "+Describe(Ret));
       if(Job(Ret)!=null||Residue(Ret)){if(now>Deadline)return Fail("retirement residue "+Describe(Ret));At=now.AddSeconds(1);return false;}
       Note("retired and left "+Describe(Ret));
       // The real three-button dialog: the bench dismisses it like Esc after 1.5 s (video frame review).
       EmployeeOffers.BenchChooser=null;EmployeeOffers.BenchRoll=-1;if(!Offer(Dlg))return Fail("no native career for the dialog "+Describe(Dlg));
       Step=14;Deadline=now.AddSeconds(120);At=now.AddSeconds(1);return false;
      case 14:
       {StaffData e=B.Employee(Dlg);bool decided=e==null||Job(Dlg)!=null;
        if(!decided){if(now>Deadline)return Fail("dialog: no decision "+Describe(Dlg));At=now.AddSeconds(1);return false;}
        Note("dialog decided "+(e==null?"left":"stayed")+" "+Describe(Dlg));}
       EmployeeOffers.BenchDream=null;Step=4;At=now.AddSeconds(1);return false;
      case 6: // the business ends: nobody keeps the post
       if(Job(A)!=null||Residue(A)){if(now>Deadline)return Fail("ended business kept the post "+Describe(A));At=now.AddSeconds(1);return false;}
       Note("business ended "+Describe(A));return true;
     }
     return true;
    }
    // A native career with a location in this world, given the way NRaas FindJob does (AcquireOccupation).
    private bool Offer(ulong id)
    {
     // NRaas FindJobScenario.AcquireOccupation works on the CareerManager: the employee is usually at home, not instantiated.
     SimDescription d=D(id);Sim s=Leader;if(d==null||d.CareerManager==null||s==null){Log("FORMAL_OFFER_FAIL; no Sim "+id);return false;}
     foreach(Sims3.Gameplay.Careers.OccupationNames n in new Sims3.Gameplay.Careers.OccupationNames[]{Sims3.Gameplay.Careers.OccupationNames.Criminal,Sims3.Gameplay.Careers.OccupationNames.Business,Sims3.Gameplay.Careers.OccupationNames.Political,Sims3.Gameplay.Careers.OccupationNames.Science,Sims3.Gameplay.Careers.OccupationNames.Medical,Sims3.Gameplay.Careers.OccupationNames.Culinary,Sims3.Gameplay.Careers.OccupationNames.Music,Sims3.Gameplay.Careers.OccupationNames.Military,Sims3.Gameplay.Careers.OccupationNames.LawEnforcement,Sims3.Gameplay.Careers.OccupationNames.Journalism})
     {
      Sims3.Gameplay.Careers.CareerLocation loc=null;string how="closest";try{loc=Sims3.Gameplay.Careers.Career.FindClosestCareerLocation(s,n);}catch(ResetException){throw;}catch(Exception ex){how=ex.GetType().Name;}
      if(loc==null){Sims3.Gameplay.Careers.Career c=Sims3.Gameplay.Careers.CareerManager.GetStaticOccupation(n) as Sims3.Gameplay.Careers.Career;if(c!=null&&c.Locations!=null)foreach(Sims3.Gameplay.Careers.CareerLocation l in c.Locations)if(l!=null){loc=l;how="list";break;}}
      if(loc==null){Log("FORMAL_OFFER_SKIP; "+n+"; no location; "+how);continue;}bool ok=false;
      try{
       Sims3.Gameplay.Careers.CareerManager cm=d.CareerManager;Sims3.Gameplay.Careers.AcquireOccupationParameters p=new Sims3.Gameplay.Careers.AcquireOccupationParameters(loc,false,false);
       Sims3.Gameplay.Careers.Occupation proto=Sims3.Gameplay.Careers.CareerManager.GetStaticOccupation(n);Sims3.Gameplay.Careers.Occupation job=proto==null?null:proto.Clone();if(job==null){Log("FORMAL_OFFER_SKIP; "+n+"; no career");continue;}
       if(cm.Occupation!=null)cm.Occupation.LeaveJob(false,Sims3.Gameplay.Careers.Career.LeaveJobReason.kTransfered);
       job.OwnerDescription=d;job.mDateHired=SimClock.CurrentTime();job.mAgeWhenJobFirstStarted=d.Age;
       job.SetAttributesForNewJob(loc,p.LotId,p.CharacterImportRequest);cm.UpdateCareerUI();ok=d.Occupation==job;
      }catch(ResetException){throw;}catch(Exception ex){Log("FORMAL_OFFER_ERROR; "+n+"; "+ex.GetType().Name+": "+ex.Message);}
      Log("FORMAL_OFFER; sim="+id+"; career="+n+"; ok="+ok+"; now="+Describe(id));if(ok)return true;
     }
     return false;
    }
    public void Report()
    {
     EmployeeOffers.BenchDream=null;EmployeeOffers.BenchChooser=null;EmployeeOffers.BenchRoll=-1;
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("FORMAL_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     if(!Failed){R.Ok=true;R.Detail+="formal ok ("+Results.Count+" checks); ";}
     Log("FORMAL_BENCH_REPORT; ok="+(!Failed)+"; "+string.Join(" | ",Results.ToArray()));
    }
   }
   // 0.38.41: First Simoleon Award, merchandise condition (TS2 crapness), abandoned bag expiry and the
   // ordinary-conversation buy bar (TS2 STRtoBuyBar) on the real game.
   public void OfbGapsScenario(ScenarioResult r)
   {
    Gaps g=new Gaps(this,r);
    Add("gaps_build",delegate{return g.Build();});
    Add("gaps_run",delegate{return g.Run();});
    Do("gaps_report",delegate{g.Report();});
   }
   public sealed class Gaps
   {
    public CustomerBag[] Bags;
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Customer;private Lot Home;private BusinessData B;private GameObject Sign;private FirstSimoleonAward Award;private VisitData Visit;
    private int Step,OwnedStart=-1,Chats,MeasuredStart;private bool Failed,SawView;private DateTime Deadline,At;private Vector3 Fw,Rt,C,HomeSpot;private readonly List<string> Results=new List<string>();
    public Gaps(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="gaps="+why+"; ";Log("GAPS_BENCH_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("GAPS_BENCH_RESULT; "+s);}
    private static void Camera(Vector3 eye,Vector3 target,string key){try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key="+key);}
    private GameObject Put(GameObject o,Vector3 at,Vector3 fw,string what)
    {
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("GAPS_BENCH_PLACE_FAIL; "+what);return null;}o.SetForward(fw);o.AddToWorld();return o;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;Rested(Leader);
     BusinessData old=Registry.At(Home);if(old!=null)Market.Unregister(old);
     float hf,hr;Service.Frame(Home,out C,out Fw,out Rt,out hf,out hr);Cardinal(ref Fw,ref Rt);
     GameObject sign=null;try{sign=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("GAPS_BENCH_OBJECT_FAIL; sign; "+ex.Message);}
     Sign=Put(sign,C+Fw*Math.Min(hf-1.5f,4f),Fw,"sign");if(Sign==null)return Fail("sign");
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda del primer simoleón");if(B==null)return Fail("Market.Create refused the home lot");
     Step=0;At=DateTime.UtcNow.AddSeconds(2);Deadline=At.AddSeconds(60);return true;
    }
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(Failed)return true;if(now<At)return false;
     switch(Step)
     {
      case 0:{ // First Simoleon Award: delivered once to the owner's inventory, then hung on a wall next to a door
       if(B.FirstSaleAwarded||B.FirstSimoleonDelivered)return Fail("a new business already has the first sale");
       B.FirstSaleAwarded=true;FirstSimoleonReward.Deliver(B);Award=B.FirstSimoleonObject as FirstSimoleonAward;
       if(!B.FirstSimoleonDelivered||Award==null||Award.HasBeenDestroyed)return Fail("award not delivered");
       bool held=Leader.Inventory.Contains(Award);if(!held)return Fail("award not in the owner's inventory");
       FirstSimoleonReward.Deliver(B);if(B.FirstSimoleonObject!=Award)return Fail("second delivery replaced the award");
       Note("award: name="+Award.GetLocalizedName()+"; business="+Award.BusinessName+"; owner="+Award.OwnerName+"; inventory="+held);
       // The bench home lot is emptied (no walls): hang it beside the nearest real door of any lot, next to a native
       // base-game painting (PaintingHomeSweetHome, the wall-plane donor) placed the same way on the other side.
       Door door=null;float best=float.MaxValue;foreach(Door d in Sims3.Gameplay.Queries.GetObjects<Door>()){if(d==null||!d.InWorld||d.LotCurrent==null||d.LotCurrent.IsWorldLot)continue;float dd=(d.Position-Leader.Position).LengthSqr();if(dd<best){best=dd;door=d;}}
       HomeSpot=Leader.Position;
       // The emptied bench world has no walls at all: then both hang on the same free-standing wall plane.
       if(!Leader.Inventory.TryToRemove(Award))return Fail("award cannot leave the inventory");F.Owned.Add(Award);
       Vector3 fw=door!=null?door.ForwardVector:-Fw,right=new Vector3(fw.z,0,-fw.x),origin=door!=null?door.Position:Leader.Position+Fw*3f,at=origin+right*1.5f;
       Award.SetPosition(at);Award.SetForward(fw);Award.AddToWorld();
       GameObject painting=null;try{painting=GlobalFunctions.CreateObjectOutOfWorld("PaintingHomeSweetHome")as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("GAPS_BENCH_PAINTING_FAIL; "+ex.Message);}
       if(painting!=null){F.Owned.Add(painting);painting.SetPosition(origin-right*1.5f+right*.6f);painting.SetForward(fw);painting.AddToWorld();}
       Note("award on wall: door="+(door==null?"none (free-standing plane)":door.GetType().Name+"; lot="+door.LotCurrent.LotId)+"; at="+at+"; forward="+fw+"; inWorld="+Award.InWorld+"; reference painting="+(painting!=null));
       if(door!=null)Leader.SetPosition(at+fw*1.6f);
       Camera(at+fw*2.6f+new Vector3(0,1.7f,0),at+new Vector3(0,1.75f,0),"award_front");Step=1;At=now.AddSeconds(6);return false;}
      case 1:{ // native side views of the wall plane
       Vector3 fw=Award.ForwardVector,right=new Vector3(fw.z,0,-fw.x),at=Award.Position;
       Camera(at+fw*1.6f+right*1.6f+new Vector3(0,1.6f,0),at+new Vector3(0,1.75f,0),"award_side");Log("GAPS_BENCH_TIME; "+SimClock.CurrentTime());Step=2;At=now.AddSeconds(5);return false;}
      case 2:{ // «Ver»: the TS2 View text
       InteractionInstance view=ViewFirstSimoleonAward.Singleton.CreateInstance(Award,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
       if(view==null||!Leader.InteractionQueue.Add(view))return Fail("View not queued");
       Vector3 fw=Award.ForwardVector;Camera(Award.Position+fw*4.5f+new Vector3(0,2.6f,0),Award.Position+new Vector3(0,1.2f,0),"award_view");
       Step=3;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 3:{
       bool viewing=Leader.CurrentInteraction is ViewFirstSimoleonAward;if(viewing)SawView=true;
       if(!SawView||viewing){if(now>Deadline)return Fail("View did not run (current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+")");At=now.AddSeconds(1);return false;}
       Note("view ran");Leader.SetPosition(HomeSpot);Step=4;At=now.AddSeconds(4);return false;}
      case 4:{ // merchandise condition: TS2 values, then a live broken and dirty plumbing fixture
       string table=MerchandiseConditionRules.Score(MerchandiseFamily.ShowerOrBath,true,true)+","+MerchandiseConditionRules.Score(MerchandiseFamily.Sink,true,true)+","+MerchandiseConditionRules.Score(MerchandiseFamily.Toilet,true,true)+","+MerchandiseConditionRules.Score(MerchandiseFamily.Toilet,false,true)+","+MerchandiseConditionRules.Score(MerchandiseFamily.Cooking,true,true)+","+MerchandiseConditionRules.Score(MerchandiseFamily.Other,true,true);
       if(table!="50,40,50,35,15,0")return Fail("rule table "+table);
       GameObject fixture=null;foreach(GameObject o in Home.GetObjects<GameObject>()){MerchandiseFamily f=MerchandiseCondition.Family(o);if((f==MerchandiseFamily.Toilet||f==MerchandiseFamily.Sink||f==MerchandiseFamily.ShowerOrBath)&&o.IsRepairable&&o.IsCleanable){fixture=o;if(f==MerchandiseFamily.Toilet)break;}}
       if(fixture==null)foreach(string name in new string[]{"ToiletCheap","SinkPedestalTraditional"}){
        GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(name)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("GAPS_BENCH_FIXTURE_FAIL; "+name+"; "+ex.Message);}
        Log("GAPS_BENCH_FIXTURE_TRY; "+name+"; "+(o==null?"none":o.GetType().FullName));
        if(o==null||MerchandiseCondition.Family(o)==MerchandiseFamily.Other)continue;
        // FindGoodLocation refuses plumbing on the emptied bench lot: place it directly (the score reads components only).
        F.Owned.Add(o);o.SetForward(-Fw);o.SetPosition(Leader.Position+Rt*2.5f);o.AddToWorld();
        Log("GAPS_BENCH_FIXTURE; "+name+"; inWorld="+o.InWorld+"; repairable="+o.IsRepairable+"; cleanable="+o.IsCleanable);
        if(o.IsRepairable&&o.IsCleanable){fixture=o;break;}}
       if(fixture==null){Note("merchandise: rules "+table+"; no plumbing fixture on the lot for the live check");Step=6;At=now.AddSeconds(1);return false;}
       StockData s=new StockData{Display=fixture};int clean=MerchandiseCondition.Score(s);MerchandiseFamily fam=MerchandiseCondition.Family(fixture);
       fixture.Repairable.BreakObject();fixture.Cleanable.ForceDirty();int bad=MerchandiseCondition.Score(s),expected=MerchandiseConditionRules.Score(fam,true,true);
       double i0=CustomerRules.InitialInterest(100,100,-60,50,0,0,false,false,1,false),i1=CustomerRules.InitialInterest(100,100,-60,50,0,bad,false,false,1,false);
       Note("merchandise: "+fixture.GetType().Name+" family="+fam+"; clean="+clean+"; broken+dirty="+bad+" (expected "+expected+"); initial interest "+i0+" -> "+i1+"; rules "+table);
       if(bad!=expected||clean>expected)return Fail("live crapness "+clean+"/"+bad+" expected "+expected);
       Camera(fixture.Position+fixture.ForwardVector*2.5f+new Vector3(0,1.8f,0),fixture.Position+new Vector3(0,.5f,0),"broken_dirty_fixture");
       Step=6;At=now.AddSeconds(5);return false;}
      case 6:{ // abandoned bags: old expires (items back to stock), fresh stays, pre-0.38.41 starts its clock
       Bags=new CustomerBag[3];CustomerBag[] bags=Bags;double t=Bootstrap.Now;
       for(int i=0;i<3;i++){CustomerBag bag=GlobalFunctions.CreateObjectOutOfWorld(CustomerBasket.Factory(true,i),ProductVersion.BaseGame) as CustomerBag;if(bag==null)return Fail("bag "+i);
        bag.Business=B;bag.Abandoned=true;bag.Items=new List<BasketItem>();bag.ApplyGrade(i,true);if(Put(bag,Leader.Position+Rt*(1.2f+i*.8f),Fw,"bag"+i)==null)return Fail("bag place "+i);bags[i]=bag;}
       bags[0].AbandonedAt=t-CustomerBasket.AbandonedBagLifetime-1;bags[1].AbandonedAt=t-10;bags[2].AbandonedAt=0;
       Camera(Leader.Position+Fw*4f+new Vector3(0,2.5f,0),Leader.Position+Rt*2f,"bags_before");
       CustomerBasket.ExpireAbandoned(t);
       // Settle() returns the items and calls Destroy(); the native destroy completes on a later tick (checked in step 7).
       string state=!bags[0].Abandoned+","+!bags[1].Abandoned+","+!bags[2].Abandoned+","+(bags[2].AbandonedAt==t);
       Note("bags expired/fresh/legacy="+state+"; lifetime="+CustomerBasket.AbandonedBagLifetime+" min");
       if(state!="True,False,False,True")return Fail("bag expiry "+state);
       Step=7;At=now.AddSeconds(4);return false;}
      case 7:{ // a real customer and a native «Chat»: TS2 STRtoBuyBar on the liking change
       Camera(Leader.Position+Fw*4f+new Vector3(0,2.5f,0),Leader.Position+Rt*2f,"bags_after");
       string gone=(Bags[0].HasBeenDestroyed||!Bags[0].InWorld)+","+(Bags[1].HasBeenDestroyed||!Bags[1].InWorld)+","+(Bags[2].HasBeenDestroyed||!Bags[2].InWorld);
       Note("bags gone after expiry tick="+gone);if(gone!="True,False,False")return Fail("expired bag still in world "+gone);
       SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return Fail("customer MakeSim");
       d.FirstName="Clara";d.LastName="Cliente";Household h=Household.Create();h.SetName("OFB Bench Customer");h.Add(d);
       Customer=d.Instantiate(Leader.Position+Fw*1.5f);if(Customer==null)return Fail("customer Instantiate");
       BusinessSession session=Market.Session(B,true);if(session==null)return Fail("no session");Visit=session.Admit(Customer);if(Visit==null)return Fail("Admit refused the customer");
       CustomerBrain brain=CustomerBehaviour.Brain(Visit);brain.Interest=50;Note("customer admitted "+d.FullName+"; buy bar 50");
       Step=8;At=now.AddSeconds(3);return false;}
      case 8:{
       MeasuredStart=CustomerConversation.Measured;Chats++;
       InteractionInstance chat=new Sims3.Gameplay.Socializing.SocialInteractionA.Definition("Chat",new string[0],null,false).CreateInstance(Customer,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
       if(chat==null||!Leader.InteractionQueue.Add(chat))return Fail("Chat not queued");
       Camera(Leader.Position+Fw*3.5f+Rt*1.5f+new Vector3(0,2.2f,0),Customer.Position,"chat_"+Chats);
       Step=9;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;}
      case 9:{
       if(CustomerConversation.Measured==MeasuredStart||CustomerConversation.LastCustomer!=Customer.SimDescription.SimDescriptionId){if(now>Deadline)return Fail("no measured social (current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name)+")");At=now.AddSeconds(1);return false;}
       int points=CustomerConversation.Points(CustomerConversation.LastAfter-CustomerConversation.LastBefore);
       double expected=points!=0&&CustomerConversation.LastInterestBefore>=0?CustomerRules.ClampSocialInterest(CustomerConversation.LastInterestBefore+points):CustomerConversation.LastInterestBefore;
       Note("chat "+Chats+": liking "+CustomerConversation.LastBefore+" -> "+CustomerConversation.LastAfter+"; points="+CustomerConversation.LastPoints+"; buy bar "+CustomerConversation.LastInterestBefore+" -> "+CustomerConversation.LastInterestAfter+"; brain="+Visit.Shopping.Interest);
       if(points!=CustomerConversation.LastPoints||Math.Abs(expected-CustomerConversation.LastInterestAfter)>0.001)return Fail("buy bar formula");
       if(CustomerConversation.LastPoints==0&&Chats<4){Step=8;At=now.AddSeconds(2);return false;}
       if(CustomerConversation.LastPoints<=0)return Fail("a native Chat never raised the buy bar (x"+CustomerConversation.LikingToStr+")");
       return true;}
     }
     return true;
    }
    public void Report()
    {
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("GAPS_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     if(!Failed){R.Ok=true;R.Detail+="gaps ok ("+Results.Count+" checks); ";}
     Log("GAPS_BENCH_REPORT; ok="+(!Failed)+"; "+string.Join(" | ",Results.ToArray()));
    }
   }
   // 0.38.43 (user: «Oculto nativo propio», «Sumar la del oculto»): the Servo needs in a native occult entry. A real
   // Servo is made from a CraftServo; then low power, a full motive rebuild, a vampire Servo and a removed entry.
   public void ServoOccultScenario(ScenarioResult r)
   {
    ServoNeedsBench s=new ServoNeedsBench(this,r);
    Add("servo_build",delegate{return s.Build();});
    Add("servo_run",delegate{return s.Run();});
    Do("servo_report",delegate{s.Report();});
   }
   public sealed class ServoNeedsBench
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Servo;private Lot Home;private WorkbenchServoState State;
    private int Step,OwnedStart=-1;private bool Failed;private float PowerBefore,FunBefore;private DateTime Deadline,At;private Vector3 Fw,Rt,C;private readonly List<string> Results=new List<string>();
    public ServoNeedsBench(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="servo="+why+"; ";Log("SERVO_BENCH_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("SERVO_BENCH_RESULT; "+s);}
    private static void Camera(Vector3 eye,Vector3 target,string key){try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key="+key);}
    // The HUD ignores SetInfoState from the simulator thread: open the needs panel from a UI one-shot task.
    private static void Panel(){try{Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{try{Sims3.UI.Hud.HudController.SetInfoState(Sims3.UI.Hud.InfoState.Motives);}catch(Exception ex){Log("SERVO_BENCH_PANEL; "+ex.Message);}})));}catch(ResetException){throw;}catch(Exception ex){Log("SERVO_BENCH_PANEL; "+ex.Message);}}
    // WorkbenchServoHud rows as drawn: visible, caption and top edge, read from its private row list.
    private static string HudRows(){try{System.Reflection.FieldInfo f=typeof(WorkbenchServoHud).GetField("Rows",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);System.Collections.IList rows=f==null?null:f.GetValue(null)as System.Collections.IList;if(rows==null||rows.Count==0)return "no rows";List<string> parts=new List<string>();
     foreach(object row in rows){System.Type t=row.GetType();WindowBase root=t.GetField("Root").GetValue(row)as WindowBase;Text text=t.GetField("Text").GetValue(row)as Text;parts.Add((root!=null&&root.Visible?"V":"-")+":"+(text==null?"?":text.Caption)+"@"+(root==null?0:(int)root.Area.TopLeft.y));}
     return string.Join(" | ",parts.ToArray());}catch(ResetException){throw;}catch(Exception ex){return "rows error "+ex.Message;}}
    private void Look(string key){Panel();Log("SERVO_BENCH_HUD; key="+key+"; "+HudRows());Vector3 at=Servo.Position;Camera(at+Servo.ForwardVector*3.2f+new Vector3(0,1.6f,0),at+new Vector3(0,1f,0),key);}
    private string Motive(CommodityKind kind){Motive m=Servo.Motives.GetMotive(kind);return m==null?"none":m.Value.ToString("0.#")+(m.HasDecay?"":"/frozen");}
    private string Needs(){return "power="+State.Power+"; battery="+Motive(CommodityKind.BatteryPower)+"; fun="+Motive(CommodityKind.Fun)+"; social="+Motive(CommodityKind.Social)+"; hunger="+Motive(CommodityKind.Hunger)+"; bladder="+Motive(CommodityKind.Bladder)+"; hygiene="+Motive(CommodityKind.Hygiene)+"; energy="+Motive(CommodityKind.Energy)+"; thirst="+Motive(CommodityKind.VampireThirst)+"; attached="+WorkbenchServoOccultMotives.Attached(Servo.SimDescription)+"; occultFlags="+Servo.SimDescription.OccultManager.CurrentOccultTypes+"; action="+(Servo.CurrentInteraction==null?"none":Servo.CurrentInteraction.GetType().Name);}
    private string Buffs(){List<string> names=new List<string>();foreach(BuffInstance b in Servo.BuffManager.Buffs)names.Add(b.Guid.ToString());return string.Join(",",names.ToArray());}
    // Every Servo base need must be full and frozen when it exists; the battery carries the mod power.
    private string Shape(){
     Motive battery=Servo.Motives.GetMotive(CommodityKind.BatteryPower);if(battery==null)return "no battery need";if(battery.HasDecay)return "battery decays natively";if(Math.Abs(battery.Value-WorkbenchServoRules.Clamp(State.Power))>0.5f)return "battery "+battery.Value+" != power "+State.Power;
     foreach(CommodityKind kind in WorkbenchServoOccultMotives.Pinned){Motive m=Servo.Motives.GetMotive(kind);if(m!=null&&(m.HasDecay||m.Value<99.5f))return kind+" not full/frozen ("+m.Value+")";}
     if(Servo.Motives.GetMotive(CommodityKind.Fun)==null||Servo.Motives.GetMotive(CommodityKind.Social)==null)return "fun/social missing";
     if(!WorkbenchServoOccultMotives.Attached(Servo.SimDescription))return "occult entry missing";if(Servo.SimDescription.OccultManager.HasAnyOccultType()&&!Servo.SimDescription.IsVampire)return "entry raised a native occult flag";
     return null;}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     OwnedStart=F.Owned.Count;Rested(Leader);
     float hf,hr;Service.Frame(Home,out C,out Fw,out Rt,out hf,out hr);Cardinal(ref Fw,ref Rt);
     CraftServo shell=null;try{shell=GlobalFunctions.CreateObjectOutOfWorld("OFB_CraftServo",ProductVersion.BaseGame)as CraftServo;}catch(ResetException){throw;}catch(Exception ex){Log("SERVO_BENCH_OBJECT_FAIL; "+ex.Message);}
     if(shell==null)return Fail("no CraftServo");F.Owned.Add(shell);shell.SetForward(-Fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(shell,new World.FindGoodLocationParams(Leader.Position+Fw*2f),false))return Fail("shell placement");shell.AddToWorld();
     shell.Activator=Leader;Log("SERVO_BENCH_PRE; available="+WorkbenchServoCreation.Available(Leader,shell)+"; exit="+Leader.ExitReason+"; exitDefault="+Leader.HasExitReason(ExitReason.Default)+"; room="+Leader.Household.CanAddSpeciesToHousehold(CASAgeGenderFlags.Human)+"; size="+Leader.Household.AllActors.Count+"; actorLot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId)+"; shellLot="+(shell.LotCurrent==null?0:shell.LotCurrent.LotId)+"; pointLot="+(LotManager.GetLotAtPoint(shell.Position)==Leader.LotCurrent)+"; parent="+(shell.Parent!=null)+"; ready="+Bootstrap.Ready+"; stock="+(Registry.StockFor(shell)!=null));Leader.ClearExitReasons();Servo=WorkbenchServoCreation.Create(Leader,shell,false,"Servo");
     if(Servo==null)return Fail("WorkbenchServoCreation.Create refused (lot="+(shell.LotCurrent==null?0:shell.LotCurrent.LotId)+"; home="+Home.LotId+")");
     State=WorkbenchServoNeeds.Find(Servo);if(State==null)return Fail("no Servo state");
     Note("servo created "+Servo.SimDescription.FullName);Step=0;At=DateTime.UtcNow.AddSeconds(2);Deadline=At.AddSeconds(120);return true;
    }
    private bool Static;private string TipLog="";private int TipCount;private static readonly List<Tooltip> Shown=new List<Tooltip>();
    private static System.Collections.IList HudRowList(){System.Reflection.FieldInfo f=typeof(WorkbenchServoHud).GetField("Rows",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);return f==null?null:f.GetValue(null)as System.Collections.IList;}
    private static WindowBase.CreateTooltipCallback TipOf(WindowBase w){System.Reflection.PropertyInfo p=typeof(WindowBase).GetProperty("CreateTooltipCallbackFunction",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);return p==null?null:p.GetValue(w,null)as WindowBase.CreateTooltipCallback;}
    // The Energía row's bar has no MotiveID tag (the native drag sets nothing) and carries the Servo drag handler.
    private static string DragHook(){System.Collections.IList rows=HudRowList();if(rows==null)return "no HUD rows";int hooked=0;foreach(object row in rows){System.Type t=row.GetType();if(!(bool)t.GetField("Dragging").GetValue(row))continue;hooked++;WindowBase reference=t.GetField("Reference").GetValue(row)as WindowBase;if(reference==null||reference.Tag!=null)return "dragged row keeps a native tag";}return hooked==1?null:"drag rows "+hooked;}
    // Every visible need row's own tooltip callback, built and shown side by side (the bench cannot hover the mouse).
    private void ShowTips(){Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{try{
     System.Collections.IList rows=HudRowList();if(rows==null)return;float x=20;
     foreach(object row in rows){System.Type t=row.GetType();WindowBase root=t.GetField("Root").GetValue(row)as WindowBase;WindowBase reference=t.GetField("Reference").GetValue(row)as WindowBase;if(root==null||!root.Visible||reference==null)continue;
      WindowBase.CreateTooltipCallback cb=TipOf(reference);if(cb==null)continue;Vector2 pos=new Vector2(0,0);Tooltip tip=cb(new Vector2(0,0),reference,ref pos);if(tip==null||tip.TooltipWindow==null)continue;
      Shown.Add(tip);tip.TooltipWindow.Position=new Vector2(x,40);tip.TooltipWindow.Visible=true;x+=tip.TooltipWindow.Area.Width+12;TipCount++;
      Text title=tip.TooltipWindow.GetChildByID(118336512,true)as Text;TipLog+=tip.GetType().Name+":"+(title==null?"?":title.Caption)+"@"+(int)pos.x+","+(int)pos.y+" ";}
    }catch(Exception ex){TipLog+="error "+ex.Message;}})));}
    private static void HideTips(){Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{foreach(Tooltip tip in Shown){try{tip.Dispose();}catch(Exception){}}Shown.Clear();})));}
    public bool Run()
    {
     DateTime now=DateTime.UtcNow;if(Failed)return true;if(now<At)return false;string bad;
     switch(Step)
     {
      case 0:{ // boot finished: the native entry shapes the needs
       if(State.BootPending){if(now>Deadline)return Fail("boot never finished");At=now.AddSeconds(1);return false;}
       bad=Shape();if(bad!=null){if(now>Deadline)return Fail("shape after boot: "+bad+"; "+Needs());At=now.AddSeconds(1);return false;}
       Note("booted: "+Needs());
       try{PlumbBob.ForceSelectActor(Servo);}catch(ResetException){throw;}catch(Exception ex){Log("SERVO_BENCH_SELECT; "+ex.Message);}
       Look("servo_hud");Step=1;At=now.AddSeconds(5);return false;}
      case 1:{ // low power: the battery follows the mod power, Energy stays full, no native sleep
       State.Power=-60;Step=2;At=now.AddSeconds(6);Deadline=now.AddSeconds(20);return false;}
      case 2:{
       bad=Shape();if(bad!=null){if(now>Deadline)return Fail("low power: "+bad+"; "+Needs());At=now.AddSeconds(1);return false;}
       string action=Servo.CurrentInteraction==null?"none":Servo.CurrentInteraction.GetType().Name;if(action.IndexOf("Sleep")>=0||action.IndexOf("Nap")>=0||action.IndexOf("PassOut")>=0)return Fail("low power made the Servo sleep: "+action);
       Note("low power: "+Needs()+"; buffs="+Buffs());Look("servo_low_power");Step=3;At=now.AddSeconds(4);return false;}
      case 3:{ // a full native motive rebuild: the engine calls the entry's CreateMotives
       FunBefore=Servo.Motives.GetValue(CommodityKind.Fun);Servo.Motives.RecreateMotives(Servo);bad=Shape();if(bad!=null)return Fail("rebuild: "+bad+"; "+Needs());
       Note("rebuilt by the engine: "+Needs());Step=31;At=now.AddSeconds(3);return false;}
      case 31:{
       float fun=Servo.Motives.GetValue(CommodityKind.Fun);if(Math.Abs(fun-FunBefore)>2f)return Fail("rebuild reset fun "+FunBefore+" -> "+fun);
       Note("fun kept across the rebuild: "+FunBefore+" -> "+fun);State.Power=50;Step=4;At=now.AddSeconds(1);return false;}
      case 4:{ // the Servo becomes a vampire: thirst works natively, the Servo needs stay
       bool added=Servo.SimDescription.OccultManager.AddOccultType(Sims3.UI.Hud.OccultTypes.Vampire,false,false,false);
       if(!added||!Servo.SimDescription.IsVampire)return Fail("vampire refused; "+Needs());Step=5;At=now.AddSeconds(3);Deadline=now.AddSeconds(20);return false;}
      case 5:{
       bad=Shape();Motive thirst=Servo.Motives.GetMotive(CommodityKind.VampireThirst);
       if(bad!=null||thirst==null){if(now>Deadline)return Fail("vampire: "+(bad??"no thirst")+"; "+Needs());At=now.AddSeconds(1);return false;}
       if(!thirst.HasDecay)return Fail("vampire thirst frozen");if(Servo.Motives.GetMotive(CommodityKind.Hunger)!=null)return Fail("vampire kept hunger");
       if(WorkbenchServoNeeds.Find(Servo)!=State)return Fail("vampire lost the Servo state");
       if(Servo.SimDescription.OccultManager.GetSimOccultInfo().OccultType!=Sims3.UI.Hud.OccultTypes.Vampire){if(now>Deadline)return Fail("HUD occult info is not the vampire's (Servo entry first)");At=now.AddSeconds(1);return false;}
       Note("vampire servo: "+Needs());Look("servo_vampire_hud");PowerBefore=State.Power;Step=6;At=now.AddSeconds(1);Deadline=now.AddSeconds(90);return false;}
      case 6:{ // TS2 vampire power branch: 0 at night, -3 indoors, -40 outdoors per 10 minutes
       if(State.Power==PowerBefore){if(now>Deadline)return Fail("vampire power never ticked; "+Needs());At=now.AddSeconds(1);return false;}
       int expected=WorkbenchServoRules.PowerDelta(false,false,true,SimClock.IsNightTime(),!Servo.IsOutside);float got=State.Power-PowerBefore;
       Note("vampire power tick "+PowerBefore+" -> "+State.Power+" (expected "+expected+"; night="+SimClock.IsNightTime()+"; outside="+Servo.IsOutside+")");
       if(Math.Abs(got-expected)>0.01f&&!(expected==0&&got==0))return Fail("vampire power delta "+got+" expected "+expected);
       bool removed=Servo.SimDescription.OccultManager.RemoveOccultType(Sims3.UI.Hud.OccultTypes.Vampire);if(!removed)return Fail("vampire not removed");
       Step=7;At=now.AddSeconds(3);Deadline=now.AddSeconds(20);return false;}
      case 7:{
       bad=Shape();if(bad!=null||Servo.Motives.GetMotive(CommodityKind.Hunger)==null){if(now>Deadline)return Fail("vampire removed: "+(bad??"no hunger")+"; "+Needs());At=now.AddSeconds(1);return false;}
       Note("vampire removed: "+Needs());
       WorkbenchServoOccultMotives.Detach(Servo.SimDescription);
       if(WorkbenchServoOccultMotives.Attached(Servo.SimDescription)||Servo.Motives.GetMotive(CommodityKind.BatteryPower)!=null)return Fail("detach left the entry or battery");
       Step=8;At=now.AddSeconds(3);Deadline=now.AddSeconds(20);return false;}
      case 8:{ // a lost entry is restored by the minute tick
       bad=Shape();if(bad!=null){if(now>Deadline)return Fail("entry not restored: "+bad+"; "+Needs());At=now.AddSeconds(1);return false;}
       Note("entry restored: "+Needs());Look("servo_restored");Step=10;At=now.AddSeconds(4);return false;}
      case 10:{ // 0.38.44: native need tooltips and the drag hook on the HUD rows
       string hud=DragHook();if(hud!=null)return Fail(hud);
       ShowTips();Step=11;At=now.AddSeconds(3);return false;}
      case 11:{
       Log("SERVO_BENCH_TIPS; "+TipLog);if(TipCount<4)return Fail("tooltips shown "+TipCount+": "+TipLog);Camera(Servo.Position+Servo.ForwardVector*3.2f+new Vector3(0,1.6f,0),Servo.Position+new Vector3(0,1f,0),"servo_tooltips");
       Step=12;At=now.AddSeconds(5);return false;}
      case 12:{ // one need raised alone (eating, a shower) must not fill the Power
       HideTips();State.Power=-40;Servo.Motives.SetMax(CommodityKind.Hunger);Servo.Motives.SetValue(CommodityKind.Fun,20);Step=13;At=now.AddSeconds(4);return false;}
      case 13:{
       if(State.Power>-30)return Fail("one raised need filled the power: "+State.Power);Note("one need raised: power stays "+State.Power);
       // Mailbox «Make All Happy», run as the pie menu runs an immediate interaction.
       Sims3.Gameplay.Core.Mailbox box=Sims3.Gameplay.Core.Mailbox.GetMailboxOnLot(Home);
       if(box!=null){Note("make all happy definition: "+Sims3.Gameplay.Core.Cheats.MakeAllHappy.Singleton.GetType().FullName);InteractionInstance happy=Sims3.Gameplay.Core.Cheats.MakeAllHappy.Singleton.CreateInstance(box,Servo,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);Simulator.AddObject(new Sims3.Gameplay.ImmediateInteractionTask(Servo,happy));Note("make all happy: native mailbox cheat");}
       else{foreach(CommodityKind kind in new CommodityKind[]{CommodityKind.Hygiene,CommodityKind.Bladder,CommodityKind.Energy,CommodityKind.Fun,CommodityKind.Social,CommodityKind.Hunger})Servo.Motives.SetMax(kind);Note("make all happy: no mailbox, the cheat's SetMax calls");}
       Step=14;At=now.AddSeconds(1);Deadline=now.AddSeconds(20);return false;}
      case 14:{
       if(State.Power<100){if(now>Deadline)return Fail("make all happy did not fill the power: "+Needs());At=now.AddSeconds(1);return false;}
       if(Servo.Motives.GetValue(CommodityKind.Fun)<99f)return Fail("make all happy: the native cheat did not run (fun "+Servo.Motives.GetValue(CommodityKind.Fun)+")");
       Note("make all happy: "+Needs());State.Power=-40;Sims3.Gameplay.Core.Cheats.sMotiveDecayEnabled=false;Static=true;Step=15;At=now.AddSeconds(1);Deadline=now.AddSeconds(20);return false;}
      case 15:{ // Mailbox «Make Needs Static»
       if(State.Power<100){if(now>Deadline)return Fail("static needs did not hold the power: "+Needs()+"; selectable="+Servo.IsSelectable);At=now.AddSeconds(1);return false;}
       Note("static needs: "+Needs());Sims3.Gameplay.Core.Cheats.sMotiveDecayEnabled=true;Static=false;
       if(!WorkbenchServoNeeds.SetPower(Servo,-25)||State.Power!=-25)return Fail("SetPower (bar drag) did not set the power: "+State.Power);
       Step=16;At=now.AddSeconds(3);return false;}
      case 16:{
       Motive battery=Servo.Motives.GetMotive(CommodityKind.BatteryPower);if(battery==null||Math.Abs(battery.Value+25)>0.5f)return Fail("dragged power not on the battery: "+Needs());
       Note("bar drag value: "+Needs());Look("servo_dragged");Step=9;At=now.AddSeconds(4);return false;}
      case 9:return true;
     }
     return true;
    }
    public void Report()
    {
     if(Static)Sims3.Gameplay.Core.Cheats.sMotiveDecayEnabled=true;HideTips();
     try{if(Leader!=null&&!Leader.HasBeenDestroyed)PlumbBob.ForceSelectActor(Leader);}catch(ResetException){throw;}catch(Exception){}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("SERVO_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     if(!Failed){R.Ok=true;R.Detail+="servo ok ("+Results.Count+" checks); ";}
     Log("SERVO_BENCH_REPORT; ok="+(!Failed)+"; "+string.Join(" | ",Results.ToArray()));
    }
   }
   public void TownBarScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);
    Add("ui_build",delegate{return t.Build();});
    Add("ui_staff",delegate{return t.Staffed();});
    Add("ui_town",delegate{return t.Town();});
    Do("ui_report",delegate{t.Report();});
   }
   // 0.38.40 (user 13/12/2026): no staff cap: eleven employees, the hiring window's «Personal: N» and the
   // information window's staff pages (Edit Town).
   public void StaffCapScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);
    Add("ui_build",delegate{return t.Build();});
    Add("ui_staff",delegate{return t.Staffed();});
    Add("staff_many",delegate{return t.Many();});
    Add("ui_town",delegate{return t.Town();});
    Do("ui_report",delegate{t.Report();});
   }
   // 0.38.36: a community business (24 hours by default, hours from Edit Town, «Negocio comunitario»), its closing on
   // those hours, and the owner succession (heir in the owning household; nobody left = the business ends).
   public void TownCommunityScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);
    Add("ui_build",delegate{return t.Build();});
    Add("ui_staff",delegate{return t.Staffed();});
    Add("ui_town",delegate{return t.Town();});
    Add("community_prep",delegate{return t.CommunityPrep();});
    Add("ui_town_community",delegate{return t.Town();});
    Add("community_hours",delegate{return t.CommunityHoursCheck();});
    Add("succession",delegate{return t.SuccessionCheck();});
    Do("ui_report",delegate{t.Report();});
   }
   public void HireNativeScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);
    Add("ui_build",delegate{return t.Build();});
    Add("ui_staff",delegate{return t.Staffed();});
    Add("ui_hire",delegate{return t.Hire();});
    Do("ui_report",delegate{t.Report();});
   }
   public void UiTourScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);
    Add("ui_build",delegate{return t.Build();});
    Add("ui_staff",delegate{return t.Staffed();});
    Add("ui_hud",delegate{return t.Hud();});
    Add("ui_perks",delegate{return t.Perks();});
    Add("ui_price",delegate{return t.Price();});
    Add("ui_hire",delegate{return t.Hire();});
    Add("ui_wage",delegate{return t.Wage();});
    Add("ui_uniform",delegate{return t.Uniform();});
    Add("ui_final",delegate{return t.Final();});
    Do("ui_report",delegate{t.Report();});
   }
   // 0.40.3: only the two windows rebuilt with native art (perks from the tracker icon, the restaurant menu).
   public void UiNativeScenario(ScenarioResult r)
   {
    Tour t=new Tour(this,r);t.NoStaff=true;
    Add("ui_build",delegate{return t.Build();});
    Add("ui_hud",delegate{return t.Hud();});
    Add("ui_perks",delegate{return t.Perks();});
    Add("ui_menu",delegate{return t.Menu();});
    Do("ui_report",delegate{t.Report();});
   }
   // A shop on the home lot (sign, counter with the OFB register, three employees). Each ported
   // window is opened from its real entry point and clicked with UIManager.ProcessEvent:
   // tracker (phone "info": every view, staff tabs, row selection, price wedge, puck cycle,
   // collapse arrow), perks (tracker icon), "Ajustar precio a todo" (register), hiring (phone
   // call), wage and uniform (employee "Dirección..." social). A stage that cannot proceed is
   // logged as an issue and the tour moves on, so one run covers every window.
   public sealed class Tour
   {
    private const uint ClickEvent=678582774u,MouseUpEvent=7u,HudBase=0xD0FB1000,DlgBase=0xD0FB1500,WageBase=0xD0FBE000,UniBase=0xd0fba000;
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign,Counter;private BusinessRegister Register;
    private readonly List<string> Results=new List<string>(),Issues=new List<string>(),Puck=new List<string>();private readonly List<int> PuckIds=new List<int>();
    // A real click on the puck is a mouse down followed by a mouse up (WindowBase events 6 and 7).
    private static void FirePuck(WindowBase root){WindowBase p=Get(root,HudBase,4);if(p==null)return;Fire(p,6u,(int)MouseKeys.kMouseLeft);Fire(p,MouseUpEvent,(int)MouseKeys.kMouseLeft);Log("UI_BENCH_PUCK_CLICK");}
    // Real-input check: tools/bench_mouse.py (host) reads this request from the live export and
    // clicks the control's centre with the OS mouse, so hit testing and IgnoreMouse apply as for a player.
    private static int sMouseSeq;
    // TS3 UI units are not client pixels (Tiny UI Fix / resolution scaling): the bench asks in pixels
    // using sKx/sKy, calibrated after each real click from where TS3 itself then sees the cursor.
    private static float sKx=1f,sKy=1f,sAskX,sAskY;
    private static void MouseLog(float ux,float uy,string what){sMouseSeq++;sAskX=ux/sKx;sAskY=uy/sKy;Log("UI_BENCH_MOUSE; seq="+sMouseSeq+"; x="+sAskX.ToString("0")+"; y="+sAskY.ToString("0")+"; what="+what+"; ui="+ux.ToString("0")+","+uy.ToString("0"));}
    internal static void MouseAsk(WindowBase w,string what){MouseAskAt(w,what,.5f,.5f);}
    internal static void MouseAskAt(WindowBase w,string what,float fx,float fy){Vector2 a=w.WindowToScreen(new Vector2(0f,0f)),b=w.WindowToScreen(new Vector2(w.Area.BottomRight.x-w.Area.TopLeft.x,w.Area.BottomRight.y-w.Area.TopLeft.y));MouseLog(a.x+(b.x-a.x)*fx,a.y+(b.y-a.y)*fy,what);}
    internal static void Calibrate(){Vector2 c=UIManager.GetCursorPosition();if(sAskX<40f||sAskY<40f||c.x<1f||c.y<1f)return;float kx=c.x/sAskX,ky=c.y/sAskY;if(kx<.2f||kx>5f||ky<.2f||ky>5f)return;sKx=kx;sKy=ky;Log("UI_BENCH_MOUSE_CAL; asked="+sAskX.ToString("0")+","+sAskY.ToString("0")+"; cursor="+c.x.ToString("0")+","+c.y.ToString("0")+"; k="+kx.ToString("0.000")+","+ky.ToString("0.000"));}
    internal static string Cursor(){Vector2 c=UIManager.GetCursorPosition();return c.x.ToString("0")+","+c.y.ToString("0");}
    private readonly List<uint> RealIds=new List<uint>();private int RealIdx,RealBefore;private DateTime RealUntil;private bool RealWaiting,RealFirst,RealLogged;
    private int OwnedStart=-1,Step,Count0,Perk0,Points0,Price0,WageWant=-1;private bool Failed;private DateTime At,Deadline;private ulong WageId,UniId;
    public bool NoStaff;public Tour(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="ui="+why+"; ";Log("UI_BENCH_FAIL; "+why);sKeepModal=DateTime.MinValue;return true;}
    private void Note(string s){Results.Add(s);Log("UI_BENCH_RESULT; "+s);}
    private void Issue(string s){Issues.Add(s);Log("UI_BENCH_ISSUE; "+s);}
    private bool Done(){sKeepModal=DateTime.MinValue;Step=0;At=DateTime.UtcNow.AddSeconds(3);Deadline=DateTime.UtcNow.AddSeconds(45);return true;}
    // Close a dialog of ours with its own cancel button (forcing it off screen leaves the simulator paused).
    private static void CancelOurs()
    {
     WindowBase w=UIManager.GetModalWindow();if(w==null||!w.Visible)return;
     uint[][] cancel={new uint[]{DlgBase,2},new uint[]{HireBase,2},new uint[]{WageBase,2},new uint[]{UniBase,2},new uint[]{HudBase,0x1A2},new uint[]{0xD0FBF000,2}};
     foreach(uint[] c in cancel){Button b=w.GetChildByID(c[0]+c[1],true)as Button;if(b!=null&&b.Visible){Fire(b,ClickEvent,0);Log("UI_BENCH_CANCELLED; id=0x"+(c[0]+c[1]).ToString("x"));return;}}
    }
    private bool Skip(string why){Issue(why);CancelOurs();return Done();}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    internal static WindowBase Modal(uint b,uint probe){WindowBase w=UIManager.GetModalWindow();return w!=null&&w.Visible&&w.GetChildByID(b+probe,true)!=null?w:null;}
    internal static WindowBase Get(WindowBase w,uint b,uint id){return w==null?null:w.GetChildByID(b+id,true);}
    internal static string Cap(WindowBase w,uint b,uint id){WindowBase c=Get(w,b,id);return c==null?"<none>":c.Caption;}
    internal static bool Vis(WindowBase w,uint b,uint id){WindowBase c=Get(w,b,id);return c!=null&&c.Visible;}
    internal static bool Sel(WindowBase w,uint b,uint id){Button c=Get(w,b,id)as Button;return c!=null&&c.Selected;}
    internal static bool On(WindowBase w,uint b,uint id){Button c=Get(w,b,id)as Button;return c!=null&&c.Visible&&c.Enabled;}
    // The public ProcessEvent takes raw handles and releases one reference per src/dst handle (native code adds it first):
    // called from here it freed the control's handle after a click or two. The internal overload takes the wrappers.
    private static MethodInfo sProcess;
    internal static void Fire(WindowBase c,uint ev,int arg){uint h=(uint)typeof(WindowBase).GetField("mWinHandle",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(c);if(sProcess==null)foreach(MethodInfo m in typeof(UIManager).GetMethods(BindingFlags.Static|BindingFlags.NonPublic)){if(m.Name!="ProcessEvent")continue;ParameterInfo[] p=m.GetParameters();if(p.Length==13&&p[2].ParameterType==typeof(WindowBase)){sProcess=m;break;}}if(sProcess==null)throw new InvalidOperationException("internal UIManager.ProcessEvent not found");sProcess.Invoke(null,new object[]{h,ev,c,c,arg,0,0,0f,0f,0f,0f,false,null});}
    internal static bool Click(WindowBase w,uint b,uint id)
    {
     Button c=Get(w,b,id)as Button;
     if(c==null||!c.Visible||!c.Enabled){Log("UI_BENCH_CLICK_MISS; id=0x"+id.ToString("x")+"; found="+(c!=null)+(c!=null?"; visible="+c.Visible+"; enabled="+c.Enabled:""));return false;}
     // Wrapper and registry check: a pooled wrapper may point at another window (then only this synthetic click is lost).
     string wrong="";try{FieldInfo hf=typeof(WindowBase).GetField("mWinHandle",BindingFlags.Instance|BindingFlags.NonPublic);uint h=(uint)hf.GetValue(c);System.Collections.IDictionary reg=typeof(UIManager).GetField("mEventRegistry",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)as System.Collections.IDictionary;object data=reg==null||!reg.Contains(h)?null:reg[h];System.Collections.IDictionary ev=data==null?null:data.GetType().GetField("EventTypesAndCallbacks").GetValue(data)as System.Collections.IDictionary;
      if(c.ID!=b+id)wrong+="; wrapper_id=0x"+unchecked(c.ID-b).ToString("x");if(ev==null||!ev.Contains(ClickEvent)){
       // A control looked up again gets a new wrapper handle; the native click reaches the handle that registered it.
       WindowBase owner=null;int dead=0;if(reg!=null){System.Collections.IDictionaryEnumerator en=reg.GetEnumerator();while(en.MoveNext()){object entry=en.Value;WindowBase x=entry.GetType().GetField("Window").GetValue(entry)as WindowBase;System.Collections.IDictionary types=entry.GetType().GetField("EventTypesAndCallbacks").GetValue(entry)as System.Collections.IDictionary;if(types==null||!types.Contains(ClickEvent))continue;if(object.ReferenceEquals(x,null)||x.Disposed){dead++;continue;}if(x.ID==b+id&&x.Visible){owner=x;break;}}}wrong+="; dead_owners="+dead;
       if(owner!=null){c=owner as Button;wrong+="; by_registered_handle";}else wrong+="; NO_CLICK_HANDLER(handle="+h.ToString("x")+",registered="+(data!=null)+")";}}catch(Exception ex){wrong="; check_failed="+ex.GetType().Name;}
     if(c==null)return false;Fire(c,ClickEvent,0);Log("UI_BENCH_CLICK; id=0x"+id.ToString("x")+wrong);return true;
    }
    private static void Collect(WindowBase w,uint b,System.Text.StringBuilder sb,int depth)
    {
     if(w==null||depth>12||sb.Length>2600)return;
     for(uint n=0;;n++){WindowBase c=w.GetChildByIndex(n);if(c==null)break;if(!c.Visible)continue;Text t=c as Text;
      if(t!=null&&!string.IsNullOrEmpty(t.Caption))sb.Append("0x"+unchecked(c.ID-b).ToString("x")+"=\""+t.Caption.Replace("\n","/")+"\" ");
      Collect(c,b,sb,depth+1);}
    }
    internal static string Dump(WindowBase w,uint b){System.Text.StringBuilder sb=new System.Text.StringBuilder();Collect(w,b,sb,0);return sb.ToString().Trim();}
    internal static Button Find(WindowBase w,string caption,int depth)
    {
     if(w==null||depth>12)return null;
     for(uint n=0;;n++){WindowBase c=w.GetChildByIndex(n);if(c==null)break;if(!c.Visible)continue;Button b=c as Button;if(b!=null&&b.Enabled&&b.Caption==caption)return b;Button d=Find(c,caption,depth+1);if(d!=null)return d;}
     return null;
    }
    private static object HudField(string name){FieldInfo f=typeof(BusinessHud).GetField(name,BindingFlags.Static|BindingFlags.NonPublic);return f==null?null:f.GetValue(null);}
    // Which native window the UI system resolves under the cursor (and any mouse capture): who takes the real click.
    private static string Under(){string s="";try{WindowBase w=UIManager.GetWindowFromPoint(UIManager.GetCursorPosition());for(int i=0;w!=null&&i<8;i++,w=w.Parent)s+=w.GetType().Name+"#"+w.ID.ToString("x")+(w.Visible?"":"(hidden)")+(w.IgnoreMouse?"(ignore)":"")+" < ";WindowBase c=UIManager.GetCaptureTarget(InputContext.kICMouse);s+="| capture="+(c==null?"none":c.GetType().Name+"#"+c.ID.ToString("x"));WindowBase r=HudRoot();s+="| hudRoot="+(r==null?"none":r.ID.ToString("x")+" parent="+(r.Parent==null?"none":r.Parent.GetType().Name+"#"+r.Parent.ID.ToString("x")));}catch(Exception ex){s+="ERR "+ex.Message;}return s;}
    private static WindowBase HudRoot(){WindowBase w=HudField("sRoot")as WindowBase;return w==null||w.Disposed?null:w;}
    private static int HudInt(string name){object o=HudField(name);return o is int?(int)o:-1;}
    private static bool HudBool(string name){object o=HudField(name);return o is bool&&(bool)o;}
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("UI_BENCH_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("UI_BENCH_OBJECT; what="+what+"; type="+o.GetType().Name+"; position="+o.Position);return o;
    }
    // The owner idles before a menu row is clicked; a stuck queue is cleared at the deadline.
    private bool Idle(DateTime now)
    {
     if(Leader.CurrentInteraction==null&&Leader.InteractionQueue.Count==0)return true;
     if(now>Deadline){Log("UI_BENCH_IDLE_FORCED; was="+(Leader.CurrentInteraction==null?"queue":Leader.CurrentInteraction.GetType().Name));Leader.InteractionQueue.CancelAllInteractions();Deadline=now.AddSeconds(20);}
     At=now.AddSeconds(1);return false;
    }
    // Business phone rows: on the Sim (Negocio...) or in the cell phone inventory.
    private bool Phone(int command,string label)
    {
     BusinessPhone.Definition def=null;string where="none";
     foreach(InteractionObjectPair p in Leader.Interactions){BusinessPhone.Definition d=p.InteractionDefinition as BusinessPhone.Definition;if(d!=null&&d.Command==command){def=d;where="sim";}}
     Sims3.Gameplay.Objects.Electronics.PhoneCell cell=Leader.Inventory==null?null:Leader.Inventory.Find<Sims3.Gameplay.Objects.Electronics.PhoneCell>();
     if(def==null&&cell!=null&&cell.ItemComp!=null)foreach(InteractionObjectPair p in cell.ItemComp.InteractionsInventory){BusinessPhone.Definition d=p.InteractionDefinition as BusinessPhone.Definition;if(d!=null&&d.Command==command){def=d;where="phone";}}
     if(def==null){Log("UI_BENCH_PHONE_MISSING; command="+command);return false;}
     InteractionObjectPair pair=new InteractionObjectPair(def,Leader);InteractionInstanceParameters ip=new InteractionInstanceParameters(pair,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
     GreyedOutTooltipCallback tip=null;InteractionTestResult res=def.Test(ref ip,ref tip);string name="?";try{name=def.GetInteractionName(ref ip);}catch(Exception ex){name="error:"+ex.Message;}
     Note(label+"_menu("+String.Join("/",def.GetPath(Leader.IsFemale))+"/"+name+"; bound="+where+"; test="+res+")");
     if(!IUtil.IsPass(res))return false;
     Simulator.AddObject(new ImmediateInteractionTask(Leader,((InteractionDefinition)def).CreateInstanceFromParameters(ref ip)));return true;
    }
    private bool Order(ulong id,EmployeeManagement.Command action,string label)
    {
     Sim s=Staff.Live(id);if(s==null){Log("UI_BENCH_ORDER_NO_SIM; "+label);return false;}
     return F.ClickRow(Leader,s,typeof(EmployeeManagement.Definition),label,delegate(InteractionDefinition d){return ((EmployeeManagement.Definition)d).Action==action;});
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("ui");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("UI_BENCH_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,4f),fw,"sign");
     Counter=Place(new ResourceKey(0x12844A795B5E3D92,0x319E4F1D,0),c-fw*2f,fw,"counter");
     if(Counter!=null){
      GameObject reg=null;try{reg=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_OBJECT_FAIL; register; "+ex.Message);}
      if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();
       Sims3.Gameplay.Objects.Counters.Counter top=Counter as Sims3.Gameplay.Objects.Counters.Counter;
       List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(Counter.GetContainmentSlots());
       foreach(Slot s in order){if(s==Slot.None||Counter.GetContainedObject(s)!=null)continue;try{if(reg.ParentToSlot(Counter,s)&&reg.Parent==Counter){Log("UI_BENCH_REGISTER; slot="+s);break;}}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_REGISTER_SLOT_FAIL; slot="+s+"; "+ex.Message);}}
       Register=reg.Parent==Counter?reg as BusinessRegister:null;}
     }
     if(Sign==null||Register==null)return Fail("objects sign="+(Sign!=null)+"; register="+(Register!=null));
     if(Leader.LotCurrent!=Home)Massage.Move(Leader,c-rt*1.5f);
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda del banco");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Restock,StaffJob.Clean});if(!NoStaff&&!Staff.Hire(Home,c))return Fail(Staff.Why);
     for(int i=0;i<Staff.Hired.Count;i++){StaffData e=B.Employee(Staff.Hired[i]);if(e!=null){e.Job=Staff.JobOf(i);e.Unassigned=false;}}
     try{Leader.Household.ModifyFamilyFunds(20000);}catch(ResetException){throw;}catch(Exception){}
     TalentData t=Registry.Talents(B.OwnerSimId);if(t.PerkPoints<2)t.PerkPoints=2;
     Candidates(Home,c);
     Log("UI_BENCH_SETUP; lot="+Home.LotId+"; staff="+Staff.Hired.Count+"; perkPoints="+t.PerkPoints+"; price="+B.PricePercent+"; funds="+Leader.Household.FamilyFunds);
     F.AimAt(Register,"ui_built");At=DateTime.UtcNow.AddSeconds(5);return true;
    }
    public bool Staffed()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
     foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);SimDescription d=SimDescription.Find(id);if(e!=null&&d!=null)e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d));Rested(Staff.Live(id));}Rested(Leader);
     WageId=Staff.Hired[0];UniId=Staff.Hired[Math.Min(1,Staff.Hired.Count-1)];
     Note("staffed("+Name(WageId)+", "+Name(UniId)+"; employees="+Market.EmployeeCount(B)+")");F.AimAt(Register,"ui_staffed");return Done();
    }
    // The test world has no eligible townies for the hiring list: three adults in their own
    // household on a free residential lot (as the staff pool), so the TS2 hiring dialog has rows.
    private static List<SimDescription> sCandidates;
    private void Candidates(Lot home,Vector3 near)
    {
     bool reused=sCandidates!=null&&sCandidates.Count==3;if(reused)foreach(SimDescription d in sCandidates)if(d==null||d.Household==null||d.LotHome==null)reused=false;
     if(!reused){
      sCandidates=new List<SimDescription>();Lot res=null;float rd=float.MaxValue;
      foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==home)continue;float dd=(l.GetCenterPosition()-near).Length();if(dd<rd){rd=dd;res=l;}}
      Household k=Household.Create();k.SetName("OFB Bench Candidates");string[] names={"Rosa","Tomas","Elena"};CASAgeGenderFlags[] g={CASAgeGenderFlags.Female,CASAgeGenderFlags.Male,CASAgeGenderFlags.Female};
      for(int i=0;i<3;i++){SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,g[i],GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)continue;d.FirstName=names[i];d.LastName="Candidata";k.Add(d);sCandidates.Add(d);}
      if(res!=null){try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_CANDIDATE_MOVEIN_FAIL; "+ex.Message);}}else Log("UI_BENCH_CANDIDATE_MOVEIN_FAIL; no free residential lot");
     }
     string s="";foreach(SimDescription d in sCandidates)s+=d.FullName+"(eligible="+EmployeeRecruitment.Eligible(B,d)+"; contactable="+d.IsContactable+"; socials="+d.ShowSocialsOnSim+"; home="+(d.LotHome!=null)+") ";
     Log("UI_BENCH_CANDIDATES; reused="+reused+"; "+s);
    }
    // ---------------------------------------------------------------- tracker (ABBA8000)
    public bool Hud()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase root=HudRoot();
     if(Step==0){if(!Phone(3,"hud"))return Skip("hud: phone row 'info' unavailable");Step=1;Deadline=now.AddSeconds(15);At=now.AddSeconds(2);return false;}
     if(root==null||!root.Visible){if(now>Deadline)return Skip("hud: tracker not shown (step "+Step+")");return false;}
     int view=HudInt("sView");bool expanded=HudBool("sExpanded");
     switch(Step){
      case 1:Note("hud_open(view="+view+"; expanded="+expanded+"; puck="+Cap(root,HudBase,4)+"; text="+Dump(root,HudBase)+")");if(!expanded||view!=0)Issue("hud: opened on view "+view+" expanded="+expanded+" (TS2 opens the business info)");
       // Real mouse first, before any synthetic event touches these controls: puck x2, arrow collapse + expand.
       RealIds.Clear();RealIds.Add(4);RealIds.Add(4);RealIds.Add(2);RealIds.Add(2);RealIdx=0;RealWaiting=false;RealFirst=true;Step=22;At=now.AddSeconds(2);return false;
      case 2:if(!Click(root,HudBase,12))return Skip("hud: cash icon missing");Step=3;At=now.AddSeconds(2.5);return false;
      case 3:Note("hud_cash(view="+view+"; text="+Dump(root,HudBase)+")");if(view!=1)Issue("hud: cash icon opened view "+view);Click(root,HudBase,10);Step=4;At=now.AddSeconds(2.5);return false;
      case 4:Note("hud_customers(view="+view+"; text="+Dump(root,HudBase)+")");if(view!=3)Issue("hud: customers icon opened view "+view);Click(root,HudBase,11);Step=5;At=now.AddSeconds(2.5);return false;
      case 5:Note("hud_staff_info(view="+view+"; tab="+HudInt("sTab")+"; text="+Dump(root,HudBase)+")");if(view!=2)Issue("hud: employees icon opened view "+view);if(!Click(root,HudBase,0x171))Issue("hud: skills tab missing");Step=6;At=now.AddSeconds(2.5);return false;
      case 6:Note("hud_staff_skills(tab="+HudInt("sTab")+"; selected="+Sel(root,HudBase,0x171)+"; text="+Dump(root,HudBase)+")");if(HudInt("sTab")!=1)Issue("hud: skills tab did not switch");if(!Click(root,HudBase,0x172))Issue("hud: badges tab missing");Step=7;At=now.AddSeconds(2.5);return false;
      case 7:Note("hud_staff_badges(tab="+HudInt("sTab")+"; text="+Dump(root,HudBase)+")");if(HudInt("sTab")!=2)Issue("hud: badges tab did not switch");Click(root,HudBase,0x170);Step=8;At=now.AddSeconds(2);return false;
      case 8:{object sel=HudField("sSelected");Note("hud_row_before(selected="+(sel is ulong?Name((ulong)sel):"?")+")");if(!Click(root,HudBase,0x111))Issue("hud: second employee row missing");Step=9;At=now.AddSeconds(2.5);return false;}
      case 9:{object sel=HudField("sSelected");Note("hud_row_selected(selected="+(sel is ulong?Name((ulong)sel):"?")+"; name="+Cap(root,HudBase,0x150)+"; text="+Dump(root,HudBase)+")");Click(root,HudBase,13);Step=10;At=now.AddSeconds(2.5);return false;}
      case 10:Note("hud_info(view="+view+"; text="+Dump(root,HudBase)+")");if(view!=0)Issue("hud: info icon opened view "+view);HookTools();if(!Click(root,HudBase,14)){UnhookTools();Issue("hud: tools icon missing");}Step=11;Deadline=now.AddSeconds(240);At=now.AddSeconds(3);return false;
      case 11:if(!ToolsDone){if(now>Deadline){UnhookTools();return Skip("hud: tools view never returned to live mode");}return false;}Step=13;At=now.AddSeconds(3);return false;
      case 13:Note("hud_live_again(view="+view+"; expanded="+expanded+"; saleTool="+SaleTool.Active+"; busy="+HudBool("sBusy")+")");
       // Synthetic MouseDown/MouseUp on the same control is only honoured once by TS3 (later real clicks are then
       // ignored too), so after the tools the puck and arrow are driven with the real mouse only.
       Step=21;At=now.AddSeconds(1);return false;
      case 14:case 15:case 16:PuckIds.Add(HudInt("sPuck"));Puck.Add(Cap(root,HudBase,4)+"#"+HudInt("sPuck")+(HudBool("sBusy")?"(busy)":""));if(Step<16)FirePuck(root);Step++;At=now.AddSeconds(3);if(Step<17)return false;
       Note("hud_puck("+string.Join(" -> ",Puck.ToArray())+")");
       if(PuckIds.Count<4||PuckIds[1]!=(PuckIds[0]+1)%3||PuckIds[2]!=(PuckIds[0]+2)%3||PuckIds[3]!=PuckIds[0])Issue("hud: puck did not cycle Rank/Value/Profit ("+string.Join(" -> ",Puck.ToArray())+")");return false;
      case 17:if(!Click(root,HudBase,2))Issue("hud: collapse arrow missing");Step=18;At=now.AddSeconds(3);return false;
      case 18:Note("hud_collapsed(collapsed="+HudBool("sCollapsed")+"; icons="+Vis(root,HudBase,10)+")");if(!HudBool("sCollapsed")||Vis(root,HudBase,10))Issue("hud: arrow did not collapse the tracker");Click(root,HudBase,2);Step=19;At=now.AddSeconds(3);return false;
      case 19:Note("hud_expanded(collapsed="+HudBool("sCollapsed")+"; busy="+HudBool("sBusy")+"; view="+view+"; expanded="+expanded+")");if(!HudBool("sCollapsed")){Step=21;At=now.AddSeconds(1);return false;}
       // Diagnostic: is a repeated synthetic click on the same control dropped? Click once more after a pause.
       Click(root,HudBase,2);Step=20;At=now.AddSeconds(4);return false;
      case 20:Note("hud_expand_retry(collapsed="+HudBool("sCollapsed")+"; busy="+HudBool("sBusy")+")");if(HudBool("sCollapsed"))Issue("hud: arrow did not expand the tracker again (also after a retry)");else Issue("hud: arrow needed a second click to expand (first repeated click ignored)");Step=21;At=now.AddSeconds(1);return false;
      // Same controls with the real OS mouse: arrow (expand if needed), puck x3, arrow collapse + expand.
      case 21:RealIds.Clear();if(HudBool("sCollapsed"))RealIds.Add(2);RealIds.Add(4);RealIds.Add(4);RealIds.Add(4);RealIds.Add(2);RealIds.Add(2);RealIdx=0;RealWaiting=false;Deadline=now.AddSeconds(420);Step=22;At=now.AddSeconds(1);return false;
      case 22:{if(RealIdx>=RealIds.Count){if(RealFirst){RealFirst=false;Note("hud_mouse_first_done");Step=2;At=now.AddSeconds(2);return false;}return Done();}uint id=RealIds[RealIdx];string what=id==4?"puck":"arrow";int probe=id==4?HudInt("sPuck"):(HudBool("sCollapsed")?1:0);
       if(!RealWaiting){WindowBase c=Get(root,HudBase,id);if(c==null||!c.Visible){Issue("mouse: "+what+" not visible");RealIdx++;return false;}RealBefore=probe;RealUntil=now.AddSeconds(45);RealWaiting=true;RealLogged=false;MouseAsk(c,what+"#"+RealIdx);At=now.AddSeconds(0.5);return false;}
       if(!RealLogged&&now>RealUntil.AddSeconds(-38)){RealLogged=true;Log("UI_BENCH_UNDER; "+what+"; "+Under());}
       if(probe!=RealBefore){Note("hud_mouse_"+what+"(step="+RealIdx+"; "+RealBefore+" -> "+probe+"; cursor="+Cursor()+"; puck="+Cap(root,HudBase,4)+"; icons="+Vis(root,HudBase,10)+")");if(id==4&&probe!=(RealBefore+1)%3)Issue("mouse: puck jumped "+RealBefore+" -> "+probe);RealWaiting=false;RealIdx++;At=now.AddSeconds(2.5);return false;}
       if(now>RealUntil){Note("hud_mouse_"+what+"_none(step="+RealIdx+"; value="+probe+"; cursor="+Cursor()+")");Issue("mouse: real click on "+what+" changed nothing (cursor "+Cursor()+")");RealWaiting=false;RealIdx++;At=now.AddSeconds(1);return false;}
       return false;}
     }
     return false;
    }
    // The tools view opens the native Buy mode (business build tools): the scenario task is
    // paused there, so the tracker is driven from the main window Tick (as the catalog scenario).
    private Window Main;private int BuyState;private DateTime BuyAt,BuyDeadline;private bool ToolsDone,Hooked;
    private void HookTools(){ToolsDone=false;Main=UIManager.GetMainWindow();if(Main==null){ToolsDone=true;Issue("tools: no main window");return;}BuyState=0;BuyAt=DateTime.UtcNow.AddSeconds(5);BuyDeadline=DateTime.UtcNow.AddSeconds(90);Main.Tick+=OnBuyTick;Hooked=true;}
    private void UnhookTools(){if(Hooked&&Main!=null&&!Main.Disposed)Main.Tick-=OnBuyTick;Hooked=false;ToolsDone=true;}
    private static void Live(){try{GameStates.TransitionToLiveMode();}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_LIVE_FAIL; "+ex.Message);}}
    private void OnBuyTick(WindowBase sender,UIEventArgs args)
    {
     try{
      DateTime now=DateTime.UtcNow;if(now<BuyAt)return;BuyAt=now.AddMilliseconds(300);WindowBase root=HudRoot();
      if(BuyState==0){
       if(!BusinessContext.Editing||root==null||!root.Visible||HudInt("sView")!=4){if(now>BuyDeadline){Issue("tools: tracker tools view not shown in buy mode (editing="+BusinessContext.Editing+"; view="+HudInt("sView")+")");BuyState=3;BuyDeadline=now.AddSeconds(60);Live();}return;}
       Note("hud_tools(editing="+BusinessContext.Editing+"; saleTool="+SaleTool.Active+"; expanded="+HudBool("sExpanded")+"; text="+Dump(root,HudBase)+")");
       Price0=B.PricePercent;if(!Click(root,HudBase,0x384))Issue("hud: price wedge 5 missing");BuyState=1;BuyAt=now.AddSeconds(4);return;}
      if(BuyState==1){
       Note("hud_wedge(price "+Price0+" -> "+B.PricePercent+"; band="+Cap(root,HudBase,0x370)+"; text="+Dump(root,HudBase)+")");if(B.PricePercent==Price0)Issue("hud: price wedge did not change the price");
       if(!Click(root,HudBase,14))Issue("hud: tools icon missing in buy mode");BuyState=2;BuyDeadline=now.AddSeconds(60);BuyAt=now.AddSeconds(2);return;}
      if(BuyState==2){
       if(GameStates.IsLiveState){Note("hud_tools_closed(live=true; expanded="+HudBool("sExpanded")+"; view="+HudInt("sView")+")");UnhookTools();return;}
       if(now>BuyDeadline){Issue("tools: closing the tools view did not return to live mode");BuyState=3;BuyDeadline=now.AddSeconds(60);Live();}return;}
      if(GameStates.IsLiveState||now>BuyDeadline)UnhookTools();
     }catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_TOOLS_ERROR; "+ex.Message);UnhookTools();}
    }
    // ---------------------------------------------------------------- perks (tracker icon)
    // 0.40.3: the native restaurant menu (Planificar carta), opened as the business menu does, from a task.
    public bool Menu()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;const uint MB=0xD0FB3000;WindowBase w=Modal(MB,0x50);
     switch(Step){
      case 0:{Sim a=Leader;BusinessData b=B;sKeepModal=now.AddSeconds(120);Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{try{RestaurantMenuDialog.Show(a,b);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_MENU_FAIL; "+ex.Message);}})));Step=1;Deadline=now.AddSeconds(15);At=now.AddSeconds(2);return false;}
      case 1:if(w==null){if(now>Deadline)return Skip("menu: dialog did not open");return false;}Note("menu_open(native_meter="+Vis(w,MB,0x53)+"; add="+On(w,MB,3)+"; remove="+On(w,MB,4)+"; accept="+On(w,MB,1)+"; text="+Dump(w,MB)+")");Step=2;At=now.AddSeconds(5);return false;
     }
     if(Step<5&&w==null)return Skip("menu: dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,MB,0x101))Issue("menu: second dish row not clickable");Step=3;At=now.AddSeconds(4);return false;
      case 3:Note("menu_preview(name="+Cap(w,MB,0x51)+"; cook="+Cap(w,MB,0x52)+"; row1="+Sel(w,MB,0x101)+"; add="+On(w,MB,3)+")");if(!Sel(w,MB,0x101))Issue("menu: chosen dish not marked");if(!Click(w,MB,3))Issue("menu: add disabled");Step=4;At=now.AddSeconds(5);return false;
      case 4:Note("menu_added(menu0="+Cap(w,MB,0x160)+"; remove="+On(w,MB,4)+"; accept="+On(w,MB,1)+")");if(!Click(w,MB,2))return Skip("menu: cancel missing");Step=5;Deadline=now.AddSeconds(10);At=now.AddSeconds(1);return false;
      case 5:if(w!=null){if(now>Deadline)return Skip("menu: dialog did not close");return false;}Note("menu_cancelled(menu="+B.RestaurantMenuGuids.Count+")");return Done();
     }
     return false;
    }
    public bool Perks()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Modal(HudBase,0x1A1);TalentData t=Registry.Talents(B.OwnerSimId);int track=(int)PerkTrack.Connections;
     if(Step==0&&HudBool("sCollapsed")){WindowBase r0=HudRoot();Log("UI_BENCH_PERKS_EXPAND");MouseAsk(Get(r0,HudBase,2),"perks_expand");At=now.AddSeconds(8);if(now>Deadline)return Skip("perks: tracker stays collapsed");return false;}
     if(Step==0){WindowBase root=HudRoot();Points0=t.PerkPoints;Perk0=t.Perks[track];sKeepModal=now.AddSeconds(120);if(!Click(root,HudBase,15))return Skip("perks: tracker icon missing");Step=1;Deadline=now.AddSeconds(15);At=now.AddSeconds(2);return false;}
     if(Step==1){if(w==null){if(now>Deadline)return Skip("perks: dialog did not open");return false;}Note("perks_open(points="+Points0+"; available="+Cap(w,HudBase,0x104)+"; accept="+On(w,HudBase,0x1A1)+"; text="+Dump(w,HudBase)+")");Step=2;At=now.AddSeconds(3);return false;}
     if(Step<4&&w==null)return Skip("perks: dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,HudBase,0x200))return Skip("perks: first Connections perk not clickable");Step=3;At=now.AddSeconds(2.5);return false;
      case 3:Note("perk_pending(available="+Cap(w,HudBase,0x104)+"; selected="+Sel(w,HudBase,0x200)+"; next="+On(w,HudBase,0x201)+"; accept="+On(w,HudBase,0x1A1)+")");if(!Sel(w,HudBase,0x200))Issue("perks: chosen perk not marked");if(!Click(w,HudBase,0x1A1))return Skip("perks: accept disabled");Step=4;Deadline=now.AddSeconds(10);At=now.AddSeconds(1);return false;
      case 4:if(w!=null){if(now>Deadline)return Skip("perks: dialog did not close");return false;}
       Note("perk_accepted(level "+Perk0+" -> "+t.Perks[track]+"; points "+Points0+" -> "+t.PerkPoints+")");if(t.Perks[track]!=Perk0+1||t.PerkPoints!=Points0-1)Issue("perks: accepted perk not stored");return Done();
     }
     return false;
    }
    // ---------------------------------------------------------------- "Ajustar precio a todo" (ABBA3900)
    private static WindowBase PriceWindow(){WindowBase w=Modal(DlgBase,0x16);return w!=null&&w.GetChildByID(DlgBase+0x30,true)==null?w:null;}
    public bool Price()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=PriceWindow();
     if(Step==0){if(!Idle(now))return false;sKeepModal=now.AddSeconds(150);if(!F.ClickRow(Leader,Register,typeof(RegisterPrice.Definition),"ui_price",null))return Skip("price: register row missing");F.AimAt(Register,"ui_price");Step=1;Deadline=now.AddSeconds(60);At=now.AddSeconds(2);return false;}
     if(Step==1){if(w==null){if(now>Deadline)return Skip("price: dialog did not open");return false;}Note("price_open(title="+Cap(w,DlgBase,8)+"; band="+Cap(w,DlgBase,0x50)+"; stored="+B.PricePercent+"; text="+Dump(w,DlgBase)+")");Step=2;At=now.AddSeconds(3);return false;}
     if(Step<5&&w==null)return Skip("price: dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,DlgBase,0x10))return Skip("price: band 1 missing");Step=3;At=now.AddSeconds(2.5);return false;
      case 3:Note("price_band1(band="+Cap(w,DlgBase,0x50)+"; marked="+Sel(w,DlgBase,0x10)+"/"+Sel(w,DlgBase,0x11)+"; mood="+Vis(w,DlgBase,0x60)+")");if(!Sel(w,DlgBase,0x10)||Sel(w,DlgBase,0x11))Issue("price: band 1 wedges wrong");Click(w,DlgBase,0x16);Step=4;At=now.AddSeconds(2.5);return false;
      case 4:Note("price_band7(band="+Cap(w,DlgBase,0x50)+"; marked="+Sel(w,DlgBase,0x10)+"/"+Sel(w,DlgBase,0x16)+"; mood="+Vis(w,DlgBase,0x66)+")");Price0=B.PricePercent;if(!Click(w,DlgBase,1))return Skip("price: accept missing");Step=5;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;
      case 5:{if(w!=null){if(now>Deadline)return Skip("price: dialog did not close");return false;}
       int want=BusinessPresentation.BandPercent(6,BusinessRules.WholesaleDiscount[Market.WholesaleLevel(B)]);
       if(B.PricePercent!=want&&now<Deadline)return false;
       Note("price_accepted(price "+Price0+" -> "+B.PricePercent+"; expected="+want+")");if(B.PricePercent!=want)Issue("price: accepted band not applied");return Done();}
     }
     return false;
    }
    // ---------------------------------------------------------------- hiring (phone call): native window 0.38.32
    // Elanvr.OpenForBusiness.Hire.Native (base 0xD0FDC000): row, check box, trash, hire glass, badge pages, accept.
    private const uint HireBase=0xD0FDC000;private int HireRow=-1;private ulong HireId;
    private string HireState(WindowBase w)
    {
     int badges=0;for(uint s=0;s<4;s++)if(Vis(w,HireBase,0x180+s))badges++;string rows="";
     for(uint n=0;n<5;n++)if(Vis(w,HireBase,0x10+n))rows+=(Sel(w,HireBase,0x10+n)?">":"")+Cap(w,HireBase,0x30+n)+(Sel(w,HireBase,0xB0+n)?"[x]":"[ ]")+",";
     HireDialog d=HireDialog.Current;
     return "rows="+rows+"; remaining="+Cap(w,HireBase,9)+"; page="+Cap(w,HireBase,0x0A)+"; name="+Cap(w,HireBase,0x50)+"; wage="+Cap(w,HireBase,0x51)+"; job="+Cap(w,HireBase,0x54)+"; badges="+badges+"; badgeArrows="+Vis(w,HireBase,7)+"/"+On(w,HireBase,7)+","+Vis(w,HireBase,0x0C)+"/"+On(w,HireBase,0x0C)+"; nobadge="+(Vis(w,HireBase,0x0B)?Cap(w,HireBase,0x0B):"-")+"; hire="+Vis(w,HireBase,5)+"/"+On(w,HireBase,5)+"; remove="+Vis(w,HireBase,6)+"; accept="+On(w,HireBase,1)+"; dialog="+(d==null?"none":d.Describe());
    }
    public bool Hire()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Modal(HireBase,0x30);
     if(Step==0){if(!Idle(now))return false;sKeepModal=now.AddSeconds(240);Count0=Market.EmployeeCount(B);if(!Phone(1,"hire"))return Skip("hire: phone row missing");F.AimAt(Leader,"ui_hire");Step=1;Deadline=now.AddSeconds(90);At=now.AddSeconds(2);return false;}
     if(Step==1){if(w==null){if(Modal(DlgBase,0x30)!=null)return Skip("hire: the TS2 window opened instead of the native one");if(now>Deadline)return Skip("hire: dialog did not open");return false;}
      Note("hire_open(title="+Cap(w,HireBase,8)+"; business="+Cap(w,HireBase,0x0D)+"; "+HireState(w)+")");Log("UI_BENCH_SHOT; hire_open");Step=2;At=now.AddSeconds(3);return false;}
     if(Step<20&&w==null)return Skip("hire: dialog closed early at step "+Step);
     HireDialog dlg=HireDialog.Current;
     switch(Step){
      case 2:{
       // The candidate to hire: the first without a job (no confirmation dialog), else row 0. Six badges are given
       // to it in this lab session so the badge pages can be checked.
       if(dlg==null||dlg.CandidateCount==0)return Skip("hire: no candidates");HireRow=0;
       for(int i=0;i<dlg.CandidateCount;i++)if(dlg.Candidate(i).Occupation==null){HireRow=i;break;}
       SimDescription d=dlg.Candidate(HireRow);HireId=d.SimDescriptionId;TalentData t=Registry.Talents(HireId);
       if(t!=null){int[] pts={1000,700,400,1000,700,400};for(int k=0;k<6;k++)t.AddPoints((BadgeKind)k,pts[k]);}
       if(!Click(w,HireBase,0x10+(uint)(HireRow%5)))return Skip("hire: candidate row missing");Step=3;At=now.AddSeconds(2.5);return false;}
      case 3:{Note("hire_selected("+HireState(w)+")");Log("UI_BENCH_SHOT; hire_selected");
       if(Cap(w,HireBase,0x50)!=SimDescription.Find(HireId).FullName)Issue("hire: header does not show the clicked candidate");
       int badges=0;for(uint s=0;s<4;s++)if(Vis(w,HireBase,0x180+s))badges++;if(badges!=4||!On(w,HireBase,0x0C))Issue("hire: first badge page should show 4 badges and an enabled next arrow (badges="+badges+")");
       if(!Click(w,HireBase,0x0C))Issue("hire: badge next arrow missing");Step=4;At=now.AddSeconds(2);return false;}
      case 4:{int badges=0;for(uint s=0;s<4;s++)if(Vis(w,HireBase,0x180+s))badges++;Note("hire_badges_page2(badges="+badges+"; prev="+On(w,HireBase,7)+"; next="+On(w,HireBase,0x0C)+")");Log("UI_BENCH_SHOT; hire_badges2");
       if(badges!=2||!On(w,HireBase,7)||On(w,HireBase,0x0C))Issue("hire: second badge page should show 2 badges, prev on, next off");
       Click(w,HireBase,7);Step=5;At=now.AddSeconds(2);return false;}
      case 5:{uint row=0xB0+(uint)(HireRow%5);if(!Click(w,HireBase,row))return Skip("hire: check box missing");Step=6;At=now.AddSeconds(2);return false;}
      case 6:{uint row=0xB0+(uint)(HireRow%5);Note("hire_checked("+HireState(w)+")");Log("UI_BENCH_SHOT; hire_checked");
       if(!Sel(w,HireBase,row)||!Vis(w,HireBase,6)||Vis(w,HireBase,5)||!On(w,HireBase,1))Issue("hire: check box did not add the candidate");
       if(!Click(w,HireBase,6))Issue("hire: remove glass missing");Step=7;At=now.AddSeconds(2);return false;}
      case 7:{uint row=0xB0+(uint)(HireRow%5);Note("hire_removed("+HireState(w)+")");
       if(Sel(w,HireBase,row)||!Vis(w,HireBase,5)||On(w,HireBase,1))Issue("hire: remove glass did not take the candidate out");
       if(!Click(w,HireBase,5))return Skip("hire: hire glass disabled");Step=8;At=now.AddSeconds(2);return false;}
      case 8:{uint row=0xB0+(uint)(HireRow%5);Note("hire_marked("+HireState(w)+")");Log("UI_BENCH_SHOT; hire_marked");
       if(!Sel(w,HireBase,row)||!Vis(w,HireBase,6)||!On(w,HireBase,1))Issue("hire: hire glass did not add the candidate");
       if(!Click(w,HireBase,1))return Skip("hire: accept disabled");Step=20;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;}
      case 20:{if(w!=null){if(now>Deadline)return Skip("hire: dialog did not close");return false;}
       WindowBase other=UIManager.GetModalWindow();
       if(other!=null&&other.Visible){Button ok=Find(other,OFBLocalization.Text("Aceptar"),0);Note("hire_confirm(text="+Dump(other,0)+"; ok="+(ok!=null)+")");if(ok==null)return Skip("hire: job confirmation without an accept button");
        MouseAsk(ok,"hire_confirm_ok");Step=21;Deadline=now.AddSeconds(45);At=now.AddSeconds(0.5);return false;}
       Step=22;Deadline=now.AddSeconds(15);At=now.AddSeconds(1.5);return false;}
      case 21:{WindowBase other=UIManager.GetModalWindow();Button ok=other!=null&&other.Visible?Find(other,OFBLocalization.Text("Aceptar"),0):null;
       if(ok!=null){if(now<Deadline)return false;Issue("mouse: hire confirmation not clicked by the host helper; synthetic fallback");Fire(ok,ClickEvent,0);}
       Step=22;Deadline=now.AddSeconds(15);At=now.AddSeconds(1.5);return false;}
      case 22:if(Market.EmployeeCount(B)<=Count0&&now<Deadline)return false;
       Note("hire_done(employees "+Count0+" -> "+Market.EmployeeCount(B)+"; hired="+(B.Employee(HireId)!=null)+")");if(Market.EmployeeCount(B)!=Count0+1||B.Employee(HireId)==null)Issue("hire: accepted candidate not hired");return Done();
     }
     return false;
    }
    // ---------------------------------------------------------------- community business and succession (0.38.36)
    // The nearest unowned community lot without a business becomes a community shop (ClothingCommunity.EnsureRetail, as
    // the mod does for a lot with a register); the next Town() runs on it.
    public bool CommunityPrep()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     Lot home=Leader==null?null:Leader.LotHome;Vector3 origin=home!=null?home.GetCenterPosition():Vector3.Zero;Lot best=null;float bestD=float.MaxValue;
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||!ClothingCommunity.Unowned(l)||Registry.At(l)!=null)continue;float d=(l.GetCenterPosition()-origin).Length();if(d<bestD){bestD=d;best=l;}}
     if(best==null)return Skip("community: no free unowned community lot");
     Community=ClothingCommunity.EnsureRetail(best);if(Community==null)return Skip("community: EnsureRetail returned nothing");
     List<BusinessDayHours> week=BusinessScheduleRules.Week(Community);bool allDay=true;foreach(BusinessDayHours h in week)if(h.Closed||h.Open!=h.Close)allDay=false;
     Note("community_ready(lot="+best.LotId+"; name="+Community.Name+"; open="+Community.Open+"; stored="+(Community.WeekSchedule!=null)+"; week24h="+allDay+")");
     if(!allDay)Issue("community: default week is not 24 hours");
     TownBiz=Community;return Done();
    }
    // Every day closed: the shop closes on the next maintenance tick and its staff go off duty; no stored hours again: it
    // reopens (24 hours).
    public bool CommunityHoursCheck()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;BusinessData c=Community;
     if(c==null||!Registry.Data.Businesses.Contains(c))return Skip("community_hours: no community business");
     if(Step==0){if(!Idle(now))return false;Note("community_before(open="+c.Open+"; staffOnDuty="+c.StaffOnDuty+")");
      List<BusinessDayHours> week=new List<BusinessDayHours>();for(int i=0;i<7;i++)week.Add(new BusinessDayHours(true,540,1080));BusinessScheduleRules.Store(c,week);c.AutomaticHours=true;
      Log("UI_BENCH_COMMUNITY; all days off");Step=1;Deadline=now.AddSeconds(60);At=now.AddSeconds(2);return false;}
     if(Step==1){if(c.Open||c.StaffOnDuty){if(now>Deadline)return Skip("community_hours: still open after every day was made a day off (open="+c.Open+"; staff="+c.StaffOnDuty+")");return false;}
      Note("community_closed(open="+c.Open+"; staffOnDuty="+c.StaffOnDuty+"; session="+(Market.Session(c,false)!=null)+")");
      c.WeekSchedule=null;Log("UI_BENCH_COMMUNITY; hours cleared");Step=2;Deadline=now.AddSeconds(60);At=now.AddSeconds(2);return false;}
     if(!c.Open||!c.StaffOnDuty){if(now>Deadline)return Skip("community_hours: did not reopen (open="+c.Open+"; staff="+c.StaffOnDuty+")");return false;}
     Note("community_reopened(open="+c.Open+"; staffOnDuty="+c.StaffOnDuty+")");return Done();
    }
    // Succession on the owned shop B (owner: the active Sim). 1) The heir order the active Sim's family would follow.
    // 2) The registered owner is a Sim of another household (as after moving out): the title goes to a living member of
    // the owning household. 3) An extra business on a free lot whose household is gone: nobody inherits, it ends.
    public bool SuccessionCheck()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;if(!Idle(now))return false;
     Household h=Registry.Household(B);if(h==null||Leader==null)return Skip("succession: no owning household");
     ulong leader=Leader.SimDescription.SimDescriptionId;
     SimDescription next=BusinessSuccession.Heir(null,h,leader);string members="";foreach(SimDescription d in h.SimDescriptions)members+=(members.Length==0?"":",")+d.FullName+"/"+d.Age+(d.IsDead?"/dead":"");
     SimDescription spouse=Leader.SimDescription.IsMarried?Leader.SimDescription.Partner:null;
     Note("succession_family(owner="+Leader.FullName+"; spouse="+(spouse==null?"none":spouse.FullName)+"; household="+members+"; eldest_other="+(next==null?"none":next.FullName)+")");
     // 2) owner in another household.
     ulong outsider=0;foreach(StaffData e in B.Employees){SimDescription d=SimDescription.Find(e.SimId);if(d!=null&&!d.IsDead&&d.Household!=h){outsider=e.SimId;break;}}
     if(outsider==0)return Skip("succession: no employee from another household");
     B.OwnerSimId=outsider;bool kept=BusinessSuccession.Check(B,h);SimDescription heir=SimDescription.Find(B.OwnerSimId);
     SimDescription want=BusinessSuccession.Heir(null,h,outsider);
     Note("succession_moved(kept="+kept+"; heir="+(heir==null?"none":heir.FullName)+"; expected="+(want==null?"none":want.FullName)+"; inHousehold="+(heir!=null&&heir.Household==h)+")");
     if(!kept||heir==null||heir.Household!=h||heir!=want)Issue("succession: title did not pass to the expected household member");
     B.OwnerSimId=leader;BusinessSuccession.Check(B,h);if(B.OwnerSimId!=leader)Issue("succession: owner not restored");
     // 3) nobody left.
     Lot free=null;foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l!=null&&!l.IsWorldLot&&l.IsCommunityLot&&Registry.At(l)==null&&l!=Registry.Lot(Community)){free=l;break;}}
     if(free==null)return Skip("succession: no free lot for the orphan business");
     BusinessData orphan=new BusinessData{World=B.World,LotId=free.LotId,OwnerHouseholdId=0xDEADBEEFUL,OwnerSimId=0xDEADBEEFUL,Name="Bench orphan",LastTick=Bootstrap.Now};Registry.Data.Businesses.Add(orphan);
     bool barBefore=TownBusinessBar.Find(free.LotId)!=null;bool alive=BusinessSuccession.Check(orphan,null);
     Note("succession_orphan(barBefore="+barBefore+"; kept="+alive+"; registered="+Registry.Data.Businesses.Contains(orphan)+"; barAfter="+(TownBusinessBar.Find(free.LotId)!=null)+")");
     if(alive||Registry.Data.Businesses.Contains(orphan))Issue("succession: business without heirs was not removed");if(barBefore)Issue("succession: bar offered for a business whose household is gone");
     Note("succession_owned_still(owns="+Market.OwnsBusinessProperty(B)+")");if(!Market.OwnsBusinessProperty(B))Issue("succession: the owned business lost its property");
     DeedSuccession(h,outsider);
     return Done();
    }
    // 4) 0.38.37: a business on a lot the household holds by deed (a free community lot given as a venue). Its registered
    // owner is the outsider employee (as after moving out), who is given for the test a child living in another household
    // with a home: the title and the deed go to the first heir in the family order (that child, or the outsider's spouse),
    // outside the owning household. Undone afterwards (the bench never saves).
    private void DeedSuccession(Household h,ulong outsider)
    {
     SimDescription z=SimDescription.Find(outsider);Household hz=z==null?null:z.Household;SimDescription y=null;
     foreach(SimDescription d in SimDescription.GetSimDescriptionsInWorld()){Household x=d.Household;if(d!=z&&!d.IsDead&&d.IsHuman&&d.Age>=CASAgeGenderFlags.YoungAdult&&x!=null&&x!=h&&x.LotHome!=null&&x.RealEstateManager!=null&&!d.IsMarried&&d.Genealogy!=null){y=d;break;}}
     if(z==null||y==null||z.Genealogy==null){Skip("succession_deed: no outsider or no relative candidate");return;}
     Lot deed=null;foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l!=null&&!l.IsWorldLot&&l.IsCommunityLot&&ClothingCommunity.Unowned(l)&&Registry.At(l)==null&&l!=Registry.Lot(Community)&&l.CommercialLotSubType!=CommercialLotSubType.kEP10_Resort){deed=l;break;}}
     if(deed==null){Skip("succession_deed: no free community lot");return;}
     Sims3.Gameplay.RealEstate.PropertyData given=null;try{given=h.RealEstateManager.PurchaseVenue(deed,true) as Sims3.Gameplay.RealEstate.PropertyData;}catch(Exception ex){Note("succession_deed_venue_error("+ex.GetType().Name+")");}
     if(given==null){Skip("succession_deed: the household could not take the venue deed");return;}
     BusinessData d2=new BusinessData{World=B.World,LotId=deed.LotId,OwnerHouseholdId=h.HouseholdId,OwnerSimId=outsider,Name="Bench deed",LastTick=Bootstrap.Now};Registry.Data.Businesses.Add(d2);
     bool ownsBefore=Market.OwnsBusinessProperty(d2);z.Genealogy.AddChild(y.Genealogy);
     // The heir already works there (0.38.37): once the business is theirs, the contract must end.
     StaffData asStaff=new StaffData();asStaff.SimId=y.SimDescriptionId;asStaff.Job=StaffJob.Sales;d2.Employees.Add(asStaff);
     SimDescription spouse=z.IsMarried?z.Partner:null;
     bool kept=BusinessSuccession.Check(d2,h);SimDescription heir=SimDescription.Find(d2.OwnerSimId);Household hh=heir==null?null:heir.Household;
     bool moved=hh!=null&&hh!=h&&d2.OwnerHouseholdId==hh.HouseholdId&&hh.RealEstateManager.FindProperty(deed)!=null&&h.RealEstateManager.FindProperty(deed)==null;
     Note("succession_deed(lot="+deed.LotId+"; ownsBefore="+ownsBefore+"; owner="+z.FullName+"; child="+y.FullName+"; spouse="+(spouse==null?"none":spouse.FullName)+"; kept="+kept+"; heir="+(heir==null?"none":heir.FullName)+"; heirHousehold="+(hh==null?"none":hh.Name)+"; deedMoved="+moved+"; owns="+Market.OwnsBusinessProperty(d2)+"; bar="+(TownBusinessBar.Find(deed.LotId)!=null)+")");
     if(!kept||!moved||(heir!=y&&heir!=spouse))Issue("succession_deed: title and deed did not pass to the relative in another household");
     if(!Market.OwnsBusinessProperty(d2))Issue("succession_deed: the heir's household does not hold the business");
     BusinessSuccession.ReleaseFamilyStaff(d2);Note("succession_deed_staff(heirWasStaff=True; quit="+asStaff.Quit+")");
     if(heir==y&&!asStaff.Quit)Issue("succession_deed: the heir is still an employee of their own business");
     z.Genealogy.RemoveDirectRelation(y.Genealogy);
     foreach(Household x in new Household[]{h,hh}){if(x==null||x.RealEstateManager==null)continue;Sims3.Gameplay.RealEstate.PropertyData p=x.RealEstateManager.FindProperty(deed);if(p!=null)x.RealEstateManager.RemoveFromProperties(p);}
     Market.Unregister(d2);Note("succession_deed_cleanup(registered="+Registry.Data.Businesses.Contains(d2)+"; unowned="+ClothingCommunity.Unowned(deed)+")");
    }
    // ---------------------------------------------------------------- Edit Town business bar (0.38.33)
    // The scenario task only runs in live mode, so the Edit Town part is driven from the main window tick:
    // enter Edit Town, select the business lot through the native model (as a click on its map tag does), check the
    // strip, open and close the schedule and information windows with their glass buttons, select a lot without a
    // business (strip hidden), select the business again (strip back), then return to live mode.
    private const uint TownBarBase=0xD0FDD000;
    private BusinessData TownBiz,Community;private Window TownMain;private int TownStep;private DateTime TownAt,TownDeadline,TownStepDeadline;private bool TownDone;private ulong TownLot;private DateTime TownLeaveBy;
    // 0.38.40: no staff cap. Real hires (two bench households of five adults on free residential lots) through
    // Market.Hire until the business has eleven employees; then the TS2 hiring window must read «Personal: N».
    private static List<SimDescription> sMany;private int ManyBefore;
    public bool Many()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     switch(Step){
      case 0:{
       ManyBefore=Market.EmployeeCount(B);
       bool reused=sMany!=null;if(reused)foreach(SimDescription d in sMany)if(d==null||d.Household==null||d.LotHome==null)reused=false;
       if(!reused){sMany=new List<SimDescription>();List<Lot> free=new List<Lot>();
        foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l!=null&&!l.IsWorldLot&&l.IsResidentialLot&&l.Household==null&&l!=Home)free.Add(l);}
        string[] names={"Alba","Bruno","Clara","Dario","Eva","Fabio","Gema","Hugo","Ines","Julio"};
        for(int h=0;h<2&&h<free.Count;h++){Household k=Household.Create();k.SetName("OFB Bench Plantilla "+(h+1));
         for(int i=0;i<5;i++){SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,i%2==0?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)continue;d.FirstName=names[h*5+i];d.LastName="Plantilla";k.Add(d);sMany.Add(d);}
         try{free[h].MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_MANY_MOVEIN_FAIL; "+ex.Message);}}
       }
       int hired=0,refused=0;
       foreach(SimDescription d in sMany){if(Market.EmployeeCount(B)>=11)break;if(B.Employee(d.SimDescriptionId)!=null)continue;
        if(Market.Hire(B,d)){hired++;StaffData e=B.Employee(d.SimDescriptionId);if(e!=null)e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d)*2+1);}else{refused++;Log("UI_BENCH_MANY_REFUSED; "+d.FullName+"; eligible="+EmployeeRecruitment.Eligible(B,d)+"; home="+(d.LotHome!=null));}}
       int count=Market.EmployeeCount(B);int formal=0;foreach(StaffData e in B.Employees){SimDescription d=SimDescription.Find(e.SimId);if(!e.Quit&&d!=null&&d.Occupation is EmployeeOccupation)formal++;}
       Note("staff_many(before="+ManyBefore+"; hired="+hired+"; refused="+refused+"; employees="+count+"; formal="+formal+"; canHireMore="+BusinessPresentation.CanHire(count,0)+")");
       if(count<=8)return Fail("staff cap: only "+count+" employees after hiring "+hired);
       if(!BusinessPresentation.CanHire(count,0))Issue("staff cap: CanHire false at "+count);
       sKeepModal=now.AddSeconds(60);Sim actor=Leader;BusinessData b=B;
       Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{try{BusinessDialog.Hire(actor,b);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_MANY_HIRE_FAIL; "+ex.Message);}})));
       Step=1;At=now.AddSeconds(3);Deadline=now.AddSeconds(30);return false;}
      case 1:{WindowBase m=UIManager.GetModalWindow();Text t=m==null?null:(m.GetChildByID(0xD0FDC009u,true)??m.GetChildByID(DlgBase+9,true))as Text; // native HireDialog, else the TS2 fallback
       if(t==null){if(now>Deadline){sKeepModal=DateTime.MinValue;Issue("staff cap: hiring window did not open");return Done();}return false;}
       string want=TownBusinessText.Text(TownBusinessText.Staff,Market.EmployeeCount(B));Note("hire_personal(caption="+t.Caption+"; want="+want+")");
       if(t.Caption!=want)Issue("staff cap: hiring line '"+t.Caption+"' != '"+want+"'");
       Log("UI_BENCH_SHOT; hire_personal");Step=2;At=now.AddSeconds(3);Deadline=now.AddSeconds(20);return false;}
      case 2:{sKeepModal=DateTime.MinValue;WindowBase m=UIManager.GetModalWindow();if(m!=null&&m.Visible&&now<Deadline){CancelOurs();At=now.AddSeconds(2);return false;}return Done();}
     }
     return false;
    }
    public bool Town()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     if(Step==0){
      if(!Idle(now))return false;TownMain=UIManager.GetMainWindow();if(TownMain==null)return Skip("town: no main window");
      if(TownBiz==null)TownBiz=B;Lot lot=Registry.Lot(TownBiz);TownLot=lot==null?0:lot.LotId;if(TownLot==0)return Skip("town: business lot missing");
      TownStep=0;TownDone=false;TownAt=now.AddSeconds(1);TownDeadline=now.AddMinutes(5);TownMain.Tick+=TownTick;
      Log("UI_BENCH_TOWN; enter; lot="+TownLot);GameStates.TransitionToEditTown();Step=1;Deadline=now.AddMinutes(7);return false;
     }
     if(!TownDone){if(now>Deadline){if(TownMain!=null)TownMain.Tick-=TownTick;return Skip("town: did not come back from Edit Town (step "+TownStep+")");}return false;}
     if(TownMain!=null)TownMain.Tick-=TownTick;return Done();
    }
    private static IEditTownModel TownModel{get{return Responder.Instance==null?null:Responder.Instance.EditTownModel;}}
    private bool TownSelect(ulong lot,string what)
    {
     IEditTownModel m=TownModel;if(m==null){Issue("town: no Edit Town model");return false;}
     UIBinInfo info=m.FindHouseholdBinInfo(lot);if(info==null)info=m.FindLotBinInfo(lot);if(info==null)info=m.FindCommunityLotBinInfo(lot);
     if(info==null){Issue("town: no bin info for "+what+" lot "+lot);return false;}
     m.SetCurrentSelection(info,InfoSource.World);Log("UI_BENCH_TOWN; selected="+what+"; lot="+lot+"; household="+info.HouseholdId);return true;
    }
    // TS3 asks «¿Quieres guardar tu ciudad antes de continuar?» when entering and leaving Edit Town (InWorldState.
    // PromptedSave, a ThreeButtonDialog). The bench never saves: it answers «Continuar sin más» exactly as that button's
    // handler does (mResult = SecondButton, EndDialog(3)); a synthetic click carries no ButtonID and is ignored.
    private bool TownAnswer()
    {
     WindowBase w=UIManager.GetModalWindow();if(w==null||!w.Visible)return false;
     ThreeButtonDialog d=ModalOwner(w)as ThreeButtonDialog;if(d==null)return false;
     Button second=w.GetChildByID(3,true)as Button;string cont=Sims3.Gameplay.Utilities.Localization.LocalizeString("Ui/Caption/PromptedSave:Continue");
     if(second==null||second.Caption!=cont)return false;
     FieldInfo result=typeof(ThreeButtonDialog).GetField("mResult",BindingFlags.Instance|BindingFlags.NonPublic);
     MethodInfo end=typeof(ModalDialog).GetMethod("EndDialog",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,new Type[]{typeof(uint)},null);
     if(result==null||end==null){Issue("town: cannot answer the save prompt");return false;}
     result.SetValue(d,ThreeButtonDialog.ButtonPressed.SecondButton);end.Invoke(d,new object[]{3u});
     Log("UI_BENCH_TOWN; save_prompt_answered="+cont);return true;
    }
    private void TownTick(WindowBase sender,UIEventArgs e)
    {
     DateTime now=DateTime.UtcNow;if(TownDone||now<TownAt)return;
     try{
      if(now>TownDeadline&&TownStep<20){Issue("town: deadline at step "+TownStep);TownStep=20;}
      switch(TownStep){
       case 0:if(!GameStates.IsEditTownState){TownAnswer();return;}Log("UI_BENCH_TOWN; edit_town");TownStep=1;TownAt=now.AddSeconds(6);return;
       case 1:if(!TownSelect(TownLot,"business")){TownStep=20;return;}TownStep=2;TownAt=now.AddSeconds(2);TownStepDeadline=now.AddSeconds(20);return;
       case 2:
        if(TownBusinessBar.Business!=TownBiz){if(now>TownStepDeadline){Issue("town: strip not shown ("+TownBusinessBar.Status+")");TownStep=20;}return;}
        Note("town_bar("+TownBusinessBar.Status+")");Log("UI_BENCH_SHOT; town_bar");TownStep=3;TownAt=now.AddSeconds(3);return;
       case 3:{Button b=Get(TownBusinessBar.Bar,TownBarBase,1)as Button;if(b==null||!b.Visible||!b.Enabled){Issue("town: schedule glass missing");TownStep=6;return;}
        Note("town_tips(schedule="+b.TooltipText+"; info="+(Get(TownBusinessBar.Bar,TownBarBase,2)==null?"<none>":Get(TownBusinessBar.Bar,TownBarBase,2).TooltipText)+")");
        TownStep=4;TownAt=now.AddSeconds(2);TownStepDeadline=now.AddSeconds(20);Log("UI_BENCH_CLICK; town schedule");Fire(b,ClickEvent,0);return;}
       case 4:{BusinessScheduleDialog d=BusinessScheduleDialog.Open;if(d==null){if(now>TownStepDeadline){Issue("town: schedule window did not open");TownStep=6;}return;}
        {WindowBase m=UIManager.GetModalWindow();WindowBase sw=m==null?null:m.GetChildByID(0xD0FBD005u,true),sw0=m==null?null:m.GetChildByID(0xD0FBD004u,true);Text hint=m==null?null:m.GetChildByID(0xD0FBD00Eu,true)as Text;
         bool switchShown=sw!=null&&sw.Visible||sw0!=null&&sw0.Visible;
         Note("town_schedule(open; business="+TownBiz.Name+"; community="+TownBiz.PublicCommunity+"; switch="+switchShown+"; hint="+(hint==null?"<none>":hint.Caption)+")");
         if(TownBiz.PublicCommunity&&switchShown)Issue("town: automatic-opening switch shown for a community business");if(!TownBiz.PublicCommunity&&!switchShown)Issue("town: automatic-opening switch missing");}Log("UI_BENCH_SHOT; town_schedule");TownStep=5;TownAt=now.AddSeconds(3);return;}
       case 5:{BusinessScheduleDialog d=BusinessScheduleDialog.Open;if(d!=null){d.OnTriggerCancel();TownAt=now.AddSeconds(2);return;}TownStep=6;TownAt=now.AddSeconds(2);return;}
       case 6:{Button b=Get(TownBusinessBar.Bar,TownBarBase,2)as Button;if(b==null||!b.Visible||!b.Enabled){Issue("town: info glass missing");TownStep=9;return;}
        TownStep=7;TownAt=now.AddSeconds(2);TownStepDeadline=now.AddSeconds(20);Log("UI_BENCH_CLICK; town info");Fire(b,ClickEvent,0);return;}
       case 7:{BusinessInfoDialog d=BusinessInfoDialog.Current;if(d==null){if(now>TownStepDeadline){Issue("town: information window did not open");TownStep=9;}return;}
        {string info=d.Describe();Note("town_info("+info+")");
         if(TownBiz.PublicCommunity&&info.IndexOf(TownBusinessText.Text(TownBusinessText.CommunityOwner))<0)Issue("town: community owner line missing");
         if(TownBiz.PublicCommunity&&info.IndexOf(BusinessScheduleText.Text(BusinessScheduleText.AllDay))<0)Issue("town: community hours not 24 hours");}
        // 0.38.40: more than eight employees: the staff card pages (pager 0x03 / 0x0E / 0x04).
        {int staff=Market.EmployeeCount(TownBiz);WindowBase m=UIManager.GetModalWindow();WindowBase pr=m==null?null:m.GetChildByID(0xD0FDE003u,true),nx=m==null?null:m.GetChildByID(0xD0FDE004u,true);Text pg=m==null?null:m.GetChildByID(0xD0FDE00Eu,true)as Text;
         bool back=pr!=null&&pr.Visible,forward=nx!=null&&nx.Visible,shown=pg!=null&&pg.Visible;
         Note("town_pages(staff="+staff+"; pages="+d.StaffPages+"; page="+d.CurrentStaffPage+"; text="+shown+":"+(pg==null?"<none>":pg.Caption)+"; back="+back+"; forward="+forward+")");
         if(staff>8&&(d.StaffPages!=(staff+7)/8||!shown||back||!forward||pg.Caption!="1 / "+d.StaffPages))Issue("town: staff pager wrong on page 1");
         if(staff<=8&&(shown||back||forward))Issue("town: staff pager shown with "+staff+" employees");
         Log("UI_BENCH_SHOT; town_info");TownStep=staff>8?13:8;TownAt=now.AddSeconds(4);return;}}
       case 13:{BusinessInfoDialog d=BusinessInfoDialog.Current;WindowBase m=UIManager.GetModalWindow();Button nx=m==null?null:m.GetChildByID(0xD0FDE004u,true)as Button;
        if(d==null||nx==null){Issue("town: staff pager gone");TownStep=8;return;}Log("UI_BENCH_CLICK; town staff next");Fire(nx,ClickEvent,0);TownStep=14;TownAt=now.AddSeconds(2);return;}
       case 14:{BusinessInfoDialog d=BusinessInfoDialog.Current;if(d==null){Issue("town: information window closed on page change");TownStep=9;return;}
        bool clicked=d.CurrentStaffPage==1;if(!clicked)d.StaffPage(1);
        WindowBase m=UIManager.GetModalWindow();Button pr=m==null?null:m.GetChildByID(0xD0FDE003u,true)as Button,nx=m==null?null:m.GetChildByID(0xD0FDE004u,true)as Button;Text pg=m==null?null:m.GetChildByID(0xD0FDE00Eu,true)as Text;
        int rows=0;string names="";for(uint i=0;i<8;i++){Text t=m==null?null:m.GetChildByID(0xD0FDE070u+i,true)as Text;if(t!=null&&t.Visible){rows++;names+=t.Caption+",";}}
        int staff=Market.EmployeeCount(TownBiz),want=staff-8;
        Note("town_page2(click="+clicked+"; page="+d.CurrentStaffPage+"; rows="+rows+"; want="+want+"; text="+(pg==null?"<none>":pg.Caption)+"; back="+(pr!=null&&pr.Visible&&pr.Enabled)+"; forward="+(nx!=null&&nx.Visible)+"; names="+names+")");
        if(d.CurrentStaffPage!=1||rows!=want||pg==null||pg.Caption!="2 / 2"||pr==null||!pr.Visible||!pr.Enabled||nx==null||nx.Visible)Issue("town: staff page 2 wrong");
        Log("UI_BENCH_SHOT; town_info_page2");TownStep=15;TownAt=now.AddSeconds(4);return;}
       case 15:{BusinessInfoDialog d=BusinessInfoDialog.Current;WindowBase m=UIManager.GetModalWindow();Button pr=m==null?null:m.GetChildByID(0xD0FDE003u,true)as Button;
        if(d==null||pr==null){Issue("town: staff back arrow gone");TownStep=8;return;}Log("UI_BENCH_CLICK; town staff back");Fire(pr,ClickEvent,0);TownStep=16;TownAt=now.AddSeconds(2);return;}
       case 16:{BusinessInfoDialog d=BusinessInfoDialog.Current;if(d==null){Issue("town: information window closed on page change");TownStep=9;return;}
        bool clicked=d.CurrentStaffPage==0;if(!clicked)d.StaffPage(-1);WindowBase m=UIManager.GetModalWindow();Button pr=m==null?null:m.GetChildByID(0xD0FDE003u,true)as Button,nx=m==null?null:m.GetChildByID(0xD0FDE004u,true)as Button;Text pg=m==null?null:m.GetChildByID(0xD0FDE00Eu,true)as Text;
        int rows=0;for(uint i=0;i<8;i++){Text t=m==null?null:m.GetChildByID(0xD0FDE070u+i,true)as Text;if(t!=null&&t.Visible)rows++;}
        Note("town_page1_again(click="+clicked+"; page="+d.CurrentStaffPage+"; rows="+rows+"; text="+(pg==null?"<none>":pg.Caption)+"; back="+(pr!=null&&pr.Visible)+"; forward="+(nx!=null&&nx.Visible)+")");
        if(d.CurrentStaffPage!=0||rows!=8||pg==null||pg.Caption!="1 / 2"||pr==null||pr.Visible||nx==null||!nx.Visible)Issue("town: staff page 1 after back wrong");
        Log("UI_BENCH_SHOT; town_info_page1_again");TownStep=8;TownAt=now.AddSeconds(3);return;}
       case 8:{BusinessInfoDialog d=BusinessInfoDialog.Current;if(d!=null){d.Close();TownAt=now.AddSeconds(2);return;}TownStep=9;TownAt=now.AddSeconds(1);return;}
       case 9:{IEditTownModel m=TownModel;ulong other=0;
        if(m!=null)foreach(UIBinInfo i in m.GetInWorldLotBinInfoList())if(i!=null&&i.LotId!=0&&i.LotId!=TownLot&&TownBusinessBar.Find(i.LotId)==null&&Registry.At(LotManager.GetLot(i.LotId))==null){other=i.LotId;if(i.HouseholdId!=0)break;}
        if(other==0||!TownSelect(other,"other")){Issue("town: no lot without business to select");TownStep=11;return;}
        TownStep=10;TownAt=now.AddSeconds(3);return;}
       case 10:Note("town_other(shown="+(TownBusinessBar.Business!=null)+"; "+TownBusinessBar.Status+")");if(TownBusinessBar.Business!=null)Issue("town: strip still shown on a lot without business");
        Log("UI_BENCH_SHOT; town_other");TownStep=11;TownAt=now.AddSeconds(2);return;
       case 11:if(!TownSelect(TownLot,"business")){TownStep=20;return;}TownStep=12;TownAt=now.AddSeconds(3);return;
       case 12:Note("town_again(shown="+(TownBusinessBar.Business==TownBiz)+"; "+TownBusinessBar.Status+")");if(TownBusinessBar.Business!=TownBiz)Issue("town: strip not shown again on the business lot");
        Log("UI_BENCH_SHOT; town_again");TownStep=20;TownAt=now.AddSeconds(3);return;
       case 20:{if(BusinessScheduleDialog.Open!=null){BusinessScheduleDialog.Open.OnTriggerCancel();return;}if(BusinessInfoDialog.Current!=null){BusinessInfoDialog.Current.Close();return;}
        Log("UI_BENCH_TOWN; leave");TownStep=21;TownAt=now.AddSeconds(1);TownLeaveBy=now.AddMinutes(3);Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{GameStates.TransitionToLiveMode();})));return;}
       case 21:if(!GameStates.IsLiveState){if(!TownAnswer()&&now>TownLeaveBy){Issue("town: did not return to live mode");TownDone=true;}return;}Note("town_live(bar="+(TownBusinessBar.Business!=null)+")");if(TownBusinessBar.Business!=null)Issue("town: strip still shown in live mode");TownDone=true;return;
      }
     }catch(ResetException){throw;}catch(Exception ex){Issue("town: "+ex.GetType().Name+": "+ex.Message);TownStep=20;TownAt=now.AddSeconds(1);}
    }

    // ---------------------------------------------------------------- wage (WagePanel, employee social)
    public bool Wage()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Modal(WageBase,0x10);StaffData e=B.Employee(WageId);
     if(Step==0){if(e==null)return Skip("wage: employee missing");if(!Idle(now))return false;sKeepModal=now.AddSeconds(180);if(!Order(WageId,EmployeeManagement.Command.Wage,"ui_wage"))return Skip("wage: Dirección row missing");Sim s=Staff.Live(WageId);if(s!=null)F.AimAt(s,"ui_wage");Step=1;Deadline=now.AddSeconds(90);At=now.AddSeconds(2);return false;}
     if(Step==1){if(w==null){if(now>Deadline)return Skip("wage: dialog did not open");return false;}Note("wage_open(employee="+Name(WageId)+"; stored="+e.HourlyWage+"; level="+Cap(w,WageBase,6)+"; wage="+Cap(w,WageBase,7)+"; text="+Dump(w,WageBase)+")");Step=2;At=now.AddSeconds(3);return false;}
     if(Step<4&&w==null)return Skip("wage: dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,WageBase,0x16))return Skip("wage: top wedge missing");Step=3;At=now.AddSeconds(2.5);return false;
      case 3:{string s=Cap(w,WageBase,7).Replace("§","").Trim();int v;WageWant=int.TryParse(s,out v)?v:-1;Note("wage_top(level="+Cap(w,WageBase,6)+"; wage="+Cap(w,WageBase,7)+"; marked="+Sel(w,WageBase,0x10)+"/"+Sel(w,WageBase,0x16)+"; face="+Vis(w,WageBase,0x26)+")");if(!Click(w,WageBase,1))return Skip("wage: accept disabled");Step=4;Deadline=now.AddSeconds(60);At=now.AddSeconds(1);return false;}
      case 4:if(w!=null){if(now>Deadline)return Skip("wage: dialog did not close");return false;}
       if(e.HourlyWage!=WageWant&&now<Deadline)return false;
       Note("wage_applied(stored="+e.HourlyWage+"; shown="+WageWant+")");if(e.HourlyWage!=WageWant)Issue("wage: accepted wage not applied");return Done();
     }
     return false;
    }
    // ---------------------------------------------------------------- uniform (employee social)
    public bool Uniform()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase w=Modal(UniBase,0x100);StaffData e=B.Employee(UniId);
     if(Step==0){if(e==null)return Skip("uniform: employee missing");if(!Idle(now))return false;sKeepModal=now.AddSeconds(240);if(!Order(UniId,EmployeeManagement.Command.Uniform,"ui_uniform"))return Skip("uniform: Dirección row missing");Sim s=Staff.Live(UniId);if(s!=null)F.AimAt(s,"ui_uniform");Step=1;Deadline=now.AddSeconds(90);At=now.AddSeconds(2);return false;}
     if(Step==1){if(w==null){if(now>Deadline)return Skip("uniform: dialog did not open");return false;}Note("uniform_open(employee="+Name(UniId)+"; text="+Dump(w,UniBase)+")");Step=2;At=now.AddSeconds(4);return false;}
     if(Step<5&&w==null)return Skip("uniform: dialog closed early at step "+Step);
     switch(Step){
      case 2:if(!Click(w,UniBase,0x42))Issue("uniform: Formal tab missing");Step=3;At=now.AddSeconds(3);return false;
      case 3:{int tiles=0;for(uint n=0;n<9;n++)if(Vis(w,UniBase,0x100+n))tiles++;Note("uniform_formal(tab="+Sel(w,UniBase,0x42)+"; tiles="+tiles+"; page="+Cap(w,UniBase,6)+")");if(tiles==0)return Skip("uniform: no garments in Formal");Click(w,UniBase,0x100);Step=4;At=now.AddSeconds(5);return false;}
      case 4:Note("uniform_chosen(tile="+Sel(w,UniBase,0x100)+"; name="+Cap(w,UniBase,7)+"; accept="+On(w,UniBase,1)+")");if(!Click(w,UniBase,1))return Skip("uniform: accept disabled");Step=5;Deadline=now.AddSeconds(90);At=now.AddSeconds(1);return false;
      case 5:if(w!=null){if(now>Deadline)return Skip("uniform: dialog did not close");return false;}
       if(!e.HasUniform&&now<Deadline)return false;
       Sim s=Staff.Live(UniId);Note("uniform_applied(hasUniform="+e.HasUniform+"; id="+e.BusinessUniformId+"; outfit="+(s==null?"?":s.CurrentOutfitCategory.ToString())+")");if(!e.HasUniform)Issue("uniform: accepted uniform not applied");if(s!=null)F.AimAt(s,"ui_uniform_worn");At=now.AddSeconds(6);Step=6;return false;
      case 6:return Done();
     }
     return false;
    }
    // ---------------------------------------------------------------- tracker after the changes
    public bool Final()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;WindowBase root=HudRoot();if(root==null||!root.Visible){if(now>Deadline)return Skip("final: tracker hidden");return false;}
     switch(Step){
      case 0:if(HudBool("sCollapsed")){if(now>Deadline)return Skip("final: tracker stays collapsed");MouseAsk(Get(root,HudBase,2),"final_expand");At=now.AddSeconds(8);return false;}
       if(!(HudBool("sExpanded")&&HudInt("sView")==2))Click(root,HudBase,11);Step=1;At=now.AddSeconds(2.5);return false;
      case 1:{List<ulong> rows=HudField("Rows")as List<ulong>;int i=rows==null?-1:rows.IndexOf(WageId);if(i>=0&&i<4)Click(root,HudBase,0x110+(uint)i);else Issue("final: wage employee not in the first staff page");Step=2;At=now.AddSeconds(2.5);return false;}
      case 2:Note("final_staff(text="+Dump(root,HudBase)+"; wageNames="+string.Join("/",BusinessPresentation.WageNames)+")");F.AimAt(Register,"ui_final");Step=3;At=now.AddSeconds(4);return false;
      case 3:return Done();
     }
     return false;
    }
    public void Report()
    {
     sKeepModal=DateTime.MinValue;UnhookTools();bool ok=!Failed&&Issues.Count==0;string text=string.Join("; ",Results.ToArray());
     Log("UI_BENCH_REPORT; ok="+ok+"; issues="+Issues.Count+"; "+string.Join(" | ",Issues.ToArray()));if(!Failed){R.Ok=ok;R.Detail+="ui: issues="+Issues.Count+" "+string.Join(" | ",Issues.ToArray())+"; ";}
     try{if(SaleTool.Active)SaleTool.Stop();}catch(ResetException){throw;}catch(Exception){}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     try{if(Community!=null&&Registry.Data.Businesses.Contains(Community))Market.Unregister(Community);}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_TEARDOWN_FAIL; community; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("UI_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   public void ManagerScenario(ScenarioResult r)
   {
    Boss b=new Boss(this,r);
    Add("manager_build",delegate{return b.Build();});
    Add("manager_staff",delegate{return b.Staffed();});
    Add("manager_run",delegate{return b.Run();});
    Do("manager_report",delegate{b.Report();});
   }
   // 0.38.2 manager parity (TS2 Employee Management Controller). A shop on the home lot with an
   // OFB workbench (no finished stock: Make urgent, 430) and a lemonade stand (280). Paula is the
   // manager with "encargarse del negocio" (the owner stays on the lot); Lucia and Diego are left
   // without a task. Each scan the manager gives at most ONE order: she walks to the worker and
   // plays the Assign Job social (OrderAccept); the change applies after it. Expected: first the
   // workbench to Diego (the one with the station assignment), on a later scan the stand.
   public sealed class Boss
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader;private Lot Home;private BusinessData B;private Staffing Staff;private GameObject Sign;
    private OFBWorkbench Bench;private LemonadeStand Stand;private int OwnedStart=-1;private bool Failed,Promoted,Shot,Shot2;
    private ulong Manager,Crafter,Spare;private double LastScan=-2;private int Scans,OrdersThisScan,MaxOrdersPerScan,Orders;
    private object LastOrder;private string LastOrderTarget="";private bool CraftOrdered,CraftApplied,Crafting,StandOrdered,StandOperated,SawScene;
    private readonly List<string> Results=new List<string>();private DateTime Deadline,NextLog,At;
    public Boss(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="manager="+why+"; ";Log("MANAGER_BENCH_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("MANAGER_BENCH_RESULT; "+s);}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private static string Act(Sim s){return s==null?"none":s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name;}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);F.RetireKitchen("manager");
     BusinessData old=Registry.At(Home);if(old!=null){Market.Unregister(old);Log("MANAGER_BENCH_RETIRED; kind="+old.Kind);}
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),c+fw*Math.Min(hf-1.5f,4f),fw,"sign");
     Bench=Place(new ResourceKey(0xD5014D35FD0C354AUL,0x319E4F1D,0),c-fw*2.5f-rt*2.5f,fw,"workbench")as OFBWorkbench;
     Stand=Place(new ResourceKey(0x882E3C34F0ADAB90UL,0x319E4F1D,0),c+fw*1.5f+rt*3f,fw,"stand")as LemonadeStand;
     if(Sign==null||Bench==null||Stand==null)return Fail("objects sign="+(Sign!=null)+"; bench="+(Bench!=null)+"; stand="+(Stand!=null));
     if(Leader.LotCurrent!=Home)Massage.Move(Leader,c-rt*1.5f);
     B=Market.Create(Leader,Home,BusinessKind.Retail,"Tienda del gerente");if(B==null)return Fail("Market.Create refused the home lot");
     Staff=new Staffing(F,B,Leader,Sign,Home,new StaffJob[]{StaffJob.Sales,StaffJob.Sales,StaffJob.Sales});if(!Staff.Hire(Home,c))return Fail(Staff.Why);
     for(int i=0;i<Staff.Hired.Count;i++){StaffData e=B.Employee(Staff.Hired[i]);if(e!=null){e.Job=StaffJob.Sales;e.Unassigned=false;}}
     Spare=Staff.Hired[0];Crafter=Staff.Hired[1];Manager=Staff.Hired[2];
     // The owner chose what Diego makes at this bench (WorkbenchAssignOrder stores it without a text dialog).
     WorkbenchRecipeData recipe=null;Sim diego=Staff.Live(Crafter);
     foreach(WorkbenchRecipeData x in WorkbenchCatalog.Recipes)if(x.Kind==Bench.Kind&&WorkbenchCatalog.Available(x)&&(diego==null||x.CanMake(WorkbenchService.Badge(diego,Bench)))){recipe=x;break;}
     if(recipe==null)return Fail("no recipe for "+Bench.Kind);
     Bench.AssignedEmployeeId=Crafter;Bench.AssignedRecipeId=recipe.Id;Bench.AssignedPreset=0;Bench.AssignedName="Juguete del banco";Bench.AssignedDescription="Hecho por orden del gerente";
     try{Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     Log("MANAGER_BENCH_SETUP; lot="+Home.LotId+"; bench="+Bench.Kind+"; recipe="+recipe.Product+"; cost="+recipe.Cost+"; manager="+Name(Manager)+"; crafter="+Name(Crafter)+"; spare="+Name(Spare)+"; funds="+Leader.Household.FamilyFunds);
     // Close-up of the stand and the workbench before the staff arrive (visual check).
     F.AimAt(Stand,"manager_stand_built");At=DateTime.UtcNow.AddSeconds(5);Deadline=DateTime.UtcNow.AddMinutes(9);return true;
    }
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fw,string what)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("MANAGER_BENCH_OBJECT_FAIL; "+what+"; "+ex.Message);}
     if(o==null)return null;F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("MANAGER_BENCH_PLACE_FAIL; "+what);return null;}
     o.SetForward(fw);o.AddToWorld();Log("MANAGER_BENCH_OBJECT; what="+what+"; type="+o.GetType().Name+"; position="+o.Position+"; onLot="+(o.LotCurrent==Home));return o;
    }
    // Call the staff from the sign and open (the Staffing helper), then promote and hand over.
    public bool Staffed()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;if(!Shot){Shot=true;F.AimAt(Bench,"manager_bench_built");At=now.AddSeconds(4);return false;}if(!Shot2){Shot2=true;F.AimAt(Sign,"manager_sign");}int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
     StaffData boss=B.Employee(Manager),spare=B.Employee(Spare),crafter=B.Employee(Crafter);if(boss==null||spare==null||crafter==null)return Fail("staff missing");
     if(!BusinessManagers.ForcePromote(B,boss))return Fail("promote refused");if(!BusinessManagers.SetMindStore(B,boss,true))return Fail("mind store refused");
     spare.Unassigned=true;crafter.Unassigned=true;Promoted=true;
     // The TS2 hourly conditions review (mood, liking, wage) is random and not under test here: a
     // well-paid staff never resigns in the middle of the run (0.38.2 bench run 20261206_142150).
     foreach(ulong id in Staff.Hired){StaffData e=B.Employee(id);SimDescription d=SimDescription.Find(id);if(e!=null&&d!=null)e.HourlyWage=Math.Max(e.HourlyWage,Market.FairWage(d)*2+1);}
     foreach(ulong id in Staff.Hired)Rested(Staff.Live(id));Rested(Leader);
     Note("handover(manager="+Name(Manager)+"; managers="+(BusinessManagers.HasAssignedManager(B)?1:0)+"; mindStore="+boss.ManagerMindStore+"; ownerHere="+(Leader.LotCurrent==Home)+"; unassigned="+Name(Spare)+","+Name(Crafter)+")");
     Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     Deadline=now.AddMinutes(11);return true;
    }
    public bool Run()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;Staff.Watch();
     StaffData boss=B.Employee(Manager),crafter=B.Employee(Crafter),spare=B.Employee(Spare);Sim m=Staff.Live(Manager),d=Staff.Live(Crafter),l=Staff.Live(Spare);
     if(boss==null||crafter==null||spare==null)return Fail("staff left");
     int h;if(B.LastManagerScan!=LastScan&&B.LastManagerScan>=0){
      if(Scans>0)Log("MANAGER_BENCH_SCAN_END; orders="+OrdersThisScan);
      LastScan=B.LastManagerScan;Scans++;OrdersThisScan=0;Log("MANAGER_BENCH_SCAN; n="+Scans+"; at="+Math.Round(Bootstrap.Now,1)+"; staff="+Staff.Text(out h));}
     EmployeeOrder order=m==null?null:m.CurrentInteraction as EmployeeOrder;
     if(order==null&&m!=null)foreach(InteractionInstance i in m.InteractionQueue.InteractionList)if(i is EmployeeOrder){order=(EmployeeOrder)i;break;}
     if(order!=null&&!ReferenceEquals(order,LastOrder)){LastOrder=order;Orders++;OrdersThisScan++;if(OrdersThisScan>MaxOrdersPerScan)MaxOrdersPerScan=OrdersThisScan;
      ulong target=order.Target==null?0:order.Target.SimDescription.SimDescriptionId;LastOrderTarget=Name(target);bool lemon=order.Stand!=null;
      Note("order(n="+Orders+"; scan="+Scans+"; to="+LastOrderTarget+"; task="+(lemon?"Lemonade":OrderJob(order).ToString())+"; label="+Label(order)+")");
      if(target==Crafter&&!lemon&&OrderJob(order)==StaffJob.Craft)CraftOrdered=true;if(lemon)StandOrdered=true;
      if(order.Target!=null)F.AimAt(order.Target,"manager_order_"+Orders);}
     if(m!=null&&m.CurrentInteraction is EmployeeOrder&&!SawScene){EmployeeOrder run=(EmployeeOrder)m.CurrentInteraction;if(run.Target!=null&&(run.Target.Position-m.Position).Length()<2.5f){SawScene=true;Note("scene(manager next to "+Name(run.Target.SimDescription.SimDescriptionId)+"; distance="+Math.Round((run.Target.Position-m.Position).Length(),2)+")");}}
     if(!CraftApplied&&!crafter.Unassigned&&crafter.Job==StaffJob.Craft){CraftApplied=true;Note("craft_applied(after_order="+CraftOrdered+"; scan="+Scans+")");if(Bench!=null)F.AimAt(Bench,"manager_craft");}
     if(!Crafting&&d!=null&&d.CurrentInteraction is WorkbenchInteraction){Crafting=true;Note("crafting("+Name(Crafter)+" at the "+Bench.Kind+" bench)");}
     Sim op=Stand==null?null:Stand.Operator;
     if(!StandOperated&&op!=null){StandOperated=true;Note("stand_operated(by="+op.FullName+"; ordered="+StandOrdered+"; scan="+Scans+")");F.AimAt(Stand,"manager_stand");}
     if(now>=NextLog){NextLog=now.AddSeconds(5);Log("MANAGER_BENCH_TICK; now="+Math.Round(Bootstrap.Now,1)+"; scans="+Scans+"; orders="+Orders+"; open="+B.Open+"; onDuty="+B.StaffOnDuty+"; manager="+Act(m)+"; crafter="+Act(d)+"("+(crafter.Unassigned?"unassigned":crafter.Job.ToString())+"); spare="+Act(l)+"("+(spare.Unassigned?"unassigned":spare.Job.ToString())+"); stand="+(op==null?"free":op.FullName));}
     if(MaxOrdersPerScan>1)return Fail("manager gave "+MaxOrdersPerScan+" orders in one scan");
     if(CraftApplied&&Crafting&&StandOperated){At=now.AddSeconds(6);Note("done(scans="+Scans+"; orders="+Orders+")");return true;}
     if(now>Deadline)return Fail("timeout(craftOrdered="+CraftOrdered+"; craftApplied="+CraftApplied+"; crafting="+Crafting+"; standOrdered="+StandOrdered+"; standOperated="+StandOperated+"; scans="+Scans+"; orders="+Orders+")");
     return false;
    }
    private static StaffJob OrderJob(EmployeeOrder o){return o.Order==null?StaffJob.Sales:o.Order.Job;}
    private static string Label(EmployeeOrder o){try{InteractionInstanceParameters p=o.GetInteractionParameters();return o.InteractionDefinition.GetInteractionName(ref p);}catch(Exception ex){return "error:"+ex.Message;}}
    public void Report()
    {
     Sims3.Gameplay.Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal,Sims3.Gameplay.Gameflow.SetGameSpeedContext.User);
     bool ok=!Failed&&Promoted&&CraftOrdered&&CraftApplied&&Crafting&&StandOperated&&MaxOrdersPerScan<=1;string text=string.Join("; ",Results.ToArray());
     Log("MANAGER_BENCH_REPORT; ok="+ok+"; maxOrdersPerScan="+MaxOrdersPerScan+"; "+text);if(!Failed){R.Ok=ok;R.Detail+="manager: "+text+"; ";}
     try{if(B!=null&&Registry.Data.Businesses.Contains(B)){Market.SetOpen(B,false);Market.DismissStaff(B);Market.Unregister(B);}}catch(ResetException){throw;}catch(Exception ex){Log("MANAGER_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("MANAGER_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   // ------------------------------------------------------------ 0.37 lemonade stand (TS2 EP9)
   public void LemonadeScenario(ScenarioResult r)
   {
    Lemonade m=new Lemonade(this,r);
    Add("lemonade_build",delegate{return m.Build();});
    Add("lemonade_run",delegate{return m.Tick();});
    Do("lemonade_report",delegate{m.Report();});
   }
   // Make & sell, buy and drink, clean, fresh lemonade from two TS3 lemons, the Mean-Spirited
   // autonomous smash (TS2 Immaturity) acknowledged by the operator, and Dispose of the crashed stand.
   public sealed class Lemonade
   {
    private readonly Fixture F;private readonly ScenarioResult R;private Sim Leader,Partner;private Lot Home;private LemonadeStand Stand;private LemonadeStandCrashed Crashed;private bool Away;private Lot StandLot;
    private readonly List<string> Results=new List<string>();private int OwnedStart=-1;private string State="make";private DateTime At,Deadline;private bool Failed,SawBuy;private long FundsBefore;private float HungerBefore;
    public Lemonade(Fixture f,ScenarioResult r){F=f;R=r;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="lemonade="+why+"; ";Log("LEMONADE_BENCH_FAIL; "+why);return true;}
    private void Note(string s){Results.Add(s);Log("LEMONADE_BENCH_RESULT; "+s);}
    private long Funds(){return Leader==null||Leader.Household==null?0:Leader.Household.FamilyFunds;}
    private void Go(string state,int seconds,int minutes){State=state;At=DateTime.UtcNow.AddSeconds(seconds);Deadline=DateTime.UtcNow.AddMinutes(minutes);}
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");Home=Leader.LotHome;if(Home==null)return Fail("no home lot");
     Partner=F.PartnerOf(Leader);if(Partner==null)return Fail("no partner Sim (active="+Leader.FullName+"; chef="+(F.Chef==null?"null":F.Chef.FullName+"/"+F.Chef.HasBeenDestroyed)+"; waiter="+(F.Waiter==null?"null":F.Waiter.FullName+"/"+F.Waiter.HasBeenDestroyed)+")");
     sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);Rested(Partner);F.RetireKitchen("lemonade");
     Vector3 c,fw,rt;float hf,hr;Service.Frame(Home,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
     Stand=Make(c-fw*2.5f,fw);if(Stand==null)return true;
     // TS2 Run TEST on a business lot: an adult of the owning family may not run the stand (only its
     // children, visitors or an assigned employee). The bench home is the family restaurant, so this is
     // checked here and the sale itself runs on the nearest community lot without a business.
     if(Registry.At(Home)!=null){bool adult=!Leader.SimDescription.Child;bool offered=((LemonadeOperate.Definition)LemonadeOperate.MakeSell).Available(Leader,Stand);
      Note("home_business_rule="+(adult&&!offered?"ok":"offered(adult="+adult+")"));
      Lot best=null;float bestD=float.MaxValue;Vector3 origin=Home.GetCenterPosition();
      foreach(object l0 in LotManager.AllLots){Lot l=l0 as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot||Registry.At(l)!=null)continue;float d=(l.GetCenterPosition()-origin).Length();if(d<bestD){bestD=d;best=l;}}
      if(best==null)return Fail("no community lot without business");
      F.Owned.Remove(Stand);Stand.Destroy();Service.Frame(best,out c,out fw,out rt,out hf,out hr);Cardinal(ref fw,ref rt);
      Stand=Make(c-fw*2.5f,fw);if(Stand==null)return true;Massage.Move(Leader,c+fw*0.5f);Massage.Move(Partner,c+fw*0.5f+rt*2f);Away=true;
      Log("LEMONADE_BENCH_COMMUNITY; lot="+best.LotId+"; standLot="+(Stand.LotCurrent==null?0:Stand.LotCurrent.LotId)+"; leaderLot="+(Leader.LotCurrent==null?0:Leader.LotCurrent.LotId));}
     else Note("home_business_rule=ok");
     Log("LEMONADE_BENCH_PLACED; id="+Stand.ObjectId+"; position="+Stand.Position+"; price="+Stand.Price);
     try{if(Leader.Household.FamilyFunds<5000)Leader.Household.ModifyFamilyFunds(5000);}catch(ResetException){throw;}catch(Exception){}
     StandLot=Stand.LotCurrent;F.AimAt(Stand,"lemonade");Go("make",4,6);return true;
    }
    private LemonadeStand Make(Vector3 at,Vector3 fw)
    {
     GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(new ResourceKey(0x882E3C34F0ADAB90UL,0x319E4F1D,0))as GameObject;}catch(ResetException){throw;}catch(Exception ex){Fail("stand create "+ex.Message);return null;}
     if(o==null){Fail("stand not created");return null;}F.Owned.Add(o);o.SetForward(fw);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Fail("stand not placed");return null;}
     o.SetForward(fw);o.AddToWorld();LemonadeStand st=o as LemonadeStand;if(st==null)Fail("stand type "+o.GetType().Name);return st;
    }
    private bool Click(Sim actor,GameObject target,Type type,string label,Predicate<InteractionDefinition> want){return F.ClickRow(actor,target,type,label,want);}
    private int Lemons(){return LemonadeService.Lemons(Leader).Count;}
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;if(now<At)return false;
     switch(State){
      case "make":
       FundsBefore=Funds();
       if(!Click(Leader,Stand,typeof(LemonadeOperate.Definition),"preparar_vender",delegate(InteractionDefinition d){return ((LemonadeOperate.Definition)d).Action==LemonadeOperate.Command.MakeSell;})){Note("make=not_offered");Go("done",0,1);return false;}
       Go("made",2,6);return false;
      case "made":
       if(LemonadeService.CupCount(Stand)>=LemonadeRules.Cups&&!Stand.Making&&Stand.Operator==Leader){Note("make=cups"+LemonadeService.CupCount(Stand)+"(supplies="+(FundsBefore-Funds())+")");Go("buy",3,6);return false;}
       if(now>Deadline){Note("make=timeout(cups="+LemonadeService.CupCount(Stand)+"; operator="+(Stand.Operator!=null)+"; making="+Stand.Making+")");Go("done",0,1);}return false;
      case "buy":
       HungerBefore=Partner.Motives.GetValue(CommodityKind.Hunger);Partner.Motives.SetValue(CommodityKind.Hunger,20f);HungerBefore=20f;
       if(!Click(Partner,Stand,typeof(LemonadeBuy.Definition),"comprar_limonada",null)){Note("buy=not_offered");Go("clean",2,6);return false;}
       SawBuy=false;Go("drink",2,6);return false;
      case "drink":
       if(Partner.CurrentInteraction is LemonadeBuy)SawBuy=true;
       if(SawBuy&&!(Partner.CurrentInteraction is LemonadeBuy)&&!Partner.InteractionQueue.HasInteractionOfType(LemonadeBuy.Singleton)){
        Note("buy=cupsLeft"+LemonadeService.CupCount(Stand)+"(hunger=+"+Math.Round(Partner.Motives.GetValue(CommodityKind.Hunger)-HungerBefore,1)+")");Go("clean",3,6);return false;}
       if(now>Deadline){Note("buy=timeout(saw="+SawBuy+"; cups="+LemonadeService.CupCount(Stand)+")");Go("clean",2,6);}return false;
      case "clean":
       if(!Click(Leader,Stand,typeof(LemonadeCommand.Definition),"recoger",delegate(InteractionDefinition d){return ((LemonadeCommand.Definition)d).Action==LemonadeCommand.Kind.CleanSeated;})){Note("clean=not_offered");Go("smash_gate",2,6);return false;}
       Go("cleaned",2,4);return false;
      case "cleaned":
       if(LemonadeService.CupCount(Stand)==0&&!Stand.CleanRequested){
        Note("clean=ok");
        try{Sims3.Gameplay.Objects.FoodObjects.IngredientData data;if(!Sims3.Gameplay.Objects.FoodObjects.IngredientData.NameToDataMap.TryGetValue("Lemon",out data)&&!Sims3.Gameplay.Objects.FoodObjects.IngredientData.NameToDataMap.TryGetValue("Lime",out data)){string keys="";foreach(string k in Sims3.Gameplay.Objects.FoodObjects.IngredientData.NameToDataMap.Keys)if(k.ToLower().IndexOf("lem")>=0)keys+=k+",";Note("fresh=no_lemon_data("+keys+")");Go("smash_gate",1,4);return false;}
         for(int i=0;i<2;i++){Ingredient lemon=Ingredient.Create(data);if(lemon==null||!Leader.Inventory.TryToAdd(lemon))Log("LEMONADE_BENCH_LEMON_FAIL; i="+i);}Log("LEMONADE_BENCH_CITRUS; ingredient="+data.Key);}catch(ResetException){throw;}catch(Exception ex){Note("fresh=lemon_error("+ex.Message+")");Go("smash_gate",1,4);return false;}
        Log("LEMONADE_BENCH_LEMONS; count="+Lemons());Go("fresh",2,6);return false;}
       if(now>Deadline){Note("clean=timeout(cups="+LemonadeService.CupCount(Stand)+")");Go("smash_gate",1,4);}return false;
      case "fresh":
       FundsBefore=Funds();
       if(!Click(Leader,Stand,typeof(LemonadeCommand.Definition),"mas_fresca",delegate(InteractionDefinition d){return ((LemonadeCommand.Definition)d).Action==LemonadeCommand.Kind.MakeMoreFresh;})){Note("fresh=not_offered(lemons="+Lemons()+")");Go("smash_gate",2,6);return false;}
       Go("freshmade",3,6);return false;
      case "freshmade":
       if(LemonadeService.CupCount(Stand)>=LemonadeRules.Cups&&!Stand.Making){Note("fresh=cups"+LemonadeService.CupCount(Stand)+"(lemonsLeft="+Lemons()+"; supplies="+(FundsBefore-Funds())+")");Go("smash_gate",3,4);return false;}
       if(now>Deadline){Note("fresh=timeout(cups="+LemonadeService.CupCount(Stand)+"; lemons="+Lemons()+")");Go("smash_gate",1,4);}return false;
      case "smash_gate":{
       LemonadeSmash.Definition d=(LemonadeSmash.Definition)LemonadeSmash.Singleton;
       bool before=d.Available(Partner,Stand,true),added=false;
       try{added=Partner.TraitManager.AddElement(TraitNames.MeanSpirited);}catch(ResetException){throw;}catch(Exception ex){Log("LEMONADE_BENCH_TRAIT_ERROR; "+ex.Message);}
       bool mean=LemonadeService.Mean(Partner),after=d.Available(Partner,Stand,true),operatorAuto=d.Available(Leader,Stand,true);
       Note("autonomy_gate=plain:"+before+",mean:"+after+",operator:"+operatorAuto+"(traitAdded="+added+"; mean="+mean+")");
       Vector3 to,fw;if(World.FindGoodLocation(Partner.ObjectId,new World.FindGoodLocationParams(Stand.Position+Stand.ForwardVector*2f),out to,out fw))Partner.SetPosition(to);
       Go("smash_push",2,4);return false;}
      case "smash_push":{
       MethodInfo m=typeof(LemonadeService).GetMethod("Smash",BindingFlags.Static|BindingFlags.NonPublic);bool queued=false;int tries=0;
       for(;tries<400&&!queued;tries++)queued=(bool)m.Invoke(null,new object[]{Stand});
       Note("autonomous_push="+queued+"(tries="+tries+")");if(!queued){Go("done",0,1);return false;}
       Go("smashed",2,4);return false;}
      case "smashed":
       if(Stand.HasBeenDestroyed){
        foreach(LemonadeStandCrashed x in (StandLot??Home).GetObjects<LemonadeStandCrashed>())Crashed=x;
        if(Crashed!=null)F.Owned.Add(Crashed);
        Note("smash=replaced(crashed="+(Crashed!=null)+"; visible="+(Crashed!=null&&Crashed.InWorld)+")");Go("dispose",4,4);return false;}
       if(now>Deadline){Note("smash=timeout(smasher="+(Stand.Smasher!=null)+"; current="+(Partner.CurrentInteraction==null?"none":Partner.CurrentInteraction.GetType().Name)+")");Go("done",0,1);}return false;
      case "dispose":
       if(Crashed==null){Go("done",0,1);return false;}
       if(!Click(Leader,Crashed,typeof(LemonadeDispose.Definition),"tirar",null)){Note("dispose=not_offered");Go("done",0,1);return false;}
       Go("disposed",2,3);return false;
      case "disposed":
       if(Crashed.HasBeenDestroyed){Note("dispose=ok");Go("done",0,1);return false;}
       if(now>Deadline){Note("dispose=timeout");Go("done",0,1);}return false;
     }
     return true;
    }
    public void Report()
    {
     string[] need={"home_business_rule=ok","make=cups8","buy=cupsLeft7","clean=ok","fresh=cups8(lemonsLeft=0","autonomy_gate=plain:False,mean:True,operator:False","autonomous_push=True","smash=replaced(crashed=True","dispose=ok"};
     bool ok=!Failed;string all=string.Join("; ",Results.ToArray());foreach(string n in need)if(all.IndexOf(n)<0){ok=false;Log("LEMONADE_BENCH_MISSING; "+n);}
     Log("LEMONADE_BENCH_REPORT; ok="+ok+"; "+all);if(!Failed){R.Ok=ok;R.Detail+="lemonade: "+all+"; ";}
     try{Partner.TraitManager.RemoveElement(TraitNames.MeanSpirited);}catch(ResetException){throw;}catch(Exception){}
     if(Away)try{Massage.Move(Leader,Home.GetCenterPosition());Massage.Move(Partner,Home.GetCenterPosition());}catch(ResetException){throw;}catch(Exception ex){Log("LEMONADE_BENCH_RETURN_FAIL; "+ex.Message);}
     try{for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject g=F.Owned[i];F.Owned.RemoveAt(i);if(g!=null&&!g.HasBeenDestroyed)g.Destroy();}}catch(ResetException){throw;}catch(Exception ex){Log("LEMONADE_BENCH_TEARDOWN_FAIL; "+ex.Message);}
     sRestaurant=false;
    }
   }
   private void Business(ScenarioResult r,string mode)
   {
    Shop s=new Shop(this,r,mode);
    Add(mode+"_build",delegate{return s.Build();});
    Add(mode+"_staff",delegate{return s.WaitStaff();});
    Add(mode+"_service",delegate{return s.Tick();});
    Do(mode+"_report",delegate{s.Report();});
   }
   public sealed class Service
   {
    private readonly Fixture F;private readonly ScenarioResult R;
    private Lot Lot;private BusinessData Business;private RestaurantHostStand Podium;
    private readonly List<RestaurantStove> Stoves=new List<RestaurantStove>();private readonly List<GameObject> Tables=new List<GameObject>();
    private Vector3 C,Fw,Rt;private float HF,HR;
    private Sim Leader,Kid;private bool Failed;
    private readonly List<SimDescription> Customers=new List<SimDescription>();private readonly List<int> AdmitAfter=new List<int>();private readonly List<DateTime> AdmittedAt=new List<DateTime>();
    private readonly List<RestaurantParty> Parties=new List<RestaurantParty>();private readonly Dictionary<long,string> Sig=new Dictionary<long,string>();
    // TS2 7FDFFE55:2004/2008: host order and the finite queue wait (sim minutes).
    private readonly Dictionary<long,double> Received=new Dictionary<long,double>(),Expired=new Dictionary<long,double>();
    private readonly Dictionary<ulong,double> LeftAt=new Dictionary<ulong,double>();private readonly List<ulong> Lingered=new List<ulong>();private readonly List<ulong> Declined=new List<ulong>();private int Readmits;
    private DateTime Start,Deadline,StaffDeadline,NextStaffLog,ShotUntil,NextCamera,DoneAt=DateTime.MinValue,PlayerAt,PlayerDeadline;
    private string Player="seat",PlayerWhy="";private RestaurantParty P;private bool CancelTested;
    private string ShotKey="";private Sim Follow;private readonly Dictionary<string,DateTime> Shown=new Dictionary<string,DateTime>();
    public Service(Fixture f,ScenarioResult r){F=f;R=r;}
    public Service(Fixture f,ScenarioResult r,bool hired){F=f;R=r;Hired=hired;}
    private readonly bool Hired;private Staffing Crew;private GameObject Sign;private long RevenueBefore;private int OwnedStart=-1;
    // 0.40.9: hired mode has a cleaner too. A broken and dirty sink, an orphan empty plate and a puddle must be
    // dealt with while the parties eat, never touching what a live party uses nor standing idle at a sink.
    private Upkeeping Chore;private ulong CaneId;private readonly List<ulong> CaneIds=new List<ulong>();private DateTime ClearedAt=DateTime.MinValue;
    // Pedestal sinks are refused by FindGoodLocation outdoors: place them directly on free floor beside the tables.
    private GameObject Basin(float u,float v,string what)
    {
     GameObject o=Make(new string[]{"SinkPedestalModerate","SinkPedestalTraditional"});if(o==null)return null;F.Owned.Add(o);
     Vector3 at=At(u,v);at.y=World.GetTerrainHeight(at.x,at.z);o.SetForward(Fw);o.SetPosition(at);o.AddToWorld();Log("SERVICE_OBJECT; what="+what+"; direct=true; id="+o.ObjectId+"; position="+o.Position+"; inWorld="+o.InWorld);return o;
    }
    private void GiveCane(Sim s)
    {
     if(s.Inventory==null||s.Inventory.ContainsType(typeof(Sims3.Gameplay.Objects.Cane),1))return;
     Sims3.Gameplay.Objects.Cane cane=GlobalFunctions.CreateObjectOutOfWorld("canePlain",ProductVersion.EP4)as Sims3.Gameplay.Objects.Cane;
     bool added=cane!=null&&s.Inventory.TryToAdd(cane);if(added){cane.UsingCane=true;s.InteractionQueue.Add(Sims3.Gameplay.Objects.Cane.StartUsingCane.Singleton.CreateInstance(cane,s,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
     Log("SERVICE_CANE; sim="+s.FullName+"; created="+(cane!=null)+"; added="+added);
    }
    // The user's hang-up (25/12/2026): an elder standing at the podium with the cane still out. The game often puts it
    // away by itself, so take it out again while the party waits for the host.
    private int CaneOut=CaneOnly?0:99; /* forcing the posture can reset the Sim and kill the bench task (20261226_004912) */ private DateTime NextCane=DateTime.MinValue;
    private void HoldCane(DateTime now)
    {
     if(CaneOut>=12||now<NextCane)return;NextCane=now.AddSeconds(1);foreach(ulong id in CaneIds)HoldCane(id);
    }
    private void HoldCane(ulong id)
    {
     RestaurantParty p;RestaurantDiner d=DinerOf(id,out p);Sim s=d==null?null:d.Sim;
     if(s==null||s.HasBeenDestroyed||p.Stage!=RestaurantStage.WaitingHost&&p.Stage!=RestaurantStage.Reception||d.MenuDecision!=0||s.LotCurrent!=Lot||s.Posture!=s.Standing||s.IsHoldingAnything())return;
     InteractionInstance a=s.CurrentInteraction;if(a!=null)return;
     List<Sims3.Gameplay.Objects.Cane> canes=s.Inventory.FindAll<Sims3.Gameplay.Objects.Cane>(false);if(canes.Count==0)return;
     try{StateMachineClient smc=StateMachineClient.Acquire(s,"ElderCane");s.Posture=new Sims3.Gameplay.Objects.Cane.HoldingCanePosture(s,canes[0],smc);s.Posture.CurrentStateMachine.RequestState("x","Pull Out Cane");CaneOut++;
      Log("SERVICE_CANE; forced="+CaneOut+"; stage="+p.Stage+"; action="+(a==null?"none":a.GetType().Name)+"; "+Pose(s));}
     catch(ResetException){throw;}catch(Exception ex){CaneOut=99;Log("SERVICE_CANE; force_failed="+ex.Message);}
    }
    // Guests keep arriving: only the parties present when the bench guests finished have to end.
    private List<RestaurantParty> Closing;
    private bool PartiesOver(){if(Closing==null)Closing=new List<RestaurantParty>(Parties);foreach(RestaurantParty p in Closing)if(!p.ReservationReleased)return false;return true;}
    // true = short run: ends once an elder has opened the menu after the cane was taken out.
    private const bool CaneOnly=false;private DateTime CaneDone=DateTime.MinValue;
    private bool CaneSeen(DateTime now)
    {
     if(CaneOut==0)return false;bool read=false;foreach(ulong id in CaneIds){RestaurantParty p;RestaurantDiner d=DinerOf(id,out p);if(d!=null&&d.MenuDecision!=0)read=true;}
     if(!read)return false;if(CaneDone==DateTime.MinValue){CaneDone=now;Log("SERVICE_CANE; menu_read_after_forced="+CaneOut);}return now>CaneDone.AddSeconds(12);
    }
    // true = short run (0.40.9): the whole staff is worn out while a guest eats. They must really leave, the guest
    // must not wait for a waiter who is gone, and the waiter called back must clear the plate left on the table.
    private const bool TiredOnly=false;private int TiredStep;private double TiredHome=-1,TiredGone=-1,TiredReleased=-1,TiredCalled=-1,TiredCleared=-1;private RestaurantParty TiredParty;private GameObject TiredPlate;private DateTime TiredNext=DateTime.MinValue;
    private static readonly Sims3.Gameplay.Autonomy.CommodityKind[] TiredKinds={Sims3.Gameplay.Autonomy.CommodityKind.Hunger,Sims3.Gameplay.Autonomy.CommodityKind.Fun,Sims3.Gameplay.Autonomy.CommodityKind.Social,Sims3.Gameplay.Autonomy.CommodityKind.Hygiene};
    private static void Motives(Sim s,float value){if(s!=null&&s.Motives!=null)foreach(Sims3.Gameplay.Autonomy.CommodityKind k in TiredKinds)s.Motives.SetValue(k,value);}
    private bool Tired(DateTime now)
    {
     if(now<TiredNext)return false;TiredNext=now.AddSeconds(1);
     if(TiredStep==0){foreach(RestaurantParty p in Parties)if(!p.PlayerParty&&!p.ReservationReleased&&p.Stage==RestaurantStage.Eating&&p.Diners.Count>0&&p.Diners[0].Plate!=null){TiredParty=p;TiredPlate=p.Diners[0].Plate;TiredStep=1;Log("TIRED_BEGIN; party="+p.Id+"; at="+Bootstrap.Now);break;}return false;}
     if(TiredStep==1){
      bool home=true,gone=true;foreach(ulong id in Crew.Hired){StaffData e=Business.Employee(id);SimDescription d=SimDescription.Find(id);Sim s=d==null?null:d.CreatedSim;if(e==null)continue;bool here=s!=null&&!s.HasBeenDestroyed&&s.LotCurrent==Lot;if(!here)continue;gone=false;if(!e.SentHome){home=false;Motives(s,-85f);if(TiredReleased>=0){Log("TIRED_SENT; sim="+s.FullName+"; mood="+s.MoodManager.MoodValue+"; at="+Bootstrap.Now);Market.SendEmployeeHome(Business,e);}}}
      if(home&&TiredHome<0){foreach(ulong id in Crew.Hired){StaffData e=Business.Employee(id);Log("TIRED_STAFF; sim="+id+"; sentHome="+e.SentHome+"; onBreak="+e.OnBreak);}TiredHome=Bootstrap.Now;Log("TIRED_ALL_SENT_HOME; at="+TiredHome);}
      if(gone&&TiredGone<0&&TiredHome>=0){TiredGone=Bootstrap.Now;Log("TIRED_ALL_GONE; at="+TiredGone+"; minutes="+(TiredGone-TiredHome));}
      if(TiredParty.ReservationReleased&&TiredReleased<0){TiredReleased=Bootstrap.Now;Log("TIRED_GUEST_RELEASED; at="+TiredReleased+"; paidMinutes="+(TiredReleased-TiredParty.StageStarted)+"; plate="+PlateOnTable());}
      if(TiredGone<0||TiredReleased<0)return false;
      ulong w=Crew.Hired[2];StaffData waiter=Business.Employee(w);SimDescription wd=SimDescription.Find(w);if(wd!=null&&wd.CreatedSim!=null){Motives(wd.CreatedSim,95f);wd.CreatedSim.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy,95f);wd.CreatedSim.Motives.SetValue(Sims3.Gameplay.Autonomy.CommodityKind.Bladder,95f);}
      waiter.RestRecorded=false;waiter.OnBreak=false;waiter.AutomaticNeedBreak=false;TiredCalled=Bootstrap.Now;Log("TIRED_CALLED; called="+Market.CallStaff(Business)+"; plate="+PlateOnTable()+"; at="+TiredCalled);TiredStep=2;return false;}
     if(TiredStep==2){if(PlateOnTable()||TiredPlate!=null&&!TiredPlate.HasBeenDestroyed&&TiredPlate.Parent is Sim)return false;TiredCleared=Bootstrap.Now;TiredStep=3;TiredNext=now.AddSeconds(12);Log("TIRED_CLEARED; minutes="+(TiredCleared-TiredCalled));return false;}
     return true;
    }
    // true = short run (0.40.9): the cook is reset while guests eat, with the same calls NRaas makes for a starving Sim
    // (every situation of the Sim exits, then home). The business must go on, and a guest who has to go in the middle
    // of the meal must not leave the table blocked.
    private const bool ResetOnly=false;private int ResetStep,ResetParties,ResetGuests;private bool ResetKept;private double ResetAt=-1,ResetLeft=-1,ResetCleared=-1,ResetBack=-1,ResetFed=-1;private List<RestaurantParty> ResetLive;private BusinessSession ResetOld;private DateTime ResetNext=DateTime.MinValue;
    private bool CookReset(DateTime now)
    {
     if(now<ResetNext)return false;ResetNext=now.AddSeconds(1);BusinessSession session=Market.Session(Business,false);Sim cook=Crew.Live(Crew.Hired[1]);
     if(ResetStep==0){
      if(session==null||cook==null||cook.LotCurrent!=Lot||!cook.Autonomy.SituationComponent.Situations.Contains(session)||session.DiningParties.Count<2)return false;
      foreach(RestaurantParty p in session.DiningParties)if(!p.PlayerParty&&p.Stage==RestaurantStage.Eating&&p.Diners.Count>0&&p.Diners[0].Served&&!p.Diners[0].Eaten&&p.Diners[0].Plate!=null){TiredParty=p;TiredPlate=p.Diners[0].Plate;break;}
      if(TiredParty==null)return false;ResetOld=session;ResetLive=new List<RestaurantParty>(session.DiningParties);ResetParties=ResetLive.Count;ResetGuests=session.Customers.Count;ResetAt=Bootstrap.Now;
      Log("RESET_BEGIN; parties="+ResetParties+"; guests="+ResetGuests+"; cook="+(cook.CurrentInteraction==null?"idle":cook.CurrentInteraction.GetType().Name)+"; at="+ResetAt);
      foreach(Sims3.Gameplay.Autonomy.Situation s in new List<Sims3.Gameplay.Autonomy.Situation>(cook.Autonomy.SituationComponent.Situations))s.Exit();
      Lot own=cook.LotHome;Vector3 pos,fw;if(own!=null&&GlobalFunctions.FindGoodLocation(cook,new World.FindGoodLocationParams(own.GetCenterPosition()),out pos,out fw))cook.SetPosition(pos);cook.SetObjectToReset();ResetStep=1;ResetNext=now.AddSeconds(3);return false;}
     if(ResetStep==1){
      int live=0,roles=0;foreach(RestaurantParty p in ResetLive)if(!p.ReservationReleased&&session!=null&&session.DiningParties.Contains(p))live++;
      if(session!=null)foreach(VisitData v in session.Customers)if(v.Sim!=null&&v.Sim.Autonomy.SituationComponent.Situations.Contains(session))roles++;
      ResetKept=session!=null&&session!=ResetOld&&live==ResetParties;Log("RESET_CHECK; newSession="+(session!=null&&session!=ResetOld)+"; partiesLive="+live+"/"+ResetParties+"; guests="+(session==null?0:session.Customers.Count)+"/"+ResetGuests+"; roles="+roles+"; at="+Bootstrap.Now);
      if(!ResetKept)return true;Sims3.Gameplay.Objects.CookingObjects.ServingContainer food=TiredPlate as Sims3.Gameplay.Objects.CookingObjects.ServingContainer;
      Log("RESET_GUEST_GOES; hasFood="+(food!=null&&food.HasFood)+"; onTable="+PlateOnTable());ResetLeft=Bootstrap.Now;RestaurantFlow.Release(session,TiredParty,true);ResetStep=2;return false;}
     if(ResetCleared<0&&!PlateOnTable()&&(TiredPlate==null||TiredPlate.HasBeenDestroyed||!(TiredPlate.Parent is Sim))){ResetCleared=Bootstrap.Now;Log("RESET_PLATE_CLEARED; minutes="+(ResetCleared-ResetLeft));}
     if(ResetBack<0&&cook!=null&&cook.LotCurrent==Lot&&session!=null&&cook.Autonomy.SituationComponent.Situations.Contains(session)){ResetBack=Bootstrap.Now;Log("RESET_COOK_BACK; minutes="+(ResetBack-ResetAt));}
     if(ResetFed<0)foreach(RestaurantParty p in ResetLive)if(p!=TiredParty&&p.Receipt.Completed&&p.Diners.Count>0&&p.Diners[0].Eaten){ResetFed=Bootstrap.Now;Log("RESET_OTHER_PARTY_FED; party="+p.Id+"; minutes="+(ResetFed-ResetAt));break;}
     if(ResetCleared<0||ResetBack<0||ResetFed<0)return false;if(ResetStep==2){ResetStep=3;ResetNext=now.AddSeconds(12);return false;}return true;
    }
    private bool PlateOnTable(){return TiredPlate!=null&&!TiredPlate.HasBeenDestroyed&&TiredPlate.Parent is IEatingSurface;}
    private sealed class Upkeeping
    {
     private readonly Service S;private GameObject Sink,Plate;private bool Mopped=true;private int Violations;private bool Repaired,Cleaned,Washed;private double IdleSince=-1,MaxIdle;private string Seen="";
     public Upkeeping(Service s){S=s;}
     public GameObject Fixture{get{return Sink;}}
     public bool Done{get{return Repaired&&Cleaned&&Washed&&Mopped;}}
     public bool Busy(Sim s){return s.CurrentInteraction!=null&&Seen.Length>0;}
     public void Place(float side,float front,float back)
     {
      if(S.HR>side+4.5f)Sink=S.Basin(side+3.5f,0f,"upkeep_sink");
      if(Sink==null)foreach(Vector3 at in new Vector3[]{S.At(side,front-1f),S.At(-side,front-1f),S.At(side,-back),S.At(-side,-back),S.At(side+1.5f,0f)}){
       GameObject o=Make(new string[]{"SinkPedestalTraditional","SinkPedestalModerate"});if(o==null)break;Sink=S.Put(o,at,S.Fw,"upkeep_sink");if(Sink!=null)break;if(!o.HasBeenDestroyed){S.F.Owned.Remove(o);o.Destroy();}}
     }
     public void Begin()
     {
      if(Sink!=null){Sink.Repairable.BreakObject();Sink.Cleanable.ForceDirty();}
      List<RestaurantMenuEntry> menu=RestaurantMenu.Included(S.Business);ServingContainerSingle dish=menu.Count==0?null:menu[0].Recipe.CreateFinishedFood(Recipe.MealQuantity.Single,Sims3.Gameplay.Objects.Quality.Neutral)as ServingContainerSingle;
      if(dish!=null){FieldInfo units=typeof(ServingContainerSingle).GetField("FoodUnitsLeft",BindingFlags.Instance|BindingFlags.NonPublic);if(units!=null)units.SetValue(dish,0);Plate=S.Put(dish,S.At(0f,2.6f),S.Fw,"upkeep_plate");}
      // Only built floor can be mopped: the nearest floor tile of the lot to the dining area.
      Vector3 wet=Vector3.Invalid;float near=float.MaxValue;for(float u=-S.HR;u<=S.HR;u+=1f)for(float v=-S.HF;v<=S.HF;v+=1f){Vector3 q=S.At(u,v);if(World.GetTerrainType(q)!=TerrainType.LotFloor)continue;float d=(q-S.C).Length();if(d<near){near=d;wet=q;}}
      Log("UPKEEP_BENCH_FLOOR; found="+(near<float.MaxValue)+"; position="+wet);if(near<float.MaxValue)Sims3.Gameplay.Controllers.PuddleManager.AddPuddle(wet);Mopped=Puddles()==0;
      Log("UPKEEP_BENCH; puddles="+Puddles()+"; sink="+(Sink!=null)+"; broken="+(Sink!=null&&Upkeep.IsBroken(Sink))+"; plate="+(Plate!=null)+"; empty="+(dish!=null&&dish.IsEmpty)+"; at="+Bootstrap.Now);
     }
     private int Puddles(){int n=0;foreach(LotLocation tile in World.GetPuddles(S.Lot.LotId,LotLocation.Invalid))n++;return n;}
     public void Watch()
     {
      if(!Repaired&&Sink!=null&&!Upkeep.IsBroken(Sink)){Repaired=true;Log("UPKEEP_BENCH_REPAIRED; at="+Bootstrap.Now);}
      if(!Cleaned&&Repaired&&!Lot.DoesObjectNeedCleaning(Sink)){Cleaned=true;Log("UPKEEP_BENCH_CLEANED; at="+Bootstrap.Now);}
      if(!Mopped&&Puddles()==0){Mopped=true;Log("UPKEEP_BENCH_MOPPED; at="+Bootstrap.Now);}
      if(!Washed&&Plate!=null&&(Plate.HasBeenDestroyed||!Plate.InWorld&&!(Plate.Parent is Sim))){Washed=true;Log("UPKEEP_BENCH_WASHED; at="+Bootstrap.Now);}
      Sim c=S.Crew.Live(S.Crew.Hired[3]);if(c==null)return;BusinessSession session=Market.Session(S.Business,false);
      InteractionInstance now=c.CurrentInteraction;GameObject target=now==null?null:now.Target as GameObject,held=c.GetObjectInRightHand()as GameObject;string seen="";
      if(now!=null&&!(target is Sim)){seen=now.GetType().Name+":"+(target==null?"none":target.GetType().Name);
       foreach(GameObject o in new GameObject[]{target is ServingContainer||target!=null&&target.IsRepairable?target:null,held})if(o!=null&&Upkeep.RestaurantUses(session,S.Business,o)){Violations++;Log("UPKEEP_BENCH_VIOLATION; action="+seen+"; object="+o.GetType().Name+"; at="+Bootstrap.Now);}}
      if(seen!=Seen){Seen=seen;if(seen.Length>0)Log("UPKEEP_BENCH_ACTION; "+seen+"; at="+Bootstrap.Now);}
      bool blocking=false;if(now==null)foreach(GameObject o in S.Lot.GetObjects<GameObject>())if((o is Sims3.Gameplay.Objects.Plumbing.Sink||o is RestaurantStove||o is RestaurantHostStand)&&(o.Position-c.Position).Length()<1.2f)blocking=true;
      if(!blocking)IdleSince=-1;else{if(IdleSince<0)IdleSince=Bootstrap.Now;MaxIdle=Math.Max(MaxIdle,Bootstrap.Now-IdleSince);}
     }
     public string Report(out bool ok)
     {
      RestaurantParty p;RestaurantDiner cane=S.DinerOf(S.CaneId,out p);ok=Done&&Violations==0&&MaxIdle<15;
      return "upkeep: repaired="+Repaired+"; cleaned="+Cleaned+"; washed="+Washed+"; mopped="+Mopped+"; violations="+Violations+"; maxIdleAtFixture="+MaxIdle.ToString("0")+"; caneForced="+S.CaneOut+"; caneMenu="+(cane==null?-1:cane.MenuDecision)+"; caneDinerEaten="+(cane!=null&&cane.Eaten)+"; ";
     }
    }
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="restaurant="+why+"; ";Log("SERVICE_FAIL; "+why);return true;}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private Vector3 At(float u,float v){return C+Rt*u+Fw*v;}
    internal static void Frame(Lot l,out Vector3 c,out Vector3 f,out Vector3 r,out float hf,out float hr)
    {
     c=l.GetCenterPosition();Vector3 e=l.EntryPoint()-c;e.y=0;
     if(e.Length()<0.5f){Vector3 a=l.Corners[1]-l.Corners[0];a.y=0;e=new Vector3(-a.z,0,a.x);}
     e.Normalize();f=e;r=new Vector3(-f.z,0,f.x);hf=0;hr=0;
     for(int i=0;i<4;i++){Vector3 d=l.Corners[i]-c;float a=Math.Abs(d.x*f.x+d.z*f.z),b=Math.Abs(d.x*r.x+d.z*r.z);if(a>hf)hf=a;if(b>hr)hr=b;}
    }
    private GameObject Put(GameObject o,Vector3 at,Vector3 fwd,string what)
    {
     if(o==null){Log("SERVICE_OBJECT_FAIL; what="+what);return null;}F.Owned.Add(o);o.SetForward(fwd);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("SERVICE_PLACE_FAIL; what="+what);return null;}
     o.SetForward(fwd);o.AddToWorld();
     Log("SERVICE_OBJECT; what="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; position="+o.Position+"; forward="+o.ForwardVector+"; onLot="+(o.LotCurrent==Lot));return o;
    }
    private GameObject Place(ResourceKey key,Vector3 at,Vector3 fwd,string what)
    {GameObject o=null;try{o=GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_OBJECT_FAIL; what="+what+"; "+ex.Message);}return Put(o,at,fwd,what);}
    private static readonly string[] ChairNames={"ChairDiningModern","ChairDiningModerate","ChairDiningMission","ChairDiningClub","ChairDiningCountryCushion"};
    private GameObject Table(Vector3 at)
    {
     GameObject t=Put(Make(new string[]{"TableDiningClub","TableDiningCountryRound","TableDiningModern","TableDiningCheap"}),at,Rt,"table");if(t==null)return null;
     IEatingSurface s=t as IEatingSurface;int n=0,empty=0;
     // 0.40.8: chairs go to the last places, so the first ones stay without a chair (the user's two-chair tables).
     if(s!=null&&s.FoodSlotPairs!=null)foreach(SlotPair pair in s.FoodSlotPairs){
      if(pair==null||n>=2)continue;if(empty<s.FoodSlotPairs.Length-2){empty++;continue;}GameObject c=Make(ChairNames);if(c==null)break;F.Owned.Add(c);c.AddToWorld();
      try{if(t.GetContainedObject(pair.ChairSlot)==null&&c.ParentToSlot(t,pair.ChairSlot)&&c.Parent==t)n++;}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_CHAIR_FAIL; "+ex.Message);}
     }
     Log("SERVICE_TABLE; id="+t.ObjectId+"; chairs="+n+"; emptyFirst="+empty);return n>0?t:null;
    }
    private bool Spot(Vector3 want,out Vector3 pos)
    {Vector3 fw;World.FindGoodLocationParams p=new World.FindGoodLocationParams(want);if(Leader!=null&&GlobalFunctions.FindGoodLocation(Leader,p,out pos,out fw))return true;pos=want;return false;}
    private void Teleport(Sim s,Vector3 want)
    {if(s==null||s.HasBeenDestroyed)return;try{s.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}Vector3 pos;Spot(want,out pos);s.SetPosition(pos);s.SetForward(-Fw);Log("SERVICE_TELEPORT; sim="+s.FullName+"; position="+pos+"; onLot="+(s.LotCurrent==Lot));}
    public bool Build()
    {
     // TS3 GroupingSituation.CanStartGroupingSituation rejects ChildOrBelow: the
     // player's companion (OrderFor) must be a teen+ member of the active household.
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");sRestaurant=true;
     // 25/12/2026: Destroy is deferred and Sims take up floor: clear the home lot first, furnish it five seconds later.
     if(Hired&&Leader.LotHome!=null){
      if(ClearedAt==DateTime.MinValue){ClearedAt=DateTime.UtcNow;F.RetireKitchen("hired_restaurant");Lot hl=Leader.LotHome;Frame(hl,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
       // The test world's home lot has garden tables and chairs where the kitchen goes (disposable copy, never saved).
       int gone=0;foreach(GameObject o in new List<GameObject>(hl.GetObjects<GameObject>()))if(o!=null&&!o.HasBeenDestroyed&&o.InWorld&&!F.Owned.Contains(o)&&(o is Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair||(o is IEatingSurface||o is Sims3.Gameplay.Interfaces.ISittable)&&(o.Position-C).Length()<12f)){try{o.Destroy();gone++;}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_CLEAR_FAIL; "+ex.Message);}}
       Log("SERVICE_LOT_CLEARED; objects="+gone);
       int n=0;foreach(Sim s in new List<Sim>(hl.GetSims()))Teleport(s,At(-6f+1.5f*n++,HF-1.5f));return false;}
      if(DateTime.UtcNow<ClearedAt.AddSeconds(5))return false;}
     Kid=F.Waiter!=null&&F.Waiter!=Leader&&!F.Waiter.HasBeenDestroyed&&F.Waiter.SimDescription.TeenOrAbove&&F.Waiter.Household==Leader.Household?F.Waiter:null;
     Log("SERVICE_COMPANION; sim="+(Kid==null?"none":Kid.FullName));
     Lot home=Leader.LotHome;Vector3 origin=home!=null?home.GetCenterPosition():Leader.Position;Lot best=null;float bestScore=float.MaxValue;
     foreach(object o in LotManager.AllLots){
      Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot)continue;
      Vector3 c,f,r;float hf,hr;Frame(l,out c,out f,out r,out hf,out hr);float d=(c-origin).Length();bool free=ClothingCommunity.Unowned(l)&&Registry.At(l)==null;
      Log("SERVICE_LOT_CANDIDATE; lot="+l.LotId+"; name="+l.Name+"; halfDepth="+hf+"; halfWidth="+hr+"; distance="+d+"; free="+free);
      if(!free)continue;float score=d+(hf>=8f&&hr>=8f?0:10000);if(score<bestScore){bestScore=score;best=l;}
     }
     // Hired mode: the owner's home lot becomes the restaurant (no player party: the player owns it).
     if(Hired){best=home;if(home==null)return Fail("home lot unavailable");OwnedStart=F.Owned.Count;Kid=null;Player="done";PlayerWhy="owner";
      BusinessData old=Registry.At(home);if(old!=null){Market.Unregister(old);Log("SERVICE_HOME_BUSINESS_RETIRED; kind="+old.Kind);}
      F.RetireKitchen("hired_restaurant");}
     if(best==null)return Fail("no unowned community lot");
     Lot=best;Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
     Log("SERVICE_LOT; lot="+Lot.LotId+"; name="+Lot.Name+"; center="+C+"; front="+Fw+"; halfDepth="+HF+"; halfWidth="+HR+"; hour="+SimClock.Hours24);
     float back=Math.Min(HF-2.5f,4.5f),front=Math.Min(HF-2.5f,5f),side=Math.Min(HR-2f,4f);
     Podium=Place(new ResourceKey(0x508CDBFFD6146595,0x319E4F1D,0),At(0,front),Fw,"podium")as RestaurantHostStand;
     foreach(float u in new float[]{-2f,2f}){RestaurantStove s=Place(new ResourceKey(0x47C8C3595105F71E,0x319E4F1D,0),At(u,-back),Fw,"stove")as RestaurantStove;if(s!=null)Stoves.Add(s);}
     foreach(float v in new float[]{1.6f,-1.2f})foreach(float u in new float[]{-side,side}){GameObject t=Table(At(u,v));if(t!=null)Tables.Add(t);}
     // The waiter's native table cleanup needs a usable sink or dishwasher on the lot (0.12.8).
     GameObject sink=Hired&&HR>side+4.5f?Basin(-side-3.5f,0f,"sink"):null;
     if(sink==null)foreach(string n in new string[]{"SinkPedestalModerate","SinkPedestalTraditional","DishwasherCheap","DishwasherExpensive"})foreach(Vector3 at in /* 23/12/2026: positions that never touch a stove routing slot come first */new Vector3[]{At(-side,0f),At(side,0f),At(-side,front-1f),At(side,front-1f),At(0f,-back+1.5f),At(-side,-back),At(side,-back)}){
      if(sink!=null)break;GameObject o=Make(new string[]{n});if(o==null)break;sink=Put(o,at,Fw,"sink:"+n);if(sink==null&&!o.HasBeenDestroyed){F.Owned.Remove(o);o.Destroy();}}
     if(sink==null)return Fail("objects sink=false");
     if(Podium==null||Stoves.Count==0||Tables.Count==0)return Fail("objects podium="+(Podium!=null)+"; stoves="+Stoves.Count+"; tables="+Tables.Count);
     if(Hired){
      Sign=Place(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),At(-side,front),Fw,"sign");if(Sign==null)return Fail("objects sign=false");
      Business=Market.Create(Leader,Lot,BusinessKind.Restaurant,"Restaurante del banco");if(Business==null)return Fail("Market.Create refused the home lot");
      RevenueBefore=Business.Revenue;Log("SERVICE_OWNED_CREATED; lot="+Lot.LotId+"; home="+Market.IsHomeBusiness(Business));
      Crew=new Staffing(F,Business,Leader,Sign,Lot,new StaffJob[]{StaffJob.Host,StaffJob.Chef,StaffJob.Waiter,StaffJob.Clean});if(!Crew.Hire(home,C))return Fail(Crew.Why);
      Chore=new Upkeeping(this);Chore.Place(side,front,back);
     }
     {List<KeyValuePair<string,GameObject>> reach=new List<KeyValuePair<string,GameObject>>();reach.Add(new KeyValuePair<string,GameObject>("!podium",Podium));
      foreach(RestaurantStove st in Stoves)reach.Add(new KeyValuePair<string,GameObject>("!stove",st));
      foreach(GameObject t in Tables){reach.Add(new KeyValuePair<string,GameObject>("table",t));IEatingSurface es=t as IEatingSurface;if(es!=null&&es.FoodSlotPairs!=null)foreach(SlotPair pair in es.FoodSlotPairs){GameObject ch=pair==null?null:t.GetContainedObject(pair.ChairSlot)as GameObject;if(ch!=null)reach.Add(new KeyValuePair<string,GameObject>("chair",ch));}}
      reach.Add(new KeyValuePair<string,GameObject>("sink",sink));if(Chore!=null)reach.Add(new KeyValuePair<string,GameObject>("upkeep_sink",Chore.Fixture));if(Sign!=null)reach.Add(new KeyValuePair<string,GameObject>("sign",Sign));
      string blocked;if(!F.Reach(Leader,Lot,reach,out blocked))return Fail("unreachable objects: "+blocked);}
     // NPC customers: a real household living on the nearest free residential lot.
     Lot res=null;float rd=float.MaxValue;
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==home)continue;float d=(l.GetCenterPosition()-C).Length();if(d<rd){rd=d;res=l;}}
     Household h=Household.Create();h.SetName("OFB Bench Diners");
     bool night=SimClock.Hours24>=20||SimClock.Hours24<7;
     string[] names={"Ana","Carla","Bruno","Dario"};CASAgeGenderFlags[] ages={Hired?CASAgeGenderFlags.Elder:CASAgeGenderFlags.Adult,CASAgeGenderFlags.Child,Hired?CASAgeGenderFlags.Elder:CASAgeGenderFlags.Adult,CASAgeGenderFlags.Adult};
     CASAgeGenderFlags[] genders={CASAgeGenderFlags.Female,CASAgeGenderFlags.Female,CASAgeGenderFlags.Male,CASAgeGenderFlags.Male};int[] after={5,35,65,-1};
     for(int i=0;i<names.Length;i++){
      SimDescription d=Genetics.MakeSim(ages[i],genders[i],GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null){Log("SERVICE_NPC_FAIL; "+names[i]);continue;}
      d.FirstName=names[i];d.LastName="Diner";h.Add(d);if(Hired&&(i==0||i==2)){CaneIds.Add(d.SimDescriptionId);if(CaneId==0)CaneId=d.SimDescriptionId;}
      // Children stay home at night (native curfew); Dario stays home for the native recruiter.
      if(after[i]>=0&&!(night&&ages[i]==CASAgeGenderFlags.Child)){Customers.Add(d);AdmitAfter.Add(after[i]);AdmittedAt.Add(DateTime.MinValue);}
     }
     bool listed=Household.sHouseholdList.Contains(h);
     if(res!=null){try{res.MoveIn(h);}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_MOVEIN_FAIL; "+ex.Message);}}
     if(res==null&&Hired){ // no free house in the test world: the homeless guests would be culled, so they lodge with an NPC family
      Household host=null;float hd=float.MaxValue;
      foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l==home||l.Household==null||l.Household==Household.ActiveHousehold||l.Household.IsSpecialHousehold||l.Household.NumMembers+h.NumMembers>8)continue;float dd=(l.GetCenterPosition()-C).Length();if(dd<hd){hd=dd;host=l.Household;}}
      if(host!=null)foreach(SimDescription d in new List<SimDescription>(h.AllSimDescriptions)){try{h.Remove(d);host.Add(d);}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_LODGE_FAIL; "+ex.Message);}}
      Log("SERVICE_LODGED; household="+(host==null?"none":host.Name));}
     Log("SERVICE_NPC_HOUSEHOLD; listed="+listed+"; home="+(res==null?0:res.LotId)+"; lotHome="+(h.LotHome==null?0:h.LotHome.LotId)+"; members="+h.NumMembers+"; customers="+Customers.Count+"; night="+night);
     // The player party waits in front of the podium (its presence opens the public restaurant).
     Teleport(Leader,Podium.Position+Podium.ForwardVector*2.2f-Rt*0.5f);
     if(Kid!=null)Teleport(Kid,Podium.Position+Podium.ForwardVector*2.4f+Rt*0.7f);
     Wide("built");StaffDeadline=DateTime.UtcNow.AddSeconds(240);NextStaffLog=DateTime.UtcNow;
     return true;
    }
    private void Staff(out Sim host,out Sim waiter,out int chefs,out string text)
    {
     host=null;waiter=null;chefs=0;text="";
     if(Business!=null)foreach(StaffData e in Business.Employees){
      if(e.Quit)continue;SimDescription d=SimDescription.Find(e.SimId);Sim s=d==null?null:d.CreatedSim;bool live=s!=null&&!s.HasBeenDestroyed;
      text+=e.Job+":"+(d==null?"?":d.FullName)+(live?(s.LotCurrent==Lot?"@lot":"@street"):"@none")+" ";
      if(!live)continue;if(e.Job==StaffJob.Host&&host==null)host=s;else if(e.Job==StaffJob.Waiter&&waiter==null)waiter=s;else if(e.Job==StaffJob.Chef)chefs++;
     }
    }
    public bool WaitStaff()
    {
     if(Failed)return true;Business=Registry.At(Lot);string missing="";bool setup=Business!=null&&RestaurantFlow.Setup(Business,out missing);
     if(Hired){
      if(!setup){if(DateTime.UtcNow>StaffDeadline)return Fail("owned restaurant setup missing="+missing.Replace("\n"," | "));return false;}
      int st=Crew.Step(DateTime.UtcNow);if(st<0)return Fail(Crew.Why);if(st==0)return false;
      Chore.Begin();Log("SERVICE_STAFF_READY; hired=true; menu="+RestaurantMenu.Included(Business).Count+"; hour="+SimClock.Hours24);
      Start=DateTime.UtcNow;Deadline=Start.AddMinutes(34);PlayerAt=Start;return true;
     }
     Sim host,waiter;int chefs;string text;Staff(out host,out waiter,out chefs,out text);
     if(DateTime.UtcNow>=NextStaffLog){NextStaffLog=DateTime.UtcNow.AddSeconds(10);Log("SERVICE_STAFF_WAIT; business="+(Business!=null)+"; public="+(Business!=null&&Business.PublicRestaurant)+"; open="+(Business!=null&&Business.Open)+"; setup="+setup+"; missing="+missing.Replace("\n"," | ")+"; staff="+text);}
     if(setup&&host!=null&&waiter!=null&&chefs>0){
      Log("SERVICE_STAFF_READY; staff="+text+"; menu="+RestaurantMenu.Included(Business).Count+"; hour="+SimClock.Hours24);
      Start=DateTime.UtcNow;Deadline=Start.AddMinutes(34);PlayerAt=Start.AddSeconds(6);return true;
     }
     if(DateTime.UtcNow>StaffDeadline)return Fail("staff not ready; business="+(Business!=null)+"; setup="+setup+"; missing="+missing.Replace("\n"," | ")+"; staff="+text);
     return false;
    }
    // ---------------------------------------------------------- pie menu
    private bool Click(Sim actor,GameObject target,RestaurantInteractions.Command action,ulong diner,uint guid,string label)
    {
     if(actor==null||target==null||target.HasBeenDestroyed){Log("SERVICE_CLICK_FAIL; "+label+"; no actor/target");return false;}
     List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions)){RestaurantInteractions.Definition d=pair.InteractionDefinition as RestaurantInteractions.Definition;if(d!=null&&d.Action==action)pair.AddInteractions(actor,rows);}
     string seen="";
     foreach(InteractionObjectPair row in rows){
      RestaurantInteractions.Definition d=row.InteractionDefinition as RestaurantInteractions.Definition;if(d==null)continue;
      InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
      GreyedOutTooltipCallback tip=null;InteractionTestResult res=row.InteractionDefinition.Test(ref ip,ref tip);
      seen+="["+d.Action+" guid="+d.RecipeGuid+" diner="+d.DinerId+" test="+res+"]";
      if(!IUtil.IsPass(res))continue;if(guid!=0?(d.RecipeGuid!=guid||d.DinerId!=diner):d.RecipeGuid!=0)continue;
      InteractionInstance inst=row.InteractionDefinition.CreateInstanceFromParameters(ref ip);bool immediate=inst is IImmediateInteraction;
      if(immediate)Simulator.AddObject(new ImmediateInteractionTask(actor,inst));else actor.InteractionQueue.Add(inst);
      Log("SERVICE_CLICK; "+label+"; actor="+actor.FullName+"; target="+target.GetType().Name+"; action="+d.Action+"; guid="+d.RecipeGuid+"; diner="+Name(d.DinerId)+"; immediate="+immediate);return true;
     }
     Log("SERVICE_CLICK_FAIL; "+label+"; rows="+rows.Count+"; "+seen);return false;
    }
    // ---------------------------------------------------------- tracking
    private static string Signature(RestaurantParty p)
    {
     int n=0,seated=0,ordered=0,served=0,eaten=0,paid=0;
     foreach(RestaurantDiner d in p.Diners){if(d.Removed)continue;n++;if(d.Seated)seated++;if(d.Ordered)ordered++;if(d.Served)served++;if(d.Eaten)eaten++;if(d.Receipt.Completed)paid++;}
     return "stage="+p.Stage+"; diners="+n+"; welcomed="+p.HostWelcomed+"; escort="+p.EscortStarted+"/"+p.EscortArrived+"; seated="+seated+"; orderTaking="+p.OrderTaking+"; submitted="+p.OrderSubmitted+"; ordered="+ordered+"; served="+served+"; eaten="+eaten+"; dinerPaid="+paid+"; paid="+p.Receipt.Completed+"; bill="+p.Bill+"; released="+p.ReservationReleased;
    }
    private void Track()
    {
     BusinessSession session=Market.Session(Business,false);
     if(session!=null)foreach(RestaurantParty p in session.DiningParties)if(!Parties.Contains(p)){
      Parties.Add(p);string who="";foreach(RestaurantDiner d in p.Diners)who+=Name(d.SimId)+",";
      Log("SERVICE_PARTY_NEW; party="+p.Id+"; leader="+Name(p.LeaderId)+"; diners="+who+"; player="+p.PlayerParty+"; visitorFlow="+p.VisitorFlow);
     }
     foreach(RestaurantParty p in Parties){string s=Signature(p),old;if(!Sig.TryGetValue(p.Id,out old)||old!=s){Sig[p.Id]=s;Log("SERVICE_PARTY; party="+p.Id+"; leader="+Name(p.LeaderId)+"; "+s);}
      if(!Received.ContainsKey(p.Id)&&!p.ReservationReleased&&(p.Stage!=RestaurantStage.WaitingHost||p.HostCompleted)){Received[p.Id]=Bootstrap.Now;Log("SERVICE_RECEIVED; party="+p.Id+"; leader="+Name(p.LeaderId)+"; queued="+p.PodiumQueued+"; at="+Bootstrap.Now);}
      if(!Expired.ContainsKey(p.Id)&&!Received.ContainsKey(p.Id)&&p.ReservationReleased&&p.ReceptionWaitCycles>=(p.Business.PublicCommunity?45:150)){Expired[p.Id]=Bootstrap.Now;Log("SERVICE_QUEUE_WAIT_LEFT; party="+p.Id+"; leader="+Name(p.LeaderId)+"; queued="+p.PodiumQueued+"; cycles="+p.ReceptionWaitCycles+"; at="+Bootstrap.Now);}
      // A released NPC is sent home (TS2 leaves the lot); report one still here after 30 sim minutes.
      // Leaving the lot resets the clock (the recruiter may bring a former customer back
      // later as a new party, which is not lingering); members of an active party are skipped.
      // TS2: a diner who declines the menu (e.g. help unattended for 45 minutes with no Sales
      // staff) leaves without ordering; that is a valid outcome, recorded before Reject removes it.
      foreach(RestaurantDiner d in p.Diners)if(d.MenuDecision==3&&!Declined.Contains(d.SimId)){Declined.Add(d.SimId);Log("SERVICE_DECLINED_MENU; sim="+Name(d.SimId)+"; party="+p.Id+"; price="+d.MenuPricePercent+"; at="+Bootstrap.Now);}
      if(p.ReservationReleased&&!p.PlayerParty)foreach(RestaurantDiner d in p.Diners){Sim ls=d.Sim;if(ls==null||ls.HasBeenDestroyed||ls.LotCurrent!=Lot){if(!Lingered.Contains(d.SimId)&&LeftAt.Remove(d.SimId))Log("SERVICE_LEFT_LOT; sim="+Name(d.SimId)+"; party="+p.Id+"; at="+Bootstrap.Now);continue;}
       bool active=false;foreach(RestaurantParty q in Parties)if(q!=p&&!q.ReservationReleased&&RestaurantFlow.Member(q,d.SimId)!=null)active=true;VisitData nv=Market.Visit(ls);if(active||nv!=null&&nv.DiningParty!=p){if(LeftAt.Remove(d.SimId)&&nv!=null&&!active)Log("SERVICE_RETURNED; sim="+Name(d.SimId)+"; party="+p.Id+"; activity="+nv.Activity+"; at="+Bootstrap.Now);continue;}double since;if(!LeftAt.TryGetValue(d.SimId,out since)){LeftAt[d.SimId]=Bootstrap.Now;continue;}
       if(Bootstrap.Now-since>=30&&!(ls.CurrentInteraction is LeaveForHome&&ls.IsRouting&&Bootstrap.Now-since<90)&&!Lingered.Contains(d.SimId)){Lingered.Add(d.SimId);InteractionInstance head=ls.InteractionQueue==null?null:ls.InteractionQueue.GetHeadInteraction();Log("SERVICE_LINGER; sim="+Name(d.SimId)+"; party="+p.Id+"; since="+since+"; current="+(ls.CurrentInteraction==null?"none":ls.CurrentInteraction.GetType().Name)+"; head="+(head==null?"none":head.GetType().Name)+"; exit="+ls.ExitReason);}}}
    }
    private RestaurantDiner DinerOf(ulong id,out RestaurantParty party)
    {party=null;for(int i=Parties.Count-1;i>=0;i--){RestaurantDiner d=RestaurantFlow.Member(Parties[i],id);if(d!=null){party=Parties[i];return d;}}return null;}
    private void Admissions(DateTime now)
    {
     for(int i=0;i<Customers.Count;i++){
      if(AdmittedAt[i]!=DateTime.MinValue||now<Start.AddSeconds(AdmitAfter[i]))continue;AdmittedAt[i]=now;
      SimDescription d=Customers[i];Sim s=d.CreatedSim;
      // Without a free residential lot the diner household is homeless and the game culls its child (bench 20261217_104351).
      if(s==null&&(d.Household==null||!d.IsValidDescription)){Log("SERVICE_NPC_ADMIT_SKIP; sim="+d.FullName+"; household="+(d.Household!=null));continue;}
      if(s==null){Vector3 pos;Spot(Lot.EntryPoint()+Fw*2.5f+Rt*(i*1.6f-1.6f),out pos);s=d.Instantiate(pos);}
      if(s==null){Log("SERVICE_NPC_ADMIT_FAIL; sim="+d.FullName+"; not instantiated");continue;}
      s.Motives.SetValue(CommodityKind.Hunger,-30f);if(CaneIds.Contains(d.SimDescriptionId))GiveCane(s);if(Hired&&d.FirstName=="Carla"){s.BuffManager.AddElement(BuffNames.Zombie,Origin.None);Log("SERVICE_ZOMBIE; sim="+d.FullName+"; zombie="+d.IsZombie);}
      {VisitData busy=Market.Visit(s);BusinessSession elsewhere=busy==null||busy.Business==Business?null:Market.Session(busy.Business,false);if(elsewhere!=null){elsewhere.Remove(busy,false);Log("NPC_FREED; sim="+d.FullName+"; from="+busy.Business.LotId);}}
      BusinessSession session=Market.Session(Business,true);VisitData v=session==null?null:session.Admit(s);
      if(v!=null&&v.Phase==VisitPhase.Arriving&&s.LotCurrent!=Lot){InteractionInstance a=(Lot.IsCommunityLot?VisitCommunityLot.Singleton:GoToLot.Singleton).CreateInstance(Lot,s,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);v.ArrivalAttempted=true;v.ArrivalAction=a;s.InteractionQueue.Add(a);}
      Log("SERVICE_NPC_ADMIT; sim="+d.FullName+"; child="+!d.TeenOrAbove+"; visit="+(v!=null)+"; phase="+(v==null?"none":v.Phase.ToString())+"; position="+s.Position+"; onLot="+(s.LotCurrent==Lot)+"; lotHome="+(d.LotHome==null?0:d.LotHome.LotId));
     }
    }
    // TS2 customers may decline the menu (interest under 99 after 15 cycles, or help unattended).
    // Until one NPC party has eaten (and, with hired staff, every role has served), a declined
    // bench customer who has left comes back as a new arrival, as townies return in TS2 (max 3).
    private static bool DeclinedParty(RestaurantParty p){if(p.Diners.Count==0)return false;foreach(RestaurantDiner d in p.Diners)if(!d.Removed||d.MenuDecision!=3)return false;return true;}
    private bool Covered()
    {
     int fed=0,hostN=0,chefN=0,waiterN=0;foreach(RestaurantParty p in Parties){if(p.PlayerParty||DeclinedParty(p))continue;bool all=p.Diners.Count>0;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.Eaten)all=false;if(all)fed++;
      if(Crew!=null){if(p.HostId==Crew.Hired[0]&&p.HostCompleted)hostN++;if(p.ChefId==Crew.Hired[1])chefN++;if(p.WaiterId==Crew.Hired[2])waiterN++;}}
     return fed>0&&(Crew==null||hostN>0&&chefN>0&&waiterN>0);
    }
    private void Readmit(DateTime now)
    {
     if(Readmits>=3||Covered())return;
     for(int i=0;i<Customers.Count&&Readmits<3;i++){ulong id=Customers[i].SimDescriptionId;if(AdmittedAt[i]==DateTime.MinValue||!Declined.Contains(id))continue;RestaurantParty p;if(DinerOf(id,out p)!=null)continue;
      Sim s=Customers[i].CreatedSim;if(s!=null&&!s.HasBeenDestroyed&&(s.LotCurrent==Lot||Market.Visit(s)!=null))continue;
      Declined.Remove(id);AdmittedAt[i]=DateTime.MinValue;AdmitAfter[i]=(int)(now-Start).TotalSeconds+20;Readmits++;LeftAt.Remove(id);Log("SERVICE_READMIT; sim="+Name(id)+"; n="+Readmits+"; at="+Bootstrap.Now);}
    }
    private Sim WaiterOf(RestaurantParty p){SimDescription d=p==null?null:SimDescription.Find(p.WaiterId);return d==null?null:d.CreatedSim;}
    private void PlayerFail(string why){PlayerWhy=why;Player="failed";Log("SERVICE_PLAYER_FAIL; "+why+(P==null?"":"; "+Signature(P)));}
    private void PlayerStep(DateTime now)
    {
     if(Player=="done"||Player=="failed"||now<PlayerAt)return;
     if(Player=="seat"){
      if(Kid!=null){try{GroupingSituation.StartGroupingSituation(Leader,Kid,false);}catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_GROUP_FAIL; "+ex.Message);}
       string pack="";IEnumerable<Sim> members=Leader.GetPack();if(members!=null)foreach(Sim s in members)pack+=s.FullName+",";Log("SERVICE_GROUP; pack="+pack);}
      if(!Click(Leader,Podium,RestaurantInteractions.Command.BeSeated,0,0,"pedir_mesa")){PlayerFail("Pedir mesa not offered");return;}
      Player="seat_wait";PlayerAt=now.AddSeconds(1);PlayerDeadline=now.AddSeconds(12);return;
     }
     if(P==null)P=RestaurantFlow.Find(Leader);
     if(Player=="seat_wait"){
      if(P!=null){string who="";foreach(RestaurantDiner d in P.Diners)who+=Name(d.SimId)+",";Log("SERVICE_PLAYER_PARTY; party="+P.Id+"; diners="+who+"; visitorFlow="+P.VisitorFlow);Player=CancelTested?"order_wait":"host_wait";PlayerDeadline=now.AddMinutes(CancelTested?8:3);return;}
      if(now>PlayerDeadline)PlayerFail("Pedir mesa created no party");return;
     }
     // 0.40.5: the queue entry "Esperando a ser atendido" appears at the podium; the player's X
     // (InteractionQueue.CancelInteraction(id) = UserCanceled) must release the party completely.
     if(Player=="host_wait"){
      InteractionInstance wait=null;if(P!=null)foreach(InteractionInstance i in Leader.InteractionQueue.InteractionList){RestaurantNativeAction.Definition d=i.InteractionDefinition as RestaurantNativeAction.Definition;if(d!=null&&d.Task==RestaurantTask.WaitHost){wait=i;break;}}
      if(wait!=null){Log("SERVICE_PLAYER_WAIT_HOST; name="+wait.GetInteractionName()+"; head="+(Leader.CurrentInteraction==wait)+"; stage="+P.Stage);CancelTested=true;Leader.InteractionQueue.CancelInteraction(wait.Id);Player="cancel_wait";PlayerDeadline=now.AddSeconds(30);PlayerAt=now.AddSeconds(1);return;}
      if(P==null||P.Stage!=RestaurantStage.WaitingHost||now>PlayerDeadline){CancelTested=true;Log("SERVICE_PLAYER_WARN; no wait entry before reception; stage="+(P==null?"none":P.Stage.ToString()));Player="order_wait";PlayerDeadline=now.AddMinutes(8);return;}
      return;
     }
     if(Player=="cancel_wait"){
      if(RestaurantFlow.Find(Leader)==null){Log("SERVICE_PLAYER_WAIT_CANCELLED; released="+(P==null||P.ReservationReleased)+"; visit="+(Market.Visit(Leader)!=null));P=null;Player="seat";PlayerAt=now.AddSeconds(6);return;}
      if(now>PlayerDeadline){PlayerFail("cancelling the host wait did not release the party");return;}
      return;
     }
     if(P==null){PlayerFail("party lost");return;}
     if(Player=="order_wait"){
      if(P.Stage==RestaurantStage.WaitingOrder&&P.OrderTaking&&!P.OrderSubmitted&&WaiterOf(P)!=null){Log("SERVICE_PLAYER_WAITER_READY; waiter="+WaiterOf(P).FullName);Player="order";PlayerAt=now.AddSeconds(2);return;}
      if(now>PlayerDeadline)PlayerFail("waiter never came to take the order");return;
     }
     List<RestaurantMenuEntry> menu=RestaurantMenu.Included(Business);
     if(Player=="order"){
      if(menu.Count==0){PlayerFail("empty menu");return;}
      if(!Click(Leader,WaiterOf(P),RestaurantInteractions.Command.Order,Leader.SimDescription.SimDescriptionId,menu[0].Guid,"pedir_para_mi "+menu[0].Recipe.GenericName)){PlayerFail("Pedir para mi not offered");return;}
      Player="order_kid";PlayerAt=now.AddSeconds(2.5);return;
     }
     if(Player=="order_kid"){
      RestaurantDiner kd=Kid==null?null:RestaurantFlow.Member(P,Kid.SimDescription.SimDescriptionId);
      if(kd!=null&&!kd.Ordered){RestaurantMenuEntry e=menu[menu.Count>1?1:0];if(!Click(Leader,WaiterOf(P),RestaurantInteractions.Command.OrderFor,kd.SimId,e.Guid,"pedir_para_acompanante "+e.Recipe.GenericName))Log("SERVICE_PLAYER_WARN; Pedir para companion not offered");}
      Player="order_done";PlayerAt=now.AddSeconds(3);return;
     }
     if(Player=="order_done"){
      if(!P.OrderSubmitted&&!Click(Leader,WaiterOf(P),RestaurantInteractions.Command.DoneOrdering,0,0,"terminar_de_pedir")){PlayerFail("Terminar de pedir not offered");return;}
      Player="food_wait";PlayerDeadline=now.AddMinutes(18);PlayerAt=now.AddSeconds(1);return;
     }
     if(Player=="food_wait"){
      if(P.AllServed&&P.AllEaten){Log("SERVICE_PLAYER_ATE; "+Signature(P));Player="pay";PlayerAt=now.AddSeconds(4);return;}
      if(P.ReservationReleased){PlayerFail("party released before eating");return;}
      if(now>PlayerDeadline)PlayerFail("food not served/eaten in time");return;
     }
     if(Player=="pay"){
      if(!P.Receipt.Completed&&!Click(Leader,Podium,RestaurantInteractions.Command.Bill,0,0,"pagar_factura")){PlayerFail("Pagar factura not offered");return;}
      Player="pay_wait";PlayerDeadline=now.AddSeconds(30);return;
     }
     if(Player=="pay_wait"){
      if(P.Receipt.Completed){Log("SERVICE_PLAYER_PAID; "+Signature(P));Player="done";return;}
      if(now>PlayerDeadline)PlayerFail("bill not completed");return;
     }
    }
    private readonly List<ulong> Fed=new List<ulong>();
    private string NpcState(int i,out bool finished)
    {
     finished=false;SimDescription d=Customers[i];if(Fed.Contains(d.SimDescriptionId)){finished=true;return "done";}if(AdmittedAt[i]==DateTime.MinValue)return "pending";
     RestaurantParty p;RestaurantDiner diner=DinerOf(d.SimDescriptionId,out p);
     if(diner==null){Sim s=d.CreatedSim;bool visiting=s!=null&&Market.Visit(s)!=null;if(Declined.Contains(d.SimDescriptionId)){finished=true;return "declined_menu";}if(!visiting&&DateTime.UtcNow>AdmittedAt[i].AddSeconds(120)){finished=true;return "no_party_visit_dropped";}return visiting?"visiting":"arriving";}
     bool paid=diner.Receipt.Completed||p.Receipt.Completed;
     if(diner.Eaten&&paid){Fed.Add(d.SimDescriptionId);finished=true;return "done";}
     if(p.ReservationReleased&&Expired.ContainsKey(p.Id)){finished=true;string by=Overtaken(p);return by.Length==0?"left_after_original_wait(cycles="+p.ReceptionWaitCycles+")":"left_overtaken_by("+by+")";}
     if(p.ReservationReleased){finished=true;return "released(eaten="+diner.Eaten+",paid="+paid+",served="+diner.Served+")";}
     return "party"+p.Id+":"+p.Stage;
    }
    // A later arrival received before this party left breaks the TS2 queue (2008).
    private string Overtaken(RestaurantParty x)
    {string by="";double left;if(!Expired.TryGetValue(x.Id,out left)||x.PodiumQueued<=0)return "queue_unknown";foreach(RestaurantParty y in Parties){double at;if(y==x||y.PlayerParty||!Received.TryGetValue(y.Id,out at))continue;if(at<left&&y.PodiumQueued>x.PodiumQueued)by+=y.Id+",";}return by;}
    private bool AllDone()
    {
     if(Player!="done"&&Player!="failed")return false;
     for(int i=0;i<Customers.Count;i++){bool f;NpcState(i,out f);if(!f)return false;}return true;
    }
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;
     Track();Admissions(now);Readmit(now);PlayerStep(now);if(Crew!=null)Crew.Watch();if(Chore!=null)Chore.Watch();
     if(now>=NextCamera){NextCamera=now.AddSeconds(1);try{Camera(now);}catch(ResetException){throw;}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}}
     if(ResetOnly){if(now>Deadline){Log("SERVICE_TIMEOUT");return true;}return CookReset(now);}
     if(TiredOnly){if(now>Deadline){Log("SERVICE_TIMEOUT");return true;}return Tired(now);}
     if(CaneId!=0){HoldCane(now);if(CaneOnly&&CaneSeen(now))return true;}
     if(AllDone()&&(!Hired||PartiesOver())&&(Chore==null||Chore.Done||now>Deadline.AddMinutes(-8))){if(DoneAt==DateTime.MinValue){DoneAt=now;Log("SERVICE_ALL_DONE");}if(now>DoneAt.AddSeconds(25))return true;}
     if(now>Deadline){Log("SERVICE_TIMEOUT");return true;}
     return false;
    }
    public void Report()
    {
     if(Failed){sRestaurant=false;if(Hired)HiredTeardown();return;}
     if(ResetOnly){bool good=ResetKept&&ResetCleared>=0&&ResetCleared-ResetLeft<60&&ResetBack>=0&&ResetFed>=0;string what="cook reset: kept="+ResetKept+"; plateClearedAfter="+(ResetCleared<0?-1:ResetCleared-ResetLeft).ToString("0")+"; cookBackAfter="+(ResetBack<0?-1:ResetBack-ResetAt).ToString("0")+"; otherPartyFedAfter="+(ResetFed<0?-1:ResetFed-ResetAt).ToString("0")+"; ";Log("SERVICE_REPORT; ok="+good+"; "+what);R.Ok=good;R.Detail+="restaurant: "+what;sRestaurant=false;if(Hired)HiredTeardown();return;}
     if(TiredOnly){bool fine=TiredGone>=0&&TiredGone-TiredHome<60&&TiredReleased>=0&&TiredReleased-TiredParty.StageStarted<45&&TiredCleared>=0;string said="tired: allGoneAfter="+(TiredGone-TiredHome).ToString("0")+"; guestPaidWait="+(TiredParty==null||TiredReleased<0?-1:TiredReleased-TiredParty.StageStarted).ToString("0")+"; plateClearedAfter="+(TiredCleared-TiredCalled).ToString("0")+"; step="+TiredStep+"; ";Log("SERVICE_REPORT; ok="+fine+"; "+said);R.Ok=fine;R.Detail+="restaurant: "+said;sRestaurant=false;if(Hired)HiredTeardown();return;}
     bool ok=Player=="done";string text="player="+Player+(PlayerWhy.Length>0?"("+PlayerWhy+")":"")+"; ";
     if(Kid!=null){RestaurantDiner mate=P==null?null:RestaurantFlow.Member(P,Kid.SimDescription.SimDescriptionId);string ms=mate==null?"not_in_party":!mate.Ordered?"not_ordered":!mate.Eaten?"not_eaten":"done";text+="companion="+ms+"; ";if(ms!="done")ok=false;}
     for(int i=0;i<Customers.Count;i++){bool f;string s=NpcState(i,out f);text+=Customers[i].FirstName+"="+s+"; ";if(s!="done"&&s!="declined_menu"&&!s.StartsWith("left_after_original_wait"))ok=false;}
     // TS2 parity over EVERY NPC party (bench admissions and the mod's own recruiter):
     // each one eats and pays, or leaves only by the original finite queue wait
     // without being overtaken (2004/2008); at least half complete the whole meal.
     int fed=0,npc=0,declined=0;foreach(RestaurantParty p in Parties){if(p.PlayerParty||Closing!=null&&!Closing.Contains(p))continue;if(DeclinedParty(p)){declined++;continue;}npc++;bool all=p.Diners.Count>0;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!(d.Eaten&&(d.Receipt.Completed||p.Receipt.Completed)))all=false;
      if(all){fed++;continue;}string why=Expired.ContainsKey(p.Id)?Overtaken(p):"not_by_queue_wait";if(why.Length>0){ok=false;text+="party"+p.Id+"="+(Expired.ContainsKey(p.Id)?"overtaken_by("+why+")":"released_or_unfinished:"+p.Stage)+"; ";}}
     if(npc==0||fed*2<npc)ok=false;text+="npcFed="+fed+"/"+npc+"; declinedParties="+declined+"; readmits="+Readmits+"; ";
     // TS2: a released guest leaves the lot. Lingering 30 sim minutes fails.
     foreach(RestaurantParty p in Parties){if(p.PlayerParty||!p.ReservationReleased)continue;foreach(RestaurantDiner d in p.Diners){Sim ls=d.Sim;bool here=ls!=null&&!ls.HasBeenDestroyed&&ls.LotCurrent==Lot;bool home=false;
      if(here&&ls.InteractionQueue!=null)foreach(InteractionInstance a in ls.InteractionQueue.InteractionList)if(a is GoHome)home=true;
      Log("SERVICE_DEPARTURE; sim="+Name(d.SimId)+"; party="+p.Id+"; onLot="+here+"; goHomeQueued="+home+"; lingered="+Lingered.Contains(d.SimId));}}
     if(Lingered.Count>0){ok=false;string who="";foreach(ulong id in Lingered)who+=Name(id)+",";text+="lingered="+who+"; ";}
     foreach(RestaurantParty p in Parties)Log("SERVICE_FINAL; party="+p.Id+"; leader="+Name(p.LeaderId)+"; player="+p.PlayerParty+"; "+Signature(p));
     if(Crew!=null){text+="staff: "+Crew.Report();if(Crew.Wages<=0)ok=false;
      // Each hired role did its own job: the host received, the chef cooked, the waiter served.
      int hostN=0,chefN=0,waiterN=0;foreach(RestaurantParty p in Parties){if(p.PlayerParty)continue;if(p.HostId==Crew.Hired[0]&&p.HostCompleted)hostN++;if(p.ChefId==Crew.Hired[1])chefN++;if(p.WaiterId==Crew.Hired[2])waiterN++;}
      long rev=Business==null?0:Business.Revenue-RevenueBefore;text+="hostParties="+hostN+"; chefParties="+chefN+"; waiterParties="+waiterN+"; revenue="+rev+"; ";
      if(hostN==0||chefN==0||waiterN==0||rev<=0)ok=false;
      bool tidy;text+=Chore.Report(out tidy);if(!tidy)ok=false;}
     Log("SERVICE_REPORT; ok="+ok+"; "+text+"parties="+Parties.Count);
     R.Ok=ok;R.Detail+="restaurant: "+text;sRestaurant=false;if(Hired)HiredTeardown();
    }
    private void HiredTeardown()
    {
     try{if(Crew!=null)Crew.SendHome();int removed=0;for(int i=F.Owned.Count-1;i>=OwnedStart&&OwnedStart>=0;i--){GameObject o=F.Owned[i];F.Owned.RemoveAt(i);if(o!=null&&!o.HasBeenDestroyed){o.Destroy();removed++;}}
      BusinessData b=Lot==null?null:Registry.At(Lot);if(b!=null)Market.Unregister(b);Log("SERVICE_TEARDOWN; objects="+removed+"; business="+(b!=null));}
     catch(ResetException){throw;}catch(Exception ex){Log("SERVICE_TEARDOWN_FAIL; "+ex.Message);}
     OwnedStart=-1;
    }
    // ---------------------------------------------------------- camera
    private void Wide(string why)
    {
     Vector3 eye=C+Fw*(HF+5f)+Rt*5f+new Vector3(0,9f,0),target=C+new Vector3(0,0.5f,0);Follow=null;
     try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key=wide; reason="+why);
    }
    private void Aim(Sim s,bool log,string key)
    {
     Vector3 p=s.Position,f=s.ForwardVector;f.y=0;if(f.Length()<1e-3f)f=Fw;f.Normalize();Vector3 r=new Vector3(-f.z,0,f.x);
     float h=s.SimDescription.TeenOrAbove?0.95f:0.6f;Vector3 eye=p+f*2.6f+r*1.1f+new Vector3(0,h+0.7f,0),target=p+new Vector3(0,h,0);
     // 0.40.4: idle scenes face a stove or table; look over the shoulder instead of through it.
     if(key!=null&&key.StartsWith("idle_scene"))eye=p-f*1.9f+r*1.3f+new Vector3(0,h+1.1f,0);
     try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}
     if(log)Log("CAMERA_SHOT; key="+key+"; subject="+s.FullName+"; "+Pose(s));
    }
    private void AimStove(Sim chef,RestaurantStove st,string key)
    {
     Vector3 p=st.Position,f=st.ForwardVector,r=new Vector3(-f.z,0,f.x);Vector3 eye=p+f*1.6f+r*3.1f+new Vector3(0,1.7f,0),target=p+f*0.75f+new Vector3(0,1.0f,0);
     try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key="+key+"; subject="+chef.FullName+"; "+Pose(chef));
    }
    private sealed class Shot{public string Key;public Sim Subject;public RestaurantStove Stove;public int Priority,Seconds;public bool Follow;}
    private void Camera(DateTime now)
    {
     if(now<ShotUntil){if(Follow!=null&&!Follow.HasBeenDestroyed)Aim(Follow,false,ShotKey);return;}
     List<Shot> shots=new List<Shot>();
     foreach(RestaurantParty p in Parties){
      if(p.ReservationReleased)continue;
      foreach(RestaurantDiner d in p.Diners){
       Sim s=d.Sim;if(d.Removed||s==null||s.HasBeenDestroyed||(s.Position-C).Length()>HF+HR+6f)continue;
       if(!d.Seated&&!d.Followed&&p.Stage!=RestaurantStage.Leaving)shots.Add(new Shot{Key="podium:"+d.SimId,Subject=s,Priority=90,Seconds=10});
       else if(d.Seated&&!d.Ordered)shots.Add(new Shot{Key="menu:"+d.SimId,Subject=s,Priority=p.PlayerParty?70:60,Seconds=9});
       else if(d.Served&&!d.Eaten)shots.Add(new Shot{Key="eat:"+d.SimId,Subject=s,Priority=65,Seconds=9});
       else if(d.Seated)shots.Add(new Shot{Key="seated:"+d.SimId,Subject=s,Priority=35,Seconds=7});
       else if(p.EscortStarted&&!p.EscortArrived)shots.Add(new Shot{Key="follow:"+d.SimId,Subject=s,Priority=72,Seconds=8,Follow=true});
      }
     }
     if(Business!=null)foreach(StaffData e in Business.Employees){
      if(e.Quit)continue;SimDescription sd=SimDescription.Find(e.SimId);Sim s=sd==null?null:sd.CreatedSim;if(s==null||s.HasBeenDestroyed)continue;
      if(s.GetObjectInRightHand() is RestaurantTray)shots.Add(new Shot{Key="tray:"+e.SimId,Subject=s,Priority=85,Seconds=8,Follow=true});
      // 0.40.4: frame the waiter's table chat and idle scenes.
      if(RestaurantWaiterIdleScene.Playing==s)shots.Add(new Shot{Key="idle_scene:"+e.SimId,Subject=s,Priority=140,Seconds=9,Follow=true});
      if(e.Job==StaffJob.Waiter)foreach(RestaurantParty p in Parties)if(!p.ReservationReleased&&p.OrderTaking&&p.Stage==RestaurantStage.WaitingOrder){shots.Add(new Shot{Key="order_talk:"+e.SimId,Subject=s,Priority=130,Seconds=10,Follow=true});break;}
      if(e.Job==StaffJob.Chef)foreach(RestaurantStove st in Stoves)if((s.Position-st.Position).Length()<2.2f){foreach(RestaurantParty p in Parties)if(!p.ReservationReleased&&p.ChefId==e.SimId&&(p.Stage==RestaurantStage.WaitingFood||p.Stage==RestaurantStage.ReadyToServe)){shots.Add(new Shot{Key="chef:"+e.SimId,Subject=s,Stove=st,Priority=75,Seconds=10});break;}break;}
      if(e.Job==StaffJob.Clean&&Chore!=null&&Chore.Busy(s))shots.Add(new Shot{Key="clean:"+e.SimId,Subject=s,Priority=100,Seconds=9,Follow=true});
      if(e.Job==StaffJob.Host)foreach(RestaurantParty p in Parties)if(!p.ReservationReleased&&p.HostId==e.SimId&&(!p.HostWelcomed||p.EscortStarted&&!p.EscortArrived)){shots.Add(new Shot{Key="host:"+e.SimId,Subject=s,Priority=78,Seconds=8,Follow=true});break;}
     }
     shots.Add(new Shot{Key="wide",Priority=25,Seconds=6});
     Shot best=null;double bestScore=double.MinValue;
     foreach(Shot s in shots){DateTime last;double since=Shown.TryGetValue(s.Key,out last)?(now-last).TotalSeconds:120;double score=s.Priority+Math.Min(90,since)-(s.Key==ShotKey?120:0);if(score>bestScore){bestScore=score;best=s;}}
     ShotKey=best.Key;Shown[best.Key]=now;ShotUntil=now.AddSeconds(best.Seconds);Follow=best.Follow?best.Subject:null;
     if(best.Subject==null)Wide("rotation");else if(best.Stove!=null)AimStove(best.Subject,best.Stove,best.Key);else Aim(best.Subject,true,best.Key);
    }
   }
   // ------------------------------------------------ public retail shop
   // TS2 OFB shop: customers browse goods marked for sale, carry what they want
   // to the register, the cashier rings them up, and they leave the lot. The
   // active Sim buys through the same "Comprar" pie-menu row a player clicks.
   public sealed class Shop
   {
    private readonly Fixture F;private readonly ScenarioResult R;
    private Lot Lot;private BusinessData Business;private BusinessRegister Register;private GameObject Counter,Booth,Sign,Machine;private string Owner="mark";private DateTime OwnerAt;private long RevenueBefore;private long OwnerFunds;
    private readonly List<GameObject> Shelves=new List<GameObject>(),Goods=new List<GameObject>();
    private Vector3 C,Fw,Rt;private float HF,HR;private Sim Leader;private bool Failed;
    private readonly List<SimDescription> Customers=new List<SimDescription>();private readonly List<int> AdmitAfter=new List<int>();private readonly List<DateTime> AdmittedAt=new List<DateTime>();
    private sealed class Watch{public string Name;public string Phases="";public ulong Cashier;public bool WithParent;public int Last=-1,MaxBasket,Paid,Unpaid;public bool Served,Completed,Ended,Lingered,Stuck,Player,Ticketed,NoCashier,SentToBin;public double BasketAt=-1,EndedAt=-1,QueuedAt=-1,LeftAt=-1;}
    private readonly Dictionary<ulong,Watch> Visits=new Dictionary<ulong,Watch>();
    private DateTime Start,Deadline,BusinessDeadline,StaffDeadline,NextStaffLog,DoneAt=DateTime.MinValue,PlayerAt,PlayerDeadline,NextCamera,ShotUntil,Refreshed=DateTime.MinValue;
    private string Player="browse",PlayerWhy="";private long FundsBefore;private StockData PlayerStock;private int PlayerPrice;
    private readonly List<StockData> SoldOut=new List<StockData>(),Restocked=new List<StockData>();
    private readonly List<string> BadNames=new List<string>();private int ShotIndex;
    private readonly string Mode;
    public Shop(Fixture f,ScenarioResult r,string mode){F=f;R=r;Mode=mode;}
    private bool IsOwned{get{return Mode=="owned"||Mode=="employees"||Mode=="hired_salon"||Mode=="produce";}}
    // ---------------------------------------------------------------- 0.39.3 produce bins (mode "produce")
    // VeggiStuf filled by "Abastecer ingredientes..." (bulk: hidden units, TS2 full model) and GazeEase filled by hand in
    // its 21 slots (manual). NPC customers buy from both; the owner restocks the bin ("Reponer") and the manual sign;
    // finally the bulk bin is emptied and must be released (empty model, Abastecer and manual slots offered again).
    private readonly List<StockData> SoldBulk=new List<StockData>(),SoldManual=new List<StockData>();private GameObject BulkBin,ManualBin;private bool Filled;private int ManualPlaced;private string ProducePhase="restock",ProduceWhy="";private DateTime ProduceAt,ProduceDeadline;private int BulkSold,ManualSold,BulkRestocked,ManualRestocked;
    private bool Offered(GameObject target,Type type,Predicate<InteractionDefinition> want)
    {
     if(target==null||target.Interactions==null)return false;List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&type.IsInstanceOfType(pair.InteractionDefinition)&&(want==null||want(pair.InteractionDefinition)))pair.AddInteractions(Leader,rows);
     foreach(InteractionObjectPair row in rows){InteractionInstanceParameters ip=new InteractionInstanceParameters(row,Leader,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;if(IUtil.IsPass(row.InteractionDefinition.Test(ref ip,ref tip)))return true;}
     return false;
    }
    private static bool Fill(InteractionDefinition d){DisplayControl.Definition c=(DisplayControl.Definition)d;return !c.Mark&&!c.Restock;}
    private static bool Restock(InteractionDefinition d){return ((DisplayControl.Definition)d).Restock;}
    private static bool MarkRow(InteractionDefinition d){return ((DisplayControl.Definition)d).Mark;}
    private static bool OpenRow(InteractionDefinition d){return ((StorageControl.Definition)d).Action==StorageControl.Command.Open;}
    private static bool BuyRow(InteractionDefinition d){return ((StorageControl.Definition)d).Action==StorageControl.Command.Buy;}
    private int FilledUnits,PriceWas;
    // The price every unit of the main product has; 0 when they differ.
    private int PriceNow(){int price=-1;foreach(List<StockData> g in ShopStorage.Products((ShopDisplay)BulkBin))if(g[0].Name==MainName())price=price<0?g[0].Price:0;return price;}
    private string MainName(){foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key==(Fixture.ProduceCold?"Steak":"Carrot"))return d.Name;return null;}
    // Sold in Buy mode with goods inside: they go to the family inventory.
    private List<GameObject> SoldGoods;private bool BuyWas;
    private void StorageRescue(DateTime now)
    {
     // Both ways an object can go: the script's own Destroy, and the engine deleting it (only Dispose runs).
     SoldGoods=ShopStorage.Items(ManualBin);SoldGoods.AddRange(ShopStorage.Items(BulkBin));BuyWas=LotManager.sIsBuildBuyModeOn;LotManager.sIsBuildBuyModeOn=true;ManualBin.Destroy();Simulator.DestroyObject(BulkBin.ObjectId);ProducePhase="rescue";ProduceAt=now.AddSeconds(4);
    }
    private void StorageRescued(DateTime now)
    {
     LotManager.sIsBuildBuyModeOn=BuyWas;Inventory family=Household.ActiveHousehold.SharedFamilyInventory.Inventory;int kept=0,records=0;foreach(GameObject o in SoldGoods)if(!o.HasBeenDestroyed&&family.Contains(o))kept++;
     ShopFixtures.Tick();foreach(StockData s in Registry.StockAt(Business))if(s.Stored&&!s.Removed&&(s.Parent==ManualBin||s.Parent==BulkBin))records++;
     Log("STORAGE_RESCUE; goods="+SoldGoods.Count+"; family="+kept+"; records="+records);if(SoldGoods.Count<25||kept!=SoldGoods.Count||records>0)ProduceFail("goods of the sold display");foreach(GameObject o in SoldGoods)if(!o.HasBeenDestroyed)o.Destroy();
     ProducePhase="hold";ProduceAt=now.AddSeconds(4);
    }
    // The window's own rules, an article moved in and out by hand, and units kept the way 0.40.18 kept them.
    private void StorageRules(ShopDisplay bin)
    {
     Inventory inside=ShopStorage.Of(bin);Sims3.UI.Hud.IInventory window=bin.InventoryComp.InventoryUIModel as Sims3.UI.Hud.IInventory;int before=ShopStorage.Items(bin).Count;
     IngredientData apple=null;foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key=="Apple")apple=d;
     GameObject bear=GlobalFunctions.CreateObjectOutOfWorld("TeddyBear")as GameObject;Ingredient fruit=Ingredient.Create(apple);Leader.Inventory.TryToAdd(bear);Leader.Inventory.TryToAdd(fruit);
     bool toy=window.CanAddObjectToInventory(bear.ObjectId),food=window.CanAddObjectToInventory(fruit.ObjectId),moved=inside.TryToMove(fruit);ShopFixtures.Refresh(bin);int with=ShopStorage.Items(bin).Count;bool sale=Registry.StockFor(fruit)!=null;
     bool back=Leader.Inventory.TryToMove(fruit);ShopFixtures.Refresh(bin);Log("STORAGE_RULES; toy="+toy+"; food="+food+"; moved="+moved+"; with="+with+"; onSale="+sale+"; back="+back+"; after="+ShopStorage.Items(bin).Count);
     if(toy||!food||!moved||with!=before+1||sale||!back||ShopStorage.Items(bin).Count!=before)ProduceFail("storage rules");
     bear.Destroy();fruit.Destroy();
    }
    private void StorageLegacy(ShopDisplay bin)
    {
     int inside=ShopStorage.Items(bin).Count,sold=0;foreach(StockData s in ShopStorage.Stock(bin))if(s.SoldOut)sold++;IngredientData kind=null;foreach(IngredientData d in IngredientData.IngredientDataList)if(d.Key=="Apple")kind=d;List<StockData> old=new List<StockData>();
     foreach(Slot slot in bin.GetContainmentSlots()){if(old.Count==3)break;Ingredient food=Ingredient.Create(kind);if(!ShopFixtures.Fits(bin,food,slot)||!food.ParentToSlot(bin,slot)){food.Destroy();continue;}food.AddToWorld();StockData s=Market.Mark(Business,food);if(s==null){ProduceFail("legacy mark");return;}s.BulkProduce=true;s.Parent=bin;s.ParentSlot=slot;food.SetHiddenFlags(HiddenFlags.Model);old.Add(s);}
     if(old.Count<3){ProduceFail("legacy units "+old.Count);return;}
     StockData gone=old[2];GameObject o=gone.Display;o.UnParent();o.RemoveFromWorld();gone.Display=null;gone.SoldOut=true;Market.MakeSign(gone);o.Destroy();bool sign=gone.Sign!=null;ShopFixtures.Refresh(bin);
     HiddenFlags plain=ShopStorage.Items(bin)[0].GetHiddenFlags(),moved=old[0].Display==null?HiddenFlags.Model:old[0].Display.GetHiddenFlags();bool ok=sign&&gone.Sign==null&&gone.Stored&&gone.SoldOut&&old[0].Stored&&old[0].Available&&old[1].Available&&moved==plain&&ShopStorage.Items(bin).Count==inside+2&&bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots()).Count==0;
     Log("STORAGE_LEGACY; ok="+ok+"; flags="+moved+"/"+plain+"; states="+gone.Stored+gone.SoldOut+(gone.Sign==null)+old[0].Stored+old[0].Available+old[1].Available+"; sign="+sign+"; inside="+inside+">"+ShopStorage.Items(bin).Count+"; shelf="+bin.GetContainedObjectList<GameObject>(bin.GetContainmentSlots()).Count);if(!ok)ProduceFail("legacy units not moved");
    }
    private void ProduceFail(string why){ProduceWhy+=why+" | ";Log("PRODUCE_FAIL; "+why);}
    private string ProduceState(string tag)
    {
     ShopDisplay bulk=BulkBin as ShopDisplay,manual=ManualBin as ShopDisplay;int units=0,available=0;foreach(StockData s in ShopFixtures.Bulk(bulk)){units++;if(s.Available)available++;}
     string text="tag="+tag+"; bulkUnits="+units+"; bulkAvailable="+available+"; inside="+ShopStorage.Items(bulk).Count+"; pile="+(bulk!=null&&bulk.Pile!=null)+"; look="+(bulk==null?"":bulk.ProduceLook)
      +"; bulkAbastecer="+Offered(bulk,typeof(DisplayControl.Definition),Fill)+"; bulkReponer="+Offered(bulk,typeof(DisplayControl.Definition),Restock)+"; bulkPoner="+Offered(bulk,typeof(DisplayControl.Definition),MarkRow)
      +"; manualInside="+ShopStorage.Items(manual).Count+"; manualShelf="+(manual==null?0:manual.GetContainedObjectList<GameObject>(manual.GetContainmentSlots()).Count)+"; manualPile="+(manual!=null&&manual.Pile!=null);
     Log("PRODUCE_STATE; "+text);return text;
    }
    private void ProduceManual()
    {
     ShopDisplay manual=ManualBin as ShopDisplay;if(manual==null)return;List<IngredientData> kinds=new List<IngredientData>();
     foreach(IngredientData d in IngredientData.IngredientDataList)if(!d.IsAbstract&&d.CanBuyFromStore&&GameUtils.IsInstalled(d.RequiredCodeVersion)&&(ItemTypes.IsOfType(d.Key,"Fruit")||ItemTypes.IsOfType(d.Key,"Vegetable")))kinds.Add(d);
     int k=0;foreach(Slot slot in manual.GetContainmentSlots()){
      for(int tries=0;tries<kinds.Count&&tries<12;tries++){IngredientData d=kinds[(k++)%kinds.Count];Ingredient food=Ingredient.Create(d);if(food==null)continue;bool ok=false;
       try{ok=ShopFixtures.Fits(manual,food,slot)&&food.ParentToSlot(manual,slot);if(ok){food.AddToWorld();F.Owned.Add(food);Goods.Add(food);ManualPlaced++;}}catch(ResetException){throw;}catch(Exception ex){Log("PRODUCE_MANUAL_SLOT_FAIL; "+ex.Message);}
       if(ok)break;food.Destroy();}
     }
     Log("PRODUCE_MANUAL; placed="+ManualPlaced+"; slots="+manual.GetContainmentSlots().Length);if(ManualPlaced<=6)ProduceFail("manual bin took only "+ManualPlaced+" items");
    }
    // 0.39.7: with no money, both "Reponer" rows are greyed out with "Fondos insuficientes."; with the money back, offered.
    private static bool TestRow(InteractionDefinition d,Sim a,GameObject t,out string tip)
    {
     tip=null;System.Reflection.MethodInfo m=d.GetType().GetMethod("Test",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public,null,new Type[]{typeof(Sim),typeof(GameObject),typeof(bool),typeof(GreyedOutTooltipCallback).MakeByRefType()},null);
     if(m==null){tip="<no Test>";return false;}object[] args={a,t,false,null};bool ok=(bool)m.Invoke(d,args);GreyedOutTooltipCallback cb=args[3] as GreyedOutTooltipCallback;tip=cb==null?null:cb();return ok;
    }
    private void NoFunds(ShopDisplay bulk,StockData manualSign)
    {
     Household h=Leader.Household;int funds=h.FamilyFunds;
     try{h.ModifyFamilyFunds(-funds);string tb,tm=null;bool okBulk=TestRow(new DisplayControl.Definition(false,true),Leader,bulk,out tb),okManual=manualSign==null||TestRow(new RestockItem.Definition(manualSign),Leader,manualSign.Sign,out tm);
      Log("PRODUCE_NO_FUNDS; funds="+h.FamilyFunds+"; bulk="+okBulk+"; bulkTip="+(tb??"<none>")+"; manual="+(manualSign==null?"<none>":okManual.ToString())+"; manualTip="+(tm??"<none>"));
      if(okBulk||tb==null)ProduceFail("bulk Reponer not greyed out without funds");if(manualSign!=null&&(okManual||tm==null))ProduceFail("manual Reponer not greyed out without funds");}
     finally{h.ModifyFamilyFunds(funds-h.FamilyFunds);}
     string t2,t3=null;bool back=TestRow(new DisplayControl.Definition(false,true),Leader,bulk,out t2),back2=manualSign==null||TestRow(new RestockItem.Definition(manualSign),Leader,manualSign.Sign,out t3);
     Log("PRODUCE_FUNDS_BACK; funds="+h.FamilyFunds+"; bulk="+back+"; manual="+back2);if(!back)ProduceFail("bulk Reponer not offered with funds back");if(!back2)ProduceFail("manual Reponer not offered with funds back");
    }
    // Owner, after the customers: restock the bulk bin and a manual sign, then empty the bulk bin.
    private int ProduceSends;private bool RegisterWait,BasketWait;private DateTime RegisterUntil,BasketUntil;
    private bool ProducePost(DateTime now)
    {
     ShopDisplay bulk=BulkBin as ShopDisplay;if(bulk==null)return true;if(now<ProduceAt)return false;
     if(ProducePhase=="restock"){
      // Never pull the owner off the register mid-payment (17/12: Reponer queued at the Money stage interrupted
      // the checkout, so the unit stayed unpaid in the basket). Wait up to 4 real minutes for the register.
      // Units still in a basket can be neither restocked nor released: let every shopper go and pay first (6 min max).
      if(!BasketWait){BasketWait=true;BasketUntil=now.AddMinutes(6);foreach(BusinessSession ss in Market.Sessions)foreach(VisitData vv in ss.Customers){CustomerBrain cb=CustomerBehaviour.Brain(vv);if(cb!=null&&!cb.WantsToLeave)cb.WantsToLeave=true;}Log("PRODUCE_WAIT_BASKETS");}
      if(now<BasketUntil){bool held=false;if(Business!=null)foreach(StockData s in Registry.StockAt(Business))if(ShopFixtures.InBasket(s)){held=true;break;}if(held){ProduceAt=now.AddSeconds(2);return false;}}
      InteractionInstance cur=Leader==null?null:Leader.InteractionQueue.GetCurrentInteraction();
      if(cur!=null&&cur.GetType().FullName.Contains("Checkout")&&(!RegisterWait||now<RegisterUntil)){if(!RegisterWait){RegisterWait=true;RegisterUntil=now.AddMinutes(4);Log("PRODUCE_WAIT_REGISTER");}ProduceAt=now.AddSeconds(2);return false;}
      BulkSold=0;ManualSold=0;SoldBulk.Clear();SoldManual.Clear();StockData manualSign=null;foreach(StockData s in ShopFixtures.Bulk(bulk))if(s.SoldOut){BulkSold++;SoldBulk.Add(s);}
      if(Business!=null)foreach(StockData s in Registry.StockAt(Business))if(s.SoldOut&&!s.BulkProduce&&s.Parent==ManualBin){ManualSold++;SoldManual.Add(s);if(manualSign==null&&s.Sign!=null&&!s.Sign.HasBeenDestroyed)manualSign=s;}
      ProduceState("sold");Log("PRODUCE_SOLD; bulk="+BulkSold+"; manual="+ManualSold);if(BulkSold==0)ProduceFail("no customer bought from the bulk bin");
      try{Leader.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}
      NoFunds(bulk,manualSign);
      if(BulkSold>0&&!Click(Leader,bulk,typeof(DisplayControl.Definition),"reponer_mostrador",Restock))ProduceFail("Reponer not offered on the bulk bin with "+BulkSold+" sold");
      if(manualSign!=null&&!Click(Leader,manualSign.Sign,typeof(RestockItem.Definition),"reponer_manual"))ProduceFail("Reponer not offered on the manual sold-out sign");
      F.AimAt(bulk,"produce_restock");ShotUntil=now.AddSeconds(30);ProducePhase="restock_wait";ProduceDeadline=now.AddSeconds(900);ProduceAt=now.AddSeconds(3);return false;
     }
     if(ProducePhase=="restock_wait"){
      // Each sold unit counts as restocked once it has been seen refilled: customers keep buying, so the bin may never be full at one moment.
      SoldBulk.RemoveAll(delegate(StockData s){return s.Removed||!s.SoldOut;});SoldManual.RemoveAll(delegate(StockData s){return s.Removed||!s.SoldOut;});int bulkLeft=SoldBulk.Count,manualLeft=SoldManual.Count;
      bool waiting=(BulkSold>0&&bulkLeft>0)||(ManualSold>0&&manualLeft>=ManualSold);if(waiting&&now<ProduceDeadline){ProduceAt=now.AddSeconds(2);return false;}
      BulkRestocked=BulkSold-bulkLeft;ManualRestocked=ManualSold-manualLeft;Log("PRODUCE_RESTOCK; bulk="+BulkRestocked+"/"+BulkSold+"; manual="+ManualRestocked+"/"+ManualSold+"; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));
      if(BulkSold>0&&bulkLeft>0)ProduceFail("bulk bin not restocked ("+bulkLeft+" left)");if(ManualSold>0&&manualLeft>=ManualSold)ProduceFail("manual sign not restocked");
      ProduceState("restocked");F.AimAt(bulk,"produce_restocked");ShotUntil=now.AddSeconds(8);ProducePhase="empty";ProduceAt=now.AddSeconds(6);return false;
     }
     if(ProducePhase=="empty"){
      // Every remaining unit leaves the bin the way TakeForBasket takes it (unparent, out of world, sold-out sign).
      int taken=0;foreach(StockData s in ShopFixtures.Bulk(bulk))if(TakeUnit(s))taken++;foreach(GameObject loose in ShopStorage.Items(bulk)){ShopStorage.Of(bulk).TryToRemove(loose);loose.Destroy();}
      ShopFixtures.Refresh(bulk);Log("PRODUCE_EMPTIED; taken="+taken);ProducePhase="empty_check";ProduceAt=now.AddSeconds(3);return false;
     }
     if(ProducePhase=="empty_check"){
      ProduceState("empty");int left=ShopStorage.Items(bulk).Count;bool abastecer=Offered(bulk,typeof(DisplayControl.Definition),Fill);Log("PRODUCE_RELEASED; bulkLeft="+left+"; abastecer="+abastecer+"; pile="+(bulk.Pile!=null));
      if(left!=0)ProduceFail("empty bulk bin kept "+left+" units");if(!abastecer)ProduceFail("Abastecer not offered on the emptied bin");if(bulk.Pile!=null)ProduceFail("the emptied bin still looks full");
      F.AimAt(bulk,"produce_empty");ShotUntil=now.AddSeconds(10);ProducePhase="staff_setup";ProduceAt=now.AddSeconds(8);return false;
     }
     // 0.39.4: a restock employee, on his own, restocks two bulk units, a hand-placed ingredient and an ingredient on a
     // refrigerated display (before 0.39.4 staff never restocked ingredients, and nobody could on a refrigerated display).
     if(ProducePhase=="rescue"){StorageRescued(now);return false;}
     if(ProducePhase=="staff_setup")return StaffSetup(now,bulk);
     if(ProducePhase=="staff_wait")return StaffWait(now,bulk);
     return true;
    }
    private ulong StaffId;private GameObject Chill;private readonly List<StockData> StaffSold=new List<StockData>();private int StaffBulkSold;private DateTime NextStaffTick;
    private bool StaffRestocked=false;
    // Takes a unit the way TakeForBasket does (unparent, out of world, sold-out sign) and drops the object.
    private static bool TakeUnit(StockData s){if(s==null||!s.Available)return false;GameObject o=s.Display;if(s.Stored){if(!ShopStorage.Take(s))return false;s.Display=null;s.SoldOut=true;o.Destroy();return true;}GameObject parent=o.Parent as GameObject;Slot at=Slot.None;if(parent!=null)foreach(Slot slot in parent.GetContainmentSlots())if(parent.GetContainedObject(slot)==o)at=slot;s.Parent=parent;s.ParentSlot=at;s.Position=o.Position;s.Forward=o.ForwardVector;o.UnParent();o.RemoveFromWorld();s.Display=null;s.SoldOut=true;Market.MakeSign(s);o.Destroy();return s.Sign!=null;}
    // 0.40.19: a sold seed cannot be bought wholesale; it is replaced by one from the family inventory.
    private readonly List<GameObject> SeedSupply=new List<GameObject>();private int SeedCount;
    private void SeedSetup(ShopDisplay bulk,ShopDisplay chill)
    {
     IngredientData kind=null;foreach(IngredientData d in IngredientData.GetSeeds())if(d!=null&&!d.IsAbstract&&!d.IsMushrooms&&GameUtils.IsInstalled(d.RequiredCodeVersion)){kind=d;break;}
     if(kind==null){ProduceFail("seed: none");return;}
     Ingredient shelf=Ingredient.Create(kind,Sims3.Gameplay.Objects.Quality.Neutral,true,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed),inside=Ingredient.Create(kind,Sims3.Gameplay.Objects.Quality.Neutral,true,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed);StockData a=null,b=null;string at="none";
     foreach(ShopDisplay place in new[]{ManualBin as ShopDisplay,chill}){if(place==null||a!=null)continue;foreach(Slot slot in place.GetContainmentSlots())if(place.GetContainedObject(slot)==null&&ShopFixtures.Fits(place,shelf,slot)&&shelf.ParentToSlot(place,slot)){shelf.AddToWorld();a=Market.Mark(Business,shelf);at=place.GetType().Name;break;}}
     if(ShopStorage.Of(bulk).TryToAdd(inside)){ShopStorage.MarkAll(bulk,Business);b=Registry.StockFor(inside);}
     bool ta=TakeUnit(a),tb=TakeUnit(b);if(ta)StaffSold.Add(a);if(tb)StaffSold.Add(b);
     bool before=ta&&BusinessSession.CanRestock(a,null)||tb&&BusinessSession.CanRestock(b,null);
     for(int i=0;i<2;i++){Ingredient more=Ingredient.Create(kind,Sims3.Gameplay.Objects.Quality.Neutral,true,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed);if(Leader.Household.SharedFamilyInventory.Inventory.TryToAdd(more))SeedSupply.Add(more);}SeedCount=SeedSupply.Count;
     bool after=ta&&BusinessSession.CanRestock(a,null)&&tb&&BusinessSession.CanRestock(b,null);
     Log("PRODUCE_SEED; name="+(a==null?"-":a.Name)+"; at="+at+"; shelf="+ta+"; stored="+tb+"; without="+before+"; with="+after+"; supply="+SeedSupply.Count);
     if(!ta||!tb||before||!after||SeedCount!=2)ProduceFail("seed setup");
     // A harvested unit (perfect) of each sold ingredient goes back before anything is bought.
     List<string> named=new List<string>();foreach(StockData s in StaffSold)if(s!=a&&s!=b)named.Add(s.Name);foreach(StockData s in ShopFixtures.Bulk(bulk))if(s.SoldOut&&s!=b){named.Add(s.Name);break;}
     foreach(string name in named){IngredientData d=ShopFixtures.IngredientNamed(name);Ingredient more=d==null?null:Ingredient.Create(d,Sims3.Gameplay.Objects.Quality.Perfect,false,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed);if(more!=null&&Leader.Household.SharedFamilyInventory.Inventory.TryToAdd(more))SeedSupply.Add(more);}
     Log("PRODUCE_HARVEST; supply="+(SeedSupply.Count-SeedCount)+"/"+named.Count+"; expenses="+Business.StockExpenses);if(SeedSupply.Count-SeedCount!=named.Count)ProduceFail("harvest setup");
     // Plenty of it, so the shelves still find some after the stands took theirs.
     foreach(string name in named)for(int i=0;i<20;i++){Ingredient more=Ingredient.Create(ShopFixtures.IngredientNamed(name),Sims3.Gameplay.Objects.Quality.Perfect,false,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed);if(more!=null)Leader.Household.SharedFamilyInventory.Inventory.TryToAdd(more);}
    }
    private bool StaffSetup(DateTime now,ShopDisplay bulk)
    {
     ProducePhase="hold";IngredientData veg=null;foreach(IngredientData d in IngredientData.IngredientDataList)if(!d.IsAbstract&&d.CanBuyFromStore&&GameUtils.IsInstalled(d.RequiredCodeVersion)&&ItemTypes.IsOfType(d.Key,"Vegetable")){veg=d;break;}
     if(veg==null||Business==null){ProduceFail("staff: no vegetable");return false;}
     Dictionary<IngredientData,int> order=new Dictionary<IngredientData,int>();order[veg]=6;int filled=ShopStorage.Buy(bulk,Business,order);ShopStorage.MarkAll(bulk,Business);if(filled<3){ProduceFail("staff: refill gave "+filled);return false;}
     Chill=Put(Create(new ResourceKey(0xE6B9B62C776E6C61,0x319E4F1D,0),"produce_chill"),At(0,2.4f),Fw,"produce_chill");ShopDisplay chill=Chill as ShopDisplay;StockData chilled=null;
     if(chill==null||!(chill is RefrigeratedDisplay)){ProduceFail("staff: refrigerated display "+(Chill==null?"missing":Chill.GetType().Name));return false;}
     foreach(Slot slot in chill.GetContainmentSlots()){Ingredient food=Ingredient.Create(veg,Sims3.Gameplay.Objects.Quality.Perfect,false,Sims3.Gameplay.Objects.Gardening.PlayerDisclosure.Exposed);if(food==null)break;bool ok=false;try{ok=ShopFixtures.Fits(chill,food,slot)&&food.ParentToSlot(chill,slot);if(ok){food.AddToWorld();F.Owned.Add(food);chilled=Market.Mark(Business,food);}}catch(ResetException){throw;}catch(Exception ex){Log("PRODUCE_STAFF_CHILL_FAIL; "+ex.Message);}if(ok)break;food.Destroy();}
     if(chilled==null){ProduceFail("staff: no ingredient on the refrigerated display");return false;}
     StockData manual=null;foreach(StockData s in Registry.StockAt(Business))if(s.Available&&s.Parent==ManualBin){manual=s;break;}
     if(manual==null){foreach(StockData s in Registry.StockAt(Business))if(s.Available&&!s.BulkProduce&&s.Display!=null&&s.Display.Parent==ManualBin&&ShopFixtures.IsIngredient(s)){manual=s;break;}}
     int bulkTaken=0;foreach(StockData s in ShopFixtures.Bulk(bulk))if(bulkTaken<2&&TakeUnit(s))bulkTaken++;StaffBulkSold=bulkTaken;
     if(manual!=null&&TakeUnit(manual))StaffSold.Add(manual);else ProduceFail("staff: no hand-placed ingredient to sell");
     if(TakeUnit(chilled))StaffSold.Add(chilled);else ProduceFail("staff: chilled unit not taken");
     SeedSetup(bulk,chill);
     ShopFixtures.Refresh(bulk);
     string wholesale="";foreach(StockData s in StaffSold)wholesale+=s.Name+"="+ShopFixtures.Wholesale(s)+"/food="+FoodRestock.Applies(s)+" ";foreach(StockData s in ShopFixtures.Bulk(bulk))if(s.SoldOut){wholesale+="bulk:"+s.Name+"="+ShopFixtures.Wholesale(s)+" ";break;}
     Log("PRODUCE_STAFF_SOLD; bulk="+bulkTaken+"; others="+StaffSold.Count+"; wholesale="+wholesale);
     // The bench town may have no free residential lot for new staff: hire one of this run's customers (one who left first).
     foreach(bool gone in new[]{true,false})if(StaffId==0)foreach(SimDescription d in Customers){if(d==null||d.CreatedSim==null||d.CreatedSim.HasBeenDestroyed||(d.CreatedSim.LotCurrent!=Lot)!=gone)continue;bool ok=false;try{Sims3.Gameplay.Socializing.Relationship rel=Sims3.Gameplay.Socializing.Relationship.Get(Leader,d.CreatedSim,true);if(rel!=null)rel.LTR.SetLiking(60f);ok=Market.Hire(Business,d);}catch(ResetException){throw;}catch(Exception ex){Log("PRODUCE_STAFF_HIRE_ERROR; "+ex.Message);}Log("PRODUCE_STAFF_HIRE; sim="+d.FullName+"; ok="+ok);if(ok){StaffId=d.SimDescriptionId;break;}}
     StaffData hired=StaffId==0?null:Business.Employee(StaffId);if(hired==null){ProduceFail("staff: nobody could be hired");return false;}
     hired.Job=StaffJob.Restock;hired.Unassigned=false;hired.HourlyWage=Math.Max(hired.HourlyWage,Market.FairWage(SimDescription.Find(StaffId))*2+1);
     if(!Business.Open)Market.SetOpen(Business,true);int called=Market.CallStaff(Business);
     BusinessSession session=Market.Session(Business,false);Log("PRODUCE_STAFF_HIRED; hired="+StaffId+"; called="+called+"; open="+Business.Open+"; severity="+(session==null?-1:BusinessManagers.Severity(session,StaffJob.Restock)));
     F.AimAt(bulk,"produce_staff");ShotUntil=now.AddSeconds(20);ProducePhase="staff_wait";ProduceDeadline=now.AddMinutes(20);ProduceAt=now.AddSeconds(3);return false;
    }
    private bool StaffWait(DateTime now,ShopDisplay bulk)
    {
     int bulkLeft=0;foreach(StockData s in ShopFixtures.Bulk(bulk))if(s.SoldOut&&!ShopFixtures.InBasket(s))bulkLeft++;int left=0;foreach(StockData s in StaffSold)if(s.SoldOut&&!s.Removed)left++;
     StaffData se=Business.Employee(StaffId);SimDescription sd=SimDescription.Find(StaffId);Sim ss=sd==null?null:sd.CreatedSim;string staff=(se==null?"gone":se.Job+(se.OnBreak?"/break":"")+(se.SentHome?"/home":"")+(se.Quit?"/quit":""))+(ss==null?"@none":ss.LotCurrent==Lot?"@lot":"@street")+"("+(ss==null||ss.CurrentInteraction==null?"idle":ss.CurrentInteraction.GetType().Name)+")";
     if(now>=NextStaffTick){NextStaffTick=now.AddSeconds(10);Log("PRODUCE_STAFF_TICK; bulkLeft="+bulkLeft+"; othersLeft="+left+"; staff="+staff);}
     if((bulkLeft>0||left>0)&&now<ProduceDeadline){ProduceAt=now.AddSeconds(2);return false;}
     StaffRestocked=bulkLeft==0&&left==0;Log("PRODUCE_STAFF_RESTOCK; ok="+StaffRestocked+"; bulkLeft="+bulkLeft+"/"+StaffBulkSold+"; othersLeft="+left+"/"+StaffSold.Count+"; staff="+staff);
     int seeds=0;foreach(GameObject o in SeedSupply)if(o!=null&&!o.HasBeenDestroyed&&Registry.StockFor(o)!=null)seeds++;Log("PRODUCE_SEED_DONE; used="+seeds+"/"+SeedSupply.Count+"; expenses="+Business.StockExpenses);if(seeds<SeedCount)ProduceFail("seeds restocked "+seeds);
     foreach(StockData s in StaffSold){Ingredient o=s.Display as Ingredient;if(o==null)continue;bool seed=Sims3.Gameplay.Objects.Gardening.PlantHelper.IsSeed(o);Log("PRODUCE_HARVEST_USED; name="+s.Name+"; stored="+s.Stored+"; seed="+seed+"; quality="+o.GetQuality()+"; value="+s.Value+"/"+o.Value+"; bought="+s.BoughtWholesale);if(!seed&&o.GetQuality()!=Sims3.Gameplay.Objects.Quality.Perfect||s.Value!=Math.Max(1,o.Value)||s.BoughtWholesale)ProduceFail("harvest not used for "+s.Name);}
     if(!StaffRestocked)ProduceFail("staff did not restock (bulk "+bulkLeft+", others "+left+")");
     ProduceState("staff_restocked");F.AimAt(Chill??(GameObject)bulk,"produce_staff_done");ShotUntil=now.AddSeconds(10);StorageRescue(now);return false;
    }

    private bool IsSalon{get{return Mode=="salon"||Mode=="hired_salon";}}
    private bool Hiring{get{return Mode=="employees"||Mode=="hired_salon";}}
    private Staffing Staff;
    // TS2: an employee whose needs do not recover on break goes home; a customer left waiting
    // at the register with no cashier on duty gives up (not a checkout failure).
    private bool CashierWorking(){if(Staff==null||Business==null)return true;foreach(ulong id in Staff.Hired){StaffData e=Business.Employee(id);Sim s=Staff.Live(id);if(e!=null&&!e.Unassigned&&e.Job==StaffJob.Cashier&&!e.OnBreak&&!e.SentHome&&!e.Quit&&s!=null&&s.LotCurrent==Lot)return true;}return false;}
    private bool Fail(string why){Failed=true;R.Ok=false;R.Detail+="shop="+why+"; ";Log("SHOP_FAIL; "+why);return true;}
    private static string Name(ulong id){SimDescription d=SimDescription.Find(id);return d==null?id.ToString():d.FullName;}
    private Vector3 At(float u,float v){return C+Rt*u+Fw*v;}
    private GameObject Put(GameObject o,Vector3 at,Vector3 fwd,string what)
    {
     if(o==null){Log("SHOP_OBJECT_FAIL; what="+what);return null;}F.Owned.Add(o);o.SetForward(fwd);
     if(!GlobalFunctions.PlaceAtGoodLocation(o,new World.FindGoodLocationParams(at),false)){Log("SHOP_PLACE_FAIL; what="+what);return null;}
     o.SetForward(fwd);o.AddToWorld();
     Log("SHOP_OBJECT; what="+what+"; type="+o.GetType().Name+"; id="+o.ObjectId+"; position="+o.Position+"; onLot="+(o.LotCurrent==Lot));return o;
    }
    private GameObject Create(ResourceKey key,string what)
    {try{return GlobalFunctions.CreateObjectOutOfWorld(key)as GameObject;}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_OBJECT_FAIL; what="+what+"; "+ex.Message);return null;}}
    private GameObject Good(string[] names,ref int next)
    {
     for(int k=0;k<names.Length;k++){string n=names[(next+k)%names.Length];if(BadNames.Contains(n))continue;GameObject o=null;
      try{o=GlobalFunctions.CreateObjectOutOfWorld(n)as GameObject;}catch(ResetException){throw;}catch(Exception){}
      if(o==null||o is FailureObject){if(o!=null)o.Destroy();BadNames.Add(n);Log("SHOP_GOOD_UNKNOWN; name="+n);continue;}next=next+k+1;return o;}
     return null;
    }
    public bool Build()
    {
     Leader=Sim.ActiveActor;if(Leader==null)return Fail("no active Sim");sRestaurant=true;OwnedStart=F.Owned.Count;Rested(Leader);
     Lot home=Leader.LotHome;Vector3 origin=home!=null?home.GetCenterPosition():Leader.Position;Lot best=null;float bestScore=float.MaxValue;
     foreach(object o in LotManager.AllLots){
      Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsCommunityLot)continue;
      Vector3 c,f,r;float hf,hr;Service.Frame(l,out c,out f,out r,out hf,out hr);bool free=ClothingCommunity.Unowned(l)&&Registry.At(l)==null;
      if(!free)continue;float score=(c-origin).Length()+(hf>=7f&&hr>=7f?0:10000);if(score<bestScore){bestScore=score;best=l;}
     }
     if(IsOwned||Mode=="ticket"){best=home;if(home==null)return Fail("home lot unavailable");
      // The disposable copy may already hold a business on the home lot (an earlier bench run): retire it first.
      BusinessData old=Registry.At(home);if(old!=null){Market.Unregister(old);Log("SHOP_HOME_BUSINESS_RETIRED; kind="+old.Kind);}
      // Keep it a pure shop: the bench podium on the home lot would add a dining service.
      F.RetireKitchen(Mode);}
     if(best==null)return Fail("no unowned community lot");
     Lot=best;Service.Frame(Lot,out C,out Fw,out Rt,out HF,out HR);Cardinal(ref Fw,ref Rt);
     Log("SHOP_LOT; lot="+Lot.LotId+"; name="+Lot.Name+"; center="+C+"; front="+Fw+"; halfDepth="+HF+"; halfWidth="+HR+"; hour="+SimClock.Hours24);
     float back=Math.Min(HF-2.5f,4f),side=Math.Min(HR-2f,3.5f);
     // Counter with the OFB register on top; the cashier works behind it (TS2 register).
     // shop/clothing use the mod's own club counter; owned uses a base-game counter, so both are covered.
     if(IsOwned&&!IsSalon){int n=0;GameObject basic=Good(new string[]{"counterBaseCountry","counterBaseMission","counterBaseContemporary","counterBaseModern","counterBaseTraditional"},ref n);if(basic is Sims3.Gameplay.Objects.Counters.Counter)Counter=Put(basic,At(0,-back),Fw,"counter_base");else if(basic!=null)basic.Destroy();}
     if(!IsSalon&&Mode!="ticket"&&Counter==null)Counter=Put(Create(new ResourceKey(0x12844A795B5E3D92,0x319E4F1D,0),"counter"),At(0,-back),Fw,"counter");
     if(Counter!=null){
      GameObject reg=Create(new ResourceKey(0xCA216BABA0CF1E4D,0x319E4F1D,0),"register");
      if(reg!=null){F.Owned.Add(reg);reg.AddToWorld();
       // The counter's top surface slot (where Buy mode drops a register), not a deco slot.
       Sims3.Gameplay.Objects.Counters.Counter top=Counter as Sims3.Gameplay.Objects.Counters.Counter;
       List<Slot> order=new List<Slot>();if(top!=null)order.Add(top.MapSlot(Sims3.Gameplay.Objects.Counters.Cabinetry.kContainmentSlotCenterBase));order.AddRange(Counter.GetContainmentSlots());
       foreach(Slot s in order){if(s==Slot.None||Counter.GetContainedObject(s)!=null)continue;try{if(reg.ParentToSlot(Counter,s)&&reg.Parent==Counter){Log("SHOP_REGISTER; slot="+s+"; type="+reg.GetType().Name);break;}}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_REGISTER_SLOT_FAIL; slot="+s+"; "+ex.Message);}}
       Register=reg.Parent==Counter?reg as BusinessRegister:null;}
     }
     // Two shelves of ordinary base-game goods in their display slots.
     if(Mode=="produce"){BulkBin=Put(Create(new ResourceKey(Fixture.ProduceCold?ShopFixtures.PoleAir:ShopFixtures.VeggiStuf,0x319E4F1D,0),"produce_bulk"),At(-side,0.5f),Fw,"produce_bulk");ManualBin=Put(Create(new ResourceKey(ShopFixtures.GazeEase,0x319E4F1D,0),"produce_manual"),At(side,0.5f),Fw,"produce_manual");
      if(BulkBin==null||ManualBin==null)return Fail("produce bins bulk="+(BulkBin!=null)+"; manual="+(ManualBin!=null));Shelves.Add(BulkBin);Shelves.Add(ManualBin);ProduceManual();}
     else if(Mode=="shop"||IsOwned&&!IsSalon)foreach(float u in new float[]{-side,side}){GameObject sh=Put(Create(new ResourceKey(0xB364C9DA9ED65730,0x319E4F1D,0),"shelf"),At(u,0.5f),Fw,"shelf");if(sh!=null)Shelves.Add(sh);}
     string[] goods={"SculptureVaseDaffodil","TeddyBear","SculptureVaseOrchid","ToyBlocks","SculptureVaseSunflower","RubberDucky","SculptureTableCowPlant","ToyCar","BookGeneral"};int next=0;
     if(Mode!="produce")foreach(GameObject sh in Shelves){int n=0;
      foreach(Slot s in sh.GetContainmentSlots()){
       if(n>=3)break;if(sh.GetContainedObject(s)!=null)continue;GameObject g=Good(goods,ref next);if(g==null)break;F.Owned.Add(g);g.AddToWorld();bool ok=false;
       try{ok=g.ParentToSlot(sh,s)&&g.Parent==sh;}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_GOOD_SLOT_FAIL; "+ex.Message);}
       if(ok){Goods.Add(g);n++;Log("SHOP_GOOD; type="+g.GetType().Name+"; id="+g.ObjectId+"; shelf="+sh.ObjectId+"; slot="+s);}else{F.Owned.Remove(g);g.Destroy();}
      }
     }
     // TS2 clothing: racks of outfits, a dressing booth to try them on, then the register.
     if(Mode=="clothing"){
      ulong[] racks={0x989B2F9797586185,0xD7101B81F3F76088,0x5C752135784E3D00};float[] us={-side,side,-side*0.4f};float[] vs={0.8f,0.8f,2.2f};
      for(int i=0;i<racks.Length;i++){GameObject g=Put(Create(new ResourceKey(racks[i],0x319E4F1D,0),"rack"),At(us[i],vs[i]),Fw,"rack");if(g!=null)Goods.Add(g);}
      // Away from the counter: the booth's entry clearance must not cover the cashier's working spot.
      Booth=Put(Create(new ResourceKey(0x642CAF73AFC35DC3,0x319E4F1D,0),"booth"),At(side*0.4f,3.6f),-Fw,"booth");
     }
     // TS2 salon: one stylist per chair; the customer pays at the chair.
     if(IsSalon)foreach(float u in new float[]{-side*0.5f,side*0.5f}){GameObject g=Put(Create(new ResourceKey(0x995D9FDEBD1690B5,0x319E4F1D,0),"salon_chair"),At(u,-0.5f),Fw,"salon_chair");if(g!=null)Goods.Add(g);}
     if(IsOwned){
      Sign=Put(Create(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),"sign"),At(side*0.5f,Math.Min(HF-1.5f,4.5f)),Fw,"sign");
      if(IsSalon&&(Goods.Count<1||Sign==null))return Fail("objects chairs="+Goods.Count+"; sign="+(Sign!=null));
      if(!IsSalon&&(Counter==null||Register==null||Goods.Count<3||Sign==null))return Fail("objects counter="+(Counter!=null)+"; register="+(Register!=null)+"; goods="+Goods.Count+"; sign="+(Sign!=null));
      // Same call BusinessUI makes after the player confirms "register a business" on the home lot.
      Business=Market.Create(Leader,Lot,IsSalon?BusinessKind.Salon:BusinessKind.Retail,IsSalon?"Peluqueria del banco":"Tienda del banco");if(Business==null)return Fail("Market.Create refused the home lot");
      RevenueBefore=Business.Revenue;OwnerFunds=Leader.Household==null?0:Leader.Household.FamilyFunds;
      Log("SHOP_OWNED_CREATED; lot="+Lot.LotId+"; open="+Business.Open+"; home="+Market.IsHomeBusiness(Business)+"; funds="+OwnerFunds);
      foreach(GameObject o in Lot.GetObjects<GameObject>()){if(o==null||F.Owned.Contains(o)||!(o is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantHostStand||Mode=="employees"&&o is Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair))continue;Log("SHOP_BASE_REMOVED; type="+o.GetType().Name+"; id="+o.ObjectId);o.Destroy();}
      if(Hiring){Staff=new Staffing(F,Business,Leader,Sign,Lot,Mode=="employees"?new StaffJob[]{StaffJob.Cashier,StaffJob.Sales,StaffJob.Restock}:new StaffJob[]{StaffJob.Stylist,StaffJob.Stylist});if(!Staff.Hire(home,C))return Fail(Staff.Why);}
     }
     // Electrón-Ticket venue: the owner's home lot, a ticket machine and the open/closed sign (TS2 ticket venue).
     if(Mode=="ticket"){
      Sign=Put(Create(new ResourceKey(0x6CE7931D3AFF64DF,0x319E4F1D,0),"sign"),At(side*0.5f,Math.Min(HF-1.5f,4.5f)),Fw,"sign");
      Machine=Put(Create(new ResourceKey(0x835C74CFB56E28DB,0x319E4F1D,0),"ticket_machine"),At(-side*0.5f,Math.Min(HF-2f,3.5f)),Fw,"ticket_machine");
      if(Sign==null||Machine==null)return Fail("objects sign="+(Sign!=null)+"; machine="+(Machine!=null));
      Business=Market.Create(Leader,Lot,BusinessKind.Venue,"Recinto del banco");if(Business==null)return Fail("Market.Create refused the home lot");
      RevenueBefore=Business.Revenue;OwnerFunds=Leader.Household==null?0:Leader.Household.FamilyFunds;
      Log("SHOP_TICKET_CREATED; lot="+Lot.LotId+"; open="+Business.Open+"; admission="+Business.AdmissionEnabled+"; funds="+OwnerFunds);
     }
     // Pet shop (Pets EP): the TS2 cat and dog displays with a live display pet, sold at the register.
     if(Mode=="pets"){foreach(ulong k in new ulong[]{0x16C069EE5AF6AB51UL,0xD71A2486CC90E18FUL}){GameObject g=Put(Create(new ResourceKey(k,0x319E4F1D,0x48000000),"pet_display"),At(Goods.Count==0?-side:side,0.5f),-Fw,"pet_display");if(g!=null)Goods.Add(g);}
      if(Counter==null||Register==null||Goods.Count<1)return Fail("objects counter="+(Counter!=null)+"; register="+(Register!=null)+"; displays="+Goods.Count);}
     if(Mode=="shop"&&(Counter==null||Register==null||Goods.Count<3))return Fail("objects counter="+(Counter!=null)+"; register="+(Register!=null)+"; goods="+Goods.Count);
     if(Mode=="clothing"&&(Counter==null||Register==null||Goods.Count<2||Booth==null))return Fail("objects counter="+(Counter!=null)+"; register="+(Register!=null)+"; racks="+Goods.Count+"; booth="+(Booth!=null));
     if(IsSalon&&Goods.Count<1)return Fail("objects chairs="+Goods.Count);
     {List<KeyValuePair<string,GameObject>> reach=new List<KeyValuePair<string,GameObject>>();
      if(Counter!=null)reach.Add(new KeyValuePair<string,GameObject>("!counter",Counter));foreach(GameObject sh in Shelves)reach.Add(new KeyValuePair<string,GameObject>("shelf",sh));
      foreach(GameObject g in Goods)if(!Shelves.Contains(g.Parent as GameObject))reach.Add(new KeyValuePair<string,GameObject>(g is SalonChair?"!salon_chair":g.GetType().Name,g));
      if(Booth!=null)reach.Add(new KeyValuePair<string,GameObject>("!booth",Booth));if(Machine!=null)reach.Add(new KeyValuePair<string,GameObject>("!ticket_machine",Machine));if(Sign!=null)reach.Add(new KeyValuePair<string,GameObject>("sign",Sign));
      string blocked;if(!F.Reach(Leader,Lot,reach,out blocked))return Fail("unreachable objects: "+blocked);}
     // NPC shoppers are separate neighbours, as in TS2: Elena with her daughter Sofia, Marco and
     // Tomas each in their own household and home lot. One household for all four made TS3 take
     // the whole family along (FollowerMeetUpAtPoint) whenever one of them drove home, dropping a
     // basket mid-purchase. The households are created once and serve every business scenario of
     // the run: a new one per scenario used up the free lots (0.36.23 bench).
     bool night=SimClock.Hours24>=20||SimClock.Hours24<7;
     string[] names={"Elena","Sofia","Marco","Tomas"};CASAgeGenderFlags[] ages={CASAgeGenderFlags.Adult,CASAgeGenderFlags.Child,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Elder};
     CASAgeGenderFlags[] genders={CASAgeGenderFlags.Female,CASAgeGenderFlags.Female,CASAgeGenderFlags.Male,CASAgeGenderFlags.Male};int[] after={5,30,55,80};int[] family={0,0,1,2};
     bool reused=sShoppers!=null&&sShoppers.Count==3;if(reused)foreach(Household k in sShoppers)if(k==null||k.LotHome==null)reused=false;
     if(!reused){
      sShoppers=new List<Household>();List<Lot> taken=new List<Lot>();
      for(int f=0;f<3;f++){
       Lot res=null;float rd=float.MaxValue;
       foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l.Household!=null||l==home||taken.Contains(l))continue;float d=(l.GetCenterPosition()-C).Length();if(d<rd){rd=d;res=l;}}
       Household k=Household.Create();k.SetName("OFB Bench Shoppers "+(f+1));
       for(int i=0;i<names.Length;i++){if(family[i]!=f)continue;SimDescription d=Genetics.MakeSim(ages[i],genders[i],GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null){Log("SHOP_NPC_FAIL; "+names[i]);continue;}d.FirstName=names[i];d.LastName="Shopper";k.Add(d);}
       if(res!=null){taken.Add(res);try{res.MoveIn(k);}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_MOVEIN_FAIL; "+ex.Message);}}else Log("SHOP_MOVEIN_FAIL; no free residential lot");
       try{k.ModifyFamilyFunds(20000);}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_FUNDS_FAIL; "+ex.Message);}
       sShoppers.Add(k);
      }
     }
     ShopperHome=sShoppers[0].LotHome;
     for(int i=0;i<names.Length;i++){SimDescription d=null;foreach(SimDescription m in sShoppers[family[i]].AllSimDescriptions)if(m.FirstName==names[i])d=m;if(d==null){Log("SHOP_NPC_FAIL; "+names[i]);continue;}
      // No free residential lot in the test world: a homeless household cannot be instantiated (NRE in
      // SimDescription.Instantiate); an existing resident of the world shops in its place.
      if(d.Household==null||d.Household.LotHome==null||!d.IsValidDescription){SimDescription t=Townie(home);if(t==null){Log("SHOP_NPC_SKIP; sim="+d.FullName+"; homeless, no resident to replace");continue;}Log("SHOP_NPC_RESIDENT; for="+d.FullName+"; sim="+t.FullName+"; home="+t.Household.LotHome.LotId);d=t;}
      if(!(night&&ages[i]==CASAgeGenderFlags.Child)){Customers.Add(d);AdmitAfter.Add(after[i]);AdmittedAt.Add(DateTime.MinValue);}}
     try{if(Leader.Household!=null&&Leader.Household.FamilyFunds<3000)Leader.Household.ModifyFamilyFunds(3000);}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_FUNDS_FAIL; "+ex.Message);}
     string homes="";foreach(Household k in sShoppers)homes+=(k.LotHome==null?0:k.LotHome.LotId)+"/"+k.NumMembers+" ";
     Log("SHOP_NPC_HOUSEHOLD; homes="+homes+"; reused="+reused+"; customers="+Customers.Count+"; night="+night);
     Teleport(Leader,At(0,-back+2.6f));
     // The mod adds its rows to new shelves, signs and machines on its next tick: the owner
     // starts a few seconds after the build, as a player would.
     Wide("built");BusinessDeadline=DateTime.UtcNow.AddSeconds(120);StaffDeadline=DateTime.UtcNow.AddSeconds(300);NextStaffLog=DateTime.UtcNow;OwnerAt=DateTime.UtcNow.AddSeconds(5);
     return true;
    }
    private void Teleport(Sim s,Vector3 want)
    {
     if(s==null||s.HasBeenDestroyed)return;try{s.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}
     Vector3 pos=want,fw;World.FindGoodLocationParams p=new World.FindGoodLocationParams(want);GlobalFunctions.FindGoodLocation(s,p,out pos,out fw);
     s.SetPosition(pos);s.SetForward(-Fw);Log("SHOP_TELEPORT; sim="+s.FullName+"; position="+pos+"; onLot="+(s.LotCurrent==Lot));
    }
    private SimDescription Townie(Lot home)
    {
     foreach(object o in LotManager.AllLots){Lot l=o as Lot;if(l==null||l.IsWorldLot||!l.IsResidentialLot||l==home||l.Household==null||l.Household==Leader.Household)continue;
      foreach(SimDescription d in l.Household.AllSimDescriptions)if(d!=null&&!d.IsPet&&d.TeenOrAbove&&d.IsValidDescription&&!Customers.Contains(d)&&(d.CreatedSim==null||!d.CreatedSim.IsSelectable))return d;}
     return null;
    }
    private Sim Worker(StaffJob job,out string text)
    {
     text="";Sim found=null;if(Business==null)return null;
     foreach(StaffData e in Business.Employees){if(e.Quit)continue;SimDescription d=SimDescription.Find(e.SimId);Sim s=d==null?null:d.CreatedSim;bool live=s!=null&&!s.HasBeenDestroyed;
      text+=e.Job+":"+(d==null?"?":d.FullName)+(live?(s.LotCurrent==Lot?"@lot":"@street"):"@none")+(live?"("+(s.CurrentInteraction==null?"idle":s.CurrentInteraction.GetType().Name)+")":"")+" ";
      if(live&&e.Job==job&&found==null&&s.LotCurrent==Lot)found=s;}
     return found;
    }
    // Owner steps through the pie menu: shelf "Poner contenido a la venta", sign "Abrir negocio",
    // register "Ser personal de caja"; ready once the owner stands at the register.
    private bool OwnerSetup()
    {
     DateTime now=DateTime.UtcNow;if(Business==null)return Fail("owned business vanished");if(now<OwnerAt)return false;
     if(Hiring){
      // Retail: put the shelves up for sale first; then call, assign and open (Staffing).
      if(Owner=="mark"&&!IsSalon){foreach(GameObject sh in Shelves)Click(Leader,sh,typeof(DisplayControl.Definition),"poner_a_la_venta",delegate(InteractionDefinition d){return ((DisplayControl.Definition)d).Mark;});Owner="mark_wait";OwnerAt=now.AddSeconds(3);return false;}
      if(Owner=="mark_wait"){int marked=0;foreach(StockData s in Registry.StockAt(Business))if(s.Available)marked++;Log("SHOP_OWNED_STOCK; marked="+marked+"; goods="+Goods.Count);if(marked==0)return Fail("Poner contenido a la venta marked nothing");}
      Owner="staff";int st=Staff.Step(now);if(st<0)return Fail(Staff.Why);if(st==0)return false;
      Owner="working";Start=now;Deadline=Start.AddMinutes(16);PlayerAt=Start;return true;
     }
     if(Mode=="ticket"){
      // The mod adds the sign's rows on its next tick; retry until the staff deadline.
      if(Owner=="mark"){if(!Click(Leader,Sign,typeof(BusinessSign.Definition),"abrir_negocio",delegate(InteractionDefinition d){return ((BusinessSign.Definition)d).Command==0;})){if(now<StaffDeadline){OwnerAt=now.AddSeconds(3);return false;}return Fail("Abrir negocio not offered");}Owner="open_wait";OwnerAt=now.AddSeconds(2);StaffDeadline=now.AddMinutes(4);return false;}
      // A TS3 ticket machine is placed switched off and admission follows it: the owner turns on
      // charging from the machine ("Activar cobro de entrada"), as a player would.
      if(Owner=="open_wait"&&Business.Open&&Business.TicketAdmissionEnabled&&!Business.AdmissionEnabled){if(!Click(Leader,Machine,typeof(CommercialControl.Definition),"activar_cobro_entrada",delegate(InteractionDefinition d){return ((CommercialControl.Definition)d).Action==CommercialControl.Command.Power;}))return Fail("Activar cobro de entrada not offered");Owner="power_wait";OwnerAt=now.AddSeconds(2);return false;}
      if(!Business.Open||!Business.TicketAdmissionEnabled||!Business.AdmissionEnabled){if(now>StaffDeadline)return Fail("venue never ready; open="+Business.Open+"; ticket="+Business.TicketAdmissionEnabled+"; admission="+Business.AdmissionEnabled);OwnerAt=now.AddSeconds(2);return false;}
      Owner="working";Log("SHOP_TICKET_READY; hourly="+Business.AdmissionHourly+"; base="+Business.AdmissionBaseRate);Start=now;Deadline=Start.AddMinutes(12);PlayerAt=Start;return true;
     }
     if(Mode=="produce"&&Owner=="mark"&&!Filled){ProduceState("before_fill");if(((ShopDisplay)BulkBin).Pile!=null)ProduceFail("empty bin looks full");
      sShop=delegate(object item){StorageSupply row=(StorageSupply)item;return row.Data.Key==(Fixture.ProduceCold?"Steak":"Carrot")?12:row.Data.Key==(Fixture.ProduceCold?"Cheese":"Apple")?3:row.Data.Key=="Lettuce"?2:0;};
      if(!Click(Leader,BulkBin,typeof(DisplayControl.Definition),"abastecer_ingredientes",Fill)){sShop=null;return Fail("Abastecer not offered on the empty produce bin");}Owner="fill_wait";OwnerAt=now.AddSeconds(3);StaffDeadline=now.AddMinutes(2);return false;}
     if(Owner=="fill_wait"){ShopDisplay b0=(ShopDisplay)BulkBin;if(ShopStorage.Items(b0).Count==0){if(now>StaffDeadline)return Fail("Abastecer filled nothing");OwnerAt=now.AddSeconds(2);return false;}
      ShopFixtures.Refresh(b0);ShopFixtures.Refresh((ShopDisplay)ManualBin);string st=ProduceState("after_fill");F.AimAt(BulkBin,"produce_bulk_full");ShotUntil=now.AddSeconds(26);FilledUnits=ShopStorage.Items(b0).Count;
      if(FilledUnits!=17)ProduceFail("bought "+FilledUnits+" of 17");if(b0.Pile==null)ProduceFail("the filled bin looks empty");if(ShopFixtures.Bulk(b0).Count!=0)ProduceFail("on sale before Poner contenido a la venta");if(ShopStorage.Items((ShopDisplay)ManualBin).Count!=ManualPlaced||!st.Contains("manualShelf=0"))ProduceFail("shelf goods not moved inside");
      if(Offered(b0,typeof(StorageControl.Definition),BuyRow))ProduceFail("Comprar offered to the owner");StorageRules(b0);Owner="view";OwnerAt=now.AddSeconds(6);return false;}
     if(Owner=="view"){if(!Click(Leader,BulkBin,typeof(StorageControl.Definition),"ver_contenido",OpenRow))return Fail("Ver contenido not offered");Owner="view_wait";OwnerAt=now.AddSeconds(12);return false;}
     if(Owner=="view_wait"){bool shown=ShopStorage.IsOpen((ShopDisplay)BulkBin);Log("STORAGE_VIEW; open="+shown);if(!shown)ProduceFail("Ver contenido opened nothing");Sims3.Gameplay.UI.HudModel hud=Sims3.UI.Responder.Instance.HudModel as Sims3.Gameplay.UI.HudModel;if(hud!=null)hud.CloseSecondaryInventory();Filled=true;Owner="mark";OwnerAt=now.AddSeconds(4);return false;}
     if(Owner=="mark"){foreach(GameObject sh in Shelves)Click(Leader,sh,typeof(DisplayControl.Definition),"poner_a_la_venta",delegate(InteractionDefinition d){return ((DisplayControl.Definition)d).Mark;});
      Owner="mark_wait";OwnerAt=now.AddSeconds(3);StaffDeadline=now.AddMinutes(4);return false;}
     int stock=0;foreach(StockData s in Registry.StockAt(Business))if(s.Available)stock++;
     if(Owner=="mark_wait"){if(Mode=="produce"){int bulkSale=0;foreach(StockData s in ShopFixtures.Bulk((ShopDisplay)BulkBin))if(s.Available)bulkSale++;Log("STORAGE_ON_SALE; units="+bulkSale+"/"+FilledUnits);if(bulkSale!=FilledUnits)ProduceFail("on sale "+bulkSale+" of "+FilledUnits);StorageLegacy((ShopDisplay)ManualBin);
       PriceWas=PriceNow();sPickName="precio";sPick=delegate(object item){List<StockData> g=item as List<StockData>;return g!=null&&g.Count==12;};sPriceBand=6;if(!Click(Leader,BulkBin,typeof(StorageControl.Definition),"cambiar_precio",delegate(InteractionDefinition d){return ((StorageControl.Definition)d).Action==StorageControl.Command.Price;}))ProduceFail("Cambiar precio not offered");Owner="price_wait";OwnerAt=now.AddSeconds(20);return false;}
Log("SHOP_OWNED_STOCK; marked="+stock+"; goods="+Goods.Count);if(stock==0)return Fail("Poner contenido a la venta marked nothing");
      if(!Click(Leader,Sign,typeof(BusinessSign.Definition),"abrir_negocio",delegate(InteractionDefinition d){return ((BusinessSign.Definition)d).Command==0;})){if(now<StaffDeadline){OwnerAt=now.AddSeconds(3);return false;}return Fail("Abrir negocio not offered");}Owner="open_wait";OwnerAt=now.AddSeconds(2);return false;}
     if(Owner=="price_wait"){int price=PriceNow();Log("STORAGE_PRICE; before="+PriceWas+"; after="+price);if(price<=PriceWas)ProduceFail("price not changed");sPick=null;sPriceBand=-1;Owner="sign_wait";}
     if(Owner=="sign_wait"){if(!Click(Leader,Sign,typeof(BusinessSign.Definition),"abrir_negocio",delegate(InteractionDefinition d){return ((BusinessSign.Definition)d).Command==0;})){if(now<StaffDeadline){OwnerAt=now.AddSeconds(3);return false;}return Fail("Abrir negocio not offered");}Owner="open_wait";OwnerAt=now.AddSeconds(2);return false;}
     if(Owner=="open_wait"){if(!Business.Open){if(now>StaffDeadline)return Fail("the sign never opened the business");OwnerAt=now.AddSeconds(2);return false;}
      Log("SHOP_OWNED_OPEN; at="+Bootstrap.Now);if(!Click(Leader,Register,typeof(WorkRegister.Definition),"ser_personal_de_caja",delegate(InteractionDefinition d){return !((WorkRegister.Definition)d).TheseCustomers;}))return Fail("Ser personal de caja not offered");Owner="register_wait";OwnerAt=now.AddSeconds(2);return false;}
     BusinessSession session=Market.Session(Business,true);
     if(Owner=="register_wait"){if(session!=null&&session.ReadyCashier(Leader)){Owner="working";Log("SHOP_OWNED_AT_REGISTER; stock="+stock);Start=now;Deadline=Start.AddMinutes(12);PlayerAt=Start;return true;}
      if(now>StaffDeadline)return Fail("owner never got ready at the register; current="+(Leader.CurrentInteraction==null?"none":Leader.CurrentInteraction.GetType().Name));OwnerAt=now.AddSeconds(2);return false;}
     return false;
    }
    public bool WaitStaff()
    {
     if(Failed)return true;Business=Registry.At(Lot);
     if(IsOwned||Mode=="ticket")return OwnerSetup();
     if(Business==null&&DateTime.UtcNow>BusinessDeadline)return Fail("the mod never discovered the "+Mode+" business");
     string text;Sim cashier=Worker(Mode=="salon"?StaffJob.Stylist:StaffJob.Cashier,out text);int stock=0;if(Business!=null)foreach(StockData s in Registry.StockAt(Business))if(s.Available&&s.Clothing==(Mode=="clothing"))stock++;if(Mode=="salon")stock=Goods.Count;
     if(DateTime.UtcNow>=NextStaffLog){NextStaffLog=DateTime.UtcNow.AddSeconds(10);Log("SHOP_STAFF_WAIT; business="+(Business!=null)+"; publicRetail="+(Business!=null&&Business.PublicRetail)+"; publicClothing="+(Business!=null&&Business.PublicClothing)+"; publicSalon="+(Business!=null&&Business.PublicSalon)+"; open="+(Business!=null&&Business.Open)+"; stock="+stock+"; staff="+text);}
     if(Business!=null&&cashier!=null&&stock>0){
      Log("SHOP_STAFF_READY; staff="+text+"; stock="+stock+"; name="+Business.Name+"; hour="+SimClock.Hours24);
      Start=DateTime.UtcNow;Deadline=Start.AddMinutes(12);PlayerAt=Start.AddSeconds(8);return true;
     }
     if(DateTime.UtcNow>StaffDeadline)return Fail("worker not ready; business="+(Business!=null)+"; stock="+stock+"; staff="+text);
     return false;
    }
    // Pie menu: the same row list a player sees (Browse = "Comprar").
    private bool Click(Sim actor,GameObject target,Type type,string label){return Click(actor,target,type,label,null);}
    private bool Click(Sim actor,GameObject target,Type type,string label,Predicate<InteractionDefinition> want)
    {
     if(actor==null||target==null||target.HasBeenDestroyed){Log("SHOP_CLICK_FAIL; "+label+"; no actor/target");return false;}
     List<InteractionObjectPair> rows=new List<InteractionObjectPair>();
     foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(target.Interactions))if(pair.InteractionDefinition!=null&&type.IsInstanceOfType(pair.InteractionDefinition)&&(want==null||want(pair.InteractionDefinition)))pair.AddInteractions(actor,rows);
     string seen="";
     foreach(InteractionObjectPair row in rows){
      InteractionInstanceParameters ip=new InteractionInstanceParameters(row,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
      GreyedOutTooltipCallback tip=null;InteractionTestResult res=row.InteractionDefinition.Test(ref ip,ref tip);seen+="["+row.InteractionDefinition.GetType().Name+" test="+res+"]";
      if(!IUtil.IsPass(res))continue;InteractionInstance inst=row.InteractionDefinition.CreateInstanceFromParameters(ref ip);bool immediate=inst is IImmediateInteraction;
      if(immediate)Simulator.AddObject(new ImmediateInteractionTask(actor,inst));else actor.InteractionQueue.Add(inst);
      Log("SHOP_CLICK; "+label+"; actor="+actor.FullName+"; target="+target.GetType().Name+"; id="+target.ObjectId+"; immediate="+immediate);return true;
     }
     Log("SHOP_CLICK_FAIL; "+label+"; rows="+rows.Count+"; "+seen);return false;
    }
    // ---------------------------------------------------------------- pet purchase window (TS2 EP9 FEEDBAA5 port)
    // The selectable non-owner buys at a display: every tab and control is clicked, then a name is typed
    // and the purchase accepted; the charge and the new pet are checked.
    // pets_native: the same tour through the alternate window built with native TS3 art (same relative IDs).
    // 0.38.5+: the purchase window is always PetShop.NativeSelect, so the plain pets scenario drives the native layout too.
    private static bool PetNative{get{return true;}}
    private static uint PetBase{get{return PetNative?0xd0fce000u:0xd0fcb000u;}}
    private static readonly string[] PetSeq={"s:0:7:open","c:101:5:breed1","c:4:3:page2","c:3:3:page1","c:21:7:smalldog","c:22:7:cat","c:31:7:female","c:33:7:elder","c:32:7:adult","c:70:2:cam_left","c:72:2:cam_up",
     "c:81:4:coat","c:202:7:color","c:210:7:fur","c:230:4:marks","c:250:7:mark1","c:82:4:body","c:301:4:section","c:311:7:morph","c:310:7:morph2","c:311:7:morph3","c:83:4:personality","c:401:6:trait","c:455:6:zodiac","c:80:4:breeds_c","c:22:5:cat2","c:82:5:body_cat","c:83:4:pers_cat","c:80:4:breeds_d","c:20:7:bigdog","c:82:6:body_dog","c:300:7:section_full","c:83:4:pers_dog","n:40:3:name","c:80:9:breeds","c:1:3:accept"};
    // Native window (user, 7/12: "test that every button does what it should, e.g. the camera"): each
    // step may carry a probe (kind.id) read before the click and after its wait; sel must end selected,
    // every other probe must change. A trailing '?' skips the step when the control is disabled
    // (e.g. no second page). Steps: c=click, v=set slider/scrollbar value (6th field), n=name.
    // 0.40.0 native-CAS window: synthetic clicks only (no real mouse). g = ItemGrid click on item index (6th field),
    // v = slider value (6th field); probe out.0 = the outfit the 3D view shows (must change), tip.X = tooltip.
    private static readonly string[] PetNativeSeq={"s:0:8:open","g:100:9:breed3:out.0:3",
     "c:21:10:smalldog:out.0","c:22:10:cat:out.0","c:20:10:bigdog:out.0","c:31:9:female:out.0","c:33:10:elder:out.0","c:32:10:adult:out.0",
     "c:70:3:cam_left:cam.yaw","c:73:3:cam_out:cam.zoom","c:47:3:random_name:cap.40",
     "c:36:10:random_all:out.0","c:34:7:undo:out.0","c:35:7:redo:out.0","c:37:9:random_shape:out.0","c:38:9:random_coat:out.0",
     "c:81:4:coat:cap.42","g:210:9:coat2:out.0:2","g:215:9:coatcolor:out.0:2","c:211:4:filter:sel.211","c:211:4:filter_off",
     "c:201:4:furview:vis.2e1","g:220:9:furshape:out.0:1","c:221:4:fur_adv:vis.2e2","c:230:4:layers:vis.2e3",
     "g:24c:9:marking_change:out.0:2","c:241:3:newlayer:sel.241","g:24c:9:marking_add:out.0:4","c:242:9:copy:out.0?","c:244:9:layer_up:out.0?","c:245:9:layer_down:out.0?",
     "v:264:6:opacity:out.0:40","v:265:6:rotation:out.0:90","g:246:9:layer_color:out.0:3",
     "c:24a:4:regions:vis.2e7","c:252:4:region_belly:sel.252","g:24c:9:region_mark:out.0:0","c:249:4:markings:vis.2e6","c:243:9:remove:out.0?",
     "c:231:4:blends:vis.2e4","v:271:6:total:out.0:60","v:275:6:curl:out.0:50","v:277:6:curls:out.0:50","v:273:6:density:out.0:4",
     "c:232:4:advcoats:vis.2e5","g:280:9:advcoat:out.0:1","c:233:4:return:vis.2e0",
     "c:82:4:shape:cap.42","g:310:9:preset_full:out.0:1","c:301:4:body:cap.30f","g:310:9:preset_body:out.0:1","c:303:4:eyes:vis.3e2","g:312:9:eyecolor:out.0:3",
     "c:304:4:snout:vis.3e3","v:315:6:nose:out.0:70","c:305:4:ears:cap.30f","g:310:9:preset_ears:out.0:1",
     "c:311:4:advanced:vis.3e1","c:326:4:reg_body:sel.326","c:321:4:reg_head:sel.321","c:328:4:reg_8:sel.328","c:323:4:reg_3:sel.323","c:326:4:reg_6:sel.326","c:32b:4:back:vis.3e0",
     "c:83:4:accessories:cap.42","g:400:9:collar:out.0:1","c:39:10:puppy:sel.39","c:33:10:elder_p:sel.33","c:32:10:adult_p:sel.32","c:39:10:puppy3:sel.39","c:32:10:adult_p2:sel.32","c:33:10:elder_p2:sel.33","c:39:10:puppy2:sel.39","c:84:4:personality:cap.42","c:505:3:random_traits:tps.500","c:506:3:voice","v:507:3:pitch:val.507:80",
     "c:80:4:breeds:cap.42","n:40:3:name:cap.40","c:1:3:accept"};
    private string[] Seq{get{return PetNative?PetNativeSeq:PetSeq;}}
    private string PetBefore;private DateTime PetModalAt=DateTime.MinValue;
    // Probe value: sel/cap/vis/val/img of a control (the visible cat/dog variant), the preview camera,
    // or the layer table rows (names | opacities | selected row).
    // Body section tabs (dog id, cat twin 0x1000+id): visibility, state, class, area and screen position.
    private static string PetTabs(WindowBase w){System.Text.StringBuilder sb=new System.Text.StringBuilder();
     foreach(uint off in new uint[]{0,0x1000})for(uint n=0;n<7;n++){WindowBase c=Tour.Get(w,PetBase,off+0x300+n);if(c==null){sb.Append((off+0x300+n).ToString("x")+"=none ");continue;}
      Button bt=c as Button;Window win=c as Window;Vector2 s0=c.WindowToScreen(new Vector2(0f,0f));
      sb.Append((off+0x300+n).ToString("x")+"="+(c.Visible?"V":"h")+(c.Enabled?"E":"d")+(bt!=null&&bt.Selected?"S":"")+" "+c.GetType().Name+" "+c.Area.TopLeft.x.ToString("0")+","+c.Area.TopLeft.y.ToString("0")+"@"+s0.x.ToString("0")+","+s0.y.ToString("0")+(win!=null&&win.Drawable!=null?" d="+win.Drawable.GetType().Name:"")+" p="+(c.Parent==null?"-":c.Parent.ID.ToString("x"))+"; ");}
     return sb.ToString();}
    private static string PetProbe(WindowBase w,string probe)
    {
     probe=probe.TrimEnd('?');
     if(probe=="rows"){System.Text.StringBuilder sb=new System.Text.StringBuilder();for(uint n=0;n<5;n++)sb.Append(Tour.Cap(w,PetBase,0x240+n)+"/"+Tour.Cap(w,PetBase,0x248+n)+(Tour.Sel(w,PetBase,0x220+n)?"*":"")+(Tour.Get(w,PetBase,0x220+n)!=null&&Tour.Get(w,PetBase,0x220+n).Visible?"":"-")+";");return sb.ToString();}
     string kind=probe.Substring(0,3),arg=probe.Substring(4);
     if(kind=="out")return Bench.LastPetOutfit??"<none>";
     if(kind=="tps"){System.Text.StringBuilder sb=new System.Text.StringBuilder();for(uint n=0;n<3;n++){WindowBase t=Tour.Get(w,PetBase,Convert.ToUInt32(arg,16)+n);sb.Append(t==null?"-":t.TooltipText).Append("|");}return sb.ToString();}
     if(kind=="tip"){WindowBase t=Tour.Get(w,PetBase,Convert.ToUInt32(arg,16));return t==null?"<none>":t.TooltipText;}
     if(kind=="cam"){Type t=typeof(ClothingSimPreview);BindingFlags any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
      System.Collections.IList open=t.GetField("Open",any).GetValue(null)as System.Collections.IList;if(open==null||open.Count==0)return"<no preview>";object v=open[open.Count-1];
      return((float)t.GetField(arg=="yaw"?"mYaw":"mZoom",any).GetValue(v)).ToString("0.000");}
     uint id=Convert.ToUInt32(arg,16);WindowBase c=Tour.Get(w,PetBase,id),k=Tour.Get(w,PetBase,0x1000+id);if(c!=null&&!c.Visible&&k!=null&&k.Visible)c=k;
     if(c==null)return"<none>";
     if(kind=="sel"){Button b=c as Button;return b==null?"<not a button>":b.Selected.ToString();}
     if(kind=="cap")return c.Caption;
     if(kind=="vis")return c.Visible.ToString();
     if(kind=="val"){Slider sl=c as Slider;if(sl!=null)return sl.Value.ToString();Scrollbar sb=c as Scrollbar;return sb==null?"<no value>":sb.Value.ToString();}
     if(kind=="img"){Window win=c as Window;ImageDrawable d=win==null?null:win.Drawable as ImageDrawable;return d==null||d.Image==null?"null":System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(d.Image).ToString();}
     return"<bad probe>";
    }
    private int PetTries,PetIdx=-1,PetPets0,PetPrice;private string PetIssues="";
    private static int PetCount(Household h){int n=0;if(h!=null)foreach(SimDescription d in h.AllSimDescriptions)if(d!=null&&d.IsPet)n++;return n;}
    private void PetIssue(string s){PetIssues+=s+" | ";Log("UI_BENCH_ISSUE; pets: "+s);}
    private void PetUi(DateTime now)
    {
     WindowBase w=Tour.Modal(PetBase,0x50);
     if(Player=="browse"){
      GameObject pick=null;foreach(GameObject g in Goods){PetShopDisplay d=g as PetShopDisplay;if(d!=null&&!d.HasBeenDestroyed&&d.Ready&&d.ReservedBy==0&&Registry.StockFor(d)!=null){pick=d;break;}}
      if(pick==null){PlayerAt=now.AddSeconds(5);if(now>Start.AddMinutes(6))PlayerFail("no stocked pet display");return;}
      StockData st=Registry.StockFor(pick);PetPrice=st.Price;FundsBefore=Leader.Household.FamilyFunds;PetPets0=PetCount(Leader.Household);
      sKeepModal=now.AddMinutes(16);
      if(!Click(Leader,pick,typeof(PetShopInteraction.Definition),"pet_buy",delegate(InteractionDefinition d){return ((PetShopInteraction.Definition)d).Action==PetShopInteraction.Command.Buy;})){PlayerFail("Comprar not offered on the pet display");return;}
      F.AimAt(Leader,"ui_pets");Log("UI_BENCH_PET_PICK; display="+pick.GetType().Name+"; price="+PetPrice+"; funds="+FundsBefore+"; pets="+PetPets0);
      Player="pet_open";PlayerDeadline=now.AddSeconds(120);PlayerAt=now.AddSeconds(2);return;
     }
     if(Player=="pet_open"){if(w==null&&PetTries<6&&now>PlayerDeadline.AddSeconds(-110)&&Leader.CurrentInteraction==null&&Leader.InteractionQueue.Count==0){PetTries++;Log("UI_BENCH_PET_AGAIN; a customer took the pet first; try="+PetTries);Player="browse";PlayerAt=now.AddSeconds(3);return;}if(w==null){if(now>PlayerDeadline)PlayerFail("pet purchase window never opened");else PlayerAt=now.AddSeconds(1);return;}Player="pet_tour";PetIdx=0;PetModalAt=now;PlayerAt=now.AddSeconds(1);return;}
     if(Player=="pet_tour"){
      if(w==null){if(PetIdx>=Seq.Length){Player="pet_bought";PlayerDeadline=now.AddSeconds(150);PlayerAt=now.AddSeconds(1);return;}PlayerFail("pet window closed during step "+PetIdx);return;}
      if(PetIdx>0){string[] last=Seq[PetIdx-1].Split(':');
       // Scale from the calibration clicks only (the title text): later reads can be moved by the 3D preview.
       if(last[0]=="m"&&last[3].StartsWith("calibrate"))Tour.Calibrate();
       if(last[3]=="section_tail_dog"||last[3]=="section_full"||last[3]=="section5")Log("UI_BENCH_TABS; "+last[3]+"; "+PetTabs(w));
       if(last.Length>4&&PetBefore!=null){string after=PetProbe(w,last[4]);bool ok=last[4].StartsWith("sel.")?after=="True":after!=PetBefore;Log("UI_BENCH_FUNC; "+last[3]+"; probe="+last[4]+"; before="+PetBefore+"; after="+after+"; ok="+ok);if(!ok)PetIssue("button "+last[3]+" had no effect ("+last[4]+": "+PetBefore+" -> "+after+")");}
       Log("UI_BENCH_RESULT; pet_"+last[3]+"(heading="+Tour.Cap(w,PetBase,0x42)+"; species="+Tour.Sel(w,PetBase,0x20)+"/"+Tour.Sel(w,PetBase,0x21)+"/"+Tour.Sel(w,PetBase,0x22)+"; gender="+Tour.Sel(w,PetBase,0x30)+"/"+Tour.Sel(w,PetBase,0x31)+"; age="+Tour.Sel(w,PetBase,0x32)+"/"+Tour.Sel(w,PetBase,0x33)+"; accept="+Tour.On(w,PetBase,1)+"; text="+Tour.Dump(w,PetBase)+")");}
      else Log("UI_BENCH_RESULT; pet_open(title="+Tour.Cap(w,PetBase,8)+"; text="+Tour.Dump(w,PetBase)+")");
      if(PetIdx>=Seq.Length){Player="pet_bought";PlayerDeadline=now.AddSeconds(150);PlayerAt=now.AddSeconds(2);return;}
      string[] a=Seq[PetIdx].Split(':');uint id=Convert.ToUInt32(a[1],16);PetBefore=null;
      if(a.Length>4){WindowBase target=Tour.Get(w,PetBase,id),cat=Tour.Get(w,PetBase,0x1000+id);if(target!=null&&!target.Visible&&cat!=null&&cat.Visible)target=cat;
       if(a[4].EndsWith("?")&&(target==null||!target.Visible||!target.Enabled)){Log("UI_BENCH_FUNC; "+a[3]+"; skipped (control disabled or hidden)");PetIdx++;PlayerAt=now.AddSeconds(1);return;}
       PetBefore=PetProbe(w,a[4]);}
      // Native window: a cat shows the cat variant (ROOT+0x1000+id) of the age/tab/section buttons instead.
      if(PetNative&&(a[0]=="c"||a[0]=="m")){WindowBase dog=Tour.Get(w,PetBase,id),kitten=Tour.Get(w,PetBase,0x1000+id);if(dog!=null&&!dog.Visible&&kitten!=null&&kitten.Visible)id=0x1000+id;}
      // Native window: the steps are skewer tabs; pick them through their (internal) TabContainer like a real click.
      if(PetNative&&a[0]=="c"&&id>=0x80&&id<=0x84){WindowBase box=Tour.Get(w,PetBase,0x90);uint off=0;if(box==null||!box.Visible){box=Tour.Get(w,PetBase,0x1090);off=0x1000;}WindowBase tab=Tour.Get(w,PetBase,off+id);System.Reflection.MethodInfo select=box==null?null:box.GetType().GetMethod("SelectTab",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic,null,new Type[]{typeof(TabControl)},null);if(select==null||!(tab is TabControl)||!box.Visible)PetIssue("tab 0x"+a[1]+" ("+a[3]+") not selectable");else{select.Invoke(box,new object[]{tab});Log("UI_BENCH_CLICK; id=0x"+(off+id).ToString("x")+"; tab");}}
      else if(a[0]=="c"){if(a[3]=="accept"&&!Tour.On(w,PetBase,1))PetIssue("accept disabled with a breed and a name");if(!Tour.Click(w,PetBase,id))PetIssue("control 0x"+a[1]+" ("+a[3]+") not clickable");}
      else if(a[0]=="m"){WindowBase c=Tour.Get(w,PetBase,id);if(c==null||!c.Visible)PetIssue("control 0x"+a[1]+" ("+a[3]+") not visible for the real mouse");else if(a.Length>5){string[] f=a[5].Split(',');Tour.MouseAskAt(c,a[3],float.Parse(f[0],System.Globalization.CultureInfo.InvariantCulture),float.Parse(f[1],System.Globalization.CultureInfo.InvariantCulture));}else Tour.MouseAsk(c,a[3]);}
      else if(a[0]=="v"){WindowBase c=Tour.Get(w,PetBase,id);int value=int.Parse(a[5]);Slider sl=c as Slider;Scrollbar sb=c as Scrollbar;if(sl!=null){sl.Value=value;Tour.Fire(sl,7u,1);}else if(sb!=null)sb.Value=value;else PetIssue("control 0x"+a[1]+" ("+a[3]+") has no value");Log("UI_BENCH_VALUE; id=0x"+a[1]+"; value="+value);}
      else if(a[0]=="g"){ItemGrid g=Tour.Get(w,PetBase,id)as ItemGrid;int index=a.Length>5?int.Parse(a[5]):0;FieldInfo f=typeof(ItemGrid).GetField("ItemClicked",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);Delegate d=f==null||g==null?null:f.GetValue(g)as Delegate;
       if(g==null||!g.Visible)PetIssue("grid 0x"+a[1]+" ("+a[3]+") not visible");else if(index>=g.Count)PetIssue("grid 0x"+a[1]+" ("+a[3]+") has "+g.Count+" items");else if(d==null)PetIssue("grid 0x"+a[1]+" click handler not found");
       else{g.SelectedItem=index;object tag=g.SelectedTag;d.DynamicInvoke(new object[]{g,new ItemGridCellClickEvent(g,tag,MouseKeys.kMouseLeft,(Modifiers)0,false)});Log("UI_BENCH_GRID; id=0x"+a[1]+"; index="+index+"; count="+g.Count+"; tag="+(tag==null?"null":tag.GetType().Name));}}
      else if(a[0]=="n"){TextEdit t=Tour.Get(w,PetBase,id)as TextEdit;if(t==null)PetIssue("name box missing");else{t.Caption="Benchy";Log("UI_BENCH_PET_NAME; caption="+t.Caption);}}
      PetIdx++;PlayerAt=now.AddSeconds(double.Parse(a[2]));return;
     }
     if(Player=="pet_bought"){
      long funds=Leader.Household.FamilyFunds;int pets=PetCount(Leader.Household);
      if(w!=null&&now<PlayerDeadline){PlayerAt=now.AddSeconds(2);return;}
      if((FundsBefore-funds!=PetPrice||pets!=PetPets0+1)&&now<PlayerDeadline){PlayerAt=now.AddSeconds(2);return;}
      sKeepModal=DateTime.MinValue;
      // The modal window pauses the game: give the NPC customers back the real time it was open.
      if(PetModalAt!=DateTime.MinValue){Deadline=Deadline.Add(now-PetModalAt);Log("UI_BENCH_DEADLINE; extended="+(now-PetModalAt).TotalSeconds.ToString("0"));PetModalAt=DateTime.MinValue;}
      Log("UI_BENCH_RESULT; pet_bought(price="+PetPrice+"; charged="+(FundsBefore-funds)+"; pets "+PetPets0+" -> "+pets+"; window="+(w!=null)+")");
      if(w!=null)PetIssue("window still open after accept");if(FundsBefore-funds!=PetPrice)PetIssue("charged "+(FundsBefore-funds)+" instead of "+PetPrice);if(pets!=PetPets0+1)PetIssue("household pets "+PetPets0+" -> "+pets);
      Log("UI_BENCH_REPORT; pets ok="+(PetIssues.Length==0)+"; "+PetIssues);
      if(PetIssues.Length>0)PlayerWhy=PetIssues;Player="done";return;
     }
    }
    private void PlayerFail(string why){PlayerWhy=why;Player="failed";Log("SHOP_PLAYER_FAIL; "+why);}
    private void PlayerStep(DateTime now)
    {
     if(Player=="done"||Player=="failed"||Player=="skipped"||now<PlayerAt)return;
     if(IsOwned||Mode=="ticket"){Player="skipped";Log("SHOP_PLAYER_SKIPPED; mode="+Mode+"; reason=the player is the owner");return;}
     if(Mode=="pets"){PetUi(now);return;}
     if(Mode!="shop"){Player="skipped";Log("SHOP_PLAYER_SKIPPED; mode="+Mode+"; reason=player path opens a "+(Mode=="pets"?"pet selector":"CAS")+" dialog");return;}
     BusinessSession session=Market.Session(Business,false);
     if(Player=="browse"){
      GameObject pick=null;
      foreach(GameObject g in Goods){if(g==null||g.HasBeenDestroyed)continue;StockData s=Registry.StockFor(g);if(s==null||!s.Available||session!=null&&session.IsReserved(s,null))continue;pick=g;PlayerStock=s;break;}
      if(pick==null){PlayerAt=now.AddSeconds(5);if(now>Start.AddMinutes(6))PlayerFail("no free item to buy");return;}
      FundsBefore=Leader.Household==null?0:Leader.Household.FamilyFunds;
      if(!Click(Leader,pick,typeof(Browse.Definition),"comprar")){PlayerFail("Comprar not offered on "+pick.GetType().Name);return;}
      Log("SHOP_PLAYER_PICK; item="+pick.GetType().Name+"; product="+PlayerStock.Name+"; value="+PlayerStock.Value+"; funds="+FundsBefore);
      Player="basket";PlayerDeadline=now.AddMinutes(3);return;
     }
     VisitData v=Market.Visit(Leader,Business);
     if(Player=="basket"){
      if(v!=null&&v.BasketCount>0){PlayerPrice=0;foreach(BasketItem b in v.BasketItems)PlayerPrice+=b.Price;Log("SHOP_PLAYER_BASKET; items="+v.BasketCount+"; price="+PlayerPrice+"; phase="+v.Phase+"; bag="+(v.ShoppingBag!=null));Player="checkout";PlayerDeadline=now.AddMinutes(8);return;}
      if(now>PlayerDeadline)PlayerFail("item never reached the basket; visit="+(v==null?"none":v.Phase.ToString()));return;
     }
     if(Player=="checkout"){
      Watch w;if(Visits.TryGetValue(Leader.SimDescription.SimDescriptionId,out w)&&w.Completed){
       long funds=Leader.Household==null?0:Leader.Household.FamilyFunds;
       Log("SHOP_PLAYER_PAID; price="+PlayerPrice+"; fundsBefore="+FundsBefore+"; fundsAfter="+funds+"; charged="+(FundsBefore-funds)+"; inventory="+Leader.Inventory.AmountIn<GameObject>());
       if(FundsBefore-funds!=PlayerPrice)Log("SHOP_PLAYER_CHARGE_MISMATCH; price="+PlayerPrice+"; charged="+(FundsBefore-funds));
       Player="done";return;}
      if(now>PlayerDeadline)PlayerFail("checkout never completed; visit="+(v==null?"none":v.Phase+"/pending="+v.Pending+"/cashier="+Name(v.CashierSimId)));
     }
    }
    private void Track()
    {
     BusinessSession session=Business==null?null:Market.Session(Business,false);double now=Bootstrap.Now;
     List<ulong> live=new List<ulong>();
     if(session!=null)foreach(VisitData v in session.Customers){
      live.Add(v.SimId);Watch w;if(!Visits.TryGetValue(v.SimId,out w)){w=new Watch{Name=Name(v.SimId),Player=Leader!=null&&v.SimId==Leader.SimDescription.SimDescriptionId};Visits[v.SimId]=w;Log("SHOP_VISIT_START; sim="+w.Name+"; player="+w.Player+"; phase="+v.Phase);}
      if((int)v.Phase!=w.Last){w.Last=(int)v.Phase;w.Phases+=v.Phase+">";Log("SHOP_VISIT_PHASE; sim="+w.Name+"; phase="+v.Phase+"; basket="+v.BasketCount+"; activity="+v.Activity+"; at="+now);if(v.Phase==VisitPhase.WaitingForCheckout)w.QueuedAt=now;}
      if(v.BasketCount>w.MaxBasket){w.MaxBasket=v.BasketCount;w.BasketAt=now;Log("SHOP_BASKET; sim="+w.Name+"; items="+v.BasketCount);}
      // produce: 38 cheap items keep a customer browsing for hours; 120 sim minutes after the last item taken the customer
      // decides to leave (the brain flag CustomerDeparture sets) and goes through the normal checkout.
      // produce: each browsing customer is sent once to the bulk bin's own "Comprar" (normal NPC consideration decides).
      if(Mode=="produce"&&!w.SentToBin&&v.Phase==VisitPhase.Browsing&&v.BasketCount==0&&BulkBin!=null){SimDescription sd=SimDescription.Find(v.SimId);Sim sim=sd==null?null:sd.CreatedSim;StockData next=null;GameObject at=BulkBin;
       // Every other customer goes to a hand-placed (mode 1) item instead, so both restock modes get tested.
       if((ProduceSends++%2)==1&&ManualBin!=null&&Business!=null)foreach(StockData s in Registry.StockAt(Business))if(s.Available&&!s.Removed&&!s.BulkProduce&&s.Parent==ManualBin&&s.Display!=null){next=s;at=s.Display;break;}
       if(next==null)foreach(StockData s in ShopFixtures.Bulk(BulkBin as ShopDisplay))if(s.Available&&!s.Removed){next=s;at=BulkBin;break;}
       if(sim!=null&&next!=null){w.SentToBin=true;try{sim.InteractionQueue.Add(new Browse.Definition(next).CreateInstance(at,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),true,true));Log("SHOP_PRODUCE_SEND; sim="+w.Name);}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_PRODUCE_SEND_FAIL; "+ex.Message);}}}
      if(Mode=="produce"&&v.BasketCount>0&&w.BasketAt>0&&now-w.BasketAt>=120&&v.Phase==VisitPhase.Browsing){CustomerBrain cb=CustomerBehaviour.Brain(v);if(!cb.WantsToLeave){cb.WantsToLeave=true;Log("SHOP_PRODUCE_LEAVE; sim="+w.Name+"; basket="+v.BasketCount);}}
      int paid=0,unpaid=0;if(v.BasketItems!=null)foreach(BasketItem b in v.BasketItems){if(b==null||b.Returned)continue;if(b.Paid)paid++;else unpaid++;}
      if(v.CashierSimId!=0)w.Cashier=v.CashierSimId;if(!w.WithParent&&v.Sim!=null&&v.Sim.CurrentInteraction!=null&&v.Sim.CurrentInteraction.GetType().Name=="FollowParent"){w.WithParent=true;Log("SHOP_FOLLOW_PARENT; sim="+w.Name+"; basket="+v.BasketCount);}if(paid>w.Paid){w.Paid=paid;Log("SHOP_PAID; sim="+w.Name+"; items="+paid+"; cashier="+(w.Cashier==0?"none":Name(w.Cashier)));}w.Unpaid=unpaid;
      if(v.AdmissionAccepted&&v.AdmissionTicket!=0&&!w.Ticketed){w.Ticketed=true;Log("SHOP_TICKET_BOUGHT; sim="+w.Name+"; rate="+v.AdmissionRate+"; paidUntil="+v.AdmissionPaidUntil);}
      if(v.PaidService&&!w.Served){w.Served=true;Log("SHOP_SERVICE_PAID; sim="+w.Name+"; activities="+v.CompletedActivities);}
      if(v.Completed&&!w.Completed){w.Completed=true;Log("SHOP_CHECKOUT_DONE; sim="+w.Name+"; paid="+paid+"; queuedFor="+(w.QueuedAt<0?-1:now-w.QueuedAt));}
      if(v.Phase==VisitPhase.WaitingForCheckout&&!v.Completed&&w.QueuedAt>=0&&now-w.QueuedAt>=120&&!w.Stuck){w.Stuck=true;Sim s=v.Sim;Log("SHOP_CHECKOUT_STUCK; sim="+w.Name+"; pending="+v.Pending+"; cashier="+Name(v.CashierSimId)+"; failures="+v.CheckoutFailures+"; current="+(s==null||s.CurrentInteraction==null?"none":s.CurrentInteraction.GetType().Name));}
     }
     foreach(KeyValuePair<ulong,Watch> kv in Visits){
      Watch w=kv.Value;if(live.Contains(kv.Key)){w.Ended=false;continue;}
      if(!w.Ended){w.Ended=true;w.EndedAt=now;w.NoCashier=Mode=="employees"&&w.Paid==0&&!CashierWorking();Log("SHOP_VISIT_END; sim="+w.Name+"; phases="+w.Phases+"; maxBasket="+w.MaxBasket+"; paid="+w.Paid+"; unpaid="+w.Unpaid+"; completed="+w.Completed+"; noCashier="+w.NoCashier);}
      if(w.Player)continue;SimDescription d=SimDescription.Find(kv.Key);Sim s=d==null?null:d.CreatedSim;
      if(s==null||s.HasBeenDestroyed||s.LotCurrent!=Lot){if(w.LeftAt<0){w.LeftAt=now;Log("SHOP_LEFT_LOT; sim="+w.Name+"; at="+now);}continue;}
      if(w.LeftAt<0&&now-w.EndedAt>=30&&!w.Lingered){w.Lingered=true;InteractionInstance head=s.InteractionQueue==null?null:s.InteractionQueue.GetHeadInteraction();Log("SHOP_LINGER; sim="+w.Name+"; current="+(s.CurrentInteraction==null?"none":s.CurrentInteraction.GetType().Name)+"; head="+(head==null?"none":head.GetType().Name));}
     }
     if(Business!=null)foreach(StockData s in Registry.StockAt(Business)){
      if(s.SoldOut&&!SoldOut.Contains(s)){SoldOut.Add(s);Log("SHOP_SOLD_OUT; product="+s.Name+"; restockAt="+s.PublicRestockAt+"; now="+now);}
      if(s.Available&&SoldOut.Contains(s)&&!Restocked.Contains(s)){Restocked.Add(s);Log("SHOP_RESTOCKED; product="+s.Name+"; now="+now);}
     }
    }
    private void Admissions(DateTime now)
    {
     for(int i=0;i<Customers.Count;i++){
      if(AdmittedAt[i]!=DateTime.MinValue||now<Start.AddSeconds(AdmitAfter[i]))continue;AdmittedAt[i]=now;
      SimDescription d=Customers[i];Sim s=d.CreatedSim;
      if(s==null){Vector3 pos=Lot.EntryPoint()+Fw*2.5f+Rt*(i*1.6f-2.4f),fw;GlobalFunctions.FindGoodLocation(Leader,new World.FindGoodLocationParams(pos),out pos,out fw);try{s=d.Instantiate(pos);}catch(ResetException){throw;}catch(Exception ex){Log("SHOP_NPC_ADMIT_FAIL; sim="+d.FullName+"; "+ex.GetType().Name);s=null;}}
      if(s==null){Log("SHOP_NPC_ADMIT_FAIL; sim="+d.FullName+"; not instantiated");continue;}
      {VisitData busy=Market.Visit(s);BusinessSession elsewhere=busy==null||busy.Business==Business?null:Market.Session(busy.Business,false);if(elsewhere!=null){elsewhere.Remove(busy,false);Log("NPC_FREED; sim="+d.FullName+"; from="+busy.Business.LotId);}}
      BusinessSession session=Market.Session(Business,true);VisitData v=session==null?null:session.Admit(s);
      if(v!=null&&v.Phase==VisitPhase.Arriving&&s.LotCurrent!=Lot){InteractionDefinition def=Lot.IsCommunityLot?VisitCommunityLot.Singleton:GoToLot.Singleton;InteractionInstance a=def.CreateInstance(Lot,s,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);v.ArrivalAttempted=true;v.ArrivalAction=a;s.InteractionQueue.Add(a);}
      Log("SHOP_NPC_ADMIT; sim="+d.FullName+"; age="+d.Age+"; visit="+(v!=null)+"; phase="+(v==null?"none":v.Phase.ToString())+"; onLot="+(s.LotCurrent==Lot));
     }
    }
    private bool AllDone()
    {
     if(Player!="done"&&Player!="failed"&&Player!="skipped")return false;
     for(int i=0;i<Customers.Count;i++){if(AdmittedAt[i]==DateTime.MinValue)return false;Watch w;if(!Visits.TryGetValue(Customers[i].SimDescriptionId,out w)){if(DateTime.UtcNow<AdmittedAt[i].AddSeconds(150))return false;continue;}if(!w.Ended||w.LeftAt<0&&!w.Lingered)return false;}
     return true;
    }
    public bool Tick()
    {
     if(Failed)return true;DateTime now=DateTime.UtcNow;
     Track();Admissions(now);PlayerStep(now);if(Staff!=null)Staff.Watch();
     if(now>=NextCamera){NextCamera=now.AddSeconds(1);try{Camera(now);}catch(ResetException){throw;}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}}
     if(Mode=="produce"&&(AllDone()||now>Deadline)&&!ProducePost(now))return false;
     if(AllDone()){if(DoneAt==DateTime.MinValue){DoneAt=now;Log("SHOP_ALL_DONE");}if(now>DoneAt.AddSeconds(20))return true;}
     if(now>Deadline){Log("SHOP_TIMEOUT");return true;}
     return false;
    }
    public void Report()
    {
     if(Failed){sRestaurant=false;Teardown();return;}
     bool ok=Player=="done"||Player=="skipped";string text="mode="+Mode+"; player="+Player+(PlayerWhy.Length>0?"("+PlayerWhy+")":"")+"; ";
     int buyers=0,npc=0;
     foreach(KeyValuePair<ulong,Watch> kv in Visits){Watch w=kv.Value;if(w.Player)continue;npc++;if(w.Paid>0||w.Served||w.Ticketed)buyers++;
      string state=w.Ticketed?"ticket":w.Served&&w.Paid==0?"served":w.Paid>0?"bought("+w.Paid+")":w.MaxBasket>0&&w.WithParent?"left_with_parent":w.MaxBasket>0&&w.NoCashier?"left_no_cashier":w.MaxBasket>0?"basket_not_paid":"browsed_only";if(!w.Ended)state+="_still_visiting";if(w.Stuck)state+="_stuck_checkout";if(w.Lingered)state+="_lingered";
      text+=w.Name+"="+state+"; ";Log("SHOP_FINAL; sim="+w.Name+"; phases="+w.Phases+"; maxBasket="+w.MaxBasket+"; paid="+w.Paid+"; unpaid="+w.Unpaid+"; served="+w.Served+"; completed="+w.Completed+"; ended="+w.Ended+"; left="+(w.LeftAt>=0)+"; lingered="+w.Lingered+"; stuck="+w.Stuck);
      // TS2: a customer pays for everything carried to the register, and a finished customer leaves the lot.
      // A customer hired afterwards as the produce restock employee is back on the lot to work, not lingering.
      if(w.Stuck||w.Lingered&&kv.Key!=StaffId||w.MaxBasket>0&&w.Paid==0&&w.Ended&&!w.WithParent&&!w.NoCashier)ok=false;}
     if(IsOwned&&Business!=null){long funds=Leader.Household==null?0:Leader.Household.FamilyFunds;text+="owner="+Owner+"; revenue="+(Business.Revenue-RevenueBefore)+"; ownerFunds="+(funds-OwnerFunds)+"; ";
      Log("SHOP_OWNED_FINAL; open="+Business.Open+"; revenue="+(Business.Revenue-RevenueBefore)+"; sales="+Business.Sales+"; fundsDelta="+(funds-OwnerFunds));if(Owner!="working"||Business.Revenue<=RevenueBefore)ok=false;}
     if(Staff!=null){text+="staff: "+Staff.Report();if(Staff.Wages<=0)ok=false;
      if(Mode=="employees"){ulong cashier=Staff.Hired[0];int byCashier=0;foreach(Watch w in Visits.Values)if(w.Paid>0&&w.Cashier==cashier)byCashier++;int sales=Staff.Count(1,"BusinessSocial");
       text+="byCashier="+byCashier+"; salesSocials="+sales+"; ";Log("EMP_RETAIL; byCashier="+byCashier+"; salesSocials="+sales+"; soldOut="+SoldOut.Count+"; restocked="+Restocked.Count);
       // TS2: the assigned cashier rings up, the sales clerk talks customers into buying, the stocker restocks.
       if(byCashier==0||sales==0||SoldOut.Count>0&&Restocked.Count==0)ok=false;}
      if(Mode=="hired_salon"){int cuts=Staff.Count(0,"Salon")+Staff.Count(1,"Salon");text+="stylistActions="+cuts+"; ";}
     }
     if(Mode=="ticket"&&Business!=null){text+="revenue="+(Business.Revenue-RevenueBefore)+"; hourly="+Business.AdmissionHourly+"; ";Log("SHOP_TICKET_FINAL; open="+Business.Open+"; revenue="+(Business.Revenue-RevenueBefore)+"; refusals="+(Business.AdmissionRefusals==null?0:Business.AdmissionRefusals.Count));if(Business.Revenue<=RevenueBefore)ok=false;}
     if(npc==0||buyers==0)ok=false;text+="npcBuyers="+buyers+"/"+npc+"; soldOut="+SoldOut.Count+"; restocked="+Restocked.Count+"; ";
     if(Mode=="produce"){if(ProducePhase!="hold")ProduceFail("post phases stopped at "+ProducePhase);text+="produce: manual="+ManualPlaced+"; bulkSold="+BulkSold+"; bulkRestocked="+BulkRestocked+"; manualSold="+ManualSold+"; manualRestocked="+ManualRestocked+"; staffRestocked="+StaffRestocked+"; issues="+ProduceWhy+"; ";if(ProduceWhy.Length>0)ok=false;}
     Log("SHOP_REPORT; ok="+ok+"; "+text);
     R.Ok=ok;R.Detail+="shop: "+text;sRestaurant=false;Teardown();
    }
    // Each business scenario leaves the lot as it found it, so the next one can use it.
    private int OwnedStart=-1;private Lot ShopperHome;private static List<Household> sShoppers;
    private void Teardown()
    {
     if(OwnedStart<0)return;int removed=0;
     try{
      if(Staff!=null)Staff.SendHome();
      foreach(SimDescription d in Customers){Sim s=d.CreatedSim;if(s==null||s.HasBeenDestroyed||Lot==null||s.LotCurrent!=Lot)continue;
       try{s.InteractionQueue.CancelAllInteractions();Vector3 pos,fw;Lot own=d.Household==null?null:d.Household.LotHome;Vector3 want=own!=null?own.GetCenterPosition():ShopperHome!=null?ShopperHome.GetCenterPosition():At(0,HF+6f);GlobalFunctions.FindGoodLocation(s,new World.FindGoodLocationParams(want),out pos,out fw);s.SetPosition(pos);}catch(ResetException){throw;}catch(Exception){}}
      for(int i=F.Owned.Count-1;i>=OwnedStart;i--){GameObject o=F.Owned[i];F.Owned.RemoveAt(i);if(o!=null&&!o.HasBeenDestroyed){o.Destroy();removed++;}}
      BusinessData b=Lot==null?null:Registry.At(Lot);if(b!=null)Market.Unregister(b);
      Log("SHOP_TEARDOWN; mode="+Mode+"; objects="+removed+"; business="+(b!=null));
     }catch(ResetException){throw;}catch(Exception ex){Log("SHOP_TEARDOWN_FAIL; "+ex.Message);}
     OwnedStart=-1;
    }
    private void Wide(string why)
    {
     Vector3 eye=C+Fw*(HF+4f)+Rt*4f+new Vector3(0,8f,0),target=C+new Vector3(0,0.5f,0);
     try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}Log("CAMERA_SHOT; key=shop_wide; reason="+why);
    }
    private void Aim(Sim s,string key)
    {
     Vector3 p=s.Position,f=s.ForwardVector;f.y=0;if(f.Length()<1e-3f)f=Fw;f.Normalize();Vector3 r=new Vector3(-f.z,0,f.x);
     float h=s.SimDescription.TeenOrAbove?0.95f:0.6f;Vector3 eye=p+f*2.6f+r*1.1f+new Vector3(0,h+0.7f,0),target=p+new Vector3(0,h,0);
     try{CameraController.SetPositionAndTarget(eye,target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}
     Log("CAMERA_SHOT; key="+key+"; subject="+s.FullName+"; "+Pose(s)+"; current="+(s.CurrentInteraction==null?"none":s.CurrentInteraction.GetType().Name));
    }
    // Rotates between the register (checkout), shoppers carrying goods, and a wide view.
    private void Camera(DateTime now)
    {
     if(now<ShotUntil)return;ShotUntil=now.AddSeconds(8);ShotIndex++;
     List<Sim> subjects=new List<Sim>();BusinessSession session=Business==null?null:Market.Session(Business,false);
     if(session!=null)foreach(VisitData v in session.Customers){Sim s=v.Sim;if(s==null||s.HasBeenDestroyed||s.LotCurrent!=Lot)continue;if(v.Phase==VisitPhase.WaitingForCheckout)subjects.Insert(0,s);else if(v.Phase==VisitPhase.Browsing)subjects.Add(s);}
     if(subjects.Count==0||ShotIndex%4==0){Wide("rotation");return;}
     Sim pick=subjects[ShotIndex%subjects.Count];Aim(pick,"shopper");
    }
   }
   private static Vector3 Right(GameObject o){Vector3 f=o.ForwardVector;return new Vector3(-f.z,0,f.x);}
   private readonly Dictionary<ulong,bool> Frozen=new Dictionary<ulong,bool>();
   private Vector3 Eye,Target;
   private static float SegmentDistance(Vector3 q,Vector3 a,Vector3 b)
   {float dx=b.x-a.x,dz=b.z-a.z,len=dx*dx+dz*dz;float t=len<1e-4f?0:((q.x-a.x)*dx+(q.z-a.z)*dz)/len;t=t<0?0:(t>1?1:t);float x=a.x+dx*t-q.x,z=a.z+dz*t-q.z;return (float)Math.Sqrt(x*x+z*z);}
   // Keeps other Sims (the save's household, townies) out of the shot: the
   // household is frozen once; anyone standing in the camera corridor or the
   // work area is moved behind the stove. Only the disposable copy is affected.
   // Move a non-bench Sim behind the stove and stop what it was doing.
   private void Park(Sim s)
   {
    if(s==null||s.HasBeenDestroyed||s.Posture is Sims3.Gameplay.Objects.Vehicles.SittingInVehicle)return;
    if(!Frozen.ContainsKey(s.ObjectId.Value)){Frozen[s.ObjectId.Value]=true;s.Autonomy.IncrementAutonomyDisabled();Log("VIEW_FREEZE; sim="+s.FullName);}
    Vector3 p=Stove.Position,f=Stove.ForwardVector,to,fw;World.FindGoodLocationParams fgl=new World.FindGoodLocationParams(p-f*5f-Right(Stove)*3f);
    if(!World.FindGoodLocation(s.ObjectId,fgl,out to,out fw))return;
    try{s.InteractionQueue.CancelAllInteractions();}catch(ResetException){throw;}catch(Exception){}
    Vector3 from=s.Position;s.SetPosition(to);s.SetForward(f);Log("VIEW_CLEAR; sim="+s.FullName+"; from="+from+"; to="+to);
   }
   public void ClearView()
   {
    Vector3 p=Stove.Position,f=Stove.ForwardVector;Vector3 work=p+f*1.3f;
    foreach(Sim s in Sims3.Gameplay.Queries.GetObjects<Sim>(p,12f))
    {
     if(s==null||s==Chef||s==Waiter||s==Kid||s.HasBeenDestroyed)continue;
     if(SegmentDistance(s.Position,Eye,Target)>1.4f&&SegmentDistance(s.Position,work,work)>2.4f)continue;
     Park(s);
    }
   }
   // Lot objects between the camera and the stove (cabinets, plants, lamps)
   // are hidden once, when the fixture is built, so later scene props never are.
   private void HideBlockers()
   {
    Vector3 mid=(Eye+Target)*0.5f;float reach=(Eye-Target).Length()*0.5f+1.5f;
    foreach(GameObject o in Sims3.Gameplay.Queries.GetObjects<GameObject>(mid,reach))
    {
     if(o==null||o is Sim||o.HasBeenDestroyed||Owned.Contains(o)||Hidden.ContainsKey(o.ObjectId.Value))continue;
     if(o.Parent!=null&&(o.Parent==Stove||o.Parent==Chef||o.Parent==Waiter||o.Parent==Tray))continue;
     Vector3 q=o.Position;if(SegmentDistance(q,Eye,Target+(Eye-Target)*0.15f)>1.4f)continue;
     Hidden[o.ObjectId.Value]=true;o.SetHiddenFlags(HiddenFlags.Model);Log("VIEW_HIDE; object="+o.GetType().Name+"; position="+q);
    }
   }
   private readonly Dictionary<ulong,bool> Hidden=new Dictionary<ulong,bool>();
   private Sim Spawn(CASAgeGenderFlags gender,Vector3 at,string role)
   {
    SimDescription d=Genetics.MakeSim(CASAgeGenderFlags.Adult,gender,GameUtils.GetCurrentWorld(),uint.MaxValue);if(d==null)return null;
    d.FirstName="Bench";d.LastName=role;House.Add(d);Sim s=d.Instantiate(at);if(s==null)return null;
    s.Autonomy.IncrementAutonomyDisabled();Log("FIXTURE_SIM; role="+role+"; id="+s.ObjectId+"; desc="+d.SimDescriptionId);return s;
   }
   // Fixed diagonal camera on the stove front, both workers in frame.
   public void Frame()
   {
    Vector3 p=Stove.Position,f=Stove.ForwardVector,r=Right(Stove);
    Vector3 target=p+f*0.9f+new Vector3(0,0.9f,0);Vector3 eye=p+f*4.2f+r*2.6f+new Vector3(0,2.4f,0);
    Eye=eye;Target=target;
    try{CameraController.SetPositionAndTarget(eye,target);Log("CAMERA; eye="+eye+"; target="+target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}
   }
   // Side view of the chef at ChefRoute (he faces the stove, so the default
   // camera only sees his back): arms, props and any T-pose are visible. The
   // waiter steps out of the shot while the chef works.
   public void FrameChef()
   {
    Vector3 p=Stove.Position,f=Stove.ForwardVector,r=Right(Stove);
    if(Waiter!=null&&!Waiter.HasBeenDestroyed){Vector3 to,fw;if(World.FindGoodLocation(Waiter.ObjectId,new World.FindGoodLocationParams(p-r*4.5f+f*1.5f),out to,out fw)){Waiter.SetPosition(to);Waiter.SetForward(r);}}
    Vector3 target=p+f*0.75f+new Vector3(0,1.0f,0);Vector3 eye=p+f*1.6f+r*3.1f+new Vector3(0,1.7f,0);
    Eye=eye;Target=target;
    try{CameraController.SetPositionAndTarget(eye,target);Log("CAMERA_CHEF; eye="+eye+"; target="+target);}catch(Exception ex){Log("CAMERA_ERROR; "+ex.Message);}
   }
   private bool Validate(){return Bootstrap.Ready&&TestWorld&&!sDone;}
   private bool ChefAtStove(Sim a)
   {
    if(!a.RouteToSlotAndCheckInUse(Stove,RestaurantService.ChefRoute))throw new InvalidOperationException("chef route failed");
    a.SetForward(Stove.GetForwardOfSlot(RestaurantService.ChefRoute));FrameChef();return true;
   }
   // Production order (RestaurantService prepare): simmer x ChefLoopCount(skill), then the platter scene.
   private bool RunSimmer(Sim a)
   {
    int skill=a.SkillManager.GetSkillLevel(Sims3.Gameplay.Skills.SkillNames.Cooking),loops=RestaurantRules.ChefLoopCount(skill);
    using(RestaurantScene scene=new RestaurantScene(a,Party,Validate)){bool ok=scene.Simmer(Stove,loops);Log("SIMMER_RESULT; skill="+skill+"; loops="+loops+"; ok="+ok+"; failure="+scene.Failure);return ok;}
   }
   private void HideTray(){Tray.SetHiddenFlags(HiddenFlags.Everything);if(Tray.Dome!=null)Tray.Dome.SetHiddenFlags(HiddenFlags.Everything);}
   public void Simmer(ScenarioResult r)
   {
    Step(r,"simmer",400,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;HideTray();},delegate(Sim a){ChefAtStove(a);return RunSimmer(a);});
   }
   public void Prepare(ScenarioResult r)
   {
    Step(r,"prepare",500,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;HideTray();},delegate(Sim a){
      ChefAtStove(a);if(!RunSimmer(a))return false;
      Tray.SetHiddenFlags(HiddenFlags.Nothing);if(Tray.Dome!=null)Tray.Dome.SetHiddenFlags(HiddenFlags.Nothing);
      using(RestaurantScene scene=new RestaurantScene(a,Party,Validate)){bool ok=scene.Cook(Stove,Tray,1);Log("COOK_RESULT; variant=1; ok="+ok+"; failure="+scene.Failure);return ok;}
     });
   }
   public void Cook(ScenarioResult r,int variant)
   {
    int[] variants=variant==0?new int[]{1,2,3}:new int[]{variant};
    foreach(int v in variants)
    {
     int cv=v;
     Step(r,"cook"+cv,150,delegate(out Sim a,out GameObject t){a=Chef;t=Stove;Tray.SetHiddenFlags(HiddenFlags.Everything);if(Tray.Dome!=null)Tray.Dome.SetHiddenFlags(HiddenFlags.Everything);},
      delegate(Sim a){
       ChefAtStove(a);
       using(RestaurantScene scene=new RestaurantScene(a,Party,Validate)){bool ok=scene.Cook(Stove,Tray,cv);Log("COOK_RESULT; variant="+cv+"; ok="+ok+"; failure="+scene.Failure);return ok;}
      });
    }
   }
   public void PickupCarry(ScenarioResult r)
   {
    Step(r,"pickup_carry",150,delegate(out Sim a,out GameObject t){
      a=Waiter;t=Stove;
      if(Tray.Parent!=Stove){if(Tray.Parent!=null)Tray.UnParent();Tray.ParentToSlot(Stove,RestaurantService.TrayPass);}
      Tray.SetHiddenFlags(HiddenFlags.Nothing);if(Tray.Dome!=null)Tray.Dome.SetHiddenFlags(HiddenFlags.Nothing);},
     delegate(Sim a){
      if(!a.RouteToSlotAndCheckInUse(Stove,RestaurantService.TrayRoute))throw new InvalidOperationException("waiter route failed");
      a.SetForward(Stove.GetForwardOfSlot(RestaurantService.TrayRoute));Frame();
      bool ok;
      using(RestaurantScene scene=new RestaurantScene(a,Party,Validate)){ok=scene.PickUp(Tray);Log("PICKUP_RESULT; ok="+ok+"; failure="+scene.Failure+"; inHand="+(a.GetObjectInRightHand()==Tray));}
      if(!ok)return false;
      bool held=RestaurantTrayCarry.Hold(a,Tray);Log("CARRY_HOLD; ok="+held+"; posture="+(a.Posture==null?"none":a.Posture.GetType().Name)+"; carryDriver="+(a.CarryStateMachine==null?"none":a.CarryStateMachine.Name));
      if(!held)return false;
      Vector3 away=Stove.Position+Stove.ForwardVector*4.5f;bool routed=a.RouteToPointRadialRange(away,0.2f,0.8f);Log("CARRY_WALK; routed="+routed+"; position="+a.Position);
      Simulator.Sleep(90);
      RestaurantTrayCarry.Release(a,Tray);Log("CARRY_RELEASED; inHand="+(a.GetObjectInRightHand()==Tray));
      if(Tray.Parent!=null)Tray.UnParent();Tray.ParentToSlot(Stove,RestaurantService.TrayPass);
      return true;
     });
   }
   // The base kitchen (stove, tray, podium, table) serves the cooking scenarios. A business
   // scenario on the home lot retires it first: left in place it sat in the new layout (a stove
   // two metres from the podium, a third stove in the restaurant) and blocked the routes.
   public bool KitchenRetired;
   public void RetireKitchen(string by)
   {
    if(KitchenRetired)return;KitchenRetired=true;int n=0;
    foreach(Sim s in new Sim[]{Chef,Waiter})if(s!=null&&!s.HasBeenDestroyed&&Tray!=null){try{RestaurantTrayCarry.Release(s,Tray);}catch(ResetException){throw;}catch(Exception){}}
    GameObject dome=Tray==null?null:Tray.Dome;
    foreach(GameObject o in new GameObject[]{Chair,Chair2,Table,Stand,dome,Tray,Stove})if(o!=null&&!o.HasBeenDestroyed){try{o.Destroy();n++;}catch(ResetException){throw;}catch(Exception ex){Log("FIXTURE_RETIRE_FAIL; "+ex.Message);}}
    Log("FIXTURE_KITCHEN_RETIRED; by="+by+"; objects="+n);
   }
   // Plans a real TS3 route from the lot entry to each object's routing slots. strict: every
   // routing slot (the worker's and the customer's side) must be reachable, not just one.
   internal bool Reach(Sim router,Lot lot,List<KeyValuePair<string,GameObject>> objects,out string why)
   {
    why="";if(router==null||lot==null){why="no router";return false;}Vector3 start=lot.EntryPoint();
    foreach(KeyValuePair<string,GameObject> kv in objects){
     GameObject o=kv.Value;if(o==null||o.HasBeenDestroyed)continue;bool strict=kv.Key.StartsWith("!");string what=strict?kv.Key.Substring(1):kv.Key;
     int good=0,total=0;string via="";
     try{
      Slot[] slots=Slots.GetRoutingSlotNames(o.ObjectId);
      if(slots!=null&&slots.Length>0){
       foreach(Slot sl in slots){total++;Route r=router.CreateRoute();r.PlanToSlotFromPoint(start,o,sl);bool ok=r.PlanResult.Succeeded();if(ok)good++;via+=sl+"="+(ok?"ok":"no")+",";}
      }else{total=1;Route r=router.CreateRoute();r.PlanToPointRadialRangeFromPoint(start,o,o.Position,0.6f,1.8f);if(r.PlanResult.Succeeded())good=1;via="radial";}
     }catch(ResetException){throw;}catch(Exception ex){via="error:"+ex.Message;}
     bool pass=strict?good==total&&total>0:good>0;
     Log("FIXTURE_REACH; what="+what+"; id="+o.ObjectId+"; position="+o.Position+"; forward="+o.ForwardVector+"; reachable="+good+"/"+total+"; strict="+strict+"; ok="+pass+"; via="+via);
     if(!pass)why+=what+"("+good+"/"+total+") ";
    }
    return why.Length==0;
   }
   public void Cleanup()
   {
    try{
     foreach(Sim s in new Sim[]{Chef,Waiter})if(s!=null&&!s.HasBeenDestroyed){if(Tray!=null)RestaurantTrayCarry.Release(s,Tray);}
     foreach(GameObject o in Owned)if(o!=null&&!o.HasBeenDestroyed)o.Destroy();
     Log("CLEANUP; objects="+Owned.Count);
    }catch(Exception ex){Log("CLEANUP_ERROR; "+ex.Message);}
   }
  }
 }
 public sealed class BenchAction:Interaction<Sim,GameObject>
 {
  public sealed class Definition:InteractionDefinition<Sim,GameObject,BenchAction>
  {
   public readonly string Label;public readonly BenchStep Step;public readonly Bench.Runner Owner;
   public Definition(string label,BenchStep step,Bench.Runner owner){Label=label;Step=step;Owner=owner;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return "OFB Bench: "+Label;}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return true;}
  }
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null)return false;
   Bench.Log("STEP_BEGIN; "+d.Label+"; actor="+Actor.ObjectId);
   try{d.Owner.Ok=d.Step(Actor);return d.Owner.Ok;}
   catch(ResetException){d.Owner.Error="reset";throw;}
   catch(Exception ex){d.Owner.Error=ex.GetType().Name+": "+ex.Message;Bench.Log("STEP_ERROR; "+d.Label+"; "+ex);return false;}
   finally{d.Owner.Done=true;}
  }
 }
}
