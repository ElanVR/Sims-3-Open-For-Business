from pathlib import Path
B=Path(__file__).resolve().parents[1]
def patch(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8')
 if new in s:return
 if old not in s:raise ValueError('Missing exact fixture '+file+' '+old[:70])
 p.write_text(s.replace(old,new),encoding='utf8')
patch('tests/RestaurantSeatedTests.cs','public enum RestaurantTask{Seat,Eat,Cook}','public enum RestaurantTask{Seat,Eat,Cook,DrinkWater}')
patch('tests/RestaurantSeatedTests.cs','public class RestaurantParty{}','public class RestaurantParty{public int ServiceVersion;public bool BatchDelivered,BatchReady;public List<RestaurantDiner> Diners=new List<RestaurantDiner>();}')
patch('tests/RestaurantSeatedTests.cs','public bool Served,Eaten;}','public bool Served,Eaten,Removed,Ordered,WaterRequested;public uint FoodGuid;}')
patch('tests/RestaurantFlowTests.cs','public static bool QueueBill(Sim s,RestaurantParty p){','public static bool QueueDash(Sim s,RestaurantParty p){return Q(s,p,null,RestaurantTask.LeaveWithoutPaying);}public static bool QueueBill(Sim s,RestaurantParty p){')
