// ECHO VAULT - every vault in the game, in play order (3 vaults; Vault Select shows 04-06 as locked).
// To add a vault: copy one entry, change the layout and numbers. No scene needed.
// Every layout below was checked with a solver: it can be finished with its start battery,
// and Par is the fewest moves possible with that battery.
//
// Legend:  # wall   . floor   S start   X exit   C crate   ~ static floor (-3)
//          P plate + D door (blue pair)   p plate + d door (pink pair)
//          B battery cell (+12)   K data chip   L or > laser right, < left, ^ up, v down
namespace EchoVault
{
    public class VaultData
    {
        public int Number;
        public string Name;
        public string[] Layout;
        public int StartBattery;
        public int Par;
        public string HintStart;
        public string HintLaserBlocked;
        public string HintDoorOpen;
        public string HintDoorClosed;
    }

    public static class VaultLibrary
    {
        public static readonly VaultData[] Vaults =
        {
            new VaultData
            {
                Number = 1, Name = "FIRST STEPS", StartBattery = 45, Par = 23,
                Layout = new[]
                {
                    "################",
                    "#S..#.....#....#",
                    "#...#.###.#.##.#",
                    "#.......#...#..#",
                    "####.####C###.##",
                    "#K.#.#.......#.#",
                    "#..#.#.##.##.#.#",
                    "#....#.....#..X#",
                    "################",
                },
                HintStart = "Every step costs 1 battery. Something is blocking the corridor: walk into it to push it.",
            },
            new VaultData
            {
                Number = 2, Name = "ECHO CHAMBER", StartBattery = 34, Par = 23,
                Layout = new[]
                {
                    "################",
                    "#S....#....#...#",
                    "#.....#....#...#",
                    "#.....D....d..X#",
                    "#.....#....#...#",
                    "#.P...#..p.#...#",
                    "#.....#....#...#",
                    "#K....#....#...#",
                    "################",
                },
                HintStart = "A door only opens while its plate is pressed. Press SPACE to leave your Echo on a plate.",
                HintDoorOpen = "The Echo is holding the plate. When you need it somewhere else, press SPACE to recall it.",
                HintDoorClosed = "You only have one Echo. Recall it and drop it on the next plate.",
            },
            new VaultData
            {
                Number = 3, Name = "CROSSFIRE", StartBattery = 38, Par = 28,
                Layout = new[]
                {
                    "################",
                    "#S..#.....#..X.#",
                    "#...#..C..#....#",
                    "#.........#D####",
                    "L..............#",
                    "#####.....###..#",
                    "#..K~..P..#B...#",
                    "#...#.........##",
                    "################",
                },
                HintStart = "The laser cuts the vault in half and the exit is on the far side. What could stand in the beam's way?",
                HintLaserBlocked = "The beam now stops at the crate, so every tile behind it is safe. Does the crate really belong on the plate?",
            },
        };

        public static int Count { get { return Vaults.Length; } }
    }
}
