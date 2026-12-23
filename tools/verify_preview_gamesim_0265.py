"""Verify the restored GameSim and local light contract; never simulate pixels.

The executable checks below read the user's actual installed TS3W.exe. The
namespace probe executes only its bounded class-name guard. Neither operation
starts TS3 or establishes that an embedded model is visible or looks correct.
"""
from pathlib import Path
import json
import re
import struct
import sys

from prepare_sim_preview_0265 import B, O, sha

sys.path[:0] = [str(B / 'tools'),
               'D:/TS3_Modding_Build/OFB/sim_preview_0_26_2/vendor']
import capstone
import pefile
import probe_preview_namespace_0262 as namespace


def main():
    namespace.O = O
    namespace.main()
    evidence_path = O / 'quality_native_evidence.json'
    evidence = json.loads(evidence_path.read_text(encoding='utf8'))
    exe = Path(evidence['engine']['path'])
    engine_hash = sha(exe)
    assert engine_hash == evidence['engine']['sha256'] == (
        '0df2f09ea20351eb205b1edbc98b9742e4f1516899147982f506e522e2aa31a5')
    raw = exe.read_bytes()
    pe = pefile.PE(data=raw)
    base = pe.OPTIONAL_HEADER.ImageBase
    assert base == int(evidence['engine']['image_base'], 16) == 0x400000
    decoder = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)
    checks = []

    def check_bytes(row):
        address, size = int(row['address'], 16), row['size']
        data = pe.get_data(address - base, size)
        assert len(data) == size and data.hex() == row['bytes'], hex(address)
        import hashlib
        assert hashlib.sha256(data).hexdigest() == row['sha256'], hex(address)
        checks.append('executable bytes ' + hex(address))

    def instructions(address, size):
        return list(decoder.disasm(pe.get_data(address - base, size), address))

    def op(address, mnemonic, operands, size=16):
        decoded = instructions(address, size)
        assert decoded and decoded[0].address == address
        assert decoded[0].mnemonic == mnemonic, (hex(address), decoded[0])
        assert decoded[0].op_str == operands, (hex(address), decoded[0].op_str)
        checks.append('native operation ' + hex(address))

    def icall(name, expected):
        string = raw.index(name.encode('ascii'))
        address = base + pe.get_rva_from_offset(string)
        table = raw.index(struct.pack('<I', address))
        actual = struct.unpack_from('<I', raw, table - 4)[0]
        assert actual == expected, (name, hex(actual))
        checks.append('ICall ' + name)

    light = evidence['cas_light_rig']
    lod = evidence['scene_lod']
    resolution = evidence['scene_resolution']
    for row in [light['attach_push_hash'], light['setter_bytes'],
                lod['init_quality_writes'], lod['force_high_lod_branch'],
                lod['default_lod_branch'], resolution['width_height_derivation']]:
        check_bytes(row)

    # Both public managed APIs reach the same render component and same setter.
    icall('ScriptCore.CASUtils::CASUtils_SimBuilderAttachToSceneObjectImpl', 0x5a9b10)
    icall('ScriptCore.World::World_ObjectSetCustomLightRig', 0x78cf80)
    icall('ScriptCore.CASUtils::CASUtils_InitSceneImpl', 0x5aa0e0)
    h = 0x811c9dc5
    for value in b'cas':
        h = ((h * 0x1000193) ^ value) & 0xffffffff
    assert h == int(light['hash'], 16) == 0x3a97a3bc
    assert light['name'] == 'cas'
    op(0x5a9bcd, 'mov', 'ecx, dword ptr [0x11ea2a8]')
    op(0x78cf9e, 'mov', 'ecx, dword ptr [0x11ea2a8]')
    op(0x5a9bdf, 'push', hex(h))
    op(0x5a9be6, 'call', '0x95e070')
    op(0x78cfdb, 'call', '0x7d0020')  # Hash the supplied light-rig string.
    op(0x78cfea, 'call', '0x95e070')
    op(0x95e079, 'mov', 'dword ptr [ecx + 0x10], eax')
    op(0x95e085, 'push', '0x1f')
    op(0x95e087, 'call', '0x9356c0')
    # Per-scene lighting managers start with custom rig support enabled.
    op(0x6b015b, 'mov', 'byte ptr [esi + 0xdd], 1')

    # InitScene already sets the isolated scheduler's high-detail parameter.
    constant = struct.unpack('<f', pe.get_data(0x10f6bf4 - base, 4))[0]
    assert constant == 100.0
    assert int(lod['float100_bits'], 16) == 0x42c80000
    op(0x5adebd, 'movss', 'xmm0, dword ptr [0x10f6bf4]')
    op(0x5adec5, 'mov', 'byte ptr [eax + 0x19], 0')
    op(0x5adec9, 'movss', 'dword ptr [eax + 0x2c], xmm0')
    op(0x6e7710, 'movss', 'xmm0, dword ptr [0x10f6bf4]')
    op(0x6e7720, 'movss', 'dword ptr [esi + 0x2c], xmm0')
    op(0x6e7767, 'movss', 'dword ptr [esi + 0x2c], xmm0')
    # Initial dimensions derive from the control rectangle, not a fixed128px.
    op(0x7ec1dc, 'movss', 'xmm0, dword ptr [edi + 0x48]')
    op(0x7ec1e1, 'subss', 'xmm0, dword ptr [edi + 0x40]')
    op(0x7ec1f0, 'movss', 'xmm0, dword ptr [edi + 0x4c]')
    op(0x7ec1f5, 'subss', 'xmm0, dword ptr [edi + 0x44]')

    source_path = B / 'ui/shared/sim_preview/scripts/ClothingSimPreview.cs'
    source = source_path.read_text(encoding='utf8')
    # Remove comments only; leave strings intact for API/argument checks.
    code = re.sub(r'/\*.*?\*/|//[^\r\n]*', '', source, flags=re.S)
    compact = re.sub(r'\s+', '', code)
    for token in ['CreateObjectWithOverrides("GameSim",',
                  'SetOutfitInGameObjectDelayed(', 'CompleteDelayedModelSwap(',
                  'ClothingPreviewModel:GameObject',
                  'StartsWith("Sims3.Gameplay.Objects.",StringComparison.Ordinal)',
                  'mScene.SceneLoaded', 'AbortDelayedModelSwap(']:
        assert token in compact, token
    local_rig = re.search(r'World\.ObjectSetCustomLightRig\(([^,]+),"cas"\)', compact)
    assert local_rig is not None, 'Missing local CAS light rig'
    delayed = compact.index('CASUtils.SetOutfitInGameObjectDelayed(')
    completion = compact.index('CASUtils.CompleteDelayedModelSwap(')
    assert delayed < completion < local_rig.start()
    for token in ['CreateProductKey("CASSim")', 'data["modelPtr"]',
                  '.AttachToSceneObject(', '.BuildModel(', 'IScriptLogic',
                  'World.SetLightingValues(', 'World.EnableCustomLightRigging(',
                  'World.UpdateLightRigs=', 'GameUtils.WaitForTextureCompositor(',
                  'SwitchToOutfit(', 'CASLogic.GetSingleton()']:
        assert token not in compact, token
    checks.append('production GameSim delayed swap then per-object cas rig')

    compiled = json.loads((B / 'build/compile_manifest.json').read_text())
    assert compiled['version'] == '0.26.5.0'
    for filename, digest in compiled['sources'].items():
        assert sha(B / filename) == digest, filename
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']
    baseline = json.loads((O / 'baseline/current_release.json').read_text())
    assert baseline['version'] == '0.26.4'
    assert sha(Path(baseline['package'])) == baseline['sha256']
    namespace_report = json.loads((O / 'namespace_probe.json').read_text())
    assert namespace_report['status'] == 'PASS'
    assert namespace_report['executable_sha256'] == engine_hash
    checks.append('compiled source hashes and0.26.4 baseline package')

    report = dict(
        status='PASS', version='0.26.5', engine_sha256=engine_hash,
        quality_native_evidence_sha256=sha(evidence_path),
        source_sha256=sha(source_path), assembly_sha256=compiled['assembly_sha256'],
        namespace_probe_sha256=sha(O / 'namespace_probe.json'),
        native_pipeline='GameSim / delayed outfit swap / per-object cas light rig',
        cas_light_rig_hash=hex(h), scene_custom_rigs_enabled_by_default=True,
        local_scheduler_high_detail_parameter=constant,
        initial_scene_dimensions_from_control_area=True,
        layout_changes=0, checks=checks, nativeRender=False, render_tested=False,
        texture_quality_proven=False,
        limitations=(
            'Actual installed executable bytes, bounded namespace guard replay and '
            'managed source/assembly contracts only. These do not execute the '
            'graphical renderer, prove visible pixels, establish the effective '
            'texture/mesh LOD or validate appearance. Real open/change/rotate/close '
            'checks in the running game remain necessary.'))
    (O / 'pipeline_tests.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print('GameSim/local CAS light contract PASS; native render and texture quality unproven')


if __name__ == '__main__':
    main()
