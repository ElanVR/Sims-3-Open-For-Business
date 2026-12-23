"""0.38.44 localization: native need tooltips for the Servo's Energía and Entorno rows (user 14/12/2026: «Si, aplicalo
todo, solo recuerda aplicar el estilo nativo de las tooltips de las necesidades»). TS2 has no need descriptions, so the
two descriptions are authored; the Spanish wording is the one approved in chat. The tooltip titles reuse the TS2 Servo
need names already in the workbench catalog. Latin-script locales keep the TS2 name «Servo»; the others say «robot».
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/servo_cheats_0_38_44')
FEATURE='Servo need tooltips 0.38.44'
TRANSLATION='authored for 0.38.44 (TS2 has no need descriptions); Spanish approved by the user'
POWER='La batería del Servo. Se va descargando con el tiempo; cuando está muy baja, el Servo va a recargarse. Si se agota del todo, se apaga y alguien tiene que volver a encenderlo.'
ROOM='Lo agradable que es el lugar donde está el Servo. Sube con una buena decoración y baja con la suciedad.'
TEXTS={
 'en-US':("The Servo's battery. It runs down over time; when it gets very low, the Servo goes to recharge. If it runs out completely, the Servo shuts down and someone has to switch it back on.",
          "How pleasant the Servo's surroundings are. Good decoration raises it and dirt lowers it."),
 'es-ES':(POWER,ROOM),'es-MX':(POWER,ROOM),
 'fr-FR':("La batterie du Servo. Elle se décharge avec le temps ; quand elle est très faible, le Servo va se recharger. Si elle est complètement vide, il s’éteint et quelqu’un doit le rallumer.",
          "L’agrément de l’endroit où se trouve le Servo. Une belle décoration l’augmente et la saleté le diminue."),
 'de-DE':("Der Akku des Servos. Er entlädt sich mit der Zeit; wenn er sehr schwach ist, geht der Servo aufladen. Ist er ganz leer, schaltet sich der Servo ab und jemand muss ihn wieder einschalten.",
          "Wie angenehm die Umgebung des Servos ist. Schöne Dekoration hebt den Wert, Schmutz senkt ihn."),
 'it-IT':("La batteria del Servo. Si scarica col tempo; quando è molto bassa, il Servo va a ricaricarsi. Se si esaurisce del tutto, si spegne e qualcuno deve riaccenderlo.",
          "Quanto è piacevole il luogo in cui si trova il Servo. Un bell’arredamento lo aumenta e lo sporco lo diminuisce."),
 'pt-PT':("A bateria do Servo. Vai descarregando com o tempo; quando está muito fraca, o Servo vai recarregar-se. Se se esgotar por completo, desliga-se e alguém tem de voltar a ligá-lo.",
          "Quão agradável é o sítio onde o Servo está. Uma boa decoração aumenta-o e a sujidade diminui-o."),
 'pt-BR':("A bateria do Servo. Ela descarrega com o tempo; quando está muito fraca, o Servo vai se recarregar. Se acabar totalmente, ele se desliga e alguém precisa ligá-lo de novo.",
          "O quanto é agradável o lugar onde o Servo está. Uma boa decoração aumenta e a sujeira diminui."),
 'nl-NL':("De batterij van de Servo. Die loopt na verloop van tijd leeg; als hij bijna leeg is, gaat de Servo opladen. Is hij helemaal leeg, dan schakelt de Servo uit en moet iemand hem weer aanzetten.",
          "Hoe aangenaam de omgeving van de Servo is. Mooie decoratie verhoogt het, vuil verlaagt het."),
 'da-DK':("Servoens batteri. Det aflades med tiden; når det er meget lavt, går Servoen hen og oplader. Løber det helt tørt, slukker Servoen, og nogen skal tænde den igen.",
          "Hvor behagelige Servoens omgivelser er. God indretning hæver det, og snavs sænker det."),
 'sv-SE':("Servons batteri. Det laddas ur med tiden; när det är väldigt lågt går Servon och laddar. Tar det helt slut stängs Servon av och någon måste slå på den igen.",
          "Hur trivsam Servons omgivning är. Fin inredning höjer den och smuts sänker den."),
 'no-NO':("Servoens batteri. Det lades ut over tid; når det er svært lavt, går Servoen for å lade. Går det helt tomt, slår Servoen seg av, og noen må slå den på igjen.",
          "Hvor trivelige Servoens omgivelser er. God innredning hever det, og skitt senker det."),
 'fi-FI':("Servon akku. Se tyhjenee ajan myötä; kun se on hyvin vähissä, Servo menee latautumaan. Jos se tyhjenee kokonaan, Servo sammuu ja jonkun on käynnistettävä se uudelleen.",
          "Kuinka viihtyisä Servon ympäristö on. Hyvä sisustus nostaa sitä ja lika laskee sitä."),
 'cs-CZ':("Baterie Serva. Časem se vybíjí; když je hodně slabá, Servo se jde dobít. Pokud se úplně vybije, Servo se vypne a někdo ho musí znovu zapnout.",
          "Jak příjemné je prostředí, kde se Servo nachází. Pěkná výzdoba ho zvyšuje a nepořádek snižuje."),
 'pl-PL':("Bateria Servo. Z czasem się rozładowuje; gdy jest bardzo słaba, Servo idzie się naładować. Jeśli całkiem się wyczerpie, Servo się wyłącza i ktoś musi je ponownie włączyć.",
          "Jak przyjemne jest otoczenie Servo. Ładny wystrój je podnosi, a brud obniża."),
 'hu-HU':("A Servo akkumulátora. Idővel lemerül; ha nagyon alacsony, a Servo elmegy feltöltődni. Ha teljesen lemerül, a Servo kikapcsol, és valakinek újra be kell kapcsolnia.",
          "Mennyire kellemes a Servo környezete. A szép berendezés növeli, a kosz csökkenti."),
 'el-GR':("Η μπαταρία του ρομπότ. Αδειάζει με τον καιρό· όταν είναι πολύ χαμηλή, το ρομπότ πηγαίνει να φορτίσει. Αν αδειάσει τελείως, το ρομπότ σβήνει και κάποιος πρέπει να το ανάψει ξανά.",
          "Πόσο ευχάριστο είναι το περιβάλλον του ρομπότ. Η ωραία διακόσμηση το ανεβάζει και η βρωμιά το κατεβάζει."),
 'ru-RU':("Батарея робота. Со временем она разряжается; когда заряд совсем низкий, робот идёт подзарядиться. Если батарея полностью сядет, робот отключится, и кому-то придётся снова его включить.",
          "Насколько приятна обстановка вокруг робота. Красивый декор повышает её, а грязь понижает."),
 'ja-JP':("ロボットのバッテリーです。時間とともに減っていき、残りが少なくなるとロボットは充電に向かいます。完全に切れるとロボットは停止し、誰かが電源を入れ直す必要があります。",
          "ロボットのいる場所の居心地の良さです。素敵なインテリアで上がり、汚れで下がります。"),
 'ko-KR':("로봇의 배터리입니다. 시간이 지나면서 줄어들며, 아주 낮아지면 로봇이 충전하러 갑니다. 완전히 방전되면 로봇이 꺼지고 누군가 다시 켜야 합니다.",
          "로봇이 있는 장소가 얼마나 쾌적한지를 나타냅니다. 멋진 인테리어로 올라가고 더러움으로 내려갑니다."),
 'zh-CHS':("机器人的电池。电量会随时间减少；电量很低时，机器人会去充电。如果电量完全耗尽，机器人会关机，需要有人重新打开它。",
           "机器人所在环境的舒适程度。漂亮的装饰会提高它，脏乱会降低它。"),
 'zh-TW':("機器人的電池。電量會隨時間減少；電量很低時，機器人會去充電。如果電量完全耗盡，機器人會關機，需要有人重新開啟它。",
          "機器人所在環境的舒適程度。漂亮的裝飾會提高它，髒亂會降低它。"),
 'th-TH':("แบตเตอรี่ของหุ่นยนต์ พลังงานจะลดลงตามเวลา เมื่อเหลือน้อยมาก หุ่นยนต์จะไปชาร์จไฟ หากหมดเกลี้ยง หุ่นยนต์จะปิดตัวลงและต้องมีคนเปิดเครื่องให้ใหม่",
          "ความน่าอยู่ของสถานที่ที่หุ่นยนต์อยู่ การตกแต่งที่สวยงามจะทำให้เพิ่มขึ้น และความสกปรกจะทำให้ลดลง"),
}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def strings():return{POWER:{k:v[0]for k,v in TEXTS.items()},ROOM:{k:v[1]for k,v in TEXTS.items()}}
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,values in strings().items():
  assert set(values)=={loc['locale']for loc in c['locales']},(source,set(values)^{loc['locale']for loc in c['locales']})
  for loc,value in values.items():assert value and signature(value)==signature(source)and'%'not in value and'{'not in value,(source,loc,value)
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
