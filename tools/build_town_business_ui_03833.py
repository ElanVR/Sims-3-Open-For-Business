"""Edit Town business bar and business information window (0.38.33).

User request (12/12/2026): in Edit Town, when the selected lot has an active business, add to the lot panel «una barra
con el mismo estilo de fondo que el que tiene la barra donde está el botón de desahuciar» with two buttons in the round
glass style of the hiring window: one opens the schedule of that business, the other a window with «toda la información
importante del negocio».

1. Elanvr.OpenForBusiness.TownBar (ROOT 0xD0FDD000): the EditTownInfoPanel button-group background (54cb7edfcd920a0b,
   the sunken strip behind Evict / Merge / Split) holding two CAS round glass buttons (CASClothingCategory "Delete",
   as in the hiring window) with native icons: stopwatch 526a7a54b0d014fb (schedule, 0x01) and the cash register cba619a263e282f8 (0.38.34, user 12/12/2026: «Cambia el
   icono de i por el de una caja registradora»; 0.38.33 had the "i" 4ad04f6aa2cb1d11)
   (information, 0x02). Same 42 px buttons and spacing as the native groups.
2. Elanvr.OpenForBusiness.BusinessInfo (ROOT 0xD0FDE000): modal window in the family of the hiring / pet / salon windows
   (712x536, title glow, blue panels with white cards, accept in the frame bulge):
   - title (0x08) and lot name (0x0D)
   - header: owner photo on the HUDPetAdoptionEntry plate (0x52), business name (0x50), owner (0x51), today's hours
     (0x54); right: open/closed (0x55) and level (0x56)
   - left card "Resumen" (0x5A): ten lines (0x60..0x69): rank name, stars, next level, customers, value, sales,
     income, expenses, profit, prices
   - right card staff header (0x5B), eight two-line rows: name (0x70+i), post and wage (0x78+i); no-staff line (0x0B)
   - 0.38.40 (user 13/12/2026: no staff cap; «Páginas»): ItemGrid pager on the staff header, as in the hiring window:
     scroll left (0x03), page text «1 / 2» (0x0E), scroll right (0x04); hidden in code while one page is enough
   - accept (0x01)
Texts: catalog messages where they exist; new ones in a private numeric STBL overlay (23 locales), keys in
ui/business_town/scripts/TownBusinessText.cs.
No authored art, no CAS frames (CAS buttons only); every image is installed TS3 artwork referenced by key.

Writes D:/TS3_Modding_Build/OFB/town_business_ui_0_38_40/ (earlier outputs kept as built){layouts, localization, manifest.json} and copies of the
layouts in ui/business_town/layouts/.
"""
from pathlib import Path
import sys,json,hashlib,copy,re,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
import build_business_schedule_ui_0381 as sched
import build_business_schedule_ui_0380 as s0380
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/town_business_ui_0_38_40')
VERSION='0.38.40'
PREVIOUS=Path('D:/TS3_Modding_Build/OFB/town_business_ui_0_38_37/manifest.json')
# 0.38.35 (user 12/12/2026: «Los iconos se ven demaciado grandes dentro del botón»): the CAS glass draws its icon at 0.9
# of the button (30 of the 36 px disc, bench 20261212_133815); 0.65 gives ~23 px, the size of the native icons beside it.
ICON_SCALE='0.65'
BAR_ROOT=0xD0FDD000;BAR='Elanvr.OpenForBusiness.TownBar'
INFO_ROOT=0xD0FDE000;INFO='Elanvr.OpenForBusiness.BusinessInfo'
SCHEDULE_ICON='526a7a54b0d014fb'   # stopwatch
INFO_ICON='cba619a263e282f8'       # cash register (45x45, scaled into the glass like the stopwatch)
STRIP='54cb7edfcd920a0b'           # EditTownInfoPanel button-group background
W,H=712,536;ROWS=8
NAVY='0xff0b246e';TITLE='0xff004479';MUTED='0xff4d6f91';REGULAR='0x062ead04';BOLD10='0x062eae06';BOLD11='0x062eae08'
LOCALES=s0380.LOCALES
def L(*v):assert len(v)==len(LOCALES);return dict(zip(LOCALES,v))
# en, zh-CHS, zh-TW, cs, da, nl, fi, fr, de, el, hu, it, ja, ko, no, pl, pt-PT, pt-BR, ru, es, es-MX, sv, th
TEXTS={
 'Owner':L('Owner: {0}','业主：{0}','業主：{0}','Majitel: {0}','Ejer: {0}','Eigenaar: {0}','Omistaja: {0}','Propriétaire : {0}','Inhaber: {0}','Ιδιοκτήτης: {0}','Tulajdonos: {0}','Proprietario: {0}','オーナー：{0}','소유자: {0}','Eier: {0}','Właściciel: {0}','Proprietário: {0}','Proprietário: {0}','Владелец: {0}','Propietario: {0}','Propietario: {0}','Ägare: {0}','เจ้าของ: {0}'),
 'Today':L('Today: {0}','今天：{0}','今天：{0}','Dnes: {0}','I dag: {0}','Vandaag: {0}','Tänään: {0}','Aujourd\'hui : {0}','Heute: {0}','Σήμερα: {0}','Ma: {0}','Oggi: {0}','今日：{0}','오늘: {0}','I dag: {0}','Dziś: {0}','Hoje: {0}','Hoje: {0}','Сегодня: {0}','Hoy: {0}','Hoy: {0}','I dag: {0}','วันนี้: {0}'),
 'Income':L('Income: §{0}','收入：§{0}','收入：§{0}','Příjmy: §{0}','Indtægter: §{0}','Inkomsten: §{0}','Tulot: §{0}','Recettes : §{0}','Einnahmen: §{0}','Έσοδα: §{0}','Bevétel: §{0}','Entrate: §{0}','収入：§{0}','수입: §{0}','Inntekter: §{0}','Przychody: §{0}','Receitas: §{0}','Receita: §{0}','Доходы: §{0}','Ingresos: §{0}','Ingresos: §{0}','Intäkter: §{0}','รายรับ: §{0}'),
 'Expenses':L('Expenses: §{0}','支出：§{0}','支出：§{0}','Výdaje: §{0}','Udgifter: §{0}','Uitgaven: §{0}','Menot: §{0}','Dépenses : §{0}','Ausgaben: §{0}','Έξοδα: §{0}','Kiadások: §{0}','Spese: §{0}','支出：§{0}','지출: §{0}','Utgifter: §{0}','Wydatki: §{0}','Despesas: §{0}','Despesas: §{0}','Расходы: §{0}','Gastos: §{0}','Gastos: §{0}','Utgifter: §{0}','รายจ่าย: §{0}'),
 'Customers':L('Regular customers: {0}','常客：{0}','常客：{0}','Stálí zákazníci: {0}','Faste kunder: {0}','Vaste klanten: {0}','Kanta-asiakkaat: {0}','Clients habituels : {0}','Stammkunden: {0}','Τακτικοί πελάτες: {0}','Törzsvásárlók: {0}','Clienti abituali: {0}','常連客：{0}','단골손님: {0}','Faste kunder: {0}','Stali klienci: {0}','Clientes habituais: {0}','Clientes frequentes: {0}','Постоянные клиенты: {0}','Clientes habituales: {0}','Clientes frecuentes: {0}','Stamkunder: {0}','ลูกค้าประจำ: {0}'),
 'Sales':L('Sales made: {0}','完成销售：{0}','完成銷售：{0}','Uskutečněné prodeje: {0}','Salg gennemført: {0}','Verkopen: {0}','Myyntejä: {0}','Ventes réalisées : {0}','Verkäufe: {0}','Πωλήσεις: {0}','Eladások: {0}','Vendite effettuate: {0}','販売数：{0}','판매 횟수: {0}','Salg gjennomført: {0}','Zrealizowana sprzedaż: {0}','Vendas efetuadas: {0}','Vendas realizadas: {0}','Продажи: {0}','Ventas realizadas: {0}','Ventas realizadas: {0}','Genomförda köp: {0}','ยอดขาย: {0}'),
 'Prices':L('Prices: {0}','价格：{0}','價格：{0}','Ceny: {0}','Priser: {0}','Prijzen: {0}','Hinnat: {0}','Prix : {0}','Preise: {0}','Τιμές: {0}','Árak: {0}','Prezzi: {0}','価格：{0}','가격: {0}','Priser: {0}','Ceny: {0}','Preços: {0}','Preços: {0}','Цены: {0}','Precios: {0}','Precios: {0}','Priser: {0}','ราคา: {0}'),
 'Staff':L('Staff: {0}','员工：{0}','員工：{0}','Zaměstnanci: {0}','Personale: {0}','Personeel: {0}','Henkilökunta: {0}','Personnel : {0}','Personal: {0}','Προσωπικό: {0}','Személyzet: {0}','Personale: {0}','従業員：{0}','직원: {0}','Ansatte: {0}','Personel: {0}','Pessoal: {0}','Equipe: {0}','Персонал: {0}','Personal: {0}','Personal: {0}','Personal: {0}','พนักงาน: {0}'),
 'NoStaff':L('This business has no employees yet.','这家店还没有员工。','這家店還沒有員工。','Tento podnik zatím nemá žádné zaměstnance.','Denne forretning har endnu ingen ansatte.','Deze zaak heeft nog geen personeel.','Tällä yrityksellä ei ole vielä työntekijöitä.','Cette entreprise n\'a encore aucun employé.','Dieses Geschäft hat noch keine Angestellten.','Αυτή η επιχείρηση δεν έχει ακόμα υπαλλήλους.','Ennek az üzletnek még nincsenek alkalmazottai.','Questa attività non ha ancora dipendenti.','この店にはまだ従業員がいません。','이 가게에는 아직 직원이 없습니다.','Denne forretningen har ingen ansatte ennå.','Ta firma nie ma jeszcze pracowników.','Este negócio ainda não tem funcionários.','Este negócio ainda não tem funcionários.','В этом заведении пока нет сотрудников.','Este negocio todavía no tiene empleados.','Este negocio todavía no tiene empleados.','Den här affären har inga anställda än.','ธุรกิจนี้ยังไม่มีพนักงาน'),
 'Summary':L('Summary','概况','概況','Přehled','Oversigt','Overzicht','Yhteenveto','Résumé','Übersicht','Σύνοψη','Áttekintés','Riepilogo','概要','요약','Oversikt','Podsumowanie','Resumo','Resumo','Сводка','Resumen','Resumen','Översikt','สรุป'),
 'Wage':L('§{0}/h','§{0}/小时','§{0}/小時','§{0}/h','§{0}/t','§{0}/u','§{0}/h','§{0}/h','§{0}/Std.','§{0}/ώρα','§{0}/óra','§{0}/h','§{0}/時','§{0}/시간','§{0}/t','§{0}/godz.','§{0}/h','§{0}/h','§{0}/ч','§{0}/h','§{0}/h','§{0}/h','§{0}/ชม.'),
 'AutoOn':L('Automatic opening on','自动营业已开启','自動營業已開啟','Automatické otevírání zapnuto','Automatisk åbning slået til','Automatisch openen aan','Automaattinen avaaminen päällä','Ouverture automatique activée','Automatische Öffnung an','Αυτόματο άνοιγμα ενεργό','Automatikus nyitás bekapcsolva','Apertura automatica attiva','自動営業オン','자동 영업 켜짐','Automatisk åpning på','Automatyczne otwieranie włączone','Abertura automática ativada','Abertura automática ativada','Автооткрытие включено','Apertura automática activada','Apertura automática activada','Automatisk öppning på','เปิดร้านอัตโนมัติ: เปิด'),
 'AutoOff':L('Automatic opening off','自动营业已关闭','自動營業已關閉','Automatické otevírání vypnuto','Automatisk åbning slået fra','Automatisch openen uit','Automaattinen avaaminen pois','Ouverture automatique désactivée','Automatische Öffnung aus','Αυτόματο άνοιγμα ανενεργό','Automatikus nyitás kikapcsolva','Apertura automatica disattivata','自動営業オフ','자동 영업 꺼짐','Automatisk åpning av','Automatyczne otwieranie wyłączone','Abertura automática desativada','Abertura automática desativada','Автооткрытие выключено','Apertura automática desactivada','Apertura automática desactivada','Automatisk öppning av','เปิดร้านอัตโนมัติ: ปิด'),
 # 0.38.36 (user 12/12/2026): community businesses (owner line, schedule hint) and owner succession.
 'CommunityOwner':L('Community business','社区商店','社區商店','Komunitní podnik','Fællesskabsforretning','Gemeenschapszaak','Yhteisön liike','Commerce communautaire','Gemeinschaftsgeschäft','Κοινοτική επιχείρηση','Közösségi üzlet','Attività comunitaria','コミュニティの店','커뮤니티 업소','Fellesskapsbedrift','Firma społeczności','Negócio comunitário','Negócio comunitário','Общественный бизнес','Negocio comunitario','Negocio comunitario','Gemensamt företag','ธุรกิจชุมชน'),
 'CommunityHint':L('Community business: it opens and closes on its own following these hours. Same opening and closing time = open 24 hours. Click a day to make it a day off.','社区商店：会按此时间表自动营业和打烊。开门与打烊时间相同 = 24 小时营业。点击某一天可将其设为休息日。','社區商店：會依此時間表自動營業和打烊。開門與打烊時間相同 = 24 小時營業。點選某一天可將其設為休息日。','Komunitní podnik: otevírá a zavírá sám podle této doby. Stejný čas otevření a zavření = otevřeno 24 hodin. Kliknutím na den z něj uděláte volný den.','Fællesskabsforretning: den åbner og lukker selv efter disse tider. Samme åbnings- og lukketid = åbent døgnet rundt. Klik på en dag for at gøre den til fridag.','Gemeenschapszaak: gaat vanzelf open en dicht volgens dit rooster. Zelfde openings- en sluitingstijd = 24 uur open. Klik op een dag om er een vrije dag van te maken.','Yhteisön liike: avautuu ja sulkeutuu itsestään näiden aikojen mukaan. Sama avaamis- ja sulkemisaika = auki ympäri vuorokauden. Napsauta päivää tehdäksesi siitä vapaapäivän.','Commerce communautaire : il ouvre et ferme tout seul selon ces horaires. Même heure d\'ouverture et de fermeture = ouvert 24 h/24. Cliquez sur un jour pour en faire un jour de repos.','Gemeinschaftsgeschäft: Es öffnet und schließt selbst nach diesen Zeiten. Gleiche Öffnungs- und Schließzeit = 24 Stunden geöffnet. Klicke auf einen Tag, um ihn zum Ruhetag zu machen.','Κοινοτική επιχείρηση: ανοίγει και κλείνει μόνη της με αυτό το ωράριο. Ίδια ώρα ανοίγματος και κλεισίματος = ανοιχτά 24 ώρες. Κάντε κλικ σε μια μέρα για να γίνει ρεπό.','Közösségi üzlet: magától nyit és zár ezen időpontok szerint. Azonos nyitási és zárási idő = 24 órás nyitva tartás. Kattints egy napra, hogy szünnap legyen.','Attività comunitaria: apre e chiude da sola secondo questi orari. Stessa ora di apertura e chiusura = aperta 24 ore. Fai clic su un giorno per renderlo giorno di riposo.','コミュニティの店：この営業時間に従って自動で開店・閉店します。開店と閉店が同じ時刻 = 24時間営業。曜日をクリックすると定休日になります。','커뮤니티 업소: 이 시간표에 따라 스스로 열고 닫습니다. 여는 시간과 닫는 시간이 같으면 24시간 영업입니다. 요일을 클릭하면 휴무일이 됩니다.','Fellesskapsbedrift: den åpner og stenger selv etter disse tidene. Samme åpnings- og stengetid = døgnåpent. Klikk på en dag for å gjøre den til fridag.','Firma społeczności: otwiera się i zamyka sama według tych godzin. Ta sama godzina otwarcia i zamknięcia = otwarte całą dobę. Kliknij dzień, aby był dniem wolnym.','Negócio comunitário: abre e fecha sozinho seguindo este horário. Mesma hora de abertura e fecho = aberto 24 horas. Clique num dia para o tornar dia de folga.','Negócio comunitário: abre e fecha sozinho seguindo este horário. Mesmo horário de abertura e fechamento = aberto 24 horas. Clique em um dia para torná-lo folga.','Общественный бизнес: открывается и закрывается сам по этому расписанию. Одинаковое время открытия и закрытия = круглосуточно. Нажмите на день, чтобы сделать его выходным.','Negocio comunitario: abre y cierra solo según este horario. Misma hora de apertura y cierre = abierto las 24 horas. Haz clic en un día para que sea de descanso.','Negocio comunitario: abre y cierra solo según este horario. Misma hora de apertura y cierre = abierto las 24 horas. Haz clic en un día para que sea de descanso.','Gemensamt företag: det öppnar och stänger själv enligt dessa tider. Samma öppnings- och stängningstid = öppet dygnet runt. Klicka på en dag för att göra den till ledig dag.','ธุรกิจชุมชน: เปิดและปิดเองตามเวลานี้ เวลาเปิดและปิดเท่ากัน = เปิด 24 ชั่วโมง คลิกที่วันเพื่อตั้งเป็นวันหยุด'),
 'Inherited':L('{0} inherits {1}.','{0} 继承了{1}。','{0} 繼承了{1}。','{0} dědí podnik {1}.','{0} arver {1}.','{0} erft {1}.','{0} perii liikkeen {1}.','{0} hérite de {1}.','{0} erbt {1}.','Ο/Η {0} κληρονομεί την επιχείρηση {1}.','{0} örökli: {1}.','{0} eredita {1}.','{0}が{1}を相続しました。','{0} 님이 {1}을(를) 상속받았습니다.','{0} arver {1}.','{0} dziedziczy firmę {1}.','{0} herda {1}.','{0} herda {1}.','{0} наследует бизнес «{1}».','{0} hereda «{1}».','{0} hereda «{1}».','{0} ärver {1}.','{0} ได้รับมรดก {1}'),
 'Ended':L('{0} has closed for good: nobody was left to inherit it.','{0} 已永久关闭：没有人可以继承。','{0} 已永久關閉：沒有人可以繼承。','{0} definitivně zavřel: nezůstal nikdo, kdo by ho zdědil.','{0} er lukket for altid: der var ingen tilbage til at arve den.','{0} is voorgoed gesloten: er was niemand meer om het te erven.','{0} on suljettu lopullisesti: kukaan ei voinut periä sitä.','{0} a fermé définitivement : il ne restait personne pour en hériter.','{0} hat für immer geschlossen: Niemand war mehr da, der es erben konnte.','Η επιχείρηση {0} έκλεισε οριστικά: δεν έμεινε κανείς να την κληρονομήσει.','{0} végleg bezárt: nem maradt senki, aki örökölhetné.','{0} ha chiuso per sempre: non è rimasto nessuno a ereditarla.','{0}は閉店しました。相続できる人がいません。','{0}이(가) 영구 폐업했습니다. 상속받을 사람이 없습니다.','{0} har stengt for godt: det var ingen igjen til å arve den.','{0} zamknięto na zawsze: nie został nikt, kto mógłby ją odziedziczyć.','{0} fechou definitivamente: não ficou ninguém para o herdar.','{0} fechou definitivamente: não sobrou ninguém para herdá-lo.','«{0}» закрыт навсегда: не осталось никого, кто мог бы его унаследовать.','«{0}» ha cerrado definitivamente: no queda nadie que pueda heredarlo.','«{0}» cerró definitivamente: no queda nadie que pueda heredarlo.','{0} har stängt för gott: det fanns ingen kvar som kunde ärva det.','{0} ปิดถาวรแล้ว: ไม่มีใครเหลือให้รับมรดก'),
}
def key(name):return fnv('Elanvr.OFB03833.TownBusiness.'+name)
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
own=sched.own_prop
def cid(o):p=own(o,'ControlID');return int(p.get('value'),0)if p is not None else None
def comment(o):p=own(o,'Comment');return(p.get('value')or'')if p is not None else''
def glass(icon):
 g=copy.deepcopy(next(x for x in sched.native_layout('CASClothingCategory').iter('object')if comment(x)=='Delete'and x.get('cls')=='Sims3IconButton'))
 i=next(x for x in g.iter('object')if x.get('cls')=='IconDrawable');own(i,'Image').set('key',ui.imagekey(icon));own(i,'Scale').set('value',ICON_SCALE)
 tip=own(g,'TooltipText')
 if tip is not None:g.remove(tip)
 return g
def finish(g,c,root,name,dest):
 for o in c.iter('object'):
  t=own(o,'ButtonType')
  if t is not None and t.get('value')=='3':t.set('value','2')
 order=[cid(o)-root for o in c.iter('object')if cid(o)is not None and root<cid(o)<root+0x1000]
 assert len(order)==len(set(order)),'duplicate ControlID'
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);p=O/(name+'.xml');E.ElementTree(g).write(p,encoding='utf-8',xml_declaration=True)
 dest.mkdir(parents=True,exist_ok=True);(dest/p.name).write_bytes(p.read_bytes())
 import native_image_index as nii
 idx=nii.index();used=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:([0-9a-f]{16})',E.tostring(g,encoding='unicode'))))
 unknown=[u for u in used if u not in idx];assert not unknown,unknown
 return dict(type=0x025c95b6,group=0,instance=fnv(name),file=p.name,sha256=sha(p),name=name,controls=len(order),images=len(used),replaces_sha256=None),set(order)
def bar():
 ui.ROOT=BAR_ROOT;sched.ROOT=BAR_ROOT;BW,BH=89,51
 g,c=ui.layout(BAR,0,BW,BH);root=g.find('object');fill=own(root,'FillDrawable')
 if fill is not None:root.remove(fill)
 strip=copy.deepcopy(next(x for x in sched.native_layout('EditTownInfoPanel').iter('object')if x.get('cls')=='Window'and cid(x)==0 and STRIP in E.tostring(x,encoding='unicode')))
 for p in('ControlID','Area'):
  q=own(strip,p)
  if q is not None:strip.remove(q)
 ui.prop(strip,'ControlID','0xeec1b001','uint32',hex(BAR_ROOT+0x10));ui.prop(strip,'Area','0xeec1b005','rectf','0,0,%d,%d'%(BW,BH))
 f=own(strip,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|0x10))   # ignore mouse: the strip is decoration
 c.append(strip)
 # Native buttons sit 5 px below the strip top, 3 px in, 43 px apart (Evict 10..52 / Merge 53..95 in a strip from 7).
 # 0.38.35 (user: «pon primero el de la caja registradora y luego el del reloj»): information first, schedule second; the
 # control IDs stay (0x01 schedule, 0x02 information).
 sched.adopt(c,glass(INFO_ICON),2,(3,5,45,47));sched.adopt(c,glass(SCHEDULE_ICON),1,(46,5,88,47))
 r,ids=finish(g,c,BAR_ROOT,BAR,B/'ui/business_town/layouts');assert{1,2,0x10}<=ids;r['size']=[BW,BH];return r
def info():
 ui.ROOT=INFO_ROOT;sched.ROOT=INFO_ROOT
 g,c=ui.layout(INFO,0,W,H,dialog=True);root=g.find('object');sched.native_root(root)
 # 0.38.37 (user 13/12/2026: «el marco que le asignaste tiene espacio para un botón (X), hay un marco que no tiene ese espacio»):
 # the window only has the accept check, so it takes the frame of the native one-button dialogs (SimpleMessageDialogPretty,
 # f27639c6ffaa8555: single bulge for the check), keeping the rest of the AcceptCancelDialog root properties.
 root.remove(sched.own_prop(root,'DialogDrawable'));one=copy.deepcopy(sched.own_prop(sched.native_layout('SimpleMessageDialogPretty').find('object'),'DialogDrawable'))
 assert 'f27639c6ffaa8555' in E.tostring(one,encoding='unicode');root.insert(len(root)-1,one)
 def text(id,r,align=0,font=REGULAR,color=NAVY,wrap=0):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  ui.prop(n,'TextFont','0xeec1b00e','uint32',font);ui.prop(n,'TextColor','0x6f43fccd','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013')
  ui.prop(n,'WordWrap','0x6f43fcd1','uint32',wrap);ui.prop(n,'Overflow','0x6f43fcd2','uint32',2);return n
 def panel(id,r,image,border=.333333343,scale=2):
  n=ui.node(c,'Window',id,r);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');ui.prop(n,'FillColor','0xeec1b006','uint32','0x00000000')
  p=E.SubElement(n,'prop',name='FillDrawable',propid='0xeec1b007',type='object');d=E.SubElement(p,'object',cls='StdDrawable',clsid='0xb03c196f')
  p=E.SubElement(d,'prop',name='Image',propid='0x0f3ac75e',type='image',count='8')
  for k in range(8):E.SubElement(p,'value',type='image',key=ui.imagekey(image)if k==0 and image else'')
  ui.prop(d,'ScaleType','0xef3c000a','uint32',scale);ui.prop(d,'ScaleFactor','0xef3c000b','pointf','1,1')
  p=E.SubElement(d,'prop',name='ScaleArea',propid='0xef3c000c',type='struct');s=E.SubElement(p,'struct',cls='Borders',clsid='Borders')
  b=border if isinstance(border,tuple)else(border,)*4
  for k,side in enumerate(('Left','Top','Right','Bottom'),1):ui.prop(s,side,str(k),'float',b[k-1])
  return n
 def picture(id,r,key=''):n=ui.picture(c,id,r,key);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x2013');return n
 keys={}
 def full(prefix,layout):
  if prefix in keys:return keys[prefix]
  s=E.tostring(sched.native_layout(layout),encoding='unicode');m=sorted(set(re.findall(r'2f7d0004:[0-9a-f]{8}:(%s[0-9a-f]{%d})'%(prefix,16-len(prefix)),s)))
  assert len(m)==1,(prefix,layout,m);keys[prefix]=m[0];return m[0]
 PLATE=full('bd966270','HUDPetAdoptionEntry')
 BLUE=full('c23fc72b','HUDPetAdoptionDialog');WHITE=full('35fd137c','HUDPetAdoptionDialog')
 SMOOTH=(.333333343,.05,.333333343,.05)
 LX0,LX1,RX0,RX1=22,356,364,W-35
 HT,HB=62,158;PT,PB=166,H-74
 panel(0,(150,2,W-150,54),full('54c62bb0','HUDPetAdoptionDialog'))
 text(8,(170,6,W-170,32),1,BOLD11,TITLE);text(0x0D,(170,29,W-170,49),1,REGULAR,TITLE)
 # Header: owner photo, business name, owner, today's hours; status and level on the right.
 panel(0x700,(LX0,HT,RX1,HB),BLUE,SMOOTH);panel(0x800,(LX0+8,HT+8,RX1-8,HB-8),WHITE)
 panel(0x805,(LX0+16,HT+12,LX0+88,HT+84),PLATE,.3);picture(0x52,(LX0+19,HT+15,LX0+85,HT+81))
 tx=LX0+102;rx=RX1-20
 text(0x50,(tx,HT+14,rx-190,HT+38),0,BOLD11,TITLE)
 text(0x51,(tx,HT+38,rx-190,HT+60),0,REGULAR)
 text(0x54,(tx,HT+60,rx,HT+82),0,REGULAR,MUTED)
 text(0x55,(rx-180,HT+14,rx,HT+38),2,BOLD11,TITLE)
 text(0x56,(rx-180,HT+38,rx,HT+60),2,REGULAR)
 # Left card: summary lines.
 panel(0x701,(LX0,PT,LX1,PB),BLUE,SMOOTH);LC=(LX0+10,PT+8,LX1-10,PB-8);panel(0x801,LC,WHITE)
 text(0x5A,(LC[0]+14,LC[1]+8,LC[2]-12,LC[1]+28),0,BOLD10)
 # The next-level sentence takes two lines (bench 20261212_124606: one line cut it with "...").
 RS=22;y=LC[1]+32
 for k in range(10):
  h=2*RS if k==2 else RS;text(0x60+k,(LC[0]+16,y,LC[2]-12,y+h),0,REGULAR,MUTED if k==2 else NAVY,1 if k==2 else 0);y+=h
 assert y<=LC[3]-4,('summary reaches the card bottom',y,LC[3])
 # Right card: staff.
 panel(0x702,(RX0,PT,RX1,PB),BLUE,SMOOTH);RC=(RX0+10,PT+8,RX1-10,PB-8);panel(0x802,RC,WHITE)
 # 0.38.40: the pager takes the right end of the staff header (ItemGrid arrows 22x23, as in the hiring window).
 X1=RC[2]-12;text(0x5B,(RC[0]+14,RC[1]+8,X1-100,RC[1]+28),0,BOLD10)
 arrows=sched.native_layout('ItemGrid')
 def arrow(name,id,area):
  o=sched.adopt(c,copy.deepcopy(next(x for x in arrows.iter('object')if comment(x)==name and x.get('cls')=='Button')),id,area);g2=own(o,'ButtonGroupID')
  if g2 is not None:g2.set('value','0')
  f=own(o,'WindowFlags');f.set('value','0x%08x'%(int(f.get('value'),0)|1));return o
 ay=RC[1]+6;arrow('Scroll left',3,(X1-96,ay,X1-74,ay+23));text(0x0E,(X1-70,ay-1,X1-26,ay+24),1,REGULAR);arrow('Scroll right',4,(X1-22,ay,X1,ay+23))
 SR=30;s0=RC[1]+32
 for i in range(ROWS):
  y=s0+i*SR;text(0x70+i,(RC[0]+16,y,RC[2]-12,y+16),0,BOLD10);text(0x78+i,(RC[0]+16,y+14,RC[2]-12,y+29),0,REGULAR,MUTED)
 assert s0+ROWS*SR<=RC[3]+2,('staff rows reach the card bottom',s0+ROWS*SR,RC[3])
 text(0x0B,(RC[0]+20,s0,RC[2]-20,s0+80),1,REGULAR,MUTED,1)
 # Same place as the check of SimpleMessageDialogPretty (-70,-69,-14,-13), centred in that frame's bulge.
 sched.adopt(c,sched.accept(),1,(W-70,H-69,W-14,H-13))
 r,ids=finish(g,c,INFO_ROOT,INFO,B/'ui/business_town/layouts')
 need={1,3,4,8,0x0B,0x0D,0x0E,0x50,0x51,0x52,0x54,0x55,0x56,0x5A,0x5B}|{0x60+k for k in range(10)}|{0x70+i for i in range(ROWS)}|{0x78+i for i in range(ROWS)}
 assert need<=ids,sorted(hex(x)for x in need-ids);r['size']=[W,H];return r
def strings():
 catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales'];assert[l['locale']for l in catalog]==LOCALES
 for name,values in TEXTS.items():
  assert set(values)==set(LOCALES),name
  ph=set(re.findall(r'\{\d\}',values['en-US']))
  for code,v in values.items():assert v.strip()and set(re.findall(r'\{\d\}',v))==ph,(name,code,v)
 loc=O/'localization';loc.mkdir(exist_ok=True);root=fnv('Elanvr.OFB03833.TownBusiness.Strings')&0x00ffffffffffffff;out=[]
 for l in catalog:
  code=l['locale'];table={key(n):v[code]for n,v in TEXTS.items()};raw=s0380.write_table(table);assert s0380.read_table(raw)==table
  t=loc/('TownBusiness_'+code+'.stbl');t.write_bytes(raw);stbl=l['stbl'];stbl=int(stbl,16)if isinstance(stbl,str)else stbl
  out.append(dict(type=0x220557da,group=0,instance=(stbl<<56)|root,file=t.relative_to(O).as_posix(),sha256=sha(t),locale=code,entries=len(table),replaces_sha256=None))
 cs=['// Generated by tools/build_town_business_ui_03833.py: private STBL keys (23 locales).','namespace Elanvr.OpenForBusiness','{',' internal static class TownBusinessText',' {']
 for n,v in TEXTS.items():cs.append('  internal const ulong %s=0x%016XUL; // %s'%(n,key(n),v['es-ES']))
 cs+=['  internal static string Text(ulong key,params object[] args){string value=Sims3.SimIFace.StringTable.GetLocalizedString(key)??string.Empty;return args==null||args.Length==0?value:string.Format(System.Globalization.CultureInfo.InvariantCulture,value,args);}',' }','}','']
 target=B/'ui/business_town/scripts/TownBusinessText.cs';target.parent.mkdir(parents=True,exist_ok=True);text='\r\n'.join(cs)
 if not target.exists()or target.read_text(encoding='utf-8-sig')!=text:
  # In place (keeps the src/ hardlink once project.py sync created it).
  if target.exists():
   with open(target,'r+b')as f:f.seek(0);f.write(text.encode('utf8'));f.truncate()
  else:target.write_bytes(text.encode('utf8'))
 return out
def main():
 O.mkdir(parents=True,exist_ok=True)
 rb=bar();ri=info();rs=strings()
 # Resources already released replace those of the previous release (same keys): replaces_sha256 = its bytes.
 prev={(r['type'],r['group'],r['instance']):r['sha256']for r in json.loads(PREVIOUS.read_text(encoding='utf8'))['resources']}
 for r in[rb,ri]+rs:r['replaces_sha256']=prev[(r['type'],r['group'],r['instance'])]
 (O/'manifest.json').write_text(json.dumps(dict(version=VERSION,layouts=[BAR,INFO],bar_root=BAR_ROOT,info_root=INFO_ROOT,resources=[rb,ri]+rs,texts=TEXTS),indent=1,ensure_ascii=False),encoding='utf8')
 print('Town business UI: bar %d controls, info %d controls, %d STBL; %s %s'%(rb['controls'],ri['controls'],len(rs),rb['sha256'][:12],ri['sha256'][:12]))
if __name__=='__main__':main()
