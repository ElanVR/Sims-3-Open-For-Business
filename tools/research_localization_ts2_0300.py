"""Read original TS2 translations without filling missing language records.

Only research output is written. Package/resource hashes and original table indices
are retained so a proposed reuse can be checked against its original context.
"""
from pathlib import Path
import argparse,collections,gzip,hashlib,json,re,struct,unicodedata
from ts2_reader import Package,name

B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0/research')
GAME=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
TYPES={0x53545223:'STR#',0x54544173:'TTAs',0x43545353:'CTSS'}

def sha(data):return hashlib.sha256(data).hexdigest()

def normalized(value):
    """Case/spacing/ellipsis normalization; never remove accents or placeholders."""
    return ' '.join(unicodedata.normalize('NFKC',value).replace('\u2026','...').split()).casefold()

def strings(raw):
    if len(raw)<68:raise ValueError('String table shorter than its header')
    fmt,count=struct.unpack_from('<HH',raw,64)
    if fmt!=0xfffd:raise ValueError('Unsupported string format %04X'%fmt)
    pos=68;rows={};descriptions={};decode_errors=[]
    for ordinal in range(count):
        lang=raw[pos];pos+=1
        values=[]
        for field in ('text','description'):
            end=raw.index(0,pos);data=raw[pos:end];pos=end+1
            try:value=data.decode('utf8')
            except UnicodeDecodeError:
                value=data.decode('utf8',errors='replace')
                decode_errors.append(dict(record=ordinal,language=lang,field=field,bytes=data.hex()))
            values.append(value)
        rows.setdefault(str(lang),[]).append(values[0])
        descriptions.setdefault(str(lang),[]).append(values[1])
    # Keep rather than silently discard unknown suffix data.
    return dict(strings=rows,descriptions=descriptions,record_count=count,
                trailing_bytes=raw[pos:].hex(),decode_errors=decode_errors)

def write_json(path,value):
    path.parent.mkdir(parents=True,exist_ok=True)
    temporary=path.with_name(path.name+'.tmp')
    encoded=json.dumps(value,ensure_ascii=False,separators=(',',':')).encode('utf8')
    if path.suffix=='.gz':
        with gzip.GzipFile(filename=str(temporary),mode='wb',mtime=0)as f:f.write(encoded)
    else:temporary.write_bytes(encoded)
    temporary.replace(path)

def read_json(path):
    if str(path).endswith('.gz'):
        with gzip.open(path,'rt',encoding='utf8')as f:return json.load(f)
    return json.loads(Path(path).read_text(encoding='utf8'))

def extract_package(path,refresh=False):
    digest=sha(path.read_bytes());ep=path.relative_to(GAME).parts[0]
    cache=O/'ts2_package_cache'/(ep+'_'+path.stem+'_'+digest[:16]+'.json.gz')
    if cache.exists()and not refresh:return read_json(cache)
    p=Package(path)
    info=dict(ep=ep,path=str(path),sha256=digest,size=len(p.data),tables=[],unsupported=[])
    for ordinal,e in enumerate(p.entries):
        if e[0]not in TYPES:continue
        raw=p.read(e)
        row=dict(tgi='%08X:%08X:%016X'%e[:3],type=TYPES[e[0]],name=name(raw),
                 sha256=sha(raw),index_ordinal=ordinal,offset=e[3],stored_size=e[4],decoded_size=len(raw))
        try:row.update(strings(raw))
        except (ValueError,IndexError,struct.error)as error:
            info['unsupported'].append(dict(row,error=str(error)));continue
        info['tables'].append(row)
    write_json(cache,info)
    print(ep,path.name,len(info['tables']),'tables;',len(info['unsupported']),'unsupported',flush=True)
    return info

def build_lookup(packages,complete):
    """References are [table number, string index, optional pie path component]."""
    tables=[];exact={str(lang):{}for lang in (1,6)};norm={str(lang):{}for lang in (1,6)}
    segments={str(lang):{}for lang in (1,6)}
    package_info=[]
    for package in packages:
        source={k:v for k,v in package.items()if k not in ('tables','unsupported')}
        package_number=len(package_info);package_info.append(source)
        for rawtable in package['tables']:
            table=dict(rawtable,package=package_number);table_number=len(tables);tables.append(table)
            for lang in ('1','6'):
                for index,value in enumerate(table['strings'].get(lang,[])):
                    if not value.strip():continue
                    ref=[table_number,index]
                    exact[lang].setdefault(value,[]).append(ref)
                    norm[lang].setdefault(normalized(value),[]).append(ref)
                    # Pie labels may be used independently by TS3 GetPath. A segment
                    # candidate keeps its full table reference; reuse still needs review.
                    if '/'in value:
                        for part,segment in enumerate(value.split('/')):
                            if segment.strip():segments[lang].setdefault(normalized(segment),[]).append(ref+[part])
    result=dict(schema=1,complete=complete,packages=package_info,tables=tables,
                lookup=dict(exact=exact,normalized=norm,path_segments=segments),
                policy='Blank/missing translations stay blank/missing. EP3 candidates precede EP9; alternatives retain context. Path segments are candidates only, and require matching part counts in each language.')
    write_json(O/'original_ts2_translations.json.gz',result)
    summary=dict(complete=complete,packages=package_info,table_count=len(tables),
                 records=sum(t['record_count']for t in tables),
                 languages=sorted({int(lang)for t in tables for lang in t['strings']}),
                 source_formats=['FFFD (UTF-8 with language per record)'],
                 unsupported=[dict(package=p['path'],**t)for p in packages for t in p['unsupported']],
                 decode_errors=sum(len(t['decode_errors'])for t in tables),
                 exact_terms={l:len(v)for l,v in exact.items()},
                 lookup=str(O/'original_ts2_translations.json.gz'),
                 lookup_sha256=sha((O/'original_ts2_translations.json.gz').read_bytes()))
    write_json(O/'original_ts2_translation_summary.json',summary)
    return result

def candidate(data,ref,kind,language=6):
    number,index,*part=ref;table=data['tables'][number];package=data['packages'][table['package']]
    translations={};missing=[];count=None
    if part:
        values=table['strings'].get(str(language),[])
        count=len(values[index].split('/'))if index<len(values)else None
    for lang,values in table['strings'].items():
        if index>=len(values):missing.append(lang);continue
        value=values[index]
        # A legacy codepage record is retained byte-for-byte in decode_errors.
        # Replacement characters must never become a proposed translation.
        if '\ufffd'in value:missing.append(lang);continue
        if part:
            components=value.split('/')
            if count is None or len(components)!=count:missing.append(lang);continue
            value=components[part[0]]
        translations[lang]=value
    return dict(match_kind=kind,source=dict(ep=package['ep'],package=package['path'],package_sha256=package['sha256'],
                tgi=table['tgi'],type=table['type'],name=table['name'],resource_sha256=table['sha256'],index=index,
                path_component=part[0]if part else None,table_number=number),translations=translations,
                missing_languages=missing,blank_languages=[k for k,v in translations.items()if not v.strip()],
                descriptions={l:vs[index]for l,vs in table['descriptions'].items()if index<len(vs)})

def lookup(text,language=6,data=None,include_segments=True):
    if data is None:data=read_json(O/'original_ts2_translations.json.gz')
    language=str(language);index=data['lookup'];refs=[]
    for key,value in (('exact',text),('normalized',normalized(text))):
        found=index[key].get(language,{}).get(value,[])
        if found:refs=[(r,key)for r in found];break
    if not refs and include_segments:
        refs=[(r,'path_segment')for r in index['path_segments'].get(language,{}).get(normalized(text),[])]
    # Prefer EP3 but do not collapse contexts with different translations.
    result=[candidate(data,r,kind,language)for r,kind in refs]
    result.sort(key=lambda r:(r['source']['ep']!='EP3',r['source']['type']!='TTAs',r['source']['package'],r['source']['tgi'],r['source']['index']))
    return result

def extract(refresh=False):
    packages=[]
    # The first snapshot becomes usable quickly while the large object packages
    # are still being decompressed. Its complete=False flag is explicit.
    paths=[]
    for ep in ('EP3','EP9'):
        paths.extend(sorted((GAME/ep/'TSData/Res/Text').glob('*.package')))
    for path in paths:packages.append(extract_package(path,refresh))
    build_lookup(packages,False)
    print('Text-package lookup available; extracting object catalogs/interactions.',flush=True)
    for ep in ('EP3','EP9'):
        packages.append(extract_package(GAME/ep/'TSData/Res/Objects/objects.package',refresh))
    data=build_lookup(packages,True)
    print('Complete:',len(data['tables']),'tables;',O/'original_ts2_translations.json.gz',flush=True)

def verify():
    data=read_json(O/'original_ts2_translations.json.gz')
    assert data['complete']
    # A synthetic table with a genuine empty translation checks that it is not
    # accidentally replaced by English or displaced by another record.
    raw=b'\0'*64+struct.pack('<HH',0xfffd,5)
    for lang,text,description in [(1,'First','note'),(1,'Second',''),(6,'Primero',''),(6,'',''),(26,'První','')]:
        raw+=bytes([lang])+text.encode('utf8')+b'\0'+description.encode('utf8')+b'\0'
    parsed=strings(raw)
    assert parsed['strings']=={'1':['First','Second'],'6':['Primero',''],'26':['První']}
    assert parsed['descriptions']['1']==['note','']
    assert normalized('  Dirección\u2026  ')==normalized('Dirección...')
    checks=[]
    originals={}
    for label in ('Empleados','Insignias de talento','Habilidades','Ascender a dirección','Centro de maquillaje "Patito feo"'):
        result=lookup(label,data=data)
        assert result,label
        selected=result[0];source=selected['source'];path=Path(source['package'])
        if path not in originals:
            originals[path]=Package(path)
            assert sha(originals[path].data)==source['package_sha256']
        package=originals[path]
        e=next(e for e in package.entries if '%08X:%08X:%016X'%e[:3]==source['tgi'])
        raw=package.read(e);assert sha(raw)==source['resource_sha256']
        direct=strings(raw)['strings']
        part=source['path_component'];original_es=direct['6'][source['index']];original_en=direct['1'][source['index']]
        assert (original_es.split('/')[part]if part is not None else original_es)==label
        assert selected['translations']['1']==(original_en.split('/')[part]if part is not None else original_en)
        checks.append(dict(source=label,original=source,translations=selected['translations']))
    employees=lookup('Empleados',data=data)[0]['translations']
    assert employees['26']=='Zaměstnanci'and employees['28']=='Alkalmazottak'and employees['35']=='Funcionários'
    assert employees['17']=='职员'and employees['18']=='員工'
    write_json(O/'original_ts2_translation_verification.json',dict(status='PASS',complete=True,
        tool_sha256=sha(Path(__file__).read_bytes()),lookup_sha256=sha((O/'original_ts2_translations.json.gz').read_bytes()),
        table_count=len(data['tables']),synthetic_blank_and_index_test=True,primary_replays=checks,
        scope='Read-only extraction and original resource/index replay; no native TS3 UI or visual test.'))
    print('Original translation extraction verified:',len(checks),'primary resource/index replays.',flush=True)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--refresh',action='store_true')
    parser.add_argument('--lookup')
    parser.add_argument('--language',type=int,default=6)
    parser.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    if args.verify:verify()
    elif args.lookup is not None:
        print(json.dumps(lookup(args.lookup,args.language),ensure_ascii=False,indent=2))
    else:extract(args.refresh)

if __name__=='__main__':main()
