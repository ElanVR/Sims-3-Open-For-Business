from pathlib import Path
import json,xml.etree.ElementTree as E,re,collections
O=Path('D:/TS3_Modding_Build/OFB/pet_trace_review_20261105_0523')
def main():
 rows=[]
 for _,node in E.iterparse(O/'OFBDebug_Export_C6735716_snapshot.xml',events=['end']):
  if node.tag!='entry':continue
  rows.append(dict(node.attrib,text=''.join(node.itertext())));node.clear()
 pet=lambda text:bool(re.search(r'PetShop|PetDisplay|PetSale|PET_|Expositor de mascotas',text,re.I))
 relevant=[r for r in rows if pet(r['text'])];trace=[r for r in relevant if r['source']!='STATE']
 print('Entries',len(rows),'pet rows',len(relevant),'non-state pet rows',len(trace));print('Sources',collections.Counter(r['source']for r in rows))
 print('Trace categories',collections.Counter(r['text'].split(';')[0].split('\n')[0]for r in trace))
 events=[r for r in rows if re.search(r'RETAIL_CONSIDERATION|PURCHASE|RETAIL_.*(BUY|FAIL)|NPC_BASKET|SALE_POLICY|ERROR|Exception',r['text'],re.I)]
 for r in events:
  if len(r['text'])<1500 and (pet(r['text'])or r['source']=='ERROR'):print(r['sequence'],r['localTime'],r['simMinutes'],r['text'])
 stocks=collections.defaultdict(list)
 for r in relevant:
  if r['text'].startswith('STOCK;'):stocks[r['text'].split('\n')[0]].append(r)
 for k,rs in stocks.items():print('STOCK',len(rs),rs[0]['localTime'],rs[-1]['localTime'],rs[-1]['text'])
 print('Trace after first pet creation:')
 for r in trace[-20:]:print(r['sequence'],r['localTime'],r['text'][:700])
 report=dict(entries=len(rows),pet_records=relevant,events=events)
 (O/'analysis.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
if __name__=='__main__':main()
