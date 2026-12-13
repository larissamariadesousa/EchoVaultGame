// ECHO VAULT - game rules.
// Pure C#: no Unity code in this file, so the rules can be tested on their own.
// VaultGame.cs reads this state and draws it on screen.
using System;
using System.Collections.Generic;

namespace EchoVault
{
    /// <summary>A grid position. x grows to the right, y grows DOWN (row 0 is the top row of the layout).</summary>
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x;
        public int y;

        public Cell(int x, int y) { this.x = x; this.y = y; }

        public static readonly Cell Up = new Cell(0, -1);
        public static readonly Cell Down = new Cell(0, 1);
        public static readonly Cell Left = new Cell(-1, 0);
        public static readonly Cell Right = new Cell(1, 0);

        public static Cell operator +(Cell a, Cell b) { return new Cell(a.x + b.x, a.y + b.y); }
        public static bool operator ==(Cell a, Cell b) { return a.x == b.x && a.y == b.y; }
        public static bool operator !=(Cell a, Cell b) { return !(a == b); }
        public bool Equals(Cell other) { return this == other; }
        public override bool Equals(object obj) { return obj is Cell && this == (Cell)obj; }
        public override int GetHashCode() { return (x * 397) ^ y; }
        public override string ToString() { return "(" + x + "," + y + ")"; }
    }

    /// <summary>A laser emitter sits in a wall and fires in one direction.</summary>
    public struct Emitter
    {
        public Cell cell;
        public Cell dir;
    }

    public enum TurnResult
    {
        Nothing,        // input ignored (game already over)
        Moved,          // Pip moved one tile
        Blocked,        // wall, closed door or a crate that can't move
        EchoDeployed,
        EchoRecalled,
        NoPower,        // not enough battery to deploy the Echo
        Won,            // reached the exit hatch
        Shorted,        // walked into a laser beam
        PowerDepleted   // battery reached 0 away from the exit
    }

    /// <summary>What happened during one turn, so the view can animate it.</summary>
    public class TurnReport
    {
        public TurnResult result = TurnResult.Nothing;
        public bool playerMoved;
        public bool pushedCrate;
        public Cell crateFrom;
        public Cell crateTo;
        public bool gotBattery;
        public bool gotChip;

        public bool IsGameOver
        {
            get { return result == TurnResult.Won || result == TurnResult.Shorted || result == TurnResult.PowerDepleted; }
        }
    }

    public class VaultRules
    {
        // Tunable costs (VaultGame copies its Inspector values here).
        public int EchoCost = 2;
        public int StaticCost = 3;
        public int CellValue = 12;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public Cell Start { get; private set; }
        public Cell Exit { get; private set; }

        public readonly HashSet<Cell> Crates = new HashSet<Cell>();
        public readonly HashSet<Cell> Plates = new HashSet<Cell>();
        public readonly HashSet<Cell> Doors = new HashSet<Cell>();
        public readonly HashSet<Cell> Statics = new HashSet<Cell>();
        public readonly HashSet<Cell> Batteries = new HashSet<Cell>();
        public readonly HashSet<Cell> Chips = new HashSet<Cell>();
        public readonly List<Emitter> Emitters = new List<Emitter>();
        /// <summary>Which pair each plate and door belongs to: 0 = P/D (blue), 1 = p/d (pink).</summary>
        public readonly Dictionary<Cell, int> Channel = new Dictionary<Cell, int>();

        public Cell Player { get; private set; }
        public bool HasEcho { get; private set; }
        public Cell EchoCell { get; private set; }
        public int Battery { get; private set; }
        public int MaxBattery { get; private set; }
        public int Moves { get; private set; }
        public int ChipsCollected { get; private set; }
        public int ChipTotal { get; private set; }
        public bool IsOver { get; private set; }

        readonly bool[,] walls;

        /// <summary>
        /// Builds a vault from text rows. Legend:
        /// # wall   . floor   S start   X exit   C crate
        /// P plate + D door (blue pair)   p plate + d door (pink pair)
        /// B battery cell   K data chip   ~ static floor
        /// L or > laser firing right, &lt; left, ^ up, v down (emitters are walls)
        /// </summary>
        public VaultRules(string[] rows, int startBattery)
        {
            Height = rows.Length;
            Width = 0;
            foreach (string row in rows) Width = Math.Max(Width, row.Length);
            walls = new bool[Width, Height];
            bool hasStart = false, hasExit = false;

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    char ch = x < rows[y].Length ? rows[y][x] : '#';
                    Cell c = new Cell(x, y);
                    switch (ch)
                    {
                        case '#': walls[x, y] = true; break;
                        case 'L':
                        case '>': walls[x, y] = true; Emitters.Add(new Emitter { cell = c, dir = Cell.Right }); break;
                        case '<': walls[x, y] = true; Emitters.Add(new Emitter { cell = c, dir = Cell.Left }); break;
                        case '^': walls[x, y] = true; Emitters.Add(new Emitter { cell = c, dir = Cell.Up }); break;
                        case 'v': walls[x, y] = true; Emitters.Add(new Emitter { cell = c, dir = Cell.Down }); break;
                        case 'S': Start = c; hasStart = true; break;
                        case 'X': Exit = c; hasExit = true; break;
                        case 'C': Crates.Add(c); break;
                        case 'P': Plates.Add(c); Channel[c] = 0; break;
                        case 'D': Doors.Add(c); Channel[c] = 0; break;
                        case 'p': Plates.Add(c); Channel[c] = 1; break;
                        case 'd': Doors.Add(c); Channel[c] = 1; break;
                        case 'B': Batteries.Add(c); break;
                        case 'K': Chips.Add(c); break;
                        case '~': Statics.Add(c); break;
                        case '.':
                        case ' ': break;
                        default: throw new ArgumentException("Unknown tile '" + ch + "' at " + c);
                    }
                }
            }
            if (!hasStart) throw new ArgumentException("The layout needs one 'S' (start).");
            if (!hasExit) throw new ArgumentException("The layout needs one 'X' (exit).");

            Player = Start;
            Battery = MaxBattery = startBattery;
            ChipTotal = Chips.Count;
        }

        // ------------------------------------------------------------ queries

        public bool IsWall(Cell c)
        {
            if (c.x < 0 || c.y < 0 || c.x >= Width || c.y >= Height) return true;
            return walls[c.x, c.y];
        }

        public bool IsEchoAt(Cell c) { return HasEcho && EchoCell == c; }

        /// <summary>Something (Pip, a crate or the Echo) is standing on this plate.</summary>
        public bool IsPlatePressed(Cell plate)
        {
            return Crates.Contains(plate) || Player == plate || IsEchoAt(plate);
        }

        /// <summary>True if any plate of this pair (0 = blue P/D, 1 = pink p/d) is pressed.</summary>
        public bool AnyPlatePressed(int channel)
        {
            foreach (Cell p in Plates)
                if (Channel[p] == channel && IsPlatePressed(p)) return true;
            return false;
        }

        public bool AnyPlatePressed()
        {
            return AnyPlatePressed(0) || AnyPlatePressed(1);
        }

        /// <summary>A door is open while a plate of its own pair is pressed, or while something stands in the doorway.</summary>
        public bool IsDoorOpen(Cell door)
        {
            return AnyPlatePressed(Channel[door]) || Player == door || IsEchoAt(door);
        }

        /// <summary>Tiles the beam reaches right now (stops at walls, crates, the Echo and closed doors).</summary>
        public List<Cell> BeamPath(Emitter e)
        {
            var path = new List<Cell>();
            Cell c = e.cell + e.dir;
            while (!IsWall(c) && !Crates.Contains(c) && !IsEchoAt(c) && !(Doors.Contains(c) && !IsDoorOpen(c)))
            {
                path.Add(c);
                c = c + e.dir;
            }
            return path;
        }

        /// <summary>The full laser lane, ignoring crates and doors (used to paint the warning floor).</summary>
        public List<Cell> LanePath(Emitter e)
        {
            var path = new List<Cell>();
            for (Cell c = e.cell + e.dir; !IsWall(c); c = c + e.dir) path.Add(c);
            return path;
        }

        public bool IsInBeam(Cell c)
        {
            foreach (Emitter e in Emitters)
                if (BeamPath(e).Contains(c)) return true;
            return false;
        }

        public int BeamLength()
        {
            int n = 0;
            foreach (Emitter e in Emitters) n += BeamPath(e).Count;
            return n;
        }

        bool CanCrateEnter(Cell c)
        {
            return !IsWall(c) && !Crates.Contains(c) && !IsEchoAt(c) && !Doors.Contains(c)
                && c != Exit && !Batteries.Contains(c) && !Chips.Contains(c);
        }

        // ------------------------------------------------------------ actions

        /// <summary>Try to move Pip one tile. Walking into a crate pushes it.</summary>
        public TurnReport TryMove(Cell dir)
        {
            var report = new TurnReport();
            if (IsOver) return report;

            Cell next = Player + dir;
            if (IsWall(next) || (Doors.Contains(next) && !IsDoorOpen(next)))
            {
                report.result = TurnResult.Blocked;
                return report;
            }

            if (Crates.Contains(next))
            {
                Cell crateTo = next + dir;
                if (!CanCrateEnter(crateTo))
                {
                    report.result = TurnResult.Blocked;
                    return report;
                }
                Crates.Remove(next);
                Crates.Add(crateTo);
                report.pushedCrate = true;
                report.crateFrom = next;
                report.crateTo = crateTo;
            }

            Player = next;
            Moves++;
            report.playerMoved = true;
            Battery = Math.Max(0, Battery - (Statics.Contains(next) ? StaticCost : 1));

            if (Batteries.Remove(next)) { Battery += CellValue; report.gotBattery = true; }
            if (Chips.Remove(next)) { ChipsCollected++; report.gotChip = true; }

            report.result = Resolve(TurnResult.Moved);
            return report;
        }

        /// <summary>Space: deploy the Echo on Pip's tile, or recall it if it is already out.</summary>
        public TurnReport ToggleEcho()
        {
            var report = new TurnReport();
            if (IsOver) return report;

            if (!HasEcho)
            {
                if (Battery <= EchoCost)
                {
                    report.result = TurnResult.NoPower;
                    return report;
                }
                HasEcho = true;
                EchoCell = Player;
                Battery -= EchoCost;
                report.result = Resolve(TurnResult.EchoDeployed);
            }
            else
            {
                HasEcho = false;    // recalling can re-open a beam on top of Pip!
                report.result = Resolve(TurnResult.EchoRecalled);
            }
            return report;
        }

        /// <summary>Checks lose/win after every action. Order matters: a laser beats the exit.</summary>
        TurnResult Resolve(TurnResult ok)
        {
            if (IsInBeam(Player)) { IsOver = true; return TurnResult.Shorted; }
            if (Player == Exit) { IsOver = true; return TurnResult.Won; }
            if (Battery <= 0) { IsOver = true; return TurnResult.PowerDepleted; }
            return ok;
        }
    }
}
