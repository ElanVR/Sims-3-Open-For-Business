using System;
namespace Elanvr.OpenForBusiness
{
 // Records observations from TS3. A timeout or a returned animation request
 // can never count as a successful purchase.
 public sealed class CheckoutRunLedger
 {
  public readonly int Required;
  public int Started,Finished,Paid,Clean,Failed;
  public CheckoutRunLedger(int required){if(required<1||required>10)throw new ArgumentOutOfRangeException("required");Required=required;}
  public void Begin(){Started++;}
  public void End(bool paid,bool clean,bool committedOnce){Finished++;if(paid)Paid++;if(clean)Clean++;if(!paid||!clean||!committedOnce)Failed++;}
  public string Outcome{get{return Failed>0?"FAIL":Finished<Required?"INCONCLUSIVE":Paid==Finished&&Clean==Finished&&Started==Finished?"PASS":"INCONCLUSIVE";}}
 }
}
