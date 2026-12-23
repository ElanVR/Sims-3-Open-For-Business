"""Replay actual PetPriceDialog/TicketPriceChoice with accepted native layout.

This exercises controller branches against explicit UI/registry doubles. The
existing ticket-price gate owns native skin pixel/hit-mask tests; this does not
claim native rendering, routing or save serialization.
"""
from pathlib import Path
import hashlib,json,re,subprocess,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/tests/pet_price');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'

def run(args,check=True):
 p=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert p.returncode==0,p.stdout+p.stderr
 return p

def main():
 O.mkdir(parents=True,exist_ok=True);controller=B/'ui/pets/PetPriceDialog.cs';rules=B/'modules/ticket_venues/logic/TicketPriceRules.cs';fixture=B/'tests/PetPriceTests0320.cs';boundary=B/'tests/TicketPriceBoundary0314.cs';presentation=B/'modules/core/business/BusinessPresentation.cs'
 if not presentation.exists():presentation=B/'src/BusinessPresentation.cs'
 original=boundary.read_text(encoding='utf8');old='public static class Registry{public static BusinessData Business;public static BusinessData At(object lot){return Business;}}';assert old in original
 adapted=original.replace(old,'public static class Registry{public static BusinessData Business;public static List<StockData> Stocks=new List<StockData>();public static BusinessData At(object lot){return Business;}public static StockData StockFor(Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay display){return Stocks.Find(delegate(StockData s){return s.Display==display;});}public static List<StockData> StockAt(BusinessData b){return Stocks;}}')
 actual=O/'PetPriceBoundary.actual.cs';actual.write_text(adapted,encoding='utf8');p=presentation.read_text(encoding='utf8');bands=re.search(r'public static readonly int\[\] PriceBands=[^;]+;',p).group();names='public static string[] PriceNames{get{return new[]{"B0","B1","B2","B3","B4","B5","B6"};}}';body=fixture.read_text(encoding='utf8').replace('/* PRICE_BANDS */','public static class BusinessPresentation{'+bands+names+'}');tests=O/'PetPriceTests.actual.cs';tests.write_text(body,encoding='utf8')
 layout=B/'ui/pricing/ticket/layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml';tree=E.parse(layout);root=tree.getroot().find('object');assert root.find("prop[@name='Area']").get('value')=='0,0,373,332'
 ids={int(o.find("prop[@name='ControlID']").get('value'),0)-0xd0fbf000:o for o in tree.findall('.//object')if o.find("prop[@name='ControlID']")is not None}
 for id in [1,2,3,4,5,6,7,8,9,10,11,12,0xf4]+list(range(0x10,0x17))+list(range(0x20,0x28)):assert id in ids,hex(id)
 args=[actual,tests,rules,controller];exe=O/'PetPriceTests.exe';run([C,'/nologo','/r:System.Xml.dll','/out:'+str(exe)]+args);result=run([exe,layout]);print(result.stdout.strip());code=controller.read_text(encoding='utf8');negative=[]
 for name,old,new in [('stale_result_commit','!dialog.Accepted||!dialog.Current||','!dialog.Accepted||'),('all_pet_species_price_bleed','target.Display.GetType()==machine.GetType()','true'),('custom_draft_live_write','Choice.Edit(Edit.Caption);','Choice.Edit(Edit.Caption);Stock.CustomPrice=Choice.Rate;'),('thumbnail_leak','Thumbnail.Dispose();','')]:
  assert old in code,name;changed=O/(name+'.cs');changed.write_text(code.replace(old,new),encoding='utf8');binary=O/(name+'.exe');run([C,'/nologo','/r:System.Xml.dll','/out:'+str(binary),actual,tests,rules,changed]);r=run([binary,layout],False);assert r.returncode!=0,('ineffective negative',name);negative.append(dict(name=name,rejected=True))
 report=dict(status='PASS',output=result.stdout,negative_controls=negative,accepted_ticket_layout_reused=True,sources={str(x):hashlib.sha256(x.read_bytes()).hexdigest()for x in [controller,rules,fixture,boundary,presentation,layout,Path(__file__)]},native_game_executed=False,limits=__doc__);(O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS pet price controller;four negative controls rejected.')
if __name__=='__main__':main()
