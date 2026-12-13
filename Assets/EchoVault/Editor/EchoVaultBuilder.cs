// ECHO VAULT - one-click project setup.
//   Menu bar: Echo Vault > Build Everything (Menu + Game)
// Creates and saves two scenes in Assets/EchoVault/Scenes:
//   MainMenu.unity  - Main Menu, How to Play and Vault Select (Figma layout)
//   Game.unity      - camera, the vault, HUD, side panel, toast, Pause / Win / Game Over panels
// It also makes the TextMeshPro fonts, an unlit sprite material and the build scene list.
// Running it again rebuilds both scenes from scratch.
// UI positions are the Figma values: x, y from the top-left of a 1280 x 720 frame.
#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace EchoVault.EditorTools
{
    public static class EchoVaultBuilder
    {
        const string Root = "Assets/EchoVault";
        const string MenuScenePath = Root + "/Scenes/MainMenu.unity";
        const string GameScenePath = Root + "/Scenes/Game.unity";

        static Color BgDark, BarFill, PanelFill, Line, Steel, Ink, Muted, Body, Mint, MintDark, Amber, Red, RedDark, Dark, KeyFill, KeyLine;
        static TMP_FontAsset fontTitle, fontLabel, fontBody;
        static Sprite white;

        // ================================================================== entry point

        [MenuItem("Echo Vault/Build Everything (Menu + Game)")]
        public static void BuildEverything()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Echo Vault",
                    "TextMeshPro is not set up in this project yet.\n\n" +
                    "Go to Window > TextMeshPro > Import TMP Essential Resources, click Import, then run Echo Vault > Build Everything again.", "OK");
                return;
            }

            SetupPalette();
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();

            fontTitle = GetFont("PressStart2P-Regular");
            fontLabel = GetFont("Silkscreen-Bold");
            fontBody = GetFont("SpaceGrotesk-Medium");
            EnsureSpriteMaterial();
            white = Resources.Load<Sprite>("Sprites/ui_white");
            if (white == null || Resources.Load<Sprite>("Sprites/down_0") == null)
            {
                EditorUtility.DisplayDialog("Echo Vault", "Sprites not found. The folder must be Assets/EchoVault/Resources/Sprites.", "OK");
                return;
            }

            BuildGameScene();
            BuildMenuScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
            EditorSceneManager.OpenScene(MenuScenePath);

            Debug.Log("Echo Vault: MainMenu and Game scenes built. Fonts: " + Name(fontTitle) + ", " + Name(fontLabel) + ", " + Name(fontBody));
            EditorUtility.DisplayDialog("Echo Vault", "Done! The MainMenu scene is open.\n\nSet the Game tab to 16:9 and press Play.", "OK");
        }

        // ================================================================== GAME scene

        static void BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera();
            EnsureEventSystem();

            var vaultGo = new GameObject("Vault");
            VaultGame game = vaultGo.AddComponent<VaultGame>();

            Transform canvas = MakeCanvas("HUD Canvas");
            VaultHUD hud = canvas.gameObject.AddComponent<VaultHUD>();
            var h = new SerializedObject(hud);

            // ---- top bar
            RectTransform bar = Box(canvas, "Top Bar", 0, 0, 1280, 84, BarFill, Line);
            Txt(bar, "Vault Number", "VAULT 01", fontLabel, 12, Muted, 32, 16, 220, 18);
            Txt(bar, "Vault Name", "FIRST STEPS", fontTitle, 18, Ink, 32, 40, 260, 30);
            Pic(bar, "Battery Icon", "battery", 300, 18, 48, 48);
            Txt(bar, "Battery Label", "BATTERY", fontLabel, 12, Muted, 356, 12, 120, 18);
            RectTransform back = Box(bar, "Battery Back", 356, 34, 306, 26, Dark, Steel);
            RectTransform fillRt = Stretch(NewRect("Battery Fill", back), 4);
            Image fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = white; fill.color = Mint;
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left; fill.fillAmount = 1f;
            Set(h, "batteryFill", fill);
            Set(h, "batteryText", Txt(bar, "Battery Text", "45 / 45", fontLabel, 18, Mint, 676, 34, 110, 26));
            Set(h, "movesText", Txt(bar, "Moves Text", "MOVES 0  (PAR 23)", fontLabel, 15, Ink, 800, 36, 210, 24));
            Set(h, "echoText", Txt(bar, "Echo Text", "ECHO: READY", fontLabel, 15, Mint, 1010, 36, 170, 24));
            Set(h, "vaultNumberText", bar.Find("Vault Number").GetComponent<TextMeshProUGUI>());
            Set(h, "vaultNameText", bar.Find("Vault Name").GetComponent<TextMeshProUGUI>());
            Click(Btn(bar, "Pause Button", "II", 1204, 16, 52, 52, 1, true), game.TogglePause);

            // ---- side panel
            RectTransform side = Box(canvas, "Side Panel", 1072, 108, 176, 576, PanelFill, Line);
            Txt(side, "Objectives Title", "OBJECTIVES", fontLabel, 14, Amber, 16, 16, 150, 20);
            Set(h, "objectivesText", Txt(side, "Objectives Text", "", fontBody, 13, Ink, 16, 44, 148, 150));
            Txt(side, "Hint Title", "HINT", fontLabel, 14, Mint, 16, 206, 150, 20);
            Set(h, "hintText", Txt(side, "Hint Text", "", fontBody, 13, Body, 16, 232, 148, 200));
            Txt(side, "Controls", "WASD / ARROWS\nmove  -1\n\nSPACE\necho  -2\n\nR  restart\nESC  pause", fontLabel, 12, Muted, 16, 430, 150, 140);

            // ---- toast
            RectTransform toast = Box(canvas, "Toast", 380, 120, 520, 44, Amber, Amber);
            var cg = toast.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.interactable = false;
            Set(h, "toastGroup", cg);
            Set(h, "toastBackground", toast.GetComponent<Image>());
            Set(h, "toastText", Txt(toast, "Toast Text", "", fontLabel, 16, Dark, 0, 0, 520, 44, TextAlignmentOptions.Center));

            // ---- pause panel
            RectTransform pause = Scrim(canvas, "Pause Panel");
            RectTransform pw = Box(pause, "Window", 420, 150, 440, 400, PanelFill, Steel);
            Txt(pw, "Title", "PAUSED", fontTitle, 28, Ink, 0, 40, 440, 40, TextAlignmentOptions.Center);
            Click(Btn(pw, "Resume", "RESUME", 60, 130, 320, 56, 0, false), game.Resume);
            Click(Btn(pw, "Restart", "RESTART VAULT", 60, 204, 320, 56, 1, false), game.Restart);
            Click(Btn(pw, "Menu", "QUIT TO MENU", 60, 278, 320, 56, 1, false), game.GoToMenu);
            Set(h, "pausePanel", pause.gameObject);

            // ---- win panel
            RectTransform win = Scrim(canvas, "Win Panel");
            RectTransform ww = Box(win, "Window", 280, 110, 720, 500, PanelFill, Mint);
            Set(h, "winTitle", Txt(ww, "Title", "VAULT CLEARED", fontTitle, 30, Mint, 0, 40, 720, 40, TextAlignmentOptions.Center));
            Pic(ww, "Pip", "up_0", 64, 120, 112, 112);
            Set(h, "winStatsText", Txt(ww, "Stats", "", fontLabel, 18, Ink, 210, 128, 460, 110));
            SerializedProperty stars = h.FindProperty("winStars");
            stars.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                Image s = Pic(ww, "Star " + (i + 1), "star", 260 + i * 72, 262, 56, 56);
                s.color = Muted;
                stars.GetArrayElementAtIndex(i).objectReferenceValue = s;
            }
            Txt(ww, "Star Rules", "ESCAPE  -  PAR  -  DATA CHIP", fontLabel, 12, Muted, 0, 330, 720, 20, TextAlignmentOptions.Center);
            Button next = Btn(ww, "Next", "NEXT VAULT", 64, 400, 240, 56, 0, false);
            Click(next, game.NextVault);
            Set(h, "nextButtonLabel", next.GetComponentInChildren<TextMeshProUGUI>());
            Click(Btn(ww, "Replay", "REPLAY", 320, 400, 170, 56, 1, false), game.Restart);
            Click(Btn(ww, "Menu", "MENU", 506, 400, 150, 56, 1, false), game.GoToMenu);
            Set(h, "winPanel", win.gameObject);

            // ---- game over panel
            RectTransform over = Scrim(canvas, "Game Over Panel");
            RectTransform ow = Box(over, "Window", 320, 110, 640, 500, PanelFill, Red);
            Set(h, "gameOverTitle", Txt(ow, "Title", "SYSTEM SHORTED", fontTitle, 30, Red, 0, 40, 640, 40, TextAlignmentOptions.Center));
            Set(h, "gameOverReason", Txt(ow, "Reason", "", fontBody, 16, Ink, 0, 92, 640, 26, TextAlignmentOptions.Center));
            Pic(ow, "Pip shorted", "shorted", 272, 130, 96, 96);
            RectTransform tip = Box(ow, "Tip Box", 40, 250, 560, 96, Dark, Amber);
            Set(h, "gameOverTip", Txt(tip, "Tip", "", fontBody, 14, Ink, 16, 14, 528, 70));
            Click(Btn(ow, "Retry", "RETRY  [R]", 140, 400, 220, 56, 2, false), game.Restart);
            Click(Btn(ow, "Menu", "MENU", 380, 400, 140, 56, 1, false), game.GoToMenu);
            Set(h, "gameOverPanel", over.gameObject);

            h.ApplyModifiedPropertiesWithoutUndo();

            var g = new SerializedObject(game);
            g.FindProperty("hud").objectReferenceValue = hud;
            g.ApplyModifiedPropertiesWithoutUndo();

            pause.gameObject.SetActive(false);
            win.gameObject.SetActive(false);
            over.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        // ================================================================== MAIN MENU scene

        static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera();
            EnsureEventSystem();

            Transform root = MakeCanvas("Menu Canvas");
            MainMenu menu = root.gameObject.AddComponent<MainMenu>();

            BuildMainScreen(root, menu);
            GameObject howTo = BuildHowToPlay(root, menu);
            GameObject select = BuildVaultSelect(root, menu);

            var so = new SerializedObject(menu);
            so.FindProperty("howToPlayPanel").objectReferenceValue = howTo;
            so.FindProperty("vaultSelectPanel").objectReferenceValue = select;
            so.ApplyModifiedPropertiesWithoutUndo();
            howTo.SetActive(false);
            select.SetActive(false);

            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void BuildMainScreen(Transform root, MainMenu menu)
        {
            RectTransform screen = Stretch(NewRect("Main Screen", root), 0);
            Image bg = screen.gameObject.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("Sprites/menu_bg");
            bg.color = bg.sprite != null ? Color.white : BgDark;

            Txt(screen, "Logo ECHO shadow", "ECHO", fontTitle, 76, MintDark, 96, 111 + 8, 600, 90);
            Txt(screen, "Logo ECHO", "ECHO", fontTitle, 76, Mint, 96, 111, 600, 90);
            Txt(screen, "Logo VAULT shadow", "VAULT", fontTitle, 76, Steel, 96, 207 + 8, 600, 90);
            Txt(screen, "Logo VAULT", "VAULT", fontTitle, 76, Ink, 96, 207, 600, 90);
            Txt(screen, "Tagline", "Leave a ghost behind. Find the way out.", fontBody, 20, Muted, 98, 290, 520, 30);

            Click(Btn(screen, "Button PLAY", "PLAY", 96, 344, 300, 56, 0, false), menu.Play);
            Click(Btn(screen, "Button VAULT SELECT", "VAULT SELECT", 96, 418, 300, 56, 1, false), menu.ShowVaultSelect);
            Click(Btn(screen, "Button HOW TO PLAY", "HOW TO PLAY", 96, 498, 300, 56, 1, false), menu.ShowHowToPlay);
            Click(Btn(screen, "Button QUIT", "QUIT", 96, 578, 300, 56, 1, false), menu.Quit);

            Pic(screen, "Hero tile Pip", "floor_a", 650, 253, 224, 224);
            Pic(screen, "Hero tile Echo", "floor_a", 870, 253, 224, 224);
            Pic(screen, "Hero Pip", "down_0", 641, 246, 224, 224);
            Pic(screen, "Hero Echo", "echo_0", 863, 245, 224, 224);
            Txt(screen, "Caption Pip", "YOU - PIP", fontLabel, 16, Ink, 650, 208, 224, 24, TextAlignmentOptions.Center);
            Txt(screen, "Caption Echo", "YOUR ECHO", fontLabel, 16, Mint, 870, 208, 224, 24, TextAlignmentOptions.Center);
            Txt(screen, "Hero caption", "The Echo holds plates and blocks lasers, so Pip doesn't have to.", fontBody, 14, Muted, 641, 490, 460, 22);
            Txt(screen, "Press Enter", "PRESS ENTER TO START", fontLabel, 16, Mint, 96, 674, 360, 24);
        }

        static GameObject BuildHowToPlay(Transform root, MainMenu menu)
        {
            RectTransform panel = Stretch(NewRect("How To Play Panel", root), 0);
            panel.gameObject.AddComponent<Image>().color = BgDark;

            Txt(panel, "Title", "HOW TO PLAY", fontTitle, 28, Ink, 64, 48, 700, 40);
            Txt(panel, "Subtitle", "Escape each vault before Pip's battery runs out.", fontBody, 16, Muted, 64, 92, 700, 24);

            string[][] cards =
            {
                new[] { "MOVE", "Step one tile at a time. Each step costs 1 battery. Walk into a crate to push it.", "W", "A", "S", "D" },
                new[] { "DEPLOY / RECALL ECHO", "Drop a hologram on your tile (-2 battery). It holds plates and blocks lasers. Press again to recall it.", "SPACE" },
                new[] { "RESTART VAULT", "Stuck or running low? Reset the room instantly. There is no penalty for trying again.", "R" },
            };
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Box(panel, "Control " + cards[i][0], 64 + i * 392, 132, 368, 176, PanelFill, Line);
                float kx = 20;
                for (int k = 2; k < cards[i].Length; k++) kx += KeyCap(card, cards[i][k], kx, 20) + 6;
                Txt(card, "Name", cards[i][0], fontLabel, 18, i == 1 ? Mint : Ink, 20, 68, 330, 26);
                Txt(card, "Description", cards[i][1], fontBody, 14, Body, 20, 98, 328, 70);
            }

            Txt(panel, "Legend title", "WHAT'S IN THE VAULT", fontLabel, 18, Amber, 64, 336, 600, 26);
            string[][] legend =
            {
                new[] { "crate", "CRATE", "Push it. Holds plates and blocks lasers." },
                new[] { "plate_off", "PRESSURE PLATE", "Opens the door of the same colour while something stands on it." },
                new[] { "door_closed", "DOORS", "Blue and pink doors stay open only while their plate is pressed." },
                new[] { "laser_emitter", "LASER", "Touch the beam = system shorted. Instant fail." },
                new[] { "static_floor_0", "STATIC FLOOR", "Walkable, but drains 3 battery per step." },
                new[] { "battery", "BATTERY CELL", "+12 battery. One per vault." },
                new[] { "data_chip", "DATA CHIP", "Optional bonus, always placed somewhere risky." },
                new[] { "exit_1", "EXIT HATCH", "Reach it to clear the vault." },
            };
            for (int i = 0; i < legend.Length; i++)
            {
                float x = 64 + (i % 4) * 290, y = 372 + (i / 4) * 92;
                Pic(panel, "Icon " + legend[i][1], legend[i][0], x, y, 64, 64);
                Txt(panel, "Name " + legend[i][1], legend[i][1], fontLabel, 14, Ink, x + 76, y + 4, 200, 20);
                Txt(panel, "Text " + legend[i][1], legend[i][2], fontBody, 13, Muted, x + 76, y + 26, 196, 50);
            }

            RectTransform win = Box(panel, "Win condition", 64, 566, 568, 56, PanelFill, Mint);
            Txt(win, "Label", "WIN", fontLabel, 16, Mint, 18, 16, 60, 24);
            Txt(win, "Text", "Reach the exit hatch before your battery hits 0.", fontBody, 14, Ink, 70, 17, 480, 24);
            RectTransform lose = Box(panel, "Lose condition", 648, 566, 568, 56, PanelFill, Red);
            Txt(lose, "Label", "LOSE", fontLabel, 16, Red, 18, 16, 70, 24);
            Txt(lose, "Text", "Step into a laser beam, or run out of battery.", fontBody, 14, Ink, 82, 17, 470, 24);

            Click(Btn(panel, "Button BACK", "BACK", 64, 642, 160, 56, 1, false), menu.HideHowToPlay);
            Click(Btn(panel, "Button PLAY", "GOT IT, LET'S PLAY", 1216 - 370, 642, 370, 56, 0, false), menu.Play);
            return panel.gameObject;
        }

        static GameObject BuildVaultSelect(Transform root, MainMenu menu)
        {
            RectTransform panel = Stretch(NewRect("Vault Select Panel", root), 0);
            panel.gameObject.AddComponent<Image>().color = BgDark;
            var select = panel.gameObject.AddComponent<VaultSelectMenu>();

            Txt(panel, "Title", "SELECT VAULT", fontTitle, 28, Ink, 64, 48, 700, 40);
            Txt(panel, "Subtitle", "Sector A - Research Wing", fontBody, 16, Muted, 64, 92, 700, 24);
            Pic(panel, "Chip icon", "data_chip", 990, 40, 40, 40);
            TextMeshProUGUI total = Txt(panel, "Total stars", "STARS 0 / 9", fontLabel, 18, Ink, 1040, 50, 200, 26);

            var buttons = new Button[6];
            var labels = new TextMeshProUGUI[6];
            for (int i = 0; i < 6; i++)
            {
                float x = 64 + (i % 3) * 392, y = 124 + (i / 3) * 244;
                RectTransform card = Box(panel, "Vault " + (i + 1).ToString("00"), x, y, 368, 226, PanelFill, Line);
                Button b = card.gameObject.AddComponent<Button>();
                b.targetGraphic = card.GetComponent<Image>();
                string thumb = i < VaultLibrary.Count ? "vault_thumb_" + (i + 1) : "vault_thumb_locked";
                Image t = Pic(card, "Thumbnail", thumb, 16, 16, 336, 140);
                t.raycastTarget = false;
                labels[i] = Txt(card, "Label", "VAULT " + (i + 1).ToString("00"), fontLabel, 15, Ink, 16, 164, 336, 58);
                buttons[i] = b;
                UnityEventTools.AddIntPersistentListener(b.onClick, new UnityAction<int>(select.PlayVault), i + 1);
            }

            Click(Btn(panel, "Button BACK", "BACK", 64, 640, 160, 56, 1, false), menu.HideVaultSelect);
            Click(Btn(panel, "Button RESET", "RESET PROGRESS", 1216 - 300, 640, 300, 56, 1, false), select.ResetProgress);

            var so = new SerializedObject(select);
            SerializedProperty pb = so.FindProperty("vaultButtons");
            SerializedProperty pl = so.FindProperty("vaultLabels");
            pb.arraySize = 6; pl.arraySize = 6;
            for (int i = 0; i < 6; i++)
            {
                pb.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                pl.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
            }
            so.FindProperty("totalStarsText").objectReferenceValue = total;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel.gameObject;
        }

        // ================================================================== scene helpers

        static void MakeCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 0, -10);
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgDark;
            go.AddComponent<AudioListener>();
        }

        static Transform MakeCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static void EnsureSpriteMaterial()
        {
            string path = Root + "/Resources/EchoVaultSprite.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) { Debug.LogWarning("Echo Vault: no sprite shader found; sprites use the default material."); return; }
            AssetDatabase.CreateAsset(new Material(sh), path);
        }

        /// <summary>Finds a TMP font asset made from this .ttf, or creates one next to it.</summary>
        static TMP_FontAsset GetFont(string ttfName)
        {
            string assetPath = Root + "/Fonts/" + ttfName + " SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            Font source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/" + ttfName + ".ttf");
            if (source == null) { Debug.LogWarning("Echo Vault: font file missing: " + ttfName + ".ttf (using the default font)"); return null; }
            try
            {
                TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source);
                if (fa == null) return null;
                fa.name = ttfName + " SDF";
                AssetDatabase.CreateAsset(fa, assetPath);
                if (fa.material != null) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
                if (fa.atlasTextures != null)
                    foreach (Texture2D tex in fa.atlasTextures)
                        if (tex != null) { tex.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
                AssetDatabase.SaveAssets();
                return fa;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Echo Vault: could not create font " + ttfName + " (" + e.Message + "). Using the default font.");
                return null;
            }
        }

        // ================================================================== UI helpers

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static RectTransform Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        static RectTransform Scrim(Transform parent, string name)
        {
            RectTransform rt = Stretch(NewRect(name, parent), 0);
            rt.gameObject.AddComponent<Image>().color = new Color(BgDark.r, BgDark.g, BgDark.b, 0.85f);
            return rt;
        }

        static TextMeshProUGUI Txt(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
                                   float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            RectTransform rt = Place(NewRect(name, parent), x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        static Image Pic(Transform parent, string name, string sprite, float x, float y, float w, float h)
        {
            RectTransform rt = Place(NewRect(name, parent), x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Resources.Load<Sprite>("Sprites/" + sprite);
            if (img.sprite == null) Debug.LogWarning("Echo Vault: sprite not found in Resources/Sprites: " + sprite);
            return img;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color fill, Color border)
        {
            RectTransform rt = Place(NewRect(name, parent), x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = white;
            img.color = fill;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = border;
            o.effectDistance = new Vector2(2, -2);
            return rt;
        }

        static float KeyCap(Transform parent, string key, float x, float y)
        {
            float w = key.Length == 1 ? 38 : 84;
            RectTransform k = Box(parent, "Key " + key, x, y, w, 32, KeyFill, KeyLine);
            Txt(k, "Key", key, fontLabel, 14, Ink, 0, 0, w, 32, TextAlignmentOptions.Center);
            return w;
        }

        /// <summary>style: 0 = mint primary, 1 = dark outlined, 2 = red danger.</summary>
        static Button Btn(Transform parent, string name, string label, float x, float y, float w, float h, int style, bool centered)
        {
            RectTransform rt = Place(NewRect(name, parent), x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = white;
            img.color = style == 0 ? Mint : style == 2 ? Red : PanelFill;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (style == 1)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = Steel;
                o.effectDistance = new Vector2(3, -3);
            }
            else
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = style == 0 ? MintDark : RedDark;
                s.effectDistance = new Vector2(0, -6);
            }
            Color ink = style == 1 ? Ink : Dark;
            if (centered) Txt(rt, "Label", label, fontLabel, 22, ink, 0, 0, w, h, TextAlignmentOptions.Center);
            else Txt(rt, "Label", label, fontLabel, 22, ink, 28, 0, w - 40, h, TextAlignmentOptions.Left);
            return b;
        }

        static void Click(Button b, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(b.onClick, action);
        }

        static void Set(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("Echo Vault: field not found: " + field); return; }
            p.objectReferenceValue = value;
        }

        static string Name(Object o) { return o != null ? o.name : "default font"; }

        static void SetupPalette()
        {
            BgDark = Hex("0B0F19"); BarFill = Hex("101724"); PanelFill = Hex("141B28"); Line = Hex("2C4257"); Steel = Hex("3F5F78");
            Ink = Hex("F2F6FF"); Muted = Hex("9AA9BD"); Body = Hex("C8D2E0"); Mint = Hex("6CF2C2"); MintDark = Hex("1A6E60");
            Amber = Hex("FFCF5A"); Red = Hex("FF4F5E"); RedDark = Hex("B3243A"); Dark = Hex("0F1420");
            KeyFill = Hex("1D2B3A"); KeyLine = Hex("5D8AA8");
        }

        static Color Hex(string h)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + h, out c);
            return c;
        }
    }
}
#endif
