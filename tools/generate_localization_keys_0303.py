from pathlib import Path
import sys,json,hashlib
B=Path.cwd();sys.path[:0]=[str(B),str(B/'tools')];from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');(O/'before').mkdir(parents=True,exist_ok=True)
c=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));rows={}
for m in c['messages']:
 for text in [m['source']]+m.get('aliases',[]):
  assert text not in rows or rows[text]==m['private_stbl_key'];rows[text]=m['private_stbl_key']
# Ordinal ordering in C# is UTF-16 code unit ordering, including surrogate pairs.
items=sorted(rows.items(),key=lambda p:p[0].encode('utf-16-be'));locale_key=fnv('Elanvr/OpenForBusiness/Localization:Locale')
q=lambda s:json.dumps(s,ensure_ascii=True)
s='''using System;
using System.Globalization;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Generated key tree: no runtime hash, encoding, culture or mutable cache.
 // The game selects a numeric STBL resource; our marker identifies that table.
 public static class OFBLocalization
 {
'''
s+='  public const ulong LocaleKey=0x%016XUL;\n'%locale_key
s+='''  public static string Locale
  {
   get { try { return StringTable.GetLocalizedString(LocaleKey)??string.Empty; } catch { return string.Empty; } }
  }
  public static bool NativeFontRequired
  {
   get { string locale=Locale;return locale.StartsWith("el-",StringComparison.Ordinal)||locale.StartsWith("zh-",StringComparison.Ordinal)||locale.StartsWith("ja-",StringComparison.Ordinal)||locale.StartsWith("ko-",StringComparison.Ordinal)||locale.StartsWith("th-",StringComparison.Ordinal); }
  }
  public static string Text(string source,params object[] arguments)
  {
   if(string.IsNullOrEmpty(source))return string.Empty;
   string template=source;ulong key=Key(source);
   if(key!=0)try{string translated=StringTable.GetLocalizedString(key);if(!string.IsNullOrEmpty(translated))template=translated;}catch{}
   if(arguments==null||arguments.Length==0)return template;
   try{return string.Format(CultureInfo.InvariantCulture,template,arguments);}
   catch(FormatException){try{return string.Format(CultureInfo.InvariantCulture,source,arguments);}catch(FormatException){return source;}}
  }
'''
buckets=[items[i*len(items)//4:(i+1)*len(items)//4]for i in range(4)]
s+='  private static ulong Key(string source)\n  {\n'
for n in range(3):s+='   if(string.CompareOrdinal(source,'+q(buckets[n+1][0][0])+')<0)return Key'+str(n)+'(source);\n'
s+='   return Key3(source);\n  }\n'
def tree(v,indent):
 if not v:return indent+'return 0;\n'
 mid=len(v)//2;text,key=v[mid];r=indent+'c=string.CompareOrdinal(source,'+q(text)+');\n'+indent+'if(c==0)return 0x'+key+'UL;\n'
 if len(v)==1:return r+indent+'return 0;\n'
 return r+indent+'if(c<0)\n'+indent+'{\n'+tree(v[:mid],indent+' ')+indent+'}\n'+indent+'else\n'+indent+'{\n'+tree(v[mid+1:],indent+' ')+indent+'}\n'
for n,bucket in enumerate(buckets):s+='  private static ulong Key'+str(n)+'(string source)\n  {\n   int c;\n'+tree(bucket,'   ')+'  }\n'
s+=' }\n}\n';p=B/'modules/shared/localization/OFBLocalization.cs';(O/'before/OFBLocalization.cs').write_bytes(p.read_bytes());p.write_text(s,encoding='utf8')
p=B/'src/Bootstrap.cs';(O/'before/Bootstrap.cs').write_bytes(p.read_bytes());p.write_text(p.read_text(encoding='utf8').replace('0.30.2','0.30.3'),encoding='utf8')
(O/'key_manifest.json').write_text(json.dumps(dict(version='0.30.3',locale_key=locale_key,entries=len(rows),catalog_sha256=hashlib.sha256((B/'resources/localization/catalog.json').read_bytes()).hexdigest(),keys=rows),ensure_ascii=True,indent=2))
# Record actual successful native experiment before changing release metadata.
p=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_3/diagnostic_B/native_result.json');p.write_text(json.dumps(dict(result='LOAD_PASS',game_tested_by='user',same_save=True,conclusion='OFBLocalization implementation implicated; individual native call not yet isolated'),indent=2))
print('Generated key tree:',len(rows),'entries; locale marker',hex(locale_key))
