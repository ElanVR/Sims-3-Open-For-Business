"""0.40.10: texts of the ownership transfer (the menu entry is the original EP3 text; Greek and both messages are ours)."""
import json
from pathlib import Path
import add_localization_0410 as step
FINAL = step.OUT / 'added_messages.json'
step.OUT = step.OUT / 'part_d'
TEXTS = json.loads((Path(__file__).with_name('business_transfer_texts_0410.json')).read_text(encoding='utf8'))
step.base.TEXTS = {source: ('src/BusinessTransfer.cs', 'transfer-text', values) for source, values in TEXTS.items()}
if __name__ == '__main__':
    step.main()
    rows = json.loads(FINAL.read_text(encoding='utf8')) + json.loads((step.OUT / 'added_messages.json').read_text(encoding='utf8'))
    assert len({r['id'] for r in rows}) == len(rows)
    FINAL.write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding='utf8')
    print('Total', len(rows))
