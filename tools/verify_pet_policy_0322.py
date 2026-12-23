"""Run actual pet checkout/stock methods with explicit native boundary doubles."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_resume_0_32_2/tests/checkout');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def block(text,marker):
 start=text.index(marker);opening=text.index('{',start);depth=1;i=opening+1
 while depth:
  if text[i]=='{':depth+=1
  elif text[i]=='}':depth-=1
  i+=1
 return text[start:i]
def run(args,check=True):
 p=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert p.returncode==0,p.stdout+p.stderr
 return p
def main():
 O.mkdir(parents=True,exist_ok=True);shop=B/'modules/pets/logic/PetShop.cs';interaction=B/'modules/pets/logic/PetShopInteraction.cs';rules=B/'modules/pets/logic/PetShopModel.cs';checkout=B/'modules/pets/logic/PetShopCheckout.cs';transaction=B/'modules/retail/logic/Transaction.cs';fixture=B/'tests/PetCheckoutTests0321.cs';business=B/'modules/core/business/BusinessModel.cs';market=B/'modules/core/business/Market.cs'
 s=shop.read_text(encoding='utf8');methods='\n'.join(block(s,'  public static '+signature)for signature in ['void Bind(','StockData Mark(','void Unmark(','void Sync(','bool Restock(','bool CanNpcBuy(','int Pending(','bool TakeNpc(','bool Return(','void CommitNpc('])+'\n'+block(s,'  private static void Refund(')
 body=fixture.read_text(encoding='utf8').replace('/* PET RETURNS BRANCH */',block(market.read_text(encoding='utf8'),'if(unit.Object is PetSaleToken)')).replace('/* METHODS */',methods).replace('/* DIRECT */',block(interaction.read_text(encoding='utf8'),' public sealed class PetDirectTrade:')).replace('/* PRICE */',block(business.read_text(encoding='utf8'),'        public static int Price(')).replace('/* RESTOCKCOST */',block(business.read_text(encoding='utf8'),'        public static int RestockCost('))
 actual=O/'PetCheckout.actual.cs';actual.write_text(body,encoding='utf8');exe=O/'PetCheckout.exe';inputs=[actual,rules,checkout,transaction];run([C,'/nologo','/out:'+str(exe)]+inputs);result=run([exe]);print(result.stdout.strip())
 controls=[]
 for name,old,new in [('receipt_wrong_resource_group','ProductVersion.BaseGame','ProductVersion.EP5'),('owned_auto_policy_reintroduced','if(business!=null&&business.PublicCommunity){','if(business!=null){'),('capacity_reservations_ignored','Pending(buyer.Household)-1','0'),('direct_property_not_revalidated','&&Market.OwnsBusinessProperty(Business)',''),('restock_debit_removed','owner.ModifyFamilyFunds(-cost);',''),('direct_capacity_reservations_ignored','&&PetOwnership.CanAccept(Buyer.Household,Purchase.Species,PetShop.Pending(Buyer.Household))',''),('refund_buyer_progress_ignored','if(!p.BuyerRefunded)','if(true)'),('return_progress_ignored','if(!token.ReturnRestored&&!token.ReturnCredited){','if(true){'),('stale_paid_return_not_dropped','if(unit.Paid||unit.Returned||token.Paid)','if(false)')]:
  if name=='capacity_reservations_ignored':
   original=checkout.read_text(encoding='utf8');assert old in original;changed=O/(name+'.cs');changed.write_text(original.replace(old,new),encoding='utf8');args=[actual,rules,changed,transaction]
  else:
   if name=='receipt_wrong_resource_group':old='CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.BaseGame)';new='CreateObjectOutOfWorld("ElanvrOFBPetSaleToken",ProductVersion.EP5)'
   assert old in body;changed=O/(name+'.cs');changed.write_text(body.replace(old,new),encoding='utf8');args=[changed,rules,checkout,transaction]
  binary=O/(name+'.exe');run([C,'/nologo','/out:'+str(binary)]+args);negative=run([binary],False);assert negative.returncode!=0,name;controls.append(dict(name=name,rejected=True))
 report=dict(status='PASS',output=result.stdout,negative_controls=controls,native_game_tested=False,limits='Actual production financial/stock bodies with explicit household, ownership and object-factory doubles; no native routing/render/serialization exercised.',sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in [shop,interaction,rules,checkout,transaction,fixture,business,market]})
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(str(len(controls))+' negative controls rejected.')
if __name__=='__main__':main()
