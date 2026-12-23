from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1]
def member(text,label):
 p=text.index(label);a=text.index('{',p);z=a+1;depth=1
 while depth:depth+=(text[z]=='{')-(text[z]=='}');z+=1
 return text[p:z]
source=(B/'src/ClothingOutfits.cs').read_text(encoding='utf8');line=member(source,'public sealed class ClothingOutfitLine');helpers=''.join(member(source,name)for name in ['public static OutfitCategories NativeCategory','public static bool EligibleRecipient','public static void Release(ClothingOutfitLine'])
install=''.join(member((B/'src/ClothingAccess.cs').read_text(encoding='utf8'),label)for label in ['public static int Install(','public static int DefaultIndex('])
generated=B/'build/ClothingCollectionProductionMembers.cs';generated.write_text('using System;using System.Collections;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;namespace Elanvr.OpenForBusiness{'+line+'public static partial class ClothingOutfits{'+helpers+'}public static partial class ClothingAccess{'+install+'}}',encoding='utf8')
exe=B/'build/ClothingCollectionTests.exe';files=['tests/ClothingCollectionTests.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/Transaction.cs'];p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',str(generated)]+[str(B/n)for n in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:sys.exit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);report={'exit_code':p.returncode,'stdout':p.stdout,'stderr':p.stderr,'native_game_executed':False,'production_sources':{name:hashlib.sha256((B/name).read_bytes()).hexdigest()for name in files if name.startswith('src/')}};(B/'build/clothing_collection_tests.json').write_text(json.dumps(report,indent=2));sys.exit(p.returncode)
