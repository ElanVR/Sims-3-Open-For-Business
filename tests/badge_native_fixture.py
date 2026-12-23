"""Use the installed UI.dll's decompiled skill population algorithm verbatim."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def generate():
 text=(B/'research/badges/SkillsPanel.cs').read_text();start=text.index('private void PopulateSkills()');pos=text.index('{',start)+1;end=pos;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 method=text[start:end].replace('private void PopulateSkills()','private void NativePopulateSkills()').replace('recursive: true','true')
 file=B/'build/BadgeNativePopulateHost.cs';file.write_text('using System;using System.Collections.Generic;using Sims3.SimIFace;using Sims3.UI.CAS;namespace Sims3.UI.Hud{public partial class SkillsPanel{'+method+'}}');return file
