"""Public translation drafts for generic authored UI only; never writes locale files.

Usage: python tools/draft_localization_translations_0300.py --locale el-GR --limit 100
Each reviewed draft record has id/source/english/translation/provider. Call draft(locale,
messages) from another tool. Network requests serialize across processes, respect
Retry-After globally, and use one fixed anonymous public endpoint without API keys.
The returned text is untrusted data requiring human/agent review before locale commit.
"""
from pathlib import Path
import argparse,collections,contextlib,hashlib,json,msvcrt,os,re,sys,time,urllib.parse,urllib.request,urllib.error,email.utils
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0/research/machine_drafts')
ENDPOINT='https://translate.googleapis.com/translate_a/single'
PROVIDER='Google Translate public anonymous gtx endpoint'
VERSION='protected-batch-v1'
TARGETS={'zh-CHS':'zh-CN','zh-TW':'zh-TW','no-NO':'no','pt-PT':'pt','pt-BR':'pt','el-GR':'el','ru-RU':'ru','ja-JP':'ja','ko-KR':'ko','th-TH':'th','cs-CZ':'cs','da-DK':'da','fi-FI':'fi','hu-HU':'hu','pl-PL':'pl','sv-SE':'sv','fr-FR':'fr','de-DE':'de','it-IT':'it','nl-NL':'nl'}
FORMAT=re.compile(r'\{\d+(?:,[^}:]+)?(?::[^}]+)?\}')
PROTECTED=re.compile(r'\{\d+(?:,[^}:]+)?(?::[^}]+)?\}|\r\n|\n|\r|§|\bofbdebug(?:\s+(?:on|off))?\b|\bRETIRAR\b|\bOFBDEBUG\b|\bTS[23]\b|\bCAS\b|\bThe Sims [23]\b|\bOpen for Business\b|\b[A-Za-z0-9_.-]+\.(?:package|xml|zip|dll|sims3pack)\b',re.I)
MARKER=re.compile(r'\[\[\[OFB(\d{4})\]\]\]')
TOKEN=re.compile(r'\[{2,3}P(\d{4})\]{2,3}')
def atomic_json(path,data):
 path=Path(path);path.parent.mkdir(parents=True,exist_ok=True);temp=path.with_name(path.name+'.'+str(os.getpid())+'.tmp');temp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf8');os.replace(temp,path)
@contextlib.contextmanager
def network_lock():
 O.mkdir(parents=True,exist_ok=True)
 with (O/'network.lock').open('a+b')as lock:
  lock.seek(0,2)
  if lock.tell()==0:lock.write(b'0');lock.flush()
  while True:
   try:lock.seek(0);msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1);break
   except OSError:time.sleep(.25)
  try:yield
  finally:lock.seek(0);msvcrt.locking(lock.fileno(),msvcrt.LK_UNLCK,1)
def retry_after(value):
 if not value:return 0
 try:return max(0,float(value))
 except ValueError:
  try:return max(0,email.utils.parsedate_to_datetime(value).timestamp()-time.time())
  except (ValueError,TypeError,OverflowError):return 0
def request(text,target):
 statefile=O/'network_state.json'
 for attempt in range(7):
  while True:
   wait=0
   with network_lock():
    state=json.loads(statefile.read_text(encoding='utf8'))if statefile.exists()else{}
    wait=max(state.get('blocked_until',0),state.get('last_request',0)+1.0)-time.time()
    if wait<=0:
     state['last_request']=time.time();atomic_json(statefile,state)
     query=urllib.parse.urlencode(dict(client='gtx',sl='en',tl=target,dt='t',q=text))
     req=urllib.request.Request(ENDPOINT+'?'+query,headers={'User-Agent':'OFB-Localization-Review/1.0','Accept':'application/json'})
     try:
      with urllib.request.urlopen(req,timeout=45)as response:payload=json.loads(response.read().decode('utf8'))
      if not isinstance(payload,list)or not payload or not isinstance(payload[0],list):raise ValueError('Unexpected translation response structure')
      return ''.join(part[0]for part in payload[0]if isinstance(part,list)and part and isinstance(part[0],str))
     except urllib.error.HTTPError as error:
      if error.code not in (429,500,502,503,504):raise
      delay=max(retry_after(error.headers.get('Retry-After')),min(60,2**(attempt+1)))
      state['blocked_until']=time.time()+delay;atomic_json(statefile,state)
      print('Provider backoff HTTP '+str(error.code)+' '+str(round(delay))+'s',flush=True)
      break
     except (urllib.error.URLError,TimeoutError)as error:
      delay=min(60,2**(attempt+1));state['blocked_until']=time.time()+delay;atomic_json(statefile,state)
      print('Provider transport backoff '+str(round(delay))+'s: '+str(error),flush=True)
      break
   if wait>0:time.sleep(min(wait,30))
  time.sleep(.2)
 raise RuntimeError('Provider did not recover after bounded retries; preserve drafts and retry later')
def protect(text):
 leading=re.match(r'^\s*',text).group();trailing=re.search(r'\s*$',text).group();body=text[len(leading):len(text)-len(trailing)if trailing else None];tokens=[]
 def replace(match):tokens.append(match.group());return '[[[P%04d]]]'%(len(tokens)-1)
 return PROTECTED.sub(replace,body),tokens,leading,trailing
def restore(text,tokens,leading,trailing):
 seen=TOKEN.findall(text)
 assert collections.Counter(seen)==collections.Counter('%04d'%n for n in range(len(tokens))),('Protected token mismatch',seen,tokens,text)
 return leading+TOKEN.sub(lambda m:tokens[int(m.group(1))],text.strip())+trailing
def validate(source,text):
 assert isinstance(text,str)and text.strip(),('Empty draft',source)
 assert collections.Counter(FORMAT.findall(source))==collections.Counter(FORMAT.findall(text)),('Format mismatch',source,text)
 assert source.count('\n')==text.count('\n'),('Newline mismatch',source,text)
 assert source.count('§')==text.count('§'),('Currency marker mismatch',source,text)
 assert not TOKEN.search(text)and not MARKER.search(text),('Unrestored marker',text)
 for command in ('RETIRAR','ofbdebug on','ofbdebug off'):
  assert source.count(command)==text.count(command),('Command changed',command,source,text)
def cache_path(locale,message,input_text):
 digest=hashlib.sha256((VERSION+'\0'+locale+'\0'+input_text).encode('utf8')).hexdigest()[:24]
 return O/'cache'/locale/(message['id']+'_'+digest+'.json')
def draft(locale,messages,batch_size=60,max_chars=4200):
 target=TARGETS.get(locale)
 if not target:raise ValueError('Unsupported draft locale: '+locale)
 output=[];pending=[]
 for message in messages:
  text=message.get('english')or message['source'];path=cache_path(locale,message,text)
  if path.exists():
   row=json.loads(path.read_text(encoding='utf8'));validate(message['source'],row['translation']);output.append(row)
  else:pending.append((message,text,path))
 while pending:
  batch=[];length=0
  while pending and len(batch)<batch_size:
   candidate=pending[0];protected=protect(candidate[1]);size=len(protected[0])+23
   if batch and length+size>max_chars:break
   pending.pop(0);batch.append((candidate,protected));length+=size
  text='\n'.join('[[[OFB%04d]]]\n%s'%(n,p[0])for n,(_,p)in enumerate(batch));translated=request(text,target)
  markers=list(MARKER.finditer(translated))
  if [int(m.group(1))for m in markers]!=list(range(len(batch))):raise ValueError('Batch separators changed; do not accept output. Retry smaller batch using cached successful records.')
  for n,((message,input_text,path),(body,tokens,leading,trailing))in enumerate(batch):
   start=markers[n].end();end=markers[n+1].start()if n+1<len(markers)else len(translated)
   try:
    text=restore(translated[start:end],tokens,leading,trailing);validate(message['source'],text)
   except (AssertionError,ValueError)as error:
    if len(batch)>1:
     try:output.extend(draft(locale,[message],batch_size=1,max_chars=max_chars));continue
     except (AssertionError,ValueError)as single_error:error=single_error
    failed=dict(id=message['id'],source=message['source'],english=message.get('english'),locale=locale,error=str(error),raw_response=translated[start:end],review_required=True)
    atomic_json(O/'failed'/locale/(message['id']+'.json'),failed)
    print(locale+': rejected malformed draft '+message['id']+'; requires manual translation',flush=True)
    continue
   row=dict(id=message['id'],source=message['source'],english=message.get('english'),translation=text,locale=locale,provider=PROVIDER,endpoint=ENDPOINT,protection_version=VERSION,review_required=True)
   atomic_json(path,row);output.append(row)
  print(locale+': cached '+str(len(output))+'/'+str(len(messages))+' drafts; review required',flush=True)
 return sorted(output,key=lambda r:r['id'])
def unresolved(locale,limit=None):
 catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));known=json.loads((B/'resources/localization/locales'/(locale+'.json')).read_text(encoding='utf8'))['translations'];english=json.loads((B/'resources/localization/locales/en-US.json').read_text(encoding='utf8'))['translations']
 rows=[dict(id=r['id'],source=r['source'],english=english.get(r['id']))for r in catalog['messages']if r['id']not in known]
 return rows[:limit]if limit else rows
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--locale',required=True);parser.add_argument('--limit',type=int);parser.add_argument('--batch-size',type=int,default=60);args=parser.parse_args();messages=unresolved(args.locale,args.limit);rows=draft(args.locale,messages,batch_size=args.batch_size);path=O/(args.locale+'.review.json');atomic_json(path,dict(locale=args.locale,review_required=True,messages=rows));print(path)
if __name__=='__main__':main()
