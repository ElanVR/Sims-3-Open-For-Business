from pathlib import Path
import subprocess,json,hashlib,sys
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B));from package_mod import fnv
tools=B/'build/object_tools';out=B/'local_ts3_customer_award';out.mkdir(exist_ok=True)
refs=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.ObjKeyResource']
subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(tools/'ObjectCatalogTool.exe')]+['/reference:'+str(tools/(r+'.dll'))for r in refs]+[str(B/'tools/ObjectCatalogTool.cs')],check=True)
source=B/'research/customer_audit/native_award';keys={k:fnv('Elanvr.OpenForBusiness.BusinessAward.'+k)for k in ['Name','Description','OBJD','OBJK']}
subprocess.run([str(tools/'ObjectCatalogTool.exe'),'awardclone',str(source/'CertificateReward.objd'),str(source/'CertificateReward.objk'),str(out/'BestBusinessAward'),f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}"],check=True)
resources=[]
for typ,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:
 p=out/('BestBusinessAward.'+ext);resources.append(dict(type=typ,group=0,instance=keys[ext.upper()],file=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
(out/'manifest.json').write_text(json.dumps(dict(name='ElanvrOFBBestBusinessAward',keys=keys,resources=resources,provenance='Private catalog/script clone of native TS3 CertificateReward. Native wall model and material references; no EA mesh or texture copied.'),indent=2))
