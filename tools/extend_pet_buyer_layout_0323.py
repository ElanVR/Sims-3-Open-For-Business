"""Add native layer pagination/opacity controls to the isolated purchase build."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'tools/build_pet_buy_ui_0323.py';s=p.read_text(encoding='utf8');marker=' # Original add-layer mode replaces help with a compact marking browser in'
 if 'clone_native(0x290'not in s:
  s=s.replace(marker,''' # Paginate all native layers and expose actual compositor opacity.
 clone_native(0x290,0x60,(450,470,687,480));clone_native(0x291,0x60,(494,365,674,377));text(0x292,(447,364,494,379))
'''+marker)
  p.write_text(s,encoding='utf8')
 print('Layer controls added to source builder.')
if __name__=='__main__':main()
