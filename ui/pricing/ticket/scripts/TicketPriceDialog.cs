using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class TicketPriceDialog:ModalDialog
 {
  private const uint Base=0xD0FBF000;private const string LayoutName="Elanvr.OpenForBusiness.TicketPrice";
  private static bool Busy;private readonly Sim Actor;private readonly BusinessData Business;private readonly TicketMachine Machine;private readonly int Generation;
  private readonly TicketPriceChoice Choice;private bool Drawing,Accepted;private UIImage Thumbnail;
  private TicketPriceDialog(Sim actor,BusinessData business,TicketMachine machine):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Actor=actor;Business=business;Machine=machine;Generation=Bootstrap.Generation;Choice=new TicketPriceChoice(business.AdmissionBaseRate,business.AdmissionHourly,business.AdmissionPriceMode);
   if(mModalDialogWindow==null)throw new InvalidOperationException("Ticket price layout unavailable");
   Ts2Skin.PrepareLayout(mModalDialogWindow,LayoutName);OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
   mModalDialogWindow.Area=OFBUIScale.Center(373,332,4);
   Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{Choice.Toggle();Draw(true);});Hook(0xb,delegate{Choice.Step(1);Draw(true);});Hook(0xc,delegate{Choice.Step(-1);Draw(true);});
   for(int n=0;n<7;n++){int band=n;Hook((uint)(0x10+n),delegate{Choice.Select(band);Draw(true);});Ts2Skin.BindMask(Button((uint)(0x10+n)),new uint[]{0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535}[n]);}
   Ts2Skin.BindMask(Button(1),0xac76e005);Ts2Skin.BindMask(Button(2),0xac76e000);
   Edit.TextStyle=0x062eae00u;Edit.MaxTextLength=6;Edit.AcceptsReturn=false;Edit.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(!Drawing){Choice.Edit(Edit.Caption);Draw(false);}};
   Edit.TextAccept+=delegate(WindowBase w,UITextEditAcceptEventArgs e){Accept();};
   Set(8,OFBLocalization.Text("Ajustar precio"));Set(5,OFBLocalization.Text("Precio actual:"));Set(9,OFBLocalization.Text("Precio"));
   Button(1).TooltipText=OFBLocalization.Text("Aceptar");Button(2).TooltipText=OFBLocalization.Text("Cancelar");Button(3).TooltipText=OFBLocalization.Text("Personalizar precio");Button(0xb).TooltipText=OFBLocalization.Text("Aumentar precio");Button(0xc).TooltipText=OFBLocalization.Text("Disminuir precio");
   Window image=Child(4)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;if(drawable!=null){Thumbnail=UIUtils.GetUIImageFromThumbnailKey(machine.GetThumbnailKey());drawable.Image=Thumbnail;image.IgnoreMouse=true;image.Invalidate();}
   Draw(true);
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}private TextEdit Edit{get{return Child(0xa)as TextEdit;}}
  private void Set(uint id,string value){Text text=Child(id)as Text;if(text!=null){text.Caption=value;text.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&BusinessUI.Valid(Actor,Business)&&Machine!=null&&!Machine.HasBeenDestroyed&&Machine.InWorld&&Actor.LotCurrent==Machine.LotCurrent&&Registry.At(Machine.LotCurrent)==Business;}}
  private void Draw(bool edit)
  {
   if(Drawing)return;Drawing=true;
   try{
    for(uint n=0;n<7;n++){Button(n+0x10).Enabled=!Choice.Custom;Button(n+0x10).Selected=!Choice.Custom&&n<=Choice.Band;Button(n+0x10).TooltipText=BusinessPresentation.PriceNames[n];}
    for(uint n=0;n<8;n++){Child(n+0x20).Visible=Choice.Custom?n==7:n==Choice.Band;Child(n+0x20).IgnoreMouse=true;}
    Set(6,Choice.Custom?OFBLocalization.Text("Precio personalizado"):BusinessPresentation.PriceNames[Choice.Band]);Set(7,Choice.Rate+" §");Button(3).Selected=Choice.Custom;
    foreach(uint id in new uint[]{9,0xa,0xb,0xc,0xf4})Child(id).Visible=Choice.Custom;
    Child(5).Visible=Child(7).Visible=!Choice.Custom;if(edit)Edit.Caption=Choice.Draft;
    Button(0xb).Enabled=Choice.Rate<TicketPriceChoice.Maximum;Button(0xc).Enabled=Choice.Rate>TicketPriceChoice.Minimum;Button(1).Enabled=Choice.Valid&&Current;
   }finally{Drawing=false;}
  }
  private void Accept(){if(!Choice.Valid)return;if(!Current){OnTriggerCancel();return;}Accepted=true;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public override void Dispose(){try{if(mModalDialogWindow!=null){Window image=Child(4)as Window;if(image!=null&&image.Drawable is ImageDrawable)((ImageDrawable)image.Drawable).Image=null;}if(Thumbnail!=null){Thumbnail.Dispose();Thumbnail=null;}}finally{base.Dispose();}}
  public static bool Show(Sim actor,BusinessData business,TicketMachine machine)
  {
   if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||!BusinessUI.Valid(actor,business)||machine==null||machine.HasBeenDestroyed||!machine.InWorld||actor.LotCurrent!=machine.LotCurrent||Registry.At(machine.LotCurrent)!=business)return false;
   SaleTool.Stop();Busy=true;
   try{TicketVenueValue.Refresh(business,false);using(TicketPriceDialog dialog=new TicketPriceDialog(actor,business,machine)){dialog.StartModal();if(!dialog.Accepted||!dialog.Current||!dialog.Choice.Valid)return false;business.AdmissionHourly=dialog.Choice.Rate;business.AdmissionPriceMode=dialog.Choice.Mode;Bootstrap.Trace("TICKET_PRICE_CHANGED; lot="+business.LotId+"; hourly="+business.AdmissionHourly+"; mode="+business.AdmissionPriceMode);return true;}}
   finally{Busy=false;}
  }
 }
 // TS2 'Interaction - Shops - Sell Price' (massage table Set Price, 7F514EE5:2024) and the
 // lemonade stand 'Stand - Change Price' (7F9C13A1:101E) open the OFB Set Price dialog
 // (Dialog type 0x28): seven price bands over the object's base price, or a custom price.
 public delegate bool ServicePriceValid();
 public sealed class ServicePriceDialog:ModalDialog
 {
  private const uint Base=0xD0FBF000;private const string LayoutName="Elanvr.OpenForBusiness.TicketPrice";
  private static bool Busy;private readonly ServicePriceValid Valid;private readonly int Generation;
  internal readonly TicketPriceChoice Choice;private bool Drawing,Accepted;private UIImage Thumbnail;
  private ServicePriceDialog(GameObject target,int basePrice,int price,int mode,ServicePriceValid valid):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Valid=valid;Generation=Bootstrap.Generation;Choice=new TicketPriceChoice(basePrice,price,mode);
   if(mModalDialogWindow==null)throw new InvalidOperationException("Service price layout unavailable");
   Ts2Skin.PrepareLayout(mModalDialogWindow,LayoutName);OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
   mModalDialogWindow.Area=OFBUIScale.Center(373,332,4);
   Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{Choice.Toggle();Draw(true);});Hook(0xb,delegate{Choice.Step(1);Draw(true);});Hook(0xc,delegate{Choice.Step(-1);Draw(true);});
   for(int n=0;n<7;n++){int band=n;Hook((uint)(0x10+n),delegate{Choice.Select(band);Draw(true);});Ts2Skin.BindMask(Button((uint)(0x10+n)),new uint[]{0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535}[n]);}
   Ts2Skin.BindMask(Button(1),0xac76e005);Ts2Skin.BindMask(Button(2),0xac76e000);
   Edit.TextStyle=0x062eae00u;Edit.MaxTextLength=6;Edit.AcceptsReturn=false;Edit.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(!Drawing){Choice.Edit(Edit.Caption);Draw(false);}};
   Edit.TextAccept+=delegate(WindowBase w,UITextEditAcceptEventArgs e){Accept();};
   Set(8,OFBLocalization.Text("Ajustar precio"));Set(5,OFBLocalization.Text("Precio actual:"));Set(9,OFBLocalization.Text("Precio"));
   Button(1).TooltipText=OFBLocalization.Text("Aceptar");Button(2).TooltipText=OFBLocalization.Text("Cancelar");Button(3).TooltipText=OFBLocalization.Text("Personalizar precio");Button(0xb).TooltipText=OFBLocalization.Text("Aumentar precio");Button(0xc).TooltipText=OFBLocalization.Text("Disminuir precio");
   Window image=Child(4)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;if(drawable!=null){Thumbnail=UIUtils.GetUIImageFromThumbnailKey(target.GetThumbnailKey());drawable.Image=Thumbnail;image.IgnoreMouse=true;image.Invalidate();}
   Draw(true);
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}private TextEdit Edit{get{return Child(0xa)as TextEdit;}}
  private void Set(uint id,string value){Text text=Child(id)as Text;if(text!=null){text.Caption=value;text.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Valid();}}
  private void Draw(bool edit)
  {
   if(Drawing)return;Drawing=true;
   try{
    for(uint n=0;n<7;n++){Button(n+0x10).Enabled=!Choice.Custom;Button(n+0x10).Selected=!Choice.Custom&&n<=Choice.Band;Button(n+0x10).TooltipText=BusinessPresentation.PriceNames[n];}
    for(uint n=0;n<8;n++){Child(n+0x20).Visible=Choice.Custom?n==7:n==Choice.Band;Child(n+0x20).IgnoreMouse=true;}
    Set(6,Choice.Custom?OFBLocalization.Text("Precio personalizado"):BusinessPresentation.PriceNames[Choice.Band]);Set(7,Choice.Rate+" §");Button(3).Selected=Choice.Custom;
    foreach(uint id in new uint[]{9,0xa,0xb,0xc,0xf4})Child(id).Visible=Choice.Custom;
    Child(5).Visible=Child(7).Visible=!Choice.Custom;if(edit)Edit.Caption=Choice.Draft;
    Button(0xb).Enabled=Choice.Rate<TicketPriceChoice.Maximum;Button(0xc).Enabled=Choice.Rate>TicketPriceChoice.Minimum;Button(1).Enabled=Choice.Valid&&Current;
   }finally{Drawing=false;}
  }
  private void Accept(){if(!Choice.Valid)return;if(!Current){OnTriggerCancel();return;}Accepted=true;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public override void Dispose(){try{if(mModalDialogWindow!=null){Window image=Child(4)as Window;if(image!=null&&image.Drawable is ImageDrawable)((ImageDrawable)image.Drawable).Image=null;}if(Thumbnail!=null){Thumbnail.Dispose();Thumbnail=null;}}finally{base.Dispose();}}
  // The chosen price (clamped to max) and mode (1..7 band, 8 custom), only when confirmed and still valid.
  public static bool Show(GameObject target,int basePrice,int price,int mode,int max,ServicePriceValid valid,out int chosen,out int chosenMode)
  {
   chosen=price;chosenMode=mode;
   if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||target==null||target.HasBeenDestroyed||valid==null||!valid())return false;
   SaleTool.Stop();Busy=true;
   try{using(ServicePriceDialog dialog=new ServicePriceDialog(target,basePrice,price,mode,valid)){dialog.StartModal();if(!dialog.Accepted||!dialog.Current||!dialog.Choice.Valid)return false;
    chosen=Math.Min(max,dialog.Choice.Rate);chosenMode=dialog.Choice.Mode;return true;}}
   finally{Busy=false;}
  }
 }
}
