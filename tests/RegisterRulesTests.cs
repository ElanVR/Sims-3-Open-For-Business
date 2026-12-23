using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
class Ticket:ICheckoutTicket
{
 public ulong CustomerId{get;set;}public double Joined{get;set;}public bool Waiting{get;set;}public bool Dispatched{get;set;}public bool Done{get;set;}public ulong CashierId{get;set;}public ulong TillId{get;set;}
}
class RegisterRulesTests
{
 static int checks;static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static Ticket T(ulong id,double joined){return new Ticket{CustomerId=id,Joined=joined,Waiting=true};}
 static void Main()
 {
  Ticket first=T(10,5),second=T(20,6),third=T(30,7);List<Ticket> line=new List<Ticket>{third,second,first};
  Check(RegisterRules.CanDispatch(first,line,100,200),"oldest served despite shuffled storage");
  Check(!RegisterRules.CanDispatch(second,line,100,200),"later customer cannot jump queue");
  first.Dispatched=true;first.CashierId=100;first.TillId=200;
  Check(!RegisterRules.CanDispatch(second,line,100,201),"cashier not assigned twice");
  Check(!RegisterRules.CanDispatch(second,line,101,200),"register not assigned twice");
  Check(RegisterRules.CanDispatch(second,line,101,201),"second till can work concurrently");
  second.Dispatched=true;second.CashierId=101;second.TillId=201;
  Check(!RegisterRules.CanDispatch(third,line,101,201),"both active customers reserve places");
  first.Done=true;Check(RegisterRules.CanDispatch(third,line,100,200),"completed receipt releases slot");
  first.Done=false;first.Dispatched=false;Check(!RegisterRules.CanDispatch(third,line,100,200),"cancelled checkout retries without losing place");
  first.Waiting=false;Check(RegisterRules.CanDispatch(third,line,100,200),"departed customer does not block line");
  first.Waiting=true;first.Joined=7;first.CustomerId=1;Check(!RegisterRules.CanDispatch(third,line,100,200),"equal times use deterministic identifier");
  Check(!RegisterRules.CanDispatch(second,line,102,202),"already dispatched customer cannot pay twice");
  Check(!RegisterRules.CanDispatch(third,line,0,200)&&!RegisterRules.CanDispatch(third,line,100,0),"no phantom cashier or register");
  Check(!RegisterRules.CanDispatch<Ticket>(null,line,100,200),"null ticket rejected");
  for(int badge=0;badge<4;badge++)for(int items=1;items<=3;items++){
   double minutes=RegisterRules.CheckoutMinutes(badge,items);Check(minutes>0&&minutes<=15,"bounded processing");
   if(badge>0)Check(minutes<RegisterRules.CheckoutMinutes(badge-1,items),"badge speeds checkout");
   if(items>1)Check(minutes>RegisterRules.CheckoutMinutes(badge,items-1),"basket size takes longer");
  }
  Check(RegisterRules.CheckoutMinutes(-1,0)==5,"legacy invalid values clamp safely");Check(RegisterRules.CheckoutMinutes(99,99)==99,"large baskets process every item");
  first=T(1,1);second=T(2,2);first.TillId=200;second.TillId=201;line=new List<Ticket>{first,second};Check(RegisterRules.CanDispatch(second,line,101,201),"an older shopper in another physical queue does not block this till");
  Console.WriteLine(checks+" cashier queue assertions passed (production rules; no game simulation)");
 }
}
