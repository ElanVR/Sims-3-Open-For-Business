"""Collect supplied original exports and localized toy commands for 0.35.1."""

import json
from pathlib import Path
import sys
import hashlib
import struct
import subprocess

ROOT = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(ROOT), str(ROOT / 'tools')]
from package_mod import fnv
from workbench_text_0350 import decode_table
from build_localization_stbl_0300 import read_table, write_table
from research_workbenches_0350 import O, dump

OUT = O / 'original_release_0351'
FOLDERS = ['assets','accessories','food_assets','animations','product_poses','robot_motion',
           'munchie_motion','robot_repair_motion','servo_motion','remote_pound_motion',
           'toy_motion','use_tuning','servo_cas','localization','food_localization','original_use_0351']


def main():
    OUT.mkdir(exist_ok=True)
    locales = json.loads((ROOT/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales']
    raw = O/'research/original/raw/EP3'
    tables = {}
    for name,group in [('Robot','7F15FF26'),('Brick','7FDDC673'),('Jack','7FE1FE8A'),('Kite','7FEF86EB'),('Sprinkler','7F05E901')]:
        path = raw/('54544173_'+group+'_0000000000000001.bin')
        tables[name] = decode_table(path.read_bytes())['strings']
    commands = {
        'Play': ('Robot',0,'Παίξε'), 'Repair': ('Robot',1,'Επισκευή'),
        'Practice': ('Brick',1,'Εκμάθηση κόλπου'), 'Show': ('Brick',2,'Επίδειξη κόλπου'),
        'Watch': ('Brick',3,'Παρακολούθηση κόλπου'), 'Jack': ('Jack',0,'Γύρισε τη μανιβέλα'),
        'Kite': ('Kite',0,'Πέταξε χαρταετό'), 'Sprinkler': ('Sprinkler',0,'Παιχνίδι με νερό'),
    }
    resources=[]
    for folder in FOLDERS:
        manifest=json.loads((O/folder/'manifest.json').read_text(encoding='utf8'))
        for row in manifest['resources']:
            path=O/folder/row['file']
            assert hashlib.sha256(path.read_bytes()).hexdigest()==row['sha256'],path
            resources.append(dict(row,file=str(path)))
    models=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects']
    aliases=[]
    for label,source in [('WorkbenchToyRobotHand','CraftToyRobot'),('WorkbenchKiteHand','CraftKite'),('WorkbenchKiteHandEvil','CraftKiteEvil')]:
        donor=next(model for model in models if model['label']==source)['keys']
        keys={field:fnv('Elanvr.OFB0351.Prop.'+label+'.'+field) for field in ('OBJD','OBJK')}
        native=ROOT/'research/clothing/native'
        subprocess.run([str(ROOT/'build/object_tools/CommercialCatalogTool.exe'),str(native/'Dresser.objd'),str(native/'Dresser.objk'),
            str(OUT/label),label,f"{donor['Name']:016X}",f"{donor['Description']:016X}",f"{keys['OBJK']:016X}",'0',
            f"{donor['Model']:016X}",'BusinessAnimationProp','floor','hidden'],check=True)
        for ext,kind in [('objd',0x319e4f1d),('objk',0x02dc343f)]:
            path=OUT/(label+'.'+ext)
            resources.append(dict(type=kind,group=0,instance=keys[ext.upper()],file=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
        aliases.append((fnv('OFB_'+label),keys['OBJD']))
    alias_file=OUT/'ToyProps.ngmp'
    alias_file.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',*pair) for pair in aliases))
    resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OFB0351.OriginalToyProps'),file=str(alias_file),sha256=hashlib.sha256(alias_file.read_bytes()).hexdigest()))
    for locale in locales:
        name=locale['locale']
        fallback=read_table((O/'authored/text'/(name+'.stbl')).read_bytes())
        values={key:fallback[key] for key in (0xEB4D5E1E13F37120,0x18EF0636A0D1EC11)}
        language=str(locale['ts2_language'])
        for label,(table,index,greek) in commands.items():
            if name=='el-GR': text=greek
            else:
                rows=tables[table].get(language)
                if rows is None and name=='en-GB': rows=tables[table]['1']
                assert rows is not None and len(rows)>index,(name,table,index)
                text=rows[index]
            assert text.strip() and '\ufffd' not in text,(name,label)
            values[fnv('Elanvr.OFB0350.Play.'+label)]=text
        target=OUT/(name+'.stbl')
        target.write_bytes(write_table(values))
        number=int(locale['stbl'],16) if isinstance(locale['stbl'],str) else locale['stbl']
        instance=(number<<56)|(fnv('Elanvr.OFB0351.ToyCommands')&0xffffffffffffff)
        resources.append(dict(type=0x220557da,group=0,instance=instance,file=str(target),sha256=hashlib.sha256(target.read_bytes()).hexdigest()))
    keys=[(r['type'],r['group'],r['instance']) for r in resources]
    assert len(keys)==len(set(keys))
    dump(OUT/'manifest.json',dict(version='0.35.1',resources=resources,source_folders=FOLDERS,native_game_executed=False))
    print(len(resources),'original resource exports collected')


if __name__=='__main__':
    main()
