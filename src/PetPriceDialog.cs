using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class PetPriceDialog:ModalDialog
 {
  private const uint Base=0xD0FBF000;private const string LayoutName="Elanvr.OpenForBusiness.TicketPrice";
  private static bool Busy;private readonly Sim Actor;private readonly BusinessData Business;private readonly GameObject Machine;private readonly StockData Stock;private readonly bool AllType,PetsOnly;private readonly int Generation;
  private readonly TicketPriceChoice Choice;private bool Drawing,Accepted;private UIImage Thumbnail;
  private PetPriceDialog(Sim actor,BusinessData business,GameObject machine,StockData stock,bool allType,bool petsOnly):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Actor=actor;Business=business;Machine=machine;Stock=stock;AllType=allType;PetsOnly=petsOnly;Generation=Bootstrap.Generation;Choice=ForStock(stock,business,petsOnly);
   if(mModalDialogWindow==null)throw new InvalidOperationException("Pet price layout unavailable");
   Ts2Skin.PrepareLayout(mModalDialogWindow,LayoutName);OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
   mModalDialogWindow.Area=OFBUIScale.Center(373,332,4);
   Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{Choice.Toggle();Draw(true);});Hook(0xb,delegate{Choice.Step(1);Draw(true);});Hook(0xc,delegate{Choice.Step(-1);Draw(true);});
   for(int n=0;n<7;n++){int band=n;Hook((uint)(0x10+n),delegate{Choice.Select(band);Draw(true);});Ts2Skin.BindMask(Button((uint)(0x10+n)),new uint[]{0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535}[n]);}
   Ts2Skin.BindMask(Button(1),0xac76e005);Ts2Skin.BindMask(Button(2),0xac76e000);
   Edit.TextStyle=0x062eae00u;Edit.MaxTextLength=6;Edit.AcceptsReturn=false;Edit.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(!Drawing){Choice.Edit(Edit.Caption);Draw(false);}};
   Edit.TextAccept+=delegate(WindowBase w,UITextEditAcceptEventArgs e){Accept();};
   Set(8,OFBLocalization.Text("Ajustar precio"));Set(5,OFBLocalization.Text("Precio actual:"));Set(9,OFBLocalization.Text("Precio"));
   Button(1).TooltipText=OFBLocalization.Text("Aceptar");Button(2).TooltipText=OFBLocalization.Text("Cancelar");Button(3).TooltipText=OFBLocalization.Text("Personalizar precio");Button(0xb).TooltipText=OFBLocalization.Text("Aumentar precio");Button(0xc).TooltipText=OFBLocalization.Text("Disminuir precio");
   Window image=Child(4)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;if(drawable!=null){GameObject preview=machine;
#if GAME
preview=stock.Stored?stock.Display:SmallPetRetail.Preview(machine);
#endif
Thumbnail=UIUtils.GetUIImageFromThumbnailKey(preview.GetThumbnailKey());drawable.Image=Thumbnail;image.IgnoreMouse=true;image.Invalidate();}
   Draw(true);
  }
  public static TicketPriceChoice ForStock(StockData stock,BusinessData business,bool petsOnly)
  {int[] rates=null;if(!petsOnly){rates=new int[7];int discount=BusinessRules.WholesaleDiscount[Market.WholesaleLevel(business)];for(int band=0;band<7;band++)rates[band]=BusinessRules.Price(stock.Value,BusinessPresentation.BandPercent(band,discount));}return new TicketPriceChoice(stock.Value,stock.Price,stock.CustomPrice>0?8:0,rates);}
  // The machine is the article itself, or the stand whose inventory holds it.
  private static bool Bound(GameObject machine,StockData stock)
  {
#if GAME
   if(stock!=null&&stock.Stored)return stock.Parent==machine;
#endif
   return Registry.StockFor(machine)==stock;
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}private TextEdit Edit{get{return Child(0xa)as TextEdit;}}
  private void Set(uint id,string value){Text text=Child(id)as Text;if(text!=null){text.Caption=value;text.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&BusinessUI.Valid(Actor,Business)&&Machine!=null&&!Machine.HasBeenDestroyed&&Machine.InWorld&&Actor.LotCurrent==Machine.LotCurrent&&Registry.At(Machine.LotCurrent)==Business&&Bound(Machine,Stock)&&!Stock.Removed&&(!PetsOnly||Stock.Pets);}}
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
  public static bool Show(Sim actor,BusinessData business,PetShopDisplay machine,bool allType)
  {return ShowCore(actor,business,machine,Registry.StockFor(machine),allType,true);}
  public static bool ShowStock(Sim actor,BusinessData business,GameObject machine){return ShowCore(actor,business,machine,Registry.StockFor(machine),false,false);}
#if GAME
  public static bool ShowStored(Sim actor,BusinessData business,GameObject stand,StockData stock){return ShowCore(actor,business,stand,stock,false,false);}
#endif
  private static bool ShowCore(Sim actor,BusinessData business,GameObject machine,StockData stock,bool allType,bool petsOnly)
  {
   if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||!BusinessUI.Valid(actor,business)||machine==null||machine.HasBeenDestroyed||!machine.InWorld||actor.LotCurrent!=machine.LotCurrent||Registry.At(machine.LotCurrent)!=business||stock==null||stock.Removed||petsOnly&&!stock.Pets)return false;
   SaleTool.Stop();Busy=true;
   try{using(PetPriceDialog dialog=new PetPriceDialog(actor,business,machine,stock,allType,petsOnly)){dialog.StartModal();if(!dialog.Accepted||!dialog.Current||!dialog.Choice.Valid)return false;
    foreach(StockData target in Registry.StockAt(business))if(!target.Removed&&(target==stock||dialog.AllType&&target.Pets&&target.Display!=null&&target.Display.GetType()==machine.GetType())){target.CustomPrice=dialog.Choice.Custom?dialog.Choice.Rate:0;if(!dialog.Choice.Custom)target.PricePercent=petsOnly?BusinessPresentation.PriceBands[dialog.Choice.Band]:BusinessPresentation.BandPercent(dialog.Choice.Band,BusinessRules.WholesaleDiscount[Market.WholesaleLevel(business)]);}
    Bootstrap.Trace((petsOnly?"PET_PRICE_CHANGED; lot=":"STOCK_PRICE_CHANGED; lot=")+business.LotId+"; price="+stock.Price+"; allType="+allType);return true;}}
   finally{Busy=false;}
  }
 }
 // TS2 Wage Panel (ABBA3900 child 0x000B0000): seven wage levels, faces and names, no custom wage.
 public sealed class WageDialog:ModalDialog
 {
  private const uint Base=0xD0FBE000;private const string LayoutName="Elanvr.OpenForBusiness.WagePanel";
  private static readonly uint[] Wedges={0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535};
  private static bool Busy;private readonly Sim Actor,Target;private readonly BusinessData Business;private readonly StaffData Employee;private readonly int Fair,Generation;
  private int Level;private bool Accepted;private UIImage Thumbnail;
  private WageDialog(Sim actor,Sim target,BusinessData business,StaffData employee):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Actor=actor;Target=target;Business=business;Employee=employee;Generation=Bootstrap.Generation;Fair=Market.FairWage(target.SimDescription);Level=BusinessPresentation.WageLevel(employee.HourlyWage,Fair);
   if(mModalDialogWindow==null)throw new InvalidOperationException("Wage layout unavailable");
   Ts2Skin.PrepareLayout(mModalDialogWindow,LayoutName);OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
   mModalDialogWindow.Area=OFBUIScale.Center(373,332,4);
   Hook(1,Accept);Hook(2,OnTriggerCancel);
   for(int n=0;n<7;n++){int level=n;Hook((uint)(0x10+n),delegate{Level=level;Draw();});Ts2Skin.BindMask(Button((uint)(0x10+n)),Wedges[n]);}
   Ts2Skin.BindMask(Button(1),0xac76e005);Ts2Skin.BindMask(Button(2),0xac76e000);
   Set(8,OFBLocalization.Text("Ajustar salario"));Set(5,OFBLocalization.Text("Salario:"));
   Button(1).TooltipText=OFBLocalization.Text("Aceptar");Button(2).TooltipText=OFBLocalization.Text("Cancelar");
   Window image=Child(4)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;
   if(drawable!=null){Thumbnail=UIUtils.GetUIImageFromThumbnailKey(target.SimDescription.GetThumbnailKey(ThumbnailSize.Large,0));drawable.Image=Thumbnail;image.IgnoreMouse=true;image.Invalidate();}
   Draw();
  }
  private int Wage{get{return BusinessPresentation.WageFor(Fair,Level);}}
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Set(uint id,string value){Text text=Child(id)as Text;if(text!=null){text.Caption=value;text.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&BusinessUI.Valid(Actor,Business)&&Target!=null&&!Target.HasBeenDestroyed&&Business.Employee(Target.SimDescription.SimDescriptionId)==Employee&&!Employee.Quit;}}
  private void Draw()
  {
   string[] names=BusinessPresentation.WageNames;
   for(uint n=0;n<7;n++){Button(n+0x10).Selected=n<=Level;Button(n+0x10).TooltipText=names[n];Child(n+0x20).Visible=n==Level;Child(n+0x20).IgnoreMouse=true;}
   Set(6,names[Level]);Set(7,Wage+" §");Button(1).Enabled=Current;
  }
  private void Accept(){if(!Current){OnTriggerCancel();return;}Accepted=true;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public override void Dispose(){try{if(mModalDialogWindow!=null){Window image=Child(4)as Window;if(image!=null&&image.Drawable is ImageDrawable)((ImageDrawable)image.Drawable).Image=null;}if(Thumbnail!=null){Thumbnail.Dispose();Thumbnail=null;}}finally{base.Dispose();}}
  // Returns the new hourly wage, or null when cancelled or no longer valid.
  public static int? Show(Sim actor,Sim target,BusinessData business,StaffData employee)
  {
   if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||!BusinessUI.Valid(actor,business)||target==null||employee==null||business.Employee(target.SimDescription.SimDescriptionId)!=employee||employee.Quit)return null;
   SaleTool.Stop();Busy=true;
   try{using(WageDialog dialog=new WageDialog(actor,target,business,employee)){dialog.StartModal();if(!dialog.Accepted||!dialog.Current)return null;
    Bootstrap.Trace("EMPLOYEE_WAGE_PANEL; employee="+employee.SimId+"; fair="+dialog.Fair+"; level="+dialog.Level+"; wage="+dialog.Wage+"; before="+employee.HourlyWage);return dialog.Wage;}}
   finally{Busy=false;}
  }
 }
}
