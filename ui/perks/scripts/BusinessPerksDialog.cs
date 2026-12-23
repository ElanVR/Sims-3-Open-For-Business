using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class BusinessPerksDialog:ModalDialog
 {
  private const uint Base=0xD0FB1000;
  private static readonly PerkTrack[] Tracks={PerkTrack.Connections,PerkTrack.Perception,PerkTrack.Cash,PerkTrack.Wholesale,PerkTrack.Motivation};
  private readonly Sim mActor;private readonly BusinessData mBusiness;private readonly PerkSelection mSelection;
  public bool Accepted;public List<PerkChoice> Pending {get{return mSelection.Pending;}}
  public BusinessPerksDialog(Sim actor,BusinessData business):base("Elanvr.OpenForBusiness.Panel",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mActor=actor;mBusiness=business;TalentData t=Registry.Talents(business.OwnerSimId);mSelection=new PerkSelection(t.Perks,t.PerkPoints);
   if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de extras.");
   Ts2Skin.PrepareLayout(mModalDialogWindow,"Elanvr.OpenForBusiness.Panel");
   OkayID=Base+0x1A1;CancelID=Base+0x1A2;SelectedID=CancelID;mModalDialogWindow.Area=OFBUIScale.Center(532,592,4);
   Hook(0x1A1,0xac76e005,delegate{OnTriggerOk();});Hook(0x1A2,0xac76e000,delegate{OnTriggerCancel();});
   for(int col=0;col<5;col++)for(int level=0;level<5;level++){PerkTrack track=Tracks[col];int tier=level;Hook((uint)(0x200+col*5+level),0xabba5100,delegate{mSelection.Toggle(track,tier);Draw();});}Draw();
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Hook(uint id,uint art,Sims3.Gameplay.Function action){Button b=Button(id);Ts2Skin.BindMask(b,art);b.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  private void Draw(){((Text)Child(0x104)).Caption=mSelection.Available.ToString();Button(0x1A1).Enabled=Pending.Count>0;Button(0x1A1).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar extras");Button(0x1A2).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar");
   for(int col=0;col<5;col++)for(int level=0;level<5;level++){PerkTrack track=Tracks[col];uint off=(uint)(col*5+level);Button b=Button(0x200+off);bool owned=mSelection.Owned(track,level),pending=mSelection.Chosen(track,level);int next=0;for(int j=0;j<5;j++)if(mSelection.Owned(track,j)||mSelection.Chosen(track,j))next++;b.Selected=owned||pending;b.Enabled=pending||(!owned&&level==next&&mSelection.Available>0);b.TooltipText=BusinessRules.PerkNames[(int)track][level]+"\n"+BusinessRules.PerkDescriptions[(int)track][level]+(owned?global::Elanvr.OpenForBusiness.OFBLocalization.Text("\nAdquirido"):pending?global::Elanvr.OpenForBusiness.OFBLocalization.Text("\nSelección pendiente"):"");Child(0x240+off).IgnoreMouse=true;Child(0x240+off).ShadeColor=new Color(owned||b.Enabled?0xffffffff:0x60ffffff);}
  }
  public override void OnTriggerOk(){TalentData t=Registry.Talents(mBusiness.OwnerSimId);Accepted=BusinessUI.Valid(mActor,mBusiness)&&PerkSelection.CanCommit(t.Perks,t.PerkPoints,Pending);EndDialog(Accepted?OkayID:CancelID);}
  public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public void Run(){StartModal();}
 }
}
