"""Exercise corrected export entry points in an isolated new staging folder."""
from pathlib import Path
import json,sys,subprocess,numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_commercial_objects as c
import build_shop_fixtures as f
from animation_retarget import rotate,COORDINATES
from build_orientation_0_21_5 import O
from native_animation_slots import read_slots
from verify_orientation_0_21_5 import readrig,rigworld
OUT=O/'factory_check';OUT.mkdir(exist_ok=True)

def configure(original):
    c.O=OUT;c.clothing.O=OUT;c.materials.O=OUT;f.O=OUT;c.materials.original=original;c.trade.original=original
    c.materials.texture=lambda n:c.trade.texture(n)

def main():
    deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']
    c.clothing.compile_tool('CommercialMeshTool',deps)
    original_axis=np.array(c.clothing.AXIS);configure(c.original)
    route=c.route('RoutingSlot_0','transformBone',(0,0,-.35))
    machine=c.build('FactoryTicket','bandatron_cres',[('bandatron_root_rot_gmdc','root_rot',{'glass':'bandatron_glass_lit'},['glass','surfacemetal','surface'])],'TicketMachine','Test','Test',499,radius=.1,routes=[route])
    wall=c.build('FactoryProduceSign','signGrocery_cres',[('signGrocery_tslocator_gmdc','root_rot',{},None)],'ProduceMarketSign','Test','Test',99,wall=True,radius=0)
    awning=next(o for o in json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text())['objects']if o['label'].startswith('Awning')and o['piece']=='Tile')
    stem=awning['style']+awning['piece'];c.build('FactoryAwning',stem+'_cres',[(stem+'_tslocator_gmdc','root_rot',{},None)],'CommercialAwning','Test','Test',50,unskinned=True)
    assert np.allclose(c.clothing.AXIS,original_axis),'Commercial exporter leaked its axis to clothing'
    c.BY=f.BY;configure(f.original)
    fixtures=[]
    fixtures.append(f.build('FactoryDecra','displayCaseRefrigerator','displayCaseRefrigerator_root_rot_gmdc','root_rot','RefrigeratedDisplay','Test',800,tray='displaySlotsRefrigerator',refrigerated=True))
    fixtures.append(f.build('FactoryCounter','counterCommercialClubCorner','counterCommercialClubCorner_root_rot_gmdc','root_rot','ClubShopCounter','Test',710,counter=True))
    assert np.allclose(c.clothing.AXIS,original_axis),'Fixture exporter leaked its axis to clothing'
    slot=read_slots((OUT/'FactoryTicket.rslt').read_bytes())[0]
    assert np.allclose(slot['matrix'][:,3],[0,0,-.35])and np.allclose(slot['matrix'][:,:3],np.eye(3))
    checked=0
    for label,cres,original in [('FactoryTicket','bandatron',c.original),('FactoryDecra','displayCaseRefrigerator',f.original),('FactoryCounter','counterCommercialClubCorner',f.original)]:
        # Ticket original belongs to the commercial dataset, not f.BY.
        if label=='FactoryTicket':
            source=next(o for o in json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text())['objects']if o['label']=='TicketMachine')['mesh_sources'][0]['file']
            source_cres=B/'research/commercial_objects/assets'/next(r['file']for r in json.loads((B/'research/commercial_objects/assets/assets.json').read_text())if r['name'].lower()=='bandatron_cres')
        else:source_cres=original(cres+'_cres')
        s,_=c.trade.skeleton(source_cres);want=s.world(s.bind());actual=rigworld(readrig(OUT/(label+'.rig')))
        for name,(p,q)in want.items():assert np.allclose(actual[name][0],rotate(COORDINATES,p),atol=1e-5);checked+=1
    patches=json.loads((O/'manifest.json').read_text());rows=patches['resources']+patches['invariant_resources'];vertices=0
    for factory,original in [('FactoryTicket','TicketMachine'),('FactoryProduceSign','ProduceMarketSign'),('FactoryAwning',awning['label']),('FactoryDecra','DecraChill'),('FactoryCounter','ClubCounterCorner')]:
        row=next(r for r in rows if r['label']==original and r['type']==0x01661233)
        both=[json.loads(subprocess.check_output([str(B/'build/object_tools/CommercialMeshTool.exe'),'geometry',str(path)],text=True))for path in [OUT/(factory+'.modl'),O/row['file']]]
        assert len(both[0])==len(both[1]),factory
        for a,z in zip(*both):
            pa=np.array([v['position']for v in a['vertices']]);pz=np.array([v['position']for v in z['vertices']]);assert pa.shape==pz.shape
            assert np.max(np.abs(pa-pz))<.0003,(factory,float(np.max(np.abs(pa-pz))))
            vertices+=len(pa)
    report=dict(status='PASS',fresh_export_cases=5,original_bone_positions=checked,fresh_vertices_matching_verified_overlay=vertices,clothing_axis_restored=True,original_snapshots_overwritten=False,game_executed=False)
    (OUT/'result.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

if __name__=='__main__':main()
