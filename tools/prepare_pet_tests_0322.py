from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new):
 p=B/rel;s=p.read_text(encoding='utf8');assert old in s,(rel,old);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 for name in ['PetCheckoutTests0320.cs','PetCheckoutTests0321.cs']:
  edit('tests/'+name,'public enum ProductVersion{EP5}','public enum ProductVersion{BaseGame,EP5}')
  edit('tests/'+name,'return Refuse?null:new PetSaleToken();','return Refuse||n!="ElanvrOFBPetSaleToken"||p!=ProductVersion.BaseGame?null:new PetSaleToken();')
 p='tests/RetailConsiderationBoundary0301.cs'
 edit(p,' public class InteractionInstance { public object Target; }',' public class InteractionInstance { public object Target; }\n public abstract class InteractionDefinition{public abstract InteractionInstance CreateInstance(object target,Sim actor,Sims3.Gameplay.Autonomy.InteractionPriority p,bool autonomous,bool cancellable);}')
 edit(p,'  public class Definition\n','  public class Definition:InteractionDefinition\n')
 edit(p,'   public InteractionInstance CreateInstance(','   public override InteractionInstance CreateInstance(')
 edit(p,' public class BuyDisplayCar:InteractionInstance{}',''' public class PetShopBrowse:InteractionInstance
 {
  public class Definition:InteractionDefinition
  {readonly StockData Stock;public Definition(StockData stock){Stock=stock;}public override InteractionInstance CreateInstance(object t,Sim a,Sims3.Gameplay.Autonomy.InteractionPriority p,bool auto,bool cancel){return Browse.FailCreate?null:new PetShopBrowse{Target=Stock.Display};}}
 }
 public class BuyDisplayCar:InteractionInstance{}''')
 edit('tests/RetailLegacyBoundary0301.cs','  public static bool Continue(object visit,object stock,object owner,int bonus){return false;}','''  public static Sims3.Gameplay.Interactions.InteractionInstance CreateBrowse(object stock,object sim,object priority)
  {string name=Get(stock,"Pets")is bool&&(bool)Get(stock,"Pets")?"PetShopBrowse":Get(stock,"Clothing")is bool&&(bool)Get(stock,"Clothing")?"ClothingBrowse":"Browse";Type t=Host.GetType("Elanvr.OpenForBusiness."+name+"+Definition");if(t==null)return null;object definition=Activator.CreateInstance(t,new object[]{stock});MethodInfo method=t.GetMethod("CreateInstance");return method==null?null:method.Invoke(definition,new object[]{Get(stock,"Display"),sim,priority,false,true})as Sims3.Gameplay.Interactions.InteractionInstance;}
  public static bool Continue(object visit,object stock,object owner,int bonus){return false;}''')
 edit('tests/RetailConsiderationTests0301.cs','  Case("clothing continuation uses clothing browse",delegate{','''  Case("pet continuation resumes its specialized decision after sales",delegate{
   stock.Pets=true;Begin();visit.Shopping.Interest=84;var seller=new InteractionInstance();var receiver=new InteractionInstance();
   RetailConsideration.BeginSales(visit,seller,receiver);sim.CurrentInteraction=receiver;RetailConsideration.SalesReady(visit,seller);
   Check(RetailConsideration.Continue(visit,stock,seller,7),"pet continuation enqueued");var next=sim.InteractionQueue.Items[0];
   Check(next is PetShopBrowse,"pet continuation never falls through generic retail");RetailConsideration.End(visit,seller);
   Check(sim.ProgressMeter==null,"resumed decision remains hidden until arrival");sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"pet arrival resumes original owner");Near(visit.Shopping.Interest,91,"interest and pending sales bonus retained once");
  });
  Case("clothing continuation uses clothing browse",delegate{''')
 # Release tests carry their own stage and check a mutant matching the actual
 # installed defect, in addition to the existing financial/return failures.
 p=B/'tools/verify_pet_policy_0321.py';s=p.read_text(encoding='utf8').replace('pet_fixes_0_32_1/tests/checkout','pet_resume_0_32_2/tests/checkout')
 s=s.replace("for name,old,new in [(","for name,old,new in [('receipt_wrong_resource_group','ProductVersion.BaseGame','ProductVersion.EP5'),(",1)
 (B/'tools/verify_pet_policy_0322.py').write_text(s,encoding='utf8')
 # Keep restoration of the native autonomy counter inside the finally even
 # when a saved wait discovers an empty/detached case on resume.
 edit('modules/pets/logic/PetShop.cs','   if(!Held(Actor,Target))return false;\n   try{','   try{\n    if(!Held(Actor,Target))return false;')
 edit('modules/pets/logic/PetShopInteraction.cs','BusinessData b=Registry.ForStock(stock);VisitData visit=null;CustomerBrain brain=null;','BusinessData b=Registry.ForStock(stock);VisitData visit=b==null?null:Market.Visit(Actor,b);CustomerBrain brain=null;')
 print('0322 boundaries, resumed pet decision and wrong-group negative control prepared.')
if __name__=='__main__':main()
