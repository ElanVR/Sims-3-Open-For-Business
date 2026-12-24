using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 public sealed class RestaurantMenuDialog:ModalDialog
 {
  private const uint Base=0xD0FB3000;
  private readonly Sim mActor;private readonly BusinessData mBusiness;private readonly RestaurantParty mParty;private readonly RestaurantDiner mDiner;
  private readonly List<RestaurantMenuEntry> mFoods;
  private readonly List<uint> mSelected=new List<uint>();
  private readonly List<RestaurantMenuEntry> mAvailable=new List<RestaurantMenuEntry>(),mIncluded=new List<RestaurantMenuEntry>();
  private RestaurantMenuEntry mPreview;private bool mDrawing,mAccepted;private UIImage mImage;
  private RestaurantMenuDialog(Sim actor,BusinessData business,RestaurantParty party,RestaurantDiner diner):base("Elanvr.OpenForBusiness.RestaurantMenu",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mActor=actor;mBusiness=business;mParty=party;mDiner=diner;RestaurantMenu.Initialize(business);mFoods=party==null?RestaurantMenu.Available():RestaurantMenu.Included(business);if(party==null)mSelected.AddRange(business.RestaurantMenuGuids);else if(diner!=null&&diner.FoodGuid!=0)mSelected.Add(diner.FoodGuid);
   if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la carta de restaurante.");
   // 0.40.3 (user 23/12/2026): native TS3 layout (tools/build_perks_menu_native_ui_0403.py): dish card with the skills
   // panel BubbleMeter (0x53) for the cooking requirement and the Shop dialog text buttons for Añadir / Quitar.
   OFBLayoutLocalization.Prepare(mModalDialogWindow,"Elanvr.OpenForBusiness.RestaurantMenu");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
   mModalDialogWindow.Area=OFBUIScale.Center(712,536,0);
   Set(7,business.Name??string.Empty);Button(3).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir");Button(4).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar");
   Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{if(mPreview!=null&&!mSelected.Contains(mPreview.Guid)){if(mParty!=null)mSelected.Clear();mSelected.Add(mPreview.Guid);Draw();}});Hook(4,delegate{if(mPreview!=null&&mSelected.Remove(mPreview.Guid))Draw();});
   for(int n=0;n<8;n++){int row=n;Hook((uint)(0x100+n),delegate{Select(mAvailable,(int)Scroll(0x30).Value+row);});Hook((uint)(0x140+n),delegate{Select(mIncluded,(int)Scroll(0x31).Value+row);});}
   Scroll(0x30).ScrollbarValueChange+=Changed;Scroll(0x31).ScrollbarValueChange+=Changed;
   Set(8,mParty==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar carta"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir plato"));Set(9,mParty==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Platos disponibles"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carta del restaurante"));Set(10,mParty==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carta actual"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mi pedido"));UiFontGuard.Prepare(mModalDialogWindow);Draw();
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}private Scrollbar Scroll(uint id){return Child(id)as Scrollbar;}
  private void Set(uint id,string caption){Text text=Child(id)as Text;if(text!=null){text.Caption=caption;text.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private void Changed(WindowBase w,UIValueChangedEventArgs e){if(!mDrawing)Draw();}
  private void Select(List<RestaurantMenuEntry> list,int index){if(index>=0&&index<list.Count){mPreview=list[index];Draw();}}
  private void Draw()
  {
   if(mDrawing)return;mDrawing=true;
   try{
    mAvailable.Clear();mIncluded.Clear();foreach(RestaurantMenuEntry entry in mFoods)if(mSelected.Contains(entry.Guid))mIncluded.Add(entry);else mAvailable.Add(entry);
    DrawList(mAvailable,0x30,0x100,0x120);DrawList(mIncluded,0x31,0x140,0x160);
    if(mPreview==null&&mFoods.Count>0)mPreview=mFoods[0];
    Button(3).Enabled=mPreview!=null&&!mSelected.Contains(mPreview.Guid);Button(4).Enabled=mPreview!=null&&mSelected.Contains(mPreview.Guid);Button(1).Enabled=mIncluded.Count>0;
    if(mPreview!=null){Set(0x51,mPreview.Recipe.GenericName+" · §"+RestaurantRules.PercentPrice(mPreview.BaseWholesale,mBusiness.RestaurantPricePercent));Set(0x52,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cocina requerida: {0}/10",mPreview.RequiredSkill));
     BubbleMeter meter=Child(0x53)as BubbleMeter;if(meter!=null){meter.Initialize(0,10,Math.Max(0,Math.Min(10,mPreview.RequiredSkill)));meter.IgnoreMouse=true;}
     Window image=Child(0x50)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;if(drawable!=null){drawable.Image=null;if(mImage!=null)mImage.Dispose();mImage=UIUtils.GetUIImageFromThumbnailKey(mPreview.Recipe.GetThumbnailKey(ThumbnailSize.Large));drawable.Image=mImage;image.IgnoreMouse=true;image.Invalidate();}
    }
   }finally{mDrawing=false;}
  }
  private void DrawList(List<RestaurantMenuEntry> foods,uint scrollbar,uint button,uint label)
  {
   Scrollbar scroll=Scroll(scrollbar);scroll.MinValue=0;scroll.VisibleRange=8;scroll.UpperBoundValue=Math.Max(8,foods.Count);scroll.Value=Math.Max(0,Math.Min(scroll.Value,Math.Max(0,foods.Count-8)));
   for(uint row=0;row<8;row++){int index=scroll.Value+(int)row;bool show=index<foods.Count;Child(button+row).Visible=show;Child(label+row).Visible=show;if(show){RestaurantMenuEntry food=foods[index];Button(button+row).Selected=mPreview==food;Button(button+row).TooltipText=food.Name+" → "+food.Recipe.GenericName;Set(label+row,food.Recipe.GenericName);}}
  }
  private void Accept(){mAccepted=(mParty==null?BusinessUI.Valid(mActor,mBusiness):RestaurantFlow.IsLive(mParty)&&mDiner!=null&&!mDiner.Ordered)&&mIncluded.Count>0;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){mAccepted=false;EndDialog(CancelID);}
  // EndDialog already disposes the dialog (window set to null); the caller's using disposes it again (bench 0.40.3: NRE).
  public override void Dispose(){if(mModalDialogWindow!=null){Window w=Child(0x50)as Window;if(w!=null&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;}if(mImage!=null){mImage.Dispose();mImage=null;}base.Dispose();}
  // The modal result is a gameplay acknowledgement. It must survive a later
  // interruption of the menu put-away animation or its interaction wrapper.
  private static bool ApplySelection(RestaurantParty party,RestaurantDiner diner,bool group,bool accepted,List<uint> selected)
  {
   if(!RestaurantFlow.IsLive(party)||diner==null||diner.Ordered||diner.Removed)return false;
   if(party.VisitorFlow&&party.Stage!=RestaurantStage.WaitingBill&&(party.Stage!=RestaurantStage.WaitingOrder||!party.OrderTaking||party.OrderSubmitted||!RestaurantNative.IsSeated(diner)))return false;
   if(!accepted){
    if(party.ReceptionFlow&&party.Stage==RestaurantStage.Reception&&diner.AtPodium)diner.MenuReviewed=true;
    RestaurantDiagnostics.Event(party,"MENU_SELECTION_CANCELLED",diner);return false;
   }
   if(selected==null||selected.Count!=1)return false;
   bool chosen=false;
   if(group){foreach(RestaurantDiner member in party.Diners)if(!member.Removed&&!member.Ordered&&RestaurantMenu.Quote(party,member,selected[0])){chosen=true;if(party.ReceptionFlow&&party.Stage==RestaurantStage.Reception&&member.AtPodium)member.MenuReviewed=true;}}
   else if(RestaurantMenu.Quote(party,diner,selected[0])){chosen=true;if(party.ReceptionFlow&&party.Stage==RestaurantStage.Reception&&diner.AtPodium)diner.MenuReviewed=true;}
   RestaurantDiagnostics.Event(party,(chosen?"MENU_SELECTION_CONFIRMED guid=":"MENU_SELECTION_REFUSED guid=")+selected[0],diner);return chosen;
  }
  public static bool Choose(Sim actor,RestaurantParty party,RestaurantDiner diner,bool group)
  {
   if(!ModalDialog.EnableModalDialogs||!RestaurantFlow.IsLive(party)||diner==null||diner.Ordered)return false;
   using(RestaurantMenuDialog dialog=new RestaurantMenuDialog(actor,party.Business,party,diner)){dialog.StartModal();return ApplySelection(party,diner,group,dialog.mAccepted,dialog.mSelected);}
  }
  public static void Show(Sim actor,BusinessData business)
  {if(!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,business))return;SaleTool.Stop();using(RestaurantMenuDialog dialog=new RestaurantMenuDialog(actor,business,null,null)){dialog.StartModal();if(dialog.mAccepted&&BusinessUI.Valid(actor,business))business.RestaurantMenuGuids=new List<uint>(dialog.mSelected);}}
 }
}
