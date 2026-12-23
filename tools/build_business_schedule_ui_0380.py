"""0.38.0 "Horario del negocio": weekly opening schedule dialog (layout, art, texts).

User request (6/12/2026): a new interaction in the "Negocio..." pie menu to choose
which weekdays and from what hour to what hour the business opens, so it opens on
its own and the employees arrive at those hours; a nice UI; days off allowed.

TS2 has no weekly schedule (OFB only has the manual Open/Close sign), so this is a
new, approved-by-request feature. The panel follows the native TS3 look already used
by "Información del negocio" (tools/build_business_layouts.py): native panel and
button skins referenced by key (no TS3 artwork copied). Only four small indicator
pictures (day on/off, checkbox on/off) are drawn here.

Every new visible text goes through a private numeric STBL overlay
(StringTable.GetLocalizedString(key)), authored for the 23 TS3 locales, like the
0.37.0 massage/lemonade strings: no catalog literal is introduced. Day names and
clock times come from the game itself (SimClockUtils), already localized.

Writes:
  D:/TS3_Modding_Build/OFB/business_schedule_0_38_0/{assets,localization}/...
  ui/business_schedule/layouts/source/Elanvr.OpenForBusiness.BusinessSchedule.xml
  ui/business_schedule/scripts/BusinessScheduleText.cs (generated key table)
"""
from pathlib import Path
import sys,json,hashlib,re,xml.etree.ElementTree as E
from PIL import Image,ImageDraw
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_business_layouts as ui
from build_localization_stbl_0300 import write_table,read_table
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/business_schedule_0_38_0');ROOT=0xD0FBD000;NAME='Elanvr.OpenForBusiness.BusinessSchedule'
W,H=600,548
ROW0,ROWH,ROWS=150,38,7
# Columns (x ranges): day, opens (< text >), closes (< text >), hours.
DAY=(62,192);OPEN=(206,346);CLOSE=(360,500);HRS=(504,576)

LOCALES=['en-US','zh-CHS','zh-TW','cs-CZ','da-DK','nl-NL','fi-FI','fr-FR','de-DE','el-GR','hu-HU','it-IT','ja-JP','ko-KR','no-NO','pl-PL','pt-PT','pt-BR','ru-RU','es-ES','es-MX','sv-SE','th-TH']
def L(en,zhs,zht,cs,da,nl,fi,fr,de,el,hu,it,ja,ko,no,pl,ptpt,ptbr,ru,es,mx,sv,th):
 return dict(zip(LOCALES,[en,zhs,zht,cs,da,nl,fi,fr,de,el,hu,it,ja,ko,no,pl,ptpt,ptbr,ru,es,mx,sv,th]))
TEXTS={
 'MenuName':L('Business Hours','营业时间','營業時間','Otevírací doba','Åbningstider','Openingstijden','Aukioloajat','Horaires d’ouverture','Öffnungszeiten','Ωράριο λειτουργίας','Nyitvatartás','Orari di apertura','営業時間','영업 시간','Åpningstider','Godziny otwarcia','Horário do negócio','Horário de funcionamento','Часы работы','Horario del negocio','Horario del negocio','Öppettider','เวลาทำการ'),
 'AutoOpen':L('Open and close automatically on this schedule','按此时间表自动营业和打烊','依此時間表自動營業和打烊','Otevírat a zavírat automaticky podle této doby','Åbn og luk automatisk efter disse tider','Automatisch openen en sluiten volgens dit rooster','Avaa ja sulje automaattisesti näiden aikojen mukaan','Ouvrir et fermer automatiquement selon ces horaires','Automatisch nach diesen Zeiten öffnen und schließen','Αυτόματο άνοιγμα και κλείσιμο με αυτό το ωράριο','Automatikus nyitás és zárás e szerint','Apri e chiudi automaticamente con questi orari','この時間で自動的に開店・閉店する','이 시간에 맞춰 자동으로 열고 닫기','Åpne og stenge automatisk etter disse tidene','Otwieraj i zamykaj automatycznie według tych godzin','Abrir e fechar automaticamente neste horário','Abrir e fechar automaticamente neste horário','Открывать и закрывать автоматически по этому графику','Abrir y cerrar automáticamente según este horario','Abrir y cerrar automáticamente según este horario','Öppna och stäng automatiskt enligt dessa tider','เปิดและปิดอัตโนมัติตามเวลานี้'),
 'Day':L('Day','日期','日期','Den','Dag','Dag','Päivä','Jour','Tag','Ημέρα','Nap','Giorno','曜日','요일','Dag','Dzień','Dia','Dia','День','Día','Día','Dag','วัน'),
 'Opens':L('Opens','开门','開門','Otevírá','Åbner','Opent','Avautuu','Ouverture','Öffnet','Ανοίγει','Nyit','Apre','開店','개점','Åpner','Otwarcie','Abre','Abre','Открытие','Abre','Abre','Öppnar','เปิด'),
 'Closes':L('Closes','关门','關門','Zavírá','Lukker','Sluit','Sulkeutuu','Fermeture','Schließt','Κλείνει','Zár','Chiude','閉店','폐점','Stenger','Zamknięcie','Fecha','Fecha','Закрытие','Cierra','Cierra','Stänger','ปิด'),
 'Hours':L('Hours','小时','小時','Hodiny','Timer','Uren','Tunnit','Heures','Stunden','Ώρες','Órák','Ore','時間','시간','Timer','Godziny','Horas','Horas','Часы','Horas','Horas','Timmar','ชั่วโมง'),
 'DayOff':L('Day off','休息日','休息日','Volný den','Fridag','Vrije dag','Vapaapäivä','Jour de repos','Ruhetag','Ημέρα αργίας','Szünnap','Giorno di riposo','定休日','휴무일','Fridag','Dzień wolny','Dia de folga','Dia de folga','Выходной','Día libre','Día libre','Ledig dag','วันหยุด'),
 'HoursValue':L('{0} h','{0} 小时','{0} 小時','{0} h','{0} t','{0} u','{0} h','{0} h','{0} Std.','{0} ώρ.','{0} ó','{0} h','{0}時間','{0}시간','{0} t','{0} godz.','{0} h','{0} h','{0} ч','{0} h','{0} h','{0} tim','{0} ชม.'),
 'CopyAll':L('Copy {0} to the whole week','将{0}复制到整周','將{0}複製到整週','Kopírovat {0} na celý týden','Kopiér {0} til hele ugen','{0} kopiëren naar de hele week','Kopioi {0} koko viikolle','Copier {0} sur toute la semaine','{0} für die ganze Woche übernehmen','Αντιγραφή: {0} για όλη την εβδομάδα','{0} másolása az egész hétre','Copia {0} su tutta la settimana','{0}を毎日にコピー','{0}을(를) 한 주 전체에 복사','Kopier {0} til hele uken','Skopiuj {0} na cały tydzień','Copiar {0} para toda a semana','Copiar {0} para a semana toda','Скопировать {0} на всю неделю','Copiar {0} a toda la semana','Copiar {0} a toda la semana','Kopiera {0} till hela veckan','คัดลอก{0}ไปทั้งสัปดาห์'),
 'Summary':L('{0} days open · {1} h a week','每周营业 {0} 天 · {1} 小时','每週營業 {0} 天 · {1} 小時','Otevřeno {0} dní · {1} h týdně','Åbent {0} dage · {1} t om ugen','{0} dagen open · {1} u per week','Auki {0} päivää · {1} h viikossa','Ouvert {0} jours · {1} h par semaine','{0} Tage geöffnet · {1} Std. pro Woche','Ανοιχτά {0} ημέρες · {1} ώρ. την εβδομάδα','Nyitva {0} nap · heti {1} ó','Aperto {0} giorni · {1} h a settimana','週{0}日営業・週{1}時間','주 {0}일 영업 · 주 {1}시간','Åpent {0} dager · {1} t i uken','Otwarte {0} dni · {1} godz. tygodniowo','{0} dias abertos · {1} h por semana','{0} dias abertos · {1} h por semana','Открыто {0} дн. · {1} ч в неделю','{0} días abiertos · {1} h por semana','{0} días abiertos · {1} h por semana','Öppet {0} dagar · {1} tim i veckan','เปิด {0} วัน · {1} ชม. ต่อสัปดาห์'),
 'AllClosed':L('Every day is a day off: the business will not open on its own.','每天都是休息日：店铺不会自动营业。','每天都是休息日：店鋪不會自動營業。','Všechny dny jsou volné: podnik se sám neotevře.','Alle dage er fridage: forretningen åbner ikke af sig selv.','Elke dag is een vrije dag: de zaak gaat niet vanzelf open.','Kaikki päivät ovat vapaapäiviä: liike ei avaudu itsestään.','Tous les jours sont des jours de repos : le commerce n’ouvrira pas tout seul.','Jeder Tag ist ein Ruhetag: Das Geschäft öffnet nicht von selbst.','Όλες οι ημέρες είναι αργίες: η επιχείρηση δεν θα ανοίξει μόνη της.','Minden nap szünnap: az üzlet magától nem nyit ki.','Ogni giorno è di riposo: l’attività non aprirà da sola.','すべて定休日です。お店は自動では開店しません。','모든 요일이 휴무일입니다. 가게가 자동으로 열리지 않습니다.','Alle dager er fridager: forretningen åpner ikke av seg selv.','Wszystkie dni są wolne: firma nie otworzy się sama.','Todos os dias são de folga: o negócio não abrirá sozinho.','Todos os dias são de folga: o negócio não vai abrir sozinho.','Все дни выходные: бизнес не откроется сам.','Todos los días son libres: el negocio no abrirá solo.','Todos los días son libres: el negocio no abrirá solo.','Alla dagar är lediga: verksamheten öppnar inte av sig själv.','ทุกวันเป็นวันหยุด: ร้านจะไม่เปิดเอง'),
 'Hint':L('Employees arrive 30 minutes before opening. Click a day to make it a day off.','员工会在开门前 30 分钟到达。点击某一天可将其设为休息日。','員工會在開門前 30 分鐘抵達。點選某一天可將其設為休息日。','Zaměstnanci přicházejí 30 minut před otevřením. Klepnutím na den z něj uděláte volný den.','Medarbejderne kommer 30 minutter før åbning. Klik på en dag for at gøre den til fridag.','Werknemers komen 30 minuten voor opening. Klik op een dag om er een vrije dag van te maken.','Työntekijät saapuvat 30 minuuttia ennen avaamista. Napsauta päivää tehdäksesi siitä vapaapäivän.','Les employés arrivent 30 minutes avant l’ouverture. Cliquez sur un jour pour en faire un jour de repos.','Angestellte kommen 30 Minuten vor der Öffnung. Klicke auf einen Tag, um ihn zum Ruhetag zu machen.','Οι υπάλληλοι έρχονται 30 λεπτά πριν το άνοιγμα. Κάνε κλικ σε μια ημέρα για να γίνει αργία.','Az alkalmazottak 30 perccel nyitás előtt érkeznek. Kattints egy napra, hogy szünnap legyen.','I dipendenti arrivano 30 minuti prima dell’apertura. Clicca su un giorno per renderlo di riposo.','従業員は開店の30分前に到着します。曜日をクリックすると定休日になります。','직원은 개점 30분 전에 도착합니다. 요일을 클릭하면 휴무일로 바뀝니다.','De ansatte kommer 30 minutter før åpning. Klikk på en dag for å gjøre den til fridag.','Pracownicy przychodzą 30 minut przed otwarciem. Kliknij dzień, aby ustawić go jako wolny.','Os funcionários chegam 30 minutos antes da abertura. Clica num dia para o tornar dia de folga.','Os funcionários chegam 30 minutos antes da abertura. Clique em um dia para torná-lo dia de folga.','Сотрудники приходят за 30 минут до открытия. Нажмите на день, чтобы сделать его выходным.','Los empleados llegan 30 minutos antes de abrir. Pulsa un día para que sea día libre.','Los empleados llegan 30 minutos antes de abrir. Haz clic en un día para que sea día libre.','De anställda kommer 30 minuter före öppning. Klicka på en dag för att göra den ledig.','พนักงานจะมาก่อนเปิดร้าน 30 นาที คลิกที่วันเพื่อตั้งเป็นวันหยุด'),
 'AutoOffHint':L('Automatic opening is off: the schedule is saved but not applied.','自动营业已关闭：时间表会保存，但不会生效。','自動營業已關閉：時間表會儲存，但不會生效。','Automatické otevírání je vypnuté: doba se uloží, ale nepoužije.','Automatisk åbning er slået fra: tiderne gemmes, men bruges ikke.','Automatisch openen staat uit: het rooster wordt bewaard maar niet toegepast.','Automaattinen avaaminen on pois: ajat tallennetaan mutta niitä ei käytetä.','L’ouverture automatique est désactivée : les horaires sont enregistrés mais pas appliqués.','Automatisches Öffnen ist aus: Die Zeiten werden gespeichert, aber nicht angewendet.','Το αυτόματο άνοιγμα είναι ανενεργό: το ωράριο αποθηκεύεται αλλά δεν εφαρμόζεται.','Az automatikus nyitás ki van kapcsolva: a beosztás mentődik, de nem érvényes.','L’apertura automatica è disattivata: gli orari vengono salvati ma non applicati.','自動開店はオフです。時間は保存されますが、適用されません。','자동 개점이 꺼져 있습니다. 시간은 저장되지만 적용되지 않습니다.','Automatisk åpning er av: tidene lagres, men brukes ikke.','Automatyczne otwieranie jest wyłączone: godziny zostaną zapisane, ale nie zastosowane.','A abertura automática está desligada: o horário é guardado, mas não aplicado.','A abertura automática está desativada: o horário é salvo, mas não aplicado.','Автооткрытие выключено: график сохранится, но не будет применяться.','La apertura automática está desactivada: el horario se guarda pero no se aplica.','La apertura automática está desactivada: el horario se guarda pero no se aplica.','Automatisk öppning är av: tiderna sparas men används inte.','การเปิดอัตโนมัติปิดอยู่: เวลาจะถูกบันทึกแต่ไม่นำไปใช้'),
 'Earlier':L('30 minutes earlier','提前 30 分钟','提前 30 分鐘','O 30 minut dříve','30 minutter tidligere','30 minuten eerder','30 minuuttia aiemmin','30 minutes plus tôt','30 Minuten früher','30 λεπτά νωρίτερα','30 perccel korábban','30 minuti prima','30分早く','30분 일찍','30 minutter tidligere','30 minut wcześniej','30 minutos mais cedo','30 minutos mais cedo','На 30 минут раньше','30 minutos antes','30 minutos antes','30 minuter tidigare','เร็วขึ้น 30 นาที'),
 'Later':L('30 minutes later','推迟 30 分钟','延後 30 分鐘','O 30 minut později','30 minutter senere','30 minuten later','30 minuuttia myöhemmin','30 minutes plus tard','30 Minuten später','30 λεπτά αργότερα','30 perccel később','30 minuti dopo','30分遅く','30분 늦게','30 minutter senere','30 minut później','30 minutos mais tarde','30 minutos mais tarde','На 30 минут позже','30 minutos después','30 minutos después','30 minuter senare','ช้าลง 30 นาที'),
 'ToggleDay':L('Switch between working day and day off','在营业日和休息日之间切换','在營業日和休息日之間切換','Přepnout mezi pracovním a volným dnem','Skift mellem arbejdsdag og fridag','Wisselen tussen werkdag en vrije dag','Vaihda työpäivän ja vapaapäivän välillä','Basculer entre jour ouvré et jour de repos','Zwischen Arbeitstag und Ruhetag wechseln','Εναλλαγή μεταξύ εργάσιμης και αργίας','Váltás munkanap és szünnap között','Alterna tra giorno lavorativo e di riposo','営業日と定休日を切り替える','영업일과 휴무일 전환','Bytt mellom arbeidsdag og fridag','Przełącz między dniem pracy a dniem wolnym','Alternar entre dia de trabalho e dia de folga','Alternar entre dia útil e dia de folga','Переключить рабочий день / выходной','Alternar entre día laborable y día libre','Alternar entre día laborable y día libre','Växla mellan arbetsdag och ledig dag','สลับระหว่างวันทำงานและวันหยุด'),
 'AllDay':L('Open 24 hours','24 小时营业','24 小時營業','Otevřeno 24 hodin','Åbent døgnet rundt','24 uur open','Auki ympäri vuorokauden','Ouvert 24 h/24','Rund um die Uhr geöffnet','Ανοιχτά 24 ώρες','Éjjel-nappal nyitva','Aperto 24 ore','24時間営業','24시간 영업','Åpent hele døgnet','Otwarte całą dobę','Aberto 24 horas','Aberto 24 horas','Круглосуточно','Abierto 24 horas','Abierto 24 horas','Öppet dygnet runt','เปิด 24 ชั่วโมง'),
 'NextDay':L('ends the next day','次日结束','次日結束','končí další den','slutter næste dag','eindigt de volgende dag','päättyy seuraavana päivänä','se termine le lendemain','endet am nächsten Tag','λήγει την επόμενη ημέρα','másnap ér véget','termina il giorno dopo','翌日に終了','다음 날 종료','slutter neste dag','kończy się następnego dnia','termina no dia seguinte','termina no dia seguinte','заканчивается на следующий день','termina al día siguiente','termina al día siguiente','slutar nästa dag','สิ้นสุดวันถัดไป'),
 'Saved':L('{0}: business hours saved.','{0}：营业时间已保存。','{0}：營業時間已儲存。','{0}: otevírací doba uložena.','{0}: åbningstider gemt.','{0}: openingstijden opgeslagen.','{0}: aukioloajat tallennettu.','{0} : horaires d’ouverture enregistrés.','{0}: Öffnungszeiten gespeichert.','{0}: το ωράριο αποθηκεύτηκε.','{0}: nyitvatartás mentve.','{0}: orari di apertura salvati.','{0}：営業時間を保存しました。','{0}: 영업 시간이 저장되었습니다.','{0}: åpningstider lagret.','{0}: godziny otwarcia zapisane.','{0}: horário guardado.','{0}: horário salvo.','{0}: часы работы сохранены.','{0}: horario guardado.','{0}: horario guardado.','{0}: öppettider sparade.','{0}: บันทึกเวลาทำการแล้ว'),
}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def key(name):return fnv('Elanvr.OFB0380.BusinessSchedule.'+name)
def draw(kind,size):
 s=4;n=size*s;im=Image.new('RGBA',(n,n),(0,0,0,0));d=ImageDraw.Draw(im)
 if kind in('on','off'):
  fill=(58,164,74,255)if kind=='on'else(150,160,172,255);edge=(36,120,52,255)if kind=='on'else(112,122,134,255)
  d.ellipse((s,s,n-s,n-s),fill=edge);d.ellipse((3*s,3*s,n-3*s,n-3*s),fill=fill)
  d.ellipse((5*s,4*s,n-7*s,n//2),fill=tuple(min(255,c+40)for c in fill[:3])+(110,))
  if kind=='on':d.line([(n*0.28,n*0.52),(n*0.44,n*0.68),(n*0.73,n*0.34)],fill=(255,255,255,255),width=int(2.6*s),joint='curve')
  else:d.line([(n*0.3,n*0.5),(n*0.7,n*0.5)],fill=(255,255,255,255),width=int(2.6*s))
 else:
  d.rounded_rectangle((s,s,n-s,n-s),radius=5*s,fill=(43,84,140,255));d.rounded_rectangle((3*s,3*s,n-3*s,n-3*s),radius=4*s,fill=(250,252,255,255))
  if kind=='checked':d.line([(n*0.24,n*0.52),(n*0.42,n*0.72),(n*0.78,n*0.28)],fill=(43,84,140,255),width=int(3.2*s),joint='curve')
 return im.resize((size,size),Image.LANCZOS)
def main():
 ui.ROOT=ROOT;O.mkdir(parents=True,exist_ok=True);folder=O/'assets';folder.mkdir(exist_ok=True);resources=[];art={}
 for kind,size in(('on',22),('off',22),('checked',26),('unchecked',26)):
  k=fnv('Elanvr.OFB0380.BusinessSchedule.Art.'+kind);p=folder/('%016x.png'%k);draw(kind,size).save(p);art[kind]='%016x'%k
  resources.append(dict(type=0x2f7d0004,group=0,instance=k,file=p.relative_to(O).as_posix(),sha256=sha(p),art=kind,size=[size,size],replaces_sha256=None))
 def text(c,id,r,align=0,bold=False):
  n=ui.node(c,'Text',id,r);ui.prop(n,'HorizontalAlign','0x6f43fccf','uint32',align);ui.prop(n,'VerticalAlign','0x6f43fcd0','uint32',1)
  if bold:ui.prop(n,'TextFont','0xeec1b00e','uint32','0x062eae08')
  return n
 def pic(c,id,r,k):n=ui.picture(c,id,r,k);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');return n
 def fill(c,id,r,color):n=ui.node(c,'Window',id,r);ui.prop(n,'FillColor','0xeec1b006','uint32',color);ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');return n
 def hit(c,id,r):
  # Invisible click area over pictures/labels: the native skin images are cleared.
  n=ui.node(c,'Button',id,r);images=n.find("prop[@name='ButtonDrawable']/object/prop[@name='Image']")
  for v in images:v.set('key','')
  return n
 g,c=ui.layout(NAME,0,W,H,dialog=True)
 text(c,0x01,(24,16,W-24,46),1);text(c,0x02,(24,44,W-24,66),1)
 fill(c,0x03,(24,72,W-24,74),'0xff819cb3')
 pic(c,0x05,(30,83,56,109),art['checked']);pic(c,0x06,(30,83,56,109),art['unchecked']);text(c,0x07,(64,80,W-24,112));hit(c,0x04,(24,80,W-24,112))
 y=ROW0-28;text(c,0x08,(DAY[0]-28,y,DAY[1],y+24),0,True);text(c,0x09,(OPEN[0],y,OPEN[1],y+24),1,True);text(c,0x0A,(CLOSE[0],y,CLOSE[1],y+24),1,True);text(c,0x0B,(HRS[0],y,HRS[1],y+24),1,True)
 for d in range(ROWS):
  y=ROW0+d*ROWH
  fill(c,0x80+d,(24,y,W-24,y+ROWH-4),'0x59ffffff'if d%2==0 else'0x33ffffff');fill(c,0x88+d,(24,y,W-24,y+ROWH-4),'0x2a2b3f5c')
  pic(c,0x90+d,(33,y+6,55,y+28),art['on']);pic(c,0x98+d,(33,y+6,55,y+28),art['off'])
  ui.node(c,'Button',0x20+d,(DAY[0],y+2,DAY[1],y+ROWH-6))
  for base,(x0,x1)in((0x40,OPEN),(0x58,CLOSE)):
   ui.node(c,'Button',base+d,(x0,y+3,x0+28,y+ROWH-7),'−');text(c,base+8+d,(x0+30,y+2,x1-30,y+ROWH-6),1);ui.node(c,'Button',base+16+d,(x1-28,y+3,x1,y+ROWH-7),'+')
  text(c,0x70+d,(HRS[0],y+2,HRS[1],y+ROWH-6),1);text(c,0x78+d,(OPEN[0],y+2,CLOSE[1],y+ROWH-6),1)
 y=ROW0+ROWS*ROWH+2
 fill(c,0x0F,(24,y,W-24,y+2),'0xff819cb3')
 text(c,0x0C,(24,y+6,W-24,y+30),1,True);text(c,0x0E,(24,y+30,W-24,y+70),1)
 by=H-52;ui.node(c,'Button',0x0D,(24,by,318,by+34));ui.node(c,'Button',0x10,(W-224,by,W-126,by+34));ui.node(c,'Button',0x11,(W-122,by,W-24,by+34))
 # TS3 draws the first child on top (as in the 0.36.25 wage panel): stripes/pictures go last.
 c.set('count',str(len(c)));c[:]=list(reversed(list(c)));E.indent(g);p=folder/(NAME+'.xml');E.ElementTree(g).write(p,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv(NAME),file=p.relative_to(O).as_posix(),sha256=sha(p),name=NAME,replaces_sha256=None))
 dest=B/'ui/business_schedule/layouts/source';dest.mkdir(parents=True,exist_ok=True);(dest/p.name).write_bytes(p.read_bytes())
 # Private STBL overlay, one table per TS3 locale.
 catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))['locales'];assert[l['locale']for l in catalog]==LOCALES
 loc=O/'localization';loc.mkdir(exist_ok=True);root=fnv('Elanvr.OFB0380.BusinessSchedule.Strings')&0x00ffffffffffffff
 for name,values in TEXTS.items():
  assert set(values)==set(LOCALES),name
  ph=set(re.findall(r'\{\d\}',values['en-US']))
  for code,v in values.items():assert v.strip()and set(re.findall(r'\{\d\}',v))==ph,(name,code,v)
 for l in catalog:
  code=l['locale'];table={key(n):v[code]for n,v in TEXTS.items()};raw=write_table(table);assert read_table(raw)==table
  t=loc/('BusinessSchedule_'+code+'.stbl');t.write_bytes(raw);stbl=l['stbl'];stbl=int(stbl,16)if isinstance(stbl,str)else stbl
  resources.append(dict(type=0x220557da,group=0,instance=(stbl<<56)|root,file=t.relative_to(O).as_posix(),sha256=sha(t),locale=code,entries=len(table),replaces_sha256=None))
 cs=['// Generated by tools/build_business_schedule_ui_0380.py: private STBL keys (23 locales).','namespace Elanvr.OpenForBusiness','{',' internal static class BusinessScheduleText',' {']
 for n,v in TEXTS.items():cs.append('  internal const ulong %s=0x%016XUL; // %s'%(n,key(n),v['es-ES']))
 cs+=['  internal static string Text(ulong key,params object[] args){string value=Sims3.SimIFace.StringTable.GetLocalizedString(key)??string.Empty;return args==null||args.Length==0?value:string.Format(System.Globalization.CultureInfo.InvariantCulture,value,args);}',' }','}','']
 target=B/'ui/business_schedule/scripts/BusinessScheduleText.cs';target.parent.mkdir(parents=True,exist_ok=True);out='\r\n'.join(cs)
 if not target.exists()or target.read_bytes()!=out.encode('utf8'):
  if target.exists():
   with open(target,'r+b')as f:f.seek(0);f.write(out.encode('utf8'));f.truncate() # in place: keeps the src hardlink
  else:target.write_bytes(out.encode('utf8'))
 (O/'manifest.json').write_text(json.dumps(dict(version='0.38.0',layout=NAME,size=[W,H],base=ROOT,resources=resources,texts=TEXTS),indent=1,ensure_ascii=False),encoding='utf8')
 print('Business schedule UI:',len(resources),'resources (layout, 4 pictures, %d STBL)'%len(catalog),'; strings',len(TEXTS))
if __name__=='__main__':main()
