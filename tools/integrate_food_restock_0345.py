"""One-time, exact source edits for the prepared-food supply path."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new,count=1):
 p=B/rel;s=p.read_text(encoding='utf8');assert s.count(old)==count,(rel,s.count(old),old);p.write_text(s.replace(old,new),encoding='utf8')
def g(code):return '\n#if GAME\n'+code+'\n#endif\n'
def main():
 edit('modules/core/persistence/Registry.cs','public SmallPetSale SmallPet;','public SmallPetSale SmallPet;\n        public string FoodRecipeKey,FoodContainerType;')
 p='modules/core/business/Market.cs'
 edit(p,'            s.Manufactured=IsCrafted(obj);s.Value=',g('            FoodRestock.Capture(s,obj);')+'            s.Manufactured=IsCrafted(obj);s.Value=')
 edit(p,'            GameObject obj=replacement;int cost=0;','            GameObject obj=replacement;int cost=0;bool matchingFood=false;'+g('            if(s.Manufactured&&FoodRestock.Applies(s)){if(obj==null)obj=FoodRestock.Find(s,worker);if(!FoodRestock.Matches(s,worker,obj))return false;matchingFood=true;}'))
 edit(p,'||s.Name!=obj.CatalogName||Registry.StockFor(obj)!=null','||(!matchingFood&&s.Name!=obj.CatalogName)||Registry.StockFor(obj)!=null')
 edit(p,'            Bootstrap.Bind(obj);return true;\n        }\n        public static bool EnsurePublicTemplate',g('            if(matchingFood)FoodRestock.Capture(s,obj);')+'            Bootstrap.Bind(obj);return true;\n        }\n        public static bool EnsurePublicTemplate')
 # A legacy live stock is captured before its original leaves for the basket.
 edit(p,'            stock.Position=obj.Position;stock.Forward=obj.ForwardVector;stock.Parent=obj.Parent as GameObject;',g('            FoodRestock.Capture(stock,obj);')+'            stock.Position=obj.Position;stock.Forward=obj.ForwardVector;stock.Parent=obj.Parent as GameObject;')
 edit(p,'&&!stock.Manufactured&&session!=null&&session.HasWorker(StaffJob.Restock)','&&(!stock.Manufactured'+g('                ||FoodRestock.AnySupply(stock)')+')&&session!=null&&session.HasWorker(StaffJob.Restock)')
 p='modules/core/interactions/Interactions.cs'
 anchor='                StandardEntry();BeginCommodityUpdates();bool done=false;\n                try{\n                    int badge=Registry.Talents(Actor.SimDescription.SimDescriptionId).Badge(BadgeKind.Restock);'
 edit(p,anchor,'                GameObject replacement=null;'+g('                if(FoodRestock.Applies(def.Stock)){replacement=FoodRestock.Resolve(def.Stock,Actor,Actor.IsSelectable&&!Autonomous);if(replacement==null){Bootstrap.Trace("FOOD_RESTOCK_UNAVAILABLE; product="+def.Stock.Name);return false;}}')+anchor)
 edit(p,'Market.Restock(def.Stock,Actor,null);','Market.Restock(def.Stock,Actor,replacement);')
 p='modules/core/lifecycle/Bootstrap.cs'
 edit(p,'            BusinessUseRules.Restore(obj);SaleUse.Bind(obj);if(ModRemoval.InProgress)return;',g('            FoodRestock.Capture(Registry.StockFor(obj),obj);')+'            BusinessUseRules.Restore(obj);SaleUse.Bind(obj);if(ModRemoval.InProgress)return;')
 s=(B/p).read_text(encoding='utf8');assert '0.34.4'in s;(B/p).write_text(s.replace('0.34.4','0.34.5'),encoding='utf8')
 p='modules/core/business/BusinessSession.cs'
 edit(p,'&&!stock.Manufactured){RequestRestock(stock);break;}','&&(!stock.Manufactured'+g('                ||FoodRestock.Find(stock,sim)!=null')+')){RequestRestock(stock);break;}',2)
 p='modules/shared/employees/BusinessManagers.cs'
 edit(p,'if(!stock.Manufactured&&owner!=null&&owner.FamilyFunds>=Market.CostToRestock(stock))affordable=true;','if((!stock.Manufactured&&owner!=null&&owner.FamilyFunds>=Market.CostToRestock(stock))'+g('                ||FoodRestock.AnySupply(stock)')+')affordable=true;')
if __name__=='__main__':main()
