"""Build the translation authoring catalog without changing a package or layout.

Original TS2 reuse is recorded per locale and per resource/index. Missing entries
are omitted from locale dictionaries and exported as explicit translation tasks.
"""
from pathlib import Path
import collections,hashlib,json,re,string,sys
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from dbpf import read_index,read_resource
from build_catalog_repairs_0_21_1 import stbl
from research_localization_ts2_0300 import O,read_json,lookup,normalized

DEST=B/'resources/localization'
BASELINE=O.parent/'baseline/Elanvr_OpenForBusiness_TS3.package'
PREFIX='Elanvr/OpenForBusiness/Localization:'

def digest(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def write(path,value):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n',encoding='utf8')

def signature(text):
    try:return sorted((field,spec,conversion)for _,field,spec,conversion in string.Formatter().parse(text)if field is not None)
    except ValueError:return [('INVALID',text,None)]

def baseline_strings():
    values={};conflicts=[]
    for e in read_index(BASELINE):
        if e[0]!=0x220557da:continue
        language=e[2]>>56;tgi='%08X:%08X:%016X'%e[:3]
        for key,value in stbl(read_resource(BASELINE,e)).items():
            target=values.setdefault(key,{})
            if language in target and target[language]['value']!=value:
                conflicts.append(dict(key='%016X'%key,locale=language,previous=target[language],replacement=dict(value=value,tgi=tgi)))
            target[language]=dict(value=value,tgi=tgi)
    return values,conflicts

def context_rank(match,message):
    source=match['source'];name=source['name'].casefold()
    context=' '.join(str(c)for c in message['context']).casefold()
    bad=any(word in name for word in ('attributes','animation','anim -','simantics','skill table','slot names','bone names'))
    score=-1000 if bad else 0
    if source['ep']=='EP3':score+=20
    if '/text/'in source['package'].replace('\\','/').lower():score+=15
    if any(word in name for word in ('business','badge','job assignments','clothing','makeover','salon','talent')):score+=20
    if source['type']=='TTAs'and ('getpath'in context or 'getinteractionname'in context):score+=35
    if source['type']=='CTSS'and message['stbl_keys']:score+=30
    if name=='job assignments'and any(word in context for word in ('jobnames','employee','staff')):score+=25
    if name=='job titles'and 'getpath'in context:score-=50
    if match['match_kind']=='exact':score+=4
    return score

def original_matches(message,data):
    source=message['source'];core=source.strip();prefix=source[:len(source)-len(source.lstrip())];suffix=source[len(source.rstrip()):]
    trial=[(core,'')]
    if core.endswith('...'):trial.append((core[:-3],'...'))
    if core.endswith(':'):trial.append((core[:-1],':'))
    for value,ending in trial:
        for language in (6,1):
            matches=lookup(value,language,data=data)
            matches=[m for m in matches if m['translations'].get('1','').strip()and context_rank(m,message)>-500]
            if matches:
                matches.sort(key=lambda m:-context_rank(m,message))
                return matches,dict(prefix=prefix,suffix=suffix,ending=ending,input_language=language)
    return [],{}

def allowed_original(match,language,source):
    text=match['translations'].get(str(language),'')
    if not text.strip()or '\ufffd'in text:return None,'blank_or_undecodable'
    if signature(text)!=signature(source):return None,'format_mismatch'
    english=match['translations'].get('1','')
    # Original tables sometimes place an untranslated English copy in other
    # language slots. Do not describe those records as completed localization.
    if language!=1 and normalized(text)==normalized(english):
        # Genuine shared short words and branded product names are retained;
        # a full English sentence or engine/debug identifier is not a brand.
        shared={'normal','bronze','platinum','sim','sims','no','ok','filet mignon','chili con carne','omelette'}
        branded=match['source']['type']=='CTSS'and match['source']['index']==0 and bool(re.search(r'\b(?:Sims|SimCity|SimCo|Refrigifreeze|Electron|GazeEase|VeggiStuf|Magisplay|Decra|Servo|SentryBot|MunchieBot|HydroBot|CleanBot)\b',english))
        if normalized(text)not in shared and not branded:return None,'english_fallback'
    return text,None

def main():
    locale_map=read_json(O/'native_runtime/evidence.json')['locale_map']
    rows=read_json(O/'source_catalog.json')
    additions=[]
    for name in ('ledger_catalog_additions.json','root_catalog_additions.json'):
        path=O/name
        if path.exists():
            rows.extend(read_json(path));additions.append(dict(path=str(path),sha256=digest(path)))
    layout_path=O/'layout_control_map.json'
    if layout_path.exists():
        layouts=read_json(layout_path);layouts=layouts['rows']if isinstance(layouts,dict)and'rows'in layouts else layouts
    else:layouts=read_json(O/'packaged_layout_text.json')
    old,conflicts=baseline_strings();messages={};numeric_bindings={};collisions=[]
    def add(source,context,stbl_key=None):
        if not source:return None
        identifier='%016X'%fnv(source);key=PREFIX+identifier
        existing=messages.get(identifier)
        if existing is None:
            existing=dict(id=identifier,source=source,aliases=[],context=[],private_key=key,
                          private_stbl_key='%016X'%fnv(key),stbl_keys=[],format_signature=signature(source))
            messages[identifier]=existing
        elif existing['source'].lower()!=source.lower()or existing['format_signature']!=signature(source):
            collisions.append(dict(id=identifier,first=existing['source'],second=source));return None
        if source!=existing['source']and source not in existing['aliases']:existing['aliases'].append(source)
        if context not in existing['context']:existing['context'].append(context)
        if stbl_key is not None:
            k='%016X'%stbl_key
            if k not in existing['stbl_keys']:existing['stbl_keys'].append(k)
            numeric_bindings[k]=identifier
        return existing
    for row in rows:
        for context in row['context']:add(row['source'],context)
    for key,values in old.items():
        selected=values.get(0x13,values.get(0, next(iter(values.values()))))
        add(selected['value'],dict(boundary='baseline-stbl',key='%016X'%key,resources={str(k):v['tgi']for k,v in values.items()}),key)
    for row in layouts:
        add(row['source'],dict(boundary='packaged-layout',**{k:v for k,v in row.items()if k!='source'}))
    if collisions:
        write(O/'catalog_hash_collisions.json',collisions);raise ValueError('Message hash/format collisions; see catalog_hash_collisions.json')
    originals=read_json(O/'original_ts2_translations.json.gz')
    translations={l['locale']:{}for l in locale_map};provenance={};candidate_report=[];rejections=collections.Counter()
    for identifier,message in sorted(messages.items()):
        source=message['source'];matches,wrap=original_matches(message,originals)
        candidate_report.append(dict(id=identifier,source=source,candidates=[dict(source=m['source'],english=m['translations'].get('1'))for m in matches[:8]],wrapper=wrap))
        per_locale={};provenance[identifier]=per_locale
        for loc in locale_map:
            locale=loc['locale'];language=loc['ts2_language'];chosen=None;record=None
            if locale in ('es-ES','es-MX'):
                chosen=source;record=dict(kind='source_spanish',source=source,shared_ts2_spanish=locale=='es-MX')
            if not re.search(r'[^\W\d_]',re.sub(r'\{[^{}]*\}','',source),re.UNICODE):
                chosen=source;record=dict(kind='invariant_symbols_or_format',source=source)
            if language is not None:
                for match in matches:
                    value,rejection=allowed_original(match,language,source)
                    if rejection:rejections[(locale,rejection)]+=1;continue
                    chosen=wrap.get('prefix','')+value+wrap.get('ending','')+wrap.get('suffix','')
                    if signature(chosen)!=signature(source):rejections[(locale,'wrapped_format_mismatch')]+=1;continue
                    record=dict(kind='original_ts2',**match['source'],match_kind=match['match_kind'],ts2_language=language,wrapper=wrap)
                    break
            if chosen is not None:
                translations[locale][identifier]=chosen;per_locale[locale]=record
    # Existing hand-reviewed locale files remain authoritative on regeneration.
    previous_provenance=read_json(DEST/'provenance.json')if(DEST/'provenance.json').exists()else{}
    previous_provenance=previous_provenance.get('messages',{})
    for loc in locale_map:
        path=DEST/'locales'/(loc['locale']+'.json')
        if not path.exists():continue
        previous=read_json(path).get('translations',{})
        authored_path=DEST/'authored'/(loc['locale'].lower()+'.provenance.json')
        authored=read_json(authored_path).get('entries',{})if authored_path.exists()else{}
        for identifier,value in previous.items():
            prior=authored.get(identifier,previous_provenance.get(identifier,{}).get(loc['locale'],{}))
            if identifier in messages and signature(value)==messages[identifier]['format_signature']and value.strip()and (identifier in authored or prior.get('kind')not in ('original_ts2','source_spanish','invariant_symbols_or_format')):
                translations[loc['locale']][identifier]=value
                provenance[identifier][loc['locale']]=prior or dict(kind='authored_or_reviewed_locale',path=str(path))
    ordered=[messages[k]for k in sorted(messages)]
    inputs=dict(source_catalog=dict(path=str(O/'source_catalog.json'),sha256=digest(O/'source_catalog.json')),additions=additions,
                baseline=dict(path=str(BASELINE),sha256=digest(BASELINE)),layout_inventory=dict(path=str(layout_path if layout_path.exists()else O/'packaged_layout_text.json'),sha256=digest(layout_path if layout_path.exists()else O/'packaged_layout_text.json')),
                original_lookup=dict(path=str(O/'original_ts2_translations.json.gz'),sha256=digest(O/'original_ts2_translations.json.gz')))
    catalog=dict(schema=1,version='0.30.0',locales=locale_map,messages=ordered,numeric_bindings=numeric_bindings,
                 inputs=inputs,casefold_alias_groups=[m['id']for m in ordered if m['aliases']],baseline_conflicts=conflicts,
                 identity_policy='Existing STBL numeric keys and object name_guid/desc_guid bindings are retained. The collection keeps its stable identity while its displayed expansion subtitle is localized.')
    write(DEST/'catalog.json',catalog)
    write(DEST/'provenance.json',dict(schema=1,version='0.30.0',inputs=inputs,messages=provenance))
    coverage=[]
    for loc in locale_map:
        locale=loc['locale'];values=translations[locale];missing=[m for m in ordered if m['id']not in values]
        if '--catalog-only'not in sys.argv:
            write(DEST/'locales'/(locale+'.json'),dict(schema=1,locale=locale,stbl=loc['stbl'],translations=values))
        coverage.append(dict(locale=locale,stbl=loc['stbl'],total=len(ordered),translated=len(values),missing=len(missing),complete=not missing,
                             original_ts2=sum(provenance[k][locale]['kind']=='original_ts2'for k in values)))
        tasks=[dict(id=m['id'],source=m['source'],english=translations['en-US'].get(m['id']),context=m['context'],format_signature=m['format_signature'])for m in missing]
        write(O/'translation_tasks'/(locale+'.json'),dict(locale=locale,total=len(tasks),messages=tasks))
    write(O/'combined_catalog_candidates.json',candidate_report)
    write(O/'localization_coverage.json',dict(catalog_only='--catalog-only'in sys.argv,messages=len(ordered),runtime_source_messages=len(rows),baseline_numeric_keys=len(old),layout_occurrences=len(layouts),casefold_aliases=len(catalog['casefold_alias_groups']),coverage=coverage,
          rejection_counts=[dict(locale=k[0],reason=k[1],count=v)for k,v in sorted(rejections.items())]))
    print('Combined unique messages:',len(ordered),'English missing:',next(r['missing']for r in coverage if r['locale']=='en-US'),flush=True)
    print('Catalog:',DEST/'catalog.json',flush=True)
    print('Translation tasks:',O/'translation_tasks',flush=True)

if __name__=='__main__':main()
