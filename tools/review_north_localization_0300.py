"""Draft/review NORTH locales while preserving original TS2 translations.

This tool never touches another owner's locales. Drafts remain research artifacts
until --commit is explicitly selected after terminology/content review.
"""
import argparse,json,re,sys
from pathlib import Path
from build_localization_catalog_0300 import B,DEST,O,write,signature,fnv
from draft_localization_translations_0300 import draft,unresolved,validate,atomic_json,request,protect,restore,TARGETS
LOCALES=['cs-CZ','da-DK','fi-FI','hu-HU','no-NO','pl-PL','sv-SE']
AWNING={'cs-CZ':'Komerční markýza','da-DK':'Butiksmarkise','fi-FI':'Liikkeen markiisi','hu-HU':'Üzleti napellenző','no-NO':'Butikkmarkise','pl-PL':'Markiza sklepowa','sv-SE':'Butiksmarkis'}
REPORT=O/'north_review'

def load(path):return json.loads(Path(path).read_text(encoding='utf8'))

def seed(locale):
    data=load(DEST/'locales'/(locale+'.json'));path=DEST/'authored'/(locale.lower()+'.provenance.json')
    proof=load(path)if path.exists()else dict(schema=1,locale=locale,entries={})
    catalog=load(DEST/'catalog.json');brand=load(O/'brand_original_translations.json')
    for message in catalog['messages']:
        key=message['id'];source=message['source']
        if key in data['translations']:continue
        if source.startswith('Toldo comercial · '):
            data['translations'][key]=source.replace('Toldo comercial · ',AWNING[locale]+' · ',1)
            proof['entries'][key]=dict(kind='authored_translation',source=source,review='Localized awning type; original hidden style and geometry identifiers retained.')
        elif source=='Abren Negocios':
            row=brand['translations'][locale];data['translations'][key]=row['subtitle']
            proof['entries'][key]=dict(kind='original_ts2_derived_title',source=source,original=row['source'],full_original_title=row['original_full_title'],derivation=row['derivation'])
    atomic_json(DEST/'locales'/(locale+'.json'),data);atomic_json(path,proof)

def refine_originals(locale):
    candidates=load(O/'north_english_original_candidates.json');path=DEST/'locales'/(locale+'.json');data=load(path)
    proof_path=DEST/'authored'/(locale.lower()+'.provenance.json');proof=load(proof_path)
    rejected={'09E6895813F401B5','28C47329C7950BD3','4322C03A45123791','6E3178DA69028E46','C5C36196FE7A55B1','D1C089AE07DC0163','B65F740800675D8E'}
    count=0
    for row in candidates:
        key=row['id']
        if key in data['translations']or key in rejected or locale not in row['values']:continue
        value=row['values'][locale];data['translations'][key]=value['text']
        proof['entries'][key]=dict(kind='original_ts2_semantic_match',source=row['source'],english=row['english'],original=value['original'],review='English master matches original concept; reviewed exclusions for break-object, stock verb, athletic outfit/skill, remove, network verb, open verb/status and eyeliner/mismatched makeup label.')
        count+=1
    atomic_json(path,data);atomic_json(proof_path,proof);print(locale,'additional original concepts:',count,flush=True)

def repair_unchanged(locale):
    path=REPORT/(locale+'.draft.json');data=load(path);known=load(DEST/'locales'/(locale+'.json'))['translations'];count=0
    legitimate={'SimCity SynapseSnapper','Wear’s the Sale?','VeggiStuf','GazeEase Stow ’N’ Show','Cup O Ramen','Crepe Suzette','Spaghetti','Hamburger','Hot Dog','Charisma','Guitar','Salon','Reception','Eyeliner','Mascara','Motivation','Smartphone{0}','Open for Business\n{0}'}
    for row in data['messages']:
        if row['id']in known or row['english']in legitimate or row['translation'].strip().casefold()!=row['english'].strip().casefold():continue
        protected,tokens,leading,trailing=protect(row['english'])
        translated=request(protected,TARGETS[locale]);value=restore(translated,tokens,leading,trailing);validate(row['source'],value)
        row['translation']=value;row['single_label_retry']=True;count+=1
    atomic_json(path,data);print(locale,'isolated label retries:',count,flush=True)

def run(locale):
    seed(locale);messages=unresolved(locale)
    rows=None
    for size in (50,15,5,1):
        try:rows=draft(locale,messages,batch_size=size,max_chars=3800);break
        except (ValueError,AssertionError)as error:
            print(locale,'draft structural validation rejected:',str(error)[:280],'; reducing batch size',flush=True)
    if rows is None:raise RuntimeError(locale+' drafts failed protected validation')
    atomic_json(REPORT/(locale+'.draft.json'),dict(locale=locale,review_required=True,messages=rows))
    print(locale,'drafts ready:',len(rows),flush=True)

def commit(locale):
    rows=load(REPORT/(locale+'.draft.json'))['messages'];path=DEST/'locales'/(locale+'.json');data=load(path)
    proof_path=DEST/'authored'/(locale.lower()+'.provenance.json');proof=load(proof_path)
    manual_path=REPORT/(locale+'.corrections.json');manual=load(manual_path)if manual_path.exists()else{}
    originals=dict(data['translations']);brand=load(O/'brand_original_translations.json')['translations'][locale]['subtitle']
    for row in rows:
        if row['id']in originals:continue
        value=manual.get(row['id'],row['translation'])
        # The public provider deliberately protects the proper expansion title;
        # restore its original localized subtitle after the draft is returned.
        value=value.replace('Open for Business',brand)
        validate(row['source'],value)
        assert signature(value)==signature(row['source']),(locale,row['source'],value)
        data['translations'][row['id']]=value
        proof['entries'][row['id']]=dict(kind='machine_assisted_reviewed',source=row['source'],english=row['english'],provider=row['provider'],
            review='Reviewed batch text and original TS2 glossary; protected placeholders, currency, commands, whitespace and line breaks validated. Original localized expansion subtitle restored.',manual_correction=row['id']in manual)
    catalog={m['id']:m for m in load(DEST/'catalog.json')['messages']}
    for identifier,value in manual.items():
        if identifier in originals:continue
        message=catalog[identifier];validate(message['source'],value)
        assert signature(value)==signature(message['source'])
        data['translations'][identifier]=value
        proof['entries'][identifier]=dict(kind='authored_translation_review',source=message['source'],review='Manual terminology/context correction or complete protected summary template.')
    assert all(data['translations'][k]==v for k,v in originals.items())
    messages=load(DEST/'catalog.json')['messages'];missing=[m['id']for m in messages if m['id']not in data['translations']]
    assert not missing,(locale,'missing',missing)
    atomic_json(path,data);atomic_json(proof_path,proof)
    atomic_json(REPORT/(locale+'.verification.json'),dict(status='PASS',locale=locale,total=len(messages),missing=0,original_seed_values_preserved=len(originals),drafts_reviewed=len(rows),manual_corrections=len(manual),scope='Translation data and formatting checks; no native game rendering or professional human linguistic certification.'))
    print(locale,'complete:',len(data['translations']),flush=True)

def main():
    p=argparse.ArgumentParser();p.add_argument('--locale',choices=LOCALES);p.add_argument('--commit',action='store_true');p.add_argument('--refine-originals',action='store_true');p.add_argument('--repair-unchanged',action='store_true');args=p.parse_args()
    for locale in ([args.locale]if args.locale else LOCALES):
        if args.refine_originals:refine_originals(locale)
        elif args.repair_unchanged:repair_unchanged(locale)
        elif args.commit:commit(locale)
        else:run(locale)
if __name__=='__main__':main()
