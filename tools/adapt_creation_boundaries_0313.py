from pathlib import Path
B=Path(__file__).resolve().parents[1]
def update(name,old,new):
 p=B/name;s=p.read_text(encoding='utf8');assert old in s,name;p.write_text(s.replace(old,new),encoding='utf8')
def main():
 update('tests/run_tests.py',"for declaration in ['public static void PhoneAction']:","for declaration in ['public static bool StartBusiness','public static void PhoneAction']:")
 update('tests/run_tests.py',"generated=OUT/'RestaurantRegistrationHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.UI;", "generated=OUT/'RestaurantRegistrationHost.cs';generated.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.UI;")
 update('tests/RestaurantRegistrationTests.cs','using Sims3.Gameplay.Actors;using Sims3.UI;','using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.UI;')
 update('tests/RestaurantRegistrationTests.cs','namespace Sims3.Gameplay.Actors{public class Sim{public object LotHome,LotCurrent;','namespace Sims3.Gameplay.Core{public class Lot{}}\nnamespace Sims3.Gameplay.Actors{public class Sim{public Lot LotHome,LotCurrent;')
 update('tests/RestaurantRegistrationTests.cs','public class BusinessData{public BusinessKind Kind;','public class BusinessData{public ulong LotId,OwnerSimId;public bool Open;public BusinessKind Kind;')
 update('tests/RestaurantRegistrationTests.cs','public static double Now;public static void Notify','public static double Now;public static void Trace(string text){}public static void Notify')
 update('tests/RestaurantRegistrationTests.cs','public static void SetOpen(BusinessData b,bool open){if(open)Opened++;else Closed++;}','public static bool SetOpen(BusinessData b,bool open){b.Open=open;if(open)Opened++;else Closed++;return true;}')
 update('tests/RestaurantRegistrationTests.cs','object lot=new object();','Lot lot=new Lot();')
 update('tests/RestaurantRegistrationTests.cs','actor.LotCurrent=new object();','actor.LotCurrent=new Lot();')
 update('tools/verify_manager_ui_0290.py',"declarations=['public static void PhoneAction('","declarations=['public static bool StartBusiness(','public static void PhoneAction('")
 update('tests/ManagerUiBoundary.cs','public static double Now=100;public static int Notices;','public static double Now=100;public static int Notices;public static void Trace(string text){}')
 print('Creation fixtures extract the shared production start method')
if __name__=='__main__':main()
