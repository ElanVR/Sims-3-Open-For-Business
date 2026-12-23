using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // "Negocio... > Horario del negocio": weekly opening days and hours (0.38.0).
 // 0.38.1: native TS3 look (tools/build_business_schedule_ui_0381.py): native check boxes
 // (an unchecked/checked pair swapped by Draw), round -/+ buttons, a small copy button per
 // row, round accept/cancel; the root has no background so the engine draws the modal frame.
 // Rules: BusinessScheduleRules. Texts: BusinessScheduleText (tools/build_business_schedule_ui_0380.py).
 public sealed class BusinessScheduleDialog:ModalDialog
 {
  private const uint Base=0xD0FBD000;private const string LayoutName="Elanvr.OpenForBusiness.BusinessSchedule";
  // Rows run Monday..Sunday; values are SimClock day indices (0 = Sunday).
  private static readonly int[] Order={1,2,3,4,5,6,0};
  private static bool Busy;private readonly Sim Actor;private readonly BusinessData Business;private readonly int Generation;
  private readonly List<BusinessDayHours> Week;private bool Automatic,Accepted;
  private BusinessScheduleDialog(Sim actor,BusinessData business):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Actor=actor;Business=business;Generation=Bootstrap.Generation;Week=BusinessScheduleRules.Week(business);
   // First use: the toggle starts on, since choosing hours is asking for them to be applied.
   Automatic=business.AutomaticHours||business.WeekSchedule==null;
   // 0.38.36: a community business always follows its hours (CommunityHours): the switch is hidden and stays on.
   if(business.PublicCommunity)Automatic=true;
   if(mModalDialogWindow==null)throw new InvalidOperationException("Schedule layout unavailable");
   Ts2Skin.PrepareLayout(mModalDialogWindow,LayoutName);OkayID=Base+0x10;CancelID=Base+0x11;SelectedID=OkayID;
   mModalDialogWindow.Area=OFBUIScale.Center(580,520,4);
   Hook(0x10,Accept);Hook(0x11,OnTriggerCancel);
   // The check box pair (0x04 unchecked, 0x05 checked) and the label's click area (0x03).
   foreach(uint b in new uint[]{0x03,0x04,0x05})Hook(b,delegate{Automatic=!Automatic;Draw();});
   for(int r=0;r<7;r++)
   {
    int row=r;uint id=(uint)r;
    // Day check box pair (0x20 unchecked = day off, 0x38 checked = working) and the day name's click area (0x30).
    foreach(uint b in new uint[]{0x20,0x30,0x38}){Hook(b+id,delegate{BusinessDayHours h=Week[Order[row]];h.Closed=!h.Closed;Draw();});Tip(b+id,T(BusinessScheduleText.ToggleDay));}
    // Copy this day's hours to the other working days (0x98).
    Hook(0x98+id,delegate{CopyFrom(Order[row]);});
    Hook(0x40+id,delegate{Shift(row,true,-1);});Hook(0x50+id,delegate{Shift(row,true,1);});
    Hook(0x58+id,delegate{Shift(row,false,-1);});Hook(0x68+id,delegate{Shift(row,false,1);});
    Set(0x28+id,SimClockUtils.GetDayAsText(SimClock.IntToDay(Order[r])));
    foreach(uint b in new uint[]{0x40,0x58})Tip(b+id,T(BusinessScheduleText.Earlier));
    foreach(uint b in new uint[]{0x50,0x68})Tip(b+id,T(BusinessScheduleText.Later));
   }
   Set(0x01,T(BusinessScheduleText.MenuName));Set(0x02,BusinessInfoDialog.DisplayName(business));Set(0x07,T(BusinessScheduleText.AutoOpen));
   Set(0x08,T(BusinessScheduleText.Day));Set(0x09,T(BusinessScheduleText.Opens));Set(0x0A,T(BusinessScheduleText.Closes));Set(0x0B,T(BusinessScheduleText.Hours));
   Button ok=Button(0x10),cancel=Button(0x11);if(ok!=null)ok.TooltipText=OFBLocalization.Text("Aceptar");if(cancel!=null)cancel.TooltipText=OFBLocalization.Text("Cancelar");
   Draw();
  }
  private static string T(ulong key,params object[] args){return BusinessScheduleText.Text(key,args);}
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Set(uint id,string value){Text text=Child(id)as Text;if(text!=null){text.Caption=value??"";text.IgnoreMouse=true;}}
  private void Show(uint id,bool visible){WindowBase w=Child(id);if(w!=null){w.Visible=visible;if(!(w is Button))w.IgnoreMouse=true;}}
  private void Tip(uint id,string text){Button b=Button(id);if(b!=null)b.TooltipText=text;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
  // 0.38.33: opened from the Edit Town lot panel (TownBusinessBar) there is no acting Sim: the business must still exist.
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&(Actor==null?Registry.Data.Businesses.Contains(Business):BusinessUI.Valid(Actor,Business));}}
  // Test bench: the open window.
  internal static BusinessScheduleDialog Open;
  private static string Clock(int minutes){minutes=((minutes%1440)+1440)%1440;return SimClockUtils.GetText(minutes/60,minutes%60);}
  private static string Hours(int minutes){int whole=minutes/60;return minutes%60==0?whole.ToString():whole+"½";}
  private void Shift(int row,bool open,int direction)
  {
   BusinessDayHours h=Week[Order[row]];if(h.Closed)return;int step=direction*BusinessScheduleRules.Step;
   if(open)h.Open=((h.Open+step)%1440+1440)%1440;else h.Close=((h.Close+step)%1440+1440)%1440;Draw();
  }
  private void CopyFrom(int day)
  {
   BusinessDayHours source=Week[day];if(source.Closed)return;
   foreach(BusinessDayHours h in Week)if(!h.Closed){h.Open=source.Open;h.Close=source.Close;}Draw();
  }
  private void Draw()
  {
   for(int r=0;r<7;r++)
   {
    uint id=(uint)r;BusinessDayHours h=Week[Order[r]];bool on=!h.Closed;int length=BusinessScheduleRules.Length(h);
    Show(0x20+id,!on);Show(0x38+id,on);Show(0x80+id,on);Show(0x88+id,on);Show(0x90+id,on);Show(0x98+id,on);Tip(0x98+id,T(BusinessScheduleText.CopyAll,SimClockUtils.GetDayAsText(SimClock.IntToDay(Order[r]))));
    Text name=Child(0x28+id)as Text;if(name!=null)name.TextColor=new Color(on?0xff0b246eu:0xff7a89a2u);
    foreach(uint b in new uint[]{0x40,0x48,0x50,0x58,0x60,0x68})Show(b+id,on);
    Show(0x70+id,on);Show(0x78+id,!on);Set(0x78+id,T(BusinessScheduleText.DayOff));
    Set(0x48+id,Clock(h.Open));Set(0x60+id,Clock(h.Close));Set(0x70+id,on?T(BusinessScheduleText.HoursValue,Hours(length)):"");
    WindowBase close=Child(0x60+id);if(close!=null)close.TooltipText=length==1440?T(BusinessScheduleText.AllDay):h.Close<h.Open?T(BusinessScheduleText.NextDay):"";
   }
   Show(0x05,Automatic);Show(0x04,!Automatic);
   int days=BusinessScheduleRules.OpenDays(Week);
   Set(0x0C,days==0?T(BusinessScheduleText.AllClosed):T(BusinessScheduleText.Summary,days,Hours(BusinessScheduleRules.WeeklyMinutes(Week))));
   Set(0x0E,Business.PublicCommunity?TownBusinessText.Text(TownBusinessText.CommunityHint):Automatic?T(BusinessScheduleText.Hint):T(BusinessScheduleText.AutoOffHint));
   if(Business.PublicCommunity)foreach(uint b in new uint[]{0x03,0x04,0x05,0x07})Show(b,false);
   Button ok=Button(0x10);if(ok!=null)ok.Enabled=Current;
  }
  private void Accept(){if(!Current){OnTriggerCancel();return;}Accepted=true;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  // 0.38.33: the same window for one business from Edit Town (no acting Sim; no notification).
  public static bool ShowTown(BusinessData business){return Show(null,business);}
  public static bool Show(Sim actor,BusinessData business)
  {
   if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||business==null||!(actor==null?Registry.Data.Businesses.Contains(business):BusinessUI.Valid(actor,business)))return false;
   SaleTool.Stop();Busy=true;
   try
   {
    using(BusinessScheduleDialog dialog=new BusinessScheduleDialog(actor,business))
    {
     Open=dialog;try{dialog.StartModal();}finally{Open=null;}if(!dialog.Accepted||!dialog.Current)return false;
     BusinessScheduleRules.Store(business,dialog.Week);business.AutomaticHours=dialog.Automatic;
     string days="";foreach(BusinessDayHours h in business.WeekSchedule)days+=(days.Length==0?"":",")+(h.Closed?"off":h.Open+"-"+h.Close);
     Bootstrap.Trace("BUSINESS_SCHEDULE; business="+business.LotId+"; automatic="+business.AutomaticHours+"; week="+days);
     Bootstrap.Notify(actor,T(BusinessScheduleText.Saved,business.Name),false);return true;
    }
   }
   finally{Busy=false;}
  }
 }
}
