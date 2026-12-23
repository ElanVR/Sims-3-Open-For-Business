"""Semantic/transaction regression tests for source localization planning."""
from pathlib import Path
import importlib.util,json,tempfile,unittest,sys,os
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('localize_sources_0300',ROOT/'tools/localize_sources_0300.py')
mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)
PARSER=mod.load_parser(Path('D:/TS3_Modding_Build/OFB/localization_research/python_deps'))
class PlanTests(unittest.TestCase):
 def plan(self,code,name='BusinessUI.cs'):
  with tempfile.TemporaryDirectory()as folder:
   base=Path(folder);path=base/name;path.write_bytes(code.encode('utf8'));old=mod.B;mod.B=base
   try:
    planner=mod.Planner(PARSER);planner.build(path)
    result=code.encode('utf8')
    for file in planner.files:
     for edit in sorted(file['edits'],key=lambda r:r['start'],reverse=True):result=result[:edit['start']]+edit['after'].encode('utf8')+result[edit['end']:]
    return result.decode('utf8'),planner
   finally:mod.B=old
 def test_command_id_and_branch_are_stable(self):
  code='class X{void F(){rows.Add(Row("Abrir negocio","Abrir negocio","Estado"));if(command=="Abrir negocio")Open();}}'
  result,p=self.plan(code)
  self.assertIn('Row("Abrir negocio",'+mod.CALL+'("Abrir negocio"),',result)
  self.assertIn('command=="Abrir negocio"',result)
  self.assertEqual(result.count(mod.CALL),2)
 def test_action_choice_tokens_only_change_display_copy(self):
  code='class X{void Action(){foreach(string s in actions)Row(s,s,"");}void F(){string chosen=Action("Menú","Abrir","Cerrar");if(chosen=="Abrir")Open();}}'
  result,p=self.plan(code)
  self.assertIn('Row(s,'+mod.CALL+'(s),"")',result)
  self.assertIn('Action('+mod.CALL+'("Menú"),"Abrir","Cerrar")',result)
  self.assertIn('chosen=="Abrir"',result)
  self.assertIn('Abrir',p.catalog)
 def test_complete_sentence_and_argument_order(self):
  code='class X{void F(){Bootstrap.Notify(actor,"Comprar "+NextName()+" por §"+NextPrice()+"?",false);}}'
  result,p=self.plan(code)
  self.assertIn(mod.CALL+'("Comprar {0} por §{1}?",NextName(),NextPrice())',result)
  self.assertEqual(result.count('NextName()'),1);self.assertEqual(result.count('NextPrice()'),1)
 def test_numeric_addition_before_text_retains_group(self):
  code='class X{void F(){Bootstrap.Notify(actor,a+b+" artículos",false);}}'
  result,p=self.plan(code)
  self.assertIn(mod.CALL+'("{0} artículos",a+b)',result)
 def test_conditional_stays_lazy_and_both_labels_translated(self):
  code='class X{string GetInteractionName(){return Free?"Ofrecer cambio gratis":"Comprar por §"+Price();}}'
  result,p=self.plan(code)
  self.assertIn('return Free?'+mod.CALL+'("Ofrecer cambio gratis"):'+mod.CALL+'("Comprar por §{0}",Price())',result)
 def test_animation_reflection_debug_and_asset_calls_untouched(self):
  code='class X{void F(){driver.RequestState(true,"x","Enter");GetType().GetMethod("Configure");ClothingDiagnostics.Record("cart","UI accepted; kind="+kind,actor,target);Bootstrap.Trace("OFB_STATE; x="+x);ResourceKey.CreateUILayoutKey("Elanvr.Window",0);}}'
  result,p=self.plan(code)
  self.assertEqual(code,result);self.assertFalse(p.catalog)
 def test_no_translation_of_native_recipe_alias_keys(self):
  code='class X{void F(){var recipe=Match(OtherAliases(source.Name));var entry=new Entry{Name=source.Name,RecipeKey=recipe.Key};}string[] OtherAliases(string name){switch(name){case "Chef Salad":return new[]{"AutumnSalad"};}return new[]{name};}}'
  result,p=self.plan(code,'RestaurantMenu.cs')
  self.assertIn('Match(OtherAliases(source.Name))',result)
  self.assertIn('Name='+mod.CALL+'(source.Name)',result)
  self.assertIn('case "Chef Salad":return new[]{"AutumnSalad"}',result)
 def test_static_display_labels_are_not_frozen_at_load(self):
  code='class X{public static readonly string[] JobNames={"Ventas","Caja"};}'
  result,p=self.plan(code)
  self.assertIn('string[] JobNames { get { return new string[]{',result)
  self.assertNotIn('readonly',result)
  self.assertEqual(result.count(mod.CALL),2)
 def test_nonascii_source_offsets_keep_adjacent_ids_unchanged(self):
  code='class X{string id="animación";void F(){Bootstrap.Notify(actor,"¡Hola, "+name+"!",false);}}'
  result,p=self.plan(code)
  self.assertIn('id="animación"',result)
  self.assertIn(mod.CALL+'("¡Hola, {0}!",name)',result)
 def test_badge_enum_picker_uses_localized_label(self):
  code='class X{void F(){BusinessUI.Row(badge,badge.ToString(),"Enseñanza");}}'
  result,p=self.plan(code,'BusinessSocial.cs')
  self.assertIn('Row(badge,global::Elanvr.OpenForBusiness.BadgeRules.Names[(int)badge],',result)
 def test_apply_checks_all_hashes_and_preserves_hardlinks(self):
  with tempfile.TemporaryDirectory()as folder:
   root=Path(folder);first=root/'first.cs';first.write_bytes(b'before');link=root/'linked.cs';os.link(first,link)
   plan={'files':[dict(file='first.cs',sha256_before=mod.sha(b'before'),sha256_after=mod.sha(b'after'),edits=[dict(start=0,end=6,before='before',after='after')])]}
   mod.apply_plan(plan,root);self.assertEqual(link.read_bytes(),b'after');self.assertEqual(first.stat().st_ino,link.stat().st_ino)
   with self.assertRaises(AssertionError):mod.apply_plan(plan,root)
if __name__=='__main__':unittest.main()
