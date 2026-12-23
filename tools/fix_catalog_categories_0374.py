"""0.37.4: buy-mode categories of every visible object of the mod (user request, 5/12/2026).

Before: 38 of the 41 visible objects sat in the Bedroom room with the generic
Decor/Misc function, because tools/CommercialCatalogTool.cs always wrote
Room=Bedroom and Decor/Misc for 'catalog'.

Now each object takes the sort of its TS2 original (objects.package of the
latest pack that ships it, SP7 for the OFB objects; OBJD fields 0x27 room, 0x28
function and 0x5E function sub-sort), mapped to the TS3 catalog flags the way
TS3 sorts its own equivalents (FullBuild0, Ambitions, Late Night, Pets,
Island Paradise OBJDs):

  TS2 room                    -> TS3 room
  Kitchen/Bedroom/Bathroom/Living/Outside/Dining/Study/Kids -> the same (Kids = Nursery)
  none (community lots only)  -> none: only in Buy by Function, as TS3 does with
                                 its own shop objects (consignment shelves, store signs)
  Misc (no TS3 equivalent)    -> the TS3 room of the native equivalent (approved
                                 by the user, 5/12/2026): Living+Misc shelves ->
                                 Living+Study (bookshelves), lemonade -> Nursery+Outside
                                 (bake sale table), pet displays -> Nursery (pet items),
                                 ticket machine -> Living (arcades), massage table and
                                 makeover station -> Bathroom, cash register -> Study.
  TS2 function/sub-sort       -> TS3 function/sub-category
  Surfaces/Counters           -> Surfaces/Counters
  Surfaces/Business displays  -> Surfaces/Displays (as the Late Night pedestals)
  Surfaces/Misc               -> Surfaces/Misc
  Seating/Misc                -> Comfort/Misc
  Appliances/Cooking, Large   -> Appliances/Large (stoves, dishwashers, fridges)
  Electronics/Misc            -> Electronics/Misc
  Decorative/Misc             -> Decor/Misc
  Hobbies/Misc (crafting)     -> Entertainment/Hobbies & Skills (as the TS3 workbenches)
  Hobbies/Recreation          -> Entertainment/Misc
  General/Children            -> Kids/Misc (as the bake sale table)
  General/Pets                -> Pets/Cats or Dogs
  General/Misc clothing racks -> Storage/Misc (as the TS3 consignment shelves)
  General/Misc fitting booths -> Storage/Dressers (where TS3 changes outfits)
  General host podium         -> Surfaces/Misc

A room is only browsable through a room sub-category button of its tab (BuyController
GetByRoomButtonMatchingProduct, bench 20261205_130046): every object with a room
gets a sub-category that its tab offers (bench 20261205_141551: Decoracion > Varios only
exists in Dining and Study; the Bedroom offers End Tables, the Bathroom Accents). The
Living tab never resolves its End Tables button (0x07C12009, bench 20261205_142726), so
the Living+Misc shelves also take Study > Bookshelves: the Misc half goes where TS3 puts
its native equivalent (approved rule; the Late Night pedestals also list Study).

Only the four category fields change: s3pi rewrites the 41 OBJDs of 0.37.3
byte-identically, and every other field of each OBJD is compared after the edit.
Reads the installed 0.37.3 package (never written) and stages the replacement
OBJDs in D:/TS3_Modding_Build/OFB/catalog_categories_0_37_4 with a manifest.
"""
from pathlib import Path
import sys,re,json,hashlib,subprocess,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index,read_resource
PKG=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
PKG_SHA='2e6db6c571f4'
OUT=Path('D:/TS3_Modding_Build/OFB/catalog_categories_0_37_4');OBJD=0x319E4F1D
S3PI=Path('D:/TS3_Modding_Build/OFB/booth_orientation_0_26_7')
ENUMS=B/'research/object_clone/ObjectCatalogResource.cs'
LIVING_DISPLAY=('Living|Study','EndTables|Bookshelves','Surfaces','SurfacesDisplays')
# instance: (TS2 source "pack group: name; room / function / sub-sort", TS3 room, room sub, function, function sub)
TABLE={
 0x76D39540C420C868:('SP7 7F1E761F Show My Ride display; none / Surfaces / Misc','','','Surfaces','SurfacesMisc'),
 0x835C74CFB56E28DB:('SP7 7FE4C91E Electrono-Ticket Machine; Misc / Electronics / Misc','Living','VideoGames','Electronics','ElectronicsMisc'),
 0x87EABBDBE7263EE7:('SP7 7F5D4939 Floral Workstation; Study / Hobbies / Misc','Study','HobbiesSkills','Entertainment','EntertainmentHobbiesSkills'),
 0x882E3C34F0ADAB90:('EP3+ 7F9C13A1 Lemonade Stand; Misc / General / Children','Nursery|Outside','EatingOut|Toys','Kids','KidsMisc'),
 0x9930B4B2705DA8CB:('SP7 7FAC20D8 Produce Market Shingle; Outside+Misc / Decorative / Misc','Outside','LawnDecor','Decor','DecorMisc'),
 0x995D9FDEBD1690B5:('SP7 7FD73C8F Ug-No-More Makeover Station; Misc / Seating / Misc','Bathroom','Mirrors','Comfort','ComfortMisc'),
 0x9A018CEE51A28766:('SP7 7FA2B7B0 "Wear\'s the Sale?" Shop Sign; Outside+Misc / Decorative / Misc','Outside','LawnDecor','Decor','DecorMisc'),
 0xB0AD40D787552ECB:('SP7 7F5D8723 Magisplay Tray; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xB907F9DFD41E37AE:('EP6+ 7F21F23E Soft\'n\'Tender Massage Table; Misc / Hobbies / Recreation','Bathroom','Accents','Entertainment','EntertainmentMisc'),
 0xC6F0050151FC7B2A:('SP7 7F380FCE Robot Crafting Station; Study / Hobbies / Misc','Study','HobbiesSkills','Entertainment','EntertainmentHobbiesSkills'),
 0xD5014D35FD0C354A:('SP7 7FF12AA5 Crazy Fun Toybench; Study / Hobbies / Misc','Study','HobbiesSkills','Entertainment','EntertainmentHobbiesSkills'),
 0xF0DD5A40126BC0A8:('SP7 7F7EC936 SimCity SynapseSnapper Industrial Sign; Outside+Misc / Decorative / Misc','Outside','LawnDecor','Decor','DecorMisc'),
 0x16C069EE5AF6AB51:('SP7 7F9EACC0 Cat-Crazy Pet Display; Misc / General / Pets','Nursery','PetEssentials','Pets','PetsCats'),
 0xD71A2486CC90E18F:('SP7 7F3B5391 Doggonit Pet Display; Misc / General / Pets','Nursery','PetEssentials','Pets','PetsDogs'),
 0x5C752135784E3D00:('SP7 7F8157FB Exceptionally Expensive Clothing Collator; none / General / Misc','','','Storage','StorageMisc'),
 0x642CAF73AFC35DC3:('SP7 7FA739E2 Old Fashioned Change Room; none / General / Misc','','','Storage','StorageDressers'),
 0x8ABFC95284CD1B94:('SP7 7FA267EF SimSentry Clothing Booth; none / General / Misc','','','Storage','StorageDressers'),
 0x989B2F9797586185:('SP7 7F78DB89 ClothesHorse Display Rack; none / General / Misc','','','Storage','StorageMisc'),
 0xD494A2434108B00F:('SP7 7FAB1298 Empress\'s New Clothes Rack; none / General / Misc','','','Storage','StorageMisc'),
 0xD7101B81F3F76088:('SP7 7F66753A The Great Dress Rack; none / General / Misc','','','Storage','StorageMisc'),
 0x001CEDFF9491A0F1:('SP7 7F756FE4 Roedisplay Convex Corner; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0x12844A795B5E3D92:('SP7 7F6399C8 Old Boys Club Commercial Counter; none / Surfaces / Counters','','','Surfaces','SurfacesCounters'),
 0x13993FB9F77B9468:('SP7 7FC873CA VeggiStuf Produce Bin; none / Appliances / Large','','','Appliances','AppliancesLarge'),
 0x2B7456FF2CF04CDF:('SP7 7FC57232 "Food Shrine" Commercial Display Freezer; none / Appliances / Large','','','Appliances','AppliancesLarge'),
 0x592B3C14A105E40D:('SP7 7FA1593E "Food Temple" Commercial Display Freezer; none / Appliances / Large','','','Appliances','AppliancesLarge'),
 0x606B38CF0795C54E:('SP7 7FCC98D9 Squat Pedestal; Bedroom+Living / Surfaces / Business','Living|Bedroom','EndTables','Surfaces','SurfacesDisplays'),
 0x6F3687C3379739F3:('SP7 7FD2DC4E CounterRevolution Commercial Counter; none / Surfaces / Counters','','','Surfaces','SurfacesCounters'),
 0x8280E496DBB7DAC8:('SP7 7F83B6BD Roedisplay; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0x869450294DC4E167:('SP7 7F2614E5 Stock-n-Stack Cube; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xB364C9DA9ED65730:('SP7 7FA981B1 Just Shelves; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xBC04B514DB92531F:('SP7 7FE6AFD5 Quick Display by Sims Club Merchandise; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xD5776B613C30B617:('SP7 7F95EEB0 GazeEase "Stow \'N\' Show" Produce Bin; none / Appliances / Large','','','Appliances','AppliancesLarge'),
 0xD819D1FC3B5DF808:('SP7 7FE40CF2 Just More Corner Shelves; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xE6B9B62C776E6C61:('SP7 7FAD69DD Decra-Chill Display; Dining+Misc / Surfaces / Business','Dining','MiscDecor','Surfaces','SurfacesDisplays'),
 0xE80FE87DF7A5D7C9:('SP7 7F30FBAC Just Corner Shelves; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0xEF019F9ABC8ECB7C:('SP7 7F1CBCF8 Imperial Plumbing Pole-Air Freezer Bin; none / Appliances / Large','','','Appliances','AppliancesLarge'),
 0xF257CFD4542F3CD0:('SP7 7F9F2556 Roedisplay Concave Corner; Living+Misc / Surfaces / Business',)+LIVING_DISPLAY,
 0x508CDBFFD6146595:('SP7 7F38AAD5 "Gastronomique" Restaurant Podium; none / General','','','Surfaces','SurfacesMisc'),
 0x47C8C3595105F71E:('SP7 7F2B8FB4 Tempest Cooktop (restaurant stove); none / Appliances / Cooking','','','Appliances','AppliancesLarge'),
 0x6CE7931D3AFF64DF:('SP7 7F170050 Open/Closed Sign of War and Commerce; Bedroom+Living+Dining+Study / Decorative / Misc','Living|Dining|Bedroom|Study','MiscDecor','Decor','DecorMisc'),
 0xCA216BABA0CF1E4D:('SP7 7F2C536A Llamark Electronic Cash Register; Misc / Electronics / Misc','Study','MiscDecor','Electronics','ElectronicsMisc'),
}
def sha(b):return hashlib.sha256(b).hexdigest()
def enum(name):
 src=ENUMS.read_text(encoding='utf8');m=re.search(r'enum '+name+r'\s*:\s*\w+\s*\{(.*?)\}',src,re.S)
 return {k:int(v,16) for k,v in re.findall(r'^\s*(\w+)\s*=\s*(0x[0-9A-Fa-f]+)',m.group(1),re.M)}
E={n:enum(n) for n in('RoomCategory','RoomSubCategory','FunctionCategory','FunctionSubCategory')}
def value(kind,names):
 v=0
 for n in filter(None,names.split('|')):v|=E[kind][n]
 return v
PS=r'''
param($Dir,$Jobs,$Report)
foreach($n in 's3pi.Interfaces','s3pi.Helpers','System.Custom','s3pi.CatalogResource'){ [void][Reflection.Assembly]::LoadFrom((Join-Path $Dir "$n.dll")) }
$CAT=@('RoomCategoryFlags','RoomSubCategoryFlags','FunctionCategoryFlags','FunctionSubCategoryFlags')
function Fields($r){$h=[ordered]@{};foreach($f in $r.ContentFields){if($CAT -contains $f -or $f -eq 'AsBytes' -or $f -eq 'Stream' -or $f -eq 'Value'){continue};$v=$r[$f].Value;if($v -is [CatalogResource.CatalogResourceTGIBlockList] -or $v -is [System.Collections.IEnumerable] -and -not ($v -is [string])){$h[$f]=(($v|ForEach-Object{"$_"}) -join ';')}else{$h[$f]="$v"}};$h['CommonBlock']=$r.CommonBlock.Value;$h}
$out=@()
foreach($j in (Get-Content $Jobs -Raw|ConvertFrom-Json)){
 $b=[IO.File]::ReadAllBytes($j.src);$r=New-Object CatalogResource.ObjectCatalogResource(1,(New-Object IO.MemoryStream(,$b)))
 if([Convert]::ToBase64String($r.AsBytes) -ne [Convert]::ToBase64String($b)){throw "round trip differs: $($j.src)"}
 $before=Fields $r
 $old=@([Convert]::ToUInt64($r.RoomCategoryFlags),[Convert]::ToUInt64($r.RoomSubCategoryFlags),[Convert]::ToUInt64($r.FunctionCategoryFlags),[Convert]::ToUInt64($r.FunctionSubCategoryFlags))
 $r.RoomCategoryFlags=[Enum]::ToObject($r.RoomCategoryFlags.GetType(),[uint32]$j.room)
 $r.RoomSubCategoryFlags=[Enum]::ToObject($r.RoomSubCategoryFlags.GetType(),[uint64]$j.roomsub)
 $r.FunctionCategoryFlags=[Enum]::ToObject($r.FunctionCategoryFlags.GetType(),[uint32]$j.func)
 $r.FunctionSubCategoryFlags=[Enum]::ToObject($r.FunctionSubCategoryFlags.GetType(),[uint64]$j.funcsub)
 $nb=$r.AsBytes;[IO.File]::WriteAllBytes($j.dst,$nb)
 $back=New-Object CatalogResource.ObjectCatalogResource(1,(New-Object IO.MemoryStream(,$nb)));$after=Fields $back
 $changed=@();foreach($k in $before.Keys){if($before[$k] -ne $after[$k]){$changed+=$k}}
 $new=@([Convert]::ToUInt64($back.RoomCategoryFlags),[Convert]::ToUInt64($back.RoomSubCategoryFlags),[Convert]::ToUInt64($back.FunctionCategoryFlags),[Convert]::ToUInt64($back.FunctionSubCategoryFlags))
 $out+=[pscustomobject]@{src=$j.src;old=($old -join ',');new=($new -join ',');other_fields=$before.Count;other_changed=($changed -join ',');len_old=$b.Length;len_new=$nb.Length}
}
$out|ConvertTo-Json -Depth 4|Set-Content -Encoding utf8 $Report
'''
def main():
 assert sha(PKG.read_bytes()).startswith(PKG_SHA),'installed package is not 0.37.3'
 work=OUT/'work';shutil.rmtree(work,ignore_errors=True);(work/'src').mkdir(parents=True);(OUT/'objd').mkdir(parents=True,exist_ok=True)
 found={};jobs=[]
 for e in read_index(PKG):
  if e[0]==OBJD and e[2] in TABLE:
   assert (e[1]==0x48000000)==(e[2] in(0x16C069EE5AF6AB51,0xD71A2486CC90E18F)),e[:3]
   raw=read_resource(PKG,e);name=f'{e[0]:08X}_{e[1]:08X}_{e[2]:016X}.objd';(work/'src'/name).write_bytes(raw);found[e[2]]=(e,raw,name)
   t=TABLE[e[2]];jobs.append(dict(src=str(work/'src'/name),dst=str(OUT/'objd'/name),room=value('RoomCategory',t[1]),roomsub=value('RoomSubCategory',t[2]),func=value('FunctionCategory',t[3]),funcsub=value('FunctionSubCategory',t[4])))
 assert set(found)==set(TABLE),set(TABLE)^set(found)
 (work/'jobs.json').write_text(json.dumps(jobs),encoding='utf8');(work/'patch.ps1').write_text(PS,encoding='utf8')
 subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File',str(work/'patch.ps1'),'-Dir',str(S3PI),'-Jobs',str(work/'jobs.json'),'-Report',str(work/'report.json')],check=True)
 report={Path(r['src']).name:r for r in json.loads((work/'report.json').read_text(encoding='utf-8-sig'))}
 rows=[]
 for inst,(e,raw,name) in sorted(found.items(),key=lambda x:x[1][2]):
  r=report[name];job=next(j for j in jobs if j['src'].endswith(name));t=TABLE[inst]
  assert r['other_changed']=='' and r['other_fields']>=20,(name,r)
  assert r['new']==f"{job['room']},{job['roomsub']},{job['func']},{job['funcsub']}",(name,r)
  new=(OUT/'objd'/name).read_bytes();assert len(new)==len(raw)==r['len_new']
  diff=[i for i,(a,b) in enumerate(zip(raw,new)) if a!=b]
  rows.append(dict(name=t[0],file='objd/'+name,type=e[0],group=e[1],instance=e[2],sha256=sha(new),replaces_sha256=sha(raw),
   old_flags=r['old'],new_flags=r['new'],ts2=t[0],ts3=dict(room=t[1] or 'none',room_sub=t[2] or 'none',function=t[3],function_sub=t[4]),bytes_changed=len(diff),changed=r['old']!=r['new']))
 man=dict(version='0.37.4',source_package=str(PKG),source_sha256_prefix=PKG_SHA,resources=rows,native_game_executed=False,
  method='s3pi ObjectCatalogResource: only Room/RoomSub/Function/FunctionSub flags set; every other OBJD field compared after the edit; byte-identical round trip checked first')
 (OUT/'manifest.json').write_text(json.dumps(man,indent=1,ensure_ascii=False)+'\n',encoding='utf8')
 print('PASS categories:',sum(r['changed']for r in rows),'of',len(rows),'OBJDs changed; other OBJD fields identical; max bytes changed',max(r['bytes_changed']for r in rows))
if __name__=='__main__':main()
