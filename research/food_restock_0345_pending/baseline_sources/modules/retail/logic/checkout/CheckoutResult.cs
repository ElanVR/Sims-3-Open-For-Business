namespace Elanvr.OpenForBusiness
{
 // A rejected transaction is different from an interrupted interaction.
 // Reasons are also written to the game log; never turn a rejection into a sale.
 public enum CheckoutFailure
 {
  None, Obsolete, EmptyBasket, InvalidVisit, RegisterUnavailable, WrongLot,
  PropertyChanged, InsufficientFunds, InvalidItem, InventoryUnavailable,
  TransferFailed, Cancelled, RouteFailed, SyncFailed, AnimationFailed
 }
 public sealed class CheckoutResult
 {
  public readonly CheckoutFailure Failure;
  public readonly string Detail;
  public bool Success{get{return Failure==CheckoutFailure.None;}}
  public bool RejectBasket{get{return Failure==CheckoutFailure.EmptyBasket||Failure==CheckoutFailure.InvalidVisit||Failure==CheckoutFailure.PropertyChanged||Failure==CheckoutFailure.InsufficientFunds||Failure==CheckoutFailure.InvalidItem||Failure==CheckoutFailure.InventoryUnavailable;}}
  private CheckoutResult(CheckoutFailure failure,string detail){Failure=failure;Detail=detail;}
  public static CheckoutResult Ok(){return new CheckoutResult(CheckoutFailure.None,"OK");}
  public static CheckoutResult Fail(CheckoutFailure failure,string detail){return new CheckoutResult(failure,detail);}
  public override string ToString(){return Failure+": "+Detail;}
 }
}
