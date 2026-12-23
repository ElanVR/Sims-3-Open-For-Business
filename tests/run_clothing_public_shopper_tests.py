"""Execute player clothing purchase, parcel escrow and checkout admission.

Production methods are extracted unchanged; native UI, animation, world and
checkout dispatch are bounded doubles. The native checkout core has its own
regression suites and is not replaced in the mod.
"""
from pathlib import Path
import subprocess,json,sys,hashlib
B=Path(__file__).resolve().parents[1]
def member(s,label):
 a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
source=(B/'src/ClothingInteractions.cs').read_text(encoding='utf8');buy=source[source.index('public sealed class ClothingBuy:'):source.index('public static class ClothingActions')]
run=member(buy,'protected override bool Run()')
actions=''.join(member(source,label)for label in ['public static bool CanShop(','public static bool Affordable(','public static ClothingParcel Parcel(','public static bool RouteRack(','public static ClothingOutfitLine Select(Sim actor,SimDescription recipient,ClothingCategory category,bool purchase)','public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int stock,int budget,int unitPrice,ClothingCategory category)','public static void Release(','public static bool GetAndTake('])
community=(B/'src/ClothingCommunity.cs').read_text(encoding='utf8');retail=(B/'src/ClothingRetail.cs').read_text(encoding='utf8');session=(B/'src/BusinessSession.cs').read_text(encoding='utf8')
code='using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;namespace Elanvr.OpenForBusiness{'
code+='public class ProductionBuy:NativeAction{public class Definition{public bool ForOther;public ClothingCategory? Category;}protected bool Autonomous{get{return false;}}'+run+'}'
# Remote business travel is native-only: here the Sim is always on the rack's lot.
code+='public static class BusinessTravel{public static Lot LotOf(Sim s){return s==null?null:s.LotCurrent;}public static bool Arrive(object a,object t,bool auto){return true;}}'
code+='public static partial class ClothingActions{'+actions+'}'
code+='public static class ClothingCommunity{'+''.join(member(community,label)for label in ['public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int budget,ClothingCategory category)','public static bool QueuePlayerCheckout(','public static int Price('])+'}'
code+='public static class ClothingRetail{'+''.join(member(retail,label)for label in ['public static bool IsFixture(','private static void Sync(','public static bool Take('])+'}'
code+='public partial class BusinessSession{'+''.join(member(session,label)for label in ['public VisitData Find(','public bool IsReserved(','public VisitData AdmitPlayer(','public void BeginCheckout('])+'}'+'}'
host=B/'build/ClothingPublicProductionHost.cs';host.write_text(code,encoding='utf8');files=[host,B/'tests/ClothingPublicShopperTests.cs',B/'src/ClothingRackUse.cs',B/'src/ClothingCategoryMenu.cs',B/'src/ClothingRules.cs'];exe=B/'build/ClothingPublicShopperTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:ClothingPublicShopperTests','/out:'+str(exe)]+[str(p)for p in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);(B/'build/clothing_public_shopper_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,stdout=p.stdout,stderr=p.stderr,native_game_executed=False,production_sha256={name:hashlib.sha256((B/'src'/name).read_bytes()).hexdigest()for name in ['ClothingInteractions.cs','ClothingCommunity.cs','ClothingRetail.cs','ClothingRackUse.cs','BusinessSession.cs']}),indent=2),encoding='utf8');raise SystemExit(p.returncode)
