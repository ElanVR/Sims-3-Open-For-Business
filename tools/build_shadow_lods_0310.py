from pathlib import Path
import sys,json,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_shadow_lods_0310 import O,sha,lods
from verify_shadows_0309 import read,u32
def main():
 contract=json.loads((O/'research/native_lod_contract.json').read_text(encoding='utf8'));assert contract['status']=='PASS'and contract['native_models']==56
 value=contract['ranges'][0]['minimum'];assert value==contract['ranges'][0]['maximum']
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));patches=[]
 for row in lock['resources']:
  if row['type']!=0x01661233:continue
  p=B/row['path'];assert sha(p)==row['sha256'];raw=p.read_bytes();r=read(raw)
  if not any(l['id']>=0x10000 for l in lods(raw)):continue
  result=bytearray(raw);table=20+16*(len(r['keys'])+len(r['refs']));changes=[]
  for i,c in enumerate(r['chunks']):
   if c[:4]!=b'MODL':continue
   base=u32(raw,table+8*i);n=u32(c,8);start=len(c)-20*n
   for j in range(n):
    at=start+20*j;id=u32(c,at+8)
    if id<0x10000:continue
    assert id in [0x10000,0x10001];offset=base+at+12
    changes.append(dict(lod=id,offset=offset,old_range=struct.unpack_from('<ff',raw,offset),native_range=[value,value]));struct.pack_into('<ff',result,offset,value,value)
  assert len(changes)==2 and result!=raw
  target=O/'assets'/('%08X_%08X_%016X.rcol'%(row['type'],row['group'],row['instance']));target.write_bytes(result)
  patches.append(dict(type=row['type'],group=row['group'],instance=row['instance'],file=str(target.relative_to(O)),size=len(result),sha256=sha(target),previous_path=row['path'],previous_sha256=row['sha256'],changes=changes))
 assert len(patches)==245
 (O/'assets_manifest.json').write_text(json.dumps(dict(version='0.30.10',baseline_sha256=lock['package_sha256'],resources=patches,native_contract='research/native_lod_contract.json',all_490_shadow_meshes_unchanged=True),indent=2),encoding='utf8')
 # Restore the normal native enable state of world objects. UI-only proxies stay disabled.
 changes=[]
 for p in (B/'modules').rglob('*.cs'):
  s=p.read_text(encoding='utf8');old=s;s=s.replace('Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false)','Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,true)')
  if p.name=='CommercialObjects.cs':
   s=s.replace('public void RefreshToolModel(){if(ToolMade&&ToolModel!=0)SetModel(new ResourceKey(ToolModel,0x01661233,0x18000001));}', 'public void RefreshToolModel(){if(ToolMade&&ToolModel!=0){SetModel(new ResourceKey(ToolModel,0x01661233,0x18000001));Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,true);}}')
   token='Screen.SetModel(CommercialBusiness.Model("TicketScreen"+(state==0?"off":"state"+Math.Max(1,Math.Min(3,state)))));';assert token in s
   if token+'Sims3.SimIFace.Objects.EnableDropShadow(Screen.ObjectId,true);'not in s:s=s.replace(token,token+'Sims3.SimIFace.Objects.EnableDropShadow(Screen.ObjectId,true);')
  elif p.name=='CustomerBasket.cs':
   token='mGrade=grade;mPile=pile;mModelApplied=true;';assert token in s
   if 'Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,true);'+token not in s:s=s.replace(token,'Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,true);'+token)
  elif p.name=='Bootstrap.cs':s=s.replace('0.30.9','0.30.10')
  if s!=old:p.write_text(s,encoding='utf8');changes.append(p.relative_to(B).as_posix())
 changes=[p.relative_to(B).as_posix()for p in (B/'modules').rglob('*.cs')if sha(p)!=sha(O/'baseline/src'/p.name)]
 assert len(changes)==14,len(changes)
 (O/'source_changes.json').write_text(json.dumps(dict(files=changes,reason='Native world enable state at startup and after model replacements; UI exceptions preserved'),indent=2),encoding='utf8')
 print(json.dumps(dict(models=245,shadow_lod_entries=490,source_files=len(changes),native_default_ranges=[value,value])))
if __name__=='__main__':main()
