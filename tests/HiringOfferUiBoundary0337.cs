// Unrelated modern collaborators at the legacy native/UI boundary.
namespace Elanvr.OpenForBusiness
{
 public static class OFBLocalization{public static string Text(string source,params object[] args){return args.Length==0?source:string.Format(source,args);}}
 public static class OFBUIScale
 {
  public static Sims3.SimIFace.Rect Center(float width,float height,float margin){return new Sims3.SimIFace.Rect(0,0,width,height);}
  public static Sims3.SimIFace.Rect Design(float l,float t,float r,float b){return new Sims3.SimIFace.Rect(l,t,r,b);}
 }
 public static class BusinessManagers{public static bool IsManager(StaffData staff){return false;}}
}
