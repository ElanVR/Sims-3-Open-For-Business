from pathlib import Path
import subprocess,sys
B=Path(__file__).resolve().parents[1];source=(B/'src/ClothingAccess.cs').read_text(encoding='utf8');start=source.index('    public static class ClothingAccess');end=source.index('        public static int Install(',start)
host=B/'build/ClothingAccessProductionHost.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ShelvesStorage;using Sims3.Gameplay.Objects.Miscellaneous;using Sims3.Gameplay.Objects.Miscellaneous.Shopping;using Sims3.Gameplay.Objects.HobbiesSkills;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'+source[start:end]+'}}',encoding='utf8')
exe=B/'build/ClothingAccessTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',str(host),str(B/'tests/ClothingAccessTests.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:sys.exit(p.returncode)
sys.exit(subprocess.call([str(exe)]))
