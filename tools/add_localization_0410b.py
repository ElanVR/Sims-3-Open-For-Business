"""0.40.10: texts of the Servo tune-up (official TS2 names where TS2 has the language) and of the customer without money."""
import json
from pathlib import Path
import add_localization_0410 as step
FINAL = step.OUT / 'added_messages.json'
step.OUT = step.OUT / 'part_b'
step.base.TEXTS = {
 'Poner a punto': ('src/WorkbenchServoTuneUp.cs', 'interaction-name', [
  'Tune Up', '调节', '調整', 'Vyladit', 'Justér', 'Lekker bijstellen', 'Viritä', 'Arranger les réglages', 'Antörnen', 'Ρύθμιση', 'Finomhangolás',
  'Porta su di giri', '調整する', '튜닝하기', 'Oppgrader', 'Dostrajaj', 'Afinar', 'Ajuste', 'Отрегулировать', 'Poner a punto', 'Poner a punto', 'Trimma', 'ปรับ\u200bเครื่อง']),
 '{0} no tiene dinero suficiente para este producto.': ('src/CustomerAttention.cs', 'display-call:Notify', [
  '{0} does not have enough money for this product.', '{0}没有足够的钱购买这件商品。', '{0}沒有足夠的錢購買這件商品。', '{0} nemá na tento výrobek dost peněz.',
  '{0} har ikke penge nok til denne vare.', '{0} heeft niet genoeg geld voor dit product.', '{0}: rahat eivät riitä tähän tuotteeseen.',
  "{0} n'a pas assez d'argent pour ce produit.", '{0} hat nicht genug Geld für dieses Produkt.', '{0}: δεν επαρκούν τα χρήματα για αυτό το προϊόν.',
  '{0} pénze nem elég erre a termékre.', '{0} non ha abbastanza soldi per questo prodotto.', '{0}にはこの商品を買うお金が足りません。',
  '{0}에게는 이 상품을 살 돈이 부족합니다.', '{0} har ikke nok penger til denne varen.', '{0} nie ma dość pieniędzy na ten produkt.',
  '{0} não tem dinheiro suficiente para este produto.', '{0} não tem dinheiro suficiente para este produto.', '{0}: не хватает денег на этот товар.',
  '{0} no tiene dinero suficiente para este producto.', '{0} no tiene dinero suficiente para este producto.', '{0} har inte tillräckligt med pengar för den här varan.',
  '{0} มีเงินไม่พอสำหรับสินค้านี้']),
}
if __name__ == '__main__':
    step.main()
    rows = json.loads(FINAL.read_text(encoding='utf8')) + json.loads((step.OUT / 'added_messages.json').read_text(encoding='utf8'))
    assert len({r['id'] for r in rows}) == len(rows)
    FINAL.write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding='utf8')
    print('Total', len(rows))
