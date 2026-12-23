"""Recompile after relocation, compare exact IL, restore approved build artifacts."""
from pathlib import Path
import json,sys,subprocess,shutil,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from organize_project import STORE,META,PLAN,sha,save
import project
def run(*args):subprocess.run(list(map(str,args)),cwd=B,check=True)
def normalized_il(path):
 raw=path.read_bytes();identifiers=set(re.findall(rb'<PrivateImplementationDetails>\{([A-F0-9-]{36})\}',raw));assert len(identifiers)==1,'Unexpected compiler-generated identifier format'
 # csc 3.5 gives the private static-array holder a fresh GUID on every build.
 # Normalize only that compiler type name and its references, never opcodes,
 # constants, array payloads, RVAs, public names or arbitrary GUID strings.
 value=next(iter(identifiers));return raw.replace(b'<PrivateImplementationDetails>{'+value+b'}',b'<PrivateImplementationDetails>{COMPILER_GENERATED_ID}')
def main():
 project.check();before=json.loads((STORE/'before_compile_manifest.json').read_text());assembly=B/'build/Elanvr_OpenForBusiness.dll';manifest=B/'build/compile_manifest.json';log=B/'build/compile.log'
 assert sha(assembly)==before['assembly_sha256'];original_log=log.read_bytes()
 try:
  run(sys.executable,B/'compile.py');after=json.loads(manifest.read_text());assert before['sources']==after['sources']and before['version']==after['version'],'Compilation source identity changed'
  shutil.copyfile(assembly,STORE/'after_Elanvr_OpenForBusiness.dll');shutil.copyfile(manifest,STORE/'after_compile_manifest.json')
  run(B/'tools/ilspy/ilspycmd.exe','-il',STORE/'after_Elanvr_OpenForBusiness.dll','-o',STORE/'il_after')
  old_il=next((STORE/'il_before').glob('*.il'));new_il=next((STORE/'il_after').glob('*.il'));assert normalized_il(old_il)==normalized_il(new_il),'Compiled IL differs beyond the compiler-generated private identifier'
 finally:
  shutil.copyfile(STORE/'before_Elanvr_OpenForBusiness.dll',assembly);shutil.copyfile(STORE/'before_compile_manifest.json',manifest);log.write_bytes(original_log)
 assert sha(assembly)==before['assembly_sha256'],'Approved binary was not restored'
 output=project.reproduce(STORE/'artifacts/reproduced_0.21.4.package');lock=json.loads((META/'resource_lock.json').read_text())
 report=dict(status='PASS',source_files=len(before['sources']),source_bytes_unchanged=True,compiled_il_identical_except_compiler_generated_private_guid=True,approved_build_artifacts_restored=True,resource_count=len(lock['resources']),reproduced_package_sha256=sha(output),baseline_package_sha256=lock['package_sha256'],installed_package_changed=False,game_executed=False)
 save(META/'build_equivalence.json',report);save(STORE/'build_equivalence.json',report);print(json.dumps(report,indent=2))
if __name__=='__main__':main()
