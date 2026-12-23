"""0.38.39 dream-job offer and retirement texts (user, 13/12/2026): the owner's three-button dialog when an employee
gets his dream job, its outcome notices, and the retirement notice. Authored; gender-neutral wording in every locale.
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/formal_job_0_38_39')
FEATURE='employee dream-job offer 0.38.39'
TRANSLATION="Authored; gender-neutral; wage units as in 'Salario: §{0}/h ({1})'"
L=['en-US','zh-CHS','zh-TW','cs-CZ','da-DK','nl-NL','fi-FI','fr-FR','de-DE','el-GR','hu-HU','it-IT','ja-JP','ko-KR','no-NO','pl-PL','pt-PT','pt-BR','ru-RU','es-ES','es-MX','sv-SE','th-TH']
def row(source,*values):
 assert len(values)==21,(source,len(values));v=dict(zip([l for l in L if l not in('es-ES','es-MX')],values));v['es-ES']=v['es-MX']=source;return source,v
STRINGS=dict([
 row('{0} ({1} de {2})','{0} ({1} at {2})','{0}（{1}，{2}）','{0}（{1}，{2}）','{0} ({1}, {2})','{0} ({1} hos {2})','{0} ({1} bij {2})','{0} ({1}, {2})','{0} ({1} chez {2})','{0} ({1} bei {2})','{0} ({1}, {2})','{0} ({1}, {2})','{0} ({1} presso {2})','{0}（{1}・{2}）','{0}({1}, {2})','{0} ({1} hos {2})','{0} ({1}, {2})','{0} ({1} em {2})','{0} ({1} em {2})','{0} ({1}, {2})','{0} ({1} på {2})','{0} ({1} ที่ {2})'),
 row('{0} recibió una propuesta para su trabajo de ensueño: {1}. Le interesa mucho y presenta su renuncia.',
  '{0} received an offer for their dream job: {1}. They are very interested and hand in their resignation.',
  '{0}收到了梦想工作的邀约：{1}。此人非常心动，已递交辞呈。','{0}收到了夢想工作的邀約：{1}。此人非常心動，已遞交辭呈。',
  '{0} dostává nabídku vysněné práce: {1}. Nabídka je velmi lákavá, a proto podává výpověď.',
  '{0} har fået et tilbud om sit drømmejob: {1}. Interessen er stor, og opsigelsen er afleveret.',
  '{0} heeft een aanbod gekregen voor een droombaan: {1}. De interesse is groot en het ontslag is ingediend.',
  '{0} sai tarjouksen unelmatyöstään: {1}. Tarjous kiinnostaa kovasti, joten irtisanoutuminen on jätetty.',
  "{0} a reçu une offre pour son métier de rêve : {1}. L'offre l'intéresse beaucoup et sa démission est présentée.",
  '{0} hat ein Angebot für den Traumjob erhalten: {1}. Das Interesse ist groß, die Kündigung liegt bereits vor.',
  '{0} έλαβε πρόταση για τη δουλειά των ονείρων: {1}. Το ενδιαφέρον είναι μεγάλο και υποβάλλει παραίτηση.',
  '{0} ajánlatot kapott álmai munkájára: {1}. Nagyon érdekli, ezért benyújtja a felmondását.',
  "{0} ha ricevuto un'offerta per il lavoro dei sogni: {1}. È un'occasione molto allettante e presenta le dimissioni.",
  '{0}が夢の仕事のオファーを受けました：{1}。とても乗り気で、辞表を提出しました。',
  '{0}이(가) 꿈의 직업 제안을 받았습니다: {1}. 매우 관심이 있어 사직서를 제출했습니다.',
  '{0} har fått et tilbud om drømmejobben: {1}. Interessen er stor, og oppsigelsen er levert.',
  '{0} otrzymuje ofertę pracy marzeń: {1}. Oferta jest bardzo kusząca, więc składa wypowiedzenie.',
  '{0} recebeu uma proposta para o emprego de sonho: {1}. O interesse é grande e apresenta a demissão.',
  '{0} recebeu uma proposta para o emprego dos sonhos: {1}. O interesse é grande e pede demissão.',
  '{0} получает предложение работы мечты: {1}. Предложение очень заманчивое, поэтому подаётся заявление об уходе.',
  '{0} har fått ett erbjudande om sitt drömjobb: {1}. Intresset är stort och uppsägningen är inlämnad.',
  '{0} ได้รับข้อเสนองานในฝัน: {1} สนใจมากและยื่นใบลาออกแล้ว'),
 row('Convencer','Persuade','劝说留下','勸說留下','Přemluvit','Overtal','Overhalen','Suostuttele','Convaincre','Überzeugen','Πείσε','Meggyőzés','Convinci','説得する','설득하기','Overtal','Przekonaj','Convencer','Convencer','Уговорить','Övertala','โน้มน้าว'),
 row('Ofrecer aumento','Offer a raise','提出加薪','提出加薪','Nabídnout přidání','Tilbyd mere i løn','Opslag bieden','Tarjoa korotusta','Proposer une hausse','Mehr Lohn bieten','Πρόταση αύξησης','Emelést ajánl','Offri aumento','昇給を提案','인상 제안','Tilby mer i lønn','Daj podwyżkę','Oferecer aumento','Oferecer aumento','Предложить прибавку','Erbjud mer i lön','เสนอขึ้นเงินเดือน'),
 row('Dejar que se vaya','Let them go','同意辞职','同意辭職','Nechat odejít','Sig farvel','Laten gaan','Päästä lähtemään','Laisser partir','Gehen lassen','Ας φύγει','Elengedés','Lascia andare','引き止めない','보내 주기','Si farvel','Pozwól odejść','Deixar partir','Deixar ir','Отпустить','Säg adjö','ปล่อยให้ไป'),
 row('Si le ofreces un aumento, cobrará §{0}/h.','If you offer a raise, the wage will be §{0}/h.','如果加薪，时薪将是§{0}/小时。','如果加薪，時薪將是§{0}/小時。','Pokud nabídnete přidání, mzda bude §{0}/h.','Hvis du tilbyder lønforhøjelse, bliver lønnen §{0}/h.','Als je opslag biedt, wordt het loon §{0}/h.','Jos tarjoat korotusta, palkka on §{0}/h.',"Si vous proposez une augmentation, le salaire sera de §{0}/h.",'Mit einer Gehaltserhöhung beträgt der Lohn §{0}/h.','Αν προσφέρεις αύξηση, ο μισθός θα είναι §{0}/ώρα.','Ha emelést ajánlasz, a bér §{0}/óra lesz.',"Se offri un aumento, il salario sarà di §{0}/h.",'昇給する場合、賃金は§{0}/時間になります。','인상을 제안하면 임금은 §{0}/h가 됩니다.','Tilbyr du lønnsøkning, blir lønnen §{0}/t.','Jeśli zaproponujesz podwyżkę, płaca wyniesie §{0}/h.','Se oferecer um aumento, o salário passa a §{0}/h.','Se oferecer um aumento, o salário passa a §{0}/h.','С прибавкой заработная плата составит §{0}/час.','Om du erbjuder löneförhöjning blir lönen §{0}/h.','หากเสนอขึ้นเงินเดือน ค่าจ้างจะเป็น §{0}/ชม.'),
 row('{0} acepta el aumento y se queda en {1}.','{0} accepts the raise and stays at {1}.','{0}接受了加薪，留在{1}。','{0}接受了加薪，留在{1}。','{0} přijímá přidání a zůstává v podniku {1}.','{0} tager imod lønforhøjelsen og bliver hos {1}.','{0} accepteert de opslag en blijft bij {1}.','{0} hyväksyy korotuksen ja jää yritykseen {1}.',"{0} accepte l'augmentation et reste chez {1}.",'{0} nimmt die Gehaltserhöhung an und bleibt bei {1}.','{0} δέχεται την αύξηση και μένει στο {1}.','{0} elfogadja az emelést, és a(z) {1} alkalmazásában marad.',"{0} accetta l'aumento e resta presso {1}.",'{0}は昇給を受け入れ、{1}に残ります。','{0}이(가) 인상을 받아들이고 {1}에 남습니다.','{0} takker ja til lønnsøkningen og blir hos {1}.','{0} przyjmuje podwyżkę i zostaje w {1}.','{0} aceita o aumento e fica em {1}.','{0} aceita o aumento e fica em {1}.','{0} принимает прибавку и остаётся в «{1}».','{0} tackar ja till löneförhöjningen och stannar på {1}.','{0} ยอมรับการขึ้นเงินเดือนและอยู่ที่ {1} ต่อ'),
 row('{0} se deja convencer y se queda en {1}.','{0} is persuaded and stays at {1}.','{0}被说服了，留在{1}。','{0}被說服了，留在{1}。','{0} se nechává přesvědčit a zůstává v podniku {1}.','{0} lader sig overtale og bliver hos {1}.','{0} laat zich overhalen en blijft bij {1}.','{0} suostuu jäämään yritykseen {1}.','{0} se laisse convaincre et reste chez {1}.','{0} lässt sich überzeugen und bleibt bei {1}.','{0} πείθεται και μένει στο {1}.','{0} hagyja magát meggyőzni, és a(z) {1} alkalmazásában marad.','{0} si lascia convincere e resta presso {1}.','{0}は説得に応じ、{1}に残ります。','{0}이(가) 설득되어 {1}에 남습니다.','{0} lar seg overtale og blir hos {1}.','{0} daje się przekonać i zostaje w {1}.','{0} deixa-se convencer e fica em {1}.','{0} se deixa convencer e fica em {1}.','{0} поддаётся уговорам и остаётся в «{1}».','{0} låter sig övertalas och stannar på {1}.','{0} ถูกโน้มน้าวสำเร็จและอยู่ที่ {1} ต่อ'),
 row('{0} deja {1} para ir tras su trabajo de ensueño.','{0} leaves {1} to pursue their dream job.','{0}离开了{1}，去追寻梦想工作。','{0}離開了{1}，去追尋夢想工作。','{0} odchází z podniku {1} za vysněnou prací.','{0} forlader {1} for at gå efter sit drømmejob.','{0} verlaat {1} voor een droombaan.','{0} lähtee yrityksestä {1} unelmatyönsä perään.','{0} quitte {1} pour son métier de rêve.','{0} verlässt {1}, um den Traumjob anzutreten.','{0} φεύγει από το {1} για τη δουλειά των ονείρων.','{0} otthagyja a(z) {1} vállalkozást az álmai munkájáért.','{0} lascia {1} per inseguire il lavoro dei sogni.','{0}は夢の仕事を追って{1}を去ります。','{0}이(가) 꿈의 직업을 위해 {1}을(를) 떠납니다.','{0} forlater {1} for å satse på drømmejobben.','{0} odchodzi z {1}, aby podjąć pracę marzeń.','{0} deixa {1} para seguir o emprego de sonho.','{0} deixa {1} para seguir o emprego dos sonhos.','{0} уходит из «{1}» ради работы мечты.','{0} lämnar {1} för att satsa på sitt drömjobb.','{0} ลาออกจาก {1} เพื่อไปทำงานในฝัน'),
 row('{0} no cambia de opinión y deja {1} para ir tras su trabajo de ensueño.',"{0} won't change their mind and leaves {1} to pursue their dream job.",'{0}心意已决，离开了{1}，去追寻梦想工作。','{0}心意已決，離開了{1}，去追尋夢想工作。','{0} nemění názor a odchází z podniku {1} za vysněnou prací.','{0} ændrer ikke mening og forlader {1} for at gå efter sit drømmejob.','{0} is niet op andere gedachten te brengen en verlaat {1} voor een droombaan.','{0} ei muuta mieltään ja lähtee yrityksestä {1} unelmatyönsä perään.',"{0} ne change pas d'avis et quitte {1} pour son métier de rêve.",'{0} lässt sich nicht umstimmen und verlässt {1}, um den Traumjob anzutreten.','{0} δεν αλλάζει γνώμη και φεύγει από το {1} για τη δουλειά των ονείρων.','{0} nem gondolja meg magát, és otthagyja a(z) {1} vállalkozást az álmai munkájáért.','{0} non cambia idea e lascia {1} per inseguire il lavoro dei sogni.','{0}の決意は固く、夢の仕事を追って{1}を去ります。','{0}은(는) 마음을 바꾸지 않고 꿈의 직업을 위해 {1}을(를) 떠납니다.','{0} ombestemmer seg ikke og forlater {1} for å satse på drømmejobben.','{0} nie zmienia zdania i odchodzi z {1}, aby podjąć pracę marzeń.','{0} não muda de ideias e deixa {1} para seguir o emprego de sonho.','{0} não muda de ideia e deixa {1} para seguir o emprego dos sonhos.','{0} не меняет решения и уходит из «{1}» ради работы мечты.','{0} ändrar sig inte och lämnar {1} för att satsa på sitt drömjobb.','{0} ไม่เปลี่ยนใจและลาออกจาก {1} เพื่อไปทำงานในฝัน'),
 row('{0} se jubila y deja el negocio.','{0} retires and leaves the business.','{0}退休了，离开了这家店。','{0}退休了，離開了這家店。','{0} odchází do důchodu a opouští podnik.','{0} går på pension og forlader forretningen.','{0} gaat met pensioen en verlaat de zaak.','{0} jää eläkkeelle ja lähtee yrityksestä.',"{0} prend sa retraite et quitte l'entreprise.",'{0} geht in Rente und verlässt das Geschäft.','{0} συνταξιοδοτείται και φεύγει από την επιχείρηση.','{0} nyugdíjba vonul, és otthagyja a vállalkozást.',"{0} va in pensione e lascia l'attività.",'{0}は引退し、店を去ります。','{0}이(가) 은퇴하고 가게를 떠납니다.','{0} går av med pensjon og forlater forretningen.','{0} przechodzi na emeryturę i odchodzi z firmy.','{0} reforma-se e deixa o negócio.','{0} se aposenta e deixa o negócio.','{0} уходит на пенсию и покидает бизнес.','{0} går i pension och lämnar verksamheten.','{0} เกษียณและออกจากธุรกิจ'),
])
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
