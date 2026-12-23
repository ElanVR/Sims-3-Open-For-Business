"""Test the real worker, checkout and meal placement using simulated TS3 APIs."""
import subprocess
from research_workbenches_0350 import B, O


def main():
    out = O / 'tests/munchie_delivery'
    out.mkdir(exist_ok=True)
    exe = out / 'Delivery.exe'
    names = [
        'WorkbenchRobotWorker', 'WorkbenchRobotJobs', 'WorkbenchRobotWear',
        'WorkbenchRobotRules', 'WorkbenchRobotMalfunctions', 'WorkbenchMunchieDelivery',
        'WorkbenchMunchieDemand', 'WorkbenchMunchieRules', 'WorkbenchSentry',
    ]
    sources = [B / 'modules/services/crafting' / (n + '.cs') for n in names]
    sources += [B / 'tests' / f for f in ['WorkbenchRobotWork0350Boundary.cs', 'WorkbenchMunchieDelivery0350Tests.cs']]
    subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe', '/nologo', '/out:' + str(exe), *map(str, sources)], check=True)
    subprocess.run([str(exe)], check=True, timeout=30)


if __name__ == '__main__':
    main()
