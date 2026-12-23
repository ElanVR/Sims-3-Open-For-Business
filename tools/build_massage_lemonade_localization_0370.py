"""Private numeric STBL overlay for the massage table and lemonade stand (0.37.0).

Every visible text is the ORIGINAL TS2 string (EP9 objects.package STR#/TTAs,
all languages shipped by TS2), with TS2 tokens rewritten to .NET format
placeholders: $Object/$Me -> {0}, $$Cash:0 (and the localized '$Cash:0 $'
forms) -> §{1}. Greek is not shipped by TS2: its translation is authored here
and recorded separately. Same mechanism as the 0.35.0 workbench strings
(StringTable.GetLocalizedString(key)), so no catalog literal is introduced.
Writes 23 STBL files and the generated C# key table
modules/services/massage_lemonade/MassageLemonadeText.cs.
"""
from pathlib import Path
import sys,json,re,struct,hashlib,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_localization_stbl_0300 import write_table,read_table
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0');RAW=O/'research/original/raw/EP9';OUT=O/'localization'
STR,TTAS,CTSS=0x53545223,0x54544173,0x43545353
# name -> (type, group, instance, index)
TEXTS={
 'MakeSell':(TTAS,'7F9C13A1',0x0001,0),'MakeMore':(TTAS,'7F9C13A1',0x0001,1),'CleanUp':(TTAS,'7F9C13A1',0x0001,2),
 'BuyLemonade':(TTAS,'7F9C13A1',0x0001,4),'SellLemonade':(TTAS,'7F9C13A1',0x0001,5),'Smash':(TTAS,'7F9C13A1',0x0001,6),
 'SetLemonadePrice':(TTAS,'7F9C13A1',0x0001,7),'Dispose':(TTAS,'7F9C13A1',0x0001,8),
 'MakeFresh':(TTAS,'7F9C13A1',0x0001,12),'MakeMoreFresh':(TTAS,'7F9C13A1',0x0001,13),
 'CantAffordCup':(STR,'7F9C13A1',0x012D,0),'CantAffordSupplies':(STR,'7F9C13A1',0x012D,1),'LemonadePriceTitle':(STR,'7F9C13A1',0x012D,2),'NoLemons':(STR,'7F9C13A1',0x012D,4),
 'AssignSellLemonade':(STR,'7F9C13A1',0x012E,10),
 'Drink':(TTAS,'7F3BAFBA',0x0080,0),
 'PurchaseSwedish':(STR,'7F21F23E',0x012E,16),'PurchaseAcupressure':(STR,'7F21F23E',0x012E,17),'PurchaseDeepTissue':(STR,'7F21F23E',0x012E,18),'PurchaseHotStone':(STR,'7F21F23E',0x012E,19),
 'LearnAcupressure':(STR,'7F21F23E',0x012E,20),'LearnDeepTissue':(STR,'7F21F23E',0x012E,21),'LearnHotStone':(STR,'7F21F23E',0x012E,22),
 'LearnFromAcupressure':(STR,'7F21F23E',0x012E,11),'LearnFromDeepTissue':(STR,'7F21F23E',0x012E,13),'LearnFromHotStone':(STR,'7F21F23E',0x012E,15),
 'AskSwedish':(STR,'7F21F23E',0x012E,3),'AskAcupressure':(STR,'7F21F23E',0x012E,5),'AskDeepTissue':(STR,'7F21F23E',0x012E,7),'AskHotStone':(STR,'7F21F23E',0x012E,9),
 'GiveSwedish':(STR,'7F21F23E',0x012E,24),'GiveAcupressure':(STR,'7F21F23E',0x012E,26),'GiveDeepTissue':(STR,'7F21F23E',0x012E,28),'GiveHotStone':(STR,'7F21F23E',0x012E,30),
 'SellSwedish':(STR,'7F21F23E',0x012E,32),'SellAcupressure':(STR,'7F21F23E',0x012E,34),'SellDeepTissue':(STR,'7F21F23E',0x012E,36),'SellHotStone':(STR,'7F21F23E',0x012E,38),
 'AssignMasseuse':(STR,'7F21F23E',0x012E,39),'LearnedMassage':(STR,'7F21F23E',0x012D,0),
 'MassagePriceTitle':(TTAS,'7F21F23E',0x0080,10),
 'MassageTableName':(CTSS,'7F21F23E',0x07D0,0),'MassageTableDescription':(CTSS,'7F21F23E',0x07D0,1),
 'LemonadeStandName':(CTSS,'7F9C13A1',0x07D0,0),'LemonadeStandDescription':(CTSS,'7F9C13A1',0x07D0,1),
 'LemonadeStandCrashedName':(CTSS,'7F9C13A1',0x07D0,0),'LemonadeStandCrashedDescription':(CTSS,'7F9C13A1',0x07D0,1),
 'TooExpensive':(STR,'7FEEB375',0x012D,0),'NotWorth':(STR,'7FEEB375',0x012D,1),'CantAffordMassage':(STR,'7F514EE5',0x012D,0),
}
# Catalog name/description (TS2 CTSS 0x07D0, entries 0/1) go to the OBJD Name/Description keys.
OBJECT_KEYS={'MassageTableName':('MassageTable','Name'),'MassageTableDescription':('MassageTable','Description'),
 'LemonadeStandName':('LemonadeStand','Name'),'LemonadeStandDescription':('LemonadeStand','Description'),
 # TS2's crashed stand lives in the stand's group (7F9C13A1) and shows its catalog strings.
 'LemonadeStandCrashedName':('LemonadeStandCrashed','Name'),'LemonadeStandCrashedDescription':('LemonadeStandCrashed','Description')}
GREEK={
 'LemonadeStandCrashedName':None,'LemonadeStandCrashedDescription':None,
 'MassageTableName':'Τραπέζι μασάζ «Απαλό και Τρυφερό»',
 'MassageTableDescription':'Έρχεται μια στιγμή στη ζωή όλων μας που το μόνο που θέλουμε είναι να ξαπλώσουμε μπρούμυτα σε ένα μαλακό τραπέζι και να νιώσουμε τα σταθερά χέρια ενός επαγγελματία μασέρ. Το τραπέζι μασάζ «Απαλό και Τρυφερό» κάνει αυτές τις στιγμές πραγματικότητα, με μια μαλακή, αφράτη επιφάνεια για να ξαπλώσεις και μια βολική τρύπα για το κεφάλι.',
 'LemonadeStandName':'Πάγκος λεμονάδας «Στύψ’ το!»',
 'LemonadeStandDescription':'Ήρθε η ώρα για λεμονάδα; Διψάνε οι γείτονές σου; Φωνάζουν για κάποιον με αυτό το μαγικό λεμονένιο άγγιγμα; Με τον πάγκο λεμονάδας «Στύψ’ το!» μπορείς να γίνεις ο ξινός τους σωτήρας. Από τη Ripco, κατασκευάστρια πρόχειρων κατασκευών για όλες τις ηλικίες.',
 'MakeSell':'Παρασκευή και πώληση λεμονάδας','MakeMore':'Παρασκευή περισσότερης λεμονάδας','CleanUp':'Καθάρισμα','BuyLemonade':'Αγορά λεμονάδας',
 'SellLemonade':'Πώληση λεμονάδας','Smash':'Σπάσ’ το!','SetLemonadePrice':'Ορισμός τιμής λεμονάδας','Dispose':'Απόρριψη',
 'MakeFresh':'Παρασκευή φρέσκιας λεμονάδας','MakeMoreFresh':'Παρασκευή περισσότερης φρέσκιας λεμονάδας',
 'CantAffordCup':'Ο/Η {0} δεν έχει αρκετά χρήματα για ένα ποτήρι λεμονάδα.','CantAffordSupplies':'Ο/Η {0} δεν έχει αρκετά χρήματα για τα υλικά της λεμονάδας.',
 'LemonadePriceTitle':'Ορισμός τιμής λεμονάδας','NoLemons':'Ο/Η {0} δεν έχει αρκετά λεμόνια για να φτιάξει φρέσκια λεμονάδα.',
 'AssignSellLemonade':'Ανάθεση πώλησης λεμονάδας.../{0}','Drink':'Πιες',
 'PurchaseSwedish':'Αγορά σουηδικού μασάζ (§{1})','PurchaseAcupressure':'Αγορά μασάζ βελονισμού (§{1})','PurchaseDeepTissue':'Αγορά μασάζ βαθιών ιστών (§{1})','PurchaseHotStone':'Αγορά μασάζ με καυτές πέτρες (§{1})',
 'LearnAcupressure':'Εκμάθηση μασάζ βελονισμού (§{1})','LearnDeepTissue':'Εκμάθηση μασάζ βαθιών ιστών (§{1})','LearnHotStone':'Εκμάθηση μασάζ με καυτές πέτρες (§{1})',
 'LearnFromAcupressure':'Εκμάθηση μασάζ.../Βελονισμός.../{0} (§{1})','LearnFromDeepTissue':'Εκμάθηση μασάζ.../Βαθιοί ιστοί.../{0} (§{1})','LearnFromHotStone':'Εκμάθηση μασάζ.../Καυτές πέτρες.../{0} (§{1})',
 'AskSwedish':'Ζήτα μασάζ.../Σουηδικό.../{0}','AskAcupressure':'Ζήτα μασάζ.../Βελονισμός.../{0}','AskDeepTissue':'Ζήτα μασάζ.../Βαθιοί ιστοί.../{0}','AskHotStone':'Ζήτα μασάζ.../Καυτές πέτρες.../{0}',
 'GiveSwedish':'Κάνε σουηδικό μασάζ σε.../{0}','GiveAcupressure':'Κάνε μασάζ βελονισμού σε.../{0}','GiveDeepTissue':'Κάνε μασάζ βαθιών ιστών σε.../{0}','GiveHotStone':'Κάνε μασάζ με καυτές πέτρες σε.../{0}',
 'SellSwedish':'Πούλησε σουηδικό μασάζ σε.../{0}','SellAcupressure':'Πούλησε μασάζ βελονισμού σε.../{0}','SellDeepTissue':'Πούλησε μασάζ βαθιών ιστών σε.../{0}','SellHotStone':'Πούλησε μασάζ με καυτές πέτρες σε.../{0}',
 'AssignMasseuse':'Ανάθεση μασέρ.../{0}',
 'LearnedMassage':'Συγχαρητήρια! Ο Σιμ σου έμαθε να κάνει έναν νέο τύπο μασάζ. Μπορεί να κάνει αυτό το μασάζ σε άλλους Σιμς αν αγοράσεις ένα τραπέζι μασάζ για το σπίτι σου!',
 'MassagePriceTitle':'Ορισμός τιμής',
 'TooExpensive':'Αλήθεια; Είναι πάρα πολλά σιμόλεον! Δεν μου φτάνουν. Λυπάμαι, αλλά θα πρέπει να πω όχι.',
 'NotWorth':'Δεν είμαι σίγουρος/η ότι αξίζει τόσα για μένα. Ίσως κάποια άλλη φορά, αλλά σήμερα δεν θα κάνω αυτό το δώρο στον εαυτό μου σε αυτή την τιμή. Ευχαριστώ!',
 'CantAffordMassage':'Ο/Η {0} δεν έχει αρκετά χρήματα γι’ αυτό!',
}
for _n in('Name','Description'):GREEK['LemonadeStandCrashed'+_n]=GREEK['LemonadeStand'+_n]
def tables(kind,group,instance):
 f=RAW/f'{kind:08X}_{group}_{instance:016X}.bin';raw=f.read_bytes();fmt,count=struct.unpack_from('<HH',raw,64);assert fmt==0xFFFD,f;pos=68;out=collections.defaultdict(list)
 for _ in range(count):
  lang=raw[pos];pos+=1;end=raw.index(0,pos);s=raw[pos:end].decode('utf8');pos=end+1;end=raw.index(0,pos);pos=end+1;out[lang].append(s)
 return out,hashlib.sha256(raw).hexdigest(),f.name
CASH=re.compile(r'(?:\$\s*)?\$Cash:0(?:\s*\$)?',re.I);ACTOR=re.compile(r'\$(?:Object|Me)',re.I)
def convert(text):
 t=CASH.sub('§{1}',text.strip());t=ACTOR.sub('{0}',t)
 assert '$'not in t,text;return t
ASSETS=O/'assets/manifest.json'
def key(name):
 if name in OBJECT_KEYS:
  label,field=OBJECT_KEYS[name];return next(o['keys'][field]for o in json.loads(ASSETS.read_text(encoding='utf8'))['objects']if o['label']==label)
 return fnv('Elanvr.OFB0370.MassageLemonade.'+name)
def main():
 OUT.mkdir(parents=True,exist_ok=True);locales=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales'];records=[];values=collections.defaultdict(dict)
 for name,(kind,group,instance,index)in TEXTS.items():
  data,digest,file=tables(kind,group,instance);english=convert(data[1][index]);rec=dict(name=name,key=f'{key(name):016X}',source=file,index=index,source_sha256=digest,en=english,languages={})
  for loc in locales:
   code=loc['locale'];lang=loc['ts2_language']
   if lang is None:text=GREEK[name];rec['languages'][code]='authored'
   else:
    row=data.get(lang,[]);text=convert(row[index])if index<len(row)and row[index].strip()else None
    if text is None:text=english;rec['languages'][code]='original-english-fallback'
    else:rec['languages'][code]='original'
   placeholders=set(re.findall(r'\{\d\}',text));assert placeholders<=set(re.findall(r'\{\d\}',english))|{'{0}','{1}'},(name,code,text)
   assert placeholders==set(re.findall(r'\{\d\}',english)),(name,code,text,english)
   values[code][key(name)]=text
  records.append(rec)
 root=fnv('Elanvr.OFB0370.MassageLemonade.Strings')&0x00ffffffffffffff;resources=[]
 for loc in locales:
  code=loc['locale'];raw=write_table(values[code]);assert read_table(raw)==values[code];target=OUT/('MassageLemonade_'+code+'.stbl');target.write_bytes(raw)
  stbl=loc['stbl'];stbl=int(stbl,16)if isinstance(stbl,str)else stbl
  resources.append(dict(type=0x220557da,group=0,instance=(stbl<<56)|root,file=target.name,sha256=hashlib.sha256(raw).hexdigest(),locale=code,entries=len(values[code])))
 fallbacks=[(r['name'],c)for r in records for c,v in r['languages'].items()if v=='original-english-fallback']
 cs=['// Generated by tools/build_massage_lemonade_localization_0370.py: original TS2 strings, private STBL keys.','namespace Elanvr.OpenForBusiness','{',' internal static class MassageLemonadeText',' {']
 for r in records:
  if r['name']in OBJECT_KEYS:continue
  cs.append(f'  internal const ulong {r["name"]}=0x{r["key"]}UL; // {r["en"]}'.replace('\n',' '))
 cs+=['  internal static string Text(ulong key,params object[] args){string value=Sims3.SimIFace.StringTable.GetLocalizedString(key)??string.Empty;return args==null||args.Length==0?value:string.Format(System.Globalization.CultureInfo.InvariantCulture,value,args);}',
  '  // TS2 menu text "A.../B.../Name": path entries before the last slash, interaction name after it.',
  '  internal static string Leaf(string text){int i=text.LastIndexOf(\'/\');return i<0?text:text.Substring(i+1);}',
  '  internal static string[] Path(string text){int i=text.LastIndexOf(\'/\');return i<0?new string[0]:text.Substring(0,i).Split(\'/\');}',' }','}','']
 target=B/'modules/services/massage_lemonade/MassageLemonadeText.cs';target.parent.mkdir(parents=True,exist_ok=True)
 text='\n'.join(cs)
 if not target.exists()or target.read_text(encoding='utf8')!=text:
  if target.exists():
   with open(target,'r+',encoding='utf8',newline='')as f:f.seek(0);f.write(text);f.truncate() # in place: keeps the src hardlink
  else:target.write_text(text,encoding='utf8',newline='')
 json.dump(dict(version='0.37.0',resources=resources,records=records,authored_greek=GREEK,english_fallbacks=fallbacks,baseline_tables_changed=False),open(OUT/'manifest.json','w',encoding='utf8'),ensure_ascii=False,indent=1)
 print('strings',len(records),'locales',len(resources),'english fallbacks',len(fallbacks),fallbacks[:10])
if __name__=='__main__':main()
