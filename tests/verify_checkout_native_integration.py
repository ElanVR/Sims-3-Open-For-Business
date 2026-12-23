"""Run production checkout against the installed managed SACS/EventQueue code.

The CPP driver/scheduler is controlled, while RequestState, callback dispatch,
EventQueue and production PostAnimation/Session are extracted unchanged. This
is an offline contract regression, not proof of rendered gameplay.
"""
from pathlib import Path
import argparse, hashlib, json, re, subprocess, zipfile

BASE = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--output', type=Path, default=Path('D:/TS3_Modding_Diagnostics/trade_0_10_6/cycles'))
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
native_path = BASE / 'research/animations/StateMachineClient.cs'
queue_path = args.output / 'ScriptCore.EventQueue.native.cs'
queue_text = subprocess.run([str(BASE / 'tools/ilspy/ilspycmd.exe'), '-t', 'ScriptCore.EventQueue',
                             str(BASE / 'local_refs/ScriptCore.dll')], check=True, capture_output=True, text=True).stdout
queue_path.write_text(queue_text, encoding='utf8')

def member(source, declaration):
    begin = source.index(declaration)
    body = source.index('{', begin)
    end, depth = body + 1, 1
    while depth:
        depth += (source[end] == '{') - (source[end] == '}')
        end += 1
    return source[begin:end]

def syntax(text):
    # C# 3 equivalents only: null conditional, named arguments in original
    # parameter order, and a pattern variable. No event/wait expressions change.
    text = text.replace('bridgeClient?.mDriver.mHandle ?? 0', '(bridgeClient == null ? 0u : bridgeClient.mDriver.mHandle)')
    text = text.replace('if (obj is HandlerKey handlerKey)', 'if (obj is HandlerKey)').replace('if (type == handlerKey.type', 'HandlerKey handlerKey=(HandlerKey)obj;\nif (type == handlerKey.type')
    return re.sub(r'\b(?:yield|wait|waitForEvent|callback|synchronous|oneShot|assertIfNotSleeping):\s*', '', text)

native = native_path.read_text(encoding='utf8')
declarations = [
    'private struct HandlerKey', 'private struct HandlerRecord',
    'public bool EnableSynchronousEventSupport', 'public bool HandleEventsAsynchronously',
    'public void RequestState(bool yield, string actorName, string stateName, DriverRequestFlags flags, int timeoutInSimMinutes, StateMachineClient bridgeClient, string bridgeActorName, BridgeOrigin origin)',
    'private void UpdateTimeoutTime()',
    'public void AddEventHandler(uint type', 'public void AddSynchronousEventHandler(uint type',
    'private void AddEventHandler(ref List<HandlerRecord>', 'private void RemoveEventHandlerAt(',
    'public void AddSynchronousSacsEventHandler(uint subtype',
    'public void AddPersistentSacsEventHandler(uint subtype',
    'public void AddPersistentSynchronousScriptEventHandler(uint xEventId',
    'private void FireEventHandlers(IEvent evt)', 'private void FireSynchronousEventHandlers(',
    'private void FireEventHandlers(List<HandlerRecord>',
    'public bool GetNextEvent(bool wait, out IEvent evt)', 'public bool PollNextEvent(',
    'public bool WaitNextEvent(', 'public void FlushEventQueue()',
    'private void OnSynchronousEvent(', 'private void OnEvent(IEvent evt)',
    'private void OnEvent(IEvent evt, bool callback, bool synchronous)']
native_members = [member(native, declaration) for declaration in declarations]
queue_members = [member(queue_text, declaration) for declaration in [
    'public OnEventDelegate OnEvent', 'public OnEventDelegate PermissiveOnEvent',
    'private static Event CreateEvent(', 'private void OnNativeEvent(',
    'public bool GetNextEvent(bool waitForEvent, out IEvent evt)']]
generated = args.output / 'CheckoutNativeManagedHost.cs'
generated.write_text('using System;using System.Collections.Generic;using Sims3.SimIFace;'
    'namespace Sims3.SimIFace{public partial class StateMachineClient{' + syntax('\n'.join(native_members)) + '}}'
    'namespace ScriptCore{public partial class EventQueue{' + syntax('\n'.join(queue_members)) + '}}', encoding='utf8')

# Reuse the object/hand/transaction doubles already exercising production
# Session. Exclude its replacement StateMachineClient; this runner uses the
# actual extracted managed methods above instead.
support = (BASE / 'tests/TradeAnimationTests.cs').read_text(encoding='utf8')
support = support[support.index('public partial class CheckoutAnimationHost'):support.index('namespace Sims3.SimIFace')] + support[support.index('namespace Sims3.Gameplay.Interfaces'):]
support = support.replace('public static void Trace(string s){}', 'public static void Trace(string s){NativeEngine.Traces.Add(s);}')
support = support.replace('Payments++;v.Completed=true;return true;', 'if(NativeEngine.RefuseSettlement)return false;Payments++;v.Completed=true;return true;')
support_path = args.output / 'CheckoutNativeObjectSupport.cs'
support_path.write_text('using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;' + support, encoding='utf8')

archive = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.10.5/Codigo_fuente_y_herramientas.zip')
with zipfile.ZipFile(archive) as z:
    old_entry = next(name for name in z.namelist() if name.endswith('src/TradeAnimationSession.cs'))
    old_source = z.read(old_entry)
    old_interactions = z.read(next(name for name in z.namelist() if name.endswith('src/Interactions.cs'))).decode('utf8')
old_path = args.output / 'TradeAnimationSession.0.10.5.cs'
old_path.write_bytes(old_source)
interactions = (BASE / 'src/Interactions.cs').read_text(encoding='utf8')
post = member(interactions, 'public override void PostAnimation()').replace('public override void', 'public void')
post_path = args.output / 'CheckoutNativePostAnimationHost.cs'
post_path.write_text('using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;public partial class CheckoutAnimationHost{' + post + '}', encoding='utf8')
old_post_path = args.output / 'CheckoutNativePostAnimationHost.0.10.5.cs'
old_post_path.write_text('using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;public partial class CheckoutAnimationHost{' + member(old_interactions, 'public override void PostAnimation()').replace('public override void', 'public void') + '}', encoding='utf8')

reports = []
for label, session, expect in [('baseline_0.10.5', old_path, 'baseline'), ('corrected', BASE / 'src/TradeAnimationSession.cs', 'corrected')]:
    actual_post_path = old_post_path if expect == 'baseline' else post_path
    exe = args.output / ('CheckoutNativeIntegration.' + label + '.exe')
    command = [r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe', '/nologo', '/optimize+', '/target:exe',
               '/out:' + str(exe)] + list(map(str, [BASE / 'tests/CheckoutNativeIntegrationTests.cs', generated,
                                                 support_path, actual_post_path, session, BASE / 'src/RegisterRules.cs']))
    subprocess.run(command, check=True)
    result = subprocess.run([str(exe), expect], check=True, capture_output=True, text=True)
    print(result.stdout.strip())
    reports.append({'version': label, 'result': result.stdout.strip(), 'session_sha256': hashlib.sha256(session.read_bytes()).hexdigest(), 'post_animation_sha256': hashlib.sha256(actual_post_path.read_bytes()).hexdigest()})
(args.output / 'checkout_native_integration_report.json').write_text(json.dumps({
    'native_request_source': str(native_path), 'native_request_sha256': hashlib.sha256(native_path.read_bytes()).hexdigest(),
    'native_event_queue_source': str(queue_path), 'native_event_queue_sha256': hashlib.sha256(queue_path.read_bytes()).hexdigest(),
    'extracted_native_members': len(native_members) + len(queue_members), 'baseline_archive': str(archive),
    'baseline_archive_sha256': hashlib.sha256(archive.read_bytes()).hexdigest(), 'runs': reports,
    'scope': 'Managed RequestState/EventQueue/handler dispatch and production checkout; CPP proxy, scheduler, objects and funds simulated. Runtime rendering requires TS3.'
}, indent=2), encoding='utf8')
