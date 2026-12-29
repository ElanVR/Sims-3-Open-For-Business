"""0.40.19: texts of the inventory of the produce stands and freezers, in the 23 languages (same procedure as 0.40.10)."""
from pathlib import Path
import add_localization_0410 as step
step.OUT = Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_19/localization')
step.base.TEXTS = {
 'Ver contenido': ('src/ShopStorage.cs', 'display-return:GetInteractionName', [
  'View Contents', '查看内容', '檢視內容', 'Zobrazit obsah', 'Se indhold', 'Inhoud bekijken', 'Näytä sisältö', 'Voir le contenu', 'Inhalt ansehen',
  'Προβολή περιεχομένων', 'Tartalom megtekintése', 'Mostra contenuto', '中身を見る', '내용물 보기', 'Vis innhold', 'Pokaż zawartość', 'Ver Conteúdo',
  'Ver Conteúdo', 'Посмотреть содержимое', 'Ver contenido', 'Ver contenido', 'Visa innehåll', 'ดูสิ่งที่อยู่ข้างใน']),
 'Está lleno: caben {0} artículos.': ('src/ShopFixtures.cs', 'display-property:TooltipText', [
  'It is full: it holds {0} items.', '已满：最多可放{0}件物品。', '已滿：最多可放{0}件物品。', 'Je plno: vejde se sem {0} položek.', 'Den er fuld: der er plads til {0} varer.',
  'Dit is vol: er passen {0} artikelen in.', 'Täynnä: tänne mahtuu {0} tuotetta.', 'Plein : contient {0} articles au maximum.', 'Voll: Es passen {0} Artikel hinein.',
  'Είναι γεμάτο: χωράει {0} είδη.', 'Megtelt: {0} árucikk fér bele.', 'È pieno: contiene {0} articoli.', '満杯です。{0}個まで入ります。', '가득 찼습니다. {0}개까지 들어갑니다.',
  'Full: det er plass til {0} varer.', 'Pełne: mieści {0} szt. towaru.', 'Está cheio: cabem {0} artigos.', 'Está cheio: cabem {0} itens.', 'Заполнено: вмещает предметов: {0}.',
  'Está lleno: caben {0} artículos.', 'Está lleno: caben {0} artículos.', 'Fullt: rymmer {0} varor.', 'เต็มแล้ว: ใส่ได้ {0} ชิ้น']),
 'Aquí solo se pueden guardar ingredientes y comida preparada.': ('src/ShopStorage.cs', 'display-call:Notify[1]', [
  'Only ingredients and prepared food can be kept here.', '这里只能存放食材和做好的食物。', '這裡只能存放食材和做好的食物。', 'Sem lze ukládat jen suroviny a hotová jídla.',
  'Her kan der kun opbevares ingredienser og tilberedt mad.', 'Hier kun je alleen ingrediënten en bereid eten bewaren.', 'Täällä voi säilyttää vain raaka-aineita ja valmista ruokaa.',
  'Seuls les ingrédients et les plats préparés peuvent être conservés ici.', 'Hier können nur Zutaten und zubereitete Speisen aufbewahrt werden.',
  'Εδώ φυλάσσονται μόνο υλικά και έτοιμο φαγητό.', 'Itt csak hozzávalók és kész ételek tárolhatók.', 'Qui si possono conservare solo ingredienti e cibi pronti.',
  'ここには食材と調理済みの料理だけを入れられます。', '이곳에는 재료와 조리된 음식만 보관할 수 있습니다.', 'Her kan du bare oppbevare ingredienser og tilberedt mat.',
  'Można tu przechowywać tylko składniki i gotowe potrawy.', 'Aqui só se podem guardar ingredientes e comida preparada.', 'Aqui só é possível guardar ingredientes e comida pronta.',
  'Здесь можно хранить только ингредиенты и готовую еду.', 'Aquí solo se pueden guardar ingredientes y comida preparada.', 'Aquí solo se pueden guardar ingredientes y comida preparada.',
  'Här kan man bara förvara ingredienser och tillagad mat.', 'ที่นี่เก็บได้เฉพาะวัตถุดิบและอาหารที่ปรุงแล้ว']),
}
if __name__ == '__main__':
    step.main()
