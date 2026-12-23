"""Authored workshop labels for the TS3 locale slots."""

import json
import re
from build_workbench_authored_models_0350 import ROOT, STAGE, resource, write_json, fnv, PROPS
from build_localization_stbl_0300 import read_table, write_table

# Stations, products in recipe order, then the labels shared by the commands.
TITLES = {
    "en-US": "Toy workshop|Flower workshop|Robotics workshop|Stacking brick|Surprise box|Mini fire engine|Spinning platform|Diamond kite|Water sprayer|Daisy bouquet|Wildflower bouquet|Tulip bouquet|Mixed bouquet|Rose bouquet|Snapdragon bouquet|Pocket robot|Garden robot|Cleaning robot|Security drone|Delivery drone|Domestic robot",
    "es-ES": "Taller de juguetes|Taller floral|Taller de robótica|Bloque encajable|Caja sorpresa|Camión de bomberos en miniatura|Plataforma giratoria|Cometa de rombo|Rociador de agua|Ramo de margaritas|Ramo silvestre|Ramo de tulipanes|Ramo variado|Ramo de rosas|Ramo de antirrinos|Robot de bolsillo|Robot jardinero|Robot de limpieza|Dron de vigilancia|Dron repartidor|Robot doméstico",
    "fr-FR": "Atelier de jouets|Atelier floral|Atelier de robotique|Brique à empiler|Boîte à surprise|Petit camion de pompiers|Plateforme tournante|Cerf-volant losange|Jeu d’eau|Bouquet de marguerites|Bouquet champêtre|Bouquet de tulipes|Bouquet assorti|Bouquet de roses|Bouquet de mufliers|Robot de poche|Robot jardinier|Robot nettoyeur|Drone de surveillance|Drone livreur|Robot domestique",
    "de-DE": "Spielzeugwerkstatt|Blumenwerkstatt|Roboterwerkstatt|Steckbaustein|Überraschungsbox|Mini-Feuerwehrauto|Drehplattform|Rautendrachen|Wassersprüher|Margeritenstrauß|Wildblumenstrauß|Tulpenstrauß|Gemischter Strauß|Rosenstrauß|Löwenmäulchenstrauß|Taschenroboter|Gartenroboter|Putzroboter|Überwachungsdrohne|Lieferdrohne|Haushaltsroboter",
    "it-IT": "Officina dei giocattoli|Laboratorio floreale|Officina di robotica|Mattoncino a incastro|Scatola a sorpresa|Mini camion dei pompieri|Piattaforma girevole|Aquilone a rombo|Spruzzatore d’acqua|Mazzo di margherite|Mazzo di fiori di campo|Mazzo di tulipani|Mazzo misto|Mazzo di rose|Mazzo di bocche di leone|Robot tascabile|Robot giardiniere|Robot delle pulizie|Drone di sorveglianza|Drone delle consegne|Robot domestico",
    "pt-PT": "Oficina de brinquedos|Oficina floral|Oficina de robótica|Bloco de encaixe|Caixa surpresa|Miniatura de carro de bombeiros|Plataforma giratória|Papagaio de papel|Pulverizador de água|Ramo de margaridas|Ramo silvestre|Ramo de tulipas|Ramo variado|Ramo de rosas|Ramo de bocas-de-lobo|Robô de bolso|Robô jardineiro|Robô de limpeza|Drone de vigilância|Drone de entregas|Robô doméstico",
    "pt-BR": "Oficina de brinquedos|Oficina floral|Oficina de robótica|Bloco de encaixe|Caixa surpresa|Minicaminhão de bombeiros|Plataforma giratória|Pipa losangular|Borrifador de água|Buquê de margaridas|Buquê campestre|Buquê de tulipas|Buquê misto|Buquê de rosas|Buquê de bocas-de-leão|Robô de bolso|Robô jardineiro|Robô de limpeza|Drone de vigilância|Drone de entregas|Robô doméstico",
    "nl-NL": "Speelgoedwerkplaats|Bloemenatelier|Robotwerkplaats|Stapelsteen|Verrassingsdoos|Mini-brandweerwagen|Draaiplateau|Ruitvlieger|Watersproeier|Madeliefjesboeket|Wildebloemenboeket|Tulpenboeket|Gemengd boeket|Rozenboeket|Leeuwenbekboeket|Zakrobot|Tuinrobot|Schoonmaakrobot|Bewakingsdrone|Bezorgdrone|Huishoudrobot",
    "da-DK": "Legetøjsværksted|Blomsterværksted|Robotværksted|Byggeklods|Overraskelsesæske|Mini-brandbil|Drejeplatform|Diamantdrage|Vandsprøjte|Margueritbuket|Buket med vilde blomster|Tulipanbuket|Blandet buket|Rosenbuket|Løvemundsbuket|Lommerobot|Haverobot|Rengøringsrobot|Overvågningsdrone|Leveringsdrone|Husholdningsrobot",
    "sv-SE": "Leksaksverkstad|Blomsterverkstad|Robotverkstad|Byggkloss|Överraskningslåda|Liten brandbil|Snurrplattform|Diamantdrake|Vattenspridare|Prästkragebukett|Vildblomsbukett|Tulpanbukett|Blandad bukett|Rosbukett|Lejongapsbukett|Fickrobot|Trädgårdsrobot|Städrobot|Bevakningsdrönare|Leveransdrönare|Hushållsrobot",
    "no-NO": "Leketøyverksted|Blomsterverksted|Robotverksted|Byggekloss|Overraskelsesboks|Mini-brannbil|Snurreplattform|Diamantdrage|Vannspreder|Prestekragebukett|Villblomstbukett|Tulipanbukett|Blandet bukett|Rosebukett|Løvemunnbukett|Lommerobot|Hagerobot|Rengjøringsrobot|Overvåkingsdrone|Leveringsdrone|Husholdningsrobot",
    "fi-FI": "Lelupaja|Kukkapaja|Robottipaja|Rakennuspalikka|Yllätyslaatikko|Pienoispaloauto|Pyöritysalusta|Vinoneliöleija|Vesisumutin|Päivänkakkarakimppu|Luonnonkukkakimppu|Tulppaanikimppu|Sekakimppu|Ruusukimppu|Leijonankitakimppu|Taskurobotti|Puutarharobotti|Siivousrobotti|Valvontalennokki|Kuljetuslennokki|Kotitalousrobotti",
    "cs-CZ": "Dílna na hračky|Květinová dílna|Robotická dílna|Stavební kostka|Krabička s překvapením|Miniaturní hasičský vůz|Otočná plošina|Kosočtvercový drak|Vodní rozprašovač|Kytice kopretin|Kytice lučních květin|Kytice tulipánů|Míchaná kytice|Kytice růží|Kytice hledíků|Kapesní robot|Zahradní robot|Úklidový robot|Hlídací dron|Doručovací dron|Domácí robot",
    "pl-PL": "Warsztat zabawek|Pracownia florystyczna|Warsztat robotyki|Klocek konstrukcyjny|Pudełko z niespodzianką|Miniaturowy wóz strażacki|Platforma obrotowa|Latawiec rombowy|Zraszacz|Bukiet margerytek|Bukiet polnych kwiatów|Bukiet tulipanów|Bukiet mieszany|Bukiet róż|Bukiet lwich paszczy|Robot kieszonkowy|Robot ogrodowy|Robot sprzątający|Dron ochrony|Dron dostawczy|Robot domowy",
    "hu-HU": "Játékműhely|Virágműhely|Robotműhely|Építőkocka|Meglepetésdoboz|Mini tűzoltóautó|Forgóplatform|Rombusz alakú papírsárkány|Vízpermetező|Margarétacsokor|Vadvirágcsokor|Tulipáncsokor|Vegyes csokor|Rózsacsokor|Tátikacsokor|Zsebrobot|Kertészrobot|Takarítórobot|Őrdrón|Kiszállító drón|Háztartási robot",
    "el-GR": "Εργαστήριο παιχνιδιών|Εργαστήριο ανθοδετικής|Εργαστήριο ρομποτικής|Τουβλάκι κατασκευής|Κουτί έκπληξη|Μικρό πυροσβεστικό όχημα|Περιστρεφόμενη πλατφόρμα|Χαρταετός ρόμβος|Ψεκαστήρας νερού|Μπουκέτο μαργαρίτες|Μπουκέτο αγριολούλουδα|Μπουκέτο τουλίπες|Ανάμεικτο μπουκέτο|Μπουκέτο τριαντάφυλλα|Μπουκέτο σκυλάκια|Ρομπότ τσέπης|Ρομπότ κηπουρός|Ρομπότ καθαρισμού|Ντρόουν επιτήρησης|Ντρόουν διανομής|Οικιακό ρομπότ",
    "ru-RU": "Мастерская игрушек|Цветочная мастерская|Мастерская роботов|Кубик конструктора|Коробка с сюрпризом|Миниатюрная пожарная машина|Вращающаяся площадка|Ромбовидный воздушный змей|Разбрызгиватель|Букет ромашек|Букет полевых цветов|Букет тюльпанов|Смешанный букет|Букет роз|Букет львиного зева|Карманный робот|Садовый робот|Робот-уборщик|Охранный дрон|Дрон-курьер|Домашний робот",
    "ja-JP": "おもちゃ工房|フラワー工房|ロボット工房|組み立てブロック|びっくり箱|ミニ消防車|回転台|ひし形の凧|水遊びスプリンクラー|デイジーの花束|野花の花束|チューリップの花束|ミックスブーケ|バラの花束|キンギョソウの花束|ポケットロボット|園芸ロボット|掃除ロボット|警備ドローン|配達ドローン|家事ロボット",
    "ko-KR": "장난감 공방|꽃 공방|로봇 공방|조립 블록|깜짝 상자|미니 소방차|회전 놀이판|마름모 연|물 분사기|데이지 꽃다발|들꽃 꽃다발|튤립 꽃다발|혼합 꽃다발|장미 꽃다발|금어초 꽃다발|휴대용 로봇|정원 로봇|청소 로봇|경비 드론|배달 드론|가정용 로봇",
    "zh-CHS": "玩具工坊|花艺工坊|机器人工作台|拼搭积木|惊喜盒|迷你消防车|旋转台|菱形风筝|喷水玩具|雏菊花束|野花花束|郁金香花束|混合花束|玫瑰花束|金鱼草花束|口袋机器人|园艺机器人|清洁机器人|巡逻无人机|送餐无人机|家务机器人",
    "zh-TW": "玩具工坊|花藝工坊|機器人工作臺|拼搭積木|驚喜盒|迷你消防車|旋轉臺|菱形風箏|噴水玩具|雛菊花束|野花花束|鬱金香花束|混合花束|玫瑰花束|金魚草花束|口袋機器人|園藝機器人|清潔機器人|巡邏無人機|送餐無人機|家務機器人",
    "th-TH": "โต๊ะทำของเล่น|โต๊ะจัดดอกไม้|โต๊ะสร้างหุ่นยนต์|ตัวต่อ|กล่องประหลาดใจ|รถดับเพลิงจิ๋ว|แท่นหมุน|ว่าวทรงข้าวหลามตัด|เครื่องพ่นน้ำ|ช่อเดซี|ช่อดอกไม้ป่า|ช่อทิวลิป|ช่อดอกไม้รวม|ช่อกุหลาบ|ช่อดอกลิ้นมังกร|หุ่นยนต์พกพา|หุ่นยนต์ทำสวน|หุ่นยนต์ทำความสะอาด|โดรนรักษาความปลอดภัย|โดรนส่งอาหาร|หุ่นยนต์งานบ้าน",
}

# one | batch | resume | discard | assign | keep | sell | name | description | craft description
# on | off | repair | charge | enable chores | disable chores | activate as | male | female | run amok
# spin | slow | medium | fast | play | practice | show | watch | full | housing | retire prompt | retire failure
WORDS = {
    "en-US": "Make one…|Make a batch…|Resume|Discard|Assign workshop task…|Store finished item|Sell finished item|Item name|Item description|Made in the workshop.|Switch on|Switch off|Repair|Recharge|Enable household chores|Disable household chores|Activate as…|Male|Female|Malfunction|Spin…|Slow|Medium|Fast|Play|Practice trick|Show trick|Watch|The household is full.|Activation is unavailable in university housing.|Retire domestic robots before removing the mod?|A domestic robot could not be retired.",
    "es-ES": "Fabricar una unidad…|Fabricar en serie…|Continuar|Desechar|Asignar trabajo de taller…|Guardar producto terminado|Vender producto terminado|Nombre del producto|Descripción del producto|Fabricado en el taller.|Encender|Apagar|Reparar|Recargar|Activar tareas domésticas|Desactivar tareas domésticas|Activar como…|Masculino|Femenino|Descontrol|Girar…|Lento|Medio|Rápido|Jugar|Practicar truco|Mostrar truco|Mirar|La unidad doméstica está llena.|La activación no está disponible en viviendas universitarias.|¿Retirar los robots domésticos antes de quitar el mod?|No se pudo retirar un robot doméstico.",
    "fr-FR": "Fabriquer une pièce…|Fabriquer en série…|Reprendre|Jeter|Attribuer un travail d’atelier…|Ranger le produit fini|Vendre le produit fini|Nom du produit|Description du produit|Fabriqué dans l’atelier.|Allumer|Éteindre|Réparer|Recharger|Activer les tâches ménagères|Désactiver les tâches ménagères|Activer en tant que…|Masculin|Féminin|Dysfonctionnement|Tourner…|Lent|Moyen|Rapide|Jouer|Répéter un tour|Montrer le tour|Regarder|Le foyer est complet.|Activation indisponible en résidence universitaire.|Mettre les robots domestiques hors service avant de retirer le mod ?|Impossible de mettre un robot domestique hors service.",
    "de-DE": "Ein Stück herstellen…|In Serie herstellen…|Fortsetzen|Verwerfen|Werkstattarbeit zuweisen…|Fertiges Produkt einlagern|Fertiges Produkt verkaufen|Produktname|Produktbeschreibung|In der Werkstatt hergestellt.|Einschalten|Ausschalten|Reparieren|Aufladen|Hausarbeit aktivieren|Hausarbeit deaktivieren|Aktivieren als…|Männlich|Weiblich|Fehlfunktion|Drehen…|Langsam|Mittel|Schnell|Spielen|Trick üben|Trick zeigen|Zuschauen|Der Haushalt ist voll.|Im Studentenwohnheim ist keine Aktivierung möglich.|Haushaltsroboter vor dem Entfernen des Mods außer Betrieb nehmen?|Ein Haushaltsroboter konnte nicht außer Betrieb genommen werden.",
    "it-IT": "Fabbrica un pezzo…|Fabbrica in serie…|Riprendi|Scarta|Assegna lavoro d’officina…|Riponi il prodotto finito|Vendi il prodotto finito|Nome del prodotto|Descrizione del prodotto|Fabbricato in officina.|Accendi|Spegni|Ripara|Ricarica|Attiva le faccende domestiche|Disattiva le faccende domestiche|Attiva come…|Maschio|Femmina|Guasto|Gira…|Lento|Medio|Veloce|Gioca|Esercitati con il trucco|Mostra il trucco|Guarda|L’unità familiare è al completo.|Attivazione non disponibile negli alloggi universitari.|Dismettere i robot domestici prima di rimuovere il mod?|Impossibile dismettere un robot domestico.",
    "pt-PT": "Fabricar uma unidade…|Fabricar em série…|Continuar|Descartar|Atribuir trabalho de oficina…|Guardar produto acabado|Vender produto acabado|Nome do produto|Descrição do produto|Fabricado na oficina.|Ligar|Desligar|Reparar|Recarregar|Ativar tarefas domésticas|Desativar tarefas domésticas|Ativar como…|Masculino|Feminino|Avaria|Girar…|Lento|Médio|Rápido|Brincar|Treinar truque|Mostrar truque|Observar|A unidade familiar está cheia.|Não é possível ativar em alojamentos universitários.|Retirar os robôs domésticos antes de remover o mod?|Não foi possível retirar um robô doméstico.",
    "nl-NL": "Eén exemplaar maken…|Een serie maken…|Hervatten|Weggooien|Werkplaatstaak toewijzen…|Afgewerkt product opbergen|Afgewerkt product verkopen|Productnaam|Productbeschrijving|Gemaakt in de werkplaats.|Aanzetten|Uitzetten|Repareren|Opladen|Huishoudelijke taken inschakelen|Huishoudelijke taken uitschakelen|Activeren als…|Mannelijk|Vrouwelijk|Storing|Draaien…|Langzaam|Gemiddeld|Snel|Spelen|Truc oefenen|Truc laten zien|Kijken|Het huishouden is vol.|Activeren kan niet in studentenhuisvesting.|Huishoudrobots buiten gebruik stellen voordat je de mod verwijdert?|Een huishoudrobot kon niet buiten gebruik worden gesteld.",
    "da-DK": "Fremstil ét eksemplar…|Fremstil en serie…|Fortsæt|Kassér|Tildel værkstedsopgave…|Gem færdigt produkt|Sælg færdigt produkt|Produktnavn|Produktbeskrivelse|Fremstillet på værkstedet.|Tænd|Sluk|Reparer|Oplad|Aktivér husarbejde|Deaktivér husarbejde|Aktivér som…|Han|Hun|Funktionsfejl|Drej…|Langsomt|Middel|Hurtigt|Leg|Øv trick|Vis trick|Se på|Husstanden er fuld.|Kan ikke aktiveres i en studiebolig.|Tag husholdningsrobotter ud af drift, før moddet fjernes?|En husholdningsrobot kunne ikke tages ud af drift.",
    "sv-SE": "Tillverka ett exemplar…|Tillverka en serie…|Fortsätt|Kassera|Tilldela verkstadsuppgift…|Lägg undan färdig produkt|Sälj färdig produkt|Produktnamn|Produktbeskrivning|Tillverkad i verkstaden.|Slå på|Stäng av|Reparera|Ladda|Aktivera hushållssysslor|Avaktivera hushållssysslor|Aktivera som…|Manlig|Kvinnlig|Funktionsfel|Snurra…|Långsamt|Medel|Snabbt|Lek|Öva trick|Visa trick|Titta|Hushållet är fullt.|Aktivering är inte möjlig i studentbostäder.|Ta hushållsrobotarna ur bruk innan modden tas bort?|En hushållsrobot kunde inte tas ur bruk.",
    "no-NO": "Lag ett eksemplar…|Lag en serie…|Fortsett|Kast|Tildel verkstedoppgave…|Lagre ferdig produkt|Selg ferdig produkt|Produktnavn|Produktbeskrivelse|Laget på verkstedet.|Slå på|Slå av|Reparer|Lad opp|Aktiver husarbeid|Deaktiver husarbeid|Aktiver som…|Hann|Hunn|Feilfunksjon|Snurr…|Sakte|Middels|Raskt|Lek|Øv på triks|Vis triks|Se på|Husstanden er full.|Aktivering er ikke mulig i studentboliger.|Ta husholdningsroboter ut av drift før modden fjernes?|En husholdningsrobot kunne ikke tas ut av drift.",
    "fi-FI": "Valmista yksi…|Valmista sarja…|Jatka|Hylkää|Anna pajatehtävä…|Siirrä valmis tuote tavaraluetteloon|Myy valmis tuote|Tuotteen nimi|Tuotteen kuvaus|Valmistettu pajassa.|Käynnistä|Sammuta|Korjaa|Lataa|Ota kotityöt käyttöön|Poista kotityöt käytöstä|Aktivoi…|Mies|Nainen|Toimintahäiriö|Pyöritä…|Hidas|Keskinopea|Nopea|Leiki|Harjoittele temppua|Näytä temppu|Katso|Taloudessa ei ole tilaa.|Aktivointi ei onnistu opiskelija-asunnossa.|Poistetaanko kotitalousrobotit käytöstä ennen modin poistoa?|Kotitalousrobottia ei voitu poistaa käytöstä.",
    "cs-CZ": "Vyrobit jeden kus…|Vyrábět sériově…|Pokračovat|Vyhodit|Zadat práci v dílně…|Uložit hotový výrobek|Prodat hotový výrobek|Název výrobku|Popis výrobku|Vyrobeno v dílně.|Zapnout|Vypnout|Opravit|Dobít|Povolit domácí práce|Zakázat domácí práce|Aktivovat jako…|Muž|Žena|Porucha|Točit se…|Pomalu|Středně|Rychle|Hrát si|Trénovat trik|Předvést trik|Sledovat|Domácnost je plná.|Aktivace na koleji není dostupná.|Vyřadit domácí roboty před odstraněním modu?|Domácího robota se nepodařilo vyřadit.",
    "pl-PL": "Wytwórz jedną sztukę…|Wytwarzaj serię…|Wznów|Wyrzuć|Przydziel pracę w warsztacie…|Schowaj gotowy produkt|Sprzedaj gotowy produkt|Nazwa produktu|Opis produktu|Wykonano w warsztacie.|Włącz|Wyłącz|Napraw|Naładuj|Włącz prace domowe|Wyłącz prace domowe|Aktywuj jako…|Mężczyzna|Kobieta|Usterka|Kręć się…|Wolno|Średnio|Szybko|Baw się|Ćwicz sztuczkę|Pokaż sztuczkę|Obserwuj|Gospodarstwo domowe jest pełne.|Aktywacja w akademiku jest niedostępna.|Wycofać roboty domowe przed usunięciem modyfikacji?|Nie udało się wycofać robota domowego.",
    "hu-HU": "Készíts egy darabot…|Készíts sorozatot…|Folytatás|Kiselejtezés|Műhelymunka kiosztása…|Kész termék eltárolása|Kész termék eladása|Termék neve|Termék leírása|A műhelyben készült.|Bekapcsolás|Kikapcsolás|Javítás|Feltöltés|Házimunka engedélyezése|Házimunka letiltása|Aktiválás másként…|Férfi|Nő|Meghibásodás|Forgás…|Lassú|Közepes|Gyors|Játék|Trükk gyakorlása|Trükk bemutatása|Megnézés|A háztartás megtelt.|A kollégiumban nem lehet aktiválni.|Kivonod a háztartási robotokat a mod eltávolítása előtt?|Nem sikerült kivonni egy háztartási robotot.",
    "el-GR": "Κατασκευή ενός τεμαχίου…|Παραγωγή σειράς…|Συνέχιση|Απόρριψη|Ανάθεση εργασίας στο εργαστήριο…|Αποθήκευση έτοιμου προϊόντος|Πώληση έτοιμου προϊόντος|Όνομα προϊόντος|Περιγραφή προϊόντος|Κατασκευάστηκε στο εργαστήριο.|Ενεργοποίηση|Απενεργοποίηση|Επισκευή|Φόρτιση|Ενεργοποίηση οικιακών εργασιών|Απενεργοποίηση οικιακών εργασιών|Ενεργοποίηση ως…|Άνδρας|Γυναίκα|Δυσλειτουργία|Περιστροφή…|Αργά|Μέτρια|Γρήγορα|Παιχνίδι|Εξάσκηση κόλπου|Επίδειξη κόλπου|Παρακολούθηση|Το νοικοκυριό είναι πλήρες.|Η ενεργοποίηση δεν είναι διαθέσιμη στη φοιτητική κατοικία.|Να αποσυρθούν τα οικιακά ρομπότ πριν αφαιρεθεί το mod;|Δεν ήταν δυνατή η απόσυρση ενός οικιακού ρομπότ.",
    "ru-RU": "Изготовить один предмет…|Изготовить серию…|Продолжить|Выбросить|Поручить работу в мастерской…|Убрать готовое изделие|Продать готовое изделие|Название изделия|Описание изделия|Сделано в мастерской.|Включить|Выключить|Починить|Зарядить|Включить работу по дому|Отключить работу по дому|Активировать как…|Мужской|Женский|Сбой|Вращаться…|Медленно|Средне|Быстро|Играть|Отработать трюк|Показать трюк|Смотреть|В семье нет свободного места.|Активация недоступна в общежитии.|Вывести домашних роботов из эксплуатации перед удалением мода?|Не удалось вывести домашнего робота из эксплуатации.",
    "ja-JP": "1個作る…|まとめて作る…|作業を再開|破棄する|工房の作業を任せる…|完成品をしまう|完成品を売る|製品名|製品の説明|工房で作られた製品です。|電源を入れる|電源を切る|修理する|充電する|家事を許可する|家事を止める|起動する…|男性|女性|故障|回す…|ゆっくり|普通|速く|遊ぶ|芸を練習する|芸を披露する|見る|世帯に空きがありません。|大学の寮では起動できません。|MODを削除する前に家事ロボットを引退させますか？|家事ロボットを引退させられませんでした。",
    "ko-KR": "하나 만들기…|여러 개 만들기…|계속 제작|폐기하기|공방 작업 배정…|완성품 보관|완성품 판매|제품 이름|제품 설명|공방에서 만든 제품입니다.|켜기|끄기|수리하기|충전하기|집안일 활성화|집안일 비활성화|활성화 방식…|남성|여성|오작동|회전하기…|느리게|보통|빠르게|놀기|묘기 연습|묘기 보여 주기|구경하기|가구에 빈자리가 없습니다.|대학 기숙사에서는 활성화할 수 없습니다.|모드를 제거하기 전에 가정용 로봇을 퇴역시킬까요?|가정용 로봇을 퇴역시킬 수 없습니다.",
    "zh-CHS": "制作一件…|批量制作…|继续制作|丢弃|分配工坊任务…|收起成品|出售成品|产品名称|产品说明|在工坊制作。|打开|关闭|维修|充电|启用家务|停用家务|启动为…|男性|女性|故障|旋转…|慢速|中速|快速|玩耍|练习把戏|表演把戏|观看|家庭成员已满。|无法在大学宿舍启动。|移除模组前停用家务机器人吗？|无法停用一台家务机器人。",
    "zh-TW": "製作一件…|批次製作…|繼續製作|丟棄|分配工坊任務…|收起成品|出售成品|產品名稱|產品說明|在工坊製作。|開啟|關閉|維修|充電|啟用家務|停用家務|啟動為…|男性|女性|故障|旋轉…|慢速|中速|快速|玩耍|練習把戲|表演把戲|觀看|家庭成員已滿。|無法在大學宿舍啟動。|移除模組前停用家務機器人嗎？|無法停用一台家務機器人。",
    "th-TH": "ทำหนึ่งชิ้น…|ทำเป็นชุด…|ทำต่อ|ทิ้ง|มอบหมายงานในเวิร์กช็อป…|เก็บสินค้าที่เสร็จแล้ว|ขายสินค้าที่เสร็จแล้ว|ชื่อสินค้า|คำอธิบายสินค้า|ผลิตในเวิร์กช็อป|เปิด|ปิด|ซ่อม|ชาร์จ|เปิดใช้งานงานบ้าน|ปิดใช้งานงานบ้าน|เปิดใช้เป็น…|ชาย|หญิง|ทำงานผิดปกติ|หมุน…|ช้า|ปานกลาง|เร็ว|เล่น|ฝึกท่า|แสดงท่า|เฝ้าดู|ครัวเรือนเต็มแล้ว|เปิดใช้ในหอพักมหาวิทยาลัยไม่ได้|ปลดประจำการหุ่นยนต์งานบ้านก่อนถอดม็อดหรือไม่?|ปลดประจำการหุ่นยนต์งานบ้านไม่ได้",
}

def constants(source):
    return {name: int(key, 16) for name, key in
            re.findall(r"(?:const|readonly) ulong (\w+)\s*=\s*0x([\dA-F]+)UL", source)}


def main():
    folder = STAGE / "text"
    folder.mkdir(parents=True, exist_ok=True)
    source_dir = ROOT / "modules/services/crafting"
    catalog = (source_dir / "WorkbenchCatalog.cs").read_text(encoding="utf-8")
    main_keys = constants(catalog)
    use_keys = constants((source_dir / "WorkbenchUseCatalog.cs").read_text(encoding="utf-8"))
    locale_data = json.loads((ROOT / "resources/localization/catalog.json").read_text(encoding="utf-8"))
    model_data = json.loads((STAGE / "models.json").read_text(encoding="utf-8"))
    keys_by_label = {entry["label"]: entry["keys"] for entry in model_data["objects"]}
    recipes = {}
    for line in catalog.splitlines():
        match = re.match(r'new WorkbenchRecipeData\(\d+,"([^"]+)"', line)
        if match:
            recipes[match[1]] = [int(value, 16) for value in re.findall(r"0x([A-F\d]+)UL", line)]
    assert len(recipes) == 18
    records = []
    for spec in locale_data["locales"]:
        locale = spec["locale"]
        title_language = "es-ES" if locale == "es-MX" else locale
        word_language = "pt-PT" if locale == "pt-BR" else title_language
        names = TITLES[title_language].split("|")
        words = WORDS[word_language].split("|")
        assert len(names) == 21 and len(words) == 32, locale
        rows = {}
        by_name = dict(zip(("ToyWorkbench","FlowerWorkbench","RobotWorkbench",*recipes), names))
        by_name.update({label + "Evil": by_name[label] for label in ("CraftJackBox","CraftKite","CraftSprinkler")})
        by_name.update({f"Workbench{kind}Body": by_name[recipe] for kind,recipe in
                        zip(("Hydro","Clean","Sentry","Munchie"),("CraftHydroBot","CraftCleanBot","CraftSentryBot","CraftMunchieBot"))})
        by_name.update({prop:by_name[product] for prop,product in PROPS.items()})
        for label, keys in keys_by_label.items():
            rows[keys["Name"]] = by_name[label]
            rows[keys["Description"]] = words[9] if label in recipes else by_name[label]
        for label, keys in recipes.items():
            product, title, description, one_path, one, batch_path, batch, resume, discard, assign = keys
            assert product == keys_by_label[label]["OBJD"] and title == keys_by_label[label]["Name"]
            rows.update({one_path:words[0],one:by_name[label] + " · §{0}",batch_path:words[1],
                         batch:by_name[label] + " · §{0}",resume:words[2] + " · " + by_name[label],
                         discard:words[3] + " · " + by_name[label],assign:by_name[label] + " · §{0}"})
        for key,text in dict(AssignPath=words[4],StoreLabel=words[5],SellLabel=words[6] + " · §{0}",
                             NamePrompt=words[7],DescriptionPrompt=words[8]).items():
            rows[main_keys[key]] = text
        for key,index in dict(NamePrompt=7,RobotOn=10,PowerUp=10,RobotOff=11,PowerDown=11,Repair=12,
                              Recharge=13,Chores=14,InitializePath=16,Male=17,Female=18,RunAmok=19,
                              SpinPath=20,SpinSlow=21,SpinMedium=22,SpinFast=23,FullHousehold=28,
                              UniversityHousing=29,RemoveServoWarning=30,RemoveServoFailure=31).items():
            rows[use_keys[key]] = words[index]
        for name,index in dict(Slow=21,Medium=22,Fast=23,Play=24,Practice=25,Show=26,Watch=27,Repair=12).items():
            rows[fnv("Elanvr.OFB0350.Play." + name)] = words[index]
        rows[0x18EF0636A0D1EC11] = words[15]
        rows.update({use_keys[key]:value for key,value in zip(("Power","Fun","Social","Environment"),
            MOTIVES[title_language].split("|"))})
        raw = write_table(rows)
        assert read_table(raw) == rows and all(value.strip() for value in rows.values()), locale
        target = folder / (locale + ".stbl")
        target.write_bytes(raw)
        root = fnv("Elanvr.OFB0350.Workshop.AuthoredText") & 0xffffffffffffff
        number = int(spec["stbl"],16) if isinstance(spec["stbl"],str) else spec["stbl"]
        records.append(resource(target,0x220557da,0,(number << 56) | root))
    assert len(records) == 23
    write_json(STAGE / "text.json", dict(resources=records, authored=True))
    print(len(records), "locale tables,", len(rows), "keys per table")

MOTIVES = {
    "en-US":"Charge|Fun|Social|Surroundings", "es-ES":"Carga|Diversión|Social|Entorno",
    "fr-FR":"Charge|Divertissement|Relations|Environnement", "de-DE":"Ladung|Spaß|Sozial|Umgebung",
    "it-IT":"Carica|Divertimento|Socialità|Ambiente", "pt-PT":"Carga|Diversão|Social|Ambiente",
    "pt-BR":"Carga|Diversão|Social|Ambiente", "nl-NL":"Lading|Plezier|Sociaal|Omgeving",
    "da-DK":"Opladning|Sjov|Social|Omgivelser", "sv-SE":"Laddning|Nöje|Socialt|Omgivning",
    "no-NO":"Lading|Moro|Sosialt|Omgivelser", "fi-FI":"Varaus|Hupi|Sosiaalisuus|Ympäristö",
    "cs-CZ":"Nabití|Zábava|Společenskost|Prostředí", "pl-PL":"Naładowanie|Zabawa|Kontakty|Otoczenie",
    "hu-HU":"Töltöttség|Szórakozás|Társaság|Környezet", "el-GR":"Φόρτιση|Διασκέδαση|Κοινωνικότητα|Περιβάλλον",
    "ru-RU":"Заряд|Досуг|Общение|Обстановка", "ja-JP":"充電量|楽しさ|社交|環境",
    "ko-KR":"충전량|즐거움|사교|환경", "zh-CHS":"电量|娱乐|社交|环境",
    "zh-TW":"電量|娛樂|社交|環境", "th-TH":"พลังงาน|ความสนุก|สังคม|สภาพแวดล้อม",
}

if __name__ == "__main__":
    main()

