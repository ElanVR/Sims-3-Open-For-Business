"""Guarded in-place edits; canonical C# hard links remain intact."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(p,old,new):
 p=B/p;s=p.read_text(encoding='utf8');assert s.count(old)==1,(p,old[:140],s.count(old));p.write_text(s.replace(old,new),encoding='utf8')
def main():
 edit('modules/core/interactions/Interactions.cs','BusinessUI.PhoneAction(Actor,d.Command);return true;','if(d.Command==3||d.Command==4){BusinessUI.PhoneAction(Actor,d.Command);return true;}return BusinessDeviceAction.Queue(Actor,Target,d.Command);')
 edit('modules/core/interactions/OpenOwnedBusiness.cs','return BusinessUI.OpenOwnedCommunity(Actor);','return BusinessDeviceAction.Queue(Actor,Target,5);')
 # One decision is captured after routing; existing entry points still decide
 # internally. The nullable overload only serves the original scene transaction.
 for file,signature,forward in [
  ('modules/shared/customers/CustomerAttention.cs','public static bool Apply(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode,StockData suggested,InteractionInstance owner)','Apply(seller,customer,visit,mode,suggested,owner,null)'),
  ('modules/restaurant/logic/RestaurantCustomers.cs','public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode)','ApplySales(seller,customer,v,mode,null)'),
  ('modules/ticket_venues/logic/TicketBrowsing.cs','public static bool ApplySales(Sim seller,Sim customer,VisitData v,BusinessSocial.Mode mode,InteractionInstance owner)','ApplySales(seller,customer,v,mode,owner,null)')]:
  edit(file,signature,signature+'{return '+forward+';}\n  '+signature[:-1]+',bool? decision)')
  s=(B/file).read_text(encoding='utf8');start=s.index('   bool accepted=CustomerSalesRules.Accept(');end=s.index('\n   if(',s.index('if(technique==SalesTechnique.Manipulate)',start))
  # CustomerAttention has generation between the original decision and dialog.
  chunk=s[start:end];chunk=chunk.replace('bool accepted=CustomerSalesRules.Accept(','bool accepted=decision.HasValue?decision.Value:CustomerSalesRules.Accept(').replace('if(technique==SalesTechnique.Manipulate)','if(!decision.HasValue&&technique==SalesTechnique.Manipulate)');s=s[:start]+chunk+s[end:];(B/file).write_text(s,encoding='utf8')
 edit('modules/shared/customers/CustomerAttention.cs','RestaurantCustomers.ApplySales(seller,customer,visit,mode);','RestaurantCustomers.ApplySales(seller,customer,visit,mode,decision);')
 file='modules/shared/customers/CustomerAttention.cs'
 edit(file,'  public static int Personality(','''  public static bool Decide(Sim seller,Sim customer,VisitData visit,BusinessSocial.Mode mode)
  {
   SalesTechnique technique=Technique(mode);TalentData talent=Registry.Talents(seller.SimDescription.SimDescriptionId);Relationship relation=Relationship.Get(seller,customer,true);double liking=relation==null?0:relation.LTR.Liking;
   if(relation!=null&&relation.STC!=null&&relation.STC.InNegativeContext)liking=Math.Min(liking,-30);
   if(technique==SalesTechnique.Manipulate)return customer.IsSelectable?Sims3.UI.TwoButtonDialog.Show(OFBLocalization.Text(RestaurantCustomers.Considering(visit)!=null?"¿Aceptar la propuesta de comer aquí?":"¿Aceptar la propuesta de compra?"),OFBLocalization.Text("Aceptar"),OFBLocalization.Text("Rechazar")):CustomerSalesRules.Accept(technique,0,customer.MoodManager.MoodValue,visit.Business.Customer(visit.SimId).Loyalty,0,false);
   return CustomerSalesRules.Accept(technique,talent.Badge(BadgeKind.Sales),customer.MoodManager.MoodValue,liking,Personality(technique==SalesTechnique.Dazzle?customer:seller,technique==SalesTechnique.Basic),customer.TraitManager.HasElement(TraitNames.Frugal));
  }
  public static int Personality(''')
 # Keep saved type identities, Definition inheritance and reservation ownership.
 for file,cls in [('modules/shared/socials/BusinessSocial.cs','BusinessSocial'),('modules/shared/perks/BusinessPerkLesson.cs','BusinessPerkLesson'),('modules/shared/perks/BusinessInfluence.cs','BusinessInfluence'),('modules/clothing/logic/ClothingSuggest.cs','ClothingSuggestionSocial')]:
  edit(file,'class '+cls+':SocialInteractionA','class '+cls+':OriginalBusinessSocial')
 file='modules/shared/socials/BusinessSocial.cs'
 a=(B/file).read_text(encoding='utf8');start=a.index('            // Bound the conversation');end=a.index('            return true;',start);a=a[:start]+'            // The finite original scene owns its duration; no five-minute Chat alarm.\n'+a[end:];(B/file).write_text(a,encoding='utf8')
 edit(file,'bool result=base.Run();','''bool sceneAccepted=perkAccepted;
                bool result=def.Action==Mode.Teach?base.Run():OriginalScene(delegate{
                    if(def.Action==Mode.Network)return "Network"+(sceneAccepted?"Accept":"Reject");
                    if(def.Action==Mode.Encourage)return "Cheer"+(sceneAccepted?"Accept":"Reject");
                    if(def.Action==Mode.Speech)return "Speech"+(sceneAccepted?"Accept":"Reject");
                    VisitData current=Market.Visit(Target);if(current==null||current.Completed)return null;
                    if(def.Action==Mode.Help){suggested=CustomerOffer.Desired(current,mRetailWanted);if(suggested==null){sceneAccepted=false;return "AskedHelpdontHave";}}
                    sceneAccepted=CustomerAttention.Decide(Actor,Target,current,def.Action);
                    return SceneName(def.Action,sceneAccepted);
                },null);''')
 edit(file,'TicketBrowsing.ApplySales(Actor,Target,v,def.Action,this):CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this);','TicketBrowsing.ApplySales(Actor,Target,v,def.Action,this,sceneAccepted):CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this,sceneAccepted);')
 edit(file,'        public static bool Push(','''        public static string SceneName(Mode mode,bool accepted)
        {string name=mode==Mode.Manipulate?"Manipulate":mode==Mode.Help?"SalesHelp":mode==Mode.Show?"SalesShow":mode==Mode.HardSell?"SalesHard":mode==Mode.Discount?"SalesDiscount":mode==Mode.Dazzle?"SalesDazzle":"SalesBasic";return name+(accepted?"Accept":"Reject");}
        public static bool Push(''')
 file='modules/shared/perks/BusinessPerkLesson.cs'
 edit(file,'    if(!base.Run()||','    if(!OriginalScene(accepted?"Knowledge":"OrderReject")||')
 s=(B/file).read_text(encoding='utf8');start=s.index('   mEnd=AlarmManager.Global.AddAlarm(');end=s.index('return true;',start);s=s[:start]+'   '+s[end:];(B/file).write_text(s,encoding='utf8')
 edit('modules/shared/perks/BusinessInfluence.cs','if(!base.Run()||','if(!OriginalScene("OrderAccept")||')
 file='modules/clothing/logic/ClothingSuggest.cs'
 edit(file,'if(!base.Run()||','bool decision=false;if(!OriginalScene(delegate{decision=CustomerAttention.Decide(Actor,Target,visit,BusinessSocial.Mode.Show);return BusinessSocial.SceneName(BusinessSocial.Mode.Show,decision);},null)||')
 edit(file,'CustomerAttention.Apply(Actor,Target,visit,BusinessSocial.Mode.Show,Stock,this);','CustomerAttention.Apply(Actor,Target,visit,BusinessSocial.Mode.Show,Stock,this,decision);')
 s=(B/file).read_text(encoding='utf8');start=s.index('mAlarm=AlarmManager.Global.AddAlarm(');end=s.index('return true;',start);s=s[:start]+s[end:];(B/file).write_text(s,encoding='utf8')
 # Employee definitions remain immediate only as queue dispatchers. All gameplay
 # and modals now belong to a cancellable paired interaction.
 file='modules/shared/employees/EmployeeManagement.cs'
 edit(file,'        // Administrative commands deliberately do not start an ordinary conversation\n    // or pull a worker out of a linked checkout animation.','        // Commands queue a finite original social after any linked service ends.') if False else None
 edit(file,'        protected override bool Run()\n        {','''        protected override bool Run(){Definition definition=InteractionDefinition as Definition;return definition!=null&&EmployeeOrder.Queue(Actor,Target,definition);}
        internal static bool Apply(Sim Actor,Sim Target,Definition d,EmployeeOrder order)
        {''')
 edit(file,'Definition d=InteractionDefinition as Definition;BusinessData b;StaffData employee;','BusinessData b;StaffData employee;')
 edit(file,'int generation=Bootstrap.Generation;string value=StringInputDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar salario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Salario por hora en simoleones"),employee.HourlyWage.ToString(),true,6);int wage;if(value!=null&&int.TryParse(value,out wage)','int generation=Bootstrap.Generation;int wage=order.Wage;if(wage>=0')
 edit(file,'if(TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Despedir a {0} y liquidar su salario pendiente?",Target.FullName),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Despedir"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"))&&generation==Bootstrap.Generation','if(generation==Bootstrap.Generation')
 edit(file,'ChooseUniform(Actor,Target,b,employee);return true;','if(order.Uniform!=null)EmployeeUniforms.Assign(Target,b,employee,order.Uniform);return true;')
 edit(file,'        private static bool Busy(','        internal static bool Busy(')
 edit('modules/core/lifecycle/Bootstrap.cs','0.33.8','0.34.0')
if __name__=='__main__':main()
