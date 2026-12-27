using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.SimIFace;using Sims3.UI;using Sims3.UI.Hud;
class BusinessMemoriesTests0410{
 static int checks;static void Check(bool yes,string why){if(!yes)throw new Exception(why);checks++;}
 static Sim sim;static void Reset(){sim=new Sim();Registry.OwnerSim=sim;Registry.Talent=new TalentData();LifeEventManager.Full=false;Simulator.Slept=0;Bootstrap.Errors=0;}
 static int Count{get{return sim.SimDescription.LifeEventManager.Texts.Count;}}static string Last{get{return sim.SimDescription.LifeEventManager.Texts[Count-1];}}
 static int Main(){try{
  BusinessData b=new BusinessData{LotId=5,OwnerSimId=1};
  Reset();BusinessMemories.Opened(b,false);Check(Count==1&&Last.StartsWith("Abrió su primer negocio/")&&sim.SimDescription.LifeEventManager.Visible==1,"first business");Check(sim.SimDescription.LifeEventManager.Nature==LifeEventNature.Positive,"good memory");Check(World.Framed==2,"photo of the owner and the lot");
  BusinessMemories.Opened(b,false);Check(Count==1,"only the first one");Reset();BusinessMemories.Opened(b,true);Check(Count==0,"owners from older saves already had one");BusinessMemories.Opened(b,false);Check(Count==0,"and never get it late");
  Reset();BusinessMemories.TopRank(b);BusinessMemories.Award(b);Check(Count==2&&Last.StartsWith("Ganó el premio"),"rank and award");
  b.PublicCommunity=true;BusinessMemories.TopRank(b);Check(Count==2,"public shops have no owner");b.PublicCommunity=false;
  for(int k=0;k<7;k++)for(int n=0;n<=1000;n+=37){Reset();BusinessMemories.Badge(sim,(BadgeKind)k,n,Math.Min(1000,n+37));bool gold=BusinessRules.BadgeLevel(n)<3&&BusinessRules.BadgeLevel(Math.Min(1000,n+37))==3;Check(Count==(gold?1:0),"gold badge "+k+" from "+n);if(gold)Check(World.Framed==1,"photo of the Sim only");}
  Reset();sim.IsSelectable=false;BusinessMemories.TopRank(b);Check(Count==0,"only the player's household");Reset();GameUtils.Installed=false;BusinessMemories.TopRank(b);Check(Count==0,"needs Generations");GameUtils.Installed=true;
  Reset();Sims3.Gameplay.UI.OptionsModel.Mode=OptionsDialog.MemoriesMode.Disabled;BusinessMemories.TopRank(b);Check(Count==0,"memories switched off");Sims3.Gameplay.UI.OptionsModel.Mode=OptionsDialog.MemoriesMode.NotificationsDisabled;BusinessMemories.TopRank(b);Check(Count==1,"only notices switched off");Sims3.Gameplay.UI.OptionsModel.Mode=OptionsDialog.MemoriesMode.Enabled;
  Reset();LifeEventManager.Full=true;BusinessMemories.TopRank(b);Check(Count==0,"full scrapbook");Reset();sim.LotCurrent.IsActive=false;World.Framed=0;BusinessMemories.TopRank(b);Check(Count==1&&World.Framed==0,"away from view: no photo");
  Check(BusinessMemories.Gendered("a|b",false)=="a"&&BusinessMemories.Gendered("a|b",true)=="b"&&BusinessMemories.Gendered("a",true)=="a","gendered wording");Check(Bootstrap.Errors==0,"no errors");
  for(int r=0;r<6;r++)foreach(int nice in new int[]{200,349,350,500,800})foreach(bool bad in new bool[]{false,true}){
   string all=string.Join(",",WorkbenchToyRules.WatchPhases(bad,nice,new int[]{r,r+1,r+2,r+3}));
   if(!bad)Check(all.StartsWith("CheerStart,")&&all.EndsWith(",CheerStop")&&all.Split(',').Length==6,"good clown "+all);
   else if(nice>=350)Check(all==(r%2==0?"Shocked":"Startle"),"scared "+all);
   else Check(all.StartsWith("LaughStart,")&&all.EndsWith(",LaughStop")&&all.Split(',').Length==5,"laughs "+all);
  }
  Check(!WorkbenchToyRules.Scares(200)&&!WorkbenchToyRules.Scares(349)&&WorkbenchToyRules.Scares(350)&&WorkbenchToyRules.Scares(500)&&WorkbenchToyRules.Scares(800),"mean Sims are not scared of the clown");Check(WorkbenchToyRules.ScareFun==-25&&WorkbenchToyRules.ScareBladder==-75,"scare cost");
  Console.WriteLine("Business memories and clown scare PASS; checks="+checks+"; native_game_executed=false");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation,Errors;public static void Trace(string t){}public static void Error(string s,Exception e){Errors++;}}
 public static class OFBLocalization{public static string Text(string s,params object[] a){return s;}}
 public enum BadgeKind{Sales,Cashier,Restock,Cosmetology,Flowers,Toys,Robotics}public static class BusinessRules{public static int BadgeLevel(float p){return Math.Max(0,Math.Min(3,(int)(p/333)));}}
 public class TalentData{public bool FirstBusinessRemembered;}public class BusinessData{public ulong LotId,OwnerSimId;public bool PublicCommunity;}
 public static class Registry{public static Sim OwnerSim;public static TalentData Talent;public static TalentData Talents(ulong id){return Talent;}public static Sim Owner(BusinessData b){return OwnerSim;}}
}
namespace Sims3.SimIFace{public class ResetException:Exception{}public enum ProductVersion{EP4}public static class GameUtils{public static bool Installed=true;public static bool IsInstalled(ProductVersion v){return Installed;}}public enum PaintingStyle{Normal}
 public struct ObjectGuid{public ObjectGuid(ulong n){}}public class ResourceKey{public static readonly ResourceKey kInvalidResourceKey=new ResourceKey();}
 public static class World{public static int Framed;public static ResourceKey CapturePhoto(PaintingStyle s,ObjectGuid[] o){Framed=o.Length;return new ResourceKey();}}
 public static class Simulator{public static int Slept;public static void Sleep(uint n){Slept++;}public static void AddObject(Sims3.UI.OneShotFunctionTask t){t.Run();}}
 public class VisualEffect{public enum TransitionType{SoftTransition}public static void FireOneShotEffect(string n,Sim s,Sim.FXJoints j,TransitionType t){}}}
namespace Sims3.UI{public delegate void Function();public class OneShotFunctionTask{Function f;public OneShotFunctionTask(Function g){f=g;}public void Run(){f();}}public class OptionsDialog{public enum MemoriesMode{Enabled,NotificationsDisabled,Disabled}}}
namespace Sims3.UI.Hud{public enum LifeEventNature{Neutral,Positive,Negative}public interface ILifeEvent{void UpdateNature(LifeEventNature n);}}
namespace Sims3.Gameplay{public static class GameStates{public static bool IsLiveState=true;}}namespace Sims3.Gameplay.UI{public static class OptionsModel{public static OptionsDialog.MemoriesMode Mode;public static OptionsDialog.MemoriesMode GetMemoryMode(){return Mode;}}}
namespace Sims3.Gameplay.Utilities{public class E{}}namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId=5;public bool IsActive=true;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong SimDescriptionId;public LifeEventManager LifeEventManager=new LifeEventManager();}}
namespace Sims3.Gameplay.ActorSystems{public class LifeEventManager{private class LifeEvent:ILifeEvent{public string Text;public LifeEventNature Nature;public LifeEvent(){}public LifeEvent(string a,string b,ResourceKey k){Text=a+"/"+b;}public void UpdateNature(LifeEventNature n){Nature=n;}}
 public static bool Full;public bool IsValid=true;public List<string> Texts=new List<string>();public int Visible;public LifeEventNature Nature;public bool HasReachedMaximumLimit(){return Full;}public void AddCustomLifeEvent(){throw new Exception("interactive");}private void AddCustomLifeEvent(LifeEvent e){Texts.Add(e.Text);Nature=e.Nature;}private void OnLifeEventBecameVisible(){Visible++;}}}
namespace Sims3.Gameplay.Actors{public class Sim{public enum FXJoints{HatGrip}public bool HasBeenDestroyed,IsSelectable=true,IsFemale;public ObjectGuid ObjectId;public Sims3.Gameplay.Core.Lot LotCurrent=new Sims3.Gameplay.Core.Lot();public Sims3.Gameplay.CAS.SimDescription SimDescription=new Sims3.Gameplay.CAS.SimDescription();}}
