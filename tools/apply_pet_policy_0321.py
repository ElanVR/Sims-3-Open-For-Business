"""Scoped, in-place source updates; preserve canonical/compatibility hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(rel,old,new):
 p=B/rel;s=p.read_text(encoding='utf8');assert old in s,(rel,old[:90]);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 edit('modules/pets/objects/PetShopDisplay.cs','public bool Stocked=true;\n  public bool NotForSale;','public bool Stocked;\n  public bool NotForSale=true;\n  public int SaleStateVersion;')
 edit('modules/pets/logic/PetShop.cs','if(display==null||display.HasBeenDestroyed)return;PetShopInteraction.Bind(display);','if(display==null||display.HasBeenDestroyed)return;')
 edit('modules/pets/logic/PetShop.cs','display.Animal=null;display.AnimalDisplayOwner=display.ObjectId.Value;display.ReservedBy=0;','display.Animal=null;display.AnimalDisplayOwner=display.ObjectId.Value;display.ReservedBy=0;display.SaleStateVersion=0;')
 edit('modules/pets/logic/PetShop.cs','if(!Installed||!display.InWorld||display.IsOnHandTool)return;','if(!Installed||!display.InWorld||display.IsOnHandTool){PetShopInteraction.Bind(display);return;}')
 edit('modules/pets/logic/PetShop.cs','   StockData prior=Registry.StockFor(display);',
 '''   // 0.32.0 populated every owned case implicitly. Migrate that state once;
    // a subsequent explicit Mark is persisted and never cleared on load.
   if(display.SaleStateVersion==0){display.SaleStateVersion=1;if(business!=null&&business.PublicCommunity){display.NotForSale=false;display.Stocked=true;}else{StockData automatic=Registry.StockFor(display);if(automatic!=null)Unmark(automatic);display.NotForSale=true;display.Stocked=false;PetOwnership.Discard(display.Animal);display.Animal=null;}Bootstrap.Trace("PET_SALE_POLICY; object="+display.ObjectId+"; automatic="+(business!=null&&business.PublicCommunity));}
   StockData prior=Registry.StockFor(display);''')
 edit('modules/pets/logic/PetShop.cs','display.NotForSale=false;Bind(display);return Registry.StockFor(display);','display.SaleStateVersion=1;display.AnimalDisplayOwner=display.ObjectId.Value;display.NotForSale=false;display.Stocked=true;Bind(display);return Registry.StockFor(display);')
 edit('modules/pets/logic/PetShop.cs','display.NotForSale=true;Bootstrap.Bind(display);','display.NotForSale=true;display.Stocked=false;PetOwnership.Discard(display.Animal);display.Animal=null;Bootstrap.Bind(display);')
 edit('modules/pets/logic/PetShop.cs','display.IsOnHandTool||!display.Stocked)return;','display.IsOnHandTool||display.NotForSale||Registry.StockFor(display)==null||!display.Stocked)return;')
 edit('modules/pets/logic/PetShop.cs','if(business.PublicCommunity&&!display.Stocked)display.Stocked=true;','if(business.PublicCommunity&&!display.NotForSale&&!display.Stocked)display.Stocked=true;')
 edit('modules/core/business/Market.cs','if(PetShop.Fixture(obj))return false;','if(obj is PetShopDisplay)return !obj.HasBeenDestroyed;\n            if(PetShop.Fixture(obj))return false;')
 p=B/'modules/pets/logic/PetShopInteraction.cs';s=p.read_text(encoding='utf8')
 old='if(display.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(display.Interactions))if(pair.InteractionDefinition is Definition)display.RemoveInteractionByType(new Definition());'
 assert old in s;s=s.replace(old,'RemoveAll(display,new Definition());')
 s=s.replace('display.RemoveInteractionByType(new RestockItem.Definition(stock));display.AddInteraction(new RestockItem.Definition(stock));','RemoveAll(display,new RestockItem.Definition(stock));display.AddInteraction(new RestockItem.Definition(stock));')
 s=s.replace('PetDisplayManagement.Bind(display);StockData stock=Registry.StockFor(display);if(stock!=null){','PetDisplayManagement.Bind(display);RemoveAll(display,new RestockItem.Definition());StockData stock=Registry.StockFor(display);if(stock!=null){')
 # Native RemoveInteractionByType removes exactly one match, not all matches.
 anchor='  protected override bool Run()';at=s.index(anchor)
 s=s[:at]+'''  public static void RemoveAll(GameObject display,InteractionDefinition definition)
  {if(display.Interactions==null)return;foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(display.Interactions))if(pair!=null&&pair.InteractionDefinition!=null&&pair.InteractionDefinition.GetType()==definition.GetType())display.RemoveInteractionByType(definition);}
 '''+s[at:]
 s=s.replace('display.RemoveInteractionByType(new Definition());foreach(Command action in new[]{Command.Price,Command.PriceType,Command.ShowObject})','PetShopInteraction.RemoveAll(display,new Definition());foreach(Command action in new[]{Command.Price,Command.PriceType,Command.ShowObject})')
 p.write_text(s,encoding='utf8')
 print('Private display opt-in, public auto policy and duplicate cleanup applied.')
if __name__=='__main__':main()
