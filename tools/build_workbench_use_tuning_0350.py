"""Private native autonomy tuning for ported product interactions.

Uses an actual base-game toy ITUN envelope. Runtime applies original TS2
speed-specific motive rates; the native record advertises Fun without adding
a second motive flow or changing any base-game tuning resource.
"""
import json,hashlib,sys,xml.etree.ElementTree as ET
from research_workbenches_0350 import B,O,dump
sys.path.insert(0,str(B))
from package_mod import fnv
def main():
 out=O/'use_tuning';out.mkdir(exist_ok=True);source=O/'research/use/03B33DDF_00000000_E6D10772CEBE2443.itun';root=ET.fromstring(source.read_bytes());root.find('Interaction').set('name','Elanvr.OpenForBusiness.WorkbenchTwirl+Definition');root.find('Object').set('name','Sims3.Gameplay.Objects.ElanvrBusiness.CraftTwirl');t=root.find('Current_Tuning');t.find('BaseAvailability/AgeSpeciesAvail').set('AgeSpeciesValue','P,C');t.find('BaseAvailability/Misc').set('DisallowedFromInventory','True');trade=t.find('Tradeoff');trade.set('name','OFB0350Twirl');trade.find('Exit').set('interruptible','True');output=trade.find('Output');output.clear();ET.SubElement(output,'Change',dict(type='Fun',advertised='60',locked='True',actual='0',updateType='ContinuousFlow',timeDependsOn='False',updateEvenOnFailure='False',updateAboveAndBelowZero='Either'));t.find('Notes').set('Notes','Private OFB product. Original speed-specific Fun is applied only by WorkbenchTwirl.Poll.');ET.indent(root);name='Elanvr.OFB0350.Tuning.Twirl';p=out/(name+'.xml');p.write_bytes(ET.tostring(root,encoding='utf-8',xml_declaration=True));resource=dict(type=0x03b33ddf,group=0,instance=fnv(name),file=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest(),interaction=root.find('Interaction').get('name'),object=root.find('Object').get('name'),native_envelope_sha256=hashlib.sha256(source.read_bytes()).hexdigest());dump(out/'manifest.json',dict(version='0.35.0',resources=[resource],native_game_executed=False,native_source=str(source),scope='Native Fun advertisement and availability only; original motive flows remain in runtime'))
 print('Private product autonomy tuning:',len([resource]),'resource')
if __name__=='__main__':main()
