using System;using System.IO;using Elanvr.OpenForBusiness;using Sims3.UI;using Sims3.Gameplay.Abstracts;
// 0.38.3: the massage table (Set Price -> Shops - Sell Price) and the lemonade stand (Stand - Change
// Price, Dialog type 0x28) use the TS2 Set Price dialog over their own base price, not a text prompt.
class ServicePriceTests0383{
 static int checks;static GameObject Table;static bool Allowed;static float[][] Points;
 static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static void Reset(){Bootstrap.Ready=true;Bootstrap.Generation++;Allowed=true;Table=new GameObject();ModalDialog.Script=null;}
 static bool Valid(){return Allowed&&!Table.HasBeenDestroyed;}
 static Button B(ModalDialog d,uint id){return (Button)d.Child(id);}static TextEdit E(ModalDialog d){return(TextEdit)d.Child(0xa);}
 static bool Show(int basePrice,int price,int mode,int max,out int chosen,out int chosenMode){return ServicePriceDialog.Show(Table,basePrice,price,mode,max,Valid,out chosen,out chosenMode);}
 static void Main(string[] args){try{Run(args);}catch(Exception ex){Console.Error.WriteLine(ex.ToString());Environment.Exit(1);}}
 static void Run(string[] args){ModalDialog.Layout=args[0];string[] lines=File.ReadAllLines(args[1]);Points=new float[7][];for(int n=0;n<7;n++){string[] p=lines[n].Split(',');Points[n]=new float[]{Single.Parse(p[0]),Single.Parse(p[1])};}
  int price,mode;
  // Massage: TS2 'Cost for Massage' 100; untagged legacy price stays as it was until a band is picked.
  Reset();ModalDialog.Script=delegate(ModalDialog d){Check(((ImageDrawable)((Window)d.Child(4)).Drawable).Image!=null,"object thumbnail attached");Check(!E(d).Visible&&d.Child(7).Caption=="100 §","legacy price shown in the preset row");d.Pointer(Points[3][0],Points[3][1]);Check(d.Child(7).Caption=="115 §","Normal = 115% of the TS2 base price");B(d,1).Press();};
  Check(Show(100,100,0,100000,out price,out mode)&&price==115&&mode==4,"massage band price and band identity returned");Check(UIImage.Live==0,"thumbnail released");
  int[] massage={50,80,105,115,125,150,200},lemon={7,10,14,15,16,20,26};
  for(int n=0;n<7;n++){Check(new TicketPriceChoice(100,100,0).Amount(n)==massage[n],"massage bands over 100");Check(new TicketPriceChoice(13,13,0).Amount(n)==lemon[n],"lemonade bands over 13");}
  // Lemonade: TS2 default 13; custom price and the stand's 100000 cap.
  Reset();ModalDialog.Script=delegate(ModalDialog d){d.Pointer(Points[6][0],Points[6][1]);B(d,1).Press();};Check(Show(13,13,0,100000,out price,out mode)&&price==26&&mode==7,"lemonade outrageous band");
  Reset();ModalDialog.Script=delegate(ModalDialog d){B(d,3).Press();E(d).Caption="250";E(d).Enter();};Check(Show(13,13,0,100000,out price,out mode)&&price==250&&mode==8,"custom lemonade price commits with custom mode");
  Reset();ModalDialog.Script=delegate(ModalDialog d){B(d,3).Press();E(d).Caption="999999";B(d,1).Press();};Check(Show(100,100,0,100000,out price,out mode)&&price==100000&&mode==8,"custom price clamped to the object's maximum");
  // Cancel, stale and refused contexts never return a price.
  Reset();ModalDialog.Script=delegate(ModalDialog d){d.Pointer(Points[0][0],Points[0][1]);B(d,2).Press();};Check(!Show(100,140,8,100000,out price,out mode)&&price==140&&mode==8,"cancel keeps the current price and mode");
  Reset();ModalDialog.Script=delegate(ModalDialog d){Check(E(d).Visible&&E(d).Caption=="140","saved custom price reopens in custom mode");B(d,2).Press();};Show(100,140,8,100000,out price,out mode);
  foreach(int which in new[]{0,1,2}){Reset();int w=which;ModalDialog.Script=delegate(ModalDialog d){d.Pointer(Points[5][0],Points[5][1]);if(w==0)Bootstrap.Generation++;if(w==1)Allowed=false;if(w==2)Table.HasBeenDestroyed=true;d.OnTriggerOk();};Check(!Show(100,100,0,100000,out price,out mode)&&price==100,"stale world, lost permission or destroyed object rejects the result");Check(UIImage.Live==0,"stale result releases thumbnail");}
  Reset();ModalDialog.Script=delegate(ModalDialog d){d.Pointer(Points[5][0],Points[5][1]);B(d,1).Press();Allowed=false;};Check(!Show(100,100,0,100000,out price,out mode)&&price==100,"permission is checked again after the modal returns");
  Reset();Allowed=false;bool opened=false;ModalDialog.Script=delegate(ModalDialog d){opened=true;};Check(!Show(100,100,0,100000,out price,out mode)&&!opened,"no permission: the dialog never opens");
  Reset();ModalDialog.Script=delegate(ModalDialog d){Check(!Show(100,100,0,100000,out price,out mode),"nested price modal is guarded");B(d,2).Press();};Check(!Show(100,100,0,100000,out price,out mode),"outer guarded cancel");
  Console.WriteLine(checks+" massage/lemonade Set Price checks passed; actual TS2 price layout and controller; native engine simulated");
 }
}
