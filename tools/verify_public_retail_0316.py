from pathlib import Path
import hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16');T=O/'tests/public_retail';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def method(s,label):
 a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def main():
 T.mkdir(exist_ok=True,parents=True);market=(B/'src/Market.cs').read_text(encoding='utf8');community=(B/'src/ClothingCommunity.cs').read_text(encoding='utf8');registry=(B/'src/Registry.cs').read_text(encoding='utf8')
 parts=[method(market,label)for label in ['public static StockData Mark(','public static bool EnsurePublicTemplate(','public static bool RestockPublic(','private static GameObject CloneTemplateForRestock(','private static bool Place(']]
 for label in ['public static bool Unowned(','public static BusinessData EnsureRetail(','private static BusinessData EnsureBusiness(Lot lot,bool clothing,bool salon,bool retail)']:parts.append(None)
 wrappers='using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.RealEstate;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class Market{'+''.join(p for p in parts if p)+'public static void CommitPaid(BusinessData b,List<BasketItem> items){'+method(market,'foreach(BasketItem item in items){item.Paid=true;')+'}}public static class ClothingCommunity{'+''.join(method(community,label)for label in ['public static bool Unowned(','public static BusinessData EnsureRetail(','private static BusinessData EnsureBusiness(Lot lot,bool clothing,bool salon,bool retail)'])+'}'+method(registry,'public sealed class StockData')+'}'
 generated=T/'PublicRetailProduction.cs';generated.write_text(wrappers,encoding='utf8');files=[B/'src/PublicRetail.cs',generated,B/'tests/PublicRetailTests0316.cs']
 def run(name,override=None):
  paths=[]
  for p in files:
   if override and p in override:q=T/(name+'_'+p.name);q.write_text(override[p],encoding='utf8');paths.append(q)
   else:paths.append(p)
  exe=T/(name+'.exe');r=subprocess.run([CSC,'/nologo','/r:System.Xml.dll','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 good=run('production');print(good.stdout+good.stderr);assert good.returncode==0
 original=(B/'src/PublicRetail.cs').read_text(encoding='utf8');variants={
  'no_automatic_mark':original.replace('stock=Market.Mark(business,item);','stock=null;'),
  'unpaid_escrow_ignored':original.replace('if(!stock.SoldOut||Pending(stock))continue;','if(!stock.SoldOut)continue;'),
  'no_hour_delay':original.replace('Bootstrap.Now+60','Bootstrap.Now'),
  'private_lot_replenished':original.replace('&&ClothingCommunity.Unowned(Registry.Lot(business))',''),
 }
 negatives=[]
 for name,s in variants.items():
  changes={files[0]:s}
  if name=='unpaid_escrow_ignored':changes[generated]=wrappers.replace('||PublicRetail.Pending(stock)','')
  q=run(name,changes);assert q.returncode!=0,'Negative accepted '+name;negatives.append(dict(name=name,rejected=True,output=q.stdout+q.stderr))
 report=dict(status='PASS',output=good.stdout,negative_controls=negatives,native_game_executed=False,scope='Entire PublicRetail plus exact production Mark, template/placement/restock methods, paid-item commit loop, community ownership/discovery methods and StockData; native cloning, world, funds, placement and serializer boundaries doubled. XmlSerializer proves field roundtrip, not TS3 native persistence.',inputs={str(p):sha(p)for p in files+[B/'src/Market.cs',B/'src/ClothingCommunity.cs',B/'src/Registry.cs',B/'src/BusinessModel.cs',B/'src/Bootstrap.cs',Path(__file__)]})
 (O/'public_retail_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Public retail gate PASS; four negative controls rejected')
if __name__=='__main__':main()
