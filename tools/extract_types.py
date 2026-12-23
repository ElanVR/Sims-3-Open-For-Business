from pathlib import Path
import concurrent.futures, subprocess, sys
base=Path(__file__).resolve().parents[1]
ref=base.parent/'ambitions/local'
def run(arg):
    dll,t=arg.split(':',1)
    target=base/'research/ts3'/f'{t}.cs'
    if target.exists() and target.stat().st_size>100:return f'{t}: already extracted'
    p=subprocess.run([str(base.parent/'ambitions/tools/ilspycmd.exe'),'--disable-updatecheck','-lv','CSharp3','-r',str(ref),'-t',t,str(ref/f'{dll}.dll')],capture_output=True,encoding='utf8',timeout=150)
    if p.returncode:return f'{t}: ERROR {p.stderr[-400:]}'
    target.write_text(p.stdout,encoding='utf8')
    return f'{t}: {len(p.stdout.splitlines())} lines'
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
    for r in pool.map(run,sys.argv[1:]):print(r,flush=True)
