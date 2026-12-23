using System;using System.Collections.Generic;
namespace Sims3.SimIFace{
 public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool value){}}
 public struct ResourceKey{public ulong InstanceId;public uint TypeId,GroupId;public ResourceKey(ulong i,uint t,uint g){InstanceId=i;TypeId=t;GroupId=g;}}
 public static class Objects{public static int Shadows;public static void EnableDropShadow(ulong id,bool on){if(on)throw new Exception("FAIL: flat shadow");Shadows++;}}
 public interface IPropertyStreamWriter{void WriteInt32(uint key,int value);}public interface IPropertyStreamReader{void ReadInt32(uint key,out int value,int fallback);}
}
namespace Sims3.SimIFace.CustomContent{public class ResKeyTable{}public class ObjectIdTable{}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger}}
namespace Sims3.Gameplay.Core{
 public class Lot{public List<Sims3.Gameplay.Actors.Sim> Sims=new List<Sims3.Gameplay.Actors.Sim>();public List<Sims3.Gameplay.Objects.CookingObjects.ServingContainer> Meals=new List<Sims3.Gameplay.Objects.CookingObjects.ServingContainer>();public IEnumerable<Sims3.Gameplay.Actors.Sim> GetSims(){return Sims;}public T[] GetObjects<T>()where T:class{var list=new List<T>();foreach(object o in Meals)if(o is T)list.Add(o as T);return list.ToArray();}}
}
namespace Sims3.Gameplay.Actors{
 public class Motives{public float Hunger;public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind kind){return Hunger;}}
 public class Sim{public bool HasBeenDestroyed,IsSelectable;public Motives Motives=new Motives();}
}
namespace Sims3.Gameplay.Objects.CookingObjects{
 public enum FoodCookState{Raw,Done,Burnt}public enum AmountLeftState{Full,Half,Empty}
 public class Recipe{public string Key;}
 public class CookingProcess{public int FoodPoints=50;public FoodCookState FoodState;public Recipe Recipe;}
 public class ServingContainer{public bool HasBeenDestroyed,InInventory,IsSpoiled,InWorld=true;public ulong ObjectId=1;public CookingProcess CookingProcess=new CookingProcess();public bool BeingUsedAsServingContainer;public AmountLeftState AmountLeft;public bool Present=true;public bool HasFood{get{return HasFoodLeft();}}public virtual int NumServingsLeft{get{return Present?1:0;}}public virtual bool HasFoodLeft(){return CookingProcess!=null&&NumServingsLeft>0;}public int GetNumServingsLeft(){return NumServingsLeft;}}
 public class ServingContainerGroup:ServingContainer{}
 public class PizzaBox:ServingContainerGroup{public int Slices=8;public override int NumServingsLeft{get{return Slices;}}}
 public class PlatePaperServing:ServingContainerGroup{
  public List<Sims3.SimIFace.ResourceKey> Models=new List<Sims3.SimIFace.ResourceKey>();public int NativeStarts,NativePlacements,NativeServings=8;public bool NativeGrab,NativeCleanup,ExportOK=true,ImportOK=true;public override int NumServingsLeft{get{return NativeServings;}}
  public virtual bool ExportContent(Sims3.SimIFace.CustomContent.ResKeyTable resources,Sims3.SimIFace.CustomContent.ObjectIdTable objects,Sims3.SimIFace.IPropertyStreamWriter writer){if(!ExportOK)return false;writer.WriteInt32(101590428u,NativeServings);return true;}
  public virtual bool ImportContent(Sims3.SimIFace.CustomContent.ResKeyTable resources,Sims3.SimIFace.CustomContent.ObjectIdTable objects,Sims3.SimIFace.IPropertyStreamReader reader){if(!ImportOK)return false;reader.ReadInt32(101590428u,out NativeServings,0);return true;}
  protected virtual int NumInitialServings{get{return 8;}}public virtual string SteamVFXName{get{return "steam";}}public virtual string SmokeVFXName{get{return "smoke";}}public virtual string GetGrabAServingText(){return "native";}public virtual void OnStartup(){NativeStarts++;NativeGrab=NativeCleanup=true;}public virtual void OnHandToolPlacement(){NativePlacements++;}public virtual void CreateFoodOrSetMaterial(bool show){}public virtual void DecrementServings(){}public void SetModel(Sims3.SimIFace.ResourceKey key){Models.Add(key);}
 }
}
namespace Elanvr.OpenForBusiness{public static class WorkbenchCatalog{public static string Text(ulong key){return key.ToString("X16");}}}
