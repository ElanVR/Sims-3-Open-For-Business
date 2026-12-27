"""0.40.10: texts of the wholesale sale and of the bar, barista and DJ posts (original EP3 menus where they fit)."""
import json
from pathlib import Path
import add_localization_0410 as step
FINAL = step.OUT / 'added_messages.json'
step.OUT = step.OUT / 'part_e'
FILES = {'Vender a precio de coste': 'src/WorkbenchWholesale.cs', 'Trabajar como barista': 'src/VenueInteractions.cs', 'Pedir café': 'src/VenueInteractions.cs'}
TEXTS = json.loads((Path(__file__).with_name('venue_wholesale_texts_0410.json')).read_text(encoding='utf8'))
step.base.TEXTS = {source: (FILES.get(source, 'src/VenuePosts.cs'), 'interaction-name', values) for source, values in TEXTS.items()}
if __name__ == '__main__':
    step.main()
    rows = json.loads(FINAL.read_text(encoding='utf8')) + json.loads((step.OUT / 'added_messages.json').read_text(encoding='utf8'))
    assert len({r['id'] for r in rows}) == len(rows)
    FINAL.write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding='utf8')
    print('Total', len(rows))
