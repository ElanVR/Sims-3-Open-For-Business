"""Apply reviewed English batches to stable frozen translation-task indices."""
from pathlib import Path
import json,re,sys
from build_localization_catalog_0300 import B,DEST,O,signature,write,digest

SNAPSHOT=O/'english_authoring_tasks.json'
if not SNAPSHOT.exists():write(SNAPSHOT,json.loads((O/'translation_tasks/en-US.json').read_text(encoding='utf8')))
TASKS=json.loads(SNAPSHOT.read_text(encoding='utf8'))['messages']

def apply(batch):
    path=DEST/'locales/en-US.json';data=json.loads(path.read_text(encoding='utf8'))
    p=DEST/'authored/en-us.provenance.json'
    provenance=json.loads(p.read_text(encoding='utf8'))if p.exists()else dict(schema=1,locale='en-US',entries={})
    for index,translation in batch.items():
        row=TASKS[index];source=row['source']
        assert signature(source)==signature(translation),(index,source,translation)
        assert len(source)-len(source.lstrip())==len(translation)-len(translation.lstrip()),(index,'leading whitespace')
        assert len(source)-len(source.rstrip())==len(translation)-len(translation.rstrip()),(index,'trailing whitespace')
        assert source.count('\n')==translation.count('\n'),(index,'line breaks')
        for token in ('ofbdebug on','ofbdebug off','Elanvr_OpenForBusiness_TS3.package','Mods/Packages','RETIRAR'):
            if token in source:assert token in translation,(index,token)
        identifier=row['id'];data['translations'][identifier]=translation
        provenance['entries'][identifier]=dict(kind='authored_english',source=source,terminology='TS2 Open for Business: Talent Badges, Customer Loyalty, Manager; TS3 adaptation text authored explicitly.')
    write(path,data);write(p,provenance)
    print('English authored:',len(provenance['entries']),'total now:',len(data['translations']),flush=True)

def remaining():
    data=json.loads((DEST/'locales/en-US.json').read_text(encoding='utf8'))['translations']
    for i,row in enumerate(TASKS):
        if row['id']not in data:print(i,row['source'].encode('unicode_escape').decode())

if __name__=='__main__':
    auto={}
    for i,row in enumerate(TASKS):
        source=row['source']
        if source.startswith('Toldo comercial · '):auto[i]=source.replace('Toldo comercial · ','Commercial awning · ',1)
        elif source.startswith(('Vending Machine - ','Food Stand ','Fish - '))or source in ('Pork Chop','Lunch Meat','Lobster Thermador','Family Comfort Soup','Mac & Cheese','Baked Alaska','Chef Salad','Cheesecake','Chili Con Carne','Cereal','Gelatin','Hamburger','Hot Dogs','Spaghetti','Toaster Pastry','Turkey','Layer Cake','Salmon','Pancakes','Stuffed Rainbow Trout'):
            auto[i]=source
    apply(auto)
    remaining()
