"""Native selector controller replay and original-asset/layer contract checks."""
from pathlib import Path
import sys,subprocess,json,hashlib,xml.etree.ElementTree as E,copy
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1');T=O/'tests/ui';C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(args,check=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert r.returncode==0,r.stdout+r.stderr
 return r
def layout_check(tree,root):
 children=tree.find("./object/prop[@name='Children']");ids=[int(n.find("prop[@name='ControlID']").get('value'),0)-root for n in children]
 assert ids[-3:]==[0x701,0x702,0x700],'native LAYO must store foreground before backdrop'
 return ids
def main():
 T.mkdir(parents=True,exist_ok=True);manifest=json.loads((O/'ui/manifest.json').read_text());masks={}
 for r in manifest['resources']:assert sha(O/'ui'/r['file'])==r['sha256']
 breed=E.parse(O/'ui/Elanvr.OpenForBusiness.PetShop.Breed.xml');buy=E.parse(O/'ui/Elanvr.OpenForBusiness.PetShop.Select.xml');a=layout_check(breed,0xd0fcb800);b=layout_check(buy,0xd0fcb000)
 assert len(a)==31 and len(set(a))==31 and breed.find("./object/prop[@name='Area']").get('value')=='0,0,554,570'
 nodes={int(n.find("prop[@name='ControlID']").get('value'),0)-0xd0fcb800:n for n in breed.find("./object/prop[@name='Children']")}
 assert all(nodes[0x100+i].get('cls')=='Button'and nodes[0x120+i].find("prop[@name='FillDrawable']/object").get('cls')=='ImageDrawable'for i in range(9))
 assert nodes[0x60].get('cls')=='Slider'
 # The title/tab/button source records and artwork originate in installed TS2.
 original=json.loads((O/'research/EP4_A99D8A11_00000000FEEDA015.json').read_text())
 def walk(ns):
  for n in ns:yield n;yield from walk(n['children'])
 captions={n['attrs'].get('id'):n['attrs']for n in walk(original)}
 for own,original_id in [(8,'0xecc000aa'),(0x20,'0xecc70000'),(0x21,'0xecc70001'),(0x22,'0xecc70002'),(1,'0x11111111'),(2,'0x22222222')]:
  expected=','.join(str(int(float(v)))for v in captions[original_id]['area'].strip('()').split(','));assert nodes[own].find("prop[@name='Area']").get('value')==expected
 packages={}
 for row in manifest['original_art'].values():
  path=row['package'];p=packages.setdefault(path,Package(path));key=tuple(row['tgi']);entry=next(e for e in p.entries if e[:3]==key);assert hashlib.sha256(p.read(entry)).hexdigest()==row['sha256']
 fixture=B/'tests/PetSelectionTests0321.cs';controller=B/'ui/pets/PetSelectionDialog.cs';exe=T/'selector.exe';run([C,'/nologo','/out:'+str(exe),fixture,controller]);r=run([exe]);print(r.stdout.strip());code=controller.read_text(encoding='utf8');negative=[]
 for name,old,new in [('breed_selection_repaints_all_thumbnails','if(!repaint)continue;',''),('breed_thumbnail_cleanup_removed','foreach(UIImage image in Images)image.Dispose();',''),('display_cancel_makes_pet','if(breed==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return null;','if(breed==null)breed=new PetBreed{Species=CASAgeGenderFlags.Cat};'),('world_change_keeps_selection','dialog.Accepted&&Bootstrap.Ready&&generation==Bootstrap.Generation','dialog.Accepted')]:
  assert old in code,name;mutated=code.replace(old,new)
  if name=='world_change_keeps_selection':mutated=mutated.replace('generation!=Bootstrap.Generation','false').replace('generation==Bootstrap.Generation','true')
  path=T/(name+'.cs');path.write_text(mutated,encoding='utf8');exe=T/(name+'.exe');run([C,'/nologo','/out:'+str(exe),fixture,path]);bad=run([exe],False);assert bad.returncode!=0,name;negative.append(dict(name=name,rejected=True))
 bad=copy.deepcopy(buy);children=bad.find("./object/prop[@name='Children']");children[:]=reversed(list(children))
 try:layout_check(bad,0xd0fcb000)
 except AssertionError:negative.append(dict(name='old_backdrop_front_order',rejected=True))
 else:raise AssertionError('old blank backdrop order was accepted')
 report=dict(status='PASS',output=r.stdout,negative_controls=negative,original_geometry_and_art_verified=True,breed_controls=len(a),native_game_tested=False,sources={str(p):sha(p)for p in [fixture,controller,O/'ui/manifest.json']},limits='Actual modal bodies and native thumbnail key contract with explicit UI doubles. Native renderer/input/save requires TS3.')
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS original selector art/geometry and five negative controls.')
if __name__=='__main__':main()
