using System;
using System.Collections.Generic;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // 0.38.28: the staff assignment window, list + card in native TS3 art (Elanvr.OpenForBusiness.StaffPicker,
 // tools/build_staff_picker_ui_03828.py). User 10/12/2026: design A; the card shows the badges as icons and a
 // summary of the employee's skills. BusinessUI.AssignStaff builds the entries and falls back to the 0.38.27
 // ObjectPicker if this window cannot open.
 public sealed class StaffPickerDialog:ModalDialog
 {
  private const uint Base=0xD0FDB000;private const int PerPage=6;private const string Layout="Elanvr.OpenForBusiness.StaffPicker";
  public sealed class Entry{public object Item;public SimDescription Sim;public string Assignment;public bool Here;public ulong Id;}
  private static bool sBusy;
  // Test bench: the open window, its items (the clear post last) and Choose.
  internal static StaffPickerDialog Current;
  private readonly List<Entry> mEntries;private readonly BusinessData mBusiness;private readonly string mClear;
  private readonly Dictionary<uint,UIImage> mPhotos=new Dictionary<uint,UIImage>();
  private int mPage,mSelected;private object mResult;
  private StaffPickerDialog(string title,BusinessData b,List<Entry> entries,string clear):base(Layout,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mBusiness=b;mEntries=entries;mClear=clear;
   try{
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de personal.");
    OkayID=Base+1;CancelID=Base+2;SelectedID=OkayID;mModalDialogWindow.Area=OFBUIScale.Center(712,536,0);
    Set(8,title);Set(7,b.Name);
    Set(0x56,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Insignias"));Set(0x58,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Habilidades"));
    Hook(1,Accept);Hook(2,OnTriggerCancel);
    Hook(3,delegate{if(mPage>0){mPage--;Draw();}});Hook(4,delegate{if((mPage+1)*PerPage<mEntries.Count){mPage++;Draw();}});
    for(uint n=0;n<PerPage;n++){int row=(int)n;Hook(0x10+n,delegate{int i=mPage*PerPage+row;if(i<mEntries.Count){mSelected=i;}Draw();});}
    Button clearButton=Child(9)as Button;
    if(clearButton!=null){clearButton.Visible=clear!=null;clearButton.TooltipText=clear??string.Empty;}
    Hook(9,delegate{if(mClear!=null){mResult=BusinessUI.ClearAssignment;EndDialog(OkayID);}});
    for(uint k=0;k<7;k++){Skill skill=SkillManager.GetStaticSkill(BusinessDialog.Skills[k]);Window icon=Child(0x60+k)as Window;ImageDrawable d=icon==null?null:icon.Drawable as ImageDrawable;if(d!=null&&skill!=null){d.Image=UIManager.LoadUIImage(skill.IconKey);icon.Invalidate();}}
    mSelected=Math.Max(0,mEntries.FindIndex(delegate(Entry e){return e.Here;}));mPage=mSelected/PerPage;
    UiFontGuard.Prepare(mModalDialogWindow);Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private void Set(uint id,string caption){Text text=Child(id)as Text;if(text!=null){text.Caption=caption??string.Empty;text.IgnoreMouse=true;}}
  private void Visible(uint id,bool value){WindowBase w=Child(id);if(w!=null)w.Visible=value;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Child(id)as Button;if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Staff picker UI",ex);mResult=null;EndDialog(CancelID);}};}
  private void Mark(uint id,bool value){Button b=Child(id)as Button;if(b==null)return;if(b.Selected==value)b.Selected=!value;b.Selected=value;}
  private void Accept(){mResult=mSelected<mEntries.Count?mEntries[mSelected].Item:null;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}
  public override void OnTriggerCancel(){mResult=null;EndDialog(CancelID);}
  private void Photo(uint id,SimDescription sim)
  {
   Window window=Child(id)as Window;ImageDrawable drawable=window==null?null:window.Drawable as ImageDrawable;if(drawable==null)return;
   UIImage old;if(mPhotos.TryGetValue(id,out old)){drawable.Image=null;old.Dispose();mPhotos.Remove(id);}
   UIImage image=sim==null?null:UIUtils.GetUIImageFromThumbnailKey(sim.GetThumbnailKey(ThumbnailSize.Large,0));
   if(image!=null){drawable.Image=image;mPhotos[id]=image;}window.IgnoreMouse=true;window.Invalidate();
  }
  private bool Present(SimDescription d)
  {
   Sims3.Gameplay.Actors.Sim s=d==null?null:d.CreatedSim;Sims3.Gameplay.Core.Lot lot=Registry.Lot(mBusiness);
   return s!=null&&!s.HasBeenDestroyed&&lot!=null&&s.LotCurrent==lot;
  }
  private void Draw()
  {
   int pages=Math.Max(1,(mEntries.Count+PerPage-1)/PerPage);mPage=Math.Min(mPage,pages-1);
   foreach(uint id in new uint[]{3,4,6})Visible(id,pages>1);
   Button prev=Child(3)as Button,next=Child(4)as Button;if(prev!=null)prev.Enabled=mPage>0;if(next!=null)next.Enabled=mPage<pages-1;Set(6,(mPage+1)+" / "+pages);
   for(uint n=0;n<PerPage;n++)
   {
    int i=mPage*PerPage+(int)n;bool on=i<mEntries.Count;foreach(uint slot in new uint[]{0x10+n,0x20+n,0x30+n,0x38+n})Visible(slot,on);if(!on)continue;
    Entry e=mEntries[i];Mark(0x10+n,i==mSelected);Photo(0x20+n,e.Sim);Set(0x30+n,e.Sim.FullName);Set(0x38+n,e.Assignment);
    WindowBase row=Child(0x10+n);if(row!=null)row.TooltipText=e.Sim.FullName+" · "+e.Assignment;
   }
   Entry s=mEntries[mSelected];Photo(0x52,s.Sim);Set(0x50,s.Sim.FullName);Set(0x51,s.Assignment);
   Set(0x53,Present(s.Sim)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("En el solar"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fuera del solar"));
   // Badges: the skills panel's badge art, earned ones in BadgeRules.DisplayOrder.
   TalentData t=Registry.Talents(s.Id);int slotCount=0;string[] names=BusinessDialog.Badges;
   foreach(int n in BadgeRules.DisplayOrder)
   {
    int level=t==null?0:t.Badge((BadgeKind)n);if(level<=0)continue;WindowBase w=Child(0x180+(uint)slotCount);if(w==null)break;
    BadgeArt.Set(w,BadgeArt.Key((BadgeKind)n,level,false,false));w.Visible=true;w.TooltipText=names[n]+" · "+(level==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bronce"):level==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Plata"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Oro"));slotCount++;
   }
   for(int k=slotCount;k<7;k++)Visible(0x180+(uint)k,false);
   Set(0x57,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin insignias"));Visible(0x57,slotCount==0);
   // Skills: the seven business skills as the skills panel's icon + bubble meter.
   string[] labels=BusinessDialog.SkillLabels;
   for(uint k=0;k<7;k++)
   {
    int level=Market.DescriptionSkill(s.Sim,BusinessDialog.Skills[k]);Skill skill=SkillManager.GetStaticSkill(BusinessDialog.Skills[k]);int max=skill==null||skill.MaxSkillLevel<=0?10:skill.MaxSkillLevel;
    BubbleMeter meter=Child(0x68+k)as BubbleMeter;if(meter!=null){meter.Initialize(0,max,Math.Min(level,max));meter.IgnoreMouse=false;}
    string tip=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · nivel {1}",labels[k],level);WindowBase icon=Child(0x60+k);if(icon!=null)icon.TooltipText=tip;if(meter!=null)meter.TooltipText=tip;
   }
  }
  public override void Dispose(){foreach(uint id in mPhotos.Keys){Window w=Child(id)as Window;if(w!=null&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;}foreach(UIImage image in mPhotos.Values)image.Dispose();mPhotos.Clear();if(Current==this)Current=null;base.Dispose();}
  // Returns the chosen entry's Item, BusinessUI.ClearAssignment, or null (cancelled). Throws if the window cannot open.
  public static object Show(string title,BusinessData b,List<Entry> entries,string clear)
  {
   if(sBusy||!ModalDialog.EnableModalDialogs||entries==null||entries.Count==0)return null;sBusy=true;
   try{using(StaffPickerDialog dialog=new StaffPickerDialog(title,b,entries,clear)){Current=dialog;dialog.StartModal();Current=null;return dialog.mResult;}}
   finally{sBusy=false;Current=null;}
  }
  // Test bench helpers.
  internal List<object> Items{get{List<object> items=new List<object>();foreach(Entry e in mEntries)items.Add(e.Item);if(mClear!=null)items.Add(BusinessUI.ClearAssignment);return items;}}
  internal string Describe(object item){if(item==BusinessUI.ClearAssignment)return "clear="+mClear;Entry e=mEntries.Find(delegate(Entry x){return x.Item==item||x.Item!=null&&x.Item.Equals(item);});return e==null?"?":e.Sim.FullName+" | "+e.Assignment+" | present="+Present(e.Sim);}
  internal bool Choose(Predicate<object> pick)
  {
   if(pick!=null&&mClear!=null&&pick(BusinessUI.ClearAssignment)){mResult=BusinessUI.ClearAssignment;EndDialog(OkayID);return true;}
   int i=pick==null?-1:mEntries.FindIndex(delegate(Entry e){return pick(e.Item);});
   if(i<0){OnTriggerCancel();return false;}
   mSelected=i;mPage=i/PerPage;Draw();Accept();return true;
  }
 }
}
