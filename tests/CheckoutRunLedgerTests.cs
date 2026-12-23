using System;using Elanvr.OpenForBusiness;
class CheckoutRunLedgerTests
{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Main(){
  CheckoutRunLedger run=new CheckoutRunLedger(3);Check(run.Outcome=="INCONCLUSIVE","no observations cannot pass");
  run.Begin();run.End(true,true,true);Check(run.Outcome=="INCONCLUSIVE","one payment cannot certify required consecutive purchases");
  run.Begin();run.End(true,true,true);run.Begin();run.End(true,true,true);Check(run.Outcome=="PASS"&&run.Failed==0,"three observed payments with commit and cleanup can pass");
  run=new CheckoutRunLedger(1);run.Begin();run.End(true,true,false);Check(run.Outcome=="FAIL","receipt without exactly one verified transfer is not success");
  run=new CheckoutRunLedger(1);run.Begin();run.End(true,false,true);Check(run.Outcome=="FAIL","paid but stuck actors or bag pose is failure");
  run=new CheckoutRunLedger(1);run.Begin();Check(run.Outcome=="INCONCLUSIVE","unfinished animation or timeout never passes");
  run=new CheckoutRunLedger(1);run.Begin();run.End(false,true,false);Check(run.Outcome=="FAIL","clean cancellation does not count as successful purchase");
  bool rejected=false;try{new CheckoutRunLedger(0);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"run must request at least one real purchase");
  Console.WriteLine(checks+" runtime report classification assertions passed (classification only; no TS3 runtime executed)");
 }
}
