from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 s=(B/'tests/PetCheckoutTests0320.cs').read_text(encoding='utf8')
 s=s.replace('public bool IsOnHandTool,Stocked=true,NotForSale;','public bool IsOnHandTool,Stocked=true,NotForSale;public int SaleStateVersion=1;')
 if 'SaleStateVersion'not in s:
  s=s.replace('public bool IsOnHandTool,NotForSale,Stocked=true;','public bool IsOnHandTool,NotForSale,Stocked=true;public int SaleStateVersion=1;')
 assert 'SaleStateVersion'in s
 old='Reset();Registry.Data.Stock.Clear();Display.AnimalDisplayOwner=30;PetShop.Bind(Display);Stock=Registry.StockFor(Display);Check(Stock.Value==200&&Stock.Price==230,"initial owned case uses original200 plus15percent quote");'
 assert old in s;s=s.replace(old,'''Reset();Display.SaleStateVersion=0;PetOwnershipData automatic=Display.Animal;PetShop.Bind(Display);Check(Registry.StockFor(Display)==null&&Display.NotForSale&&!Display.Stocked&&Display.Animal==null&&!automatic.Held,"legacy automatically populated owned case is emptied exactly once");PetShop.Bind(Display);Check(Registry.StockFor(Display)==null&&Display.Animal==null,"unmarked owned case stays empty across refresh");Stock=PetShop.Mark(Business,Display);Check(Stock.Value==200&&Stock.Price==230&&Display.Ready&&!Display.NotForSale,"explicit sale marking prepares original230 pet stock");PetShop.Bind(Display);Check(Registry.StockFor(Display)==Stock&&Display.Ready,"explicit marked state survives subsequent bind");''')
 s=s.replace('Business.PublicCommunity=true;PetShop.Bind(Display);Stock=','Business.PublicCommunity=true;Display.SaleStateVersion=0;Display.Stocked=false;Display.Animal=null;PetShop.Bind(Display);Stock=')
 s=s.replace('PetShopInteraction.Binds==2&&PetShopInteraction.SawStock','PetShopInteraction.Binds==1&&PetShopInteraction.SawStock')
 s=s.replace('Display.Animal==held&&Display.Ready,"unmark preserves cabinet and display animal even when sign is cabinet"','Display.Animal==null&&!Display.Stocked&&!held.Held,"unmark preserves cabinet and removes technical animal even when sign is cabinet"')
 s=s.replace('Display.Animal==held,"explicit remark uses specialized pet stock without cloning animal or cabinet"','Display.Animal!=null&&Display.Animal!=held&&Display.Ready,"explicit remark prepares a new technical pet without cloning cabinet"')
 (B/'tests/PetCheckoutTests0321.cs').write_text(s,encoding='utf8')
 code=(B/'tools/verify_pet_checkout_0320.py').read_text(encoding='utf8')
 code=code.replace('pet_shops_0_32_0/tests/checkout','pet_fixes_0_32_1/tests/checkout').replace('tests/PetCheckoutTests0320.cs','tests/PetCheckoutTests0321.cs')
 code=code.replace("('capacity_reservations_ignored',","('owned_auto_policy_reintroduced','if(business!=null&&business.PublicCommunity){','if(business!=null){'),('capacity_reservations_ignored',")
 (B/'tools/verify_pet_policy_0321.py').write_text(code,encoding='utf8')
 print('Financial, stock migration and explicit-sale policy regressions prepared.')
if __name__=='__main__':main()
