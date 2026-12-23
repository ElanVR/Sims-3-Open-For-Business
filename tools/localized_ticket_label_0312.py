from pathlib import Path
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12')
def main():
 p=B/'modules/shared/socials/BusinessSocial.cs';s=p.read_text(encoding='utf8');old='TicketAdmission.Considering(v)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Electrón-Ticket"):';assert old in s;s=s.replace(old,'TicketAdmission.Considering(v)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Boleto Electrón-Ticket"):');p.write_text(s,encoding='utf8')
 # Keep the unapproved earlier candidate and its exact source tree as evidence.
 for relative in ('candidate/Elanvr_OpenForBusiness_TS3.package','candidate/manifest.json','sources','compile_manifest.json','Elanvr_OpenForBusiness.dll','Script_0.30.12.bin'):
  source=(O/relative).resolve();target=source.with_name(source.name+'.before_localized_label')
  assert source.is_relative_to(O.resolve())and target.is_relative_to(O.resolve())and not target.exists()
  if source.exists():source.rename(target)
if __name__=='__main__':main()
