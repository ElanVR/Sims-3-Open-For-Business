"""Isolated native CASP reader; never modifies the installed libraries."""
from pathlib import Path
import json,subprocess,shutil
from research_workbenches_0350 import B,O,dump
def main():
 stage=O/'research/servo_native';vendor=stage/'vendor';libs=B/'build/object_tools';csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe';dependencies=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 for name in dependencies:
  target=vendor/(name+'.dll')
  if not target.exists():shutil.copyfile(libs/(name+'.dll'),target)
 references=['/reference:'+str(vendor/(n+'.dll'))for n in dependencies]
 subprocess.run([csc,'/nologo','/target:library','/out:'+str(vendor/'WorkbenchCASP0350.dll'),*references,str(vendor/'CASPartResource.cs'),str(vendor/'CASPartFlags.cs')],check=True)
 exe=vendor/'WorkbenchCasProbe0350.exe';subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll','/reference:'+str(vendor/'WorkbenchCASP0350.dll'),*references,str(B/'tools/WorkbenchCasProbe0350.cs')],check=True)
 donors=json.loads((stage/'donor_casparts.json').read_text(encoding='utf8'));result=subprocess.run([str(exe),*[r['file']for r in donors]],check=True,capture_output=True,text=True);parts=json.loads(result.stdout);dump(stage/'donor_metadata.json',parts)
 for part in parts:print(Path(part['file']).stem,part['name'],part['clothing'],len(part['keys']),'references;',len(part['lods']),'LODs')
if __name__=='__main__':main()
