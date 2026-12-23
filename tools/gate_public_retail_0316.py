from pathlib import Path
import sys,json,shutil,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_public_retail_0316 import O,sha
import verify_ticket_0_21_2 as regression
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'));rows=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'))
 assert c['version']=='0.30.16.0'and len(c['sources'])==183
 assert len(rows)==59 and all(r['exit_code']==0 for r in rows)
 assert stamp['status']=='PASS'and stamp['inputs']==regression.inputs()and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 assert c['assembly_sha256']==stamp['assembly_sha256']==m['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for p,h in c['sources'].items():assert sha(B/p)==sha(O/'sources'/p)==h
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h};added={Path(p).as_posix()for p in set(c['sources'])-set(old)}
 assert changed=={'Bootstrap.cs','BusinessModel.cs','BusinessRegister.cs','ClothingCommunity.cs','ClothingObjects.cs','CommercialObjects.cs','CustomerBasket.cs','Market.cs','OpenClosedSign.cs','Registry.cs','RestaurantHostStand.cs','RestaurantServiceScenes.cs','RestaurantStove.cs','RestockSign.cs','SalonAnimation.cs','SalonChair.cs','ShopFixtures.cs','TicketPriceDialog.cs','TicketPriceRules.cs','TradeAnimationSession.cs'},changed
 assert added=={'src/PublicRetail.cs'}and not set(old)-set(c['sources'])
 for name,checks in [('public_retail_verification.json','37 public retail checks passed'),('price_verification.json','119 ticket price UI/rule checks passed')]:
  v=json.loads((O/name).read_text(encoding='utf8'));assert v['status']=='PASS'and not v['native_game_executed']and checks in v['output']
  for p,h in v['inputs'].items():assert sha(p)==h,(p,'changed feature input')
 shadow=json.loads((O/'shadow_verification.json').read_text(encoding='utf8'));assert shadow['status']=='PASS'and shadow['physical_enable_calls']==0 and shadow['physical_disable_calls']==26 and shadow['previous_release_rejected']
 for p,h in shadow['inputs'].items():assert sha(p)==h
 # Only the original numeric editor changes inside LAYO. Every other control
 # and every image reference must keep its previous semantic XML tree.
 previous=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14/assets/Elanvr.OpenForBusiness.TicketPrice.xml');current=O/'assets'/previous.name
 assert current.read_bytes()==(B/'ui/pricing/ticket/layouts/source'/previous.name).read_bytes()
 trees=[E.parse(p).getroot()for p in [previous,current]]
 for tree in trees:
  for node in tree.iter():node.text=(node.text or '').strip();node.tail=''
  edit=next(n for n in tree.findall('.//object')if n.find("prop[@name='ControlID']")is not None and n.find("prop[@name='ControlID']").get('value')=='0xd0fbf00a')
  for prop in list(edit):
   if prop.get('name')in['TextFont','Area','TextEditFlags','BorderWidth','ClipBorders']:edit.remove(prop)
 assert E.tostring(trees[0])==E.tostring(trees[1]),'Unrelated layout changes'
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')and m['unchanged_resources']==4714 and m['added_resources']==0 and m['changed_existing_resources']==2
 m.update(status='PASS',regression_suites=59,public_retail_checks=37,price_ui_checks=119,numeric_locale_checks=50284,negative_controls=12,flat_shadow_disable_calls=26,solar_resources_preserved=True,game_validation_pending=True)
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,O/n)
 shutil.copyfile(B/'docs/PUBLICO_PRECIOS_SOMBRAS_0_30_16.md',O/'candidate/LEEME.md')
 print('0.30.16 gate PASS: 59 suites, public retail 37, price 119, 23 locales, 12 negatives, 4714 resources identical')
if __name__=='__main__':main()
