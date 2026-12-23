"""Apply scoped source changes in place, preserving canonical hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(name,old,new):
 p=B/'src'/name;s=p.read_text(encoding='utf8');assert old in s,(name,old[:90]);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 p=B/'src/Interactions.cs';s=p.read_text(encoding='utf8');a=s.index('    public sealed class StockControl:');z=s.index('    public sealed class Browse:',a)
 replacement='''    public sealed class StockControl:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]
        public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,StockControl>
        {
            public bool Price;public Definition(){}public Definition(bool price){Price=price;}
            public override string[] GetPath(bool female){return new string[0];}
            protected override string GetInteractionName(Sim actor,GameObject obj,InteractionObjectPair pair){return OFBLocalization.Text(Price?"Cambiar precio":Registry.StockFor(obj)==null?"Poner a la venta":"Retirar de la venta");}
            protected override bool Test(Sim actor,GameObject obj,bool autonomous,ref GreyedOutTooltipCallback tooltip)
            {BusinessData b;StockData stock;return !autonomous&&Context(actor,obj,out b,out stock)&&(Price?stock!=null:stock==null?Market.CanMark(obj):!InBasket(stock));}
        }
        public static readonly InteractionDefinition Singleton=new Definition(),PriceSingleton=new Definition(true);
        public static bool Context(Sim actor,GameObject obj,out BusinessData business,out StockData stock)
        {business=obj==null?null:Registry.At(obj.LotCurrent);stock=Registry.StockFor(obj);return Bootstrap.Ready&&actor!=null&&obj!=null&&!obj.HasBeenDestroyed&&obj.InWorld&&actor.LotCurrent==obj.LotCurrent&&Registry.Owns(actor,business)&&(stock==null||!stock.Removed&&Registry.ForStock(stock)==business);}
        public static bool InBasket(StockData stock)
        {if(stock==null)return false;foreach(BusinessSession session in Market.Sessions)foreach(VisitData visit in session.Customers)if(!visit.Completed&&visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item.Stock==stock)return true;if(Registry.Data.PendingReturns!=null)foreach(BasketItem item in Registry.Data.PendingReturns)if(item.Stock==stock)return true;return false;}
        public static void Bind(GameObject obj)
        {if(obj==null)return;obj.RemoveInteractionByType(Singleton);if(Registry.At(obj.LotCurrent)==null)return;if(Market.CanMark(obj)||Registry.StockFor(obj)!=null||obj is RestockSign||obj is PetShopDisplay){obj.AddInteraction(Singleton);obj.AddInteraction(PriceSingleton);}}
        protected override bool Run()
        {
            try{Definition definition=InteractionDefinition as Definition;BusinessData b;StockData stock;if(definition==null||!Context(Actor,Target,out b,out stock))return false;
                if(definition.Price)return stock!=null&&PetPriceDialog.ShowStock(Actor,b,Target);
                if(stock!=null){if(InBasket(stock))return false;Market.RemoveStock(stock);Bootstrap.Trace("STOCK_UNMARK; lot="+b.LotId+"; object="+Target.ObjectId);return true;}
                if(!Market.CanMark(Target)||Market.Mark(b,Target)==null)return false;Bootstrap.Trace("STOCK_MARK; lot="+b.LotId+"; object="+Target.ObjectId);return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("StockControl",ex);return false;}
        }
    }
'''
 p.write_text(s[:a]+replacement+s[z:],encoding='utf8')
 edit('Bootstrap.cs','if(obj is Sim) { RemoveDefinitions(obj,BusinessSocial.Singleton);','if(obj is Sim) { RemoveDefinitions(obj,EmployeeHire.Singleton);obj.AddInteraction(EmployeeHire.Singleton);RemoveDefinitions(obj,BusinessSocial.Singleton);')
 edit('Bootstrap.cs','RestaurantInteractions.Bind(obj);if(obj is SalonChair)SalonService.Bind((SalonChair)obj);if(b==null)','RestaurantInteractions.Bind(obj);if(obj is SalonChair)SalonService.Bind((SalonChair)obj);StockControl.Bind(obj);if(b==null)')
 edit('Bootstrap.cs','            if(Market.CanMark(obj)||obj is RestockSign||obj is PetShopDisplay) { RemoveDefinitions(obj,StockControl.Singleton);obj.AddInteraction(StockControl.Singleton); }\n','')
 edit('Bootstrap.cs','0.33.6','0.33.7')
 p=B/'src/BusinessUI.cs';s=p.read_text(encoding='utf8');a=s.index('        public static void Stock(');z=s.index('        private static void Mark(',a);p.write_text(s[:a]+'''        public static void Stock(Sim actor,StockData stock)
        {BusinessData business=Registry.ForStock(stock);if(stock!=null&&!stock.Removed&&Valid(actor,business))PetPriceDialog.ShowStock(actor,business,stock.ClickTarget);}
'''+s[z:],encoding='utf8')
 edit('PetPriceDialog.cs','private readonly PetShopDisplay Machine;','private readonly GameObject Machine;')
 edit('PetPriceDialog.cs','private readonly bool AllType;','private readonly bool AllType,PetsOnly;')
 edit('PetPriceDialog.cs','PetShopDisplay machine,StockData stock,bool allType','GameObject machine,StockData stock,bool allType,bool petsOnly')
 edit('PetPriceDialog.cs','AllType=allType;Generation=','AllType=allType;PetsOnly=petsOnly;Generation=')
 edit('PetPriceDialog.cs','&&!Stock.Removed&&Stock.Pets;','&&!Stock.Removed&&(!PetsOnly||Stock.Pets);')
 edit('PetPriceDialog.cs','  {\n   StockData stock=Registry.StockFor(machine);','  {return ShowCore(actor,business,machine,allType,true);}\n  public static bool ShowStock(Sim actor,BusinessData business,GameObject machine){return ShowCore(actor,business,machine,false,false);}\n  private static bool ShowCore(Sim actor,BusinessData business,GameObject machine,bool allType,bool petsOnly)\n  {\n   StockData stock=Registry.StockFor(machine);')
 edit('PetPriceDialog.cs','||stock.Removed||!stock.Pets)return false;','||stock.Removed||petsOnly&&!stock.Pets)return false;')
 edit('PetPriceDialog.cs','new PetPriceDialog(actor,business,machine,stock,allType)','new PetPriceDialog(actor,business,machine,stock,allType,petsOnly)')
 edit('PetPriceDialog.cs','if(target.Pets&&!target.Removed&&(target==stock||dialog.AllType&&target.Display!=null&&target.Display.GetType()==machine.GetType()))','if(!target.Removed&&(target==stock||dialog.AllType&&target.Pets&&target.Display!=null&&target.Display.GetType()==machine.GetType()))')
 edit('PetPriceDialog.cs','Bootstrap.Trace("PET_PRICE_CHANGED; lot="','Bootstrap.Trace((petsOnly?"PET_PRICE_CHANGED; lot=":"STOCK_PRICE_CHANGED; lot=")')
 p=B/'src/EmployeeMarkers.cs';s=p.read_text(encoding='utf8');a=s.index('     // Slots.AttachToBone');z=s.index('     if(!Slots.IsSuccess(result))',a)
 s=s[:a]+'''     // Same human containment slot and offset as native PlumbBob.ParentTo.
     // Never occupy it or force a Sim into the bind pose.
     ISlots slots=AppDomain.CurrentDomain.GetData("Slots")as ISlots;Vector3 offset=new Vector3(.097f,1.58f,-.113f),axis=Vector3.UnitY;
     if(slots==null){Destroy(marker);continue;}TransformParentingReturnCode result=slots.AttachToSlot(marker.ObjectId,sim.ObjectId,(uint)Sim.ContainmentSlots.RightCarry,false,false,ref offset,ref axis,0f);
'''+s[z:];s=s.replace('Animation.CreateTransformController(ObjectId);','Animation.CreateTransformController(ObjectId);Animation.DisableForceDiscontinuousOnParenting(ObjectId);');p.write_text(s,encoding='utf8')
 print('Updated direct stock menus, shared price modal, native human plumbob anchor, and hiring binding in place.')
if __name__=='__main__':main()
