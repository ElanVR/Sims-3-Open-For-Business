from pathlib import Path
import sys,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/catalog_identity_0_32_0')
def edit(name,changes):
 p=B/'src'/name;backup=O/'before'/name;backup.parent.mkdir(parents=True,exist_ok=True);assert not backup.exists(),name;shutil.copyfile(p,backup);text=p.read_text(encoding='utf8')
 for old,new in changes:
  assert text.count(old)==1,(name,old,text.count(old));text=text.replace(old,new)
 p.write_text(text,encoding='utf8')
def main():
 newicon='new ResourceKey(0x%016XUL,0x2f7d0004,0)'%fnv('Elanvr.OpenForBusiness.Catalog.Icon64')
 edit('BusinessCatalogCollection.cs',[
 ('private static readonly ResourceKey DefaultIcon=new ResourceKey(0x4AB8F1126C504A9AUL,0x2f7d0004,0);','private static readonly ResourceKey DefaultIcon='+newicon+';\n  private const ulong LegacyIcon=0x4AB8F1126C504A9AUL;'),
 ('entry.Icon.InstanceId==DefaultIcon.InstanceId','(entry.Icon.InstanceId==DefaultIcon.InstanceId||entry.Icon.InstanceId==LegacyIcon)'),
 ('if(Managed(selected)&&selected.Title!=DisplayName){','if(Managed(selected)&&(selected.Title!=DisplayName||selected.Icon.InstanceId!=DefaultIcon.InstanceId)){icon=DefaultIcon;'),
 ('if(row.Id==id&&row.Title==DisplayName){found=true;break;}','if(row.Id==id&&row.Title==DisplayName&&row.Icon.InstanceId==DefaultIcon.InstanceId){selected.Title=DisplayName;selected.Icon=icon;found=true;break;}')])
 edit('Bootstrap.cs',[
 ('BusinessCatalogCollection.Start();','BusinessCatalogCollection.Start();try{BusinessCatalogIdentity.Start();}catch(Exception ex){Error("CatalogIdentityStart",ex);}'),
 ('Cleanup("BusinessCatalog",BusinessCatalogCollection.Stop);','Cleanup("CatalogIdentity",BusinessCatalogIdentity.Stop);Cleanup("BusinessCatalog",BusinessCatalogCollection.Stop);')])
 p=B/'ui/catalog_collection/scripts/BusinessCatalogIdentity.cs';text=p.read_text(encoding='utf8');a=text.index('  public static string DisplayName');z=text.index('  private static FieldInfo',a);text=text[:a]+'  public static string DisplayName {get {return OFBLocalization.Text("Los Sims 3\\u2122 Abren Negocios");}}\n'+text[z:];p.write_text(text,encoding='utf8')
 print('Collection legacy icon migration and build/buy lifecycle integrated.')
if __name__=='__main__':main()
