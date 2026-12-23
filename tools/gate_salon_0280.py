"""Compile current production and gate original salon rules plus all legacy suites."""
from pathlib import Path
import json
import re
import subprocess
import sys
from package_salon_0280 import B, O, sha, collect

def run(args):
    result=subprocess.run([sys.executable,*map(str,args)],cwd=B,capture_output=True,text=True)
    print(result.stdout,result.stderr,flush=True)
    assert result.returncode==0,args

def main():
    collect()
    run([B/'project.py','sync'])
    run([B/'project.py','compile'])
    compiled=json.loads((B/'build/compile_manifest.json').read_text())
    baseline=json.loads((O/'baseline/compile_manifest.json').read_text())
    assert compiled['version']=='0.28.0.0'
    changed={p for p,h in baseline['sources'].items()if compiled['sources'][p]!=h}
    expected={'Bootstrap','BusinessModel','BusinessSession','BusinessUI','BusinessCatalogCollection',
              'MixedBusiness','Market','Crafting','ClothingCommunity','TalentBadges'}
    assert changed=={'src\\'+n+'.cs'for n in expected},changed
    new=set(compiled['sources'])-set(baseline['sources'])
    assert new=={'src\\'+n+'.cs'for n in ['SalonChair','SalonRules','SalonService','SalonAnimation','SalonAppearance','SalonTips']},new
    for path,digest in compiled['sources'].items():assert sha(B/path)==digest,path
    for name in ['ClothingSimPreview','ClothingAnimationSession','ClothingAnimationHandoff',
                 'ClothingFittingJourney','ClothingAccess','AwningToolUI','AwningSceneInput',
                 'AwningMarker','AwningBuilder','AwningGrid','FixtureCatalog']:
        key='src\\'+name+'.cs'
        assert compiled['sources'][key]==baseline['sources'][key],name
    for args in [[B/'tools/verify_salon_assets_0280.py'],[B/'tools/verify_salon_runtime_0280.py'],
                 [B/'tools/run_salon_appearance_tests.py'],[B/'tools/run_salon_collection_tests.py'],
                 [B/'tools/run_salon_animation_tests.py']]:run(args)
    # Execute the unchanged production rules against both original operand tables.
    source=B/'modules/services/logic/SalonRules.cs'
    rules=json.loads((O/'research/salon_rules_tests.json').read_text())
    assert rules['status']=='PASS'
    for path,digest in rules['sources'].items():assert sha(B/path)==digest,path
    exe=O/'research/SalonRulesGate.exe'
    result=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo',
        '/out:'+str(exe),str(source),str(B/'tests/SalonRulesTests.cs')],capture_output=True,text=True)
    assert result.returncode==0,result.stdout+result.stderr
    for version in ['EP3','EP9']:
        result=subprocess.run([str(exe),str(O/'research'/(version+'_oracle.tsv'))],capture_output=True,text=True)
        print(version,result.stdout,result.stderr,flush=True)
        assert result.returncode==0 and '736 original salon rule checks PASS'in result.stdout
    run([B/'project.py','test','--suite','all'])
    import verify_ticket_0_21_2 as regression
    reports=json.loads((B/'build/ticket_0_21_2_tests.json').read_text())
    stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text())
    assert len(reports)==59 and all(r['exit_code']==0 for r in reports)
    assert stamp['inputs']==regression.inputs() and stamp['assembly_sha256']==compiled['assembly_sha256']
    evidence={}
    for folder in [O/'research',O/'runtime_tests']:
        for path in folder.glob('*.json'):evidence[path.relative_to(O).as_posix()]=sha(path)
    for path in [O/'assets_verification.json',O/'objects/manifest.json',O/'objects/native_swatch_commit.json',
                 O/'animations/manifest.json',O/'animations/flow_contract.json']:
        evidence[path.relative_to(O).as_posix()]=sha(path)
    for path,digest in compiled['sources'].items():assert sha(B/path)==digest,path
    tools={p.name:sha(p)for p in (B/'tools').glob('*salon*')if p.is_file()}
    tools.update({p.name:sha(p)for p in (B/'tools').glob('*Salon*0280*')if p.is_file()})
    proof=dict(status='PASS',version='0.28.0',sources=compiled['sources'],
        assembly_sha256=compiled['assembly_sha256'],changed_sources=sorted(changed),new_sources=sorted(new),
        unchanged_sources=len(baseline['sources'])-len(changed),regression_suites=len(reports),
        regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B/'build/ticket_0_21_2_stamp.json'),
        manifest_sha256=sha(O/'manifest.json'),documentation_sha256=sha(B/'docs/PELUQUERIA_0_28_0.md'),
        evidence=evidence,tools=tools,tests={p.name:sha(p)for p in (B/'tests').glob('*Salon*')if p.is_file()},
        original_rules_checks=1472,
        runtime_checks=int(re.search(r'(\d+) salon runtime',json.loads((O/'runtime_tests/runtime_tests.json').read_text())['output'])[1]),
        appearance_checks=json.loads((O/'research/appearance_tests.json').read_text())['checks'],
        collection_checks=json.loads((O/'research/collection_extension_tests.json').read_text())['checks'],
        animation_lifecycle_checks=int(re.search(r'(\d+) salon animation',json.loads((O/'research/animation_runtime_tests.json').read_text())['output'])[1]),
        asset_checks=json.loads((O/'assets_verification.json').read_text())['checks'],native_game_executed=False)
    (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
    print('SALON 0.28.0 gate PASS: original, resources, appearance, collection, transactions and 59 regression suites; native render pending.')

if __name__=='__main__':main()
