"""Rebuild only changed catalog bindings and the circular platform footprint."""
import json
import build_commercial_objects as b
def main():
 common=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 b.clothing.compile_tool('CommercialPhysicsTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 m=json.loads((b.O/'manifest.json').read_text(encoding='utf8'))
 for o in m['objects']:
  k=o['keys'];label=o['label']
  if label in ['ProduceMarketSign','SynapseSign','ClothingSaleSign','Ticket']:
   o['script']='AdmissionTicketProp'if label=='Ticket'else label;b.tool('CommercialCatalogTool',b.N/'Dresser.objd',b.N/'Dresser.objk',b.O/label,label,f"{k['Name']:016X}",f"{k['Description']:016X}",f"{k['OBJK']:016X}",o['price'],f"{k['Model']:016X}",o['script'],'floor'if label=='Ticket'else'wall','hidden'if label=='Ticket'else'catalog')
  if label=='CarDisplay':b.tool('CommercialPhysicsTool','footprint',b.N/'Dresser_2D1880D46FE4B5A5.ftpt',b.O/(label+'.ftpt'),f"{k['Footprint']:016X}",4.5,'solid','circle')
  for r in o['resources']:r['sha256']=b.sha(b.O/r['file'])
 byfile={r['file']:r for o in m['objects']for r in o['resources']}
 for r in m['resources']:
  if r['file']in byfile:r.update(byfile[r['file']])
 (b.O/'manifest.json').write_text(json.dumps(m,indent=2,ensure_ascii=False),encoding='utf8')
if __name__=='__main__':main()
