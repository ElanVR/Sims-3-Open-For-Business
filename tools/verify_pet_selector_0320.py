"""Replay the actual selector controller and check its packaged layout contract.

The C# runner supplies explicit native/UI doubles. This is not native render,
animation, routing, save/load or input-focus evidence.
"""
from pathlib import Path
import copy,hashlib,json,re,subprocess,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0')
T=O/'tests/ui';T.mkdir(parents=True,exist_ok=True)
C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
ROOT=0xd0fcb000

def run(args,check=True):
 p=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert p.returncode==0,p.stdout+p.stderr
 return p

def check_layout(tree):
 controls={}
 for o in tree.findall('.//object'):
  p=o.find("prop[@name='ControlID']")
  if p is None:continue
  key=int(p.get('value'),0);assert key not in controls,('duplicate control',hex(key));controls[key]=o
 expected={1:'Button',2:'Button',3:'Button',4:'Button',5:'Text',6:'Text',8:'Text',0x20:'Button',0x21:'Button',0x22:'Button',0x30:'Button',0x31:'Button',0x40:'TextEdit',0x41:'Text',0x42:'Text',0x50:'SceneMgrWindow',0x58:'Text'}
 expected.update({0x100+i:'Button' for i in range(9)})
 for key,cls in expected.items():assert controls[ROOT+key].get('cls')==cls,('controller type mismatch',key)
 for key,o in controls.items():
  a=[float(v)for v in o.find("prop[@name='Area']").get('value').split(',')]
  assert 0<=a[0]<a[2]<=765 and 0<=a[1]<a[3]<=615,('outside fixed modal',hex(key),a)
 scene=controls[ROOT+0x50]
 assert scene.find("prop[@name='CustomControlID']").get('value')=='0x03961f14','wrong native 3D scene type'
 assert scene.find("prop[@name='CustomControlFlags']").get('value')=='0x00000001'
 edit=controls[ROOT+0x40]
 assert edit.find("prop[@name='TextFont']").get('value')=='0x062eae00'
 assert edit.find("prop[@name='Max Text Length']").get('value')=='32'
 assert edit.find("prop[@name='BorderWidth']")is not None and edit.find("prop[@name='ClipBorders']")is not None
 # Decorative panels precede every interactive control in the native sibling order.
 children=list(tree.getroot().find('object').find("prop[@name='Children']"))
 ids=[int(o.find("prop[@name='ControlID']").get('value'),0)-ROOT for o in children]
 assert ids[:3]==[0x700,0x702,0x701]
 # The controls must not overlap each other. The status/scene pair intentionally does.
 interactive=[k for k in expected if expected[k]in ['Button','TextEdit']]
 for i,key in enumerate(interactive):
  a=[float(v)for v in controls[ROOT+key].find("prop[@name='Area']").get('value').split(',')]
  for other in interactive[i+1:]:
   b=[float(v)for v in controls[ROOT+other].find("prop[@name='Area']").get('value').split(',')]
   assert min(a[2],b[2])<=max(a[0],b[0]) or min(a[3],b[3])<=max(a[1],b[1]),('overlap',key,other)
 return len(controls)

def main():
 controller=B/'ui/pets/PetSelectionDialog.cs';fixture=B/'tests/PetSelectionTests0320.cs'
 manifest=json.loads((O/'ui/manifest.json').read_text());layout=O/'ui'/manifest['resources'][0]['file']
 assert hashlib.sha256(layout.read_bytes()).hexdigest()==manifest['resources'][0]['sha256']
 tree=E.parse(layout);count=check_layout(tree)
 code=controller.read_text(encoding='utf8');assert 'Viewer.Show('in code and 'ShowCatalog('not in code
 exe=T/'PetSelectionTests.exe';run([C,'/nologo','/out:'+str(exe),fixture,controller]);result=run([exe]);print(result.stdout.strip())
 negatives=[]
 mutations=[('display_species_guard_removed','if(DisplayOnly&&(DisplaySpecies==CASAgeGenderFlags.Cat)!=(species==CASAgeGenderFlags.Cat))return;',''),('deferred_generation_guard_removed','if(Closed||serial!=Serial||!Bootstrap.Ready)return;',''),('cancelled_accepted_selection_retained','dialog.Selected=null;return null;','return null;')]
 for name,old,new in mutations:
  assert old in code,name;changed=T/(name+'.cs');changed.write_text(code.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([C,'/nologo','/out:'+str(binary),fixture,changed]);negative=run([binary],False);assert negative.returncode!=0,('ineffective negative control',name);negatives.append(dict(name=name,rejected=True))
 bad=copy.deepcopy(tree);bad.find(".//prop[@name='CustomControlID']").set('value','0xdeadbeef')
 try:check_layout(bad)
 except AssertionError:negatives.append(dict(name='wrong_native_scene_class',rejected=True))
 else:raise AssertionError('wrong native scene accepted')
 report=dict(status='PASS',output=result.stdout,layout_controls=count,negative_controls=negatives,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in [controller,fixture,layout]},native_game_render_verified=False,limits=__doc__)
 (T/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS layout contract; four negative controls rejected.')
if __name__=='__main__':main()
