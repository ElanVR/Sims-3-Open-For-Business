"""Version existing package/index/install machinery without touching frozen releases."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def write(name,s):
 p=B/'tools'/name;assert not p.exists();p.write_text(s,encoding='utf8')
def common(s):return s.replace('build_sim_preview_0260','verify_preview_recovery_0261').replace('0.26.0','0.26.1').replace('0260','0261').replace('0_26_0','0_26_1')
gate=common((B/'tools/gate_sim_preview_0260.py').read_text())
gate=gate.replace("['tools/verify_sim_preview_0261.py','tests/run_sim_preview_tests.py','tests/run_clothing_preview_dialog_tests.py','tests/run_employee_tests_0250.py']", "['tools/verify_preview_recovery_0261.py','tests/run_preview_recovery_0261.py','tests/run_employee_tests_0250.py']")
gate=gate.replace("runtime_test_sha256=sha(O/'runtime_tests.json'),",'').replace('preview lifecycle, three dialogs and asset checks','restored dialog previews, employee behavior and asset checks')
write('gate_preview_recovery_0261.py',gate)
package=common((B/'tools/package_sim_preview_0260.py').read_text())
package=package.replace('Abren_Negocios_TS3_0.25.4','Abren_Negocios_TS3_0.26.0').replace('6c17a71e7d659f89873a6687b612e2647e59e4aab6be25c93a8424f611738c63','85a66071ca169f13c5da615c1c921e6eaaea89de714d6cad1472dfc386655012')
package=package.replace("('runtime_test_sha256','runtime_tests.json'),",'').replace("runtime_tests=json.loads((O/'runtime_tests.json').read_text()),",'').replace("('preview_runtime_tests.json',O/'runtime_tests.json'),",'')
package=package.replace('docs/VISTA_3D_ROPA_0_26_0.md','docs/RECUPERACION_PREVIEWS_0_26_1.md').replace('docs/VISTA_3D_ROPA_0_26_1.md','docs/RECUPERACION_PREVIEWS_0_26_1.md')
package=package.replace('assembly_unchanged=False,assembly_version=', 'embedded_3d_enabled=False,assembly_unchanged=False,assembly_version=')
write('package_preview_recovery_0261.py',package)
index=common((B/'tools/index_sim_preview_0260.py').read_text())
index=index.replace('3D preview 0.26.1','Restored stable preview 0.26.1').replace('Vista 3D','Vista previa restaurada').replace('El retrato grande usa el visor nativo; los controles y las miniaturas del catálogo conservan su contenido anterior. Controlador compartido: `ui/shared/sim_preview/scripts/ClothingSimPreview.cs`.','Se restaura el retrato de imagen estable. El visor 3D experimental fue retirado de producción; véase `docs/RECUPERACION_PREVIEWS_0_26_1.md`.')
index=index.replace("else:current['installed_version']='0.25.4'","else:current['installed_version']='0.26.0'")
start=index.index("p.write_text(s[:start]+'Entrega actual:");end=index.index('+s[end:]',start)
index=index[:start]+"p.write_text(s[:start]+'Entrega actual: **0.26.1**, [recuperación de las vistas previas](docs/RECUPERACION_PREVIEWS_0_26_1.md). Se retira el visor 3D experimental tras el cierre reportado. `.project/current_release.json` registra la instalación.'"+index[end:]
index=index.replace('three UI-specific layout revisions','three restored UI layout revisions')
write('index_preview_recovery_0261.py',index)
install=common((B/'tools/install_sim_preview_0260.ps1').read_text())
install=install.replace('Installed_0.25.4_before_0.26.1','Installed_0.26.0_before_0.26.1').replace('6c17a71e7d659f89873a6687b612e2647e59e4aab6be25c93a8424f611738c63','85a66071ca169f13c5da615c1c921e6eaaea89de714d6cad1472dfc386655012')
write('install_preview_recovery_0261.ps1',install)
print('Versioned gate/package/index/install created')
