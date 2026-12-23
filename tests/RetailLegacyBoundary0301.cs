// Collaborator boundary ONLY for historical feature assemblies that omit the
// production consideration owner. The focused 0301 harness executes that real
// helper. Reflection keeps this boundary independent of each tiny host model;
// it delegates the host's actual Interest/Refresh/Hide methods when provided.
using System;
using System.Collections.Generic;
using System.Reflection;
namespace Elanvr.OpenForBusiness
{
 public static class RetailConsideration
 {
  static readonly HashSet<object> Positioned=new HashSet<object>();
  static readonly Assembly Host=typeof(RetailConsideration).Assembly;
  static object Get(object owner,string name)
  {if(owner==null)return null;Type t=owner.GetType();FieldInfo f=t.GetField(name);if(f!=null)return f.GetValue(owner);PropertyInfo p=t.GetProperty(name);return p==null?null:p.GetValue(owner,null);}
  static object Call(string type,string name,params object[] values)
  {Type t=Host.GetType("Elanvr.OpenForBusiness."+type);if(t==null)return null;foreach(MethodInfo m in t.GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)){if(m.Name!=name||m.GetParameters().Length!=values.Length)continue;return m.Invoke(null,values);}return null;}
  public static void LegacyPositioned(object visit,bool value){if(value)Positioned.Add(visit);else Positioned.Remove(visit);}
  public static bool Considering(object visit)
  {object stock=Get(visit,"Stock");object available=Get(stock,"Available");return visit!=null&&Positioned.Contains(visit)&&stock!=null&&available is bool&&(bool)available;}
  public static bool Begin(object visit,object stock,object owner)
  {if(visit==null||stock==null||owner==null)return false;Positioned.Add(visit);Call("CustomerBehaviour","Interest",visit,stock,false);Call("CustomerIndicators","Refresh",visit);return true;}
  public static void Advance(object visit,object stock,object owner)
  {if(Positioned.Contains(visit)){Call("CustomerBehaviour","Interest",visit,stock,true);Call("CustomerIndicators","Refresh",visit);}}
  public static void End(object visit,object owner)
  {if(visit!=null&&Positioned.Remove(visit))Call("CustomerIndicators","Hide",visit);}
  public static void BeginSales(object visit,object seller,object receiver){}
  public static void SalesReady(object visit,object seller){}
  public static bool OwnsSales(object visit,object seller){return false;}
  public static void SuspendForFitting(object visit,object owner){Positioned.Remove(visit);Call("CustomerIndicators","Hide",visit);}
  public static void Forget(object visit){Positioned.Remove(visit);}
  public static bool HasDecision(object visit,object owner)
  {object brain=Call("CustomerBehaviour","Brain",visit);object interest=Get(brain,"Interest");return interest!=null&&Convert.ToDouble(interest)>=0;}
  public static void Adjust(object visit,object stock,object owner,int points)
  {object brain=Call("CustomerBehaviour","Brain",visit);if(brain==null)return;FieldInfo f=brain.GetType().GetField("Interest");if(f==null)return;double value=Convert.ToDouble(f.GetValue(brain));if(value<0)return;f.SetValue(brain,Convert.ChangeType(Math.Max(0,Math.Min(99,value+points)),f.FieldType));}
  // Historical hosts do not model continuation ownership/queues. Those paths
  // deliberately decline here and are exercised by the actual focused helper.
#if OFB_LEGACY_BROWSE_FACTORY
  public static Sims3.Gameplay.Interactions.InteractionInstance CreateBrowse(object stock,object sim,object priority)
  {string name=Get(stock,"Pets")is bool&&(bool)Get(stock,"Pets")?"PetShopBrowse":Get(stock,"Clothing")is bool&&(bool)Get(stock,"Clothing")?"ClothingBrowse":"Browse";Type t=Host.GetType("Elanvr.OpenForBusiness."+name+"+Definition");if(t==null)return null;object definition=Activator.CreateInstance(t,new object[]{stock});MethodInfo method=t.GetMethod("CreateInstance");return method==null?null:method.Invoke(definition,new object[]{Get(stock,"Display"),sim,priority,false,true})as Sims3.Gameplay.Interactions.InteractionInstance;}
#endif
  public static bool Continue(object visit,object stock,object owner,int bonus){return false;}
  public static void Stop(){Positioned.Clear();}
 }
}
