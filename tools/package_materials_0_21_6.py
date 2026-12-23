"""Stream a scoped overlay over immutable 0.21.5; verify every resource back."""
from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_materials_0_21_6 import O,OLD,BASELINE,OUT,digest
from dbpf import read_index
from package_mod import script_resource


def resource_sha(path,entry):
    h=hashlib.sha256()
    with Path(path).open('rb')as f:
        f.seek(entry[3]);remaining=entry[5]
        while remaining:
            block=f.read(min(remaining,65536));assert block;h.update(block);remaining-=len(block)
    return h.hexdigest()

def main():
    assert digest(OLD)==BASELINE
    for relative in ['audit.json','regressions.json','factory_check/result.json']:
        assert json.loads((O/relative).read_text())['status']=='PASS',relative
    manifest=json.loads((O/'manifest.json').read_text());patches={}
    for r in manifest['resources']:
        k=(r['type'],r['group'],r['instance']);assert k not in patches and digest(O/r['file'])==r['sha256'];patches[k]=O/r['file']
    compile=json.loads((B/'build/compile_manifest.json').read_text());assert compile['version']=='0.21.6.0'
    assert digest(B/'build/Elanvr_OpenForBusiness.dll')==compile['assembly_sha256']
    current={str(p.relative_to(B)).replace('\\','/'):digest(p)for p in(B/'src').glob('*.cs')}
    assert {k.replace('\\','/'):v for k,v in compile['sources'].items()}==current
    base=json.loads((O/'runtime_before/compile_manifest.json').read_text());previous={k.replace('\\','/'):v for k,v in base['sources'].items()}
    assert set(previous)==set(current)
    assert {k for k in current if current[k]!=previous[k]}=={'src/Bootstrap.cs','src/ClothingDiagnostics.cs'}
    for name in ['Bootstrap.cs','ClothingDiagnostics.cs']:
        expected=(O/'runtime_before'/name).read_bytes().replace(b'0.21.5',b'0.21.6')
        if name=='Bootstrap.cs':expected=expected.replace('Orientación y puntos de interacción corregidos para los objetos comerciales.'.encode(),'Materiales sólidos y transparencias de los expositores revisados.'.encode())
        assert (B/'src'/name).read_bytes()==expected,'Behavior code must remain unchanged'
    index=read_index(OLD);keys={e[:3]for e in index};assert set(patches)<=keys
    script=next(k for k in keys if k[0]==0x073faa07);payload=O/'Script_0.21.6.bin';payload.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[script]=payload
    OUT.mkdir(exist_ok=True);pending=OUT/'Elanvr_OpenForBusiness_TS3.package.pending';output=OUT/'Elanvr_OpenForBusiness_TS3.package'
    assert not output.exists()and not pending.exists(),'Preserve an existing release; inspect before retrying'
    entries=[]
    with pending.open('wb')as f,OLD.open('rb')as source:
        f.write(bytes(96))
        for e in index:
            k=e[:3];f.write(bytes((-f.tell())%4));offset=f.tell();p=patches.get(k)
            if p:
                size=p.stat().st_size
                with p.open('rb')as content:
                    for block in iter(lambda:content.read(65536),b''):f.write(block)
            else:
                assert e[4]==e[5] and e[6]==0x10000,'Baseline must be the verified uncompressed release'
                size=e[5];source.seek(e[3]);remaining=size
                while remaining:
                    block=source.read(min(65536,remaining));assert block;f.write(block);remaining-=len(block)
            entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
        f.write(bytes((-f.tell())%4));table=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw)
        header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,table);f.seek(0);f.write(header)
    after=read_index(pending);assert [e[:3]for e in after]==[e[:3]for e in index]
    changed=[];preserved=0
    for a,z in zip(index,after):
        k=a[:3];checksum=resource_sha(pending,z)
        if k in patches:
            assert checksum==digest(patches[k]);assert checksum!=resource_sha(OLD,a);changed.append(dict(type=k[0],group=k[1],instance=k[2],sha256=checksum))
        else:assert checksum==resource_sha(OLD,a);preserved+=1
    assert len(changed)==len(patches)
    pending.rename(output)
    report=dict(version='0.21.6',candidate=True,package_sha256=digest(output),baseline_sha256=BASELINE,
                resources=len(after),changed_resources=len(changed),changed_assets=len(manifest['resources']),unchanged_resources=preserved,
                changed=changed,objects_reviewed=126,source_changes=['src/Bootstrap.cs','src/ClothingDiagnostics.cs'],runtime_changes='Version and welcome text only',
                asset_audit_pending=False,asset_audit=json.loads((O/'audit.json').read_text()),regression_audit=json.loads((O/'regressions.json').read_text()),
                factory_audit=json.loads((O/'factory_check/result.json').read_text()),
                register_and_checkout_preserved=True,restaurant_and_clothing_resources_preserved=True,orientation_0_21_5_preserved=True,
                texture_bytes_catalog_presets_and_ui_preserved=True,alpha_compositor_destinations_repaired=True,game_controlled=False,saves_changed=False,caches_changed=False,in_game_tested=False)
    (OUT/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    for name,source in [('compile_manifest.json',B/'build/compile_manifest.json'),('material_audit.json',O/'audit.json'),('regressions.json',O/'regressions.json'),('factory_audit.json',O/'factory_check/result.json')]:shutil.copyfile(source,OUT/name)
    print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','changed_resources','changed_assets','unchanged_resources','in_game_tested']},indent=2))

if __name__=='__main__':main()
