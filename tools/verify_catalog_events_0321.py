"""Replay the real catalog controller and verify idle native work is eliminated."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
T=Path('D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1/tests/catalog')
def main():
 T.mkdir(parents=True,exist_ok=True)
 code=(B/'tools/verify_catalog_identity_0320.py').read_text(encoding='utf8')
 code=code.replace("T=O/'tests';",'T=Path('+repr(str(T))+');')
 code=code.replace('tests/CatalogIdentityTests0320.cs','tests/CatalogIdentityTests0321.cs')
 code=code.replace("('membership_removed',", "('idle_polling_reintroduced','if(visible&&grid.Dirty)','if(visible)'),('membership_removed',")
 exec(compile(code,str(B/'tools/verify_catalog_identity_0320.py'),'exec'),{'__name__':'__main__','__file__':str(B/'tools/verify_catalog_identity_0320.py')})
 source=(B/'ui/catalog_collection/scripts/BusinessCatalogIdentity.cs').read_text(encoding='utf8')
 query=source[source.index('  private static FilterLease QueryFilter()'):source.index('  private static bool Accept(')]
 assert query.index('if(!checkedFilter)return null;')<query.index('new StackTrace()')
 assert 'Visit(controller,0)'not in source and 'private static void Visit('not in source
 print('PASS: unchecked filters allocate no StackTrace; native UI tree traversal removed.')
if __name__=='__main__':main()
