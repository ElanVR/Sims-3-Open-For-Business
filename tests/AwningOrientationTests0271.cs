using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.SimIFace;

// Expected open edges were measured from owned TS2 GMDC+CRES geometry.
// This executes the real TS3 Quaternion implementation, not a rotation double.
class AwningOrientationTests0271
{
    static int Checks;
    static readonly int[] Dx = { 0, 1, 0, -1 }, Dz = { 1, 0, -1, 0 };
    static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); Checks++; }
    static int Turn(int mask, int turns) { return AwningGrid.TurnMask(mask, turns); }
    static int WorldMask(int original, int turns)
    {
        var q = Quaternion.MakeFromForwardVector(new Vector3(Dx[turns], 0, Dz[turns]));
        int mask = 0;
        for (int n = 0; n < 4; n++) if ((original & (1 << n)) != 0)
        {
            var p = Quaternion.VRotate(q, new Vector3(Dx[n], 0, Dz[n]));
            int side = Math.Abs(p.x) > Math.Abs(p.z) ? (p.x > 0 ? 1 : 3) : (p.z > 0 ? 0 : 2);
            mask |= 1 << side;
        }
        return mask;
    }
    static void Expect(int neighbours, int diagonals, bool wall, string piece, int original)
    {
        var s = AwningGrid.Shape(neighbours, diagonals, wall);
        Check(s.Piece == piece, "piece for " + neighbours + "/" + diagonals + ": " + s.Piece);
        int wanted = piece == "QExt" ? Turn((~neighbours) & 15, 2) : neighbours;
        Check(WorldMask(original, s.Turns) == wanted,
            "measured open edge for " + piece + ": actual=" + WorldMask(original, s.Turns) + "; wanted=" + wanted);
    }
    static void Main()
    {
        // Native +Z is identity; a +X forward rotates local +X to -Z.
        for (int mask = 0; mask < 16; mask++) for (int turn = 0; turn < 4; turn++)
            Check(WorldMask(mask, turn) == Turn(mask, turn), "native Quaternion and topology disagree");
        for (int turn = 0; turn < 4; turn++)
        {
            Expect(Turn(4, turn), 0, true, "HCap", 4);
            Expect(Turn(4, turn), 0, false, "HCapPole", 4);
            Expect(Turn(5, turn), 0, false, "HExt", 5);
            Expect(Turn(12, turn), Turn(4, turn), false, "QCap", 12);
            Expect(Turn(6, turn), 0, false, "HCorner", 6);
            Expect(Turn(11, turn), 0, false, "HT", 11);
            Expect(Turn(11, turn), Turn(8, turn), false, "QT", 11);
            Expect(Turn(11, turn), Turn(9, turn), false, "QExt", 4);
        }
        // A one-tile awning against each wall must expose its cap away from it.
        for (int turn = 0; turn < 4; turn++)
        {
            var c = new AwningCell { X = 10, Z = 20, Style = 7, Height = 0 };
            var cells = new Dictionary<string, AwningCell>(); cells.Add(c.Key, c);
            int wall = Turn(4, turn);
            var s = AwningGrid.Shape(cells, c, wall);
            Check(s.Piece == "HCap" && WorldMask(4, s.Turns) == wall, "one tile wall cap orientation");
        }
        for(int turn=0;turn<4;turn++){
            var qt=AwningGrid.Shape(15,Turn(6,turn),false);
            Check(qt.Piece=="QT"&&WorldMask(6,qt.Turns)==Turn(6,turn),"four-way broad/narrow junction uses measured broad quarters");
            var cross=AwningGrid.Shape(15,Turn(14,turn),false);
            Check(cross.Piece=="QCross"&&WorldMask(14,cross.Turns)==Turn(14,turn),"three broad quarters rotate the original cross valley");
        }
        var measured = new Dictionary<string, int> {
            { "HCap", 4 }, { "HCapPole", 4 }, { "HExt", 5 }, { "QCap", 12 },
            { "HCorner", 6 }, { "HT", 11 }, { "QT", 11 }, { "QExt", 4 }
        };
        // Exhaust the mask/diagonal inputs and rotate them through all four
        // lot-local sides. Shape selection and measured open edges covary.
        for (int mask = 0; mask < 16; mask++) for (int diagonal = 0; diagonal < 16; diagonal++)
        for (int wall = 0; wall < 2; wall++) for (int turn = 0; turn < 4; turn++)
        {
            var first = AwningGrid.Shape(mask, diagonal, wall != 0);
            int rotated = Turn(mask, turn);
            var current = AwningGrid.Shape(rotated, Turn(diagonal, turn), wall != 0);
            Check(first.Piece == current.Piece, "rotated mask selects same piece");
            int original;
            if (rotated != 15 && measured.TryGetValue(current.Piece, out original))
            {
                int wanted = current.Piece == "QExt" ? Turn((~rotated) & 15, 2) : rotated;
                Check(WorldMask(original, current.Turns) == wanted, "all rotated masks use measured native open edge");
            }
        }
        Console.WriteLine("PASS " + Checks + " awning orientation assertions; real native Quaternion, production topology; no native game render executed");
    }
}
