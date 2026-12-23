using System;
using Elanvr.OpenForBusiness;
class TransactionTests
{
    class Fake:ITrade{
        public int Buyer=1000,Seller=100,Stage;
        public bool ItemAtBuyer,FullInventory,Invalid,Reenter,Reentered,PartialFail,PartialThrow;
        public Receipt Receipt;
        public int Price{get{return 75;}}
        public bool Validate(){return !Invalid&&Buyer>=Price;}
        public bool MoveItem(){if(FullInventory)return false;ItemAtBuyer=true;if(PartialThrow)throw new Exception("failure after first basket item");return !PartialFail;}
        public void UndoItemMove(){ItemAtBuyer=false;}
        public void ChangeBuyerFunds(int amount){if(amount<0&&Stage==1)throw new Exception("buyer payment failure");Buyer+=amount;}
        public void ChangeSellerFunds(int amount){if(amount>0&&Stage==2)throw new Exception("seller payment failure");Seller+=amount;if(amount>0&&Reenter){Reentered=Transaction.Execute(Receipt,this);}}
    }
    static int count;
    static void Check(bool result,string message){if(!result)throw new Exception("FAIL: "+message);count++;}
    static void Main(){
        for(int stage=0;stage<3;stage++){
            Receipt receipt=new Receipt();Fake f=new Fake();f.Stage=stage;bool result=false;try{result=Transaction.Execute(receipt,f);}catch(Exception){Check(stage>0,"expected injected failure");}
            Check(result==(stage==0),"transaction outcome");Check(receipt.Completed==(stage==0),"receipt matches commit");Check(!receipt.InFlight,"lease always released");Check(f.Buyer+f.Seller==1100,"money conservation");Check(f.ItemAtBuyer==(stage==0),"item transferred or restored");
            if(stage>0){Check(f.Buyer==1000&&f.Seller==100,"rollback original balances");f.Stage=0;Check(Transaction.Execute(receipt,f),"retry after rolled back failure");}
            int balance=f.Buyer;Check(!Transaction.Execute(receipt,f)&&f.Buyer==balance,"duplicate completion cannot bill twice");
        }
        Fake full=new Fake();full.FullInventory=true;Receipt blocked=new Receipt();Check(!Transaction.Execute(blocked,full)&&full.Buyer==1000&&full.Seller==100&&!full.ItemAtBuyer&&!blocked.Completed,"inventory failure has no economic effects");
        Fake partial=new Fake();partial.PartialFail=true;Receipt basket=new Receipt();Check(!Transaction.Execute(basket,partial)&&!partial.ItemAtBuyer&&partial.Buyer==1000&&!basket.InFlight&&!basket.Completed,"partial basket failure restores earlier items before any payment");
        Fake throwing=new Fake();throwing.PartialThrow=true;Receipt interrupted=new Receipt();bool failed=false;try{Transaction.Execute(interrupted,throwing);}catch(Exception){failed=true;}Check(failed&&!throwing.ItemAtBuyer&&throwing.Buyer==1000&&!interrupted.InFlight&&!interrupted.Completed,"throw during basket movement restores earlier items");
        Fake poor=new Fake();poor.Buyer=10;Check(!Transaction.Execute(new Receipt(),poor)&&!poor.ItemAtBuyer&&poor.Buyer==10,"insufficient funds before transfer");
        Fake stale=new Fake();stale.Invalid=true;Check(!Transaction.Execute(new Receipt(),stale)&&!stale.ItemAtBuyer,"closed/stale context prevents transfer");
        Fake reentrant=new Fake();reentrant.Reenter=true;reentrant.Receipt=new Receipt();Check(Transaction.Execute(reentrant.Receipt,reentrant)&&!reentrant.Reentered&&reentrant.Buyer==925&&reentrant.Seller==175,"nested payment callback cannot charge twice");
        Receipt restored=new Receipt();restored.Completed=true;Check(!Transaction.Execute(restored,new Fake()),"saved committed receipt rejects repeat");
        Console.WriteLine(count+" transaction assertions passed");
    }
}
