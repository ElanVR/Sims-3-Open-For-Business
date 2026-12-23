"""Trace catalog preset -> compositor -> mutable native set -> sampled RGB.

This validates actual packed-resource bindings, not native rendered pixels.
The 0.21.6 control must reproduce missing sets and colliding draw identities.
"""
from pathlib import Path
import sys,json,subprocess,os,hashlib,xml.etree.ElementTree as ET
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_catalog_render_0_21_7 import O,TOOL,fnv32,OBJECTS,mutable,key,part,call
from swatch_audit_0213_inventory import groups

def main():
    manifest=json.loads((O/'manifest.json').read_text());patches={key(r):r for r in manifest['resources']}
    lock=json.loads((B/'.project/current_resource_lock.json').read_text())['resources'];ix={key(r):r for r in lock}
    def path(k):return O/patches[k]['file']if k in patches else B/ix[k]['path']
    sources=[]
    for folder in ['commercial_objects','shop_fixtures']:sources+=json.loads((B/('local_ts3_'+folder)/'manifest.json').read_text(encoding='utf8'))['objects']
    sources={o['label']:o for o in sources};probe=O/'catalog_probe';probe.mkdir(exist_ok=True)
    for label,obj in sources.items():
        r=next(r for r in obj['resources']if r['type']==0x319e4f1d);target=probe/(label+'.objd')
        if not target.exists():os.link(path(key(r)),target)
    lines=subprocess.check_output([str(B/'build/object_tools/SpecularMapTool0213.exe'),'catalog-info',str(probe)],text=True)
    catalogs={Path(j['file']).stem:j for j in map(json.loads,lines.splitlines())}
    reports=[];checks=0;before_missing=0;before_collisions=0;presets=0
    for label,obj in OBJECTS.items():
        records=[r for r in manifest['resources']if r['label']==label and r['type']==0x01661233];assert len(records)==1
        r=records[0];old=call('info',O/r['before']);new=call('info',O/r['file'])
        before_missing+=sum(m['set']!='MTST'for m,g in zip(old['meshes'],obj['groups'])if mutable(g))
        before_collisions+=len(old['meshes'])-len({m['mesh']for m in old['meshes']})
        assert all(m['shader']==n['shader']for m,n in zip(old['meshes'],new['meshes']))
        sampled=[]
        gs=groups(label)
        for preset in catalogs[label]['presets']:
            presets+=1;values={v['name']:v['key']for v in preset['textures']}
            xml=path((0x0333406c,0,preset['xml']));tree=ET.parse(xml).getroot();bytarget={p.attrib['part']:p for p in tree.findall('texturePart')}
            signatures=[]
            for n,g in enumerate(gs):
                if not mutable(g):continue
                target=part(label,n);assert target in bytarget,(label,n,'No exact native mutable target')
                m=new['meshes'][n];assert m['set']=='MTST'and m['material']==fnv32(target)
                dest=bytarget[target].find("destination[@textureName='DiffuseMap']");steps=dest.findall('step');assert len(steps)==1
                step=steps[0];assert step.attrib.get('enableBlending')=='false'and step.attrib.get('colorWrite')=='All'
                variable=step.attrib['texture'];assert variable.startswith('($')and variable.endswith(')')
                texture=values[variable[2:-1]];tex=path((0x00b2d882,0,texture));im=np.array(Image.open(tex).convert('RGBA'))
                tri=np.array(g['faces']);tri=tri[np.linspace(0,len(tri)-1,min(96,len(tri))).astype(int)]
                uv=np.array(g['uv'])[tri].mean(axis=1);x=np.clip((uv[:,0]*im.shape[1]).astype(int),0,im.shape[1]-1);y=np.clip((uv[:,1]*im.shape[0]).astype(int),0,im.shape[0]-1)
                rgb=im[y,x,:3];signatures.append(rgb.tobytes());checks+=5
            sampled.append(hashlib.sha256(b''.join(signatures)).hexdigest())
        if len(sampled)>1:reports.append(dict(label=label,presets=len(sampled),actual_sampled_rgb_styles=len(set(sampled))))
    assert before_missing>0 and before_collisions>0,'Previous-version control did not reproduce the defects'
    quick=next(r for r in reports if r['label']=='QuickDisplay');assert quick['actual_sampled_rgb_styles']==quick['presets']==4
    for label in ['TicketMachine','FoodShrine','FoodTemple','PoleAir']:
        r=next(r for r in reports if r['label']==label);assert r['actual_sampled_rgb_styles']>1,label
    report=dict(status='PASS',checks=checks,catalog_presets_traced=presets,objects_with_multiple_presets=reports,old_missing_mutable_sets=before_missing,old_colliding_draw_names=before_collisions,quick_display_four_actual_colors=True,native_game_executed=False)
    (O/'swatch_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items()if k!='objects_with_multiple_presets'},indent=2))

if __name__=='__main__':main()
