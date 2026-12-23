"""Preserve the motions/appearance already approved while fixing prop playback.

Compare final serialized resources with previous delivered DBPF packages,
independently of the converters. This does not execute the game.
"""
import hashlib,json,sys
from pathlib import Path
from dbpf import read_index,read_resource

BASE=Path(__file__).resolve().parents[1]
ROOT=BASE.parents[1]
PREVIOUS=ROOT/'outputs/Abren_Negocios_TS3_0.10.2/Elanvr_OpenForBusiness_TS3.package'
CARRY=Path('D:/TS3_Modding_Backups/OFB_0.9.6_a_0.10.0_20261009_110711/Elanvr_OpenForBusiness_TS3_0.9.6.package')

def main():
    previous={e[:3]:e for e in read_index(PREVIOUS)}
    carry={e[:3]:e for e in read_index(CARRY)}
    verified={};counts=dict(body_clips=0,carry_resources=0,textures=0)
    sets=[('local_ts3_trade_animations','clips',PREVIOUS,previous,'body_clips'),
          ('local_ts3_animations','resources',CARRY,carry,'carry_resources'),
          ('local_ts3_trade_objects','resources',PREVIOUS,previous,'textures')]
    for folder,field,package,index,label in sets:
        manifest=json.loads((BASE/folder/'manifest.json').read_text(encoding='utf8'))
        for record in manifest[field]:
            if label=='body_clips' and not record.get('hand_goals_retargeted'):continue
            if label=='textures' and record['type']!=0x00B2D882:continue
            key=record['type'],record['group'],record['instance']
            actual=(BASE/folder/record['file']).read_bytes()
            assert key in index,'Previous resource missing: '+record['file']
            assert actual==read_resource(package,index[key]),'Approved resource changed: '+record['file']
            verified[folder+'/'+record['file']]=hashlib.sha256(actual).hexdigest()
            counts[label]+=1
    assert counts['body_clips']>20 and counts['carry_resources']==6 and counts['textures']==4,counts
    report=dict(**counts,verified_sha256=verified,previous_package_sha256=hashlib.sha256(PREVIOUS.read_bytes()).hexdigest(),
                approved_carry_package_sha256=hashlib.sha256(CARRY.read_bytes()).hexdigest(),in_game_tested=False)
    (BASE/'build/trade_regression_report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(counts,indent=2))

if __name__=='__main__':main()
