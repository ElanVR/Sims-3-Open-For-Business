// Existing isolated gameplay tests do not host TS3's resource service.
// Compile the production formatter; only this native lookup is doubled.
namespace Sims3.SimIFace {
 public static class StringTable {
  public static string GetLocalizedString(ulong key){return key==0x3013008BA85F41C4UL?"en-us":key==0x28D403BE741CECF1UL?"Open For Business":string.Empty;}
  public static string GetLocale(){return "en-US";}
  public static bool GetLocalizedString(string key,out string text){text=key=="Elanvr/OpenForBusiness/Localization:1E3F58D6EA3BC7E6"?"Open For Business":null;return text!=null;}
 }
}
