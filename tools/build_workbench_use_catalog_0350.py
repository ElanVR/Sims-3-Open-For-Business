"""Append primary product-use strings to the private workbench string plan.

Run after build_workbench_catalog and before build_workbench_localization.
Never replaces a baseline STBL or hashes text at runtime.
"""
import json,sys
from pathlib import Path
from research_workbenches_0350 import B,O,GAME,dump
from ts2_reader import Package
from workbench_text_0350 import decode_table
from workbench_authored_text_0350 import REMOVAL,REMOVAL_FAILURE
sys.path.insert(0,str(B))
from package_mod import fnv

def main():
 plan=json.loads((O/'localization_plan.json').read_text(encoding='utf8'));locales=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales'];package=Package(GAME/'EP3/TSData/Res/Objects/objects.package');live=Package(GAME/'EP3/TSData/Res/Text/Live.package');keys={};greek={};rows=[]
 def add(label,p,group,typ,instance,index,gr,part=None):
  entry=next(e for e in p.entries if e[:3]==(typ,group,instance));raw=p.read(entry);table=decode_table(raw);values={};derivations=[]
  for locale in locales:
   if locale['locale']=='el-GR':continue
   language=str(locale['ts2_language']);strings=table['strings'].get(language,[])
   if not strings and locale['locale']=='en-GB':strings=table['strings']['1'];derivations.append('en-GB uses original English when no separate UK row exists')
   assert index<len(strings),(label,locale['locale'],index)
   value=strings[index]
   if not value.strip()and label=='Power'and len(strings)>1 and '|'in strings[1]:
    value=strings[1].split('|')[0];derivations.append(locale['locale']+': original power tooltip heading supplies blank short label')
   assert value.strip(),(label,locale['locale'],index)
   if part is not None:value=value.split('/')[part]
   values[locale['locale']]=value
  key=fnv('Elanvr.OFB0350.Use.'+label);keys[label]=key;greek[f'{key:016X}']=gr
  rows.append(dict(key=key,values=values,original_tgi='%08X:%08X:%016X'%entry[:3],index=index,original_sha256=table['sha256'],derivations=derivations))
 for label,instance,index,gr in [('Power',0xda,0,'Ενέργεια'),('Fun',0x82,7,'Διασκέδαση'),('Social',0x82,11,'Κοινωνικότητα'),('Environment',0x82,15,'Περιβάλλον'),('NamePrompt',0xda,3,'Εισαγάγετε ένα όνομα για το ρομπότ:')]:add(label,live,0xffffffff,0x53545223,instance,index,gr)
 for label,index,gr in [('Chores',0,'Κάνε δουλειές'),('Recharge',1,'Επαναφόρτιση'),('PowerDown',2,'Απενεργοποίηση'),('PowerUp',3,'Ενεργοποίηση'),('RunAmok',4,'Ανεξέλεγκτη συμπεριφορά')]:add(label,package,0x7f79182b,0x54544173,1,index,gr)
 for label,index,gr,part in [('InitializePath',0,'Αρχικοποίηση ως...',0),('Male',0,'Αρσενικό',-1),('Female',1,'Θηλυκό',-1)]:add(label,package,0x7ffb8474,0x53545223,0x12e,index,gr,part)
 add('FullHousehold',package,0x7ffb8474,0x53545223,0x12d,0,'Το νοικοκυριό σας είναι πλήρες! Δεν μπορείτε να ενεργοποιήσετε αυτό το ρομπότ μέχρι να φύγει κάποιος από το νοικοκυριό.')
 add('UniversityHousing',package,0x7ffb8474,0x53545223,0x12d,2,'Δεν μπορείτε να ενεργοποιήσετε αυτό το ρομπότ εδώ! Ο κανονισμός του πανεπιστημίου επιτρέπει μόνο σε φοιτητές και προσωπικό να μένουν στην πανεπιστημιούπολη. Κρατήστε το ανενεργό ρομπότ στο απόθεμά σας μέχρι να αποφοιτήσετε και να φύγετε από την πανεπιστημιακή κατοικία.')
 for label,index,gr in [('RobotOn',2,'Ενεργοποίηση'),('RobotOff',3,'Απενεργοποίηση'),('Repair',4,'Επισκευή')]:add(label,package,0x7f9bfa55,0x54544173,1,index,gr)
 for label,index,gr in [('SpinSlow',0,'Αργά'),('SpinMedium',1,'Μέτρια'),('SpinFast',2,'Γρήγορα')]:add(label,package,0x7fc9cff0,0x53545223,0x12e,index,gr,-1)
 add('SpinPath',package,0x7fc9cff0,0x53545223,0x12e,0,'Περιστροφή...',0)
 for label,translations in [('RemoveServoWarning',REMOVAL),('RemoveServoFailure',REMOVAL_FAILURE)]:
  assert set(translations)=={loc['locale']for loc in locales};key=fnv('Elanvr.OFB0350.Use.'+label);keys[label]=key;greek[f'{key:016X}']=translations['el-GR'];rows.append(dict(key=key,values={k:v for k,v in translations.items()if k!='el-GR'},authored=True,reason='Explicit safe removal adaptation; no equivalent original TS2 notice'))
 plan['resources']=[r for r in plan['resources']if r['key']not in keys.values()]+rows;plan['authored_greek_use']=greek;dump(O/'localization_plan.json',plan)
 lines=['// Generated from original TS2 EP3 STR#/TTAs; private numeric keys.','namespace Elanvr.OpenForBusiness{public static class WorkbenchUseCatalog{']
 lines += ['public const ulong %s=0x%016XUL;'%(name,key)for name,key in keys.items()]
 lines += ['public static string Text(ulong key,params object[] args){return WorkbenchCatalog.Text(key,args);}','}}']
 source='\n'.join(lines)+'\n';(O/'sources/generated/WorkbenchUseCatalog.cs').write_text(source,encoding='utf8')
 if '--apply'in sys.argv:(B/'modules/services/crafting/WorkbenchUseCatalog.cs').write_text(source,encoding='utf8')
 print('Original product-use catalog:',len(rows),'keys;',len(plan['resources']),'total private keys')
if __name__=='__main__':main()
