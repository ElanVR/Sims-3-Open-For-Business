// The old small gameplay fixtures expose Record(time,string,amount). They only
// observe the invariant description; the new ledger's real typed overload,
// persistence and locale changes execute in the dedicated production tests.
namespace Elanvr.OpenForBusiness {
 public sealed class LedgerText {
  private readonly string description;
  public LedgerText(string source,params object[] arguments){description=arguments==null||arguments.Length==0?source:string.Format(System.Globalization.CultureInfo.InvariantCulture,source,arguments);}
  public static implicit operator string(LedgerText text){return text==null?null:text.description;}
 }
}
