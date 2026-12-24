"""0.40.5 (24/12/2026): four new player texts, authored in the 23 languages of the catalog.
- "Esperando a ser atendido": queue entry of the active Sim waiting for the restaurant host.
- three greyed-out tooltips of mixed businesses (another service of the same visit is running).
Adds catalog messages, locale translations and provenance, and regenerates the numeric key tree of
OFBLocalization.cs IN PLACE (same file object, the src/modules hardlink is kept). The generator is the
one of generate_localization_keys_0303.py; it must first reproduce the current file byte for byte.
The STBL rows themselves are added to the package by tools/package_0405.py. Idempotent: refuses to
run twice."""
from pathlib import Path
import sys, json, os, re
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
from package_mod import fnv
import project

PREFIX = 'Elanvr/OpenForBusiness/Localization:'
LOCALES = ['en-US', 'zh-CHS', 'zh-TW', 'cs-CZ', 'da-DK', 'nl-NL', 'fi-FI', 'fr-FR', 'de-DE', 'el-GR', 'hu-HU', 'it-IT',
           'ja-JP', 'ko-KR', 'no-NO', 'pl-PL', 'pt-PT', 'pt-BR', 'ru-RU', 'es-ES', 'es-MX', 'sv-SE', 'th-TH']
TEXTS = {
 'Esperando a ser atendido': ('src/RestaurantNative.cs', 'interaction-name', [
  'Waiting to Be Served', '等待接待', '等待接待', 'Čeká na obsloužení', 'Venter på at blive betjent', 'Wachten om geholpen te worden',
  'Odottaa palvelua', "Attendre d'être servi", 'Auf Bedienung warten', 'Αναμονή για εξυπηρέτηση', 'Kiszolgálásra vár',
  'In attesa di essere serviti', '案内待ち', '안내 대기 중', 'Venter på å bli betjent', 'Czeka na obsługę', 'À espera de ser atendido',
  'Esperando para ser atendido', 'Ожидание обслуживания', 'Esperando a ser atendido', 'Esperando a ser atendido',
  'Väntar på att bli betjänad', 'รอรับบริการ']),
 'Termina tu visita al restaurante para poder hacer esto.': ('src/MixedBusiness.cs', 'greyed-tooltip', [
  'Finish your restaurant visit to do this.', '请先结束餐厅用餐才能进行此操作。', '請先結束餐廳用餐才能進行此操作。',
  'Pro tuto akci nejprve dokončete návštěvu restaurace.', 'Afslut dit restaurantbesøg for at gøre dette.',
  'Rond uw restaurantbezoek af om dit te doen.', 'Lopeta ensin ravintolakäyntisi tehdäksesi tämän.',
  'Terminez votre visite au restaurant pour faire ceci.', 'Beenden Sie Ihren Restaurantbesuch, um dies zu tun.',
  'Ολοκληρώστε την επίσκεψή σας στο εστιατόριο για να το κάνετε αυτό.', 'Ehhez előbb fejezze be az éttermi látogatást.',
  'Termina la visita al ristorante per poterlo fare.', 'この操作をするには、レストランでの食事を終えてください。',
  '이 작업을 하려면 먼저 레스토랑 방문을 마치세요.', 'Avslutt restaurantbesøket ditt for å gjøre dette.',
  'Zakończ wizytę w restauracji, aby to zrobić.', 'Conclua a sua visita ao restaurante para poder fazer isto.',
  'Termine sua visita ao restaurante para poder fazer isso.', 'Чтобы сделать это, сначала завершите посещение ресторана.',
  'Termina tu visita al restaurante para poder hacer esto.', 'Termina tu visita al restaurante para poder hacer esto.',
  'Avsluta ditt restaurangbesök för att göra detta.', 'จบการใช้บริการร้านอาหารก่อนจึงจะทำสิ่งนี้ได้']),
 'Termina tu servicio de estilismo para poder hacer esto.': ('src/MixedBusiness.cs', 'greyed-tooltip', [
  'Finish your styling service to do this.', '请先完成造型服务才能进行此操作。', '請先完成造型服務才能進行此操作。',
  'Pro tuto akci nejprve dokončete službu stylingu.', 'Afslut din stylingbehandling for at gøre dette.',
  'Rond uw stylingbehandeling af om dit te doen.', 'Lopeta ensin stailauspalvelusi tehdäksesi tämän.',
  'Terminez votre séance de relooking pour faire ceci.', 'Beenden Sie Ihre Styling-Behandlung, um dies zu tun.',
  'Ολοκληρώστε την υπηρεσία styling για να το κάνετε αυτό.', 'Ehhez előbb fejezze be a stílusszolgáltatást.',
  'Termina il servizio di styling per poterlo fare.', 'この操作をするには、スタイリングを終えてください。',
  '이 작업을 하려면 먼저 스타일링 서비스를 마치세요.', 'Avslutt stylingbehandlingen din for å gjøre dette.',
  'Zakończ usługę stylizacji, aby to zrobić.', 'Conclua o seu serviço de estilismo para poder fazer isto.',
  'Termine seu serviço de estilo para poder fazer isso.', 'Чтобы сделать это, сначала завершите услугу стилиста.',
  'Termina tu servicio de estilismo para poder hacer esto.', 'Termina tu servicio de estilismo para poder hacer esto.',
  'Avsluta din stylingbehandling för att göra detta.', 'จบบริการจัดแต่งทรงก่อนจึงจะทำสิ่งนี้ได้']),
 'Paga primero tu compra en la caja para poder hacer esto.': ('src/MixedBusiness.cs', 'greyed-tooltip', [
  'Pay for your purchase at the register first to do this.', '请先在收银台结账才能进行此操作。', '請先在收銀台結帳才能進行此操作。',
  'Pro tuto akci nejprve zaplaťte nákup u pokladny.', 'Betal først for dit køb ved kassen for at gøre dette.',
  'Reken eerst uw aankoop af bij de kassa om dit te doen.', 'Maksa ensin ostoksesi kassalla tehdäksesi tämän.',
  "Payez d'abord vos achats à la caisse pour faire ceci.", 'Bezahlen Sie zuerst Ihren Einkauf an der Kasse, um dies zu tun.',
  'Πληρώστε πρώτα τις αγορές σας στο ταμείο για να το κάνετε αυτό.', 'Ehhez előbb fizesse ki a vásárlást a pénztárnál.',
  'Paga prima i tuoi acquisti alla cassa per poterlo fare.', 'この操作をするには、先にレジで会計を済ませてください。',
  '이 작업을 하려면 먼저 계산대에서 구매 금액을 결제하세요.', 'Betal først for kjøpet ditt i kassen for å gjøre dette.',
  'Najpierw zapłać za zakupy przy kasie, aby to zrobić.', 'Pague primeiro a sua compra na caixa para poder fazer isto.',
  'Pague primeiro sua compra no caixa para poder fazer isso.', 'Чтобы сделать это, сначала оплатите покупку на кассе.',
  'Paga primero tu compra en la caja para poder hacer esto.', 'Paga primero tu compra en la caja para poder hacer esto.',
  'Betala först för ditt köp i kassan för att göra detta.', 'ชำระเงินค่าสินค้าที่เคาน์เตอร์ก่อนจึงจะทำสิ่งนี้ได้']),
}


def generate(catalog, locale_key):
    """generate_localization_keys_0303.py, returning the CRLF text. The locale marker key is the one of the
    current file (renamed after 0.30.3), so it is passed in instead of hashed from the 0.30.3 name."""
    rows = {}
    for m in catalog['messages']:
        for text in [m['source']] + m.get('aliases', []):
            assert text not in rows or rows[text] == m['private_stbl_key']
            rows[text] = m['private_stbl_key']
    items = sorted(rows.items(), key=lambda p: p[0].encode('utf-16-be'))
    q = lambda s: json.dumps(s, ensure_ascii=True)
    code = (B / 'tools/generate_localization_keys_0303.py').read_text(encoding='utf8')
    head = code[code.index("s='''") + 5:code.index("'''\ns+='  public const ulong")]
    s = head
    s += '  public const ulong LocaleKey=0x%016XUL;\n' % locale_key
    a = code.index("s+='''", code.index('LocaleKey=')) + 6
    s += code[a:code.index("'''\nbuckets=", a)]
    buckets = [items[i * len(items) // 4:(i + 1) * len(items) // 4] for i in range(4)]
    s += '  private static ulong Key(string source)\n  {\n'
    for n in range(3):
        s += '   if(string.CompareOrdinal(source,' + q(buckets[n + 1][0][0]) + ')<0)return Key' + str(n) + '(source);\n'
    s += '   return Key3(source);\n  }\n'

    def tree(v, indent):
        if not v:
            return indent + 'return 0;\n'
        mid = len(v) // 2
        text, key = v[mid]
        r = indent + 'c=string.CompareOrdinal(source,' + q(text) + ');\n' + indent + 'if(c==0)return 0x' + key + 'UL;\n'
        if len(v) == 1:
            return r + indent + 'return 0;\n'
        return r + indent + 'if(c<0)\n' + indent + '{\n' + tree(v[:mid], indent + ' ') + indent + '}\n' + indent + 'else\n' + indent + '{\n' + tree(v[mid + 1:], indent + ' ') + indent + '}\n'
    for n, bucket in enumerate(buckets):
        s += '  private static ulong Key' + str(n) + '(string source)\n  {\n   int c;\n' + tree(bucket, '   ') + '  }\n'
    s += ' }\n}\n'
    return s.replace('\n', '\r\n')


def save(path, data):
    """Same layout as the file had (indent 2, UTF-8, its own line ending, final newline), written in place."""
    crlf = b'\r\n' in path.read_bytes()[:4096]
    text = json.dumps(data, ensure_ascii=False, indent=2) + '\n'
    with open(path, 'r+b') as f:
        f.write((text.replace('\n', '\r\n') if crlf else text).encode('utf8'))
        f.truncate()


def main():
    root = B / 'resources/localization'
    cp = root / 'catalog.json'
    catalog = json.loads(cp.read_text(encoding='utf8'))
    assert [l['locale'] for l in catalog['locales']] == LOCALES
    loc = B / 'src/OFBLocalization.cs'
    assert os.stat(loc).st_nlink == 2, 'OFBLocalization.cs hardlink'
    current = loc.read_bytes()
    locale_key = int(re.search(rb'LocaleKey=0x([0-9A-F]{16})UL', current).group(1), 16)
    assert generate(catalog, locale_key).encode('utf8') == current, 'generator does not reproduce the current key tree'
    known = {m['source'] for m in catalog['messages']}
    assert not known & set(TEXTS), 'already added'
    modules = {r['old']: r['new'] for r in project.current_sources()}
    provenance = json.loads((root / 'provenance.json').read_text(encoding='utf8'))
    locales = {name: json.loads((root / 'locales' / (name + '.json')).read_text(encoding='utf8')) for name in LOCALES}
    added = []
    for source, (src, boundary, values) in TEXTS.items():
        assert len(values) == 23 and all(v.strip() for v in values) and '{' not in source
        text = (B / src).read_text(encoding='utf8')
        line = next(i for i, l in enumerate(text.split('\n'), 1) if '"' + source + '"' in l)
        ident = '%016X' % fnv(source)
        private = PREFIX + ident
        message = dict(id=ident, source=source, aliases=[], context=[dict(file=modules[src], line=line, boundary=boundary)],
                       private_key=private, private_stbl_key='%016X' % fnv(private), stbl_keys=[], format_signature=[])
        catalog['messages'].append(message)
        provenance['messages'][ident] = {}
        for name, value in zip(LOCALES, values):
            locales[name]['translations'][ident] = value
            kind = 'authored_english' if name == 'en-US' else 'authored_translation'
            provenance['messages'][ident][name] = dict(kind=kind, source=source, english=values[0],
                                                       terminology='0.40.5 player text authored with the shared English/Spanish context.')
        added.append(dict(id=ident, private_stbl_key=message['private_stbl_key'], source=source, values=dict(zip(LOCALES, values))))
    catalog['messages'].sort(key=lambda m: m['id'])
    save(cp, catalog)
    save(root / 'provenance.json', provenance)
    for name, data in locales.items():
        save(root / 'locales' / (name + '.json'), data)
    with open(loc, 'r+b') as f:
        f.write(generate(catalog, locale_key).encode('utf8'))
        f.truncate()
    assert os.stat(loc).st_nlink == 2
    out = Path('D:/TS3_Modding_Build/OFB/localization_0_40_5')
    out.mkdir(parents=True, exist_ok=True)
    (out / 'added_messages.json').write_text(json.dumps(added, ensure_ascii=False, indent=2), encoding='utf8')
    print('Added', len(added), 'messages in', len(LOCALES), 'languages; key tree regenerated in place')


if __name__ == '__main__':
    main()
