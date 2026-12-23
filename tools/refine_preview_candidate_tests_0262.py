from pathlib import Path
B=Path(__file__).resolve().parents[1]
p=B/'tests/run_clothing_preview_dialog_tests_0262.py';s=p.read_text()
s=s.replace("files=['tests/ClothingPreviewDialogTests.cs'", "ui=O/'ClothingUiBoundary.cs';ui.write_text((B/'tests/ClothingUiNativeDoubles.cs').read_text().replace('\"assets/\"+layout','@\"D:\\\\TS3_Modding_Build\\\\OFB\\\\sim_preview_0_26_2\\\\after\\\\\"+layout'))\nfiles=['tests/ClothingPreviewDialogTests.cs'")
s=s.replace("'tests/ClothingUiNativeDoubles.cs',",'').replace("[str(B/f)for f in files]", "[str(ui)]+[str(B/f)for f in files]")
p.write_text(s)
p=B/'tests/run_employee_preview_tests_0262.py';assert not p.exists();s=(B/'tests/run_employee_tests_0250.py').read_text()
s=s.replace("O=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');D=O/'tests'", "DATA=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_2');D=O/'employee_runtime'")
s=s.replace("'@\"D:\\\\TS3_Modding_Build\\\\OFB\\\\employees_0_25_0\\\\ui\\\\\"+layout'", "'@\"D:\\\\TS3_Modding_Build\\\\OFB\\\\sim_preview_0_26_2\\\\after\\\\\"+layout'")
s=s.replace("O/'oracle.tsv'","DATA/'oracle.tsv'").replace("O/'manifest.json'","DATA/'manifest.json'").replace("O/'tests.json'","O/'employee_tests.json'")
p.write_text(s)
p=B/'tools/gate_sim_preview_0262.py';s=p.read_text().replace("'tests/run_employee_tests_0250.py'","'tests/run_employee_preview_tests_0262.py'").replace("    shutil.copyfile('D:/TS3_Modding_Build/OFB/employees_0_25_0/tests.json',O/'employee_tests.json')\n",'');p.write_text(s)
print('Candidate clothing and uniform integration tests now load the actual three 3D layouts')
