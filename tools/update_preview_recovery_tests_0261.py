from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(name,fn):
 p=B/name;s=fn(p.read_text(encoding='utf8'))
 with p.open('wb')as f:f.write(s.encode('utf8'))
def boundary(s):
 s=s[:s.index('namespace Elanvr.OpenForBusiness{public sealed class ClothingSimPreview:')]
 s=s.replace('public ulong Id;public uint Flags;public ThumbnailKey','public ulong Id;public uint Flags;public ThumbnailCamera Camera;public ThumbnailKey')
 s=s.replace('Id=p.InstanceId;Flags=flags;','Id=p.InstanceId;Flags=flags;Camera=ThumbnailCamera.Body;').replace('Id=o.Key.InstanceId;Flags=flags;','Id=o.Key.InstanceId;Flags=flags;Camera=camera;')
 s=s.replace('string type=n.Attributes["cls"].Value;', 'string type=n.Attributes["cls"].Value;if(type=="SceneMgrWindow")throw new Exception("CAS scene control is not supported in these live-mode modals");')
 return s
edit('tests/ClothingUiNativeDoubles.cs',boundary)
old='Check(ClothingSimPreview.LastOutfit!=null,"uniform hands composed outfit to 3D controller");Click(d,0x70);Check(ClothingSimPreview.LastCamera==1,"detail button controls 3D camera");Click(d,0x71);Check(ClothingSimPreview.LastCamera==0,"body button restores 3D framing");'
new='Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image!=null,"uniform shows composed outfit preview");Click(d,0x70);Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image.Key.Camera==ThumbnailCamera.BustCam,"detail button displays head preview");Click(d,0x71);Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image.Key.Camera==ThumbnailCamera.Body,"body button restores full outfit preview");'
def employee(s):assert old in s;return s.replace(old,new)
edit('tests/EmployeeNativeTests0250.cs',employee)
edit('tests/shop_fixture_boundary.py',lambda s:s.replace('public static class ClothingSimPreview{public static void StopAll(){}}',''))
print('Removed fake 3D integration from active test boundaries; restored preview behavior assertions')
