"""Validate completed English/NORTH data without running the native game."""
import collections,json,re
from build_localization_catalog_0300 import B,DEST,O,read_json,write,digest,signature
from draft_localization_translations_0300 import validate
LOCALES=['en-US','cs-CZ','da-DK','fi-FI','hu-HU','no-NO','pl-PL','sv-SE']

def main():
    catalog=read_json(DEST/'catalog.json');messages={m['id']:m for m in catalog['messages']};results=[];inputs={str(DEST/'catalog.json'):digest(DEST/'catalog.json')}
    for locale in LOCALES:
        path=DEST/'locales'/(locale+'.json');proof_path=DEST/'authored'/(locale.lower()+'.provenance.json')
        data=read_json(path)['translations'];proof=read_json(proof_path)['entries'];assert set(data)==set(messages),(locale,'missing or extra messages')
        for identifier,value in data.items():
            source=messages[identifier]['source'];validate(source,value);assert signature(source)==signature(value)
            assert re.match(r'^\s*',source).group()==re.match(r'^\s*',value).group(),(locale,identifier,'leading whitespace')
            assert re.search(r'\s*$',source).group()==re.search(r'\s*$',value).group(),(locale,identifier,'trailing whitespace')
            assert '\ufffd'not in value,(locale,identifier,'replacement glyph')
            for command in ('ofbdebug on','ofbdebug off','RETIRAR','Elanvr_OpenForBusiness_TS3.package','Mods/Packages'):
                assert source.count(command)==value.count(command),(locale,identifier,command)
        inputs.update({str(path):digest(path),str(proof_path):digest(proof_path)})
        kinds=collections.Counter(p['kind']for p in proof.values())
        results.append(dict(locale=locale,total=len(data),missing=0,authored_provenance_records=len(proof),provenance_kinds=dict(kinds),collection_title=data['1E3F58D6EA3BC7E6']))
    report=dict(status='PASS',version='0.30.0',inputs=inputs,results=results,
       checks=['Exact message coverage','Original numeric/string identities unchanged by locale data','Format placeholders including specs','Leading/trailing whitespace','Line breaks','Currency markers','Commands and package/path tokens','No replacement glyphs'],
       linguistic_review='Original TS2 seeds retained; extra original semantic matches and native TS3 skill-list values restored. Generic adaptations use reviewed machine assistance with explicit per-message provenance and manual contextual corrections.',
       limits='Data and terminology checks; no native UI layout, shaping or in-game rendering executed. Does not claim professional human review of every language.')
    write(O/'north_review/final_verification.json',report)
    print('PASS:',len(LOCALES),'locales ×',len(messages),'messages; formats/whitespace/commands/currency checked.')
if __name__=='__main__':main()
