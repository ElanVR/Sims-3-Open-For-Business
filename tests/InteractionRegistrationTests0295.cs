using System;
using System.Collections.Generic;
class InteractionRegistrationTests0295 {
 static int checks;
 static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static string Key(InteractionDefinition d){EmployeeManagement.Definition employee=d as EmployeeManagement.Definition;return d.GetType().FullName+":"+(employee==null?d.Key:employee.Action+"/"+employee.Job);}
 static void Probe(GameObject o,Action bind,int count,string label){
  ForeignDefinition foreign=new ForeignDefinition();o.AddInteraction(foreign);bind();
  // Inject the persisted duplicates of a previous session, interleaved with a native pair.
  List<InteractionObjectPair> snapshot=new List<InteractionObjectPair>(o.Interactions);
  foreach(InteractionObjectPair pair in snapshot)if(pair.InteractionDefinition!=foreign){o.AddInteraction(pair.InteractionDefinition);o.AddInteraction(pair.InteractionDefinition);}
  for(int pass=0;pass<12;pass++){
   bind();Check(o.Interactions.Count==count+1,label+" count after rebind "+pass);
   HashSet<string> seen=new HashSet<string>();foreach(InteractionObjectPair pair in o.Interactions)Check(seen.Add(Key(pair.InteractionDefinition)),label+" duplicate command "+Key(pair.InteractionDefinition));
   Check(o.Interactions.Contains(snapshot[0])&&o.Interactions[0].InteractionDefinition==foreign,label+" native pair identity and order");
  }
 }
 static void Main(){
  Console.OutputEncoding=System.Text.Encoding.UTF8;
  Sim employee=new Sim();Probe(employee,delegate{EmployeeManagement.Bind(employee);},21,"employee");
  ShopDisplay display=new ShopDisplay();Probe(display,delegate{ShopFixtures.Bind(display);},2,"display");
  CommercialSign sign=new CommercialSign();Probe(sign,delegate{CommercialBusiness.NewWorldForTest();CommercialBusiness.Bind(sign);},1,"commercial sign across load");
  CarDisplay platform=new CarDisplay();Probe(platform,delegate{CommercialBusiness.NewWorldForTest();CommercialBusiness.Bind(platform);},5,"car platform across load");
  TicketMachine ticket=new TicketMachine();Probe(ticket,delegate{CommercialBusiness.NewWorldForTest();CommercialBusiness.Bind(ticket);},6,"ticket across load");
  for(int n=0;n<12;n++)CommercialBusiness.Bind(ticket);Check(ticket.Interactions.Count==7,"normal cached ticket rebinding");
  RestaurantHostStand host=new RestaurantHostStand();Probe(host,delegate{RestaurantInteractions.Bind(host);},17,"restaurant host");
  RestaurantStove stove=new RestaurantStove();Probe(stove,delegate{RestaurantInteractions.Bind(stove);},3,"restaurant stove");
  Sim diner=new Sim();Probe(diner,delegate{RestaurantInteractions.Bind(diner);},6,"restaurant diner");
  Table table=new Table();Probe(table,delegate{RestaurantInteractions.Bind(table);},6,"restaurant table");
  Registry.Current=null;RestaurantInteractions.Bind(host);Check(host.Interactions.Count==2,"old restaurant commands removed when lot unregistered");Registry.Current=new BusinessData();
  FittingBooth booth=new FittingBooth();Probe(booth,delegate{ClothingBoothInteractions.Bind(booth);},8,"booth including both wardrobes and four romance branches");
  ClothingRack rack=new ClothingRack();Probe(rack,delegate{ClothingRetail.Bind(rack);},5,"rack");
  SalonChair chair=new SalonChair();Probe(chair,delegate{SalonService.Bind(chair);},7,"salon");
  InventionWorkbench workbench=new InventionWorkbench();Probe(workbench,delegate{Crafting.Bind(workbench);},1,"craft station");
  StylingStation stylist=new StylingStation();Probe(stylist,delegate{Crafting.Bind(stylist);},1,"native styling station");
  foreach(EmployeeManagement.Command c in Enum.GetValues(typeof(EmployeeManagement.Command))){
   if(c==EmployeeManagement.Command.Assign){foreach(StaffJob j in Enum.GetValues(typeof(StaffJob)))if(j!=StaffJob.Manager){var d=new EmployeeManagement.Definition(c,j);Console.WriteLine("MENU\tEmployeeManagement\tAssign/"+j+"\t"+String.Join("/",d.GetPath(false))+"/"+d.Name());}}
   else {var d=new EmployeeManagement.Definition(c,StaffJob.Sales);Console.WriteLine("MENU\tEmployeeManagement\t"+c+"\t"+String.Join("/",d.GetPath(false))+"/"+d.Name());}
  }
  foreach(BusinessSocial.Mode m in Enum.GetValues(typeof(BusinessSocial.Mode))){var d=new BusinessSocial.Definition(m);Console.WriteLine("MENU\tBusinessSocial\t"+m+"\t"+String.Join("/",d.GetPath(false))+"/"+d.Name());}
  Console.WriteLine(checks+" assertions passed; native routing and UI not executed.");
 }
}
