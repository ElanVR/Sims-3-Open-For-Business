// Production clothing event methods, with the unified sink replaced by a recording boundary.
// Persistent file I/O is verified separately against OFBDebug itself.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;
public static class ClothingDiagnosticEpisodeTests
{
 static int checks;static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
 static bool Logged(string value){return Bootstrap.Logs.Exists(delegate(string line){return line.Contains(value);});}
 public static int Main(){try{
  ClothingDiagnostics.Reset();Sim player=new Sim(1737),npc=new Sim(308);GameObject booth=new GameObject();
  OFBDebug.Enabled=false;ClothingDiagnostics.Begin("try-on",player,booth);ClothingDiagnostics.Record("try-on","OFF_SENTINEL",player,booth);
  Check(Bootstrap.Logs.Count==0&&ClothingDiagnostics.Recent=="","off mode does not retain or write clothing traces");
  player.ThrowDescription=true;ClothingDiagnostics.Record("try-on","OFF_HOSTILE",player,booth);player.ThrowDescription=false;Check(Bootstrap.Logs.Count==0,"off guard runs before native Sim identity access");
  OFBDebug.Enabled=true;ClothingDiagnostics.Begin("try-on",player,booth);ClothingDiagnostics.Record("selector","CAS returned",player,booth);ClothingDiagnostics.Record("try-on","carry garments",player,booth);ClothingDiagnostics.Record("try-on","exception; absent carry actor trashbag",player,booth);ClothingDiagnostics.Record("try-on","end; success=False",player,booth);
  Check(Logged("begin episode")&&Logged("actor=1737")&&Logged("target=99")&&Logged("exit=None"),"episode records actor, target and current exit state");
  for(int n=0;n<200;n++)ClothingDiagnostics.Record("scene","NPC browse "+n,npc,booth);
  Check(Logged("absent carry actor trashbag")&&Logged("CAS returned")&&Logged("carry garments")&&Logged("NPC browse 0;")&&Logged("NPC browse 199;"),"complete manual episode and every unrelated event reach the unified sink");
  Check(!ClothingDiagnostics.Recent.Contains("NPC browse 0;")&&ClothingDiagnostics.Recent.Contains("NPC browse 199;"),"short in-memory view does not limit the complete sink history");
  int records=Bootstrap.Logs.Count;ClothingDiagnostics.Shutdown();Check(!ClothingDiagnostics.Recent.Contains("NPC browse")&&Bootstrap.Logs.Count==records&&Logged("absent carry actor"),"shutdown clears only temporary view, preserving records already sent to the writer");
  ClothingDiagnostics.Reset();Check(Bootstrap.Logs.Count==records,"new-world reset cannot delete or replace the accumulated sink");
  for(int n=0;n<12;n++){ClothingDiagnostics.Begin("wardrobe",player,booth);ClothingDiagnostics.Record("wardrobe","episode "+n,player,booth);ClothingDiagnostics.Record("wardrobe","end; success=False",player,booth);}
  Check(Logged("episode 0;")&&Logged("episode 11;"),"central stream preserves all episodes rather than only eight failed snapshots");
  ClothingDiagnostics.Reset();ClothingDiagnostics.Record("outfit","UI selected; expected=ABCD; actual=ABCD; exact=True",player,booth);for(int n=0;n<100;n++)ClothingDiagnostics.Record("scene","unrelated checkout "+n,npc,booth);
  Check(Logged("expected=ABCD; actual=ABCD; exact=True"),"exact outfit-key selection survives later scene noise in the central stream");ClothingDiagnostics.Record("outfit","trial apply; expected=ABCD; actual=DCBA; exact=False",player,booth);Check(Logged("expected=ABCD; actual=DCBA; exact=False"),"outfit mismatch is written in order without requiring a manual dump");
  ClothingDiagnostics.Record("empty",null,null,null);Check(Logged("action=empty; stage=; actor=0; target=0; exit=none"),"missing actor and target are explicit and safe");
  Bootstrap.FailTrace=true;ClothingDiagnostics.Record("trace","ordinary sink failure",player,booth);Bootstrap.FailTrace=false;ClothingDiagnostics.Record("trace","AFTER_FAILURE",player,booth);Check(Logged("AFTER_FAILURE"),"logging failure cannot prevent later gameplay observations");
  player.ThrowDescription=true;ClothingDiagnostics.Record("native","ordinary identity failure",player,booth);player.ThrowDescription=false;Check(Logged("CLOTHING_OBSERVER_ERROR; action=native"),"ordinary native identity failure is reported without escaping observer");
  records=Bootstrap.Logs.Count;OFBDebug.Enabled=false;ClothingDiagnostics.Record("off","LATE_OFF_SENTINEL",player,booth);Check(Bootstrap.Logs.Count==records&&!Logged("LATE_OFF_SENTINEL")&&ClothingDiagnostics.Recent=="","off immediately suppresses recording and hides the temporary view");
  ClothingDiagnostics.Reset();ClothingDiagnostics.Shutdown();Check(Bootstrap.Logs.Count==records&&!OFBDebug.Enabled,"cleanup does not reactivate diagnostics or emit late writes");
  Console.WriteLine("Clothing passive diagnostic episodes PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.SimIFace{public struct ObjectGuid{public static readonly ulong InvalidObjectGuid=0;}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public ulong ObjectId=99;}}
namespace Sims3.Gameplay.Actors{public class Description{public ulong SimDescriptionId;}public class Sim:GameObject{private Description Data;public bool ThrowDescription;public Description SimDescription{get{if(ThrowDescription)throw new Exception("identity fixture");return Data;}}public string ExitReason="None";public Sim(ulong id){Data=new Description{SimDescriptionId=id};}}}
namespace Elanvr.OpenForBusiness{public static class OFBDebug{public static bool Enabled;}public static class Bootstrap{public static bool FailTrace;public static List<string> Logs=new List<string>();public static void Trace(string text){if(FailTrace)throw new Exception("trace fixture");Logs.Add(text);}}}
