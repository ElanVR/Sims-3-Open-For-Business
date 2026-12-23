"""Complete native style channels and replay validation/commit with TS3 metadata."""
from pathlib import Path
import sys,json,subprocess,xml.etree.ElementTree as ET,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_swatch_binding_0251 import sha,key
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/swatch_commit_0_25_2');PREV=Path('D:/TS3_Modding_Build/OFB/swatch_binding_0_25_1')
TOOL=B/'build/object_tools/SwatchCommitTool0252.exe';ORACLE=O/'native/NativeDesignOracle0252.exe'
def main():
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));ix={key(r):r for r in lock['resources']};assert lock['version']=='0.25.1'
    previous=json.loads((PREV/'manifest.json').read_text());records=[];commands=[];objects=previous['objects'];bylabel={o['label']:o for o in objects}
    for sub in ['before','after','presets_before','presets_after','roundtrips','cache']:(O/sub).mkdir(exist_ok=True)
    def prepare(k,label,suffix):
        r=ix[k];p=B/r['path'];assert sha(p)==r['sha256'];name=f'{label}_{k[0]:08X}_{k[1]:08X}_{k[2]:016X}'+suffix;old=O/'before'/name;new=O/'after'/name
        if old.exists():assert sha(old)==r['sha256']
        else:old.write_bytes(p.read_bytes())
        row=dict(type=k[0],group=k[1],instance=k[2],label=label,file='after/'+name,before='before/'+name,previous_path=r['path'],previous_sha256=r['sha256']);records.append(row);return old,new
    for o in objects:
        label=o['label'];old,new=prepare(tuple(o['xml_key']),label,'.xml');root=ET.parse(old).getroot();variables=root.find('variables');assert not variables.findall("param[@type='pattern']")
        native=ET.parse(B/'research/catalog_repairs/ObjectRgbMask.xml').getroot()
        for p in native.find('variables'):
            if p.get('name','').startswith('Pattern A'):
                if p.get('name')=='Pattern A Tiling':p.set('default','1,1')
                variables.append(p)
        for part in root.findall('texturePart'):
            for dest in part.findall('destination'):
                if dest.get('textureName')=='DiffuseMap':ET.SubElement(dest,'step',dict(type='DrawFabric',enabled='($Pattern A Enabled)',linked='($Pattern A Linked)',rotation='{0.0174532925 * ($Pattern A Rotation)}',pattern='($daeFileName)Pattern A',sourceRect='0,0,($Pattern A Tiling)',enableBlending='true',srcBlend='DestColor',dstBlend='Zero',colorWrite='Color'))
        new.write_bytes(ET.tostring(root,encoding='utf-8'))
        before,after=prepare(tuple(o['catalog_key']),label,'.objd');commands.extend([['catalog',str(before),str(after)],['presets',str(before),str(O/'presets_before'/label)],['presets',str(after),str(O/'presets_after'/label)]])
    plan=O/'catalog_commands.json';plan.write_text(json.dumps(commands));p=subprocess.run([str(TOOL),'batch',str(plan)],capture_output=True,text=True,check=True);(O/'catalog_preservation.json').write_text(json.dumps([json.loads(l)for l in p.stdout.splitlines()],indent=2))
    patch={key(r):r for r in records};cache_before=[];cache_after=[]
    for o in objects:
        r=patch[tuple(o['xml_key'])];base=dict(instance=f'{r["instance"]:016X}')
        cache_before.append(dict(base,file=str(O/r['before'])));cache_after.append(dict(base,file=str(O/r['file'])))
    common=dict(file=str(B/'research/catalog_repairs/SolidColor.xml'),instance='71D5EFB6C391BC17');cache_before.append(common);cache_after.append(common)
    tasks_before=[];tasks_after=[];exports={};families=set()
    for o in objects:
        label=o['label'];export_rows=[]
        for r in previous['resources']:
            if r['type']!=0x033a1435 or r['label']!=label:continue
            old,new=prepare(key(r),label,'.txtc');export_rows.append(dict(map=r['name'][len(o['prefix']):],file=str(new)));exports[key(r)]=records[-1]
        if o['family']not in families:
            families.add(o['family']);instance=fnv(o['prefix']+'Pattern A');k=0x0341acc9,o['group'],instance;name=f'{label}_{k[0]:08X}_{k[1]:08X}_{k[2]:016X}.txcp';new=O/'after'/name
            row=dict(type=k[0],group=k[1],instance=k[2],label=label,file='after/'+name);records.append(row);exports[k]=row;export_rows.append(dict(map='Pattern A',file=str(new)))
        for n in range(o['presets']):
            tasks_before.append(dict(preset=str(O/'presets_before'/label/(str(n)+'.xml')),valid=False))
            row=dict(preset=str(O/'presets_after'/label/(str(n)+'.xml')),valid=True,roundtrip=str(O/'roundtrips'/(label+'_'+str(n)+'.xml')))
            if n==0:row.update(group=o['group'],exports=export_rows)
            tasks_after.append(row)
    for name,cache,tasks in [('baseline',cache_before,tasks_before),('fixed',cache_after,tasks_after)]:
        spec=dict(cache=cache,tasks=tasks,report=str(O/(name+'_native_replay.json')));path=O/(name+'_oracle.json');path.write_text(json.dumps(spec));subprocess.run([str(ORACLE),str(B/'local_refs'),str(path)],check=True)
    # Omit byte-identical specular resources. Every other model/texture stays untouched.
    changed=[]
    for r in records:
        r['sha256']=sha(O/r['file'])
        if r.get('previous_sha256')==r['sha256']:continue
        changed.append(r)
    m=dict(version='0.25.2',baseline_sha256=lock['package_sha256'],resources=changed,objects=objects,bindings=previous['bindings'],native_metadata_sha256=sha(B/'local_refs/Sims3Metadata.dll'),native_iface_sha256=sha(B/'local_refs/SimIFace.dll'),assembly_unchanged=True,models_unchanged=True,in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(m,indent=2));print(json.dumps(dict(objects=len(objects),presets=len(tasks_after),resources=len(changed),types=dict(collections.Counter(f'{r["type"]:08X}'for r in changed)))))
if __name__=='__main__':main()
