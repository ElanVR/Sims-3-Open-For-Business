using System;
using Sims3.Gameplay.Interfaces;
using Elanvr.OpenForBusiness;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public class ShopDisplay:GameObject,ISurface
 {
  [Persistable(false)]private SurfaceAddOn mSurface;
  [Persistable(false)]public ulong AnimationUser;
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)ShopFixtures.Bind(this);});}
  public SurfacePair Surface{get{if(mSurface==null){mSurface=new SurfaceAddOn();foreach(Slot slot in GetContainmentSlots()){Vector3 position;float capacity;if(FixtureCatalog.TrySlot(this,slot,out position,out capacity)&&capacity<=1f)mSurface.AddSurface(slot,1.5f,360f,SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.Default,null);}}return new SurfacePair(mSurface,this);}}
  public SurfaceTypes GetSoundMaterial(uint index){return SurfaceTypes.wood;}
  public void SetSoundMaterial(uint index,SurfaceTypes material){}
  public override bool HandToolAllowPlacementInSlot(IGameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks){return base.HandToolAllowPlacementInSlot(obj,slot,checks)&&ShopFixtures.AllowPlacement(this,obj as GameObject,slot,checks);}
  public override void OnHandToolChildSlotted(IGameObject obj,Slot slot){base.OnHandToolChildSlotted(obj,slot);DisplayFood.Schedule();}
  public override void OnHandToolChildUnslotted(IGameObject obj,Slot slot){base.OnHandToolChildUnslotted(obj,slot);DisplayFood.Schedule();}
 }
 [Persistable]public sealed class RefrigeratedDisplay:ShopDisplay{}
 [Persistable]public class ShopCounter:Counter
 {
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  protected virtual string RootProduct{get{return "ElanvrOFBClubCounter";}}
  public override string GetSuiteInstanceName(){return RootProduct;}
  public override string GetSectionModelName(Section section){return section==Section.OutsideCorner?null:"ElanvrOFBCommercialCounter";}
  // Commercial counters provide cashier surfaces; they are not kitchen prep stations.
  public override SurfacePair Surface{get{SurfaceAddOn surface=new SurfaceAddOn();Slot center=Section==Section.InsideCorner?(Slot)ResourceUtils.HashString32("ContainmentSlotCenterCorner"):(Slot)ResourceUtils.HashString32("ContainmentSlotCenterBase");surface.AddSurface(center,1.5f,360f,SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.Default,null);return new SurfacePair(surface,this);}}
 }
 [Persistable]public sealed class ClubShopCounter:ShopCounter{}
 [Persistable]public sealed class LoftShopCounter:ShopCounter{protected override string RootProduct{get{return "ElanvrOFBLoftCounter";}}}
}
namespace Elanvr.OpenForBusiness
{
 public static class ShopFixtures
 {
  public static bool Fixture(GameObject obj){return obj is ShopDisplay||obj is ShopCounter;}
  public static bool AllowPlacement(ShopDisplay display,GameObject obj,Slot slot,AdditionalSlotPlacementCheckResults checks){bool allowed=Fits(display,obj,slot);checks.CacheResult=false;if(allowed){checks.IgnoreSlotPlacementFlags=true;checks.IgnoreIntersectionCheck=true;}return allowed;}
  public static void Diagnose(Sims3.Gameplay.Core.Lot lot,System.Text.StringBuilder text){foreach(ShopDisplay display in lot.GetObjects<ShopDisplay>()){Slot[] slots=display.GetContainmentSlots();text.AppendLine("DISPLAY; id="+display.ObjectId+"; product="+(display.Product==null?"null":display.Product.ObjectInstanceName)+"; key="+(display.Product==null?"null":display.Product.ProductResourceKey.InstanceId.ToString("X16"))+"; name="+display.GetLocalizedName()+"; nativeSlots="+slots.Length);foreach(Slot slot in slots){Vector3 p;float capacity;bool known=FixtureCatalog.TrySlot(display,slot,out p,out capacity);Vector3 world=display.GetSlotPosition(slot);text.AppendLine("DISPLAY_SLOT; id="+display.ObjectId+"; slot="+((uint)slot).ToString("X8")+"; known="+known+"; capacity="+capacity+"; local="+p+"; world="+world+"; occupied="+(display.GetContainedObject(slot)!=null));}}}
  public static void Bind(GameObject obj){if(!(obj is ShopDisplay))return;if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is DisplayControl.Definition)obj.RemoveInteractionByType(new DisplayControl.Definition());obj.AddInteraction(new DisplayControl.Definition(false));obj.AddInteraction(new DisplayControl.Definition(true));}
  public static bool Fits(ShopDisplay display,GameObject obj,Slot slot)
  {
   if(obj==null||obj==display)return false;bool cube=obj is ShopDisplay&&obj.Product!=null&&obj.Product.ProductResourceKey.InstanceId==0x869450294DC4E167UL;bool tray=obj is ShopDisplay&&obj.Product!=null&&obj.Product.ProductResourceKey.InstanceId==0xB0AD40D787552ECBUL;if(Fixture(obj)&&!cube&&!tray)return false;
   GameObject occupant=display.GetContainedObject(slot)as GameObject;if(occupant!=null&&occupant!=obj)return false;
   Vector3 position;float capacity;if(!FixtureCatalog.TrySlot(display,slot,out position,out capacity))return false;
   if(cube!=(capacity>1f))return false;Vector3 dimensions=obj.Dimensions;if(Math.Max(dimensions.x,dimensions.z)>capacity+.02f)return false;
   foreach(Slot other in display.GetContainmentSlots()){GameObject content=display.GetContainedObject(other)as GameObject;if(content==null||content==obj)continue;Vector3 otherPosition;float ignored;if(!FixtureCatalog.TrySlot(display,other,out otherPosition,out ignored))continue;float dx=Math.Abs(position.x-otherPosition.x),dz=Math.Abs(position.z-otherPosition.z);if(Math.Abs(position.y-otherPosition.y)<.08f&&dx<(dimensions.x+content.Dimensions.x)*.5f-.01f&&dz<(dimensions.z+content.Dimensions.z)*.5f-.01f)return false;}
   return true;
  }
 }
 public sealed class DisplayControl:ImmediateInteraction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,DisplayControl>
  {
   public bool Mark;public Definition(){}public Definition(bool mark){Mark=mark;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return Mark?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Poner contenido a la venta"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abastecer ingredientes...");}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){BusinessData b=Registry.At(t.LotCurrent);return !auto&&a!=null&&b!=null&&Registry.Owns(a,b);}
  }
  protected override bool Run()
  {
   Definition def=InteractionDefinition as Definition;ShopDisplay display=Target as ShopDisplay;BusinessData b=Registry.At(Target.LotCurrent);if(def==null||display==null||b==null||!Registry.Owns(Actor,b))return false;
   if(def.Mark){foreach(GameObject obj in Target.GetContainedObjectList<GameObject>(Target.GetContainmentSlots()))if(!ShopFixtures.Fixture(obj)&&Registry.StockFor(obj)==null)Market.Mark(b,obj);DisplayFood.Schedule();return true;}
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(IngredientData data in IngredientData.IngredientDataList)if(!data.IsAbstract&&data.CanBuyFromStore&&GameUtils.IsInstalled(data.RequiredCodeVersion))rows.Add(new ObjectPicker.RowInfo(data,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.TextColumn(data.Name),new ObjectPicker.TextColumn("§"+data.Price)}));
   IngredientData selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abastecer un ingrediente"),rows)as IngredientData;if(selected==null||!Bootstrap.Ready||!Registry.Owns(Actor,b)||display.HasBeenDestroyed)return false;
   Household owner=Registry.Household(b);if(owner==null||owner.FamilyFunds<selected.Price)return false;Ingredient food=Ingredient.Create(selected);if(food==null)return false;bool placed=false;
   try{foreach(Slot slot in display.GetContainmentSlots())if(display.GetContainedObject(slot)==null&&ShopFixtures.Fits(display,food,slot)&&food.ParentToSlot(display,slot)){food.AddToWorld();placed=true;break;}if(!placed)return false;StockData stock=Market.Mark(b,food);if(stock==null)return false;owner.ModifyFamilyFunds(-selected.Price);b.StockExpenses+=selected.Price;stock.BoughtWholesale=true;stock.WholesalePurchaseCost=selected.Price;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Abastecer: {0}",selected.Name),-selected.Price);Bootstrap.Bind(food);return true;}finally{if(Registry.StockFor(food)==null&&!food.HasBeenDestroyed)food.Destroy();}
  }
 }
}
