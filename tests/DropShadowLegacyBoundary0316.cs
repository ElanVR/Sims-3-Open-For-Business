// Native rendering calls are outside the small bootstrap fixture. The real
// assembly is inspected independently by the 0.30.16 IL and resource audit.
namespace Sims3.SimIFace{public static class Objects{public static System.Collections.Generic.List<object> Disabled=new System.Collections.Generic.List<object>();public static void EnableDropShadow(object id,bool enabled){if(!enabled)Disabled.Add(id);}}}
