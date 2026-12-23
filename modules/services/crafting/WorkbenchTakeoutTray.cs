using System;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Elanvr.OpenForBusiness;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // Native serving/eating/cleanup and cooking persistence, with the original
 // eight-box stock and full/one/empty tray shapes. No global recipe changes.
 [Persistable]public sealed class WorkbenchTakeoutTray:PlatePaperServing
 {
  public int Boxes=8;
  private const uint BoxesKey=0xD0351001u;
  [Persistable(false)]private ulong AppliedModel;
  protected override int NumInitialServings{get{return 8;}}
  public override int NumServingsLeft{get{return Boxes;}}
  public override string SteamVFXName{get{return String.Empty;}}
  public override string SmokeVFXName{get{return String.Empty;}}
  public override string GetGrabAServingText(){return WorkbenchCatalog.Text(WorkbenchFoodText.GrabBox);}
  public override void OnStartup(){base.OnStartup();AppliedModel=0;Refresh();}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Refresh();}
  public override void CreateFoodOrSetMaterial(bool show){BeingUsedAsServingContainer=true;Refresh();}
  public override bool ExportContent(ResKeyTable resources,ObjectIdTable objects,IPropertyStreamWriter writer)
  {
   if(!base.ExportContent(resources,objects,writer))return false;writer.WriteInt32(BoxesKey,Boxes);return true;
  }
  public override bool ImportContent(ResKeyTable resources,ObjectIdTable objects,IPropertyStreamReader reader)
  {
   if(!base.ImportContent(resources,objects,reader))return false;
   // The native base exports its private serving count, which this adapter
   // does not decrement. Save our real box count separately. A stream with
   // no custom field uses the imported native count, never a fresh refill.
   int boxes;reader.ReadInt32(BoxesKey,out boxes,base.NumServingsLeft);Boxes=Math.Max(0,Math.Min(8,boxes));AppliedModel=0;Refresh();return true;
  }
  public override void DecrementServings()
  {
   if(Boxes<=0)return;Boxes--;AmountLeft=Boxes==0?AmountLeftState.Empty:Boxes==1?AmountLeftState.Half:AmountLeftState.Full;Refresh();
  }
  private void Refresh()
  {
   if(HasBeenDestroyed)return;ulong model=Boxes<=0?WorkbenchFoodModels.WorkbenchChineseTrayEmpty:Boxes==1?WorkbenchFoodModels.WorkbenchChineseTrayOne:WorkbenchFoodModels.WorkbenchChineseTray;
   if(AppliedModel!=model){SetModel(new ResourceKey(model,0x01661233,0x18000001));AppliedModel=model;}Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);
  }
 }
}
