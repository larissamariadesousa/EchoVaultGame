// ECHO VAULT - builds the vault from text, reads input and draws the game state.
// The rules live in VaultRules.cs; the HUD and menus live in VaultHUD.cs.
// Put this on an empty GameObject called "Vault" in the Game scene.
// The vault to build comes from VaultLibrary.cs (chosen in the menu, or Test Vault in the Inspector).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoVault
{
    public class VaultGame : MonoBehaviour
    {
        [Header("Vault")]
        [Tooltip("Vault loaded when you press Play directly in the Game scene (1-6). From the menu, the chosen vault is used.")]
        [SerializeField] int testVault = 1;
        [SerializeField] int echoCost = 2;
        [SerializeField] int staticCost = 3;
        [SerializeField] int batteryCellValue = 12;

        [Header("Scene setup")]
        [Tooltip("Drag the Canvas that has VaultHUD on it. The game also runs without it, for testing.")]
        [SerializeField] VaultHUD hud;
        [Tooltip("Where the middle of the vault sits in world units (leaves room for the HUD).")]
        [SerializeField] Vector2 levelCenter = new Vector2(-1.5f, -0.6f);
        [Tooltip("Folder inside Assets/Resources that holds the sprites")]
        [SerializeField] string spriteFolder = "Sprites";
        [SerializeField] string menuScene = "MainMenu";
        [SerializeField] float endScreenDelay = 0.45f;

        const string DefaultHintLaser = "The beam stops at the first thing in its way. Every tile behind it is safe.";
        const string DefaultHintDoorOpen = "Something is holding a plate, so its door stays open.";
        const string DefaultHintDoorClosed = "A door closes as soon as its plate is empty. What could stand there for you?";

        VaultData vault;
        int vaultIndex;
        VaultRules rules;
        Transform levelRoot;
        SpriteRenderer pipRenderer;
        GridMover pipMover;
        GameObject echoView;
        readonly Dictionary<Cell, GridMover> crateViews = new Dictionary<Cell, GridMover>();
        readonly Dictionary<Cell, SpriteRenderer> doorViews = new Dictionary<Cell, SpriteRenderer>();
        readonly Dictionary<Cell, SpriteRenderer> plateViews = new Dictionary<Cell, SpriteRenderer>();
        readonly Dictionary<Cell, GameObject> pickupViews = new Dictionary<Cell, GameObject>();
        readonly List<SpriteRenderer> beamPool = new List<SpriteRenderer>();
        readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        Material spriteMaterial;   // unlit sprite material (Resources/EchoVaultSprite), so sprites never need 2D lights

        Cell facing = Cell.Down;
        bool stepFrame;
        bool paused;
        readonly bool[] doorWasOpen = new bool[2];
        bool doorEverOpened;
        bool crateEverPushed;
        int fullBeamLength;
        int lastBeamLength;
        TurnResult endResult;

        // ------------------------------------------------------------ setup

        void Start()
        {
            spriteMaterial = Resources.Load<Material>("EchoVaultSprite");
            if (!VaultProgress.ChosenFromMenu && testVault >= 1)
                VaultProgress.CurrentIndex = testVault - 1;
            vaultIndex = Mathf.Clamp(VaultProgress.CurrentIndex, 0, VaultLibrary.Count - 1);
            vault = VaultLibrary.Vaults[vaultIndex];

            rules = new VaultRules(vault.Layout, vault.StartBattery)
            {
                EchoCost = echoCost,
                StaticCost = staticCost,
                CellValue = batteryCellValue
            };

            BuildLevel();
            fullBeamLength = lastBeamLength = RefreshBeam();
            doorWasOpen[0] = rules.AnyPlatePressed(0);
            doorWasOpen[1] = rules.AnyPlatePressed(1);

            if (hud != null)
            {
                hud.SetVault(vault.Number, vault.Name);
                hud.SetHint(vault.HintStart);
                hud.Toast("VAULT " + vault.Number.ToString("00") + ": " + vault.Name, VaultHUD.Amber);
            }
            RefreshAll();
        }

        void BuildLevel()
        {
            levelRoot = new GameObject("Level").transform;
            levelRoot.SetParent(transform, false);

            // Tiles on the laser lane get the warning-stripe floor.
            var lane = new HashSet<Cell>();
            foreach (Emitter e in rules.Emitters) lane.UnionWith(rules.LanePath(e));

            for (int y = 0; y < rules.Height; y++)
            {
                for (int x = 0; x < rules.Width; x++)
                {
                    Cell c = new Cell(x, y);
                    if (rules.IsWall(c))
                    {
                        BuildWall(c);
                        continue;
                    }

                    if (rules.Statics.Contains(c))
                        Animate(Spawn("static_floor_0", c, 0, "Static floor"), 3f, "static_floor_0", "static_floor_1");
                    else if (lane.Contains(c))
                        Spawn("floor_hazard", c, 0, "Floor (laser lane)");
                    else
                        Spawn((x * 7 + y * 3) % 5 == 0 ? "floor_b" : "floor_a", c, 0, "Floor");

                    if (rules.Plates.Contains(c)) plateViews[c] = Spawn(PlateSprite(c, false), c, 1, "Pressure plate");
                    if (rules.Doors.Contains(c)) doorViews[c] = Spawn(DoorSprite(c, false), c, 1, "Door");
                    if (c == rules.Exit) Animate(Spawn("exit_0", c, 1, "Exit hatch"), 2f, "exit_0", "exit_1");
                }
            }

            foreach (Cell c in rules.Batteries) pickupViews[c] = Spawn("battery", c, 2, "Battery cell").gameObject;
            foreach (Cell c in rules.Chips) pickupViews[c] = Spawn("data_chip", c, 2, "Data chip").gameObject;
            foreach (Cell c in rules.Crates) crateViews[c] = AddMover(Spawn("crate", c, 4, "Crate"));

            SpriteRenderer echo = Spawn("echo_0", rules.Start, 5, "Echo");
            Animate(echo, 4f, "echo_0", "echo_1");
            echoView = echo.gameObject;
            echoView.SetActive(false);

            pipRenderer = Spawn("down_0", rules.Start, 6, "Pip");
            pipMover = AddMover(pipRenderer);
        }

        void BuildWall(Cell c)
        {
            foreach (Emitter e in rules.Emitters)
            {
                if (e.cell != c) continue;
                SpriteRenderer em = Spawn("laser_emitter", c, 0, "Laser emitter");
                if (e.dir == Cell.Left) em.flipX = true;
                if (e.dir == Cell.Up) em.transform.rotation = Quaternion.Euler(0, 0, 90);
                if (e.dir == Cell.Down) em.transform.rotation = Quaternion.Euler(0, 0, -90);
                return;
            }
            // A wall with floor below it shows its front face; otherwise its top.
            bool floorBelow = !rules.IsWall(c + Cell.Down);
            Spawn(floorBelow ? "wall_face" : "wall_top", c, 0, "Wall");
        }

        // ------------------------------------------------------------ input

        void Update()
        {
            if (rules == null) return;

            if (VaultInput.Restart()) { Restart(); return; }
            if (VaultInput.Pause()) { TogglePause(); return; }
            if (paused) return;

            if (rules.IsOver)
            {
                if (endResult == TurnResult.Won && VaultInput.Confirm()) NextVault();
                return;
            }

            Cell dir;
            if (VaultInput.Move(out dir)) HandleTurn(rules.TryMove(dir), dir);
            else if (VaultInput.Echo()) HandleTurn(rules.ToggleEcho(), facing);
        }

        // ------------------------------------------------------------ turn

        void HandleTurn(TurnReport report, Cell dir)
        {
            if (report.result == TurnResult.Nothing || report.result == TurnResult.Blocked) return;

            string toast = null;
            Color toastColor = VaultHUD.Mint;

            if (report.result == TurnResult.NoPower)
            {
                if (hud != null) hud.Toast("NOT ENOUGH POWER FOR AN ECHO", VaultHUD.Red);
                return;
            }

            if (report.playerMoved)
            {
                facing = dir;
                stepFrame = !stepFrame;
                pipMover.target = CellToWorld(rules.Player);
            }

            if (report.pushedCrate)
            {
                crateEverPushed = true;
                GridMover crate = crateViews[report.crateFrom];
                crateViews.Remove(report.crateFrom);
                crateViews[report.crateTo] = crate;
                crate.target = CellToWorld(report.crateTo);
            }

            if (report.result == TurnResult.EchoDeployed)
            {
                echoView.transform.position = CellToWorld(rules.EchoCell);
                echoView.SetActive(true);
                toast = "ECHO DEPLOYED  -" + echoCost; toastColor = VaultHUD.Amber;
            }
            if (report.result == TurnResult.EchoRecalled)
            {
                echoView.SetActive(false);
                toast = "ECHO RECALLED";
            }

            if (report.gotBattery || report.gotChip)
            {
                GameObject pickup;
                if (pickupViews.TryGetValue(rules.Player, out pickup)) pickup.SetActive(false);
                if (report.gotBattery) { toast = "+" + batteryCellValue + " BATTERY"; toastColor = VaultHUD.Mint; }
                if (report.gotChip) { toast = "DATA CHIP COLLECTED!"; toastColor = VaultHUD.Blue; }
            }

            for (int ch = 0; ch < 2; ch++)
            {
                string door = ch == 0 ? "BLUE DOOR" : "PINK DOOR";
                bool open = rules.AnyPlatePressed(ch);
                if (open && !doorWasOpen[ch]) { toast = door + " OPEN"; toastColor = VaultHUD.Amber; doorEverOpened = true; }
                if (!open && doorWasOpen[ch]) { toast = door + " CLOSED"; toastColor = VaultHUD.Red; }
                doorWasOpen[ch] = open;
            }

            int beam = RefreshBeam();
            if (beam < lastBeamLength && !report.IsGameOver) { toast = "LASER BLOCKED!"; toastColor = VaultHUD.Mint; }
            lastBeamLength = beam;

            if (report.IsGameOver) endResult = report.result;
            RefreshAll();
            if (hud != null && toast != null) hud.Toast(toast, toastColor);

            if (report.IsGameOver) Invoke("ShowEndScreen", endScreenDelay);
        }

        void ShowEndScreen()
        {
            if (hud == null) { Debug.Log("Vault over: " + endResult); return; }

            if (endResult == TurnResult.Won)
            {
                bool atPar = rules.Moves <= vault.Par;
                bool gotChip = rules.ChipTotal > 0 && rules.ChipsCollected >= rules.ChipTotal;
                VaultProgress.RecordWin(vaultIndex, atPar, gotChip);
                bool[] stars = { true, VaultProgress.HasParStar(vaultIndex), VaultProgress.HasChipStar(vaultIndex) };
                hud.ShowWin(rules.Moves, vault.Par, rules.Battery, rules.MaxBattery, rules.ChipsCollected, rules.ChipTotal,
                    stars, vaultIndex == VaultLibrary.Count - 1);
            }
            else if (endResult == TurnResult.Shorted)
                hud.ShowGameOver("SYSTEM SHORTED", "Pip walked into the laser beam.",
                    "Crates and Echoes block lasers. Put something in the beam's path before you cross.");
            else
                hud.ShowGameOver("POWER DEPLETED", "Pip's battery ran out before the exit.",
                    "Plan the route first: static floor costs " + staticCost + " per step and a battery cell gives +" + batteryCellValue + ".");
        }

        // ------------------------------------------------------------ drawing

        void RefreshAll()
        {
            if (endResult == TurnResult.Shorted)
            {
                pipRenderer.sprite = GetSprite("shorted");
            }
            else
            {
                string dirName = facing == Cell.Up ? "up" : facing == Cell.Left ? "left" : facing == Cell.Right ? "right" : "down";
                pipRenderer.sprite = GetSprite(dirName + (stepFrame ? "_1" : "_0"));
            }

            foreach (KeyValuePair<Cell, SpriteRenderer> p in plateViews)
                p.Value.sprite = GetSprite(PlateSprite(p.Key, rules.IsPlatePressed(p.Key)));
            foreach (KeyValuePair<Cell, SpriteRenderer> d in doorViews)
                d.Value.sprite = GetSprite(DoorSprite(d.Key, rules.IsDoorOpen(d.Key)));

            if (hud == null) return;
            hud.SetBattery(rules.Battery, rules.MaxBattery);
            hud.SetMoves(rules.Moves, vault.Par);
            hud.SetEcho(rules.HasEcho);

            // First objective depends on what this vault contains.
            string first = null; bool firstDone = false;
            if (rules.Doors.Count > 0) { first = "Open the doors"; firstDone = doorEverOpened; }
            else if (rules.Crates.Count > 0) { first = "Push the crate aside"; firstDone = crateEverPushed; }
            hud.SetObjectives(first, firstDone, rules.IsOver && endResult == TurnResult.Won,
                rules.ChipTotal > 0, rules.ChipTotal > 0 && rules.ChipsCollected >= rules.ChipTotal);

            if (rules.AnyPlatePressed()) hud.SetHint(vault.HintDoorOpen ?? DefaultHintDoorOpen);
            else if (doorEverOpened) hud.SetHint(vault.HintDoorClosed ?? DefaultHintDoorClosed);
            else if (lastBeamLength < fullBeamLength) hud.SetHint(vault.HintLaserBlocked ?? DefaultHintLaser);
            else hud.SetHint(vault.HintStart);
        }

        /// <summary>Draws the beam on every tile it reaches and returns how many tiles that is.</summary>
        int RefreshBeam()
        {
            int used = 0;
            foreach (Emitter e in rules.Emitters)
            {
                bool vertical = e.dir == Cell.Up || e.dir == Cell.Down;
                foreach (Cell c in rules.BeamPath(e))
                {
                    if (used == beamPool.Count)
                    {
                        SpriteRenderer b = Spawn("laser_beam_0", c, 3, "Laser beam");
                        Animate(b, 8f, "laser_beam_0", "laser_beam_1");
                        beamPool.Add(b);
                    }
                    SpriteRenderer beam = beamPool[used++];
                    beam.gameObject.SetActive(true);
                    beam.transform.position = CellToWorld(c);
                    beam.transform.rotation = Quaternion.Euler(0, 0, vertical ? 90 : 0);
                }
            }
            for (int i = used; i < beamPool.Count; i++) beamPool[i].gameObject.SetActive(false);
            return used;
        }

        // ------------------------------------------------------------ helpers

        // Blue pair (P/D) uses plate_* and door_*; pink pair (p/d) uses plate_b_* and door_b_*.
        string PlateSprite(Cell c, bool pressed)
        {
            string set = rules.Channel[c] == 0 ? "plate_" : "plate_b_";
            return set + (pressed ? "on" : "off");
        }

        string DoorSprite(Cell c, bool open)
        {
            string set = rules.Channel[c] == 0 ? "door_" : "door_b_";
            return set + (open ? "open" : "closed");
        }

        Vector3 CellToWorld(Cell c)
        {
            return new Vector3(
                levelCenter.x + c.x - (rules.Width - 1) / 2f,
                levelCenter.y + (rules.Height - 1) / 2f - c.y,
                0f);
        }

        Sprite GetSprite(string name)
        {
            Sprite s;
            if (spriteCache.TryGetValue(name, out s)) return s;
            s = Resources.Load<Sprite>(spriteFolder + "/" + name);
            if (s == null) Debug.LogWarning("Sprite not found: Assets/Resources/" + spriteFolder + "/" + name + ".png");
            spriteCache[name] = s;
            return s;
        }

        SpriteRenderer Spawn(string spriteName, Cell c, int order, string objectName)
        {
            var go = new GameObject(objectName + " " + c);
            go.transform.SetParent(levelRoot, false);
            go.transform.position = CellToWorld(c);
            var sr = go.AddComponent<SpriteRenderer>();
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sprite = GetSprite(spriteName);
            sr.sortingOrder = order;
            return sr;
        }

        GridMover AddMover(SpriteRenderer sr)
        {
            var mover = sr.gameObject.AddComponent<GridMover>();
            mover.SnapTo(sr.transform.position);
            return mover;
        }

        void Animate(SpriteRenderer sr, float fps, params string[] frameNames)
        {
            var book = sr.gameObject.AddComponent<SpriteFlipbook>();
            book.fps = fps;
            book.frames = new Sprite[frameNames.Length];
            for (int i = 0; i < frameNames.Length; i++) book.frames[i] = GetSprite(frameNames[i]);
        }

        // ------------------------------------------------------------ buttons (hook these up in OnClick)

        public void TogglePause()
        {
            if (rules == null || rules.IsOver) return;
            paused = !paused;
            if (hud != null) hud.ShowPause(paused);
        }

        public void Resume()
        {
            if (paused) TogglePause();
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMenu()
        {
            SceneManager.LoadScene(menuScene);
        }

        /// <summary>Loads the next vault, or goes back to the menu after the last one.</summary>
        public void NextVault()
        {
            if (vaultIndex + 1 < VaultLibrary.Count)
            {
                VaultProgress.CurrentIndex = vaultIndex + 1;
                VaultProgress.ChosenFromMenu = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                SceneManager.LoadScene(menuScene);
            }
        }
    }
}
