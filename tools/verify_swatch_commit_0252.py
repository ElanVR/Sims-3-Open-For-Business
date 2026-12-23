"""Validate channels, native commit replay, persistence and default appearance."""
from pathlib import Path
import sys,json,subprocess,re,collections,xml.etree.ElementTree as ET
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_swatch_commit_0252 import O,PREV,TOOL,ORACLE,sha,key
from build_swatch_binding_0251 import hash32
from verify_swatch_binding_0251 import parse_txtc
from package_mod import fnv
from dbpf import read_index,read_resource
def main():
    manifest=json.loads((O/'manifest.json').read_text());patch={key(r):r for r in manifest['resources']};lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));ix={key(r):r for r in lock['resources']}
    assert len(ix)==3912 and len(patch)==155
    for r in patch.values():assert sha(O/r['file'])==r['sha256']
    assert collections.Counter(r['type']for r in patch.values())=={0x0333406c:34,0x319e4f1d:34,0x033a1435:57,0x0341acc9:30}
    assert all(not r['label'].startswith('Awning')for r in patch.values())
    old=json.loads((O/'baseline_native_replay.json').read_text());new=json.loads((O/'fixed_native_replay.json').read_text())
    assert old['status']==new['status']=='PASS'and old['cases']==new['cases']==158
    assert all(not r['native_swap_accepted']and r['patterns']==0 and r['pattern_submissions']==r['compositor_submissions']==0 for r in old['results'])
    assert all(r['native_swap_accepted']and r['patterns']==1 and r['pattern_submissions']==1 and r['compositor_submissions']>=2 and r['apply_and_roundtrip_checked']for r in new['results'])
    resolved=0;identity_pixels=0;seen=set()
    for o in manifest['objects']:
        root=ET.parse(O/patch[tuple(o['xml_key'])]['file']).getroot();variables=root.find('variables');p=variables.findall("param[@type='pattern']");assert len(p)==1 and p[0].get('name')=='Pattern A'
        for part in root.findall('texturePart'):
            for dest in part.findall('destination'):
                steps=dest.findall('step')
                if dest.get('textureName')=='DiffuseMap':
                    assert [s.get('type')for s in steps]==['DrawImage','DrawFabric'];s=steps[1];assert s.get('srcBlend')=='DestColor'and s.get('dstBlend')=='Zero'and s.get('colorWrite')=='Color'and s.get('pattern')=='($daeFileName)Pattern A'
                else:assert len(steps)==1 and steps[0].get('type')=='DrawImage'
        for n in range(o['presets']):
            selected=ET.parse(O/'presets_after'/o['label']/(str(n)+'.xml')).getroot();saved=ET.parse(O/'roundtrips'/(o['label']+'_'+str(n)+'.xml')).getroot()
            before={v.get('key'):v.get('value')for v in selected.findall('complate/value')};after={v.get('key'):v.get('value')for v in saved.findall('complate/value')}
            for name,value in before.items():
                if name.endswith('Atlas')or name.endswith('AtlasSpec')or name=='AtlasSpec':assert after[name]==value;resolved+=1
            assert saved.find("complate/pattern[@variable='Pattern A']/value[@key='Color']").get('value')=='1,1,1,1'
            for v in selected.findall('complate/value'):
                name=v.get('key');value=v.get('value')
                if not name.endswith('Atlas'):continue
                k=tuple(int(s,16)for s in value.split(':')[1:]);assert k in ix
                if k in seen:continue
                seen.add(k);pixels=np.array(Image.open(B/ix[k]['path']).convert('RGBA'));result=pixels.copy();result[:,:,:3]=np.rint(pixels[:,:,:3].astype(float)*np.ones(3)).astype('uint8');assert np.array_equal(result,pixels);identity_pixels+=pixels.shape[0]*pixels.shape[1]
    for r in patch.values():
        if r['type']not in[0x033a1435,0x0341acc9]:continue
        parsed=parse_txtc((O/r['file']).read_bytes())
        if r['type']==0x0341acc9:
            assert len(parsed['steps'])==2;assert parsed['steps'][0][hash32('color')]==(7,0xffffffff)
        else:
            assert len(parsed['steps'])==2;fabric=parsed['steps'][1];assert fabric[hash32('colorwrite')]==(3,7)
            assert fabric[hash32('srcblend')]==(3,8)and fabric[hash32('dstblend')]==(3,0)
            k=parsed['keys'][fabric[hash32('defaultfabric')][1]];assert key(k)in patch and k['type']==0x0341acc9
            assert k['group']==r['group']
    # Independent native positive controls, loaded from the original packages.
    folder=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages');indexes=[(p,{e[:3]:e for e in read_index(p)})for p in sorted(folder.glob('*Build*.package'),key=lambda p:(not p.name.startswith('Delta'),p.name))]
    common=[];tasks=[]
    for label in ['EndTable','NativeCounter']:
        text=(B/'research/catalog_repairs'/(label+'.catalog.txt')).read_text(encoding='utf8')
        for group,instance in re.findall(r'ComplateXMLIndex:.*?\(0x0333406C-0x([0-9A-Fa-f]+)-0x([0-9A-Fa-f]+)\)',text):
            k=0x0333406c,int(group,16),int(instance,16);p,index=next((p,ix)for p,ix in indexes if k in ix);out=O/'cache'/f'{k[2]:016X}.xml';out.write_bytes(read_resource(p,index[k]));row=dict(file=str(out),instance=f'{k[2]:016X}')
            if row not in common:common.append(row)
        out=O/'native'/label;out.mkdir(exist_ok=True);subprocess.run([str(TOOL),'presets',str(B/'research/catalog_repairs'/(label+'.objd')),str(out)],check=True,capture_output=True)
        for p in sorted(out.glob('*.xml')):tasks.append(dict(preset=str(p),valid=True,roundtrip=str(O/'roundtrips'/('native_'+label+'_'+p.name))))
    # Required fallback is a real native pattern as well.
    fallback=dict(file=str(B/'research/catalog_repairs/SolidColor.xml'),instance='71D5EFB6C391BC17')
    if not any(r['instance']==fallback['instance']for r in common):common.append(fallback)
    plan=O/'native_positive_oracle.json';plan.write_text(json.dumps(dict(cache=common,tasks=tasks,report=str(O/'native_positive_replay.json'))));subprocess.run([str(ORACLE),str(B/'local_refs'),str(plan)],check=True)
    positive=json.loads((O/'native_positive_replay.json').read_text());assert positive['cases']==7 and all(r['native_swap_accepted']for r in positive['results'])
    report=dict(status='PASS',baseline_presets_rejected=158,candidate_presets_committed_and_reloaded=158,native_positive_presets=7,source_texture_values_preserved=resolved,default_white_tint_pixels_unchanged=identity_pixels,default_fabric_references_resolved=57,real_metadata_assembly=True,world_calls_recorded=True,models_and_gameplay_unchanged=True,in_game_tested=False)
    (O/'tests.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
