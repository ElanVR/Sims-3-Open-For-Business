"""One-time source integration; exact anchors prevent broad rewrites."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new):
 p=B/rel;s=p.read_text(encoding='utf8');assert s.count(old)==1,(rel,old,s.count(old));p.write_text(s.replace(old,new),encoding='utf8')
def guarded(code):return '\n#if GAME\n'+code+'\n#endif\n'
def main():
 edit('modules/core/persistence/Registry.cs','public bool Clothing,Pets;','public bool Clothing,Pets;'+guarded('        public SmallPetSale SmallPet;'))
 p='modules/core/business/Market.cs'
 edit(p,'            if(obj is PetShopDisplay)return !obj.HasBeenDestroyed;',guarded('            if(SmallPetRetail.Habitat(obj))return SmallPetRetail.CanMark(obj);\n            if(obj is MinorPet)return false;')+'            if(obj is PetShopDisplay)return !obj.HasBeenDestroyed;')
 edit(p,'            if(obj is PetShopDisplay)return PetShop.Mark(b,(PetShopDisplay)obj);',guarded('            if(SmallPetRetail.Habitat(obj))return SmallPetRetail.Mark(b,obj);')+'            if(obj is PetShopDisplay)return PetShop.Mark(b,(PetShopDisplay)obj);')
 edit(p,'                if(s.Pets){PetShop.RecoverStock(s);continue;}',guarded('                if(s.SmallPet!=null){SmallPetRetail.Recover(s);continue;}')+'                if(s.Pets){PetShop.RecoverStock(s);continue;}')
 edit(p,'            if(s!=null&&s.Pets)return PetShop.Restock(s,worker);',guarded('            if(s!=null&&s.SmallPet!=null)return SmallPetRetail.Restock(s,worker,false);')+'            if(s!=null&&s.Pets)return PetShop.Restock(s,worker);')
 edit(p,'            if(stock.Template!=null&&!stock.Template.HasBeenDestroyed)return true;',guarded('            if(stock.SmallPet!=null)return true;')+'            if(stock.Template!=null&&!stock.Template.HasBeenDestroyed)return true;')
 edit(p,'        public static bool RestockPublic(StockData stock)\n        {','        public static bool RestockPublic(StockData stock)\n        {'+guarded('            if(stock!=null&&stock.SmallPet!=null)return SmallPetRetail.Restock(stock,null,true);'))
 edit(p,'            BusinessSession session=Session(visit.Business,false);GameObject obj=stock.Display;',guarded('            if(stock.SmallPet!=null)return SmallPetRetail.Take(visit,stock);')+'            BusinessSession session=Session(visit.Business,false);GameObject obj=stock.Display;')
 edit(p,'            if(item.Object is PetSaleToken)return PetShop.Return(item);',guarded('            if(item.Stock!=null&&item.Stock.SmallPet!=null)return SmallPetRetail.Return(item);')+'            if(item.Object is PetSaleToken)return PetShop.Return(item);')
 edit(p,'try{if(unit.Object is PetSaleToken)', 'try{'+guarded('if(unit.Stock!=null&&unit.Stock.SmallPet!=null){if(unit.Paid||unit.Returned||SmallPetRetail.Return(unit))Registry.Data.PendingReturns.Remove(unit);continue;}')+'if(unit.Object is PetSaleToken)')
 edit(p,'                foreach(BasketItem item in items){item.Paid=true;PublicRetail.Purchased(b,item.Stock);item.Object=null;}',guarded('                SmallPetRetail.Delivered(items);')+'                foreach(BasketItem item in items){item.Paid=true;PublicRetail.Purchased(b,item.Stock);item.Object=null;}')
 edit(p,'            if(s.Pets){PetShop.Unmark(s);return;}',guarded('            if(s.SmallPet!=null){SmallPetRetail.Unmark(s);return;}')+'            if(s.Pets){PetShop.Unmark(s);return;}')
 p='modules/retail/logic/SaleUse.cs'
 edit(p,'public static bool Blocked(GameObject obj){','public static bool Blocked(GameObject obj){'+guarded('if(SmallPetRetail.Protected(obj))return true;'))
 edit(p,'public InteractionTestResult Test(ref InteractionInstanceParameters p,ref GreyedOutTooltipCallback tip){','public InteractionTestResult Test(ref InteractionInstanceParameters p,ref GreyedOutTooltipCallback tip){'+guarded('if(SmallPetRetail.Protected(Owner)){tip=null;return InteractionTestResult.GenericFail;}'))
 edit(p,'public void AddInteractions(InteractionObjectPair p,IActor actor,List<InteractionObjectPair> results){','public void AddInteractions(InteractionObjectPair p,IActor actor,List<InteractionObjectPair> results){'+guarded('if(SmallPetRetail.Protected(Owner))return;'))
 p='modules/core/lifecycle/Bootstrap.cs'
 edit(p,'            Crafting.Bind(obj);BusinessUseRules.Bind(obj);','            Crafting.Bind(obj);BusinessUseRules.Bind(obj);'+guarded('            SmallPetRetail.Bind(obj);'))
 s=(B/p).read_text(encoding='utf8');assert '0.34.2'in s;(B/p).write_text(s.replace('0.34.2','0.34.3'),encoding='utf8')
 p='modules/pets/logic/PetShop.cs'
 edit(p,'   ProcessPurchases();','   ProcessPurchases();'+guarded('   SmallPetRetail.Tick();'))
 p='modules/retail/logic/displays/FixtureMotion.cs'
 edit(p,'   ShopDisplay display=merchandise==null?null:merchandise.Parent as ShopDisplay;',guarded('   if(SmallPetRetail.Habitat(merchandise))return true;')+'   ShopDisplay display=merchandise==null?null:merchandise.Parent as ShopDisplay;')
if __name__=='__main__':main()
