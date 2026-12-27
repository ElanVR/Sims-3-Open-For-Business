"""0.40.10: player texts of the friendly dismissal, the complaint and the unhappy employee, in the 23 languages.
Same procedure as add_localization_0405.py (key tree regenerated in place; STBL rows added by the packager)."""
import json
import add_localization_0405 as base
from pathlib import Path

base.TEXTS = {
 'Prescindir de empleado': ('src/EmployeeManagement.cs', 'display-label-array:Names', [
  'Lay Off Employee', '遣散职员', '資遣員工', 'Propustit zaměstnance', 'Opsig medarbejder', 'Werkovereenkomst beëindigen',
  'Irtisano sovussa', 'Licencier un employé', 'Angestellten entlassen', 'Φιλική απόλυση υπαλλήλου', 'Alkalmazott elküldése',
  'Congeda il dipendente', '従業員を解雇する', '종업원 해고하기', 'Si opp ansatt', 'Zwolnij pracownika polubownie', 'Dispensar Empregado',
  'Dispensar Funcionário', 'Уволить по-хорошему', 'Prescindir de empleado', 'Prescindir de empleado', 'Säg upp anställd', 'ปลดพนักงาน']),
 '¿Prescindir de {0} en buenos términos y liquidar su salario pendiente?': ('src/EmployeeOrder.cs', 'display-call:Show[0]', [
  'Lay off {0} on good terms and pay their outstanding wages?', '友好地遣散{0}并支付尚未发放的工资？', '友好地資遣{0}並支付尚未發放的工資？',
  'Propustit {0} v dobrém a zaplatit dlužnou mzdu?', 'Opsige {0} på god fod og betale den udestående løn?',
  'De werkovereenkomst van {0} in goed overleg beëindigen en het openstaande loon betalen?', 'Irtisanotaanko {0} sovussa ja maksetaanko maksamattomat palkat?',
  'Licencier {0} en bons termes et payer son salaire en attente ?', '{0} im Guten entlassen und den ausstehenden Lohn bezahlen?',
  'Φιλική απόλυση για {0} και πληρωμή των οφειλόμενων μισθών;', 'Elküldi jó viszonyban {0} alkalmazottat, és kifizeti az elmaradt bért?',
  'Congedare {0} in buoni rapporti e pagare lo stipendio arretrato?', '{0}を円満に解雇して未払い賃金を支払いますか？',
  '{0}을(를) 원만하게 해고하고 미지급 임금을 지급하시겠습니까?', 'Si opp {0} i vennskapelighet og betale den utestående lønnen?',
  'Zwolnić polubownie: {0} i wypłacić zaległe wynagrodzenie?', 'Dispensar {0} a bem e pagar o salário pendente?',
  'Dispensar {0} amigavelmente e pagar o salário pendente?', 'Уволить {0} по-хорошему и выплатить задолженность по зарплате?',
  '¿Prescindir de {0} en buenos términos y liquidar su salario pendiente?', '¿Prescindir de {0} en buenos términos y liquidar su salario pendiente?',
  'Säga upp {0} i godo och betala den utestående lönen?', 'ปลด {0} ด้วยดีและจ่ายค่าจ้างที่ค้างอยู่หรือไม่?']),
 'Quejarse': ('src/CustomerComplaint.cs', 'interaction-name', [
  'Complain', '抱怨', '抱怨', 'Stěžovat si', 'Beklag', 'Klagen', 'Valita', 'Se plaindre', 'Beschweren', 'Παράπονο', 'Panaszkodás',
  'Lamentati', '不満をいう', '불평하기', 'Klag', 'Poskarż się', 'Queixar-se', 'Reclamar', 'Пожаловаться', 'Quejarse', 'Quejarse', 'Klaga', 'บ่น']),
 'hoy no quiere venir; súbele el sueldo o mejora vuestra relación': ('src/Market.cs', 'staff-unavailable-reason', [
  'does not want to come in today; raise the wage or improve your relationship', '今天不想来上班；请提高工资或改善你们的关系', '今天不想來上班；請提高工資或改善你們的關係',
  'dnes nechce přijít; zvyšte mzdu nebo zlepšete váš vztah', 'vil ikke komme i dag; hæv lønnen, eller forbedr jeres forhold',
  'wil vandaag niet komen; verhoog het loon of verbeter jullie relatie', 'ei halua tulla tänään; nosta palkkaa tai paranna suhdettanne',
  "ne veut pas venir aujourd'hui ; augmentez son salaire ou améliorez votre relation", 'möchte heute nicht kommen; erhöhen Sie den Lohn oder verbessern Sie Ihre Beziehung',
  'δεν θέλει να έρθει σήμερα· αυξήστε τον μισθό ή βελτιώστε τη σχέση σας', 'ma nem akar bejönni; emelje a bérét, vagy javítson a kapcsolatukon',
  'oggi non vuole venire; aumenta lo stipendio o migliora il vostro rapporto', '今日は出勤したくないようです。賃金を上げるか関係を改善してください',
  '오늘은 출근하고 싶어 하지 않습니다. 임금을 올리거나 관계를 개선하세요', 'vil ikke komme i dag; øk lønnen eller forbedre forholdet deres',
  'nie chce dziś przyjść; podnieś płacę lub popraw waszą relację', 'hoje não quer vir; aumente o salário ou melhore a vossa relação',
  'não quer vir hoje; aumente o salário ou melhore a relação de vocês', 'не хочет сегодня приходить; повысьте зарплату или улучшите отношения',
  'hoy no quiere venir; súbele el sueldo o mejora vuestra relación', 'hoy no quiere venir; súbele el sueldo o mejora su relación',
  'vill inte komma i dag; höj lönen eller förbättra er relation', 'วันนี้ไม่อยากมาทำงาน โปรดขึ้นค่าจ้างหรือปรับปรุงความสัมพันธ์']),
}
OUT = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_10/localization')


def main():
    import re, os, project
    root = base.B / 'resources/localization'
    catalog = json.loads((root / 'catalog.json').read_text(encoding='utf8'))
    assert [l['locale'] for l in catalog['locales']] == base.LOCALES
    loc = base.B / 'src/OFBLocalization.cs'
    assert os.stat(loc).st_nlink == 2
    current = loc.read_bytes()
    locale_key = int(re.search(rb'LocaleKey=0x([0-9A-F]{16})UL', current).group(1), 16)
    assert base.generate(catalog, locale_key).encode('utf8') == current, 'generator does not reproduce the current key tree'
    assert not {m['source'] for m in catalog['messages']} & set(base.TEXTS), 'already added'
    modules = {r['old']: r['new'] for r in project.current_sources()}
    provenance = json.loads((root / 'provenance.json').read_text(encoding='utf8'))
    locales = {n: json.loads((root / 'locales' / (n + '.json')).read_text(encoding='utf8')) for n in base.LOCALES}
    added = []
    for source, (src, boundary, values) in base.TEXTS.items():
        slots = re.findall(r'\{\d+\}', source)
        assert len(values) == 23 and all(v.strip() and re.findall(r'\{\d+\}', v) == slots for v in values), source
        line = next(i for i, l in enumerate((base.B / src).read_text(encoding='utf8').split('\n'), 1) if '"' + source + '"' in l)
        ident = '%016X' % base.fnv(source)
        private = base.PREFIX + ident
        message = dict(id=ident, source=source, aliases=[], context=[dict(file=modules[src], line=line, boundary=boundary)], private_key=private,
                       private_stbl_key='%016X' % base.fnv(private), stbl_keys=[], format_signature=[[s[1:-1], '', None] for s in slots])
        catalog['messages'].append(message)
        provenance['messages'][ident] = {}
        for name, value in zip(base.LOCALES, values):
            locales[name]['translations'][ident] = value
            provenance['messages'][ident][name] = dict(kind='authored_english' if name == 'en-US' else 'authored_translation', source=source, english=values[0],
                                                       terminology='0.40.10 player text; terms of the original EP3 Lay Off and Complain menus where they fit.')
        added.append(dict(id=ident, private_stbl_key=message['private_stbl_key'], source=source, values=dict(zip(base.LOCALES, values))))
    catalog['messages'].sort(key=lambda m: m['id'])
    base.save(root / 'catalog.json', catalog)
    base.save(root / 'provenance.json', provenance)
    for name, data in locales.items():
        base.save(root / 'locales' / (name + '.json'), data)
    with open(loc, 'r+b') as f:
        f.write(base.generate(catalog, locale_key).encode('utf8'))
        f.truncate()
    assert os.stat(loc).st_nlink == 2
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'added_messages.json').write_text(json.dumps(added, ensure_ascii=False, indent=2), encoding='utf8')
    print('Added', len(added), 'messages in 23 languages')


if __name__ == '__main__':
    main()
