"""Enable the declared isolated-test native boundaries only for this test run."""
import os
if os.environ.get('OFB_LOCALIZATION_TEST_BOUNDARY')=='1':
 import subprocess,sys
 from pathlib import Path
 sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
 from localization_test_support_0300 import compiler_args
 _native_popen=subprocess.Popen
 def _localization_test_popen(arguments,*args,**kwargs):
  return _native_popen(compiler_args(arguments),*args,**kwargs)
 subprocess.Popen=_localization_test_popen
