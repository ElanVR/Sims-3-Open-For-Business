"""Every OFBLocalization.Text("...") literal in the production sources must be a catalog message.

A literal that is not in resources/localization/catalog.json has no STBL key:
the game then shows the raw Spanish source in every language (0.36.26 found the
startup notice, corrupted to "diagnÃ³stico", and three booth socials). Also
reports literals that look like mojibake (UTF-8 read as Latin-1), even when the
catalog holds the same corrupted text and players see the translation.
Only literal first arguments (and ternary branches) are checked; computed texts
and pure punctuation such as ' · ' or '§' (no letters, nothing to translate) are out of scope.
Exit 1 when a literal is missing.
"""
from pathlib import Path
import sys,json,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B)]
import project
CALL=re.compile(r'OFBLocalization\.Text\(\s*"((?:[^"\\]|\\.)*)"')
# Literals passed through a ternary, e.g. Text(cond?"a":cond2?"b":"c").
TERNARY=re.compile(r'OFBLocalization\.Text\(([^;]*?)\)\s*;')
STRING=re.compile(r'"((?:[^"\\]|\\.)*)"')
ESC=re.compile(r'\\(u[0-9a-fA-F]{4}|x[0-9a-fA-F]{1,4}|.)')
def unescape(text):
 def one(m):
  t=m.group(1)
  if t[0]in'ux':return chr(int(t[1:],16))
  return {'n':'\n','r':'\r','t':'\t','0':'\0'}.get(t,t)
 return ESC.sub(one,text)
def mojibake(text):return any(t in text for t in('Ã','Â','â€'))
def main():
 c=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));known=set()
 for m in c['messages']:known.add(m['source']);known.update(m.get('aliases',[]))
 missing=[];corrupt=[];count=0
 for row in project.current_sources():
  path=B/row['new']
  if path.name=='OFBLocalization.cs':continue
  text=path.read_text(encoding='utf8')
  found=set(unescape(s)for s in CALL.findall(text))
  for call in TERNARY.findall(text):
   if '?' in call and ':' in call:
    found.update(unescape(s)for s in STRING.findall(call.split(',')[0]))
  for s in sorted(found):
   if not any(ch.isalpha()for ch in s):continue
   count+=1
   if s not in known:missing.append((row['new'],s))
   if mojibake(s):corrupt.append((row['new'],s,s in known))
 print('literals checked:',count)
 print('missing from catalog:',len(missing))
 for f,s in missing:print('  MISSING',f,repr(s[:100]))
 print('mojibake literals (catalog has the same text, players see the translation):',sum(1 for x in corrupt if x[2]))
 for f,s,k in corrupt:
  if not k:print('  CORRUPT AND MISSING',f,repr(s[:100]))
 return 1 if missing else 0
if __name__=='__main__':raise SystemExit(main())
