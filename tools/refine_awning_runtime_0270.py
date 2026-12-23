"""Apply scoped runtime checks/history wiring in place, preserving NTFS aliases."""
from prepare_awning_0270 import B, O


def edit(name, edits):
    target = B / name
    source = target.read_text(encoding='utf8')
    old = O / 'baseline/sources/src' / target.name
    original = old.read_text(encoding='utf8')
    result = original
    for before, after in edits:
        assert result.count(before) == 1, (name, before)
        result = result.replace(before, after)
    assert source in (original, result), name
    with target.open('wb') as dest:
        dest.write(result.replace('\r\n', '\n').replace('\n', '\r\n').encode('utf8'))


def main():
    edit('ui/awning_tool/scripts/AwningMarker.cs', [
        ('using System;\n', 'using System;\nusing System.Collections.Generic;\n'),
        ('private Window Root;private readonly Window Main;private const uint Base=0xd0fba000;',
         'private Window Root;private readonly Window Main;private const uint Base=0xd0fba000;\n'
         '  private readonly Dictionary<int,WindowBase> Controls=new Dictionary<int,WindowBase>();private WindowBase Post;'),
        ('if(Root==null)throw new InvalidOperationException("Falta el marcador de toldos.");Root.IgnoreMouse=true;Root.Visible=false;',
         'if(Root==null)throw new InvalidOperationException("Falta el marcador de toldos.");\n'
         '   try{Root.IgnoreMouse=true;Root.Visible=false;Post=Require(Base+1);\n'
         '    for(int i=100;i<196;i++)Controls.Add(i,Require(Base+(uint)i));\n'
         '    for(int i=200;i<232;i++)Controls.Add(i,Require(Base+(uint)i));\n'
         '   }catch{Root.Dispose();Root=null;throw;}'),
        ('  private bool Project(Vector3 position,out Vector2 screen)',
         '  private WindowBase Require(uint id)\n'
         '  {WindowBase control=Root.GetChildByID(id,true);if(control==null)throw new InvalidOperationException("Falta el control del marcador de toldos: "+id.ToString("x8"));control.IgnoreMouse=true;return control;}\n'
         '  private bool Project(Vector3 position,out Vector2 screen)'),
        ('WindowBase dot=Root.GetChildByID(Base+(uint)(first+i),true);', 'WindowBase dot=Controls[first+i];'),
        ('WindowBase icon=Root.GetChildByID(Base+1,true);', 'WindowBase icon=Post;'),
    ])
    edit('ui/awning_tool/scripts/AwningToolUI.cs', [
        ('private static bool HoverValid,MarkerValid=true;', 'private static bool HoverValid,MarkerValid=true,HoverTraced;'),
        ('Button(0x20).Enabled=AwningBuilder.CanUndo;Button(0x21).Enabled=AwningBuilder.CanRedo;',
         'Button(0x20).Enabled=AwningBuilder.CanUndo;Button(0x21).Enabled=AwningBuilder.CanRedo;\n'
         '    if(Input!=null)Input.UpdateHistory(AwningBuilder.CanUndo,AwningBuilder.CanRedo);'),
        ('if(Grid==null)throw new InvalidOperationException("Falta la cuadrícula nativa de toldos.");',
         'if(Grid==null)throw new InvalidOperationException("Falta la cuadrícula nativa de toldos.");\n'
         '    if(Catalog.GetChildByID(Base+0x11,true)as Text==null||Button(0x20)==null||Button(0x21)==null||Button(0x23)==null||Button(0x24)==null)throw new InvalidOperationException("El catálogo de toldos tiene identificadores de control incompatibles.");'),
        ('Input=new AwningSceneInput(Scene,Down,Move,Up,CancelInput,CancelTool,Key);',
         'Input=new AwningSceneInput(Scene,Down,Move,Up,CancelInput,CancelTool,Key);\n'
         '    Input.LeaseHistory(Controller,delegate{History(false);},delegate{History(true);});\n'
         '    Input.UpdateHistory(AwningBuilder.CanUndo,AwningBuilder.CanRedo);'),
        ('Active=true;EraseMode=false;Toggle.Selected=true;', 'Active=true;EraseMode=false;HoverTraced=false;Toggle.Selected=true;'),
        ('if(!HoverValid||x!=X1||z!=Z1||Level!=DisplayLevel){',
         'if(!HoverTraced){HoverTraced=true;Bootstrap.Trace("AWNING_CURSOR_READY; cell="+x+","+z+"; plane="+height+"; level="+DisplayLevel);}\n'
         '   if(!HoverValid||x!=X1||z!=Z1||Level!=DisplayLevel){'),
    ])
    edit('modules/core/lifecycle/Bootstrap.cs', [
        ('AssemblyVersion("0.26.13.0")', 'AssemblyVersion("0.27.0.0")'),
        ('0.26.13 candidata', '0.27.0 candidata'),
        ('"version","0.26.13"', '"version","0.27.0"'),
    ])
    print('Awning controls validated at open; marker controls cached; native history leased only while active.')


if __name__ == '__main__':
    main()
