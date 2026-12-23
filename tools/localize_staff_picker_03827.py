"""0.38.27 staff picker texts in the catalog and all 23 locales (user, 10/12/2026: one picker for every
assignment, with the employee's photo, current assignment and badges; "Puesto fijo como en la caja").

- "Asignación actual" / "Insignias": the picker's column headers (header key = each message's private key);
- "Asignado aquí": the assignment column for the employee who already holds this object;
- "Quitar asignación": the row that clears a fixed post (massage table, lemonade stand, workbench).
Authored; badge and assignment words follow each locale's existing "Sin insignias" / "Sin asignar" rows.
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_27')
FEATURE='staff picker texts 0.38.27'
TRANSLATION="Authored; words from each locale's Sin insignias / Sin asignar rows"
STRINGS={
 'Asignación actual':{'en-US': 'Current Assignment', 'zh-CHS': '当前分配', 'zh-TW': '目前分配', 'cs-CZ': 'Současné přiřazení', 'da-DK': 'Nuværende tildeling', 'nl-NL': 'Huidige toewijzing', 'fi-FI': 'Nykyinen määritys', 'fr-FR': 'Attribution actuelle', 'de-DE': 'Aktuelle Zuweisung', 'el-GR': 'Τρέχουσα ανάθεση', 'hu-HU': 'Jelenlegi hozzárendelés', 'it-IT': 'Assegnazione attuale', 'ja-JP': '現在の割り当て', 'ko-KR': '현재 할당', 'no-NO': 'Nåværende tilordning', 'pl-PL': 'Obecne przypisanie', 'pt-PT': 'Atribuição atual', 'pt-BR': 'Atribuição atual', 'ru-RU': 'Текущее назначение', 'es-ES': 'Asignación actual', 'es-MX': 'Asignación actual', 'sv-SE': 'Nuvarande tilldelning', 'th-TH': 'งานที่มอบหมายปัจจุบัน'},
 'Insignias':{'en-US': 'Talent Badges', 'zh-CHS': '徽章', 'zh-TW': '徽章', 'cs-CZ': 'Odznaky talentů', 'da-DK': 'Talentmærker', 'nl-NL': 'Onderscheidingen', 'fi-FI': 'Lahjakkuudet', 'fr-FR': 'Badges de talent', 'de-DE': 'Talent-Orden', 'el-GR': 'Σήματα', 'hu-HU': 'Tehetségjelvények', 'it-IT': 'Stemmi di talenti', 'ja-JP': 'バッジ', 'ko-KR': '배지', 'no-NO': 'Talentmerker', 'pl-PL': 'Odznaki talentu', 'pt-PT': 'Medalhas de talento', 'pt-BR': 'Medalhas de talento', 'ru-RU': 'Знаки отличия', 'es-ES': 'Insignias', 'es-MX': 'Insignias', 'sv-SE': 'Talangmärken', 'th-TH': 'ตรา'},
 'Asignado aquí':{'en-US': 'Assigned Here', 'zh-CHS': '已分配到此处', 'zh-TW': '已分配到此處', 'cs-CZ': 'Přiřazeno sem', 'da-DK': 'Tildelt her', 'nl-NL': 'Hier toegewezen', 'fi-FI': 'Määritetty tähän', 'fr-FR': 'Attribué ici', 'de-DE': 'Hier zugewiesen', 'el-GR': 'Ανατέθηκε εδώ', 'hu-HU': 'Ide rendelve', 'it-IT': 'Assegnato qui', 'ja-JP': 'ここに割り当て済み', 'ko-KR': '여기에 할당됨', 'no-NO': 'Tilordnet her', 'pl-PL': 'Przypisano tutaj', 'pt-PT': 'Atribuído aqui', 'pt-BR': 'Atribuído aqui', 'ru-RU': 'Назначен сюда', 'es-ES': 'Asignado aquí', 'es-MX': 'Asignado aquí', 'sv-SE': 'Tilldelad här', 'th-TH': 'มอบหมายที่นี่แล้ว'},
 'Quitar asignación':{'en-US': 'Remove Assignment', 'zh-CHS': '取消分配', 'zh-TW': '取消分配', 'cs-CZ': 'Zrušit přiřazení', 'da-DK': 'Fjern tildeling', 'nl-NL': 'Toewijzing opheffen', 'fi-FI': 'Poista määritys', 'fr-FR': "Retirer l'attribution", 'de-DE': 'Zuweisung aufheben', 'el-GR': 'Κατάργηση ανάθεσης', 'hu-HU': 'Hozzárendelés törlése', 'it-IT': 'Rimuovi assegnazione', 'ja-JP': '割り当てを解除', 'ko-KR': '할당 해제', 'no-NO': 'Fjern tilordning', 'pl-PL': 'Usuń przypisanie', 'pt-PT': 'Remover atribuição', 'pt-BR': 'Remover atribuição', 'ru-RU': 'Снять назначение', 'es-ES': 'Quitar asignación', 'es-MX': 'Quitar asignación', 'sv-SE': 'Ta bort tilldelning', 'th-TH': 'ยกเลิกการมอบหมาย'},
}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,values in STRINGS.items():
  assert set(values)=={loc['locale']for loc in c['locales']},source
  for loc,value in values.items():assert value and signature(value)==signature(source)and'%'not in value,(source,loc,value)
  context=dict(feature=FEATURE,translation=TRANSLATION)
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 added=0
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:
   old=d['translations'].get(m['id'])
   if old is None:d['translations'][m['id']]=m['values'][loc['locale']];added+=1
   else:assert old==m['values'][loc['locale']],(loc['locale'],m['source'],old)
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(cp,c)
 O.mkdir(parents=True,exist_ok=True);(O/'localization_messages.json').write_text(json.dumps(messages,ensure_ascii=False,indent=1),encoding='utf8')
 print('PASS:',len(messages),'messages,',added,'translations added in',len(c['locales']),'locales')
if __name__=='__main__':main()
