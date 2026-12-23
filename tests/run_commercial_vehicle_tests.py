"""Real pickup/restock/checkout and vehicle hooks, existing inventory doubles."""
from pathlib import Path
import subprocess,json,sys
B=Path(__file__).resolve().parents[1]
def member(file,label):
 s=(B/'src'/file).read_text(encoding='utf8');a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
fixture=(B/'tests/RetailFlowTests.cs').read_text(encoding='utf8');fixture=fixture[fixture.index('namespace Sims3.SimIFace{'):]
fixture=fixture.replace('public enum Slot{A,B,RoutingSlot_0}','public enum Slot{A,B,RoutingSlot_0,ContainmentSlot_0=A}')
fixture=fixture.replace('public class GameObject{','public class GameObject:Sims3.SimIFace.IGameObject{').replace('public class Sim:GameObject{','public class Sim:GameObject{public Lot LotHome;public GameObject RoutedTarget;public float RoutedRadius;public bool RouteToObjectRadius(GameObject obj,float radius){RoutedTarget=obj;RoutedRadius=radius;return true;}')
fixture=fixture.replace('public class GameObject:Sims3.SimIFace.IGameObject{','public class GameObject:Sims3.SimIFace.IGameObject{public Vector3 PositionOnFloor{get{return Position;}}')
fixture=fixture.replace('public Lot LotHome;public GameObject RoutedTarget;', 'public Sims3.SimIFace.Route CreateRoute(){return new Sims3.SimIFace.Route();}public bool DoRoute(Sims3.SimIFace.Route route){RoutedTarget=route.Destination.mTargetObject;RoutedRadius=route.Destination.mfMaxRadius;return route.Success;}public Lot LotHome;public GameObject RoutedTarget;')
fixture='using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.SimIFace;'+fixture
f=B/'build/VehicleNativeBoundary.cs';f.write_text(fixture,encoding='utf8')
market=['public static int CostToRestock','public static bool Restock','private static bool Place','private static GameObject CloneTemplateForRestock','public static bool TakeForBasket','public static void ReturnBasket','private static void QueueReturn','public static void ProcessReturns','public static void MakeSign','private static string stockVariant','public static bool Sell','public static CheckoutResult PreflightCheckout','private static Inventory CheckoutFamilyInventory','private static string CheckoutInventoryState','private static CheckoutResult PrepareCheckout','public static CheckoutResult SettleCheckout','private sealed class BasketTrade']
text=(B/'src/Market.cs').read_text(encoding='utf8');header='using Sims3.Gameplay.Objects.Vehicles;'+text[:text.index('namespace Elanvr.OpenForBusiness')]
code=header+'namespace Elanvr.OpenForBusiness{public static partial class Market{'+''.join(member('Market.cs',m)for m in market)+'}public static class CommercialBusiness{'+''.join(member('CommercialBusiness.cs',m)for m in ['public static bool Fixture(','public static float BrowseRadius(','public static bool RouteBrowse(','public static bool NativeView(','public static bool RouteRestock(','public static void RemovedVehicle(','public static void PlacedVehicle(','public static void DeliveredVehicles('])+'}}'
code+='namespace Sims3.Gameplay.Objects.ElanvrBusiness{public partial class CarDisplay{'+member('CommercialObjects.cs','public override bool HandToolAllowPlacementInSlot(')+'}}'
h=B/'build/VehicleCommercialHost.cs';h.write_text(code,encoding='utf8')
from clothing_extension_fixture import generate as clothing
from mixed_legacy_fixture import generate as mixed
from shop_fixture_boundary import generate as fixture
files=[B/'src/DisplayRouting.cs',B/'tests/VehicleRouteBoundary.cs',fixture(B,'CommercialVehicleTests'),f,h,B/'tests/CommercialVehicleTests.cs',clothing(B,'RetailFlowTests'),mixed(B,'RetailFlowTests')]+[B/'src'/n for n in ['BasketItem.cs','Transaction.cs','CheckoutResult.cs','ClothingDelivery.cs','ClothingRules.cs']]
exe=B/'build/CommercialVehicleTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+list(map(str,files)),capture_output=True,text=True);print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/commercial_vehicle_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8');sys.exit(p.returncode)
