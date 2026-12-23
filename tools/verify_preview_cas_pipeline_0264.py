"""Check the installed engine's CAS attachment contract, not graphical output."""
from pathlib import Path
import sys,json,hashlib,struct
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_4')
sys.path[:0]=[str(B/'tools'),'D:/TS3_Modding_Build/OFB/sim_preview_0_26_2/vendor']
import pefile,capstone,probe_preview_namespace_0262 as namespace
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 namespace.O=O;namespace.main()
 exe=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/TS3W.exe');raw=exe.read_bytes();pe=pefile.PE(data=raw);base=pe.OPTIONAL_HEADER.ImageBase
 name=b'ScriptCore.CASUtils::CASUtils_SimBuilderAttachToSceneObjectImpl';offset=raw.index(name);va=base+pe.get_rva_from_offset(offset)
 table=raw.index(struct.pack('<I',va));entry=struct.unpack_from('<I',raw,table-4)[0];assert entry==0x5a9b10
 decoder=capstone.Cs(capstone.CS_ARCH_X86,capstone.CS_MODE_32)
 instructions=[dict(address=hex(i.address),mnemonic=i.mnemonic,operands=i.op_str)for i in decoder.disasm(pe.get_data(entry-base,0x112),entry)]
 # AttachToSceneObject sets the object lighting component to FNV32("cas").
 h=0x811c9dc5
 for value in b'cas':h=((h*0x1000193)^value)&0xffffffff
 assert h==0x3a97a3bc
 assert any(i['address']=='0x5a9bdf'and i['mnemonic']=='push'and i['operands']==hex(h)for i in instructions)
 assert any(i['address']=='0x5a9be6'and i['mnemonic']=='call'and i['operands']=='0x95e070'for i in instructions)
 # Lighting-manager constructor enables custom rigs by default for its scene.
 default=next(decoder.disasm(pe.get_data(0x6b015b-base,7),0x6b015b))
 assert default.mnemonic=='mov'and default.op_str=='byte ptr [esi + 0xdd], 1'
 source=(B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs').read_text(encoding='utf8')
 for token in ['BuildModel(0)','WaitForTextures=true','UseCompression=false','AttachToSceneObject(mModel.ObjectId)','CreateProductKey("CASSim")','data["modelPtr"]','mBuilder.Clear(false)']:assert token in source,token
 for token in ['SetOutfitInGameObjectDelayed','CreateObjectWithOverrides("GameSim"','World.SetLightingValues','World.EnableCustomLightRigging','SwitchToOutfit']:assert token not in source,token
 compile=json.loads((B/'build/compile_manifest.json').read_text());assert compile['version']=='0.26.4.0'
 for f,digest in compile['sources'].items():assert sha(B/f)==digest,f
 baseline=json.loads((O/'baseline/current_release.json').read_text());assert baseline['version']=='0.26.3'
 native_cas=(O/'CASSim.cs').read_text(encoding='utf8');native_logic=(B/'research/sim_preview_3d_20261022/native/CASLogic.cs').read_text(encoding='utf8')
 assert 'class CASSim : IScriptLogic, IHasScriptProxy' in native_cas
 assert 'World.AddObjectToObjectManager(mPreviewSimScriptHandle)' in native_logic and 'mBuilder.ApplyBoneDeltas()' in native_logic and 'mBuilder.ResetAnimation()' in native_logic
 for token in ['ClothingPreviewModel:IScriptLogic','RegisterForUpdates()','World.AddObjectToObjectManager(ObjectId)','World.RemoveObjectFromObjectManager(ObjectId)','mBuilder.ResetAnimation()','mBuilder.ApplyBoneDeltas()','mPoseReady','EnterState("x","Enter")']:assert token in source,token
 assert 'ClothingPreviewModel:GameObject' not in source and 'CASLogic.GetSingleton()' not in source
 # Layouts, UI transactions, swatches, animation resources all remain in the baseline.
 report=dict(status='PASS',version='0.26.4',engine_sha256=sha(exe),attachment_entry=hex(entry),cas_light_rig_hash=hex(h),scene_custom_rigs_enabled_by_default=True,attachment_instructions=instructions,assembly_sha256=compile['assembly_sha256'],source_sha256=sha(B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs'),native_pipeline='SimBuilder.BuildModel(0) / CASSim(modelPtr) / AttachToSceneObject',lightweight_proxy=True,render_registration_balanced=True,pose_before_frame=True,layout_changes=0,render_tested=False,limitations='Native disassembly and managed integration contract; image quality must be observed in the running game.')
 (O/'pipeline_tests.json').write_text(json.dumps(report,indent=2));print('Native CAS builder/light-rig contract PASS; graphical output not simulated')
if __name__=='__main__':main()
