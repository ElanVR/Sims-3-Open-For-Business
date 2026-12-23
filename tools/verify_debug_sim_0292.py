"""Execute the production debug Sim actions against explicit native UI boundaries."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

B = Path(__file__).resolve().parents[1]
CSC = 'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def method(source, declaration):
    start = source.index(declaration)
    body = source.index('{', start)
    cursor, depth = body + 1, 1
    while depth:
        depth += (source[cursor] == '{') - (source[cursor] == '}')
        cursor += 1
    return source[start:cursor]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--stage', type=Path, default=Path('D:/TS3_Modding_Build/OFB/debug_0_29_2'))
    args = parser.parse_args()
    out = args.stage / 'sim_tests'
    out.mkdir(parents=True, exist_ok=True)
    interaction = B / 'modules/shared/diagnostics/DebugSimInteractions.cs'
    model = B / 'modules/core/business/BusinessModel.cs'
    badges = B / 'modules/shared/badges/TalentBadges.cs'
    managers = B / 'modules/shared/employees/BusinessManagers.cs'
    boundary = B / 'tests/DebugSimBoundary0291.cs'
    tests = B / 'tests/DebugSimTests0291.cs'
    native = B / 'research/object_clone/GameObject.cs'
    native_remove = method(native.read_text(encoding='utf8'), 'public void RemoveInteractionByType(Type interactionDefinitionType)')
    assert 'break;' in native_remove and 'RemoveInteraction(interactionObjectPair);' in native_remove
    inputs = [interaction, model, badges, managers, boundary, tests, native, Path(__file__)]
    before = {str(p): sha(p) for p in inputs}
    badge_source = badges.read_text(encoding='utf8')
    manager_source = managers.read_text(encoding='utf8')
    badge_methods = ''.join(method(badge_source, declaration) for declaration in [
        'public static bool Eligible(', 'internal static void Changed('])
    manager_methods = ''.join(method(manager_source, declaration) for declaration in [
        'public static bool IsManager(', 'private static bool Employed(',
        'private static string Name(', 'public static bool HasAssignedManager(', 'public static bool ForcePromote('])
    host = ('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;'
            'using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;'
            'namespace Elanvr.OpenForBusiness{public static class TalentBadges{'
            'private static readonly List<string> History=new List<string>();'
            + badge_methods + '}public static class BusinessManagers{' + manager_methods + '}}')
    hostfile = out / 'DebugSimExtractedHost.cs'
    hostfile.write_text(host, encoding='utf8')

    def run(actions, hostpath, name):
        exe = out / (name + '.exe')
        result = subprocess.run([CSC, '/nologo', '/out:' + str(exe), str(actions),
                                 str(model), str(boundary), str(tests), str(hostpath)],
                                capture_output=True, text=True)
        if result.returncode:
            raise RuntimeError(result.stdout + result.stderr)
        return subprocess.run([str(exe)], capture_output=True, text=True)

    result = run(interaction, hostfile, 'DebugSimTests0291')
    print(result.stdout, result.stderr)
    assert result.returncode == 0, result.stdout + result.stderr
    original = interaction.read_text(encoding='utf8')
    mutations = [
        ('disabled_mode_exposed', 'actions', 'OFBDebug.Enabled&&Bootstrap.Ready', 'Bootstrap.Ready'),
        ('wrong_badge_threshold', 'actions', 'talents.Experience[n]=333*level;', 'talents.Experience[n]=180*level;'),
        ('duplicate_binding', 'actions', 'sim.RemoveInteractionByType(new Definition());', ''),
        ('foreign_world_employee', 'actions', 'candidate.World!=(int)GameUtils.GetCurrentWorld()||', ''),
        ('missing_badge_presentation', 'actions', 'TalentBadges.Changed(sim,(BadgeKind)n,before[n],old[n],true);', 'BadgeSkillsPanel.Dirty();'),
    ]
    controls = []
    for name, target, anchor, replacement in mutations:
        source = original if target == 'actions' else host
        assert anchor in source, name
        changed = out / (name + '.cs')
        changed.write_text(source.replace(anchor, replacement), encoding='utf8')
        negative = run(changed if target == 'actions' else interaction,
                       changed if target == 'host' else hostfile, name)
        assert negative.returncode != 0, 'negative control unexpectedly passed: ' + name
        controls.append(dict(name=name, rejected=True, output=negative.stdout + negative.stderr,
                             source_sha256=sha(changed)))
    assert before == {str(p): sha(p) for p in inputs}, 'inputs changed during verification'
    report = dict(status='PASS', version='0.29.2', output=result.stdout,
                  negative_controls=controls, inputs=before,
                  generated_host_sha256=sha(hostfile), native_game_executed=False,
                  native_remove_method_sha256=hashlib.sha256(native_remove.encode('utf8')).hexdigest(),
                  native_binding_contract='RemoveInteractionByType removes the first matching pair only; the test boundary uses the same single-removal behavior.',
                  boundaries='DebugSimInteractions and BusinessModel compile unchanged. Eligible, Changed, IsManager, Employed, Name, HasAssignedManager and ForcePromote are copied byte-for-byte from production. Native Sim/interaction definitions, property ownership and UI headlines/panel are explicit fakes. Tests execute actual Test/Run and direct helpers; they do not display a native pie menu or prove its rendering.')
    (args.stage / 'debug_sim_verification.json').write_text(
        json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    print('Debug Sim interaction verification PASS; five negative controls rejected')


if __name__ == '__main__':
    main()
