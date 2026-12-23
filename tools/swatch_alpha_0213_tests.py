"""Source-TXMT alpha regression for the real atlas producers; no game access."""
import ast,copy,io,json,tempfile,unittest
from pathlib import Path
import numpy as np
from PIL import Image
import swatch_audit_0213_inventory as original
import build_restaurant_models as models
import build_catalog_repairs as catalog

B=models.BASE

def catalog_functions():
 # Run the production nested producers without entering main(), which is tied
 # to immutable historical 0.21.0/0.21.1 release paths and must never be rerun.
 tree=ast.parse((B/'tools/build_catalog_repairs.py').read_text(encoding='utf8'))
 main=next(n for n in tree.body if isinstance(n,ast.FunctionDef)and n.name=='main')
 body=[n for n in main.body if isinstance(n,ast.FunctionDef)and n.name in ['image','atlas_variant']]
 assert len(body)==2
 env=dict(vars(catalog));env.update(cache={},material=original.props)
 exec(compile(ast.Module(body=body,type_ignores=[]),'<production catalog atlas producers>','exec'),env)
 return env

class OriginalAtlasAlpha(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.producers=catalog_functions()

 def test_source_inventory_limits_affected_defaults(self):
  # Oracle is the owned TS2 material data, independent of converter assertions.
  actual={(label,g['name'],float(g['properties'].get('stdMatAlphaMultiplier','1')))
          for label in original.OBJECTS for g in original.groups(label)
          if float(g['properties'].get('stdMatAlphaMultiplier','1'))!=1}
  self.assertEqual(actual,{('FoodShrine','fooddisplayfreezercaseempty_glass',.5),('FoodTemple','fooddisplayfreezercasealternateempty_glass',.5),('CarDisplay','glow',.2)})

 def test_real_atlas_source_alpha_and_rgb(self):
  old_output=models.O;old_texture=models.texture;models.texture=catalog.c.trade.texture
  try:
   with tempfile.TemporaryDirectory(prefix='ofb_alpha_0213_')as temporary:
    models.O=Path(temporary)
    for label in ['FoodShrine','FoodTemple','CarDisplay','DecraChill','JustShelves']:
     with self.subTest(label=label):
      obj=original.OBJECTS[label];gs=copy.deepcopy(original.groups(label))
      for g in gs:g['uv']=g['source_uv']
      models.atlas(gs,label)
      png=(models.O/(label+'.png')).read_bytes();actual=np.array(Image.open(io.BytesIO(png)).convert('RGBA'));old=np.array(Image.open(B/obj['folder']/(label+'.png')).convert('RGBA'))
      self.assertTrue(np.array_equal(actual[:,:,:3],old[:,:,:3]),'RGB changed while fixing alpha')
      if label in ['DecraChill','JustShelves']:
       self.assertTrue(np.array_equal(actual,old),'Unaffected opaque/cutout or uniform-glass material changed')
      else:
       # Negative control: existing 0.21.2 source atlas misses the multiplier.
       historical=original.triangle_alpha_samples(label,obj['variants'][0],(B/obj['folder']/(label+'.png')).read_bytes())
       self.assertTrue(any(r['mae']>.15 for r in historical),'Regression no longer distinguishes the broken baseline')
      for sample in original.triangle_alpha_samples(label,obj['variants'][0],png):
       self.assertLess(sample['mae'],.003,sample)
       self.assertLess(sample['max_error'],.003,sample)
  finally:models.O=old_output;models.texture=old_texture

 def test_all_affected_recolors_and_cache_do_not_double_multiply(self):
  atlas=self.producers['atlas_variant'];image=self.producers['image']
  variants=0
  for label in ['FoodShrine','FoodTemple','CarDisplay']:
   obj=original.OBJECTS[label];gs=original.groups(label);base=Image.open(io.BytesIO((B/obj['folder']/(label+'.png')).read_bytes()))
   for vi,variant in enumerate(obj['variants']):
    with self.subTest(label=label,variant=vi):
     mapping={int(k):v for k,v in variant['mapping'].items()};result=atlas(gs,mapping,base.size);out=io.BytesIO();result.save(out,format='PNG')
     oldpng=B/'local_ts3_catalog_repairs'/variant['png']if variant['png']else B/obj['folder']/(label+'.png')
     old=np.array(Image.open(io.BytesIO(oldpng.read_bytes())).convert('RGBA'))
     self.assertTrue(np.array_equal(np.array(result)[:,:,:3],old[:,:,:3]),'Variant RGB or padding changed')
     for sample in original.triangle_alpha_samples(label,variant,out.getvalue()):
      self.assertLess(sample['mae'],.003,sample)
      self.assertLess(sample['max_error'],.003,sample)
     # An atlas invocation that reads cached material images is identical.
     again=atlas(gs,mapping,base.size)
     self.assertTrue(np.array_equal(np.array(result),np.array(again)))
     variants+=1
   for g,p in original.effective(label,obj['variants'][0]):
    first=image(p);second=image(p);src=original.image(p)
    self.assertTrue(np.array_equal(np.array(first)[:,:,3],np.array(src)[:,:,3]),'Cached source alpha was multiplied before atlas composition')
    self.assertTrue(np.array_equal(np.array(first),np.array(second)))
  self.assertEqual(variants,11)

 def test_opaque_cutout_and_original_untextured_alpha_unchanged(self):
  image=self.producers['image']
  for label in original.OBJECTS:
   for g,p in original.effective(label,original.OBJECTS[label]['variants'][0]):
    if float(p.get('stdMatAlphaMultiplier','1'))!=1:continue
    with self.subTest(label=label,subset=g['name']):
     source=original.image(p);actual=image(p)
     self.assertTrue(np.array_equal(np.array(source)[:,:,3],np.array(actual)[:,:,3]))
     # Source image remains untouched by a call that does apply multiplication.
     before=np.array(source).copy();models.apply_material_alpha(source,dict(p,stdMatAlphaMultiplier='.5'))
     self.assertTrue(np.array_equal(np.array(source),before))

if __name__=='__main__':unittest.main(verbosity=2)
