"""Exercise exact production Bind/menu bodies with the native remove-one contract."""
from pathlib import Path
import json,re,subprocess
from prepare_interactions_0295 import B,O,sha
from verify_managers_0290 import method
CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
FILES={
 'EmployeeManagement':'modules/shared/employees/EmployeeManagement.cs',
 'BusinessSocial':'modules/shared/socials/BusinessSocial.cs',
 'ShopFixtures':'modules/retail/logic/displays/ShopFixtures.cs',
 'RestaurantInteractions':'modules/restaurant/logic/RestaurantInteractions.cs',
 'ClothingWardrobe':'modules/clothing/logic/ClothingWardrobe.cs',
 'ClothingBoothSocials':'modules/clothing/objects/fitting_booth/scripts/ClothingBoothSocials.cs',
 'ClothingBoothInteractions':'modules/clothing/objects/fitting_booth/scripts/ClothingTryOn.cs',
 'ClothingRetail':'modules/clothing/logic/ClothingRetail.cs',
 'SalonService':'modules/services/logic/SalonService.cs',
 'Crafting':'modules/services/logic/Crafting.cs',
 'CommercialBusiness':'modules/retail/logic/CommercialBusiness.cs',
}
def singleton(name):return 'public class '+name+' {public class Definition:InteractionDefinition{}public static InteractionDefinition Singleton=new Definition();}'
def host(sources):
 parts=['using System;using System.Collections.Generic;public enum StaffJob{Sales,Cashier,Restock,Clean,Produce,Cook,Stylist,Manager,Waiter,Host}']
 for name,text in sources.items():
  parts.append('public class '+name+'{')
  if name in ('EmployeeManagement','RestaurantInteractions','BusinessSocial'):
   enum=method(text,'public enum '+('Mode'if name=='BusinessSocial'else'Command'));parts.append(enum)
  if name in ('EmployeeManagement','BusinessSocial'):
   parts.append(re.search(r'private static readonly string\[\] Names=.*?;',text).group())
   if name=='EmployeeManagement':fields='public Command Action;public StaffJob Job;public Definition(){}public Definition(Command c,StaffJob j){Action=c;Job=j;}'
   else:fields='public Mode Action;public Definition(Mode m){Action=m;}'
   parts.append('public class Definition:InteractionDefinition{'+fields+method(text,'public override string[] GetPath(')+method(text,'protected override string GetInteractionName(')+'}')
  elif name=='RestaurantInteractions':parts.append('public class Definition:InteractionDefinition{public Definition(){}public Definition(Command c){Key=c.ToString();}}')
  elif name=='ClothingWardrobe':parts.append('public class Definition:InteractionDefinition{public Definition(){}public Definition(bool b){Key=b.ToString();}}')
  if name!='BusinessSocial':parts.append(method(text,'public static void Bind('))
  if name=='Crafting':parts.append(method(text,'public static bool IsStation('))
  if name=='CommercialBusiness':parts.append('private static readonly List<ulong> Bound=new List<ulong>();public static void NewWorldForTest(){Bound.Clear();}')
  parts.append('}')
 parts.extend(singleton(n)for n in ['Browse','ClothingBrowse','ClothingBuy','ClothingTryOn','ClothingRestock','ClothingSuggest'])
 return '\n'.join(parts)
def main():
 out=O/'interaction_tests';out.mkdir(parents=True,exist_ok=True)
 sources={n:(B/p).read_text(encoding='utf8')for n,p in FILES.items()}
 inputs=[B/p for p in FILES.values()]+[B/'tests/InteractionRegistrationBoundary0295.cs',B/'tests/InteractionRegistrationTests0295.cs',B/'research/object_clone/GameObject.cs']
 native=method(inputs[-1].read_text(encoding='utf8'),'public void RemoveInteractionByType(Type interactionDefinitionType)')
 assert 'break;'in native and 'RemoveInteraction(interactionObjectPair);'in native
 def run(label,source):
  target=out/(label+'.cs');target.write_text(host(source),encoding='utf8');exe=out/(label+'.exe')
  c=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(target),str(inputs[-3]),str(inputs[-2])],capture_output=True,text=True)
  assert c.returncode==0,c.stdout+c.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True,encoding='utf-8-sig')
 r=run('production',sources);assert r.returncode==0,r.stdout+r.stderr
 menus=[]
 for line in r.stdout.splitlines():
  if line.startswith('MENU\t'):
   _,kind,command,path=line.split('\t');menus.append(dict(kind=kind,command=command,path=path.lstrip('/')))
 assert len({(row['kind'],row['path'])for row in menus})==len(menus),'Commands share an identical visible menu path/name'
 tables=json.loads((O/'research/original_menu_tables.json').read_text(encoding='utf8'))
 originals={s for row in tables['tables']for s in row['strings'].get('6',[])if s}
 # Explicitly distinguish adapted actions whose underlying selectors differ from TS2.
 adapted={('EmployeeManagement','Assign/Produce'),('EmployeeManagement','Resume'),('EmployeeManagement','StopMindStore'),('BusinessSocial','Discount'),('BusinessSocial','Numbers'),('BusinessSocial','Teach'),('BusinessSocial','Show')}
 matched=[]
 for row in menus:
  if (row['kind'],row['command'])in adapted:continue
  assert row['path']in originals,'Not in original Spanish menu tables: '+str(row)
  matches=[dict(ep=t['ep'],tgi=t['tgi'],index=t['strings']['6'].index(row['path']),sha256=t['sha256'])for t in tables['tables']if row['path']in t['strings'].get('6',[])]
  matched.append(dict(row,primary_sources=matches))
 negatives=[]
 for name in ('EmployeeManagement','ShopFixtures','RestaurantInteractions','ClothingWardrobe','ClothingBoothSocials','CommercialBusiness'):
  old=(O/'baseline/sources'/('src/'+Path(FILES[name]).name)).read_text(encoding='utf8')
  current=dict(sources);current[name]=sources[name].replace(method(sources[name],'public static void Bind('),method(old,'public static void Bind('))
  bad=run('baseline_'+name,current);assert bad.returncode!=0,'old binding unexpectedly passed: '+name
  negatives.append(dict(name=name+'_0294_registration',rejected=True,output=bad.stdout+bad.stderr))
 report=dict(status='PASS',version='0.29.5',inputs={str(p):sha(p)for p in inputs},negative_controls=negatives,output=r.stdout,original_menu_matches=matched,adapted_actions=[dict(kind=k,command=c)for k,c in sorted(adapted)],original_evidence=dict(path=str(O/'research/original_menu_tables.json'),sha256=sha(O/'research/original_menu_tables.json')),native_game_executed=False,scope='Exact production registration and menu bodies; native remove-one boundary. Does not execute routing, modal selection, animation or native pie rendering.')
 (O/'interactions_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(r.stdout.splitlines()[-1]);print(len(matched),'menu paths matched original Spanish tables;',len(negatives),'old registrations rejected.')
if __name__=='__main__':main()
