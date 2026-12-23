"""Read back weighted meshes, inverse binds, explicit Jazz and packed CLIPs.
Offline structural/contact gates; never substitutes for a TS3 runtime test.
"""
import io,json,math,hashlib,struct,subprocess
import numpy as np
from pathlib import Path
from animation_retarget import BASE,Skeleton,unit,rotate,multiply,inverse
from build_trade_objects import D,original,skeleton,axes,texture,register_atlas
from verify_register_material import verify as verify_register_material
from verify_trade_object_capabilities import verify as verify_object_capabilities
from build_business_animations import rcol_chunks
from clip_verify import read_clip
from s3py.animation import ClipResource
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32

def verify_mesh(mesh,group,label,lod,obj,bind,byhash,check,summaries):
    original_points=np.array([rotate(axes(label),np.array(v))for v in group['vertices']]);original_uv=np.array(group['uv'])
    metal='metal'in group['name'].lower()
    check(mesh['shader']==('SolidPhong'if metal else'Phong'),'native shader matches original material subset')
    if metal:check(not any(p['field']=='DiffuseMap'for p in mesh['parameters']),'untextured original metal cannot sample paper atlas')
    check(len(mesh['vertices'])==len(original_points),'no lost original vertices')
    check(np.max(np.abs(np.array([v['uv'][0]for v in mesh['vertices']])-original_uv))<=mesh['uv_scale']*1.1,'actual packed atlas UVs preserved, including repeating coordinates')
    skin={b['hash']:np.array(b['matrix']).reshape(4,3)for b in mesh['skin_bones']};check(mesh['joints']==[b['hash']for b in obj['palette']],'original joint palette retained')
    for b in obj['palette']:check(np.allclose(skin[b['hash']].reshape(-1),b['inverse'],atol=2e-6),'inverse bind serialized with correct matrix component order')
    maximum=0.;draw_vertices=0
    for index,v in enumerate(mesh['vertices']):
        p=np.array(v['position']);check(np.linalg.norm(p-original_points[index])<3e-5,'original position conversion');check(abs(sum(v['blend_weights'])-1)<1e-5,'normalized skin weights')
        deformed=np.zeros(3)
        for j,w in zip(v['blend_indices'],v['blend_weights']):
            if w==0:continue
            check(j<len(mesh['joints']),'vertex joint inside palette');h=mesh['joints'][j];matrix=skin[h];local=p@matrix[:3]+matrix[3];bp,bq=bind[byhash[h]];deformed+=w*(bp+rotate(bq,local))
            if byhash[h]=='drawer_trans':draw_vertices+=1
        maximum=max(maximum,float(np.linalg.norm(deformed-p)));check(np.linalg.norm(deformed-p)<3e-6,'skin bind pose preserves original geometry')
    if label=='Register':check(draw_vertices>0,'drawer retains its original weighted vertices')
    check(all(0<=i<len(mesh['vertices'])for i in mesh['indices']),'all triangle indices in bounds')
    summaries.append(dict(object=label,lod=lod,subset=group['name'],vertices=len(mesh['vertices']),max_bind_error_m=maximum))

def main():
    checks=0;O=BASE/'local_ts3_trade_objects';A=BASE/'local_ts3_trade_animations'
    objects=json.loads((O/'manifest.json').read_text());animations=json.loads((A/'manifest.json').read_text())
    def check(ok,message):
        nonlocal checks
        if not ok:raise AssertionError(message)
        checks+=1
    for folder,manifest in ((O,objects),(A,animations)):
        check(len({(r['type'],r['group'],r['instance'])for r in manifest['resources']})==len(manifest['resources']),'unique asset keys')
        for r in manifest['resources']:check(hashlib.sha256((folder/r['file']).read_bytes()).hexdigest()==r['sha256'],'asset digest '+r['file'])
    summaries=[]
    for obj in objects['objects']:
        label=obj['label'];rig=SkeletonRig();rig.read(io.BytesIO((O/(label+'.rig')).read_bytes()))
        check(len({b.name for b in rig.bones})==len(rig.bones),'no duplicate rig bone')
        sk=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in rig.bones});bind=sk.world(sk.bind());byhash={FNV32.hash(n):n for n in sk.names}
        source=json.loads((O/(label+'.json')).read_text())
        txtr={'Register':'cashregister-colors_txtr','Clipboard':'accessoryclipboard-surface_txtr','Cash':'cashregistercash-bill_txtr','Pen':'accessorypen_txtr'}[label]
        expected_texture=register_atlas(texture(txtr))if label=='Register'else texture(txtr)
        check((O/(label+'.dds')).read_bytes()==expected_texture,'original texels and complete mip chain retained')
        if label=='Clipboard':
            raw=(O/(label+'.dds')).read_bytes();check(struct.unpack_from('<II',raw,12)==(128,128)and raw[84:88]==b'DXT3','clipboard must be square DXT3, not double-height DXT1')
        for lod in ('modl','mlod'):
            inspected=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'inspect',str(O/(label+'.'+lod))],text=True))
            for chunk in inspected['chunks']:
                for draw in chunk['meshes']:
                    if draw['shader']=='DropShadow':check(draw['vertices']==0 and draw['faces']==0,'donor baked shadow draws nothing')
                    else:check(draw['flags']&0x10==0,'converted subset does not cast donor shadow')
            geo=json.loads(subprocess.check_output([str(BASE/'build/object_tools/RestockMeshTool.exe'),'geometry',str(O/(label+'.'+lod))],text=True));check(len(geo)==len(source),'preserve original visible material groups, no donor shadow quad')
            if label=='Clipboard':check(len(geo)==2,'clipboard surface and untextured metal remain separate')
            for mesh,group in zip(geo,source):
                verify_mesh(mesh,group,label,lod,obj,bind,byhash,check,summaries)
    clips={r['instance']:r for r in animations['resources']if r['type']==0x6b20c4f3};parsed={};original_event_count=0
    for c in animations['clips']:
        raw=(A/c['file']).read_bytes();p=read_clip(raw);parsed[c['instance']]=p
        check(p['name']==c['name']and p['frames']==c['frames'],'independent CLIP metadata')
        check(math.isclose(p['dt'],1/30,abs_tol=1e-8),'30fps packed frame duration')
        for (bone,kind),keys in p['curves'].items():
            check(keys[0][0]==0 and keys[-1][0]==p['frames']-1,'full track range')
            if kind==2:check(all(abs(np.linalg.norm(q)-1)<.002 for _,q in keys),'unit packed quaternions')
        reader=ClipResource();reader.read(io.BytesIO(raw));expected=[]
        for event in c['original_events']:
            if event['type']==1005:
                import re
                expected.append((int(re.search(r'^event=(\d+)',event['text'],re.M)[1]),event['time_ms']/1000))
        check([(e.id,round(e.time_code,3))for e in reader.event_table.events]==[(i,round(t,3))for i,t in expected],'original behavior event IDs and timestamps retained');original_event_count+=len(expected)
        if 'deferred_ik'in c:check(not c['deferred_ik'],'no unresolved paired target in activated clip')
    graph_files=[A/r['file']for r in animations['resources']if r['type']==0x02d5df13]
    result=subprocess.check_output([str(BASE/'build/object_tools/TradeJazzCheck.exe')]+list(map(str,graph_files)),text=True).strip();check(bool(result),'independent s3pi Jazz readback')
    for f in graph_files:
        raw=f.read_bytes();parts=rcol_chunks(raw);actors={i:struct.unpack_from('<I',raw,p+8)[0]for i,(p,n)in enumerate(parts)if raw[p:p+4]==b'S_AD'}
        state_names={i:FNV32.hash(name)for i,(p,n)in enumerate(parts)if raw[p:p+4]==b'S_St'for name in ('Enter','Start','Loop','Loop1','Loop2','Loop3','Money','End','Exit')if struct.unpack_from('<I',raw,p+8)[0]==FNV32.hash(name)}
        rootp,rootn=parts[0];check(struct.unpack_from('<I',raw,rootp+rootn-28)[0]==(0 if len(actors)>1 else 1),'native bilateral properties for shared actor states')
        for p,n in parts:
            if raw[p:p+4]==b'S_St':
                flags=struct.unpack_from('<I',raw,p+12)[0]
                if not flags&6:check(bool(flags&0x40)==(FNV32.hash('y')in actors.values()),'only paired Sims require synchronized states')
                name=struct.unpack_from('<I',raw,p+8)[0];count=struct.unpack_from('<I',raw,p+20)[0];targets=[struct.unpack_from('<I',raw,p+24+4*i)[0]&0xfffffff for i in range(count)]
                check(all(t in state_names for t in targets),'state transitions resolve')
                if name!=FNV32.hash('Enter'):check(all(state_names[t]not in(FNV32.hash('Enter'),FNV32.hash('Start'))for t in targets),'active phase cannot jump back to start')
                if name==FNV32.hash('Exit'):check(count==0,'exit cannot restart the purchase')
        for p,n in parts:
            if raw[p:p+4]!=b'Play':continue
            key=struct.unpack_from('<Q',raw,p+8)[0];check(key in clips,'Jazz CLIP dependency packaged');actor=struct.unpack_from('<I',raw,p+120)[0]&0xfffffff;check(actor in actors,'Jazz actor reference valid');check(actors[actor]==FNV32.hash(parsed[key]['actor']),'CLIP actor agrees with Jazz binding')
            flags=struct.unpack_from('<I',raw,p+92)[0];check(bool(flags&0x2000)==(actors[actor]not in(FNV32.hash('x'),FNV32.hash('y'))),'object tracks use native BaseClipIsObjectOnly flag')
            if not flags&2:check(not flags&0x80,'finite phase cannot be interrupted before its end events')
    # Original openDrawer must visibly animate its weighted joint, not just
    # animate the Sim while the cloned register remains static.
    drawer=FNV32.hash('drawer_trans');register_clips=[c for c in animations['clips']if c['name'].endswith(('registerLowa','registerLowc','registerHigha','registerHighc'))and not c.get('age_namespace_alias_of')]
    for c in register_clips:
        p=parsed[c['instance']];positions=np.array([v for _,v in p['curves'][drawer,1]]);check(np.max(np.linalg.norm(positions-positions[0],axis=1))>.05,'original drawer translates at least five cm')
    check(len(register_clips)==4,'drawer sequence for all checkout graphs')
    material_report=verify_register_material(O)
    capabilities=verify_object_capabilities();checks+=capabilities['assertions']
    report=dict(assertions=checks,objects=summaries,register_material=material_report,object_animation_capabilities=capabilities,clips=len(clips),graphs=len(graph_files),original_script_events=original_event_count,jazz_reader=result,asset_sha256={str(folder.name)+'/'+r['file']:r['sha256']for folder,m in ((O,objects),(A,animations))for r in m['resources']},in_game_tested=False,limitations=animations['not_ported']+[animations['tangent_interpretation']])
    (BASE/'build/trade_port_report.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:report[k]for k in ('assertions','clips','graphs','original_script_events','in_game_tested')},indent=2))

if __name__=='__main__':main()
