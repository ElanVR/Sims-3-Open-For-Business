namespace Elanvr.OpenForBusiness
{
 // Summary counters complement immediate events in the unified debug log.
 public static class PurchaseInterestDiagnostics
 {
  public static int Shown,Dining,Hidden,GlyphCreated,GlyphAnchored,Failures,ForeignBlocked;
  private static string LastFailure="none",LastAnchor="none";
  public static void Reset(){Shown=Dining=Hidden=GlyphCreated=GlyphAnchored=Failures=ForeignBlocked=0;LastFailure=LastAnchor="none";}
  public static void Anchor(string result){if(OFBDebug.Enabled&&LastAnchor!=result)Bootstrap.Trace("PURCHASE_INTEREST_ANCHOR; "+result);LastAnchor=result;}
  public static void Failure(string detail){Failures++;LastFailure=detail??"null";if(OFBDebug.Enabled)Bootstrap.Trace("PURCHASE_INTEREST_FAILURE; "+LastFailure);}
  public static string Summary{get{return "PurchaseInterest shown="+Shown+"; dining="+Dining+"; hidden="+Hidden+"; glyphCreated="+GlyphCreated+"; anchored="+GlyphAnchored+"; foreignBlocked="+ForeignBlocked+"; failures="+Failures+"; lastAnchor="+LastAnchor+"; lastFailure="+LastFailure;}}
 }
}
