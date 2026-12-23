using System;
#if GAME
using Sims3.SimIFace;
#endif
namespace Elanvr.OpenForBusiness
{
#if GAME
    [Persistable]
#endif
    public sealed class Receipt
    {
        public bool Completed;
#if GAME
        [Persistable(false)]
#endif
        public bool InFlight;
    }
    public interface ITrade
    {
        int Price {get;}
        bool Validate();
        bool MoveItem();
        void UndoItemMove();
        void ChangeBuyerFunds(int amount);
        void ChangeSellerFunds(int amount);
    }
    // Both real game transactions and offline financial tests use this code.
    // The adapter must not yield, show dialogs or queue routes inside these calls.
    public static class Transaction
    {
        public static bool Execute(Receipt receipt,ITrade trade)
        {
            if(receipt==null||trade==null||receipt.Completed||receipt.InFlight)return false;
            receipt.InFlight=true;bool attemptedMove=false,debit=false,credit=false;
            try{
                int price=trade.Price;if(price<=0||!trade.Validate())return false;
                attemptedMove=true;
                if(!trade.MoveItem()){trade.UndoItemMove();attemptedMove=false;return false;}
                trade.ChangeBuyerFunds(-price);debit=true;
                trade.ChangeSellerFunds(price);credit=true;
                receipt.Completed=true;return true;
            }catch{
                // Compensations are independent: an object placement failure must
                // not stop the funds being refunded, or vice versa.
                int price=trade.Price;
                try{if(credit)trade.ChangeSellerFunds(-price);}finally{
                    try{if(debit)trade.ChangeBuyerFunds(price);}finally{if(attemptedMove)trade.UndoItemMove();}
                }
                throw;
            }finally{receipt.InFlight=false;}
        }
    }
}
