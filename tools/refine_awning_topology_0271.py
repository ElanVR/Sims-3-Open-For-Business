"""Use native-frame prototype masks; preserve UI, selection and transactions."""
from prepare_awning_0271 import B, O


def edit(name, changes):
    path = B / name
    baseline = O / 'baseline/sources/src' / path.name
    original = baseline.read_text(encoding='utf8')
    baseline_text = original
    for before, after in changes:
        assert original.count(before) == 1, (name, before)
        original = original.replace(before, after)
    assert path.read_text(encoding='utf8') in (baseline_text, original)
    newline = '\r\n' if b'\r\n' in baseline.read_bytes() else '\n'
    with path.open('wb') as dest:
        dest.write(original.replace('\n', newline).encode('utf8'))


def main():
    edit('modules/core/build_buy/AwningGrid.cs', [
        ('if(count==1)return Orient(wall?"HCap":"HCapPole",1,neighbours);',
         '// COORDINATES maps the original open/high -Y edge to native -Z.\n'
         '   if(count==1)return Orient(wall?"HCap":"HCapPole",4,neighbours);'),
        ('(diagonals&corner)!=0?3:9,neighbours)', '(diagonals&corner)!=0?12:6,neighbours)'),
        ('while(TurnMask(14,turn)!=neighbours)', 'while(TurnMask(11,turn)!=neighbours)'),
        ('int backA=1<<((turn+1)%4),backB=1<<((turn+2)%4);',
         'int backA=1<<((turn+3)%4),backB=1<<turn;'),
        ('return Orient("QExt",1,TurnMask(missing,2));', 'return Orient("QExt",4,TurnMask(missing,2));'),
    ])
    edit('modules/core/lifecycle/Bootstrap.cs', [
        ('AssemblyVersion("0.27.0.0")', 'AssemblyVersion("0.27.1.0")'),
        ('0.27.0 candidata', '0.27.1 candidata'),
        ('"version","0.27.0"', '"version","0.27.1"'),
    ])
    edit('modules/shared/object_adapters/CommercialObjects.cs', [
        ('public int TileX,TileZ,Style,DeckLevel;',
         'public int TileX,TileZ,Style,DeckLevel;public int ToolOrientationVersion;'),
        ('Objects.EnableDropShadow(ObjectId,false);RefreshToolModel();}',
         'Objects.EnableDropShadow(ObjectId,false);RefreshToolModel();AwningBuilder.RecoverOrientation(this);}'),
    ])
    edit('modules/core/build_buy/AwningBuilder.cs', [
        ('private static ulong HistoryLot;', 'private const int NativeOrientationVersion=1;\n  private static ulong HistoryLot;'),
        ('else if(obj.InWorld){World.ObjectSetOpacity',
         'else if(obj.InWorld){RecoverOrientation(obj);World.ObjectSetOpacity'),
        ('  private static Dictionary<string,bool> Affected(',
         '  internal static void RecoverOrientation(CommercialAwning obj)\n'
         '  {\n'
         '   if(!obj.ToolMade||obj.ToolPreview||obj.ToolOrientationVersion>=NativeOrientationVersion)return;\n'
         '   if(obj.TileRoot&&obj.Style>=0&&obj.Style<AwningCatalog.Styles.Length){\n'
         '    // Only these prototypes changed their native connection frame.\n'
         '    // Keep saved IDs, models, cells, positions, supports and prices.\n'
         '    string[] pieces={"HCap","HCapPole","QCap","HCorner","QExt","HT","QT"};\n'
         '    foreach(string piece in pieces)if(obj.ToolModel==AwningCatalog.Model(obj.Style,piece)){Vector3 f=obj.ForwardVector;obj.SetForward(new Vector3(-f.x,f.y,-f.z));break;}\n'
         '   }\n'
         '   obj.ToolOrientationVersion=NativeOrientationVersion;\n'
         '  }\n'
         '  private static Dictionary<string,bool> Affected('),
        ('obj.ToolMade=true;obj.ToolPreview=preview;',
         'obj.ToolMade=true;obj.ToolOrientationVersion=NativeOrientationVersion;obj.ToolPreview=preview;'),
    ])
    print('Native prototype masks corrected; placement/tool UI and native SetForward unchanged.')


if __name__ == '__main__':
    main()
