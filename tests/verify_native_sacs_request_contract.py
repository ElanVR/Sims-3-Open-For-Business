"""Execute the installed TS3 C# RequestState algorithm, without launching TS3.

This tests the managed native request contract against captured/ordered queue
fixtures; it does not render clips or replace validation inside the engine.
All generated diagnostics default to D: to preserve limited space on C:.
"""
from pathlib import Path
import argparse, hashlib, json, re, subprocess

BASE = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--output', type=Path, default=Path('D:/TS3_Modding_Diagnostics/trade_0_10_6/cycles'))
options = parser.parse_args()
options.output.mkdir(parents=True, exist_ok=True)
native = BASE / 'research/animations/StateMachineClient.cs'
source = native.read_text(encoding='utf8')

def method(declaration):
    begin = source.index(declaration)
    body = source.index('{', begin)
    end, depth = body + 1, 1
    while depth:
        depth += (source[end] == '{') - (source[end] == '}')
        end += 1
    return source[begin:end]

methods = [method('public void RequestState(bool yield, string actorName, string stateName, DriverRequestFlags flags, int timeoutInSimMinutes, StateMachineClient bridgeClient, string bridgeActorName, BridgeOrigin origin)'),
           method('private void UpdateTimeoutTime()'), method('public bool GetNextEvent(bool wait, out IEvent evt)'),
           method('public bool PollNextEvent(out IEvent evt)'), method('public bool WaitNextEvent(out IEvent evt)'),
           method('public void FlushEventQueue()')]
# Only syntax adaptations for the installed .NET 3.5 compiler: equivalent
# expansion of the decompiler's C# 6 null-conditional expression and removal
# of argument labels already written in parameter order. No waiting,
# event ordering, id, timeout or actor-filter expressions are changed.
text = '\n'.join(methods).replace('bridgeClient?.mDriver.mHandle ?? 0',
                                 '(bridgeClient == null ? 0u : bridgeClient.mDriver.mHandle)')
text = re.sub(r'\b(?:yield|wait|callback|synchronous):\s*', '', text)
generated = options.output / 'NativeSacsRequestContractHost.cs'
generated.write_text('using System;using System.Collections.Generic;public partial class StateMachineClient{' + text + '}', encoding='utf8')
exe = options.output / 'NativeSacsRequestContractTests.exe'
command = [r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe', '/nologo', '/optimize+', '/target:exe',
           '/out:' + str(exe), str(BASE / 'tests/NativeSacsRequestContractTests.cs'), str(generated)]
subprocess.run(command, check=True)
result = subprocess.run([str(exe)], check=True, capture_output=True, text=True)
print(result.stdout.strip())
(options.output / 'native_request_contract_report.json').write_text(json.dumps({
    'native_source': str(native), 'native_sha256': hashlib.sha256(native.read_bytes()).hexdigest(),
    'method_count': len(methods), 'result': result.stdout.strip(),
    'scope': 'Actual managed RequestState method; native proxy/event queue simulated. Rendering pending TS3.'
}, indent=2), encoding='utf8')
